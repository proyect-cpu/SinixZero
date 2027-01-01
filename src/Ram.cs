using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace SinixZero
{
    /// <summary>Cómo está repartida la memoria en un momento.</summary>
    public class FotoRam
    {
        public long Total, Cache, Libre, Modificada, Comprometida, Limite;

        /// <summary>Lo que un programa puede pedir ahora mismo. La caché cuenta: Windows la entrega al instante.</summary>
        public long Disponible { get { return Cache + Libre; } }
        public long EnUso { get { return Math.Max(0, Total - Disponible - Modificada); } }
        public double ParteLibre { get { return Total == 0 ? 1 : Disponible / (double)Total; } }

        /// <summary>Solo el total y lo disponible. No carga nada ni guarda nada: sirve para mirar a menudo.</summary>
        public static FotoRam Rapida()
        {
            var m = new Memoria64 { Tamano = 64 };
            if (!GlobalMemoryStatusEx(ref m)) throw new Win32Exception();
            return new FotoRam { Total = (long)m.Total, Libre = (long)m.Libre, Limite = (long)m.TotalPagina, Comprometida = (long)(m.TotalPagina - m.LibrePagina) };
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Memoria64 { public uint Tamano, Carga; public ulong Total, Libre, TotalPagina, LibrePagina, TotalVirtual, LibreVirtual, Extra; }
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool GlobalMemoryStatusEx(ref Memoria64 m);
    }

    /// <summary>Lo que elegiste sobre la memoria. Lo comparten la ventana y el proceso en segundo plano.</summary>
    public class AjustesRam
    {
        const string Sitio = @"HKEY_CURRENT_USER\Software\SinixZero";
        public static readonly int[] Umbrales = { 10, 20, 30 };
        public bool Sola, SegundoPlano, AlJugar, Olvidados;
        public int Umbral = 10;
        public HashSet<string> NoTocar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static AjustesRam Leer()
        {
            var a = new AjustesRam { Sola = "si".Equals(Registry.GetValue(Sitio, "MemoriaSola", null)), SegundoPlano = "si".Equals(Registry.GetValue(Sitio, "SegundoPlano", null)) };
            // Quien ya pidió que libere sola también lo quiere al abrir un juego, salvo que lo apague.
            a.AlJugar = "si".Equals(Registry.GetValue(Sitio, "MemoriaAlJugar", null) ?? (a.Sola ? "si" : "no"));
            a.Olvidados = "si".Equals(Registry.GetValue(Sitio, "MemoriaOlvidados", null) ?? (a.Sola ? "si" : "no"));
            var u = Registry.GetValue(Sitio, "MemoriaUmbral", null);
            if (u is int && Umbrales.Contains((int)u)) a.Umbral = (int)u;
            var n = Registry.GetValue(Sitio, "MemoriaNoTocar", null) as string[];
            if (n != null) a.NoTocar.UnionWith(n);
            return a;
        }

        public void Guardar()
        {
            Registry.SetValue(Sitio, "MemoriaSola", Sola ? "si" : "no");
            Registry.SetValue(Sitio, "MemoriaAlJugar", AlJugar ? "si" : "no");
            Registry.SetValue(Sitio, "MemoriaOlvidados", Olvidados ? "si" : "no");
            Registry.SetValue(Sitio, "SegundoPlano", SegundoPlano ? "si" : "no");
            Registry.SetValue(Sitio, "MemoriaUmbral", Umbral, RegistryValueKind.DWord);
            Registry.SetValue(Sitio, "MemoriaNoTocar", NoTocar.ToArray(), RegistryValueKind.MultiString);
        }
    }

    /// <summary>
    /// Los programas que recuperan enseguida lo que soltaron: insistir con ellos solo gasta disco.
    /// Al liberar sin que lo pidas se dejan en paz media hora.
    /// </summary>
    public class Descanso
    {
        readonly Dictionary<string, DateTime> hasta = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        public void Apuntar(IEnumerable<string> claves, DateTime ahora) { foreach (var c in claves) hasta[c] = ahora.AddMinutes(30); }
        public List<GrupoRam> Filtrar(IEnumerable<GrupoRam> l, DateTime ahora) { return l.Where(g => !hasta.ContainsKey(g.Clave) || hasta[g.Clave] <= ahora).ToList(); }
    }

    /// <summary>
    /// Los procesos que llevan diez minutos sin hacer nada. Se sueltan poco a poco, sin esperar a que falte memoria,
    /// y cada uno solo una vez hasta que vuelva a trabajar.
    /// </summary>
    public class Olvidados
    {
        class Visto { public long Procesador; public int Veces; public bool Suelto; }
        /// <summary>Un 1 % de un núcleo durante los cinco minutos que pasan entre una mirada y la siguiente. En unidades de 100 ns.</summary>
        const long Poco = 30000000, Minimo = 20L << 20;
        Dictionary<int, Visto> vistos = new Dictionary<int, Visto>();

        public List<GrupoRam> Mirar(IEnumerable<GrupoRam> ahora, ICollection<string> noTocar, bool soltar)
        {
            var siguen = new Dictionary<int, Visto>();
            var l = new List<GrupoRam>();
            foreach (var g in ahora)
            {
                if (g.Protegido || noTocar.Contains(g.Clave)) continue;
                var quietos = new List<int>();
                foreach (var p in g.Detalle)
                {
                    Visto v;
                    long hecho = vistos.TryGetValue(p.Key, out v) ? p.Value.Procesador - v.Procesador : -1;
                    // Con menos trabajo que antes es otro proceso que ha heredado el número.
                    if (hecho < 0 || hecho >= Poco || g.EnPantalla) v = new Visto();
                    else v.Veces++;
                    v.Procesador = p.Value.Procesador;
                    siguen[p.Key] = v;
                    if (!soltar || v.Suelto || v.Veces < 2 || p.Value.Bytes < Minimo) continue;
                    v.Suelto = true;
                    quietos.Add(p.Key);
                }
                if (quietos.Count > 0) l.Add(g.Solo(quietos));
            }
            vistos = siguen;
            return l;
        }
    }

    /// <summary>
    /// Mientras juegas, los programas quietos pasan a ser los primeros a los que Windows quita memoria si falta.
    /// El juego no se abre ni se cambia. Lo que había antes se apunta en el Registro, para devolverlo aunque SinixZero se cierre de golpe.
    /// </summary>
    public static class PrioridadRam
    {
        const string Sitio = @"Software\SinixZero", Valor = "MemoriaPrioridad";
        const uint Baja = 1;
        // Son de sistemas antitrampas: aunque estén quietos, no se abren.
        static readonly string[] Antitrampas = { "easyanticheat", "eac", "battleye", "beservice", "faceit", "gameguard", "nprotect", "xigncode", "ricochet" };

        public static bool Puesta { get { return Leer().Length > 0; } }

        public static bool SePuede(GrupoRam g, ICollection<string> noTocar)
        {
            return !g.Protegido && !g.EnPantalla && !noTocar.Contains(g.Clave) && !Antitrampas.Any(a => g.Clave.StartsWith(a, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Devuelve cuántos procesos ceden el sitio.</summary>
        public static int Bajar(IEnumerable<GrupoRam> grupos, ICollection<string> noTocar)
        {
            var hechos = Leer().ToList();
            var bajar = new List<int>();
            foreach (var g in grupos.Where(x => SePuede(x, noTocar)))
                foreach (int pid in g.Procesos)
                    Con(pid, 0x1000, h =>
                    {
                        uint era;
                        long nace = Nacido(h);
                        if (nace == 0 || !GetProcessInformation(h, 0, out era, 4) || era <= Baja) return;
                        hechos.Add(pid + "|" + nace + "|" + era);
                        bajar.Add(pid);
                    });
            if (bajar.Count == 0) return 0;
            // Primero se apunta y después se cambia: así nunca queda uno cambiado sin apuntar.
            Registry.SetValue(@"HKEY_CURRENT_USER\" + Sitio, Valor, hechos.ToArray(), RegistryValueKind.MultiString);
            int n = 0;
            foreach (int pid in bajar) Con(pid, 0x1200, h => { uint v = Baja; if (SetProcessInformation(h, 0, ref v, 4)) n++; });
            return n;
        }

        /// <summary>Deja cada proceso como estaba. Si otro ha heredado su número, no se toca.</summary>
        public static int Devolver()
        {
            int n = 0;
            foreach (var t in Leer().Select(x => x.Split('|')))
            {
                int pid;
                long nace;
                uint era;
                if (t.Length != 3 || !int.TryParse(t[0], out pid) || !long.TryParse(t[1], out nace) || !uint.TryParse(t[2], out era) || era > 5) continue;
                Con(pid, 0x1200, h => { if (Nacido(h) == nace && SetProcessInformation(h, 0, ref era, 4)) n++; });
            }
            using (var k = Registry.CurrentUser.OpenSubKey(Sitio, true)) if (k != null) k.DeleteValue(Valor, false);
            return n;
        }

        /// <summary>De 1 a 5, o 0 si no se puede leer. Lo normal es 5.</summary>
        public static int De(int pid) { uint v = 0; Con(pid, 0x1000, h => { if (!GetProcessInformation(h, 0, out v, 4)) v = 0; }); return (int)v; }

        static string[] Leer() { return Registry.GetValue(@"HKEY_CURRENT_USER\" + Sitio, Valor, null) as string[] ?? new string[0]; }

        static void Con(int pid, int acceso, Action<IntPtr> hacer)
        {
            IntPtr h = OpenProcess(acceso, false, pid);
            if (h == IntPtr.Zero) return;
            try { hacer(h); }
            finally { CloseHandle(h); }
        }

        static long Nacido(IntPtr h) { long nace, a, b, c; return GetProcessTimes(h, out nace, out a, out b, out c) ? nace : 0; }

        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int acceso, bool hereda, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h, out long nace, out long muere, out long nucleo, out long usuario);
        [DllImport("kernel32.dll")] static extern bool GetProcessInformation(IntPtr h, int clase, out uint v, int n);
        [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int clase, ref uint v, int n);
    }

    /// <summary>Las últimas veces que se liberó memoria. Lo escriben la ventana y el segundo plano.</summary>
    public static class DiarioRam
    {
        const string Sitio = @"HKEY_CURRENT_USER\Software\SinixZero", Valor = "MemoriaDiario";

        public static string Linea(DateTime cuando, long bytes, string porque) { return cuando.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "|" + bytes + "|" + porque; }

        public static void Apuntar(long bytes, string porque)
        {
            var l = Leer().ToList();
            l.Add(Linea(DateTime.Now, bytes, porque));
            Registry.SetValue(Sitio, Valor, l.Skip(l.Count - 50).ToArray(), RegistryValueKind.MultiString);
        }

        public static string[] Leer() { return Registry.GetValue(Sitio, Valor, null) as string[] ?? new string[0]; }

        /// <summary>Lo de hoy en una línea y las tres últimas veces. Una línea que no se entiende se salta.</summary>
        public static string Resumen(IEnumerable<string> lineas, DateTime ahora)
        {
            var l = new List<Tuple<DateTime, long, string>>();
            foreach (var t in lineas.Select(x => x.Split('|')))
            {
                DateTime d;
                long b;
                if (t.Length == 3 && DateTime.TryParseExact(t[0], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) && long.TryParse(t[1], out b)) l.Add(Tuple.Create(d, b, t[2]));
            }
            if (l.Count == 0) return "Aún no se ha liberado nada.";
            var hoy = l.Where(x => x.Item1.Date == ahora.Date).ToList();
            string cabeza = hoy.Count == 0 ? "Hoy, ninguna." : "Hoy, " + (hoy.Count == 1 ? "1 vez" : hoy.Count + " veces") + ". La mayor, de " + Residuo.Texto(hoy.Max(x => x.Item2)) + ".";
            foreach (var x in l.AsEnumerable().Reverse().Take(3))
                cabeza += "\n" + (x.Item1.Date == ahora.Date ? "" : x.Item1.ToString("d MMM, ")) + x.Item1.ToString("HH:mm") + "  " + Residuo.Texto(x.Item2) + ", " + x.Item3;
            return cabeza;
        }
    }

    /// <summary>Lo que ocupa y ha trabajado un proceso.</summary>
    public struct Medida { public long Bytes, Procesador; }

    /// <summary>Un programa con todos sus procesos.</summary>
    public class GrupoRam : INotifyPropertyChanged
    {
        public string Clave { get; set; }
        public string Nombre { get; set; }
        public string Ruta { get; set; }
        public string Uso { get { return Residuo.Texto(Bytes); } }
        public string Nota { get; set; }
        public double Parte { get; set; }
        public bool Protegido { get; set; }
        public bool ConVentana { get; set; }
        public bool Excluido { get; set; }
        public bool PuedeSoltar { get { return !Protegido && !Excluido; } }
        public bool PuedeExcluir { get { return !Protegido; } }
        public string TextoExcluir { get { return Excluido ? "Volver a incluir" : "No tocar"; } }
        public bool PuedeCerrar { get { return !Protegido && ConVentana; } }
        public long Bytes, Reservado, Procesador;
        /// <summary>RAM que la gráfica integrada guarda para este programa. Windows no la cuenta en Bytes.</summary>
        public long Graficos;
        public Dictionary<int, Medida> Detalle = new Dictionary<int, Medida>();
        public bool EnPantalla;
        public List<int> Procesos = new List<int>();

        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>El mismo programa, pero solo con algunos de sus procesos.</summary>
        public GrupoRam Solo(List<int> procesos)
        {
            var g = (GrupoRam)MemberwiseClone();
            g.PropertyChanged = null;
            g.Procesos = procesos;
            return g;
        }

        /// <summary>Toma los valores nuevos sin perder la fila, para que no se mueva bajo el ratón.</summary>
        public void Copiar(GrupoRam g)
        {
            bool igual = Uso == g.Uso && Nota == g.Nota && Protegido == g.Protegido && Excluido == g.Excluido && ConVentana == g.ConVentana && Ruta == g.Ruta;
            Bytes = g.Bytes; Reservado = g.Reservado; Procesador = g.Procesador; EnPantalla = g.EnPantalla; Procesos = g.Procesos; Detalle = g.Detalle; Graficos = g.Graficos;
            Ruta = g.Ruta; Nota = g.Nota; Parte = g.Parte; Protegido = g.Protegido; Excluido = g.Excluido; ConVentana = g.ConVentana;
            if (!igual && PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(null));
        }
    }

    /// <summary>
    /// Lee y libera memoria. Solo suelta programas en reposo: nunca el que tienes delante, los que están trabajando,
    /// los de Windows ni los de Riot.
    /// </summary>
    public static class Ram
    {
        const long MinimoASoltar = 5L << 20;
        /// <summary>
        /// Menos de un 2 % de un núcleo durante un segundo es reposo. En unidades de 100 ns.
        /// Si lo pides tú vale hasta un 10 %: ahí caben los que solo laten, y un juego en marcha queda muy por encima.
        /// </summary>
        const long Reposo = 200000, ReposoSiLoPides = 1000000;

        // ---- Reglas, sin tocar Windows ----

        static readonly HashSet<string> DeWindows = new HashSet<string>(new[] {
            "dwm", "csrss", "winlogon", "explorer", "sihost", "ctfmon", "fontdrvhost", "taskhostw", "taskmgr", "startmenuexperiencehost", "shellexperiencehost",
            "shellhost", "searchhost", "textinputhost", "lockapp", "logonui", "consent", "securityhealthsystray", "audiodg", "sinixzero" }, StringComparer.OrdinalIgnoreCase);
        static readonly string[] DeRiot = { "vgtray", "vgc", "vgk", "vgm", "valorant", "riotclient", "riot client", "league of legends", "leagueclient" };

        public static bool EsProtegido(string nombre)
        {
            return DeWindows.Contains(nombre) || DeRiot.Any(r => nombre.StartsWith(r, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>De lo que hay ahora, lo que se puede soltar sin que lo notes.</summary>
        public static List<GrupoRam> EnReposo(IEnumerable<GrupoRam> antes, IEnumerable<GrupoRam> ahora, ICollection<string> noTocar = null, bool loPides = false)
        {
            long tope = loPides ? ReposoSiLoPides : Reposo;
            var cpu = Trabajo(antes);
            var l = new List<GrupoRam>();
            foreach (var g in ahora)
            {
                if (g.Protegido || g.EnPantalla || noTocar != null && noTocar.Contains(g.Clave)) continue;
                // Se mira cada proceso por separado: una pestaña que trabaja no impide soltar las otras veinte.
                // Lo que acaba de abrirse no estaba en la primera lectura y se deja en paz.
                var quietos = Quietos(g, cpu, tope);
                if (quietos.Sum(p => p.Value.Bytes) >= MinimoASoltar) l.Add(g.Solo(quietos.Select(p => p.Key).ToList()));
            }
            return l;
        }

        static Dictionary<int, long> Trabajo(IEnumerable<GrupoRam> l)
        {
            var cpu = new Dictionary<int, long>();
            foreach (var g in l) foreach (var p in g.Detalle) cpu[p.Key] = p.Value.Procesador;
            return cpu;
        }

        static List<KeyValuePair<int, Medida>> Quietos(GrupoRam g, Dictionary<int, long> cpu, long tope)
        {
            return g.Detalle.Where(p => { long a; return cpu.TryGetValue(p.Key, out a) && Math.Abs(p.Value.Procesador - a) < tope; }).ToList();
        }

        public const string Servicios = "+servicios";
        static readonly string[] NiTocar = { @"\Windows Defender", @"\Microsoft Security Client", "Vanguard", "EasyAntiCheat", "BattlEye", "FACEIT", "Antivirus", "Malwarebytes" };

        /// <summary>Un servicio que instaló otro programa. Los de Windows, los antivirus y los antitrampas no cuentan.</summary>
        public static bool EsServicioAjeno(string ruta, string windows)
        {
            if (string.IsNullOrEmpty(ruta) || ruta.StartsWith(windows.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return false;
            return !EsProtegido(System.IO.Path.GetFileNameWithoutExtension(ruta)) && !NiTocar.Any(n => ruta.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>Los servicios de otros programas que están en reposo, o null. Leer su ruta necesita ser administrador; de los que no la dan, no se toca ninguno.</summary>
        public static GrupoRam ServiciosAjenos(IEnumerable<GrupoRam> antes, IEnumerable<GrupoRam> ahora, Func<int, string> ruta)
        {
            var g = ahora.FirstOrDefault(x => x.Clave == "*");
            if (g == null) return null;
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var l = Quietos(g, Trabajo(antes), ReposoSiLoPides).Where(p => EsServicioAjeno(ruta(p.Key), windows)).ToList();
            long suma = l.Sum(p => p.Value.Bytes);
            if (suma < MinimoASoltar) return null;
            return new GrupoRam { Clave = Servicios, Nombre = "Servicios de otros programas", Bytes = suma, Procesos = l.Select(p => p.Key).ToList(), Detalle = l.ToDictionary(p => p.Key, p => p.Value) };
        }

        /// <summary>Si toca liberar sin que lo pidas: poca memoria y sin haberlo hecho hace poco.</summary>
        public static bool Toca(FotoRam f, DateTime ahora, DateTime ultima, int umbral = 10)
        {
            return f.ParteLibre * 100 < umbral && ahora - ultima > TimeSpan.FromMinutes(5);
        }

        /// <summary>De los que soltaron memoria, los que ya han recuperado más de la mitad.</summary>
        public static List<string> Rebotan(IEnumerable<GrupoRam> antes, IEnumerable<GrupoRam> justo, IEnumerable<GrupoRam> luego)
        {
            var j = justo.ToDictionary(g => g.Clave, g => g.Bytes);
            var l = luego.ToDictionary(g => g.Clave, g => g.Bytes);
            return antes.Where(g => j.ContainsKey(g.Clave) && l.ContainsKey(g.Clave) && g.Bytes - j[g.Clave] >= 10L << 20 && l[g.Clave] - j[g.Clave] > (g.Bytes - j[g.Clave]) / 2).Select(g => g.Clave).ToList();
        }

        /// <summary>
        /// La gráfica integrada usa RAM, y eso no se puede soltar: solo vuelve al cerrar el programa.
        /// Se avisa del que más guarda si es mucho. El escritorio no cuenta: no se puede cerrar.
        /// </summary>
        public static GrupoRam MuchosGraficos(IEnumerable<GrupoRam> l)
        {
            return l.Where(g => !g.Protegido && !g.EnPantalla && g.Graficos >= 700L << 20).OrderByDescending(g => g.Graficos).FirstOrDefault();
        }

        public static string Consejo(FotoRam f)
        {
            if (f.Comprometida > f.Total * 1.3) return "Tus programas piden más memoria de la que tienes y Windows usa el disco para compensar. Cerrar alguno ayuda más que liberar.";
            if (f.ParteLibre < 0.10) return "Queda poca. Suelta lo que está en reposo o cierra algún programa.";
            if (f.ParteLibre < 0.25) return "Vas algo justo. Liberar puede ayudar antes de abrir un juego.";
            return "Tienes de sobra. Ahora mismo liberar no hará que el equipo vaya más rápido.";
        }

        // ---- Lectura ----

        static readonly object cerrojo = new object();
        static IntPtr consulta;
        static readonly IntPtr[] contadores = new IntPtr[5];

        public static FotoRam Leer()
        {
            var p = new PERFORMANCE_INFORMATION { cb = Marshal.SizeOf(typeof(PERFORMANCE_INFORMATION)) };
            if (!GetPerformanceInfo(ref p, p.cb)) throw new Win32Exception();
            long pagina = (long)p.PageSize;
            var f = new FotoRam { Total = (long)p.PhysicalTotal * pagina, Comprometida = (long)p.CommitTotal * pagina, Limite = (long)p.CommitLimit * pagina };
            lock (cerrojo)
            {
                if (consulta == IntPtr.Zero)
                {
                    Pdh(PdhOpenQuery(null, IntPtr.Zero, out consulta));
                    var nombres = new[] { "Standby Cache Reserve Bytes", "Standby Cache Normal Priority Bytes", "Standby Cache Core Bytes", "Modified Page List Bytes", "Free & Zero Page List Bytes" };
                    for (int i = 0; i < nombres.Length; i++) Pdh(PdhAddEnglishCounter(consulta, "\\Memory\\" + nombres[i], IntPtr.Zero, out contadores[i]));
                }
                Pdh(PdhCollectQueryData(consulta));
                f.Cache = Contador(0) + Contador(1) + Contador(2);
                f.Modificada = Contador(3);
                f.Libre = Contador(4);
            }
            return f;
        }

        static long Contador(int i)
        {
            uint tipo;
            PDH_VALOR v;
            Pdh(PdhGetFormattedCounterValue(contadores[i], 0x400, out tipo, out v));
            return v.Valor;
        }

        static void Pdh(uint r) { if (r != 0) throw new InvalidOperationException("Windows no deja leer el estado de la memoria (0x" + r.ToString("X8") + ")."); }

        /// <summary>Todos los programas de tu sesión, y los servicios juntos en una fila. Es una sola llamada: no abre los procesos.</summary>
        public static List<GrupoRam> Programas()
        {
            uint propia, delante;
            ProcessIdToSessionId(GetCurrentProcessId(), out propia);
            GetWindowThreadProcessId(GetForegroundWindow(), out delante);
            var ventanas = new HashSet<int>();
            EnumWindows((h, l) =>
            {
                uint pid;
                if (IsWindowVisible(h) && GetWindowTextLength(h) > 0 && GetWindowThreadProcessId(h, out pid) != 0) ventanas.Add((int)pid);
                return true;
            }, IntPtr.Zero);

            var grupos = new Dictionary<string, GrupoRam>(StringComparer.OrdinalIgnoreCase);
            int tam = 1 << 20, hace;
            IntPtr m = Marshal.AllocHGlobal(tam);
            try
            {
                int r;
                while ((r = NtQuerySystemInformation(5, m, tam, out hace)) == unchecked((int)0xC0000004))
                {
                    Marshal.FreeHGlobal(m);
                    m = IntPtr.Zero;
                    tam = Math.Max(tam * 2, hace + 65536);
                    m = Marshal.AllocHGlobal(tam);
                }
                if (r != 0) throw new InvalidOperationException("Windows no deja leer los programas abiertos (0x" + r.ToString("X8") + ").");
                // Posiciones de SYSTEM_PROCESS_INFORMATION en 64 bits.
                for (IntPtr p = m; ;)
                {
                    int siguiente = Marshal.ReadInt32(p), pid = (int)Marshal.ReadInt64(p, 80);
                    string nombre = pid == 0 ? "" : Marshal.PtrToStringUni(Marshal.ReadIntPtr(p, 64), Marshal.ReadInt16(p, 56) / 2);
                    bool mia = Marshal.ReadInt32(p, 100) == propia;
                    if (nombre.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) nombre = nombre.Substring(0, nombre.Length - 4);
                    if (pid != 0)
                    {
                        bool comprimida = nombre == "Memory Compression";
                        string clave = comprimida ? nombre : mia ? nombre : "*";
                        GrupoRam g;
                        if (!grupos.TryGetValue(clave, out g))
                            grupos[clave] = g = new GrupoRam { Clave = clave, Nombre = comprimida ? "Memoria comprimida por Windows" : mia ? nombre : "Windows y sus servicios", Protegido = !mia || comprimida || EsProtegido(nombre) };
                        g.Procesos.Add(pid);
                        g.Bytes += Marshal.ReadInt64(p, comprimida ? 144 : 8);
                        g.Reservado += Marshal.ReadInt64(p, 200);
                        long trabajo = Marshal.ReadInt64(p, 40) + Marshal.ReadInt64(p, 48);
                        g.Procesador += trabajo;
                        g.Detalle[pid] = new Medida { Bytes = Marshal.ReadInt64(p, 8), Procesador = trabajo };
                        g.EnPantalla |= pid == delante;
                        g.ConVentana |= ventanas.Contains(pid);
                    }
                    if (siguiente == 0) break;
                    p = IntPtr.Add(p, siguiente);
                }
            }
            finally { Marshal.FreeHGlobal(m); }
            return grupos.Values.OrderByDescending(g => g.Bytes).ToList();
        }

        static readonly Dictionary<string, string> nombresLeidos = new Dictionary<string, string>(), rutasLeidas = new Dictionary<string, string>();

        /// <summary>Deja leer la ruta de los servicios. Solo con permiso de administrador.</summary>
        public static void VerServicios() { Privilegio("SeDebugPrivilege"); }

        public static string RutaDe(int pid)
        {
            IntPtr h = OpenProcess(0x1000, false, pid);
            if (h == IntPtr.Zero) return null;
            var ruta = new StringBuilder(1024);
            int largo = ruta.Capacity;
            bool bien = QueryFullProcessImageName(h, 0, ruta, ref largo);
            CloseHandle(h);
            return bien ? ruta.ToString() : null;
        }

        /// <summary>«Google Chrome» en vez de «chrome». Se lee del programa una sola vez.</summary>
        public static string NombreDe(GrupoRam g)
        {
            string n;
            lock (nombresLeidos) if (nombresLeidos.TryGetValue(g.Clave, out n)) { g.Ruta = rutasLeidas[g.Clave]; return n; }
            n = g.Nombre;
            g.Ruta = g.Clave == "*" || g.Clave == "Memory Compression" ? null : RutaDe(g.Procesos[0]);
            if (g.Ruta != null)
            {
                try
                {
                    string d = FileVersionInfo.GetVersionInfo(g.Ruta).FileDescription;
                    if (!string.IsNullOrWhiteSpace(d)) n = d.Trim();
                }
                catch (System.IO.FileNotFoundException) { }
            }
            lock (nombresLeidos) { nombresLeidos[g.Clave] = n; rutasLeidas[g.Clave] = g.Ruta; }
            return n;
        }

        /// <summary>
        /// La RAM que la gráfica integrada guarda para cada programa, y en total. Varios programas pueden compartir la misma,
        /// así que la suma de las filas puede pasar del total. Devuelve 0 si este Windows no lo cuenta.
        /// </summary>
        public static long LeerGraficos(IEnumerable<GrupoRam> grupos)
        {
            var de = new Dictionary<int, GrupoRam>();
            foreach (var g in grupos) { g.Graficos = 0; foreach (int p in g.Procesos) de[p] = g; }
            foreach (var x in Instancias("\\GPU Process Memory(*)\\Shared Usage"))
            {
                // «pid_1234_luid_0x…»
                var t = x.Key.Split('_');
                int pid;
                GrupoRam g;
                if (t.Length > 1 && int.TryParse(t[1], out pid) && de.TryGetValue(pid, out g)) g.Graficos += x.Value;
            }
            return Instancias("\\GPU Adapter Memory(*)\\Shared Usage").Sum(x => x.Value);
        }

        static List<KeyValuePair<string, long>> Instancias(string contador)
        {
            var l = new List<KeyValuePair<string, long>>();
            IntPtr q, c;
            if (PdhOpenQuery(null, IntPtr.Zero, out q) != 0) return l;
            try
            {
                int tam = 0, n = 0;
                if (PdhAddEnglishCounter(q, contador, IntPtr.Zero, out c) != 0 || PdhCollectQueryData(q) != 0) return l;
                if (PdhGetFormattedCounterArray(c, 0x400, ref tam, ref n, IntPtr.Zero) != 0x800007D2 || tam == 0) return l;
                IntPtr m = Marshal.AllocHGlobal(tam);
                try
                {
                    // Cada elemento: nombre, estado y valor, de 8 bytes cada uno.
                    if (PdhGetFormattedCounterArray(c, 0x400, ref tam, ref n, m) == 0)
                        for (int i = 0; i < n; i++) l.Add(new KeyValuePair<string, long>(Marshal.PtrToStringUni(Marshal.ReadIntPtr(m, i * 24)), Marshal.ReadInt32(m, i * 24 + 8) > 1 ? 0 : Marshal.ReadInt64(m, i * 24 + 16)));
                }
                finally { Marshal.FreeHGlobal(m); }
            }
            finally { PdhCloseQuery(q); }
            return l;
        }

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhGetFormattedCounterArray(IntPtr c, uint formato, ref int tam, ref int n, IntPtr m);
        [DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr q);

        // ---- Liberar ----

        /// <summary>Pide a cada proceso que suelte lo que no usa. Si lo vuelve a necesitar, lo recupera solo. Devuelve cuántos lo hicieron.</summary>
        public static int Soltar(IEnumerable<GrupoRam> grupos)
        {
            int n = 0;
            foreach (var g in grupos)
            {
                if (g.Protegido) continue;
                foreach (int pid in g.Procesos)
                {
                    IntPtr h = OpenProcess(0x1100, false, pid);     // consultar y cambiar el límite de memoria; nada más
                    if (h == IntPtr.Zero) continue;
                    if (K32EmptyWorkingSet(h)) n++;
                    CloseHandle(h);
                }
            }
            return n;
        }

        /// <summary>Lo mismo, con SinixZero.</summary>
        public static void SoltarEsta() { K32EmptyWorkingSet(GetCurrentProcess()); }

        /// <summary>Pide cerrar las ventanas, como la X. Si hay algo sin guardar, el programa pregunta.</summary>
        public static bool Cerrar(GrupoRam g)
        {
            bool alguna = false;
            foreach (int pid in g.Procesos)
            {
                try { using (var p = Process.GetProcessById(pid)) alguna |= p.CloseMainWindow(); }
                catch (ArgumentException) { }            // ya se había cerrado
                catch (InvalidOperationException) { }
            }
            return alguna;
        }

        /// <summary>
        /// Lo que solo puede hacer un administrador y gana memoria de verdad: juntar las páginas iguales de los programas,
        /// compactar el Registro y guardar en disco lo que acaban de soltar. Devuelve lo que Windows no dejó hacer.
        /// </summary>
        public static List<string> Compactar()
        {
            var no = new List<string>();
            Privilegio("SeProfileSingleProcessPrivilege");
            var c = new PAGINAS_IGUALES();
            if (NtSetSystemInformation(130, ref c, Marshal.SizeOf(typeof(PAGINAS_IGUALES))) != 0) no.Add("juntar páginas iguales");
            if (NtSetSystemInformation(155, IntPtr.Zero, 0) != 0) no.Add("compactar el Registro");
            int guardar = 3;
            if (NtSetSystemInformation(80, ref guardar, 4) != 0) no.Add("guardar los cambios pendientes");
            return no;
        }

        /// <summary>Lo anterior y, además, vaciar la caché. Eso último no gana memoria: solo la cambia de sitio.</summary>
        public static List<string> AFondo()
        {
            Privilegio("SeIncreaseQuotaPrivilege");
            Privilegio("SeProfileSingleProcessPrivilege");
            bool cache = SetSystemFileCacheSize(new IntPtr(-1), new IntPtr(-1), 0);
            var no = Compactar();
            if (!cache) no.Add("reducir la caché del sistema");
            int vaciar = 4;
            if (NtSetSystemInformation(80, ref vaciar, 4) != 0) no.Add("vaciar la caché de archivos");
            return no;
        }

        static void Privilegio(string nombre)
        {
            IntPtr t;
            if (!OpenProcessToken(GetCurrentProcess(), 0x28, out t)) throw new Win32Exception();
            try
            {
                var p = new TOKEN_PRIVILEGES { Cuantos = 1, Atributos = 2 };
                if (!LookupPrivilegeValue(null, nombre, out p.Luid)) throw new Win32Exception();
                bool bien = AdjustTokenPrivileges(t, false, ref p, 0, IntPtr.Zero, IntPtr.Zero);
                int e = Marshal.GetLastWin32Error();
                if (!bien || e != 0) throw new Win32Exception(e);
            }
            finally { CloseHandle(t); }
        }

        // ---- Windows ----

        [StructLayout(LayoutKind.Sequential)]
        struct PERFORMANCE_INFORMATION
        {
            public int cb;
            public UIntPtr CommitTotal, CommitLimit, CommitPeak, PhysicalTotal, PhysicalAvailable, SystemCache, KernelTotal, KernelPaged, KernelNonpaged, PageSize;
            public int HandleCount, ProcessCount, ThreadCount;
        }

        [StructLayout(LayoutKind.Explicit, Size = 16)]
        struct PDH_VALOR { [FieldOffset(0)] public uint Estado; [FieldOffset(8)] public long Valor; }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct TOKEN_PRIVILEGES { public int Cuantos; public long Luid; public int Atributos; }

        delegate bool PorVentana(IntPtr h, IntPtr l);

        [DllImport("kernel32.dll", EntryPoint = "K32GetPerformanceInfo", SetLastError = true)] static extern bool GetPerformanceInfo(ref PERFORMANCE_INFORMATION p, int cb);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool K32EmptyWorkingSet(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetSystemFileCacheSize(IntPtr minimo, IntPtr maximo, int opciones);
        [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(uint pid, out uint sesion);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int acceso, bool hereda, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int opciones, StringBuilder ruta, ref int largo);
        [DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int clase, IntPtr m, int tam, out int hace);
        [StructLayout(LayoutKind.Sequential)] struct PAGINAS_IGUALES { public IntPtr Aviso; public UIntPtr Juntadas; public int Opciones; }
        [DllImport("ntdll.dll")] static extern int NtSetSystemInformation(int clase, ref int orden, int tam);
        [DllImport("ntdll.dll")] static extern int NtSetSystemInformation(int clase, ref PAGINAS_IGUALES orden, int tam);
        [DllImport("ntdll.dll")] static extern int NtSetSystemInformation(int clase, IntPtr orden, int tam);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr h, int acceso, out IntPtr t);
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValue(string equipo, string nombre, out long luid);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr t, bool quitar, ref TOKEN_PRIVILEGES p, int tam, IntPtr antes, IntPtr hace);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool EnumWindows(PorVentana f, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhOpenQuery(string origen, IntPtr datos, out IntPtr q);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhAddEnglishCounterW")] static extern uint PdhAddEnglishCounter(IntPtr q, string ruta, IntPtr datos, out IntPtr c);
        [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr q);
        [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(IntPtr c, uint formato, out uint tipo, out PDH_VALOR v);
    }
}
