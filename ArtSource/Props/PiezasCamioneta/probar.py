"""Lo que verá Unity: las mallas y texturas ya horneadas, puestas en la camioneta con el capó abierto.
blender -b --python probar.py -- <carpeta de este archivo>    Sale en BuildLogs/PiezasCamioneta/montado_*.png"""
import bpy,sys,struct,math,numpy as np
from mathutils import Vector,Matrix
H=sys.argv[-1].replace("\\","/"); ROOT=H+"/../../.."; bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
def skin(model,colour):
    m=bpy.data.materials.new(model+colour); m.use_nodes=True; t=m.node_tree; b=next(x for x in t.nodes if x.type=="BSDF_PRINCIPLED"); d=f"{ROOT}/Assets/_Project/Art/Models/{model}/{model}_"
    def tex(n,cs): i=t.nodes.new("ShaderNodeTexImage"); i.image=bpy.data.images.load(d+n+".png"); i.image.colorspace_settings.name=cs; return i
    t.links.new(tex(colour,"sRGB").outputs[0],b.inputs["Base Color"]); k=tex("mask","Non-Color"); s=t.nodes.new("ShaderNodeSeparateColor"); t.links.new(k.outputs[0],s.inputs[0]); t.links.new(s.outputs[0],b.inputs["Metallic"]); v=t.nodes.new("ShaderNodeMath"); v.operation="SUBTRACT"; v.inputs[0].default_value=1; t.links.new(k.outputs[1],v.inputs[1]); t.links.new(v.outputs[0],b.inputs["Roughness"])
    n=t.nodes.new("ShaderNodeNormalMap"); t.links.new(tex("normal","Non-Color").outputs[0],n.inputs["Color"]); t.links.new(n.outputs[0],b.inputs["Normal"]); return m
def load(path,mat):
    out={}
    with open(path,"rb") as f:
        I=lambda: struct.unpack("<i",f.read(4))[0]
        for _ in range(I()):
            name=f.read(I()).decode(); n,t=I(),I(); v=np.frombuffer(f.read(n*12),"<f4").reshape(-1,3)[:,[0,2,1]]; f.read(n*12); uv=np.frombuffer(f.read(n*8),"<f4").reshape(-1,2); tr=np.frombuffer(f.read(t*12),"<i4").reshape(-1,3)[:,[0,2,1]]
            me=bpy.data.meshes.new(name); me.from_pydata(v.tolist(),[],tr.tolist()); u=me.uv_layers.new(); u.data.foreach_set("uv",uv[tr.ravel()].ravel()); me.polygons.foreach_set("use_smooth",np.ones(t,bool)); me.materials.append(mat); out[name]=me; print("[PROBAR]",name,n,"vértices",t,"triángulos",v.min(0).round(3),v.max(0).round(3),flush=True)
    return out
def put(me,at,rot=None): o=bpy.data.objects.new(me.name,me); o.matrix_world=Matrix.Translation(at)@(rot or Matrix()); bpy.context.collection.objects.link(o); return o
T=load(H+"/../Camioneta/salida/Camioneta.bin",skin("Camioneta","verde")); P=load(H+"/salida/PiezasCamioneta.bin",skin("PiezasCamioneta","color"))
put(T["Cuerpo"],(0,0,0)); put(T["Capo"],(0,1.03,1.075),Matrix.Rotation(math.radians(52),4,"X"))
new=[put(P["Bateria"],(-.46,1.32,.735)),put(P["Manguera"],(-.025,2.0,.93)),put(P["Bidon"],(-1.22,1.75,0),Matrix.Rotation(math.radians(70),4,"Z"))]
bpy.ops.mesh.primitive_plane_add(size=30); w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.5,.55,.6,1); w.node_tree.nodes["Background"].inputs[1].default_value=.55
for a,e in(((-2.5,3.6,2.6),120),((1.6,3.8,2.2),70)): d=bpy.data.lights.new("l","AREA"); d.energy=e; d.size=.8; o=bpy.data.objects.new("l",d); o.location=a; o.rotation_euler=(Vector((0,1.6,.8))-Vector(a)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
sc.render.engine="CYCLES"; sc.cycles.samples=40; sc.cycles.use_denoising=True; sc.render.resolution_x,sc.render.resolution_y=1000,700; c=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",c); bpy.context.collection.objects.link(co); sc.camera=co; c.lens=36
for name,a,to,show in(("montado",(-1.35,3.35,1.95),(-.18,1.65,.78),1),("manguera_puesta",(.95,2.95,1.75),(-.02,1.98,.90),1),("manguera_arriba",(-.03,2.35,2.1),(-.03,1.98,.90),1),("sin_montar",(-1.35,3.35,1.95),(-.18,1.65,.78),0)):
    for o in new: o.hide_render=not show
    if sys.argv[sys.argv.index("--")+1:-1] and name not in sys.argv: continue
    co.location=a; co.rotation_euler=(Vector(to)-Vector(a)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=f"{ROOT}/BuildLogs/PiezasCamioneta/{name}.png"; bpy.ops.render.render(write_still=True)
print("[PROBAR] láminas",flush=True)
