"""Cómo lleva cada personaje la cápsula de «El traslado»: a dos manos, pegada al vientre, con los puños cerrados en las dos barras verticales.
Se posa sobre el cuerpo real de cada uno (el modelo que usa el juego): los dedos se cierran hasta tocar la goma y la cápsula se aparta lo justo de la ropa.

  Posar:    blender -b --python llevar_capsula.py -- posar <Nombre> [fotos]      borra los retoques hechos a mano
  Exportar: blender -b Agarres/Capsula_<Nombre>.blend --python llevar_capsula.py -- exportar <Nombre>

«Posar» deja Agarres/Capsula_<Nombre>.blend con la acción «Capsula» (claves normales, se puede retocar) y la cápsula puesta; «exportar» escribe
Agarres/salida/Capsula_<Nombre>.json tal como esté la acción. Ejes de Unity, sobre la postura de reposo del modelo:
  capsule, turn   sitio y giro de la cápsula respecto al hueso del pecho (SW_Chest): va fija al pecho, así que las manos no se despegan al andar.
  bones, turns    giro de cada hueso respecto a su padre de la lista: brazo sobre el pecho, antebrazo sobre el brazo, mano sobre el antebrazo y dedos sobre la mano o el dedo anterior.
  lean            grados que se echa hacia atrás la espalda por el peso, para sumar a lo que ya haga el cuerpo.
Ejes aquí: X = derecha del personaje, Y = delante, Z = arriba."""
import bpy, sys, os, math, json, struct, re
import numpy as np
from mathutils import Matrix, Quaternion, Vector

A = sys.argv[sys.argv.index("--") + 1:]; MODE, NAME = A[:2]; SHOTS = "fotos" in A
HERE = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/"); ROOT = os.path.normpath(HERE + "/../../..").replace("\\", "/"); CH = f"{ROOT}/Assets/_Project/Art/Characters/{NAME}"; OUT = HERE + "/Agarres"; PROP = ROOT + "/ArtSource/Props/Traslado"
# La mano, los dedos y las texturas son los de la tarjeta: mismo esqueleto y misma piel.
_t = open(HERE + "/agarre_tarjeta.py", encoding="utf8").read(); P = "SW_Left"; FINGERS = ("Index", "Fingers", "Ring", "Pinky")
exec(_t[_t.index("norm = lambda"):_t.index("def curls(")]); exec(_t[_t.index("def textures()"):_t.index("def only_arm(")])
_p = open(PROP + "/traslado.py", encoding="utf8").read(); exec(re.search(r"^GRIP_X,GRIP_R,GRIP_H,FLOOR=[^#\n]+", _p, re.M).group(0))
BAR = GRIP_R + .0012                                            # con los anillos de la goma
RADIUS, LEAN, TILT = .152, 5., 12.                              # bulto de la cápsula hacia el cuerpo; espalda atrás; lo que se cruza la barra en la palma
RATE, MAX = (1., 1.05, .62), (88, 104, 66)
MIRROR = np.diag([-1., 1., 1.]); flip = lambda R: MIRROR @ R @ MIRROR


def fist(h):
    """Cierra la mano izquierda sobre una barra que cruza la palma; devuelve giros, y centro y eje de la barra, en los ejes de reposo."""
    axis = norm(h.r + math.tan(math.radians(TILT)) * h.d); across = np.cross(axis, h.n)                       # across: por la palma, de las yemas a la muñeca o al revés
    c0 = sum(h.H[f + "1"] for f in FINGERS) / 4 - h.d * .010; palm = h.V[np.isin(h.main, [h.names.index(x) for x in ("Hand", "Index1", "Fingers1", "Ring1", "Pinky1")])]; q = palm - c0
    near = (np.abs(q @ axis) < .034) & (np.abs(q @ across) < .010); deep = np.percentile(q[near] @ h.n, 97); centre = c0 + h.n * (deep + BAR - .0012)
    gap = lambda pts: np.linalg.norm((pts - centre) - np.outer((pts - centre) @ axis, axis), axis=1).min() - BAR
    loc = {}
    for k, f in enumerate(FINGERS):
        ax = np.cross(norm(h.H[f + "2"] - h.H[f + "1"]), h.n); side = rot(h.n, (-2, 0, 2, 5)[k]); a = [-8., 0., 0.]; free = 0
        def put():
            for i in range(3): loc[f + str(i + 1)] = rot(ax, a[i])
            loc[f + "1"] = side @ loc[f + "1"]; h.solve(loc)
        put()
        for _ in range(130):
            if free == 3: break
            for j in range(free, 3): a[j] = min(a[j] + RATE[j], MAX[j])
            put()
            for j in range(2, free - 1, -1):
                if gap(h.skin([f + str(j + 1)])) < -.0012 or a[j] >= MAX[j] - 1e-6: free = j + 1; break     # lo que ya toca se queda; sigue la falange siguiente
    # ---- El pulgar da la vuelta por el otro lado y se apoya encima del índice ----
    h.solve(loc); top = ((np.vstack([h.p["Index2"], h.p["Index3"], h.tip("Index3")]) - centre) @ axis).max() + .012; wrist_side = -norm(h.d - axis * (h.d @ axis)); u = norm(h.n * .86 + wrist_side * .36); goal = centre + axis * min(top, .052) + u * (BAR + .0002)
    ta = norm(h.tail["Thumb3"] - h.H["Thumb3"]); pad = norm(-h.r * .72 + h.n * .62); pad = norm(pad - ta * (pad @ ta)); m = h.V[h.main == h.names.index("Thumb3")]; t = (m - h.H["Thumb3"]) @ ta; L = t.max(); fat = np.percentile((m[(t > .45 * L) & (t < .8 * L)] - h.H["Thumb3"]) @ pad, 97); PAD = h.H["Thumb3"] + ta * L * .62 + pad * fat
    t1, t2 = (norm(h.H[b] - h.H[a]) for a, b in (("Thumb1", "Thumb2"), ("Thumb2", "Thumb3"))); bend = norm(np.cross(t2, pad)); way = np.cross(axis, u); way = way * np.sign(way @ h.d); names = ("Thumb1", "Thumb2", "Thumb3")
    def thumb(x): l = dict(loc); l["Thumb1"] = rot(t1, x[2]) @ rot(np.cross(t1, h.r), x[1]) @ rot(np.cross(t1, h.n), x[0]); l["Thumb2"] = rot(bend, x[3]); l["Thumb3"] = rot(bend, x[4]); return l
    LO, HI = np.array([-45, -45, -40, -8, -10.]), np.array([65, 50, 55, 60, 70.]); segs = [(h.p["Index1"], h.p["Index2"]), (h.p["Index2"], h.p["Index3"]), (h.p["Index3"], h.tip("Index3"))]
    def into(pts):
        """Cuánto se mete el pulgar en el índice, tomado como tres salchichas."""
        d = 1.
        for a, b in segs: e = b - a; s = np.clip((pts - a) @ e / (e @ e), 0, 1); d = min(d, np.linalg.norm(pts - a - np.outer(s, e), axis=1).min())
        return max(0, .0088 - d)
    def cost(x):
        h.solve(thumb(x)); R = h.R["Thumb3"]; at = h.p["Thumb3"] + R @ (PAD - h.H["Thumb3"]); s = h.skin(names); out = np.clip(LO - x, 0, None).sum() + np.clip(x - HI, 0, None).sum()
        return ((at - goal) @ (at - goal)) * 5e4 + (1 + R @ pad @ u) * 4 + (1 - R @ ta @ way) * 1.5 + max(0, -gap(s) - .0012) * 6000 + into(s) * 3500 + out * .6 + (np.array([.0006, .0006, .0012, .0004, .0005]) * x * x).sum() * .35
    best = None
    for start in ([20, 10, 20, 25, 20], [45, -10, 30, 40, 30], [10, 30, 40, 30, 30], [50, 20, 0, 20, 15]):
        x = np.array(start, float); fx = cost(x); st = np.full(5, 12.)
        for _ in range(150):
            for i in range(5):
                for sg in (1, -1):
                    y = x.copy(); y[i] += sg * st[i]; fy = cost(y)
                    if fy < fx: x, fx = y, fy; st[i] *= 1.25; break
                else: st[i] *= .5
            if st.max() < .05: break
        if best is None or fx < best[0]: best = (fx, x)
    loc = thumb(best[1]); h.solve(loc); print(f"[CAPSULA] {NAME}: dedos", " ".join(f"{f} {gap(h.skin([f + '1', f + '2', f + '3'])) * 1000:.1f}" for f in FINGERS), f"mm de la goma; pulgar {gap(h.skin(names)) * 1000:.1f} mm, en el índice {into(h.skin(names)) * 1000:.1f} mm, coste {best[0]:.2f}"); return centre, axis


def frame(way, pole): x = norm(np.cross(way, pole)); return np.stack([way, x, np.cross(way, x)], 1)


def capsule():
    """La cápsula horneada, con sus tres partes, colgada de un vacío."""
    root = bpy.data.objects.new("Capsula", None); bpy.context.collection.objects.link(root); m = bpy.data.materials.new("Traslado"); m.use_nodes = True; t = m.node_tree; b = next(x for x in t.nodes if x.type == "BSDF_PRINCIPLED"); d = ROOT + "/Assets/_Project/Art/Models/Traslado/Traslado_"
    i = t.nodes.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(d + "color.png"); t.links.new(i.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .45; g = bpy.data.materials.new("Vidrio"); g.use_nodes = True; k = next(x for x in g.node_tree.nodes if x.type == "BSDF_PRINCIPLED"); k.inputs["Alpha"].default_value = .1; k.inputs["Roughness"].default_value = .05
    with open(PROP + "/salida/Traslado.bin", "rb") as f:
        I = lambda: struct.unpack("<i", f.read(4))[0]
        for _ in range(I()):
            q = f.read(I()).decode(); a, c = I(), I(); p = np.frombuffer(f.read(a * 12), "<f4").reshape(-1, 3)[:, [0, 2, 1]]; f.read(a * 12); uv = np.frombuffer(f.read(a * 8), "<f4").reshape(-1, 2); tr = np.frombuffer(f.read(c * 12), "<i4").reshape(-1, 3)[:, [0, 2, 1]]
            if q not in ("Capsula", "Vidrio", "Latido"): continue
            me = bpy.data.meshes.new(q); me.from_pydata(p.tolist(), [], tr.tolist()); u = me.uv_layers.new(); u.data.foreach_set("uv", uv[tr.ravel()].ravel()); me.polygons.foreach_set("use_smooth", np.ones(c, bool)); me.materials.append(g if q == "Vidrio" else m); o = bpy.data.objects.new("Malla_" + q, me); bpy.context.collection.objects.link(o); o.parent = root
    root.rotation_euler = (0, 0, math.pi); return root                                                                                   # la chapa «NO ABRIR» mira hacia fuera


def stage(h, arm, body, bar):
    M = arm.matrix_world; B = arm.data.bones; head = lambda n: np.array((M @ B[n].head_local))
    # ---- Dónde va: bajo el pecho, separada de la ropa lo justo ----
    U, E, W = head(P + "UpperArm"), h.elbow, h.H["Hand"]; la, lb = np.linalg.norm(E - U), np.linalg.norm(W - E); k = (la + lb) / .525; z = U[2] - .315 * k
    g = {v.index: v.name for v in body.vertex_groups}; trunk = {i for i, n in g.items() if n in ("SW_Hips", "SW_Spine", "SW_Chest", "SW_Neck", "SW_LeftUpperLeg", "SW_RightUpperLeg")}; co = np.array([(M.to_3x3() @ v.co) if False else body.matrix_world @ v.co for v in body.data.vertices]); own = np.array([sum(e.weight for e in v.groups if e.group in trunk) > .5 for v in body.data.vertices])
    t_ = co[own & (np.abs(co[:, 0]) < .235)]; dz = np.abs(t_[:, 2] - z); inside = dz < RADIUS + .015; y = (t_[inside, 1] + np.sqrt(np.maximum(0, RADIUS ** 2 - np.minimum(dz[inside], RADIUS) ** 2))).max() + .010; at = np.array([0, y, z])
    # ---- La mano: la barra, vertical; la palma, hacia dentro ----
    centre, axis = bar; S = np.stack([axis, h.n, np.cross(axis, h.n)], 1); to = np.stack([(0, 0, 1), (1, 0, 0), np.cross((0, 0, 1), (1, 0, 0))], 1).astype(float) @ S.T; hold = at + np.array([-GRIP_X, 0, -.004]); base = to
    def arm_for(turn):
        """La barra es redonda: la mano gira a su alrededor hasta quedar en línea con el antebrazo."""
        to = rot((0, 0, 1), -turn) @ base; hand = to @ (h.p["Hand"] - centre) + hold
        d = hand - U; D = np.linalg.norm(d); n = d / D; pole = np.array([-.62, -.42, -.55]); bend = norm(pole - n * (pole @ n)); reach = D / (la + lb); D = min(D, (la + lb) * .995); c = (la * la + D * D - lb * lb) / (2 * la * D); elbow = U + n * la * c + bend * la * math.sqrt(max(0, 1 - c * c)); f1 = norm(hand - elbow); return math.degrees(math.acos(np.clip(to @ h.d @ f1, -1, 1))), to, hand, elbow, bend, f1, reach
    turned = min(range(0, 33, 2), key=lambda g_: arm_for(g_)[0]); wrist, to, hand, elbow, bend, f1, reach = arm_for(turned); move = lambda p: to @ (p - centre) + hold
    rest = np.array([0, -1., 0]); u0, f0, u1 = norm(E - U), norm(W - E), norm(elbow - U); Ru = frame(u1, bend) @ frame(u0, rest).T; Rf = frame(f1, bend) @ frame(f0, rest).T
    twist = Matrix((to @ Rf.T).tolist()).to_quaternion(); ang = 2 * math.atan2(np.array(twist)[1:] @ f1, twist.w); ang = (ang + math.pi) % (2 * math.pi) - math.pi; Rf = rot(f1, math.degrees(ang) * .8) @ Rf
    print(f"[CAPSULA] {NAME}: altura {at[2]:.3f}, delante {at[1]:.3f}, brazo al {reach * 100:.0f} %, codo {math.degrees(math.acos(np.clip(u1 @ f1, -1, 1))):.0f}°, muñeca {wrist:.0f}° (mano girada {turned}°), giro del antebrazo {math.degrees(ang):.0f}°")
    G = {"UpperArm": (Ru, U), "LowerArm": (Rf, elbow), "Hand": (to, hand)}
    for n_ in h.names[1:]: G[n_] = (to @ h.R[n_], move(h.p[n_]))
    act = bpy.data.actions.new("Capsula"); act.use_fake_user = True; arm.animation_data_create(); arm.animation_data.action = act; pb = arm.pose.bones; cap = capsule(); cap.location = at
    def put(name, R, p):
        b = pb[name]; r = (M @ b.bone.matrix_local).to_quaternion().to_matrix(); b.rotation_mode = "QUATERNION"; b.matrix = M.inverted() @ (Matrix.Translation(Vector(p)) @ (Matrix(R.tolist()) @ r).to_4x4()); bpy.context.view_layer.update(); b.scale = (1, 1, 1)
    for n_ in ["UpperArm", "LowerArm", "Hand"] + h.names[1:]:
        R, p = G[n_]; put(P + n_, R, p); put("SW_Right" + n_, flip(R), MIRROR @ p)
    bpy.context.view_layer.update(); con = cap.constraints.new("CHILD_OF"); con.target = arm; con.subtarget = "SW_Chest"; con.inverse_matrix = (M @ pb["SW_Chest"].matrix).inverted()
    for b_, deg in (("SW_Spine", LEAN * .5), ("SW_Chest", LEAN * .5), ("SW_Neck", -LEAN * .6)):                                                       # la espalda, hacia atrás por el peso
        b = pb[b_]; b.rotation_mode = "QUATERNION"; h_ = M @ b.head; b.matrix = M.inverted() @ Matrix.Translation(h_) @ Matrix.Rotation(math.radians(deg), 4, "X") @ Matrix.Translation(-h_) @ M @ b.matrix; bpy.context.view_layer.update()
    for b in pb:
        if b.rotation_mode == "QUATERNION": [b.keyframe_insert(k_, frame=1) for k_ in ("location", "rotation_quaternion")]
    bpy.context.view_layer.update()


def photos():
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "OPTIX"; p.get_devices()
    for x in p.devices: x.use = x.type == "OPTIX"
    sc.cycles.device = "GPU"; sc.cycles.samples = 24; sc.cycles.use_denoising = True; w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (.35, .4, .46, 1); bg.inputs[1].default_value = .7
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); cap = bpy.data.objects["Capsula"]; C = cap.matrix_world.translation.copy(); eye = arm.matrix_world @ arm.pose.bones["SW_Head"].head + Vector((0, .10, .085)); c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera = c; c.data.clip_start = .03; tmp = []
    def lamp(q, e, s): l = bpy.data.lights.new("l", "AREA"); l.energy = e; l.size = s; o = bpy.data.objects.new("l", l); sc.collection.objects.link(o); o.location = q; o.rotation_euler = (C - Vector(q)).to_track_quat("-Z", "Y").to_euler(); tmp.append(o)
    lamp((-1.2, 1.6, 2.3), 60, .6); lamp((1.5, 1.0, 1.5), 22, .6); lamp((.4, -1.5, 2.2), 30, .6); mid = C + Vector((0, -.12, .12))
    for n, q, to, lens, size in (("1frente", C + Vector((-.55, 1.75, .35)), mid, 50, (460, 560)), ("2lado", C + Vector((-1.75, .15, .25)), mid, 50, (460, 560)), ("3mano", C + Vector((-.62, .22, .16)), C + Vector((-.25, -.02, 0)), 50, (460, 560)), ("4yo", eye, eye + Vector((0, 1, -.36)), 18, (700, 560))):
        sc.render.resolution_x, sc.render.resolution_y = size; c.data.lens = lens; c.location = q; c.rotation_euler = (to - q).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = f"{ROOT}/BuildLogs/Traslado/postura/{NAME}_{n}.png"; bpy.ops.render.render(write_still=True)
    [bpy.data.objects.remove(o) for o in tmp + [c]]


def export():
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); bpy.context.scene.frame_set(1); bpy.context.view_layer.update(); M = arm.matrix_world; pb = arm.pose.bones; cap = bpy.data.objects["Capsula"].matrix_world
    v = lambda p: [round(x, 6) for x in (p.x, p.z, p.y)]
    def q(m): k = m.to_quaternion(); return [round(x, 7) for x in (-k.x, -k.z, -k.y, k.w)]
    delta = lambda n: (M @ pb[n].matrix).to_quaternion().to_matrix() @ (M @ arm.data.bones[n].matrix_local).to_quaternion().to_matrix().inverted()
    chest = delta("SW_Chest"); order, turns = [], []
    for s in ("SW_Left", "SW_Right"):
        chain = [("UpperArm", "SW_Chest"), ("LowerArm", s + "UpperArm"), ("Hand", s + "LowerArm")] + [(f + str(i), s + ("Hand" if i == 1 else f + str(i - 1))) for f in FINGERS + ("Thumb",) for i in (1, 2, 3)]
        for n, parent in chain: order.append(s + n); turns += q(delta(parent).inverted() @ delta(s + n))
    data = dict(capsule=v(chest.inverted() @ (cap.translation - M @ pb["SW_Chest"].head)), turn=q(chest.inverted() @ cap.to_quaternion().to_matrix()), lean=LEAN, bones=order, turns=turns); os.makedirs(OUT + "/salida", exist_ok=True); json.dump(data, open(f"{OUT}/salida/Capsula_{NAME}.json", "w"), indent=0); print("[CAPSULA] exportado", NAME, "cápsula a", data["capsule"])


if MODE == "posar":
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f"{CH}/CH_{NAME}.fbx"); arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); body = bpy.data.objects["Body_LOD0"]
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o not in (body, bpy.data.objects.get("Accent")): bpy.data.objects.remove(o)
    textures(); h = Hand(arm, body); off = max(np.linalg.norm(np.array(arm.data.bones["SW_Left" + n].head_local) * [-1, 1, 1] - np.array(arm.data.bones["SW_Right" + n].head_local)) for n in ("UpperArm", "LowerArm", "Hand", "Index2", "Thumb2")); print(f"[CAPSULA] {NAME}: diferencia entre lados {off:.5f}")
    stage(h, arm, body, fist(h))
    if SHOTS: os.makedirs(ROOT + "/BuildLogs/Traslado/postura", exist_ok=True); photos()
    os.makedirs(OUT, exist_ok=True); bpy.data.orphans_purge(do_recursive=True)
    for i in bpy.data.images:
        if i.filepath: i.filepath = bpy.path.relpath(bpy.path.abspath(i.filepath), start=OUT)
    bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/Capsula_{NAME}.blend", compress=True)
export()
