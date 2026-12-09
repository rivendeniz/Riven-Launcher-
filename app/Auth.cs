// Hesap: cevrimdisi ad + Microsoft (cihaz kodu akisi -> Xbox -> XSTS -> Minecraft).
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Riven;

public static class Auth
{
    const string MsAuth = "https://login.microsoftonline.com/consumers/oauth2/v2.0";
    const string Scope = "XboxLive.signin offline_access";
    // Resmi Minecraft Launcher uygulaması (00000000402b5328) v1 cihaz kodu akışı kullanır;
    // giriş sayfasında uygulama adı "Minecraft Launcher" görünür.
    const string LegacyConnect = "https://login.live.com/oauth20_connect.srf";
    const string LegacyToken = "https://login.live.com/oauth20_token.srf";
    const string LegacyRedirect = "https://login.live.com/oauth20_desktop.srf";
    const string LegacyScope = "service::user.auth.xboxlive.com::MBI_SSL";
    public static JsonObject Account;            // {name,id,access_token,refresh_token}
    static DateTime accountT; static readonly string TokFile = Path.Combine(App.Home, "ms_refresh.bin");
    public static JsonObject Device = new() { ["status"] = "idle", ["message"] = "", ["uri"] = "" };
    static string deviceCode;

    // ---- refresh token deposu: Windows DPAPI, Linux 0600 dosya
    static void StoreToken(string t)
    {
        Directory.CreateDirectory(App.Home); byte[] raw = Encoding.UTF8.GetBytes(t);
        if (OperatingSystem.IsWindows()) raw = ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(TokFile, raw); if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(TokFile, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
    static string LoadToken()
    {
        try { var raw = File.ReadAllBytes(TokFile); if (OperatingSystem.IsWindows()) raw = ProtectedData.Unprotect(raw, null, DataProtectionScope.CurrentUser); return Encoding.UTF8.GetString(raw); } catch { return null; }
    }
    public static bool Baked => BakedAuth.ClientId != "";
    public static string ClientId => Baked ? BakedAuth.ClientId : App.CfgStr("client_id");
    public static bool Legacy => Baked && BakedAuth.ClientId == "00000000402b5328";

    static JsonNode Form(string url, Dictionary<string, string> d)
    {
        using var r = Net.Send(Net.Req(url, HttpMethod.Post, new FormUrlEncodedContent(d)), ok: false).GetAwaiter().GetResult();
        return JsonNode.Parse(r.Content.ReadAsStringAsync().GetAwaiter().GetResult());
    }
    static JsonObject Chain(string msAccess, string refresh)
    {
        var xbl = Net.PostJson("https://user.auth.xboxlive.com/user/authenticate", new JsonObject { ["Properties"] = new JsonObject { ["AuthMethod"] = "RPS", ["SiteName"] = "user.auth.xboxlive.com", ["RpsTicket"] = "d=" + msAccess }, ["RelyingParty"] = "http://auth.xboxlive.com", ["TokenType"] = "JWT" });
        var xsts = Net.PostJson("https://xsts.auth.xboxlive.com/xsts/authorize", new JsonObject { ["Properties"] = new JsonObject { ["SandboxId"] = "RETAIL", ["UserTokens"] = new JsonArray { (string)xbl["Token"] } }, ["RelyingParty"] = "rp://api.minecraftservices.com/", ["TokenType"] = "JWT" });
        var uhs = (string)xsts["DisplayClaims"]["xui"][0]["uhs"];
        var mc = Net.PostJson("https://api.minecraftservices.com/authentication/login_with_xbox", new JsonObject { ["identityToken"] = $"XBL3.0 x={uhs};{(string)xsts["Token"]}" });
        var tok = (string)mc["access_token"];
        JsonNode prof; try { prof = Net.Json("https://api.minecraftservices.com/minecraft/profile", ("Authorization", "Bearer " + tok)); }
        catch (HttpRequestException) { throw new ApiError("Bu Microsoft hesabında Minecraft Java Edition yok."); }
        return new JsonObject { ["name"] = (string)prof["name"], ["id"] = (string)prof["id"], ["access_token"] = tok, ["refresh_token"] = refresh };
    }
    public static JsonObject Refresh(string rt)
    {
        var d = Legacy
            ? Form(LegacyToken, new() { ["client_id"] = ClientId, ["grant_type"] = "refresh_token", ["refresh_token"] = rt, ["scope"] = LegacyScope, ["redirect_uri"] = LegacyRedirect })
            : Form(MsAuth + "/token", new() { ["client_id"] = ClientId, ["grant_type"] = "refresh_token", ["refresh_token"] = rt, ["scope"] = Scope });
        if (d["access_token"] == null) throw new ApiError("Oturum yenilenemedi: " + (string)d["error_description"]);
        var a = Chain((string)d["access_token"], (string)d["refresh_token"] ?? rt); Set(a); return a;
    }
    static void Set(JsonObject a) { Account = a; accountT = DateTime.UtcNow; StoreToken((string)a["refresh_token"]); }
    public static void AutoLogin()
    {
        var t = LoadToken(); if (t == null || ClientId == "") return;
        try { Refresh(t); App.Log("Microsoft oturumu geri yüklendi: " + (string)Account["name"]); } catch (Exception e) { App.Log("Otomatik giriş başarısız: " + e.Message); }
    }
    public static JsonObject Data => Account != null && !App.Cfg.ContainsKey("force_offline") ? Account : null;

    public static JsonObject Info() => new()
    {
        ["has_session"] = Account != null, ["name_set"] = Data != null || (App.Cfg.ContainsKey("offline_name") && !string.IsNullOrWhiteSpace(App.CfgStr("offline_name", ""))), ["imported"] = false, ["mode"] = Data != null ? "microsoft" : "offline",
        ["name"] = Data != null ? (string)Data["name"] : App.CfgStr("offline_name", "Player"), ["offline_name"] = App.CfgStr("offline_name", "Player"),
        ["client_id"] = Baked ? "" : ClientId, ["client_id_baked"] = Baked, ["keyring"] = true, ["curseforge"] = !string.IsNullOrEmpty(Content.CfKey())
    };
    public static (string user, string uuid, string token) Current()
    {
        var d = Data;
        if (d != null && (DateTime.UtcNow - accountT).TotalSeconds > 6 * 3600) { try { d = Refresh((string)d["refresh_token"]); } catch (Exception e) { App.Log("Token yenilenemedi, eskisiyle denenecek: " + e.Message); } }
        if (d != null) return ((string)d["name"], (string)d["id"], (string)d["access_token"]);
        var n = App.CfgStr("offline_name", "Player"); return (n, Native.OfflineUuid(n), "0");
    }
    public static JsonObject SetOffline(string name)
    {
        if (!Regex.IsMatch(name, @"^\w{3,16}$")) throw new ApiError("Ad 3-16 karakter olmalı (harf, rakam, _).");
        App.Cfg["offline_name"] = name; App.SaveCfg(); return Info();
    }
    public static JsonObject Mode(string mode)
    {
        if (mode == "offline") App.Cfg["force_offline"] = true;
        else if (Account == null) throw new ApiError("Önce Microsoft hesabıyla giriş yap.");
        else App.Cfg.Remove("force_offline");
        App.SaveCfg(); return Info();
    }
    public static JsonObject Logout() { Account = null; App.Cfg.Remove("force_offline"); App.SaveCfg(); try { File.Delete(TokFile); } catch { } return Info(); }

    // ---- tarayıcıyla giriş (OAuth2 yetkilendirme kodu + PKCE, localhost yönlendirmesi)
    static int browserGen;
    static string B64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    public static JsonObject BrowserStart()
    {
        if (ClientId == "") throw new ApiError("Önce Azure client id gir (Hesap sayfası).");
        int gen = ++browserGen; deviceCode = null;
        var tl = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); tl.Start(); int port = ((System.Net.IPEndPoint)tl.LocalEndpoint).Port; tl.Stop();
        var redirect = $"http://localhost:{port}/";
        var l = new System.Net.HttpListener(); l.Prefixes.Add(redirect); l.Start();
        var verifier = B64Url(RandomNumberGenerator.GetBytes(32)); var state = B64Url(RandomNumberGenerator.GetBytes(16));
        var challenge = B64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var url = MsAuth + "/authorize?client_id=" + Uri.EscapeDataString(ClientId) + "&response_type=code&response_mode=query&redirect_uri=" + Uri.EscapeDataString(redirect)
            + "&scope=" + Uri.EscapeDataString(Scope) + "&state=" + state + "&code_challenge=" + challenge + "&code_challenge_method=S256&prompt=select_account";
        Device = new JsonObject { ["status"] = "pending", ["message"] = "", ["uri"] = url };
        Task.Run(() => BrowserWait(l, gen, redirect, verifier, state));
        App.OpenUrl(url);
        return new JsonObject { ["uri"] = url, ["expires_in"] = 300 };
    }
    static void BrowserWait(System.Net.HttpListener l, int gen, string redirect, string verifier, string state)
    {
        try
        {
            var t = l.GetContextAsync();
            if (!t.Wait(TimeSpan.FromMinutes(5))) { if (gen == browserGen) { Device["status"] = "error"; Device["message"] = "Giriş süresi doldu."; } return; }
            var ctx = t.Result; var q = System.Web.HttpUtility.ParseQueryString(ctx.Request.Url.Query);
            string code = q["code"], err = q["error_description"] ?? q["error"];
            bool good = code != null && q["state"] == state && gen == browserGen;
            var html = Encoding.UTF8.GetBytes("<!doctype html><meta charset=utf-8><title>Riven Launcher</title><body style=\"font-family:system-ui;background:#0b1020;color:#e8eefc;display:grid;place-items:center;height:100vh;margin:0\"><div style=\"text-align:center\"><h2>" + (good ? "Giriş tamamlandı" : "Giriş başarısız") + "</h2><p>Bu sekmeyi kapatıp Riven Launcher'a dönebilirsin.</p></div>");
            ctx.Response.ContentType = "text/html; charset=utf-8"; ctx.Response.ContentLength64 = html.Length; ctx.Response.OutputStream.Write(html); ctx.Response.Close();
            if (gen != browserGen) return;
            if (!good) { Device["status"] = "error"; Device["message"] = err ?? "Giriş iptal edildi."; return; }
            var tok = Form(MsAuth + "/token", new() { ["client_id"] = ClientId, ["grant_type"] = "authorization_code", ["code"] = code, ["redirect_uri"] = redirect, ["code_verifier"] = verifier, ["scope"] = Scope });
            if (tok["access_token"] == null) { Device["status"] = "error"; Device["message"] = (string)tok["error_description"] ?? "Token alınamadı."; return; }
            Set(Chain((string)tok["access_token"], (string)tok["refresh_token"])); App.Cfg.Remove("force_offline"); App.SaveCfg();
            Device["status"] = "ok"; Device["message"] = (string)Account["name"]; Skins.SyncAsync();
        }
        catch (Exception e) { if (gen == browserGen) { Device["status"] = "error"; Device["message"] = e.Message; } }
        finally { try { l.Close(); } catch { } }
    }

    // ---- cihaz kodu
    public static JsonObject DeviceStart()
    {
        if (ClientId == "") throw new ApiError("Önce Azure client id gir (Hesap sayfası).");
        var d = Legacy
            ? Form(LegacyConnect, new() { ["client_id"] = ClientId, ["scope"] = LegacyScope, ["response_type"] = "device_code" })
            : Form(MsAuth + "/devicecode", new() { ["client_id"] = ClientId, ["scope"] = Scope });
        if (d["device_code"] == null) throw new ApiError("Cihaz kodu alınamadı: " + (string)d["error_description"]);
        deviceCode = (string)d["device_code"]; var uri = (string)d["verification_uri"];
        Device = new JsonObject { ["status"] = "pending", ["message"] = "", ["uri"] = uri };
        int interval = (int?)d["interval"] ?? 5, expires = (int?)d["expires_in"] ?? 900;
        Task.Run(() => Poll(deviceCode, interval, expires));
        return new JsonObject { ["user_code"] = (string)d["user_code"], ["display_uri"] = uri.Replace("https://", "").TrimEnd('/'), ["uri"] = uri, ["expires_in"] = expires };
    }
    static void Poll(string code, int interval, int expires)
    {
        var end = DateTime.UtcNow.AddSeconds(expires);
        while (DateTime.UtcNow < end && code == deviceCode)
        {
            Thread.Sleep(interval * 1000);
            try
            {
                var t = Legacy
                    ? Form(LegacyToken, new() { ["client_id"] = ClientId, ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code", ["device_code"] = code })
                    : Form(MsAuth + "/token", new() { ["client_id"] = ClientId, ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code", ["device_code"] = code });
                var err = (string)t["error"];
                if (err == "authorization_pending") continue; if (err == "slow_down") { interval += 5; continue; }
                if (err != null) { Device["status"] = "error"; Device["message"] = (string)t["error_description"]; return; }
                Set(Chain((string)t["access_token"], (string)t["refresh_token"])); App.Cfg.Remove("force_offline"); App.SaveCfg();
                Device["status"] = "ok"; Device["message"] = (string)Account["name"]; Skins.SyncAsync(); return;
            }
            catch (Exception e) { Device["status"] = "error"; Device["message"] = e.Message; return; }
        }
        if (code == deviceCode) { Device["status"] = "error"; Device["message"] = "Kodun süresi doldu."; }
    }
    public static void DeviceOpen() { App.OpenUrl((string)Device["uri"] ?? "https://www.microsoft.com/link"); }
}
