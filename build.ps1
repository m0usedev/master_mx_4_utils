# Compila cada scripts\*.cs a exes\<nombre>.exe (winexe: sin ventana de consola)
# y crea además exes\<nombre>.js, que la ejecuta vía lanzador.ps1 (para equipos con Smart App Control).
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$root = $PSScriptRoot
New-Item -ItemType Directory -Force "$root\exes" | Out-Null

Get-ChildItem "$root\scripts\*.cs" | ForEach-Object {
    $out = Join-Path "$root\exes" ($_.BaseName + ".exe")
    & $csc /nologo /target:winexe /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$out" $_.FullName
    if ($LASTEXITCODE -eq 0) { Write-Host "OK  $out" } else { Write-Host "ERROR compilando $($_.Name)" }

    $js = Join-Path "$root\exes" ($_.BaseName + ".js")
    Copy-Item "$root\lanzador.js" $js -Force
    Write-Host "OK  $js"
}
