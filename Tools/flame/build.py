# Logo flames: 9 frames cut from sheet.png (Gemini, 3 x 3), on transparency.
#   flame_0..8.png        orange (left of the logo), 195 x 265, the base fading out
#   flame_blue_0..8.png   the same recoloured blue-violet and mirrored (right of the logo)
import numpy as np, cv2, colorsys
from PIL import Image
a = np.array(Image.open('sheet.png').convert('RGB')).astype(float)
bg = np.array([22, 20, 27], float)
m = np.zeros(a.shape[:2], np.uint8); cv2.circle(m, (1080, 775), 26, 255, -1)          # the generator's mark
a = cv2.inpaint(a.astype(np.uint8), m, 5, cv2.INPAINT_TELEA).astype(float)
W, H = 260, 270
SIZE = (195, 265)            # as shown in game: narrower and taller than the sheet's flames
for i in range(9):
    r, c = divmod(i, 3)
    x0, y0 = c * 400 + 70, r * 300 - 2
    cell = a[max(0, y0):y0 + H, x0:x0 + W]
    if y0 < 0: cell = np.vstack([np.tile(bg, (-y0, W, 1)), cell])
    diff = np.abs(cell - bg).max(2)
    al = np.clip((diff - 6) / 70, 0, 1)                    # the dark red smoke is half see-through
    col = np.where(al[..., None] > 0, bg + (cell - bg) / np.maximum(al[..., None], 1e-3), 0)
    al = al * np.clip((H - 1 - np.arange(H)) / (H * 0.22), 0, 1)[:, None]   # the base fades out
    rgba = np.dstack([np.clip(col, 0, 255), al * 255]).astype(np.uint8)
    Image.fromarray(rgba, 'RGBA').resize(SIZE, Image.NEAREST).save(f'flame_{i}.png')
    # blue: hue turned from orange to blue-violet / cyan, mirrored
    rgb = np.clip(col, 0, 255) / 255
    hsv = cv2.cvtColor(rgb.astype(np.float32), cv2.COLOR_RGB2HSV)       # H in degrees
    hsv[..., 0] = (hsv[..., 0] * -1.0 + 225) % 360                     # red 0 -> 225 violet-blue, yellow 50 -> 175 cyan
    blue = cv2.cvtColor(hsv, cv2.COLOR_HSV2RGB)
    rgba_b = np.dstack([np.clip(blue * 255, 0, 255), al * 255]).astype(np.uint8)[:, ::-1]
    Image.fromarray(rgba_b, 'RGBA').resize(SIZE, Image.NEAREST).save(f'flame_blue_{i}.png')
print('flames ok')
