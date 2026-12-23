import bpy,struct,sys,os,math,numpy as np
from mathutils import Vector,Matrix
HERE=os.path.dirname(os.path.abspath(__file__)).replace("\\","/")+"/"; P=os.path.abspath(HERE+"../../..").replace("\\","/")+"/"; D=HERE+"posturas/"; OUT=P+"BuildLogs/Criaturas/"; os.makedirs(OUT,exist_ok=True)
JUEGO=False   # True: para el juego (lo pone juego.py); False: láminas
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.engine="CYCLES"; sc.cycles.samples=96; sc.cycles.use_denoising=True
    try:
        pr=bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type="OPTIX"; pr.get_devices()
        for d in pr.devices: d.use=d.type=="OPTIX"
        if any(d.use for d in pr.devices): sc.cycles.device="GPU"
    except Exception as e: print("sin GPU",e)
    sc.view_settings.view_transform="AgX"; sc.view_settings.look="AgX - Medium High Contrast"; return sc
def conv(v): return np.stack([v[:,0],v[:,2],v[:,1]],1)       # Unity (x, y arriba, z frente) -> Blender (x, y frente, z arriba)
def load(name):
    b=open(D+name+".bin","rb").read(); o=0
    def rd(f):
        nonlocal o; r=struct.unpack_from("<"+f,b,o); o+=struct.calcsize("<"+f); return r
    def arr(t,n,w):
        nonlocal o; a=np.frombuffer(b,t,n*w,o).reshape(-1,w); o+=a.nbytes; return a
    lines=[l.split("|") for l in open(D+name+".txt",encoding="utf8").read().splitlines()]; k=0; parts={}
    for _ in range(rd("i")[0]):
        n,hu,hc=rd("i??"); v=conv(arr("<f4",n,3)); uv=arr("<f4",n,2) if hu else None; c=arr("<f4",n,4) if hc else None; k+=1
        for _ in range(rd("i")[0]):
            t=arr("<i4",rd("i")[0]//3,3) if False else None
            m=struct.unpack_from("<i",b,o)[0]; o+=4; t=np.frombuffer(b,"<i4",m,o).reshape(-1,3); o+=t.nbytes; l=lines[k]; k+=1
            if not len(t): continue
            ids,inv=np.unique(t,return_inverse=True); f=inv.reshape(-1,3)[:,[0,2,1]]
            me=bpy.data.meshes.new(l[1]); me.from_pydata(v[ids].tolist(),[],f.tolist())
            if uv is not None:
                ul=me.uv_layers.new(name="UVMap"); li=np.empty(len(me.loops),np.int32); me.loops.foreach_get("vertex_index",li); ul.data.foreach_set("uv",uv[ids][li].ravel())
            me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool)); ob=bpy.data.objects.new(l[1],me); bpy.context.collection.objects.link(ob); ob["info"]=l; at=me.attributes.new("ids","INT","POINT"); at.data.foreach_set("value",ids.astype(np.int32)); parts[l[1]]=ob
    if HUESOS is not None: me=bpy.data.meshes.new('huesos'); me.from_pydata(HUESOS.tolist(),[],[]); o_=bpy.data.objects.new('huesos',me); bpy.context.collection.objects.link(o_); parts['__huesos']=o_   # las articulaciones se deforman con el cuerpo
    return parts
HUESOS=None
def img(path,data=False):
    i=bpy.data.images.load(P+path,check_existing=True)
    if data: i.colorspace_settings.name="Non-Color"
    return i
def tint(*c): return tuple(((x/12.92) if x<=.04045 else ((x+.055)/1.055)**2.4) for x in c)
def game(ob):
    """Material como en el juego: su textura, su color y su brillo."""
    l=ob["info"]; m=bpy.data.materials.new(l[1]); m.use_nodes=True; t=m.node_tree; b=next(n for n in t.nodes if n.type=="BSDF_PRINCIPLED"); f=[float(x) for x in l[6:19]]
    s=t.nodes.new("ShaderNodeMapping"); u=t.nodes.new("ShaderNodeTexCoord"); s.inputs["Scale"].default_value=(f[11],f[12],1); t.links.new(u.outputs["UV"],s.inputs["Vector"])
    col=(*tint(*f[:3]),1); b.inputs["Base Color"].default_value=col; b.inputs["Roughness"].default_value=1-f[7]; b.inputs["Metallic"].default_value=f[8]; b.inputs["Alpha"].default_value=f[3]
    if any(f[4:7]): b.inputs["Emission Color"].default_value=(*f[4:7],1); b.inputs["Emission Strength"].default_value=1
    def tex(p,d=False): n=t.nodes.new("ShaderNodeTexImage"); n.image=img(p,d); t.links.new(s.outputs["Vector"],n.inputs["Vector"]); return n
    if l[3]:
        c=tex(l[3]); x=t.nodes.new("ShaderNodeMix"); x.data_type="RGBA"; x.blend_type="MULTIPLY"; x.inputs[0].default_value=1; t.links.new(c.outputs[0],x.inputs[6]); x.inputs[7].default_value=col; t.links.new(x.outputs[2],b.inputs["Base Color"]); b["base"]=1
        x.name="COLOR"
    if l[5]:
        c=tex(l[5],True); r=t.nodes.new("ShaderNodeMath"); r.operation="MULTIPLY_ADD"; r.inputs[1].default_value=-f[7]; r.inputs[2].default_value=1; t.links.new(c.outputs[1],r.inputs[0]); t.links.new(r.outputs[0],b.inputs["Roughness"])
    if l[4]:
        c=tex(l[4],True); n=t.nodes.new("ShaderNodeNormalMap"); n.name="NORMAL"; t.links.new(c.outputs[0],n.inputs["Color"]); t.links.new(n.outputs[0],b.inputs["Normal"])
    ob.data.materials.clear(); ob.data.materials.append(m); return m
def lookat(o,at): o.rotation_euler=(Vector(at)-o.location).to_track_quat("-Z","Y").to_euler()
def light(kind,at,to,power,color=(1,1,1),size=.5,spot=None):
    l=bpy.data.lights.new("l",kind); l.energy=power; l.color=color
    if kind=="AREA": l.size=size
    if kind=="SPOT": l.spot_size=math.radians(spot); l.spot_blend=.5; l.shadow_soft_size=size
    o=bpy.data.objects.new("l",l); bpy.context.collection.objects.link(o); o.location=at; lookat(o,at=to); return o
def camera(at,to,lens=50,f=None):
    c=bpy.data.cameras.new("c"); c.lens=lens; c.clip_start=.02; o=bpy.data.objects.new("c",c); bpy.context.collection.objects.link(o); o.location=at; lookat(o,to); bpy.context.scene.camera=o
    if f: c.dof.use_dof=True; c.dof.focus_distance=(Vector(to)-Vector(at)).length; c.dof.aperture_fstop=f
    return o
def world(c,k):
    w=bpy.data.worlds.new("w"); bpy.context.scene.world=w; w.use_nodes=True; b=next(n for n in w.node_tree.nodes if n.type=="BACKGROUND"); b.inputs[0].default_value=(*c,1); b.inputs[1].default_value=k
def render(path,w,h): sc=bpy.context.scene; sc.render.resolution_x=w; sc.render.resolution_y=h; sc.render.filepath=path; bpy.ops.render.render(write_still=True)
def bounds(parts):
    a=np.concatenate([np.array([v.co[:] for v in o.data.vertices]) for o in parts.values()]); return a.min(0),a.max(0)
