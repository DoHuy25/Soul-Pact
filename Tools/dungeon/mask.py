import numpy as np, cv2
from PIL import Image
a=np.array(Image.open('ref.png').convert('RGB'))
H,W=a.shape[:2]
hsv=cv2.cvtColor(a,cv2.COLOR_RGB2HSV).astype(int)
m=np.zeros((H,W),np.uint8)
nodes=[(527,120),(857,118),(608,285),(775,285),(527,452),(692,452),(857,452),(527,615),(692,615),(857,615)]
for x,y in nodes: cv2.ellipse(m,(x,y+6),(64,70),0,0,360,255,-1)
cv2.ellipse(m,(692,100),(70,80),0,0,360,255,-1)      # flaming skull
cv2.circle(m,(692,706),44,255,-1)
m[12:40, 500:880]=np.maximum(m[12:40, 500:880], ((a[12:40,500:880,0].astype(int)-a[12:40,500:880,2])<40).astype(np.uint8)*255)                       # entrance orb
for p,q in [((692,580),(692,490)),((712,412),(765,318)),((790,318),(845,412)),((712,140),(772,252))]:
    cv2.line(m,p,q,255,60)
# chains: grey / teal pixels on the paper
paper=np.zeros((H,W),np.uint8); paper[22:712, 330:1016]=1
chain=((hsv[...,0]>=60)&(hsv[...,0]<=115)) | ((hsv[...,1]<70)&(hsv[...,2]>40)&(hsv[...,2]<200))
chain=chain&(paper>0)
chain=cv2.morphologyEx(chain.astype(np.uint8)*255, cv2.MORPH_OPEN, np.ones((3,3),np.uint8))
# keep only chain blobs that touch the node graph area (big connected components)
n,lab,st,_=cv2.connectedComponentsWithStats(chain)
keep=np.zeros_like(chain)
for i in range(1,n):
    if st[i,4]>400: keep[lab==i]=255
m=np.maximum(m,cv2.dilate(keep,np.ones((7,7),np.uint8)))
# glow: paper tinted teal (blue close to red) or hot orange, near the graph
rb=a[...,0].astype(int)-a[...,2].astype(int)
glow=((rb<38)|((hsv[...,1]>150)&(hsv[...,2]>170)))&(paper>0)
near=cv2.dilate(m,np.ones((41,41),np.uint8))>0
glow=glow&near
m=np.maximum(m,cv2.dilate(glow.astype(np.uint8)*255,np.ones((5,5),np.uint8)))
Image.fromarray(m).save('content_mask.png')
