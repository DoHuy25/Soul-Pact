# The small tower in front of the right-hand towers was painted with a glowing cyan roof and a
# cyan pennant. Repaint them like the rest of the castle: a slate roof (colours taken from the
# dome next to it) and a red flag (colours taken from the red flags), which flags.py then animates.
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOF = [(1518, 370), (1464, 479), (1468, 490), (1574, 490), (1577, 479)]   # canvas polygon (1920 x 1080)
FLAG = [(1525, 328), (1630, 328), (1630, 370), (1525, 370)]
DOME = (1225, 225, 1335, 290)          # reference roof (the dome beside it)


def _palette(px):
    px = px.reshape(-1, 3).astype(float)
    return px[np.argsort(px.mean(1))]


def _remap(dst, mask, pal):
    lum = dst[mask].astype(float).mean(1)
    q = np.argsort(np.argsort(lum)) / max(len(lum) - 1, 1)        # 0..1 by brightness
    dst[mask] = pal[np.clip((q * (len(pal) - 1)).round().astype(int), 0, len(pal) - 1)].astype(np.uint8)


def run(im):
    """im: H x W x 3 uint8 canvas, changed in place."""
    r, g, b = [im[..., i].astype(int) for i in range(3)]
    cyan = (g > 120) & (b > 120) & (g - r > 45)

    x0, y0, x1, y1 = DOME
    d = im[y0:y1, x0:x1].astype(int)
    dome = (d[..., 2] > 70) & (d[..., 2] - d[..., 0] > 30) & (d.mean(2) > 45)
    dome_pal = _palette(d[dome])

    red = (r > 45) & (r > g * 1.35) & (r > b * 1.15)
    red_pal = _palette(im[red])
    red_pal = red_pal[len(red_pal) // 10: len(red_pal) * 95 // 100]      # skip outliers

    H, W = cyan.shape
    for poly, pal in ((ROOF, dome_pal), (FLAG, red_pal)):
        area = Image.new('L', (W, H), 0); ImageDraw.Draw(area).polygon(poly, fill=255)
        m = cyan & (np.array(area) > 0)
        _remap(im, m, pal)
    return im
