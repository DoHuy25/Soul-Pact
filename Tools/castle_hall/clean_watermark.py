# Removes the generator's ✦ watermark from source.png -> clean2.png.
# The star is a ~38% grey overlay: undo that blend, then patch the remaining rim and the sky above the roof.
import numpy as np, cv2
from PIL import Image

src = np.array(Image.open('source.png').convert('RGB')).astype(float)
h, w, _ = src.shape
yy, xx = np.mgrid[0:h, 0:w].astype(float)
CX, CY = 1257, 646
v = np.sqrt(np.abs(xx - CX)) + np.sqrt(np.abs(yy - CY))     # 4-pointed star shape

a = np.clip((np.sqrt(22) - v) / 0.25, 0, 1) * 0.38
base = np.clip((src - a[..., None] * 200) / (1 - a[..., None]), 0, 255).astype(np.uint8)

out = cv2.cvtColor(base, cv2.COLOR_RGB2BGR)
for R, bw in ((26, 0.7), (23.5, 0.45), (21, 0.35)):
    ring = (np.abs(v - np.sqrt(R)) < bw).astype(np.uint8) * 255
    out = cv2.inpaint(out, ring, 3, cv2.INPAINT_TELEA)
out = cv2.cvtColor(out, cv2.COLOR_BGR2RGB).astype(int)

star = v < np.sqrt(28)
apex, L, Rr = (1248, 637), (1211, 663), (1278, 648)
def liney(p, q, x): return p[1] + (x - p[0]) * (q[1] - p[1]) / (q[0] - p[0])
for y, x in zip(*np.nonzero(star)):
    if y < (liney(L, apex, x) if x <= apex[0] else liney(apex, Rr, x)) - 1: out[y, x] = (3, 6, 15)
for y in range(612, 662):
    for x in range(1232, 1284):
        if y < (liney(L, apex, x) if x <= apex[0] else liney(apex, Rr, x)) - 1: out[y, x] = (3, 6, 15)
Image.fromarray(out.astype(np.uint8)).save('clean2.png')
