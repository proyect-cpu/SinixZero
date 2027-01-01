using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace SinixZero
{
    /// <summary>
    /// Abre la ventana y pulsa los botones como lo haría una persona. Falla si uno no produce ningún cambio a la vista.
    /// Con --paginas 035 prueba solo esas, para repartir el trabajo. Sin opciones usa la demostración, que no toca el equipo. Con --real lee este equipo y cancela todo lo que borraría o cambiaría algo.
    /// </summary>
    public static class PruebaBotones
    {
        [STAThread]
        public static int Main(string[] args)
        {
            bool real = args.Contains("--real");
            if (!args.Contains("--idioma")) Idioma.Poner("es");
            System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            string sid = SistemaWindows.SidDelEscritorio();
            Tuyo.Es(sid);
            Animacion.Elegida = false;
            var p = new Principal(Principal.Previo.Empezar(sid, !real), sid, !real, true, real ? null : "recomendado");
            int fallos = 1;
            p.Ventana.Loaded += async delegate
            {
                try
                {
                    Rueda.Escuchar(p.Ventana);
                    p.IrA(0);
                    await Task.WhenAll(p.Completar(), p.MedirAlAbrir());
                    int i = Array.IndexOf(args, "--paginas");
                    fallos = await p.ProbarBotones(real, i < 0 ? "0123456" : args[i + 1]);
                }
                catch (Exception e) { Console.WriteLine("FALLO " + e); }
                p.Ventana.Close();
            };
            Rueda.Poner();
            var app = new Application();
            app.DispatcherUnhandledException += (o, e) => { Console.WriteLine("FALLO sin atender: " + e.Exception); Environment.Exit(2); };
            app.Run(p.Ventana);
            Console.WriteLine(fallos == 0 ? "Todos los botones responden" : fallos + " fallos");
            return fallos;
        }
    }

    public partial class Principal
    {
        // Abren otra ventana de Windows o vuelven a abrir SinixZero: aquí solo se comprueba que existen.
        static readonly string[] Fuera = { "UWindows", "UHistorial", "Importar", "Exportar", "CambiarAnimacion", "CambiarIdioma", "DInforme", "LAdmin", "Abrir carpeta", "Leer la documentación oficial", "Abrir en la Tienda" };
        static readonly string[] Pestanas = { "Inicio", "Ajustes", "Windows Update", "Arranque", "Limpieza", "Memoria", "Reparar" };
        int malos;
        readonly HashSet<string> vistos = new HashSet<string>();
        static readonly Regex Espanol = new Regex(@"[áéíóúñ¿¡«»]|\b(y|o|el|la|los|las|de|del|que|para|con|una|tus?|si|se|al|por|más|sin|Abrir|Ver|Cerrar|Ajustes?|Quitar|Seguro|Moderado)\b");

        void Nota(bool bien, string que) { if (!bien) malos++; Console.WriteLine((bien ? "ok     " : "FALLO  ") + que); }

        static IEnumerable<T> Todo<T>(DependencyObject d) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
            {
                var h = VisualTreeHelper.GetChild(d, i);
                var u = h as UIElement;
                if (u != null && !u.IsVisible) continue;
                if (h is T) yield return (T)h;
                foreach (var x in Todo<T>(h)) yield return x;
            }
        }

        /// <summary>Lo que se ve, sin las cifras, que cambian solas.</summary>
        string Huella()
        {
            foreach (var x in Todo<FrameworkElement>(ventana))
                foreach (var y in new[] { x is TextBlock ? ((TextBlock)x).Text : null, x.ToolTip as string, System.Windows.Automation.AutomationProperties.GetName(x) }) if (!string.IsNullOrWhiteSpace(y)) vistos.Add(y);
            var t = Todo<TextBlock>(ventana).Select(x => x.Text).Concat(Todo<ToggleButton>(ventana).Select(x => x.IsChecked + "")).Concat(Todo<ListBox>(ventana).Select(x => x.SelectedIndex + "º"))
                .Concat(Todo<TextBox>(ventana).Select(x => x.Text)).Concat(Todo<Button>(ventana).Select(x => x.IsEnabled + "")).Concat(new[] { menu.SelectedIndex + "", ventana.Background + "" });
            return Regex.Replace(string.Join("\n", t), @"[\d.,]+|[GMK]B", "");
        }

        static string Rotulo(Button b) { return b.Name != "" ? b.Name : b.Content as string ?? "?"; }

        static void Pulsar(UIElement e)
        {
            var par = UIElementAutomationPeer.CreatePeerForElement(e);
            var i = par.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
            if (i != null) { i.Invoke(); return; }
            var s = par.GetPattern(PatternInterface.Toggle) as IToggleProvider;
            if (s != null) s.Toggle(); else ((ISelectionItemProvider)par.GetPattern(PatternInterface.SelectionItem)).Select();
        }

        bool Aviso { get { return capa.Visibility == Visibility.Visible; } }

        async Task<bool> Hasta(Func<bool> que, double segundos)
        {
            for (int i = 0; i < segundos * 10 && !que(); i++) await Task.Delay(100);
            return que();
        }

        async Task Cancelar()
        {
            for (int i = 0; i < 4 && (Aviso || await Hasta(() => Aviso, 0.3)); i++)
            {
                await Hasta(() => cSi.IsVisible, 30);
                Pulsar(cNo.Visibility == Visibility.Visible ? cNo : cSi);
                await Hasta(() => !Aviso, 1);
            }
        }

        async Task Ir(int pagina) { menu.SelectedIndex = pagina; await Task.Delay(700); if (pagina == Limpian) await Hasta(() => medido && !midiendo, 90); }

        internal async Task<int> ProbarBotones(bool real, string paginas)
        {
            if (!real) await Hasta(() => medido, 90);
            if (!real) await Barrer(paginas);
            if (paginas.Contains("1")) await Recomendar(real);
            if (paginas.Contains("4")) await Limpiar(real);
            if (paginas.Contains("5")) await Soltar(real);
            if (Idioma.Ingles)
            {
                // Las rutas de ejemplo y el botón que vuelve al español no cuentan.
                var quedan = vistos.Where(x => x != "Español" && Espanol.IsMatch(Regex.Replace(x, @"[A-Z]:\\\S*", ""))).ToList();
                foreach (var x in quedan) Console.WriteLine("SIN TRADUCIR  " + x.Replace("\n", " / "));
                Nota(quedan.Count == 0, vistos.Count + " textos vistos, " + quedan.Count + " en español");
            }
            return malos;
        }

        /// <summary>Uno de cada clase en cada página. Las preguntas se cancelan.</summary>
        async Task Barrer(string paginas)
        {
            foreach (int pagina in paginas.Select(c => c - '0'))
            {
                int partes = pagina == Limpian ? 4 : 1;
                for (int parte = 0; parte < partes; parte++)
                {
                    var hechos = new HashSet<string>();
                    for (; ; )
                    {
                        await Ir(pagina);
                        if (partes > 1) { Buscar<ListBox>("LPartes").SelectedIndex = parte; await Task.Delay(500); }
                        var b = Todo<Button>(contenido).FirstOrDefault(x => x.IsEnabled && x.ActualWidth > 0 && !hechos.Contains(Rotulo(x)));
                        if (b == null) break;
                        string n = Rotulo(b), donde = Pestanas[pagina] + (partes > 1 ? " " + parte : "") + ", " + n;
                        hechos.Add(n);
                        if (pagina > 0 && n.StartsWith("Cambiar")) continue;     // las del menú, una vez basta
                        if (Fuera.Select(Idioma.De).Contains(n)) { Console.WriteLine("       " + donde + ": abre algo de Windows, no se pulsa"); continue; }
                        if (n == "Limpiar") foreach (var f in filas.Where(f => f.SePuedeMarcar).Take(3)) f.Marcado = true;
                        string antes = Huella();
                        Pulsar(b);
                        bool cambia = await Hasta(() => Huella() != antes, 3);
                        string pregunta = Aviso ? ", pregunta «" + cTitulo.Text + "»" : "";
                        Nota(cambia, donde + pregunta);
                        await Cancelar();
                        await Hasta(() => !liberandoRam && !ocupado, 15);
                    }
                    foreach (var t in Todo<ToggleButton>(contenido).Where(x => !(x is RadioButton) && x.Name != "" && x.IsEnabled).ToList())
                    {
                        await Hasta(() => t.IsEnabled, 4); var era = t.IsChecked; Pulsar(t); await Task.Delay(150); Nota(t.IsChecked != era, Pestanas[pagina] + ", interruptor " + t.Name); Pulsar(t); await Task.Delay(150);
                    }
                }
            }
        }

        async Task Recomendar(bool real)
        {
            await Ir(1);
            buscar.Text = "zzzz";
            Pulsar(Buscar<Button>("Limpiar"));
            await Task.Delay(300);
            int faltan = filas.Count(Falta);
            Pulsar(Buscar<Button>("Recomendados"));
            await Hasta(() => Aviso || filas.Any(f => f.Marcado), 3);
            if (faltan > 0) Nota(!Aviso && filas.Where(Falta).All(f => f.Marcado && f.Vista), "Marcar recomendados marca y enseña los " + faltan);
            await Cancelar();
            // Como quien ya lo tiene todo aplicado: el botón no puede quedarse mudo.
            var era = filas.Where(Falta).ToList();
            foreach (var f in era) f.Actualizar(Estado.Aplicado, true, null);
            foreach (var f in filas) f.Marcado = false;
            buscar.Text = "";
            Pulsar(Buscar<Button>("Recomendados"));
            Nota(await Hasta(() => Aviso, 3) && cTitulo.Text == Idioma.De("Ya tienes todo lo recomendado"), "Con todo aplicado, lo dice: " + cTitulo.Text);
            bool hay = cNo.Visibility == Visibility.Visible;
            Pulsar(cSi);
            await Hasta(() => !Aviso, 2);
            await Task.Delay(300);
            Nota(filas.Any(f => f.Marcado) == hay, "y marca los seguros que quedan: " + filas.Count(f => f.Marcado));
            Nota(aplicar.IsEnabled == hay, "Aplicar queda " + (hay ? "listo: " + aplicar.Content : "apagado"));
            Pulsar(Buscar<Button>("Limpiar"));
            await Task.Delay(300);
            Nota(!filas.Any(f => f.Marcado) && !aplicar.IsEnabled, "Desmarcar todo");
            Releer();
            if (real) return;

            int antes = filas.Count(Falta);
            Pulsar(Buscar<Button>("Recomendados"));
            await Hasta(() => aplicar.IsEnabled, 3);
            Pulsar(aplicar);
            await Hasta(() => Aviso, 3);
            Pulsar(cSi);
            await Hasta(() => cSi.IsVisible && cNo.Visibility != Visibility.Visible || !Aviso, 60);
            await Cancelar();
            Nota(antes > 0 && filas.Count(Falta) == 0, "Aplicar los recomendados deja " + filas.Count(Falta) + " de " + antes);
        }

        async Task Limpiar(bool real)
        {
            await Ir(Limpian);
            Buscar<ListBox>("LPartes").SelectedIndex = 0;
            await Task.Delay(400);
            Pulsar(Buscar<Button>("Analizar"));
            await Task.Delay(300);
            await Hasta(() => medido && !midiendo, 90);
            Console.WriteLine("       " + Buscar<TextBlock>("LTitulo").Text + ". " + Buscar<Button>("Vaciar").Content + ". Abiertos: " + string.Join(", ", residuos.Where(x => x.Abierta).Select(x => x.Nombre)));
            if (real) foreach (var x in residuos.Where(x => x.Bytes >= 20L << 20).OrderByDescending(x => x.Bytes)) Console.WriteLine("         " + (x.Marcado ? "[x] " : "[ ] ") + x.Nombre + ": " + x.Tamano);
            if (Buscar<Button>("LNada").IsVisible) Pulsar(Buscar<Button>("LNada"));
            await Task.Delay(300);
            Nota(!residuos.Any(x => x.Marcado && x.Bytes > 0) && !Buscar<Button>("Vaciar").IsEnabled, "Limpieza, Desmarcar todo");
            Pulsar(Buscar<Button>("LSeguro"));
            await Task.Delay(300);
            Nota(residuos.Where(x => x.Bytes > 0).All(x => x.Marcado == (x.Riesgo == Riesgo.Seguro)), "Limpieza, Marcar todo lo seguro: " + Buscar<Button>("Vaciar").Content);
            Pulsar(Buscar<Button>("Vaciar"));
            Nota(await Hasta(() => Aviso, 10), "Liberar pregunta «" + cTitulo.Text + "»");
            if (real)
            {
                if ((cTitulo.Text == Idioma.De("Hay un programa abierto") || cTitulo.Text.EndsWith(Idioma.De(" programas abiertos")))) { Pulsar(cNo); await Hasta(() => cTitulo.Text.StartsWith(Idioma.De("¿Borrar ")) || cTitulo.Text.StartsWith(Idioma.De("No queda nada que pueda limpiar ahora")), 10); Console.WriteLine("       sin cerrar nada: " + cTitulo.Text + "\n" + cTexto.Text); }
                await Cancelar();
                await Hasta(() => medido && !midiendo, 90);
                return;
            }
            long habia = residuos.Where(x => x.Marcado).Sum(x => x.Bytes);
            Pulsar(cSi);
            await Hasta(() => cTitulo.Text.StartsWith(Idioma.De("Has liberado ")), 30);
            Nota(cTitulo.Text == Idioma.De("Has liberado ") + Residuo.Texto(habia), "y al terminar: " + cTitulo.Text);
            await Cancelar();
            await Task.Delay(1200);
            Nota(residuos.Where(x => x.Riesgo == Riesgo.Seguro).All(x => x.Bytes == 0), "no queda nada seguro por limpiar");
        }

        async Task Soltar(bool real)
        {
            await Ir(Memoriza);
            await Task.Delay(5000);
            var b = Buscar<Button>("RLiberar");
            Console.WriteLine("       botón: " + b.Content);
            Pulsar(b);
            var r = Buscar<TextBlock>("RResultado");
            await Hasta(() => b.IsEnabled && r.Text != "" && !r.Text.StartsWith(Idioma.De("Miro qué programas están en reposo…")) && !r.Text.Contains(Idioma.De("). En 10 segundos compruebo cuánto dura.")) && !r.Text.Contains(Idioma.De(". Windows está guardando el resto…")), 45);
            Nota(r.IsVisible && (r.Text.StartsWith(Idioma.De("Ganaste ")) || r.Text.StartsWith(Idioma.De("No hay programas en reposo que soltar. Lo que ocupa memoria se está usando.")) || r.Text.Contains(Idioma.De(": no había casi nada que soltar."))), "Liberar memoria: " + r.Text);
        }
    }
}
