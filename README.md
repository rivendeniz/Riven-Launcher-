# Riven Launcher — Web Sitesi

Riven Launcher v2.4.0 tanıtım sitesi. Derleme adımı olmayan, tamamen statik bir sitedir (HTML + CSS + JS); GitHub Pages, Cloudflare Pages veya herhangi bir statik sunucuda doğrudan çalışır.

## İçerik

| Yol | Açıklama |
|---|---|
| `index.html` | Tek sayfa: hero, Yılbaşı Stüdyosu, özellikler, Lunex Vanilla, sürüm notları ve indirme bölümleri (TR/EN dil değiştirici) |
| `assets/` | Logo, yılbaşı logoları (SVG), favicon'lar ve Lunex logosu |
| `scripts/bgfx.js` | WebGL sıvı ipek + aurora arka planı |
| `scripts/newyear-fx.js` | Kar, piksel orman, ışık zinciri ve havai fişekler |
| `scripts/app.js` | Yılbaşı Stüdyosu, 3B karakter, süsler, dil değiştirici, indirme bağlantıları |
| `styles/main.css` | Tüm stiller (Liquid Glass, yılbaşı teması, duyarlı düzen) |
| `server.mjs` | Yalnızca yerel önizleme için opsiyonel Node.js sunucusu (yayına gerek yok) |

## Yerel önizleme

Node.js 18+ ile:

```sh
node server.mjs
```

Ardından `http://127.0.0.1:4173/` adresini aç.

## GitHub Pages

1. Bu klasörü kendi deposuna gönder (`main` dalı):

   ```sh
   git init -b main
   git add .
   git commit -m "Riven Launcher website"
   git remote add origin https://github.com/<kullanici>/<depo>.git
   git push -u origin main
   ```

2. Depo ayarlarında **Settings > Pages > Source** bölümünü **GitHub Actions** yap.
   `.github/workflows/pages.yml` her `main` push'unda siteyi otomatik yayınlar.
   (Alternatif: Source olarak "Deploy from a branch" seçip `main` / `/ (root)` kullan; `.nojekyll` dosyası hazır.)

3. Yayın adresi: `https://<kullanici>.github.io/<depo>/`

> Not: `server.mjs` yayında gerekmez; yalnızca yerel önizleme sunucusudur. Kurulum paketleri (`.exe`, `.deb`) bu repoya eklenmez — indirme kartları doğrudan [GitHub Releases](https://github.com/rivendeniz/Riven-Launcher-/releases) sayfasına gider.

## Sürüm güncellerken

Sürüm numarası `index.html` içinde birçok yerde (başlık, alt bilgi, sürüm notları, Linux kurulum komutu) `data-tr` / `data-en` çiftleriyle geçer. Yeni sürümde:

- `index.html` içindeki `2.4.0` ve `v2.4.0` metinlerini güncelle,
- sürüm notları bölümüne yeni kart ekle,
- `README.md` ve gerekirse `server.mjs` içinde değişiklik gerekmez.

## Linux kurulumu (site metniyle uyumlu)

```sh
sudo apt install ./RivenLauncher_2.4.0_amd64.deb
```

Gerekenler: WebKitGTK 4.1 veya 4.0, GTK 3, zlib1g, libc6 (APT otomatik kurar); `xdg-utils` önerilir.