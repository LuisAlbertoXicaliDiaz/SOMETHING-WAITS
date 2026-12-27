"""Casete de las salas (código en la etiqueta). Saca la cara y, con los carretes girando, una tira de 24 fotogramas en bucle.
Uso: blender -b --factory-startup -P cinta.py   y después: python -I cinta_tira.py"""
import bpy, math, os
from mathutils import Vector
H=os.path.dirname(os.path.abspath(__file__))+"/salida"; os.makedirs(H,exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene
def mat(n,c,r,noise=0,bump=0,metal=0,scale=60):
    m=bpy.data.materials.new(n); m.use_nodes=True; t=m.node_tree; b=next(x for x in t.nodes if x.type=="BSDF_PRINCIPLED"); b.inputs["Roughness"].default_value=r; b.inputs["Metallic"].default_value=metal; b.inputs["Base Color"].default_value=(*c,1)
    co=t.nodes.new("ShaderNodeTexCoord"); no=t.nodes.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value=scale; no.inputs["Detail"].default_value=9; t.links.new(co.outputs["Object"],no.inputs["Vector"])
    if noise:
        ra=t.nodes.new("ShaderNodeValToRGB"); ra.color_ramp.elements[0].position=.32; ra.color_ramp.elements[1].position=.72; ra.color_ramp.elements[0].color=(*[v*(1-noise) for v in c],1); ra.color_ramp.elements[1].color=(*c,1); t.links.new(no.outputs["Fac"],ra.inputs["Fac"]); t.links.new(ra.outputs["Color"],b.inputs["Base Color"])
        mr=t.nodes.new("ShaderNodeMapRange"); mr.inputs["To Min"].default_value=max(.05,r-.18); mr.inputs["To Max"].default_value=min(1,r+.15); t.links.new(no.outputs["Fac"],mr.inputs["Value"]); t.links.new(mr.outputs["Result"],b.inputs["Roughness"])
    if bump: bu=t.nodes.new("ShaderNodeBump"); bu.inputs["Strength"].default_value=bump; bu.inputs["Distance"].default_value=.02; t.links.new(no.outputs["Fac"],bu.inputs["Height"]); t.links.new(bu.outputs["Normal"],b.inputs["Normal"])
    return m
black=mat("plastico",(.018,.018,.020),.42,.35,.25,scale=30); dark=mat("hueco",(.006,.006,.007),.6); paper=mat("papel",(.62,.56,.43),.85,.30,.25,scale=3.2); tape=mat("banda",(.030,.018,.014),.22,.2); white=mat("carrete",(.55,.53,.48),.5,.2); red=mat("franja",(.42,.05,.035),.8,.3,scale=5)
def box(n,x0,x1,y0,y1,z0,z1,m,b=.0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=((x0+x1)/2,(y0+y1)/2,(z0+z1)/2)); o=bpy.context.object; o.name=n; o.scale=(x1-x0,y1-y0,z1-z0); bpy.ops.object.transform_apply(scale=True); o.data.materials.append(m)
    if b: q=o.modifiers.new("b","BEVEL"); q.width=b; q.segments=3
    return o
def cyl(n,x,y,z0,z1,r,m,v=64):
    bpy.ops.mesh.primitive_cylinder_add(radius=r,depth=z1-z0,vertices=v,location=(x,y,(z0+z1)/2)); o=bpy.context.object; o.name=n; o.data.materials.append(m); return o
# unidades: centímetros. Cara hacia +Z, canto con etiqueta hacia -Y.
body=box("cuerpo",-9.35,9.35,-5.15,5.15,0,2.5,black,.16)
cut=box("v",-6.6,6.6,-4.3,-1.35,1.7,3,dark,.1); m=body.modifiers.new("v","BOOLEAN"); m.object=cut; cut.hide_render=True; cut.hide_set(True)
box("fondo",-6.6,6.6,-4.3,-1.35,1.62,1.72,dark)
hubs=[]
for s,r in((-1,2.9),(1,1.9)):
    x=s*4.6; y=-2.8; c=cyl("rollo",x,y,1.7,2.05,r,tape,96); mm=c.modifiers.new("c","BOOLEAN"); mm.operation="INTERSECT"; k=box("k",-6.55,6.55,-4.25,-1.4,1.6,2.4,dark); k.hide_render=True; mm.object=k
    cyl("carrete",x,y,1.7,2.12,1.25,white); cyl("ojo",x,y,1.9,2.16,.82,dark)
    hub=bpy.data.objects.new("eje",None); S.collection.objects.link(hub); hub.location=(x,y,0); hubs.append((s,hub))
    for a in range(6): h=cyl("agujero",x+math.cos((a+.5)*math.pi/3+.3*s)*1.04,y+math.sin((a+.5)*math.pi/3+.3*s)*1.04,2.0,2.126,.085,dark,20); h.parent=hub; h.location=(h.location.x-x,h.location.y-y,h.location.z)
    for a in range(6): t=box("d",-.17,.17,-.09,.09,-.08,.08,white); t.rotation_euler[2]=a*math.pi/3+.3*s; t.location=(math.cos(a*math.pi/3+.3*s)*.70,math.sin(a*math.pi/3+.3*s)*.70,2.12); t.parent=hub
for i in range(9): box("n",-9.0+i*.0,-7.4,-4.4+i*.36,-4.28+i*.36,2.49,2.56,black,.03); box("n",7.4,9.0,-4.4+i*.36,-4.28+i*.36,2.49,2.56,black,.03)
box("etiqueta",-8.75,8.75,-.75,4.75,2.5,2.515,paper,.004); box("franja",-8.75,8.75,4.12,4.75,2.513,2.519,red)
for x in(-8.9,8.9):
    for y in(-4.8,4.9): cyl("tornillo",x,y,2.47,2.53,.14,dark,20)
box("canto",-8.6,8.6,-5.165,-5.14,.38,2.12,paper,.004); box("franja2",-8.6,-7.9,-5.17,-5.15,.38,2.12,red)
w=bpy.data.worlds.new("w"); S.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.10,.13,.16,1); w.node_tree.nodes["Background"].inputs[1].default_value=.35
def lamp(p,e,c,s,to=(0,0,1)):
    d=bpy.data.lights.new("l","AREA"); d.energy=e; d.color=c; d.size=s; o=bpy.data.objects.new("l",d); S.collection.objects.link(o); o.location=p; o.rotation_euler=(Vector(to)-Vector(p)).to_track_quat('-Z','Y').to_euler(); return o
S.render.engine="CYCLES"; S.cycles.device="CPU"; S.cycles.samples=40; S.cycles.use_denoising=True; S.render.film_transparent=True; S.view_settings.view_transform="AgX"; S.render.threads_mode="FIXED"; S.render.threads=6
cam=bpy.data.objects.new("c",bpy.data.cameras.new("c")); S.collection.objects.link(cam); S.camera=cam; cam.data.type="ORTHO"
def shot(name,at,to,width,rx,ry,lights):
    for o in [o for o in S.objects if o.type=="LIGHT"]: bpy.data.objects.remove(o)
    for l in lights: lamp(*l)
    cam.location=at; cam.rotation_euler=(Vector(to)-Vector(at)).to_track_quat('-Z','Y').to_euler(); cam.data.ortho_scale=width; S.render.resolution_x=rx; S.render.resolution_y=ry; S.render.filepath=H+"/"+name; bpy.ops.render.render(write_still=True)
shot("cinta_cara.png",(0,0,40),(0,0,0),19.4,1400,790,[((13,12,15),5200,(1,.66,.34),5),((-16,-4,12),900,(.45,.62,.9),9)])
# Animación: un sexto de vuelta en 24 fotogramas (los seis dientes la cierran sin salto); el carrete pequeño, más deprisa: dos sextos.
N=24; S.frame_start=1; S.frame_end=N
for s,h in hubs:
    for f in range(1,N+2): h.rotation_euler[2]=-(f-1)/N*math.pi/3*(1 if s<0 else 2); h.keyframe_insert("rotation_euler",index=2,frame=f)
S.render.use_border=True; S.render.use_crop_to_border=True
S.render.border_min_x=222/1400; S.render.border_max_x=1178/1400; S.render.border_min_y=1-708/790; S.render.border_max_y=1-490/790
S.render.use_overwrite=False # sigue donde se quedó
S.render.filepath=H+"/giro_"; bpy.ops.render.render(animation=True)
bpy.ops.wm.save_as_mainfile(filepath=H+"/../cinta.blend")
