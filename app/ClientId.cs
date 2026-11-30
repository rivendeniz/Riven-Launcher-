namespace Riven;

// Microsoft (Azure) uygulama Client ID'si. Buraya bir kere yaz; doluysa Hesap sayfasında Client ID kutusu görünmez
// ve kullanıcılar sadece "Microsoft ile giriş yap" der. Boş bırakırsan eskisi gibi kutuya elle girilir.
// GitHub Actions'ta MS_CLIENT_ID secret'ı tanımlıysa derleme sırasında otomatik doldurulur.
public static class BakedAuth
{
    // Prism Launcher'ın herkese açık, Mojang onaylı Azure uygulaması. Cihaz kodu akışını destekler;
    // bu sayede kullanıcı hiçbir Client ID girmeden microsoft.com/link üzerinden giriş yapabilir.
    // Kendi uygulamanı kaydettirirsen bu değeri değiştir (aka.ms/mce-reviewappid onayı gerekir).
    public const string ClientId = "c36a9fb6-4f2a-41ff-90bd-ae7cc92031eb";
}
