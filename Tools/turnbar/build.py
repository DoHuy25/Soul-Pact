# Pixel-art pieces of the battle turn-order bar (Resources/Castle/turn_*.png), traced from ref2.png
# (1 art pixel = 1 mockup pixel; the files are saved at 3x, the game shows 1 art px as 2 canvas px).
#   turn_cap         the bracket over the first portrait
#   turn_frame_big   the acting monster: notched outer ring + inner octagon   (+ turn_window_big mask)
#   turn_frame       everyone else: thin octagon                              (+ turn_window mask)
#   turn_tail        the ornament under the last portrait
from PIL import Image, ImageChops, ImageDraw, ImageFilter

LINE = (176, 182, 192, 255)      # the light grey edges
LINE_D = (104, 110, 122, 255)    # their shaded side
DARK = (14, 16, 22, 255)         # outline behind the edges
FILL = (22, 25, 32, 235)         # between the two rings of the big frame
CLEAR = (0, 0, 0, 0)


def outline(img, pts, color, closed=True):
    d = ImageDraw.Draw(img)
    path = pts + [pts[0]] if closed else pts
    d.line(path, fill=color, width=1)


def poly(img, pts, fill):
    ImageDraw.Draw(img).polygon(pts, fill=fill)


def shifted(pts, dx, dy):
    return [(x + dx, y + dy) for x, y in pts]


def cap():
    img = Image.new('RGBA', (48, 11), CLEAR)
    pts = [(0, 9), (8, 1), (39, 1), (47, 9)]
    ImageDraw.Draw(img).line(shifted(pts, 0, 1), fill=LINE_D, width=2)
    ImageDraw.Draw(img).line(pts, fill=LINE, width=1)
    return img


BIG_OUTER = [(13, 0), (26, 0), (28, 2), (34, 4), (34, 6), (39, 12), (39, 24), (37, 26), (34, 30), (34, 32),
             (28, 34), (26, 36), (13, 36), (11, 34), (5, 32), (5, 30), (2, 26), (0, 24), (0, 12), (5, 6),
             (5, 4), (11, 2)]
BIG_INNER = [(11, 6), (28, 6), (32, 10), (32, 26), (28, 30), (11, 30), (7, 26), (7, 10)]


def region(size, pts):
    m = Image.new('L', size, 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    return m


def erode(m, px):
    return m.filter(ImageFilter.MinFilter(2 * px + 1))


def dilate(m, px):
    return m.filter(ImageFilter.MaxFilter(2 * px + 1))


def paint(img, m, color):
    img.paste(Image.new('RGBA', img.size, color), (0, 0), m)


def ring(img, m, width):
    """Paints a light ring of the given width just inside the region m (shaded at the bottom right)
    and returns the region inside the ring."""
    inner = erode(m, width)
    band = ImageChops.subtract(m, inner)
    w, h = img.size
    light = Image.new('L', img.size, 0)
    lp, bp = light.load(), band.load()
    for y in range(h):
        for x in range(w):
            if bp[x, y] and (x / w + y / h) < 1.15:
                lp[x, y] = 255
    paint(img, band, LINE_D)
    paint(img, light, LINE)
    return inner


BIG_SIZE, SMALL_SIZE = (42, 39), (28, 27)   # 1 px of room around the shapes for the dark outline


def big_frame():
    img = Image.new('RGBA', BIG_SIZE, CLEAR)
    outer = region(BIG_SIZE, shifted(BIG_OUTER, 1, 1))
    paint(img, dilate(outer, 1), DARK)
    inside = ring(img, outer, 2)
    paint(img, inside, FILL)
    inner = region(BIG_SIZE, shifted(BIG_INNER, 1, 1))
    paint(img, dilate(inner, 1), DARK)
    window = ring(img, inner, 2)
    paint(img, window, CLEAR)
    return img, window


SMALL = [(6, 0), (19, 0), (25, 6), (25, 18), (19, 24), (6, 24), (0, 18), (0, 6)]


def small_frame():
    img = Image.new('RGBA', SMALL_SIZE, CLEAR)
    outer = region(SMALL_SIZE, shifted(SMALL, 1, 1))
    paint(img, dilate(outer, 1), DARK)
    window = ring(img, outer, 2)
    paint(img, window, CLEAR)
    return img, window


def mask(m):
    img = Image.new('RGBA', m.size, CLEAR)
    paint(img, m, (255, 255, 255, 255))
    return img


def tail():
    img = Image.new('RGBA', (38, 19), CLEAR)
    bar = [(0, 0), (6, 6), (31, 6), (37, 0)]
    ImageDraw.Draw(img).line(shifted(bar, 0, 1), fill=LINE_D, width=2)
    ImageDraw.Draw(img).line(bar, fill=LINE, width=1)
    poly(img, [(16, 5), (18, 2), (20, 5)], LINE)                         # small peak on the bar
    shield = [(11, 8), (25, 8), (25, 11), (18, 17), (11, 11)]
    poly(img, shield, DARK)
    outline(img, shield, LINE_D)
    ImageDraw.Draw(img).line((12, 9, 24, 9), fill=LINE)
    return img


def save(img, name):
    img.save(f'art_{name}.png')
    img.resize((img.width * 3, img.height * 3), Image.NEAREST).save(f'{name}.png')


save(cap(), 'turn_cap')
big, big_window = big_frame()
save(big, 'turn_frame_big')
save(mask(big_window), 'turn_window_big')
small, small_window = small_frame()
save(small, 'turn_frame')
save(mask(small_window), 'turn_window')
save(tail(), 'turn_tail')
print('ok')
