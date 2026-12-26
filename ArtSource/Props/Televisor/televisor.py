"""Televisor de tubo sobre un carrito con el vídeo debajo (usuario, 2026-12-26: «haya un lugar para meter el vhs y en una tele ahí mismo enseñe…»): carro de clase con ruedas,
vídeo de carga frontal con sus teclas y televisor de mueble de madera con mandos de rueda. La pantalla, el reloj y la antena los pone Unity.
blender -b --python televisor.py -- [mirar] <carpeta de este archivo>    Sale en salida/Televisor.bin y Art/Models/Televisor/. Metros; se mira desde -y (Unity: x, z, y)."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,numpy as np
from mathutils import Vector,Matrix
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print("[TELEVISOR %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); H=.0072 if LOOK else .0046; PIECES=[]; TUF=[]; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; STRIP=.004; NAME="Televisor"; CAGE,RAY,AOD=.008,.02,.16
JO=dict(Cuerpo=(0,0,0)); WEIGHT={}
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1)); bell=lambda x,c,w:np.exp(-((x-c)/w)**2)
_c=open(HERE_+"/../Camioneta/camioneta.py",encoding="utf8").read(); exec(_c[_c.index("def V(o)"):_c.index("def poly(P")]); exec(_c[_c.index("def piece("):_c.index("def paint(p,n)")]); exec(_c[_c.index("def finish("):_c.index("# ================= Carrocería")]); exec(_c[_c.index("def bx(f"):_c.index("f=F((-1.02,2.20")])
_g=open(HERE_+"/../Generador/generador.py",encoding="utf8").read(); exec(_g[_g.index("OCHRE,CREAM2,RED"):_g.index("# ---- Patín")])
def dust(p,n,c,ro,k=.5):
    """Años sin que nadie pase un trapo: polvo arriba, manos en los cantos."""
    g=noise(p,9,4); u=ss(.4,.95,n[:,2])*ss(.25,.7,g)*k; c=lerp(c,C(.20,.185,.155),u); return c,np.clip(ro+(.9-ro)*u,0,1)

WOOD=C(.175,.078,.030); PLAS=C(.040,.040,.043); SILV=C(.36,.355,.34)
# ---- Carrito ----
f=F((-.46,-.32,-.01),(.46,.32,.79))
for x in(-.385,.385):
    for y in(-.235,.235): f.path([(x,y,.085),(x,y,.735)],.0145,.006); cyl(f,(x,y,.05),(x,y,.09),.011,.004); f.path([(x-.014,y,.062),(x-.014,y,.040)],.006,.004); f.path([(x+.014,y,.062),(x+.014,y,.040)],.006,.004)
    f.path([(x,-.235,.17),(x,.235,.17)],.0105,.006)
f.path([(-.385,.235,.52),(.385,.235,.52)],.0105,.006)
for z in(.300,.735): [f.path([(-.385,y,z-.012),(.385,y,z-.012)],.0115,.006) for y in(-.235,.235)]; [f.path([(x,-.235,z-.012),(x,.235,z-.012)],.0115,.006) for x in(-.385,.385)]
o=f.mesh("Tubos"); p,n=V(o),Nv(o); c,ro=enamel(p,n,C(.085,.095,.095),.45*ss(.25,.05,p[:,2])+.15,.8); c,ro=dust(p,n,c,ro,.4); piece("Cuerpo",o,c,ro,ro*0+.15,0,3400)
f=F((-.46,-.32,-.01),(.46,.32,.10)); [cyl(f,(x-.011,y,.031),(x+.011,y,.031),.030,.003) for x in(-.385,.385) for y in(-.235,.235)]; o=f.mesh("Ruedas"); finish("Cuerpo",o,RUBBER*1.6,.75,0,900,.3)
f=F((-.46,-.32,.27),(.46,.32,.78)); box(f,(0,0,.300),(.400,.250,.0095),.004); box(f,(0,0,.735),(.405,.255,.0105),.004)
o=f.mesh("Baldas"); p,n=V(o),Nv(o); gr=noise(p*[2.2,38,38],1.,4); c=np.broadcast_to(WOOD*1.15,p.shape)*(.62+.80*gr)[:,None]; ed=ss(.012,.0,.405-np.abs(p[:,0]))+ss(.012,.0,.255-np.abs(p[:,1])); c=lerp(c,C(.36,.27,.17),np.clip(ed,0,1)*ss(.45,.62,noise(p,21,4))*.8); c=lerp(c,c*.45,ss(.60,.70,noise(p,7,4))*.6); c,ro=dust(p,n,c,.52+.2*gr,.55); piece("Cuerpo",o,c,ro,0,0,1300,(.25,500))
say("carrito")
# ---- Vídeo ----
f=F((-.25,-.20,.735),(.25,.20,.87),.0034 if not LOOK else .005); box(f,(0,.005,.803),(.222,.165,.045),.006); [cyl(f,(x,y,.742),(x,y,.765),.014,.003) for x in(-.18,.18) for y in(-.12,.12)]
box(f,(0,-.166,.803),(.217,.008,.040),.004,.003)
box(f,(-.090,-.172,.822),(.104,.022,.0165),.003,.002,True); box(f,(-.090,-.160,.822),(.101,.004,.0145),.002,.002)                       # boca y su tapa, algo metida
box(f,(.112,-.176,.823),(.083,.006,.0145),.002,.002,True)                                                                             # ventana del reloj
for k in range(6): box(f,(-.172+k*.041,-.176,.781),(.0165,.007,.0075),.002,.002)
for k in range(2): cyl(f,(.105+k*.052,-.170,.782),(.105+k*.052,-.186,.782),.0115,.002)
for k in range(14): box(f,(-.15+k*.023,.03,.849),(.0045,.085,.006),.002,.002,True)
o=f.mesh("Video"); p,n=V(o),Nv(o); x,y,z=p.T; fr=(y<-.158)*1.; c=np.broadcast_to(PLAS,p.shape)*(.8+.4*noise(p,30,3))[:,None]; ro=np.full(len(p),.46); me_=np.zeros(len(p)); face=fr*(z>.762); c=lerp(c,SILV*(.85+.3*noise(p*[3,60,60],1,3))[:,None],face); me_=me_+face*.55; ro=ro-.10*face
hole=fr*(((np.abs(x+.090)<.105)&(np.abs(z-.822)<.0175))|((np.abs(x-.112)<.084)&(np.abs(z-.823)<.0155))); c=lerp(c,DARK*.55,hole); me_=me_*(1-hole); keys=fr*(np.abs(z-.781)<.0095)*(x<.06)*(y<-.176); c=lerp(c,DARK*1.5,keys); me_=me_*(1-keys); rec=keys*(np.abs(x-.033)<.018); c=lerp(c,RED,rec)
c=lerp(c,DARK*1.3,ss(.60,.70,noise(p,26,4)+.18*(z>.838)+.18*(np.abs(x)>.212))*face*.7); c,ro=dust(p,n,c,ro,.6); piece("Cuerpo",o,c,ro,me_,0,4200,(.15,700)); say("vídeo")
# ---- Televisor ----
f=F((-.36,-.24,.84),(.36,.34,1.42)); box(f,(0,-.045,1.120),(.318,.135,.255),.022); box(f,(0,.150,1.105),(.245,.115,.195),.045,.05); box(f,(0,.270,1.09),(.10,.030,.085),.02,.03); [cyl(f,(x,y,.848),(x,y,.880),.020,.004) for x in(-.25,.25) for y in(-.12,.06)]
box(f,(0,-.182,1.120),(.306,.012,.243),.012,.004)                                                                                     # marco de plástico
box(f,(-.068,-.185,1.125),(.224,.034,.176),.030,.006,True)                                                                             # hueco de la pantalla
box(f,(.232,-.196,1.205),(.060,.006,.140),.006,.003,True)
for z,r in((1.285,.034),(1.190,.034)): cyl(f,(.232,-.185,z),(.232,-.206,z),r,.003); cyl(f,(.232,-.200,z),(.232,-.226,z),r*.55,.003); box(f,(.232,-.226,z),(.0045,.010,r*.5),.002,.002)
for k in range(3): cyl(f,(.200+k*.032,-.185,1.110),(.200+k*.032,-.204,1.110),.0085,.002)
for k in range(9): box(f,(.232,-.196,1.060-k*.0165),(.056,.014,.0042),.002,.002,True)
for k in range(9): box(f,(-.12+k*.03,.18,1.300),(.006,.07,.012),.003,.003,True)
f.ell((0,.03,1.378),(.062,.050,.026),.01)                                                                                              # pie de la antena
o=f.mesh("Tele"); p,n=V(o),Nv(o); x,y,z=p.T; fr=ss(-.166,-.172,y); gr=noise(p*[34,3.0,34],1.,4); c=np.broadcast_to(WOOD,p.shape)*(.50+1.0*gr)[:,None]; c=lerp(c,C(.33,.25,.16),ss(.022,.0,np.partition(np.stack([.318-np.abs(x),np.minimum(z-.865,1.375-z),np.minimum(y+.18,.09-y)]),1,axis=0)[1])*ss(.5,.64,noise(p,24,4))*.7); ro=.40+.22*gr
back=ss(.080,.095,y)+(z>1.352)*(np.hypot(x,(y-.03))<.075); back=np.clip(back,0,1); c=lerp(c,np.broadcast_to(PLAS*.9,p.shape),back); ro=np.where(back>.5,.62,ro); c=lerp(c,np.broadcast_to(PLAS*1.25,p.shape)*(.85+.3*noise(p,40,3))[:,None],fr); ro=np.where(fr>.5,.42,ro); me_=np.zeros(len(p))
pan=fr*(np.abs(x-.232)<.062)*(np.abs(z-1.205)<.142); c=lerp(c,SILV*.75*(.85+.3*noise(p*[60,60,3],1,3))[:,None],pan); me_=pan*.6; kn=fr*((np.hypot(x-.232,z-1.285)<.036)|(np.hypot(x-.232,z-1.190)<.036))*(y<-.194); c=lerp(c,DARK*1.2,kn); me_=me_*(1-kn); tip=kn*(np.abs(x-.232)<.005)*(y<-.228)*(z>1.19); c=lerp(c,CREAM,tip)
slot=fr*(np.abs(x-.232)<.057)*(z<1.066)*(z>.920)*(y>-.188); c=lerp(c,DARK*.3,slot); inn=(np.abs(x+.068)<.222)*(np.abs(z-1.125)<.174)*(y<-.10); c=lerp(c,DARK*.5,inn); c,ro=dust(p,n,c,ro,.7); piece("Cuerpo",o,c,ro,me_,0,5200,(.15,600)); say("televisor")

say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
if LOOK:
    _l=_g[_g.index("if LOOK:\n")+9:_g.index("    for name,at,to in((")]; exec("\n".join(q[4:] for q in _l.splitlines()))
    for name,at,to in(("frente",(.75,-2.0,1.55),(0,0,.80)),("cerca",(.25,-.95,1.10),(0,-.1,.98)),("detras",(-1.4,1.6,1.7),(0,0,.80))):
        co.location=at; co.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/televisor_{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
