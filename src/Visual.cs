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

        /// <summary>Se guarda dibujado: con el degradado y los halos, calcularlo en cada paso de la rueda costaba más que toda la página.</summary>
        public Cero()
        {
            Loaded += delegate
            {
                var f = PresentationSource.FromVisual(this);
                CacheMode = new BitmapCache(f == null ? 1 : f.CompositionTarget.TransformToDevice.M11) { SnapsToDevicePixels = true };
            };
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
            bool trozos = piezas > 1 && !gira;
            d.DrawEllipse(null, new Pen((Brush)FindResource(trozos ? "Superficie" : "Pista"), trozos ? Grosor + 1 : Grosor), c, rx, ry);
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
            int curva = Math.Max(1, 60 / piezas);     // con pocas piezas, cada una necesita más puntos para verse redonda
            using (var a = listo.Open())
            using (var b = falta.Open())
                for (int i = 0; i < piezas; i++)
                {
                    bool hecha = i < Math.Round(Hecho * piezas);
                    double m = hecha ? Grosor / 2 : Grosor * 0.26;
                    var x = hecha ? a : b;
                    var puntos = Enumerable.Range(0, curva + 1).Select(k => (i + 0.14 + 0.72 * k / curva) / piezas).ToList();
                    x.BeginFigure(en(puntos[0], m), true, true);
                    x.PolyLineTo(puntos.Skip(1).Select(t => en(t, m)).Concat(puntos.AsEnumerable().Reverse().Select(t => en(t, -m))).ToList(), false, false);
                }
            d.DrawGeometry((Brush)FindResource("Suave"), null, falta);
            d.DrawGeometry((Brush)FindResource("Brillo"), null, listo);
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
            const int Tramos = 40;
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

        public bool Viva
        {
            set
            {
                if (viva == value) return;
                viva = value;
                foreach (var l in luces)
                {
                    double g = (double)l.GetValue(Luz.GiroProperty) % 360;
                    l.BeginAnimation(Luz.GiroProperty, viva ? new DoubleAnimation(g, g + 360, TimeSpan.FromSeconds(12)) { RepeatBehavior = RepeatBehavior.Forever } : null);
                    l.SetValue(Luz.GiroProperty, g);
                }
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

        BitmapSource Pintar()
        {
            var fuente = PresentationSource.FromVisual(this);
            double escala = fuente == null ? 1 : fuente.CompositionTarget.TransformToDevice.M11;
            var v = new DrawingVisual();
            using (var d = v.RenderOpen())
            {
                var forma = new RectangleGeometry(new Rect(RenderSize), 19, 19);
                d.DrawGeometry((Brush)FindResource("Heroe"), null, forma);
                d.PushClip(forma);
                // Color, centro (de 0 a 1), tamaño
                Luz(d, "Luz1", 0.12, 0.2, 560); Luz(d, "Luz2", 0.62, 1.0, 640); Luz(d, "Luz3", 1.0, 0.0, 520);
            }
            var b = new RenderTargetBitmap((int)Math.Round(ActualWidth * escala), (int)Math.Round(ActualHeight * escala), 96 * escala, 96 * escala, PixelFormats.Pbgra32);
            b.Render(v);
            // El lienzo de dibujo guarda dos copias. Se pasa a una imagen normal y se suelta.
            int fila = b.PixelWidth * 4;
            var puntos = new byte[fila * b.PixelHeight];
            b.CopyPixels(puntos, fila, 0);
            var f = BitmapSource.Create(b.PixelWidth, b.PixelHeight, b.DpiX, b.DpiY, PixelFormats.Pbgra32, null, puntos, fila);
            f.Freeze();
            return f;
        }

        void Luz(DrawingContext d, string color, double x, double y, double lado)
        {
            d.DrawEllipse((Brush)FindResource(color), null, new Point(ActualWidth * x, ActualHeight * y), lado / 2, lado * 0.4);
        }
    }

    /// <summary>Movimientos de la interfaz. Se quitan con el botón de la barra lateral.</summary>
    public static class Animacion
    {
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
