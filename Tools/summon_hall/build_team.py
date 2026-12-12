# The summoning hall's team cards and "Quái của bạn" sign, cut from the user's mockup team_ref.png
# (1376 x 768, same framing as the hall) and scaled like the hall (x 1.40625) so they are 1:1 on screen.
import numpy as np
from PIL import Image
import os
os.makedirs('out', exist_ok=True)
REF = np.array(Image.open('team_ref.png').convert('RGB')).astype(float)
S = 1080 / 768


def save(arr, name):
    im = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).convert('RGBA')
    im = im.resize((round(im.width * S), round(im.height * S)), Image.LANCZOS)
    im.save(f'out/{name}.png')


# Team card: frame kept, the inside (monster, name, level) repainted as a dark teal vignette.
X0, Y0, X1, Y1 = 30, 595, 158, 742
card = REF[Y0:Y1, X0:X1].copy()
ix0, iy0, ix1, iy1 = 47 - X0, 609 - Y0, 142 - X0, 731 - Y0
edge = np.array([9., 22., 27.]); centre = np.array([22., 66., 68.])
h, w = iy1 - iy0, ix1 - ix0
yy, xx = np.mgrid[0:h, 0:w]
r = np.sqrt(((xx - w / 2) / (w / 2)) ** 2 + ((yy - h * 0.45) / (h * 0.6)) ** 2)
t = np.clip(1 - r, 0, 1) ** 1.3
card[iy0:iy1, ix0:ix1] = edge * (1 - t[..., None]) + centre * t[..., None]
save(card, 'team_card')

# Sign button: its two decorated ends, the middle stretches.
sign = np.hstack([REF[458:536, 18:82], REF[458:536, 293:357]])
save(sign, 'team_sign')
