// Icerik: instance dosyalari, Modrinth (arama/kurulum/tanima), CurseForge, modpack (.mrpack), yerel bilgi.
using System.IO.Compression;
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
        if (source == "curseforge") return CfSearch(query, ptype, inst, offset, sort);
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
                ["downloads"] = (long?)h["downloads"] ?? 0, ["installed"] = installed.Contains(pid), ["url"] = Regex.IsMatch(slug, @"^[\w\-]{1,80}$") ? $"https://modrinth.com/{ptype}/{slug}" : null,
                ["categories"] = new JsonArray(((h["display_categories"] as JsonArray) ?? new()).Take(3).Select(c => (JsonNode)(string)c).ToArray()) });
        }
        return new JsonObject { ["hits"] = hits, ["total"] = (int?)d["total_hits"] ?? 0, ["offset"] = offset };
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

    public static JsonObject ProjectInfo(string source, string pid, string ptype)
    {
        if (source == "curseforge") { var m = CfGet($"/mods/{int.Parse(pid)}")["data"]; return new JsonObject { ["type"] = ptype, ["title"] = (string)m["name"], ["author"] = (string)m["authors"]?[0]?["name"] ?? "", ["description"] = (string)m["summary"], ["downloads"] = (long?)m["downloadCount"] ?? 0, ["icon"] = (string)m["logo"]?["url"], ["url"] = (string)m["links"]?["websiteUrl"] }; }
        var p = Net.Json($"{MR}/project/{Uri.EscapeDataString(pid)}"); var team = Net.Json($"{MR}/project/{Uri.EscapeDataString(pid)}/members");
        return new JsonObject { ["type"] = ptype, ["title"] = (string)p["title"], ["author"] = (string)team.AsArray().FirstOrDefault(x => (string)x["role"] == "Owner")?["user"]?["username"] ?? "", ["description"] = (string)p["description"], ["body"] = (string)p["body"],
            ["downloads"] = (long?)p["downloads"] ?? 0, ["followers"] = (long?)p["followers"] ?? 0, ["icon"] = CdnIcon(p["icon_url"]), ["url"] = $"https://modrinth.com/{ptype}/{(string)p["slug"]}", ["categories"] = p["categories"]?.DeepClone() };
    }

    // ---- CurseForge (API anahtari gerekir)
    public static string CfKey() => Environment.GetEnvironmentVariable("RIVEN_CF_KEY") ?? App.CfgStr("cf_key");
    static JsonNode CfGet(string path)
    {
        var k = CfKey(); if (string.IsNullOrEmpty(k)) throw new ApiError("CurseForge API anahtarı girilmemiş.");
        try { return Net.Json(CF + path, ("x-api-key", k)); } catch (HttpRequestException e) { throw new ApiError($"CurseForge hatası ({e.Message}).", 502); }
    }
    public static JsonObject CfStatus() => new() { ["configured"] = !string.IsNullOrEmpty(CfKey()), ["baked"] = Environment.GetEnvironmentVariable("RIVEN_CF_KEY") != null };
    public static JsonObject CfSetKey(string key)
    {
        key = (key ?? "").Trim(); if (key != "" && !Regex.IsMatch(key, @"^[\w$./+=\-]{20,250}$")) throw new ApiError("Anahtar geçersiz görünüyor.");
        var prev = App.CfgStr("cf_key"); App.Cfg["cf_key"] = key; 
        if (key != "") try { CfGet("/games/432"); } catch { App.Cfg["cf_key"] = prev; throw; }
        App.SaveCfg(); return CfStatus();
    }
    static JsonObject CfSearch(string query, string ptype, JsonObject inst, int offset, string sort)
    {
        int cls = ptype switch { "mod" => 6, "resourcepack" => 12, "shader" => 6552, _ => 4471 };
        var q = $"/mods/search?gameId=432&classId={cls}&searchFilter={Uri.EscapeDataString(query)}&pageSize=20&index={offset}&sortField={(sort == "newest" ? 11 : sort == "updated" ? 3 : sort == "downloads" || query == "" ? 6 : 2)}&sortOrder=desc";
        if (inst != null && ptype != "modpack") { q += $"&gameVersion={Uri.EscapeDataString((string)inst["mc_version"])}"; if (ptype == "mod") q += $"&modLoaderType={(ModLoader(inst) == "forge" ? 1 : 4)}"; }
        var d = CfGet(q); var hits = new JsonArray();
        foreach (var m in d["data"].AsArray()) hits.Add(new JsonObject { ["project_id"] = ((long)m["id"]).ToString(), ["title"] = (string)m["name"], ["author"] = (string)m["authors"]?[0]?["name"] ?? "", ["description"] = (string)m["summary"], ["icon"] = (string)m["logo"]?["url"],
            ["downloads"] = (long?)m["downloadCount"] ?? 0, ["installed"] = false, ["url"] = (string)m["links"]?["websiteUrl"], ["categories"] = new JsonArray() });
        return new JsonObject { ["hits"] = hits, ["total"] = Math.Min((int?)d["pagination"]?["totalCount"] ?? 0, 10000), ["offset"] = offset };
    }
    public static JsonObject CfInstall(JsonObject inst, string ptype, string pid, string fileId = null)
    {
        var ctype = Key(ptype); var mc = (string)inst["mc_version"]; var ldr = ModLoader(inst);
        var q = $"/mods/{int.Parse(pid)}/files?gameVersion={Uri.EscapeDataString(mc)}" + (ptype == "mod" ? $"&modLoaderType={(ldr == "forge" ? 1 : 4)}" : "");
        var files = CfGet(q)["data"].AsArray().Where(f => fileId == null || ((long)f["id"]).ToString() == fileId).OrderByDescending(f => (string)f["fileDate"]).ToList();
        if (files.Count == 0) throw new ApiError("Bu sürüm için uyumlu dosya yok.");
        var file = files[0]; var url = (string)file["downloadUrl"]; var title = (string)CfGet($"/mods/{int.Parse(pid)}")["data"]["name"];
        if (url == null) return new JsonObject { ["installed"] = new JsonArray(), ["skipped"] = false, ["manual"] = new JsonArray { new JsonObject { ["title"] = title, ["url"] = $"https://www.curseforge.com/minecraft/{(ptype == "mod" ? "mc-mods" : ptype == "shader" ? "shaders" : "texture-packs")}/{(string)CfGet($"/mods/{int.Parse(pid)}")["data"]["slug"]}" } } };
        var fname = Regex.Replace(Path.GetFileName((string)file["fileName"]), @"[^\w\-. +()\[\]]", "_"); var sha1 = (file["hashes"] as JsonArray)?.FirstOrDefault(h => (int)h["algo"] == 1)?["value"]?.ToString();
        Net.Download(url, Path.Combine(App.ContentDir(inst, ctype), fname), sha1).GetAwaiter().GetResult();
        lock (App.DataLock) { var idx = LoadIndex(inst); idx[$"{ctype}/{fname}"] = new JsonObject { ["project_id"] = pid, ["title"] = title, ["version"] = (string)file["displayName"], ["version_id"] = ((long)file["id"]).ToString() }; App.WriteJson(IndexPath(inst), idx); }
        return new JsonObject { ["installed"] = new JsonArray { title }, ["skipped"] = false, ["manual"] = new JsonArray() };
    }

    // ---- modpack (.mrpack, Modrinth/Fabric)
    public static readonly JsonObject Job = new() { ["state"] = "idle", ["message"] = "", ["progress"] = 0.0 };
    public static void ModpackInstallAsync(string pid, string versionId)
    {
        if ((string)Job["state"] == "running") throw new ApiError("Başka bir modpack kuruluyor.");
        Job["state"] = "running"; Job["message"] = "Paket bilgisi alınıyor..."; Job["progress"] = 0.0;
        Task.Run(() =>
        {
            JsonObject inst = null;
            try
            {
                var ver = versionId != null ? Net.Json($"{MR}/version/{versionId}") : Net.Json($"{MR}/project/{pid}/version").AsArray()[0]; var pr = Net.Json($"{MR}/project/{pid}");
                var f = ver["files"].AsArray().FirstOrDefault(x => (bool?)x["primary"] == true) ?? ver["files"][0]; var tmp = Path.Combine(App.Home, "tmp", (string)f["filename"]); Net.Download((string)f["url"], tmp, null, (string)f["hashes"]?["sha512"]).GetAwaiter().GetResult();
                using var z = ZipFile.OpenRead(tmp); string Read(string n) { using var r = new StreamReader(z.GetEntry(n).Open()); return r.ReadToEnd(); }
                var idxj = JsonNode.Parse(Read("modrinth.index.json")); var deps = idxj["dependencies"] as JsonObject; var mc = (string)deps["minecraft"];
                if (deps["fabric-loader"] == null) throw new ApiError("Bu launcher yalnızca Fabric modpack'lerini kurar.");
                inst = Instances.Create(((string)pr["title"]).Length > 32 ? ((string)pr["title"])[..32] : (string)pr["title"], mc, "fabric", 0, null);
                var root = Path.GetFullPath(App.InstanceDir(inst)); var files = idxj["files"].AsArray(); int n = 0; long total = 0;
                foreach (var fe in files) { if ((string)fe["env"]?["client"] == "unsupported") { n++; continue; }
                    var rel = ((string)fe["path"]).Replace('\\', '/'); var dest = Path.GetFullPath(Path.Combine(root, rel)); if (!dest.StartsWith(root + Path.DirectorySeparatorChar) || BlockedExt(dest)) throw new ApiError("Pakette güvensiz dosya yolu.");
                    var u = ((JsonArray)fe["downloads"]).Select(x => (string)x).First(x => x.StartsWith("https://")); Net.Download(u, dest, null, (string)fe["hashes"]?["sha512"]).GetAwaiter().GetResult();
                    total += (long)fe["fileSize"]; if (total > 2L << 30) throw new ApiError("Paket çok büyük."); Job["progress"] = ++n / (double)files.Count; Job["message"] = $"İndiriliyor {n}/{files.Count}"; }
                foreach (var pre in new[] { "overrides/", "client-overrides/" })
                    foreach (var e in z.Entries.Where(en => en.FullName.StartsWith(pre) && en.Length > 0))
                    { var dest = Path.GetFullPath(Path.Combine(root, e.FullName[pre.Length..])); if (!dest.StartsWith(root + Path.DirectorySeparatorChar) || BlockedExt(dest)) continue; Directory.CreateDirectory(Path.GetDirectoryName(dest)); e.ExtractToFile(dest, true); }
                Job["state"] = "done"; Job["message"] = (string)pr["title"]; Job["instance"] = (string)inst["id"]; IdentifyAsync(inst);
            }
            catch (Exception e) { if (inst != null) Instances.Remove(inst); Job["state"] = "error"; Job["message"] = e.Message; }
        });
    }
    static bool BlockedExt(string p) => new[] { ".exe", ".bat", ".cmd", ".ps1", ".vbs", ".scr", ".msi", ".lnk", ".com", ".jse", ".wsf" }.Any(e => p.ToLower().EndsWith(e));
}
