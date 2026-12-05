# Riven Launcher (C# + C++)

Python sürümünün birebir yeniden yazımı. **Web arayüzü (web/) değişmedi**; yeni arka uç aynı `/api/...` sözleşmesini konuşur.

| Katman | Dil | İçerik |
|---|---|---|
| `app/` | C# (.NET 8) | HTTP sunucu + rotalar, pencere (Photino: WebView2 / WebKitGTK), Minecraft kurulum/başlatma, Microsoft girişi, Modrinth/CurseForge, skin, Discord RPC, FPS Boost, güncelleme |
| `core/` | C++17 | SHA-1, çevrimdışı UUID (MD5), PNG çözme/yazma + skin 64x32→64x64 + slim algılama, oyun sürecini başlatma/öldürme (satır satır log), dizin boyutu (P/Invoke ile çağrılır) |

Masaüstü sürümü **Windows (Setup.exe)** ve **Linux (.deb)** içindir. Android projesi `android/` altında, Amethyst Android tabanında ayrı modül olarak bulunur.

## Derleme
Gerekenler: .NET 8 SDK, CMake, C++17 derleyici, zlib.
- Linux .deb: `packaging/deb/build-deb.sh 2.4.5 amd64`
- Windows: `.github/workflows/build.yml` (vcpkg zlib + Inno Setup) ya da elle: `cmake -S core -B build/core` → `dotnet publish app -r win-x64 --self-contained` → `packaging/installer.iss`
- GitHub'a `v2.4.5` etiketi gönderilince her iki paket de üretilir ve release'e eklenir.

## Durum (dürüst not)
Bu ortamda .NET SDK yoktu: **C# kısmı derlenmedi/çalıştırılmadı**. C++ çekirdek derlendi ve Python (hashlib/uuid) çıktısıyla karşılaştırıldı (SHA-1, çevrimdışı UUID, PNG/skin: doğru).
İlk derlemede küçük derleme hataları çıkabilir.

Python'dan birebir taşınmayanlar / sadeleştirilenler:
- Oyun içi Riven teması: `riven_ui.py`'nin renk/cam/HUD'ı dinamik üreten kısmı taşınmadı; hazır `riven_pack/day|night` klasörleri zip'lenip kullanılır (vurgu rengi/cam ayarı kaydedilir ama pakete işlenmez).
- Resmi launcher oturumunu içe aktarma (`imported`) yok; yalnızca cihaz kodu girişi + çevrimdışı.
- Modpack: Modrinth `.mrpack` ve CurseForge `manifest.json` paketleri Fabric / Forge olarak kurulabilir. Yayıncı indirme iznini kapattığı CurseForge mod dosyaları, kurulum özetinde elle indirme bağlantısıyla gösterilir. Quilt / NeoForge henüz desteklenmiyor.
- OptiFine (1.8–1.13) ve Forge kurulumu yeniden yazıldı, gerçek sürümlerle test edilmedi.
- `/diagnose`, `/project/info` ve dünya listesi dönüş alanları tahmin edildi; arayüzde eksik alan görürsen söyle.
- Refresh token: Windows'ta DPAPI, Linux'ta 0600 dosya (keyring yok).

## Android

Android uygulaması ve derleme yönergeleri [android/RIVEN_ANDROID.md](android/RIVEN_ANDROID.md) dosyasındadır. Uygulama Amethyst-Android motorunu Riven adıyla paketler; masaüstü ve Android sürümleri 2.4.5 kullanır.
