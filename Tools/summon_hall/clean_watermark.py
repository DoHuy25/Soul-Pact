# Removes the generator's ✦ watermark from source.png -> clean.png: the star (over a dark
# cabinet) is filled from its surroundings, rows and columns blended.
import numpy as np
from PIL import Image

src = np.array(Image.open('source.png').convert('RGB')).astype(float)
h, w, _ = src.shape
yy, xx = np.mgrid[0:h, 0:w].astype(float)
CX, CY = 1256, 648
# the star: greyish, lighter pixels in a box around its centre (the cabinet under it is teal)
box = (np.abs(xx - CX) <= 27) & (np.abs(yy - CY) <= 27)
sat = src.max(2) - src.min(2)
star = box & (sat < 34) & (src.mean(2) > 62)
star |= (np.sqrt(np.abs(xx - CX)) + np.sqrt(np.abs(yy - CY))) < np.sqrt(26)   # the thin tips
star |= (np.abs(yy - CY) <= 3) & (np.abs(xx - CX) <= 27)
from scipy import ndimage
star = ndimage.binary_closing(star, iterations=2)
star = ndimage.binary_fill_holes(star)
star = ndimage.binary_dilation(star, iterations=1) & box
out = src.copy()
ys, xs = np.nonzero(star)
for y, x in zip(ys, xs):
    # nearest clean pixel left/right and up/down, blended by distance (keeps the cabinet's lines)
    l = x
    while l > 0 and star[y, l]: l -= 1
    r = x
    while r < w - 1 and star[y, r]: r += 1
    u = y
    while u > 0 and star[u, x]: u -= 1
    d = y
    while d < h - 1 and star[d, x]: d += 1
    hx = src[y, l] + (src[y, r] - src[y, l]) * (x - l) / max(1, r - l)
    vy = src[u, x] + (src[d, x] - src[u, x]) * (y - u) / max(1, d - u)
    wh = 1.0 / max(1, min(x - l, r - x)); wv = 1.0 / max(1, min(y - u, d - y))
    out[y, x] = (hx * wh * 0.4 + vy * wv * 1.6) / (wh * 0.4 + wv * 1.6)
Image.fromarray(out.astype(np.uint8)).save('clean.png')
