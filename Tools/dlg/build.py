# Dungeon dialog art, cut from the mockups m1..m5.png (Gemini), shown at 1920 / 1376 scale.
# Run in this folder: python3 build.py. Outputs (to Assets/Resources/Castle):
#   dlg_bg.png          full-screen stone window with an empty title plate (from m1, m2, m3)
#   dlg_treasure.png    the treasure window: title plate at the top left (m5)
#   dlg_menu.png        the run menu: square window, empty title, two blank buttons (m4)
#   dlg_btn.png, dlg_btn_red.png   blank wooden buttons (m3)
#   dlg_card.png        a blank treasure card frame (m5)
#   dlg_coin.png, dlg_r_crown.png, dlg_r_cloak.png, dlg_r_fang.png   icons
import numpy as np, cv2
from PIL import Image

S = 1920 / 1376
rng = np.random.default_rng(4)
M = {i: np.array(Image.open(f'm{i}.png').convert('RGB')) for i in (1, 2, 3, 4, 5)}

def fsr(img, mask, box=None):
    """Fill mask (255 = missing) from around it."""
    x0, y0, x1, y1 = box if box else (0, 0, img.shape[1], img.shape[0])
    sub = img[y0:y1, x0:x1].copy()
    out = np.zeros_like(sub)
    cv2.xphoto.inpaint(sub, (mask[y0:y1, x0:x1] == 0).astype(np.uint8), out, cv2.xphoto.INPAINT_FSR_FAST)
    res = img.copy()
    m = mask[y0:y1, x0:x1] > 0
    res[y0:y1, x0:x1][m] = out[m]
    return res

def lerp_fill(img, boxes, noise=2.0):
    img = img.astype(float)
    for x0, y0, x1, y1 in boxes:
        left = img[y0:y1, x0 - 3:x0].mean(1)
        right = img[y0:y1, x1:x1 + 3].mean(1)
        t = np.linspace(0, 1, x1 - x0)[None, :, None]
        block = left[:, None, :] * (1 - t) + right[:, None, :] * t
        block += rng.normal(0, noise, block.shape[:2])[..., None]
        img[y0:y1, x0:x1] = block
    return np.clip(img, 0, 255).astype(np.uint8)

def text_mask(img, box, grow=4, dark=60):
    """Light/coloured letters and their dark outline inside box."""
    x0, y0, x1, y1 = box
    reg = img[y0:y1, x0:x1].astype(int)
    lum = reg.mean(2)
    sat = reg.max(2) - reg.min(2)
    letters = (lum > 150) | ((sat > 70) & (lum > 90))
    letters = cv2.dilate(letters.astype(np.uint8), np.ones((3, 3), np.uint8))
    near = cv2.dilate(letters, np.ones((2 * grow + 1, 2 * grow + 1), np.uint8))
    outline = (near > 0) & (lum < dark)
    m = np.zeros(img.shape[:2], np.uint8)
    m[y0:y1, x0:x1] = cv2.dilate(((letters > 0) | outline).astype(np.uint8), np.ones((3, 3), np.uint8)) * 255
    return m

def save(arr, name, size=None):
    im = Image.fromarray(arr)
    if size is None:
        size = (round(im.width * S), round(im.height * S))
    im.resize(size, Image.LANCZOS).save(name)

def save_rgba(rgba, name, scale=S):
    arr = rgba.astype(float)
    pm = arr.copy(); pm[..., :3] *= arr[..., 3:4] / 255
    size = (round(rgba.shape[1] * scale), round(rgba.shape[0] * scale))
    big = np.array(Image.fromarray(np.clip(pm, 0, 255).astype(np.uint8), 'RGBA').resize(size, Image.LANCZOS)).astype(float)
    al = np.maximum(big[..., 3:4], 1)
    big[..., :3] = np.where(big[..., 3:4] > 0, big[..., :3] * 255 / al, 0)
    Image.fromarray(np.clip(big, 0, 255).astype(np.uint8), 'RGBA').save(name)

def mark(a):
    """The generator's sparkle mark, bottom right."""
    m = np.zeros(a.shape[:2], np.uint8)
    cv2.circle(m, (1255, 650), 28, 255, -1)
    return cv2.inpaint(a, m, 7, cv2.INPAINT_TELEA)

# ---------- the common window: m1, m2, m3 each clean in different places ----------
busy = {
    1: [(385, 307, 905, 460), (510, 590, 865, 720)],
    2: [(225, 250, 1150, 307), (510, 590, 865, 720)],
    3: [(210, 250, 1170, 307), (290, 395, 1085, 550)],
}
acc = np.zeros(M[1].shape, float); cnt = np.zeros(M[1].shape[:2], float)
for i, boxes in busy.items():
    ok = np.ones(M[1].shape[:2], bool)
    for x0, y0, x1, y1 in boxes: ok[y0:y1, x0:x1] = False
    acc[ok] += M[i][ok]; cnt[ok] += 1
bg = (acc / np.maximum(cnt, 1)[..., None]).astype(np.uint8)
# title plate: m1's (its title is the shortest), the middle of the slab redrawn row by row
bg[20:180, 340:1035] = M[1][20:180, 340:1035]
bg = lerp_fill(bg, [(472, 44, 933, 152)], 2.5)
bg = mark(bg)
save(bg, 'dlg_bg.png', (1920, 1072))

# ---------- buttons (m3): wood plank between stone ornaments ----------
def blank_button(img, box, plank):
    x0, y0, x1, y1 = box
    b = lerp_fill(img, [plank], 3.0)          # the plank's grain runs along the rows
    return b[y0:y1, x0:x1]
red = blank_button(M[3], (300, 405, 662, 538), (358, 436, 606, 506))
wood = blank_button(M[3], (712, 405, 1074, 538), (790, 436, 1000, 506))
for arr, name in ((wood, 'dlg_btn.png'), (red, 'dlg_btn_red.png')):
    h, w = arr.shape[:2]
    a = np.full((h, w), 255, np.uint8)
    # the cave around the frame's cut corners: dark blue-green, low red
    cave = (arr[..., 0].astype(int) < 45) & (arr[..., 2].astype(int) > arr[..., 0].astype(int))
    edge = np.zeros((h, w), bool); edge[:6] = edge[-6:] = True; edge[:, :6] = edge[:, -6:] = True
    a[cave & edge] = 0
    save_rgba(np.dstack([arr, a]), name)

# ---------- treasure window (m5): left title plate, no cards / text / button ----------
t = M[5].copy()
t = lerp_fill(t, [(74, 22, 340, 100)], 2.5)
t = lerp_fill(t, [(230, 130, 1150, 182)], 2.0)
# cards and button: the common cave, from the clean window
for x0, y0, x1, y1 in ((160, 185, 1225, 565), (505, 590, 870, 720)):
    t[y0:y1, x0:x1] = bg[y0:y1, x0:x1]
t = mark(t)
save(t, 'dlg_treasure.png', (1920, 1072))

# ---------- treasure card: wooden frame, stone corners, empty dark inside ----------
cx0, cy0, cx1, cy1 = 172, 192, 485, 553
card = M[5][cy0:cy1, cx0:cx1].copy()
inner = np.zeros(card.shape[:2], np.uint8)
inner[30:-30, 30:-30] = 255
# icon and texts inside the frame
ins = card[30:-30, 30:-30].astype(int)
base = np.median(ins[-40:, :].reshape(-1, 3), 0)
blob = (np.abs(ins - base).max(2) > 28)
blob = cv2.dilate(blob.astype(np.uint8), np.ones((7, 7), np.uint8)) > 0
mk = np.zeros(card.shape[:2], np.uint8); mk[30:-30, 30:-30][blob] = 255
# inside: dark teal, a round light behind the icon (drawn, the mockup's has the icon in it)
H, W = card.shape[:2]
ix0, iy0, ix1, iy1 = 32, 32, W - 32, H - 32
base = np.median(card[iy1 - 30:iy1, ix0:ix1].reshape(-1, 3), 0).astype(float)
yy, xx = np.mgrid[0:H, 0:W]
r = np.hypot(xx - W / 2, (yy - 95) * 1.05)
light = np.clip(1 - r / 105, 0, 1) ** 1.3
ringl = np.exp(-((r - 100) / 6) ** 2) * 0.35
fill = base + (light + ringl)[..., None] * np.array([10, 52, 50]) + rng.normal(0, 1.8, (H, W))[..., None]
card[iy0:iy1, ix0:ix1] = np.clip(fill[iy0:iy1, ix0:ix1], 0, 255).astype(np.uint8)
save_rgba(np.dstack([card, np.full(card.shape[:2], 255, np.uint8)]), 'dlg_card.png')

# ---------- relic icons from the treasure cards, and the coin (m1) ----------
def icon(img, box, name):
    x0, y0, x1, y1 = box
    reg = img[y0:y1, x0:x1].astype(int)
    border = np.concatenate([reg[0], reg[-1], reg[:, 0], reg[:, -1]])
    base = np.median(border, 0)
    m = np.abs(reg - base).max(2) > 38
    m = cv2.morphologyEx(m.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8))
    n, lab, st, _ = cv2.connectedComponentsWithStats(m)
    if n > 1:
        big = 1 + int(np.argmax(st[1:, 4]))
        keep = lab == big
        for i in range(1, n):
            if st[i, 4] > 40: keep |= lab == i
    else:
        keep = m > 0
    flood = np.pad(keep.astype(np.uint8), 1)
    cv2.floodFill(flood, None, (0, 0), 2)
    keep = keep | (flood[1:-1, 1:-1] == 0)
    a = cv2.GaussianBlur(keep.astype(np.float32), (3, 3), 0)
    save_rgba(np.dstack([reg.astype(np.uint8), (np.clip(a * 1.5, 0, 1) * 255).astype(np.uint8)]), name)

icon(M[5], (255, 228, 400, 340), 'dlg_r_crown.png')
icon(M[5], (615, 220, 760, 345), 'dlg_r_cloak.png')
icon(M[5], (995, 225, 1120, 345), 'dlg_r_fang.png')
icon(M[1], (400, 310, 500, 395), 'dlg_coin.png')

# ---------- run menu (m4, 1024 square): empty title, two blank buttons ----------
g = M[4].copy()
g = lerp_fill(g, [(250, 66, 780, 214)], 2.5)                 # title
g = lerp_fill(g, [(230, 284, 800, 455)], 2.0)                # the two lines of text
g = lerp_fill(g, [(318, 548, 708, 650), (318, 765, 708, 868)], 3.0)   # button planks
m = np.zeros(g.shape[:2], np.uint8)
cv2.circle(m, (903, 903), 26, 255, -1)
g = cv2.inpaint(g, m, 7, cv2.INPAINT_TELEA)
Image.fromarray(g).save('dlg_menu.png')            # shown scaled in game
print('dialogs ok')
