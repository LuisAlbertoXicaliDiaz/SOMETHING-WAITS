"""Barca de remos de tingladillo, vieja y con la pintura saltada (la de código se veía sin casco: usuario, 2026-12-24).
blender -b --python barca.py -- [mirar] <carpeta de este archivo>    Sale en salida/Barca.bin y Art/Models/Barca/. Metros; proa hacia y, quilla en z = 0 (Unity: x, z, y)."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,numpy as np
from mathutils import Vector
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print("[BARCA %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); H=.009 if LOOK else .0065; PIECES=[]; TUF=[]; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; STRIP=.004; NAME="Barca"; CAGE,RAY,AOD=.010,.026,.40; JO=dict(Barca=(0,0,0))
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1)); bell=lambda x,c,w:np.exp(-((x-c)/w)**2)
_c=open(HERE_+"/../Camioneta/camioneta.py",encoding="utf8").read(); exec(_c[_c.index("def V(o)"):_c.index("def C(*c)")])
def C(*c): return np.array(c,float)
def lerp(a,b,t): t=np.asarray(t,float)[:,None]; return np.asarray(a)*(1-t)+np.asarray(b)*t
def piece(o,col,rough,metal,goal,bump=(.35,500)): look(o,col,rough,metal,bump); PIECES.append(("Barca",o,goal)); return o
f=Field((-.80,-1.95,-.06),(.80,2.10,.92),H); X,Y,Z=[(np.arange(f.n[i])*H+f.lo[i]).astype(np.float32).reshape([-1 if j==i else 1 for j in range(3)]) for i in range(3)]; ax=np.abs(X)
beam=lambda y:np.where(y<.1,.64-.115*np.clip((.1-y)/1.8,0,1)**2,.64*np.sqrt(np.clip(1-(np.clip(y-.1,0,None)/1.836)**2.3,0,1)))+.004; keel=lambda y:.03*ss(-1.2,-1.8,y)+.40*np.clip((y-.9)/1.05,0,1)**2.4; sheer=lambda y:.50+.045*np.clip(-y/1.8,0,1)**2+.25*np.clip(y/1.95,0,1)**2
W,K,S=beam(Y),keel(Y),sheer(Y); t=np.clip((Z-K)/(S-K),0,1.25); lap=(t*6)%1; half=W*np.clip(t,.0,1.3)**.42; hull=(ax-half-.011*(1-lap)*(t<1.02))*.72; ends=np.maximum(-1.745-Y,Y-1.93); out_=np.maximum(np.maximum(hull,(K-Z)*.9),ends); in_=np.maximum(np.maximum((ax-half+.030)*.72,K+.030-Z),-1.700-Y); D=np.maximum(np.maximum(out_,-in_),Z-S)
hole=np.maximum(np.maximum(np.abs(Y-.62-.02*np.sin(Z*60))-.21-.03*np.sin(Z*45),np.abs(t-.585)-.075),-X)*.5; D=np.maximum(D,-hole)                              # una tabla rota
rib=np.minimum.reduce([np.abs(Y-q) for q in np.arange(-1.35,1.55,.29)]); D=np.minimum(D,np.maximum(np.maximum(np.maximum(rib-.016,np.maximum((ax-half)*.72,-(ax-half+.056)*.72)),K+.012-Z),Z-S+.02))
floor=np.maximum(np.maximum(np.abs(Z-.105)-.009,ax-np.minimum(half-.02,.30)),np.maximum(np.abs(Y+.15)-1.25,.006-np.abs((X+.30)%.10-.05)*0-np.abs(((X+.30)/.10)%1-.5)*-.10+.05*0-.044)); D=np.minimum(D,floor)
f.D=D.astype(np.float32); f.cone((0,-1.72,.0),(0,.95,.0),.022,.022,.012); y_=np.linspace(.95,1.93,9); f.path(np.stack([0*y_,y_+.006,keel(y_)-.004],1),.022,.012); f.path([(0,1.945,.42),(0,1.965,.78)],.026,.012)
o=f.mesh("Casco",smooth=1); p,n=V(o),Nv(o); x,y,z=np.abs(p[:,0]),p[:,1],p[:,2]; Kp,Sp,Wp=keel(y),sheer(y),beam(y); tp=np.clip((z-Kp)/(Sp-Kp),0,1.2); hp=Wp*np.maximum(tp,1e-4)**.42; outside=((x>hp-.018)|(y<-1.73)|(z<Kp+.012))&~((n[:,2]>.8)&(tp>.95))
GREY,GREY2,PAINT,STRIPE,ALGAE,RUST=C(.235,.205,.165),C(.085,.068,.050),C(.050,.120,.125),C(.46,.44,.37),C(.040,.052,.020),C(.135,.045,.018)
def wood(p,axis=1): q=p.copy(); q[:,axis]*=.07; g=noise(q,34,4); return lerp(GREY,GREY2,ss(.34,.68,g*.7+noise(p,3,3)*.3))*(.75+.5*noise(q,150,2))[:,None]
c=wood(p); peel=ss(.47,.55,noise(p*[1,.45,1],8,5)*.75+noise(p,40,2)*.25+.10*ss(.5,.0,tp)-.02); paint=lerp(PAINT*(.8+.4*noise(p,5,3))[:,None],STRIPE,ss(.835,.845,tp)*ss(1.02,.98,tp)); k=outside*(1-peel); c=lerp(c,paint,k); c=lerp(c,ALGAE*(.5+noise(p,60,3))[:,None],outside*ss(.52,.20,tp+(noise(p,12,3)-.5)*.35)*.85); c=lerp(c,GREY2*.5,(~outside)*ss(.30,.05,z)*.7); seam=ss(.10,.0,(tp*6)%1)*outside; c=c*(1-.55*seam)[:,None]; piece(o,c,.80-.22*k,0,6500); say("casco",len(p))
g=Field((-.86,-1.86,.02),(.86,2.02,.90),H)
def bx(c,r,e=.008):
    c=np.asarray(c,float); m=max(r)+.03; w,(A,B,Q)=g.win(c-np.array(r)-.03,c+np.array(r)+.03); q=[np.abs(k-a)-(v-e) for k,a,v in zip((A,B,Q),c,r)]; g.put(w,np.sqrt(sum(np.maximum(a,0)**2 for a in q))+np.minimum(np.maximum(np.maximum(q[0],q[1]),q[2]),0)-e,.004)
for s in(-1,1): y_=np.linspace(-1.75,1.93,34); g.path(np.stack([s*(beam(y_)+.006),y_,sheer(y_)],1),.026,.008); [bx((s*(float(beam(np.array(yy)))+.0),yy,float(sheer(np.array(yy)))+.030),(.024,.055,.022)) for yy in(-.35,)]
bx((0,-1.725,.545),(.52,.030,.020)); 
for yy in(-1.10,-.10,.92): w_=float(beam(np.array(yy)))*(((.34-float(keel(np.array(yy))))/(float(sheer(np.array(yy)))-float(keel(np.array(yy)))))**.42)-.022; bx((0,yy,.355),(w_,.115,.016)); bx((w_-.05,yy,.31),(.05,.03,.045)); bx((-w_+.05,yy,.31),(.05,.03,.045))
o=g.mesh("Bancos",smooth=1); p=V(o); c=wood(p,0); q=np.abs(p[:,0])>beam(p[:,1])-.035; c=np.where(q[:,None],wood(p,1)*.9,c); piece(o,c,.85,0,2600)
g=Field((-.72,-1.7,.10),(.86,1.75,.86),H); a,b=C(.18,-1.45,.40),C(.40,1.05,.40); g.cone(a,b,.021,.024,.01); d=(a-b)/np.linalg.norm(a-b); g.ell(a+d*.10,(.062,.27,.013),.02); o=g.mesh("Remo",smooth=1); piece(o,wood(V(o)),.8,0,420)
g=Field((-.80,-.60,.40),(.80,-.10,.80),.005); [(g.path([(s*.645,-.35,.53),(s*.645,-.35,.60)],.009,.004),g.path(np.stack([s*.645+0*np.linspace(0,1,9),-.35+.036*np.cos(np.linspace(-.5,3.64,9)),.632-.036*np.sin(np.linspace(-.5,3.64,9))],1),.0085,.004)) for s in(-1,1)]; o=g.mesh("Toletes"); piece(o,lerp(RUST,RUST*.4,noise(V(o),60,3)),.8,.2,300)
an=np.linspace(0,2*np.pi*3,80); g=Field((-.24,.98,.08),(.24,1.98,.82),.0058); g.path(np.r_[np.stack([.13*np.cos(an),1.30+.13*np.sin(an),.30+.02*an/6.28+.02*np.sin(an*1.3)],1),[[.10,1.5,.40],[.04,1.72,.66],[0,1.90,.72]]],.0115,.003); o=g.mesh("Cabo"); piece(o,C(.20,.15,.09)*(.6+.8*noise(V(o),90,2))[:,None],.95,0,700)
if LOOK:
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.45,.50,.55,1); w.node_tree.nodes["Background"].inputs[1].default_value=.9
    l=bpy.data.lights.new("l","AREA"); l.energy=420; l.size=1.5; lo=bpy.data.objects.new("l",l); lo.location=(-3,2,4); lo.rotation_euler=(Vector((0,0,.3))-lo.location).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(lo); bpy.ops.mesh.primitive_plane_add(size=30,location=(0,0,-.03))
    sc.cycles.samples=40; sc.render.resolution_x,sc.render.resolution_y=900,640; cam=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co); sc.camera=co; cam.lens=42
    for name,at in(("proa",(-2.6,3.6,1.7)),("popa",(2.8,-2.9,2.1))): co.location=at; co.rotation_euler=(Vector((0,0,.3))-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/barca_{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
