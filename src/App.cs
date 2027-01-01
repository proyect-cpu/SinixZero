using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("SinixZero")]
[assembly: AssemblyDescription("Quita telemetría, Copilot, anuncios y servicios innecesarios de Windows 11")]
[assembly: AssemblyProduct("SinixZero")]
[assembly: AssemblyVersion("0.7.0.0")]
[assembly: AssemblyInformationalVersion("0.7.0-beta.1")]

namespace SinixZero
{
    public class Categoria
    {
        public string Nombre { get; set; }
        /// <summary>Lo que se ve. Nombre sigue en español: es también la clave del catálogo.</summary>
        public string Rotulo { get { return Idioma.De(Nombre); } }
        public string Cuenta { get; set; }
    }

    public class Parte
    {
        public string Nombre { get; set; }
        /// <summary>Lo que se ve. Nombre sigue en español: es también la clave del catálogo.</summary>
        public string Rotulo { get { return Idioma.De(Nombre); } }
        public int Hechos { get; set; }
        public int Total { get; set; }
        public double Hecha { get { return Total == 0 ? 1 : Hechos / (double)Total; } }
        public string Resumen { get { return Hechos == Total ? Idioma.De("Completo") : Hechos + Idioma.De(" de ") + Total; } }
    }

    public class Perfil
    {
        public string Nombre { get; set; }
        public string Nota { get; set; }
        public string Icono { get; set; }
        public int Cuenta;
        public string CuentaTexto { get { return Cuenta == 0 ? Idioma.De("Ya está aplicado") : Cuenta == 1 ? Idioma.De("1 ajuste pendiente") : Cuenta + Idioma.De(" ajustes pendientes"); } }
        public Func<Fila, bool> Incluye;
    }

    /// <summary>Un ajuste tal como se ve en la lista.</summary>
    public class Fila : INotifyPropertyChanged
    {
        public readonly Ajuste Ajuste;
        public event PropertyChangedEventHandler PropertyChanged;
        public event Action AlMarcar;
        bool marcado, vista;
        string busca;

        /// <summary>Si pasa el filtro. La tarjeta se construye la primera vez que se ve y después solo se oculta.</summary>
        public bool Vista
        {
            get { return vista; }
            set { if (vista == value) return; vista = value; Hecha |= value; Avisar("Vista"); }
        }
        public bool Hecha;
        /// <summary>Lo que se mira al buscar, ya simplificado: hacerlo en cada letra tardaba más que enseñar el resultado.</summary>
        public string Busca { get { return busca ?? (busca = Principal.Simple(Titulo + " " + Descripcion + " " + Detalle)); } }

        public Fila(Ajuste a) { Ajuste = a; }

        public Estado Estado;
        /// <summary>Por qué no conviene en este equipo, o null.</summary>
        public string Motivo;
        public bool Conviene { get { return (Ajuste.Recomendado || EnJuego && Ajuste.Juego) && Motivo == null; } }
        public bool EnJuego;
        public bool PuedeRevertir { get; set; }
        public string Titulo { get { return Ajuste.Titulo; } }
        public string Descripcion { get { return Ajuste.Descripcion; } }
        public string Efecto { get { return Ajuste.Efecto; } }
        public string RiesgoTexto { get { return Idioma.De(Ajuste.Riesgo.ToString()); } }
        public string Detalle { get { return string.Join("\n", Ajuste.Cambios.Select(c => c.Describir())); } }
        public bool TieneFuente { get { return Ajuste.Fuente != null; } }
        public bool SePuedeMarcar { get { return !Bloqueado && (Estado == Estado.Pendiente || Estado == Estado.Parcial); } }
        public bool PuedeReinstalar { get { return Ajuste.QuitaApps && Estado == Estado.NoDisponible; } }
        /// <summary>En modo Juego, los ajustes que quitan algo que Vanguard necesita no se pueden marcar.</summary>
        public bool Bloqueado;
        /// <summary>Última vez que se vio aplicado, o null si nunca se aplicó o prefieres dejarlo así.</summary>
        public DateTime? Visto;
        /// <summary>SinixZero lo aplicó, pero algo, normalmente una actualización, lo cambió después.</summary>
        public bool Deshecho { get { return Visto != null && SePuedeMarcar; } }
        public string Culpable { get; set; }
        public string Cambio { get; set; }

        public bool Marcado
        {
            get { return marcado; }
            set
            {
                if (marcado == value) return;
                marcado = value;
                Avisar("Marcado");
                if (AlMarcar != null) AlMarcar();
            }
        }

        public string EstadoTexto
        {
            get
            {
                if (Bloqueado) return Estado == Estado.Aplicado ? (PuedeRevertir ? Idioma.De("Vanguard lo necesita activado: deshazlo") : Idioma.De("Vanguard lo necesita: actívalo en Seguridad de Windows")) : Idioma.De("Bloqueado: lo necesita Vanguard");
                if (Deshecho) return Idioma.De("Algo deshizo este ajuste");
                switch (Estado)
                {
                    case Estado.Aplicado: return PuedeRevertir ? Idioma.De("Aplicado con SinixZero") : Idioma.De("Ya estaba así");
                    case Estado.Parcial: return Idioma.De("Aplicado en parte");
                    case Estado.NoDisponible: return Ajuste.QuitaApps ? Idioma.De("No está instalada") : Idioma.De("No existe en tu equipo");
                    default: return Conviene ? Idioma.De("Sin aplicar, recomendado") : Motivo ?? Idioma.De("Sin aplicar");
                }
            }
        }

        public void Actualizar(Estado e, bool revertir, DateTime? visto)
        {
            Estado = e;
            Visto = visto;
            PuedeRevertir = revertir;
            if (!SePuedeMarcar) Marcado = false;
            Avisar(null);
        }

        public void Refrescar() { Avisar(null); }

        public void Bloquear(bool b)
        {
            if (Bloqueado == b) return;
            Bloqueado = b;
            if (b) Marcado = false;
            Avisar(null);
        }

        void Avisar(string n) { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(n)); }
    }

    public partial class Principal
    {
        const string Todas = "Todos";
        const int Actualizan = 2, Arrancan = 3, Limpian = 4;   // páginas del menú
        static string Preferencias { get { return Tuyo.Sitio; } }

        readonly Window ventana;
        readonly Motor motor;
        readonly bool demo, admin;
        readonly string sid;
        readonly List<Fila> filas;
        readonly Equipo equipo;
        readonly Arranque arranque;
        readonly List<Residuo> residuos;
        readonly Limpieza limpieza;
        readonly Cero giroLimpieza = new Cero { Grosor = 13 }, giroArchivos = new Cero { Grosor = 13, Piezas = 24 }, ceroArranque = new Cero { Grosor = 12 }, ceroVuelta = new Cero { Grosor = 12 };
        readonly Orbita orbita = new Orbita(78, 100);
        readonly Aurora aurora = new Aurora();
        readonly Marca marca = new Marca();
        readonly Memoria memoria;
        List<Actualizacion> historial = new List<Actualizacion>(), historialPuesto;
        List<Requisito> requisitos;
        string cambioWindows;
        bool juego;
        readonly List<Archivo>[] encontrados = new List<Archivo>[3];   // 1: grandes, 2: duplicados
        List<Instalado> programas;
        CancellationTokenSource busqueda;
        int quedan, quedaban, buscando;
        bool medido, sobraSabida, historialLeido;
        string errorHistorial;
        readonly Cero cero = new Cero { Grosor = 21 };
        readonly Perfil principal = new Perfil { Incluye = f => f.Conviene };
        List<Perfil> perfiles;
        bool oscuro, midiendo;
        TaskCompletionSource<bool> respuesta;
        IInputElement focoAnterior;
        bool ocupado;

        // Controles del XAML
        Grid contenido, capa;
        ListBox categorias;
        ItemsControl lista;
        TextBox buscar;
        TextBlock pista, tituloCategoria, vacio, resumen, avisoTexto, cTitulo, cTexto;
        RadioButton fSeguro, fModerado, fInseguro;
        Button aplicar, cSi, cNo;
        ListBox menu;
        int paginaAnterior;
        FrameworkElement[] paginas;
        CheckBox punto, cEntiendo;
        ProgressBar cProgreso;
        Border aviso;

        T Buscar<T>(string n) where T : class { return (T)ventana.FindName(n); }

        /// <summary>Lo que no necesita la ventana. Se lee en otro hilo mientras WPF arranca y la construye.</summary>
        public class Previo
        {
            internal List<Ajuste> Catalogo;
            internal ISistema Sistema;
            internal Motor Motor;
            internal Equipo Equipo;
            internal Task<KeyValuePair<Estado, bool>[]> Lectura;

            public static Task<Previo> Empezar(string sid, bool demo)
            {
                return Task.Run(() =>
                {
                    var p = new Previo();
                    var s = demo ? null : new SistemaWindows(sid);
                    var apps = demo ? null : Task.Run(() => Equipo.Leer(s));     // pide la lista de apps, que es lo más lento
                    p.Catalogo = SinixZero.Catalogo.Cargar();
                    p.Sistema = (ISistema)s ?? new SistemaSimulado(p.Catalogo);
                    string archivo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SinixZero", "originales.json");
                    p.Motor = new Motor(p.Sistema, new Copia(demo ? null : archivo, true));
                    if (!demo) p.Lectura = Task.Run(() => p.Leer());
                    p.Equipo = demo ? new Equipo { Procesador = Idioma.De("Procesador de ejemplo"), Windows = "Windows 11", MemoriaGB = 16, DiscoGB = 512, LibreGB = 180 } : apps.GetAwaiter().GetResult();
                    return p;
                });
            }

            internal KeyValuePair<Estado, bool>[] Leer() { return Catalogo.Select(a => new KeyValuePair<Estado, bool>(Motor.EstadoDe(a), Motor.PuedeRevertir(a))).ToArray(); }
        }

        public Principal(Task<Previo> previo, string sid, bool demo, bool? temaOscuro, string modo)
        {
            this.sid = sid;
            this.demo = demo;
            admin = demo || SistemaWindows.EsAdministrador();
            // Ya compilada: leerla como texto costaba medio segundo. «Quieta» es la misma, con las animaciones de los estilos a cero.
            ventana = (Window)Application.LoadComponent(new Uri("/SinixZero;component/" + (Animacion.Activa ? "ventana" : "quieta") + (Idioma.Ingles ? "en" : "") + ".xaml", UriKind.Relative));
            var listo = previo.GetAwaiter().GetResult();
            var catalogo = listo.Catalogo;
            motor = listo.Motor;
            arranque = demo ? null : new Arranque((SistemaWindows)listo.Sistema, sid);
            equipo = listo.Equipo;
            memoria = new Memoria(demo ? null : sid);
            if (demo) SimularActualizacion(catalogo, (SistemaSimulado)listo.Sistema);
            else CompararCompilacion();
            limpieza = Limpieza.Real(sid);
            residuos = Limpieza.Catalogo().Where(x => (admin || !x.Admin) && (!x.Papelera || demo || sid == SistemaWindows.SidActual())).ToList();     // la papelera que vería sería la de la otra cuenta
            filas = catalogo.Select(a => new Fila(a) { Motivo = equipo.Motivo(a) }).ToList();

            modo = modo ?? Convert.ToString(Registry.GetValue(Preferencias, "Modo", ""));
            juego = modo == "juego" || modo != "recomendado" && !demo && Vanguard.Instalado();
            foreach (var f in filas) { f.Bloqueado = juego && f.Ajuste.Vanguard; f.EnJuego = juego; }
            Tema(temaOscuro ?? !"claro".Equals(Registry.GetValue(Preferencias, "Tema", null)));
            ventana.SourceInitialized += delegate { BarraDeTitulo(); };
            ventana.Icon = Marca.Icono(64);
            // El controlador de la gráfica ocupa más de 150 MB aunque nada se mueva. Dibuja el procesador, y las animaciones se hacen para que le cuesten poco.
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            Conectar();
            foreach (var f in filas) f.AlMarcar += MostrarResumen;
            CrearPerfiles();
            Releer(demo ? listo.Leer() : listo.Lectura.GetAwaiter().GetResult());
            categorias.SelectedIndex = 0;
            menu.SelectedIndex = 0;
        }

        KeyValuePair<Estado, bool> Leer(Ajuste a) { return new KeyValuePair<Estado, bool>(motor.EstadoDe(a), motor.PuedeRevertir(a)); }

        /// <summary>En la demo, una actualización inventada deshizo dos ajustes hace tres días.</summary>
        void SimularActualizacion(List<Ajuste> catalogo, SistemaSimulado s)
        {
            foreach (var id in new[] { "widgets", "edge-avisos" })
            {
                var a = catalogo.First(x => x.Id == id);
                motor.Aplicar(a);
                foreach (var c in a.Cambios.Where(c => c.Tipo == TipoCambio.Registro)) s.EscribirRegistro(c.Objetivo, c.Valor, new ValorRegistro { Clase = "DWord", Dato = 1.Equals(c.Dato) ? 0 : 1 });
                memoria.Ver(id, DateTime.Now.AddDays(-3));
            }
            cambioWindows = Idioma.De("Windows pasó de la compilación 26300.1000 a la 26300.1100 desde la última vez que abriste SinixZero.");
        }

        void CompararCompilacion()
        {
            string antes = Convert.ToString(Registry.GetValue(Preferencias, "Compilacion", "")), ahora = equipo.Compilacion;
            if (antes == ahora) return;
            if (antes != "") cambioWindows = Idioma.De("Windows pasó de la compilación ") + antes + Idioma.De(" a la ") + ahora + Idioma.De(" desde la última vez que abriste SinixZero.");
            Registry.SetValue(Preferencias, "Compilacion", ahora);
        }

        /// <summary>Error que nadie esperaba: se cuenta y la app sigue abierta.</summary>
        public void Fallo(Exception e)
        {
            ocupado = midiendo = false;
            buscando = 0;
            giroLimpieza.Gira = giroArchivos.Gira = false;
            Console.Error.WriteLine(e);
            var x = Preguntar(Idioma.De("Algo ha fallado"), e.Message + Idioma.De("\n\nLos valores originales siguen guardados. Puedes continuar o cerrar SinixZero."), Idioma.De("Entendido"), null, false);
        }

        public void IrA(int pagina) { menu.SelectedIndex = pagina; }
        public Window Ventana { get { return ventana; } }

        void Conectar()
        {
            contenido = Buscar<Grid>("Contenido"); capa = Buscar<Grid>("Capa");
            categorias = Buscar<ListBox>("Categorias"); lista = Buscar<ItemsControl>("Lista");
            buscar = Buscar<TextBox>("Buscar"); pista = Buscar<TextBlock>("Pista");
            tituloCategoria = Buscar<TextBlock>("TituloCategoria"); vacio = Buscar<TextBlock>("Vacio");
            resumen = Buscar<TextBlock>("Resumen"); avisoTexto = Buscar<TextBlock>("AvisoTexto"); aviso = Buscar<Border>("Aviso");
            cTitulo = Buscar<TextBlock>("CTitulo"); cTexto = Buscar<TextBlock>("CTexto"); cProgreso = Buscar<ProgressBar>("CProgreso");
            cSi = Buscar<Button>("CSi"); cNo = Buscar<Button>("CNo"); cEntiendo = Buscar<CheckBox>("CEntiendo");
            fSeguro = Buscar<RadioButton>("FSeguro"); fModerado = Buscar<RadioButton>("FModerado"); fInseguro = Buscar<RadioButton>("FInseguro");
            aplicar = Buscar<Button>("Aplicar"); punto = Buscar<CheckBox>("Punto");

            Buscar<TextBlock>("Equipo").Text = (demo ? Idioma.De("Modo demostración: no cambia nada en tu equipo") : equipo.Windows)
                + "\nSinixZero " + ((AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(Assembly.GetExecutingAssembly(), typeof(AssemblyInformationalVersionAttribute))).InformationalVersion.Replace("-beta.", " beta ") + Idioma.De(", por sinixmo");
            categorias.ItemsSource = new[] { Todas }.Concat(filas.Select(f => f.Ajuste.Categoria).Distinct())
                .Select(c => new Categoria { Nombre = c, Cuenta = filas.Count(f => c == Todas || f.Ajuste.Categoria == c).ToString() }).ToList();

            menu = Buscar<ListBox>("Menu");
            paginas = new[] { "PInicio", "PAjustes", "PUpdate", "PArranque", "PLimpieza", "PMemoria", "PReparar" }.Select(n => Buscar<FrameworkElement>(n)).ToArray();
            menu.SelectionChanged += async delegate
            {
                int va = menu.SelectedIndex;
                Velo.Cambiar(ventana, (FrameworkElement)paginas[0].Parent, () =>
                {
                    for (int i = 0; i < paginas.Length; i++) paginas[i].Visibility = i == va ? Visibility.Visible : Visibility.Collapsed;
                    if (va == Arrancan) { var x = LeerArranque(); }
                }, 260, new Vector(0, va > paginaAnterior ? -18 : 18));
                paginaAnterior = va;
                MoverMenu();
                orbita.Parar();
                if (va == 0) { Celebrar(); Desplegar(); orbita.Girar(); }
                if (va == Limpian && !medido) await Medir();
            };
            Buscar<Grid>("Cero").Children.Add(cero);
            Buscar<Grid>("Cero").Children.Add(orbita);
            Buscar<Grid>("ICero").Children.Insert(0, ceroArranque);
            Buscar<Grid>("Luces").Children.Add(aurora);
            Buscar<Grid>("Logo").Children.Add(marca);
            Buscar<Grid>("Logo").MouseEnter += delegate { marca.Dibujarse(); };
            ((UIElement)Buscar<Grid>("Luces").Parent).MouseEnter += delegate { if (!Rueda.Moviendo) orbita.Girar(); };
            Rueda.Cambia += delegate { if (Rueda.Moviendo) orbita.Parar(); };
            MostrarDatos("…");
            Buscar<ItemsControl>("ListaReparar").ItemsSource = Reparacion.Lista();
            ConectarLimpieza();
            ConectarMemoria();
            ConectarInicio();
            Buscar<ItemsControl>("ListaReparar").AddHandler(Button.ClickEvent, new RoutedEventHandler(Reparar));
            Buscar<ItemsControl>("ListaArranque").AddHandler(Button.ClickEvent, new RoutedEventHandler(CambiarArranque));
            Buscar<ItemsControl>("Perfiles").AddHandler(Button.ClickEvent, new RoutedEventHandler((o, e) => ElegirPerfil(((FrameworkElement)e.OriginalSource).DataContext as Perfil)));
            Buscar<ItemsControl>("Partes").AddHandler(Button.ClickEvent, new RoutedEventHandler((o, e) =>
            {
                var p = ((FrameworkElement)e.OriginalSource).DataContext as Parte;
                IrACategoria(p.Nombre);
            }));
            Buscar<Button>("ACero").Click += async delegate
            {
                if (filas.Any(Falta)) { ElegirPerfil(principal); await Aplicar(); if (quedan == 0) menu.SelectedIndex = 0; }
                else menu.SelectedIndex = 1;
            };
            Buscar<Button>("VerRecomendados").Click += delegate { ElegirPerfil(principal); };
            var recomendado = Buscar<RadioButton>("MRecomendado");
            var jugar = Buscar<RadioButton>("MJuego");
            (juego ? jugar : recomendado).IsChecked = true;
            recomendado.Checked += delegate { CambiarModo(false, recomendado); };
            jugar.Checked += delegate { CambiarModo(true, jugar); };
            var animacion = Buscar<Button>("CambiarAnimacion");
            BotonDeMenu(animacion, Animacion.Activa ? "\uE769" : "\uE768", Animacion.Activa ? Idioma.De("Quitar animaciones") : Idioma.De("Activar animaciones"));
            BotonDeMenu(Buscar<Button>("CambiarIdioma"), Idioma.Ingles ? "ES" : "EN", Idioma.De("English"));
            animacion.Click += delegate
            {
                // Los estilos se cargan con o sin animación, así que hace falta volver a abrir la ventana.
                Registry.SetValue(Preferencias, "Animaciones", Animacion.Activa ? "no" : "si");
                Reabrir(filas.Where(f => f.Marcado).Select(f => f.Ajuste.Id), !Animacion.Activa, false);
            };
            Buscar<Button>("CambiarIdioma").Click += delegate
            {
                // La ventana está traducida de antemano en los dos idiomas: hace falta volver a abrirla.
                Idioma.Poner(Idioma.Ingles ? "es" : "en");
                Registry.SetValue(Preferencias, "Idioma", Idioma.Codigo);
                if (!demo) Fondo.Avisar();
                Reabrir(filas.Where(f => f.Marcado).Select(f => f.Ajuste.Id), Animacion.Activa, false);
            };
            Buscar<Button>("HUpdate").Click += delegate { menu.SelectedIndex = Actualizan; };
            Buscar<Button>("HArranque").Click += delegate { menu.SelectedIndex = Arrancan; };
            Buscar<Button>("HVanguard").Click += async delegate { await VerVanguard(); };
            Buscar<Button>("UAplicar").Click += async delegate { foreach (var f in filas) f.Marcado = f.Deshecho; await Aplicar(); };
            Buscar<Button>("UWindows").Click += delegate { Abrir("ms-settings:windowsupdate"); };
            Buscar<Button>("UHistorial").Click += delegate { Abrir("ms-settings:windowsupdate-history"); };
            Buscar<ItemsControl>("ListaCambios").AddHandler(Button.ClickEvent, new RoutedEventHandler((o, e) =>
            {
                var f = ((FrameworkElement)e.OriginalSource).DataContext as Fila;
                if (f == null || !(e.OriginalSource is Button)) return;
                memoria.Ignorar(f.Ajuste.Id);
                Releer();
            }));
            Buscar<Button>("CambiarTema").Click += delegate
            {
                Ola(Buscar<Button>("CambiarTema"), () => Tema(!oscuro));
                Registry.SetValue(Preferencias, "Tema", oscuro ? "oscuro" : "claro");
            };

            categorias.SelectionChanged += delegate { Velo.Cambiar(ventana, (FrameworkElement)lista.Parent, () => Filtrar(), 180); };
            buscar.TextChanged += delegate { Filtrar(); };
            foreach (var r in new[] { Buscar<RadioButton>("FTodos"), fSeguro, fModerado, fInseguro }) r.Checked += delegate { Filtrar(); };
            Buscar<Button>("Recomendados").Click += async delegate { await MarcarRecomendados(); };
            Buscar<Button>("Limpiar").Click += delegate { foreach (var f in filas) f.Marcado = false; };
            Buscar<Button>("Reaplicar").Click += delegate { menu.SelectedIndex = Actualizan; };
            Buscar<Grid>("DCero").Children.Add(ceroVuelta);
            Buscar<Button>("DTodo").Click += async delegate { await RevertirTodo(); };
            Buscar<Button>("DInforme").Click += async delegate { await GuardarInforme(); };
            Buscar<Button>("Exportar").Click += delegate { Exportar(); };
            Buscar<Button>("Importar").Click += delegate { Importar(); };
            aplicar.Click += async delegate { await Aplicar(); };
            lista.AddHandler(Button.ClickEvent, new RoutedEventHandler(BotonDeFila));

            cSi.Click += delegate { Responder(true); };
            cNo.Click += delegate { Responder(false); };
            cEntiendo.Checked += delegate { cSi.IsEnabled = true; };
            cEntiendo.Unchecked += delegate { cSi.IsEnabled = false; };
            menu.PreviewMouseMove += (o, e) =>
            {
                var x = ItemsControl.ContainerFromElement(menu, (DependencyObject)e.OriginalSource) as ListBoxItem;
                if (x != null) Preparar(menu.ItemContainerGenerator.IndexFromContainer(x));
            };
            // Al parar de moverte entre páginas, o con la ventana detrás de otra, lo que ya no se usa es para los demás.
            var calma = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
            calma.Tick += delegate
            {
                if (ocupado || midiendo || liberandoRam || Rueda.Moviendo || ventana.IsActive && Animacion.HaceQueTocaste() < 3000) return;     // otra vez será
                calma.Stop();
                Aligerar();
            };
            menu.SelectionChanged += delegate { calma.Stop(); calma.Start(); };
            ventana.Deactivated += delegate { calma.Start(); };
            ventana.Closing += (o, e) => { if (ocupado) e.Cancel = true; };
            ventana.PreviewKeyDown += (o, e) =>
            {
                if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control && contenido.IsEnabled && menu.SelectedIndex == Limpian && Modo == 3) { Buscar<TextBox>("PBuscar").Focus(); e.Handled = true; }
                else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control && contenido.IsEnabled) { menu.SelectedIndex = 1; ventana.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => buscar.Focus())); e.Handled = true; }
                else if (e.Key >= Key.D1 && e.Key <= Key.D7 && Keyboard.Modifiers == ModifierKeys.Control && contenido.IsEnabled) { menu.SelectedIndex = e.Key - Key.D1; e.Handled = true; }
                else if (e.Key == Key.Escape && contenido.IsEnabled && e.OriginalSource is TextBox && !((TextBox)e.OriginalSource).IsReadOnly) { ((TextBox)e.OriginalSource).Clear(); e.Handled = true; }
            };
        }

        // ---- Lista ----

        void Releer(KeyValuePair<Estado, bool>[] leido = null)
        {
            var ahora = DateTime.Now;
            for (int i = 0; i < filas.Count; i++)
            {
                var f = filas[i];
                var e = leido == null ? Leer(f.Ajuste) : leido[i];
                // Se anota cada día que el ajuste sigue en su sitio: acota cuándo se deshizo si luego falta.
                if (e.Key == Estado.Aplicado && e.Value) memoria.Ver(f.Ajuste.Id, ahora);
                f.Actualizar(e.Key, e.Value, memoria.Visto(f.Ajuste.Id));
            }
            int n = filas.Count(f => f.Deshecho);
            aviso.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            avisoTexto.Text = n == 1 ? Idioma.De("Un ajuste que aplicaste ya no está activo.") : n + Idioma.De(" ajustes que aplicaste ya no están activos.");
            MostrarResumen();
            MostrarInicio();
            MostrarUpdate();
        }

        // ---- Windows Update ----

        void MostrarUpdate()
        {
            var l = filas.Where(f => f.Deshecho).ToList();
            foreach (var f in l)
            {
                var s = WindowsUpdate.Sospechosas(historial, f.Visto.Value);
                var d = motor.Diferencias(f.Ajuste);
                f.Cambio = string.Join("\n", d.Take(3)) + (d.Count > 3 ? Idioma.De("\n… y ") + (d.Count - 3) + Idioma.De(" más") : "");
                f.Culpable = Idioma.De("Estaba bien el ") + f.Visto.Value.ToString(Idioma.De("d 'de' MMMM, HH:mm"), Idioma.Cultura) + ". "
                    + (s.Count == 0 ? Idioma.De("Después no consta ninguna actualización: pudo ser otro programa o tú.") : Idioma.De("Después se instaló ") + string.Join(Idioma.De(" y "), s.Take(2).Select(x => x.Titulo)) + ".");
            }
            Buscar<TextBlock>("UTitulo").Text = l.Count == 0 ? Idioma.De("Windows Update no ha deshecho nada") : l.Count == 1 ? Idioma.De("1 ajuste se deshizo") : l.Count + Idioma.De(" ajustes se deshicieron");
            Buscar<TextBlock>("UTexto").Text = (cambioWindows == null ? "" : cambioWindows + " ") + (l.Count == 0
                ? Idioma.De("Cuando una actualización cambie algo que aplicaste, aparecerá aquí con el valor exacto.")
                : Idioma.De("Los tenías aplicados y han vuelto a cambiar. Revisa cada uno o recupéralos todos."));
            Buscar<TextBlock>("UIcono").Text = l.Count == 0 ? "\uE73E" : "\uE7BA";
            Buscar<TextBlock>("UIcono").SetResourceReference(TextBlock.ForegroundProperty, l.Count == 0 ? "Seguro" : "Moderado");
            var b = Buscar<Button>("UAplicar");
            b.Visibility = l.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            b.Content = l.Count == 1 ? Idioma.De("Recuperarlo") : Idioma.De("Recuperar los ") + l.Count;
            Buscar<ItemsControl>("ListaCambios").ItemsSource = l;
            int fallos = historial.Count(x => !x.Bien);
            Buscar<TextBlock>("UResumen").Text = errorHistorial != null ? Idioma.De("Windows no dejó leer el historial: ") + errorHistorial : !historialLeido ? Idioma.De("Leyendo el historial…") : historial.Count == 0 ? Idioma.De("El historial de Windows está vacío") : historial.Count + Idioma.De(" actualizaciones, ") + (fallos == 0 ? Idioma.De("ninguna pendiente por fallo") : fallos == 1 ? Idioma.De("1 no se llegó a instalar") : fallos + Idioma.De(" no se llegaron a instalar"));
            var lu = Buscar<ItemsControl>("ListaUpdate");
            if (historial != historialPuesto) { historialPuesto = historial; Tandas.Poner(lu, historial); }
            Buscar<TextBlock>("HUpdateTexto").Text = l.Count == 0 ? Idioma.De("Todo en su sitio") : l.Count == 1 ? Idioma.De("Deshizo 1 ajuste") : Idioma.De("Se deshicieron ") + l.Count;
            Buscar<TextBlock>("HUpdateTexto").SetResourceReference(TextBlock.ForegroundProperty, l.Count == 0 ? "Texto" : "Moderado");
        }

        /// <summary>Lo que tarda en leerse llega después de mostrar la ventana.</summary>
        public async Task Completar()
        {
            string grafica = Idioma.De("Gráfica de ejemplo");
            if (demo)
            {
                var hoy = DateTime.Today;
                historial = new List<Actualizacion>
                {
                    new Actualizacion { Titulo = Idioma.De("Actualización de seguridad de ejemplo (KB0000001) (26300.1100)"), Fecha = hoy.AddDays(-2).AddHours(13), Resultado = 2, Fallos = 1 },
                    new Actualizacion { Titulo = Idioma.De("Controlador de ejemplo"), Fecha = hoy.AddDays(-9).AddHours(10), Resultado = 4, Error = unchecked((int)0x80240034) }
                };
                requisitos = new List<Requisito> { new Requisito { Nombre = "TPM 2.0", Bien = true }, new Requisito { Nombre = Idioma.De("Integridad de memoria (HVCI)"), Bien = true } };
            }
            else
            {
                var g = Task.Run(() => Equipo.LeerGrafica());
                var v = Task.Run(() => Vanguard.Leer());
                var h = Task.Run(() => WindowsUpdate.Leer());
                grafica = await g;
                requisitos = await v;
                try { historial = await h; }
                catch (Exception e) { errorHistorial = e.Message; }
            }
            int a = programasArranque = demo ? 1 : await Task.Run(() => arranque.Leer().Count(x => x.Activo));
            historialLeido = true;
            await Rueda.Quieta();
            MostrarDatos(grafica);
            MostrarVanguard();
            MostrarUpdate();
            Buscar<Button>("HArranque").Content = Idioma.De("Ver arranque") + " (" + a + ")";
            MostrarPasos();
        }

        void MostrarDatos(string grafica)
        {
            Buscar<TextBlock>("VCpuNombre").Text = equipo.Procesador;
            MostrarDisco();
            Buscar<ItemsControl>("Datos").ItemsSource = new Dictionary<string, string>
            {
                { Idioma.De("Tarjeta gráfica"), grafica },
                { Idioma.De("Memoria"), Math.Ceiling(equipo.MemoriaGB) + " GB" }
            };
        }

        // ---- Modos y Vanguard ----

        /// <summary>El aspecto nuevo se abre como un círculo desde el control que se pulsó.</summary>
        void Ola(FrameworkElement origen, Action cambio)
        {
            var raiz = (FrameworkElement)ventana.Content;
            Velo.Cambiar(ventana, raiz, cambio, 620, default(Vector), origen.TranslatePoint(new Point(origen.ActualWidth / 2, origen.ActualHeight / 2), raiz));
        }

        void CambiarModo(bool j, FrameworkElement origen)
        {
            if (juego == j) return;
            juego = j;
            if (!demo) Registry.SetValue(Preferencias, "Modo", j ? "juego" : "recomendado");
            Ola(origen, () =>
            {
                foreach (var f in filas) { f.EnJuego = j; f.Bloquear(j && f.Ajuste.Vanguard); if (f.Ajuste.Juego) f.Refrescar(); }
                Tema(oscuro);
                MostrarInicio();
                MostrarUpdate();
            });
            var x = FrenarAlJugar(j);
        }

        void MostrarVanguard()
        {
            int mal = requisitos.Count(x => x.Bien == false);
            var t = Buscar<TextBlock>("HVanguardTexto");
            t.Text = mal == 0 ? Idioma.De("Listo para jugar") : mal == 1 ? Idioma.De("Falta 1 requisito") : Idioma.De("Faltan ") + mal + Idioma.De(" requisitos");
            t.SetResourceReference(TextBlock.ForegroundProperty, mal == 0 ? "Texto" : "Moderado");
        }

        async Task VerVanguard()
        {
            if (requisitos == null) return;
            bool falta = requisitos.Any(x => x.Bien == false);
            var t = new StringBuilder();
            t.AppendLine(demo || Vanguard.Instalado() ? Idioma.De("Vanguard está instalado. Riot puede pedir esto para dejarte jugar:") : Idioma.De("No tienes Vanguard. Si algún día juegas a Valorant o League of Legends, Riot puede pedirte esto:")).AppendLine();
            foreach (var x in requisitos) t.AppendLine((x.Bien == true ? "✓  " : x.Bien == false ? "✗  " : "?  ") + x.Nombre + (x.Bien == true ? Idioma.De(": activo") : x.Bien == false ? Idioma.De(": apagado. ") + x.Ayuda : Idioma.De(": Windows no lo dice")));
            t.AppendLine().Append(Idioma.De("SinixZero no toca el servicio de Vanguard en ningún modo. En modo Juego, además, bloquea los ajustes que apagan algo de esta lista."));
            if (await Preguntar(Idioma.De("Requisitos de Vanguard"), t.ToString(), falta ? Idioma.De("Abrir Seguridad de Windows") : Idioma.De("Entendido"), falta ? Idioma.De("Cerrar") : null, false) && falta) Abrir("windowsdefender://coreisolation");
        }

        // ---- Movimiento ----

        void MoverMenu()
        {
            var i = menu.SelectedIndex < 0 ? null : menu.ItemContainerGenerator.ContainerFromIndex(menu.SelectedIndex) as FrameworkElement;
            if (i == null || i.ActualHeight == 0) return;
            var m = Buscar<Border>("MenuMarca");
            m.Height = i.ActualHeight - 4;
            var t = (TranslateTransform)m.RenderTransform;
            double y = i.TranslatePoint(new Point(0, 2), (UIElement)m.Parent).Y;
            if (Animacion.Activa && m.Opacity > 0) t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(y, TimeSpan.FromMilliseconds(320)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 } });
            else t.Y = y;
            m.Opacity = 1;
        }

        public void Entrada()
        {
            MoverMenu();
            marca.Dibujarse();
            if (menu.SelectedIndex == 0) orbita.Girar();
        }

        // ---- Inicio ----

        /// <summary>Siempre se nota que se ha pulsado: o se ven las marcas, o se dice por qué no hay nada que marcar.</summary>
        async Task MarcarRecomendados()
        {
            var l = filas.Where(Falta).ToList();
            if (l.Count == 0)
            {
                int hechos = filas.Count(f => f.Conviene && f.Estado == Estado.Aplicado), no = filas.Count(f => f.Conviene && f.Estado == Estado.NoDisponible), frenados = filas.Count(f => f.Conviene && f.Bloqueado && f.Estado != Estado.Aplicado);
                var mas = filas.Where(f => f.SePuedeMarcar && f.Ajuste.Riesgo == Riesgo.Seguro).ToList();
                string t = Idioma.De("Tienes aplicados los ") + hechos + Idioma.De(" ajustes que recomiendo para tu equipo.")
                    + (no == 0 ? "" : no == 1 ? Idioma.De(" Otro más no existe en este Windows.") : Idioma.De(" Otros ") + no + Idioma.De(" no existen en este Windows."))
                    + (frenados == 0 ? "" : Idioma.De("\n\nEl modo Juego deja fuera ") + frenados + Idioma.De(" que Vanguard necesita."))
                    + (mas.Count == 0 ? "" : Idioma.De("\n\nQuedan ") + (mas.Count == 1 ? Idioma.De("1 ajuste seguro") : mas.Count + Idioma.De(" ajustes seguros")) + Idioma.De(" más. No los recomiendo a todo el mundo porque dependen de tus gustos. ¿Los marco para que los revises?"));
                if (!await Preguntar(Idioma.De("Ya tienes todo lo recomendado"), t, mas.Count == 0 ? Idioma.De("Entendido") : Idioma.De("Marcar ") + (mas.Count == 1 ? Idioma.De("ese ajuste") : Idioma.De("los ") + mas.Count), mas.Count == 0 ? null : Idioma.De("Cerrar"), false) || mas.Count == 0) return;
                l = mas;
            }
            foreach (var f in l) f.Marcado = true;
            // Con un filtro puesto, las marcas podrían quedar fuera de la vista.
            if (l.Any(f => !f.Vista))
            {
                buscar.Text = "";
                Buscar<RadioButton>("FTodos").IsChecked = true;
                categorias.SelectedItem = categorias.Items.Cast<Categoria>().First(c => c.Nombre == Todas);
            }
        }

        static bool Falta(Fila f) { return f.Conviene && f.SePuedeMarcar; }

        void CrearPerfiles()
        {
            var privados = new[] { "Telemetría", "Copilot e IA", "Microsoft Edge", "Anuncios y avisos" };
            perfiles = new List<Perfil>
            {
                new Perfil { Nombre = Idioma.De("Privacidad total"), Icono = "\uE72E", Nota = Idioma.De("Todo contra telemetría, IA y anuncios. Incluye moderados."), Incluye = f => privados.Contains(f.Ajuste.Categoria) && f.Ajuste.Riesgo != Riesgo.Inseguro },
                new Perfil { Nombre = Idioma.De("Todo lo seguro"), Icono = "\uEA18", Nota = Idioma.De("Cada ajuste seguro, también los de apariencia y gustos."), Incluye = f => f.Ajuste.Riesgo == Riesgo.Seguro }
            };
        }

        void ElegirPerfil(Perfil p)
        {
            if (p == null) return;
            foreach (var f in filas) f.Marcado = f.SePuedeMarcar && p.Incluye(f);
            IrACategoria(Todas);
        }

        void IrACategoria(string nombre)
        {
            categorias.SelectedItem = categorias.Items.Cast<Categoria>().First(c => c.Nombre == nombre);
            menu.SelectedIndex = 1;
        }

        void MostrarInicio()
        {
            var utiles = filas.Where(f => f.Conviene && f.Estado != Estado.NoDisponible).ToList();
            quedan = utiles.Count(Falta);
            Buscar<TextBlock>("HTitulo").Text = quedan == 0 ? Idioma.De("Cero. Tu Windows está limpio.") : quedan == 1 ? Idioma.De("Te queda 1 cosa para llegar a cero") : Idioma.De("Te quedan ") + quedan + Idioma.De(" cosas para llegar a cero");
            Buscar<TextBlock>("HTexto").Text = quedan == 0
                ? Idioma.De("Ya tienes aplicado todo lo que recomiendo para tu equipo. Vuelve a abrir SinixZero después de una actualización grande de Windows.")
                : Idioma.De("Son avisos, anuncios, envío de datos y servicios que Windows tiene activos sin que los necesites. Todos son ajustes seguros, elegidos para tu equipo.");
            Buscar<TextBlock>("Nota").Text = juego ? ajustesRam != null && ajustesRam.Frenar && ajustesRam.SegundoPlano ? Idioma.De("Modo Juego: el fondo se frena mientras juegas") : Idioma.De("Modo Juego: Vanguard queda protegido") : Idioma.De("Modo Recomendado");
            Buscar<Button>("ACero").Content = quedan == 0 ? Idioma.De("Ver más ajustes") : admin ? Idioma.De("Dejarlo en cero") : Idioma.De("Dejarlo en cero como administrador");
            Buscar<Button>("Recomendados").Content = quedan == 0 ? Idioma.De("Recomendados: todo aplicado") : Idioma.De("Marcar recomendados (") + quedan + ")";
            Buscar<Button>("VerRecomendados").Visibility = quedan == 0 ? Visibility.Collapsed : Visibility.Visible;
            cero.Piezas = utiles.Count;
            marca.Cerrar(utiles.Count == 0 ? 0 : quedan / (double)utiles.Count);
            MostrarVuelta();
            cero.Tag = utiles.Count == 0 ? 1.0 : 1 - quedan / (double)utiles.Count;
            Celebrar();

            foreach (var p in perfiles) p.Cuenta = filas.Count(f => f.SePuedeMarcar && p.Incluye(f));
            Buscar<ItemsControl>("Perfiles").ItemsSource = perfiles.ToList();
            Buscar<ItemsControl>("Partes").ItemsSource = utiles.GroupBy(f => f.Ajuste.Categoria)
                .Select(g => new Parte { Nombre = g.Key, Total = g.Count(), Hechos = g.Count(f => !Falta(f)) }).ToList();
        }

        /// <summary>Actualiza el cero solo cuando se está viendo: ni en otra página ni detrás de un aviso.</summary>
        void Celebrar()
        {
            if (menu.SelectedIndex != 0 || capa.Visibility == Visibility.Visible) return;
            Animacion.Contar(Buscar<TextBlock>("Quedan"), quedaban, quedan, x => Math.Round(x).ToString());
            if (quedan < quedaban) cero.Celebrar();
            quedaban = quedan;
            Animar();
        }

        void Animar()
        {
            double hasta = (double)(cero.Tag ?? 0.0);
            if (!Animacion.Activa) { cero.Hecho = hasta; return; }
            cero.BeginAnimation(Cero.HechoProperty, new DoubleAnimation(cero.Hecho, hasta, TimeSpan.FromMilliseconds(1100)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }

        // ---- Arranque, limpieza y reparación ----

        async Task LeerArranque()
        {
            var l = demo ? new[] { Idioma.De("Chat de ejemplo"), Idioma.De("Música de ejemplo"), Idioma.De("Tienda de juegos de ejemplo"), Idioma.De("Nube de ejemplo") }.Select((n, k) => new Inicio { Nombre = n, Orden = Idioma.De(@"C:\Ejemplo\") + n.Split(' ')[0] + ".exe", Origen = Idioma.De("Tu usuario"), Activo = k < 1 }).ToList() : await Task.Run(() => arranque.Leer());
            // Si no ha cambiado nada, las filas ya están hechas.
            var lista = Buscar<ItemsControl>("ListaArranque");
            Func<IEnumerable<Inicio>, string> firma = x => string.Join("|", x.Select(i => i.Clave + i.Valor + i.Orden + i.Activo));
            var antes = lista.ItemsSource as List<Inicio>;
            if (antes == null || firma(antes) != firma(l)) lista.ItemsSource = l;
            else l = antes;
            ContarArranque(l);
            Buscar<TextBlock>("SinArranque").Visibility = l.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        void ContarArranque(List<Inicio> l)
        {
            l = l ?? (List<Inicio>)Buscar<ItemsControl>("ListaArranque").ItemsSource;
            int si = l.Count(x => x.Activo);
            Buscar<TextBlock>("ICuenta").Text = si.ToString();
            Buscar<TextBlock>("ITitulo").Text = si == 0 ? Idioma.De("Nada se abre con Windows") : si == 1 ? Idioma.De("1 programa se abre con Windows") : si + Idioma.De(" programas se abren con Windows");
            double hasta = l.Count == 0 ? 1 : 1 - si / (double)l.Count;     // se cierra cuando nada arranca solo
            ceroArranque.Piezas = l.Count;
            if (Animacion.Activa) ceroArranque.BeginAnimation(Cero.HechoProperty, new DoubleAnimation(hasta, TimeSpan.FromMilliseconds(600)) { EasingFunction = Animacion.Suave });
            else ceroArranque.Hecho = hasta;
        }

        async void CambiarArranque(object o, RoutedEventArgs e)
        {
            var b = e.OriginalSource as System.Windows.Controls.Primitives.ToggleButton;
            var i = b == null ? null : b.DataContext as Inicio;
            if (i == null) return;
            bool quiere = !i.Activo;
            b.IsChecked = i.Activo;
            if (demo) { i.Activo = quiere; b.IsChecked = quiere; ContarArranque(null); return; }
            if (juego && !quiere && i.Orden != null && i.Orden.IndexOf("Riot Vanguard", StringComparison.OrdinalIgnoreCase) >= 0
                && !await Preguntar(Idioma.De("¿Apagar Vanguard al inicio?"), Idioma.De("Es el icono de Vanguard. Riot puede pedirte que reinicies antes de jugar."), Idioma.De("Apagar"), Idioma.De("Cancelar"), false)) return;
            if (i.PideAdmin && !admin)
            {
                if (await Preguntar(Idioma.De("Hace falta permiso"), Idioma.De("«") + i.Nombre + Idioma.De("» se abre para todos los usuarios. SinixZero tiene que volver a abrirse como administrador para cambiarlo."), Idioma.De("Continuar"), Idioma.De("Cancelar"), false))
                    await PedirPermiso(new string[0]);
                return;
            }
            string error = null;
            try { arranque.Cambiar(i, quiere); b.IsChecked = i.Activo; ContarArranque(null); }
            catch (Exception x) { error = x.Message; }
            if (error != null) await Preguntar(Idioma.De("No se pudo cambiar"), error, Idioma.De("Entendido"), null, false);
        }

        void ConectarLimpieza()
        {
            Buscar<Grid>("LCero").Children.Add(giroLimpieza);
            Buscar<Grid>("AGiro").Children.Add(giroArchivos);
            Buscar<Button>("Vaciar").Click += async delegate { await Vaciar(); };
            Buscar<Button>("Analizar").Click += async delegate { await Medir(); };
            Buscar<Button>("HLimpiar").Click += async delegate { await LimpiarDesdeInicio(); };
            Buscar<Border>("LAviso").Visibility = admin ? Visibility.Collapsed : Visibility.Visible;
            Buscar<Button>("LAdmin").Click += async delegate { await PedirPermiso(new string[0]); };
            foreach (var x in residuos) Seguir(x);
            Buscar<Button>("LSeguro").Click += delegate { Marcar(x => x.Riesgo == Riesgo.Seguro || x.Marcado); };
            Buscar<Button>("LNada").Click += delegate { Marcar(x => false); };
            Buscar<ItemsControl>("ListaLimpieza").AddHandler(Button.ClickEvent, new RoutedEventHandler(VerArchivos));
            Buscar<ItemsControl>("ListaArchivos").AddHandler(Button.ClickEvent, new RoutedEventHandler(AbrirCarpeta));
            Buscar<ItemsControl>("ListaProgramas").AddHandler(Button.ClickEvent, new RoutedEventHandler(Desinstalar));

            var partes = Buscar<ListBox>("LPartes");
            partes.SelectionChanged += delegate
            {
                int i = partes.SelectedIndex;
                var vistas = new[] { "LRapida", "LArchivos", "LProgramas" }.Select(n => Buscar<FrameworkElement>(n)).ToArray();
                int v = i == 0 ? 0 : i == 3 ? 2 : 1;
                Velo.Cambiar(ventana, (FrameworkElement)vistas[0].Parent, () =>
                {
                    for (int k = 0; k < 3; k++) vistas[k].Visibility = k == v ? Visibility.Visible : Visibility.Collapsed;
                    if (v == 1) MostrarArchivos();
                    if (v == 2) { programas = null; MostrarProgramas(); }
                }, 200);
            };
            Buscar<TextBox>("PBuscar").TextChanged += delegate { MostrarProgramas(); };
            Buscar<Button>("ABuscar").Click += async delegate { await BuscarArchivos(); };
            Buscar<Button>("ABorrar").Click += async delegate { await BorrarArchivos(); };
            Buscar<Button>("ACopias").Click += delegate
            {
                foreach (var g in encontrados[2].GroupBy(x => x.Grupo)) { int n = 0; foreach (var x in g) x.Marcado = n++ > 0 && !x.EsDePrograma; }
            };
        }

        bool marcandoVarios;

        void Seguir(Residuo r) { r.PropertyChanged += (o, e) => { if (e.PropertyName == "Marcado" && !marcandoVarios) MostrarMarcado(); }; }

        void Marcar(Func<Residuo, bool> cual)
        {
            marcandoVarios = true;
            foreach (var x in residuos.Where(x => x.Bytes > 0)) x.Marcado = cual(x);
            marcandoVarios = false;
            MostrarMarcado();
        }

        /// <summary>Las cachés de otros programas cambian con lo que instalas: se buscan cada vez y se conserva lo que marcaste.</summary>
        void Juntar(List<Residuo> halladas)
        {
            var marcas = residuos.Where(x => x.Hallada).ToDictionary(x => x.Nombre, x => x.Marcado);
            residuos.RemoveAll(x => x.Hallada);
            foreach (var x in halladas.Where(x => x.Bytes >= 5L << 20))
            {
                bool m;
                if (marcas.TryGetValue(x.Nombre, out m)) x.Marcado = m;
                Seguir(x);
                residuos.Add(x);
            }
        }

        volatile bool sinPrisa;

        /// <summary>
        /// Medir de verdad ocupa el procesador varios segundos. Al abrir basta con lo último que se midió hoy;
        /// si no hay nada, se mide después y sin prisa. Al entrar en Limpieza se mide siempre.
        /// </summary>
        public async Task MedirAlAbrir()
        {
            if (demo || menu.SelectedIndex == Limpian) { await Medir(); return; }
            var t = (Registry.GetValue(Preferencias, "Sobra", null) as string ?? "").Split('|');
            DateTime d;
            long b;
            if (t.Length == 2 && DateTime.TryParseExact(t[0], "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d) && d.Date == DateTime.Today && long.TryParse(t[1], out b))
            {
                sobra = b;
                sobraSabida = true;
                Buscar<TextBlock>("HEspacio").Text = b == 0 ? Idioma.De("Nada que limpiar") : Residuo.Texto(b) + Idioma.De(" de sobra");
                MostrarPasos();
                return;
            }
            Buscar<TextBlock>("HEspacio").Text = Idioma.De("Calculando…");
            await Task.Delay(20000);
            if (medido || midiendo) return;
            sinPrisa = true;
            await Medir();
        }

        List<Residuo> MedirTodo()
        {
            var fijas = residuos.Where(x => !x.Hallada).ToList();
            // Por debajo de la ventana: analizar no puede quitarle el turno a lo que estás viendo.
            Action<Residuo> medir = x => SinPrisa(() => limpieza.Medir(x));
            int i = 0;
            for (; i < fijas.Count && sinPrisa; i++) medir(fijas[i]);
            var otras = Task.Run(() => { List<Residuo> l = null; SinPrisa(() => l = limpieza.Otras()); return l; });
            // Si entras en Limpieza, lo que falte va a toda velocidad.
            Parallel.ForEach(fijas.Skip(i), new ParallelOptions { MaxDegreeOfParallelism = 4 }, medir);
            Parallel.ForEach(otras.Result, new ParallelOptions { MaxDegreeOfParallelism = 4 }, medir);
            return otras.Result;
        }

        static void SinPrisa(Action hacer)
        {
            var t = System.Threading.Thread.CurrentThread;
            var p = t.Priority;
            t.Priority = System.Threading.ThreadPriority.BelowNormal;
            try { hacer(); }
            finally { t.Priority = p; }
        }

        readonly HashSet<int> preparadas = new HashSet<int>();

        /// <summary>
        /// Construye una página cuando el ratón llega a su nombre en el menú: al pulsar ya está hecha y no se traba.
        /// Construirlas todas al abrir ocupaba 12 MB aunque no entraras en ninguna.
        /// </summary>
        async void Preparar(int i)
        {
            if (i < 0 || i == menu.SelectedIndex || !preparadas.Add(i)) return;
            await ventana.Dispatcher.InvokeAsync(delegate { }, DispatcherPriority.Background);
            var x = paginas[i];
            if (x.Visibility != Visibility.Collapsed) return;
            x.Visibility = Visibility.Hidden;     // ocupa su sitio sin verse
            x.UpdateLayout();
            if (menu.SelectedIndex != i) x.Visibility = Visibility.Collapsed;
            if (i == Arrancan) await LeerArranque();
        }

        /// <summary>Devuelve a Windows lo que se usó para abrir o para algo que ya terminó. Lo que haga falta vuelve solo.</summary>
        public void Aligerar()
        {
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Ram.SoltarEsta();
        }

        public async Task AligerarAlAbrir()
        {
            await Task.Delay(1500);
            await ventana.Dispatcher.InvokeAsync(delegate { }, DispatcherPriority.ApplicationIdle);
            Aligerar();
        }

        public async Task Medir()
        {
            if (midiendo) { sinPrisa = false; giroLimpieza.Gira = true; return; }
            midiendo = true;
            var titulo = Buscar<TextBlock>("LTitulo");
            var nota = Buscar<TextBlock>("LNota");
            var lista = Buscar<ItemsControl>("ListaLimpieza");
            titulo.Tag = null;
            titulo.Text = Idioma.De("Buscando archivos sobrantes…");
            nota.Text = Idioma.De("Reviso Windows, navegadores, juegos y programas. Todavía no se borra nada.");
            Buscar<TextBlock>("HEspacio").Text = Idioma.De("Calculando…");
            Buscar<Button>("Vaciar").Visibility = Buscar<Button>("Analizar").Visibility = Buscar<Button>("LSeguro").Visibility = Buscar<Button>("LNada").Visibility = Visibility.Collapsed;
            Buscar<Grid>("LFranja").Children.Clear();
            Buscar<WrapPanel>("LLeyenda").Children.Clear();
            lista.ItemsSource = null;
            giroLimpieza.Gira = menu.SelectedIndex == Limpian;
            if (demo)
            {
                await Task.Delay(600);
                if (!medido) for (int i = 0; i < residuos.Count; i++) 
                {
                    if (residuos[i].Protege) residuos[i].Apartadas = new List<Apartada>
                    {
                        new Apartada { Ruta = Idioma.De(@"C:\Ejemplo\Temp\mi-proyecto"), Bytes = 1300L << 20, Motivo = Idioma.De("Parece un proyecto: contiene .git") },
                        new Apartada { Ruta = Idioma.De(@"C:\Ejemplo\Temp\dibujos"), Bytes = 420L << 20, Motivo = Idioma.De("Contiene 86 imágenes") }
                    };
                    residuos[i].Bytes = (i * 7 % 9 + 1) * 60L << 20;
                }
            }
            else Juntar(await Task.Run(() => MedirTodo()));
            sinPrisa = false;
            await Rueda.Quieta();
            giroLimpieza.Gira = false;

            var hay = residuos.Where(x => x.Bytes > 0).ToList();
            long total = hay.Sum(x => x.Bytes);
            Buscar<TextBlock>("HEspacio").Text = total == 0 ? Idioma.De("Nada que limpiar") : Residuo.Texto(total) + Idioma.De(" de sobra");
            sobra = total;
            sobraSabida = true;
            RefrescarDisco();
            if (!demo) Registry.SetValue(Preferencias, "Sobra", DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) + "|" + total);
            MostrarPasos();
            if (total == 0) titulo.Text = Idioma.De("No queda nada que limpiar");
            else Animacion.Contar(titulo, 0, total, x => Idioma.De("Puedes liberar hasta ") + Residuo.Texto((long)x));
            nota.Text = Idioma.De("Lo que borres aquí no se puede recuperar. Se saltan los archivos en uso y no se tocan tus documentos.") + (demo ? "" : Acumulado());
            Buscar<Button>("Analizar").Visibility = Visibility.Visible;
            var orden = residuos.Where(x => x.Bytes > 0 || x.TieneApartadas).GroupBy(x => x.Grupo).SelectMany(g => g.OrderByDescending(x => x.Bytes)).ToList();
            for (int i = 0; i < orden.Count; i++) orden[i].Cabecera = i == 0 || orden[i - 1].Grupo != orden[i].Grupo ? orden[i].Grupo : null;
            Tandas.Poner(lista, orden);
            DibujarFranja(hay, total);
            medido = true;
            midiendo = false;
            MostrarMarcado();
        }

        static string Acumulado()
        {
            long n;
            return long.TryParse(Convert.ToString(Registry.GetValue(Preferencias, "Liberado", "")), out n) && n > 0 ? Idioma.De(" Hasta hoy has liberado ") + Residuo.Texto(n) + "." : "";
        }

        void DibujarFranja(List<Residuo> hay, long total)
        {
            var franja = Buscar<Grid>("LFranja");
            var leyenda = Buscar<WrapPanel>("LLeyenda");
            franja.ColumnDefinitions.Clear();
            var tonos = new[] { 1.0, 1.0, 0.62, 0.62, 0.45 };
            int i = 0;
            foreach (var g in hay.GroupBy(x => x.Grupo).OrderByDescending(g => g.Sum(x => x.Bytes)))
            {
                double tono = tonos[Math.Min(i, tonos.Length - 1)];
                long suma = g.Sum(x => x.Bytes);
                franja.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(suma, total / 100.0), GridUnitType.Star) });
                var b = new Border { CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 3, 0), Opacity = tono, ToolTip = g.Key + ": " + Residuo.Texto(suma) };
                b.SetResourceReference(Border.BackgroundProperty, i % 2 == 0 ? "Acento" : "MarcaB");
                Grid.SetColumn(b, i);
                franja.Children.Add(b);

                var punto = new Border { Width = 11, Height = 11, CornerRadius = new CornerRadius(3), Opacity = tono, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
                punto.SetResourceReference(Border.BackgroundProperty, i % 2 == 0 ? "Acento" : "MarcaB");
                var fila = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 22, 4) };
                fila.Children.Add(punto);
                fila.Children.Add(new TextBlock { Text = g.Key + "  " + Residuo.Texto(suma) });
                leyenda.Children.Add(fila);
                i++;
            }
            if (!Animacion.Activa) return;
            var t = new ScaleTransform(0, 1);
            franja.RenderTransform = t;
            t.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(800)) { EasingFunction = Animacion.Suave });
        }

        void MostrarMarcado()
        {
            if (midiendo) return;
            long total = residuos.Sum(x => x.Bytes), m = residuos.Where(x => x.Marcado).Sum(x => x.Bytes);
            var b = Buscar<Button>("Vaciar");
            b.Visibility = total > 0 ? Visibility.Visible : Visibility.Collapsed;
            Buscar<Button>("LSeguro").Visibility = residuos.Any(x => x.Bytes > 0 && !x.Marcado && x.Riesgo == Riesgo.Seguro) ? Visibility.Visible : Visibility.Collapsed;
            Buscar<Button>("LNada").Visibility = m > 0 ? Visibility.Visible : Visibility.Collapsed;
            b.IsEnabled = m > 0;
            b.Content = m > 0 ? Idioma.De("Liberar ") + Residuo.Texto(m) + (m < total ? Idioma.De(" de ") + Residuo.Texto(total) : "") : Idioma.De("Marca algo para limpiar");
            double parte = total == 0 ? 1 : m / (double)total;
            if (Animacion.Activa) giroLimpieza.BeginAnimation(Cero.HechoProperty, new DoubleAnimation(parte, TimeSpan.FromMilliseconds(400)) { EasingFunction = Animacion.Suave });
            else giroLimpieza.Hecho = parte;
        }

        async void VerArchivos(object o, RoutedEventArgs e)
        {
            var b = e.OriginalSource as Button;
            var x = b == null ? null : b.DataContext as Residuo;
            if (x == null) return;
            if ("apartadas".Equals(b.Tag)) { await VerApartadas(x); return; }
            b.IsEnabled = false;
            var l = demo ? new List<Archivo> { new Archivo { Ruta = Idioma.De(@"C:\Ejemplo\archivo.tmp"), Bytes = x.Bytes } } : await Task.Run(() => limpieza.Mayores(x, 60));
            b.IsEnabled = true;
            if (!contenido.IsEnabled) return;     // mientras tanto has empezado otra cosa
            await Preguntar(x.Nombre + Idioma.De(": los archivos más grandes"), l.Count == 0 ? Idioma.De("Ya no hay archivos.") : string.Join("\n\n", l.Select(a => a.Tamano + "\n" + a.Ruta)), Idioma.De("Entendido"), null, false);
        }

        async Task VerApartadas(Residuo x)
        {
            const int Caben = 60;
            var t = string.Join("\n\n", x.Apartadas.Take(Caben).Select(a => Residuo.Texto(a.Bytes) + "   " + a.Motivo + "\n" + a.Ruta));
            if (x.Apartadas.Count > Caben) t += Idioma.De("\n\nY ") + (x.Apartadas.Count - Caben) + Idioma.De(" más pequeñas.");
            if (!await Preguntar(Idioma.De("Lo que no se borra"), Idioma.De("Revísalo tú: si algo ya no te sirve, bórralo desde el Explorador.\n\n") + t, Idioma.De("Abrir la carpeta"), Idioma.De("Cerrar"), false) || demo) return;
            System.Diagnostics.Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + Path.GetDirectoryName(x.Apartadas[0].Ruta) + "\"");
        }

        /// <summary>El botón de Inicio dice «Limpiar»: no basta con llevarte a la página.</summary>
        async Task LimpiarDesdeInicio()
        {
            menu.SelectedIndex = Limpian;
            Buscar<ListBox>("LPartes").SelectedIndex = 0;
            do await Task.Delay(200); while (midiendo && menu.SelectedIndex == Limpian);
            if (menu.SelectedIndex == Limpian && medido && respuesta == null && !ocupado && residuos.Any(x => x.Marcado && x.Bytes > 0)) await Vaciar();
        }

        async Task Vaciar()
        {
            // La papelera puede haber crecido desde que se midió: se pregunta con lo que hay ahora.
            foreach (var p in residuos.Where(x => x.Papelera && x.Marcado && !demo).ToList()) await Task.Run(() => limpieza.Medir(p));
            var m = residuos.Where(x => x.Marcado && x.Bytes > 0).ToList();
            var abiertos = demo ? new List<Residuo>() : m.Where(x => Limpieza.Abierto(x) != null).ToList();
            var cerrables = abiertos.Where(x => x.Cierra.Length > 0).ToList();
            if (cerrables.Count > 0)
            {
                string nombres = string.Join(", ", cerrables.Select(x => x.Nombre + " (" + x.Tamano + ")"));
                if (await Preguntar(cerrables.Count == 1 ? Idioma.De("Hay un programa abierto") : Idioma.De("Hay ") + cerrables.Count + Idioma.De(" programas abiertos"),
                    Idioma.De("Mientras están abiertos, su caché no se puede borrar:\n\n") + nombres + Idioma.De("\n\nPuedo pedirles que se cierren, como si pulsaras la X. Guarda antes lo que tengas a medias."), Idioma.De("Cerrarlos y limpiar"), Idioma.De("Saltarlos"), false))
                {
                    for (int i = 0; i < cerrables.Count; i++)
                    {
                        var x = cerrables[i];
                        Progreso(Idioma.De("Cerrando programas"), x.Nombre, i, cerrables.Count);
                        if (await Task.Run(() => Limpieza.Cerrar(x))) abiertos.Remove(x);
                    }
                    ocupado = false;
                }
            }
            var t = new StringBuilder();
            m = m.Except(abiertos).ToList();
            string saltados = abiertos.Count == 0 ? "" : Idioma.De("Siguen abiertos y no se limpian: ") + string.Join(", ", abiertos.Select(x => x.Nombre)) + ".";
            if (m.Count == 0) { await Preguntar(Idioma.De("No queda nada que pueda limpiar ahora"), saltados + Idioma.De("\n\nCiérralos del todo, también junto al reloj, y vuelve a pulsar. O marca otra cosa: abajo tienes lo que no está marcado."), Idioma.De("Entendido"), null, false); await Medir(); return; }
            foreach (var x in m.OrderByDescending(x => x.Riesgo).ThenByDescending(x => x.Bytes))
                t.AppendLine("  •  " + x.Nombre + ": " + x.Tamano + (x.Riesgo == Riesgo.Seguro ? "" : "\n      " + x.Nota));
            if (saltados != "") t.AppendLine().AppendLine(saltados);
            t.AppendLine().Append(Idioma.De("Estos archivos no se pueden recuperar."));
            if (!await Preguntar(Idioma.De("¿Borrar ") + Residuo.Texto(m.Sum(x => x.Bytes)) + "?", t.ToString(), Idioma.De("Borrar"), Idioma.De("Cancelar"), false)) { await Medir(); return; }
            long libre = 0;
            var cuenta = new List<KeyValuePair<Residuo, long>>();
            var errores = new List<string>();
            for (int i = 0; i < m.Count; i++)
            {
                var x = m[i];
                Progreso(Idioma.De("Limpiando"), x.Nombre, i, m.Count);
                long n = 0;
                if (demo) { n = x.Bytes; x.Bytes = 0; await Task.Delay(40); }
                else
                {
                    try { n = await Task.Run(() => limpieza.Limpiar(x)); }
                    catch (Exception e) { errores.Add(x.Nombre + ": " + e.Message); }
                }
                libre += n;
                cuenta.Add(new KeyValuePair<Residuo, long>(x, n));
            }
            ocupado = false;
            if (!demo)
            {
                long antes;
                long.TryParse(Convert.ToString(Registry.GetValue(Preferencias, "Liberado", "")), out antes);
                Registry.SetValue(Preferencias, "Liberado", (antes + libre).ToString());
            }
            t = new StringBuilder();
            foreach (var x in cuenta.Where(x => x.Value > 0).OrderByDescending(x => x.Value)) t.AppendLine("  ✓  " + x.Key.Nombre + ": " + Residuo.Texto(x.Value));
            long quedan = cuenta.Sum(x => x.Key.Saltados);
            if (quedan > 0) t.AppendLine().AppendLine(Idioma.De("No se pudieron borrar ") + Residuo.Texto(quedan) + Idioma.De(" porque algún programa los tiene en uso: ") + string.Join(", ", cuenta.Where(x => x.Key.Saltados > 0).Select(x => x.Key.Nombre)) + ".");
            if (saltados != "") t.AppendLine().AppendLine(saltados);
            if (errores.Count > 0) t.AppendLine().AppendLine(string.Join("\n", errores));
            if (t.Length == 0) t.Append(Idioma.De("Ya no quedaba nada que borrar en lo que marcaste."));
            await Preguntar(libre == 0 ? Idioma.De("No se pudo borrar nada") : Idioma.De("Has liberado ") + Residuo.Texto(libre), t.ToString().Trim(), Idioma.De("Entendido"), null, false);
            await Medir();
            giroLimpieza.Celebrar();
        }

        // Archivos grandes (1) y duplicados (2) comparten pantalla.

        int Modo { get { return Buscar<ListBox>("LPartes").SelectedIndex; } }

        void MostrarArchivos()
        {
            int m = Modo;
            if (m != 1 && m != 2) return;
            var l = encontrados[m];
            bool busca = buscando == m;
            Buscar<TextBlock>("ATitulo").Text = busca ? Idioma.De("Buscando…")
                : l == null ? (m == 1 ? Idioma.De("Encuentra lo que más ocupa") : Idioma.De("Encuentra archivos repetidos"))
                : l.Count == 0 ? (m == 1 ? Idioma.De("No hay archivos de más de 100 MB") : Idioma.De("No hay duplicados"))
                : m == 1 ? l.Count + Idioma.De(" archivos ocupan ") + Residuo.Texto(l.Sum(x => x.Bytes))
                : Idioma.De("Las copias ocupan ") + Residuo.Texto(l.GroupBy(x => x.Grupo).Sum(g => g.Skip(1).Sum(x => x.Bytes)));
            Buscar<TextBlock>("ANota").Text = m == 1
                ? Idioma.De("Archivos tuyos de más de 100 MB. Lo que borres va a la papelera.")
                : Idioma.De("Archivos tuyos de más de 1 MB con el mismo contenido, aunque cambie el nombre. Lo que borres va a la papelera.");
            var buscar = Buscar<Button>("ABuscar");
            buscar.Content = busca ? Idioma.De("Detener") : l == null ? Idioma.De("Buscar") : Idioma.De("Buscar otra vez");
            buscar.IsEnabled = buscando == 0 || busca;
            Buscar<Button>("ACopias").Visibility = m == 2 && l != null && l.Count > 0 && !busca ? Visibility.Visible : Visibility.Collapsed;
            if (Animacion.Activa) giroArchivos.BeginAnimation(Cero.HechoProperty, new DoubleAnimation(l == null || busca ? 0 : 1, TimeSpan.FromMilliseconds(600)) { EasingFunction = Animacion.Suave });
            else giroArchivos.Hecho = l == null || busca ? 0 : 1;
            Buscar<System.Windows.Controls.Primitives.UniformGrid>("APistas").Visibility = l == null || busca ? Visibility.Visible : Visibility.Collapsed;
            Buscar<TextBlock>("AMira").Text = m == 1 ? Idioma.De("Archivos de más de 100 MB en tus carpetas: vídeos, copias, instaladores y juegos descargados a mano.") : Idioma.De("Archivos de más de 1 MB con el mismo contenido, byte a byte. El nombre y la fecha dan igual.");
            Buscar<TextBlock>("ANoToca").Text = m == 1 ? Idioma.De("Carpetas de programas, enlaces y lo que solo está en la nube.") : Idioma.De("Programas, enlaces y lo que solo está en la nube. Nunca deja un archivo sin ninguna copia.");
            var filasVisibles = busca || l == null ? new List<Archivo>() : l.ToList();
            for (int i = 0; i < filasVisibles.Count; i++) filasVisibles[i].Cabecera = i == 0 || filasVisibles[i - 1].Grupo != filasVisibles[i].Grupo ? filasVisibles[i].Grupo : null;
            Tandas.Poner(Buscar<ItemsControl>("ListaArchivos"), filasVisibles);
            MostrarBorrar();
        }

        void MostrarBorrar()
        {
            var l = Modo == 1 || Modo == 2 ? encontrados[Modo] : null;
            var b = Buscar<Button>("ABorrar");
            var m = l == null ? new List<Archivo>() : l.Where(x => x.Marcado).ToList();
            b.Visibility = m.Count > 0 && buscando != Modo ? Visibility.Visible : Visibility.Collapsed;
            b.Content = Idioma.De("A la papelera: ") + Residuo.Texto(m.Sum(x => x.Bytes));
        }

        async Task BuscarArchivos()
        {
            if (buscando != 0) { busqueda.Cancel(); return; }
            int m = Modo;
            buscando = m;
            giroArchivos.Gira = true;
            busqueda = new CancellationTokenSource();
            MostrarArchivos();
            var parar = busqueda.Token;
            var reloj = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            reloj.Tick += delegate { if (Modo == buscando) Buscar<TextBlock>("ANota").Text = limpieza.Avance; };
            reloj.Start();
            string error = null;
            try
            {
                List<Archivo> l;
                if (demo)
                {
                    await Task.Delay(500);
                    l = Enumerable.Range(1, 3).Select(i => new Archivo { Ruta = Idioma.De(@"C:\Ejemplo\video ") + i + ".mp4", Bytes = 400L << 20, Fecha = DateTime.Today.AddDays(-40 * i), Grupo = m == 2 ? Idioma.De("3 copias de video 1.mp4, 400 MB cada una") : null }).ToList();
                }
                else l = await Task.Run(() => m == 1 ? limpieza.Grandes(parar) : limpieza.Duplicados(1 << 20, parar));
                foreach (var x in l) x.PropertyChanged += delegate { MostrarBorrar(); };
                encontrados[m] = l;
            }
            catch (OperationCanceledException) { }
            catch (Exception e) { error = e.Message; }
            reloj.Stop();
            giroArchivos.Gira = false;
            buscando = 0;
            MostrarArchivos();
            if (error != null) await Preguntar(Idioma.De("No se pudo terminar la búsqueda"), error, Idioma.De("Entendido"), null, false);
        }

        async Task BorrarArchivos()
        {
            int modo = Modo;
            var m = encontrados[modo].Where(x => x.Marcado).ToList();
            if (demo ? modo == 2 && encontrados[2].All(x => x.Marcado) : Limpieza.BorraTodas(encontrados[modo]))
            {
                await Preguntar(Idioma.De("Deja al menos una copia"), Idioma.De("De algún archivo no quedaría ninguna copia igual: las has marcado todas o la que dejas ha cambiado. Desmarca una o busca otra vez."), Idioma.De("Entendido"), null, false);
                return;
            }
            if (!await Preguntar(m.Count == 1 ? Idioma.De("¿Enviar este archivo a la papelera?") : Idioma.De("¿Enviar ") + m.Count + Idioma.De(" archivos a la papelera?"), string.Join("\n", m.Take(40).Select(x => x.Ruta)) + (m.Count > 40 ? Idioma.De("\n… y ") + (m.Count - 40) + Idioma.De(" más") : "") + Idioma.De("\n\nPodrás recuperarlos desde la papelera. El espacio se libera al vaciarla."), Idioma.De("Enviar a la papelera"), Idioma.De("Cancelar"), false)) return;
            // Ha podido pasar un rato con la pregunta abierta.
            if (!demo && modo == 2 && Limpieza.BorraTodas(encontrados[2])) { await Preguntar(Idioma.De("La copia que ibas a conservar ha cambiado"), Idioma.De("No se ha borrado nada. Busca otra vez para comparar los archivos como están ahora."), Idioma.De("Entendido"), null, false); return; }
            var h = new WindowInteropHelper(ventana).Handle;
            int fallos = 0;
            foreach (var x in m)
            {
                if (demo || (modo != 2 || x.Intacto) && Limpieza.ALaPapelera(h, x.Ruta)) encontrados[modo].Remove(x);
                else fallos++;
            }
            if (modo == 2) encontrados[2] = encontrados[2].GroupBy(x => x.Grupo).Where(g => g.Count() > 1).SelectMany(g => g).ToList();
            MostrarArchivos();
            if (fallos > 0) await Preguntar(Idioma.De("Algunos archivos siguen ahí"), fallos + (fallos == 1 ? Idioma.De(" archivo no se pudo borrar") : Idioma.De(" archivos no se pudieron borrar")) + Idioma.De(". Puede estar en uso o protegido, haber cambiado desde la búsqueda, tener una ruta demasiado larga o que lo cancelaras."), Idioma.De("Entendido"), null, false);
        }

        void AbrirCarpeta(object o, RoutedEventArgs e)
        {
            var b = e.OriginalSource as Button;
            var x = b == null ? null : b.DataContext as Archivo;
            if (x == null || demo) return;
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "/select,\"" + x.Ruta + "\"") { UseShellExecute = false });
        }

        void MostrarProgramas()
        {
            if (programas == null) programas = demo ? new List<Instalado> { new Instalado { Nombre = Idioma.De("Programa de ejemplo"), Detalle = Idioma.De("Empresa de ejemplo, 1.0"), Bytes = 900L << 20 } } : Instalado.Leer(sid);
            string t = Simple(Buscar<TextBox>("PBuscar").Text.Trim());
            Buscar<TextBlock>("PPista").Visibility = t == "" ? Visibility.Visible : Visibility.Collapsed;
            Buscar<TextBlock>("PTitulo").Text = programas.Count == 1 ? Idioma.De("1 programa instalado") : programas.Count + Idioma.De(" programas instalados");
            Tandas.Poner(Buscar<ItemsControl>("ListaProgramas"), programas.Where(p => Simple(p.Nombre + " " + p.Detalle).Contains(t)).ToList());
        }

        async void Desinstalar(object o, RoutedEventArgs e)
        {
            var p = ((FrameworkElement)e.OriginalSource).DataContext as Instalado;
            if (p == null) return;
            if (!await Preguntar(Idioma.De("¿Desinstalar ") + p.Nombre + "?", Idioma.De("Se abrirá su desinstalador. Sigue sus pasos y después vuelve a esta lista.") + (demo ? "" : "\n\n" + p.Orden), Idioma.De("Continuar"), Idioma.De("Cancelar"), false) || demo) return;
            string error = null;
            try { p.Desinstalar(); }
            catch (Win32Exception x) { error = x.Message; }
            if (error != null) await Preguntar(Idioma.De("No se pudo abrir el desinstalador"), error, Idioma.De("Entendido"), null, false);
        }

        async void Reparar(object o, RoutedEventArgs e)
        {
            var r = ((FrameworkElement)e.OriginalSource).DataContext as Reparacion;
            if (r == null) return;
            if (demo) { await Preguntar(Idioma.De("Solo es una demostración"), Idioma.De("Aquí se abriría «") + r.Nombre + Idioma.De("» en su propia ventana. Para usarlo, abre SinixZero sin la demo."), Idioma.De("Entendido"), null, false); return; }
            if (!admin) { await PedirPermiso(new string[0]); return; }
            if (await Preguntar(Idioma.De("¿") + r.Nombre + "?", r.Nota, Idioma.De("Iniciar"), Idioma.De("Cancelar"), false)) r.Abrir();
        }

        void Filtrar()
        {
            var c = categorias.SelectedItem as Categoria;
            if (c == null) return;
            string t = Simple(buscar.Text.Trim());
            Riesgo? r = fSeguro.IsChecked == true ? Riesgo.Seguro : fModerado.IsChecked == true ? Riesgo.Moderado
                      : fInseguro.IsChecked == true ? Riesgo.Inseguro : (Riesgo?)null;
            var v = filas.Where(f => (c.Nombre == Todas || f.Ajuste.Categoria == c.Nombre)
                && (r == null || f.Ajuste.Riesgo == r)
                && (t == "" || f.Busca.Contains(t))).ToList();
            Ver(v);
            vacio.Visibility = v.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            pista.Visibility = buscar.Text == "" ? Visibility.Visible : Visibility.Collapsed;
            tituloCategoria.Text = c.Nombre == Todas ? Idioma.De("Ajustes") : c.Rotulo;
            var rodillo = lista.Template == null ? null : lista.Template.FindName("Rodillo", lista) as ScrollViewer;
            if (rodillo != null) rodillo.ScrollToTop();
        }

        int tanda;

        /// <summary>Las tarjetas ya hechas salen de golpe. Las nuevas, las primeras ahora y el resto cuando la ventana está libre.</summary>
        void Ver(List<Fila> v)
        {
            if (lista.ItemsSource == null) lista.ItemsSource = filas;
            int esta = ++tanda, i = 0;
            var si = new HashSet<Fila>(v);
            foreach (var f in filas) if (!si.Contains(f)) f.Vista = false;
            Action<int> poner = nuevas =>
            {
                for (; i < v.Count; i++)
                {
                    if (!v[i].Hecha && nuevas-- == 0) break;
                    v[i].Vista = true;
                }
                ((Filtrable)lista).Cambio();
            };
            poner(9);
            Action mas = null;
            mas = () =>
            {
                if (esta != tanda) return;     // ya hay otro filtro
                poner(Rueda.Moviendo ? 1 : 3);
                if (i < v.Count) Tandas.AlVerse(lista, mas);
            };
            if (i < v.Count) Tandas.AlVerse(lista, mas);
        }

        /// <summary>Minúsculas y sin tildes, para que «telemetria» encuentre «telemetría».</summary>
        internal static string Simple(string s)
        {
            return new string(s.ToLowerInvariant().Normalize(NormalizationForm.FormD)
                .Where(ch => char.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray());
        }

        void MostrarResumen()
        {
            var m = filas.Where(f => f.Marcado).ToList();
            string cuantos = m.Count == 1 ? Idioma.De("1 ajuste") : m.Count + Idioma.De(" ajustes");
            aplicar.IsEnabled = m.Count > 0;
            aplicar.Content = m.Count == 0 ? Idioma.De("Aplicar") : admin ? Idioma.De("Aplicar ") + cuantos : Idioma.De("Continuar como administrador");
            punto.Visibility = admin ? Visibility.Visible : Visibility.Collapsed;
            var partes = from g in m.GroupBy(f => f.Ajuste.Riesgo) orderby g.Key select g.Count() + " " + Plural(g.Key, g.Count());
            resumen.Text = m.Count == 0 ? Idioma.De("Marca los ajustes que quieras aplicar.") : Idioma.De("Marcados: ") + string.Join(", ", partes);
        }

        static string Plural(Riesgo r, int n) { return Idioma.De(r.ToString()).ToLowerInvariant() + (n == 1 || Idioma.Ingles ? "" : "s"); }

        async void BotonDeFila(object o, RoutedEventArgs e)
        {
            var b = e.OriginalSource as Button;
            var f = b == null ? null : b.DataContext as Fila;
            if (f == null) return;
            if ((string)b.Tag == "fuente") Abrir(f.Ajuste.Fuente);
            else if ((string)b.Tag == "tienda") Abrir("ms-windows-store://search/?query=" + Uri.EscapeDataString(f.Titulo.Replace(Idioma.De("Desinstalar "), "")));
            else if ((string)b.Tag == "revertir") await Revertir(f);
        }

        void Abrir(string direccion)
        {
            if (demo) return;
            try { Process.Start(new ProcessStartInfo(direccion) { UseShellExecute = true }); }
            catch (Win32Exception) { }
        }

        // ---- Acciones ----

        async Task Aplicar()
        {
            var m = filas.Where(f => f.Marcado).ToList();
            if (!admin) { await PedirPermiso(m.Select(f => f.Ajuste.Id)); return; }

            bool inseguro = m.Any(f => f.Ajuste.Riesgo == Riesgo.Inseguro);
            var t = new StringBuilder();
            foreach (var g in m.GroupBy(f => f.Ajuste.Riesgo).OrderByDescending(g => g.Key))
            {
                t.AppendLine(Idioma.De(g.Key.ToString()) + " (" + g.Count() + ")");
                foreach (var f in g) t.AppendLine("  •  " + f.Titulo + (g.Key == Riesgo.Seguro ? "" : "\n      " + f.Efecto));
                t.AppendLine();
            }
            t.Append(m.Any(f => f.Ajuste.QuitaApps)
                ? Idioma.De("Podrás deshacer los ajustes desde SinixZero. Las apps no: tendrás que instalarlas otra vez desde la Tienda.")
                : Idioma.De("Podrás deshacer cada ajuste desde SinixZero."));
            if (!await Preguntar(m.Count == 1 ? Idioma.De("¿Aplicar este ajuste?") : Idioma.De("¿Aplicar ") + m.Count + Idioma.De(" ajustes?"), t.ToString(), Idioma.De("Aplicar"), Idioma.De("Cancelar"), inseguro)) return;

            if (punto.IsChecked == true)
            {
                Progreso(Idioma.De("Creando un punto de restauración"), Idioma.De("Puede tardar un par de minutos."), -1, 0);
                bool ok = demo || await Task.Run(() => IntentarPunto());
                ocupado = false;
                if (!ok && !await Preguntar(Idioma.De("No se pudo crear el punto de restauración"),
                    Idioma.De("Seguramente la protección del sistema está desactivada en Windows. SinixZero guarda igualmente el valor original de cada ajuste.\n\n¿Quieres continuar sin el punto de restauración?"),
                    Idioma.De("Continuar"), Idioma.De("Cancelar"), false)) return;
            }

            var errores = new List<string>();
            int bien = 0;
            for (int i = 0; i < m.Count; i++)
            {
                var f = m[i];
                Progreso(Idioma.De("Aplicando ajustes"), f.Titulo, i, m.Count);
                var e = await Task.Run(() => motor.Aplicar(f.Ajuste));
                if (e.Count == 0) { bien++; if (f.Ajuste.QuitaApps) memoria.Ver(f.Ajuste.Id, DateTime.Now); } else errores.Add(f.Titulo + "\n" + string.Join("\n", e));
            }
            await Terminar(bien, errores, m, Idioma.De("aplicado"));
        }

        static bool IntentarPunto()
        {
            try { return SistemaWindows.CrearPuntoRestauracion(); }
            catch (Exception) { return false; }
        }

        async Task Revertir(Fila f)
        {
            if (!admin) { await PedirPermiso(new string[0]); return; }
            if (!await Preguntar(Idioma.De("¿Deshacer este ajuste?"), f.Titulo + Idioma.De("\n\nVolverá a estar como antes de usar SinixZero."), Idioma.De("Deshacer"), Idioma.De("Cancelar"), false)) return;
            Progreso(Idioma.De("Deshaciendo"), f.Titulo, -1, 0);
            var e = await Task.Run(() => motor.Revertir(f.Ajuste));
            if (e.Count > 0) e.Insert(0, f.Titulo); else memoria.Olvidar(f.Ajuste.Id);
            await Terminar(e.Count == 0 ? 1 : 0, e, new List<Fila> { f }, Idioma.De("deshecho"));
        }

        // ---- Volver atrás ----

        void MostrarVuelta()
        {
            int n = filas.Count(f => f.PuedeRevertir);
            Buscar<TextBlock>("DCuenta").Text = n.ToString();
            Buscar<TextBlock>("DTitulo").Text = n == 0 ? Idioma.De("No hay nada que deshacer") : n == 1 ? Idioma.De("1 ajuste se puede deshacer") : n + Idioma.De(" ajustes se pueden deshacer");
            Buscar<TextBlock>("DTexto").Text = n == 0 ? Idioma.De("Cuando apliques un ajuste, aquí podrás volver atrás de una vez y ver cada valor de antes y de ahora.")
                : Idioma.De("SinixZero guardó cómo estaba cada valor antes de tocarlo. Puedes devolverlos todos de una vez o ver qué cambió exactamente.");
            Buscar<Button>("DTodo").Visibility = Buscar<Button>("DInforme").Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;
            ceroVuelta.Piezas = n;
            ceroVuelta.Hecho = n > 1 ? 0.9999 : n;
        }

        async Task RevertirTodo()
        {
            var m = filas.Where(f => f.PuedeRevertir).ToList();
            if (!admin) { await PedirPermiso(new string[0]); return; }
            var t = new StringBuilder(Idioma.De("Windows volverá a estar como antes de usar SinixZero en esto:\n\n"));
            foreach (var f in m) t.AppendLine("  •  " + f.Titulo);
            t.Append(Idioma.De("\nLas apps que quitaste no vuelven solas: puedes instalarlas otra vez desde la Tienda."));
            if (!await Preguntar(m.Count == 1 ? Idioma.De("¿Deshacer el ajuste?") : Idioma.De("¿Deshacer los ") + m.Count + Idioma.De(" ajustes?"), t.ToString(), Idioma.De("Deshacer todo"), Idioma.De("Cancelar"), false)) return;
            var errores = new List<string>();
            int bien = 0;
            for (int i = 0; i < m.Count; i++)
            {
                var f = m[i];
                Progreso(Idioma.De("Deshaciendo"), f.Titulo, i, m.Count);
                var e = await Task.Run(() => motor.Revertir(f.Ajuste));
                if (e.Count == 0) { bien++; memoria.Olvidar(f.Ajuste.Id); } else errores.Add(f.Titulo + "\n" + string.Join("\n", e));
            }
            await Terminar(bien, errores, m, Idioma.De("deshecho"));
        }

        async Task GuardarInforme()
        {
            var d = new SaveFileDialog { FileName = "antes-y-despues.html", Filter = Idioma.De("Página web|*.html") };
            if (d.ShowDialog(ventana) != true) return;
            string error = null;
            try
            {
                var l = await Task.Run(() => filas.Where(f => f.PuedeRevertir).Select(f => new Informe.Entrada { Ajuste = f.Ajuste, Cambios = motor.Historia(f.Ajuste) }).ToList());
                File.WriteAllText(d.FileName, Informe.Crear(l, equipo.Windows, DateTime.Now), new UTF8Encoding(false));
            }
            catch (Exception e) { error = e.Message; }
            if (error != null) await Preguntar(Idioma.De("No se pudo guardar"), error, Idioma.De("Entendido"), null, false);
            else Abrir(d.FileName);
        }

        async Task Terminar(int bien, List<string> errores, List<Fila> tocadas, string verbo)
        {
            ocupado = false;
            Releer();
            var t = new StringBuilder();
            if (bien > 0)
            {
                if (!demo) { var x = Task.Run(() => SistemaWindows.AvisarAspecto()); }
                var r = tocadas.Select(f => f.Ajuste.Reinicio).ToList();
                if (r.Contains("equipo")) t.AppendLine(Idioma.De("Reinicia el equipo para terminar."));
                else if (r.Contains("sesion")) t.AppendLine(Idioma.De("Cierra sesión y vuelve a entrar para terminar."));
                if (r.Contains("edge")) t.AppendLine(Idioma.De("Cierra y vuelve a abrir Edge."));
                if (r.Contains("chrome")) t.AppendLine(Idioma.De("Cierra y vuelve a abrir Chrome."));
                if (t.Length == 0) t.AppendLine(Idioma.De("Los cambios ya están activos."));
            }
            if (errores.Count > 0) t.AppendLine().AppendLine(Idioma.De("No se completó:")).AppendLine().Append(string.Join("\n\n", errores));
            string titulo = bien == 0 ? Idioma.De("No se pudo completar") : bien == 1 ? Idioma.De("1 ajuste ") + verbo : bien + Idioma.De(" ajustes ") + verbo + (Idioma.Ingles ? "" : "s");
            await Preguntar(titulo, t.ToString().Trim(), Idioma.De("Entendido"), null, false);
        }

        void Reabrir(IEnumerable<string> ids, bool animar, bool elevar)
        {
            var i = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--sid " + sid + (demo ? " --demo" : "") + " --modo " + (juego ? "juego" : "recomendado")
                + " --idioma " + Idioma.Codigo + " --tema " + (oscuro ? "oscuro" : "claro") + " --animar " + (animar ? "si" : "no") + " --pagina " + menu.SelectedIndex + " --marcar \"" + string.Join(",", ids) + "\"") { UseShellExecute = true };
            if (elevar) i.Verb = "runas";
            Process.Start(i);
            ventana.Close();
        }

        async Task PedirPermiso(IEnumerable<string> ids)
        {
            string error = null;
            try { Reabrir(ids, Animacion.Activa, true); }
            catch (Win32Exception) { error = Idioma.De("Para cambiar Windows hace falta permiso de administrador. No se ha cambiado nada."); }
            if (error != null) await Preguntar(Idioma.De("SinixZero no tiene permiso"), error, Idioma.De("Entendido"), null, false);
        }

        // ---- Guardar y abrir una selección ----

        void Exportar()
        {
            var ids = filas.Where(f => f.Marcado || f.Estado == Estado.Aplicado && f.PuedeRevertir).Select(f => f.Ajuste.Id).ToList();
            var d = new SaveFileDialog { FileName = "mi-sinixzero.json", Filter = Idioma.De("Selección de SinixZero|*.json") };
            if (d.ShowDialog(ventana) != true) return;
            try { File.WriteAllText(d.FileName, new JavaScriptSerializer().Serialize(new { sinixzero = 1, ajustes = ids }), new UTF8Encoding(false)); }
            catch (Exception e) { var x = Preguntar(Idioma.De("No se pudo guardar"), e.Message, Idioma.De("Entendido"), null, false); }
        }

        void Importar()
        {
            var d = new OpenFileDialog { Filter = Idioma.De("Selección de SinixZero|*.json") };
            if (d.ShowDialog(ventana) != true) return;
            Task x;
            try
            {
                var ids = Silencio.Leer(File.ReadAllText(d.FileName, Encoding.UTF8));
                int n = Marcar(ids);
                x = Preguntar(n == 1 ? Idioma.De("1 ajuste marcado") : n + Idioma.De(" ajustes marcados"), Idioma.De("Revísalos antes de aplicar. Los que ya están activos o no existen en este equipo no se marcan."), Idioma.De("Entendido"), null, false);
            }
            catch (Exception) { x = Preguntar(Idioma.De("No se pudo abrir"), Idioma.De("El archivo no es una selección de SinixZero."), Idioma.De("Entendido"), null, false); }
        }

        public int Marcar(IEnumerable<string> ids)
        {
            var s = new HashSet<string>(ids);
            foreach (var f in filas) f.Marcado = f.SePuedeMarcar && s.Contains(f.Ajuste.Id);
            return filas.Count(f => f.Marcado);
        }

        // ---- Diálogo ----

        async Task<bool> Preguntar(string titulo, string texto, string si, string no, bool entender)
        {
            // Un aviso que llega tarde espera su turno: no tapa otra pregunta ni una operación en marcha.
            while (respuesta != null || ocupado) await Task.Delay(100);
            Mostrar(titulo, texto);
            cProgreso.Visibility = Visibility.Collapsed;
            cSi.Visibility = ((UIElement)cSi.Parent).Visibility = Visibility.Visible;
            cSi.Content = si;
            cSi.IsEnabled = !entender;
            cSi.IsDefault = !entender;
            cNo.Content = no;
            cNo.Visibility = no == null ? Visibility.Collapsed : Visibility.Visible;
            cEntiendo.IsChecked = false;
            cSi.IsEnabled = !entender;
            cEntiendo.Visibility = entender ? Visibility.Visible : Visibility.Collapsed;
            respuesta = new TaskCompletionSource<bool>();
            var foco = ventana.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => (entender ? (IInputElement)cEntiendo : cSi).Focus()));
            return await respuesta.Task;
        }

        void Progreso(string titulo, string texto, int hechos, int total)
        {
            ocupado = true;
            Mostrar(titulo, texto);
            cSi.Visibility = cNo.Visibility = cEntiendo.Visibility = ((UIElement)cSi.Parent).Visibility = Visibility.Collapsed;
            cProgreso.Visibility = Visibility.Visible;
            cProgreso.IsIndeterminate = hechos < 0;
            if (hechos < 0) return;
            cProgreso.Maximum = total;
            if (hechos == 0 || !Animacion.Activa) { cProgreso.BeginAnimation(ProgressBar.ValueProperty, null); cProgreso.Value = hechos; }
            else cProgreso.BeginAnimation(ProgressBar.ValueProperty, new DoubleAnimation(hechos, TimeSpan.FromMilliseconds(250)));
        }

        void Mostrar(string titulo, string texto)
        {
            Action abrir = delegate
            {
                cTitulo.Text = titulo;
                cTexto.Text = texto;
                contenido.IsEnabled = false;
                capa.Visibility = Visibility.Visible;
            };
            if (!contenido.IsEnabled) { abrir(); return; }
            focoAnterior = Keyboard.FocusedElement;
            Velo.Cambiar(ventana, (FrameworkElement)ventana.Content, abrir, 170);
        }

        void Responder(bool r)
        {
            Velo.Cambiar(ventana, (FrameworkElement)ventana.Content, () => { capa.Visibility = Visibility.Collapsed; contenido.IsEnabled = true; }, 150);
            Celebrar();
            if (focoAnterior != null) focoAnterior.Focus();
            var t = respuesta;
            respuesta = null;
            if (t != null) t.SetResult(r);
        }

        // ---- Aspecto ----

        void Tema(bool o)
        {
            oscuro = o;
            string[] c = o
                ? new[] { "Fondo", "#080D1A", "Superficie", "#101829", "Texto", "#EEF4FF", "Suave", "#98A8C4", "Borde", "#22304A", "Realce", "#18243B", "Acento", "#3FE0E8", "SobreAcento", "#04161F", "Pista", "#1D2B46",
                          "Seguro", "#6FE0A0", "SeguroFondo", "#12352B", "Moderado", "#FFCB66", "ModeradoFondo", "#3A2E14", "Inseguro", "#FF9A94", "InseguroFondo", "#43202A" }
                : new[] { "Fondo", "#EDF2FA", "Superficie", "#FFFFFF", "Texto", "#0E1830", "Suave", "#4E5D78", "Borde", "#CFD9EA", "Realce", "#DFE9F7", "Acento", "#0A5FC4", "SobreAcento", "#FFFFFF", "Pista", "#CBD8EC",
                          "Seguro", "#126A3C", "SeguroFondo", "#DBF3E4", "Moderado", "#7F4B00", "ModeradoFondo", "#FDECC8", "Inseguro", "#A4231B", "InseguroFondo", "#FBE1DE" };
            // Todos a la vez: puesto uno a uno, WPF recorría la ventana entera por cada color.
            var r = new ResourceDictionary();
            Func<string, Color> color = h => (Color)ColorConverter.ConvertFromString(h);
            for (int i = 0; i < c.Length; i += 2) r[c[i]] = new SolidColorBrush(color(c[i + 1]));
            // El modo Juego se distingue por el tono violeta.
            r["Brillo"] = juego ? (o ? new LinearGradientBrush(color("#C58BFF"), color("#4CA6FF"), 45) : new LinearGradientBrush(color("#7A35C9"), color("#0A55C4"), 45))
                : o ? new LinearGradientBrush(color("#35F0D8"), color("#3B9DFF"), 45) : new LinearGradientBrush(color("#0A7F9C"), color("#0A55C4"), 45);
            r["MarcaA"] = o ? Marca.Degradado("#5CFFE0", "#1FC8F0") : Marca.Degradado("#0BA8A0", "#0A7FC4");
            r["MarcaB"] = o ? Marca.Degradado("#3FA9FF", "#7A6BFF") : Marca.Degradado("#1767DB", "#5A3FD6");
            var luces = juego ? new[] { "#A24DFF", "#2F7BFF", "#FF4FA3" } : new[] { "#12C9D6", "#2F6BFF", "#1FE0A8" };
            for (int i = 0; i < 3; i++)
            {
                var l = color(luces[i]);
                r["Luz" + (i + 1)] = new RadialGradientBrush(Color.FromArgb((byte)(o ? 105 : 70), l.R, l.G, l.B), Color.FromArgb(0, l.R, l.G, l.B));
            }
            r["Heroe"] = o ? new LinearGradientBrush(color("#0F2B4A"), color("#0D1526"), 20) : new LinearGradientBrush(color("#CDE8FA"), color("#FFFFFF"), 20);
            foreach (Freezable x in r.Values) x.Freeze();
            if (ventana.Resources.MergedDictionaries.Count == 0) ventana.Resources.MergedDictionaries.Add(r);
            else ventana.Resources.MergedDictionaries[0] = r;
            BotonDeMenu(Buscar<Button>("CambiarTema"), o ? "\uE706" : "\uE708", o ? Idioma.De("Cambiar a tema claro") : Idioma.De("Cambiar a tema oscuro"));
            foreach (var n in new[] { "Cero", "Logo", "LCero", "AGiro", "RCero", "ICero", "DCero" }) if (menu != null) foreach (UIElement e in Buscar<Grid>(n).Children) e.InvalidateVisual();
            orbita.Repintar();
            aurora.Repintar();
            BarraDeTitulo();
        }

        /// <summary>Solo el dibujo, para que el menú quepa entero en una ventana pequeña. Lo que hace se lee al pasar por encima.</summary>
        static void BotonDeMenu(Button b, string dibujo, string texto)
        {
            b.Content = dibujo;
            b.ToolTip = texto;
            System.Windows.Automation.AutomationProperties.SetName(b, texto);
        }

        void BarraDeTitulo()
        {
            int si = oscuro ? 1 : 0;
            var h = new WindowInteropHelper(ventana).Handle;
            if (h != IntPtr.Zero) DwmSetWindowAttribute(h, 20, ref si, 4);
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr h, int atributo, ref int valor, int tam);

        /// <summary>Guarda la ventana como imagen, para la documentación.</summary>
        public void Capturar(string archivo)
        {
            var r = Animacion.Foto((FrameworkElement)ventana.Content, ventana.Background);
            var p = new PngBitmapEncoder();
            p.Frames.Add(BitmapFrame.Create(r));
            using (var s = File.Create(archivo)) p.Save(s);
        }
    }

    public static class Programa
    {
        [STAThread]
        public static int Main(string[] args)
        {
            // En métodos aparte: así el proceso en segundo plano no llega a cargar la interfaz.
            if (args.Contains(Fondo.Argumento)) return Fondo.Ejecutar();
            if (args.Contains(Comprobacion.Argumento)) return Comprobar();
            if (args.Any(x => x == Silencio.Argumento || x == Silencio.EnIngles)) return Silencio.Ejecutar(args);
            return Ventana(args);
        }

        static int Comprobar()
        {
            // Nadie mira este proceso: si falla, no hay aviso y se prueba la próxima vez.
            try { return Comprobacion.Ejecutar(); }
            catch (Exception e) { Console.Error.WriteLine(e); return -1; }
        }

        /// <summary>.NET apunta qué código usa la app al abrirse, unos 6 KB, y la próxima vez lo prepara en otros núcleos.</summary>
        static void Recordar()
        {
            try
            {
                string c = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SinixZero");
                Directory.CreateDirectory(c);
                System.Runtime.ProfileOptimization.SetProfileRoot(c);
                System.Runtime.ProfileOptimization.StartProfile("arranque.jit");
            }
            catch (IOException) { }     // solo tarda un poco más
            catch (UnauthorizedAccessException) { }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static int Ventana(string[] args)
        {
            Func<string, string> opcion = n => { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; };
            try
            {
                Recordar();
                // Lo que sigue después de esperar vuelve siempre al hilo de la ventana, también antes de que empiece a atender.
                System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                // Abrirla dos veces enseña la que ya está. Con opciones (como administrador, la demo) es otra a propósito.
                if (args.Length == 0 && Fondo.TraerVentana()) return 0;
                if (opcion("--icono") != null) { Marca.GuardarIcono(opcion("--icono")); return 0; }
                int compilacion;
                int.TryParse(Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuild", "0")), out compilacion);
                bool demo = args.Contains("--demo");
                if (compilacion < 22000 && !demo) throw new InvalidOperationException(Idioma.De("SinixZero solo funciona en Windows 11."));

                string sid = opcion("--sid") ?? SistemaWindows.SidDelEscritorio();
                Tuyo.Es(sid);
                var previo = Principal.Previo.Empezar(sid, demo);
                string animar = opcion("--animar") ?? Convert.ToString(Registry.GetValue(Tuyo.Sitio, "Animaciones", ""));
                Animacion.Elegida = animar == "si" ? true : animar == "no" ? false : (bool?)null;
                string tema = opcion("--tema");
                var p = new Principal(previo, sid, demo, tema == null ? (bool?)null : tema == "oscuro", opcion("--modo"));
                if (opcion("--marcar") != null) p.Marcar(opcion("--marcar").Split(','));
                int pagina;
                if (!int.TryParse(opcion("--pagina"), out pagina) || pagina < 0 || pagina > 6) pagina = 0;
                string captura = opcion("--captura");
                if (captura != null)
                    p.Ventana.ContentRendered += delegate
                    {
                        p.Ventana.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(async () => { await Task.Delay(int.Parse(opcion("--espera") ?? "2500")); p.Capturar(captura); p.Ventana.Close(); }));
                    };
                // El espacio recuperable se calcula en segundo plano y aparece en Inicio.
                p.Ventana.Loaded += async delegate
                {
                    // Dentro de Loaded: antes no hay hilo de ventana al que puedan volver las tareas.
                    Rueda.Escuchar(p.Ventana);
                    p.IrA(pagina);
                    if (opcion("--parte") != null) ((ListBox)p.Ventana.FindName("LPartes")).SelectedIndex = int.Parse(opcion("--parte"));
                    p.Entrada();
                    await Task.WhenAll(p.Completar(), p.MedirAlAbrir(), p.Latir(), p.AligerarAlAbrir());
                    p.Aligerar();
                };
                Rueda.Poner();
                var app = new Application();
                app.DispatcherUnhandledException += (o, e) =>
                {
                    e.Handled = true;
                    p.Fallo(e.Exception);
                    if (captura != null) app.Shutdown(1);
                };
                return app.Run(p.Ventana);
            }
            catch (Exception e)
            {
                if (opcion("--captura") != null) return 1;
                MessageBox.Show(e.Message, "SinixZero", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }
    }
}
