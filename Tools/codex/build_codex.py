# Cuts the codex (Tháp tàng thư) art from the user's mockup ref.png (1376 x 768) into
# Resources/Card/codex_*.png: the species card (arch, name plate, no monster / text), badges,
# tabs, the red close button and the chain scroll bar.
import numpy as np
from PIL import Image
import os
os.makedirs('out', exist_ok=True)
REF = np.array(Image.open('ref.png').convert('RGB')).astype(float)
BG = np.array([25., 36., 38.])


def save(arr, name, alpha=None):
    arr = np.clip(arr, 0, 255).astype(np.uint8)
    a = np.full(arr.shape[:2], 255, np.uint8) if alpha is None else alpha.astype(np.uint8)
    Image.fromarray(np.dstack([arr, a]), 'RGBA').save(f'out/codex_{name}.png')


def crop(x0, y0, x1, y1):
    return REF[y0:y1, x0:x1].copy()


def fill_rows(img, x0, y0, x1, y1):
    # each row: blend from the pixel left of the box to the pixel right of it
    for y in range(y0, y1):
        L, R = img[y, x0 - 1], img[y, x1]
        t = np.linspace(0, 1, x1 - x0)[:, None]
        img[y, x0:x1] = L * (1 - t) + R * t


def fill_cols(img, x0, y0, x1, y1):
    for x in range(x0, x1):
        T, B = img[y0 - 1, x], img[y1, x]
        t = np.linspace(0, 1, y1 - y0)[:, None]
        img[y0:y1, x] = T * (1 - t) + B * t


def card():
    X, Y = 207, 160
    c = crop(X, Y, 350, 350)
    fill_cols(c, 265 - X, 243 - Y, 298 - X, 271 - Y)      # the little monster
    fill_rows(c, 240 - X, 294 - Y, 316 - X, 316 - Y)      # its name
    fill_rows(c, 236 - X, 316 - Y, 321 - X, 345 - Y)      # its badge
    save(c, 'card')


def ends(box, left_end, right_start, name, tint=None):
    x0, y0, x1, y1 = box
    arr = np.hstack([crop(x0, y0, left_end, y1), crop(right_start, y0, x1, y1)])
    if tint is not None:
        lum = arr.mean(2, keepdims=True)
        arr = np.clip(lum * np.array(tint), 0, 255)
    save(arr, name)


def cutout(box, name, thresh=22):
    c = crop(*box)
    d = np.sqrt(((c - BG) ** 2).sum(2))
    alpha = np.clip((d - thresh) * 12, 0, 255)
    save(c, name, alpha)


card()
ends((238, 318, 318, 342), 250, 306, 'badge_red')
ends((238, 318, 318, 342), 250, 306, 'badge_teal', tint=(0.45, 1.25, 1.15))
ends((50, 94, 222, 143), 100, 175, 'tab_on')
ends((231, 94, 401, 143), 285, 345, 'tab_off')
ends((1188, 28, 1337, 83), 1235, 1290, 'btn_red')
cutout((1306, 155, 1339, 190), 'arrow_up')
cutout((1306, 700, 1339, 728), 'arrow_down')
cutout((1302, 398, 1341, 462), 'gem')
cutout((1308, 231, 1334, 262), 'chain', 18)
