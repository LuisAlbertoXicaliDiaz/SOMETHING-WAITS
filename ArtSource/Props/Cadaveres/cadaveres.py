"""Los muertos del Nido y de Contención (usuario, 2027-01-01: «mejores cadáveres»). Salen de los cuerpos del personal (ArtSource/Characters/Personal), posados aquí; el pelo se
esculpe de sus propios mechones y la resina del nido, encima.
  Autopsia   el ayudante, boca arriba en la mesa, abierto: algo ha hecho sitio dentro      (origen: la tabla, bajo la cadera; la cabeza hacia +y)
  Sentado    el químico, contra la pared, con la mano en la herida                          (origen: el suelo, espalda en y=0)
  Pared      la doctora, pegada a la pared por la resina, con los brazos abiertos            (origen: el suelo, pared en y=0)
  Arrastrado el guardia, boca abajo, con la espalda abierta a zarpazos                       (origen: el suelo, bajo la cadera; los brazos hacia -y)
  Colgado    el mozo, cabeza abajo, saliendo del capullo                                     (origen: el techo)
blender -b --python cadaveres.py -- [mirar] <cuál> <carpeta de este archivo>    Salen en salida/Cad_<cuál>.bin y Art/Models/Cad_<cuál>/. Metros (Unity: x, z, y)."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/.."]
import bpy,bmesh,numpy as np
from mathutils import Vector,Matrix
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; WHICH=next(a for a in A_ if a!="mirar"); SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print(f"[{WHICH.upper()} %5.1f]"%(time.time()-T0),*a,flush=True)
WHO=dict(Autopsia="Ayudante",Sentado="Quimico",Pared="Doctora",Arrastrado="Guardia",Colgado="Mozo")[WHICH]
ROOT=HERE_+"/../../.."; TEX=ROOT+f"/Assets/_Project/Art/Characters/Personal/T_{WHO}_"
bpy.ops.wm.open_mainfile(filepath=ROOT+f"/ArtSource/Characters/Personal/PE_{WHO}.blend")
from campo import Field,noise
sc=bpy.context.scene; arm=bpy.data.objects["Armature"]; pb=arm.pose.bones; dg=lambda: bpy.context.evaluated_depsgraph_get(); arm.animation_data_clear()
for b in pb: b.matrix_basis=Matrix()
for o in list(bpy.data.objects):
    if o.type in("CAMERA","LIGHT"): bpy.data.objects.remove(o)
bpy.context.view_layer.update()
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1))
def head(n): return (arm.matrix_world@pb["SW_"+n].matrix).translation
def turn(n,axis,deg):
    b=pb["SW_"+n]; M=arm.matrix_world@b.matrix; p=M.translation.copy(); b.matrix=arm.matrix_world.inverted()@Matrix.Translation(p)@Matrix.Rotation(math.radians(deg),4,Vector(axis))@Matrix.Translation(-p)@M; bpy.context.view_layer.update()
def aim(n,child,to): q=(head(child)-head(n)).rotation_difference(Vector(to)); turn(n,q.axis,math.degrees(q.angle))
def place(at): r=pb["SW_Hips"]; M=arm.matrix_world@r.matrix; M.translation=Vector(at); r.matrix=arm.matrix_world.inverted()@M; bpy.context.view_layer.update()
def reach(sd,to,pole):
    to=Vector(to); a=head(sd+"UpperArm"); l1=(head(sd+"LowerArm")-a).length; l2=(head(sd+"Hand")-head(sd+"LowerArm")).length; d=to-a; D=min(d.length,(l1+l2)*.995); u=d.normalized(); q=(Vector(pole)-u*Vector(pole).dot(u)).normalized(); c=(l1*l1+D*D-l2*l2)/(2*l1*D); e=a+u*l1*c+q*l1*math.sqrt(max(0,1-c*c)); aim(sd+"UpperArm",sd+"LowerArm",e-a); aim(sd+"LowerArm",sd+"Hand",a+u*D-e)
def curl(s,k,down):
    """Cierra los dedos hacia donde se diga."""
    for i,(a,b) in enumerate((("1","2"),("2","3"))):
        for g in("Index","Fingers"): h=(head(s+g+b)-head(s+g+a)).normalized(); aim(s+g+a,s+g+b,(h+Vector(down)*(k*(1+.7*i))).normalized())
def face(grito=0.,parpadeo=0.,miedo=0.):
    for o in bpy.data.objects:
        if o.type=="MESH" and o.data.shape_keys:
            for k,v in(("Grito",grito),("Parpadeo",parpadeo),("Miedo",miedo)):
                if k in o.data.shape_keys.key_blocks: o.data.shape_keys.key_blocks[k].value=v
X,Y,Z_=(1,0,0),(0,1,0),(0,0,1); WEBS=[]; BLOOD=[]; EGGS=[]
# ================= Posturas =================
if WHICH=="Autopsia":
    turn("Hips",X,-90); place((0,0,.125)); face(.75,.35,.4)
    turn("Chest",X,4); turn("Neck",X,6); turn("Head",X,-16); turn("Head",Y,-38)
    aim("LeftUpperLeg","LeftLowerLeg",(.10,-1,-.035)); aim("LeftLowerLeg","LeftFoot",(.02,-1,-.03)); aim("RightUpperLeg","RightLowerLeg",(-.15,-1,-.03)); aim("RightLowerLeg","RightFoot",(-.02,-1,-.045)); turn("LeftFoot",Y,34); turn("RightFoot",Y,-40); turn("LeftFoot",X,18); turn("RightFoot",X,14)
    aim("RightUpperArm","RightLowerArm",(-.42,-.90,-.10)); aim("RightLowerArm","RightHand",(.10,-1,.02)); aim("RightHand","RightFingers1",(.1,-1,-.10)); curl("Right",.35,(0,0,-1))
    aim("LeftUpperArm","LeftLowerArm",(.93,-.34,-.13)); aim("LeftLowerArm","LeftHand",(.16,-.10,-1)); aim("LeftHand","LeftFingers1",(.04,-.05,-1)); curl("Left",.25,(-.6,0,-.2))
elif WHICH=="Sentado":
    place((0,-.20,.105)); turn("Hips",X,-17); turn("Hips",Y,-5); turn("Spine",X,6); turn("Chest",X,9); turn("Chest",Y,-7); turn("Neck",X,-6); turn("Head",X,-12); turn("Head",Y,-17); turn("Head",Z_,24); face(.45,.55,.7)
    aim("LeftUpperLeg","LeftLowerLeg",(.28,-.72,.62)); aim("LeftLowerLeg","LeftFoot",(.14,-.55,-.82)); aim("RightUpperLeg","RightLowerLeg",(-.22,-1,.03)); aim("RightLowerLeg","RightFoot",(-.06,-1,-.09)); turn("RightFoot",X,-10); turn("RightFoot",Y,-36)
    reach("Right",(-.02,-.40,.30),(-.8,.2,-.3)); aim("RightHand","RightFingers1",(.95,-.10,-.18)); curl("Right",.30,(.1,.9,0)); reach("Left",(.46,-.36,.055),(.5,.6,.2)); aim("LeftHand","LeftFingers1",(.55,-.80,-.05)); curl("Left",.5,(0,.1,.9))
elif WHICH=="Pared":
    place((0,-.17,1.10)); turn("Hips",X,-3); turn("Spine",X,-3); turn("Chest",X,10); turn("Neck",X,26); turn("Head",X,30); turn("Head",Y,13); turn("Head",Z_,-16); face(.35,.75,.3)
    aim("LeftUpperLeg","LeftLowerLeg",(.16,.02,-1)); aim("LeftLowerLeg","LeftFoot",(-.10,.13,-1)); aim("RightUpperLeg","RightLowerLeg",(-.10,-.20,-1)); aim("RightLowerLeg","RightFoot",(.02,.30,-1)); [turn(s+"Foot",X,38) for s in("Left","Right")]
    aim("LeftUpperArm","LeftLowerArm",(.90,.10,.34)); aim("LeftLowerArm","LeftHand",(.62,.06,.80)); aim("LeftHand","LeftFingers1",(.7,-.15,.3)); curl("Left",.5,(.2,-.5,-.8)); aim("RightUpperArm","RightLowerArm",(-.93,.06,.02)); aim("RightLowerArm","RightHand",(-.80,.10,-.52)); aim("RightHand","RightFingers1",(-.4,-.25,-.85)); curl("Right",.4,(.3,-.6,0))
elif WHICH=="Arrastrado":
    turn("Hips",X,90); place((0,0,.115)); turn("Spine",X,-4); turn("Chest",X,-5); turn("Neck",X,-8); turn("Head",X,-8); turn("Head",Y,62); face(.85,.15,.9)
    aim("LeftUpperLeg","LeftLowerLeg",(.14,1,-.05)); aim("LeftLowerLeg","LeftFoot",(.03,1,-.02)); aim("RightUpperLeg","RightLowerLeg",(-.62,.62,-.02)); aim("RightLowerLeg","RightFoot",(.35,.95,-.03)); [turn(s+"Foot",X,62) for s in("Left","Right")]
    reach("Left",(.20,-1.02,.045),(.9,-.2,.1)); aim("LeftHand","LeftFingers1",(.05,-1,-.03)); curl("Left",.55,(0,0,-1)); reach("Right",(-.36,-.74,.045),(-.9,.3,.1)); aim("RightHand","RightFingers1",(-.05,-1,-.02)); curl("Right",.7,(0,0,-1))
elif WHICH=="Colgado":
    turn("Hips",Y,180); place((0,0,-1.12)); turn("Spine",X,7); turn("Chest",X,8); turn("Neck",X,14); turn("Head",X,16); turn("Head",Z_,18); face(1.,.10,1.)
    aim("LeftUpperLeg","LeftLowerLeg",(.02,-.12,1)); aim("LeftLowerLeg","LeftFoot",(-.03,.20,1)); aim("RightUpperLeg","RightLowerLeg",(-.01,.05,1)); aim("RightLowerLeg","RightFoot",(.05,.12,1)); [turn(s+"Foot",X,-50) for s in("Left","Right")]
    aim("LeftUpperArm","LeftLowerArm",(.24,-.16,-1)); aim("LeftLowerArm","LeftHand",(.02,-.22,-1)); aim("LeftHand","LeftFingers1",(-.05,-.12,-1)); curl("Left",.25,(0,-1,0)); aim("RightUpperArm","RightLowerArm",(-.34,-.02,-1)); aim("RightLowerArm","RightHand",(.16,-.34,-1)); aim("RightHand","RightFingers1",(.05,-.05,-1)); curl("Right",.35,(.3,-1,0))
if "huesos" in os.environ.get("VER",""): [print("@",b.name[3:],[round(x,3) for x in head(b.name[3:])]) for b in pb]
MESH={o.name:o for o in bpy.data.objects if o.type=="MESH"}
def V(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("co",a); return a.reshape(-1,3).astype(float)
def Nv(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("normal",a); return a.reshape(-1,3).astype(float)
def setV(o,v): o.data.vertices.foreach_set("co",np.asarray(v,np.float32).ravel()); o.data.update()
def rest(n): o=MESH[n]; a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("co",a); return a.reshape(-1,3).astype(float)
def bake_pose(o): me=bpy.data.meshes.new_from_object(o.evaluated_get(dg())); me.transform(o.matrix_world); n=bpy.data.objects.new("M_"+o.name,me); bpy.context.collection.objects.link(n); return n
def groups(o,*names):
    ix=[o.vertex_groups[n].index for n in names if n in o.vertex_groups]; w=np.zeros(len(o.data.vertices))
    for v in o.data.vertices: w[v.index]=sum(g.weight for g in v.groups if g.group in ix)
    return w
B_={n:bake_pose(o) for n,o in MESH.items()}
for o in MESH.values(): o.hide_render=True
skin,cloth,shoes,eyes=(B_[n] for n in("Piel","Ropa","Zapatos","Ojos")); coat=B_.get("Bata"); body=[o for o in(skin,cloth,shoes,coat) if o]
say("lo más bajo",[round(V(o)[:,2].min(),3) for o in body],"fondo",[round(V(o)[:,1].max(),3) for o in body])
def squash(o,axis,limit,sign=1,k=.03):
    """La carne y la tela se aplastan contra lo que las sostiene: nada lo atraviesa."""
    v=V(o); q=(v[:,axis]-limit)*sign; v[:,axis]=np.where(q<k,limit+sign*k*np.exp(np.clip((q-k)/k,-50,0)),v[:,axis]); setV(o,v)
def drop(o,keep):
    bm=bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not keep[v.index]],context="VERTS"); bm.to_mesh(o.data); bm.free()
def settle(o,gravity=(0,0,-1),amount=.5,near=None):
    """La tela suelta cede: arrugas grandes y pequeñas."""
    v,n=V(o),Nv(o); v+=n*(.010*(noise(v*[1,1,1],13,3)-.5)+.006*(noise(v+7,36,2)-.5))[:,None]; setV(o,v)
for o in(cloth,coat):
    if o: settle(o)
if WHICH=="Autopsia":
    for o in body:                                                                          # el brazo que cuelga, no: solo lo que está sobre la tabla (media anchura, 0,37)
        v=V(o); on=np.abs(v[:,0])<.36; w=v.copy(); q=v[:,2]; w[:,2]=np.where(q<.03,.03*np.exp(np.clip((q-.03)/.03,-50,0)),q); setV(o,np.where(on[:,None],w,v))
elif WHICH=="Sentado": [(squash(o,2,0.),squash(o,1,0.,-1)) for o in body]
elif WHICH=="Pared": [squash(o,1,-.012,-1) for o in body]
elif WHICH=="Arrastrado": [squash(o,2,0.) for o in body]
# Debajo de la ropa no hace falta piel: cabeza, cuello, manos y lo que asome.
need=groups(MESH["Piel"],"SW_Neck","SW_Head",*("SW_"+s+n+k for s in("Left","Right") for n,ks in(("LowerArm",("",)),("Hand",("",)),("Index","123"),("Fingers","123"),("Thumb","123")) for k in ks))
if WHO=="Mozo": need=np.maximum(need,groups(MESH["Piel"],"SW_LeftUpperArm","SW_RightUpperArm"))
keep_skin=need>.10
# ================= Pelo: los mechones, hechos volumen =================
hv=V(B_["Pelo"]); nh=head("Head"); hi,lo=hv.max(0)+.03,hv.min(0)-.03; f=Field(lo,hi,.0045 if LOOK else .0030); rng=np.random.default_rng(4); pick=hv if len(hv)<2400 else hv[rng.choice(len(hv),2400,False)]
for p in pick: f.ell(p,(.0062 if len(hv)<3000 else .0105,)*3,.009 if len(hv)<3000 else .014)
for e in B_["Pelo"].data.edges:
    if len(hv)<1500: a,b=hv[e.vertices[0]],hv[e.vertices[1]]; f.cone(a,b,.0060,.0060,.008)
g3=np.stack(np.meshgrid(*[np.arange(f.n[i])*f.h+f.lo[i] for i in range(3)],indexing="ij"),-1).reshape(-1,3); f.D+=((np.abs(noise(g3*[1,1,.30],210,2)-.5)*2-.3)*.0065+(noise(g3,46,2)-.5)*.007).reshape(f.n).astype(np.float32); hair=f.mesh("Cabello",smooth=1); say("pelo",len(hair.data.vertices))
# ================= Lo que le han hecho =================
H_=.0050 if LOOK else .0032; RES=[]; FLESH=[]; rng=np.random.default_rng(17)
def strand(f,a,b,r,sag=(0,0,-.05),k=.016,n=13,wob=.02):
    """Un cordón de resina: cuelga, engorda en los anclajes y nunca es recto."""
    a,b=np.array(a,float),np.array(b,float); t=np.linspace(0,1,n); s_=np.sin(t*math.pi); q=a+(b-a)*t[:,None]+np.array(sag)*s_[:,None]; side=rng.normal(size=3); q+=side*(np.sin(t*2*math.pi+rng.uniform(0,6))*s_*wob)[:,None]; f.path(list(q),r*(1+1.5*np.abs(2*t-1)**3)*(.8+.4*rng.random(n)),k)
def rough(f,amp,scale):
    g=np.stack(np.meshgrid(*[np.arange(f.n[i])*f.h+f.lo[i] for i in range(3)],indexing="ij"),-1).reshape(-1,3); f.D+=((noise(g,scale,3)-.5)*amp).reshape(f.n).astype(np.float32)
def nearest(o,c,r): v=V(o); return v[np.linalg.norm(v-np.array(c),axis=1)<r]
if WHICH=="Autopsia":
    c=(head("Spine")+head("Chest"))/2; c=np.array((c.x,c.y+.085,0)); top=V(cloth)[np.hypot(*(V(cloth)[:,:2]-c[:2]).T)<.12][:,2].max(); c[2]=top-.020; say("herida",c.round(3)); RX,RY=.078,.150
    for o in(cloth,coat,skin):
        v=V(o); e=((v[:,0]-c[0])/(RX*1.10))**2+((v[:,1]-c[1])/(RY*1.06))**2; cut=(e<.80+.35*(noise(v,26,2)-.5))&(v[:,2]>c[2]-.085); (drop(o,~cut) if o is not skin else None)
        if o is skin: keep_skin&=~cut
    f=Field((c[0]-.20,c[1]-.28,c[2]-.16),(c[0]+.20,c[1]+.28,c[2]+.10),H_*.8); f.ell(c+[0,0,-.030],(RX+.020,RY+.020,.062),.01); f.ell(c+[0,0,.014],(RX-.004,RY-.004,.088),.006,True)   # el cuenco, con el borde vuelto
    for a in np.linspace(0,2*math.pi,90)[:-1]+rng.uniform(-.03,.03,89): w_=.5+.5*math.sin(a*3+1)+.6*rng.random(); f.ell(c+[math.cos(a)*(RX+.004+.010*w_),math.sin(a)*(RY+.004+.010*w_),.006+.006*rng.random()],(.010+.007*rng.random(),.010+.007*rng.random(),.005+.005*rng.random()),.009)   # el borde, desgarrado
    rough(f,.007,48); FLESH.append(("Herida",f.mesh("Herida",smooth=0),c))
    f=Field((c[0]-.20,c[1]-.28,c[2]-.16),(c[0]+.20,c[1]+.28,c[2]+.14),H_*.7)
    for k in range(5):                                                                       # costillas partidas, abiertas a los dos lados
        y=c[1]+.110-.040*k
        for s in(-1,1): L=rng.uniform(.55,1.); f.path([np.array((c[0]+s*(RX+.006),y,c[2]-.030)),np.array((c[0]+s*(RX+.010),y-.004,c[2]+.018)),np.array((c[0]+s*(RX-.006),y-.012,c[2]+.018+.040*L)),np.array((c[0]+s*(RX-.006-.030*L),y-.018,c[2]+.018+.058*L))],[.0066,.0062,.0052,.0026],.003,False,.8)
    FLESH.append(("Costillar",f.mesh("Costillar",smooth=0),c))
    f=Field((c[0]-.13,c[1]-.22,c[2]-.10),(c[0]+.13,c[1]+.22,c[2]+.08),H_*.8)                  # dentro: un racimo de huevos del nido entre cordones
    for k in range(13): a=rng.uniform(0,2*math.pi); d=math.sqrt(rng.random()); r=rng.uniform(.014,.028); q=c+[math.cos(a)*d*RX*.60,math.sin(a)*d*RY*.72,-.050+.026*(1-d)]; f.ell(q,(r,r*1.15,r*.95),.006); EGGS.append(tuple(q))
    for k in range(16): a=rng.uniform(0,2*math.pi); b=a+rng.uniform(1.6,3.6); strand(f,c+[math.cos(a)*RX*.9,math.sin(a)*RY*.9,-.010],c+[math.cos(b)*RX*.9,math.sin(b)*RY*.9,-.012],.0046,(0,0,-.030),.010,9,.010)
    FLESH.append(("Nidada",f.mesh("Nidada",smooth=1),c)); BLOOD+=[(tuple(c),.10,.34),(tuple(c+[.20,-.10,-.06]),.05,.22)]
elif WHICH=="Sentado":
    w=(head("RightHand")+head("RightFingers2"))/2; c=np.array(w)+[.035,.03,-.005]; BLOOD+=[(tuple(c),.07,.30),(tuple(c+[0,-.06,-.14]),.05,.24),(tuple(np.array(head("Neck"))+[.05,-.09,-.06]),.02,.16)]
elif WHICH=="Arrastrado":
    c=np.array((head("Chest")+head("Spine"))/2); c[2]=.24; BLOOD+=[(tuple(c),.08,.36),((.0,.45,.10),.05,.30)]
    f=Field((c[0]-.24,c[1]-.30,.08),(c[0]+.24,c[1]+.34,.42),H_*.8); vb=V(cloth); 
    for k in range(4):                                                                        # cuatro surcos: la tela abierta y la carne debajo
        x0=-.105+.062*k; pts=[]
        for t in np.linspace(0,1,9):
            x=x0+.050*t-.02*math.sin(t*3); y=c[1]-.17+.40*t; nb=vb[np.hypot(vb[:,0]-x,vb[:,1]-y)<.03]; z=nb[:,2].max() if len(nb) else .2; pts.append((x,y,z))
        q=np.array(pts); wid=np.sin(np.linspace(.12,1,9)*math.pi*.95)*.013+.003; f.path(list(q+[0,0,-.020]),wid*1.50,.008); f.path(list(q+[0,0,.000]),wid*.85,.005,True)
        v=V(cloth); d=np.min(np.linalg.norm(v[:,None,:2]-q[None,:,:2],axis=2)-wid[None]*.9,axis=1); drop(cloth,~((d<-.004)&(v[:,2]>.14)))
    rough(f,.004,60); FLESH.append(("Zarpazos",f.mesh("Zarpazos",smooth=0),c))
if WHICH in("Pared","Colgado"):
    f=None
if WHICH=="Pared":
    f=Field((-1.05,-.48,.02),(1.05,.03,2.35),H_*1.35)
    w_=lambda x,z: np.array((x,.008,z)); hp,ch=np.array(head("Hips")),np.array(head("Chest"))
    w0,(X_,Y2,Z2)=f.win((-1.05,-.10,.02),(1.05,.03,2.35)); S_=f.D[w0].shape; xx,zz=np.broadcast_to(X_,S_)[:,0,:],np.broadcast_to(Z2,S_)[:,0,:]; q_=np.stack([xx.ravel(),0*xx.ravel(),zz.ravel()],1)     # la costra de la pared: gruesa detrás del cuerpo, a jirones por fuera
    far=np.hypot(q_[:,0]/.78,(q_[:,2]-1.18)/.98); arms=np.minimum.reduce([np.linalg.norm(q_[:,[0,2]]-np.array(head(n))[[0,2]],axis=1) for n in("LeftHand","LeftLowerArm","RightHand","RightLowerArm")]); far=np.minimum(far,arms/.26); web_=np.abs(noise(q_,7,4)-.5)*2; T_=.060*ss(1.0,.25,far)*(.35+1.1*noise(q_,5,3))+.022*ss(.30,.02,web_)*ss(1.30,.75,far)-.012*ss(.75,1.15,far); T_=T_.reshape(xx.shape)[:,None,:]; f.put(w0,(-(Y2-.004)-T_).astype(np.float32)*.8,.010)
    for s,sd in((1,"Left"),(-1,"Right")):                                                     # muñecas, codos y tobillos, tragados por la pared
        for n,r in((sd+"Hand",.046),(sd+"LowerArm",.056),(sd+"Foot",.052)):
            p=np.array(head(n)); [strand(f,p+[rng.uniform(-.04,.04),-.045+.03*rng.random(),rng.uniform(-.05,.05)],w_(p[0]+math.cos(a)*rng.uniform(.10,.26),p[2]+math.sin(a)*rng.uniform(.10,.26)),rng.uniform(.0035,.0075),(0,-.012,-.012),.014) for a in rng.uniform(0,2*math.pi,15)]; f.ell(p+[0,.05,0],(r*1.1,.046,r*1.1),.04)
    for k in range(34): z=rng.uniform(.55,1.48); s=rng.choice((-1,1)); strand(f,(s*rng.uniform(.0,.13),-.30+.06*rng.random(),z+rng.uniform(-.06,.06)),w_(s*rng.uniform(.28,.72),z+rng.uniform(-.34,.34)),rng.uniform(.0028,.0075),(0,-.02,-.03),.012)   # por delante del vientre y del pecho
    for k in range(13): z=.60+.065*k+rng.uniform(-.03,.03); strand(f,w_(-rng.uniform(.26,.42),z+rng.uniform(-.14,.14)),w_(rng.uniform(.26,.42),z+rng.uniform(-.14,.14)),rng.uniform(.0035,.0080),(0,-.340,-.02),.014,19,.016)
    for k in range(70): a=rng.uniform(0,2*math.pi); d=rng.uniform(.25,1.0); p=w_(math.cos(a)*d*.95,1.18+math.sin(a)*d*1.02); q=w_(p[0]+rng.uniform(-.28,.28),p[2]+rng.uniform(-.34,.22)); strand(f,p,q,rng.uniform(.0035,.0085),(0,-.030-.03*rng.random(),0),.016)
    for k in range(16): x=rng.uniform(-.6,.6); z=rng.uniform(.5,1.9); strand(f,(x,-.035,z),(x+rng.uniform(-.03,.03),-.045-.05*rng.random(),z-rng.uniform(.12,.36)),.0045,(0,0,0),.009)     # goterones
    rough(f,.006,40); RES.append(f.mesh("Resina",smooth=1)); BLOOD+=[(tuple(ch+[0,-.16,-.02]),.04,.22)]
elif WHICH=="Colgado":
    f=Field((-.36,-.36,-1.62),(.36,.36,.02),H_*1.35); prof=[(0,.050),(-.10,.040),(-.22,.070),(-.40,.150),(-.62,.205),(-.85,.225),(-1.06,.215),(-1.22,.190)]
    for (a,ra),(b,rb) in zip(prof[:-1],prof[1:]): f.cone((.012*math.sin(a*9),.010*math.cos(a*7),a),(.012*math.sin(b*9),.010*math.cos(b*7),b),ra,rb,.05)
    f.cone((0,0,-.55),(0,0,-1.60),.150,.196,.02,True); f.ell((0,-.02,-1.34),(.185,.190,.20),.03,True)            # hueco: por ahí asoma
    for k in range(30): a=rng.uniform(0,2*math.pi); z=rng.uniform(-1.15,-.05); r=np.interp(-z,[-q[0] for q in prof],[q[1] for q in prof])+.004; b=a+rng.uniform(.8,2.6)*rng.choice((-1,1)); z2=z-rng.uniform(.05,.35); r2=np.interp(-z2,[-q[0] for q in prof],[q[1] for q in prof])+.004; f.path([(math.cos(a+(b-a)*t)*(r+(r2-r)*t),math.sin(a+(b-a)*t)*(r+(r2-r)*t),z+(z2-z)*t) for t in np.linspace(0,1,13)],rng.uniform(.006,.013),.016)
    for k in range(22): a=k*2*math.pi/22+rng.uniform(-.1,.1); r=.190; L=rng.uniform(.06,.34); strand(f,(math.cos(a)*r,math.sin(a)*r,-1.20),(math.cos(a)*r*rng.uniform(.75,1.05),math.sin(a)*r*rng.uniform(.75,1.05),-1.22-L),.0075,(0,0,0),.014,9,.012)                                                        # el borde, deshilachado
    for k in range(7): a=rng.uniform(0,2*math.pi); strand(f,(math.cos(a)*.05,math.sin(a)*.05,-.16),(math.cos(a)*rng.uniform(.16,.34),math.sin(a)*rng.uniform(.16,.34),-.004),.012,(0,0,-.02),.03)
    for n in("LeftLowerArm","RightHand","Neck"): p=np.array(head(n)); [strand(f,p+[rng.uniform(-.05,.05),rng.uniform(-.06,.0),rng.uniform(-.06,.06)],(math.cos(a)*.17,math.sin(a)*.17,-1.24),.0050,(0,0,-.03),.012) for a in rng.uniform(0,2*math.pi,4)]
    rough(f,.010,30); RES.append(f.mesh("Resina",smooth=1)); BLOOD+=[(tuple(np.array(head("Neck"))+[0,-.05,.06]),.03,.20),(tuple(np.array(head("Head"))+[0,-.06,-.06]),.02,.13)]
if WHICH=="Colgado":                                                                          # dentro del capullo no hay nada que dibujar
    for o in(cloth,shoes): drop(o,V(o)[:,2]<-.98)
drop(skin,keep_skin); say("esculpido",[len(o.data.vertices) for o in RES],[len(o.data.vertices) for _,o,_ in FLESH])
# ================= Materiales =================
def mat(o,base,rough_=.8,tex=None,dirt=.5,blood=0.,pale=0.,scale=30.,wet=0.,kind=None,metal=0.,centre=None):
    m=bpy.data.materials.new("m_"+o.name); m.use_nodes=True; t=m.node_tree; N=t.nodes; L=t.links.new; b=next(x for x in N if x.type=="BSDF_PRINCIPLED"); co=N.new("ShaderNodeTexCoord").outputs["Object"]
    def mix(a,c,f,mode="MIX"):
        x=N.new("ShaderNodeMixRGB"); x.blend_type=mode
        for i,q in((0,f),(1,a),(2,c)):
            if hasattr(q,"node"): L(q,x.inputs[i])
            else: x.inputs[i].default_value=q if i==0 else (*q,1)
        return x.outputs[0]
    def grain(s,lo,hi,det=5):
        x=N.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value=s; x.inputs["Detail"].default_value=det; L(co,x.inputs["Vector"]); r=N.new("ShaderNodeMapRange"); r.inputs[1].default_value=lo; r.inputs[2].default_value=hi; L(x.outputs[0],r.inputs[0]); return r.outputs[0]
    def ball(c,r0,r1):
        x=N.new("ShaderNodeVectorMath"); x.operation="DISTANCE"; L(co,x.inputs[0]); x.inputs[1].default_value=c; r=N.new("ShaderNodeMapRange"); r.inputs[1].default_value=r1; r.inputs[2].default_value=r0; L(x.outputs["Value"],r.inputs[0]); return r.outputs[0]
    def op(a,c,w="MULTIPLY"):
        x=N.new("ShaderNodeMath"); x.operation=w; x.use_clamp=True
        for i,q in enumerate((a,c)):
            if hasattr(q,"node"): L(q,x.inputs[i])
            else: x.inputs[i].default_value=q
        return x.outputs[0]
    if tex: i=N.new("ShaderNodeTexImage"); i.image=bpy.data.images.load(TEX+tex+".png",check_existing=True); u=N.new("ShaderNodeUVMap"); u.uv_map="Orig"; L(u.outputs[0],i.inputs[0]); c=mix(i.outputs[0],base,1.,"MULTIPLY")
    else: c=mix(base,tuple(x*1.45 for x in base),grain(scale,.35,.7))
    if pale: h=N.new("ShaderNodeHueSaturation"); h.inputs["Saturation"].default_value=1-pale; h.inputs["Value"].default_value=.62; L(c,h.inputs["Color"]); c=mix(h.outputs[0],(.20,.19,.155),.42); c=mix(c,(.115,.070,.085),op(grain(8,.48,.66),.65)); c=mix(c,(.060,.075,.085),op(op(grain(5,.47,.53),grain(5,.59,.53)),.55))   # livor y venas
    c=mix(c,(.085,.070,.050),op(grain(6,.42,.70),dirt)); ro=op(rough_,0,"ADD")
    if kind=="flesh": c=mix((.045,.006,.005),(.165,.022,.016),grain(22,.38,.66)); c=mix(c,(.34,.24,.15),op(grain(60,.64,.76),.35)); ro=op(.26,op(grain(40,.3,.7),.25),"ADD")
    if kind=="ribs": c=mix((.56,.47,.33),(.20,.030,.020),op(grain(16,.46,.62),.75)); c=mix(c,(.10,.010,.008),op(grain(40,.52,.68),.8)); ro=op(.30,op(grain(40,.3,.7),.25),"ADD")
    if kind=="eggs": c=mix((.34,.085,.040),(.52,.26,.14),grain(18,.40,.65)); c=mix(c,(.10,.012,.010),op(grain(34,.52,.66),.8)); ro=op(.16,op(grain(40,.3,.7),.15),"ADD")
    if kind=="resin": c=mix((.016,.010,.008),(.066,.036,.022),grain(12,.36,.66)); c=mix(c,(.19,.115,.066),op(grain(44,.58,.74),.5)); ro=op(.20,op(grain(30,.3,.7),.30),"ADD")
    if blood:
        w=None
        for k,(p,a,z) in enumerate(BLOOD): q=op(ball(p,a,z),grain(11+4*k,.30,.47)); w=q if w is None else op(w,q,"MAXIMUM")
        if w is not None: c=mix(c,(.070,.006,.004),op(w,blood)); c=mix(c,(.020,.004,.003),op(op(w,grain(24,.45,.62)),blood*.8)); ro=mix((rough_,)*3,(.34,)*3,op(w,blood))
    fin=N.new("ShaderNodeMixRGB"); fin.name="TONO"; fin.inputs[0].default_value=0; L(c,fin.inputs[1]); k=N.new("ShaderNodeCombineColor"); k.name="BRILLO"; k.inputs[0].default_value=metal; L(ro,k.inputs[1]); L(fin.outputs[0],b.inputs["Base Color"]); L(ro,b.inputs["Roughness"]); b.inputs["Metallic"].default_value=metal
    x=N.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value=scale*9; L(co,x.inputs["Vector"]); u=N.new("ShaderNodeBump"); u.inputs["Strength"].default_value=.35; u.inputs["Distance"].default_value=.0010; L(x.outputs[0],u.inputs["Height"]); L(u.outputs[0],b.inputs["Normal"]); o.data.materials.clear(); o.data.materials.append(m)
for o in list(B_.values()): o.data.uv_layers[0].name="Orig"
HAIR={"Ayudante":(.060,.036,.020),"Quimico":(.014,.012,.012),"Doctora":(.016,.013,.013),"Guardia":(.018,.015,.014),"Mozo":(.014,.012,.012)}[WHO]
mat(skin,(1,1,1),.55,"Piel",.30,1.,.60,60); mat(cloth,(.62,.64,.66),.86,"Ropa",.55,1.); mat(shoes,(.55,.5,.45),.6,"Zapatos",.7); mat(eyes,(.62,.60,.55),.22,"Ojos",0); mat(hair,HAIR,.55,None,.25,.6,0,90)
if coat: mat(coat,(.70,.69,.62),.88,"Bata",.60,1.)
teeth=B_["Dientes"]; tongue=B_["Lengua"]; mat(teeth,(.55,.48,.34),.35,"Dientes",.3,.5); mat(tongue,(.40,.25,.25),.35,"Lengua",.2)
PIECES=[]
def piece(o,goal):
    if len(o.data.polygons)==0: return
    PIECES.append(("Cuerpo",o,goal)); o.data.polygons.foreach_set("use_smooth",np.ones(len(o.data.polygons),bool))
piece(skin,4200); piece(cloth,1900); piece(shoes,700); piece(eyes,160); piece(hair,900); piece(teeth,260); piece(tongue,60)
if coat: piece(coat,2600)
for n,o,c in FLESH: mat(o,(.2,.03,.02),.3,None,.1,0,0,50,kind={"Costillar":"ribs","Nidada":"eggs"}.get(n,"flesh"),centre=tuple(c)); piece(o,{"Costillar":1300,"Nidada":1700,"Herida":1700}.get(n,1300))
for o in RES: mat(o,(.05,.02,.015),.3,None,0,0,0,40,kind="resin"); piece(o,5200)
for o in list(bpy.data.objects):
    if o.type=="MESH" and o not in[p[1] for p in PIECES]: o.hide_render=True
say("piezas",[(o.name,len(o.data.vertices)) for _,o,_ in PIECES])
if LOOK:
    sc.render.engine="CYCLES"; sc.cycles.samples=40; sc.cycles.use_denoising=True
    try: bpy.context.preferences.addons["cycles"].preferences.compute_device_type="OPTIX"; bpy.context.preferences.addons["cycles"].preferences.get_devices(); sc.cycles.device="GPU"
    except Exception as e: say(e)
    def plane(loc,rot,c,size=6):
        bpy.ops.mesh.primitive_plane_add(size=size,location=loc,rotation=rot); g=bpy.data.materials.new("s"); g.use_nodes=True; next(x for x in g.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(*c,1); bpy.context.object.data.materials.append(g)
    if WHICH=="Autopsia": bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,-.02)); bpy.context.object.scale=(.74,2.05,.04)
    else: plane((0,0,0) if WHICH!="Colgado" else (0,0,-3.2),(0,0,0),(.10,.095,.085))
    if WHICH in("Sentado","Pared"): plane((0,.004,0),(math.pi/2,0,0),(.16,.17,.16))
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; bg=next((x for x in w.node_tree.nodes if x.type=="BACKGROUND"),None) or w.node_tree.nodes.new("ShaderNodeBackground"); wo=next((x for x in w.node_tree.nodes if x.type=="OUTPUT_WORLD"),None) or w.node_tree.nodes.new("ShaderNodeOutputWorld"); w.node_tree.links.new(bg.outputs[0],wo.inputs[0]); bg.inputs[0].default_value=(.3,.35,.4,1); bg.inputs[1].default_value=.45
    VIEW=dict(Autopsia=((0,.15,.1),[("lado",(1.9,-.9,1.35)),("cabeza",(.95,1.35,.85)),("arriba",(.35,-.25,1.25))]),Sentado=((0,-.45,.42),[("frente",(-.9,-2.6,1.35)),("lado",(1.9,-1.5,.95)),("cara",(.15,-1.15,.95))]),Pared=((0,-.15,1.20),[("frente",(-.3,-3.3,1.35)),("lado",(2.0,-2.0,1.5)),("cara",(.35,-1.15,1.45))]),Arrastrado=((0,-.1,.12),[("lado",(2.1,-1.6,1.25)),("cabeza",(-.7,-2.0,.75)),("arriba",(.35,.5,1.7))]),Colgado=((0,0,-1.25),[("frente",(-.5,-3.0,-1.3)),("lado",(2.2,-1.5,-1.0)),("cara",(.35,-1.15,-1.85))]))[WHICH]; to=Vector(VIEW[0])
    def lamp(at,e,s): d=bpy.data.lights.new("l","AREA"); d.energy=e; d.size=s; o=bpy.data.objects.new("l",d); o.location=to+Vector(at); o.rotation_euler=(-Vector(at)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    lamp((-1.7,-2.2,1.9),110,.7); lamp((2.2,-1.1,1.2),36,1.); sc.render.resolution_x,sc.render.resolution_y=820,820; cam=bpy.data.cameras.new("c"); co_=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co_); sc.camera=co_; os.makedirs(ROOT+"/BuildLogs/Cadaveres",exist_ok=True)
    for name,at in VIEW[1]: aim_=to if name not in("cara",) else Vector({"Sentado":head("Head"),"Pared":head("Head"),"Colgado":head("Head")}[WHICH]); cam.lens=42 if name!="cara" else 50; co_.location=at; co_.rotation_euler=(aim_-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=ROOT+f"/BuildLogs/Cadaveres/{WHICH}_{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
TUF=[]; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; STRIP=.004; NAME="Cad_"+WHICH; CAGE,RAY,AOD=.012,.03,.22; WEIGHT={"M_Piel":1.7,"M_Ojos":1.6,"Costillar":1.3,"Nidada":1.4,"Resina":.72}; JO=dict(Cuerpo=(0,0,0))
for o in list(bpy.data.objects):
    if o.type=="MESH" and o not in[p[1] for p in PIECES]: bpy.data.objects.remove(o)
sc.render.engine="CYCLES"
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
