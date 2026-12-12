# Removes the spider web in the top-right sky of the barracks painting (run before flags.py).
import numpy as np, cv2
from PIL import Image
from scipy import ndimage

X0, Y0, X1, Y1 = 1080, 0, 1840, 340              # area that holds the web
# buildings / poles inside that area (crop coordinates) - never touched
KEEP = [(0, 100, 62, 340), (120, 222, 300, 340), (300, 285, 315, 340), (205, 170, 225, 340),
        (345, 222, 545, 340), (438, 150, 451, 340)]
HUB = (330, 50, 480, 145)                         # dense web centre: needs a wider median
# spire roofs the strands cross (crop coordinates): rebuilt from their own teal pixels so the
# roof outline stays whole; strands are grey, the roofs are teal
ROOFS = [(360, 150, 600, 272)]


def run(path='out/hall_backdrop.png'):
    im = np.array(Image.open(path).convert('RGB'))
    sub = im[Y0:Y1, X0:X1].astype(int)
    # sky without thin lines: a wide median wipes 2-3 px strands
    med = cv2.medianBlur(im[Y0:Y1, X0:X1], 15).astype(int)
    lum, lm = sub.mean(2), med.mean(2)
    r, g, b = sub[..., 0], sub[..., 1], sub[..., 2]
    # strands are greyer (less blue) and a bit brighter than the teal sky behind them
    shift = (r - b) - (med[..., 0] - med[..., 2])
    web = ((shift > 6) & (lum - lm > -2)) | ((lum - lm > 5) & (sub.max(2) - sub.min(2) < 28) & (lm < 70))
    web &= ~((r > g * 1.3) & (r > b * 1.1))           # red flags stay
    keep = np.zeros(web.shape, bool)
    for x0, y0, x1, y1 in KEEP:
        keep[y0:y1, x0:x1] = True
    flag = (r > g * 1.3) & (r > b * 1.1)
    flag = ndimage.binary_dilation(flag, iterations=2)
    # stars (and their glow) are cyan; strands are grey
    star = (g - r > 40) & (lum - lm > 8)
    star = ndimage.binary_dilation(star, iterations=6) & (g - r > 24) & (lum - lm > 2)
    # rebuild the open sky: hide buildings and strands, then a wide median gives clean sky
    hide = keep | flag
    _, (iy, ix) = ndimage.distance_transform_edt(hide, return_indices=True)
    base = im[Y0:Y1, X0:X1][iy, ix]
    # web centre: blend the sky across it, column by column, from just above and below it
    hx0, hy0, hx1, hy1 = HUB
    T = np.median(base[hy0 - 14:hy0, hx0:hx1].astype(float), axis=0)
    B = np.median(base[hy1:hy1 + 14, hx0:hx1].astype(float), axis=0)
    t = np.linspace(0, 1, hy1 - hy0)[:, None, None]
    base[hy0:hy1, hx0:hx1] = (T[None] * (1 - t) + B[None] * t).astype(np.uint8)
    sky = base
    for k in (21, 31, 31):
        sky = cv2.medianBlur(sky, k)
    # inside the building boxes only the detected strands are replaced
    fix = (~keep & ~flag & ~star) | (keep & ndimage.binary_dilation(web, iterations=1) & ~flag)
    # never repaint real building pixels inside the boxes
    fix &= ~(keep & ((lum > 75) | (lm > 70)))
    out = im[Y0:Y1, X0:X1].copy()
    out[fix] = sky[fix]
    for x0, y0, x1, y1 in ROOFS:
        sl = (slice(y0, y1), slice(x0, x1))
        o = im[Y0:Y1, X0:X1][sl].astype(int)
        teal = (o[..., 1] - o[..., 0] > 30) & (o.mean(2) > 45)
        roof = ndimage.binary_closing(teal, np.ones((5, 5)), border_value=0) | teal
        _, (iy, ix) = ndimage.distance_transform_edt(~teal, return_indices=True)
        region = sky[sl].copy()
        region[roof] = o[iy, ix][roof]
        fl = flag[sl]                                   # red flags stay for flags.py
        region[fl] = o[fl]
        out[sl] = region
    im[Y0:Y1, X0:X1] = out
    web = fix
    Image.fromarray(im).save(path)
    print('web pixels removed:', int(web.sum()))


if __name__ == '__main__':
    run()
