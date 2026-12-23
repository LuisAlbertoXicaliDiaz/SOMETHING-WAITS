"""Paso 1. Construye las piezas y guarda el archivo de trabajo.  blender -b --python modelar.py -- <carpeta de este archivo> <salida.blend>"""
import sys; HERE, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; sys.path.insert(0, HERE)
from equipo import *
arm, body = cuerpo.load(HERE); J = cuerpo.retarget(arm, body); skin, eyes, brows = cuerpo.split(body); bpy.data.objects.remove(body)
mid = build_coverall(skin, J)
full, eye = head(skin, eyes, brows, J); t = bvh(full); cap(t); muffs(eye); collar(t); bpy.data.objects.remove(full)
acc = arms(skin, J); boots(J); acc.append(gear(J)); bpy.data.objects.remove(mid); bpy.data.objects.remove(skin)
accent = join(acc); accent.name = accent.data.name = "Accent"; shade(accent)
total = 0
for n, hi, lo, at in PARTS: lo.name = n + '~'
for n, hi, lo, at in PARTS:
    if n in bpy.data.objects: bpy.data.objects[n].name = 'sobra'
    lo.name = n; assert lo.name == n, n
for n, hi, lo, at in PARTS:
    lo["atlas"] = at; hi["de"] = n; total += tris(lo); print(f"  {n:18s} {tris(lo):6d} {tris(hi):8d}")
print("LOD0", total, "banda", tris(accent), "alto", max(verts(p[2])[:, 2].max() for p in PARTS))
for kind in ("hi", "lo"):
    c = bpy.data.collections.new(kind); bpy.context.scene.collection.children.link(c)
    for p in PARTS: o = p[1 if kind == "hi" else 2]; c.objects.link(o); bpy.context.scene.collection.objects.unlink(o)
bpy.ops.wm.save_as_mainfile(filepath=OUT)
