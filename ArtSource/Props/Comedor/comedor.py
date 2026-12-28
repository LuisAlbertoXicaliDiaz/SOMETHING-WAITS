"""El comedor del Bioterio: tolva con mirilla, sinfín, comedero, bocinas, rotativo y palanca; y la caída del pienso, simulada con física.
Antes: python rotulos.py.   blender -b --python comedor.py -- Comedor [mirar] <carpeta de este archivo>
Metros; frente = -y, z arriba (Unity: -z e y); el origen, en el suelo bajo la tolva. Reutiliza las piezas y el metal viejo de la celda.
Partes: Cuerpo, Mirilla (cristal), Luces (rotativo y piloto), Palanca (gira en su eje) y Pienso (lo que hay siempre: tras la mirilla y en el fondo).
Salen salida/Comedor.bin, las texturas de Art/Models/Comedor y Data/World/ComederoCaida.bytes: cada croqueta que cae, fotograma a fotograma."""
import sys,os,math,time,struct; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,bmesh,numpy as np
from mathutils import Vector,Matrix,Euler
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; NAME="Comedor"; LOOK="mirar" in A_; SIZE=2048; T0=time.time(); say=lambda *a: print("[COMEDOR %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); PIECES=[]; TUF=[]; STRIP=.02; WEIGHT={"Tolva":1.5,"Mirilla":.05,"Rotativo":.1,"Piloto":.1,"Motor":.7,"Conducto":.6}; CAGE,RAY,AOD=.003,.010,.30; R=np.random.default_rng(7)
RAMP=[((.085,.036,.012),(.27,.125,.045)),((.055,.022,.008),(.18,.075,.028)),((.115,.055,.020),(.34,.18,.072)),((.070,.030,.011),(.225,.10,.036))]
src=open(HERE_+"/../Celda/celda.py",encoding="utf8").read(); exec(src[src.index("def V(o)"):src.index("IRON=")])
PAINT=(.33,.36,.27); DARK=(.045,.05,.05); GALV=(.30,.31,.30); STEEL=(.50,.50,.49); RED=(.36,.035,.025); YEL=(.62,.38,.05); BLK=(.02,.02,.02)
def sheet(k,rings,close=False):
    """Chapa: anillos rectangulares (cx,cy,hx,hy,z) unidos."""
    L=[[k.bm.verts.new((cx+a*hx,cy+b*hy,z)) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))] for cx,cy,hx,hy,z in rings]
    for a,b in zip(L[:-1],L[1:]):
        for i in range(4): k.bm.faces.new((a[i],a[(i+1)%4],b[(i+1)%4],b[i]))
    if close: k.bm.faces.new(L[0][::-1]); k.bm.faces.new(L[-1])
def solid(o,t,bev=.004):
    m=o.modifiers.new("s","SOLIDIFY"); m.thickness=t; m.offset=0; b=o.modifiers.new("b","BEVEL"); b.width=bev; b.segments=2; b.limit_method="ANGLE"; return o
def lathe(k,o,axis,prof,n=28):
    M=Matrix.Translation(o)@Vector(axis).to_track_quat("Z","Y").to_matrix().to_4x4(); L=[[k.bm.verts.new(M@Vector((r*math.cos(2*math.pi*i/n),r*math.sin(2*math.pi*i/n),z))) for i in range(n)] for r,z in prof]
    for a,b in zip(L[:-1],L[1:]):
        for i in range(n): k.bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i]))
def smooth(o,ang=35): 
    o.data.polygons.foreach_set("use_smooth",np.ones(len(o.data.polygons),bool)); o.data.set_sharp_from_angle(angle=math.radians(ang)); return o
def done(k,name,m,**kw): o=k.done(name); m(o); return smooth(o)
old=lambda c,r=.55,me=.2,ru=.5,di=.35,worn=(.30,.29,.27),low=.0: (lambda o: mat(o,c,r,me,ru,di,worn,1.,low))
IMG=bpy.data.images.load(HERE_+"/rotulos.png")
def paint(o,x0,x1,z0,z1,u0,u1,v0,v1,ymax):
    """Pintura de plantilla: la lámina rotulos.png proyectada de frente, bajo la mugre pero gastada."""
    t=o.data.materials[0].node_tree; N=t.nodes; L=t.links.new; tono=N["TONO"]; was=tono.inputs[1].links[0].from_socket; co=N.new("ShaderNodeTexCoord").outputs["Object"]; s_=N.new("ShaderNodeSeparateXYZ"); L(co,s_.inputs[0])
    def rng(q,a,b,c,d): x=N.new("ShaderNodeMapRange"); x.clamp=False; [setattr(x.inputs[i+1],"default_value",w) for i,w in enumerate((a,b,c,d))]; L(q,x.inputs[0]); return x.outputs[0]
    def op(k,a,b): 
        x=N.new("ShaderNodeMath"); x.operation=k
        for i,q in enumerate((a,b)): L(q,x.inputs[i]) if hasattr(q,"node") else setattr(x.inputs[i],"default_value",q)
        return x.outputs[0]
    c=N.new("ShaderNodeCombineXYZ"); L(rng(s_.outputs[0],x0,x1,u0,u1),c.inputs[0]); L(rng(s_.outputs[2],z0,z1,v0,v1),c.inputs[1]); im=N.new("ShaderNodeTexImage"); im.image=IMG; im.extension="CLIP"; L(c.outputs[0],im.inputs[0])
    z=N.new("ShaderNodeTexNoise"); z.inputs["Scale"].default_value=16; z.inputs["Detail"].default_value=8; L(co,z.inputs["Vector"]); f=op("MULTIPLY",im.outputs["Alpha"],op("LESS_THAN",s_.outputs[1],ymax))
    for q,a,b in((0,x0,x1),(2,z0,z1)): f=op("MULTIPLY",f,op("MULTIPLY",op("GREATER_THAN",s_.outputs[q],a),op("LESS_THAN",s_.outputs[q],b)))
    f=op("MULTIPLY",f,op("GREATER_THAN",rng(z.outputs[0],.36,.44,0,1),.5)); x=N.new("ShaderNodeMixRGB"); L(f,x.inputs[0]); L(was,x.inputs[1]); L(im.outputs[0],x.inputs[2]); L(x.outputs[0],tono.inputs[1])
# ---- Bastidor: cuatro patas de tubo, travesaños y pletinas atornilladas ----
k=Low(); LX,LF,LB=.40,-.14,.30
for x in(-LX,LX):
    for y in(LF,LB):
        k.box((x,y,.80),(.024,.024,.80),.004); k.box((x,y,.006),(.062,.062,.006),.002); [k.tube((x+a*.044,y+b*.044,.010),(x+a*.044,y+b*.044,.024),.009,6) for a in(-1,1) for b in(-1,1)]
    k.box((x,(LF+LB)/2,.34),(.018,(LB-LF)/2,.018),.003); k.tube((x,LF,.40),(x,LB,1.10),.010,8)
k.box((0,LB,.34),(LX,.018,.018),.003); k.tube((-LX,LB,.40),(LX,LB,1.25),.010,8); k.tube((LX,LB,.40),(-LX,LB,1.25),.010,8)
for y in(LF,LB): k.box((0,y,1.585),(LX+.024,.024,.024),.003)
for x in(-LX,LX): k.box((x,(LF+LB)/2,1.585),(.024,(LB-LF)/2,.024),.003)
done(k,"Bastidor",old(DARK,.6,.4,.55,.35,(.16,.15,.14),.5))
# ---- Tolva de chapa pintada con mirilla ----
CY=.08; HX,HY=.44,.36; k=Low(); sheet(k,[(0,CY,.085,.085,1.27),(0,CY,.10,.10,1.31),(0,CY,HX,HY,1.72),(0,CY,HX,HY,2.30)]); o=k.done("Tolva")
W0,W1,WZ0,WZ1=-.25,.25,1.80,2.16                                                              # hueco de la mirilla en el frente
bm=bmesh.new(); bm.from_mesh(o.data)
for co,no in(((W0,0,0),(1,0,0)),((W1,0,0),(1,0,0)),((0,0,WZ0),(0,0,1)),((0,0,WZ1),(0,0,1))): bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=co,plane_no=no)
bmesh.ops.delete(bm,geom=[f for f in bm.faces if abs(f.calc_center_median().y-(CY-HY))<.002 and W0<f.calc_center_median().x<W1 and WZ0<f.calc_center_median().z<WZ1],context="FACES"); bm.to_mesh(o.data); bm.free()
mat(o,PAINT,.45,.05,.62,.42,(.22,.20,.17),1.); solid(o,.006,.003); smooth(o)
k=Low(); FY=CY-HY-.008
for a,b in(((0,FY,WZ0-.018),(.29,.008,.020)),((0,FY,WZ1+.018),(.29,.008,.020)),((W0-.018,FY,(WZ0+WZ1)/2),(.020,.008,.18)),((W1+.018,FY,(WZ0+WZ1)/2),(.020,.008,.18))): k.box(a,b,.002)
for x in(-.268,0,.268):
    for z in(WZ0-.018,WZ1+.018): k.tube((x,FY-.007,z),(x,FY-.014,z),.008,6)
for z in(1.725,2.285): k.box((0,CY,z),(HX+.012,HY+.012,.014),.004)                             # aros de refuerzo
for x in(-.33,-.15,.15,.33):
    k.tube((x,FY-.006,2.285),(x,FY-.018,2.285),.009,6); k.tube((x,FY-.006,1.725),(x,FY-.018,1.725),.009,6)
done(k,"Marcos",old(STEEL,.42,.85,.40,.35,(.62,.62,.60)))
k=Low(); k.box((0,CY-HY+.006,(WZ0+WZ1)/2),(.25,.0025,.18),0); done(k,"Mirilla",old(STEEL,.1,0,0,0,(0,0,0)))
# Tapa abombada y conducto al techo
k=Low(); sheet(k,[(0,CY,HX+.02,HY+.02,2.295),(0,CY,HX+.02,HY+.02,2.325),(0,CY,.20,.17,2.43)],True); o=k.done("Tapa"); mat(o,PAINT,.45,.05,.70,.5,(.22,.20,.17),1.); smooth(o)
k=Low(); k.tube((0,CY,2.42),(0,CY,3.2),.125,24); [k.tube((0,CY,z),(0,CY,z+.03),.142,24) for z in(2.43,2.72)]; done(k,"Conducto",old(GALV,.5,.8,.35,.4,(.5,.5,.48)))
# ---- Sinfín: motor detrás, tubo hacia delante y boca abierta hacia el comedero ----
SY=-.44; k=Low(); k.box((0,CY,1.20),(.105,.105,.075),.008); k.tube((0,CY-.02,1.20),(0,SY-.02,1.20),.082,28); [k.tube((0,y,1.20),(0,y-.018,1.20),.104,28) for y in(CY-.105,-.20,SY+.105)]
[k.tube((.092*math.cos(a),CY-.135+q,1.20+.092*math.sin(a)),(.092*math.cos(a),CY-.120+q,1.20+.092*math.sin(a)),.008,6) for q in(0,) for a in np.linspace(0,6.283,8,endpoint=False)]
lathe(k,(0,SY-.02,1.20),(0,-1,0),[(.082,0),(.080,.012),(.060,.030),(0.001,.034)]); done(k,"Sinfin",old(STEEL,.40,.85,.35,.35,(.62,.62,.60)))
k=Low(); lathe(k,(0,SY,1.16),(0,0,-1),[(.080,0),(.080,.10),(.083,.13),(.120,.21),(.124,.215)]); o=k.done("Boca"); mat(o,STEEL,.38,.85,.35,.40,(.62,.62,.60),1.); solid(o,.004,.001); smooth(o)
k=Low(); k.tube((0,CY+.10,1.20),(0,CY+.36,1.20),.092,28); [k.box((.094*math.cos(a),CY+.24,1.20+.094*math.sin(a)),(.004,.10,.010),0,Euler((0,-a,0)).to_matrix()) for a in np.linspace(0,6.283,18,endpoint=False)]; k.box((0,CY+.24,1.31),(.05,.06,.03),.006); k.path([(0,CY+.24,1.33),(.10,CY+.24,1.40),(.36,CY+.16,1.42),(.40,.05,1.40),(.46,-.10,1.36)],.012); done(k,"Motor",old(DARK,.5,.5,.35,.35,(.2,.2,.2)))
# ---- Comedero grande de chapa, labio doblado ----
TY=-.47; k=Low(); sheet(k,[(0,TY,.36,.17,.115),(0,TY,.37,.18,.12),(0,TY,.47,.29,.41),(0,TY,.50,.32,.41),(0,TY,.50,.32,.385)]); bm=k.bm; bm.verts.ensure_lookup_table(); bm.faces.new([bm.verts[i] for i in(3,2,1,0)]); o=k.done("Comedero"); mat(o,GALV,.42,.85,.50,.55,(.62,.62,.60),1.); solid(o,.006,.003); smooth(o)
k=Low()
for x in(-.36,.36):
    for y in(TY-.15,TY+.15): k.tube((x,y,0),(x*.96,y,.16),.018,10); k.tube((x,y,0),(x,y,.012),.034,12)
k.box((0,TY,.125),(.36,.02,.014),.003); [k.path([(s*.505,TY-.10,.36),(s*.55,TY-.09,.36),(s*.55,TY+.09,.36),(s*.505,TY+.10,.36)],.010) for s in(-1,1)]; done(k,"PatasComedero",old(DARK,.6,.4,.6,.35,(.16,.15,.14),.3))
# ---- Caja de mandos con palanca, a la derecha ----
BX=.47; k=Low(); k.box((BX,LF-.075,1.20),(.085,.055,.17),.010); o=k.done("Mando"); mat(o,YEL,.45,.1,.45,.40,(.25,.22,.18),1.); smooth(o)
k=Low(); k.box((BX+.0,LF-.134,1.115),(.022,.004,.070),.002); k.tube((BX,LF-.13,1.075),(BX,LF-.150,1.075),.030,16); done(k,"Chapas",old(DARK,.45,.6,.2,.2,(.3,.3,.3)))
k=Low(); k.path([(BX,LF-.150,1.075),(BX,LF-.185,1.10),(BX,LF-.235,1.245)],.011,10); done(k,"Palanca",old(STEEL,.35,.9,.2,.3,(.7,.7,.7)))
k=Low(); lathe(k,(BX,LF-.232,1.235),(0,-.32,.95),[(.001,0),(.020,.003),(.024,.03),(.022,.085),(.026,.105),(.018,.125),(.001,.128)],16); done(k,"Puno",old(RED,.4,0,.1,.35,(.5,.12,.08)))
k=Low(); k.tube((BX+.052,LF-.130,1.255),(BX+.052,LF-.143,1.255),.014,16); done(k,"Piloto",old(YEL,.4,0,0,0,(0,0,0)))
# ---- Dos bocinas y rotativo ----
for s in(-1,1):
    a=Vector((s*.50,-.86,-.10)).normalized(); b=Vector((s*(HX+.055),-.16,2.10)); k=Low(); lathe(k,b,a,[(.001,-.02),(.052,-.02),(.055,.06),(.036,.075),(.040,.12),(.062,.19),(.105,.25),(.165,.285),(.172,.283),(.160,.275),(.100,.235),(.055,.18),(.028,.12),(.001,.115)],36); o=k.done("Bocina"); mat(o,RED,.38,.1,.35,.40,(.40,.30,.26),1.); smooth(o,50)
    k=Low(); k.box((s*(HX+.020),-.13,2.10),(.022,.05,.035),.003); k.path([tuple(b-a*.02),tuple(b-a*.05+Vector((0,.05,-.05))),(s*(HX+.01),.10,1.95),(s*(HX+.01),.12,1.76)],.007); done(k,"Soporte",old(DARK,.5,.5,.4,.3,(.2,.2,.2)))
k=Low(); k.tube((0,-.20,2.32),(0,-.20,2.365),.075,24); done(k,"BaseRotativo",old(DARK,.5,.5,.3,.3,(.2,.2,.2)))
k=Low(); lathe(k,(0,-.20,2.365),(0,0,1),[(.062,0),(.062,.07),(.050,.10),(.025,.115),(.001,.118)],24); done(k,"Rotativo",old(YEL,.4,0,0,0,(0,0,0)))
paint(bpy.data.objects["Tolva"],-HX,HX,1.31,2.30,0,1,.25,1,CY-.06); [paint(bpy.data.objects["Mando"],BX-.085,BX+.085,1.03,1.37,0,.25,0,.25,LF-.10)]
JO=dict(Cuerpo=(0,0,0),Mirilla=(0,0,0),Luces=(0,0,0),Palanca=(BX,LF-.150,1.075),Pienso=(0,0,0)); PART={"Mirilla":"Mirilla","Rotativo":"Luces","Piloto":"Luces","Palanca":"Palanca","Puno":"Palanca"}
dg0=bpy.context.evaluated_depsgraph_get()
for o in [o for o in bpy.data.objects if o.type=="MESH"]:
    if o.modifiers: me=bpy.data.meshes.new_from_object(o.evaluated_get(dg0)); o.modifiers.clear(); o.data=me
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free(); piece(PART.get(o.name.split(".")[0],"Cuerpo"),o)
# ---- Croquetas ligeras: tres formas ----
def shape(i,n=6):
    vv=[]
    for z,q in((1,.62),(0,1),(-1,.62)):
        for k in range(n): a=2*math.pi*(k+.5*(z!=0))/n; w=1+(.16*math.cos(3*a) if i==0 else .20*math.cos(2*a) if i==1 else 0); vv.append((.0185*w*q*math.cos(a),.0185*w*q*math.sin(a),z*.0085))
    ff=[(0,k,k+1) for k in range(1,n-1)]+[(2*n,2*n+k+1,2*n+k) for k in range(1,n-1)]
    for r in(0,n):
        for k in range(n): a,b,c,d=r+k,r+(k+1)%n,r+n+k,r+n+(k+1)%n; ff+=([(a,c,d),(a,d,b)] if r==0 else [(a,c,d),(a,d,b)])
    v=np.array(vv); f=np.array(ff); nn=v/np.array([.0185,.0185,.0085])**1.6; nn/=np.linalg.norm(nn,axis=1)[:,None]; bad=np.einsum("ij,ij->i",np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]),nn[f].sum(1))<0; f[bad]=f[bad][:,[0,2,1]]; return v,nn,f,np.array([.85]*n+[.55]*n+[.2]*n)
SH=[shape(i) for i in range(3)]
def still(M,tone=None):
    """Croquetas quietas, a la parte Pienso."""
    for m in M:
        v,n,f,t=SH[int(R.integers(0,3))]; a=np.array(m); k=int(R.integers(0,4)); s_=np.linalg.norm(a[:3,0]); w=n@(a[:3,:3].T/s_); TUF.append(("Pienso",v@a[:3,:3].T+a[:3,3],w,f,np.c_[(k+np.clip(t*(.75+.25*w[:,2]),.04,.96))/4,np.full(len(v),STRIP*.45)]))
top=lambda x: 2.06+.05*math.sin(x*9)-.10*(x+.25)
for row,z in enumerate(np.arange(1.775,2.14,.027)):
    for x in np.arange(-.27,.28,.034): 
        x=x+(row%2)*.017+R.normal(0,.003)
        if z<top(x)+R.normal(0,.008): still([Matrix.Translation((x,CY-HY+.034+R.uniform(0,.014),z))@Euler(R.uniform(0,6.28,3)).to_matrix().to_4x4()@Matrix.Scale(1.12,4)])
k=Low(); k.box((0,CY-HY+.10,1.88),(.31,.045,.155),0); o=k.done("Fondo"); mat(o,(.05,.022,.010),.95,0,0,.4); piece("Pienso",o)
# ---- La física: primero asienta el fondo; luego caen las demás, ya con velocidad al salir del sinfín ----
CACHE=HERE_+"/salida/caida.npz"; FPS=30; SEC=6.2; N0,N1=210,430; os.makedirs(HERE_+"/salida",exist_ok=True)
if not os.path.exists(CACHE):
    sh=[]
    for i in range(3): v,n,f,t=SH[i]; me=bpy.data.meshes.new(f"forma{i}"); me.from_pydata(v.tolist(),[],f.tolist()); sh.append(me)
    sim=[]; col=None
    def world(end):
        global col
        sc.render.fps=FPS; bpy.ops.rigidbody.world_add(); w=sc.rigidbody_world; w.substeps_per_frame=10; w.solver_iterations=16; col=bpy.data.collections.new("RB"); w.collection=col; w.point_cache.frame_start=1; w.point_cache.frame_end=end; sc.frame_start=1; sc.frame_end=end
    def rigid(o,kind,shp,**kw): col.objects.link(o); b_=o.rigid_body; b_.type=kind; b_.collision_shape=shp; b_.use_margin=True; b_.collision_margin=.0005; [setattr(b_,a,c) for a,c in kw.items()]
    def wall(c,h,rot=(0,0,0)): bpy.ops.mesh.primitive_cube_add(size=2,location=c,rotation=rot); o=bpy.context.object; o.scale=h; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); rigid(o,"PASSIVE","BOX",friction=.85,restitution=.05); sim.append(o)
    def walls():
        wall((0,TY,.215),(.45,.27,.02)); a=math.atan2(.11,.29); [wall((s*(.42+.021),TY,.265),(.02,.34,.17),(0,s*a,0)) for s in(-1,1)]; [wall((0,TY+s*(.235+.021),.265),(.52,.02,.17),(-s*a,0,0)) for s in(-1,1)]; wall((0,0,-.02),(3,3,.02))
    def one(p): o=bpy.data.objects.new("k",sh[int(R.integers(0,3))]); o["forma"]=int(o.data.name[5]); o.location=p; o.rotation_euler=R.uniform(0,6.28,3); s=R.uniform(.92,1.18); o.scale=(s,)*3; bpy.context.collection.objects.link(o); sim.append(o); return o
    world(70); walls(); base=[one((R.uniform(-.33,.33),TY+R.uniform(-.15,.15),.27+i*.0022)) for i in range(N0)]
    for o in base: rigid(o,"ACTIVE","CONVEX_HULL",friction=.75,restitution=.05,mass=.01)
    for f in range(1,71): sc.frame_set(f)
    B=np.array([o.matrix_world for o in base]); say("fondo asentado"); sc.frame_set(1); bpy.ops.rigidbody.world_remove(); END=int(FPS*SEC); world(END); walls()
    for o,m in zip(base,B): o.matrix_world=Matrix(m.tolist()); rigid(o,"PASSIVE","CONVEX_HULL",friction=.8,restitution=.05)
    fall=[]; T1=4.7
    for i in range(N1):
        t=int(FPS*.35)+int(i*FPS*T1/N1); q=R.uniform(0,6.283); e=math.sqrt(R.uniform(0,1))*.058; o=one((0,3,-5)); x,y=e*math.cos(q),SY+e*math.sin(q); off=R.uniform(0,.03); rigid(o,"ACTIVE","CONVEX_HULL",friction=.75,restitution=.14,mass=.01); fall.append(o)
        o.keyframe_insert("location",frame=1)
        for g in range(5): o.location=(x,y,1.225-off-.05*g); o.keyframe_insert("location",frame=t-4+g)
        ac=o.animation_data.action; cb=ac.layers[0].strips[0].channelbags[0]
        for fc in cb.fcurves:
            for p in fc.keyframe_points: p.interpolation="CONSTANT" if p.co[0]<2 else "LINEAR"
        o.rigid_body.kinematic=True; o.rigid_body.keyframe_insert("kinematic",frame=1); o.rigid_body.kinematic=False; o.rigid_body.keyframe_insert("kinematic",frame=t)
    W=[]
    for f in range(1,END+1): sc.frame_set(f); W.append([np.array(o.matrix_world) for o in fall])
    np.savez(CACHE,W=np.array(W,np.float32),B=B,forma=[o["forma"] for o in fall],sale=[int(FPS*.35)+int(i*FPS*T1/N1)-4 for i in range(N1)]); bpy.ops.rigidbody.world_remove()
    for o in sim: bpy.data.objects.remove(o)
    say("caída simulada")
Z=np.load(CACHE); W,B=Z["W"],Z["B"]; still([Matrix(m.tolist()) for m in B]); P=W[-1][:,:3,3]; IN=(abs(P[:,0])<.50)&(abs(P[:,1]-TY)<.33)&(P[:,2]>.1); KEEP=(abs(P[:,0])<1.3)&(P[:,2]>-.01)&(P[:,2]<.6); say("caen",len(P),"en el comedero",int(IN.sum()),"en el suelo",int((KEEP&~IN).sum()),"perdidas",int((~KEEP).sum()),"alto",P[KEEP][:,2].max().round(3))
# ---- Datos de la caída, en ejes de Unity: formas y, por croqueta, su vuelo hasta que se queda quieta ----
sw=lambda a: np.asarray(a)[...,[0,2,1]]
with open(HERE_+"/../../../Assets/_Project/Data/World/ComederoCaida.bytes","wb") as fo:
    ids=np.nonzero(KEEP)[0]; fo.write(struct.pack("<iif",3,len(ids),FPS))
    for v,n,f,t in SH: fo.write(struct.pack("<ii",len(v),len(f))); [fo.write(np.asarray(a,d).tobytes()) for a,d in((sw(v),"<f4"),(sw(n),"<f4"),(t,"<f4"),(f[:,[0,2,1]],"<i4"))]
    for i in ids:
        M=W[:,i]; s_=float(np.linalg.norm(M[-1][:3,0])); a=max(0,int(Z["sale"][i])); d=np.linalg.norm(M[:,:3,3]-M[-1][:3,3],axis=1); mv=np.nonzero(d>.0012)[0]; e=min(len(M)-1,(mv.max()+1) if len(mv) else a); a=min(a,e); q=[Matrix(m[:3,:3].tolist()).to_quaternion() for m in M[a:e+1]]
        fo.write(struct.pack("<BBfii",int(Z["forma"][i]),int(R.integers(0,4)),s_,a,e-a+1)); p=sw(M[a:e+1,:3,3]); fo.write(np.round(np.clip(np.c_[p/3.2,[(-k.x,-k.z,-k.y,k.w) for k in q]],-1,1)*32767).astype("<i2").tobytes())
say("caída exportada",os.path.getsize(HERE_+"/../../../Assets/_Project/Data/World/ComederoCaida.bytes")//1024,"KB"); say("piezas",len(PIECES),sum(len(o.data.polygons) for _,o,_ in PIECES),"tiras",sum(len(x[3]) for x in TUF))
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
bpy.ops.wm.save_as_mainfile(filepath=HERE_+"/salida/Comedor.blend")
