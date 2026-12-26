"""Grupo electrógeno diésel de la estación forestal (usuario, 2026-12-26: «con un buen diseño 3d en blender no hecho por código»): patín de tubo, capó con rejillas,
radiador con ventilador, alternador, cuadro con relojes, silenciador con tapa, depósito, batería y cable enrollado. La palanca, el ventilador y el testigo van aparte para moverlos.
blender -b --python generador.py -- [mirar] <carpeta de este archivo>    Sale en salida/Generador.bin y Art/Models/Generador/. Metros; se maneja desde -y (Unity: x, z, y)."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,numpy as np
from mathutils import Vector,Matrix
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print("[GENERADOR %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); H=.0085 if LOOK else .0058; PIECES=[]; TUF=[]; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; STRIP=.004; NAME="Generador"; CAGE,RAY,AOD=.009,.024,.30
PAL=(.215,-.335,.520); VEN=(-.732,0,.545); JO=dict(Cuerpo=(0,0,0),Palanca=PAL,Ventilador=VEN,Testigo=(0,0,0)); WEIGHT={"Cuadro":1.7,"Relojes":1.9}
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1)); bell=lambda x,c,w:np.exp(-((x-c)/w)**2)
_c=open(HERE_+"/../Camioneta/camioneta.py",encoding="utf8").read(); exec(_c[_c.index("def V(o)"):_c.index("def poly(P")]); exec(_c[_c.index("def piece("):_c.index("def paint(p,n)")]); exec(_c[_c.index("def finish("):_c.index("# ================= Carrocería")]); exec(_c[_c.index("def bx(f"):_c.index("f=F((-1.02,2.20")])
OCHRE,CREAM2,RED=C(.340,.185,.022),C(.46,.42,.32),C(.36,.022,.014)
def F(lo,hi,h=None): return Field(lo,hi,h or H)
def cyl(f,a,b,r,k=.004,cut=False,e=.004):
    """Cilindro de tapas planas y canto redondo."""
    a=np.asarray(a,float); b=np.asarray(b,float); d=b-a; L=np.linalg.norm(d); d/=L; m=r+.03; w,(X,Y,Z)=f.win(np.minimum(a,b)-m,np.maximum(a,b)+m); X=X-a[0];Y=Y-a[1];Z=Z-a[2]; t=X*d[0]+Y*d[1]+Z*d[2]; q=np.sqrt(np.maximum(X*X+Y*Y+Z*Z-t*t,0)); u=q-(r-e); v=np.abs(t-L/2)-(L/2-e); f.put(w,np.sqrt(np.maximum(u,0)**2+np.maximum(v,0)**2)+np.minimum(np.maximum(u,v),0)-e,k,cut); return f
def box(f,c,r,e=.008,k=.004,cut=False):
    c=np.asarray(c,float); r=np.asarray(r,float); w,(A,B,Q)=f.win(c-r-.03,c+r+.03); q=[np.abs(g-a)-(v-e) for g,a,v in zip((A,B,Q),c,r)]; f.put(w,np.sqrt(sum(np.maximum(a,0)**2 for a in q))+np.minimum(np.maximum(np.maximum(q[0],q[1]),q[2]),0)-e,k,cut); return f
def ring(c,r,ax,n=25): an=np.linspace(0,2*np.pi,n); e1,e2=[np.eye(3)[i] for i in range(3) if i!=ax]; return np.asarray(c,float)+np.outer(np.cos(an)*r,e1)+np.outer(np.sin(an)*r,e2)
def enamel(p,n,base,edge,k=1.):
    """Pintura vieja: desconchones donde se roza, óxido debajo, chorretones que bajan y grasa."""
    g=noise(p,5.1,4); f=noise(p,30,4); fine=noise(p,110,3); c=np.broadcast_to(base,p.shape)*(.82+.36*noise(p,2.6,3))[:,None]; c=lerp(c,c*.55+C(.16,.14,.11)*.45,ss(.7,1,n[:,2])*.45)
    r=ss(.60,.70,edge*.46+g*.42+f*.36); chip=ss(.70,.725,f*.55+fine*.45+edge*.10); r=np.clip(np.maximum(r,chip*.85),0,1)*k; halo=ss(.50,.68,edge*.46+g*.42+f*.36)*(1-r); c=lerp(c,RUST*1.7,halo*.40); c=lerp(c,lerp(RUST*1.35,RUST2,ss(.35,.65,fine)),r)
    st=ss(.60,.74,noise(p*[10,10,.9],2.4,3))*ss(.6,.2,np.abs(n[:,2]))*.38; c=c*(1-st)[:,None]; return c,.40+.14*g+.46*r
# ---- Patín, bastidor y bandeja ----
f=F((-1.0,-.48,-.01),(1.0,.48,1.24))
for s in(-1,1):
    f.path([(-.93,s*.36,.155),(-.89,s*.36,.075),(-.82,s*.36,.042),(.82,s*.36,.042),(.89,s*.36,.075),(.93,s*.36,.155)],.034,.008)                    # patines, como de trineo
    f.path([(-.80,s*.385,.05),(-.80,s*.385,1.02),(-.775,s*.385,1.095),(-.70,s*.385,1.125),(.70,s*.385,1.125),(.775,s*.385,1.095),(.80,s*.385,1.02),(.80,s*.385,.05)],.0195,.008)
    f.path([(-.80,s*.385,.60),(-.80,s*.385,.60),(-.80,-s*.385,.60)],.013,.006)
for x in(-.80,.80): f.path([(x,-.385,1.075),(x,.385,1.075)],.0165,.006); f.path([(x,-.36,.06),(x,.36,.06)],.026,.008)
for x in(-.80,.12,.80): f.path([(x*.98,-.385,1.125),(x*.98,.385,1.125)],.0165,.006)
f.path([(-.13,0,1.125),(-.12,0,1.185),(-.05,0,1.215),(.02,0,1.185),(.03,0,1.125)],.013,.006); f.path([(-.80,0,1.125),(.80,0,1.125)],.015,.006)                              # argolla para izarlo
box(f,(0,0,.105),(.80,.345,.012),.006); [box(f,(0,s*.345,.125),(.80,.008,.030),.004) for s in(-1,1)]; [box(f,(x,s*.22,.135),(.055,.05,.022),.01) for x in(-.55,.02,.58) for s in(-1,1)]
o=f.mesh("Bastidor"); p,n=V(o),Nv(o); ed=.55*ss(.16,.03,p[:,2])+.5*ss(1.06,1.13,p[:,2]); c,ro=enamel(p,n,DARK*1.8,ed); c,_,ro,me_=weather(p,n,c,ro*0,ro,ro*0+.15,.9); piece("Cuerpo",o,c,ro,me_,0,6200); say("bastidor")
# ---- Capó del motor ----
f=F((-.76,-.36,.12),(.30,.36,1.02)); box(f,(-.235,0,.545),(.465,.285,.350),.030); box(f,(-.235,0,.900),(.440,.255,.022),.016,.012)
for s in(-1,1):
    for col in(0,1):
        for k in range(9):                                                                                                       # rejillas estampadas: labio y ranura
            c_=(-.47+col*.235,s*.287,.345+k*.040); box(f,c_,(.092,.011,.010),.006,.008); box(f,(c_[0],s*.297,c_[2]-.013),(.084,.020,.0065),.003,.003,True)
    for x in(-.705,.02): box(f,(x,s*.286,.545),(.0035,.010,.31),.002,.002,True)                                                   # juntas de la puerta
    for z in(.235,.855): box(f,(-.345,s*.286,z),(.362,.010,.0035),.002,.002,True)
    for z in(.36,.72): cyl(f,(-.722,s*.292,z-.032),(-.722,s*.292,z+.032),.0085,.003)
    box(f,(-.02,s*.292,.545),(.012,.012,.042),.005); cyl(f,(-.02,s*.285,.545),(-.02,s*.312,.545),.016,.003)
box(f,(.215,-.10,.545),(.028,.14,.29),.01,.003,True)
o=f.mesh("Capo"); p,n=V(o),Nv(o); x,y,z=p[:,0],np.abs(p[:,1]),p[:,2]; ed=.75*ss(.05,.0,.285-y)*ss(.05,0,.35-np.abs(z-.545))+.55*ss(.35,.20,z)+.35*ss(.84,.92,z); c,ro=enamel(p,n,OCHRE,ed)
slot=ss(.282,.272,y)*ss(.20,.24,y)*((z>.30)&(z<.70)); band=ss(.004,-.004,np.abs(z-.775)-.030)*(y>.27); c=lerp(c,CREAM2*(.7+.5*noise(p,40,3))[:,None],band*(1-ss(.55,.62,noise(p,19,4)))); c=lerp(c,DARK*.4,slot)
num=np.zeros(len(p)); u=(p[:,0]+.235)*np.sign(-p[:,1]); v=z-.775
for i,g in enumerate(("0","2")):                                                                                                  # «02», pintado con plantilla sobre la franja
    a,b=u-(-.027+.054*i),v; bar=lambda cx,cz,hx,hz:(np.abs(a-cx)<hx)&(np.abs(b-cz)<hz); num=np.maximum(num,((bar(-.013,0,.004,.018)|bar(.013,0,.004,.018)|bar(0,.018,.013,.004)|bar(0,-.018,.013,.004)) if g=="0" else (bar(0,.018,.015,.004)|bar(.013,.009,.004,.009)|bar(0,0,.015,.004)|bar(-.013,-.009,.004,.009)|bar(0,-.018,.015,.004)))*1.)
c=lerp(c,DARK*.8,num*band*.9); c,_,ro,me_=weather(p,n,c,ro*0,ro,ro*0,.8); c=lerp(c,DARK*.35,ss(-.690,-.697,p[:,0])*(y<.262)*(z>.23)*(z<.86)); soot=ss(.26,.05,np.hypot(x+.42,p[:,1]-.10))*(z>.88); c=lerp(c,DARK*.5,soot*.8); piece("Cuerpo",o,c,ro,me_,0,9500,(.3,420)); say("capó")
# ---- Radiador y su rejilla ----
f=F((-.80,-.33,.18),(-.62,.33,.92)); box(f,(-.735,0,.545),(.040,.290,.350),.014); box(f,(-.750,0,.545),(.060,.245,.300),.02,.004,True); box(f,(-.735,0,.905),(.034,.20,.014),.008); [box(f,(-.768,0,.265+k*.047),(.006,.262,.0055),.003,.003) for k in range(13)]; [box(f,(-.768,y,.545),(.005,.0055,.300),.002,.003) for y in(-.13,0,.13)]
o=f.mesh("Radiador"); p,n=V(o),Nv(o); c,ro=enamel(p,n,DARK*1.9,.45*ss(.5,.2,p[:,2])+.3); c,_,ro,me_=weather(p,n,c,ro*0,ro,ro*0+.25,.8); piece("Cuerpo",o,c,ro,me_,0,4200)
f=F((-.79,-.27,.27),(-.68,.27,.82),.0048); cyl(f,(-.756,0,.545),(-.700,0,.545),.040); b_=[]
for k in range(6):
    a=k*math.pi/3; d=C(0,math.cos(a),math.sin(a)); t=np.cross(C(1,0,0),d); f.path([C(-.732,0,.545)+d*r+C(1,0,0)*tw+t*r*.20 for r,tw in((.03,0),(.11,.002),(.19,.004),(.225,.004))],[.020,.030,.036,.030],.008,False,1.)
w_,(X,Y,Z)=f.win((-.79,-.28,.26),(-.68,.28,.83)); an=np.arctan2(Z-.545,Y); r=np.hypot(Y,Z-.545); pit=((an/(2*np.pi)*6-r*.55)%1)-.5; f.D[w_]=np.maximum(f.D[w_],np.where(r>.045,np.abs(X+.732+pit*.075*ss(.03,.10,r))-.0068,-1.))   # las palas, torcidas y delgadas
o=f.mesh("Aspas"); finish("Ventilador",o,STEEL*.55,.5,.5,1500,.6,.5)
# ---- Alternador ----
f=F((.18,-.30,.12),(.82,.30,.72)); cyl(f,(.215,0,.400),(.690,0,.400),.205,.006,False,.018); cyl(f,(.205,0,.400),(.250,0,.400),.232,.005,False,.008); cyl(f,(.665,0,.400),(.705,0,.400),.222,.005,False,.008); cyl(f,(.690,0,.400),(.755,0,.400),.165,.008,False,.022)
w_,(X,Y,Z)=f.win((.28,-.26,.15),(.64,.26,.66)); an=np.arctan2(Z-.40,Y); r=np.hypot(Y,Z-.40); fin=np.maximum(np.abs(((an/(2*np.pi)*44)%1)-.5)*2*np.pi/44*.21-.0052,np.maximum(np.abs(r-.208)-.020,np.abs(X-.457)-.165)); f.put(w_,fin,.004)
for k in range(10): a=k*2*math.pi/10; box(f,(.752,.105*math.cos(a),.40+.105*math.sin(a)),(.022,.017,.017),.006,.003,True)
for k in range(6): a=(k+.5)*math.pi/3; cyl(f,(.700,.195*math.cos(a),.40+.195*math.sin(a)),(.716,.195*math.cos(a),.40+.195*math.sin(a)),.012,.002)
for s in(-1,1): box(f,(.46,s*.165,.165),(.15,.035,.045),.01)
o=f.mesh("Alternador"); p,n=V(o),Nv(o); c,ro=enamel(p,n,C(.085,.115,.105),.35*ss(.35,.18,p[:,2])+.3*(np.hypot(p[:,1],p[:,2]-.4)>.218)); c,_,ro,me_=weather(p,n,c,ro*0,ro,ro*0+.1,.8); piece("Cuerpo",o,c,ro,me_,0,7000); say("alternador")
# ---- Cuadro de mando, inclinado hacia quien lo maneja ----
f=F((.22,-.38,.60),(.78,.22,1.10),.0048 if not LOOK else .0075); tilt=math.radians(-20); bx(f,(.50,-.07,.850),(.225,.180,.185),.014,tilt); box(f,(.50,.02,.655),(.10,.12,.06),.01); R_=np.array(Matrix.Rotation(tilt,3,"X")); O_=C(.50,-.07,.850); Pn=lambda x,z,d=0.:O_+R_@C(x,-.180-d,z)
for x,z in((-.130,.090),(.0,.090),(.130,.090)): cyl(f,Pn(x,z,-.012),Pn(x,z,.016),.056,.003); cyl(f,Pn(x,z,.006),Pn(x,z,.04),.047,.002,True)
bx(f,O_+R_@C(0,-.176,.0),(.205,.012,.165),.006,tilt); [cyl(f,Pn(sx*.190,sz*.150,-.01),Pn(sx*.190,sz*.150,.014),.009,.002) for sx in(-1,1) for sz in(-1,1)]
for x,z in((-.130,.090),(.0,.090),(.130,.090)): cyl(f,Pn(x,z,.0),Pn(x,z,.05),.047,.002,True)
cyl(f,Pn(.130,-.055),Pn(.130,-.055,.020),.036,.003); cyl(f,Pn(.130,-.055),Pn(.130,-.055,.042),.024,.003)                       # seta de parada
[ (cyl(f,Pn(x,-.055),Pn(x,-.055,.016),.017,.002),f.path([Pn(x,-.055,.012),Pn(x,-.030,.044)],[.006,.008],.003)) for x in(-.145,-.070) ]; cyl(f,Pn(.025,-.055),Pn(.025,-.055,.014),.022,.002); f.path([Pn(.025,-.055,.012),Pn(.025,-.055,.036)],.007,.003)
o=f.mesh("Cuadro"); p,n=V(o),Nv(o); L=(p-O_)@R_; lx,ly,lz=L[:,0],-L[:,1]-.180,L[:,2]; front=(ly>-.012)*1.; ed=.6*ss(.03,.0,.185-np.abs(lz))*ss(.05,.0,.225-np.abs(lx)); c,ro=enamel(p,n,C(.105,.115,.105),ed+.1); me_=ro*0
stop=front*(np.hypot(lx-.130,lz+.055)<.026)*(ly>.016); c=lerp(c,RED,stop); ro=np.where(stop>0,.38,ro); yel=front*(np.hypot(lx-.130,lz+.055)<.038)*(stop==0)*(ly>.004); c=lerp(c,C(.52,.36,.03),yel); met=front*((np.hypot(lx+.145,lz+.045)<.03)|(np.hypot(lx+.07,lz+.045)<.03)|(np.hypot(lx-.025,lz+.055)<.024))*(ly>.006); c=lerp(c,STEEL*.8,met); me_=me_+met*.7
stripe=front*(ly<.006)*(lz<-.118)*(lz>-.142)*(np.abs(lx)<.17); hz=((lx+lz)*34%1<.5); c=lerp(c,np.where(hz[:,None],C(.50,.34,.03),DARK),stripe*ss(.70,.55,noise(p,24,4)))
bez=front*np.minimum.reduce([np.hypot(lx-x,lz-.090) for x in(-.13,0,.13)]); rim=front*(bez>.044)*(bez<.058); c=lerp(c,DARK*1.6,rim); c,_,ro,me_=weather(p,n,c,ro*0,ro,me_,.45); piece("Cuerpo",o,c,ro,me_,0,5200,(.15,600))
f=F((.30,-.38,.82),(.70,-.14,1.08),.0036 if not LOOK else .006)
for x in(-.130,0,.130): cyl(f,Pn(x,.090,-.004),Pn(x,.090,.004),.049,.002,False,.0015)
o=f.mesh("Relojes",smooth=0); p,n=V(o),Nv(o); L=(p-O_)@R_; lx,lz=L[:,0],L[:,2]-.090; i=np.clip(np.round(lx/.13),-1,1); a=lx-i*.13; r=np.hypot(a,lz); an=np.degrees(np.arctan2(a,lz)); c=np.broadcast_to(C(.58,.54,.42),p.shape).copy(); tick=(np.abs(((an+120)%30)-15)>13.2)*(np.abs(an)<124)*(r>.034)*(r<.043); minor=(np.abs(((an+120)%10)-5)>4.1)*(np.abs(an)<122)*(r>.039)*(r<.043); redz=(an>78)*(an<122)*(r>.0355)*(r<.0385); c[redz>0]=RED; c[(tick>0)|(minor>0)]=C(.03,.03,.03)
for q,ang in((-1,-118),(0,-119),(1,-52)): d=C(math.sin(math.radians(ang)),math.cos(math.radians(ang)),0); t=a*d[0]+lz*d[1]; w=np.abs(a*d[1]-lz*d[0]); c[(i==q)&(t>-.008)&(t<.035)&(w<.0018+.0012*(1-t/.035))]=C(.03,.02,.02)
c[r<.006]=C(.05,.05,.05); c=lerp(c,DIRT,ss(.45,.75,noise(p,26,4))*.55+.25*ss(.036,.047,r)); piece("Cuerpo",o,c,.30+.3*noise(p,20,3),0,0,420,(.05,600)); say("cuadro")
# ---- Escape, depósito, filtro, batería, cables ----
f=F((-.72,-.02,.88),(.20,.28,1.44)); cyl(f,(-.56,.155,1.010),(.02,.155,1.010),.066,.006,False,.018); [cyl(f,(x,.155,1.010),(x+.016,.155,1.010),.071,.003) for x in(-.50,-.05)]; f.path([(-.05,.155,.90),(-.02,.155,.93),(.02,.155,.985)],.026,.01); f.path([(-.54,.155,1.01),(-.62,.155,1.02),(-.645,.155,1.07),(-.645,.155,1.355)],.024,.012); [box(f,(x,.155,.935),(.010,.05,.035),.004) for x in(-.42,-.12)]
f.path([(-.645,.155,1.30),(-.645,.155,1.42)],.0185,.002,True); w_,(X,Y,Z)=f.win((-.72,.08,1.33),(-.56,.24,1.44)); cs,sn=math.cos(.5),math.sin(.5); u,v=(X+.673)*cs+(Z-1.362)*sn,-(X+.673)*sn+(Z-1.362)*cs; f.put(w_,np.maximum(np.hypot(u-.028,Y-.155)-.033,np.abs(v)-.0035),.003); f.cone((-.676,.13,1.360),(-.676,.18,1.360),.007,.007,.004)
o=f.mesh("Escape"); p,n=V(o),Nv(o); c=lerp(RUST*1.3,RUST2,ss(.35,.65,noise(p,16,4))); c=lerp(c,STEEL*.35,ss(.55,.75,noise(p,7,4))*.6); c=lerp(c,DARK*.35,ss(1.27,1.36,p[:,2])*.9); piece("Cuerpo",o,c,.86,.12,0,2600,(.5,420))
f=F((-.66,-.27,.88),(.12,.09,1.12)); box(f,(-.27,-.095,1.005),(.315,.135,.078),.045); [box(f,(x,-.095,1.005),(.013,.140,.083),.045,.003) for x in(-.44,-.10)]; cyl(f,(-.27,-.095,1.07),(-.27,-.095,1.102),.040,.004); [box(f,(-.27+.040*math.cos(a),-.095+.040*math.sin(a),1.090),(.006,.006,.012),.003,.003) for a in np.linspace(0,2*np.pi,9)[:-1]]; f.path([(.03,-.12,.96),(.085,-.14,.95),(.095,-.16,.86),(.095,-.20,.78)],.008,.004)
o=f.mesh("Deposito"); p,n=V(o),Nv(o); st=(np.abs(np.abs(p[:,0]+.27)-.17)<.017)*1.; cap=(p[:,2]>1.078)*1.; c,ro=enamel(p,n,RED*.62,.45*ss(1.03,1.09,p[:,2])+.15); c=lerp(c,DARK*1.4,np.maximum(st,cap)); stain=ss(.09,.02,np.abs(p[:,0]+.25+.03*noise(p,14,3)))*(p[:,1]<-.12)*(1-st); c=lerp(c,DARK*.7,stain*.7); ro=ro*(1-stain*.6); c,_,ro,me_=weather(p,n,c,ro*0,ro,ro*0,.7); piece("Cuerpo",o,c,ro,me_,0,2800)
f=F((.50,.02,.10),(.82,.36,.46)); box(f,(.66,.235,.225),(.115,.085,.095),.010); box(f,(.66,.235,.327),(.120,.090,.012),.006); [cyl(f,(.66+s*.07,.235,.33),(.66+s*.07,.235,.362),.014) for s in(-1,1)]
o=f.mesh("Bateria"); p=V(o); c=np.broadcast_to(DARK*1.0,p.shape); c=lerp(c,C(.24,.36,.30),ss(.40,.6,noise(p,30,3))*(p[:,2]>.335)); finish("Cuerpo",o,DARK*1.1,.6,.0,900,.8)
f=F((-.05,-.44,.0),(1.02,.34,.80),.0062 if not LOOK else .009); f.path([(.59,.235,.36),(.57,.20,.42),(.44,.12,.50),(.30,.18,.55),(.22,.20,.55)],.0085,.004); f.path([(.73,.235,.36),(.75,.20,.44),(.72,.09,.60),(.62,.05,.70)],.0085,.004)
an=np.linspace(0,2*np.pi*3.3,110); lay=an/(2*np.pi); coil=np.stack([.600+(.155+.012*np.sin(lay*9))*np.cos(an),-.255+(.090+.008*np.cos(lay*7))*np.sin(an),.142+lay*.026+.006*np.sin(an*2.3)],1); f.path(np.r_[[(.66,-.17,.74),(.80,-.20,.66),(.835,-.24,.40),(.80,-.25,.20)],coil,[(.80,-.30,.22),(.90,-.36,.13),(.96,-.40,.03)]],.0145,.003)
o=f.mesh("Cables"); finish("Cuerpo",o,RUBBER*1.7,.8,0,3000,.6)
# ---- Palanca de arranque ----
f=F((.12,-.42,.42),(.32,-.24,.90),.0048 if not LOOK else .0075); cyl(f,(.215,-.275,.520),(.215,-.352,.520),.036); cyl(f,(.215,-.345,.520),(.215,-.362,.520),.016); f.path([(.215,-.345,.520),(.215,-.352,.62),(.215,-.372,.745)],[.014,.012,.012],.006); cyl(f,(.215,-.370,.735),(.215,-.386,.850),.021,.004,False,.010)
o=f.mesh("Palanca"); p,n=V(o),Nv(o); grip=(p[:,2]>.738)*1.; c=lerp(np.broadcast_to(STEEL*.6,p.shape),RED*.9,grip); c=lerp(c,RUST,ss(.52,.68,noise(p,24,4))*(1-grip*.7)); c=lerp(c,DARK,ss(.55,.75,noise(p,12,3))*.5); piece("Palanca",o,c,.5,.5*(1-grip),0,900)
f=F((.12,-.33,.42),(.31,-.24,.64)); cyl(f,(.215,-.255,.520),(.215,-.300,.520),.062,.004); box(f,(.215,-.262,.520),(.085,.022,.10),.01); o=f.mesh("Base"); finish("Cuerpo",o,DARK*1.8,.6,.3,600,.5,.5)
# ---- Testigo: cristal con jaula ----
f=F((.40,-.10,1.00),(.62,.13,1.24),.0045 if not LOOK else .007); cyl(f,(.51,.01,1.005),(.51,.01,1.062),.044,.004); f.path(ring((.51,.01,1.115),.048,2),.0045,.003); [f.path([(.51+.048*math.cos(a),.01+.048*math.sin(a),1.05),(.51+.048*math.cos(a),.01+.048*math.sin(a),1.13),(.51+.030*math.cos(a),.01+.030*math.sin(a),1.172),(.51,.01,1.182)],.0042,.003) for a in np.linspace(0,2*np.pi,5)[:-1]]; o=f.mesh("Jaula"); finish("Cuerpo",o,DARK*1.6,.5,.4,1500,.4,.4)
f=F((.44,-.06,1.03),(.58,.08,1.18),.0045 if not LOOK else .007); f.cone((.51,.01,1.06),(.51,.01,1.135),.032,.030,.01); o=f.mesh("Cristal"); piece("Testigo",o,np.broadcast_to(C(.8,.5,.2),V(o).shape),.2,0,0,320,(0,600))
say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
if LOOK:
    bpy.ops.mesh.primitive_plane_add(size=40); g_=bpy.data.materials.new("suelo"); g_.use_nodes=True; next(x for x in g_.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(.09,.075,.055,1); bpy.context.object.data.materials.append(g_)
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.42,.48,.55,1); w.node_tree.nodes["Background"].inputs[1].default_value=.7
    def lamp(at,e,s): d=bpy.data.lights.new("l","AREA"); d.energy=e; d.size=s; o=bpy.data.objects.new("l",d); o.location=at; o.rotation_euler=(Vector((0,0,.5))-Vector(at)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    lamp((-2.2,-3,3),170,1.2); lamp((3,-1.5,1.6),50,1.2); sc.cycles.samples=40; sc.render.resolution_x,sc.render.resolution_y=1100,800; cam=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co); sc.camera=co; cam.lens=50
    for name,at,to in(("frente",(1.5,-3.1,1.75),(0,0,.58)),("radiador",(-2.9,-1.9,1.5),(-.05,0,.58)),("detras",(1.9,2.9,1.9),(0,0,.58)),("cuadro",(.62,-1.25,1.35),(.42,-.1,.84))):
        co.location=at; co.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/generador_{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
