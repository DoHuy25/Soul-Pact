# Dungeon map screen art, cut from the mockup ref.png (1376 x 768, Gemini), shown at 1920 x 1072.
# Run in this folder:  python3 build_bg.py   (needs mask.py's content_mask.png: python3 mask.py first)
# Output (to copy into Assets/Resources/Castle):
#   dungeon_bg.png   the whole screen: cave, empty parchment in its frame, empty party cards,
#                    legend, a taller relic panel without text, the floor medallion without "1/9"
import numpy as np, cv2
from PIL import Image

S = 1920 / 1376
rng = np.random.default_rng(3)
a = np.array(Image.open('ref.png').convert('RGB'))
m = np.array(Image.open('content_mask.png'))
m[722:] = 0                                   # never touch the frame under the paper

def lerp_fill(img, boxes, noise=2.0):
    img = img.astype(float)
    for x0, y0, x1, y1 in boxes:
        left = img[y0:y1, x0 - 2:x0].mean(1)
        right = img[y0:y1, x1:x1 + 2].mean(1)
        t = np.linspace(0, 1, x1 - x0)[None, :, None]
        block = left[:, None, :] * (1 - t) + right[:, None, :] * t
        block += rng.normal(0, noise, block.shape[:2])[..., None]
        img[y0:y1, x0:x1] = block
    return np.clip(img, 0, 255).astype(np.uint8)

# ---- 1. the parchment without nodes, chains, paths and glows ----
x0, y0, x1, y1 = 300, 0, 1050, 740
sub = a[y0:y1, x0:x1].copy()
ms = m[y0:y1, x0:x1]
filled = np.zeros_like(sub)
cv2.xphoto.inpaint(sub, (ms == 0).astype(np.uint8), filled, cv2.xphoto.INPAINT_FSR_FAST)
# the fill is smooth: give it the paper's 3-px pixel look and grain
f = filled.astype(float)
small = cv2.resize(f, (f.shape[1] // 3, f.shape[0] // 3), interpolation=cv2.INTER_AREA)
small += rng.normal(0, 2.5, small.shape[:2])[..., None]
specks = rng.random(small.shape[:2]) < 0.012
small[specks] *= 0.86
pix = cv2.resize(small, (f.shape[1] // 3 * 3, f.shape[0] // 3 * 3), interpolation=cv2.INTER_NEAREST)
f[:pix.shape[0], :pix.shape[1]] = pix
w = cv2.GaussianBlur((ms > 0).astype(float), (9, 9), 0)[..., None]
sub = (sub * (1 - w) + f * w).astype(np.uint8)
a[y0:y1, x0:x1] = sub
# the entrance glow on the frame under the paper: frame copied from further left
a[722:762, 640:745] = a[722:762, 540:645]
# leftovers at the paper's torn top and bottom edges (chain ends, the orb's light): teal pixels
fix = np.zeros(a.shape[:2], np.uint8)
for bx0, by0, bx1, by1 in ((470, 8, 910, 40), (650, 690, 735, 722)):
    reg = a[by0:by1, bx0:bx1].astype(int)
    fix[by0:by1, bx0:bx1] = ((reg[..., 2] > reg[..., 0] - 5) & (reg[..., 1] > 40)).astype(np.uint8) * 255
fix = cv2.dilate(fix, np.ones((5, 5), np.uint8))
a[:] = cv2.inpaint(a, fix, 5, cv2.INPAINT_TELEA)

# ---- 2. party cards: empty portrait, empty bars ----
for k in range(3):
    dy = 155 * k
    px0, py0, px1, py1 = 70, 46 + dy, 164, 130 + dy
    reg = a[py0:py1, px0:px1].astype(float)
    hsv = cv2.cvtColor(a[py0:py1, px0:px1], cv2.COLOR_RGB2HSV).astype(int)
    bgpix = (hsv[..., 0] >= 75) & (hsv[..., 0] <= 105) & (hsv[..., 2] < 140)
    yy, xx = np.mgrid[0:py1 - py0, 0:px1 - px0]
    cx, cy = (px1 - px0) / 2, (py1 - py0) / 2
    r = np.sqrt(((xx - cx) / cx) ** 2 + ((yy - cy) / cy) ** 2)
    bins = np.clip((r * 6).astype(int), 0, 8)
    prof = np.zeros((9, 3))
    for b in range(9):
        sel = bgpix & (bins == b) & ((np.abs(xx - cx) > 26) | (np.abs(yy - cy) > 36))   # away from the monster
        prof[b] = np.median(reg[sel], 0) if sel.sum() > 20 else np.nan
    ok = [b for b in range(9) if not np.isnan(prof[b]).any()]
    for b in range(9):                        # missing bins: the nearest measured one
        if b not in ok:
            prof[b] = prof[min(ok, key=lambda c: (abs(c - b), -c))]
    rr = np.clip(r * 6, 0, 8)
    lo = np.floor(rr).astype(int); hi = np.minimum(lo + 1, 8); t = (rr - lo)[..., None]
    grad = prof[lo] * (1 - t) + prof[hi] * t + rng.normal(0, 1.5, reg.shape[:2])[..., None]
    a[py0 + 2:py1 - 2, px0 + 2:px1 - 2] = np.clip(grad[2:-2, 2:-2], 0, 255).astype(np.uint8)
    empty = np.median(a[160 + dy:167 + dy, 130:156].reshape(-1, 3), 0)     # unfilled part of the EXP bar
    for by0, by1 in ((142 + dy, 150 + dy), (159 + dy, 168 + dy)):
        a[by0:by1, 73:159] = empty

# ---- 3. floor medallion: no "1/9" ----
a[:] = lerp_fill(a, [(94, 671, 127, 692)], 1.5)

# ---- 4. relic panel: no text, taller ----
a[:] = lerp_fill(a, [(1118, 421, 1272, 448)], 1.0)
EXT = 100
c0, c1 = 1064, 1337
col = a[:, c0:c1].copy()
new = col.copy()
new[445:445 + EXT] = np.tile(col[430:445], (EXT // 15 + 1, 1, 1))[:EXT]
new[445 + EXT:472 + EXT] = col[445:472]
a[:, c0:c1] = new

# ---- 5. the generator's sparkle mark at the bottom right ----
mk = np.zeros(a.shape[:2], np.uint8)
cv2.circle(mk, (1255, 650), 28, 255, -1)
a[:] = cv2.inpaint(a, mk, 7, cv2.INPAINT_TELEA)

out = Image.fromarray(a).resize((1920, 1072), Image.LANCZOS)
out.save('dungeon_bg.png')
print('bg ok')
