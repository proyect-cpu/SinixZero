using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace SinixZero
{
    /// <summary>Una línea con las últimas medidas, de 0 a 1.</summary>
    public class Traza : FrameworkElement
    {
        const int Cuantas = 60;
        readonly Queue<double> valores = new Queue<double>();
        public string Tono = "Acento";
        // La línea se dibuja una vez por medida. Sin esto se calculaba de nuevo en cada paso de la rueda.
        public Traza() { CacheMode = new BitmapCache(2); }

        public void Poner(double v)
        {
            valores.Enqueue(Math.Max(0, Math.Min(1, v)));
            if (valores.Count > Cuantas) valores.Dequeue();
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext d)
        {
            double an = ActualWidth - 6, al = ActualHeight;
            var color = (Brush)FindResource(Tono);
            d.PushOpacity(0.25);
            d.DrawRectangle(color, null, new Rect(0, al - 1, an, 1));
            d.Pop();
            if (valores.Count < 2 || an < 4) return;
            double paso = an / (Cuantas - 1), x = an - paso * (valores.Count - 1);
            var puntos = valores.Select((v, i) => new Point(x + i * paso, (al - 3) * (1 - v) + 1)).ToList();
            d.PushOpacity(0.16);
            d.DrawGeometry(color, null, Figura(puntos, true, al));
            d.Pop();
            d.DrawGeometry(null, new Pen(color, 2) { LineJoin = PenLineJoin.Round }, Figura(puntos, false, al));
            var fin = puntos[puntos.Count - 1];
            d.PushOpacity(0.3);
            d.DrawEllipse(color, null, fin, 6, 6);
            d.Pop();
            d.DrawEllipse(color, null, fin, 3, 3);
        }

        static Geometry Figura(List<Point> p, bool relleno, double al)
        {
            var s = new StreamGeometry();
            using (var x = s.Open())
            {
                x.BeginFigure(relleno ? new Point(p[0].X, al) : p[0], relleno, relleno);
                if (relleno) x.LineTo(p[0], false, false);
                for (int i = 1; i < p.Count; i++)
                {
                    // Curva de tangente horizontal: suaviza sin inventar picos.
                    double m = (p[i - 1].X + p[i].X) / 2;
                    x.BezierTo(new Point(m, p[i - 1].Y), new Point(m, p[i].Y), p[i], !relleno, true);
                }
                if (relleno) x.LineTo(new Point(p[p.Count - 1].X, al), false, false);
            }
            s.Freeze();
            return s;
        }
    }

    /// <summary>La sección Inicio: el equipo en vivo y lo siguiente que conviene hacer.</summary>
    public partial class Principal
    {
        readonly DispatcherTimer latido = new DispatcherTimer(), descansoFondo = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        readonly Traza trazaCpu = new Traza(), trazaRam = new Traza { Tono = "MarcaB" };
        long cpuLibre, cpuTotal;
        int latidos, programasArranque;
        bool latiendo, moviendo = true;
        double ramLibre = 1;
        long sobra;
        Dictionary<string, long> cpuAntes = new Dictionary<string, long>();
        string pasosVistos;

        void ConectarInicio()
        {
            Buscar<Grid>("VCpuTraza").Children.Add(trazaCpu);
            Buscar<Grid>("VRamTraza").Children.Add(trazaRam);
            Buscar<Button>("VLiberar").Click += async delegate { await LiberarRam(null, false); };
            Buscar<ItemsControl>("Pasos").AddHandler(Button.ClickEvent, new RoutedEventHandler((o, e) =>
            {
                var p = ((FrameworkElement)e.OriginalSource).DataContext as Paso;
                if (p != null && p.Hacer != null) p.Hacer();
            }));
            latido.Tick += async delegate { if (!Rueda.Moviendo) await Latir(); };
            menu.SelectionChanged += async delegate { Vigilar(); if (menu.SelectedIndex == 0 && ventana.IsLoaded) await Latir(); };
            ventana.StateChanged += delegate { Vigilar(); };
            ventana.Activated += delegate { Vigilar(); };
            ventana.Deactivated += delegate { Vigilar(); };
            // Las luces solo se mueven mientras usas la ventana. Quieta, no gasta.
            descansoFondo.Tick += delegate { descansoFondo.Stop(); moviendo = false; Ambiente(); };
            descansoFondo.Start();
            Rueda.Cambia += Ambiente;
            ventana.PreviewMouseMove += delegate
            {
                if (menu.SelectedIndex != 0) return;
                descansoFondo.Stop();
                descansoFondo.Start();
                if (moviendo) return;
                moviendo = true;
                Ambiente();
            };
        }

        /// <summary>Al llegar a Inicio, el cero se cierra desde el principio y las barras crecen.</summary>
        void Desplegar()
        {
            if (!Animacion.Activa) return;
            cero.BeginAnimation(Cero.HechoProperty, new DoubleAnimation(0, (double)(cero.Tag ?? 0.0), TimeSpan.FromMilliseconds(1100)) { EasingFunction = Animacion.Suave });
            Buscar<ProgressBar>("VDiscoBarra").BeginAnimation(ProgressBar.ValueProperty, new DoubleAnimation(0, 100 - 100 * equipo.LibreGB / Math.Max(1, equipo.DiscoGB), TimeSpan.FromMilliseconds(900)) { EasingFunction = Animacion.Suave });
        }

        /// <summary>Se mide cada 2 segundos si estás mirando, cada 5 si la ventana está detrás y nunca si no se ve.</summary>
        void Vigilar()
        {
            latido.Interval = TimeSpan.FromSeconds(ventana.IsActive ? 2 : 5);
            latido.IsEnabled = menu.SelectedIndex == 0 && ventana.WindowState != WindowState.Minimized;
        }

        public async Task Latir()
        {
            if (latiendo) return;
            latiendo = true;
            try
            {
                double cpu = UsoCpu();
                var f = demo ? FotoDeRam() : FotoRam.Rapida();
                bool primera = trazaRamVacia;
                trazaRamVacia = false;
                if (demo) { double t = Environment.TickCount / 1000.0; cpu = 0.24 + 0.1 * Math.Sin(t / 3) + 0.06 * Math.Sin(t * 1.7); }
                if (demo && primera) for (int i = 0; i < 59; i++) { trazaCpu.Poner(0.24 + 0.1 * Math.Sin(i / 3.0) + 0.06 * Math.Sin(i * 1.7)); trazaRam.Poner(0.76 + 0.04 * Math.Sin(i / 6.0)); }
                if (cpu >= 0) { trazaCpu.Poner(cpu); Buscar<TextBlock>("VCpu").Text = Math.Round(cpu * 100) + " %"; }
                trazaRam.Poner(1 - f.ParteLibre);
                Buscar<TextBlock>("VRam").Text = Math.Round(100 - f.ParteLibre * 100) + " %";
                Buscar<TextBlock>("HRamTexto").Text = Residuo.Texto(f.Disponible) + " disponibles";
                ramLibre = f.ParteLibre;
                // Los programas cambian despacio: basta con mirarlos cada diez segundos.
                if (latidos++ % 5 == 0 || latidos == 2)
                {
                    var l = await Task.Run(() => ProgramasDeRam(1));
                    var mas = l.FirstOrDefault(g => !g.Protegido);
                    if (mas != null) Buscar<TextBlock>("VRamQuien").Text = "Más usa: " + mas.Nombre + ", " + mas.Uso;
                    var suben = l.Where(g => cpuAntes.ContainsKey(g.Clave) && !g.Clave.Equals("SinixZero", StringComparison.OrdinalIgnoreCase)).OrderByDescending(g => g.Procesador - cpuAntes[g.Clave]).FirstOrDefault();
                    if (suben != null) Buscar<TextBlock>("VCpuQuien").Text = "Más usa: " + (demo ? suben.Nombre : await Task.Run(() => Ram.NombreDe(suben)));
                    cpuAntes = l.ToDictionary(g => g.Clave, g => g.Procesador);
                    MostrarPasos();
                }
            }
            finally { latiendo = false; }
        }

        bool trazaRamVacia = true;

        double UsoCpu()
        {
            long libre, nucleo, usuario;
            if (!GetSystemTimes(out libre, out nucleo, out usuario)) return -1;
            long total = nucleo + usuario, dt = total - cpuTotal, dl = libre - cpuLibre;     // el tiempo de núcleo ya incluye el libre
            bool primera = cpuTotal == 0;
            cpuTotal = total;
            cpuLibre = libre;
            return primera || dt <= 0 ? -1 : 1 - dl / (double)dt;
        }

        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long libre, out long nucleo, out long usuario);

        void RefrescarDisco()
        {
            if (demo) return;
            try { equipo.LibreGB = new System.IO.DriveInfo(System.IO.Path.GetPathRoot(Environment.SystemDirectory)).AvailableFreeSpace / (double)(1 << 30); }
            catch (System.IO.IOException) { return; }
            MostrarDisco();
        }

        void MostrarDisco()
        {
            Buscar<TextBlock>("VDisco").Text = Math.Round(100 - 100 * equipo.LibreGB / Math.Max(1, equipo.DiscoGB)) + " %";
            Buscar<TextBlock>("VDiscoTexto").Text = Math.Round(equipo.LibreGB) + " GB libres de " + Math.Round(equipo.DiscoGB);
            Buscar<ProgressBar>("VDiscoBarra").Value = 100 - 100 * equipo.LibreGB / Math.Max(1, equipo.DiscoGB);
        }

        void MostrarPasos()
        {
            var l = Paso.Lista(filas.Count(f => f.Deshecho), sobra, equipo.LibreGB / Math.Max(1, equipo.DiscoGB), ramLibre, programasArranque,
                juego && requisitos != null ? requisitos.Count(x => x.Bien == false) : 0);
            if (l.Count == 0 && !sobraSabida) return;     // aún falta medir
            // Si no cambia nada no se rehace la lista: así no pierdes el foco del botón.
            string ahora = string.Join("|", l.Select(p => p.Titulo));
            if (ahora == pasosVistos) return;
            pasosVistos = ahora;
            foreach (var p in l)
            {
                string b = p.Boton;
                if (b == "Ver cuáles") p.Hacer = async delegate { await VerVanguard(); };
                else p.Hacer = delegate { menu.SelectedIndex = b == "Revisar" ? Actualizan : b == "Limpiar" ? Limpian : b == "Elegir" ? Arrancan : Memoriza; };
            }
            Buscar<ItemsControl>("Pasos").ItemsSource = l;
            Buscar<TextBlock>("SinPasos").Text = "Nada urgente ahora mismo.";
            Buscar<TextBlock>("SinPasos").Visibility = l.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
