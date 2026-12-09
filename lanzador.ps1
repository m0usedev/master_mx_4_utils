# Ejecuta una utilidad compilando su scripts\<Nombre>.cs al vuelo con PowerShell.
# Sirve para equipos con Smart App Control, que bloquea los .exe sin firmar de exes\.
# Lo usan los lanzadores exes\<nombre>.js que genera build.ps1.
param(
    [Parameter(Mandatory = $true)][string]$Nombre,
    [switch]$SoloCopia
)

if ($Nombre -eq 'copiar_ruta') {
    if (!$SoloCopia) {
        & (Join-Path $PSScriptRoot 'scripts\copiar_ruta_indicator.ps1') -LauncherPath $PSCommandPath
        return
    }
    $ErrorActionPreference = 'Stop'
}

$src = Join-Path $PSScriptRoot "scripts\$Nombre.cs"
$tipos = Add-Type -Path $src -ReferencedAssemblies System.Windows.Forms, System.Drawing -PassThru -WarningAction SilentlyContinue

$flags = [Reflection.BindingFlags]'Public,NonPublic,Static'
$main = $tipos | ForEach-Object { $_.GetMethod('Main', $flags) } | Where-Object { $_ } | Select-Object -First 1
if ($main.GetParameters().Count -eq 0) {
    $result = $main.Invoke($null, $null)
} else {
    $result = $main.Invoke($null, @(, [string[]]@()))
}
if ($Nombre -eq 'copiar_ruta') { exit ([int]$result) }
if ($null -ne $result) { $result }
