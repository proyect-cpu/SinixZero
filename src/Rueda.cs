using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace SinixZero
{
    /// <summary>
    /// La rueda del ratón desliza en vez de dar saltos, y solo se dibuja la franja que aparece:
    /// el resto ya está pintado y WPF lo mueve en bloque. Para eso cada paso cae en un píxel entero.
    /// </summary>
    public sealed class Rueda
    {
        readonly ScrollViewer visor;
        double meta, sitio;
        readonly Stopwatch reloj = new Stopwatch();
        double antes, pedido;
        volatile bool rueda;

        Rueda(ScrollViewer v) { visor = v; }

        /// <summary>Vale para todos los que haya dentro, también los que aparezcan luego.</summary>
        public static void Poner()
        {
            EventManager.RegisterClassHandler(typeof(ScrollViewer), UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler((o, e) => { var r = De((ScrollViewer)o); if (r != null) r.AlGirar(o, e); }));
            EventManager.RegisterClassHandler(typeof(ScrollViewer), ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((o, e) => { var r = De((ScrollViewer)o); if (r != null) r.AlCambiar(o, e); }));
        }

        static Rueda De(ScrollViewer v)
        {
            if (v.TemplatedParent is TextBox) return null;
            var r = v.Tag as Rueda;
            if (r == null) v.Tag = r = new Rueda(v);
            return r;
        }

        void AlCambiar(object o, ScrollChangedEventArgs e)
        {
            if (e.OriginalSource != visor) return;
            // La barra, el teclado o un cambio de página mandan sobre el deslizamiento.
            if (rueda && Math.Abs(visor.VerticalOffset - pedido) > 2) { Parar(); }
        }

        void AlGirar(object o, MouseWheelEventArgs e)
        {
            if (e.Handled || visor.ScrollableHeight <= 0 || Keyboard.Modifiers != ModifierKeys.None) return;
            e.Handled = true;
            if (!rueda) meta = sitio = pedido = visor.VerticalOffset;
            meta = Math.Max(0, Math.Min(visor.ScrollableHeight, meta - e.Delta * 0.9));
            if (!Animacion.Activa) { visor.ScrollToVerticalOffset(meta); return; }
            if (rueda) return;
            rueda = true;
            reloj.Restart();
            antes = 0;
            ThreadPool.QueueUserWorkItem(delegate { Marcar(); });
        }

        /// <summary>
        /// El ritmo lo marca el compositor de Windows, una vez por imagen de la pantalla. El de WPF se queda esperando
        /// 40 ms de cada 70 cuando dibuja el procesador, y se notaba como tirones.
        /// </summary>
        void Marcar()
        {
            while (rueda)
            {
                if (DwmFlush() != 0) Thread.Sleep(8);
                visor.Dispatcher.Invoke(DispatcherPriority.Input, new Action(Paso));
            }
        }

        void Paso()
        {
            if (!rueda) return;
            double ahora = reloj.Elapsed.TotalMilliseconds, ms = Math.Min(50, ahora - antes);
            antes = ahora;
            var p = PresentationSource.FromVisual(visor);
            if (p == null) { Parar(); return; }
            double escala = p.CompositionTarget.TransformToDevice.M22;
            // Recorre siempre la misma parte de lo que falta: arranca al momento y frena sola.
            sitio += (meta - sitio) * (1 - Math.Exp(-ms / 70));
            bool llega = Math.Abs(meta - sitio) < 0.6;
            if (llega) sitio = meta;
            // El contenido solo se mueve en bloque si cae en un píxel entero. Se guarda la parte que sobra para no perder velocidad.
            pedido = Math.Round(sitio * escala) / escala;
            visor.ScrollToVerticalOffset(pedido);
            if (llega) Parar();
        }

        void Parar() { rueda = false; }

        [DllImport("dwmapi.dll")] static extern int DwmFlush();
    }

    /// <summary>
    /// Contenido que se desplaza dentro de un ScrollViewer con CanContentScroll. WPF sabe mover en bloque lo ya pintado
    /// y dibujar solo la franja que aparece, pero únicamente si nadie recorta por encima: el recorte lo lleva el contenido.
    /// </summary>
    public class Movil : Decorator, IScrollInfo
    {
        static readonly PropertyInfo zona = typeof(Visual).GetProperty("VisualScrollableAreaClip", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly PropertyInfo recorte = typeof(Visual).GetProperty("VisualClip", BindingFlags.Instance | BindingFlags.NonPublic);
        Size todo, hueco;
        double sitio;

        public Movil() { if (zona != null && recorte != null) LayoutUpdated += delegate { var p = VisualParent as ScrollContentPresenter; if (p != null && VisualTreeHelper.GetClip(p) != null) recorte.SetValue(p, null, null); }; }

        public ScrollViewer ScrollOwner { get; set; }
        public bool CanHorizontallyScroll { get; set; }
        public bool CanVerticallyScroll { get; set; }
        public double ExtentWidth { get { return todo.Width; } }
        public double ExtentHeight { get { return todo.Height; } }
        public double ViewportWidth { get { return hueco.Width; } }
        public double ViewportHeight { get { return hueco.Height; } }
        public double HorizontalOffset { get { return 0; } }
        public double VerticalOffset { get { return sitio; } }

        protected override Size MeasureOverride(Size s)
        {
            if (Child == null) return new Size();
            Child.Measure(new Size(s.Width, double.PositiveInfinity));
            Medidas(Child.DesiredSize, s);
            return new Size(Math.Min(s.Width, todo.Width), Math.Min(s.Height, todo.Height));
        }

        protected override Size ArrangeOverride(Size s)
        {
            if (Child == null) return s;
            Medidas(Child.DesiredSize, s);
            Child.Arrange(new Rect(0, -sitio, s.Width, Math.Max(s.Height, todo.Height)));
            if (zona != null) zona.SetValue(Child, (Rect?)new Rect(s), null);
            return s;
        }

        void Medidas(Size t, Size h)
        {
            if (double.IsInfinity(h.Height)) h.Height = t.Height;
            if (double.IsInfinity(h.Width)) h.Width = t.Width;
            double y = Math.Max(0, Math.Min(sitio, t.Height - h.Height));
            if (t == todo && h == hueco && y == sitio) return;
            todo = t; hueco = h; sitio = y;
            if (ScrollOwner != null) ScrollOwner.InvalidateScrollInfo();
        }

        public void SetVerticalOffset(double y)
        {
            y = Math.Max(0, Math.Min(y, todo.Height - hueco.Height));
            if (y == sitio) return;
            sitio = y;
            InvalidateArrange();
            if (ScrollOwner != null) ScrollOwner.InvalidateScrollInfo();
        }

        /// <summary>Al llegar con el teclado a algo que no se ve, lo trae a la vista.</summary>
        public Rect MakeVisible(Visual v, Rect r)
        {
            if (Child == null || r.IsEmpty || v == this || !IsAncestorOf(v)) return Rect.Empty;
            r = v.TransformToAncestor(this).TransformBounds(r);
            double y = r.Top < 0 || r.Height > hueco.Height ? sitio + r.Top : r.Bottom > hueco.Height ? sitio + r.Bottom - hueco.Height : sitio, antes = sitio;
            SetVerticalOffset(y);
            r.Y -= sitio - antes;
            return r;
        }

        public void SetHorizontalOffset(double x) { }
        public void LineUp() { SetVerticalOffset(sitio - 48); }
        public void LineDown() { SetVerticalOffset(sitio + 48); }
        public void PageUp() { SetVerticalOffset(sitio - hueco.Height * 0.9); }
        public void PageDown() { SetVerticalOffset(sitio + hueco.Height * 0.9); }
        public void MouseWheelUp() { LineUp(); }
        public void MouseWheelDown() { LineDown(); }
        public void LineLeft() { }
        public void LineRight() { }
        public void PageLeft() { }
        public void PageRight() { }
        public void MouseWheelLeft() { }
        public void MouseWheelRight() { }
    }

    /// <summary>
    /// Llena una lista larga sin que se note: lo que se ve sale al momento y el resto se añade cuando la ventana no tiene otra cosa que hacer.
    /// A partir de cien filas espera a que te acerques al final.
    /// </summary>
    public static class Tandas
    {
        public static void Poner<T>(ItemsControl c, IList<T> l)
        {
            var filas = new ObservableCollection<T>(l.Take(12));
            c.ItemsSource = filas;
            if (filas.Count == l.Count) return;
            var visor = c.Template == null ? null : c.Template.FindName("Rodillo", c) as ScrollViewer;
            Action mas = null;
            mas = () =>
            {
                if (c.ItemsSource != filas) return;     // ya se está mostrando otra lista
                for (int n = 0; n < 3 && filas.Count < l.Count; n++) filas.Add(l[filas.Count]);
                if (filas.Count == l.Count) return;
                if (filas.Count < 100 || visor == null) { c.Dispatcher.BeginInvoke(DispatcherPriority.Background, mas); return; }
                ScrollChangedEventHandler cerca = null;
                cerca = (o, e) =>
                {
                    if (c.ItemsSource == filas && visor.VerticalOffset + visor.ViewportHeight * 4 < visor.ExtentHeight) return;
                    visor.ScrollChanged -= cerca;
                    c.Dispatcher.BeginInvoke(DispatcherPriority.Background, mas);
                };
                visor.ScrollChanged += cerca;
            };
            c.Dispatcher.BeginInvoke(DispatcherPriority.Background, mas);
        }
    }
}
