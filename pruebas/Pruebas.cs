using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using SinixZero;

// No cambian Windows: usan un equipo simulado y una clave temporal del Registro.
static class Pruebas
{
    static int fallos;

    static void Prueba(string nombre, Action a)
    {
        try { a(); Console.WriteLine("ok     " + nombre); }
        catch (Exception e) { fallos++; Console.WriteLine("FALLO  " + nombre + ": " + e.Message); }
    }

    static void Cierto(bool x, string m) { if (!x) throw new Exception(m); }

    static Ajuste Uno(params Cambio[] c)
    {
        var a = new Ajuste { Id = "prueba" };
        a.Cambios.AddRange(c);
        return a;
    }

    static Cambio Reg(string v, object d) { return new Cambio { Tipo = TipoCambio.Registro, Objetivo = "HKCU\\Prueba", Valor = v, Dato = d }; }
    static Cambio Svc(string n) { return new Cambio { Tipo = TipoCambio.Servicio, Objetivo = n, Dato = "deshabilitado" }; }

    static int Main(string[] args)
    {
        Idioma.Poner("es");
        if (args.Length == 1 && args[0] == "--lastre")
        {
            var lastre = new byte[300 << 20];
            for (int i = 0; i < lastre.Length; i += 4096) lastre[i] = 1;
            Console.WriteLine("listo");
            System.Threading.Thread.Sleep(20000);
            GC.KeepAlive(lastre);
            return 0;
        }
        var catalogo = Catalogo.Cargar();

        Prueba("el catálogo es coherente", () =>
        {
            Cierto(catalogo.Select(a => a.Id).Distinct().Count() == catalogo.Count, "hay id repetidos");
            var reinicios = new[] { "ninguno", "sesion", "equipo", "edge", "chrome" };
            foreach (var a in catalogo)
            {
                Cierto(a.Cambios.Count > 0, a.Id + " no tiene cambios");
                Cierto(a.Titulo != "" && a.Descripcion != "" && a.Efecto != "", a.Id + " no tiene textos");
                Cierto(reinicios.Contains(a.Reinicio), a.Id + " tiene un reinicio desconocido");
                Cierto(!a.Recomendado || a.Riesgo == Riesgo.Seguro, a.Id + " es recomendado sin ser seguro");
                Cierto(a.Si == null || a.Recomendado && new[] { "modesto", "sin-xbox", "sin-insider" }.Contains(a.Si), a.Id + " tiene una condición no válida");
                Cierto(!a.Juego || a.Riesgo == Riesgo.Seguro && !a.Recomendado && !a.Vanguard, a.Id + " no vale para el modo Juego");
                Cierto(!a.Vanguard || !a.Recomendado, a.Id + " apaga algo de Vanguard y viene recomendado");
                Cierto(a.Fuente == null || a.Fuente.StartsWith("https://learn.microsoft.com/"), a.Id + " tiene una fuente no oficial");
                foreach (var c in a.Cambios.Where(c => c.Tipo == TipoCambio.Registro))
                    Cierto((c.Objetivo.StartsWith("HKCU\\") || c.Objetivo.StartsWith("HKLM\\")) && (c.Dato is int || c.Dato is string), a.Id + " tiene un valor no válido");
            }
        });

        Prueba("no toca la protección esencial de Windows", () =>
        {
            var vetados = new[] { "WinDefend", "WdNisSvc", "SecurityHealthService", "wscsvc", "mpssvc", "BFE", "wuauserv", "UsoSvc", "BITS", "CryptSvc", "RpcSs", "EventLog", "SharedAccess", "Winmgmt", "vgc", "vgk" };
            foreach (var c in catalogo.SelectMany(a => a.Cambios))
            {
                Cierto(c.Tipo != TipoCambio.Servicio || !vetados.Contains(c.Objetivo, StringComparer.OrdinalIgnoreCase), "servicio vetado: " + c.Objetivo);
                Cierto(c.Objetivo.IndexOf("Windows Defender", StringComparison.OrdinalIgnoreCase) < 0, "toca Defender: " + c.Objetivo);
                Cierto(c.Valor != "EnableLUA", "toca UAC");
            }
        });

        Prueba("ningún ajuste apaga a Vanguard sin que el modo Juego lo bloquee", () =>
        {
            var claves = new[] { "DeviceGuard", "HypervisorEnforcedCodeIntegrity", "SecureBoot", "\\TPM", "Hyper-V", "hypervisorlaunchtype", "Riot", "DmaSecurity" };
            foreach (var a in catalogo.Where(a => !a.Vanguard))
                foreach (var c in a.Cambios)
                    Cierto(!claves.Any(k => c.Objetivo.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0), a.Id + " debería estar marcado con vanguard");
            Cierto(catalogo.First(a => a.Id == "integridad-memoria").Vanguard, "falta la integridad de memoria");
        });

        Prueba("Windows Update: un reintento que acaba bien no cuenta como fallo", () =>
        {
            var d = new DateTime(2026, 12, 9);
            Func<string, int, int, Actualizacion> x = (t, dia, res) => new Actualizacion { Titulo = t, Fecha = d.AddDays(dia), Resultado = res };
            var l = WindowsUpdate.Resumir(new[] { x("Seguridad (KB1) (26300.2)", 1, 2), x("Seguridad (KB1) (26300.2)", 0, 4), x("Antivirus KB2267602", 2, 2), x("Controlador", 1, 4) });
            Cierto(l.Count == 2, "quedaron " + l.Count);
            Cierto(l.First(a => a.Titulo.StartsWith("Seguridad")).Bien && l.First(a => a.Titulo.StartsWith("Seguridad")).Fallos == 1, "no contó el reintento");
            Cierto(!l.First(a => a.Titulo == "Controlador").Bien, "ocultó el fallo");
            Cierto(WindowsUpdate.Sospechosas(l, d).Single().Titulo.Contains("KB1"), "no señaló la actualización de Windows");
            Cierto(WindowsUpdate.Sospechosas(l, d.AddDays(5)).Count == 0, "señaló una anterior");
        });

        Prueba("Windows Update: dice qué valor cambió y a cuál", () =>
        {
            var s = new SistemaSimulado();
            var m = new Motor(s, new Copia(null, false));
            var a = Uno(Reg("A", 1), Reg("B", 1), Reg("C", 1));
            m.Aplicar(a);
            Cierto(m.Diferencias(a).Count == 0, "inventó cambios");
            s.EscribirRegistro("HKCU\\Prueba", "A", new ValorRegistro { Clase = "DWord", Dato = 5 });
            s.BorrarRegistro("HKCU\\Prueba", "B");
            var d = m.Diferencias(a);
            Cierto(d.Count == 2 && d[0].EndsWith("Ahora: 5") && d[1].EndsWith("Ahora: borrado"), string.Join(" / ", d));
        });

        Prueba("Windows Update: recuerda, ignora y olvida cada ajuste", () =>
        {
            var m = new Memoria(null);
            var f = new DateTime(2026, 12, 9, 10, 30, 0);
            Cierto(m.Visto("x") == null, "inventó una fecha");
            m.Ver("x", f);
            Cierto(m.Visto("x") == f, "perdió la fecha");
            m.Ignorar("x");
            Cierto(m.Visto("x") == null, "no lo ignoró");
            m.Ver("x", f); m.Olvidar("x");
            Cierto(m.Visto("x") == null, "no lo olvidó");
        });

        Prueba("dos ajustes no cambian lo mismo", () =>
        {
            var r = catalogo.SelectMany(a => a.Cambios).GroupBy(c => (c.Tipo + c.Objetivo + "|" + c.Valor).ToLowerInvariant()).FirstOrDefault(g => g.Count() > 1);
            Cierto(r == null, "repetido: " + (r == null ? "" : r.Key));
        });

        Prueba("aplicar y deshacer todo devuelve el equipo a su estado", () =>
        {
            var s = new SistemaSimulado(catalogo);
            var m = new Motor(s, new Copia(null, false));
            foreach (var a in catalogo)
            {
                Cierto(m.EstadoDe(a) == Estado.Pendiente, a.Id + " no empezó pendiente");
                var e = m.Aplicar(a);
                Cierto(e.Count == 0, a.Id + ": " + string.Join(" ", e));
                Cierto(m.EstadoDe(a) == (a.QuitaApps ? Estado.NoDisponible : Estado.Aplicado), a.Id + " no quedó aplicado");
            }
            foreach (var a in catalogo) Cierto(m.Revertir(a).Count == 0, a.Id + " no se deshizo");
            Cierto(s.Registro.Count == 0, "quedaron valores en el Registro");
            Cierto(s.Servicios.Values.All(v => v == "automatico"), "quedaron servicios cambiados");
            Cierto(s.Tareas.Values.All(v => v), "quedaron tareas cambiadas");
            Cierto(catalogo.All(a => !m.PuedeRevertir(a)), "quedaron copias sin usar");
        });

        Prueba("conserva el primer original si Windows deshace el ajuste", () =>
        {
            var s = new SistemaSimulado();
            s.Servicios["X"] = "automatico-retrasado";
            var m = new Motor(s, new Copia(null, false));
            var a = Uno(Svc("X"));
            m.Aplicar(a);
            s.Servicios["X"] = "manual";
            Cierto(m.EstadoDe(a) == Estado.Pendiente && m.PuedeRevertir(a), "no detectó el cambio externo");
            m.Aplicar(a);
            m.Revertir(a);
            Cierto(s.Servicios["X"] == "automatico-retrasado", "perdió el original: " + s.Servicios["X"]);
        });

        Prueba("un fallo se informa y no impide el resto", () =>
        {
            var s = new SistemaSimulado();
            s.Bloqueados.Add("A");
            var m = new Motor(s, new Copia(null, false));
            var a = Uno(Reg("A", 1), Reg("B", 1));
            Cierto(m.Aplicar(a).Count == 1, "no informó del fallo");
            Cierto(m.EstadoDe(a) == Estado.Parcial, "no aplicó el resto");
            m.Revertir(a);
            Cierto(s.Registro.Count == 0 && !m.PuedeRevertir(a), "no quedó limpio");
        });

        Prueba("lo que ya estaba así no se guarda ni se deshace", () =>
        {
            var s = new SistemaSimulado();
            s.Servicios["X"] = "deshabilitado";
            var m = new Motor(s, new Copia(null, false));
            var a = Uno(Svc("X"));
            m.Aplicar(a);
            Cierto(m.EstadoDe(a) == Estado.Aplicado && !m.PuedeRevertir(a), "se atribuyó un cambio ajeno");
        });

        Prueba("no sube la telemetría de quien ya la tiene a 0", () =>
        {
            var a = catalogo.First(x => x.Id == "telemetria-minima");
            var c = a.Cambios.First(x => x.Valor == "AllowTelemetry");
            var s = new SistemaSimulado();
            s.EscribirRegistro(c.Objetivo, c.Valor, new ValorRegistro { Clase = "DWord", Dato = 0 });
            new Motor(s, new Copia(null, false)).Aplicar(a);
            Cierto((int)s.LeerRegistro(c.Objetivo, c.Valor).Dato == 0, "cambió 0 por 1");
        });

        Prueba("no empeora menús más rápidos ni muestra un buscador oculto", () =>
        {
            foreach (var x in new[] { new { Id = "menu-rapido", Clase = "String", Dato = (object)"0" }, new { Id = "buscador-icono", Clase = "DWord", Dato = (object)0 } })
            {
                var a = catalogo.First(y => y.Id == x.Id);
                var c = a.Cambios.Single();
                var s = new SistemaSimulado();
                s.EscribirRegistro(c.Objetivo, c.Valor, new ValorRegistro { Clase = x.Clase, Dato = x.Dato });
                var m = new Motor(s, new Copia(null, false));
                Cierto(m.EstadoDe(a) == Estado.Aplicado, x.Id + " aparece como pendiente");
                m.Aplicar(a);
                Cierto(Convert.ToString(s.LeerRegistro(c.Objetivo, c.Valor).Dato) == "0", x.Id + " cambió el 0");
            }
        });

        Prueba("lo recomendado depende del equipo", () =>
        {
            var pc = new Equipo { MemoriaGB = 32, UsaXbox = true, Insider = true };
            foreach (var id in new[] { "transparencia", "captura-juegos", "svc-insider" }) Cierto(pc.Motivo(catalogo.First(a => a.Id == id)) != null, "recomendó " + id);
            pc = new Equipo { MemoriaGB = 7.8 };
            Cierto(catalogo.All(a => pc.Motivo(a) == null), "descartó un ajuste útil");
        });

        string raiz = "Software\\SinixZeroPruebas-" + Guid.NewGuid().ToString("N");
        string carpeta = Path.Combine(Path.GetTempPath(), "SinixZeroPruebas-" + Guid.NewGuid().ToString("N"));
        try
        {
            Prueba("Registro real: recupera cada tipo tras cerrar y abrir la app", () =>
            {
                var tipos = new Dictionary<string, object>
                {
                    { "DWord", 7 }, { "QWord", 9000000000L }, { "String", "ñandú" }, { "ExpandString", "%TEMP%\\x" },
                    { "MultiString", new[] { "a", "b" } }, { "Binary", new byte[] { 1, 0, 255 } }
                };
                string clave = "HKEY_CURRENT_USER\\" + raiz + "\\HKCU\\Prueba";
                foreach (var t in tipos) Registry.SetValue(clave, t.Key, t.Value, (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), t.Key));
                Func<Motor> abrir = () => new Motor(new SistemaWindows(SistemaWindows.SidActual(), "HKCU\\" + raiz), new Copia(Path.Combine(carpeta, "originales.json"), false));
                var a = Uno(tipos.Keys.Concat(new[] { "Nuevo" }).Select(t => Reg(t, 1)).ToArray());

                Cierto(abrir().Aplicar(a).Count == 0 && abrir().EstadoDe(a) == Estado.Aplicado, "no se aplicó");
                Cierto(abrir().Revertir(a).Count == 0, "no se deshizo");
                using (var k = Registry.CurrentUser.OpenSubKey(raiz + "\\HKCU\\Prueba"))
                {
                    Cierto(k.GetValue("Nuevo") == null, "quedó un valor nuevo");
                    foreach (var t in tipos)
                    {
                        object v = k.GetValue(t.Key, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                        Cierto(k.GetValueKind(t.Key).ToString() == t.Key, t.Key + " cambió de tipo");
                        bool igual = t.Value is Array ? ((Array)t.Value).Cast<object>().SequenceEqual(((Array)v).Cast<object>()) : t.Value.Equals(v);
                        Cierto(igual, t.Key + " cambió de valor");
                    }
                }
            });

            Prueba("Registro real: deshacer quita la clave que creó y respeta las demás", () =>
            {
                var m = new Motor(new SistemaWindows(SistemaWindows.SidActual(), "HKCU\\" + raiz), new Copia(null, false));
                var a = Uno(new Cambio { Tipo = TipoCambio.Registro, Objetivo = "HKCU\\Clsid\\{x}\\Inproc", Valor = "", Dato = "" }, new Cambio { Tipo = TipoCambio.Registro, Objetivo = "HKCU\\Clsid\\{x}\\Inproc", Valor = "Otro", Dato = 1 });
                Cierto(m.Aplicar(a).Count == 0 && m.EstadoDe(a) == Estado.Aplicado, "no se aplicó");
                Cierto(m.Revertir(a).Count == 0, "no se deshizo");
                Cierto(Registry.CurrentUser.OpenSubKey(raiz + "\\HKCU\\Clsid\\{x}\\Inproc") == null, "quedó la clave");
                Cierto(Registry.CurrentUser.OpenSubKey(raiz + "\\HKCU\\Clsid") == null, "quedaron claves superiores vacías");
                m.Aplicar(a);
                Registry.SetValue("HKEY_CURRENT_USER\\" + raiz + "\\HKCU\\Clsid\\{x}\\Inproc", "Ajeno", 1);
                m.Revertir(a);
                Cierto(Registry.CurrentUser.OpenSubKey(raiz + "\\HKCU\\Clsid\\{x}\\Inproc") != null, "borró una clave con datos ajenos");
            });

            Prueba("Registro real: no quedan claves vacías aunque varios ajustes las compartan", () =>
            {
                Func<string, string, string, Ajuste> uno = (id, clave, valor) => { var x = Uno(new Cambio { Tipo = TipoCambio.Registro, Objetivo = "HKCU\\Comun" + clave, Valor = valor, Dato = 1 }); x.Id = id; return x; };
                var todos = new[] { uno("a", "\\Uno", "1"), uno("b", "\\Uno", "2"), uno("c", "\\Dos\\Tres", "1"), uno("d", "", "1") };
                foreach (var orden in new[] { "0123", "3210", "2031", "1302", "3021" })
                {
                    string archivo = Path.Combine(carpeta, "comun" + orden + ".json");
                    Func<Motor> abrir = () => new Motor(new SistemaWindows(SistemaWindows.SidActual(), "HKCU\\" + raiz), new Copia(archivo, false));
                    foreach (var x in todos) Cierto(abrir().Aplicar(x).Count == 0, "no se aplicó");
                    foreach (var i in orden) Cierto(abrir().Revertir(todos[i - '0']).Count == 0, "no se deshizo");
                    Cierto(Registry.CurrentUser.OpenSubKey(raiz + "\\HKCU\\Comun") == null, "quedaron claves vacías con el orden " + orden);
                    Cierto(Registry.CurrentUser.OpenSubKey(raiz + "\\HKCU") != null, "borró de más");
                }
                Registry.CurrentUser.CreateSubKey(raiz + "\\HKCU\\Comun").Close();
                var m = new Motor(new SistemaWindows(SistemaWindows.SidActual(), "HKCU\\" + raiz), new Copia(null, false));
                foreach (var x in todos) m.Aplicar(x);
                foreach (var x in todos) m.Revertir(x);
                using (var k = Registry.CurrentUser.OpenSubKey(raiz + "\\HKCU\\Comun")) Cierto(k != null && k.SubKeyCount == 0, "no respetó una clave vacía que ya estaba");
            });

            Prueba("arranque: apaga y enciende como el Administrador de tareas", () =>
            {
                var s = new SistemaWindows(SistemaWindows.SidActual(), "HKCU\\" + raiz);
                var i = new Inicio { Clave = "HKCU\\Aprobado", Valor = "X", Activo = true };
                var ar = new Arranque(s, SistemaWindows.SidActual());
                ar.Cambiar(i, false);
                Cierto(Convert.FromBase64String((string)s.LeerRegistro(i.Clave, "X").Dato)[0] == 3 && !i.Activo, "no lo apagó");
                ar.Cambiar(i, true);
                Cierto(Convert.FromBase64String((string)s.LeerRegistro(i.Clave, "X").Dato)[0] == 2 && i.Activo, "no lo encendió");
            });

            var l = new Limpieza(new Dictionary<string, string> { { "%LOCAL%", carpeta }, { "%PERFIL%", Path.Combine(carpeta, "perfil") } });
            Func<string, int, string, string> crear = (ruta, dias, texto) =>
            {
                string f = Path.Combine(carpeta, ruta);
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                File.WriteAllText(f, texto);
                File.SetCreationTimeUtc(f, DateTime.UtcNow.AddDays(-dias));
                File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-dias));
                return f;
            };

            Prueba("limpieza: reconoce cachés de programas que no conoce, y solo la caché", () =>
            {
                string raiz2 = Path.Combine(carpeta, "otras");
                var o = new Limpieza(new Dictionary<string, string> { { "%LOCAL%", Path.Combine(raiz2, "Local") }, { "%ROAMING%", Path.Combine(raiz2, "Roaming") } });
                string pag = crear(@"otras\Roaming\miapp\Cache\Cache_Data\f_1", 0, "12345"), js = crear(@"otras\Roaming\miapp\Code Cache\js\x", 0, "123"), gal = crear(@"otras\Roaming\miapp\Network\Cookies", 0, "galleta"), dat = crear(@"otras\Roaming\miapp\Local Storage\d", 0, "partida"), sw = crear(@"otras\Roaming\miapp\Service Worker\CacheStorage\x", 0, "sin conexion");
                string raro = crear(@"otras\Roaming\juego\Cache\partida.sav", 0, "no es de un navegador"), claude = crear(@"otras\Roaming\Claude\Cache\Cache_Data\f_1", 0, "ajeno");
                string zen = crear(@"otras\Local\zen\Profiles\abc.Default\cache2\entries\A", 0, "1234567"), llave = crear(@"otras\Roaming\zen\Profiles\abc.Default\parent.lock", 0, ""), claves = crear(@"otras\Roaming\zen\Profiles\abc.Default\logins.json", 0, "claves");
                var hay = o.Otras();
                Cierto(string.Join(",", hay.Select(x => x.Nombre)) == "Caché de Miapp,Caché de Zen", "encontró: " + string.Join(",", hay.Select(x => x.Nombre)));
                foreach (var x in hay) { x.Cierra = new string[0]; o.Medir(x); }
                Cierto(hay[0].Bytes == 8 && hay[1].Bytes == 7, "midió " + hay[0].Bytes + " y " + hay[1].Bytes);
                using (new FileStream(gal, FileMode.Open, FileAccess.Read, FileShare.None))
                using (new FileStream(llave, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Cierto(hay.All(x => Limpieza.Abierto(x) != null), "no ve que están abiertos");
                    Cierto(hay.All(x => o.Limpiar(x) == 0) && File.Exists(pag) && File.Exists(zen), "borró la caché de un programa abierto");
                }
                Cierto(o.Limpiar(hay[0]) == 8 && o.Limpiar(hay[1]) == 7, "no liberó lo medido");
                Cierto(!File.Exists(pag) && !File.Exists(js) && !File.Exists(zen), "dejó caché");
                foreach (var f in new[] { gal, dat, sw, raro, claude, claves }) Cierto(File.Exists(f), "borró " + f);
            });

            Prueba("limpieza: dice cuánto no pudo borrar por estar en uso", () =>
            {
                string a = crear(@"enuso\libre", 9, "123"), b = crear(@"enuso\cogido", 9, "12345");
                var x = new Residuo { Rutas = new[] { @"%LOCAL%\enuso" } };
                using (new FileStream(b, FileMode.Open, FileAccess.Read, FileShare.None)) Cierto(l.Limpiar(x) == 3 && x.Saltados == 5, "saltados: " + x.Saltados);
                Cierto(l.Limpiar(x) == 5 && x.Saltados == 0, "no lo borró al soltarse");
            });

            Prueba("limpieza: borra lo viejo y respeta lo nuevo, lo abierto y los enlaces", () =>
            {
                string a = crear(@"basura\sub\viejo", 9, "12345"), b = crear(@"basura\nuevo", 0, "12345"), c = crear(@"basura\abierto", 9, "12345"), d = crear(@"fuera\ajeno", 9, "12345");
                string enlace = Path.Combine(carpeta, @"basura\enlace");
                var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c mklink /J \"" + enlace + "\" \"" + Path.Combine(carpeta, "fuera") + "\"") { UseShellExecute = false, RedirectStandardOutput = true });
                p.WaitForExit();
                Cierto(Directory.Exists(enlace), "no se creó el enlace");
                try
                {
                    var r = new Residuo { Dias = 2, Rutas = new[] { @"%LOCAL%\basura" } };
                    l.Medir(r);
                    Cierto(r.Bytes == 10 && File.Exists(a), "medir no midió bien o borró");
                    Cierto(l.Mayores(r, 1).Count == 1, "la vista previa no respeta el límite");
                    using (File.Open(c, FileMode.Open, FileAccess.Read, FileShare.None)) Cierto(l.Limpiar(r) == 5, "no liberó lo esperado");
                    Cierto(!File.Exists(a) && File.Exists(b) && File.Exists(c) && File.Exists(d), "borró lo que no debía");
                    Cierto(l.Expandir(@"%LOCAL%\basura\enlace").Count == 0 && l.Expandir(@"%LOCAL%\basura\enlace\x").Count == 0, "siguió un enlace");
                }
                finally { Directory.Delete(enlace); }
            });

            Prueba("limpieza: aparta los trabajos guardados en Temp y borra la basura", () =>
            {
                string basura = crear(@"tmp\instalador\a\resto.dat", 9, "12345"), suelto = crear(@"tmp\resto.tmp", 9, "123"), icono = crear(@"tmp\scoped\icono.png", 9, "1");
                var salvar = new List<string>
                {
                    crear(@"tmp\repo\src\datos.bin", 9, "1"), crear(@"tmp\codigo\a\b\hola.PY", 9, "1"), crear(@"tmp\codigo\cache.dat", 9, "1"),
                    crear(@"tmp\dibujo\grande.png", 9, new string('x', 1 << 20)), crear(@"tmp\activa\vieja.dat", 9, "1"), crear(@"tmp\activa\nueva.dat", 0, "1"),
                    crear(@"tmp\nota.docx", 9, "1"), crear(@"tmp\foto.jpg", 9, "1")
                };
                crear(@"tmp\repo\.git\HEAD", 9, "1");
                salvar.AddRange(new[] { crear(@"tmp\copia\proyecto.zip", 9, "1"), crear(@"tmp\web\estilo.css", 9, "1"), crear(@"tmp\datos\mio.db", 9, "1") });
                crear(@"tmp\montaje\setup.dll", 9, "1"); crear(@"tmp\montaje\leeme.txt", 9, "1");
                for (int i = 0; i < 10; i++) salvar.Add(crear(@"tmp\fotos\" + i + ".png", 9, "1"));
                var r = new Residuo { Dias = 2, Protege = true, Rutas = new[] { @"%LOCAL%\tmp" } };
                l.Medir(r);
                Cierto(r.Bytes == 11, "midió " + r.Bytes);
                var vistas = new List<string>(l.Mayores(r, 50).Select(f => f.Ruta));
                Cierto(vistas.Count == 5 && !vistas.Intersect(salvar).Any(), "la vista previa enseña lo que no se borra");
                Cierto(string.Join(" ", r.Apartadas.Select(a => Path.GetFileName(a.Ruta)).OrderBy(x => x)) == "activa codigo copia datos dibujo foto.jpg fotos nota.docx repo web", "apartó " + string.Join(" ", r.Apartadas.Select(a => a.Ruta)));
                Cierto(l.Limpiar(r) == 11, "no liberó lo esperado");
                Cierto(salvar.All(File.Exists), "borró un trabajo");
                Cierto(!File.Exists(basura) && !File.Exists(suelto) && !File.Exists(icono), "dejó basura");
                Cierto(Limpieza.Catalogo().Single(x => x.Rutas.Contains("%LOCAL%\\Temp")).Protege, "Temp no está protegida");
            });

            Prueba("limpieza: el patrón y el comodín solo tocan lo indicado", () =>
            {
                string a = crear(@"nav\Default\Cookies", 0, "1"), b = crear(@"nav\Default\Login Data", 0, "1"), c = crear(@"nav\Profile 1\Cookies", 0, "1"), d = crear(@"nav\Default\sub\Cookies", 0, "1");
                Cierto(l.Limpiar(new Residuo { Rutas = new[] { @"%LOCAL%\nav\*|Cookies*" } }) == 2, "no liberó lo esperado");
                Cierto(!File.Exists(a) && !File.Exists(c) && File.Exists(b) && File.Exists(d), "tocó otro archivo");
            });

            Prueba("limpieza: no toca un programa abierto", () =>
            {
                string a = crear(@"app\x", 9, "1");
                var r = new Residuo { Rutas = new[] { @"%LOCAL%\app" }, Cierra = new[] { System.Diagnostics.Process.GetCurrentProcess().ProcessName } };
                Cierto(l.Limpiar(r) == 0 && File.Exists(a), "borró con el programa abierto");
            });

            Prueba("duplicados: compara el contenido y protege la última copia", () =>
            {
                string igual = new string('a', 70000);
                crear(@"perfil\Fotos\uno.txt", 9, igual); crear(@"perfil\Descargas\dos.txt", 1, igual);
                crear(@"perfil\Fotos\casi.txt", 1, igual.Substring(1) + "b"); crear(@"perfil\AppData\tres.txt", 1, igual);
                var x = l.Duplicados(1000, System.Threading.CancellationToken.None);
                Cierto(x.Count == 2 && x[0].Nombre == "uno.txt" && x[1].Nombre == "dos.txt", "encontró " + string.Join(", ", x.Select(f => f.Nombre)));
                x[1].Marcado = true;
                Cierto(!Limpieza.BorraTodas(x), "no dejó borrar una copia");
                x[0].Marcado = true;
                Cierto(Limpieza.BorraTodas(x), "dejó borrar todas las copias");
                x[0].Marcado = false;
                File.WriteAllText(x[0].Ruta, igual.Substring(1) + "c");
                Cierto(Limpieza.BorraTodas(x), "contó como copia un archivo que ha cambiado");
                var par = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c mklink /H \"" + Path.Combine(carpeta, @"perfil\Fotos\otro.txt") + "\" \"" + x[1].Ruta + "\"") { UseShellExecute = false, RedirectStandardOutput = true });
                par.WaitForExit();
                Cierto(l.Duplicados(1000, System.Threading.CancellationToken.None).Count == 0, "contó dos nombres del mismo archivo como copias");
                File.Delete(x[0].Ruta);
                Cierto(Limpieza.BorraTodas(x), "contó una copia que ya no existe");
            });

            Prueba("el catálogo de limpieza no entra en tus documentos ni contraseñas", () =>
            {
                var malas = new[] { "Documents", "Desktop", "Downloads", "Pictures", "Videos", "Music", "OneDrive", "Login Data", "Bookmarks", "places.sqlite", "logins", "key4", "Saved Games", "Local Storage", "IndexedDB", "System32", "Prefetch", "Content.Outlook" };
                var cat = Limpieza.Catalogo();
                Cierto(cat.Select(r => r.Nombre).Distinct().Count() == cat.Count, "hay nombres repetidos");
                foreach (var r in cat)
                {
                    Cierto(r.Papelera || r.Rutas.Length > 0, r.Nombre + " no tiene rutas");
                    Cierto(!r.Marcado || r.Riesgo == Riesgo.Seguro, r.Nombre + " viene marcado sin ser seguro");
                    foreach (var x in r.Rutas)
                    {
                        Cierto(!malas.Any(m => x.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0), "ruta vetada: " + x);
                        Cierto(x.Contains("|") || x.Split('\\').Length > (x.StartsWith("%LOCAL%\\Temp") || x.StartsWith("%WIN%\\Temp") || x.StartsWith("%WIN%") || x.StartsWith("%LOCAL%") ? 1 : 2), "ruta demasiado amplia: " + x);
                        Cierto(!x.EndsWith("INetCache") && !x.EndsWith("INetCache\\Low"), "ahí guarda Outlook los adjuntos abiertos: " + x);
                        Cierto(!x.EndsWith("\\*") && !x.EndsWith("\\") && !x.EndsWith("%"), "ruta demasiado amplia: " + x);
                        // Son perfiles de navegador completos: dentro hay historial, cookies e inicios de sesión.
                        Cierto(!new[] { "htmlcache", "webcache*", "BrowserCaches", "User Data", "EBWebView" }.Contains(x.Split('\\').Last()), "borra un perfil entero: " + x);
                    }
                }
            });

            Prueba("desinstaladores: separa el programa de sus argumentos", () =>
            {
                Cierto(string.Join("|", Instalado.Separar("\"C:\\A B\\u.exe\" /S")) == "C:\\A B\\u.exe|/S", "con comillas");
                Cierto(string.Join("|", Instalado.Separar("C:\\A B\\u.exe /S")) == "C:\\A B\\u.exe|/S", "sin comillas");
                Cierto(string.Join("|", Instalado.Separar("winget uninstall --product-code A_B")) == "winget|uninstall --product-code A_B", "winget");
                Cierto(string.Join("|", Instalado.Separar("C:\\A B\\quitar.cmd")) == "C:\\A B\\quitar.cmd|", "sin .exe");
                Cierto(string.Join("|", Instalado.Separar("msiexec.exe /x{A}")) == "msiexec.exe|/x{A}", "msiexec");
                string real = crear(@"a b.exe c\quita.exe", 9, "1");
                Cierto(string.Join("|", Instalado.Separar(real + " /S")) == real + "|/S", "ruta real con espacios");
                Cierto(string.Join("|", Instalado.Separar("RunDll32 C:\\x\\ctor.dll,Launch \"C:\\y\\setup.exe\" -l0")) == "RunDll32|C:\\x\\ctor.dll,Launch \"C:\\y\\setup.exe\" -l0", "el .exe es de un argumento");
                Cierto(string.Join("|", Instalado.Separar("winget uninstall --id Foo.exe")) == "winget|uninstall --id Foo.exe", "winget con .exe");
            });

            Prueba("si la copia no se puede guardar, el ajuste no se aplica ni al segundo intento", () =>
            {
                string f = Path.Combine(carpeta, "bloqueada.json");
                File.WriteAllText(f, "{}");
                var s = new SistemaWindows(SistemaWindows.SidActual(), "HKCU\\" + raiz);
                Registry.SetValue("HKEY_CURRENT_USER\\" + raiz + "\\HKCU\\Bloqueo", "X", 7);
                var a = Uno(new Cambio { Tipo = TipoCambio.Registro, Objetivo = "HKCU\\Bloqueo", Valor = "X", Dato = 1 });
                var m = new Motor(s, new Copia(f, false));
                using (File.Open(f, FileMode.Open, FileAccess.Read, FileShare.Read))
                    for (int i = 0; i < 2; i++) Cierto(m.Aplicar(a).Count > 0 && s.LeerRegistro("HKCU\\Bloqueo", "X").Dato.Equals(7), "cambió Windows sin copia");
                Cierto(m.Aplicar(a).Count == 0 && new Motor(s, new Copia(f, false)).PuedeRevertir(a), "no quedó guardado");
            });

            Prueba("dos SinixZero abiertos no se pisan la copia", () =>
            {
                string f = Path.Combine(carpeta, "dos.json");
                var c = Enumerable.Range(0, 4).Select(i => new Copia(f, false)).ToArray();
                System.Threading.Tasks.Parallel.For(0, 40, i => c[i % 4].Agregar("a" + i, new Original { Clave = "k" + i }));
                Cierto(Enumerable.Range(0, 40).All(i => new Copia(f, false).De("a" + i).Count == 1), "se perdió un original");
                c[0].Quitar("a1", new Original { Clave = "k1" });
                Cierto(new Copia(f, false).De("a1").Count == 0 && new Copia(f, false).De("a2").Count == 1, "quitó lo que no era");
            });

            Prueba("un número guardado como texto no cuenta como aplicado", () =>
            {
                Registry.SetValue("HKEY_CURRENT_USER\\" + raiz + "\\HKCU\\Texto", "X", "1");
                var m = new Motor(new SistemaWindows(SistemaWindows.SidActual(), "HKCU\\" + raiz), new Copia(null, false));
                var a = Uno(new Cambio { Tipo = TipoCambio.Registro, Objetivo = "HKCU\\Texto", Valor = "X", Dato = 1 });
                Cierto(m.EstadoDe(a) == Estado.Pendiente && m.Aplicar(a).Count == 0 && m.EstadoDe(a) == Estado.Aplicado, "no lo corrigió");
            });

            Prueba("antes y después: enseña los dos valores y no deja pasar HTML", () =>
            {
                Registry.SetValue("HKEY_CURRENT_USER\\" + raiz + "\\HKCU\\Informe", "X", 7);
                var m = new Motor(new SistemaWindows(SistemaWindows.SidActual(), "HKCU\\" + raiz), new Copia(null, false));
                var a = Uno(new Cambio { Tipo = TipoCambio.Registro, Objetivo = "HKCU\\Informe", Valor = "X", Dato = 1 }, new Cambio { Tipo = TipoCambio.Registro, Objetivo = "HKCU\\Informe", Valor = "Nuevo", Dato = 0 });
                a.Titulo = "<b>título</b>"; a.Categoria = "Una";
                m.Aplicar(a);
                var h = m.Historia(a);
                Cierto(h.Count == 2 && h[0].Antes == "7" && h[0].Ahora == "1" && h[1].Antes == "no existía" && h[1].Ahora == "0", "valores: " + string.Join(", ", h.Select(x => x.Antes + ">" + x.Ahora)));
                string web = Informe.Crear(new[] { new Informe.Entrada { Ajuste = a, Cambios = h } }, "Windows 11", DateTime.Now);
                Cierto(web.Contains("&lt;b&gt;t") && !web.Contains("<b>t") && !web.Contains(SistemaWindows.SidActual()) && !web.Contains(Environment.UserName + "<"), "no protege el texto");
            });

            Prueba("el vigilante cuenta solo lo que se aplicó y luego cambió", () =>
            {
                var s = new SistemaWindows(SistemaWindows.SidActual(), "HKCU\\" + raiz);
                var m = new Motor(s, new Copia(null, false));
                var lista = new[] { "uno", "dos", "tres" }.Select(n => { var a = Uno(new Cambio { Tipo = TipoCambio.Registro, Objetivo = "HKCU\\Vigia", Valor = n, Dato = 1 }); a.Id = n; return a; }).ToList();
                var v = new Memoria(null);
                m.Aplicar(lista[0]); m.Aplicar(lista[1]);
                v.Ver("uno", DateTime.Now.AddDays(-3)); v.Ver("dos", DateTime.Now);
                s.EscribirRegistro("HKCU\\Vigia", "dos", new ValorRegistro { Clase = "DWord", Dato = 0 });
                Cierto(string.Join(",", Comprobacion.Deshechos(lista, m, v, false)) == "dos", "contó otra cosa");
                Cierto(v.Visto("uno") > DateTime.Now.AddDays(-1), "no anotó que sigue bien");
                v.Ignorar("dos");
                Cierto(Comprobacion.Deshechos(lista, m, v, false).Count == 0, "avisa de lo que pediste dejar así");
            });

            Prueba("arranque: nombres de las apps de la Tienda", () => Cierto(Arranque.NombreDe("SpotifyAB.SpotifyMusic_zpdnekdrzrea0") == "Spotify Music" && Arranque.NombreDe("MSTeams_8wekyb3d8bbwe") == "MSTeams", "nombre raro"));

            Prueba("una copia dañada detiene la app en vez de perderse", () =>
            {
                Directory.CreateDirectory(carpeta);
                string f = Path.Combine(carpeta, "rota.json");
                File.WriteAllText(f, "{rota");
                try { new Copia(f, false); }
                catch (InvalidDataException) { return; }
                throw new Exception("aceptó una copia dañada");
            });
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(raiz, false);
            if (Directory.Exists(carpeta)) Directory.Delete(carpeta, true);
        }

        Prueba("lee Vanguard y el historial de Windows Update de este equipo", () =>
        {
            var v = Vanguard.Leer();
            Cierto(v.Count == 5, "faltan requisitos");
            var h = WindowsUpdate.Leer();
            Console.WriteLine("       Vanguard: " + string.Join(", ", v.Select(x => x.Nombre + "=" + (x.Bien == null ? "?" : x.Bien.Value ? "si" : "no"))) + ". Historial: " + h.Count + ", sin instalar " + h.Count(x => !x.Bien));
        });

        Prueba("la memoria solo suelta programas en reposo", () =>
        {
            Func<string, long, long, GrupoRam> g = (n, mb, cpu) => new GrupoRam { Clave = n, Bytes = mb << 20, Detalle = { { n.GetHashCode(), new Medida { Bytes = mb << 20, Procesador = cpu } } }, Protegido = Ram.EsProtegido(n) };
            var antes = new[] { g("quieta", 500, 10), g("trabaja", 500, 10), g("delante", 500, 10), g("poca", 4, 10), g("VALORANT-Win64-Shipping", 4000, 10), g("vgtray", 50, 10), g("explorer", 300, 10) };
            var ahora = new[] { g("quieta", 500, 10), g("trabaja", 500, 9000000), g("delante", 500, 10), g("poca", 4, 10), g("VALORANT-Win64-Shipping", 4000, 10), g("vgtray", 50, 10), g("explorer", 300, 10), g("nueva", 500, 0) };
            ahora[2].EnPantalla = true;
            Cierto(string.Join(",", Ram.EnReposo(antes, ahora).Select(x => x.Clave)) == "quieta", "soltaría algo más");
        });

        Prueba("la memoria mira cada proceso por separado", () =>
        {
            Func<long, GrupoRam> navegador = cpu => new GrupoRam { Clave = "navegador", Bytes = 300L << 20, Procesos = { 1, 2, 3 }, Detalle = {
                { 1, new Medida { Bytes = 100L << 20, Procesador = cpu } }, { 2, new Medida { Bytes = 100L << 20 } }, { 3, new Medida { Bytes = 100L << 20, Procesador = cpu / 12 } } } };
            var antes = new[] { navegador(0) };
            var ahora = new[] { navegador(6000000) };     // el 1 usa un 60 % de un núcleo y el 3, un 5 %
            Cierto(string.Join(",", Ram.EnReposo(antes, ahora)[0].Procesos) == "2", "sin pedirlo suelta algo más que lo quieto");
            Cierto(string.Join(",", Ram.EnReposo(antes, ahora, null, true)[0].Procesos) == "2,3", "al pedirlo no llega a los que solo laten, o toca el que trabaja");
            Cierto(ahora[0].Procesos.Count == 3, "cambia el grupo original");
        });

        Prueba("avisa de quién guarda RAM para gráficos, sin señalar al escritorio ni a lo que usas", () =>
        {
            Func<string, long, GrupoRam> g = (n, mb) => new GrupoRam { Clave = n, Graficos = mb << 20, Protegido = Ram.EsProtegido(n) };
            var juego = g("juego", 5000);
            juego.EnPantalla = true;
            Cierto(Ram.MuchosGraficos(new[] { g("dwm", 3000), juego, g("capa", 900), g("otro", 800) }).Clave == "capa", "elige mal");
            Cierto(Ram.MuchosGraficos(new[] { g("poco", 300) }) == null, "avisa por poco");
            var l = Ram.Programas();
            long t = Ram.LeerGraficos(l);
            Console.WriteLine("       gráfica integrada: " + (t >> 20) + " MB; con dato, " + l.Count(x => x.Graficos > 0) + " programas");
        });

        Prueba("suelta lo olvidado a los diez minutos, una sola vez, y nunca lo que usas", () =>
        {
            var o = new Olvidados();
            var no = new HashSet<string> { "excluido" };
            Func<string, int, long, bool, GrupoRam> g = (n, pid, cpu, delante) => new GrupoRam { Clave = n, Procesos = { pid }, Detalle = { { pid, new Medida { Bytes = 90L << 20, Procesador = cpu } } }, EnPantalla = delante, Protegido = Ram.EsProtegido(n) };
            Func<long, bool, string> mira = (trabajo, soltar) => string.Join(",", o.Mirar(new[] { g("quieto", 1, 100, false), g("trabaja", 2, trabajo * 40000000, false), g("delante", 3, 100, true), g("excluido", 4, 100, false), g("dwm", 5, 100, false) }, no, soltar).Select(x => x.Clave));
            Cierto(mira(1, true) == "" && mira(2, true) == "", "suelta antes de tiempo");
            Cierto(mira(3, false) == "", "suelta aunque sobre memoria");
            Cierto(mira(4, true) == "quieto", "no suelta el olvidado, o suelta otro");
            Cierto(mira(5, true) == "", "insiste con el que ya soltó");
            o.Mirar(new[] { g("quieto", 1, 90000000, false) }, no, true);
            Cierto(o.Mirar(new[] { g("quieto", 1, 90000000, false) }, no, true).Count == 0 && o.Mirar(new[] { g("quieto", 1, 90000000, false) }, no, true).Count == 1, "no vuelve a contar cuando trabaja");
            Cierto(o.Mirar(new[] { g("otro", 1, 5, false) }, no, true).Count == 0, "confunde un proceso nuevo con el que tenía su número");
        });

        Prueba("de los servicios solo suelta los de otros programas", () =>
        {
            var rutas = new Dictionary<int, string> { { 1, @"C:\Program Files\Marca\ayuda.exe" }, { 2, @"C:\Windows\System32\svchost.exe" }, { 3, @"C:\ProgramData\Microsoft\Windows Defender\Platform\4\MsMpEng.exe" }, { 4, @"C:\Program Files\Riot Vanguard\vgc.exe" }, { 5, null }, { 6, @"C:\Program Files\Marca\trabaja.exe" }, { 7, @"C:\Program Files (x86)\EasyAntiCheat\EasyAntiCheat.exe" } };
            Func<int, GrupoRam> s = vez => { var x = new GrupoRam { Clave = "*", Protegido = true }; foreach (int p in rutas.Keys) x.Detalle[p] = new Medida { Bytes = 40L << 20, Procesador = p == 6 ? vez * 5000000 : 0 }; return x; };
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var r = Ram.ServiciosAjenos(new[] { s(0) }, new[] { s(1) }, p => rutas[p] == null ? null : rutas[p].Replace(@"C:\Windows", windows));
            Cierto(r != null && string.Join(",", r.Procesos) == "1" && r.Bytes == 40L << 20, "elige mal: " + (r == null ? "nada" : string.Join(",", r.Procesos)));
            Cierto(Ram.EsServicioAjeno(@"C:\WindowsViejo\x.exe", @"C:\Windows"), "confunde el principio de una carpeta con otra");
        });

        Prueba("el historial de memoria cuenta lo de hoy y aguanta líneas rotas", () =>
        {
            var ahora = new DateTime(2026, 12, 31, 20, 0, 0);
            Cierto(DiarioRam.Resumen(new string[0], ahora).StartsWith("Aún"), "vacío");
            var l = new[] { "roto", "x|y|z", DiarioRam.Linea(ahora.AddDays(-1), 900L << 20, "ayer"), DiarioRam.Linea(ahora.AddHours(-3), 500L << 20, "uno"), DiarioRam.Linea(ahora.AddHours(-1), 700L << 20, "dos") };
            var t = DiarioRam.Resumen(l, ahora).Split('\n');
            Cierto(t[0] == "Hoy, 2 veces. La mayor, de " + Residuo.Texto(700L << 20) + ".", t[0]);
            Cierto(t.Length == 4 && t[1].StartsWith("19:00") && t[1].EndsWith("dos") && t[3].EndsWith("ayer"), string.Join(" / ", t));
        });

        Prueba("la memoria se libera sola solo cuando falta y sin insistir", () =>
        {
            var hoy = new DateTime(2026, 1, 1);
            var poca = new FotoRam { Total = 100, Cache = 5, Libre = 4 };
            var justa = new FotoRam { Total = 100, Cache = 30, Libre = 1 };
            Cierto(Ram.Toca(poca, hoy, DateTime.MinValue), "no actúa con un 9 % disponible");
            Cierto(!Ram.Toca(poca, hoy, hoy.AddMinutes(-2)), "insiste a los dos minutos");
            Cierto(!Ram.Toca(justa, hoy, DateTime.MinValue), "cuenta la caché como ocupada");
        });

        Prueba("la memoria respeta tu límite, lo que no quieres tocar y lo que rebota", () =>
        {
            var hoy = new DateTime(2026, 1, 1);
            var justa = new FotoRam { Total = 100, Libre = 25 };
            Cierto(!Ram.Toca(justa, hoy, DateTime.MinValue, 20) && Ram.Toca(justa, hoy, DateTime.MinValue, 30), "no usa el límite elegido");
            Func<string, long, GrupoRam> g = (n, mb) => new GrupoRam { Clave = n, Bytes = mb << 20, Detalle = { { n.GetHashCode(), new Medida { Bytes = mb << 20 } } } };
            var antes = new[] { g("rebota", 500), g("aguanta", 500), g("apenas", 25), g("cerrado", 500) };
            Cierto(Ram.EnReposo(antes, antes, new HashSet<string> { "aguanta" }).All(x => x.Clave != "aguanta"), "toca lo excluido");
            var rebotan = Ram.Rebotan(antes, new[] { g("rebota", 100), g("aguanta", 100), g("apenas", 24), g("cerrado", 100) }, new[] { g("rebota", 450), g("aguanta", 150), g("apenas", 25) });
            Cierto(string.Join(",", rebotan) == "rebota", "rebotan: " + string.Join(",", rebotan));
            var d = new Descanso();
            d.Apuntar(rebotan, hoy);
            Cierto(d.Filtrar(antes, hoy.AddMinutes(29)).All(x => x.Clave != "rebota"), "no lo deja descansar");
            Cierto(d.Filtrar(antes, hoy.AddMinutes(30)).Count == 4, "no vuelve a contar con él");
        });

        Prueba("Inicio solo propone lo que hace falta", () =>
        {
            Cierto(Paso.Lista(0, 200L << 20, 0.5, 0.5, 5, 0).Count == 0, "propone algo sin motivo");
            var l = Paso.Lista(2, 3L << 30, 0.05, 0.1, 9, 1);
            Cierto(l.Count == 5 && l.All(x => x.Titulo != "" && x.Boton != ""), "faltan avisos: " + l.Count);
            Cierto(l[0].Boton == "Revisar" && l.Count(x => x.Boton == "Limpiar") == 1, "orden o avisos repetidos");
        });

        Prueba("suelta de verdad la memoria de un programa quieto", () =>
        {
            // Un proceso propio reserva 300 MB y se queda dormido.
            using (var p = Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "--lastre") { UseShellExecute = false, RedirectStandardOutput = true }))
            {
                try
                {
                    p.StandardOutput.ReadLine();
                    p.Refresh();
                    long antes = p.WorkingSet64;
                    Cierto(antes > 300L << 20, "el lastre no ocupa memoria");
                    Cierto(Ram.Soltar(new[] { new GrupoRam { Procesos = { p.Id } } }) == 1, "Windows no dejó soltarla");
                    p.Refresh();
                    Cierto(p.WorkingSet64 < antes / 4, "sigue ocupando " + (p.WorkingSet64 >> 20) + " MB");
                    Cierto(!p.HasExited, "se cerró");
                    Console.WriteLine("       de " + (antes >> 20) + " MB a " + (p.WorkingSet64 >> 20) + " MB");
                }
                finally { p.Kill(); p.WaitForExit(5000); }
            }
        });

        Prueba("lee la memoria y los programas de este equipo", () =>
        {
            var r = Stopwatch.StartNew();
            var f = Ram.Leer();
            long t1 = r.ElapsedMilliseconds; r.Restart();
            var l = Ram.Programas();
            long t2 = r.ElapsedMilliseconds; r.Restart();
            Ram.Leer();
            long t3 = r.ElapsedMilliseconds;
            Cierto(f.Total > 0 && f.Disponible > 0 && f.Disponible < f.Total, "números imposibles");
            var yo = Process.GetCurrentProcess();
            var mio = l.FirstOrDefault(g => g.Procesos.Contains(yo.Id));
            Cierto(mio != null && mio.Bytes > 0 && mio.Bytes <= yo.WorkingSet64 * 2 && Math.Abs(mio.Reservado - yo.PrivateMemorySize64) < 20 << 20, "no reconoce este proceso");
            Console.WriteLine("       disponible " + Residuo.Texto(f.Disponible) + " de " + Residuo.Texto(f.Total) + ", caché " + Residuo.Texto(f.Cache) + ", libre " + Residuo.Texto(f.Libre) + ", pedida " + Residuo.Texto(f.Comprometida) + ". Lectura: " + t1 + ", " + t2 + " y " + t3 + " ms");
            foreach (var g in l.Take(6)) Console.WriteLine("       " + Ram.NombreDe(g) + ": " + g.Uso + (g.Protegido ? " (protegido)" : "") + (g.ConVentana ? " (ventana)" : ""));
        });

        Prueba("al jugar frena lo de fondo y nada más", () =>
        {
            var l = new[] { "juego", "chrome", "Discord", "steam", "steamwebhelper", "obs64", "elegido", "ayudante", "raro" }.Select((n, i) => new GrupoRam { Clave = n, Nombre = n, Procesos = new List<int> { i + 1 }, EnPantalla = n == "juego" }).ToList();
            l.Add(new GrupoRam { Clave = "*", Protegido = true, Procesos = new List<int> { 50 } });
            l.Add(new GrupoRam { Clave = "RiotClientServices", Protegido = Ram.EsProtegido("RiotClientServices"), Procesos = new List<int> { 51 } });
            Func<int, string> ruta = p => p == 9 ? null : p == 8 ? @"C:\Juegos\uno\bin\ayudante.exe" : @"C:\Programas\" + p + ".exe";
            string si = string.Join(",", Freno.Elegir(l, new HashSet<string> { "elegido" }, @"C:\Juegos\uno\juego.exe", ruta));
            Cierto(si == "2,5", "frenaría " + si);
            Cierto(Freno.EsJuego("FortniteClient-Win64-Shipping") && Freno.EsJuego("RobloxPlayerBeta") && !Freno.EsJuego("zen") && !Freno.EsJuego("vlc") && !Freno.EsJuego("explorer"), "confunde qué es un juego");
            Cierto(Freno.Resumen("2026-12-31 21:10|Fortnite|42|63").Contains("Fortnite") && Freno.Resumen("roto") == null && Freno.Resumen(null) == null, "resumen");
        });

        Prueba("al salir del juego cada programa vuelve a como estaba", () =>
        {
            using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ping", "-n 30 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true }))
            {
                try
                {
                    p.PriorityClass = System.Diagnostics.ProcessPriorityClass.Normal;     // la hereda de quien lanza las pruebas
                    var f = Freno.Frenar(new[] { p.Id });
                    p.Refresh();
                    Cierto(f.Count == 1 && f[0].Prioridad && f[0].Eficiencia && p.PriorityClass == System.Diagnostics.ProcessPriorityClass.BelowNormal, "no lo frenó");
                    Cierto(Freno.Frenar(new[] { p.Id }).Count == 0, "lo frena dos veces");
                    Cierto(Freno.Soltar(new[] { new Freno.Frenado { Pid = p.Id, Hora = 1, Prioridad = true } }) == 0, "toca un proceso que heredó el número");
                    Cierto(Freno.Soltar(new[] { Freno.Frenado.Leer(f[0].ToString()) }) == 1, "no lo devolvió");
                    p.Refresh();
                    Cierto(p.PriorityClass == System.Diagnostics.ProcessPriorityClass.Normal && Freno.Frenar(new[] { p.Id }).Count == 1, "no quedó como estaba");
                }
                finally { p.Kill(); }
            }
        });

        Prueba("idiomas: nada se queda sin traducir", () =>
        {
            var en = Idioma.Cargar();
            var faltan = new List<string>();
            Action<string> mirar = x => { string t; if (!en.TryGetValue(x, out t)) faltan.Add(x); else if (x.Trim() != "" && t != "" && (x.EndsWith(" ") != t.EndsWith(" "))) faltan.Add("[espacio] " + x); };
            foreach (var a in catalogo) foreach (var x in new[] { a.Categoria, a.Titulo, a.Descripcion, a.Efecto }) mirar(x);
            foreach (var r in Limpieza.Catalogo().Where(r => r.Grupo != "Navegadores" || r.Nombre.Contains("Firefox"))) foreach (var x in new[] { r.Grupo, r.Nombre, r.Nota }) mirar(x);
            string src = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\src");
            if (Directory.Exists(src))
                foreach (var f in Directory.GetFiles(src, "*.cs"))
                    foreach (System.Text.RegularExpressions.Match x in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), "Idioma\\.(?:De|Con)\\(\"((?:\\\\.|[^\"\\\\])*)\""))
                        mirar(x.Groups[1].Value.Replace("\\\"", "\"").Replace("\\n", "\n"));
            Cierto(faltan.Count == 0, faltan.Count + " sin traducir: " + string.Join(" | ", faltan.Take(8)));
            Idioma.Poner("en");
            try
            {
                Cierto(Catalogo.Cargar().Any(a => a.Titulo == "Uninstall Copilot") && Limpieza.Catalogo().Any(r => r.Nombre == "Chrome cache") && Idioma.De("no está") == "no está", "no traduce el catálogo");
                Cierto(Silencio.Tope("moderate") == null && Silencio.Ejecutar("--apply recommended --risk whatever".Split(' ')) == Silencio.MalPedido, "órdenes en inglés");
            }
            finally { Idioma.Poner("es"); }
        });

        Prueba("la lista pública de ajustes dice lo mismo que el programa", () =>
        {
            string docs = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\docs");
            if (!Directory.Exists(docs)) return;
            try
            {
                foreach (var x in new[] { new[] { "en", "TWEAKS.md" }, new[] { "es", "AJUSTES.md" } })
                {
                    Idioma.Poner(x[0]);
                    string t = File.ReadAllText(Path.Combine(docs, x[1])).Replace("\r", "");
                    foreach (var a in Catalogo.Cargar())
                        Cierto(t.Contains("\n### " + a.Titulo + "\n") && t.Contains(a.Efecto) && t.Contains("```text\n" + string.Join("\n", a.Cambios.Select(c => c.Describir())) + "\n```"), a.Id + " no coincide en " + x[1] + ": ejecuta docs/list.ps1");
                    Cierto(System.Text.RegularExpressions.Regex.Matches(t, "\n### ").Count == Catalogo.Cargar().Count, "sobran ajustes en " + x[1]);
                }
            }
            finally { Idioma.Poner("es"); }
        });

        Prueba("las órdenes a PowerShell van a la vista y avisan si fallan", () =>
        {
            Cierto(SistemaWindows.PowerShell("if (@(Get-AppxPackage | Select-Object -First 1).Count -ne 1) { throw 'nada' }", 60000) == 0, "no ve las apps");
            Cierto(SistemaWindows.PowerShell("$p = 1; if ($p -eq 1) { throw 'a propósito' }", 60000) == 1, "no avisa del fallo");
            string src = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\src");
            if (Directory.Exists(src)) foreach (var f in Directory.GetFiles(src, "*.cs")) Cierto(!System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(f), "-Enc|ExecutionPolicy|DownloadString", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "orden escondida en " + Path.GetFileName(f));
        });

        Prueba("sin ventana solo aplica lo seguro, salvo que se pida", () =>
        {
            var m = new Motor(new SistemaSimulado(catalogo), new Copia(null, false));
            var e = new Equipo { MemoriaGB = 16 };
            var r = Silencio.Elegir(catalogo, null, Riesgo.Seguro, m, e, false);
            Cierto(r.Aplicar.Count > 10, "recomendados: " + r.Aplicar.Count);
            Cierto(r.Aplicar.All(a => a.Recomendado && a.Riesgo == Riesgo.Seguro && !a.QuitaApps), "recomendado trae algo más");
            var todos = catalogo.Select(a => a.Id).Concat(new[] { "inventado" }).ToList();
            var t = Silencio.Elegir(catalogo, todos, Riesgo.Seguro, m, e, false);
            Cierto(t.Aplicar.All(a => a.Riesgo == Riesgo.Seguro), "se cuela un riesgo mayor");
            Cierto(t.Notas.Any(n => n.Contains("inventado")), "no avisa del desconocido");
            Cierto(Silencio.Elegir(catalogo, todos, Riesgo.Inseguro, m, e, false).Aplicar.Any(a => a.Vanguard), "sin Vanguard debería entrar todo");
            Cierto(!Silencio.Elegir(catalogo, todos, Riesgo.Inseguro, m, e, true).Aplicar.Any(a => a.Vanguard), "no respeta Vanguard");
            foreach (var a in r.Aplicar) Cierto(m.Aplicar(a).Count == 0, a.Id);
            Cierto(Silencio.Elegir(catalogo, null, Riesgo.Seguro, m, e, false).Aplicar.Count == 0, "repetirlo no debería cambiar nada");
        });

        Prueba("sin ventana rechaza lo que no entiende", () =>
        {
            Cierto(Silencio.Tope(null) == Riesgo.Seguro && Silencio.Tope("MODERADO") == Riesgo.Moderado && Silencio.Tope("todo") == null && Silencio.Tope("2") == null, "riesgo");
            Cierto(Silencio.Leer("{\"sinixzero\":1,\"ajustes\":[\"a\",\"b\"]}").Count == 2, "selección");
            foreach (var mal in new[] { "{}", "{\"ajustes\":3}" }) { bool f = false; try { Silencio.Leer(mal); } catch (InvalidDataException) { f = true; } Cierto(f, mal); }
            foreach (var mal in new[] { "--aplicar", "--aplicar recomendado --riesgo", "--aplicar recomendado --riesgo todo", "--aplicar recomendado --otra cosa", "--aplicar C:\\no\\existe.json" })
                Cierto(Silencio.Ejecutar(mal.Split(' ')) == Silencio.MalPedido, mal);
        });

        Prueba("lee todo el catálogo en este Windows sin cambiar nada", () =>
        {
            var m = new Motor(new SistemaWindows(SistemaWindows.SidActual()), new Copia(null, false));
            foreach (var g in catalogo.GroupBy(a => m.EstadoDe(a))) Console.WriteLine("       " + g.Key + ": " + g.Count());
        });

        Prueba("no confunde una clave suelta con un servicio instalado", () =>
        {
            var s = new SistemaWindows(SistemaWindows.SidActual());
            var hay = new HashSet<string>(System.ServiceProcess.ServiceController.GetServices().Concat(System.ServiceProcess.ServiceController.GetDevices()).Select(x => x.ServiceName), StringComparer.OrdinalIgnoreCase);
            foreach (var c in catalogo.SelectMany(x => x.Cambios).Where(c => c.Tipo == TipoCambio.Servicio))
                Cierto(hay.Contains(c.Objetivo) == (s.LeerServicio(c.Objetivo) != null), c.Objetivo);
        });

        Console.WriteLine(fallos == 0 ? "Todo correcto" : fallos + " fallos");
        return fallos == 0 ? 0 : 1;
    }
}
