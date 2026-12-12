# Summoning hall art: the user's painting as a 1920 x 1080 backdrop (watermark removed by
# clean_watermark.py), and a pixel-art magic circle + glow + light beam for the summon ritual.
# Output: out/summon_hall.png, out/summon_circle.png, out/summon_glow.png, out/summon_beam.png
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
os.makedirs('out', exist_ok=True)

# ---------- backdrop: cover 1920 x 1080 ----------
src = Image.open('clean.png').convert('RGB')
s = 1080 / src.height
big = src.resize((round(src.width * s), 1080), Image.LANCZOS)
off = (big.width - 1920) // 2
big.crop((off, 0, off + 1920, 1080)).save('out/summon_hall.png')

# ---------- magic circle: drawn at 160 px, scaled x4 (crisp pixels) ----------
N = 160; C = N / 2
img = Image.new('RGBA', (N, N), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
BRIGHT = (170, 255, 245, 255); MID = (60, 220, 215, 255); DEEP = (20, 140, 160, 230)

def ring(r, col, w=1):
    d.ellipse([C - r, C - r, C + r, C + r], outline=col, width=w)

ring(77, MID, 2); ring(73, BRIGHT, 1); ring(60, BRIGHT, 1); ring(57, MID, 1); ring(30, MID, 1); ring(26, BRIGHT, 1)
# rune marks between the outer rings
for k in range(24):
    a = k / 24 * 2 * math.pi
    r0 = 64
    x, y = C + math.cos(a) * r0, C + math.sin(a) * r0
    if k % 2 == 0:
        d.rectangle([x - 1, y - 2, x + 1, y + 2], fill=BRIGHT)
    else:
        d.line([x - 2, y, x + 2, y], fill=MID)
        d.point((x, y - 2), fill=BRIGHT); d.point((x, y + 2), fill=BRIGHT)
# hexagram
for start in (0, math.pi / 3):
    pts = [(C + math.cos(start + i * 2 * math.pi / 3 - math.pi / 2) * 56, C + math.sin(start + i * 2 * math.pi / 3 - math.pi / 2) * 56) for i in range(3)]
    d.polygon(pts, outline=BRIGHT)
# small circles at the star points
for i in range(6):
    a = i * math.pi / 3 - math.pi / 2
    x, y = C + math.cos(a) * 56, C + math.sin(a) * 56
    d.ellipse([x - 4, y - 4, x + 4, y + 4], outline=BRIGHT, fill=(10, 60, 70, 200))
# centre
ring(12, MID, 1)
d.ellipse([C - 3, C - 3, C + 3, C + 3], fill=BRIGHT)
circle = img.resize((N * 4, N * 4), Image.NEAREST)
circle.save('out/summon_circle.png')

# ---------- soft glow under the circle ----------
g = Image.new('RGBA', (160, 160), (0, 0, 0, 0))
gd = ImageDraw.Draw(g)
gd.ellipse([8, 8, 152, 152], fill=(60, 230, 220, 140))
g = g.filter(ImageFilter.GaussianBlur(14)).resize((640, 640), Image.BILINEAR)
g.save('out/summon_glow.png')

# ---------- light beam: bright core, fades to the top and to the sides ----------
W, H = 48, 256
beam = np.zeros((H, W, 4), np.uint8)
for y in range(H):
    fy = (y / (H - 1)) ** 1.4                      # 0 at the top, 1 at the bottom
    for x in range(W):
        fx = 1 - abs(x - (W - 1) / 2) / ((W - 1) / 2)
        a = fy * (fx ** 1.6)
        core = fx > 0.75
        beam[y, x] = (200 if core else 90, 255, 245 if core else 235, int(255 * a * (1.0 if core else 0.7)))
Image.fromarray(beam, 'RGBA').save('out/summon_beam.png')
