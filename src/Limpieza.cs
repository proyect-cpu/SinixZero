using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace SinixZero
{
    /// <summary>Una fila de la limpieza: un grupo de archivos prescindibles.</summary>
    public class Residuo : INotifyPropertyChanged
    {
        public string Grupo { get; set; }
        /// <summary>Título del grupo, solo en su primera fila.</summary>
        public string Cabecera { get; set; }
        public string Nombre { get; set; }
        public string Nota { get; set; }
        public Riesgo Riesgo;
        public string[] Rutas = new string[0];
        public string[] Cierra = new string[0];
        public int Dias;
        public bool Admin, Papelera;
        /// <summary>Aparta las carpetas que parecen trabajos en vez de borrarlas.</summary>
        public bool Protege;
        public List<Apartada> Apartadas = new List<Apartada>();
        public bool TieneApartadas { get { return Apartadas.Count > 0; } }
        public string ApartadasTexto
        {
            get { return Idioma.De("No se tocan ") + Apartadas.Count + (Apartadas.Count == 1 ? Idioma.De(" elemento") : Idioma.De(" elementos")) + " (" + Texto(Apartadas.Sum(a => a.Bytes)) + Idioma.De(") que parecen trabajos o están en uso."); }
        }
        /// <summary>Encontrada al buscar en este equipo, no en el catálogo.</summary>
        public bool Hallada;
        /// <summary>Por cada ruta, archivos que su programa tiene bloqueados mientras está abierto.</summary>
        public Dictionary<string, string[]> Candados = new Dictionary<string, string[]>();
        /// <summary>Lo que la última limpieza no pudo borrar porque estaba en uso.</summary>
        public long Saltados;
        bool abierta;
        public bool Abierta { get { return abierta; } set { abierta = value; Avisar("Abierta"); } }
        public string AbiertaTexto { get { return Idioma.De("Está abierto: hay que cerrarlo para limpiarlo."); } }
        public event PropertyChangedEventHandler PropertyChanged;
        bool marcado;
        long bytes;

        public string RiesgoTexto { get { return Idioma.De(Riesgo.ToString()); } }
        public string Tamano { get { return Texto(Bytes); } }
        public bool TieneArchivos { get { return !Papelera && Bytes > 0; } }
        public long Bytes { get { return bytes; } set { bytes = value; Avisar(null); } }
        public bool Marcado { get { return marcado; } set { if (marcado != value) { marcado = value; Avisar("Marcado"); } } }
        void Avisar(string n) { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(n)); }

        public static string Texto(long b)
        {
            if (b >= 1000L << 20) return (b / (double)(1L << 30)).ToString("0.0") + " GB";
            if (b >= 1L << 20) return (b >> 20) + " MB";
            return b == 0 ? Idioma.De("Vacío") : "< 1 MB";
        }
    }

    /// <summary>Algo de la carpeta temporal que la limpieza no toca, y por qué.</summary>
    public class Apartada
    {
        public string Ruta, Motivo;
        public long Bytes;
    }

    /// <summary>Un archivo del usuario en «Archivos grandes» o «Duplicados».</summary>
    public class Archivo : INotifyPropertyChanged
    {
        public string Ruta { get; set; }
        public long Bytes;
        public string Grupo { get; set; }
        /// <summary>Título del grupo, solo en su primera fila.</summary>
        public string Cabecera { get; set; }
        public DateTime Fecha;
        public event PropertyChangedEventHandler PropertyChanged;
        bool marcado;
        /// <summary>Sigue como cuando se comparó. Si cambió, ya no vale como copia de otro.</summary>
        public bool Intacto
        {
            get
            {
                try { var f = new FileInfo(Ruta); return f.Exists && f.Length == Bytes && f.LastWriteTime == Fecha; }
                catch (IOException) { return false; }
                catch (UnauthorizedAccessException) { return false; }
            }
        }
        /// <summary>Un programa puede necesitar su propia copia: no se marca solo.</summary>
        public bool EsDePrograma { get { return Limpieza.EsBinario(Ruta); } }
        public string Nombre { get { return Path.GetFileName(Ruta); } }
        public string Carpeta { get { return Path.GetDirectoryName(Ruta) + ", " + Fecha.ToString("d"); } }
        public string Tamano { get { return Residuo.Texto(Bytes); } }
        public bool Marcado
        {
            get { return marcado; }
            set { if (marcado == value) return; marcado = value; if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("Marcado")); }
        }
    }

    public class Limpieza
    {
        readonly Dictionary<string, string> lugares;

        /// <summary>Texto con lo que está haciendo la búsqueda.</summary>
        public volatile string Avance = "";

        public Limpieza(Dictionary<string, string> lugares) { this.lugares = lugares; }

        /// <summary>Carpetas del usuario indicado, aunque otra cuenta haya dado el permiso de administrador.</summary>
        public static Limpieza Real(string sid)
        {
            string perfil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (sid != SistemaWindows.SidActual())
            {
                perfil = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\" + sid, "ProfileImagePath", null) as string;
                if (string.IsNullOrEmpty(perfil)) throw new InvalidOperationException(Idioma.De("No se encontró la carpeta de tu usuario."));
                local = Path.Combine(perfil, @"AppData\Local");
                roaming = Path.Combine(perfil, @"AppData\Roaming");
            }
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            return new Limpieza(new Dictionary<string, string>
            {
                { "%PERFIL%", perfil }, { "%LOCAL%", local }, { "%ROAMING%", roaming }, { "%WIN%", win }, { "%DISCO%", Path.GetPathRoot(win).TrimEnd('\\') },
                { "%DATOS%", Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData) }, { "%PF86%", Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) }
            });
        }

        // ---- Catálogo ----

        static readonly string[][] Chromium =
        {
            new[] { "Chrome", "chrome", @"%LOCAL%\Google\Chrome\User Data" },
            new[] { "Edge", "msedge", @"%LOCAL%\Microsoft\Edge\User Data" },
            new[] { "Brave", "brave", @"%LOCAL%\BraveSoftware\Brave-Browser\User Data" },
            new[] { "Vivaldi", "vivaldi", @"%LOCAL%\Vivaldi\User Data" }
        };

        public static List<Residuo> Catalogo()
        {
            string json;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("limpieza.json"))
            using (var r = new StreamReader(s, Encoding.UTF8)) json = r.ReadToEnd();
            Func<Dictionary<string, object>, string, string[]> textos = (d, k) => d.ContainsKey(k) ? ((ArrayList)d[k]).Cast<string>().ToArray() : new string[0];
            Func<Dictionary<string, object>, string, bool> si = (d, k) => d.ContainsKey(k) && (bool)d[k];
            var l = new JavaScriptSerializer().Deserialize<ArrayList>(json).Cast<Dictionary<string, object>>().Select(d => new Residuo
            {
                Grupo = Idioma.De((string)d["grupo"]), Nombre = Idioma.De((string)d["nombre"]), Nota = Idioma.De((string)d["nota"]),
                Riesgo = (Riesgo)Enum.Parse(typeof(Riesgo), (string)d["riesgo"], true),
                Marcado = si(d, "marcado"), Admin = si(d, "admin"), Protege = si(d, "protege"), Papelera = si(d, "papelera"),
                Dias = d.ContainsKey("dias") ? (int)d["dias"] : 0, Rutas = textos(d, "rutas"), Cierra = textos(d, "cierra")
            }).ToList();

            int en = l.FindIndex(r => r.Grupo == Idioma.De("Navegadores"));
            foreach (var n in Chromium)
            {
                string b = n[2], p = b + @"\*\";
                var cierra = new[] { n[1] };
                l.Insert(en++, new Residuo { Grupo = Idioma.De("Navegadores"), Nombre = Idioma.Con("Caché de {0}", n[0]), Nota = Idioma.De("Las webs la vuelven a crear. No borra contraseñas ni cierra sesiones."), Marcado = true, Cierra = cierra,
                    Rutas = new[] { p + "Cache", p + "Code Cache", p + "GPUCache", p + "DawnGraphiteCache", p + "DawnWebGPUCache", b + @"\ShaderCache", b + @"\GrShaderCache", b + @"\GraphiteDawnCache", b + @"\component_crx_cache", b + @"\extensions_crx_cache", b + @"\Crashpad\reports" } });
                l.Insert(en++, new Residuo { Grupo = Idioma.De("Navegadores"), Nombre = Idioma.Con("Historial de {0}", n[0]), Nota = Idioma.De("Borra de este equipo las webs visitadas y la lista de descargas, no los archivos."), Riesgo = Riesgo.Moderado, Cierra = cierra,
                    Rutas = new[] { p.TrimEnd('\\') + "|History", p.TrimEnd('\\') + "|History-journal", p.TrimEnd('\\') + "|Visited Links", p.TrimEnd('\\') + "|Top Sites*" } });
                l.Insert(en++, new Residuo { Grupo = Idioma.De("Navegadores"), Nombre = Idioma.Con("Cookies de {0}", n[0]), Nota = Idioma.De("Tendrás que iniciar sesión otra vez en todas las webs."), Riesgo = Riesgo.Moderado, Cierra = cierra,
                    Rutas = new[] { p + "Network|Cookies*" } });
            }
            return l;
        }

        // ---- Medir y borrar ----

        /// <summary>Convierte «%LOCAL%\App\*\Cache|*.db» en carpetas reales y el patrón de archivos.</summary>
        public List<KeyValuePair<DirectoryInfo, string>> Expandir(string ruta)
        {
            var partes = ruta.Split('|');
            int i = partes[0].IndexOf('\\');
            string marca = i < 0 ? partes[0] : partes[0].Substring(0, i);
            var lista = new List<DirectoryInfo> { new DirectoryInfo(lugares[marca] + "\\") };
            if (i > 0)
                foreach (var tramo in partes[0].Substring(i + 1).Split('\\'))
                {
                    var t = tramo;
                    lista = lista.SelectMany(d => Hijas(d, t)).ToList();
                }
            return lista.Where(d => d.Exists && !EsEnlace(d)).Select(d => new KeyValuePair<DirectoryInfo, string>(d, partes.Length > 1 ? partes[1] : null)).ToList();
        }

        static IEnumerable<DirectoryInfo> Hijas(DirectoryInfo d, string tramo)
        {
            try
            {
                // No se siguen enlaces: podrían llevar a carpetas que no hay que tocar.
                if (!d.Exists || EsEnlace(d)) return new DirectoryInfo[0];
                return tramo.Contains("*") ? d.GetDirectories(tramo) : new[] { new DirectoryInfo(Path.Combine(d.FullName, tramo)) };
            }
            catch (IOException) { return new DirectoryInfo[0]; }
            catch (UnauthorizedAccessException) { return new DirectoryInfo[0]; }
        }

        static bool EsEnlace(FileSystemInfo f) { return (f.Attributes & FileAttributes.ReparsePoint) != 0; }

        public static string Abierto(Residuo r)
        {
            foreach (var n in r.Cierra)
            {
                var p = Process.GetProcessesByName(n);
                foreach (var x in p) x.Dispose();
                if (p.Length > 0) return n;
            }
            return r.Candados.Count > 0 && r.Rutas.All(x => Cerrada(r, x)) ? r.Nombre : null;
        }

        static bool Cerrada(Residuo r, string ruta)
        {
            string[] l;
            return r.Candados.TryGetValue(ruta, out l) && l.Any(EnUso);
        }

        static bool EnUso(string archivo)
        {
            if (!File.Exists(archivo)) return false;
            try { using (new FileStream(archivo, FileMode.Open, FileAccess.Read, FileShare.None)) return false; }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return true; }
        }

        /// <summary>Pide a su programa que se cierre, como la X. Devuelve si lo hizo. Si tiene algo sin guardar, lo pregunta él.</summary>
        public static bool Cerrar(Residuo r)
        {
            foreach (var n in r.Cierra)
                foreach (var p in Process.GetProcessesByName(n))
                    using (p)
                    {
                        try
                        {
                            // La X de Steam solo lo esconde junto al reloj; esta es su orden para salir.
                            if (n == "steam") { using (Process.Start(p.MainModule.FileName, "-shutdown")) { } }
                            else p.CloseMainWindow();
                        }
                        catch (Win32Exception) { }               // no deja: se dirá que sigue abierto
                        catch (InvalidOperationException) { }    // ya se había cerrado
                    }
            for (int i = 0; i < 48 && Abierto(r) != null; i++) Thread.Sleep(250);
            return Abierto(r) == null;
        }

        // ---- Cachés de programas que no están en el catálogo ----

        static readonly HashSet<string> YaMiradas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "Temp", "Packages", "Microsoft", "Google", "BraveSoftware", "Vivaldi", "Mozilla", "Steam", "EpicGamesLauncher", "Battle.net", "Spotify", "discord", "Code", "Slack", "Claude", "Claude-Data" };
        static readonly string[] DePagina = { "Cache", "Code Cache", "GPUCache", "DawnGraphiteCache", "DawnWebGPUCache" };
        static readonly string[] DeMotor = { "ShaderCache", "GrShaderCache", "GraphiteDawnCache", "component_crx_cache", "extensions_crx_cache" };
        static readonly string[] DeFirefox = { "cache2", "startupCache", "thumbnails" };

        /// <summary>
        /// Muchos programas llevan dentro el motor de Chrome o el de Firefox, y todos ordenan su caché igual. Se reconocen por esa forma,
        /// no por su nombre: así salen Zen, Opera, los lanzadores de juegos y lo que tengas. Solo se toman las carpetas de caché;
        /// ni sesiones, ni ajustes, ni los datos que una web guarda para funcionar sin conexión.
        /// </summary>
        public List<Residuo> Otras()
        {
            var l = new Dictionary<string, Residuo>(StringComparer.OrdinalIgnoreCase);
            foreach (var marca in new[] { "%LOCAL%", "%ROAMING%" })
            {
                string raiz;
                if (!lugares.TryGetValue(marca, out raiz)) continue;
                foreach (var d in Subcarpetas(new DirectoryInfo(raiz)))
                    if (!YaMiradas.Contains(d.Name) && !d.Name.StartsWith("Windows", StringComparison.OrdinalIgnoreCase)) Husmear(d, marca + "\\" + d.Name, Apellido(d.Name), 1, l);
            }
            return l.Values.OrderBy(r => r.Nombre).ToList();
        }

        /// <summary>«com.epicgames.eglv2» pasa a «epicgames».</summary>
        static string Apellido(string carpeta)
        {
            var t = carpeta.Split('.');
            return t.Length > 2 && (t[0] == "com" || t[0] == "org" || t[0] == "net") ? t[1] : carpeta;
        }

        static DirectoryInfo[] Subcarpetas(DirectoryInfo d)
        {
            try { return EsEnlace(d) ? new DirectoryInfo[0] : d.GetDirectories().Where(x => !EsEnlace(x)).ToArray(); }
            catch (IOException) { return new DirectoryInfo[0]; }
            catch (UnauthorizedAccessException) { return new DirectoryInfo[0]; }
        }

        void Husmear(DirectoryInfo d, string ruta, string programa, int nivel, Dictionary<string, Residuo> l)
        {
            var hijas = Subcarpetas(d);
            var nombres = new HashSet<string>(hijas.Select(h => h.Name), StringComparer.OrdinalIgnoreCase);
            Action<string[], string[], string[]> anotar = (cuales, candados, cierra) =>
            {
                Residuo r;
                if (!l.TryGetValue(programa, out r))
                    l[programa] = r = new Residuo { Grupo = Idioma.De("Más programas de tu equipo"), Nombre = Idioma.Con("Caché de {0}", char.ToUpper(programa[0]) + programa.Substring(1)), Nota = Idioma.De("Copias de páginas e imágenes que el programa vuelve a crear. No cierra sesiones."), Marcado = true, Hallada = true, Cierra = cierra };
                foreach (var c in cuales.Where(nombres.Contains))
                {
                    r.Rutas = r.Rutas.Concat(new[] { ruta + "\\" + c }).ToArray();
                    r.Candados[ruta + "\\" + c] = candados;
                }
            };
            if (nombres.Contains("cache2") && d.Parent.Name.Equals("Profiles", StringComparison.OrdinalIgnoreCase))
            {
                // El perfil está en Roaming y su caché en Local, con el mismo camino.
                string perfil = lugares.ContainsKey("%ROAMING%") ? ruta.Replace("%LOCAL%", lugares["%ROAMING%"]) : d.FullName;
                anotar(DeFirefox, new[] { Path.Combine(perfil, "parent.lock") }, new[] { programa });
                return;
            }
            bool pagina = nombres.Contains("Cache") && Directory.Exists(Path.Combine(d.FullName, @"Cache\Cache_Data")) || nombres.Contains("Code Cache") && nombres.Contains("GPUCache");
            if (pagina) anotar(DePagina, Candado(d), new string[0]);
            if (DeMotor.Any(nombres.Contains) && (pagina || File.Exists(Path.Combine(d.FullName, "Local State")))) anotar(DeMotor, Candado(d), new string[0]);
            if (nivel < 6) foreach (var h in hijas) if (!DePagina.Contains(h.Name) && !DeMotor.Contains(h.Name) && h.Name != "node_modules") Husmear(h, ruta + "\\" + h.Name, programa, nivel + 1, l);
        }

        static string[] Candado(DirectoryInfo d)
        {
            return new[] { @"lockfile", @"..\lockfile", @"..\..\lockfile", @"Network\Cookies", @"Default\Network\Cookies", @"Cache\Cache_Data\data_0", @"Cache\Cache_Data\index", @"GPUCache\data_0", @"GPUCache\index", @"Default\GPUCache\data_0" }
                .Select(x => Path.GetFullPath(Path.Combine(d.FullName, x))).ToArray();
        }

        public void Medir(Residuo r)
        {
            if (r.Papelera)
            {
                var i = new InfoPapelera { tam = Marshal.SizeOf(typeof(InfoPapelera)) };
                r.Bytes = SHQueryRecycleBin(null, ref i) == 0 ? i.bytes : 0;
            }
            else r.Bytes = Visitar(r, false, null);
            r.Abierta = r.Bytes > 0 && Abierto(r) != null;
        }

        public List<Archivo> Mayores(Residuo r, int cuantos)
        {
            var l = new List<Archivo>();
            Visitar(r, false, f =>
            {
                l.Add(new Archivo { Ruta = f.FullName, Bytes = f.Length, Fecha = f.LastWriteTime });
                if (l.Count > 20000) l = l.OrderByDescending(x => x.Bytes).Take(cuantos).ToList();
            });
            return l.OrderByDescending(x => x.Bytes).Take(cuantos).ToList();
        }

        /// <summary>Borra y devuelve los bytes liberados. Salta lo que esté en uso.</summary>
        public long Limpiar(Residuo r)
        {
            if (Abierto(r) != null) return 0;
            if (r.Papelera)
            {
                Medir(r);
                // 7: sin preguntar otra vez, sin ventana y sin sonido. SinixZero ya pidió confirmación.
                return r.Bytes > 0 && SHEmptyRecycleBin(IntPtr.Zero, null, 7) == 0 ? r.Bytes : 0;
            }
            saltado = 0;
            try { return Visitar(r, true, null); }
            finally { r.Saltados = saltado; }
        }

        [ThreadStatic] static long saltado;

        long Visitar(Residuo r, bool borrar, Action<FileInfo> ver)
        {
            var limite = r.Dias == 0 ? DateTime.MaxValue : DateTime.UtcNow.AddDays(-r.Dias);
            if (r.Protege) return VisitarConCuidado(r, limite, borrar, ver);
            // De un programa con varias ventanas o perfiles se limpia lo que no está abierto.
            return r.Rutas.Where(x => !borrar || !Cerrada(r, x)).SelectMany(Expandir).Sum(x => Recorrer(x.Key, x.Value, limite, borrar, ver));
        }

        // ---- Trabajos guardados en la carpeta temporal ----

        static readonly HashSet<string> Senales = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { ".git", "package.json", "pyproject.toml", "requirements.txt", "Cargo.toml", "go.mod", "CMakeLists.txt", "Makefile", "CLAUDE.md", "index.html" };

        static readonly HashSet<string> DeTrabajo = new HashSet<string>((
            ".doc .docx .odt .rtf .xls .xlsx .ods .csv .ppt .pptx .odp .pdf .md .tex .epub "
            + ".psd .psb .ai .xcf .kra .clip .blend .fbx .obj .stl .3mf .fig .sketch .aep .prproj .drp .veg .flp .als .svg .riv "
            + ".py .ipynb .cs .csproj .sln .c .cpp .h .hpp .java .kt .rs .go .rb .php .lua .luau .ts .tsx .jsx .vue .swift .sql .ps1 .sh .bat .rbxl .rbxlx .unity .uproject "
            + ".pkl .npy .npz .safetensors .onnx .db .sqlite .sqlite3 .mdb .accdb .mp4 .mov .mkv .avi .webm .wav .flac .mp3 .m4a").Split(' '), StringComparer.OrdinalIgnoreCase);

        static readonly HashSet<string> Imagenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".tif", ".tiff", ".heic", ".raw" };

        // Junto a un .exe o un .dll pueden ser de un instalador. Si no, casi siempre los dejó una persona.
        static readonly HashSet<string> Sueltos = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".txt", ".html", ".htm", ".js", ".css", ".json", ".xml", ".zip", ".rar", ".7z" };
        static readonly HashSet<string> Binarios = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".exe", ".dll", ".msi", ".cab", ".sys", ".node", ".pyd" };

        public static bool EsBinario(string ruta) { return Binarios.Contains(Path.GetExtension(ruta)); }

        class Revision
        {
            public long Total, Viejo, PesoImagenes;
            public int Imagenes;
            public string Motivo, Suelto;
            public bool Binarios;
        }

        /// <summary>
        /// Mira cada carpeta de primer nivel entera antes de borrar nada en ella. Ante la duda la aparta:
        /// dejar basura se arregla otro día, borrar un trabajo no.
        /// </summary>
        long VisitarConCuidado(Residuo r, DateTime limite, bool borrar, Action<FileInfo> ver)
        {
            long total = 0;
            var apartadas = new List<Apartada>();
            foreach (var raiz in r.Rutas.SelectMany(Expandir))
            {
                try
                {
                    foreach (var f in raiz.Key.EnumerateFiles())
                    {
                        try
                        {
                            if (EsEnlace(f) || Reciente(f, limite)) continue;
                            if (DeTrabajo.Contains(f.Extension) || Imagenes.Contains(f.Extension) || Sueltos.Contains(f.Extension)) { apartadas.Add(new Apartada { Ruta = f.FullName, Bytes = f.Length, Motivo = Idioma.De("Es un archivo ") + f.Extension.ToLowerInvariant() }); continue; }
                            total += Tratar(f, borrar, ver);
                        }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                    // Revisar solo lee, así que va en varios hilos; lo que borra, de una en una. Al borrar se revisa otra vez: pudo cambiar.
                    var carpetas = raiz.Key.EnumerateDirectories().Where(d => !EsEnlace(d)).ToList();
                    var revisadas = new System.Collections.Concurrent.ConcurrentDictionary<string, Revision>();
                    Parallel.ForEach(carpetas, new ParallelOptions { MaxDegreeOfParallelism = borrar ? 1 : 4 }, d => { var v = new Revision(); if (!borrar) Revisar(d, limite, v); revisadas[d.FullName] = v; });
                    foreach (var d in carpetas)
                    {
                        if (borrar) Revisar(d, limite, revisadas[d.FullName]);
                        var v = revisadas[d.FullName];
                        if (v.Motivo == null && (v.Imagenes >= 10 || v.PesoImagenes >= 1 << 20)) v.Motivo = Idioma.De("Contiene ") + (v.Imagenes == 1 ? Idioma.De("una imagen") : v.Imagenes + Idioma.De(" imágenes"));
                        if (v.Motivo == null && v.Suelto != null && !v.Binarios) v.Motivo = Idioma.De("Contiene archivos ") + v.Suelto;
                        if (v.Motivo != null)
                        {
                            // Las carpetas recién creadas y sin nada viejo no se iban a borrar: no hace falta avisar.
                            if (v.Viejo > 0) apartadas.Add(new Apartada { Ruta = d.FullName, Bytes = v.Total, Motivo = v.Motivo });
                        }
                        else if (!borrar && ver == null) total += v.Viejo;
                        else
                        {
                            total += Recorrer(d, null, limite, borrar, ver);
                            if (borrar && !Reciente(d, limite)) try { d.Delete(false); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                        }
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            r.Apartadas = apartadas.OrderByDescending(a => a.Bytes).ToList();
            return total;
        }

        static bool Reciente(FileSystemInfo f, DateTime limite) { return f.LastWriteTimeUtc > limite || f.CreationTimeUtc > limite; }

        static void Revisar(DirectoryInfo d, DateTime limite, Revision v)
        {
            try
            {
                foreach (var x in d.EnumerateFileSystemInfos())
                {
                    if (EsEnlace(x)) continue;
                    if (v.Motivo == null && Senales.Contains(x.Name)) v.Motivo = Idioma.De("Parece un proyecto: contiene ") + x.Name;
                    var s = x as DirectoryInfo;
                    if (s != null) { Revisar(s, limite, v); continue; }
                    var f = (FileInfo)x;
                    v.Total += f.Length;
                    if (Reciente(f, limite)) { if (v.Motivo == null) v.Motivo = Idioma.De("Se ha usado hace poco"); continue; }
                    v.Viejo += f.Length;
                    if (v.Motivo == null && DeTrabajo.Contains(f.Extension)) v.Motivo = Idioma.De("Contiene archivos ") + f.Extension.ToLowerInvariant();
                    if (Binarios.Contains(f.Extension)) v.Binarios = true;
                    else if (Sueltos.Contains(f.Extension)) v.Suelto = f.Extension.ToLowerInvariant();
                    if (Imagenes.Contains(f.Extension)) { v.Imagenes++; v.PesoImagenes += f.Length; }
                }
            }
            catch (IOException) { if (v.Motivo == null) v.Motivo = Idioma.De("No se pudo revisar entera"); }
            catch (UnauthorizedAccessException) { if (v.Motivo == null) v.Motivo = Idioma.De("No se pudo revisar entera"); }
        }

        static long Tratar(FileInfo f, bool borrar, Action<FileInfo> ver)
        {
            long n = f.Length;
            if (borrar) { if (f.IsReadOnly) f.IsReadOnly = false; f.Delete(); }
            else if (ver != null) ver(f);
            return n;
        }

        static void Saltar(FileInfo f, bool borrar)
        {
            if (!borrar) return;
            try { f.Refresh(); if (f.Exists) saltado += f.Length; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static long Recorrer(DirectoryInfo d, string patron, DateTime limite, bool borrar, Action<FileInfo> ver)
        {
            long total = 0;
            try
            {
                if (EsEnlace(d)) return 0;
                foreach (var f in d.EnumerateFiles(patron ?? "*"))
                {
                    try
                    {
                        if (!EsEnlace(f) && !Reciente(f, limite)) total += Tratar(f, borrar, ver);
                    }
                    catch (IOException) { Saltar(f, borrar); }
                    catch (UnauthorizedAccessException) { Saltar(f, borrar); }
                }
                if (patron != null) return total;   // con patrón no se entra en subcarpetas
                foreach (var s in d.EnumerateDirectories())
                {
                    if (EsEnlace(s)) continue;
                    bool vieja = !Reciente(s, limite);
                    total += Recorrer(s, null, limite, borrar, ver);
                    if (!borrar || !vieja) continue;
                    try { s.Delete(false); }        // solo si quedó vacía
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return total;
        }

        // ---- Archivos del usuario ----

        static readonly HashSet<string> Omitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "AppData", "node_modules", "$RECYCLE.BIN", "site-packages" };

        IEnumerable<FileInfo> Personales(long minimo, CancellationToken parar)
        {
            var cola = new Stack<DirectoryInfo>();
            cola.Push(new DirectoryInfo(lugares["%PERFIL%"]));
            while (cola.Count > 0)
            {
                parar.ThrowIfCancellationRequested();
                FileInfo[] archivos;
                try
                {
                    var d = cola.Pop();
                    archivos = d.GetFiles();
                    // Un entorno de Python necesita sus copias.
                    if (archivos.Any(f => f.Name.Equals("pyvenv.cfg", StringComparison.OrdinalIgnoreCase))) continue;
                    // Las carpetas con punto delante guardan datos de programas, no archivos tuyos.
                    foreach (var s in d.GetDirectories().Where(s => !EsEnlace(s) && !s.Name.StartsWith(".") && !Omitidas.Contains(s.Name))) cola.Push(s);
                }
                catch (IOException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                // 0x400000 y Offline: archivos que solo están en la nube. Leerlos los descargaría.
                foreach (var f in archivos.Where(f => f.Length >= minimo && !EsEnlace(f) && ((int)f.Attributes & 0x400000) == 0 && (f.Attributes & (FileAttributes.Offline | FileAttributes.System)) == 0)) yield return f;
            }
        }

        public List<Archivo> Grandes(CancellationToken parar)
        {
            Avance = Idioma.De("Revisando tus carpetas");
            return Personales(100L << 20, parar).OrderByDescending(f => f.Length).Take(100)
                .Select(f => new Archivo { Ruta = f.FullName, Bytes = f.Length, Fecha = f.LastWriteTime }).ToList();
        }

        /// <summary>Compara tamaño, comienzo y contenido completo: solo son duplicados los archivos idénticos.</summary>
        public List<Archivo> Duplicados(long minimo, CancellationToken parar)
        {
            Avance = Idioma.De("Buscando archivos del mismo tamaño");
            var grupos = Personales(minimo, parar).GroupBy(f => f.Length).Where(g => g.Count() > 1).OrderByDescending(g => g.Key * (g.Count() - 1)).ToList();
            var iguales = new List<FileInfo[]>();
            int hechos = 0;
            Parallel.ForEach(grupos, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = parar }, t =>
            {
                foreach (var c in t.GroupBy(f => Huella(f, 65536, parar)).Where(g => g.Key != null && g.Count() > 1))
                    foreach (var g in c.GroupBy(f => Huella(f, long.MaxValue, parar)).Where(g => g.Key != null && g.Count() > 1))
                    {
                        // Dos nombres del mismo archivo no son copias: borrar uno no libera nada.
                        var copias = g.GroupBy(f => Identidad(f)).Select(x => x.First()).OrderBy(f => f.CreationTimeUtc).ToArray();
                        if (copias.Length > 1) lock (iguales) iguales.Add(copias);
                    }
                Avance = Idioma.De("Comparados ") + Interlocked.Increment(ref hechos) + Idioma.De(" de ") + grupos.Count + Idioma.De(" grupos");
            });
            // Se muestran los 150 grupos que más espacio pueden liberar.
            var r = new List<Archivo>();
            int numero = 0;
            foreach (var g in iguales.OrderByDescending(g => g[0].Length * (g.Length - 1)).Take(150))
            {
                // Espacios invisibles: distinguen dos grupos que se llamen igual.
                string grupo = g.Length + Idioma.De(" copias de ") + g[0].Name + ", " + Residuo.Texto(g[0].Length) + Idioma.De(" cada una") + new string('\u200B', numero++);
                r.AddRange(g.Select(f => new Archivo { Ruta = f.FullName, Bytes = f.Length, Fecha = f.LastWriteTime, Grupo = grupo }));
            }
            return r;
        }

        static string Identidad(FileInfo f)
        {
            try
            {
                using (var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    FichaArchivo i;
                    if (GetFileInformationByHandle(s.SafeFileHandle, out i)) return i.Volumen + "|" + i.IndiceAlto + "|" + i.IndiceBajo;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return f.FullName;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct FichaArchivo { public uint Atributos; public long Creado, Leido, Escrito; public uint Volumen, TamanoAlto, TamanoBajo, Enlaces, IndiceAlto, IndiceBajo; }
        [DllImport("kernel32.dll")] static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle h, out FichaArchivo i);

        static string Huella(FileInfo f, long hasta, CancellationToken parar)
        {
            try
            {
                using (var h = SHA256.Create())
                using (var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20, FileOptions.SequentialScan))
                {
                    var b = new byte[Math.Min(hasta, 1 << 20)];
                    int n;
                    while (hasta > 0 && (n = s.Read(b, 0, (int)Math.Min(b.Length, hasta))) > 0)
                    {
                        parar.ThrowIfCancellationRequested();
                        h.TransformBlock(b, 0, n, null, 0);
                        hasta -= n;
                    }
                    h.TransformFinalBlock(b, 0, 0);
                    return BitConverter.ToString(h.Hash);
                }
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        /// <summary>Grupos en los que no quedaría ninguna copia.</summary>
        public static bool BorraTodas(IEnumerable<Archivo> lista)
        {
            return lista.Where(a => a.Grupo != null).GroupBy(a => a.Grupo).Any(g => g.Any(a => a.Marcado) && g.All(a => a.Marcado || !a.Intacto));
        }

        public static bool ALaPapelera(IntPtr ventana, string ruta)
        {
            // 0x4000: Windows avisa si el archivo no cabe en la papelera y se perdería.
            var o = new Operacion { ventana = ventana, funcion = 3, desde = ruta + "\0\0", opciones = 0x40 | 0x10 | 0x4 | 0x4000 };
            return SHFileOperation(ref o) == 0 && !o.cancelada && !File.Exists(ruta);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Operacion { public IntPtr ventana; public uint funcion; public string desde; public string hasta; public ushort opciones; [MarshalAs(UnmanagedType.Bool)] public bool cancelada; public IntPtr nombres; public string titulo; }
        [StructLayout(LayoutKind.Sequential)]
        struct InfoPapelera { public int tam; public long bytes; public long elementos; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHFileOperation(ref Operacion o);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHQueryRecycleBin(string raiz, ref InfoPapelera info);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHEmptyRecycleBin(IntPtr ventana, string raiz, int opciones);
    }

    /// <summary>Programa instalado, con su propio desinstalador.</summary>
    public class Instalado
    {
        public string Nombre { get; set; }
        public string Detalle { get; set; }
        public string Tamano { get { return Bytes > 0 ? Residuo.Texto(Bytes) : Idioma.De("Sin datos"); } }
        public long Bytes;
        public string Orden;
        public string Ruta { get; set; }

        public static List<Instalado> Leer(string sid)
        {
            const string k = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";
            var l = new List<Instalado>();
            Desde(l, RegistryHive.LocalMachine, k);
            Desde(l, RegistryHive.LocalMachine, @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall");
            Desde(l, RegistryHive.Users, sid + "\\" + k);
            return l.GroupBy(x => x.Nombre + x.Orden).Select(g => g.First()).OrderByDescending(x => x.Bytes).ThenBy(x => x.Nombre).ToList();
        }

        static void Desde(List<Instalado> l, RegistryHive raiz, string ruta)
        {
            using (var b = RegistryKey.OpenBaseKey(raiz, RegistryView.Registry64))
            using (var k = b.OpenSubKey(ruta))
            {
                if (k == null) return;
                foreach (var n in k.GetSubKeyNames())
                    using (var p = k.OpenSubKey(n))
                    {
                        if (p == null) continue;
                        string nombre = p.GetValue("DisplayName") as string, orden = p.GetValue("UninstallString") as string;
                        if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(orden) || 1.Equals(p.GetValue("SystemComponent")) || p.GetValue("ParentKeyName") != null) continue;
                        if (1.Equals(p.GetValue("WindowsInstaller"))) orden = "msiexec.exe /x" + n;
                        var partes = new[] { p.GetValue("Publisher") as string, p.GetValue("DisplayVersion") as string }.Where(x => !string.IsNullOrWhiteSpace(x));
                        object t = p.GetValue("EstimatedSize");
                        l.Add(new Instalado { Nombre = nombre.Trim(), Detalle = string.Join(", ", partes), Orden = orden, Ruta = Dibujo(p.GetValue("DisplayIcon") as string), Bytes = t is int ? (long)(uint)(int)t << 10 : 0 });
                    }
            }
        }

        /// <summary>DisplayIcon es «archivo» o «archivo,número». El número no hace falta: vale el primer icono.</summary>
        static string Dibujo(string t)
        {
            if (string.IsNullOrWhiteSpace(t)) return null;
            t = Environment.ExpandEnvironmentVariables(t.Trim().Trim('"'));
            int coma = t.LastIndexOf(','), n;
            if (coma > 0 && int.TryParse(t.Substring(coma + 1), out n)) t = t.Substring(0, coma);
            return t.Trim('"');
        }

        /// <summary>Separa el programa de sus argumentos, con o sin comillas.</summary>
        public static string[] Separar(string orden)
        {
            orden = Environment.ExpandEnvironmentVariables(orden.Trim());
            if (orden.StartsWith("\""))
            {
                int f = orden.IndexOf('"', 1);
                if (f > 0) return new[] { orden.Substring(1, f - 1), orden.Substring(f + 1).Trim() };
            }
            // Una ruta sin comillas puede llevar espacios: vale el primer corte que exista de verdad.
            int e = -1;
            foreach (var t in new[] { ".exe", ".bat", ".cmd" })
                for (int i = orden.IndexOf(t, StringComparison.OrdinalIgnoreCase); i >= 0 && e < 0; i = orden.IndexOf(t, i + 4, StringComparison.OrdinalIgnoreCase))
                    if ((i + 4 == orden.Length || orden[i + 4] == ' ') && File.Exists(orden.Substring(0, i + 4))) e = i;
            if (e < 0)
            {
                int p = orden.IndexOf(' '), c = orden.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                // El programa ya no está: se separa por la extensión, salvo que el .exe sea de un argumento.
                if (c > 0 && (p < 0 || c < p || orden.IndexOf('\\') >= 0 && orden.IndexOf('\\') < p)) e = c;
            }
            if (e < 0)
            {
                // Una orden sin ruta ni extensión, como «winget uninstall …».
                int b = orden.IndexOf(' ');
                return b > 0 && orden.IndexOf('\\', 0, b) < 0 ? new[] { orden.Substring(0, b), orden.Substring(b + 1).Trim() } : new[] { orden, "" };
            }
            return new[] { orden.Substring(0, e + 4), orden.Substring(e + 4).Trim() };
        }

        public void Desinstalar()
        {
            var p = Separar(Orden);
            if (p[0].Equals("msiexec.exe", StringComparison.OrdinalIgnoreCase)) p[0] = Path.Combine(Environment.SystemDirectory, "msiexec.exe");
            Process.Start(new ProcessStartInfo(p[0], p[1]) { UseShellExecute = true });
        }
    }
}
