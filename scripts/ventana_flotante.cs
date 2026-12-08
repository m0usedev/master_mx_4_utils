using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

// Fija la ventana en foco "siempre encima". Si ya estaba fijada → la suelta.
// Solo hay una ventana flotante a la vez: al fijar otra, la anterior se suelta.
// La ventana fijada lleva un borde azul fino (Windows 11).
// La ventana fijada se marca con una propiedad (SetProp) cuyo valor es el PID del proceso que la vigila,
// así no hace falta guardar estado en disco y la marca desaparece sola cuando se cierra la ventana.
//
// Vigilancia: algunos programas (p. ej. Windows Terminal) repintan su borde al ganar/perder el foco y
// borran el azul. Por eso, tras fijar, este proceso se queda vivo y lo vuelve a poner cuando Windows
// avisa de un cambio de foco (sin consumir CPU entre medias). Se cierra solo en cuanto la ventana deja
// de estar fijada por él: al soltarla, al fijar otra o al cerrarla.
static class VentanaFlotante
{
    const string MARCA = "MX4_VentanaFlotante";

    static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
    const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOACTIVATE = 0x0010;
    const uint GW_HWNDNEXT = 2;
    const uint GA_ROOT = 2;
    const int GWL_EXSTYLE = -20;
    const int WS_EX_TOOLWINDOW = 0x00000080;
    const int DWMWA_CLOAKED = 14;
    const int DWMWA_BORDER_COLOR = 34;              // Windows 11: color del borde de 1 px de la ventana
    const int COLOR_BORDE = 0x00D77800;             // azul (COLORREF 0x00BBGGRR = RGB 0,120,215)
    const int COLOR_BORDE_POR_DEFECTO = unchecked((int)0xFFFFFFFF);

    delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetTopWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hWnd, uint gaFlags);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr hWnd, string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetProp(IntPtr hWnd, string name, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr hWnd, string name);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hWnd, int attr, out int value, int size);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hWnd, int attr, ref int value, int size);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hWnd);

    delegate void WinEventProc(IntPtr hook, uint evento, IntPtr hWnd, int idObject, int idChild, uint hilo, uint tiempo);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc proc, uint pid, uint hilo, uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
    const uint EVENT_SYSTEM_FOREGROUND = 0x0003, EVENT_SYSTEM_MINIMIZEEND = 0x0017;
    const uint WINEVENT_OUTOFCONTEXT = 0x0000;

    static void Main()
    {
        IntPtr objetivo = BuscarVentanaObjetivo();
        if (objetivo == IntPtr.Zero) return;

        if (EstaMarcada(objetivo))
        {
            Soltar(objetivo);   // segunda pulsación en la misma ventana → deja de flotar
            return;
        }

        // Soltar la flotante anterior (si la hay) y fijar la nueva
        foreach (IntPtr anterior in VentanasMarcadas())
            Soltar(anterior);
        Fijar(objetivo);
        Vigilar(objetivo);
    }

    static void Fijar(IntPtr hWnd)
    {
        SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        SetProp(hWnd, MARCA, new IntPtr(Process.GetCurrentProcess().Id));
        PonerBorde(hWnd, COLOR_BORDE);
    }

    // Mantiene el borde azul mientras la ventana siga fijada por este proceso
    static WinEventProc alCambiarFoco;   // campo estático: evita que el recolector libere el delegado
    static void Vigilar(IntPtr hWnd)
    {
        IntPtr miPid = new IntPtr(Process.GetCurrentProcess().Id);
        int repintadosPendientes = 0;

        // Tras un cambio de foco, reponer el azul ahora y un par de veces más (el programa puede repintar después)
        var repintar = new System.Windows.Forms.Timer { Interval = 150 };
        repintar.Tick += (s, e) =>
        {
            PonerBorde(hWnd, COLOR_BORDE);
            if (--repintadosPendientes <= 0) repintar.Stop();
        };
        alCambiarFoco = (hook, ev, h, obj, hijo, hilo, t) =>
        {
            PonerBorde(hWnd, COLOR_BORDE);
            repintadosPendientes = 3;
            repintar.Start();
        };
        IntPtr gancho = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, alCambiarFoco, 0, 0, WINEVENT_OUTOFCONTEXT);
        IntPtr gancho2 = SetWinEventHook(EVENT_SYSTEM_MINIMIZEEND, EVENT_SYSTEM_MINIMIZEEND, IntPtr.Zero, alCambiarFoco, 0, 0, WINEVENT_OUTOFCONTEXT);

        // Una vez por segundo: ¿sigue existiendo y fijada por nosotros? Si no, terminar
        var comprobar = new System.Windows.Forms.Timer { Interval = 1000 };
        comprobar.Tick += (s, e) =>
        {
            if (!IsWindow(hWnd) || GetProp(hWnd, MARCA) != miPid)
                System.Windows.Forms.Application.ExitThread();
        };
        comprobar.Start();

        System.Windows.Forms.Application.Run();   // bucle de mensajes (necesario para recibir los avisos)
        UnhookWinEvent(gancho);
        UnhookWinEvent(gancho2);
    }

    static void Soltar(IntPtr hWnd)
    {
        SetWindowPos(hWnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        RemoveProp(hWnd, MARCA);
        PonerBorde(hWnd, COLOR_BORDE_POR_DEFECTO);
    }

    // En Windows 10 no existe este atributo: simplemente no hace nada
    static void PonerBorde(IntPtr hWnd, int color)
    {
        try { DwmSetWindowAttribute(hWnd, DWMWA_BORDER_COLOR, ref color, sizeof(int)); } catch { }
    }

    static bool EstaMarcada(IntPtr hWnd)
    {
        return GetProp(hWnd, MARCA) != IntPtr.Zero;
    }

    static List<IntPtr> VentanasMarcadas()
    {
        var lista = new List<IntPtr>();
        EnumWindows((h, l) => { if (EstaMarcada(h)) lista.Add(h); return true; }, IntPtr.Zero);
        return lista;
    }

    // La ventana en foco. Si en ese momento el foco lo tiene la rueda de acciones de Logi
    // (u otra cosa que no es una ventana normal), espera un poco a que lo devuelva y,
    // si no, coge la primera ventana normal en el orden Z.
    static IntPtr BuscarVentanaObjetivo()
    {
        for (int i = 0; i < 10; i++)
        {
            IntPtr fg = GetForegroundWindow();
            if (fg != IntPtr.Zero) fg = GetAncestor(fg, GA_ROOT);
            if (EsVentanaValida(fg)) return fg;
            Thread.Sleep(50);
        }

        for (IntPtr h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero; h = GetWindow(h, GW_HWNDNEXT))
            if (EsVentanaValida(h)) return h;
        return IntPtr.Zero;
    }

    static bool EsVentanaValida(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero || !IsWindowVisible(hWnd) || IsIconic(hWnd)) return false;
        if ((GetWindowLong(hWnd, GWL_EXSTYLE) & WS_EX_TOOLWINDOW) != 0) return false;

        int cloaked;
        if (DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0) return false;

        var cls = new StringBuilder(256);
        GetClassName(hWnd, cls, cls.Capacity);
        switch (cls.ToString())
        {
            case "Progman": case "WorkerW":                 // escritorio
            case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd": // barra de tareas
                return false;
        }

        uint pid;
        GetWindowThreadProcessId(hWnd, out pid);
        if (pid == (uint)Process.GetCurrentProcess().Id) return false;
        try
        {
            string proc = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant();
            if (proc.StartsWith("logi")) return false;      // rueda de acciones / Logi Options+
        }
        catch { }
        return true;
    }
}
