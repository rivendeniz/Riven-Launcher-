# Riven Android

Android uygulaması `android/` altındadır; Android App 2.4.5, masaüstü uygulaması da 2.4.5 sürümünü kullanır. Android tarafı AngelAuraMC/Amethyst-Android tabanını kullanır ve Amethyst lisans dosyasını korur.

Android sürümünde Riven adı ve simgesi, yatay başlatıcı ekranı, Microsoft hesabıyla oturum açma, yerel hesapla başlatmayı engelleme, GitHub Release güncelleme denetimi ve dört işlemci mimarisi için uygulamanın içine gömülü MobileGlues kitaplıkları bulunur. Amethyst altyapısı Minecraft sürümlerini kurar, Java çalışma zamanını indirir, Fabric/Forge/NeoForge kurar, Modrinth ve CurseForge mod paketlerini içe alır ve cihazla uyumlu çizicileri seçer. Her Minecraft sürümü her cihaz, çizici ve mod birleşiminde çalışmayabilir.

## Yerel derleme

`android/` klasöründen `powershell -ExecutionPolicy Bypass -File .\prepare-dependencies.ps1` komutunu çalıştırıp klasörü Android Studio ile aç. JDK 8 ve 21, Android SDK Platform 36.1 ve 37, NDK 27.3.13750724 ve 28.2.13676358, CMake 3.22.1 ve Gradle 9.6.1 gerekir. Amethyst'in NDK yönergeleri boşluk içeren kaynak yollarında derlemenin bozulabileceğini belirtiyor; bu deponun klasör adı boşluk içerdiğinden, yerel derleme için boşluksuz yola bir kopya kullan.

GitHub Actions ana dala yapılan push ve PR'da debug APK üretir. Release etiketi için imzalı APK'nın GitHub Release'e eklenmesi amacıyla şu Actions sırları gereklidir:

- `ANDROID_KEYSTORE_BASE64`: Base64 biçimindeki Android imzalama anahtarı
- `ANDROID_KEYSTORE_PASSWORD`: Keystore parolası
- `ANDROID_KEY_ALIAS`: Anahtar etiketi
- `ANDROID_KEY_PASSWORD`: Anahtar parolası

Her sürümde aynı imzalama anahtarını kullan. Bu anahtar yoksa debug APK Actions çıktısı olarak alınır; Android içi güncelleyici için imzalı APK üretilmez. Android güncellemeyi indirdikten sonra kurulumu sistem ekranında kullanıcı onaylar.

## Lisanslar

Amethyst-Android, GNU LGPL sürüm 3 lisansıyla dağıtılır; lisans metni bu klasörde korunmuştur. Kaynak kodun yerel değişiklikleri Riven deposunda bulunur.

MobileGlues 2.0.0 yerel kitaplıkları [resmî MobileGlues dağıtımından](https://github.com/MobileGL-Dev/MobileGlues-release/releases/tag/V2.0.0) alınmıştır. LGPL-2.1 lisansı `app_pojavlauncher/src/main/assets/licenses/MOBILEGLUES_LICENSE` dosyasındadır. Karşılık gelen kaynak sürüm [MobileGlues kaynak deposundaki commit fbc4e412e353302607ba36489b2dd573b5becb25](https://github.com/MobileGL-Dev/MobileGlues/tree/fbc4e412e353302607ba36489b2dd573b5becb25) noktasındadır. AndroidX Graphics Path kitaplığı Apache-2.0 lisanslıdır; lisans metni `app_pojavlauncher/src/main/assets/licenses/ANDROIDX_APACHE2_LICENSE` dosyasına eklendi.

Android sürümü lisanslı Microsoft hesabı gerektirir; crackli/çevrimdışı hesapla sahiplik kontrolünü aşma akışı yoktur.