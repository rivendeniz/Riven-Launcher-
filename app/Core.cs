// Ortak durum, yapilandirma, gunluk, ag ve yerel cekirdek (C++) baglantisi.
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;

namespace Riven;

public class ApiError : Exception { public int Code; public ApiError(string m, int code = 400) : base(m) { Code = code; } }

// ----- Yerel cekirdek (riven_core.dll / libriven_core.so) + yonetilen yedek
// DLL derlenmemisse tum islemler C# tarafindan yapilir; boylece launcher yine calisir.
public static class Native
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void LineCb([MarshalAs(UnmanagedType.LPUTF8Str)] string line);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_sha1_file([MarshalAs(UnmanagedType.LPUTF8Str)] string p, byte[] o, int cap);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_offline_uuid([MarshalAs(UnmanagedType.LPUTF8Str)] string n, byte[] o, int cap);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_skin_to_64(byte[] i, int n, byte[] o, int cap);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_skin_is_slim(byte[] i, int n);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_png_size(byte[] i, int n, out int w, out int h);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern long riven_dir_size([MarshalAs(UnmanagedType.LPUTF8Str)] string p);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_run(IntPtr[] argv, [MarshalAs(UnmanagedType.LPUTF8Str)] string cwd, LineCb cb, long[] pid);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern void riven_kill(long pid);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_version();

    static readonly bool Has;
    static Native()
    {
        try { Has = riven_version() >= 1; }
        catch { Has = false; }   // DLL yok ya da bağımlılığı (ör. zlib) eksik
    }
    public static bool CoreReady => Has;

    static string Str(Func<byte[], int> f) { var b = new byte[128]; int n = f(b); return n < 0 ? null : Encoding.UTF8.GetString(b, 0, Math.Min(n, 127)); }
    public static long DirSize(string p) => Has ? riven_dir_size(p) : Mng.DirSize(p);
    public static string Sha1File(string p)
    {
        string r = null;
        if (Has) { try { r = Str(b => riven_sha1_file(p, b, b.Length)); } catch { r = null; } }
        // Yerel çekirdek dosyayı açamazsa (ör. Türkçe karakterli kullanıcı yolu) yönetilen SHA-1 kullanılır.
        return string.IsNullOrEmpty(r) || r.Length != 40 ? Mng.Sha1File(p) : r;
    }
    public static string OfflineUuid(string name) => Has ? Str(b => riven_offline_uuid(name, b, b.Length)) : Mng.OfflineUuid(name);
    public static bool PngSize(byte[] d, out int w, out int h)
    {
        if (Has) return riven_png_size(d, d.Length, out w, out h) == 1;
        return Png.TrySize(d, out w, out h);
    }
    public static bool IsSlim(byte[] d) => Has ? riven_skin_is_slim(d, d.Length) == 1 : Png.IsSlim(d);
    public static byte[] SkinTo64(byte[] d)
    {
        if (!Has) return Png.To64(d);
        var o = new byte[32768]; int n = riven_skin_to_64(d, d.Length, o, o.Length);
        if (n < 0 && -n > o.Length) { o = new byte[-n]; n = riven_skin_to_64(d, d.Length, o, o.Length); }
        if (n <= 0) return null; Array.Resize(ref o, n); return o;
    }
    // Sureci calistirir, satirlari cb'ye verir, cikis kodunu dondurur. pidSet: surec baslayinca pid bildirilir.
    public static int Run(IList<string> argv, string cwd, Action<string> line, Action<long> pidSet = null)
    {
        if (!Has) return Mng.Run(argv, cwd, line, pidSet);
        var ptrs = new IntPtr[argv.Count + 1];
        for (int i = 0; i < argv.Count; i++) ptrs[i] = Marshal.StringToCoTaskMemUTF8(argv[i]);
        LineCb cb = s => line?.Invoke(s);
        var box = new long[1];
        try
        {
            if (pidSet != null) Task.Run(async () => { for (int i = 0; i < 100 && Volatile.Read(ref box[0]) == 0; i++) await Task.Delay(50); if (box[0] != 0) pidSet(box[0]); });
            int rc = riven_run(ptrs, cwd, cb, box); GC.KeepAlive(cb); return rc;
        }
        finally { foreach (var p in ptrs) if (p != IntPtr.Zero) Marshal.FreeCoTaskMem(p); }
    }
    public static void Kill(long pid)
    {
        if (Has) riven_kill(pid); else Mng.Kill(pid);
    }
}

// ----- yonetilen yedek (DLL yokken)
static class Mng
{
    public static long DirSize(string p)
    {
        try
        {
            long t = 0;
            foreach (var f in new DirectoryInfo(p).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = 0 }))
            { try { t += f.Length; } catch { } }
            return t;
        }
        catch { return 0; }
    }
    public static string Sha1File(string p)
    {
        try { using var fs = File.OpenRead(p); using var h = SHA1.Create(); return Convert.ToHexString(h.ComputeHash(fs)).ToLowerInvariant(); }
        catch { return null; }
    }
    public static string OfflineUuid(string name)
    {
        var d = MD5.HashData(Encoding.UTF8.GetBytes("OfflinePlayer:" + name));
        d[6] = (byte)((d[6] & 0x0f) | 0x30); d[8] = (byte)((d[8] & 0x3f) | 0x80);
        var s = Convert.ToHexString(d).ToLowerInvariant();
        return $"{s[..8]}-{s[8..12]}-{s[12..16]}-{s[16..20]}-{s[20..]}";
    }
    public static int Run(IList<string> argv, string cwd, Action<string> line, Action<long> pidSet)
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo(argv[0])
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = cwd,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
            };
            for (int i = 1; i < argv.Count; i++) psi.ArgumentList.Add(argv[i]);
            using var p = System.Diagnostics.Process.Start(psi); if (p == null) return -1;
            pidSet?.Invoke(p.Id);
            void Pump(StreamReader r) { string l; while ((l = r.ReadLine()) != null) line?.Invoke(l); }
            var t1 = Task.Run(() => Pump(p.StandardOutput)); var t2 = Task.Run(() => Pump(p.StandardError));
            p.WaitForExit(); Task.WaitAll(t1, t2); return p.ExitCode;
        }
        catch (Exception e) { line?.Invoke("Süreç başlatılamadı: " + e.Message); return -1; }
    }
    public static void Kill(long pid) { try { System.Diagnostics.Process.GetProcessById((int)pid).Kill(); } catch { } }
}

// ----- PNG çoz/uret (skin işlemleri için, yalnızca 8-bit RGBA yolu)
static class Png
{
    public sealed class Img { public int W, H; public byte[] Px; }
    static readonly uint[] CrcT = BuildCrc();
    static uint[] BuildCrc() { var t = new uint[256]; for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; t[n] = c; } return t; }
    static uint Crc(byte[] d, int o, int n) { uint c = 0xFFFFFFFF; for (int i = 0; i < n; i++) c = CrcT[(c ^ d[o + i]) & 0xFF] ^ (c >> 8); return c ^ 0xFFFFFFFF; }
    static int Be32(byte[] d, int o) => (d[o] << 24) | (d[o + 1] << 16) | (d[o + 2] << 8) | d[o + 3];
    static bool Sig(byte[] d) => d != null && d.Length >= 33 && d[0] == 0x89 && d[1] == (byte)'P' && d[2] == (byte)'N' && d[3] == (byte)'G';

    public static bool TrySize(byte[] d, out int w, out int h)
    {
        w = h = 0; if (!Sig(d)) return false;
        int p = 8;
        while (p + 12 <= d.Length)
        {
            int len = Be32(d, p); if (len < 0 || p + 12 + len > d.Length) return false;
            if (d[p + 4] == (byte)'I' && d[p + 5] == (byte)'H' && d[p + 6] == (byte)'D' && d[p + 7] == (byte)'R')
            { w = Be32(d, p + 8); h = Be32(d, p + 12); return w > 0 && h > 0 && w <= 4096 && h <= 4096; }
            p += 12 + len;
        }
        return false;
    }

    public static Img Decode(byte[] d)
    {
        if (!Sig(d)) return null;
        int p = 8, w = 0, h = 0, bd = 0, ct = 0, il = 0; byte[] plte = null, trns = null;
        var idat = new MemoryStream();
        while (p + 12 <= d.Length)
        {
            int len = Be32(d, p); if (len < 0 || p + 12 + len > d.Length) return null;
            string type = Encoding.ASCII.GetString(d, p + 4, 4); int b = p + 8;
            if (type == "IHDR") { w = Be32(d, b); h = Be32(d, b + 4); bd = d[b + 8]; ct = d[b + 9]; il = d[b + 12]; }
            else if (type == "PLTE") { plte = new byte[len]; Array.Copy(d, b, plte, 0, len); }
            else if (type == "tRNS") { trns = new byte[len]; Array.Copy(d, b, trns, 0, len); }
            else if (type == "IDAT") idat.Write(d, b, len);
            else if (type == "IEND") break;
            p += 12 + len;
        }
        if (il != 0 || bd != 8 || w <= 0 || h <= 0 || w > 4096 || h > 4096) return null;
        int ch = ct switch { 6 => 4, 2 => 3, 0 => 1, 4 => 2, 3 => 1, _ => 0 }; if (ch == 0) return null;
        int stride = w * ch, raw = (stride + 1) * h; var z = new byte[raw];
        try
        {
            idat.Position = 0; using var zs = new System.IO.Compression.ZLibStream(idat, System.IO.Compression.CompressionMode.Decompress);
            int off = 0, n; while (off < raw && (n = zs.Read(z, off, raw - off)) > 0) off += n;
            if (off != raw) return null;
        }
        catch { return null; }
        var rawPx = new byte[stride * h];
        for (int y = 0; y < h; y++)
        {
            int f = z[y * (stride + 1)], ro = y * (stride + 1) + 1, co = y * stride, uo = y > 0 ? co - stride : -1;
            for (int x = 0; x < stride; x++)
            {
                int a = x >= ch ? rawPx[co + x - ch] : 0, up = uo >= 0 ? rawPx[uo + x] : 0, cc = (uo >= 0 && x >= ch) ? rawPx[uo + x - ch] : 0, v = z[ro + x];
                switch (f)
                {
                    case 1: v += a; break;
                    case 2: v += up; break;
                    case 3: v += (a + up) >> 1; break;
                    case 4: { int pp = a + up - cc, pa = Math.Abs(pp - a), pb = Math.Abs(pp - up), pc = Math.Abs(pp - cc); v += (pa <= pb && pa <= pc) ? a : (pb <= pc ? up : cc); break; }
                }
                rawPx[co + x] = (byte)v;
            }
        }
        var px = new byte[w * h * 4];
        for (int i = 0; i < w * h; i++)
        {
            int s = i * ch, q = i * 4;
            switch (ct)
            {
                case 6: Array.Copy(rawPx, s, px, q, 4); break;
                case 2: px[q] = rawPx[s]; px[q + 1] = rawPx[s + 1]; px[q + 2] = rawPx[s + 2]; px[q + 3] = 255; break;
                case 0: px[q] = px[q + 1] = px[q + 2] = rawPx[s]; px[q + 3] = 255; break;
                case 4: px[q] = px[q + 1] = px[q + 2] = rawPx[s]; px[q + 3] = rawPx[s + 1]; break;
                case 3:
                    { int k = rawPx[s]; if (plte != null && k * 3 + 2 < plte.Length) { px[q] = plte[k * 3]; px[q + 1] = plte[k * 3 + 1]; px[q + 2] = plte[k * 3 + 2]; } px[q + 3] = (trns != null && k < trns.Length) ? trns[k] : (byte)255; break; }
            }
        }
        return new Img { W = w, H = h, Px = px };
    }

    public static byte[] Encode(Img im)
    {
        using var o = new MemoryStream();
        o.Write(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 0x1a, 10 });
        var hd = new byte[13]; Put32(hd, 0, im.W); Put32(hd, 4, im.H); hd[8] = 8; hd[9] = 6;
        Chunk(o, "IHDR", hd);
        using (var ms = new MemoryStream())
        {
            using (var z = new System.IO.Compression.ZLibStream(ms, System.IO.Compression.CompressionLevel.Optimal, true))
            {
                var row = new byte[1 + im.W * 4];
                for (int y = 0; y < im.H; y++) { row[0] = 0; Array.Copy(im.Px, y * im.W * 4, row, 1, im.W * 4); z.Write(row, 0, row.Length); }
            }
            Chunk(o, "IDAT", ms.ToArray());
        }
        Chunk(o, "IEND", Array.Empty<byte>());
        return o.ToArray();
    }
    static void Put32(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
    static void Chunk(Stream o, string type, byte[] data)
    {
        var len = new byte[4]; Put32(len, 0, data.Length); o.Write(len);
        var tb = Encoding.ASCII.GetBytes(type); o.Write(tb); o.Write(data);
        var buf = new byte[tb.Length + data.Length]; Buffer.BlockCopy(tb, 0, buf, 0, tb.Length); Buffer.BlockCopy(data, 0, buf, tb.Length, data.Length);
        var cb = new byte[4]; Put32(cb, 0, (int)Crc(buf, 0, buf.Length)); o.Write(cb);
    }

    public static bool IsSlim(byte[] d)
    {
        var im = Decode(d);
        return im != null && im.W == 64 && im.H == 64 && im.Px[(20 * 64 + 54) * 4 + 3] == 0 && im.Px[(30 * 64 + 54) * 4 + 3] == 0;
    }

    public static byte[] To64(byte[] d)
    {
        var im = Decode(d); if (im == null || im.W != 64 || (im.H != 64 && im.H != 32)) return null;
        if (im.H == 64) return d;
        var r = new Img { W = 64, H = 64, Px = new byte[64 * 64 * 4] }; Buffer.BlockCopy(im.Px, 0, r.Px, 0, im.Px.Length);
        void Mir(int sx, int sy, int w, int h, int dx, int dy)
        { for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) Buffer.BlockCopy(r.Px, ((sy + y) * 64 + sx + (w - 1 - x)) * 4, r.Px, ((dy + y) * 64 + dx + x) * 4, 4); }
        void Limb(int ox, int oy, int dx, int dy)
        {
            Mir(ox + 4, oy, 4, 4, dx + 4, dy); Mir(ox + 8, oy, 4, 4, dx + 8, dy);
            Mir(ox, oy + 4, 4, 12, dx + 8, dy + 4); Mir(ox + 4, oy + 4, 4, 12, dx + 4, dy + 4);
            Mir(ox + 8, oy + 4, 4, 12, dx, dy + 4); Mir(ox + 12, oy + 4, 4, 12, dx + 12, dy + 4);
        }
        Limb(0, 16, 16, 48); Limb(40, 16, 32, 48);
        return Encode(r);
    }
}

public static class App
{
    public const string Name = "Riven Launcher", DefaultVersion = "1.21.11";
    public static readonly string Version = typeof(App).Assembly.GetName().Version?.ToString(3) ?? "2.4.9";
    public static readonly string Ua = $"RivenLauncher/{Version} (kisisel kullanim)";
    public const string UpdateRepo = "rivendeniz/Riven-Launcher-";
    public static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".riven");
    public static readonly string InstancesDir = Path.Combine(Home, "instances"), ConfigFile = Path.Combine(Home, "config.json"), InstancesFile = Path.Combine(Home, "instances.json");
    public static readonly string Base = AppContext.BaseDirectory, WebDir = Path.Combine(Base, "web");
    public static readonly string Shared = OperatingSystem.IsWindows()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".minecraft");
    public static readonly string[] IconKeys = { "diamond", "star", "heart", "sword", "shield", "skull", "potion", "chest", "bolt", "compass", "pickaxe", "anvil" };
    public static readonly string[] JvmFast = { "-XX:+UseG1GC", "-XX:+UnlockExperimentalVMOptions", "-XX:G1NewSizePercent=20", "-XX:G1ReservePercent=20",
        "-XX:MaxGCPauseMillis=50", "-XX:G1HeapRegionSize=16M", "-XX:+DisableExplicitGC", "-XX:+ParallelRefProcEnabled", "-Xshare:auto" };
    public static readonly (string Key, string Dir, string[] Ext)[] CTypes = {
        ("mods", "mods", new[] { ".jar" }), ("resourcepacks", "resourcepacks", new[] { ".zip" }), ("shaders", "shaderpacks", new[] { ".zip" }) };
    public const string RivenModPrefix = "riventag-";

    public static readonly object DataLock = new();
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
    };
    public static JsonObject Cfg = new();
    public static string Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)).Replace('+', '-').Replace('/', '_');
    public static int Port;
    public static DateTime Ping = DateTime.UtcNow; public static DateTime? Bye;
    public static readonly DateTime Started = DateTime.UtcNow;

    // ilerleme + gunluk
    public static string Status = "Hazır"; public static double ProgValue, ProgMax = 1; public static string Preparing;
    public static readonly Dictionary<string, long> Running = new(); public static readonly Dictionary<string, DateTime> RunStarted = new();
    static readonly List<(int i, string t)> logs = new(); static int logIdx; static readonly object logLock = new();
    public static void Log(string t) { lock (logLock) { logs.Add((++logIdx, t.TrimEnd('\n'))); if (logs.Count > 3000) logs.RemoveAt(0); } }
    public static (JsonArray, int) LogsSince(int since)
    {
        lock (logLock) { var a = new JsonArray(); foreach (var l in logs.Where(x => x.i > since).TakeLast(400)) a.Add(new JsonObject { ["i"] = l.i, ["t"] = l.t }); return (a, logIdx); }
    }

    // json yardimcilari
    public static JsonNode ReadJson(string path, JsonNode def)
    { try { return JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8)) ?? def; } catch { return def; } }
    public static void WriteJson(string path, JsonNode d)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)); var tmp = path + ".tmp";
        File.WriteAllText(tmp, d.ToJsonString(JsonOptions), new UTF8Encoding(false));
        File.Move(tmp, path, true);
    }
    public static void SaveCfg() { lock (DataLock) WriteJson(ConfigFile, Cfg); }
    public static string CfgStr(string k, string d = "") => Cfg[k] is JsonValue v && v.TryGetValue(out string s) ? s : d;
    public static JsonArray LoadInstances() => ReadJson(InstancesFile, new JsonArray()) as JsonArray ?? new JsonArray();
    public static JsonObject GetInstance(string id) =>
        LoadInstances().OfType<JsonObject>().FirstOrDefault(i => (string)i["id"] == id) ?? throw new ApiError("Instance bulunamadı.", 404);
    public static string InstanceDir(JsonObject i) => Path.Combine(InstancesDir, (string)i["id"]);
    public static string ContentDir(JsonObject i, string ctype)
    { var c = CTypes.FirstOrDefault(x => x.Key == ctype); if (c.Key == null) throw new ApiError("Geçersiz içerik türü."); return Path.Combine(InstanceDir(i), c.Dir); }

    public static string ValidId(string v) => v != null && Regex.IsMatch(v, "^[a-f0-9]{10}$") ? v : throw new ApiError("Geçersiz instance.", 404);
    public static string CleanText(JsonNode v, int max, string field)
    { var s = ((string)v ?? "").Trim(); if (s.Length == 0 || s.Length > max) throw new ApiError($"{field} 1-{max} karakter olmalı."); return s; }
    public static int[] VerTuple(string v) { var n = Regex.Matches(v ?? "", @"\d+").Select(m => int.Parse(m.Value)).Take(4).ToArray(); return n.Length == 0 ? new[] { 0 } : n; }
    public static int CmpVer(string a, string b)
    { var x = VerTuple(a); var y = VerTuple(b); for (int i = 0; i < Math.Max(x.Length, y.Length); i++) { int c = (i < x.Length ? x[i] : 0).CompareTo(i < y.Length ? y[i] : 0); if (c != 0) return c; } return 0; }
    public static bool PlainRelease(string v) => Regex.IsMatch(v ?? "", @"^\d+(\.\d+)*$") && CmpVer(v, "1.8") >= 0;
    public static bool McSupportsFabric(string mc) => CmpVer(mc, "1.14") >= 0;
    public static bool McSupportsOptifine(string mc) => CmpVer(mc, "1.8") >= 0 && CmpVer(mc, "1.14") < 0;
    public static string DefaultLoader(string mc) => McSupportsFabric(mc) ? "fabric" : "optifine";

    public static void OpenPath(string p)
    {
        try { var psi = OperatingSystem.IsWindows() ? new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{p}\"") : new System.Diagnostics.ProcessStartInfo("xdg-open", $"\"{p}\"");
            psi.UseShellExecute = false; System.Diagnostics.Process.Start(psi); } catch (Exception e) { Log($"Klasör açılamadı: {e.Message}"); }
    }
    public static void OpenUrl(string u)
    {
        if (!Regex.IsMatch(u ?? "", "^https://")) throw new ApiError("Yalnızca https bağlantıları açılır.");
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u) { UseShellExecute = true }); } catch { }
    }
}

// ----- Ag: HttpClient + DNS-over-HTTPS yedegi (sistem DNS'i cozemezse)
public static class Net
{
    static readonly HttpClient http = Make();
    static HttpClient Make()
    {
        var h = new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All, ConnectTimeout = TimeSpan.FromSeconds(15),
            ConnectCallback = async (ctx, ct) =>
            {
                var host = ctx.DnsEndPoint.Host; IPAddress[] ips;
                try { ips = await Dns.GetHostAddressesAsync(host, ct); } catch (SocketException) { ips = await Doh(host, ct); App.Log($"DNS çözülemedi, DoH kullanıldı: {host}"); }
                var s = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try { await s.ConnectAsync(ips.OrderBy(a => a.AddressFamily != AddressFamily.InterNetwork).ToArray(), ctx.DnsEndPoint.Port, ct); return new NetworkStream(s, true); }
                catch { s.Dispose(); throw; }
            } };
        var c = new HttpClient(h) { Timeout = TimeSpan.FromMinutes(10) }; c.DefaultRequestHeaders.UserAgent.ParseAdd(App.Ua); return c;
    }
    static async Task<IPAddress[]> Doh(string host, CancellationToken ct)
    {
        using var m = new HttpRequestMessage(HttpMethod.Get, $"https://1.1.1.1/dns-query?name={Uri.EscapeDataString(host)}&type=A"); m.Headers.Accept.ParseAdd("application/dns-json");
        using var c = new HttpClient { Timeout = TimeSpan.FromSeconds(8) }; var j = JsonNode.Parse(await (await c.SendAsync(m, ct)).Content.ReadAsStringAsync(ct));
        var r = (j["Answer"] as JsonArray)?.Where(a => (int)a["type"] == 1).Select(a => IPAddress.Parse((string)a["data"])).ToArray();
        if (r == null || r.Length == 0) throw new SocketException(); return r;
    }
    public static string Explain(Exception e) => e switch
    {
        TaskCanceledException => "Bağlantı zaman aşımına uğradı (güvenlik duvarı, VPN veya servis sağlayıcı engeli olabilir)",
        HttpRequestException { InnerException: System.Security.Authentication.AuthenticationException } => "Güvenlik sertifikası doğrulanamadı (antivirüs HTTPS taraması olabilir)",
        HttpRequestException { InnerException: SocketException s } when s.SocketErrorCode == SocketError.HostNotFound => "Alan adı çözülemedi (DNS). DNS'i 1.1.1.1 veya 8.8.8.8 yapmayı dene",
        _ => "Bağlantı kurulamadı: " + e.Message
    };
    public static async Task<HttpResponseMessage> Send(HttpRequestMessage m, bool ok = true)
    {
        HttpResponseMessage r = null; Exception last = null;
        for (int t = 0; t < 2; t++) { try { r = await http.SendAsync(m.Clone(), HttpCompletionOption.ResponseHeadersRead); break; } catch (Exception e) { last = e; await Task.Delay(500); } }
        if (r == null) throw new ApiError(Explain(last), 502);
        if (ok && !r.IsSuccessStatusCode) { var c = (int)r.StatusCode; r.Dispose(); throw new HttpRequestException($"HTTP {c}", null, r.StatusCode); }
        return r;
    }
    static HttpRequestMessage Clone(this HttpRequestMessage m)
    {
        var n = new HttpRequestMessage(m.Method, m.RequestUri) { Content = m.Content }; foreach (var h in m.Headers) n.Headers.TryAddWithoutValidation(h.Key, h.Value); return n;
    }
    public static HttpRequestMessage Req(string url, HttpMethod method = null, HttpContent body = null, params (string, string)[] hdr)
    { var m = new HttpRequestMessage(method ?? HttpMethod.Get, url) { Content = body }; foreach (var (k, v) in hdr) m.Headers.TryAddWithoutValidation(k, v); return m; }
    public static JsonNode Json(string url, params (string, string)[] hdr) => JsonAsync(url, hdr).GetAwaiter().GetResult();
    public static async Task<JsonNode> JsonAsync(string url, params (string, string)[] hdr)
    { using var r = await Send(Req(url, null, null, hdr)); return JsonNode.Parse(await r.Content.ReadAsStringAsync()); }
    public static JsonNode PostJson(string url, JsonNode body, params (string, string)[] hdr)
    {
        using var r = Send(Req(url, HttpMethod.Post, new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"), hdr)).GetAwaiter().GetResult();
        return JsonNode.Parse(r.Content.ReadAsStringAsync().GetAwaiter().GetResult());
    }
    public static byte[] Bytes(string url, long max = 300L * 1024 * 1024)
    {
        using var r = Send(Req(url)).GetAwaiter().GetResult();
        if (r.Content.Headers.ContentLength > max) throw new ApiError("Dosya çok büyük.");
        return r.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
    }
    // Dosyaya indir; sha1/sha512 verilirse dogrular (SHA-1 yerel cekirdekle). Hatada dosya silinir.
    public static async Task Download(string url, string dest, string sha1 = null, string sha512 = null, Action<long> onBytes = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dest)); var tmp = dest + ".part";
        try
        {
            using (var r = await Send(Req(url))) { await using var s = await r.Content.ReadAsStreamAsync(); await using var f = File.Create(tmp);
                var buf = new byte[81920]; int n; while ((n = await s.ReadAsync(buf)) > 0) { await f.WriteAsync(buf.AsMemory(0, n)); onBytes?.Invoke(n); } }
            if (sha1 != null && !string.Equals(Native.Sha1File(tmp), sha1, StringComparison.OrdinalIgnoreCase)) throw new IOException("SHA-1 uyuşmuyor: " + Path.GetFileName(dest));
            if (sha512 != null) { using var fs = File.OpenRead(tmp); if (!Convert.ToHexString(await SHA512.HashDataAsync(fs)).Equals(sha512, StringComparison.OrdinalIgnoreCase)) throw new IOException("SHA-512 uyuşmuyor: " + Path.GetFileName(dest)); }
            File.Move(tmp, dest, true);
        }
        catch { try { File.Delete(tmp); } catch { } throw; }
    }
}
