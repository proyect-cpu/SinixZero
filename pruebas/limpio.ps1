# Aplica, deshace y borra de verdad. Solo para un Windows que se pueda tirar: lo lanza GitHub.
param([ValidateSet('ajustes', 'resto', 'memoria')]$Parte = 'ajustes')
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Esta prueba cambia Windows de verdad. Solo se ejecuta en los equipos desechables de GitHub.' }
$raiz = Split-Path $PSScriptRoot
$exe = Join-Path $raiz 'dist\SinixZero.exe'
$sale = Join-Path $raiz 'resultado'
New-Item -ItemType Directory -Force $sale | Out-Null
$script:fallos = 0
# Windows puede proteger este valor. Debe avisar y no dejar rastro.
$protegido = 'widgets'
function Di($t) { Write-Output $t; [IO.File]::AppendAllText("$sale\$Parte.txt", "$t`r`n") }
function Fallo($t) { $script:fallos++; Di "FALLO $t" }

[void][Reflection.Assembly]::LoadFile($exe)
# Estos equipos están en inglés: se comprueba que lo detecta y se sigue en español, que es como están escritas las pruebas.
$detecta = [SinixZero.Idioma]::Elegido(); if ([Globalization.CultureInfo]::CurrentUICulture.TwoLetterISOLanguageName -eq 'en' -and $detecta -ne 'en') { throw "No detecta el idioma de Windows: $detecta" }
New-Item 'HKCU:\Software\SinixZero' -Force | Out-Null; Set-ItemProperty 'HKCU:\Software\SinixZero' Idioma es; [SinixZero.Idioma]::Poner('es')
$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$sis = [SinixZero.SistemaWindows]::new($sid, [NullString]::Value)
$cat = [SinixZero.Catalogo]::Cargar()
$w = Get-CimInstance Win32_OperatingSystem
Di "$($w.Caption) $($w.BuildNumber) $($env:PROCESSOR_ARCHITECTURE); administrador: $([SinixZero.SistemaWindows]::EsAdministrador())"

# Foto independiente del motor.
function Foto($a) {
    $f = New-Object Collections.Generic.List[string]
    foreach ($c in $a.Cambios) {
        switch ("$($c.Tipo)") {
            'Registro' {
                $r = $sis.Resolver($c.Objetivo); $i = $r.IndexOf('\')
                $h = if ($r.Substring(0, $i) -eq 'HKLM') { 'LocalMachine' } else { 'Users' }
                $partes = $r.Substring($i + 1).Split('\'); $hay = 0; $v = '-'
                $k = [Microsoft.Win32.RegistryKey]::OpenBaseKey($h, 'Registry64')
                foreach ($p in $partes) { $k = $k.OpenSubKey($p); if (!$k) { break }; $hay++ }
                if ($k -and $k.GetValueNames() -contains $c.Valor) { $v = "$($k.GetValueKind($c.Valor)):$(@($k.GetValue($c.Valor)) -join ',')" }
                $f.Add("$($c.Objetivo)\$($c.Valor) claves=$hay valor=$v")
            }
            'Servicio' {
                $k = [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey("SYSTEM\CurrentControlSet\Services\$($c.Objetivo)")
                if ($k) { $f.Add("$($c.Objetivo) inicio=$($k.GetValue('Start')) retraso=$($k.GetValue('DelayedAutostart'))") }
            }
            'Tarea' { $f.Add("$($c.Objetivo) $($sis.LeerTarea($c.Objetivo))") }
        }
    }
    , $f
}
function Compara($id, $a, $b) { for ($i = 0; $i -lt $a.Count; $i++) { if ($a[$i] -ne $b[$i] -and !($id -match $protegido -and $b[$i] -match 'valor=-$')) { Fallo "$id no quedó igual: $($a[$i]) => $($b[$i])" } } }

if ($Parte -eq 'memoria') {
    function Mb($n) { '{0:n0} MB' -f ($n / 1MB) }
    # Un programa de prueba llena la memoria hasta dejar menos del 30 % y se queda quieto.
    $come = "$sale\comilon.exe"
    Add-Type -OutputType ConsoleApplication -OutputAssembly $come -TypeDefinition 'using System;using System.Collections.Generic;public class C{public static void Main(string[] a){var l=new List<byte[]>();var r=new Random(1);for(int n=int.Parse(a[0]);n>0;n--){var b=new byte[1<<26];for(int i=0;i<b.Length;i+=4096)BitConverter.GetBytes(r.Next()).CopyTo(b,i);l.Add(b);}System.Threading.Thread.Sleep(600000);GC.KeepAlive(l);}}'
    $f = [SinixZero.FotoRam]::Rapida(); $lenta = [SinixZero.Ram]::Leer()
    if ([Math]::Abs($f.Disponible - $lenta.Disponible) -gt $f.Total * 0.03) { Fallo "las dos lecturas no coinciden: $(Mb $f.Disponible) y $(Mb $lenta.Disponible)" }
    $trozos = [int](($f.Disponible - $f.Total * 0.2) / 64MB)
    $c = Start-Process $come $trozos -PassThru -WindowStyle Hidden
    for ($i = 0; $i -lt 60 -and [SinixZero.FotoRam]::Rapida().ParteLibre -gt 0.28; $i++) { Start-Sleep 1 }
    $c.Refresh(); $lleno = $c.WorkingSet64
    Di "lleno: el programa ocupa $(Mb $lleno), queda el $([int]([SinixZero.FotoRam]::Rapida().ParteLibre * 100)) %"

    $a = [SinixZero.AjustesRam]::new(); $a.Sola = $true; $a.Umbral = 30; $a.SegundoPlano = $true; [void]$a.NoTocar.Add('otro'); $a.Guardar()
    $b = [SinixZero.AjustesRam]::Leer()
    if (!$b.Sola -or $b.Umbral -ne 30 -or !$b.SegundoPlano -or !$b.NoTocar.Contains('OTRO')) { Fallo 'los ajustes de memoria no se guardan bien' }
    try { [SinixZero.Fondo]::Activar($true, $true) } catch { Di "sin Explorador: $($_.Exception.Message)"; [SinixZero.Fondo]::Activar($true, $false) }
    for ($i = 0; $i -lt 15 -and ![SinixZero.Fondo]::Abierto; $i++) { Start-Sleep 1 }
    $p = Get-Process SinixZero -ErrorAction SilentlyContinue | Select-Object -First 1
    if (!$p) { Fallo 'el segundo plano no se abre' }
    else {
        $run = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').SinixZero
        if ($run -ne "`"$exe`" --segundo-plano") { Fallo "arranque: $run" }
        for ($i = 0; $i -lt 40; $i++) { Start-Sleep 1; $c.Refresh(); if ($c.WorkingSet64 -lt $lleno / 2) { break } }
        if ($c.WorkingSet64 -ge $lleno / 2) { Fallo "no liberó: el programa sigue en $(Mb $c.WorkingSet64)" } else { Di "liberó solo a los $i s: $(Mb $lleno) => $(Mb $c.WorkingSet64)" }
        Start-Sleep 14; $p.Refresh(); $t = $p.TotalProcessorTime.TotalMilliseconds; Start-Sleep 30; $p.Refresh()
        Di "segundo plano: $(Mb $p.PrivateMemorySize64) propios, $(Mb $p.WorkingSet64) en RAM, $($p.TotalProcessorTime.TotalMilliseconds - $t) ms de procesador en 30 s; la app lee $(Mb ([SinixZero.Fondo]::Gasto()))"
        $d = [SinixZero.DiarioRam]::Leer(); if (!$d.Count -or $d[-1] -notlike '*|quedaba poca') { Fallo "no apunta en el historial: $($d -join ' ')" } else { Di "historial: $($d[-1])" }
        if ($p.PrivateMemorySize64 -gt 60MB) { Fallo 'gasta más de 60 MB' }
        Add-Type -Name Pide -Namespace P -MemberDefinition '[DllImport("kernel32.dll")] public static extern IntPtr VirtualAllocEx(IntPtr h, IntPtr a, IntPtr n, int t, int p);'
        if ([P.Pide]::VirtualAllocEx($p.Handle, 0, [IntPtr]67MB, 0x3000, 4) -ne 0) { Fallo 'Windows le deja pasar de 67 MB' } else { Di 'tope de 67 MB: se cumple' }
        [SinixZero.Fondo]::Activar($false, $true)
        if (!$p.WaitForExit(5000)) { Fallo 'no se cierra' }
        if ((Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').PSObject.Properties['SinixZero']) { Fallo 'queda en el arranque' }
    }
    $antes = [SinixZero.Ram]::Leer()
    $no = @([SinixZero.Ram]::AFondo()); $luego = [SinixZero.Ram]::Leer()
    Di "a fondo: caché $(Mb $antes.Cache) => $(Mb $luego.Cache); disponible $(Mb $antes.Disponible) => $(Mb $luego.Disponible); Windows no dejó: $($no -join ', ')"
    if ($no.Count) { Fallo "a fondo incompleta: $($no -join ', ')" }
    if (!$c.HasExited) { $c.Kill() } else { Fallo 'el programa de prueba se cerró al liberar' }

    # Un servicio de otro programa: corre como SYSTEM y desde fuera de Windows.
    schtasks /create /tn SinixPrueba /tr "`"$come`" 8" /sc once /st 00:00 /ru SYSTEM /f | Out-Null; schtasks /run /tn SinixPrueba | Out-Null; Start-Sleep 8
    $q = Get-Process comilon -ErrorAction SilentlyContinue | Select-Object -First 1
    if (!$q) { Fallo 'el servicio de prueba no se abrió' }
    elseif ($q.SessionId -eq (Get-Process -Id $PID).SessionId) { Di 'servicios de otros programas: sin probar, este equipo corre en la misma sesión' }
    else {
        [SinixZero.Ram]::VerServicios(); $ruta = [Func[int, string]] { param($n) [SinixZero.Ram]::RutaDe($n) }
        $a1 = [SinixZero.Ram]::Programas(); Start-Sleep 1; $s = [SinixZero.Ram]::ServiciosAjenos($a1, [SinixZero.Ram]::Programas(), $ruta)
        if (!$s -or !$s.Procesos.Contains($q.Id)) { Fallo 'no encuentra el servicio de otro programa' }
        else {
            $w = $q.WorkingSet64; Di "servicios de otros programas: $(@($s.Procesos | ForEach-Object { (Get-Process -Id $_).Name }) -join ', ')"
            foreach ($n in $s.Procesos) { if ([SinixZero.Ram]::RutaDe($n) -like "$env:SystemRoot\*") { Fallo "elige un servicio de Windows: $([SinixZero.Ram]::RutaDe($n))" } }
            [void][SinixZero.Ram]::Soltar([SinixZero.GrupoRam[]]@($s)); $q.Refresh()
            if ($q.WorkingSet64 -ge $w / 2) { Fallo "el servicio no soltó: $(Mb $q.WorkingSet64)" } else { Di "servicio: $(Mb $w) => $(Mb $q.WorkingSet64)" }
        }
    }
    schtasks /end /tn SinixPrueba | Out-Null; schtasks /delete /tn SinixPrueba /f | Out-Null; Get-Process comilon -ErrorAction SilentlyContinue | Stop-Process -Force

    # Al entrar en un juego: otro programa quieto, y después una ventana a pantalla completa.
    Add-Type -Name Avisos -Namespace P -MemberDefinition '[DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int e);'
    $f = [SinixZero.FotoRam]::Rapida(); $trozos = [int](($f.Disponible - $f.Total * 0.35) / 64MB)
    $c = Start-Process $come $trozos -PassThru -WindowStyle Hidden
    for ($i = 0; $i -lt 60 -and [SinixZero.FotoRam]::Rapida().ParteLibre -gt 0.45; $i++) { Start-Sleep 1 }
    $c.Refresh(); $lleno = $c.WorkingSet64
    $a.Sola = $false; $a.AlJugar = $true; $a.Frenar = $true; $a.Guardar()
    if (![SinixZero.AjustesRam]::Leer().AlJugar) { Fallo 'no guarda lo de los juegos' }
    [SinixZero.Fondo]::Activar($true, $false); Start-Sleep 22; $c.Refresh()
    if ($c.WorkingSet64 -lt $lleno / 2) { Fallo 'liberó sin juego y con lo demás apagado' }
    $j = Start-Process powershell -PassThru -ArgumentList '-NoProfile', '-Command', "Add-Type -AssemblyName System.Windows.Forms; `$w = New-Object Windows.Forms.Form; `$w.FormBorderStyle = 'None'; `$w.TopMost = `$true; `$w.WindowState = 'Maximized'; [void]`$w.ShowDialog()" -WindowStyle Hidden
    # Y un programa de fondo, que tiene que frenarse durante la partida y volver a su sitio después.
    Copy-Item "$env:WINDIR\System32\PING.EXE" "$sale\defondo.exe"; $z = Start-Process "$sale\defondo.exe" '-n 300 127.0.0.1' -PassThru -WindowStyle Hidden; $z.PriorityClass = 'Normal'
    $e = 0
    for ($i = 0; $i -lt 40; $i++) { Start-Sleep 1; [void][P.Avisos]::SHQueryUserNotificationState([ref]$e); $c.Refresh(); if ($c.WorkingSet64 -lt $lleno / 2) { break } }
    if ($c.WorkingSet64 -lt $lleno / 2) { Di "al entrar en un juego: $(Mb $lleno) => $(Mb $c.WorkingSet64) a los $i s" }
    elseif ($e -in 2, 3) { Fallo "a pantalla completa no liberó: $(Mb $c.WorkingSet64)" }
    else { Di "al entrar en un juego: sin probar, este equipo no avisa de la pantalla completa (estado $e)" }
    for ($i = 0; $i -lt 20 -and "$($z.PriorityClass)" -ne 'BelowNormal'; $i++) { Start-Sleep 1; $z.Refresh() }
    $frenado = "$($z.PriorityClass)"
    if (!$j.HasExited) { $j.Kill() }
    if ($e -in 2, 3) {
        if ($frenado -ne 'BelowNormal') { Fallo "a pantalla completa no frenó lo de fondo: $frenado" }
        for ($i = 0; $i -lt 30 -and "$($z.PriorityClass)" -ne 'Normal'; $i++) { Start-Sleep 1; $z.Refresh() }
        if ("$($z.PriorityClass)" -ne 'Normal') { Fallo "al salir del juego no lo devolvió: $($z.PriorityClass)" } else { Di "frenado durante la partida y devuelto. $([SinixZero.Freno]::Ultimo())" }
    }
    $z.Kill()
    [SinixZero.Fondo]::Activar($false, $true); $c.Kill()
    # El segundo plano comprueba los ajustes él solo a los 3 minutos.
    $m = [SinixZero.Memoria]::new($sid); $falta = $cat | Where-Object { "$([SinixZero.Motor]::new($sis, [SinixZero.Copia]::new([NullString]::Value, $false)).EstadoDe($_))" -eq 'Pendiente' } | Select-Object -First 1; $m.Ver($falta.Id, (Get-Date).AddDays(-1))
    $clave = 'HKCU:\Software\SinixZero'; Remove-ItemProperty $clave Avisados -ErrorAction SilentlyContinue
    try { [SinixZero.Fondo]::Activar($true, $true) } catch { [SinixZero.Fondo]::Activar($true, $false) }
    $visto = $null; for ($i = 0; $i -lt 230 -and !$visto; $i++) { Start-Sleep 1; $visto = (Get-ItemProperty $clave).PSObject.Properties['Avisados'].Value }
    if ($visto -ne $falta.Id) { Fallo "el segundo plano no comprobó los ajustes: '$visto'" } else { Di "el segundo plano vio que falta $visto a los $i s" }
    Start-Sleep 20; if (![SinixZero.Fondo]::Abierto) { Fallo 'el segundo plano se cerró al avisar' } else { Di "después del aviso: $(Mb ([SinixZero.Fondo]::Gasto()))" }
    [SinixZero.Fondo]::Activar($false, $true); $m.Olvidar($falta.Id)
    Di "gráfica integrada: $(Mb ([SinixZero.Ram]::LeerGraficos([SinixZero.Ram]::Programas())))"
}
elseif ($Parte -eq 'ajustes') {
    $copia = [SinixZero.Copia]::new("$sale\originales.json", $false)
    $mot = [SinixZero.Motor]::new($sis, $copia)
    $cat | Group-Object { "$($mot.EstadoDe($_))" } | ForEach-Object { Di "$($_.Name): $($_.Count)" }
    Di "no disponibles: $(($cat | Where-Object { "$($mot.EstadoDe($_))" -eq 'NoDisponible' } | ForEach-Object Id) -join ' ')"
    Di '== Lo que Windows dice que hay instalado y lo que ve la app'
    $hay = @(Get-AppxPackage | Where-Object { !$_.IsFramework })
    $sinVer = @($hay | Where-Object { !$sis.AppInstalada($_.Name) })
    Di "paquetes: $($hay.Count); sin ver: $($sinVer.Count) ($(($sinVer | ForEach-Object Name) -join ' '))"
    foreach ($c in $cat.Cambios | Where-Object { "$($_.Tipo)" -eq 'App' }) { if (($hay.Name -contains $c.Objetivo) -ne $sis.AppInstalada($c.Objetivo)) { Fallo "no acierta si está $($c.Objetivo)" } }
    $apps = @($cat | Where-Object { $_.QuitaApps -and "$($mot.EstadoDe($_))" -in 'Pendiente', 'Parcial' })
    Di "== Apps: $($apps.Count) ($(($apps | ForEach-Object Id) -join ' '))"
    foreach ($a in $apps) {
        try { @($mot.Aplicar($a)) | Where-Object { $_ } | ForEach-Object { Fallo "$($a.Id): $_" } } catch { Fallo "$($a.Id): $($_.Exception.Message)" }
        foreach ($c in $a.Cambios) { if ("$($c.Tipo)" -eq 'App') { $q = @(Get-AppxPackage -Name $c.Objetivo); if ($q.Count) { Fallo "$($a.Id) sigue instalada: $($q[0].PackageFullName)" } else { Di "quitada: $($c.Objetivo)" } } }
    }
    # El mismo mecanismo que usan los ajustes de apps, con una que Windows deje quitar.
    $otra = $hay | Where-Object { !$_.NonRemovable -and $sis.AppInstalada($_.Name) } | Select-Object -First 1
    if (!$otra) { Di 'no hay ninguna app que quitar' }
    else {
        try { $sis.QuitarApp($otra.Name) } catch { Fallo "quitar $($otra.Name): $($_.Exception.Message)" }
        if ((Get-AppxPackage -Name $otra.Name) -or $sis.AppInstalada($otra.Name)) { Fallo "$($otra.Name) sigue instalada" } else { Di "quitada: $($otra.Name)" }
    }

    $lista = @($cat | Where-Object { !$_.QuitaApps -and "$($mot.EstadoDe($_))" -in 'Pendiente', 'Parcial' })

    Di "ya aplicados: $(($cat | Where-Object { "$($mot.EstadoDe($_))" -eq 'Aplicado' } | ForEach-Object Id) -join ' ')"
    Di "== Uno a uno: $($lista.Count)"
    foreach ($a in $lista) {
        $antes = Foto $a
        try {
            $e = @($mot.Aplicar($a)); $estado = "$($mot.EstadoDe($a))"; $e += @($mot.Revertir($a)); Start-Sleep -Milliseconds 50
            $e | Where-Object { $_ } | ForEach-Object { if ($a.Id -eq $protegido -and "$_" -match 'Windows protege') { Di 'widgets: Windows lo bloquea y la app avisa' } else { Fallo "$($a.Id): $_" } }
            if ($estado -ne 'Aplicado' -and $a.Id -ne $protegido) { Fallo "$($a.Id) quedó $estado" }
        } catch { Fallo "$($a.Id): $($_.Exception.Message)" }
        Compara $a.Id $antes (Foto $a)
    }

    Di '== Todos juntos'
    $fotos = @{}; foreach ($a in $lista) { $fotos[$a.Id] = Foto $a }
    foreach ($a in $lista) { try { @($mot.Aplicar($a)) | Where-Object { $_ } | ForEach-Object { if ($a.Id -ne $protegido) { Fallo "juntos, $($a.Id): $_" } } } catch { Fallo "juntos, $($a.Id): $($_.Exception.Message)" } }
    foreach ($a in $lista) { if ("$($mot.EstadoDe($a))" -ne 'Aplicado' -and $a.Id -ne $protegido) { Fallo "juntos, $($a.Id) quedó $($mot.EstadoDe($a))" } }

    Di '== Antes y después, y el aviso de ajustes deshechos'
    $ent = New-Object 'Collections.Generic.List[SinixZero.Informe+Entrada]'; $puestos = @($lista | Where-Object { "$($mot.EstadoDe($_))" -eq 'Aplicado' })
    foreach ($a in $puestos) { $e = [SinixZero.Informe+Entrada]::new(); $e.Ajuste = $a; $e.Cambios = $mot.Historia($a); if (!$e.Cambios.Count) { Fallo "$($a.Id) no sale en el informe" }; $ent.Add($e) }
    [IO.File]::WriteAllText("$sale\informe.html", [SinixZero.Informe]::Crear($ent, $w.Caption, (Get-Date))); Di "informe: $($ent.Count) ajustes, $(($ent | ForEach-Object { $_.Cambios.Count } | Measure-Object -Sum).Sum) valores"
    $mem = [SinixZero.Memoria]::new($sid); foreach ($a in $puestos) { $mem.Ver($a.Id, (Get-Date)) }
    function Avisa($esperado, $que) {
        $x = Start-Process $exe '--comprobar' -PassThru; $nada = $x.Handle
        if (!$x.WaitForExit(60000)) { Fallo "--comprobar no termina ($que)"; $x.Kill() }
        elseif ($x.ExitCode -ne $esperado) { Fallo "--comprobar dio $($x.ExitCode) y no $esperado ($que)" } else { Di "--comprobar, $($que): $esperado en $([int]($x.ExitTime - $x.StartTime).TotalMilliseconds) ms, $([int]($x.PeakPagedMemorySize64 / 1MB)) MB" }
    }
    Avisa 0 'todo en su sitio'
    $roto = $puestos | Where-Object { @($_.Cambios).Count -eq 1 -and "$($_.Cambios[0].Tipo)" -eq 'Registro' -and $_.Cambios[0].Dato -is [int] } | Select-Object -First 1; $c = $roto.Cambios[0]
    $v = [SinixZero.ValorRegistro]::new(); $v.Clase = 'DWord'; $v.Dato = 77; $sis.EscribirRegistro($c.Objetivo, $c.Valor, $v)
    Avisa 1 "se deshizo $($roto.Id)"
    Avisa 0 'ya avisado'
    @($mot.Aplicar($roto)) | Where-Object { $_ } | ForEach-Object { Fallo "recuperar $($roto.Id): $_" }
    foreach ($a in $puestos) { $mem.Olvidar($a.Id) }

    # Como si se cerrara la app: la copia se vuelve a leer del disco.
    $mot = [SinixZero.Motor]::new($sis, [SinixZero.Copia]::new("$sale\originales.json", $false))
    foreach ($a in $lista) { try { @($mot.Revertir($a)) | Where-Object { $_ } | ForEach-Object { Fallo "juntos, deshacer $($a.Id): $_" } } catch { Fallo "juntos, deshacer $($a.Id): $($_.Exception.Message)" } }
    Start-Sleep 1
    foreach ($a in $lista) { Compara "juntos, $($a.Id)" $fotos[$a.Id] (Foto $a) }
    Di "copia al final: $([IO.File]::ReadAllText("$sale\originales.json"))"

    Di '== Sin ventana'
    function Sin($orden, $esperado) {
        $x = Start-Process $exe "--aplicar $orden --resultado `"$sale\sin.txt`"" -PassThru; $nada = $x.Handle
        if (!$x.WaitForExit(240000)) { $x.Kill(); Fallo "--aplicar $orden no termina"; $script:dijo = ''; return }
        $r = [IO.File]::ReadAllText("$sale\sin.txt"); Di "--aplicar ${orden}: código $($x.ExitCode), $(@($r -split "`n" | Where-Object { $_ -like 'Aplicado:*' }).Count) aplicados"
        if ($x.ExitCode -ne $esperado) { Fallo "--aplicar $orden dio $($x.ExitCode) y no ${esperado}: $r" }
        $script:dijo = $r
    }
    Sin 'recomendado --sin-punto' 0; if ($dijo -notmatch 'Aplicado: ') { Fallo 'sin ventana no aplicó nada' }
    Sin 'recomendado --sin-punto' 0; if ($dijo -notmatch 'Aplicados 0, fallidos 0') { Fallo 'repetirlo sin ventana volvió a cambiar algo' }
    $mas = $lista | Where-Object { "$($_.Riesgo)" -eq 'Moderado' -and $mot.EstadoDe($_) -eq 'Pendiente' } | Select-Object -First 1
    [IO.File]::WriteAllText("$sale\sel.json", "{`"sinixzero`":1,`"ajustes`":[`"$($mas.Id)`"]}")
    Sin "`"$sale\sel.json`" --sin-punto" 0; if ($dijo -notmatch 'Saltado, es Moderado') { Fallo 'sin ventana no saltó un ajuste moderado' }
    Sin "`"$sale\sel.json`" --riesgo moderado --sin-punto" 0; if ($dijo -notmatch 'Aplicado: ') { Fallo 'sin ventana no aplicó el moderado permitido' }
    $mot = [SinixZero.Motor]::new($sis, [SinixZero.Copia]::new("$env:ProgramData\SinixZero\originales.json", $false))
    foreach ($a in $lista) { try { @($mot.Revertir($a)) | Where-Object { $_ } | ForEach-Object { Fallo "sin ventana, deshacer $($a.Id): $_" } } catch { Fallo "sin ventana, deshacer $($a.Id): $($_.Exception.Message)" } }
    Start-Sleep 1
    foreach ($a in $lista) { Compara "sin ventana, $($a.Id)" $fotos[$a.Id] (Foto $a) }
}
else {
    Di '== Limpieza'
    $tmp = Join-Path $env:LOCALAPPDATA 'Temp'; $viejo = (Get-Date).AddDays(-9)
    function Crea($r, $n) { $f = Join-Path $tmp $r; New-Item -ItemType Directory -Force (Split-Path $f) | Out-Null; [IO.File]::WriteAllText($f, 'x' * $n); [IO.File]::SetCreationTime($f, $viejo); [IO.File]::SetLastWriteTime($f, $viejo); $f }
    $salvar = @((Crea 'zproyecto\.git\HEAD' 10), (Crea 'zproyecto\src\datos.bin' 10), (Crea 'zcodigo\a\hola.py' 10), (Crea 'zdibujo\grande.png' 2000000), (Crea 'zinforme.docx' 10))
    $basura = @((Crea 'zresto\a\b.dat' 5000), (Crea 'zsuelto.tmp' 5000))
    $lim = [SinixZero.Limpieza]::Real($sid)
    $ajena = Join-Path $env:APPDATA 'ZAppDePrueba'; $suya = "$ajena\Cache\Cache_Data\f_1", "$ajena\Code Cache\js\x"; $no = "$ajena\Network\Cookies", "$ajena\Local Storage\d"
    foreach ($f in $suya + $no) { New-Item -ItemType Directory -Force (Split-Path $f) | Out-Null; [IO.File]::WriteAllText($f, 'x' * 9000000) }
    $otras = @($lim.Otras()); Di "otras cachés: $(($otras | ForEach-Object Nombre) -join ', ')"
    if (!($otras | Where-Object Nombre -eq 'Caché de ZAppDePrueba')) { Fallo 'no reconoce la caché de una app desconocida' }
    foreach ($r in @([SinixZero.Limpieza]::Catalogo()) + $otras) {
        try {
            $lim.Medir($r); $m = $r.Bytes; if ($r.Papelera) { Di "$($r.Nombre): $m bytes, sin vaciar"; continue }
            $n = $lim.Limpiar($r); if ($m -or $n) { Di ('{0}: medido {1:n1} MB, borrado {2:n1} MB, apartados {3}' -f $r.Nombre, ($m / 1MB), ($n / 1MB), $r.Apartadas.Count) }
        } catch { Fallo "$($r.Nombre): $($_.Exception.Message)" }
    }
    $suya | Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object { Fallo "dejó caché ajena: $_" }
    $no | Where-Object { !(Test-Path -LiteralPath $_) } | ForEach-Object { Fallo "borró datos de una app: $_" }
    $salvar | Where-Object { !(Test-Path -LiteralPath $_) } | ForEach-Object { Fallo "borró un trabajo: $_" }
    $basura | Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object { Fallo "dejó basura: $_" }

    Di '== Arranque de apps de la Tienda'
    $tk = "Registry::HKEY_USERS\${sid}_Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\Prueba.MiAppDePrueba_abc\Inicio"
    New-Item $tk -Force | Out-Null; Set-ItemProperty $tk State 2 -Type DWord
    $arr = [SinixZero.Arranque]::new($sis, $sid); $i = $arr.Leer() | Where-Object Tienda | Where-Object Nombre -eq 'Mi App De Prueba'
    if (!$i -or !$i.Activo) { Fallo 'no ve el arranque de una app de la Tienda' }
    else {
        $arr.Cambiar($i, $false); if ((Get-ItemProperty $tk).State -ne 1) { Fallo 'no apaga el arranque de una app de la Tienda' }
        $i = $arr.Leer() | Where-Object Nombre -eq 'Mi App De Prueba'; if ($i.Activo) { Fallo 'no lee que está apagada' }
        $arr.Cambiar($i, $true); if ((Get-ItemProperty $tk).State -ne 2) { Fallo 'no vuelve a encender' } else { Di 'se ve, se apaga y se enciende' }
    }
    Remove-Item (Split-Path $tk) -Recurse

    Di '== Punto de restauración'
    try { Di "la app dice: $([SinixZero.SistemaWindows]::CrearPuntoRestauracion())" } catch { Di "no se pudo: $($_.Exception.Message)" }

    Di '== Pantallas'
    foreach ($p in 0..6) {
        foreach ($modo in @('--demo'), @()) {
            $n = "$sale\pagina$p$($modo -replace '-', '').png"
            $x = Start-Process $exe (@($modo) + @('--pagina', $p, '--espera', 3000, '--captura', "`"$n`"") | Where-Object { "$_" -ne '' }) -PassThru
            if (!$x.WaitForExit(40000)) { Fallo "la página $p no terminó $modo"; $x.Kill() } elseif (!(Test-Path $n)) { Fallo "la página $p no dio captura $modo (código $($x.ExitCode))" }
        }
    }

    Di '== Reparaciones'
    foreach ($r in [SinixZero.Reparacion]::Lista()) {
        if ($r.Orden -match 'cleanmgr|RestoreHealth|sfc') { continue }
        $t = [Diagnostics.Stopwatch]::StartNew(); $j = Start-Job { param($o) cmd /c "$o 2>&1"; "codigo=$LASTEXITCODE" } -ArgumentList $r.Orden
        if (!(Wait-Job $j -Timeout 420)) { Di "$($r.Nombre): sigue tras 7 minutos, lo dejo"; Stop-Job $j; continue }
        $o = @(Receive-Job $j | ForEach-Object { ($_ -replace "`0", '').Trim() } | Where-Object { $_ -and $_ -notmatch '%' })
        Di "$($r.Nombre): $([int]$t.Elapsed.TotalSeconds) s; $(($o | Select-Object -Last 3) -join ' | ')"
        if ($o[-1] -ne 'codigo=0') { Fallo "$($r.Nombre) terminó con $($o[-1])" }
    }
}
Di "fallos: $script:fallos"
exit [int]($script:fallos -gt 0)
