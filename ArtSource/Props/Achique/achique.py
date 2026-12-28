"""Las bombas de achique del Sótano: la bomba (voluta, motor, válvula de compuerta con volante y manómetro) y su cuadro de mandos con la tapa atornillada.
Antes: python rotulos.py.   blender -b --python achique.py -- Achique [mirar] <carpeta de este archivo>
Metros; frente = -y, z arriba (Unity: -z e y). Partes: Bomba, Panel, Ambar y Rojo (pilotos) y Tapa. El cuadro y la tapa se modelan aparte (x = 3 y 6) para que no se
hagan sombra al hornear; su origen sale en su sitio. Reutiliza el metal viejo de la celda y las piezas del comedor. Con «mirar», solo una imagen."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,bmesh,numpy as np
from mathutils import Vector,Matrix,Euler
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; NAME="Achique"; LOOK="mirar" in A_; SIZE=2048; T0=time.time(); say=lambda *a: print("[ACHIQUE %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); PIECES=[]; TUF=[]; STRIP=.004; WEIGHT={"Bancada":.55,"Ambar":.1,"Rojo":.1,"Caja":.8,"Dial":1.6,"Volante":1.3,"Placa":1.4,"Chapa":1.6}; CAGE,RAY,AOD=.003,.010,.30; R=np.random.default_rng(9)
RAMP=[((.05,.05,.05),(.2,.2,.2))]*4
src=open(HERE_+"/../Celda/celda.py",encoding="utf8").read(); exec(src[src.index("def V(o)"):src.index("IRON=")])
src=open(HERE_+"/../Comedor/comedor.py",encoding="utf8").read(); exec(src[src.index("PAINT="):src.index("# ---- Bastidor")])
TEAL=(.055,.17,.165); CONC=(.23,.22,.20)
def sweep(k,p,r,n=18):
    """Tubo continuo por una curva en un plano x constante."""
    p=[Vector(q) for q in p]; X=Vector((1,0,0)); L=[]
    for i,q in enumerate(p):
        t=(p[min(i+1,len(p)-1)]-p[max(i-1,0)]).normalized(); y=t.cross(X); L.append([k.bm.verts.new(q+r*(math.cos(a)*X+math.sin(a)*y)) for a in np.linspace(0,2*math.pi,n,endpoint=False)])
    for a,b in zip(L[:-1],L[1:]):
        for i in range(n): k.bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i]))
def bend(x,c,r,a0,a1,n=7): return [(x,c[0]+r*math.cos(math.radians(a)),c[1]+r*math.sin(math.radians(a))) for a in np.linspace(a0,a1,n)]
def flange(k,o,axis,r,t=.022,bolts=8,n=24):
    """Dos bridas enfrentadas con sus tornillos."""
    o=Vector(o); q=Vector(axis).normalized(); u=q.orthogonal().normalized(); w=q.cross(u)
    for s in(-1,1): k.tube(o+q*s*.003,o+q*s*(t+.003),r,n)
    for i in range(bolts):
        a=2*math.pi*(i+.5)/bolts; c=o+(u*math.cos(a)+w*math.sin(a))*r*.84; k.tube(c-q*(t+.018),c+q*(t+.018),.011,6)
def wheel(k,o,r,wire,spokes=5):
    """Volante mirando al frente: aro, radios curvados hacia dentro y cubo."""
    o=Vector(o); n,m=36,8; L=[]
    for i in range(n):
        a=2*math.pi*i/n; e=Vector((math.cos(a),0,math.sin(a))); L.append([k.bm.verts.new(o+e*(r+wire*math.cos(b))+Vector((0,wire*math.sin(b),0))) for b in np.linspace(0,2*math.pi,m,endpoint=False)])
    for i in range(n):
        for j in range(m): k.bm.faces.new((L[i][j],L[(i+1)%n][j],L[(i+1)%n][(j+1)%m],L[i][(j+1)%m]))
    for i in range(spokes):
        a=2*math.pi*i/spokes+.3; e=Vector((math.cos(a),0,math.sin(a))); k.path([o+e*.02+Vector((0,.03,0)),o+e*r*.5+Vector((0,.022,0)),o+e*r],wire*.62,6)
    k.tube(o+Vector((0,.055,0)),o+Vector((0,-.012,0)),r*.17,14); k.tube(o+Vector((0,-.01,0)),o+Vector((0,-.034,0)),r*.085,6)
def gauge(x,y,z,r):
    """Manómetro de frente; la esfera va pintada."""
    k=Low(); k.tube((x,y,z),(x,y-.05,z),r,24); lathe(k,(x,y-.05,z),(0,-1,0),[(r,0),(r*1.06,.004),(r*1.06,.014),(r*.90,.016),(r*.88,.006)],24); done(k,"Caratula",old(STEEL,.35,.9,.3,.3,(.6,.6,.6)))
    k=Low(); k.tube((x,y-.052,z),(x,y-.057,z),r*.89,24); done(k,"Dial",old((.62,.58,.47),.45,0,.05,.25,(0,0,0))); d=[o for o in bpy.data.objects if o.name.startswith("Dial")][-1]; s=r*.90; paint(d,x-s,x+s,z-s,z+s,0,.5,0,.5,y-.0545)
# ======== La bomba ========
CZ=.86
k=Low(); k.box((0,0,.13),(.72,.88,.13),.018); done(k,"Bancada",old(CONC,.92,0,.12,.65,(.34,.33,.30),.4))
k=Low()
for x in(-.30,.30): k.box((x,.06,.285),(.045,.76,.028),.004); [k.tube((x,y,.31),(x,y,.345),.018,6) for y in(-.62,-.10,.30,.74)]
for y in(-.62,.74): k.box((0,y,.285),(.30,.045,.024),.004)
done(k,"Perfiles",old(DARK,.6,.4,.6,.4,(.16,.15,.14)))
# Voluta: caracol que se abre hasta la descarga, a la derecha y hacia arriba
k=Low(); n=40; VY=-.36; RX=.27; prof=[(-.150,.70),(-.135,.86),(-.085,.97),(0,1.0),(.085,.97),(.135,.86),(.150,.70)]; L=[]
for y,q in prof: L.append([k.bm.verts.new(((.30+.115*i/(n-1))*q*math.cos(2*math.pi*i/(n-1)*.985+.12),VY+y,CZ+(.30+.115*i/(n-1))*q*math.sin(2*math.pi*i/(n-1)*.985+.12))) for i in range(n)])
for a,b in zip(L[:-1],L[1:]):
    for i in range(n): k.bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i]))
k.bm.faces.new(L[0][::-1]); k.bm.faces.new(L[-1])
k.tube((RX,VY,CZ-.02),(RX,VY,CZ+.40),.115,22,.105); k.box((-.02,VY,.42),(.20,.10,.13),.012)
done(k,"Voluta",old(TEAL,.48,.1,.60,.45,(.30,.28,.25),.45))
k=Low(); lathe(k,(0,VY-.145,CZ),(0,-1,0),[(.262,0),(.262,.030),(.20,.036),(.165,.075),(.150,.085)],32)
for i in range(10): a=2*math.pi*i/10; k.tube((.232*math.cos(a),VY-.17,CZ+.232*math.sin(a)),(.232*math.cos(a),VY-.197,CZ+.232*math.sin(a)),.015,6)
done(k,"TapaVoluta",old(TEAL,.45,.1,.65,.4,(.34,.32,.28)))
# Aspiración: codo hacia el suelo
k=Low(); c=(VY-.24,CZ-.22); sweep(k,[(0,VY-.20,CZ)]+bend(0,c,.22,90,180)+[(0,VY-.46,.02)],.125,20); done(k,"Aspiracion",old(GALV,.5,.7,.75,.45,(.45,.44,.42),.5))
k=Low(); flange(k,(0,VY-.232,CZ),(0,1,0),.185); flange(k,(0,VY-.46,.30),(0,0,1),.185); done(k,"BridasAsp",old(DARK,.55,.6,.7,.35,(.3,.29,.27)))
# Acoplamiento y motor con aletas
k=Low(); k.tube((0,VY+.14,CZ),(0,.12,CZ),.055,14); k.tube((0,-.21,CZ),(0,-.12,CZ),.13,20,.10); done(k,"Eje",old(STEEL,.35,.9,.4,.35,(.6,.6,.58)))
k=Low(); L=[]
for y in(-.13,.04): L.append([k.bm.verts.new((x,y,z)) for x,z in [(-.17,.33)]+[(.17*math.cos(a),CZ+.17*math.sin(a)) for a in np.linspace(math.pi,0,11)]+[(.17,.33)]])
for i in range(len(L[0])-1): k.bm.faces.new((L[0][i],L[0][i+1],L[1][i+1],L[1][i]))
o=k.done("Resguardo"); mat(o,YEL,.45,.05,.45,.4,(.25,.22,.18),1.); solid(o,.008,.002); smooth(o)
k=Low(); lathe(k,(0,.05,CZ),(0,1,0),[(.001,0),(.16,.004),(.26,.03),(.285,.05),(.285,.09),(.250,.092),(.250,.58),(.285,.582),(.285,.61),(.27,.62),(.27,.76),(.235,.79),(.001,.792)],32)
for i in range(30):
    a=2*math.pi*(i+.5)/30
    if abs(math.sin(a)+1)>.12: k.box((.268*math.cos(a),.385,CZ+.268*math.sin(a)),(.026,.243,.0045),0,Euler((0,-a,0)).to_matrix())
for x in(-.19,.19): k.box((x,.385,.46),(.05,.17,.15),.008)
done(k,"Motor",old(TEAL,.5,.15,.42,.45,(.28,.27,.25)))
k=Low(); k.box((-.22,.32,CZ+.27),(.10,.11,.075),.010); [k.tube((-.22+a*.08,.32+b*.09,CZ+.343),(-.22+a*.08,.32+b*.09,CZ+.353),.010,6) for a in(-1,1) for b in(-1,1)]
k.path([(-.22,.43,CZ+.27),(-.22,.60,CZ+.27),(-.30,.72,CZ+.18),(-.42,.78,.60),(-.44,.80,.27)],.022,10); [k.box((0,.846,CZ+z),(.17,.004,.007),0) for z in np.arange(-.15,.16,.05)]
done(k,"Bornes",old(DARK,.5,.4,.35,.4,(.2,.2,.2)))
# Descarga: válvula de compuerta con su volante, manómetro y codo hasta el colector
k=Low(); PZ=2.32; sweep(k,[(RX,VY,1.24),(RX,VY,1.40)],.10); sweep(k,[(RX,VY,1.74),(RX,VY,PZ-.02)]+bend(RX,(VY+.16,PZ),.16,180,90)+[(RX,-.16,PZ+.16)]+[(RX,q[1]-.0,q[2]) for q in bend(RX,(-.16,PZ+.32),.16,270,360)]+[(RX,0,2.75)],.10); done(k,"Descarga",old((.20,.11,.07),.8,.3,.85,.4,(.35,.25,.19)))
k=Low(); lathe(k,(RX,VY,1.40),(0,0,1),[(.115,0),(.125,.06),(.165,.10),(.175,.17),(.165,.24),(.125,.28),(.115,.34)],24); lathe(k,(RX,VY-.10,1.57),(0,-1,0),[(.13,0),(.125,.06),(.155,.065),(.155,.09),(.10,.10),(.075,.15),(.045,.17),(.045,.20)],22)
for i in range(6): a=2*math.pi*i/6; k.tube((RX+.128*math.cos(a),VY-.185,1.57+.128*math.sin(a)),(RX+.128*math.cos(a),VY-.208,1.57+.128*math.sin(a)),.012,6)
done(k,"Valvula",old(TEAL,.42,.15,.55,.4,(.34,.32,.28)))
k=Low(); flange(k,(RX,VY,1.255),(0,0,1),.165); flange(k,(RX,VY,1.40),(0,0,1),.165); flange(k,(RX,VY,1.74),(0,0,1),.165); flange(k,(RX,VY,2.12),(0,0,1),.165,bolts=6); done(k,"Bridas",old(DARK,.5,.65,.75,.3,(.34,.33,.31)))
k=Low(); k.tube((RX,VY-.29,1.57),(RX,VY-.43,1.57),.017,10); done(k,"Husillo",old(STEEL,.3,.95,.2,.3,(.7,.7,.7)))
k=Low(); wheel(k,(RX,VY-.40,1.57),.225,.020); done(k,"Volante",old(RED,.38,.1,.40,.35,(0,0,0)))
k=Low(); k.path([(RX,VY-.09,1.93),(RX,VY-.16,1.93),(RX,VY-.16,1.98)],.014,8); k.box((RX,VY-.145,1.99),(.018,.018,.03),.003); done(k,"Toma",old((.45,.30,.10),.4,.9,.2,.3,(.7,.55,.3)))
gauge(RX,VY-.125,2.06,.075)
# ======== El cuadro ========
PX=3.; FY=-.275; old_z=.0
k=Low(); k.box((PX,.0,.05),(.44,.24,.05),.006); done(k,"Zocalo",old(DARK,.7,.3,.6,.5,(.16,.15,.14),.2))
k=Low(); k.box((PX,.0,.845),(.475,.255,.745),.012); k.box((PX,-.005,1.605),(.50,.285,.018),.006); done(k,"Caja",old((.13,.155,.15),.5,.2,.50,.45,(.30,.29,.27),.5))
k=Low(); k.box((PX,FY+.018,.585),(.415,.012,.43),.006); done(k,"Puerta",old((.15,.175,.17),.48,.2,.45,.42,(.32,.31,.29),.45))
k=Low(); [k.tube((PX-.425,FY+.006,z-.05),(PX-.425,FY+.006,z+.05),.013,10) for z in(.28,.90)]; [k.box((PX+.02,FY+.004,z),(.20,.010,.007),0,Euler((.5,0,0)).to_matrix()) for z in np.arange(.22,.40,.032)]
k.box((PX+.355,FY-.002,.62),(.020,.012,.060),.004); k.path([(PX+.355,FY-.012,.62),(PX+.355,FY-.034,.62),(PX+.355,FY-.036,.545)],.010,8); done(k,"Herrajes",old(STEEL,.4,.85,.35,.35,(.6,.6,.58)))
# Válvula de cebado en la puerta
k=Low(); lathe(k,(PX-.03,FY+.008,.72),(0,-1,0),[(.085,0),(.085,.014),(.050,.020),(.040,.050),(.020,.055),(.018,.085)],20); [k.tube((PX-.03+.068*math.cos(a),FY,.72+.068*math.sin(a)),(PX-.03+.068*math.cos(a),FY-.014,.72+.068*math.sin(a)),.008,6) for a in np.linspace(.4,6.68,6,endpoint=False)]; done(k,"Prensa",old(DARK,.45,.6,.4,.3,(.32,.31,.29)))
k=Low(); wheel(k,(PX-.03,FY-.075,.72),.135,.014); done(k,"Volante",old(RED,.38,.1,.40,.35,(0,0,0)))
# Mandos: placa amarilla, pilotos, manómetro e interruptor
k=Low(); k.box((PX,FY-.008,1.35),(.36,.012,.17),.004); o=k.done("Placa"); mat(o,YEL,.45,.1,.35,.35,(.25,.22,.18),1.); smooth(o); paint(o,PX-.36,PX+.36,1.18,1.52,.5,1,.264,.5,FY-.018)
k=Low()
for x in(-.18,.18): lathe(k,(PX+x,FY-.018,1.36),(0,-1,0),[(.062,0),(.062,.010),(.048,.014),(.046,.004)],20)
for x in(-.335,.335): [k.tube((PX+x,FY-.018,z),(PX+x,FY-.026,z),.010,6) for z in(1.205,1.495)]
k.box((PX,FY-.024,1.28),(.026,.008,.040),.003); k.path([(PX,FY-.03,1.275),(PX,FY-.042,1.305)],.008,8); done(k,"Aros",old(STEEL,.35,.9,.25,.3,(.65,.65,.63)))
for name,x in(("Ambar",-.18),("Rojo",.18)): k=Low(); lathe(k,(PX+x,FY-.020,1.36),(0,-1,0),[(.047,0),(.045,.010),(.034,.020),(.018,.026),(.001,.028)],18); done(k,name,old(YEL,.4,0,0,0,(0,0,0)))
gauge(PX,FY+.028,1.405,.045)
# Conductos al techo
k=Low()
for x,r in((-.30,.035),(-.19,.024),(.27,.045)): k.tube((PX+x,.08,1.62),(PX+x,.08,3.02),r,14); [k.tube((PX+x,.08,z),(PX+x,.08,z+.035),r*1.35,14) for z in(1.62,2.35)]
for z in(2.0,2.75): k.box((PX-.02,.125,z),(.36,.012,.018),.002)
done(k,"Conductos",old(GALV,.5,.75,.55,.4,(.5,.5,.48)))
# ======== La tapa ========
QX=6.; k=Low(); k.box((QX,-.338,1.35),(.38,.006,.19),.003); o=k.done("Chapa"); mat(o,(.30,.28,.24),.5,.4,.40,.35,(.42,.40,.36),1.); smooth(o); paint(o,QX-.38,QX+.38,1.16,1.54,0,1,.5,1,-.342)
k=Low()
for a in(-.35,.35):
    for z in(1.19,1.51): k.tube((QX+a,-.342,z),(QX+a,-.346,z),.022,14); k.tube((QX+a,-.346,z),(QX+a,-.356,z),.015,12,.011)
for s in(-1,1): k.box((QX+s*.384,-.315,1.35),(.006,.028,.19),.002); k.box((QX,-.315,1.35+s*.194),(.39,.028,.006),.002)
done(k,"Tornillos",old(STEEL,.4,.9,.45,.3,(.65,.65,.63)))
JO=dict(Bomba=(0,0,0),Panel=(PX,0,0),Ambar=(PX,0,0),Rojo=(PX,0,0),Tapa=(QX,0,0)); PART={"Ambar":"Ambar","Rojo":"Rojo","Chapa":"Tapa","Tornillos":"Tapa"}
dg0=bpy.context.evaluated_depsgraph_get()
for o in [o for o in bpy.data.objects if o.type=="MESH"]:
    if o.modifiers: me=bpy.data.meshes.new_from_object(o.evaluated_get(dg0)); o.modifiers.clear(); o.data=me
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]); bm.to_mesh(o.data); bm.free()
    piece(PART.get(o.name.split(".")[0],"Bomba" if min(v.co.x for v in o.data.vertices)<1.5 else "Panel"),o)
for p in JO: say(p,sum(len(f.vertices)-2 for a,o,_ in PIECES if a==p for f in o.data.polygons),"triángulos")
if LOOK:
    def lamp(p,e,s): l=bpy.data.lights.new("l","AREA"); l.energy=e; l.size=s; o=bpy.data.objects.new("l",l); o.location=p; o.rotation_euler=(Vector((2,0,1))-Vector(p)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    lamp((-2,-4,4),260,1.5); lamp((6,-4,3),200,1.5); sc.world=bpy.data.worlds.new("w"); sc.world.use_nodes=True; sc.world.node_tree.nodes["Background"].inputs[0].default_value=(.05,.055,.06,1)
    for _,o,_ in PIECES:
        if o.name.split(".")[0] in("Chapa","Tornillos"): o.location.x=-1.55
    c=bpy.data.objects.new("c",bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera=c; c.data.lens=38; c.location=(.4,-5.4,1.9); c.rotation_euler=(Vector((1.7,0,1.32))-c.location).to_track_quat("-Z","Y").to_euler(); sc.cycles.samples=48; sc.render.resolution_x,sc.render.resolution_y=1500,1000; sc.render.filepath=HERE_+"/salida/mirar.png"; bpy.ops.render.render(write_still=True); say("imagen"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
bpy.ops.wm.save_as_mainfile(filepath=HERE_+"/salida/Achique.blend")
sys.path.insert(0,HERE_); from volantes import split; split(HERE_+"/salida/Achique.bin")
