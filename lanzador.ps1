# Ejecuta una utilidad compilando su scripts\<Nombre>.cs al vuelo con PowerShell.
# Sirve para equipos con Smart App Control, que bloquea los .exe sin firmar de exes\.
# Lo usan los accesos directos exes\<nombre>.lnk que genera build.ps1.
param([Parameter(Mandatory = $true)][string]$Nombre)

$src = Join-Path $PSScriptRoot "scripts\$Nombre.cs"
$tipos = Add-Type -Path $src -ReferencedAssemblies System.Windows.Forms, System.Drawing -PassThru -WarningAction SilentlyContinue

$flags = [Reflection.BindingFlags]'Public,NonPublic,Static'
$main = $tipos | ForEach-Object { $_.GetMethod('Main', $flags) } | Where-Object { $_ } | Select-Object -First 1
if ($main.GetParameters().Count -eq 0) { $main.Invoke($null, $null) } else { $main.Invoke($null, @(, [string[]]@())) }
