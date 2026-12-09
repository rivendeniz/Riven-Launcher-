#!/usr/bin/env python3
"""Riven Yılbaşı logo varyantlarını üretir: web/logo.svg + süs -> web/ny-logo-<ad>.svg
Kullanım: python3 tools/gen_ny_logos.py   (RivenNative klasöründen)"""
import re, pathlib, math

WEB = pathlib.Path(__file__).resolve().parent.parent / 'web'
src = (WEB / 'logo.svg').read_text(encoding='utf-8')
VB = '-110 -210 1244 1244'
head = src.replace('viewBox="0 0 1024 1024" width="1024" height="1024"', f'viewBox="{VB}" width="1024" height="1024"', 1)
assert VB in head


def spark(cx, cy, r, fill='#fff1c2', op=1):
    return (f'<path d="M{cx} {cy-r} Q{cx} {cy} {cx+r} {cy} Q{cx} {cy} {cx} {cy+r} Q{cx} {cy} {cx-r} {cy} Q{cx} {cy} {cx} {cy-r}Z" '
            f'fill="{fill}" opacity="{op}"/>')


SPARKS = spark(930, 150, 46) + spark(990, 250, 24, '#ffd166') + spark(70, 900, 34) + spark(150, 960, 18, '#ffd166')

HAT = """<g transform="translate(8 -108) rotate(-17 220 180) scale(6.9)">
<path d='M7 41C9 19 25 5 45 9c9 2 14 10 13 20l-2 12z' fill='#e11d48'/>
<path d='M7 41C9 19 25 5 45 9c-9 4-17 14-19 32z' fill='#fb4a68' opacity='.55'/>
<path d='M45 9c9 2 14 10 13 20l-2 12-8 0c3-9 2-22-3-32z' fill='#a50e2c' opacity='.6'/>
<rect x='3' y='37' width='58' height='13' rx='6.5' fill='#fff'/><rect x='3' y='44' width='58' height='6' rx='3' fill='#dfe8f5'/>
<circle cx='52' cy='11' r='7' fill='#fff'/><circle cx='50' cy='9' r='2.4' fill='#f4f8ff'/></g>"""

DRIFT = ('<g clip-path="url(#sq)"><path d="M0 30H1024V92C985 122 945 88 905 112C852 144 800 96 742 120C690 138 650 98 600 122'
         'C540 146 500 102 440 126C390 144 340 102 290 126C230 152 180 106 120 122C80 132 40 104 0 92Z" fill="#fff"/>'
         '<path d="M0 78C40 90 80 118 120 108C180 92 230 138 290 112C340 90 390 130 440 112C500 90 540 130 600 108C650 86 690 124 742 106'
         'C800 82 852 130 905 98C945 76 985 108 1024 78V92C985 122 945 88 905 112C852 144 800 96 742 120C690 138 650 98 600 122'
         'C540 146 500 102 440 126C390 144 340 102 290 126C230 152 180 106 120 122C80 132 40 104 0 92Z" fill="#cfe0f5" opacity=".8"/></g>')

BOW = """<g>
<path d="M470 40h84v190h-84z" fill="#d91f45"/><path d="M470 40h14v190h-14z" fill="#ff6b81" opacity=".55"/><path d="M540 40h14v190h-14z" fill="#8c0c26" opacity=".5"/>
<path d="M512 62C420 -70 290 -40 330 70C360 150 470 120 512 62Z" fill="#e11d48"/><path d="M512 62C604 -70 734 -40 694 70C664 150 554 120 512 62Z" fill="#e11d48"/>
<path d="M512 62C440 -40 350 -20 372 50C390 100 470 96 512 62Z" fill="#ff6b81" opacity=".5"/><path d="M512 62C584 -40 674 -20 652 50C634 100 554 96 512 62Z" fill="#ff6b81" opacity=".5"/>
<path d="M330 70C290 -40 420 -70 512 62" fill="none" stroke="#ffd166" stroke-width="8" stroke-linecap="round"/><path d="M694 70C734 -40 604 -70 512 62" fill="none" stroke="#ffd166" stroke-width="8" stroke-linecap="round"/>
<path d="M486 90L420 240L470 214L492 266L524 110Z" fill="#c2123a"/><path d="M538 90L604 240L554 214L532 266L500 110Z" fill="#a50e2c"/>
<rect x="476" y="30" width="72" height="62" rx="22" fill="#b01030"/><rect x="484" y="36" width="30" height="20" rx="10" fill="#fb4a68" opacity=".7"/></g>"""

SNOWMAN = """<g transform="translate(775 548)">
<ellipse cx="112" cy="418" rx="118" ry="16" fill="#02040f" opacity=".35"/>
<circle cx="112" cy="316" r="106" fill="#f4f8ff"/><circle cx="112" cy="316" r="106" fill="none" stroke="#bcd0ea" stroke-width="6"/><path d="M40 340a106 106 0 0 0 150 40a106 106 0 0 1-150-40z" fill="#c9daf0"/>
<circle cx="112" cy="178" r="82" fill="#f8fbff"/><circle cx="112" cy="178" r="82" fill="none" stroke="#bcd0ea" stroke-width="6"/>
<circle cx="112" cy="62" r="62" fill="#fff"/><circle cx="112" cy="62" r="62" fill="none" stroke="#bcd0ea" stroke-width="6"/>
<path d="M44 126Q112 160 180 126l-8 40Q112 190 52 166Z" fill="#e11d48"/><path d="M150 150l22 70-26 6-12-60z" fill="#c2123a"/>
<circle cx="90" cy="52" r="8" fill="#16213a"/><circle cx="134" cy="52" r="8" fill="#16213a"/><circle cx="87" cy="49" r="2.6" fill="#fff"/><circle cx="131" cy="49" r="2.6" fill="#fff"/>
<path d="M106 72L190 90L108 100Z" fill="#ff8a1f"/><path d="M106 72L190 90L150 84Z" fill="#ffb15c"/>
<g fill="#16213a"><circle cx="112" cy="208" r="8"/><circle cx="112" cy="250" r="8"/><circle cx="112" cy="300" r="8"/></g>
<path d="M30 190L-26 150M-26 150l-4-30M-26 150l-28 4" stroke="#6b3f1d" stroke-width="9" stroke-linecap="round" fill="none"/><path d="M194 190L250 150M250 150l4-30M250 150l28 4" stroke="#6b3f1d" stroke-width="9" stroke-linecap="round" fill="none"/>
<path d="M62 20C64 -24 96 -52 134 -44c22 4 32 22 30 44l-2 18z" fill="#e11d48"/><rect x="52" y="14" width="120" height="26" rx="13" fill="#fff"/><circle cx="154" cy="-40" r="16" fill="#fff"/>
</g>"""


def tree():
    t = '<g transform="translate(790 610)">'
    t += '<ellipse cx="110" cy="338" rx="110" ry="14" fill="#02040f" opacity=".35"/><rect x="94" y="296" width="32" height="44" rx="4" fill="#6b3f1d"/>'
    t += '<polygon points="4,304 216,304 110,150" fill="#0f7a4f"/><polygon points="24,222 196,222 110,84" fill="#139a5f"/><polygon points="48,148 172,148 110,16" fill="#1bb872"/>'
    t += '<path d="M110 150L64 210Q110 196 156 210Z" fill="#fff" opacity=".9"/><path d="M110 84L58 150Q110 134 162 150Z" fill="#fff" opacity=".9"/><path d="M110 16L74 62Q110 52 146 62Z" fill="#fff" opacity=".9"/>'
    for (x, y, c) in [(60, 262, '#ff4d6a'), (150, 276, '#ffd166'), (110, 232, '#7dd3fc'), (84, 178, '#ffd166'), (140, 190, '#ff4d6a'), (112, 118, '#7dd3fc')]:
        t += f'<circle cx="{x}" cy="{y}" r="11" fill="{c}"/><circle cx="{x-3}" cy="{y-3}" r="3.4" fill="#fff" opacity=".7"/>'
    star = ''.join(f'{"M" if i == 0 else "L"}{110 + (22 if i % 2 == 0 else 9) * math.sin(i * math.pi / 5):.1f} {-8 - (22 if i % 2 == 0 else 9) * math.cos(i * math.pi / 5):.1f}' for i in range(10)) + 'Z'
    t += f'<path d="{star}" fill="#ffd166" stroke="#fff1c2" stroke-width="3"/></g>'
    return t


def starlights():
    s = ''
    star = ''.join(f'{"M" if i == 0 else "L"}{884 + (82 if i % 2 == 0 else 34) * math.sin(i * math.pi / 5):.1f} {120 - (82 if i % 2 == 0 else 34) * math.cos(i * math.pi / 5):.1f}' for i in range(10)) + 'Z'
    s += '<defs><radialGradient id="stG"><stop offset="0" stop-color="#ffd166" stop-opacity=".75"/><stop offset="1" stop-color="#ffd166" stop-opacity="0"/></radialGradient></defs><circle cx="884" cy="120" r="150" fill="url(#stG)"/>'
    s += f'<path d="{star}" fill="#ffd166" stroke="#fff1c2" stroke-width="8" stroke-linejoin="round" transform="rotate(14 884 120)"/>'
    s += '<path d="M884 62l16 40" stroke="#fff" stroke-width="6" stroke-linecap="round" opacity=".6"/>'
    s += '<path d="M70 880Q300 1030 512 950T954 880" fill="none" stroke="#0a1224" stroke-width="7" stroke-linecap="round"/>'
    cols = ['#ff4d6a', '#ffd166', '#5eead4', '#7dd3fc', '#fda4af', '#a7f3d0']
    for i in range(1, 8):
        t = i / 8
        x = (1 - t) ** 2 * 70 + 2 * (1 - t) * t * 300 + t * t * 512 if t < .5 else None
    pts = [(120, 925), (210, 968), (310, 985), (410, 972), (512, 950), (614, 945), (714, 954), (814, 936), (900, 908)]
    for i, (x, y) in enumerate(pts):
        c = cols[i % len(cols)]
        s += f'<rect x="{x-9}" y="{y-6}" width="18" height="14" rx="4" fill="#1a2336"/><ellipse cx="{x}" cy="{y+22}" rx="15" ry="22" fill="{c}"/><ellipse cx="{x-5}" cy="{y+14}" rx="4" ry="8" fill="#fff" opacity=".6"/>'
    s += spark(80, 200, 40) + spark(1000, 520, 26, '#ffd166')
    return s


VARIANTS = {
    'hat': HAT + SPARKS,
    'gift': BOW + SPARKS,
    'snowman': DRIFT + SNOWMAN + spark(100, 910, 30) + spark(980, 160, 36),
    'tree': DRIFT + tree() + spark(90, 900, 32) + spark(990, 190, 34, '#ffd166'),
    'star': starlights(),
}
for k, deco in VARIANTS.items():
    out = head.replace('</svg>', f'<g id="ny-deco">{deco}</g>\n</svg>')
    (WEB / f'ny-logo-{k}.svg').write_text(out, encoding='utf-8')
    print('yazıldı: ny-logo-%s.svg (%d KB)' % (k, len(out) // 1024))
