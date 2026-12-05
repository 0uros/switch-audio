// AlternarAudio: alterna la salida de audio de Windows 11 desde la barra de tareas o la bandeja.
// Compilar con build.ps1 (csc de .NET Framework 4.x, C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("AlternarAudio")]
[assembly: System.Reflection.AssemblyProduct("AlternarAudio")]
[assembly: System.Reflection.AssemblyDescription("Switch the Windows audio output with one click or a shortcut")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

// ---------- Core Audio ----------
[StructLayout(LayoutKind.Sequential, Pack = 4)] struct PropKey { public Guid Fmt; public int Pid; public PropKey(string g, int p) { Fmt = new Guid(g); Pid = p; } }
[StructLayout(LayoutKind.Explicit, Size = 24)] struct PropVar { [FieldOffset(0)] public ushort Vt; [FieldOffset(8)] public IntPtr Ptr; }

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCom { }
[ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class PolicyConfigCom { }

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection col);
    [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice dev);
    [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice dev);
    [PreserveSig] int RegisterEndpointNotificationCallback(IMMNotificationClient c);
    [PreserveSig] int UnregisterEndpointNotificationCallback(IMMNotificationClient c);
}
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceCollection { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IMMDevice d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, out IntPtr o);
    [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore s);
    [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
}
[ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out PropKey k); [PreserveSig] int GetValue(ref PropKey k, out PropVar v); }
[ComImport, Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMNotificationClient
{
    void OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, int state);
    void OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id);
    void OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);
    void OnDefaultDeviceChanged(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string id);
    void OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, PropKey k);
}
[ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPolicyConfig
{
    void R0(); void R1(); void R2(); void R3(); void R4(); void R5(); void R6(); void R7(); void R8(); void R9();
    [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
}

static class Audio
{
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVar v);
    static readonly IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
    public static void Listen(IMMNotificationClient c) { en.RegisterEndpointNotificationCallback(c); }

    static string Str(IPropertyStore s, string g, int pid)
    {
        PropKey k = new PropKey(g, pid); PropVar v;
        if (s.GetValue(ref k, out v) != 0) return "";
        string r = v.Vt == 31 ? Marshal.PtrToStringUni(v.Ptr) : "";
        PropVariantClear(ref v);
        return r ?? "";
    }
    static bool Has(string s, string x) { return s.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0; }
    public static string DefaultId()
    {
        IMMDevice d; string id;
        if (en.GetDefaultAudioEndpoint(0, 1, out d) != 0 || d == null) return "";
        d.GetId(out id); return id;
    }
    public static List<Dev> Active()
    {
        var res = new List<Dev>(); IMMDeviceCollection col; int n;
        if (en.EnumAudioEndpoints(0, 1, out col) != 0) return res;
        col.GetCount(out n);
        for (int i = 0; i < n; i++)
        {
            IMMDevice d; IPropertyStore s; string id;
            if (col.Item(i, out d) != 0 || d.GetId(out id) != 0 || d.OpenPropertyStore(0, out s) != 0) continue;
            string name = Str(s, "a45c254e-df1c-4efd-8020-67d146a850e0", 2);
            string icon = Str(s, "259abffc-50a7-47ce-af08-68c9a7d73366", 12);
            string adapter = Str(s, "b3f8fa53-0004-438e-9003-51a46e139bfc", 6);
            Kind k = Kind.Speakers;
            if (icon.EndsWith(",-3011") || Has(name, "auricular") || Has(name, "headphone")) k = Kind.Headphones;
            else if (Has(name, "headset")) k = Kind.Headset;
            else if (icon.EndsWith(",-3017")) k = Kind.Monitor;
            var dev = new Dev { Id = id, Name = name, Adapter = adapter, Kind = k };
            // Bluetooth: el enumerador es BTHENUM (audio) o BTHHFENUM (manos libres); la dirección está en el Id del dispositivo.
            string bus = Str(s, "a45c254e-df1c-4efd-8020-67d146a850e0", 24).ToUpperInvariant();
            var m = System.Text.RegularExpressions.Regex.Match(Str(s, "b3f8fa53-0004-438e-9003-51a46e139bfc", 2), "&([0-9A-Fa-f]{12})_");
            if (bus.StartsWith("BTH") && m.Success) dev.Key = "BT:" + m.Groups[1].Value.ToUpperInvariant() + ":" + bus;
            res.Add(dev);
        }
        return res;
    }
    public static bool Set(string id)
    {
        var p = (IPolicyConfig)new PolicyConfigCom(); bool ok = true;
        for (int role = 0; role < 3; role++) ok &= p.SetDefaultEndpoint(id, role) == 0; // general, multimedia y comunicaciones
        return ok;
    }
}

// ---------- Estética ----------
static class Ui
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    const string Pers = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    static bool Flag(string n) { object o = Registry.GetValue(Pers, n, 1); return !(o is int) || (int)o != 0; }
    public static bool TaskbarDark { get { return !Flag("SystemUsesLightTheme"); } }
    public static bool Dark { get { return !Flag("AppsUseLightTheme"); } }
    public static Color Back { get { return Dark ? Color.FromArgb(44, 44, 44) : Color.FromArgb(249, 249, 249); } }
    public static Color Fore { get { return Dark ? Color.White : Color.FromArgb(27, 27, 27); } }
    public static Color Dim { get { return Dark ? Color.FromArgb(200, 200, 200) : Color.FromArgb(96, 96, 96); } }
    public static Color Hover { get { return Dark ? Color.FromArgb(56, 56, 56) : Color.FromArgb(238, 238, 238); } }
    public static Color Line { get { return Dark ? Color.FromArgb(62, 62, 62) : Color.FromArgb(225, 225, 225); } }
    public static Color Accent
    {
        get
        {
            object o = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "AccentColor", null);
            if (!(o is int)) return Color.FromArgb(0, 120, 212);
            int v = (int)o; // ABGR
            return Color.FromArgb(v & 255, (v >> 8) & 255, (v >> 16) & 255);
        }
    }
    public static Color Page { get { return Dark ? Color.FromArgb(32, 32, 32) : Color.FromArgb(243, 243, 243); } }
    public static Color Card { get { return Dark ? Color.FromArgb(43, 43, 43) : Color.FromArgb(251, 251, 251); } }
    public static Color Hover2 { get { return Dark ? Color.FromArgb(66, 66, 66) : Color.FromArgb(229, 229, 229); } }
    public static Color Warn { get { return Dark ? Color.FromArgb(252, 225, 0) : Color.FromArgb(157, 93, 0); } }
    public static bool AccentLight { get { Color a = Accent; return 0.299 * a.R + 0.587 * a.G + 0.114 * a.B > 150; } }
    public static string Glyph(Kind k) { return k == Kind.Headphones ? "\uE7F6" : k == Kind.Headset ? "\uE95B" : k == Kind.Monitor ? "\uE7F4" : "\uE7F5"; }
    public static void Round(Form f)
    {
        int corner = 2, dark = Dark ? 1 : 0;
        DwmSetWindowAttribute(f.Handle, 33, ref corner, 4);
        DwmSetWindowAttribute(f.Handle, 20, ref dark, 4);
    }
    public static void DrawGlyph(Graphics g, string s, float px, Color c, RectangleF r)
    {
        using (var f = new Font("Segoe Fluent Icons", px, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(c))
        using (var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoClip })
            g.DrawString(s, f, b, r, sf);
    }
    // Las salidas Bluetooth se muestran con la runa de Bluetooth en lugar del ícono de su tipo.
    public const string BtGlyph = "";
    public static void DrawMark(Graphics g, string glyph, bool bt, float px, Color fg, Color back, RectangleF r) { DrawGlyph(g, bt ? BtGlyph : glyph, px, fg, r); }
    public static void DrawKind(Graphics g, Kind k, bool bt, float px, Color fg, Color back, RectangleF r) { DrawMark(g, Glyph(k), bt, px, fg, back, r); }
    public static GraphicsPath RoundRect(RectangleF r, float d)
    {
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }
    public static Icon MakeIcon(Kind kind, int size, bool tile, bool bt = false)
    {
        using (var bmp = new Bitmap(size, size))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                var r = new RectangleF(0, 0, size, size);
                if (tile)
                {
                    Color a = Accent;
                    using (var p = RoundRect(new RectangleF(0.5f, 0.5f, size - 1, size - 1), size * 0.4f)) using (var b = new SolidBrush(a)) g.FillPath(b, p);
                    DrawKind(g, kind, bt, size * 0.62f, AccentLight ? Color.Black : Color.White, a, r);
                }
                else DrawKind(g, kind, bt, size, TaskbarDark ? Color.White : Color.Black, Color.Transparent, r);
            }
            IntPtr h = bmp.GetHicon();
            Icon ic; using (var t = Icon.FromHandle(h)) ic = (Icon)t.Clone();
            DestroyIcon(h); return ic;
        }
    }
}

// Cartel breve al cambiar, abajo al centro, como los de Windows 11. No roba el foco.
class Osd : Form
{
    readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 1600 };
    string text = ""; Kind kind; bool bt;
    public Osd()
    {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; DoubleBuffered = true;
        t.Tick += delegate { t.Stop(); Hide(); };
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } }
    public void Pop(Profile d)
    {
        text = d.Name; kind = d.Shown; bt = d.Bluetooth; BackColor = Ui.Back;
        float k = DeviceDpi / 96f;
        Size ts; using (var f = new Font("Segoe UI Variable Text", 10.5f)) ts = TextRenderer.MeasureText(text, f);
        Size = new Size((int)(64 * k) + ts.Width, (int)(48 * k));
        var wa = Screen.PrimaryScreen.WorkingArea;
        Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Bottom - Height - (int)(12 * k));
        Ui.Round(this); Invalidate(); t.Stop(); if (!Visible) Show(); t.Start();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        float k = DeviceDpi / 96f; var g = e.Graphics; g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Ui.DrawKind(g, kind, bt, 20 * k, Ui.Fore, Ui.Back, new RectangleF(14 * k, 0, 24 * k, Height));
        using (var f = new Font("Segoe UI Variable Text", 10.5f))
            TextRenderer.DrawText(g, text, f, new Rectangle((int)(46 * k), 0, Width - (int)(46 * k), Height), Ui.Fore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}

class Item { public string Text, Glyph; public bool On, Sep, Bt; public Action Run; }

class Flyout : Form
{
    List<Item> items = new List<Item>(); int hover = -1;
    public DateTime ClosedAt = DateTime.MinValue;
    public Flyout()
    {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; DoubleBuffered = true; KeyPreview = true;
        Deactivate += delegate { ClosedAt = DateTime.Now; Hide(); };
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Hide(); };
    }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; return c; } }
    float K { get { return DeviceDpi / 96f; } }
    int H(Item i) { return (int)((i.Sep ? 9 : 38) * K); }
    public void Open(List<Item> list)
    {
        items = list; hover = -1; BackColor = Ui.Back;
        int h = (int)(8 * K); foreach (var i in items) h += H(i);
        Size = new Size((int)(280 * K), h);
        var p = Cursor.Position; var wa = Screen.FromPoint(p).WorkingArea; int m = (int)(12 * K);
        Location = new Point(Math.Max(wa.Left + m, Math.Min(p.X - Width / 2, wa.Right - Width - m)), wa.Bottom - Height - m);
        Ui.Round(this); Show(); Activate(); Invalidate();
    }
    int Hit(int y) { int cy = (int)(4 * K); for (int i = 0; i < items.Count; i++) { int h = H(items[i]); if (y >= cy && y < cy + h) return items[i].Sep ? -1 : i; cy += h; } return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { int n = Hit(e.Y); if (n != hover) { hover = n; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { int n = Hit(e.Y); if (n < 0) return; Hide(); items[n].Run(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
        int y = (int)(4 * K);
        using (var f = new Font("Segoe UI Variable Text", 10f))
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i]; int h = H(it);
                if (it.Sep) { using (var p = new Pen(Ui.Line)) g.DrawLine(p, 0, y + h / 2, Width, y + h / 2); y += h; continue; }
                var r = new RectangleF(4 * K, y + 1 * K, Width - 8 * K, h - 2 * K);
                if (i == hover || it.On) using (var p = Ui.RoundRect(r, 8 * K)) using (var b = new SolidBrush(Ui.Hover)) g.FillPath(b, p);
                if (it.On) using (var p = Ui.RoundRect(new RectangleF(r.X, r.Y + r.Height / 2 - 8 * K, 3 * K, 16 * K), 3 * K)) using (var b = new SolidBrush(Ui.Accent)) g.FillPath(b, p);
                var gr = new RectangleF(14 * K, y, 20 * K, h); Color fc = it.On ? Ui.Fore : Ui.Dim;
                Ui.DrawMark(g, it.Glyph, it.Bt, 16 * K, fc, i == hover || it.On ? Ui.Hover : Ui.Back, gr);
                TextRenderer.DrawText(g, it.Text, f, new Rectangle((int)(46 * K), y, Width - (int)(54 * K), h), Ui.Fore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                y += h;
            }
    }
}

// Ventana siempre minimizada: es el botón de la barra de tareas. Cada clic alterna en vez de restaurarla.
class TaskButton : Form
{
    public event Action Clicked, CloseAsked;
    public TaskButton() { FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; ShowInTaskbar = true; StartPosition = FormStartPosition.Manual; Location = new Point(-32000, -32000); Size = new Size(200, 100); WindowState = FormWindowState.Minimized; }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x112)
        {
            int c = (int)(m.WParam.ToInt64() & 0xFFF0);
            if (c == 0xF120) { if (Clicked != null) Clicked(); return; }
            if (c == 0xF060) { if (CloseAsked != null) CloseAsked(); return; }
        }
        base.WndProc(ref m);
    }
}

class App : Form, IMMNotificationClient
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, int mod, int vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SetCurrentProcessExplicitAppUserModelID(string id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    static readonly int OpenMsg = RegisterWindowMessage("AlternarAudio.Abrir");

    readonly NotifyIcon tray = new NotifyIcon();
    readonly Osd osd = new Osd(); readonly Flyout fly = new Flyout();
    readonly System.Windows.Forms.Timer retry = new System.Windows.Forms.Timer { Interval = 5000 };
    TaskButton task; SettingsForm settings; string shown = null; bool hot, paused;

    App()
    {
        IntPtr h = Handle; // crea la ventana oculta sin mostrarla
        tray.MouseClick += (s, e) =>
        {
            if (e.Button == MouseButtons.Left) Toggle();
            else if (e.Button == MouseButtons.Right && (DateTime.Now - fly.ClosedAt).TotalMilliseconds > 250) OpenMenu();
        };
        Audio.Listen(this);
        SystemEvents.UserPreferenceChanged += delegate { Later(true); };
        retry.Tick += delegate { Hot(); }; // si otro programa usa el atajo, reintenta
        if (Config.TaskOn) ShowTask(true);
        Refresh2(true); tray.Visible = true;
        Hot(); if (!hot && Config.HotVk != 0) { retry.Start(); Warn(L.T("El atajo ", "The shortcut ") + Hotkey.Text(Config.HotMods, Config.HotVk) + L.T(" lo usa otro programa. Podés cambiarlo en Configuración.", " is in use by another program. You can change it in Settings.")); }
    }
    void Warn(string s) { tray.ShowBalloonTip(4000, "Alternar audio", s, ToolTipIcon.Warning); }
    bool Reg(int mods, int vk) { return RegisterHotKey(Handle, 1, mods | 0x4000, vk); }
    void Unreg() { if (hot) { UnregisterHotKey(Handle, 1); hot = false; } }
    void Hot()
    {
        if (!paused && !hot && Config.HotVk != 0) hot = Reg(Config.HotMods, Config.HotVk);
        if (hot || Config.HotVk == 0) retry.Stop();
    }
    void Pause() { paused = true; Unreg(); }
    void Resume() { paused = false; Hot(); if (!hot && Config.HotVk != 0) retry.Start(); }
    // Solo guarda el atajo si Windows lo aceptó; si no, vuelve al anterior.
    bool ApplyHot(int mods, int vk)
    {
        paused = false; Unreg(); retry.Stop();
        if (vk != 0 && !Reg(mods, vk)) { Resume(); return false; }
        hot = vk != 0; Config.SetHot(mods, vk); return true;
    }
    void OpenSettings()
    {
        if (settings == null || settings.IsDisposed)
        {
            settings = new SettingsForm(Pause, Resume, ApplyHot, () => hot, SetTask, () => Refresh2(true));
            settings.FormClosed += delegate { if (paused) Resume(); settings = null; };
            settings.Icon = Ui.MakeIcon(Kind.Speakers, 32, true);
            settings.Show();
        }
        settings.Activate();
    }
    protected override void SetVisibleCore(bool v) { base.SetVisibleCore(false); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x312) Toggle(); else if (m.Msg == OpenMsg) OpenSettings(); base.WndProc(ref m); }

    void ShowTask(bool on)
    {
        if (on && task == null) { task = new TaskButton(); task.Clicked += Toggle; task.CloseAsked += delegate { BeginInvoke((Action)delegate { SetTask(false); }); }; task.Show(); }
        else if (!on && task != null) { task.Dispose(); task = null; }
    }
    void SetTask(bool on) { Config.TaskOn = on; ShowTask(on); Refresh2(true); }
    void Toggle()
    {
        var p = Rotation.Next(Config.Profiles(), Audio.DefaultId());
        if (p != null) Pick(p); else Warn(L.T("No hay ninguna salida elegida que esté conectada.", "None of the selected outputs is connected."));
    }
    void Pick(Profile p) { if (Audio.Set(p.Endpoint)) { Refresh2(false); osd.Pop(p); } else Warn(L.T("No se pudo cambiar a ", "Could not switch to ") + p.Name); }
    void Refresh2(bool force)
    {
        string id = Audio.DefaultId(); if (!force && id == shown) return; shown = id;
        var d = Config.Profiles().Find(x => x.Endpoint == id && x.Connected) ?? new Profile { LastName = L.T("Sin salida de audio", "No audio output") };
        var old = tray.Icon; tray.Icon = Ui.MakeIcon(d.Shown, SystemInformation.SmallIconSize.Width, false, d.Bluetooth); if (old != null) old.Dispose();
        string tip = L.T("Salida: ", "Output: ") + d.Name + (d.Bluetooth ? " (Bluetooth)" : ""); tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
        if (task != null) { var o2 = task.Icon; task.Icon = Ui.MakeIcon(d.Shown, 48, true, d.Bluetooth); task.Text = d.Name; if (o2 != null) o2.Dispose(); }
    }
    void OpenMenu()
    {
        var l = new List<Item>(); string cur = Audio.DefaultId();
        foreach (var d in Config.Profiles())
        {
            if (!d.Connected || !d.Enabled && d.Endpoint != cur) continue;
            var x = d; l.Add(new Item { Text = x.Name, Glyph = Ui.Glyph(x.Shown), Bt = x.Bluetooth, On = x.Endpoint == cur, Run = delegate { Pick(x); } });
        }
        l.Add(new Item { Sep = true });
        l.Add(new Item { Text = L.T("Configuración", "Settings"), Glyph = "\uE713", Run = OpenSettings });
        l.Add(new Item { Text = L.T("Sonido de Windows", "Windows sound settings"), Glyph = "\uE767", Run = delegate { System.Diagnostics.Process.Start("ms-settings:sound"); } });
        l.Add(new Item { Text = L.T("Salir", "Exit"), Glyph = "\uE711", Run = delegate { tray.Visible = false; Unreg(); Application.Exit(); } });
        fly.Open(l);
    }
    void Later(bool force) { try { if (IsHandleCreated) BeginInvoke((Action)delegate { Refresh2(force); if (force && settings != null) settings.DevicesChanged(); }); } catch (InvalidOperationException) { } }
    // Avisos de Windows (llegan en otro hilo): mantienen el ícono al día aunque cambies la salida desde otro lado.
    public void OnDefaultDeviceChanged(int flow, int role, string id) { if (flow == 0) Later(false); }
    public void OnDeviceStateChanged(string id, int s) { Later(true); }
    public void OnDeviceAdded(string id) { }
    public void OnDeviceRemoved(string id) { }
    public void OnPropertyValueChanged(string id, PropKey k) { }

    [STAThread]
    static void Main(string[] args)
    {
        bool first;
        using (new Mutex(true, "AlternarAudio.Unica", out first))
        {
            if (!first) { PostMessage((IntPtr)0xFFFF, OpenMsg, IntPtr.Zero, IntPtr.Zero); return; } // abrirla de nuevo muestra la configuración
            SetProcessDPIAware(); SetCurrentProcessExplicitAppUserModelID("AlternarAudio.App");
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            var app = new App(); Application.Run();
            GC.KeepAlive(app);
        }
    }
}
