import sys, os; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE)
from cuerpo import *
arm,body=load(HERE); J=retarget(arm,body); skin,eyes,brows=split(body)
for o in (skin,eyes,brows): P=verts(o); print(o.name,len(P),tris(o),P.min(0).round(3),P.max(0).round(3))
E_=verts(eyes); L=E_[E_[:,0]>0]; print("ojo",L.mean(0).round(4),L.min(0).round(4),L.max(0).round(4))
W,n=weights(skin); hd=W[:,[i for i,x in enumerate(n) if x in("SW_Head","SW_Neck")]].sum(1)>.5; print("cabeza verts",hd.sum()); print({k:[round(c,3) for c in v] for k,v in J.items() if "Right" not in k and "Fing" not in k and "Ind" not in k and "Thu" not in k})
