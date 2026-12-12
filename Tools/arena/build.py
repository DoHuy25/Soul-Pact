# Cuts the ranked-arena window art out of the mockup (ref.png, 1200 x 896):
#   arena_bg.png        the window, empty: no rank name, no monsters, no "XẾP HẠNG", no RP text
#   arena_card.png      roster card (glow, no tag), RGBA, 0.75 size
#   arena_fight.png     the VÀO ĐẤU! button, RGBA, 0.8 size
import numpy as np, cv2
from PIL import Image
ref = np.array(Image.open('ref.png').convert('RGB'))
bg = ref.copy()

def inpaint(img, boxes, radius=7):
    m = np.zeros(img.shape[:2], np.uint8)
    for x0, y0, x1, y1 in boxes: m[y0:y1, x0:x1] = 255
    return cv2.inpaint(img, m, radius, cv2.INPAINT_TELEA)

def lerp_fill(img, boxes, noise=2.0, seed=3):
    # each row of the box: a straight blend between the pixels just left and right of it,
    # smoothed a little up and down, with a touch of noise so it isn't glassy
    img = img.astype(float)
    rng = np.random.default_rng(seed)
    for x0, y0, x1, y1 in boxes:
        left = img[y0:y1, x0 - 3:x0].mean(1)
        right = img[y0:y1, x1:x1 + 3].mean(1)
        t = np.linspace(0, 1, x1 - x0)[None, :, None]
        block = left[:, None, :] * (1 - t) + right[:, None, :] * t
        block = cv2.GaussianBlur(block, (1, 21), 0)
        block += rng.normal(0, noise, block.shape[:2])[..., None]
        img[y0:y1, x0:x1] = block
    return np.clip(img, 0, 255).astype(np.uint8)

def copy(img, src, dst_xy, flip=False):
    x0, y0, x1, y1 = src
    patch = img[y0:y1, x0:x1].copy()
    if flip: patch = patch[:, ::-1]
    dx, dy = dst_xy
    img[dy:dy + (y1 - y0), dx:dx + (x1 - x0)] = patch

# title: "ĐẤU TRƯỜNG XẾP HẠNG" -> "ĐẤU TRƯỜNG" (empty stone from right of the title over "XẾP HẠNG")
sub = ref[34:112, 360:590].astype(int)
letters = (sub[..., 0] > sub[..., 2] + 5) & (sub[..., 0] > 30)      # letters and their orange glow
letters = cv2.dilate(letters.astype(np.uint8) * 255, np.ones((9, 9), np.uint8))
m = np.zeros(ref.shape[:2], np.uint8); m[34:112, 360:590] = letters
bg = cv2.inpaint(bg, m, 9, cv2.INPAINT_TELEA)
# rank panel: rank name, stats line, bar, RP text (copied from empty panel stone)
copy(bg, (400, 160, 560, 226), (86, 160)); copy(bg, (400, 160, 560, 226), (240, 160))
copy(bg, (400, 224, 560, 252), (86, 224)); copy(bg, (400, 224, 560, 252), (240, 224))
copy(bg, (400, 156, 560, 216), (560, 156)); copy(bg, (400, 156, 560, 216), (720, 156)); copy(bg, (400, 156, 560, 216), (880, 156))
copy(bg, (400, 156, 520, 216), (1000, 156))
# team slots: monster, name, level (smooth gradient inside -> inpaint)
for sx in (0, 368, 737):
    bg = lerp_fill(bg, [(80 + sx, 356, 396 + sx, 478)])
# "(4)" after QUÁI CỦA BẠN
copy(bg, (330, 524, 400, 574), (256, 524))
# roster cards: panel back to plain dark (the button stays on top)
panel = bg[586:846, 52:760].astype(float)
flat = np.array([18, 30, 31], float)
noise = (np.random.default_rng(1).normal(0, 1.2, panel.shape[:2])[..., None])
fill = np.clip(flat + noise, 0, 255)
mask = np.ones(panel.shape[:2], bool)
mask[706 - 586:, 667 - 52:] = False          # under the button
panel[mask] = fill[mask]
bg[586:846, 52:760] = panel.astype(np.uint8)
# watermark on the button's right ornament: mirror the left ornament
for x in range(1040, 1120):
    xs = 663 + 1145 - x
    bg[742:808, x] = ref[742:808, xs]
# a stray orange speck (top of the old rank name's accent) under "HẠNG HIỆN TẠI"
_r = bg[148:170, 110:160].astype(int)
for _y, _x in zip(*np.nonzero(_r[..., 0] - _r[..., 2] > 8)):
    bg[148 + _y, 110 + _x] = bg[148 + _y + 12, 110 + _x - 30]
# ---- layout v2: fight button in its own sprite, roster panel full width, window taller ----
btn = bg[704:850, 661:1149].copy()
src = bg.copy()
for x in range(600, 1160):                   # right half of the roster area = left half mirrored
    bg[572:866, x] = src[572:866, 1200 - x]
EXTRA = 144                                  # more room for the roster: repeat a plain band
bg = np.concatenate([bg[:784], bg[640:784], bg[784:]])
Image.fromarray(bg).save('arena_bg.png')
Image.fromarray(btn).save('arena_fight_raw.png')

# ---- roster card (first card), cleaned ----
cx0, cy0, cx1, cy1 = 51, 582, 240, 846       # crop incl. glow margin
card = ref[cy0:cy1, cx0:cx1].copy()
# monster inside the arch, name and level on the plate
card = lerp_fill(card, [(98 - cx0, 652 - cy0, 201 - cx0, 746 - cy0), (168 - cx0, 636 - cy0, 201 - cx0, 652 - cy0)])
card = lerp_fill(card, [(76 - cx0, 760 - cy0, 214 - cx0, 790 - cy0), (100 - cx0, 793 - cy0, 192 - cx0, 823 - cy0)], 3.0)
H, W = card.shape[:2]
fx0, fy0, fx1, fy1 = 63 - cx0, 593 - cy0, 228 - cx0, 834 - cy0   # the card itself
inside = np.zeros((H, W), bool); inside[fy0:fy1, fx0:fx1] = True
# right margin is a neighbour's glow too: mirror the left margin
card[:, fx1:] = card[:, :fx0][:, ::-1][:, :W - fx1]
# no "TRONG ĐỘI" tag: pillar stone over its left end, the arch's dark inside over the rest
# the card is symmetric: the left of the arch top = its right, mirrored; the bit of the tag
# right of the middle is just dark arch inside
for x in range(60, 146):
    card[593 - cy0:660 - cy0, x - cx0] = card[593 - cy0:660 - cy0, 291 - x - cx0]
card = lerp_fill(card, [(120 - cx0, 622 - cy0, 174 - cx0, 656 - cy0)])
# every roster card looks the same: lit, with the teal glow around it
c = card.astype(float)
glow_a = np.clip((c[..., 1] - 30) / 115, 0, 1)
rgba = np.zeros((H, W, 4), np.uint8)
rgba[..., :3] = card
rgba[..., 3] = 255
out = ~inside
rgba[out, 0:3] = np.array([40, 175, 165], np.uint8)
rgba[out, 3] = (glow_a[out] * 230).astype(np.uint8)
Image.fromarray(rgba).save('arena_card.png')

# ---- layout v2 sprites ----
# fight button: cut the wall and the flames around it, 0.8 size
b = np.array(Image.open('arena_fight_raw.png').convert('RGB'))
a = np.zeros(b.shape[:2], np.uint8)
a[8:144, 2:486] = 255
a[2:8, 2:64] = 255; a[2:8, 436:486] = 255          # the gold corners stick up a little
fight = np.dstack([b, a])[2:144, 2:486]
Image.fromarray(fight).resize((387, 114), Image.LANCZOS).save('arena_fight.png')
# roster cards at 0.75, so 8 fit in a row
for n in ('arena_card.png',):
    Image.open(n).resize((142, 198), Image.LANCZOS).save(n)
print('v2 ok')
