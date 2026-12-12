# Builds the monster detail card art for the game (Resources/Card/*.png) from the user's mockup
# (ref.png, 1200 x 896): pieces are cut from it so the game looks like the mockup.
import numpy as np
from PIL import Image
from scipy import ndimage
import os
os.makedirs('out', exist_ok=True)
REF = np.array(Image.open('ref.png').convert('RGB'))


def save(arr, name):
    Image.fromarray(arr.astype(np.uint8), 'RGBA' if arr.shape[2] == 4 else 'RGB').save(f'out/card_{name}.png')


def rgba(arr):
    return np.dstack([arr, np.full(arr.shape[:2], 255, np.uint8)])


def crop(x0, y0, x1, y1):
    return REF[y0:y1, x0:x1].copy()


def hstrip(*parts):
    return np.hstack(parts)


# ---------- Arch (portrait frame) with the monster taken out ----------
def arch():
    c = crop(28, 100, 406, 466).astype(float)
    H, W = c.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W]
    cx, cy, rad = 188.5, 175, 119
    opening = ((xx >= 70) & (xx <= 307) & (yy >= cy) & (yy <= 312)) | ((((xx - cx) ** 2 + (yy - cy) ** 2) <= rad ** 2) & (yy < cy))
    dark = np.array([10, 19, 28.]); teal = np.array([22, 78, 80.])
    t = np.clip((yy - 130) / 185.0, 0, 1) ** 1.6 * (0.55 + 0.45 * np.clip(1 - np.abs(xx - cx) / 125.0, 0, 1))
    fill = np.round((dark * (1 - t[..., None]) + teal * t[..., None]) / 4) * 4
    c[opening] = fill[opening]
    c = c.astype(np.uint8)
    r, g, b = [c[..., i].astype(int) for i in range(3)]
    pink = ((r > 110) & (r > g + 50) & (r > b)) | ((r > 80) & (b > 60) & (g < 60) & (r > g + 30))
    pink = ndimage.binary_dilation(pink, iterations=2)
    out = c.copy()
    for y, x in zip(*np.nonzero(pink)):
        shifts = ((0, -50), (0, 50), (0, -90), (0, 90)) if y >= 300 else ((-40, 0), (-60, 0), (-80, 0), (0, -50))
        for dy, dx in shifts:
            Y, X = y + dy, x + dx
            if 0 <= Y < H and 0 <= X < W and not pink[Y, X]:
                out[y, x] = c[Y, X]; break
    save(rgba(out), 'arch')
    return out


arch()


# ---------- Stat bars: frame (left cap + stretchable middle + right cap) and fill ----------
def bars():
    wood = hstrip(crop(681, 218, 706, 252), crop(900, 218, 910, 252), crop(936, 218, 964, 252))
    steel = hstrip(crop(681, 171, 706, 205), crop(900, 171, 910, 205), crop(936, 171, 964, 205))
    green = hstrip(crop(706, 225, 718, 246), crop(852, 225, 867, 246))
    blue = hstrip(crop(706, 179, 718, 199), crop(838, 179, 853, 199))
    for name, arr in (('bar_wood', wood), ('bar_steel', steel), ('fill_green', green), ('fill_blue', blue)):
        save(rgba(arr), name)


# ---------- Buttons: the two ends of each mockup button, text-free ----------
def buttons():
    pieces = {
        'btn_wood':  ((831, 22, 1004, 86), 858, 975),
        'btn_stone': ((1019, 24, 1172, 87), 1060, 1132),
        'btn_gold':  ((56, 702, 382, 771), 140, 300),
        'btn_small': ((57, 788, 143, 849), 88, 113),
        'btn_oct':   ((159, 790, 281, 849), 195, 244),
    }
    for name, ((x0, y0, x1, y1), left_end, right_start) in pieces.items():
        save(rgba(hstrip(crop(x0, y0, left_end, y1), crop(right_start, y0, x1, y1))), name)


# ---------- Skill rows and icons ----------
def skills():
    for name, (y0, y1) in (('row_red', (538, 609)), ('row_gold', (703, 774))):
        row = hstrip(crop(448, y0, 455, y1), crop(1000, y0, 1012, y1), crop(1137, y0, 1149, y1))
        save(rgba(row), name)
    # hue variants for heal (green) and guard / taunt (blue)
    red = np.array(Image.open('out/card_row_red.png').convert('RGB')).astype(float)
    for name, mix in (('row_green', (0.55, 1.15, 0.6)), ('row_blue', (0.55, 0.85, 1.35))):
        v = red.copy()
        lum = v.mean(2, keepdims=True)
        tint = np.clip(lum * np.array(mix) * 1.0 + (v - lum) * 0.15, 0, 255)
        save(rgba(tint), name)
    icons = {'icon_quick': 545, 'icon_strike': 627, 'icon_stat': 710, 'icon_aoe': 793}
    for name, y in icons.items():
        save(rgba(crop(455, y, 511, y + 56)), name)


bars(); buttons(); skills()


# ---------- Panels (CHỈ SỐ / KỸ NĂNG) and the window: border line, copper brackets, corners ----------
def bracket():
    c = crop(420, 830, 470, 880)
    r, g, b = [c[..., i].astype(int) for i in range(3)]
    cop = (r > g + 12) & (r > b + 20) & (r > 60)
    lab, n = ndimage.label(cop)
    sizes = ndimage.sum(cop, lab, range(1, n + 1))
    keep = lab == (int(np.argmax(sizes)) + 1)
    keep = ndimage.binary_fill_holes(ndimage.binary_closing(keep, np.ones((3, 3))))
    out = np.zeros((50, 50, 4), np.uint8)
    out[..., :3] = c; out[..., 3] = keep * 255
    ys, xs = np.nonzero(keep)
    return out[ys.min():ys.max() + 1, xs.min():xs.max() + 1]   # bottom-left orientation


def panel(brackets=True, name='panel'):
    # 9-slice: 48 px corners, line taken from the mockup's panel top edge, copper brackets
    S, B = 112, 48
    bg = REF[300, 700]
    img = np.zeros((S, S, 4), np.uint8); img[..., :3] = bg; img[..., 3] = 255
    prof = REF[100:113, 700]                     # 13 rows: outside .. line .. inside
    n = len(prof)
    for i in range(n):
        img[i, :, :3] = prof[i]                  # top
        img[S - 1 - i, :, :3] = prof[i]          # bottom
        img[:, i, :3] = np.where(np.arange(S)[:, None] < i, img[:, i, :3], prof[i])
        img[:, S - 1 - i, :3] = np.where(np.arange(S)[:, None] < i, img[:, S - 1 - i, :3], prof[i])
    # redo corners so lines meet cleanly
    for i in range(n):
        for j in range(n):
            v = prof[min(i, j)]
            img[i, j, :3] = v; img[i, S - 1 - j, :3] = v; img[S - 1 - i, j, :3] = v; img[S - 1 - i, S - 1 - j, :3] = v
    if not brackets:
        save(img, name)
        return B
    br = bracket()                               # bottom-left
    h, w = br.shape[:2]
    def paste(piece, y, x):
        a = piece[..., 3:4] / 255.0
        img[y:y + piece.shape[0], x:x + piece.shape[1], :3] = (piece[..., :3] * a + img[y:y + piece.shape[0], x:x + piece.shape[1], :3] * (1 - a)).astype(np.uint8)
    paste(br, S - h, 0)
    paste(br[::-1], 0, 0)
    paste(br[:, ::-1], S - h, S - w)
    paste(br[::-1, ::-1], 0, S - w)
    save(img, 'panel')
    return B


def window():
    S = 112
    bg = REF[600, 300]
    img = np.zeros((S, S, 4), np.uint8); img[..., :3] = bg; img[..., 3] = 255
    prof = REF[0:14, 300]                        # window top edge
    n = len(prof)
    for i in range(n):
        for j in range(S):
            for (y, x) in ((i, j), (S - 1 - i, j), (j, i), (j, S - 1 - i)):
                if min(y, S - 1 - y, x, S - 1 - x) == i: img[y, x, :3] = prof[i]
    # corner ornament from the mockup's top-left corner (title glow removed)
    c = crop(0, 0, 40, 40)
    r, g, b = [c[..., k].astype(int) for k in range(3)]
    slate = (np.abs(r - g) < 25) & (b >= r - 5) & (c.mean(2) > 50)
    yy, xx = np.mgrid[0:40, 0:40]
    slate &= (yy < 40 - xx * 0.2) & ((xx < 14) | (yy < 14) | (xx + yy < 46))
    def put(mask, src, flipy, flipx):
        m = mask[::-1 if flipy else 1, ::-1 if flipx else 1]; s = src[::-1 if flipy else 1, ::-1 if flipx else 1]
        y0 = S - 40 if flipy else 0; x0 = S - 40 if flipx else 0
        region = img[y0:y0 + 40, x0:x0 + 40, :3]
        region[m] = s[m]
    for fy in (False, True):
        for fx in (False, True):
            put(slate, c, fy, fx)
    save(img, 'window')


panel(); panel(False, 'frame'); window()


# ---------- Extra skill icons: recoloured blades for magic, drawn glyphs for heal and guard ----------
def hue(arr, shift, sat=1.0):
    im = Image.fromarray(arr[..., :3].astype(np.uint8)).convert('HSV')
    h, s, v = [np.array(c).astype(int) for c in im.split()]
    h = (h + int(shift * 255)) % 256
    s = np.clip(s * sat, 0, 255)
    out = Image.merge('HSV', [Image.fromarray(x.astype(np.uint8)) for x in (h, s, v)]).convert('RGB')
    return rgba(np.array(out))


GLYPHS = {
    'heal': [
        '................',
        '................',
        '......XXXX......',
        '......XhoX......',
        '......XhoX......',
        '..XXXXXhoXXXXX..',
        '..XhhhhhhooooX..',
        '..XooooooooooX..',
        '..XXXXXooXXXXX..',
        '......XooX......',
        '......XooX......',
        '......XooX......',
        '......XXXX......',
        '................',
        '................',
        '................'],
    'guard': [
        '................',
        '..XXXXXXXXXXXX..',
        '..XhhhoooooooX..',
        '..XhoooooooooX..',
        '..XhoooXXoooooX.',
        '..XooooXXooooX..',
        '..XooXXXXXXooX..',
        '..XooXXXXXXooX..',
        '..XooooXXooooX..',
        '...XoooXXoooX...',
        '...XoooooooooX..',
        '....XoooooooX...',
        '.....XoooooX....',
        '......XoooX.....',
        '.......XXX......',
        '................'],
}


def glyph_icon(name, fill, light):
    base = np.array(Image.open('out/card_icon_stat.png').convert('RGBA')).copy()
    inner = base[5:51, 5:51]
    yy = np.linspace(0, 1, 46)[:, None]
    inner[..., :3] = (np.array([44, 34, 30]) * (1 - yy[..., None]) + np.array([24, 18, 16]) * yy[..., None]).astype(np.uint8)[:, :1].repeat(46, 1) if False else \
        (np.array([44, 34, 30])[None, None] * (1 - yy[..., None]) + np.array([24, 18, 16])[None, None] * yy[..., None]).repeat(46, 1).astype(np.uint8)
    ink = np.array([20, 14, 12]); g = GLYPHS[name]
    for y, line in enumerate(g):
        for x, ch in enumerate(line):
            col = {'X': ink, 'o': np.array(fill), 'h': np.array(light)}.get(ch)
            if col is None: continue
            base[4 + y * 3: 7 + y * 3, 4 + x * 3: 7 + x * 3, :3] = col
    save(base, f'icon_{name}')


def extra_icons():
    quick = np.array(Image.open('out/card_icon_quick.png').convert('RGBA'))
    aoe = np.array(Image.open('out/card_icon_aoe.png').convert('RGBA'))
    save(hue(quick, 0.6, 1.1), 'icon_magic')        # blue blade
    save(hue(aoe, 0.78, 1.1), 'icon_magic_aoe')     # violet sweep
    glyph_icon('heal', (70, 200, 90), (190, 255, 190))
    glyph_icon('guard', (90, 150, 220), (200, 230, 255))


extra_icons()
