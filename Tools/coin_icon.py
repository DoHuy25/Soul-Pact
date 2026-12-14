# The gold icon (Assets/Resources/Castle/gold.png): a pile of coins drawn pixel by pixel, 22 x 20, saved at 2x.
# Usage: py -3 coin_icon.py <out.png> <zoom preview.png>
import sys; from PIL import Image
W,H=22,20
OUT=(74,34,10); DARK=(158,86,14); MID=(222,146,24); GOLD=(250,196,52); LIGHT=(255,230,120); SHINE=(255,252,214)
px={}
def put(x,y,c):
    if 0<=x<W and 0<=y<H: px[(x,y)]=c
def ell(cx,cy,rx,ry):
    return [(x,y) for y in range(H) for x in range(W) if ((x+0.5-cx)/rx)**2+((y+0.5-cy)/ry)**2<=1]
def front_coin(cx,cy,r):
    disc=set(ell(cx,cy,r,r)); inner=set(ell(cx,cy,r-2.2,r-2.2))
    for (x,y) in disc:
        d=(x+0.5-cx)-(y+0.5-cy)   # light from the upper left
        put(x,y, LIGHT if d<-r*0.6 else GOLD if d<r*0.4 else MID)
    for (x,y) in disc-inner: put(x,y, GOLD if (x+0.5-cx)+(y+0.5-cy)<0 else DARK)
    for (x,y) in inner:
        if any((x+dx,y+dy) not in inner for dx,dy in ((1,0),(0,1))) and (x+0.5-cx)+(y+0.5-cy)>-1: put(x,y,LIGHT)
        if any((x+dx,y+dy) not in inner for dx,dy in ((-1,0),(0,-1))) and (x+0.5-cx)+(y+0.5-cy)<1: put(x,y,DARK)
    for (x,y) in disc:
        if any((x+dx,y+dy) not in disc for dx,dy in ((1,0),(-1,0),(0,1),(0,-1))): put(x,y,OUT)
    # a star stamped in the middle, and a glint
    for dx,dy in ((0,0),(0,-1),(0,1),(-1,0),(1,0)): put(int(cx)+dx,int(cy)+dy,DARK if (dx,dy)!=(0,0) else MID)
    put(int(cx)-int(r*0.55),int(cy)-int(r*0.55),SHINE); put(int(cx)-int(r*0.55)+1,int(cy)-int(r*0.55),SHINE); put(int(cx)-int(r*0.55),int(cy)-int(r*0.55)+1,SHINE)
# the stack (back to front), then the standing coin in front
COIN=["...oooooooo...",
      ".oolllllllggo.",
      "olggggggggggmo",
      "odmgggggggmmdo",
      ".odmdmdmdmddo.",
      "...oooooooo..."]
CM={'o':OUT,'l':LIGHT,'g':GOLD,'m':MID,'d':DARK}
def flat(x0,y0):
    for j,row in enumerate(COIN):
        for i,ch in enumerate(row):
            if ch!='.': put(x0+i,y0+j,CM[ch])
for x0,y0 in ((8,13),(7,10),(8,7),(7,4),(8,1)): flat(x0,y0)   # bottom coin first: each covers the face of the one below
front_coin(6,13.5,6)
im=Image.new('RGBA',(W,H),(0,0,0,0))
for (x,y),c in px.items(): im.putpixel((x,y),c+(255,))
im.resize((W*2,H*2),Image.NEAREST).save(sys.argv[1])
bg=Image.new('RGBA',(W*12,H*12),(28,32,44,255)); bg.alpha_composite(im.resize((W*12,H*12),Image.NEAREST)); bg.save(sys.argv[2])
