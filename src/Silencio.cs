using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace SinixZero
{
    /// <summary>
    /// Aplica ajustes sin abrir la ventana, para preparar varios equipos o repetir una instalación:
    /// SinixZero.exe --aplicar recomendado | mi-sinixzero.json [--riesgo moderado|inseguro] [--sin-punto] [--resultado archivo.txt]
    /// Como no hay nadie a quien preguntar, lo que no es Seguro necesita su permiso por escrito.
    /// </summary>
    public static class Silencio
    {
        public const string Argumento = "--aplicar", EnIngles = "--apply";
        static readonly Dictionary<string, string> Traducidas = new Dictionary<string, string>
        { { EnIngles, Argumento }, { "--risk", "--riesgo" }, { "--no-restore-point", "--sin-punto" }, { "--output", "--resultado" }, { "recommended", "recomendado" }, { "safe", "seguro" }, { "moderate", "moderado" }, { "unsafe", "inseguro" } };

        public const int Bien = 0, ConFallos = 1, MalPedido = 2, SinPermiso = 3, SinPunto = 4;

        public class Plan
        {
            public List<Ajuste> Aplicar = new List<Ajuste>();
            public List<string> Notas = new List<string>();
        }

        /// <param name="ids">null: los recomendados para este equipo.</param>
        public static Plan Elegir(List<Ajuste> catalogo, IList<string> ids, Riesgo tope, Motor motor, Equipo equipo, bool vanguard)
        {
            var p = new Plan();
            if (ids != null) foreach (var x in ids.Where(x => !catalogo.Any(a => a.Id == x))) p.Notas.Add(Idioma.De("Desconocido: ") + x);
            foreach (var a in catalogo)
            {
                if (ids != null ? !ids.Contains(a.Id) : !a.Recomendado || a.QuitaApps || equipo.Motivo(a) != null) continue;
                if (a.Riesgo > tope) { p.Notas.Add(Idioma.De("Saltado, es ") + Idioma.De(a.Riesgo.ToString()).ToLowerInvariant() + ": " + a.Titulo); continue; }
                if (vanguard && a.Vanguard) { p.Notas.Add(Idioma.De("Saltado, Vanguard lo necesita: ") + a.Titulo); continue; }
                var e = motor.EstadoDe(a);
                if (e == Estado.Aplicado) p.Notas.Add(Idioma.De("Ya estaba: ") + a.Titulo);
                else if (e == Estado.NoDisponible) p.Notas.Add(Idioma.De("No existe en este equipo: ") + a.Titulo);
                else p.Aplicar.Add(a);
            }
            return p;
        }

        /// <summary>Los identificadores de una selección exportada desde la app.</summary>
        public static List<string> Leer(string json)
        {
            var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
            object l;
            if (d == null || !d.TryGetValue("ajustes", out l) || !(l is System.Collections.ArrayList)) throw new InvalidDataException(Idioma.De("El archivo no es una selección de SinixZero."));
            return ((System.Collections.ArrayList)l).Cast<object>().Select(Convert.ToString).ToList();
        }

        /// <summary>null si no se entiende lo escrito: mejor no hacer nada que suponer.</summary>
        public static Riesgo? Tope(string escrito)
        {
            foreach (Riesgo r in Enum.GetValues(typeof(Riesgo))) if (r.ToString().Equals(escrito ?? "Seguro", StringComparison.OrdinalIgnoreCase)) return r;
            return null;
        }

        public static int Ejecutar(string[] args)
        {
            string es;
            args = args.Select(x => Traducidas.TryGetValue(x.ToLowerInvariant(), out es) ? es : x).ToArray();
            var t = new StringBuilder();
            string salida = null;
            int codigo;
            try
            {
                string que = null, riesgo = null;
                bool punto = true;
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--sin-punto") { punto = false; continue; }
                    if (i + 1 == args.Length || args[i + 1].StartsWith("--")) throw new ArgumentException(Idioma.De("Falta un valor o no se entiende: ") + args[i]);
                    if (args[i] == "--idioma") i++;     // ya lo miró Idioma
                    else if (args[i] == Argumento) que = args[++i];
                    else if (args[i] == "--riesgo") riesgo = args[++i];
                    else if (args[i] == "--resultado") salida = args[++i];
                    else throw new ArgumentException(Idioma.De("No se entiende: ") + args[i]);
                }
                codigo = Hacer(que, riesgo, punto, t);
            }
            catch (Exception e)
            {
                t.AppendLine(e.Message);
                codigo = e is ArgumentException || e is IOException || e is InvalidDataException ? MalPedido : ConFallos;
            }
            try
            {
                if (salida != null) File.WriteAllText(salida, t.ToString(), new UTF8Encoding(false));
                Console.Out.Write(t);
            }
            catch (IOException) { }                     // lo aplicado, aplicado está: manda el código de salida
            catch (UnauthorizedAccessException) { }
            return codigo;
        }

        static int Hacer(string que, string riesgo, bool punto, StringBuilder t)
        {
            var tope = Tope(riesgo);
            if (tope == null) throw new ArgumentException(Idioma.De("El riesgo puede ser seguro, moderado o inseguro."));
            int compilacion;
            int.TryParse(Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuild", "0")), out compilacion);
            if (compilacion < 22000) throw new ArgumentException(Idioma.De("SinixZero solo funciona en Windows 11."));
            var ids = que.Equals("recomendado", StringComparison.OrdinalIgnoreCase) ? null : Leer(File.ReadAllText(que, Encoding.UTF8));
            if (!SistemaWindows.EsAdministrador()) { t.AppendLine(Idioma.De("Ábrelo como administrador.")); return SinPermiso; }

            string sid = SistemaWindows.SidDelEscritorio();
            var sistema = new SistemaWindows(sid);
            var motor = new Motor(sistema, new Copia(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SinixZero", "originales.json"), true));
            var plan = Elegir(Catalogo.Cargar(), ids, tope.Value, motor, Equipo.Leer(sistema), Vanguard.Instalado());
            foreach (var n in plan.Notas) t.AppendLine(n);
            if (punto && plan.Aplicar.Count > 0)
            {
                bool hecho;
                try { hecho = SistemaWindows.CrearPuntoRestauracion(); }
                catch (Exception) { hecho = false; }
                if (!hecho) { t.AppendLine(Idioma.De("No se pudo crear el punto de restauración y no se ha cambiado nada. Para seguir sin él, añade --sin-punto.")); return SinPunto; }
            }
            var memoria = new Memoria(sid);
            int fallos = 0;
            foreach (var a in plan.Aplicar)
            {
                var e = motor.Aplicar(a);
                if (e.Count == 0) memoria.Ver(a.Id, DateTime.Now); else fallos++;
                t.AppendLine((e.Count == 0 ? Idioma.De("Aplicado: ") : Idioma.De("Falló: ")) + a.Titulo);
                foreach (var x in e) t.AppendLine("    " + x.Replace("\n", " "));
            }
            SistemaWindows.AvisarAspecto();
            t.AppendLine(Idioma.De("Aplicados ") + (plan.Aplicar.Count - fallos) + Idioma.De(", fallidos ") + fallos + Idioma.De(". Reinicia para que todo surta efecto."));
            return fallos == 0 ? Bien : ConFallos;
        }
    }
}
