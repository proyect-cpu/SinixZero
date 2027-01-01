# Compila SinixZero con el compilador que ya trae Windows. No descarga nada.
param([Alias('Test')][switch]$Pruebas, [Alias('Package')][switch]$Paquete, [Alias('Buttons')][switch]$Botones)
$ErrorActionPreference = 'Stop'
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$dist = Join-Path $PSScriptRoot 'dist'
$src = Join-Path $PSScriptRoot 'src'
New-Item -ItemType Directory -Force $dist | Out-Null

$comun = @(
    '/nologo', '/optimize+', '/warnaserror+', '/codepage:65001',
    '/r:System.Web.Extensions.dll', '/r:System.ServiceProcess.dll', '/r:System.Management.dll', '/r:Microsoft.CSharp.dll',
    "/resource:$src\catalogo.json,catalogo.json", "/resource:$src\limpieza.json,limpieza.json", "/resource:$src\ingles.txt,ingles.txt"
)

if ($Pruebas) {
    & "$fx\csc.exe" $comun /target:exe "/out:$dist\Pruebas.exe" "$src\Idioma.cs" "$src\Motor.cs" "$src\SistemaWindows.cs" "$src\Herramientas.cs" "$src\Limpieza.cs" "$src\Vigia.cs" "$src\Informe.cs" "$src\Silencio.cs" "$src\Ram.cs" "$src\Juego.cs" "$src\Fondo.cs" "$PSScriptRoot\pruebas\Pruebas.cs"
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    & "$dist\Pruebas.exe"
    exit $LASTEXITCODE
}

$codigo = 'Idioma', 'Motor', 'SistemaWindows', 'Herramientas', 'Limpieza', 'Vigia', 'Informe', 'Silencio', 'Ram', 'Juego', 'Fondo', 'Visual', 'Velo', 'Icono', 'Rueda', 'PaginaMemoria', 'PaginaInicio', 'App' | ForEach-Object { "$src\$_.cs" }
$app = $comun + @('/target:winexe', "/win32manifest:$src\app.manifest", "/win32icon:$src\SinixZero.ico", "/lib:$fx\WPF",
    '/r:PresentationCore.dll', '/r:PresentationFramework.dll', '/r:WindowsBase.dll', "/r:$fx\System.Xaml.dll") + $codigo

# La ventana usa clases de la app, así que se compila dos veces: sin ventana, para que sus clases existan, y con ella.
$tmp = Join-Path $dist 'tmp'
New-Item -ItemType Directory -Force "$tmp\baml" | Out-Null
& "$fx\csc.exe" "/out:$tmp\SinixZero.exe" $app
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$xaml = [IO.File]::ReadAllText("$src\Ventana.xaml")
[IO.File]::WriteAllText("$tmp\Ventana.xaml", $xaml)
[IO.File]::WriteAllText("$tmp\Quieta.xaml", ($xaml -replace 'Duration="0:0:0\.\d+"', 'Duration="0:0:0"'))
# La misma ventana en inglés: se cambian los textos antes de compilarla y así no cuesta nada al abrir.
$en = New-Object 'Collections.Generic.Dictionary[string,string]'
foreach ($l in [IO.File]::ReadAllLines("$src\ingles.txt")) { $i = $l.IndexOf("`t"); if ($i -gt 0) { $en[$l.Substring(0, $i)] = $l.Substring($i + 1) } }
$traduce = [Text.RegularExpressions.MatchEvaluator] { param($m)
    $es = [Net.WebUtility]::HtmlDecode($m.Groups[2].Value)
    if ($en.ContainsKey($es)) { $m.Groups[1].Value + [Security.SecurityElement]::Escape($en[$es]) + $m.Groups[3].Value } else { $m.Value }
}
$xamlEn = [regex]::Replace($xaml, '((?:Text|Content|ToolTip|AutomationProperties\.Name|Title|Value)=")([^"{][^"]*)(")', $traduce)
$xamlEn = [regex]::Replace($xamlEn, "(StringFormat=')([^']*)(')", $traduce)
[IO.File]::WriteAllText("$tmp\VentanaEn.xaml", $xamlEn)
[IO.File]::WriteAllText("$tmp\QuietaEn.xaml", ($xamlEn -replace 'Duration="0:0:0\.\d+"', 'Duration="0:0:0"'))
Copy-Item "$src\ventana.proj" $tmp -Force
& "$fx\MSBuild.exe" "$tmp\ventana.proj" /nologo /v:m
if ($LASTEXITCODE) { exit $LASTEXITCODE }
& "$fx\csc.exe" "/out:$dist\SinixZero.exe" $app "/resource:$tmp\baml\SinixZero.g.resources,SinixZero.g.resources"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
if ($Botones) {
    # La misma app con otro comienzo, que pulsa sus propios botones. Se llama igual porque la ventana busca sus piezas por ese nombre.
    New-Item -ItemType Directory -Force "$dist\botones" | Out-Null
    & "$fx\csc.exe" "/out:$dist\botones\SinixZero.exe" ($app -replace '^/target:winexe$', '/target:exe') /r:UIAutomationProvider.dll "$PSScriptRoot\pruebas\Botones.cs" /main:SinixZero.PruebaBotones "/resource:$tmp\baml\SinixZero.g.resources,SinixZero.g.resources"
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
Remove-Item $tmp -Recurse -Force
Write-Output "Listo: $dist\SinixZero.exe"

if ($Paquete) {
    # El .zip que se sube como versión, con su huella para comprobarlo.
    $version = [Diagnostics.FileVersionInfo]::GetVersionInfo("$dist\SinixZero.exe").ProductVersion
    $zip = "$dist\SinixZero-$version.zip"
    Compress-Archive -Path "$dist\SinixZero.exe", "$PSScriptRoot\RELEASE_NOTES.md", "$PSScriptRoot\LICENSE" -DestinationPath $zip -Force
    # El .exe suelto es lo que baja casi todo el mundo; el .zip lleva además las notas y la licencia.
    $huellas = "$dist\SinixZero.exe", $zip | ForEach-Object { "$((Get-FileHash $_ -Algorithm SHA256).Hash.ToLower())  $(Split-Path $_ -Leaf)" }
    [IO.File]::WriteAllText("$dist\SHA256SUMS.txt", ($huellas -join "`n") + "`n")
    Write-Output "Paquete: $zip"
    Write-Output $huellas
}
