// Riven Launcher (C# ana uygulama): yerel HTTP sunucu (web arayuzu + API) + Photino penceresi.
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Photino.NET;

namespace Riven;

/// <summary>Çerçevesiz pencerenin köşelerini yuvarlar: Windows 11'de DWM, Windows 10'da pencere bölgesi (region).</summary>
static class WinRound
{
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr rgn, bool redraw);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);
    public static void Apply(PhotinoWindow w)
    {
        if (!OperatingSystem.IsWindows() || w == null) return;
        try
        {
            var h = w.WindowHandle; if (h == IntPtr.Zero) return;
            bool max = w.Maximized;
            if (Environment.OSVersion.Version.Build >= 22000) { int pref = max ? 1 : 2; DwmSetWindowAttribute(h, 33, ref pref, 4); return; }   // DWMWA_WINDOW_CORNER_PREFERENCE
            if (max) { SetWindowRgn(h, IntPtr.Zero, true); return; }
            var s = w.Size; double k = Math.Max(96u, GetDpiForWindow(h)) / 96.0; int d = (int)(24 * k);
            SetWindowRgn(h, CreateRoundRectRgn(0, 0, s.Width + 1, s.Height + 1, d, d), true);
        }
        catch { }
    }
}

static class WinIcon
{
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr LoadImage(IntPtr inst, string name, uint type, int cx, int cy, uint flags);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    // Görev çubuğu / Alt+Tab simgesi: çerçevesiz pencerede Photino'nun simgesi bazen uygulanmıyor, bu yüzden WM_SETICON ile açıkça verilir.
    public static void Apply(PhotinoWindow w)
    {
        if (!OperatingSystem.IsWindows() || w == null) return;
        try
        {
            var h = w.WindowHandle; if (h == IntPtr.Zero) return;
            var f = Path.Combine(App.Base, "riven.ico"); if (!File.Exists(f)) return;
            const uint IMAGE_ICON = 1, LR_LOADFROMFILE = 0x10;
            var big = LoadImage(IntPtr.Zero, f, IMAGE_ICON, GetSystemMetrics(11), GetSystemMetrics(12), LR_LOADFROMFILE);   // SM_CXICON / SM_CYICON
            var small = LoadImage(IntPtr.Zero, f, IMAGE_ICON, GetSystemMetrics(49), GetSystemMetrics(50), LR_LOADFROMFILE); // SM_CXSMICON / SM_CYSMICON
            if (big != IntPtr.Zero) { SendMessage(h, 0x80, (IntPtr)1, big); }   // WM_SETICON, ICON_BIG
            if (small != IntPtr.Zero) { SendMessage(h, 0x80, IntPtr.Zero, small); } // ICON_SMALL
        }
        catch { }
    }
}

public static class Program
{
    delegate object Handler(Match m, Dictionary<string, string> q, JsonObject b);
    static readonly List<(string method, Regex re, Handler fn)> Routes = new();
    const string ID = "([a-f0-9]{10})";
    static void R(string method, string pattern, Handler fn) => Routes.Add((method, new Regex("^" + pattern + "$"), fn));
    static string Q(Dictionary<string, string> q, string k, string d = "") => q.TryGetValue(k, out var v) ? v : d;
    static PhotinoWindow Win;
    static readonly (string, string, string)[] Presets = { ("turkuaz", "Turkuaz", "#22d3ee"), ("zumrut", "Zümrüt", "#22c55e"), ("okyanus", "Okyanus", "#38bdf8"), ("ametist", "Ametist", "#a855f7"), ("gul", "Gül", "#fb7185"), ("kehribar", "Kehribar", "#f59e0b"), ("kizil", "Kızıl", "#ef4444") };

    [STAThread]
    public static void Main(string[] args)
    {
        Directory.CreateDirectory(App.InstancesDir);
        App.Cfg = App.ReadJson(App.ConfigFile, new JsonObject()) as JsonObject ?? new JsonObject();
        Define();
        var listener = StartServer(); var url = $"http://127.0.0.1:{App.Port}/";
        Task.Run(() => { try { Instances_TagAll(); } catch { } });
        Task.Run(async () => { await Task.Delay(6000); try { Crash.ScanOnStartup(); } catch { } });
        if (!Native.CoreReady) App.Log("Yerel çekirdek (riven_core) bulunamadı; dahili C# çekirdeği kullanılıyor, tüm özellikler çalışır.");
        Task.Run(Auth.AutoLogin); Discord.Start(); Task.Run(async () => { await Task.Delay(8000); while (true) { Updater.Cycle(); await Task.Delay(TimeSpan.FromMinutes(10)); } });
        try
        {
            var win = new PhotinoWindow();
            // Ekrana göre boyut: ne tam ekran ne de küçücük (çalışma alanının ~%78'i, 1180x740 ile 1600x960 arası)
            int w = 1480, h = 900;
            try
            {
                var wa = win.MainMonitor.WorkArea;
                w = (int)Math.Min(Math.Clamp(wa.Width * 0.94, 1400, 1920), wa.Width * 0.98);
                h = (int)Math.Min(Math.Clamp(wa.Height * 0.94, 840, 1120), wa.Height * 0.98);
            }
            catch { }
            Win = win;
            win.SetTitle(App.Name).SetChromeless(true).SetResizable(true).SetMinSize(1000, 660).SetSize(w, h).Center()
               .RegisterWindowCreatedHandler((o, e) => { WinRound.Apply(win); WinIcon.Apply(win); }).RegisterSizeChangedHandler((o, sz) => WinRound.Apply(win))
               .SetIconFile(OperatingSystem.IsWindows() ? Path.Combine(App.Base, "riven.ico") : Path.Combine(App.WebDir, "favicon-512.png"))
               .Load(url).WaitForClose();
        }
        catch (Exception e) { App.Log("Pencere açılamadı, tarayıcı kullanılıyor: " + e.Message); BrowserFallback(url); while ((DateTime.UtcNow - App.Ping).TotalSeconds < 120 && App.Bye == null) Thread.Sleep(1000); }
        foreach (var pid in App.Running.Values.ToList()) { /* oyunlar launcher kapansa da devam eder */ }
        listener.Close();
    }
    static void Instances_TagAll() { foreach (var i in App.LoadInstances().OfType<JsonObject>()) try { Instances.InstallTagJar(i); } catch { } }
    static void BrowserFallback(string url)
    {
        foreach (var n in new[] { "microsoft-edge", "google-chrome", "chromium", "chromium-browser", "msedge", "chrome" })
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(n, $"--app={url} --window-size=1240,800 --user-data-dir=\"{Path.Combine(App.Home, "browser")}\" --no-first-run") { UseShellExecute = true }); return; } catch { }
        App.OpenUrl(url);
    }

    static HttpListener StartServer()
    {
        for (int tries = 0; ; tries++)
        {
            App.Port = Random.Shared.Next(20000, 60000); var l = new HttpListener(); l.Prefixes.Add($"http://127.0.0.1:{App.Port}/");
            try { l.Start(); Task.Run(() => Serve(l)); return l; } catch when (tries < 20) { }
        }
    }
    static async Task Serve(HttpListener l)
    {
        while (l.IsListening) { HttpListenerContext c; try { c = await l.GetContextAsync(); } catch { return; } _ = Task.Run(() => Handle(c)); }
    }
    static void Send(HttpListenerContext c, int code, byte[] data, string type)
    {
        var r = c.Response; r.StatusCode = code; r.ContentType = type; r.Headers["X-Content-Type-Options"] = "nosniff"; r.Headers["Referrer-Policy"] = "no-referrer"; r.Headers["Cache-Control"] = "no-store";
        r.ContentLength64 = data.Length; try { r.OutputStream.Write(data); } catch { } finally { r.Close(); }
    }
    static void SendJson(HttpListenerContext c, int code, object o) => Send(c, code, Encoding.UTF8.GetBytes(o is JsonNode n ? n.ToJsonString(App.JsonOptions) : "{}"), "application/json; charset=utf-8");
    static string Mime(string f) => Path.GetExtension(f).ToLower() switch { ".html" => "text/html; charset=utf-8", ".js" => "application/javascript; charset=utf-8", ".css" => "text/css; charset=utf-8", ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", ".svg" => "image/svg+xml", ".mp4" => "video/mp4", ".webm" => "video/webm", ".woff2" => "font/woff2", ".ico" => "image/x-icon", ".json" => "application/json", _ => "application/octet-stream" };
    static string Sniff(byte[] d) => d.Length > 8 && d[0] == 0x89 && d[1] == 'P' ? "image/png" : d.Length > 3 && d[0] == 0xFF && d[1] == 0xD8 ? "image/jpeg" : d.Length > 12 && d[8] == 'W' && d[9] == 'E' ? "image/webp" : null;

    static void Handle(HttpListenerContext c)
    {
        try
        {
            var req = c.Request; var host = req.Headers["Host"]; if (host != $"127.0.0.1:{App.Port}" && host != $"localhost:{App.Port}") { SendJson(c, 403, new JsonObject { ["error"] = "Yasak." }); return; }
            var path = req.Url.AbsolutePath; var m = req.HttpMethod; var q = req.QueryString.AllKeys.Where(k => k != null).ToDictionary(k => k, k => req.QueryString[k]);
            if (m == "GET")
            {
                if (path == "/") { Send(c, 200, Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(App.WebDir, "index.html")).Replace("__RIVEN_TOKEN__", App.Token)), "text/html; charset=utf-8"); return; }
                var mm = Regex.Match(path, @"^/skin/(\w{3,16})\.png$"); if (mm.Success) { var d = Skins.ActiveBytes() ?? Skins.Fetch(mm.Groups[1].Value); if (d == null) SendJson(c, 404, new JsonObject { ["error"] = "Skin yok." }); else Send(c, 200, d, "image/png"); return; }
                mm = Regex.Match(path, @"^/skinlib/([a-f0-9]{10})\.png$"); if (mm.Success) { var f = Skins.File_(mm.Groups[1].Value); if (File.Exists(f)) Send(c, 200, File.ReadAllBytes(f), "image/png"); else SendJson(c, 404, new JsonObject { ["error"] = "Skin yok." }); return; }
                mm = Regex.Match(path, @"^/instance-icon/([a-f0-9]{10})\.png$"); if (mm.Success) { try { var i = App.GetInstance(mm.Groups[1].Value); var f = Path.Combine(App.InstanceDir(i), "icon.png"); if ((bool?)i["custom_icon"] == true && File.Exists(f)) { var d = File.ReadAllBytes(f); Send(c, 200, d, Sniff(d) ?? "image/png"); return; } } catch { } SendJson(c, 404, new JsonObject { ["error"] = "Bulunamadı." }); return; }
                mm = Regex.Match(path, @"^/content-icon/([a-f0-9]{10})/(mods|resourcepacks|shaders)/([^/]+)$");
                if (mm.Success)
                {
                    try { var i = App.GetInstance(mm.Groups[1].Value); var ct = mm.Groups[2].Value; var t = Content.ContentFile(i, ct, Content.LooseName(Uri.UnescapeDataString(mm.Groups[3].Value), App.CTypes.First(x => x.Key == ct).Ext)); var mem = (string)Content.LocalMeta(t, ct)["icon_member"];
                        using var z = System.IO.Compression.ZipFile.OpenRead(t); var e = z.GetEntry(mem); if (e == null || e.Length > 1_500_000) throw new Exception(); using var ms = new MemoryStream(); e.Open().CopyTo(ms); var d = ms.ToArray(); var mime = Sniff(d); if (mime == null) throw new Exception(); Send(c, 200, d, mime); }
                    catch { SendJson(c, 404, new JsonObject { ["error"] = "Bulunamadı." }); } return;
                }
                if (path == "/favicon.ico") { var f = Path.Combine(App.Base, "riven.ico"); if (File.Exists(f)) Send(c, 200, File.ReadAllBytes(f), "image/x-icon"); else SendJson(c, 404, new JsonObject { ["error"] = "Bulunamadı." }); return; }
                if (!path.StartsWith("/api/"))
                {
                    var rel = path.TrimStart('/'); var full = Path.GetFullPath(Path.Combine(App.WebDir, rel));
                    if (rel != "" && full.StartsWith(Path.GetFullPath(App.WebDir) + Path.DirectorySeparatorChar) && File.Exists(full)) { SendFile(c, full); return; }
                    SendJson(c, 404, new JsonObject { ["error"] = "Bulunamadı." }); return;
                }
            }
            if (!path.StartsWith("/api/")) { SendJson(c, 404, new JsonObject { ["error"] = "Bulunamadı." }); return; }
            if (!string.Equals(req.Headers["X-Riven-Token"] ?? "", App.Token, StringComparison.Ordinal)) { SendJson(c, 403, new JsonObject { ["error"] = "Yetkisiz." }); return; }
            JsonObject body = new();
            if (m == "POST") { if (req.ContentLength64 > 1_000_000) { SendJson(c, 413, new JsonObject { ["error"] = "İstek çok büyük." }); return; }
                using var sr = new StreamReader(req.InputStream, Encoding.UTF8); var txt = sr.ReadToEnd(); try { body = (string.IsNullOrWhiteSpace(txt) ? new JsonObject() : JsonNode.Parse(txt)) as JsonObject ?? new(); } catch { SendJson(c, 400, new JsonObject { ["error"] = "Geçersiz JSON." }); return; } }
            var ap = path[4..];
            foreach (var (method, re, fn) in Routes)
            {
                var mt = re.Match(ap); if (method != m || !mt.Success) continue;
                try { var res = fn(mt, q, body); SendJson(c, 200, res is JsonNode ? res : JsonSerialize(res)); }
                catch (ApiError e) { SendJson(c, e.Code, new JsonObject { ["error"] = e.Message }); }
                catch (Exception e) { App.Log("Beklenmeyen hata: " + e); SendJson(c, 500, new JsonObject { ["error"] = "Beklenmeyen hata: " + e.Message }); }
                return;
            }
            SendJson(c, 404, new JsonObject { ["error"] = "Bulunamadı." });
        }
        catch (Exception e) { App.Log("Sunucu hatası: " + e.Message); try { c.Response.Abort(); } catch { } }
    }
    static JsonNode JsonSerialize(object o) => System.Text.Json.JsonSerializer.SerializeToNode(o, App.JsonOptions);
    static void SendFile(HttpListenerContext c, string f)
    {
        var fi = new FileInfo(f); long start = 0, end = fi.Length - 1; int code = 200; var rg = c.Request.Headers["Range"];
        if (rg != null) { var m = Regex.Match(rg, @"bytes=(\d*)-(\d*)"); if (m.Success) { if (m.Groups[1].Value != "") start = long.Parse(m.Groups[1].Value); if (m.Groups[2].Value != "") end = Math.Min(end, long.Parse(m.Groups[2].Value)); code = 206; } }
        if (start > end) { c.Response.StatusCode = 416; c.Response.Close(); return; }
        var r = c.Response; r.StatusCode = code; r.ContentType = Mime(f); r.ContentLength64 = end - start + 1; r.Headers["Accept-Ranges"] = "bytes"; if (code == 206) r.Headers["Content-Range"] = $"bytes {start}-{end}/{fi.Length}";
        try { using var fs = File.OpenRead(f); fs.Seek(start, SeekOrigin.Begin); var buf = new byte[65536]; long left = end - start + 1; while (left > 0) { int n = fs.Read(buf, 0, (int)Math.Min(buf.Length, left)); if (n <= 0) break; r.OutputStream.Write(buf, 0, n); left -= n; } } catch { } finally { r.Close(); }
    }

    static JsonObject Ok() => new() { ["ok"] = true };
    static JsonObject State(Dictionary<string, string> q)
    {
        App.Ping = DateTime.UtcNow; App.Bye = null; int.TryParse(Q(q, "since", "0"), out var since); var (logs, idx) = App.LogsSince(since); JsonArray running; lock (Instances.LaunchLock) running = new JsonArray(App.Running.Keys.Select(k => (JsonNode)k).ToArray());
        return new JsonObject
        {
            ["status"] = App.Status, ["progress"] = App.ProgValue / Math.Max(App.ProgMax, 1), ["preparing"] = App.Preparing, ["running"] = running, ["account"] = Auth.Info(), ["logs"] = logs, ["log_idx"] = idx,
            ["theme"] = App.CfgStr("theme", "aqua"), ["accent"] = App.CfgStr("accent"), ["lang"] = App.CfgStr("lang", "tr"), ["ny_cfg"] = App.CfgStr("ny_cfg", ""), ["game_theme"] = App.CfgStr("riven_theme", "auto"),
            ["ui_accent"] = App.CfgStr("ui_accent", "#22d3ee"), ["ui_glass"] = (int?)App.Cfg["ui_glass"] ?? 62, ["ui_hud"] = (bool?)App.Cfg["ui_hud"] ?? true,
            ["ui_presets"] = new JsonArray(Presets.Select(p => (JsonNode)new JsonArray(p.Item1, p.Item2, p.Item3)).ToArray()),
            ["update"] = App_UpdateCopy(), ["app_version"] = App.Version, ["crash"] = Crash.Snapshot()
        };
    }
    static JsonNode App_UpdateCopy() => Updater.State.DeepClone();
    static JsonObject InstB(JsonObject b) => App.GetInstance(App.ValidId((string)b["instance"]));
    static string PType(JsonObject b) { var t = (string)b["type"] ?? "mod"; if (t is not ("mod" or "resourcepack" or "shader" or "world")) throw new ApiError("Geçersiz tür."); return t; }

    static void Define()
    {
        R("GET", "/state", (m, q, b) => State(q));
        R("POST", "/bye", (m, q, b) => { App.Bye = DateTime.UtcNow; return Ok(); });
        // Çerçevesiz pencere kontrolleri (küçült / büyüt / kapat / taşı / boyutlandır)
        R("GET", "/win/info", (m, q, b) => new JsonObject { ["native"] = Win != null, ["os"] = OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "mac" : "linux" });
        R("POST", "/win/minimize", (m, q, b) => { try { Win?.SetMinimized(true); } catch { } return Ok(); });
        R("POST", "/win/maximize", (m, q, b) => { try { if (Win != null) { Win.SetMaximized(!Win.Maximized); Task.Run(async () => { await Task.Delay(200); WinRound.Apply(Win); }); } } catch { } return Ok(); });
        R("POST", "/win/close", (m, q, b) => { try { Win?.Close(); } catch { } return Ok(); });
        R("GET", "/win/bounds", (m, q, b) =>
        {
            try { if (Win != null) return new JsonObject { ["x"] = Win.Location.X, ["y"] = Win.Location.Y, ["w"] = Win.Size.Width, ["h"] = Win.Size.Height, ["max"] = Win.Maximized }; } catch { }
            return new JsonObject { ["x"] = 0, ["y"] = 0, ["w"] = 0, ["h"] = 0, ["max"] = false };
        });
        R("POST", "/win/bounds", (m, q, b) =>
        {
            try
            {
                if (Win == null || Win.Maximized) return Ok();
                int x = (int?)b["x"] ?? Win.Location.X, y = (int?)b["y"] ?? Win.Location.Y, w = (int?)b["w"] ?? Win.Size.Width, h = (int?)b["h"] ?? Win.Size.Height;
                w = Math.Max(w, 1000); h = Math.Max(h, 660);
                if (w != Win.Size.Width || h != Win.Size.Height) Win.SetSize(w, h);
                Win.SetLocation(new System.Drawing.Point(x, y)); WinRound.Apply(Win);
            }
            catch { }
            return Ok();
        });
        R("POST", "/update/check", (m, q, b) => { Updater.Cycle(); return Ok(); });
        R("POST", "/update/install", (m, q, b) => { if ((string)Updater.State["state"] is not ("ready" or "waiting")) throw new ApiError("Kurulacak bir güncelleme hazır değil."); Updater.InstallNow(); return Ok(); });
        R("GET", "/versions", (m, q, b) =>
        {
            List<string> v = new(); try { v = Mc.ReleaseVersions().Where(App.PlainRelease).ToList(); } catch (Exception e) { App.Log("Sürüm listesi alınamadı: " + e.Message); }
            if (v.Count == 0) v = Mc.Installed().Where(App.PlainRelease).ToList(); v = v.Distinct().OrderByDescending(x => x, Comparer<string>.Create(App.CmpVer)).ToList(); if (!v.Contains(App.DefaultVersion)) v.Insert(0, App.DefaultVersion);
            return new JsonObject { ["versions"] = new JsonArray(v.Select(x => (JsonNode)x).ToArray()), ["default"] = App.DefaultVersion };
        });
        R("GET", "/forge/supported", (m, q, b) =>
        {
            var set = new HashSet<string>(); try { foreach (var k in (Net.Json("https://files.minecraftforge.net/net/minecraftforge/forge/promotions_slim.json")["promos"] as JsonObject).Select(x => x.Key)) { var mc = k[..k.LastIndexOf('-')]; if (App.PlainRelease(mc)) set.Add(mc); } } catch (Exception e) { App.Log("Forge sürüm listesi alınamadı: " + e.Message); }
            return new JsonObject { ["versions"] = new JsonArray(set.OrderByDescending(x => x, Comparer<string>.Create(App.CmpVer)).Select(x => (JsonNode)x).ToArray()) };
        });

        // instance'lar
        R("GET", "/instances", (m, q, b) => new JsonObject { ["instances"] = new JsonArray(App.LoadInstances().OfType<JsonObject>().Select(i => (JsonNode)Content.PublicInstance(i)).ToArray()) });
        R("POST", "/instances", (m, q, b) =>
        {
            var name = App.CleanText(b["name"], 32, "Ad"); var mc = (string)b["mc_version"] ?? App.DefaultVersion; if (!Regex.IsMatch(mc, @"^[0-9A-Za-z._\-]{1,32}$")) throw new ApiError("Geçersiz sürüm.");
            var loader = (string)b["loader"] ?? App.DefaultLoader(mc); if (loader is not ("fabric" or "forge" or "optifine" or "vanilla")) throw new ApiError("Geçersiz loader.");
            if (loader == "forge") { if (!Mc.ForgeAvailable(mc)) throw new ApiError($"{mc} için Forge sürümü bulunamadı."); }
            else if (loader is "fabric" or "optifine") { loader = App.DefaultLoader(mc); if (loader == "optifine" && !App.McSupportsOptifine(mc)) loader = "vanilla"; }
            return new JsonObject { ["instance"] = Content.PublicInstance(Instances.Create(name, mc, loader, (int?)b["color"] ?? 0, (string)b["icon_key"])) };
        });
        R("POST", $"/instances/{ID}/update", (m, q, b) => new JsonObject { ["instance"] = Content.PublicInstance(Instances.Update(App.ValidId(m.Groups[1].Value), b)) });
        R("POST", $"/instances/{ID}/delete", (m, q, b) =>
        {
            var i = App.GetInstance(App.ValidId(m.Groups[1].Value)); if (App.Running.ContainsKey((string)i["id"])) throw new ApiError("Çalışan instance silinemez."); Instances.Remove(i); return Ok();
        });
        R("POST", $"/instances/{ID}/launch", (m, q, b) => { Instances.Launch(App.GetInstance(App.ValidId(m.Groups[1].Value)), (bool?)b["repair"] == true, (string)b["quick_play_server"]); return Ok(); });
        R("POST", $"/instances/{ID}/crash/fix", (m, q, b) => Crash.Fix(App.GetInstance(App.ValidId(m.Groups[1].Value)), (string)b["action"] ?? "relaunch"));
        R("POST", "/crash/dismiss", (m, q, b) => { Crash.Dismiss(); return Ok(); });
        R("POST", $"/instances/{ID}/folder", (m, q, b) => { var d = App.InstanceDir(App.GetInstance(App.ValidId(m.Groups[1].Value))); Directory.CreateDirectory(d); App.OpenPath(d); return Ok(); });
        R("POST", $"/instances/{ID}/icon", (m, q, b) =>
        {
            var i = App.GetInstance(App.ValidId(m.Groups[1].Value)); var raw = (string)b["data_url"] ?? ""; var mt = Regex.Match(raw, @"^data:image/(png|jpeg|webp);base64,(.+)$"); if (!mt.Success) throw new ApiError("Geçersiz resim.");
            var d = Convert.FromBase64String(mt.Groups[2].Value); if (d.Length > 1_500_000 || Sniff(d) == null) throw new ApiError("Resim çok büyük veya geçersiz.");
            File.WriteAllBytes(Path.Combine(App.InstanceDir(i), "icon.png"), d); lock (App.DataLock) { var a = App.LoadInstances(); foreach (var x in a.OfType<JsonObject>().Where(y => (string)y["id"] == (string)i["id"])) { x["custom_icon"] = true; x["icon_rev"] = ((int?)x["icon_rev"] ?? 0) + 1; i = x; } App.WriteJson(App.InstancesFile, a); }
            return new JsonObject { ["instance"] = Content.PublicInstance(i) };
        });
        R("POST", $"/instances/{ID}/icon/reset", (m, q, b) =>
        {
            var id = App.ValidId(m.Groups[1].Value); JsonObject i; lock (App.DataLock) { var a = App.LoadInstances(); i = a.OfType<JsonObject>().First(x => (string)x["id"] == id); i["custom_icon"] = false; i["icon_rev"] = ((int?)i["icon_rev"] ?? 0) + 1; App.WriteJson(App.InstancesFile, a); }
            try { File.Delete(Path.Combine(App.InstanceDir(i), "icon.png")); } catch { } return new JsonObject { ["instance"] = Content.PublicInstance(i) };
        });
        R("GET", $"/instances/{ID}/content", (m, q, b) =>
        {
            var i = App.GetInstance(App.ValidId(m.Groups[1].Value)); var ct = Q(q, "type", "mods"); var ident = Content.IdentifyAsync(i); return new JsonObject { ["items"] = Content.List(i, ct), ["identifying"] = ident };
        });
        R("GET", $"/instances/{ID}/content/info", (m, q, b) =>
        {
            var i = App.GetInstance(App.ValidId(m.Groups[1].Value)); var ct = Q(q, "type", "mods"); var f = Content.LooseName(Q(q, "filename"), App.CTypes.First(x => x.Key == ct).Ext); var p = Content.ContentFile(i, ct, f) ?? throw new ApiError("Dosya bulunamadı.", 404);
            var lm = (JsonObject)Content.LocalMeta(p, ct).DeepClone(); lm.Remove("icon_member"); var meta = Content.LoadIndex(i)[$"{ct}/{f}"]; lm["title"] = (string)meta?["title"] ?? (string)lm["title"] ?? f; lm["version"] = (string)meta?["version"] ?? (string)lm["version"]; lm["filename"] = f; lm["size"] = new FileInfo(p).Length; return lm;
        });
        (JsonObject, string, string) Target(Match m, JsonObject b)
        {
            var i = App.GetInstance(App.ValidId(m.Groups[1].Value)); var ct = (string)b["type"] ?? "mods"; var f = Content.SafeName((string)b["filename"], App.CTypes.First(x => x.Key == ct).Ext);
            if (ct == "mods" && f.ToLower().StartsWith(App.RivenModPrefix)) throw new ApiError("Bu, launcher'ın kendi modu; buradan yönetilemez."); return (i, ct, f);
        }
        R("POST", $"/instances/{ID}/content/toggle", (m, q, b) => { var (i, ct, f) = Target(m, b); Content.Toggle(i, ct, f, out var en); return new JsonObject { ["enabled"] = en }; });
        R("POST", $"/instances/{ID}/content/delete", (m, q, b) => { var (i, ct, f) = Target(m, b); Content.Delete(i, ct, f); return Ok(); });
        R("GET", $"/instances/{ID}/worlds", (m, q, b) => new JsonObject { ["items"] = Worlds.List(App.GetInstance(App.ValidId(m.Groups[1].Value))) });
        R("POST", $"/instances/{ID}/worlds/folder", (m, q, b) => { App.OpenPath(Worlds.Dir(App.GetInstance(App.ValidId(m.Groups[1].Value)), (string)b["folder"])); return Ok(); });
        R("POST", $"/instances/{ID}/worlds/delete", (m, q, b) =>
        {
            var i = App.GetInstance(App.ValidId(m.Groups[1].Value)); if (App.Running.ContainsKey((string)i["id"])) throw new ApiError("Oyun açıkken dünya silinemez."); var wdir = Worlds.Dir(i, (string)b["folder"]); Directory.Delete(wdir, true); Content.ForgetWorld(i, Path.GetFileName(wdir)); return Ok();
        });
        R("GET", $"/instances/{ID}/servers", (m, q, b) => ServerList.Get(App.GetInstance(App.ValidId(m.Groups[1].Value))));
        R("POST", $"/instances/{ID}/servers/add", (m, q, b) =>
        {
            var i = App.GetInstance(App.ValidId(m.Groups[1].Value)); if (App.Running.ContainsKey((string)i["id"])) throw new ApiError("Sunucuyu eklemek için önce oyunu kapat.");
            return ServerList.Add(i, (string)b["name"], (string)b["address"]);
        });
        R("POST", $"/instances/{ID}/servers/delete", (m, q, b) =>
        {
            var i = App.GetInstance(App.ValidId(m.Groups[1].Value)); if (App.Running.ContainsKey((string)i["id"])) throw new ApiError("Sunucuyu silmek için önce oyunu kapat.");
            return ServerList.Delete(i, (int?)b["index"] ?? -1);
        });

        // Modrinth / CurseForge / modpack
        R("GET", "/(modrinth|curseforge)/search", (m, q, b) =>
        {
            var ptype = Q(q, "type", "mod"); if (ptype is not ("mod" or "resourcepack" or "shader" or "modpack" or "world")) throw new ApiError("Geçersiz tür.");
            JsonObject inst = Q(q, "instance") != "" ? App.GetInstance(App.ValidId(Q(q, "instance"))) : null; int.TryParse(Q(q, "offset", "0"), out var off);
            return Content.Search(m.Groups[1].Value, Q(q, "q").Trim(), ptype, inst, Math.Max(0, off), Q(q, "sort"), Q(q, "mc"));
        });
        R("POST", "/modrinth/install", (m, q, b) => { var i = InstB(b); var t = PType(b); if (t == "world") throw new ApiError("Hazır dünyalar yalnızca CurseForge'dan indirilir."); if (t == "mod" && Content.ModLoader(i) == null) throw new ApiError("Bu instance'a mod kurulamaz."); lock (installLock) return Content.Install(i, t, (string)b["project_id"]); });
        R("POST", "/curseforge/install", (m, q, b) => { var i = InstB(b); var t = PType(b); if (t == "mod" && Content.ModLoader(i) == null) throw new ApiError("Bu instance'a mod kurulamaz."); lock (installLock) return Content.CfInstall(i, t, (string)b["project_id"]); });
        R("POST", "/project/version", (m, q, b) =>
        {
            var i = InstB(b); var t = PType(b); var vid = (string)b["version_id"] ?? ""; if (!Regex.IsMatch(vid, @"^[A-Za-z0-9_\-]{1,64}$")) throw new ApiError("Geçersiz sürüm.");
            lock (installLock) return (string)b["source"] == "curseforge" ? Content.CfInstall(i, t, (string)b["project_id"], vid) : Content.Install(i, t, (string)b["project_id"], vid);
        });
        R("GET", "/project/info", (m, q, b) => Content.ProjectInfo(Q(q, "source", "modrinth"), Q(q, "project_id", Q(q, "id")), Q(q, "type", "mod"),
            Q(q, "instance") == "" ? null : App.GetInstance(App.ValidId(Q(q, "instance")))));
        R("POST", "/modpack/install", (m, q, b) => { Content.ModpackInstallAsync((string)b["source"] ?? "modrinth", (string)b["project_id"], (string)b["name"], (string)b["mc_version"]); return Ok(); });
        R("GET", "/modpack/status", (m, q, b) => Content.Job.DeepClone());
        R("GET", "/curseforge/status", (m, q, b) => Content.CfStatus());
        R("POST", "/curseforge/key", (m, q, b) => Content.CfSetKey((string)b["key"]));

        // hesap
        R("GET", "/account", (m, q, b) => Auth.Info());
        R("POST", "/account/offline", (m, q, b) => Auth.SetOffline(((string)b["name"] ?? "").Trim()));
        R("POST", "/account/mode", (m, q, b) => Auth.Mode((string)b["mode"]));
        R("POST", "/account/logout", (m, q, b) => Auth.Logout());
        R("POST", "/account/device-start", (m, q, b) =>
        {
            if (b.ContainsKey("client_id") && !Auth.Baked) { var c = ((string)b["client_id"] ?? "").Trim(); if (c != "" && !Regex.IsMatch(c, @"^[0-9a-fA-F\-]{36}$")) throw new ApiError("Client id geçersiz."); App.Cfg["client_id"] = c; App.SaveCfg(); }
            return Auth.DeviceStart();
        });
        R("POST", "/account/browser-start", (m, q, b) =>
        {
            if (b.ContainsKey("client_id")) { var c = ((string)b["client_id"] ?? "").Trim(); if (c != "" && !Regex.IsMatch(c, @"^[0-9a-fA-F\-]{36}$")) throw new ApiError("Client id geçersiz."); if (!Auth.Baked) { App.Cfg["client_id"] = c; App.SaveCfg(); } }
            return Auth.BrowserStart();
        });
        R("GET", "/account/device-status", (m, q, b) => new JsonObject { ["status"] = (string)Auth.Device["status"], ["message"] = (string)Auth.Device["message"] });
        R("POST", "/account/device-open", (m, q, b) => { Auth.DeviceOpen(); return Ok(); });

        // gorunum / ayarlar
        R("POST", "/theme", (m, q, b) =>
        {
            var t = (string)b["theme"]; if (t == "custom") { var col = (string)b["color"] ?? ""; if (!Regex.IsMatch(col, "^#[0-9a-fA-F]{6}$")) throw new ApiError("Geçersiz renk."); App.Cfg["accent"] = col.ToLower(); } else if (t is not ("aqua" or "green" or "blue" or "purple" or "pink" or "orange" or "newyear")) throw new ApiError("Geçersiz tema.");
            App.Cfg["theme"] = t; App.SaveCfg(); return new JsonObject { ["theme"] = t, ["accent"] = App.CfgStr("accent") };
        });
        R("POST", "/nycfg", (m, q, b) =>
        {
            var j = (string)b["cfg"] ?? ""; if (j.Length > 4000) throw new ApiError("Ayar çok uzun.");
            if (j.Length > 0) { try { System.Text.Json.Nodes.JsonNode.Parse(j); } catch { throw new ApiError("Geçersiz ayar."); } }
            App.Cfg["ny_cfg"] = j; App.SaveCfg(); return new JsonObject { ["ok"] = true };
        });
        R("POST", "/gametheme", (m, q, b) => { var md = (string)b["mode"]; if (md is not ("auto" or "day" or "night" or "off")) throw new ApiError("Geçersiz tema modu."); App.Cfg["riven_theme"] = md; App.SaveCfg(); return new JsonObject { ["mode"] = md, ["now"] = md == "auto" ? (DateTime.Now.Hour is >= 7 and < 19 ? "day" : "night") : md }; });
        R("POST", "/gameui", (m, q, b) =>
        {
            if (b["accent"] != null) { var a = ((string)b["accent"]).Trim(); if (!Regex.IsMatch(a, "^#[0-9a-fA-F]{6}$")) throw new ApiError("Geçersiz vurgu rengi."); App.Cfg["ui_accent"] = a.ToLower(); }
            if (b["glass"] != null) App.Cfg["ui_glass"] = Math.Clamp((int)b["glass"], 0, 100); if (b["hud"] != null) App.Cfg["ui_hud"] = (bool)b["hud"]; App.SaveCfg();
            return new JsonObject { ["ui_accent"] = App.CfgStr("ui_accent", "#22d3ee"), ["ui_glass"] = (int?)App.Cfg["ui_glass"] ?? 62, ["ui_hud"] = (bool?)App.Cfg["ui_hud"] ?? true };
        });
        R("POST", "/lang", (m, q, b) => { var l = (string)b["lang"]; if (l is not ("tr" or "en")) throw new ApiError("Geçersiz dil."); App.Cfg["lang"] = l; App.SaveCfg(); return new JsonObject { ["lang"] = l }; });
        R("GET", "/discord", (m, q, b) => Discord.Status());
        R("POST", "/discord", (m, q, b) => Discord.Set(b));
        R("GET", "/fps-boost", (m, q, b) => Fps.Snapshot());
        R("POST", "/fps-boost", (m, q, b) => Fps.Start());
        R("GET", "/diagnose", (m, q, b) =>
        {
            var res = new JsonArray(); foreach (var h in new[] { "piston-meta.mojang.com", "api.modrinth.com", "meta.fabricmc.net", "login.microsoftonline.com", "libraries.minecraft.net" })
            { var sw = System.Diagnostics.Stopwatch.StartNew(); try { Net.Send(Net.Req($"https://{h}/"), ok: false).GetAwaiter().GetResult().Dispose(); res.Add(new JsonObject { ["host"] = h, ["ok"] = true, ["ms"] = sw.ElapsedMilliseconds }); } catch (Exception e) { res.Add(new JsonObject { ["host"] = h, ["ok"] = false, ["error"] = e.Message }); } }
            return new JsonObject { ["results"] = res, ["ok"] = res.All(r => (bool)r["ok"]) };
        });
        R("POST", "/open-link", (m, q, b) => { var u = (string)b["url"] ?? ""; if (u.Length > 2000 || !Uri.TryCreate(u, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo != "") throw new ApiError("Bu adres açılamaz."); App.OpenUrl(u); return Ok(); });
        R("POST", "/open-external", (m, q, b) => { App.OpenUrl((string)b["url"]); return Ok(); });

        // arkadaslar / skin
        R("GET", "/friends", (m, q, b) => new JsonObject { ["friends"] = Friends.List() });
        R("POST", "/friends", (m, q, b) => Friends.Add((string)b["name"], (bool?)b["offline"] == true));
        R("POST", "/friends/remove", (m, q, b) => new JsonObject { ["friends"] = Friends.Remove((string)b["uuid"]) });
        R("POST", "/skin/upload", (m, q, b) => { Skins.Add((string)b["name"] ?? "Yüklenen skin", Skins.DataUrl((string)b["data_url"])); Skins.SyncAsync(); return Ok(); });
        R("POST", "/skin/reset", (m, q, b) => { App.Cfg.Remove("skin_active"); App.SaveCfg(); return Ok(); });
        R("GET", "/skins", (m, q, b) => Skins.Public());
        R("POST", "/skins/add", (m, q, b) => { var it = Skins.Add((string)b["name"] ?? "Skin", Skins.DataUrl((string)b["data_url"])); var r = Skins.Public(); r["added"] = (string)it["id"]; return r; });
        R("POST", "/skins/import", (m, q, b) =>
        {
            var n = ((string)b["name"] ?? "").Trim(); var d = Skins.Fetch(n) ?? throw new ApiError($"\"{n}\" adlı oyuncunun skin'i alınamadı."); var it = Skins.Add(n, d); var r = Skins.Public(); r["added"] = (string)it["id"]; return r;
        });
        R("POST", "/skins/select", (m, q, b) => { var id = (string)b["id"]; if (id != null && !File.Exists(Skins.File_(id))) throw new ApiError("Skin bulunamadı.", 404); if (id == null) App.Cfg.Remove("skin_active"); else App.Cfg["skin_active"] = id; App.SaveCfg(); Skins.SyncAsync(); return Skins.Public(); });
        R("POST", "/skins/delete", (m, q, b) => { Skins.Delete((string)b["id"]); return Skins.Public(); });
        R("POST", "/skins/apply", (m, q, b) => { var f = Skins.File_((string)b["id"]); if (!File.Exists(f)) throw new ApiError("Skin bulunamadı.", 404); var d = File.ReadAllBytes(f); Skins.Upload(d, Native.IsSlim(d)); return Ok(); });
    }
    static readonly object installLock = new();
}
