import sys; sys.path.insert(0,HERE_) if 'HERE_' in globals() else sys.path.insert(0,sys.argv[-1])
from util import *
import cuerpo
A=sys.argv[sys.argv.index("--")+1:-1]; WHO=A[0]; NOW=len(A)>1 and A[1]=="hoy"; Q=int(os.environ.get("Q","48"))
def u(v): v=np.asarray(v,float); return v/np.linalg.norm(v)
bone=(.40,.33,.20); black=(.006,.005,.006)
def shots(parts,face,front,fd,body=None,dist=3.1,near=.8,lens=62,h=1.,k=1.,back=-1.7,floor=0.,wall=True,zc=None):
    """Cuerpo entero y retrato; mismo encuadre para la del juego y el concepto."""
    if cuerpo.JUEGO: return
    sc=bpy.context.scene; sc.cycles.samples=Q; lo,hi=bounds(parts); c=np.array(body if body is not None else (lo+hi)/2); front=u(front); tag="hoy" if NOW else "nuevo"
    room(floor,back,wall); mood(c,front,h,k); EXTRA(c,1.); s=np.array([front[1],-front[0],0]); camera(c+front*dist*1.12+np.array([0,0,.05]),c,52,None); render(f"{OUT}{WHO}_{tag}_cuerpo.png",760,900)
    for o in [o for o in bpy.data.objects if o.type in("LIGHT","CAMERA")]: bpy.data.objects.remove(o)
    fd=u(fd); s=u(np.array([fd[1],-fd[0],0])); face=np.asarray(face,float); world((.03,.045,.06),.25); EXTRA(face,.35)
    light("SPOT",face+fd*1.3+s*.55-np.array([0,0,.35]),face,46*k,(1,.93,.82),.03,40); light("AREA",face-fd*.5-s*.75+np.array([0,0,.35]),face,20*k,(1,.06,.03),.35); light("AREA",face-fd*.35+s*.8+np.array([0,0,.5]),face,11*k,(.45,.7,1),.3)
    camera(face+fd*near,face,lens,5.6); render(f"{OUT}{WHO}_{tag}_cara.png",900,900)
EXTRA=lambda c,k:None
def plain(p): [game(o) for o in p.values()]

def rastreador():
    p=load("bicho_02_quieto_frente"); E=np.array([-.065,1.057,.94]); X=u([.985,.17,0]); Y=u([-.17,.985,0])
    if NOW: return plain(p) or shots(p,E+[0,.02,-.10],(.45,1,.02),(.12,1,.03),near=1.05)
    # costillas y vientre hundido
    s=p["CreatureSkin"]; v=V(s); n=N(s); side=ss(.2,.8,np.abs(n[:,0])); w=ss(-.42,-.30,v[:,1])*ss(.42,.30,v[:,1])*ss(.62,.70,v[:,2])*ss(1.02,.92,v[:,2])*side
    v-=n*(w*(.017*np.maximum(0,np.sin((v[:,1]+.25*v[:,2])*2*np.pi/.062))**1.5))[:,None]; belly=ss(-.45,-.25,v[:,1])*ss(.12,-.05,v[:,1])*ss(.80,.60,v[:,2])*ss(.45,.55,v[:,2]); v[:,2]+=.05*belly; setV(s,v)
    stretch_comps(p["CreatureClaw"],1.7,lambda q:q[:,2])
    T0=V(p["CreatureTooth"]); TL=comps(p["CreatureTooth"])
    def jaw(v):
        y=(v-E)@Y; z=v[:,2]; x=(v-E)@X; t=ss(.90,.74,z)*ss(-.30,-.02,y); v=v.copy(); v[:,2]-=.085*t; v-=Y*(.03*t)[:,None]; v+=X*(x*.10*ss(1.0,.85,z)*ss(-.30,-.05,y))[:,None]; return v
    deform({k:o for k,o in p.items() if k!="CreatureTooth"},jaw); v=T0.copy()
    for i in np.unique(TL):
        j=TL==i; q=T0[j]; z=q[:,2]; hi=q[z>np.quantile(z,.8)]; lw=q[z<np.quantile(z,.2)]; up=np.ptp(hi[:,:2],axis=0).sum()>np.ptp(lw[:,:2],axis=0).sum(); r=(hi if up else lw).mean(0); k=R.uniform(1.15,1.6); v[j]=jaw(r[None])[0]+(q-r)*[1.12,1.12,k]
    setV(p["CreatureTooth"],v)
    legs=lambda v: np.c_[v[:,:2],v[:,2]+.17*ss(.03,.62,v[:,2])]; deform(p,legs); E2=E+[0,0,.17]
    horror(s,.95,.62,veins=.55,vscale=20,vcol=(.10,.012,.012),blood=.35,bscale=4.5,wet=.75,sss=.08,bump=.7,spots=[(tuple(E2-[0,-.02,.17]),.17,(.07,.005,.004),.8),((0,.62,.93),.16,(.07,.006,.005),.6)])
    for k in("CreatureMouth",): horror(p[k],1.1,.55,veins=.7,vscale=60,wet=1,sss=.25,bump=.6)
    horror(p["CreatureTooth"],.9,.8,veins=0,blood=.55,bscale=30,wet=.8,bump=.2); horror(p["CreatureClaw"],.8,.35,veins=0,wet=.4)
    game(p["CreatureEye"])
    t=tree(s); sp=[]; hold=[]
    for y in np.linspace(-.62,.72,34):
        h=t.ray_cast(Vector((R.normal(0,.006)-.03*max(0,y-.5),y,2.5)),Vector((0,0,-1)))
        if h[0]: l=.055+.085*math.exp(-((y-.12)/.3)**2)+R.random()*.03; sp.append(fang(np.array(h[0])-[0,0,.012],(R.normal(0,.18),-.55,1),l,.010,(0,-.03,-.01)))
    tubes("puas",sp,mat("pua",(.05,.035,.025),.35,coat=.4))
    skin=mat("tira",(.045,.012,.010),.25,.2,coat=.9)
    for _ in range(26):                                                       # piel que cuelga del vientre y el cuello
        y=R.uniform(-.35,.72); h=t.ray_cast(Vector((R.uniform(-.09,.09),y,.05)),Vector((0,0,1)))
        if h[0] and h[0].z>.5: hold.append(drip(np.array(h[0])+[0,0,.01],R.uniform(.05,.22),R.uniform(.0016,.0045)))
    tubes("tiras",hold,skin)
    v=V(p["CreatureTooth"]); d=[drip(v[R.integers(len(v))],R.uniform(.05,.26),R.uniform(.0008,.0019)) for _ in range(11)]; lo=v[v[:,2]<np.median(v[:,2])]; up=v[v[:,2]>np.median(v[:,2])]
    d+=[strand(up[R.integers(len(up))],lo[R.integers(len(lo))],.01,.0011) for _ in range(5)]; tubes("baba",d,mat("baba",(.75,.68,.6),.05,alpha=.55,trans=.6,coat=1)); shots(p,E2+[0,.02,-.13],(.45,1,.02),(.12,1,.03),near=1.05)

def huesped():
    p=load("huesped_5_persigue_frente"); M=np.array([-.06,.45,1.60]); U=u([-.24,-.12,.96]); X=u([.96,.02,.27]); F=u(np.cross(U,X)); F=F if F[1]>0 else -F
    if NOW: return plain(p) or shots(p,M+[0,0,.07],(.12,1,0),(-.12,1,-.12),near=1.0)
    def neck(v): w=ss(1.36,1.56,v[:,2])*ss(.05,.2,v[:,1]); return v+np.array([.0,.03,.15])*w[:,None]
    H=np.array([0,.03,.15]); M=M+H; deform(p,neck)
    def jaw(v):                                                               # la boca se descuelga y se abre hacia los lados
        q=v-M; a=q@U; x=q@X; f=q@F; w=ss(.16,.06,np.abs(x))*ss(-.17,-.05,f)*ss(-.30,-.10,a); d=np.where(a<.045,(a-.045)*.42,0); d=np.maximum(d,-.05)
        return v+U*(d*w)[:,None]+X*(x*.30*ss(.10,.0,np.abs(a))*w)[:,None]
    deform(p,jaw,("Face","Throat","Lip","Tooth"))
    for k in("GuestHand","GuestNail"): v=V(p[k]); L=v[:,0]<.02; [v.__setitem__((j,2),(v[j,2].max() if 0 else z)-(z-v[j,2])*1.0) for j,z in()]; setV(p[k],v)
    hv=V(p["GuestHand"]); 
    for s in(-1,1):
        j=(hv[:,0]*s>.03*s*0+0) if s>0 else hv[:,0]<=0
        if not j.any(): continue
        top=np.quantile(hv[j,2],.97); wr=hv[j][hv[j,2]>top-.03].mean(0); tip=hv[j][hv[j,2]<np.quantile(hv[j,2],.03)].mean(0); d=u(tip-wr)
        for k in("GuestHand","GuestNail"): v=V(p[k]); jj=(v[:,0]>0) if s>0 else (v[:,0]<=0); a=(v-wr)@d; v[jj]+=(d*(np.maximum(a-.09,0)*.55)[:,None])[jj]; setV(p[k],v)
    eyes=[np.array([-.132,.448,1.713])+H,np.array([-.048,.450,1.738])+H]; pit=[(tuple(e),.062,(.004,.002,.003),.97) for e in eyes]; mouth=(tuple(M-U*.05),.095,(.07,.005,.005),.6)
    horror(p["GuestFace"],.55,1.05,veins=.75,vscale=26,vcol=(.03,.02,.045),blood=.12,wet=.45,sss=.18,bump=.75,spots=[mouth]+pit)
    for k in("GuestLip","GuestThroat"): horror(p[k],1.,.75,veins=0,wet=1,sss=.2,bump=.6)
    horror(p["GuestTooth"],.75,.62,veins=0,blood=.55,bscale=38,wet=.7,bump=.3); horror(p["GuestSkin"],.5,.65,veins=.9,vscale=20,wet=.5,spots=[((0.0,.42,1.58),.17,(.05,.004,.004),.7)])
    horror(p["GuestHand"],.6,.55,veins=.7,vscale=30,blood=.5,bscale=14,wet=.5); horror(p["GuestNail"],1,.8,veins=0)
    for k in("GuestRobe","GuestGown","SuitDark"): horror(p[k],.6,.55,veins=0,blood=.42,bscale=5.5,wet=.12,sss=0,bump=.5,ao=.9,spots=[((-.02,.35,1.40),.27,(.045,.003,.003),.93),((0,.25,1.15),.20,(.05,.004,.003),.75)])
    for k in("GuestHair","GuestStrand"): horror(p[k],.8,.45,veins=0,wet=.8,sss=0,bump=.2,ao=.5)
    p["GuestEye"].hide_render=True
    for e in eyes: eyeball(e-F*.002,np.array([-.04,1,-.10]),.0215,(.50,.50,.46),.42,.20,sclera=(.60,.52,.42))
    t=tree(p["GuestFace"]); hs=[]; top=M+U*.27-F*.05
    for i in range(64):                                                      # mechones mojados que caen sobre la cara
        x=R.normal(0,.055); x+=.046*np.sign(x) if i%9 else 0; q=top+X*x*.55+F*(.03+R.random()*.04); pts=[]; L=R.uniform(.25,.62)
        for k in range(26):
            a=k/25*L; g=q+X*(x*.55*min(1,a/.12)+.006*math.sin(a*30+i))-U*a*.8-np.array([0,0,a*.2]); h=t.find_nearest(Vector(g+F*.03)); c=np.array(h[0]) if h[0] else g; o=(c+np.array(h[1])*.006) if a<.27 and h[3]<.09 else None; o=o if o is not None else (pts[-1]+np.array([.0008*math.sin(k+i),.0004,-L/25])) if pts else g; pts.append(o)
        pts=np.array(pts); 
        for _ in range(3): pts[1:-1]=(pts[:-2]+2*pts[1:-1]+pts[2:])/4
        hs.append((pts,np.linspace(.0016,.0004,26)*R.uniform(.6,1.3)))
    tubes("pelo",hs,mat("pelo",(.006,.005,.006),.25,coat=.8),2)
    tv=V(p["GuestTooth"]); d=[drip(tv[R.integers(len(tv))],R.uniform(.04,.24),R.uniform(.0008,.0018)) for _ in range(20)]; tubes("baba",d,mat("negra",(.02,.003,.004),.08,coat=1)); shots(p,M+[0,0,.05],(.12,1,0),(-.12,1,-.12),near=1.05,dist=3.5)

def observador():
    p=load("observador_7_ataque"); C=np.array([-.028,.16,1.965])
    if NOW: return plain(p) or shots(p,C,(-.30,1,.0),(.0,1,.02),near=1.05)
    s=p["ObserverSkin"]; v=V(s); w=ss(1.02,1.12,v[:,2])*ss(1.62,1.52,v[:,2])*ss(.20,.14,np.abs(v[:,0])); v[:,0]*=1-.16*w; v[:,1]-=.02*w*ss(0,.05,v[:,1]); setV(s,v)
    stretch_comps(p["ObserverNail"],3.0,lambda q:-np.linalg.norm(q-C*[0,1,.7]-[0,0,0],axis=1)); stretch_comps(p["ObserverTooth"],1.8,lambda q:-np.abs(np.linalg.norm(q-C,axis=1)))
    body=tree(s); flesh=tree(p["ObserverFlesh"]); lids=[]; ey=[]
    # el ojo central, enorme y rojo; los demás, más pequeños
    v=V(p["ObserverEye"]); L=comps(p["ObserverEye"])
    for i in np.unique(L):
        q=v[L==i]; c=(q.max(0)+q.min(0))/2; r=np.ptp(q,axis=0).max()/2; big=r>.03; eyeball(c,np.array([.0,1,.0]) if big else u(np.array([.0,1.6,1.9])-c+R.normal(0,.12,3)),r*(1.12 if big else 1),(.40,.13,.02) if big else (.42,.30,.08),.42,.60 if big else .5,slit=big,sclera=(.34,.17,.12) if big else (.5,.36,.27),emit=.04 if big else 0).rotation_euler.rotate_axis('Z',math.pi/2)
    p["ObserverEye"].hide_render=True
    spots=[]; tries=0; 
    while len(spots)<30 and tries<900:                                         # ojos abiertos en la carne del pecho, cuello y hombros
        tries+=1; o=Vector((R.uniform(-.17,.17),1.,R.uniform(1.03,1.80))); h=body.ray_cast(o,Vector((0,-1,0)))
        if not h[0] or h[1].y<.35 or h[0].y>.16: continue
        c=np.array(h[0]); n=np.array(h[1]); r=R.choice([.007,.010,.013,.018],p=[.35,.3,.22,.13])
        if any(np.linalg.norm(c-a)<(r+b)*1.7 for a,b,_ in spots): continue
        spots.append((c,r,n))
    for c,r,n in spots:
        look=u(np.array([.35,2.4,1.7])-c); eyeball(c-n*r*.35,look,r,(.42,.28,.07),.42,.52,sclera=(.55,.42,.32)); a=u(np.cross(n,[0,0,1])); b=np.cross(n,a); th=np.linspace(0,2*np.pi,25); lids.append((np.array([c-n*r*.05+(a*math.cos(x)*1.12+b*math.sin(x)*.72)*r for x in th]),np.full(25,r*.24)))
    tubes("parpados",lids,mat("parpado",(.035,.010,.012),.3,.2,coat=.8))
    horror(s,.8,.75,veins=.8,vscale=24,vcol=(.12,.015,.012),wet=.85,sss=.05,bump=.75,spots=[(tuple(c),r*2.6,(.13,.018,.014),.8) for c,r,_ in spots[:26]]); horror(p["ObserverFlesh"],1.1,1.25,veins=.8,vscale=38,vcol=(.02,.001,.002),wet=1,sss=.25,bump=.9); horror(p["ObserverTooth"],.8,.8,veins=0,blood=.4,bscale=40,wet=.6); horror(p["ObserverNail"],1,1,veins=0,wet=.6)
    fv=V(p["ObserverFlesh"]); fl=fv[(fv[:,0]<-.125)]; fr=fv[(fv[:,0]>.07)]; fc=fv[(np.abs(fv[:,0]+.028)<.085)&(fv[:,1]>.03)]; st=[]
    for S in(fl,fr):                                                          # hebras de carne entre las dos mitades y el centro
        for _ in range(34):
            a=S[R.integers(len(S))]; b=fc[R.integers(len(fc))]
            if abs(a[2]-b[2])<.07: st.append(strand(a,b,R.uniform(.004,.05),R.uniform(.0012,.0045)))
    tubes("hebras",st,mat("hebra",(.16,.012,.012),.15,.3,coat=1)); ins=[]
    tv=V(p["ObserverTooth"]); 
    for _ in range(46):                                                       # dientes en corona alrededor del ojo grande
        a=R.random()*2*np.pi; o=C+np.array([math.cos(a)*.062,.10,math.sin(a)*.115]); h=flesh.ray_cast(Vector(o),Vector((0,-1,0)))
        if h[0]: ins.append(fang(np.array(h[0])-[0,.006,0],(-math.cos(a)*.55,1,-math.sin(a)*.6),R.uniform(.022,.048),.0032,(-math.cos(a)*.008,0,-math.sin(a)*.012)))
    tubes("corona",ins,mat("diente",bone,.25,.1,coat=.7)); d=[drip(fv[i],R.uniform(.05,.3),R.uniform(.0008,.0022)) for i in R.choice(np.flatnonzero(fv[:,2]<1.92),22)]; tubes("baba",d,mat("negra",(.05,.004,.004),.06,coat=1)); shots(p,C,(-.30,1,.0),(.0,1,.02),near=1.05,dist=3.5)

def trepador():
    p=load("trepador_7_suelo"); E=np.array([.0,.655,.57]); M=np.array([-.065,.735,.485])
    if NOW: return plain(p) or shots(p,(-.03,.70,.52),(.35,1,.22),(-.12,1,.10),dist=3.0,near=.95)
    G=.26
    def rise(v): return np.c_[v[:,:2]*(1+.10*ss(.35,.85,np.hypot(v[:,0],v[:,1]))[:,None]),v[:,2]+G*ss(.06,.42,v[:,2])]
    b=p["climber_body"]; v=V(b); n=N(b); core=ss(.30,.20,np.abs(v[:,0]))*ss(-.55,-.40,v[:,1])*ss(.50,.40,v[:,1]); rib=core*ss(-.05,.05,v[:,1]+.02)*ss(.2,.8,np.abs(n[:,0])+.4*np.abs(n[:,2])); v-=n*(.012*rib*np.maximum(0,np.sin(v[:,1]*2*np.pi/.05)))[:,None]; setV(b,v)
    deform(p,rise); up=np.array([0,0,G]); E=E+up; M=M+up
    stretch_comps(p["ClimberTooth"],1.5,lambda q:np.linalg.norm(q-M,axis=1),1.9); stretch_comps(p["ClimberClaw"],2.2,lambda q:q[:,2],.9)
    ex=[(-.056,.640,.595),(.054,.680,.555)]; pit=[(tuple(np.array(e)+up),.062,(.02,.004,.008),.9) for e in ex]
    horror(p["climber_head"],.8,.72,veins=.85,vscale=24,vcol=(.035,.015,.05),blood=.10,wet=.6,sss=.22,bump=.7,spots=pit+[(tuple(M),.12,(.10,.004,.004),.8)]); horror(b,.75,.72,veins=.9,vscale=17,vcol=(.04,.02,.055),blood=.22,bscale=4,wet=.5,sss=.2,bump=.6)
    horror(p["CreatureMouth"],1.1,.6,veins=.5,vscale=60,wet=1,sss=.2); horror(p["ClimberTooth"],.8,.75,veins=0,blood=.5,bscale=45,wet=.7); horror(p["ClimberClaw"],1,.6,veins=0); horror(p["GuestStrand"],1,.8,veins=0,sss=0); p["ClimberDrool"].hide_render=True
    ev=p["ClimberEye"]; ev.data.materials.clear(); ev.data.materials.append(mat("ojo_negro",(.003,.002,.003),.04,coat=1))
    for e in ex: e=np.array(e)+up; look=u(np.array([-.12,1,.10])); h=tree(ev).ray_cast(Vector(e+look*.2),Vector(-look)); o=np.array(h[0]) if h[0] else e+look*.022; ball("pupila",o-look*.0012,.0034,mat("brillo",(.9,.85,.7),.3,emit=(1,.82,.55,2.2)))
    t=tree(b); sp=[]; ve=[]
    for y in np.linspace(-.52,.42,20):                                         # vértebras que empujan la piel y la rompen
        h=t.ray_cast(Vector((0,y,2.5)),Vector((0,0,-1)))
        if h[0]: q=np.array(h[0]); ball("vertebra",q-[0,0,.010],.0185,b.data.materials[0],(1,.75,1)); sp.append(fang(q,(R.normal(0,.1),-.6,1),R.uniform(.035,.075),.0065,(0,-.015,-.004)))
    tubes("espinas",sp,mat("hueso",bone,.4,.1,coat=.5)); hd=tree(p["climber_head"]); hs=[]; hv=V(p["climber_head"]); hn=N(p["climber_head"]); top=np.flatnonzero((hn[:,2]>.35)&(hv[:,1]<.66))
    for i in R.choice(top,170):                                               # pelo ralo y mojado que cuelga
        q=hv[i]; o=q-np.array([.0,.52,.80]); o=u(o*[1,.4,.2]); L=R.uniform(.12,.55); tt=np.linspace(0,1,18); pt=q+np.c_[o[0]*.10*np.sqrt(tt)+.006*np.sin(tt*9+i),o[1]*.05*tt,.012*np.sin(tt*3)-L*tt**1.5]; hs.append((pt,np.linspace(.0011,.0003,18)))
    tubes("pelo",hs,mat("pelo",black,.3,coat=.7),2)
    tt=np.linspace(0,1,40); f=u([-.12,.8,-.55]); lg=M-f*.03+f*(.17*np.minimum(tt*1.6,1))[:,None]+np.c_[.035*np.sin(tt*8)*tt,.03*tt,-.30*tt**2]; tubes("lengua",[(lg,.012*(1-tt)**.6+.0025)],mat("lengua",(.20,.018,.02),.2,.35,coat=1)); tv=V(p["ClimberTooth"]); d=[drip(tv[R.integers(len(tv))],R.uniform(.05,.38),R.uniform(.0008,.002)) for _ in range(24)]; tubes("baba",d,mat("baba",(.6,.45,.4),.05,alpha=.6,trans=.5,coat=1)); shots(p,np.array([-.03,.70,.52])+up,(.35,1,.22),(-.12,1,.10),dist=3.0,near=.95)

def cabrio():
    p=load("cabrio_1_quieto"); hv=V(p["goat_head"]); T=hv[:,2].max()
    if NOW: return plain(p) or shots(p,(0,.62,1.80),(.18,1,.0),(.10,1,.02),near=1.15,dist=3.7)
    # ojos (ámbar) dentro de la malla de la cabeza: se buscan por simetría a la altura de las órbitas
    def jaw(v): t=ss(1.735,1.66,v[:,2])*ss(.50,.62,v[:,1])*ss(1.50,1.58,v[:,2]); v=v.copy(); v[:,2]-=.125*t; v[:,1]-=.035*t; return v
    deform(p,jaw,("goat_head","Tooth","Mouth","Drool"))
    def horn(v): w=ss(1.985,2.10,v[:,2])*ss(.17,.12,np.abs(v[:,0]-.0)*0+.0); v=v.copy(); a=np.maximum(v[:,2]-1.99,0); v[:,2]+=a*.75; v[:,0]*=1+a*1.3; return v
    deform(p,horn,("goat_head","GoatBlood"))
    b=p["goat_body"]; v=V(b); n=N(b); w=ss(.20,.14,np.abs(v[:,0]))*ss(1.12,1.18,v[:,2])*ss(1.48,1.40,v[:,2])*ss(.0,.5,n[:,1]+.5*np.abs(n[:,0])); v-=n*(.012*w*np.maximum(0,np.sin((v[:,2]-.25*np.abs(v[:,0]))*2*np.pi/.042)))[:,None]; bel=ss(1.0,1.06,v[:,2])*ss(1.20,1.12,v[:,2])*ss(.2,.8,n[:,1]); v[:,1]-=.04*bel
    for s in(-1,1): j=(v[:,0]*s>.27); a=np.maximum(1.0-v[:,2],0); v[j,2]-=(a*.38)[j]                 # brazos y dedos más largos
    if '__huesos' in p: h_=V(p['__huesos']); j=np.abs(h_[:,0])>.27; h_[j,2]-=(np.maximum(1.0-h_[:,2],0)*.38)[j]; setV(p['__huesos'],h_)
    setV(b,v); v=V(p["ClimberClaw"]); j=(np.abs(v[:,0])>.24)&(v[:,2]>.4); v[j,2]-=((1.0-v[:,2])*.38)[j]; setV(p["ClimberClaw"],v); stretch_comps(p["ClimberClaw"],1.5,lambda q:q[:,2]); stretch_comps(p["ClimberTooth"],1.3,lambda q:np.abs(q[:,2]-1.62),1.4); v=V(p["GoatBlood"])
    h=p["goat_head"]; v=V(h); m=horror(h,.45,.40,keep=[((.110,.673,1.875),.027),((-.096,.675,1.885),.027)],veins=.45,vscale=26,blood=.22,bscale=8,wet=.5,sss=.12,bump=.7,spots=[((0,.80,1.70),.12,(.07,.004,.004),.9),((.0,.74,1.60),.11,(.05,.003,.003),.9),((.0,.80,1.78),.115,(.34,.27,.17),.95),((.0,.70,1.93),.06,(.34,.27,.17),.9),((-.03,.60,1.96),.06,(.09,.006,.005),.85)])
    horror(b,.40,.30,veins=.95,vscale=13,vcol=(.32,.018,.006),blood=.36,bscale=4.5,wet=.5,sss=.16,bump=.6,spots=[((0,.12,1.45),.20,(.06,.004,.003),.9),((.4,.2,.75),.2,(.05,.003,.003),.9),((-.4,.2,.75),.2,(.05,.003,.003),.9)])
    for k in("GoatMane","GoatFur"): horror(p[k],.5,.34,veins=0,wet=.4,sss=0,bump=0,ao=.6,blood=.3,bscale=7)
    horror(p["GoatBlood"],1,.8,veins=0,wet=1); horror(p["ClimberTooth"],.6,.9,veins=0,blood=.45,bscale=45,wet=.6); horror(p["CreatureMouth"],1,.6,veins=0,wet=1); horror(p["ClimberClaw"],1,.7,veins=0); p["ClimberDrool"].hide_render=True; return p,hv
def cabrio_fin(p):
    t=tree(p["goat_head"]); hc=np.array([0,.62,1.80]); fd=u(np.array([.10,1,.02])); cam=Vector(hc+fd*1.15); q=(Vector(hc)-cam).to_track_quat("-Z","Y")
    for px,py in((207,237),(408,228)):
        d=q@Vector(((px-310)/620*36/62,(310-py)/620*36/62,-1)).normalized(); c=np.array(t.ray_cast(cam,d)[0]); g=[]
        for k in range(7):                                                    # sangre que llora
            o=c+np.array([np.sign(c[0])*R.uniform(-.018,.010),0,-.020]); pts=[]
            for z in np.linspace(0,R.uniform(.05,.17),14): h=t.find_nearest(Vector(o+np.array([-np.sign(c[0])*z*.18,.01,-z]))); pts.append(np.array(h[0])+np.array(h[1])*.0006)
            g.append((np.array(pts),np.linspace(.0024,.0010,14)))
        tubes("llanto",g,mat("llanto",(.09,.003,.003),.1,coat=1))
    horn=mat("cuerno",(.030,.022,.017),.45,coat=.35); hs=[]
    for px,py in((207,237),(408,228)):                                        # brasas al fondo de las cuencas
        d=q@Vector(((px-310)/620*36/62,(310-py)/620*36/62,-1)).normalized(); c=np.array(t.ray_cast(cam,d)[0]); sg=np.sign(c[0]); e=c-u([sg*.6,.8,0])*.006
        h=t.ray_cast(Vector((sg*1.,.50,1.955)),Vector((-sg,0,0))); b0=np.array(h[0]) if h[0] else np.array([sg*.10,.50,1.955]); tt=np.linspace(0,1,150); a=math.radians(70)+tt*math.radians(400); r=.165*(1-.62*tt); Yc=b0[1]-.165*math.cos(a[0]); Zc=b0[2]-.165*math.sin(a[0])
        pt=np.c_[b0[0]-sg*.02+sg*(.03+.25*tt**.8),Yc+r*np.cos(a),Zc+r*np.sin(a)]; hs.append((pt,.043*(1-tt)**.75*(1+.07*np.sin(tt*2*np.pi*40))+.0015))
    for a in np.linspace(-1,1,7):                                             # corona de púas en la frente
        h=t.ray_cast(Vector((a*.062,2,1.945+.03*(1-a*a))),Vector((0,-1,0)))
        if h[0]: hs.append(fang(np.array(h[0])-[0,.01,0],(a*.7,.55,1),.045+.055*(1-abs(a)),.0085,(0,-.012,.01)))
    tubes("cuernos",hs,horn); bt=tree(p["goat_body"]); em=mat("brasa",(1,.12,.01),.5,emit=(1,.075,.006,2.4)); mk=[]
    def skin(x,z): h=bt.ray_cast(Vector((x,2,z)),Vector((0,-1,0))); return np.array(h[0])+np.array([0,.0008,0]) if h[0] and h[0].y>-.2 else None
    def scar(q0,q1,n=30):
        l=[skin(*(np.array(q0)*(1-k)+np.array(q1)*k+R.normal(0,.0026,2))) for k in np.linspace(0,1,n)]; l=[x for x in l if x is not None]
        if len(l)>3: mk.append((np.array(l),R.uniform(.0006,.0036,len(l))))
    cx_,cz_,rr=0.,1.36,.092; st=[(cx_+rr*math.sin(k*2*np.pi/5+np.pi),cz_+rr*math.cos(k*2*np.pi/5+np.pi)) for k in range(5)]
    for k in range(5): scar(st[k],st[(k+2)%5])
    for k in range(12): f0,f1=k*np.pi/6,(k+1)*np.pi/6; scar((cx_+rr*1.12*math.sin(f0),cz_+rr*1.12*math.cos(f0)),(cx_+rr*1.12*math.sin(f1),cz_+rr*1.12*math.cos(f1)),10)
    pass
    tv=V(p["ClimberTooth"]); mz=np.median(tv[:,2]); L=comps(p["ClimberTooth"]); fg=[]
    for k in R.permutation(np.unique(L))[:26]:
        z=tv[L==k]; m_=z.mean(0); up=m_[2]>mz; fg.append(fang(m_,(m_[0]*2.5,.35,-1 if up else 1),R.uniform(.030,.070),.0058,(0,-.012,0)))
    tubes("colmillos",fg,mat("colmillo",(.36,.28,.16),.3,.1,coat=.7))
    d=[drip(tv[R.integers(len(tv))],R.uniform(.05,.32),R.uniform(.0009,.0022)) for _ in range(26)]; tubes("sangre",d,mat("sangre",(.07,.003,.003),.08,coat=1)); shots(p,(0,.62,1.80),(.18,1,.0),(.10,1,.02),near=1.15,dist=3.7)
def residente():
    from mathutils import noise,Euler
    global EXTRA; EXTRA=lambda c,k:(light('AREA',np.asarray(c)+np.array([-1.7,.75,.55])*k,c,48*k*k,(1,.05,.02),.6*k),light('AREA',np.asarray(c)+np.array([.55,1.0,-1.0])*k,c,26*k*k,(1,.86,.66),.25*k))
    p=load("residente_6_brama"); hd=V(p["resident_head"]); C=(hd.max(0)+hd.min(0))/2; print("CABEZA",C,hd.min(0),hd.max(0)); C=np.array([C[0],C[1]+.02,C[2]])
    for k in("resident_head","ClimberTooth","CreatureMouth"): p[k].hide_render=True
    # cara partida: el relieve y la lámina que ya usa el juego
    W,H,SC=(48,64,.00064) if NOW else (240,320,.00068); vs=[];uv=[];f=[]; B=lambda x,y,cx,cy,rx,ry: math.exp(-((x-cx)**2/rx**2+(y-cy)**2/ry**2))
    for j in range(H+1):
        for i in range(W+1):
            a=-1+2*i/W; b=-1+2*j/H; ex=a*math.sqrt(1-b*b*.5); ey=b*math.sqrt(1-a*a*.5); px=247+ex*203; py=337+ey*318; z=.185*math.sqrt(max(0,1-ex*ex-ey*ey))+.030*B(px,py,190,430,34,62)+.012*B(px,py,110,262,80,26)+.010*B(px,py,330,262,80,26)-.020*B(px,py,340,335,58,42)-.030*B(px,py,265,430,30,120)+.012*B(px,py,108,335,34,34)
            if not NOW: z-=.030*B(px,py,272,470,22,150)+.018*B(px,py,108,335,24,24)
            vs.append((-(px-247)*SC,z,-(py-337)*SC)); uv.append((px/510,1-py/684))
    vs=[(-x,y,z) for x,y,z in vs]; vs=[(-x,y,z) for x,y,z in vs]
    ln=np.array([(238,20),(240,150),(245,255),(252,300),(262,345),(270,390),(276,430),(282,470),(284,510),(276,550),(262,585),(255,655)],float); cx=lambda y:np.interp(y,ln[:,1],ln[:,0]); gap=lambda y:float(ss(205,600,y))
    def split(x,y,z,px,py):                                                   # la cabeza se abre por la grieta, como una puerta
        if cuerpo.JUEGO: return (x,y,z) if px<cx(py) else tuple(np.array(OPEN@Vector((x-HINGE[0],y-HINGE[1],z-HINGE[2])))+HINGE)
        g=gap(py); return (x+.016*g,y,z) if px<cx(py) else (x-.062*g-.10*g*0,y-.028*g*(1-abs(px-cx(py))/220),z-.012*g)
    from mathutils import Matrix; HINGE=np.array([(247-240)*SC,.10,(337-190)*SC]); OPEN=Matrix.Rotation(.27,3,'Y')@Matrix.Rotation(.12,3,'Z')
    side=[]
    if not NOW: pq=[(a*510,(1-b)*684) for a,b in uv]; side=[a<cx(b) for a,b in pq]; vs=[split(*v,*q) for v,q in zip(vs,pq)]
    for j in range(H):
        for i in range(W):
            k=j*(W+1)+i; F4=(k,k+1,k+W+2,k+W+1)
            if NOW or len({side[a] for a in F4})==1 or gap(pq[k][1])<.02: f.append(F4)
    me=bpy.data.meshes.new("cara"); me.from_pydata(vs,[],f); ul=me.uv_layers.new(name="UVMap")
    for l in me.loops: ul.data[l.index].uv=uv[l.vertex_index]
    me.polygons.foreach_set("use_smooth",np.ones(len(f),bool)); o=bpy.data.objects.new("cara",me); bpy.context.collection.objects.link(o); T="Assets/_Project/Art/Textures/Creatures/resident_wall_open.png"; o["info"]=["MAT","cara","",T,"","",".74",".72",".70","1","0","0","0",".38","0","0","0","1","1"]
    turn=Euler((math.radians(-14),math.radians(9),math.radians(-4))).to_matrix(); base=C+(np.array([0,.03,0]) if NOW else np.array([0,.10,-.045])); at=lambda q: np.array(turn@Vector(q))+base
    o.rotation_euler=turn.to_euler(); o.location=base; me.update()
    back=ball("craneo",tuple(at((0,-.02,.0))),1,mat("cemento",(.20,.20,.19),.85),(.133,.13,.212)); back.rotation_euler=turn.to_euler()
    if cuerpo.JUEGO:                                                          # que por la grieta asome la carne, no el hueso
        for q in back.data.vertices: q.co.y*=.72 if q.co.y>0 else 1
    if NOW:
        game(o); [game(q) for q in p.values()]; return shots(p,at((0,.12,0)),(-.22,1,.02),(-.12,1,.0),near=1.15,back=-.42,dist=3.4)
    b=p["resident_body"]; v=V(b); n=N(b); arm=ss(.28,.40,v[:,0]); leg=ss(1.0,.86,v[:,2]); w=np.maximum(arm*ss(1.75,1.6,v[:,2]),leg)
    rib=ss(.20,.12,np.abs(v[:,0]))*ss(1.02,1.10,v[:,2])*ss(1.45,1.35,v[:,2])*ss(.1,.6,n[:,1]); v-=n*(rib*(.02+.016*np.maximum(0,np.sin(v[:,2]*2*np.pi/.055))))[:,None]
    j=np.flatnonzero(w>.02); q=v[j]; wob=np.array([noise.noise_vector(Vector(a*5))[:] for a in q]); cell=np.array([noise.cell(Vector(a*[8,8,5.5]+.45*c)) for a,c in zip(q,wob)]); fine=np.array([noise.noise(Vector(a*32)) for a in q]); v[j]+=n[j]*(w[j]*(.026*cell+.010*fine))[:,None]
    v[:,0]+=.05*arm*ss(1.3,.5,v[:,2]); setV(b,v)
    sores=[((R.uniform(-.25,.25),R.uniform(-.05,.25),R.uniform(1.62,1.95)),R.uniform(.03,.075),(.10,.006,.005),.9) for _ in range(9)]
    horror(b,.72,.70,veins=.8,vscale=15,vcol=(.07,.012,.02),blood=.22,bscale=4,wet=.45,sss=.18,bump=.8,spots=sores+[(tuple(at((.0,.0,-.23))),.17,(.05,.004,.004),.85)],concrete=[(2,.86,1.0),(0,.42,.30)])
    for k in("MetalBare","Rubber","ResidentIron","ResidentCopper","ClimberClaw","ClimberEye"): horror(p[k],.8,.6,veins=0,sss=0,wet=.2,blood=.25,bscale=9,bump=.4)
    m=horror(o,.85,1.0,veins=0,wet=.45,sss=.10,bump=.35,grain=220,ao=.8); tr=tree(o)
    def on(px,py,lift=0.): x=-(px-247)*SC; z=-(py-337)*SC; h=tr.ray_cast(Vector((x,1,z)),Vector((0,-1,0))); return np.array([x,(h[0].y if h[0] else 0)+lift,z])
    def out(d): return np.array(turn@Vector(d))
    eyeball(at(on(110,337,-.006)),out((.0,1,.02)),.0215,(.30,.34,.30),.26,.52,sclera=(.62,.50,.42)); th=np.linspace(0,2*np.pi,33); c=on(110,337,.004); lid=[(np.array([at(c+np.array([math.cos(a)*.0235,.003*math.cos(2*a),math.sin(a)*.0205])) for a in th]),np.full(33,.0042))]; tubes("parpado",lid,mat("llaga",(.20,.018,.016),.2,.3,coat=1))
    ts=[]; flesh=ball("carne",tuple(at((-.01,.012,-.035))),1,mat("carne",(.030,.002,.002),.22,.1,coat=1),(.115,.078,.170)); flesh.rotation_euler=turn.to_euler(); ft=flesh.data
    x_=bpy.data.textures.new("carne","CLOUDS"); x_.noise_scale=.02; dm=flesh.modifiers.new("d","DISPLACE"); dm.texture=x_; dm.strength=.35; dm.texture_coords="GLOBAL"
    def lip(y,s,off=9): return on(cx(y)-off,y) if s<0 else on(cx(y)+off,y)
    def lp(y,s): x=cx(y)+s*5; X_=-(x-247)*SC; ex=(x-247)/203; ey=(y-337)/318; z=.185*math.sqrt(max(0,1-ex*ex-ey*ey))-(.055 if s<0 else .012); return np.array(split(X_,z,-(y-337)*SC,x,y))
    for s in(-1,1):
        for y in np.linspace(262,628,23):
            g=gap(y); r=lp(y+R.normal(0,4),s); l=(.018+.040*g)*R.uniform(.7,1.3); ts.append(fang(at(r-np.array([0,.012,0])),out((s*-1.,.85,R.normal(0,.22))),l,.0045+.0035*g,tuple(out((-s*.012*g,-.014*g,-.004)))))
        for y in np.linspace(300,610,17): r=lp(y,s)-np.array([0,.030,0]); ts.append(fang(at(r),out((-s*1.,.6,R.normal(0,.3))),R.uniform(.018,.034),.0036))
    for y in np.linspace(330,590,20):
        for x in np.linspace(-.30,1.,5):
            q=np.array([-(cx(y)-247)*SC-gap(y)*.062*(x+.3)/1.3,.078,-(y-337)*SC]); ts.append(fang(at(q+R.normal(0,.004,3)),out((R.normal(0,.5),1,R.normal(-.3,.4))),R.uniform(.014,.034)*gap(y)+.004,.0032))
    tubes("colmillos",ts,mat("diente",bone,.25,.12,coat=.8)); hb=[]
    for y in R.uniform(270,560,15): hb.append(strand(at(lp(y,-1)),at(lp(y+R.uniform(-25,35),1)),R.uniform(.003,.022),R.uniform(.0011,.0032)))
    tubes("hebras",hb,mat("hebra",(.12,.008,.008),.12,.3,coat=1))
    nk=[]                                                                     # tendones que tiran de la cabeza hacia delante
    for a in np.linspace(-1,1,11): tt=np.linspace(0,1,12)[:,None]; p0=at((a*.10,-.06,-.10)); p1=np.array([C[0]+a*.23,C[1]-.17,C[2]-.13+R.normal(0,.02)]); nk.append((p0*(1-tt)+p1*tt+np.array([0,0,-.03])*(4*tt*(1-tt)),np.full(12,R.uniform(.008,.017))))
    tubes("tendones",nk,b.data.materials[0])
    d=[drip(at(on(R.uniform(150,290),R.uniform(545,600),.004)),R.uniform(.05,.30),R.uniform(.0010,.0024)) for _ in range(16)]; tubes("sangre",d,mat("sangre",(.06,.003,.003),.08,coat=1))
    t=tree(b); iron=[]                                                           # varillas oxidadas que asoman del hormigón
    for _ in range(34):
        z=R.uniform(.25,1.55); x0=R.uniform(.38,.62) if z>.9 or R.random()<.6 else R.uniform(-.25,.25); a=R.uniform(-.9,.9); dr=np.array([math.sin(a),math.cos(a),0]); h=t.ray_cast(Vector(np.array([x0,.15,z])+dr*1.2),Vector(-dr))
        if h[0] and (h[0].x>.36 or h[0].z<.85): q=np.array(h[0]); l=R.uniform(.05,.16); tt=np.linspace(0,1,8)[:,None]; iron.append((q-dr*.02+dr*l*tt+np.array([R.normal(0,.05),0,R.normal(-.02,.05)])*tt**2,np.full(8,.0045)))
    tubes("varillas",iron,mat("oxido",(.13,.045,.018),.8,metal=.4)); Y0=-.42
    if cuerpo.JUEGO: cuerpo.CARA=dict(cara=o,lado=np.array([bool(q) for q in side]),eje=at(HINGE),giro=np.array(turn@OPEN@turn.transposed()))
    # la pared reventada
    a=np.sort(R.uniform(0,2*np.pi,46)); rad=lambda t:1+.13*np.sin(3*t+1)+.09*np.sin(7*t)+R.normal(0,.05,len(t)); r=rad(a); hx=.72*r*np.cos(a); hz=1.12+1.10*r*np.sin(a); me=bpy.data.meshes.new("hueco"); me.from_pydata([(x,Y0+.004,max(z,.002)) for x,z in zip(hx,hz)],[],[list(range(46))]); ho=bpy.data.objects.new("hueco",me); bpy.context.collection.objects.link(ho); ho.data.materials.append(mat("negro",(0,0,0),1))
    lm=mat("cascote",(.10,.10,.095),.9)
    def slab(c,sz,rot):
        bpy.ops.mesh.primitive_cube_add(size=1,location=c,rotation=rot); q=bpy.context.object; q.scale=sz; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); bm=q.modifiers.new("b","SUBSURF"); bm.subdivision_type="SIMPLE"; bm.levels=bm.render_levels=4; x=bpy.data.textures.get("rot") or bpy.data.textures.new("rot","CLOUDS"); x.noise_scale=.12; dm=q.modifiers.new("d","DISPLACE"); dm.texture=x; dm.strength=.07; dm.texture_coords="GLOBAL"; q.data.materials.append(lm)
    for k in range(46): slab((hx[k]*1.04,Y0+R.uniform(.01,.07),max(hz[k],.05)),(R.uniform(.10,.24),R.uniform(.03,.06),R.uniform(.10,.24)),(R.normal(0,.45),R.uniform(0,3),R.normal(0,.45)))
    for _ in range(40): z=R.uniform(.03,.11); slab((R.normal(0,.55),Y0+abs(R.normal(.1,.45)),z*.4),(z*1.6,z*1.3,z),tuple(R.uniform(0,3,3)))
    # las víctimas: caras que gritan dentro del hormigón, y manos que piden salir
    stone=mat("piedra",(.085,.083,.078),.9); nt=stone.node_tree; no=nt.nodes.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value=45; no.inputs["Detail"].default_value=9; bu=nt.nodes.new("ShaderNodeBump"); bu.inputs["Strength"].default_value=.6; bu.inputs["Distance"].default_value=.004; nt.links.new(no.outputs[0],bu.inputs["Height"]); nt.links.new(bu.outputs[0],next(x for x in nt.nodes if x.type=="BSDF_PRINCIPLED").inputs["Normal"])
    G=lambda x,z,cx,cz,rx,rz: np.exp(-(((x-cx)/rx)**2+((z-cz)/rz)**2))
    def victim(at_,n,size,roll,m,op):
        U=np.linspace(-1,1,90); x,z=np.meshgrid(U,U); a=x*np.sqrt(1-z*z*.5); c=z*np.sqrt(1-x*x*.5); d=np.sqrt(np.maximum(0,1-a*a-c*c))**.7*.62; sk=a+.05*np.sin(c*3+op*9)
        d+=.20*G(sk,c,0,.02,.10,.22)+.10*G(sk,c,0,.30,.55,.09)+.09*(G(sk,c,-.42,-.02,.17,.13)+G(sk,c,.42,-.02,.17,.13))-.30*(G(sk,c,-.33,.14,.17,.12)+G(sk,c,.33,.14,.17,.12))-.62*G(sk,c,0,-.50,.21,.25*op)**1.0+.07*G(sk,c,0,-.86,.25,.09); d+=R.normal(0,.004,d.shape)
        P_=np.stack([a*.72,c,d],-1).reshape(-1,3)*size; k=np.arange(89*90).reshape(89,90)[:,:89].ravel(); me=bpy.data.meshes.new("victima"); me.from_pydata(P_.tolist(),[],[(i,i+1,i+91,i+90) for i in k]); me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool)); q=bpy.data.objects.new("victima",me); bpy.context.collection.objects.link(q); me.materials.append(m)
        q.matrix_world=Matrix.Translation(Vector(at_))@Vector(n).to_track_quat("Z","Y").to_matrix().to_4x4()@Matrix.Rotation(roll,4,"Z")
    from mathutils import Matrix
    for tgt,sz,ro,op in(((.50,1.42),.150,.25,1.1),((.56,.95),.135,-.35,1.3),((.53,.50),.120,.5,1.0),((-.17,.52),.115,-.2,1.2),((.17,.60),.105,.3,.9)):
        h=t.ray_cast(Vector((tgt[0],2,tgt[1])),Vector((0,-1,0)))
        if h[0]: victim(np.array(h[0])-[0,sz*.22,0],u(np.array(h[1])*.35+[0,1,.05]),sz,ro,b.data.materials[0],op)
    gh=load("huesped_5_persigue_frente"); gv=V(gh["GuestHand"]); gf=[tuple(q.vertices) for q in gh["GuestHand"].data.polygons]
    for o_ in gh.values(): o_.hide_render=True
    gray_hand=horror(gh['GuestHand'],.35,.42,veins=.8,vscale=30,blood=.45,bscale=14,wet=.3,bump=.8)
    j=np.flatnonzero(gv[:,0]>0); mp=-np.ones(len(gv),int); mp[j]=np.arange(len(j)); hv=gv[j]; wr=hv[hv[:,2]>np.quantile(hv[:,2],.96)].mean(0); tip=hv[hv[:,2]<np.quantile(hv[:,2],.04)].mean(0); hf=[tuple(int(mp[a]) for a in q) for q in gf if all(mp[a]>=0 for a in q)]; q0=Vector(tip-wr).to_track_quat("Z","Y").inverted()
    for x,z,dr,ro in((-.60,1.12,(.25,.8,.45),0),(-.50,.74,(.3,.9,.2),2),(.60,1.62,(-.3,.8,.5),1),(-.42,1.98,(.15,.8,-.45),2.5),(.30,2.05,(-.1,.8,-.4),5)):
        me=bpy.data.meshes.new("mano"); me.from_pydata((hv-wr).tolist(),[],hf); me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool)); q=bpy.data.objects.new("mano",me); bpy.context.collection.objects.link(q); me.materials.append(gray_hand); d_=Vector(dr).normalized(); q.matrix_world=Matrix.Translation(Vector((x,Y0+.20,z)))@(d_.to_track_quat("Z","Y").to_matrix()@Matrix.Rotation(ro,3,"Z")@q0.to_matrix()).to_4x4()@Matrix.Scale(1.15,4); tubes("brazo",[(np.array([np.array([x,Y0+.20,z])+np.array(d_)*a for a in np.linspace(-.22,.03,8)]),np.linspace(.040,.026,8))],gray_hand)
    shots(p,at((0,.12,0)),(-.22,1,.02),(-.12,1,.0),near=1.15,back=Y0,dist=3.4)
if not cuerpo.JUEGO: reset()
print("PIEZAS",WHO)
if WHO=="cabrio":
    r=cabrio()
    if r: cabrio_fin(r[0])
else: globals()[WHO]()
if not NOW and not cuerpo.JUEGO: bpy.ops.wm.save_as_mainfile(filepath=OUT+f"Concepto_{WHO.capitalize()}.blend",compress=True)
