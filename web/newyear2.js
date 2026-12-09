'use strict';
/* Riven · Yılbaşı 2: süsler + kişiselleştirme stüdyosu
   - düğmelerin üstüne karışık süsler (kar tepesi, kardan adam, baston şeker, çelenk, çam, çan, yıldız, hediye, buz sarkıtı, top)
   - instance logolarına Noel şapkası / geyik boynuzu / kar tepesi / yıldız
   - 3B karaktere şapka (Noel / bere / geyik boynuzu) ve atkı: giriş ekranında ve Hesap sayfasında
   - özel logolar (web/ny-logo-*.svg), güzelleştirilmiş giriş sahnesi
   - Hesap > "Yılbaşı stüdyosu": her şeyin rengi, türü, yoğunluğu (sunucuya kaydedilir: /api/nycfg)
   Yalnızca html[data-theme="newyear"] iken görünür. newyear.js'ten SONRA yüklenir.
   Kapatmak için index.html'den newyear2.css ve newyear2.js satırlarını sil. */
(() => {
  const NAME = 'newyear';
  const root = document.documentElement;
  const on = () => root.getAttribute('data-theme') === NAME;
  const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const T = (s) => (typeof tr === 'function' ? tr(s) : s);

  /* ============================================================ ayarlar */
  const DEF = {
    hat: 'santa', hatColor: '#e11d48', trimColor: '#ffffff', pomColor: '#ffffff',
    scarf: true, scarfColor: '#16a34a', scarf2: '#ffffff',
    btn: 'mix', kinds: ['cap', 'snowman', 'candy', 'holly', 'tree', 'bell', 'star', 'gift', 'icicle', 'ornament'], seed: 7,
    inst: 'hat', logo: 'hat',
    snow: 'mid', lightset: 'color', lights: true, forest: true, chip: true, scene: true, accent: '',
  };
  const ALL_KINDS = DEF.kinds.slice();
  let cfg = { ...DEF };
  let lastRaw = '';
  const norm = (o) => {
    const c = { ...DEF };
    if (o && typeof o === 'object') for (const k of Object.keys(DEF)) if (k in o && typeof o[k] === typeof DEF[k]) c[k] = o[k];
    c.kinds = (Array.isArray(c.kinds) ? c.kinds : DEF.kinds).filter((k) => ALL_KINDS.includes(k));
    return c;
  };
  try { const raw = localStorage.getItem('riven-ny-cfg'); if (raw) cfg = norm(JSON.parse(raw)); } catch (_) { /* depolama yok */ }
  window.nyCfg = cfg;

  const hex2rgb = (hx) => { const n = parseInt(hx.slice(1), 16); return [n >> 16, (n >> 8) & 255, n & 255]; };
  const rgb2hex = (r, g, b) => '#' + [r, g, b].map((v) => Math.max(0, Math.min(255, Math.round(v))).toString(16).padStart(2, '0')).join('');
  const mix = (hx, to, k) => { const a = hex2rgb(hx), b = hex2rgb(to); return rgb2hex(a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, a[2] + (b[2] - a[2]) * k); };
  const shade = (hx, k) => { const [r, g, b] = hex2rgb(hx); return `rgb(${Math.min(255, Math.round(r * k))},${Math.min(255, Math.round(g * k))},${Math.min(255, Math.round(b * k))})`; };
  const hash = (str) => { let x = 5381; for (let i = 0; i < str.length; i++) x = ((x << 5) + x + str.charCodeAt(i)) | 0; return Math.abs(x); };

  let accentEl = null;
  function applyAccent() {
    if (!accentEl) { accentEl = document.createElement('style'); accentEl.id = 'ny-accent'; document.head.append(accentEl); }
    if (/^#[0-9a-f]{6}$/i.test(cfg.accent)) {
      const g = cfg.accent, g2 = mix(g, '#ffffff', .32), g3 = mix(g, '#000000', .4);
      accentEl.textContent = `html[data-theme="newyear"]{--g:${g};--g2:${g2};--g3:${g3};--glow:${hex2rgb(g).join(',')}}`;
      root.setAttribute('data-ny-acc', '');
    } else { accentEl.textContent = ''; root.removeAttribute('data-ny-acc'); }
  }

  let ver = 1, saveT = 0, dirtyUntil = 0;
  function applyCfg(user) {
    window.nyCfg = cfg; ver++;
    root.style.setProperty('--ny-hat', cfg.hatColor); root.style.setProperty('--ny-trim', cfg.trimColor); root.style.setProperty('--ny-pom', cfg.pomColor);
    root.setAttribute('data-ny-lights', cfg.lights ? 'on' : 'off'); root.setAttribute('data-ny-chip', cfg.chip ? 'on' : 'off');
    root.setAttribute('data-ny-scene', cfg.scene ? 'on' : 'off');
    applyAccent();
    if (typeof window.nyRebuild === 'function') window.nyRebuild();
    applyLogos(); scanAll();
    window.dispatchEvent(new CustomEvent('nycfg'));
    if (user) {
      dirtyUntil = Date.now() + 6000;
      const raw = JSON.stringify(cfg); lastRaw = raw;
      clearTimeout(saveT);
      saveT = setTimeout(() => {
        try { localStorage.setItem('riven-ny-cfg', raw); } catch (_) { /* yoksay */ }
        if (typeof api === 'function') api('/nycfg', { method: 'POST', body: { cfg: raw } }).catch(() => {});
      }, 350);
    }
  }
  const set = (patch) => { cfg = { ...cfg, ...patch }; applyCfg(true); syncs.forEach((f) => f()); };
  const syncs = [];

  function fromState() {   // sunucudaki kayıtlı ayar (S.ny_cfg) geldiyse uygula
    try {
      if (typeof S !== 'object' || !S || typeof S.ny_cfg !== 'string' || !S.ny_cfg) return;
      if (Date.now() < dirtyUntil || S.ny_cfg === lastRaw) return;
      lastRaw = S.ny_cfg; cfg = norm(JSON.parse(S.ny_cfg)); applyCfg(false); syncs.forEach((f) => f());
    } catch (_) { /* bozuk kayıt */ }
  }
  setInterval(fromState, 1200);

  /* ============================================================ düğme süsleri */
  const ART = {
    cap: '<svg viewBox="0 0 100 14" preserveAspectRatio="none"><path d="M0 14V7C4 3 9 2 14 5C19 8 22 1 30 2C38 3 40 8 48 6C56 4 60 0 68 2C75 4 78 9 85 6C91 3 96 4 100 8V14Z" fill="#fff"/><path d="M0 11C10 14 20 9 30 12C42 15 52 9 64 12C76 15 88 10 100 12V14H0Z" fill="#cfe0f5"/><path d="M14 9v4a2 2 0 0 0 4 0V9zM58 9v5a2 2 0 0 0 4 0V9zM82 9v3a2 2 0 0 0 4 0V9z" fill="#fff"/></svg>',
    snowman: '<svg viewBox="0 0 24 34"><ellipse cx="12" cy="33" rx="9" ry="1.4" fill="#000" opacity=".25"/><circle cx="12" cy="26" r="8" fill="#f4f8ff" stroke="#bcd0ea" stroke-width=".6"/><circle cx="12" cy="15.5" r="6" fill="#fff" stroke="#bcd0ea" stroke-width=".6"/><circle cx="12" cy="9" r="5" fill="#fff" stroke="#bcd0ea" stroke-width=".6"/><path d="M7 12.4Q12 15.2 17 12.4l-.5 2.4Q12 16.8 7.6 14.8z" fill="#e11d48"/><circle cx="10.2" cy="8.2" r=".95" fill="#16213a"/><circle cx="13.8" cy="8.2" r=".95" fill="#16213a"/><path d="M12 9.6l5.2 1.2-5.2.9z" fill="#ff8a1f"/><circle cx="12" cy="18" r=".8" fill="#16213a"/><circle cx="12" cy="22" r=".8" fill="#16213a"/><path d="M6.4 15.5L1.6 12.4M17.6 15.5l4.8-3.1" stroke="#6b3f1d" stroke-width="1.2" stroke-linecap="round"/><path d="M7.6 6.4C7.8 3 9.8 1.4 12.4 1.4S16.2 3 16.4 6.4z" fill="#e11d48"/><rect x="6.8" y="5.8" width="10.4" height="2" rx="1" fill="#fff"/><circle cx="12.2" cy="1.2" r="1.3" fill="#fff"/></svg>',
    candy: '<svg viewBox="0 0 22 34"><path d="M16 33V10a6 6 0 0 0-12 0" fill="none" stroke="#fff" stroke-width="4.6" stroke-linecap="round"/><path d="M16 33V10a6 6 0 0 0-12 0" fill="none" stroke="#e11d48" stroke-width="4.6" stroke-linecap="round" stroke-dasharray="3.3 3.6"/><path d="M13.6 31V10M5.8 5.6a4.6 4.6 0 0 1 4-1.8" fill="none" stroke="#fff" stroke-width="1" opacity=".55" stroke-linecap="round"/></svg>',
    holly: '<svg viewBox="0 0 34 22"><path d="M2 15C6 4 16 4 17 12C12 15 7 17 2 15Z" fill="#15803d"/><path d="M32 15C28 4 18 4 17 12C22 15 27 17 32 15Z" fill="#16a34a"/><path d="M4 14C8 9 12 8 15 10M30 14C26 9 22 8 19 10" stroke="#0d5c2c" stroke-width=".8" fill="none"/><circle cx="17" cy="13.5" r="3.4" fill="#e11d48"/><circle cx="12.6" cy="15.6" r="3" fill="#d91f45"/><circle cx="21.6" cy="16" r="3" fill="#e11d48"/><circle cx="16" cy="12.4" r="1" fill="#fff" opacity=".8"/><circle cx="11.6" cy="14.6" r=".9" fill="#fff" opacity=".7"/><circle cx="20.6" cy="15" r=".9" fill="#fff" opacity=".7"/></svg>',
    tree: '<svg viewBox="0 0 22 30"><rect x="9.4" y="25" width="3.2" height="4.6" rx=".6" fill="#6b3f1d"/><path d="M1 26L21 26L11 14Z" fill="#0f7a4f"/><path d="M3 19.5L19 19.5L11 8.5Z" fill="#139a5f"/><path d="M5.2 13L16.8 13L11 3.2Z" fill="#1bb872"/><path d="M11 3.2L7.6 7.2Q11 6.2 14.4 7.2Z M11 8.5L6.4 13.4Q11 12 15.6 13.4Z" fill="#fff" opacity=".9"/><circle cx="6.5" cy="23" r="1.4" fill="#ff4d6a"/><circle cx="15.5" cy="23.6" r="1.4" fill="#ffd166"/><circle cx="11" cy="17.5" r="1.3" fill="#7dd3fc"/><path d="M11 0l1 2.2 2.3.2-1.8 1.5.6 2.3L11 5l-2.1 1.2.6-2.3L7.7 2.4 10 2.2z" fill="#ffd166" transform="translate(0 -.2)"/></svg>',
    bell: '<svg viewBox="0 0 22 26"><path d="M11 3C6.6 3 5 7 5 11v4L3 18h16l-2-3v-4c0-4-1.6-8-6-8z" fill="#ffd166"/><path d="M11 3C7.6 3 6.2 6 6 9.4c1-2.6 3-4 5-4z" fill="#fff" opacity=".6"/><path d="M5 11v4L3 18h4c-1-2-1.6-4-1.6-7z" fill="#000" opacity=".12"/><circle cx="11" cy="20.4" r="2.3" fill="#f59e0b"/><circle cx="11" cy="3" r="1.6" fill="#f59e0b"/><path d="M11 3C7 0 3 1 4 4c1.4 2 5 1 7-1zM11 3c4-3 8-2 7 1-1.4 2-5 1-7-1z" fill="#e11d48"/><circle cx="11" cy="3" r="1.5" fill="#b01030"/></svg>',
    star: '<svg viewBox="0 0 24 24"><path d="M12 1.2l3 7 7.6.6-5.8 4.9 1.8 7.4L12 17.2 5.4 21.1l1.8-7.4L1.4 8.8 9 8.2z" fill="#ffd166" stroke="#fff1c2" stroke-width="1.2" stroke-linejoin="round"/><path d="M12 4.6l1.4 3.8" stroke="#fff" stroke-width="1.2" stroke-linecap="round" opacity=".7"/></svg>',
    gift: '<svg viewBox="0 0 24 22"><rect x="3" y="9" width="18" height="12" rx="1.8" fill="#e11d48"/><rect x="3" y="9" width="5" height="12" rx="1.2" fill="#fff" opacity=".14"/><rect x="1.5" y="6" width="21" height="5" rx="1.6" fill="#fb4a68"/><rect x="10.2" y="6" width="3.6" height="15" fill="#ffd166"/><path d="M12 6C8 5 5.4 1.4 8 .8c2.6-.5 4 2.6 4 5.2zM12 6c4-1 6.6-4.6 4-5.2-2.6-.5-4 2.6-4 5.2z" fill="#ffd166"/><circle cx="12" cy="6" r="1.7" fill="#f5b638"/></svg>',
    icicle: '', // aşağıda üretilir
    ornament: '<svg viewBox="0 0 20 34"><path d="M10 0v8" stroke="#c9a227" stroke-width="1"/><rect x="7.6" y="6.6" width="4.8" height="3.6" rx="1" fill="#ffd166"/><circle cx="10" cy="20" r="9.6" fill="#e5384f"/><path d="M1.4 18C5 22 15 22 18.6 18" fill="none" stroke="#ffd166" stroke-width="1.6"/><circle cx="6.4" cy="15.2" r="2.6" fill="#fff" opacity=".55"/></svg>',
  };
  (() => {   // buz sarkıtları: tek sıra
    let p = ''; const n = 9, w = 100 / n;
    for (let i = 0; i < n; i++) { const x = i * w, hh = 8 + ((i * 37) % 7) * 1.6; p += `M${x + .6} 0H${x + w - .6}L${x + w / 2} ${hh}Z`; }
    ART.icicle = `<svg viewBox="0 0 100 18" preserveAspectRatio="none"><path d="${p}" fill="#d9ecff" stroke="#9fc4ee" stroke-width=".5" opacity=".95"/><path d="${p}" fill="#fff" opacity=".35" transform="translate(-.8 0)"/></svg>`;
  })();
  const KIND_NAME = { cap: 'Kar tepesi', snowman: 'Kardan adam', candy: 'Şeker', holly: 'Çelenk', tree: 'Çam', bell: 'Çan', star: 'Yıldız', gift: 'Hediye', icicle: 'Buz sarkıtı', ornament: 'Süs topu' };
  const STRETCH = new Set(['cap', 'icicle']);
  const SMALL_OK = new Set(['star', 'bell', 'holly', 'candy', 'cap', 'gift']);
  const SEL_BTN = '.btn, .rail-btn, .rail-add, .fps-btn, .who, .lg-go, .lg-ms';
  const SEL_INST = '.tile:not(.new) .tile-art, .hero .tile-art, .icon-preview, .ny-demo-art';

  function decorateBtn(el) {
    if (root.classList.contains('ny-leave')) return;
    const old = el.querySelector(':scope > .ny-d'); if (old) old.remove();
    el.__nyv = ver; el.__nyk = '';
    el.classList.remove('ny-has-d');
    if (!on() || cfg.btn === 'off' || !cfg.kinds.length) return;
    if (el.closest('.ny-nodeco')) return;
    const w = el.offsetWidth; if (!w) { el.__nyv = 0; return; }
    const sib = el.parentElement ? Array.prototype.indexOf.call(el.parentElement.children, el) : 0;
    const key = `${cfg.seed}|${el.className}|${(el.getAttribute('title') || el.textContent || '').trim().slice(0, 24)}|${sib}`;
    const hh = hash(key);
    const dens = { few: 28, mix: 55, all: 101 }[cfg.btn] || 55;
    if (hh % 100 >= dens) return;
    let pool = cfg.kinds; if (w < 64) pool = pool.filter((k) => SMALL_OK.has(k)); if (!pool.length) return;
    /* bazı düğmelerin üstüne kar birikir (kar tepesi süsü) */
    const kind = hh % 100 < 22 && cfg.kinds.includes('cap') ? 'cap' : pool[(hh >> 7) % pool.length];
    const pos = ['l', 'c', 'r'][(hh >> 13) % 3];
    const d = document.createElement('span');
    d.className = `ny-d ny-d-${kind} ny-p-${STRETCH.has(kind) ? 'x' : pos}`; d.setAttribute('aria-hidden', 'true'); d.innerHTML = ART[kind];
    const cs = getComputedStyle(el);
    if (cs.position === 'static') el.style.position = 'relative';
    if (cs.overflow !== 'visible') el.style.overflow = 'visible';
    el.classList.add('ny-has-d'); el.__nyk = kind; el.append(d);
  }

  const IH = {
    hat: '<svg viewBox="0 0 64 52"><path d="M7 41C9 19 25 5 45 9c9 2 14 10 13 20l-2 12z" style="fill:var(--ny-hat)"/><path d="M7 41C9 19 25 5 45 9c-9 4-17 14-19 32z" fill="#fff" opacity=".22"/><path d="M45 9c9 2 14 10 13 20l-2 12-8 0c3-9 2-22-3-32z" fill="#000" opacity=".2"/><rect x="3" y="37" width="58" height="13" rx="6.5" style="fill:var(--ny-trim)"/><rect x="3" y="44" width="58" height="6" rx="3" fill="#000" opacity=".1"/><circle cx="52" cy="11" r="7" style="fill:var(--ny-pom)"/><circle cx="50" cy="9" r="2.4" fill="#fff" opacity=".7"/></svg>',
    antler: '<svg viewBox="0 0 80 44"><g fill="none" stroke="#7a4a22" stroke-width="4.4" stroke-linecap="round"><path d="M27 42C25 30 19 22 12 10M21 25C15 24 10 20 6 15M24 31C30 27 32 22 32 16"/><path d="M53 42C55 30 61 22 68 10M59 25C65 24 70 20 74 15M56 31C50 27 48 22 48 16"/></g><g fill="none" stroke="#c28a4e" stroke-width="1.6" stroke-linecap="round" opacity=".8"><path d="M25.6 38C24 29 19 22 13.6 12.4M54.4 38C56 29 61 22 66.4 12.4"/></g></svg>',
    snow: '<svg viewBox="0 0 100 20" preserveAspectRatio="none"><path d="M0 20V9C4 4 9 3 14 6C19 9 23 1 31 3C39 5 41 10 49 8C57 6 61 1 69 3C76 5 79 10 86 7C92 4 97 5 100 9V20Z" fill="#fff"/><path d="M0 16C10 19 22 13 32 16C44 19 54 13 66 16C78 19 90 14 100 16V20H0Z" fill="#cfe0f5"/></svg>',
    star: ART.star,
  };
  function decorateInst(el) {
    if (root.classList.contains('ny-leave')) return;
    const old = el.querySelector(':scope > .ny-ih'); if (old) old.remove();
    el.__nyv = ver;
    if (!on() || cfg.inst === 'off' || !IH[cfg.inst === 'antler' ? 'antler' : cfg.inst]) return;
    const style = cfg.inst;
    const i = document.createElement('i');
    const flip = hash((el.getAttribute('title') || el.textContent || '') + (el.className || '')) % 2 === 1;
    i.className = `ny-ih ny-ih-${style}${flip ? ' flip' : ''}`; i.setAttribute('aria-hidden', 'true'); i.innerHTML = IH[style];
    const cs = getComputedStyle(el);
    if (cs.position === 'static') el.style.position = 'relative';
    if (cs.overflow !== 'visible') el.style.overflow = 'visible';
    el.append(i);
  }
  let scanQ = 0;
  function scanAll() {
    if (scanQ) return; scanQ = requestAnimationFrame(() => {
      scanQ = 0;
      document.querySelectorAll(SEL_BTN).forEach((el) => {
        if (el.__nyv === ver && (!el.__nyk || el.querySelector(':scope > .ny-d'))) return;
        decorateBtn(el);
      });
      document.querySelectorAll(SEL_INST).forEach((el) => {
        if (el.__nyv === ver && (cfg.inst === 'off' || !on() || el.querySelector(':scope > .ny-ih'))) return;
        decorateInst(el);
      });
      document.querySelectorAll('.rail-inst > .ny-ih').forEach((n) => n.remove());
      mountStudio(); decorateLogin(); applyLogos();
    });
  }

  /* ============================================================ logolar */
  const LOGO_SEL = '.rail .logo-img, .lg-brand img, .in-logo img, .wl-logo img';
  function applyLogos() {
    if (root.classList.contains('ny-leave')) return;
    document.querySelectorAll(LOGO_SEL).forEach((img) => {
      if (!img.dataset.nyOrig) img.dataset.nyOrig = img.getAttribute('src');
      const want = on() && cfg.logo !== 'plain' ? `/ny-logo-${cfg.logo}.svg` : img.dataset.nyOrig;
      if (img.getAttribute('src') !== want) img.setAttribute('src', want);
    });
    root.setAttribute('data-ny-logo', cfg.logo);
  }

  /* ============================================================ 3B karakter: şapka + atkı */
  const _mcFigure = (typeof mcFigure === 'function') ? mcFigure : null;
  function solid(S, w, hh, d, color, o = {}) {
    const f = [[w, hh, `translateZ(${d / 2 * S}px)`, 1], [w, hh, `rotateY(180deg) translateZ(${d / 2 * S}px)`, .66], [d, hh, `rotateY(-90deg) translateZ(${w / 2 * S}px)`, .84],
      [d, hh, `rotateY(90deg) translateZ(${w / 2 * S}px)`, .84], [w, d, `rotateX(90deg) translateZ(${hh / 2 * S}px)`, 1.14], [w, d, `rotateX(-90deg) translateZ(${hh / 2 * S}px)`, .6]];
    const b = document.createElement('div'); b.className = 'mc-box';
    b.style.transform = `translate3d(${(o.x || 0) * S}px,${(o.y || 0) * S}px,${(o.z || 0) * S}px) rotateZ(${o.rz || 0}deg) rotateX(${o.rx || 0}deg)`;
    f.forEach(([fw, fh, tf, k]) => {
      const e = document.createElement('div'); e.className = 'mc-face ny-face';
      e.style.cssText = `width:${fw * S}px;height:${fh * S}px;left:${-fw * S / 2}px;top:${-fh * S / 2}px;background:${shade(color, k)};transform:${tf}`;
      b.append(e);
    });
    return b;
  }
  function buildAcc(S, box) {
    box.replaceChildren();
    const c = cfg, A = (...a) => box.append(solid(S, ...a));
    if (c.hat === 'santa') {
      A(10.2, 2.2, 10.2, c.trimColor, { y: -17 });
      A(8.6, 2.6, 8.6, c.hatColor, { y: -19.3, z: -.2 });
      A(6.8, 2.4, 6.8, c.hatColor, { y: -21.3, z: -1.5, rx: 16 });
      A(5.2, 2.4, 5.2, c.hatColor, { y: -22.5, z: -3.6, rx: 38 });
      A(4, 2.4, 4, c.hatColor, { y: -21.8, z: -6.0, rx: 68 });
      A(3.4, 3.4, 3.4, c.pomColor, { y: -18.9, z: -7.4 });
    } else if (c.hat === 'beanie') {
      A(9.7, 2.8, 9.7, c.trimColor, { y: -17.2 });
      A(9, 3.8, 9, c.hatColor, { y: -20 });
      A(7, 1.8, 7, c.hatColor, { y: -22.7 });
      A(3.2, 3.2, 3.2, c.pomColor, { y: -24.9 });
    } else if (c.hat === 'antlers') {
      A(9.6, 1.4, 9.6, c.trimColor, { y: -16.9 });
      for (const sd of [-1, 1]) {
        A(1.3, 5.4, 1.3, c.hatColor, { x: sd * 3.1, y: -20, rz: sd * 16 });
        A(1.1, 3.2, 1.1, c.hatColor, { x: sd * 5.4, y: -21.4, rz: sd * 58 });
        A(1.1, 2.6, 1.1, c.hatColor, { x: sd * 3.4, y: -23.6, rz: sd * -26 });
      }
    }
    if (c.scarf) {
      A(8.9, 1.5, 4.9, c.scarfColor, { y: -7.2 });
      A(8.9, 1.5, 4.9, c.scarf2, { y: -5.8 });
      A(2.1, 6, 1, c.scarfColor, { x: 2.4, y: -3.2, z: 2.8 });
      A(2.14, 1.3, 1.04, c.scarf2, { x: 2.4, y: -3.5, z: 2.8 });
      A(2.1, .9, 1, shade(c.scarfColor, .8), { x: 2.4, y: .25, z: 2.8 });
    }
  }
  const figs = new Set();
  if (_mcFigure) {
    window.mcFigure = mcFigure = function (S = 9) {
      const f = _mcFigure(S);
      const fig = f.el.querySelector('.mc-fig');
      if (!fig) return f;
      const acc = document.createElement('div'); acc.className = 'mc-pivot ny-acc';
      const rec = { el: f.el, acc, S };
      const rebuild = () => {
        buildAcc(S, acc);
        acc.classList.remove('ny-accpop'); void acc.offsetWidth; acc.classList.add('ny-accpop');
      };
      rec.rebuild = rebuild; rebuild(); fig.append(acc); figs.add(rec);
      new MutationObserver(() => { if (acc.parentNode !== fig) fig.append(acc); }).observe(fig, { childList: true });
      return f;
    };
  }
  window.addEventListener('nycfg', () => { for (const r of figs) { if (!r.el.isConnected && r.seen) { figs.delete(r); continue; } if (r.el.isConnected) r.seen = true; r.rebuild(); } });

  /* ============================================================ giriş sahnesi */
  const tw = (n) => ` class="ny-tw" style="animation-delay:${(n * .37 % 2).toFixed(2)}s"`;
  function treeArt(x, y, sc, lights) {
    const c = ['#ff4d6a', '#ffd166', '#7dd3fc', '#86efac'];
    let s = `<g transform="translate(${x} ${y}) scale(${sc})"><rect x="94" y="296" width="32" height="44" rx="4" fill="#6b3f1d"/><polygon points="4,304 216,304 110,150" fill="#0f7a4f"/><polygon points="24,222 196,222 110,84" fill="#139a5f"/><polygon points="48,148 172,148 110,16" fill="#1bb872"/>`;
    s += '<path d="M110 150L64 210Q110 196 156 210Z M110 84L58 150Q110 134 162 150Z M110 16L74 62Q110 52 146 62Z" fill="#fff" opacity=".92"/>';
    if (lights) [[62, 268], [150, 280], [110, 236], [84, 182], [140, 194], [112, 120], [96, 80], [128, 58], [60, 226], [170, 240]].forEach(([a, b], i) => { s += `<circle cx="${a}" cy="${b}" r="9" fill="${c[i % 4]}"${tw(i)}/>`; });
    s += '<path d="M110 -6l8 18 19 2-14 12 4 19-17-10-17 10 4-19-14-12 19-2z" fill="#ffd166" stroke="#fff1c2" stroke-width="3"/></g>';
    return s;
  }
  function giftArt(x, y, w, hh, c1, c2) {
    return `<g transform="translate(${x} ${y})"><rect y="${hh * .28}" width="${w}" height="${hh * .72}" rx="3" fill="${c1}"/><rect x="-3" y="${hh * .14}" width="${w + 6}" height="${hh * .22}" rx="3" fill="${mix(c1, '#ffffff', .18)}"/>` +
      `<rect x="${w / 2 - 4.5}" y="${hh * .14}" width="9" height="${hh * .86}" fill="${c2}"/><path d="M${w / 2} ${hh * .14}C${w / 2 - 20} ${hh * .14 - 12} ${w / 2 - 22} ${hh * .14 - 22} ${w / 2 - 8} ${hh * .14 - 14}Z M${w / 2} ${hh * .14}C${w / 2 + 20} ${hh * .14 - 12} ${w / 2 + 22} ${hh * .14 - 22} ${w / 2 + 8} ${hh * .14 - 14}Z" fill="${c2}"/></g>`;
  }
  function snowmanArt(x, y, sc) {
    return `<g transform="translate(${x} ${y}) scale(${sc})"><ellipse cx="112" cy="418" rx="118" ry="14" fill="#02040f" opacity=".3"/><circle cx="112" cy="316" r="106" fill="#f4f8ff" stroke="#bcd0ea" stroke-width="6"/><circle cx="112" cy="178" r="82" fill="#f8fbff" stroke="#bcd0ea" stroke-width="6"/><circle cx="112" cy="62" r="62" fill="#fff" stroke="#bcd0ea" stroke-width="6"/>` +
      '<path d="M44 126Q112 160 180 126l-8 40Q112 190 52 166Z" fill="#e11d48"/><path d="M150 150l22 70-26 6-12-60z" fill="#c2123a"/><circle cx="90" cy="52" r="8" fill="#16213a"/><circle cx="134" cy="52" r="8" fill="#16213a"/><path d="M106 72L190 90L108 100Z" fill="#ff8a1f"/>' +
      '<g fill="#16213a"><circle cx="112" cy="208" r="8"/><circle cx="112" cy="250" r="8"/><circle cx="112" cy="300" r="8"/></g><path d="M30 190L-26 150M194 190L250 150" stroke="#6b3f1d" stroke-width="9" stroke-linecap="round"/>' +
      '<path d="M62 20C64 -24 96 -52 134 -44c22 4 32 22 30 44l-2 18z" fill="#e11d48"/><rect x="52" y="14" width="120" height="26" rx="13" fill="#fff"/><circle cx="154" cy="-40" r="16" fill="#fff"/></g>';
  }
  const stageBack = (S) => `<svg viewBox="0 0 560 230" width="${S * 56}" height="${S * 23}" aria-hidden="true"><defs><radialGradient id="nyMound" cx="50%" cy="38%" r="62%"><stop offset="0" stop-color="#fff"/><stop offset=".55" stop-color="#dbe8fb"/><stop offset="1" stop-color="#9db6e0" stop-opacity="0"/></radialGradient></defs>` +
    `<ellipse cx="280" cy="198" rx="272" ry="34" fill="url(#nyMound)"/>${treeArt(26, -6, .64, true)}${snowmanArt(448, 38, .35)}` +
    '<g fill="#fff" opacity=".9"><circle cx="110" cy="206" r="2"/><circle cx="210" cy="214" r="1.6"/><circle cx="360" cy="212" r="2"/><circle cx="470" cy="204" r="1.8"/></g></svg>';
  const stageFront = (S) => `<svg viewBox="0 0 560 230" width="${S * 56}" height="${S * 23}" aria-hidden="true">` +
    `${giftArt(150, 160, 52, 44, '#e11d48', '#ffd166')}${giftArt(118, 178, 34, 28, '#3b82f6', '#fff1c2')}${giftArt(352, 168, 46, 38, '#16a34a', '#ffd166')}${giftArt(396, 182, 30, 24, '#a855f7', '#fff1c2')}` +
    '<g transform="translate(436 150)"><path d="M10 54V14a8 8 0 0 0-16 0" fill="none" stroke="#fff" stroke-width="6" stroke-linecap="round"/><path d="M10 54V14a8 8 0 0 0-16 0" fill="none" stroke="#e11d48" stroke-width="6" stroke-linecap="round" stroke-dasharray="4.4 4.8"/></g></svg>';

  function swag(W) {
    const n = Math.max(2, Math.round(W / 150)), seg = W / n, cols = ['#ff4d6a', '#ffd166', '#7dd3fc', '#86efac', '#fda4af'];
    let drift = `M0 0H${W}V7`, arcs = '', orn = '', ci = 0;
    for (let x = W; x > 0; x -= 34) drift += `Q${x - 17} ${13 + ((x * 7) % 5)} ${Math.max(0, x - 34)} 7`;
    drift += 'Z';
    for (let i = 0; i < n; i++) {
      const x0 = i * seg, x1 = x0 + seg, mx = (x0 + x1) / 2;
      arcs += `<path d="M${x0} 9Q${mx} 38 ${x1} 9" fill="none" stroke="#0b5a38" stroke-width="9" stroke-linecap="round"/><path d="M${x0} 9Q${mx} 38 ${x1} 9" fill="none" stroke="#17a05f" stroke-width="6" stroke-linecap="round" stroke-dasharray="1.6 3.2"/><path d="M${x0} 8Q${mx} 36 ${x1} 8" fill="none" stroke="#2fd283" stroke-width="2.4" stroke-linecap="round" stroke-dasharray="1 5" opacity=".8"/>`;
      for (const t of [.25, .5, .75]) {
        const x = (1 - t) * (1 - t) * x0 + 2 * (1 - t) * t * mx + t * t * x1, y = (1 - t) * (1 - t) * 9 + 2 * (1 - t) * t * 38 + t * t * 9;
        const c = cols[ci++ % cols.length];
        orn += t === .5 ? `<circle cx="${x}" cy="${y + 6}" r="6.4" fill="#e5384f"/><circle cx="${x - 2}" cy="${y + 4}" r="1.9" fill="#fff" opacity=".75"/><rect x="${x - 2}" y="${y - 1}" width="4" height="3" fill="#ffd166"/>`
          : `<ellipse cx="${x}" cy="${y + 5}" r="3.2" ry="4.4" fill="${c}" class="ny-tw" style="filter:drop-shadow(0 0 4px ${c});animation-delay:${(ci * .37 % 2).toFixed(2)}s"/>`;
      }
    }
    return `<svg viewBox="0 0 ${W} 48" width="${W}" height="48" aria-hidden="true"><path d="${drift}" fill="#fff" opacity=".96"/><path d="M0 7Q${W / 2} 11 ${W} 7V10Q${W / 2} 14 0 10Z" fill="#cfe0f5" opacity=".7"/>${arcs}${orn}</svg>`;
  }
  const hollyCorner = '<svg viewBox="0 0 80 56" width="80" height="56" aria-hidden="true"><path d="M78 54C60 52 46 40 44 22C58 26 72 36 78 54Z" fill="#15803d"/><path d="M78 54C70 38 58 30 40 34C48 46 62 54 78 54Z" fill="#16a34a"/><path d="M76 52C66 40 56 32 46 26" stroke="#0d5c2c" stroke-width="1.2" fill="none"/><circle cx="66" cy="44" r="6" fill="#e11d48"/><circle cx="76" cy="38" r="5.4" fill="#d91f45"/><circle cx="58" cy="50" r="5.2" fill="#e11d48"/><circle cx="64.4" cy="42" r="1.7" fill="#fff" opacity=".8"/><circle cx="74.6" cy="36.6" r="1.5" fill="#fff" opacity=".7"/></svg>';
  const PHRASES = ['Ho ho ho!', 'Mutlu yıllar!', 'Kar yağıyor!', 'Hediyeler hazır!'];

  function decorateLogin() {
    const rootL = document.getElementById('login-root'); if (!rootL) return;
    const lg = rootL.querySelector('.lg'); if (!lg || lg.__ny) return;
    lg.__ny = true;
    const stage = lg.querySelector('.lg-stage'), card = lg.querySelector('.lg-card');
    rootL.prepend(Object.assign(document.createElement('div'), { className: 'ny-lgdeco ny-bokeh', innerHTML: '<i></i><i></i><i></i><i></i><i></i><i></i><i></i>' }));
    if (card) {
      const W = Math.round(card.getBoundingClientRect().width) || 440;
      const top = document.createElement('div'); top.className = 'ny-lgdeco ny-card-top'; top.innerHTML = swag(W);
      const hc = document.createElement('div'); hc.className = 'ny-lgdeco ny-card-holly'; hc.innerHTML = hollyCorner;
      card.prepend(top); card.append(hc);
    }
    const scene = stage && stage.querySelector('.mc-scene');
    if (scene) {
      const S = parseFloat(scene.style.width) / 20 || 10;
      const back = document.createElement('div'); back.className = 'ny-lgdeco ny-st-back'; back.style.cssText = `bottom:${-S * 3.2}px`; back.innerHTML = stageBack(S);
      const front = document.createElement('div'); front.className = 'ny-lgdeco ny-st-front'; front.style.cssText = `bottom:${-S * 3.2}px`; front.innerHTML = stageFront(S);
      const bub = document.createElement('div'); bub.className = 'ny-lgdeco ny-bubble'; bub.textContent = T(PHRASES[0]);
      scene.prepend(back); scene.append(front, bub);
      let pi = 0; const input = rootL.querySelector('.lg-input');
      const talk = setInterval(() => {
        if (!rootL.isConnected || !rootL.querySelector('.lg')) { clearInterval(talk); return; }
        pi++; const nm = input && input.value.trim();
        bub.classList.remove('pop'); void bub.offsetWidth;
        bub.textContent = pi % 4 === 1 && nm ? `${T('Mutlu yıllar')}, ${nm}!` : T(PHRASES[pi % PHRASES.length]); bub.classList.add('pop');
      }, 3600);
      bub.classList.add('pop');
    }
    if (stage) {
      const cap = stage.querySelector('.lg-cap');
      const pop = document.createElement('div'); pop.className = 'ny-lgdeco ny-pop'; pop.hidden = true;
      const btn = document.createElement('button'); btn.type = 'button'; btn.className = 'ny-lgdeco ny-cust';
      btn.innerHTML = '<svg viewBox="0 0 24 24" width="15" height="15" fill="currentColor"><path d="M12 1.5l2.6 6.9 7.4.4-5.8 4.6 2 7.1L12 16.6 5.8 20.5l2-7.1L2 8.8l7.4-.4z"/></svg><span></span>';
      btn.lastChild.textContent = T('Şapka ve atkını seç');
      const fill = () => pop.replaceChildren(charControls(true));
      btn.addEventListener('click', (e) => { e.stopPropagation(); if (pop.hidden) fill(); pop.hidden = !pop.hidden; });
      pop.addEventListener('click', (e) => e.stopPropagation());
      rootL.addEventListener('click', () => { pop.hidden = true; });
      (cap || stage).after(btn); stage.append(pop);
    }
    applyLogos(); scanAll();
  }

  /* ============================================================ stüdyo (Hesap sayfası) */
  const HATS = [['santa', 'Noel şapkası'], ['beanie', 'Bere'], ['antlers', 'Geyik boynuzu'], ['none', 'Yok']];
  const LOGOS = [['hat', 'Şapkalı'], ['gift', 'Hediye'], ['snowman', 'Kardan adam'], ['tree', 'Çam'], ['star', 'Yıldız ve ışık'], ['plain', 'Orijinal']];
  const DENS = [['off', 'Kapalı'], ['few', 'Az'], ['mix', 'Karışık'], ['all', 'Hepsi']];
  const SNOWS = [['off', 'Yok'], ['low', 'Az'], ['mid', 'Orta'], ['heavy', 'Çok']];
  const LSETS = [['color', 'Renkli'], ['warm', 'Sıcak'], ['ice', 'Buz'], ['ruby', 'Kırmızı-altın']];
  const ACCENTS = [['', 'Yakut (varsayılan)', '#e5384f'], ['#16a34a', 'Zümrüt', '#16a34a'], ['#f59e0b', 'Altın', '#f59e0b'], ['#38bdf8', 'Buz', '#38bdf8'], ['#a855f7', 'Mor', '#a855f7'], ['#ec4899', 'Pembe', '#ec4899']];
  const SW = ['#e11d48', '#16a34a', '#2563eb', '#f59e0b', '#a855f7', '#ec4899', '#1f2937', '#ffffff', '#8b5a2b', '#14b8a6'];
  const PRESETS = [
    ['Klasik Noel', { hat: 'santa', hatColor: '#e11d48', trimColor: '#ffffff', pomColor: '#ffffff', scarf: true, scarfColor: '#16a34a', scarf2: '#ffffff' }],
    ['Buz mavisi', { hat: 'beanie', hatColor: '#3b82f6', trimColor: '#e0f2fe', pomColor: '#ffffff', scarf: true, scarfColor: '#60a5fa', scarf2: '#ffffff' }],
    ['Altın ve siyah', { hat: 'santa', hatColor: '#1f2937', trimColor: '#ffd166', pomColor: '#ffd166', scarf: true, scarfColor: '#1f2937', scarf2: '#ffd166' }],
    ['Şeker', { hat: 'santa', hatColor: '#ec4899', trimColor: '#ffffff', pomColor: '#ffffff', scarf: true, scarfColor: '#ec4899', scarf2: '#ffffff' }],
    ['Orman', { hat: 'beanie', hatColor: '#15803d', trimColor: '#fef3c7', pomColor: '#e11d48', scarf: true, scarfColor: '#e11d48', scarf2: '#fef3c7' }],
    ['Geyik', { hat: 'antlers', hatColor: '#8b5a2b', trimColor: '#d9a066', pomColor: '#ffffff', scarf: true, scarfColor: '#b45309', scarf2: '#fde68a' }],
  ];
  const el = (tag, cls, ...kids) => { const e = document.createElement(tag); if (cls) e.className = cls; for (const k of kids.flat()) if (k != null && k !== false) e.append(k.nodeType ? k : document.createTextNode(T(String(k)))); return e; };
  function seg(key, opts, after) {
    const w = el('div', 'ny-seg'), bs = opts.map(([v, label]) => { const b = el('button', '', label); b.type = 'button'; b.addEventListener('click', () => { const p = { [key]: v }; if (after) after(v, p); set(p); }); b._v = v; return b; });
    w.append(...bs); const up = () => bs.forEach((b) => b.classList.toggle('on', cfg[key] === b._v)); up(); syncs.push(up); return w;
  }
  function colorRow(label, key) {
    const input = el('input'); input.type = 'color'; const w = el('div', 'ny-sw');
    const bs = SW.map((c) => { const b = el('button'); b.type = 'button'; b.style.background = c; b.title = c; b.addEventListener('click', () => set({ [key]: c })); b._c = c; return b; });
    input.addEventListener('input', () => set({ [key]: input.value }));
    const lab = el('span', 'ny-sl', label); w.append(lab, ...bs, input);
    const up = () => { input.value = cfg[key]; bs.forEach((b) => b.classList.toggle('on', b._c.toLowerCase() === String(cfg[key]).toLowerCase())); }; up(); syncs.push(up); return w;
  }
  function toggle(key, label) {
    const cb = el('input'); cb.type = 'checkbox'; const w = el('label', 'ny-tg', cb, el('i'), el('span', '', label));
    cb.addEventListener('change', () => set({ [key]: cb.checked })); const up = () => { cb.checked = !!cfg[key]; }; up(); syncs.push(up); return w;
  }
  function charControls(compact) {
    const box = el('div', 'ny-cc');
    const pre = el('div', 'ny-presets');
    PRESETS.forEach(([n, p]) => { const b = el('button', 'ny-pre', n); b.type = 'button'; b._p = p; b.addEventListener('click', () => set(p)); pre.append(b); });
    const upP = () => pre.childNodes.forEach((b) => b.classList.toggle('on', Object.keys(b._p).every((k) => cfg[k] === b._p[k]))); upP(); syncs.push(upP);
    box.append(el('div', 'ny-row', el('span', 'ny-rl', 'Hazır kombin'), pre),
      el('div', 'ny-row', el('span', 'ny-rl', 'Şapka'), seg('hat', HATS)),
      colorRow('Ana renk', 'hatColor'), colorRow('Kenar / bant', 'trimColor'), colorRow('Ponpon', 'pomColor'),
      el('div', 'ny-row', toggle('scarf', 'Atkı tak')), colorRow('Atkı rengi', 'scarfColor'), colorRow('Atkı çizgisi', 'scarf2'));
    if (compact) box.classList.add('compact');
    return box;
  }
  function section(title, hint, ...body) { return el('div', 'ny-sec', el('h4', '', title), hint ? el('p', 'muted ny-hint', hint) : null, ...body); }

  function buildStudio() {
    const wrap = el('div', 'panel ny-studio');
    const themeOn = toggleTheme();
    const reset = el('button', 'btn small', 'Varsayılana dön'); reset.type = 'button';
    reset.addEventListener('click', () => { cfg = { ...DEF }; applyCfg(true); syncs.forEach((f) => f()); if (typeof toast === 'function') toast('Yılbaşı ayarları sıfırlandı'); });
    wrap.append(el('div', 'ny-st-head', el('div', 'ny-st-t', el('h3', 'section-title', 'Yılbaşı stüdyosu'),
      el('p', 'muted', 'Karakter, düğme süsleri, logolar ve sahne: hepsini buradan özelleştir. Değişiklikler anında uygulanır ve kaydedilir.')), el('div', 'ny-st-a', themeOn, reset)));

    /* sol: canlı karakter */
    const left = el('div', 'ny-left');
    let fig = null;
    if (typeof mcFigure === 'function') { fig = mcFigure(8); try { fig.setSkin(skinFor((S.account || {}).name || '')); } catch (_) { /* skin yok */ } left.append(el('div', 'ny-stage', el('div', 'stage-glow'), fig.el)); }
    left.append(el('div', 'muted ny-hint', 'Sürükle, karakterini döndür'));
    const logos = el('div', 'ny-logos');
    LOGOS.forEach(([k, label]) => {
      const b = el('button', 'ny-logo'); b.type = 'button'; b.title = T(label);
      const im = el('img'); im.src = k === 'plain' ? '/logo.svg' : `/ny-logo-${k}.svg`; im.alt = '';
      b.append(im, el('span', '', label)); b.addEventListener('click', () => set({ logo: k })); b._k = k; logos.append(b);
    });
    const upL = () => logos.childNodes.forEach((b) => b.classList.toggle('on', b._k === cfg.logo)); upL(); syncs.push(upL);
    left.append(section('Logo', 'Sol çubuk, giriş ekranı ve açılışta görünür.', logos));

    /* sağ: ayarlar */
    const right = el('div', 'ny-right');
    right.append(section('Karakter', 'Giriş ekranında ve Hesap sayfasında 3B karakterin üstünde görünür.', charControls(false)));

    const kinds = el('div', 'ny-kinds');
    ALL_KINDS.forEach((k) => {
      const b = el('button', 'ny-kind'); b.type = 'button'; b.title = T(KIND_NAME[k]);
      const ic = el('span', 'ny-kic'); ic.innerHTML = ART[k]; b.append(ic, el('span', '', KIND_NAME[k])); b._k = k;
      b.addEventListener('click', () => { const s = new Set(cfg.kinds); if (s.has(k)) s.delete(k); else s.add(k); set({ kinds: ALL_KINDS.filter((x) => s.has(x)) }); });
      kinds.append(b);
    });
    const upK = () => kinds.childNodes.forEach((b) => b.classList.toggle('on', cfg.kinds.includes(b._k))); upK(); syncs.push(upK);
    const shuffle = el('button', 'btn small', 'Yeniden karıştır'); shuffle.type = 'button'; shuffle.addEventListener('click', () => set({ seed: (cfg.seed * 7 + 13) % 997 }));
    const demo = el('div', 'ny-demo');
    const lastInst = () => [...((typeof CACHE === 'object' && CACHE.instances) || [])].sort((a, b) => (b.last_played || 0) - (a.last_played || 0))[0];
    const withInst = (fn) => { const i = lastInst(); if (!i) { if (typeof toast === 'function') toast('Önce bir instance oluştur', 'error'); return; } fn(i); };
    const demoBtn = (cls, label, fn) => { const b = el('button', cls, label); b.type = 'button'; b.addEventListener('click', fn); return b; };
    demo.append(
      demoBtn('btn primary', 'Oyuna başla', () => { const i = lastInst(); if (i && typeof launch === 'function') launch(i.id); else location.hash = '#/browse'; }),
      demoBtn('btn', 'Keşfet', () => { location.hash = '#/browse'; }),
      demoBtn('btn', 'Ayarlar', () => withInst((i) => typeof settingsModal === 'function' && settingsModal(i))),
      demoBtn('btn small', 'Klasör', () => withInst((i) => typeof api === 'function' && api(`/instances/${i.id}/folder`, { method: 'POST' }).catch((e) => toast(e.message, 'error')))),
      demoBtn('btn small', 'Konsol', () => { location.hash = '#/console'; }));
    right.append(section('Düğme süsleri', 'Süsler düğmelerin üstüne karışık dağılır; aşağıdaki örnek düğmeler gerçekten çalışır.',
      el('div', 'ny-row', el('span', 'ny-rl', 'Yoğunluk'), seg('btn', DENS)), el('div', 'ny-row', el('span', 'ny-rl', 'Süs türleri'), kinds), el('div', 'ny-row', shuffle), demo));

    const acc = el('div', 'ny-acc-sw');
    ACCENTS.forEach(([v, label, col]) => { const b = el('button'); b.type = 'button'; b.title = T(label); b.style.background = col; b._v = v; b.addEventListener('click', () => set({ accent: v })); acc.append(b); });
    const upA = () => acc.childNodes.forEach((b) => b.classList.toggle('on', b._v === cfg.accent)); upA(); syncs.push(upA);
    right.append(section('Ortam', 'Kar, ışıklar ve giriş sahnesi.',
      el('div', 'ny-row', el('span', 'ny-rl', 'Kar yağışı'), seg('snow', SNOWS)),
      el('div', 'ny-row', el('span', 'ny-rl', 'Işık rengi'), seg('lightset', LSETS)),
      el('div', 'ny-row', el('span', 'ny-rl', 'Vurgu rengi'), acc),
      el('div', 'ny-tgs', toggle('lights', 'Üst ışık zinciri'), toggle('forest', 'Çam ormanı ve kar zemini'), toggle('chip', 'Yeni yıl sayacı'), toggle('scene', 'Giriş sahnesi (ağaç, hediyeler, kardan adam)'))));

    wrap.append(el('div', 'ny-grid', left, right));
    return wrap;
  }
  function toggleTheme() {
    const cb = el('input'); cb.type = 'checkbox'; const w = el('label', 'ny-tg', cb, el('i'), el('span', '', 'Yılbaşı teması'));
    const up = () => { cb.checked = on(); }; up(); new MutationObserver(up).observe(root, { attributes: true, attributeFilter: ['data-theme'] });
    cb.addEventListener('change', async () => {
      const to = cb.checked ? 'newyear' : (window.__nyPrevTheme && window.__nyPrevTheme !== 'newyear' ? window.__nyPrevTheme : 'aqua');
      if (cb.checked) window.__nyPrevTheme = typeof currentTheme === 'string' ? currentTheme : 'aqua';
      try { if (typeof api === 'function') await api('/theme', { method: 'POST', body: { theme: to } }); } catch (_) { /* çevrimdışı önizleme */ }
      if (typeof applyTheme === 'function') applyTheme(to); applyCfg(false);
    });
    return w;
  }
  function mountStudio() {
    const view = document.getElementById('view'); if (!view) return;
    const top = view.querySelector('.acc-top'); if (!top || view.querySelector('.ny-studio')) return;
    top.after(buildStudio());
  }

  /* ============================================================ başlat */
  if (typeof showLogin === 'function') { const _sl = showLogin; showLogin = function () { fromState(); applyCfg(false); return _sl.apply(this, arguments); }; }
  let moT = 0;
  new MutationObserver(() => { if (!moT) moT = setTimeout(() => { moT = 0; scanAll(); }, 30); }).observe(document.body, { childList: true, subtree: true });
  /* tema kapanınca süsler bir anda kaybolmasın: önce süzülerek solar, sonra DOM'dan temizlenir */
  let lastTheme = root.getAttribute('data-theme'), leaveT = 0;
  new MutationObserver(() => {
    const th = root.getAttribute('data-theme');
    if (lastTheme === NAME && th !== NAME) {
      root.classList.add('ny-leave');
      clearTimeout(leaveT);
      leaveT = setTimeout(() => { root.classList.remove('ny-leave'); ver++; scanAll(); }, 640);
    } else if (th === NAME) { clearTimeout(leaveT); root.classList.remove('ny-leave'); }
    lastTheme = th;
    applyCfg(false);
  }).observe(root, { attributes: true, attributeFilter: ['data-theme'] });
  addEventListener('resize', () => { clearTimeout(scanAll.t); scanAll.t = setTimeout(() => { ver++; scanAll(); }, 250); });
  if (document.fonts && document.fonts.ready) document.fonts.ready.then(() => { ver++; scanAll(); });
  applyCfg(false);
  if (reduce) root.setAttribute('data-ny-still', '');
})();
