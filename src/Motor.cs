using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Web.Script.Serialization;

namespace SinixZero
{
    public enum Riesgo { Seguro, Moderado, Inseguro }
    public enum Estado { Pendiente, Parcial, Aplicado, NoDisponible }
    public enum TipoCambio { Registro, Servicio, Tarea, App }

    /// <summary>Un único cambio: un valor del Registro, un servicio, una tarea o una app.</summary>
    public class Cambio
    {
        public TipoCambio Tipo;
        public string Objetivo;          // clave del Registro, servicio, tarea o paquete
        public string Valor;             // nombre del valor (solo Registro)
        public object Dato;              // int o string (Registro), modo de inicio (Servicio)
        public List<object> Acepta = new List<object>();

        public string Describir()
        {
            switch (Tipo)
            {
                case TipoCambio.Registro: return Idioma.De("Registro: ") + Objetivo + "\\" + (Valor == "" ? Idioma.De("(Predeterminado)") : Valor) + " = " + ("".Equals(Dato) ? Idioma.De("(vacío)") : Dato);
                case TipoCambio.Servicio: return Idioma.De("Servicio: ") + Objetivo + " → " + Dato;
                case TipoCambio.Tarea: return Idioma.De("Tarea programada: ") + Objetivo + Idioma.De(" → deshabilitada");
                default: return Idioma.De("App: desinstalar ") + Objetivo + Idioma.De(" para tu usuario");
            }
        }
    }

    public class Ajuste
    {
        public string Id, Categoria, Titulo, Descripcion, Efecto, Reinicio, Fuente, Si;
        public Riesgo Riesgo;
        public bool Recomendado;
        /// <summary>Cambia algo que Vanguard necesita. El modo Juego lo bloquea.</summary>
        public bool Vanguard;
        /// <summary>Solo se recomienda en modo Juego.</summary>
        public bool Juego;
        public List<Cambio> Cambios = new List<Cambio>();
        public bool QuitaApps { get { return Cambios.Any(c => c.Tipo == TipoCambio.App); } }
    }

    public static class Catalogo
    {
        public static List<Ajuste> Cargar()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("catalogo.json"))
            using (var r = new StreamReader(s, Encoding.UTF8))
                return Leer(r.ReadToEnd());
        }

        public static List<Ajuste> Leer(string json)
        {
            var lista = new List<Ajuste>();
            foreach (Dictionary<string, object> d in new JavaScriptSerializer().Deserialize<ArrayList>(json))
            {
                var a = new Ajuste
                {
                    Id = (string)d["id"],
                    Categoria = (string)d["categoria"],
                    Titulo = Idioma.De((string)d["titulo"]),
                    Descripcion = Idioma.De((string)d["descripcion"]),
                    Efecto = Idioma.De((string)d["efecto"]),
                    Reinicio = (string)d["reinicio"],
                    Fuente = d.ContainsKey("fuente") ? (string)d["fuente"] : null,
                    Si = d.ContainsKey("si") ? (string)d["si"] : null,
                    Vanguard = d.ContainsKey("vanguard") && (bool)d["vanguard"],
                    Juego = d.ContainsKey("juego") && (bool)d["juego"],
                    Riesgo = (Riesgo)Enum.Parse(typeof(Riesgo), (string)d["riesgo"], true),
                    Recomendado = (bool)d["recomendado"]
                };
                foreach (Dictionary<string, object> c in (ArrayList)d["cambios"])
                {
                    if (c.ContainsKey("reg"))
                    {
                        var acepta = c.ContainsKey("acepta") ? (Dictionary<string, object>)c["acepta"] : null;
                        foreach (var v in (Dictionary<string, object>)c["valores"])
                        {
                            var n = new Cambio { Tipo = TipoCambio.Registro, Objetivo = (string)c["reg"], Valor = v.Key, Dato = v.Value };
                            if (acepta != null && acepta.ContainsKey(v.Key)) n.Acepta.AddRange(((ArrayList)acepta[v.Key]).Cast<object>());
                            a.Cambios.Add(n);
                        }
                    }
                    else if (c.ContainsKey("servicio"))
                        a.Cambios.Add(new Cambio { Tipo = TipoCambio.Servicio, Objetivo = (string)c["servicio"], Dato = (string)c["inicio"] });
                    else if (c.ContainsKey("tarea"))
                        a.Cambios.Add(new Cambio { Tipo = TipoCambio.Tarea, Objetivo = (string)c["tarea"] });
                    else if (c.ContainsKey("app"))
                        a.Cambios.Add(new Cambio { Tipo = TipoCambio.App, Objetivo = (string)c["app"] });
                    else
                        throw new InvalidDataException(Idioma.De("Cambio desconocido en ") + a.Id);
                }
                lista.Add(a);
            }
            return lista;
        }
    }

    /// <summary>Valor del Registro tal como estaba, incluido su tipo.</summary>
    public class ValorRegistro
    {
        public string Clase;
        public object Dato;
    }

    /// <summary>Acceso al equipo. Hay una versión real y otra simulada para la demo y las pruebas.</summary>
    public interface ISistema
    {
        ValorRegistro LeerRegistro(string clave, string valor);
        void EscribirRegistro(string clave, string valor, ValorRegistro dato);
        void BorrarRegistro(string clave, string valor);
        bool ExisteClave(string clave);
        /// <summary>Quita la clave solo si no contiene nada.</summary>
        void BorrarClaveVacia(string clave);
        string LeerServicio(string nombre);               // null si no existe
        void CambiarServicio(string nombre, string modo);
        bool EnMarcha(string servicio);
        void Arrancar(string servicio);
        bool? LeerTarea(string ruta);                     // null si no existe
        void CambiarTarea(string ruta, bool activa);
        bool AppInstalada(string paquete);
        void QuitarApp(string paquete);
        /// <summary>Identifica el objetivo sin ambigüedad: HKCU depende del usuario.</summary>
        string Resolver(string clave);
    }

    /// <summary>Estado original de un cambio, guardado antes de tocar nada.</summary>
    public class Original
    {
        public string Clave { get; set; }
        public bool Existia { get; set; }
        /// <summary>La clave no existía: al deshacer hay que quitarla, porque a veces basta con que exista.</summary>
        public bool ClaveNueva { get; set; }
        /// <summary>Cuántas claves superiores tampoco existían.</summary>
        public int Superiores { get; set; }
        /// <summary>El servicio estaba en marcha.</summary>
        public bool EnMarcha { get; set; }
        public string Clase { get; set; }
        public object Dato { get; set; }
    }

    public class Copia
    {
        readonly string archivo;
        readonly bool proteger;
        Dictionary<string, List<Original>> datos = new Dictionary<string, List<Original>>();

        public Copia(string archivo, bool proteger)
        {
            this.archivo = archivo;
            this.proteger = proteger;
            if (archivo != null && File.Exists(archivo)) datos = Leer();
        }

        Dictionary<string, List<Original>> Leer()
        {
            Dictionary<string, List<Original>> d;
            try { d = new JavaScriptSerializer().Deserialize<Dictionary<string, List<Original>>>(File.ReadAllText(archivo, Encoding.UTF8)); }
            catch (Exception e) { throw new InvalidDataException(Idioma.De("La copia de tus valores originales está dañada: ") + archivo, e); }
            if (d == null) throw new InvalidDataException(Idioma.De("La copia de tus valores originales está vacía: ") + archivo);
            return d;
        }

        /// <summary>
        /// Cambia la copia partiendo de lo que hay en el disco, porque otra cuenta puede tener SinixZero abierto.
        /// Solo se da por guardado lo que de verdad llegó al archivo: si falla, todo queda como estaba.
        /// </summary>
        void Cambiar(Action<Dictionary<string, List<Original>>> hacer)
        {
            if (archivo == null) { hacer(datos); return; }
            string carpeta = Path.GetDirectoryName(archivo);
            Directory.CreateDirectory(carpeta);
            if (proteger) Proteger(carpeta);
            using (Cerrojo())
            {
                var d = File.Exists(archivo) ? Leer() : datos.ToDictionary(x => x.Key, x => x.Value.ToList());
                hacer(d);
                Guardar(d);
                datos = d;
            }
        }

        FileStream Cerrojo()
        {
            for (int i = 0; ; i++)
            {
                try { return new FileStream(archivo + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); }
                catch (Exception e)
                {
                    // El archivo del otro se está borrando o sigue en uso: se espera hasta diez segundos.
                    if (i >= 200 || !(e is IOException) && !(e is UnauthorizedAccessException)) throw;
                    System.Threading.Thread.Sleep(50);
                }
            }
        }

        public List<Original> De(string id)
        {
            List<Original> l;
            return datos.TryGetValue(id, out l) ? l : new List<Original>();
        }

        public void Agregar(string id, Original o)
        {
            Cambiar(d =>
            {
                if (!d.ContainsKey(id)) d[id] = new List<Original>();
                // Si otra ventana ya guardó el original, el bueno es aquel: lo de ahora ya está cambiado.
                if (!d[id].Any(x => x.Clave == o.Clave)) d[id].Add(o);
            });
        }

        public void Quitar(string id, Original o)
        {
            Cambiar(d =>
            {
                if (!d.ContainsKey(id)) return;
                d[id].RemoveAll(x => x.Clave == o.Clave);
                if (d[id].Count == 0) d.Remove(id);
            });
        }

        /// <summary>«claves» existen gracias a «o», de la más profunda a la más alta. El encargo de quitarlas pasa a otro cambio que siga dentro.</summary>
        public void Heredar(List<string> claves, Original o)
        {
            Cambiar(d => Heredar(d, claves, o));
        }

        static void Heredar(Dictionary<string, List<Original>> d, List<string> claves, Original o)
        {
            const string tipo = "registro|";
            foreach (var k in claves)
            {
                string dentro = tipo + k.ToLowerInvariant();
                foreach (var x in d.Values.SelectMany(l => l))
                {
                    if (x.Clave == o.Clave || !(x.Clave.StartsWith(dentro + "\\", StringComparison.Ordinal) || x.Clave.StartsWith(dentro + "|", StringComparison.Ordinal))) continue;
                    string suya = x.Clave.Substring(tipo.Length, x.Clave.LastIndexOf('|') - tipo.Length);
                    x.ClaveNueva = true;
                    x.Superiores = Math.Max(x.Superiores, suya.Count(q => q == '\\') - claves[claves.Count - 1].Count(q => q == '\\'));
                    return;
                }
            }
        }

        void Guardar(Dictionary<string, List<Original>> d)
        {
            string temporal = archivo + ".tmp";
            File.WriteAllText(temporal, new JavaScriptSerializer().Serialize(d), new UTF8Encoding(false));
            if (File.Exists(archivo)) File.Replace(temporal, archivo, null);
            else File.Move(temporal, archivo);
        }

        // Solo administradores pueden escribir: la app elevada confía en este archivo al revertir.
        static void Proteger(string carpeta)
        {
            var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            var hereda = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
            var s = new DirectorySecurity();
            s.SetAccessRuleProtection(true, false);
            s.SetOwner(admins);
            s.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, hereda, PropagationFlags.None, AccessControlType.Allow));
            s.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl, hereda, PropagationFlags.None, AccessControlType.Allow));
            s.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), FileSystemRights.ReadAndExecute, hereda, PropagationFlags.None, AccessControlType.Allow));
            Directory.SetAccessControl(carpeta, s);
        }
    }

    public class Motor
    {
        readonly ISistema sistema;
        readonly Copia copia;

        public Motor(ISistema sistema, Copia copia)
        {
            this.sistema = sistema;
            this.copia = copia;
        }

        string Clave(Cambio c)
        {
            string objetivo = c.Tipo == TipoCambio.Registro ? sistema.Resolver(c.Objetivo) + "|" + c.Valor : c.Objetivo;
            return (c.Tipo + "|" + objetivo).ToLowerInvariant();
        }

        /// <summary>true: ya está como pide el ajuste. false: falta. null: no existe en este equipo.</summary>
        public bool? Cumple(Cambio c)
        {
            switch (c.Tipo)
            {
                case TipoCambio.Registro:
                    var v = sistema.LeerRegistro(c.Objetivo, c.Valor);
                    return v != null && (Vale(v, c.Dato) || c.Acepta.Any(x => Vale(v, x)));
                case TipoCambio.Servicio:
                    string m = sistema.LeerServicio(c.Objetivo);
                    if (m == null) return null;
                    return m == (string)c.Dato || ((string)c.Dato == "manual" && m == "deshabilitado");
                case TipoCambio.Tarea:
                    bool? t = sistema.LeerTarea(c.Objetivo);
                    return t == null ? (bool?)null : !t.Value;
                default:
                    return sistema.AppInstalada(c.Objetivo) ? false : (bool?)null;
            }
        }

        /// <summary>Un «1» guardado como texto no le sirve a Windows donde espera un número.</summary>
        static bool Vale(ValorRegistro v, object pedido) { return Igual(v.Dato, pedido) && (!(pedido is int) || v.Clase == "DWord"); }

        static bool Igual(object a, object b)
        {
            return Convert.ToString(a) == Convert.ToString(b);
        }

        /// <summary>Qué pide el ajuste y qué hay ahora, solo donde no coinciden.</summary>
        public List<string> Diferencias(Ajuste a)
        {
            var l = new List<string>();
            foreach (var c in a.Cambios.Where(c => Cumple(c) == false))
            {
                if (c.Tipo == TipoCambio.App) { l.Add(Idioma.De("La app volvió a instalarse: ") + c.Objetivo); continue; }
                l.Add(c.Describir() + Idioma.De("\n   Ahora: ") + Decir(c, LeerOriginal(c), "borrado"));
            }
            return l;
        }

        static string Decir(Cambio c, Original o, string nada)
        {
            if (!o.Existia || o.Dato == null) return nada;
            if (c.Tipo == TipoCambio.Tarea) return Convert.ToBoolean(o.Dato) ? "activada" : "deshabilitada";
            string t = Convert.ToString(o.Dato).Replace("\0", ", ");
            return t == "" ? Idioma.De("(vacío)") : t + (c.Dato is int && o.Clase != null && o.Clase != "DWord" ? Idioma.De(" (guardado como ") + o.Clase + ")" : "");
        }

        /// <summary>Cada valor que cambió SinixZero, como estaba y como está. Solo los que se pueden deshacer.</summary>
        public List<Huella> Historia(Ajuste a)
        {
            return Guardados(a).Select(p => new Huella
            {
                Que = p.Key.Tipo == TipoCambio.Registro ? p.Key.Objetivo + "\\" + (p.Key.Valor == "" ? Idioma.De("(Predeterminado)") : p.Key.Valor) : (p.Key.Tipo == TipoCambio.Servicio ? Idioma.De("Servicio ") : Idioma.De("Tarea ")) + p.Key.Objetivo,
                Antes = Decir(p.Key, p.Value, Idioma.De("no existía")),
                Ahora = Decir(p.Key, LeerOriginal(p.Key), Idioma.De("no existe"))
            }).ToList();
        }

        public Estado EstadoDe(Ajuste a)
        {
            var r = a.Cambios.Select(Cumple).Where(x => x != null).ToList();
            if (r.Count == 0) return Estado.NoDisponible;
            if (r.All(x => x.Value)) return Estado.Aplicado;
            return r.Any(x => x.Value) ? Estado.Parcial : Estado.Pendiente;
        }

        public bool PuedeRevertir(Ajuste a)
        {
            return Guardados(a).Any();
        }

        List<KeyValuePair<Cambio, Original>> Guardados(Ajuste a)
        {
            // Solo se aceptan claves que el catálogo declara para este ajuste y este usuario.
            var guardados = copia.De(a.Id);
            return (from c in a.Cambios
                    let o = guardados.FirstOrDefault(x => x.Clave == Clave(c))
                    where o != null
                    select new KeyValuePair<Cambio, Original>(c, o)).ToList();
        }

        /// <summary>Aplica un ajuste y devuelve los errores. Guarda cada valor original antes de cambiarlo.</summary>
        public List<string> Aplicar(Ajuste a)
        {
            var errores = new List<string>();
            foreach (var c in a.Cambios)
            {
                Original nuevo = null;
                try
                {
                    if (Cumple(c) != false) continue;
                    if (c.Tipo != TipoCambio.App && !copia.De(a.Id).Any(x => x.Clave == Clave(c)))
                    {
                        var o = LeerOriginal(c);
                        copia.Agregar(a.Id, o);
                        nuevo = o;
                    }
                    switch (c.Tipo)
                    {
                        case TipoCambio.Registro:
                            sistema.EscribirRegistro(c.Objetivo, c.Valor, new ValorRegistro { Clase = c.Dato is int ? "DWord" : "String", Dato = c.Dato });
                            break;
                        case TipoCambio.Servicio: sistema.CambiarServicio(c.Objetivo, (string)c.Dato); break;
                        case TipoCambio.Tarea: sistema.CambiarTarea(c.Objetivo, false); break;
                        case TipoCambio.App: sistema.QuitarApp(c.Objetivo); break;
                    }
                    if (Cumple(c) == false) throw new InvalidOperationException(Idioma.De("Windows no aceptó el cambio."));
                }
                catch (Exception e)
                {
                    errores.Add(c.Describir() + "\n" + (e is UnauthorizedAccessException ? Idioma.De("Windows protege este valor y no deja que otros programas lo cambien. No se ha cambiado nada en él.") : e.Message));
                    try
                    {
                        if (nuevo != null && Cumple(c) == false)
                        {
                            // Windows puede dejar crear la clave y rechazar el valor.
                            if (!nuevo.Existia && sistema.LeerRegistro(c.Objetivo, c.Valor) == null) QuitarClaves(c, nuevo);
                            copia.Quitar(a.Id, nuevo);
                        }
                    }
                    catch (Exception e2) { errores.Add(e2.Message); }
                }
            }
            return errores;
        }

        /// <summary>Devuelve cada valor guardado a como estaba.</summary>
        public List<string> Revertir(Ajuste a)
        {
            var errores = new List<string>();
            var lista = Guardados(a);
            lista.Reverse();
            foreach (var par in lista)
            {
                var c = par.Key;
                try
                {
                    // Deshacer un cambio puede pasarle un encargo al siguiente: se lee en su momento.
                    var o = copia.De(a.Id).FirstOrDefault(x => x.Clave == par.Value.Clave);
                    if (o == null) continue;
                    switch (c.Tipo)
                    {
                        case TipoCambio.Registro:
                            if (o.Existia) sistema.EscribirRegistro(c.Objetivo, c.Valor, new ValorRegistro { Clase = o.Clase, Dato = o.Dato });
                            else sistema.BorrarRegistro(c.Objetivo, c.Valor);
                            QuitarClaves(c, o);
                            break;
                        case TipoCambio.Servicio:
                            if (sistema.LeerServicio(c.Objetivo) == null) break;
                            sistema.CambiarServicio(c.Objetivo, (string)o.Dato);
                            if (o.EnMarcha) sistema.Arrancar(c.Objetivo);
                            break;
                        case TipoCambio.Tarea:
                            if (sistema.LeerTarea(c.Objetivo) != null) sistema.CambiarTarea(c.Objetivo, Convert.ToBoolean(o.Dato));
                            break;
                    }
                    copia.Quitar(a.Id, o);
                }
                catch (Exception e) { errores.Add(c.Describir() + "\n" + e.Message); }
            }
            return errores;
        }

        /// <summary>
        /// Quita las claves que creó este cambio si han quedado vacías. Si otro ajuste aún las usa, le pasa
        /// el encargo: así no importa el orden en que se deshagan.
        /// </summary>
        void QuitarClaves(Cambio c, Original o)
        {
            if (!o.ClaveNueva) return;
            string clave = c.Objetivo;
            var quedan = new List<string>();
            for (int i = 0; i <= o.Superiores; i++)
            {
                if (i > 0) clave = Superior(clave);
                // Alguna clave protegida se deja crear pero no borrar. Vacía no hace nada: no es motivo para decir que falló.
                try { sistema.BorrarClaveVacia(clave); }
                catch (UnauthorizedAccessException) { }
                if (sistema.ExisteClave(clave)) quedan.Add(sistema.Resolver(clave));
            }
            if (quedan.Count > 0) copia.Heredar(quedan, o);
        }

        static string Superior(string clave) { return clave.Substring(0, clave.LastIndexOf('\\')); }

        Original LeerOriginal(Cambio c)
        {
            var o = new Original { Clave = Clave(c), Existia = true };
            if (c.Tipo == TipoCambio.Registro)
            {
                var v = sistema.LeerRegistro(c.Objetivo, c.Valor);
                o.Existia = v != null;
                o.ClaveNueva = v == null && !sistema.ExisteClave(c.Objetivo);
                if (o.ClaveNueva)
                    for (string k = Superior(c.Objetivo); k.Contains("\\") && !sistema.ExisteClave(k); k = Superior(k)) o.Superiores++;
                if (v != null) { o.Clase = v.Clase; o.Dato = v.Dato; }
            }
            else if (c.Tipo == TipoCambio.Servicio) { o.Dato = sistema.LeerServicio(c.Objetivo); o.EnMarcha = sistema.EnMarcha(c.Objetivo); }
            else if (c.Tipo == TipoCambio.Tarea) o.Dato = sistema.LeerTarea(c.Objetivo);
            return o;
        }
    }

    /// <summary>Equipo de mentira, en memoria. No toca Windows.</summary>
    public class SistemaSimulado : ISistema
    {
        public readonly Dictionary<string, ValorRegistro> Registro = new Dictionary<string, ValorRegistro>();
        public readonly Dictionary<string, string> Servicios = new Dictionary<string, string>();
        public readonly Dictionary<string, bool> Tareas = new Dictionary<string, bool>();
        public readonly HashSet<string> Apps = new HashSet<string>();
        public readonly HashSet<string> Bloqueados = new HashSet<string>();

        public SistemaSimulado() { }

        public SistemaSimulado(IEnumerable<Ajuste> catalogo)
        {
            foreach (var c in catalogo.SelectMany(a => a.Cambios))
            {
                if (c.Tipo == TipoCambio.Servicio) Servicios[c.Objetivo] = "automatico";
                if (c.Tipo == TipoCambio.Tarea) Tareas[c.Objetivo] = true;
                if (c.Tipo == TipoCambio.App) Apps.Add(c.Objetivo);
            }
        }

        void Permiso(string x) { if (Bloqueados.Contains(x)) throw new UnauthorizedAccessException(Idioma.De("Acceso denegado.")); }
        public string Resolver(string clave) { return clave; }
        public ValorRegistro LeerRegistro(string k, string v) { ValorRegistro r; return Registro.TryGetValue(k + "|" + v, out r) ? r : null; }
        public void EscribirRegistro(string k, string v, ValorRegistro d) { Permiso(v); Registro[k + "|" + v] = d; }
        public void BorrarRegistro(string k, string v) { Permiso(v); Registro.Remove(k + "|" + v); }
        public bool ExisteClave(string k) { return Registro.Keys.Any(x => x.StartsWith(k + "|")); }
        public void BorrarClaveVacia(string k) { }
        public string LeerServicio(string n) { string r; return Servicios.TryGetValue(n, out r) ? r : null; }
        public void CambiarServicio(string n, string m) { Permiso(n); Servicios[n] = m; }
        public bool EnMarcha(string n) { return false; }
        public void Arrancar(string n) { }
        public bool? LeerTarea(string t) { bool r; return Tareas.TryGetValue(t, out r) ? r : (bool?)null; }
        public void CambiarTarea(string t, bool a) { Permiso(t); Tareas[t] = a; }
        public bool AppInstalada(string p) { return Apps.Contains(p); }
        public void QuitarApp(string p) { Permiso(p); Apps.Remove(p); }
    }
}
