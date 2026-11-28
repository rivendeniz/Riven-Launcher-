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
    public static string ClientId => App.CfgStr("client_id");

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
        var d = Form(MsAuth + "/token", new() { ["client_id"] = ClientId, ["grant_type"] = "refresh_token", ["refresh_token"] = rt, ["scope"] = Scope });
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
        ["client_id"] = ClientId, ["client_id_baked"] = false, ["keyring"] = true, ["curseforge"] = !string.IsNullOrEmpty(Content.CfKey())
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

    // ---- cihaz kodu
    public static JsonObject DeviceStart()
    {
        if (ClientId == "") throw new ApiError("Önce Azure client id gir (Hesap sayfası).");
        var d = Form(MsAuth + "/devicecode", new() { ["client_id"] = ClientId, ["scope"] = Scope });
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
                var t = Form(MsAuth + "/token", new() { ["client_id"] = ClientId, ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code", ["device_code"] = code });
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
