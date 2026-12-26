"""Personal de la Instalación 04: la gente que sale en las dos cintas VHS. Ninguno es un protagonista y no van en la partida.

  BLENDER_USER_RESOURCES=C:/Proyectos/_herramientas/mpfb/blender blender -b --python personal.py -- <carpeta Comun> <Quien> <salida.blend> <carpeta de Unity>

Personas de MPFB/MakeHuman (CC0) con su ropa, bata propia (la americana en blanco con faldón) y el esqueleto SW_ de siempre.
Los movimientos salen de personal_mover.py.
"""
import sys; HERE, WHO, OUT, UNITY = sys.argv[sys.argv.index("--") + 1:][:4]; sys.path[:0] = [HERE, HERE + "/../Personal"]
from humano import *
import humano

U = "expression/units/caucasian/"
FACES.clear()
FACES.update({
    "Parpadeo": {U + "eye-left-closure": 1, U + "eye-right-closure": 1},
    "Grito": {U + "mouth-open": 1.0, U + "mouth-retraction": .55, U + "mouth-upward-retraction": .35, U + "eyebrows-left-inner-up": .9, U + "eyebrows-right-inner-up": .9, U + "eye-left-opened-up": 1, U + "eye-right-opened-up": 1, "neck/../" + U + "neck-platysma": .6, U + "nose-left-elevation": .4, U + "nose-right-elevation": .4},
    "Miedo": {U + "mouth-part-later": .5, U + "mouth-retraction": .3, U + "eyebrows-left-inner-up": 1, U + "eyebrows-right-inner-up": 1, U + "eye-left-opened-up": .8, U + "eye-right-opened-up": .8},
    "Sonrisa": {U + "mouth-corner-puller": .85, U + "mouth-elevation": .2, U + "eye-left-slit": .25, U + "eye-right-slit": .25},
    "Habla": {U + "mouth-open": .38, U + "mouth-eversion": .2},
})
from quienes import STAFF
gender, age, muscle, weight, folk, height, skin, eyes, hair, brow, suit, shoes, coat, tone, face = STAFF[WHO]
H, T, L, C = humano._mpfb(); 
FACES["Grito"] = {k.replace("neck/../", ""): v for k, v in FACES["Grito"].items()}

assets = dict(Ojos=("Eyes", "eyes", "high-poly"), Cejas=("Eyebrows", "eyebrows", brow), Dientes=("Teeth", "teeth", "teeth_base"), Lengua=("Tongue", "tongue", "tongue01"), Pelo=("Hair", "hair", hair), Ropa=("Clothes", "clothes", suit))
if shoes: assets["Zapatos"] = ("Clothes", "clothes", shoes)
b, extra, joint, G, D = person(dict(gender=gender, age=age, muscle=muscle, weight=weight, proportions=.6, height=.5, cupsize=.42, firmness=.6, race=folk), face, assets, height)
arm = base_armature(HERE + "/Base_Mujer.blend"); N = repose(b, extra, places(joint), arm); bones(arm, N)

# ---- piel: solo el cuerpo (sin las ayudas de MakeHuman) y sin lo que tapa la ropa
n = len(b.data.vertices); inside = np.zeros(n, bool); inside[G["body"]] = True; gone = np.zeros(n, bool)
for g, idx in G.items():
    if g.lower().startswith("delete") and idx: gone[idx] = True
print("GRUPOS", [g for g in G if "elete" in g], int(gone.sum()))
keep = np.array([inside[list(p.vertices)].all() and not gone[list(p.vertices)].all() for p in b.data.polygons]); used = np.zeros(n, bool)
for p, k in zip(b.data.polygons, keep):
    if k: used[list(p.vertices)] = True
keep_faces(b, keep); b.name = b.data.name = "Piel"; parts = {"Piel": b, **extra}


def add_faces(o, delta):
    """delta: {gesto: movimiento de cada vértice}"""
    P = verts(o); o.shape_key_add(name="Basis", from_mix=False)
    for k, d in delta.items():
        if np.abs(d).max() < 1e-4: continue
        s = o.shape_key_add(name=k, from_mix=False); s.data.foreach_set("co", (P + d).astype(np.float32).ravel()); s.value = 0


# ---- bata: la americana aparte, en blanco y con faldón
def uv_centres(o):
    uv = np.empty(len(o.data.loops) * 2, np.float32); o.data.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2); return np.array([uv[list(p.loop_indices)].mean(0) for p in o.data.polygons])


def make_coat(suit_, hem_z):
    c = uv_centres(suit_); u, v = c[:, 0], 1 - c[:, 1]; jacket = ((v < .47) & (u < .735)) | ((u > .735) & ((v < .47) | (v > .735) | (v > .70) & (u > .93)))
    coat_ = copy(suit_, "Bata"); keep_faces(coat_, jacket); set_verts(coat_, verts(coat_) + normals(coat_) * .004)
    P = verts(suit_); mid = np.array([P[list(p.vertices)].mean(0) for p in suit_.data.polygons]); collar = (v < .20) & (u > .30) & (u < .50) & (np.abs(mid[:, 0]) < .13) & (mid[:, 2] > N["Chest"].z)
    keep_faces(suit_, ~jacket | collar)       # debajo quedan el pantalón y el cuello de la camisa
    P = verts(suit_); under = smooth(hem_z + .04, hem_z + .16, P[:, 2]) * (P[:, 2] < N["Chest"].z); set_verts(suit_, P - normals(suit_) * (under * .024)[:, None])   # encogido bajo la bata para que no asome
    bm = bmesh.new(); bm.from_mesh(coat_.data); uvl = bm.loops.layers.uv.active; dl = bm.verts.layers.deform.verify(); bm.verts.ensure_lookup_table(); hips = N["Hips"]
    low = min(v_.co.z for v_ in bm.verts if v_.is_boundary and abs(v_.co.x) < .25)
    ring = [e for e in bm.edges if e.is_boundary and all(q.co.z < low + .055 for q in e.verts) and all(abs(q.co.x) < .30 for q in e.verts)]
    print("BAJO", WHO, round(low, 3), "aristas", len(ring)); names = {g.name: g.index for g in coat_.vertex_groups}
    for g in ("SW_Hips", "SW_LeftUpperLeg", "SW_RightUpperLeg"):
        if g not in names: names[g] = coat_.vertex_groups.new(name=g).index
    rows = 7; start = {q: q.co.copy() for e in ring for q in e.verts}
    for r in range(rows):
        ex = bmesh.ops.extrude_edge_only(bm, edges=ring); new = [g for g in ex["geom"] if isinstance(g, bmesh.types.BMVert)]; nxt = {}
        for q in new:
            src = next((e.other_vert(q) for e in q.link_edges if e.other_vert(q) in start), None)
            s = start[src]; t = (r + 1) / rows; out = Vector((s.x - hips.x, (s.y - hips.y - .01), 0)); q.co = Vector((s.x + out.x * (.05 + .22 * t), s.y + out.y * (.07 + .26 * t) + .006 * t, s.z + (hem_z - s.z) * t)); nxt[q] = s
            k = min(.95, .50 + t * .6); w = smooth(-.10, .10, s.x); d = q[dl]; d.clear(); d[names["SW_Hips"]] = 1 - k; d[names["SW_LeftUpperLeg"]] = k * float(w); d[names["SW_RightUpperLeg"]] = k * float(1 - w)
        ring = [g for g in ex["geom"] if isinstance(g, bmesh.types.BMEdge) and all(q in nxt for q in g.verts)]; start = nxt
        for f in {f for e in ring for f in e.link_faces}:
            for l in f.loops: l[uvl].uv = (.05 + .20 * (l.vert.co.x + .25), 1 - (.22 + .10 * (r % 2 + (l.vert in nxt)) / 2))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(coat_.data); bm.free(); shade(coat_); return coat_


if coat: parts["Bata"] = make_coat(extra["Ropa"], N["LeftLowerLeg"].z + .05)


# ---- gestos de la cara
add_faces(b, {k: d[0][used] for k, d in D.items()})
for slot in ("Ojos", "Cejas", "Dientes", "Lengua"): add_faces(extra[slot], {k: d[1][slot] for k, d in D.items()})
for slot, o in parts.items():
    o.name = o.data.name = slot; o.data.materials.clear(); m = bpy.data.materials.new(f"P_{WHO}_{slot}"); o.data.materials.append(m)
    for uvl in list(o.data.uv_layers)[1:]: o.data.uv_layers.remove(uvl)
    for g in [g for g in o.vertex_groups if not g.name.startswith("SW_")]: o.vertex_groups.remove(g)
    for a in [a.name for a in o.data.attributes if a.name == "origen"]: o.data.attributes.remove(o.data.attributes[a])
    for p in o.data.polygons: p.use_smooth = True
for slot in ("Ojos", "Cejas", "Dientes", "Lengua"): rigid(extra[slot], "SW_Head")
if hair != "ponytail01" and hair != "long01": rigid(extra["Pelo"], "SW_Head")
for o in parts.values(): o.parent = arm; o.matrix_parent_inverse = Matrix(); o.modifiers.clear(); o.modifiers.new("Armature", "ARMATURE").object = arm
for o in list(bpy.data.objects):
    if o is not arm and o not in parts.values(): bpy.data.objects.remove(o)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True)
print("PERSONAL", WHO, {k: tris(o) for k, o in parts.items()})
only(arm, *parts.values())
bpy.ops.export_scene.fbx(filepath=f"{UNITY}/PE_{WHO}.fbx", use_selection=True, object_types={"ARMATURE", "MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=False,
    mesh_smooth_type="FACE", use_triangles=True, use_armature_deform_only=True, add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", bake_anim=False, path_mode="STRIP", embed_textures=False)
