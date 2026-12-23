"""Saca de MPFB (MakeHuman, recursos CC0) las dos manos de base, de mujer y de hombre, a Manos.blend. Solo hay que repetirlo si se cambian.

BLENDER_USER_RESOURCES=C:/Proyectos/_herramientas/mpfb/blender blender -b --python manos_base.py -- <carpeta Comun>
"""
import sys, os
HERE = sys.argv[sys.argv.index("--") + 1]; sys.path.insert(0, HERE)
from lib import *
import humano, json
KIND = {"Mano_Mujer": dict(gender=0.0, age=0.5, muscle=0.5, weight=0.5, proportions=0.6, height=0.5), "Mano_Hombre": dict(gender=1.0, age=0.5, muscle=0.6, weight=0.55, proportions=0.6, height=0.5)}
kept = []
for name, macro in KIND.items():
    for o in kept: o.name = "guardar"
    path = None; b, _, j, G, _ = humano.person(macro, {}, {}, 1.70) if not kept else (None,) * 5
    if b is None:                                                                    # person() vacía la escena: lo ya hecho se guarda como datos
        data = kept[0].data; data.use_fake_user = True; groups = [g.name for g in kept[0].vertex_groups]; props = {k: kept[0][k] for k in ("huesos",)}
        b, _, j, G, _ = humano.person(macro, {}, {}, 1.70); first = bpy.data.objects.new("Mano_Mujer", data); bpy.context.scene.collection.objects.link(first)
        for g in groups:
            if g not in first.vertex_groups: first.vertex_groups.new(name=g)
        for k, v in props.items(): first[k] = v
        kept[0] = first
    J = {k[2:]: np.array(v) for k, v in j.items() if k.startswith("l-") and ("finger" in k or k[2:] in ("hand", "elbow"))}
    P = verts(b); w, e = J["hand"], J["elbow"]; f = J["finger-3-1"]; d = (w - e) / np.linalg.norm(w - e); body = np.zeros(len(P), bool); body[G["body"]] = True
    ok = body & (((P - w) @ d) > -0.10) & (np.linalg.norm(P - w, axis=1) < 0.26)
    from bl_ext.user_default.mpfb.services.locationservice import LocationService as L
    raw = json.load(open(os.path.join(L.get_mpfb_data(), "rigs", "standard", "weights.game_engine.json")))["weights"]; names = [k for k in raw if k.endswith("_l")]
    b.vertex_groups.clear()
    for n in names:
        g = b.vertex_groups.new(name=n)
        for i, x in raw[n]:
            if i < len(P) and ok[i]: g.add([i], x, "REPLACE")
    keep_faces(b, np.array([all(ok[i] for i in p.vertices) for p in b.data.polygons]))
    for g in list(b.vertex_groups):
        if not any(q.group == g.index for v in b.data.vertices for q in v.groups): b.vertex_groups.remove(g)
    b.name = b.data.name = name; b["huesos"] = json.dumps({k: list(map(float, v)) for k, v in J.items()}); print("MANO", name, len(b.data.vertices), len(b.data.polygons), tris(b), "largo %.0f mm" % (1000 * np.linalg.norm(J["finger-3-4"] - w)), [g.name for g in b.vertex_groups], [u.name for u in b.data.uv_layers]); kept.append(b)
for o in list(bpy.data.objects):
    if not o.name.startswith("Mano_"): bpy.data.objects.remove(o)
for o in bpy.data.objects: o.data.materials.clear()
bpy.data.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Manos.blend"), compress=True)
