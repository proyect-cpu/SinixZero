using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SinixZero
{
    /// <summary>Lee y cambia el Windows real.</summary>
    /// <summary>Objetos de Windows sin tipo. Con «dynamic» .NET cargaba un compilador entero: un segundo de procesador al abrir.</summary>
    public static class Com
    {
        public static object Lee(object o, string que, params object[] con) { return Hacer(o, que, System.Reflection.BindingFlags.GetProperty, con); }
        public static object Llama(object o, string que, params object[] con) { return Hacer(o, que, System.Reflection.BindingFlags.InvokeMethod, con); }
        public static void Pon(object o, string que, object valor) { Hacer(o, que, System.Reflection.BindingFlags.SetProperty, valor); }

        static object Hacer(object o, string que, System.Reflection.BindingFlags como, params object[] con)
        {
            try { return o.GetType().InvokeMember(que, como, null, o, con, System.Globalization.CultureInfo.InvariantCulture); }
            catch (System.Reflection.TargetInvocationException e)
            {
                // Quien llama espera el error de Windows, no su envoltorio.
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }
    }

    public class SistemaWindows : ISistema
    {
        readonly string sid;
        readonly string raizPruebas;

        /// <param name="sid">Usuario al que pertenecen los cambios de HKCU, aunque otra cuenta dé el permiso de administrador.</param>
        /// <param name="raizPruebas">Si se indica, todo el Registro se redirige a esa clave de HKCU.</param>
        public SistemaWindows(string sid, string raizPruebas = null)
        {
            if (!Regex.IsMatch(sid, @"^S-1-[0-9-]+$")) throw new ArgumentException(Idioma.De("Usuario no válido."));
            this.sid = sid;
            this.raizPruebas = raizPruebas;
        }

        public static bool EsAdministrador()
        {
            using (var id = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }

        public static string SidActual()
        {
            using (var id = WindowsIdentity.GetCurrent()) return id.User.Value;
        }

        /// <summary>Usuario que tiene abierto el escritorio de esta sesión.</summary>
        public static string SidDelEscritorio()
        {
            // Camino rápido: el dueño del escritorio. Si es otro usuario y no se puede leer, se pregunta a WMI.
            IntPtr proceso = IntPtr.Zero, permiso = IntPtr.Zero;
            try
            {
                uint pid;
                GetWindowThreadProcessId(GetShellWindow(), out pid);
                proceso = pid == 0 ? IntPtr.Zero : OpenProcess(0x1000, false, pid);
                if (proceso != IntPtr.Zero && OpenProcessToken(proceso, 8, out permiso))
                    using (var id = new WindowsIdentity(permiso)) return id.User.Value;
            }
            finally
            {
                if (permiso != IntPtr.Zero) CloseHandle(permiso);
                if (proceso != IntPtr.Zero) CloseHandle(proceso);
            }
            try
            {
                int sesion = Process.GetCurrentProcess().SessionId;
                using (var b = new ManagementObjectSearcher("SELECT Handle FROM Win32_Process WHERE Name='explorer.exe' AND SessionId=" + sesion))
                    foreach (ManagementObject p in b.Get())
                    {
                        var r = p.InvokeMethod("GetOwnerSid", null, null);
                        var s = r == null ? null : r["Sid"] as string;
                        if (!string.IsNullOrEmpty(s)) return s;
                    }
            }
            catch (ManagementException) { }
            catch (COMException) { }
            return SidActual();
        }

        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr ventana, out uint pid);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint acceso, bool hereda, uint pid);
        [DllImport("advapi32.dll")] static extern bool OpenProcessToken(IntPtr proceso, uint acceso, out IntPtr permiso);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

        // ---- Registro ----

        public string Resolver(string clave)
        {
            if (raizPruebas != null) return raizPruebas + "\\" + clave;
            return clave.StartsWith("HKCU\\") ? "HKU\\" + sid + clave.Substring(4) : clave;
        }

        RegistryKey Abrir(string clave, bool escribir)
        {
            string ruta = Resolver(clave);
            int i = ruta.IndexOf('\\');
            string raiz = ruta.Substring(0, i), resto = ruta.Substring(i + 1);
            RegistryHive h = raiz == "HKLM" ? RegistryHive.LocalMachine : raiz == "HKU" ? RegistryHive.Users : RegistryHive.CurrentUser;
            using (var b = RegistryKey.OpenBaseKey(h, RegistryView.Registry64))
                return escribir ? b.CreateSubKey(resto) : b.OpenSubKey(resto);
        }

        public ValorRegistro LeerRegistro(string clave, string valor)
        {
            using (var k = Abrir(clave, false))
            {
                object d = k == null ? null : k.GetValue(valor, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (d == null) return null;
                var clase = k.GetValueKind(valor);
                if (clase == RegistryValueKind.Binary) d = Convert.ToBase64String((byte[])d);
                else if (clase == RegistryValueKind.MultiString) d = string.Join("\0", (string[])d);
                else if (clase == RegistryValueKind.QWord) d = Convert.ToString(d);
                return new ValorRegistro { Clase = clase.ToString(), Dato = d };
            }
        }

        public void EscribirRegistro(string clave, string valor, ValorRegistro v)
        {
            var clase = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), v.Clase);
            object d = v.Dato;
            if (clase == RegistryValueKind.Binary) d = Convert.FromBase64String((string)d);
            else if (clase == RegistryValueKind.MultiString) d = ((string)d).Split('\0');
            else if (clase == RegistryValueKind.QWord) d = Convert.ToInt64(d);
            using (var k = Abrir(clave, true)) k.SetValue(valor, d, clase);
        }

        public void BorrarRegistro(string clave, string valor)
        {
            using (var actual = Abrir(clave, false)) if (actual == null) return;
            using (var k = Abrir(clave, true)) k.DeleteValue(valor, false);
        }

        public bool ExisteClave(string clave)
        {
            using (var k = Abrir(clave, false)) return k != null;
        }

        public void BorrarClaveVacia(string clave)
        {
            using (var k = Abrir(clave, false)) if (k == null || k.ValueCount > 0 || k.SubKeyCount > 0) return;
            int i = clave.LastIndexOf('\\');
            using (var k = Abrir(clave.Substring(0, i), true)) k.DeleteSubKey(clave.Substring(i + 1), false);
        }

        // ---- Servicios ----

        public string LeerServicio(string nombre)
        {
            using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (var k = b.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + nombre))
            {
                // Sin Type no es un servicio instalado: solo queda una clave suelta, como la de Fax en algunos equipos.
                if (k == null || !(k.GetValue("Start") is int) || !(k.GetValue("Type") is int)) return null;
                switch ((int)k.GetValue("Start"))
                {
                    case 2: return Convert.ToInt32(k.GetValue("DelayedAutostart", 0)) == 1 ? "automatico-retrasado" : "automatico";
                    case 3: return "manual";
                    case 4: return "deshabilitado";
                    default: return "sistema";
                }
            }
        }

        public void CambiarServicio(string nombre, string modo)
        {
            string sc = modo == "automatico" ? "auto" : modo == "automatico-retrasado" ? "delayed-auto"
                      : modo == "manual" ? "demand" : modo == "deshabilitado" ? "disabled" : null;
            if (sc == null) throw new InvalidOperationException(Idioma.De("Tipo de inicio no admitido: ") + modo);
            object retraso = modo.StartsWith("automatico") ? null : Retraso(nombre, null);
            int codigo = Ejecutar("sc.exe", "config \"" + nombre + "\" start= " + sc, 30000);
            if (codigo != 0) throw new InvalidOperationException(Idioma.De("Windows rechazó el cambio (código ") + codigo + ").");
            // Windows pone a 0 la marca de inicio retrasado al desactivar. Se conserva para que Deshacer lo deje igual.
            if (retraso != null) Retraso(nombre, retraso);
            // El tipo de inicio ya cambió. Si no se puede parar ahora, surtirá efecto al reiniciar.
            try
            {
                using (var s = new ServiceController(nombre))
                {
                    if (modo == "deshabilitado" && s.Status == ServiceControllerStatus.Running && s.CanStop)
                    {
                        s.Stop();
                        s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
                    }
                }
            }
            catch (InvalidOperationException) { }
            catch (System.ServiceProcess.TimeoutException) { }
        }

        public bool EnMarcha(string servicio)
        {
            try { using (var s = new ServiceController(servicio)) return s.Status == ServiceControllerStatus.Running; }
            catch (InvalidOperationException) { return false; }
        }

        public void Arrancar(string servicio)
        {
            // El tipo de inicio ya está devuelto. Si no arranca ahora, Windows lo hará cuando lo necesite.
            try { using (var s = new ServiceController(servicio)) if (s.Status == ServiceControllerStatus.Stopped) s.Start(); }
            catch (InvalidOperationException) { }
        }

        /// <summary>Lee la marca de inicio retrasado o, si se da un valor, la escribe.</summary>
        static object Retraso(string nombre, object nuevo)
        {
            try
            {
                using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (var k = b.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + nombre, nuevo != null))
                {
                    if (k == null) return null;
                    if (nuevo != null) k.SetValue("DelayedAutostart", nuevo, RegistryValueKind.DWord);
                    return k.GetValue("DelayedAutostart");
                }
            }
            // Fuera del inicio automático la marca no tiene efecto: no poder escribirla no es un fallo.
            catch (UnauthorizedAccessException) { return null; }
            catch (System.Security.SecurityException) { return null; }
        }

        // ---- Tareas programadas ----

        // Conectar con el Programador es lo más lento de leer el catálogo: se reutiliza la conexión de cada hilo.
        [ThreadStatic] static object programador;

        static void ConTarea(string ruta, Action<object> accion)
        {
            int i = ruta.LastIndexOf('\\');
            if (programador == null)
            {
                object s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                Com.Llama(s, "Connect");
                programador = s;
            }
            accion(Com.Llama(Com.Llama(programador, "GetFolder", i == 0 ? "\\" : ruta.Substring(0, i)), "GetTask", ruta.Substring(i + 1)));
        }

        public bool? LeerTarea(string ruta)
        {
            bool? r = null;
            // Una tarea que no existe, o que solo ve un administrador, se trata como no disponible.
            try { ConTarea(ruta, t => r = (bool)Com.Lee(t, "Enabled")); }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            catch (UnauthorizedAccessException) { }
            catch (COMException) { }     // el Programador de tareas está apagado
            return r;
        }

        public void CambiarTarea(string ruta, bool activa)
        {
            ConTarea(ruta, t => Com.Pon(t, "Enabled", activa));
        }

        // ---- Apps ----

        string[] paquetes;
        int leidos;
        readonly object pidiendo = new object();

        public bool AppInstalada(string paquete)
        {
            // La lista vale para una lectura completa del catálogo; después se vuelve a pedir.
            string[] l;
            lock (pidiendo)     // al abrir la piden dos hilos: el segundo espera a la del primero
            {
                l = paquetes;
                if (l == null || unchecked(Environment.TickCount - leidos) > 1500) { paquetes = l = Paquetes(); leidos = Environment.TickCount; }
            }
            return l.Any(n => n.StartsWith(paquete + "_", StringComparison.OrdinalIgnoreCase));
        }

        string[] Paquetes()
        {
            // En una cuenta nueva, el Registro del usuario tarda en tener todas las apps. Windows sí las sabe.
            try
            {
                var gestor = Type.GetType("Windows.Management.Deployment.PackageManager, Windows.Management.Deployment, ContentType=WindowsRuntime", true);
                var lista = (System.Collections.IEnumerable)gestor.GetMethod("FindPackagesForUser", new[] { typeof(string) }).Invoke(Activator.CreateInstance(gestor), new object[] { sid });
                var nombres = new List<string>();
                System.Reflection.PropertyInfo id = null, completo = null;
                foreach (var p in lista)
                {
                    if (id == null) id = p.GetType().GetProperty("Id");
                    object i = id.GetValue(p, null);
                    if (completo == null) completo = i.GetType().GetProperty("FullName");
                    nombres.Add((string)completo.GetValue(i, null));
                }
                if (nombres.Count > 0) return nombres.ToArray();
            }
            catch (Exception) { }
            return PaquetesDelRegistro();
        }

        string[] PaquetesDelRegistro()
        {
            using (var b = RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Registry64))
            using (var k = b.OpenSubKey(sid + @"_Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages"))
                return k == null ? new string[0] : k.GetSubKeyNames();
        }

        public void QuitarApp(string paquete)
        {
            if (sid != SidActual())
                throw new InvalidOperationException(Idioma.De("Tu cuenta no es de administrador, así que desde aquí se quitaría la app de la otra cuenta. Quítala en Configuración > Aplicaciones."));
            int codigo = PowerShell("Get-AppxPackage -Name '" + paquete + "' | Remove-AppxPackage", 180000);
            paquetes = null;
            if (codigo != 0) throw new InvalidOperationException(Idioma.De("Windows no pudo desinstalar la app (código ") + codigo + ").");
        }

        // ---- Otros ----

        /// <summary>El escritorio vuelve a mirar los colores y las transparencias sin tener que reiniciarlo.</summary>
        public static void AvisarAspecto()
        {
            IntPtr r;
            SendMessageTimeout(new IntPtr(0xFFFF), 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 200, out r);
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, string l, int o, int ms, out IntPtr r);

        public static bool CrearPuntoRestauracion()
        {
            return PowerShell("Checkpoint-Computer -Description 'SinixZero' -RestorePointType MODIFY_SETTINGS -WarningAction SilentlyContinue; "
                // Windows crea como mucho uno al día y no da error: vale si ya hay uno de las últimas 24 horas.
                + "$p = Get-ComputerRestorePoint | Select-Object -Last 1; if (-not $p -or $p.ConvertToDateTime($p.CreationTime) -lt (Get-Date).AddHours(-25)) { throw 'sin punto' }", 240000) == 0;
        }

        /// <summary>La orden va a la vista, para que tú, Windows y tu antivirus podáis leerla. Sin comillas dobles: las pone quien la envuelve.</summary>
        public static int PowerShell(string orden, int espera)
        {
            if (orden.Contains("\"")) throw new ArgumentException(orden);
            string completa = "$ErrorActionPreference='Stop'; $ProgressPreference='SilentlyContinue'; try { " + orden + "; exit 0 } catch { exit 1 }";
            return Ejecutar(@"WindowsPowerShell\v1.0\powershell.exe", "-NoProfile -NonInteractive -Command \"" + completa + "\"", espera);
        }

        static int Ejecutar(string programa, string argumentos, int espera)
        {
            // Ruta absoluta: un proceso elevado no debe buscar ejecutables en otras carpetas.
            var i = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, programa), argumentos) { UseShellExecute = false, CreateNoWindow = true };
            using (var p = Process.Start(i))
            {
                if (p.WaitForExit(espera)) return p.ExitCode;
                p.Kill();
                throw new System.TimeoutException(Idioma.De("Windows tardó demasiado en responder."));
            }
        }
    }
}
