using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SinixZero
{
    /// <summary>
    /// Recuerda cuándo vio bien cada ajuste por última vez. Así se sabe cuáles se deshicieron después y entre qué fechas.
    /// Solo sirve para mostrar avisos: los valores originales están en Copia.
    /// </summary>
    public class Memoria
    {
        const string Ignorado = "ignorado";
        readonly string clave;     // null: solo en memoria
        readonly Dictionary<string, string> datos = new Dictionary<string, string>();

        public Memoria(string sid)
        {
            if (sid == null) return;
            clave = sid + @"\Software\SinixZero\Vistos";
            using (var k = Registry.Users.OpenSubKey(clave))
                if (k != null) foreach (var n in k.GetValueNames()) datos[n] = Convert.ToString(k.GetValue(n));
        }

        public DateTime? Visto(string id)
        {
            string v;
            DateTime f;
            return datos.TryGetValue(id, out v) && DateTime.TryParseExact(v, "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out f) ? f : (DateTime?)null;
        }

        public void Ver(string id, DateTime cuando) { Guardar(id, cuando.ToString("s", CultureInfo.InvariantCulture)); }
        public void Ignorar(string id) { Guardar(id, Ignorado); }

        public void Olvidar(string id)
        {
            if (!datos.Remove(id) || clave == null) return;
            using (var k = Registry.Users.CreateSubKey(clave)) k.DeleteValue(id, false);
        }

        void Guardar(string id, string valor)
        {
            datos[id] = valor;
            if (clave == null) return;
            using (var k = Registry.Users.CreateSubKey(clave)) k.SetValue(id, valor);
        }
    }

    /// <summary>Las preferencias son de quien usa el escritorio, aunque otra cuenta haya dado el permiso de administrador.</summary>
    public static class Tuyo
    {
        static string sid;
        public static string Raiz { get { return sid == null ? "HKEY_CURRENT_USER" : @"HKEY_USERS\" + sid; } }
        public static string Sitio { get { return Raiz + @"\Software\SinixZero"; } }
        public static void Es(string s) { sid = s == SistemaWindows.SidActual() ? null : s; }
        public static RegistryKey Abrir(string clave, bool escribir) { return sid == null ? Registry.CurrentUser.OpenSubKey(clave, escribir) : Registry.Users.OpenSubKey(sid + "\\" + clave, escribir); }
    }

    /// <summary>
    /// Mira si algo deshizo tus ajustes y termina. Lo abre el segundo plano dos veces al día, en un proceso aparte
    /// para no cargar el catálogo en el que se queda abierto.
    /// </summary>
    public static class Comprobacion
    {
        public const string Argumento = "--comprobar";

        /// <summary>Cuántos ajustes se han deshecho desde la última vez que se avisó.</summary>
        public static int Ejecutar()
        {
            using (var p = System.Diagnostics.Process.GetCurrentProcess()) p.PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal;
            string sid = SistemaWindows.SidActual();
            bool juego = "juego".Equals(Registry.GetValue(Tuyo.Sitio, "Modo", null));
            var deshechos = Deshechos(Catalogo.Cargar(), new Motor(new SistemaWindows(sid), new Copia(null, false)), new Memoria(sid), juego);
            var avisados = Convert.ToString(Registry.GetValue(Tuyo.Sitio, "Avisados", "")).Split(',');
            Registry.SetValue(Tuyo.Sitio, "Avisados", string.Join(",", deshechos));
            return deshechos.Except(avisados).Count();
        }

        public static List<string> Deshechos(IEnumerable<Ajuste> catalogo, Motor motor, Memoria memoria, bool juego)
        {
            var l = new List<string>();
            foreach (var a in catalogo.Where(a => memoria.Visto(a.Id) != null && !(juego && a.Vanguard)))
            {
                var e = motor.EstadoDe(a);
                if (e == Estado.Aplicado) memoria.Ver(a.Id, DateTime.Now);     // acota mejor cuándo se deshizo
                else if (e != Estado.NoDisponible) l.Add(a.Id);
            }
            return l;
        }
    }

    public class Actualizacion
    {
        public string Titulo { get; set; }
        public DateTime Fecha;
        public int Resultado, Error, Fallos;
        public bool Bien { get { return Resultado == 2 || Resultado == 3; } }
        public string RiesgoTexto { get { return Bien ? Idioma.De("Instalada") : Idioma.De("Falló"); } }
        public string Cuando { get { return Fecha.ToString(Idioma.De("d MMM yyyy, HH:mm"), Idioma.Cultura) + (Bien && Fallos > 0 ? Idioma.De(". Falló antes ") + (Fallos == 1 ? Idioma.De("una vez") : Fallos + Idioma.De(" veces")) : ""); } }
        public string Motivo { get { return Bien ? null : WindowsUpdate.Explicar(Error); } }
        public bool TieneMotivo { get { return !Bien; } }
    }

    public static class WindowsUpdate
    {
        /// <summary>Historial de Windows, de más nuevo a más viejo, sin las definiciones diarias del antivirus.</summary>
        public static List<Actualizacion> Leer()
        {
            var l = new List<Actualizacion>();
            object sesion = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"));
            try
            {
                object b = Com.Llama(sesion, "CreateUpdateSearcher");
                int n = (int)Com.Llama(b, "GetTotalHistoryCount");
                if (n == 0) return l;
                object h = Com.Llama(b, "QueryHistory", 0, Math.Min(n, 300));
                for (int i = 0; i < (int)Com.Lee(h, "Count"); i++)
                {
                    object x = Com.Lee(h, "Item", i);
                    if ((int)Com.Lee(x, "Operation") != 1) continue;
                    l.Add(new Actualizacion { Titulo = (string)Com.Lee(x, "Title"), Fecha = ((DateTime)Com.Lee(x, "Date")).ToLocalTime(), Resultado = (int)Com.Lee(x, "ResultCode"), Error = (int)Com.Lee(x, "HResult") });
                }
            }
            finally { Marshal.ReleaseComObject(sesion); }
            return Resumir(l);
        }

        /// <summary>Un reintento que acaba bien cuenta como instalada, no como fallo.</summary>
        public static List<Actualizacion> Resumir(IEnumerable<Actualizacion> todas)
        {
            return todas.Where(x => !string.IsNullOrEmpty(x.Titulo) && !x.Titulo.Contains("KB2267602") && x.Resultado >= 2)
                .GroupBy(x => x.Titulo)
                .Select(g =>
                {
                    var o = g.OrderByDescending(x => x.Fecha).ToList();
                    var ultima = o.FirstOrDefault(x => x.Bien) ?? o[0];
                    ultima.Fallos = o.Count(x => !x.Bien);
                    return ultima;
                })
                .OrderByDescending(x => x.Fecha).ToList();
        }

        /// <summary>Actualizaciones que entraron después de ver bien un ajuste. Es una sospecha, no una prueba.</summary>
        public static List<Actualizacion> Sospechosas(IEnumerable<Actualizacion> historial, DateTime desde)
        {
            var l = historial.Where(x => x.Bien && x.Fecha > desde && !Regex.IsMatch(x.Titulo, "KB890830|KB4052623|KB5007651")).ToList();
            // Las de Windows llevan su número de compilación entre paréntesis: (26300.10251).
            var windows = l.Where(x => Regex.IsMatch(x.Titulo, @"\(\d{5}\.\d+\)")).ToList();
            return windows.Count > 0 ? windows : l;
        }

        public static string Explicar(int error)
        {
            string codigo = "0x" + error.ToString("X8");
            switch (codigo)
            {
                case "0x80240034": return Idioma.De("No se pudo descargar. Windows suele reintentarlo solo. ") + codigo;
                case "0x80240016": return Idioma.De("Había otra instalación en marcha. ") + codigo;
                case "0x80070070": return Idioma.De("Falta espacio en el disco. Prueba la sección Limpieza. ") + codigo;
                case "0x80073712":
                case "0x800F081F": return Idioma.De("Hay archivos de Windows dañados. Prueba la sección Reparar. ") + codigo;
                case "0x800F0922": return Idioma.De("Falló la conexión o falta sitio en la partición de arranque. ") + codigo;
                default: return Idioma.De("Código ") + codigo;
            }
        }
    }

    public class Requisito
    {
        public string Nombre, Ayuda;
        public bool? Bien;         // null: Windows no lo dice
    }

    /// <summary>Lo que Riot pide para Vanguard. Fuente: support.riotgames.com, «Vanguard Security Requirements».</summary>
    public static class Vanguard
    {
        [StructLayout(LayoutKind.Sequential)]
        struct InfoTpm { public uint Estructura, Version, Interfaz, Revision; }

        [DllImport("tbs.dll")]
        static extern uint Tbsi_GetDeviceInfo(uint tam, out InfoTpm info);

        public static bool Instalado()
        {
            using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\vgk")) return k != null;
        }

        public static List<Requisito> Leer()
        {
            bool? vbs = null, hvci = null, iommu = null, tpm = null;
            try
            {
                using (var b = new ManagementObjectSearcher(@"root\Microsoft\Windows\DeviceGuard", "SELECT * FROM Win32_DeviceGuard"))
                    foreach (ManagementObject o in b.Get())
                    {
                        vbs = Convert.ToInt32(o["VirtualizationBasedSecurityStatus"]) == 2;
                        hvci = Contiene(o["SecurityServicesRunning"], 2);
                        iommu = Contiene(o["AvailableSecurityProperties"], 3);
                    }
            }
            catch (ManagementException) { }
            catch (COMException) { }
            try
            {
                InfoTpm i;
                tpm = Tbsi_GetDeviceInfo(16, out i) == 0 && i.Version == 2;
            }
            catch (DllNotFoundException) { }
            object s = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled", null);
            string bios = Idioma.De("Se activa en la BIOS de tu placa.");
            return new List<Requisito>
            {
                new Requisito { Nombre = "TPM 2.0", Bien = tpm, Ayuda = bios },
                new Requisito { Nombre = Idioma.De("Arranque seguro (Secure Boot)"), Bien = s == null ? (bool?)null : 1.Equals(s), Ayuda = bios },
                new Requisito { Nombre = Idioma.De("Integridad de memoria (HVCI)"), Bien = hvci, Ayuda = Idioma.De("Se activa en Seguridad de Windows, Aislamiento del núcleo.") },
                new Requisito { Nombre = Idioma.De("Seguridad basada en virtualización (VBS)"), Bien = vbs, Ayuda = Idioma.De("Se activa junto con la integridad de memoria.") },
                new Requisito { Nombre = Idioma.De("Protección de memoria IOMMU"), Bien = iommu, Ayuda = bios + " Suele llamarse VT-d o AMD-Vi." }
            };
        }

        static bool Contiene(object lista, uint n)
        {
            var l = lista as uint[];
            return l != null && l.Contains(n);
        }
    }
}
