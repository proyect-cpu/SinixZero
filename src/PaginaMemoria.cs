using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;

namespace SinixZero
{
    /// <summary>La sección Memoria.</summary>
    public partial class Principal
    {
        const int Memoriza = 5;
        readonly Cero giroMemoria = new Cero { Grosor = 13 };
        readonly ObservableCollection<GrupoRam> programasRam = new ObservableCollection<GrupoRam>();
        readonly Dictionary<string, long> primeraRam = new Dictionary<string, long>();
        readonly DispatcherTimer relojRam = new DispatcherTimer();
        ColumnDefinition[] franjaRam;
        TextBlock[] leyendaRam;
        List<GrupoRam> demoRam;
        long demoLibre = 1900L << 20, demoCache = 1400L << 20;
        DateTime ultimaRam = DateTime.MinValue;
        bool leyendoRam, liberandoRam;
        AjustesRam ajustesRam;
        readonly Descanso descansoRam = new Descanso();
        int vezRam;

        void ConectarMemoria()
        {
            Buscar<Grid>("RCero").Children.Insert(0, giroMemoria);
            Buscar<ItemsControl>("ListaRam").ItemsSource = programasRam;
            Buscar<Button>("RLiberar").Click += async delegate { await LiberarRam(null, false); };
            Buscar<Button>("RCache").Click += async delegate { await LimpiarAFondo(); };
            Buscar<ItemsControl>("ListaRam").AddHandler(Button.ClickEvent, new RoutedEventHandler(BotonDeRam));
            ajustesRam = demo ? new AjustesRam { Frenar = true, Sola = true, SegundoPlano = true, AlJugar = true, Olvidados = true } : AjustesRam.Leer();
            var sola = Buscar<ToggleButton>("RSola");
            sola.IsChecked = ajustesRam.Sola;
            RoutedEventHandler alCambiar = delegate { ajustesRam.Sola = sola.IsChecked == true; GuardarRam(); };
            sola.Checked += alCambiar;
            sola.Unchecked += alCambiar;
            foreach (var r in Buscar<StackPanel>("RUmbrales").Children.OfType<RadioButton>())
            {
                int u = int.Parse((string)r.Tag);
                r.IsChecked = u == ajustesRam.Umbral;
                r.Checked += delegate { ajustesRam.Umbral = u; GuardarRam(); };
            }
            var jugar = Buscar<ToggleButton>("RJugar");
            jugar.IsChecked = ajustesRam.AlJugar;
            RoutedEventHandler alJugar = delegate { ajustesRam.AlJugar = jugar.IsChecked == true; GuardarRam(); };
            jugar.Checked += alJugar;
            jugar.Unchecked += alJugar;
            var olvido = Buscar<ToggleButton>("ROlvido");
            olvido.IsChecked = ajustesRam.Olvidados;
            RoutedEventHandler alOlvidar = delegate { ajustesRam.Olvidados = olvido.IsChecked == true; GuardarRam(); };
            olvido.Checked += alOlvidar;
            olvido.Unchecked += alOlvidar;
            var frenar = Buscar<ToggleButton>("RFrenar");
            frenar.IsChecked = ajustesRam.Frenar;
            RoutedEventHandler alFrenar = delegate { ajustesRam.Frenar = frenar.IsChecked == true; GuardarRam(); MostrarInicio(); };
            frenar.Checked += alFrenar;
            frenar.Unchecked += alFrenar;
            var fondo = Buscar<ToggleButton>("RFondo");
            fondo.IsChecked = ajustesRam.SegundoPlano;
            RoutedEventHandler alSeguir = async delegate { await CambiarFondo(fondo); };
            fondo.Checked += alSeguir;
            fondo.Unchecked += alSeguir;
            // Si lo cerraste desde su icono, vuelve al abrir SinixZero.
            if (ajustesRam.SegundoPlano && !demo && !Environment.GetCommandLineArgs().Contains("--captura") && (!Fondo.Abierto || Fondo.Antiguo)) ventana.Loaded += async delegate { await CambiarFondo(fondo); };
            CrearFranjaRam();
            relojRam.Tick += async delegate { if (!Rueda.Moviendo) await LeerRam(); };
            menu.SelectionChanged += async delegate { VigilarRam(); if (menu.SelectedIndex == Memoriza) await LeerRam(); };
            ventana.StateChanged += async delegate
            {
                VigilarRam();
                if (ventana.WindowState != WindowState.Minimized) return;
                // Minimizada también es un programa en reposo.
                await Task.Delay(1500);
                if (ventana.WindowState == WindowState.Minimized) Ram.SoltarEsta();
            };
        }

        void GuardarRam()
        {
            if (!demo) { ajustesRam.Guardar(); Fondo.Avisar(); }
            VigilarRam();
        }

        /// <summary>El modo Juego no es solo un nombre: enciende el freno, que lo hace el segundo plano.</summary>
        async Task FrenarAlJugar(bool si)
        {
            Buscar<ToggleButton>("RFrenar").IsChecked = si;
            if (!si || ajustesRam.SegundoPlano) return;
            if (!await Preguntar(Idioma.De("¿Frenar lo demás mientras juegas?"), Idioma.De("El modo Juego puede poner en modo eficiencia los programas de fondo mientras haya un juego a pantalla completa, y devolverlos al salir. No cierra nada ni toca el juego, las llamadas o lo que graba.\n\nPara eso SinixZero tiene que seguir en segundo plano: un icono junto al reloj, unos 17 MB, que se abre con Windows."), "Activarlo", Idioma.De("Ahora no"), false)) return;
            Buscar<ToggleButton>("RFondo").IsChecked = true;
        }

        async Task CambiarFondo(ToggleButton b)
        {
            bool si = b.IsChecked == true;
            string error = null;
            if (!demo)
            {
                try { Fondo.Activar(si, admin); }
                catch (Exception e) { error = e.Message; }
            }
            ajustesRam.SegundoPlano = si;
            GuardarRam();
            if (error != null) { await Preguntar(Idioma.De("No se pudo abrir en segundo plano"), error, Idioma.De("Entendido"), null, false); return; }
            if (si) await Task.Delay(1500);
            MostrarGasto();
        }

        void MostrarGasto()
        {
            // Los hace el proceso en segundo plano: sin él no harían nada.
            Buscar<ToggleButton>("RFrenar").IsEnabled = Buscar<ToggleButton>("RJugar").IsEnabled = Buscar<ToggleButton>("ROlvido").IsEnabled = ajustesRam.SegundoPlano;
            var hoy = DateTime.Today;
            Buscar<TextBlock>("RDiario").Text = DiarioRam.Resumen(demo ? new[] { DiarioRam.Linea(hoy.AddHours(9.4), 740L << 20, "programas olvidados"), DiarioRam.Linea(hoy.AddHours(12.1), 1320L << 20, "al entrar en un juego"), DiarioRam.Linea(hoy.AddHours(18.6), 910L << 20, "quedaba poca") } : DiarioRam.Leer(), DateTime.Now);
            string ultimo = demo ? Freno.Resumen(hoy.AddHours(-2.8).ToString("yyyy-MM-dd HH:mm") + Idioma.De("|Juego de ejemplo|42|63")) : Freno.Ultimo();
            Buscar<TextBlock>("RUltimo").Text = ultimo;
            Buscar<TextBlock>("RUltimo").Visibility = ultimo == null ? Visibility.Collapsed : Visibility.Visible;
            long g = !ajustesRam.SegundoPlano ? 0 : demo ? 17L << 20 : Fondo.Gasto();
            var t = Buscar<TextBlock>("RGasto");
            t.Visibility = g > 0 ? Visibility.Visible : Visibility.Collapsed;
            t.Text = Idioma.De("Abierto. Ahora usa ") + Residuo.Texto(g) + ".";
        }

        /// <summary>Solo se lee a menudo si se está viendo. En segundo plano basta con mirar de vez en cuando, y solo si lo pediste.</summary>
        void VigilarRam()
        {
            bool abierta = ventana.WindowState != WindowState.Minimized, delante = abierta && menu.SelectedIndex == Memoriza;
            relojRam.Interval = TimeSpan.FromSeconds(delante ? 2 : 10);
            relojRam.IsEnabled = delante || ajustesRam.Sola && !ajustesRam.SegundoPlano;
        }

        double parteRam = -1;
        long graficosRam;
        DateTime ultimosGraficos = DateTime.MinValue;
        Dictionary<string, long> graficosDe = new Dictionary<string, long>();

        /// <summary>Contar los gráficos cuesta más que lo demás y cambia despacio: basta cada diez segundos.</summary>
        void PonerGraficos(List<GrupoRam> l)
        {
            if (demo) { graficosRam = 1300L << 20; return; }
            if (DateTime.Now - ultimosGraficos > TimeSpan.FromSeconds(10))
            {
                ultimosGraficos = DateTime.Now;
                graficosRam = Ram.LeerGraficos(l);
                graficosDe = l.Where(g => g.Graficos > 0).ToDictionary(g => g.Clave, g => g.Graficos);
            }
            else foreach (var g in l) { long n; if (graficosDe.TryGetValue(g.Clave, out n)) g.Graficos = n; }
        }

        FotoRam FotoDeRam()
        {
            if (!demo) return Ram.Leer();
            return new FotoRam { Total = 16L << 30, Libre = demoLibre, Cache = demoCache, Modificada = 180L << 20, Comprometida = 17L << 30, Limite = 24L << 30 };
        }

        /// <summary>Con los contadores de Windows dañados basta con lo disponible para poder liberar.</summary>
        FotoRam FotoSegura()
        {
            try { return FotoDeRam(); }
            catch (InvalidOperationException) { return FotoRam.Rapida(); }
        }

        List<GrupoRam> ProgramasDeRam(int nombres = 20)
        {
            if (demo)
            {
                if (demoRam == null)
                {
                    demoRam = new List<GrupoRam>();
                    Action<string, int, int, bool, bool> poner = (n, mb, procesos, protegido, ventana) => demoRam.Add(new GrupoRam { Clave = n, Nombre = n, Bytes = (long)mb << 20, Reservado = (long)(mb * 1.3) << 20, Procesos = Enumerable.Range(demoRam.Count * 100 + 1, procesos).ToList(), Protegido = protegido, ConVentana = ventana });
                    poner(Idioma.De("Juego de ejemplo"), 4300, 1, false, true);
                    poner(Idioma.De("Navegador de ejemplo"), 2650, 24, false, true);
                    poner(Idioma.De("Windows y sus servicios"), 1240, 96, true, false);
                    poner(Idioma.De("Chat de ejemplo"), 780, 6, false, true);
                    poner(Idioma.De("Tienda de juegos de ejemplo"), 610, 9, false, false);
                    poner(Idioma.De("Música de ejemplo"), 390, 5, false, true);
                    foreach (var g in demoRam) foreach (int p in g.Procesos) g.Detalle[p] = new Medida { Bytes = g.Bytes / g.Procesos.Count };
                    demoRam[1].Graficos = 900L << 20;
                }
                demoRam[0].Procesador += 9000000;
                demoRam[0].Detalle[1] = new Medida { Bytes = demoRam[0].Bytes, Procesador = demoRam[0].Procesador };     // el juego está trabajando: no se toca
                return demoRam.OrderByDescending(g => g.Bytes).ToList();
            }
            var l = Ram.Programas();
            // Solo hace falta el nombre bonito de los que se van a ver.
            foreach (var g in nombres == 1 ? l.Where(x => !x.Protegido).Take(1) : l.Take(nombres)) g.Nombre = Ram.NombreDe(g);
            return l;
        }

        public async Task LeerRam()
        {
            if (leyendoRam) return;
            leyendoRam = true;
            bool toca = false;
            try
            {
                bool lista = menu.SelectedIndex == Memoriza && ventana.WindowState != WindowState.Minimized;
                List<GrupoRam> programas = null;
                var f = await Task.Run(() => { if (lista) { programas = ProgramasDeRam(); PonerGraficos(programas); } return demo || lista ? FotoDeRam() : FotoRam.Rapida(); });
                if (lista) { MostrarRam(f); MostrarGasto(); }
                if (programas != null) { MostrarProgramasRam(programas, f); MostrarReparto(programas, f); }
                toca = ajustesRam.Sola && !ajustesRam.SegundoPlano && !liberandoRam && !ocupado && Ram.Toca(f, DateTime.Now, ultimaRam, ajustesRam.Umbral);
            }
            catch (InvalidOperationException e)
            {
                // Hay equipos con los contadores de Windows dañados: se dice y no se insiste.
                relojRam.Stop();
                Buscar<TextBlock>("RTitulo").Text = Idioma.De("No se puede leer la memoria");
                Buscar<TextBlock>("RConsejo").Text = e.Message;
            }
            finally { leyendoRam = false; }
            if (toca) await LiberarRam(null, true);
        }

        void MostrarRam(FotoRam f)
        {
            Buscar<TextBlock>("HRamTexto").Text = Residuo.Texto(f.Disponible) + Idioma.De(" disponibles");
            if (menu.SelectedIndex != Memoriza) return;
            Buscar<TextBlock>("RParte").Text = Math.Round(100 - f.ParteLibre * 100) + " %";
            Buscar<TextBlock>("RTitulo").Text = Residuo.Texto(f.Disponible) + Idioma.De(" disponibles de ") + Math.Ceiling(f.Total / (double)(1L << 30)) + " GB";
            Buscar<TextBlock>("RConsejo").Text = Ram.Consejo(f);
            Buscar<TextBlock>("RPedida").Text = Idioma.De("Tus programas han pedido ") + Residuo.Texto(f.Comprometida) + Idioma.De(". Windows puede dar hasta ") + Residuo.Texto(f.Limite) + Idioma.De(", contando el archivo de paginación.");
            double parte = 1 - f.ParteLibre;
            if (Math.Abs(parte - parteRam) < 0.005) { }     // no se notaría, y animarlo cuesta
            else if (Animacion.Activa) giroMemoria.BeginAnimation(Cero.HechoProperty, new DoubleAnimation(parte, TimeSpan.FromMilliseconds(700)) { EasingFunction = Animacion.Suave });
            else giroMemoria.Hecho = parte;
            if (Math.Abs(parte - parteRam) >= 0.005) parteRam = parte;
            var valores = new[] { f.EnUso, f.Modificada, f.Cache, f.Libre };
            for (int i = 0; i < 4; i++)
            {
                franjaRam[i].Width = new GridLength(Math.Max(valores[i], f.Total / 200.0), GridUnitType.Star);
                leyendaRam[i].Text = Residuo.Texto(valores[i]);
            }
        }

        /// <summary>Quién tiene la memoria en uso. La de gráficos y la de Windows no la enseña ni el Administrador de tareas en su lista.</summary>
        void MostrarReparto(List<GrupoRam> l, FotoRam f)
        {
            long programas = l.Where(g => g.Clave != "*" && g.Clave != "Memory Compression").Sum(g => g.Bytes), resto = Math.Max(0, f.EnUso - programas - graficosRam);
            Buscar<TextBlock>("RReparto").Text = Idioma.De("En uso: ") + Residuo.Texto(programas) + Idioma.De(" de programas") + (graficosRam > 0 ? ", " + Residuo.Texto(graficosRam) + Idioma.De(" de la gráfica integrada") : "") + Idioma.De(" y ") + Residuo.Texto(resto) + Idioma.De(" de Windows, sus servicios, los controladores y lo que comparten los programas.");
            var g1 = Ram.MuchosGraficos(l);
            var aviso = Buscar<TextBlock>("RGraficos");
            aviso.Visibility = g1 == null ? Visibility.Collapsed : Visibility.Visible;
            if (g1 != null) aviso.Text = g1.Nombre + Idioma.De(" tiene hasta ") + Residuo.Texto(g1.Graficos) + Idioma.De(" de RAM reservada para gráficos. Eso no se puede soltar: solo vuelve si lo cierras.");
        }

        void CrearFranjaRam()
        {
            var nombres = new[] { Idioma.De("En uso"), Idioma.De("Por guardar"), Idioma.De("Caché"), Idioma.De("Libre") };
            var notas = new[] {
                Idioma.De("Lo que usan ahora los programas y Windows."),
                Idioma.De("Cambios que Windows aún tiene que escribir en el disco."),
                Idioma.De("Archivos que Windows guarda por si vuelves a abrirlos. Si un programa necesita ese espacio, se lo da al instante."),
                Idioma.De("Vacía del todo.") };
            var colores = new[] { "Acento", "Moderado", "MarcaB", "Pista" };
            var franja = Buscar<Grid>("RFranja");
            var leyenda = Buscar<System.Windows.Controls.Primitives.UniformGrid>("RLeyenda");
            franjaRam = new ColumnDefinition[4];
            leyendaRam = new TextBlock[4];
            for (int i = 0; i < 4; i++)
            {
                franja.ColumnDefinitions.Add(franjaRam[i] = new ColumnDefinition());
                var b = new Border { CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 3, 0), ToolTip = nombres[i] + ": " + notas[i] };
                b.SetResourceReference(Border.BackgroundProperty, colores[i]);
                Grid.SetColumn(b, i);
                franja.Children.Add(b);

                var punto = new Border { Width = 11, Height = 11, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
                punto.SetResourceReference(Border.BackgroundProperty, colores[i]);
                var titulo = new StackPanel { Orientation = Orientation.Horizontal };
                titulo.Children.Add(punto);
                titulo.Children.Add(new TextBlock { Text = nombres[i] + "  " });
                titulo.Children.Add(leyendaRam[i] = new TextBlock { FontWeight = FontWeights.SemiBold });
                var nota = new TextBlock { Text = notas[i], TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Margin = new Thickness(18, 3, 16, 0) };
                nota.SetResourceReference(TextBlock.ForegroundProperty, "Suave");
                var caja = new StackPanel();
                caja.Children.Add(titulo);
                caja.Children.Add(nota);
                leyenda.Children.Add(caja);
            }
        }

        List<GrupoRam> lecturaRam;
        DateTime horaLectura;

        /// <summary>Compara con la lectura anterior para saber, antes de pulsar, qué está en reposo y cuánto soltaría.</summary>
        void PreverRam(List<GrupoRam> todos)
        {
            double s = (DateTime.Now - horaLectura).TotalSeconds;
            long suma = -1;
            if (lecturaRam != null && s >= 0.8 && s < 30)
            {
                // El segundo plano no cuenta: para él, la ventana que miras es la de delante.
                var quietos = Ram.EnReposo(lecturaRam, todos, ajustesRam.NoTocar, true, s);
                suma = 0;
                foreach (var g in todos) g.Soltable = 0;
                foreach (var q in quietos)
                {
                    long b = q.Procesos.Sum(p => q.Detalle[p].Bytes);
                    todos.First(g => g.Clave == q.Clave).Soltable = b;
                    suma += b;
                }
            }
            lecturaRam = todos.Select(g => new GrupoRam { Clave = g.Clave, Detalle = new Dictionary<int, Medida>(g.Detalle) }).ToList();
            horaLectura = DateTime.Now;
            if (!liberandoRam && suma >= 0) Buscar<Button>("RLiberar").Content = suma >= 30L << 20 ? Idioma.De("Liberar unos ") + Residuo.Texto(suma / (10L << 20) * (10L << 20)) : Idioma.De("Liberar memoria");
        }

        void MostrarProgramasRam(List<GrupoRam> todos, FotoRam f)
        {
            PreverRam(todos);
            foreach (var g in todos)
            {
                long antes;
                if (!primeraRam.TryGetValue(g.Clave, out antes)) primeraRam[g.Clave] = antes = g.Reservado;
                long crecio = g.Reservado - antes;
                g.Parte = 100.0 * g.Bytes / f.Total;
                g.Excluido = ajustesRam.NoTocar.Contains(g.Clave);
                g.Nota = (g.Procesos.Count == 1 ? Idioma.De("1 proceso") : g.Procesos.Count + Idioma.De(" procesos"))
                    + (g.Graficos >= 50L << 20 ? Idioma.De(". Además, hasta ") + Residuo.Texto(g.Graficos) + Idioma.De(" para gráficos") : "")
                    // Un programa que crece sin parar suele tener una fuga: reiniciarlo es lo único que lo arregla.
                    + (crecio > 300L << 20 && crecio > antes * 0.3 ? Idioma.De(". Ha crecido ") + Residuo.Texto(crecio) + Idioma.De(" desde que lo miro: si sigue así, reinícialo") : "")
                    + (g.Protegido ? Idioma.De(". Protegido: SinixZero no lo toca") : g.Excluido ? Idioma.De(". Elegiste no tocarlo")
                        : g.Soltable < 0 || g.Bytes < 100L << 20 ? "" : g.Soltable == 0 ? Idioma.De(". Trabajando ahora: al liberar no se toca") : g.Soltable < g.Bytes / 2 ? Idioma.De(". En reposo, ") + Residuo.Texto(g.Soltable) : Idioma.De(". En reposo"));
            }
            var ver = todos.Where(g => g.Bytes >= 20L << 20).Take(15).ToList();
            var control = Buscar<ItemsControl>("ListaRam");
            var actuales = programasRam.Select(g => g.Clave).ToList();
            // Con el ratón o el foco encima no se cambia el orden, para que no pulses el que no era.
            if (actuales.Count > 0 && (control.IsMouseOver || control.IsKeyboardFocusWithin || actuales.SequenceEqual(ver.Select(g => g.Clave))))
            {
                foreach (var fila in programasRam.ToList())
                {
                    var nuevo = todos.FirstOrDefault(g => g.Clave == fila.Clave);
                    if (nuevo != null) fila.Copiar(nuevo);
                    else programasRam.Remove(fila);
                }
                return;
            }
            // Se mueven las filas que ya hay: rehacer la lista entera se notaba como un tirón cada pocos segundos.
            for (int i = 0; i < ver.Count; i++)
            {
                int esta = -1;
                for (int k = i; k < programasRam.Count && esta < 0; k++) if (programasRam[k].Clave == ver[i].Clave) esta = k;
                if (esta < 0) { programasRam.Insert(i, ver[i]); continue; }
                if (esta != i) programasRam.Move(esta, i);
                programasRam[i].Copiar(ver[i]);
            }
            while (programasRam.Count > ver.Count) programasRam.RemoveAt(programasRam.Count - 1);
        }

        async void BotonDeRam(object o, RoutedEventArgs e)
        {
            var b = e.OriginalSource as Button;
            var g = b == null ? null : b.DataContext as GrupoRam;
            if (g == null || liberandoRam) return;
            if ((string)b.Tag == "excluir")
            {
                if (!ajustesRam.NoTocar.Remove(g.Clave)) ajustesRam.NoTocar.Add(g.Clave);
                g.Excluido = ajustesRam.NoTocar.Contains(g.Clave);     // se nota ya, sin esperar a la siguiente lectura
                GuardarRam();
                await LeerRam();
                return;
            }
            if ((string)b.Tag == "soltar") { await LiberarRam(g, false); return; }
            if (!await Preguntar(Idioma.De("¿Cerrar ") + g.Nombre + "?", Idioma.De("Es como pulsar la X de sus ventanas. Si tienes algo sin guardar, el programa te lo preguntará.\n\nAlgunos siguen abiertos junto al reloj."), Idioma.De("Cerrar programa"), Idioma.De("Cancelar"), false)) return;
            if (demo) demoRam.RemoveAll(x => x.Clave == g.Clave);
            else await Task.Run(() => Ram.Cerrar(g));
            await Task.Delay(1500);
            await LeerRam();
        }

        /// <summary>Suelta un programa, o todos los que están en reposo, y cuenta lo que de verdad se ganó.</summary>
        async Task LiberarRam(GrupoRam uno, bool sola)
        {
            if (liberandoRam) return;
            liberandoRam = true;
            ultimaRam = DateTime.Now;
            int vez = ++vezRam;
            var resultado = Buscar<TextBlock>("RResultado");
            var boton = Buscar<Button>("RLiberar");
            boton.IsEnabled = false;
            giroMemoria.Gira = true;
            resultado.Visibility = Visibility.Visible;
            resultado.Text = uno == null ? Idioma.De("Miro qué programas están en reposo…") : Idioma.De("Pido a ") + uno.Nombre + Idioma.De(" que suelte lo que no usa…");
            string cierre = "", soltado = "";
            try
            {
                List<GrupoRam> quietos, ocupados = new List<GrupoRam>();
                if (uno != null) quietos = new List<GrupoRam> { uno };
                else
                {
                    var a = await Task.Run(() => ProgramasDeRam().Select(g => new GrupoRam { Clave = g.Clave, Detalle = new Dictionary<int, Medida>(g.Detalle) }).ToList());
                    await Task.Delay(1000);
                    var b = await Task.Run(() => ProgramasDeRam());
                    quietos = Ram.EnReposo(a, b, ajustesRam.NoTocar, !sola);
                    ocupados = Ram.Ocupados(b, quietos, ajustesRam.NoTocar);
                    if (sola) quietos = descansoRam.Filtrar(quietos, DateTime.Now);
                    else if (admin && !demo)
                    {
                        var s = await Task.Run(() => { Ram.VerServicios(); return Ram.ServiciosAjenos(a, Ram.Programas(), Ram.RutaDe); });
                        if (s != null) quietos.Add(s);
                    }
                }
                if (quietos.Count == 0) { cierre = Idioma.De("No hay programas en reposo que soltar. Lo que ocupa memoria se está usando.") + NoTocados(ocupados); return; }

                var antes = await Task.Run(() => FotoSegura());
                var pesaban = quietos.ToDictionary(g => g.Clave, g => g.Bytes);
                if (demo) foreach (var g in demoRam.Where(x => quietos.Any(q => q.Clave == x.Clave))) { long d = g.Bytes * 6 / 10; g.Bytes -= d; demoLibre += d; }
                else await Task.Run(() => Ram.Soltar(quietos));
                if (admin && !demo && uno == null && !sola)
                {
                    resultado.Text = Idioma.De("Junto páginas repetidas y compacto lo que queda…");
                    await Task.Run(() => Ram.Compactar());
                }
                await Task.Delay(500);
                var justo = await Task.Run(() => FotoSegura());
                // Lo que un programa suelta pasa antes por «Por guardar»: hasta que Windows lo escribe en el disco no cuenta como disponible.
                // Mirar solo al medio segundo daba menos de la mitad de lo ganado.
                for (int i = 0; i < 14 && !demo && justo.Modificada > antes.Modificada + (60L << 20); i++)
                {
                    resultado.Text = Idioma.De("Ganados ") + Residuo.Texto(Math.Max(0, justo.Disponible - antes.Disponible)) + Idioma.De(". Windows está guardando el resto…");
                    await Task.Delay(500);
                    justo = await Task.Run(() => FotoSegura());
                }
                giroMemoria.Gira = false;
                MostrarRam(justo);
                long ganado = justo.Disponible - antes.Disponible;
                var programas = await Task.Run(() => ProgramasDeRam());
                var tras = programas.ToDictionary(g => g.Clave, g => g.Bytes);
                var ajenos = quietos.FirstOrDefault(g => g.Clave == Ram.Servicios);
                if (ajenos != null) tras[Ram.Servicios] = programas.Where(g => g.Clave == "*").SelectMany(g => g.Detalle).Where(p => ajenos.Detalle.ContainsKey(p.Key)).Sum(p => p.Value.Bytes);
                // Copia de lo que ocupaban: en la demo son los mismos objetos y ya han cambiado.
                var soltaron = quietos.Where(g => tras.ContainsKey(g.Clave)).Select(g => new { g.Nombre, g.Clave, Menos = pesaban[g.Clave] - tras[g.Clave] }).Where(x => x.Menos > 20L << 20).OrderByDescending(x => x.Menos).Take(3).ToList();
                string quienes = uno != null || soltaron.Count == 0 ? "" : Idioma.De(" Los que más: ") + string.Join(", ", soltaron.Select(x => x.Nombre + " (" + Residuo.Texto(x.Menos) + ")")) + ".";
                string quien = uno != null ? uno.Nombre : quietos.Count == 1 ? Idioma.De("1 programa en reposo") : quietos.Count + Idioma.De(" programas en reposo");
                if (ganado < 20L << 20) { cierre = quien + Idioma.De(": no había casi nada que soltar.") + NoTocados(ocupados); return; }
                if (Animacion.Activa && menu.SelectedIndex == Memoriza) giroMemoria.Celebrar();
                resultado.Text = Idioma.De("Ganaste ") + Residuo.Texto(ganado) + " (" + quien + Idioma.De("). En 10 segundos compruebo cuánto dura.");
                Buscar<TextBlock>("VRamQuien").Text = soltado = Idioma.De("Ganaste ") + Residuo.Texto(ganado);
                // Mientras tanto se puede seguir usando la página.
                boton.IsEnabled = true;
                liberandoRam = false;
                await Task.Delay(10000);
                if (vez != vezRam) return;
                if (!demo)
                {
                    var luego = await Task.Run(() => Ram.Programas());
                    descansoRam.Apuntar(Ram.Rebotan(quietos, tras.Select(x => new GrupoRam { Clave = x.Key, Bytes = x.Value }), luego), DateTime.Now);
                }
                long dura = (await Task.Run(() => FotoSegura())).Disponible - antes.Disponible;
                if (dura >= 20L << 20 && !demo) DiarioRam.Apuntar(dura, sola ? "quedaba poca" : uno != null ? uno.Nombre : "desde la ventana");
                MostrarGasto();
                cierre = (sola ? Idioma.De("A las ") + DateTime.Now.ToString("HH:mm") + Idioma.De(" quedaba poca memoria. ") : "") + Idioma.De("Ganaste ") + Residuo.Texto(ganado) + " (" + quien + "). "
                    + (dura < 20L << 20 ? Idioma.De("A los 10 segundos ya se había vuelto a usar: esos programas la necesitan.") : Idioma.De("A los 10 segundos la ganancia era de ") + Residuo.Texto(dura) + ".") + quienes + NoTocados(ocupados);
            }
            finally
            {
                if (cierre != "") resultado.Text = cierre;
                if (cierre != "" && soltado == "") Buscar<TextBlock>("VRamQuien").Text = Idioma.De("Nada que soltar");
                if (vez == vezRam)
                {
                    giroMemoria.Gira = false;
                    boton.IsEnabled = true;
                    liberandoRam = false;
                }
            }
        }

        static string NoTocados(List<GrupoRam> l)
        {
            return l.Count == 0 ? "" : Idioma.De(" No toqué ") + string.Join(Idioma.De(" ni "), l.Take(2).Select(g => g.Nombre + " (" + Residuo.Texto(g.Bytes) + ")")) + Idioma.De(", que ") + (l.Count == 1 ? Idioma.De("está") : Idioma.De("están")) + Idioma.De(" trabajando: si no te hace falta, suéltalo o ciérralo desde su fila.");
        }

        async Task LimpiarAFondo()
        {
            if (liberandoRam || !await Preguntar(Idioma.De("¿Limpiar la memoria a fondo?"), Idioma.De("Junta las páginas repetidas entre programas, compacta el Registro en memoria, guarda en disco lo pendiente y vacía la caché de archivos.\n\nLo primero gana algo de memoria. Vaciar la caché no: Windows ya la entrega al instante, y durante un rato abrir programas irá más lento. Úsalo si un juego da tirones con la caché llena, no a diario.")
                + (admin ? "" : Idioma.De("\n\nHace falta permiso de administrador. SinixZero se abrirá de nuevo en esta sección para que vuelvas a pulsar el botón.")), admin ? Idioma.De("Limpiar a fondo") : Idioma.De("Continuar"), Idioma.De("Cancelar"), false)) return;
            if (!admin) { await PedirPermiso(filas.Where(f => f.Marcado).Select(f => f.Ajuste.Id)); return; }
            liberandoRam = true;
            vezRam++;
            giroMemoria.Gira = true;
            var resultado = Buscar<TextBlock>("RResultado");
            resultado.Visibility = Visibility.Visible;
            resultado.Text = Idioma.De("Limpio a fondo…");
            var no = new List<string>();
            try
            {
                var antes = await Task.Run(() => FotoDeRam());
                if (demo) { demoLibre += demoCache * 9 / 10; demoCache /= 10; }
                else no = await Task.Run(() => Ram.AFondo());
                var f = await Task.Run(() => FotoDeRam());
                MostrarRam(f);
                resultado.Text = Idioma.De("La caché pasó de ") + Residuo.Texto(antes.Cache) + Idioma.De(" a ") + Residuo.Texto(f.Cache) + Idioma.De(". Memoria disponible: antes ") + Residuo.Texto(antes.Disponible) + Idioma.De(", ahora ") + Residuo.Texto(f.Disponible) + "."
                    + (no.Count == 0 ? "" : Idioma.De(" Windows no dejó ") + string.Join(Idioma.De(" ni "), no) + ".");
            }
            catch (Exception e)
            {
                if (!(e is InvalidOperationException) && !(e is System.ComponentModel.Win32Exception)) throw;
                resultado.Text = Idioma.De("No se pudo limpiar: ") + e.Message;
            }
            finally { giroMemoria.Gira = false; liberandoRam = false; }
        }
    }
}
