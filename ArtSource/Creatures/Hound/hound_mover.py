"""Mandos, poses y movimientos de Dogdi sobre Hound.blend (malla y esqueleto de hound_juego.py).
blender -b Hound.blend --python hound_mover.py -- retrato            cuatro vistas sentado, como el concepto
  ... -- crear            guarda Hound_animado.blend con una acción por movimiento, y exporta Movimientos_Hound.bytes
  ... -- hoja A,B         fotos de esos movimientos (o todos) de lado y de tres cuartos
  ... -- video A,B        vídeo de esos movimientos
Los mandos: P_ (pata en el suelo), T_ (talón, gira sobre los dedos), K_ (hacia dónde apunta la rodilla o el codo). El resto se mueve girando sus huesos."""
import sys,os,math,time; sys.dont_write_bytecode=True
HERE_=os.path.dirname(os.path.abspath(__file__)).replace("\\","/"); sys.path[:0]=[HERE_,HERE_+"/../Rediseno"]
from util import *
from mathutils import Quaternion
T0=time.time(); say=lambda *a: print("[MOVER %5.1f]"%(time.time()-T0),*a,flush=True); A=sys.argv[sys.argv.index("--")+1:]; u=lambda v: np.asarray(v,float)/np.linalg.norm(v)
ao=bpy.data.objects["Esqueleto"]; arm=ao.data; do=bpy.data.objects["Dogdi"]; OV=HERE_+"/../../../BuildLogs/Dogdi/"; os.makedirs(OV,exist_ok=True)
LEGS=dict(FL=("Left","UpperArm","Forearm","Hand","Fingers"),FR=("Right","UpperArm","Forearm","Hand","Fingers"),BL=("Left","Thigh","Shin","Foot","Toes"),BR=("Right","Thigh","Shin","Foot","Toes"))
def rig():
    """Añade los mandos y las cadenas de las patas. Repetible."""
    bpy.ops.object.select_all(action="DESELECT"); bpy.context.view_layer.objects.active=ao; ao.select_set(True); bpy.ops.object.mode_set(mode="EDIT"); eb=arm.edit_bones
    for n in [b.name for b in eb if b.name[:2] in("P_","T_","A_","D_","K_")]: eb.remove(eb[n])
    for k,(s,a,b,c,d) in LEGS.items():
        ball=eb[s+d].head.copy()
        def new(n,h,t,par=None,like=None):
            e=eb.new(n); e.head=h; e.tail=t; e.roll=like.roll if like else 0; e.use_deform=False
            if par: e.parent=eb[par]
        g=Vector((ball.x,ball.y,0)); new("P_"+k,g,g+Vector((0,.12,0))); new("T_"+k,ball,ball+Vector((0,.08,0)),"P_"+k); new("A_"+k,eb[s+c].head,eb[s+c].tail,"T_"+k,eb[s+c]); new("D_"+k,eb[s+d].head,eb[s+d].tail,"P_"+k,eb[s+d])
        kn=eb[s+b].head.copy(); new("K_"+k,kn+Vector((0,1. if k[0]=="B" else -1.,0)),kn+Vector((0,1.1 if k[0]=="B" else -1.1,0)))
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in ao.pose.bones:
        pb.rotation_mode="QUATERNION"
        for c in list(pb.constraints): pb.constraints.remove(c)
    for k,(s,a,b,c,d) in LEGS.items():
        i=ao.pose.bones[s+b].constraints.new("IK"); i.target=i.pole_target=ao; i.subtarget="A_"+k; i.pole_subtarget="K_"+k; i.chain_count=2; i.iterations=200
        def off(g): i.pole_angle=math.radians(g); bpy.context.view_layer.update(); return (ao.pose.bones[s+b].head-arm.bones[s+b].head_local).length
        best=min(range(-180,180,15),key=off)                                                    # el ángulo que deja la pata como en reposo
        for st in(5,1.5,.5,.15): best=min((best+k*st for k in range(-3,4)),key=off)
        off(best)
        for n,t in((s+c,"A_"+k),(s+d,"D_"+k)): q=ao.pose.bones[n].constraints.new("COPY_ROTATION"); q.target=ao; q.subtarget=t
PB=ao.pose.bones; REST=lambda n: arm.bones[n].matrix_local
def rot(p=0.,y=0.,r=0.): return Matrix.Rotation(math.radians(y),3,"Z")@Matrix.Rotation(math.radians(p),3,"X")@Matrix.Rotation(math.radians(r),3,"Y")
def turn(n,p=0.,y=0.,r=0.): B=REST(n).to_3x3(); PB[n].rotation_quaternion=(B.inverted()@rot(p,y,r)@B).to_quaternion()
def move(n,to): B=REST(n).to_3x3(); PB[n].location=B.inverted()@(Vector(to)-REST(n).translation)
HOME={k:np.array(arm.bones[v[0]+v[4]].head_local) for k,v in LEGS.items()}
def pose(hip=(0,-.335,.585),hips=(0,0,0),spine=(0,0,0),chest=(0,0,0),scap=(0,0),neck=(0,0,0),neck2=(0,0,0),head=(0,0,0),jaw=0.,ears=(0,0),lids=0.,tail=((0,0),)*4,FL=None,FR=None,BL=None,BR=None,knee=0.,elbow=0.):
    """Ángulos en grados (cabeceo hacia arriba, giro a la izquierda, ladeo). Pata: (x hacia fuera, y, alto, talón, cabeceo, giro hacia fuera)."""
    move("Hips",hip)
    for n,a in(("Hips",hips),("Spine",spine),("Chest",chest),("Neck",neck),("Neck2",neck2),("Head",head),("Jaw",(-jaw,0,0)),("LeftScapula",(scap[0],0,0)),("RightScapula",(scap[1],0,0)),("LeftEar",(ears[0],0,0)),("RightEar",(ears[1],0,0)),("LeftLid",(-95*lids,0,0)),("RightLid",(-95*lids,0,0))): turn(n,*a)
    for i,a in enumerate(tail): turn(f"Tail{i}",*a)
    for k,v in(("FL",FL),("FR",FR),("BL",BL),("BR",BR)):
        s=-1 if k[1]=="L" else 1; h=HOME[k]; v=v or (abs(h[0]),h[1],0,0,0,0); x,y,z,heel,pit,out=[*v,*(0,)*(6-len(v))]; move("P_"+k,(s*x,y,z)); turn("P_"+k,pit,-s*out); turn("T_"+k,heel)
        back=k[0]=="B"; kx=s*(x+(knee if back else elbow)); move("K_"+k,(kx,y+(1.2 if back else -1.2),.40))
def reach():
    """Cuánto se queda corta cada pata (m)."""
    bpy.context.view_layer.update(); return {k:round((PB[v[0]+v[3]].head-PB["A_"+k].head).length,4) for k,v in LEGS.items()}
SIT=dict(hip=(0,-.180,.232),hips=(58,0,0),spine=(-2,0,0),chest=(4,0,0),scap=(-52,-52),neck=(-36,0,0),neck2=(-6,0,0),head=(-20,0,0),jaw=0,ears=(0,0),tail=((28,-10),(18,-16),(14,-18),(8,-16)),FL=(.088,.075,0,0,0,4),FR=(.088,.105,0,0,0,4),BL=(.165,.035,0,56,0,14),BR=(.168,.020,0,56,0,14),knee=.16)
# ---------- fotos ----------
def clear():
    for o in [o for o in bpy.data.objects if o.type in("LIGHT","CAMERA")]: bpy.data.objects.remove(o)
def stage(samples=48):
    sc=bpy.context.scene; sc.render.engine="CYCLES"; sc.cycles.samples=samples; sc.cycles.use_denoising=True; sc.cycles.transparent_max_bounces=32; sc.view_settings.view_transform="AgX"; sc.view_settings.look="AgX - Medium High Contrast"; pr=bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type="OPTIX"; pr.get_devices()
    for d in pr.devices: d.use=d.type=="OPTIX"
    sc.cycles.device="GPU"; ao.hide_render=True; room(0,-1.7,True)
def glow(x): next(n for n in do.data.materials[0].node_tree.nodes if n.type=="BSDF_PRINCIPLED").inputs["Emission Strength"].default_value=x
if "retrato" in A:
    rig(); s=dict(SIT); s["neck"]=(-36,-14,0); s["neck2"]=(-6,-12,-4); s["head"]=(-22,-14,-9); pose(**s); say("alcance",reach()); stage()
    M=PB["Head"].matrix@REST("Head").inverted(); CH=Vector((0,.415,.815)); pl=lambda p: np.array(M@(CH+Vector(p))); fwd=np.array(M.to_3x3()@Vector((0,1,0))); say("cabeza",pl((0,0,0)).round(3),"mira",fwd.round(2)); S_=(760,900)
    glow(2.4); f=u([.95,1,0]); c=np.array([0,-.02,.46]); mood(c,f,.72,1.); camera(c+f*2.35+np.array([0,0,.10]),c,58); render(OV+"r1.png",*S_); clear(); say("cuerpo")
    glow(1.7); fc=pl((0,.06,-.012)); fd=u(fwd*[1,1,0]+[0,0,.02]); sd=u(np.array([fd[1],-fd[0],0])); world((.10,.012,.008),.30)
    light("SPOT",fc+fd*1.0+sd*.22+[0,0,.04],fc,42,(1,.91,.80),.04,46); light("AREA",fc-fd*.30-sd*.55+[0,0,.25],fc,11,(1,.05,.02),.25); light("AREA",fc-fd*.25+sd*.55+[0,0,.30],fc,7,(1,.10,.04),.22); light("AREA",(-1.2,-1.25,1.5),(-1.1,-1.7,1.05),34,(1,.055,.015),.4); camera(fc+fd*.80,fc,70,7.); render(OV+"r2.png",900,900); clear(); say("cara")
    glow(3.5); f=u([.80,1,0]); c=np.array([0,.05,.72]); world((.03,.05,.07),.16); light("AREA",(-1.3,-1.3,2.3),(0,-.1,.5),40,(1,.05,.03),.5); fc=pl((0,.12,-.05)); light("SPOT",fc+fwd*[1,1,0]*1.2+[0,0,-.1],fc,30,(1,.86,.72),.02,8); camera(c+f*3.9+[0,0,.75],c+[0,0,-.02],105); render(OV+"r3.png",*S_); clear(); say("oscuro")
    glow(1.7); fc=pl((0,.045,-.005)); d=u(np.array(M.to_3x3()@Vector((.95,.50,0)))*[1,1,.2]); world((.03,.045,.06),.12); sd=u(np.array([d[1],-d[0],0])); light("SPOT",fc+d*1.1+sd*.4,fc,24,(1,.93,.82),.03,40); light("AREA",fc-d*.4-sd*.5+[0,0,.3],fc,14,(1,.06,.03),.25); light("AREA",fc-d*.2+sd*.6+[0,0,.35],fc,7,(.45,.7,1),.25); camera(fc+d*.86,fc,70); render(OV+"r4.png",900,900); clear(); say("perfil")
# ---------- movimientos ----------
smooth=lambda t: (lambda t:t*t*t*(10+t*(6*t-15)))(min(1.,max(0.,t))); mix=lambda a,b,t:a+(b-a)*t
BASE=dict(hipx=0.,hipy=-.335,hipz=.585,hp=0.,hyaw=0.,hr=0.,sp=0.,sy=0.,cp=0.,cy=0.,scL=0.,scR=0.,np=0.,ny=0.,n2p=0.,n2y=0.,look=0.,lyaw=0.,tilt=0.,jaw=0.,earL=0.,earR=0.,lids=0.,tail=0.,wag=0.,tip=0.,knee=0.,elbow=0.)
for k,h in HOME.items(): BASE.update({k+"x":abs(h[0]),k+"y":h[1],k+"z":0.,k+"heel":0.,k+"pit":0.,k+"out":0.})
def st(base=None,**kw):
    """Postura: parte de otra. F/B valen para las dos patas delanteras o traseras; ears, sc, para las dos."""
    d=dict(base or BASE)
    for k,v in kw.items():
        if k in d: d[k]=float(v)
        elif k[0] in "FB" and "FL"+k[1:] in d:
            for q in "LR": d[k[0]+q+k[1:]]=float(v)
        elif k=="ears": d["earL"]=d["earR"]=float(v)
        elif k=="sc": d["scL"]=d["scR"]=float(v)
        else: raise KeyError(k)
    return d
def put(d):
    sp=d["hp"]+d["sp"]+d["cp"]+d["np"]+d["n2p"]; sy=d["hyaw"]+d["sy"]+d["cy"]+d["ny"]+d["n2y"]
    pose(hip=(d["hipx"],d["hipy"],d["hipz"]),hips=(d["hp"],d["hyaw"],d["hr"]),spine=(d["sp"],d["sy"],0),chest=(d["cp"],d["cy"],0),scap=(d["scL"],d["scR"]),neck=(d["np"],d["ny"],0),neck2=(d["n2p"],d["n2y"],d["tilt"]*.35),head=(d["look"]-sp,d["lyaw"]-sy,d["tilt"]*.65),jaw=d["jaw"],ears=(d["earL"],d["earR"]),lids=d["lids"],
         tail=[(d["tail"]*w+d["tip"]*e,d["wag"]*w) for w,e in((1,0),(.8,.3),(.7,.8),(.5,1))],knee=d["knee"],elbow=d["elbow"],**{k:tuple(d[k+c] for c in("x","y","z","heel","pit","out")) for k in LEGS})
def keys(T,K,loop=False):
    """Curva suave por las posturas clave, sin pasarse de ellas (tangentes monótonas)."""
    ks=list(BASE); x=np.array([t for t,_ in K]); y=np.array([[d[k] for k in ks] for _,d in K])
    if loop: x=np.concatenate([[x[-1]-T],x,[x[0]+T]]) if x[-1]<T-1e-6 else np.concatenate([[x[-2]-T],x,[x[1]+T]]); y=np.concatenate([y[-1:],y,y[:1]]) if K[-1][0]<T-1e-6 else np.concatenate([y[-2:-1],y,y[1:2]])
    h=np.diff(x)[:,None]; s_=np.diff(y,axis=0)/h; m=np.zeros_like(y); a,b=s_[:-1],s_[1:]; ok=a*b>0; w1=2*h[1:]+h[:-1]; w2=h[1:]+2*h[:-1]; m[1:-1]=np.where(ok,(w1+w2)/(w1/np.where(ok,a,1)+w2/np.where(ok,b,1)),0)
    def f(t):
        i=int(np.clip(np.searchsorted(x,t,"right")-1,0,len(x)-2)); H=x[i+1]-x[i]; u_=np.clip((t-x[i])/H,0,1); v=(1+2*u_)*(1-u_)**2*y[i]+u_*(1-u_)**2*H*m[i]+u_*u_*(3-2*u_)*y[i+1]+u_*u_*(u_-1)*H*m[i+1]; return dict(zip(ks,v))
    return f
wob=lambda t,f,a,p=0.: a*math.sin(2*math.pi*(f*t)+p)
def with_(f,g):
    def h(t):
        d=f(t)
        for k,v in g(t).items(): d[k]+=v
        return d
    return h
def shiver(a,f=11): return lambda t: dict(hr=wob(t,f,.5*a),cp=wob(t,f+2,.45*a,1),look=wob(t,f+1,.6*a,2),tilt=wob(t,f-2,.8*a),jaw=abs(wob(t,f+3,1.2*a)))
def gait(M,foot,duty,front,hind,body,reachF=(.24,0),reachB=(.30,0),lift=(.16,.13),cross=.75):
    """Pata a pata: apoyada se mueve hacia atrás a la velocidad del suelo (no patina); en el aire vuelve recogida."""
    def f(ph):
        d=body(ph)
        for k in LEGS:
            fr=k[0]=="F"; D=duty[0 if fr else 1]; s_=(ph-foot[k])%1; go=M*D; ahead=(front if fr else hind); y0=HOME[k][1]+ahead; ya,yb=y0+go*.5,y0-go*.5
            if s_<D: q=s_/D; y=mix(ya,yb,q); z=0; heel=mix(8,-22,q) if fr else mix(16,-26,q); pit=-26*smooth((q-.72)/.28)
            else:
                q=(s_-D)/(1-D); V_=-M*(1-D); y=(1+2*q)*(1-q)**2*yb+q*(1-q)**2*V_+q*q*(3-2*q)*ya+q*q*(q-1)*V_; z=(lift[0] if fr else lift[1])*math.sin(math.pi*q**.85)**1.3; heel=mix(-22,8,smooth(q)) if fr else mix(-26,16,smooth(q)); pit=mix(-26,0,q)-(70 if fr else 48)*math.sin(math.pi*min(1,q*1.12))**1.5
            d[k+"y"]=y; d[k+"z"]=z; d[k+"heel"]=heel; d[k+"pit"]=pit; d[k+"x"]=abs(HOME[k][0])*cross
            if fr: d["sc"+k[1]]=mix(16,-16,(y-yb)/(go+1e-9)) if s_<D else mix(16,-16,smooth(q))
        return d
    return f
C2=lambda ph,o=0.: math.cos(2*math.pi*(ph-o))
def gallop(low=0.,look=-4,neck=-8,tail=-10,ears=-30,jaw=16):
    def body(ph):
        g=C2(ph,.94); return st(hipz=.543-low+.022*C2(ph,.30),hipy=-.335+.030*g,hp=-2+13*g+4*C2(ph,.12),sp=-11*g,cp=-7*g,np=neck+4*C2(ph,.45),n2p=neck*.6,look=look+3*C2(ph,.5),jaw=jaw+6*C2(ph,.1),ears=ears+8*C2(ph,.4),tail=tail+10*C2(ph,.2),tip=8*C2(ph,.45),wag=3*C2(ph,.1),tilt=2*C2(ph),hr=2*C2(ph,.05))
    return gait(1.85,dict(BL=0.,BR=.10,FR=.40,FL=.53),(.21,.24),.012,.085,body,lift=(.17,.14),cross=.62)
def trot(ph):
    return gait(1.0,dict(BL=0.,FR=.02,BR=.5,FL=.52),(.42,.42),.02,.03,lambda q: st(hipz=.545+.012*C2(2*q,.55),hp=-2+1.2*C2(2*q),hr=2.5*C2(q,.2),cy=2*C2(q),np=-16,n2p=-12,look=-3+1.5*C2(2*q,.3),lyaw=0,jaw=3,ears=-14,tail=6,tip=-6,wag=7*C2(q,.1)),lift=(.11,.09),cross=.7)(ph)
SITP=st(hipy=-.180,hipz=.232,hp=58,sp=-2,cp=4,sc=-52,np=-36,n2p=-6,look=-2,Fx=.088,FLy=.075,FRy=.105,Fout=4,Bx=.166,BLy=.035,BRy=.020,Bheel=56,Bout=14,knee=.16,tail=20,wag=-14)
LOW=st(hipz=.450,hipy=-.370,hp=-9,sp=4,cp=-3,sc=26,np=-24,n2p=-18,look=-4,FLy=.265,FRy=.120,BLy=-.440,BRy=-.300,Bheel=26,Fx=.098,knee=.05,elbow=.05,ears=-26,tail=14,tip=-6,jaw=4)
GROWL=st(LOW,hipz=.570,hp=-12,np=-22,look=-12,jaw=9,FLy=.215,FRy=.190,Fx=.115,BLy=-.400,BRy=-.420,Bx=.115,Bheel=2,ears=-42,tail=-10,tip=-10,sc=10)
LOAD=st(LOW,hipz=.400,hipy=-.420,hp=-1,sp=4,sc=26,np=-14,n2p=-14,look=2,jaw=20,FLy=.210,FRy=.180,BLy=-.330,BRy=-.300,Bheel=34,knee=.06,ears=-40,tail=4)
bark=lambda b,**k: st(b,**{**dict(jaw=44,ears=-46),**k})
MOT={}
def motion(name,T,f,loop=False,metres=0.,fps=30): MOT[name]=(T,f,loop,metres,fps)
motion("Sentado",4.,with_(keys(4.,[(0,SITP),(1.3,st(SITP,tilt=0,cp=5.4,sp=-2.6,hr=.4)),(2.1,st(SITP,tilt=13,lyaw=2)),(3.3,st(SITP,tilt=14,lyaw=2,cp=5.4,sp=-2.6,earR=-9)),(3.75,st(SITP,tilt=2))],True),lambda t:dict(wag=wob(t,.5,3),tip=wob(t,.25,5),earL=-16*max(0,math.sin(2*math.pi*(t-.6)*2))*(.6<t<.85))),True)
motion("Acecho",4.,with_(keys(4.,[(0,LOW),(1.,st(LOW,hipz=.440,cp=-1.6)),(2.,st(LOW,hipx=.012,hr=1.5,scL=20,scR=8,lyaw=3,tilt=-5)),(3.,st(LOW,hipz=.441,cp=-1.4,tilt=-3))],True),lambda t:dict(tip=wob(t,.5,7),wag=wob(t,.25,7),jaw=wob(t,1,1))),True)
motion("Aviso",2.,with_(keys(2.,[(0,GROWL),(.5,st(GROWL,hipz=.556,np=-27,look=-15,jaw=13,tilt=5)),(1.,st(GROWL,jaw=8,tilt=1)),(1.5,st(GROWL,hipz=.558,np=-26,look=-15,jaw=14,tilt=-6))],True),shiver(1.)),True)
motion("Trote",.36,lambda t: trot(t/.36),True,1.0,60)
motion("Ladrido",.7,with_(keys(.7,[(0,LOW),(.10,st(LOW,hipz=.545,np=-6,n2p=-6,look=14,jaw=6,ears=-20)),(.18,bark(LOW,hipz=.560,hipy=-.315,hp=-6,np=-14,look=2,Fz=.0)),(.28,bark(LOW,hipz=.545,np=-10,look=9,jaw=8)),(.37,bark(LOW,hipz=.520,hipy=-.335,np=-22,look=0,jaw=50)),(.50,st(LOAD,jaw=14)),(.62,LOAD),(.7,st(LOAD,hipz=.392,hipy=-.428))]),lambda t:dict(tilt=wob(t,14,2.5)*(t>.15))))
FLY=st(hipz=.80,hipy=-.330,hp=3,sp=2,cp=1,sc=-46,np=-22,n2p=-16,look=0,jaw=52,Fx=.085,FLy=.540,FRy=.490,FLz=.46,FRz=.40,Fheel=-10,Fpit=-22,Bx=.095,BLy=-.800,BRy=-.740,BLz=.42,BRz=.36,Bheel=-20,Bpit=-88,ears=-52,tail=-14,tip=-6)
motion("Salto",.9,with_(keys(.9,[(0,LOAD),(.09,st(LOAD,hipz=.53,hipy=-.330,hp=16,sp=6,sc=-26,np=-12,look=4,jaw=36,FLy=.36,FRy=.30,FLz=.26,FRz=.20,Fpit=-50,BLy=-.470,BRy=-.440,Bheel=-22,tail=-4)),(.20,st(FLY,hipz=.72,BLz=.24,BRz=.16,BLy=-.72,BRy=-.70)),(.42,FLY),(.68,st(FLY,hipz=.74,hp=-6,look=-4,jaw=56,FLz=.42,FRz=.34,FLy=.57,FRy=.54,BLy=-.66,BRy=-.58,BLz=.40,BRz=.36,Bpit=-70)),(.9,st(FLY,hipz=.70,hp=-11,look=-8,jaw=48,FLz=.30,FRz=.22,FLy=.52,FRy=.50,BLy=-.54,BRy=-.46,BLz=.34,BRz=.30,Bpit=-55))]),lambda t:dict(tilt=wob(t,5,3)*min(1,t*4))))
motion("Carrera",.33,lambda t: gallop()(t/.33),True,1.85,60)
STANCE=st(hipz=.530,hp=-6,sc=8,np=-16,n2p=-12,look=-4,FLy=.270,FRy=.160,Fx=.105,BLy=-.460,BRy=-.340,Bx=.108,Bheel=8,ears=-46,tail=-8,jaw=18)
BACK=st(STANCE,hipz=.490,hipy=-.400,hp=-2,np=-4,ny=10,n2p=-4,n2y=8,look=8,lyaw=20,tilt=16,jaw=52,Bheel=24)
SNAP=st(STANCE,hipz=.560,hipy=-.215,hp=-6,sc=-6,np=-22,ny=-6,n2p=-20,look=-6,lyaw=-6,tilt=-14,jaw=54)
motion("Mordisco",1.,keys(1.,[(0,STANCE),(.24,BACK),(.36,st(BACK,hipz=.485,hipy=-.410,jaw=56)),(.42,SNAP),(.46,st(SNAP,jaw=2,hipy=-.205)),(.56,st(SNAP,jaw=5,lyaw=24,ny=8,n2y=8,tilt=22,hipz=.535)),(.67,st(SNAP,jaw=4,lyaw=-26,ny=-10,n2y=-8,tilt=-24,hipz=.545)),(.78,st(SNAP,jaw=6,lyaw=16,ny=4,tilt=14,hipy=-.30)),(1.,STANCE)]))
motion("Huida",.36,lambda t: gallop(.055,-14,-20,30,-56,4)(t/.36),True,1.85,60)
EAT=st(hipz=.560,hipy=-.350,hp=-17,sp=-4,cp=-8,sc=12,np=-52,n2p=-26,look=-62,jaw=6,FLy=.300,FRy=.150,Fx=.125,BLy=-.440,BRy=-.360,Bheel=2,ears=-20,tail=16,tip=-4)
motion("Comer",2.4,with_(keys(2.4,[(0,EAT),(.25,st(EAT,jaw=26,np=-54)),(.42,st(EAT,jaw=2,np=-57,look=-66)),(.62,st(EAT,np=-44,look=-50,lyaw=14,ny=6,tilt=16,hipy=-.372,jaw=2)),(.80,st(EAT,np=-46,look=-54,lyaw=-14,ny=-6,tilt=-18,hipy=-.376,jaw=3)),(1.0,st(EAT,np=-38,look=-40,jaw=4,hipy=-.38)),(1.25,st(EAT,np=-38,look=-38,jaw=20)),(1.45,st(EAT,np=-38,look=-40,jaw=3)),(1.65,st(EAT,np=-39,look=-40,jaw=18)),(1.85,st(EAT,np=-41,look=-44,jaw=3)),(2.15,st(EAT,np=-49,look=-56,jaw=10))],True),lambda t:dict(wag=wob(t,1/1.2,4))),True)
UP=st(SITP,hp=62,cp=6,np=-14,n2p=8,look=58,jaw=24,FLy=.055,FRy=.085,hipy=-.195,ears=-50,tail=17,wag=-6)
motion("Aullido",2.6,with_(keys(2.6,[(0,SITP),(.30,st(SITP,cp=1,np=-42,look=-14,jaw=2)),(.75,UP),(1.3,st(UP,look=62,jaw=30,n2p=11)),(1.9,st(UP,look=60,jaw=22,tilt=5)),(2.25,st(SITP,np=-26,look=22,jaw=8,ears=-20)),(2.6,SITP)]),lambda t:dict(jaw=wob(t,6,1.5)*(.7<t<2.),cp=wob(t,6,.5)*(.7<t<2.))))
REAR=st(hipy=-.250,hipz=.560,hp=40,sp=6,cp=4,sc=-40,np=-30,n2p=-14,look=0,jaw=58,Fx=.120,FLy=.470,FRy=.420,FLz=.62,FRz=.54,Fheel=-6,Fpit=-10,BLy=-.300,BRy=-.220,Bx=.125,Bheel=14,ears=-56,tail=-8)
motion("Susto",1.6,with_(keys(1.6,[(0,st(LOW,look=-2,tilt=0,jaw=2)),(.45,st(LOW,look=0,tilt=24,jaw=2,hipz=.435)),(.62,st(LOW,look=2,tilt=26,jaw=4,hipz=.42)),(.72,st(LOAD,tilt=8,jaw=26)),(.84,REAR),(1.05,st(REAR,tilt=-14,jaw=62,hipy=-.235)),(1.3,st(REAR,tilt=12,jaw=54,hipy=-.225)),(1.6,st(REAR,tilt=-6,jaw=64,hipy=-.215))]),lambda t:{k:v*(t>.8) for k,v in shiver(3.,13)(t).items()}))
for n in("Ladrido","Salto","Mordisco","Susto"): T,f,*q=MOT[n]; MOT[n]=(T,f,q[0],q[1],60)
NAMES=[b.name for b in arm.bones if b.name[:2] not in("P_","T_","A_","D_","K_") and not b.name.startswith("Colgante")]; CTRL=["Hips","Spine","Chest","Neck","Neck2","Head","Jaw","LeftScapula","RightScapula","LeftEar","RightEar","LeftLid","RightLid"]+[f"Tail{i}" for i in range(4)]
def frames(n): T,f,loop,_,fps=MOT[n]; k=max(2,round(T*fps)); return [T*i/k for i in range(k if loop else k+1)]
def check():
    """Patas que no llegan y pies que atraviesan el suelo."""
    for n,(T,f,*_r) in MOT.items():
        far=dict.fromkeys(LEGS,0.); low=9.
        for t in frames(n):
            put(f(t)); r=reach(); far={k:max(far[k],r[k]) for k in far}; low=min(low,*(min(PB[b].head.z,PB[b].tail.z) for b in NAMES))
        say(n,"corta",{k:round(v*1000) for k,v in far.items()},"mm; lo más bajo %.0f mm"%(low*1000))
def picks(n):
    fr=frames(n); return [fr[int(i*(len(fr)-(0 if MOT[n][2] else 1))/6)] for i in range(6 if MOT[n][2] else 7)][:6 if MOT[n][2] else 7]
def light_():
    world((.05,.06,.08),.5); c=(0,0,.5); light("AREA",(2.6,1.8,2.6),c,120,(1,.95,.88),1.4); light("AREA",(-2.2,-1.6,2.2),c,90,(1,.12,.06),1.); light("AREA",(-1.5,2.4,1.6),c,40,(.5,.7,1),1.)
def quick(w,h):
    sc=bpy.context.scene; sc.render.engine="BLENDER_EEVEE"; sc.eevee.taa_render_samples=12; sc.render.resolution_x=w; sc.render.resolution_y=h; sc.render.image_settings.file_format="JPEG"; sc.view_settings.look="AgX - Medium High Contrast"; ao.hide_render=True; room(0,-1.7,True); clear(); light_(); glow(2.5)
def shoot(path): bpy.context.scene.render.filepath=path; bpy.ops.render.render(write_still=True)
AIM=dict(L=((1,0,.06),2.7,46),T=((.55,1.,.16),2.7,48)); LIFT=dict(Salto=.12,Susto=.08,Aullido=.08)
if "hoja" in A:
    want=A[A.index("hoja")+1].split(","); rig(); quick(330,270)
    for n in want:
        for v,(d,far,l) in AIM.items():
            clear(); light_(); c=np.array([0,.02,.44+LIFT.get(n,0)]); camera(c+u(d)*far,c,l)
            for i,t in enumerate(picks(n)): put(MOT[n][1](t)); shoot(OV+f"m_{n}_{v}{i}.jpg")
        say(n)
if "video" in A:
    want=A[A.index("video")+1].split(","); rig(); quick(480,400); os.makedirs(OV+"v",exist_ok=True)
    for n in want:
        T,f,loop,*_r=MOT[n]; long=T if T>=2 else T*round(2.4/T) if loop else T+.5
        for v,(d,far,l) in AIM.items():
            clear(); light_(); c=np.array([0,.02,.44+LIFT.get(n,0)]); camera(c+u(d)*far,c,l)
            for i in range(round(long*24)): t=i/24; put(f(t%T if loop else min(t,T))); shoot(OV+f"v/{n}_{v}_{i:03d}.jpg")
        say(n)
if "revisar" in A: rig(); check()
if "boca" in A:
    rig(); quick(620,560)
    for i,(n,t,d) in enumerate((("Salto",.42,(.55,1,.0)),("Salto",.42,(1,.25,0)),("Mordisco",.36,(.5,1,.05)),("Susto",1.05,(.1,1,-.05)))):
        put(MOT[n][1](t)); bpy.context.view_layer.update(); M=PB["Head"].matrix@REST("Head").inverted(); c=np.array(M@Vector((0,.45,.77))); clear(); light_(); light("AREA",c+u(d)*1.2+[0,0,.3],c,12,(1,.92,.85),.4); camera(c+u(d)*1.0,c,58); shoot(OV+f"b{i}.jpg")
if "crear" in A:
    """Una acción por movimiento, con claves en los mandos, y el archivo que lee el juego (cabecera SWHM). Los giros van respecto al hueso padre."""
    import struct
    rig(); check(); sw=lambda v: (v[0],v[2],v[1]); ad=ao.animation_data_create(); out=bytearray(b"SWHM")+struct.pack("<ii",1,len(NAMES)); txt=lambda x: struct.pack("<i",len(x.encode()))+x.encode(); par=[NAMES.index(arm.bones[n].parent.name) if arm.bones[n].parent else -1 for n in NAMES]
    assert all(q<i for i,q in enumerate(par)),"un padre va detrás de su hijo"
    for n,q in zip(NAMES,par): out+=txt(n)+struct.pack("<i3f",q,*sw(arm.bones[n].head_local))
    out+=struct.pack("<i",len(MOT)); knobs=CTRL+[a+k for k in LEGS for a in("P_","T_","K_")]; RI={n:REST(n).to_quaternion().inverted() for n in NAMES}; worst=0.
    for name,(T,f,loop,metres,fps) in MOT.items():
        act=bpy.data.actions.new(name); act.use_fake_user=True; ad.action=act; fr=frames(name); out+=txt(name)+struct.pack("<fifi",T,int(loop),metres,len(fr)); last=None
        for i,t in enumerate(fr):
            put(f(t)); bpy.context.view_layer.update()
            for k in knobs:
                pb=PB[k]; pb.keyframe_insert("rotation_quaternion",frame=1+t*30)
                if k=="Hips" or k[:2] in("P_","K_"): pb.keyframe_insert("location",frame=1+t*30)
            D=[(PB[n].matrix.to_quaternion()@RI[n]).normalized() for n in NAMES]; out+=struct.pack("<3f",*sw(PB["Hips"].head)); now=[]
            for j,q in enumerate(par):
                l=(D[q].inverted()@D[j]).normalized() if q>=0 else D[j]; l=-l if l.w<0 else l; now.append(l); out+=struct.pack("<4h",*(round(c*32767) for c in(-l.x,-l.z,-l.y,l.w)))
            if last: worst=max(worst,max(math.degrees(a.rotation_difference(b).angle) for a,b in zip(last,now)))
            last=now
        say(name,len(fr),"fotogramas; mayor giro entre dos seguidos %.0f°"%worst); worst=0.
    OT=HERE_+"/../../../Assets/_Project/Art/Creatures/Hound/Movimientos_Hound.bytes"; open(OT,"wb").write(out); say("exportado",len(out)//1024,"KB"); ad.action=bpy.data.actions["Sentado"]
    bpy.context.preferences.filepaths.save_version=0; bpy.ops.wm.save_as_mainfile(filepath=HERE_+"/Hound_animado.blend",compress=True,relative_remap=True)
