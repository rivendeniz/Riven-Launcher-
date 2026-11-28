/* ===== Karşılama ekranı =====
   Oyuncu adı bir kere kaydedildiyse (config'te offline_name ya da Microsoft hesabı) giriş ekranı HİÇ çıkmaz:
   sadece logo + "RIVEN LAUNCHER" + aurora arka plan kısa süre görünüp açılır.
   İlk açılışta (ad yokken) aynı ekranda tek bir ad kutusu çıkar. Ad bilgisayara kaydedilir. */
showLogin = function () {
  if (document.getElementById('welcome')) return;
  const T = (s) => (typeof tr === 'function' ? tr(s) : s);
  const a = S.account || {};
  const needName = !a.name_set;
  const still = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const SHOW_MS = still ? 500 : 1700;

  const word = [...'RIVEN'].map((c, i) => h('span', { style: `--i:${i}` }, c));
  const logo = h('div', { class: 'wl-logo' }, h('i', { class: 'wl-ring' }), h('i', { class: 'wl-ring r2' }), h('i', { class: 'wl-halo' }),
    h('img', { src: '/favicon-512.png', alt: 'Riven' }));
  const title = h('div', { class: 'wl-word' }, h('b', {}, word), h('small', {}, 'LAUNCHER'));
  const bg = h('div', { class: 'wl-bg' }, h('i', { class: 'a1' }), h('i', { class: 'a2' }), h('i', { class: 'a3' }), h('i', { class: 'vig' }));
  const center = h('div', { class: 'wl-center' }, logo, title);
  const root = h('div', { id: 'welcome', class: 'wl' + (needName ? ' need' : '') }, bg, center);
  document.body.append(root);

  let closed = false;
  const close = () => {
    if (closed) return; closed = true;
    root.classList.add('out');
    setTimeout(() => root.remove(), 700);
    if (typeof route === 'function') { try { route(); } catch (_) { /* yoksay */ } }
  };

  if (!needName) {
    center.append(h('div', { class: 'wl-bar' }, h('i', { style: `animation-duration:${SHOW_MS}ms` })));
    root.addEventListener('click', close);
    setTimeout(close, SHOW_MS);
    return;
  }

  /* ilk açılış: yalnızca ad sor */
  const name = h('input', { class: 'wl-input', maxlength: 16, placeholder: T('Oyuncu adın'), spellcheck: 'false', autocomplete: 'off' });
  const btn = h('button', { class: 'wl-go', type: 'button' }, T('Başla'));
  const ms = h('button', { class: 'wl-link', type: 'button', onclick: () => { close(); location.hash = '#/account'; } }, T('Microsoft hesabıyla giriş yap'));
  let busy = false;
  const submit = async () => {
    const v = name.value.trim();
    if (busy) return;
    if (!/^\w{3,16}$/.test(v)) { toast(T('Ad 3-16 karakter olmalı (harf, rakam, _).'), 'error'); name.focus(); return; }
    busy = true; btn.classList.add('busy'); btn.textContent = '…';
    try {
      S.account = await api('/account/offline', { method: 'POST', body: { name: v } });
      if (typeof whoKey !== 'undefined') whoKey = '';
      if (typeof renderTopbar === 'function') renderTopbar();
      close();
    } catch (e) {
      toast(e.message, 'error'); busy = false; btn.classList.remove('busy'); btn.textContent = T('Başla');
    }
  };
  btn.addEventListener('click', submit);
  name.addEventListener('keydown', (e) => { if (e.key === 'Enter') submit(); });
  center.append(h('div', { class: 'wl-form' }, name, btn), ms);
  setTimeout(() => name.focus(), 350);
};
