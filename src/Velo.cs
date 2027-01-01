using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace SinixZero
{
    /// <summary>
    /// Pasa de una vista a otra sin repintarla en cada imagen: pone encima una foto de la vista anterior y la retira.
    /// La foto la mueve el compositor de Windows, que ya está siempre en marcha, así que va al ritmo de la pantalla
    /// y casi no usa el procesador. La vista nueva se dibuja una sola vez, debajo.
    /// </summary>
    public sealed class Velo
    {
        static Velo actual;

        IntPtr ventana, mapa, lienzo, viejo;
        int x, y, ancho, alto, listo;
        Window duena;
        volatile bool fin;

        /// <param name="zona">Lo que cambia.</param>
        /// <param name="lado">Hacia dónde se va la vista anterior, en puntos.</param>
        /// <param name="centro">Si se indica, la vista nueva se abre en círculo desde ahí en vez de fundirse.</param>
        public static void Cambiar(Window w, FrameworkElement zona, Action cambio, int dura = 240, Vector lado = default(Vector), Point? centro = null)
        {
            if (actual != null) actual.Quitar();
            var v = new Velo();
            if (!Animacion.Activa || !v.Poner(w, zona)) { v.Quitar(); cambio(); return; }
            actual = v;
            try { cambio(); }
            catch { v.Quitar(); throw; }
            double e = Escala(w);
            Point? c = centro == null ? (Point?)null : new Point(centro.Value.X * e, centro.Value.Y * e);
            // La segunda imagen significa que la primera, con la vista nueva, ya está en pantalla.
            int imagenes = 0;
            EventHandler alPintar = null;
            alPintar = delegate
            {
                if (++imagenes < 2 && !v.fin) return;
                CompositionTarget.Rendering -= alPintar;
                if (!v.fin) ThreadPool.QueueUserWorkItem(delegate { v.Retirar(dura, lado * e, c); });
            };
            CompositionTarget.Rendering += alPintar;
        }

        static double Escala(Visual v)
        {
            var p = PresentationSource.FromVisual(v);
            return p == null ? 1 : p.CompositionTarget.TransformToDevice.M11;
        }

        bool Poner(Window w, FrameworkElement zona)
        {
            IntPtr h = new WindowInteropHelper(w).Handle;
            if (h == IntPtr.Zero || !w.IsVisible || w.WindowState == WindowState.Minimized || zona.ActualWidth < 1 || !zona.IsVisible) return false;
            double e = Escala(w);
            var p = zona.PointToScreen(new Point());
            x = (int)p.X; y = (int)p.Y;
            ancho = (int)Math.Ceiling(zona.ActualWidth * e); alto = (int)Math.Ceiling(zona.ActualHeight * e);
            var esquina = new PUNTO { X = x, Y = y };
            ScreenToClient(h, ref esquina);
            IntPtr dc = GetDC(h);
            lienzo = CreateCompatibleDC(dc);
            mapa = CreateCompatibleBitmap(dc, ancho, alto);
            viejo = SelectObject(lienzo, mapa);
            bool bien = mapa != IntPtr.Zero && BitBlt(lienzo, 0, 0, ancho, alto, dc, esquina.X, esquina.Y, 0x00CC0020);
            ReleaseDC(h, dc);
            if (!bien) return false;
            // Capa, transparente al ratón, sin foco y sin botón en la barra de tareas.
            ventana = CreateWindowEx(0x80000 | 0x20 | 0x8000000 | 0x80, "Static", "", unchecked((int)0x80000000), x, y, ancho, alto, h, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (ventana == IntPtr.Zero || !Pintar(255, 0, 0, true)) return false;
            ShowWindow(ventana, 8);
            duena = w;
            w.LocationChanged += AlMover;
            w.SizeChanged += AlMover;
            w.Closed += AlMover;
            return true;
        }

        void AlMover(object o, EventArgs e) { Quitar(); }

        bool Pintar(byte opaco, int dx, int dy, bool foto)
        {
            var sitio = new PUNTO { X = x + dx, Y = y + dy };
            var cero = new PUNTO();
            var tam = new PUNTO { X = ancho, Y = alto };
            var mezcla = opaco << 16;
            return foto ? UpdateLayeredWindow(ventana, IntPtr.Zero, ref sitio, ref tam, lienzo, ref cero, 0, ref mezcla, 2)
                : UpdateLayeredWindow(ventana, IntPtr.Zero, ref sitio, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, ref mezcla, 2);
        }

        void Retirar(int dura, Vector lado, Point? centro)
        {
            var reloj = Stopwatch.StartNew();
            double lejos = centro == null ? 0 : Math.Sqrt((double)ancho * ancho + (double)alto * alto);
            while (!fin)
            {
                double t = Math.Min(1, reloj.Elapsed.TotalMilliseconds / dura);
                if (centro == null)
                {
                    double s = 1 - Math.Pow(1 - t, 3);
                    Pintar((byte)(255 * (1 - s)), (int)(lado.X * s), (int)(lado.Y * s), false);
                }
                else
                {
                    double s = t * t * (3 - 2 * t), r = lejos * s;
                    IntPtr todo = CreateRectRgn(0, 0, ancho, alto), hueco = CreateEllipticRgn((int)(centro.Value.X - r), (int)(centro.Value.Y - r), (int)(centro.Value.X + r), (int)(centro.Value.Y + r));
                    CombineRgn(todo, todo, hueco, 4);
                    DeleteObject(hueco);
                    if (SetWindowRgn(ventana, todo, true) == 0) DeleteObject(todo);     // si va bien, la región pasa a ser de Windows
                }
                if (t >= 1) break;
                if (DwmFlush() != 0) Thread.Sleep(8);
            }
            var app = Application.Current;
            if (app != null) app.Dispatcher.BeginInvoke(new Action(Quitar));
        }

        void Quitar()
        {
            fin = true;
            if (Interlocked.Exchange(ref listo, 1) != 0) return;
            if (actual == this) actual = null;
            if (duena != null) { duena.LocationChanged -= AlMover; duena.SizeChanged -= AlMover; duena.Closed -= AlMover; }
            if (ventana != IntPtr.Zero) DestroyWindow(ventana);
            if (lienzo != IntPtr.Zero) { SelectObject(lienzo, viejo); DeleteDC(lienzo); }
            if (mapa != IntPtr.Zero) DeleteObject(mapa);
        }

        [StructLayout(LayoutKind.Sequential)] struct PUNTO { public int X, Y; }
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref PUNTO p);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(int a, string clase, string titulo, int b, int x, int y, int an, int al, IntPtr p, IntPtr m, IntPtr i, IntPtr d);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr r, bool pinta);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr pantalla, ref PUNTO sitio, ref PUNTO tam, IntPtr dc, ref PUNTO origen, int clave, ref int mezcla, int que);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr pantalla, ref PUNTO sitio, IntPtr tam, IntPtr dc, IntPtr origen, int clave, ref int mezcla, int que);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int an, int al);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr a, int x, int y, int an, int al, IntPtr de, int dx, int dy, int que);
        [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int a, int b, int c, int d);
        [DllImport("gdi32.dll")] static extern IntPtr CreateEllipticRgn(int a, int b, int c, int d);
        [DllImport("gdi32.dll")] static extern int CombineRgn(IntPtr r, IntPtr a, IntPtr b, int que);
        [DllImport("dwmapi.dll")] static extern int DwmFlush();
    }
}
