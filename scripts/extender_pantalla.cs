using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

// Si hay más de una pantalla activa (extendido) → dejar solo la principal; si no → extender
static class ExtenderPantalla
{
    static void Main()
    {
        string modo = Screen.AllScreens.Length > 1 ? "/internal" : "/extend";
        string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "DisplaySwitch.exe");
        Process.Start(new ProcessStartInfo(exe, modo) { UseShellExecute = false, CreateNoWindow = true });
    }
}
