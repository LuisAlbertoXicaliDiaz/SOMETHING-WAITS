"""Las seis tarjetas de la Instalación 04, a tamaño de carné (54 × 85,6 mm): plástico con el canto redondeado y la ranura troquelada.
La roja lleva el tirante de vinilo con su broche; la negra, el filo de oro; la credencial va en su funda rígida con pinza de metal.
blender -b --python tarjetas.py -- <carpeta de este archivo> [mirar] [iconos]
Lo impreso lo dibuja antes impresion.py. Salen salida/Tarjetas.bin (una parte por tarjeta) y salida/tarjetas.blend, para retocarlas a mano.
Metros; tumbada, la cara hacia +Z y la ranura hacia +Y (en Unity: x, z, y)."""
import bpy, bmesh, sys, os, math, struct
import numpy as np
from mathutils import Vector, Matrix

A = sys.argv[sys.argv.index("--") + 1:]; HERE = A[0].replace("\\", "/"); LOOK = "mirar" in A
ROOT = os.path.normpath(HERE + "/../../..").replace("\\", "/"); MODELS = ROOT + "/Assets/_Project/Art/Models/"
W, L, T = .0540, .0856, .0011
SIZE, PW, PH, FACE, BACK, STRIPS = 1024, 500, 792, (6, 6), (518, 6), 806
bpy.ops.wm.read_factory_settings(use_empty=True)


def arc(cx, cy, r, a, b, n): return [(cx + r * math.cos(math.radians(a + (b - a) * k / n)), cy + r * math.sin(math.radians(a + (b - a) * k / n))) for k in range(n + 1)]
def rounded(w, l, r, n=8, cx=0, cy=0):
    x, y = w / 2 - r, l / 2 - r; return [(cx + a, cy + b) for a, b in arc(x, y, r, 0, 90, n) + arc(-x, y, r, 90, 180, n) + arc(-x, -y, r, 180, 270, n) + arc(x, -y, r, 270, 360, n)]


def plate(bm, outer, holes, z0, z1, bevel, mat):
    """Placa con agujeros y canto redondeado: el perfil entra «bevel» por arriba y por abajo."""
    def inset(p, d, out):
        q = np.array(p); a = np.roll(q, 1, 0) - q; b = q - np.roll(q, -1, 0); n = np.stack([(a + b)[:, 1], -(a + b)[:, 0]], 1); n /= np.linalg.norm(n, axis=1)[:, None]
        if sum(q[i - 1][0] * q[i][1] - q[i][0] * q[i - 1][1] for i in range(len(q))) < 0: n = -n
        return q + n * d * (1 if out else -1)
    k = 3; prof = [(bevel * (1 - math.sin(t)), z1 - bevel * (1 - math.cos(t))) for t in np.linspace(0, math.pi / 2, k + 1)]; prof += [(d, z0 + (z1 - z)) for d, z in prof[::-1]]
    caps = {}
    for loop, out in [(outer, False)] + [(h, True) for h in holes]:
        # en el agujero, «hacia dentro del plástico» es hacia fuera del agujero
        rows = [[bm.verts.new((x, y, z)) for x, y in inset(loop, d if out else -d, True)] for d, z in prof]
        for a, b in zip(rows, rows[1:]):
            for i in range(len(loop)): f = bm.faces.new((a[i - 1], a[i], b[i], b[i - 1])); f.material_index = mat; f.smooth = True; f[bm.faces.layers.int["zona"]] = 0
        caps.setdefault(1, []).append(rows[0]); caps.setdefault(-1, []).append(rows[-1])
    for side, loops in caps.items():
        edges = [bm.edges.get((l[i - 1], l[i])) or bm.edges.new((l[i - 1], l[i])) for l in loops for i in range(len(l))]
        for f in bmesh.ops.triangle_fill(bm, edges=edges, use_beauty=True, normal=(0, 0, side))["geom"]:
            if isinstance(f, bmesh.types.BMFace):
                f.normal_update(); f.material_index = mat; f[bm.faces.layers.int["zona"]] = side
                if f.normal.z * side < 0: f.normal_flip()


def solid(bm, bw, zone, smooth=True):
    """Suma una malla suelta (bmesh) y le pone su zona de la hoja: 10 canto, 11 metal, 12 funda o vinilo."""
    lay = bm.faces.layers.int["zona"]; vs = {v: bm.verts.new(v.co) for v in bw.verts}
    for f in bw.faces: g = bm.faces.new([vs[v] for v in f.verts]); g[lay] = zone; g.smooth = smooth
    bw.free()
def box(bm, c, s, zone, r=.0004, rot=None):
    b = bmesh.new(); bmesh.ops.create_cube(b, size=1); bmesh.ops.scale(b, vec=s, verts=b.verts); bmesh.ops.bevel(b, geom=b.edges[:], offset=r, segments=2, affect="EDGES", profile=.5)
    if rot: bmesh.ops.rotate(b, matrix=rot, verts=b.verts)
    bmesh.ops.translate(b, vec=c, verts=b.verts); solid(bm, b, zone)
def cyl(bm, a, b, r, zone, n=20, bevel=.0003):
    a, b = Vector(a), Vector(b); m = bmesh.new(); bmesh.ops.create_cone(m, cap_ends=True, segments=n, radius1=r, radius2=r, depth=(b - a).length); bmesh.ops.bevel(m, geom=[e for e in m.edges if e.calc_face_angle(0) > 1], offset=bevel, segments=2, affect="EDGES", profile=.5)
    bmesh.ops.rotate(m, matrix=(b - a).to_track_quat("Z", "Y").to_matrix(), verts=m.verts); bmesh.ops.translate(m, vec=(a + b) / 2, verts=m.verts); solid(bm, m, zone)
def ribbon(bm, p, w, t, zone):
    """Cinta plana que sigue una línea en el plano x = 0."""
    p = [Vector((0, *q)) for q in p]; b = bmesh.new(); rows = []
    for i, q in enumerate(p):
        d = (p[min(i + 1, len(p) - 1)] - p[max(i - 1, 0)]).normalized(); n = Vector((0, -d.z, d.y)); rows.append([b.verts.new(q + Vector((x, 0, 0)) + n * z) for x, z in ((-w, -t), (-w * .96, t), (w * .96, t), (w, -t))])
    for r0, r1 in zip(rows, rows[1:]): [b.faces.new((r0[k - 1], r0[k], r1[k], r1[k - 1])) for k in range(4)]
    b.faces.new(rows[0]); b.faces.new(rows[-1][::-1]); bmesh.ops.recalc_face_normals(b, faces=b.faces); solid(bm, b, zone)


SLOT = (0, L / 2 - 41 / PH * L)                       # donde la dibuja impresion.py
def card(name):
    bm = bmesh.new(); bm.faces.layers.int.new("zona"); hole = rounded(.0136, .0031, .00152, 6, *SLOT)
    t = T * (1.25 if name == "TarjetaNegra" else 1); plate(bm, rounded(W, L, .0032), [hole], -t / 2, t / 2, .00032, 0)
    if name == "TarjetaRoja":                          # tirante de vinilo doblado por la ranura, con su broche
        y = SLOT[1]; ribbon(bm, [(y - .0002, -.0014), (y + .0010, -.0019), (y + .006, -.0018), (y + .016, -.0012), (y + .0225, -.0002), (y + .0225, .0010), (y + .016, .0016), (y + .006, .0021), (y + .0010, .0021), (y - .0004, .0016), (y - .0006, .0002), (y - .0002, -.0014)], .0050, .00028, 12)
        cyl(bm, (0, y + .0150, -.0026), (0, y + .0150, .0029), .0040, 11, 24); cyl(bm, (0, y + .0150, .0028), (0, y + .0150, .0034), .0022, 11, 16)
        pts = [Vector((.0058 * math.sin(a), y + .0262 + .0052 * math.cos(a), .0004)) for a in np.linspace(0, 2 * math.pi, 33)[:-1]]      # y la anilla de la que colgaba
        for a, b in zip(pts, pts[1:] + pts[:1]): cyl(bm, a, b + (b - a) * .12, .00075, 11, 8, .0001)
    if name == "Credencial":                           # funda rígida: marco por los dos lados y pinza de cocodrilo
        w, l = W + .0052, L + .0056; f = .0022
        plate(bm, rounded(w, l, .0050), [rounded(W - .0036, L - .0040, .0022, 6)], T / 2 + .00005, f, .0005, 0)
        plate(bm, rounded(w, l, .0050), [rounded(W - .0036, L - .0040, .0022, 6)], -f + .0002, -T / 2 - .00005, .0005, 0)
        for s in (-1, 1): box(bm, (s * (w / 2 - .0010), 0, 0), (.0019, l - .012, T + .0004), 12, .0002)
        for s in (-1, 1): box(bm, (0, s * (l / 2 - .0010), 0), (w - .012, .0019, T + .0004), 12, .0002)
        top = l / 2; ribbon(bm, [(top - .0050, .0026), (top + .003, .0028), (top + .011, .0030)], .0044, .0003, 12); ribbon(bm, [(top - .0050, -.0026), (top + .003, -.0020), (top + .011, .0022)], .0044, .0003, 12)
        cyl(bm, (0, top - .0024, -.0032), (0, top - .0024, .0036), .0030, 11)
        rot = Matrix.Rotation(math.radians(9), 3, "X"); box(bm, (0, top + .0175, .0042), (.0105, .0200, .0010), 11, .0004, rot); box(bm, (0, top + .0175, .0008), (.0105, .0200, .0010), 11, .0004, rot.inverted())
        cyl(bm, (-.0062, top + .0150, .0025), (.0062, top + .0150, .0025), .0016, 11); [box(bm, (x, top + .0268, .0020), (.0014, .0016, .0024), 11, .0003) for x in (-.0036, 0, .0036)]
    lay = bm.faces.layers.int["zona"]
    if name == "Credencial":                           # la funda no es la tarjeta: sus caras van a la franja de plástico
        for f in bm.faces:
            c = f.calc_center_median()
            if f[lay] in (0, 1, -1) and max(abs(v.co.z) for v in f.verts) > T / 2 + 1e-5: f[lay] = 12
    uv = bm.loops.layers.uv.new("UV")
    for f in bm.faces:
        z = f[lay]; n = f.normal if f.normal.length else Vector((0, 0, 1)); f.normal_update()
        for lp in f.loops:
            x, y, h = lp.vert.co
            if z == 1: p = (FACE[0] + (x / W + .5) * PW, FACE[1] + (.5 - y / L) * PH)
            elif z == -1: p = (BACK[0] + (.5 - x / W) * PW, BACK[1] + (.5 - y / L) * PH)
            else:
                k = {0: 0, 10: 0, 11: 1, 12: 2}[z]; ax = max(range(3), key=lambda i: abs(f.normal[i])); a, b = ((y, h), (x, h), (x, y))[ax]
                p = (12 + ((a + .06) / .12) * 1000, STRIPS + k * 72 + 36 + max(-32, min(32, b * 1000 * (3 if ax < 2 else .6))))
            lp[uv].uv = (p[0] / SIZE, 1 - p[1] / SIZE)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED")
    def tex(s, data): n = t.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(f"{MODELS}{name}/{name}_{s}.png"); n.image.colorspace_settings.name = "Non-Color" if data else "sRGB"; return n
    t.links.new(tex("color", False).outputs[0], b.inputs["Base Color"]); k = tex("mask", True); sp = t.nodes.new("ShaderNodeSeparateColor"); t.links.new(k.outputs[0], sp.inputs[0]); t.links.new(sp.outputs[0], b.inputs["Metallic"]); iv = t.nodes.new("ShaderNodeMath"); iv.operation = "SUBTRACT"; iv.inputs[0].default_value = 1; t.links.new(k.outputs[1], iv.inputs[1]); t.links.new(iv.outputs[0], b.inputs["Roughness"])
    nm = t.nodes.new("ShaderNodeNormalMap"); t.links.new(tex("normal", True).outputs[0], nm.inputs[1]); t.links.new(nm.outputs[0], b.inputs["Normal"]); me.materials.append(m); return o


NAMES = ["TarjetaRoja", "TarjetaAzul", "TarjetaVerde", "TarjetaAmarilla", "TarjetaNegra", "Credencial"]; MADE = [card(n) for n in NAMES]
os.makedirs(HERE + "/salida", exist_ok=True)
with open(HERE + "/salida/Tarjetas.bin", "wb") as fo:
    fo.write(struct.pack("<i", len(MADE)))
    for o in MADE:
        me = o.data; me.calc_loop_triangles(); n = len(me.loops); lv = np.array([l.vertex_index for l in me.loops]); P = np.array([v.co for v in me.vertices])[lv]; N = np.array([c.vector for c in me.corner_normals]); U = np.array([d.uv for d in me.uv_layers[0].data]); F = np.array([t.loops[:] for t in me.loop_triangles])
        key = np.round(np.c_[P * 1e6, N * 1e3, U * 1e5]).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); P, N, U, F = P[first][:, [0, 2, 1]], N[first][:, [0, 2, 1]], U[first], inv.reshape(-1)[F][:, [0, 2, 1]]
        b = o.name.encode(); fo.write(struct.pack("<i", len(b)) + b + struct.pack("<ii", len(P), len(F))); [fo.write(np.asarray(a, t).tobytes()) for a, t in ((P, "<f4"), (N, "<f4"), (U, "<f4"), (F, "<i4"))]; print("[TARJETAS]", o.name, len(P), "vértices", len(F), "triángulos", P.min(0).round(4), P.max(0).round(4))
for k, o in enumerate(MADE): o.location.x = k * .075
for i in bpy.data.images: i.filepath = bpy.path.relpath(i.filepath, start=HERE + "/salida")
bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=HERE + "/salida/tarjetas.blend", compress=True)
if LOOK:
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "OPTIX"; p.get_devices()
    for x in p.devices: x.use = x.type == "OPTIX"
    sc.cycles.device = "GPU"; sc.cycles.samples = 48; sc.cycles.use_denoising = True; w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (.55, .6, .65, 1); bg.inputs[1].default_value = .5
    for k, o in enumerate(MADE): o.location = ((k % 3 - 1) * .078, -(k // 3) * .128, .02); o.rotation_euler = (math.radians(14), math.radians(-9 + 5 * (k % 3)), 0)
    def lamp(at, e, s): l = bpy.data.lights.new("l", "AREA"); l.energy = e; l.size = s; q = bpy.data.objects.new("l", l); sc.collection.objects.link(q); q.location = at; q.rotation_euler = (Vector((0, -.06, 0)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
    lamp((-.35, .25, .5), 5, .12); lamp((.4, -.4, .3), 2.4, .3)
    c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera = c; c.data.lens = 85; sc.render.resolution_x, sc.render.resolution_y = 1500, 1500
    for n, at in (("cara", (0, -.16, .62)), ("dorso", (0, -.10, -.62)), ("cerca", (.02, -.30, .16))):
        c.location = at; tgt = Vector((0, -.055, .02)) if n != "cerca" else Vector((.078, -.115, .02)); c.rotation_euler = (tgt - c.location).to_track_quat("-Z", "Y").to_euler()
        if n == "dorso": lamp((.1, .2, -.5), 5, .2)
        sc.render.filepath = f"{ROOT}/BuildLogs/tarjetas_{n}.png"; bpy.ops.render.render(write_still=True)
if "iconos" in A:                                    # los del inventario, sacados del propio modelo
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "OPTIX"; p.get_devices()
    for x in p.devices: x.use = x.type == "OPTIX"
    sc.cycles.device = "GPU"; sc.cycles.samples = 64; sc.cycles.use_denoising = True; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"; w = bpy.data.worlds.new("i"); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = 1.05
    l = bpy.data.lights.new("l", "AREA"); l.energy = 3; l.size = .3; q = bpy.data.objects.new("l", l); sc.collection.objects.link(q); q.location = (-.2, .25, .5); q.rotation_euler = (-q.location).to_track_quat("-Z", "Y").to_euler()
    c = bpy.data.objects.new("i", bpy.data.cameras.new("i")); sc.collection.objects.link(c); sc.camera = c; c.data.type = "ORTHO"; c.data.ortho_scale = .112; c.location = (0, 0, 1); sc.render.resolution_x = sc.render.resolution_y = 256; sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"; out = ROOT + "/Assets/_Project/Resources/UI/Tarjetas"; os.makedirs(out, exist_ok=True)
    for o in MADE:
        for k in MADE: k.hide_render = k is not o
        o.rotation_euler = (0, 0, math.radians(-14)); o.location = (0, -.008 if o.name in ("TarjetaRoja", "Credencial") else 0, 0); o.scale = (1.12,) * 3 if o.name not in ("TarjetaRoja", "Credencial") else (.92,) * 3; sc.render.filepath = f"{out}/{o.name}.png"; bpy.ops.render.render(write_still=True)
