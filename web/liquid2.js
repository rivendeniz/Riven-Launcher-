// Liquid Glass 2: kenar lensi için SVG kırılma filtreleri. Yalnızca Chromium (WebView2) tabanlı pencerede etkinleşir;
// WebKitGTK (Linux) url() backdrop-filter desteklemez, orada sade cam kalır. Bağımlılık yok.
(() => {
  try {
    const ua = navigator.userAgent;
    if (!/Chrome\/|Edg\//.test(ua) || /Mobile/.test(ua)) return;
    if (matchMedia('(prefers-reduced-transparency: reduce)').matches) return;
    // Kenarlara doğru ışığı büken yer değiştirme haritası (kırmızı = yatay, mavi = dikey kayma)
    const map = (w, h, r) => 'data:image/svg+xml,' + encodeURIComponent(
      `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}"><defs>` +
      `<linearGradient id="x" x1="0" x2="1"><stop offset="0" stop-color="#f00"/><stop offset="1" stop-color="#000"/></linearGradient>` +
      `<linearGradient id="y" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#00f"/><stop offset="1" stop-color="#000"/></linearGradient></defs>` +
      `<rect width="${w}" height="${h}" fill="#808080"/>` +
      `<rect width="${w}" height="${h}" rx="${r}" fill="url(#x)"/><rect width="${w}" height="${h}" rx="${r}" fill="url(#y)" style="mix-blend-mode:screen"/>` +
      `<rect x="${r * .6}" y="${r * .6}" width="${w - r * 1.2}" height="${h - r * 1.2}" rx="${r * .6}" fill="#808080" style="filter:blur(${r * .5}px)"/></svg>`);
    const ns = 'http://www.w3.org/2000/svg';
    const svg = document.createElementNS(ns, 'svg'); svg.id = 'riven-lens-defs'; svg.setAttribute('aria-hidden', 'true');
    const f = (id, w, h, r, scale) => `<filter id="${id}" x="0" y="0" width="100%" height="100%" color-interpolation-filters="sRGB">` +
      `<feImage href="${map(w, h, r)}" x="0" y="0" width="${w}" height="${h}" result="m" preserveAspectRatio="none"/>` +
      `<feDisplacementMap in="SourceGraphic" in2="m" scale="${scale}" xChannelSelector="R" yChannelSelector="B"/></filter>`;
    svg.innerHTML = f('riven-lens', 240, 600, 36, 26) + f('riven-lens-sm', 160, 48, 24, 14);
    document.body.appendChild(svg);
    document.documentElement.classList.add('lens');
  } catch (e) { /* efekt yok: sade cam */ }
})();
