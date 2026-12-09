/* Minecraft yükleniyor ekranı: oyun hazırlanırken (indirme/kurulum) cam bir ekran açılır.
   "Gizle" ile kapanır (üstte küçük bir ilerleme hapı kalır), "Parkur yap" seni AFK parkur alanına atar.
   Kapatmak için index.html'den bu dosyanın satırını sil. */
(() => {
  if (typeof S === 'undefined' || typeof h !== 'function') return;
  Object.assign(EN, {
    'Minecraft yükleniyor': 'Minecraft is loading', 'Gizle': 'Hide', 'Parkur yap': 'Play parkour', 'Minecraft açılıyor…': 'Launching Minecraft…',
    'Minecraft açıldı': 'Minecraft is open', 'Oyun hazırlanıyor…': 'Preparing the game…',
    'İlk açılışta oyun dosyaları indirilir, biraz sürebilir. Beklerken parkur yapabilirsin.': 'Game files are downloaded on first launch, this may take a while. You can play parkour while you wait.',
    'Hazırlık sürüyor': 'Still preparing', 'Yükleme': 'Loading',
  });
  const T = (s) => (typeof tr === 'function' ? tr(s) : s);
  let overlay = null, chip = null, hidden = false, curId = null, t0 = 0, doneTimer = 0;
  const els = {};

  function instOf(id) { try { return (CACHE.instances || []).find((i) => i.id === id) || null; } catch (_) { return null; } }

  function build() {
    const orb = h('div', { class: 'ld-orb' }, h('i', { class: 'r1' }), h('i', { class: 'r2' }), h('i', { class: 'sweep' }), h('div', { class: 'ld-logo' }, h('img', { src: '/favicon-180.png', alt: '' })));
    els.title = h('h2', { class: 'ld-title' }, T('Minecraft yükleniyor'));
    els.inst = h('div', { class: 'ld-inst' });
    els.status = h('div', { class: 'ld-status' }, T('Oyun hazırlanıyor…'));
    els.fill = h('i', {});
    els.pct = h('span', { class: 'ld-pct' }, '');
    els.bar = h('div', { class: 'ld-bar' }, els.fill);
    els.tip = h('p', { class: 'ld-tip' }, T('İlk açılışta oyun dosyaları indirilir, biraz sürebilir. Beklerken parkur yapabilirsin.'));
    const park = h('button', { class: 'btn primary big ld-park', onclick: () => { hidden = true; render(); location.hash = '#/afk'; } }, icon('gamepad', 20), T('Parkur yap'));
    const hide = h('button', { class: 'btn big ld-hide', onclick: () => { hidden = true; render(); } }, T('Gizle'));
    const card = h('div', { class: 'ld-card' }, orb, els.title, els.inst, h('div', { class: 'ld-row' }, els.status, els.pct), els.bar, els.tip, h('div', { class: 'ld-actions' }, park, hide));
    overlay = h('div', { class: 'ld-root' }, card);
    chip = h('button', { class: 'ld-chip', title: T('Minecraft yükleniyor'), onclick: () => { hidden = false; render(); } },
      h('span', { class: 'ld-chip-ring' }), h('span', { class: 'ld-chip-t' }, T('Yükleme')), h('span', { class: 'ld-chip-p' }, ''));
    document.body.append(overlay, chip);
  }

  function fill() {
    const p = Math.max(0, Math.min(1, S.progress || 0)), pct = Math.round(p * 100);
    els.fill.style.width = (p > 0 ? pct : 0) + '%';
    els.bar.classList.toggle('indet', p <= 0.001);
    els.pct.textContent = p > 0.001 ? pct + '%' : '';
    els.status.textContent = T(S.status || 'Oyun hazırlanıyor…');
    const inst = instOf(curId);
    els.inst.textContent = inst ? `${inst.name} • ${inst.mc_version}` : '';
    els.inst.style.display = inst ? '' : 'none';
    chip.querySelector('.ld-chip-p').textContent = p > 0.001 ? pct + '%' : '…';
  }

  function render() {
    if (!overlay) return;
    const busy = !!S.preparing;
    const show = busy && !hidden;
    overlay.classList.toggle('on', show);
    chip.classList.toggle('on', busy && hidden);
    if (busy) fill();
  }

  function finish(ok) {          // hazırlık bitti: kısa bir "açıldı" gösterip kapan
    if (ok && overlay.classList.contains('on')) {
      els.title.textContent = T('Minecraft açıldı'); els.status.textContent = ''; els.pct.textContent = '100%'; els.fill.style.width = '100%'; els.bar.classList.remove('indet');
      overlay.classList.add('done');
      clearTimeout(doneTimer);
      doneTimer = setTimeout(() => { overlay.classList.remove('on', 'done'); els.title.textContent = T('Minecraft yükleniyor'); }, 1400);
    } else { overlay.classList.remove('on'); }
    chip.classList.remove('on');
  }

  function tick() {
    if (!overlay) build();
    const id = S.preparing || null;
    if (id && id !== curId) { curId = id; hidden = false; t0 = Date.now(); clearTimeout(doneTimer); overlay.classList.remove('done'); els.title.textContent = T('Minecraft yükleniyor'); }
    if (!id && curId) {
      const ok = S.running && S.running.includes(curId);
      curId = null; hidden = false;
      finish(ok);
      return;
    }
    if (id) {
      // çok hızlı (önbellekte) açılışlarda ekran yanıp sönmesin: 1 sn sonra ya da indirme başlayınca göster
      const dl = /indir|kurul|Java|Forge|OptiFine|dosya|kütüphane|asset/i.test(S.status || '');
      if (!hidden && !overlay.classList.contains('on') && !(Date.now() - t0 > 900 || dl)) return;
      render();
    }
  }
  setInterval(tick, 350);
  addEventListener('keydown', (e) => { if (e.key === 'Escape' && overlay && overlay.classList.contains('on') && !overlay.classList.contains('done')) { hidden = true; render(); } });
})();
