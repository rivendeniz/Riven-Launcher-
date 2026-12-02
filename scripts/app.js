'use strict';
/* Riven Launcher Yılbaşı Web Sitesi — Etkileşimli Stüdyo, 3B Karakter, Süslemeler ve Çeviri */
(() => {
  /* ==========================================================================
     1. SVG Süsler (Düğmeler + Instance Kutucukları + Giriş Sahnesi)
     ========================================================================== */
  const ART = {
    cap: '<svg viewBox="0 0 100 14" preserveAspectRatio="none"><path d="M0 14V7C4 3 9 2 14 5C19 8 22 1 30 2C38 3 40 8 48 6C56 4 60 0 68 2C75 4 78 9 85 6C91 3 96 4 100 8V14Z" fill="#fff"/><path d="M0 11C10 14 20 9 30 12C42 15 52 9 64 12C76 15 88 10 100 12V14H0Z" fill="#cfe0f5"/><path d="M14 9v4a2 2 0 0 0 4 0V9zM58 9v5a2 2 0 0 0 4 0V9zM82 9v3a2 2 0 0 0 4 0V9z" fill="#fff"/></svg>',
    snowman: '<svg viewBox="0 0 24 34"><ellipse cx="12" cy="33" rx="9" ry="1.4" fill="#000" opacity=".25"/><circle cx="12" cy="26" r="8" fill="#f4f8ff" stroke="#bcd0ea" stroke-width=".6"/><circle cx="12" cy="15.5" r="6" fill="#fff" stroke="#bcd0ea" stroke-width=".6"/><circle cx="12" cy="9" r="5" fill="#fff" stroke="#bcd0ea" stroke-width=".6"/><path d="M7 12.4Q12 15.2 17 12.4l-.5 2.4Q12 16.8 7.6 14.8z" fill="#e11d48"/><circle cx="10.2" cy="8.2" r=".95" fill="#16213a"/><circle cx="13.8" cy="8.2" r=".95" fill="#16213a"/><path d="M12 9.6l5.2 1.2-5.2.9z" fill="#ff8a1f"/><circle cx="12" cy="18" r=".8" fill="#16213a"/><circle cx="12" cy="22" r=".8" fill="#16213a"/><path d="M6.4 15.5L1.6 12.4M17.6 15.5l4.8-3.1" stroke="#6b3f1d" stroke-width="1.2" stroke-linecap="round"/><path d="M7.6 6.4C7.8 3 9.8 1.4 12.4 1.4S16.2 3 16.4 6.4z" fill="#e11d48"/><rect x="6.8" y="5.8" width="10.4" height="2" rx="1" fill="#fff"/><circle cx="12.2" cy="1.2" r="1.3" fill="#fff"/></svg>',
    candy: '<svg viewBox="0 0 22 34"><path d="M16 33V10a6 6 0 0 0-12 0" fill="none" stroke="#fff" stroke-width="4.6" stroke-linecap="round"/><path d="M16 33V10a6 6 0 0 0-12 0" fill="none" stroke="#e11d48" stroke-width="4.6" stroke-linecap="round" stroke-dasharray="3.3 3.6"/></svg>',
    holly: '<svg viewBox="0 0 34 22"><path d="M2 15C6 4 16 4 17 12C12 15 7 17 2 15Z" fill="#15803d"/><path d="M32 15C28 4 18 4 17 12C22 15 27 17 32 15Z" fill="#16a34a"/><circle cx="17" cy="13.5" r="3.4" fill="#e11d48"/><circle cx="12.6" cy="15.6" r="3" fill="#d91f45"/><circle cx="21.6" cy="16" r="3" fill="#e11d48"/></svg>',
    tree: '<svg viewBox="0 0 22 30"><rect x="9.4" y="25" width="3.2" height="4.6" rx=".6" fill="#6b3f1d"/><path d="M1 26L21 26L11 14Z" fill="#0f7a4f"/><path d="M3 19.5L19 19.5L11 8.5Z" fill="#139a5f"/><path d="M5.2 13L16.8 13L11 3.2Z" fill="#1bb872"/><path d="M11 3.2L7.6 7.2Q11 6.2 14.4 7.2Z" fill="#fff" opacity=".9"/><circle cx="6.5" cy="23" r="1.4" fill="#ff4d6a"/><circle cx="15.5" cy="23.6" r="1.4" fill="#ffd166"/><path d="M11 0l1 2.2 2.3.2-1.8 1.5.6 2.3L11 5l-2.1 1.2.6-2.3L7.7 2.4 10 2.2z" fill="#ffd166"/></svg>',
    bell: '<svg viewBox="0 0 22 26"><path d="M11 3C6.6 3 5 7 5 11v4L3 18h16l-2-3v-4c0-4-1.6-8-6-8z" fill="#ffd166"/><circle cx="11" cy="20.4" r="2.3" fill="#f59e0b"/><path d="M11 3C7 0 3 1 4 4c1.4 2 5 1 7-1zM11 3c4-3 8-2 7 1-1.4 2-5 1-7-1z" fill="#e11d48"/></svg>',
    star: '<svg viewBox="0 0 24 24"><path d="M12 1.2l3 7 7.6.6-5.8 4.9 1.8 7.4L12 17.2 5.4 21.1l1.8-7.4L1.4 8.8 9 8.2z" fill="#ffd166" stroke="#fff1c2" stroke-width="1.2" stroke-linejoin="round"/></svg>',
    gift: '<svg viewBox="0 0 24 22"><rect x="3" y="9" width="18" height="12" rx="1.8" fill="#e11d48"/><rect x="1.5" y="6" width="21" height="5" rx="1.6" fill="#fb4a68"/><rect x="10.2" y="6" width="3.6" height="15" fill="#ffd166"/><path d="M12 6C8 5 5.4 1.4 8 .8c2.6-.5 4 2.6 4 5.2zM12 6c4-1 6.6-4.6 4-5.2-2.6-.5-4 2.6-4 5.2z" fill="#ffd166"/></svg>',
    icicle: '',
    ornament: '<svg viewBox="0 0 20 34"><path d="M10 0v8" stroke="#c9a227" stroke-width="1"/><rect x="7.6" y="6.6" width="4.8" height="3.6" rx="1" fill="#ffd166"/><circle cx="10" cy="20" r="9.6" fill="#e5384f"/><path d="M1.4 18C5 22 15 22 18.6 18" fill="none" stroke="#ffd166" stroke-width="1.6"/><circle cx="6.4" cy="15.2" r="2.6" fill="#fff" opacity=".55"/></svg>',
  };
  (() => {
    const spikes = [10, 16, 12, 20, 13, 17, 11, 18];
    const w = 100 / spikes.length;
    let crystals = '';
    spikes.forEach((height, i) => {
      const x = i * w + 0.35;
      const right = (i + 1) * w - 0.35;
      const mid = (x + right) / 2;
      const shoulder = height * 0.58;
      const tip = height + 2;
      const shade = i % 2 ? '#c9e7ff' : '#e8f5ff';
      crystals += `<path d="M${x} 2H${right}L${right - 1.1} ${shoulder}L${mid} ${tip}L${x + 1.1} ${shoulder}Z" fill="${shade}" stroke="#a9d3f3" stroke-width=".65" stroke-linejoin="round"/>`;
      crystals += `<path d="M${x + 1.4} 3L${mid - .35} ${tip - 2}L${mid - .2} 4Z" fill="#fff" opacity=".8"/>`;
    });
    ART.icicle = `<svg viewBox="0 0 100 24" preserveAspectRatio="none"><path d="M0 1.5Q12 0 25 1.5T50 1.5T75 1.5T100 1.5V4H0Z" fill="#f5fbff" stroke="#c6e3fa" stroke-width=".7"/>${crystals}</svg>`;
  })();

  const IH = {
    hat: '<svg viewBox="0 0 64 52"><path d="M7 41C9 19 25 5 45 9c9 2 14 10 13 20l-2 12z" style="fill:var(--ny-hat)"/><path d="M7 41C9 19 25 5 45 9c-9 4-17 14-19 32z" fill="#fff" opacity=".22"/><rect x="3" y="37" width="58" height="13" rx="6.5" style="fill:var(--ny-trim)"/><circle cx="52" cy="11" r="7" style="fill:var(--ny-pom)"/></svg>',
    antler: '<svg viewBox="0 0 80 44"><g fill="none" stroke="#7a4a22" stroke-width="4.4" stroke-linecap="round"><path d="M27 42C25 30 19 22 12 10M21 25C15 24 10 20 6 15M24 31C30 27 32 22 32 16"/><path d="M53 42C55 30 61 22 68 10M59 25C65 24 70 20 74 15M56 31C50 27 48 22 48 16"/></g></svg>',
  };

  /* ==========================================================================
     2. Stüdyo Yapılandırması & Tema Senkronizasyonu
     ========================================================================== */
  const cfg = {
    hat: 'santa',
    hatColor: '#e11d48',
    trimColor: '#ffffff',
    pomColor: '#ffffff',
    scarf: true,
    scarfColor: '#16a34a',
    scarf2: '#ffffff',
    logo: 'hat',
    btn: 'mix',
    kinds: ['cap', 'snowman', 'candy', 'holly', 'tree', 'bell', 'star', 'gift', 'icicle', 'ornament'],
    seed: 7,
    snow: 'mid',
    lightset: 'color',
    lights: true,
    forest: true,
    accent: '',
  };
  window.rivenNyCfg = cfg;

  const PRESETS = [
    ['Klasik Noel', 'Classic Noel', { hat: 'santa', hatColor: '#e11d48', trimColor: '#ffffff', pomColor: '#ffffff', scarf: true, scarfColor: '#16a34a', scarf2: '#ffffff' }],
    ['Buz mavisi', 'Ice Blue', { hat: 'beanie', hatColor: '#3b82f6', trimColor: '#e0f2fe', pomColor: '#ffffff', scarf: true, scarfColor: '#60a5fa', scarf2: '#ffffff' }],
    ['Altın ve siyah', 'Gold & Black', { hat: 'santa', hatColor: '#1f2937', trimColor: '#ffd166', pomColor: '#ffd166', scarf: true, scarfColor: '#1f2937', scarf2: '#ffd166' }],
    ['Şeker', 'Candy Pink', { hat: 'santa', hatColor: '#ec4899', trimColor: '#ffffff', pomColor: '#ffffff', scarf: true, scarfColor: '#ec4899', scarf2: '#ffffff' }],
    ['Orman', 'Pine Forest', { hat: 'beanie', hatColor: '#15803d', trimColor: '#fef3c7', pomColor: '#e11d48', scarf: true, scarfColor: '#e11d48', scarf2: '#fef3c7' }],
    ['Geyik', 'Reindeer', { hat: 'antlers', hatColor: '#8b5a2b', trimColor: '#d9a066', pomColor: '#ffffff', scarf: true, scarfColor: '#b45309', scarf2: '#fde68a' }],
  ];

  const ACCENTS = [
    ['', 'Yakut', '#e5384f'],
    ['#16a34a', 'Zümrüt', '#16a34a'],
    ['#f59e0b', 'Altın', '#f59e0b'],
    ['#38bdf8', 'Buz', '#38bdf8'],
    ['#a855f7', 'Mor', '#a855f7'],
    ['#ec4899', 'Pembe', '#ec4899'],
  ];

  const LOGOS = [
    ['hat', 'Şapkalı', 'Santa Hat', 'assets/ny-logo-hat.svg'],
    ['gift', 'Hediye', 'Gift Box', 'assets/ny-logo-gift.svg'],
    ['snowman', 'Kardan adam', 'Snowman', 'assets/ny-logo-snowman.svg'],
    ['tree', 'Çam', 'Pine Tree', 'assets/ny-logo-tree.svg'],
    ['star', 'Yıldız', 'Starlight', 'assets/ny-logo-star.svg'],
    ['plain', 'Orijinal', 'Original', 'assets/logo.svg'],
  ];

  const KIND_NAMES = {
    cap: ['Kar tepesi', 'Snow cap'],
    snowman: ['Kardan adam', 'Snowman'],
    candy: ['Şeker', 'Candy cane'],
    holly: ['Çelenk', 'Holly'],
    tree: ['Çam', 'Pine'],
    bell: ['Çan', 'Bell'],
    star: ['Yıldız', 'Star'],
    gift: ['Hediye', 'Gift'],
    icicle: ['Buz sarkıtı', 'Icicle'],
    ornament: ['Süs topu', 'Ornament'],
  };

  const hex2rgb = (hx) => {
    const n = parseInt(hx.slice(1), 16);
    return [n >> 16, (n >> 8) & 255, n & 255];
  };
  const rgb2hex = (r, g, b) => '#' + [r, g, b].map((v) => Math.max(0, Math.min(255, Math.round(v))).toString(16).padStart(2, '0')).join('');
  const mix = (hx, to, k) => {
    const a = hex2rgb(hx), b = hex2rgb(to);
    return rgb2hex(a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, a[2] + (b[2] - a[2]) * k);
  };
  const shade = (hx, k) => {
    const [r, g, b] = hex2rgb(hx);
    return `rgb(${Math.min(255, Math.round(r * k))},${Math.min(255, Math.round(g * k))},${Math.min(255, Math.round(b * k))})`;
  };
  const hash = (str) => {
    let x = 5381;
    for (let i = 0; i < str.length; i++) x = ((x << 5) + x + str.charCodeAt(i)) | 0;
    return Math.abs(x);
  };

  function applyAccentColor() {
    const root = document.documentElement;
    if (/^#[0-9a-f]{6}$/i.test(cfg.accent)) {
      const g = cfg.accent;
      root.style.setProperty('--g', g);
      root.style.setProperty('--g2', mix(g, '#ffffff', 0.32));
      root.style.setProperty('--g3', mix(g, '#000000', 0.38));
      root.style.setProperty('--glow', hex2rgb(g).join(','));
    } else {
      root.style.removeProperty('--g');
      root.style.removeProperty('--g2');
      root.style.removeProperty('--g3');
      root.style.removeProperty('--glow');
    }
    if (typeof window.rivenSyncShaderTheme === 'function') window.rivenSyncShaderTheme();
  }

  function applyLogos() {
    const found = LOGOS.find((l) => l[0] === cfg.logo) || LOGOS[0];
    document.querySelectorAll('[data-riven-logo]').forEach((img) => {
      img.setAttribute('src', found[3]);
    });
  }

  /* ---- Düğme ve Instance Süsleri ---- */
  const STRETCH = new Set(['cap', 'icicle']);
  const SMALL_OK = new Set(['star', 'bell', 'holly', 'candy', 'cap', 'gift']);

  function decorateButtons() {
    const targets = document.querySelectorAll('.ny-deco-target');
    targets.forEach((el, idx) => {
      const old = el.querySelector(':scope > .ny-d');
      if (old) old.remove();
      if (cfg.btn === 'off' || !cfg.kinds.length) return;
      const w = el.offsetWidth || 120;
      const key = `${cfg.seed}|${el.textContent.trim().slice(0, 18)}|${idx}`;
      const hh = hash(key);
      const dens = { few: 38, mix: 68, all: 101 }[cfg.btn] ?? 68;
      if (hh % 100 >= dens) return;
      let pool = cfg.kinds;
      if (w < 64) pool = pool.filter((k) => SMALL_OK.has(k));
      if (!pool.length) return;
      const kind = hh % 100 < 24 && cfg.kinds.includes('cap') ? 'cap' : pool[(hh >> 7) % pool.length];
      const pos = ['l', 'c', 'r'][(hh >> 13) % 3];
      const d = document.createElement('span');
      d.className = `ny-d ny-d-${kind} ny-p-${STRETCH.has(kind) ? 'x' : pos}`;
      d.setAttribute('aria-hidden', 'true');
      d.innerHTML = ART[kind];
      el.append(d);
    });

    document.querySelectorAll('[data-tile-deco]').forEach((el, idx) => {
      const old = el.querySelector(':scope > .ny-ih');
      if (old) old.remove();
      const style = idx % 2 === 0 ? 'hat' : 'antler';
      const i = document.createElement('i');
      i.className = `ny-ih ny-ih-${style}${idx === 2 ? ' flip' : ''}`;
      i.setAttribute('aria-hidden', 'true');
      i.innerHTML = IH[style];
      el.append(i);
    });
  }

  /* ==========================================================================
     3. 3B Minecraft Karakteri (CSS 3D + Noel Şapkası / Bere / Boynuz / Atkı)
     ========================================================================== */
  const MC_PARTS = [
    { k: 'head', w: 8, h: 8, d: 8, u: 0, v: 0, ou: 32, ov: 0, x: 0, y: 0, sw: 0 },
    { k: 'body', w: 8, h: 12, d: 4, u: 16, v: 16, ou: 16, ov: 32, x: 0, y: 8, sw: 0 },
    { k: 'ra', w: 4, h: 12, d: 4, u: 40, v: 16, ou: 40, ov: 32, x: -6, y: 8, sw: 1 },
    { k: 'la', w: 4, h: 12, d: 4, u: 32, v: 48, ou: 48, ov: 48, x: 6, y: 8, sw: -1 },
    { k: 'rl', w: 4, h: 12, d: 4, u: 0, v: 16, ou: 0, ov: 32, x: -2, y: 20, sw: -1 },
    { k: 'll', w: 4, h: 12, d: 4, u: 16, v: 48, ou: 0, ov: 48, x: 2, y: 20, sw: 1 },
  ];

  function createDefaultSkin() {
    const c = document.createElement('canvas');
    c.width = c.height = 64;
    const x = c.getContext('2d');
    const R = (col, a, b, w, hh) => { x.fillStyle = col; x.fillRect(a, b, w, hh); };
    const SK = '#c48a65', HR = '#3b2616', SH = '#e11d48', PN = '#1e293b', SO = '#cbd5e1';
    R(SK, 0, 8, 32, 8);
    R(SK, 8, 0, 16, 8);
    R(HR, 8, 0, 8, 8);
    R(HR, 24, 8, 8, 8);
    R(HR, 0, 8, 8, 3);
    R(HR, 16, 8, 8, 3);
    R(HR, 8, 8, 8, 2);
    R('#fff', 9, 12, 2, 1);
    R('#fff', 13, 12, 2, 1);
    R('#38bdf8', 10, 12, 1, 1);
    R('#38bdf8', 13, 12, 1, 1);
    R('#8a5a40', 11, 14, 2, 1);
    R(SH, 16, 16, 24, 16);
    R('#ffd166', 19, 20, 2, 8); // Yılbaşı kazağı altın şeridi
    R(SK, 40, 16, 16, 16);
    R(SH, 44, 16, 8, 5);
    R(SH, 40, 20, 16, 5);
    R(SK, 32, 48, 16, 16);
    R(SH, 36, 48, 8, 5);
    R(SH, 32, 52, 16, 5);
    R(PN, 0, 16, 16, 16);
    R(SO, 0, 30, 16, 2);
    R(PN, 16, 48, 16, 16);
    R(SO, 16, 62, 16, 2);
    return c.toDataURL('image/png');
  }

  function solidBox(S, w, hh, d, color, o = {}) {
    const f = [
      [w, hh, `translateZ(${(d / 2) * S}px)`, 1],
      [w, hh, `rotateY(180deg) translateZ(${(d / 2) * S}px)`, 0.66],
      [d, hh, `rotateY(-90deg) translateZ(${(w / 2) * S}px)`, 0.84],
      [d, hh, `rotateY(90deg) translateZ(${(w / 2) * S}px)`, 0.84],
      [w, d, `rotateX(90deg) translateZ(${(hh / 2) * S}px)`, 1.14],
      [w, d, `rotateX(-90deg) translateZ(${(hh / 2) * S}px)`, 0.6],
    ];
    const b = document.createElement('div');
    b.className = 'mc-box';
    b.style.transform = `translate3d(${(o.x || 0) * S}px,${(o.y || 0) * S}px,${(o.z || 0) * S}px) rotateZ(${o.rz || 0}deg) rotateX(${o.rx || 0}deg)`;
    f.forEach(([fw, fh, tf, k]) => {
      const e = document.createElement('div');
      e.className = 'mc-face ny-face';
      e.style.cssText = `width:${fw * S}px;height:${fh * S}px;left:${(-fw * S) / 2}px;top:${(-fh * S) / 2}px;background:${shade(color, k)};transform:${tf}`;
      b.append(e);
    });
    return b;
  }

  function buildAccessories(S, box) {
    box.replaceChildren();
    const A = (...a) => box.append(solidBox(S, ...a));
    const P = (size, color, y, z, x = 0) => {
      // Five voxel slices make a compact 3D snowball instead of a flat badge.
      const cell = size / 5;
      const rows = [2, 4, 5, 4, 2];
      rows.forEach((width, index) => {
        const dy = index - 2;
        box.append(solidBox(S, width * cell, cell, width * cell, color, {
          x,
          y: y + dy * cell,
          z,
        }));
      });
    };
    if (cfg.hat === 'santa') {
      // Keep every tier centered so the crown cannot leave a tail behind the head.
      A(10, 1.5, 9.2, cfg.trimColor, { y: -16.3 });
      A(8.6, 2.5, 8.2, cfg.hatColor, { y: -18.25 });
      A(6.2, 2.2, 6, cfg.hatColor, { y: -20.6 });
      A(3.8, 2, 3.8, cfg.hatColor, { y: -22.7 });
      P(3.4, cfg.pomColor, -24.2, 0);
    } else if (cfg.hat === 'beanie') {
      A(9.7, 2.8, 9.7, cfg.trimColor, { y: -17.2 });
      A(9, 3.8, 9, cfg.hatColor, { y: -20 });
      A(7, 1.8, 7, cfg.hatColor, { y: -22.7 });
      A(3.2, 3.2, 3.2, cfg.pomColor, { y: -24.9 });
    } else if (cfg.hat === 'antlers') {
      A(9.6, 1.4, 9.6, cfg.trimColor, { y: -16.9 });
      for (const sd of [-1, 1]) {
        A(1.3, 5.4, 1.3, cfg.hatColor, { x: sd * 3.1, y: -20, rz: sd * 16 });
        A(1.1, 3.2, 1.1, cfg.hatColor, { x: sd * 5.4, y: -21.4, rz: sd * 58 });
        A(1.1, 2.6, 1.1, cfg.hatColor, { x: sd * 3.4, y: -23.6, rz: sd * -26 });
      }
    }
    if (cfg.scarf) {
      A(8.5, 1.15, 4.25, cfg.scarfColor, { y: -7.1 });
      A(1.8, 4.2, 0.9, cfg.scarfColor, { x: 1.25, y: -3.2, z: 2.1 });
      A(1.8, 0.65, 0.95, cfg.scarf2, { x: 1.25, y: -2.0, z: 2.1 });
    }
  }

  let accRebuild = null;
  function mountCharacter() {
    const host = document.getElementById('char-host');
    if (!host) return;
    const S = 7.4;
    const fig = document.createElement('div');
    fig.className = 'mc-fig';
    const floor = document.createElement('div');
    floor.className = 'mc-floor';
    const scene = document.createElement('div');
    scene.className = 'mc-scene';
    scene.style.cssText = `width:${S * 20}px;height:${S * 36}px`;
    scene.append(floor, fig);

    const tex = createDefaultSkin();
    const swings = [];

    function skinBox(w, hh, d, u, v, off = 0) {
      const e = 0.2 + off;
      const faces = [
        [u + d, v + d, w, hh, `translateZ(${(d / 2) * S + e}px)`],
        [u + 2 * d + w, v + d, w, hh, `rotateY(180deg) translateZ(${(d / 2) * S + e}px)`],
        [u, v + d, d, hh, `rotateY(-90deg) translateZ(${(w / 2) * S + e}px)`],
        [u + d + w, v + d, d, hh, `rotateY(90deg) translateZ(${(w / 2) * S + e}px)`],
        [u + d, v, w, d, `rotateX(90deg) translateZ(${(hh / 2) * S + e}px)`],
        [u + d + w, v, w, d, `rotateX(-90deg) translateZ(${(hh / 2) * S + e}px)`],
      ];
      const b = document.createElement('div');
      b.className = 'mc-box';
      faces.forEach(([fx, fy, rw, rh, tr]) => {
        const fw = rw * S, fh = rh * S;
        const f = document.createElement('div');
        f.className = 'mc-face';
        f.style.cssText = `width:${fw}px;height:${fh}px;left:${-fw / 2}px;top:${-fh / 2}px;background-image:url("${tex}");background-size:${64 * S}px ${64 * S}px;background-position:${-fx * S}px ${-fy * S}px;transform:${tr}`;
        b.append(f);
      });
      return b;
    }

    MC_PARTS.forEach((p) => {
      const limb = document.createElement('div');
      limb.className = 'mc-limb';
      limb.style.transform = `translate3d(0,${(p.h / 2) * S}px,0)`;
      limb.append(skinBox(p.w, p.h, p.d, p.u, p.v));
      const pivot = document.createElement('div');
      pivot.className = 'mc-pivot';
      pivot._pos = `translate3d(${p.x * S}px,${(p.y - 16) * S}px,0)`;
      pivot._sw = p.sw;
      pivot.style.transform = pivot._pos;
      pivot.append(limb);
      fig.append(pivot);
      if (p.sw) swings.push(pivot);
    });

    const acc = document.createElement('div');
    acc.className = 'mc-pivot ny-acc';
    fig.append(acc);

    accRebuild = () => {
      buildAccessories(S, acc);
      acc.classList.remove('ny-accpop');
      void acc.offsetWidth;
      acc.classList.add('ny-accpop');
    };
    accRebuild();

    let ry = -28, rx = -8, drag = null, prev = performance.now();
    function loop(now) {
      requestAnimationFrame(loop);
      if (document.hidden) return;
      if (drag === null) ry += Math.min(now - prev, 100) * 0.025;
      prev = now;
      const sw = Math.sin(now / 520) * 9;
      fig.style.transform = `rotateX(${rx}deg) rotateY(${ry}deg)`;
      swings.forEach((p) => { p.style.transform = `${p._pos} rotateX(${p._sw * sw}deg)`; });
    }
    requestAnimationFrame(loop);

    scene.addEventListener('pointerdown', (e) => {
      drag = { x: e.clientX, y: e.clientY };
      scene.setPointerCapture(e.pointerId);
      scene.classList.add('grab');
    });
    scene.addEventListener('pointermove', (e) => {
      if (!drag) return;
      ry += (e.clientX - drag.x) * 0.8;
      rx = Math.max(-75, Math.min(75, rx + (e.clientY - drag.y) * 0.6));
      drag = { x: e.clientX, y: e.clientY };
    });
    const up = () => { drag = null; scene.classList.remove('grab'); };
    scene.addEventListener('pointerup', up);
    scene.addEventListener('pointercancel', up);

    host.append(scene);
  }

  /* ==========================================================================
     4. Canlı Yılbaşı Stüdyosu Kontrollerini Bağlama
     ========================================================================== */
  let lang = 'tr';
  const syncFns = [];

  function setCfg(patch) {
    Object.assign(cfg, patch);
    document.documentElement.style.setProperty('--ny-hat', cfg.hatColor);
    document.documentElement.style.setProperty('--ny-trim', cfg.trimColor);
    document.documentElement.style.setProperty('--ny-pom', cfg.pomColor);
    applyAccentColor();
    applyLogos();
    decorateButtons();
    if (accRebuild) accRebuild();
    if (typeof window.nyRebuild === 'function') window.nyRebuild();
    syncFns.forEach((fn) => fn());
  }

  function buildStudioUI() {
    const logoGrid = document.getElementById('studio-logos');
    if (logoGrid) {
      LOGOS.forEach(([key, trName, enName, src]) => {
        const b = document.createElement('button');
        b.type = 'button';
        b.className = 'logo-opt';
        b.innerHTML = `<img src="${src}" alt="${trName}"><span data-tr="${trName}" data-en="${enName}">${trName}</span>`;
        b.addEventListener('click', () => setCfg({ logo: key }));
        syncFns.push(() => b.classList.toggle('on', cfg.logo === key));
        logoGrid.append(b);
      });
    }

    const presetsEl = document.getElementById('studio-presets');
    if (presetsEl) {
      PRESETS.forEach(([trName, enName, patch]) => {
        const b = document.createElement('button');
        b.type = 'button';
        b.className = 'seg-btn';
        b.dataset.tr = trName;
        b.dataset.en = enName;
        b.textContent = trName;
        b.addEventListener('click', () => setCfg(patch));
        syncFns.push(() => b.classList.toggle('on', Object.keys(patch).every((k) => cfg[k] === patch[k])));
        presetsEl.append(b);
      });
    }

    const hatsEl = document.getElementById('studio-hats');
    if (hatsEl) {
      [
        ['santa', 'Noel şapkası', 'Santa hat'],
        ['beanie', 'Bere', 'Beanie'],
        ['antlers', 'Geyik boynuzu', 'Antlers'],
        ['none', 'Yok', 'None'],
      ].forEach(([val, trName, enName]) => {
        const b = document.createElement('button');
        b.type = 'button';
        b.className = 'seg-btn';
        b.dataset.tr = trName;
        b.dataset.en = enName;
        b.textContent = trName;
        b.addEventListener('click', () => setCfg({ hat: val }));
        syncFns.push(() => b.classList.toggle('on', cfg.hat === val));
        hatsEl.append(b);
      });
    }

    const scarfBtn = document.getElementById('studio-scarf-btn');
    if (scarfBtn) {
      scarfBtn.addEventListener('click', () => setCfg({ scarf: !cfg.scarf }));
      syncFns.push(() => {
        scarfBtn.classList.toggle('on', cfg.scarf);
        scarfBtn.textContent = lang === 'en' ? (cfg.scarf ? 'Scarf: On' : 'Scarf: Off') : (cfg.scarf ? 'Atkı: Açık' : 'Atkı: Kapalı');
      });
    }

    const kindsEl = document.getElementById('studio-kinds');
    if (kindsEl) {
      Object.entries(KIND_NAMES).forEach(([k, [trName, enName]]) => {
        const b = document.createElement('button');
        b.type = 'button';
        b.className = 'kind-chip';
        b.innerHTML = `<span class="kind-ic">${ART[k]}</span><span data-tr="${trName}" data-en="${enName}">${trName}</span>`;
        b.addEventListener('click', () => {
          const s = new Set(cfg.kinds);
          if (s.has(k)) s.delete(k); else s.add(k);
          setCfg({ kinds: Object.keys(KIND_NAMES).filter((x) => s.has(x)) });
        });
        syncFns.push(() => b.classList.toggle('on', cfg.kinds.includes(k)));
        kindsEl.append(b);
      });
    }

    const densEl = document.getElementById('studio-dens');
    if (densEl) {
      [['off', 'Kapalı', 'Off'], ['few', 'Az', 'Few'], ['mix', 'Karışık', 'Mixed'], ['all', 'Hepsi', 'All']].forEach(([v, trN, enN]) => {
        const b = document.createElement('button');
        b.type = 'button';
        b.className = 'seg-btn';
        b.dataset.tr = trN;
        b.dataset.en = enN;
        b.textContent = trN;
        b.addEventListener('click', () => setCfg({ btn: v }));
        syncFns.push(() => b.classList.toggle('on', cfg.btn === v));
        densEl.append(b);
      });
    }

    const snowEl = document.getElementById('studio-snow');
    if (snowEl) {
      [['off', 'Yok', 'Off'], ['low', 'Az', 'Low'], ['mid', 'Orta', 'Medium'], ['heavy', 'Çok', 'Heavy']].forEach(([v, trN, enN]) => {
        const b = document.createElement('button');
        b.type = 'button';
        b.className = 'seg-btn';
        b.dataset.tr = trN;
        b.dataset.en = enN;
        b.textContent = trN;
        b.addEventListener('click', () => setCfg({ snow: v }));
        syncFns.push(() => b.classList.toggle('on', cfg.snow === v));
        snowEl.append(b);
      });
    }

    const lightsEl = document.getElementById('studio-lightset');
    if (lightsEl) {
      [['color', 'Renkli', 'Colorful'], ['warm', 'Sıcak', 'Warm'], ['ice', 'Buz', 'Ice'], ['ruby', 'Kırmızı-Altın', 'Ruby-Gold']].forEach(([v, trN, enN]) => {
        const b = document.createElement('button');
        b.type = 'button';
        b.className = 'seg-btn';
        b.dataset.tr = trN;
        b.dataset.en = enN;
        b.textContent = trN;
        b.addEventListener('click', () => setCfg({ lightset: v }));
        syncFns.push(() => b.classList.toggle('on', cfg.lightset === v));
        lightsEl.append(b);
      });
    }

    document.querySelectorAll('[data-accent-strip]').forEach((strip) => {
      ACCENTS.forEach(([val, label, hex]) => {
        const dot = document.createElement('button');
        dot.type = 'button';
        dot.className = 'accent-dot';
        dot.title = label;
        dot.style.background = hex;
        dot.addEventListener('click', () => setCfg({ accent: val }));
        syncFns.push(() => dot.classList.toggle('on', cfg.accent === val));
        strip.append(dot);
      });
    });

    const shuffleBtn = document.getElementById('studio-shuffle');
    if (shuffleBtn) {
      shuffleBtn.addEventListener('click', () => setCfg({ seed: (cfg.seed * 7 + 13) % 997 }));
    }
  }

  /* ==========================================================================
     5. Sayaç, Konuşma Balonu, Launcher Sekmeleri, Kopyala & Çeviri
     ========================================================================== */
  function tickCountdown() {
    const chip = document.getElementById('ny-chip');
    if (!chip) return;
    const now = new Date();
    const m = now.getMonth(), d = now.getDate(), y = now.getFullYear();
    let txt;
    if (m === 0 && d <= 7) {
      txt = lang === 'en' ? `<b>${y}</b> · Happy New Year!` : `<b>${y}</b> · Mutlu yıllar!`;
    } else {
      const target = new Date(y + 1, 0, 1);
      const days = Math.ceil((target - now) / 864e5);
      if (days <= 1) {
        txt = d === 31
          ? (lang === 'en' ? 'New Year’s Eve tonight!' : 'Bu gece yılbaşı!')
          : (lang === 'en' ? 'New Year is tomorrow!' : 'Yarın yılbaşı!');
      } else {
        txt = lang === 'en'
          ? `<b>${days}</b> days to ${target.getFullYear()}`
          : `Yeni yıla <b>${days}</b> gün`;
      }
    }
    chip.querySelector('span').innerHTML = txt;
  }

  function startSpeechBubble() {
    const bub = document.getElementById('ny-bubble');
    if (!bub) return;
    const phrasesTr = ['Ho ho ho!', 'Mutlu yıllar!', 'Kar yağıyor!', 'Hediyeler hazır!'];
    const phrasesEn = ['Ho ho ho!', 'Happy New Year!', 'It’s snowing!', 'Gifts are ready!'];
    let i = 0;
    setInterval(() => {
      i++;
      const list = lang === 'en' ? phrasesEn : phrasesTr;
      bub.classList.remove('pop');
      void bub.offsetWidth;
      bub.textContent = list[i % list.length];
      bub.classList.add('pop');
    }, 3400);
  }

  function setupLauncherMockup() {
    const btns = document.querySelectorAll('[data-l-tab]');
    const panels = document.querySelectorAll('[data-l-panel]');
    btns.forEach((btn) => {
      btn.addEventListener('click', () => {
        const target = btn.dataset.lTab;
        btns.forEach((b) => b.classList.toggle('active', b === btn));
        panels.forEach((p) => p.classList.toggle('active', p.dataset.lPanel === target));
      });
    });
  }

  function showToast(msg) {
    const box = document.getElementById('toasts');
    if (!box) return;
    const t = document.createElement('div');
    t.className = 'toast';
    t.textContent = msg;
    box.append(t);
    setTimeout(() => t.remove(), 3200);
  }

  function setupActions() {
    document.querySelectorAll('[data-fireworks]').forEach((btn) => {
      btn.addEventListener('click', () => {
        if (typeof window.nyFireworks === 'function') window.nyFireworks(7);
      });
    });

    const copyBtn = document.getElementById('copy-ip-btn');
    if (copyBtn) {
      copyBtn.addEventListener('click', async () => {
        try {
          await navigator.clipboard.writeText('lunexvanilla.com');
        } catch (_) { /* panoya erişim kısıtlıysa yine bildirim göster */ }
        showToast(lang === 'en' ? 'Server IP copied: lunexvanilla.com' : 'Sunucu adresi kopyalandı: lunexvanilla.com');
      });
    }

    const langBtn = document.getElementById('lang-toggle');
    if (langBtn) {
      langBtn.addEventListener('click', () => {
        lang = lang === 'tr' ? 'en' : 'tr';
        document.dispatchEvent(new Event('rivenlanguagechange'));
        document.documentElement.lang = lang;
        langBtn.textContent = lang === 'tr' ? 'EN' : 'TR';
        document.querySelectorAll('[data-tr][data-en]').forEach((el) => {
          el.textContent = lang === 'en' ? el.dataset.en : el.dataset.tr;
        });
        tickCountdown();
        syncFns.forEach((fn) => fn());
      });
    }
  }

  /* ==========================================================================
     6. Başlat
     ========================================================================== */
  function setupFullscreen() {
    const button = document.getElementById('fullscreen-toggle');
    if (!button) return;
    const sync = () => {
      const active = Boolean(document.fullscreenElement);
      const label = lang === 'en'
        ? (active ? 'Exit full screen' : 'Enter full screen')
        : (active ? 'Tam ekrandan çık' : 'Tam ekranı aç');
      button.title = label;
      button.setAttribute('aria-label', label);
      button.classList.toggle('is-active', active);
    };
    button.addEventListener('click', async () => {
      try {
        if (document.fullscreenElement) await document.exitFullscreen();
        else await document.documentElement.requestFullscreen();
      } catch (_) {
        showToast(lang === 'en'
          ? 'Your browser did not allow full screen.'
          : 'Tarayıcı tam ekrana geçişe izin vermedi.');
      }
    });
    document.addEventListener('fullscreenchange', sync);
    document.addEventListener('rivenlanguagechange', sync);
    sync();
  }
  document.addEventListener('DOMContentLoaded', () => {
    mountCharacter();
    buildStudioUI();
    setupLauncherMockup();
    setupActions();
    setupFullscreen();
    startSpeechBubble();
    tickCountdown();
    setCfg({});
    setTimeout(decorateButtons, 60);
  });
})();






