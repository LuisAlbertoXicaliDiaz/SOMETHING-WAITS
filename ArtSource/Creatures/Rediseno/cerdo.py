"""The Butcher (criatura del bosque, usuario 2026-12-24): cuerpo enorme hecho de trozos cosidos, a cuatro patas, con una cara de cerdo puesta como una careta.
Se modela aquí entero, en su postura de reposo, y sale con el mismo formato que las demás (salida/Swine.bin y .json, texturas en Art/Creatures/Swine).
blender -b --python cerdo.py -- [mirar] <carpeta de este archivo>     («mirar»: solo láminas del modelo, sin hornear)"""
import sys,os,time,json,math; HERE_=sys.argv[-1]; sys.path.insert(0,HERE_)
import cuerpo; from util import *; import openvdb
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; NAME="Swine"; SIZE=int(os.environ.get("ATLAS","4096"))
T0=time.time(); say=lambda *a: print("[CERDO %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); R=np.random.default_rng(7); u=lambda v:np.asarray(v,float)/max(np.linalg.norm(v),1e-9)
# Blender: x a la derecha, y hacia delante, z arriba. Unity: (x, z, y).
ES=1.30; EO=np.array([0,.56,1.07]); EM=lambda p:EO+ES*np.asarray(p,float); EI=lambda p:(np.asarray(p,float)-EO)/ES   # la cabeza se modela derecha, en su propio espacio, y luego se coloca
B=dict(Hips=(0,-.50,.90),Spine=(0,-.26,.95),Chest=(0,.02,.98),Neck=(0,.26,1.00),Head=tuple(EM((0,-.075,-.075))),Jaw=tuple(EM((0,.005,-.120))),
 LeftUpperArm=(-.300,.13,.93),LeftForearm=(-.415,-.01,.52),LeftHand=(-.360,.175,.135),RightUpperArm=(.300,.13,.93),RightForearm=(.415,-.01,.52),RightHand=(.360,.175,.135),
 LeftThigh=(-.165,-.53,.84),LeftShin=(-.330,-.19,.47),LeftFoot=(-.290,-.62,.150),RightThigh=(.165,-.53,.84),RightShin=(.330,-.19,.47),RightFoot=(.290,-.62,.150))
NAMES=list(B); PAR=dict(Hips=None,Spine="Hips",Chest="Spine",Neck="Chest",Head="Neck",Jaw="Head",LeftUpperArm="Chest",LeftForearm="LeftUpperArm",LeftHand="LeftForearm",RightUpperArm="Chest",RightForearm="RightUpperArm",RightHand="RightForearm",LeftThigh="Hips",LeftShin="LeftThigh",LeftFoot="LeftShin",RightThigh="Hips",RightShin="RightThigh",RightFoot="RightShin")
# ---------- campo de distancias ----------
class Field:
    def __init__(s,lo,hi,h): s.lo=np.array(lo,float); s.h=h; s.n=np.ceil((np.array(hi)-lo)/h).astype(int)+1; s.D=np.full(s.n,.2,np.float32)
    def win(s,lo,hi):
        a=np.clip(np.floor((np.asarray(lo)-s.lo)/s.h).astype(int),0,s.n); b=np.clip(np.ceil((np.asarray(hi)-s.lo)/s.h).astype(int)+1,0,s.n)
        g=[(np.arange(a[i],b[i])*s.h+s.lo[i]).astype(np.float32).reshape([-1 if j==i else 1 for j in range(3)]) for i in range(3)]; return tuple(slice(a[i],b[i]) for i in range(3)),g
    def put(s,w,d,k,cut=False):
        c=s.D[w]
        if not c.size: return
        d=-d if cut else d; q=-1 if cut else 1; x=q*c; y=q*d; h=np.clip(.5+.5*(y-x)/k,0,1); s.D[w]=q*(y+(x-y)*h-k*h*(1-h))
    def cone(s,a,b,ra,rb=None,k=.02,cut=False,flat=1.):
        a=np.asarray(a,float); b=np.asarray(b,float); rb=ra if rb is None else rb; m=max(ra,rb)+k*1.5+.012; w,(X,Y,Z)=s.win(np.minimum(a,b)-m,np.maximum(a,b)+m); d=b-a; L=max(d@d,1e-12)
        t=np.clip(((X-a[0])*d[0]+(Y-a[1])*d[1]+(Z-a[2])*d[2])/L,0,1); s.put(w,np.sqrt((X-a[0]-d[0]*t)**2+(Y-a[1]-d[1]*t)**2+((Z-a[2]-d[2]*t)/flat)**2)-(ra+(rb-ra)*t),k,cut); return s
    def ell(s,c,r,k=.02,cut=False,rot=None):
        c=np.asarray(c,float); r=np.asarray(r,float); m=(max(r) if rot is not None else r)+k*1.5+.012; w,(X,Y,Z)=s.win(c-m,c+m); X=X-c[0];Y=Y-c[1];Z=Z-c[2]
        if rot is not None: M=np.array(Matrix(rot.to_matrix()) if hasattr(rot,"to_matrix") else rot).T; X,Y,Z=(M[i,0]*X+M[i,1]*Y+M[i,2]*Z for i in range(3))
        k0=np.sqrt((X/r[0])**2+(Y/r[1])**2+(Z/r[2])**2)+1e-6; k1=np.sqrt((X/r[0]**2)**2+(Y/r[1]**2)**2+(Z/r[2]**2)**2)+1e-6; s.put(w,k0*(k0-1)/k1,k,cut); return s
    def path(s,p,r,k=.01,cut=False,flat=1.):
        r=np.broadcast_to(r,len(p)); [s.cone(p[i],p[i+1],r[i],r[i+1],k,cut,flat) for i in range(len(p)-1)]; return s
    def at(s,p,D=None):
        D=s.D if D is None else D; q=np.clip((np.asarray(p)-s.lo)/s.h,0,s.n-1.001); i=q.astype(int); f=q-i; o=0
        for a in(0,1):
            for b in(0,1):
                for c in(0,1): o=o+D[i[:,0]+a,i[:,1]+b,i[:,2]+c]*(f[:,0] if a else 1-f[:,0])*(f[:,1] if b else 1-f[:,1])*(f[:,2] if c else 1-f[:,2])
        return o
    def grad(s,p,D=None): e=s.h; g=np.stack([s.at(p+np.eye(3)[i]*e,D)-s.at(p-np.eye(3)[i]*e,D) for i in range(3)],1); return g/np.maximum(np.linalg.norm(g,axis=1),1e-9)[:,None]
    def mesh(s,name,D=None,smooth=1):
        D=s.D if D is None else D; g=openvdb.FloatGrid(); g.background=.05; g.copyFromArray(np.clip(D,-.05,.05).astype(np.float32)); p,q=g.convertToQuads(isovalue=0.); v=p*s.h+s.lo; q=q.astype(int); a,b,c=v[q[:,0]],v[q[:,1]],v[q[:,2]]
        if ((np.cross(b-a,c-a)*s.grad(a,D)).sum(1)).mean()<0: q=q[:,::-1]
        me=bpy.data.meshes.new(name); me.from_pydata(v.tolist(),[],q.tolist()); me.polygons.foreach_set("use_smooth",np.ones(len(q),bool)); o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active=o
        if smooth: m=o.modifiers.new("s","SMOOTH"); m.factor=.5; m.iterations=smooth; n=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=n
        return o
LAT=np.random.default_rng(3).random((32,32,32))
def noise(p,sc,oct_=4):
    o=0;a=.5;t=0; p=np.asarray(p,float)
    for k in range(oct_):
        q=p*sc*2**k+k*7.3; i=np.floor(q).astype(int); f=q-i; f=f*f*(3-2*f); s_=0
        for x in(0,1):
            for y in(0,1):
                for z in(0,1): s_=s_+LAT[(i[:,0]+x)%32,(i[:,1]+y)%32,(i[:,2]+z)%32]*(f[:,0] if x else 1-f[:,0])*(f[:,1] if y else 1-f[:,1])*(f[:,2] if z else 1-f[:,2])
        o=o+a*s_; t+=a; a*=.5
    return o/t
b=lambda n:np.array(B[n],float)

b=lambda n:np.array(B[n],float)
def surf(F_,pts,off=0.,it=6):
    """Pega unos puntos a la superficie de un campo."""
    p=np.array(pts,float)
    mid=(p*0 if F_.lo[2]<-.1 else np.c_[p[:,0]*0,p[:,1],p[:,0]*0+.84])
    for _ in range(it+6):
        G_=F_.grad(p); far=np.linalg.norm(G_,axis=1)<.5; c_=p-mid; G_[far]=c_[far]/np.maximum(np.linalg.norm(c_[far],axis=1),1e-6)[:,None]; p=p-G_*(F_.at(p)-off)[:,None]*.9
    return p
def onto(F_,pts,off=0.,n=10): # línea pegada a la superficie, con más puntos
    p=np.asarray(pts,float); s_=np.linspace(0,len(p)-1,n); return surf(F_,np.stack([np.interp(s_,range(len(p)),p[:,i]) for i in range(3)],1),off)
# ---------- cuerpo: enorme y blando, hecho de trozos ----------
H=.006 if LOOK else .0040
f=Field((-.62,-1.00,-.02),(.62,.66,1.36),H)
f.ell((0,-.48,.885),(.215,.165,.185)); f.ell((0,-.20,.835),(.300,.350,.275),.09); f.ell((0,-.24,.655),(.225,.250,.150),.10)                       # grupa, tripa, bolsa colgante
f.ell((0,.07,.945),(.265,.265,.235),.08); f.ell((0,.10,1.090),(.200,.210,.115),.09); f.ell((0,.27,.955),(.180,.120,.150),.07)                          # pecho, joroba, papo
f.cone((0,.22,1.00),(0,.47,.985),.150,.120,.06)
for s in(-1,1):
    f.ell((s*.115,-.545,.845),(.110,.095,.130),.05); f.ell((s*.200,.10,1.030),(.105,.120,.090),.06); f.cone((s*.24,.12,.99),(s*.07,.40,1.02),.070,.060,.06)
    side="Left" if s<0 else "Right"; S,E,W=b(side+"UpperArm"),b(side+"Forearm"),b(side+"Hand"); d=E-S
    f.ell(S+[s*.012,0,.004],(.108,.112,.118),.06); f.cone(S,E,.094,.066,.05); f.ell(S+d*.50+[s*.006,-.034,-.012],(.056,.062,.125),.05,rot=Vector(d).to_track_quat("Z","Y")); f.ell(E+[s*.006,-.018,0],(.050,.052,.054),.03)
    f.cone(E,W,.063,.040,.04); f.ell(E+(W-E)*.30+[s*.012,.006,0],(.056,.058,.110),.04,rot=Vector(W-E).to_track_quat("Z","Y"))
    T,K,F=b(side+"Thigh"),b(side+"Shin"),b(side+"Foot"); f.cone(T,K,.138,.080,.06); f.ell(T+(K-T)*.45+[s*.030,-.01,-.045],(.082,.092,.155),.06,rot=Vector(K-T).to_track_quat("Z","Y")); f.ell(K+[0,.022,.006],(.064,.056,.066),.035)
    f.cone(K,F,.070,.038,.045); f.ell(K+(F-K)*.32+[0,-.030,.016],(.058,.058,.125),.045,rot=Vector(F-K).to_track_quat("Z","Y")); f.ell(F+[0,-.036,-.004],(.032,.036,.042),.025)
    bl=np.array([F[0]+s*.014,F[1]+.185,.036]); f.cone(F+[0,.006,-.010],bl,.040,.034,.03); f.ell(bl,(.060,.048,.028),.025)
    for i in range(5): x=(i-2)*.0255*s*-1; l=(.066 if i==0 else .056-.005*i); a=bl+[x,.028,-.006]; f.path([a,a+[x*.12,l*.55,.006],a+[x*.2,l,-.012]],[.0185 if i==0 else .0135,.0155 if i==0 else .0118,.0128 if i==0 else .0095],.008)
# pliegues de grasa: surcos que rodean los costados y cuelgan hacia abajo
for y,z0,z1,ph in((-.375,1.00,.62,.05),(-.245,1.03,.52,.03),(-.105,1.06,.56,-.02),(.215,1.00,.74,.04)):
    for s in(-1,1):
        t_=np.linspace(0,1,14); ang=np.radians(28+112*t_); p=np.stack([s*.36*np.sin(ang),y+ph*np.sin(t_*np.pi)+.012*np.sin(t_*9+y*30),.86+.36*np.cos(ang)],1); f.path(surf(f,p,.004),.010+.010*np.sin(t_*np.pi),.040,cut=True)
for s,q in((-1,"Left"),(1,"Right")):                                                 # muñecas y rodillas estranguladas por la grasa
    for A_1,A_2,k_,r_ in((q+"Forearm",q+"Hand",.80,.075),(q+"UpperArm",q+"Forearm",.86,.10),(q+"Shin",q+"Foot",.78,.08)):
        P_,Q_=b(A_1),b(A_2); c_=P_+(Q_-P_)*k_; ax=u(Q_-P_); e1=u(np.cross(ax,[0,1,.2])); e2=np.cross(ax,e1); an=np.linspace(0,2*np.pi,19); ring=surf(f,c_+r_*(np.cos(an)[:,None]*e1+np.sin(an)[:,None]*e2),.003); f.path(ring,.0055,.016,cut=True)
for i in range(9): y=-.36+i*.066; p=surf(f,[(0,y,1.25)],0); f.ell(p[0]-[0,0,.004],(.017,.022,.014),.030)   # vértebras, apenas
# mano izquierda, humana
W=b("LeftHand"); pm=W+[0,.105,-.080]; f.cone(W,pm,.040,.040,.03); f.ell(pm,(.066,.072,.031),.028); KN=[]
for i,(x,l,a) in enumerate(((-.050,.110,-17),(-.017,.132,-5),(.018,.126,6),(.051,.100,18))):
    d=np.array([math.sin(math.radians(a)),math.cos(math.radians(a)),0]); a0=pm+[x,.048,.002]; p=[a0,a0+d*l*.36+[0,0,.030],a0+d*l*.72+[0,0,.010],a0+d*l+[0,0,-.030]]; f.path(p,[.0195,.0180,.0155,.0115],.009); f.ell(p[1],(.0195,.0190,.0180),.008); KN.append((p[3],u(p[3]-p[2])))
a0=pm+[.054,-.024,.0]; p=[a0,a0+[.044,.036,.012],a0+[.066,.082,-.016]]; f.path(p,[.0230,.0195,.0130],.012); KN.append((p[2],u(p[2]-p[1])))
# mano derecha: pata de cerdo, más larga de lo que debería, cosida a la muñeca
W=b("RightHand"); f.cone(W+[0,-.02,.05],W+[0,.055,-.030],.044,.056,.04)
for q in(-1,1): f.path([W+[q*.024,.050,-.030],W+[q*.038,.105,-.082]],[.044,.038],.02); f.ell(W+[q*.040,.128,-.098],(.0370,.074,.040),.012); f.ell(W+[q*.044,-.030,-.040],(.017,.020,.030),.012)
f.ell(W+[0,.160,-.095],(.0060,.095,.070),.007,cut=True)
f.D=np.maximum(f.D,(.000-(np.arange(f.n[2])*f.h+f.lo[2]))[None,None,:].astype(np.float32))
WD=surf(f,[(-.33,.045,.90)])[0]; WN=f.grad(WD[None])[0]; f0=Field(f.lo,f.lo+(f.n-1)*f.h,f.h); f0.D=f.D.copy(); f.ell(WD-WN*.004,(.050,.082,.070),.010,cut=True)
say("campo del cuerpo",f.n); body=f.mesh("Cuerpo")
# ---------- cabeza: la careta ----------
hh=.0026 if LOOK else .0016
g=Field((-.31,-.24,-.33),(.31,.24,.29),hh)
g.ell((0,-.060,.045),(.118,.120,.135),.03); g.ell((0,.020,.075),(.106,.062,.070),.04); g.cone((0,.010,.085),(0,.082,-.088),.086,.070,.05)            # cráneo de dentro, frente y tabique ancho
for s in(-1,1):
    g.ell((s*.066,.000,-.050),(.060,.074,.092),.045); g.ell((s*.050,.020,-.128),(.046,.062,.048),.035); g.path([(s*.020,.090,.080),(s*.056,.082,.086),(s*.098,.040,.070)],[.010,.014,.010],.030)
g.cone((0,.040,-.060),(0,.108,-.120),.074,.043,.050)
ro=Matrix.Rotation(math.radians(-6),3,"X"); g.ell((0,.140,-.129),(.0550,.012,.0340),.009,rot=ro); g.path([(.0495*math.cos(a),.147,-.129+.0290*math.sin(a)) for a in np.linspace(0,2*np.pi,25)],.0066+.0016*np.sin(np.arange(25)*2.1),.005)
for s in(-1,1): g.ell((s*.0245,.160,-.127),(.0125,.032,.0115),.006,cut=True,rot=ro)
g.cone((0,-.050,-.050),(0,-.085,-.205),.104,.112,.04)                                 # el cuello de la careta
for i in range(6): z=-.052-i*.0105; q=onto(g,[(-.052+.003*i,.09,z+.014),(-.028,.13,z+.002),(0,.14,z),(.028,.13,z+.002),(.052-.003*i,.09,z+.014)],-.001,11); g.path(q,.0060*np.sin(np.linspace(.15,np.pi-.15,11))+.0006,.006); g.path(q+[0,.004,-.0068],.0040,.004,cut=True)   # arrugas de la jeta
for s in(-1,1):                                                                       # bolsas y surcos que cuelgan
    g.path(onto(g,[(s*.030,.11,.020),(s*.050,.10,-.030),(s*.068,.08,-.085),(s*.060,.06,-.140)],.002,14),.0045,.016,cut=True); g.path(onto(g,[(s*.070,.09,.010),(s*.094,.05,-.030),(s*.100,.02,-.090)],.002,12),.0035,.014,cut=True)
    for k in range(3): g.path(onto(g,[(s*.012,.11,.120-.016*k),(s*.050,.10,.127-.016*k),(s*.085,.05,.112-.015*k)],.001,10),.0024,.008,cut=True)
g.path([(.010,.166,-.118),(.004,.166,-.108),(.007,.160,-.094)],[.0016,.0034,.0016],.002,cut=True)   # la jeta, partida
rw=np.random.default_rng(11)
for _ in range(46):                                                                   # verrugas y bultos
    a=rw.uniform(-1.25,1.25); c=surf(g,[(.10*math.sin(a),.10*math.cos(a),rw.uniform(-.12,.13))])[0]; r_=rw.uniform(.0022,.0058); g.ell(c,(r_,r_,r_*1.1),.004)
# ojos: dos agujeros
EY={}
for s in(-1,1):
    c=surf(g,[(s*.084,.14,.030)])[0]; EY[s]=c; an=np.linspace(0,2*np.pi,25); tl=s*.24; g.ell(c+[s*.002,.016,-.002],(.034,.030,.026),.026,cut=True); c=surf(g,[c+[0,.02,0]])[0]; EY[s]=c; ex=np.stack([np.cos(an)*.0205,np.zeros(25),np.sin(an)*.0135*(1+.18*np.cos(an)*s)],1); ex=np.stack([ex[:,0]*math.cos(tl)-ex[:,2]*math.sin(tl),ex[:,1],ex[:,0]*math.sin(tl)+ex[:,2]*math.cos(tl)],1); rim=surf(g,c+ex*1.22,.0005); g.path(rim,.0026+.0012*np.sin(np.arange(25)*1.9),.008); g.path(onto(g,[c+np.array(q_)*[s,1,1] for q_ in((-.030,.02,.004),(-.012,.02,.019),(.012,.02,.025),(.036,.01,.016))],.001,12),.0072*np.sin(np.linspace(.2,np.pi-.2,12)),.010); g.path(onto(g,[c+np.array(q_)*[s,1,1] for q_ in((-.024,.02,-.014),(.0,.02,-.023),(.026,.01,-.014))],.001,10),.0050,.009)
    M_=Matrix.Rotation(-tl,3,"Y")
    g.ell(c+[0,-.012,0],(.0195,.050,.0128),.005,cut=True,rot=M_); g.ell(c+[0,-.040,0],(.029,.036,.025),.006,cut=True)
# boca: pequeña y cerrada bajo la jeta; se abre entera cuando ataca
ZL=lambda y:np.interp(y,[-.045,-.030,.01,.06,.11,.150,.175],[-.40,-.150,-.146,-.158,-.170,-.176,-.177])
XX,YY,ZZ=[(np.arange(g.n[i])*g.h+g.lo[i]).astype(np.float32).reshape([-1 if j==i else 1 for j in range(3)]) for i in range(3)]
g.D=np.maximum(g.D,np.where((YY>-.045),(ZL(YY.ravel()).reshape(YY.shape).astype(np.float32)+.0010*np.sin(XX*260)-ZZ)*.85,-.2)+np.where(np.abs(XX)>.2,.0,.0)); g.ell((0,.062,-.172),(.036,.088,.027),.006,cut=True); g.ell((0,-.03,-.130),(.034,.05,.04),.02,cut=True)
g0=Field(g.lo,g.lo+(g.n-1)*g.h,g.h); g0.D=g.D.copy()                               # la piel antes de rajarla
# jirones del cuello
rng=np.random.default_rng(5)
for i in range(26):
    a=i/26*2*np.pi+rng.normal(0,.05); ca,sa=math.cos(a),math.sin(a)
    if sa>.50: continue                                                                # delante cae la quijada
    p0=np.array([.112*ca,-.085+.108*sa,-.196]); l=rng.uniform(.050,.115); dn=u([ca*.45,sa*.45,-1]); g.path([p0+[0,0,.02],p0+dn*l*.5,p0+dn*l+[ca*.012,sa*.012,.004]],[.017,.0105,.0016],.008)
g.cone((0,-.10,-.30),(0,-.075,-.110),.103,.092,.004,cut=True)                          # hueca por abajo: ahí entra el cuello
def ears(g):
    for s in(-1,1):
        base=np.array([s*.078,-.045,.140]); torn=s>0; out=[base,base+[s*.045,.008,.030],base+[s*.092,.017,.050],base+[s*.136,.026,.060],base+[s*.178,.035,.058]]; wd=[.040,.066,.068,.046,.005]; n=90; t=np.linspace(0,4,n); C=np.stack([np.interp(t,range(5),[o[i] for o in out]) for i in range(3)],1); w=np.interp(t,range(5),wd); 
        for _ in range(60): C[1:-1]=(C[:-2]+2*C[1:-1]+C[2:])/4; w[1:-1]=(w[:-2]+2*w[1:-1]+w[2:])/4
        for i in range(n):
            d=u(C[min(i+2,n-1)]-C[max(i-2,0)]); nr=u(np.array([s*.10,1,-.10])-d*(d@np.array([s*.10,1,-.10]))); a=np.cross(nr,d); x_=np.linspace(-1,1,11); q=[C[i]+a*w[i]*x-nr*(.024*w[i]/.06*(1-x*x)) for x in x_]; g.path(q,[.0040]+[.0044]*9+[.0040],.003)
        g.cone(base-[s*.018,0,.03],out[1]-[0,.012,0],.026,.012,.02)
        for k in(-.45,.0,.4): g.path([C[i]+np.array([0,-.018,k*w[i]]) for i in range(10,70,8)],.0022,.006)   # nervios
        if torn: g.ell(base+[s*.118,.02,.098],(.024,.05,.022),.003,cut=True); g.ell(base+[s*.150,.03,.028],(.010,.05,.012),.003,cut=True)
        else: g.ell(base+[s*.105,.02,.000],(.009,.05,.014),.003,cut=True)
earD=Field(g.lo,g.lo+(g.n-1)*g.h,g.h); ears(earD); g.D=np.minimum(g.D,earD.D[:g.n[0],:g.n[1],:g.n[2]])
CUT=[]                                                                                # cortes de las mejillas, abiertos y grapados con hilo
for s in(-1,1):
    for pp in(((.050,.10,-.150),(.070,.09,-.128),(.084,.07,-.090),(.088,.06,-.050)),((.098,.07,-.010),(.104,.05,-.030),(.106,.03,-.060))): big_=len(CUT)%2==0; q=onto(g0,[(s*x,y,z) for x,y,z in pp],.0,16); th_=np.sin(np.linspace(.25,np.pi-.15,16)); g.path(q-g0.grad(q)*.006,(.0125 if big_ else .0055)*th_,.003,cut=True); CUT.append(q)
head=g.mesh("Cabeza"); say("careta",len(head.data.vertices))
j=Field((-.13,-.08,-.28),(.13,.20,-.10),hh)
j.cone((0,.010,-.160),(0,.100,-.186),.048,.029,.03); j.ell((0,.106,-.188),(.034,.022,.017),.014); [j.ell((s*.046,.005,-.160),(.036,.050,.036),.03) for s in(-1,1)]; [j.cone((s*.040,.02,-.165),(s*.022,.115,-.186),.028,.016,.02) for s in(-1,1)]
X_,Y_,Z_=[(np.arange(j.n[i])*j.h+j.lo[i]).astype(np.float32).reshape([-1 if q==i else 1 for q in range(3)]) for i in range(3)]
j.D=np.maximum(j.D,(Z_-(np.interp(Y_.ravel(),[-.045,.01,.06,.11,.150,.175],[-.152,-.156,-.171,-.186,-.192,-.193]).reshape(Y_.shape).astype(np.float32)+.0010*np.sin(X_*260)))*.9); j.ell((0,.060,-.165),(.026,.070,.016),.006,cut=True)
j.ell((0,.126,-.190),(.030,.0125,.012),.004,cut=True)
jaw=j.mesh("Quijada")
# ---------- lona de carnicero a la cintura ----------
c=Field(f.lo,f.lo+(f.n-1)*f.h,f.h); X_,Y_,Z_=[(np.arange(f.n[i])*f.h+f.lo[i]).astype(np.float32).reshape([-1 if q==i else 1 for q in range(3)]) for i in range(3)]
Q=np.stack(np.broadcast_arrays(X_,Y_,Z_*0+0),-1)[:,:,0].reshape(-1,3); nz=noise(Q,7,4).reshape(f.n[0],f.n[1],1).astype(np.float32); nw=noise(np.stack(np.broadcast_arrays(X_,Y_*0,Z_),-1)[:,0].reshape(-1,3),8,4).reshape(f.n[0],1,f.n[2]).astype(np.float32)
an_=np.arctan2(X_,-(Y_+.42)); dn=np.clip((.98-Z_)/.35,0,1); fold=dn*(.020+.017*np.sin(an_*17+nz*8+Z_*5)+.008*np.sin(an_*37+nz*14)); th=max(.0036,H*.62); cl=np.abs(f.D-.022-fold)-th; cl=np.maximum(cl,(Y_+.395+(nw-.5)*.06)); cl=np.maximum(cl,(.440+(nz-.5)*.46+.05*np.sin(an_*23))-Z_); c.D=np.maximum(cl,-.95-Y_).astype(np.float32)
cloth=c.mesh("Trapo",smooth=2)
# ---------- mandil de cuero: pegado a la tripa y suelto desde la cintura (en reposo sigue la línea de la tripa; suelto, cae) ----------
AY=(.055,-.235,-.70)                                                                  # borde de arriba, cintura y borde de abajo
def apron(nx=150,ny=260):
    t=np.linspace(0,1,ny); y=AY[0]+(AY[2]-AY[0])*t; x_=np.linspace(-1,1,nx); wd=np.interp(y,[AY[2],-.30,-.12,AY[0]],[.255,.225,.200,.120]); X=x_[None]*wd[:,None]; Y=np.repeat(y[:,None],nx,1); top_=y>=AY[1]; Z=np.zeros_like(X)
    q=surf(f,np.stack([X[top_].ravel(),Y[top_].ravel(),np.full(top_.sum()*nx,.44)],1),.0,10); Z[top_]=q[:,2].reshape(-1,nx); n0=int(top_.sum())
    for i in range(n0): Z[i]=np.minimum(Z[i],np.polyval(np.polyfit(x_,Z[i],4),x_))
    for _ in range(40): Z[1:n0-1]=(Z[:n0-2]+2*Z[1:n0-1]+Z[2:n0])/4
    Z[:n0]-=.020; sl=np.clip((Z[n0-1]-Z[n0-12])/11,-.0006,.0004)
    for i in range(n0,ny): v=(i-n0)/(ny-n0); Z[i]=Z[n0-1]+(sl*(i-n0+1))*.4+v*(.016*np.sin(x_*7.5+.6)+.009*np.sin(x_*15+v*3+2))-.020*v*(1-x_**2)
    P=np.stack([X,Y,Z],-1).reshape(-1,3); r1=noise(P*[1,1,0],16,4); r2=noise(P*[1,1,0]+9,34,3); hem=AY[2]+.02+.085*r1.clip(.3,.8)+.035*r2; hem=np.where(np.abs(np.sin(P[:,0]*31+1))<.18,hem+.07*r2,hem); side=np.abs(P[:,0])>np.repeat(wd,nx)*(.985-.10*np.maximum(0,r1-.5)*4*(P[:,1]<-.1))
    bad=(P[:,1]<hem)|side; hol=np.array([(.10,-.52,.022),(-.13,-.44,.014),(-.05,-.60,.017)])
    for a,b_,r in hol: bad|=np.hypot(P[:,0]-a,(P[:,1]-b_)*.6)<r*(.6+.8*r2)
    i=np.arange(ny*nx).reshape(ny,nx); fq=np.stack([i[:-1,:-1],i[:-1,1:],i[1:,1:],i[1:,:-1]],-1).reshape(-1,4); fq=fq[~bad[fq].any(1)]; use=np.unique(fq); mp_=np.full(len(P),-1); mp_[use]=np.arange(len(use)); me=bpy.data.meshes.new("Mandil"); me.from_pydata(P[use].tolist(),[],mp_[fq].tolist()); o=bpy.data.objects.new("Mandil",me); bpy.context.collection.objects.link(o); s_=o.modifiers.new("s","SOLIDIFY"); s_.thickness=.007; s_.offset=0
    o2=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=o2; o2.polygons.foreach_set("use_smooth",np.ones(len(o2.polygons),bool)); return o
apr=apron(); say("mandil",len(apr.data.vertices))
import bmesh
def keep(o,mask):
    bm=bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v,m in zip(bm.verts,mask) if not m],context="VERTS"); bm.to_mesh(o.data); bm.free()
for o in(cloth,body,head,jaw): L=comps(o); n=np.bincount(L); keep(o,n[L]>(400 if o is cloth else n.max()*.05))
# ---------- color ----------
def paint(o,col,rough): 
    a=o.data.attributes.new("tono","FLOAT_COLOR","POINT"); a.data.foreach_set("color",np.c_[col,rough].astype(np.float32).ravel())
def crease(o,amp,fr,only=None):
    p,n=V(o),N(o); wv=np.stack([noise(p+k*7,6,3) for k in(1,2,3)],1)*.10; a=1-np.abs(2*noise((p+wv)*[1,1,1.7],fr,3)-1); b_=1-np.abs(2*noise((p+wv)*[1.5,1,1]+5,fr*2.1,3)-1); d=-amp*ss(.80,.985,a)-amp*.55*ss(.82,.985,b_)+amp*.9*(noise(p,fr*3,3)-.5)
    if only is not None: d=d*only(p)
    o.data.vertices.foreach_set("co",(p+n*d[:,None]).astype(np.float32).ravel()); o.data.update()
crease(head,.0026,16,lambda p:np.where(np.abs(p[:,0])>.13,.25,1)*ss(.158,.140,p[:,1])); crease(jaw,.0024,16); crease(body,.0034,9)
near=lambda p,c,r: ss(r,r*.35,np.linalg.norm(p-np.asarray(c),axis=1))
mix_=lambda a,c,t: a*(1-np.clip(t,0,1)[:,None])+np.asarray(c)*np.clip(t,0,1)[:,None]
p=V(body); n=N(body); big=noise(p,4,4)
# de qué trozo es cada parte: tronco, brazo humano, brazo de cerdo, dos piernas distintas
wrap=.03*(noise(p,7,3)-.5); armL=ss(-.262,-.300,p[:,0]+wrap)*(p[:,1]>-.17)*(p[:,2]<1.04); armR=ss(.262,.300,p[:,0]+wrap)*(p[:,1]>-.17)*(p[:,2]<1.04); hog=ss(b("RightHand")[2]+.15,b("RightHand")[2]+.13,p[:,2]+wrap)*(p[:,0]>.15)*(p[:,1]>.04)
legR=ss(.70,.67,p[:,2]+wrap)*(p[:,0]>.08)*(p[:,1]<.05)*(1-armR); legL=ss(.55,.52,p[:,2]+wrap)*(p[:,0]<-.08)*(p[:,1]<.05)*(1-armL)
col=np.tile([.360,.270,.205],(len(p),1)); col=mix_(col,(.400,.345,.300),armL); col=mix_(col,(.300,.225,.190),armR); col=mix_(col,(.330,.290,.265),legR); col=mix_(col,(.470,.335,.215),legL); col=mix_(col,(.460,.260,.150),hog); col=col*(.60+.72*big)[:,None]
col=mix_(col,(.215,.150,.175),ss(.54,.72,noise(p+9,4.5,4))*.75); col=mix_(col,(.260,.250,.120),ss(.58,.74,noise(p+17,3.5,4))*.55); col=mix_(col,(.330,.120,.085),ss(.56,.74,noise(p+3,6,4))*.55)   # lividez, moratón verde, irritado
low=ss(.02,.30,p[:,2]); col=mix_(col,(.200,.105,.115),ss(.78,.56,p[:,2])*(np.abs(p[:,0])<.26)*(p[:,1]>-.42)*(p[:,1]<.12)*.55)                                                                      # la sangre se ha ido a la tripa
ro=.50-.12*noise(p,9,3); mud=ss(.50,.05,p[:,2]+.40*(noise(p,8,4)-.5)); filth=ss(.40,.62,noise(p+7,4.5,5)); col=mix_(col,(.060,.040,.026),filth*.86); col=mix_(col,(.150,.120,.095),ss(.45,.7,noise(p+27,3,4))*.45); col=mix_(col,(.032,.022,.015),mud*.92)
seep=ss(.60,.73,noise(p*[1,1,.15],20,3))*ss(-.30,.20,p[:,1])*ss(1.12,.80,p[:,2]); col=mix_(col,(.090,.010,.007),seep*.8); ro-=.18*seep; nk=np.exp(-((p[:,1]-.400)/.055)**2)*(p[:,2]>.78)*(np.abs(p[:,0])<.2); col=mix_(col,(.120,.012,.008),nk*.85)
INK=[onto(f0,l,.0,60) for l in([(.33,-.30,1.02),(.38,-.10,.98),(.36,.06,1.02),(.20,.24,1.12)],[(-.33,-.30,1.02),(-.40,-.12,.90),(-.30,-.20,.60)],[(.34,.10,1.1),(.40,.02,.86),(.30,-.06,.60)],[(-.20,.20,1.15),(-.30,.0,1.10),(-.30,-.25,1.08)])]
for q in INK: L_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]; d_=np.linalg.norm(p[:,None]-q[None],axis=2); k_=d_.argmin(1); d_=d_[np.arange(len(p)),k_]; col=mix_(col,(.022,.016,.050),ss(.0062,.0036,d_)*(np.mod(L_[k_],.055)<.034)*.80*ss(.70,.50,noise(p+51,14,3)))
blood=ss(.40,.58,noise(p*[1,1,.22]+3,17,4))*ss(-.02,.28,p[:,1])*ss(1.02,.90,p[:,2])*(np.abs(p[:,0])<.22); col=mix_(col,(.070,.006,.005),blood*.92); ro-=.22*blood
dw=np.linalg.norm((p-WD)/[1,1.15,1],axis=1); col=mix_(col,(.160,.014,.010),ss(.125,.080,dw)*.85); in_=(f0.at(p)<-.006)&(dw<.12); col[in_]=np.array([.085,.007,.007])*(.5+big[in_])[:,None]; ro[in_]=.18; run=ss(.45,.60,noise(p*[1,1,.12]+13,24,3))*(np.abs(p[:,1]-WD[1])<.075)*(p[:,2]<WD[2])*(p[:,2]>.45)*(p[:,0]<-.12); col=mix_(col,(.060,.005,.004),run*.92); ro-=.2*run
hoof=ss(.110,.080,p[:,2]+.02*(noise(p,30,3)-.5))*(p[:,0]>.18)*(p[:,1]>.10); col=mix_(col,(.018,.013,.010),hoof); ro=ro*(1-hoof)+.30*hoof
SE=lambda m:np.exp(-((m-.5)/.30)**2)*(m>.02)*(m<.98)                                    # las costuras, rojas
for m_ in(armL,armR,legR,legL,hog): col=mix_(col,(.150,.016,.010),SE(m_)*.85); ro-=.15*SE(m_)
paint(body,col,np.clip(ro,.2,.9))
TEAR=[]                                                                               # lo que ha llorado
rt=np.random.default_rng(3)
for s in(-1,1):
    for dx,l_ in((-.012,.075),(-.004,.135),(.005,.10),(.013,.055)):
        e=EY[s]+[s*dx,.012,-.016]; TEAR.append((onto(g,[e,e+[s*rt.uniform(-.004,.006),.004,-l_*.35],e+[s*rt.uniform(-.008,.010),0,-l_*.7],e+[s*rt.uniform(-.010,.012),0,-l_]],0,26),rt.uniform(.0042,.0068)))
    n_=np.array([s*.0245,.150,-.136]); TEAR.append((np.array([n_,n_+[s*.002,.0,-.012],n_+[s*.001,-.006,-.030]]),.0060))
def mask_col(o):
    """La careta: cuero reseco y podrido, carne viva en todo lo hundido, ojos negros que han llorado."""
    p=V(o); bg=noise(p,9,4); fn=noise(p,45,4); col=np.tile([.520,.270,.115],(len(p),1))*(.45+.85*bg)[:,None]*(.70+.55*fn)[:,None]; ro=.50-.22*noise(p,30,3)
    col=mix_(col,(.440,.335,.220),ss(.54,.72,noise(p+21,7,4))*.65); col=mix_(col,(.150,.085,.075),ss(.55,.70,noise(p+31,6,4))*.62); col=mix_(col,(.110,.100,.045),ss(.60,.75,noise(p+41,8,4))*.50); col=mix_(col,(.560,.330,.150),ss(.075,.02,np.abs(p[:,0]))*ss(-.10,-.02,p[:,2])*ss(.40,.62,bg)*.45)       # muerto, amoratado, moho
    cav=np.clip(-(g.at(p+N(o)*.012)-.012)/.005,0,1); col=mix_(col,(.170,.022,.012),cav*.92)
    col=mix_(col,(.300,.050,.026),ss(.50,.68,noise(p+4,11,5))*.72); col=mix_(col,(.050,.026,.016),ss(.52,.68,noise(p+8,17,5))*.78)
    lo_=ss(-.085,-.175,p[:,2]+.03*(noise(p,20,3)-.5)); col=mix_(col,(.170,.022,.014),lo_*.74); sn=ss(.112,.142,p[:,1]); col=mix_(col,(.300,.070,.045),sn*.70)*(1-.45*sn*ss(.45,.65,noise(p+2,28,4)))[:,None]; ro-=.14*sn
    col=mix_(col,(.150,.008,.006),ss(-.180,-.215,p[:,2])*.95); ro-=.18*ss(-.180,-.215,p[:,2]); ea=ss(.105,.175,np.abs(p[:,0])); fl=N(o)[:,1]>.2; col=mix_(col,(.200,.026,.016),ea*(.35+.50*fl)); col=mix_(col,(.035,.016,.012),ea*ss(.50,.66,noise(p+13,20,5))*.8)
    for i,q in enumerate(CUT):
        w_=.0125 if i%2==0 else .0065; d_=np.min(np.linalg.norm(p[:,None]-q[None],axis=2),1); col=mix_(col,(.200,.012,.009),ss(w_*2.3,w_*1.1,d_)); in_=(g0.at(p)<-.0045)&(d_<w_*2); col[in_]=(.030,.003,.003); ro-=.25*ss(w_*2.2,w_,d_)
    for q,w_ in TEAR: d_=np.linalg.norm(p[:,None]-q[None],axis=2); k_=d_.argmin(1); d_=d_[np.arange(len(p)),k_]*(1+.5*(noise(p,60,2)-.5)); w=w_*(1.25-.75*k_/len(q)); col=mix_(col,(.016,.0025,.0025),ss(w*1.35,w*.55,d_)*.96); ro-=.25*ss(w*1.3,w*.5,d_)
    for s in(-1,1):
        v_=p-EY[s]; d_=np.linalg.norm(v_*[1,.55,1.25],axis=1); col=mix_(col,(.120,.016,.012),ss(.062,.026,d_)*.78); col=mix_(col,(.230,.014,.010),ss(.034,.0215,d_)*(.45+.55*ss(.38,.62,noise(p+61,34,4)))); col=mix_(col,(.020,.003,.003),ss(.036,.022,d_)*ss(.50,.62,noise(p+71,26,4))*.9); ro-=.22*ss(.036,.022,d_); tl=s*.24; x_=v_[:,0]*math.cos(tl)+v_[:,2]*math.sin(tl); z_=-v_[:,0]*math.sin(tl)+v_[:,2]*math.cos(tl)
        i_=(np.linalg.norm((v_-[0,-.036,0])/[.0315,.038,.027],axis=1)<1)|((g0.at(p)<9)&((x_/.0205)**2+(z_/.0142)**2<1)&(v_[:,1]<-.0030)); col[i_]=(.0008,.0006,.0006); ro[i_]=.95
        d_=np.linalg.norm((p-[s*.0245,.152,-.127])/[1.15,2.2,1],axis=1); col=mix_(col,(.004,.002,.002),ss(.0165,.011,d_)); k_=(np.linalg.norm((p-[s*.0245,.150,-.127])[:,[0,2]]/[.0140,.0130],axis=1)<1)&(p[:,1]<.1475)&(p[:,1]>.10); col[k_]=(.0015,.001,.001); ro[k_]=.9
    m_=(np.linalg.norm((p-[0,.062,-.152])/[.040,.093,.040],axis=1)<1); col[m_]=(.022,.003,.003); ro[m_]=.22; ln=ss(.012,.002,np.abs(p[:,2]-ZL(p[:,1])))*ss(-.02,.03,p[:,1]); col=mix_(col,(.070,.006,.005),ln*.95)
    if o is head: k_=(np.abs(p[:,0])<.055)&(p[:,1]>-.01)&(p[:,1]<.085)&(p[:,2]<-.146)&(N(o)[:,1]>.15); col[k_]=np.array([.030,.003,.003])*(.5+fn[k_])[:,None]; ro[k_]=.2   # la garganta
    g_=np.linalg.norm((p-[0,.126,-.190])/[.036,.022,.020],axis=1)<1
    if o is jaw: col[g_]=np.array([.190,.018,.018])*(.5+fn[g_])[:,None]; ro[g_]=.18
    return col,np.clip(ro,.14,.95)
col,ro=mask_col(head); paint(head,col,ro); col,ro=mask_col(jaw); paint(jaw,col,ro)
p=V(cloth); w=np.sin(p[:,0]*700)*.5+np.sin((p[:,1]+p[:,2])*700)*.5; col=np.tile([.105,.078,.044],(len(p),1))*(.42+.95*noise(p,6,4))[:,None]*(1+.12*w)[:,None]; bl_=ss(.54,.66,noise(p+2,6,5)); col=mix_(col,(.060,.007,.005),bl_*.92); col=mix_(col,(.022,.016,.011),ss(.78,.62,p[:,2]+.1*(noise(p,12)-.5))*.7); paint(cloth,col,.93-.40*bl_)
p=V(apr); q_=p*[1,1,0]; g1=noise(q_,7,4); g2=noise(q_+5,26,4); col=np.tile([.165,.100,.058],(len(p),1))*(.40+.95*g1)[:,None]*(.75+.5*g2)[:,None]; col=mix_(col,(.050,.032,.022),ss(.48,.66,noise(q_+3,11,4))*.75); wo=ss(.58,.68,noise(q_*[1,.25,1]+8,30,3)); col=mix_(col,(.250,.175,.115),wo*.35)
bl_=np.maximum(ss(.50,.60,noise(q_*[1,.35,1]+2,10,5)),ss(.17,.07,np.hypot(p[:,0]-.03,(p[:,1]+.16)*.7)+.09*(g2-.5))); col=mix_(col,(.075,.007,.005),bl_*.93); col=mix_(col,(.022,.004,.003),bl_*ss(.5,.62,noise(q_+12,19,4))*.8); col=mix_(col,(.020,.014,.010),ss(-.46,-.66,p[:,1]+.10*(g1-.5))*.8); paint(apr,col,.72-.42*bl_)
def skinmat(name,veins,bump,scale,coat):
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; b_=next(n for n in t.nodes if n.type=="BSDF_PRINCIPLED"); n=t.nodes.new; K=t.links.new; at=n("ShaderNodeAttribute"); at.attribute_name="tono"; tc=n("ShaderNodeTexCoord")
    def tex(kind,sc,**k):
        x=n(kind); x.inputs["Scale"].default_value=sc
        for a,v in k.items(): x.inputs[a].default_value=v
        K(tc.outputs["Object"],x.inputs["Vector"]); return x
    def ma(op,a,c): x=n("ShaderNodeMath"); x.operation=op; [K(z,x.inputs[i]) if hasattr(z,"is_output") else setattr(x.inputs[i],"default_value",z) for i,z in enumerate((a,c))]; return x.outputs[0]
    def rg(a,l,h_,t0=0.,t1=1.): x=n("ShaderNodeMapRange"); x.interpolation_type="SMOOTHSTEP"; K(a,x.inputs[0]); [setattr(x.inputs[i+1],"default_value",z) for i,z in enumerate((l,h_,t0,t1))]; return x.outputs[0]
    def mx(a,c_,f_,mode="MIX"):
        x=n("ShaderNodeMix"); x.data_type="RGBA"; x.blend_type=mode
        for i,z in((0,f_),(6,a),(7,c_)): K(z,x.inputs[i]) if hasattr(z,"is_output") else setattr(x.inputs[i],"default_value",z)
        return x.outputs[2]
    fine=tex("ShaderNodeTexNoise",scale*1.,Detail=8); c_=mx(at.outputs[0],mx((.62,.58,.56,1),(1.25,1.2,1.18,1),fine.outputs[0]),1.,"MULTIPLY"); hgt=ma("MULTIPLY",fine.outputs[0],.55)
    por=tex("ShaderNodeTexVoronoi",scale*4.6); hgt=ma("ADD",hgt,ma("MULTIPLY",rg(por.outputs[0],0,.55),.30)); wr=tex("ShaderNodeTexNoise",scale*.45,Detail=6,Distortion=1.6); hgt=ma("ADD",hgt,ma("MULTIPLY",rg(wr.outputs[0],.44,.56),.35))
    if veins:
        no=tex("ShaderNodeTexNoise",6,Detail=4); s_=n("ShaderNodeVectorMath"); s_.operation="SCALE"; s_.inputs[3].default_value=.2; K(no.outputs[1],s_.inputs[0]); ad=n("ShaderNodeVectorMath"); K(tc.outputs["Object"],ad.inputs[0]); K(s_.outputs[0],ad.inputs[1]); v=n("ShaderNodeTexVoronoi"); v.feature="DISTANCE_TO_EDGE"; v.inputs["Scale"].default_value=15; K(ad.outputs[0],v.inputs["Vector"]); ln=ma("MULTIPLY",rg(v.outputs[0],0,.05,1,0),rg(tex("ShaderNodeTexNoise",4,Detail=3).outputs[0],.44,.62)); c_=mx(c_,(.060,.022,.050,1),ma("MULTIPLY",ln,veins)); hgt=ma("ADD",hgt,ma("MULTIPLY",ln,.9))
    ao=n("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value=.045; ao.samples=8; ao.only_local=True; c_=mx(c_,mx((.16,.07,.06,1),(1,1,1,1),rg(ao.outputs["AO"],.2,.95)),1.,"MULTIPLY")
    bu=n("ShaderNodeBump"); bu.inputs["Strength"].default_value=bump; bu.inputs["Distance"].default_value=.0035; K(hgt,bu.inputs["Height"]); K(c_,b_.inputs["Base Color"]); K(at.outputs["Alpha"],b_.inputs["Roughness"]); K(bu.outputs[0],b_.inputs["Normal"]); K(ma("MULTIPLY",rg(at.outputs["Alpha"],.70,.92,1,0),coat),b_.inputs["Coat Weight"]); K(ma("MULTIPLY",rg(at.outputs["Alpha"],.70,.92,1,0),.5),b_.inputs["Specular IOR Level"]); b_.inputs["Coat Roughness"].default_value=.2; K(bu.outputs[0],b_.inputs["Coat Normal"]); return m
ms=skinmat("PielHombre",.45,.55,34,.22); mp=skinmat("PielCerdo",.55,1.,70,.30); mc=skinmat("Lona",0,.9,95,0); ml=skinmat("Cuero",0,.8,55,.12)
for o,m in((body,ms),(head,mp),(jaw,mp),(cloth,mc),(apr,ml)): o.data.materials.clear(); o.data.materials.append(m)
# ---------- dientes, puntadas, chapa, argolla, gancho y cadena ----------
mt=[mat("Diente%d"%i,c_,.28,coat=.4) for i,c_ in enumerate(((.36,.26,.12),(.24,.15,.06),(.13,.07,.03)))]; black=mat("Una",(.030,.020,.012),.34); thread=mat("Hilo",(.012,.009,.008),.6); yellow=mat("Chapa",(.62,.36,.02),.45); hairm=mat("Pelo",(.0050,.0042,.0046),.26,coat=.5); drool=mat("Baba",(.22,.05,.035),.08,coat=1); iron=mat("Hierro",(.10,.065,.045),.50,metal=1)
SM=[]; HD=[]                                                                          # piezas lisas (objeto, hueso o par de huesos) y las que van en el espacio de la cabeza
def tooth(c_,r,d,m,rot=0):
    bpy.ops.mesh.primitive_cube_add(size=2,location=c_); o=bpy.context.object; o.scale=(r[0],r[1],d); o.rotation_euler=(R.normal(0,.16),R.normal(0,.16),rot+R.normal(0,.18)); bv=o.modifiers.new("b","BEVEL"); bv.width=min(r)*.62; bv.segments=2; bpy.ops.object.shade_smooth(); o.data.materials.append(m); HD.append(o); return o
def arc(y0,y1,w0,w1,n): s=[(-np.interp(t,[0,1],[w0,w1]),y0+(y1-y0)*t) for t in np.linspace(0,1,n)]; fr=[(x,y1+.008*(1-(x/w1)**2)) for x in np.linspace(-w1,w1,6)[1:-1]]; return s+fr+[(-x,y) for x,y in s[::-1]]
for (x,y) in arc(.010,.104,.034,.021,9):
    if R.random()>.12: SM.append((tooth((x,y,ZL(y)+.0030),(.0052,.0056),.0110+R.random()*.006,mt[R.choice(3,p=[.35,.4,.25])],math.atan2(-x,.09)),"Head"))
for (x,y) in arc(.016,.106,.029,.021,8):
    if R.random()>.12: SM.append((tooth((x,y+.003,ZL(y)-.0125),(.0046,.0050),.0105+R.random()*.006,mt[R.choice(3,p=[.35,.4,.25])],math.atan2(-x,.09)),"Jaw"))
SM.append((tubes("Unas",[fang(a-d*.008+[0,0,.004],d+[0,0,-.12],.034,.0105,(0,0,-.006),7) for a,d in KN],black),"LeftHand"))
for s,q in((-1,"LeftFoot"),(1,"RightFoot")): F=b(q); bl=np.array([F[0]+s*.014,F[1]+.185,.036]); SM.append((tubes("UnasPie",[fang(bl+[(i-2)*.0255*s*-1*1.2,.028+(.066 if i==0 else .056-.005*i)-.004,-.012],(0,1,-.25),.018,.0095,(0,0,-.003),6) for i in range(5)],black),q))
def cross(F_,line,w,r,step,arch=.006):
    """Puntadas en X a lo largo de una línea pegada a la piel."""
    line=np.asarray(line,float); L_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(line,axis=0),axis=1))]; out=[]
    for s_ in np.arange(step*.5,L_[-1],step):
        q=np.array([np.interp(s_+R.normal(0,step*.08),L_,line[:,i]) for i in range(3)]); q2=np.array([np.interp(min(s_+.004,L_[-1]),L_,line[:,i]) for i in range(3)]); tg=np.array([np.interp(min(s_+.012,L_[-1]),L_,line[:,i])-np.interp(max(s_-.012,0),L_,line[:,i]) for i in range(3)]); nr=F_.grad(q[None])[0]; sd=u(np.cross(tg,nr)); tg=u(tg)
        for k in(-1,1): a0=q+sd*w+tg*step*.24*k; a1=q-sd*w-tg*step*.24*k; t=np.linspace(0,1,7)[:,None]; pp=surf(F_,a0*(1-t)+a1*t,.0); out.append((pp+F_.grad(pp)*(arch*np.sin(t*np.pi)-.002),r))
    return out
def ring(F_,c_,ax,r_,off=0.,n=60): ax=u(ax); e1=u(np.cross(ax,[.1,.3,1.])); e2=np.cross(ax,e1); an=np.linspace(0,2*np.pi,n); return surf(F_,np.asarray(c_)+r_*(np.cos(an)[:,None]*e1+np.sin(an)[:,None]*e2),off,8)
RB=[]
for k in range(4):
    y0=WD[1]-.060+k*.038; pr=surf(f0,[(-.36,y0+.10*(z_-WD[2]),z_) for z_ in np.linspace(WD[2]-.085,WD[2]+.080,12)],-.0165); RB.append((pr,.0088-.0012*np.sin(np.linspace(0,np.pi,12))))
SM.append((tubes("Costillas",RB,mat("Hueso",(.34,.25,.15),.35,coat=.4),4),"Chest"))
st=[]
for i,q in enumerate(CUT): st+=cross(g0,q,.0185 if i%2==0 else .0095,.0027 if i%2==0 else .0020,.021 if i%2==0 else .013,.007)
for i,q in enumerate(CUT):
    if i%2: continue
    gr=g0.grad(q)
    for k in range(2,14,2):
        for up_ in(-1,1): c_=q[k]-gr[k]*.0085+np.array([0,.25,.97])*up_*.0062; SM.append((tooth(c_,(.0056,.0052),.0068,mt[R.choice(3,p=[.45,.35,.2])],math.atan2(gr[k][1],gr[k][0])),"Head"))
o=tubes("PuntadasCara",st,thread,3); HD.append(o); SM.append((o,"Head"))
SEAMS=[("Chest",onto(f,[(0,.30,1.3),(0,.05,1.3),(0,-.2,1.3),(0,-.42,1.3)],0,40)),("Spine",onto(f,[(.36,.20,.80),(.38,-.02,.78),(.40,-.18,.80),(.36,-.34,.86)],0,40)),("Spine",onto(f,[(-.40,-.05,.95),(-.42,-.16,.78),(-.36,-.24,.60),(-.15,-.28,.44)],0,40)),
 ("LeftUpperArm",ring(f,b("LeftUpperArm")+(b("LeftForearm")-b("LeftUpperArm"))*.16,b("LeftForearm")-b("LeftUpperArm"),.13)),("RightUpperArm",ring(f,b("RightUpperArm")+(b("RightForearm")-b("RightUpperArm"))*.16,b("RightForearm")-b("RightUpperArm"),.13)),("RightForearm",ring(f,(b("RightHand")+(b("RightForearm")-b("RightHand"))*.40),b("RightHand")-b("RightForearm"),.07)),("RightShin",ring(f,b("RightShin")+(b("RightFoot")-b("RightShin"))*.20,b("RightFoot")-b("RightShin"),.10))]
for i,(q,l) in enumerate(SEAMS): SM.append((tubes("Puntadas%d"%i,cross(f,l,.020,.0036,.032,.006),thread,3),q))
rp=ring(f,(0,-.405,.88),(0,1,.10),.30,.030,70); SM.append((tubes("Soga",[(np.r_[rp,rp[:3]]+np.c_[np.zeros(73),.006*np.sin(np.arange(73)*1.7),np.zeros(73)],.0125)],mat("Soga",(.075,.052,.030),.9),3),"Spine"))
for s in(-1,1): SM.append((tubes("Soga",[(onto(f,[(s*.105,.040,.52),(s*.25,-.14,.60),(s*.32,-.215,.82),(s*.24,-.200,1.08),(s*.04,-.120,1.26)],.006,40),.0085)],bpy.data.materials["Soga"],3),"Chest"))
# argolla de la jeta y chapa de la oreja
TK=[]                                                                                 # colmillos rotos, de abajo hacia arriba
for sd,l_ in((-1,.060),(1,.042)): TK.append(fang((sd*.037,.088,-.190),(sd*.50,.42,1),l_,.0075,(-sd*.004,-.010,.004),9))
if len(TK): TK[1]=(TK[1][0][:6],TK[1][1][:6]); o=tubes("Colmillos",TK,mt[0]); HD.append(o); SM.append((o,"Jaw"))
void=mat("Negro",(0,0,0),1.)                                                             # fondo negro de cuencas y nariz: los agujeros no dejan ver a través
for s in(-1,1):
    for c_,r_ in((EY[s]+[0,-.024,0],(.0290,.0050,.0225)),(np.array([s*.0245,.134,-.129]),(.0150,.0040,.0140))):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=14,ring_count=8,location=c_); o=bpy.context.object; o.scale=r_; o.name="Fondo"; bpy.ops.object.shade_smooth(); o.data.materials.append(void); HD.append(o); SM.append((o,"Head"))
br=[]; pj=V(jaw); pj=pj[(pj[:,2]<-.195)&(pj[:,1]>-.01)]; ph=V(head); ph=ph[(np.abs(ph[:,0])<.11)&(ph[:,0]**2>.0016)&(ph[:,2]<.0)&(ph[:,2]>-.13)&(ph[:,1]>.03)&(ph[:,1]<.13)]
for P_,nb,ln_,bo in((pj,40,.009,"Jaw"),(ph,60,.010,"Head")):                           # cerdas
    G_=[]
    for q in P_[R.choice(len(P_),nb)]: d_=u((g0.grad(q[None])[0] if bo=="Head" else np.array([q[0]*4,.4,-1]))+R.normal(0,.35,3)+[0,0,-.5]); G_.append((np.array([q,q+d_*ln_*.5,q+d_*ln_+[0,0,-.003]]),np.array([.0007,.0006,.0002])))
    o=tubes("Cerdas"+bo,G_,mat("Cerda"+bo,(.10,.07,.045),.5),1); HD.append(o); SM.append((o,bo))
C=np.array([-.170,.004,.158]); nx=u((-.10,1,-.06)); ux=u(np.cross(nx,[0,0,1])); uz=np.cross(ux,nx); bpy.ops.mesh.primitive_cube_add(size=2,location=C); o=bpy.context.object; o.scale=(.016,.0015,.020); o.rotation_euler=Matrix(np.stack([ux,nx,uz],1).tolist()).to_euler(); bv=o.modifiers.new("b","BEVEL"); bv.width=.0012; bv.segments=2; o.data.materials.append(yellow); o.name="Chapa"; SM.append((o,"Head")); HD.append(o)
def dig(pts,x0): return (np.array([C+nx*.0022+ux*(x0+x*.0046)+uz*(y*.0082-.002) for x,y in pts]),.0013)
VW=-1 if (np.cross([0,0,1],[0,1,0])@ux)<0 else 1                                        # derecha de quien lo lee de frente
o=tubes("Numero",[dig([(VW*x,y) for x,y in q],VW*x0) for q,x0 in(([(-1,1),(1,1),(1,-1),(-1,-1),(-1,1)],-.0070),([(-1,1),(1,1),(-.2,-1)],.0070))],black,2); SM.append((o,"Head")); HD.append(o); o=tubes("Remache",[(np.array([C+uz*.0165-nx*.010,C+uz*.0165+nx*.004]),.0032)],iron,3); SM.append((o,"Head")); HD.append(o)
# gancho de matadero en el lomo
hk=surf(f,[(.075,-.02,1.4)])[0]; an=np.linspace(-2.6,1.35,26); rr=.052; q=np.stack([np.full(26,hk[0]),hk[1]-.02+rr*np.sin(an),hk[2]+.020+rr*np.cos(an)],1); q=np.r_[q,[[hk[0],q[-1][1]-.012,q[-1][2]+.055],[hk[0],q[-1][1]-.022,q[-1][2]+.105]]]; SM.append((tubes("Gancho",[(q,np.r_[np.linspace(.0022,.0085,8),np.full(20,.0085)])],iron,4),"Chest")); HK=q[-1]
def link(c_,d,flip):
    d=u(d); e=u(np.cross(d,[1,.2,.1])); e2=np.cross(d,e); e=e if flip else e2; an=np.linspace(0,2*np.pi,17); return (np.array([c_+d*math.cos(a)*.0225+e*math.sin(a)*.0125 for a in an]),.0042)
# la cadena cae por el costado; pegada al cuerpo hasta donde llega
cp=[HK+[.0,0,-.01]]; vd=np.array([.75,-.10,-.1])
while len(cp)<27:
    vd=u(vd+[0,0,-.22]); n_=cp[-1]+vd*.036
    if f.at(n_[None])[0]<.012: G_=f.grad(n_[None])[0]; n_=n_+G_*(.012-f.at(n_[None])[0]); vd=u(vd-G_*min(0,vd@G_))
    cp.append(n_)
CHAIN=[link((cp[i]+cp[i+1])/2,cp[i+1]-cp[i],i%2) for i in range(26)]
# ---------- pelo: raya en medio, largo y mojado ----------
FE=[(g,EI,1/ES),(f,lambda p:p,1.)]
def hair(n_):
    v=V(head); nn=N(head); ok=(v[:,2]>.128)&(np.abs(v[:,0])<.040)&(v[:,1]<.055)&(v[:,1]>-.165)&(earD.at(v)>.006); i=R.choice(np.flatnonzero(ok),n_); v0=v[i]; s=np.sign(v0[:,0]+R.normal(0,.004,n_)); s[s==0]=1
    un=lambda a:a/np.maximum(np.linalg.norm(a,axis=1),1e-9)[:,None]; k=30; q=EM(v0); d=un(nn[i]*.25+np.stack([s,.25+v0[:,1]*3+R.normal(0,.16,n_),np.full(n_,.10)],1)); L_=R.uniform(.42,.80,n_)*np.where(R.random(n_)<.82,1,.45); st_=(L_/k)[:,None]; ph=R.random(n_)*6; wv=R.uniform(.10,.34,n_); fq=R.uniform(.55,1.15,n_); P_=[q]; live=np.ones(n_,bool); end=np.full(n_,k+1)
    for a in range(k):
        d=un(d+[0,0,-.30]+R.normal(0,.035,(n_,3))+np.stack([np.sin(a*fq+ph)*wv,np.cos(a*fq*.9+ph)*wv,ph*0],1)); q=q+d*st_
        for F_,inv,sc_ in FE:
            l_=inv(q); m=np.all((l_>F_.lo+.01)&(l_<F_.lo+(F_.n-3)*F_.h),axis=1); j=np.flatnonzero(m)
            if not len(j): continue
            D_=F_.at(l_[j])/sc_; j=j[D_<.009]; D_=D_[D_<.009]
            if len(j): G_=F_.grad(l_[j]); q[j]=q[j]+G_*(.009-D_)[:,None]; d[j]=un(d[j]-G_*np.minimum(0,(d[j]*G_).sum(1))[:,None])
        dead=live&(q[:,2]<.06); end[dead]=a+1; live&=~dead; P_.append(q.copy())
    P_=np.stack(P_,1); out=[]
    for h in range(n_):
        p_=P_[h,:end[h]]
        if len(p_)<6: continue
        q_=EI(p_); bad=min(np.min(np.linalg.norm((q_-EY[e])[:,[0,2]]+(np.abs(q_[:,1:2]-EY[e][1])>.06)*9,axis=1)) for e in(-1,1))
        if bad<(.034 if R.random()<.94 else .020): continue
        t=np.linspace(0,1,len(p_)); out.append((p_,R.uniform(.0016,.0062)*np.minimum(1,(1-t)**.6*1.15+.05)*(1-.35*(t<.05))))
    return out
HAIR=hair(700); say("pelo",len(HAIR))
DROOL=[(EM(p_),r*ES) for p_,r in (drip((x,y,z),l,r) for x,y,z,l,r in((-.012,.142,-.180,.085,.0013),(.016,.136,-.182,.050,.0011),(.0245,.154,-.142,.040,.0010)))]
TW=Matrix.Translation(Vector(EO))@Matrix.Scale(ES,4)
for o in HD+[head,jaw]: bpy.context.view_layer.update(); o.matrix_world=TW@o.matrix_world
bpy.context.view_layer.update()
if LOOK:
    tubes("Pelo",HAIR,hairm,3); tubes("Baba",DROOL,drool); tubes("Cadena",CHAIN,iron,3); OUTL=cuerpo.OUT
    def shot(name,cam,at,w,h_,lens=50,k=1.,d=1.):
        if os.environ.get('TOMAS') and name not in os.environ['TOMAS'].split(','): return
        for o in[o for o in bpy.data.objects if o.type in("LIGHT","CAMERA")]: bpy.data.objects.remove(o)
        cam=np.asarray(cam,float); at=np.asarray(at,float); fr=u(cam-at); mood(at,(fr[0],fr[1],0.05),d,k); camera(cam,at,lens,None); sc.cycles.samples=24; render(f"{OUTL}cerdo_{name}.png",w,h_)
    room(0,-2.6,True); fc=EO+[0,.10,-.03]
    shot("tres",(2.0,2.45,1.25),(0,-.05,.66),1000,850,44,1.); shot("lado",(3.2,.02,.95),(0,-.05,.66),1100,800,44,1.); shot("atras",(-1.9,-2.3,1.7),(0,-.1,.70),900,750,44,1.); shot("cara",(.50,1.75,1.12),fc,900,900,55,1.1,.55); shot("frente",(0,2.0,1.04),fc,900,900,55,1.1,.6); shot("suelo",(-.9,2.3,.35),(0,.1,.75),900,900,40,1.)
    say("láminas"); sys.exit()
exec(compile(open(HERE_+"/cerdo_juego.py",encoding="utf8").read(),"cerdo_juego.py","exec"),globals())
