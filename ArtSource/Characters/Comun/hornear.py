"""Paso 2. UV, horneado de texturas, LOD, archivo final y FBX.  blender -b trabajo.blend --python hornear.py -- <carpeta Comun> <Nombre> <salida.blend> <carpeta de Unity> [tamaño]"""
import sys, os, zlib, struct, time; HERE, NAME, OUT, TEX = sys.argv[sys.argv.index("--") + 1:][:4]; sys.path.insert(0, HERE)
from lib import *
def rgb(*c): c = np.array(c) / 255; return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
SIZE = int(sys.argv[-1]) if sys.argv[-1].isdigit() else 2048
os.makedirs(TEX, exist_ok=True); sc = bpy.context.scene; t0 = time.time()
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.use_denoising = False
try:                                                                              # con tarjeta gráfica tarda mucho menos
    pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices()
    for d in pr.devices: d.use = d.type == "OPTIX"
    if any(d.use for d in pr.devices): sc.cycles.device = "GPU"
except Exception as e: print("sin GPU:", e)
print("horneado con", sc.cycles.device)
REAL = "tiras" in bpy.data.collections                                            # personaje de realista.py: melena y pestañas de MakeHuman, gestos de la cara propios
if REAL: from realista_final import *
LO, HI = {o.name: o for o in bpy.data.collections["lo"].objects}, {o["de"]: o for o in bpy.data.collections["hi"].objects}
arm, accent = bpy.data.objects["Armature"], bpy.data.objects["Accent"]
def facing(o, tree):
    """De 1 a -1: cuánto coinciden sus caras con las de la superficie de referencia más cercana."""
    s = w = 0.0; n = len(o.data.polygons)
    for i in (range(n) if n < 1500 else np.random.default_rng(1).integers(n, size=1500)): p = o.data.polygons[int(i)]; q, m, f, d = tree.find_nearest(p.center); s += p.area * p.normal.dot(m); w += p.area
    return s / w
cloth_t = bvh(LO["Overol"])
for n, o in LO.items():                                                           # placas, bolsillos y cuellos son láminas abiertas: deben mirar hacia fuera
    if n in ("Overol", "Cabeza", "Melena", "Cejas", "Pestanas", "Antebrazo", "Antebrazo_R", "Guante", "Guante_R", "Faldon", "Casaca", *(("Pantalon", "Zapatos", "Ojos") if REAL else ())): continue
    bm = bmesh.new(); bm.from_mesh(o.data); closed = not any(e.is_boundary for e in bm.edges); v = bm.calc_volume(signed=True); bm.free()
    if (v if closed else facing(o, cloth_t)) < 0: o.data.flip_normals(); shade(o); print("vuelta", n)
    if facing(HI[n], bvh(o)) < 0: HI[n].data.flip_normals(); print("vuelta detallada", n)
def lift(o, under, gap):
    """Separa una cinta de la ropa ligera de debajo para que no se hunda a trozos."""
    j = [copy(u, "u") for u in under]; only(*j); bpy.context.view_layer.objects.active = j[0]
    if len(j) > 1: bpy.ops.object.join()
    t = bvh(j[0]); P, N = verts(o), normals(o); D, need = np.zeros_like(P), np.zeros(len(P))
    for i, p in enumerate(P):
        q, n, f, d = t.find_nearest(Vector(p)); D[i] = n
        if float(np.dot(N[i], n)) > 0.3: need[i] = np.clip(gap - float((Vector(p) - q).dot(n)), 0, 0.022)
    near = np.linalg.norm(P[:, None] - P[None], axis=2) < 0.028; up = np.where(near, need[None], 0).max(1); up = (near * up[None]).sum(1) / near.sum(1); set_verts(o, P + D * np.maximum(up, need)[:, None]); bpy.data.objects.remove(j[0]); print("cinta", o.name, "%.4f" % up.max())
def drop(n): return LO.pop(n), HI.pop(n)
hair, lash = drop("Melena") if "Melena" in LO else None, None
if "Cejas" in LO and tris(LO["Cejas"]) < 100:                                     # cejas pelo a pelo: van pintadas en la cara, sin geometría
    a, b = drop("Cejas"); h = HI["Cabeza"]; bpy.data.objects.remove(a); only(h, b); bpy.context.view_layer.objects.active = h; bpy.ops.object.join()
if "Pestanas" in LO and tris(LO["Pestanas"]) < 100: lash = drop("Pestanas")


def png(path, A):
    A = (np.clip(A, 0, 1) * 255 + 0.5).astype(np.uint8)[::-1]; h, w, c = A.shape
    raw = np.concatenate([np.zeros((h, 1), np.uint8), A.reshape(h, -1)], 1).tobytes(); ch = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, {3: 2, 4: 6}[c], 0, 0, 0)) + ch(b"IDAT", zlib.compress(raw, 6)) + ch(b"IEND", b""))


def srgb(x): x = np.clip(x, 0, 1); return np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - 0.055)


def material(name):
    m = bpy.data.materials.new(name); m.use_nodes = True; return m, m.node_tree


src, nt = material("Detalle"); N = nt.nodes; N.clear(); out = N.new("ShaderNodeOutputMaterial"); em = N.new("ShaderNodeEmission")
cA, mA = N.new("ShaderNodeVertexColor"), N.new("ShaderNodeVertexColor"); cA.layer_name, mA.layer_name = "Col", "Mat"
bs = N.new("ShaderNodeBsdfPrincipled"); bp = N.new("ShaderNodeBump"); no = N.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = 260; sep = N.new("ShaderNodeSeparateColor"); geo = N.new("ShaderNodeTexCoord")
nt.links.new(geo.outputs["Object"], no.inputs["Vector"]); nt.links.new(mA.outputs["Color"], sep.inputs[0]); nt.links.new(no.outputs[0], bp.inputs["Height"]); nt.links.new(sep.outputs[2], bp.inputs["Strength"]); bp.inputs["Distance"].default_value = 0.0007; nt.links.new(bp.outputs[0], bs.inputs["Normal"])

def load_material(atlas):
    # material final (Blender) con las mismas texturas que usará Unity
    M, t = material(NAME + "_" + atlas); b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); im = {}
    for k in ("BaseColor", "Normal", "Mask"):
        n = t.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(f"{TEX}/T_{NAME}_{atlas}_{k}.png"); im[k] = n
        if k != "BaseColor": n.image.colorspace_settings.name = "Non-Color"
        if k == "Mask": n.image.alpha_mode = "CHANNEL_PACKED"
    s = t.nodes.new("ShaderNodeSeparateColor"); inv = t.nodes.new("ShaderNodeInvert"); nm = t.nodes.new("ShaderNodeNormalMap")
    for a_, b_ in ((im["BaseColor"].outputs[0], b.inputs["Base Color"]), (im["Mask"].outputs[0], s.inputs[0]), (s.outputs[0], b.inputs["Metallic"]), (im["Mask"].outputs[1], inv.inputs["Color"]), (inv.outputs[0], b.inputs["Roughness"]), (im["Normal"].outputs[0], nm.inputs["Color"]), (nm.outputs[0], b.inputs["Normal"])): t.links.new(a_, b_)
    return M


final = {}
for atlas, size in (("Ropa", SIZE), ("Cabeza", SIZE)):
    parts = [o for o in LO.values() if o["atlas"] == atlas and not o.name.endswith("_R")]
    for o in parts + [o for o in LO.values() if o["atlas"] == atlas and o.name.endswith("_R")]:
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    for o in parts:
        me = o.data
        if REAL and o.name in ("Cabeza", "Antebrazo") and me.uv_layers: me.uv_layers[0].name = "UVMap"
        own = "UVMap" in me.uv_layers and o.name in ("Overol", "Cabeza", "Guante", "Antebrazo", "Cejas")
        for u in [u.name for u in me.uv_layers if u.name != "UVMap"]: me.uv_layers.remove(me.uv_layers[u])
        if not me.uv_layers: me.uv_layers.new(name="UVMap")
        only(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
        if not own: bpy.ops.uv.smart_project(angle_limit=math.radians(78 if REAL and o.name in ("Overol", "Pantalon", "Bandolera", "Cinturon") else 60), island_margin=0.0, scale_to_bounds=False)
        bpy.ops.object.mode_set(mode="OBJECT")
    only(*parts); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode="OBJECT")
    if atlas == "Cabeza":                       # la cara recibe más detalle que el antebrazo
        for o in parts:
            k = {"Antebrazo": 0.6, "Cabeza": 1.0}.get(o.name, 1.2); uv = o.data.uv_layers[0].data
            for l in uv: l.uv = l.uv * k
    only(*parts); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(udim_source="CLOSEST_UDIM", rotate=True, scale=True, margin_method="FRACTION", margin=0.0025, shape_method="CONCAVE"); bpy.ops.object.mode_set(mode="OBJECT")
    if os.environ.get("SIN_HORNEAR"): final[atlas] = load_material(atlas); continue       # para repasar solo mallas y pesos con las texturas ya hechas
    # copias separadas entre sí para que ninguna pieza ensucie a otra
    L, H = [], []
    for i, o in enumerate(parts):
        for s, kind in ((o, L), (HI[o.name], H)):
            c = copy(s, "x"); c.location = (3.0 * (i + 1), 0, 0); c.data.materials.clear(); kind.append(c)
    print("caras altas", sum(len(o.data.polygons) for o in H)); low, high = L[0], H[0]; only(*L); bpy.ops.object.join(); only(*H); bpy.ops.object.join(); high.data.materials.append(src)
    for c in ("lo", "hi"): bpy.context.view_layer.layer_collection.children[c].exclude = True
    tgt, tn = material("Destino" + atlas); low.data.materials.append(tgt); node = tn.nodes.new("ShaderNodeTexImage"); tn.nodes.active = node; got = {}
    def bake(kind, link, samples=1, selected=True):
        im = bpy.data.images.new(kind, size, size, float_buffer=True, is_data=True); node.image = im; nt.links.clear() if False else None
        for l in list(out.inputs[0].links): nt.links.remove(l)
        if link is not None:
            for l in list(em.inputs[0].links): nt.links.remove(l)
            nt.links.new(link, em.inputs[0]); nt.links.new(em.outputs[0], out.inputs[0])
        else: nt.links.new(bs.outputs[0], out.inputs[0])
        sc.cycles.samples = samples; only(low, high) if selected else only(low)
        bpy.context.view_layer.objects.active = low
        bpy.ops.object.bake(type={"n": "NORMAL", "ao": "AO"}.get(kind, "EMIT"), use_selected_to_active=selected, cage_extrusion=0.010, max_ray_distance=0.0, margin=8, margin_type="EXTEND", normal_space="TANGENT")
        a = np.empty(size * size * 4, np.float32); im.pixels.foreach_get(a); got[kind] = a.reshape(size, size, 4)[..., :3].astype(float); print("  ", atlas, kind, round(time.time() - t0))
    bake("c", cA.outputs[0]); bake("m", mA.outputs[0]); bake("n", None, 4)
    bpy.data.objects.remove(high); bpy.data.objects.remove(low)
    # sombra de contacto con todo el personaje montado
    for c in ("lo", "hi"): bpy.context.view_layer.layer_collection.children[c].exclude = c == "hi"
    low = [copy(o, "y") for o in parts]; hidden = parts
    if REAL and atlas == "Ropa":                                                  # la sombra se calcula con las cintas ya encima de la tela; si no, salen negras donde se hunden
        for o, c in zip(parts, low):
            if o.name in ("Bandolera", "Fonendo", "Cinturon"): lift(c, [LO["Overol"]], 0.0035)
    [setattr(o, "hide_render", True) for o in hidden]
    for o in low: o.data.materials.clear()
    j = low[0]; only(*low); bpy.ops.object.join(); low = j; low.data.materials.append(tgt); accent.hide_render = True
    if not sc.world: sc.world = bpy.data.worlds.new("w")
    sc.world.light_settings.distance = 0.12; bake("ao", None, 24, False); bpy.data.objects.remove(low); [setattr(o, "hide_render", False) for o in hidden]
    # texels donde el horneado no encontró la malla detallada (rugosidad 0: imposible, el mínimo es 0,02): se rellenan con lo de alrededor
    ok = got["m"][..., 0] > 0.012
    got["n"][~ok] = (0.5, 0.5, 1.0) + (1.0,) * (got["n"].shape[2] - 3)
    for _ in range(48):
        s = sum(np.roll(ok, d, a) for d, a in ((1, 0), (-1, 0), (1, 1), (-1, 1))); new = ~ok & (s > 0)
        if not new.any(): break
        for k in ("c", "m"):
            g = got[k]; tot = np.zeros((int(new.sum()), g.shape[2]), np.float32)
            for d, a in ((1, 0), (-1, 0), (1, 1), (-1, 1)): tot += np.where(np.roll(ok, d, a)[new][:, None], np.roll(g, d, a)[new], 0)
            g[new] = tot / s[new][:, None]
        ok = ok | new
    ao = got["ao"].mean(2); ao = (ao + sum(np.roll(ao, s, a) for s, a in ((1, 0), (-1, 0), (1, 1), (-1, 1)))) / 5; ao = np.clip(ao * 1.08, 0, 1)
    png(f"{TEX}/T_{NAME}_{atlas}_BaseColor.png", srgb(got["c"] * (0.60 + 0.40 * ao)[..., None])); png(f"{TEX}/T_{NAME}_{atlas}_Normal.png", got["n"])
    m = got["m"]; png(f"{TEX}/T_{NAME}_{atlas}_Mask.png", np.stack([m[..., 1], ao, np.zeros_like(ao), 1 - m[..., 0]], -1))
    final[atlas] = load_material(atlas)

# las piezas reflejadas comparten textura con su pareja
for o in LO.values():
    if o.name.endswith("_R"):
        a = LO[o.name[:-2]]; uva = a.data.uv_layers[0].data
        for u in list(o.data.uv_layers): o.data.uv_layers.remove(u)
        uvb = o.data.uv_layers.new(name="UVMap").data; key = {tuple(sorted(p.vertices)): {a.data.loops[i].vertex_index: uva[i].uv.copy() for i in p.loop_indices} for p in a.data.polygons}
        miss = 0; near = {a.data.loops[i].vertex_index: uva[i].uv.copy() for p in a.data.polygons for i in p.loop_indices}
        for p in o.data.polygons:
            k = key.get(tuple(sorted(p.vertices)))
            if k is None: miss += 1; k = near                          # diagonal distinta
            for i in p.loop_indices: uvb[i].uv = k[o.data.loops[i].vertex_index]
        if miss: print("AVISO reflejo", o.name, miss)
for o in LO.values(): o.data.materials.clear(); o.data.materials.append(final[o["atlas"]])

# cintas y diadema se separan después de hornear: así cada una conserva su textura
if "Diadema" in LO: P = verts(LO["Diadema"]); c = np.array([0, P[:, 1].mean(), P[:, 2].min()]); d = P - c; set_verts(LO["Diadema"], P + 0.006 * d / np.linalg.norm(d, axis=1)[:, None])   # por encima del pelo suelto
cloth = [LO[n] for n in ("Overol", "Casaca", "Chaleco") if n in LO]
for n in ("Bandolera", "Fonendo", "TiranteI", "TiranteD") + (("Cinturon",) if REAL else ()):
    if n in LO: lift(LO[n], cloth, 0.0035)
lift(accent, [LO[n] for n in ("Overol", "Chaleco", "Brazal", "Brazal_R", "Mochila", "Radio") if n in LO], 0.0025)

# ---------- pelo suelto y pestañas: tiras con transparencia recortada ----------
def hair_texture(path, G, lashes):
    """Cuatro mechones distintos pintados hebra a hebra; G es el color de la raíz (0) a la punta. La franja de abajo es de pestañas."""
    n = 1024; R = np.random.default_rng(7); C = np.zeros((n, n, 3)); A = np.zeros((n, n)); X = np.arange(256)
    base = np.stack([np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(G)), G[:, k]) for k in range(3)], 1); C[:] = base[:, None] * 0.55
    for v in range(4):
        for h in range(150):
            o = np.clip(R.normal(0, 0.45), -0.96, 0.96); end = int(n * (R.uniform(0.72, 0.99) - 0.10 * abs(o))); y = np.arange(end); u = y / end; wob = 5 * np.sin(u * R.uniform(3, 9) + R.uniform(0, 6)) * u + R.normal(0, 7) * u ** 2
            x = 128 + o * 116 * (0.86 + 0.14 * np.sin(u * 3)) + wob; w = R.uniform(1.3, 2.7) * (1 - 0.75 * smooth(0.80, 1.0, u)); a = np.clip(w[:, None] - np.abs(X[None] - x[:, None]) + 0.5, 0, 1) * (y > R.uniform(0, 0.05) * n)[:, None]; c = base[y] * R.uniform(0.62, 1.42)
            sh = 1 - 0.35 * np.abs(X[None] - x[:, None]) / w[:, None].clip(0.5); s = (slice(0, end), slice(256 * v, 256 * v + 256)); C[s] = C[s] * (1 - a[..., None]) + (c[:, None] * sh.clip(0.4)[..., None]) * a[..., None]; A[s] = np.maximum(A[s], a)
    if lashes:
        L = np.zeros((64, n)); xs = np.arange(n)
        for h in range(70): x0 = R.uniform(0, n); u = np.arange(64) / 64 / R.uniform(0.7, 1); L = np.maximum(L, np.clip((4.2 * (1 - u) + 0.3)[:, None] - np.abs(xs[None] - x0 - 26 * (u ** 2)[:, None]), 0, 1) * (u < 1)[:, None])
        L[:7] = 1; A[-64:] = L[::1]; C[-64:] = rgb(26, 19, 17)
    png(path, np.concatenate([srgb(C), A[..., None]], -1)[::-1])                   # v = 1 en la raíz


cards = []
def card(o, uv):
    for u in list(o.data.uv_layers): o.data.uv_layers.remove(u)
    vi = np.empty(len(o.data.loops), np.int32); o.data.loops.foreach_get("vertex_index", vi); o.data.uv_layers.new(name="UVMap").data.foreach_set("uv", uv[vi].astype(np.float32).ravel()); cards.append(o)
if hair or lash:
    G = np.tile(rgb(60, 50, 45), (2, 1))
    if hair:
        lo, hi = hair; c = np.empty(len(hi.data.vertices) * 4, np.float32); hi.data.color_attributes["Col"].data.foreach_get("color", c); c = c.reshape(-1, 4)[:, :3]; G = np.median(c.reshape(-1, 72, 3), 0)[::2]
        bm = bmesh.new(); bm.from_mesh(lo.data); bm.verts.ensure_lookup_table(); uv = np.zeros((len(bm.verts), 2)); seen = set(); k = 0; R = np.random.default_rng(2)
        for v in bm.verts:                                                         # cada mechón, su tira
            if v.index in seen: continue
            st, isl = [v], {v.index}
            while st:
                for e in st.pop().link_edges:
                    for w in e.verts:
                        if w.index not in isl: isl.add(w.index); st.append(w)
            seen |= isl; I = np.array(sorted(isl)); m = len(I) // 2; q = R.integers(4); f = R.random() < 0.5
            for j in range(m): uv[I[2 * j]] = ((q + (0.98 if f else 0.02)) / 4, 1 - 0.93 * j / (m - 1)); uv[I[2 * j + 1]] = ((q + (0.02 if f else 0.98)) / 4, 1 - 0.93 * j / (m - 1))
            k += 1
        bm.free(); card(lo, uv); print("mechones", k); bpy.data.objects.remove(hi)
    if lash:
        lo, hi = lash; n = len(lo.data.vertices); I = np.arange(n) % (n // 2); card(lo, np.stack([(I // 3) / 8 * 0.98 + 0.01, 0.0605 - (I % 3) * 0.029], 1)); bpy.data.objects.remove(hi)
    hair_texture(f"{TEX}/T_{NAME}_Pelo_BaseColor.png", G, bool(lash))
    hm, t_ = material(NAME + "_Pelo"); b = next(n for n in t_.nodes if n.type == "BSDF_PRINCIPLED"); im = t_.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(f"{TEX}/T_{NAME}_Pelo_BaseColor.png"); gt = t_.nodes.new("ShaderNodeMath"); gt.operation = "GREATER_THAN"; gt.inputs[1].default_value = 0.4
    t_.links.new(im.outputs[0], b.inputs["Base Color"]); t_.links.new(im.outputs[1], gt.inputs[0]); t_.links.new(gt.outputs[0], b.inputs["Alpha"]); b.inputs["Roughness"].default_value = 0.72; b.inputs["Specular IOR Level"].default_value = 0.2
    for o in cards: o.data.materials.clear(); o.data.materials.append(hm)


def round_normals(o):
    """La melena recibe la luz como un volumen redondo, no tira a tira (así no salen tiras blancas y negras sueltas)."""
    me = o.data; slot = next((i for i, m in enumerate(me.materials) if m.name.endswith("_Pelo")), None)
    if slot is None or HAIR is None: return
    H = HAIR; cz = H[:, 2].max() - 0.115; cy = H[H[:, 2] > cz][:, 1].mean(); V = verts(o); D = V - np.array([0, cy, cz]); D[:, 2] = np.where(D[:, 2] > 0, D[:, 2], 0.03); D /= np.linalg.norm(D, axis=1, keepdims=True) + 1e-9
    N = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get("vector", N); N = N.reshape(-1, 3); vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", vi)
    lashes = V[:, 1] < cy - 0.105                                                 # las pestañas conservan la suya
    for f in me.polygons:
        if f.material_index == slot:
            for l in f.loop_indices:
                if not lashes[vi[l]]: N[l] = D[vi[l]]
    me.normals_split_custom_set(N.tolist())
def outward(o):
    H = verts(o); cz = H[:, 2].max() - 0.115; cy = H[H[:, 2] > cz][:, 1].mean(); bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
    for f in bm.faces:
        c = f.calc_center_median(); d = Vector((c.x, c.y - cy, max(c.z - cz, 0)))
        if f.normal.dot(d) < 0: f.normal_flip()
    bm.to_mesh(o.data); bm.free()
if hair: outward(hair[0])
if REAL: cards = strips(NAME, TEX, png, material); LO["Ojos"].data.attributes.new("ojo", "INT", "POINT").data.foreach_set("value", [1] * len(LO["Ojos"].data.vertices))


def bind(o):
    o.parent = arm; o.matrix_parent_inverse = Matrix(); o.modifiers.new("Armature", "ARMATURE").object = arm
    only(o); bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
def fuse(objs, name):
    objs = [copy(o, "z") for o in objs]; b = objs[0]; only(*objs); bpy.context.view_layer.objects.active = b; bpy.ops.object.join(); b.name = b.data.name = name
    for a in list(b.data.attributes):
        if a.name in ("Col", "Mat"): b.data.attributes.remove(a)
    return b
def thin(o):
    """Pelo lejano: la mitad de mechones, más anchos."""
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); seen = set(); k = 0; dead = []
    for v in bm.verts:
        if v.index in seen: continue
        st, isl = [v], [v]; seen.add(v.index)
        while st:
            for e in st.pop().link_edges:
                for w in e.verts:
                    if w.index not in seen: seen.add(w.index); st.append(w); isl.append(w)
        k += 1
        if k % 2: dead += isl; continue
        isl.sort(key=lambda v: v.index)
        for a, b in zip(isl[::2], isl[1::2]): m = (a.co + b.co) / 2; a.co = m + (a.co - m) * 1.8; b.co = m + (b.co - m) * 1.8
    bmesh.ops.delete(bm, geom=dead, context="VERTS"); bm.to_mesh(o.data); bm.free(); return o
o = LO['Overol']; set_verts(o, verts(o) - normals(o) * (0.0012 if REAL else 0.0025))
if REAL: o = LO['Pantalon']; set_verts(o, verts(o) - normals(o) * 0.0045 * smooth(0.76, 0.82, verts(o)[:, 2])[:, None])   # solo bajo la casaca                  # el traje ligero no asoma por encima de correas y placas
solid_ = list(LO.values()); big = [o for o in cards if o.name == "Melena"]; hairs = sum(tris(o) for o in big); lods = []
for i, n in ((0, 0), (1, 12000), (2, 4000)):
    b = fuse(solid_, "x")
    if i: b = decimate(b, n - (hairs if i == 1 else hairs // 2))
    extra = cards if i == 0 else big if i == 1 else [thin(copy(o, "w")) for o in big]
    if REAL and i: extra = [decimate(copy(o, 'w'), 1900 // i) for o in big]
    lods.append(fuse([b] + list(extra), f"Body_LOD{i}"))
am, t = material(NAME + "_Color"); b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); b.inputs["Base Color"].default_value = (0.05, 0.22, 0.36, 1); b.inputs["Roughness"].default_value = 0.85; accent.data.materials.clear(); accent.data.materials.append(am); accent.hide_render = False
only(accent); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(); bpy.ops.object.mode_set(mode="OBJECT"); accent.name = accent.data.name = "Accent"; lods.append(accent)
HAIR = verts(big[0]) if big and not REAL else None
keep = set(lods) | {arm}
for o in list(bpy.data.objects):
    if o not in keep: bpy.data.objects.remove(o)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for o in keep:
    if o.name not in sc.collection.objects: sc.collection.objects.link(o)
for o in lods: assert not {g.name for g in o.vertex_groups} - set(arm.data.bones.keys()), 'hay pesos sin hueso'
for o in lods: bind(o); shade(o); round_normals(o) if o.name != 'Accent' else None; print(o.name, tris(o), "materiales", [m.name for m in o.data.materials])
if REAL: finish(lods[:3], bpy.data.filepath.replace('.blend', '.npz'), NAME)
for o in lods[1:3]: o.hide_render = True
bpy.data.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True)
# FBX: valores validados en la etapa 1 (Docs/CHARACTER_3D_PIPELINE.md, 5.2). Se gira 180 grados porque Unity lo recibiría de espaldas.
arm.matrix_world = Matrix.Rotation(math.pi, 4, "Z") @ arm.matrix_world
if REAL: arm.matrix_world = Matrix(); turn_all(arm, lods)                          # con gestos no vale transform_apply
else: only(arm, *lods); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
only(arm, *lods)
bpy.ops.export_scene.fbx(filepath=f"{TEX}/CH_{NAME}.fbx", use_selection=True, object_types={"ARMATURE", "MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=False,
    mesh_smooth_type="FACE", use_triangles=True, use_armature_deform_only=True, add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", bake_anim=False, path_mode="STRIP", embed_textures=False)
B = arm.data.bones; print("FBX", NAME, "huesos", len(B), "puntas y %.3f" % B["SW_LeftToes"].head_local.y, "malla y %.3f..%.3f" % (verts(lods[0])[:, 1].min(), verts(lods[0])[:, 1].max()), "TOTAL", round(time.time() - t0), "s")
