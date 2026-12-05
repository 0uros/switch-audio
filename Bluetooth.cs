// Bluetooth: bloquea el audio de un dispositivo emparejado sin apagar el Bluetooth ni olvidar el dispositivo.
// Desactiva sus servicios de audio, como "Receptor de audio" en el panel clásico de Windows. No pide administrador.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32;

public class BtDev { public string Addr = "", Name = ""; public bool Connected, Blocked; }

public static class Bt
{
    [StructLayout(LayoutKind.Sequential)] struct SysTime { public ushort a, b, c, d, e, f, g, h; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Info
    {
        public int Size; public ulong Address; public uint Class;
        public int Connected, Remembered, Authenticated; public SysTime Seen, Used;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string Name;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Search { public int Size, Authenticated, Remembered, Unknown, Connected, Inquiry; public byte Timeout; public IntPtr Radio; }

    [DllImport("bthprops.cpl")] static extern IntPtr BluetoothFindFirstDevice(ref Search p, ref Info d);
    [DllImport("bthprops.cpl")] static extern bool BluetoothFindNextDevice(IntPtr h, ref Info d);
    [DllImport("bthprops.cpl")] static extern bool BluetoothFindDeviceClose(IntPtr h);
    [DllImport("bthprops.cpl")] static extern int BluetoothEnumerateInstalledServices(IntPtr radio, ref Info d, ref int n, [Out] Guid[] g);
    [DllImport("bthprops.cpl")] static extern int BluetoothSetServiceState(IntPtr radio, ref Info d, ref Guid g, int flags);

    // Receptor de audio (A2DP), manos libres y auriculares con micrófono.
    static readonly Guid Sink = new Guid("0000110b-0000-1000-8000-00805f9b34fb"), Hands = new Guid("0000111e-0000-1000-8000-00805f9b34fb");
    static readonly Guid[] AudioSvc = { Sink, Hands, new Guid("00001108-0000-1000-8000-00805f9b34fb") };
    const string Sub = @"Software\AlternarAudio", Value = "BluetoothBloqueados";

    static List<Info> Find()
    {
        var res = new List<Info>();
        var p = new Search { Authenticated = 1, Remembered = 1, Connected = 1 }; p.Size = Marshal.SizeOf(p);
        var d = new Info(); d.Size = Marshal.SizeOf(d);
        IntPtr h;
        try { h = BluetoothFindFirstDevice(ref p, ref d); } catch (DllNotFoundException) { return res; } catch (EntryPointNotFoundException) { return res; }
        if (h == IntPtr.Zero) return res; // sin Bluetooth o sin dispositivos emparejados
        do { res.Add(d); d = new Info(); d.Size = Marshal.SizeOf(d); } while (BluetoothFindNextDevice(h, ref d));
        BluetoothFindDeviceClose(h);
        return res;
    }
    static List<Guid> Installed(Info d)
    {
        int n = 64; var g = new Guid[64];
        if (BluetoothEnumerateInstalledServices(IntPtr.Zero, ref d, ref n, g) != 0) return new List<Guid>();
        var l = new List<Guid>(g); l.RemoveRange(Math.Min(n, l.Count), l.Count - Math.Min(n, l.Count)); return l;
    }
    static bool IsAudio(Guid g) { return Array.IndexOf(AudioSvc, g) >= 0; }
    static string Addr(Info d) { return d.Address.ToString("X12"); }

    // Servicios que la app desactivó, para volver a activar exactamente esos.
    static Dictionary<string, List<Guid>> Saved()
    {
        var res = new Dictionary<string, List<Guid>>();
        var a = Registry.GetValue(@"HKEY_CURRENT_USER\" + Sub, Value, null) as string[];
        if (a != null) foreach (var l in a)
            {
                var p = l.Split('\t'); if (p.Length != 2 || p[0].Length != 12) continue;
                var g = new List<Guid>(); Guid x;
                foreach (var s in p[1].Split(';')) if (Guid.TryParse(s, out x) && IsAudio(x)) g.Add(x);
                res[p[0]] = g;
            }
        return res;
    }
    static void Save(Dictionary<string, List<Guid>> d)
    {
        var l = new List<string>();
        foreach (var kv in d) l.Add(kv.Key + "\t" + string.Join(";", kv.Value.ConvertAll(g => g.ToString()).ToArray()));
        using (var r = Registry.CurrentUser.CreateSubKey(Sub)) r.SetValue(Value, l.ToArray(), RegistryValueKind.MultiString);
    }

    // Dispositivos emparejados de audio (o bloqueados por la app).
    public static List<BtDev> Audio()
    {
        var res = new List<BtDev>(); var saved = Saved();
        foreach (var d in Find())
        {
            string a = Addr(d); bool has = Installed(d).Exists(IsAudio);
            bool audioClass = ((d.Class >> 8) & 0x1F) == 4;
            if (!has && !saved.ContainsKey(a) && !audioClass) continue;
            res.Add(new BtDev { Addr = a, Name = d.Name, Connected = has && d.Connected != 0, Blocked = !has });
        }
        return res;
    }

    // Tarda unos segundos: Windows instala o quita el controlador. Llamarla fuera del hilo de la ventana.
    public static bool SetBlocked(string addr, bool block)
    {
        var dev = Find().Find(x => Addr(x) == addr);
        if (dev.Size == 0) return false;
        var saved = Saved(); bool ok = true;
        if (block)
        {
            var off = Installed(dev).FindAll(IsAudio);
            List<Guid> before; if (saved.TryGetValue(addr, out before)) foreach (var g in before) if (!off.Contains(g)) off.Add(g);
            foreach (var g in off) { Guid x = g; if (Installed(dev).Contains(g)) ok &= BluetoothSetServiceState(IntPtr.Zero, ref dev, ref x, 0) == 0; }
            saved[addr] = off; Save(saved);
        }
        else
        {
            List<Guid> on; if (!saved.TryGetValue(addr, out on) || on.Count == 0) on = new List<Guid> { Sink, Hands };
            int good = 0;
            foreach (var g in on) { Guid x = g; if (BluetoothSetServiceState(IntPtr.Zero, ref dev, ref x, 1) == 0) good++; }
            ok = good > 0; if (ok) { saved.Remove(addr); Save(saved); }
        }
        return ok;
    }
}
