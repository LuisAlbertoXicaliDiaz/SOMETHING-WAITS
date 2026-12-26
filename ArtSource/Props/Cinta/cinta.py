"""Cinta VHS de verdad (187 × 103 × 25 mm): carcasa en dos mitades, ventanas con sus carretes, tapa delantera, pestaña y rebajes. Las etiquetas las pone Unity.
blender -b --python cinta.py -- [mirar] <carpeta de este archivo>    Sale en salida/Cinta.bin y Art/Models/Cinta/. Metros; se mira desde -y (Unity: x, z, y)."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,numpy as np
from mathutils import Vector,Matrix
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","1024")); T0=time.time(); say=lambda *a: print("[CINTA %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); H=.0014 if LOOK else .0009; PIECES=[]; TUF=[]; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; STRIP=.004; NAME="Cinta"; CAGE,RAY,AOD=.0012,.0035,.02
JO=dict(Cuerpo=(0,0,0)); WEIGHT={}
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1)); bell=lambda x,c,w:np.exp(-((x-c)/w)**2)
_c=open(HERE_+"/../Camioneta/camioneta.py",encoding="utf8").read(); exec(_c[_c.index("def V(o)"):_c.index("def poly(P")]); exec(_c[_c.index("def piece("):_c.index("def paint(p,n)")]); exec(_c[_c.index("def finish("):_c.index("# ================= Carrocería")]); exec(_c[_c.index("def bx(f"):_c.index("f=F((-1.02,2.20")])
_g=open(HERE_+"/../Generador/generador.py",encoding="utf8").read(); exec(_g[_g.index("OCHRE,CREAM2,RED"):_g.index("# ---- Patín")])
def dust(p,n,c,ro,k=.5):
    """Años sin que nadie pase un trapo: polvo arriba, manos en los cantos."""
    g=noise(p,9,4); u=ss(.4,.95,n[:,2])*ss(.25,.7,g)*k; c=lerp(c,C(.20,.185,.155),u); return c,np.clip(ro+(.9-ro)*u,0,1)

BLK=C(.024,.024,.026)
f=F((-.100,-.058,-.004),(.100,.058,.030)); box(f,(0,.0015,.0125),(.0935,.0500,.0125),.0022,.0006); box(f,(0,-.0495,.0125),(.0925,.0030,.0118),.0012,.0004)      # carcasa y tapa delantera
box(f,(0,-.0455,.0125),(.100,.0006,.020),.0003,.0003,True); box(f,(0,.0015,.0125),(.100,.060,.00045),.0002,.0003,True)                                            # junta de la tapa y entre mitades
for s in(-1,1): box(f,(s*.0615,.004,.0246),(.0195,.0250,.0022),.0016,.0004,True); cyl(f,(s*.0480,.004,.012),(s*.0480,.004,.0240),.0128,.0004); cyl(f,(s*.0480,.004,.0228),(s*.0480,.004,.030),.0092,.0004,True); [box(f,(s*.0480+.0080*math.cos(a),.004+.0080*math.sin(a),.0232),(.0014,.0014,.0012),.0004,.0003) for a in np.linspace(0,2*np.pi,7)[:-1]]
box(f,(0,.006,.0251),(.0385,.0320,.0005),.0004,.0002,True)                                                                                                        # rebaje de la etiqueta
box(f,(0,.0520,.0125),(.0740,.0008,.0085),.0004,.0002,True)
for k in range(11): [box(f,(s*(.0835+.0),-.030+k*.0062,.0252),(.0070,.0012,.0006),.0004,.0003) for s in(-1,1)]
o=f.mesh("Cinta"); p,n=V(o),Nv(o); x,y,z=p.T; c=np.broadcast_to(BLK,p.shape)*(.75+.5*noise(p,160,3))[:,None]; ro=.40+.18*noise(p,90,3); ed=ss(.0025,0,.0935-np.abs(x))+ss(.002,0,.0525-np.abs(y)); c=lerp(c,C(.085,.083,.080),np.clip(ed,0,1)*ss(.5,.68,noise(p,130,4))*.7)
win=((np.abs(np.abs(x)-.0615)<.0197)&(np.abs(y-.004)<.0252)&(z>.018)&(z<.0246))*1.; tape_=win*(np.hypot(np.abs(x)-.048,y-.004)<np.where(x<0,.034,.021)); c=lerp(c,C(.050,.028,.018),tape_); ro=np.where(tape_>0,.22,ro); hub=win*(np.hypot(np.abs(x)-.048,y-.004)<.0132)+((np.hypot(np.abs(x)-.048,y-.004)<.0132)&(z>.0205)&(z<.0246)); c=lerp(c,C(.46,.45,.41),np.clip(hub,0,1)); c,ro=dust(p,n,c,ro,.35); piece("Cuerpo",o,c,ro,0,0,2600,(.12,2600))

say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
if LOOK:
    _l=_g[_g.index("if LOOK:\n")+9:_g.index("    for name,at,to in((")]; exec("\n".join(q[4:] for q in _l.splitlines()))
    [setattr(o_.data,"energy",o_.data.energy*.02) for o_ in bpy.data.objects if o_.type=="LIGHT"]
    for name,at,to in(("arriba",(.16,-.24,.26),(0,0,.01)),("detras",(-.12,.27,.14),(0,0,.01))):
        co.location=at; co.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/cinta_{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
