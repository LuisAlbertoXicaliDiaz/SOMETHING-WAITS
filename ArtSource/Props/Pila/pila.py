"""La pila de la linterna (celda de litio de 26 × 82 mm, la que cabe en el mango), la tapa trasera con bisagra y la boca del tubo.
python etiqueta.py  y después  blender -b --python pila.py -- <carpeta de este archivo> [mirar] [icono]
Salen salida/Pila.bin (Pila, PilaLuz, Tapa, Boca) y salida/pila.blend, para retocarlas a mano. Metros.
Pila y PilaLuz: de pie, la base en el origen y el polo positivo hacia +Z (en Unity, hacia +Y).
Tapa y Boca: en los ejes de la linterna del juego (PrototypeAssetBuilder.BuildItemModels): el cristal hacia +Y (en Unity, +Z) y la tapa en y = -0,115.
La Tapa tiene el origen en su bisagra, en +Z (en Unity, arriba)."""
import bpy, bmesh, sys, os, math, struct
import numpy as np
from mathutils import Vector, Matrix

A = sys.argv[sys.argv.index("--") + 1:]; HERE = A[0].replace("\\", "/"); ROOT = os.path.normpath(HERE + "/../../..").replace("\\", "/"); ART = ROOT + "/Assets/_Project/Art/Models/Pila/Pila_"
R, L, Y0, Y1 = .0130, .0820, .0012, .0719
KNURL, ALU, COPPER, BLACK, RUBBER, DARK, WHITE, HOLE = range(8); LABEL = -1
SIZE, LH, BAND = 1024, 768, 32
HINGE = Vector((0, -.1075, .0243))
bpy.ops.wm.read_factory_settings(use_empty=True)


def uv_of(zone, a, k, z=0.):
    """a: vuelta (0–1). k: 0–1 a lo ancho de la franja. En la etiqueta, z es la altura."""
    if zone == LABEL: return a, 1 - (1 - (z - Y0) / (Y1 - Y0)) * LH / SIZE
    return a, 1 - (LH + zone * BAND + 2 + (BAND - 4) * k) / SIZE
def lathe(bm, prof, seg=40, axis="Z"):
    """prof: (radio, altura, franja de la cara que sale de este punto, canto vivo)."""
    uv = bm.loops.layers.uv.verify(); rows = []
    for r, z, *_ in prof: rows.append([bm.verts.new((r * math.sin(2 * math.pi * i / seg), -r * math.cos(2 * math.pi * i / seg), z)) for i in range(seg)] if r > 1e-6 else [bm.verts.new((0, 0, z))])
    made = []
    for j, (p, q) in enumerate(zip(prof, prof[1:])):
        for i in range(seg):
            n = (i + 1) % seg; a, b = rows[j], rows[j + 1]
            vs = [(a[i if len(a) > 1 else 0], i, 0), (a[n if len(a) > 1 else 0], i + 1, 0), (b[n if len(b) > 1 else 0], i + 1, 1), (b[i if len(b) > 1 else 0], i, 1)]
            if len(a) == 1: vs.pop(1)
            if len(b) == 1: vs.pop(2)
            f = bm.faces.new([v for v, _, _ in vs]); f.smooth = True; made.append(f)
            for lp, (v, t, k) in zip(f.loops, vs): lp[uv].uv = uv_of(p[2], t / seg, k, v.co.z)
        if len(p) > 3 and p[3]:
            for i in range(seg if len(rows[j]) > 1 else 0): bm.edges.get((rows[j][i], rows[j][(i + 1) % seg])).smooth = False
    return made
def flat(bm, faces, zone):
    uv = bm.loops.layers.uv.verify()
    for f in faces:
        f.normal_update(); ax = max(range(3), key=lambda i: abs(f.normal[i])); i, j = ((1, 2), (0, 2), (0, 1))[ax]
        for lp in f.loops: lp[uv].uv = uv_of(zone, .5 + lp.vert.co[i] * 12, .5 + max(-.48, min(.48, lp.vert.co[j] * 14)))
def join(bm, b, zone, rot=None, at=(0, 0, 0)):
    if rot: bmesh.ops.rotate(b, matrix=rot, verts=b.verts)
    bmesh.ops.translate(b, vec=at, verts=b.verts); vs = {v: bm.verts.new(v.co) for v in b.verts}; out = []
    for f in b.faces: q = bm.faces.new([vs[v] for v in f.verts]); q.smooth = True; out.append(q)
    b.free(); flat(bm, out, zone)
def box(bm, at, s, zone, r=.0004, rot=None): b = bmesh.new(); bmesh.ops.create_cube(b, size=1); bmesh.ops.scale(b, vec=s, verts=b.verts); bmesh.ops.bevel(b, geom=b.edges[:], offset=r, segments=2, affect="EDGES", profile=.5); join(bm, b, zone, rot, at)
def rod(bm, a, b, r, zone, n=14):
    a, b = Vector(a), Vector(b); m = bmesh.new(); bmesh.ops.create_cone(m, cap_ends=True, segments=n, radius1=r, radius2=r, depth=(b - a).length); bmesh.ops.bevel(m, geom=[e for e in m.edges if e.calc_face_angle(0) > 1], offset=r * .2, segments=2, affect="EDGES", profile=.5); join(bm, m, zone, (b - a).to_track_quat("Z", "Y").to_matrix(), (a + b) / 2)
def tube(bm, pts, r, zone, n=8):
    b = bmesh.new(); rows = []; pts = [Vector(p) for p in pts]
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).to_track_quat("Z", "Y").to_matrix(); rows.append([b.verts.new(p + d @ Vector((r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), 0))) for k in range(n)])
    for p, q in zip(rows, rows[1:]): [b.faces.new((p[k - 1], p[k], q[k], q[k - 1])) for k in range(n)]
    b.faces.new(rows[0][::-1]); b.faces.new(rows[-1]); bmesh.ops.recalc_face_normals(b, faces=b.faces); join(bm, b, zone)
def done(bm, name, turn=None, shift=None):
    if turn: bmesh.ops.rotate(bm, matrix=turn, verts=bm.verts)
    if shift: bmesh.ops.translate(bm, vec=shift, verts=bm.verts)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o


# ---- la celda: base de metal hundida, plástico termorretráctil con su reborde, aro moleteado, junta y polo de cobre
bm = bmesh.new()
lathe(bm, [(0, .0008, ALU), (.0084, .0008, ALU, 1), (.0088, .0002, BLACK, 1), (.0119, 0, BLACK), (.0127, .0004, BLACK), (R, Y0, LABEL), (R, Y1, BLACK, 1), (.0126, .0723, BLACK), (.0119, .0726, ALU, 1), (.0119, .0744, ALU, 1), (.0128, .0747, KNURL, 1),
           (.0128, .0772, ALU, 1), (.0122, .0780, ALU), (.0110, .0781, WHITE, 1), (.0106, .0776, WHITE), (.0070, .0776, COPPER, 1), (.0067, .0780, COPPER), (.0064, .0806, COPPER), (.0056, .0816, COPPER), (.0030, .0820, COPPER), (0, .0820, COPPER)])
for k in range(3): a = 2 * math.pi * k / 3 + .4; rod(bm, (.0088 * math.cos(a), .0088 * math.sin(a), .0770), (.0088 * math.cos(a), .0088 * math.sin(a), .0777), .0009, HOLE, 10)      # respiraderos
CELL = done(bm, "Pila")
# ---- el indicador: cuatro barras de luz en cada cara, sobre las ventanas dibujadas en la etiqueta
bm = bmesh.new()
for x in (0, 512):
    for k in range(4):
        u0, u1 = [(x + 256 + 50 + v) / SIZE for v in (5, 25)]; z1, z0 = [Y1 - (262 + k * 28 + v) / LH * (Y1 - Y0) for v in (5, 15)]; b = bmesh.new(); q = []
        for r in (R - .0003, R + .00025): q.append([[b.verts.new((r * math.sin(2 * math.pi * (u0 + (u1 - u0) * i / 3)), -r * math.cos(2 * math.pi * (u0 + (u1 - u0) * i / 3)), z)) for i in range(4)] for z in (z0, z1)])
        for i in range(3): b.faces.new((q[1][0][i], q[1][0][i + 1], q[1][1][i + 1], q[1][1][i])); [b.faces.new((q[1][s][i], q[1][s][i + 1], q[0][s][i + 1], q[0][s][i])) for s in (0, 1)]
        for i in (0, 3): b.faces.new((q[1][0][i], q[1][1][i], q[0][1][i], q[0][0][i]))
        bmesh.ops.recalc_face_normals(b, faces=b.faces); join(bm, b, WHITE)
lathe(bm, [(.0117, .0727, WHITE, 1), (.01245, .0729, WHITE), (.01245, .0742, WHITE), (.0117, .0744, WHITE)])          # y el aro de luz bajo el collarín: es lo que se ve a oscuras
LIGHT = done(bm, "PilaLuz")
# ---- la tapa: goma estriada por fuera, muelle por dentro y bisagra arriba. Torneada con el cristal hacia +Z y tumbada después
TOY = Matrix.Rotation(-math.pi / 2, 3, "X")            # el eje de torno pasa a +Y
bm = bmesh.new()
lathe(bm, [(0, -.1262, DARK), (.0090, -.1262, DARK, 1), (.0096, -.1256, DARK, 1), (.0150, -.1256, BLACK), (.0196, -.1250, BLACK), (.0224, -.1226, RUBBER), (.0233, -.1206, RUBBER), (.0233, -.1100, BLACK, 1), (.0227, -.1088, BLACK), (.0214, -.1088, ALU, 1), (.0212, -.1100, ALU), (.0205, -.1190, ALU), (.0190, -.1205, DARK, 1), (0, -.1205, DARK)], 40)
tube(bm, [((.0085 - .0045 * t) * math.cos(t * 7 * math.pi), (.0085 - .0045 * t) * math.sin(t * 7 * math.pi), -.1203 + .0070 * t) for t in np.linspace(0, 1, 64)], .0006, COPPER, 6)
bmesh.ops.rotate(bm, matrix=TOY, verts=bm.verts)
box(bm, (0, -.1140, .0240), (.0100, .0130, .0030), DARK); rod(bm, (-.0072, *HINGE.yz), (.0072, *HINGE.yz), .0021, ALU); box(bm, (0, -.1200, -.0240), (.0090, .0060, .0022), DARK)      # charnela y uña para abrirla
LID = done(bm, "Tapa", None, -HINGE)
# ---- la boca del tubo: rosca y fondo negro, y la mitad fija de la bisagra
bm = bmesh.new()
lathe(bm, [(0, -.11522, HOLE), (.0146, -.11522, HOLE, 1), (.0150, -.1156, ALU, 1), (.0186, -.1158, ALU, 1), (.0200, -.1152, ALU, 1), (.0204, -.1140, ALU), (.0212, -.1138, DARK, 1), (.0212, -.1090, DARK, 1), (.0205, -.1086, DARK)], 40)
bmesh.ops.rotate(bm, matrix=TOY, verts=bm.verts); box(bm, (0, -.1010, .0218), (.0070, .0130, .0030), DARK); box(bm, (0, -.1062, .0232), (.0050, .0040, .0040), DARK)
MOUTH = done(bm, "Boca")
MADE = [CELL, LIGHT, LID, MOUTH]
m = bpy.data.materials.new("Pila"); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED")
def tex(s, data): n = t.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(ART + s + ".png"); n.image.colorspace_settings.name = "Non-Color" if data else "sRGB"; return n
t.links.new(tex("color", False).outputs[0], b.inputs["Base Color"]); k = tex("mask", True); sp = t.nodes.new("ShaderNodeSeparateColor"); t.links.new(k.outputs[0], sp.inputs[0]); t.links.new(sp.outputs[0], b.inputs["Metallic"])
iv = t.nodes.new("ShaderNodeMath"); iv.operation = "SUBTRACT"; iv.inputs[0].default_value = 1; t.links.new(k.outputs[1], iv.inputs[1]); t.links.new(iv.outputs[0], b.inputs["Roughness"]); nm = t.nodes.new("ShaderNodeNormalMap"); t.links.new(tex("normal", True).outputs[0], nm.inputs[1]); t.links.new(nm.outputs[0], b.inputs["Normal"])
g = bpy.data.materials.new("PilaLuz"); g.use_nodes = True; e = next(n for n in g.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); e.inputs["Base Color"].default_value = (1, .55, .08, 1); e.inputs["Emission Color"].default_value = (1, .5, .06, 1); e.inputs["Emission Strength"].default_value = 4
for o in MADE: o.data.materials.append(g if o is LIGHT else m)
with open(HERE + "/salida/Pila.bin", "wb") as fo:
    fo.write(struct.pack("<i", len(MADE)))
    for o in MADE:
        me = o.data; me.calc_loop_triangles(); lv = np.array([l.vertex_index for l in me.loops]); P = np.array([v.co for v in me.vertices])[lv]; N = np.array([c.vector for c in me.corner_normals]); U = np.array([d.uv for d in me.uv_layers[0].data]); T = np.array([t.loops[:] for t in me.loop_triangles])
        key = np.round(np.c_[P * 1e6, N * 1e3, U * 1e5]).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); P, N, U, T = P[first][:, [0, 2, 1]], N[first][:, [0, 2, 1]], U[first], inv.reshape(-1)[T][:, [0, 2, 1]]
        n = o.name.encode(); fo.write(struct.pack("<i", len(n)) + n + struct.pack("<ii", len(P), len(T))); [fo.write(np.asarray(a, q).tobytes()) for a, q in ((P, "<f4"), (N, "<f4"), (U, "<f4"), (T, "<i4"))]; print("[PILA]", o.name, len(P), "vértices", len(T), "triángulos", P.min(0).round(4), P.max(0).round(4))
for i in bpy.data.images: i.filepath = bpy.path.relpath(i.filepath, start=HERE + "/salida")
LID.location = HINGE; bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=HERE + "/salida/pila.blend", compress=True)


def studio(res, transparent):
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "OPTIX"; p.get_devices()
    for x in p.devices: x.use = x.type == "OPTIX"
    sc.cycles.device = "GPU"; sc.cycles.samples = 40; sc.cycles.use_denoising = True; sc.render.film_transparent = transparent; sc.view_settings.view_transform = "Standard"; w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (.55, .6, .65, 1); bg.inputs[1].default_value = .55
    c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera = c; sc.render.resolution_x, sc.render.resolution_y = res
    for at, en, s in (((-.25, -.30, .30), 3.2, .15), ((.35, -.10, .12), 1.6, .25), ((.05, .3, .25), 2., .2)): l = bpy.data.lights.new("l", "AREA"); l.energy = en; l.size = s; q = bpy.data.objects.new("l", l); sc.collection.objects.link(q); q.location = at; q.rotation_euler = (Vector((0, 0, .04)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
    return sc, c
if "mirar" in A:
    sc, c = studio((1800, 1100), False); c.data.lens = 70
    def copy(o, at, rot, parent=None): q = o.copy(); q.hide_render = False; sc.collection.objects.link(q); q.matrix_world = Matrix.Translation(at) @ rot.to_4x4(); return q
    for o in MADE: o.hide_render = True
    I = Matrix.Identity(3); Z = lambda a: Matrix.Rotation(math.radians(a), 3, "Z"); X = lambda a: Matrix.Rotation(math.radians(a), 3, "X")
    made = [copy(o, v, r) for v, r in (((-.085, 0, 0), Z(-8)), ((-.050, .01, 0), Z(-75)), ((-.010, 0, .013), Z(35) @ X(90)), ((-.075, -.045, .013), Z(62) @ X(-90))) for o in (CELL, LIGHT)]
    up = Matrix.Rotation(math.pi, 3, "Z") @ X(-90)       # la linterna, con la boca hacia arriba
    for v, ang in (((.055, .01, -.06), 0), ((.110, .0, -.06), 115)):
        turn = Z(-40) @ X(-90); copy(MOUTH, v, turn); copy(LID, Vector(v) + turn @ HINGE, turn @ X(ang))
    for n, at, to in (("general", (.02, -.42, .20), (.012, 0, .035)), ("cerca", (-.03, -.20, .15), (-.045, 0, .045)), ("tapa", (.10, -.20, .19), (.088, 0, .05))):
        c.location = at; c.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = f"{ROOT}/BuildLogs/pila_{n}.png"; bpy.ops.render.render(write_still=True)
if "icono" in A:                                         # el del inventario, sacado del propio modelo
    if "mirar" in A: [bpy.data.objects.remove(q) for q in list(bpy.data.objects) if q.type == "MESH" and q not in MADE]
    sc, c = studio((256, 256), True); sc.cycles.samples = 128; c.data.type = "ORTHO"; c.data.ortho_scale = .088; at = Vector((0, -.4, .16)); c.location = at + Vector((0, 0, .041)); c.rotation_euler = (-at).to_track_quat("-Z", "Y").to_euler(); sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
    for o in MADE: o.hide_render = o not in (CELL, LIGHT); o.location = (0, 0, 0)
    turn = Matrix.Translation((0, 0, .041)) @ Matrix.Rotation(math.radians(24), 4, "Y") @ Matrix.Translation((0, 0, -.041)) @ Matrix.Rotation(math.radians(-14), 4, "Z")
    CELL.matrix_world = LIGHT.matrix_world = turn; sc.render.filepath = f"{ROOT}/Assets/_Project/Art/Textures/Lab/icon_bateria.png"; bpy.ops.render.render(write_still=True)
