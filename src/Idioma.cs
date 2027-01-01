using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace SinixZero
{
    /// <summary>
    /// La app está escrita en español y cada texto lleva su traducción en ingles.txt: el español, un tabulador y el inglés.
    /// Si falta una, se ve en español y las pruebas lo dicen. La ventana se traduce al compilar.
    /// </summary>
    public static class Idioma
    {
        static Dictionary<string, string> textos;
        public static bool Ingles { get { return textos != null; } }
        public static string Codigo { get { return Ingles ? "en" : "es"; } }
        /// <summary>Para los nombres de los meses. Las cifras siguen la configuración de Windows.</summary>
        public static CultureInfo Cultura { get { return new CultureInfo(Ingles ? "en-US" : "es-ES"); } }

        static Idioma() { Poner(Elegido()); }

        /// <summary>El que pidas al abrir, el que dejaste puesto o el de Windows. Quien tiene Windows en catalán, gallego o euskera lee antes el español que el inglés.</summary>
        public static string Elegido()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "--idioma");
            string c = i > 0 && i + 1 < a.Length ? a[i + 1] : Registry.GetValue(Tuyo.Sitio, "Idioma", null) as string;
            if (c == "es" || c == "en") return c;
            return new[] { "es", "ca", "gl", "eu" }.Contains(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ? "es" : "en";
        }

        public static void Poner(string codigo) { textos = codigo == "en" ? Cargar() : null; }

        public static Dictionary<string, string> Cargar()
        {
            var d = new Dictionary<string, string>();
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ingles.txt"))
            using (var r = new StreamReader(s, Encoding.UTF8))
                for (string l; (l = r.ReadLine()) != null;)
                {
                    int t = l.IndexOf('\t');
                    if (t > 0) d[l.Substring(0, t).Replace("\\n", "\n")] = l.Substring(t + 1).Replace("\\n", "\n");
                }
            return d;
        }

        /// <summary>El texto en el idioma elegido.</summary>
        public static string De(string es)
        {
            string en;
            return es != null && textos != null && textos.TryGetValue(es, out en) ? en : es;
        }

        /// <summary>Para lo que cambia de orden: «Caché de Chrome» es «Chrome cache».</summary>
        public static string Con(string es, string valor) { return string.Format(De(es), valor); }
    }
}
