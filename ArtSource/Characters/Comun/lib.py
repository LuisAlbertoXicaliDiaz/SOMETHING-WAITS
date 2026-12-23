"""Herramientas comunes para construir los personajes con código (Blender 5.3 + numpy)."""
import bpy, bmesh, math
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree


# ---------- números ----------
def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def bell(x, c, r): return np.exp(-((x - c) / r) ** 2)


def ball(P, c, r):
    """Pincel redondo (o elíptico, si r es una terna) alrededor de un punto."""
    return np.exp(-(((P - np.asarray(c)) / np.asarray(r)) ** 2).sum(1))


def _hash(i, j, k, s):
    n = (i * 374761393 + j * 668265263 + k * 2147483647 + s * 1274126177) & 0xffffffff
    n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff
    return ((n ^ (n >> 16)) & 0xffff) / 65535.0


def noise(P, scale=1.0, seed=0):
    """Ruido de valores en 3D, de -1 a 1."""
    Q = np.asarray(P) * scale; I = np.floor(Q).astype(np.int64); F = Q - I; F = F * F * (3 - 2 * F); out = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                w = (F[:, 0] if a else 1 - F[:, 0]) * (F[:, 1] if b else 1 - F[:, 1]) * (F[:, 2] if c else 1 - F[:, 2])
                out = out + w * _hash(I[:, 0] + a, I[:, 1] + b, I[:, 2] + c, seed)
    return out * 2 - 1


def fbm(P, scale=1.0, seed=0, octaves=4):
    return sum(noise(P, scale * 2 ** o, seed + o) / 2 ** o for o in range(octaves)) / 1.8


# ---------- mallas ----------
def verts(o):
    a = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get("co", a); return a.reshape(-1, 3)


def set_verts(o, P): o.data.vertices.foreach_set("co", np.asarray(P, dtype=np.float32).ravel()); o.data.update()


def normals(o):
    a = np.empty(len(o.data.vertices) * 3, dtype=np.float32); o.data.vertex_normals.foreach_get("vector", a); return a.reshape(-1, 3).astype(float)


def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)


def only(*objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def apply_mods(o):
    only(o)
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)


def copy(o, name):
    n = o.copy(); n.data = o.data.copy(); n.name = n.data.name = name; bpy.context.scene.collection.objects.link(n); return n


def subdivide(o, levels):
    if levels: o.modifiers.new("S", "SUBSURF").levels = levels; apply_mods(o)
    return o


def decimate(o, target):
    n = tris(o)
    if n > target: o.modifiers.new("D", "DECIMATE").ratio = target / n; apply_mods(o)
    return o


def mesh(name, V, F):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in V], [], [tuple(int(i) for i in f) for f in F]); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def keep_faces(o, test):
    """Deja solo las caras cuyo índice cumple test."""
    bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not test[f.index]], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(o.data); bm.free(); return o


def relax(o, steps, amount=0.5, weight=None, pin_border=True):
    bm = bmesh.new(); bm.from_mesh(o.data); n = len(bm.verts)
    E = np.array([(e.verts[0].index, e.verts[1].index) for e in bm.edges]); border = np.array([v.is_boundary for v in bm.verts]); bm.free()
    P = verts(o); deg = np.bincount(E.ravel(), minlength=n)[:, None]
    w = np.full(n, amount) if weight is None else amount * weight
    if pin_border: w = np.where(border, 0, w)
    for _ in range(steps):
        S = np.zeros_like(P); np.add.at(S, E[:, 0], P[E[:, 1]]); np.add.at(S, E[:, 1], P[E[:, 0]])
        P = P + (S / np.maximum(deg, 1) - P) * w[:, None]
    set_verts(o, P); return o


def bvh(o):
    bm = bmesh.new(); bm.from_mesh(o.data); t = BVHTree.FromBMesh(bm); bm.free(); return t


def shade(o):
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons)); return o


def paint(o, color, rough=0.8, metal=0.0, bump=0.0):
    """Atributos por vértice de la malla detallada. bump: 0 liso, 1 tela, 0,5 piel."""
    n = len(o.data.vertices)
    C = np.ones((n, 4), dtype=np.float32); C[:, :3] = np.clip(color, 0, 1)
    M = np.ones((n, 4), dtype=np.float32); M[:, 0], M[:, 1], M[:, 2] = np.clip(rough, 0.02, 1), metal, bump
    for name, A in (("Col", C), ("Mat", M)):
        if name in o.data.color_attributes: o.data.color_attributes.remove(o.data.color_attributes[name])
        o.data.color_attributes.new(name, "FLOAT_COLOR", "POINT").data.foreach_set("color", A.ravel())
    return o


def smooth_border(o, steps):
    """Alisa solo el borde abierto (sisas, bajos)."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    B = [v for v in bm.verts if v.is_boundary]
    for _ in range(steps):
        new = {v: sum((e.other_vert(v).co for e in v.link_edges if e.is_boundary), Vector()) / 2 for v in B if sum(e.is_boundary for e in v.link_edges) == 2}
        for v, c in new.items(): v.co = v.co.lerp(c, 0.5)
    bm.to_mesh(o.data); bm.free(); return o


# ---------- pesos ----------
def weights(o):
    W = np.zeros((len(o.data.vertices), len(o.vertex_groups)))
    for v in o.data.vertices:
        for g in v.groups: W[v.index, g.group] = g.weight
    return W / np.maximum(W.sum(1, keepdims=True), 1e-9), [g.name for g in o.vertex_groups]


def set_weights(o, W, names):
    o.vertex_groups.clear(); W = W.copy()
    low = np.sort(W, 1)[:, -min(4, W.shape[1])][:, None]; W[W < low] = 0; W[W < 0.01] = 0; W /= W.sum(1, keepdims=True)
    for j, n in enumerate(names):
        g = o.vertex_groups.new(name=n)
        for i in np.nonzero(W[:, j])[0]: g.add([int(i)], float(W[i, j]), "REPLACE")


def weights_from(o, src, tree=None, whole=False):
    """Pesos tomados del punto más cercano de otra malla. whole: la pieza entera se mueve como un bloque."""
    W, names = weights(src); tree = tree or bvh(src); out = []
    for p in verts(o):
        q, n, f, d = tree.find_nearest(Vector(p)); idx = list(src.data.polygons[f].vertices)
        k = np.array([1 / (1e-4 + (src.data.vertices[i].co - q).length) for i in idx]); out.append((W[idx] * k[:, None]).sum(0) / k.sum())
    out = np.array(out)
    if whole: out[:] = out.mean(0)
    set_weights(o, out, names)


def rigid(o, bone):
    o.vertex_groups.clear(); o.vertex_groups.new(name=bone).add(range(len(o.data.vertices)), 1.0, "REPLACE")


# ---------- piezas sobre la ropa ----------
def steps_edge(size, bevel, n):
    b = min(bevel / size, 0.24)
    return np.concatenate([[0, b * 0.25, b], np.linspace(b, 1 - b, max(n, 2))[1:-1], [1 - b, 1 - b * 0.25, 1]])


def patch(name, tree, center, inward, up, w, h, thick, nu, nv, bevel=0.008, round_=0.012, shape=None, sink=0.004, reach=0.25, taper=0.0, fit=True):
    """Placa que se pega a la superficie: bolsillos, parches, rodilleras, costuras. Devuelve objeto y coordenadas (u, v) por vértice."""
    d = Vector(inward).normalized(); u = Vector(up); u = (u - d * u.dot(d)).normalized(); r = d.cross(u)
    if fit:  # superficie lisa bajo la pieza: no copia pliegues ni salta en los bordes
        G = [(x, y) for x in np.linspace(-w / 2, w / 2, 13) for y in np.linspace(-h / 2, h / 2, 13)]; D = []
        for x, y in G:
            hit, *_ = tree.ray_cast(Vector(center) - d * reach * 0.5 + r * x + u * y, d, reach); D.append((hit - Vector(center)).dot(d) if hit else np.nan)
        G, D = np.array(G), np.array(D); B = lambda x, y: np.stack([np.ones_like(x), x, y, x * x, x * y, y * y], -1); ok = ~np.isnan(D) & (np.abs(D - np.nanmedian(D)) < 0.06)
        for _ in range(4):
            q, *_ = np.linalg.lstsq(B(*G[ok].T), D[ok], rcond=None); e = B(*G.T) @ q - D; ok = ok & (np.abs(e) < max(0.004, 2.0 * np.nanstd(e[ok])))
        q[3] = max(q[3], 0) if thick > 0.012 else q[3]
    S, T = steps_edge(w, bevel, nu), steps_edge(h, bevel, nv); V, UV = [], []; last = None
    for t in T:
        for s in S:
            x, y = (s - 0.5) * w, (t - 0.5) * h
            ex, ey = max(abs(x) - (w / 2 - round_), 0), max(abs(y) - (h / 2 - round_), 0); k = math.hypot(ex, ey)
            if k > round_ and ex and ey:
                x = math.copysign(w / 2 - round_ + ex * round_ / k, x); y = math.copysign(h / 2 - round_ + ey * round_ / k, y)
            x *= 1 + taper * (t - 0.5)
            o = Vector(center) - d * reach * 0.5 + r * x + u * y
            if fit:
                hit = Vector(center) + r * x + u * y + d * float(B(np.float64(x), np.float64(y)) @ q); gx, gy = q[1] + 2 * q[3] * x + q[4] * y, q[2] + q[4] * x + 2 * q[5] * y
                n = -d + r * float(gx) + u * float(gy)
            else: hit, n, *_ = tree.ray_cast(o, d, reach)
            if hit is None: hit, n = (last if last else (Vector(center), -d))
            last = (hit, n)
            edge = min(s * w, (1 - s) * w, t * h, (1 - t) * h)
            z = -sink + (thick + sink) * min(1, math.sin(min(edge / bevel, 1) * math.pi / 2) if bevel else 1)
            if shape: z += shape(s, t) * min(1, edge / bevel)
            m = (n.normalized() * 0.5 - d * 0.5).normalized() if thick > 0.012 else n.normalized()
            V.append(hit + m * z); UV.append((s, t))
    a, b = len(S), len(T)
    F = [(j * a + i, j * a + i + 1, (j + 1) * a + i + 1, (j + 1) * a + i) for j in range(b - 1) for i in range(a - 1)]
    o = mesh(name, V, F)
    if o.data.polygons[len(F) // 2].normal.dot(d) > 0: o.data.flip_normals()
    return shade(o), np.array(UV)


def outer_hit(tree, c, out, limit=0.27):
    """Última superficie desde dentro hacia fuera: la prenda exterior, sin llegar a los brazos."""
    c = Vector(c); d = 0.0; best = None
    for _ in range(12):
        hit, n, f, k = tree.ray_cast(c + out * d, out, 0.45)
        if hit is None or (best is not None and (hit - c).length > limit): break
        best = hit; d = (hit - c).length + 1e-4
    return best


def band(name, tree, center, axis, ref, width, thick, n, height=None, off=0.0, profile=5, a0=0.0, a1=360.0, sink=0.004, ease=20, outer=False, sample=None, hug=False):
    """Cinta alrededor de un miembro o de la cintura. height(ángulo) la inclina. Devuelve objeto y (ángulo, posición a lo ancho)."""
    ax = Vector(axis).normalized(); rf = Vector(ref); rf = (rf - ax * rf.dot(ax)).normalized(); sd = ax.cross(rf); closed = abs(a1 - a0) >= 359.9
    ang = [math.radians(a0 + (a1 - a0) * i / n) for i in range(n if closed else n + 1)]
    R = np.zeros((len(ang), 3))
    for i, a in enumerate(ang):
        out = rf * math.cos(a) + sd * math.sin(a)
        for j, e in enumerate((-0.5, 0, 0.5)):
            c = Vector(center) + ax * ((height(math.degrees(a)) if height else 0) + e * (sample or width))
            hit = outer_hit(tree, c, out, 0.27 if outer is True else outer) if outer else tree.ray_cast(c, out, 0.45)[0]; R[i, j] = (hit - c).length if hit else 0
    for j in range(3):  # sin dientes: una cinta tensa no copia cada arruga
        bad = (R[:, j] == 0) | (closed & (not hug) & (R[:, j] > 2.2 * np.median(R[R[:, j] > 0, j]) if (R[:, j] > 0).any() else False)); R[bad, j] = R[~bad, j].mean() if (~bad).any() else 0.05
        for _ in range(ease):
            k = np.roll(R[:, j], 1) if closed else np.r_[R[0, j], R[:-1, j]]; m = np.roll(R[:, j], -1) if closed else np.r_[R[1:, j], R[-1, j]]
            R[:, j] = np.maximum(R[:, j] * 0.5 + (k + m) * 0.25, R[:, j] - 0.002)
        raw = R[:, j].copy()
        if closed:                                                   # contorno redondeado, igual en las dos versiones
            t = np.array(ang); H = np.stack([np.ones_like(t)] + [f(q * t) for q in range(1, (2 if n <= 20 or n in (36, 96, 108) else 4) + 1) for f in (np.cos, np.sin)], 1); fit = H @ np.linalg.lstsq(H, R[:, j], rcond=None)[0]; R[:, j] = fit + 0.6 * max(np.quantile(R[:, j] - fit, 0.95), 0)
            if hug: R[:, j] = np.maximum(R[:, j], raw)
    prof = [(-0.5, -sink)] + [(-0.5 + 0.5 * (1 - math.cos(math.pi * i / (profile - 1))), thick * (0.6 if i in (0, profile - 1) else 1)) for i in range(profile)] + [(0.5, -sink)]
    V, UV = [], []
    for i, a in enumerate(ang):
        out = rf * math.cos(a) + sd * math.sin(a)
        for e, z in prof:
            rad = np.interp(e, (-0.5, 0, 0.5), R[i]) + z + off
            V.append(Vector(center) + ax * ((height(math.degrees(a)) if height else 0) + e * width) + out * rad); UV.append((math.degrees(a), e + 0.5))
    m, k = len(prof), len(ang)
    F = [(i * m + j, ((i + 1) % k) * m + j, ((i + 1) % k) * m + j + 1, i * m + j + 1) for i in range(k if closed else k - 1) for j in range(m - 1)]
    o = mesh(name, V, F)
    f = o.data.polygons[(m - 1) // 2]; c = Vector(center); 
    if f.normal.dot(f.center - c - ax * (f.center - c).dot(ax)) < 0: o.data.flip_normals()
    return shade(o), np.array(UV)


def frame(at, forward, up):
    """Matriz con X a la derecha, Y hacia delante (alejándose del cuerpo) y Z arriba."""
    y = Vector(forward).normalized(); z = Vector(up); z = (z - y * z.dot(y)).normalized(); x = y.cross(z)
    return Matrix.Translation(at) @ Matrix((x, y, z)).transposed().to_4x4()


def box(name, M, size, bevel, seg=1):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=seg, profile=0.5, affect="EDGES")
    bm.transform(M); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return shade(o)


def lathe(name, M, prof, n):
    """Pieza torneada alrededor del eje Z local. prof: (radio, z)."""
    V = [M @ Vector((r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), z)) for r, z in prof for i in range(n)]
    F = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(prof) - 1) for i in range(n)]
    F += [tuple(reversed(range(n))), tuple(range((len(prof) - 1) * n, len(prof) * n))]
    return shade(mesh(name, V, F))


def tube(name, pts, r, n, closed=False):
    P = [Vector(p) for p in pts]; V = []; m = len(P); up = Vector((0.13, 0.31, 0.94))
    for i, p in enumerate(P):
        a = P[(i + 1) % m] if closed or i < m - 1 else p; b = P[i - 1] if closed or i else p
        t = (a - b).normalized(); x = t.cross(up).normalized(); y = t.cross(x)
        V += [p + (x * math.cos(2 * math.pi * k / n) + y * math.sin(2 * math.pi * k / n)) * r for k in range(n)]
    F = [(i * n + k, i * n + (k + 1) % n, ((i + 1) % m) * n + (k + 1) % n, ((i + 1) % m) * n + k) for i in range(m if closed else m - 1) for k in range(n)]
    if not closed: F += [tuple(reversed(range(n))), tuple(range((m - 1) * n, m * n))]
    o = mesh(name, V, F); only(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT")
    return shade(o)
