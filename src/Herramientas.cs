using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace SinixZero
{
    /// <summary>Datos del equipo que deciden qué conviene recomendar.</summary>
    public class Equipo
    {
        public string Procesador = "", Windows = "", Compilacion = "";
        public double MemoriaGB, LibreGB, DiscoGB;
        public bool UsaXbox, Insider;

        public static Equipo Leer(ISistema sistema)
        {
            var e = new Equipo();
            const string v = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion";
            e.Compilacion = Registry.GetValue(v, "CurrentBuild", "") + "." + Registry.GetValue(v, "UBR", "0");
            e.Windows = "Windows 11 " + Registry.GetValue(v, "DisplayVersion", "") + " (" + e.Compilacion + ")";
            e.Procesador = Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "")).Trim();
            var m = new Memoria64 { Tamano = 64 };
            if (GlobalMemoryStatusEx(ref m)) e.MemoriaGB = m.Total / (double)(1 << 30);
            var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
            e.LibreGB = d.AvailableFreeSpace / (double)(1 << 30);
            e.DiscoGB = d.TotalSize / (double)(1 << 30);
            e.UsaXbox = sistema.AppInstalada("Microsoft.GamingApp");
            e.Insider = 1.Equals(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\WindowsSelfHost\Applicability", "IsBuildFlightingEnabled", 0));
            return e;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Memoria64 { public uint Tamano, Carga; public ulong Total, Libre, TotalPagina, LibrePagina, TotalVirtual, LibreVirtual, Extra; }

        [DllImport("kernel32.dll")]
        static extern bool GlobalMemoryStatusEx(ref Memoria64 m);

        /// <summary>Tarda: se pide aparte para no retrasar la ventana.</summary>
        public static string LeerGrafica()
        {
            try
            {
                using (var b = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                    return string.Join(" y ", b.Get().Cast<ManagementObject>().Select(o => Convert.ToString(o["Name"])).Distinct());
            }
            catch (ManagementException) { return "Desconocida"; }
            catch (COMException) { return "Desconocida"; }
        }

        /// <summary>null si conviene; si no, el motivo para no marcarlo en este equipo.</summary>
        public string Motivo(Ajuste a)
        {
            switch (a.Si)
            {
                // 9 y no 8: Windows descuenta o redondea parte de la memoria instalada.
                case "modesto": return MemoriaGB > 0 && MemoriaGB <= 9 ? null : "Tu equipo no lo necesita";
                case "sin-xbox": return UsaXbox ? "No lo recomiendo: tienes la app Xbox" : null;
                case "sin-insider": return Insider ? "No lo recomiendo: usas Windows Insider" : null;
                default: return null;
            }
        }
    }

    /// <summary>Un programa que se abre con Windows.</summary>
    public class Inicio
    {
        public string Nombre { get; set; }
        public string Orden { get; set; }
        public string Origen { get; set; }
        public string Ruta { get { return Tienda || string.IsNullOrWhiteSpace(Orden) ? null : Instalado.Separar(Orden)[0]; } }
        public bool Activo { get; set; }
        public string Clave;       // clave StartupApproved, la misma que usa el Administrador de tareas
        public string Valor;
        public bool Tienda;
        public bool PideAdmin { get { return Clave != null && Clave.StartsWith("HKLM"); } }
    }

    public class Arranque
    {
        const string Correr = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Aprobado = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
        readonly SistemaWindows sistema;
        readonly string sid;

        public Arranque(SistemaWindows sistema, string sid) { this.sistema = sistema; this.sid = sid; }

        public List<Inicio> Leer()
        {
            var l = new List<Inicio>();
            DeRegistro(l, RegistryHive.Users, sid + "\\" + Correr, "HKCU\\" + Aprobado + "Run", "Tu usuario");
            DeRegistro(l, RegistryHive.LocalMachine, Correr, "HKLM\\" + Aprobado + "Run", "Todos los usuarios");
            DeRegistro(l, RegistryHive.LocalMachine, @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "HKLM\\" + Aprobado + "Run32", "Todos los usuarios");
            if (sid == SistemaWindows.SidActual()) DeCarpeta(l, Environment.SpecialFolder.Startup, "HKCU\\" + Aprobado + "StartupFolder", "Tu carpeta de inicio");
            DeCarpeta(l, Environment.SpecialFolder.CommonStartup, "HKLM\\" + Aprobado + "StartupFolder", "Carpeta de inicio común");
            DeTienda(l);
            return l.OrderByDescending(x => x.Activo).ThenBy(x => x.Nombre).ToList();
        }

        void DeRegistro(List<Inicio> l, RegistryHive raiz, string ruta, string clave, string origen)
        {
            using (var b = RegistryKey.OpenBaseKey(raiz, RegistryView.Registry64))
            using (var k = b.OpenSubKey(ruta))
            {
                if (k == null) return;
                foreach (var n in k.GetValueNames().Where(n => n != ""))
                    l.Add(new Inicio { Nombre = n, Valor = n, Orden = Convert.ToString(k.GetValue(n)), Origen = origen, Clave = clave, Activo = Activo(clave, n) });
            }
        }

        void DeCarpeta(List<Inicio> l, Environment.SpecialFolder carpeta, string clave, string origen)
        {
            var d = new DirectoryInfo(Environment.GetFolderPath(carpeta));
            if (!d.Exists) return;
            foreach (var f in d.GetFiles().Where(f => !f.Name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)))
                l.Add(new Inicio { Nombre = Path.GetFileNameWithoutExtension(f.Name), Valor = f.Name, Orden = f.FullName, Origen = origen, Clave = clave, Activo = Activo(clave, f.Name) });
        }

        /// <summary>Las apps de la Tienda guardan su arranque aparte, con un estado: 2 encendida, 1 apagada por ti, 0 nunca encendida.</summary>
        void DeTienda(List<Inicio> l)
        {
            const string datos = @"Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData";
            using (var b = RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Registry64))
            using (var k = b.OpenSubKey(sid + @"_Classes\" + datos))
            {
                if (k == null) return;
                foreach (var paquete in k.GetSubKeyNames())
                    using (var p = k.OpenSubKey(paquete))
                        foreach (var tarea in p == null ? new string[0] : p.GetSubKeyNames())
                            using (var t = p.OpenSubKey(tarea))
                            {
                                object e = t == null ? null : t.GetValue("State");
                                if (e is int) l.Add(new Inicio { Nombre = NombreDe(paquete), Orden = paquete, Origen = "App de la Tienda", Clave = @"HKCU\Software\Classes\" + datos + "\\" + paquete + "\\" + tarea, Valor = "State", Tienda = true, Activo = (int)e == 2 || (int)e == 4 });
                            }
            }
        }

        /// <summary>«SpotifyAB.SpotifyMusic_zpdnekdrzrea0» pasa a «Spotify Music».</summary>
        public static string NombreDe(string paquete)
        {
            string n = paquete.Split('_')[0];
            n = n.Substring(n.LastIndexOf('.') + 1);
            return System.Text.RegularExpressions.Regex.Replace(n, "(?<=[a-z])(?=[A-Z])", " ");
        }

        bool Activo(string clave, string valor)
        {
            var v = sistema.LeerRegistro(clave, valor);
            if (v == null || v.Clase != "Binary") return true;
            var b = Convert.FromBase64String((string)v.Dato);
            return b.Length == 0 || b[0] % 2 == 0;
        }

        public void Cambiar(Inicio i, bool activo)
        {
            if (i.Tienda)
            {
                sistema.EscribirRegistro(i.Clave, i.Valor, new ValorRegistro { Clase = "DWord", Dato = activo ? 2 : 1 });
                i.Activo = activo;
                return;
            }
            var b = new byte[12];
            b[0] = (byte)(activo ? 2 : 3);
            if (!activo) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(b, 4);
            sistema.EscribirRegistro(i.Clave, i.Valor, new ValorRegistro { Clase = "Binary", Dato = Convert.ToBase64String(b) });
            i.Activo = activo;
        }
    }

    /// <summary>Herramienta de Windows que se abre en su propia ventana para que se vea el resultado.</summary>
    public class Reparacion
    {
        public string Nombre { get; set; }
        public string Nota { get; set; }
        public string Orden { get; set; }
        public string Icono { get; set; }
        public string Tarda { get; set; }

        public static List<Reparacion> Lista()
        {
            return new List<Reparacion>
            {
                new Reparacion { Nombre = "Reparar la imagen de Windows", Icono = "\uE896", Tarda = "Hasta 20 min", Nota = "Descarga de Microsoft las piezas dañadas. Haz esto primero.", Orden = "DISM /Online /Cleanup-Image /RestoreHealth" },
                new Reparacion { Nombre = "Reparar archivos del sistema", Icono = "\uE90F", Tarda = "Unos 10 min", Nota = "Busca archivos de Windows dañados y los sustituye.", Orden = "sfc /scannow" },
                new Reparacion { Nombre = "Buscar errores en el disco", Icono = "\uEDA2", Tarda = "Unos 2 min", Nota = "Revisa el disco de Windows sin tener que reiniciar. «NoErrorsFound» significa que está bien.", Orden = "%SystemRoot%\\System32\\WindowsPowerShell\\v1.0\\powershell -NoProfile -Command \"Repair-Volume -DriveLetter ($env:SystemDrive.Substring(0,1)) -Scan\"" },
                new Reparacion { Nombre = "Quitar piezas antiguas de Windows Update", Icono = "\uE895", Tarda = "Hasta 20 min", Nota = "Suele liberar varios GB. No podrás desinstalar las actualizaciones que ya fueron sustituidas.", Orden = "DISM /Online /Cleanup-Image /StartComponentCleanup" },
                new Reparacion { Nombre = "Quitar la instalación anterior de Windows", Icono = "\uEA99", Tarda = "Unos 5 min", Nota = "Abre el Liberador de espacio de Microsoft. Marca «Instalaciones anteriores de Windows» y acepta. Ya no podrás volver a esa versión.", Orden = "cleanmgr /d %SystemDrive%" },
                new Reparacion { Nombre = "Vaciar la caché de DNS", Icono = "\uE774", Tarda = "Al momento", Nota = "Útil si una web no abre en este equipo y sí en otro.", Orden = "ipconfig /flushdns" },
                new Reparacion { Nombre = "Restablecer la conexión de red", Icono = "\uE701", Tarda = "Al momento, y reiniciar", Nota = "Reinicia los ajustes de red. Tendrás que reiniciar y quizá configurar otra vez tu VPN.", Orden = "netsh winsock reset" }
            };
        }

        public void Abrir()
        {
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/k title SinixZero & " + Orden)
            { UseShellExecute = false, WorkingDirectory = Environment.SystemDirectory });
        }
    }

    /// <summary>Algo que conviene hacer ahora, con su botón.</summary>
    public class Paso
    {
        public string Icono { get; set; }
        public string Titulo { get; set; }
        public string Nota { get; set; }
        public string Boton { get; set; }
        public Action Hacer;

        /// <summary>Lo que conviene hacer, por orden de importancia. Solo entra lo que de verdad lo pide.</summary>
        public static List<Paso> Lista(int deshechos, long sobra, double discoLibre, double ramLibre, int arranque, int requisitos)
        {
            var l = new List<Paso>();
            if (deshechos > 0) l.Add(new Paso { Icono = "\uE7BA", Titulo = deshechos == 1 ? "Windows deshizo 1 ajuste" : "Windows deshizo " + deshechos + " ajustes", Nota = "Los tenías aplicados y han vuelto a cambiar.", Boton = "Revisar" });
            if (discoLibre < 0.10) l.Add(new Paso { Icono = "\uEDA2", Titulo = "Queda poco sitio en el disco", Nota = "Windows va peor con menos del 10 % libre." + (sobra > 0 ? " Puedes recuperar " + Residuo.Texto(sobra) + "." : ""), Boton = "Limpiar" });
            else if (sobra >= 1L << 30) l.Add(new Paso { Icono = "\uEA99", Titulo = Residuo.Texto(sobra) + " de archivos sobrantes", Nota = "Temporales y cachés que Windows y tus programas vuelven a crear si los necesitan.", Boton = "Limpiar" });
            if (ramLibre < 0.15) l.Add(new Paso { Icono = "\uE964", Titulo = "Queda poca memoria", Nota = "Suelta los programas en reposo o cierra alguno.", Boton = "Ver memoria" });
            if (requisitos > 0) l.Add(new Paso { Icono = "\uEA18", Titulo = requisitos == 1 ? "Falta 1 requisito de Vanguard" : "Faltan " + requisitos + " requisitos de Vanguard", Nota = "Riot puede no dejarte jugar.", Boton = "Ver cuáles" });
            if (arranque >= 6) l.Add(new Paso { Icono = "\uE7B5", Titulo = arranque + " programas se abren con Windows", Nota = "Apaga los que no uses a diario para encender antes.", Boton = "Elegir" });
            return l;
        }
    }
}
