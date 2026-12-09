// Oyun çökmelerini otomatik analiz eder, kullanıcıya sorulacak düzeltme önerisi üretir.
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Riven;

public static class Crash
{
    static readonly object Lk = new();
    static JsonObject pending;
    static readonly Regex Exc = new(@"^(?:Caused by:\s*)?(?:[A-Za-z_$][\w$]*\.)+[A-Za-z_$][\w$]*(?:Exception|Error)(?::|\s|$)", RegexOptions.Compiled);
    static readonly string[] RamHints = { "outofmemoryerror", "java heap space", "gc overhead limit exceeded", "unable to create new native thread" };
    static readonly string[] JavaHints = { "unsupportedclassversionerror", "compiled by a more recent version of the java runtime", "could not find or load main class", "invalid source release" };
    static readonly string[] FileHints = { "failed to download", "download failed", "hash mismatch", "invalid or corrupt jarfile", "unable to access jarfile", "zip end header", "crc mismatch", "error downloading" };
    static readonly string[] ModHints = { "missing or unsupported mandatory dependencies", "requires version", "incompatible mod", "modresolutionexception", "formattedexception", "nosuchmethoderror", "nosuchfielderror", "classnotfoundexception", "noclassdeffounderror", "mixinapplyerror", "mixinapplyfailed", "duplicate mods", "mod resolution" };
    static readonly string[] GpuHints = { "glfw error", "failed to create window", "opengl", "wgl", "pixel format", "gfx_init", "nvoglv64", "atio6axx", "ig8icd", "d3dcompiler" };
    static readonly string[] AuthHints = { "invalid session", "failed to login", "authentication", "session expired", "401 unauthorized" };
    static readonly string[] NetHints = { "unknownhost", "connect timed out", "sslhandshake", "unable to resolve", "connection refused", "sun.net" };

    public static JsonObject Snapshot() { lock (Lk) return pending?.DeepClone() as JsonObject; }
    public static string PendingName(string iid) { lock (Lk) return (string)pending?["instance_id"] == iid ? (string)pending["name"] : null; }
    public static void ClearFor(string iid) { lock (Lk) if ((string)pending?["instance_id"] == iid) pending = null; }
    public static void Dismiss()
    {
        lock (Lk) pending = null;
        bool idle; lock (Instances.LaunchLock) idle = App.Running.Count == 0 && App.Preparing == null;
        if (idle && App.Status.StartsWith("Oyun çöktü")) { App.Status = "Hazır"; App.ProgValue = 0; App.ProgMax = 1; }
    }

    // Süreç kapandıktan hemen sonra çağrılır: yeni crash-report / hs_err / hata logu arar.
    public static void FromRun(JsonObject inst, string gd, int rc, DateTime started, List<string> runLines)
    {
        try
        {
            var since = started.AddSeconds(-15);
            var rep = Newest(Path.Combine(gd, "crash-reports"), "crash-*.txt", since);
            var hs = Newest(gd, "hs_err_pid*.log", since);
            if (rc == 0 && rep == null && hs == null) return;
            var log = LogText(gd, runLines, started);
            var j = Build(inst, gd, rc, ReadTail(rep, 400_000), ReadTail(hs, 60_000), log);
            if (j == null) return;
            if (rep != null || hs != null) MarkSeen(gd, rep ?? hs);
            lock (Lk) pending = j;
        }
        catch (Exception e) { App.Log("Çökme analizi atlandı: " + e.Message); }
    }

    // Oyun hiç başlamadan hata aldığında (Worker catch) çağrılır.
    public static void FromError(JsonObject inst, string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        try
        {
            var gd = App.InstanceDir(inst); var low = message.ToLowerInvariant();
            string kind = "launch", title = "Oyun başlatılamadı", advice = "Onarım, sürüm dosyalarını ve Java çalışma zamanını yeniden hazırlar.";
            JsonObject fix = new() { ["action"] = "repair", ["label"] = "Sürümü onar ve başlat" };
            if (low.Contains("java bulunamadı")) { kind = "java"; title = "Java bulunamadı"; }
            else if (low.Contains("internet") || low.Contains("ulaşılamadı") || low.Contains("indirilemedi") || low.Contains("timed out") || low.Contains("offline"))
            { kind = "net"; title = "Bağlantı hatası"; fix = null; advice = "İnternet bağlantını kontrol edip oyunu tekrar başlat."; }
            else if (low.Contains("kurulamadı")) { kind = "files"; title = "Sürüm kurulumu tamamlanamadı"; }
            var o = new JsonObject
            {
                ["instance_id"] = (string)inst["id"], ["name"] = (string)inst["name"], ["rc"] = -1, ["at"] = Now(),
                ["kind"] = kind, ["title"] = title, ["detail"] = message.Length > 500 ? message[..500] : message,
                ["advice"] = advice, ["mods"] = CountMods(gd), ["ram"] = (int?)inst["ram"] ?? 0, ["fix"] = fix, ["detail_log"] = ""
            };
            lock (Lk) pending = o;
        }
        catch { }
    }

    // Launcher yeniden açıldığında, son oynanıştan sonra oluşmuş ve gösterilmemiş raporu bulur.
    public static void ScanOnStartup()
    {
        double bestT = 0; JsonObject best = null;
        foreach (var inst in App.LoadInstances().OfType<JsonObject>())
        {
            try
            {
                var lp = (double?)inst["last_played"] ?? 0; if (lp <= 0) continue;
                var gd = App.InstanceDir(inst); var since = DateTimeOffset.FromUnixTimeMilliseconds((long)(lp * 1000.0)).UtcDateTime.AddSeconds(-15);
                if (since < DateTime.UtcNow.AddDays(-14)) since = DateTime.UtcNow.AddDays(-14);
                var rep = Newest(Path.Combine(gd, "crash-reports"), "crash-*.txt", since);
                var hs = Newest(gd, "hs_err_pid*.log", since);
                var f = rep ?? hs; if (f == null || Seen(gd) == Path.GetFileName(f)) continue;
                var t = new DateTimeOffset(File.GetLastWriteTimeUtc(f)).ToUnixTimeSeconds(); if (t <= bestT) continue;
                var j = Build(inst, gd, 1, ReadTail(rep, 400_000), ReadTail(hs, 60_000), "");
                if (j == null) continue;
                MarkSeen(gd, f); bestT = t; best = j;
            }
            catch { }
        }
        if (best != null)
        {
            lock (Lk) pending = best;
            bool idle; lock (Instances.LaunchLock) idle = App.Running.Count == 0 && App.Preparing == null;
            if (idle) App.Status = "Oyun çöktü: " + (string)best["name"];
        }
    }

    // Kullanıcı "otomatik düzelt" dediğinde seçilen aksiyonu uygular ve oyunu yeniden başlatır.
    public static JsonObject Fix(JsonObject inst, string action)
    {
        var id = (string)inst["id"];
        bool busy; lock (Instances.LaunchLock) busy = App.Running.ContainsKey(id) || App.Preparing == id;
        if (busy) throw new ApiError("Oyun hâlâ çalışıyor; düzeltme için kapanmasını bekle.");
        if (action is not ("ram" or "disable_mods" or "repair" or "relaunch")) throw new ApiError("Bilinmeyen düzeltme.");
        var snap = Snapshot();
        if ((string)snap?["instance_id"] != id) throw new ApiError("Bu instance için bekleyen çökme raporu yok.");
        switch (action)
        {
            case "ram":
            {
                int cur = (int)inst["ram"]; int add = Math.Max(1024, (int?)snap["fix"]?["add"] ?? 4096);
                int nu = Math.Min(32768, cur + add);
                if (nu == cur) throw new ApiError("RAM zaten üst sınırda; mod sayısını azaltmayı dene.");
                lock (App.DataLock)
                {
                    var a = App.LoadInstances();
                    foreach (var x in a.OfType<JsonObject>().Where(o => (string)o["id"] == id)) x["ram"] = nu;
                    App.WriteJson(App.InstancesFile, a);
                }
                App.Log($"{inst["name"]}: çökme sonrası RAM {cur} MB → {nu} MB.");
                break;
            }
            case "disable_mods": DisableMods(inst); break;
        }
        var fresh = App.GetInstance(id);
        Dismiss();
        Instances.Launch(fresh, action == "repair");
        return new JsonObject { ["ok"] = true, ["action"] = action };
    }

    static void DisableMods(JsonObject inst)
    {
        var md = Path.Combine(App.InstanceDir(inst), "mods"); if (!Directory.Exists(md)) return; int n = 0;
        foreach (var f in Directory.GetFiles(md, "*.jar"))
        {
            if (Path.GetFileName(f).StartsWith(App.RivenModPrefix, StringComparison.OrdinalIgnoreCase)) continue;
            try { if (!File.Exists(f + ".disabled")) { File.Move(f, f + ".disabled"); n++; } } catch { }
        }
        App.Log($"{inst["name"]}: çökme sonrası {n} mod devre dışı bırakıldı.");
    }

    static JsonObject Build(JsonObject inst, string gd, int rc, string report, string hs, string log)
    {
        var all = (report + "\n" + hs + "\n" + log).ToLowerInvariant();
        var mods = CountMods(gd); int ram = (int?)inst["ram"] ?? 4096;
        string kind, title;
        if (RamHints.Any(all.Contains)) { kind = "ram"; title = "Bellek (RAM) yetersiz kaldı"; }
        else if (hs.Contains("fatal error has been detected", StringComparison.OrdinalIgnoreCase) || hs.Contains("exception_access_violation", StringComparison.OrdinalIgnoreCase)) { kind = "jvm"; title = "Java çalışma zamanı çöktü"; }
        else if (JavaHints.Any(all.Contains)) { kind = "java"; title = "Java sürümü uyumsuz"; }
        else if (FileHints.Any(all.Contains)) { kind = "files"; title = "Oyun dosyaları bozuk veya eksik"; }
        else if (ModHints.Any(all.Contains)) { kind = "mods"; title = "Mod kaynaklı başlatma hatası"; }
        else if (GpuHints.Any(all.Contains)) { kind = "gpu"; title = "Ekran kartı / OpenGL başlatılamadı"; }
        else if (AuthHints.Any(all.Contains)) { kind = "auth"; title = "Oturum doğrulanamadı"; }
        else if (NetHints.Any(all.Contains)) { kind = "net"; title = "İndirme / bağlantı hatası"; }
        else { kind = "unknown"; title = "Oyun beklenmedik şekilde kapandı"; }

        var desc = FirstLine(report, "Description:");
        var exc = FirstException(report) ?? FirstException(log);
        var detail = kind switch
        {
            "ram" => $"Oyun {ram} MB RAM ile başlatılırken Java belleği tükendi. Mod ve shader yükü arttıkça daha fazla RAM gerekir.",
            "mods" => mods > 0 ? "Modlardan biri oyunu başlatırken hata verdi; uyumsuz sürüm veya eksik bağımlılık olabilir." : "Başlatma sırasında bir oyun hatası oluştu.",
            "java" => "Oyun dosyaları bu makinedeki Java sürümüyle uyumsuz görünüyor veya Java bulunamadı.",
            "files" => "Kütüphane veya varlık dosyalarında bozulma/eksik indirme var gibi görünüyor.",
            "gpu" => "OpenGL/ekran kartı başlatılamadı; sürücü eski ya da grafik ayarı sorunlu olabilir.",
            "jvm" => "Java sanal makinesi çöktü (JVM fatal error). Çoğunlukla grafik sürücüsü ya da bozuk mod kaynaklıdır.",
            "auth" => "Oturum doğrulanamadı; giriş biletinin süresi dolmuş olabilir.",
            "net" => "Oyun dosyaları indirilemedi veya sunucuya ulaşılamadı.",
            _ => rc > 0 ? $"Oyun {rc} çıkış koduyla, hata ayrıntısı bırakmadan kapandı." : "Oyun hata ayrıntısı bırakmadan kapandı."
        };
        if (desc != null) detail += " (" + desc + ")";
        if (kind == "mods") { var md = ModDependency(log); if (md != null) detail += " (" + md + ")"; }
        if (exc != null && kind is "mods" or "java" or "jvm" or "unknown") detail += " · " + exc;

        JsonObject fix = kind switch
        {
            "ram" => ram < 32768 - 1024 ? new JsonObject { ["action"] = "ram", ["add"] = Math.Min(4096, 32768 - ram), ["label"] = "RAM'i artır ve yeniden başlat" } : null,
            "mods" => mods > 0 ? new JsonObject { ["action"] = "disable_mods", ["label"] = "Modları kapat ve başlat" } : new JsonObject { ["action"] = "repair", ["label"] = "Sürümü onar ve başlat" },
            "jvm" => mods > 0 ? new JsonObject { ["action"] = "disable_mods", ["label"] = "Modları kapat ve başlat" } : null,
            "java" or "files" or "unknown" => new JsonObject { ["action"] = "repair", ["label"] = "Sürümü onar ve başlat" },
            "auth" => new JsonObject { ["action"] = "relaunch", ["label"] = "Tekrar dene" },
            _ => null
        };
        var advice = kind switch
        {
            "ram" => "Bellek artırımı yetmezse mod sayısını azalt veya shader'ları kapat.",
            "mods" => "Otomatik düzeltme tüm modları (Riven Tag hariç) kapatır; sonra modları tek tek açıp suçluyu bulabilirsin.",
            "java" => "Onarım, eksik/uyumsuz Java çalışma zamanını yeniden hazırlar.",
            "files" => "Onarım, bozuk kütüphane ve varlık dosyalarını yeniden indirir.",
            "gpu" => "Ekran kartı sürücünü güncelle ve oyun içi shader ayarını kapat.",
            "jvm" => mods > 0 ? "Modları kapatmayı dene; sürücü güncellemesi de yardımcı olur." : "Ekran kartı sürücünü güncelle; sürerse Java sürümünü değiştir.",
            "auth" => "Tekrar başlatmak oturum biletini yeniler.",
            "net" => "Bağlantını kontrol edip oyunu tekrar başlat.",
            _ => "Onarım çoğu başlatma sorununu çözer; sürerse konsol çıktısını incele."
        };
        return new JsonObject
        {
            ["instance_id"] = (string)inst["id"], ["name"] = (string)inst["name"], ["rc"] = rc, ["at"] = Now(),
            ["kind"] = kind, ["title"] = title, ["detail"] = detail, ["advice"] = advice,
            ["mods"] = mods, ["ram"] = ram, ["fix"] = fix, ["detail_log"] = Excerpt(report, hs, log)
        };
    }

    static string Excerpt(string report, string hs, string log)
    {
        var parts = new List<string>(); var desc = FirstLine(report, "Description:"); if (desc != null) parts.Add("Description: " + desc);
        var exc = FirstException(report); if (exc != null) parts.Add(exc);
        if (!string.IsNullOrEmpty(hs)) parts.Add("— JVM —\n" + string.Join("\n", hs.Split('\n').Take(6).Select(x => x.TrimEnd('\r'))));
        var lg = Interesting(log); if (!string.IsNullOrEmpty(lg)) parts.Add("— Log —\n" + lg);
        var s = string.Join("\n", parts); return s.Length > 4000 ? s[..4000] : s;
    }

    static string Interesting(string log)
    {
        if (string.IsNullOrWhiteSpace(log)) return "";
        var keep = new List<string>();
        foreach (var raw in log.Split('\n'))
        {
            var l = raw.TrimEnd('\r'); if (l.Length > 300) l = l[..300];
            if (l.Contains("ERROR]") || l.Contains("FATAL") || l.Contains("Exception") || l.StartsWith("Caused by:")
                || l.Contains("REQUESTED BY", StringComparison.OrdinalIgnoreCase) || l.Contains("MOD ID:", StringComparison.OrdinalIgnoreCase) || l.Contains("requires version", StringComparison.OrdinalIgnoreCase)) keep.Add(l);
        }
        if (keep.Count == 0) keep = log.Split('\n').Select(x => x.TrimEnd('\r')).Where(x => x.Trim().Length > 0).TakeLast(12).ToList();
        var s = string.Join("\n", keep.TakeLast(12)); return s.Length > 2600 ? s[^2600..] : s;
    }

    static string ModDependency(string log)
    {
        var lines = log.Split('\n').Select(x => x.TrimEnd('\r').Trim()).ToArray();
        for (int i = 0; i < lines.Length; i++)
        {
            if (!lines[i].Contains("Missing or unsupported mandatory dependencies", StringComparison.OrdinalIgnoreCase)) continue;
            var msg = lines[i];
            for (int j = i + 1; j < Math.Min(lines.Length, i + 4); j++)
                if (lines[j].Contains("Mod ID", StringComparison.OrdinalIgnoreCase) || lines[j].Contains("Requested by", StringComparison.OrdinalIgnoreCase)) { msg += " — " + lines[j]; break; }
            return msg.Length > 240 ? msg[..240] : msg;
        }
        return null;
    }

    static string FirstLine(string txt, string prefix)
    {
        foreach (var raw in txt.Split('\n'))
        {
            var l = raw.Trim().TrimEnd('\r');
            if (l.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return l[prefix.Length..].Trim();
        }
        return null;
    }

    static string FirstException(string txt)
    {
        if (string.IsNullOrWhiteSpace(txt)) return null;
        foreach (var raw in txt.Split('\n'))
        {
            var l = raw.Trim().TrimEnd('\r');
            if (l.Length is < 10 or > 400 || l.StartsWith("//") || l.StartsWith("at ")) continue;
            if (Exc.IsMatch(l)) return l;
        }
        return null;
    }

    static string LogText(string gd, List<string> runLines, DateTime started)
    {
        try
        {
            var f = Path.Combine(gd, "logs", "latest.log");
            if (File.Exists(f) && File.GetLastWriteTimeUtc(f) >= started.AddSeconds(-30)) { var t = ReadTail(f, 96 * 1024); if (!string.IsNullOrWhiteSpace(t)) return t; }
        }
        catch { }
        return runLines == null ? "" : string.Join("\n", runLines.TakeLast(120));
    }

    static string ReadTail(string path, int max)
    {
        if (string.IsNullOrEmpty(path)) return "";
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            fs.Seek(Math.Max(0, fs.Length - max), SeekOrigin.Begin);
            using var sr = new StreamReader(fs, Encoding.UTF8); return sr.ReadToEnd();
        }
        catch { return ""; }
    }

    static string Newest(string dir, string pattern, DateTime since)
    {
        if (!Directory.Exists(dir)) return null;
        return Directory.GetFiles(dir, pattern).Select(f => new FileInfo(f)).Where(f => f.LastWriteTimeUtc >= since)
            .OrderByDescending(f => f.LastWriteTimeUtc).Select(f => f.FullName).FirstOrDefault();
    }

    static int CountMods(string gd)
    {
        try { var d = Path.Combine(gd, "mods"); return Directory.Exists(d) ? Directory.GetFiles(d, "*.jar").Count(f => !Path.GetFileName(f).StartsWith(App.RivenModPrefix, StringComparison.OrdinalIgnoreCase)) : 0; }
        catch { return 0; }
    }

    static void MarkSeen(string gd, string reportPath) { try { File.WriteAllText(Path.Combine(gd, ".crash-seen"), Path.GetFileName(reportPath)); } catch { } }
    static string Seen(string gd) { try { var f = Path.Combine(gd, ".crash-seen"); return File.Exists(f) ? File.ReadAllText(f).Trim() : null; } catch { return null; } }
    static long Now() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
}
