"""Banco de trabajo de los objetos de las misiones sorpresa: formas, pinturas, rótulos y fotos. Lo ejecutan presion.py, auxilio.py y traslado.py.
Antes hay que dar NAME (carpeta), JO (origen de cada parte) y, si hace falta, WEIGHT (detalle de textura por malla).
Uso de cada uno: blender -b --python X.py -- [mirar|horneado [lámina…]] <carpeta del archivo> («mirar», lo esculpido; «horneado», lo que verá Unity; sin nada, hornea). Metros; x derecha, y fondo, z arriba (Unity: x, z, y); el frente mira a -y."""
import sys,os,math,time
import bpy,numpy as np
from mathutils import Vector,Matrix
from campo import Field,noise
from cuerpo import reset
A_=sys.argv[sys.argv.index("--")+1:-1]; BAKED="horneado" in A_; LOOK="mirar" in A_ or BAKED; ONLY=[a for a in A_ if a not in("mirar","horneado")]; SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print(f"[{NAME.upper()} %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); H=.0042 if LOOK else .0028; PIECES=[]; TUF=[]; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; STRIP=.004; CAGE,RAY,AOD=.005,.013,.12; WEIGHT=globals().get("WEIGHT",{})
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1)); bell=lambda x,c,w:np.exp(-((x-c)/w)**2)
_c=open(HERE_+"/../Camioneta/camioneta.py",encoding="utf8").read(); exec(_c[_c.index("def V(o)"):_c.index("def poly(P")]); exec(_c[_c.index("def piece("):_c.index("def paint(p,n)")]); exec(_c[_c.index("def finish("):_c.index("# ================= Carrocería")]); exec(_c[_c.index("def bx(f"):_c.index("f=F((-1.02,2.20")])
_g=open(HERE_+"/../Generador/generador.py",encoding="utf8").read(); exec(_g[_g.index("def F(lo"):_g.index("# ---- Patín")])
OCHRE,CREAM2,RED,BLUE,GREEN,COPPER,BRASS,FROST=C(.46,.25,.022),C(.50,.46,.35),C(.40,.022,.014),C(.018,.060,.20),C(.045,.25,.055),C(.42,.17,.065),C(.46,.30,.085),C(.62,.72,.78)
TEAL,GREY,WHITE=C(.060,.115,.105),C(.16,.175,.18),C(.62,.61,.56)
def at(o,*p): return tuple(np.asarray(o,float)+np.asarray(p,float))
def bar(u,v,cx,cz,hx,hz): return (np.abs(u-cx)<hx)&(np.abs(v-cz)<hz)
def dirty(p,n,c,ro,k=1.):
    """Polvo arriba, mugre en los rincones y roces: cosas usadas bajo techo."""
    g=noise(p,9,4); f=noise(p,46,4); up=ss(.55,.95,n[:,2])*ss(.38,.66,g*.6+f*.4)*.55*k; c=lerp(c,DIRT*1.2,up); gr=ss(.56,.74,noise(p,15,4))*.45*k; c=c*(1-gr*.6)[:,None]; return c,np.clip(ro+up*.35+gr*.1,0,1)
def frost(p,n,c,ro,amount):
    """Escarcha: agarra en lo frío, por arriba y a manchas."""
    f=np.clip(ss(.45,.72,noise(p,13,4)*.6+noise(p,70,3)*.4+.16*n[:,2])*amount,0,.9); return lerp(c,FROST*(.75+.4*noise(p,160,2))[:,None],f),np.clip(ro+(.85-ro)*f,0,1)
def sector(f,c,r0,r1,half_y,a0,a1,k=.001,cut=False):
    """Trozo de corona plano, de cara a -y: ángulos en grados desde arriba y a la derecha, como un reloj."""
    c=np.asarray(c,float); w,(X,Y,Z)=f.win(c-[r1+.02,half_y+.012,r1+.02],c+[r1+.02,half_y+.012,r1+.02]); X=X-c[0];Y=Y-c[1];Z=Z-c[2]; r=np.hypot(X,Z); d=np.maximum(np.abs(r-(r0+r1)/2)-(r1-r0)/2,np.abs(Y)-half_y)
    if a1-a0<359: an=(np.degrees(np.arctan2(X,Z))-(a0+a1)/2+180)%360-180; d=np.maximum(d,np.radians(np.abs(an)-(a1-a0)/2)*np.maximum(r,.01))
    f.put(w,d.astype(np.float32),k,cut); return f
FONT=None; TXT={}
def text(u,v,s,cx,cz,h,align="CENTER"):
    """Rótulo impreso con la letra del juego: cuánta tinta cae en cada punto (u a la derecha, v hacia arriba)."""
    global FONT
    if s not in TXT:
        FONT=FONT or bpy.data.fonts.load(os.path.abspath(HERE_+"/../../../Assets/_Project/Resources/UI/Fonts/IBMPlexMono-SemiBold.ttf")); q=bpy.data.curves.new("t","FONT"); q.body=s; q.font=FONT; q.size=1; q.fill_mode="FRONT"; o=bpy.data.objects.new("t",q); bpy.context.collection.objects.link(o); m=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); m.calc_loop_triangles()
        P=np.array([x.co[:2] for x in m.vertices]); R=44; lo=P.min(0)-.06; wh=np.ceil((P.max(0)+.06-lo)*R).astype(int)+1; G=np.zeros(wh,np.float32)
        for t in m.loop_triangles:
            a,b,d=((P[i]-lo)*R for i in t.vertices); i0=np.maximum(np.floor(np.minimum(np.minimum(a,b),d)).astype(int),0); i1=np.minimum(np.ceil(np.maximum(np.maximum(a,b),d)).astype(int)+1,wh); I,J=np.meshgrid(np.arange(i0[0],i1[0]),np.arange(i0[1],i1[1]),indexing="ij"); s_=[(y[0]-x[0])*(J-x[1])-(y[1]-x[1])*(I-x[0]) for x,y in((a,b),(b,d),(d,a))]; ok=((s_[0]>=0)&(s_[1]>=0)&(s_[2]>=0))|((s_[0]<=0)&(s_[1]<=0)&(s_[2]<=0)); G[i0[0]:i1[0],i0[1]:i1[1]][ok]=1
        cap=[x.co[1] for x in m.vertices]; TXT[s]=(G,lo,R,min(0,min(cap)),P[:,0].min(),P[:,0].max()); bpy.data.objects.remove(o)
    G,lo,R,_,x0,x1=TXT[s]; k=h/.698; x=(np.asarray(u)-cx)/k+((x0+x1)/2 if align=="CENTER" else x0); y=(np.asarray(v)-cz)/k+.349; i=(x-lo[0])*R; j=(y-lo[1])*R; a=np.floor(i).astype(int); b=np.floor(j).astype(int); fa,fb=i-a,j-b; out=0
    for da in(0,1):
        for db in(0,1): ok=(a+da>=0)&(a+da<G.shape[0])&(b+db>=0)&(b+db<G.shape[1]); out=out+np.where(ok,G[np.clip(a+da,0,G.shape[0]-1),np.clip(b+db,0,G.shape[1]-1)],0)*(fa if da else 1-fa)*(fb if db else 1-fb)
    return out
def plate(part,name,c,w,h,lines,base,ink,goal=130,t=.0025,screws=True):
    """Chapa grabada: rótulos finos en una malla aparte, para que se lean. lines: texto, x, z y alto, desde su centro."""
    f=F(at(c,-w/2-.006,-t-.008,-h/2-.006),at(c,w/2+.006,.006,h/2+.006),.0015 if LOOK else .0010); box(f,at(c,0,-t/2,0),(w/2,t/2+.001,h/2),.0012,.001)
    o=f.mesh(name,smooth=0); p,n=V(o)-np.array(c),Nv(o); u,v=p[:,0],p[:,2]; q=np.zeros(len(p))
    for s,x,z,k in lines: q=np.maximum(q,text(u,v,s,x,z,k))
    col=np.broadcast_to(base,p.shape)*(.82+.3*noise(p,40,3))[:,None]; rim=ss(.0030,.0018,np.minimum(w/2-np.abs(u),h/2-np.abs(v))); col=lerp(col,ink,np.maximum(q*(.95-.22*ss(.62,.72,noise(p,60,3))),rim*.0)*(n[:,1]<-.5)); sc_=np.zeros(len(p))
    if screws:
        for a in(-1,1): sc_=np.maximum(sc_,ss(.0034,.0026,np.hypot(u-a*(w/2-.007),v)))
    col=lerp(col,STEEL*.6,sc_); col,ro=dirty(p,n,col,.45+.0*u,.8); return piece(part,o,col,ro,sc_*.7,0,goal,(.05,600))
# ---- Fotos ----
GROUPS={}
def baked():
    """Lo que verá Unity: las mallas del .bin con sus tres texturas, en lugar de las esculpidas."""
    import struct
    m=bpy.data.materials.new("horneado"); m.use_nodes=True; t=m.node_tree; b=next(x for x in t.nodes if x.type=="BSDF_PRINCIPLED"); L=t.links.new; d=os.path.abspath(HERE_+f"/../../../Assets/_Project/Art/Models/{NAME}/{NAME}_")
    def tex(n,cs): i=t.nodes.new("ShaderNodeTexImage"); i.image=bpy.data.images.load(d+n+".png"); i.image.colorspace_settings.name=cs; return i
    L(tex("color","sRGB").outputs[0],b.inputs["Base Color"]); k=tex("mask","Non-Color"); s=t.nodes.new("ShaderNodeSeparateColor"); L(k.outputs[0],s.inputs[0]); L(s.outputs[0],b.inputs["Metallic"]); v=t.nodes.new("ShaderNodeMath"); v.operation="SUBTRACT"; v.inputs[0].default_value=1; L(k.outputs[1],v.inputs[1]); L(v.outputs[0],b.inputs["Roughness"]); n=t.nodes.new("ShaderNodeNormalMap"); L(tex("normal","Non-Color").outputs[0],n.inputs["Color"]); L(n.outputs[0],b.inputs["Normal"])
    with open(HERE_+f"/salida/{NAME}.bin","rb") as f:
        I=lambda: struct.unpack("<i",f.read(4))[0]
        for _ in range(I()):
            q=f.read(I()).decode(); a,c=I(),I(); p=np.frombuffer(f.read(a*12),"<f4").reshape(-1,3)[:,[0,2,1]]; f.read(a*12); uv=np.frombuffer(f.read(a*8),"<f4").reshape(-1,2); tr=np.frombuffer(f.read(c*12),"<i4").reshape(-1,3)[:,[0,2,1]]
            me=bpy.data.meshes.new(q); me.from_pydata(p.tolist(),[],tr.tolist()); u=me.uv_layers.new(); u.data.foreach_set("uv",uv[tr.ravel()].ravel()); me.polygons.foreach_set("use_smooth",np.ones(c,bool)); me.materials.append(m); o=bpy.data.objects.new(q,me); bpy.context.collection.objects.link(o); GROUPS[q]=[o]; JO[q]=(0,0,0)
def studio():
    if BAKED: [setattr(o,"hide_render",True) for _,o,_ in PIECES]; baked()
    else: [GROUPS.setdefault(q,[]).append(o) for q,o,_ in PIECES]
    bpy.ops.mesh.primitive_plane_add(size=14); g_=bpy.data.materials.new("suelo"); g_.use_nodes=True; next(x for x in g_.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(.10,.095,.085,1); bpy.context.object.data.materials.append(g_); bpy.context.object.name="Suelo"
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.45,.50,.56,1); w.node_tree.nodes["Background"].inputs[1].default_value=.55; sc.cycles.samples=40; sc.render.resolution_x,sc.render.resolution_y=1000,760; cam=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co); sc.camera=co; cam.clip_start=.01
def glow(part,col,k,drawn=False):
    """En el juego estas partes llevan un material que brilla; aquí se imita para la foto."""
    m=bpy.data.materials.new("luz"); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=="BSDF_PRINCIPLED"); b.inputs["Base Color"].default_value=(*col,1); b.inputs["Emission Color"].default_value=(*col,1); b.inputs["Emission Strength"].default_value=k; b.inputs["Roughness"].default_value=.3
    if drawn: t=m.node_tree; q=t.nodes.new("ShaderNodeTexImage" if BAKED else "ShaderNodeVertexColor"); setattr(q,*(("image",bpy.data.images[NAME+"_color.png"]) if BAKED else ("layer_name","Tono"))); x=t.nodes.new("ShaderNodeVectorMath"); x.operation="MULTIPLY"; x.inputs[1].default_value=col; t.links.new(q.outputs[0],x.inputs[0]); [t.links.new(x.outputs[0],b.inputs[i]) for i in("Base Color","Emission Color")]   # el dibujo también manda en la luz
    for o in GROUPS[part]: o.data.materials[0]=m
def glass(part,col=(.8,.9,.9),a=.16):
    m=bpy.data.materials.new("vidrio"); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=="BSDF_PRINCIPLED"); b.inputs["Base Color"].default_value=(*col,1); b.inputs["Alpha"].default_value=a; b.inputs["Roughness"].default_value=.06
    for o in GROUPS[part]: o.data.materials[0]=m
def shot(name,show,a,to,lens=55,k=1.,wall=None):
    """show: parte, sitio y giro (grados x, y, z). wall: y de la pared de detrás."""
    if ONLY and name not in ONLY: return
    for o in [o for o in bpy.data.objects if o.name.startswith(("tmp","luz_"))]: bpy.data.objects.remove(o)
    for q,os_ in GROUPS.items():
        for o in os_: o.hide_render=True
    from mathutils import Euler
    for q,t,r in show:
        M=Matrix.Translation(Vector(t))@Euler([math.radians(x) for x in r]).to_matrix().to_4x4()@Matrix.Translation(-Vector(JO[q]))
        for o in GROUPS[q]: d=o.copy(); d.name="tmp"; d.hide_render=False; d.matrix_world=M; bpy.context.collection.objects.link(d)
    if wall is not None: bpy.ops.mesh.primitive_plane_add(size=9,location=(0,wall,0),rotation=(math.pi/2,0,0)); bpy.context.object.name="tmp"; bpy.context.object.data.materials.append(bpy.data.materials["suelo"])
    to=Vector(to); S=(Vector(a)-to).length
    for q,e,s in(((-.75,-.9,.95),30,.45),((1.0,-.6,.35),9,.45),((.3,.9,.9),12,.5)):
        d=bpy.data.lights.new("l","AREA"); d.energy=e*S*S*.75*k; d.size=s*S; o=bpy.data.objects.new("luz_",d); o.location=to+Vector(q)*S; o.rotation_euler=(to-o.location).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    co=sc.camera; co.data.lens=lens; co.location=a; co.rotation_euler=(to-Vector(a)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/{NAME}/{"h_" if BAKED else ""}{name}.png"; bpy.ops.render.render(write_still=True)
