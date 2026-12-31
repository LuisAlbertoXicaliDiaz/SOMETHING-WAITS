"""Cómo coge cada personaje una tarjeta: el puño medio cerrado, la tarjeta sobre el costado del índice y la yema del pulgar encima,
como quien enseña un pase o lo mete en un lector. Se posa sobre la mano real de cada uno (el modelo que usa el juego).

  Posar:    blender -b --python agarre_tarjeta.py -- posar <Nombre> [Credencial] [fotos]      borra los retoques hechos a mano
  Exportar: blender -b Agarres/Tarjeta_<Nombre>.blend --python agarre_tarjeta.py -- exportar <Nombre> [Credencial]

«Posar» deja Agarres/Tarjeta_<Nombre>.blend con la acción «Tarjeta» (claves normales, se puede retocar) y la tarjeta puesta; «exportar» escribe
Agarres/salida/Tarjeta_<Nombre>.json tal como esté la acción, que es lo que lee Unity (CharacterModels.Grips). La tarjeta manda: todo va respecto a ella.
Ejes: X = derecha del personaje, Y = delante, Z = arriba; quien la lleva la mira hacia +Y."""
import bpy, sys, os, math, json
import numpy as np
from mathutils import Matrix, Quaternion, Vector

A = sys.argv[sys.argv.index("--") + 1:]; MODE, NAME = A[:2]; SHOTS = "fotos" in A; ITEM = "Credencial" if "Credencial" in A else "Tarjeta"
HERE = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/"); ROOT = os.path.normpath(HERE + "/../../..").replace("\\", "/"); CH = f"{ROOT}/Assets/_Project/Art/Characters/{NAME}"; OUT = HERE + "/Agarres"
HELD = 1.12                                                     # en la mano va un 12 % mayor que un carné de verdad, para que se lea
W, L, T = (.054 * HELD, .0856 * HELD, .0011 * HELD) if ITEM == "Tarjeta" else (.0592 * HELD, .0912 * HELD, .0044 * HELD)      # la credencial, con su funda
P = "SW_Left"; FINGERS = ("Index", "Fingers", "Ring", "Pinky")
CURL = dict(Index=(40, 74, 34), Fingers=(56, 84, 40), Ring=(66, 88, 42), Pinky=(72, 86, 42))
LEAN = 24                                                       # la mano llega desde abajo y desde su lado: grados respecto a la tarjeta
GRAB = (.005, -L / 2 + .0185)                                    # punto de la tarjeta que pinzan el índice y el pulgar
norm = lambda v: np.asarray(v, float) / np.linalg.norm(v)
def rot(axis, deg): q = Quaternion(Vector(norm(axis)), math.radians(deg)); return np.array(q.to_matrix())


class Hand:
    """La mano izquierda en su pose de reposo, con su piel: se mueve aquí con números y luego se pasa al esqueleto."""
    def __init__(s, arm, body):
        B = arm.data.bones; M = np.array(arm.matrix_world); s.names = ["Hand"] + [f + str(i) for f in FINGERS + ("Thumb",) for i in (1, 2, 3)]
        s.H = {n: (M @ np.array([*B[P + n].head_local, 1]))[:3] for n in s.names}; s.elbow = (M @ np.array([*B[P + "LowerArm"].head_local, 1]))[:3]; s.tail = {n: (M @ np.array([*B[P + n].tail_local, 1]))[:3] for n in s.names}
        me = body.data; g = {v.index: v.name for v in body.vertex_groups}; MW = np.array(body.matrix_world); co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3) @ MW[:3, :3].T + MW[:3, 3]
        ids, wt = [], []
        for v in me.vertices:
            w = np.zeros(len(s.names) + 1); tot = 0
            for e in v.groups:
                n = g[e.group]; tot += e.weight
                if n.startswith(P) and n[len(P):] in s.names: w[s.names.index(n[len(P):])] += e.weight
            if w[:-1].sum() > .35: ids.append(v.index); wt.append(w[:-1] / w[:-1].sum())
        s.ids = np.array(ids); s.V = co[s.ids]; s.w = np.array(wt); s.main = s.w.argmax(1)
        H = s.H; s.d = norm(sum(H[f + "1"] for f in FINGERS) / 4 - H["Hand"]); r = H["Index1"] - H["Pinky1"]; s.r = norm(r - s.d * (r @ s.d)); s.n = np.cross(s.d, s.r)
        s.R = {n: np.eye(3) for n in s.names}
    def parent(s, n): return "Hand" if n == "Hand" or n[-1] == "1" else n[:-1] + str(int(n[-1]) - 1)
    def solve(s, local):
        """local: giro de cada articulación en los ejes de reposo."""
        R, p = {"Hand": np.eye(3)}, {"Hand": s.H["Hand"]}
        for n in s.names[1:]: q = s.parent(n); R[n] = R[q] @ local.get(n, np.eye(3)); p[n] = p[q] + R[q] @ (s.H[n] - s.H[q])
        s.R, s.p = R, p; return s
    def skin(s, which=None):
        m = np.isin(s.main, [s.names.index(n) for n in which]) if which else np.ones(len(s.V), bool); out = np.zeros((m.sum(), 3))
        for k, n in enumerate(s.names): out += s.w[m, k:k + 1] * (s.p[n] + (s.V[m] - s.H[n]) @ s.R[n].T)
        return out
    def tip(s, n): return s.p[n] + s.R[n] @ (s.tail[n] - s.H[n])


def curls(h, scale=1.):
    loc = {}
    for k, f in enumerate(FINGERS):
        ax = np.cross(norm(h.H[f + "2"] - h.H[f + "1"]), h.n)
        for i in range(3): loc[f + str(i + 1)] = rot(ax, CURL[f][i] * scale)
        loc[f + "1"] = rot(h.n, (-3, 0, 2.5, 6)[k]) @ loc[f + "1"]                 # los dedos se juntan al cerrarse
    return loc


def pose(h):
    loc = curls(h); h.solve(loc)
    # ---- La tarjeta se apoya en el costado del índice ----
    a, b, c = h.p["Index1"], h.p["Index2"], h.p["Index3"]; N = norm(np.cross(b - a, c - b)); N *= np.sign(N @ h.r)                       # hacia el pulgar: la cara
    up = h.d - N * (h.d @ N); up = norm(up); up = rot(N, LEAN) @ up                                                                      # vista de cara, la mano entra desde la izquierda
    if (np.cross(up, N) @ h.n) < 0: pass
    right = np.cross(up, N)
    seat = (b + c) / 2 * .62 + h.tip("Index3") * .38
    near = h.skin(["Index1", "Index2", "Index3", "Fingers1", "Fingers2", "Fingers3"]); q = near - seat; foot = (np.abs(q @ right + GRAB[0]) < W / 2) & (q @ up > -L / 2 - GRAB[1]) & (q @ up < L)
    high = np.sort(near[foot] @ N)[-6:].mean() - .0004                                                                                  # la carne cede menos de medio milímetro
    centre = seat - right * GRAB[0] - up * GRAB[1]; centre += N * (high + T / 2 - centre @ N); h.card = (centre, right, up, N)
    # ---- La yema del pulgar, justo encima ----
    axis = norm(h.tail["Thumb3"] - h.H["Thumb3"]); pad = -h.r * .72 + h.n * .62; pad = norm(pad - axis * (pad @ axis)); side = np.cross(axis, pad)
    m = h.V[h.main == h.names.index("Thumb3")]; t = (m - h.H["Thumb3"]) @ axis; length = t.max(); mid = m[(t > .45 * length) & (t < .8 * length)]; fat = np.percentile((mid - h.H["Thumb3"]) @ pad, 97); PAD = h.H["Thumb3"] + axis * length * .62 + pad * fat
    t1, t2 = (norm(h.H[b_] - h.H[a_]) for a_, b_ in (("Thumb1", "Thumb2"), ("Thumb2", "Thumb3"))); bend = np.cross(t2, pad); bend = norm(bend)
    goal = centre + right * GRAB[0] + up * (GRAB[1] + .001) + N * (T / 2 - .0005); way = norm(up * .80 + right * .60)                      # hacia arriba y hacia dentro
    other = ("Thumb1", "Thumb2", "Thumb3")
    def thumb(x):
        l = dict(loc); l["Thumb1"] = rot(t1, x[2]) @ rot(np.cross(t1, h.r), x[1]) @ rot(np.cross(t1, h.n), x[0]); l["Thumb2"] = rot(bend, x[3]); l["Thumb3"] = rot(bend, x[4]); return l
    LO, HI = np.array([-45, -45, -40, -8, -18.]), np.array([60, 45, 55, 58, 62.])
    def cost(x):
        h.solve(thumb(x)); R = h.R["Thumb3"]; at = h.p["Thumb3"] + R @ (PAD - h.H["Thumb3"]); s_ = h.skin(other); f = (s_ - centre) @ N - T / 2; inside = (np.abs((s_ - centre) @ right) < W / 2) & (np.abs((s_ - centre) @ up) < L / 2)
        deep = np.clip(-f[inside] - .0006, 0, .02).max(initial=0)
        out = np.clip(LO - x, 0, None).sum() + np.clip(x - HI, 0, None).sum()
        return ((at - goal) @ (at - goal)) * 6e4 + (1 + R @ pad @ N) * 5 + (1 - R @ axis @ way) * 2.2 + deep * 6000 + out * .6 + (np.array([.0006, .0006, .0012, .0004, .0005]) * x * x).sum() * .35
    best = None
    for start in ([10, 10, 10, 15, 10], [30, -10, 20, 30, 20], [0, 25, 30, 20, 30], [40, 20, 0, 10, 5], [-10, -20, 20, 30, 10]):
        x = np.array(start, float); fx = cost(x); st = np.full(5, 12.)
        for _ in range(170):                                                                                                            # descenso por ejes: pocas variables y sin derivadas
            moved = False
            for i in range(5):
                for sg in (1, -1):
                    y = x.copy(); y[i] += sg * st[i]; fy = cost(y)
                    if fy < fx: x, fx, moved = y, fy, True; st[i] *= 1.25; break
                else: st[i] *= .5
            if st.max() < .05: break
        if best is None or fx < best[0]: best = (fx, x)
    h.solve(thumb(best[1])); s_ = h.skin(other); gap = ((s_ - centre) @ N - T / 2)[(np.abs((s_ - centre) @ right) < W / 2) & (np.abs((s_ - centre) @ up) < L / 2)].min(); R = h.R["Thumb3"]
    palm = h.skin(["Hand"]); q = palm - centre; hit = (np.abs(q @ right) < W / 2) & (np.abs(q @ up) < L / 2) & (np.abs(q @ N) < T); rest = h.skin(["Fingers1", "Fingers2", "Fingers3", "Ring1", "Ring2", "Ring3", "Pinky1", "Pinky2", "Pinky3", "Index1", "Index2", "Index3"]); q = rest - centre; over = ((q @ N + T / 2)[(np.abs(q @ right) < W / 2) & (np.abs(q @ up) < L / 2)]).max()
    print(f"[AGARRE] {NAME}: pulgar {np.round(best[1])} coste {best[0]:.2f}, yema a {gap * 1000:.1f} mm, mira {math.degrees(math.acos(np.clip(-(R @ pad @ N), -1, 1))):.0f}°, dedos {over * 1000:.1f} mm dentro, palma {hit.sum()} vértices")


def stage(h, arm, body):
    """Pasa la postura al esqueleto, con la tarjeta de pie delante de quien la mira y el antebrazo llegando desde abajo y su izquierda."""
    centre, right, up, N = h.card; S = np.stack([right, up, N], 1); to = np.stack([(1, 0, 0), (0, 0, 1), (0, -1, 0)], 1).astype(float) @ S.T        # cara hacia -Y
    at = np.array([0, .42, 1.42]); move = lambda p: to @ (p - centre) + at
    pb = arm.pose.bones; bpy.context.view_layer.objects.active = arm; G = {}
    fwd = to @ h.d; hand_at = move(h.p["Hand"]); want = norm(np.array([.30, .42, .86])); bent = math.degrees(math.acos(np.clip(fwd @ want, -1, 1))); MAXBEND = 24; ax = np.cross(fwd, want); fore = rot(ax, min(bent, MAXBEND)) @ fwd if bent > .5 else fwd
    d0 = norm(h.H["Hand"] - h.elbow); reach = np.linalg.norm(h.H["Hand"] - h.elbow)
    q = Quaternion(Vector(d0).rotation_difference(Vector(fore))); Rf = np.array(q.to_matrix()); twist = to @ Rf.T; ang = 2 * math.atan2(np.array(Matrix(twist).to_quaternion())[1:] @ fore, Matrix(twist).to_quaternion().w); ang = (ang + math.pi) % (2 * math.pi) - math.pi; Rf = rot(fore, math.degrees(ang) * .8) @ Rf     # el antebrazo rueda con la muñeca
    print(f"[AGARRE] {NAME}: muñeca {min(bent, MAXBEND):.0f}° (de {bent:.0f}), giro {math.degrees(ang):.0f}°")
    U = h.H["Hand"] * 0 + np.array((arm.matrix_world @ arm.data.bones[P + "UpperArm"].head_local)); elbow = hand_at - fore * reach; du = norm(h.elbow - U); ub = norm(np.array([-.05, .25, -.97])); Ru = np.array(Vector(du).rotation_difference(Vector(ub)).to_matrix()); shoulder = elbow - ub * np.linalg.norm(h.elbow - U)
    G["UpperArm"] = (Ru, shoulder); G["LowerArm"] = (Rf, elbow); G["Hand"] = (to, hand_at)
    for n in h.names[1:]: G[n] = (to @ h.R[n], move(h.p[n]))
    M = arm.matrix_world
    act = bpy.data.actions.new("Tarjeta"); act.use_fake_user = True; arm.animation_data_create(); arm.animation_data.action = act
    for n in ["UpperArm", "LowerArm", "Hand"] + h.names[1:]:
        b = pb[P + n]; rest = (M @ b.bone.matrix_local).to_quaternion().to_matrix(); m = Matrix(G[n][0]) @ rest; b.rotation_mode = "QUATERNION"; b.matrix = M.inverted() @ (Matrix.Translation(Vector(G[n][1])) @ m.to_4x4()); bpy.context.view_layer.update()
        b.scale = (1, 1, 1); [b.keyframe_insert(k, frame=1) for k in ("location", "rotation_quaternion")]
    bpy.context.view_layer.update()
    with bpy.data.libraries.load(ROOT + "/ArtSource/Props/Tarjetas/salida/tarjetas.blend") as (a, b): b.objects = ["TarjetaAzul" if ITEM == "Tarjeta" else "Credencial"]
    c = b.objects[0]; bpy.context.collection.objects.link(c); c.name = "Tarjeta"; c.matrix_world = Matrix.Translation(Vector(at)) @ Matrix(np.stack([(1, 0, 0), (0, 0, 1), (0, -1, 0)], 1).tolist()).to_4x4() @ Matrix.Scale(HELD, 4)


def textures():
    for m in {m for o in bpy.data.objects if o.type == "MESH" for m in o.data.materials if m and m.name.startswith(NAME)}:
        part = m.name.split("_")[-1].replace("CabezaCerca", "Cabeza"); f = f"{CH}/T_{NAME}_{part}_BaseColor.png"
        if not os.path.exists(f): continue
        m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); i = t.nodes.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(f); t.links.new(i.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .6; b.inputs["Metallic"].default_value = 0
        nf = f.replace("BaseColor", "Normal")
        if os.path.exists(nf): k = t.nodes.new("ShaderNodeTexImage"); k.image = bpy.data.images.load(nf); k.image.colorspace_settings.name = "Non-Color"; q = t.nodes.new("ShaderNodeNormalMap"); t.links.new(k.outputs[0], q.inputs[1]); t.links.new(q.outputs[0], b.inputs["Normal"])


def only_arm(body):
    """En el archivo basta con el brazo: lo demás solo pesa."""
    import bmesh
    keep = {v.index for v in body.vertex_groups if v.name.startswith(P) and not any(k in v.name for k in ("Leg", "Foot", "Toe", "Shoulder"))}; away = [v.index for v in body.data.vertices if sum(e.weight for e in v.groups if e.group in keep) <= .5]
    b = bmesh.new(); b.from_mesh(body.data); b.verts.ensure_lookup_table(); bmesh.ops.delete(b, geom=[b.verts[i] for i in away], context="VERTS"); b.to_mesh(body.data); b.free()


def photos():
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "OPTIX"; p.get_devices()
    for x in p.devices: x.use = x.type == "OPTIX"
    sc.cycles.device = "GPU"; sc.cycles.samples = 20; sc.cycles.use_denoising = True; w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (.35, .4, .46, 1); bg.inputs[1].default_value = .8
    at = Vector((0, .42, 1.40)); c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera = c; c.data.lens = 60; c.data.clip_start = .02; sc.render.resolution_x = sc.render.resolution_y = 420; tmp = []
    def lamp(q, e, s): l = bpy.data.lights.new("l", "AREA"); l.energy = e; l.size = s; o = bpy.data.objects.new("l", l); sc.collection.objects.link(o); o.location = q; o.rotation_euler = (at - Vector(q)).to_track_quat("-Z", "Y").to_euler(); tmp.append(o)
    lamp((-.3, -.2, 1.9), 6, .2); lamp((.7, .9, 1.7), 6, .3)
    for n, q in (("1yo", (0, .0, 1.47)), ("2izq", (-.40, .30, 1.45)), ("3detras", (.10, .84, 1.44)), ("4der", (.40, .28, 1.42)), ("5arriba", (.0, .24, 1.80))):
        c.location = q; c.rotation_euler = (at - Vector(q)).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = f"{ROOT}/BuildLogs/agarre/{ITEM}_{NAME}_{n}.png"; bpy.ops.render.render(write_still=True)
    [bpy.data.objects.remove(o) for o in tmp + [c]]


def export():
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); bpy.context.scene.frame_set(1); bpy.context.view_layer.update(); M = arm.matrix_world; card_ = bpy.data.objects["Tarjeta"].matrix_world; C = card_.to_quaternion().to_matrix(); at = card_.translation
    v = lambda p: [round(x, 6) for x in (p.x, p.z, p.y)]                                                                                # ejes de Unity
    def q(m): k = m.to_quaternion(); return [round(x, 7) for x in (-k.x, -k.z, -k.y, k.w)]
    delta = lambda n: (M @ arm.pose.bones[P + n].matrix).to_quaternion().to_matrix() @ (M @ arm.data.bones[P + n].matrix_local).to_quaternion().to_matrix().inverted()
    hand = delta("Hand"); Ci = C.inverted(); wrist = M @ arm.pose.bones[P + "Hand"].head; elbow = M @ arm.pose.bones[P + "LowerArm"].head; fs = [f + str(i) for f in FINGERS + ("Thumb",) for i in (1, 2, 3)]
    data = dict(scale=HELD, wrist=v(Ci @ (wrist - at)), hand=q(Ci @ hand), elbow=v((Ci @ (elbow - wrist)).normalized()), bones=[P + f for f in fs], turns=[x for f in fs for x in q(hand.inverted() @ delta(f))])
    os.makedirs(OUT + "/salida", exist_ok=True); json.dump(data, open(f"{OUT}/salida/{ITEM}_{NAME}.json", "w"), indent=0); print("[AGARRE] exportado", NAME)


if MODE == "posar":
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f"{CH}/CH_{NAME}.fbx"); arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); body = bpy.data.objects["Body_LOD0"]
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o is not body: bpy.data.objects.remove(o)
    textures(); h = Hand(arm, body); pose(h); stage(h, arm, body); only_arm(body)
    if SHOTS: os.makedirs(ROOT + "/BuildLogs/agarre", exist_ok=True); photos()
    os.makedirs(OUT, exist_ok=True); bpy.data.orphans_purge(do_recursive=True)
    for i in bpy.data.images:
        if i.filepath: i.filepath = bpy.path.relpath(bpy.path.abspath(i.filepath), start=OUT)
    bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/{ITEM}_{NAME}.blend", compress=True)
export()
