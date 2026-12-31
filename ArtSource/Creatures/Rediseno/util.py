from cuerpo import *
from mathutils.bvhtree import BVHTree
R=np.random.default_rng(7)
def V(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("co",a); return a.reshape(-1,3).astype(float)
def setV(o,v): o.data.vertices.foreach_set("co",np.asarray(v,np.float32).ravel()); o.data.update()
def N(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("normal",a); return a.reshape(-1,3).astype(float)
def ss(a,b,x): t=np.clip((np.asarray(x,float)-a)/(b-a),0,1); return t*t*(3-2*t)
def deform(parts,fn,only=None):
    for k,o in parts.items():
        if only is None or any(s in k for s in only): setV(o,fn(V(o)))
def comps(o):
    n=len(o.data.vertices); e=np.empty(len(o.data.edges)*2,np.int32); o.data.edges.foreach_get("vertices",e); e=e.reshape(-1,2); L=np.arange(n)
    while True:
        m=np.minimum(L[e[:,0]],L[e[:,1]]); K=L.copy(); np.minimum.at(K,e[:,0],m); np.minimum.at(K,e[:,1],m); K=K[K]
        if (K==L).all(): return L
        L=K
def tree(*obs):
    vs,fs,b=[],[],0
    for o in obs: v=V(o); vs+=v.tolist(); fs+=[[i+b for i in p.vertices] for p in o.data.polygons]; b+=len(v)
    return BVHTree.FromPolygons(vs,fs)
def mat(name,col,rough=.4,sss=0,emit=None,metal=0,alpha=1,trans=0,coat=0):
    m=bpy.data.materials.new(name); m.use_nodes=True; b=next(n for n in m.node_tree.nodes if n.type=="BSDF_PRINCIPLED"); I=b.inputs
    I["Base Color"].default_value=(*col,1); I["Roughness"].default_value=rough; I["Metallic"].default_value=metal; I["Alpha"].default_value=alpha; I["Transmission Weight"].default_value=trans; I["Coat Weight"].default_value=coat
    if sss: I["Subsurface Weight"].default_value=sss; I["Subsurface Scale"].default_value=.01; I["Subsurface Radius"].default_value=(1,.3,.15)
    if emit: I["Emission Color"].default_value=(*emit[:3],1); I["Emission Strength"].default_value=emit[3]
    return m
def tubes(name,paths,m,res=5):
    """paths: lista de (puntos, radios)."""
    c=bpy.data.curves.new(name,"CURVE"); c.dimensions="3D"; c.bevel_depth=1; c.bevel_resolution=res; c.use_fill_caps=True
    for p,r in paths:
        p=np.asarray(p); r=np.broadcast_to(r,len(p)); s=c.splines.new("POLY"); s.points.add(len(p)-1); s.points.foreach_set("co",np.c_[p,np.ones(len(p))].ravel()); s.points.foreach_set("radius",np.array(r,float)); s.use_smooth=True
    o=bpy.data.objects.new(name,c); bpy.context.collection.objects.link(o); c.materials.append(m); return o
def fang(a,d,l,r,bend=(0,0,0),n=9):
    t=np.linspace(0,1,n)[:,None]; d=np.asarray(d,float); d=d/np.linalg.norm(d); return np.asarray(a)+d*l*t+np.asarray(bend)*t*t, r*(1-t[:,0])**.75+.0002
def drip(a,l,r,n=16):
    """Baba o hilo que cuelga, con una gota al final."""
    t=np.linspace(0,1,n); p=np.asarray(a)+np.c_[.004*np.sin(t*4+R.random()*6),.004*np.cos(t*3),-l*t]; q=r*(.35+.9*(1-t)**3)+r*1.5*np.exp(-((t-.95)/.045)**2); return p,q
def strand(a,b,sag,r,n=14):
    t=np.linspace(0,1,n); p=np.asarray(a)*(1-t)[:,None]+np.asarray(b)*t[:,None]; p[:,2]-=sag*4*t*(1-t); return p,r*(.45+1.4*(2*t-1)**4)
def ball(name,c,r,m,squash=(1,1,1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48,ring_count=32,radius=r,location=c); o=bpy.context.object; o.name=name; o.scale=squash; bpy.ops.object.shade_smooth(); o.data.materials.append(m); return o
def eyeball(c,look,r,iris=(.35,.22,.08),pupil=.32,size=.5,slit=False,emit=0,sclera=(.62,.52,.40),dark=False):
    """Ojo con esclerótica venosa, iris y pupila. look: hacia dónde mira."""
    m=bpy.data.materials.new("Ojo"); m.use_nodes=True; t=m.node_tree; b=next(n for n in t.nodes if n.type=="BSDF_PRINCIPLED"); n=t.nodes.new; L=t.links.new
    g=n("ShaderNodeTexCoord"); s=n("ShaderNodeSeparateXYZ"); L(g.outputs["Object"],s.inputs[0])
    if slit: h=n("ShaderNodeCombineXYZ"); w=n("ShaderNodeMath"); w.operation="MULTIPLY"; w.inputs[1].default_value=.30; L(s.outputs[0],w.inputs[0]); L(w.outputs[0],h.inputs[0]); w2=n("ShaderNodeMath"); w2.operation="MULTIPLY"; w2.inputs[1].default_value=1.7; L(s.outputs[1],w2.inputs[0]); L(w2.outputs[0],h.inputs[1])
    d=n("ShaderNodeCombineXYZ"); L(s.outputs[0],d.inputs[0]); L(s.outputs[1],d.inputs[1]); q=n("ShaderNodeVectorMath"); q.operation="LENGTH"; L(d.outputs[0],q.inputs[0])
    dn=n("ShaderNodeMath"); dn.operation="DIVIDE"; dn.inputs[1].default_value=r; L(q.outputs["Value"],dn.inputs[0])
    ra=n("ShaderNodeValToRGB"); e=ra.color_ramp.elements; e[0].position=0; e[0].color=(*[x*1.3 for x in iris],1); e[1].position=1; e[1].color=(sclera[0]*.5,sclera[1]*.12,sclera[2]*.1,1)
    for p,c2 in((size*.55,iris),(size*.93,[x*.35 for x in iris]),(size,(.012,.008,.006)),(size*1.09,sclera),(.8,(sclera[0],sclera[1]*.62,sclera[2]*.55))): x=e.new(p); x.color=(*c2,1)
    L(dn.outputs[0],ra.inputs[0]); no=n("ShaderNodeTexNoise"); no.inputs["Scale"].default_value=2.2/r; no.inputs["Detail"].default_value=8; no.inputs["Distortion"].default_value=2.5; L(g.outputs["Object"],no.inputs["Vector"])
    rv=n("ShaderNodeValToRGB"); rv.color_ramp.elements[0].position=.485; rv.color_ramp.elements[0].color=(0,0,0,1); rv.color_ramp.elements[1].position=.515; rv.color_ramp.elements[1].color=(0,0,0,1); x=rv.color_ramp.elements.new(.5); x.color=(1,1,1,1); L(no.outputs[0],rv.inputs[0])
    far=n("ShaderNodeMapRange"); far.inputs[1].default_value=size*1.1; far.inputs[2].default_value=.85; L(dn.outputs[0],far.inputs[0]); mu=n("ShaderNodeMath"); mu.operation="MULTIPLY"; L(rv.outputs[0],mu.inputs[0]); L(far.outputs[0],mu.inputs[1])
    mx=n("ShaderNodeMix"); mx.data_type="RGBA"; L(mu.outputs[0],mx.inputs[0]); L(ra.outputs[0],mx.inputs[6]); mx.inputs[7].default_value=(.28,.012,.01,1)
    pl=n("ShaderNodeVectorMath"); pl.operation="LENGTH"; L((h if slit else d).outputs[0],pl.inputs[0]); lt=n("ShaderNodeMapRange"); lt.inputs[1].default_value=pupil*size*r*.92; lt.inputs[2].default_value=pupil*size*r*1.08; L(pl.outputs["Value"],lt.inputs[0])
    if slit: L(w2.outputs[0],h.inputs[1])
    f=n("ShaderNodeMix"); f.data_type="RGBA"; L(lt.outputs[0],f.inputs[0]); f.inputs[6].default_value=(.002,.002,.002,1); gr=n("ShaderNodeTexNoise"); gr.inputs["Scale"].default_value=1.2/r; gr.inputs["Detail"].default_value=9; gr.inputs["Distortion"].default_value=1.5; L(g.outputs["Object"],gr.inputs["Vector"]); gm=n("ShaderNodeMapRange"); gm.inputs[1].default_value=.35; gm.inputs[2].default_value=.68; gm.inputs[3].default_value=.25; gm.inputs[4].default_value=1.1; L(gr.outputs[0],gm.inputs[0]); gx=n("ShaderNodeMix"); gx.data_type="RGBA"; gx.blend_type="MULTIPLY"; gx.inputs[0].default_value=1; L(mx.outputs[2],gx.inputs[6]); L(gm.outputs[0],gx.inputs[7]); L(gx.outputs[2],f.inputs[7]); L(f.outputs[2],b.inputs["Base Color"])
    b.inputs["Roughness"].default_value=.06; b.inputs["Coat Weight"].default_value=1; b.inputs["Coat Roughness"].default_value=.02; b.inputs["Subsurface Weight"].default_value=.1; b.inputs["Subsurface Scale"].default_value=.004
    if emit: L(f.outputs[2],b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value=emit
    o=ball("Ojo",c,r,m); o.rotation_euler=Vector(look).to_track_quat("Z","Y").to_euler(); return o
def horror(o,sat=.8,val=.8,veins=.5,vscale=22,vcol=(.05,.012,.03),blood=.0,bscale=5,wet=.5,sss=.12,bump=.4,grain=140,ao=1.,spots=(),concrete=None,keep=(),drips=()):
    """Sobre el material del juego: venas, suciedad en los pliegues, sangre, humedad y piel translúcida. spots: (centro, radio, color, fuerza)."""
    m=game(o); t=m.node_tree; b=next(n for n in t.nodes if n.type=="BSDF_PRINCIPLED"); n=t.nodes.new; L=t.links.new
    def feed(i): s=b.inputs[i]; return s.links[0].from_socket if s.links else None
    def mix(a,c,f,mode="MIX"):
        x=n("ShaderNodeMix"); x.data_type="RGBA"; x.blend_type=mode
        for s,z in((0,f),(6,a),(7,c)):
            if hasattr(z,"links") or hasattr(z,"is_output"): L(z,x.inputs[s])
            else: x.inputs[s].default_value=z
        return x.outputs[2]
    def math_(op,a,c=None):
        x=n("ShaderNodeMath"); x.operation=op
        for s,z in((0,a),(1,c)):
            if z is None: continue
            if hasattr(z,"is_output"): L(z,x.inputs[s])
            else: x.inputs[s].default_value=z
        return x.outputs[0]
    def rng(a,lo,hi,to0=0.,to1=1.):
        x=n("ShaderNodeMapRange"); x.interpolation_type="SMOOTHSTEP"; L(a,x.inputs[0]); x.inputs[1].default_value=lo; x.inputs[2].default_value=hi; x.inputs[3].default_value=to0; x.inputs[4].default_value=to1; return x.outputs[0]
    def noise(sc,det=6,dist=0): x=n("ShaderNodeTexNoise"); x.inputs["Scale"].default_value=sc; x.inputs["Detail"].default_value=det; x.inputs["Distortion"].default_value=dist; L(g.outputs["Object"],x.inputs["Vector"]); return x
    g=n("ShaderNodeTexCoord"); c=feed("Base Color")
    if c is None: k=n("ShaderNodeRGB"); k.outputs[0].default_value=b.inputs["Base Color"].default_value; c=k.outputs[0]
    c0=c; h=n("ShaderNodeHueSaturation"); h.inputs["Saturation"].default_value=sat; h.inputs["Value"].default_value=val; L(c,h.inputs["Color"]); c=h.outputs[0]
    big=noise(3.3,8); c=mix(c,(.35,.33,.30,1),rng(big.outputs[0],.5,.7,0,.45),"MULTIPLY")
    height=math_("MULTIPLY",noise(grain,5).outputs[0],.25)
    if veins:
        w=n("ShaderNodeVectorMath"); w.operation="ADD"; no=noise(7,4); sc=n("ShaderNodeVectorMath"); sc.operation="SCALE"; sc.inputs[3].default_value=.16; L(no.outputs[1],sc.inputs[0]); L(g.outputs["Object"],w.inputs[0]); L(sc.outputs[0],w.inputs[1])
        v=n("ShaderNodeTexVoronoi"); v.feature="DISTANCE_TO_EDGE"; v.inputs["Scale"].default_value=vscale; L(w.outputs[0],v.inputs["Vector"]); line=rng(v.outputs[0],.0,.055,1,0); line=math_("MULTIPLY",line,rng(noise(4.5,3).outputs[0],.42,.62)); c=mix(c,(*vcol,1),math_("MULTIPLY",line,veins)); height=math_("ADD",height,math_("MULTIPLY",line,.8))
    rough=feed("Roughness")
    if rough is None: k=n("ShaderNodeValue"); k.outputs[0].default_value=b.inputs["Roughness"].default_value; rough=k.outputs[0]
    pos=g.outputs["Object"]
    def near(center,rad):
        d=n("ShaderNodeVectorMath"); d.operation="DISTANCE"; L(pos,d.inputs[0]); d.inputs[1].default_value=center; e=math_("ADD",d.outputs["Value"],math_("MULTIPLY",math_("SUBTRACT",noise(26,6).outputs[0],.5),rad*1.1)); return rng(e,rad*.45,rad,1,0)
    for ce,ra,co,st in spots: f=math_("MULTIPLY",near(ce,ra),st); c=mix(c,(*co,1),f); rough=math_("SUBTRACT",rough,math_("MULTIPLY",f,.35))
    for (x_,y_),rad,top_,low_,co,st in drips:                                # chorretones: hilos verticales que se cortan a distinta altura
        sv=n("ShaderNodeVectorMath"); sv.operation="MULTIPLY"; L(pos,sv.inputs[0]); sv.inputs[1].default_value=(1,1,.05); q=n("ShaderNodeTexNoise"); q.inputs["Scale"].default_value=48; q.inputs["Detail"].default_value=2; L(sv.outputs[0],q.inputs["Vector"])
        z_=n("ShaderNodeSeparateXYZ"); L(pos,z_.inputs[0]); lim=math_("ADD",z_.outputs[2],math_("MULTIPLY",math_("SUBTRACT",q.outputs[0],.5),-(top_-low_)*2.6)); f=math_("MULTIPLY",rng(lim,low_,low_+.05),rng(z_.outputs[2],top_,top_+.04,1,0))
        fl=n("ShaderNodeVectorMath"); fl.operation="MULTIPLY"; L(pos,fl.inputs[0]); fl.inputs[1].default_value=(1,1,0); d=n("ShaderNodeVectorMath"); d.operation="DISTANCE"; L(fl.outputs[0],d.inputs[0]); d.inputs[1].default_value=(x_,y_,0)
        f=math_("MULTIPLY",math_("MULTIPLY",f,rng(q.outputs[0],.47,.53)),math_("MULTIPLY",rng(d.outputs["Value"],rad*.6,rad,1,0),st)); c=mix(c,(*co,1),f); rough=math_("SUBTRACT",rough,math_("MULTIPLY",f,.35)); height=math_("ADD",height,math_("MULTIPLY",f,.3))
    if blood:
        f=rng(noise(bscale,9,.6).outputs[0],.70-blood*.25,.74-blood*.22); c=mix(c,(.06,.003,.002,1),math_("MULTIPLY",f,.92)); rough=math_("SUBTRACT",rough,math_("MULTIPLY",f,.4)); height=math_("ADD",height,math_("MULTIPLY",f,.25))
    if concrete:                                                             # (función de máscara en nodos: eje, desde, hasta)
        f=None
        for ax,lo,hi in concrete: sp=n("ShaderNodeSeparateXYZ"); L(pos,sp.inputs[0]); e=math_("ADD",sp.outputs[ax],math_("MULTIPLY",math_("SUBTRACT",noise(9,8).outputs[0],.5),.22)); q=rng(e,min(lo,hi),max(lo,hi),*((1,0) if lo<hi else (0,1))); f=q if f is None else math_("MAXIMUM",f,q)
        w=n("ShaderNodeVectorMath"); w.operation="ADD"; no=noise(9,6); sc=n("ShaderNodeVectorMath"); sc.operation="SCALE"; sc.inputs[3].default_value=.10; L(no.outputs[1],sc.inputs[0]); L(pos,w.inputs[0]); L(sc.outputs[0],w.inputs[1]); v=n("ShaderNodeTexVoronoi"); v.feature="DISTANCE_TO_EDGE"; v.inputs["Scale"].default_value=6.5; L(w.outputs[0],v.inputs["Vector"]); crack=rng(v.outputs[0],.0,.035,1,0)
        gray=mix((.17,.168,.158,1),(.065,.064,.06,1),rng(noise(14,10).outputs[0],.35,.7)); gray=mix(gray,(.17,.08,.035,1),rng(noise(2.6,8,1).outputs[0],.56,.70,0,.8)); gray=mix(gray,(.006,.005,.005,1),crack); c=mix(c,gray,f); rough=mix(rough,(.88,.88,.88,1),f)
        edge=math_("MULTIPLY",math_("MULTIPLY",f,math_("SUBTRACT",1.,f)),4.); c=mix(c,(.10,.006,.004,1),math_("MULTIPLY",edge,.85)); height=math_("SUBTRACT",math_("ADD",height,math_("MULTIPLY",f,math_("MULTIPLY",noise(60,10).outputs[0],1.6))),math_("MULTIPLY",math_("MULTIPLY",crack,f),2.5))
    a=n("ShaderNodeAmbientOcclusion"); a.inputs["Distance"].default_value=.035; a.samples=8; c=mix(c,mix((.10,.045,.04,1),(1,1,1,1),rng(a.outputs["AO"],.25,.95)),ao,"MULTIPLY")
    for ce,ra in keep:                                                       # zonas que conservan el color del juego
        d=n("ShaderNodeVectorMath"); d.operation="DISTANCE"; L(pos,d.inputs[0]); d.inputs[1].default_value=ce; c=mix(c,c0,rng(d.outputs["Value"],ra*.75,ra,1,0))
    L(c,b.inputs["Base Color"]); L(rough,b.inputs["Roughness"]) ; bu=n("ShaderNodeBump"); bu.inputs["Strength"].default_value=bump; bu.inputs["Distance"].default_value=.003; L(height,bu.inputs["Height"]); nm=feed("Normal")
    if nm: L(nm,bu.inputs["Normal"])
    L(bu.outputs[0],b.inputs["Normal"]); b.inputs["Coat Weight"].default_value=wet; b.inputs["Coat Roughness"].default_value=.16; L(bu.outputs[0],b.inputs["Coat Normal"])
    if sss: b.inputs["Subsurface Weight"].default_value=sss; b.inputs["Subsurface Scale"].default_value=.012; b.inputs["Subsurface Radius"].default_value=(1,.25,.12)
    return m
def stretch_comps(o,k,base,rk=1.):
    """Alarga cada pieza suelta (dientes, uñas) desde su base; base(v) devuelve la medida cuyo máximo es la raíz."""
    v=V(o); L=comps(o)
    for i in np.unique(L):
        j=L==i; q=v[j]; h=base(q); root=q[h>=h.max()-.15*np.ptp(h)-1e-6].mean(0); tip=q[h.argmin()]; d=tip-root; l=np.linalg.norm(d)
        if l<1e-5: continue
        d/=l; a=(q-root)@d; q=root+d*a[:,None]*k+(q-root-d*a[:,None])*rk; v[j]=q
    setV(o,v)
def room(floor=0.,back=-1.7,wall=True):
    """Suelo de baldosas y pared del laboratorio, a oscuras."""
    def plane(name,at,size,rot,tex,sc,dark):
        bpy.ops.mesh.primitive_plane_add(size=size,location=at,rotation=rot); o=bpy.context.object; m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; b=next(n for n in t.nodes if n.type=="BSDF_PRINCIPLED"); T="Assets/_Project/Art/Textures/Lab/"
        u=t.nodes.new("ShaderNodeTexCoord"); s=t.nodes.new("ShaderNodeMapping"); s.inputs["Scale"].default_value=(sc,sc,1); t.links.new(u.outputs["UV"],s.inputs[0])
        if os.path.exists(P+T+tex+"_color.png"):
            c=t.nodes.new("ShaderNodeTexImage"); c.image=img(T+tex+"_color.png"); t.links.new(s.outputs[0],c.inputs[0]); x=t.nodes.new("ShaderNodeMix"); x.data_type="RGBA"; x.blend_type="MULTIPLY"; x.inputs[0].default_value=1; x.inputs[7].default_value=(*dark,1); t.links.new(c.outputs[0],x.inputs[6]); t.links.new(x.outputs[2],b.inputs["Base Color"])
            k=t.nodes.new("ShaderNodeTexImage"); k.image=img(T+tex+"_normal.png",True); t.links.new(s.outputs[0],k.inputs[0]); q=t.nodes.new("ShaderNodeNormalMap"); t.links.new(k.outputs[0],q.inputs[1]); t.links.new(q.outputs[0],b.inputs["Normal"])
        else: b.inputs["Base Color"].default_value=(*[z*.2 for z in dark],1)
        b.inputs["Roughness"].default_value=.42; o.data.materials.append(m); return o
    plane("suelo",(0,0,floor),14,(0,0,0),"floor_tile",6,(.42,.42,.44))
    if wall: plane("pared",(0,back,3),14,(math.radians(-90),0,0),"concrete_wall",5,(.36,.40,.40))
def mood(c,front,h=1.,k=1.):
    """Linterna de frente algo baja, contraluz rojo de emergencia y un filo frío."""
    f=np.asarray(front,float); s=np.array([f[1],-f[0],0]); c=np.asarray(c,float); world((.03,.045,.06),.25)
    light("SPOT",c+f*2.9*h+s*.75*h+np.array([0,0,.15*h]),c,470*k*h*h,(1,.93,.82),.05,48)
    light("AREA",c-f*1.3*h-s*1.3*h+np.array([0,0,1.1*h]),c,150*k*h*h,(1,.06,.03),.7*h)
    light("AREA",c-f*1.1*h+s*1.5*h+np.array([0,0,.9*h]),c,75*k*h*h,(.45,.7,1),.6*h)
