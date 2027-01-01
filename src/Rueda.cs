using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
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
        double antes, pedido, quieto, suavidad = 60;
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

        /// <summary>
        /// Los pasos se cogen antes de que WPF los reparta. Un panel táctil manda cientos por segundo, y repartirlos
        /// uno a uno por toda la ventana dejaba sin tiempo al dibujo.
        /// </summary>
        public static void Escuchar(Window ventana)
        {
            var fuente = (HwndSource)PresentationSource.FromVisual(ventana);
            ComponentDispatcher.ThreadFilterMessage += (ref MSG m, ref bool hecho) =>
            {
                // Un clic para lo que se desliza y llega a lo que hay debajo, sin perderse.
                if (m.message == 0x201 && activa != null) { activa.Parar(); return; }
                if (m.message != 0x20A || m.hwnd != fuente.Handle || ((int)(long)m.wParam & 0xFFFF) != 0) return;
                var r = activa;
                if (r == null)
                {
                    long l = (long)m.lParam;
                    r = Bajo(ventana, ventana.PointFromScreen(new Point((short)l, (short)(l >> 16))));
                    if (r == null) return;
                }
                hecho = true;
                r.Girar((short)((long)m.wParam >> 16));
            };
        }

        static Rueda activa;     // mientras algo se desliza, los pasos son suyos
        /// <summary>Mientras algo se desliza, lo que no corre prisa espera.</summary>
        public static bool Moviendo { get { return activa != null; } }
        /// <summary>Avisa al empezar y al parar, para que las animaciones de adorno descansen entre medias.</summary>
        public static event Action Cambia;

        /// <summary>Espera a que se pare lo que se está deslizando, para pintar entonces lo que haya llegado.</summary>
        public static async Task Quieta() { while (Moviendo) await Task.Delay(40); }

        static Rueda Bajo(Window ventana, Point p)
        {
            for (var d = ventana.InputHitTest(p) as DependencyObject; d != null; d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            {
                var v = d as ScrollViewer;
                if (v != null && v.ScrollableHeight > 0) return De(v);
            }
            return null;
        }

        void AlGirar(object o, MouseWheelEventArgs e)
        {
            if (e.Handled || visor.ScrollableHeight <= 0 || Keyboard.Modifiers != ModifierKeys.None) return;
            e.Handled = true;
            Girar(e.Delta);
        }

        void Girar(int paso)
        {
            if (!rueda) meta = sitio = pedido = visor.VerticalOffset;
            meta = Math.Max(0, Math.Min(visor.ScrollableHeight, meta - paso * 0.9));
            if (!Animacion.Activa) { visor.ScrollToVerticalOffset(meta); return; }
            // La rueda da saltos grandes y hay que repartirlos. El panel táctil ya viene suave: basta con seguir al dedo.
            suavidad = Math.Abs(paso) >= 120 ? 60 : 16;
            if (rueda) return;
            rueda = true;
            activa = this;
            if (Cambia != null) Cambia();
            // Mientras se mueve no hace falta saber qué pasa bajo el cursor: averiguarlo costaba más que dibujar.
            if (Mouse.Captured == null) visor.CaptureMouse();
            reloj.Restart();
            antes = 0;
            quieto = 0;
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
                visor.Dispatcher.Invoke(DispatcherPriority.Send, new Action(Paso));
                if (rueda) visor.Dispatcher.Invoke(DispatcherPriority.Loaded, new Action(Dibujado));
            }
        }

        static readonly BindingFlags todos = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static object canal;
        static MethodInfo vaciar;
        static bool buscado;

        /// <summary>
        /// Espera a que el paso anterior esté dibujado. Si al hilo de dibujo se le juntan dos, WPF deja de mover en bloque
        /// y repinta la página entera: tres imágenes perdidas, que además hacen que se junten los siguientes.
        /// </summary>
        static void Dibujado()
        {
            try
            {
                if (!buscado)
                {
                    buscado = true;
                    var t = typeof(Visual).Assembly.GetType("System.Windows.Media.MediaContext");
                    var c = t.GetMethod("From", todos).Invoke(null, new object[] { Dispatcher.CurrentDispatcher });
                    canal = t.GetProperty("Channel", todos).GetValue(c, null);
                    vaciar = canal.GetType().GetMethod("SyncFlush", todos);
                }
                if (vaciar != null) vaciar.Invoke(canal, null);
            }
            catch (Exception) { vaciar = null; }     // sin esto solo se pierde suavidad
        }

        void Paso()
        {
            if (!rueda) return;
            double ahora = reloj.Elapsed.TotalMilliseconds, ms = Math.Min(24, ahora - antes);     // tras una imagen lenta, un salto doble pediría pintar el doble
            antes = ahora;
            var p = PresentationSource.FromVisual(visor);
            if (p == null) { Parar(); return; }
            double escala = p.CompositionTarget.TransformToDevice.M22;
            // Recorre siempre la misma parte de lo que falta: arranca al momento y frena sola.
            sitio += (meta - sitio) * (1 - Math.Exp(-ms / suavidad));
            bool llega = Math.Abs(meta - sitio) < 0.6;
            if (llega) sitio = meta;
            // El contenido solo se mueve en bloque si cae en un píxel entero. Se guarda la parte que sobra para no perder velocidad.
            pedido = Math.Round(sitio * escala) / escala;
            var m = visor.Content as Movil;
            if (m != null) m.Mover(pedido); else visor.ScrollToVerticalOffset(pedido);
            // Espera un poco antes de soltar: entre un paso del panel y el siguiente no merece la pena parar y volver a empezar.
            quieto = llega ? quieto + ms : 0;
            if (quieto > 120) Parar();
        }

        void Parar()
        {
            rueda = false;
            if (activa == this) { activa = null; if (Cambia != null) Cambia(); }
            if (visor.IsMouseCaptured) visor.ReleaseMouseCapture();
            var m = visor.Content as Movil;
            if (m != null) m.Asentar();
        }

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

        static readonly PropertyInfo lugar = typeof(Visual).GetProperty("VisualOffset", BindingFlags.Instance | BindingFlags.NonPublic);
        bool movido;

        /// <summary>Cambia de sitio lo ya colocado, sin volver a colocar nada.</summary>
        public void Mover(double y)
        {
            y = Math.Max(0, Math.Min(y, todo.Height - hueco.Height));
            if (y == sitio || Child == null) return;
            if (lugar == null) { SetVerticalOffset(y); return; }
            sitio = y;
            movido = true;
            lugar.SetValue(Child, new Vector(0, -y), null);
            if (ScrollOwner != null) ScrollOwner.InvalidateScrollInfo();
        }

        /// <summary>Al parar se coloca de verdad, para que el ratón y el teclado encuentren cada cosa en su sitio.</summary>
        public void Asentar() { if (movido) { movido = false; InvalidateArrange(); } }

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

    /// <summary>Lista que oculta filas en vez de quitarlas. WPF seguiría enseñando las ocultas a los lectores de pantalla.</summary>
    public class Filtrable : ItemsControl
    {
        protected override AutomationPeer OnCreateAutomationPeer() { return new Lector(this); }

        /// <summary>Hay que llamarlo al ocultar o enseñar filas.</summary>
        public void Cambio()
        {
            var l = UIElementAutomationPeer.FromElement(this);     // null si nadie está leyendo la ventana
            if (l != null) l.ResetChildrenCache();
        }

        class Lector : FrameworkElementAutomationPeer
        {
            public Lector(Filtrable f) : base(f) { }
            protected override AutomationControlType GetAutomationControlTypeCore() { return AutomationControlType.List; }
            protected override string GetClassNameCore() { return "Filtrable"; }
            protected override List<AutomationPeer> GetChildrenCore()
            {
                var l = new List<AutomationPeer>();
                var f = (Filtrable)Owner;
                foreach (var x in f.Items)
                {
                    var fila = f.ItemContainerGenerator.ContainerFromItem(x) as FrameworkElement;
                    if (fila != null && fila.IsVisible) l.AddRange(new FrameworkElementAutomationPeer(fila).GetChildren() ?? new List<AutomationPeer>());
                }
                return l;
            }

            /// <summary>El que se desplaza es el visor de dentro, que aquí no aparece como un elemento más.</summary>
            public override object GetPattern(PatternInterface p)
            {
                var f = (Filtrable)Owner;
                var visor = p != PatternInterface.Scroll || f.Template == null ? null : f.Template.FindName("Rodillo", f) as ScrollViewer;
                return visor == null ? base.GetPattern(p) : CreatePeerForElement(visor).GetPattern(p);
            }
        }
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
                for (int n = Rueda.Moviendo ? 2 : 0; n < 3 && filas.Count < l.Count; n++) filas.Add(l[filas.Count]);
                if (filas.Count == l.Count) return;
                if (filas.Count < 100 || visor == null) { AlVerse(c, mas); return; }
                ScrollChangedEventHandler cerca = null;
                cerca = (o, e) =>
                {
                    if (c.ItemsSource == filas && visor.VerticalOffset + visor.ViewportHeight * 4 < visor.ExtentHeight) return;
                    visor.ScrollChanged -= cerca;
                    AlVerse(c, mas);
                };
                visor.ScrollChanged += cerca;
            };
            AlVerse(c, mas);
        }

        /// <summary>
        /// Cuando la ventana esté libre y la lista a la vista. En una página oculta las tandas no cuestan nada,
        /// así que se acumulaban todas y se construían de golpe al entrar: casi dos segundos sin responder.
        /// </summary>
        public static void AlVerse(UIElement c, Action hacer)
        {
            if (c.IsVisible) { c.Dispatcher.BeginInvoke(DispatcherPriority.Background, hacer); return; }
            DependencyPropertyChangedEventHandler ya = null;
            ya = delegate { c.IsVisibleChanged -= ya; AlVerse(c, hacer); };
            c.IsVisibleChanged += ya;
        }
    }
}
