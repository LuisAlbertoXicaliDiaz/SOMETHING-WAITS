"""Dogdi, The Hound (Docs/design/DOGDI.md): el concepto aprobado (Concepto_Hound.py), reconstruido de pie para poder moverse.
blender -b --python hound.py -- <boceto|alto> [vistas]   boceto: campo grueso y sin pelo, para mirar la forma; alto: guarda salida/hound_alto.blend, que usa hound_juego.py.
Ejes: x derecha, y hacia delante, z arriba. Metros."""
import sys,os,math,time; sys.dont_write_bytecode=True
HERE_=os.path.dirname(os.path.abspath(__file__)).replace("\\","/"); sys.path[:0]=[HERE_,HERE_+"/../Rediseno"]; A=sys.argv[sys.argv.index("--")+1:]; FINE=A[0]=="alto"; VIEWS=A[1].split(",") if len(A)>1 else []
from util import *
import bmesh, openvdb as vdb
from mathutils import noise,Euler
T0=time.time(); say=lambda *a: print("[DOGDI %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); u=lambda v: np.asarray(v,float)/np.linalg.norm(v); SAL=HERE_+"/salida/"; os.makedirs(SAL,exist_ok=True)
from hound_medidas import *
# ---------- escultura por campos de distancia ----------
class Field:
    def __init__(s,lo,hi,h):
        s.lo=np.array(lo,float); s.h=h; s.n=np.ceil((np.array(hi)-s.lo)/h).astype(int)+1; s.D=np.full(s.n,.12,np.float32); s.ax=[(s.lo[i]+h*np.arange(s.n[i])).astype(np.float32) for i in range(3)]
    def like(s): o=Field.__new__(Field); o.lo,o.h,o.n,o.ax=s.lo,s.h,s.n,s.ax; o.D=np.full(s.n,.12,np.float32); return o
    def put(s,f,lo,hi,k=.02,op="u"):
        m=k+4*s.h; a=np.clip(((np.array(lo)-m-s.lo)/s.h).astype(int),0,s.n); b=np.clip(((np.array(hi)+m-s.lo)/s.h).astype(int)+1,0,s.n)
        if (b<=a).any(): return
        sl=tuple(slice(i,j) for i,j in zip(a,b)); X,Y,Z=np.meshgrid(*[s.ax[i][sl[i]] for i in range(3)],indexing="ij",sparse=True); d=f(X,Y,Z).astype(np.float32); D=s.D[sl]
        if op=="u": e=np.maximum(k-np.abs(D-d),0)/k; s.D[sl]=np.minimum(D,d)-e*e*k*.25
        else: d=-d; e=np.maximum(k-np.abs(D-d),0)/k; s.D[sl]=np.maximum(D,d)+e*e*k*.25
    def cone(s,a,b,ra,rb,k=.02,op="u"):
        a=np.array(a,float); b=np.array(b,float); r=max(ra,rb); ba=b-a; L=max(ba@ba,1e-9)
        def f(X,Y,Z):
            x,y,z=X-a[0],Y-a[1],Z-a[2]; t=np.clip((x*ba[0]+y*ba[1]+z*ba[2])/L,0,1); return np.sqrt((x-ba[0]*t)**2+(y-ba[1]*t)**2+(z-ba[2]*t)**2)-(ra+(rb-ra)*t)
        s.put(f,np.minimum(a,b)-r,np.maximum(a,b)+r,k,op)
    def ell(s,c,r,k=.02,op="u",rot=None):
        c=np.array(c,float); r=np.array(r,float); M=np.eye(3) if rot is None else np.array(Euler([math.radians(x) for x in rot]).to_matrix()).T
        def f(X,Y,Z):
            x,y,z=X-c[0],Y-c[1],Z-c[2]; p=[M[i,0]*x+M[i,1]*y+M[i,2]*z for i in range(3)]; k0=np.sqrt(sum((p[i]/r[i])**2 for i in range(3))); k1=np.sqrt(sum((p[i]/r[i]**2)**2 for i in range(3)))+1e-6; return k0*(k0-1)/k1
        R_=r.max(); s.put(f,c-R_,c+R_,k,op)
    def mesh(s,name):
        g=vdb.FloatGrid(.12); g.copyFromArray(np.clip(s.D,-.12,.12)); p,t,q=g.convertToPolygons(0.,0.); p=np.asarray(p)*s.h+s.lo
        me=bpy.data.meshes.new(name); me.from_pydata(p.tolist(),[],[tuple(map(int,x)) for x in q]+[tuple(map(int,x)) for x in t]); me.update(); o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o)
        bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool)); return o
def wob(p,s,k=0.): x,y,z=[p[...,j]*s for j in range(3)]; return (np.sin(x+1.3*np.sin(y*1.7+k)+k)+np.sin(y*1.3+1.1*np.sin(z*1.9+2*k)+2.1)+np.sin(z*1.6+1.2*np.sin(x*1.5+k)+.7+k))/3
def patches(lst,s,amp):
    """Distancia (negativa dentro) a unas calvas de borde irregular: (centro, radios, giro)."""
    def f(p):
        d=np.full(p.shape[:-1],9.)
        for c,r,rot in lst:
            q=(p-np.array(c))@np.array(Euler([math.radians(x) for x in rot]).to_matrix()); r=np.array(r); k0=np.sqrt(((q/r)**2).sum(-1)); k1=np.sqrt(((q/r**2)**2).sum(-1))+1e-6; d=np.minimum(d,k0*(k0-1)/k1)
        return d+amp*(wob(p,s,1.)+.5*wob(p,s*2.6,4.))
    return f
def layer(F,D,name): o=F.like(); o.D=D.astype(np.float32); return o.mesh(name)
def grid(F): return np.stack(np.meshgrid(*F.ax,indexing="ij"),-1)
def info(o,col,gloss=.3): o["info"]=["MAT",o.name,"","","","",*map(str,col),"1","0","0","0",str(gloss),"0","0","0","1","1"]; return o
def fbm(P,s,seed=0.,oct=3): return np.array([noise.fractal(Vector(p*s)+Vector((seed,seed*1.7,-seed)),1.,2.,oct) for p in P])
# ---------- cuerpo de pie ----------
B=Field((-.24,-.70,-.01),(.24,.50,.90),.0042 if FINE else .0065); a_=math.radians(RIBTILT)
for s in(-1,1):
    m=np.array([s,1,1]); q=lambda n: J[n]*m
    B.ell(CB*m,(.082,.115,.182),.05,rot=(RIBTILT,0,0))                                          # costillar
    B.cone(q("Scapula")+[0,-.01,-.02],q("UpperArm")+[-s*.012,0,.02],.034,.044,.045)             # escápula y hombro
    B.cone(q("UpperArm"),q("Forearm"),.046,.031,.035); B.cone(q("Forearm"),q("Hand"),.030,.0170,.02)
    B.ell(q("Forearm")+[0,-.022,.006],(.014,.020,.020),.012); B.ell(q("Hand"),(.020,.022,.022),.012)
    B.cone(q("Hand"),q("Fingers")+[0,-.006,.004],.0170,.0175,.012); B.ell(q("Fingers")+[0,.018,-.012],(.036,.046,.022),.015)
    B.ell(q("Thigh")+[-s*.004,.004,.010],(.060,.098,.092),.05); B.cone(q("Thigh")+[s*.008,0,-.02],q("Shin"),.066,.037,.045)
    B.cone(q("Thigh")+[s*.004,-.045,-.03],q("Shin")+[0,-.045,.01],.045,.024,.04)                  # el muslo, ancho de perfil
    B.ell(q("Shin")+[0,.008,0],(.030,.031,.034),.015); B.cone(q("Shin")+[0,-.008,-.01],q("Foot")+[0,.008,.01],.033,.0165,.02); B.ell(q("Foot")+[0,-.012,.006],(.016,.020,.026),.01)
    B.cone(q("Foot"),q("Toes")+[0,-.004,.004],.0180,.0185,.012); B.ell(q("Toes")+[0,.020,-.010],(.034,.048,.021),.015)
    for paw in("Fingers","Toes"):
        for dx in(-.026,-.009,.009,.026):
            c=q(paw)*[1,1,0]+[dx,.042+(.012 if abs(dx)<.02 else 0),.020]; B.ell(c,(.0098,.020,.015),.006); B.ell(c+[0,.004,.012],(.006,.008,.006),.006)
B.cone((0,.250,.505),(0,.12,.428),.034,.028,.05); B.cone((0,.02,.495),(0,-.27,.535),.074,.050,.06)      # quilla y vientre hundido
sp=SPINE; t_=np.linspace(0,1,len(sp)); T=lambda t: np.array([np.interp(t,t_,sp[:,i]) for i in range(3)])
for a,b in zip(sp[:-1],sp[1:]): B.cone(a-[0,0,.032],b-[0,0,.032],.040,.040,.05)
for t in np.linspace(.04,.97,24): B.ell(T(t)+[0,0,.006],(.0085,.013,.013),.012)                          # vértebras
nk0,nk1=J["Neck"]*1.,CH+np.array([0,-.052,-.012]); nm=(nk0+nk1)/2+[0,-.006,.010]
B.cone(nk0+[0,-.015,-.045],nm,.074,.053,.06); B.cone(nm,nk1,.053,.049,.04)
for s in(-1,1): B.cone((s*.030,.235,.50),nk1+[s*.030,.02,-.035],.013,.012,.022)                           # tendones
for i,(a,b) in enumerate(zip(TAIL[:-1],TAIL[1:])): B.cone(a,b,.025-.0036*i,.0214-.0036*i,.022)
RB=np.array(Euler((a_,0,0)).to_matrix()); bk=lambda v: CB*[1,1,1]+RB@np.array(v)
BP=patches([(bk((.079,-.034,.010)),(.066,.104,.122),(RIBTILT,0,0)),(J["Forearm"]*.55+J["Hand"]*.45+[.034,-.005,0],(.034,.042,.080),(-7,0,0)),(J["Shin"]+[.036,.012,.008],(.032,.050,.050),(0,0,0)),((0,-.13,.690),(.036,.115,.040),(0,0,0)),(TAIL[-1]+[0,.005,.05],(.07,.07,.165),(8,0,0)),((-.126,J["Hand"][1]-.010,.215),(.026,.040,.045),(0,0,0))],58,.0075)
BO=B.like()
for s in(-1,1):
    m=np.array([s,1,1]); q=lambda n: J[n]*m
    for z0 in np.linspace(-.130,.126,8):                                                       # costillas
        w_=math.sqrt(1-(z0/.182)**2); an=np.linspace(-1.35,1.25,16); P_=np.c_[.074*w_*np.cos(an),.106*w_*np.sin(an),z0-.036*np.sin(an)]; P_=(P_@RB.T+CB)*m
        for a,b,r1 in zip(P_[:-1],P_[1:],.0080-.0012*np.abs(an[1:])): BO.cone(a,b,r1,r1,.004)
    e,w=q("Forearm"),q("Hand"); BO.cone(e+[s*.003,.004,.010],w+[0,.001,0],.0110,.0092,.006); BO.cone(e+[s*.010,-.016,.010],w+[s*.009,-.013,0],.0072,.0055,.004); BO.ell(e+[s*.003,0,.005],(.0165,.019,.017),.01); BO.ell(w+[s*.002,0,.004],(.0165,.017,.013),.008)
    k=q("Shin"); BO.ell(k+[s*.004,.012,.004],(.0225,.023,.025),.008); BO.cone(k,q("Foot"),.013,.009,.012); BO.cone(k,q("Thigh"),.015,.017,.012)
for t in np.linspace(.18,.80,12): p=T(t); BO.ell(p+[0,0,-.010],(.019,.014,.013),.004); BO.cone(p+[0,0,-.004],p+[0,-.008,.017],.0062,.0040,.005)
tt_=np.linspace(0,1,len(TAIL))
for t in np.linspace(.12,1.,20): p=np.array([np.interp(t,tt_,TAIL[:,k]) for k in range(3)]); r1=.0125-.0062*t; BO.ell(p,(r1*1.15,)*3,.0015); BO.ell(p,(r1*1.7,r1*.8,r1*.8),.002)
G=grid(B); pb=BP(G); D0=B.D.copy(); B.D=np.maximum(D0,-pb).astype(np.float32)
MD=np.maximum(np.maximum(D0+.0055,-(pb+.010+.006*wob(G,95,2.))),pb-.012); OD=np.maximum(BO.D+.0006*wob(G,150,3.),pb-.012); del G
meatb=layer(B,MD,"musculo_c"); boneb=layer(B,OD,"hueso_c"); lowb=layer(B,np.minimum(np.minimum(B.D,MD),OD),"L_cuerpo"); body=B.mesh("piel"); say("cuerpo",len(body.data.vertices))
def ribs(v,n):
    """Marca las costillas bajo la piel."""
    q=(v*[1,1,1]-CB*[0,1,1])@RB; w=ss(-.15,-.10,q[:,2])*ss(.15,.10,q[:,2])*ss(-.105,-.07,q[:,1])*ss(.10,.06,q[:,1])*ss(.35,.75,np.abs(n[:,0])); return v+n*(w*(.0125*np.sin((q[:,2]+.28*q[:,1])*2*np.pi/.0366)-.011))[:,None]
for o in(body,lowb):
    v=V(o); n=N(o); k=ss(.0,.012,BP(v)) if o is lowb else 1.; v2=ribs(v,n); v2+=n*(.0018*fbm(v,38,3.))[:,None]; v=v+(v2-v)*(k[:,None] if o is lowb else 1.); v[:,2]=np.maximum(v[:,2],.0005); setV(o,v)
info(body,(.50,.37,.33),.36); info(meatb,(.17,.020,.016),.6); info(boneb,(.60,.55,.46),.45)
# ---------- cabeza, recta y con la boca de verdad hueca ----------
arc=np.array([(0,.152,-.070),(.018,.149,-.0695),(.034,.140,-.067),(.0475,.123,-.0605),(.057,.100,-.051),(.065,.073,-.038),(.0725,.045,-.021),(.0785,.017,.001),(.082,-.008,.026)])
sg=np.r_[0,np.cumsum(np.linalg.norm(np.diff(arc,axis=0),axis=1))]; AL=sg[-1]; fine=np.array([[np.interp(l,sg,arc[:,i]) for i in range(3)] for l in np.linspace(0,AL,60)])
for _ in range(6): fine[1:-1]=(fine[:-2]+2*fine[1:-1]+fine[2:])/4
def at(l): return np.array([np.interp(l,np.linspace(0,AL,60),fine[:,i]) for i in range(3)])
poly=np.r_[fine[:,:2],[[.060,-.05],[0,-.055]]]
def d2(X,Y):
    x=np.abs(np.broadcast_to(X,np.broadcast(X,Y).shape)).ravel(); y=np.broadcast_to(Y,np.broadcast(X,Y).shape).ravel(); best=np.full(x.shape,9.,np.float32); ins=np.zeros(x.shape,bool); P_=np.r_[poly,poly[:1]]
    for a,b in zip(P_[:-1],P_[1:]):
        e=b-a; L=max(e@e,1e-12); t=np.clip(((x-a[0])*e[0]+(y-a[1])*e[1])/L,0,1)
        if not(a[0]<1e-6 and b[0]<1e-6): best=np.minimum(best,(x-a[0]-e[0]*t)**2+(y-a[1]-e[1]*t)**2)
        c=(a[1]>y)!=(b[1]>y)
        if abs(e[1])>1e-9: ins^=c&(x<(b[0]-a[0])*(y-a[1])/e[1]+a[0])
    r=np.sqrt(best); return np.where(ins,-r,r).reshape(np.broadcast(X,Y).shape)
fy=fine[::-1,1]; fz=fine[::-1,2]; zm=lambda Y: np.interp(Y,fy,fz)
top=lambda Y: np.interp(Y,[-.05,.02,.055,.085,.120,.150,.17],[.060,.058,.044,.018,.002,-.008,-.016]); bot=lambda Y: np.interp(Y,[-.05,0,.05,.10,.15],[-.050,-.074,-.098,-.112,-.108])
def smax(a,b,k): e=np.maximum(k-np.abs(a-b),0)/k; return np.maximum(a,b)+e*e*k*.25
def muzzle(off,tp,bt,k,tap=0.): return lambda X,Y,Z: smax(smax(d2(X,Y)-off+tap*np.maximum(Z-zm(Y)-.026,0),Z-tp(Y),k),bt(Y)-Z,k)
pl=lambda p: np.asarray(p)+CH; gape=lambda Y: np.interp(Y,[-.024,-.012,.010,.04,.08,.12,.16],[0,.0045,.0120,.0185,.0220,.0235,.0240])
H=Field((-.14,-.17,-.18),(.14,.21,.13),.0021 if FINE else .0034)
H.ell((0,-.022,.022),(.076,.088,.066),.03); H.put(muzzle(.0085,top,bot,.030,.62),(-.10,-.06,-.13),(.10,.17,.07),.03); H.cone((0,.045,.046),(0,.135,-.006),.0185,.0165,.022)
for s in(-1,1):
    H.cone((s*.018,.080,.046),(s*.064,.052,.062),.0120,.0110,.012); H.cone((s*.046,.086,-.004),(s*.080,.018,.018),.0115,.013,.015); H.cone((s*.080,.018,.018),(s*.072,-.050,.022),.013,.009,.015)   # ceja y pómulo
    H.ell((s*.064,-.028,-.034),(.024,.038,.034),.025); H.ell((s*.066,-.020,.052),(.012,.034,.018),.016,"s"); H.ell((s*.0415,.083,.0290),(.0190,.026,.0180),.007,"s")                                 # quijada, sien y cuenca
H.cone((0,-.075,.062),(0,.02,.080),.008,.007,.02); H.cone((0,-.045,-.005),nm-CH,.052,.050,.04)
H.ell((0,.150,-.016),(.0235,.0150,.0165),.008)
for s in(-1,1): H.ell((s*.0105,.165,-.016),(.0056,.0085,.0054),.004,"s"); H.cone((s*.0155,.159,-.018),(s*.023,.146,-.014),.0028,.0020,.003,"s")
H.put(lambda X,Y,Z: smax(np.abs(Z-zm(Y))-gape(Y),-.026-Y,.004)+0*X,(-.10,-.026,-.11),(.10,.19,.06),.005,"s")          # la boca, de lado a lado
HP=patches([((.074,.064,.004),(.036,.054,.034),(18,0,-20)),((.074,.066,-.080),(.034,.056,.026),(14,0,-22)),((.004,.104,.026),(.0235,.046,.028),(-32,0,0)),((-.034,.030,.090),(.030,.036,.026),(0,-20,0)),((-.052,.120,-.100),(.020,.022,.015),(0,0,35))],120,.0042)
G=grid(H); ph=HP(G); D0=H.D.copy(); H.D=np.maximum(D0,-ph).astype(np.float32); g_=gape(G[...,1]); jug=.0011*np.sin(G[...,1]*2*np.pi/.0115)*ss(.030,.004,np.abs(np.abs(G[...,2]-zm(G[...,1]))-g_))
MD=np.maximum(D0+.0022+.0006*wob(G,260,5.),-(ph+.0050+.0028*wob(G,210,2.))); SD=np.maximum(D0+.0046-jug+.0005*wob(G,190,3.),ph-.012); del G
meath=layer(H,MD,"musculo"); skull=layer(H,SD,"craneo"); info(meath,(.19,.022,.018),.7); info(skull,(.74,.68,.56),.45); head=H.mesh("cabeza")
def snout(v,n): w=ss(.070,.085,v[:,1])*ss(.142,.128,v[:,1])*ss(-.036,-.024,v[:,2])*ss(.012,.022,np.abs(v[:,0])); return v+n*(w*.0019*np.sin((v[:,1]-.75*np.abs(v[:,0])+.4*v[:,2])*2*np.pi/.0125)+.0010*fbm(v,75,5.))[:,None]
setV(head,snout(V(head),N(head))); info(head,(.52,.40,.36),.42)
# encías: dos herraduras, con paladar arriba y lengua abajo
GU=H.like(); GD=H.like(); TO=H.like()
GU.put(muzzle(-.0060,lambda Y:zm(Y)+gape(Y)+.016,lambda Y:zm(Y)+gape(Y)-.0010,.004),(-.10,-.05,-.12),(.10,.16,.065),.004); GD.put(muzzle(-.0060,lambda Y:zm(Y)-gape(Y)+.0010,lambda Y:zm(Y)-gape(Y)-.016,.004),(-.10,-.05,-.12),(.10,.16,.065),.004)
lg=[(0,-.018,.004),(0,.020,-.018),(0,.060,-.046),(0,.095,-.069),(0,.118,-.0800)]
for i,(a,b) in enumerate(zip(lg[:-1],lg[1:])):
    for dx in(-.013,0,.013): TO.cone(np.array(a)+[dx,0,-.003],np.array(b)+[dx*(1-.12*i),0,-.003],.0095-.0010*i,.0085-.0010*i,.010)
TO.cone((0,.0,.004),(0,.112,-.071),.0022,.0014,.004,"s")
def teeth(nu,nv):
    """Puntas que se cruzan, con colmillos largos. Devuelve por diente: puntos, caras, altura de cada punto (0 punta, 1 raíz) y si es de arriba."""
    R1=np.random.default_rng(7); R2=np.random.default_rng(11); lst=[]; out_=[]; spw=lambda x,e: np.sign(x)*np.abs(x)**e
    for up in(1,-1):
        l=.0060 if up>0 else 0.; i=0
        while l<AL-.010:
            wd=lambda i: .0145 if i==3 else .0112 if i<3 else .0132 if i<7 else .0105; g=gape(at(l)[1])
            for s in((-1,1) if l>.001 else (1,)): lst.append((s*l,wd(i)*R2.uniform(.94,1.06),g*((1.95 if up>0 else 1.70) if i==3 else (1.34 if i%2 else 1.12))*R2.uniform(.90,1.10),up,i==3))
            l+=(wd(i)+wd(i+1))/2+.0002; i+=1
    for l,w,h,up,can in lst:
        s=np.sign(l) or 1; p=at(abs(l)); q=at(min(abs(l)+.003,AL))-at(max(abs(l)-.003,0)); tx=u(q); o_=u(np.array([-tx[1],tx[0],0])); o_=-o_ if o_@np.array([p[0],p[1]-.02,0])<0 else o_
        if abs(l)<.004: tx=np.array([1.,0,0]); o_=np.array([0,1.,0])
        zz=u(np.cross(tx,o_)); zz=zz if zz[2]>0 else -zz; f=np.linspace(0,1,nv)[:,None]; b=np.linspace(-np.pi,np.pi,nu,endpoint=False)[None]
        pr=np.clip(f,0,1)**(1.0 if can else .92)*(1-.10*ss(.75,1.,f))+.008; X=spw(np.cos(b),.85)*w/2*pr; Y=np.sin(b)*(.0050 if can else .0040)*pr*(1+.10*np.cos(b)**2); Z=(1-f)*h*np.ones_like(b); lean=R1.normal(0,.05); X=X+lean*Z; Y=Y-(.16 if can else .10)*h*(1-f)**1.8
        root=gape(p[1])+.0022; c=p+o_*((.0022 if can else .0008)*(1 if up>0 else .3)+R1.normal(0,.0005)); Pp=c+tx*X.ravel()[:,None]+o_*Y.ravel()[:,None]+zz*((root-Z.ravel())*up)[:,None]; fs=[(i*nu+j,i*nu+(j+1)%nu,(i+1)*nu+(j+1)%nu,(i+1)*nu+j) for i in range(nv-1) for j in range(nu)]
        if abs(l)>.001: Pp[:,0]*=s
        rt=c+zz*up*(root+.004)-o_*.001; rt[0]*=s if abs(l)>.001 else 1; out_.append((Pp,fs,(f*np.ones_like(X)).ravel(),up,rt,w))
    return out_
def made(name,T_):
    vs,fs,rt,b0=[],[],[],0
    for p,f,r_,*_ in T_: vs.append(p); fs+=[tuple(i+b0 for i in q) for q in f]; rt.append(r_); b0+=len(p)
    me=bpy.data.meshes.new(name); me.from_pydata(np.concatenate(vs).tolist(),[],fs); me.polygons.foreach_set("use_smooth",np.ones(len(fs),bool)); o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); a=me.attributes.new("raiz","FLOAT","POINT"); a.data.foreach_set("value",np.concatenate(rt).astype(np.float32)); a=me.attributes.new("arriba","FLOAT","POINT"); a.data.foreach_set("value",np.concatenate([np.full(len(p),x[3]) for x in T_ for p in x[:1]]).astype(np.float32)); return o
TH=teeth(20,20); teeth_o=made("dientes",TH); lowt=made("L_dientes",teeth(5,4))
for *_,up,rt,w in TH: (GU if up>0 else GD).ell(rt,(w*.52,.0058,.0075),.004)
gum=layer(H,np.minimum(GU.D,GD.D),"encia"); tongue=TO.mesh("lengua"); info(gum,(.30,.045,.04),.75); info(tongue,(.33,.060,.055),.7)
lowh=layer(H,np.minimum.reduce([H.D,MD,SD,GU.D,GD.D,TO.D]),"L_cabeza"); setV(lowh,snout(V(lowh),N(lowh))); say("cabeza",len(head.data.vertices))
# labios despellejados y jirones de la mejilla
ls=np.linspace(0,AL,90); lips=[]
for s in(-1,1):
    for up in(1,-1):
        P_=[]
        for l in ls: p=at(l); q=at(min(l+.003,AL))-at(max(l-.003,0)); o_=u([abs(q[1])+1e-6,abs(q[0]),0]); P_.append(p+o_*.0058+np.array([0,0,up*(gape(p[1])+.0012)]))
        P_=np.array(P_); P_[:,0]*=s; ok=HP(P_)>.0005; r1=.0031*(1-.35*np.linspace(0,1,90)**3); P_+=np.c_[fbm(P_,90,s+up),fbm(P_,90,7+s+up),fbm(P_,60,3+s)]*.0011; j=0
        while j<90:
            if not ok[j]: j+=1; continue
            e=j
            while e<90 and ok[e]: e+=1
            if e-j>4: q=np.minimum(np.arange(e-j),np.arange(e-j)[::-1])/5.; lips.append((P_[j:e]+CH,r1[j:e]*np.clip(q,.15,1)))
            j=e
tubes("labio",lips,mat("labio",(.055,.008,.008),.25,.25,coat=.9),3)
def ear(s,cut,lean,seed):
    n1,n2=70,46; a=np.linspace(0,1,n1)[:,None]; b=np.linspace(-1,1,n2)[None]; W=.031*(1-a)**.62*(1+.45*a)+.0006; X=b*W; Zz=a*.098*np.ones_like(b); Yy=.020*(b*b)*(1-a*.6)-.018*a*a
    P_=np.stack([X,Yy*np.ones_like(X),Zz],-1).reshape(-1,3); P_+=.0016*np.stack([fbm(P_,60,seed+i) for i in range(3)],1); aa=(a*np.ones_like(b)).ravel(); bb=(np.ones_like(a)*b).ravel(); nn=fbm(P_,95,seed); keep=(aa<cut+.10*nn+.12*bb*(cut<.9))&~(np.abs(aa-.60)<.10*(np.abs(bb)-.25))
    M=np.array(Euler((math.radians(-14),math.radians(lean*s),math.radians(-28*s))).to_matrix()); P_=P_@M.T+np.array([s*.055,-.040,.058]); f=[(i*n2+j,i*n2+j+1,(i+1)*n2+j+1,(i+1)*n2+j) for i in range(n1-1) for j in range(n2-1)]; f=[q for q in f if all(keep[k] for k in q)]
    me=bpy.data.meshes.new("oreja"); me.from_pydata((P_+CH).tolist(),[],f); me.polygons.foreach_set("use_smooth",np.ones(len(f),bool)); o=bpy.data.objects.new("oreja"+("D" if s>0 else "I"),me); bpy.context.collection.objects.link(o); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm,geom=[x for x in bm.verts if not x.link_faces],context="VERTS"); bm.to_mesh(me); bm.free(); m=o.modifiers.new("s","SOLIDIFY"); m.thickness=.0040; m.offset=0; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier="s"); return info(o,(.27,.17,.155),.35)
ears=[ear(1,1.5,30,2.),ear(-1,.50,36,9.)]
for o in(head,meath,skull,gum,tongue,teeth_o,lowh,lowt): setV(o,V(o)+CH)
# ---------- ojos, párpados, garras y collar ----------
def eye_mat():
    m=bpy.data.materials.new("ojo"); m.use_nodes=True; nt=m.node_tree; n=nt.nodes.new; L=nt.links.new; b=next(x for x in nt.nodes if x.type=="BSDF_PRINCIPLED"); g=n("ShaderNodeTexCoord"); sx=n("ShaderNodeSeparateXYZ"); L(g.outputs["Object"],sx.inputs[0]); cx=n("ShaderNodeCombineXYZ"); L(sx.outputs[0],cx.inputs[0]); L(sx.outputs[1],cx.inputs[1]); ln=n("ShaderNodeVectorMath"); ln.operation="LENGTH"; L(cx.outputs[0],ln.inputs[0]); dv=n("ShaderNodeMath"); dv.operation="DIVIDE"; dv.inputs[1].default_value=ER; L(ln.outputs["Value"],dv.inputs[0])
    def ramp(st):
        c=n("ShaderNodeValToRGB"); e=c.color_ramp.elements; e[0].position=0; e[0].color=(*st[0][1],1); e[1].position=1; e[1].color=(*st[-1][1],1)
        for p,k in st[1:-1]: x=e.new(p); x.color=(*k,1)
        L(dv.outputs[0],c.inputs[0]); return c.outputs[0]
    k0=(.002,.002,.002); col=ramp([(0,k0),(.085,k0),(.13,(1,.02,.003)),(.32,(1,.004,.001)),(.42,(.30,.002,.001)),(.455,(.02,.001,.001)),(.50,(.04,.001,.001)),(.57,(.85,.008,.002)),(.72,(.40,.004,.002)),(.86,(.10,.004,.003)),(1,(.10,.006,.005))]); em=ramp([(0,(0,0,0)),(.085,(0,0,0)),(.13,(1,.03,.006)),(.34,(1,.012,.003)),(.43,(.16,.002,.001)),(.50,(.05,.001,0)),(.57,(.95,.012,.003)),(.72,(.35,.004,.001)),(.88,(0,0,0)),(1,(0,0,0))])
    f=n("ShaderNodeMix"); f.name="EMISION"; f.data_type="RGBA"; f.inputs[0].default_value=0; L(em,f.inputs[6]); L(col,b.inputs["Base Color"]); L(f.outputs[2],b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value=2.2; b.inputs["Roughness"].default_value=.08; b.inputs["Coat Weight"].default_value=1; return m
em_=eye_mat(); lidm=mat("parpado",(.085,.012,.010),.35,.2,coat=.6)
for s,nm_ in((-1,"I"),(1,"D")):
    c=pl((s*.0405,.0735,.0285)); look=u((s*.03,1,.03)); o=ball("Ojo"+nm_,c,ER,em_); o.rotation_euler=Vector(look).to_track_quat("Z","Y").to_euler()
    an=np.linspace(0,2*np.pi,49); ex=u(np.cross(look,[0,0,1])); ez=np.cross(ex,look); rim=np.array([c+look*(.0078+.0006*math.sin(5*q+s))+ex*math.cos(q)*.0163+ez*math.sin(q)*.0150 for q in an]); tubes("cerco",[(rim,.0027+.0007*np.sin(an*3+s))],lidm,2)
    # párpado: media cáscara que en reposo está vuelta hacia dentro de la ceja y al cerrarse gira sobre el ojo
    vs,fs=[],[]; nu,nv=16,7
    for i in range(nv+1):
        for j in range(nu+1): el=math.radians(-6+102*i/nv); az=math.pi*j/nu; d=ex*math.cos(az)+(ez*math.cos(el)-look*math.sin(el))*math.sin(az); vs.append(c+d*(ER+.0011))
    for i in range(nv):
        for j in range(nu): a=i*(nu+1)+j; fs.append((a,a+1,a+nu+2,a+nu+1))
    me=bpy.data.meshes.new("p"); me.from_pydata(vs,[],fs); me.polygons.foreach_set("use_smooth",np.ones(len(fs),bool)); o=bpy.data.objects.new("Parpado"+nm_,me); bpy.context.collection.objects.link(o); me.materials.append(lidm)
claw=[]
for s in(-1,1):
    for paw in("Fingers","Toes"):
        for dx in(-.026,-.009,.009,.026): c=J[paw]*[s,1,0]; claw.append(fang(c+[dx,.042+(.028 if abs(dx)<.02 else .016),.021],(dx*3,1,-.12),R.uniform(.022,.032),.0048,(0,.0,-.011)))
tubes("garras",claw,mat("garra",(.018,.013,.010),.35,coat=.5))
steel=mat("acero",(.30,.30,.29),.38,metal=.55); nt=steel.node_tree; b=next(x for x in nt.nodes if x.type=="BSDF_PRINCIPLED"); no=nt.nodes.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value=11; no.inputs["Detail"].default_value=8; cr=nt.nodes.new("ShaderNodeValToRGB"); e=cr.color_ramp.elements; e[0].position=.42; e[0].color=(.42,.42,.40,1); e[1].position=.60; e[1].color=(.085,.030,.013,1); tc=nt.nodes.new("ShaderNodeTexCoord"); nt.links.new(tc.outputs["Object"],no.inputs["Vector"]); nt.links.new(no.outputs[0],cr.inputs[0]); nt.links.new(cr.outputs[0],b.inputs["Base Color"])
cx_=np.array([1.,0,0]); cy_=np.cross(CN,cx_); RX,RY=.076,.080
def band(name,n,prof):
    a=np.linspace(0,2*np.pi,n,endpoint=False); pv=[]
    for q in a:
        d=cx_*math.cos(q)*RX+cy_*math.sin(q)*RY; o_=u(d); pv+=[CC+d+o_*r_+CN*z for r_,z in prof]
    k=len(prof); me=bpy.data.meshes.new(name); me.from_pydata([list(p) for p in pv],[],[(i*k+j,((i+1)%n)*k+j,((i+1)%n)*k+(j+1)%k,i*k+(j+1)%k) for i in range(n) for j in range(k)]); o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); me.materials.append(steel); return o
col=band("collar",96,[(0,-.017),(.006,-.017),(.006,.017),(0,.017)]); m=col.modifiers.new("b","BEVEL"); m.width=.0015; m.segments=2; band("L_collar",26,[(0,-.017),(.0062,-.0165),(.0062,.0165),(0,.017)])
for q in np.linspace(0,2*np.pi,14,endpoint=False): d=cx_*math.cos(q)*RX+cy_*math.sin(q)*RY; ball("remache",CC+d+u(d)*.006,.0042,steel)
front=CC+cy_*RY; fn=u(cy_)
def ring(c,n,r,t,name="aro"):
    bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=t,major_segments=28,minor_segments=8,location=c); o=bpy.context.object; o.name=name; o.rotation_euler=Vector(n).to_track_quat("Z","Y").to_euler(); bpy.ops.object.shade_smooth(); o.data.materials.append(steel); return o
RG=front+fn*.010-np.array([0,0,.012]); ring(RG,(1,0,.2),.012,.0022,"aro_placa"); TG=RG+np.array([0,.004,-.036])
bpy.ops.mesh.primitive_cube_add(size=1,location=TG); o=bpy.context.object; o.name="placa"; o.scale=(.062,.0026,.044); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); m=o.modifiers.new("b","BEVEL"); m.width=.0012; m.segments=2; o.data.materials.append(mat("placa",(.46,.45,.41),.5,metal=.25)); ROT=Euler((math.radians(6),0,0)); o.rotation_euler=ROT
ink=mat("tinta",(.004,.004,.004),.7)
for tx,sz,dz in(("DOGDI",.0158,-.005),("BIOTERIO 12",.0068,.0125)):
    cu=bpy.data.curves.new("t","FONT"); cu.body=tx; cu.size=sz; cu.align_x="CENTER"; cu.align_y="CENTER"; o=bpy.data.objects.new("letras",cu); bpy.context.collection.objects.link(o); cu.materials.append(ink); RM=ROT.to_matrix(); o.location=Vector(TG)+RM@Vector((0,.0017,dz)); o.rotation_euler=(RM@Euler((math.radians(90),0,math.radians(180))).to_matrix()).to_euler()
CHP=CC+cx_*(RX+.012)+np.array([0,.0,-.012])
for i in range(7): ring(CHP-np.array([0,0,.0165*i]),(1,0,0) if i%2 else (0,1,0),.0072,.0021,"cadena")
# ---------- materiales ----------
WO=[(bk((-.082,-.03,-.03)),.05,(.12,.012,.010),.85),(J["Shin"]+[.036,-.03,-.03],.05,(.10,.01,.01),.8),((0,-.12,.47),.05,(.10,.01,.01),.7)]; WO=[(tuple(map(float,c)),*r) for c,*r in WO]; eyes=[pl((s*.0405,.0735,.0285)) for s in(-1,1)]
for o,k in((boneb,1.),(skull,2.6)): horror(o,.80,1.0,veins=.75,vscale=16*k,vcol=(.055,.022,.012),blood=.20,bscale=7*k,wet=.18,sss=.10,bump=.7,grain=210)
for o in(meatb,meath): horror(o,1.05,.85,veins=.5,vscale=60,vcol=(.32,.16,.12),blood=.2,bscale=18,wet=.85,sss=.15,bump=1.,grain=95)
horror(body,.72,.80,veins=.8,vscale=22,vcol=(.05,.012,.03),blood=.34,bscale=5,wet=.10,sss=.12,bump=.7,spots=WO+[((0,.27,.52),.10,(.06,.005,.004),.75)])
horror(head,.78,.80,veins=.8,vscale=34,vcol=(.06,.010,.022),blood=.30,bscale=13,wet=.22,sss=.12,bump=.6,spots=[(tuple(pl((s*.080,-.018,.028))),.036,(.11,.008,.007),.95) for s in(-1,1)]+[(tuple(pl((0,.150,-.048))),.030,(.075,.007,.006),.55),(tuple(pl((0,.160,-.016))),.023,(.006,.004,.004),.98)]+[(tuple(e),.025,(.05,.004,.004),.9) for e in eyes])
for o in ears: horror(o,.85,.9,veins=.8,vscale=45,wet=.12,sss=.25,bump=.5)
horror(gum,1.,.8,veins=.5,vscale=90,vcol=(.03,.002,.004),wet=1,sss=.25,bump=.5); horror(tongue,1.,.8,veins=.6,vscale=70,vcol=(.05,.004,.006),wet=1,sss=.25,bump=.8,grain=420)
tm=mat("diente",(.6,.52,.36),.22,.12,coat=.8); nt=tm.node_tree; n=nt.nodes.new; L=nt.links.new; b=next(x for x in nt.nodes if x.type=="BSDF_PRINCIPLED"); a=n("ShaderNodeAttribute"); a.attribute_name="raiz"; tc=n("ShaderNodeTexCoord"); no=n("ShaderNodeTexNoise"); no.inputs["Scale"].default_value=160; no.inputs["Detail"].default_value=6; L(tc.outputs["Object"],no.inputs["Vector"]); ad=n("ShaderNodeMath"); ad.operation="MULTIPLY_ADD"; ad.inputs[1].default_value=.55; ad.inputs[2].default_value=-.27; L(no.outputs[0],ad.inputs[0]); a2=n("ShaderNodeMath"); L(a.outputs["Fac"],a2.inputs[0]); L(ad.outputs[0],a2.inputs[1])
cr=n("ShaderNodeValToRGB"); e=cr.color_ramp.elements; e[0].position=.05; e[0].color=(.62,.53,.37,1); e[1].position=1; e[1].color=(.10,.022,.012,1); x=e.new(.55); x.color=(.60,.47,.28,1); x=e.new(.80); x.color=(.30,.15,.07,1); L(a2.outputs[0],cr.inputs[0]); n3=n("ShaderNodeTexNoise"); n3.inputs["Scale"].default_value=38; n3.inputs["Detail"].default_value=8; L(tc.outputs["Object"],n3.inputs["Vector"]); mr=n("ShaderNodeMapRange"); mr.inputs[1].default_value=.56; mr.inputs[2].default_value=.66; mr.inputs[4].default_value=.85; L(n3.outputs[0],mr.inputs[0]); mx=n("ShaderNodeMix"); mx.data_type="RGBA"; L(mr.outputs[0],mx.inputs[0]); L(cr.outputs[0],mx.inputs[6]); mx.inputs[7].default_value=(.10,.006,.004,1); L(mx.outputs[2],b.inputs["Base Color"]); teeth_o.data.materials.append(tm)
say("materiales")
# ---------- pelo: largo, revuelto y a mechones ----------
def btone(p):
    """0 oscuro, 1 claro: pecho, garganta, vientre y patas claros; lomo oscuro; el resto, a manchas."""
    e=.05*fbm(p,16,21.,2); m=.34+.75*fbm(p,7.5,31.,3)+.35*fbm(p,24,33.,2); li=np.maximum.reduce([ss(.17,.25,p[:,1]+e)*ss(.80,.62,p[:,2]+e-.35*(p[:,1]-.25)),ss(.24,.13,p[:,2]+e),ss(.52,.45,p[:,2]+e)*ss(.09,.04,np.abs(p[:,0])+e*.5)]); m=m+(.95-m)*li*.85; dk=ss(.050,.018,np.abs(p[:,0])+e*.5)*ss(.60,.64,p[:,2]); return np.clip(m*(1-.8*dk),0,1)
def bmask(p,n):
    m=ss(-.62,-.30,fbm(p,6.5,11.)); q=(p-CB*[0,1,1])@RB; m*=1-.45*ss(.055,.085,np.abs(p[:,0]))*ss(-.13,-.09,q[:,2])*ss(.13,.09,q[:,2])*ss(-.10,-.06,q[:,1])*ss(.09,.05,q[:,1]); m*=ss(.012,.045,p[:,2])
    for c_,r_,*_ in WO: m*=ss(r_*.45,r_*.75,np.linalg.norm(p-np.array(c_),axis=1))
    m*=ss(.016,.024,np.abs((p-CC)@CN))                                                    # el collar aplasta el pelo
    return m*np.where((p[:,1]<-.545)&(p[:,2]<.42),.0,1)*ss(.003,.010,BP(p))
def bf(p):
    f=np.c_[p[:,0]*.5,-1.*ss(.30,.55,p[:,2])-.12,-.38-.7*ss(.55,.30,p[:,2])]; k=ss(.17,.27,p[:,1])*ss(.55,.63,p[:,2]); f=f*(1-k[:,None])+np.c_[p[:,0]*1.5,-.62+0*k,-.78+0*k]*k[:,None]; t=ss(-.42,-.48,p[:,1])[:,None]*ss(.40,.45,p[:,2])[:,None]; return f*(1-t)+np.c_[p[:,0]*2,-.45+0*k,-.9+0*k]*t
def blen(p):
    x=np.abs(p[:,0]); L=.036+0*x; L=np.maximum(L,.058*ss(.13,.22,p[:,1])*ss(.42,.50,p[:,2])); L=np.maximum(L,.060*ss(.040,.015,x)*ss(.62,.66,p[:,2])); L=np.maximum(L,.050*ss(.54,.46,p[:,2])*ss(.40,.44,p[:,2])*ss(-.32,-.25,p[:,1])); L=np.maximum(L,.052*ss(-.33,-.40,p[:,1])*ss(.30,.36,p[:,2])); return L*(.38+.62*ss(.10,.32,p[:,2]))
def braise(p): return .40+.85*ss(.045,.012,np.abs(p[:,0]))*ss(.62,.66,p[:,2])*ss(-.36,-.20,p[:,1])+.15*ss(.2,.3,p[:,1])      # el lomo, erizado
loc=lambda p:p-CH
def hmask(p,n):
    q=loc(p); m=ss(-.60,-.28,fbm(q,20,5.)); D2=d2(q[:,0],q[:,1]); m*=ss(.006,.016,np.abs(q[:,2]-zm(q[:,1]))-gape(q[:,1])*.95)*1.; m*=ss(.013,.022,np.linalg.norm(q-np.array([0,.156,-.016]),axis=1)); m*=~((np.abs(D2)>.012)&(D2<0)&(np.abs(q[:,2]-zm(q[:,1]))<gape(q[:,1])+.012))
    for s in(-1,1): m*=ss(.0205,.026,np.linalg.norm(q-np.array([s*.0415,.0775,.029]),axis=1))
    return m*ss(.002,.007,HP(q))
def htone(p):
    q=loc(p); e=.012*fbm(q,40,31.,2); x=np.abs(q[:,0]); w=ss(.0215,.0165,np.sqrt((x-.036)**2+((q[:,2]-.070)*.9)**2)+e*.6)*ss(.0,.03,q[:,1]); w=np.maximum(w,ss(.0105,.0060,x+e*.5)*ss(.03,.05,q[:,2])); w=np.maximum(w,ss(.012,-.004,q[:,2]+e-.35*np.maximum(x-.05,0))*ss(-.060,-.010,q[:,1]+e)); w=np.maximum(w,ss(.024,.016,x+e)*ss(.085,.105,q[:,1])); m=np.clip(.22+.7*fbm(q,24,35.,3),0,.7); nk_=ss(-.045,-.075,q[:,1])[:,None][:,0]; return np.clip(np.maximum(w,m)*(1-nk_)+btone(p)*nk_,0,1)
def hf(p): q=loc(p); k=ss(-.03,-.075,q[:,1])[:,None]; return np.c_[q[:,0]*3.5,-np.ones(len(p)),-.30-.5*ss(.0,-.05,q[:,2])]*(1-k)+np.c_[p[:,0]*1.5,-.62+0*p[:,0],-.78+0*p[:,0]]*k
def hlen(p): q=loc(p); L=np.interp(q[:,1],[-.09,-.04,.02,.07,.12],[.052,.040,.024,.013,.008]); return np.maximum(L,.020*ss(-.075,-.095,q[:,2])*ss(.13,.10,q[:,1]))
def spots(o,N_,mask,rg):
    me=o.data; me.calc_loop_triangles(); t=np.empty(len(me.loop_triangles)*3,np.int32); me.loop_triangles.foreach_get("vertices",t); t=t.reshape(-1,3); v=V(o); n=N(o); ar=np.linalg.norm(np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]),axis=1); i=rg.choice(len(t),N_,p=ar/ar.sum()); b=rg.random((N_,2)); b=np.where(b.sum(1,keepdims=True)>1,1-b,b); q=np.c_[1-b.sum(1),b]; p=(v[t[i]]*q[...,None]).sum(1); nn=(n[t[i]]*q[...,None]).sum(1); nn/=np.linalg.norm(nn,axis=1,keepdims=True)+1e-9; k=mask(p,nn); j=rg.random(N_)<k; return p[j],nn[j],k[j]
def comb(p,nn,flow,rg,mess=.75,wild=.13):
    f=flow(p); f=f-nn*(f*nn).sum(1,keepdims=True); f/=np.linalg.norm(f,axis=1,keepdims=True)+1e-6; cl=np.stack([fbm(p,34,s_,2) for s_ in(1.,4.,8.)],1); f=f+cl*mess+rg.normal(0,wild,(len(p),3)); f=f-nn*(f*nn).sum(1,keepdims=True)*.8; return f/(np.linalg.norm(f,axis=1,keepdims=True)+1e-6)
CLARO,OSCURO=np.array([.64,.60,.555]),np.array([.016,.0145,.0145]); SANGRE=np.array([.11,.008,.006])
def gore(p):
    """Cuánta sangre seca lleva el pelo: junto a la boca, las costillas y las heridas."""
    q=loc(p); m=ss(.030,.010,np.abs(q[:,2]-zm(q[:,1]))-gape(q[:,1]))*ss(-.045,-.015,q[:,1]); m=np.maximum(m,ss(.026,.006,BP(p))*(p[:,1]<.24)); return np.clip(m*(.55+.9*fbm(p,50,41.,2)),0,.9)
def fur(o,N_,flow,mask,Lf,rs,name,tone,wide,flat=1.):
    """Cada pelo, una tira en tejadillo con su color por punto: oscuro en la raíz. Aquí van tumbados: el volumen lo ponen las tarjetas."""
    p,nn,k=spots(o,N_,mask,R); M=len(p); f=comb(p,nn,flow,R); l=Lf(p)*(.55+.6*R.random(M)); S=5; tt=np.linspace(0,1,S); up_=(rs(p)*flat)[:,None,None]; pts=p[:,None]+(nn[:,None]*(tt-.55*tt**2)[None,:,None]*up_+f[:,None]*(.9*tt**1.1)[None,:,None])*l[:,None,None]; pts[...,2]=np.maximum(pts[...,2],.001); sd=np.cross(f,nn); sd/=np.linalg.norm(sd,axis=1,keepdims=True)+1e-9; w=wide*(1-.85*tt**1.5)*(.7+.6*R.random((M,1)))
    P_=np.stack([pts-sd[:,None]*w[...,None],pts+nn[:,None]*w[...,None]*.7,pts+sd[:,None]*w[...,None]],2).reshape(-1,3); b=(np.arange(M)*S*3)[:,None,None]; r=np.arange(S-1)[None,:,None]*3; F=np.concatenate([b+r+np.array([[[0,1,4,3]]]),b+r+np.array([[[1,2,5,4]]])],1).reshape(-1,4)
    tn=np.clip(tone(p)+R.normal(0,.13,M),0,1); c=OSCURO+(CLARO-OSCURO)*(tn**1.25)[:,None]; g_=gore(p)[:,None]; c=(c*(1-g_)+SANGRE*g_)*np.exp(R.normal(0,.25,(M,1))); c=c[:,None]*(.22+.95*tt[None,:,None]); C=np.repeat(c[:,:,None],3,2).reshape(-1,3)
    me=bpy.data.meshes.new(name); me.vertices.add(len(P_)); me.vertices.foreach_set("co",P_.astype(np.float32).ravel()); me.loops.add(F.size); me.loops.foreach_set("vertex_index",F.astype(np.int32).ravel()); me.polygons.add(len(F)); me.polygons.foreach_set("loop_start",np.arange(0,F.size,4,dtype=np.int32)); me.update(calc_edges=True); me.polygons.foreach_set("use_smooth",np.ones(len(F),bool)); a=me.color_attributes.new("Tono","FLOAT_COLOR","POINT"); a.data.foreach_set("color",np.c_[C,np.ones(len(C))].astype(np.float32).ravel()); ob=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(ob)
    m=bpy.data.materials.get("pelo")
    if not m: m=mat("pelo",(.1,.1,.1),.55); nt=m.node_tree; at_=nt.nodes.new("ShaderNodeVertexColor"); at_.layer_name="Tono"; nt.links.new(at_.outputs[0],next(x for x in nt.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"])
    me.materials.append(m); say(name,M); return ob
up_=lambda p: np.c_[loc(p)[:,0]*1.,-.3+0*p[:,0],1+0*p[:,0]]; eone=lambda p,n:.85*np.ones(len(p)); half_=lambda k: lambda p: k+0*p[:,0]
if FINE or "pelo" in A:
    k=1. if FINE else .35; fur(body,int(340000*k),bf,bmask,blen,braise,"pelo_cuerpo",btone,.00060/k**.5,.45); fur(head,int(170000*k),hf,hmask,hlen,half_(.45),"pelo_cabeza",htone,.00042/k**.5,.5)
    for o,q in zip(ears,(11000,7000)): fur(o,int(q*k),up_,eone,half_(.014),half_(.4),"pelo_"+o.name,half_(.12),.0004)
# tarjetas de pelo del juego: sitio, normal, caída, largo, tono, levante, cabeza y sangre. Repartidas para que ninguna zona quede calva
rt=np.random.default_rng(21); tuf=[]
def cards(o,want,fl,ma,Lf,rs,tone,kind):
    p,nn,k=spots(o,want*14,ma,rt); L=Lf(p); t_=__import__("mathutils").kdtree.KDTree(len(p)); [t_.insert(x,i) for i,x in enumerate(p)]; t_.balance(); lo,hi=.05,1.5
    for _ in range(9):                                                                   # separación según el largo, hasta dar con el número pedido
        g=(lo+hi)/2; free=np.ones(len(p),bool); pick=[]
        for i in range(len(p)):
            if not free[i]: continue
            pick.append(i)
            for _c,j,_d in t_.find_range(p[i],float(L[i]*g)): free[j]=False
        if len(pick)>want: lo=g
        else: hi=g
    i=np.array(pick); p,nn,L=p[i],nn[i],L[i]; f=comb(p,nn,fl,rt,.60,.16); tuf.append(np.c_[p,nn,f,L*(.85+.45*rt.random(len(p))),np.clip(tone(p)+rt.normal(0,.10,len(p)),0,1),rs(p),np.full(len(p),kind),gore(p)]); say("tarjetas",kind,len(p),"separación %.2f"%g)
cards(body,3250,bf,bmask,blen,braise,btone,0); cards(head,1250,hf,hmask,hlen,half_(.48),htone,1)
for i,o in enumerate(ears): cards(o,(70,45)[i],up_,eone,half_(.017),half_(.5),half_(.10),2+i)
np.save(SAL+"mechones.npy",np.concatenate(tuf))
lows=[o for o in bpy.data.objects if o.name.startswith("L_")]
for o in lows: o.hide_render=True
if FINE: bpy.ops.wm.save_as_mainfile(filepath=SAL+"hound_alto.blend",compress=False); say("guardado")
# ---------- vistas ----------
def clear():
    for o in [o for o in bpy.data.objects if o.type in("LIGHT","CAMERA")]: bpy.data.objects.remove(o)
if VIEWS: room(0,-2.2,True); sc.cycles.samples=40; OV=HERE_+"/../../../BuildLogs/Dogdi/"; os.makedirs(OV,exist_ok=True)
for w in VIEWS:
    c=np.array([0,-.05,.46]); f=dict(lado=u([1,.12,0]),frente=u([.75,1,0]),cara=u([.35,1,0]),atras=u([-.8,-1,0]))[w]
    if w=="cara": c=pl((0,.05,-.02)); mood(c,f,.42,1.); camera(c+f*.85,c,62)
    else: mood(c,f,.85,1.2); camera(c+f*2.7+np.array([0,0,.25]),c,55)
    render(OV+"alto_"+w+".png",860,760); clear(); say("vista",w)
