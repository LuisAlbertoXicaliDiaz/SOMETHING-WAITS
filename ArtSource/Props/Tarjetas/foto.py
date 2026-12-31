"""La foto de carné de la credencial: el mozo de las cintas con cara de no querer estar ahí, contra la pared de la garita.
blender -b ArtSource/Characters/Personal/PE_Mozo.blend --python foto.py -- <foto_cuidador.png>"""
import bpy, sys, math
from mathutils import Vector, Matrix
out = sys.argv[-1]; ROOT = out.split("ArtSource/")[0]; sc = bpy.context.scene; arm = bpy.data.objects["Armature"]
for o in bpy.data.objects:
    if o.type == "LIGHT": o.hide_render = True
TEX = "Assets/_Project/Art/Characters/Personal/T_Mozo_"                                                     # el modelo se guarda sin texturas: se le ponen las del juego
for o in bpy.data.objects:
    for m in (o.data.materials if o.type == "MESH" else ()):
        b = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None); im = bpy.data.images.load(ROOT + TEX + m.name.split("_")[-1] + ".png"); t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = im
        for l in list(b.inputs["Base Color"].links): m.node_tree.links.remove(l)
        m.node_tree.links.new(t.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .55
        if m.name.endswith(("Pelo", "Cejas")): m.node_tree.links.new(t.outputs[1], b.inputs["Alpha"])
top = max((o.matrix_world @ v.co).z for o in bpy.data.objects if o.name in ("Pelo", "Piel") for v in o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.vertices)
eye = arm.matrix_world @ arm.pose.bones["SW_Head"].head; eye = Vector((eye.x, eye.y - .05, top - .13))
sc.render.engine = "CYCLES"; p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "OPTIX"; p.get_devices()
for x in p.devices: x.use = x.type == "OPTIX"
sc.cycles.device = "GPU"; sc.cycles.samples = 96; sc.cycles.use_denoising = True
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (.5, .55, .6, 1); bg.inputs[1].default_value = .25
wall = bpy.data.materials.new("pared"); wall.use_nodes = True; next(n for n in wall.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (.34, .42, .44, 1)
bpy.ops.mesh.primitive_plane_add(size=6, location=(eye.x, eye.y + .55, eye.z), rotation=(math.pi / 2, 0, 0)); bpy.context.object.data.materials.append(wall)
def lamp(at, e, size): l = bpy.data.lights.new("l", "AREA"); l.energy = e; l.size = size; o = bpy.data.objects.new("l", l); sc.collection.objects.link(o); o.location = eye + Vector(at); o.rotation_euler = (eye - o.location).to_track_quat("-Z", "Y").to_euler()
lamp((.10, -1.0, .22), 16, .16); lamp((-.8, -1.2, .9), 9, .9)                                            # flash de cara, como en cualquier oficina
c = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(c); sc.camera = c; c.data.lens = 70; c.data.sensor_fit = "VERTICAL"; c.data.sensor_height = 36
aim = eye + Vector((0, 0, -.075)); c.location = aim + Vector((.02, -1.02, .02)); c.rotation_euler = (aim - c.location).to_track_quat("-Z", "Y").to_euler()
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 508, 636, 100; sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGB"; sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = .3
sc.render.filepath = out; bpy.ops.render.render(write_still=True)
