# Writes TWEAKS.md and AJUSTES.md from the program itself, so the lists always match what it does.
# Run it after "build.ps1". The tests fail if these files fall behind.
$exe = (Resolve-Path "$PSScriptRoot\..\dist\SinixZero.exe").Path
[void][Reflection.Assembly]::LoadFile($exe)
$textos = @{
    en = @{ File = 'TWEAKS.md'; Title = 'Every tweak, and exactly what it changes'; Other = '[Español](AJUSTES.md)'; Back = '[Back to the main page](../README.md)'
        Intro = 'This list is generated from the program. Before changing a value, SinixZero saves the original one so you can undo it. Removed apps are the exception: they have to be reinstalled from the Store.'
        Rec = 'recommended'; Lose = 'What you lose'; Source = 'Official documentation'; Count = '{0} tweaks: {1} safe, {2} moderate and {3} unsafe.' }
    es = @{ File = 'AJUSTES.md'; Title = 'Todos los ajustes y qué cambia cada uno'; Other = '[English](TWEAKS.md)'; Back = '[Volver a la página principal](README.es.md)'
        Intro = 'Esta lista se genera desde el programa. Antes de cambiar un valor, SinixZero guarda el original para que puedas deshacerlo. Las apps que quites son la excepción: hay que instalarlas otra vez desde la Tienda.'
        Rec = 'recomendado'; Lose = 'Qué pierdes'; Source = 'Documentación oficial'; Count = '{0} ajustes: {1} seguros, {2} moderados y {3} inseguros.' }
}
foreach ($l in 'en', 'es') {
    [SinixZero.Idioma]::Poner($l); $t = $textos[$l]; $todos = [SinixZero.Catalogo]::Cargar(); $s = New-Object Text.StringBuilder
    $cuantos = { param($r) @($todos | Where-Object { "$($_.Riesgo)" -eq $r }).Count }
    [void]$s.Append("# $($t.Title)`n`n$($t.Back) · $($t.Other)`n`n$($t.Intro)`n`n" + ($t.Count -f $todos.Count, (& $cuantos 'Seguro'), (& $cuantos 'Moderado'), (& $cuantos 'Inseguro')) + "`n`n")
    $grupos = $todos | Group-Object Categoria
    [void]$s.Append((@($grupos | ForEach-Object { $n = [SinixZero.Idioma]::De($_.Name); "[$n](#$(($n.ToLower() -replace '[^\p{L}\p{Nd}\- ]', '') -replace ' ', '-'))" }) -join ' · ') + "`n")
    foreach ($g in $grupos) {
        [void]$s.Append("`n## $([SinixZero.Idioma]::De($g.Name))`n")
        foreach ($a in $g.Group) {
            $riesgo = [SinixZero.Idioma]::De("$($a.Riesgo)"); if ($a.Recomendado) { $riesgo += ", $($t.Rec)" }
            $fuente = if ($a.Fuente) { " [$($t.Source)]($($a.Fuente))." } else { '' }
            [void]$s.Append("`n### $($a.Titulo)`n`n*$riesgo.* $($a.Descripcion)`n`n$($t.Lose): $($a.Efecto)$fuente`n`n``````text`n" + (@($a.Cambios | ForEach-Object { $_.Describir() }) -join "`n") + "`n```````n")
        }
    }
    [IO.File]::WriteAllText("$PSScriptRoot\$($t.File)", $s.ToString().Replace("`r", ''))
    "$($t.File): $($todos.Count)"
}
