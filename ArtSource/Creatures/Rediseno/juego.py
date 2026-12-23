"""Pasa una criatura del concepto al juego: menos triángulos, texturas propias y los pesos de su esqueleto de siempre.
blender -b --python juego.py -- <criatura> <carpeta de este archivo>   (rastreador huesped observador trepador residente cabrio)"""
import sys,os,time; HERE_=sys.argv[-1]; sys.path.insert(0,HERE_)
import cuerpo; from util import *; import reposo; from mathutils.kdtree import KDTree
T0=time.time(); say=lambda *a: print("[JUEGO %5.1f]"%(time.time()-T0),*a,flush=True)
WHO=sys.argv[sys.argv.index("--")+1]
NAME,POSE,BUDGET=dict(rastreador=("Tracker","bicho_02_quieto_frente",34000),huesped=("Guest","huesped_5_persigue_frente",46000),observador=("Observer","observador_7_ataque",38000),trepador=("Climber","trepador_7_suelo",38000),residente=("Resident","residente_6_brama",44000),cabrio=("Goat","cabrio_1_quieto",48000))[WHO]
SIZE=int(os.environ.get("ATLAS","4096")); swap=lambda a: np.asarray(a)[...,[0,2,1]]
# ---------- esqueleto: la postura del volcado ----------
d=reposo.rest(HERE_+f"/reposo/{NAME}.bin")[0]; q=reposo.posed(cuerpo.D+POSE+".bin")[0]; M,ok=reposo.fit(d,q); names=list(d["bones"]); parent=list(d["parent"])
for j in np.flatnonzero(~ok): M[j]=M[parent[j]]
for _ in range(6):                                                            # afina con todos los vértices repartidos
    P_=np.einsum("nkij,nj->nki",M[d["wi"]][:,:,:,:3],d["v"])+M[d["wi"]][:,:,:,3]
    full=np.einsum("nk,nki->ni",d["ww"],P_)
    for j in range(len(names)):
        w=np.where(d["wi"]==j,d["ww"],0).sum(1); s=w>.05
        if s.sum()<30: continue
        a=d["v"][s]; W=w[s]; b=((q-full)[s])/W[:,None]+(a@M[j,:,:3].T+M[j,:,3]); W=W**2; ca=(a*W[:,None]).sum(0)/W.sum(); cb=(b*W[:,None]).sum(0)/W.sum(); u_,_,vt=np.linalg.svd(((a-ca)*W[:,None]).T@(b-cb)); Rm=(vt.T*[1,1,np.sign(np.linalg.det(vt.T@u_.T))])@u_.T; new=np.c_[Rm,cb-Rm@ca]; M[j]=.5*M[j]+.5*new; u_,_,vt=np.linalg.svd(M[j,:,:3]); M[j,:,:3]=u_@vt
say("encaje",names[-1],"error medio %.5f max %.4f"%((lambda e:(e.mean(),e.max()))(np.linalg.norm(reposo.skin(M,d["wi"],d["ww"],d["v"])-q,axis=1))))
P0=np.einsum("nij,nj->ni",M[:,:,:3],d["bind"])+M[:,:,3]                         # articulaciones en la postura
cuerpo.HUESOS=swap(P0); cuerpo.JUEGO=True; reset(); exec(compile(open(HERE_+"/criaturas.py",encoding="utf8").read(),"criaturas.py","exec"),globals()); say("concepto")
hz=bpy.data.objects["huesos"]; P1=swap(V(hz)); bpy.data.objects.remove(hz); Rj=M[:,:,:3].copy(); rest=d["bind"].copy()
for j in range(len(names)): k=parent[j]; rest[j]=rest[j]+(P1[j]-P0[j]) if k<0 else rest[k]+Rj[k].T@(P1[j]-P1[k])
CARA=getattr(cuerpo,"CARA",None); JAW=names.index("Jaw") if "Jaw" in names else -1; HEAD=names.index("Head"); extra={}
SW=np.array([[1,0,0],[0,0,1],[0,1,0]],float)
if CARA: g_=SW@CARA["giro"]@SW; P1[JAW]=swap(CARA["eje"]); rest[JAW]=rest[HEAD]+Rj[HEAD].T@(P1[JAW]-P1[HEAD]); Rj[JAW]=g_@Rj[HEAD]; extra["abre"]=(Rj[HEAD].T@g_@Rj[HEAD]).tolist()
def bone(name,par,at,R=None): names.append(name); parent.append(par); globals().update(P1=np.r_[P1,[at]],Rj=np.r_[Rj,[Rj[par] if R is None else R]],rest=np.r_[rest,[rest[par]+Rj[par].T@(np.asarray(at)-P1[par])]]); return len(names)-1
def unpose(p,wi,ww,n=None):
    """De la postura del concepto a la postura en reposo (inverso del reparto de pesos)."""
    A=np.concatenate([Rj,(P1-np.einsum("nij,nj->ni",Rj,rest))[:,:,None]],2); B=np.einsum("nk,nkij->nij",ww,A[wi]); I=np.linalg.inv(B[:,:,:3]); r=np.einsum("nij,nj->ni",I,p-B[:,:,3])
    if n is None: return r
    m=np.einsum("nji,nj->ni",B[:,:,:3],n); return r,m/np.maximum(np.linalg.norm(m,axis=1),1e-9)[:,None]
# ---------- piezas ----------
objs=[o for o in bpy.data.objects if o.type in("MESH","CURVE") and not o.hide_render]
if CARA: objs=[o for o in objs if o.name.split(".")[0] not in("hueco","mano","brazo","Cube","Cubo")]
if CARA:                                                                      # la cara es una lámina: en el juego solo se ve por fuera
    o=CARA["cara"]; m_=float((N(o)@np.array(o.matrix_world)[:3,:3].T)[:,1].mean()); say("cara mira",round(m_,2))
    if m_<0: o.data.flip_normals(); o.data.update(); say("cara vuelta hacia fuera",round(float((N(o)@np.array(o.matrix_world)[:3,:3].T)[:,1].mean()),2))
known=[]; kv=[]; kn=[]; ki=[]; kw=[]
def attr(o): a=np.empty(len(o.data.vertices),np.int32); o.data.attributes["ids"].data.foreach_get("value",a); return a
W={}
for o in objs:
    if o.type=="MESH" and "ids" in o.data.attributes: a=attr(o); W[o.name]=(d["wi"][a],d["ww"][a]/d["ww"][a].sum(1,keepdims=True))
    elif CARA and o is CARA["cara"]: s=CARA["lado"]; wi=np.zeros((len(s),4),int); wi[:,0]=np.where(s,HEAD,JAW); W[o.name]=(wi,np.tile([1.,0,0,0],(len(s),1)))
    else: continue
    mw=np.array(o.matrix_world); kv.append(V(o)@mw[:3,:3].T+mw[:3,3]); kn.append(N(o)@mw[:3,:3].T); ki.append(W[o.name][0]); kw.append(W[o.name][1])
kv,kn,ki,kw=map(np.concatenate,(kv,kn,ki,kw)); say("vértices conocidos",len(kv))
def grid(v):
    t=KDTree(len(v)); [t.insert(c,i) for i,c in enumerate(v)]; t.balance(); return t
step=max(1,len(kv)//90000); kt=grid(kv[::step]); near=lambda p:(lambda r:(r[1]*step,r[2]))(kt.find(p))
dom=lambda i: ki[i][np.argmax(kw[i])]
def one(j): return np.array([j,0,0,0]),np.array([1.,0,0,0])
def blend(a,b,t):
    m={}
    for (i,w),k in((a,1-t),(b,t)):
        for x,y in zip(i,w): m[x]=m.get(x,0)+y*k
    l=sorted(m.items(),key=lambda x:-x[1])[:4]+[(0,0.)]*4; w=np.array([x[1] for x in l[:4]]); return np.array([x[0] for x in l[:4]]),w/w.sum()
plain=lambda m: m and not any(n.type.startswith("TEX_") for n in m.node_tree.nodes)
swatch=[]; tubos=[]                                                           # color liso: una muestra en el atlas; tubos: (vértices, normales, triángulos, pesos, muestra)
def sample(m):
    I=next(n for n in m.node_tree.nodes if n.type=="BSDF_PRINCIPLED").inputs; c=np.array(I["Base Color"].default_value)[:3]; cw=I["Coat Weight"].default_value; al=I["Alpha"].default_value
    e=np.array(I["Emission Color"].default_value)[:3]*(I["Emission Strength"].default_value if I["Emission Strength"].default_value<50 else 0); ro=I["Roughness"].default_value; k=(tuple(c*(.55+.45*al)),I["Metallic"].default_value,ro*(1-.5*cw)+.2*.5*cw,tuple(e))
    if k not in swatch: swatch.append(k)
    return swatch.index(k)
# lo que cuelga lleva huesos propios: (objeto, grupos, huesos por cadena, desde qué parte cuelga libre, largo mínimo, eje para agrupar)
HANG=dict(rastreador=dict(tiras=(6,2,.03,.05),baba=(8,2,.03,.05)),huesped=dict(pelo=(9,3,.42,.2),baba=(6,2,.03,.05)),observador=dict(baba=(8,2,.03,.05)),trepador=dict(pelo=(8,2,.15,.1),baba=(7,2,.03,.05),lengua=(1,5,.12,.0)),residente=dict(sangre=(7,2,.03,.05)),cabrio=dict(sangre=(7,2,.03,.05)))[WHO]; chains=[]
def tube_object(o):
    m=o.data.materials[0]; sw=sample(m) if plain(m) else None; base=o.name.split(".")[0]; hang=HANG.get(base); S=[]
    for s in o.data.splines:
        a=np.empty(len(s.points)*4); s.points.foreach_get("co",a); r=np.empty(len(s.points)); s.points.foreach_get("radius",r); S.append((a.reshape(-1,4)[:,:3],r))
    groups=np.zeros(len(S),int); bones_={}
    if hang:
        G,nb,free,lmin=hang; key=np.array([p[0] for p,_ in S]); L=np.array([np.linalg.norm(np.diff(p,axis=0),axis=1).sum() for p,_ in S]); c_=[key[np.argmax(L)]]                                                     # los que nacen juntos comparten huesos
        for _ in range(min(G,len(S))-1): c_.append(key[np.argmax(np.min([np.linalg.norm(key-x,axis=1)*(L>=lmin) for x in c_],0))])
        groups=np.argmin([np.linalg.norm(key-x,axis=1) for x in c_],0); groups[L<lmin]=-1
        for g in range(G):
            j=np.flatnonzero(groups==g)
            if not len(j): continue
            ro=[dom(near(S[i][0][0])[0]) for i in j]; par=int(np.bincount(ro).argmax()); same=[i for i,b in zip(j,ro) if b==par]; mean=np.mean([np.stack([np.interp(np.linspace(free,1,nb+1),np.linspace(0,1,len(S[i][0])),S[i][0][:,c]) for c in range(3)],1) for i in same],0)
            for i in j:
                if i not in same: groups[i]=-1
            prev=par; row=[]
            for b in range(nb): prev=bone(f"Colgante_{base}_{g}_{b}",prev,swap(mean[b])); row.append(prev)
            chains.append((row,swap(mean[nb]))); bones_[g]=row
    vs=[];ns=[];fs=[];wi=[];ww=[]; b0=0
    for (p,r),g in zip(S,groups):
        n=len(p); rmax=r.max(); keep=min(n,max(3,{"pelo":9,"cuernos":n if n<20 else 100,"lengua":18,"varillas":4,"marca":6,"parpado":25}.get(base,7))); t=np.linspace(0,1,keep); src=np.linspace(0,1,n); p=np.stack([np.interp(t,src,p[:,c]) for c in range(3)],1); r=np.interp(t,src,r); sides=3 if rmax<.0028 else 4 if rmax<.0045 else 6 if rmax<.012 else 12 if rmax>.03 else 8
        i0,_=near(p[0]); i1,d1=near(p[-1]); A=(ki[i0],kw[i0]); B=(ki[i1],kw[i1]); tie=(base in("hebras","tendones") or (base=="baba" and d1<.006)) and not(hang and g>=0)
        if CARA and base=="tendones": A,B=one(HEAD),one(names.index("Chest"))
        tg=np.gradient(p,axis=0); tg/=np.maximum(np.linalg.norm(tg,axis=1),1e-9)[:,None]; e=np.cross(tg[0],[0,0,1.] if abs(tg[0][2])<.9 else [1.,0,0]); e/=np.linalg.norm(e)
        for k in range(keep):
            e=e-tg[k]*(e@tg[k]); e/=max(np.linalg.norm(e),1e-9); f=np.cross(tg[k],e); an=np.linspace(0,2*np.pi,sides,endpoint=False); o_=np.cos(an)[:,None]*e+np.sin(an)[:,None]*f; vs.append(p[k]+o_*max(r[k],.0012*(1-.6*t[k]))); ns.append(o_)
            x=blend(A,B,t[k]) if tie else A
            if hang and g>=0:
                row=bones_[g]; u_=(t[k]-hang[2])/(1-hang[2])*len(row)
                if u_>=0: a=int(min(u_,len(row)-1)); c=min(1,u_-a); x=blend(one(row[a-1]) if a>0 else A,one(row[a]),c)
                else: x=A
            wi+= [x[0]]*sides; ww+=[x[1]]*sides
        for k in range(keep-1):
            for s in range(sides): a,b=b0+k*sides+s,b0+k*sides+(s+1)%sides; c,d_=a+sides,b+sides; fs+=[(a,b,d_),(a,d_,c)]
        b0+=keep*sides
    return np.concatenate(vs),np.concatenate(ns),np.array(fs),np.array(wi),np.array(ww),sw
OUTP=[]                                                                       # piezas finales: posición, normal, uv, triángulos, pesos (postura del concepto)
highs=[]
for o in objs:
    if o.type=="CURVE":
        v,n,f,wi,ww,sw=tube_object(o)
        if sw is not None: OUTP.append(dict(v=v,n=n,f=f,wi=wi,ww=ww,sw=sw,name=o.name)); continue
        me=bpy.data.meshes.new(o.name+"_t"); me.from_pydata(v.tolist(),[],f.tolist()); me.polygons.foreach_set("use_smooth",np.ones(len(f),bool)); t=bpy.data.objects.new(o.name+"_t",me); bpy.context.collection.objects.link(t); me.materials.append(o.data.materials[0]); W[t.name]=(wi,ww); highs.append((t,t.name)); continue
    highs.append((o,o.name))
say("tubos",sum(len(x["f"]) for x in OUTP),"huesos",len(names))
# ---------- versión ligera de cada pieza ----------
dg=bpy.context.evaluated_depsgraph_get(); lows=[]; tris={}
def dup(o,name): e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=bpy.data.meshes.new_from_object(e); me.transform(o.matrix_world); c=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(c); return c
eyes=[]; EY=[j for j,n in enumerate(names) if j>20] if WHO=="observador" else []
lowpoly=[]
for o,nm in highs:
    m=o.data.materials[0] if o.data.materials else None; nt=len(o.data.polygons)
    if o.name.startswith("Ojo"):
        c=np.array(o.location); r=max(o.dimensions)/2; bpy.ops.mesh.primitive_uv_sphere_add(segments=20 if r>.02 else 14,ring_count=12 if r>.02 else 9,radius=r,location=c,rotation=o.rotation_euler); l=bpy.context.object; l.name="L_"+nm; bpy.ops.object.transform_apply(); bpy.ops.object.shade_smooth(); look=swap(np.array(o.rotation_euler.to_matrix()@Vector((0,0,1)))); i,_=near(c); par=int(dom(i))
        if WHO=="observador":
            old=[j for j in EY if np.linalg.norm(P1[j]-swap(c))<r*1.2 and names[j].find("Colgante")<0]; j=old[0] if old else None; pr=parent[j] if old else par; f0=Rj[pr]@np.array([0,0,1.]); k=np.cross(f0,look); s=np.linalg.norm(k); co=f0@look; K=np.array([[0,-k[2],k[1]],[k[2],0,-k[0]],[-k[1],k[0],0]]); R_=(np.eye(3)+K+K@K*((1-co)/max(s*s,1e-9)))@Rj[pr]
            if old: Rj[j]=R_; rest[j]=rest[pr]+Rj[pr].T@(swap(c)-P1[pr]); P1[j]=swap(c)
            else: j=bone(f"Ojo_{len(names)}",pr,swap(c),R_)
            w=one(j)
        else: w=one(HEAD if par in(JAW,) else par)
        W[l.name]=(np.tile(w[0],(len(l.data.vertices),1)),np.tile(w[1],(len(l.data.vertices),1))); lowpoly.append((o,l,1.)); continue
    l=dup(o,"L_"+nm); lowpoly.append((o,l,None))
def strands(o,l):
    """El pelo del Huésped: tubos de 18 anillos de 6 puntos. Se quitan mechones y anillos enteros; simplificado a ciegas, se levanta en la coronilla."""
    v=V(l); assert len(v)%108==0; v=v.reshape(-1,18,6,3); wi,ww=(a.reshape(-1,18,6,4) for a in W[o.name]); keep=[0,1,2,3,4,6,9,13,17]; k=np.flatnonzero(np.arange(len(v))%3!=1); c=v[:,:,:5].mean(2,keepdims=True); q=(c+(v-c)*1.35)[k][:,keep][:,:,[0,2,4]]; pick=lambda a:a[k][:,keep][:,:,[0,2,4]].reshape(-1,4)
    H_=len(keep); f=[]
    for h in range(len(k)):
        for i in range(H_-1):
            for j in range(3): a=h*H_*3+i*3+j; b=h*H_*3+i*3+(j+1)%3; f+=[(a,b+3,b),(a,a+3,b+3)]
    me=bpy.data.meshes.new(l.name); me.from_pydata(q.reshape(-1,3).tolist(),[],f); me.polygons.foreach_set("use_smooth",np.ones(len(f),bool)); me.materials.append(o.data.materials[0]); l.data=me; W[l.name]=(pick(wi),pick(ww)); say("mechones",len(k),"triángulos",len(f))
for o,l,f in lowpoly:
    if WHO=="huesped" and o.name.split(".")[0]=="GuestStrand": strands(o,l)
cnt={l.name:len(l.data.polygons) for _,l,f in lowpoly if f is None}; big=sum(n for k,n in cnt.items()); say("triángulos de partida",big,{k:v for k,v in cnt.items() if v>4000})
left=BUDGET-sum(len(x["f"]) for x in OUTP); head=lambda k:any(s in k for s in("Face","head","cara","Flesh","Tooth","Lip","Mouth","Throat"))
wt={k:(n**.72)*(2.2 if head(k) else 1) for k,n in cnt.items()}; tot=sum(wt.values()); fin=[]
for o,l,f in lowpoly:
    src=V(l); sn=N(l)
    if f is None and l.name not in W:
        goal=max(60,int(left*wt[l.name]/tot)); w0=W.get(o.name)
        if w0 is None: i,_=near(src.mean(0) if len(src)<3000 else src[0]); x=(ki[i],kw[i]); x=one(HEAD) if CARA and o.name.split(".")[0] in("carne","craneo") else x; w0=(np.tile(x[0],(len(src),1)),np.tile(x[1],(len(src),1)))
        if goal<cnt[l.name]*.9:
            bpy.context.view_layer.objects.active=l; a=l.modifiers.new("w","WELD"); a.merge_threshold=2e-5; b=l.modifiers.new("d","DECIMATE"); b.ratio=min(1,goal/cnt[l.name]); b.use_collapse_triangulate=True; me=bpy.data.meshes.new_from_object(l.evaluated_get(bpy.context.evaluated_depsgraph_get())); l.modifiers.clear(); l.data=me; me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool))
            g=grid(src); v=V(l); n=N(l); idx=np.empty(len(v),int)
            for i,p in enumerate(v):
                c=g.find_n(p,6); idx[i]=max(c,key=lambda r:(sn[r[1]]@n[i])*.004-r[2])[1]
            W[l.name]=(w0[0][idx],w0[1][idx])
        else: W[l.name]=w0
    m=o.data.materials[0] if o.data.materials else None
    if o.name.split(".")[0] in("GoatFur","GoatMane","GuestStrand"):               # pelo fino: color por mechón, sin gastar textura
        me=l.data; me.calc_loop_triangles(); F=np.array([t.vertices[:] for t in me.loop_triangles]); lab=np.arange(len(me.vertices))
        while True:
            m_=np.minimum.reduceat(lab[F].ravel(),np.arange(0,F.size,3)); n_=lab.copy(); [np.minimum.at(n_,F[:,k],m_) for k in range(3)]; n_=n_[n_]
            if (n_==lab).all(): break
            lab=n_
        c0=np.array(tint(*[float(x) for x in o["info"][6:9]])); rnd=np.random.default_rng(3).random(len(lab))[lab]; tone=np.searchsorted([.30,.62,.88],rnd); vv,nn=V(l),N(l)
        for k_,c in enumerate((c0*.45,c0*.8,c0*1.25,np.array([.05,.004,.003]))):
            key=(tuple(c),0.,.62 if k_<3 else .3,(0.,0.,0.)); swatch.append(key) if key not in swatch else None; t_=F[tone[F[:,0]]==k_]
            if len(t_): u_,i_=np.unique(t_,return_inverse=True); OUTP.append(dict(v=vv[u_],n=nn[u_],f=i_.reshape(-1,3),wi=W[l.name][0][u_],ww=W[l.name][1][u_],sw=swatch.index(key),name=l.name))
        bpy.data.objects.remove(l); continue
    if plain(m):
        me=l.data; me.calc_loop_triangles(); OUTP.append(dict(v=V(l),n=N(l),f=np.array([t.vertices[:] for t in me.loop_triangles]),wi=W[l.name][0],ww=W[l.name][1],sw=sample(m),name=l.name)); bpy.data.objects.remove(l); continue
    fin.append((o,l))
say("ligero",sum(len(l.data.polygons) for _,l in fin)+sum(len(x["f"]) for x in OUTP))
# ---------- desplegado ----------
bpy.ops.object.select_all(action="DESELECT")
for o,l in fin:
    while l.data.uv_layers: l.data.uv_layers.remove(l.data.uv_layers[0])
    l.data.uv_layers.new(name="Atlas"); l.select_set(True); bpy.context.view_layer.objects.active=l
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=0,area_weight=0,correct_aspect=False,scale_to_bounds=False); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode="OBJECT")
def uvs(l): a=np.empty(len(l.data.loops)*2,np.float32); l.data.uv_layers["Atlas"].data.foreach_get("uv",a); return a.reshape(-1,2)
def setuv(l,a): l.data.uv_layers["Atlas"].data.foreach_set("uv",np.asarray(a,np.float32).ravel()); l.data.update()
for o,l in fin: setuv(l,uvs(l)*(2.3 if any(s in l.name for s in("Ojo","Eye")) else 1.75 if head(l.name) else 1))
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(rotate=True,scale=True,margin_method="FRACTION",margin=.0010,shape_method="CONCAVE"); bpy.ops.object.mode_set(mode="OBJECT")
for o,l in fin: setuv(l,uvs(l)*[.998,.978]+[.001,.021])
say("desplegado")
# ---------- texturas ----------
sc=bpy.context.scene; sc.cycles.samples=6; sc.cycles.use_denoising=False; sc.render.bake.use_clear=False; sc.render.bake.margin=0; sc.render.bake.use_selected_to_active=True; sc.render.bake.cage_extrusion=.0035; sc.render.bake.max_ray_distance=.012
im={k:bpy.data.images.new(k,SIZE if k in("color","normal") else SIZE//2,SIZE if k in("color","normal") else SIZE//2,alpha=True,float_buffer=True) for k in("color","normal","mascara","emision")}
for k,i in im.items(): i.colorspace_settings.name="Non-Color"; i.pixels.foreach_set(np.zeros(len(i.pixels),np.float32))
mats={o.data.materials[0] for o,_ in fin}; rig_={}
for m in mats:
    t=m.node_tree; L=t.links; b=next(n for n in t.nodes if n.type=="BSDF_PRINCIPLED"); out=next(n for n in t.nodes if n.type=="OUTPUT_MATERIAL"); em=t.nodes.new("ShaderNodeEmission")
    for n in t.nodes:
        if n.type=="AMBIENT_OCCLUSION": n.only_local=True
    def sock(name):
        s=b.inputs[name]
        if s.links: return s.links[0].from_socket
        v=s.default_value
        if hasattr(v,"__len__"): n=t.nodes.new("ShaderNodeRGB"); n.outputs[0].default_value=v
        else: n=t.nodes.new("ShaderNodeValue"); n.outputs[0].default_value=v
        return n.outputs[0]
    cb=t.nodes.new("ShaderNodeCombineColor"); L.new(sock("Metallic"),cb.inputs[0]); cw=b.inputs["Coat Weight"].default_value; k=t.nodes.new("ShaderNodeMath"); k.operation="MULTIPLY_ADD"; L.new(sock("Roughness"),k.inputs[0]); k.inputs[1].default_value=1-.5*cw; k.inputs[2].default_value=.1*cw; L.new(k.outputs[0],cb.inputs[1])
    ev=t.nodes.new("ShaderNodeVectorMath"); ev.operation="SCALE"; L.new(sock("Emission Color"),ev.inputs[0]); L.new(sock("Emission Strength"),ev.inputs[3]); rig_[m]=(t,b,out,em,dict(color=sock("Base Color"),mascara=cb.outputs[0],emision=ev.outputs[0]))
def mode(k):
    for m,(t,b,out,em,s) in rig_.items():
        if k=="normal": t.links.new(b.outputs[0],out.inputs[0])
        else: t.links.new(s[k],em.inputs[0]); t.links.new(em.outputs[0],out.inputs[0])
tm=bpy.data.materials.new("destino"); tm.use_nodes=True; tn=tm.node_tree.nodes.new("ShaderNodeTexImage"); tm.node_tree.nodes.active=tn
# mismo material y poco tamaño: juntas en una sola pasada
groups=[]; small=[]
for o,l in fin: l.data.materials.clear(); l.data.materials.append(tm); (small if len(l.data.polygons)<900 else groups).append((o,l) if len(l.data.polygons)<900 else ([o],l))
if small:
    for _,l in small: l["n"]=len(l.data.vertices)
    wi=np.concatenate([W[l.name][0] for _,l in small]); ww=np.concatenate([W[l.name][1] for _,l in small]); bpy.ops.object.select_all(action="DESELECT"); [l.select_set(True) for _,l in small]; a=small[0][1]; bpy.context.view_layer.objects.active=a; hs=[o for o,_ in small]; sel=[l for _,l in small]
    # une en el mismo orden que los pesos
    bm=[(V(l),N(l),[tuple(p.vertices) for p in l.data.polygons],uvs(l)) for l in sel]; me=bpy.data.meshes.new("junto"); off=np.cumsum([0]+[len(x[0]) for x in bm]); me.from_pydata(np.concatenate([x[0] for x in bm]).tolist(),[],[tuple(int(i+k) for i in f) for x,k in zip(bm,off) for f in x[2]]); me.uv_layers.new(name="Atlas"); me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool)); j=bpy.data.objects.new("L_junto",me); bpy.context.collection.objects.link(j); setuv(j,np.concatenate([x[3] for x in bm])); me.materials.append(tm); W["L_junto"]=(wi,ww)
    for l in sel: bpy.data.objects.remove(l)
    groups.append((hs,j))
OUTT=P+f"Assets/_Project/Art/Creatures/{NAME}/"; os.makedirs(OUTT,exist_ok=True); ns=max(1,len(swatch)); import json
for o in bpy.data.objects: o.hide_render=True
for k in("color","mascara","emision","normal"):
    mode(k); tn.image=im[k]
    if k=="emision" and not any(any(x>0 for x in m_[1].inputs["Emission Color"].default_value[:3]) and m_[1].inputs["Emission Strength"].default_value>0 or m_[1].inputs["Emission Color"].links for m_ in rig_.values()): continue
    for hs,l in groups:
        bpy.ops.object.select_all(action="DESELECT")
        for h in hs: h.hide_render=False; h.hide_set(False); h.select_set(True)
        l.hide_render=False; l.select_set(True); bpy.context.view_layer.objects.active=l; bpy.ops.object.bake(type="NORMAL" if k=="normal" else "EMIT")
        for h in hs: h.hide_render=True
        l.hide_render=True
    say("textura",k)
from numpy import roll
def fill(a):
    """Extiende cada isla hacia fuera para que no asome el fondo al alejarse."""
    ok=a[:,:,3]>.5; c=a[:,:,:3]
    for _ in range(10 if a.shape[0]>3000 else 6):
        s=np.zeros_like(c); n=np.zeros(ok.shape,np.float32)
        for ax,dv in((0,1),(0,-1),(1,1),(1,-1)): k=roll(ok,dv,ax); s+=roll(c,dv,ax)*k[:,:,None]; n+=k
        j=(~ok)&(n>0); c[j]=s[j]/n[j][:,None]; ok=ok|j
    c[~ok]=c[a[:,:,3]>.5].mean(0) if (a[:,:,3]>.5).any() else 0; return c
def save(name,c,srgb):
    h,w=c.shape[:2]; i=bpy.data.images.new(name,w,h,alpha=c.shape[2]==4); i.colorspace_settings.name="Non-Color"; c=np.clip(c,0,1)
    if srgb: c=np.concatenate([np.where(c[:,:,:3]<=.0031308,c[:,:,:3]*12.92,1.055*np.maximum(c[:,:,:3],1e-6)**(1/2.4)-.055),c[:,:,3:]],2)
    if c.shape[2]==3: c=np.concatenate([c,np.ones((h,w,1),c.dtype)],2)
    i.pixels.foreach_set(c.astype(np.float32).ravel()); i.filepath_raw=OUTT+name+".png"; i.file_format="PNG"; i.save()
A_={}
for k,i in im.items(): a=np.empty(len(i.pixels),np.float32); i.pixels.foreach_get(a); A_[k]=fill(a.reshape(i.size[1],i.size[0],4))
for s,(c,me_,ro,e) in enumerate(swatch):
    for k,val in(("color",c),("mascara",(me_,ro,0)),("emision",e),("normal",(.5,.5,1))): h,w=A_[k].shape[:2]; A_[k][:int(h*.018),int(w*s/ns):int(w*(s+1)/ns)]=val
peak=float(max(1e-6,A_["emision"].max())); m_=A_["mascara"]; extra["emision"]=peak if peak>.01 else 0
save(NAME+"_color",A_["color"],True); save(NAME+"_normal",A_["normal"],False); save(NAME+"_mask",np.dstack([m_[:,:,0],np.ones_like(m_[:,:,0]),np.zeros_like(m_[:,:,0]),1-m_[:,:,1]]),False)
if extra["emision"]: save(NAME+"_emision",A_["emision"][::2,::2]/peak,True)
elif os.path.exists(OUTT+NAME+"_emision.png"): os.remove(OUTT+NAME+"_emision.png")
say("guardadas",len(swatch),"muestras; emisión",round(peak,2))
# ---------- malla en reposo ----------
Vv=[];Nn=[];Uu=[];Ff=[];Wi=[];Ww=[];b0=0
for hs,l in groups:
    me=l.data; me.calc_loop_triangles(); lt=np.array([t.loops[:] for t in me.loop_triangles]); lv=np.empty(len(me.loops),np.int32); me.loops.foreach_get("vertex_index",lv); uv=uvs(l); key=np.c_[lv,np.round(uv*65536).astype(np.int64)]; _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); vi=lv[first]; Vv.append(V(l)[vi]); Nn.append(N(l)[vi]); Uu.append(uv[first]); Ff.append(inv.reshape(-1)[lt]+b0); Wi.append(W[l.name][0][vi]); Ww.append(W[l.name][1][vi]); b0+=len(vi)
for x in OUTP: Vv.append(x["v"]); Nn.append(x["n"]); Uu.append(np.tile([(x["sw"]+.5)/ns,.009],(len(x["v"]),1))); Ff.append(x["f"]+b0); Wi.append(x["wi"]); Ww.append(x["ww"]); b0+=len(x["v"])
Vv,Nn,Uu,Ff,Wi,Ww=map(np.concatenate,(Vv,Nn,Uu,Ff,Wi,Ww)); Ww=Ww/np.maximum(Ww.sum(1,keepdims=True),1e-9); rv,rn=unpose(swap(Vv),Wi,Ww,swap(Nn)); geo=np.cross(rv[Ff[:,1]]-rv[Ff[:,0]],rv[Ff[:,2]]-rv[Ff[:,0]]); s=np.einsum("ij,ij->i",geo,rn[Ff].sum(1))<0; Ff[s]=Ff[s][:,[0,2,1]]   # Unity: hacia fuera en sentido horario (mano izquierda)
say("FINAL",len(rv),"vértices",len(Ff),"triángulos, caja",rv.min(0).round(2),rv.max(0).round(2)); import json
SAL=HERE_+"/salida/"; os.makedirs(SAL,exist_ok=True)
with open(SAL+NAME+".bin","wb") as f:
    w=lambda t,a:f.write(np.asarray(a,t).tobytes()); w("<i4",[len(rv),len(Ff)]); w("<f4",rv); w("<f4",rn); w("<f4",Uu); w("<i4",Wi); w("<f4",Ww); w("<i4",Ff)
from mathutils import Matrix
def turn(i):
    """Los ojos descansan girados hacia donde miran; el resto, sin girar."""
    if not names[i].startswith(("Ojo_","Eye_")): return [0.,0.,0.,1.]
    q_=Matrix((Rj[parent[i]].T@Rj[i]).tolist()).to_quaternion(); return [q_.x,q_.y,q_.z,q_.w]
tip=lambda c:(rest[c[0][-1]]+Rj[c[0][-1]].T@(c[1]-P1[c[0][-1]]))
json.dump(dict(huesos=[dict(nombre=n,padre=int(p),x=float(r[0]),y=float(r[1]),z=float(r[2]),giro=turn(i)) for i,(n,p,r) in enumerate(zip(names,parent,rest))],cadenas=[dict(huesos=[int(i) for i in c[0]],x=float(tip(c)[0]),y=float(tip(c)[1]),z=float(tip(c)[2])) for c in chains],emision=extra["emision"],abre=[float(x) for r in extra.get("abre",[]) for x in r],propios=len(d["bones"])),open(SAL+NAME+".json","w"),indent=1)
say("listo")
