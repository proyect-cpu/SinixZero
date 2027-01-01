# Compila SinixZero con el compilador que ya trae Windows. No descarga nada.
param([switch]$Pruebas, [switch]$Paquete)
$ErrorActionPreference = 'Stop'
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$dist = Join-Path $PSScriptRoot 'dist'
$src = Join-Path $PSScriptRoot 'src'
New-Item -ItemType Directory -Force $dist | Out-Null

$comun = @(
    '/nologo', '/optimize+', '/warnaserror+', '/codepage:65001',
    '/r:System.Web.Extensions.dll', '/r:System.ServiceProcess.dll', '/r:System.Management.dll', '/r:Microsoft.CSharp.dll',
    "/resource:$src\catalogo.json,catalogo.json", "/resource:$src\limpieza.json,limpieza.json"
)

if ($Pruebas) {
    & "$fx\csc.exe" $comun /target:exe "/out:$dist\Pruebas.exe" "$src\Motor.cs" "$src\SistemaWindows.cs" "$src\Herramientas.cs" "$src\Limpieza.cs" "$src\Vigia.cs" "$src\Informe.cs" "$src\Ram.cs" "$src\Fondo.cs" "$PSScriptRoot\pruebas\Pruebas.cs"
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    & "$dist\Pruebas.exe"
    exit $LASTEXITCODE
}

& "$fx\csc.exe" $comun /target:winexe "/out:$dist\SinixZero.exe" "/win32manifest:$src\app.manifest" "/win32icon:$src\SinixZero.ico" `
    "/lib:$fx\WPF" /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll "/r:$fx\System.Xaml.dll" `
    "/resource:$src\Ventana.xaml,Ventana.xaml" "$src\Motor.cs" "$src\SistemaWindows.cs" "$src\Herramientas.cs" "$src\Limpieza.cs" "$src\Vigia.cs" "$src\Informe.cs" "$src\Ram.cs" "$src\Fondo.cs" "$src\Visual.cs" "$src\Velo.cs" "$src\Icono.cs" "$src\Rueda.cs" "$src\PaginaMemoria.cs" "$src\PaginaInicio.cs" "$src\App.cs"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Write-Output "Listo: $dist\SinixZero.exe"

if ($Paquete) {
    # El .zip que se sube como versión, con su huella para comprobarlo.
    $version = [Diagnostics.FileVersionInfo]::GetVersionInfo("$dist\SinixZero.exe").ProductVersion
    $zip = "$dist\SinixZero-$version.zip"
    Compress-Archive -Path "$dist\SinixZero.exe", "$PSScriptRoot\NOTAS.md", "$PSScriptRoot\LICENSE" -DestinationPath $zip -Force
    $huella = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
    [IO.File]::WriteAllText("$zip.sha256", "$huella  $(Split-Path $zip -Leaf)`n")
    Write-Output "Paquete: $zip"
    Write-Output "SHA256: $huella"
}
