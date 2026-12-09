// Instance yonetimi + oyun baslatma, skin, arkadas, Discord RPC, FPS Boost, guncelleme, dunyalar.
using System.IO.Compression;
using System.IO.Pipes;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Riven;

public static class Instances
{
    public static readonly object LaunchLock = new();
    public static JsonObject Create(string name, string mc, string loader, int color, string iconKey)
    {
        iconKey = App.IconKeys.Contains(iconKey) ? iconKey : App.IconKeys[Random.Shared.Next(App.IconKeys.Length)];
        var inst = new JsonObject { ["id"] = Guid.NewGuid().ToString("N")[..10], ["name"] = name, ["mc_version"] = mc, ["loader"] = loader, ["ram"] = 4096, ["color"] = ((color % 8) + 8) % 8,
            ["created"] = Now(), ["last_played"] = 0, ["icon_key"] = iconKey, ["custom_icon"] = false, ["icon_rev"] = 0 };
        lock (App.DataLock) { var a = App.LoadInstances(); a.Add(inst.DeepClone()); App.WriteJson(App.InstancesFile, a); }
        foreach (var s in new[] { "mods", "resourcepacks", "shaderpacks", "saves" }) Directory.CreateDirectory(Path.Combine(App.InstanceDir(inst), s));
        try { InstallTagJar(inst); } catch { } return inst;
    }
    public static double Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
    public static void Remove(JsonObject inst)
    {
        lock (App.DataLock) { var a = new JsonArray(App.LoadInstances().Where(i => (string)i["id"] != (string)inst["id"]).Select(i => i.DeepClone()).ToArray()); App.WriteJson(App.InstancesFile, a); }
        var t = Path.GetFullPath(App.InstanceDir(inst)); if (Path.GetDirectoryName(t) == Path.GetFullPath(App.InstancesDir) && Directory.Exists(t)) try { Directory.Delete(t, true); } catch { }
    }
    public static JsonObject Update(string id, JsonObject b)
    {
        lock (App.DataLock)
        {
            var items = App.LoadInstances(); var inst = items.OfType<JsonObject>().FirstOrDefault(i => (string)i["id"] == id) ?? throw new ApiError("Instance bulunamadı.", 404);
            if (b.ContainsKey("name")) inst["name"] = App.CleanText(b["name"], 32, "Ad");
            if (b.ContainsKey("ram")) { int r = (int)b["ram"]; if (r < 1024 || r > 32768) throw new ApiError("RAM 1024-32768 MB arasında olmalı."); inst["ram"] = r; }
            if (b.ContainsKey("color")) inst["color"] = (((int)b["color"]) % 8 + 8) % 8;
            if (b.ContainsKey("icon_key")) { var k = (string)b["icon_key"]; if (!App.IconKeys.Contains(k)) throw new ApiError("Geçersiz ikon."); inst["icon_key"] = k;
                if ((bool?)inst["custom_icon"] == true) { inst["custom_icon"] = false; inst["icon_rev"] = ((int?)inst["icon_rev"] ?? 0) + 1; try { File.Delete(Path.Combine(App.InstanceDir(inst), "icon.png")); } catch { } } }
            App.WriteJson(App.InstancesFile, items); return inst;
        }
    }
    // ---- Riven Tag modu
    public static bool TagAvailable(JsonObject i) => File.Exists(Path.Combine(App.Base, "mods", $"riventag-{(string)i["mc_version"]}.jar"));
    public static void InstallTagJar(JsonObject inst)
    {
        var md = Path.Combine(App.InstanceDir(inst), "mods"); Directory.CreateDirectory(md);
        var src = Path.Combine(App.Base, "mods", $"riventag-{(string)inst["mc_version"]}.jar"); var keep = File.Exists(src) ? Path.GetFileName(src) : null;
        foreach (var old in Directory.GetFiles(md, App.RivenModPrefix + "*.jar")) if (Path.GetFileName(old) != keep) try { File.Delete(old); } catch { }
        if (keep != null) { var d = Path.Combine(md, keep); if (!File.Exists(d) || new FileInfo(d).Length != new FileInfo(src).Length) File.Copy(src, d, true); }
    }
    // ---- options.txt resourcePacks
    static void OptionsSetPacks(string opt, string add = null, string remove = null)
    {
        var lines = File.Exists(opt) ? File.ReadAllLines(opt).ToList() : new List<string>(); int i = lines.FindIndex(l => l.StartsWith("resourcePacks:"));
        var list = new List<string> { "vanilla" }; if (i >= 0) try { list = JsonNode.Parse(lines[i][14..]).AsArray().Select(x => (string)x).ToList(); } catch { }
        if (remove != null) list.RemoveAll(x => x == remove); if (add != null) { list.RemoveAll(x => x == add); list.Add(add); }
        var line = "resourcePacks:" + new JsonArray(list.Select(x => (JsonNode)x).ToArray()).ToJsonString(); if (i >= 0) lines[i] = line; else lines.Add(line); File.WriteAllLines(opt, lines);
    }
    static void InstallSkinPack(JsonObject inst, string gameDir)
    {
        var dest = Path.Combine(gameDir, "resourcepacks", "RivenSkin.zip"); var opt = Path.Combine(gameDir, "options.txt"); var skin = Auth.Data == null ? Skins.ActiveBytes() : null;
        if (skin == null) { if (File.Exists(dest)) { File.Delete(dest); OptionsSetPacks(opt, null, "file/RivenSkin.zip"); } return; }
        using (var ms = new MemoryStream())
        {
            using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                void Add(string n, byte[] d) { var e = z.CreateEntry(n); using var s = e.Open(); s.Write(d); }
                Add("pack.mcmeta", Encoding.UTF8.GetBytes("{\"pack\":{\"pack_format\":34,\"supported_formats\":{\"min_inclusive\":1,\"max_inclusive\":999},\"description\":\"Riven skin\"}}"));
                foreach (var n in new[] { "alex", "ari", "efe", "kai", "makena", "noor", "steve", "sunny", "zuri" }) { Add($"assets/minecraft/textures/entity/player/wide/{n}.png", skin); Add($"assets/minecraft/textures/entity/player/slim/{n}.png", skin); }
                Add("assets/minecraft/textures/entity/steve.png", skin); Add("assets/minecraft/textures/entity/alex.png", skin);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(dest)); File.WriteAllBytes(dest, ms.ToArray());
        }
        OptionsSetPacks(opt, "file/RivenSkin.zip"); App.Log("Skin oyuna aktarıldı (çevrimdışı).");
    }
    static void InstallTheme(JsonObject inst, string gameDir)
    {
        var mode = App.CfgStr("riven_theme", "auto"); var dest = Path.Combine(gameDir, "resourcepacks", "RivenUI.zip"); var opt = Path.Combine(gameDir, "options.txt");
        if (mode == "off" || App.CmpVer((string)inst["mc_version"], "1.14") < 0) { if (File.Exists(dest)) { File.Delete(dest); OptionsSetPacks(opt, null, "file/RivenUI.zip"); } return; }
        var tone = mode == "auto" ? (DateTime.Now.Hour is >= 7 and < 19 ? "day" : "night") : mode; var src = Path.Combine(App.Base, "riven_pack", tone);
        if (!Directory.Exists(src)) return;
        using (var fs = File.Create(dest + ".part")) using (var z = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            var mcm = Path.Combine(src, "pack.mcmeta"); if (!File.Exists(mcm)) { var e = z.CreateEntry("pack.mcmeta"); using var w = new StreamWriter(e.Open()); w.Write("{\"pack\":{\"pack_format\":34,\"supported_formats\":{\"min_inclusive\":1,\"max_inclusive\":999},\"description\":\"Riven UI\"}}"); }
            foreach (var f in Directory.GetFiles(src, "*", SearchOption.AllDirectories)) z.CreateEntryFromFile(f, Path.GetRelativePath(src, f).Replace('\\', '/'));
        }
        File.Move(dest + ".part", dest, true); OptionsSetPacks(opt, "file/RivenUI.zip");
    }

    // ---- baslatma
    public static void Launch(JsonObject inst, bool repair, string quickPlayServer = null)
    {
        if (!string.IsNullOrWhiteSpace(quickPlayServer) && !ServerList.IsValidAddress(quickPlayServer)) throw new ApiError("Sunucu adresi geçersiz.");
        lock (LaunchLock) { var id = (string)inst["id"]; if (App.Running.ContainsKey(id)) throw new ApiError("Bu instance zaten çalışıyor."); if (App.Preparing != null) throw new ApiError("Başka bir instance hazırlanıyor, bitmesini bekle."); App.Preparing = id; Crash.ClearFor(id); }
        Task.Run(() => Worker(inst, repair, quickPlayServer));
    }
    static void Worker(JsonObject inst, bool repair, string quickPlayServer)
    {
        var iid = (string)inst["id"]; var name = (string)inst["name"];
        try
        {
            var auth = Auth.Current(); var mc = (string)inst["mc_version"]; var loader = (string)inst["loader"]; App.Status = "Sürüm kontrol ediliyor..."; App.ProgValue = 0; App.ProgMax = 1;
            var installed = Mc.Installed(); Action<string, double, double> cb = (s, v, m) => { App.Status = s; App.ProgValue = v; App.ProgMax = m; }; string version;
            bool useFabric = (loader == "fabric" || (loader != "forge" && TagAvailable(inst))) && App.McSupportsFabric(mc);
            var localFabric = useFabric ? Mc.FindInstalledFabric(installed, mc) : null;
            if (useFabric && localFabric != null && !repair) version = localFabric;
            else if (useFabric)
            {
                string ld = null; try { ld = Mc.LatestFabricLoader(); } catch (Exception e) { App.Log("Loader sürümü alınamadı (çevrimdışı?): " + e.Message); }
                if (ld != null) { var want = $"fabric-loader-{ld}-{mc}"; if (!installed.Contains(want) || repair) { App.Log("Kuruluyor: " + want); Mc.InstallFabric(mc, ld, cb); } version = want; }
                else version = localFabric ?? throw new Exception("İnternet yok ve kurulu Fabric sürümü bulunamadı.");
            }
            else
            {
                version = mc; if (!installed.Contains(mc) || repair) { App.Log("Kuruluyor: " + mc); Mc.InstallVersion(mc, cb); installed.Add(mc); }
                if (loader == "forge")
                {
                    var lf = Mc.FindInstalledForge(installed, mc);
                    if (lf != null && !repair) version = lf; else try { version = Mc.InstallForge(mc, cb); } catch (Exception e) { if (lf == null) throw new Exception("Forge kurulamadı: " + e.Message); App.Log("Forge güncellenemedi, kurulu sürüm kullanılacak: " + e.Message); version = lf; }
                }
                else if (loader == "optifine" && App.McSupportsOptifine(mc))
                {
                    var lo = Mc.FindInstalledOptifine(installed, mc);
                    if (lo != null && !repair) version = lo; else try { version = Mc.InstallOptifine(mc, cb); } catch (Exception e) { if (lo != null) { App.Log("OptiFine güncellenemedi, kurulu sürüm kullanılacak: " + e.Message); version = lo; } else App.Log("UYARI: OptiFine kurulamadı, Vanilla açılıyor: " + e.Message); }
                }
            }
            if (loader is "optifine" or "forge") try { Mc.EnsureNatives(version, mc); } catch (Exception e) { App.Log("UYARI: natives hazırlanamadı: " + e.Message); }
            var gd = App.InstanceDir(inst); foreach (var s in new[] { "mods", "resourcepacks", "shaderpacks", "saves" }) Directory.CreateDirectory(Path.Combine(gd, s));
            if (useFabric) try { Directory.CreateDirectory(Path.Combine(gd, "config")); App.WriteJson(Path.Combine(gd, "config", "riven-tag.json"), new JsonObject { ["self"] = new JsonObject { ["uuid"] = auth.uuid, ["name"] = auth.user }, ["friends"] = Friends.Badges() }); InstallTagJar(inst); } catch (Exception e) { App.Log("Riven Tag eklenemedi (oyun yine de başlıyor): " + e.Message); }
            try { InstallTheme(inst, gd); } catch (Exception e) { App.Log("Riven teması kurulamadı (oyun yine de başlıyor): " + e.Message); }
            try { InstallSkinPack(inst, gd); } catch (Exception e) { App.Log("Skin oyuna aktarılamadı (oyun yine de başlıyor): " + e.Message); }
            try { Skins.SyncMojang(); } catch (Exception e) { App.Log("Skin Mojang hesabına yüklenemedi (oyun yine de başlıyor): " + e.Message); }
            var ram = (int)inst["ram"]; var cmd = Mc.BuildCommand(version, new Mc.Opts(auth.user, auth.uuid, auth.token, gd, new[] { $"-Xmx{ram}M", $"-Xms{Math.Min(ram, 2048)}M" }.Concat(App.JvmFast).ToArray()));
            if (!string.IsNullOrWhiteSpace(quickPlayServer)) { cmd.Add("--quickPlayMultiplayer"); cmd.Add(quickPlayServer); }
            if (cmd[0] == "java" && !File.Exists("/usr/bin/java") && !Environment.GetEnvironmentVariable("PATH").Split(Path.PathSeparator).Any(d => File.Exists(Path.Combine(d, "java")) || File.Exists(Path.Combine(d, "java.exe"))))
                throw new Exception($"{mc} için Java bulunamadı. 'Onar' ile sürümü yeniden kur (Java otomatik indirilir) veya Java yükle.");
            lock (App.DataLock) { var items = App.LoadInstances(); foreach (var it in items.OfType<JsonObject>()) if ((string)it["id"] == iid) it["last_played"] = Now(); App.WriteJson(App.InstancesFile, items); }
            App.Status = "Oyun çalışıyor: " + name; App.ProgValue = 0; App.ProgMax = 1; App.Log($"Başlatılıyor: {name} ({version}) - {auth.user}");
            lock (LaunchLock) { App.Running[iid] = 0; App.RunStarted[iid] = DateTime.UtcNow; App.Preparing = null; }
            var runStart = DateTime.UtcNow; var runLines = new List<string>();
            int rc = Native.Run(cmd, gd, l => { lock (runLines) { runLines.Add(l); if (runLines.Count > 500) runLines.RemoveAt(0); } App.Log($"[{name}] {l}"); }, pid => { lock (LaunchLock) App.Running[iid] = pid; });
            App.Log($"{name} kapandı (çıkış kodu {rc}).");
            List<string> tail; lock (runLines) tail = runLines.ToList();
            Crash.FromRun(inst, gd, rc, runStart, tail);
        }
        catch (Exception e) { App.Log($"HATA ({name}): {e.Message}"); App.Status = "Hata, konsola bak"; Crash.FromError(inst, e.Message); }
        finally
        {
            lock (LaunchLock) { App.Running.Remove(iid); App.RunStarted.Remove(iid); if (App.Preparing == iid) App.Preparing = null; }
            if (App.Running.Count == 0 && App.Preparing == null && !App.Status.StartsWith("Hata")) { App.Status = "Hazır"; App.ProgValue = 0; App.ProgMax = 1; }
            if (Crash.PendingName(iid) != null) App.Status = "Oyun çöktü: " + name;
        }
    }
}

public static class Skins
{
    static readonly string Dir = Path.Combine(App.Home, "skins"), Lib = Path.Combine(App.Home, "skinlib"), LibIdx = Path.Combine(App.Home, "skinlib.json");
    public static string File_(string id) => Path.Combine(Lib, (Regex.IsMatch(id ?? "", "^[a-f0-9]{10}$") ? id : throw new ApiError("Geçersiz skin.")) + ".png");
    static JsonArray Load() => App.ReadJson(LibIdx, new JsonArray()) as JsonArray;
    public static bool ValidPng(byte[] d) => d.Length is > 8 and < 200_000 && d[0] == 0x89 && d[1] == 'P' && Native.PngSize(d, out var w, out var h) && w == 64 && (h == 64 || h == 32);
    public static JsonObject Add(string name, byte[] data, bool activate = false)
    {
        if (!ValidPng(data)) throw new ApiError("Skin 64x64 (veya 64x32) bir PNG olmalı.");
        var d64 = Native.SkinTo64(data) ?? data; var id = Guid.NewGuid().ToString("N")[..10]; Directory.CreateDirectory(Lib); File.WriteAllBytes(File_(id), d64);
        var item = new JsonObject { ["id"] = id, ["name"] = name.Length > 40 ? name[..40] : name, ["slim"] = Native.IsSlim(d64) };
        lock (App.DataLock) { var a = Load(); a.Add(item.DeepClone()); App.WriteJson(LibIdx, a); if (activate) { App.Cfg["skin_active"] = id; App.SaveCfg(); } }
        return item;
    }
    public static JsonObject Public()
    {
        var items = new JsonArray(); foreach (var i in Load().OfType<JsonObject>()) if (File.Exists(File_((string)i["id"]))) items.Add(new JsonObject { ["id"] = (string)i["id"], ["name"] = (string)i["name"] ?? "Skin", ["slim"] = (bool?)i["slim"] == true });
        var act = App.CfgStr("skin_active", null); return new JsonObject { ["items"] = items, ["active"] = items.Any(i => (string)i["id"] == act) ? act : null };
    }
    public static byte[] ActiveBytes() { var a = App.CfgStr("skin_active", null); return a != null && File.Exists(File_(a)) ? File.ReadAllBytes(File_(a)) : null; }
    public static void Delete(string id)
    { lock (App.DataLock) { App.WriteJson(LibIdx, new JsonArray(Load().Where(i => (string)i["id"] != id).Select(i => i.DeepClone()).ToArray())); try { File.Delete(File_(id)); } catch { } if (App.CfgStr("skin_active") == id) { App.Cfg.Remove("skin_active"); App.SaveCfg(); } } }
    public static byte[] DataUrl(string raw)
    { if (!(raw ?? "").StartsWith("data:image/png;base64,")) throw new ApiError("Skin bir PNG dosyası olmalı."); try { return Convert.FromBase64String(raw.Split(',', 2)[1]); } catch { throw new ApiError("Geçersiz dosya."); } }
    public static (string uuid, string name) LookupUuid(string name)
    {
        try { var d = Net.Json("https://api.mojang.com/users/profiles/minecraft/" + Uri.EscapeDataString(name)); var r = (string)d?["id"]; if (r == null || !Regex.IsMatch(r, "^[0-9a-fA-F]{32}$")) throw new ApiError($"\"{name}\" adında bir Minecraft hesabı bulunamadı.");
            return ($"{r[..8]}-{r[8..12]}-{r[12..16]}-{r[16..20]}-{r[20..]}", (string)d["name"] ?? name); }
        catch (HttpRequestException e) when ((int?)e.StatusCode is 404 or 204) { throw new ApiError($"\"{name}\" adında bir Minecraft hesabı bulunamadı."); }
        catch (HttpRequestException e) { throw new ApiError($"Mojang'a ulaşılamadı: {e.Message}", 502); }
    }
    public static byte[] Fetch(string name)
    {
        if (!Regex.IsMatch(name, @"^\w{3,16}$")) return null; Directory.CreateDirectory(Dir); var cache = Path.Combine(Dir, name.ToLower() + ".png"); var miss = Path.Combine(Dir, name.ToLower() + ".none");
        if (File.Exists(cache) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(cache)).TotalDays < 1) return File.ReadAllBytes(cache); if (File.Exists(miss) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(miss)).TotalHours < 1) return null;
        try
        {
            var uid = LookupUuid(name).uuid.Replace("-", ""); var prof = Net.Json($"https://sessionserver.mojang.com/session/minecraft/profile/{uid}");
            var tex = JsonNode.Parse(Convert.FromBase64String((string)prof["properties"].AsArray().First(p => (string)p["name"] == "textures")["value"]))["textures"]["SKIN"]["url"].ToString();
            if (!Regex.IsMatch(tex, @"^https?://textures\.minecraft\.net/texture/[0-9a-f]+$")) throw new Exception("beklenmeyen skin adresi"); var d = Net.Bytes(tex, 200_000); File.WriteAllBytes(cache, d); return d;
        }
        catch { File.WriteAllText(miss, ""); return null; }
    }
    public static void SyncAsync() => Task.Run(() => { try { SyncMojang(); } catch (Exception e) { App.Log("Skin eşitlenemedi: " + e.Message); } });
    public static void SyncMojang() { if (Auth.Data == null) return; var b = ActiveBytes(); if (b != null && App.CfgStr("skin_synced") != App.CfgStr("skin_active")) { Upload(b, Native.IsSlim(b)); App.Cfg["skin_synced"] = App.CfgStr("skin_active"); App.SaveCfg(); } }
    public static void Upload(byte[] data, bool slim)
    {
        if (Auth.Data == null) throw new ApiError("Bunun için Microsoft hesabıyla giriş yapmalısın."); var auth = Auth.Current();
        var form = new MultipartFormDataContent { { new StringContent(slim ? "slim" : "classic"), "variant" } }; var fc = new ByteArrayContent(data); fc.Headers.ContentType = new("image/png"); form.Add(fc, "file", "skin.png");
        using var r = Net.Send(Net.Req("https://api.minecraftservices.com/minecraft/profile/skins", HttpMethod.Post, form, ("Authorization", "Bearer " + auth.token)), ok: false).GetAwaiter().GetResult();
        if (!r.IsSuccessStatusCode) throw new ApiError($"Mojang skin'i kabul etmedi ({(int)r.StatusCode}).", 502);
    }
}

public static class Friends
{
    public static JsonArray List() => new JsonArray((App.Cfg["friends"] as JsonArray ?? new()).OfType<JsonObject>().Where(f => f["uuid"] != null && f["name"] != null).Select(f => (JsonNode)new JsonObject { ["uuid"] = (string)f["uuid"], ["name"] = (string)f["name"], ["offline_uuid"] = (string)f["offline_uuid"] ?? Native.OfflineUuid((string)f["name"]), ["premium"] = (bool?)f["premium"] ?? true }).ToArray());
    public static JsonArray Badges() { var o = new JsonArray(); foreach (var f in List().OfType<JsonObject>()) { o.Add(new JsonObject { ["uuid"] = (string)f["uuid"], ["name"] = (string)f["name"] }); if ((string)f["offline_uuid"] != (string)f["uuid"]) o.Add(new JsonObject { ["uuid"] = (string)f["offline_uuid"], ["name"] = (string)f["name"] }); } return o; }
    public static JsonObject Add(string name, bool offline)
    {
        name = (name ?? "").Trim(); if (!Regex.IsMatch(name, @"^\w{3,16}$")) throw new ApiError("Minecraft kullanıcı adı 3-16 karakter olmalı (harf, rakam, _).");
        (string uuid, string name) found = default; bool premium = false;
        if (!offline) try { found = Skins.LookupUuid(name); premium = true; } catch (ApiError e) when (e.Code == 400) { }
        if (found.uuid == null) found = (Native.OfflineUuid(name), name);
        var items = List(); if (items.Any(f => (string)f["uuid"] == found.uuid)) return new JsonObject { ["friends"] = items, ["added"] = false };
        items.Add(new JsonObject { ["uuid"] = found.uuid, ["name"] = found.name, ["premium"] = premium, ["offline_uuid"] = Native.OfflineUuid(found.name) }); Save(items);
        return new JsonObject { ["friends"] = items, ["added"] = true, ["premium"] = premium };
    }
    public static JsonArray Remove(string uuid) { var a = new JsonArray(List().Where(f => (string)f["uuid"] != uuid).Select(f => f.DeepClone()).ToArray()); Save(a); return a; }
    static void Save(JsonArray a) { App.Cfg["friends"] = a.DeepClone(); App.SaveCfg(); }
}

// ---- Discord Rich Presence (IPC)
public static class Discord
{
    const string AppId = "1565020555407659108";   // Discord uygulama kimliği (sabit, kullanıcı girmez)
    public static bool Connected; public static string Error = "";
    static Stream pipe; static string connectedId;
    public static JsonObject Cfg() { var d = App.Cfg["discord"] as JsonObject ?? new(); return new JsonObject { ["enabled"] = (bool?)d["enabled"] ?? true, ["client_id"] = AppId, ["show_name"] = (bool?)d["show_name"] ?? true }; }
    public static JsonObject Status() { var c = Cfg(); c["connected"] = Connected; c["error"] = Error; return c; }
    public static JsonObject Set(JsonObject b)
    {
        var d = Cfg(); foreach (var k in new[] { "enabled", "show_name" }) if (b.ContainsKey(k)) d[k] = (bool)b[k];
        d.Remove("connected"); d.Remove("error"); App.Cfg["discord"] = d; App.SaveCfg(); Close(); return Status();
    }
    static void Close() { try { pipe?.Dispose(); } catch { } pipe = null; Connected = false; }
    static void Frame(int op, JsonNode j) { var p = Encoding.UTF8.GetBytes(j.ToJsonString()); var h = new byte[8]; BitConverter.GetBytes(op).CopyTo(h, 0); BitConverter.GetBytes(p.Length).CopyTo(h, 4); pipe.Write(h); pipe.Write(p); pipe.Flush(); }
    static void ReadFrame() { var h = new byte[8]; pipe.ReadExactly(h); var n = BitConverter.ToInt32(h, 4); var b = new byte[n]; pipe.ReadExactly(b); }
    static bool Open(string cid)
    {
        for (int i = 0; i < 10; i++)
        {
            try
            {
                if (OperatingSystem.IsWindows()) { var p = new NamedPipeClientStream(".", $"discord-ipc-{i}", PipeDirection.InOut); p.Connect(300); pipe = p; }
                else { var dir = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") ?? "/tmp"; var s = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified); s.Connect(new UnixDomainSocketEndPoint(Path.Combine(dir, $"discord-ipc-{i}"))); pipe = new NetworkStream(s, true); }
                Frame(0, new JsonObject { ["v"] = 1, ["client_id"] = cid }); ReadFrame(); connectedId = cid; return true;
            }
            catch { Close(); }
        }
        return false;
    }
    public static void Start() => Task.Run(() =>
    {
        long start = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        while (true)
        {
            try
            {
                var c = Cfg(); if (!(bool)c["enabled"] || (string)c["client_id"] == "") { if (Connected) Close(); Error = (string)c["client_id"] == "" ? "Uygulama kimliği girilmemiş." : ""; Thread.Sleep(5000); continue; }
                if (!Connected || connectedId != (string)c["client_id"]) { Close(); if (!Open((string)c["client_id"])) { Error = "Discord açık değil."; Thread.Sleep(15000); continue; } Connected = true; Error = ""; }
                var running = App.Running.Keys.FirstOrDefault(); var act = new JsonObject { ["assets"] = new JsonObject { ["large_image"] = "riven", ["large_text"] = App.Name } };
                if (running != null) { var inst = App.GetInstance(running); act["details"] = (bool)c["show_name"] ? $"Oynuyor: {(string)inst["name"]}" : "Minecraft oynuyor"; act["state"] = (string)inst["mc_version"]; act["timestamps"] = new JsonObject { ["start"] = new DateTimeOffset(App.RunStarted.GetValueOrDefault(running, DateTime.UtcNow)).ToUnixTimeSeconds() }; }
                else { act["details"] = "Launcher'da"; act["timestamps"] = new JsonObject { ["start"] = start }; }
                Frame(1, new JsonObject { ["cmd"] = "SET_ACTIVITY", ["args"] = new JsonObject { ["pid"] = Environment.ProcessId, ["activity"] = act }, ["nonce"] = Guid.NewGuid().ToString() }); ReadFrame();
            }
            catch (Exception e) { Close(); Error = e.Message; }
            Thread.Sleep(15000);
        }
    });
}

// ---- FPS Boost
public static class Fps
{
    public static readonly (string slug, string title, string desc)[] Mods = {
        ("fabric-api", "Fabric API", "Modların çalışması için gereken temel kütüphane"), ("sodium", "Sodium", "Çizim motorunu baştan yazar, en büyük FPS artışı"),
        ("lithium", "Lithium", "Oyun mantığını hızlandırır (mob yapay zekâsı, fizik)"), ("ferrite-core", "FerriteCore", "RAM kullanımını ciddi şekilde azaltır"),
        ("modernfix", "ModernFix", "Açılışı hızlandırır, bellek sorunlarını giderir"), ("entityculling", "Entity Culling", "Görünmeyen yaratıkları hiç çizmez"),
        ("immediatelyfast", "ImmediatelyFast", "Arayüz ve yazı çizimini hızlandırır"), ("moreculling", "More Culling", "Görünmeyen blok yüzeylerini çizmez"),
        ("dynamic-fps", "Dynamic FPS", "Oyun arka plandayken kaynak kullanımını düşürür"), ("sodium-extra", "Sodium Extra", "Sodium için ek grafik ayarları"), ("krypton", "Krypton", "Çok oyunculu bağlantıyı hafifletir") };
    static string status = "idle", instance, message = ""; static readonly List<JsonObject> steps = new(); static readonly object L = new();
    public static JsonObject Snapshot() { lock (L) return new JsonObject { ["status"] = status, ["instance"] = instance, ["message"] = message, ["steps"] = new JsonArray(steps.Select(s => (JsonNode)s.DeepClone()).ToArray()) }; }
    public static JsonObject Start()
    {
        lock (L) { if (status == "running") return Snapshot(); status = "running"; message = ""; steps.Clear(); foreach (var m in Mods) steps.Add(new JsonObject { ["slug"] = m.slug, ["title"] = m.title, ["desc"] = m.desc, ["state"] = "wait", ["detail"] = "" }); }
        JsonObject inst;
        lock (App.DataLock) { var items = App.LoadInstances(); inst = items.OfType<JsonObject>().FirstOrDefault(i => (string)i["name"] == "FPS BOOST" && (string)i["mc_version"] == "1.21.11" && (string)i["loader"] == "fabric"); }
        inst ??= Instances.Create("FPS BOOST", "1.21.11", "fabric", 0, null); instance = (string)inst["id"];
        Task.Run(() =>
        {
            try { foreach (var st in steps) { st["state"] = "installing"; try { var r = Content.Install(inst, "mod", (string)st["slug"]); st["state"] = "ok"; st["detail"] = (bool)r["skipped"] ? "zaten kurulu" : ""; } catch (Exception e) { st["state"] = "error"; st["detail"] = e.Message; } }
                lock (L) { status = steps.Any(s => (string)s["state"] == "error") ? "partial" : "done"; } }
            catch (Exception e) { lock (L) { status = "error"; message = e.Message; } }
        });
        return Snapshot();
    }
}

// ---- Guncelleme (GitHub surumleri): Windows Setup.exe, Linux .deb
public static class Updater
{
    public static readonly JsonObject State = new() { ["state"] = "idle", ["version"] = "", ["progress"] = 0.0, ["message"] = "" };
    static readonly object L = new(); static string readyFile;
    static string Suffix => OperatingSystem.IsWindows() ? "Setup.exe" : ".deb";
    public static void Cycle(bool auto = true) => Task.Run(() =>
    {
        if (!Monitor.TryEnter(L)) return;
        try
        {
            if ((string)State["state"] is "downloading" or "ready" or "waiting" or "installing") return; State["state"] = "checking"; State["message"] = "";
            var rel = Net.Json($"https://api.github.com/repos/{App.UpdateRepo}/releases/latest", ("Accept", "application/vnd.github+json")); var tag = ((string)rel["tag_name"] ?? "").TrimStart('v');
            var asset = rel["assets"]?.AsArray().FirstOrDefault(a => ((string)a["name"]).EndsWith(Suffix));
            if (asset == null || App.CmpVer(tag, App.Version) <= 0) { State["state"] = "idle"; return; }
            State["version"] = tag; var url = (string)asset["browser_download_url"]; if (!url.StartsWith("https://github.com/")) throw new Exception("beklenmeyen adres");
            if (!auto) { State["state"] = "available"; return; }
            State["state"] = "downloading"; App.Log($"Yeni launcher sürümü bulundu: {tag}, indiriliyor..."); var dest = Path.Combine(App.Home, "update", (string)asset["name"]); long got = 0, size = (long?)asset["size"] ?? 1;
            Net.Download(url, dest, null, null, n => { got += n; State["progress"] = (double)got / size; }).GetAwaiter().GetResult();
            readyFile = dest; State["progress"] = 1.0; State["state"] = "ready"; State["message"] = OperatingSystem.IsWindows() ? "" : $"Kurmak için: sudo dpkg -i \"{dest}\"";
            App.Log($"Sürüm {tag} indirildi.");
            if (OperatingSystem.IsWindows()) AutoInstall();   // Windows: otomatik kur (oyun açıksa kapanınca)
        }
        catch (Exception e) { State["state"] = "error"; State["message"] = e.Message; State["progress"] = 0.0; App.Log("Güncelleme kontrolü başarısız: " + e.Message); }
        finally { Monitor.Exit(L); }
    });
    static bool installing;
    /// <summary>Oyun açıkken bekler, oyun kapanınca kurar.</summary>
    static void AutoInstall() => Task.Run(async () =>
    {
        bool waited = false;
        while (true) { bool busy; try { busy = App.Running.Count > 0; } catch { busy = false; } if (!busy) break; if (!waited) { waited = true; State["state"] = "waiting"; } await Task.Delay(3000); }
        InstallNow();
    });
    /// <summary>Hazır güncellemeyi kurar ve launcher'ı kapatır; kurucu bitince launcher yeniden açılır.</summary>
    public static void InstallNow()
    {
        if (readyFile == null || !File.Exists(readyFile)) throw new ApiError("Kurulacak bir güncelleme hazır değil.");
        if (installing) return; installing = true;
        try
        {
            State["state"] = "installing";
            if (OperatingSystem.IsWindows())
            {
                // /VERYSILENT: hiçbir kurulum penceresi açılmaz, soru sormaz. Kurucu bitince RivenLauncher'ı kendisi açar (installer.iss).
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(readyFile, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS") { UseShellExecute = true });
                Task.Run(async () => { await Task.Delay(1200); Environment.Exit(0); });
            }
            else
            {
                var f = readyFile;
                Task.Run(() =>
                {
                    try
                    {
                        using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("pkexec", $"dpkg -i \"{f}\"") { UseShellExecute = false });
                        p.WaitForExit();
                        if (p.ExitCode != 0) throw new Exception("dpkg çıkış kodu " + p.ExitCode);
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/usr/bin/riven-launcher") { UseShellExecute = false });
                        Environment.Exit(0);
                    }
                    catch (Exception e) { installing = false; State["state"] = "ready"; State["message"] = $"Otomatik kurulamadı ({e.Message}). Elle: sudo dpkg -i \"{f}\""; App.Log("Güncelleme kurulamadı: " + e.Message); }
                });
            }
        }
        catch (Exception e) { installing = false; State["state"] = "ready"; App.Log("Güncelleme kurulamadı: " + e.Message); throw new ApiError("Kurulum başlatılamadı: " + e.Message); }
    }
}

public static class Worlds
{
    public static JsonArray List(JsonObject inst)
    {
        var a = new JsonArray(); var d = Path.Combine(App.InstanceDir(inst), "saves"); if (!Directory.Exists(d)) return a;
        foreach (var w in new DirectoryInfo(d).GetDirectories().Where(x => File.Exists(Path.Combine(x.FullName, "level.dat"))).OrderByDescending(x => x.LastWriteTimeUtc))
            { var meta = Content.WorldMeta(inst, w.Name); var pidw = (string)meta?["project_id"]; bool cf = pidw != null && pidw.StartsWith("cf:");
            a.Add(new JsonObject { ["folder"] = w.Name, ["name"] = w.Name, ["title"] = w.Name, ["source"] = cf ? "curseforge" : null, ["project_id"] = cf ? pidw[3..] : null, ["icon"] = cf ? (string)meta["icon"] : null, ["size"] = Native.DirSize(w.FullName), ["modified"] = new DateTimeOffset(w.LastWriteTimeUtc).ToUnixTimeSeconds() }); }
        return a;
    }
    public static string Dir(JsonObject inst, string folder)
    { var s = Path.GetFullPath(Path.Combine(App.InstanceDir(inst), "saves")); var p = Path.GetFullPath(Path.Combine(s, folder ?? "")); if (Path.GetDirectoryName(p) != s || !Directory.Exists(p)) throw new ApiError("Dünya bulunamadı.", 404); return p; }
}
