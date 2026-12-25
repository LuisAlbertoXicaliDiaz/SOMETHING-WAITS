"""Camioneta de los guardas, de los años 80 y abandonada (usuario, 2026-12-24: «el diseño de los carros es muy flojo»): carrocería con pasos de rueda, puertas,
interior, batea, defensa, faros auxiliares, óxido, barro y musgo. Tres pinturas con el mismo atlas y el capó aparte, para poder abrirlo.
blender -b --python camioneta.py -- [mirar] <carpeta de este archivo>    Sale en salida/Camioneta.bin y Art/Models/Camioneta/. Metros; x derecha, y frente, z arriba (Unity: x, z, y)."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,numpy as np
from mathutils import Vector,Matrix
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","4096")); T0=time.time(); say=lambda *a: print("[CAMIONETA %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); H=.013 if LOOK else .0085; PIECES=[]; TUF=[]; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; STRIP=.004; NAME="Camioneta"; CAGE,RAY,AOD=.012,.032,.45
JO=dict(Cuerpo=(0,0,0),Capo=(0,1.03,1.075),Vidrio=(0,0,0)); WEIGHT={}
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1)); bell=lambda x,c,w:np.exp(-((x-c)/w)**2)
def V(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("co",a); return a.reshape(-1,3).astype(float)
def Nv(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("normal",a); return a.reshape(-1,3).astype(float)
def look(o,col,rough,metal=0.,bump=(0,900)):
    """Color y brillo por vértice; el grano fino, en el material."""
    me=o.data; n=len(me.vertices); a=me.color_attributes.new("Tono","FLOAT_COLOR","POINT"); a.data.foreach_set("color",np.c_[np.clip(col,0,1),np.ones(n)].astype(np.float32).ravel())
    a=me.color_attributes.new("Brillo","FLOAT_COLOR","POINT"); a.data.foreach_set("color",np.c_[np.broadcast_to(metal,n),np.clip(np.broadcast_to(rough,n),.05,1),np.zeros(n),np.ones(n)].astype(np.float32).ravel())
    m=bpy.data.materials.new("m"); m.use_nodes=True; t=m.node_tree; b=next(x for x in t.nodes if x.type=="BSDF_PRINCIPLED"); L=t.links.new
    c=t.nodes.new("ShaderNodeVertexColor"); c.layer_name="Tono"; c.name="TONO"; k=t.nodes.new("ShaderNodeVertexColor"); k.layer_name="Brillo"; k.name="BRILLO"; s=t.nodes.new("ShaderNodeSeparateColor"); L(c.outputs[0],b.inputs["Base Color"]); L(k.outputs[0],s.inputs[0]); L(s.outputs[0],b.inputs["Metallic"]); L(s.outputs[1],b.inputs["Roughness"])
    if bump[0]: g=t.nodes.new("ShaderNodeTexCoord"); x=t.nodes.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value=bump[1]; x.inputs["Detail"].default_value=3; q=t.nodes.new("ShaderNodeBump"); q.inputs["Strength"].default_value=bump[0]; q.inputs["Distance"].default_value=.0004; L(g.outputs["Object"],x.inputs["Vector"]); L(x.outputs[0],q.inputs["Height"]); L(q.outputs[0],b.inputs["Normal"])
    me.materials.clear(); me.materials.append(m); return o
def C(*c): return np.array(c,float)
def lerp(a,b,t): t=np.asarray(t,float)[:,None]; return np.asarray(a)*(1-t)+np.asarray(b)*t
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b+(a-b)*h-k*h*(1-h)
def smax(a,b,k=.006): return -smin(-a,-b,k)
def poly(P,Y,Z):
    """Distancia a un polígono en el perfil lateral (y, z)."""
    P=np.array(P,float); d=np.full(np.broadcast(Y,Z).shape,9.,np.float32); s=np.ones(d.shape,bool); n=len(P)
    for i in range(n):
        a,b=P[i],P[i-1]; e=b-a; wy,wz=Y-a[0],Z-a[1]; t=np.clip((wy*e[0]+wz*e[1])/(e@e),0,1); d=np.minimum(d,(wy-e[0]*t)**2+(wz-e[1]*t)**2)
        c=np.stack(np.broadcast_arrays(Z>=a[1],Z<b[1],e[0]*wz>e[1]*wy)); s^=c.all(0)|(~c).all(0)
    return np.sqrt(d)*np.where(s,1,-1)
class Half:
    """Media carrocería (x ≥ 0) en una rejilla; la otra mitad es su espejo."""
    def __init__(s,x1,lo,hi,h): s.h=h; s.nx=int(x1/h)+1; ny,nz=(int((hi[i]-lo[i])/h)+1 for i in(0,1)); s.lo=lo; s.X=(np.arange(s.nx)*h).astype(np.float32)[:,None,None]; s.Y=(lo[0]+np.arange(ny)*h).astype(np.float32)[None,:,None]; s.Z=(lo[1]+np.arange(nz)*h).astype(np.float32)[None,None,:]
    def box(s,c,r,e=.01): q=[abs(A-k)-(w-e) for A,k,w in((s.X,c[0],r[0]),(s.Y,c[1],r[1]),(s.Z,c[2],r[2]))]; return np.sqrt(sum(np.maximum(a,0)**2 for a in q))+np.minimum(np.maximum(np.maximum(q[0],q[1]),q[2]),0)-e
    def poly(s,P): return poly(P,s.Y,s.Z)
    def wheel(s,y,r,z=.40): return np.sqrt((s.Y-y)**2+(s.Z-z)**2)-r
    def mesh(s,name,D,smooth=1): D=np.broadcast_to(D,(s.nx,s.Y.shape[1],s.Z.shape[2])); f=Field.__new__(Field); f.h=s.h; f.lo=np.array([-(s.nx-1)*s.h,*s.lo]); f.D=np.concatenate([D[:0:-1],D]).astype(np.float32); f.n=np.array(f.D.shape); return f.mesh(name,smooth=smooth)
def piece(part,o,col,rough,metal=0.,mask=0.,goal=None,bump=(.25,420)):
    look(o,col,rough,metal,bump); a=o.data.color_attributes["Brillo"]; n=len(o.data.vertices); q=np.empty(n*4,np.float32); a.data.foreach_get("color",q); q=q.reshape(-1,4); q[:,2]=np.broadcast_to(mask,n); a.data.foreach_set("color",q.ravel()); PIECES.append((part,o,goal)); return o
RUST,RUST2,DIRT,MOSS,CREAM,RUBBER,STEEL,DARK=C(.135,.045,.018),C(.055,.022,.012),C(.105,.082,.056),C(.052,.066,.022),C(.52,.47,.36),C(.020,.020,.021),C(.42,.42,.41),C(.030,.031,.033)
def weather(p,n,c,m,ro,me_,k=1.):
    """Barro abajo y detrás de las ruedas, polvo y musgo en lo que mira al cielo."""
    x,y,z=np.abs(p[:,0]),p[:,1],p[:,2]; g=noise(p,3.1,4); f=noise(p,17,4); fine=noise(p,60,3)
    mud=ss(.95,.40,z+(g-.5)*.65+(f-.5)*.25)*.85*k+.5*k*ss(.62,.30,np.minimum(np.hypot(y-1.5,z-.40),np.hypot(y+1.5,z-.40))+(f-.5)*.2)*ss(.6,.8,x); mud=np.clip(mud,0,.92); c=lerp(c,DIRT*(.7+.6*fine)[:,None],mud)
    up=ss(.45,.92,n[:,2])*ss(.36,.62,g*.6+f*.4)*k; c=lerp(c,DIRT*.62,up*.75); mo=ss(.55,.95,n[:,2])*ss(.53,.66,noise(p,5.3,4)*.65+fine*.35)*k; c=lerp(c,MOSS*(.6+.9*fine)[:,None],mo*.85)
    streak=ss(.58,.75,noise(p*[9,9,.8],2.2,3))*ss(.6,.2,np.abs(n[:,2]))*.42*k; c=c*(1-streak)[:,None]; d=np.clip(mud+up*.8+mo,0,1); return c,m*(1-d),np.clip(ro+(.93-ro)*d,0,1),me_*(1-d)
def paint(p,n):
    """Pintura (gris medio: el tono lo pone cada variante), franja, escudo en la puerta, desconchones y óxido."""
    x,y,z=np.abs(p[:,0]),p[:,1],p[:,2]; g=noise(p,4.3,4); f=noise(p,26,4); fine=noise(p,95,3); N=len(p); c=np.full((N,3),.5)*(.90+.2*noise(p,1.7,3))[:,None]; m=np.ones(N); c=lerp(c,C(.60,.60,.58),ss(.7,1,n[:,2])*.5)
    side=ss(.80,.86,x)*ss(.45,.8,np.abs(n[:,0])); band=ss(.004,-.004,np.abs(z-.80)-.036)*side; thin=ss(.003,-.003,np.abs(z-.858)-.007)*side; b=np.maximum(band,thin); c=lerp(c,CREAM,b); m=m*(1-b)
    q=np.hypot(y-.08,z-.985); disc=ss(.082,.079,q)*side; ring=disc*ss(.066,.069,q); t=np.zeros(N)
    for z0,w,h in((1.030,.026,.034),(1.006,.036,.034),(.980,.046,.036)): t=np.maximum(t,(np.abs(y-.08)<w*np.clip((z0-z)/h,0,1))*(z<z0)*(z>z0-h))
    t=np.maximum(t,(np.abs(y-.08)<.007)*(z>.925)*(z<.95)); c=lerp(c,C(.030,.052,.034),disc); c=lerp(c,CREAM,np.clip(ring+t*disc,0,1)); m=m*(1-disc)
    arch=np.minimum(np.hypot(y-1.5,z-.40),np.hypot(y+1.5,z-.40))-.45; edge=ss(.10,.0,arch)*ss(.75,.85,x)+.85*ss(.66,.46,z)+.35*ss(.25,0,np.abs(y+2.45))+.22*ss(.7,1,n[:,2]); r=ss(.60,.72,edge*.42+g*.45+f*.35); chip=ss(.70,.73,f*.6+fine*.4+edge*.06); r=np.clip(np.maximum(r,chip*.9),0,1)
    halo=ss(.52,.70,edge*.42+g*.45+f*.35)*(1-r); c=lerp(c,RUST*1.8,halo*.35); rc=lerp(RUST*1.35,RUST2,ss(.35,.65,fine)); c=lerp(c,rc,r); m=m*(1-r)*(1-halo*.35); ro=.42+.12*g+(.90-.42)*r; return c,m,ro,np.zeros(N)
def finish(part,o,base,rough,metal,goal,k=1.,rusty=.0,bump=(.25,420)):
    p,n=V(o),Nv(o); N=len(p); c=np.broadcast_to(base,(N,3))*(.85+.3*noise(p,24,3))[:,None]; ro=np.broadcast_to(rough,N).astype(float); me_=np.broadcast_to(metal,N).astype(float); r=ss(.62-rusty*.35,.74-rusty*.3,noise(p,11,4)*.6+noise(p,70,3)*.4)*(rusty>0); c=lerp(c,lerp(RUST*1.2,RUST2,ss(.35,.65,noise(p,90,2))),r); ro=ro+(.9-ro)*r; me_=me_*(1-r); c,_,ro,me_=weather(p,n,c,np.zeros(N),ro,me_,k); return piece(part,o,c,ro,me_,0,goal,bump)
# ================= Carrocería =================
g=Half(1.04,(-2.62,.20),(2.60,1.96),H); X,Y,Z=g.X,g.Y,g.Z
SIDE=[(2.30,.50),(2.37,.62),(2.365,.93),(2.32,1.005),(2.10,1.050),(1.00,1.110),(-.86,1.110),(-2.47,1.095),(-2.49,.98),(-2.47,.52),(-2.10,.47),(2.05,.44)]; CAB=[(1.02,1.05),(.94,1.125),(.455,1.735),(.33,1.800),(-.58,1.805),(-.735,1.755),(-.865,1.12),(-.87,1.05)]
W=.935-.055*((Z-.86)/.42)**2-.075*ss(1.75,2.42,Y)**2-.02*ss(-2.1,-2.5,Y); low=smax(g.poly(SIDE),X-W.astype(np.float32),.05); low=low-.0085*bell(Z,.905,.020)*ss(.7,.8,X); wc=(.895-.165*ss(1.05,1.85,Z)).astype(np.float32); cab=smax(g.poly(CAB),X-wc,.065); body=smin(low,cab,.035)
hoodzone=np.maximum(np.maximum(X-.735,np.abs(Y-1.665)-.625),.90-Z)
for y in(1.5,-1.5): body=smin(body,np.maximum(np.maximum(np.maximum(np.abs(g.wheel(y,.485))-.030,X-.972),.82-X),.36-Z),.045)                                 # aletas ensanchadas
full=body; D=body
D=smax(D,-smax(g.poly([(.90,1.02),(.905,1.12),(.43,1.690),(.32,1.752),(-.565,1.756),(-.690,1.720),(-.80,1.12),(-.80,1.02)]),X-(wc-.050),.05),.01); D=smax(D,-g.box((0,.05,.80),(.835,.855,.34),.05),.01)                # cabina hueca
D=smax(D,-g.box((0,-1.665,1.06),(.815,.725,.38),.035),.012)                                                                                                     # batea
D=smax(D,-g.box((0,1.66,.86),(.66,.55,.36),.05),.012); D=np.maximum(D,-hoodzone)                                                                             # vano del motor
for y in(1.5,-1.5): D=smax(D,-np.maximum(g.wheel(y,.450),.52-X),.010)
D=smin(D,np.maximum(np.maximum(np.abs(g.wheel(-1.5,.468))-.012,np.maximum(X-.90,.505-X)),.50-Z),.012); D=smin(D,np.maximum(np.maximum(g.wheel(-1.5,.480),np.abs(X-.512)-.012),.50-Z),.012)      # pasos de rueda dentro de la batea
sidewin=g.poly([(.735,1.150),(.375,1.660),(.300,1.700),(-.560,1.704),(-.640,1.660),(-.735,1.150)])+.012; D=smax(D,-np.maximum(sidewin,.55-X),.012); D=smin(D,np.maximum(np.maximum(np.abs(Y-.445),X-wc+.012),np.maximum(np.maximum(wc-.050-X,1.13-Z),Z-1.60))-.010,.010)           # ventanillas y su montante
front=g.poly([(1.10,1.165),(1.00,1.120),(.36,1.735),(.60,1.90)]); a=np.array([.94,1.125]); b=np.array([.455,1.735]); u_=(b-a)/np.linalg.norm(b-a); along=(Y-a[0])*u_[0]+(Z-a[1])*u_[1]; across=np.abs((Y-a[0])*u_[1]-(Z-a[1])*u_[0]); L_=np.linalg.norm(b-a); wind=np.maximum(np.maximum(np.maximum(.065-along,along-L_+.045),across-.12),X-(wc-.085)); D=smax(D,-wind,.02)
D=smax(D,-np.maximum(np.maximum(np.abs(Z-1.455)-.185,np.abs(Y+.80)-.16),X-.615),.03)                                                                          # luneta
skin=lambda d:-(full+d)
def groove(d,w,depth,zone):
    global D; D=np.maximum(D,-np.maximum(np.maximum(np.abs(d)-w,skin(depth)),zone))
groove(g.poly([(.86,.50),(.87,1.115),(.405,1.752),(-.640,1.760),(-.785,1.115),(-.755,.50)]),.0085,.016,.80-X); groove(Y+.890,.012,.035,.62-Z); groove(np.maximum(X-.775,.655-Z),.0085,.016,Y+2.40); groove(Y-.985,.0085,.014,np.maximum(.75-X,.55-Z))
D=np.maximum(D,-np.maximum(np.maximum(X-.545,np.abs(Z-.835)-.105),2.285-Y)); D=smax(D,-np.maximum(np.hypot(X-.715,Z-.845)-.112,2.270-Y),.006); D=np.maximum(D,-np.maximum(np.maximum(np.abs(X-.858)-.045,np.abs(Z-.90)-.115),Y+2.452))          # calandra, faros y pilotos
D=smin(D,g.box((.935,-.60,1.035),(.020,.070,.014),.010),.008); D=smin(D,g.box((0,-2.495,1.02),(.09,.014,.018),.008),.006)                                      # tiradores
D=np.minimum(D,np.maximum(np.maximum(np.abs(X-.835)-.022,np.abs(Y+1.665)-.80),np.abs(Z-1.108)-.012))                                                            # borde de la batea
for k in range(8): D=np.minimum(D,g.box((.105+.2*k if k<4 else 9,-1.665,.690),(.040,.70,.012),.008)) if k<4 else D
o=g.mesh("Carroceria",D); p,n=V(o),Nv(o); x,y,z=np.abs(p[:,0]),p[:,1],p[:,2]; c,m,ro,me_=paint(p,n)
inside=((y>-.83)&(y<.96)&(x<np.interp(z,[1.05,1.85],[.895,.73])-.040)&(z<1.775)&(z>.45)&~((n[:,2]>.6)&(z>1.77)))*1.; bay=((y>1.04)&(y<2.27)&(x<.70)&(z<1.03))*1.; under=ss(.50,.44,z)*(n[:,2]<-.2); arch_=((np.minimum(np.hypot(y-1.5,z-.40),np.hypot(y+1.5,z-.40))<.458)&(x<.93))*1.; dark=np.clip(np.maximum.reduce([inside,bay*.85,under,arch_]),0,1); c=lerp(c,DARK*1.2,dark); m=m*(1-dark); ro=ro*(1-dark)+.9*dark
bed=((y<-.93)&(y>-2.40)&(x<.822)&(z<.72))*1.; c=lerp(c,lerp(c,RUST,ss(.4,.6,noise(p,9,4))),bed*.8); m=m*(1-bed*.7); c,m,ro,me_=weather(p,n,c,m,ro,me_); piece("Cuerpo",o,c,ro,me_,m,15000)
# (hoodzone no mira la altura: lo de debajo del motor se quita del capó más abajo)
# capó: la misma chapa, con nervio y tomas de aire
h=np.maximum(np.maximum(full,hoodzone+.006),-(full+.024)); h=np.minimum(h,np.maximum(np.maximum(np.abs(X-.30)-.030,np.abs(Y-1.62)-.50),np.maximum(full+.010,-(full+.050)))); h=smin(h,np.maximum(np.maximum(X-.20-.05*(Y-1.6),np.abs(Y-1.60)-.52),np.abs(full)-.014),.02)
h=np.maximum(h,.93-Z); hood=g.mesh("Capo",h); p,n=V(hood),Nv(hood); c,m,ro,me_=paint(p,n); un=(n[:,2]<-.3)*1.; c=lerp(c,DARK,un); m=m*(1-un); c,m,ro,me_=weather(p,n,c,m,ro,me_); piece("Capo",hood,c,ro,me_,m,1500); say("carrocería",len(V(o)))
# cristales, sucios
gl=np.maximum(np.maximum(np.abs(np.where(X>wc-.045,0,1)*1.+0*Y),9),9); t=.0065 if not LOOK else .011
side_=np.maximum(np.maximum(sidewin-.010,np.abs(X-(wc-.026))-t),-.0*Y); wi=np.maximum(np.maximum(np.maximum(np.maximum(.055-along,along-L_+.035),X-(wc-.075)),np.abs((Y-a[0])*u_[1]-(Z-a[1])*u_[0]+.020)-t),0*X-1); re_=np.maximum(np.maximum(np.maximum(np.abs(Z-1.455)-.195,X-.625),np.abs(Y+.800-(1.455-Z)*.20)-t),0*X-1)
o=g.mesh("Vidrio",np.minimum(np.minimum(side_,wi),re_)); finish("Vidrio",o,C(.05,.06,.06),.15,0,700,.3)
# ================= Rueda =================
def wheel(h=.0052 if not LOOK else .009):
    f=Field((-.15,-.40,-.40),(.15,.40,.40),h); gx=[(np.arange(f.n[i])*h+f.lo[i]).astype(np.float32).reshape([-1 if j==i else 1 for j in range(3)]) for i in range(3)]; x,y,z=gx; r=np.sqrt(y*y+z*z); an=np.arctan2(z,y); qx,qr=np.abs(x)-.078,np.abs(r-.292)-.046; tire=np.sqrt(np.maximum(qx,0)**2+np.maximum(qr,0)**2)+np.minimum(np.maximum(qx,qr),0)-.036
    lug=np.abs(((an/(2*np.pi)*26+np.sign(x)*.25+np.abs(x)*3.2)%1)-.5)*2; tire=np.where(r>.335,np.maximum(tire,-np.maximum(np.maximum(.012-(np.abs(lug-.0)*.040-.004),0)*0+ (lug*.042-.013),.362-r)),tire); tire=np.maximum(tire,-np.maximum(np.abs(x)-.007,.362-r)); tire=np.maximum(tire,.196-r); tire=tire-.0022*bell(r,.262,.005)-.002*bell(r,.238,.004)
    rim=np.maximum(np.abs(r-.198)-.007,np.abs(x)-.104); dish=np.maximum(np.abs(x-.030-.055*ss(.10,.17,r)+.050*ss(.17,.196,r))-.008,r-.198); hole=np.sqrt((np.abs(((an/(2*np.pi)*8)%1)-.5)*2*np.pi/8*.142)**2+(r-.142)**2)-.020; dish=np.maximum(dish,-hole); hub=np.maximum(np.abs(x-.050)-.035,r-.052); nut=np.maximum(np.sqrt((np.abs(((an/(2*np.pi)*6)%1)-.5)*2*np.pi/6*.080)**2+(r-.080)**2)-.0115,np.abs(x-.048)-.014)
    f.D=np.broadcast_to(np.minimum(np.minimum(rim,smin(dish,hub,.012)),nut),f.n).astype(np.float32); ri=f.mesh("Llanta"); f.D=np.broadcast_to(tire,f.n).astype(np.float32); return ri,f.mesh("Goma")
RI,GO=wheel()
def place(src,name,M):
    me=src.data.copy(); q=np.c_[V(src),np.ones(len(src.data.vertices))]@np.array(M).T; me.vertices.foreach_set("co",q[:,:3].astype(np.float32).ravel())
    if np.linalg.det(np.array(M)[:3,:3])<0: me.flip_normals()
    me.update(); o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); return o
spots=[(s,y,Matrix.Translation((s*.835,y,.372))@Matrix.Rotation(a_,4,"X")@Matrix.Diagonal((s,1,1,1))) for s,y,a_ in((1,1.5,.3),(-1,1.5,1.7),(1,-1.5,2.2),(-1,-1.5,4.0))]
steer=Matrix.Rotation(math.radians(14),4,"Z")
for s,y,M in spots:
    if y>0: t_=Matrix.Translation((s*.835,y,0)); M=t_@steer@t_.inverted()@M
    a=place(RI,"Llanta",M); finish("Cuerpo",a,C(.34,.33,.30),.55,.3,800,1.0,.9); a=place(GO,"Goma",M); finish("Cuerpo",a,RUBBER*1.5,.88,0,1300,.9)
sp=Matrix.Translation((.30,-1.06,1.02))@Matrix.Rotation(math.radians(-14),4,"X")@Matrix.Rotation(math.radians(90),4,"Z"); a=place(RI,"Llanta",sp); finish("Cuerpo",a,C(.34,.33,.30),.55,.3,600,.7,1.); a=place(GO,"Goma",sp); finish("Cuerpo",a,RUBBER*1.5,.88,0,900,.8)
bpy.data.objects.remove(RI); bpy.data.objects.remove(GO); say("ruedas")
# ================= Lo demás =================
def F(lo,hi,h=.0062): return Field(lo,hi,h if not LOOK else .010)
def bx(f,c,r,e=.008,rot=0.,cut=False):
    """Caja de cantos redondos girada alrededor de x."""
    c=np.asarray(c,float); m=max(r)+.03; w,(A,B,Q)=f.win(c-m,c+m); A=A-c[0];B=B-c[1];Q=Q-c[2]; cs,sn=math.cos(rot),math.sin(rot); B,Q=B*cs+Q*sn,-B*sn+Q*cs; q=[abs(k)-(v-e) for k,v in zip((A,B,Q),r)]; f.put(w,np.sqrt(sum(np.maximum(a,0)**2 for a in q))+np.minimum(np.maximum(np.maximum(q[0],q[1]),q[2]),0)-e,.004,cut); return f
f=F((-1.02,2.20,.28),(1.02,2.62,1.10)); bx(f,(0,2.435,.565),(.965,.055,.085),.028); bx(f,(0,2.50,.565),(.80,.030,.030),.012,0,True)                              # parachoques
for s in(-1,1): f.path([(s*.36,2.46,.50),(s*.36,2.545,.62),(s*.36,2.545,.96),(s*.34,2.50,1.00)],.026,.006); bx(f,(s*.62,2.40,.44),(.03,.09,.05),.01)
f.path([(-.36,2.545,.80),(.36,2.545,.80)],.022,.006); f.path([(-.36,2.505,1.0),(.36,2.505,1.0)],.024,.006); finish("Cuerpo",f.mesh("Defensa"),DARK*1.3,.55,.35,2200,.9,.75)
f=F((-.96,-2.72,.36),(.96,-2.42,.74)); bx(f,(0,-2.575,.52),(.90,.055,.075),.022); bx(f,(0,-2.60,.575),(.42,.05,.022),.008); f.ell((0,-2.655,.62),(.026,.026,.026),.01); f.cone((0,-2.655,.55),(0,-2.655,.61),.016,.012,.01); finish("Cuerpo",f.mesh("ParachoquesTrasero"),STEEL*.55,.5,.4,900,1.,.8)
f=F((-.58,2.24,.70),(.58,2.36,.97),.005)
for k in range(6): bx(f,(0,2.318,.752+k*.034),(.545,.012,.0065),.004)
for x_ in(-.36,-.12,.12,.36): bx(f,(x_,2.312,.835),(.009,.010,.105),.004)
bx(f,(0,2.33,.836),(.085,.010,.030),.006); finish("Cuerpo",f.mesh("Calandra"),STEEL*.75,.42,.5,1500,.7,.5)
for s in(-1,1):
    for nm,c_,r_,base,rough in(("Faro",(s*.715,2.300,.845),.098,C(.62,.60,.50),.12),):
        f=F((c_[0]-.13,2.22,.72),(c_[0]+.13,2.37,.97),.0045); f.ell(c_,(r_,.040,r_),.004); w_,(A,B,Q)=f.win((c_[0]-.13,2.2,.70),(c_[0]+.13,2.40,1.0)); rr=np.hypot(A-c_[0],Q-c_[2]); f.put(w_,np.maximum(np.abs(rr-.103)-.007,np.abs(B-2.325)-.020),.003); o=f.mesh(nm); p,n=V(o),Nv(o); q=np.hypot(p[:,0]-c_[0],p[:,2]-c_[2]); rimk=ss(.094,.098,q); c=lerp(np.broadcast_to(base,p.shape)*(.8+.25*np.sin(p[:,0]*420)*ss(.09,.07,q))[:,None],STEEL*.7,rimk); c=lerp(c,DIRT,ss(.35,.65,noise(p,16,4))*.55); piece("Cuerpo",o,c,rough+.45*ss(.35,.65,noise(p,16,4)),rimk*.5,0,320)
    f=F((s*.858-.06,-2.50,.77),(s*.858+.06,-2.42,1.03),.005); bx(f,(s*.858,-2.460,.90),(.041,.014,.110),.006); o=f.mesh("Piloto"); p,n=V(o),Nv(o); z=p[:,2]; c=lerp(C(.26,.010,.008),C(.34,.12,.012),ss(.925,.930,z)*ss(.965,.960,z)); c=lerp(c,C(.40,.38,.34),ss(.815,.810,z)); c=lerp(c,DIRT,ss(.40,.68,noise(p,14,4))*.6); piece("Cuerpo",o,c,.25+.4*ss(.4,.7,noise(p,14,4)),0,0,120)
    f=F((s*1.04-.13,.66,1.10),(s*1.04+.13,.90,1.50),.0055); f.path([(s*.90,.80,1.17),(s*1.03,.80,1.20),(s*1.05,.79,1.29)],.011,.006); f.path([(s*.90,.80,1.40),(s*1.05,.79,1.42)],.009,.006); bx(f,(s*1.055,.775,1.325),(.072,.022,.105),.016); o=f.mesh("Retrovisor"); p,n=V(o),Nv(o); gl_=((n[:,1]<-.7)&(np.abs(p[:,0]-s*1.055)<.062)&(np.abs(p[:,2]-1.325)<.093))*1.; c=lerp(np.broadcast_to(DARK*1.4,p.shape),C(.30,.33,.35),gl_); c,_,ro,me_=weather(p,n,c,gl_*0,.55-.45*gl_,gl_*.9,.6); piece("Cuerpo",o,c,ro,me_,0,420)
# baca con cuatro faros, bajos y ejes
f=F((-.80,-.72,1.74),(.80,.52,2.02),.0065)
for y_ in(.36,-.52): f.path([(-.70,y_,1.775),(-.70,y_,1.86),(.70,y_,1.86),(.70,y_,1.775)],.015,.006)
for x_ in(-.70,-.35,0,.35,.70): f.path([(x_,.36,1.86),(x_,-.52,1.86)],.012,.006)
f.path([(-.70,.42,1.90),(.70,.42,1.90)],.015,.006); [f.path([(x_,.36,1.86),(x_,.42,1.90)],.012,.006) for x_ in(-.70,.70)]; finish("Cuerpo",f.mesh("Baca"),DARK*1.2,.6,.3,1700,.7,.7)
for i,x_ in enumerate((-.51,-.17,.17,.51)):
    f=F((x_-.10,.36,1.88),(x_+.10,.53,2.09),.005); f.ell((x_,.44,1.985),(.080,.055,.080),.01); w_,(A,B,Q)=f.win((x_-.1,.36,1.88),(x_+.1,.53,2.09)); f.put(w_,B-.488,.004) if False else None; q_=f.D[w_]; f.D[w_]=np.maximum(q_,B-.480); f.cone((x_,.43,1.90),(x_,.43,1.92),.014,.014,.01); o=f.mesh("FaroBaca"); p,n=V(o),Nv(o); q=np.hypot(p[:,0]-x_,p[:,2]-1.985); le=ss(.066,.062,q)*(n[:,1]>.5); c=lerp(np.broadcast_to(DARK,p.shape),C(.56,.48,.26),le); c,_,ro,me_=weather(p,n,c,le*0,.5-.35*le,le*0,.6); piece("Cuerpo",o,c,ro,0,0,260)
f=F((-.92,-2.40,.20),(.92,2.30,.56),.011)
for s in(-1,1): bx(f,(s*.40,-.05,.445),(.040,2.30,.055),.008); f.path([(s*.62,1.02,.40),(s*.62,1.98,.40)],.016,.006); bx(f,(s*.52,-1.5,.44),(.035,.52,.018),.006)
for y_ in(1.5,-1.5): f.cone((-.78,y_,.372),(.78,y_,.372),.040,.040,.01); f.ell((.10,y_,.372),(.13,.13,.12),.04)
f.cone((0.05,-1.45,.38),(.05,.90,.44),.028,.028,.01); f.path([(-.28,1.0,.42),(-.28,-.6,.38),(-.60,-1.0,.37),(-.60,-2.40,.38)],.026,.01); f.cone((-.28,-.15,.39),(-.28,.45,.40),.075,.075,.02); bx(f,(-.62,-.25,.44),(.14,.42,.075),.02); finish("Cuerpo",f.mesh("Bajos"),DARK*.9,.85,.1,1600,1.,.9)
# motor, a la vista con el capó abierto
f=F((-.60,1.10,.50),(.60,2.20,1.02),.0085); bx(f,(0,1.62,.72),(.16,.34,.17),.02)
for s in(-1,1): bx(f,(s*.17,1.62,.86),(.055,.31,.045),.014); [f.cone((s*.235,1.36+k*.17,.80),(s*.31,1.36+k*.17,.70),.022,.022,.01) for k in range(4)]; f.path([(s*.12,1.9,.93),(s*.34,2.0,.90),(s*.36,2.14,.80)],.024,.01)
f.cone((0,1.56,.92),(0,1.56,.985),.135,.135,.01); f.cone((0,1.56,.985),(0,1.56,1.0),.03,.03,.005); bx(f,(0,2.155,.76),(.42,.030,.20),.01); bx(f,(-.46,1.32,.84),(.10,.085,.085),.01); bx(f,(.47,1.35,.80),(.08,.12,.06),.03); f.cone((0,2.02,.72),(0,2.06,.72),.15,.15,.01); f.path([(-.40,1.40,.93),(-.2,1.5,.96),(.02,1.72,.93),(.3,1.5,.93),(.47,1.38,.86)],.011,.01); finish("Cuerpo",f.mesh("Motor"),C(.16,.155,.15),.6,.3,2300,.55,.65)
# interior: asiento corrido, salpicadero, volante, palanca
f=F((-.84,-.80,.46),(.84,.96,1.56),.0085); bx(f,(0,-.22,.80),(.70,.27,.095),.05); bx(f,(0,-.565,1.10),(.70,.085,.33),.06,-.16); bx(f,(0,.80,1.02),(.80,.13,.11),.04); bx(f,(0,.70,1.085),(.78,.05,.022),.015)
for x_ in(-.35,.35): bx(f,(x_,-.585,1.10),(.012,.09,.30),.01,-.16,True)
f.path([(.0,.42,.52),(.02,.30,.94)],.011,.01); f.ell((.02,.295,.96),(.024,.024,.024),.01); f.cone((-.38,.72,1.02),(-.38,.44,1.14),.022,.022,.01); cen=C(-.38,.42,1.15); ax_=C(0,-.40,.17); ax_/=np.linalg.norm(ax_); e1,e2=C(1,0,0),np.cross(ax_,C(1,0,0)); an=np.linspace(0,2*np.pi,33); f.path(cen+np.outer(np.cos(an)*.185,e1)+np.outer(np.sin(an)*.185,e2),.0145,.004)
for a_ in(.2,math.pi-.2,-math.pi/2): f.cone(cen+ax_*-.01,cen+(e1*math.cos(a_)+e2*math.sin(a_))*.18,.013,.010,.006)
o=f.mesh("Interior"); p,n=V(o),Nv(o); seat=(p[:,1]<.12)*1.; c=lerp(np.broadcast_to(DARK*1.3,p.shape),C(.115,.066,.036),seat); c=lerp(c,C(.21,.17,.11),seat*ss(.60,.68,noise(p,7,4))); c=lerp(c,DIRT,ss(.5,.9,n[:,2])*ss(.4,.6,noise(p,8,4))*.7); piece("Cuerpo",o,c,.75,0,0,2300)
# en la batea: bidón, caja de herramientas y soga
f=F((-.74,-2.36,.68),(.10,-1.20,1.22),.0068); bx(f,(-.56,-1.42,.935),(.085,.175,.235),.03); bx(f,(-.56,-1.42,.935),(.10,.02,.17),.01) ; f.path([(-.56,-1.50,1.17),(-.56,-1.49,1.21),(-.56,-1.36,1.21),(-.56,-1.35,1.17)],.013,.008); f.cone((-.56,-1.56,1.15),(-.56,-1.60,1.20),.026,.026,.008); o=f.mesh("Bidon"); finish("Cuerpo",o,C(.055,.072,.036),.6,0,700,.7,.6)
f=F((-.40,-2.36,.68),(.60,-1.95,1.0),.0068); bx(f,(.10,-2.14,.80),(.30,.13,.10),.012); bx(f,(.10,-2.14,.905),(.31,.14,.016),.008); f.path([(.0,-2.14,.92),(.02,-2.14,.955),(.18,-2.14,.955),(.20,-2.14,.92)],.009,.004); finish("Cuerpo",f.mesh("CajaHerramientas"),C(.25,.030,.022),.55,0,500,.6,.6)
an=np.linspace(0,2*np.pi*5,150); f=F((.22,-1.98,.68),(.76,-1.44,.86),.0062); f.path(np.stack([.49+np.cos(an)*(.19-.004*an/6.28),-1.71+np.sin(an)*(.19-.004*an/6.28),.715+an/(2*np.pi)*.020],1),.0125,.002); o=f.mesh("Soga"); p=V(o); finish("Cuerpo",o,C(.26,.19,.11),.95,0,900,.5)
say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
VAR=dict(verde=C(.052,.082,.050),amarilla=C(.42,.235,.030),blanca=C(.44,.45,.42))
if LOOK:
    for part,o,_ in PIECES:
        m_=o.data.materials[0].node_tree; b=next(x for x in m_.nodes if x.type=="BSDF_PRINCIPLED"); at=o.data.color_attributes; n=len(o.data.vertices); q=np.empty(n*4,np.float32); at["Brillo"].data.foreach_get("color",q); mk=q.reshape(-1,4)[:,2:3].copy(); q=np.empty(n*4,np.float32); at["Tono"].data.foreach_get("color",q); q=q.reshape(-1,4); q[:,:3]*=1-mk+mk*VAR["verde"]/.5; at["Tono"].data.foreach_set("color",q.ravel())
        if part=="Vidrio": b.inputs["Alpha"].default_value=.45
    bpy.ops.mesh.primitive_plane_add(size=60); g_=bpy.data.materials.new("suelo"); g_.use_nodes=True; next(x for x in g_.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(.10,.085,.065,1); bpy.context.object.data.materials.append(g_)
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.42,.48,.55,1); w.node_tree.nodes["Background"].inputs[1].default_value=.9
    def lamp(at,e,s): d=bpy.data.lights.new("l","AREA"); d.energy=e; d.size=s; o=bpy.data.objects.new("l",d); o.location=at; o.rotation_euler=(Vector((0,0,.9))-Vector(at)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    lamp((-4,5,4.5),700,2); lamp((5,3,2.5),200,2); sc.cycles.samples=40; sc.render.resolution_x,sc.render.resolution_y=1100,720; cam=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co); sc.camera=co; cam.lens=45
    for name,at,to in(("frente",(-4.3,5.2,1.9),(0,.2,.85)),("detras",(4.2,-5.4,2.6),(0,-.3,.85)),("lado",(-7.2,.0,1.5),(0,0,.9))):
        co.location=at; co.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/camioneta_{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
k_=M["brillo"][:,:,2:3]; 
for name,tint in VAR.items(): save("Camioneta_"+name,col*(1-k_+k_*tint/.5),True)
os.remove(DEST+NAME+"_color.png"); say("pinturas")
