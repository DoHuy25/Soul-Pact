# Save-file page, cut from ref.png (672 x 1550, Gemini), shown at 1072 / 1550.
#   slots_bg.png          the window: title, three empty file frames with FILE 1..3, QUAY LẠI, credits
#   slots_play.png, slots_delete.png, slots_new.png   blank buttons (wood, red, long stone)
import numpy as np, cv2
from PIL import Image
K = 1072 / 1550
rng = np.random.default_rng(9)
a = np.array(Image.open('ref.png').convert('RGB'))

def lerp_fill(img, boxes, noise=2.0):
    img = img.astype(float)
    for x0, y0, x1, y1 in boxes:
        left = img[y0:y1, x0 - 3:x0].mean(1); right = img[y0:y1, x1:x1 + 3].mean(1)
        t = np.linspace(0, 1, x1 - x0)[None, :, None]
        img[y0:y1, x0:x1] = left[:, None] * (1 - t) + right[:, None] * t + rng.normal(0, noise, (y1 - y0, x1 - x0))[..., None]
    return np.clip(img, 0, 255).astype(np.uint8)

def scaled_rgba(arr, alpha=None):
    h, w = arr.shape[:2]
    if alpha is None: alpha = np.full((h, w), 255, np.uint8)
    return Image.fromarray(np.dstack([arr, alpha]), 'RGBA').resize((round(w * K), round(h * K)), Image.LANCZOS)

# buttons first, then they are painted out of the window
scaled_rgba(lerp_fill(a, [(138, 620, 308, 674)], 2.5)[610:684, 66:380]).save('slots_play.png')
scaled_rgba(lerp_fill(a, [(437, 620, 590, 674)], 2.5)[610:684, 403:620]).save('slots_delete.png')
scaled_rgba(lerp_fill(a, [(250, 836, 440, 888)], 2.0)[824:900, 68:620]).save('slots_new.png')

a = lerp_fill(a, [(57, 606, 625, 688), (57, 820, 625, 902), (57, 1034, 625, 1116)], 0.8)   # buttons
a = lerp_fill(a, [(572, 508, 625, 566), (60, 574, 365, 602), (525, 736, 624, 780), (525, 950, 624, 994)], 0.8)  # texts
a = lerp_fill(a, [(212, 420, 472, 476)], 2.0)                                               # the second title
m = np.zeros(a.shape[:2], np.uint8); cv2.circle(m, (552, 1432), 28, 255, -1)
a = cv2.inpaint(a, m, 7, cv2.INPAINT_TELEA)
Image.fromarray(a).resize((round(672 * K), 1072), Image.LANCZOS).save('slots_bg.png')
print('slots ok', Image.open('slots_bg.png').size)
