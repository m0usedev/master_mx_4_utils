param(
    [Parameter(Mandatory = $true)][scriptblock]$StartWorker,
    [Parameter(Mandatory = $true)][string]$Title,
    [Parameter(Mandatory = $true)][string]$SuccessText,
    [Parameter(Mandatory = $true)][string]$FailureText,
    [string]$ProgressText = 'Procesando',
    [object]$WorkerContext,
    [int]$TimeoutSeconds = 5
)

$ErrorActionPreference = 'Stop'
$deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)

Add-Type -AssemblyName PresentationFramework, System.Windows.Forms

# Keep the badge near the cursor and within its monitor's working area.
function Position-Indicator([Windows.Window]$Window, [Drawing.Point]$Cursor) {
    $area = [Windows.Forms.Screen]::FromPoint($Cursor).WorkingArea
    $point = $Window.PointFromScreen([Windows.Point]::new($Cursor.X, $Cursor.Y))
    $start = $Window.PointFromScreen([Windows.Point]::new($area.Left, $area.Top))
    $end = $Window.PointFromScreen([Windows.Point]::new($area.Right, $area.Bottom))
    $x = $point.X + 12
    $y = $point.Y + 18
    if ($x + $Window.Width -gt $end.X) { $x = $point.X - $Window.Width - 8 }
    if ($y + $Window.Height -gt $end.Y) { $y = $point.Y - $Window.Height - 8 }
    $Window.Left += [Math]::Max($start.X, $x)
    $Window.Top += [Math]::Max($start.Y, $y)
}

# Do not stop other invocations if the worker has already exited.
function Stop-ActionWorker([Diagnostics.Process]$Worker) {
    if (!$Worker.HasExited) {
        try { $Worker.Kill() } catch {
            if (!$Worker.HasExited) { throw }
        }
    }
}

$window = [Windows.Markup.XamlReader]::Parse(@'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Width="24" Height="24" Left="0" Top="0" Opacity="0"
        AllowsTransparency="True" Background="Transparent" WindowStyle="None"
        ResizeMode="NoResize" ShowActivated="False" ShowInTaskbar="False" Topmost="True"
        IsHitTestVisible="False">
    <Border x:Name="Badge" Background="#334155" CornerRadius="12">
        <Label x:Name="Symbol" Padding="0" Foreground="White" FontSize="15" FontFamily="Segoe UI Symbol"
               HorizontalContentAlignment="Center" VerticalContentAlignment="Center">
            <StackPanel Orientation="Horizontal">
                <Ellipse Width="2.5" Height="2.5" Fill="White"/>
                <Ellipse Width="2.5" Height="2.5" Fill="White" Margin="2,0"/>
                <Ellipse Width="2.5" Height="2.5" Fill="White"/>
            </StackPanel>
        </Label>
    </Border>
</Window>
'@)
$window.Title = $Title
$badge = $window.FindName('Badge')
$symbol = $window.FindName('Symbol')
[Windows.Automation.AutomationProperties]::SetName($symbol, $ProgressText)
$frame = [Windows.Threading.DispatcherFrame]::new()
$window.Add_Closed({ $frame.Continue = $false })
$timer = [Windows.Threading.DispatcherTimer]::new()
$timer.Interval = [TimeSpan]::FromMilliseconds(33)
$state = @{ CloseAt = $null; Error = $null; Cursor = $null }
$worker = $null

$timer.Add_Tick({
    try {
        $now = [DateTime]::UtcNow
        $cursor = [Windows.Forms.Cursor]::Position
        if ($cursor -ne $state.Cursor) {
            Position-Indicator $window $cursor
            $state.Cursor = $cursor
        }
        if ($state.CloseAt) {
            if ($now -ge $state.CloseAt) { $window.Close() }
            return
        }

        $exited = $worker -and $worker.HasExited
        if ($worker -and !$exited -and $now -lt $deadline) { return }
        $succeeded = $exited -and $worker.ExitCode -eq 0 -and $worker.ExitTime.ToUniversalTime() -le $deadline
        if ($worker) { Stop-ActionWorker $worker }

        if ($succeeded) {
            $symbol.Content = [string][char]0x2713
            $badge.Background = [Windows.Media.Brushes]::DarkGreen
            [Windows.Automation.AutomationProperties]::SetName($symbol, $SuccessText)
        } else {
            $symbol.Content = [string][char]0x2715
            $badge.Background = [Windows.Media.Brushes]::DarkRed
            [Windows.Automation.AutomationProperties]::SetName($symbol, $FailureText)
        }
        $state.CloseAt = [DateTime]::UtcNow.AddMilliseconds(800)
    } catch {
        $state.Error = $_
        $frame.Continue = $false
    }
})

try {
    $state.Cursor = [Windows.Forms.Cursor]::Position
    $window.Show()
    Position-Indicator $window $state.Cursor
    $window.Opacity = 1

    if ([DateTime]::UtcNow -lt $deadline) {
        $worker = & $StartWorker $deadline $WorkerContext
    }

    $timer.Start()
    [Windows.Threading.Dispatcher]::PushFrame($frame)
    if ($state.Error) { throw $state.Error }
} finally {
    $timer.Stop()
    if ($window.IsVisible) { $window.Close() }
    if ($worker) {
        Stop-ActionWorker $worker
        $worker.Dispose()
    }
}
