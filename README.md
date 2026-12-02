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

## GitHub Pages (gh-pages dalı)

Site, launcher deposunun (`rivendeniz/Riven-Launcher-`) `gh-pages` dalından yayınlanır. Bu klasör kendi git geçmişine sahiptir; `gh-pages` ile ortak geçmişi olmadığı için gönderim `--force` ile yapılır.

İlk yayın veya güncelleme:

```sh
git remote add origin https://github.com/rivendeniz/Riven-Launcher-.git   # ilk seferde
git push --force origin main:gh-pages
```

Ardından depo ayarlarında **Settings > Pages > Build and deployment**:

- **Source:** Deploy from a branch
- **Branch:** `gh-pages` — **Folder:** `/ (root)`
- **Save**

Yayın adresi: `https://rivendeniz.github.io/Riven-Launcher-/`

> `.nojekyll` dosyası Jekyll işlemesini kapatır; repoda kalmalı. Kurulum paketleri (`.exe`, `.deb`) bu repoya eklenmez; indirme kartları sürüm etiketli dosyaları **doğrudan indirir** (ör. `releases/download/v2.4.0/...`), Releases sayfasına yönlendirmez. `server.mjs` yayında gerekmez; yalnızca yerel önizleme sunucusudur.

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