# Adds Vietnamese letters to PixelPurl by composing pixel bitmaps: base letter + pixel diacritics.
import unicodedata, math
from fontTools.ttLib import TTFont
from fontTools.pens.pointInsidePen import PointInsidePen
from fontTools.pens.ttGlyphPen import TTGlyphPen

U = 64
SRC, DST = 'PixelPurl.ttf', 'PixelPurl-VN.ttf'
f = TTFont(SRC); gs = f.getGlyphSet(); cmap = f.getBestCmap(); hmtx = f['hmtx']

def bitmap(ch):
    name = cmap[ord(ch)]; g = gs[name]; adv = hmtx[name][0] // U
    pts = set()
    for y in range(-4, 14):
        for x in range(-2, adv + 2):
            pen = PointInsidePen(gs, ((x + 0.5) * U, (y + 0.5) * U)); g.draw(pen)
            if pen.getResult(): pts.add((x, y))
    return pts, adv

MARKS = {
    '́': ['.##', '##.'],          # acute (sắc)
    '̀': ['##.', '.##'],          # grave (huyền)
    '̉': ['##.', '..#', '.#.'],   # hook (hỏi)
    '̃': ['.##.#', '#.##.'],      # tilde (ngã)
    '̂': ['.###.', '##.##'],      # circumflex
    '̆': ['#...#', '.###.'],      # breve
}
DOT = ['##', '##']                     # dot below (nặng)

def stamp(pts, art, left, bottom):
    h = len(art)
    for r, row in enumerate(art):
        for c, ch in enumerate(row):
            if ch == '#': pts.add((left + c, bottom + h - 1 - r))

def compose(target):
    if target in 'đĐ':
        pts, adv = bitmap('d' if target == 'đ' else 'D')
        pts = set(pts)
        if target == 'đ':
            for x in range(3, 7): pts.add((x, 7))
            adv = max(adv, 7)
        else:
            for x in range(0, 4): pts.add((x, 4))
        return pts, adv
    nfd = unicodedata.normalize('NFD', target)
    base, marks = nfd[0], nfd[1:]
    upper = base.isupper()
    pts, adv = bitmap(base)
    pts = set(pts)
    if base == 'i' and any(m in MARKS for m in marks):
        pts = {p for p in pts if p[1] < 6}            # dotless i under a tone mark
    xs = [x for x, _ in pts]
    center = (min(xs) + max(xs) + 1) / 2
    def left(w): return int(math.floor(center - w / 2 + 0.5))
    bottom = 10 if upper else 7
    for m in marks:                                    # NFD order: horn/breve/circumflex/dot first, tone last
        if m == '̛':                              # horn on the top right
            r = max(xs); t = max(y for _, y in pts)
            pts |= {(r, t + 1), (r + 1, t + 1), (r + 1, t)}
            adv += 1
        elif m == '̣':
            low = min(y for _, y in pts)
            stamp(pts, DOT, left(2), (low - 2) if low < 0 else -3)
        else:
            art = MARKS[m]
            stamp(pts, art, left(len(art[0])), bottom)
            bottom += len(art)                         # a tone sits right on top of ^ or ˘
    return pts, adv

def glyph_from(pts):
    pen = TTGlyphPen(None)
    rows = {}
    for x, y in pts: rows.setdefault(y, []).append(x)
    for y, xs in sorted(rows.items()):
        xs.sort(); start = prev = xs[0]
        for x in xs[1:] + [None]:
            if x is not None and x == prev + 1: prev = x; continue
            x0, x1, y0, y1 = start * U, (prev + 1) * U, y * U, (y + 1) * U
            pen.moveTo((x0, y0)); pen.lineTo((x0, y1)); pen.lineTo((x1, y1)); pen.lineTo((x1, y0)); pen.closePath()
            if x is not None: start = prev = x
    return pen.glyph()

vowels = 'aăâeêioôơuưy'
tones = ['', '́', '̀', '̉', '̃', '̣']
chars = set('đĐ')
for v in vowels + vowels.upper():
    for t in tones:
        c = unicodedata.normalize('NFC', v + t)
        if len(c) == 1: chars.add(c)
chars = sorted(c for c in chars if ord(c) not in cmap)

order = list(f.getGlyphOrder())
glyf = f['glyf']
for c in chars:
    name = 'uni%04X' % ord(c)
    pts, adv = compose(c)
    glyf[name] = glyph_from(pts)
    xs = [x for x, _ in pts]
    hmtx[name] = (adv * U, min(xs) * U)
    if name not in order: order.append(name)
    for t in f['cmap'].tables:
        if t.isUnicode(): t.cmap[ord(c)] = name
f.setGlyphOrder(order)
for rec in f['name'].names:
    if rec.nameID in (1, 3, 4, 6):
        s = rec.toUnicode()
        rec.string = s.replace('PixelPurl', 'PixelPurl VN' if rec.nameID != 6 else 'PixelPurlVN')
f.save(DST)
print('added', len(chars), 'glyphs')
