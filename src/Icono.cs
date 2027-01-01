using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SinixZero
{
    /// <summary>El icono de un programa, leído de su archivo sin detener la ventana. Mientras llega, o si no tiene, su inicial.</summary>
    public class Icono : FrameworkElement
    {
        public static readonly DependencyProperty RutaProperty = DependencyProperty.Register("Ruta", typeof(string), typeof(Icono), new FrameworkPropertyMetadata(null, (o, e) => ((Icono)o).Pedir()));
        public static readonly DependencyProperty NombreProperty = DependencyProperty.Register("Nombre", typeof(string), typeof(Icono), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));
        public string Ruta { get { return (string)GetValue(RutaProperty); } set { SetValue(RutaProperty, value); } }
        public string Nombre { get { return (string)GetValue(NombreProperty); } set { SetValue(NombreProperty, value); } }

        // Solo se usa desde el hilo de la ventana. Un null guardado significa que ese archivo no tiene icono.
        static readonly Dictionary<string, BitmapSource> leidos = new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);
        BitmapSource imagen;

        static Dispatcher cola;
        static Dispatcher Cola
        {
            get
            {
                if (cola != null) return cola;
                using (var listo = new ManualResetEvent(false))
                {
                    var t = new Thread(() => { cola = Dispatcher.CurrentDispatcher; listo.Set(); Dispatcher.Run(); }, 256 << 10) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
                    t.SetApartmentState(ApartmentState.STA);
                    t.Start();
                    listo.WaitOne();
                }
                return cola;
            }
        }

        public Icono() { Width = Height = 36; VerticalAlignment = VerticalAlignment.Center; Margin = new Thickness(0, 0, 16, 0); IsHitTestVisible = false; }

        void Pedir()
        {
            imagen = null;
            InvalidateVisual();
            string r = Ruta;
            if (string.IsNullOrEmpty(r) || leidos.TryGetValue(r, out imagen)) return;
            // Un solo hilo de fondo, y del tipo que pide el Explorador.
            Cola.BeginInvoke(new Action(() =>
            {
                var i = Leer(r);
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    leidos[r] = i;
                    if (Ruta != r) return;     // la fila ya muestra otro programa
                    imagen = i;
                    InvalidateVisual();
                }));
            }));
        }

        static BitmapSource Leer(string ruta)
        {
            var h = new IntPtr[1];
            int id;
            // Primero el dibujo del propio archivo. Si no lleva, como un acceso directo, el que le pone el Explorador.
            if (PrivateExtractIcons(ruta, 0, 64, 64, h, out id, 1, 0) != 1 || h[0] == IntPtr.Zero)
            {
                var d = new SHFILEINFO();
                if (SHGetFileInfo(ruta, 0, ref d, Marshal.SizeOf(typeof(SHFILEINFO)), 0x100) == IntPtr.Zero) return null;
                h[0] = d.Icono;
            }
            if (h[0] == IntPtr.Zero) return null;
            try
            {
                var b = Imaging.CreateBitmapSourceFromHIcon(h[0], Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                b.Freeze();
                return b;
            }
            finally { DestroyIcon(h[0]); }
        }

        protected override void OnRender(DrawingContext d)
        {
            var area = new Rect(0, 0, ActualWidth, ActualHeight);
            if (imagen != null) { area.Inflate(-2, -2); d.DrawImage(imagen, area); return; }
            d.DrawRoundedRectangle((Brush)FindResource("Realce"), null, area, 10, 10);
            string n = (Nombre ?? "").Trim();
            if (n == "") return;
            var t = new FormattedText(n.Substring(0, 1).ToUpper(), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI Variable Display, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 17, (Brush)FindResource("Acento"), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            d.DrawText(t, new Point((ActualWidth - t.Width) / 2, (ActualHeight - t.Height) / 2));
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct SHFILEINFO
        {
            public IntPtr Icono; public int Indice, Atributos;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Nombre;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string Tipo;
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string ruta, int a, ref SHFILEINFO d, int tam, int que);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int PrivateExtractIcons(string ruta, int cual, int x, int y, IntPtr[] h, out int id, int n, int o);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    }
}
