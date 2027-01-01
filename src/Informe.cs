using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;

namespace SinixZero
{
    /// <summary>Un valor de Windows antes de usar SinixZero y ahora.</summary>
    public class Huella
    {
        public string Que, Antes, Ahora;
        public bool Igual { get { return Antes == Ahora; } }
    }

    /// <summary>
    /// La página «antes y después»: un solo archivo, sin conexión y sin datos tuyos.
    /// </summary>
    public static class Informe
    {
        public class Entrada { public Ajuste Ajuste; public List<Huella> Cambios; }

        const string Estilo = "*{box-sizing:border-box}body{margin:0;background:#080D1A;color:#EEF4FF;font:16px/1.5 'Segoe UI Variable Text','Segoe UI',sans-serif}"
            + "main{max-width:980px;margin:auto;padding:40px 20px}header{display:flex;gap:36px;align-items:center;flex-wrap:wrap;padding:32px;border:1px solid #22304A;border-radius:20px;background:linear-gradient(110deg,#0F2B4A,#0D1526)}"
            + "h1{font-size:34px;line-height:1.15;margin:0 0 8px}h2{font-size:20px;margin:36px 0 12px}p{margin:0}.s{color:#98A8C4}svg{flex:none}"
            + "article{background:#101829;border:1px solid #22304A;border-radius:12px;padding:16px 20px;margin:0 0 8px}h3{font-size:16px;margin:0 12px 0 0;display:inline}"
            + ".r{font-size:13px;font-weight:600;border-radius:4px;padding:3px 9px;white-space:nowrap}.Seguro{color:#6FE0A0;background:#12352B}.Moderado{color:#FFCB66;background:#3A2E14}.Inseguro{color:#FF9A94;background:#43202A}"
            + "table{width:100%;border-collapse:collapse;margin-top:12px;font-size:14px}th{text-align:left;color:#98A8C4;font-weight:400}td,th{padding:6px 14px 6px 0;vertical-align:top;border-top:1px solid #22304A}"
            + "td:first-child{font-family:'Cascadia Mono',Consolas,monospace;font-size:12.5px;overflow-wrap:anywhere;width:58%}.a{color:#98A8C4}.b{color:#3FE0E8;font-weight:600}"
            + "footer{margin-top:36px;color:#98A8C4}a{color:#3FE0E8}@media print{body{background:#fff;color:#000}header,article{background:#fff}.s,.a,th,footer{color:#444}.b{color:#000}}";

        static string T(string t) { return WebUtility.HtmlEncode(t); }

        public static string Crear(IEnumerable<Entrada> entradas, string windows, DateTime cuando)
        {
            var l = entradas.ToList();
            int valores = l.Sum(e => e.Cambios.Count);
            var h = new StringBuilder(Idioma.De("<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>Antes y después, SinixZero</title><style>") + Estilo + "</style></head><body><main><header>");
            h.Append(Cero(Math.Max(1, l.Count), l.Count)).Append("<div><h1>" + (l.Count == 1 ? Idioma.De("1 ajuste") : l.Count + Idioma.De(" ajustes")) + Idioma.De(" de SinixZero</h1><p>") + (valores == 1 ? Idioma.De("1 valor de Windows") : valores + Idioma.De(" valores de Windows")) + Idioma.De(", antes y después.</p><p class=\"s\">") + T(windows) + ", " + cuando.ToString(Idioma.De("d MMMM yyyy, HH:mm"), Idioma.Cultura) + "</p></div></header>");
            foreach (var g in l.GroupBy(e => e.Ajuste.Categoria))
            {
                h.Append("<h2>" + T(Idioma.De(g.Key)) + "</h2>");
                foreach (var e in g)
                {
                    h.Append("<article><h3>" + T(e.Ajuste.Titulo) + "</h3><span class=\"r " + e.Ajuste.Riesgo + "\">" + e.Ajuste.Riesgo + "</span><p class=\"s\">" + T(e.Ajuste.Descripcion) + "</p>");
                    h.Append(Idioma.De("<table><tr><th>Qué</th><th>Antes</th><th>Ahora</th></tr>"));
                    foreach (var c in e.Cambios) h.Append("<tr><td>" + T(c.Que) + "</td><td class=\"a\">" + T(c.Antes) + "</td><td class=\"" + (c.Igual ? "a" : "b") + "\">" + T(c.Ahora) + "</td></tr>");
                    h.Append("</table></article>");
                }
            }
            return h.Append(Idioma.De("<footer>Hecho con <a href=\"https://github.com/proyect-cpu/SinixZero\">SinixZero</a>, de sinixmo. Puedes deshacer cada ajuste, o todos, desde la app.</footer></main></body></html>")).ToString();
        }

        /// <summary>El mismo cero por piezas de la portada.</summary>
        static string Cero(int piezas, int hechas)
        {
            var s = new StringBuilder("<svg width=\"118\" height=\"150\" viewBox=\"0 0 118 150\" role=\"img\" aria-label=\"" + hechas + "\"><defs><linearGradient id=\"g\" x1=\"0\" y1=\"0\" x2=\"1\" y2=\"1\"><stop stop-color=\"#35F0D8\"/><stop offset=\"1\" stop-color=\"#3B9DFF\"/></linearGradient></defs><path fill=\"url(#g)\" d=\"");
            var n = System.Globalization.CultureInfo.InvariantCulture;
            Func<double, double, string> en = (t, r) => (59 + (49 + r) * Math.Sin(t * 2 * Math.PI)).ToString("0.##", n) + " " + (75 - (65 + r) * Math.Cos(t * 2 * Math.PI)).ToString("0.##", n);
            for (int i = 0; i < hechas; i++)
            {
                double a = (i + 0.14) / piezas, b = (i + 0.86) / piezas, m = (a + b) / 2;
                s.Append("M" + en(a, 8) + "L" + en(m, 8) + "L" + en(b, 8) + "L" + en(b, -8) + "L" + en(m, -8) + "L" + en(a, -8) + "Z");
            }
            return s + "\"/><text x=\"59\" y=\"87\" text-anchor=\"middle\" font-size=\"34\" font-weight=\"700\" fill=\"#EEF4FF\" font-family=\"Segoe UI\">" + hechas + "</text></svg>";
        }
    }
}
