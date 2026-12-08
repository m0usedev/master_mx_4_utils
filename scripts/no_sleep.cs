using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// Activa/desactiva el modo "no sleep", pensado para dejar el equipo trabajando sin vigilancia
// (procesos largos, agentes de IA, descargas...) sin que se suspenda o se bloquee por inactividad a mitad:
//  - El equipo no se suspende ni apaga la pantalla.
//  - Si no se toca teclado ni ratón en un rato, pulsa F15 (tecla que no existe en los teclados
//    normales y que ninguna aplicación usa) para que el sistema no considere al usuario inactivo.
// Primera pulsación → se activa y el proceso se queda vivo; segunda → avisa al proceso activo y este termina.
//
// Mientras está activo se muestra un panel (abajo a la derecha, se puede arrastrar u ocultar) con el estado:
// PID del proceso, segundos de inactividad y pulsaciones simuladas; tiene un botón para probar la pulsación,
// otro para desactivar y la casilla "Vista local": el panel se ve en pantalla pero no sale en capturas,
// grabaciones ni pantalla compartida, para que no estorbe al hacer capturas o grabar.
// También hay un icono verde en la bandeja del sistema (clic: mostrar/ocultar el panel).
static class NoSleep
{
    const string NOMBRE_ACTIVO = "Local\\MX4_NoSleep";
    const string NOMBRE_PARAR = "Local\\MX4_NoSleep_Parar";
    const int SEGUNDOS_INACTIVO = 60;   // pulsar F15 si se lleva este tiempo sin actividad

    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint flags);
    const uint ES_CONTINUOUS = 0x80000000, ES_SYSTEM_REQUIRED = 0x00000001, ES_DISPLAY_REQUIRED = 0x00000002;

    [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO info);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    const byte VK_F15 = 0x7E;
    const uint KEYEVENTF_KEYUP = 0x0002;

    static Mutex activo;                 // existe mientras el modo está activo (campo: que no lo libere el GC)
    static EventWaitHandle parar;
    static NotifyIcon icono;
    static PanelEstado panel;
    static int pulsaciones;
    static DateTime? ultimaPulsacion;
    static readonly DateTime inicio = DateTime.Now;

    // Preferencia guardada en el registro del usuario: ¿excluir el panel de capturas/grabaciones/pantalla compartida?
    const string CLAVE_REGISTRO = @"Software\MX4Utils\NoSleep";
    static bool OcultarEnCapturas
    {
        get
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(CLAVE_REGISTRO))
                return k == null || Convert.ToInt32(k.GetValue("OcultarEnCapturas", 1)) != 0;   // por defecto: sí
        }
        set
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(CLAVE_REGISTRO))
                k.SetValue("OcultarEnCapturas", value ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord);
        }
    }

    [STAThread]
    static void Main()
    {
        bool soyElPrimero;
        activo = new Mutex(true, NOMBRE_ACTIVO, out soyElPrimero);
        if (!soyElPrimero)
        {
            // Ya estaba activo → pedir al proceso activo que se desactive (él lo muestra en su panel)
            try { EventWaitHandle.OpenExisting(NOMBRE_PARAR).Set(); } catch { }
            return;
        }
        parar = new EventWaitHandle(false, EventResetMode.AutoReset, NOMBRE_PARAR);

        SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);

        panel = new PanelEstado();
        panel.Show();

        var menu = new ContextMenuStrip();
        menu.Items.Add("Mostrar / ocultar panel", null, (s, e) => AlternarPanel());
        menu.Items.Add("Desactivar no sleep", null, (s, e) => Desactivar());
        icono = new NotifyIcon
        {
            Icon = CrearIcono(),
            Text = "No sleep: activo",
            ContextMenuStrip = menu,
            Visible = true
        };
        icono.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) AlternarPanel(); };

        // Cada 15 s: ¿hace falta simular actividad?
        var reloj = new System.Windows.Forms.Timer { Interval = 15000 };
        reloj.Tick += (s, e) => { if (SegundosSinActividad() >= SEGUNDOS_INACTIVO) PulsarF15(); };
        reloj.Start();
        // ¿Han pedido desactivar desde la rueda (segunda pulsación)?
        var vigilarParar = new System.Windows.Forms.Timer { Interval = 250 };
        vigilarParar.Tick += (s, e) => { if (parar.WaitOne(0)) { vigilarParar.Stop(); Desactivar(); } };
        vigilarParar.Start();

        Application.Run();
    }

    static void AlternarPanel()
    {
        if (panel.Visible) panel.Hide(); else panel.Show();
    }

    static bool desactivando;
    static void Desactivar()
    {
        if (desactivando) return;
        desactivando = true;
        SetThreadExecutionState(ES_CONTINUOUS);
        icono.Visible = false;
        icono.Dispose();
        panel.MostrarDesactivado(() => Application.ExitThread());
    }

    static double SegundosSinActividad()
    {
        var info = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
        GetLastInputInfo(ref info);
        return unchecked((uint)Environment.TickCount - info.dwTime) / 1000.0;
    }

    static void PulsarF15()
    {
        keybd_event(VK_F15, 0, 0, UIntPtr.Zero);
        keybd_event(VK_F15, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        pulsaciones++;
        ultimaPulsacion = DateTime.Now;
    }

    static Icon CrearIcono()
    {
        var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(new SolidBrush(Color.FromArgb(34, 160, 70)), 3, 3, 26, 26);
            g.DrawEllipse(new Pen(Color.White, 2), 3, 3, 26, 26);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    // Panel de estado. Siempre encima, no roba el foco al aparecer ni al pulsar sus botones.
    class PanelEstado : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
        [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint affinity);
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        const uint WDA_NONE = 0x00, WDA_EXCLUDEFROMCAPTURE = 0x11;   // Windows 10 2004+

        static readonly Color VERDE = Color.FromArgb(28, 120, 56), GRIS = Color.FromArgb(80, 80, 80);
        readonly Label titulo, info;
        readonly CheckBox ocultar;
        readonly Button probar, desactivar, esconder;
        readonly System.Windows.Forms.Timer refresco;

        public PanelEstado()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = VERDE;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9);
            Size = new Size(340, 150);
            var zona = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(zona.Right - Width - 16, zona.Bottom - Height - 16);

            titulo = new Label { Text = "●  No sleep activado", Font = new Font("Segoe UI", 13, FontStyle.Bold), Location = new Point(12, 8), Size = new Size(280, 30) };
            esconder = Boton("—", new Point(300, 8), new Size(28, 26));
            esconder.Click += (s, e) => Hide();
            info = new Label { Location = new Point(14, 40), Size = new Size(316, 38) };
            ocultar = new CheckBox { Text = "Vista local", Checked = OcultarEnCapturas, Location = new Point(14, 80), AutoSize = true };
            ocultar.CheckedChanged += (s, e) => { OcultarEnCapturas = ocultar.Checked; AplicarOcultar(); };
            probar = Boton("Probar ahora", new Point(14, 110), new Size(130, 28));
            probar.Click += (s, e) => { PulsarF15(); Actualizar(); };
            desactivar = Boton("Desactivar", new Point(198, 110), new Size(130, 28));
            desactivar.Click += (s, e) => Desactivar();
            Controls.AddRange(new Control[] { titulo, esconder, info, ocultar, probar, desactivar });

            // Arrastrar el panel desde el fondo o los textos
            MouseDown += Arrastrar; titulo.MouseDown += Arrastrar; info.MouseDown += Arrastrar;

            refresco = new System.Windows.Forms.Timer { Interval = 1000 };
            refresco.Tick += (s, e) => Actualizar();
            refresco.Start();
            Actualizar();
        }

        static Button Boton(string texto, Point pos, Size tam)
        {
            var b = new Button { Text = texto, Location = pos, Size = tam, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.FromArgb(52, 140, 78), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderColor = Color.FromArgb(200, 230, 210);
            return b;
        }

        void Actualizar()
        {
            info.Text = string.Format("PID {0} · No sleep desde las {1:HH:mm}\nInactividad: {2:0} s · Pulsaciones F15: {3}{4}",
                System.Diagnostics.Process.GetCurrentProcess().Id, inicio, SegundosSinActividad(), pulsaciones,
                ultimaPulsacion.HasValue ? string.Format(" (última {0:HH:mm:ss})", ultimaPulsacion.Value) : "");
        }

        public void MostrarDesactivado(Action alTerminar)
        {
            refresco.Stop();
            BackColor = GRIS;
            titulo.Text = "○  No sleep desactivado";
            info.Text = string.Format("PID {0} · cerrando el proceso…", System.Diagnostics.Process.GetCurrentProcess().Id);
            ocultar.Visible = probar.Visible = desactivar.Visible = esconder.Visible = false;
            int alto = 68;   // más bajo, manteniendo el borde inferior donde estaba
            Top += Height - alto;
            Height = alto;
            Show();

            // 1,5 s visible, se desvanece y termina
            int ticks = 0;
            var t = new System.Windows.Forms.Timer { Interval = 30 };
            t.Tick += (s, e) =>
            {
                if (++ticks > 50) Opacity -= 0.1;
                if (Opacity <= 0.05) { t.Stop(); Close(); alTerminar(); }
            };
            t.Start();
        }

        void AplicarOcultar()
        {
            SetWindowDisplayAffinity(Handle, ocultar.Checked ? WDA_EXCLUDEFROMCAPTURE : WDA_NONE);
        }

        void Arrastrar(object s, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0xA1 /* WM_NCLBUTTONDOWN */, new IntPtr(2) /* HTCAPTION */, IntPtr.Zero);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int redondeadas = 2; // DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWCP_ROUND = 2 (Windows 11)
            try { DwmSetWindowAttribute(Handle, 33, ref redondeadas, sizeof(int)); } catch { }
            AplicarOcultar();
        }

        // Cerrar con Alt+F4 equivale a desactivar
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !desactivando) { e.Cancel = true; Desactivar(); return; }
            base.OnFormClosing(e);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x00000008 | 0x00000080 | 0x08000000;   // WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
                return cp;
            }
        }
    }
}
