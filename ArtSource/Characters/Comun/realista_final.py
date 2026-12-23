"""Lo que hornear.py necesita de más para los personajes de realista.py: melena y pestañas con su textura, y gestos de la cara."""
from lib import *


def pixels(im): w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(h, w, 4)
def tex_of(o): return next(n.image for m in o.data.materials for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image)
def corner_normals(me): N = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get("vector", N); return N.reshape(-1, 3)


def strips(name, folder, png, material):
    """Melena y pestañas en una sola textura con transparencia: las pestañas ocupan el rincón libre de la de la melena."""
    hair, lash = bpy.data.objects["Melena"], bpy.data.objects["Pestanas"]; A, L = pixels(tex_of(hair)).copy(), pixels(tex_of(lash)); n = A.shape[0]; w, h = int(n * 0.36), int(n * 0.26); x0, y0 = int(n * 0.63), int(n * 0.005)
    A[:int(n * 0.28), int(n * 0.62):, 3] = 0; yy, xx = (np.arange(h) * L.shape[0] / h).astype(int), (np.arange(w) * L.shape[1] / w).astype(int); T = L[yy][:, xx]; A[y0:y0 + h, x0:x0 + w, :3] = (0.035, 0.026, 0.022); A[y0:y0 + h, x0:x0 + w, 3] = T[..., 3]
    m = A[..., 3:] > 0.3; C, W = np.where(m, A[..., :3], 0), m.astype(np.float32)                    # color bajo lo transparente: sin él, las puntas salen con borde negro
    for _ in range(12):
        C2 = sum(np.roll(C, d, a) for d, a in ((1, 0), (-1, 0), (1, 1), (-1, 1))); W2 = sum(np.roll(W, d, a) for d, a in ((1, 0), (-1, 0), (1, 1), (-1, 1))); new = (W == 0) & (W2 > 0); C = np.where(new, C2 / np.maximum(W2, 1), C); W = np.where(new, 1, W)
    A[..., :3] = np.where(W > 0, C, A[..., :3]); png(f"{folder}/T_{name}_Pelo_BaseColor.png", A); M, t = material(name + "_Pelo"); b = next(q for q in t.nodes if q.type == "BSDF_PRINCIPLED"); im = t.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(f"{folder}/T_{name}_Pelo_BaseColor.png"); g = t.nodes.new("ShaderNodeMath"); g.operation = "GREATER_THAN"; g.inputs[1].default_value = 0.35
    t.links.new(im.outputs[0], b.inputs["Base Color"]); t.links.new(im.outputs[1], g.inputs[0]); t.links.new(g.outputs[0], b.inputs["Alpha"]); b.inputs["Roughness"].default_value = 0.55
    for o in (hair, lash):
        for u in list(o.data.uv_layers)[1:]: o.data.uv_layers.remove(u)
        o.data.uv_layers[0].name = "UVMap"; o.data.materials.clear(); o.data.materials.append(M); o.vertex_groups.clear()
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); shade(o)
    uv = np.empty(len(lash.data.loops) * 2, np.float32); lash.data.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2); uv = np.stack([(x0 + uv[:, 0] * w) / n, (y0 + uv[:, 1] * h) / n], 1); lash.data.uv_layers[0].data.foreach_set("uv", uv.astype(np.float32).ravel())
    k = smooth(1.42, 1.53, verts(hair)[:, 2]); set_weights(hair, np.c_[k, (1 - k) * 0.45, (1 - k) * 0.55], ["SW_Head", "SW_Neck", "SW_Chest"]); rigid(lash, "SW_Head")
    lash.data.attributes.new("origen", "INT", "POINT").data.foreach_set("value", -np.arange(1, len(lash.data.vertices) + 1, dtype=np.int32)); return [hair, lash]


def ints(o, name):
    a = np.zeros(len(o.data.vertices), np.int32)
    if name in o.data.attributes: o.data.attributes[name].data.foreach_get("value", a)
    return a


def finish(bodies, data, name):
    """Gestos (solo de cerca), ojos en material aparte y normales suaves del pelo."""
    Z = np.load(data)
    for level, o in enumerate(bodies):
        me = o.data; P = verts(o); eye, org = ints(o, "ojo") == 1, ints(o, "origen"); vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", vi); slot = next(i for i, m in enumerate(me.materials) if m.name.endswith("_Pelo")); N = corner_normals(me).copy(); top = P[:, 2].max(); c = np.array([0, 0.0, top - 0.11])
        c[1] = P[(P[:, 2] > top - 0.10)][:, 1].mean(); D = P - c; D[:, 2] = np.where(D[:, 2] > 0, D[:, 2], 0.02); D /= np.linalg.norm(D, axis=1, keepdims=True) + 1e-9
        for f in me.polygons:                                                       # el pelo recibe la luz como un volumen, con algo del relieve de cada mechón
            if f.material_index == slot and org[f.vertices[0]] == 0:
                for l in f.loop_indices: d = D[vi[l]]; q = N[l] * (1 if N[l] @ d > 0 else -1) * 0.45 + d * 0.55; N[l] = q / (np.linalg.norm(q) + 1e-9)
        if level < 2:
            if level == 0: near = bpy.data.materials[f"{name}_Cabeza"].copy(); near.name = f"{name}_CabezaCerca"
            me.materials.append(near)
            for f in me.polygons:
                if eye[f.vertices[0]]: f.material_index = len(me.materials) - 1
        if level == 0:
            o.shape_key_add(name="Basis", from_mix=False); K = {k: np.zeros_like(P) for k in ("Parpadeo", "MiradaX", "MiradaY", "Cejas")}; skin, lash = org > 0, org < 0
            for k in ("Parpadeo", "Cejas"): K[k][skin] = Z[k][org[skin] - 1]; K[k][lash] = Z[k + "_Pestanas"][-org[lash] - 1]
            for sg in (1, -1):
                I = np.nonzero(eye & (P[:, 0] * sg > 0))[0]; lo, hi = P[I].min(0), P[I].max(0); rad = (hi[0] - lo[0]) / 2; q = P[I] - [(lo[0] + hi[0]) / 2, lo[1] + rad, (lo[2] + hi[2]) / 2]; print("ojo", sg, "radio %.1f mm" % (1000 * rad))
                for k, ax, ang in (("MiradaX", 2, 0.42), ("MiradaY", 0, -0.32)): K[k][I] = q @ np.array(Matrix.Rotation(ang, 3, "XYZ"[ax])).T - q      # al valor 1: 24 grados a un lado, 18 hacia arriba
            for k, d in K.items(): b = o.shape_key_add(name=k, from_mix=False); b.data.foreach_set("co", (P + d).astype(np.float32).ravel()); b.value = 0; print("gesto", k, "%.1f mm" % (1000 * np.abs(d).max()))
        for a in ("ojo", "origen"):
            if a in me.attributes: me.attributes.remove(me.attributes[a])
        me.normals_split_custom_set(N.tolist())


def turn_all(arm, objs):
    turn = Matrix.Rotation(math.pi, 4, "Z")
    for o in objs: N = corner_normals(o.data).copy(); o.data.transform(turn, shape_keys=True); o.data.normals_split_custom_set((N * [-1, -1, 1]).tolist()); o.data.update()
    arm.data.transform(turn)
