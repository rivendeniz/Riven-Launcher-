// Minecraft kurulum/baslatma (minecraft-launcher-lib yerine): surum, kutuphane, asset, natives, Java, Fabric, Forge, OptiFine, komut.
using System.IO.Compression;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Riven;

public static class Mc
{
    const string Manifest = "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json";
    static string OsName => OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "osx" : "linux";
    static string Dir(params string[] p) => Path.Combine(new[] { App.Shared }.Concat(p).ToArray());
    static readonly object verLock = new();

    public static List<string> ReleaseVersions()
    {
        var m = Net.Json(Manifest);
        return m["versions"].AsArray().Where(v => (string)v["type"] == "release").Select(v => (string)v["id"]).ToList();
    }
    public static HashSet<string> Installed()
    {
        var d = Dir("versions"); var r = new HashSet<string>();
        if (Directory.Exists(d)) foreach (var v in Directory.GetDirectories(d)) { var n = Path.GetFileName(v); if (File.Exists(Path.Combine(v, n + ".json"))) r.Add(n); }
        return r;
    }
    static JsonObject VersionJson(string id)
    {
        var p = Dir("versions", id, id + ".json"); return JsonNode.Parse(File.ReadAllText(p)) as JsonObject ?? throw new IOException("Sürüm dosyası bozuk: " + id);
    }
    // inheritsFrom birlestirme
    static JsonObject Resolved(string id)
    {
        var v = VersionJson(id); var parent = (string)v["inheritsFrom"]; if (parent == null) return v;
        var b = Resolved(parent);
        foreach (var kv in v.ToList()) { if (kv.Key is "libraries" or "arguments") continue; b[kv.Key] = kv.Value?.DeepClone(); }
        var libs = new JsonArray(); foreach (var l in (v["libraries"] as JsonArray) ?? new JsonArray()) libs.Add(l.DeepClone());
        foreach (var l in (b["libraries"] as JsonArray) ?? new JsonArray()) libs.Add(l.DeepClone()); b["libraries"] = libs;
        if (v["arguments"] is JsonObject va)
        {
            var ba = b["arguments"] as JsonObject ?? new JsonObject();
            foreach (var k in new[] { "game", "jvm" }) { var arr = new JsonArray(); foreach (var x in (ba[k] as JsonArray) ?? new JsonArray()) arr.Add(x.DeepClone()); foreach (var x in (va[k] as JsonArray) ?? new JsonArray()) arr.Add(x.DeepClone()); ba[k] = arr; }
            b["arguments"] = ba;
        }
        b["id"] = id; return b;
    }
    static bool RulesOk(JsonNode rules)
    {
        if (rules is not JsonArray a || a.Count == 0) return true; bool allow = false;
        foreach (var r in a)
        {
            bool match = true;
            if (r["os"] is JsonObject os) { if (os["name"] != null && (string)os["name"] != OsName) match = false; if (os["arch"] != null && (string)os["arch"] == "x86" && Environment.Is64BitOperatingSystem) match = false; }
            if (r["features"] != null) match = false;
            if (match) allow = (string)r["action"] == "allow";
        }
        return allow;
    }
    static string MavenPath(string name, string classifier = null)
    {
        var p = name.Split(':'); var ext = "jar"; if (p[^1].Contains('@')) { var x = p[^1].Split('@'); p[^1] = x[0]; ext = x[1]; }
        var cl = classifier ?? (p.Length > 3 ? p[3] : null);
        return $"{p[0].Replace('.', '/')}/{p[1]}/{p[2]}/{p[1]}-{p[2]}{(cl != null ? "-" + cl : "")}.{ext}";
    }

    // ---------- kurulum
    public static void InstallVersion(string mc, Action<string, double, double> prog = null)
    {
        void P(string s, double v = 0, double m = 1) { App.Status = s; App.ProgValue = v; App.ProgMax = m; prog?.Invoke(s, v, m); }
        P("Sürüm bilgisi alınıyor...");
        var vp = Dir("versions", mc, mc + ".json");
        if (!File.Exists(vp))
        {
            var e = Net.Json(Manifest)["versions"].AsArray().FirstOrDefault(x => (string)x["id"] == mc) ?? throw new ApiError($"Sürüm bulunamadı: {mc}");
            Net.Download((string)e["url"], vp).GetAwaiter().GetResult();
        }
        var v = Resolved(mc); var jobs = new List<(string url, string dest, string sha1, long size)>();
        var client = v["downloads"]?["client"]; if (client != null) jobs.Add(((string)client["url"], Dir("versions", mc, mc + ".jar"), (string)client["sha1"], (long)client["size"]));
        var natives = new List<(string jar, JsonNode extract)>();
        foreach (var lib in v["libraries"].AsArray())
        {
            if (!RulesOk(lib["rules"])) continue; var name = (string)lib["name"]; var art = lib["downloads"]?["artifact"]; var baseUrl = (string)lib["url"] ?? "https://libraries.minecraft.net/";
            if (art != null && (string)art["url"] != "") jobs.Add(((string)art["url"], Dir("libraries", (string)art["path"]), (string)art["sha1"], (long?)art["size"] ?? 0));
            else if (art == null && lib["natives"] == null) { var rel = MavenPath(name); jobs.Add((baseUrl + rel, Dir("libraries", rel), null, 0)); }
            if (lib["natives"]?[OsName] is JsonNode nk)
            {
                var cl = ((string)nk).Replace("${arch}", Environment.Is64BitOperatingSystem ? "64" : "32"); var na = lib["downloads"]?["classifiers"]?[cl];
                if (na != null) { var dest = Dir("libraries", (string)na["path"]); jobs.Add(((string)na["url"], dest, (string)na["sha1"], (long)na["size"])); natives.Add((dest, lib["extract"])); }
            }
        }
        // asset indeksi
        var ai = v["assetIndex"]; var idxPath = Dir("assets", "indexes", (string)ai["id"] + ".json");
        if (!File.Exists(idxPath)) Net.Download((string)ai["url"], idxPath, (string)ai["sha1"]).GetAwaiter().GetResult();
        var objs = (JsonNode.Parse(File.ReadAllText(idxPath))["objects"] as JsonObject);
        bool legacy = (bool?)JsonNode.Parse(File.ReadAllText(idxPath))["map_to_resources"] == true || (string)ai["id"] == "pre-1.6";
        foreach (var kv in objs) { var h = (string)kv.Value["hash"]; var sub = h[..2]; jobs.Add(($"https://resources.download.minecraft.net/{sub}/{h}", Dir("assets", "objects", sub, h), h, (long)kv.Value["size"])); }
        if (v["logging"]?["client"]?["file"] is JsonNode lf) jobs.Add(((string)lf["url"], Dir("assets", "log_configs", (string)lf["id"]), (string)lf["sha1"], 0));
        // eksik/bozuk olanlari paralel indir
        var todo = jobs.Where(j => !File.Exists(j.dest) || (j.size > 0 && new FileInfo(j.dest).Length != j.size)).DistinctBy(j => j.dest).ToList();
        int done = 0; P("İndiriliyor...", 0, Math.Max(todo.Count, 1));
        var err = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(todo, new ParallelOptions { MaxDegreeOfParallelism = 16 }, j =>
        {
            for (int t = 0; t < 3; t++) { try { Net.Download(j.url, j.dest, j.sha1 != null && j.sha1.Length == 40 ? j.sha1 : null).GetAwaiter().GetResult(); break; } catch (Exception ex) { if (t == 2) err.Add($"{Path.GetFileName(j.dest)}: {ex.Message}"); } }
            var d = Interlocked.Increment(ref done); App.ProgValue = d; App.ProgMax = Math.Max(todo.Count, 1); prog?.Invoke("İndiriliyor...", d, Math.Max(todo.Count, 1));
        });
        if (!err.IsEmpty) throw new IOException($"{err.Count} dosya indirilemedi (ilk hata: {err.First()})");
        // eski surumlerde asset'ler resources/ altina acilir
        if (legacy) foreach (var kv in objs) { var h = (string)kv.Value["hash"]; var dst = Dir("assets", "virtual", "legacy", kv.Key); if (!File.Exists(dst)) { Directory.CreateDirectory(Path.GetDirectoryName(dst)); File.Copy(Dir("assets", "objects", h[..2], h), dst); } }
        ExtractNatives(mc, natives);
        EnsureJava(v);
        P("Hazır");
    }
    static void ExtractNatives(string id, List<(string jar, JsonNode extract)> natives)
    {
        var nd = Dir("versions", id, "natives"); Directory.CreateDirectory(nd);
        foreach (var (jar, ex) in natives)
        {
            var excl = (ex?["exclude"] as JsonArray)?.Select(x => (string)x).ToList() ?? new();
            using var z = ZipFile.OpenRead(jar);
            foreach (var e in z.Entries) { if (e.Length == 0 || excl.Any(x => e.FullName.StartsWith(x))) continue; e.ExtractToFile(Path.Combine(nd, Path.GetFileName(e.FullName)), true); }
        }
    }
    // Forge/OptiFine gibi sonradan eklenen surumlerde natives'i yeniden cikarmak icin: ana surumu yeniden kur.
    public static void EnsureNatives(string versionId, string mc) { var nd = Dir("versions", mc, "natives"); if (!Directory.Exists(nd) || !Directory.EnumerateFiles(nd).Any()) InstallVersion(mc); }

    // ---------- Java (Mojang runtime)
    static string RuntimePlatform => OperatingSystem.IsWindows() ? (Environment.Is64BitOperatingSystem ? "windows-x64" : "windows-x86")
        : System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64 ? "linux-arm64" : "linux";
    public static string JavaExe(string component)
    {
        var bin = Dir("runtime", component, RuntimePlatform, component, "bin", OperatingSystem.IsWindows() ? "javaw.exe" : "java");
        return File.Exists(bin) ? bin : null;
    }
    static void EnsureJava(JsonObject v)
    {
        var comp = (string)v["javaVersion"]?["component"]; if (comp == null || JavaExe(comp) != null) return;
        App.Status = "Java indiriliyor..."; App.Log($"Java çalışma zamanı indiriliyor: {comp}");
        var all = Net.Json("https://launchermeta.mojang.com/v1/products/java-runtime/2ec0cc96c44e5a76b9c8b7c39df7210883d12871/all.json");
        var url = (string)all[RuntimePlatform]?[comp]?[0]?["manifest"]?["url"]; if (url == null) { App.Log($"Bu platform için Mojang Java'sı yok ({comp}); sistem Java'sı kullanılacak."); return; }
        var files = Net.Json(url)["files"] as JsonObject; var root = Dir("runtime", comp, RuntimePlatform, comp);
        var list = files.Where(f => (string)f.Value["type"] == "file").ToList(); int n = 0;
        foreach (var d in files.Where(f => (string)f.Value["type"] == "directory")) Directory.CreateDirectory(Path.Combine(root, d.Key));
        Parallel.ForEach(list, new ParallelOptions { MaxDegreeOfParallelism = 12 }, f =>
        {
            var raw = f.Value["downloads"]["raw"]; var dest = Path.Combine(root, f.Key);
            Net.Download((string)raw["url"], dest, (string)raw["sha1"]).GetAwaiter().GetResult();
            if (!OperatingSystem.IsWindows() && (bool?)f.Value["executable"] == true) File.SetUnixFileMode(dest, (UnixFileMode)0b111_101_101);
            App.ProgValue = Interlocked.Increment(ref n); App.ProgMax = list.Count;
        });
        File.WriteAllText(Path.Combine(Dir("runtime", comp, RuntimePlatform), ".version"), "ok");
    }
    public static string FindJava(JsonObject v)
    {
        var comp = (string)v["javaVersion"]?["component"]; var j = comp != null ? JavaExe(comp) : null; if (j != null) return j;
        foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)) { var p = Path.Combine(d, OperatingSystem.IsWindows() ? "java.exe" : "java"); if (File.Exists(p)) return p; }
        return null;
    }

    // ---------- Fabric
    public static string LatestFabricLoader()
    {
        var l = Net.Json("https://meta.fabricmc.net/v2/versions/loader").AsArray(); return (string)(l.FirstOrDefault(x => (bool?)x["stable"] == true) ?? l[0])["version"];
    }
    public static string InstallFabric(string mc, string loader, Action<string, double, double> prog)
    {
        InstallVersion(mc, prog); var id = $"fabric-loader-{loader}-{mc}";
        var p = Dir("versions", id, id + ".json");
        if (!File.Exists(p)) Net.Download($"https://meta.fabricmc.net/v2/versions/loader/{mc}/{loader}/profile/json", p).GetAwaiter().GetResult();
        FetchLoaderLibs(id); return id;
    }
    // Fabric/Forge kutuphaneleri (url + maven adi) indirilir.
    static void FetchLoaderLibs(string id)
    {
        foreach (var lib in VersionJson(id)["libraries"].AsArray())
        {
            if (!RulesOk(lib["rules"])) continue; var art = lib["downloads"]?["artifact"]; string rel, url;
            if (art != null) { rel = (string)art["path"]; url = (string)art["url"]; } else { rel = MavenPath((string)lib["name"]); url = ((string)lib["url"] ?? "https://libraries.minecraft.net/") + rel; }
            var dest = Dir("libraries", rel); if (!string.IsNullOrEmpty(url) && !File.Exists(dest)) Net.Download(url, dest, (string)art?["sha1"]).GetAwaiter().GetResult();
        }
    }
    public static string FindInstalledFabric(IEnumerable<string> ids, string mc) =>
        ids.Where(i => i.StartsWith("fabric-loader-") && i.EndsWith("-" + mc)).OrderBy(i => App.VerTuple(i.Split('-')[2]), Comparer<int[]>.Create((a, b) => App.CmpVer(string.Join('.', a), string.Join('.', b)))).LastOrDefault();

    // ---------- Forge
    public static string ForgeVersion(string mc)
    {
        var promos = Net.Json("https://files.minecraftforge.net/net/minecraftforge/forge/promotions_slim.json")["promos"] as JsonObject;
        return (string)(promos[$"{mc}-recommended"] ?? promos[$"{mc}-latest"]);
    }
    public static bool ForgeAvailable(string mc) { try { return ForgeVersion(mc) != null; } catch { return false; } }
    // Forge surum kimlikleri: 1.20.1-forge-47.2.0 / 1.12.2-forge1.12.2-14.23.5.2860 (buyuk-kucuk harf fark etmez).
    // Onceden i.Contains(mc) kullaniliyordu: "1.20" icin "1.20.1-forge-..." da eslesiyordu. Simdi tam "<mc>-" oneki aranir.
    static bool IsForgeOf(string id, string mc) => id.StartsWith(mc + "-", StringComparison.Ordinal) && id.IndexOf("forge", StringComparison.OrdinalIgnoreCase) > 0;
    static int[] IdNums(string id, string mc) => Regex.Matches(id.Substring(Math.Min(id.Length, mc.Length + 1)), @"\d+").Select(m => int.TryParse(m.Value, out var n) ? n : 0).ToArray();
    static int CmpNums(int[] a, int[] b) { for (int i = 0; i < Math.Max(a.Length, b.Length); i++) { int c = (i < a.Length ? a[i] : 0).CompareTo(i < b.Length ? b[i] : 0); if (c != 0) return c; } return 0; }
    public static string FindInstalledForge(IEnumerable<string> ids, string mc) =>
        ids.Where(i => IsForgeOf(i, mc)).OrderBy(i => IdNums(i, mc), Comparer<int[]>.Create(CmpNums)).LastOrDefault();
    // Windows'ta Mojang Java'si javaw.exe doner; yukleyici icin java.exe kullan ki cikti konsola dussun.
    static string InstallerJava(string java)
    {
        try { if (java != null && OperatingSystem.IsWindows() && Path.GetFileName(java).Equals("javaw.exe", StringComparison.OrdinalIgnoreCase)) { var j = Path.Combine(Path.GetDirectoryName(java), "java.exe"); if (File.Exists(j)) return j; } } catch { }
        return java;
    }
    public static string InstallForge(string mc, Action<string, double, double> prog)
    {
        var fv = ForgeVersion(mc) ?? throw new ApiError($"{mc} için Forge sürümü bulunamadı.");
        InstallVersion(mc, prog); var full = $"{mc}-{fv}"; var jar = Path.Combine(App.Home, "tmp", $"forge-{full}-installer.jar");
        App.Status = "Forge indiriliyor..."; Net.Download($"https://maven.minecraftforge.net/net/minecraftforge/forge/{full}/forge-{full}-installer.jar", jar).GetAwaiter().GetResult();
        var lp = Dir("launcher_profiles.json"); if (!File.Exists(lp)) { Directory.CreateDirectory(App.Shared); File.WriteAllText(lp, "{\"profiles\":{}}"); }
        var before = Installed(); var java = InstallerJava(FindJava(Resolved(mc))) ?? "java";
        App.Status = "Forge kuruluyor (birkaç dakika sürebilir)..."; App.Log("Forge yükleyicisi çalışıyor...");
        var tail = new List<string>();
        int rc = Native.Run(new[] { java, "-jar", jar, "--installClient", App.Shared }, App.Shared, l => { App.Log("[forge] " + l); lock (tail) { if (!string.IsNullOrWhiteSpace(l)) tail.Add(l.Trim()); if (tail.Count > 6) tail.RemoveAt(0); } });
        try { File.Delete(jar); } catch { }
        var added = Installed().Except(before).FirstOrDefault(i => IsForgeOf(i, mc)) ?? FindInstalledForge(Installed(), mc);
        if (rc != 0 || added == null) { string why; lock (tail) why = string.Join(" | ", tail.TakeLast(2)); throw new IOException($"Forge yükleyicisi başarısız (kod {rc}).{(why.Length > 0 ? " Son çıktı: " + why : "")}"); }
        return added;
    }

    // ---------- OptiFine (1.8 - 1.13): launchwrapper + tweak sinifi ile surum dosyasi uretir
    // Yama adlari: G5, G6_pre1, L5, I7, J1... Harf + sayi olarak siralanir (G10 > G9); "pre" olanlar en sona dusurulur.
    static string PatchKey(string p) { p = p ?? ""; var m = Regex.Match(p, @"^([A-Za-z]+)(\d+)(.*)$"); return m.Success ? m.Groups[1].Value.ToUpperInvariant().PadLeft(3) + m.Groups[2].Value.PadLeft(4, '0') + m.Groups[3].Value : p; }
    static bool IsPre(string s) => (s ?? "").IndexOf("pre", StringComparison.OrdinalIgnoreCase) >= 0;
    public static string FindInstalledOptifine(IEnumerable<string> ids, string mc) =>
        ids.Where(i => i.StartsWith($"{mc}-OptiFine")).OrderBy(i => IsPre(i) ? 0 : 1).ThenBy(i => PatchKey(i.Substring(i.LastIndexOf('_') + 1)), StringComparer.Ordinal).LastOrDefault();
    public static string InstallOptifine(string mc, Action<string, double, double> prog)
    {
        InstallVersion(mc, prog);
        var list = Net.Json($"https://bmclapi2.bangbang93.com/optifine/{mc}") as JsonArray; if (list == null || list.Count == 0) throw new IOException("OptiFine sürümü bulunamadı.");
        var cand = list.Where(x => x?["patch"] != null && x["type"] != null).ToList(); if (cand.Count == 0) throw new IOException("OptiFine sürümü bulunamadı.");
        var stable = cand.Where(x => !IsPre((string)x["patch"]) && !IsPre((string)x["filename"] ?? "")).ToList();   // önizleme (pre) sürümlerini atla
        var e = (stable.Count > 0 ? stable : cand).OrderBy(x => PatchKey((string)x["patch"]), StringComparer.Ordinal).ThenBy(x => (string)x["type"], StringComparer.Ordinal).Last();
        var type = (string)e["type"]; var patch = (string)e["patch"]; var ver = $"{mc}_{type}_{patch}";
        var jar = Path.Combine(App.Home, "tmp", $"OptiFine_{ver}.jar"); App.Status = "OptiFine indiriliyor...";
        Net.Download($"https://bmclapi2.bangbang93.com/optifine/{mc}/{type}/{patch}", jar).GetAwaiter().GetResult();
        var id = $"{mc}-OptiFine_{type}_{patch}"; var of = Dir("libraries", "optifine", "OptiFine", ver, $"OptiFine-{ver}.jar");
        Directory.CreateDirectory(Path.GetDirectoryName(of)); File.Copy(jar, of, true);
        string lw = "launchwrapper-of-2.3"; var lwDest = Dir("libraries", "optifine", lw, "2.3", $"{lw}-2.3.jar");
        using (var z = ZipFile.OpenRead(jar)) { var ent = z.Entries.FirstOrDefault(x => x.Name.StartsWith("launchwrapper-of")); if (ent != null) { Directory.CreateDirectory(Path.GetDirectoryName(lwDest)); ent.ExtractToFile(lwDest, true); } }
        var vj = VersionJson(mc); var j = new JsonObject
        {
            ["id"] = id, ["inheritsFrom"] = mc, ["type"] = "release", ["mainClass"] = "net.minecraft.launchwrapper.Launch",
            ["libraries"] = new JsonArray { new JsonObject { ["name"] = $"optifine:OptiFine:{ver}" }, new JsonObject { ["name"] = $"optifine:{lw}:2.3" } }
        };
        if (vj["minecraftArguments"] != null) j["minecraftArguments"] = (string)vj["minecraftArguments"] + " --tweakClass optifine.OptiFineTweaker";
        else j["arguments"] = new JsonObject { ["game"] = new JsonArray { "--tweakClass", "optifine.OptiFineTweaker" } };
        App.WriteJson(Dir("versions", id, id + ".json"), j); try { File.Delete(jar); } catch { }
        // MavenPath: optifine:OptiFine:<ver> -> optifine/OptiFine/<ver>/OptiFine-<ver>.jar  (yukarida ayni yola kopyalandi)
        return id;
    }

    // ---------- komut
    public record Opts(string Username, string Uuid, string Token, string GameDir, string[] JvmArgs);
    public static List<string> BuildCommand(string id, Opts o)
    {
        var v = Resolved(id); var baseId = (string)v["inheritsFrom"] ?? id; var root = id; while (!File.Exists(Dir("versions", root, root + ".jar")) && VersionJson(root)["inheritsFrom"] != null) root = (string)VersionJson(root)["inheritsFrom"];
        var jarPath = Dir("versions", root, root + ".jar"); var cp = new List<string>(); var seen = new HashSet<string>();
        foreach (var lib in v["libraries"].AsArray())
        {
            if (!RulesOk(lib["rules"]) || lib["natives"] != null && lib["downloads"]?["artifact"] == null) continue;
            var art = lib["downloads"]?["artifact"]; var rel = art != null ? (string)art["path"] : MavenPath((string)lib["name"]);
            var key = string.Join(':', ((string)lib["name"]).Split(':').Take(2)) + (((string)lib["name"]).Split(':').Length > 3 ? ":" + ((string)lib["name"]).Split(':')[3] : "");
            if (seen.Add(key) || art != null) { var full = Dir("libraries", rel); if (File.Exists(full) && !cp.Contains(full)) cp.Add(full); }
        }
        cp.Add(jarPath); var sep = Path.PathSeparator.ToString(); var natives = Dir("versions", root, "natives");
        var assetsIdx = (string)v["assetIndex"]?["id"] ?? (string)v["assets"];
        var vars = new Dictionary<string, string>
        {
            ["auth_player_name"] = o.Username, ["version_name"] = id, ["game_directory"] = o.GameDir, ["assets_root"] = Dir("assets"), ["assets_index_name"] = assetsIdx,
            ["auth_uuid"] = o.Uuid, ["auth_access_token"] = o.Token, ["auth_session"] = o.Token, ["user_type"] = o.Token == "0" ? "legacy" : "msa", ["version_type"] = (string)v["type"] ?? "release",
            ["natives_directory"] = natives, ["launcher_name"] = App.Name, ["launcher_version"] = App.Version, ["classpath"] = string.Join(sep, cp), ["clientid"] = "", ["auth_xuid"] = "",
            ["game_assets"] = Dir("assets", "virtual", "legacy"), ["library_directory"] = Dir("libraries"), ["classpath_separator"] = sep, ["user_properties"] = "{}", ["resolution_width"] = "854", ["resolution_height"] = "480"
        };
        string Sub(string s) => Regex.Replace(s, @"\$\{(\w+)\}", m => vars.TryGetValue(m.Groups[1].Value, out var x) ? x : m.Value);
        IEnumerable<string> Args(JsonNode arr) { foreach (var a in (arr as JsonArray) ?? new JsonArray()) { if (a is JsonValue) yield return Sub((string)a); else if (RulesOk(a["rules"])) { var val = a["value"]; if (val is JsonArray va) foreach (var x in va) yield return Sub((string)x); else yield return Sub((string)val); } } }
        var cmd = new List<string> { FindJava(v) ?? "java" }; cmd.AddRange(o.JvmArgs);
        if (v["arguments"]?["jvm"] != null) cmd.AddRange(Args(v["arguments"]["jvm"]));
        else { cmd.Add("-Djava.library.path=" + natives); cmd.Add("-cp"); cmd.Add(vars["classpath"]); }
        if (v["logging"]?["client"]?["argument"] is JsonNode la) cmd.Add(Sub(((string)la).Replace("${path}", Dir("assets", "log_configs", (string)v["logging"]["client"]["file"]["id"]))));
        cmd.Add((string)v["mainClass"]);
        if (v["arguments"]?["game"] != null) cmd.AddRange(Args(v["arguments"]["game"])); else cmd.AddRange(Sub((string)v["minecraftArguments"]).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return cmd;
    }
}
