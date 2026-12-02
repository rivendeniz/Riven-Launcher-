'use strict';
/* Riven arka planı: GPU'da akan sıvı ipek ışıklar + aurora perdeleri + parıldayan yıldızlar + blok Minecraft ufku */
(function startScene() {
  const cv = document.getElementById('scene');
  if (!cv) return;
  const gl = cv.getContext('webgl', { antialias: false, alpha: false, depth: false, powerPreference: 'low-power' });
  if (!gl) return;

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
  vec3 sky=mix(B1,G*.10+vec3(.035,.04,.10),.7);
  vec3 col=mix(B2,sky,smoothstep(-.1,1.,uv.y+.12*sin(uv.x*2.+t)));
  vec2 q=vec2(fbm(p*1.3+vec2(0,t)),fbm(p*1.3+vec2(5.2,1.3)-t*.8));
  vec2 r=vec2(fbm(p*1.5+2.2*q+vec2(1.7,9.2)+t*.9),fbm(p*1.5+2.2*q+vec2(8.3,2.8)-t*.7));
  float f=fbm(p*1.1+2.4*r);
  vec3 ind=vec3(.39,.40,.95),vio=vec3(.58,.36,.97),pnk=vec3(.93,.30,.62);
  vec3 silk=mix(ind,vio,clamp(r.x*1.4-.2,0.,1.));
  silk=mix(silk,G,clamp(q.y*q.y*1.8,0.,1.));
  silk=mix(silk,pnk,clamp((r.y-.55)*2.2,0.,.55));
  float glow=smoothstep(.30,.80,f)*smoothstep(0.,.45,uv.y);
  col+=silk*glow*glow*.42;
  float ridge=1.-abs(fract(f*3.2+t*.3)*2.-1.);col+=mix(G,vec3(1),.35)*pow(ridge,14.)*glow*.10;
  for(int i=0;i<2;i++){float fi=float(i);
    float y=-.02+fi*.10+.07*sin(p.x*1.6+t*2.2+fi*2.4)+.10*(fbm(vec2(p.x*1.4+fi*7.,t*1.2))-.5);
    float d=p.y-y;float band=d>0.?exp(-d*3.2):exp(-d*d*260.);
    float sh=.35+.65*pow(n(vec2(p.x*18.+fi*31.,t*5.)),1.5);
    vec3 cc=mix(mix(G,G2,fi*.5),vec3(.62,.36,.98),clamp(d*1.6+.1,0.,.85));
    col+=cc*band*sh*(.34-fi*.12);}
  vec2 sp=uv*vec2(as,1.)*70.+M*1.5;vec2 si=floor(sp);float sr=h(si);
  if(sr>.965){vec2 so=fract(sp)-.5-(vec2(h(si+3.1),h(si+7.7))-.5)*.6;
    float tw=.45+.55*sin(T*(.6+sr*2.)+sr*60.);col+=vec3(.86,.9,1.)*smoothstep(.09,0.,length(so))*tw*.75;}
  col+=mix(G,G2,.4)*exp(-abs(uv.y-.30)*7.)*.20;
  for(int k=0;k<2;k++){float fk=float(k);
    float bw=mix(.030,.044,fk);
    float x=uv.x*as+T*mix(.004,.009,fk)+M.x*mix(.015,.04,fk);
    float c=floor(x/bw);
    float hh=n(vec2(c*.21,fk*9.))*.55+n(vec2(c*.06,fk*3.7))*.45;
    hh=floor(hh*7.)/7.;
    float top=mix(.085,.02,fk)+hh*mix(.17,.12,fk)+M.y*mix(.01,.025,fk);
    float d=top-uv.y;
    if(d>0.){
      vec3 hill=mix(B2*.55,mix(B2,G*.22,.45),1.-fk);
      hill+=G*exp(-d*mix(55.,70.,fk))*mix(.30,.22,fk);
      float edge=step(d,mix(.0035,.0045,fk));col=mix(col,hill,.94);col+=mix(G,vec3(1),.3)*edge*mix(.22,.16,fk);
      float gx=fract(x/bw),gy=fract(uv.y/bw);col*=1.-.07*step(.92,max(gx,gy));
    }}
  { vec2 fp=uv*vec2(as,1.)*vec2(7.,4.)-vec2(0.,T*.06);vec2 fi=floor(fp);float fr=h(fi+11.);
    if(fr>.78){vec2 fo=fract(fp)-.5-vec2(sin(T*.7+fr*40.)*.25,cos(T*.5+fr*25.)*.2);
      float fl=smoothstep(.12,0.,length(fo*vec2(1.,1.75)))*(.5+.5*sin(T*2.+fr*90.));
      col+=G2*fl*.55*smoothstep(.75,.15,uv.y);} }
  col*=1.-.55*smoothstep(.45,1.25,length((uv-.5)*vec2(as*.85,1.2)));
  col+=(h(gl_FragCoord.xy+fract(T)*91.)-.5)*.022;
  gl_FragColor=vec4(col,1.);
}`;

  const sh = (type, src) => {
    const s = gl.createShader(type);
    gl.shaderSource(s, src);
    gl.compileShader(s);
    return gl.getShaderParameter(s, gl.COMPILE_STATUS) ? s : null;
  };
  const vs = sh(gl.VERTEX_SHADER, VS);
  const fs = sh(gl.FRAGMENT_SHADER, FS);
  if (!vs || !fs) return;

  const pr = gl.createProgram();
  gl.attachShader(pr, vs);
  gl.attachShader(pr, fs);
  gl.linkProgram(pr);
  if (!gl.getProgramParameter(pr, gl.LINK_STATUS)) return;
  gl.useProgram(pr);

  gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
  gl.enableVertexAttribArray(0);
  gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);

  const U = {};
  ['R', 'T', 'M', 'G', 'G2', 'B1', 'B2'].forEach((k) => { U[k] = gl.getUniformLocation(pr, k); });

  const SCALE = 0.6;
  const size = () => {
    cv.width = Math.max(2, (innerWidth * SCALE) | 0);
    cv.height = Math.max(2, (innerHeight * SCALE) | 0);
    gl.viewport(0, 0, cv.width, cv.height);
  };
  size();
  addEventListener('resize', size);

  const css = (k, d) => {
    const v = getComputedStyle(document.documentElement).getPropertyValue(k).trim();
    if (!v) return d;
    if (v[0] === '#') {
      const x = v.length === 4 ? v.slice(1).split('').map((c) => c + c).join('') : v.slice(1, 7);
      return [0, 2, 4].map((i) => parseInt(x.substr(i, 2), 16) / 255);
    }
    const a = v.split(',').map(Number);
    return a.length === 3 && !a.some(isNaN) ? a.map((c) => c / 255) : d;
  };

  const want = {};
  const cur = {};
  const readTheme = () => {
    want.G = css('--glow', [0.89, 0.22, 0.31]);
    want.G2 = css('--glow2', [1.0, 0.80, 0.38]);
    want.B1 = css('--bg1', [0.04, 0.09, 0.19]);
    want.B2 = css('--bg2', [0.02, 0.05, 0.11]);
  };
  readTheme();
  Object.keys(want).forEach((k) => { cur[k] = want[k].slice(); });
  window.rivenSyncShaderTheme = readTheme;

  let mx = 0, my = 0, tmx = 0, tmy = 0, last = 0;
  const t0 = performance.now();
  addEventListener('pointermove', (e) => {
    tmx = e.clientX / innerWidth - 0.5;
    tmy = 0.5 - e.clientY / innerHeight;
  }, { passive: true });

  const draw = (now) => {
    mx += (tmx - mx) * 0.05;
    my += (tmy - my) * 0.05;
    for (const k in want) {
      for (let i = 0; i < 3; i++) cur[k][i] += (want[k][i] - cur[k][i]) * 0.08;
    }
    gl.uniform2f(U.R, cv.width, cv.height);
    gl.uniform1f(U.T, (now - t0) / 1000);
    gl.uniform2f(U.M, mx, my);
    for (const k in cur) gl.uniform3fv(U[k], cur[k]);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
  };

  const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches;
  if (reduce) {
    draw(performance.now() + 4e4);
    addEventListener('resize', () => draw(performance.now() + 4e4));
    return;
  }

  const loop = (now) => {
    requestAnimationFrame(loop);
    if (document.hidden) return;
    const gap = document.hasFocus() ? 14 : 80;
    if (now - last < gap) return;
    last = now;
    draw(now);
  };
  requestAnimationFrame(loop);
  cv.addEventListener('webglcontextlost', (e) => { e.preventDefault(); }, false);
})();
