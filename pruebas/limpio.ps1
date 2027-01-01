# Aplica, deshace y borra de verdad. Solo para un Windows que se pueda tirar: lo lanza GitHub.
param([ValidateSet('ajustes', 'resto', 'memoria', 'juego')]$Parte = 'ajustes')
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
    $a.Sola = $false; $a.AlJugar = $true; $a.Guardar()
    if (![SinixZero.AjustesRam]::Leer().AlJugar) { Fallo 'no guarda lo de los juegos' }
    [SinixZero.Fondo]::Activar($true, $false); Start-Sleep 22; $c.Refresh()
    if ($c.WorkingSet64 -lt $lleno / 2) { Fallo 'liberó sin juego y con lo demás apagado' }
    $j = Start-Process powershell -PassThru -ArgumentList '-NoProfile', '-Command', "Add-Type -AssemblyName System.Windows.Forms; `$w = New-Object Windows.Forms.Form; `$w.FormBorderStyle = 'None'; `$w.TopMost = `$true; `$w.WindowState = 'Maximized'; [void]`$w.ShowDialog()" -WindowStyle Hidden
    $e = 0
    for ($i = 0; $i -lt 40; $i++) { Start-Sleep 1; [void][P.Avisos]::SHQueryUserNotificationState([ref]$e); $c.Refresh(); if ($c.WorkingSet64 -lt $lleno / 2) { break } }
    if ($c.WorkingSet64 -lt $lleno / 2) { Di "al entrar en un juego: $(Mb $lleno) => $(Mb $c.WorkingSet64) a los $i s" }
    elseif ($e -in 2, 3) { Fallo "a pantalla completa no liberó: $(Mb $c.WorkingSet64)" }
    else { Di "al entrar en un juego: sin probar, este equipo no avisa de la pantalla completa (estado $e)" }
    if (!$j.HasExited) { $j.Kill() }
    [SinixZero.Fondo]::Activar($false, $true); $c.Kill()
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
    # Como si se cerrara la app: la copia se vuelve a leer del disco.
    $mot = [SinixZero.Motor]::new($sis, [SinixZero.Copia]::new("$sale\originales.json", $false))
    foreach ($a in $lista) { try { @($mot.Revertir($a)) | Where-Object { $_ } | ForEach-Object { Fallo "juntos, deshacer $($a.Id): $_" } } catch { Fallo "juntos, deshacer $($a.Id): $($_.Exception.Message)" } }
    Start-Sleep 1
    foreach ($a in $lista) { Compara "juntos, $($a.Id)" $fotos[$a.Id] (Foto $a) }
    Di "copia al final: $([IO.File]::ReadAllText("$sale\originales.json"))"
}
else {
    Di '== Limpieza'
    $tmp = Join-Path $env:LOCALAPPDATA 'Temp'; $viejo = (Get-Date).AddDays(-9)
    function Crea($r, $n) { $f = Join-Path $tmp $r; New-Item -ItemType Directory -Force (Split-Path $f) | Out-Null; [IO.File]::WriteAllText($f, 'x' * $n); [IO.File]::SetCreationTime($f, $viejo); [IO.File]::SetLastWriteTime($f, $viejo); $f }
    $salvar = @((Crea 'zproyecto\.git\HEAD' 10), (Crea 'zproyecto\src\datos.bin' 10), (Crea 'zcodigo\a\hola.py' 10), (Crea 'zdibujo\grande.png' 2000000), (Crea 'zinforme.docx' 10))
    $basura = @((Crea 'zresto\a\b.dat' 5000), (Crea 'zsuelto.tmp' 5000))
    $lim = [SinixZero.Limpieza]::Real($sid)
    foreach ($r in [SinixZero.Limpieza]::Catalogo()) {
        try {
            $lim.Medir($r); $m = $r.Bytes; if ($r.Papelera) { Di "$($r.Nombre): $m bytes, sin vaciar"; continue }
            $n = $lim.Limpiar($r); if ($m -or $n) { Di ('{0}: medido {1:n1} MB, borrado {2:n1} MB, apartados {3}' -f $r.Nombre, ($m / 1MB), ($n / 1MB), $r.Apartadas.Count) }
        } catch { Fallo "$($r.Nombre): $($_.Exception.Message)" }
    }
    $salvar | Where-Object { !(Test-Path -LiteralPath $_) } | ForEach-Object { Fallo "borró un trabajo: $_" }
    $basura | Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object { Fallo "dejó basura: $_" }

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
if ($Parte -eq 'juego') {
    # Un «programa» quieto y un «juego» que repasa su memoria cada 2 segundos, del mismo tamaño. Otro pide más RAM de la que queda.
    function Mb($n) { '{0:n0} MB' -f ($n / 1MB) }
    $come = "$sale\peso.exe"
    Add-Type -OutputType ConsoleApplication -OutputAssembly $come -TypeDefinition 'using System;using System.Collections.Generic;using System.Diagnostics;using System.IO;using System.Threading;public class C{public static void Main(string[] a){var l=new List<byte[]>();var r=new Random();var m=new byte[1<<26];r.NextBytes(m);for(int n=int.Parse(a[0]);n>0;n--){var b=new byte[1<<26];int k=r.Next(1<<26);Buffer.BlockCopy(m,k,b,0,b.Length-k);Buffer.BlockCopy(m,0,b,b.Length-k,k);for(int i=0;i<b.Length;i+=4096)b[i]=(byte)n;l.Add(b);if(a[a.Length-1]=="despacio")Thread.Sleep(120);}m=null;File.WriteAllText(a[1],"");int x=0;if(a[a.Length-1]=="repasa")for(;;){Thread.Sleep(2000);var t=Stopwatch.StartNew();foreach(var b in l)for(int i=0;i<b.Length;i+=4096)x+=b[i];File.AppendAllText(a[1],t.ElapsedMilliseconds+" ");}Thread.Sleep(600000);GC.KeepAlive(l);}}'
    $no = [Collections.Generic.HashSet[string]]::new()
    # Estos equipos lo abren todo con prioridad 2. En un PC normal es 5, y es lo que hay que comparar.
    Add-Type -Name Normal -Namespace P -MemberDefinition '[DllImport("kernel32.dll")] public static extern bool SetProcessInformation(IntPtr h, int c, ref int v, int n);'
    function Normal($q) { $v = 5; if (![P.Normal]::SetProcessInformation($q.Handle, 0, [ref]$v, 4)) { Fallo 'no se puede preparar la prueba' } }
    function Grupo($q) { $r = [SinixZero.GrupoRam]::new(); $r.Clave = 'peso'; $r.Procesos.Add($q.Id); , [SinixZero.GrupoRam[]]@($r) }
    function Abre($trozos, $nota, $extra) { Remove-Item $nota -ErrorAction SilentlyContinue; $q = Start-Process $come (@($trozos, "`"$nota`"") + $extra) -PassThru -WindowStyle Hidden; Normal $q; for ($i = 0; $i -lt 60 -and !(Test-Path $nota); $i++) { Start-Sleep 1 }; $q }
    $f = [SinixZero.FotoRam]::Rapida(); $n = [int]($f.Disponible * 0.36 / 64MB); $mas = [int]($f.Disponible * 0.38 / 64MB)
    Di "libre $(Mb $f.Disponible); el programa y el juego, $(Mb ($n * 64MB)) cada uno; el otro pide $(Mb ($mas * 64MB))"
    $espera = @{ nada = @(); prioridad = @(); 'prioridad y soltar' = @() }
    foreach ($ronda in @('nada', 'prioridad', 'prioridad y soltar', 'prioridad y soltar', 'prioridad', 'nada') * 2) {
        $x = Abre $n "$sale\x.tmp" @(); $g = Abre $n "$sale\g.tmp" @('repasa'); $era = [SinixZero.PrioridadRam]::De($x.Id); $suya = [SinixZero.PrioridadRam]::De($g.Id)
        if ($ronda -ne 'nada') {
            $b = [SinixZero.PrioridadRam]::Bajar((Grupo $x), $no); $q1 = [SinixZero.PrioridadRam]::De($x.Id)
            if ($q1 -ne 1 -or [SinixZero.PrioridadRam]::De($g.Id) -ne $suya) { Fallo "no baja solo al programa quieto: parte de $era, cambia $b, queda $q1" }
            if ($ronda -like '*soltar') { [void][SinixZero.Ram]::Soltar((Grupo $x)) }
        }
        Start-Sleep 3; $ya = (Get-Content "$sale\g.tmp" -Raw).Length; $q = Start-Process $come $mas, "`"$sale\q.tmp`"", 'despacio' -PassThru -WindowStyle Hidden; Normal $q; $min = [long]::MaxValue
        for ($i = 0; $i -lt 25; $i++) { Start-Sleep 1; $g.Refresh(); $min = [Math]::Min($min, $g.WorkingSet64) }
        $x.Refresh(); $pasadas = @((Get-Content "$sale\g.tmp" -Raw).Substring($ya).Trim() -split ' ' | Where-Object { $_ } | ForEach-Object { [int]$_ })
        # Si se quedó a medias de un repaso, lo que falta también es espera.
        $ms = [int][Math]::Max(0, 25000 - $pasadas.Count * 2000); $espera[$ronda] += $ms
        Di "${ronda}: el juego esperó $ms ms de 25000, su mínimo $(Mb $min); el programa quedó en $(Mb $x.WorkingSet64) (prioridad de partida $era)"
        if ($ronda -ne 'nada') { [void][SinixZero.PrioridadRam]::Devolver(); if ([SinixZero.PrioridadRam]::De($x.Id) -ne $era -or [SinixZero.PrioridadRam]::Puesta) { Fallo 'no devuelve la prioridad' } }
        $x, $g, $q | ForEach-Object { if (!$_.HasExited) { $_.Kill(); [void]$_.WaitForExit(20000) } }; Start-Sleep 2
    }
    foreach ($k in 'nada', 'prioridad', 'prioridad y soltar') { Di "== ${k}: espera media $([int]($espera[$k] | Measure-Object -Average).Average) ms ($($espera[$k] -join ', '))" }

    # Si SinixZero se cierra de golpe, al volver a abrirse lo deja todo como estaba.
    $x = Abre 2 "$sale\x.tmp" @(); $era = [SinixZero.PrioridadRam]::De($x.Id); [void][SinixZero.PrioridadRam]::Bajar((Grupo $x), $no)
    [SinixZero.Fondo]::Activar($true, $false); for ($i = 0; $i -lt 15 -and [SinixZero.PrioridadRam]::Puesta; $i++) { Start-Sleep 1 }; Start-Sleep 1
    if ([SinixZero.PrioridadRam]::De($x.Id) -ne $era -or [SinixZero.PrioridadRam]::Puesta) { Fallo "al volver a abrirse no deshace lo que quedó: $([SinixZero.PrioridadRam]::De($x.Id)) y era $era" } else { Di 'tras cerrarse de golpe: lo deshace al abrirse' }
    [SinixZero.Fondo]::Activar($false, $false); $x.Kill(); [void]$x.WaitForExit(5000); Remove-Item "$sale\*.tmp"
}
Di "fallos: $script:fallos"
exit [int]($script:fallos -gt 0)
