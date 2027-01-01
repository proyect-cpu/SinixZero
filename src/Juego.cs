using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace SinixZero
{
    /// <summary>
    /// Mientras hay un juego delante, pone los programas de fondo en modo eficiencia, el mismo que enseña el Administrador de tareas.
    /// Windows los lleva a los núcleos pequeños y les quita consumo, y eso queda para el juego. Al salir, cada uno vuelve a como estaba.
    /// No cierra nada, no toca el juego y no necesita ser administrador.
    /// </summary>
    public static class Freno
    {
        /// <summary>Un proceso frenado y qué se le cambió. La hora evita confundirlo con otro que herede su número.</summary>
        public class Frenado
        {
            public int Pid;
            public long Hora;
            public bool Prioridad, Eficiencia;
            public override string ToString() { return Pid + "|" + Hora + "|" + (Prioridad ? 1 : 0) + "|" + (Eficiencia ? 1 : 0); }
            public static Frenado Leer(string t)
            {
                var p = (t ?? "").Split('|');
                int pid;
                long hora;
                return p.Length == 4 && int.TryParse(p[0], out pid) && long.TryParse(p[1], out hora) ? new Frenado { Pid = pid, Hora = hora, Prioridad = p[2] == "1", Eficiencia = p[3] == "1" } : null;
            }
        }

        // A pantalla completa también se ve un vídeo o una presentación.
        static readonly string[] NoSonJuegos = { "chrome", "msedge", "firefox", "zen", "brave", "opera", "vivaldi", "librewolf", "waterfox", "floorp", "vlc", "mpc-", "mpv", "powerpnt", "netflix", "disney", "photos", "acrord", "acrobat", "claude", "code", "devenv", "mstsc", "explorer", "applicationframehost" };

        // Voz, grabación, sonido, mandos y control del equipo: frenarlos se nota en la partida.
        static readonly string[] Intocables = {
            "discord", "teams", "ms-teams", "zoom", "skype", "teamspeak", "ts3client", "mumble", "guilded", "whatsapp", "telegram", "slack",
            "obs", "streamlabs", "xsplit", "medal", "outplayed", "overwolf", "nvidia", "nvcontainer", "nvsphelper", "radeon", "amdrs", "parsec", "sunshine", "moonlight",
            "voicemeeter", "equalizer", "peace", "nahimic", "dolby", "rtkaud", "realtek", "spotify", "music", "tidal",
            "steam", "gameoverlayui", "ds4windows", "dsx", "rewasd", "joytokey", "autohotkey",
            "razer", "icue", "corsair", "lghub", "logi", "steelseries", "ghub", "armoury", "asus", "omen", "hp.omen", "msiafterburner", "rtss", "fancontrol", "signalrgb", "processlasso", "processgovernor", "bitsum", "windhawk", "vrserver", "vrcompositor", "vrmonitor", "ovrserver" };

        static bool Empieza(string nombre, string[] l) { return l.Any(x => nombre.StartsWith(x, StringComparison.OrdinalIgnoreCase)); }

        public static bool EsJuego(string nombre) { return !Empieza(nombre, NoSonJuegos); }

        /// <summary>Lo que se puede frenar: nada de Windows, de Riot, de lo que elegiste no tocar ni de la carpeta del juego.</summary>
        public static List<int> Elegir(IEnumerable<GrupoRam> programas, ICollection<string> noTocar, string rutaJuego, Func<int, string> ruta)
        {
            string carpeta = rutaJuego == null ? null : Path.GetDirectoryName(rutaJuego) + "\\";
            // steamwebhelper es la tienda de Steam; el que lleva los mandos es steam.
            return programas.Where(g => !g.Protegido && !g.EnPantalla && !noTocar.Contains(g.Clave) && (g.Clave.Equals("steamwebhelper", StringComparison.OrdinalIgnoreCase) || !Empieza(g.Clave, Intocables)))
                .SelectMany(g => g.Procesos)
                .Where(p =>
                {
                    string r = ruta(p);
                    // Sin ruta no se sabe qué es: suele ser de otra cuenta o de un antitrampas.
                    return r != null && Ram.EsAjeno(r) && (carpeta == null || !r.StartsWith(carpeta, StringComparison.OrdinalIgnoreCase));
                }).ToList();
        }

        public static List<Frenado> Frenar(IEnumerable<int> procesos)
        {
            var l = new List<Frenado>();
            foreach (int pid in procesos)
            {
                IntPtr h = OpenProcess(0x1200, false, pid);     // consultar y cambiar cómo se reparte el procesador; nada más
                if (h == IntPtr.Zero) continue;
                var f = new Frenado { Pid = pid, Hora = Nacio(h) };
                // Solo lo que está como viene. Si el programa ya eligió su prioridad o su modo, sabrá por qué.
                if (f.Hora != 0 && GetPriorityClass(h) == Normal) f.Prioridad = SetPriorityClass(h, Menor);
                var e = new EFICIENCIA { Version = 1 };
                if (f.Hora != 0 && GetProcessInformation(h, 4, ref e, 12) && e.Control == 0)
                {
                    e = new EFICIENCIA { Version = 1, Control = 1, Estado = 1 };
                    f.Eficiencia = SetProcessInformation(h, 4, ref e, 12);
                }
                CloseHandle(h);
                if (f.Prioridad || f.Eficiencia) l.Add(f);
            }
            return l;
        }

        public static int Soltar(IEnumerable<Frenado> l)
        {
            int n = 0;
            foreach (var f in l)
            {
                IntPtr h = OpenProcess(0x1200, false, f.Pid);
                if (h == IntPtr.Zero) continue;
                if (Nacio(h) == f.Hora)
                {
                    bool bien = true;
                    if (f.Prioridad && GetPriorityClass(h) == Menor) bien = SetPriorityClass(h, Normal);
                    var e = new EFICIENCIA { Version = 1 };     // control a cero: vuelve a decidir Windows
                    if (f.Eficiencia) bien &= SetProcessInformation(h, 4, ref e, 12);
                    if (bien) n++;
                }
                CloseHandle(h);
            }
            return n;
        }

        // ---- Una partida ----

        static readonly List<Frenado> puestos = new List<Frenado>();
        static readonly HashSet<int> mirados = new HashSet<int>();
        static DateTime empezo;
        static string juego;
        const string Pendientes = "JuegoFrenados", Ultima = "JuegoUltimo";

        public static int Cuantos { get { return puestos.Count; } }

        /// <summary>Lo llama el segundo plano cada pocos segundos, mientras haya algo a pantalla completa.</summary>
        public static void Jugando(AjustesRam ajustes)
        {
            uint pid;
            GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            var l = Ram.Programas();
            var g = l.FirstOrDefault(x => x.EnPantalla);
            if (g == null || g.Protegido && !Ram.EsDeRiot(g.Clave) || !EsJuego(g.Clave)) { Terminar(); return; }
            if (juego == null) { juego = Ram.NombreDe(g); empezo = DateTime.Now; }
            // Solo lo nuevo: a lo ya frenado no se insiste.
            var nuevos = Elegir(l, ajustes.NoTocar, Ram.RutaDe((int)pid), Ram.RutaDe).Where(p => mirados.Add(p)).ToList();
            if (nuevos.Count == 0) return;
            puestos.AddRange(Frenar(nuevos));
            // Si este proceso muriera a media partida, el siguiente los devuelve.
            Registry.SetValue(Tuyo.Sitio, Pendientes, puestos.Select(x => x.ToString()).ToArray(), RegistryValueKind.MultiString);
        }

        public static void Terminar()
        {
            if (juego == null) return;
            Soltar(puestos);
            int minutos = (int)Math.Round((DateTime.Now - empezo).TotalMinutes);
            Registry.SetValue(Tuyo.Sitio, Ultima, empezo.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "|" + juego.Replace("|", " ") + "|" + minutos + "|" + puestos.Count);
            juego = null;
            puestos.Clear();
            mirados.Clear();
            Olvidar();
        }

        static void Olvidar() { using (var k = Tuyo.Abrir(@"Software\SinixZero", true)) if (k != null) k.DeleteValue(Pendientes, false); }

        /// <summary>Devuelve lo que se quedó frenado si el segundo plano se cortó a media partida.</summary>
        public static void Recuperar()
        {
            var l = Registry.GetValue(Tuyo.Sitio, Pendientes, null) as string[];
            if (l == null) return;
            Soltar(l.Select(Frenado.Leer).Where(x => x != null));
            Olvidar();
        }

        /// <summary>«Ayer a las 21:10, Fortnite: 42 minutos con 63 procesos frenados.», o null.</summary>
        public static string Resumen(string linea)
        {
            var t = (linea ?? "").Split('|');
            DateTime d;
            int minutos, n;
            if (t.Length != 4 || !DateTime.TryParseExact(t[0], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) || !int.TryParse(t[2], out minutos) || !int.TryParse(t[3], out n)) return null;
            return Idioma.De("La última vez: ") + t[1] + Idioma.De(", el ") + d.ToString(Idioma.De("d MMM 'a las' HH:mm"), Idioma.Cultura) + ". " + (minutos < 1 ? Idioma.De("Menos de un minuto") : minutos == 1 ? Idioma.De("1 minuto") : minutos + Idioma.De(" minutos")) + Idioma.De(" con ") + (n == 1 ? Idioma.De("1 proceso frenado.") : n + Idioma.De(" procesos frenados."));
        }

        public static string Ultimo() { return Resumen(Registry.GetValue(Tuyo.Sitio, Ultima, null) as string); }

        // ---- Windows ----

        const int Normal = 0x20, Menor = 0x4000;
        static long Nacio(IntPtr h) { long a, b, c, d; return GetProcessTimes(h, out a, out b, out c, out d) ? a : 0; }

        [StructLayout(LayoutKind.Sequential)] struct EFICIENCIA { public uint Version, Control, Estado; }
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int acceso, bool hereda, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern int GetPriorityClass(IntPtr h);
        [DllImport("kernel32.dll")] static extern bool SetPriorityClass(IntPtr h, int clase);
        [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h, out long nace, out long muere, out long nucleo, out long usuario);
        [DllImport("kernel32.dll")] static extern bool GetProcessInformation(IntPtr h, int clase, ref EFICIENCIA e, int tam);
        [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int clase, ref EFICIENCIA e, int tam);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    }
}
