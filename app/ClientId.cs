namespace Riven;

// Microsoft (Azure) uygulama Client ID'si. Buraya bir kere yaz; doluysa Hesap sayfasında Client ID kutusu görünmez
// ve kullanıcılar sadece "Microsoft ile giriş yap" der. Boş bırakırsan eskisi gibi kutuya elle girilir.
// GitHub Actions'ta MS_CLIENT_ID secret'ı tanımlıysa derleme sırasında otomatik doldurulur.
public static class BakedAuth
{
    // Resmi Minecraft Launcher uygulamasının herkese açık kimliği. Giriş sayfasında uygulama adı
    // "Minecraft Launcher" görünür; v1 cihaz kodu akışıyla (login.live.com) microsoft.com/link
    // üzerinden kodsuz Client ID girişi gerekmeden oturum açılır. Auth.Legacy bu ID'ye göre açılır.
    // Kendi uygulamanı kaydettirirsen bu değeri değiştir (aka.ms/mce-reviewappid onayı gerekir).
    public const string ClientId = "00000000402b5328";
}
