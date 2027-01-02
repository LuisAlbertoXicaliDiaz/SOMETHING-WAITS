# Peinado de niña: raya al medio, flequillo corto y dos trenzas que caen por delante. Lo ejecuta nina.py. Usa la textura de melena de la adulta.
from mathutils.bvhtree import BVHTree
R=np.random.default_rng(8); bm=bmesh.new(); bm.from_mesh(HEAD.data); bm.verts.ensure_lookup_table(); kd=KIND[HI]; bmesh.ops.delete(bm,geom=[v for v in bm.verts if kd[v.index]!="piel"],context="VERTS"); SCALP=BVHTree.FromBMesh(bm); bm.free()
bm=bmesh.new()
for _,o,_ in PIECES:
    if o.name.split(".")[0] in("Chaqueton","Capucha","Cuello","Bolsillos","Botones"): t=o.data.copy(); tmp=bpy.data.objects.new("t",t); bpy.context.collection.objects.link(tmp); m=tmp.modifiers.new("d","DECIMATE"); m.ratio=.06; e=bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get())); bm.from_mesh(e); bpy.data.objects.remove(tmp)
bm.from_mesh(SCARF.data); CLOTH=BVHTree.FromBMesh(bm); bm.free()
ez,ey_=EZ+DZ,child(EYE[None])[0][1]; top=V(HEAD)[kd=="piel"][:,2].max(); CEN=np.array([0,.012,ez+.030]); sk=V(HEAD)[kd=="piel"]; say("cráneo",top.round(3),"ojos",round(ez,3))
# Cráneo liso, sin orejas: radio por dirección.
NA,NE=144,72; EL0=math.radians(-58); rad=np.full((NA,NE),np.nan)
for i in range(NA):
    for j in range(NE):
        a,e=2*math.pi*i/NA,EL0+(math.pi/2-EL0)*j/(NE-1); d=np.array([math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)]); h=SCALP.ray_cast(Vector(CEN+d*.35),Vector(-d))[0]
        if h is not None: rad[i,j]=np.linalg.norm(np.array(h)-CEN); rad[i,j]=np.nan if (abs(h.x)>.070 and -.006<h.y<.050 and h.z<ez+.030) else rad[i,j]
for j in range(NE-1,-1,-1):
    ok=~np.isnan(rad[:,j]); k=np.nonzero(ok)[0]; rad[:,j]=np.interp(np.arange(NA),np.r_[k-NA,k,k+NA],np.tile(rad[k,j],3)) if ok.sum()>6 else rad[:,j+1]
for _ in range(10): rad=rad*.5+.125*(np.roll(rad,1,0)+np.roll(rad,-1,0)+np.c_[rad[:,:1],rad[:,:-1]]+np.c_[rad[:,1:],rad[:,-1:]])
def on(P,off):
    """Sobre el cráneo, a esa distancia."""
    D=np.asarray(P,float)-CEN; L=np.linalg.norm(D,axis=-1,keepdims=True); D=D/L; a=(np.arctan2(D[...,0],-D[...,1])%(2*np.pi))/(2*np.pi)*NA; e=np.clip((np.arcsin(np.clip(D[...,2],-1,1))-EL0)/(math.pi/2-EL0)*(NE-1),0,NE-1.001); i,j=a.astype(int)%NA,e.astype(int); f_,g_=a-np.floor(a),e-j; k=(i+1)%NA
    r=(rad[i,j]*(1-f_)+rad[k,j]*f_)*(1-g_)+(rad[i,j+1]*(1-f_)+rad[k,j+1]*f_)*g_; return CEN+D*(r+off)[...,None]
outw=lambda P: (lambda D: D/(np.linalg.norm(D,axis=-1,keepdims=True)+1e-9))(np.stack([P[...,0],P[...,1]-.012,np.maximum(P[...,2]-ez-.01,0)],-1))
HVV,HFF,HUU,HNN,HLV=[],[],[],[],[]; cnt=0; LV=1
def grid(P,uv,axis=None,own=.5):
    """Una lámina de pelo: P[a,b,3]."""
    global cnt; a,b=P.shape[:2]; N=np.cross(np.gradient(P,axis=0),np.gradient(P,axis=1)); N/=np.linalg.norm(N,axis=-1,keepdims=True)+1e-9; O=outw(P) if axis is None else (lambda D:D/(np.linalg.norm(D,axis=-1,keepdims=True)+1e-9))(P-axis); flip=(N*O).sum()<0; N=-N if flip else N; N=N*own+O*(1-own); N/=np.linalg.norm(N,axis=-1,keepdims=True)+1e-9
    i,j=np.meshgrid(np.arange(a-1),np.arange(b-1),indexing="ij"); k=(i*b+j).ravel()+cnt; F_=np.stack([k,k+b,k+b+1,k+1],1); HVV.append(P.reshape(-1,3)); HUU.append(uv.reshape(-1,2)); HNN.append(N.reshape(-1,3)); HFF.append(F_[:,::-1] if flip else F_); HLV.append(np.full(len(F_),LV)); cnt+=a*b
def sheet_uv(a,t,u0,u1): u,v=np.meshgrid(np.linspace(u0,u1,a),.985-.90*np.asarray(t),indexing="ij"); return np.stack([u,v],-1)
def lock(Cc,t,w,hump=.24,out=None):
    """Un mechón suelto: tira con lomo, de las cuatro franjas de puntas de la textura."""
    T=np.gradient(Cc,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True)+1e-9; O=outw(Cc) if out is None else out; B=np.cross(T,O); B/=np.linalg.norm(B,axis=1,keepdims=True)+1e-9; k=R.integers(4); u0=.755+k*.0605; u1=u0+.056; u0,u1=(u0,u1) if R.random()<.5 else (u1,u0); global LV; LV=0; grid(np.stack([Cc-B*w[:,None],Cc+O*(w*hump)[:,None],Cc+B*w[:,None]]),sheet_uv(3,t,u0,u1)); LV=1
def curve(way,m):
    way=np.array(way,float); way=np.vstack([2*way[0]-way[1],way,2*way[-1]-way[-2]]); out=[]
    for k in range(1,len(way)-2): t=np.linspace(0,1,14,endpoint=False)[:,None]; a,b,c_,d=way[k-1:k+3]; out.append(.5*(2*b+(c_-a)*t+(2*a-5*b+4*c_-d)*t**2+(3*b-a-3*c_+d)*t**3))
    Q=np.vstack([*out,way[-2][None]]); L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(Q,axis=0),axis=1))]; return np.stack([np.interp(np.linspace(0,L[-1],m),L,Q[:,e]) for e in range(3)],1)
# ---- Del nacimiento en la raya hasta detrás de cada oreja ----
zero=np.zeros(1); hair_front=np.array([0,sk[:,1].min()*.86,ez+.064]); FR=on(hair_front[None],zero)[0]; CR=on(np.array([[0,.030,top+.02]]),zero)[0]; BK=on(np.array([[0,.14,ez+.050]]),zero)[0]; NP=on(np.array([[0,.12,ez-.062]]),zero)[0]
line=on(curve([FR,(FR+CR)/2+[0,0,.02],CR,(CR+BK)/2+[0,.02,.02],BK,NP],80),np.zeros(80)); NS,NT=34,22; GATHER={}; SHEETS=[]
for s in(-1,1):
    G0=on(np.array([[s*.080,.052,ez-.046]]),np.array([.010]))[0]; GATHER[s]=G0; A=np.zeros((NS,NT,3)); u=np.linspace(0,1,NT)
    for i in range(NS):
        q=i/(NS-1); root=line[int(q*79)]+[s*.0012,0,0]; spread=(q-.5)*.020; end=G0+[0,spread*.9,-abs(spread)*.2]; mid=(root+end)/2
        fwd=(1-q)**1.6; ctrl=np.array([s*(.082+.006*fwd),root[1]*.42+.018*(1-fwd)-.030*fwd,(root[2]*.55+end[2]*.45)+.018*fwd]); P=((1-u)**2)[:,None]*root+(2*u*(1-u))[:,None]*ctrl+(u**2)[:,None]*end; A[i]=on(P,.0035+.0085*ss(0,.22,u)*(1-.35*u)+.003*np.sin(q*math.pi))
    for _ in range(3): B_=A.copy(); B_[1:-1,1:-1]=(A[:-2,1:-1]+A[2:,1:-1]+A[1:-1,:-2]+A[1:-1,2:])/4; A=B_
    SHEETS.append((A,s)); grid(A,sheet_uv(NS,u*.42,.02,.72) if s>0 else sheet_uv(NS,u*.42,.72,.02))
    for k in range(74):                                                                                                   # mechones peinados encima
        c0=np.clip((k+R.uniform(0,1))/74*(NS-1)+R.normal(0,.3),.1,NS-1.1); i=int(c0); f_=c0-i; m=15; a,b=R.uniform(0,.10),1.; t=np.linspace(a,b,m); col=(A[i]*(1-f_)+A[i+1]*f_); Cc=np.stack([np.interp(t,u,col[:,e]) for e in range(3)],1); Cc+=outw(Cc)*(np.interp(t,(0,.12,.9,1),(-.001,1,1,.5))*R.uniform(.0008,.0032))[:,None]; lock(Cc,t*.42,R.uniform(.0052,.0088)*np.interp(t,(0,.15,.8,1),(.5,1,1,.75)))
# ---- Flequillo: sale de debajo del peinado, cae sobre la frente y se despeina en las puntas ----
fm=sk[:,1].min(); U_=np.linspace(0,1,NT)
for lay in range(3):
    m=17; n_=27; A=np.zeros((n_,m,3))
    for i in range(n_):
        q=i/(n_-1)*2-1; aq=abs(q); sh=SHEETS[1 if q>=0 else 0][0]; e0=np.array([np.interp(.02+.40*aq,U_,sh[0][:,e]) for e in range(3)]); e1=np.array([np.interp(.02+.40*aq,U_,sh[7][:,e]) for e in range(3)]); e0=e0-outw(e0[None])[0]*(.0022+.0012*lay); e1=e1-outw(e1[None])[0]*(.0040+.0012*lay)
        xe=q*(.0650-.002*lay); ze=ez+.0270-.003*lay-.010*aq**3+.0020*math.sin(q*7+lay*2); tip_=on(np.array([[xe,fm,ze]]),np.array([.0068+.0016*(2-lay)]))[0]; mid=on(((e0*.45+tip_*.55)+[0,-.01,.004])[None],np.array([.0118-.0014*lay]))[0]; A[i]=curve([e1,e0,mid,tip_],m)
    for _ in range(3): B_=A.copy(); B_[1:-1,1:-1]=(A[:-2,1:-1]+A[2:,1:-1]+A[1:-1,:-2]+A[1:-1,2:])/4; A=B_
    t=np.linspace(.10,.93,m); grid(A-outw(A)*.0012,sheet_uv(n_,t,.06+.1*lay,.50+.1*lay))
    for k in range(36):
        c0=np.clip((k+R.uniform(0,1))/36*(n_-1),.05,n_-1.05); i=int(c0); f_=c0-i; w=np.linspace(0,1,m); Cc=(A[i]*(1-f_)+A[i+1]*f_)+outw(A[i])*(R.uniform(.0003,.0020)*np.interp(w,(0,.35,.5,1),(-1,-.6,1,1.2)))[:,None]+np.array([R.normal(0,.0038),0,R.uniform(-.0065,.0025)])*(w**2)[:,None]; lock(Cc,np.linspace(.10,1.,m),R.uniform(.0036,.0064)*np.interp(w,(0,.2,.7,1),(.5,1,.9,.28)))
# ---- Trenzas: tres cabos, por delante de los hombros ----
TIES=[]; BRAID={}
for s in(-1,1):
    g0=GATHER[s]; way=[g0+[0,.004,.010],g0+[s*.004,-.002,-.018],[s*.085,.026,ez-.080],[s*.086,-.006,ez-.112],[s*.083,-.046,ez-.146],[s*.076,-.078,ez-.186],[s*.070,-.092,ez-.235],[s*.067,-.098,ez-.300]]; m=120; Cc=curve(way,m)
    for _ in range(16):
        for i in range(m):
            if Cc[i][2]<ez-.118:                                                                                         # por delante del hombro: solo se adelanta, nunca se desvía
                hy=[h.y for e in(-.010,0,.010) if (h:=CLOTH.ray_cast(Vector((Cc[i][0]+e,-.5,Cc[i][2])),Vector((0,1,0)))[0]) is not None]
                if hy: Cc[i][1]=min(Cc[i][1],min(hy)-.0115)
            for tree,k in((SCALP,.0105),):
                h,nn,_f,dist=tree.find_nearest(Vector(Cc[i]))
                if h is not None and dist<.06 and (Vector(Cc[i])-h).dot(nn)<k: Cc[i]=np.array(h+nn*k)
        Cc[1:-1]=(Cc[:-2]+2*Cc[1:-1]+Cc[2:])/4
    L0=np.r_[0,np.cumsum(np.linalg.norm(np.diff(Cc,axis=0),axis=1))]; Cc=np.stack([np.interp(np.linspace(0,L0[-1],m),L0,Cc[:,e]) for e in range(3)],1); T=np.gradient(Cc,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); N=np.zeros_like(Cc)
    for i in range(m): h,nn,_f,dist=CLOTH.find_nearest(Vector(Cc[i])) if Cc[i][2]<ez-.10 else (None,None,None,None); w=np.array(nn) if h is not None and dist<.06 else outw(Cc[i:i+1])[0]; w=w-T[i]*w.dot(T[i]); N[i]=w/(np.linalg.norm(w)+1e-9)
    for _ in range(40): N[1:-1]=(N[:-2]+2*N[1:-1]+N[2:])/4; N-=T*(N*T).sum(1,keepdims=True); N/=np.linalg.norm(N,axis=1,keepdims=True)
    B=np.cross(T,N); z_=np.linspace(0,1,m); L=np.linalg.norm(np.diff(Cc,axis=0),axis=1).sum(); size=np.interp(z_,(0,.08,.4,.9,1),(.0100,.0118,.0118,.0092,.0070)); ph=z_*L/.050*2*np.pi; ang=np.linspace(0,2*np.pi,9); BRAID[s]=(Cc,T,N,B,size)
    for a in range(3):
        f_=ph+a*2*np.pi/3; P=Cc+B*(1.0*size*np.sin(f_))[:,None]+N*(.62*size*np.sin(2*f_))[:,None]; tn=np.gradient(P,axis=0); tn/=np.linalg.norm(tn,axis=1,keepdims=True); b2=np.cross(tn,N); b2/=np.linalg.norm(b2,axis=1,keepdims=True); n2=np.cross(b2,tn); tb=np.stack([P+b2*(size*.90*math.cos(q))[:,None]+n2*(size*.68*math.sin(q))[:,None] for q in ang]); grid(tb,sheet_uv(9,.12+.50*z_,.06+a*.2,.19+a*.2),P[None],1.)
    for k in range(9):                                                                                                    # pelillos que se escapan
        i0=R.integers(4,m-12); q=np.linspace(0,1,7); a=R.uniform(0,6.28); o_=B[i0]*math.cos(a)+N[i0]*abs(math.sin(a)); Q=Cc[i0]+T[i0]*(q*R.uniform(.018,.034))[:,None]+o_*(size[i0]*1.15+.0035*q**1.5)[:,None]; lock(Q,.5+.45*q,.0011*np.interp(q,(0,.3,1),(.6,1,.2)))
    for k in range(18): a=k*2.4; q=np.linspace(0,1,8); o_=B[-1]*math.cos(a)+N[-1]*math.sin(a)*.8; Q=Cc[-1]+T[-1]*(q*R.uniform(.036,.056))[:,None]+o_*(.0035+.0105*np.sin(q*2.3)-.004*q)[:,None]; lock(Q,.48+.50*q,.0062*np.interp(q,(0,.3,.7,1),(.6,1,.9,.3)))
    TIES.append((Cc[-1],T[-1],B[-1],N[-1],size[-1]))
def skeins():
    """Pelusa de la frente y la nuca: lo que no llega a la trenza."""
    for k in range(18):
        s=1 if k%2 else -1; q=np.linspace(0,1,8)
        if k<18: p=on(np.array([[s*R.uniform(.062,.074),R.uniform(-.040,-.012),ez+R.uniform(.012,.040)]]),np.array([.004]))[0]; d=np.array([s*.004,-.004+R.normal(0,.004),-R.uniform(.030,.055)]); Q=p+d*q[:,None]+np.array([s*.005,-.003,0])*np.sin(q*3)[:,None]
        else: p=on(np.array([[R.uniform(-.045,.045),.11,ez-R.uniform(.045,.058)]]),np.array([.003]))[0]; Q=p+np.array([R.normal(0,.006),.004,-R.uniform(.016,.030)])*q[:,None]
        lock(Q,.45+.5*q,.0020*np.interp(q,(0,.3,1),(.6,1,.15)))
skeins(); HV_,HF_,HU_,HN_=map(np.concatenate,(HVV,HFF,HUU,HNN)); me=bpy.data.meshes.new("Pelo"); me.from_pydata(HV_.tolist(),[],HF_.tolist()); uv=me.uv_layers.new(name="Atlas"); vi=np.empty(len(me.loops),np.int32); me.loops.foreach_get("vertex_index",vi); uv.data.foreach_set("uv",HU_[vi].astype(np.float32).ravel()); me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool)); me.normals_split_custom_set(HN_[vi].tolist()); HAIR=bpy.data.objects.new("Pelo",me); bpy.context.collection.objects.link(HAIR); say("pelo",2*len(HF_),"triángulos")
# Gomas rojas de las trenzas: con la ropa, para que lleven su color.
for k,(p0,t0,b0,n0,z0) in enumerate(TIES):
    f=F(p0-.03,p0+.03,H*.42); an=np.linspace(0,2*math.pi,25); f.path([p0+b0*(z0*1.75*math.cos(a))+n0*(z0*1.30*math.sin(a)) for a in an],.0046,.002); f.path([p0+t0*.005+b0*(z0*1.6*math.cos(a))+n0*(z0*1.2*math.sin(a)) for a in an],.0040,.002); o=f.mesh("Goma"); p=V(o); piece("Ropa",o,np.broadcast_to(C(.40,.040,.026),p.shape)*(.7+.6*noise(p,90,2))[:,None],.7,0,0,260,(.2,900))
