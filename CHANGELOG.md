## 2.4.9
- Hazır dünyalar: "Geçersiz tür" hatası giderildi. CurseForge'dan dünya arama, sürüm filtresi ve kurulum eklendi; indirilen dünya `saves` klasörüne güvenli biçimde açılır (zip-slip korumalı), kurulu dünyalar listede CurseForge etiketiyle görünür.
- Sunucu ekleme: "Unable to cast object of type Tag to type List<ServerList+Tag>" hatası giderildi (servers.dat yazımı).
- Oyun başlatma: Windows'ta "SHA-1 uyuşmuyor" hatası giderildi; yerel çekirdek Türkçe/Unicode karakterli kullanıcı yollarındaki dosyaları açamıyordu. Artık geniş karakterli yol kullanılır ve gerekirse C# SHA-1'e geçilir.

## 2.4.8
- Android projesi (`android/`), Android derleme iş akışı ve Android/APK'ya ait tüm kod, belge ve mobil arayüz kalıntıları kaldırıldı. Launcher yalnızca Windows (Setup.exe) ve Linux (.deb) içindir.

## 2.4.2
- Lunex Vanilla ana sayfadaki öneri kartından çıkarıldı; Sunucular bölümünde normal bir sunucu satırı olarak görünür.
- Sunucu öneri etiketi, özel tanıtım kartı ve doğrudan katılma akışı kaldırıldı.

## 2.4.0
- Oyun çökünce otomatik teşhis: çökme raporu, JVM `hs_err` ve `latest.log` incelenir; "sorunu otomatik düzelteyim mi?" penceresi teknik detaylarla açılır. RAM artırma, modları kapatma, sürümü onarma ve tekrar deneme önerileri tek tıkla uygulanır; oyun launcher kapalıyken çöktüyse sonraki açılışta yakalanır.
- `riven_core` DLL bulunamazsa dahili C# çekirdeği devreye girer; oyun başlatma, hash/UUID, skin dönüştürme ve tüm özellikler çalışmaya devam eder.
- Hesap sayfasındaki 3D karakter düzeltildi: kenar çatlakları giderildi, katmanlar dışa taşınmıyor, döndürme zaman tabanlı ve akıcı.
- Arayüz performansı: sahne arka planı hedef ~120 FPS'e çıkarıldı, sekme gizliyken çizim durur, gereksiz yeniden çizimler kaldırıldı.
- Sunucular bölümü: instance kendi `servers.dat` dosyasını kullanır; Lunex "Minecraft listende" durumu tema renginden bağımsız yeşil görünür. Ana sayfa Lunex kartından "RIVEN PARTNERİ" etiketi kaldırıldı.
- Yılbaşı stüdyosu hazır kombinleri animasyonlu uygulanır; yeni yıl temalı logo ve süs görselleri eklendi.

## 2.3.10
- Mod/proje ayrıntı sayfasına uyumlu sürüm listeleri, galeri ve kurulu sürüm bilgisi eklendi; eksik API alanlarının arayüzü çökertmesi önlendi.

## 2.3.9
- Mod açıklama sayfasındaki proje kimliği uyuşmazlığı düzeltildi; Modrinth ve CurseForge ayrıntıları doğru açılır.
- CurseForge modpack kurulumu dosya bilgilerini toplu alır; arşiv ve mod indirme aşamaları ilerleme mesajı gösterir.
- Minecraft sunucu listesi seçili instance'ın `servers.dat` dosyasındaki kayıtları gösterir; düz ve gzip NBT biçimleri desteklenir.

## 2.3.8
- Modrinth / CurseForge arama sonuçlarında boş sayısal alanlar güvenli biçimde ele alınıyor.
- JSON yazımı ve API yanıtları .NET 8 serializer resolver ayarıyla sabitlendi; boş CurseForge kimlikleri açıklayıcı hata veriyor.

## 2.3.7
- Lunex Vanilla önerilen sunucu alanı ve sunucu adresini kopyalama düğmesi eklendi.
- Modrinth `.mrpack` ve CurseForge modpack kurulumu Fabric / Forge desteğiyle genişletildi.
- Instance ekranına Minecraft sunucu listesi eklendi; Lunex Vanilla listene kaydedilebilir veya 1.21.11 instance'ından doğrudan açılabilir.
- Lunex Vanilla kartında resmi LX görseli ve doğru web sitesi bağlantısı kullanılıyor.

## 2.3.5
- Microsoft girişi: Resmi Minecraft Launcher uygulama kimliği (`00000000402b5328`) derlemeye gömülü (`app/ClientId.cs`). Kullanıcı Azure Client ID girmez, Hesap sayfasında kutu çıkmaz; giriş sayfasında uygulama "Minecraft Launcher" olarak görünür. GitHub Actions'ta `MS_CLIENT_ID` secret'ı tanımlıysa derleme sırasında bu değer kullanılır.
- Microsoft girişi kodla: "Microsoft ile giriş yap" düğmesi launcher'da bir kod gösterir, microsoft.com/link otomatik açılır, kod girilip giriş bitince launcher kendiliğinden devam eder (v1 cihaz kodu akışı; yönlendirme adresi ya da ek Azure ayarı gerekmez).
- "Premium (resmi launcher)" kartı kaldırıldı. Discord durumu artık sabit uygulama kimliğiyle çalışır: Application ID kutusu ve kurulum yazısı kalktı, sadece aç/kapat seçenekleri var.

## 2.2.5
- Pencere daha büyük açılır (çalışma alanının ~%94'ü, en çok 1920x1120). Sol çubuk yeniden boyutlandırıldı: logo 64 px, instance ve alt düğmeler 50 px, çubuk genişliği 88 px; varsayılan renkler turkuaz.
- Görev çubuğu / Alt+Tab simgesi: pencere simgesi artık açıkça (WM_SETICON) yeni logoya ayarlanır; eski yeşil R logosu görünmez. Görev çubuğunda eski sabitlenmiş kısayol varsa kaldırıp yeniden sabitleyin.
- Yayın (release) işi: Linux .deb derlemesi hata verse bile Windows kurulum dosyası release'e eklenir.
- Sol üstteki logoya tıklayınca / üstüne gelince çıkan kare gölge ve odak halkası kaldırıldı.

## 2.1.5
- Karşılama / ilk açılış ekranı akıcı: yalnızca transform+opacity animasyonu (blur, blend, backdrop-filter kaldırıldı), ekran açılırken arka plan shader'ı durur, ana sayfa tek seferde ve karşılama bitince çizilir (önceden iki kez çiziliyordu), pencere ekrana göre boyutlanmadan animasyon başlamaz.
- Pencere köşeleri yuvarlak (Windows 11'de DWM, Windows 10'da pencere bölgesi). Açılış boyutu büyütüldü (çalışma alanının ~%86'sı, en çok 1760x1040). Sol çubuk kompakt (düğmeler 44 px, alçak pencerede 38 px), instance sayısı pencere yüksekliğine göre ayarlanır; pencere ekrana göre küçük açılırsa açılışta bir kere büyütülüp ortalanır.
- Otomatik güncelleme tamamen sessiz: kurulum/indirme penceresi açılmaz (`/VERYSILENT`), launcher kendiliğinden kapanıp yeniden açılır.
- Giriş ekranı kaldırıldı: oyuncu adı bir kere kaydedilince "Kim oynuyor?" ekranı bir daha çıkmaz. Açılışta sadece logo + "RIVEN LAUNCHER" + aurora arka plan kısa süre görünür (tıklayınca geçilir). İlk açılışta aynı ekranda sadece ad kutusu çıkar; ad bilgisayara kaydedilir. Ad sonradan Hesap sayfasından değiştirilebilir.

## 2.1.1
- Otomatik güncelleme düzeltildi: "Kur" düğmesi artık gerçekten kuruyor (daha önce hiçbir şey yapmıyordu). Windows'ta indirme bitince kendiliğinden kurulur (oyun açıksa kapanınca), kurulum bitince launcher yeniden açılır. Linux'ta pkexec ile `dpkg -i` denenir.

## 2.1.0
### Pencere
- Çerçevesiz pencere: sağ üstte küçült / büyüt / kapat düğmeleri, üst çubuktan sürükleme, kenarlardan boyutlandırma (Photino `SetChromeless`, `/api/win/*` rotaları).
- Açılış boyutu ekrana göre hesaplanır (çalışma alanının ~%78'i; en az 1180x740, en çok 1600x960); ne tam ekran ne küçük. Alt sınır 1000x660.
- Kurulum: kısayollar `riven.ico`'yu açıkça kullanır, eski kısayollar silinir ve kurulum sonunda Windows simge önbelleği yenilenir (eski logo kalıyordu).

### Forge / OptiFine düzeltmeleri
- Forge: kurulu sürüm araması artık `<mc>-` önekiyle yapılır (1.20 için 1.20.1 Forge'u yanlış seçilmiyordu); sürümler sayısal sıralanır (47.10 > 47.2); `Forge` büyük/küçük harf fark etmez.
- Forge: yükleyici Windows'ta `java.exe` ile çalışır (çıktı konsola düşer), başarısız olursa hata mesajına yükleyicinin son satırları eklenir.
- OptiFine: önizleme (pre) sürümleri atlanır, yama adları doğal sıralanır (G10 > G9); kurulu sürüm seçimi de aynı kurala uyar.

### Görsel yenileme
- Yeni logo: arkada buzlu cam küp, önde parlak cam 3B "R", ışık parıltıları; 16 px dahil net.
- `riven.ico` (16–256), favicon'lar, `web/logo.svg`, kurulum sihirbazı görselleri yenilendi.
- `web/refine.css`: renkler aynı kalarak boşluk, hizalama, hero kart, ızgara ve odak halkaları düzenlendi.
- `web/bgfx.js`: yeni arka plan (akan aurora, süzülen cam küpler, yıldız tozu); giriş ekranı aynı zemine ve cam karta geçti.

# Değişiklikler

## 2.0.0 — Büyük güncelleme
- **Yeniden yazım:** Launcher artık Python yerine **C# (.NET 8)** ana uygulama + **C++17** yerel çekirdek.
  - C++: SHA-1, çevrimdışı UUID, PNG/skin işleme, oyun süreci yönetimi, dizin boyutu.
  - C#: sunucu/rotalar, Minecraft kurulumu (Vanilla/Fabric/Forge/OptiFine, Java otomatik indirme), Microsoft girişi, Modrinth/CurseForge, skin, Discord, FPS Boost, güncelleme.
- **Yeni görünüm:** Liquid glass arayüz (cam yüzeyler, imleci izleyen parlama) ve yeşil olmayan, hareketli gece mavisi arka plan. Konsoldan `rivenGlass(false)` ile kapatılabilir.
- **Varsayılan renk Turkuaz** oldu; Yeşil renk seçeneklerinde duruyor. Uygulama ikonu (pencere, görev çubuğu, exe), favicon ve kurulum sihirbazı görselleri de turkuaz.
- **Android kaldırıldı.** Yalnızca Windows (Setup.exe) ve Linux (.deb).
- Aynı web arayüzü ve API sözleşmesi korundu.
- Bilinenler: CurseForge modpack kurulumu ve resmi launcher oturumunu içe aktarma henüz yok; oyun içi temanın dinamik vurgu/cam üretimi taşınmadı.
