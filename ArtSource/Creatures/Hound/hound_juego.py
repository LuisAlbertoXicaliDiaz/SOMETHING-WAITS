"""Dogdi, del modelo alto (salida/hound_alto.blend, de hound.py) al juego: malla ligera, texturas horneadas, esqueleto de cuadrúpedo y pesos.
blender -b salida/hound_alto.blend --python hound_juego.py      Deja Rediseno/salida/Hound.bin/.json, las texturas en Assets y Hound.blend (malla y esqueleto, para hound_mover.py)."""
import sys,os,math,time,json; sys.dont_write_bytecode=True
HERE_=os.path.dirname(os.path.abspath(__file__)).replace("\\","/"); sys.path[:0]=[HERE_,HERE_+"/../Rediseno"]
from util import *
from hound_medidas import *
from mathutils.kdtree import KDTree
T0=time.time(); say=lambda *a: print("[JUEGO %5.1f]"%(time.time()-T0),*a,flush=True); SIZE=int(os.environ.get("ATLAS","4096")); NAME="Hound"; swap=lambda a: np.asarray(a)[...,[0,2,1]]; u=lambda v: np.asarray(v,float)/np.linalg.norm(v)
sc=bpy.context.scene; ob=bpy.data.objects
try:
    pr=bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type="OPTIX"; pr.get_devices()
    for d in pr.devices: d.use=d.type=="OPTIX"
    sc.cycles.device="GPU"
except Exception as e: say("sin GPU",e)
for o in [o for o in ob if o.type in("LIGHT","CAMERA") or o.name.split(".")[0] in("suelo","pared")]: bpy.data.objects.remove(o)
# ---------- esqueleto ----------
names=[];parent=[];pos=[]
def bone(n,par,at): names.append(n); parent.append(-1 if par is None else names.index(par)); pos.append(np.asarray(at,float)); return len(names)-1
for n,p in(("Hips",None),("Spine","Hips"),("Chest","Spine"),("Neck","Chest"),("Neck2","Neck"),("Head","Neck2"),("Jaw","Head")): bone(n,p,J[n])
M=lambda s: np.array([s,1,1]); SIDE=(("Left",-1),("Right",1)); EYE=CH+[.0405,.0735,.0285]; EAR=CH+[.055,-.040,.058]
for q,s in SIDE: bone(q+"Ear","Head",EAR*M(s))
for q,s in SIDE: bone(q+"Eye","Head",EYE*M(s))
for q,s in SIDE: bone(q+"Lid","Head",EYE*M(s))
for i in range(4): bone(f"Tail{i}","Hips" if i==0 else f"Tail{i-1}",TAIL[i])
for q,s in SIDE:
    for n,p in(("Scapula","Chest"),("UpperArm",q+"Scapula"),("Forearm",q+"UpperArm"),("Hand",q+"Forearm"),("Fingers",q+"Hand"),("Thigh","Hips"),("Shin",q+"Thigh"),("Foot",q+"Shin"),("Toes",q+"Foot")): bone(q+n,p,J[n]*M(s))
own=len(names); I_=names.index; chains=[]
ENDS=dict(Hips=J["Spine"],Spine=J["Chest"],Chest=J["Neck"],Neck=J["Neck2"],Neck2=J["Head"],Head=CH+[0,.10,-.01],Jaw=CH+[0,.12,-.09],Tail0=TAIL[1],Tail1=TAIL[2],Tail2=TAIL[3],Tail3=TAIL[5])
for q,s in SIDE:
    for a,b in(("Scapula","UpperArm"),("UpperArm","Forearm"),("Forearm","Hand"),("Hand","Fingers"),("Thigh","Shin"),("Shin","Foot"),("Foot","Toes")): ENDS[q+a]=J[b]*M(s)
    ENDS[q+"Fingers"]=J["Fingers"]*M(s)+[0,.055,-.018]; ENDS[q+"Toes"]=J["Toes"]*M(s)+[0,.055,-.016]; ENDS[q+"Ear"]=EAR*M(s)+[s*.035,-.02,.075]; ENDS[q+"Eye"]=ENDS[q+"Lid"]=EYE*M(s)+[0,.03,0]
# ---------- malla ligera ----------
dg=lambda: bpy.context.evaluated_depsgraph_get()
def dup(o,name): me=bpy.data.meshes.new_from_object(o.evaluated_get(dg())); me.transform(o.matrix_world); c=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(c); return c
def light(l,goal):
    me=l.data; me.calc_loop_triangles(); m=l.modifiers.new("d","DECIMATE"); m.ratio=min(1,goal/len(me.loop_triangles)); m.use_collapse_triangulate=True; me=bpy.data.meshes.new_from_object(l.evaluated_get(dg())); l.modifiers.clear(); l.data=me; me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool)); return l
pre=lambda *k: [o for o in ob if o.name.split(".")[0] in k and not o.name.startswith("L_")]
eyel=[]
for q in "ID": e=ob["Ojo"+q]; bpy.ops.mesh.primitive_uv_sphere_add(segments=14,ring_count=9,radius=ER); l=bpy.context.object; l.name="L_ojo"+q; l.matrix_world=e.matrix_world.copy(); l=dup(l,"L_ojo_"+q); bpy.data.objects.remove(ob["L_ojo"+q]); l.data.polygons.foreach_set("use_smooth",np.ones(len(l.data.polygons),bool)); eyel.append(l)
bpy.ops.object.select_all(action="DESELECT"); plate=dup(ob["placa"],"L_placa"); plate=light(plate,44)
FIN=[(ob["L_cuerpo"],pre("piel","musculo_c","hueso_c","pelo_cuerpo"),10800,1.,.013,.040,"body"),(ob["L_cabeza"],pre("cabeza","musculo","craneo","encia","lengua","labio","cerco","pelo_cabeza"),10300,2.1,.007,.022,"head"),(ob["L_dientes"],pre("dientes"),0,2.,.0012,.004,"teeth")]
for q in "DI": FIN.append((dup(ob["oreja"+q],"L_oreja"+q),pre("oreja"+q,"pelo_oreja"+q),330,1.3,.006,.020,"ear"+q))
for q,l in zip("ID",eyel): FIN.append((l,pre("Ojo"+q),0,3.2,.0015,.004,"eye"+q))
for q in "ID": FIN.append((dup(ob["Parpado"+q],"L_parpado"+q),pre("Parpado"+q),0,1.,.001,.003,"lid"+q))
FIN+=[(ob["L_collar"],pre("collar","remache"),0,1.4,.004,.010,"collar"),(plate,pre("placa","letras"),0,3.2,.0015,.004,"plate")]
for l,_,g,*_r in FIN:
    if g: light(l,g)
    l.data.materials.clear()
    for a in [a.name for a in l.data.color_attributes]: l.data.color_attributes.remove(l.data.color_attributes[a])
say("ligero",{k:sum(len(p.vertices)-2 for p in l.data.polygons) for l,*_,k in FIN})
# ---------- pesos ----------
W={}
def one(j,n): w=np.zeros((n,4)); w[:,0]=1; i=np.zeros((n,4),int); i[:,0]=j; return i,w
def topk(f): i=np.argsort(-f,1)[:,:4]; w=np.take_along_axis(f,i,1); return i,w/w.sum(1,keepdims=True)
arm=bpy.data.armatures.new("Esqueleto"); ao=bpy.data.objects.new("Esqueleto",arm); bpy.context.collection.objects.link(ao); bpy.ops.object.select_all(action="DESELECT"); bpy.context.view_layer.objects.active=ao; ao.select_set(True); bpy.ops.object.mode_set(mode="EDIT")
for j,n in enumerate(names):
    e=arm.edit_bones.new(n); e.head=pos[j]; e.tail=ENDS[n]; e.align_roll(Vector((1,0,0)).cross((e.tail-e.head).normalized()))
    if parent[j]>=0: e.parent=arm.edit_bones[names[parent[j]]]
    e.use_deform=not any(k in n for k in("Eye","Lid","Ear","Jaw","Head"))
bpy.ops.object.mode_set(mode="OBJECT"); lb=ob["L_cuerpo"]; ao.scale=lb.scale=(10,10,10); lb.select_set(True); bpy.context.view_layer.objects.active=ao; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); bpy.ops.object.parent_set(type="ARMATURE_AUTO")   # a tamaño real, el reparto de calor de Blender no converge
lb.parent=None; lb.matrix_world=Matrix.Identity(4); setV(lb,V(lb)/10); ao.scale=(.1,.1,.1); lb.select_set(False); ao.select_set(True); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
p=V(lb); nv=len(p); full=np.zeros((nv,own)); gi={g.index:I_(g.name) for g in lb.vertex_groups}
for v in lb.data.vertices:
    for g in v.groups: full[v.index,gi[g.group]]=g.weight
lost=full.sum(1)<.05; say("sin peso",int(lost.sum()),"de",nv)
if lost.any():
    use=[(I_(n),np.array(pos[I_(n)]),np.array(ENDS[n])) for n in names if arm.bones[n].use_deform]; ds=[]
    for j,a,c in use: t=np.clip(((p-a)@(c-a))/((c-a)@(c-a)),0,1); ds.append(np.linalg.norm(p-a-t[:,None]*(c-a),axis=1))
    w_=1/np.maximum(np.stack(ds,1),.008)**6; tmp=np.zeros_like(full); tmp[:,[x[0] for x in use]]=w_; full[lost]=tmp[lost]
lb.parent=None; lb.modifiers.clear(); lb.vertex_groups.clear(); full/=full.sum(1,keepdims=True); ed=np.empty(len(lb.data.edges)*2,int); lb.data.edges.foreach_get("vertices",ed); ed=ed.reshape(-1,2)
def soften(f,k):
    for _ in range(k): a=f.copy(); c=np.ones(len(f)); np.add.at(a,ed[:,0],f[ed[:,1]]); np.add.at(a,ed[:,1],f[ed[:,0]]); np.add.at(c,ed.ravel(),1); f=a/c[:,None]
    return f
full=soften(full,2)
# el cuello se reparte igual en la malla del cuerpo y en la de la cabeza, que se solapan: por la altura a lo largo del cuello
NK=[J["Chest"]+[0,.10,-.03],J["Neck"],J["Neck2"],J["Head"]]; axis=u(J["Head"]-J["Neck"])
def neck(q):
    t=(q-J["Neck"])@axis; l1=np.linalg.norm(J["Neck2"]-J["Neck"]); l2=np.linalg.norm(J["Head"]-J["Neck"]); f=np.zeros((len(q),own)); a=ss(-.05,.055,t); b=ss(l1-.045,l1+.045,t); c=ss(l2-.050,l2+.010,t); f[:,I_("Chest")]=1-a; f[:,I_("Neck")]=a*(1-b); f[:,I_("Neck2")]=a*b*(1-c); f[:,I_("Head")]=a*b*c; return f,t
nf,t=neck(p); k=ss(.0,.06,t)*ss(.16,.20,p[:,1])*ss(.56,.62,p[:,2]); full=full*(1-k[:,None])+nf*k[:,None]
W["body"]=topk(full); fh=ob["L_cabeza"]; q=V(fh); ql=q-CH
fy=np.array([-.05,-.008,.017,.045,.073,.100,.123,.140,.149,.152]); fz=np.array([.026,.026,.001,-.021,-.038,-.051,-.0605,-.067,-.0695,-.070]); zm=lambda Y: np.interp(Y,fy,fz)
def jaw(l):
    wd=np.interp(l[:,1],[-.060,-.026,-.010],[.045,.012,.0015]); return ss(wd,-wd,l[:,2]-zm(l[:,1]))*ss(-.062,-.022,l[:,1])
hf,_=neck(q); front=ss(-.055,-.030,ql[:,1])[:,None]; hd=np.zeros_like(hf); hd[:,I_("Head")]=1; hf=hf*(1-front)+hd*front; jw=jaw(ql); hf*=(1-jw)[:,None]; hf[:,I_("Jaw")]+=jw; W["head"]=topk(hf)
tl=ob["L_dientes"]; up=np.empty(len(tl.data.vertices),np.float32); tl.data.attributes["arriba"].data.foreach_get("value",up); i,w=one(I_("Head"),len(up)); i[up<0,0]=I_("Jaw"); W["teeth"]=(i,w)
for l,*_,k in FIN:
    n=len(l.data.vertices)
    if k.startswith("ear"):
        q_="Right" if k[3]=="D" else "Left"; e=I_(q_+"Ear"); d_=np.linalg.norm(V(l)-pos[e],axis=1); a=ss(.004,.028,d_); i,w=one(e,n); w[:,0]=a; i[:,1]=I_("Head"); w[:,1]=1-a; W[k]=(i,w)
    elif k[:3] in("eye","lid"): W[k]=one(I_(("Right" if k[3]=="D" else "Left")+k[:3].capitalize()),n)
    elif k=="collar": W[k]=one(I_("Neck"),n)
# ---------- lo que cuelga: cadena, placa y baba ----------
CHAIN=sorted(pre("cadena"),key=lambda o:-o.location.z); RINGS=CHAIN+pre("aro_placa"); zc=[o.location.copy() for o in CHAIN]; row=[]
for i in range(3): row.append(bone(f"Colgante_tiras_0_{i}","Neck" if i==0 else f"Colgante_tiras_0_{i-1}",np.array(zc[i*2])+[0,0,.008]))
chains.append((row,np.array(zc[-1])-[0,0,.009])); rg=np.array(ob["aro_placa"].location); pt=bone("Colgante_tiras_1_0","Neck",rg+[0,0,.010]); chains.append(([pt],rg-[0,-.004,.058])); W["plate"]=one(pt,len(plate.data.vertices))
# ---------- piezas de color liso ----------
CLARO,OSCURO,SANGRE=np.array([.64,.60,.555]),np.array([.016,.0145,.0145]),np.array([.11,.008,.006]); NT=0; CARD=.125; PELO=[(.03,0,95),(.22,0,95),(.42,0,95),(.62,0,95),(.86,0,95),(.25,.85,80),(.75,.85,80),(.10,0,46)]   # cada mechón pintado: tono, sangre y pelos
CELL=[((.030,.022,.016),(.012,.009,.008),.34,0.),((.22,.20,.18),(.30,.29,.27),.40,.6),((.36,.10,.075),(.50,.24,.19),.10,0.)]; NC=len(CELL); STRIP=CARD+.012
OUTP=[]
def cellu(k,t): return np.c_[(k+.06+.88*np.asarray(t,float))/NC,np.full(len(t),CARD+.005)]
def put(name,v,n,f,w,uv): OUTP.append(dict(name=name,v=np.asarray(v),n=np.asarray(n),f=np.asarray(f),wi=w[0],ww=w[1],uv=uv))
def tube(p,r,keep,sides):
    n=len(p); t=np.linspace(0,1,keep); src=np.linspace(0,1,n); p=np.stack([np.interp(t,src,p[:,c]) for c in range(3)],1); r=np.interp(t,src,np.broadcast_to(r,n)); tg=np.gradient(p,axis=0); tg/=np.linalg.norm(tg,axis=1)[:,None]+1e-9; e=np.cross(tg[0],[0,0,1.] if abs(tg[0][2])<.9 else [1.,0,0]); e/=np.linalg.norm(e); vs=[];ns=[]
    for k in range(keep): e=e-tg[k]*(e@tg[k]); e/=np.linalg.norm(e); g=np.cross(tg[k],e); an=np.linspace(0,2*np.pi,sides,endpoint=False); o_=np.cos(an)[:,None]*e+np.sin(an)[:,None]*g; vs.append(p[k]+o_*r[k]); ns.append(o_)
    fs=[]
    for k in range(keep-1):
        for q in range(sides): a,c=k*sides+q,k*sides+(q+1)%sides; fs+=[(a,c,c+sides),(a,c+sides,a+sides)]
    return np.concatenate(vs),np.concatenate(ns),np.array(fs),np.repeat(t,sides)
cl=ob["garras"]
for s_ in cl.data.splines:
    a=np.array([x.co[:3] for x in s_.points]); r=np.array([x.radius for x in s_.points]); v,n,f,t=tube(a,r,4,4); c=a[0]; q_="Left" if c[0]<0 else "Right"; put("garras",v,n,f,one(I_(q_+("Fingers" if c[1]>-.1 else "Toes")),len(v)),cellu(NT,t))
for k,o in enumerate(RINGS):
    r,tt=(.012,.0022) if o.name.startswith("aro") else (.0072,.0021); an=np.linspace(0,2*np.pi,9); c=np.c_[r*np.cos(an),r*np.sin(an),0*an]; mw=np.array(o.matrix_world); v,n,f,t=tube(c@mw[:3,:3].T+mw[:3,3],tt,9,3); put("aros",v,n,f,one(pt if o.name.startswith("aro") else row[min(k//2,2)],len(v)),cellu(NT+1,(t*3)%1))
rb=np.random.default_rng(4); fine_y=lambda x: np.interp(abs(x),[0,.034,.057,.0725],[.150,.139,.100,.045])
for g,(x,ln) in enumerate(((.022,.120),(-.036,.075),(.055,.060),(-.010,.050),(.040,.090),(-.056,.105),(.006,.035),(-.024,.060))):
    y=fine_y(x); a=CH+[x*1.05,y+.004,zm(y)-.027]; pr="Jaw"; ids=[I_("Jaw")]; r_=[]
    for k in range(2): r_.append(bone(f"Colgante_baba_{g}_{k}",pr,a-[0,0,ln*.5*k])); pr=names[r_[-1]]
    chains.append((r_,a-[0,0,ln])); t=np.linspace(0,1,9); pts=a+np.c_[.0012*np.sin(t*5+g),0*t,-ln*t]; rr=.0011*(.45+.9*(1-t)**3)+.0019*np.exp(-((t-.95)/.05)**2); v,n,f,tt=tube(pts,rr,8,3); i,w=one(r_[0],len(v)); i[:,1]=r_[1]; a_=ss(.35,.65,tt); w[:,0]=1-a_; w[:,1]=a_; put("baba",v,n,f,(i,w),cellu(NT+2,tt))
TF=np.load(HERE_+"/salida/mechones.npy"); kd={}
for key,l in(("body",lb),("head",fh)):
    c=V(l); t_=KDTree(len(c)); [t_.insert(x,i) for i,x in enumerate(c)]; t_.balance(); kd[key]=t_
for key,l in(("earD",FIN[3][0]),("earI",FIN[4][0])):
    c=V(l); t_=KDTree(len(c)); [t_.insert(x,i) for i,x in enumerate(c)]; t_.balance(); kd[key]=t_
vs,ns,fs,us,wi,ww=[],[],[],[],[],[]; b0=0; rc=np.random.default_rng(3); lv_=np.array([x[0] for x in PELO[:5]])
_q=TF[:,:3]-CH; TF=TF[~((TF[:,12]==0)&(np.abs(_q[:,0])<.065)&(_q[:,1]>-.105)&(_q[:,2]>-.085)&(_q[:,2]<.05))]     # el cuello que asoma por el fondo de la boca abierta va sin mechones
for r in TF:
    p0,nn,f,L_,tone,rise,kind,go=r[:3],r[3:6],r[6:9],r[9],r[10],r[11],int(r[12]),r[13]; key=("body","head","earD","earI")[kind]; f=u(f); sd=u(np.cross(f,nn)); a=rc.normal(0,.42); sr=sd*math.cos(a)+nn*math.sin(a); wd=max(L_*.42,.0075)*rc.uniform(.85,1.2)
    cell=(5 if tone<.45 else 6) if go>.38 else 7 if rise>.95 and kind==0 else int(np.argmin(np.abs(lv_-tone))); v=[]; n_=[]
    for t in(0.,.5,1.):
        c=p0-nn*.0022+(nn*(t-.55*t*t)*rise+f*.9*t**1.1)*L_
        for q in(-1,1): x=c+sr*q*wd*(1.-.12*t); x[2]=max(x[2],.001); v.append(x); n_.append(u(nn*.85+f*.22*t+sd*q*.38))
    m=rc.random()<.5; e=.012; uu=[((cell+((1-q) if m else q)*(1-2*e)+e)/8,(.004+.988*t)*CARD) for t in(0.,.5,1.) for q in(0,1)]; vs.append(v); ns.append(n_); fs+=[(b0,b0+1,b0+3),(b0,b0+3,b0+2),(b0+2,b0+3,b0+5),(b0+2,b0+5,b0+4)]; b0+=6; us.append(uu); i=kd[key].find(p0)[1]; wi.append(np.tile(W[key][0][i],(6,1))); ww.append(np.tile(W[key][1][i],(6,1)))
put("mechones",np.concatenate(vs),np.concatenate(ns),fs,(np.concatenate(wi),np.concatenate(ww)),np.concatenate(us)); cnt={}
for x in OUTP: cnt[x["name"]]=cnt.get(x["name"],0)+len(x["f"])
say("lisas",cnt)
# ---------- desplegado ----------
bpy.ops.object.select_all(action="DESELECT")
for l,*_ in FIN:
    while l.data.uv_layers: l.data.uv_layers.remove(l.data.uv_layers[0])
    l.data.uv_layers.new(name="Atlas"); l.hide_viewport=False; l.select_set(True); bpy.context.view_layer.objects.active=l
def uvs(l): a=np.empty(len(l.data.loops)*2,np.float32); l.data.uv_layers["Atlas"].data.foreach_get("uv",a); return a.reshape(-1,2)
def setuv(l,a): l.data.uv_layers["Atlas"].data.foreach_set("uv",np.asarray(a,np.float32).ravel()); l.data.update()
# El empaquetado de Blender no sale igual dos veces: se guarda con las texturas y, sin hornear, se reutiliza.
UVF=HERE_+"/salida/despliegue.npz"
if os.environ.get("SINHORNEAR"):
    with np.load(UVF) as z:
        for i,(l,*_) in enumerate(FIN): assert len(z[f"u{i}"])==len(l.data.loops),"la malla ha cambiado: hay que hornear"; setuv(l,z[f"u{i}"])
else:
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(64),island_margin=0,area_weight=0,correct_aspect=False,scale_to_bounds=False); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode="OBJECT")
    for l,_,_,k,*_r in FIN: setuv(l,uvs(l)*k)
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(rotate=True,scale=True,margin_method="FRACTION",margin=.0012,shape_method="CONCAVE"); bpy.ops.object.mode_set(mode="OBJECT")
    for l,*_ in FIN: setuv(l,uvs(l)*[.998,.998-STRIP]+[.001,STRIP+.001])
    uvsave={f"u{i}":uvs(l) for i,(l,*_) in enumerate(FIN)}
say("desplegado")
# ---------- texturas ----------
OT=os.path.normpath(HERE_+"/../../../Assets/_Project/Art/Creatures/Hound")+"/"
if not os.environ.get("SINHORNEAR"):
    sc.cycles.samples=5; sc.cycles.use_denoising=False; bk=sc.render.bake; bk.use_clear=False; bk.margin=0
    im={k:bpy.data.images.new("H_"+k,SIZE,SIZE,alpha=True,float_buffer=True) for k in("color","brillo","normal","emision","sombra")}
    for i in im.values(): i.colorspace_settings.name="Non-Color"; i.pixels.foreach_set(np.zeros(len(i.pixels),np.float32))
    rig={}
    for m in {m for _,h,*_ in FIN for o in h for m in o.data.materials if m}:
        t=m.node_tree; b=next(n for n in t.nodes if n.type=="BSDF_PRINCIPLED"); out=next(n for n in t.nodes if n.type=="OUTPUT_MATERIAL"); em=t.nodes.new("ShaderNodeEmission"); I=b.inputs
        if not I["Base Color"].links: k=t.nodes.new("ShaderNodeRGB"); k.outputs[0].default_value=I["Base Color"].default_value; t.links.new(k.outputs[0],I["Base Color"])
        cb=t.nodes.new("ShaderNodeCombineColor"); cb.inputs[0].default_value=I["Metallic"].default_value; coat=I["Coat Weight"].default_value
        if I["Roughness"].links: r=t.nodes.new("ShaderNodeMath"); r.operation="MULTIPLY"; r.inputs[1].default_value=1-.45*coat; t.links.new(I["Roughness"].links[0].from_socket,r.inputs[0]); t.links.new(r.outputs[0],cb.inputs[1])
        else: cb.inputs[1].default_value=I["Roughness"].default_value*(1-.45*coat)
        e=t.nodes.get("EMISION"); rig[m]=(t,b,out,em,dict(color=I["Base Color"].links[0].from_socket,brillo=cb.outputs[0],emision=e.outputs[2] if e else None))
    def mode(k):
        for t,b,out,em,s_ in rig.values():
            if k=="normal": t.links.new(b.outputs[0],out.inputs[0]); continue
            for l in list(em.inputs[0].links): t.links.remove(l)
            em.inputs[0].default_value=(0,0,0,1)
            if s_[k] is not None: t.links.new(s_[k],em.inputs[0])
            t.links.new(em.outputs[0],out.inputs[0])
    tm=bpy.data.materials.new("destino"); tm.use_nodes=True; tn=tm.node_tree.nodes.new("ShaderNodeTexImage"); tm.node_tree.nodes.active=tn
    for l,*_ in FIN: l.data.materials.append(tm)
    for k in im:
        tn.image=im[k]
        if k=="sombra":
            bk.use_selected_to_active=False; sc.cycles.samples=40; sc.world=sc.world or bpy.data.worlds.new("w"); sc.world.light_settings.distance=.13
            for o in ob: o.hide_render=o not in [x[0] for x in FIN]
            for l,*_ in FIN: bpy.ops.object.select_all(action="DESELECT"); l.select_set(True); bpy.context.view_layer.objects.active=l; bpy.ops.object.bake(type="AO")
            say("sombra"); continue
        mode(k); bk.use_selected_to_active=True
        for o in ob: o.hide_render=True
        for l,h,_,_,cage,ray,key in FIN:
            if k=="emision" and not key.startswith("eye"): continue
            bk.cage_extrusion=cage; bk.max_ray_distance=ray; bpy.ops.object.select_all(action="DESELECT")
            for o in h: o.hide_viewport=False; o.hide_render=False; o.select_set(True)
            l.hide_render=False; l.select_set(True); bpy.context.view_layer.objects.active=l; bpy.ops.object.bake(type="NORMAL" if k=="normal" else "EMIT"); l.hide_render=True; say("  ",k,key)
            for o in h: o.hide_render=True
        say("textura",k)
    def fill(a,k=10):
        ok=a[:,:,3]>.5; c=a[:,:,:3]
        for _ in range(k):
            s_=np.zeros_like(c); n=np.zeros(ok.shape,np.float32)
            for ax,dv in((0,1),(0,-1),(1,1),(1,-1)): r=np.roll(ok,dv,ax); s_+=np.roll(c,dv,ax)*r[:,:,None]; n+=r
            j=(~ok)&(n>0); c[j]=s_[j]/n[j][:,None]; ok=ok|j
        c[~ok]=c[a[:,:,3]>.5].mean(0); return c
    OT=os.path.normpath(HERE_+"/../../../Assets/_Project/Art/Creatures/Hound")+"/"; os.makedirs(OT,exist_ok=True)
    np.savez(UVF,**uvsave)
    def save(name,c,srgb):
        h,w=c.shape[:2]; i=bpy.data.images.new(name,w,h,alpha=c.shape[2]==4); i.colorspace_settings.name="Non-Color"; c=np.clip(c,0,1)
        if srgb: g_=c[:,:,:3]; c=np.dstack([np.where(g_<=.0031308,g_*12.92,1.055*np.maximum(g_,1e-6)**(1/2.4)-.055),c[:,:,3:]])
        if c.shape[2]==3: c=np.concatenate([c,np.ones((h,w,1),c.dtype)],2)
        i.pixels.foreach_set(c.astype(np.float32).ravel()); i.filepath_raw=OT+name+".png"; i.file_format="PNG"; i.save()
    half=lambda c: (c[::2,::2]+c[1::2,::2]+c[::2,1::2]+c[1::2,1::2])/4
    X={}
    for k,i in im.items():
        a=np.empty(len(i.pixels),np.float32); i.pixels.foreach_get(a); a=a.reshape(SIZE,SIZE,4)
        if k=="emision": X[k]=a[:,:,:3]*(a[:,:,3:]>.5)
        else: X[k]=fill(a)
    alfa=np.ones((SIZE,SIZE,1),np.float32); q0=SIZE//8; hC=int(SIZE*CARD); rp=np.random.default_rng(12); z=SIZE/4096
    for cx_,(tone,red,count) in enumerate(PELO):
        co=np.zeros((hC,q0,3),np.float32); al=np.zeros((hC,q0),np.float32); no=np.zeros((hC,q0,2),np.float32); T_=np.linspace(0,1,1400); cc=np.linspace(.14,.86,5 if count>60 else 7)+rp.normal(0,.03,5 if count>60 else 7); base=OSCURO+(CLARO-OSCURO)*tone**1.25; co[:]=base*.8
        for k in range(count):
            x0=rp.uniform(.07,.93); c=cc[np.argmin(np.abs(cc-x0-rp.normal(0,.05)))]; ln=rp.uniform(.55,.98)*(1-.35*abs(2*x0-1)**2.5); x=x0+(c-x0)*.72*T_**1.4+rp.normal(0,.035)*np.sin(T_*rp.uniform(1.5,3.5)+rp.uniform(0,6))*T_; x=x*q0; y=T_*ln*(hC-2); w=(3.3*(1-.80*T_)+.75)*z*rp.uniform(.8,1.3); tn=np.clip(tone+rp.normal(0,.14),0,1); cl=(OSCURO+(CLARO-OSCURO)*tn**1.25)*np.exp(rp.normal(0,.25)); bl=(red*ss(.15,.75,T_))[:,None]; cl=(cl*(1-bl)+SANGRE*rp.uniform(.6,1.5)*bl)*(.22+.95*T_)[:,None]; m_=int(np.ceil(w.max()))+1
            for o_ in range(-m_,m_+1):
                xi=np.floor(x+o_).astype(int); d_=(xi+.5-x)/w; ok=(np.abs(d_)<=1)&(xi>=0)&(xi<q0); yi=y.astype(int)[ok]; xi=xi[ok]; co[yi,xi]=cl[ok]; al[yi,xi]=1; no[yi,xi,0]=d_[ok]*.62
        s_=slice(cx_*q0,(cx_+1)*q0); X["color"][:hC,s_]=co; alfa[:hC,s_,0]=al; X["normal"][:hC,s_]=np.dstack([.5+.5*no[:,:,0],np.full_like(al,.5),.5+.5*np.sqrt(1-no[:,:,0]**2)]); X["brillo"][:hC,s_]=(0,.52,0); X["sombra"][:hC,s_]=1
    qa,qh=hC,int(SIZE*(CARD+.0105))
    for c_,(a,b,ro,me_) in enumerate(CELL):
        x0,x1=int(SIZE*c_/NC),int(SIZE*(c_+1)/NC); t=np.clip((np.linspace(0,1,x1-x0)-.06)/.88,0,1)[None,:,None]; X["color"][qa:qh,x0:x1]=np.array(a)*(1-t)+np.array(b)*t; X["brillo"][qa:qh,x0:x1]=(me_,ro,0); X["sombra"][qa:qh,x0:x1]=1; X["normal"][qa:qh,x0:x1]=(.5,.5,1)
    ao_=X["sombra"][:,:,:1]; save("Hound_color",np.dstack([X["color"]*(.40+.60*ao_),alfa]),True); save("Hound_normal",X["normal"],False); m_=half(np.dstack([X["brillo"][:,:,0],ao_[:,:,0],np.zeros_like(ao_[:,:,0]),1-X["brillo"][:,:,1]])); save("Hound_mask",m_,False); save("Hound_emision",half(X["emision"]),True); say("guardadas")
# ---------- malla final ----------
Vv,Nn,Uu,Ff,Wi,Ww,keep=[],[],[],[],[],[],[]; b0=0
for l,*_,k in FIN:
    me=l.data; me.calc_loop_triangles(); lt=np.array([t.loops[:] for t in me.loop_triangles]); lv=np.empty(len(me.loops),np.int32); me.loops.foreach_get("vertex_index",lv); uv=uvs(l); key=np.c_[lv,np.round(uv*65536).astype(np.int64)]; _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); vi=lv[first]; Vv.append(V(l)[vi]); Nn.append(N(l)[vi]); Uu.append(uv[first]); f=inv.reshape(-1)[lt]; Ff.append(f+b0); Wi.append(W[k][0][vi]); Ww.append(W[k][1][vi]); keep.append(np.full(len(f),k.startswith("lid"))); b0+=len(vi)
for x in OUTP: Vv.append(x["v"]); Nn.append(x["n"]); Uu.append(x["uv"]); Ff.append(x["f"]+b0); Wi.append(x["wi"]); Ww.append(x["ww"]); keep.append(np.full(len(x["f"]),x["name"]=="mechones")); b0+=len(x["v"])
sizes=[len(x) for x in Vv]; Vv,Nn,Uu,Ff,Wi,Ww,keep=map(np.concatenate,(Vv,Nn,Uu,Ff,Wi,Ww,keep)); Ww=Ww/np.maximum(Ww.sum(1,keepdims=True),1e-9); Nn=Nn/np.maximum(np.linalg.norm(Nn,axis=1),1e-9)[:,None]
# los párpados, hacia fuera del ojo; lo demás, según sus normales; los mechones ya llevan las dos caras
at=0
for (l,*_,k),n_ in zip(FIN,sizes):
    if k.startswith("lid"): s_=slice(at,at+n_); c=EYE*M(1 if k[3]=="D" else -1); Nn[s_]=(Vv[s_]-c)/np.linalg.norm(Vv[s_]-c,axis=1)[:,None]
    at+=n_
geo=np.cross(Vv[Ff[:,1]]-Vv[Ff[:,0]],Vv[Ff[:,2]]-Vv[Ff[:,0]]); fl=np.einsum("ij,ij->i",geo,Nn[Ff].sum(1))<0; fl&=~(keep&(Ff[:,0]>=sum(sizes[:len(FIN)]))); Ff[fl]=Ff[fl][:,[0,2,1]]
rv,rn=swap(Vv),swap(Nn); RF=Ff[:,[0,2,1]]; say("FINAL",len(rv),"vértices",len(Ff),"triángulos, caja",rv.min(0).round(3),rv.max(0).round(3),"huesos",len(names)); SAL=HERE_+"/../Rediseno/salida/"
with open(SAL+NAME+".bin","wb") as fo:
    w=lambda t,a:fo.write(np.asarray(a,t).tobytes()); w("<i4",[len(rv),len(RF)]); w("<f4",rv); w("<f4",rn); w("<f4",Uu); w("<i4",Wi); w("<f4",Ww); w("<i4",RF)
rel=[swap(p_) for p_ in pos]; json.dump(dict(huesos=[dict(nombre=n,padre=int(q),x=float(r[0]),y=float(r[1]),z=float(r[2]),giro=[0.,0.,0.,1.]) for n,q,r in zip(names,parent,rel)],cadenas=[dict(huesos=[int(i) for i in c[0]],x=float(swap(c[1])[0]),y=float(swap(c[1])[1]),z=float(swap(c[1])[2])) for c in chains],emision=3.,abre=[],propios=own),open(SAL+NAME+".json","w"),indent=1)
# ---------- Hound.blend: lo mismo que va al juego, con su esqueleto, para animarlo ----------
me=bpy.data.meshes.new("Dogdi"); me.from_pydata(Vv.tolist(),[],Ff.tolist()); me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool)); ul=me.uv_layers.new(name="Atlas"); li=np.empty(len(me.loops),np.int32); me.loops.foreach_get("vertex_index",li); ul.data.foreach_set("uv",Uu[li].astype(np.float32).ravel()); me.normals_split_custom_set_from_vertices(Nn.tolist())
def solid(j):
    while j>=own: j=parent[j]
    return j
acc=np.zeros((len(Vv),own),np.float32); sj=np.array([solid(j) for j in range(len(names))]); [np.add.at(acc,(np.arange(len(Vv)),sj[Wi[:,c]]),Ww[:,c]) for c in range(4)]
for n in [o.name for o in ob if o.name!=ao.name]: bpy.data.objects.remove(ob[n])
do=bpy.data.objects.new("Dogdi",me); bpy.context.collection.objects.link(do); [do.vertex_groups.new(name=n) for n in names[:own]]
for j in range(own):
    for i in np.flatnonzero(acc[:,j]>1e-4): do.vertex_groups[j].add([int(i)],float(acc[i,j]),"REPLACE")
do.parent=ao; md=do.modifiers.new("Esqueleto","ARMATURE"); md.object=ao
m=bpy.data.materials.new("Dogdi"); m.use_nodes=True; t=m.node_tree; b=next(n for n in t.nodes if n.type=="BSDF_PRINCIPLED"); L=t.links.new; me.materials.append(m)
def tex(k,data): n=t.nodes.new("ShaderNodeTexImage"); n.image=bpy.data.images.load(OT+f"Hound_{k}.png"); n.image.colorspace_settings.name="Non-Color" if data else "sRGB"; return n
tc_=tex("color",False); tc_.image.alpha_mode="CHANNEL_PACKED"; L(tc_.outputs[0],b.inputs["Base Color"]); ct=t.nodes.new("ShaderNodeMath"); ct.operation="GREATER_THAN"; ct.inputs[1].default_value=.35; L(tc_.outputs[1],ct.inputs[0]); L(ct.outputs[0],b.inputs["Alpha"]); mk=tex("mask",True); mk.image.alpha_mode="CHANNEL_PACKED"; sp=t.nodes.new("ShaderNodeSeparateColor"); L(mk.outputs[0],sp.inputs[0]); L(sp.outputs[0],b.inputs["Metallic"]); iv=t.nodes.new("ShaderNodeMath"); iv.operation="SUBTRACT"; iv.inputs[0].default_value=1; L(mk.outputs[1],iv.inputs[1]); L(iv.outputs[0],b.inputs["Roughness"]); nm=t.nodes.new("ShaderNodeNormalMap"); L(tex("normal",True).outputs[0],nm.inputs[1]); L(nm.outputs[0],b.inputs["Normal"]); L(tex("emision",False).outputs[0],b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value=3.
for g in(bpy.data.meshes,bpy.data.materials,bpy.data.images,bpy.data.curves,bpy.data.node_groups):
    for x in list(g):
        if not x.users: g.remove(x)
for n in names[:own]: arm.bones[n].use_deform=True
for i in bpy.data.images:
    if i.filepath: i.filepath=bpy.path.abspath(i.filepath)
bpy.context.preferences.filepaths.save_version=0; bpy.ops.wm.save_as_mainfile(filepath=HERE_+"/Hound.blend",compress=True,relative_remap=True); say("listo")
