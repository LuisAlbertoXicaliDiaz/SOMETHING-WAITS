"""Iconos de la escopeta y los cartuchos para el inventario: blender -b --python iconos.py -- <carpeta de este archivo>"""
import sys; from mathutils import Quaternion; HERE_ = sys.argv[-1].replace("\\", "/")
exec(compile(open(HERE_ + "/escopeta.py", encoding="utf8").read().split("A_ = sys.argv")[0], "escopeta.py", "exec"))
for name, eye, wide in (("Escopeta", (-1., .22, .30), .56), ("Cartuchos", (-.35, -1., .42), .098)):
    clean(); build(); T = Matrix.Translation
    show(0); away = T((0, 0, -50))
    if name == "Escopeta": SHOW["Cartucho"] = [away]
    else: [SHOW.update({k: away}) for k in ("Cuerpo", "Canones", "Palanca")]; SHOW["Cartucho"] = [T((-.014, 0, 0)) @ Matrix.Rotation(-.16, 4, "Y"), T((.014, -.004, 0)) @ Matrix.Rotation(.20, 4, "Y")]
    made = together(); sc = studio(.5); gpu(sc, 64); sc.render.film_transparent = True
    for o in bpy.data.objects:
        if o.type == "MESH" and not o.name.startswith("V_"): o.hide_render = True
    seen = [o for o in bpy.data.objects if o.type == "MESH" and not o.hide_render and o.matrix_world.translation.z > -20]; pts = np.array([o.matrix_world @ v.co for o in seen for v in o.data.vertices]); mid = Vector((pts.min(0) + pts.max(0)) / 2)
    c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera = c; c.data.type = "ORTHO"; c.location = mid + Vector(eye) * 1.5; r = (mid - c.location).to_track_quat("-Z", "Y")
    if name == "Escopeta": r = r @ Quaternion((0, 0, 1), .62)
    c.rotation_euler = r.to_euler(); inv = r.inverted(); q = np.array([inv @ (Vector(p) - mid) for p in pts]); c.data.ortho_scale = max(np.ptp(q[:, 0]), np.ptp(q[:, 1])) * 1.06; off = r @ Vector(((q[:, 0].min() + q[:, 0].max()) / 2, (q[:, 1].min() + q[:, 1].max()) / 2, 0)); c.location += off
    sc.render.resolution_x = sc.render.resolution_y = 256; sc.view_settings.exposure = 1.; sc.render.filepath = HERE_ + f"/../../../Assets/_Project/Resources/UI/Objetos/{name}.png"; sc.render.image_settings.color_mode = "RGBA"; bpy.ops.render.render(write_still=True); say("icono", name)
