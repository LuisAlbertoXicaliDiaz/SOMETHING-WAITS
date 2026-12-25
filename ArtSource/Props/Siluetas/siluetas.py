"""Quien se asoma entre los pinos y los cuerpos amortajados del menú (usuario, 2026-12-24: «se ven muy flojas», «los cuerpos de atrás se sienten bien feos»).
blender -b --python siluetas.py -- Silueta|Colgado [mirar] <carpeta de este archivo>
Silueta: una malla y sus huesos (Silueta_huesos.bin), para que ande y se agarre al tronco por código. Colgado: dos cuerpos colgados por los tobillos, con el origen en la rama.
Metros; x derecha, y frente, z arriba (Unity: x, z, y)."""
import sys,os,math,time,struct; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,numpy as np
from mathutils import Vector,Euler
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; NAME=A_[0]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print("[SILUETA %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); H=.0055 if LOOK else .0036; PIECES=[]; TUF=[]; RAMP=[((.02,.02,.02),(.02,.02,.02))]*4; STRIP=.004; CAGE,RAY,AOD=.006,.016,.30; R=np.random.default_rng(8)
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1)); bell=lambda x,c,w:np.exp(-((x-c)/w)**2)
_c=open(HERE_+"/../Camioneta/camioneta.py",encoding="utf8").read(); exec(_c[_c.index("def V(o)"):_c.index("def C(*c)")])      # V, Nv y look, los mismos
def C(*c): return np.array(c,float)
def lerp(a,b,t): t=np.asarray(t,float)[:,None]; return np.asarray(a)*(1-t)+np.asarray(b)*t
def piece(part,o,col,rough,goal,bump=(.35,900)): look(o,col,rough,0.,bump); PIECES.append((part,o,goal)); return o
grid=lambda f:[(np.arange(f.n[i])*f.h+f.lo[i]).astype(np.float32).reshape([-1 if j==i else 1 for j in range(3)]) for i in range(3)]
def field_noise(f,sc_,seed,squash=(1,1,1),oct_=3,step=4):
    """Ruido en toda la rejilla, a menor resolución para no tardar."""
    n=np.ceil(f.n/step).astype(int)+1; g=np.stack(np.meshgrid(*[np.arange(k)*step*f.h+f.lo[i] for i,k in enumerate(n)],indexing="ij"),-1).reshape(-1,3); v=noise(g*np.array(squash)+seed,sc_,oct_).reshape(n).astype(np.float32)
    for ax in range(3): i=np.arange(f.n[ax])/step; a=i.astype(int); t=(i-a).astype(np.float32).reshape([-1 if j==ax else 1 for j in range(3)]); v=np.take(v,a,ax)*(1-t)+np.take(v,np.minimum(a+1,v.shape[ax]-1),ax)*t
    return v
def surf(f,z,an,c=(0,0),D=None):
    """Radio de la superficie a una altura, por ángulos."""
    r=np.full(len(an),.62); z=np.broadcast_to(z,len(an))
    for _ in range(140): d=f.at(np.stack([c[0]+np.cos(an)*r,c[1]+np.sin(an)*r,z],1),D); r=np.maximum(r-np.clip(d,.0,.03)*.7-.0004*(d>.001),.01)
    return r
def hand(f,W,to,side,ln=.13,spread=.022,curl=.02):
    """Mano larga y huesuda: palma y cuatro dedos con nudillos, más el pulgar."""
    to=np.asarray(to,float); to/=np.linalg.norm(to); a=np.array([0,1.,0]) if abs(to[1])<.8 else np.array([1.,0,0]); a-=to*(a@to); a/=np.linalg.norm(a); b=np.cross(to,a)*side; P=W+to*.085
    f.cone(W,P,.022,.020,.02,flat=1)
    for i in range(4):
        q=(i-1.5)/1.5; k=P+a*q*.026-to*(.004*q*q); L=ln*(1-.14*q*q); e1=k+to*L*.42+a*q*spread*.5-b*curl*.2; e2=e1+to*L*.34+a*q*spread*.3-b*curl*.7; e3=e2+to*L*.30-b*curl*1.0; f.cone(P-to*.03+a*q*.016,k,.011,.0105,.012); f.path([k,e1,e2,e3],[.0095,.0082,.0074,.0036],.006); [f.ell(x,(.0112,)*3,.006) for x in(k,e1)]
    t0=W+to*.03+a*.018; f.path([t0,t0+a*.040+to*.040,t0+a*.052+to*.085,t0+a*.046+to*.118],[.012,.0095,.0078,.0036],.008)
SKIN,SKIN2,CLOTH,CLOTH2,ROPE,HAIR,BLOOD,MUD=C(.150,.125,.108),C(.060,.046,.040),C(.125,.108,.084),C(.045,.038,.030),C(.150,.108,.062),C(.010,.008,.007),C(.030,.006,.004),C(.045,.036,.026)
def skin_col(p,rough=.55): c=lerp(SKIN,SKIN2,ss(.38,.66,noise(p,9,4))); c=lerp(c,SKIN2*.6,ss(.60,.66,1-np.abs(noise(p*[1,1,.6],14,3)*2-1))*0+ss(.62,.72,noise(p,38,3))*.7); return c*(.75+.5*noise(p,130,2))[:,None]
def strands(part,roots,goal,name="Pelo",r=.0042):
    """Greñas mojadas: cada una, un tubo fino que cae y se junta en la punta."""
    f=None; lo=np.min([q.min(0) for q in roots],0)-.02; hi=np.max([q.max(0) for q in roots],0)+.02; f=Field(lo,hi,H*.85); [f.path(q,np.linspace(r,r*.35,len(q)),.004) for q in roots]; o=f.mesh(name,smooth=1); p=V(o); piece(part,o,HAIR*(.7+.9*noise(p*[1,1,.15],160,2))[:,None],.62,goal)
if NAME=="Silueta":
    JO=dict(Figura=(0,0,0)); f=Field((-.52,-.30,-.02),(.52,.46,2.20),H); sd=(-1,1)
    hip,che,nek,hd=C(0,-.01,1.12),C(0,-.015,1.52),C(0,.045,1.755),C(.018,.135,1.905)
    f.ell(che+[0,.0,.02],(.150,.095,.200),.05); f.cone(hip+[0,0,.02],che-[0,.0,.10],.072,.090,.05); f.ell(hip,(.125,.075,.085),.05); f.ell((0,.075,1.27),(.085,.050,.105),.05,True)      # tórax, cintura seca, pelvis, vientre hundido
    f.cone((0,-.02,1.68),nek,.058,.040,.03); f.cone(nek,hd-[0,.045,.035],.038,.040,.02)
    for i in range(7): f.ell((0,-.085-.012*math.sin(i*.5),1.18+i*.075),(.012,.016,.018),.012)                                                                                      # espinazo
    BON=dict(Cadera=(hip,-1),Pecho=(che-[0,0,.14],0),Cabeza=(nek,1))
    for s in sd:
        S=C(s*.205,-.005,1.700); E=C(s*.300,-.055,1.255); W=C(s*.292,.075,.845); f.cone((s*.02,.075,1.700),S+[0,.012,.012],.014,.013,.012); f.ell(S,(.046,.044,.046),.03); f.cone(S,E,.036,.022,.02); f.ell(E,(.029,.030,.034),.012); f.cone(E,E*.6+W*.4+[0,-.008,0],.026,.027,.02); f.cone(E*.6+W*.4,W,.026,.015,.015); f.ell(W,(.019,.021,.021),.008)
        f.ell((s*.085,-.085,1.60),(.055,.020,.085),.02,rot=Euler((.1,0,s*-.3))); f.cone((s*.03,-.01,1.75),S,.020,.026,.035); hand(f,W,(s*-.02,.10,-1),s)
        for i in range(8):                                                                                                                                                       # costillas
            z=1.655-i*.043; w=.118+.028*math.sin(min(i,6)*.5); an=np.linspace(-1.35,1.25,9); f.path(np.stack([s*w*np.cos(an),-.012+.092*np.sin(an),z-.030*np.sin(an)-.012*(i>5)*np.sin(an)],1),.0072,.007)
        HJ=C(s*.092,-.005,1.085); K=C(s*.118,.045,.600); AN=C(s*.108,-.035,.095); f.cone(HJ,K,.062,.036,.03); f.ell(K,(.040,.042,.050),.018); f.cone(K,K*.65+AN*.35+[0,-.022,0],.035,.036,.02); f.cone(K*.65+AN*.35+[0,-.014,0],AN,.033,.022,.02); f.ell(AN,(.027,.030,.028),.012); f.cone(AN-[0,.03,.055],AN+[s*.012,.10,-.065],.028,.024,.02); f.ell((s*.085,.055,1.165),(.030,.022,.035),.018)
        [f.cone(AN+[s*(.012+(i-2)*.013),.09,-.070],AN+[s*(.016+(i-2)*.017),.150-abs(i-1.5)*.008,-.078],.0115,.0085,.006) for i in range(5)]
        n="Izq" if s<0 else "Der"; BON|={"Brazo"+n:(S,1),"Antebrazo"+n:(E,"Brazo"+n),"Mano"+n:(W,"Antebrazo"+n),"Muslo"+n:(HJ,0),"Pierna"+n:(K,"Muslo"+n),"Pie"+n:(AN,"Pierna"+n)}
    # cabeza: cráneo largo, cuencas vacías, boca abierta de más
    f.ell(hd+[0,-.022,.035],(.076,.098,.088),.02); f.ell(hd+[0,.030,-.030],(.056,.058,.075),.03); f.cone(hd+[0,.045,-.075],hd+[0,.062,-.150],.036,.022,.03); f.ell(hd+[0,.060,.045],(.058,.030,.016),.02)
    for s in sd: f.ell(hd+[s*.045,.045,-.018],(.017,.030,.013),.012); f.cone(hd+[s*.050,.0,-.055],hd+[s*.026,.058,-.140],.012,.012,.02); f.ell(hd+[s*.030,.088,.012],(.021,.034,.019),.010,True); f.ell(hd+[s*.056,.050,-.060],(.014,.034,.030),.018,True)
    f.cone(hd+[0,.078,.026],hd+[0,.094,-.026],.009,.011,.01); [f.ell(hd+[s*.007,.100,-.030],(.005,.010,.007),.003,True) for s in sd]; f.ell(hd+[0,.090,-.095],(.021,.050,.046),.010,True)
    for i in range(7): x=(i-3)*.0058; f.cone(hd+[x,.076-abs(i-3)*.002,-.050],hd+[x,.080-abs(i-3)*.002,-.064],.0030,.0020,.001); f.cone(hd+[x,.070-abs(i-3)*.002,-.142],hd+[x,.076-abs(i-3)*.002,-.128],.0030,.0018,.001)
    f.D+=(field_noise(f,34,3.)-.5)*.008; o=f.mesh("Cuerpo",smooth=1); p=V(o); c=skin_col(p); q=np.linalg.norm((np.c_[np.abs(p[:,0]-hd[0]),p[:,1:]]-[.030,hd[1]+.075,hd[2]+.012])/[.024,.040,.022],axis=1); m_=np.linalg.norm((p-(hd+[0,.075,-.095]))/[.026,.045,.050],axis=1); c=lerp(c,C(.004,.003,.003),np.maximum(ss(1.15,.75,q),ss(1.15,.80,m_))); c=lerp(c,MUD,ss(.42,.05,p[:,2])*.8); low_=ss(.95,.60,p[:,2])*(np.abs(p[:,0])>.2); c=lerp(c,C(.012,.009,.008),low_*.85); piece("Figura",o,c,.55,7600); say("cuerpo",len(p))
    # jirones de tela sobre los hombros y la cintura
    g=Field((-.46,-.34,.36),(.46,.34,1.80),H*1.05); g.ell((0,-.008,1.55),(.180,.118,.200),.04); [(g.cone((s*.06,-.012,1.735),(s*.205,-.005,1.700),.044,.052,.04),g.cone((s*.205,-.005,1.700),(s*.268,-.036,1.40),.052,.060,.03)) for s in sd]; g.cone((0,-.01,1.50),(0,-.005,1.10),.118,.122,.08); g.cone((0,-.005,1.12),(0,-.03,.36),.128,.245,.07)
    X,Y,Z=grid(g); an=np.arctan2(Y,X); fold=np.sin(an*13+3*field_noise(g,3.,1.,(1,1,.5))*6)*.014*ss(1.66,1.0,Z)+(field_noise(g,9,5.,(1,1,.35))-.5)*.050+(field_noise(g,26,6.,(1,1,.4))-.5)*.014; shell=np.abs(g.D+fold)-.0052
    edge=field_noise(g,7.,9.,(1,1,.10),3,3); holes=field_noise(g,8.5,20.,(1,1,.40)); shell=np.maximum(shell,np.minimum(.60+.62*(edge-.40)*1.9,.74)-Z); shell=np.maximum(shell,(holes-.560-.30*np.exp(-(X/.13)**2)*ss(1.32,1.18,Z)-.05*ss(1.3,1.6,Z)+.05*ss(1.0,.6,Z))*.16); shell=np.maximum(shell,Z-1.700-.05*np.abs(X)/.2+.10*ss(.0,.12,Y)*ss(.13,.02,np.abs(X))*1.); shell=np.maximum(shell,.012-f.at(np.stack(np.broadcast_arrays(X,Y,Z),-1).reshape(-1,3)[::1]).reshape(g.n)*1.) if False else shell
    shell=np.where(np.abs(X)>.196,np.maximum(shell,1.455+.16*(edge-.5)*2-Z),shell)                                                                                    # mangas rotas por debajo
    g.D=shell.astype(np.float32); o=g.mesh("Tela",smooth=2)
    def biggest(o,least=900):
        """Quita los retales sueltos en el aire."""
        import bmesh; bm=bmesh.new(); bm.from_mesh(o.data); seen=set(); kill=[]
        for v in bm.verts:
            if v in seen: continue
            st=[v]; seen.add(v); isl=[]
            while st:
                a=st.pop(); isl.append(a)
                for e in a.link_edges:
                    b=e.other_vert(a)
                    if b not in seen: seen.add(b); st.append(b)
            if len(isl)<least: kill+=isl
        bmesh.ops.delete(bm,geom=kill,context="VERTS"); bm.to_mesh(o.data); bm.free(); o.data.update()
    biggest(o,int(2500*(.0036/H)**2)); p=V(o); c=lerp(CLOTH,CLOTH2,ss(.35,.62,noise(p*[1,1,.3],5,4))); c=lerp(c,MUD*.7,ss(1.0,.5,p[:,2])*.7); c=lerp(c,BLOOD,ss(.62,.74,noise(p*[1,1,.4],4,3))*.6)*(.7+.6*noise(p,200,2))[:,None]; piece("Figura",o,c,.88,4600,(.5,1500))
    # tiras que cuelgan de los antebrazos
    h=Field((-.42,-.22,.62),(.42,.16,1.34),H*1.05)
    for s in sd:
        for k in range(9): t=.02+k*.09; a=C(s*.300,-.055,1.255)*(1-t)+C(s*.292,.075,.845)*t; L=R.uniform(.12,.26); q=np.linspace(0,1,7); h.path(np.stack([a[0]+s*.012+.012*np.sin(q*5+k),a[1]-.02-.02*q,a[2]-.018-L*q],1),np.interp(q,[0,.7,1],[.013,.010,.004]),.008)
    o=h.mesh("Tiras",smooth=1); p=V(o); piece("Figura",o,lerp(CLOTH,CLOTH2,ss(.3,.6,noise(p,12,3)))*.8,.88,1500)
    roots=[]; top=hd+[0,-.030,.045]
    for i in range(150):                                                                                                                                                         # nacen en la coronilla, siguen el cráneo y caen
        a=R.uniform(-3.14,3.14); face_=abs(a)<.62
        if face_ and R.random()<.55: continue
        u_=C(math.sin(a),math.cos(a),0); L=R.uniform(.24,.52)*(.72 if face_ else 1); t=np.linspace(.12,1.45,6); arc=top+np.outer(np.sin(t),u_*[.083,.104,0])+np.outer(np.cos(t),[0,0,.093]); q=np.linspace(0,1,8)[1:]; low=arc[-1]+np.outer(q,[0,0,-L])+np.outer(ss(0,.5,q),u_*[.012,.004,0])+np.stack([.012*np.sin(q*5+i),.010*np.cos(q*4+i*2),0*q],1); roots.append(np.r_[arc,low])
    strands("Figura",roots,4200,r=.0062); say("tela y pelo")
else:
    JO=dict(ColgadoA=(0,0,0),ColgadoB=(1.6,0,0)); LIST=[]
    def hung(part,x0,seed,arm,scale,burlap):
        k=scale; z=lambda v:-.50-v*k; f=Field((x0-.50,-.42,z(2.0)-.05),(x0+.50,.42,-.34),H*1.05); P=lambda x,y,v:C(x0+x*k,y*k,z(v))
        for s in(-1,1): f.cone(P(s*.035,0,-.02),P(s*.060,.01,.42),.045*k,.058*k,.05); f.cone(P(s*.060,.01,.42),P(s*.085,0,.86),.066*k,.088*k,.06); f.cone(P(s*.030,.05,-.10),P(s*.035,.0,.0),.036*k,.046*k,.04)
        f.ell(P(0,0,.90),(.165*k,.125*k,.14*k),.07); f.cone(P(0,-.01,.92),P(0,0,1.28),.125*k,.150*k,.07); f.ell(P(0,0,1.34),(.195*k,.125*k,.16*k),.07); f.cone(P(0,0,1.42),P(.02,.03,1.62),.085*k,.080*k,.06); f.ell(P(.025,.035,1.70),(.092*k,.105*k,.125*k),.05); f.cone(P(-.12,.10,1.10),P(.10,.13,1.02),.045*k,.04*k,.05)       # brazos cruzados debajo de la tela
        X,Y,Z=grid(f); an=np.arctan2(Y,X-x0); v=(-.50-Z)/k; ropes=[-.03,.10,.42,.78,1.06,1.30,1.50] if not burlap else [-.03,.08,.36,.66,.70,1.02,1.22,1.47]
        tight=sum(bell(v,r,.045) for r in ropes); f.D+=.016*np.minimum(tight,1.2)-.012; folds=np.abs(np.sin(an*7+seed+field_noise(f,2.6,seed,(1,1,.35))*14))**.8*.019*(1-.55*np.minimum(tight,1))*(.45+1.1*field_noise(f,5,seed+2))*ss(1.62,1.45,v)+(field_noise(f,8,seed+4,(1,1,.30))-.5)*.050+(field_noise(f,24,seed+7,(1,1,.6))-.5)*.012; f.D+=(folds-.010).astype(np.float32)
        body=f.D.copy(); o=f.mesh("Mortaja",smooth=1); p=V(o); vv=(-.50-p[:,2])/k; base,dark=((C(.300,.270,.215),C(.105,.086,.060)) if not burlap else (C(.190,.140,.082),C(.070,.048,.028))); c=lerp(base,dark,ss(.34,.66,noise(p*[1,1,.35]+seed,4.5,4))); c=lerp(c,dark*.6,ss(.52,.70,noise(p*[2.4,2.4,.35]+seed,5,3))*.6)
        wet=ss(.40,.62,ss(1.10,1.72,vv)*.62+noise(p*[1,1,.4]+seed,5,4)*.45)*ss(.95,1.35,vv); c=lerp(c,C(.034,.011,.008),wet*.85); face_=np.linalg.norm((p-P(.025,.14,1.70))/[.05*k,.05,.06*k],axis=1); c=lerp(c,BLOOD*.6,ss(1.3,.5,face_)*.9); weave=(np.sin(p[:,2]*1500)*np.sin((p[:,0]+p[:,1])*1500))*(.16 if burlap else .05); c=c*(.86+.28*noise(p,150,2)+weave)[:,None]; piece(part,o,c,.90-.45*wet,4300,(.45,1300))
        g=Field((x0-.42,-.40,z(1.62)),(x0+.42,.40,.06),H*.95)
        for i,r in enumerate(ropes):
            for t in range(3 if r<.2 else 2): an_=np.linspace(0,2*np.pi,37); zz=z(r)+(t-.7)*.021+.018*np.sin(an_+i*2.1); rr=surf(f,zz,an_,(x0,0),body); rr=np.minimum(rr,.36); rr=np.convolve(np.r_[rr[-3:],rr,rr[:3]],np.ones(5)/5,"same")[3:-3]+.004; g.path(np.stack([x0+np.cos(an_)*rr,np.sin(an_)*rr,zz],1),.0095,.003)
        q=np.linspace(0,1,14)
        for ph in(0,2.1,4.2): g.path(np.stack([x0+.0085*np.cos(q*38+ph),.0085*np.sin(q*38+ph),.04-q*.60],1),.0085,.003)
        g.path([(x0+.05,.06,z(1.06)),(x0+.075,.115,z(1.06)-.06),(x0+.070,.125,z(1.06)-.20),(x0+.085,.12,z(1.06)-.27)],[.009,.009,.008,.011],.003); o=g.mesh("Soga",smooth=1); p=V(o); tw=np.sin(p[:,2]*420+np.arctan2(p[:,1],p[:,0]-x0)*9)*.5+.5; piece(part,o,ROPE*(.40+.75*tw*noise(p,60,2)*1.6)[:,None],.95,3000)
        if arm:
            S,E,W=P(-.17,.06,1.36),P(-.215,.10,1.72),P(-.195,.06,2.02); a=Field(np.minimum(S,W)-[.09,.12,.34],np.maximum(S,W)+[.10,.10,.09],H*.9); a.cone(S,E,.043*k,.034*k,.02); a.ell(E,(.036*k,)*3,.012); a.cone(E,E*.6+W*.4,.034*k,.036*k,.02); a.cone(E*.6+W*.4,W,.035*k,.021*k,.02); hand(a,W,(.10,.10,-1),-1,.10,.016,.030); a.D+=(field_noise(a,40,2.)-.5)*.004; o=a.mesh("Brazo",smooth=1); p=V(o); c=lerp(C(.210,.185,.165),C(.090,.055,.052),ss(.38,.66,noise(p,12,4))); c=lerp(c,C(.055,.022,.022),ss(W[2]+.02,W[2]-.26,p[:,2])*.75); run=ss(.60,.68,noise(p*[4,4,.3],9,2)); c=lerp(c,C(.050,.006,.004),run*.9)*(.8+.4*noise(p,170,2))[:,None]; piece(part,o,c,.5,1500)
        else:
            roots=[]
            for i in range(26): an_=R.uniform(0,6.28); b=P(.025,.035,1.80)+[math.cos(an_)*.05*k,math.sin(an_)*.05*k,0]; L=R.uniform(.16,.36); q=np.linspace(0,1,7); roots.append(b+np.outer(q,[0,0,-L])+np.stack([.012*np.sin(q*4+i),.010*np.cos(q*4+i),0*q],1))
            strands(part,roots,1100,r=.0050)
        say(part)
    hung("ColgadoA",0.,2.,True,1.0,False); hung("ColgadoB",1.6,11.,False,.92,True)
if LOOK:
    top=-1.15 if NAME=="Colgado" else 1.1; cx=.8 if NAME=="Colgado" else 0
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.30,.34,.38,1); w.node_tree.nodes["Background"].inputs[1].default_value=.7
    def lamp(at,e,s): d=bpy.data.lights.new("l","AREA"); d.energy=e; d.size=s; o=bpy.data.objects.new("l",d); o.location=at; o.rotation_euler=(Vector((cx,0,top))-Vector(at)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    lamp((cx-2.2,2.6,top+1.4),160,.8); lamp((cx+2.4,-1.8,top+1),130,1.); sc.cycles.samples=48; sc.render.resolution_x,sc.render.resolution_y=(900,1100) if NAME=="Colgado" else (640,1100); cam=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co); sc.camera=co; cam.lens=50
    S_=[("frente",(cx-.9,4.4,top+.2),(cx,0,top),50),("lado",(cx+4.2,1.6,top+.3),(cx,0,top),50),("cerca",(cx-.35,1.55,1.95) if NAME=="Silueta" else (cx-.6,2.2,top-.5),(cx,0,1.80) if NAME=="Silueta" else (cx-.3,0,top-.5),50)]
    for name,at,to,l in S_: cam.lens=l; co.location=at; co.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/{NAME}_{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
if NAME=="Silueta":
    # pesos por cercanía a cada hueso; la tela de abajo se reparte entre los dos muslos
    names=list(BON); par=[p if isinstance(p,int) else names.index(p) for _,p in BON.values()]; head_=np.array([b[0] for b in BON.values()]); tail=head_.copy()
    for i,p in enumerate(par):
        if p>=0 and names[p] not in("Cadera",): tail[p]=head_[i]
    for i,n in enumerate(names):
        if n=="Cabeza": tail[i]=hd+[0,0,.09]
        elif n.startswith("Mano"): tail[i]=head_[i]+[0,.02,-.26]
        elif n.startswith("Pie") and not n.startswith("Pierna"): tail[i]=head_[i]+[0,.13,-.07]
        elif n=="Pecho": tail[i]=C(0,.0,1.70)
        elif n=="Cadera": tail[i]=C(0,0,1.22)
    rad=np.array([.10 if n in("Cadera","Pecho") else .05 if n=="Cabeza" else .03 for n in names]); b=open(HERE_+"/salida/Silueta.bin","rb").read(); o_=4; ln=struct.unpack_from("<i",b,o_)[0]; o_+=4+ln; n=struct.unpack_from("<i",b,o_)[0]; o_+=8; v=np.frombuffer(b,"<f4",n*3,o_).reshape(-1,3)[:,[0,2,1]].astype(float); d=[]
    for a,t,r in zip(head_,tail,rad): e=t-a; k=np.clip(((v-a)@e)/max(e@e,1e-9),0,1); d.append(np.maximum(np.linalg.norm(v-a-np.outer(k,e),axis=1)-r,.004))
    w=1/np.array(d).T**4; ix=np.argsort(-w,1)[:,:4]; w=np.take_along_axis(w,ix,1); w/=w.sum(1,keepdims=True)
    with open(HERE_+"/salida/Silueta_huesos.bin","wb") as fo:
        fo.write(struct.pack("<i",len(names)))
        for nm,p,a in zip(names,par,head_): nb=nm.encode(); fo.write(struct.pack("<i",len(nb))+nb+struct.pack("<i3f",p,a[0],a[2],a[1]))
        fo.write(struct.pack("<i",n)+ix.astype("<i4").tobytes()+w.astype("<f4").tobytes())
    say("huesos",len(names))
