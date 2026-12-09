'use strict';
/* Riven · Yılbaşı teması: kar yağışı, pikselli çam ormanı, ışık zinciri, yeni yıl sayacı + havai fişek.
   Yalnızca html[data-theme="newyear"] iken çalışır; tema değişince kendiliğinden durur/başlar.
   app.js'ten SONRA yüklenir. Kapatmak için index.html'den bu dosyanın satırını sil. */
(() => {
  const NAME = 'newyear';
  const root = document.documentElement;
  const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const rnd = (a, b) => a + Math.random() * (b - a);
  const on = () => root.getAttribute('data-theme') === NAME;
  const cfg = () => window.nyCfg || {};   // newyear2.js: Hesap > Yılbaşı stüdyosu ayarları
  const LIGHTSETS = { warm: ['#ffd166', '#ffe9a8', '#ffb84d', '#fff1c2'], ice: ['#7dd3fc', '#bae6fd', '#e0f2fe', '#a5b4fc', '#5eead4'],
    ruby: ['#ff4d6a', '#ffd166', '#e5384f', '#ffb3c0'], color: ['#ff4d6a', '#ffd166', '#5eead4', '#7dd3fc', '#fda4af', '#a7f3d0'] };

  try { THEMES[NAME] = ['Yılbaşı', '#e5384f']; } catch (_) { /* app.js yoksa sessizce geç */ }
  try { Object.assign(EN, { 'Yılbaşı': 'New Year', 'Mutlu yıllar!': 'Happy New Year!', 'Bu gece yılbaşı!': 'New Year’s Eve tonight!', 'Yarın yılbaşı!': 'New Year is tomorrow!' }); } catch (_) { /* çeviri yok */ }

  const bg = document.querySelector('.bg');
  const mk = (cls) => { const c = document.createElement('canvas'); c.className = 'ny-deco ' + cls; return c; };
  const back = mk('ny-back'), front = mk('ny-front');
  if (bg) bg.append(back);
  document.body.append(front);
  const bctx = back.getContext('2d'), fctx = front.getContext('2d');

  let W = 0, H = 0, dpr = 1, wind = 0, windT = 0;
  let flakes = [], fFlakes = [], trees = [], lights = [], ground = null, sparks = [], rockets = [];
  const PAL = ['#ff5a73', '#ffd166', '#7dd3fc', '#86efac', '#fff'];

  /* ------------------------------------------------ pikselli ladin (Minecraft stili) */
  function spruce(ctx, x, baseY, u, tiers, light) {
    const rows = [];
    for (let t = 0; t < tiers; t++) rows.push(2 * t + 1, 2 * t + 3, 2 * t + 3);
    const total = rows.length;
    ctx.fillStyle = '#1b1410'; ctx.fillRect(x - u, baseY - 2 * u, 2 * u, 2 * u);       // gövde
    rows.forEach((w, i) => {
      const y = baseY - 2 * u - (total - i) * u, left = x - (w * u) / 2;
      ctx.fillStyle = i % 3 === 0 ? '#0e3b30' : '#082a24'; ctx.fillRect(left, y, w * u, u);
      if (i % 3 === 0 || Math.random() < .12) {                                        // kar
        ctx.fillStyle = 'rgba(226,238,255,.82)'; ctx.fillRect(left, y, w * u, u * .5);
      }
      if (Math.random() < .5 && w > 2) { ctx.fillStyle = 'rgba(0,0,0,.18)'; ctx.fillRect(left + (w - 1) * u, y, u, u); }
      if (light && i > 1 && Math.random() < .55) {                                      // süs ışıkları
        const lx = left + Math.floor(Math.random() * w) * u;
        lights.push({ x: lx + u * .5, y: y + u * .5, s: u, c: PAL[(Math.random() * 4) | 0], p: Math.random() * 6.3, f: rnd(.8, 2.2) });
      }
    });
    if (light) lights.push({ x, y: baseY - 2 * u - total * u - u * .2, s: u * 1.6, c: '#ffd166', p: 0, f: 1.1, star: true });
  }

  function buildForest() {
    trees = []; lights = [];
    if (cfg().forest === false) { ground = null; return; }
    const g = document.createElement('canvas'); g.width = Math.ceil(W * dpr); g.height = Math.ceil(H * dpr);
    const c = g.getContext('2d'); c.scale(dpr, dpr);
    const gy = H * .93;
    let x = rnd(-10, 30);
    const seq = [];
    while (x < W + 40) { seq.push({ x, big: Math.random() }); x += rnd(70, 190); }
    seq.sort((a, b) => a.big - b.big);                                                      // küçükler arkada
    seq.forEach(({ x: tx, big }) => {
      const u = 4 + Math.round(big * 2), tiers = 3 + Math.round(big * 3), far = big < .45;
      c.globalAlpha = far ? .4 : .85;
      spruce(c, tx, gy + (far ? -4 : 6) - big * 6, u, tiers, big > .35);
    });
    c.globalAlpha = 1;
    // kar zemini: bloklu tepecikler
    const bw = 22; let h0 = 0;
    for (let bx = 0; bx < W; bx += bw) {
      h0 = Math.max(-1, Math.min(2, h0 + (Math.random() < .5 ? -1 : 1) * (Math.random() < .4 ? 1 : 0)));
      const top = gy - 2 + h0 * 6;
      const gr = c.createLinearGradient(0, top, 0, H); gr.addColorStop(0, 'rgba(232,242,255,.55)'); gr.addColorStop(.18, 'rgba(160,185,225,.26)'); gr.addColorStop(1, 'rgba(60,85,140,.08)');
      c.fillStyle = gr; c.fillRect(bx, top, bw + 1, H - top);
      c.fillStyle = 'rgba(255,255,255,.55)'; c.fillRect(bx, top, bw + 1, 2);
    }
    ground = g;
  }

  /* ------------------------------------------------ kar taneleri (kare piksel) */
  function mkFlake(layer) {
    return layer === 0
      ? { x: rnd(0, W), y: rnd(0, H), s: [2, 2, 3, 4][(Math.random() * 4) | 0], v: rnd(.35, 1.1), a: rnd(.35, .85), p: rnd(0, 6.3), f: rnd(.4, 1.2) }
      : { x: rnd(0, W), y: rnd(0, H), s: [5, 6, 8][(Math.random() * 3) | 0], v: rnd(1.1, 2), a: rnd(.12, .28), p: rnd(0, 6.3), f: rnd(.3, .8) };
  }
  function resize() {
    dpr = Math.min(devicePixelRatio || 1, 1.5);
    W = innerWidth; H = innerHeight;
    for (const c of [back, front]) { c.width = Math.ceil(W * dpr); c.height = Math.ceil(H * dpr); }
    bctx.setTransform(dpr, 0, 0, dpr, 0, 0); fctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    const kSnow = { off: 0, low: .45, mid: 1, heavy: 2 }[cfg().snow || 'mid'] ?? 1;
    const n = Math.round(Math.min(110, W * H / 14000) * kSnow);
    flakes = Array.from({ length: n }, () => mkFlake(0));
    fFlakes = Array.from({ length: Math.round(n / 4) }, () => mkFlake(1));
    buildForest(); drawLights(); if (reduce) frame(0);
  }
  const step = (arr, ctx, t, dt) => {
    for (const f of arr) {
      f.y += f.v * dt; f.x += (Math.sin(t * .001 * f.f + f.p) * .45 + wind * f.v) * dt;
      if (f.y > H + 8) { f.y = -8; f.x = rnd(0, W); }
      if (f.x > W + 8) f.x = -8; else if (f.x < -8) f.x = W + 8;
      ctx.globalAlpha = f.a; ctx.fillStyle = '#fff';
      ctx.fillRect(Math.round(f.x / 2) * 2, Math.round(f.y / 2) * 2, f.s, f.s);
    }
    ctx.globalAlpha = 1;
  };

  /* ------------------------------------------------ havai fişek */
  function burst(x, y) {
    const col = [PAL[(Math.random() * 4) | 0], PAL[(Math.random() * 4) | 0]];
    for (let i = 0; i < 80; i++) {
      const a = Math.random() * 6.283, sp = rnd(1, 5.2) * (Math.random() < .3 ? .55 : 1);
      sparks.push({ x, y, vx: Math.cos(a) * sp, vy: Math.sin(a) * sp, l: 1, d: rnd(.008, .017), s: Math.random() < .3 ? 4 : 3, c: col[i & 1] });
    }
  }
  window.nyFireworks = (n = 5) => {
    for (let i = 0; i < n; i++) setTimeout(() => {
      if (!on()) return;
      rockets.push({ x: rnd(W * .15, W * .85), y: H, ty: rnd(H * .14, H * .45), vy: -rnd(10, 14) });
      if (!running) loop();
    }, i * 380);
  };
  const stepFx = (dt) => {
    for (let i = rockets.length - 1; i >= 0; i--) {
      const r = rockets[i]; r.y += r.vy * dt; fctx.fillStyle = '#ffe9a8'; fctx.fillRect(r.x, r.y, 3, 8);
      if (r.y <= r.ty) { burst(r.x, r.y); rockets.splice(i, 1); }
    }
    for (let i = sparks.length - 1; i >= 0; i--) {
      const s = sparks[i]; s.x += s.vx * dt; s.y += s.vy * dt; s.vy += .055 * dt; s.vx *= Math.pow(.985, dt); s.l -= s.d * dt;
      if (s.l <= 0) { sparks.splice(i, 1); continue; }
      fctx.globalAlpha = Math.min(1, s.l * 1.4); fctx.fillStyle = s.c; fctx.fillRect(Math.round(s.x), Math.round(s.y), s.s, s.s);
    }
    fctx.globalAlpha = 1;
  };

  /* ------------------------------------------------ çizim döngüsü */
  let running = false, last = 0;
  function frame(t, dt = 1) {
    bctx.clearRect(0, 0, W, H); fctx.clearRect(0, 0, W, H);
    if (ground) bctx.drawImage(ground, 0, 0, W, H);
    for (const l of lights) {                                                              // yanıp sönen ışıklar
      const k = l.star ? .75 + .25 * Math.sin(t * .0012) : .35 + .65 * Math.max(0, Math.sin(t * .001 * l.f + l.p));
      bctx.fillStyle = l.c; bctx.globalAlpha = .2 * k; bctx.beginPath(); bctx.arc(l.x, l.y, l.s * 1.5, 0, 6.283); bctx.fill();
      bctx.globalAlpha = k; bctx.fillRect(l.x - l.s * .3, l.y - l.s * .3, l.s * .6, l.s * .6);
      if (l.star) { bctx.fillRect(l.x - l.s * .15, l.y - l.s * .7, l.s * .3, l.s * 1.4); bctx.fillRect(l.x - l.s * .7, l.y - l.s * .15, l.s * 1.4, l.s * .3); }
    }
    bctx.globalAlpha = 1;
    step(flakes, bctx, t, dt); step(fFlakes, fctx, t, dt); stepFx(dt);
  }
  function loop() {
    if (running) return; running = true;
    const tick = (t) => {
      if (!on() || document.hidden || reduce) { running = false; if (on()) frame(t); return; }
      if (t - last > 32) { const dt = Math.min(8, (t - last) / 16.7); last = t; wind += (windT - wind) * .04; frame(t, dt); }
      requestAnimationFrame(tick);
    };
    requestAnimationFrame(tick);
  }
  addEventListener('pointermove', (e) => { windT = (e.clientX / innerWidth - .5) * .5; }, { passive: true });
  document.addEventListener('visibilitychange', () => { if (!document.hidden && on()) loop(); });

  /* ------------------------------------------------ ışık zinciri */
  const lightsBox = document.createElement('div'); lightsBox.id = 'ny-lights'; lightsBox.className = 'ny-deco';
  document.body.append(lightsBox);
  function drawLights() {
    const seg = Math.max(120, Math.round(W / Math.round(W / 170)));
    const cols = LIGHTSETS[cfg().lightset] || LIGHTSETS.color;
    let wire = '', bulbs = '', ci = 0;
    for (let x0 = -10; x0 < W + seg; x0 += seg) {
      const x1 = x0 + seg, sag = 20;
      wire += `<path class="wire" d="M${x0} 1 Q${(x0 + x1) / 2} ${sag} ${x1} 1"/>`;
      for (let k = 1; k <= 5; k++) {
        const t = k / 6, x = (1 - t) * (1 - t) * x0 + 2 * (1 - t) * t * ((x0 + x1) / 2) + t * t * x1;
        const y = (1 - t) * (1 - t) * 1 + 2 * (1 - t) * t * sag + t * t * 1;
        const c = cols[ci++ % cols.length];
        if (k === 3 && ci % 4 === 0) {                                                       // altın süs topu
          bulbs += `<g class="bauble" transform="translate(${x.toFixed(1)} ${y.toFixed(1)})"><line x1="0" y1="0" x2="0" y2="8" stroke="#c9a227" stroke-width="1"/><circle cx="0" cy="14" r="6.2" fill="#e5384f"/><circle cx="-2" cy="12" r="1.8" fill="#fff" opacity=".7"/><rect x="-2" y="7" width="4" height="3" fill="#ffd166"/></g>`;
        } else {
          bulbs += `<g class="bulb" transform="translate(${x.toFixed(1)} ${(y + 1).toFixed(1)}) rotate(${(x1 - x0) * (t - .5) * .12})"><rect class="cap" x="-2" y="0" width="4" height="4" rx="1"/><ellipse cx="0" cy="8.5" rx="3.3" ry="5" fill="${c}" style="filter:drop-shadow(0 0 5px ${c})"/><ellipse cx="-1" cy="7" rx="1" ry="1.7" fill="#fff" opacity=".55"/></g>`;
        }
      }
    }
    lightsBox.innerHTML = `<svg viewBox="0 0 ${W} 46" preserveAspectRatio="none" aria-hidden="true">${wire}${bulbs}</svg>`;
  }

  /* ------------------------------------------------ yeni yıl sayacı */
  const chip = document.createElement('button'); chip.id = 'ny-chip'; chip.className = 'ny-deco'; chip.type = 'button';
  chip.title = '🎆'; document.body.append(chip);
  chip.addEventListener('click', () => window.nyFireworks(6));
  const STAR = '<svg viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M12 1.5l2.6 6.9 7.4.4-5.8 4.6 2 7.1L12 16.6 5.8 20.5l2-7.1L2 8.8l7.4-.4z"/></svg>';
  function tick() {
    const now = new Date(), m = now.getMonth(), d = now.getDate(), y = now.getFullYear();
    const en = typeof LANG !== 'undefined' && LANG === 'en';
    const tt = (s) => (typeof tr === 'function' ? tr(s) : s);
    let txt;
    if (m === 0 && d <= 7) txt = `<b>${y}</b> · ${tt('Mutlu yıllar!')}`;
    else {
      const target = new Date(m === 11 || m === 0 ? (m === 11 ? y + 1 : y) : y + 1, 0, 1);
      const days = Math.ceil((target - now) / 864e5);
      txt = days <= 1 ? (now.getDate() === 31 ? tt('Bu gece yılbaşı!') : tt('Yarın yılbaşı!'))
        : en ? `<b>${days}</b> days to ${target.getFullYear()}` : `Yeni yıla <b>${days}</b> gün`;
    }
    chip.innerHTML = STAR + `<span>${txt}</span>`;
    if (m === 11 && d === 31 && now.getHours() === 23 && now.getMinutes() === 59 && now.getSeconds() >= 50) window.nyFireworks(8);
  }

  /* ------------------------------------------------ aç / kapat */
  const sync = () => { if (on()) { tick(); loop(); } };
  new MutationObserver(sync).observe(root, { attributes: true, attributeFilter: ['data-theme'] });
  addEventListener('resize', () => { clearTimeout(resize.t); resize.t = setTimeout(resize, 150); });
  setInterval(() => { if (on()) tick(); }, 30000);
  window.nyRebuild = resize;   // ayar değişince kar/orman/ışık yeniden kurulur
  resize(); sync();
})();
