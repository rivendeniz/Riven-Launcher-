// Ortak durum, yapilandirma, gunluk, ag ve yerel cekirdek (C++) baglantisi.
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Riven;

public class ApiError : Exception { public int Code; public ApiError(string m, int code = 400) : base(m) { Code = code; } }

// ----- C++ cekirdek (riven_core.dll / libriven_core.so)
public static class Native
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void LineCb([MarshalAs(UnmanagedType.LPUTF8Str)] string line);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_sha1_file([MarshalAs(UnmanagedType.LPUTF8Str)] string p, byte[] o, int cap);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_offline_uuid([MarshalAs(UnmanagedType.LPUTF8Str)] string n, byte[] o, int cap);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_skin_to_64(byte[] i, int n, byte[] o, int cap);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_skin_is_slim(byte[] i, int n);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_png_size(byte[] i, int n, out int w, out int h);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] public static extern long riven_dir_size([MarshalAs(UnmanagedType.LPUTF8Str)] string p);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] static extern int riven_run(IntPtr[] argv, [MarshalAs(UnmanagedType.LPUTF8Str)] string cwd, LineCb cb, long[] pid);
    [DllImport("riven_core", CallingConvention = CallingConvention.Cdecl)] public static extern void riven_kill(long pid);

    static string Str(Func<byte[], int> f) { var b = new byte[128]; int n = f(b); return n < 0 ? null : Encoding.UTF8.GetString(b, 0, Math.Min(n, 127)); }
    public static long DirSize(string p) => riven_dir_size(p);
    public static string Sha1File(string p) => Str(b => riven_sha1_file(p, b, b.Length));
    public static string OfflineUuid(string name) => Str(b => riven_offline_uuid(name, b, b.Length));
    public static bool PngSize(byte[] d, out int w, out int h) => riven_png_size(d, d.Length, out w, out h) == 1;
    public static bool IsSlim(byte[] d) => riven_skin_is_slim(d, d.Length) == 1;
    public static byte[] SkinTo64(byte[] d)
    {
        var o = new byte[32768]; int n = riven_skin_to_64(d, d.Length, o, o.Length);
        if (n < 0 && -n > o.Length) { o = new byte[-n]; n = riven_skin_to_64(d, d.Length, o, o.Length); }
        if (n <= 0) return null; Array.Resize(ref o, n); return o;
    }
    // Sureci calistirir, satirlari cb'ye verir, cikis kodunu dondurur. pidSet: surec baslayinca pid bildirilir.
    public static int Run(IList<string> argv, string cwd, Action<string> line, Action<long> pidSet = null)
    {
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
}

public static class App
{
<<<<<<< HEAD
    public const string Name = "Riven Launcher", Version = "2.1.2", DefaultVersion = "1.21.11", Ua = "RivenLauncher/2.1.2 (kisisel kullanim)";
=======
    public const string Name = "Riven Launcher", Version = "2.1.5", DefaultVersion = "1.21.11", Ua = "RivenLauncher/2.1.5 (kisisel kullanim)";
>>>>>>> cb51ee9 (LiquidGlassRiven 2.1.5 zor)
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
        File.WriteAllText(tmp, d.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }), new UTF8Encoding(false));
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
