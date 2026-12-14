# Takes Real-ESRGAN x4 output (realesrgan-ncnn-vulkan -n realesrgan-x4plus-anime) and writes it back at
# 2x the original size: the UI pictures are drawn at about 2x, so this is the sharpest size worth storing.
# Usage: py -3 -I finish.py <x4 output dir> <file in Assets/Resources> ...
# The sprite import must then say pixelsPerUnit 200 (meta spritePixelsToUnits) and filterMode Bilinear; skip full-screen pictures (already 1:1), crisp pixel art and icons under ~80 px (the model smears them) so the code's sizes and 9-slice borders stay the same.
import sys, os
from PIL import Image
src = sys.argv[1]
for dst in sys.argv[2:]:
    orig = Image.open(dst)
    big = Image.open(os.path.join(src, os.path.basename(dst))).convert('RGBA')
    assert big.size == (orig.width * 4, orig.height * 4), (dst, big.size, orig.size)
    big.resize((orig.width * 2, orig.height * 2), Image.LANCZOS).save(dst)
    print(dst, orig.size, '->', (orig.width * 2, orig.height * 2))
