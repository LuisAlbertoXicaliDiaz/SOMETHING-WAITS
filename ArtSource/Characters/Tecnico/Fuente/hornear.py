"""Paso 2. UV, horneado de texturas, LOD y archivo final.  blender -b trabajo.blend --python hornear.py -- <carpeta Fuente> <salida.blend> <carpeta de texturas> [tamaño]"""
import sys, os, zlib, struct, time; HERE, OUT, TEX = sys.argv[sys.argv.index("--") + 1:][:3]; sys.path.insert(0, HERE)
from lib import *
SIZE = int(sys.argv[-1]) if sys.argv[-1].isdigit() else 2048
os.makedirs(TEX, exist_ok=True); sc = bpy.context.scene; t0 = time.time()
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.use_denoising = False
LO, HI = {o.name: o for o in bpy.data.collections["lo"].objects}, {o["de"]: o for o in bpy.data.collections["hi"].objects}
arm, accent = bpy.data.objects["Armature"], bpy.data.objects["Accent"]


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

final = {}
for atlas, size in (("Ropa", SIZE), ("Cabeza", SIZE // 2)):
    parts = [o for o in LO.values() if o["atlas"] == atlas and not o.name.endswith("_R")]
    for o in parts + [o for o in LO.values() if o["atlas"] == atlas and o.name.endswith("_R")]:
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    for o in parts:
        me = o.data; own = "UVMap" in me.uv_layers and o.name in ("Overol", "Cabeza", "Guante", "Antebrazo", "Cejas")
        for u in [u.name for u in me.uv_layers if u.name != "UVMap"]: me.uv_layers.remove(me.uv_layers[u])
        if not me.uv_layers: me.uv_layers.new(name="UVMap")
        only(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
        if not own: bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.0, scale_to_bounds=False)
        bpy.ops.object.mode_set(mode="OBJECT")
    only(*parts); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode="OBJECT")
    if atlas == "Cabeza":                       # la cara recibe más detalle que el antebrazo
        for o in parts:
            k = {"Antebrazo": 0.6, "Cabeza": 1.0}.get(o.name, 1.2); uv = o.data.uv_layers[0].data
            for l in uv: l.uv = l.uv * k
    only(*parts); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(udim_source="CLOSEST_UDIM", rotate=True, scale=True, margin_method="FRACTION", margin=0.0025, shape_method="CONCAVE"); bpy.ops.object.mode_set(mode="OBJECT")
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
    low = [copy(o, "y") for o in parts]; hidden = parts; [setattr(o, "hide_render", True) for o in hidden]
    for o in low: o.data.materials.clear()
    j = low[0]; only(*low); bpy.ops.object.join(); low = j; low.data.materials.append(tgt); accent.hide_render = True
    if not sc.world: sc.world = bpy.data.worlds.new("w")
    sc.world.light_settings.distance = 0.12; bake("ao", None, 24, False); bpy.data.objects.remove(low); [setattr(o, "hide_render", False) for o in hidden]
    ao = got["ao"].mean(2); ao = (ao + sum(np.roll(ao, s, a) for s, a in ((1, 0), (-1, 0), (1, 1), (-1, 1)))) / 5; ao = np.clip(ao * 1.08, 0, 1)
    png(f"{TEX}/T_Tecnico_{atlas}_BaseColor.png", srgb(got["c"] * (0.60 + 0.40 * ao)[..., None])); png(f"{TEX}/T_Tecnico_{atlas}_Normal.png", got["n"])
    m = got["m"]; png(f"{TEX}/T_Tecnico_{atlas}_Mask.png", np.stack([m[..., 1], ao, np.zeros_like(ao), 1 - m[..., 0]], -1))
    # material final (Blender) con las mismas texturas que usará Unity
    M, t = material("Tecnico_" + atlas); b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); im = {}
    for k in ("BaseColor", "Normal", "Mask"):
        n = t.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(f"{TEX}/T_Tecnico_{atlas}_{k}.png"); im[k] = n
        if k != "BaseColor": n.image.colorspace_settings.name = "Non-Color"
        if k == "Mask": n.image.alpha_mode = "CHANNEL_PACKED"
    s = t.nodes.new("ShaderNodeSeparateColor"); inv = t.nodes.new("ShaderNodeInvert"); nm = t.nodes.new("ShaderNodeNormalMap")
    for a_, b_ in ((im["BaseColor"].outputs[0], b.inputs["Base Color"]), (im["Mask"].outputs[0], s.inputs[0]), (s.outputs[0], b.inputs["Metallic"]), (im["Mask"].outputs[1], inv.inputs["Color"]), (inv.outputs[0], b.inputs["Roughness"]), (im["Normal"].outputs[0], nm.inputs["Color"]), (nm.outputs[0], b.inputs["Normal"])): t.links.new(a_, b_)
    final[atlas] = M

# las piezas reflejadas comparten textura con su pareja
for o in LO.values():
    if o.name.endswith("_R"):
        a = LO[o.name[:-2]]; uva = a.data.uv_layers[0].data
        for u in list(o.data.uv_layers): o.data.uv_layers.remove(u)
        uvb = o.data.uv_layers.new(name="UVMap").data; key = {tuple(sorted(p.vertices)): {a.data.loops[i].vertex_index: uva[i].uv.copy() for i in p.loop_indices} for p in a.data.polygons}
        miss = 0
        for p in o.data.polygons:
            k = key.get(tuple(sorted(p.vertices)))
            if k is None: miss += 1; continue
            for i in p.loop_indices: uvb[i].uv = k[o.data.loops[i].vertex_index]
        if miss: print("AVISO reflejo", o.name, miss)
for o in LO.values(): o.data.materials.clear(); o.data.materials.append(final[o["atlas"]])

def bind(o):
    o.parent = arm; o.matrix_parent_inverse = Matrix(); o.modifiers.new("Armature", "ARMATURE").object = arm
    only(o); bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
parts = list(LO.values()); body = parts[0]; only(*parts); bpy.context.view_layer.objects.active = body; bpy.ops.object.join(); body.name = body.data.name = "Body_LOD0"
for a in list(body.data.attributes):
    if a.name in ("Col", "Mat"): body.data.attributes.remove(a)
root = sc.collection
for o in (body,):
    for c in list(o.users_collection): c.objects.unlink(o)
    root.objects.link(o)
am, t = material("Tecnico_Color"); b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); b.inputs["Base Color"].default_value = (0.05, 0.22, 0.36, 1); b.inputs["Roughness"].default_value = 0.85; accent.data.materials.clear(); accent.data.materials.append(am); accent.hide_render = False
only(accent); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(); bpy.ops.object.mode_set(mode="OBJECT")
accent.name = accent.data.name = "Accent_LOD0"; lods = [body, accent]
for i, n in ((1, 12000), (2, 4000)): lods.append(decimate(copy(body, f"Body_LOD{i}"), n)); lods.append(decimate(copy(accent, f"Accent_LOD{i}"), 180 // i))
for o in lods: bind(o); shade(o); print(o.name, tris(o), "materiales", len(o.data.materials))
for c in ("hi", "lo"): 
    c = bpy.data.collections[c]
    for o in list(c.objects): bpy.data.objects.remove(o)
    bpy.data.collections.remove(c)
for o in lods[2:]: o.hide_render = True
bpy.data.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True); print("TOTAL", round(time.time() - t0), "s")
