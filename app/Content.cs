// Icerik: instance dosyalari, Modrinth (arama/kurulum/tanima), CurseForge, modpack (.mrpack), yerel bilgi.
using System.IO.Compression;
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Riven;

public static class Content
{
    const string MR = "https://api.modrinth.com/v2";
    const string CF = "https://api.curseforge.com/v1";
    public static readonly (string key, string dir, string mr)[] P = { ("mod", "mods", "mods"), ("resourcepack", "resourcepacks", "resourcepacks"), ("shader", "shaders", "shaders") };
    static string Key(string ptype) => ptype switch { "mod" => "mods", "resourcepack" => "resourcepacks", "shader" => "shaders", _ => throw new ApiError("Geçersiz tür.") };
    static string[] Ext(string ctype) => App.CTypes.First(c => c.Key == ctype).Ext;
    static long Number(JsonNode n, long fallback = 0) => n != null && long.TryParse(n.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : fallback;
    static int CfId(string id) => int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value > 0
        ? value : throw new ApiError("CurseForge proje kimliği geçersiz.");
    static string IndexPath(JsonObject i) => Path.Combine(App.InstanceDir(i), "riven_index.json");
    public static JsonObject LoadIndex(JsonObject i) => App.ReadJson(IndexPath(i), new JsonObject()) as JsonObject;
    static string CdnIcon(JsonNode u) { var s = (string)u; return s != null && s.StartsWith("https://cdn.modrinth.com/") ? s : null; }
    public static string ModLoader(JsonObject i) { var l = (string)i["loader"]; return l is "fabric" or "forge" ? l : null; }

    public static string SafeName(string n, string[] ext)
    {
        n ??= ""; if (!(Path.GetFileName(n) == n && !n.Contains("..") && Regex.IsMatch(n, @"^[\w\-. +()\[\]]{1,150}$") && ext.Any(e => n.ToLower().EndsWith(e)))) throw new ApiError("Geçersiz dosya adı."); return n;
    }
    public static string LooseName(string n, string[] ext)
    {
        n ??= ""; if (!(n != "" && Path.GetFileName(n) == n && !n.Contains("..") && !n.Contains('\0') && ext.Any(e => n.ToLower().EndsWith(e)))) throw new ApiError("Geçersiz dosya adı."); return n;
    }

    // ---- dosyanin kendi icindeki bilgi (fabric.mod.json / pack.mcmeta)
    static readonly Dictionary<string, JsonObject> metaCache = new();
    static string Plain(JsonNode v) => v switch { null => "", JsonValue s => (string)s, JsonObject o => (string)o["text"] + string.Concat((o["extra"] as JsonArray ?? new()).Select(Plain)), JsonArray a => string.Concat(a.Select(Plain)), _ => "" };
    public static JsonObject LocalMeta(string path, string ctype)
    {
        var fi = new FileInfo(path); if (!fi.Exists) return new();
        var k = $"{path}|{fi.LastWriteTimeUtc.Ticks}|{fi.Length}"; lock (metaCache) { if (metaCache.TryGetValue(k, out var c)) return c; }
        var o = new JsonObject();
        try
        {
            using var z = ZipFile.OpenRead(path); string Read(string n) { var e = z.GetEntry(n); if (e == null) return null; using var r = new StreamReader(e.Open(), Encoding.UTF8); return r.ReadToEnd().TrimStart('\uFEFF'); }
            if (ctype == "mods" && z.GetEntry("fabric.mod.json") != null)
            {
                var d = JsonNode.Parse(Read("fabric.mod.json"), null, new System.Text.Json.JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = System.Text.Json.JsonCommentHandling.Skip });
                string ic = null;
                if (d["icon"] is JsonObject io && io.Count > 0) ic = io.OrderBy(x => int.TryParse(x.Key, out var n) ? n : 0).Last().Value?.ToString(); else if (d["icon"] is JsonValue iv) ic = (string)iv;
                ic = ic?.TrimStart('/');
                o["title"] = (string)d["name"] ?? (string)d["id"]; o["version"] = (string)d["version"]; o["description"] = Plain(d["description"]);
                o["authors"] = new JsonArray((d["authors"] as JsonArray ?? new()).Select(a => a is JsonObject ao ? (string)ao["name"] : (string)a).Where(a => !string.IsNullOrEmpty(a)).Take(6).Select(a => (JsonNode)a).ToArray());
                o["homepage"] = d["contact"]?["homepage"]?.DeepClone(); o["sources"] = d["contact"]?["sources"]?.DeepClone(); o["icon_member"] = ic != null && z.GetEntry(ic) != null ? ic : null;
            }
            else if (ctype != "mods")
            {
                var mc = Read("pack.mcmeta"); string desc = "";
                if (mc != null) try { desc = Plain(JsonNode.Parse(mc)?["pack"]?["description"]); } catch { }
                o["description"] = Regex.Replace(desc, "§.", ""); o["icon_member"] = z.GetEntry("pack.png") != null ? "pack.png" : null;
            }
        }
        catch { o = new(); }
        lock (metaCache) { if (metaCache.Count > 4000) metaCache.Clear(); metaCache[k] = o; } return o;
    }
    public static string ContentFile(JsonObject inst, string ctype, string f)
    { var d = App.ContentDir(inst, ctype); foreach (var c in new[] { Path.Combine(d, f), Path.Combine(d, f + ".disabled") }) if (File.Exists(c)) return c; return null; }

    public static JsonArray List(JsonObject inst, string ctype)
    {
        var dir = App.ContentDir(inst, ctype); var ext = Ext(ctype); var idx = LoadIndex(inst); var items = new JsonArray();
        if (!Directory.Exists(dir)) return items;
        foreach (var p in new DirectoryInfo(dir).GetFiles().OrderBy(f => f.Name.ToLowerInvariant()))
        {
            var bn = p.Name.EndsWith(".disabled") ? p.Name[..^9] : p.Name; if (!ext.Any(e => bn.ToLower().EndsWith(e))) continue;
            if (ctype == "mods" && bn.ToLower().StartsWith(App.RivenModPrefix)) continue;
            var meta = idx[$"{ctype}/{bn}"] as JsonObject; var lm = meta?["icon"] != null && meta["title"] != null ? new JsonObject() : LocalMeta(p.FullName, ctype);
            var icon = (string)meta?["icon"]; if (icon == null && lm["icon_member"] != null) icon = $"/content-icon/{(string)inst["id"]}/{ctype}/{Uri.EscapeDataString(bn)}";
            items.Add(new JsonObject { ["filename"] = bn, ["enabled"] = bn == p.Name, ["size"] = p.Length, ["title"] = (string)meta?["title"] ?? (string)lm["title"] ?? bn, ["icon"] = icon,
                ["version"] = (string)meta?["version"] ?? (string)lm["version"], ["project_id"] = (string)meta?["project_id"] });
        }
        return items;
    }
    public static int Count(JsonObject inst, string ctype)
    {
        try { var ext = Ext(ctype); return Directory.EnumerateFiles(App.ContentDir(inst, ctype)).Count(f => { var n = Path.GetFileName(f); return !n.EndsWith(".disabled") && ext.Any(e => n.ToLower().EndsWith(e)) && !(ctype == "mods" && n.ToLower().StartsWith(App.RivenModPrefix)); }); } catch { return 0; }
    }
    public static JsonObject PublicInstance(JsonObject inst)
    {
        var o = (JsonObject)inst.DeepClone(); var id = (string)o["id"];
        if (o["icon_key"] == null) o["icon_key"] = App.IconKeys[(int)(Convert.ToUInt64(System.Security.Cryptography.SHA1.HashData(Encoding.UTF8.GetBytes(id))[0]) % (ulong)App.IconKeys.Length)];
        o["custom_icon"] ??= false; o["icon_rev"] ??= 0;
        var c = new JsonObject(); foreach (var t in App.CTypes) c[t.Key] = Count(inst, t.Key);
        try { c["worlds"] = Directory.GetDirectories(Path.Combine(App.InstanceDir(inst), "saves")).Count(d => File.Exists(Path.Combine(d, "level.dat"))); } catch { c["worlds"] = 0; }
        c["servers"] = ServerList.Count(inst);
        o["counts"] = c; return o;
    }
    public static void Toggle(JsonObject inst, string ctype, string f, out bool enabled)
    {
        var d = App.ContentDir(inst, ctype); var on = Path.Combine(d, f); var off = on + ".disabled";
        if (File.Exists(on)) { File.Move(on, off); enabled = false; } else if (File.Exists(off)) { File.Move(off, on); enabled = true; } else throw new ApiError("Dosya bulunamadı.", 404);
    }
    public static void Delete(JsonObject inst, string ctype, string f)
    {
        var d = App.ContentDir(inst, ctype); foreach (var p in new[] { Path.Combine(d, f), Path.Combine(d, f + ".disabled") }) if (File.Exists(p)) File.Delete(p);
        lock (App.DataLock) { var idx = LoadIndex(inst); idx.Remove($"{ctype}/{f}"); App.WriteJson(IndexPath(inst), idx); }
    }

    // ---- Modrinth
    static readonly HashSet<string> identTried = new(); static bool identRunning;
    public static bool IdentifyAsync(JsonObject inst)
    {
        lock (identTried) { if (identRunning) return true; identRunning = true; }
        Task.Run(() => { try { Identify(inst); } catch (Exception e) { App.Log("İçerik tanıma atlandı: " + e.Message); } finally { lock (identTried) identRunning = false; } }); return true;
    }
    static void Identify(JsonObject inst)
    {
        var todo = new Dictionary<string, string>(); var idx = LoadIndex(inst);
        foreach (var t in App.CTypes)
        {
            var dir = App.ContentDir(inst, t.Key); if (!Directory.Exists(dir)) continue;
            foreach (var p in new DirectoryInfo(dir).GetFiles())
            {
                var bn = p.Name.EndsWith(".disabled") ? p.Name[..^9] : p.Name; if (!t.Ext.Any(e => bn.ToLower().EndsWith(e)) || (t.Key == "mods" && bn.ToLower().StartsWith(App.RivenModPrefix))) continue;
                var k = $"{t.Key}/{bn}"; if (idx[k]?["project_id"] != null || p.Length > 120_000_000) continue;
                if (!identTried.Add($"{inst["id"]}|{k}|{p.Length}|{p.LastWriteTimeUtc.Ticks}")) continue; todo[Native.Sha1File(p.FullName)] = k;
            }
        }
        if (todo.Count == 0) return;
        var found = Net.PostJson(MR + "/version_files", new JsonObject { ["hashes"] = new JsonArray(todo.Keys.Select(h => (JsonNode)h).ToArray()), ["algorithm"] = "sha1" }) as JsonObject; if (found == null || found.Count == 0) return;
        var pids = found.Select(f => (string)f.Value["project_id"]).Distinct().ToList(); var projs = new Dictionary<string, JsonNode>();
        for (int i = 0; i < pids.Count; i += 50) foreach (var pr in Net.Json(MR + "/projects?ids=" + Uri.EscapeDataString(new JsonArray(pids.Skip(i).Take(50).Select(x => (JsonNode)x).ToArray()).ToJsonString())).AsArray()) projs[(string)pr["id"]] = pr;
        lock (App.DataLock)
        {
            idx = LoadIndex(inst);
            foreach (var f in found) { if (!todo.TryGetValue(f.Key, out var k) || !projs.TryGetValue((string)f.Value["project_id"], out var pr)) continue;
                idx[k] = new JsonObject { ["project_id"] = (string)pr["id"], ["title"] = (string)pr["title"], ["icon"] = CdnIcon(pr["icon_url"]), ["version"] = (string)f.Value["version_number"], ["version_id"] = (string)f.Value["id"] }; }
            App.WriteJson(IndexPath(inst), idx);
        }
    }

    public static JsonObject Search(string source, string query, string ptype, JsonObject inst, int offset, string sort, string mc)
    {
        if (source == "curseforge") return CfSearch(query, ptype, inst, offset, sort, mc);
        if (ptype == "world") return new JsonObject { ["hits"] = new JsonArray(), ["total"] = 0, ["offset"] = offset };
        var facets = new JsonArray { new JsonArray { $"project_type:{ptype}" } };
        if (ptype == "modpack") { facets.Add(new JsonArray { "categories:fabric" }); if (!string.IsNullOrEmpty(mc)) facets.Add(new JsonArray { $"versions:{mc}" }); }
        else if (inst != null) { facets.Add(new JsonArray { $"versions:{(string)inst["mc_version"]}" }); if (ptype == "mod") facets.Add(new JsonArray { $"categories:{ModLoader(inst) ?? "fabric"}" }); }
        if (sort is not ("relevance" or "downloads" or "updated" or "newest")) sort = "relevance"; if (sort == "relevance" && query == "") sort = "downloads";
        var d = Net.Json($"{MR}/search?query={Uri.EscapeDataString(query)}&facets={Uri.EscapeDataString(facets.ToJsonString())}&limit=20&offset={offset}&index={sort}");
        var installed = new HashSet<string>(); if (inst != null && ptype != "modpack") { var ck = Key(ptype) + "/"; foreach (var kv in LoadIndex(inst)) if (kv.Key.StartsWith(ck)) installed.Add((string)kv.Value["project_id"]); }
        var hits = new JsonArray();
        foreach (var h in d["hits"].AsArray())
        {
            var slug = (string)h["slug"] ?? ""; var pid = (string)h["project_id"];
            hits.Add(new JsonObject { ["project_id"] = pid, ["title"] = (string)h["title"] ?? "", ["author"] = (string)h["author"] ?? "", ["description"] = (string)h["description"] ?? "", ["icon"] = CdnIcon(h["icon_url"]),
                ["downloads"] = Number(h["downloads"]), ["installed"] = installed.Contains(pid), ["url"] = Regex.IsMatch(slug, @"^[\w\-]{1,80}$") ? $"https://modrinth.com/{ptype}/{slug}" : null,
                ["categories"] = new JsonArray(((h["display_categories"] as JsonArray) ?? new()).Take(3).Select(c => (JsonNode)(string)c).ToArray()) });
        }
        return new JsonObject { ["hits"] = hits, ["total"] = Math.Max(0, Number(d["total_hits"])), ["offset"] = offset };
    }

    static JsonNode PickVersion(string pid, JsonObject inst, string ptype)
    {
        var q = $"game_versions={Uri.EscapeDataString(new JsonArray((string)inst["mc_version"]).ToJsonString())}";
        if (ptype == "mod") q += $"&loaders={Uri.EscapeDataString(new JsonArray(ModLoader(inst) ?? "fabric").ToJsonString())}";
        var vs = Net.Json($"{MR}/project/{Uri.EscapeDataString(pid)}/version?{q}").AsArray(); if (vs.Count == 0) throw new ApiError("Bu Minecraft sürümü için uyumlu dosya yok.");
        return vs.FirstOrDefault(v => (string)v["version_type"] == "release") ?? vs[0];
    }
    public static JsonObject Install(JsonObject inst, string ptype, string pid, string versionId = null, HashSet<string> seen = null)
    {
        seen ??= new(); if (!seen.Add(pid)) return new JsonObject { ["installed"] = new JsonArray(), ["skipped"] = true, ["manual"] = new JsonArray() };
        var ctype = Key(ptype); var ver = versionId != null ? Net.Json($"{MR}/version/{Uri.EscapeDataString(versionId)}") : PickVersion(pid, inst, ptype);
        var file = ver["files"].AsArray().FirstOrDefault(f => (bool?)f["primary"] == true) ?? ver["files"][0]; var fname = (string)file["filename"];
        var url = (string)file["url"]; if (!Regex.IsMatch(url, @"^https://cdn\.modrinth\.com/")) throw new ApiError("Beklenmeyen indirme adresi.");
        if (!Ext(ctype).Any(e => fname.ToLower().EndsWith(e)) || fname.EndsWith(".exe")) throw new ApiError("Desteklenmeyen dosya türü.");
        fname = Regex.Replace(Path.GetFileName(fname), @"[^\w\-. +()\[\]]", "_"); var dir = App.ContentDir(inst, ctype); var dest = Path.Combine(dir, fname);
        var idx = LoadIndex(inst); var prev = idx.FirstOrDefault(kv => kv.Key.StartsWith(ctype + "/") && (string)kv.Value["project_id"] == pid);
        if (prev.Key != null && (string)prev.Value["version_id"] == (string)ver["id"] && (File.Exists(dest) || File.Exists(dest + ".disabled")) && versionId == null)
            return new JsonObject { ["installed"] = new JsonArray(), ["skipped"] = true, ["manual"] = new JsonArray() };
        Net.Download(url, dest, null, (string)file["hashes"]?["sha512"]).GetAwaiter().GetResult();
        if (prev.Key != null) { var old = prev.Key[(ctype.Length + 1)..]; if (old != fname) { foreach (var p in new[] { Path.Combine(dir, old), Path.Combine(dir, old + ".disabled") }) if (File.Exists(p)) File.Delete(p); } }
        var pr = Net.Json($"{MR}/project/{Uri.EscapeDataString(pid)}"); var title = (string)pr["title"] ?? fname;
        lock (App.DataLock) { idx = LoadIndex(inst); if (prev.Key != null) idx.Remove(prev.Key); idx[$"{ctype}/{fname}"] = new JsonObject { ["project_id"] = pid, ["title"] = title, ["icon"] = CdnIcon(pr["icon_url"]), ["version"] = (string)ver["version_number"], ["version_id"] = (string)ver["id"] }; App.WriteJson(IndexPath(inst), idx); }
        var done = new JsonArray { title };
        foreach (var dep in (ver["dependencies"] as JsonArray) ?? new()) if ((string)dep["dependency_type"] == "required" && dep["project_id"] != null)
            try { foreach (var t in (Install(inst, ptype, (string)dep["project_id"], null, seen)["installed"] as JsonArray)) done.Add(t.ToString()); } catch (Exception e) { App.Log($"Bağımlılık kurulamadı ({dep["project_id"]}): {e.Message}"); }
        return new JsonObject { ["installed"] = done, ["skipped"] = false, ["manual"] = new JsonArray() };
    }

    public static JsonObject ProjectInfo(string source, string pid, string ptype, JsonObject inst = null)
    {
        var versions = new JsonArray(); var gallery = new JsonArray(); JsonObject result;
        if (source == "curseforge")
        {
            var modId = CfId(pid); var m = CfGet($"/mods/{modId}")["data"] as JsonObject ?? new();
            gallery = new JsonArray(((m["screenshots"] as JsonArray) ?? new()).Select(s => (string)s?["url"])
                .Where(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps).Select(u => (JsonNode)JsonValue.Create(u)).ToArray());
            if (inst != null && ptype is "mod" or "resourcepack" or "shader")
            {
                var q = $"/mods/{modId}/files?pageSize=50&index=0&sortField=3&sortOrder=desc&gameVersion={Uri.EscapeDataString((string)inst["mc_version"] ?? "")}";
                if (ptype == "mod") q += $"&modLoaderType={(ModLoader(inst) == "forge" ? 1 : 4)}";
                foreach (var f in (CfGet(q)["data"] as JsonArray) ?? new())
                {
                    var releaseType = Number(f?["releaseType"], 1);
                    versions.Add(new JsonObject { ["id"] = Number(f?["id"]).ToString(CultureInfo.InvariantCulture),
                        ["name"] = (string)f?["displayName"] ?? (string)f?["fileName"] ?? "", ["number"] = (string)f?["displayName"] ?? "",
                        ["type"] = releaseType == 3 ? "alpha" : releaseType == 2 ? "beta" : "release",
                        ["mc"] = new JsonArray(((f?["gameVersions"] as JsonArray) ?? new()).Select(v => (JsonNode)v?.DeepClone()).ToArray()),
                        ["date"] = (string)f?["fileDate"], ["filename"] = (string)f?["fileName"] });
                }
            }
            string body = null;
            try { body = (string)CfGet($"/mods/{modId}/description")["data"]; } catch { /* açıklama alınamadı: özet yeterli */ }
            result = new JsonObject { ["type"] = ptype, ["title"] = (string)m["name"], ["author"] = (string)m["authors"]?[0]?["name"] ?? "",
                ["description"] = (string)m["summary"], ["summary"] = (string)m["summary"], ["body"] = body, ["body_format"] = "html",
                ["downloads"] = Number(m["downloadCount"]), ["icon"] = (string)m["logo"]?["url"],
                ["url"] = (string)m["links"]?["websiteUrl"], ["versions"] = versions, ["gallery"] = gallery };
        }
        else
        {
            var p = Net.Json($"{MR}/project/{Uri.EscapeDataString(pid)}") as JsonObject ?? new();
            var team = Net.Json($"{MR}/project/{Uri.EscapeDataString(pid)}/members") as JsonArray ?? new();
            gallery = new JsonArray(((p["gallery"] as JsonArray) ?? new()).Select(s => (string)s?["url"])
                .Where(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps).Select(u => (JsonNode)JsonValue.Create(u)).ToArray());
            if (inst != null && ptype is "mod" or "resourcepack" or "shader")
            {
                var filters = new List<string> { $"game_versions={Uri.EscapeDataString(new JsonArray((string)inst["mc_version"]).ToJsonString())}" };
                if (ptype == "mod") filters.Add($"loaders={Uri.EscapeDataString(new JsonArray(ModLoader(inst) ?? "fabric").ToJsonString())}");
                var versionsUrl = $"{MR}/project/{Uri.EscapeDataString(pid)}/version?" + string.Join("&", filters);
                foreach (var v in (Net.Json(versionsUrl) as JsonArray ?? new()).Take(100))
                {
                    var file = (v?["files"] as JsonArray)?.FirstOrDefault(x => (bool?)x?["primary"] == true) ?? v?["files"]?[0];
                    versions.Add(new JsonObject { ["id"] = (string)v?["id"], ["name"] = (string)v?["name"] ?? (string)v?["version_number"],
                        ["number"] = (string)v?["version_number"], ["type"] = (string)v?["version_type"] ?? "release",
                        ["mc"] = v?["game_versions"]?.DeepClone(), ["date"] = (string)v?["date_published"], ["filename"] = (string)file?["filename"] });
                }
            }
            result = new JsonObject { ["type"] = ptype, ["title"] = (string)p["title"],
                ["author"] = (string)team.FirstOrDefault(x => (string)x?["role"] == "Owner")?["user"]?["username"] ?? "",
                ["description"] = (string)p["description"], ["summary"] = (string)p["description"],
                ["body"] = (string)p["body"], ["body_format"] = "markdown", ["downloads"] = Number(p["downloads"]),
                ["followers"] = Number(p["followers"]), ["icon"] = CdnIcon(p["icon_url"]), ["url"] = $"https://modrinth.com/{ptype}/{(string)p["slug"]}",
                ["categories"] = p["categories"]?.DeepClone(), ["versions"] = versions, ["gallery"] = gallery };
        }

        JsonObject installed = null;
        if (inst != null && ptype is "mod" or "resourcepack" or "shader")
        {
            var ctype = Key(ptype); var projectId = source == "curseforge" ? "cf:" + pid : pid;
            var entry = LoadIndex(inst).FirstOrDefault(kv => kv.Key.StartsWith(ctype + "/", StringComparison.Ordinal) && (string)kv.Value?["project_id"] == projectId);
            if (entry.Key != null)
            {
                var filename = entry.Key[(ctype.Length + 1)..];
                installed = new JsonObject { ["filename"] = filename, ["version"] = (string)entry.Value?["version"],
                    ["version_id"] = (string)entry.Value?["version_id"], ["enabled"] = File.Exists(ContentFile(inst, ctype, filename)) };
            }
        }
        result["installed"] = installed; return result;
    }

    // ---- CurseForge (API anahtari gerekir)
    public static string CfKey() => Environment.GetEnvironmentVariable("RIVEN_CF_KEY") ?? App.CfgStr("cf_key");
    static JsonNode CfGet(string path)
    {
        var k = CfKey(); if (string.IsNullOrEmpty(k)) throw new ApiError("CurseForge API anahtarı girilmemiş.");
        try { return Net.Json(CF + path, ("x-api-key", k)); } catch (HttpRequestException e) { throw new ApiError($"CurseForge hatası ({e.Message}).", 502); }
    }
    static JsonNode CfPost(string path, JsonNode body)
    {
        var k = CfKey(); if (string.IsNullOrEmpty(k)) throw new ApiError("CurseForge API anahtarı girilmemiş.");
        try { return Net.PostJson(CF + path, body, ("x-api-key", k)); } catch (HttpRequestException e) { throw new ApiError($"CurseForge hatası ({e.Message}).", 502); }
    }
    public static JsonObject CfStatus() => new() { ["configured"] = !string.IsNullOrEmpty(CfKey()), ["baked"] = Environment.GetEnvironmentVariable("RIVEN_CF_KEY") != null };
    public static JsonObject CfSetKey(string key)
    {
        key = (key ?? "").Trim(); if (key != "" && !Regex.IsMatch(key, @"^[\w$./+=\-]{20,250}$")) throw new ApiError("Anahtar geçersiz görünüyor.");
        var prev = App.CfgStr("cf_key"); App.Cfg["cf_key"] = key; 
        if (key != "") try { CfGet("/games/432"); } catch { App.Cfg["cf_key"] = prev; throw; }
        App.SaveCfg(); return CfStatus();
    }
    static JsonObject CfSearch(string query, string ptype, JsonObject inst, int offset, string sort, string mc = null)
    {
        int cls = ptype switch { "mod" => 6, "resourcepack" => 12, "shader" => 6552, "world" => 17, _ => 4471 };
        var q = $"/mods/search?gameId=432&classId={cls}&searchFilter={Uri.EscapeDataString(query)}&pageSize=20&index={offset}&sortField={(sort == "newest" ? 11 : sort == "updated" ? 3 : sort == "downloads" || query == "" ? 6 : 2)}&sortOrder=desc";
        if (inst != null && ptype != "modpack" && !(ptype == "world" && mc == "all")) { q += $"&gameVersion={Uri.EscapeDataString((string)inst["mc_version"])}"; if (ptype == "mod") q += $"&modLoaderType={(ModLoader(inst) == "forge" ? 1 : 4)}"; }
        var d = CfGet(q); var hits = new JsonArray();
        foreach (var m in d["data"].AsArray())
        {
            var id = Number(m["id"], -1); if (id <= 0) continue;
            hits.Add(new JsonObject { ["project_id"] = id.ToString(CultureInfo.InvariantCulture), ["title"] = (string)m["name"], ["author"] = (string)m["authors"]?[0]?["name"] ?? "", ["description"] = (string)m["summary"], ["icon"] = (string)m["logo"]?["url"],
                ["downloads"] = Number(m["downloadCount"]), ["installed"] = false, ["url"] = (string)m["links"]?["websiteUrl"], ["categories"] = new JsonArray() });
        }
        return new JsonObject { ["hits"] = hits, ["total"] = Math.Min(Math.Max(0, Number(d["pagination"]?["totalCount"])), 10000), ["offset"] = offset };
    }
    // ---- CurseForge hazır dünya (saves klasörüne kurulur)
    public static void ForgetWorld(JsonObject inst, string folder)
    {
        try { lock (App.DataLock) { var idx = LoadIndex(inst); if (idx.Remove($"worlds/{folder}")) App.WriteJson(IndexPath(inst), idx); } } catch { }
    }
    public static JsonObject WorldMeta(JsonObject inst, string folder)
        => LoadIndex(inst)[$"worlds/{folder}"] as JsonObject;
    static string UniqueDir(string root, string name)
    {
        var safe = Regex.Replace(name ?? "", @"[\\/:*?""<>|\x00-\x1f]", "_").Trim(' ', '.'); if (safe.Length == 0) safe = "Dunya"; if (safe.Length > 60) safe = safe[..60].TrimEnd(' ', '.');
        var d = Path.Combine(root, safe); for (int n = 2; Directory.Exists(d); n++) d = Path.Combine(root, $"{safe} ({n})"); return d;
    }
    public static JsonObject CfInstallWorld(JsonObject inst, string pid, string fileId = null)
    {
        var modId = CfId(pid); var mc = (string)inst["mc_version"] ?? "";
        var project = CfGet($"/mods/{modId}")["data"]; var title = (string)project["name"] ?? "CurseForge dünyası";
        var idx0 = LoadIndex(inst);
        if (fileId == null) foreach (var kv in idx0) if (kv.Key.StartsWith("worlds/") && (string)kv.Value?["project_id"] == "cf:" + pid && Directory.Exists(Path.Combine(App.InstanceDir(inst), "saves", kv.Key[7..])))
            return new JsonObject { ["installed"] = new JsonArray(), ["skipped"] = true, ["manual"] = new JsonArray() };
        List<JsonNode> Files(bool filter) => (CfGet($"/mods/{modId}/files?pageSize=50" + (filter ? $"&gameVersion={Uri.EscapeDataString(mc)}" : ""))["data"] as JsonArray ?? new())
            .Where(f => f != null && (fileId == null || Number(f["id"], -1).ToString(CultureInfo.InvariantCulture) == fileId)).OrderByDescending(f => (string)f["fileDate"]).ToList();
        var files = Files(true); if (files.Count == 0) files = Files(false);
        if (files.Count == 0) throw new ApiError("Bu dünya için indirilebilir dosya bulunamadı.");
        var file = files[0]; var url = (string)file["downloadUrl"];
        if (url == null) return new JsonObject { ["installed"] = new JsonArray(), ["skipped"] = false, ["manual"] = new JsonArray { new JsonObject { ["title"] = title, ["url"] = (string)project["links"]?["websiteUrl"] ?? $"https://www.curseforge.com/minecraft/worlds/{(string)project["slug"]}" } } };
        var sha1 = (file["hashes"] as JsonArray)?.FirstOrDefault(h => Number(h["algo"], -1) == 1)?["value"]?.ToString();
        var saves = Path.Combine(App.InstanceDir(inst), "saves"); Directory.CreateDirectory(saves);
        var tmp = Path.Combine(Path.GetTempPath(), "riven_world_" + Guid.NewGuid().ToString("N") + ".zip");
        string folder;
        try
        {
            Net.Download(url, tmp, sha1).GetAwaiter().GetResult();
            using var z = ZipFile.OpenRead(tmp);
            var levels = z.Entries.Where(e => e.FullName.Replace('\\', '/').EndsWith("level.dat", StringComparison.OrdinalIgnoreCase) && (e.FullName.Replace('\\', '/') == "level.dat" || e.FullName.Replace('\\', '/').EndsWith("/level.dat", StringComparison.OrdinalIgnoreCase)))
                .OrderBy(e => e.FullName.Count(c => c == '/' || c == '\\')).ToList();
            if (levels.Count == 0) throw new ApiError("Bu dosya geçerli bir Minecraft dünyası içermiyor.");
            var lp = levels[0].FullName.Replace('\\', '/'); var prefix = lp[..^"level.dat".Length];
            var rootName = prefix.Length == 0 ? Path.GetFileNameWithoutExtension((string)file["fileName"] ?? title) : prefix.TrimEnd('/').Split('/').Last();
            var dest = UniqueDir(saves, rootName); folder = Path.GetFileName(dest); var full = Path.GetFullPath(dest) + Path.DirectorySeparatorChar;
            long total = 0; Directory.CreateDirectory(dest);
            try
            {
                foreach (var e in z.Entries)
                {
                    var n = e.FullName.Replace('\\', '/'); if (!n.StartsWith(prefix, StringComparison.Ordinal) || n.EndsWith("/")) continue;
                    var rel = n[prefix.Length..]; if (rel.Length == 0) continue;
                    var target = Path.GetFullPath(Path.Combine(dest, rel)); if (!target.StartsWith(full, StringComparison.OrdinalIgnoreCase)) continue;   // zip-slip
                    total += e.Length; if (total > 4L * 1024 * 1024 * 1024) throw new ApiError("Dünya dosyası çok büyük.");
                    Directory.CreateDirectory(Path.GetDirectoryName(target)); e.ExtractToFile(target, true);
                }
            }
            catch { try { Directory.Delete(dest, true); } catch { } throw; }
        }
        finally { try { File.Delete(tmp); } catch { } }
        lock (App.DataLock) { var idx = LoadIndex(inst); idx[$"worlds/{folder}"] = new JsonObject { ["project_id"] = "cf:" + pid, ["title"] = title, ["icon"] = (string)project["logo"]?["url"] }; App.WriteJson(IndexPath(inst), idx); }
        return new JsonObject { ["installed"] = new JsonArray { title }, ["skipped"] = false, ["manual"] = new JsonArray() };
    }
    public static JsonObject CfInstall(JsonObject inst, string ptype, string pid, string fileId = null)
    {
        if (ptype == "world") return CfInstallWorld(inst, pid, fileId);
        var ctype = Key(ptype); var mc = (string)inst["mc_version"]; var ldr = ModLoader(inst); var modId = CfId(pid);
        var q = $"/mods/{modId}/files?gameVersion={Uri.EscapeDataString(mc)}" + (ptype == "mod" ? $"&modLoaderType={(ldr == "forge" ? 1 : 4)}" : "");
        var files = CfGet(q)["data"].AsArray().Where(f => fileId == null || Number(f["id"], -1).ToString(CultureInfo.InvariantCulture) == fileId).OrderByDescending(f => (string)f["fileDate"]).ToList();
        if (files.Count == 0) throw new ApiError("Bu sürüm için uyumlu dosya yok.");
        var file = files[0]; var url = (string)file["downloadUrl"]; var project = CfGet($"/mods/{modId}")["data"]; var title = (string)project["name"] ?? "CurseForge dosyası";
        if (url == null) return new JsonObject { ["installed"] = new JsonArray(), ["skipped"] = false, ["manual"] = new JsonArray { new JsonObject { ["title"] = title, ["url"] = $"https://www.curseforge.com/minecraft/{(ptype == "mod" ? "mc-mods" : ptype == "shader" ? "shaders" : "texture-packs")}/{(string)project["slug"]}" } } };
        var rawName = (string)file["fileName"]; if (string.IsNullOrWhiteSpace(rawName)) throw new ApiError("CurseForge dosya adı boş döndü.");
        var fname = Regex.Replace(Path.GetFileName(rawName), @"[^\w\-. +()\[\]]", "_"); var sha1 = (file["hashes"] as JsonArray)?.FirstOrDefault(h => Number(h["algo"], -1) == 1)?["value"]?.ToString();
        Net.Download(url, Path.Combine(App.ContentDir(inst, ctype), fname), sha1).GetAwaiter().GetResult();
        lock (App.DataLock) { var idx = LoadIndex(inst); idx[$"{ctype}/{fname}"] = new JsonObject { ["project_id"] = "cf:" + pid, ["title"] = title, ["version"] = (string)file["displayName"], ["version_id"] = Number(file["id"]).ToString(CultureInfo.InvariantCulture) }; App.WriteJson(IndexPath(inst), idx); }
        return new JsonObject { ["installed"] = new JsonArray { title }, ["skipped"] = false, ["manual"] = new JsonArray() };
    }

    // ---- Modrinth .mrpack + CurseForge manifest modpack kurulumu
    public static readonly JsonObject Job = new() { ["state"] = "idle", ["message"] = "", ["progress"] = 0.0 };
    public static void ModpackInstallAsync(string source, string pid, string name, string mcFilter)
    {
        if ((string)Job["state"] == "running") throw new ApiError("Başka bir modpack kuruluyor.");
        if (source is not ("modrinth" or "curseforge")) throw new ApiError("Modpack kaynağı geçersiz.");
        if (source == "curseforge" && !Regex.IsMatch(pid ?? "", @"^\d{1,12}$") || source == "modrinth" && !Regex.IsMatch(pid ?? "", @"^[A-Za-z0-9_-]{1,64}$")) throw new ApiError("Modpack kimliği geçersiz.");
        Job["state"] = "running"; Job["message"] = "Paket bilgisi alınıyor..."; Job["progress"] = 0.0; Job.Remove("error"); Job.Remove("manual");
        Task.Run(() =>
        {
            JsonObject inst = null; var manual = new JsonArray(); var tmp = Path.Combine(App.Home, "tmp", $"modpack-{Guid.NewGuid():N}.zip");
            try
            {
                JsonObject pr; string mc, loader, url, sha512 = null, sha1 = null; JsonArray files = null; JsonObject index = null;
                if (source == "modrinth")
                {
                    var versions = Net.Json($"{MR}/project/{Uri.EscapeDataString(pid)}/version").AsArray();
                    var ver = versions.FirstOrDefault(v => string.IsNullOrEmpty(mcFilter) || (v["game_versions"] as JsonArray)?.Any(g => (string)g == mcFilter) == true)
                        ?? throw new ApiError("Seçilen Minecraft sürümüne uygun paket sürümü bulunamadı.");
                    pr = Net.Json($"{MR}/project/{Uri.EscapeDataString(pid)}") as JsonObject ?? new();
                    var f = (ver["files"] as JsonArray)?.FirstOrDefault(x => (bool?)x["primary"] == true) ?? ver["files"]?[0];
                    if (f == null) throw new ApiError("Modrinth paketi indirilebilir dosya içermiyor.");
                    url = (string)f["url"]; sha512 = (string)f["hashes"]?["sha512"];
                    Net.Download(url, tmp, null, sha512).GetAwaiter().GetResult();
                    using var z = ZipFile.OpenRead(tmp); var entry = z.GetEntry("modrinth.index.json") ?? throw new ApiError("Bu dosya geçerli bir Modrinth modpack'i değil.");
                    using var sr = new StreamReader(entry.Open()); index = JsonNode.Parse(sr.ReadToEnd()) as JsonObject ?? throw new ApiError("Modrinth paket bilgisi okunamadı.");
                    var deps = index["dependencies"] as JsonObject ?? throw new ApiError("Pakette Minecraft sürümü belirtilmemiş."); mc = (string)deps["minecraft"];
                    if (!string.IsNullOrWhiteSpace(mcFilter) && mc != mcFilter) throw new ApiError($"Bu paket Minecraft {mc} için; seçilen sürüm {mcFilter}.");
                    if (deps["fabric-loader"] != null) loader = "fabric";
                    else if (deps["forge"] != null) loader = "forge";
                    else throw new ApiError("Bu paket Fabric veya Forge loader bilgisi içermiyor; Quilt/NeoForge paketleri henüz desteklenmiyor.");
                    files = index["files"] as JsonArray ?? new();
                    var packTitle = (string)pr["title"] ?? "Modpack"; inst = Instances.Create(SafeInstanceName(name, packTitle), mc, loader, 0, null);
                    InstallMrpackFiles(inst, z, files);
                }
                else
                {
                    Job["message"] = "CurseForge paket bilgisi alınıyor...";
                    var gameFilter = string.IsNullOrWhiteSpace(mcFilter) ? "" : $"&gameVersion={Uri.EscapeDataString(mcFilter)}";
                    var file = CfGet($"/mods/{pid}/files?pageSize=1&index=0&sortField=3&sortOrder=desc{gameFilter}")["data"]?.AsArray()?.FirstOrDefault();
                    if (file == null) throw new ApiError("CurseForge bu Minecraft sürümü için modpack dosyası bulamadı.");
                    var fileId = Number(file["id"], -1); if (fileId <= 0) throw new ApiError("CurseForge dosya kimliği geçersiz.");
                    Job["message"] = "CurseForge paket ayrıntıları alınıyor...";
                    var packName = CfGet($"/mods/{pid}")["data"] as JsonObject ?? new();
                    pr = packName; var fullFile = CfGet($"/mods/{pid}/files/{fileId}")["data"] as JsonObject ?? file as JsonObject;
                    url = (string)fullFile["downloadUrl"];
                    if (url == null)
                    {
                        var page = (string)pr["links"]?["websiteUrl"] ?? $"https://www.curseforge.com/minecraft/modpacks/{(string)pr["slug"] ?? pid}";
                        manual.Add(new JsonObject { ["title"] = (string)pr["name"] ?? "CurseForge modpack", ["url"] = page });
                        throw new ApiError("Bu modpack dosyasının doğrudan indirilmesine yayıncı izin vermiyor. CurseForge sayfasından indirip tekrar deneyebilirsin.");
                    }
                    sha1 = (fullFile["hashes"] as JsonArray)?.FirstOrDefault(h => (int?)h["algo"] == 1)?["value"]?.ToString();
                    Job["progress"] = 0.02; Job["message"] = "CurseForge modpack arşivi indiriliyor...";
                    long archiveBytes = 0;
                    Net.Download(url, tmp, sha1, null, bytes =>
                    {
                        archiveBytes += bytes;
                        Job["message"] = $"CurseForge paketi indiriliyor ({archiveBytes / (1024 * 1024)} MB)...";
                    }).GetAwaiter().GetResult();
                    Job["progress"] = 0.05; Job["message"] = "Modpack içeriği okunuyor...";
                    using var z = ZipFile.OpenRead(tmp); var entry = z.GetEntry("manifest.json") ?? throw new ApiError("Bu dosya geçerli bir CurseForge modpack'i değil.");
                    using var sr = new StreamReader(entry.Open()); var manifest = JsonNode.Parse(sr.ReadToEnd()) as JsonObject ?? throw new ApiError("CurseForge paket bilgisi okunamadı.");
                    mc = (string)manifest["minecraft"]?["version"] ?? throw new ApiError("Pakette Minecraft sürümü belirtilmemiş.");
                    if (!string.IsNullOrWhiteSpace(mcFilter) && mc != mcFilter) throw new ApiError($"Bu paket Minecraft {mc} için; seçilen sürüm {mcFilter}.");
                    var loaders = manifest["minecraft"]?["modLoaders"] as JsonArray ?? new(); var loaderId = loaders.Select(x => (string)x?["id"] ?? "").FirstOrDefault(x => x.StartsWith("fabric-", StringComparison.OrdinalIgnoreCase) || x.StartsWith("forge-", StringComparison.OrdinalIgnoreCase));
                    loader = loaderId?.StartsWith("forge-", StringComparison.OrdinalIgnoreCase) == true ? "forge" : "fabric";
                    if (loaderId == null) throw new ApiError("Bu CurseForge paketi Fabric veya Forge kullanmıyor; Quilt/NeoForge paketleri henüz desteklenmiyor.");
                    inst = Instances.Create(SafeInstanceName(name, (string)manifest["name"] ?? "Modpack"), mc, loader, 0, null);
                    InstallCurseForgeFiles(inst, manifest["files"] as JsonArray ?? new(), pid, manual);
                    ExtractOverrides(z, "overrides/", App.InstanceDir(inst));
                }
                Job["state"] = "done"; Job["message"] = (string)inst["name"]; Job["instance"] = (string)inst["id"]; Job["manual"] = manual; IdentifyAsync(inst);
            }
            catch (Exception e) { if (inst != null) Instances.Remove(inst); Job["state"] = "error"; Job["message"] = e.Message; Job["error"] = e.Message; Job["manual"] = manual; }
            finally { try { File.Delete(tmp); } catch { } }
        });
    }
    static string SafeInstanceName(string requested, string fallback)
    {
        var n = (requested ?? "").Trim(); if (n == "") n = fallback; n = Regex.Replace(n, @"[^\p{L}\p{N} _().+-]", "");
        return n.Length > 32 ? n[..32] : n;
    }
    static void InstallMrpackFiles(JsonObject inst, ZipArchive z, JsonArray files)
    {
        var root = Path.GetFullPath(App.InstanceDir(inst)); int n = 0; long total = 0;
        foreach (var fe in files)
        {
            if ((string)fe["env"]?["client"] == "unsupported") { n++; continue; }
            var rel = ((string)fe["path"] ?? "").Replace('\\', '/'); var dest = Path.GetFullPath(Path.Combine(root, rel));
            if (rel == "" || !dest.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || BlockedExt(dest)) throw new ApiError("Pakette güvensiz dosya yolu.");
            var downloads = fe["downloads"] as JsonArray ?? new(); var u = downloads.Select(x => (string)x).FirstOrDefault(x => Uri.TryCreate(x, UriKind.Absolute, out var uri) && uri.Scheme == "https");
            if (u == null) throw new ApiError($"Paket dosyası için güvenli indirme adresi bulunamadı: {Path.GetFileName(rel)}");
            var size = (long?)fe["fileSize"] ?? 0; total += size; if (total > (2L << 30)) throw new ApiError("Paket çok büyük.");
            Net.Download(u, dest, null, (string)fe["hashes"]?["sha512"]).GetAwaiter().GetResult();
            Job["progress"] = ++n / (double)Math.Max(1, files.Count); Job["message"] = $"İndiriliyor {n}/{files.Count}";
        }
        ExtractOverrides(z, "overrides/", root); ExtractOverrides(z, "client-overrides/", root);
    }
    static void InstallCurseForgeFiles(JsonObject inst, JsonArray files, string projectId, JsonArray manual)
    {
        long total = 0; int n = 0; var root = Path.GetFullPath(App.InstanceDir(inst));
        var pending = files.Where(item => (bool?)item["required"] != false)
            .Select(item => (item, project: (long?)item["projectID"] ?? 0, file: (long?)item["fileID"] ?? 0))
            .Where(x => x.project > 0 && x.file > 0).ToList();
        var remoteFiles = new Dictionary<long, JsonObject>();
        for (int offset = 0; offset < pending.Count; offset += 50)
        {
            var batch = pending.Skip(offset).Take(50).ToList();
            Job["message"] = $"CurseForge dosya bilgileri alınıyor ({Math.Min(offset + batch.Count, pending.Count)}/{pending.Count})...";
            var ids = new JsonArray(batch.Select(x => (JsonNode)JsonValue.Create(x.file)).ToArray());
            var data = CfPost("/mods/files", new JsonObject { ["fileIds"] = ids })["data"] as JsonArray ?? new();
            foreach (var remote in data.OfType<JsonObject>())
            {
                var remoteId = Number(remote["id"], -1);
                if (remoteId > 0) remoteFiles[remoteId] = remote;
            }
        }
        foreach (var (item, project, file) in pending)
        {
            if (!remoteFiles.TryGetValue(file, out var remote))
            {
                App.Log($"CurseForge modpack dosyası bulunamadı ({project}/{file}); elle indirme bağlantısı verildi.");
                manual.Add(new JsonObject { ["title"] = $"CurseForge dosyası {project}/{file}", ["url"] = $"https://www.curseforge.com/minecraft/mc-mods/{project}/files/{file}" });
                n++; Job["progress"] = 0.05 + n / (double)Math.Max(1, pending.Count) * 0.95; continue;
            }
            var filename = (string)remote?["fileName"] ?? $"{project}-{file}.jar";
            var dest = Path.GetFullPath(Path.Combine(root, "mods", SafeName(filename, new[] { ".jar" })));
            if (!dest.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || BlockedExt(dest)) throw new ApiError("CurseForge paketinde güvensiz mod dosyası adı.");
            var u = (string)remote?["downloadUrl"];
            if (u == null)
            {
                manual.Add(new JsonObject { ["title"] = filename, ["url"] = $"https://www.curseforge.com/minecraft/mc-mods/{project}/files/{file}" });
                n++; Job["progress"] = 0.05 + n / (double)Math.Max(1, pending.Count) * 0.95; Job["message"] = $"Paket dosyaları denetleniyor {n}/{pending.Count}"; continue;
            }
            total += (long?)remote["fileLength"] ?? 0; if (total > (2L << 30)) throw new ApiError("CurseForge modpack dosyaları 2 GB sınırını aşıyor.");
            var sha1 = (remote["hashes"] as JsonArray)?.FirstOrDefault(h => (int?)h["algo"] == 1)?["value"]?.ToString();
            long bytes = 0;
            Net.Download(u, dest, sha1, null, count =>
            {
                bytes += count;
                Job["message"] = $"CurseForge dosyaları {n + 1}/{pending.Count} ({bytes / (1024 * 1024)} MB)...";
            }).GetAwaiter().GetResult();
            n++; Job["progress"] = 0.05 + n / (double)Math.Max(1, pending.Count) * 0.95; Job["message"] = $"CurseForge dosyaları {n}/{pending.Count}";
        }
    }
    static void ExtractOverrides(ZipArchive z, string prefix, string root)
    {
        root = Path.GetFullPath(root);
        foreach (var e in z.Entries.Where(en => en.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && en.Length > 0))
        {
            var rel = e.FullName[prefix.Length..].Replace('/', Path.DirectorySeparatorChar); var dest = Path.GetFullPath(Path.Combine(root, rel));
            if (rel == "" || !dest.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || BlockedExt(dest)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(dest)); e.ExtractToFile(dest, true);
        }
    }
    static bool BlockedExt(string p) => new[] { ".exe", ".bat", ".cmd", ".ps1", ".vbs", ".scr", ".msi", ".lnk", ".com", ".jse", ".wsf" }.Any(e => p.ToLower().EndsWith(e));
}
