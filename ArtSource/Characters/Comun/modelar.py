"""Construye un personaje.  blender -b --python modelar.py -- <carpeta Comun> <Nombre> <salida.blend>"""
import sys; HERE, NAME, OUT = sys.argv[sys.argv.index("--") + 1:][:3]; sys.path.insert(0, HERE)
from personajes import *
from types import SimpleNamespace
sex = SEX.get(NAME, "H"); canon = None
if sex == "M":                                   # las mujeres usan las mismas alturas de articulación, con hombros más estrechos; el tamaño final se da al terminar
    arm, body = cuerpo.load(HERE); ref = cuerpo.retarget(arm, body); arms_ = {n for n in ref if any(k in n for k in ("Arm", "Hand", "Index", "Fingers", "Thumb"))}
    canon = lambda old: {n: (p - Vector((0.024 * (1 if p.x > 0 else -1), 0, 0)) if n in arms_ else p.copy()) for n, p in ref.items()}
arm, body = cuerpo.load(HERE, sex); J = cuerpo.retarget(arm, body, canon, **BODY[NAME]); skin, eyes, brows = cuerpo.split(body); bpy.data.objects.remove(body)
acc, spare = globals()[NAME.lower()](SimpleNamespace(skin=skin, eyes=eyes, brows=brows, J=J))
for o in spare + [skin]: bpy.data.objects.remove(o)
accent = join(acc); accent.name = accent.data.name = "Accent"; shade(accent); keep = {o for p in PARTS for o in p[1:3]} | {accent, arm}
for o in list(bpy.data.objects):
    if o not in keep: bpy.data.objects.remove(o)
k = HEIGHT[NAME]
if k != 1:                                       # tamaño final, con el tobillo siempre a 0,10 m
    fz = lambda z: np.where(z < 0.10 * k, z / k, z + 0.10 * (1 - k))
    for o in keep - {arm}: P = verts(o) * k; P[:, 2] = fz(P[:, 2]); set_verts(o, P)
    only(arm); bpy.ops.object.mode_set(mode="EDIT")
    for b in arm.data.edit_bones: b.use_connect = False
    for b in arm.data.edit_bones: r = b.roll; h, t = b.head * k, b.tail * k; h.z, t.z = float(fz(h.z)), float(fz(t.z)); b.head, b.tail = h, t; b.roll = r
    bpy.ops.object.mode_set(mode="OBJECT")
total = 0
for n, hi, lo, at in PARTS: hi.name = n + "~h"; lo.name = n + "~"
for n, hi, lo, at in PARTS:
    lo.name = n; assert lo.name == n, n
    lo["atlas"] = at; hi["de"] = n; total += tris(lo); print(f"  {n:18s} {tris(lo):6d} {tris(hi):8d}")
B = arm.data.bones; print("LOD0", NAME, total, "alto %.3f" % max(verts(p[2])[:, 2].max() for p in PARTS), "brazo %.1f cm" % (100 * sum((B[a].head_local - B[c].head_local).length for a, c in (("SW_LeftUpperArm", "SW_LeftLowerArm"), ("SW_LeftLowerArm", "SW_LeftHand")))), "tobillo %.3f" % B["SW_LeftFoot"].head_local.z)
for kind in ("hi", "lo"):
    c = bpy.data.collections.new(kind); bpy.context.scene.collection.children.link(c)
    for p in PARTS:
        o = p[1 if kind == "hi" else 2]
        for u in list(o.users_collection): u.objects.unlink(o)
        c.objects.link(o)
bpy.ops.wm.save_as_mainfile(filepath=OUT)
