# Dungeon map pieces cut from the mockup ref.png, scaled like the screen (x 1920/1376):
#   dungeon_disk.png    empty stone medallion (no icon)
#   dungeon_glow.png    soft light under a medallion (white: tinted in game)
#   dungeon_i_*.png     node icons: battle, elite, rest, treasure, boss
#   dungeon_chain.png   one repeat of the chain (vertical, tiles)
#   dungeon_path.png    one repeat of the lit sand path (vertical, tiles)
#   dungeon_orb.png     the entrance
import numpy as np, cv2
from PIL import Image

S = 1920 / 1376
a = np.array(Image.open('ref.png').convert('RGB'))

def scaled(rgba, size=None):
    im = Image.fromarray(rgba, 'RGBA')
    if size is None:
        size = (round(im.width * S), round(im.height * S))
    # scale colour premultiplied, so transparent edges don't go dark
    arr = np.array(im).astype(float)
    pm = arr.copy(); pm[..., :3] *= arr[..., 3:4] / 255
    big = np.array(Image.fromarray(np.clip(pm, 0, 255).astype(np.uint8), 'RGBA').resize(size, Image.LANCZOS)).astype(float)
    al = np.maximum(big[..., 3:4], 1)
    big[..., :3] = np.where(big[..., 3:4] > 0, big[..., :3] * 255 / al, 0)
    return Image.fromarray(np.clip(big, 0, 255).astype(np.uint8), 'RGBA')

def is_paper(rgb):
    rgb = rgb.astype(int)
    return (rgb[..., 0] - rgb[..., 2] > 42) & (rgb[..., 0] > 95) & (rgb[..., 0] - rgb[..., 1] < 70)

# ---- medallion: node at (856.5, 450.5) r 37.5, its side 4 px lower ----
cx, cy, R = 856.5, 450.5, 37.8
x0, y0 = 812, 405
crop = a[y0:y0 + 96, x0:x0 + 90].copy()
yy, xx = np.mgrid[0:96, 0:90]
d1 = np.hypot(xx + x0 - cx, yy + y0 - cy)
d2 = np.hypot(xx + x0 - cx, yy + y0 - cy - 4)
alpha = np.clip(R + 0.5 - np.minimum(d1, d2), 0, 1)
# empty face: the icon (brown pixels and their outline) painted over from around it
face = d1 < 30
icon = face & (crop[..., 0].astype(int) > crop[..., 1].astype(int) - 12) & (crop[..., 0] > 55)
icon = cv2.dilate(icon.astype(np.uint8), np.ones((5, 5), np.uint8)) & face.astype(np.uint8)
clean = cv2.inpaint(crop, icon * 255, 5, cv2.INPAINT_TELEA)
disk = np.dstack([clean, (alpha * 255).astype(np.uint8)])
ys, xs = np.nonzero(alpha > 0)
disk = disk[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
scaled(disk).save('dungeon_disk.png')
dh, dw = disk.shape[:2]

# ---- glow: the medallion's shape, wider and blurred ----
G = 64
gl = np.zeros((dh + 2 * G, dw + 2 * G), np.float32)
gl[G:G + dh, G:G + dw] = disk[..., 3] / 255.0
gl = cv2.dilate(gl, np.ones((9, 9), np.uint8))
gl = cv2.GaussianBlur(gl, (0, 0), 9)
gl = np.clip(gl / gl.max() * 1.15, 0, 1)
glow = np.dstack([np.full(gl.shape + (3,), 255, np.uint8), (gl * 255).astype(np.uint8)])
scaled(glow).save('dungeon_glow.png')

# ---- icons, from the faces of the mockup's nodes ----
def cut_icon(ncx, ncy, name, r=31, bright=False):
    bx0, by0 = int(ncx - r), int(ncy - r - 2)
    reg = a[by0:by0 + 2 * r, bx0:bx0 + 2 * r].astype(int)
    yy, xx = np.mgrid[0:2 * r, 0:2 * r]
    inside = np.hypot(xx - r, yy - r + 2) < r - 1
    ring = inside & (np.hypot(xx - r, yy - r + 2) > r - 7)
    base = np.median(reg[ring], 0)
    dist = np.abs(reg - base).max(2)
    m = inside & (dist > (60 if bright else 42))
    m = cv2.morphologyEx(m.astype(np.uint8), cv2.MORPH_OPEN, np.ones((2, 2), np.uint8)) > 0
    # the dark outline around the icon
    near = cv2.dilate(m.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    outline = near & inside & (reg.sum(2) < 120)
    m = m | outline
    m = cv2.morphologyEx(m.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8)) > 0
    n, lab, st, _ = cv2.connectedComponentsWithStats(m.astype(np.uint8))
    keep = np.zeros_like(m)
    for i in range(1, n):
        if st[i, 4] >= 25: keep |= lab == i
    # fill holes (light parts of the icon close to the face colour)
    flood = np.pad(keep.astype(np.uint8), 1)
    cv2.floodFill(flood, None, (0, 0), 2)
    keep = keep | (flood[1:-1, 1:-1] == 0)
    rgba = np.dstack([reg.astype(np.uint8), (keep * 255).astype(np.uint8)])
    ys, xs = np.nonzero(keep)
    rgba = rgba[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    scaled(rgba).save(f'dungeon_i_{name}.png')
    return rgba

sword = cut_icon(856.5, 452, 'battle')
cut_icon(608, 287, 'rest', bright=True)
cut_icon(527, 452, 'treasure')
cut_icon(857, 119, 'boss')
# elite: two swords crossed
h, w = sword.shape[:2]
both = np.zeros((h, w + 6, 4), np.uint8)
both[:, 6:] = sword
mir = sword[:, ::-1]
sel = mir[..., 3] > 0
both[:, :w][sel] = mir[sel]
scaled(both).save('dungeon_i_elite.png')

# ---- chain: one repeat (28 px) of the straight chain under the treasure node ----
t = a[518:546, 514:541]
al = (~is_paper(t)).astype(np.uint8) * 255
scaled(np.dstack([t, al]), (round(27 * S), round(28 * S))).save('dungeon_chain.png')

# ---- entrance orb ----
o = a[682:730, 668:716]
yy, xx = np.mgrid[0:48, 0:48]
inside = np.hypot(xx - 24, yy - 23.5) < 23.5
al = (inside & ~is_paper(o)).astype(np.uint8) * 255
al[40:] = 0                                   # below: the frame, not the orb
scaled(np.dstack([o, al])).save('dungeon_orb.png')

# ---- lit sand path: 40 x 64 vertical repeat, drawn ----
W, H = 44, 64
rng = np.random.default_rng(5)
yy, xx = np.mgrid[0:H, 0:W].astype(float)
wob = 2.2 * np.sin(yy / H * 2 * np.pi) + 1.2 * np.sin(yy / H * 6 * np.pi + 1)
dx = np.abs(xx - W / 2 + wob)
half = 9
img = np.zeros((H, W, 4), float)
sand = np.array([176, 118, 66])
grain = rng.normal(0, 7, (H // 2, W // 2))
grain = np.kron(grain, np.ones((2, 2)))
core = dx < half
img[core, :3] = sand + grain[core, None] * np.array([1, 0.8, 0.6])
img[core, 3] = 255
edge = (dx >= half) & (dx < half + 3)
img[edge, :3] = (255, 214, 120); img[edge, 3] = 255
outer = dx >= half + 3
fall = np.clip(1 - (dx - half - 3) / 9, 0, 1) ** 1.6
img[outer, :3] = (255, 170, 70); img[outer, 3] = fall[outer] * 170
Image.fromarray(img.astype(np.uint8), 'RGBA').save('dungeon_path.png')
print('sprites ok')
