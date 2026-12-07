# Compila cada scripts\*.cs a exes\<nombre>.exe (winexe: sin ventana de consola)
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$root = $PSScriptRoot
New-Item -ItemType Directory -Force "$root\exes" | Out-Null

Get-ChildItem "$root\scripts\*.cs" | ForEach-Object {
    $out = Join-Path "$root\exes" ($_.BaseName + ".exe")
    & $csc /nologo /target:winexe /optimize+ /r:System.Windows.Forms.dll "/out:$out" $_.FullName
    if ($LASTEXITCODE -eq 0) { Write-Host "OK  $out" } else { Write-Host "ERROR compilando $($_.Name)" }
}
