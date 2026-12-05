// Ventana de configuración. Los cambios se aplican y guardan al momento.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Botón plano (texto o ícono). Hereda de Button para conservar teclado y accesibilidad.
class FlatBtn : Button
{
    public bool IsGlyph; bool over;
    public FlatBtn() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        float k = DeviceDpi / 96f; var g = e.Graphics; g.Clear(Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
        var r = new RectangleF(1, 1, Width - 3, Height - 3);
        using (var p = Ui.RoundRect(r, 8 * k))
        {
            if (!IsGlyph || over && Enabled) using (var b = new SolidBrush(over && Enabled ? Ui.Hover2 : Ui.Hover)) g.FillPath(b, p);
            if (Focused && ShowFocusCues) using (var n = new Pen(Ui.Fore, 1.5f * k)) g.DrawPath(n, p);
            else if (!IsGlyph) using (var n = new Pen(Ui.Line)) g.DrawPath(n, p);
        }
        Color c = Enabled ? Ui.Fore : Ui.Line;
        if (IsGlyph)
        {
            Ui.DrawGlyph(g, Text, 16 * k, c, new RectangleF(0, 0, Width, Height));
        }
        else TextRenderer.DrawText(g, Text, Font, ClientRectangle, c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

// Interruptor al estilo W11.
class Switch : CheckBox
{
    public Switch() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); AutoSize = false; }
    protected override void OnPaint(PaintEventArgs e)
    {
        float k = DeviceDpi / 96f; var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(2 * k, (Height - 20 * k) / 2, 40 * k, 20 * k);
        using (var p = Ui.RoundRect(r, 20 * k))
        {
            if (Checked) using (var b = new SolidBrush(Ui.Accent)) g.FillPath(b, p);
            else using (var n = new Pen(Ui.Dim, 1.2f * k)) g.DrawPath(n, p);
        }
        float d = 12 * k, x = Checked ? r.Right - d - 4 * k : r.X + 4 * k;
        using (var b = new SolidBrush(Checked ? (Ui.AccentLight ? Color.Black : Color.White) : Ui.Dim)) g.FillEllipse(b, x, r.Y + 4 * k, d, d);
        if (Focused && ShowFocusCues) using (var n = new Pen(Ui.Fore)) g.DrawRectangle(n, 0, 0, Width - 1, Height - 1);
    }
}

// Graba un atajo: clic, apretar la combinación. Esc cancela; Retroceso lo quita.
class HotBox : FlatBtn
{
    public event Action Started, Cancelled; public event Action<int, int> Captured;
    public bool Recording { get; private set; }
    protected override void OnClick(EventArgs e) { base.OnClick(e); if (!Recording) { Recording = true; Text = L.T("Apretá la combinación…", "Press the shortcut…"); if (Started != null) Started(); } }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Stop(); }
    public void Stop() { if (!Recording) return; Recording = false; if (Cancelled != null) Cancelled(); }
    protected override bool ProcessCmdKey(ref Message m, Keys k)
    {
        if (!Recording) return base.ProcessCmdKey(ref m, k);
        int vk = (int)(k & Keys.KeyCode);
        if (Hotkey.IsModifier(vk)) return true;
        int mods = ((k & Keys.Alt) != 0 ? 1 : 0) | ((k & Keys.Control) != 0 ? 2 : 0) | ((k & Keys.Shift) != 0 ? 4 : 0);
        if (mods == 0 && vk == 0x1B) { Stop(); return true; }
        Recording = false;
        if (mods == 0 && vk == 0x08) vk = 0;
        if (Captured != null) Captured(mods, vk);
        return true;
    }
}

class Card : Panel
{
    public Card() { DoubleBuffered = true; BackColor = Ui.Card; }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Ui.Page); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = Ui.RoundRect(new RectangleF(0, 0, Width - 1, Height - 1), 8 * DeviceDpi / 96f))
        using (var b = new SolidBrush(Ui.Card)) using (var n = new Pen(Ui.Line)) { e.Graphics.FillPath(b, p); e.Graphics.DrawPath(n, p); }
    }
}

class SettingsForm : Form
{
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string ids);
    readonly Panel body = new Panel { Dock = DockStyle.Fill };
    readonly ToolTip tips = new ToolTip();
    readonly Action suspend, resume, changed; readonly Func<int, int, bool> apply; readonly Func<bool> hotOk; readonly Action<bool> setTask;
    List<Profile> list; string note; int y; string signature = "";
    float K { get { return DeviceDpi / 96f; } }
    int S(float v) { return (int)Math.Round(v * K); }

    public SettingsForm(Action suspend, Action resume, Func<int, int, bool> apply, Func<bool> hotOk, Action<bool> setTask, Action changed)
    {
        this.suspend = suspend; this.resume = resume; this.apply = apply; this.hotOk = hotOk; this.setTask = setTask; this.changed = changed;
        Text = "Alternar audio"; Font = new Font("Segoe UI Variable Text", 10f); StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; MinimizeBox = false; AutoScaleMode = AutoScaleMode.None;
        BackColor = Ui.Page; Controls.Add(body);
        Build();
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Ui.Round(this); }

    // Se conectó o desconectó algo, o cambió el tema.
    public void DevicesChanged() { if (Sig(Config.Profiles()) != signature) Build(); }
    static string Sig(List<Profile> l) { return Ui.Dark + "|" + string.Join("|", l.ConvertAll(p => p.Id + p.Connected + p.LastName).ToArray()); }

    Label Lbl(Control parent, string t, float x, float yy, float w, float h, Color c, float size = 10f, bool bold = false)
    {
        var l = new Label { Text = t, AutoSize = false, AutoEllipsis = true, UseMnemonic = false, BackColor = Color.Transparent, ForeColor = c, TextAlign = ContentAlignment.MiddleLeft, Bounds = new Rectangle(S(x), S(yy), S(w), S(h)), Font = new Font(bold ? "Segoe UI Variable Text Semibold" : "Segoe UI Variable Text", size) };
        parent.Controls.Add(l); return l;
    }
    Card NewCard(float h) { var c = new Card { Bounds = new Rectangle(S(20), S(y) + body.AutoScrollPosition.Y, S(560), S(h)) }; body.Controls.Add(c); y += (int)h + 4; return c; }
    void Title(string t) { var l = Lbl(body, t, 20, y, 560, 28, Ui.Fore, 10f, true); l.Top += body.AutoScrollPosition.Y; y += 32; }
    FlatBtn Glyph(Control p, string g, string tip, float x, float yy, Action run)
    {
        var b = new FlatBtn { IsGlyph = true, Text = g, AccessibleName = tip, Bounds = new Rectangle(S(x), S(yy), S(34), S(34)) };
        b.Click += delegate { run(); }; tips.SetToolTip(b, tip); p.Controls.Add(b); return b;
    }
    void Commit(bool rebuild) { Config.Save(list); changed(); if (rebuild) BeginInvoke((Action)Build); }

    void Build()
    {
        list = Config.Profiles(); signature = Sig(list);
        body.SuspendLayout();
        body.AutoScrollPosition = Point.Empty;
        var old = new List<Control>(); foreach (Control c in body.Controls) old.Add(c);
        body.Controls.Clear(); foreach (var c in old) c.Dispose();
        BackColor = body.BackColor = Ui.Page; y = 16;

        Title(L.T("Atajo de teclado", "Keyboard shortcut"));
        var hc = NewCard(64);
        Lbl(hc, L.T("Cambiar de salida", "Switch output"), 16, 10, 260, 22, Ui.Fore);
        bool ok = hotOk(); int mods = Config.HotMods, vk = Config.HotVk;
        string sub = note ?? (vk == 0 ? L.T("Se puede alternar con el ícono", "You can still switch with the icon") : !ok ? L.T("Lo está usando otro programa", "In use by another program") : Hotkey.AltGr(mods, vk) ? L.T("Puede chocar con AltGr al escribir símbolos", "May clash with AltGr when typing symbols") : L.T("Clic para cambiarlo. Retroceso lo quita", "Click to change. Backspace removes it"));
        var hint = Lbl(hc, sub, 16, 32, 310, 22, (note != null || vk != 0 && !ok) ? Ui.Warn : Ui.Dim, 9f); note = null;
        var hb = new HotBox { Text = Hotkey.Text(mods, vk), AccessibleName = L.T("Atajo para cambiar de salida", "Shortcut to switch output"), Bounds = new Rectangle(S(340), S(15), S(204), S(34)) };
        // Un atajo ajeno nunca llega a esta ventana: Windows se lo da directo al otro programa.
        hb.Started += delegate { suspend(); hint.Text = L.T("¿No responde? La usa otro programa. Esc cancela", "No response? Another program uses it. Esc cancels"); };
        hb.Cancelled += delegate { resume(); hb.Text = Hotkey.Text(Config.HotMods, Config.HotVk); hint.Text = sub; };
        hb.Captured += (m, v) =>
        {
            string bad = v == 0 ? null : Hotkey.Problem(m, v);
            if (bad != null) { note = bad; resume(); }
            else if (!apply(v == 0 ? 0 : m, v)) note = Hotkey.Text(m, v) + L.T(" ya lo usa otro programa.", " is already in use by another program.");
            BeginInvoke((Action)Build);
        };
        hc.Controls.Add(hb); y += 12;

        Title(L.T("Salidas de audio", "Audio outputs"));
        for (int i = 0; i < list.Count; i++) Row(i);
        if (list.Count == 0) Lbl(NewCard(48), L.T("No hay salidas de audio activas", "There are no active audio outputs"), 16, 8, 500, 32, Ui.Dim);
        y += 12;

        var bts = Bt.Audio();
        if (bts.Count > 0)
        {
            Title("Bluetooth");
            foreach (var d in bts) BtRow(d);
            y += 12;
        }

        Title("General");
        Toggle(L.T("Mostrar en la barra de tareas", "Show on the taskbar"), Config.TaskOn, v => setTask(v));
        Toggle(L.T("Iniciar con Windows", "Start with Windows"), Config.AutoOn, v => Config.AutoOn = v);
        y += 16;

        var end = new Panel { Bounds = new Rectangle(0, S(y) - 2, 1, 1), BackColor = Ui.Page }; body.Controls.Add(end);
        ClientSize = new Size(S(600), Math.Min(S(y), Screen.FromControl(this).WorkingArea.Height - S(80)));
        if (ClientSize.Height < S(y)) ClientSize = new Size(S(600) + SystemInformation.VerticalScrollBarWidth, ClientSize.Height);
        body.AutoScroll = ClientSize.Height < S(y);
        SetWindowTheme(body.Handle, Ui.Dark ? "DarkMode_Explorer" : "Explorer", null);
        body.ResumeLayout(); Ui.Round(this);
    }

    void Toggle(string t, bool on, Action<bool> set)
    {
        var c = NewCard(48); Lbl(c, t, 16, 8, 440, 32, Ui.Fore);
        var s = new Switch { Checked = on, AccessibleName = t, Bounds = new Rectangle(S(500), S(8), S(46), S(32)) };
        s.CheckedChanged += delegate { set(s.Checked); }; c.Controls.Add(s);
    }

    // Bloquear el audio de un dispositivo emparejado: se desconecta y no vuelve a conectarse aunque lo prendas.
    void BtRow(BtDev d)
    {
        var c = NewCard(64);
        Lbl(c, "", 16, 16, 32, 32, d.Blocked ? Ui.Dim : Ui.Fore, 12f).Font = new Font("Segoe Fluent Icons", 12f);
        Lbl(c, d.Name, 56, 10, 420, 22, Ui.Fore);
        var sub = Lbl(c, d.Blocked ? L.T("Audio bloqueado: no se conecta aunque lo prendas", "Audio blocked: it won't connect even if you turn it on")
                                  : d.Connected ? L.T("Conectado", "Connected") : L.T("Emparejado", "Paired"), 56, 32, 420, 22, Ui.Dim, 9f);
        string name = L.T("Permitir audio de ", "Allow audio from ") + d.Name;
        var s = new Switch { Checked = !d.Blocked, AccessibleName = name, Bounds = new Rectangle(S(500), S(16), S(46), S(32)) };
        tips.SetToolTip(s, L.T("Desactivalo para que se desconecte y no vuelva a conectarse", "Turn it off so it disconnects and doesn't reconnect"));
        s.CheckedChanged += delegate
        {
            bool block = !s.Checked; s.Enabled = false;
            sub.Text = block ? L.T("Desconectando…", "Disconnecting…") : L.T("Permitiendo… puede tardar unos segundos", "Allowing… this can take a few seconds");
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = Bt.SetBlocked(d.Addr, block);
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        changed(); Build();
                        if (!ok) MessageBox.Show(this, L.T("Windows no permitió cambiar ", "Windows did not allow changing ") + d.Name + ".", "Alternar audio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    });
                }
                catch (InvalidOperationException) { } // la ventana se cerró mientras tanto
            });
        };
        c.Controls.Add(s);
    }

    void Row(int i)
    {
        var p = list[i]; var c = NewCard(64);
        var s = new Switch { Checked = p.Enabled, AccessibleName = L.T("Incluir ", "Include ") + p.Name, Bounds = new Rectangle(S(12), S(16), S(46), S(32)) };
        tips.SetToolTip(s, L.T("Incluir al alternar", "Include when switching")); s.CheckedChanged += delegate { p.Enabled = s.Checked; Commit(false); }; c.Controls.Add(s);
        if (p.Bluetooth) // siempre la runa: no hay ícono para elegir
        {
            var bl = Lbl(c, Ui.BtGlyph, 66, 15, 34, 34, Ui.Fore); bl.Font = new Font("Segoe Fluent Icons", 12f); bl.TextAlign = ContentAlignment.MiddleCenter;
            tips.SetToolTip(bl, "Bluetooth");
        }
        else Glyph(c, Ui.Glyph(p.Shown), L.T("Cambiar ícono", "Change icon"), 66, 15, delegate { p.Kind = (Kind)(((int)p.Shown + 1) % 4); Commit(true); });

        var box = new Panel { BackColor = Ui.Hover, Bounds = new Rectangle(S(108), S(8), S(340), S(28)) };
        var t = new TextBox { Text = p.Name, MaxLength = 40, BorderStyle = BorderStyle.None, BackColor = Ui.Hover, ForeColor = Ui.Fore, AccessibleName = L.T("Nombre de la salida", "Output name"), Font = Font, Width = S(324), Left = S(8) };
        t.Top = (box.Height - t.Height) / 2; box.Controls.Add(t); c.Controls.Add(box);
        Action save = delegate
        {
            string v = t.Text.Trim(); if (v == p.LastName) v = "";
            if (v != p.Custom) { p.Custom = v; Commit(false); }
            if (t.Text != p.Name) t.Text = p.Name; // vacío = vuelve al nombre de Windows
        };
        t.Leave += delegate { save(); };
        t.Enter += delegate { t.BeginInvoke((Action)t.SelectAll); };
        t.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) { save(); e.SuppressKeyPress = true; } };
        Lbl(c, p.Connected ? p.LastName + " · " + p.Adapter : L.T("Desconectada", "Disconnected"), 108, 38, 340, 20, Ui.Dim, 8.5f);

        Glyph(c, "", L.T("Subir", "Move up"), 466, 15, delegate { list.RemoveAt(i); list.Insert(i - 1, p); Commit(true); }).Enabled = i > 0;
        Glyph(c, "", L.T("Bajar", "Move down"), 506, 15, delegate { list.RemoveAt(i); list.Insert(i + 1, p); Commit(true); }).Enabled = i < list.Count - 1;
    }
    protected override void OnFormClosing(FormClosingEventArgs e) { ActiveControl = null; base.OnFormClosing(e); } // guarda el nombre que se esté editando
}
