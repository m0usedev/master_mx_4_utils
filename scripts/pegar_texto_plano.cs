using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// Quita el formato de lo que hay en el portapapeles (deja solo el texto) y lo pega con Ctrl+V.
// Si lo copiado son archivos, pega sus rutas (una por línea).
static class PegarTextoPlano
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    const byte VK_CONTROL = 0x11, VK_V = 0x56;
    const uint KEYEVENTF_KEYUP = 0x0002;

    [STAThread]
    static void Main()
    {
        string texto = null;
        if (Clipboard.ContainsText())
            texto = Clipboard.GetText(TextDataFormat.UnicodeText);
        else if (Clipboard.ContainsFileDropList())
            texto = string.Join(Environment.NewLine, new System.Collections.Generic.List<string>(Cast(Clipboard.GetFileDropList())).ToArray());
        if (string.IsNullOrEmpty(texto)) return;

        // Sustituir el contenido por solo texto (reintenta si otra app tiene el portapapeles abierto)
        for (int i = 0; i < 10; i++)
        {
            try { Clipboard.SetText(texto, TextDataFormat.UnicodeText); break; }
            catch (ExternalException) { Thread.Sleep(50); }
        }

        EsperarFocoFueraDeLogi();
        keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
        keybd_event(VK_V, 0, 0, UIntPtr.Zero);
        keybd_event(VK_V, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }

    static System.Collections.Generic.IEnumerable<string> Cast(System.Collections.Specialized.StringCollection c)
    {
        foreach (string s in c) yield return s;
    }

    // Si la rueda de acciones de Logi aún tiene el foco, espera a que lo devuelva
    static void EsperarFocoFueraDeLogi()
    {
        for (int i = 0; i < 20; i++)
        {
            uint pid;
            GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            string nombre = "";
            try { nombre = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant(); } catch { }
            if (!nombre.StartsWith("logi")) return;
            Thread.Sleep(50);
        }
    }
}
