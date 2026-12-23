"""Persona realista sobre MPFB (MakeHuman, recursos CC0). Devuelve la malla, sus huesos SW_, los pesos y las formas de la cara.

Blender necesita MPFB: BLENDER_USER_RESOURCES=C:/Proyectos/_herramientas/mpfb/blender (ver Docs/CHARACTER_3D_PIPELINE.md, sección 15).
"""
from lib import *
import os, glob, json


def _mpfb():
    from bl_ext.user_default.mpfb.services.humanservice import HumanService as H
    from bl_ext.user_default.mpfb.services.targetservice import TargetService as T
    from bl_ext.user_default.mpfb.services.locationservice import LocationService as L
    from bl_ext.user_default.mpfb.services.clothesservice import ClothesService as C
    return H, T, L, C


def _targets(T, root, o, table):
    for k, w in table.items():
        for s in (("l", "r") if "*" in k else ("",)):
            p = os.path.join(root, k.replace("*", s) + ".target.gz"); assert os.path.exists(p), p; T.load_target(o, p, weight=w)


def _coords(o):
    """Vértices con todas sus formas mezcladas."""
    ks = o.data.shape_keys
    if not ks: return verts(o)
    a = np.empty(len(o.data.vertices) * 3); get = lambda k: (k.data.foreach_get("co", a), a.reshape(-1, 3).copy())[1]; B = get(ks.key_blocks[0]); return B + sum((get(k) - B) * k.value for k in ks.key_blocks[1:])


FACES = {"Parpadeo": {"expression/units/caucasian/eye-left-closure": 1, "expression/units/caucasian/eye-right-closure": 1},
         "Cejas": {"expression/units/caucasian/eyebrows-left-inner-up": .8, "expression/units/caucasian/eyebrows-right-inner-up": .8}}


def person(macro, face, assets, height):
    """assets: {nombre: (tipo, carpeta, archivo)}. Todo sale con la altura pedida, de pie sobre su calzado."""
    H, T, L, C = _mpfb(); data, root = L.get_user_data(), os.path.join(L.get_mpfb_data(), "targets")
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    m = T.get_default_macro_info_dict(); m.update(macro); b = H.create_human(mask_helpers=True, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True, scale=0.1, macro_detail_dict=m); _targets(T, root, b, face); extra = {}
    for n, (typ, folder, item) in assets.items(): extra[n] = H.add_mhclo_asset(glob.glob(os.path.join(data, folder, item, "*.mhclo"))[0], b, asset_type=typ, subdiv_levels=0, material_type="MAKESKIN", set_up_rigging=False)
    P = _coords(b); E = {n: _coords(o) for n, o in extra.items()}; D = {}
    for n, table in FACES.items():                                                 # cada gesto: cuánto se mueve cada vértice de la piel y de lo pegado a ella
        for o in extra.values(): C.fit_clothes_to_human(o, b)
        P0 = _coords(b); E0 = {k: verts(o) for k, o in extra.items()}; before = len(b.data.shape_keys.key_blocks); _targets(T, root, b, table); P1 = _coords(b)
        for o in extra.values(): C.fit_clothes_to_human(o, b)
        D[n] = (P1 - P0, {k: verts(o) - E0[k] for k, o in extra.items()})
        for k in list(b.data.shape_keys.key_blocks)[before:]: b.shape_key_remove(k)
    names = {g.index: g.name for g in b.vertex_groups}; G = {n: [] for n in names.values()}
    for v in b.data.vertices:
        for g in v.groups:
            if g.weight > 0.5: G[names[g.group]].append(v.index)
    body = np.zeros(len(P), bool); body[G["body"]] = True; low = min([P[body][:, 2].min()] + [E[n][:, 2].min() for n in E]); k = height / (P[body][:, 2].max() - low); fix = lambda Q: (Q - [0, 0, low]) * k
    b.shape_key_clear(); b.modifiers.clear(); P = fix(P); set_verts(b, P); joint = {n[6:]: P[i].mean(0) for n, i in G.items() if n.startswith("joint-") and i}
    for n, o in extra.items():
        if o.data.shape_keys: o.shape_key_clear()
        o.modifiers.clear(); o.parent = None; o.matrix_world = Matrix(); set_verts(o, fix(E[n])); o.name = o.data.name = n
    weights_mh(b, os.path.join(L.get_mpfb_data(), "rigs", "standard", "weights.game_engine.json")); b.parent = None; b.matrix_world = Matrix(); b.name = b.data.name = "Persona"
    a = b.data.attributes.new("origen", "INT", "POINT"); a.data.foreach_set("value", np.arange(1, len(P) + 1, dtype=np.int32))
    return b, extra, joint, G, {n: (d * k, {q: e * k for q, e in x.items()}) for n, (d, x) in D.items()}


MH_BONE = dict(Root="Hips", pelvis="Hips", spine_01="Spine", spine_02="Chest", spine_03="Chest", neck_01="Neck", head="Head")
for s, S in (("l", "Left"), ("r", "Right")):
    MH_BONE.update({f"clavicle_{s}": S + "Shoulder", f"upperarm_{s}": S + "UpperArm", f"lowerarm_{s}": S + "LowerArm", f"hand_{s}": S + "Hand", f"thigh_{s}": S + "UpperLeg", f"calf_{s}": S + "LowerLeg", f"foot_{s}": S + "Foot", f"ball_{s}": S + "Toes"})
    for i in "123": MH_BONE.update({f"thumb_0{i}_{s}": f"{S}Thumb{i}", f"index_0{i}_{s}": f"{S}Index{i}", **{f"{f}_0{i}_{s}": f"{S}Fingers{i}" for f in ("middle", "ring", "pinky")}})


def weights_mh(b, path):
    W = json.load(open(path)); W = W.get("weights", W); names = sorted(set(MH_BONE.values())); A = np.zeros((len(b.data.vertices), len(names)))
    for n, table in W.items():
        for i, w in table: A[i, names.index(MH_BONE[n])] += w
    A[A.sum(1) == 0, names.index("Hips")] = 1; set_weights(b, A, ["SW_" + n for n in names])


NEXT = {"Hips": "Spine", "Spine": "Chest", "Chest": "Neck", "Neck": "Head", "Head": "Top"}
PARENT = {"Spine": "Hips", "Chest": "Spine", "Neck": "Chest", "Head": "Neck", "Top": "Head"}
for S in ("Left", "Right"):
    c = ["Hips", S + "UpperLeg", S + "LowerLeg", S + "Foot", S + "Toes", S + "Tip"]; d = ["Chest", S + "Shoulder", S + "UpperArm", S + "LowerArm", S + "Hand"]
    for q in (c, d): PARENT.update(zip(q[1:], q[:-1])); NEXT.update(zip(q[1:-1], q[2:]))
    NEXT[S + "Hand"] = S + "Fingers1"
    for f in ("Thumb", "Index", "Fingers"):
        for i in range(1, 5): PARENT[f"{S}{f}{i}"] = S + "Hand" if i == 1 else f"{S}{f}{i - 1}"
        for i in range(1, 4): NEXT[f"{S}{f}{i}"] = f"{S}{f}{i + 1}"


def places(joint):
    """Dónde cae cada articulación SW_ en esta persona."""
    j = {n: Vector(p) for n, p in joint.items()}
    N = {"Hips": Vector((0, j["l-upper-leg"].y, j["l-upper-leg"].z - 0.005)), "Spine": j["spine-3"], "Chest": j["spine-2"], "Neck": j["neck"], "Head": j["head"], "Top": j["head-2"]}
    for s, S in (("l", "Left"), ("r", "Right")):
        N.update({S + "Shoulder": j[s + "-clavicle"], S + "UpperArm": j[s + "-shoulder"], S + "LowerArm": j[s + "-elbow"], S + "Hand": j[s + "-hand"], S + "UpperLeg": j[s + "-upper-leg"], S + "LowerLeg": j[s + "-knee"], S + "Foot": j[s + "-ankle"], S + "Toes": sum((j[f"{s}-toe-{i}-1"] for i in "123"), Vector()) / 3, S + "Tip": j[s + "-toe-2-4"]})
        for i in "1234": N[S + "Thumb" + i] = j[f"{s}-finger-1-{i}"]; N[S + "Index" + i] = j[f"{s}-finger-2-{i}"]; N[S + "Fingers" + i] = (j[f"{s}-finger-3-{i}"] + j[f"{s}-finger-4-{i}"]) / 2
    return N


def base_armature(base):
    with bpy.data.libraries.load(base) as (src, dst): dst.objects = ["Armature"]
    arm = dst.objects[0]; bpy.context.scene.collection.objects.link(arm); arm.matrix_world = Matrix(); return arm


def two(a, b):
    """Marco con X a lo largo de a y Z perpendicular a los dos."""
    x = a.normalized(); z = x.cross(b).normalized(); return Matrix((x, z.cross(x), z)).transposed()


def repose(b, extra, N, arm):
    """Lleva brazos y piernas a la postura de reposo del juego (piernas verticales, codos rectos). Devuelve las articulaciones nuevas."""
    O = {k.name[3:]: k.head_local.copy() for k in arm.data.bones}; q = {n: Matrix.Identity(3) for n in N}
    for S in ("Left", "Right"):
        for n in ("UpperArm", "LowerArm", "UpperLeg", "LowerLeg"): c = NEXT[S + n]; q[S + n] = (N[c] - N[S + n]).rotation_difference(O[c] - O[S + n]).to_matrix()
        h = S + "Hand"; q[h] = two(O[S + "Fingers1"] - O[h], O[S + "Index1"] - O[S + "Fingers1"]) @ two(N[S + "Fingers1"] - N[h], N[S + "Index1"] - N[S + "Fingers1"]).transposed()
        for f in ("Thumb", "Index", "Fingers"):
            for i in "1234": q[f"{S}{f}{i}"] = q[h]
        d = N[S + "Toes"] - N[S + "Foot"]; d.z = 0; q[S + "Foot"] = q[S + "Toes"] = q[S + "Tip"] = d.rotation_difference(Vector((0, -1, 0))).to_matrix()
    M = {}
    def at(n):
        if n not in M: M[n] = N[n].copy() if n not in PARENT else at(PARENT[n]) + q[PARENT[n]] @ (N[n] - N[PARENT[n]])
        return M[n]
    for n in N: at(n)
    W, names = weights(b); P = verts(b)
    def move(P, W): return sum(W[:, k:k + 1] * ((P - np.array(N[n[3:]])) @ np.array(q[n[3:]]).T + np.array(M[n[3:]])) for k, n in enumerate(names))
    from mathutils.kdtree import KDTree
    low = P[:, 2] >= 0; tree = KDTree(len(P)); [tree.insert(p, i) for i, p in enumerate(P)]; tree.balance()
    for o in extra.values():
        E = verts(o); w = np.zeros((len(E), W.shape[1]))
        for i, p in enumerate(E):
            for _, k, d in tree.find_n(p, 4): w[i] += W[k] / (d + 1e-4)
        w /= w.sum(1, keepdims=True); set_weights(o, w, names); w, _n = weights(o); set_verts(o, move(E, w[:, [_n.index(n) for n in names]]))
    set_verts(b, move(P, W)); return M


def bones(arm, N):
    """Los mismos huesos de siempre (nombres, jerarquía y giros), con las articulaciones de esta persona."""
    only(arm); bpy.ops.object.mode_set(mode="EDIT"); eb = arm.data.edit_bones; old = {b.name[3:]: (b.head.copy(), b.tail.copy(), b.z_axis.copy()) for b in eb}
    for b in eb: b.use_connect = False
    for b in eb:
        n = b.name[3:]; h, t, z = old[n]
        if n == "Root": continue
        nx = NEXT[n]; d0 = (old[nx][0] - h) if nx in old else (t - h); d1 = N[nx] - N[n]; r = d0.rotation_difference(d1); b.head = N[n]; b.tail = N[n] + r @ (t - h).normalized() * max(min(d1.length, 0.4), 0.01); b.align_roll(r @ z)
    bpy.ops.object.mode_set(mode="OBJECT"); arm.name = "Armature"; return {"SW_" + n: p.copy() for n, p in N.items()}


def sample(image, uv):
    """Color lineal de una imagen en cada coordenada, con interpolación."""
    w, h = image.size; a = np.empty(w * h * 4, np.float32); image.pixels.foreach_get(a); a = a.reshape(h, w, 4)
    if image.colorspace_settings.name == "sRGB": a[..., :3] = np.where(a[..., :3] <= 0.04045, a[..., :3] / 12.92, ((a[..., :3] + 0.055) / 1.055) ** 2.4)
    x, y = np.clip(uv[:, 0] % 1.0, 0, 1) * w - 0.5, np.clip(uv[:, 1] % 1.0, 0, 1) * h - 0.5; i, j = np.floor(x).astype(int), np.floor(y).astype(int); f, g = (x - i)[:, None], (y - j)[:, None]; at = lambda q, r: a[np.clip(r, 0, h - 1), np.clip(q, 0, w - 1)]
    return (at(i, j) * (1 - f) + at(i + 1, j) * f) * (1 - g) + (at(i, j + 1) * (1 - f) + at(i + 1, j + 1) * f) * g


def vertex_uv(o):
    """Una coordenada por vértice; en las costuras vale cualquiera de las dos."""
    n = len(o.data.loops); u = np.empty(n * 2, np.float32); o.data.uv_layers[0].data.foreach_get("uv", u); v = np.empty(n, np.int32); o.data.loops.foreach_get("vertex_index", v); out = np.zeros((len(o.data.vertices), 2)); out[v] = u.reshape(-1, 2); return out


def image(o, key="diffuse"):
    for m in o.data.materials:
        for n in m.node_tree.nodes:
            if n.type == "TEX_IMAGE" and n.image and (key in n.image.name.lower()): return n.image
    for m in o.data.materials:
        for n in m.node_tree.nodes:
            if n.type == "TEX_IMAGE" and n.image: return n.image
