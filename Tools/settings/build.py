# Settings window, cut from ref.png (928 x 1152, Gemini), shown at 0.8 (742 x 922).
# Kept painted: title, row names, the -/+/</> buttons, ĐÓNG. Removed (drawn by the game):
# the two percentages, the two track titles, the full screen text. Output: settings_bg.png
import numpy as np, cv2
from PIL import Image
rng = np.random.default_rng(6)
a = np.array(Image.open('ref.png').convert('RGB'))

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

def glow_text_mask(box):
    """Light letters, their dark rim and their glow on the dark wall."""
    x0, y0, x1, y1 = box
    reg = a[y0:y1, x0:x1].astype(int)
    lum = reg.mean(2)
    warm = (reg[..., 0] - reg[..., 2] > 8) | (lum > 100)
    warm = cv2.dilate(warm.astype(np.uint8), np.ones((15, 15), np.uint8))
    m = np.zeros(a.shape[:2], np.uint8); m[y0:y1, x0:x1] = warm * 255
    return m

for box in ((585, 235, 715, 295), (585, 350, 715, 410), (230, 530, 705, 615), (310, 727, 625, 790)):
    pad = (box[0] - 30, box[1] - 30, box[2] + 30, box[3] + 30)
    a = fsr(a, glow_text_mask(box), pad)
a = lerp_fill(a, [(232, 858, 696, 932)], 3.0)          # the full screen button's plank
m = np.zeros(a.shape[:2], np.uint8); cv2.circle(m, (808, 1033), 30, 255, -1)
a = cv2.inpaint(a, m, 7, cv2.INPAINT_TELEA)
Image.fromarray(a).resize((742, 922), Image.LANCZOS).save('settings_bg.png')
print('ok')
