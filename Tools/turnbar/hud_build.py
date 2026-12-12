# Pixel-art pieces of the battle cards (Resources/Castle/hud_*.png): one card per player monster
# with its portrait, HP bar and skill icons. Drawn in "art pixels" (1 art px = 3 file px; the game
# shows 1 art px as 2.4 screen px). Look follows hud_ref2.png (mockup 613 x 120 = 2.5 px per art px).
import math
import random
from PIL import Image, ImageDraw

random.seed(7)

OUTLINE = (13, 15, 19, 255)
STONE_D = (46, 52, 61, 255)
STONE = (74, 82, 94, 255)
STONE_L = (112, 121, 134, 255)
SLATE = (36, 42, 49, 255)
SLATE_D = (28, 33, 39, 255)
WELL = (17, 19, 25, 255)
BRONZE = (150, 96, 58, 255)
BRONZE_L = (206, 140, 84, 255)
BRONZE_D = (94, 58, 36, 255)
GOLD = (232, 186, 74, 255)
GOLD_L = (255, 226, 130, 255)
GOLD_D = (150, 108, 40, 255)
GEM = (96, 166, 214, 255)
GEM_L = (176, 218, 242, 255)
GEM_D = (46, 98, 150, 255)
GEM_O = (226, 126, 58, 255)
GEM_OL = (250, 190, 120, 255)
GEM_OD = (150, 70, 34, 255)
MOSS = (86, 122, 52, 255)
MOSS_D = (58, 88, 40, 255)
CLEAR = (0, 0, 0, 0)

CARD_W, CARD_H = 245, 46
AVATAR = 42
BAR_W, BAR_H = 83, 13
FILL_W, FILL_H = 51, 7
SLOT = 24
SLOT_X0, SLOT_STEP, SLOT_Y = 135, 26, 12
BODY = (38, 7, 243, 40)            # slab + skill block, x0 y0 x1 y1 (inclusive)
BLOCK_X = 128


def poly(img, pts, fill):
    ImageDraw.Draw(img).polygon(pts, fill=fill)


def rect(img, x0, y0, x1, y1, fill):
    ImageDraw.Draw(img).rectangle((x0, y0, x1, y1), fill=fill)


def octagon(s, o, c):
    c = max(2, round(c - 0.4 * o))
    return [(c + o, o), (s - 1 - c - o, o), (s - 1 - o, c + o), (s - 1 - o, s - 1 - c - o),
            (s - 1 - c - o, s - 1 - o), (c + o, s - 1 - o), (o, s - 1 - c - o), (o, c + o)]


def crack(img, x, y, length, col):
    for _ in range(length):
        if 0 <= x < img.width and 0 <= y < img.height and img.getpixel((x, y))[3]:
            img.putpixel((x, y), col)
        x += random.choice((1, 1, 1, 0))
        y += random.choice((-1, 0, 1, 1))


def moss(img, x0, x1, y, down, count):
    for _ in range(count):
        x = random.randint(x0, x1)
        for k in range(random.randint(1, 3)):
            yy = y + k * down
            if img.getpixel((x, yy))[3]:
                img.putpixel((x, yy), MOSS if k == 0 else MOSS_D)


def card(active):
    edge, edge_l = (GOLD_D, GOLD) if active else (STONE, STONE_L)
    bronze, bronze_l, bronze_d = (GOLD, GOLD_L, GOLD_D) if active else (BRONZE, BRONZE_L, BRONZE_D)
    img = Image.new('RGBA', (CARD_W, CARD_H), CLEAR)
    d = ImageDraw.Draw(img)
    x0, y0, x1, y1 = BODY
    # the long slab (cracked stone, left of the skill block)
    poly(img, [(x0 + 2, y0), (x1 - 2, y0), (x1, y0 + 2), (x1, y1 - 2), (x1 - 2, y1), (x0 + 2, y1), (x0, y1 - 2), (x0, y0 + 2)], OUTLINE)
    rect(img, x0 + 1, y0 + 1, x1 - 1, y1 - 1, SLATE)
    d.line((x0 + 2, y0 + 1, x1 - 2, y0 + 1), fill=edge_l)
    d.line((x0 + 2, y1 - 1, x1 - 2, y1 - 1), fill=STONE_D)
    for _ in range(260):
        x, y = random.randint(x0 + 2, BLOCK_X), random.randint(y0 + 2, y1 - 2)
        img.putpixel((x, y), random.choice((SLATE_D, STONE_D, STONE_D)))
    for sx in (50, 78, 104):
        crack(img, sx, y0 + random.randint(2, 6), 14, OUTLINE)
        crack(img, sx + 12, y1 - random.randint(2, 6), 10, OUTLINE)
    moss(img, 48, 72, y0 + 1, 1, 9)
    moss(img, 84, 100, y1 - 1, -1, 5)

    # the skill block: stone frame around a dark recess
    bx0 = BLOCK_X
    rect(img, bx0, y0, x1, y1, OUTLINE)
    rect(img, bx0 + 1, y0 + 1, x1 - 1, y1 - 1, edge)
    d.line((bx0 + 1, y0 + 1, x1 - 1, y0 + 1), fill=edge_l)
    d.line((bx0 + 1, y0 + 1, bx0 + 1, y1 - 1), fill=edge_l)
    d.line((bx0 + 1, y1 - 1, x1 - 1, y1 - 1), fill=STONE_D)
    rect(img, bx0 + 3, y0 + 3, x1 - 3, y1 - 3, OUTLINE)
    rect(img, bx0 + 4, y0 + 4, x1 - 4, y1 - 4, (21, 24, 30, 255))
    for _ in range(90):
        img.putpixel((random.randint(bx0 + 4, x1 - 4), random.randint(y0 + 4, y1 - 4)), SLATE_D)

    # bronze corner braces
    def brace(top, left):
        xa = bx0 if left else x1
        xs = 1 if left else -1
        ya = 5 if top else 42
        ys = 1 if top else -1
        pts = [(xa, ya), (xa + xs * 13, ya), (xa + xs * 13, ya + ys * 3), (xa + xs * 5, ya + ys * 11), (xa, ya + ys * 14)]
        pts = [(xa, ya + ys * 3), (xa + xs * 3, ya), (xa + xs * 13, ya), (xa + xs * 6, ya + ys * 7), (xa + xs * 3, ya + ys * 14), (xa, ya + ys * 14)]
        poly(img, pts, OUTLINE)
        inner = [(xa + xs * 1, ya + ys * 4), (xa + xs * 3, ya + ys * 1), (xa + xs * 11, ya + ys * 1), (xa + xs * 5, ya + ys * 6), (xa + xs * 2, ya + ys * 12), (xa + xs * 1, ya + ys * 12)]
        poly(img, inner, bronze)
        d.line((xa + xs * 3, ya + ys * 1, xa + xs * 11, ya + ys * 1), fill=bronze_l)
        for (px, py) in [(xa + xs * 3, ya + ys * 4)]:
            rect(img, min(px, px + xs), min(py, py + ys), max(px, px + xs), max(py, py + ys), bronze_d)
            img.putpixel((px, py), bronze_l)
    for top in (True, False):
        for left in (True, False):
            brace(top, left)

    # crowns with a gem above every slot, rivet plates below
    gems = [(GEM, GEM_L, GEM_D), (GEM, GEM_L, GEM_D), (GEM_O, GEM_OL, GEM_OD), (GEM, GEM_L, GEM_D)]
    for i in range(4):
        cx = SLOT_X0 + i * SLOT_STEP + SLOT // 2
        poly(img, [(cx - 10, 9), (cx - 7, 6), (cx + 7, 6), (cx + 10, 9), (cx + 6, 12), (cx - 6, 12)], OUTLINE)
        poly(img, [(cx - 9, 9), (cx - 6, 7), (cx + 6, 7), (cx + 9, 9), (cx + 5, 11), (cx - 5, 11)], bronze)
        d.line((cx - 6, 7, cx + 6, 7), fill=bronze_l)
        for dx in (-6, 6):
            img.putpixel((cx + dx, 9), bronze_l)
            img.putpixel((cx + dx, 10), bronze_d)
        g, gl, gd = gems[i]
        poly(img, [(cx, 3), (cx + 5, 8), (cx, 13), (cx - 5, 8)], OUTLINE)
        poly(img, [(cx, 4), (cx + 4, 8), (cx, 12), (cx - 4, 8)], g)
        poly(img, [(cx, 4), (cx + 4, 8), (cx, 8), (cx - 4, 8)], gl)
        poly(img, [(cx, 8), (cx + 4, 8), (cx, 12)], gd)
        img.putpixel((cx - 1, 6), (255, 255, 255, 255))
        rect(img, cx - 5, 36, cx + 5, 42, OUTLINE)
        rect(img, cx - 4, 36, cx + 4, 41, STONE)
        d.line((cx - 4, 36, cx + 4, 36), fill=edge_l)
        d.line((cx - 4, 41, cx + 4, 41), fill=STONE_D)
        rect(img, cx - 1, 38, cx + 1, 40, bronze)
        img.putpixel((cx - 1, 38), bronze_l)
    return img


def avatar_frame():
    s = AVATAR
    img = Image.new('RGBA', (s, s), CLEAR)
    c = 12
    poly(img, octagon(s, 0, c), OUTLINE)
    poly(img, octagon(s, 1, c), STONE)
    # cobble texture: nearest-seed cells with mortar between them
    seeds = [(random.uniform(0, s), random.uniform(0, s), random.choice((STONE_L, STONE, STONE, STONE_D))) for _ in range(20)]
    cell = [[min(range(len(seeds)), key=lambda k: (seeds[k][0] - x) ** 2 + (seeds[k][1] - y) ** 2) for x in range(s)] for y in range(s)]
    px = img.load()
    ring = octagon(s, 1, c)
    ring_mask = Image.new('L', (s, s), 0)
    poly(ring_mask, ring, 255)
    inner_mask = Image.new('L', (s, s), 0)
    poly(inner_mask, octagon(s, 6, c), 255)
    for y in range(s):
        for x in range(s):
            if ring_mask.getpixel((x, y)) and not inner_mask.getpixel((x, y)):
                k = cell[y][x]
                col = seeds[k][2]
                if (x + 1 < s and cell[y][x + 1] != k) or (y + 1 < s and cell[y + 1][x] != k):
                    col = OUTLINE
                px[x, y] = col
    poly(img, octagon(s, 6, c), OUTLINE)
    poly(img, octagon(s, 7, c), BRONZE)
    poly(img, octagon(s, 9, c), OUTLINE)
    moss(img, 10, 30, 1, 1, 6)
    moss(img, 14, 34, s - 2, -1, 4)
    hole = octagon(s, 10, c)
    poly(img, hole, CLEAR)
    mask = Image.new('RGBA', (s, s), CLEAR)
    poly(mask, hole, (255, 255, 255, 255))
    return img, mask


def bar_frame():
    # plate with an arrow tip on the right; a dark well holds the HP fill and the number
    w, h = BAR_W, BAR_H
    img = Image.new('RGBA', (w, h), CLEAR)
    d = ImageDraw.Draw(img)
    poly(img, [(1, 0), (w - 7, 0), (w - 1, 6), (w - 7, 12), (1, 12), (0, 11), (0, 1)], OUTLINE)
    poly(img, [(1, 1), (w - 7, 1), (w - 2, 6), (w - 7, 11), (1, 11), (1, 1)], STONE)
    d.line((1, 1, w - 7, 1), fill=STONE_L)
    d.line((1, 11, w - 7, 11), fill=STONE_D)
    for k in range(5):                                         # bevel of the tip
        d.line((w - 7 + k, 1 + k, w - 7 + k, 1 + k), fill=STONE_L)
    rect(img, 2, 2, 77, 10, OUTLINE)
    rect(img, 3, 3, 76, 9, WELL)
    d.line((54, 2, 54, 10), fill=OUTLINE)
    return img


def hp_fill():
    w, h = FILL_W, FILL_H
    img = Image.new('RGBA', (w, h), (186, 44, 44, 255))
    d = ImageDraw.Draw(img)
    d.line((0, 0, w - 1, 0), fill=(226, 84, 76, 255))
    d.line((0, 1, w - 1, 1), fill=(204, 58, 56, 255))
    d.line((0, h - 2, w - 1, h - 2), fill=(150, 32, 36, 255))
    d.line((0, h - 1, w - 1, h - 1), fill=(112, 24, 30, 255))
    x = 22
    for y in range(1, h):                                       # a thin crack
        img.putpixel((min(w - 1, x), y), (126, 28, 34, 255))
        x -= random.choice((0, 1))
    return img


def slot(edge, edge_l, edge_d, ring, ring_l):
    s = SLOT
    img = Image.new('RGBA', (s, s), CLEAR)
    d = ImageDraw.Draw(img)
    rect(img, 0, 0, s - 1, s - 1, OUTLINE)
    rect(img, 1, 1, s - 2, s - 2, edge)
    d.line((1, 1, s - 2, 1), fill=edge_l)
    d.line((1, 1, 1, s - 2), fill=edge_l)
    d.line((1, s - 2, s - 2, s - 2), fill=edge_d)
    d.line((s - 2, 1, s - 2, s - 2), fill=edge_d)
    rect(img, 2, 2, s - 3, s - 3, ring)                         # bronze inner frame
    d.line((2, 2, s - 3, 2), fill=ring_l)
    rect(img, 3, 3, s - 4, s - 4, (24, 20, 22, 255))            # dark behind the icon
    return img


def save(img, name):
    img.resize((img.width * 3, img.height * 3), Image.NEAREST).save(f'{name}.png')
    img.save(f'art_{name}.png')


save(card(False), 'hud_card')
save(card(True), 'hud_card_on')
frame, mask = avatar_frame()
save(frame, 'hud_avatar')
save(mask, 'hud_avatar_mask')
save(bar_frame(), 'hud_bar')
save(hp_fill(), 'hud_hp')
save(slot(STONE, STONE_L, STONE_D, BRONZE, BRONZE_L), 'hud_slot')
save(slot(GOLD_D, GOLD, (96, 70, 28, 255), GOLD, GOLD_L), 'hud_slot_on')
print('ok')
