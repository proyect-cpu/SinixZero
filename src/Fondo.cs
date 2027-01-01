using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace SinixZero
{
    /// <summary>
    /// SinixZero en segundo plano: un icono junto al reloj que vigila la memoria.
    /// Es otro proceso y no carga la interfaz: solo una ventana oculta de Windows, un reloj y un menú.
    /// Todo pasa en un hilo, por turnos: así no hay nada en marcha entre un aviso del reloj y el siguiente.
    /// </summary>
    public static class Fondo
    {
        public const string Argumento = "--segundo-plano";
        const string Clase = "SinixZeroSegundoPlano";
        const string Inicio = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const int Releer = 0x8001, Salir = 0x8002, DelIcono = 0x8003;
        const int Mirar = 1, Comparar = 2, Comprobar = 3;     // relojes

        static IntPtr ventana;
        static NOTIFYICONDATA icono;
        static int alVolverLaBarra;
        static Proceso proceso;                                // se guarda para que no lo recoja la memoria
        static AjustesRam ajustes;
        static readonly Descanso descanso = new Descanso();
        static readonly Olvidados olvidados = new Olvidados();
        static List<GrupoRam> antes, justo;
        static FotoRam fotoAntes;
        static DateTime ultima = DateTime.MinValue;
        static bool pedido;
        static string dicho = "", ultimoTexto = "", porque = "";

        /// <summary>Tope que hace cumplir Windows: el proceso no puede pedir más.</summary>
        public const long Tope = 67L << 20;
        /// <summary>Si llegara a esto, algo va mal: se cierra y se abre de nuevo, limpio.</summary>
        const long Sospechoso = 50L << 20;

        // ---- Desde la ventana de SinixZero ----

        public static bool Abierto { get { return FindWindow(Clase, null) != IntPtr.Zero; } }

        /// <summary>Memoria propia del proceso en segundo plano, o 0 si no está abierto.</summary>
        public static long Gasto()
        {
            uint pid;
            var h = FindWindow(Clase, null);
            if (h == IntPtr.Zero || GetWindowThreadProcessId(h, out pid) == 0) return 0;
            try { using (var p = Process.GetProcessById((int)pid)) return p.PrivateMemorySize64; }
            catch (ArgumentException) { return 0; }
        }

        /// <summary>Si el que está abierto es de antes de actualizar SinixZero.</summary>
        public static bool Antiguo
        {
            get
            {
                uint pid;
                var h = FindWindow(Clase, null);
                if (h == IntPtr.Zero || GetWindowThreadProcessId(h, out pid) == 0) return false;
                try
                {
                    // Solo si es este mismo archivo: otra copia de SinixZero no manda sobre el que ya tienes.
                    string exe = Assembly.GetExecutingAssembly().Location;
                    using (var p = Process.GetProcessById((int)pid)) return string.Equals(p.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase) && p.StartTime < File.GetLastWriteTime(exe);
                }
                catch (ArgumentException) { return false; }
                catch (Win32Exception) { return false; }
            }
        }

        static void Cerrar()
        {
            uint pid;
            var h = FindWindow(Clase, null);
            if (h == IntPtr.Zero || GetWindowThreadProcessId(h, out pid) == 0) return;
            try { using (var p = Process.GetProcessById((int)pid)) { PostMessage(h, Salir, IntPtr.Zero, IntPtr.Zero); p.WaitForExit(3000); } }
            catch (ArgumentException) { }     // ya se había cerrado
        }

        public static void Avisar() { var h = FindWindow(Clase, null); if (h != IntPtr.Zero) PostMessage(h, Releer, IntPtr.Zero, IntPtr.Zero); }

        public static void Activar(bool si, bool admin)
        {
            string exe = Assembly.GetExecutingAssembly().Location;
            if (!si)
            {
                using (var k = Tuyo.Abrir(Inicio, true)) if (k != null) k.DeleteValue("SinixZero", false);
                var h = FindWindow(Clase, null);
                if (h != IntPtr.Zero) PostMessage(h, Salir, IntPtr.Zero, IntPtr.Zero);
                return;
            }
            Registry.SetValue(Tuyo.Raiz + "\\" + Inicio, "SinixZero", "\"" + exe + "\" " + Argumento);
            if (Antiguo) Cerrar();
            if (Abierto) return;
            if (admin) AbrirSinPermisos(exe);
            else using (Process.Start(new ProcessStartInfo(exe, Argumento) { UseShellExecute = false })) { }
        }

        /// <summary>Lo que se queda abierto no debe heredar el permiso de administrador: se lo pide al Explorador.</summary>
        static void AbrirSinPermisos(string exe)
        {
            dynamic ventanas = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
            object sitio = 0, raiz = null;
            int h;
            dynamic escritorio = ventanas.FindWindowSW(ref sitio, ref raiz, 8, out h, 1);
            if (escritorio == null) throw new InvalidOperationException(Idioma.De("El Explorador no responde. SinixZero se abrirá en segundo plano la próxima vez que inicies sesión."));
            escritorio.Document.Application.ShellExecute(exe, Argumento, "", "open", 1);
        }

        // ---- El proceso ----

        public static int Ejecutar()
        {
            bool primero;
            using (new Mutex(true, @"Local\" + Clase, out primero))
            {
                if (!primero) return 0;
                PonerTope();
                IntPtr modulo = GetModuleHandle(null);
                proceso = Atender;
                var c = new WNDCLASS { Proceso = proceso, Modulo = modulo, Nombre = Clase };
                if (RegisterClass(ref c) == 0) throw new Win32Exception();
                ventana = CreateWindowEx(0, Clase, "", 0, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, modulo, IntPtr.Zero);
                if (ventana == IntPtr.Zero) throw new Win32Exception();
                // Si SinixZero está abierto como administrador, también puede avisar o cerrar este proceso. El resto de avisos sigue filtrado.
                alVolverLaBarra = RegisterWindowMessage("TaskbarCreated");
                ajustes = AjustesRam.Leer();
                Freno.Recuperar();
                icono = new NOTIFYICONDATA { cb = Marshal.SizeOf(typeof(NOTIFYICONDATA)), Ventana = ventana, Id = 1, Que = 7, Aviso = DelIcono, Icono = LoadImage(modulo, new IntPtr(32512), 1, GetSystemMetrics(49), GetSystemMetrics(50), 0) };
                Poner();
                Vigilar();
                // El arranque de .NET deja memoria que ya no hace falta.
                GC.Collect();
                Ram.SoltarEsta();
                MSG m;
                while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) DispatchMessage(ref m);
                Freno.Terminar();
                Shell_NotifyIcon(2, ref icono);
            }
            // Fuera del cerrojo, para que la copia nueva pueda tomarlo.
            if (renovar) using (Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, Argumento) { UseShellExecute = false })) { }
            return 0;
        }

        /// <summary>Un trabajo de Windows con un solo proceso dentro: este. Si ya está en otro que no lo permite, sigue sin tope pero vigilado.</summary>
        static void PonerTope()
        {
            var l = new LIMITES { Opciones = 0x100 | 0x1000, Proceso = new UIntPtr((ulong)Tope) };     // memoria por proceso, y lo que abra queda fuera
            IntPtr t = CreateJobObject(IntPtr.Zero, null);
            if (t != IntPtr.Zero && SetInformationJobObject(t, 9, ref l, Marshal.SizeOf(typeof(LIMITES)))) AssignProcessToJobObject(t, GetCurrentProcess());
        }

        /// <summary>Se comprueba cada diez minutos, y solo cuando no está liberando.</summary>
        static bool Renovarse()
        {
            if (++miradas % 40 != 0 || antes != null) return false;
            long g;
            using (var p = Process.GetCurrentProcess()) g = p.PrivateMemorySize64;
            if (g < Sospechoso) return false;
            renovar = true;
            DestroyWindow(ventana);
            return true;
        }

        static int miradas;
        static bool renovar;

        static void Poner() { icono.Texto = Texto(FotoRam.Rapida()); Shell_NotifyIcon(0, ref icono); }

        // El margen deja que Windows junte este aviso con otros y no despierte el procesador solo para esto.
        static void Vigilar() { SetCoalescableTimer(ventana, new IntPtr(Mirar), 15000, IntPtr.Zero, 3000); }

        static string Texto(FotoRam f)
        {
            return Idioma.De("SinixZero\nMemoria al ") + Math.Round(100 - f.ParteLibre * 100) + " %, " + Residuo.Texto(f.Disponible) + Idioma.De(" disponibles") + (Freno.Cuantos > 0 ? Idioma.De("\nJugando: ") + Freno.Cuantos + Idioma.De(" procesos frenados") : dicho == "" ? "" : "\n" + dicho);
        }

        static IntPtr Atender(IntPtr h, int mensaje, IntPtr w, IntPtr l)
        {
            try
            {
                if (mensaje == 0x113) { Reloj((int)w); return IntPtr.Zero; }
                if (mensaje == DelIcono)
                {
                    int raton = (int)l & 0xFFFF;
                    if (raton == 0x202) Abrir("");
                    else if (raton == 0x205) Menu();
                    else if (raton == 0x405 && globoDeCambios) Abrir(" --pagina 2");     // pulsó el aviso
                    return IntPtr.Zero;
                }
                if (mensaje == Releer) { ajustes = AjustesRam.Leer(); Idioma.Poner(Idioma.Elegido()); return IntPtr.Zero; }
                if (mensaje == Salir) { DestroyWindow(h); return IntPtr.Zero; }
                if (mensaje == 2) { PostQuitMessage(0); return IntPtr.Zero; }
                if (mensaje == alVolverLaBarra && mensaje != 0) Poner();
            }
            catch (Exception e)
            {
                // Una excepción no puede cruzar a Windows. Se cuenta en el icono y se sigue vigilando.
                KillTimer(ventana, new IntPtr(Comparar));
                KillTimer(ventana, new IntPtr(Comprobar));
                antes = justo = null;
                dicho = Idioma.De("Error: ") + e.Message;
            }
            return DefWindowProc(h, mensaje, w, l);
        }

        static void Reloj(int cual)
        {
            if (cual == Mirar)
            {
                if (Renovarse()) return;
                var f = FotoRam.Rapida();
                string t = Texto(f);
                if (t != ultimoTexto) { ultimoTexto = icono.Texto = t; if (!Shell_NotifyIcon(1, ref icono)) Poner(); }
                bool juego = PantallaCompleta(), entra = juego && !jugando;
                jugando = juego;
                if (juego && ajustes.Frenar) Freno.Jugando(ajustes); else Freno.Terminar();
                Cambios(juego);
                // Una vez al entrar, y solo si puede venir bien: el juego ya está delante y no se toca.
                if (entra && ajustes.AlJugar && antes == null && f.ParteLibre < 0.5 && DateTime.Now - ultima > TimeSpan.FromMinutes(5)) { Empezar(false, "al entrar en un juego"); return; }
                if (ajustes.Sola && antes == null && Ram.Toca(f, DateTime.Now, ultima, ajustes.Umbral)) { Empezar(false, "quedaba poca"); return; }
                // Cada cinco minutos, y con un juego delante se cuenta pero no se suelta nada.
                if (ajustes.Olvidados && antes == null && ++vueltas % 20 == 0)
                {
                    var l = descanso.Filtrar(olvidados.Mirar(Ram.Programas(), ajustes.NoTocar, f.ParteLibre < 0.5 && !juego), DateTime.Now);
                    if (l.Count > 0) { porque = "programas olvidados"; Soltar(l); }
                }
                return;
            }
            KillTimer(ventana, new IntPtr(cual));
            if (cual == Comparar)
            {
                var quietos = Ram.EnReposo(antes, Ram.Programas(), ajustes.NoTocar, pedido);
                if (!pedido) quietos = descanso.Filtrar(quietos, DateTime.Now);
                Soltar(quietos);
            }
            else if (cual == Comprobar)
            {
                var luego = Ram.Programas();
                descanso.Apuntar(Ram.Rebotan(antes, justo, luego), DateTime.Now);
                long ganado = FotoRam.Rapida().Disponible - fotoAntes.Disponible;
                string que = ganado < 20L << 20 ? Idioma.De("no había casi nada que soltar") : Residuo.Texto(ganado) + Idioma.De(" más");
                dicho = DateTime.Now.ToString("HH:mm") + ": " + que;
                if (ganado >= 20L << 20) DiarioRam.Apuntar(ganado, porque);
                bool contar = pedido;
                antes = justo = null;
                pedido = false;
                Reloj(Mirar);
                if (contar) Globo(Idioma.De("Memoria liberada"), char.ToUpper(que[0]) + que.Substring(1) + Idioma.De(". Medido 10 segundos después."));
                GC.Collect();
                Ram.SoltarEsta();
            }
        }

        static bool jugando, globoDeCambios;
        static Process comprobando;
        static DateTime proxima = DateTime.Now.AddMinutes(3);

        /// <summary>Dos veces al día, y nunca con un juego delante, mira si algo deshizo tus ajustes.</summary>
        static void Cambios(bool juego)
        {
            if (comprobando != null)
            {
                if (!comprobando.HasExited) return;
                int n = comprobando.ExitCode;
                comprobando.Dispose();
                comprobando = null;
                if (n <= 0) return;
                Globo(n == 1 ? Idioma.De("Algo deshizo 1 ajuste") : Idioma.De("Algo deshizo ") + n + Idioma.De(" ajustes"), Idioma.De("Suele pasar tras una actualización de Windows. Pulsa aquí para ver qué cambió y recuperarlo."));
                globoDeCambios = true;
                return;
            }
            if (juego || antes != null || DateTime.Now < proxima) return;
            proxima = DateTime.Now.AddHours(12);
            comprobando = Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, Comprobacion.Argumento) { UseShellExecute = false });
        }

        static int vueltas;

        static void Soltar(List<GrupoRam> l)
        {
            fotoAntes = FotoRam.Rapida();
            antes = l;
            Ram.Soltar(l);
            justo = Ram.Programas();
            SetTimer(ventana, new IntPtr(Comprobar), 10000, IntPtr.Zero);
        }

        /// <summary>Un juego o un programa a pantalla completa, según el propio Windows, que lo usa para callar los avisos.</summary>
        static bool PantallaCompleta() { int e; return SHQueryUserNotificationState(out e) == 0 && (e == 2 || e == 3); }
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int estado);

        static void Empezar(bool loPide, string motivo)
        {
            if (antes != null) return;
            pedido = loPide;
            porque = motivo;
            ultima = DateTime.Now;
            antes = Ram.Programas();
            SetTimer(ventana, new IntPtr(Comparar), 1000, IntPtr.Zero);
        }

        static void Globo(string titulo, string texto)
        {
            var g = icono;
            globoDeCambios = false;
            g.Que = 0x10; g.TituloInfo = titulo; g.Info = texto; g.Opciones = 0x80;     // respeta «No molestar»
            Shell_NotifyIcon(1, ref g);
        }

        static void Menu()
        {
            var f = FotoRam.Rapida();
            IntPtr m = CreatePopupMenu();
            AppendMenu(m, 3, IntPtr.Zero, Idioma.De("Memoria al ") + Math.Round(100 - f.ParteLibre * 100) + " %, " + Residuo.Texto(f.Disponible) + Idioma.De(" disponibles"));
            AppendMenu(m, 0x800, IntPtr.Zero, null);
            AppendMenu(m, antes == null ? 0 : 3, new IntPtr(1), Idioma.De("Liberar memoria ahora"));
            AppendMenu(m, ajustes.Sola ? 8 : 0, new IntPtr(2), Idioma.De("Liberar sola si queda menos del ") + ajustes.Umbral + " %");
            AppendMenu(m, 0x800, IntPtr.Zero, null);
            AppendMenu(m, 0, new IntPtr(3), Idioma.De("Abrir SinixZero"));
            AppendMenu(m, 0, new IntPtr(4), Idioma.De("Salir"));
            POINT p;
            GetCursorPos(out p);
            SetForegroundWindow(ventana);     // sin esto el menú no se cierra al pulsar fuera
            int que = TrackPopupMenuEx(m, 0x100 | 0x80, p.X, p.Y, ventana, IntPtr.Zero);
            DestroyMenu(m);
            if (que == 1) Empezar(true, "desde el icono");
            else if (que == 2) { ajustes.Sola = !ajustes.Sola; ajustes.Guardar(); }
            else if (que == 3) Abrir("");
            else if (que == 4) DestroyWindow(ventana);
        }

        static void Abrir(string opciones)
        {
            if (!TraerVentana()) using (Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, opciones.Trim()) { UseShellExecute = false })) { }
        }

        /// <summary>Pone delante la ventana de SinixZero, si está abierta. Una carpeta llamada igual no cuenta.</summary>
        public static bool TraerVentana()
        {
            for (IntPtr h = IntPtr.Zero; (h = FindWindowEx(IntPtr.Zero, h, null, "SinixZero")) != IntPtr.Zero;)
            {
                var clase = new StringBuilder(256);
                GetClassName(h, clase, clase.Capacity);
                if (!clase.ToString().StartsWith("HwndWrapper[SinixZero", StringComparison.Ordinal)) continue;
                if (IsIconic(h)) ShowWindowAsync(h, 9);
                SetForegroundWindow(h);
                return true;
            }
            return false;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr padre, IntPtr tras, string clase, string titulo);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder t, int n);

        // ---- Windows ----

        delegate IntPtr Proceso(IntPtr h, int m, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public int m; public IntPtr w, l; public int t; public POINT p; public int x; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct WNDCLASS { public int Estilo; public Proceso Proceso; public int A, B; public IntPtr Modulo, Icono, Cursor, Fondo; public string Menu, Nombre; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct NOTIFYICONDATA
        {
            public int cb; public IntPtr Ventana; public int Id, Que, Aviso; public IntPtr Icono;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Texto;
            public int Estado, Mascara;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
            public int Version;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string TituloInfo;
            public int Opciones; public Guid Guia; public IntPtr IconoInfo;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern short RegisterClass(ref WNDCLASS c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowEx(int a, string clase, string titulo, int b, int x, int y, int an, int al, IntPtr p, IntPtr m, IntPtr i, IntPtr d);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, int m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern void PostQuitMessage(int c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetMessage(out MSG m, IntPtr h, int a, int b);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string clase, string titulo);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, int ms, IntPtr f);
        [DllImport("user32.dll")] static extern IntPtr SetCoalescableTimer(IntPtr h, IntPtr id, int ms, IntPtr f, int margen);
        [DllImport("user32.dll")] static extern bool KillTimer(IntPtr h, IntPtr id);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadImage(IntPtr i, IntPtr n, int tipo, int x, int y, int o);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
        [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool AppendMenu(IntPtr m, int o, IntPtr id, string t);
        [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr m);
        [DllImport("user32.dll")] static extern int TrackPopupMenuEx(IntPtr m, int o, int x, int y, IntPtr h, IntPtr p);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int c);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIcon(int que, ref NOTIFYICONDATA d);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);

        [StructLayout(LayoutKind.Sequential)]
        struct LIMITES
        {
            public long TiempoProceso, TiempoTrabajo; public int Opciones; public UIntPtr Minimo, Maximo; public int Procesos; public UIntPtr Afinidad; public int Prioridad, Planificacion;
            public ulong L1, L2, L3, L4, L5, L6;     // contadores de lectura y escritura, sin uso
            public UIntPtr Proceso, Trabajo, PicoProceso, PicoTrabajo;
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr s, string n);
        [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr t, int clase, ref LIMITES l, int tam);
        [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr t, IntPtr p);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    }
}
