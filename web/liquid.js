// Liquid glass: imleci izleyen parlama (--mx/--my) + arka planda hafif paralaks. Bağımlılık yok.
(() => {
  if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;
  try { if (localStorage.getItem('riven-no-glass') === '1') document.documentElement.classList.add('no-glass'); } catch (e) {}
  const SEL = '.panel,.card,.btn,.tab,.chip,.rail-btn,.icon-btn,.row,.modal,.toast,.input,.select,.tile-art';
  let raf = 0, ex = 0, ey = 0, target = null;
  const bg = document.querySelector('.bg');
  addEventListener('pointermove', (e) => {
    ex = e.clientX; ey = e.clientY; target = e.target instanceof Element ? e.target.closest(SEL) : null;
    if (raf) return;
    raf = requestAnimationFrame(() => {
      raf = 0;
      if (target) { const r = target.getBoundingClientRect(); if (r.width && r.height) {
        target.style.setProperty('--mx', ((ex - r.left) / r.width * 100).toFixed(1) + '%');
        target.style.setProperty('--my', ((ey - r.top) / r.height * 100).toFixed(1) + '%'); } }
      if (bg) { bg.style.setProperty('--px', ((ex / innerWidth - .5) * 18).toFixed(1) + 'px'); bg.style.setProperty('--py', ((ey / innerHeight - .5) * 14).toFixed(1) + 'px'); }
    });
  }, { passive: true });
  // Konsoldan kapatmak/açmak için: rivenGlass(false)
  window.rivenGlass = (on) => { document.documentElement.classList.toggle('no-glass', !on); try { localStorage.setItem('riven-no-glass', on ? '0' : '1'); } catch (e) {} };
})();
