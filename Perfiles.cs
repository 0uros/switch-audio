// Preferencias: perfiles de salida, rotación y atajo. Se guardan en HKCU\Software\AlternarAudio.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

public enum Kind { Auto = -1, Speakers = 0, Headphones = 1, Headset = 2, Monitor = 3 }

// Id: el de Windows. Key: estable para Bluetooth ("BT:dirección:tipo"), porque Windows cambia el Id al volver a conectar el audio.
public class Dev
{
    public string Id = "", Name = "", Adapter = "", Key = ""; public Kind Kind = Kind.Speakers;
    public string Stable { get { return Key != "" ? Key : Id; } }
}

public class Profile
{
    public string Id = "", Custom = "", LastName = "";  // Custom vacío = usar el nombre de Windows
    public Kind Kind = Kind.Auto;                       // Auto = deducirlo del ícono de Windows
    public bool Enabled;
    public string Adapter = "", Endpoint = ""; public bool Connected; public Kind RealKind = Kind.Speakers; // no se guardan
    public string Name { get { return Custom != "" ? Custom : LastName; } }
    public bool Bluetooth { get { return Id.StartsWith("BT:"); } }
    public Kind Shown { get { return Kind == Kind.Auto ? RealKind : Kind; } }

    static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\0', ' ').Trim(); }
    public string Save() { return string.Join("\t", Enabled ? "1" : "0", ((int)Kind).ToString(), Clean(Id), Clean(Custom), Clean(LastName)); }
    public static Profile Load(string line)
    {
        var p = (line ?? "").Split('\t'); int k;
        if (p.Length != 5 || p[2] == "") return null;
        if (!int.TryParse(p[1], out k) || k < -1 || k > 3) k = -1;
        return new Profile { Enabled = p[0] == "1", Kind = (Kind)k, Id = p[2], Custom = p[3], LastName = p[4] };
    }
}

public static class Rotation
{
    // Guardados primero, en su orden; después, las salidas nuevas. Sin nada guardado, todas entran en la rotación.
    public static List<Profile> Merge(List<Profile> saved, List<Dev> active)
    {
        var res = new List<Profile>();
        foreach (var s in saved)
        {
            var d = active.Find(x => x.Stable == s.Id) ?? active.Find(x => x.Id == s.Id); // por Id: guardado antes de usar la clave estable
            if (d != null && res.Exists(x => x.Endpoint == d.Id)) d = null;
            if (d != null) s.Id = d.Stable;
            if (res.Exists(x => x.Id == s.Id)) continue;
            Attach(s, d); res.Add(s);
        }
        foreach (var d in active)
        {
            if (res.Exists(x => x.Endpoint == d.Id)) continue;
            // Bluetooth guardado con un Id viejo de Windows: lo adopta por el nombre para no perder su configuración.
            var old = d.Key == "" ? null : res.Find(x => !x.Connected && x.Id.StartsWith("{") && x.LastName == d.Name);
            if (old != null) { old.Id = d.Stable; Attach(old, d); continue; }
            var p = new Profile { Id = d.Stable, Enabled = saved.Count == 0 }; Attach(p, d); res.Add(p);
        }
        return res;
    }
    static void Attach(Profile s, Dev d)
    {
        s.Connected = d != null;
        if (d != null) { s.LastName = d.Name; s.Adapter = d.Adapter; s.RealKind = d.Kind; s.Endpoint = d.Id; }
    }
    // Siguiente salida conectada y habilitada. Si la actual no está en la rotación, va a la primera.
    public static Profile Next(List<Profile> all, string current)
    {
        var list = all.FindAll(x => x.Enabled && x.Connected);
        if (list.Count == 0) return null;
        return list[(list.FindIndex(x => x.Endpoint == current) + 1) % list.Count];
    }
}

public static class Hotkey
{
    public const int Alt = 1, Ctrl = 2, Shift = 4;
    [DllImport("user32.dll")] static extern int MapVirtualKey(int c, int t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetKeyNameText(int l, StringBuilder s, int n);

    public static bool IsModifier(int vk) { return vk == 16 || vk == 17 || vk == 18 || (vk >= 0xA0 && vk <= 0xA5) || vk == 91 || vk == 92; }
    static bool IsF(int vk) { return vk >= 0x70 && vk <= 0x87; }
    // Devuelve null si sirve, o el motivo por el que no.
    public static string Problem(int mods, int vk)
    {
        if (vk >= 0x7C && vk <= 0x87) return null; // F13–F24 no suelen tener otro uso
        bool main = (mods & (Alt | Ctrl)) != 0;
        if (IsF(vk))
        {
            if (!main) return L.T("Agregá Ctrl o Alt.", "Add Ctrl or Alt.");
            if (vk == 0x73 && (mods & Alt) != 0) return L.T("Windows usa Alt + F4 para cerrar ventanas.", "Windows uses Alt + F4 to close windows.");
            return null;
        }
        int n = (mods & 1) + ((mods >> 1) & 1) + ((mods >> 2) & 1);
        if (!main || n < 2) return L.T("Usá al menos dos de Ctrl, Alt y Mayús.", "Use at least two of Ctrl, Alt and Shift.");
        if (vk == 0x09 || vk == 0x1B || vk == 0x2E && mods == (Ctrl | Alt)) return L.T("Windows reserva esa combinación.", "Windows reserves that combination.");
        return null;
    }
    // Ctrl+Alt equivale a AltGr: en teclados en español escribe símbolos como @ o #.
    public static bool AltGr(int mods, int vk) { return (mods & (Ctrl | Alt)) == (Ctrl | Alt) && (mods & Shift) == 0 && !IsF(vk); }
    public static string Text(int mods, int vk)
    {
        if (vk == 0) return L.T("Sin atajo", "No shortcut");
        string s = ((mods & Ctrl) != 0 ? "Ctrl + " : "") + ((mods & Alt) != 0 ? "Alt + " : "") + ((mods & Shift) != 0 ? L.T("Mayús + ", "Shift + ") : "");
        if (IsF(vk)) return s + "F" + (vk - 0x6F);
        if (vk >= 0x30 && vk <= 0x39 || vk >= 0x41 && vk <= 0x5A) return s + (char)vk;
        int scan = MapVirtualKey(vk, 0) << 16;
        if (vk >= 0x21 && vk <= 0x2E || vk == 0x6F) scan |= 1 << 24; // teclas extendidas (flechas, Inicio, Supr...)
        var b = new StringBuilder(64);
        return s + (GetKeyNameText(scan, b, 64) > 0 ? b.ToString() : ((Keys)vk).ToString());
    }
}

// Textos: español si Windows está en español; si no, inglés. El valor "Idioma" (es/en) del registro lo fuerza.
public static class L
{
    static readonly bool es = Pick();
    static bool Pick()
    {
        string v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\AlternarAudio", "Idioma", null) as string;
        if (v == "es" || v == "en") return v == "es";
        return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";
    }
    public static string T(string spanish, string english) { return es ? spanish : english; }
}

static class Config
{
    const string Sub = @"Software\AlternarAudio", RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static object Get(string n, object def) { return Registry.GetValue(@"HKEY_CURRENT_USER\" + Sub, n, def) ?? def; }
    static int Int(string n, int def) { object o = Get(n, def); return o is int ? (int)o : def; }
    static void Put(string n, object v, RegistryValueKind k) { using (var r = Registry.CurrentUser.CreateSubKey(Sub)) r.SetValue(n, v, k); }

    public static bool TaskOn { get { return Int("BarraDeTareas", 1) != 0; } set { Put("BarraDeTareas", value ? 1 : 0, RegistryValueKind.DWord); } }
    public static int HotMods { get { return Int("AtajoModificadores", Hotkey.Ctrl | Hotkey.Alt); } }
    public static int HotVk { get { return Int("AtajoTecla", 0x7A); } } // F11
    public static void SetHot(int mods, int vk) { Put("AtajoModificadores", mods, RegistryValueKind.DWord); Put("AtajoTecla", vk, RegistryValueKind.DWord); }

    public static List<Profile> Profiles()
    {
        var res = new List<Profile>(); var a = Get("Perfiles", null) as string[];
        if (a != null) foreach (var l in a) { var p = Profile.Load(l); if (p != null) res.Add(p); }
        return Rotation.Merge(res, Audio.Active());
    }
    public static void Save(List<Profile> l) { Put("Perfiles", l.ConvertAll(x => x.Save()).ToArray(), RegistryValueKind.MultiString); }

    public static bool AutoOn
    {
        get { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("AlternarAudio") != null; }
        set { using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) { if (value) k.SetValue("AlternarAudio", "\"" + Application.ExecutablePath + "\""); else k.DeleteValue("AlternarAudio", false); } }
    }
}
