# Art for the two arena windows after the fight button (run after build.py, in this folder):
#   arena_win_search.png   760 x 840  "ĐANG TÌM ĐỐI THỦ" window, title "ĐẤU TRƯỜNG" baked in
#   arena_win_reveal.png   960 x 1040 "ĐỐI THỦ ĐÃ XUẤT HIỆN!" window, no title (drawn as text)
#   arena_spin.png         160 x 160  turning arrows of the search
#   arena_enemy.png        enemy monster card: red glow, dark red arch (1.6 size)
#   arena_start.png        red button without text (BẮT ĐẦU!)
#   arena_later.png        grey stone button without text (ĐỂ SAU)
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFilter
rng = np.random.default_rng(7)
ref = np.array(Image.open('ref.png').convert('RGB'))
bg = np.array(Image.open('arena_bg.png').convert('RGB'))       # 1200 x 1040

def lerp_fill(img, boxes, noise=2.0):
    img = img.astype(float)
    for x0, y0, x1, y1 in boxes:
        left = img[y0:y1, x0 - 3:x0].mean(1)
        right = img[y0:y1, x1:x1 + 3].mean(1)
        t = np.linspace(0, 1, x1 - x0)[None, :, None]
        block = left[:, None, :] * (1 - t) + right[:, None, :] * t
        block = cv2.GaussianBlur(block, (1, 9), 0)
        block += rng.normal(0, noise, block.shape[:2])[..., None]
        img[y0:y1, x0:x1] = block
    return np.clip(img, 0, 255).astype(np.uint8)

# ---------- wall + frame ----------
def wall(w, h):
    base = np.array([25, 38, 39], float)
    low = cv2.resize(rng.normal(0, 1, (h // 120 + 2, w // 120 + 2)), (w, h), interpolation=cv2.INTER_CUBIC)
    img = base + low[..., None] * np.array([1.5, 2, 2]) + rng.normal(0, 2.2, (h, w))[..., None]
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.maximum(np.abs(xx / w - 0.5), np.abs(yy / h - 0.5)) * 2
    img *= (1 - 0.22 * np.clip(d - 0.5, 0, 1) / 0.5)[..., None]          # darker towards the frame
    img = np.clip(img, 0, 255).astype(np.uint8)
    # a few thin cracks
    for _ in range(max(3, w * h // 140000)):
        x, y = rng.uniform(40, w - 40), rng.uniform(40, h - 40)
        ang = rng.uniform(0, 2 * np.pi)
        for _ in range(int(rng.uniform(30, 90))):
            ang += rng.normal(0, 0.35)
            x2, y2 = x + 3 * np.cos(ang), y + 3 * np.sin(ang)
            cv2.line(img, (int(x), int(y)), (int(x2), int(y2)), (12, 20, 22), 1)
            x, y = x2, y2
    # embers
    for _ in range(max(6, w * h // 50000)):
        x, y = int(rng.uniform(40, w - 40)), int(rng.uniform(40, h - 40))
        img[y:y + 2, x:x + 3] = (240, 140, 50)
        img[y - 1:y + 3, x - 1:x + 4] = np.maximum(img[y - 1:y + 3, x - 1:x + 4], (90, 50, 30))
        img[y:y + 2, x:x + 3] = (250, 160, 60)
    return img

# the title of the big window, removed, so its top-left corner can be reused
src = bg.copy()
sub = src[28:114, 55:350].astype(int)
letters = ((sub[..., 0] > sub[..., 2] + 5) & (sub[..., 0] > 30)) | (sub.sum(2) < 40)
m = np.zeros(src.shape[:2], np.uint8)
m[28:114, 55:350] = cv2.dilate(letters.astype(np.uint8) * 255, np.ones((7, 7), np.uint8))
clean = cv2.inpaint(src, m, 9, cv2.INPAINT_TELEA)

def framed(w, h):
    img = wall(w, h)
    T, C = 26, 110                       # frame band, corner block
    H0, W0 = bg.shape[:2]
    # straight bands, cut from the big window
    img[:T, C:w - C] = clean[:T, C:C + w - 2 * C]
    img[h - T:, C:w - C] = clean[H0 - T:, C:C + w - 2 * C]
    img[C:h - C, :T] = clean[C:C + h - 2 * C, :T]
    img[C:h - C, w - T:] = clean[C:C + h - 2 * C, W0 - T:]
    # corners: band + the diagonal stone ornament (top right = top left mirrored, no ĐÓNG button)
    yy, xx = np.mgrid[0:C, 0:C]
    orn = (np.minimum(xx, yy) < T) | (xx + yy < 100)
    def put(block, ys, xs, oy, ox):
        o = orn[::oy, ::ox]
        tgt = img[ys, xs]
        tgt[o] = block[o]
        img[ys, xs] = tgt
    put(clean[:C, :C], slice(0, C), slice(0, C), 1, 1)
    put(clean[:C, :C][:, ::-1], slice(0, C), slice(w - C, w), 1, -1)
    put(clean[H0 - C:, :C], slice(h - C, h), slice(0, C), -1, 1)
    put(clean[H0 - C:, W0 - C:], slice(h - C, h), slice(w - C, w), -1, -1)
    return img

search = framed(760, 840)
# title "ĐẤU TRƯỜNG" from the big window, soft-edged
sub = bg[28:114, 55:350].astype(int)
# how far each pixel is from plain wall: the letters, their dark outline and their glow
diff = np.abs(sub - np.array([25, 38, 39])).max(2)
a = cv2.GaussianBlur(np.clip((diff - 6) / 30, 0, 1), (5, 5), 0)
for k in range(8):                        # fade out towards the box edge
    f = (k + 1) / 9
    a[k, :] *= f; a[-1 - k, :] *= f; a[:, k] *= f; a[:, -1 - k] *= f
region = search[28:114, 55:350].astype(float)
search[28:114, 55:350] = (region * (1 - a[..., None]) + bg[28:114, 55:350] * a[..., None]).astype(np.uint8)
Image.fromarray(search).save('arena_win_search.png')
Image.fromarray(framed(960, 1040)).save('arena_win_reveal.png')

# ---------- spinner: two cyan arrows chasing round a circle ----------
S = 640                                   # drawn 4x, then shrunk
im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
c, r, wd = S / 2, S * 0.36, S * 0.075
for start in (20, 200):
    d.arc((c - r, c - r, c + r, c + r), start, start + 125, fill=(110, 240, 225, 255), width=int(wd))
    e = np.radians(start + 125)
    tip = np.radians(start + 150)
    px, py = c + r * np.cos(e), c + r * np.sin(e)
    out_, in_ = r + wd * 1.3, r - wd * 1.3
    d.polygon([(c + out_ * np.cos(e), c + out_ * np.sin(e)), (c + in_ * np.cos(e), c + in_ * np.sin(e)),
               (c + r * np.cos(tip), c + r * np.sin(tip))], fill=(110, 240, 225, 255))
glow = im.filter(ImageFilter.GaussianBlur(S * 0.04))
ga = np.array(glow).astype(float); ga[..., :3] = (40, 200, 190); ga[..., 3] *= 1.6
glow = Image.fromarray(np.clip(ga, 0, 255).astype(np.uint8))
spin = Image.alpha_composite(glow, im).resize((160, 160), Image.LANCZOS)
Image.fromarray(np.array(spin)).save('arena_spin.png')

# ---------- enemy card: from the mockup's first roster card, red ----------
cx0, cy0, cx1, cy1 = 51, 582, 240, 846
card = ref[cy0:cy1, cx0:cx1].copy()
card = lerp_fill(card, [(98 - cx0, 652 - cy0, 201 - cx0, 746 - cy0), (168 - cx0, 636 - cy0, 201 - cx0, 652 - cy0)])
card = lerp_fill(card, [(76 - cx0, 760 - cy0, 214 - cx0, 790 - cy0), (100 - cx0, 793 - cy0, 192 - cx0, 823 - cy0)], 3.0)
for x in range(60, 146):                  # no "TRONG ĐỘI" tag (the card is symmetric)
    card[593 - cy0:660 - cy0, x - cx0] = card[593 - cy0:660 - cy0, 291 - x - cx0]
card = lerp_fill(card, [(120 - cx0, 622 - cy0, 174 - cx0, 656 - cy0)])
H, W = card.shape[:2]
fx0, fy0, fx1, fy1 = 63 - cx0, 593 - cy0, 228 - cx0, 834 - cy0
inside = np.zeros((H, W), bool); inside[fy0:fy1, fx0:fx1] = True
card[:, fx1:] = card[:, :fx0][:, ::-1][:, :W - fx1]
c = card.astype(float)
glow_a = np.clip((c[..., 1] - 30) / 115, 0, 1)
# the arch's dark inside -> dark red, lighter at the top
ins = np.zeros((H, W), bool)
ins[612 - cy0:750 - cy0, 92 - cx0:206 - cx0] = True
lum = c.mean(2)
ins &= lum < 48
yy = np.mgrid[0:H, 0:W][0]
t = np.clip((yy - (612 - cy0)) / 138, 0, 1)
red = np.stack([44 - 22 * t + lum * 0.45, 9 + lum * 0.15, 14 + lum * 0.2], -1)
c[ins] = red[ins]
# cyan lines on the card (arch edge) -> red
teal = inside & (c[..., 1] > c[..., 0] + 35) & (c[..., 2] > c[..., 0] + 25)
cc = c[teal]
c[teal] = np.stack([cc[:, 1] * 1.05, cc[:, 0] * 0.7, cc[:, 0] * 0.7], -1)
rgba = np.zeros((H, W, 4), np.uint8)
rgba[..., :3] = np.clip(c, 0, 255).astype(np.uint8)
rgba[..., 3] = 255
out = ~inside
rgba[out, 0:3] = (215, 50, 45)
# glow fades out before the crop edge, so no straight cut
yy2, xx2 = np.mgrid[0:H, 0:W]
edge = np.minimum.reduce([yy2 / max(1, fy0), (H - 1 - yy2) / max(1, H - fy1), xx2 / max(1, fx0), (W - 1 - xx2) / max(1, W - fx1)])
rgba[out, 3] = (glow_a[out] * 235 * np.clip(edge[out], 0, 1)).astype(np.uint8)
Image.fromarray(rgba).resize((302, 422), Image.LANCZOS).save('arena_enemy.png')

# ---------- buttons ----------
b = np.array(Image.open('arena_fight_raw.png').convert('RGB'))      # 488 x 146 from build.py
b = lerp_fill(b, [(100, 28, 390, 116)], 1.5)                       # no "VÀO ĐẤU!"
alpha = np.zeros(b.shape[:2], np.uint8)
alpha[8:144, 2:486] = 255
alpha[2:8, 2:64] = 255; alpha[2:8, 436:486] = 255
blank = np.dstack([b, alpha])[2:144, 2:486]                         # 484 x 142
Image.fromarray(blank).resize((460, 135), Image.LANCZOS).save('arena_start.png')
# ĐỂ SAU: same ornaments, short middle, grey stone instead of red
left, right = blank[:, :150], blank[:, -150:]
mid = blank[:, 150:190]
short = np.concatenate([left, mid, right], 1)                       # 340 wide
g = short[..., :3].astype(float)
grey = g.mean(2, keepdims=True)
warm = (g[..., 0] > g[..., 2] + 30)[..., None]                      # red middle + gold corners
g = np.where(warm, grey * np.array([0.62, 0.68, 0.70]) + 6, g * 0.9)
later = np.dstack([np.clip(g, 0, 255).astype(np.uint8), short[..., 3]])
Image.fromarray(later).resize((272, 113), Image.LANCZOS).save('arena_later.png')
# ---------- Tháp vinh danh ----------
Image.fromarray(framed(1000, 760)).save('honor_win.png')
Image.fromarray(bg[42:100, 985:1150]).save('honor_close.png')          # the ĐÓNG button
# a stat row: the rank panel's frame (no glow), 3-sliced to 880 x 80
pan = bg[113:273, 58:1152]
cols = np.concatenate([pan[:, :34], np.tile(pan[:, 400:500], (1, 9, 1))[:, :880 - 68], pan[:, -34:]], 1)
row = np.concatenate([cols[:32], cols[75:91], cols[-32:]], 0)
Image.fromarray(row).save('honor_row.png')
print('panels ok')
