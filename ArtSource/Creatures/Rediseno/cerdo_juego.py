"""Del modelo de cerdo.py al juego: malla ligera, pesos, atlas, texturas y salida/Swine.bin/.json (mismo formato que juego.py). Lo ejecuta cerdo.py."""
from mathutils.kdtree import KDTree
import json
SIZE=int(os.environ.get("ATLAS","4096")); swap=lambda a: np.asarray(a)[...,[0,2,1]]; REP=P if isinstance(P,str) else HERE_+"/../../../"
names=list(NAMES); PAR=dict(Hips=-1,Spine="Hips",Chest="Spine",Neck="Chest",Head="Neck",Jaw="Head",LeftUpperArm="Chest",LeftForearm="LeftUpperArm",LeftHand="LeftForearm",RightUpperArm="Chest",RightForearm="RightUpperArm",RightHand="RightForearm",LeftThigh="Hips",LeftShin="LeftThigh",LeftFoot="LeftShin",RightThigh="Hips",RightShin="RightThigh",RightFoot="RightShin")
parent=[-1 if PAR[n]==-1 else names.index(PAR[n]) for n in names]; pos=[np.array(B[n],float) for n in names]; own=len(names); J=names.index; chains=[]
def bone(n,par,at): names.append(n); parent.append(par); pos.append(np.asarray(at,float)); return len(names)-1
dg=lambda: bpy.context.evaluated_depsgraph_get()
def dup(o,name): e=o.evaluated_get(dg()); me=bpy.data.meshes.new_from_object(e); me.transform(o.matrix_world); c=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(c); return c
def light(o,name,goal):
    l=dup(o,name); n=len(l.data.polygons)*2; m=l.modifiers.new("d","DECIMATE"); m.ratio=min(1,goal/n); m.use_collapse_triangulate=True; me=bpy.data.meshes.new_from_object(l.evaluated_get(dg())); l.modifiers.clear(); l.data=me; me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool)); return l
L=dict(body=light(body,"L_body",15000),head=light(head,"L_head",13500),jaw=light(jaw,"L_jaw",3000),cloth=light(cloth,"L_cloth",4200),apron=light(apr,"L_apron",3000)); say("ligero",{k:len(l.data.polygons) for k,l in L.items()})
# ---------- pesos ----------
W={}
def one(j,n): w=np.zeros((n,4)); w[:,0]=1; i=np.zeros((n,4),int); i[:,0]=j; return i,w
arm=bpy.data.armatures.new("esq"); ao=bpy.data.objects.new("esq",arm); bpy.context.collection.objects.link(ao); bpy.ops.object.select_all(action="DESELECT"); bpy.context.view_layer.objects.active=ao; ao.select_set(True); bpy.ops.object.mode_set(mode="EDIT")
kid=dict(Hips="Spine",Spine="Chest",Chest="Neck",Neck="Head",LeftUpperArm="LeftForearm",LeftForearm="LeftHand",RightUpperArm="RightForearm",RightForearm="RightHand",LeftThigh="LeftShin",LeftShin="LeftFoot",RightThigh="RightShin",RightShin="RightFoot"); ends=dict(Head=EM((0,.10,-.10)),LeftHand=b("LeftHand")+[0,.14,-.10],RightHand=b("RightHand")+[0,.14,-.09],LeftFoot=b("LeftFoot")+[-.014,.19,-.11],RightFoot=b("RightFoot")+[.014,.19,-.11])
for n in NAMES:
    if n=="Jaw": continue
    e=arm.edit_bones.new(n); e.head=B[n]; e.tail=B[kid[n]] if n in kid else ends[n]
bpy.ops.object.mode_set(mode="OBJECT"); lb=L["body"]; lb.select_set(True); bpy.context.view_layer.objects.active=ao; bpy.ops.object.parent_set(type="ARMATURE_AUTO")
nv=len(lb.data.vertices); full=np.zeros((nv,own)); gi={g.index:J(g.name) for g in lb.vertex_groups}
for v in lb.data.vertices:
    for g in v.groups: full[v.index,gi[g.group]]=g.weight
p=V(lb); lost=full.sum(1)<.05; say("sin peso",int(lost.sum()),"de",nv)
if lost.any():
    seg=[(J(n),np.array(B[n],float),np.array(B[kid[n]] if n in kid else ends[n],float)) for n in NAMES if n!="Jaw"]; ds=[]
    for j,a,c in seg: t=np.clip(((p-a)@(c-a))/((c-a)@(c-a)),0,1); ds.append(np.linalg.norm(p-a-t[:,None]*(c-a),axis=1))
    ds=np.stack(ds,1); w_=1/np.maximum(ds,.01)**6; tmp=np.zeros_like(full); tmp[:,[x[0] for x in seg]]=w_; full[lost]=tmp[lost]
for q in("Left","Right"):                                                             # la tripa no es del muslo: si tira de ella, de pie se estira
    a,c=b(q+"Thigh"),b(q+"Shin"); t=np.clip(((p-a)@(c-a))/((c-a)@(c-a)),0,1); away=full[:,J(q+"Thigh")]*(1-ss(.215,.130,np.linalg.norm(p-a-t[:,None]*(c-a),axis=1))); full[:,J(q+"Thigh")]-=away; full[:,J("Hips")]+=away
full/=full.sum(1,keepdims=True); ed=np.empty(len(lb.data.edges)*2,int); lb.data.edges.foreach_get("vertices",ed); ed=ed.reshape(-1,2)
for _ in range(3):                                                             # un poco más blando: es grasa
    a=full.copy(); c=np.ones(nv); np.add.at(a,ed[:,0],full[ed[:,1]]); np.add.at(a,ed[:,1],full[ed[:,0]]); np.add.at(c,ed.ravel(),1); full=a/c[:,None]
lb.parent=None; lb.modifiers.clear()
def top(f_): i=np.argsort(-f_,1)[:,:4]; w=np.take_along_axis(f_,i,1); return i,w/w.sum(1,keepdims=True)
W["body"]=top(full); kt=KDTree(nv); [kt.insert(c,i) for i,c in enumerate(p)]; kt.balance()
def skin_at(q): r=kt.find_n(q,4); k=np.array([1/max(x[2],1e-4) for x in r]); return (full[[x[1] for x in r]]*k[:,None]).sum(0)/k.sum()
def trunk(q):                                                                         # las cuerdas van con el tronco, aunque pasen junto a un brazo
    w=skin_at(q).copy(); w[[J(n) for n in NAMES if "Arm" in n or "Hand" in n or "arm" in n]]=0; w[J("Chest")]+=1e-4; return w/w.sum()
W["cloth"]=top(np.stack([skin_at(q) for q in V(L["cloth"])])); 
# el mandil: arriba sigue la piel; de la cintura para abajo cuelga en tres columnas
pa=V(L["apron"]); XC=(-.13,0.,.13); NB=4; ytop=AY[1]; yb=float(pa[:,1].min()); rows=[]
for g_,xc in enumerate(XC):
    at=[]
    for k in range(NB+1): y_=ytop+(yb-ytop)*k/NB; m_=np.abs(pa[:,1]-y_)+np.abs(pa[:,0]-xc)*.6; i_=np.argsort(m_)[:12]; at.append(np.array([xc,y_,pa[i_,2].mean()]))
    pr=J("Spine"); row=[]
    for k in range(NB): pr=bone(f"Colgante_mandil_{g_}_{k}",pr,at[k]); row.append(pr)
    chains.append((row,at[NB])); rows.append(row)
wi=np.zeros((len(pa),4),int); ww=np.zeros((len(pa),4)); sk=np.stack([skin_at(q) for q in pa]); to=ss(ytop+.13,ytop+.01,pa[:,1])[:,None]; sk*=1-to; sk[:,J("Spine")]+=to[:,0]; si,sw_=top(sk); u_=(ytop-pa[:,1])/(ytop-yb)*NB; c_=np.clip((pa[:,0]-XC[0])/(XC[1]-XC[0]),0,1.9999); ca=c_.astype(int); cf=c_-ca; ids=np.array([[J("Spine")]+r for r in rows]); lo_=u_<=0; a=np.clip(np.floor(u_).astype(int),0,NB-1); fr=np.clip(u_-a,0,1)
for k,(cc,w_) in enumerate(((ca,1-cf),(ca+1,cf))): wi[:,k*2]=ids[cc,a]; ww[:,k*2]=w_*(1-fr); wi[:,k*2+1]=ids[cc,a+1]; ww[:,k*2+1]=w_*fr
wi[lo_]=si[lo_]; ww[lo_]=sw_[lo_]; W["apron"]=(wi,ww)
W["head"]=one(J("Head"),len(L["head"].data.vertices)); W["jaw"]=one(J("Jaw"),len(L["jaw"].data.vertices)); say("pesos")
# ---------- piezas lisas y tubos ----------
swatch=[]; OUTP=[]
def sample(m):
    I=next(n for n in m.node_tree.nodes if n.type=="BSDF_PRINCIPLED").inputs; cw=I["Coat Weight"].default_value; k=(tuple(np.array(I["Base Color"].default_value)[:3]),I["Metallic"].default_value,I["Roughness"].default_value*(1-.5*cw)+.1*cw)
    if k not in swatch: swatch.append(k)
    return swatch.index(k)
def tube(p,r,keep,sides,closed=False):
    n=len(p); t=np.linspace(0,1,keep); src=np.linspace(0,1,n); p=np.stack([np.interp(t,src,p[:,c]) for c in range(3)],1); r=np.interp(t,src,np.broadcast_to(r,n)); tg=np.gradient(p,axis=0); tg/=np.maximum(np.linalg.norm(tg,axis=1),1e-9)[:,None]; e=np.cross(tg[0],[0,0,1.] if abs(tg[0][2])<.9 else [1.,0,0]); e/=np.linalg.norm(e); vs=[];ns=[]
    for k in range(keep): e=e-tg[k]*(e@tg[k]); e/=max(np.linalg.norm(e),1e-9); f_=np.cross(tg[k],e); an=np.linspace(0,2*np.pi,sides,endpoint=False); o_=np.cos(an)[:,None]*e+np.sin(an)[:,None]*f_; vs.append(p[k]+o_*r[k]); ns.append(o_)
    fs=[]
    for k in range(keep-1):
        for q in range(sides): a,c=k*sides+q,k*sides+(q+1)%sides; fs+=[(a,c,c+sides),(a,c+sides,a+sides)]
    if not closed:
        for q in range(1,sides-1): fs+=[(0,q+1,q),((keep-1)*sides,(keep-1)*sides+q,(keep-1)*sides+q+1)]
    return np.concatenate(vs),np.concatenate(ns),np.array(fs),t
KEEP=dict(Unas=(6,6),UnasPie=(4,6),PuntadasCara=(5,3),Soga=(40,5),Chapa=(4,3),Numero=(5,3),Remache=(2,6),Gancho=(18,7),Costillas=(8,6),Colmillos=(7,7),CerdasJaw=(2,3),CerdasHead=(2,3))
def put(v,n,f_,w,sw,name): OUTP.append(dict(v=v,n=n,f=f_,wi=w[0],ww=w[1],sw=sw,name=name))
for o,bn in SM:
    base=o.name.split(".")[0]; mw=np.array(o.matrix_world); m=o.data.materials[0]; sw=sample(m)
    if o.type=="CURVE":
        k,sd=KEEP.get(base,(4,3)); sc_=np.cbrt(abs(np.linalg.det(mw[:3,:3])))
        for s_ in o.data.splines:
            a=np.empty(len(s_.points)*4); s_.points.foreach_get("co",a); r=np.empty(len(s_.points)); s_.points.foreach_get("radius",r); q=a.reshape(-1,4)[:,:3]@mw[:3,:3].T+mw[:3,3]
            v,n,f_,t=tube(q,r*sc_,min(len(q),k) if base!="Numero" else len(q),sd)
            if base.startswith("Puntadas") and base!="PuntadasCara" or base in("Soga",): w=top(np.stack([trunk(x) if base=="Soga" else skin_at(x) for x in v]))   # siguen la piel
            else: w=one(J(bn),len(v))
            put(v,n,f_,w,sw,base)
    else:
        l=dup(o,"tmp"); me=l.data; me.calc_loop_triangles(); put(V(l),N(l),np.array([t.vertices[:] for t in me.loop_triangles]),one(J(bn),len(me.vertices)),sw,base); bpy.data.objects.remove(l)
# ---------- lo que cuelga ----------
def hang(kind,S,G,nb,free,par,keep,sides,m,fat=1.,rigid=False):
    key=np.array([p[0] for p,_ in S]); LN=np.array([np.linalg.norm(np.diff(p,axis=0),axis=1).sum() for p,_ in S]); mid=np.array([p[len(p)//2] for p,_ in S]); c_=[mid[np.argmax(LN)]]
    for _ in range(min(G,len(S))-1): c_.append(mid[np.argmax(np.min([np.linalg.norm(mid-x,axis=1) for x in c_],0))])
    for _ in range(8): g_=np.argmin([np.linalg.norm(mid-x,axis=1) for x in c_],0); c_=[mid[g_==i].mean(0) if (g_==i).any() else c_[i] for i in range(len(c_))]
    sw=sample(m)
    for g in range(len(c_)):
        j=np.flatnonzero(g_==g)
        if not len(j): continue
        lg=j[LN[j]>=np.median(LN[j])]; mean=np.mean([np.stack([np.interp(np.linspace(free,1,nb+1),np.linspace(0,1,len(S[i][0])),S[i][0][:,c]) for c in range(3)],1) for i in lg],0); row=[]; pr=J(par)
        for k in range(nb): pr=bone(f"Colgante_{kind}_{g}_{k}",pr,mean[k]); row.append(pr)
        chains.append((row,mean[nb])); al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(mean,axis=0),axis=1))]
        for i in j:
            q,r=S[i]; v,n,f_,t=tube(q,np.asarray(r)*fat,min(keep,len(q)),sides); d_=np.repeat(t,sides)*LN[i]; u_=(d_-free*LN[lg].mean())/max(al[-1],1e-6)*nb; wi=np.zeros((len(v),4),int); ww=np.zeros((len(v),4)); a=np.clip(np.floor(u_).astype(int),-1,nb-1); fr=np.clip(u_-a,0,1); ids=np.array([J(par)]+row)
            wi[:,0]=ids[np.maximum(a,0)]; wi[:,1]=ids[a+1]; ww[:,1]=np.where(a<0,0,fr); wi[a<0,0]=J(par); ww[:,0]=1-ww[:,1]; put(v,n,f_,(wi,ww),sw,kind)
def soft(p,k=5):                                                                       # sin esquinas: en el juego lleva menos puntos
    p=np.array(p)
    for _ in range(k): p[1:-1]=(p[:-2]+2*p[1:-1]+p[2:])/4
    return p
R2=np.random.default_rng(9); order=sorted(range(len(HAIR)),key=lambda i:-len(HAIR[i][0])); pick=[i for k,i in enumerate(order) if k%2==0]; hang("pelo",[(soft(HAIR[i][0]),np.maximum(HAIR[i][1],.0011)) for i in pick],8,3,.30,"Head",14,3,hairm,1.5)
hang("baba",DROOL[:2],2,2,.03,"Jaw",7,4,drool); hang("moco",DROOL[2:],1,2,.03,"Head",6,4,drool)
cm=[cp[i] for i in np.linspace(0,len(cp)-1,6).astype(int)]; pr=J("Chest"); row=[]
for k in range(5): pr=bone(f"Colgante_tiras_0_{k}",pr,cm[k]); row.append(pr)
chains.append((row,cm[5])); sw=sample(iron)
for i,(q,r) in enumerate(CHAIN): v,n,f_,t=tube(q,r,11,4,True); x=(i+.5)/len(CHAIN)*5; a_=min(4,int(x)); ids_=[J("Chest")]+row; wi=np.zeros((len(v),4),int); ww=np.zeros((len(v),4)); wi[:,0]=ids_[a_]; wi[:,1]=ids_[a_+1]; ww[:,1]=x-a_; ww[:,0]=1-x+a_; put(v,n,f_,(wi,ww),sw,"cadena")
cnt={}
for x in OUTP: cnt[x["name"]]=cnt.get(x["name"],0)+len(x["f"])
say("lisas",sum(cnt.values()),cnt)
# ---------- desplegado ----------
fin=[(body,L["body"],"body",1.),(head,L["head"],"head",1.9),(jaw,L["jaw"],"jaw",1.7),(cloth,L["cloth"],"cloth",.8),(apr,L["apron"],"apron",1.)]
bpy.ops.object.select_all(action="DESELECT")
for o,l,_,_ in fin:
    while l.data.uv_layers: l.data.uv_layers.remove(l.data.uv_layers[0])
    l.data.uv_layers.new(name="Atlas"); l.select_set(True); bpy.context.view_layer.objects.active=l
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=0,area_weight=0,correct_aspect=False,scale_to_bounds=False); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode="OBJECT")
def uvs(l): a=np.empty(len(l.data.loops)*2,np.float32); l.data.uv_layers["Atlas"].data.foreach_get("uv",a); return a.reshape(-1,2)
def setuv(l,a): l.data.uv_layers["Atlas"].data.foreach_set("uv",np.asarray(a,np.float32).ravel()); l.data.update()
for _,l,_,k in fin: setuv(l,uvs(l)*k)
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(rotate=True,scale=True,margin_method="FRACTION",margin=.0010,shape_method="CONCAVE"); bpy.ops.object.mode_set(mode="OBJECT")
for _,l,_,_ in fin: setuv(l,uvs(l)*[.998,.978]+[.001,.021])
say("desplegado")
# ---------- texturas ----------
sc=bpy.context.scene; sc.cycles.samples=6; sc.cycles.use_denoising=False; bk=sc.render.bake; bk.use_clear=False; bk.margin=0; bk.use_selected_to_active=True; bk.cage_extrusion=.004; bk.max_ray_distance=.012
im={k:bpy.data.images.new(k,SIZE if k!="mascara" else SIZE//2,SIZE if k!="mascara" else SIZE//2,alpha=True,float_buffer=True) for k in("color","normal","mascara")}
for i in im.values(): i.colorspace_settings.name="Non-Color"; i.pixels.foreach_set(np.zeros(len(i.pixels),np.float32))
rig_={}
for m in {o.data.materials[0] for o,*_ in fin}:
    t=m.node_tree; K=t.links; b_=next(n for n in t.nodes if n.type=="BSDF_PRINCIPLED"); out=next(n for n in t.nodes if n.type=="OUTPUT_MATERIAL"); em=t.nodes.new("ShaderNodeEmission"); cb=t.nodes.new("ShaderNodeCombineColor"); K.new(b_.inputs["Roughness"].links[0].from_socket,cb.inputs[1]); rig_[m]=(t,b_,out,em,dict(color=b_.inputs["Base Color"].links[0].from_socket,mascara=cb.outputs[0]))
def mode(k):
    for m,(t,b_,out,em,s_) in rig_.items():
        if k=="normal": t.links.new(b_.outputs[0],out.inputs[0])
        else: t.links.new(s_[k],em.inputs[0]); t.links.new(em.outputs[0],out.inputs[0])
tm=bpy.data.materials.new("destino"); tm.use_nodes=True; tn=tm.node_tree.nodes.new("ShaderNodeTexImage"); tm.node_tree.nodes.active=tn
for _,l,_,_ in fin: l.data.materials.clear(); l.data.materials.append(tm)
for o in bpy.data.objects: o.hide_render=True
for k in im:
    mode(k); tn.image=im[k]
    for o,l,_,_ in fin:
        bpy.ops.object.select_all(action="DESELECT"); o.hide_render=l.hide_render=False; o.select_set(True); l.select_set(True); bpy.context.view_layer.objects.active=l; bpy.ops.object.bake(type="NORMAL" if k=="normal" else "EMIT"); o.hide_render=l.hide_render=True
    say("textura",k)
def fill(a):
    ok=a[:,:,3]>.5; c=a[:,:,:3]
    for _ in range(10 if a.shape[0]>3000 else 6):
        s_=np.zeros_like(c); n=np.zeros(ok.shape,np.float32)
        for ax,dv in((0,1),(0,-1),(1,1),(1,-1)): k=np.roll(ok,dv,ax); s_+=np.roll(c,dv,ax)*k[:,:,None]; n+=k
        j_=(~ok)&(n>0); c[j_]=s_[j_]/n[j_][:,None]; ok=ok|j_
    c[~ok]=c[a[:,:,3]>.5].mean(0); return c
OUTT=os.path.normpath(REP+f"/Assets/_Project/Art/Creatures/{NAME}")+"/"; os.makedirs(OUTT,exist_ok=True); ns=len(swatch)
def save(name,c,srgb):
    h,w=c.shape[:2]; i=bpy.data.images.new(name,w,h,alpha=c.shape[2]==4); i.colorspace_settings.name="Non-Color"; c=np.clip(c,0,1)
    if srgb: c=np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-6)**(1/2.4)-.055)
    if c.shape[2]==3: c=np.concatenate([c,np.ones((h,w,1),c.dtype)],2)
    i.pixels.foreach_set(c.astype(np.float32).ravel()); i.filepath_raw=OUTT+name+".png"; i.file_format="PNG"; i.save()
A_={}
for k,i in im.items(): a=np.empty(len(i.pixels),np.float32); i.pixels.foreach_get(a); A_[k]=fill(a.reshape(i.size[1],i.size[0],4))
for q,(c_,me_,ro_) in enumerate(swatch):
    for k,val in(("color",c_),("mascara",(me_,ro_,0)),("normal",(.5,.5,1))): h,w=A_[k].shape[:2]; A_[k][:int(h*.018),int(w*q/ns):int(w*(q+1)/ns)]=val
m_=A_["mascara"]; save(NAME+"_color",A_["color"],True); save(NAME+"_normal",A_["normal"],False); save(NAME+"_mask",np.dstack([m_[:,:,0],np.ones_like(m_[:,:,0]),np.zeros_like(m_[:,:,0]),1-m_[:,:,1]]),False); say("guardadas",ns,"muestras")
# ---------- malla ----------
Vv=[];Nn=[];Uu=[];Ff=[];Wi=[];Ww=[];b0=0
for _,l,k,_ in fin:
    me=l.data; me.calc_loop_triangles(); lt=np.array([t.loops[:] for t in me.loop_triangles]); lv=np.empty(len(me.loops),np.int32); me.loops.foreach_get("vertex_index",lv); uv=uvs(l); key=np.c_[lv,np.round(uv*65536).astype(np.int64)]; _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); vi=lv[first]; Vv.append(V(l)[vi]); Nn.append(N(l)[vi]); Uu.append(uv[first]); Ff.append(inv.reshape(-1)[lt]+b0); Wi.append(W[k][0][vi]); Ww.append(W[k][1][vi]); b0+=len(vi)
for x in OUTP: Vv.append(x["v"]); Nn.append(x["n"]); Uu.append(np.tile([(x["sw"]+.5)/ns,.009],(len(x["v"]),1))); Ff.append(x["f"]+b0); Wi.append(x["wi"]); Ww.append(x["ww"]); b0+=len(x["v"])
Vv,Nn,Uu,Ff,Wi,Ww=map(np.concatenate,(Vv,Nn,Uu,Ff,Wi,Ww)); Ww=Ww/np.maximum(Ww.sum(1,keepdims=True),1e-9); rv,rn=swap(Vv),swap(Nn); rn=rn/np.maximum(np.linalg.norm(rn,axis=1),1e-9)[:,None]; geo=np.cross(rv[Ff[:,1]]-rv[Ff[:,0]],rv[Ff[:,2]]-rv[Ff[:,0]]); fl=np.einsum("ij,ij->i",geo,rn[Ff].sum(1))<0; Ff[fl]=Ff[fl][:,[0,2,1]]
say("FINAL",len(rv),"vértices",len(Ff),"triángulos, caja",rv.min(0).round(2),rv.max(0).round(2),"huesos",len(names)); SAL=HERE_+"/salida/"; os.makedirs(SAL,exist_ok=True)
with open(SAL+NAME+".bin","wb") as fo:
    w=lambda t,a:fo.write(np.asarray(a,t).tobytes()); w("<i4",[len(rv),len(Ff)]); w("<f4",rv); w("<f4",rn); w("<f4",Uu); w("<i4",Wi); w("<f4",Ww); w("<i4",Ff)
rel=[swap(p_) for p_ in pos]
json.dump(dict(huesos=[dict(nombre=n,padre=int(q),x=float(r[0]),y=float(r[1]),z=float(r[2]),giro=[0.,0.,0.,1.]) for n,q,r in zip(names,parent,rel)],cadenas=[dict(huesos=[int(i) for i in c[0]],x=float(swap(c[1])[0]),y=float(swap(c[1])[1]),z=float(swap(c[1])[2])) for c in chains],emision=0,abre=[],propios=own),open(SAL+NAME+".json","w"),indent=1)
say("listo")
