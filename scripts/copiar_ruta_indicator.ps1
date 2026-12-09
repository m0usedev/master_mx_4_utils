param([Parameter(Mandatory = $true)][string]$LauncherPath)

$startWorker = {
    param([DateTime]$Deadline, [string]$Launcher)

    # El binario evita compilar en cada pulsacion.
    $startInfo = [Diagnostics.ProcessStartInfo]::new()
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    $exe = Join-Path (Split-Path -Parent $Launcher) 'exes\copiar_ruta.exe'
    if (Test-Path -LiteralPath $exe -PathType Leaf) {
        $startInfo.FileName = $exe
        try { return [Diagnostics.Process]::Start($startInfo) } catch {
            if ($_.Exception.GetBaseException() -isnot [ComponentModel.Win32Exception]) { throw }
        }
    }

    $startInfo.FileName = Join-Path $PSHOME 'powershell.exe'
    $startInfo.Arguments = '-NoProfile -NonInteractive -STA -File "{0}" -Nombre copiar_ruta -SoloCopia' -f $Launcher
    return [Diagnostics.Process]::Start($startInfo)
}

& (Join-Path $PSScriptRoot 'action_cursor_indicator.ps1') -StartWorker $startWorker `
    -WorkerContext $LauncherPath -TimeoutSeconds 5 -Title 'Copiar ruta' `
    -ProgressText 'Copiando ruta' -SuccessText 'Ruta copiada' -FailureText 'No se pudo copiar la ruta'
