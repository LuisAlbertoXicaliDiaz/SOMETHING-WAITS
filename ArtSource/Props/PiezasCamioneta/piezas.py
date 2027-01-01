"""Lo que le falta a la camioneta para arrancar (misión «La camioneta no arranca», Docs/design/MISIONES_SORPRESA.md): batería, manguera del radiador,
bidón de gasolina y el cargador de la garita, con su aguja, su testigo y las pinzas sueltas o puestas en la batería.
blender -b --python piezas.py -- [mirar] <carpeta de este archivo>    Sale en salida/PiezasCamioneta.bin y Art/Models/PiezasCamioneta/.
Metros; x derecha, y fondo, z arriba (Unity: x, z, y). Cada pieza tiene el origen en el centro de su base; la aguja, en su eje; la manguera, en su centro."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,numpy as np
from mathutils import Vector,Matrix
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print("[PIEZAS %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); H=.0032 if LOOK else .0022; PIECES=[]; TUF=[]; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; STRIP=.004; NAME="PiezasCamioneta"; CAGE,RAY,AOD=.004,.011,.09
# Dónde está cada pieza mientras se modela: separadas, para que no se den sombra. En el juego cada una sale de su origen.
BA,MA,BI,CA=(0,0,0),(.55,0,.08),(1.1,0,0),(1.7,0,0); PIN=(1.7+.085,-.1145,.196); SU,PU=(2.5,0,0),(3.3,0,0)
JO=dict(Bateria=BA,Manguera=MA,Bidon=BI,Cargador=CA,Aguja=PIN,Testigo=CA,PinzasSueltas=SU,PinzasPuestas=PU); WEIGHT={"Bateria":1.3,"Cargador":1.3,"Esfera":2.}
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1)); bell=lambda x,c,w:np.exp(-((x-c)/w)**2)
_c=open(HERE_+"/../Camioneta/camioneta.py",encoding="utf8").read(); exec(_c[_c.index("def V(o)"):_c.index("def poly(P")]); exec(_c[_c.index("def piece("):_c.index("def paint(p,n)")]); exec(_c[_c.index("def finish("):_c.index("# ================= Carrocería")]); exec(_c[_c.index("def bx(f"):_c.index("f=F((-1.02,2.20")])
_g=open(HERE_+"/../Generador/generador.py",encoding="utf8").read(); exec(_g[_g.index("def F(lo"):_g.index("# ---- Patín")])
OCHRE,CREAM2,RED,BLUE,LEAD,COPPER=C(.46,.25,.022),C(.50,.46,.35),C(.40,.022,.014),C(.018,.060,.20),C(.30,.30,.31),C(.42,.17,.065)
def at(o,*p): return tuple(np.asarray(o,float)+np.asarray(p,float))
def bar(u,v,cx,cz,hx,hz): return (np.abs(u-cx)<hx)&(np.abs(v-cz)<hz)
def dirty(p,n,c,ro,k=1.):
    """Polvo arriba, mugre en los rincones y roces: cosas usadas, no abandonadas bajo la lluvia."""
    g=noise(p,9,4); f=noise(p,46,4); up=ss(.55,.95,n[:,2])*ss(.38,.66,g*.6+f*.4)*.55*k; c=lerp(c,DIRT*1.2,up); gr=ss(.56,.74,noise(p,15,4))*.45*k; c=c*(1-gr*.6)[:,None]; return c,np.clip(ro+up*.35+gr*.1,0,1)
# ================= Batería: 25 x 18 x 21 cm =================
f=F(at(BA,-.14,-.11,-.01),at(BA,.14,.11,.27)); box(f,at(BA,0,0,.083),(.120,.085,.083),.008); box(f,at(BA,0,0,.006),(.124,.089,.010),.004)
for s in(-1,1):
    for k in range(7): box(f,at(BA,-.090+k*.030,s*.0855,.070 if s>0 else .041),(.0045,.0035,.052 if s>0 else .023),.002,.002)                                                        # nervios de la caja
    box(f,at(BA,s*.121,0,.075),(.004,.055,.060),.003,.002)
box(f,at(BA,0,0,.176),(.1245,.0895,.0125),.005,.002); box(f,at(BA,0,.020,.192),(.108,.046,.008),.005,.003)
for k in range(6): cyl(f,at(BA,-.0825+k*.033,.020,.196),at(BA,-.0825+k*.033,.020,.208),.0118,.0015,False,.0025); box(f,at(BA,-.0825+k*.033,.020,.209),(.0085,.0016,.003),.001,.001,True)   # tapones
o=f.mesh("Bateria"); p,n=V(o)-np.array(BA),Nv(o); lid=ss(.1615,.1645,p[:,2]); cap=np.zeros(len(p))
for k in range(6): cap=np.maximum(cap,ss(.0135,.0122,np.hypot(p[:,0]+.0825-k*.033,p[:,1]-.020))*(p[:,2]>.1995))
c=np.broadcast_to(DARK*1.15,p.shape)*(.85+.3*noise(p,30,3))[:,None]; c=lerp(c,OCHRE*(.8+.35*noise(p,18,3))[:,None],lid); c=lerp(c,DARK*1.3,cap); ro=.50+.1*noise(p,40,3)
fr=(p[:,1]<-.083)*ss(.95,.5,np.abs(n[:,2])); lab=fr*(np.abs(p[:,0])<.095)*(np.abs(p[:,2]-.108)<.033); u,v=p[:,0],p[:,2]-.108; c=lerp(c,CREAM2*(.85+.25*noise(p,60,3))[:,None],lab); band=lab*(np.abs(v-.020)<.0115); c=lerp(c,RED*1.1,band)
txt=np.zeros(len(p),bool)                                                                                                                   # «12 V», el rayo y dos renglones
for cx,cz,hx,hz in((-.070,-.010,.0028,.013),(-.046,.0015,.0085,.0024),(-.0390,-.0045,.0024,.0065),(-.046,-.0105,.0085,.0024),(-.0530,-.0165,.0024,.0060),(-.046,-.0215,.0085,.0024),(.056,-.004,.030,.0018),(.052,-.011,.026,.0018),(.058,-.018,.032,.0018)): txt|=bar(u,v,cx,cz,hx,hz)
txt|=(np.abs(np.abs(u+.013)-(.0035+(v+.0235)*.36))<.0026)&(v>-.0235)&(v<.0035)
c=lerp(c,DARK*.6,lab*(1-band)*txt); sg=(bar(u,v,-.080,.020,.0085,.0022)|bar(u,v,.080,.020,.0085,.0022)|bar(u,v,-.080,.020,.0022,.0085)); c=lerp(c,CREAM2,band*sg)
peel=lab*ss(.60,.66,noise(p,24,4)*.55+.45*ss(.060,.100,np.abs(u))+.10*ss(.015,.033,np.abs(v))); c=lerp(c,DARK*1.2,peel); acid=ss(.045,.012,np.minimum(np.hypot(p[:,0]+.082,p[:,1]+.055),np.hypot(p[:,0]-.082,p[:,1]+.055)))*ss(.42,.60,noise(p,60,4))*lid; c=lerp(c,C(.30,.42,.36),acid*.9); c,ro=dirty(p,n,c,ro,.8); piece("Bateria",o,c,np.clip(ro+acid*.3,0,1),0,0,3600,(.15,700))
f=F(at(BA,-.11,-.085,.17),at(BA,.11,-.025,.235),.0018 if not LOOK else .003)
for s in(-1,1): cyl(f,at(BA,s*.082,-.055,.183),at(BA,s*.082,-.055,.196),.0165,.002); f.cone(at(BA,s*.082,-.055,.19),at(BA,s*.082,-.055,.2145),.0100,.0088,.002)
o=f.mesh("Bornes"); p,n=V(o)-np.array(BA),Nv(o); base=(p[:,2]<.1972)*1.; c=lerp(np.broadcast_to(LEAD,p.shape),np.where((p[:,0]<0)[:,None],RED,BLUE),base); c=lerp(c,C(.34,.46,.40),ss(.52,.66,noise(p,70,4))*.6*(1-base)); piece("Bateria",o,c,.45+.2*base,.7*(1-base),0,520)
f=F(at(BA,-.135,-.03,.15),at(BA,.135,.10,.30)); f.path([at(BA,-.124,.045,.182),at(BA,-.120,.052,.222),at(BA,-.085,.060,.244),at(BA,.085,.060,.244),at(BA,.120,.052,.222),at(BA,.124,.045,.182)],[.005,.005,.0065,.0065,.005,.005],.004); o=f.mesh("Asa"); finish("Bateria",o,RUBBER*1.6,.8,0,620,.25); say("batería")
# ================= Manguera del radiador: dos codos y sus abrazaderas =================
# En la camioneta: del bloque (0,10 · 1,88 · 0,90) a la boca del radiador (-0,15 · 2,12 · 0,87); el centro, en (-0,025 · 2,00 · 0,93).
P_=np.array([(.125,-.125,-.045),(.122,-.108,-.012),(.100,-.075,.032),(.050,-.030,.052),(-.010,.018,.050),(-.065,.060,.040),(-.105,.090,.010),(-.123,.108,-.028),(-.126,.118,-.065)]); t_=np.linspace(0,1,len(P_)); q_=np.linspace(0,1,70); Q_=np.stack([np.interp(q_,t_,P_[:,i]) for i in range(3)],1)
for _ in range(14): Q_[1:-1]=.5*Q_[1:-1]+.25*(Q_[:-2]+Q_[2:])
Q_=Q_+np.array(MA); L_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(Q_,axis=0),axis=1))]; L_/=L_[-1]; rad=.0290+.0011*np.sin(L_*2*np.pi*26)*ss(.10,.16,L_)*ss(.90,.84,L_)
f=F(at(MA,-.18,-.18,-.12),at(MA,.18,.18,.11)); f.path(Q_,rad,.0012)
for e,a,b in((Q_[0],Q_[0],Q_[4]),(Q_[-1],Q_[-1],Q_[-5])): d=(b-a)/np.linalg.norm(b-a); cyl(f,e-d*.050,e+d*.002,.06,.001,True); cyl(f,e-d*.045,e+d*.034,.0225,.002,True)
o=f.mesh("Manguera"); p,n=V(o),Nv(o); k=np.argmin(((p[:,None]-Q_[None])**2).sum(2),1); l=L_[k]; r=np.linalg.norm(p-Q_[k],axis=1); c=np.broadcast_to(RUBBER*1.5,p.shape)*(.75+.5*noise(p,26,3))[:,None]; rib=ss(.0288,.0302,r)*ss(.10,.16,l)*ss(.90,.84,l); c=lerp(c,RUBBER*3.0,rib*.45)
s_=(np.abs(l-.5)<.13)*1.; c=lerp(c,CREAM2*.75,(np.abs(l-.5)<.10)*ss(.35,.8,n[:,2])*ss(.62,.50,noise(p,30,4))*((np.abs(l-.5)<.085)*(np.sin(l*260)>-.35))*.8); c=lerp(c,C(.02,.02,.02),(r<.0245)*.8); c,ro=dirty(p,n,c,.72+.1*noise(p,40,3),.8); piece("Manguera",o,c,ro,0,0,2600,(.25,500))
f=F(at(MA,-.19,-.19,-.12),at(MA,.19,.19,.11),.0018 if not LOOK else .003)
for i,j in((5,8),(-6,-9)):
    c_=Q_[i]; d=Q_[j]-Q_[i]; d/=np.linalg.norm(d); cyl(f,c_-d*.0075,c_+d*.0075,.0345,.001,False,.0012); cyl(f,c_-d*.02,c_+d*.02,.0275,.0006,True); up=np.cross(d,C(0,0,1)); up/=np.linalg.norm(up); side=np.cross(d,up); hd=c_-side*.0372 if (c_-side*.0372)[2]>c_[2] else c_+side*.0372; cyl(f,hd-up*.013,hd+up*.013,.0062,.002); cyl(f,hd+up*.013,hd+up*.019,.0078,.001)
o=f.mesh("Abrazaderas"); p,n=V(o),Nv(o); c=lerp(np.broadcast_to(STEEL*.95,p.shape),RUST*1.5,ss(.56,.70,noise(p,38,4))*.8); piece("Manguera",o,c,.35+.3*noise(p,40,3),.85,0,1200); say("manguera")
# ================= Bidón de 20 litros: 35 x 16 x 47 cm =================
f=F(at(BI,-.20,-.10,-.01),at(BI,.20,.10,.50),H*1.25); box(f,at(BI,0,0,.205),(.170,.078,.205),.030,.006)
w_,(X,Y,Z)=f.win(at(BI,-.2,-.1,.33),at(BI,.2,.1,.5)); X=X-BI[0]; slope_=lambda X,Z:X*.34+(Z-.452)*.94; f.D[w_]=np.maximum(f.D[w_],np.broadcast_to(slope_(X,Z),f.D[w_].shape))
for s in(-1,1):
    w_,(X,Y,Z)=f.win(at(BI,-.2,-.1,0),at(BI,.2,.1,.5)); X=X-BI[0]; d1=np.abs((X*.78+(Z-.20)*.63))-.0085; d2=np.abs((X*.78-(Z-.20)*.63))-.0085; zone=np.maximum(np.abs(X)-.118,np.abs(Z-.200)-.145); g_=np.maximum(np.maximum(np.minimum(d1,d2),zone),np.maximum(np.abs(Y-s*.078)-.0055,-1)); f.put(w_,g_.astype(np.float32),.006)   # la X estampada
    rim=np.maximum(np.abs(np.maximum(np.abs(X)-.140,np.abs(Z-.200)-.165))-.006,np.abs(Y-s*.078)-.0035); f.put(w_,np.broadcast_to(rim,f.D[w_].shape).astype(np.float32),.005)
w_,(X,Y,Z)=f.win(at(BI,-.2,-.02,-.01),at(BI,.2,.02,.5)); X=X-BI[0]; a_,b_=np.abs(X)-.1455,np.abs(Z-.2055)-.1785; f.put(w_,np.maximum(np.maximum(np.sqrt(np.maximum(a_,0)**2+np.maximum(b_,0)**2)+np.minimum(np.maximum(a_,b_),0)-.0290,np.abs(Y)-.0034),slope_(X,Z)-.004).astype(np.float32),.003)
for y in(-.046,0,.046): f.path([at(BI,-.122,y,.396),at(BI,-.113,y,.464),at(BI,-.090,y,.474),at(BI,.030,y,.448),at(BI,.048,y,.436),at(BI,.052,y,.400)],.0088,.006)
cyl(f,at(BI,.108,0,.385),at(BI,.128,0,.440),.029,.006); cyl(f,at(BI,.124,0,.430),at(BI,.1305,0,.449),.0345,.002)
box(f,at(BI,.082,0,.452),(.012,.020,.010),.004,.004); f.path([at(BI,.131,-.018,.452),at(BI,.100,-.018,.466),at(BI,.072,-.018,.452)],.0048,.003); f.path([at(BI,.131,.018,.452),at(BI,.100,.018,.466),at(BI,.072,.018,.452)],.0048,.003)
o=f.mesh("Bidon"); p,n=V(o)-np.array(BI),Nv(o); x,y,z=p[:,0],np.abs(p[:,1]),p[:,2]; ed=.55*ss(.150,.172,np.abs(x))+.45*ss(.05,.0,z)+.5*ss(.080,.0835,y)+.4*ss(.425,.455,z); c,ro=enamel(p*[1.9,1.9,1.9],n,RED*.95,ed*.8,1.)
lab=(p[:,1]<-.07)*(np.abs(z-.372+x*.0)<.018)*(np.abs(x+.02)<.085); u,v=x+.02,z-.372; c=lerp(c,CREAM2,lab*ss(.66,.56,noise(p,34,4))); let=np.zeros(len(p),bool)
for i,ch in enumerate("20L"):
    a,b=u+.030-i*.026-(.008 if i==2 else 0),v
    if ch=="2": let|=bar(a,b,0,.0095,.0075,.002)|bar(a,b,.0065,.005,.002,.005)|bar(a,b,0,0,.0075,.002)|bar(a,b,-.0065,-.005,.002,.005)|bar(a,b,0,-.0095,.0075,.002)
    if ch=="0": let|=bar(a,b,0,.0095,.0075,.002)|bar(a,b,0,-.0095,.0075,.002)|bar(a,b,-.0065,0,.002,.0105)|bar(a,b,.0065,0,.002,.0105)
    if ch=="L": let|=bar(a,b,-.0055,0,.002,.0105)|bar(a,b,.001,-.0095,.0075,.002)
c=lerp(c,DARK*.7,lab*let); capm=ss(.046,.040,np.hypot(x-.126,z-.440))*(y<.036)*(x>.085); c=lerp(c,STEEL*.55,capm*.9); spill=ss(.03,.008,np.abs(x-.150+.012*noise(p,20,3)))*ss(.10,.30,z)*(1-capm); c=lerp(c,DARK*.6,spill*.55); ro=ro*(1-spill*.45); c,ro=dirty(p,n,c,ro,1.); piece("Bidon",o,c,ro,capm*.6,0,5200,(.2,420)); say("bidón")
# ================= Cargador de la garita: 32 x 20 x 27 cm =================
f=F(at(CA,-.18,-.15,-.01),at(CA,.18,.13,.34)); box(f,at(CA,0,0,.135),(.155,.098,.118),.012); box(f,at(CA,0,-.0985,.135),(.142,.004,.105),.003,.002); [cyl(f,at(CA,sx*.125,sy*.072,0),at(CA,sx*.125,sy*.072,.022),.014,.002) for sx in(-1,1) for sy in(-1,1)]
for s in(-1,1):
    for k in range(7): box(f,at(CA,s*.155,0,.085+k*.0165),(.006,.060,.0032),.001,.001,True)
f.path([at(CA,-.085,0,.250),at(CA,-.083,0,.288),at(CA,-.060,0,.302),at(CA,.060,0,.302),at(CA,.083,0,.288),at(CA,.085,0,.250)],[.006,.006,.0095,.0095,.006,.006],.003)
ox,oz=.085-.0,.196; box(f,at(CA,ox-.0,-.101,oz+.012),(.0525,.010,.040),.004,.002); box(f,at(CA,ox,-.112,oz+.012),(.0465,.012,.034),.003,.001,True)                            # ventana del reloj
cyl(f,at(CA,-.085,-.098,.190),at(CA,-.085,-.116,.190),.024,.002); box(f,at(CA,-.085,-.120,.190),(.0045,.010,.021),.003,.002); [cyl(f,at(CA,x,-.098,.078),at(CA,x,-.114,.078),.0135,.002) for x in(-.050,.010)]; box(f,at(CA,-.110,-.101,.078),(.014,.008,.011),.003); box(f,at(CA,-.110,-.110,.082),(.008,.006,.005),.002)
cyl(f,at(CA,-.022,-.098,.212),at(CA,-.022,-.108,.212),.013,.002); [cyl(f,at(CA,sx*.132,-.100,.135+sz*.094),at(CA,sx*.132,-.1055,.135+sz*.094),.005,.001) for sx in(-1,1) for sz in(-1,1)]
o=f.mesh("Cargador"); p,n=V(o)-np.array(CA),Nv(o); x,y,z=p[:,0],p[:,1],p[:,2]; fr=(y<-.0985)*1.; ed=.6*ss(.140,.154,np.abs(x))*ss(.10,.085,np.abs(y))*0+.35*ss(.235,.252,z)+.25*ss(.03,.0,z); c,ro=enamel(p*1.7,n,C(.060,.115,.105),ed,1.); me_=np.zeros(len(p)); c=lerp(c,CREAM2*.62*(.8+.35*noise(p,26,3))[:,None],fr*(z>.032)*(z<.238)*(np.abs(x)<.141))
c=lerp(c,DARK,fr*ss(.0535,.0520,np.abs(x-ox))*ss(.0410,.0395,np.abs(z-oz-.012))*(y<-.1025)); kn=ss(.026,.0245,np.hypot(x+.085,z-.190))*(y<-.1005); c=lerp(c,DARK*.9,kn); c=lerp(c,CREAM2,kn*(np.abs(x+.085)<.0016)*(z>.190)*(y<-.126)); c=lerp(c,RED,ss(.0155,.0140,np.hypot(x+.050,z-.078))*(y<-.1)); c=lerp(c,DARK*.8,ss(.0155,.0140,np.hypot(x-.010,z-.078))*(y<-.1)); c=lerp(c,DARK*.8,bar(x,z,-.110,.078,.0145,.0115)*(y<-.1)); gr=(z>.281)*1.; c=lerp(c,RUBBER*1.6,gr)
tx=np.zeros(len(p),bool); a=np.arctan2(x+.085,z-.190); r=np.hypot(x+.085,z-.190)
for k in range(5): tx|=(np.abs(a-(-1.2+k*.6))<.05)&(r>.029)&(r<.036)
for cx,cz,hx,hz in((-.050,.100,.0055,.0014),(-.050,.100,.0014,.0055),(.010,.100,.0055,.0014),(-.110,.100,.0100,.0013),(-.085,.143,.030,.0016),(-.085,.137,.022,.0013),(.085,.143,.040,.0016),(.085,.137,.030,.0013),(.085,.100,.046,.0012),(.085,.090,.046,.0012),(.085,.080,.036,.0012),(.085,.070,.042,.0012)): tx|=bar(x,z,cx,cz,hx,hz)
c=lerp(c,DARK*.6,fr*tx*(y>-.1045)*np.maximum(ss(.70,.62,noise(p,40,4)),(np.abs(z-.100)<.008)*(x<.03))); scr=fr*np.maximum.reduce([ss(.006,.005,np.hypot(x-sx*.132,z-.135-sz*.094)) for sx in(-1,1) for sz in(-1,1)]); c=lerp(c,STEEL*.7,scr); me_=me_+scr*.8; c,ro=dirty(p,n,c,ro,1.); piece("Cargador",o,c,ro*(1-kn*.2),me_,0,5200,(.15,600))
# Esfera del reloj, con la franja de «cargada» en verde
f=F(at(CA,.030,-.112,.160),at(CA,.140,-.092,.250),.0012 if not LOOK else .002); box(f,at(CA,ox,-.1008,oz+.012),(.0470,.0015,.0345),.0008,.001); o=f.mesh("Esfera",smooth=0); p,n=V(o)-np.array(CA),Nv(o); u,v=p[:,0]-ox,p[:,2]-oz+.012; r=np.hypot(u,v); an=np.degrees(np.arctan2(u,v)); c=np.broadcast_to(CREAM2*1.15,p.shape).copy(); arc=(r>.0405)&(r<.0455)&(np.abs(an)<52); c[arc&(an<-22)]=RED; c[arc&(an>=-22)&(an<18)]=OCHRE*1.2; c[arc&(an>=18)]=C(.05,.26,.06); c[(r>.0385)&(r<.0395)&(np.abs(an)<52)]=DARK*.6; c[(np.abs(((an+52)%13)-6.5)>5.9)&(r>.0345)&(r<.0395)&(np.abs(an)<53)]=DARK*.6; c[bar(u,v,-.004,.019,.0014,.0045)|bar(u,v,.004,.019,.0014,.0045)|bar(u,v,0,.0235,.004,.0012)]=DARK*.6; c=lerp(c,DIRT,ss(.45,.75,noise(p,30,4))*.4); piece("Cargador",o,c,.35,0,0,160,(.05,600))
# Aguja: origen en su eje; en reposo apunta hacia arriba (+z). Gira sobre y: -50° vacía, +40° cargada.
f=F((PIN[0]-.012,PIN[1]-.006,PIN[2]-.016),(PIN[0]+.012,PIN[1]+.006,PIN[2]+.050),.0009 if not LOOK else .0015); f.path([(PIN[0],PIN[1],PIN[2]-.008),(PIN[0],PIN[1],PIN[2]+.030)],[.0017,.0011],.0005); cyl(f,(PIN[0],PIN[1]-.0025,PIN[2]),(PIN[0],PIN[1]+.003,PIN[2]),.0052,.0008,False,.001); o=f.mesh("Aguja"); piece("Aguja",o,np.broadcast_to(C(.10,.012,.008),V(o).shape),.4,0,0,160)
f=F(at(CA,-.040,-.125,.195),at(CA,-.004,-.10,.230),.0012 if not LOOK else .002); f.ell(at(CA,-.022,-.108,.212),(.0095,.0085,.0095),.001); o=f.mesh("Testigo"); piece("Testigo",o,np.broadcast_to(C(.75,.70,.62),V(o).shape),.18,0,0,200,(0,600)); say("cargador")
# ================= Cables con pinzas =================
# La batería que se carga va a la derecha: su centro, a 0,34 m del cargador. Los bornes quedan en (0,34 ± 0,082 · -0,055 · 0,21).
def clamp(f,c_,d,op=.35):
    """Pinza de cocodrilo: dos brazos, muelle y dientes. c_ es la punta; d, hacia los mangos."""
    c_=np.asarray(c_,float); d=np.asarray(d,float); d/=np.linalg.norm(d); s=np.cross(d,C(0,0,1)); s=C(1,0,0) if np.linalg.norm(s)<.2 else s/np.linalg.norm(s); u=np.cross(s,d)
    for k in(-1,1): f.path([c_+u*k*.0035,c_+d*.018+u*k*.0095,c_+d*.045+u*k*.0075,c_+d*.060+u*k*.0100,c_+d*.108+u*k*.0235],[.0042,.0052,.0056,.0066,.0072],.002,False,1.); [box(f,c_+d*(.004+i*.006)+u*k*.0015,(.0022,.0022,.0022),.0006,.001) for i in range(3)]
    f.path([c_+d*.050-s*.0115,c_+d*.050+s*.0115],.0062,.002); return c_+d*.110+u*.0238
def cables(part,o_,tips):
    for (tip,d,bend),base,col,nm in zip(tips,((-.050,-.114,.078),(.010,-.114,.078)),(RED,DARK*1.1),("Roja","Negra")):
        tip=np.asarray(tip,float); d=np.asarray(d,float); d/=np.linalg.norm(d); s_=np.cross(d,C(0,0,1)); s_/=np.linalg.norm(s_); end=tip+d*.104+np.cross(s_,d)*.0226; b=C(*base); pts=np.array([b,b+C(0,-.028,-.004),b+C(.012,-.050,-.040)]+[C(*q) for q in bend]+[end+d*.035,end]); t_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pts,axis=0),axis=1))]; q_=np.linspace(0,t_[-1],90); W=np.stack([np.interp(q_,t_,pts[:,i]) for i in range(3)],1)
        for _ in range(22): W[1:-1]=.5*W[1:-1]+.25*(W[:-2]+W[2:])
        W[:,2]=np.maximum(W[:,2],.0062); W=W+np.array(o_); lo,hi=np.minimum(W.min(0),tip+o_)-.05,np.maximum(W.max(0),tip+o_)+.05; f=F(lo,hi,H); f.path(W,.0055,.002); cyl(f,W[0]+C(0,.004,0),W[0]-C(0,.016,0),.0095,.002); o=f.mesh("Cable"+nm); p,n=V(o),Nv(o); c=np.broadcast_to(col*.9,p.shape)*(.75+.45*noise(p,30,3))[:,None]; c,ro=dirty(p,n,c,.62,.7); piece(part,o,c,ro,0,0,1500)
        f=F(tip+o_-.13,tip+o_+.13,.0019 if not LOOK else .003); clamp(f,tip+o_,d); o=f.mesh("Pinza"+nm); p,n=V(o),Nv(o); far=(p-(tip+o_))@d; grip=ss(.060,.064,far); c=lerp(lerp(np.broadcast_to(COPPER*.8,p.shape),RUST,ss(.5,.68,noise(p,60,4))*.7),col,grip); piece(part,o,c,.45+.2*grip,.8*(1-grip),0,1100)
cables("PinzasPuestas",PU,[((.258,-.055,.206),(-.25,-.62,.74),[(.02,-.20,.012),(.12,-.235,.010),(.185,-.215,.10)]),((.422,-.055,.206),(.15,-.70,.70),[(.10,-.255,.010),(.27,-.285,.010),(.415,-.250,.08)])])
cables("PinzasSueltas",SU,[((.235,-.120,.012),(-.92,-.38,.06),[(.00,-.20,.010),(.06,-.235,.008)]),((.300,-.185,.012),(-.96,-.22,.06),[(.05,-.215,.008),(.12,-.245,.008)])]); say("pinzas")
say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
if LOOK:
    def group(part,to,turn=0):
        M=Matrix.Translation(Vector(to))@Matrix.Rotation(turn,4,"Z")@Matrix.Translation(-Vector(JO[part]))
        for pt,o,_ in PIECES:
            if pt==part: o.matrix_world=M
    bpy.ops.mesh.primitive_plane_add(size=14); g_=bpy.data.materials.new("suelo"); g_.use_nodes=True; next(x for x in g_.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(.10,.085,.065,1); bpy.context.object.data.materials.append(g_)
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.45,.50,.56,1); w.node_tree.nodes["Background"].inputs[1].default_value=.6
    def lamp(a,e,s,to): d=bpy.data.lights.new("l","AREA"); d.energy=e; d.size=s; o=bpy.data.objects.new("l",d); o.location=a; o.rotation_euler=(Vector(to)-Vector(a)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    lamp((-.9,-1.3,1.5),26,.5,(0,0,.1)); lamp((1.5,-.6,.8),9,.5,(0,0,.1)); lamp((.2,1.3,1.1),12,.6,(0,0,.1)); sc.cycles.samples=48; sc.render.resolution_x,sc.render.resolution_y=1100,760; cam=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co); sc.camera=co; cam.lens=60; cam.clip_start=.01
    far=(0,0,-9)
    def shot(name,show,a,to):
        for q in JO: group(q,far)
        for q,t,r in show: group(q,t,r)
        co.location=a; co.rotation_euler=(Vector(to)-Vector(a)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/PiezasCamioneta/{name}.png"; bpy.ops.render.render(write_still=True)
    shot("bateria",[("Bateria",(0,0,0),.35)],(.28,-.78,.52),(0,0,.105)); shot("manguera",[("Manguera",(0,0,.085),.2)],(.15,-.75,.52),(0,0,.07)); shot("bidon",[("Bidon",(0,0,0),.45)],(.35,-1.25,.62),(0,0,.225))
    sh=(-.16,0,0); tr=lambda q:(q,sh,0); ne=tuple(np.array(PIN)-np.array(CA)+np.array(sh)); shot("cargador_puesto",[tr("Cargador"),tr("Testigo"),("Aguja",ne,0),tr("PinzasPuestas"),("Bateria",(.18,0,0),0)],(.12,-1.30,.66),(.02,-.03,.12)); shot("cargador_suelto",[tr("Cargador"),tr("Testigo"),("Aguja",ne,0),tr("PinzasSueltas")],(-.35,-1.15,.60),(-.04,-.05,.11))
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
