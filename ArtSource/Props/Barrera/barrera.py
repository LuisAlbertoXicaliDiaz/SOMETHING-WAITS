"""Barrera de la carretera forestal (usuario, 2026-12-26: otro final, «que no sea escapar en un ascensor»): armario con llave de mando, contrapeso, pluma a franjas con reflectantes y horquilla.
La pluma va aparte para levantarla y el testigo para encenderlo.
blender -b --python barrera.py -- [mirar] <carpeta de este archivo>    Sale en salida/Barrera.bin y Art/Models/Barrera/. Metros; se maneja desde -y (Unity: x, z, y) y la pluma sale hacia -x."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,numpy as np
from mathutils import Vector,Matrix
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print("[BARRERA %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); H=.0085 if LOOK else .0058; PIECES=[]; TUF=[]; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; STRIP=.004; NAME="Barrera"; CAGE,RAY,AOD=.009,.024,.30
EJE=(0,.265,1.030); LARGO=5.75; JO=dict(Cuerpo=(0,0,0),Pluma=EJE,Testigo=(0,0,0)); WEIGHT={"Armario":1.5}
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1)); bell=lambda x,c,w:np.exp(-((x-c)/w)**2)
_c=open(HERE_+"/../Camioneta/camioneta.py",encoding="utf8").read(); exec(_c[_c.index("def V(o)"):_c.index("def poly(P")]); exec(_c[_c.index("def piece("):_c.index("def paint(p,n)")]); exec(_c[_c.index("def finish("):_c.index("# ================= Carrocería")]); exec(_c[_c.index("def bx(f"):_c.index("f=F((-1.02,2.20")])
_g=open(HERE_+"/../Generador/generador.py",encoding="utf8").read(); exec(_g[_g.index("OCHRE,CREAM2,RED"):_g.index("# ---- Patín")])
YEL,WHITE,CONC=C(.40,.24,.020),C(.50,.48,.42),C(.20,.195,.18)
# ---- Zapata de hormigón y armario ----
f=F((-.40,-.36,-.12),(.40,.44,.14)); box(f,(0,.03,-.01),(.34,.33,.09),.022); o=f.mesh("Zapata"); p,n=V(o),Nv(o); c=np.broadcast_to(CONC,p.shape)*(.7+.6*noise(p,9,4))[:,None]; c=lerp(c,C(.05,.075,.025),ss(.50,.68,noise(p,5,4))*.8); piece("Cuerpo",o,c,.92,0,0,900,(1.2,60))
f=F((-.27,-.26,.05),(.27,.36,1.30)); box(f,(0,0,.62),(.205,.165,.545),.020); box(f,(0,0,1.180),(.235,.195,.020),.012,.006); box(f,(0,0,.100),(.225,.185,.025),.008)
box(f,(0,-.166,.60),(.172,.010,.44),.006,.003); box(f,(0,-.179,.60),(.160,.004,.428),.003,.002)                                 # puerta
for z in(.26,.94): cyl(f,(-.176,-.176,z-.035),(-.176,-.176,z+.035),.0095,.003)
cyl(f,(.128,-.176,.56),(.128,-.196,.56),.020,.003); f.path([(.128,-.196,.56),(.128,-.204,.56),(.128,-.206,.505)],[.009,.009,.007],.003)      # manilla
for k in range(5): box(f,(-.02,-.184,.245+k*.026),(.085,.006,.0045),.002,.002,True)
box(f,(-.02,-.182,.865),(.110,.014,.105),.008); cyl(f,(-.075,-.194,.835),(-.075,-.212,.835),.024,.003); f.path([(-.075,-.212,.812),(-.075,-.222,.835),(-.075,-.212,.858)],.0065,.004)
for x,r in((.005,.017),(.058,.017)): cyl(f,(x,-.192,.838),(x,-.210,.838),r,.003)                                                 # mando de llave y dos pulsadores
cyl(f,(0,.13,1.03),(0,.225,1.03),.075,.006); box(f,(0,.172,1.03),(.115,.018,.115),.010)
o=f.mesh("Armario"); p,n=V(o),Nv(o); ed=.65*ss(.030,.0,.205-np.abs(p[:,0]))*ss(.03,.0,.165-np.abs(p[:,1]))+.45*ss(.20,.08,p[:,2])+.35*ss(1.15,1.19,p[:,2])
c,ro=enamel(p,n,YEL,ed); front=(p[:,1]<-.150)*1.; band=((p[:,0]+p[:,2])*7.0%1<.5)*(p[:,2]>.985)*(p[:,2]<1.125)*(p[:,1]<.14); c=lerp(c,DARK*1.1,band*ss(.72,.56,noise(p,22,4)))
pan=front*(np.abs(p[:,0]+.02)<.112)*(np.abs(p[:,2]-.865)<.108)*(p[:,1]<-.186); c=lerp(c,C(.10,.11,.105),pan); green=front*(np.hypot(p[:,0]-.005,p[:,2]-.838)<.019)*(p[:,1]<-.200); red=front*(np.hypot(p[:,0]-.058,p[:,2]-.838)<.019)*(p[:,1]<-.200); c=lerp(c,C(.03,.20,.05),green); c=lerp(c,RED,red)
met=front*(((np.hypot(p[:,0]+.075,p[:,2]-.835)<.028)&(p[:,1]<-.200))|((np.hypot(p[:,0]-.128,p[:,2]-.54)<.05)&(p[:,1]<-.186))); c=lerp(c,STEEL*.8,met); lab=pan*(np.abs(p[:,2]-.925)<.020)*(np.abs(p[:,0]+.02)<.085); c=lerp(c,WHITE*.8,lab*ss(.75,.6,noise(p,40,3)))
c,_,ro,me_=weather(p,n,c,ro*0,ro,met*.7,.8); piece("Cuerpo",o,c,ro,me_,0,5200)
# ---- Horquilla donde descansa la punta ----
xf=-LARGO+.10; f=F((xf-.22,.05,-.12),(xf+.22,.48,1.16)); box(f,(xf,.265,-.01),(.16,.16,.08),.02); box(f,(xf,.265,.08),(.085,.085,.008),.004); cyl(f,(xf,.265,.05),(xf,.265,.93),.032,.005); f.path([(xf,.165,1.10),(xf,.172,.985),(xf,.215,.935),(xf,.265,.925),(xf,.315,.935),(xf,.358,.985),(xf,.365,1.10)],.015,.008)
o=f.mesh("Horquilla"); p,n=V(o),Nv(o); c,ro=enamel(p,n,YEL*.9,.4*ss(.30,.05,p[:,2])+.35*ss(.90,.98,p[:,2])); base=ss(.085,.070,p[:,2]); c=lerp(c,CONC*(.7+.6*noise(p,9,4))[:,None],base); ro=np.where(base>.5,.9,ro); c,_,ro,me_=weather(p,n,c,ro*0,ro,ro*0,.7); piece("Cuerpo",o,c,ro,me_,0,1500)
# ---- Pluma: brazo, contrapeso, franjas, reflectantes y disco ----
f=F((-LARGO-.06,.16,.40),(.86,.40,1.42),.0085 if not LOOK else .012); sag=lambda x:-.045*(np.clip(-x/LARGO,0,1))**2
f.path([(x,.265,1.030+sag(x)) for x in np.linspace(.70,-LARGO,40)],np.linspace(.058,.036,40),.004); box(f,(0,.265,1.030),(.150,.050,.085),.014,.012); cyl(f,(0,.205,1.030),(0,.325,1.030),.042,.004)
box(f,(.56,.265,1.005),(.165,.060,.150),.016); [cyl(f,(.56+s*.09,.200,1.005),(.56+s*.09,.332,1.005),.017,.003) for s in(-1,1)]; box(f,(.56,.265,1.005),(.004,.075,.165),.002,.002,True)
for x in np.arange(-.95,-LARGO+.3,-1.15): f.path([(x,.265,1.0+sag(x)),(x,.265,.865+sag(x))],.0055,.003); cyl(f,(x,.258,.835+sag(x)),(x,.272,.835+sag(x)),.040,.003)
xd=-2.95; cyl(f,(xd,.206,1.030+sag(xd)),(xd,.219,1.030+sag(xd)),.255,.003); [box(f,(xd+s*.12,.225,1.030+sag(xd)),(.012,.018,.09),.004) for s in(-1,1)]
o=f.mesh("Pluma"); p,n=V(o),Nv(o); x=p[:,0]; z=p[:,2]-1.030-sag(x); arm=(x<-.18)*1.; st=((x/.62)%1<.5)*1.; c0=lerp(np.broadcast_to(WHITE,p.shape),RED*1.05,st); c,ro=enamel(p,n,WHITE,.18); c2,ro2=enamel(p,n,RED*1.05,.18); c=lerp(c,c2,st*arm); ro=np.where(st*arm>0,ro2,ro); blk=(x>-.18)*1.; c3,ro3=enamel(p,n,DARK*1.7,.4); c=lerp(c,c3,blk); ro=np.where(blk>0,ro3,ro)
refl=arm*(np.abs(z+.195)<.047)*(((x+.95)/-1.15+.5)%1>.45)*(((x+.95)/-1.15+.5)%1<.55); c=lerp(c,C(.55,.045,.02),refl); d=np.hypot(x-xd,z); disc=arm*(np.abs(p[:,1]-.2125)<.011)*(d<.262); c4=np.broadcast_to(RED*1.1,p.shape)*(.85+.3*noise(p,8,3))[:,None]; c4=lerp(c4,WHITE,(d>.222)*(d<.243)); c4=lerp(c4,WHITE,(np.abs(z)<.045)*(np.abs(x-xd)<.165)); c4=lerp(c4,RUST*1.4,ss(.62,.72,noise(p,9,4)+.25*ss(.20,.26,d))); c=lerp(c,c4,disc); c=lerp(c,C(.06,.085,.03),ss(.55,.75,noise(p,6,4))*ss(.4,.9,n[:,2])*.7)
ro=np.where(refl>0,.22,ro); c,_,ro,me_=weather(p,n,c,ro*0,ro,ro*0,.55); piece("Pluma",o,c,ro,me_,0,5200)
# ---- Testigo ----
f=F((-.08,-.08,1.17),(.08,.08,1.36),.0045 if not LOOK else .007); cyl(f,(0,0,1.195),(0,0,1.222),.052,.004); f.path(ring((0,0,1.275),.055,2),.0045,.003); [f.path([(.055*math.cos(a),.055*math.sin(a),1.21),(.055*math.cos(a),.055*math.sin(a),1.30),(.03*math.cos(a),.03*math.sin(a),1.334),(0,0,1.342)],.0042,.003) for a in np.linspace(0,2*np.pi,5)[:-1]]; o=f.mesh("Jaula"); finish("Cuerpo",o,DARK*1.6,.5,.4,1100,.4,.4)
f=F((-.07,-.07,1.20),(.07,.07,1.35),.0045 if not LOOK else .007); f.cone((0,0,1.22),(0,0,1.292),.038,.034,.01); o=f.mesh("Cristal"); piece("Testigo",o,np.broadcast_to(C(.8,.5,.2),V(o).shape),.2,0,0,320,(0,600))
say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
if LOOK:
    _l=_g[_g.index("if LOOK:\n")+9:_g.index("    for name,at,to in((")]; exec("\n".join(q[4:] for q in _l.splitlines()))
    for name,at,to in(("frente",(1.6,-3.4,1.7),(-1.1,0,.75)),("armario",(.55,-1.35,1.25),(0,0,.80)),("pluma",(-6.6,-3.4,1.6),(-2.6,.2,.8))):
        co.location=at; co.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/barrera_{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
