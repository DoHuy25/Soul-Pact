# Cuts the battle-card art out of the mockup hud_ref2.png (613 x 120): transparent outside the
# stone shapes, with the sample content (portrait, HP fill, "161", skill icons) wiped so the game
# can draw the real ones on top. Writes Resources/Castle/hud_*.png at the mockup's own pixel size.
import sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops

SRC = sys.argv[1] if len(sys.argv) > 1 else 'hud_ref2.png'
OUT = sys.argv[2] if len(sys.argv) > 2 else '.'
W, H = 613, 120
S = 4                                   # supersampling for the silhouette
ref = Image.open(SRC).convert('RGBA')

# ---- silhouette (traced on the mockup) ----
sil = Image.new('L', (W * S, H * S), 0)
d = ImageDraw.Draw(sil)
def poly(pts): d.polygon([(x * S, y * S) for x, y in pts], fill=255)

poly([(36, 4), (84, 4), (111, 31), (111, 81), (86, 108), (36, 108), (10, 81), (10, 31)])      # avatar frame
poly([(99, 17), (324, 17), (324, 99), (99, 99)])                                              # slab
poly([(322, 19), (606, 19), (606, 101), (322, 101)])                                          # skill block
poly([(321, 16), (326, 12), (350, 12), (333, 32), (323, 38), (321, 38)])                      # braces
poly([(321, 82), (333, 82), (352, 107), (326, 107), (321, 102)])
poly([(607, 16), (602, 12), (578, 12), (595, 32), (605, 38), (607, 38)])
poly([(607, 82), (595, 82), (576, 107), (602, 107), (607, 102)])
centres = [366, 431, 495, 560]
for cx in centres:
    poly([(cx, 12), (cx + 12, 23), (cx, 34), (cx - 12, 23)])                                  # gem
    poly([(cx - 23, 21), (cx + 23, 21), (cx + 19, 32), (cx - 19, 32)])                        # crown wings
    poly([(cx - 11, 88), (cx + 11, 88), (cx + 9, 106), (cx - 9, 106)])                        # rivet plate
alpha = sil.resize((W, H), Image.LANCZOS)

card = ref.copy()
card.putalpha(alpha)

# ---- wipe the sample content ----
def paint(img, box, color, shape='rect'):
    dd = ImageDraw.Draw(img)
    if shape == 'rect':
        dd.rectangle(box, fill=color)
    else:
        dd.polygon(box, fill=color)

HOLE = [(46, 27), (76, 27), (95, 42), (95, 74), (76, 87), (46, 87), (31, 74), (31, 42)]
paint(card, HOLE, (22, 30, 44, 255), 'poly')
WELL = (21, 20, 28, 255)
paint(card, (121, 47, 250, 68), WELL)                     # HP fill area
paint(card, (251, 47, 311, 68), (14, 15, 19, 255))        # number box
ICON_FILL = (33, 20, 26, 255)
slot_x = [337, 402, 466, 531]
for x in slot_x:
    paint(card, (x + 8, 38, x + 50, 82), ICON_FILL)
# the third crown in the mockup has an orange gem: give it the same blue one as the others
crown = ref.crop((centres[0] - 25, 9, centres[0] + 25, 35))
card.paste(crown, (centres[2] - 25, 9))
card.putalpha(alpha)
card.save(f'{OUT}/hud_card.png')

# ---- active card: warm glow around the silhouette ----
glow = alpha.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(1.2))
glow = ImageChops.subtract(glow, alpha)
gold = Image.new('RGBA', (W, H), (255, 214, 110, 255))
gold.putalpha(glow.point(lambda v: min(255, v * 2)))
on = Image.new('RGBA', (W, H), (0, 0, 0, 0))
on.alpha_composite(gold)
on.alpha_composite(card)
on.save(f'{OUT}/hud_card_on.png')

# ---- avatar mask (octagon of the portrait window) ----
bx0, by0, bx1, by1 = 31, 27, 96, 88
mask = Image.new('RGBA', (bx1 - bx0, by1 - by0), (0, 0, 0, 0))
ImageDraw.Draw(mask).polygon([(x - bx0, y - by0) for x, y in HOLE], fill=(255, 255, 255, 255))
mask.save(f'{OUT}/hud_avatar_mask.png')

# ---- HP fill (the red bar of the mockup) ----
ref.crop((122, 48, 250, 68)).save(f'{OUT}/hud_hp.png')

# ---- slot overlays: hidden normally, gold frame while it is the active / dragged skill ----
slot = Image.new('RGBA', (59, 59), (0, 0, 0, 0))
slot.save(f'{OUT}/hud_slot.png')
ring = Image.new('RGBA', (59, 59), (0, 0, 0, 0))
dd = ImageDraw.Draw(ring)
for k, a in enumerate((255, 200, 120, 60)):
    dd.rectangle((k, k, 58 - k, 58 - k), outline=(255, 214, 110, a))
ring.save(f'{OUT}/hud_slot_on.png')
print('ok')
