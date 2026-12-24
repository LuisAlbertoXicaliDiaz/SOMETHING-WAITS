"""Sujetos de los tubos (usuario, 2026-12-23): cuerpos demacrados, vendados y enchufados, con ojos y boca cosidos.
Parten del maniquí humano del proyecto (Maniqui_Hombre.blend). Dos sujetos (A calvo, B con pelo largo), cada uno dormido y despierto.
  blender -b --python sujetos.py -- todo [A|B]  -> hornea, exporta y saca láminas en BuildLogs/Tubos (ver: sin hornear)
  Resultado:  -> texturas en Assets/_Project/Art/Creatures/Tubos y mallas en juego/*.bytes (las lee PropMesh.Import al generar el mapa)
Coordenadas de Blender: +X izquierda del cuerpo, -Y de frente, Z arriba; el eje del tubo pasa por x = y = 0 y el suelo es z = 0."""
import bpy, sys, os, math
import numpy as np
from mathutils import Vector, Matrix
HERE = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/"); P = os.path.abspath(HERE + "/../../..").replace("\\", "/")
sys.path.insert(0, HERE + "/../Rediseno")
from util import *                                    # V, setV, N, ss, tubes, horror, light, camera, world, render, reset...
ARGS = sys.argv[sys.argv.index("--") + 1:]; MODE = ARGS[0]; ONLY = ARGS[1:]
OUT = P + "/BuildLogs/Tubos/"; ART = P + "/Assets/_Project/Art/Creatures/Tubos/"; GAME = P + "/ArtSource/Creatures/Tubos/juego/"   # util redefine HERE
os.makedirs(OUT, exist_ok=True)
SIZE, SCALE = 2048, 0.90
rng = np.random.default_rng(23)
MOUTH, EYE, JAW = np.array([0, -.085, 1.637]), np.array([.033, -.068, 1.709]), np.array([0, .005, 1.665])
g3 = lambda v, c, r: np.exp(-(((v - np.asarray(c)) / np.asarray(r)) ** 2).sum(1))


def bones_of(a): return {b.name: (np.array(b.head_local), np.array(b.tail_local)) for b in a.data.bones}


def weights(o):
    names = [g.name for g in o.vertex_groups]; w = np.zeros((len(o.data.vertices), len(names)))
    for v in o.data.vertices:
        for g in v.groups: w[v.index, g.group] = g.weight
    return names, w / np.maximum(w.sum(1, keepdims=True), 1e-9)


# mitad del hueso, extremos (rodillas y codos quedan nudosos)
THIN = dict(UpperArm=(.50, .66), LowerArm=(.56, .72), Hand=(.86, .86), Index=(.78, .90), Fingers=(.78, .90), Thumb=(.78, .90), Shoulder=(.62, .66),
            UpperLeg=(.50, .64), LowerLeg=(.54, .74), Foot=(.86, .90), Toes=(.9, .9), Hips=(.76, .80), Spine=(.66, .72), Chest=(.80, .76), Neck=(.60, .66), Head=(.97, .97))


def starve(v, names, w, B):
    out = np.zeros_like(v)
    for j, n in enumerate(names):
        k = next((x for t, x in THIN.items() if t in n), None)
        q = v.copy()
        if k and n in B:
            a, b = B[n]; d = b - a; L = np.linalg.norm(d); d = d / L
            if n in ("SW_Hips", "SW_Spine", "SW_Chest", "SW_Neck", "SW_Head"): a = np.array([0, a[1], a[2]]); d = np.array([0, 0, 1.])
            t = (v - a) @ d; c = a + d * t[:, None]; e = np.abs(np.clip(t / L, 0, 1) * 2 - 1) ** 3
            q = c + (v - c) * (k[0] + (k[1] - k[0]) * e)[:, None]
        for side, s in (("Left", 1), ("Right", -1)):            # hombros estrechos
            if side in n and not any(x in n for x in ("Leg", "Foot", "Toes")): q[:, 0] -= s * (.022 if "Shoulder" in n else .036)
        out += q * w[:, j:j + 1]
    return out


def flesh(v, n, who):
    """Relieve del cuerpo en reposo: costillas, clavículas, espinazo, cuencas, mejillas y sienes hundidas."""
    d = np.zeros(len(v)); x, y, z = v.T; ax = np.abs(x)
    front = ss(.02, -.05, y); torso = ss(.215, .165, ax)
    ribs = (z - 1.300 + .34 * (y + .02) * -1 * 0 + .30 * ax + .22 * (y - .05)) / .034
    zone = ss(1.10, 1.17, z) * ss(1.405, 1.36, z) * torso * ss(.012, .040, ax) * (1 - .55 * ss(.03, .10, y))
    d += zone * (.0052 * np.cos(ribs * 2 * np.pi) - .0030)
    d -= .016 * g3(v, (0, -.07, 1.105), (.085, .06, .055))                                   # vientre hundido bajo las costillas
    d += .009 * ss(.016, .004, np.abs(z - (1.452 + .05 * ax))) * ss(.015, .04, ax) * ss(.17, .13, ax) * ss(.03, -.01, y)   # clavículas
    d -= .009 * g3(np.c_[ax, y, z], (.075, -.02, 1.475), (.045, .05, .017))                  # hueco de encima
    back = ss(.05, .09, y) * ss(.030, .008, ax) * ss(.95, 1.0, z) * ss(1.58, 1.52, z)
    d += back * (.0060 + .0065 * np.cos(z / .036 * 2 * np.pi))
    d += .010 * g3(np.c_[ax, y, z], (.098, .11, 1.35), (.045, .05, .07))                     # omóplatos
    d += .010 * g3(np.c_[ax, y, z], (.100, -.045, 1.035), (.026, .04, .030))                 # caderas
    # Cabeza
    a = np.c_[ax, y, z]
    d -= .0135 * g3(a, (.034, -.085, 1.711), (.019, .03, .0125))                             # cuencas
    d -= .0085 * g3(a, (.050, -.055, 1.652), (.017, .035, .024))                             # mejillas
    d -= .0060 * g3(a, (.066, -.035, 1.730), (.020, .030, .026))                             # sienes
    d += .0045 * g3(a, (.052, -.065, 1.688), (.016, .025, .0075))                            # pómulos
    d += .0040 * g3(a, (.030, -.100, 1.728), (.022, .020, .006))                             # arco de las cejas
    if who == "A": d += .0024 * ss(.0045, .001, np.abs(x - .018 - .03 * (y + .02))) * ss(1.765, 1.785, z)   # cicatriz del cráneo
    return v + n * d[:, None]


def gape(v, k):
    """Abre la mandíbula: gira lo de abajo, estira las comisuras y hunde lo que queda en medio."""
    x, y, z = v.T; ax = np.abs(x)
    face = ss(.045, .010, y) * ss(1.545, 1.575, z)
    line = 1.637 - .10 * np.maximum(ax - .030, 0)
    low = ss(line + .0010, line - .0035, z) * face * ss(.078, .055, ax)
    an = math.radians(31) * k * low; c, s = np.cos(an), np.sin(an); dy, dz = y - JAW[1], z - JAW[2]
    q = v.copy(); q[:, 1] = JAW[1] + dy * c - dz * s * 1.0; q[:, 2] = JAW[2] + dy * s + dz * c
    q[:, 2] -= .020 * k * low * ss(.05, .0, ax); q[:, 1] -= .004 * k * low
    q[:, 0] *= 1 - .16 * k * low * ss(1.60, 1.63, z)
    up = ss(1.6375, 1.642, z) * g3(v, (0, -.095, 1.644), (.024, .05, .007)); q[:, 2] += .0075 * k * up
    return q


def jaw_hole(v): return g3(np.c_[v[:, 0], np.zeros(len(v)), v[:, 2]], (0, 0, 1.637), (.024, 1, .0032)) * ss(-.06, -.08, v[:, 1])


def load(who):
    bpy.ops.wm.open_mainfile(filepath=P + "/ArtSource/Prototypes/Esqueletos/Maniqui_Hombre.blend")
    o, a = bpy.data.objects["Body"], bpy.data.objects["Armature"]; bpy.data.objects.remove(bpy.data.objects["Accent"])
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index > 0], context="FACES"); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(o.data); bm.free()
    for m in list(o.modifiers): o.modifiers.remove(m)
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    return o, a


def subdivide(o, n):
    m = o.modifiers.new("s", "SUBSURF"); m.levels = m.render_levels = n; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="s")


def aim(a, name, d, twist=0):
    pb = a.pose.bones["SW_" + name]; bpy.context.view_layer.update(); M = pb.matrix.copy(); y = M.to_3x3() @ Vector((0, 1, 0))
    R = Matrix.Rotation(math.radians(twist), 3, Vector(d).normalized()) @ y.rotation_difference(Vector(d)).to_matrix()
    N_ = (R @ M.to_3x3()).to_4x4(); N_.translation = M.translation; pb.matrix = N_; bpy.context.view_layer.update()


def curl(a, side, amount, spread=0):
    for f in ("Index", "Fingers", "Thumb"):
        for i in (1, 2, 3):
            pb = a.pose.bones[f"SW_{side}{f}{i}"]; pb.rotation_mode = "XYZ"; pb.rotation_euler = (math.radians(amount * (.6 if f == "Thumb" else 1) * (1.15 if i > 1 else .8)), 0, math.radians(spread if i == 1 and f == "Index" else 0))


def pose(a, who, awake):
    m = -1 if who == "B" else 1                                                                # B, en espejo
    def A(name, d, tw=0):
        if m < 0:
            name = name.replace("Left", "#").replace("Right", "Left").replace("#", "Right"); d = (-d[0], d[1], d[2]); tw = -tw
        aim(a, name, d, tw)
    L, R = ("Left", "Right") if m > 0 else ("Right", "Left")
    if not awake:
        A("Hips", (0, .10, 1)); A("Spine", (.03, -.12, 1)); A("Chest", (.02, -.30, 1)); A("Neck", (.05, -.62, .8)); A("Head", (.16, -.62, .80), 6)
        A("LeftUpperLeg", (.20, -.88, -.10)); A("LeftLowerLeg", (-.12, .28, -.95)); A("LeftFoot", (.0, -.30, -.95))
        A("RightUpperLeg", (-.16, -.80, -.42)); A("RightLowerLeg", (.05, .52, -.85)); A("RightFoot", (.0, -.18, -.98))
        A("LeftUpperArm", (.30, -.22, -.92)); A("LeftLowerArm", (-.60, -.62, .52)); A("LeftHand", (-.55, -.10, .80), 30)
        A("RightUpperArm", (-.34, -.10, -.93)); A("RightLowerArm", (.42, -.86, -.05)); A("RightHand", (.50, -.50, -.70), -25)
        curl(a, L, 16); curl(a, R, 24)
    else:
        A("Hips", (0, -.16, 1)); A("Spine", (0, -.34, 1)); A("Chest", (0, -.50, 1)); A("Neck", (0, -.85, .62)); A("Head", (.06, .06, 1), 0)
        A("LeftUpperLeg", (.24, -.80, -.42)); A("LeftLowerLeg", (-.05, .66, -.72)); A("LeftFoot", (.05, -.05, -1))
        A("RightUpperLeg", (-.20, -.62, -.66)); A("RightLowerLeg", (.04, .74, -.62)); A("RightFoot", (0, .10, -1))
        A("LeftUpperArm", (.42, -.36, -.62)); A("LeftLowerArm", (-.10, -.52, .85)); A("LeftHand", (.06, -.05, 1), 0)
        A("RightUpperArm", (-.52, -.44, -.10)); A("RightLowerArm", (.30, -.40, .92)); A("RightHand", (-.05, -.03, 1), 0)
        curl(a, L, 5); curl(a, R, 7)


def frames(a):
    """Matriz de cada hueso, de reposo a postura."""
    bpy.context.view_layer.update(); return {b.name: np.array(b.matrix @ b.bone.matrix_local.inverted()) for b in a.pose.bones}


def skin(v, names, w, F, B):
    out = np.zeros_like(v)
    for j, n in enumerate(names):
        if n not in F: continue
        s = 1 if "Left" in n else -1 if "Right" in n else 0; off = np.zeros(3)
        if s and not any(x in n for x in ("Leg", "Foot", "Toes")): off[0] = s * (.022 if "Shoulder" in n else .036)   # el hombro se estrechó: el hueso también
        M = F[n]; q = (v + off) @ M[:3, :3].T + M[:3, 3]
        if off[0]: q = q - (F["SW_Chest"][:3, :3] @ off)
        out += q * w[:, j:j + 1]
    return out


def plain_mat(name, col, rough=.5, **k): return mat(name, col, rough, **k)


def add(name, v, f, m, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata([list(map(float, p)) for p in v], [], [tuple(map(int, t)) for t in f]); me.polygons.foreach_set("use_smooth", np.full(len(f), smooth)); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); o.data.materials.append(m); return o


def smooth_path(pts, n=26):
    p = np.asarray(pts, float); c = np.r_[[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]]; out = []
    for i in range(len(p) - 1):
        for t in np.linspace(0, 1, max(2, n // (len(p) - 1)), endpoint=False):
            a, b, q, d = c[i:i + 4]; out.append(.5 * (2 * b + (q - a) * t + (2 * a - 5 * b + 4 * q - d) * t * t + (3 * b - a - 3 * q + d) * t ** 3))
    return np.array(out + [p[-1]])


GAUZE = dict(A=("LowerArmL", "ShinR"), B=("Chest", "ShinL"))


def masks(v, names, w, who):
    """Vendas (0-1) y amoratado de manos y pies, en reposo."""
    x, y, z = v.T; pick = lambda *t: w[:, [i for i, n in enumerate(names) if any(q in n for q in t)]].sum(1)
    arm = pick("Arm", "Hand", "Index", "Fingers", "Thumb", "Shoulder"); wav = .007 * np.sin(np.arctan2(y, x) * 3) + .004 * np.sin(np.arctan2(y, x) * 7 + 1)
    g = ss(.800, .806, z + wav) * ss(1.072, 1.066, z + wav) * (arm < .3)                       # siempre tapado de la cintura al muslo
    if "Chest" in GAUZE[who]: g = np.maximum(g, ss(1.235, 1.241, z + wav) * ss(1.425, 1.419, z + wav) * (arm < .55))
    for tag, s in (("ShinL", 1), ("ShinR", -1)):
        if tag in GAUZE[who]: g = np.maximum(g, ss(.24, .246, z + wav) * ss(.42, .414, z + wav) * (x * s > 0) * (arm < .3))
    if "LowerArmL" in GAUZE[who]: g = np.maximum(g, ss(1.115, 1.121, z + wav) * ss(1.262, 1.256, z + wav) * (x > .2) * (arm > .5))
    return g, np.clip(pick("Hand", "Index", "Fingers", "Thumb") * ss(1.12, 1.0, z) + pick("Foot", "Toes") + .6 * ss(.42, .12, z), 0, 1)


def wrap(v, n, g):
    """Vueltas de venda: cada una monta un poco sobre la anterior."""
    a = np.arctan2(v[:, 1], v[:, 0]); k = (v[:, 2] / .034 + .35 * np.sin(a) + .12 * np.sin(2 * a + v[:, 2] * 40)) % 1
    return v + n * (g * (.0042 + .0040 * k * ss(1, .90, k)))[:, None]


def rest_body(who, level):
    """Cuerpo en reposo, ya demacrado y vendado."""
    o, a = load(who); B = bones_of(a); subdivide(o, level)
    names, w = weights(o); r = starve(V(o), names, w, B); setV(o, r); r = flesh(r, N(o), who); setV(o, r)
    g, liv = masks(r, names, w, who); setV(o, wrap(r, N(o), g)); return o, a, B, names, w, g, liv


def low_body(who, tris=26000):
    o, a, B, names, w, g, liv = rest_body(who, 1)
    vg = o.vertex_groups.new(name="cuidado"); v = V(o)
    for i in np.flatnonzero(v[:, 2] > 1.56): vg.add([int(i)], 1.0 if g3(v[i:i + 1], (0, -.09, 1.66), (.07, .08, .09))[0] > .3 else .6, "REPLACE")
    n = sum(len(p.vertices) - 2 for p in o.data.polygons); m = o.modifiers.new("d", "DECIMATE"); m.ratio = tris / n; m.vertex_group = "cuidado"; m.invert_vertex_group = True; m.vertex_group_factor = 3; m.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="d"); o.vertex_groups.remove(o.vertex_groups["cuidado"])
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name="UVMap"); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.004, area_weight=.2); bpy.ops.object.mode_set(mode="OBJECT")
    o.data.polygons.foreach_set("use_smooth", np.ones(len(o.data.polygons), bool)); return o, a, B


PORT = dict(A=[(0, -.052, 1.120), (.045, .100, 1.440), (-.045, .100, 1.440)], B=[(0, -.052, 1.120), (0, .108, 1.400), (-.060, -.060, 1.455)])


def skin_shader(o, who, g, liv):
    """Piel de alguien que lleva meses en líquido: cerosa, con venas, moratones, cuencas negras y heridas en los enchufes."""
    c = o.data.color_attributes.new("masas", "FLOAT_COLOR", "POINT"); c.data.foreach_set("color", np.c_[g, liv, liv * 0, liv * 0 + 1].astype(np.float32).ravel())
    col = dict(A=(.590, .560, .505), B=(.545, .560, .545))[who]; o["info"] = [str(x) for x in ("0", "piel", "", "", "", "", *col, 1, 0, 0, 0, .35, 0, 0, 0, 1, 1)]
    dark, sore, purple = (.055, .030, .038), (.200, .022, .018), (.135, .055, .095)
    spots = [((s * .034, -.080, 1.711), .034, dark, .85) for s in (1, -1)] + [((0, -.090, 1.637), .040, sore, .55), ((0, -.09, 1.690), .030, purple, .25)] + [(p, .040, sore, .8) for p in PORT[who]]
    spots += [((.09, -.03, 1.33), .10, purple, .45), ((-.10, .06, 1.22), .12, purple, .4), ((.12, .02, .55), .10, purple, .5), ((-.12, -.02, .50), .09, purple, .45)]
    if who == "B": spots.append(((0, .045, 1.800), .115, (.020, .018, .020), .95))              # cuero cabelludo
    m = horror(o, sat=1., val=.95, veins=.85, vscale=17, vcol=(.040, .030, .085), blood=.0, wet=0, sss=0, bump=.32, grain=170, ao=1., spots=spots)
    t = m.node_tree; b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); L = t.links.new; n = t.nodes.new
    at = n("ShaderNodeAttribute"); at.attribute_name = "masas"; sp = n("ShaderNodeSeparateColor"); L(at.outputs["Color"], sp.inputs[0])
    def mix(a, c, f):
        x = n("ShaderNodeMix"); x.data_type = "RGBA"; L(f, x.inputs[0])
        for i, z in ((6, a), (7, c)):
            if hasattr(z, "is_output"): L(z, x.inputs[i])
            else: x.inputs[i].default_value = z
        return x.outputs[2]
    half = n("ShaderNodeMath"); half.operation = "MULTIPLY"; half.inputs[1].default_value = .72; L(sp.outputs[1], half.inputs[0])
    out = mix(b.inputs["Base Color"].links[0].from_socket, (.150, .062, .100, 1), half.outputs[0])
    g_ = n("ShaderNodeTexCoord"); no = n("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = 6; no.inputs["Detail"].default_value = 9; L(g_.outputs["Object"], no.inputs["Vector"])
    ra = n("ShaderNodeValToRGB"); e = ra.color_ramp.elements; e[0].position = .36; e[0].color = (.46, .43, .35, 1); e[1].position = .64; e[1].color = (.30, .22, .13, 1); x = e.new(.74); x.color = (.13, .035, .022, 1); L(no.outputs[0], ra.inputs[0])
    ao = n("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value = .008; ao.samples = 12; mu = n("ShaderNodeMix"); mu.data_type = "RGBA"; mu.blend_type = "MULTIPLY"; mu.inputs[0].default_value = 1; L(ra.outputs[0], mu.inputs[6]); L(ao.outputs["Color"], mu.inputs[7])
    out = mix(out, mu.outputs[2], sp.outputs[0]); em = n("ShaderNodeEmission"); L(out, em.inputs[0]); mo = next(q for q in t.nodes if q.type == "OUTPUT_MATERIAL"); return m, em, b, mo


def bake(who):
    low, a, B = low_body(who); names_keep = [low.name]; me = low.data.copy(); me.name = "bajo"; path = OUT + f"bajo_{who}.blend"
    bpy.data.libraries.write(path, {low}); high, a2, B2, names, w, g, liv = rest_body(who, 3); high.name = "Alto"; high.matrix_world = Matrix(); high.parent = None
    m, em, b, mo = skin_shader(high, who, g, liv)
    with bpy.data.libraries.load(path) as (src, dst): dst.objects = src.objects
    low = dst.objects[0]; low.parent = None; low.matrix_world = Matrix(); bpy.context.collection.objects.link(low); low.data.materials.clear(); lm = bpy.data.materials.new("bajo"); lm.use_nodes = True; low.data.materials.append(lm); tex = lm.node_tree.nodes.new("ShaderNodeTexImage"); lm.node_tree.nodes.active = tex
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 24
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices(); [setattr(d, "use", d.type == "OPTIX") for d in pr.devices]; sc.cycles.device = "GPU"
    except Exception as e: print("sin GPU", e)
    for q in bpy.context.selected_objects: q.select_set(False)
    high.select_set(True); low.select_set(True); bpy.context.view_layer.objects.active = low; sc.render.bake.use_selected_to_active = True; sc.render.bake.cage_extrusion = .006; sc.render.bake.max_ray_distance = .014; sc.render.bake.margin = 12
    os.makedirs(ART, exist_ok=True)
    for kind, out in (("EMIT", em.outputs[0]), ("NORMAL", b.outputs[0])):
        im = bpy.data.images.new(kind, SIZE, SIZE, float_buffer=False); tex.image = im
        if kind == "NORMAL": im.colorspace_settings.name = "Non-Color"
        m.node_tree.links.new(out, mo.inputs[0]); bpy.ops.object.bake(type=kind); im.filepath_raw = ART + f"tubo_{who}_{'color' if kind == 'EMIT' else 'normal'}.png"; im.file_format = "PNG"; im.save(); print("[TUBO] horneado", who, kind)


def build(who, awake):
    """El cuerpo ligero en su postura, con hilos, dientes, enchufes, tubos y pelo. Devuelve los objetos; el material dice el nombre en Unity."""
    bpy.ops.wm.open_mainfile(filepath=P + "/ArtSource/Prototypes/Esqueletos/Maniqui_Hombre.blend"); a = bpy.data.objects["Armature"]; B = bones_of(a)
    for q in ("Body", "Accent"): bpy.data.objects.remove(bpy.data.objects[q])
    with bpy.data.libraries.load(OUT + f"bajo_{who}.blend") as (src, dst): dst.objects = src.objects
    o = dst.objects[0]; bpy.context.collection.objects.link(o); names, w = weights(o); r = V(o); T = tree(o)
    pose(a, who, awake); F = frames(a); q = gape(r, 1) if awake else r
    solo = np.eye(len(names)); at = lambda n, p: skin(np.atleast_2d(np.asarray(p, float)), names, solo[[names.index(n)] * len(np.atleast_2d(p))], F, B)
    v = skin(q, names, w, F, B); hip = v[(r[:, 2] > .95) & (r[:, 2] < 1.05) & (np.abs(r[:, 0]) < .12)].mean(0)
    want = np.array([0, .115, 1.16]) if not awake else np.array([0, .205, 1.20]); place = lambda p: (np.asarray(p) - hip) * SCALE + want
    H = lambda p: place(at("SW_Head", p)); C = lambda p: place(at("SW_Chest", p)); v = place(v)
    if awake:                                                                                  # la boca se abre de verdad: fuera lo que se ha estirado entre los labios
        import bmesh
        bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); kill = []
        for f in bm.faces:
            i = [x.index for x in f.verts]; c = r[i].mean(0)
            if c[1] < -.05 and abs(c[0]) < .034 and abs(c[2] - 1.637) < .012:
                e0 = max(np.linalg.norm(r[i[k]] - r[i[k - 1]]) for k in range(len(i))); e1 = max(np.linalg.norm(q[i[k]] - q[i[k - 1]]) for k in range(len(i)))
                if e1 > e0 * 2.2 + .004: kill.append(f)
        for x, p in zip(bm.verts, v): x.co = p
        bmesh.ops.delete(bm, geom=kill, context="FACES"); bm.to_mesh(o.data); bm.free(); o.data.update(); print("[TUBO] caras de la boca fuera:", len(kill))
    else: setV(o, v)
    o.parent = None; o.matrix_world = Matrix(); o.name = "Cuerpo"; o.data.materials.clear(); piel = mat("TuboPiel_" + who, (.6, .6, .55)); o.data.materials.append(piel); bpy.data.objects.remove(a)
    U = {n: mat(n, c, rg) for n, c, rg in (("Rubber", (.015, .015, .016), .5), ("MetalBare", (.5, .5, .5), .3), ("GuestTooth", (.62, .55, .38), .3), ("GuestThroat", (.045, .006, .006), .4), ("GuestHair", (.010, .009, .010), .45), ("TuboOjo", (.56, .54, .47), .1), ("TuboIris", (.20, .25, .26), .1), ("GuestPupil", (.004, .004, .004), .1), ("TuboHilo", (.012, .010, .010), .7), ("TuboSangre", (.16, .008, .010), .25), ("TuboCarne", (.17, .035, .035), .35), ("TuboParpado", (.155, .098, .110), .5))}
    objs = [o]
    def face(x, z, lift=.0008):
        h = T.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))[0]; return np.array([x, (h.y if h else -.09) - lift, z])
    def jaw(p):
        p = np.atleast_2d(np.asarray(p, float)); an = math.radians(31); dy, dz = p[:, 1] - JAW[1], p[:, 2] - JAW[2]; k = ss(.05, 0, np.abs(p[:, 0]))
        return np.c_[p[:, 0] * .84, JAW[1] + dy * math.cos(an) - dz * math.sin(an) - .004, JAW[2] + dy * math.sin(an) + dz * math.cos(an) - .020 * k]
    thread, wound = [], []
    for s in (1, -1):
        c = np.array([s * EYE[0], -.0585, EYE[2] + .001])
        if awake:
            eye = H(c + [0, .0012, 0])[0]; objs.append(orb("Ojo", eye, .0142 * SCALE, U["TuboOjo"])); look = H(c + [0, -1, 0])[0] - H(c)[0]; look /= np.linalg.norm(look); toward = look + np.array([-s * .16, 0, .05 if s > 0 else -.03]); toward /= np.linalg.norm(toward)
            objs.append(orb("Iris", eye + toward * .0100 * SCALE, .0051 * SCALE, U["TuboIris"])); objs.append(orb("Pupila", eye + toward * .0137 * SCALE, .0020 * SCALE, U["GuestPupil"]))
            for k in range(4): x0 = c[0] + (k - 1.5) * .0075; b0 = face(x0, c[2] + .011); thread.append((H(smooth_path([b0, b0 + [.001, -.003, -.005], b0 + [rng.uniform(-.004, .004), -.002, -.014 - .006 * rng.random()]], 8)), .00055))
        else:
            objs.append(orb("Parpado", H(c + [0, -.0035, 0])[0], .0168 * SCALE, U["TuboParpado"])); lid = lambda x, z: np.array([x, c[1] - .0035 - math.sqrt(max(.0173 ** 2 - (x - c[0]) ** 2 - (z - c[2]) ** 2, 1e-6)), z])
            thread.append((H([lid(c[0] + t * .0145, c[2] - .0020 - .0030 * (1 - t * t)) for t in np.linspace(-1, 1, 13)]), .0006))
            for k in range(6): x0 = c[0] + (k - 2.5) * .0047; dz = rng.uniform(.0036, .0050); thread.append((H([lid(x0 + (j * .4 - .2) * .003, c[2] - .0042 + j * dz) for j in np.linspace(-1, 1, 5)]), .00062))
    if awake:
        cav = orb("Garganta", H([0, -.048, 1.610])[0], 1, U["GuestThroat"], (.0255, .040, .041)); import bmesh; bm = bmesh.new(); bm.from_mesh(cav.data)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().y < -.35], context="FACES"); bmesh.ops.reverse_faces(bm, faces=bm.faces); bm.to_mesh(cav.data); bm.free(); objs.append(cav)   # hueca: se ve por dentro
        for up in (True, False):
            for k in range(11):
                an = math.radians(-70 + 14 * k); base = np.array([.0215 * math.sin(an), -.058 - .029 * math.cos(an), 1.6415 if up else 1.6335]); long = (.0105 if up else .0090) * (1.35 if k in (3, 7) else 1) * rng.uniform(.75, 1.15)
                tip = base + [rng.uniform(-.0015, .0015), .001, -long if up else long]; pts = np.array([base + [0, 0, .004 if up else -.004], (base + tip) / 2, tip]); thread_ = (H(pts) if up else H(jaw(pts)), np.array([.0026, .0023, .0008]) * 1.0); wound.append((*thread_, "GuestTooth"))
        tongue = smooth_path([(0, -.024, 1.616), (0, -.044, 1.627), (.002, -.064, 1.6275), (.004, -.079, 1.619)], 12); wound.append((H(jaw(tongue)), np.linspace(.013, .0075, len(tongue)), "TuboCarne"))
        for k in range(7):                                                                     # hilos rotos en los labios y babas que aún los unen
            x0 = (k - 3) * .0068; b0 = face(x0, 1.6440); thread.append((H(smooth_path([b0, b0 + [.0, -.004, -.004], b0 + [rng.uniform(-.004, .004), -.003, -.013 - .008 * rng.random()]], 8)), .0006))
            if k % 2 == 0: e = jaw(face(x0 * .9, 1.6300))[0]; wound.append((H(smooth_path([b0 + [0, .003, -.002], (b0 + e) / 2 + [0, .004, 0], e + [0, .003, 0]], 10)), np.array([.0014, .0008, .0006, .0005, .0005, .0006, .0008, .0010, .0014, .0016])[:len(smooth_path([b0, e, e], 10))] if False else .0008, "TuboSangre"))
    else:
        for k in range(9):
            x0 = (k - 4) * .0058; a0 = face(x0 - .0010, 1.6455 - .10 * max(abs(x0) - .018, 0)); b0 = face(x0 + .0012, 1.6285 - .05 * abs(x0)); mid = (a0 + b0) / 2 - [0, .0012, 0]; thread.append((H(smooth_path([a0 + [0, .002, 0], a0, mid, b0, b0 + [0, .002, 0]], 10)), .00075))
    objs.append(tubes("Hilos", thread, U["TuboHilo"], 1))
    for key in sorted({x[2] for x in wound}): objs.append(tubes(key, [(p, rr) for p, rr, k in wound if k == key], U[key], 2))
    # Enchufes y tubos hasta la tapa.
    ring, hose = [], {"Rubber": [], "TuboSangre": []}
    spine = lambda p: place(at("SW_Spine", p))
    for k, p in enumerate(PORT[who]):
        p = np.array(p); fwd = -1 if p[1] < 0 else 1; h = T.ray_cast(Vector((p[0], fwd * 1.0, p[2])), Vector((0, -fwd, 0)))[0]; p[1] = h.y; to = (spine if p[2] < 1.2 else C); s0 = to(p)[0]; d = to(p + [0, fwd, 0])[0] - s0; d /= np.linalg.norm(d)
        ring.append((np.array([s0 - d * .004, s0 + d * .009]), .0125)); ring.append((np.array([s0 + d * .008, s0 + d * .022]), .0085)); top = np.array([[.13, -.10], [.10, .16], [-.12, .15]][k])
        out = s0 + d * (.10 if fwd < 0 else .07); lim = np.hypot(*out[:2]); out[:2] *= min(1, .335 / max(lim, 1e-6)); side = np.array([.30, -.12]) if k == 0 else top * 1.5
        hose["TuboSangre" if k == 0 else "Rubber"].append((smooth_path([s0 + d * .012, s0 + d * .045, out, [side[0], side[1], 1.62 if k == 0 else 1.86], [top[0], top[1], 2.05], [top[0], top[1], 2.30]], 40), .0085 if k == 0 else .0105))
    objs.append(tubes("Enchufes", ring, U["MetalBare"], 3)); [objs.append(tubes("Tubo" + k, x, U[k], 2)) for k, x in hose.items() if x]
    if who == "B":                                                                             # pelo largo, flotando en el líquido
        hair = []; mid = H([0, .012, 1.722])[0]                                                 # mechones finos que siguen la misma corriente
        def flow(p, i): return np.array([.75 * math.sin(p[2] * 8 + p[1] * 7) + .5 * math.sin(p[1] * 19 + 2), .70 * math.sin(p[2] * 9 - p[0] * 8 + 1) + .18, .42 + .75 * math.sin(p[0] * 11 + p[1] * 9 + .6)])
        while len(hair) < 460:
            u_, th = rng.uniform(0, 1), rng.uniform(-math.pi, math.pi); el = math.acos(1 - u_ * .98); dr = np.array([math.sin(el) * math.cos(th), math.sin(el) * math.sin(th), math.cos(el)]); h = T.ray_cast(Vector(np.array([0, .012, 1.722]) + dr * .4), Vector(-dr))[0]
            if h is None or (h.y < -.050 and h.z < 1.785) or h.z < 1.650 or (abs(h.x) > .066 and h.y < .012 and h.z < 1.74): continue
            p0 = np.array(h) - dr * .003; q0 = H(p0)[0]; e = H(p0 + dr)[0] - q0; e /= np.linalg.norm(e); L = rng.uniform(.26, .56); pts = [q0]; cur = q0.copy(); dirn = e * .8 + np.array([0, .25, .1]); jit = rng.normal(0, .22, 3); jit[2] -= .9 * (rng.random() < .22)
            for i in range(9):
                f = flow(cur, i) + jit; f /= np.linalg.norm(f); dirn = dirn * .72 + .28 * f; dirn /= np.linalg.norm(dirn); cur = cur + dirn * L / 9; rr = np.hypot(cur[0], cur[1]); cur[:2] *= min(1, .360 / max(rr, 1e-6)); cur[2] = min(cur[2], 2.25 - .02 * rng.random()); pts.append(cur.copy())
            hair.append((np.array(pts), np.r_[.0024, np.linspace(.0031, .0004, 9)] * rng.uniform(.6, 1.15)))
        objs.append(tubes("Pelo", hair, U["GuestHair"], 0))
    return objs


def orb(name, c, r_, m, squash=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=22, ring_count=15, radius=r_, location=tuple(c)); o = bpy.context.object; o.name = name; o.scale = squash; o.rotation_euler = (math.radians(90), 0, 0) if squash == (1, 1, 1) else (0, 0, 0); bpy.context.view_layer.update(); o.data.materials.append(m); o.data.polygons.foreach_set("use_smooth", np.ones(len(o.data.polygons), bool)); return o


def solid(o):
    """Triángulos finales de un objeto: posiciones, normales y uv por esquina."""
    dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool)); me.calc_loop_triangles()
    n = len(me.loop_triangles); li = np.empty(n * 3, np.int32); me.loop_triangles.foreach_get("loops", li); vi = np.empty(n * 3, np.int32); me.loop_triangles.foreach_get("vertices", vi)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); no = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("normal", no)
    uv = np.zeros((len(me.loops), 2), np.float32)
    if me.uv_layers: q = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", q); uv = q.reshape(-1, 2)
    return co.reshape(-1, 3), no.reshape(-1, 3), uv[li], vi.reshape(-1, 3), li


def flatten(co, lim=.352, soft=.045):
    """Nada atraviesa el cristal: lo que se acerca se aplasta contra él, como las palmas de las manos."""
    q = co.copy(); rr = np.hypot(q[:, 0], q[:, 1]); a = lim - soft; k = np.where(rr > a, (a + soft * np.tanh((rr - a) / soft)) / np.maximum(rr, 1e-6), 1); q[:, :2] *= k[:, None]; return q


def export(objs, path):
    """Malla compacta para PropMesh.Import: por material, vértices (posición, normal, uv) y triángulos.
    (x, y, z) de Blender -> (x, z, y) de Unity: el frente mira a -Z y cada triángulo se da la vuelta, porque Unity dibuja la cara que gira como el reloj."""
    import struct
    by = {}; total = 0
    for o in objs: by.setdefault(o.data.materials[0].name.split(".")[0], []).append(solid(o))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(b"SWM1" + struct.pack("<i", len(by)))
        for m, parts in by.items():
            vs, ts, base = [], [], 0
            for co, no, uv, tri, li in parts:
                co = flatten(co); t = tri[:, ::-1].ravel(); uv = uv.reshape(-1, 3, 2)[:, ::-1].reshape(-1, 2); row = np.c_[co[t][:, [0, 2, 1]], no[t][:, [0, 2, 1]], uv].astype(np.float32)
                _, first, inv = np.unique(np.c_[t, np.round(uv, 5)], axis=0, return_index=True, return_inverse=True); vs.append(row[first]); ts.append(inv.reshape(-1).astype(np.int32) + base); base += len(first)
            v, t = np.concatenate(vs), np.concatenate(ts); n = m.encode(); f.write(struct.pack("<i", len(n)) + n + struct.pack("<ii", len(v), len(t)) + v.tobytes() + t.tobytes()); total += len(t) // 3
    print("[TUBO]", os.path.basename(path), total, "triángulos", os.path.getsize(path) // 1024, "KB", list(by))


def look(objs, who, tag):
    """Lámina: dentro de un tubo, con luz azul de criogenia y una linterna."""
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices(); [setattr(d, "use", d.type == "OPTIX") for d in pr.devices]; sc.cycles.device = "GPU"
    except Exception as e: print("sin GPU", e)
    m = objs[0].data.materials[0]; t = m.node_tree; b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); c = t.nodes.new("ShaderNodeTexImage"); c.image = bpy.data.images.load(ART + f"tubo_{who}_color.png"); t.links.new(c.outputs[0], b.inputs["Base Color"])
    k = t.nodes.new("ShaderNodeTexImage"); k.image = bpy.data.images.load(ART + f"tubo_{who}_normal.png"); k.image.colorspace_settings.name = "Non-Color"; q = t.nodes.new("ShaderNodeNormalMap"); t.links.new(k.outputs[0], q.inputs[1]); t.links.new(q.outputs[0], b.inputs["Normal"]); b.inputs["Roughness"].default_value = .42
    world((.02, .03, .05), .4); metal = mat("m", (.05, .055, .06), .4, metal=1)
    for z, d in ((.21, .42), (2.45, .34)): bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=.48, depth=d, location=(0, 0, z)); bpy.context.object.data.materials.append(metal)
    light("POINT", (0, -.33, 1.12), (0, 0, 1), 9, (.35, .75, 1), .05); light("POINT", (0, .30, 2.15), (0, 0, 1), 12, (.35, .75, 1), .05); light("SPOT", (.35, -1.9, 1.65), (0, 0, 1.4), 130, (1, .95, .86), .04, 46)
    hd = np.array(next(q for q in objs if q.name.startswith(("Ojo", "Parpado"))).location) * [0, 1, 1] + [0, .03, -.01]
    camera((.10, -2.1, 1.62), (0, 0, 1.32), 42); render(OUT + f"{tag}_cuerpo.png", 620, 860); camera(tuple(hd + np.array([.10, -.62, .0])), tuple(hd - np.array([0, 0, .035])), 62); render(OUT + f"{tag}_cara.png", 620, 860)


if __name__ == "__main__":
    for who in (ONLY or ["A", "B"]):
        if MODE in ("hornear", "todo"): bake(who)
        for awake in (False, True):
            tag = f"tubo_{who}_{'despierto' if awake else 'dormido'}"; objs = build(who, awake); vv = np.concatenate([solid(o)[0] for o in objs]); body = V(objs[0]); print(f"[TUBO] {tag} radio {np.hypot(body[:, 0], body[:, 1]).max():.3f} todo {np.hypot(vv[:, 0], vv[:, 1]).max():.3f} z {body[:, 2].min():.2f}-{body[:, 2].max():.2f}")
            export(objs, GAME + tag + ".bytes")
            if MODE != "exportar": look(objs, who, tag)
