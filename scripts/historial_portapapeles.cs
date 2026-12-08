using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

// Abre el historial del portapapeles de Windows (equivale a pulsar Win+V).
// Si el historial está desactivado, Windows muestra un botón para activarlo.
static class HistorialPortapapeles
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    const byte VK_LWIN = 0x5B, VK_V = 0x56;
    const uint KEYEVENTF_KEYUP = 0x0002;

    static void Main()
    {
        // El historial se pega en la ventana que tiene el foco: esperar a que la rueda de Logi lo devuelva
        EsperarFocoFueraDeLogi();
        keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
        keybd_event(VK_V, 0, 0, UIntPtr.Zero);
        keybd_event(VK_V, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }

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
