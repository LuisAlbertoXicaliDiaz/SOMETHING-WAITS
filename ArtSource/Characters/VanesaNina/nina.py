"""Vanesa de niña, unos ocho años (1,26 m). Su cara sale de la de Vanesa adulta (CH_Vigia.fbx) llevada a proporciones de niña; la ropa se esculpe aquí, sin cuerpo debajo.
Uso: blender -b --python nina.py -- [mirar [lámina…]] <carpeta de este archivo>     («mirar»: rápido, sin hornear; «horneado» con ATLAS=256: ensayo completo en baja; sin nada, versión definitiva)
Metros; x izquierda de ella, el frente mira a -y, z arriba. Los huesos se llaman como los del juego (SW_…)."""
import sys,os,math; HERE_=sys.argv[-1].replace("\\","/"); ROOT=HERE_+"/../../.."; PROPS=ROOT+"/ArtSource/Props"; sys.path[:0]=[PROPS,ROOT+"/ArtSource/Creatures/Rediseno"]
NAME="VanesaNina"; JO={"Ropa":(0,0,0)}; WEIGHT={"Cuello":1.3,"Botones":1.6,"Bolsillos":1.2,"Bota":1.05}; HERE_KEEP=HERE_
_t=open(PROPS+"/taller.py",encoding="utf8").read(); HERE_=PROPS+"/Cine"; exec(_t); HERE_=HERE_KEEP
import bmesh
ADULT=ROOT+"/Assets/_Project/Art/Characters/Vigia/"; UNITY=ROOT+"/Assets/_Project/Art/Characters/VanesaNina/"; os.makedirs(UNITY,exist_ok=True)
ball=lambda P,c,r,f=2.2: np.exp(-(((P-np.asarray(c))/r)**2).sum(1)*f)
def falloff(P,c,r0,r1): return ss(r1,r0,np.linalg.norm(P-np.asarray(c),axis=1))
# ================= Huesos =================
DZ=-.453                                                                                                                  # de la cabeza adulta a su altura de niña
J={"Hips":(0,0,.622),"Spine":(0,-.010,.700),"Chest":(0,-.014,.845),"Neck":(0,.004,.990),"Head":(0,-.006,1.040),"HeadEnd":(0,-.008,1.11),
   "Shoulder":(.022,-.02,.965),"UpperArm":(.116,.006,.955),"LowerArm":(.2365,.011,.821),"Hand":(.3303,.006,.6914),"UpperLeg":(.070,-.004,.632),"LowerLeg":(.073,-.004,.352),"Foot":(.076,.026,.072),"Toes":(.076,-.062,.018),"ToesEnd":(.076,-.112,.018)}
J={k:np.array(v,float) for k,v in J.items()}; J0=dict(J); side=lambda k,s: J[k]*[s,1,1]
# ================= La adulta: cabeza, ojos, lentes, pañuelo y manos =================
old=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=ADULT+"CH_Vigia.fbx"); src=bpy.data.objects["Body_LOD0"]; sm=src.data; n=len(sm.vertices)
KEY={k.name:np.array([c.co[:] for c in k.data])*[-1,-1,1] for k in sm.shape_keys.key_blocks}; AP=KEY["Basis"]; AM=[m.name.replace("Vigia_","").split(".")[0] for m in sm.materials]
GROUP=[g.name for g in src.vertex_groups]; AW=np.zeros((n,len(GROUP)))
for v in sm.vertices:
    for g in v.groups: AW[v.index,g.group]=g.weight
AF=[tuple(p.vertices) for p in sm.polygons]; AFM=np.array([p.material_index for p in sm.polygons]); AU=np.empty(len(sm.loops)*2,np.float32); sm.uv_layers[0].data.foreach_get("uv",AU); AU=AU.reshape(-1,2); AL=[p.loop_start for p in sm.polygons]
abones={b.name:(np.array(src.parent.matrix_world@b.head_local)*[-1,-1,1],np.array(src.parent.matrix_world@b.tail_local)*[-1,-1,1]) for b in src.parent.data.bones}
E_=np.array([e.vertices[:] for e in sm.edges]); lab=np.arange(n)
while True:
    m=np.minimum(lab[E_[:,0]],lab[E_[:,1]]); new=lab.copy(); np.minimum.at(new,E_[:,0],m); np.minimum.at(new,E_[:,1],m); new=new[new]
    if (new==lab).all(): break
    lab=new
ARM_=src.parent; [bpy.data.objects.remove(o) for o in set(bpy.data.objects)-old if o is not ARM_]
fl=lab[[f[0] for f in AF]]; PART={}                                                                                       # a qué va cada pieza suelta
for i in np.unique(lab):
    I=lab==i; P=AP[I]; lo,hi=P.min(0),P.max(0); mats_={AM[k] for k in np.unique(AFM[fl==i])}; u=AU[[AL[k] for k in np.nonzero(fl==i)[0]]] if (fl==i).any() else np.zeros((1,2)); c=(lo+hi)/2
    if "Manos" in mats_: PART[i]="mano"
    elif lo[2]<1.3: PART[i]=None
    elif "Cabeza" in mats_ and u[:,0].min()>.91: PART[i]="panuelo"
    elif "CabezaCerca" in mats_: PART[i]="ojo" if (fl==i).sum()==192 else "lentes"
    elif "Cabeza" in mats_: PART[i]="piel" if (fl==i).sum()>3000 else "linea"
    elif "Pelo" in mats_ and abs(abs(c[0])-.032)<.02 and abs(c[2]-1.592)<.034 and hi[2]-lo[2]<.025 and c[1]<-.07: PART[i]="linea"
    else: PART[i]=None
KIND=np.array([PART[i] or "" for i in lab]); say("adulta",{k:int((KIND==k).sum()) for k in set(KIND)})
eye=AP[(KIND=="ojo")&(AP[:,0]>0)]; EYE=(eye.min(0)+eye.max(0))/2; EYE[1]=eye[:,1].min()+(eye[:,2].max()-eye[:,2].min())/2; EX,EY,EZ=EYE; skin=KIND=="piel"
q=AP[skin&(np.abs(AP[:,0])<.004)&(AP[:,2]>EZ-.055)&(AP[:,2]<EZ-.02)]; NOSE=q[q[:,1].argmin()]; q=AP[skin&(np.abs(AP[:,0])<.004)&(AP[:,1]<-.04)&(AP[:,2]>1.46)]; CHIN=q[np.abs(q[:,2]-1.497).argmin()]; MOUTH=np.array([0,NOSE[1]+.012,1.523]); say("ojo",EYE.round(4),"nariz",NOSE.round(4),"barbilla",CHIN.round(4))
EYES_UP=1.23
def child(P,kind="piel"):
    """De la cara adulta a la de niña. Un solo campo para todo, así piel, ojos y pestañas van juntos."""
    P=np.array(P,float); x,y,z=P.T; s=np.where(x>=0,1.,-1.); glasses=kind=="lentes"
    face=ss(.035,-.035,y); Q=P.copy()
    if not glasses:
        # nariz corta, estrecha y algo respingona
        w=ball(P,NOSE+[0,.008,.006],(.021,.026,.028)); t=NOSE+[0,.020,.006]; Q[:,0]-=(x)*.20*w; Q[:,1]+=-(y-t[1])*.34*w; Q[:,2]+=.0034*w*ss(-.085,-.11,y)
        bridge=ball(P,(0,EY-.008,EZ-.004),(.013,.02,.020)); Q[:,1]+=.0040*bridge
        # boca menuda
        w=ball(P,MOUTH,(.034,.03,.016)); Q[:,0]-=x*.38*w; Q[:,1]+=.0010*w; Q[:,2]+=.0014*w
        # mejillas llenas y pómulo sin marcar
        w=ball(np.c_[np.abs(x),y,z],(.046,-.070,1.541),(.030,.036,.026)); Q[:,0]+=s*.0058*w; Q[:,1]-=.0042*w
        w=ball(np.c_[np.abs(x),y,z],(.046,-.058,1.512),(.026,.034,.022)); Q[:,0]+=s*.0048*w
        # barbilla redonda y corta, mandíbula suave
        w=ball(P,CHIN+[0,.006,-.002],(.030,.030,.020)); Q[:,1]+=.0050*w; Q[:,2]+=.0025*w; Q[:,0]+=x*.10*w
        # frente alta y abombada, cejas sin relieve
        w=ball(P,(0,-.084,EZ+.060),(.052,.05,.036)); Q[:,1]-=.0062*w; w=ball(np.c_[np.abs(x),y,z],(.030,EY-.004,EZ+.022),(.026,.016,.010)); Q[:,1]+=.0018*w
        # ojos grandes: se agranda todo alrededor de cada uno
        for sg in(-1,1):
            c=EYE*[sg,1,1]; d=Q-c; r=np.linalg.norm(d*[1,.8,1],axis=1); w=ss(.040,.0165,r)*(1 if kind!="ojo" else 0)+(1. if kind=="ojo" else 0.)*(np.sign(x)==sg); w=w*(np.sign(x)==sg) if kind=="ojo" else w*ss(-.004*sg,.006*sg,x) if sg>0 else w*ss(.004,-.006,x)
            Q+=d*((EYES_UP-1)*w)[:,None]; Q[:,2]+=(0 if kind=="ojo" else 1)*w*(.0016*ss(-.001,.006,d[:,2])-.0004*ss(.001,-.005,d[:,2]))
    # alto: la cara se acorta por debajo de los ojos y el cráneo crece un poco
    z=Q[:,2]; d=EZ-z; down=np.where(d<.106,d*.855,.0906+(d-.106)*.93); z2=np.where(d>0,EZ-down,EZ+(z-EZ)*1.045); Q[:,2]=z2
    up=ss(EZ-.03,EZ+.06,Q[:,2]); Q[:,0]*=1+.030*up; Q[:,1]=(Q[:,1]-.0)*(1+.022*up)
    neck=ss(EZ-.088,EZ-.125,Q[:,2]); back=ss(-.045,.0,Q[:,1]); k=np.maximum(neck,ss(EZ-.075,EZ-.12,Q[:,2])*back); Q[:,0]*=1-.36*k; Q[:,1]=(Q[:,1]-.012)*(1-.32*k)+.012
    if glasses: Q[:,0]*=1.045; m=Q[:,1]<-.100; Q[:,2]=np.where(True,EZ+(Q[:,2]-EZ)*(1+.13*ss(-.09,-.105,Q[:,1])),0); Q[:,1]-=.0035*ss(-.06,-.10,Q[:,1]); Q[:,0]*=1-.17*ss(-.030,.004,Q[:,1])
    return Q+[0,0,DZ]
def take(kinds,fn,mat_of=None):
    """Piezas de la adulta a una malla nueva, con sus formas y sus coordenadas de textura."""
    use=np.isin(KIND,kinds); idx=np.nonzero(use)[0]; re=-np.ones(n,int); re[idx]=np.arange(len(idx)); F=[(i,f) for i,f in enumerate(AF) if use[f[0]]]; P=np.zeros((len(idx),3)); K={k:np.zeros((len(idx),3)) for k in KEY}
    for kd in kinds:
        m=KIND[idx]==kd
        for k in KEY: K[k][m]=fn(KEY[k][idx[m]],kd)
    me=bpy.data.meshes.new("+".join(kinds)); me.from_pydata(K["Basis"].tolist(),[],[[int(re[v]) for v in f] for _,f in F]); uv=me.uv_layers.new(name="Atlas"); uv.data.foreach_set("uv",np.concatenate([AU[AL[i]:AL[i]+len(f)] for i,f in F]).astype(np.float32).ravel()); me.polygons.foreach_set("use_smooth",np.ones(len(F),bool)); o=bpy.data.objects.new(me.name,me); bpy.context.collection.objects.link(o); return o,K,idx,[AM[AFM[i]] for i,_ in F]
HEAD,HK,HI,HM=take(["piel","ojo","linea","lentes"],child)
SCK,SC0,SC1=.735,np.array([0,-.026,1.431]),np.array([0,-.012,.985])
def scarf(P,_=None): Q=(np.array(P)-SC0)*[SCK,SCK*1.06,SCK]; t=ss(1.405,1.33,np.array(P)[:,2]); return Q+SC1+np.c_[0*t,.0*t,.006*t]
SCARF,SK,SI_,SM=take(["panuelo"],scarf)
HS=.755; wrist=abones["SW_LeftHand"][0]
def hands(P,_=None): P=np.array(P,float); s=np.where(P[:,0]>=0,1.,-1.)[:,None]; return ((P*np.c_[s,s*0+1,s*0+1])-wrist)*HS*np.c_[s,s*0+1,s*0+1]+J["Hand"]*np.c_[s,s*0+1,s*0+1]
HANDS,DK,DI,DM=take(["mano"],hands); say("cabeza",len(HEAD.data.vertices),"manos",len(HANDS.data.vertices),"alto",V(HEAD)[:,2].max().round(3))
# ================= Ropa =================
GREEN2,LINING,CREAM3,CORD_,MUSTARD,SOLE,WOODB=C(.090,.118,.052),C(.30,.085,.040),C(.56,.49,.36),C(.150,.072,.034),C(.62,.335,.030),C(.050,.040,.030),C(.30,.15,.060)
prof=lambda z,t: np.interp(z,[a for a,_ in t],[b for _,b in t]).astype(np.float32)
TA=((.44,.158),(.50,.156),(.56,.150),(.63,.139),(.70,.128),(.78,.128),(.86,.129),(.91,.126),(.945,.112),(.972,.083),(.995,.058),(1.02,.052)); TB=((.44,.126),(.50,.125),(.56,.120),(.63,.112),(.70,.101),(.78,.100),(.86,.097),(.91,.091),(.945,.079),(.972,.066),(.995,.055),(1.02,.050))
def torso(X,Y,Z,inset=0.): a=prof(Z,TA)-inset; b=prof(Z,TB)-inset; return (np.sqrt((X/a)**2+((Y-.004)/b)**2)-1)*np.minimum(a,b)*.97
ARM=[(J["UpperArm"]-[.030,0,-.006],.0520),(J["UpperArm"]+(J["LowerArm"]-J["UpperArm"])*.35,.0470),(J["LowerArm"],.0440),(J["LowerArm"]+(J["Hand"]-J["LowerArm"])*.5,.0425),(J["Hand"]-(J["Hand"]-J["LowerArm"])*.08,.0425)]
armdir=(J["Hand"]-J["LowerArm"])/np.linalg.norm(J["Hand"]-J["LowerArm"])
def pts(f,w): X,Y,Z=w[1]; return np.stack([np.broadcast_to(a,f.D[w[0]].shape).ravel() for a in(X,Y,Z)],1)
def ripple(f,lo,hi,fn):
    """Pliegues: mueve la superficie ya esculpida."""
    w=f.win(lo,hi); P=pts(f,w); f.D[w[0]]+=fn(P).reshape(f.D[w[0]].shape).astype(np.float32)
# ---- Chaquetón ----
f=F((-.40,-.17,.44),(.40,.19,1.04),H*.86); w_,(X,Y,Z)=f.win((-.20,-.17,.44),(.20,.17,1.03)); f.put(w_,np.maximum(np.maximum(torso(X,Y,Z),.487-Z),Z-.995).astype(np.float32),.006)
for s in(-1,1): f.path([p*[s,1,1] for p,_ in ARM],[r for _,r in ARM],.026); e=J["Hand"]-armdir*.022; cyl(f,(e-armdir*.030)*[s,1,1],(e+armdir*.006)*[s,1,1],.0485,.006,False,.006)
def folds(P):
    x,y,z=np.abs(P[:,0]),P[:,1],P[:,2]; d=np.zeros(len(P)); g=noise(P,7,3); th=np.arctan2(P[:,0],-P[:,1])
    d+=.0042*bell(z,.706,.016)*ss(.16,.13,x)                                                                               # el cordón de la cintura
    d+=.0030*np.sin(th*17+g*5)*(bell(z,.735,.030)+.8*bell(z,.675,.030))*ss(.17,.13,x)                                        # frunces
    a=((np.c_[x,y,z]-J["UpperArm"])@((J["LowerArm"]-J["UpperArm"])/.18)); arm=ss(.125,.16,x+(.95-z)*.25)
    el=np.linalg.norm(np.c_[x,y,z]-J["LowerArm"],axis=1); d+=.0032*np.sin(el*190+y*55+g*6)*ss(.085,.02,el)*arm
    cu=np.linalg.norm(np.c_[x,y,z]-(J["Hand"]-armdir*.065),axis=1); d+=.0030*np.sin(cu*230+g*7)*ss(.055,.015,cu)*arm
    ar=np.linalg.norm(np.c_[x,y,z]-[.118,.0,.875],axis=1); d+=.0032*np.sin(ar*170+g*5)*ss(.080,.02,ar)
    d+=.0030*np.sin(th*9+g*4)*ss(.62,.50,z)*ss(.17,.14,x); calm=1-.80*ss(-.075,-.050,(np.c_[x,y,z]-J["Hand"])@armdir)*(x>.25); return calm*d+calm*(.0050*(g-.5)+.0030*(noise(P*[1,1,.55],15,3)-.5)*2+.0022*np.sin((P[:,0]*.8+z*1.1)*105+g*9)*ss(.45,.65,noise(P,6,2)))
ripple(f,(-.40,-.17,.45),(.40,.17,.99),folds)
w_,(X,Y,Z)=f.win((-.19,-.16,.44),(.19,.16,.62)); f.put(w_,np.maximum(torso(X,Y,Z,.013),Z-.60).astype(np.float32),.004,True)
for s in(-1,1): e=J["Hand"]-armdir*.016; cyl(f,(e-armdir*.032)*[s,1,1],(e+armdir*.02)*[s,1,1],.0335,.003,True,.003)
w_,(X,Y,Z)=f.win((-.10,-.10,.93),(.10,.10,1.04)); f.put(w_,np.maximum(np.sqrt((X/.049)**2+((Y-.006)/.050)**2)-1,.955-Z).astype(np.float32)*.045,.006,True)
for z0 in(.497,): pass
front=lambda x,z: float(.004-prof(z,TB)*math.sqrt(max(0,1-(x/prof(z,TA))**2)))
w_,(X,Y,Z)=f.win((-.022,-.15,.485),(.022,-.03,.965)); yf=.004-prof(Z,TB); f.put(w_,np.maximum(np.maximum(np.abs(Y-yf+.002)-.0045,np.abs(X)-.0155),np.maximum(.492-Z,Z-.955)).astype(np.float32),.003)     # tapeta
o=f.mesh("Chaqueton"); p,n_=V(o),Nv(o); x,y,z=p.T; ax=np.abs(x); g=noise(p,8,4); fine=noise(p,70,3); c=np.broadcast_to(GREEN2,p.shape)*(.72+.42*g+.16*fine)[:,None]; weave=.5+.5*np.sin(z*900+np.sin(x*900)*1.2); c=c*(1-.07*weave)[:,None]
inside=((z<.60)*((n_[:,0]*x+n_[:,1]*(y-.004))<-.2*np.hypot(x,y)))|((z>.955)*((n_[:,0]*x+n_[:,1]*y)<0)); c=lerp(c,LINING*(.7+.5*g)[:,None],inside*1.)
t=np.einsum("ij,j->i",np.c_[ax,y,z]-J["Hand"],armdir); cuff=ss(-.055,-.052,t)*(ax>.25); c=lerp(c,LINING*(.75+.5*fine)[:,None],cuff); seam=np.maximum(bell(t,-.056,.0016)*(ax>.25),bell(z,.505,.0014)*(ax<.17)*(z<.6)); seam=np.maximum(seam,bell(ax,.0165,.0012)*(y<-.03)*(z<.95)); c=c*(1-.55*seam)[:,None]
edge=ss(.494,.487,z); worn_=np.clip(edge,0,1)*ss(.40,.62,fine); c=lerp(c,C(.24,.25,.15),worn_*.6); mud=ss(.60,.49,z+(g-.5)*.12)*.55; c=lerp(c,DIRT*.9,mud*ss(.45,.65,noise(p,18,4)))
pine=np.zeros(len(p))                                                                                                     # el pino bordado que le cosió su abuelo
u,v=x-9,z-.872; patch=ss(.0215,.0205,np.hypot(u,v)); rim=bell(np.hypot(u,v),.0200,.0012); pine=np.maximum.reduce([((v>a)&(v<b)&(np.abs(u)<(b-v)*k))*1. for a,b,k in((-.0085,.002,.85),(-.002,.0085,.80),(.0045,.0150,.62))]+[((np.abs(u)<.0018)&(v>-.0135)&(v<-.008))*1.]); fr=(y<-.02)
c=lerp(c,CREAM3*.95,patch*fr); c=lerp(c,C(.035,.085,.030),pine*patch*fr); c=lerp(c,C(.30,.045,.022),rim*fr); ro=np.full(len(p),.86); piece("Ropa",o,c,ro,0,0,8200,(.55,900)); say("chaquetón",len(p))
# ---- Capucha caída por la espalda ----
f=F((-.14,-.10,.82),(.14,.17,1.03),H*.86); ring=[(-.030,-.058,.952),(-.073,-.038,.972),(-.088,.010,.988),(-.070,.056,.984),(0,.082,.984),(.070,.056,.984),(.088,.010,.988),(.073,-.038,.972),(.030,-.058,.952)]; f.path(ring,[.007,.013,.019,.023,.026,.023,.019,.013,.007],.014); f.ell((0,.092,.935),(.088,.034,.066),.040); f.cone((0,.100,.930),(0,.110,.862),.040,.018,.035,False,.9); f.ell((0,.060,.992),(.048,.026,.026),.018,True); w_,(X,Y,Z)=f.win((-.08,-.08,.90),(.08,.085,1.03)); f.put(w_,((np.sqrt((X/.060)**2+((Y-.004)/.060)**2)-1)*.05).astype(np.float32),.010,True)
ripple(f,(-.14,-.10,.83),(.14,.17,1.03),lambda P: .0035*np.sin(P[:,0]*95+noise(P,9,3)*6)*ss(.03,.09,P[:,1])*ss(.99,.95,P[:,2])+.004*(noise(P,11,3)-.5))
o=f.mesh("Capucha"); p,n_=V(o),Nv(o); x,y,z=p.T; g=noise(p,8,4); fine=noise(p,70,3); c=np.broadcast_to(GREEN2*.96,p.shape)*(.72+.42*g+.16*fine)[:,None]; r=np.hypot(x,y-.004); lin=ss(.35,.75,-(n_[:,0]*x+n_[:,1]*(y-.004))/(r+1e-6))*ss(.955,.975,z); c=lerp(c,LINING*(.75+.5*fine)[:,None],lin); c=c*(1-.5*bell(x,0,.0016)*(y>.05))[:,None]; piece("Ropa",o,c,.87,0,0,1900,(.55,900)); say("capucha")
# ---- Cuello del suéter: punto elástico ----
f=F((-.08,-.08,.945),(.08,.08,1.045),H*.62); an=np.linspace(0,2*math.pi,49); f.path([(.0475*math.sin(a),.006-.0475*math.cos(a),1.000) for a in an],.0088,.004); f.path([(.0490*math.sin(a),.006-.0490*math.cos(a),.984) for a in an],.0098,.004); f.path([(.0520*math.sin(a),.006-.0520*math.cos(a),.966) for a in an],.0105,.004); ripple(f,(-.08,-.08,.945),(.08,.08,1.045),lambda P: .0012*np.cos(np.arctan2(P[:,0],P[:,1]-.006)*54))
o=f.mesh("Cuello"); p=V(o); rib=np.cos(np.arctan2(p[:,0],p[:,1]-.006)*54); c=np.broadcast_to(CREAM3,p.shape)*(.72+.20*rib+.3*noise(p,40,3)-.1)[:,None]; piece("Ropa",o,c,.95,0,0,1300,(.5,1400))
# ---- Botones de madera con su presilla, y bolsillos ----
f=F((-.045,-.16,.53),(.045,-.03,.95),H*.62)
for z in(.572,.668,.764,.858): y=front(0,z)-.0095; f.path([(-.0125,y,z+.002),(0,y-.0015,z),(.0125,y,z-.002)],[.0036,.0056,.0036],.002); [f.path([(s*.004,y+.001,z),(s*.018,y+.0035,z+.004),(s*.027,front(s*.027,z)-.0025,z),(s*.018,y+.0035,z-.004),(s*.004,y+.001,z)],.0016,.001) for s in(-1,1)]
o=f.mesh("Botones"); p=V(o); z=p[:,2]; near=np.min(np.abs(z[:,None]-np.array([.572,.668,.764,.858])),1); wood_=(np.abs(p[:,0])<.0165)*(near<.0062)*(p[:,1]<np.interp(z,[.5,.6,.7,.8,.9],[front(0,a) for a in(.5,.6,.7,.8,.9)])-.0078); gr=noise(p*[.3,1,1],120,3); c=lerp(np.broadcast_to(C(.045,.040,.026),p.shape),WOODB*(.55+.9*gr)[:,None],wood_*1.); piece("Ropa",o,c,np.where(wood_>0,.45,.85),0,0,900,(.1,600))
f=F((-.14,-.16,.53),(.14,-.02,.69),H*.72)
for s in(-1,1):
    x0=s*.078; w_,(X,Y,Z)=f.win((x0-.045,-.16,.54),(x0+.045,-.02,.68)); d=torso(X,Y,Z); bx2=lambda hx,z0,hz: np.maximum(np.abs(X-x0)-hx,np.abs(Z-z0)-hz); f.put(w_,np.maximum(np.abs(d-.004)-.0062,bx2(.031,.598,.035)).astype(np.float32),.004); f.put(w_,np.maximum(np.abs(d-.0075)-.0060,bx2(.0335,.628,.0115)).astype(np.float32),.003)
ripple(f,(-.14,-.16,.53),(.14,-.02,.69),lambda P: .0020*(noise(P,16,3)-.5)*2)
o=f.mesh("Bolsillos"); p=V(o); x,y,z=p.T; ax=np.abs(x)-.078; g=noise(p,8,4); fine=noise(p,70,3); c=np.broadcast_to(GREEN2*.97,p.shape)*(.72+.42*g+.16*fine)[:,None]; st=np.maximum(bell(np.abs(ax),.0275,.0011)*(z<.617),bell(z,.5675,.0011)*(np.abs(ax)<.028)); st=np.maximum(st,np.maximum(bell(z,.6195,.0011),bell(np.abs(ax),.0303,.0011))*(z>.6165)*(z<.64)); c=lerp(c,CREAM3*.45,st*(np.sin((x+z)*1500)>-.2)*.7); mud=ss(.60,.54,z)*.4*ss(.4,.6,g); c=lerp(c,DIRT*.9,mud); but=np.hypot(ax,z-.6245)<.0055; c=np.where((but*(y<-.06))[:,None],WOODB*.8,c); u,v=(x-.078)*1.12,(z-.5895)*1.12; rr=np.hypot(u,v)
patch=ss(.0215,.0205,rr)*(y<-.02)*(z<.616); pine=np.maximum.reduce([((v>a)&(v<b)&(np.abs(u)<(b-v)*k))*1. for a,b,k in((-.0085,.002,.85),(-.002,.0085,.80),(.0045,.0150,.62))]+[((np.abs(u)<.0018)&(v>-.0135)&(v<-.008))*1.]); c=lerp(c,CREAM3*.95*(.85+.3*fine)[:,None],patch); c=lerp(c,C(.035,.085,.030),pine*patch); c=lerp(c,C(.30,.045,.022),bell(rr,.0200,.0012)*patch)      # el pino bordado que le cosió su abuelo
piece("Ropa",o,c,.86,0,0,1500,(.5,900)); say("botones y bolsillos")
# ---- Pantalón de pana con un remiendo en la rodilla ----
f=F((-.17,-.13,.215),(.17,.13,.66),H*.9); f.ell((0,.004,.600),(.098,.074,.050),.02)
for s in(-1,1): f.path([(s*.056,.004,.600),(s*.068,.001,.500),(s*.073,-.004,.400),(s*.073,-.004,.352),(s*.0755,.008,.312),(s*.076,.018,.280),(s*.076,.018,.225)],[.0540,.0585,.0590,.0575,.0590,.0500,.0470],.012)
def creases(P):
    x,y,z=np.abs(P[:,0]),P[:,1],P[:,2]; g=noise(P,8,3); k=np.abs(z-.352); return .0034*np.sin(z*175+y*40+g*6)*ss(.075,.01,k)*ss(-.03,.05,y)+.0040*np.sin(z*150+g*7+x*40)*bell(z,.325,.016)+.0028*np.sin(z*120+x*60+g*5)*ss(.50,.56,z)+.003*(g-.5)
ripple(f,(-.17,-.13,.215),(.17,.13,.66),creases); w_,(X,Y,Z)=f.win((.02,-.09,.29),(.13,-.02,.42)); f.D[w_]-=(.0028*ss(.0335,.0315,np.abs(X-.073))*ss(.0385,.0365,np.abs(Z-.354))*(Y<-.02)).astype(np.float32)
o=f.mesh("Pantalon"); p,n_=V(o),Nv(o); x,y,z=p.T; s=np.sign(x); lx=np.interp(z,[.225,.35,.5,.6],[.076,.073,.070,.064]); th=np.arctan2(np.abs(x)-lx,-(y)); g=noise(p,7,4); fine=noise(p,70,3); rib=.5+.5*np.cos(th*84); c=np.broadcast_to(CORD_,p.shape)*(.62+.45*g+.15*fine)[:,None]*(.72+.42*rib)[:,None]
kn=ss(.055,.015,np.hypot(np.abs(x)-.073,z-.352))*(y<0); c=lerp(c,c*1.5+.012,kn*.5); pu,pv=x-.073,z-.354; pat=(np.abs(pu)<.0325)*(np.abs(pv)<.0375)*(y<-.02); plaid=np.broadcast_to(C(.33,.040,.026),p.shape)*(.8+.3*fine)[:,None]; plaid=plaid*(1-.45*((pu*62)%1<.38))[:,None]*(1-.45*((pv*62)%1<.38))[:,None]; plaid=lerp(plaid,CREAM3*.7,(((pu*62+.55)%1<.09)|((pv*62+.55)%1<.09))*.8); c=np.where(pat[:,None],plaid,c)
st=pat*np.maximum(bell(np.abs(pu),.0285,.0010),bell(np.abs(pv),.0335,.0010))*(np.sin((pu+pv)*1100)>-.1); c=lerp(c,CREAM3*.8,st*.9); mud=ss(.36,.24,z+(g-.5)*.10)*.6*ss(.35,.6,noise(p,14,4)); c=lerp(c,DIRT*.85,mud); piece("Ropa",o,c,.92,0,0,3800,(.5,900)); say("pantalón")
# ---- Botas de goma ----
for s in(-1,1):
    a=.076; f=F((s*a-.07,-.145,-.01),(s*a+.07,.105,.30),H*.82); f.path([(s*a,.018,.290),(s*a,.019,.200),(s*a,.022,.120),(s*a,.022,.072)],[.0600,.0570,.0490,.0470],.02); f.ell((s*a,-.062,.040),(.0420,.062,.034),.030); f.ell((s*a,.012,.044),(.0400,.062,.046),.030); f.ell((s*a,-.020,.050),(.037,.055,.040),.03)
    ripple(f,(s*a-.07,-.145,-.01),(s*a+.07,.105,.30),lambda P: .0026*np.sin(P[:,2]*165+P[:,1]*55+noise(P,9,3)*4)*ss(.06,.085,P[:,2])*ss(.175,.13,P[:,2])*ss(.05,-.04,P[:,1])+.0014*(noise(P,8,3)-.5))
    w_,(X,Y,Z)=f.win((s*a-.07,-.145,-.01),(s*a+.07,.105,.05)); sole=np.maximum(np.minimum(np.hypot((X-s*a)/.0455,(Y+.062)/.064)-1,np.minimum(np.hypot((X-s*a)/.0430,(Y-.016)/.062)-1,np.maximum(np.abs(X-s*a)/.037-1,np.abs(Y+.02)/.055-1)))*.045,np.maximum(Z-.0185,-Z)); f.put(w_,sole.astype(np.float32),.0025); f.put(w_,(-Z).astype(np.float32)*-1-9,.001) if 0 else None; f.D[w_]=np.maximum(f.D[w_],-Z).astype(np.float32)
    w_,(X,Y,Z)=f.win((s*a-.07,-.145,-.01),(s*a+.07,.105,.012)); tread=np.maximum(np.abs(((Y*48)%1)-.5)*-.02+.0045,np.maximum(Z-.0042,np.abs(Y+.02)-.5)); f.put(w_,np.maximum(tread,-9).astype(np.float32),.001,True); inst=np.maximum(np.abs(Y+.005)-.016,Z-.0075); f.put(w_,inst.astype(np.float32),.002,True)
    f.path([(s*a+.0600*math.cos(q),.018+.0600*math.sin(q),.286) for q in np.linspace(0,2*math.pi,41)],.0044,.002); cyl(f,(s*a,.018,.25),(s*a,.018,.32),.0545,.003,True,.003); f.path([(s*a+.0592*math.cos(q),.0185+.0592*math.sin(q),.262) for q in np.linspace(0,2*math.pi,41)],.0016,.002)
    o=f.mesh("Bota"); p,n_=V(o),Nv(o); x,y,z=p.T; g=noise(p+s,8,4); fine=noise(p+s,60,3); c=np.broadcast_to(MUSTARD,p.shape)*(.82+.26*g+.1*fine)[:,None]; so=ss(.0200,.0188,z); c=lerp(c,SOLE,so); c=c*(1-.35*bell(z,.262,.0035))[:,None]; ins=(z>.245)*(np.hypot(x-s*a,y-.018)<.0562)*((n_[:,0]*(x-s*a)+n_[:,1]*(y-.018))<.01); c=lerp(c,SOLE*1.3,ins*1.)
    mud=ss(.105,.015,z+(g-.5)*.10)*ss(.30,.52,noise(p+s,13,4)+.25*ss(.07,.02,z)); sp=ss(.70,.76,noise(p+s*2,34,3))*ss(.27,.10,z); m_=np.clip(mud*.9+sp*.8,0,.95); c=lerp(c,DIRT*(.6+.6*fine)[:,None],m_); scuff=ss(.63,.72,noise(p*[1,1,2]+s,26,3))*.35; c=lerp(c,MUSTARD*1.35,scuff*(1-m_)*(1-so)); piece("Ropa",o,c,.34+.5*m_+.2*so,0,0,2100,(.05,700))
say("botas"); say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
# El cuerpo se encoge hacia el cuello: la cabeza de una niña pesa más en la figura. El tamaño real se da al final.
BODY=.885; NECK0=np.array([0,0,.992]); small=lambda P: (np.asarray(P)-NECK0)*BODY+NECK0+[0,0,.018]
def put_co(o,P): o.data.vertices.foreach_set("co",np.asarray(P,np.float32).ravel()); o.data.update()
for _,o,_ in PIECES: put_co(o,small(V(o)))
SK={k:small(v) for k,v in SK.items()}; DK={k:small(v) for k,v in DK.items()}; put_co(SCARF,SK["Basis"]); put_co(HANDS,DK["Basis"]); J={k:small(v) if k not in("Head","HeadEnd") else v for k,v in J.items()}
exec(open(HERE_+"/pelo_nina.py",encoding="utf8").read())
LOW=NECK0[2]*(1-BODY)+.018; TALL=1.255/(top+.012-LOW); real=lambda P: (np.asarray(P)-[0,0,LOW])*TALL
for o in [o for _,o,_ in PIECES]: put_co(o,real(V(o)))
HK,SK,DK=({k:real(v) for k,v in K.items()} for K in(HK,SK,DK)); J={k:real(v) for k,v in J.items()}; HV_=real(HV_)
for o,K in((HEAD,HK),(SCARF,SK),(HANDS,DK)): put_co(o,K["Basis"])
put_co(HAIR,HV_); HAIR.data.normals_split_custom_set(HN_[vi].tolist()); say("escala",round(TALL,3),{k:v.round(3).tolist() for k,v in J.items()})
exec(open(HERE_+"/montar.py",encoding="utf8").read())
