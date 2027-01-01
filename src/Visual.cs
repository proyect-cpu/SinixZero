using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace SinixZero
{
    /// <summary>
    /// El logo: un cero partido por su barra. Las dos mitades se deslizan y forman la S de Sinix.
    /// </summary>
    public class Marca : FrameworkElement
    {
        public static readonly DependencyProperty AbiertoProperty = DependencyProperty.Register("Abierto", typeof(double), typeof(Marca),
            new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

        protected override void OnRender(DrawingContext d)
        {
            Dibujar(d, new Rect(0, 0, ActualWidth, ActualHeight), (double)GetValue(AbiertoProperty), (Brush)FindResource("MarcaA"), (Brush)FindResource("MarcaB"));
        }

        double parte = 1;
        /// <summary>Lo que falta para llegar a cero, de 1 a 0: las dos mitades se juntan hasta cerrarlo.</summary>
        public void Cerrar(double falta)
        {
            if (Math.Abs(parte - falta) < 0.001) return;
            parte = falta;
            BeginAnimation(AbiertoProperty, new DoubleAnimation(falta, TimeSpan.FromMilliseconds(Animacion.Activa ? 900 : 0)) { EasingFunction = Animacion.Suave });
        }

        public void Dibujarse()
        {
            if (Animacion.Activa) BeginAnimation(AbiertoProperty, new DoubleAnimation(-1.2, parte, TimeSpan.FromMilliseconds(1100)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 } });
        }

        public static void Dibujar(DrawingContext d, Rect r, double abierto, Brush a, Brush b)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            var c = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
            double u = Math.Min(r.Width / 0.86, r.Height);
            double rx = u * 0.335, ry = u * 0.415, g = u * 0.165;
            var anillo = Geometry.Combine(new EllipseGeometry(c, rx, ry), new EllipseGeometry(c, rx - g, ry - g), GeometryCombineMode.Exclude, null);
            // La barra del cero sube hacia la derecha.
            var barra = new Vector(0.5, -0.866);
            var normal = new Vector(0.866, 0.5);
            double hueco = u * 0.035, paso = u * 0.085 * abierto;
            foreach (int lado in new[] { -1, 1 })
            {
                var p = c + normal * (hueco * lado);
                var mitad = new StreamGeometry();
                using (var x = mitad.Open())
                {
                    x.BeginFigure(p - barra * u * 2, true, true);
                    x.PolyLineTo(new[] { p + barra * u * 2, p + barra * u * 2 + normal * (u * 2 * lado), p - barra * u * 2 + normal * (u * 2 * lado) }, false, false);
                }
                var t = barra * (-lado * paso);
                d.DrawGeometry(lado < 0 ? a : b, null, Geometry.Combine(anillo, mitad, GeometryCombineMode.Intersect, new TranslateTransform(t.X, t.Y)));
            }
        }

        public static LinearGradientBrush Degradado(string de, string a)
        {
            return new LinearGradientBrush((Color)ColorConverter.ConvertFromString(de), (Color)ColorConverter.ConvertFromString(a), 60);
        }

        /// <summary>Icono de la app: la marca sobre una pieza oscura.</summary>
        public static BitmapSource Icono(int lado)
        {
            var v = new DrawingVisual();
            using (var d = v.RenderOpen())
            {
                double m = lado >= 48 ? lado * 0.04 : 0;
                var pieza = new Rect(m, m, lado - 2 * m, lado - 2 * m);
                d.DrawRoundedRectangle(Degradado("#17345C", "#070C18"), null, pieza, lado * 0.22, lado * 0.22);
                double b = lado * (lado >= 48 ? 0.07 : -0.02);
                Dibujar(d, new Rect(b, b, lado - 2 * b, lado - 2 * b), 1, Degradado("#5CFFE0", "#1FC8F0"), Degradado("#3FA9FF", "#7A6BFF"));
            }
            var r = new RenderTargetBitmap(lado, lado, 96, 96, PixelFormats.Pbgra32);
            r.Render(v);
            return r;
        }

        /// <summary>Escribe el .ico con todos los tamaños que usa Windows.</summary>
        public static void GuardarIcono(string archivo)
        {
            var lados = new[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            var fotos = lados.Select(l =>
            {
                var p = new PngBitmapEncoder();
                p.Frames.Add(BitmapFrame.Create(Icono(l)));
                using (var m = new MemoryStream()) { p.Save(m); return m.ToArray(); }
            }).ToList();
            using (var w = new BinaryWriter(File.Create(archivo)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)lados.Length);
                int inicio = 6 + 16 * lados.Length;
                for (int i = 0; i < lados.Length; i++)
                {
                    w.Write((byte)(lados[i] % 256)); w.Write((byte)(lados[i] % 256)); w.Write((short)0);
                    w.Write((short)1); w.Write((short)32); w.Write(fotos[i].Length); w.Write(inicio);
                    inicio += fotos[i].Length;
                }
                foreach (var f in fotos) w.Write(f);
            }
        }
    }

    /// <summary>El cero de SinixZero: su trazo se cierra a medida que quedan menos cosas por quitar.</summary>
    public class Cero : FrameworkElement
    {
        public static readonly DependencyProperty HechoProperty = Prop("Hecho");
        public static readonly DependencyProperty VueltaProperty = Prop("Vuelta");
        public static readonly DependencyProperty PulsoProperty = Prop("Pulso");
        public double Hecho { get { return (double)GetValue(HechoProperty); } set { SetValue(HechoProperty, value); } }
        public double Grosor { get; set; }
        bool gira;
        int piezas;
        /// <summary>Con más de una, el cero se compone de piezas: una por cada cosa que hay que hacer.</summary>
        public int Piezas { get { return piezas; } set { if (piezas != value) { piezas = value; InvalidateVisual(); } } }

        double escalaCache;
        void Guardar() { CacheMode = IsVisible && escalaCache > 0 ? new BitmapCache(escalaCache) { SnapsToDevicePixels = true } : null; }

        /// <summary>Se guarda dibujado: con el degradado y los halos, calcularlo en cada paso de la rueda costaba más que toda la página.</summary>
        public Cero()
        {
            Loaded += delegate
            {
                var f = PresentationSource.FromVisual(this);
                escalaCache = f == null ? 1 : f.CompositionTarget.TransformToDevice.M11;
                Guardar();
            };
            // Hay uno por página: el de las que no se ven no tiene por qué ocupar memoria.
            IsVisibleChanged += delegate { Guardar(); };
        }

        static DependencyProperty Prop(string n)
        {
            return DependencyProperty.Register(n, typeof(double), typeof(Cero), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        }

        /// <summary>Mientras se analiza, el trazo da vueltas en vez de medir.</summary>
        public bool Gira
        {
            get { return gira; }
            set
            {
                if (gira == value) return;
                gira = value;
                BeginAnimation(VueltaProperty, gira && Animacion.Activa ? new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever } : null);
                InvalidateVisual();
            }
        }

        /// <summary>Ondas que salen del cero al terminar algo.</summary>
        public void Celebrar()
        {
            if (Animacion.Activa) BeginAnimation(PulsoProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(1500)) { EasingFunction = Animacion.Suave, FillBehavior = FillBehavior.Stop });
        }

        protected override void OnRender(DrawingContext d)
        {
            var c = new Point(ActualWidth / 2, ActualHeight / 2);
            double rx = c.X - Grosor / 2, ry = c.Y - Grosor / 2;
            if (rx <= 0 || ry <= 0) return;
            // Con pocas, los trozos parecían pegados encima: queda mejor el aro entero.
            bool trozos = piezas >= 12 && !gira;
            if (!trozos || Hecho >= 1) d.DrawEllipse(null, new Pen((Brush)FindResource("Pista"), Grosor), c, rx, ry);
            double pulso = (double)GetValue(PulsoProperty);
            if (pulso > 0)
            {
                var acento = (Brush)FindResource("Acento");
                for (int i = 0; i < 3; i++)
                {
                    double p = Math.Max(0, Math.Min(1, pulso * 1.5 - i * 0.22));
                    if (p <= 0 || p >= 1) continue;
                    d.PushOpacity((1 - p) * 0.8);
                    d.DrawEllipse(null, new Pen(acento, 3 * (1 - p) + 0.5), c, rx + Grosor / 2 + 50 * p, ry + Grosor / 2 + 50 * p);
                    d.Pop();
                }
            }
            if (trozos && Hecho < 1) { Trozos(d, c, rx, ry); return; }
            double h = gira ? 0.3 : Math.Max(0, Math.Min(1, Hecho)), v = gira ? (double)GetValue(VueltaProperty) : 0;
            if (h <= 0) return;
            var brillo = (Brush)FindResource("Brillo");
            Geometry g;
            if (h >= 1) g = new EllipseGeometry(c, rx, ry);
            else
            {
                Func<double, Point> en = t => new Point(c.X + rx * Math.Sin(t * 2 * Math.PI), c.Y - ry * Math.Cos(t * 2 * Math.PI));
                var s = new StreamGeometry();
                using (var x = s.Open())
                {
                    x.BeginFigure(en(v), false, false);
                    x.ArcTo(en(v + h), new Size(rx, ry), 0, h > 0.5, SweepDirection.Clockwise, true, true);
                }
                g = s;
            }
            // Halo: dos trazos más anchos y tenues. Mucho más barato que un desenfoque.
            foreach (var halo in new[] { 2.1, 1.5 })
            {
                d.PushOpacity(0.1);
                d.DrawGeometry(null, Trazo(brillo, Grosor * halo), g);
                d.Pop();
            }
            d.DrawGeometry(null, Trazo(brillo, Grosor), g);
        }

        void Trozos(DrawingContext d, Point c, double rx, double ry)
        {
            var listo = new StreamGeometry();
            var falta = new StreamGeometry();
            Func<double, double, Point> en = (t, r) => new Point(c.X + (rx + r) * Math.Sin(t * 2 * Math.PI), c.Y - (ry + r) * Math.Cos(t * 2 * Math.PI));
            // La misma separación en puntos, haya las piezas que haya.
            double hueco = Math.Min(0.35, Grosor * 0.16 * piezas / (Math.PI * (rx + ry)));
            int curva = Math.Max(1, 60 / piezas);     // con pocas piezas, cada una necesita más puntos para verse redonda
            using (var a = listo.Open())
            using (var b = falta.Open())
                for (int i = 0; i < piezas; i++)
                {
                    bool hecha = i < Math.Round(Hecho * piezas);
                    double m = Grosor / 2;
                    var x = hecha ? a : b;
                    var puntos = Enumerable.Range(0, curva + 1).Select(k => (i + hueco / 2 + (1 - hueco) * k / curva) / piezas).ToList();
                    x.BeginFigure(en(puntos[0], m), true, true);
                    x.PolyLineTo(puntos.Skip(1).Select(t => en(t, m)).Concat(puntos.AsEnumerable().Reverse().Select(t => en(t, -m))).ToList(), false, false);
                }
            // Un solo degradado para todo el cero, no uno por grupo de piezas: lo que falta es el mismo color, apagado.
            var brillo = ((LinearGradientBrush)FindResource("Brillo")).Clone();
            brillo.MappingMode = BrushMappingMode.Absolute;
            brillo.StartPoint = new Point(c.X - rx, c.Y - ry);
            brillo.EndPoint = new Point(c.X + rx, c.Y + ry);
            d.PushOpacity(0.28);
            d.DrawGeometry(brillo, null, falta);
            d.Pop();
            d.DrawGeometry(brillo, null, listo);
        }

        static Pen Trazo(Brush b, double grosor)
        {
            return new Pen(b, grosor) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        }
    }

    /// <summary>
    /// Dos luces que recorren una línea fina alrededor del cero.
    /// Cada una redibuja solo su arco: el procesador pinta poco más que lo que se mueve.
    /// </summary>
    public class Orbita : Grid
    {
        class Luz : FrameworkElement
        {
            public static readonly DependencyProperty GiroProperty = DependencyProperty.Register("Giro", typeof(double), typeof(Luz), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
            const int Tramos = 20;
            public double Rx, Ry, Largo, Ancho;     // Largo: parte de la vuelta que ocupa la cola
            public string Tono;
            Pen[] trazos;
            Brush punto, brillo;

            public void Repintar() { trazos = null; InvalidateVisual(); }

            // Los colores ya llevan la transparencia: así no hace falta mezclar capas en cada imagen.
            void Preparar()
            {
                var tono = (Brush)FindResource(Tono);
                var b = tono as LinearGradientBrush;
                Color c = b != null ? b.GradientStops[0].Color : ((SolidColorBrush)tono).Color;
                trazos = Enumerable.Range(1, Tramos).Select(k =>
                {
                    double f = k / (double)Tramos;
                    var p = new Pen(new SolidColorBrush(Color.FromArgb((byte)(f * f * 242), c.R, c.G, c.B)), Ancho * (0.35 + 0.65 * f));
                    p.Freeze();
                    return p;
                }).ToArray();
                punto = new SolidColorBrush(c);
                punto.Freeze();
                brillo = new RadialGradientBrush(Color.FromArgb(128, c.R, c.G, c.B), Color.FromArgb(0, c.R, c.G, c.B));
                brillo.Freeze();
            }

            protected override void OnRender(DrawingContext d)
            {
                if (trazos == null) Preparar();
                double cx = ActualWidth / 2, cy = ActualHeight / 2, giro = (double)GetValue(GiroProperty) * Math.PI / 180, paso = Largo * 2 * Math.PI / Tramos;
                Func<double, Point> en = t => new Point(cx + Rx * Math.Sin(giro + t), cy - Ry * Math.Cos(giro + t));
                var de = en(0);
                for (int k = 0; k < Tramos; k++)
                {
                    var a = en((k + 1) * paso);
                    d.DrawLine(trazos[k], de, a);
                    de = a;
                }
                d.DrawEllipse(brillo, null, de, Ancho * 4.5, Ancho * 4.5);
                d.DrawEllipse(punto, null, de, Ancho * 0.62, Ancho * 0.62);
            }
        }

        readonly List<Luz> luces = new List<Luz>();
        bool viva;

        /// <param name="alto">Medio alto del cero. El ancho se aplasta para seguir su forma.</param>
        public Orbita(double ancho, double alto)
        {
            IsHitTestVisible = false;
            Width = ancho * 2.7;
            Height = alto * 2.7;
            Margin = new Thickness(-200);
            var linea = new Ellipse { Width = ancho * 2.34, Height = alto * 2.34, StrokeThickness = 1, Opacity = 0.16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            linea.SetResourceReference(Shape.StrokeProperty, "Acento");
            Children.Add(linea);
            Poner(new Luz { Rx = ancho * 1.17, Ry = alto * 1.17, Tono = "Acento", Largo = 0.17, Ancho = 3 }, 0);
            Poner(new Luz { Rx = ancho * 1.17, Ry = alto * 1.17, Tono = "MarcaB", Largo = 0.12, Ancho = 2.4 }, 200);
        }

        void Poner(Luz l, double giro)
        {
            l.SetValue(Luz.GiroProperty, giro);
            luces.Add(l);
            Children.Add(l);
        }

        public void Repintar() { foreach (var l in luces) l.Repintar(); }

        /// <summary>
        /// Media vuelta larga que frena sola. Girar sin parar gastaba medio núcleo, porque cada imagen repinta
        /// todo lo que hay debajo de las colas.
        /// </summary>
        public void Girar()
        {
            if (viva || !Animacion.Activa) return;
            viva = true;
            foreach (var l in luces)
            {
                double g = (double)l.GetValue(Luz.GiroProperty);
                var a = new DoubleAnimation(g, g + 200, TimeSpan.FromSeconds(2.4)) { EasingFunction = Animacion.Suave };
                if (l == luces[0]) a.Completed += delegate { Parar(); };
                l.BeginAnimation(Luz.GiroProperty, a);
            }
        }

        public void Parar()
        {
            if (!viva) return;
            viva = false;
            foreach (var l in luces)
            {
                double g = (double)l.GetValue(Luz.GiroProperty) % 360;
                l.BeginAnimation(Luz.GiroProperty, null);
                l.SetValue(Luz.GiroProperty, g);
            }
        }
    }

    /// <summary>
    /// Luces suaves detrás de la portada. Están quietas: moverlas obligaba a repintar toda la portada
    /// y costaba más que el resto de la app junta.
    /// </summary>
    public class Aurora : FrameworkElement
    {
        // Se guarda pintado a su tamaño exacto, con el fondo y las esquinas: al deslizar solo hay que copiarlo.
        // Estirar una versión pequeña costaba el doble de tiempo por imagen y daba tirones con la batería.
        BitmapSource foto;

        public Aurora() { IsHitTestVisible = false; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor); SizeChanged += delegate { Repintar(); }; }

        public void Repintar() { foto = null; InvalidateVisual(); }

        protected override void OnRender(DrawingContext d)
        {
            if (ActualWidth < 1 || ActualHeight < 1) return;
            if (foto == null) foto = Pintar();
            d.DrawImage(foto, new Rect(RenderSize));
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true, CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr CreateFileMapping(IntPtr f, IntPtr s, int modo, int alto, int bajo, string n);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr MapViewOfFile(IntPtr m, int modo, int alto, int bajo, IntPtr tam);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool UnmapViewOfFile(IntPtr p);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

        /// <summary>
        /// Se calcula a mano en vez de pedírselo a WPF, que tardaba 160 ms: se nota al abrir, al cambiar de tema
        /// y al estirar la ventana.
        /// </summary>
        BitmapSource Pintar()
        {
            var fuente = PresentationSource.FromVisual(this);
            double escala = fuente == null ? 1 : fuente.CompositionTarget.TransformToDevice.M11;
            int an = Math.Max(1, (int)Math.Round(ActualWidth * escala)), al = Math.Max(1, (int)Math.Round(ActualHeight * escala));
            var heroe = (LinearGradientBrush)FindResource("Heroe");
            Color de = heroe.GradientStops[0].Color, a = heroe.GradientStops[1].Color;
            double gx = (heroe.EndPoint.X - heroe.StartPoint.X) * an, gy = (heroe.EndPoint.Y - heroe.StartPoint.Y) * al, largo = gx * gx + gy * gy;
            // Centro (de 0 a 1) y tamaño de cada luz
            var luz = new[] { "Luz1", "Luz2", "Luz3" }.Select(n => ((RadialGradientBrush)FindResource(n)).GradientStops[0].Color).ToArray();
            double[] cx = { 0.12 * an, 0.62 * an, an }, cy = { 0.2 * al, al, 0 }, lado = { 560 * escala, 640 * escala, 520 * escala };
            double radio = 19 * escala;
            // El color cambia despacio: se calcula cada 8 puntos y entre medias se reparte.
            const int P = 8;
            int ga = an / P + 2;
            var arriba = new float[ga * 3];
            var abajo = new float[ga * 3];
            Action<float[], int> fila = (f, y) =>
            {
                for (int i = 0, o = 0; i < ga; i++)
                {
                    double x = i * P, t = Math.Max(0, Math.Min(1, (x * gx + y * gy) / largo));
                    double r = de.R + (a.R - de.R) * t, g = de.G + (a.G - de.G) * t, b = de.B + (a.B - de.B) * t;
                    for (int k = 0; k < 3; k++)
                    {
                        double dx = (x - cx[k]) / (lado[k] * 0.5), dy = (y - cy[k]) / (lado[k] * 0.4), d = dx * dx + dy * dy;
                        if (d >= 1) continue;
                        double m = (1 - Math.Sqrt(d)) * luz[k].A / 255;
                        r += (luz[k].R - r) * m; g += (luz[k].G - g) * m; b += (luz[k].B - b) * m;
                    }
                    f[o++] = (float)r; f[o++] = (float)g; f[o++] = (float)b;
                }
            };
            // Se escribe directamente en la memoria que usará WPF. Con una matriz quedaban tres copias: 12 MB en vez de 4.
            int bytes = an * al * 4;
            IntPtr seccion = CreateFileMapping(new IntPtr(-1), IntPtr.Zero, 4, 0, bytes, null), base_ = seccion == IntPtr.Zero ? IntPtr.Zero : MapViewOfFile(seccion, 2, 0, 0, IntPtr.Zero);
            if (base_ == IntPtr.Zero) { if (seccion != IntPtr.Zero) CloseHandle(seccion); throw new System.ComponentModel.Win32Exception(); }
            try
            {
                var puntos = new int[an];
                fila(abajo, 0);
                for (int y = 0; y < al; y++)
                {
                    if (y % P == 0) { var q = arriba; arriba = abajo; abajo = q; fila(abajo, y + P); }
                    float v = (y % P) / (float)P;
                    int n = 0;
                    for (int i = 0, o = 0; i * P < an; i++, o += 3)
                    {
                        // En coma fija: 16 bits de decimales.
                        int r = (int)((arriba[o] + (abajo[o] - arriba[o]) * v) * 65536), g = (int)((arriba[o + 1] + (abajo[o + 1] - arriba[o + 1]) * v) * 65536), b = (int)((arriba[o + 2] + (abajo[o + 2] - arriba[o + 2]) * v) * 65536);
                        int dr = ((int)((arriba[o + 3] + (abajo[o + 3] - arriba[o + 3]) * v) * 65536) - r) / P, dg = ((int)((arriba[o + 4] + (abajo[o + 4] - arriba[o + 4]) * v) * 65536) - g) / P, db = ((int)((arriba[o + 5] + (abajo[o + 5] - arriba[o + 5]) * v) * 65536) - b) / P;
                        for (int fin = Math.Min(n + P, an); n < fin; n++, r += dr, g += dg, b += db)
                            puntos[n] = -16777216 | r & 0xFF0000 | g >> 8 & 0xFF00 | b >> 16;
                    }
                    // Las cuatro esquinas, redondeadas.
                    double ey = radio - Math.Min(y, al - 1 - y) - 0.5;
                    for (int x = 0; ey > 0 && x < radio && x < an; x++)
                    {
                        double ex = radio - x - 0.5, cubre = ex > 0 ? Math.Max(0, Math.Min(1, radio - Math.Sqrt(ex * ex + ey * ey) + 0.5)) : 1;
                        if (cubre >= 1) continue;
                        foreach (int e in new[] { x, an - 1 - x })
                        {
                            int c = puntos[e];
                            puntos[e] = (int)(255 * cubre) << 24 | (int)((c >> 16 & 255) * cubre) << 16 | (int)((c >> 8 & 255) * cubre) << 8 | (int)((c & 255) * cubre);
                        }
                    }
                    System.Runtime.InteropServices.Marshal.Copy(puntos, 0, IntPtr.Add(base_, y * an * 4), an);
                }
                var s = System.Windows.Interop.Imaging.CreateBitmapSourceFromMemorySection(seccion, an, al, PixelFormats.Pbgra32, an * 4, 0);
                s.Freeze();
                return s;
            }
            finally { UnmapViewOfFile(base_); CloseHandle(seccion); }     // la imagen se queda con su propia referencia
        }
    }

    /// <summary>Movimientos de la interfaz. Se quitan con el botón de la barra lateral.</summary>
    public static class Animacion
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct ENTRADA { public uint Tam, Hora; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetLastInputInfo(ref ENTRADA e);

        /// <summary>Milisegundos desde la última vez que se movió el ratón o se pulsó una tecla.</summary>
        public static long HaceQueTocaste()
        {
            var e = new ENTRADA { Tam = 8 };
            return GetLastInputInfo(ref e) ? unchecked((uint)Environment.TickCount - e.Hora) : long.MaxValue;
        }

        public static readonly IEasingFunction Suave = new CubicEase { EasingMode = EasingMode.EaseOut };
        public static bool? Elegida;
        public static bool Activa { get { return Elegida ?? true; } }

        /// <summary>Hace correr un número hasta su valor.</summary>
        public static void Contar(TextBlock t, double desde, double hasta, Func<double, string> texto)
        {
            var marca = new object();
            t.Tag = marca;
            if (!Activa || desde == hasta) { t.Text = texto(hasta); return; }
            var reloj = Stopwatch.StartNew();
            EventHandler paso = null;
            paso = delegate
            {
                double p = Math.Min(1, reloj.ElapsedMilliseconds / 800.0);
                if (t.Tag != marca) { CompositionTarget.Rendering -= paso; return; }
                t.Text = texto(p >= 1 ? hasta : desde + (hasta - desde) * (1 - Math.Pow(1 - p, 3)));
                if (p >= 1) CompositionTarget.Rendering -= paso;
            };
            CompositionTarget.Rendering += paso;
        }

        public static BitmapSource Foto(FrameworkElement raiz, Brush fondo)
        {
            var v = new DrawingVisual();
            var area = new Rect(0, 0, raiz.ActualWidth, raiz.ActualHeight);
            using (var d = v.RenderOpen())
            {
                d.DrawRectangle(fondo, null, area);
                d.DrawRectangle(new VisualBrush(raiz) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = area }, null, area);
            }
            var r = new RenderTargetBitmap((int)area.Width, (int)area.Height, 96, 96, PixelFormats.Pbgra32);
            r.Render(v);
            return r;
        }
    }
}
