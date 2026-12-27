"""La celda de Dogdi (Docs/design/DOGDI.md): rejas del rincón de los corrales con su puerta, el nido de paja, el candado blindado, su arco y la llave de anilla.
blender -b --python celda.py -- Celda|Candado [mirar] <carpeta de este archivo>
Celda: Reja (dos lados, 4 x 4 m), Puerta (la bisagra en el origen, 1,2 x 2,05 m) y Paja.  Candado: Candado, Arco y Llave.  Sale en salida/<nombre>.bin y Art/Models/<nombre>/.
Metros; x este, y norte (Unity: z), z arriba. El origen de la celda es su esquina suroeste; la puerta va en el lado sur y abre hacia fuera."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,bmesh,numpy as np
from mathutils import Vector,Matrix
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; NAME=A_[0]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","2048" if NAME=="Celda" else "1024")); T0=time.time(); say=lambda *a: print(f"[{NAME.upper()} %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); PIECES=[]; TUF=[]; STRIP=.02 if NAME=="Celda" else .004; WEIGHT={}; R=np.random.default_rng(5)
RAMP=[((.055,.038,.016),(.27,.20,.090)),((.040,.028,.013),(.19,.135,.058)),((.070,.050,.022),(.33,.255,.125)),((.030,.020,.011),(.115,.075,.035))]
def V(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("co",a); return a.reshape(-1,3).astype(float)
def Nv(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("normal",a); return a.reshape(-1,3).astype(float)
class Low:
    """Malla ligera hecha a mano: tubos y cajas con el canto matado. No se reduce después."""
    def __init__(s): s.bm=bmesh.new()
    def tube(s,a,b,r,n=8,r2=None,caps=True):
        a,b=Vector(a),Vector(b); d=b-a; M=Matrix.Translation((a+b)/2)@d.to_track_quat("Z","Y").to_matrix().to_4x4(); bmesh.ops.create_cone(s.bm,cap_ends=caps,segments=n,radius1=r,radius2=r if r2 is None else r2,depth=d.length,matrix=M@Matrix.Rotation(math.pi/n,4,"Z"))
    def box(s,c,h,bev=.003,rot=None):
        t=bmesh.new(); bmesh.ops.create_cube(t,size=2); [setattr(v,"co",Vector([v.co[i]*h[i] for i in range(3)])) for v in t.verts]
        if bev: bmesh.ops.bevel(t,geom=t.edges[:],offset=bev,segments=1)
        me=bpy.data.meshes.new("t"); t.to_mesh(me); t.free(); me.transform(Matrix.Translation(Vector(c))@(rot.to_4x4() if rot else Matrix())); s.bm.from_mesh(me)
    def path(s,p,r,n=8):
        for a,b in zip(p[:-1],p[1:]): s.tube(a,b,r,n)
    def done(s,name): me=bpy.data.meshes.new(name); s.bm.to_mesh(me); s.bm.free(); o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); return o
def mat(o,base,rough,metal=0.,rust=.0,dirt=.3,worn=(0,0,0),scale=1.,low=.0,paint=None):
    """Metal viejo por nodos: óxido a manchas, roce en los cantos y mugre abajo."""
    m=bpy.data.materials.new("m_"+o.name); m.use_nodes=True; t=m.node_tree; N=t.nodes; L=t.links.new; b=next(x for x in N if x.type=="BSDF_PRINCIPLED"); co=N.new("ShaderNodeTexCoord").outputs["Object"]
    def mix(a,c,f):
        x=N.new("ShaderNodeMixRGB")
        for i,q in((0,f),(1,a),(2,c)): L(q,x.inputs[i]) if hasattr(q,"node") else setattr(x.inputs[i],"default_value",q if i==0 else (*q,1))
        return x.outputs[0]
    def grain(s,lo,hi,det=6,sq=(1,1,1)):
        k=N.new("ShaderNodeVectorMath"); k.operation="MULTIPLY"; k.inputs[1].default_value=sq; L(co,k.inputs[0]); x=N.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value=s*scale; x.inputs["Detail"].default_value=det; L(k.outputs[0],x.inputs["Vector"]); r=N.new("ShaderNodeMapRange"); r.inputs[1].default_value=lo; r.inputs[2].default_value=hi; L(x.outputs[0],r.inputs[0]); return r.outputs[0]
    def op(k,a,c):
        x=N.new("ShaderNodeMath"); x.operation=k; x.use_clamp=True
        for i,q in enumerate((a,c)): L(q,x.inputs[i]) if hasattr(q,"node") else setattr(x.inputs[i],"default_value",q)
        return x.outputs[0]
    c=mix(tuple(x*.75 for x in base),tuple(min(1,x*1.3) for x in base),grain(7,.35,.65)); ro=(rough,)*3; me=(metal,)*3
    if any(worn):
        g=N.new("ShaderNodeNewGeometry"); e=N.new("ShaderNodeMapRange"); e.inputs[1].default_value=.505; e.inputs[2].default_value=.56; L(g.outputs["Pointiness"],e.inputs[0]); w=op("MULTIPLY",e.outputs[0],grain(40,.35,.6)); c=mix(c,worn,w)
    if rust:
        r=op("ADD",op("MULTIPLY",grain(9,.62-.25*rust,.74-.2*rust),1.),op("MULTIPLY",grain(55,.60,.72),.6*rust)); c=mix(c,mix((.050,.020,.010),(.150,.052,.018),grain(60,.35,.65)),r); ro=mix(ro,(.92,)*3,r); me=mix(me,(0,)*3,r); s_=op("MULTIPLY",grain(8,.55,.75,3,(1,1,.10)),.55*rust); c=mix(c,(.075,.030,.014),s_)
    d=op("MULTIPLY",grain(5,.42,.70),dirt); c=mix(c,(.050,.043,.033),d); ro=mix(ro,(.9,)*3,d); me=mix(me,(0,)*3,d)
    if low: z=N.new("ShaderNodeSeparateXYZ"); L(co,z.inputs[0]); r=N.new("ShaderNodeMapRange"); r.inputs[1].default_value=low; r.inputs[2].default_value=0; L(z.outputs[2],r.inputs[0]); q=op("MULTIPLY",r.outputs[0],grain(6,.25,.6)); c=mix(c,(.045,.035,.024),q); ro=mix(ro,(.95,)*3,q); me=mix(me,(0,)*3,q)
    f=N.new("ShaderNodeMixRGB"); f.name="TONO"; f.inputs[0].default_value=0; L(c,f.inputs[1]); k=N.new("ShaderNodeCombineColor"); k.name="BRILLO"; [L(q,k.inputs[i]) if hasattr(q,"node") else setattr(k.inputs[i],"default_value",q[0]) for i,q in enumerate((me,ro))]
    L(f.outputs[0],b.inputs["Base Color"]); s=N.new("ShaderNodeSeparateColor"); L(k.outputs[0],s.inputs[0]); L(s.outputs[0],b.inputs["Metallic"]); L(s.outputs[1],b.inputs["Roughness"])
    x=N.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value=140*scale; L(co,x.inputs["Vector"]); u=N.new("ShaderNodeBump"); u.inputs["Strength"].default_value=.4; u.inputs["Distance"].default_value=.0012/scale; L(x.outputs[0],u.inputs["Height"]); L(u.outputs[0],b.inputs["Normal"]); o.data.materials.clear(); o.data.materials.append(m); return o
def piece(part,o,goal=1e9,smooth=False):
    if smooth: o.data.polygons.foreach_set("use_smooth",np.ones(len(o.data.polygons),bool))
    PIECES.append((part,o,goal)); return o
IRON=(.050,.056,.055); GALV=(.20,.205,.20); BRASS=(.52,.33,.085); STEEL=(.46,.46,.45)
if NAME=="Celda":
    CAGE,RAY,AOD=.004,.012,.35; S=4.; T=2.42; DX0,DW,DH=1.95,1.20,2.05; JO=dict(Reja=(0,0,0),Puerta=(DX0,0,0),Paja=(0,0,0)); BAR=.012
    k=Low()
    def side(p0,p1,skip=None):
        """Un paño: carriles abajo, en medio y arriba, y barrotes cada once centímetros."""
        p0,p1=Vector(p0),Vector(p1); d=(p1-p0); L_=d.length; u=d/L_; ax=0 if abs(u.x)>.5 else 1; h=lambda l,a,b:(l,a,b) if ax==0 else (a,l,b)
        spans=[(0,L_)] if skip is None else [(0,skip[0]),(skip[1],L_)]
        for a,b in spans:
            for z,t in((.045,.022),(1.12,.016)): c=p0+u*(a+b)/2; k.box((c.x,c.y,z),h((b-a)/2,.007 if z>1 else .025,t),.002)
        c=p0+u*L_/2; k.box((c.x,c.y,T),h(L_/2,.025,.025),.004)
        n=round(L_/.11)
        for i in range(1,n):
            q=L_*i/n
            if skip and skip[0]-.03<q<skip[1]+.03:
                if DH+.10<T: k.tube((*(p0+u*q).xy,DH+.075),(*(p0+u*q).xy,T-.02),BAR,6,caps=False)
                continue
            k.tube((*(p0+u*q).xy,.05),(*(p0+u*q).xy,T-.02),BAR,6,caps=False)
    side((0,0,0),(S,0,0),(DX0-.035,DX0+DW+.035)); side((0,S,0),(0,0,0))
    for x,y in((0,0),(S-.03,0),(0,S-.03),(DX0-.040,0),(DX0+DW+.040,0)): k.box((x,y,T/2),(.030,.030,T/2),.004); k.box((x,y,.006),(.065,.065,.006),.002); [k.tube((x+a*.048,y+b*.048,.012),(x+a*.048,y+b*.048,.024),.008,6) for a in(-1,1) for b in(-1,1)]
    k.box((DX0+DW/2,0,DH+.050),(DW/2+.01,.026,.026),.003)                                                     # dintel
    k.box((DX0+DW+.012,-.014,1.06),(.010,.010,.055),.002); k.box((DX0+DW+.040,-.040,1.06),(.028,.012,.075),.003)   # cerradero
    ST=k.done("Rejas"); mat(ST,IRON,.62,.35,.55,.35,(.13,.12,.11),1.,.45); piece("Reja",ST)
    k=Low(); w=DW-.02; x0=DX0+.012
    for a,b in(((x0+.018,0,DH/2+.02),(.018,.018,DH/2-.03)),((x0+w-.030,0,DH/2+.02),(.018,.018,DH/2-.03)),((x0+w/2-.006,0,.070),(w/2-.006,.018,.022)),((x0+w/2-.006,0,DH-.020),(w/2-.006,.018,.018)),((x0+w/2-.006,0,1.06),(w/2-.006,.010,.048))): k.box(a,b,.003)
    for i in range(1,10): x=x0+.018+(w-.048)*i/10; k.tube((x,0,.08),(x,0,DH-.03),BAR,6,caps=False)
    for z in(.32,1.72): k.tube((x0-.018,-.026,z-.06),(x0-.018,-.026,z+.06),.013,8); k.box((x0+.03,-.022,z),(.050,.005,.022),.001)
    k.box((x0+w-.10,-.022,1.06),(.090,.006,.034),.002); k.box((x0+w-.030,-.034,1.06),(.013,.010,.030),.002)                 # pletina donde muerde el candado
    # Arañazos y barrotes torcidos hacia fuera: algo tiró de la reja desde este lado.
    DO=k.done("Puerta"); v=V(DO); d=np.exp(-((v[:,0]-(x0+.52))/.16)**2-((v[:,2]-.62)/.30)**2); v[:,1]-=.030*d; DO.data.vertices.foreach_set("co",v.astype(np.float32).ravel()); mat(DO,IRON,.58,.40,.60,.30,(.16,.15,.14),1.,.45); piece("Puerta",DO)
    # ---- Paja: un nido hundido en el rincón y manojos sueltos, de tiras finas ----
    NX,NY=2.95,3.02
    f=Field((1.55,1.65,-.05),(3.99,3.99,.26),.013); X,Y=[(np.arange(f.n[i])*f.h+f.lo[i]) for i in(0,1)]; g=np.stack(np.meshgrid(X,Y,indexing="ij"),-1); r=np.hypot((g[...,0]-NX)/1.18,(g[...,1]-NY)/1.05); q=np.c_[g.reshape(-1,2),np.zeros(g[...,0].size)]; r=r+(noise(q+9,3.2,3).reshape(r.shape)-.5)*.55; H_=(.105*np.exp(-((r-.72)/.24)**2)+.050*np.exp(-(r/.6)**2)+.10*np.exp(-((g[...,0]-3.72)/.22)**2-((g[...,1]-3.72)/.22)**2))*(.55+.9*noise(q,4,4).reshape(r.shape))-.028*np.clip((r-.92)/.15,0,1)-.004
    Z=(np.arange(f.n[2])*f.h+f.lo[2]); f.D=np.maximum(Z[None,None,:]-H_[:,:,None],-.02-Z[None,None,:]).astype(np.float32); o=f.mesh("Lecho",smooth=1)
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z<-.003],context="VERTS"); bm.to_mesh(o.data); bm.free(); mat(o,(.058,.042,.020),.95,0,0,.6,(0,0,0),2.); piece("Paja",o,1500,True)
    hz=lambda x,y: float(H_[int(np.clip((x-f.lo[0])/f.h,0,f.n[0]-1)),int(np.clip((y-f.lo[1])/f.h,0,f.n[1]-1))]) if 1.55<x<3.99 and 1.65<y<3.99 else 0.
    vv,nn,uu,ff=[],[],[],[]
    for i in range(1500):
        loose=i>1240
        if loose: x,y=R.uniform(.25,3.85),R.uniform(.25,3.85)
        else: a=R.uniform(0,6.283); rr=np.clip(R.normal(.72,.26),.05,1.12); x,y=NX+math.cos(a)*rr*1.18,NY+math.sin(a)*rr*1.05
        if not(.1<x<3.93 and .1<y<3.93): continue
        L_=R.uniform(.12,.30); a=R.uniform(0,6.283) if loose or R.random()<.35 else math.atan2(y-NY,x-NX)+math.pi/2+R.normal(0,.5); d=np.array([math.cos(a),math.sin(a),0]); s=np.array([-d[1],d[0],0])*R.uniform(.0026,.0042); up=0 if loose else R.uniform(.0,.05); b=len(vv); t0=int(R.integers(0,4)); ua=(t0+R.uniform(.05,.4))/4; ub=(t0+R.uniform(.55,.95))/4
        for j,t in enumerate((-.5,0,.5)):
            p=np.array([x,y,0])+d*L_*t; p[:2]=np.clip(p[:2],.03,3.97); p[2]=max(0,hz(p[0],p[1]))+.005+(up*t*t*4 if t>0 else .0)+(.006 if j==1 else 0); tilt=np.array([0,0,R.uniform(-.0015,.0015)])
            for q_ in(-1,1): vv.append(p+(s+tilt)*q_); nn.append((0,0,1)); uu.append((ua+(ub-ua)*(t+.5),STRIP*.45))
        for j in range(2): e=b+j*2; ff+=[(e,e+1,e+3),(e,e+3,e+2)]
    TUF.append(("Paja",np.array(vv),np.array(nn,float),np.array(ff),np.array(uu))); WEIGHT={"Lecho":.5}
else:
    CAGE,RAY,AOD=.0012,.004,.03; H=.00085; JO=dict(Candado=(0,0,0),Arco=(-.021,0,.052),Llave=(.20,0,0))
    # ---- Candado: cuerpo de latón con chapa de acero remachada; origen en el centro del cuerpo, el arco sube ----
    f=Field((-.055,-.030,-.055),(.055,.030,.062),H)
    def bx(f,c,r,e,k=.0015,cut=False):
        c=np.asarray(c,float); r=np.asarray(r,float); w,(A,B,Q)=f.win(c-r-.012,c+r+.012); q=[np.abs(g-a)-(v-e) for g,a,v in zip((A,B,Q),c,r)]; f.put(w,np.sqrt(sum(np.maximum(a,0)**2 for a in q))+np.minimum(np.maximum(np.maximum(q[0],q[1]),q[2]),0)-e,k,cut)
    def cy(f,a,b,r,k=.001,cut=False,e=.0008):
        a=np.asarray(a,float); b=np.asarray(b,float); d=b-a; L=np.linalg.norm(d); d/=L; m=r+.01; w,(X,Y,Z)=f.win(np.minimum(a,b)-m,np.maximum(a,b)+m); X=X-a[0];Y=Y-a[1];Z=Z-a[2]; t=X*d[0]+Y*d[1]+Z*d[2]; q=np.sqrt(np.maximum(X*X+Y*Y+Z*Z-t*t,0)); u=q-(r-e); v=np.abs(t-L/2)-(L/2-e); f.put(w,np.sqrt(np.maximum(u,0)**2+np.maximum(v,0)**2)+np.minimum(np.maximum(u,v),0)-e,k,cut)
    bx(f,(0,0,0),(.041,.0165,.040),.006); [cy(f,(s*.021,0,.036),(s*.021,0,.0445),.0125) for s in(-1,1)]; [cy(f,(s*.021,0,.030),(s*.021,0,.060),.0066,cut=True) for s in(-1,1)]
    for z in(-.031,-.026,.026,.031): bx(f,(0,-.0168,z),(.036,.0011,.0010),.0004,.0004,True)
    o=f.mesh("Laton"); mat(o,BRASS,.38,.85,.0,.38,(.72,.50,.17),8.); piece("Candado",o,1300,True)
    f=Field((-.050,-.030,-.040),(.050,-.008,.040),H*.8); bx(f,(0,-.0175,0),(.030,.0028,.0215),.0016); [cy(f,(x,-.0185,z),(x,-.0218,z),.0032,.0006) for x in(-.0245,.0245) for z in(-.016,.016)]; cy(f,(0,-.018,-.003),(0,-.0225,-.003),.0095,.001); cy(f,(0,-.0170,.0005),(0,-.030,.0005),.0026,.0003,True); bx(f,(0,-.0225,-.0045),(.0011,.005,.0050),.0003,.0003,True)
    o=f.mesh("Chapa"); mat(o,STEEL,.36,.9,.30,.25,(.62,.62,.60),8.); piece("Candado",o,1100,True)
    f=Field((-.040,-.014,.020),(.040,.014,.105),H); q=np.linspace(0,np.pi,17); pts=[(-.021,0,.028)]+[(-.021*math.cos(a),0,.066+.022*math.sin(a)) for a in q]+[(.021,0,.040)]; f.path(pts,.0060,.0006); bx(f,(.0155,0,.0460),(.0018,.008,.0022),.0003,.0003,True); o=f.mesh("Arco"); mat(o,(.52,.52,.51),.24,1.,.12,.15,(0,0,0),8.); piece("Arco",o,520,True)
    # ---- Llave: anilla con su agujero, caña y paletón dentado. Tumbada a lo largo de x ----
    K=.20; f=Field((K-.075,-.030,-.010),(K+.085,.030,.010),H); a=np.linspace(0,2*np.pi,29); f.path(np.stack([K-.045+.0165*np.cos(a),.0165*np.sin(a),0*a],1),.0046,.0008,flat=.72); cy(f,(K-.029,0,0),(K-.020,0,0),.0062); cy(f,(K-.021,0,0),(K-.0185,0,0),.0074); cy(f,(K-.030,0,0),(K+.064,0,0),.0040); f.ell((K+.064,0,0),(.0040,)*3,.001); cy(f,(K+.026,0,0),(K+.0285,0,0),.0052)
    bx(f,(K+.050,-.0115,0),(.0105,.0095,.0017),.0005,.0008)
    for x,y,rx,ry in((.0435,-.0205,.0016,.0040),(.0500,-.0205,.0018,.0060),(.0565,-.0205,.0014,.0033)): bx(f,(K+x,y,0),(rx,ry,.004),.0002,.0002,True)
    o=f.mesh("Llave"); mat(o,(.33,.285,.21),.42,.85,.30,.30,(.60,.54,.42),8.); piece("Llave",o,1500,True)
say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
if LOOK:
    sc.render.engine="CYCLES"; sc.cycles.samples=40; sc.cycles.use_denoising=True
    try: P_=bpy.context.preferences.addons["cycles"].preferences; P_.compute_device_type="OPTIX"; P_.get_devices(); sc.cycles.device="GPU"
    except Exception as e: say(e)
    for part,v,n,f_,U in TUF:
        me=bpy.data.meshes.new("tiras"); me.from_pydata(v.tolist(),[],f_.tolist()); o=bpy.data.objects.new("tiras",me); bpy.context.collection.objects.link(o); a=me.color_attributes.new("T","FLOAT_COLOR","POINT"); k=np.clip((U[:,0]*4).astype(int),0,3); t=(U[:,0]*4)%1; A=np.array([x[0] for x in RAMP])[k]; B=np.array([x[1] for x in RAMP])[k]; a.data.foreach_set("color",np.c_[A+(B-A)*t[:,None],np.ones(len(v))].astype(np.float32).ravel()); m=bpy.data.materials.new("t"); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=="BSDF_PRINCIPLED"); c=m.node_tree.nodes.new("ShaderNodeVertexColor"); c.layer_name="T"; m.node_tree.links.new(c.outputs[0],b.inputs["Base Color"]); b.inputs["Roughness"].default_value=.9; me.materials.append(m)
    def plane(loc,rot,c,s_=12):
        bpy.ops.mesh.primitive_plane_add(size=s_,location=loc,rotation=rot); g=bpy.data.materials.new("s"); g.use_nodes=True; b=next(x for x in g.node_tree.nodes if x.type=="BSDF_PRINCIPLED"); b.inputs["Base Color"].default_value=(*c,1); b.inputs["Roughness"].default_value=.8; bpy.context.object.data.materials.append(g)
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; bg=next((x for x in w.node_tree.nodes if x.type=="BACKGROUND"),None) or w.node_tree.nodes.new("ShaderNodeBackground"); wo=next((x for x in w.node_tree.nodes if x.type=="OUTPUT_WORLD"),None) or w.node_tree.nodes.new("ShaderNodeOutputWorld"); w.node_tree.links.new(bg.outputs[0],wo.inputs[0])
    cam=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co); sc.camera=co
    def lamp(at,to,e,s,c=(1,1,1)): d=bpy.data.lights.new("l","AREA"); d.energy=e; d.size=s; d.color=c; o=bpy.data.objects.new("l",d); o.location=at; o.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    if NAME=="Celda":
        plane((0,0,0),(0,0,0),(.105,.10,.09)); plane((0,S+.0,0),(math.pi/2,0,0),(.17,.18,.165)); plane((S,0,0),(0,math.pi/2,0),(.17,.18,.165)); bg.inputs[0].default_value=(.30,.36,.40,1); bg.inputs[1].default_value=.22
        with bpy.data.libraries.load(HERE_+"/salida/Cuidador_vista.blend") as (a,b): b.objects=[n for n in a.objects]
        BODY=Matrix.Translation((3.55,3.55,0))@Matrix.Rotation(math.radians(-45),4,"Z")
        for o in b.objects: bpy.context.collection.objects.link(o); o.matrix_world=BODY@o.matrix_world
        with bpy.data.libraries.load(HERE_+"/salida/Candado_vista.blend") as (a,b): b.objects=[n for n in a.objects if not n.startswith("Llave")]
        for o in b.objects: bpy.context.collection.objects.link(o); o.matrix_world=Matrix.Translation((DX0+DW-.012,-.052,.975))@o.matrix_world
        bpy.ops.mesh.primitive_cube_add(size=1,location=(3.80,3.80,.13)); c=bpy.context.object; c.scale=(.085,.11,.006); c.rotation_euler=(.35,.2,.7); g=bpy.data.materials.new("cred"); g.use_nodes=True; next(x for x in g.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(.08,.3,.62,1); c.data.materials.append(g)
        lamp((1.2,-2.6,2.8),(2.5,2,.5),150,.5); lamp((2.6,2.0,2.7),(3,3,0),26,.4,(1,.86,.68)); sc.render.resolution_x,sc.render.resolution_y=1000,1000
        VIEWS=(("fuera",(.9,-3.2,1.65),(2.35,1.8,.95),28),("dentro",(1.9,1.0,1.65),(3.4,3.35,.35),30),("puerta",(2.9,-1.35,1.45),(2.85,0,1.0),35),("credencial",(3.62,2.55,1.65),(3.76,3.72,.15),35))
    else:
        for n in("Laton","Chapa","Arco"): bpy.data.objects[n].matrix_world=Matrix.Translation((0,.02,.0425))@Matrix.Rotation(math.radians(12),4,"Z")
        bpy.data.objects["Llave"].matrix_world=Matrix.Translation((.06,-.085,.0052))@Matrix.Rotation(math.radians(28),4,"Z")@Matrix.Translation((-K,0,0))
        plane((0,0,0),(0,0,0),(.055,.05,.045),2); bg.inputs[0].default_value=(.5,.55,.6,1); bg.inputs[1].default_value=.55; lamp((-.25,-.35,.45),(0,0,.03),6,.12); lamp((.4,.1,.35),(0,0,.03),3,.25,(1,.85,.7)); sc.render.resolution_x,sc.render.resolution_y=1000,1000; cam.clip_start=.01
        VIEWS=(("candado",(-.08,-.34,.17),(.018,-.018,.030),50),)
    for name,at,to,l in VIEWS: cam.lens=l; co.location=at; co.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/Celda/{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas")
    if NAME=="Candado":
        os.makedirs(HERE_+"/salida",exist_ok=True); k={bpy.data.objects[n] for n in("Laton","Chapa","Arco","Llave")}
        for o in k: o.matrix_world=Matrix()
        bpy.data.libraries.write(HERE_+"/salida/Candado_vista.blend",k)
    sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
