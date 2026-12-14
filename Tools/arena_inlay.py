# The ruins arena's inlaid circle (Assets/Sprites/Ruins/Inlay.png, ours): two rings of darker stone with diamond studs, on a 640 x 360 clear picture. Usage: py -3 arena_inlay.py <out.png>
import sys, math; from PIL import Image
W,H=640,360; CX,CY,RX,RY=320,292,262,60
LINE=(124,92,54,255); FILL=(176,146,96,255); STUD=(120,90,52,255); STUD_LIGHT=(226,204,150,255)
im=Image.new('RGBA',(W,H),(0,0,0,0)); px=im.load()
def r(x,y,rx,ry): return ((x+0.5-CX)/rx)**2+((y+0.5-CY)/ry)**2
skip=lambda x,y: y<252 and abs(x-CX)<104      # hidden under the altar's stairs anyway
for y in range(H):
    for x in range(W):
        if skip(x,y): continue
        for (rx,ry,tx,ty) in ((RX,RY,12,5),(46,11,6,2.5)):
            a=r(x,y,rx,ry); b=r(x,y,rx-tx,ry-ty)
            if a<=1 and b>1:
                ao=r(x,y,rx-1.5,ry-1.0); bi=r(x,y,rx-tx+1.5,ry-ty+1.0)
                px[x,y]=LINE if ao>1 or bi<=1 else FILL
for k in range(16):
    t=2*math.pi*k/16; x=int(round(CX+(RX-6)*math.cos(t))); y=int(round(CY+(RY-2.5)*math.sin(t)))
    if skip(x,y): continue
    for dx,dy in ((0,-2),(-1,-1),(0,-1),(1,-1),(-2,0),(-1,0),(0,0),(1,0),(2,0),(-1,1),(0,1),(1,1),(0,2)):
        px[x+dx,y+dy]=STUD
    px[x,y-1]=STUD_LIGHT; px[x-1,y]=STUD_LIGHT
im.save(sys.argv[1])
