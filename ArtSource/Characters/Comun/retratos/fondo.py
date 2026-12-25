import sys,os,numpy as np
from PIL import Image,ImageFilter
S,O=sys.argv[1:3]
C=dict(Tecnico=(176,120,30),Medico=(58,120,150),Investigador=(150,124,70),Explorador=(88,116,84),Comunicador=(36,140,134),Logistica=(74,98,160),Guardabosques=(120,104,62),Vigia=(146,78,44))
y,x=np.mgrid[0:640,0:512]; W=Image.new("RGB",(2048,320))
r=np.clip(1-np.hypot((x-256)/330,(y-250)/420),0,1)**1.25
for i,(n,c) in enumerate(C.items()):
    if not os.path.exists(f"{S}/r_{n}.png"): continue          # solo los que se hayan vuelto a fotografiar
    c=np.array(c,float); g=np.array((13,17,21))+(c-np.array((13,17,21)))*r[...,None]*.85
    g+=np.random.default_rng(i).normal(0,1.6,(640,512,1))
    a=Image.open(f"{S}/r_{n}.png").convert("RGBA"); b=Image.fromarray(np.clip(g,0,255).astype("uint8")).convert("RGBA"); b.alpha_composite(a)
    v=np.asarray(b.convert("RGB"),float); f=1-.55*np.clip((y-470)/170,0,1)[...,None]; b=Image.fromarray((v*f).astype("uint8"))
    b.save(f"{O}/Retrato_{n}.png"); W.paste(b.resize((256,320),3),(256*i,0))
W.save(S+"/ret.png")
