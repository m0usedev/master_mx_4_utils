Add-Type -AssemblyName System.Windows.Forms
# Si hay más de una pantalla activa (extendido) → dejar solo la principal; si no → extender
if ([System.Windows.Forms.Screen]::AllScreens.Count -gt 1) {
    DisplaySwitch.exe /internal
} else {
    DisplaySwitch.exe /extend
}