using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// Copia al portapapeles la ruta absoluta de lo seleccionado en el Explorador (o en el escritorio).
// Varios elementos seleccionados → una ruta por línea.
// Sin nada seleccionado → la ruta de la carpeta abierta.
// En Windows 11 tiene en cuenta la pestaña activa del Explorador.
static class CopiarRuta
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    const uint GA_ROOT = 2;

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IServiceProvider
    {
        [PreserveSig] int QueryService(ref Guid service, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object obj);
    }

    // Solo se usa GetWindow (primer método, heredado de IOleWindow)
    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellBrowser
    {
        [PreserveSig] int GetWindow(out IntPtr hwnd);
    }

    // Solo se usa FindWindowSW; los métodos anteriores ocupan su hueco en la vtable
    [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IShellWindows
    {
        void get_Count(); void Item(); void _NewEnum(); void Register(); void RegisterPending();
        void Revoke(); void OnNavigate(); void OnActivated();
        [return: MarshalAs(UnmanagedType.IDispatch)]
        object FindWindowSW(ref object loc, ref object locRoot, int swClass, out int hwnd, int options);
    }

    static readonly Guid SID_STopLevelBrowser = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
    static readonly Guid IID_IShellBrowser = new Guid("000214E2-0000-0000-C000-000000000046");
    static readonly Guid CLSID_ShellWindows = new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39");
    const int SWC_DESKTOP = 8, SWFO_NEEDDISPATCH = 1;

    [STAThread]
    static void Main()
    {
        IntPtr ventana = VentanaEnFoco();
        if (ventana == IntPtr.Zero) return;

        string texto = null;
        try
        {
            switch (Clase(ventana))
            {
                case "CabinetWClass": case "ExploreWClass": texto = RutaExplorador(ventana); break;
                case "Progman": case "WorkerW": texto = RutaEscritorio(); break;
            }
        }
        catch { }
        if (string.IsNullOrEmpty(texto)) return;

        for (int i = 0; i < 10; i++)
        {
            try { Clipboard.SetText(texto, TextDataFormat.UnicodeText); return; }
            catch (ExternalException) { Thread.Sleep(50); }
        }
    }

    // Lo exportado para poder probarlo pasando una ventana concreta
    public static string RutaExplorador(IntPtr ventana)
    {
        object windows = Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_ShellWindows));
        IntPtr pestanaActiva = FindWindowEx(ventana, IntPtr.Zero, "ShellTabWindowClass", null);
        int n = (int)Get(windows, "Count");
        for (int i = 0; i < n; i++)
        {
            object w = Call(windows, "Item", i);
            if (w == null) continue;
            try
            {
                if (new IntPtr(Convert.ToInt64(Get(w, "HWND"))) != ventana) continue;
                if (pestanaActiva != IntPtr.Zero && PestanaDe(w) != pestanaActiva) continue;
                return RutaDe(Get(w, "Document"));
            }
            catch { }
        }
        return null;
    }

    static string RutaEscritorio()
    {
        var windows = (IShellWindows)Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_ShellWindows));
        object loc = 0, root = null; // CSIDL_DESKTOP
        int hwnd;
        object w = windows.FindWindowSW(ref loc, ref root, SWC_DESKTOP, out hwnd, SWFO_NEEDDISPATCH);
        return w == null ? null : RutaDe(Get(w, "Document"));
    }

    static IntPtr PestanaDe(object ventanaShell)
    {
        Guid sid = SID_STopLevelBrowser, iid = IID_IShellBrowser;
        object browser;
        if (((IServiceProvider)ventanaShell).QueryService(ref sid, ref iid, out browser) != 0) return IntPtr.Zero;
        IntPtr h;
        ((IShellBrowser)browser).GetWindow(out h);
        return h;
    }

    static string RutaDe(object vista)
    {
        object sel = Call(vista, "SelectedItems");
        int n = (int)Get(sel, "Count");
        var rutas = new List<string>();
        for (int i = 0; i < n; i++)
        {
            string r = (string)Get(Call(sel, "Item", i), "Path");
            if (!string.IsNullOrEmpty(r)) rutas.Add(r);
        }
        if (rutas.Count == 0)
            rutas.Add((string)Get(Get(Get(vista, "Folder"), "Self"), "Path"));

        rutas.RemoveAll(r => r.StartsWith("::")); // "Este equipo", "Inicio"... no tienen ruta real
        return string.Join(Environment.NewLine, rutas.ToArray());
    }

    static object Get(object o, string prop)
    {
        return o.GetType().InvokeMember(prop, BindingFlags.GetProperty, null, o, null);
    }

    static object Call(object o, string metodo, params object[] args)
    {
        return o.GetType().InvokeMember(metodo, BindingFlags.InvokeMethod, null, o, args);
    }

    static string Clase(IntPtr h)
    {
        var sb = new StringBuilder(256);
        GetClassName(h, sb, sb.Capacity);
        return sb.ToString();
    }

    // La ventana en foco; si aún lo tiene la rueda de acciones de Logi, espera a que lo devuelva
    static IntPtr VentanaEnFoco()
    {
        for (int i = 0; i < 20; i++)
        {
            IntPtr fg = GetForegroundWindow();
            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            string nombre = "";
            try { nombre = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant(); } catch { }
            if (fg != IntPtr.Zero && !nombre.StartsWith("logi")) return GetAncestor(fg, GA_ROOT);
            Thread.Sleep(50);
        }
        return IntPtr.Zero;
    }
}
