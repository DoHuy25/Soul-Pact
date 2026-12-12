# Title screen art, from ref.png (1376 x 768, Gemini), shown at 1920 x 1072. Run: python3 build.py
#   menu_bg_0..2.png  the animation frames (f0..f2.png), without the banner, menu, credits and mark
#   menu_fx.png    effect mask for the MenuSky shader: R clouds drift, G river shimmer,
#                  B flames flicker, A lightning bolts (inverted: 0 on a bolt)
#   menu_box.png   the teal plate behind the highlighted menu item (text removed)
import numpy as np, cv2
from PIL import Image

S = 1920 / 1376
rng = np.random.default_rng(8)
a = np.array(Image.open('ref.png').convert('RGB'))
H, W = a.shape[:2]

def fsr(img, mask, box):
    x0, y0, x1, y1 = box
    sub = img[y0:y1, x0:x1].copy(); out = np.zeros_like(sub)
    cv2.xphoto.inpaint(sub, (mask[y0:y1, x0:x1] == 0).astype(np.uint8), out, cv2.xphoto.INPAINT_FSR_FAST)
    res = img.copy(); m = mask[y0:y1, x0:x1] > 0
    res[y0:y1, x0:x1][m] = out[m]
    return res

def lerp_fill(img, boxes, noise=2.0):
    img = img.astype(float)
    for x0, y0, x1, y1 in boxes:
        left = img[y0:y1, x0 - 3:x0].mean(1); right = img[y0:y1, x1:x1 + 3].mean(1)
        t = np.linspace(0, 1, x1 - x0)[None, :, None]
        img[y0:y1, x0:x1] = left[:, None] * (1 - t) + right[:, None] * t + rng.normal(0, noise, (y1 - y0, x1 - x0))[..., None]
    return np.clip(img, 0, 255).astype(np.uint8)

# ---- the menu plate, before it is painted over ----
box = a[304:382, 126:392].copy()
inner = a.copy().astype(float)                             # inside: top row to bottom row, per column
top = inner[313:316, 146:366].mean(0); bot = inner[372:375, 146:366].mean(0)
t = np.linspace(0, 1, 372 - 316)[:, None, None]
inner[316:372, 146:366] = top[None] * (1 - t) + bot[None] * t + rng.normal(0, 1.0, (56, 220))[..., None]
inner = np.clip(inner, 0, 255).astype(np.uint8)[304:382, 126:392]
bh, bw = box.shape[:2]
alpha = np.zeros((bh, bw), np.uint8)
alpha[7:74, 10:254] = 255                                   # the plate
gem = box.astype(int)
cyan = (gem[..., 1] > 120) & (gem[..., 2] > 110) & (gem[..., 0] < 150)
side = np.zeros((bh, bw), bool); side[:, :14] = True; side[:, -14:] = True
alpha[cv2.dilate((cyan & side).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0] = 255   # the gems
Image.fromarray(np.dstack([inner, alpha]), 'RGBA').resize((round(bw * S), round(bh * S)), Image.LANCZOS).save('menu_box.png')

# ---- remove the banner, the menu, the credits and the mark, in each frame ----
def flame_mask(img):
    reg = img.astype(int)
    f = np.zeros(img.shape[:2], np.uint8)
    l = reg[45:255, 10:175]
    f[45:255, 10:175] = ((l[..., 0] > 150) & (l[..., 0] - l[..., 2] > 70)).astype(np.uint8)
    rr = reg[45:250, 355:520]
    f[45:250, 355:520] = (((rr[..., 2] > 130) & (rr[..., 2] - rr[..., 0] > 30)) | ((rr[..., 1] > 160) & (rr[..., 2] > 160))
                          | ((rr[..., 2] > 95) & (rr[..., 2] - rr[..., 1] > 35))).astype(np.uint8)   # violet wisps too
    f = cv2.morphologyEx(f, cv2.MORPH_OPEN, np.ones((2, 2), np.uint8))
    f = cv2.dilate(f, np.ones((13, 13), np.uint8))
    # keep the stone (letters, frame posts): grey, neither dark sky nor fire-coloured
    sat = reg.max(2) - reg.min(2); lum = reg.mean(2)
    stone = (sat < 55) & (lum > 62) & (lum < 235)
    stone = cv2.morphologyEx(stone.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    stone = cv2.dilate(stone, np.ones((3, 3), np.uint8))        # with their dark outline
    f[stone > 0] = 0
    return f * 255

def clean(a):
    """One picture without the banner, the menu, the credits and the mark."""
    # banner over the logo's top bar: sky row by row, then the bar repeated from its bit left of the banner
    a = lerp_fill(a, [(132, 20, 400, 68)], 2.0)
    bar = a[39:54, 124:137]
    for x in range(132, 400, bar.shape[1]):
        w = min(bar.shape[1], 400 - x)
        a[39:54, x:x + w] = bar[:, :w]
    def text_mask(box, grow=5):
        x0, y0, x1, y1 = box
        reg = a[y0:y1, x0:x1].astype(int)
        lum = reg.mean(2)
        letters = (lum > 120) | ((reg.max(2) - reg.min(2) > 70) & (lum > 90))
        m = np.zeros(a.shape[:2], np.uint8)
        m[y0:y1, x0:x1] = cv2.dilate(letters.astype(np.uint8), np.ones((2 * grow + 1, 2 * grow + 1), np.uint8)) * 255
        return m
    plate = np.zeros(a.shape[:2], np.uint8); plate[300:386, 122:396] = 255
    # under the plate it is mostly sky: copy the clouds from just right of it, soft edges
    src = a.copy().astype(float)
    patch = src[300:387, 397:671]
    wgt = np.zeros((H, W), np.float32); wgt[300:387, 122:396] = 1
    wgt = cv2.GaussianBlur(wgt, (0, 0), 4)
    # keep the clouds' detail, take the light and colour from a smooth fill of the hole
    smooth = fsr(a, plate, (90, 270, 430, 420)).astype(float)
    detail = np.clip(patch - cv2.GaussianBlur(patch, (0, 0), 12), -30, 30)   # no copied embers
    tone = cv2.GaussianBlur(smooth, (0, 0), 12)[300:387, 122:396]
    full = src.copy(); full[300:387, 122:396] = tone + detail * 0.9
    a = np.clip(src * (1 - wgt[..., None]) + full * wgt[..., None], 0, 255).astype(np.uint8)
    for b in ((195, 408, 322, 452), (200, 482, 312, 522), (210, 555, 306, 595), (150, 712, 350, 755)):
        a = fsr(a, text_mask(b), (b[0] - 30, b[1] - 30, b[2] + 30, b[3] + 30))
    mk = np.zeros(a.shape[:2], np.uint8); cv2.circle(mk, (1255, 648), 28, 255, -1)
    a = cv2.inpaint(a, mk, 7, cv2.INPAINT_TELEA)

    return a

# frames of the animation (Gemini, same scene): 0 calm, 1 big lightning, 2 far lightning
frames = []
for i, name in enumerate(('f0.png', 'f1.png', 'f2.png')):
    f = clean(np.array(Image.open(name).convert('RGB')))
    Image.fromarray(f).resize((1920, 1072), Image.LANCZOS).save(f'menu_bg_{i}.png')
    frames.append(f)
a = clean(a)
Image.fromarray(a).resize((1920, 1072), Image.LANCZOS).save('menu_bg.png')   # the first version, kept for reference

# ---- effect mask ----
fx = np.zeros((H, W, 4), np.float32)
# R: the sky, above the skyline, not the logo
sky = np.zeros((H, W), np.uint8)
pts = [(0, 0), (1376, 0), (1376, 330), (1300, 360), (1250, 372), (1205, 430), (1140, 425), (1100, 440), (1000, 428),
       (940, 440), (860, 450), (760, 446), (680, 450), (600, 436), (540, 422), (490, 392), (470, 388), (300, 372),
       (130, 356), (60, 296), (0, 256)]
cv2.fillPoly(sky, [np.array(pts, np.int32)], 255)
sky = cv2.erode(sky, np.ones((15, 15), np.uint8))
logo = np.zeros((H, W), np.uint8); cv2.rectangle(logo, (40, 15), (505, 262), 255, -1)
r = sky.astype(np.float32) / 255 * (1 - cv2.GaussianBlur(logo.astype(np.float32) / 255, (0, 0), 14))
fx[..., 0] = cv2.GaussianBlur(r, (0, 0), 10)
# G: the river's light
reg = a.astype(int)
river = np.zeros((H, W), np.uint8)
sub = reg[505:615, 590:890]
river[505:615, 590:890] = ((sub.mean(2) > 120) & (sub[..., 0] > 120)).astype(np.uint8)
river = cv2.dilate(river, np.ones((7, 7), np.uint8))
fx[..., 1] = cv2.GaussianBlur(river.astype(np.float32), (0, 0), 4)
# B: the two flames by the logo (orange left, blue right)
flame = np.zeros((H, W), np.uint8)
l = reg[50:250, 20:170]
flame[50:250, 20:170] = ((l[..., 0] > 170) & (l[..., 0] - l[..., 2] > 90)).astype(np.uint8)
rr = reg[50:245, 360:510]
flame[50:245, 360:510] = (((rr[..., 2] > 150) & (rr[..., 2] - rr[..., 0] > 40)) | ((rr[..., 1] > 170) & (rr[..., 2] > 170))).astype(np.uint8)
flame = cv2.morphologyEx(flame, cv2.MORPH_OPEN, np.ones((2, 2), np.uint8))
flame = cv2.dilate(flame, np.ones((15, 15), np.uint8))
fx[..., 2] = 0                       # the logo's flames stay still
# A: lightning bolts
bolt = np.zeros((H, W), np.uint8)
for x0, y0, x1, y1 in ((995, 360, 1065, 460), (1185, 265, 1295, 450)):
    s = reg[y0:y1, x0:x1]
    bolt[y0:y1, x0:x1] = ((s.mean(2) > 150) & (s[..., 0] > 170)).astype(np.uint8)
bolt = cv2.dilate(bolt, np.ones((5, 5), np.uint8))
# lightning is in the frames now: no bolt anywhere (stored inverted, 255 = none)
fx[..., 3] = 1
out = (np.clip(fx, 0, 1) * 255).astype(np.uint8)
Image.fromarray(out, 'RGBA').resize((1920, 1072), Image.BILINEAR).save('menu_fx.png')
print('menu ok')
