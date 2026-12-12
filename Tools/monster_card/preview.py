from PIL import Image, ImageDraw, ImageFont
def sliced(name, w, h, l, b, r, t):
    src = Image.open(f'out/card_{name}.png').convert('RGBA'); W, H = src.size
    out = Image.new('RGBA', (int(w), int(h)))
    xs = [(0, l, 0, l), (l, W - r, l, w - r), (W - r, W, w - r, w)]
    ys = [(0, t, 0, t), (t, H - b, t, h - b), (H - b, H, h - b, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if sx1 <= sx0 or sy1 <= sy0 or dx1 <= dx0 or dy1 <= dy0: continue
            out.paste(src.crop((sx0, sy0, sx1, sy1)).resize((int(dx1 - dx0), int(dy1 - dy0)), Image.NEAREST), (int(dx0), int(dy0)))
    return out
C = Image.new('RGBA', (1200, 896))
def put(img, x, y): C.alpha_composite(img, (int(x), int(y)))
put(sliced('window', 1200, 896, 44, 44, 44, 44), 0, 0)
put(sliced('btn_wood', 173, 64, 14, 14, 14, 14), 831, 22)
put(sliced('btn_stone', 153, 63, 14, 14, 14, 14), 1019, 24)
put(sliced('frame', 390, 432, 24, 24, 24, 24), 18, 452)
put(Image.open('out/card_arch.png').convert('RGBA'), 28, 100)
put(sliced('btn_gold', 326, 69, 16, 16, 16, 16), 56, 702)
put(sliced('btn_small', 86, 61, 14, 14, 14, 14), 57, 788)
put(sliced('btn_oct', 122, 59, 18, 14, 18, 14), 159, 790)
put(sliced('btn_small', 86, 61, 14, 14, 14, 14), 296, 788)
put(sliced('panel', 741, 362, 48, 48, 48, 48), 427, 101)
for i in range(6):
    cy = 101 + 87 + i * 46.5
    steel = i == 0
    put(sliced('bar_steel' if steel else 'bar_wood', 283, 34, 25, 0, 27, 0), 427 + 253, cy - 17)
    fr = [0.62, 0.7, 0.45, 0.25, 0.4, 0.88][i]
    put(sliced('fill_blue' if steel else 'fill_green', max(19, 231 * fr), 20 if steel else 21, 4, 0, 15, 0), 427 + 253 + 25, cy - 17 + (8 if steel else 7))
put(sliced('panel', 741, 382, 48, 48, 48, 48), 427, 476)
for i, (st, ic) in enumerate([('row_red', 'icon_quick'), ('row_red', 'icon_strike'), ('row_gold', 'icon_stat'), ('row_red', 'icon_aoe')]):
    y = 476 + 62 + i * 82.5
    put(sliced(st, 701, 71, 7, 8, 12, 8), 448, y)
    put(Image.open(f'out/card_{ic}.png').convert('RGBA'), 455, y + 7)
ref = Image.open('ref.png').convert('RGBA')
both = Image.new('RGBA', (2400, 896)); both.paste(ref, (0, 0)); both.paste(C, (1200, 0))
both.resize((1600, 597), Image.LANCZOS).save('compare.png')
C.save('mine.png')
