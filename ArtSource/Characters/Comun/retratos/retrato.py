import sys,bpy,math
from mathutils import Vector,Matrix
n,out=sys.argv[-2:]; sc=bpy.context.scene; D=bpy.data.objects
for o in D: o.hide_render = o.name not in ("Body_LOD0","Accent")
me=D["Body_LOD0"].data
for i,m in enumerate(me.materials):                       # los materiales «Cerca» están vacíos en Blender
    if m.name.endswith("Cerca"): me.materials[i]=bpy.data.materials[m.name[:-5]]
A=D["Armature"]; A.data.pose_position="POSE"
def turn(bone,axis,deg):
    bpy.context.view_layer.update(); b=A.pose.bones[bone]; h=b.matrix.translation.copy(); b.matrix=Matrix.Translation(h)@Matrix.Rotation(math.radians(deg),4,axis)@Matrix.Translation(-h)@b.matrix
def d(bone): bpy.context.view_layer.update(); b=A.pose.bones[bone]; return (b.tail-b.head).normalized()
for s in ("Left","Right"):
    v=d(f"SW_{s}UpperArm"); goal=Vector((math.copysign(.20,v.x),0.02,-1)).normalized(); q=v.rotation_difference(goal); turn(f"SW_{s}UpperArm",q.axis,math.degrees(q.angle))
turn("SW_Neck","Z",-5); turn("SW_Head","Z",-9); turn("SW_Head","Y",3 if n in("Medico","Comunicador","Vigia") else -2)
bpy.context.view_layer.update(); eye=A.matrix_world@A.pose.bones["SW_Head"].head
e=D["Body_LOD0"].evaluated_get(bpy.context.evaluated_depsgraph_get()); top=max((e.matrix_world@v.co).z for v in e.data.vertices); eye=Vector((eye.x,eye.y-.06,top-.125))
sc.render.engine="CYCLES"; p=bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type="OPTIX"; p.get_devices()
for x in p.devices: x.use=x.type=="OPTIX"
sc.cycles.device="GPU"; sc.cycles.samples=160; sc.cycles.use_denoising=True; sc.cycles.transparent_max_bounces=24
for m in bpy.data.materials:
    if m.node_tree and "Cabeza" in m.name:
        for b in m.node_tree.nodes:
            if b.type=="BSDF_PRINCIPLED": b.inputs["Subsurface Weight"].default_value=.12; b.inputs["Subsurface Scale"].default_value=.012; b.inputs["Subsurface Radius"].default_value=(1,.35,.2)
w=sc.world or bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; bg=next(x for x in w.node_tree.nodes if x.type=="BACKGROUND")
for l in list(bg.inputs[0].links): w.node_tree.links.remove(l)
bg.inputs[0].default_value=(.42,.5,.6,1); bg.inputs[1].default_value=.35
R=Matrix.Rotation(math.radians(-22),3,"Z")
def light(pos,energy,size,col):
    l=bpy.data.lights.new("k","AREA"); l.energy=energy; l.size=size; l.color=col; o=D.new("k",l); sc.collection.objects.link(o); o.location=eye+R@Vector(pos); o.rotation_euler=(eye-o.location).to_track_quat("-Z","Y").to_euler()
light((-1.0,-1.5,.85),34,.8,(1,.93,.84)); light((1.4,-1.3,.0),11,1.4,(.82,.9,1)); light((1.1,1.3,.8),60,.6,(.62,.85,1)); light((-1.2,1.2,.7),34,.6,(1,.72,.42)); light((0,-1.2,-.9),4,1.0,(1,.9,.8))
c=D.new("cam",bpy.data.cameras.new("cam")); sc.collection.objects.link(c); sc.camera=c; c.data.lens=85; c.data.sensor_width=36
aim=eye+Vector((0,0,-.045)); c.location=aim+R@Vector((0,-1.02,.03)); c.rotation_euler=(aim-c.location).to_track_quat("-Z","Y").to_euler()
c.data.sensor_fit="VERTICAL"; c.data.sensor_height=36
sc.render.resolution_x,sc.render.resolution_y,sc.render.resolution_percentage=512,640,100; sc.render.film_transparent=True; sc.render.image_settings.file_format="PNG"; sc.render.image_settings.color_mode="RGBA"
sc.view_settings.view_transform="AgX"; sc.view_settings.look="AgX - Medium High Contrast"; sc.view_settings.exposure=.35
print("MATS",[m.name for m in D["Body_LOD0"].data.materials]); sc.render.filepath=out+"/r_"+n+".png"; bpy.ops.render.render(write_still=True)
