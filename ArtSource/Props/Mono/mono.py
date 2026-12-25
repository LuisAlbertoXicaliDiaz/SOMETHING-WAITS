"""Mono de cuerda con platillos (usuario, 2026-12-24: «mas similar a ese», el Jolly Chimp de los años 60): sentado, cara de fieltro rosado, labios gruesos,
ojos con aro, chaleco amarillo, pantalón de rayas, manos y pies de plástico pintado y pelo de peluche.
blender -b --python mono.py -- [mirar] <carpeta de este archivo>      Sale en salida/Mono.bin y Art/Models/Mono/Mono_*.png. Metros; x derecha, y frente, z arriba (Unity: x, z, y)."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,numpy as np
from mathutils import Vector,Matrix,Euler
from mathutils.kdtree import KDTree
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print("[MONO %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); R=np.random.default_rng(5); H=.0008 if LOOK else .0005
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1)); u=lambda v:np.asarray(v,float)/max(np.linalg.norm(v),1e-9)
def V(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("co",a); return a.reshape(-1,3).astype(float)
def Nv(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("normal",a); return a.reshape(-1,3).astype(float)
# Articulaciones: las mismas que MonkeyFactory.cs
JO=dict(Body=(0,0,0),Head=(0,.002,.122),ArmLeft=(-.047,.000,.104),ArmRight=(.047,.000,.104),Key=(0,-.040,.066))
PIECES=[] # (parte, objeto alto, triángulos del ligero o None)
def look(o,col,rough,metal=0.,bump=(0,900)):
    """Color y brillo por vértice; el grano fino, en el material."""
    me=o.data; n=len(me.vertices); a=me.color_attributes.new("Tono","FLOAT_COLOR","POINT"); a.data.foreach_set("color",np.c_[np.clip(col,0,1),np.ones(n)].astype(np.float32).ravel())
    a=me.color_attributes.new("Brillo","FLOAT_COLOR","POINT"); a.data.foreach_set("color",np.c_[np.broadcast_to(metal,n),np.clip(np.broadcast_to(rough,n),.05,1),np.zeros(n),np.ones(n)].astype(np.float32).ravel())
    m=bpy.data.materials.new("m"); m.use_nodes=True; t=m.node_tree; b=next(x for x in t.nodes if x.type=="BSDF_PRINCIPLED"); L=t.links.new
    c=t.nodes.new("ShaderNodeVertexColor"); c.layer_name="Tono"; c.name="TONO"; k=t.nodes.new("ShaderNodeVertexColor"); k.layer_name="Brillo"; k.name="BRILLO"; s=t.nodes.new("ShaderNodeSeparateColor"); L(c.outputs[0],b.inputs["Base Color"]); L(k.outputs[0],s.inputs[0]); L(s.outputs[0],b.inputs["Metallic"]); L(s.outputs[1],b.inputs["Roughness"])
    if bump[0]: g=t.nodes.new("ShaderNodeTexCoord"); x=t.nodes.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value=bump[1]; x.inputs["Detail"].default_value=3; q=t.nodes.new("ShaderNodeBump"); q.inputs["Strength"].default_value=bump[0]; q.inputs["Distance"].default_value=.0004; L(g.outputs["Object"],x.inputs["Vector"]); L(x.outputs[0],q.inputs["Height"]); L(q.outputs[0],b.inputs["Normal"])
    me.materials.clear(); me.materials.append(m); return o
def piece(part,o,col,rough,metal=0.,goal=None,bump=(0,900)): look(o,col,rough,metal,bump); PIECES.append((part,o,goal)); return o
def C(*c): return np.array(c,float)
def lerp(a,b,t): t=np.asarray(t,float)[:,None]; return np.asarray(a)*(1-t)+np.asarray(b)*t
def grime(p,col,k=.55,sc=55,lo=.50,hi=.72): return lerp(col,np.asarray(col)*C(.30,.24,.18),ss(lo,hi,noise(p,sc,4))*k)
SKIN,BLACK,RED,NAIL=C(.62,.36,.30),C(.012,.011,.012),C(.42,.018,.022),C(.20,.030,.030)
FUR=[] # (parte, raíz, dirección, normal, largo)
def furry(part,o,keep,density,length,comb):
    """Mechones repartidos por la superficie: dirección = normal + peinado."""
    me=o.data; me.calc_loop_triangles(); t=np.array([x.vertices[:] for x in me.loop_triangles]); p,n=V(o),Nv(o); a=p[t]; ar=np.linalg.norm(np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]),axis=1)/2; c=a.mean(1); w=ar*keep(c); m=int(w.sum()*density*.42)
    i=R.choice(len(t),m,p=w/w.sum()); r=R.random((m,2)); r=np.where(r.sum(1,keepdims=True)>1,1-r,r); q=a[i,0]+(a[i,1]-a[i,0])*r[:,:1]+(a[i,2]-a[i,0])*r[:,1:]; nn=n[t[i]].mean(1); nn/=np.linalg.norm(nn,axis=1,keepdims=True)
    d=nn+comb(q)*.75+R.normal(0,.28,(m,3)); d/=np.linalg.norm(d,axis=1,keepdims=True); FUR.append((part,q-nn*.0005,d,nn,length*R.uniform(.6,1.15,m)*(.6+.4*np.clip(keep(q),0,1)))); say("mechones",part,m)
# ================= Cabeza =================
HC=C(0,.004,.180)
f=Field((-.068,-.062,.104),(.068,.082,.246),H)
f.ell(HC,(.0455,.045,.0500),.004); f.ell(HC+[0,-.004,.012],(.0435,.043,.0440),.01); f.ell((0,.006,.134),(.034,.032,.022),.014)                          # cráneo y quijada
f.ell((0,.030,.186),(.036,.022,.030),.010); f.ell((0,.040,.168),(.016,.016,.018),.012)                                                                     # cara y puente
for s in(-1,1): f.ell((s*.0175,.040,.2045),(.016,.0125,.0075),.007)                                                                                       # cejas de fieltro
f.ell((0,.034,.144),(.0370,.027,.0205),.007)                                                                                                              # hocico
UP=[(-.0365,.026,.1445),(-.028,.046,.1500),(-.014,.0585,.1525),(0,.0620,.1530),(.014,.0585,.1525),(.028,.046,.1500),(.0365,.026,.1445)]; LO=[(-.0365,.026,.1415),(-.027,.046,.1300),(-.014,.0580,.1255),(0,.0610,.1245),(.014,.0580,.1255),(.027,.046,.1300),(.0365,.026,.1415)]
def smooth(p,n=40): p=np.array(p,float); t=np.linspace(0,len(p)-1,n); i=np.clip(t.astype(int),0,len(p)-2); g=t-i; P=np.r_[[2*p[0]-p[1]],p,[2*p[-1]-p[-2]]]; a,b,c,d=P[i],P[i+1],P[i+2],P[i+3]; g=g[:,None]; return .5*(2*b+(c-a)*g+(2*a-5*b+4*c-d)*g**2+(3*b-a-3*c+d)*g**3)
UPs,LOs=smooth(UP),smooth(LO); w_=np.sin(np.linspace(0,np.pi,40)); f.path(UPs,.0040+.0036*w_,.0035); f.path(LOs,.0038+.0032*w_,.0035)
f.path(smooth((np.array(UP)+np.array(LO))/2*[.93,1,1]+[0,.006,-.0002]),.0030+.0052*w_,.0012,cut=True); f.ell((0,.028,.1392),(.0335,.0400,.0088),.0016,cut=True)     # boca abierta de lado a lado
for s in(-1,1):
    f.ell((s*.0175,.0500,.1905),(.0128,.016,.0128),.0016,cut=True)                                                                                        # cuencas
    f.ell((s*.0042,.0580,.1690),(.0019,.004,.0013),.0012,cut=True)                                                                                       # nariz
head=f.mesh("Cabeza",smooth=2); p=V(head); n=Nv(head); x,y,z=np.abs(p[:,0]),p[:,1],p[:,2]
wz=np.interp(z,[.118,.128,.150,.160,.172,.186,.200,.212,.2215,.226],[.030,.041,.042,.036,.0325,.0365,.0370,.0335,.022,.002]); top=.2235-.0042*np.exp(-(x/.0045)**2)
def facemask(p): x,y,z=np.abs(p[:,0]),p[:,1],p[:,2]; wz=np.interp(z,[.118,.128,.150,.160,.172,.186,.200,.212,.2215,.226],[.030,.041,.042,.036,.0325,.0365,.0370,.0335,.022,.002]); return ss(.0012,-.0012,x-wz+noise(p,300,2)*.0016)*ss(.012,.016,y)*ss(.1165,.120,z)*ss(.0010,-.0010,z-(.2235-.0050*np.exp(-(x/.0045)**2)))
fm=facemask(p); felt=lerp(C(.66,.43,.37),C(.76,.56,.49),noise(p,120,3)); felt=lerp(felt,C(.55,.26,.21),ss(.52,.75,noise(p,38,3))*.45)
rub=np.exp(-((p[:,0]/.010)**2+((z-.170)/.007)**2))*ss(.05,.056,y); felt=lerp(felt,C(.52,.44,.24),rub*.8*ss(.35,.6,noise(p,210,3)))                               # la nariz, gastada hasta el plástico
felt=grime(p,felt,.60,60,.52,.74); felt=lerp(felt,C(.055,.032,.026),np.clip(ss(.0168,.0128,np.linalg.norm(np.c_[x-.0175,z-.1905],axis=1))*ss(.03,.04,y),0,1))           # aro oscuro del ojo
inside=ss(.0010,-.0008,np.abs(z-.1392)-np.interp(x,[0,.02,.031,.036],[.0072,.0065,.0032,.0]))*ss(.0585,.050,y); felt=lerp(felt,C(.045,.008,.008),inside)
lip=ss(.0040,.0014,np.abs(np.abs(z-.1392)-np.interp(x,[0,.02,.031,.036],[.0088,.0080,.0045,.001])))*ss(.03,.04,y); felt=lerp(felt,C(.34,.10,.085),lip*.55)
under=lerp(C(.020,.013,.010),C(.045,.030,.022),noise(p,400,2)); piece("Head",head,lerp(under,felt,fm),.93,0,9000,(.7,1500))
furry("Head",head,lambda q:(1-facemask(q))*ss(.110,.122,q[:,2]),520000,.0068,lambda q:np.c_[q[:,0]*6,-.35+0*q[:,0],np.where(q[:,2]>.215,.15,-.75)])
# dientes: una sola tira pintada, con las rayas rojas
tz=Field((-.036,.012,.124),(.036,.062,.156),H*.8); T_=smooth([(-.0325,.0215,.1405),(-.024,.0405,.1400),(-.012,.0505,.1395),(0,.0535,.1392),(.012,.0505,.1395),(.024,.0405,.1400),(.0325,.0215,.1405)],60); tz.path(T_,.0022,.001)
for dz in(-.0065,-.0033,.0033,.0065): tz.path(T_+[0,-.0004*abs(dz)/.0033,dz],.0022,.003)
sL=np.r_[0,np.cumsum(np.linalg.norm(np.diff(T_,axis=0),axis=1))]; NT=11; cuts=np.linspace(0,sL[-1],NT+1)[1:-1]; cp=np.stack([np.interp(cuts,sL,T_[:,k]) for k in range(3)],1)
for c in cp: tz.cone(c+[0,.0026,-.010],c+[0,.0026,.010],.0007,k=.0006,cut=True)
u_t=np.gradient(T_,axis=0); u_t/=np.linalg.norm(u_t,axis=1,keepdims=True); teeth=tz.mesh("Dientes",smooth=1); p=V(teeth); near_=np.argmin(((p[:,None,:2]-T_[None,:,:2])**2).sum(2),1); at_=sL[near_]+((p-T_[near_])*u_t[near_]).sum(1); d=np.min(np.abs(at_[:,None]-cuts[None]),1); col=lerp(C(.72,.66,.52),C(.56,.44,.24),ss(.4,.7,noise(p,90,3))); col=lerp(col,C(.42,.030,.026),ss(.00085,.00045,d)*.9); col=lerp(col,C(.30,.035,.03),ss(.0052,.0078,np.abs(p[:,2]-.1392)+noise(p,500,2)*.0015)); piece("Head",teeth,grime(p,col,.5,140),.34,0,2200)
# ojos: bola con aros pintados
for s in(-1,1):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=72,ring_count=48,radius=.0104 if s<0 else .0100); o=bpy.context.object; o.rotation_euler=(-math.pi/2,0,0); bpy.ops.object.transform_apply(rotation=True); q=V(o); r=np.degrees(np.arccos(np.clip(q@u((.05*-s+.03,1,-.02))/np.linalg.norm(q,axis=1),-1,1))); an=np.arctan2(q[:,2],q[:,0])
    veins=ss(.62,.72,noise(np.c_[an*4,r*.03,q[:,0]*0+s],1.6,4)); c=lerp(C(.62,.40,.38),C(.46,.09,.08),veins*.8); c=lerp(c,C(.40,.085,.075),ss(44,40,r)); c=lerp(c,C(.56,.44,.46),ss(33,30,r)); c=lerp(c,C(.30,.045,.05),ss(20.5,19,r)); c=lerp(c,C(.006,.006,.008),ss(17.5,16,r)); c=lerp(c,C(.05,.02,.02),ss(62,74,r)); c=lerp(c,C(.86,.86,.88),ss(4.5,3.2,np.degrees(np.arccos(np.clip(q@u((-.10,1,.13))/np.linalg.norm(q,axis=1),-1,1)))))
    q=q+[s*.0175,.0432,.1905]; o.data.vertices.foreach_set("co",q.astype(np.float32).ravel()); bpy.ops.object.shade_smooth(); piece("Head",o,grime(q,c,.35,160),.09,0,1100)
# orejas de plástico
for s in(-1,1):
    e=Field((s*.066-.028,-.030,.150),(s*.066+.028,.030,.222),H*.9); M=Euler((0,math.radians(-9*s),math.radians(-20*s))).to_matrix(); c0=C(s*.0575,.000,.186)
    e.ell(c0,(.0150,.0052,.0215),.002,rot=M); e.ell(c0+[s*.0015,.0056,-.0005],(.0108,.0046,.0165),.0022,cut=True,rot=M); e.cone(c0+[s*-.004,.003,-.012],c0+[s*.001,.0035,.004],.0026,.0016,.003); e.cone(c0+[-s*.014,0,0],c0+[-s*.004,0,0],.0085,.006,.006)
    if s<0: e.ell(c0+[-.0155,.0,.014],(.0050,.012,.0042),.001,cut=True)                                                                                    # un mordisco
    o=e.mesh("Oreja",smooth=1); p=V(o); c=lerp(C(.66,.33,.24),C(.58,.25,.18),noise(p,70,3)); piece("Head",o,grime(p,lerp(c,C(.30,.10,.07),ss(.003,-.002,p[:,1]-c0[1])*.5),.75,80,.46,.66),.42,0,1500)
# ================= Cuerpo =================
def torso(k,h=H):
    t=Field((-.075,-.062,-.004),(.075,.062,.140),h); t.ell((0,0,.060),(.0440+k,.0365+k,.058+k),.01); t.ell((0,-.001,.104),(.0530+k,.0300+k,.0225+k),.016); t.ell((0,.002,.122),(.030+k,.028+k,.016+k),.012); return t
t0=torso(0); chest=t0.mesh("Pecho",smooth=1); p=V(chest); piece("Body",chest,lerp(C(.020,.013,.010),C(.045,.030,.022),noise(p,400,2)),.95,0,2600,(.7,1500))
def scoop(p): x,y,z=p[:,0],p[:,1],p[:,2]; return np.where(y>0,1-np.sqrt((x/.0315)**2+((z-.122)/.040)**2),1-np.sqrt((x/.030)**2+((z-.128)/.020)**2))*.03   # >0: fuera del chaleco
def hole(p): return np.maximum(.0215-np.linalg.norm((p-[-.056,.001,.104])*[.75,1,1],axis=1),.0215-np.linalg.norm((p-[.056,.001,.104])*[.75,1,1],axis=1))
va=Field(t0.lo,t0.lo+(t0.n-1)*H,H); g=np.stack(np.meshgrid(*[np.arange(t0.n[i])*H+t0.lo[i] for i in range(3)],indexing="ij"),-1).reshape(-1,3); D=t0.D.reshape(-1)
near=np.abs(D-.002)<.008; q=g[near]; d=D[near]; wr=(noise(q*[1,1,.45],70,3)-.5)*.0022; out=np.maximum(scoop(q),hole(q)); hem=np.exp(-(out/.0016)**2)*.0007; open_=np.where((q[:,1]>0),.0010-np.abs(q[:,0]-.0),-1)
E_=np.full(len(D),.02,np.float32); E_[near]=np.maximum.reduce([d-.0030-wr-hem,-(d+.0004),out,.022-q[:,2]]); va.D=E_.reshape(t0.n); vest=va.mesh("Chaleco",smooth=2); p=V(vest)
weave=np.sin(p[:,0]*5200)*np.sin(p[:,2]*5200)*.04; col=lerp(C(.60,.42,.085),C(.68,.52,.17),noise(p,45,3))*(1+weave[:,None]); col=lerp(col,C(.30,.17,.05),ss(.0030,.0,np.abs(np.maximum(scoop(p),hole(p))))*.45); piece("Body",vest,grime(p,col,.75,42,.47,.70),.94,0,4200,(.6,1900))
furry("Body",chest,lambda q:ss(-.0015,.0015,np.maximum(scoop(q),hole(q)))*ss(.070,.080,q[:,2]),420000,.0058,lambda q:np.c_[q[:,0]*4,.1+0*q[:,0],-.8+0*q[:,0]])
for i,zb in enumerate((.0660,.0440)):
    yb=.0365*math.sqrt(max(0,1-((zb-.060)/.058)**2))+.0040; bpy.ops.mesh.primitive_uv_sphere_add(segments=40,ring_count=20,radius=.0052,location=(.0008*(1-2*i),yb,zb)); o=bpy.context.object; o.scale=(1,.34,1); bpy.ops.object.transform_apply(location=True,scale=True); bpy.ops.object.shade_smooth(); q=V(o); piece("Body",o,grime(q,np.tile(C(.55,.020,.020),(len(q),1)),.5,200),.30,0,260)
# pantalón: pelvis y piernas abiertas hacia delante
LEG=lambda s:[C(s*.024,.006,.026),C(s*.064,.052,.036),C(s*.083,.104,.0165)]
pn=Field((-.115,-.055,-.004),(.115,.130,.075),H); pn.ell((0,.000,.024),(.0475,.0420,.0245),.008)
for s in(-1,1): a,b_,c=LEG(s); pn.cone(a,b_,.0235,.0190,.012); pn.cone(b_,c,.0190,.0180,.008); d_=u(c-b_); pn.cone(c-d_*.002,c+d_*.0035,.0195,.0200,.002); pn.ell(c+d_*.012,(.0150,.0110,.0150),.002,cut=True)
gz=np.arange(pn.n[2])*H+pn.lo[2]; pn.D=np.maximum(pn.D,(.0012-gz)[None,None,:]).astype(np.float32); G=np.stack(np.meshgrid(*[np.arange(pn.n[i])*H+pn.lo[i] for i in range(3)],indexing="ij"),-1).reshape(-1,3); m=np.abs(pn.D.reshape(-1))<.006; k=pn.D.reshape(-1).copy(); k[m]+=((noise(G[m]*[1,1,1.4],52,3)-.5)*.0052).astype(np.float32); pn.D=k.reshape(pn.n)
trou=pn.mesh("Pantalon",smooth=2); p=V(trou); best=np.full(len(p),9.); ph=np.zeros(len(p))
for s in(-1,1):
    a,b_,c=LEG(s)
    for A,B in((a,b_),(b_,c)):
        d_=B-A; t=np.clip(((p-A)@d_)/(d_@d_),0,1); q=p-A-t[:,None]*d_; dist=np.linalg.norm(q,axis=1); e1=u(np.cross(d_,[0,0,1])); e2=np.cross(e1,u(d_)); an=np.arctan2(q@e2,q@e1); w=dist<best; best=np.where(w,dist,best); ph=np.where(w,an*19*.0195/.0195/2/np.pi*2,ph)
hip=ss(.030,.018,np.abs(p[:,0]))*ss(.040,.020,p[:,1]); phase=np.where(hip>.5,np.abs(p[:,0])/.0068*1.0,ph*1.0); st=ss(-.18,.18,np.sin(phase*np.pi)); col=lerp(C(.66,.60,.50),C(.40,.040,.045),st)*(1+.05*np.sin(p[:,0]*5000)*np.sin(p[:,1]*5000))[:,None]; piece("Body",trou,grime(p,col,.80,40,.46,.70),.94,0,5200,(.6,1900))
# pies de plástico negro con los dedos pintados y desconchados
for s in(-1,1):
    c=LEG(s)[2]; yaw=math.radians(-20*s); rot=np.array(Matrix.Rotation(yaw,3,"Z")); P_=lambda x,y,z:c*[1,1,0]+rot@C(x*s,y,z); ft=Field((c[0]-.045,c[1]-.03,-.002),(c[0]+.045,c[1]+.075,.040),H*.9); ft.cone(P_(0,-.004,.0165),P_(0,.010,.0130),.0125,.0120,.004); ft.cone(P_(0,.006,.0110),P_(.001,.030,.0085),.0118,.0098,.005,flat=.8)
    toes=[]
    for i,(tx,ln,r) in enumerate(((-.0098,.0145,.0052),(-.0040,.0135,.0040),(.0012,.0125,.0037),(.0062,.0108,.0035),(.0108,.0085,.0032))): a=P_(tx*.85,.031-abs(tx)*.35,.0062); b_=P_(tx*1.25,.031+ln-abs(tx)*.35,.0040); ft.cone(a,b_,r,r*.92,.0016); toes.append((a,b_,r))
    fz=np.arange(ft.n[2])*H*.9+ft.lo[2]; ft.D=np.maximum(ft.D,(.0006-fz)[None,None,:]).astype(np.float32); o=ft.mesh("Pie",smooth=1); p=V(o); q=(p-c*[1,1,0])@rot; chip=noise(p,190,4); fw=q[:,1]; paint=ss(.024,.031,fw+(chip-.5)*.022)*ss(.36,.44,chip+.05); col=lerp(np.tile(BLACK*1.6,(len(p),1)),C(.60,.33,.25),paint)
    for a,b_,r in toes: d=np.linalg.norm(p-(b_+[0,0,r*.55]),axis=1); col=lerp(col,NAIL,ss(r*1.02,r*.72,d))
    piece("Body",o,grime(p,col,.55,110),lerp(np.full((len(p),1),.30),np.full((len(p),1),.45),paint)[:,0],0,2600)
# ================= Brazos =================
def brass(p,axis,cen):
    r=np.linalg.norm(np.cross(p-cen,axis),axis=1); rings=np.sin(r*5200+noise(p,60,2)*2)*.05; c=lerp(C(.78,.56,.24),C(.58,.38,.14),ss(.42,.68,noise(p,70,4)))*(1+rings[:,None]); return lerp(c,C(.10,.075,.035),ss(.64,.80,noise(p,120,4))*.6),ss(.40,.7,noise(p,70,4))*.28+.24
for s,part in((-1,"ArmLeft"),(1,"ArmRight")):
    S=C(*JO[part]); EL=C(s*.0800,.012,.0660); WR=C(s*.0215,.0600,.0745); a=Field((min(s*.028,s*.105)-.03*(s<0)*0-.012,-.032,.036),(max(s*.028,s*.105)+.012,.088,.132),H); a.cone(S,EL,.0165,.0140,.004); a.cone(EL,WR,.0140,.0108,.010); arm=a.mesh("Brazo",smooth=1); p=V(arm); piece(part,arm,lerp(C(.020,.013,.010),C(.045,.030,.022),noise(p,400,2)),.95,0,1300,(.7,1500))
    cut_=u(WR-EL); furry(part,arm,lambda q:ss(.003,-.003,(q-WR)@cut_-.001),430000,.0058,lambda q,S=S,EL=EL,WR=WR:np.where((np.linalg.norm(q-WR,axis=1)<np.linalg.norm(q-S,axis=1))[:,None],u(WR-EL),u(EL-S)))
    # mano: palma de canto, dedos hacia delante y abajo por detrás del platillo
    PM=C(s*.0165,.0730,.0755); h=Field((s*.0165-.026,.045,.040),(s*.0165+.026,.118,.105),H*.8); h.cone(WR,PM,.0072,.0070,.003); h.ell(PM+[0,.004,0],(.0050,.0120,.0110),.003); tips=[]
    for i,(dz,ln) in enumerate(((.0078,.0190),(.0027,.0225),(-.0025,.0215),(-.0074,.0170))): b0=PM+[s*.0005,.0125,dz]; m1=b0+[s*.0018,ln*.55,dz*.15-.0012]; e1=m1+[-s*.0008,ln*.50,-.0040]; h.cone(b0,m1,.0034,.0031,.0016); h.cone(m1,e1,.0031,.0027,.0012); tips.append((e1,m1))
    tb=PM+[-s*.001,-.001,.0100]; te=tb+[-s*.0005,.0085,.0105]; h.cone(tb-[0,.003,.004],te,.0036,.0029,.002); tips.append((te,tb)); o=h.mesh("Mano",smooth=1); p=V(o); col=lerp(C(.66,.38,.28),C(.56,.27,.19),noise(p,90,3))
    for e1,m1 in tips: d=np.linalg.norm(p-(e1+u(e1-m1)*.0004+[s*.0014,0,.0006]),axis=1); col=lerp(col,NAIL,ss(.0042,.0032,d+(noise(p,500,2)-.5)*.001))
    piece(part,o,grime(p,col,.75,95,.46,.66),.40,0,3000)
    # platillo: abombado, con borde vuelto y mellas
    ax=C(-s,0,0); cen=PM+[-s*.0085,.006,.000]; prof=[(0,.0060),(.0050,.0057),(.0075,.0040),(.0105,.0026),(.0200,.0014),(.0330,.0003),(.0385,-.0005),(.0400,-.0002),(.0403,-.0010),(.0385,-.0014),(.0330,-.0007),(.0200,.0005),(.0105,.0016),(.0070,.0030),(.0045,.0046),(0,.0050)]; prof=np.array(prof); prof=np.stack([np.interp(np.linspace(0,1,90),np.r_[0,np.cumsum(np.linalg.norm(np.diff(prof,axis=0),axis=1))]/np.linalg.norm(np.diff(prof,axis=0),axis=1).sum(),prof[:,k]) for k in(0,1)],1)
    ng=160; an=np.linspace(0,2*np.pi,ng,endpoint=False); dent=1+.010*np.exp(-((np.angle(np.exp(1j*(an-1.1-s)))/.16)**2))*-3-.006*np.sin(an*3+s)*0; v=[];fc=[]
    for r,k in prof:
        wob=(noise(np.c_[np.cos(an)*r,np.sin(an)*r,an*0+s],60,2)-.5)*.0011*min(1,r/.02); v.append(cen+ax*(-k)[...,None] if False else cen+np.outer(k+wob,ax*-1)*-1+np.c_[an*0,np.cos(an)*r*np.where(r>.03,dent,1),np.sin(an)*r*np.where(r>.03,dent,1)])
    v=np.concatenate(v); I=np.arange(len(prof)-1)[:,None]*ng+np.arange(ng)[None]; J_=np.arange(len(prof)-1)[:,None]*ng+(np.arange(ng)+1)%ng; fc=np.stack([I,J_,J_+ng,I+ng],-1).reshape(-1,4)
    if s>0: fc=fc[:,::-1]
    me=bpy.data.meshes.new("Platillo"); me.from_pydata(v.tolist(),[],fc.tolist()); me.polygons.foreach_set("use_smooth",np.ones(len(fc),bool)); me.update(); o=bpy.data.objects.new("Platillo",me); bpy.context.collection.objects.link(o); c,ro=brass(v,ax,cen); piece(part,o,c,ro,.45,5200)
    k=Field(np.minimum(cen,PM)-.008,np.maximum(cen,PM)+.008,H*.7); k.cone(PM+[0,.006,0],cen+ax*.0025,.0026,.0030,.001); o=k.mesh("Asa",smooth=1); piece(part,o,np.tile(C(.16,.09,.05),(len(V(o)),1)),.7,0,140)
# ================= Llave =================
K0=C(*JO["Key"]); k=Field(K0-[.032,.036,.020],K0+[.032,.012,.020],H*.8); k.cone(K0+[0,.006,0],K0-[0,.018,0],.0028,.0028,.001); k.cone(K0-[0,.0060,0],K0-[0,.0085,0],.0056,.0056,.001)
for s in(-1,1): an=np.linspace(0,2*np.pi,24); k.path(np.stack([K0[0]+s*.0125+np.cos(an)*.0085,np.full(24,K0[1]-.0225),K0[2]+np.sin(an)*.0068],1),.0021,.001)
k.cone(K0-[.004,.0225,0],K0+[.004,-.0225,0],.0034,.0034,.002); o=k.mesh("Llave",smooth=1); p=V(o); c,ro=brass(p,C(0,1,0),K0); piece("Key",o,c,ro+.08,.45,1500)
say("modelado",[(a,o.name,len(o.data.vertices)) for a,o,_ in PIECES][:4],len(PIECES))
# ================= Mechones =================
RAMP=[((.016,.010,.008),(.090,.058,.040)),((.012,.009,.008),(.055,.038,.030)),((.022,.014,.010),(.140,.092,.062)),((.014,.010,.010),(.070,.055,.050))]; STRIP=.03
def tufts(part,q,d,n,l):
    """Púas de 3 caras: normal de la piel en toda la púa, para que el peluche se sombree como una masa blanda."""
    m=len(q); e=np.cross(d,[0,0,1.]); e/=np.maximum(np.linalg.norm(e,axis=1,keepdims=True),1e-6); g=np.cross(d,e); w=(R.uniform(.00045,.00080,m)*1.4)[:,None]; tip=q+d*l[:,None]+[0,0,-1]*(l*.10)[:,None]
    v=np.stack([q+e*w,q-e*.5*w+g*.87*w,q-e*.5*w-g*.87*w,tip],1).reshape(-1,3); nn=np.repeat(n*.75+d*.25,4,0); nn/=np.linalg.norm(nn,axis=1,keepdims=True); b=np.arange(m)[:,None]*4; f=np.concatenate([b+[0,1,3],b+[1,2,3],b+[2,0,3]]); r=R.choice(4,m,p=[.4,.3,.15,.15]); U=np.zeros((m,4,2)); U[:,:3,0]=((r+.04)/4)[:,None]; U[:,3,0]=(r+.96)/4; U[:,:,1]=STRIP*.4; return v,nn,f,U.reshape(-1,2)
TUF=[(a,)+tufts(a,*r) for a,*r in FUR]; say("mechones",sum(len(t[3]) for t in TUF),"triángulos")
if LOOK:
    m=bpy.data.materials.new("pelo"); m.use_nodes=True; t=m.node_tree; b=next(x for x in t.nodes if x.type=="BSDF_PRINCIPLED"); b.inputs["Roughness"].default_value=.8; c=t.nodes.new("ShaderNodeVertexColor"); c.layer_name="Tono"; t.links.new(c.outputs[0],b.inputs["Base Color"])
    for a,v,n,f_,U in TUF:
        me=bpy.data.meshes.new("pelo"); me.from_pydata(v.tolist(),[],f_.tolist()); r=np.minimum((U[:,0]*4).astype(int),3); k=U[:,0]*4-r; q=np.array(RAMP); at=me.color_attributes.new("Tono","FLOAT_COLOR","POINT"); at.data.foreach_set("color",np.c_[q[r,0]*(1-k)[:,None]+q[r,1]*k[:,None],np.ones(len(v))].astype(np.float32).ravel()); me.materials.append(m); o=bpy.data.objects.new("pelo",me); bpy.context.collection.objects.link(o)
    bpy.ops.mesh.primitive_plane_add(size=3,location=(0,0,0)); g=bpy.data.materials.new("suelo"); g.use_nodes=True; next(x for x in g.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(.20,.14,.09,1); bpy.context.object.data.materials.append(g)
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.35,.32,.28,1); w.node_tree.nodes["Background"].inputs[1].default_value=.8
    def lamp(at,e,s): d=bpy.data.lights.new("l","AREA"); d.energy=e; d.size=s; o=bpy.data.objects.new("l",d); o.location=at; o.rotation_euler=(Vector((0,.02,.12))-Vector(at)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    lamp((-.5,.8,.8),9,.4); lamp((.7,.4,.5),3,.3); sc.cycles.samples=48; sc.render.resolution_x,sc.render.resolution_y=760,1000; cam=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co); sc.camera=co; cam.lens=70
    for name,at,to in(("frente",(.02,.80,.24),(0,.03,.108)),("lado",(.62,.50,.20),(0,.03,.105)),("cara",(-.08,.42,.22),(0,.03,.175)),("detras",(-.40,-.62,.26),(0,.0,.11))):
        co.location=at; co.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/mono_{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
