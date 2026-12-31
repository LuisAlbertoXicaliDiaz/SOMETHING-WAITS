"""Lo que comparten los objetos de la mano (escopeta.py, herramientas.py y utiles.py): formas, materiales, fotos y salida.
Las medidas se escriben en los ejes de Unity (x derecha, y arriba, z delante) y P() las pasa a los de Blender. Metros.
Cada objeto se modela en su sitio y se aparta en x (at) para que no se hagan sombra al hornear; su origen sale donde diga pivot."""
import sys, os, math, time
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix

T0 = time.time(); say = lambda *a: print("[%s %5.1f]" % (NAME.upper(), time.time() - T0), *a, flush=True)
P = lambda x, y, z: Vector((x, z, y))
RX, RY, RZ = [lambda a, e=e: Matrix.Rotation(math.radians(-a), 3, e) for e in "XZY"]      # giros con el signo de Unity
PIECES, TUF, JO = [], [], {}; STRIP = .004; WEIGHT = {}; RAMP = [((.05,) * 3, (.2,) * 3)] * 4; CAGE, RAY, AOD = .0006, .0022, .05
SHOW = {}                                                                                 # cómo se junta cada parte en las fotos
def V(o): a = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get("co", a); return a.reshape(-1, 3).astype(float)
def Nv(o): a = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get("normal", a); return a.reshape(-1, 3).astype(float)
def clean():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for c in (bpy.data.meshes, bpy.data.materials, bpy.data.lights, bpy.data.cameras, bpy.data.images): [c.remove(x) for x in list(c)]
    PIECES.clear(); JO.clear(); SHOW.clear()

# ---------------- Formas ----------------
def soft(prof, r=.0005, ang=25):
    """Mata los cantos de un perfil (radio, avance): dos puntos en vez de uno."""
    q = [Vector(p) for p in prof]; out = [q[0]]
    for a, b, c in zip(q, q[1:], q[2:]):
        u, w = b - a, c - b
        if u.length < 1e-7 or w.length < 1e-7 or math.degrees(u.angle(w, 0)) < ang: out.append(b); continue
        out += [b - u.normalized() * min(r, u.length * .4), b + w.normalized() * min(r, w.length * .4)]
    return [tuple(p) for p in out + [q[-1]]]
class Pieza:
    """Una pieza: se le van sumando formas y done() la remata con su material."""
    def __init__(s, part, name, at=0.): s.bm, s.part, s.name, s.at = bmesh.new(), part, name, at
    def grid(s, rows, close=True, caps=(True, True)):
        n = len(rows[0]); L = [[s.bm.verts.new(p) for p in r] for r in rows]
        for a, b in zip(L, L[1:]):
            for i in range(n if close else n - 1): s.bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
        if caps[0]: s.bm.faces.new(L[0][::-1])
        if caps[1]: s.bm.faces.new(L[-1])
        return s
    def rev(s, o, axis, prof, n=32, r=.0005, caps=True):
        """Torneado: perfil (radio, avance) alrededor de un eje."""
        o, d = P(*o), P(*axis).normalized(); u = d.orthogonal().normalized(); w = d.cross(u); prof = soft(prof, r) if r else prof
        rows = [[o + d * h + (u * math.cos(2 * math.pi * i / n) + w * math.sin(2 * math.pi * i / n)) * max(q, 1e-5) for i in range(n)] for q, h in prof]
        return s.grid(rows, True, (caps, caps))  # caps=False: un aro o un tubo por el que se ve
    def rod(s, a, b, r, n=20, bev=.0004, r2=None): a_, b_ = Vector(a), Vector(b); d = (b_ - a_); return s.rev(a, d, [(0, 0), (r, 0), (r if r2 is None else r2, d.length), (0, d.length)], n, bev)
    def box(s, c, size, bev=.0008, rot=None, seg=2):
        t = bmesh.new(); bmesh.ops.create_cube(t, size=1)
        for v in t.verts: v.co = Vector((v.co.x * size[0], v.co.y * size[2], v.co.z * size[1]))
        if bev: bmesh.ops.bevel(t, geom=t.edges[:], offset=min(bev, min(size) * .45), segments=seg, profile=.5, affect="EDGES")
        me = bpy.data.meshes.new("t"); t.to_mesh(me); t.free(); me.transform(Matrix.Translation(P(*c)) @ (rot.to_4x4() if rot else Matrix())); s.bm.from_mesh(me); bpy.data.meshes.remove(me); return s
    def tube(s, pts, r, n=10, flat=1., fine=4):
        """Alambre o barra por una serie de puntos, suavizada entre ellos."""
        rr = list(r) if hasattr(r, "__len__") else [r] * len(pts); S_ = np.array([(*p, w) for p, w in zip(pts, rr)], float)
        if fine > 1: u = np.linspace(0, len(S_) - 1, (len(S_) - 1) * fine + 1); i = np.minimum(u.astype(int), len(S_) - 2); f = (u - i)[:, None]; m = np.gradient(S_, axis=0); S_ = (2 * f**3 - 3 * f**2 + 1) * S_[i] + (f**3 - 2 * f**2 + f) * m[i] + (-2 * f**3 + 3 * f**2) * S_[i + 1] + (f**3 - f**2) * m[i + 1]
        q = [P(*p[:3]) for p in S_]; rr = S_[:, 3]; rows = []; up = None
        for i, p in enumerate(q):
            d = (q[min(i + 1, len(q) - 1)] - q[max(i - 1, 0)]).normalized(); up = d.orthogonal().normalized() if up is None else (up - d * up.dot(d)).normalized(); w = d.cross(up)
            rows.append([p + (up * math.cos(2 * math.pi * k / n) + w * math.sin(2 * math.pi * k / n) * flat) * rr[i] for k in range(n)])
        return s.grid(rows)
    def plate(s, prof, x0, x1, bev=.002, seg=3, cut=None):
        """Silueta de lado (z, y) con grosor en x; cut: cajas (centro, tamaño) que se le quitan."""
        t = bmesh.new(); a = [t.verts.new(P(x0, y, z)) for z, y in prof]; b = [t.verts.new(P(x1, y, z)) for z, y in prof]; n = len(prof); t.faces.new(a); t.faces.new(b[::-1]); [t.faces.new((a[i], b[i], b[(i + 1) % n], a[(i + 1) % n])) for i in range(n)]; bmesh.ops.recalc_face_normals(t, faces=t.faces)
        if bev: bmesh.ops.bevel(t, geom=[e for e in t.edges if e.calc_face_angle(0) > .3], offset=bev, segments=seg, profile=.5, affect="EDGES", clamp_overlap=True)
        me = bpy.data.meshes.new("t"); t.to_mesh(me); t.free()
        for c, z in cut or []:
            o = bpy.data.objects.new("t", me); bpy.context.collection.objects.link(o); k = bmesh.new(); bmesh.ops.create_cube(k, size=1); [setattr(v, "co", Vector((v.co.x * z[0], v.co.y * z[2], v.co.z * z[1])) + P(*c)) for v in k.verts]; w = bpy.data.meshes.new("w"); k.to_mesh(w); k.free(); q = bpy.data.objects.new("w", w); bpy.context.collection.objects.link(q)
            m = o.modifiers.new("b", "BOOLEAN"); m.operation = "DIFFERENCE"; m.object = q; m.solver = "EXACT"; me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); bpy.data.objects.remove(q)
        s.bm.from_mesh(me); return s
    def loft(s, secs, n=32, e=2.6, fine=6):
        """Secciones a lo largo de z: (z, arriba, abajo, medio ancho[, exponente]). Se suavizan entre medias."""
        S_ = np.array([(*q, *([e] if len(q) < 5 else [])) for q in secs], float); t = np.arange(len(S_)); u = np.linspace(0, len(S_) - 1, (len(S_) - 1) * fine + 1); m = np.gradient(S_, axis=0); i = np.minimum(u.astype(int), len(S_) - 2); f = (u - i)[:, None]
        C = (2 * f**3 - 3 * f**2 + 1) * S_[i] + (f**3 - 2 * f**2 + f) * m[i] + (-2 * f**3 + 3 * f**2) * S_[i + 1] + (f**3 - f**2) * m[i + 1]; rows = []
        for z, a, b, w, k in C:
            q = []
            for j in range(n): c, d = math.cos(2 * math.pi * (j + .5) / n), math.sin(2 * math.pi * (j + .5) / n); q.append(P(w * math.copysign(abs(c) ** (2 / k), c), (a + b) / 2 + (a - b) / 2 * math.copysign(abs(d) ** (2 / k), d), z))
            rows.append(q)
        return s.grid(rows)
    def done(s, mat, ang=40, weight=None):
        bmesh.ops.remove_doubles(s.bm, verts=s.bm.verts, dist=1e-6); bmesh.ops.dissolve_degenerate(s.bm, edges=s.bm.edges, dist=1e-7); bmesh.ops.recalc_face_normals(s.bm, faces=s.bm.faces); bmesh.ops.triangulate(s.bm, faces=[f for f in s.bm.faces if len(f.verts) > 4])
        me = bpy.data.meshes.new(s.name); s.bm.to_mesh(me); s.bm.free(); me.transform(Matrix.Translation((s.at, 0, 0))); o = bpy.data.objects.new(s.name, me); bpy.context.collection.objects.link(o)
        me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool)); me.set_sharp_from_angle(angle=math.radians(ang)); mat(o)
        if weight: WEIGHT[s.name] = weight
        PIECES.append((s.part, o, 1e9)); return o
def part(name, at=0., pivot=(0, 0, 0)): q = P(*pivot); JO[name] = (q.x + at, q.y, q.z)
def label(part_, name, at, pts, img, rough=.7, alpha=False, dirt=.25):
    """Papel o pintura impresa: una rejilla de puntos (filas de abajo arriba) con la imagen entera encima."""
    h, w = len(pts), len(pts[0]); me = bpy.data.meshes.new(name); me.from_pydata([P(*p) + Vector((at, 0, 0)) for r in pts for p in r], [], [(a * w + b, a * w + b + 1, a * w + w + b + 1, a * w + w + b) for a in range(h - 1) for b in range(w - 1)])
    run = lambda q: np.r_[0, np.cumsum([(P(*b) - P(*a)).length for a, b in zip(q, q[1:])])]; U_, V_ = run(pts[0]), run([r[w // 2] for r in pts]); U_, V_ = U_ / U_[-1], V_ / V_[-1]      # por su largo real: la letra no se estira
    uv = me.uv_layers.new(name="D"); [setattr(uv.data[l.index], "uv", (U_[l.vertex_index % w], V_[l.vertex_index // w])) for l in me.loops]; me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool))
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); stuff((.8, .8, .8), rough, dirt=dirt, image=img, edge=0, grain=.00002)(o); PIECES.append((part_, o, 1e9)); return o

# ---------------- Materiales ----------------
def stuff(base, rough=.5, metal=0., worn=None, edge=.0011, rust=0., dirt=.2, grain=.00006, var=.25, relief=None, tint=None, image=None, scale=1., wear=.5):
    """Todo se hornea desde aquí. worn: color del canto gastado; edge: su ancho; relief(n, co) y tint(n, co, color): dibujo propio en relieve (m) o en color."""
    def make(o):
        m = bpy.data.materials.new("m_" + o.name); m.use_nodes = True; t = m.node_tree; N = t.nodes; L = t.links.new; b = next(x for x in N if x.type == "BSDF_PRINCIPLED"); n = Nodes(t); co = N.new("ShaderNodeTexCoord").outputs["Object"]
        c = n.mix(tuple(x * (1 - var) for x in base), tuple(min(1, x * (1 + var)) for x in base), n.noise(co, 45 * scale, .35, .65)); ro, me = (rough,) * 3, (metal,) * 3
        if image: u = N.new("ShaderNodeUVMap"); u.uv_map = "D"; i = N.new("ShaderNodeTexImage"); i.image = image; L(u.outputs[0], i.inputs[0]); c = i.outputs[0]
        if tint: c = tint(n, co, c)
        ro = n.mix((rough * .82,) * 3, (min(1, rough * 1.2),) * 3, n.noise(co, 90 * scale, .35, .65))
        if worn and edge:
            v = N.new("ShaderNodeBevel"); v.samples = 12; v.inputs[0].default_value = edge; g = N.new("ShaderNodeNewGeometry"); d = N.new("ShaderNodeVectorMath"); d.operation = "DOT_PRODUCT"; L(v.outputs[0], d.inputs[0]); L(g.outputs["Normal"], d.inputs[1])
            w = n.op("MULTIPLY", n.rng(d.outputs["Value"], .992, .93), n.noise(co, 160 * scale, .30, .62)); w = n.op("ADD", w, n.op("MULTIPLY", n.noise(co, 60 * scale, .66, .72), wear * .5)); c = n.mix(c, worn, w); ro = n.mix(ro, (.42,) * 3, w); me = n.mix(me, (1.,) * 3, w)
        if rust: r = n.op("ADD", n.op("MULTIPLY", n.noise(co, 38 * scale, .70 - .25 * rust, .80 - .2 * rust), 1.), n.op("MULTIPLY", n.noise(co, 260 * scale, .62, .74), .6 * rust)); c = n.mix(c, n.mix((.045, .019, .010), (.14, .050, .018), n.noise(co, 300 * scale, .35, .65)), r); ro = n.mix(ro, (.9,) * 3, r); me = n.mix(me, (0.,) * 3, r)
        d = n.op("MULTIPLY", n.noise(co, 24 * scale, .42, .72), dirt); c = n.mix(c, (.040, .034, .026), d); ro = n.mix(ro, (.86,) * 3, d); me = n.mix(me, (0.,) * 3, d)
        f = N.new("ShaderNodeMixRGB"); f.name = "TONO"; f.inputs[0].default_value = 0; n.put(c, f.inputs[1]); k = N.new("ShaderNodeCombineColor"); k.name = "BRILLO"; [L(q, k.inputs[i]) if hasattr(q, "node") else setattr(k.inputs[i], "default_value", q[0]) for i, q in enumerate((me, ro))]
        L(f.outputs[0], b.inputs["Base Color"]); s = N.new("ShaderNodeSeparateColor"); L(k.outputs[0], s.inputs[0]); L(s.outputs[0], b.inputs["Metallic"]); L(s.outputs[1], b.inputs["Roughness"])
        h = n.op("MULTIPLY", n.noise(co, 700 * scale, 0, 1), grain, False)
        if relief: h = n.op("ADD", h, relief(n, co), False)
        u = N.new("ShaderNodeBump"); u.inputs["Strength"].default_value = 1; u.inputs["Distance"].default_value = 1; L(h, u.inputs["Height"]); L(u.outputs[0], b.inputs["Normal"]); o.data.materials.clear(); o.data.materials.append(m)
    return make
class Nodes:
    """Atajos para cablear nodos."""
    def __init__(s, t): s.t, s.N, s.L = t, t.nodes, t.links.new
    def put(s, q, k): s.L(q, k) if hasattr(q, "node") else setattr(k, "default_value", (*q, 1) if hasattr(q, "__len__") and len(q) == 3 and k.type == "RGBA" else q)
    def mix(s, a, c, f): x = s.N.new("ShaderNodeMixRGB"); [s.put(q, x.inputs[i]) for i, q in enumerate((f, a, c))]; return x.outputs[0]
    def op(s, k, a, c=0., clamp=True): x = s.N.new("ShaderNodeMath"); x.operation = k; x.use_clamp = clamp; [s.put(q, x.inputs[i]) for i, q in enumerate((a, c))]; return x.outputs[0]
    def rng(s, q, a, b, c=0., d=1.): x = s.N.new("ShaderNodeMapRange"); [setattr(x.inputs[i + 1], "default_value", v) for i, v in enumerate((a, b, c, d))]; s.L(q, x.inputs[0]); return x.outputs[0]
    def noise(s, co, sc, lo, hi, sq=None, det=5):
        if sq: k = s.N.new("ShaderNodeVectorMath"); k.operation = "MULTIPLY"; k.inputs[1].default_value = sq; s.L(co, k.inputs[0]); co = k.outputs[0]
        x = s.N.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value = sc; x.inputs["Detail"].default_value = det; s.L(co, x.inputs["Vector"]); return s.rng(x.outputs[0], lo, hi) if (lo, hi) != (0, 1) else x.outputs[0]
    def xyz(s, co): x = s.N.new("ShaderNodeSeparateXYZ"); s.L(co, x.inputs[0]); return x.outputs[0], x.outputs[2], x.outputs[1]      # en ejes de Unity
    def picture(s, a, b, box, img, outside=1.):
        """Lee una imagen proyectada: a de box[0] a box[1], b de box[2] a box[3]."""
        c = s.N.new("ShaderNodeCombineXYZ"); s.L(s.rng(a, box[0], box[1]), c.inputs[0]); s.L(s.rng(b, box[2], box[3]), c.inputs[1]); i = s.N.new("ShaderNodeTexImage"); i.image = img; i.image.colorspace_settings.name = "Non-Color"; s.L(c.outputs[0], i.inputs[0]); return i.outputs[0]
    def band(s, q, a, b, soft_=.0015): return s.op("MULTIPLY", s.rng(q, a, a + soft_), s.rng(q, b, b - soft_))
    def wave(s, q, step, off=0.): return s.op("ADD", s.op("MULTIPLY", s.op("SINE", s.op("ADD", s.op("MULTIPLY", q, 2 * math.pi / step, False), off, False), 0, False), .5, False), .5, False)
    def diamonds(s, a, b, step, depth): return s.op("MULTIPLY", s.op("MULTIPLY", s.wave(s.op("ADD", a, s.op("MULTIPLY", b, .6, False), False), step), s.wave(s.op("SUBTRACT", a, s.op("MULTIPLY", b, .6, False), False), step)), depth, False)

BLUED = dict(base=(.030, .032, .037), rough=.34, metal=1., worn=(.42, .41, .39), edge=.0009, dirt=.12, rust=.10, wear=.25)
STEEL = dict(base=(.42, .41, .39), rough=.36, metal=1., worn=(.72, .71, .68), dirt=.16, rust=.14, var=.12)
CHROME = dict(base=(.62, .62, .61), rough=.16, metal=1., worn=(.8, .8, .8), dirt=.12)
DARK = dict(base=(.045, .047, .050), rough=.48, metal=.85, worn=(.40, .39, .37), dirt=.2)
BRASS = dict(base=(.55, .36, .12), rough=.30, metal=1., worn=(.80, .60, .28), dirt=.25)
RUBBER = dict(base=(.020, .020, .021), rough=.82, dirt=.22, grain=.00010)
RED = dict(base=(.30, .022, .018), rough=.42, worn=(.40, .39, .37), edge=.0014, dirt=.22, rust=.12)
YELLOW = dict(base=(.62, .36, .035), rough=.45, worn=(.35, .33, .30), dirt=.25)
BLACK = dict(base=(.004, .004, .004), rough=.9, dirt=.1)
def wood(relief=None, base=(.092, .036, .015)):
    """Nogal viejo: veta fina a lo largo de z, nudos suaves, poro oscuro y aceite gastado."""
    def tint(n, co, c):
        warp = n.noise(co, 15, 0, 1, (1, .16, 1), 3); x, y, z = n.xyz(co); q = n.op("ADD", n.op("ADD", y, n.op("MULTIPLY", x, .4, False), False), n.op("MULTIPLY", warp, .16, False), False)
        v = n.op("ADD", n.op("MULTIPLY", n.wave(q, .0150), .55), n.op("MULTIPLY", n.wave(q, .0047, 1.3), .45)); v = n.op("ADD", n.op("MULTIPLY", v, .7), n.op("MULTIPLY", n.noise(co, 60, .3, .7, (1, .12, 1)), .3))
        c = n.mix(tuple(q * .55 for q in base), tuple(q * 1.5 for q in base), v); c = n.mix(c, tuple(q * .22 for q in base), n.op("MULTIPLY", n.noise(co, 700, .56, .66, (1, .035, 1)), .7)); return n.mix(c, tuple(q * 2.0 for q in base), n.op("MULTIPLY", n.noise(co, 12, .55, .78, (1, .3, 1)), .30))
    return stuff(base, .40, tint=tint, worn=(.22, .12, .055), edge=.0016, dirt=.20, wear=.08, relief=relief, grain=.00003)

# ---------------- Fotos y salida ----------------
def together():
    """Copias de las piezas, montadas como se verán (SHOW: parte -> matriz en Blender) para las fotos y la ventana."""
    out = []
    for p, o, _ in PIECES:
        if p not in SHOW: continue
        for M in (SHOW[p] if isinstance(SHOW[p], list) else [SHOW[p]]): q = o.copy(); q.name = "V_" + o.name; bpy.context.collection.objects.link(q); q.hide_render = False; q.hide_set(False); q.matrix_world = M @ Matrix.Translation(-Vector(JO[p])); out.append(q)
    for _, o, _ in PIECES: o.hide_render = True; o.hide_set(True)
    return out
def studio(size=.5):
    sc = bpy.context.scene; w = sc.world or bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; g = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); g.inputs[0].default_value = (.42, .47, .55, 1); g.inputs[1].default_value = .55
    for at, e, s in (((-1.4, -1.6, 2.0), 26, .6), ((1.8, -.8, .9), 12, 1.0), ((.3, 1.8, 1.4), 20, .5)):
        l = bpy.data.lights.new("l", "AREA"); l.energy = e * size * size * 4; l.size = s * size * 2; q = bpy.data.objects.new("Luz", l); sc.collection.objects.link(q); q.location = Vector(at) * size; q.rotation_euler = (-Vector(at)).to_track_quat("-Z", "Y").to_euler()
    return sc
def gpu(sc, samples=48):
    sc.render.engine = "CYCLES"; p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "OPTIX"; p.get_devices()
    for x in p.devices: x.use = x.type == "OPTIX"
    sc.cycles.device = "GPU"; sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "AgX"
def shoot(file, views, res=(1500, 760), size=.5, samples=48):
    """views: nombre -> (desde, hacia, focal)."""
    made = together(); sc = studio(size); gpu(sc, samples); c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera = c; c.data.clip_start = .01; sc.render.resolution_x, sc.render.resolution_y = res; os.makedirs(os.path.dirname(file), exist_ok=True)
    for n, (a, b, f) in views.items(): c.location = a; c.rotation_euler = (Vector(b) - Vector(a)).to_track_quat("-Z", "Y").to_euler(); c.data.lens = f; sc.render.filepath = f"{file}_{n}.png"; bpy.ops.render.render(write_still=True); say("foto", n)
