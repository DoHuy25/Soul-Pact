# Builds the barracks pictures for the game from the cleaned painting (watermark already removed):
#   hall_backdrop.png, hall_glow.png, hall_shade.png, hall_<building>_hover.png  (all 1920 x 1080)
# and prints each building's outline in 1920 x 1080 canvas pixels for LobbyView.
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage
from polys import POLYS

SRC = Image.open('clean2.png').convert('RGB')
S = 1080 / SRC.height                       # 1.40625
FULLW = round(SRC.width * S)                # 1935
OFF = (FULLW - 1920) // 2                   # crop the extra width evenly
W, H = 1920, 1080
import os; os.makedirs('out', exist_ok=True)

big = SRC.resize((FULLW, H), Image.LANCZOS).crop((OFF, 0, OFF + W, H))
import recolor
big = Image.fromarray(recolor.run(np.array(big)))
big.save('out/hall_backdrop.png')
arr = np.array(big).astype(int)
lum = arr.max(2)

def canvas_poly(p): return [(round(x * S - OFF), round(y * S)) for x, y in p]

# Glow: soft halo over the bright cyan lights, pulsed by the game.
cyan = (arr[..., 1] > 170) & (arr[..., 2] > 160) & (arr[..., 0] < 170)
m = Image.fromarray((cyan * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(14))
m = np.clip(np.array(m).astype(float) / 255 * 2.2, 0, 1)
g = np.zeros((H, W, 4), np.uint8); g[..., 0], g[..., 1], g[..., 2] = 90, 240, 230; g[..., 3] = (m * 120).astype(np.uint8)
Image.fromarray(g, 'RGBA').save('out/hall_glow.png')

# Shade at the bottom so the caption text stays readable.
sh = np.zeros((H, W, 4), np.uint8)
for y in range(H - 240, H):
    sh[y, :, 3] = int(190 * ((y - (H - 240)) / 240) ** 1.5)
Image.fromarray(sh, 'RGBA').save('out/hall_shade.png')

import web, flags; web.run(); flags.run()

# Hover picture per building, cut from lit_ref.png: the same painting with glowing cracks,
# windows and light (made from source.png). It is aligned onto the source, then for each building
# only what the lit version adds (cyan light) is kept, inside the building and a little around it.
# Also writes hall_lights.txt: the brightest new-light points, where the game lets sparks out.
import cv2
src_rgb = np.array(SRC.convert('RGB'))
ref = np.array(Image.open('lit_ref.png').convert('RGB'))
g1 = cv2.cvtColor(src_rgb, cv2.COLOR_RGB2GRAY); g2 = cv2.cvtColor(ref, cv2.COLOR_RGB2GRAY)
orb = cv2.ORB_create(5000)
k1, d1 = orb.detectAndCompute(g1, None); k2, d2 = orb.detectAndCompute(g2, None)
mt = cv2.BFMatcher(cv2.NORM_HAMMING, crossCheck=True).match(d1, d2)
p1 = np.float32([k1[x.queryIdx].pt for x in mt]); p2 = np.float32([k2[x.trainIdx].pt for x in mt])
A, _ = cv2.estimateAffinePartial2D(p2, p1, ransacReprojThreshold=3)
ref = cv2.warpAffine(ref, A, (src_rgb.shape[1], src_rgb.shape[0]), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
lit = np.array(Image.fromarray(ref).resize((FULLW, H), Image.LANCZOS).crop((OFF, 0, OFF + W, H))).astype(int)
base = np.array(SRC.resize((FULLW, H), Image.LANCZOS).crop((OFF, 0, OFF + W, H)).convert('RGB')).astype(int)
gain = (lit[..., 1] + lit[..., 2]) / 2 - (base[..., 1] + base[..., 2]) / 2
cyan = (lit[..., 1] - lit[..., 0] > 35) & (lit[..., 2] > 90)
light = np.clip((gain - 8) / 45, 0, 1) * cyan
light = np.array(Image.fromarray((light * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8))).astype(float) / 255
rng = np.random.default_rng(7)
light_lines = []
for k, p in POLYS.items():
    cp = canvas_poly(p)
    poly = Image.new('L', (W, H), 0); ImageDraw.Draw(poly).polygon(cp, fill=255)
    area = poly.filter(ImageFilter.MaxFilter(31)).filter(ImageFilter.GaussianBlur(12))   # building + a soft margin
    zone = np.array(area).astype(float) / 255
    alpha = light * zone
    out = np.zeros((H, W, 4), np.uint8)
    out[..., :3] = np.clip(lit, 0, 255).astype(np.uint8)
    out[..., 3] = (alpha * 255).astype(np.uint8)
    out[out[..., 3] == 0] = 0                              # keeps the file small
    Image.fromarray(out, 'RGBA').save(f'out/hall_{k}_hover.png', optimize=True)
    inside = np.array(poly) > 0
    ys, xs = np.nonzero((light > 0.6) & inside)
    if len(xs):
        pick = rng.choice(len(xs), size=min(80, len(xs)), replace=False)
        light_lines += [f'{k} {xs[i]} {ys[i]}' for i in pick]
    print(k, cp, int((alpha > 0.5).sum()), 'lit px')
with open('out/hall_lights.txt', 'w') as fh:
    fh.write('\n'.join(light_lines) + '\n')

# Preview with the arena hovered
pv = big.convert('RGBA')
pv.alpha_composite(Image.open('out/hall_glow.png')); pv.alpha_composite(Image.open('out/hall_shade.png'))
pv.alpha_composite(Image.open('out/hall_arena_hover.png'))
pv.resize((W // 2, H // 2), Image.LANCZOS).save('preview_hover.png')

