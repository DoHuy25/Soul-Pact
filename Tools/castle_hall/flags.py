# Waving flags for the barracks.
# Reads out/hall_backdrop.png (as written by build_hall.py), cuts the red flags out of it,
# fills the holes, and writes:
#   out/hall_backdrop.png  - backdrop without flags
#   out/hall_flags.png     - atlas: one row per flag, FRAMES columns
#   out/hall_flags.txt     - per flag: canvasX canvasY w h atlasX atlasY (pixels, y-down)
import numpy as np, cv2
from PIL import Image
from scipy import ndimage

FRAMES = 8


def run(path='out/hall_backdrop.png'):
    im = np.array(Image.open(path).convert('RGB'))
    H, W = im.shape[:2]
    r, g, b = [im[..., i].astype(int) for i in range(3)]
    red = (r > 45) & (r > g * 1.35) & (r > b * 1.15)
    # the dark maroon flag on the right-hand tower
    box = np.zeros_like(red); box[665:712, 1660:1805] = True
    red |= box & (r > 30) & (r > g * 1.25) & (r > b * 1.1)
    red = ndimage.binary_closing(red, np.ones((3, 3)))
    red = ndimage.binary_fill_holes(red)
    # grow into the darker edge / shadow pixels of each flag so no ghost is left behind
    loose = (r > g + 2) & (r >= b - 6) & (np.maximum(np.maximum(r, g), b) < 110)
    for _ in range(10):
        red |= ndimage.binary_dilation(red) & loose

    lab, n = ndimage.label(red)
    sizes = ndimage.sum(red, lab, range(1, n + 1))
    flags = []
    for i, sl in enumerate(ndimage.find_objects(lab)):
        if sizes[i] < 120: continue
        flags.append((sl, lab[sl] == i + 1))

    # remove flags from the backdrop
    hole = np.zeros((H, W), np.uint8)
    for sl, m in flags:
        hole[sl][m] = 255
    hole = cv2.dilate(hole, np.ones((3, 3), np.uint8))
    # copy each hole pixel from the nearest pixel outside it: crisp, no smearing
    _, (iy, ix) = ndimage.distance_transform_edt(hole > 0, return_indices=True)
    clean = im[iy, ix]
    Image.fromarray(clean).save(path)

    cells, rows = [], []
    for sl, m in flags:
        y0, x0 = sl[0].start, sl[1].start
        h, w = m.shape
        rgba = np.zeros((h, w, 4), np.uint8)
        rgba[..., :3] = im[sl]; rgba[..., 3] = m * 255
        amp = int(np.clip(w * 0.05, 2, 5))
        lam = w * 0.9
        ch = h + 2 * amp
        strip = np.zeros((ch, w * FRAMES, 4), np.uint8)
        for f in range(FRAMES):
            t = f / FRAMES
            for x in range(w):
                k = x / max(w - 1, 1)                     # 0 at the pole, 1 at the tail
                ph = 2 * np.pi * (t - x / lam)
                dy = int(round(amp * k * np.sin(ph)))
                col = rgba[:, x].astype(float)
                shade = 1 + 0.18 * k * np.cos(ph)         # folds catch the light
                col[:, :3] = np.clip(col[:, :3] * shade, 0, 255)
                strip[amp + dy: amp + dy + h, f * w + x] = col.astype(np.uint8)
        cells.append((x0, y0 - amp, w, ch))
        rows.append(strip)

    aw = max(s.shape[1] for s in rows)
    ah = sum(s.shape[0] + 2 for s in rows)
    atlas = np.zeros((ah, aw, 4), np.uint8)
    lines, y = [], 0
    for (cx, cy, w, ch), s in zip(cells, rows):
        atlas[y:y + ch, :s.shape[1]] = s
        lines.append(f'{cx} {cy} {w} {ch} 0 {y}')
        y += ch + 2
    Image.fromarray(atlas, 'RGBA').save('out/hall_flags.png')
    with open('out/hall_flags.txt', 'w') as fh:
        fh.write(f'{FRAMES}\n' + '\n'.join(lines) + '\n')
    print(len(flags), 'flags; atlas', atlas.shape[1], 'x', atlas.shape[0])


if __name__ == '__main__':
    run()
