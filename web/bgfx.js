/* Riven arka planı v3: GPU'da akan "sıvı ipek" ışıklar + aurora perdeleri + parıldayan yıldızlar.
   Tema rengine (--glow, --glow2, --bg1, --bg2) otomatik uyum sağlar. WebGL yoksa eski 2D sahneye düşer.
   Kapatmak için index.html'den bu satırı sil. */
function startScene() {
  const cv = document.getElementById('scene');
  if (!cv) return;
  const gl = cv.getContext('webgl', { antialias: false, alpha: false, depth: false, powerPreference: 'low-power' });
  if (!gl) return startScene2D();

  const VS = 'attribute vec2 a;void main(){gl_Position=vec4(a,0.,1.);}';
  const FS = `precision mediump float;
uniform vec2 R;uniform float T;uniform vec2 M;uniform vec3 G,G2,B1,B2;
float h(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
float n(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);
  return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+1.),f.x),f.y);}
float fbm(vec2 p){float v=0.,a=.5;mat2 m=mat2(.8,.6,-.6,.8);for(int i=0;i<5;i++){v+=a*n(p);p=m*p*2.02;a*=.5;}return v;}
void main(){
  vec2 uv=gl_FragCoord.xy/R;float as=R.x/R.y;
  vec2 p=(uv-.5)*vec2(as,1.)+M*.035;float t=T*.045;
  // derin taban
  vec3 sky=mix(B1,G*.10+vec3(.035,.04,.10),.7);
  vec3 col=mix(B2,sky,smoothstep(-.1,1.,uv.y+.12*sin(uv.x*2.+t)));
  // alan bükülmeli sıvı ipek
  vec2 q=vec2(fbm(p*1.3+vec2(0,t)),fbm(p*1.3+vec2(5.2,1.3)-t*.8));
  vec2 r=vec2(fbm(p*1.5+2.2*q+vec2(1.7,9.2)+t*.9),fbm(p*1.5+2.2*q+vec2(8.3,2.8)-t*.7));
  float f=fbm(p*1.1+2.4*r);
  vec3 ind=vec3(.39,.40,.95),vio=vec3(.58,.36,.97),pnk=vec3(.93,.30,.62);
  vec3 silk=mix(ind,vio,clamp(r.x*1.4-.2,0.,1.));
  silk=mix(silk,G,clamp(q.y*q.y*1.8,0.,1.));
  silk=mix(silk,pnk,clamp((r.y-.55)*2.2,0.,.55));
  float glow=smoothstep(.30,.80,f)*smoothstep(0.,.45,uv.y);
  col+=silk*glow*glow*.42;
  // ipek kıvrımlarında ince parlak çizgi
  float ridge=1.-abs(fract(f*3.2+t*.3)*2.-1.);col+=mix(G,vec3(1),.35)*pow(ridge,14.)*glow*.10;
  // aurora perdeleri
  for(int i=0;i<2;i++){float fi=float(i);
    float y=-.02+fi*.10+.07*sin(p.x*1.6+t*2.2+fi*2.4)+.10*(fbm(vec2(p.x*1.4+fi*7.,t*1.2))-.5);
    float d=p.y-y;float band=d>0.?exp(-d*3.2):exp(-d*d*260.);
    float sh=.35+.65*pow(n(vec2(p.x*18.+fi*31.,t*5.)),1.5);
    vec3 cc=mix(mix(G,G2,fi*.5),vec3(.62,.36,.98),clamp(d*1.6+.1,0.,.85));
    col+=cc*band*sh*(.34-fi*.12);}
  // yıldızlar
  vec2 sp=uv*vec2(as,1.)*70.+M*1.5;vec2 si=floor(sp);float sr=h(si);
  if(sr>.965){vec2 so=fract(sp)-.5-(vec2(h(si+3.1),h(si+7.7))-.5)*.6;
    float tw=.45+.55*sin(T*(.6+sr*2.)+sr*60.);col+=vec3(.86,.9,1.)*smoothstep(.09,0.,length(so))*tw*.75;}
  // ufuk ışıması (manzaranın arkasında)
  col+=mix(G,G2,.4)*exp(-abs(uv.y-.30)*7.)*.20;
  // blok blok Minecraft ufku: iki katman, yavaşça kayar, fareyle derinlik verir
  for(int k=0;k<2;k++){float fk=float(k);
    float bw=mix(.030,.044,fk);
    float x=uv.x*as+T*mix(.004,.009,fk)+M.x*mix(.015,.04,fk);
    float c=floor(x/bw);
    float hh=n(vec2(c*.21,fk*9.))*.55+n(vec2(c*.06,fk*3.7))*.45;
    hh=floor(hh*7.)/7.;
    float top=mix(.085,.02,fk)+hh*mix(.17,.12,fk)+M.y*mix(.01,.025,fk);
    float d=top-uv.y;
    if(d>0.){
      vec3 hill=mix(B2*.55,mix(B2,G*.22,.45),1.-fk);           // uzak katman renkli, yakın koyu
      hill+=G*exp(-d*mix(55.,70.,fk))*mix(.30,.22,fk);          // üst kenarda ışık
      float edge=step(d,mix(.0035,.0045,fk));col=mix(col,hill,.94);col+=mix(G,vec3(1),.3)*edge*mix(.22,.16,fk);
      // blok dokusu: çok hafif ızgara
      float gx=fract(x/bw),gy=fract(uv.y/bw);col*=1.-.07*step(.92,max(gx,gy));
    }}
  // yükselen ateş böcekleri
  { vec2 fp=uv*vec2(as,1.)*vec2(7.,4.)-vec2(0.,T*.06);vec2 fi=floor(fp);float fr=h(fi+11.);
    if(fr>.78){vec2 fo=fract(fp)-.5-vec2(sin(T*.7+fr*40.)*.25,cos(T*.5+fr*25.)*.2);
      float fl=smoothstep(.12,0.,length(fo*vec2(1.,1.75)))*(.5+.5*sin(T*2.+fr*90.));
      col+=G2*fl*.55*smoothstep(.75,.15,uv.y);} }
  // vinyet + ince film greni (renk bandını önler)
  col*=1.-.55*smoothstep(.45,1.25,length((uv-.5)*vec2(as*.85,1.2)));
  col+=(h(gl_FragCoord.xy+fract(T)*91.)-.5)*.022;
  gl_FragColor=vec4(col,1.);
}`;
  const sh = (type, src) => { const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s); return gl.getShaderParameter(s, gl.COMPILE_STATUS) ? s : (console.warn(gl.getShaderInfoLog(s)), null); };
  const vs = sh(gl.VERTEX_SHADER, VS), fs = sh(gl.FRAGMENT_SHADER, FS);
  if (!vs || !fs) return startScene2D();
  const pr = gl.createProgram(); gl.attachShader(pr, vs); gl.attachShader(pr, fs); gl.linkProgram(pr);
  if (!gl.getProgramParameter(pr, gl.LINK_STATUS)) return startScene2D();
  gl.useProgram(pr);
  gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
  gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
  const U = {}; ['R', 'T', 'M', 'G', 'G2', 'B1', 'B2'].forEach((k) => (U[k] = gl.getUniformLocation(pr, k)));

  // eski CSS ışık kürelerini kapat: artık shader çiziyor (GPU'yu boşa yormasın)
  const bg = cv.parentElement; bg.classList.add('gl');
  const st = document.createElement('style'); st.textContent = '.bg.gl .blob,.bg.gl::before{display:none!important}#scene{opacity:1!important;width:100%;height:100%;position:absolute;inset:0}'; document.head.appendChild(st);

  // yumuşak geçişler tam çözünürlük istemez: %60 ölçekte çiz, CSS büyütsün (çok hızlı)
  const SCALE = .6;
  const size = () => { cv.width = Math.max(2, innerWidth * SCALE | 0); cv.height = Math.max(2, innerHeight * SCALE | 0); gl.viewport(0, 0, cv.width, cv.height); };
  size(); addEventListener('resize', size);

  // tema renkleri (tema değişince yumuşakça geçiş yapar)
  const css = (k, d) => { const v = getComputedStyle(document.documentElement).getPropertyValue(k).trim(); if (!v) return d;
    if (v[0] === '#') { const x = v.length === 4 ? v.slice(1).split('').map((c) => c + c).join('') : v.slice(1, 7); return [0, 2, 4].map((i) => parseInt(x.substr(i, 2), 16) / 255); }
    const a = v.split(',').map(Number); return a.length === 3 && !a.some(isNaN) ? a.map((c) => c / 255) : d; };
  const want = {}, cur = {};
  const readTheme = () => { want.G = css('--glow', [.13, .83, .93]); want.G2 = css('--glow2', [.4, .9, .98]); want.B1 = css('--bg1', [.06, .07, .17]); want.B2 = css('--bg2', [.02, .03, .08]); };
  readTheme(); Object.keys(want).forEach((k) => (cur[k] = want[k].slice()));
  new MutationObserver(readTheme).observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme', 'style', 'class'] });

  let mx = 0, my = 0, tmx = 0, tmy = 0, last = 0, t0 = performance.now();
  addEventListener('pointermove', (e) => { tmx = e.clientX / innerWidth - .5; tmy = .5 - e.clientY / innerHeight; }, { passive: true });
  const draw = (now) => {
    mx += (tmx - mx) * .05; my += (tmy - my) * .05;
    for (const k in want) for (let i = 0; i < 3; i++) cur[k][i] += (want[k][i] - cur[k][i]) * .06;
    gl.uniform2f(U.R, cv.width, cv.height); gl.uniform1f(U.T, (now - t0) / 1000); gl.uniform2f(U.M, mx, my);
    for (const k in cur) gl.uniform3fv(U[k], cur[k]);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
  };
  const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches || document.body.classList.contains('mob');
  if (reduce) { draw(performance.now() + 4e4); addEventListener('resize', () => draw(performance.now() + 4e4)); return; }
  // odaktayken akıcı 60 fps, arka plandayken 12 fps, gizliyken durur
<<<<<<< HEAD
  const loop = (now) => { requestAnimationFrame(loop); if (document.hidden) return; const gap = document.hasFocus() ? 15 : 80; if (now - last < gap) return; last = now; draw(now); };
=======
  const loop = (now) => { requestAnimationFrame(loop); if (document.hidden) return; if (last && document.body.classList.contains('splash')) return; const gap = document.hasFocus() ? 15 : 80; if (now - last < gap) return; last = now; draw(now); };
>>>>>>> cb51ee9 (LiquidGlassRiven 2.1.5 zor)
  requestAnimationFrame(loop);
  cv.addEventListener('webglcontextlost', (e) => { e.preventDefault(); }, false);
}

/* ---- yedek: WebGL olmayan sistemler için eski 2D sahne ---- */
function startScene2D() {
  const cv = document.getElementById('scene');
  if (!cv) return;
  const ctx = cv.getContext('2d');
  let W = 0, H = 0, t = 0, last = 0, mx = 0, my = 0, tmx = 0, tmy = 0, acc = [34, 211, 238];
  const size = () => { const d = Math.min(devicePixelRatio || 1, 1.5); W = innerWidth; H = innerHeight; cv.width = W * d; cv.height = H * d; ctx.setTransform(d, 0, 0, d, 0, 0); };
  size(); addEventListener('resize', size);
  addEventListener('pointermove', (e) => { tmx = e.clientX / innerWidth - .5; tmy = e.clientY / innerHeight - .5; }, { passive: true });
  const rnd = (a, b) => a + Math.random() * (b - a);

  // renk ışık küreleri: x,y merkez (0-1), r yarıçap (ekran yüksekliği oranı), hız ve faz
  const ORBS = [
    { c: [99, 102, 241], a: .50, r: .85, x: .12, y: .10, sx: .050, sy: .040, p: 0 },    // indigo
    { c: [139, 92, 246], a: .40, r: .80, x: .90, y: .14, sx: .040, sy: .055, p: 1.7 },  // mor
    { c: [34, 211, 238], a: .30, r: .75, x: .16, y: .98, sx: .055, sy: .035, p: 3.1 },  // camgöbeği
    { c: [236, 72, 153], a: .26, r: .70, x: .88, y: .96, sx: .035, sy: .045, p: 4.4 },  // gül
    { c: [99, 102, 241], a: .20, r: .55, x: .52, y: .52, sx: .090, sy: .070, p: 2.2 },  // orta, hafif
  ];
  const STARS = Array.from({ length: 80 }, () => ({ x: Math.random(), y: Math.random(), z: rnd(.6, 1.6), p: rnd(0, 6.3), f: rnd(.01, .035) }));
  const CUBES = Array.from({ length: 7 }, (_, i) => ({
    x: rnd(.04, .96), y: rnd(.08, .92), s: rnd(18, 58), z: rnd(.3, 1), ph: rnd(0, 6.3), vy: rnd(.0004, .0011), dr: rnd(-.00006, .00006),
    hue: i % 3,
  }));
  const TINT = [[[236, 254, 255], [34, 211, 238], [99, 102, 241]], [[224, 231, 255], [99, 102, 241], [67, 56, 202]], [[245, 232, 255], [139, 92, 246], [67, 56, 202]]];

  function cube(cx, cy, s, tint, al) {
    const h = s * .866, [top, left, right] = tint;
    const P = { t: [cx, cy - s], tr: [cx + h, cy - s / 2], br: [cx + h, cy + s / 2], b: [cx, cy + s], bl: [cx - h, cy + s / 2], tl: [cx - h, cy - s / 2], c: [cx, cy] };
    const face = (keys, col, a, grad) => {
      ctx.beginPath(); keys.forEach((k, i) => (i ? ctx.lineTo(...P[k]) : ctx.moveTo(...P[k]))); ctx.closePath();
      const g = ctx.createLinearGradient(P[keys[0]][0], P[keys[0]][1], P[keys[2]][0], P[keys[2]][1]);
      g.addColorStop(0, `rgba(${col},${a})`); g.addColorStop(1, `rgba(${grad},${a * .35})`); ctx.fillStyle = g; ctx.fill();
    };
    face(['tl', 't', 'tr', 'c'], top.join(), .30 * al, left.join());
    face(['c', 'br', 'b', 'bl'], left.join(), .26 * al, right.join());
    face(['c', 'tr', 'br', 'b'], right.join(), .30 * al, left.join());
    ctx.lineJoin = 'round'; ctx.lineWidth = Math.max(1, s * .035);
    ctx.strokeStyle = `rgba(255,255,255,${.55 * al})`; ctx.beginPath(); ctx.moveTo(...P.tl); ctx.lineTo(...P.t); ctx.lineTo(...P.tr); ctx.stroke();
    ctx.strokeStyle = `rgba(255,255,255,${.22 * al})`; ctx.beginPath(); ctx.moveTo(...P.tl); ctx.lineTo(...P.c); ctx.lineTo(...P.tr); ctx.moveTo(...P.c); ctx.lineTo(...P.b); ctx.stroke();
    ctx.strokeStyle = `rgba(165,180,252,${.30 * al})`; ctx.beginPath(); ctx.moveTo(...P.tl); ctx.lineTo(...P.bl); ctx.lineTo(...P.b); ctx.lineTo(...P.br); ctx.lineTo(...P.tr); ctx.stroke();
  }

  function draw() {
    t++; mx += (tmx - mx) * .04; my += (tmy - my) * .04;
    if (t % 60 === 1) { const a = getComputedStyle(document.documentElement).getPropertyValue('--glow').split(',').map(Number); if (a.length === 3 && !a.some(isNaN)) acc = a; }
    ctx.clearRect(0, 0, W, H);
    ctx.globalCompositeOperation = 'lighter';
    // ışık küreleri
    ORBS.forEach((o, i) => {
      const x = (o.x + Math.sin(t * o.sx * .06 + o.p) * .10 - mx * .03) * W, y = (o.y + Math.cos(t * o.sy * .06 + o.p) * .10 - my * .03) * H, r = o.r * H;
      const g = ctx.createRadialGradient(x, y, 0, x, y, r);
      g.addColorStop(0, `rgba(${o.c},${o.a * .55})`); g.addColorStop(.5, `rgba(${o.c},${o.a * .16})`); g.addColorStop(1, `rgba(${o.c},0)`);
      ctx.fillStyle = g; ctx.fillRect(x - r, y - r, r * 2, r * 2);
    });
    // tema vurgu rengi: ince, yavaş süzülen tek ışık
    { const x = (.5 + Math.sin(t * .0018) * .28) * W, y = (.62 + Math.cos(t * .0014) * .12) * H, r = .5 * H;
      const g = ctx.createRadialGradient(x, y, 0, x, y, r); g.addColorStop(0, `rgba(${acc},.16)`); g.addColorStop(1, `rgba(${acc},0)`); ctx.fillStyle = g; ctx.fillRect(x - r, y - r, r * 2, r * 2); }
    // akan ışık şeritleri (aurora)
    for (let i = 0; i < 3; i++) {
      const base = H * (.30 + i * .17), amp = H * (.05 + i * .012), col = i === 1 ? [139, 92, 246] : i === 2 ? [34, 211, 238] : [99, 102, 241];
      const g = ctx.createLinearGradient(0, base - H * .16, 0, base + H * .20);
      g.addColorStop(0, `rgba(${col},0)`); g.addColorStop(.5, `rgba(${col},${.085 - i * .014})`); g.addColorStop(1, `rgba(${col},0)`);
      ctx.fillStyle = g; ctx.beginPath(); ctx.moveTo(0, base + H * .20);
      for (let x = 0; x <= W + 24; x += 24) ctx.lineTo(x, base + Math.sin(x * .0028 + t * .0045 * (1 + i * .35) + i * 2.1) * amp + Math.sin(x * .0075 - t * .003 + i) * amp * .4);
      ctx.lineTo(W, base + H * .20); ctx.closePath(); ctx.fill();
    }
    ctx.globalCompositeOperation = 'source-over';
    // yıldız tozu
    STARS.forEach((s) => {
      const a = .18 + .5 * (.5 + .5 * Math.sin(t * s.f + s.p)), z = s.z * (W > 900 ? 1.5 : 1.1);
      ctx.fillStyle = `rgba(225,235,255,${a})`; ctx.beginPath(); ctx.arc(s.x * W - mx * 8 * s.z, s.y * H - my * 8 * s.z, z * .8, 0, 6.283); ctx.fill();
    });
    // cam küpler (uzaktakiler daha silik)
    CUBES.forEach((c) => {
      c.y -= c.vy; c.x += c.dr; if (c.y < -.12) { c.y = 1.12; c.x = rnd(.04, .96); } if (c.x < -.1 || c.x > 1.1) c.dr *= -1;
      const bob = Math.sin(t * .012 + c.ph) * 6, x = c.x * W - mx * 40 * c.z, y = c.y * H + bob - my * 30 * c.z;
      const edge = Math.min(1, Math.max(0, Math.min(c.y + .12, 1.12 - c.y) * 5));
      cube(x, y, c.s * (H / 900) * (.7 + c.z * .5), TINT[c.hue], (.35 + c.z * .65) * edge);
    });
    // yumuşak vinyet: kenarlar hafif koyulaşsın, içerik öne çıksın
    const v = ctx.createRadialGradient(W / 2, H / 2, H * .35, W / 2, H / 2, Math.max(W, H) * .75);
    v.addColorStop(0, 'rgba(4,6,18,0)'); v.addColorStop(1, 'rgba(4,6,18,.45)'); ctx.fillStyle = v; ctx.fillRect(0, 0, W, H);
  }
  const loop = (now) => { requestAnimationFrame(loop); if (document.hidden || !document.hasFocus() || now - last < 33) return; last = now; draw(); };
  draw();
  if (document.body.classList.contains('mob')) addEventListener('resize', draw);
  else if (!matchMedia('(prefers-reduced-motion: reduce)').matches) requestAnimationFrame(loop);
}
