"""Paso 3. Melena en capas y formas de la cara, sobre el CH_<Nombre>.blend ya horneado (no toca ropa, cara ni texturas de estas).

blender -b CH_Nombre.blend --python acabado.py -- <carpeta Comun> <Nombre> <salida.blend> <carpeta de Unity>

Melena: una lámina continua que nace en la raya y se peina hacia atrás, otra que nace en la nuca, y mechones sueltos encima.
Cara (solo Body_LOD0): Parpadeo, MiradaX, MiradaY y Cejas. Se parte siempre del archivo que deja hornear.py, no de la salida de este.
"""
import sys, os, zlib, struct
HERE, NAME, OUT, TEX = sys.argv[sys.argv.index("--") + 1:][:4]; sys.path.insert(0, HERE)
from lib import *
import manos


def rgb(*c): c = np.array(c) / 255; return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def srgb(x): x = np.clip(x, 0, 1); return np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - 0.055)
def png(path, A):
    A = (np.clip(A, 0, 1) * 255 + 0.5).astype(np.uint8); h, w, c = A.shape
    raw = np.concatenate([np.zeros((h, 1), np.uint8), A.reshape(h, -1)], 1).tobytes(); ch = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, {3: 2, 4: 6}[c], 0, 0, 0)) + ch(b"IDAT", zlib.compress(raw, 6)) + ch(b"IEND", b""))


# largo y onda (amplitud y longitud) en metros; floor: altura a la que acaba; back: cuánto se echa atrás el lado; clear: hueco con la espalda
HAIR = {
    "Medico": dict(part=-0.014, length=0.52, floor=1.165, round=0.085, taper=-0.50, back=0.030, clear=0.016, wave=0.0215, curl=0.165, ramp=(0.24, 0.62), puff=0.0200, flare=0.024, arch=0.018, root=0.80, crown=0.0160, fine=True, color=[(64, 44, 34), (100, 71, 52), (150, 113, 82), (202, 166, 124)], locks=150, seed=5, late=0.10,
                   join=True, fall=dict(cols=10, end=1.205, clear=0.0075, locks=30, wave=0.62), bangs=[(1, 1.42, 1.0), (-1, 1.42, 1.0)], tip=0.74),
    "Comunicador": dict(part=-0.026, length=0.34, floor=1.514, round=0.004, taper=0.34, back=-0.012, clear=0.010, wave=0.0040, curl=0.110, puff=0.0125, arch=0.018, root=0.80, crown=0.0060, color=[(33, 25, 23), (45, 33, 29), (66, 46, 37), (96, 66, 49)], locks=72, seed=8, headset=True,
                        bangs=[(1, 0.62, 1.25), (-1, 0.55, 0.80)], braid=dict(side=1, end=1.165, clear=0.021, r=0.0125, turn=0.052)),
    # bajo el sombrero no hay sitio para volumen: se abre de la oreja para abajo. Peinada hacia atrás y ondulada (2026-12-24)
    "Vigia": dict(part=0.0, length=0.54, floor=1.190, round=0.040, taper=-0.52, back=0.030, clear=0.016, wave=0.0165, curl=0.150, ramp=(0.20, 0.50), puff=0.0095, flare=0.030, arch=-0.004, root=0.80, crown=0.0, color=[(92, 40, 27), (136, 62, 40), (166, 84, 54), (190, 110, 72)], locks=170, seed=21, late=0.06, tip=0.93, bangs=[(1, 0.34, 1.10), (-1, 0.34, 1.10)]),
}


def islands(me):
    n = len(me.vertices); E = np.empty(len(me.edges) * 2, np.int64); me.edges.foreach_get("vertices", E); E = E.reshape(-1, 2); lab = np.arange(n)
    while True:                                                                    # etiqueta mínima por pieza unida
        m = np.minimum(lab[E[:, 0]], lab[E[:, 1]]); new = lab.copy(); np.minimum.at(new, E[:, 0], m); np.minimum.at(new, E[:, 1], m); new = new[new]
        if (new == lab).all(): break
        lab = new
    order = np.argsort(lab, kind="stable"); cut = np.nonzero(np.diff(lab[order]))[0] + 1; return np.split(order, cut)


def corner_normals(me): N = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get("vector", N); return N.reshape(-1, 3)


arm = bpy.data.objects["Armature"]; bodies = [bpy.data.objects[f"Body_LOD{i}"] for i in range(3)]
if bodies[0].data.shape_keys: bodies[0].shape_key_clear()
me = bodies[0].data; V = verts(bodies[0]); isl = islands(me)
eyes = [I for I in isl if len(I) == 98 and V[I][:, 2].min() > 1.5 and abs(V[I][:, 0].mean()) < 0.05]; assert len(eyes) == 2, "ojos"
lo, hi_ = V[eyes[0]].min(0), V[eyes[0]].max(0); ex, ey, ez = abs(lo[0] + hi_[0]) / 2, lo[1], (lo[2] + hi_[2]) / 2
mats = [m.name for m in me.materials]
mat_of = np.zeros(len(V), int)
for p in me.polygons: mat_of[list(p.vertices)] = p.material_index
head = max((I for I in isl if mats[mat_of[I[0]]].endswith("_Cabeza") and V[I][:, 2].min() > 1.3 and V[I][:, 2].max() > ez + 0.05), key=len)


def tree_of(keep):
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not keep[v.index]], context="VERTS"); t = BVHTree.FromBMesh(bm); bm.free(); return t


# ============================================================ melena
def melena(H):
    """Dos láminas lisas (una por lado) que nacen en la raya, siguen el nacimiento del pelo y caen; encima, mechones sueltos."""
    R = np.random.default_rng(H["seed"]); keep_head = np.zeros(len(V), bool); keep_head[head] = True; scalp = tree_of(keep_head & (V[:, 2] > ez - 0.12))
    pelo = np.array([mats[i].endswith("_Pelo") for i in mat_of]); own = me.attributes.get("pieza"); own = np.array([x.value for x in own.data]) if own else np.zeros(len(V), int); body = tree_of(~pelo & (V[:, 2] < 1.56) & (own != 5)); c = np.array([0, ey + 0.095, ez + 0.035])      # el tubo del fonendo va por debajo del pelo
    # ---- cráneo liso: radio por dirección, con y sin orejas ----
    na, ne = 180, 90; AZ = np.linspace(0, 2 * np.pi, na, endpoint=False); EL = np.linspace(math.radians(-62), math.pi / 2, ne); real = np.full((na, ne), np.nan); ear = np.zeros((na, ne), bool)
    for i, a in enumerate(AZ):
        for j, e in enumerate(EL):
            d = np.array([math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)]); h = scalp.ray_cast(Vector(c + d * 0.4), Vector(-d))[0]
            if h is not None: real[i, j] = np.linalg.norm(np.array(h) - c); ear[i, j] = 0.066 < h.y - ey < 0.130 and ez - 0.055 < h.z < ez + 0.026
    for j in range(ne - 1, -1, -1): bad = np.isnan(real[:, j]); real[bad, j] = real[bad, j + 1] if j < ne - 1 else 0.075
    skull = real.copy()
    for j in range(ne):
        ok = ~ear[:, j]
        if ok.sum() > 8: skull[:, j] = np.interp(np.arange(na), np.r_[np.nonzero(ok)[0] - na, np.nonzero(ok)[0], np.nonzero(ok)[0] + na], np.tile(skull[ok, j], 3))
    def soft(A, n):
        for _ in range(n): A = A * 0.5 + 0.125 * (np.roll(A, 1, 0) + np.roll(A, -1, 0) + np.c_[A[:, :1], A[:, :-1]] + np.c_[A[:, 1:], A[:, -1:]])
        return A
    skull, over = soft(skull, 25), soft(real, 6)
    def sample(A, D):
        a = (np.arctan2(D[..., 0], -D[..., 1]) % (2 * np.pi)) / (2 * np.pi) * na; e = np.clip((np.arcsin(np.clip(D[..., 2], -1, 1)) - EL[0]) / (EL[1] - EL[0]), 0, ne - 1.001); i, j = a.astype(int) % na, e.astype(int); f, g = a - a.astype(int), e - j; k = (i + 1) % na
        return (A[i, j] * (1 - f) + A[k, j] * f) * (1 - g) + (A[i, j + 1] * (1 - f) + A[k, j + 1] * f) * g
    def on(P, off):
        D = P - c; D = D / np.linalg.norm(D, axis=-1, keepdims=True); r = sample(skull, D) + off
        if not H.get("headset"): r = np.maximum(r, sample(over, D) + np.minimum(off, 0.004))
        return c + D * r[..., None]
    along = lambda P, m: np.stack([np.interp(np.linspace(0, 1, m), np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))] / np.linalg.norm(np.diff(P, axis=0), axis=1).sum(), P[:, q]) for q in range(3)], 1)
    part, ns, MH, MF = H["part"], 28, 19, 27; M = MH + MF; low = ez - 0.050; zf = ez + 0.054 + H["arch"] * 0.5
    zero = np.zeros(1); fy = np.linspace(ey - 0.01, ey + 0.08, 200); front = min((on(np.array([[part, y, z]]), zero)[0] for y in fy[::4] for z in (zf,)), key=lambda p: abs(p[2] - zf)); crown = on(np.array([[part * 0.3, ey + 0.135, ez + 0.13]]), zero)[0]
    sheets = []
    for sg in (1, -1):
        d = np.array([0.000, 0.012, 0.028, 0.046, 0.064, 0.080, 0.096, 0.108]); z = np.array([0.0500, 0.0410, 0.0290, 0.0140, -0.0010, -0.0160, -0.0340, -0.0500]); X = []
        for dd, zz in zip(d, z):                                                   # borde delantero: el nacimiento pintado y, después, por encima de la oreja
            x = 0.07
            for _ in range(12):
                p = np.array([[sg * x, ey + dd, ez + zz]]); r = np.linalg.norm(p[0] - c); x = max(0.012, x + (sample(skull, (p - c) / r)[0] - r) * 0.8)
            X.append([sg * x, ey + dd, ez + zz])
        edge = np.vstack([front - [sg * 0.004, 0, 0.001], X]); edge = edge[np.r_[True, np.sign(edge[1:, 0] - part) == sg]]
        for _ in range(3): e2 = np.repeat(edge, 2, 0).astype(float); e2 = np.vstack([edge[:1], *[np.stack([0.75 * a + 0.25 * b, 0.25 * a + 0.75 * b]) for a, b in zip(edge[:-1], edge[1:])], edge[-1:]]); edge = e2
        F = along(edge, MH); G = np.zeros((ns, MH, 3)); u = np.linspace(0, 1, MH)[:, None]; azE = math.atan2(abs(F[-1, 0]), -(F[-1, 1] - c[1]))
        for i in range(ns):
            s = i / (ns - 1); f = min(1, s / 0.70); root = on((front * (1 - f) + crown * f + [0, 0, 0.10 * f * (1 - f)])[None], zero)[0]; root = root - [sg * 0.004 * (1 - f), 0, 0]; a = azE + (math.pi - azE) * s ** 0.95; r = 0.085; E = np.array([sg * math.sin(a) * r, c[1] - math.cos(a) * r, low]); E = on(E[None], zero)[0]; E = E + [0, 0, low - E[2]]
            g = max(0, (s - 0.45) / 0.55); side = np.array([sg * math.cos(g * math.pi / 2), 0.35 + g, 0.0]); side /= np.linalg.norm(side); L = np.linalg.norm(E - root); P1, P2 = root + side * L * 0.42, E + np.array([0, 0, L * 0.45]) + (E - c) * [0.15, 0.15, 0]
            G[i] = along((1 - u) ** 3 * root + 3 * u * (1 - u) ** 2 * P1 + 3 * u * u * (1 - u) * P2 + u ** 3 * E, MH)
        s = np.linspace(0, 1, ns)[:, None]; G += (F - G[0])[None] * ((1 - s) ** 2.2)[..., None]
        t = np.linspace(0, 1, MH)[None]; lift = 0.72 * smooth(0.0, 0.16, s); off = (0.0020 + H["puff"] * (lift + (1 - lift) * smooth(0, 0.22, t)) * (1 - 0.25 * smooth(0.5, 1, t)) + H.get("flare", 0) * smooth(0.45, 1.0, t)) * (H.get("root", 0.30) + (1 - H.get("root", 0.30)) * smooth(0, 0.13, s)) + (0.0008 if sg > 0 else 0) + H.get("crown", 0) * smooth(0.0, 0.26, s) * (1 - 0.85 * smooth(0.02, 0.60, t)); G = on(G, np.broadcast_to(off, (ns, MH)))
        # ---- caída ----
        k = np.linspace(0, 1, MF + 1)[1:]; fall = np.zeros((ns, MF, 3)); E = G[:, -1]
        for i in range(ns):
            zz = E[i, 2] + (H["floor"] + H["round"] * (1 - s[i, 0]) ** 2 - E[i, 2]) * k; x = E[i, 0] * (1 - H["taper"] * smooth(0, 1, k)); y = E[i, 1] + (H["back"] * (1 - s[i, 0]) - 0.012 * s[i, 0]) * smooth(0, 0.8, k)
            dz = (zz[0] - zz[1]) / 6; wall = np.array([max([h.y + H["clear"] for e in range(-3, 4) if (h := body.ray_cast(Vector((xx, 0.5, q + e * dz)), Vector((0, -1, 0)))[0]) is not None and h.y > ey + 0.03], default=-1) for xx, q in zip(x, zz)])
            for j in range(MF - 2, -1, -1): wall[j] = max(wall[j], wall[j + 1] - 0.75 * (zz[j] - zz[j + 1]))
            fall[i] = np.stack([x, np.maximum(y, wall), zz], 1)
        A = np.concatenate([G, fall], 1); w = smooth(MH - 7, MH + 1, np.arange(M))[None, :, None]
        for _ in range(14):
            B = A.copy(); B[1:-1, 1:-1] = (A[:-2, 1:-1] + A[2:, 1:-1] + A[1:-1, :-2] + A[1:-1, 2:]) / 4; B[0, 1:-1] = (A[0, :-2] + 2 * A[0, 1:-1] + A[0, 2:]) / 4; A = A + (B - A) * w
        sheets.append((A, sg))
    mid = (sheets[0][0][-1] + sheets[1][0][-1]) / 2; mid[:, 0] = np.linspace(mid[0, 0], 0, M); sheets[0][0][-1] = sheets[1][0][-1] = mid

    center = np.array([0, ey + 0.092, ez + 0.012])
    def outward(P): D = P - center; D[..., 2] = np.where(D[..., 2] > 0, D[..., 2], 0); return D / (np.linalg.norm(D, axis=-1, keepdims=True) + 1e-9)
    tm = np.r_[np.linspace(0, 0.36, MH), 0.36 + 0.64 * np.linspace(0, 1, MF + 1)[1:]]
    def wavy(P, phase, amp=1.0, tt=None):
        tt = tm if tt is None else tt; z = tt * H["length"] / H["curl"] * 2 * math.pi + phase; e = smooth(*H.get("ramp", (0.30, 0.75)), tt) * H["wave"] * amp; O = outward(P); T = np.gradient(P, axis=-2); T /= np.linalg.norm(T, axis=-1, keepdims=True) + 1e-9; B = np.cross(T, O); return P + B * (e * np.sin(z))[..., None] + O * (e * (0.5 + 0.5 * np.cos(z)))[..., None]
    VV, UU, NN, FF, LOD = [], [], [], [], []; count = 0
    def grid(P, uv, level, own=0.55, axis=None):
        nonlocal count; a, b = P.shape[:2]; du = np.gradient(P, axis=0); dv = np.gradient(P, axis=1); N = np.cross(du, dv); N /= np.linalg.norm(N, axis=-1, keepdims=True) + 1e-9; O = outward(P) if axis is None else (P - axis) / (np.linalg.norm(P - axis, axis=-1, keepdims=True) + 1e-9); flip = (N * O).sum() < 0; N = -N if flip else N; N = np.where((N * O).sum(-1, keepdims=True) < 0.15, O, N); N = N * own + O * (1 - own); N /= np.linalg.norm(N, axis=-1, keepdims=True)
        i, j = np.meshgrid(np.arange(a - 1), np.arange(b - 1), indexing="ij"); k = (i * b + j).ravel() + count; F = np.stack([k, k + b, k + b + 1, k + 1], 1); F = F[:, ::-1] if flip else F
        VV.append(P.reshape(-1, 3)); UU.append(uv.reshape(-1, 2)); NN.append(N.reshape(-1, 3)); FF.append(F); LOD.append(np.full(len(F), level)); count += a * b
    vs = lambda tt: 0.995 - 0.92 * tt
    def both(P, uv):
        """La lámina fina para cerca y otra con la mitad de puntos para el nivel lejano."""
        grid(P, uv, 1); a, b = (np.unique(np.linspace(0, k - 1, (k + 1) // 2 + 1).round().astype(int)) for k in P.shape[:2]); grid(P[a][:, b], uv[a][:, b], 3)
    def uvs(a, tt, u0, u1): u, v = np.meshgrid(np.linspace(u0, u1, a), vs(tt), indexing="ij"); return np.stack([u, v], -1)
    for q, (G, sg) in enumerate(sheets):
        ph = np.linspace(0, 2.6, ns)[:, None] + sg * ((1 - s) if H.get("join") else 1); both(wavy(G, ph), uvs(ns, tm, 0.004, 0.744) if q else uvs(ns, tm, 0.744, 0.004))
        k = slice(MH - 3, M); D = wavy(G, ph + 1.3)[:, k]; D = D - outward(D) * (0.0065 * smooth(0, 0.3, np.linspace(0, 1, M - MH + 3)))[None, :, None]; grid(D, uvs(ns, tm[k] * 0.97, 0.70, 0.05) if q else uvs(ns, tm[k] * 0.97, 0.05, 0.70), 0)       # segunda capa, para que las puntas no clareen
    def lock(C, tt, w, uv):
        T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); B = np.cross(T, outward(C)); B /= np.linalg.norm(B, axis=1, keepdims=True) + 1e-9; k = R.integers(4); u0, u1 = 0.755 + k * 0.0605, 0.755 + k * 0.0605 + 0.056; u0, u1 = (u0, u1) if R.random() < 0.5 else (u1, u0); O = outward(C)
        P = np.stack([C - B * w[:, None], C + O * (w * 0.22)[:, None], C + B * w[:, None]]); grid(P, uvs(3, uv, u0, u1), lv)
    def lock_at(C, tt, w, level): nonlocal lv; lv = level; lock(C, tt, w, tt)
    lv = 0
    hairs = H.get("hairs", 130)                                                      # hebras finas y sueltas, solo de cerca
    for q in range(H["locks"] + hairs):
        thin = q >= H["locks"]; lv = 0 if q % 2 or thin else 1; G, sg = sheets[q % 2]; m = 13 if thin else 24; s0 = ((q - H["locks"]) // 2 + R.uniform(0.1, 0.9)) / (hairs / 2) * (ns - 1.2) if thin else (q // 2 + R.uniform(0.1, 0.9)) / (H["locks"] / 2) * (ns - 1.2); drift = R.normal(0, 0.9); a = H.get("late", 0) + (0.0 if q % 3 == 0 else R.uniform(0.05, 0.30)); b = R.uniform(0.74 if H.get("fine") else 0.86, 1.0); tt = np.linspace(a, b, m); col = np.clip(s0 + drift * tt, 0.6, ns - 1.01); i = col.astype(int); f = (col - i)[:, None]
        At = np.stack([np.stack([np.interp(tt, tm, G[k, :, e]) for e in range(3)], 1) for k in range(ns)]); r = np.arange(m); C = At[i, r] * (1 - f) + At[i + 1, r] * f; e = (tt - a) / (b - a); fly = q % 9 == 4
        rise = np.interp(e, (0, 0.12, 0.9, 1), (-0.0015, 1, 1, 0.6)) * (R.uniform(0.0008, 0.0030) + (0.004 * e if fly else 0) + (R.uniform(0.0005, 0.0050) * e if thin else 0)); C = wavy(C, s0 / (ns - 1) * 2.6 + sg + R.normal(0, 0.55), R.uniform(0.8, 1.35), tt) + outward(C) * rise[:, None]; lock(C, tt, (R.uniform(0.0014, 0.0026) if thin else 0.0035 if fly else R.uniform(0.0060, 0.0100)) * np.interp(e, (0, 0.15, 0.6, 1), (0.08, 1, 1, 0.12) if H.get("fine") else (0.45, 1, 1, 0.5)), tt)
    for sg, reach, sweep in H.get("bangs", ()): bangs(sg, reach, sweep, H, front, crown, c, on, scalp, grid, wavy, uvs, outward, lock_at, R)
    if "braid" in H: braid(H["braid"], body, scalp, along, grid, uvs, lock_at, R)
    if "fall" in H: front_fall(H["fall"], H, sheets, tm, on, body, grid, both, wavy, uvs, outward, lambda C, tt, w, level: lock_at(C, tt, w, level), R, MH)
    for sg, dd, end, wd in H.get("frame", ()):                                     # mechones que enmarcan la cara, por delante de la oreja
        G = sheets[0 if sg > 0 else 1][0]; lv = 1; a = np.stack([np.interp(np.linspace(0.02, 0.20, 6), tm, (G[1] * 0.6 + G[2] * 0.4)[:, e]) for e in range(3)], 1) + 0; a += outward(a) * 0.0015; k = np.linspace(0, 1, 9)[1:, None]; p = a[-1]; d0 = (a[-1] - a[-2]); q = np.array([sg * (0.071 + dd * 0.10), ey + 0.066 + dd, end]); m1 = p + d0 / np.linalg.norm(d0) * 0.030; m2 = q + [sg * 0.010, 0.002, 0.075]; C = np.vstack([a, (1 - k) ** 3 * p + 3 * k * (1 - k) ** 2 * m1 + 3 * k * k * (1 - k) * m2 + k ** 3 * q]); C = along(C, 16)
        for _ in range(3): C[1:-1] = (C[:-2] + 2 * C[1:-1] + C[2:]) / 4
        for i, pt in enumerate(C):
            h, nn, _, dist = scalp.find_nearest(Vector(pt))
            if h is not None and dist < 0.03 and (Vector(pt) - h).dot(nn) < 0.0035: C[i] = h + nn * 0.0035
        e = np.linspace(0, 1, 16); lock(C, e, wd * np.interp(e, (0, 0.2, 0.6, 1), (0.6, 1, 0.9, 0.35)), e)
    VV, UU, NN, FF, LOD = map(np.concatenate, (VV, UU, NN, FF, LOD)); print("MELENA", NAME, "triángulos", 2 * len(FF), "lejos", 2 * int((LOD == 2).sum())); return VV, UU, NN, FF, LOD


def through(way, m):
    """Curva suave por los puntos de paso, repartida por igual en m puntos."""
    way = np.vstack([2 * way[0] - way[1], way, 2 * way[-1] - way[-2]]); C = []
    for k in range(1, len(way) - 2):
        t = np.linspace(0, 1, 14, endpoint=False)[:, None]; a0, a1, a2, a3 = way[k - 1:k + 3]; C.append(0.5 * (2 * a1 + (a2 - a0) * t + (2 * a0 - 5 * a1 + 4 * a2 - a3) * t ** 2 + (3 * a1 - a0 - 3 * a2 + a3) * t ** 3))
    C = np.vstack([*C, way[-2][None]]); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]; return np.stack([np.interp(np.linspace(0, L[-1], m), L, C[:, e]) for e in range(3)], 1)


def bangs(sg, reach, sweep, H, front, crown, c, on, scalp, grid, wavy, uvs, outward, lock, R):
    """Flequillo abierto: nace en la raya, se levanta, barre la frente hacia la sien y acaba en un mechón que abre junto al pómulo."""
    n, M = 10, 21; q = np.linspace(0, 1, n); A = np.zeros((n, M, 3)); low = 0.030 + 0.075 * reach
    for i in range(n):
        f = 0.01 + 0.26 * q[i]; root = on((front * (1 - f) + crown * f + [0, 0, 0.10 * f * (1 - f)])[None], np.full(1, 0.004 + (H["puff"] + H["crown"] * 0.5) * q[i]))[0] - [sg * 0.004, 0, 0]
        o = q[i]; e = 0.50 + (o - 0.50) * 0.14                                     # abajo se junta en un mechón
        way = np.array([root, root + [sg * 0.011, -0.012 * (1 - 0.6 * o), 0.0115 + 0.003 * o], [sg * (0.027 + 0.020 * o) * sweep, ey - 0.020 + 0.046 * o, ez + 0.071 + 0.006 * o], [sg * (0.054 + 0.016 * o), ey - 0.002 + 0.052 * o, ez + 0.036 + 0.010 * o],
                        [sg * (0.0710 + 0.010 * o), ey + 0.014 + 0.050 * o, ez - 0.004 - 0.30 * low + 0.006 * o], [sg * (0.0740 + 0.012 * e), ey + 0.012 + 0.052 * e, ez - 0.72 * low], [sg * (0.0850 + 0.014 * e), ey + 0.010 + 0.052 * e, ez - low - 0.034 * o * (1.6 - o)]]); A[i] = through(way, M)
    slim = 1 - 0.72 * smooth(0.55, 1.0, np.linspace(0, 1, M))[None, :, None]; core = A[n // 2][None]; A = core + (A - core) * slim
    gap = (0.0062 + (0.92 * H["puff"] + 0.0015) * smooth(0, 0.65, q))[:, None] * smooth(-0.02, 0.10, np.linspace(0, 1, M))[None]
    for _ in range(6):
        for i in range(n):
            for k in range(1, M):
                h, nn, _, dist = scalp.find_nearest(Vector(A[i, k]))
                if h is not None and dist < 0.04 and (Vector(A[i, k]) - h).dot(nn) < gap[i, k]: A[i, k] = np.array(h + nn * gap[i, k])
        B = A.copy(); B[1:-1, 1:-1] = (A[:-2, 1:-1] + A[2:, 1:-1] + A[1:-1, :-2] + A[1:-1, 2:]) / 4; B[[0, -1], 1:-1] = (A[[0, -1], :-2] + 2 * A[[0, -1], 1:-1] + A[[0, -1], 2:]) / 4; A = B
    tip = H.get("tip", 0.97); tt = np.linspace(0.02, tip, M); u0, u1 = (0.10, 0.27) if sg > 0 else (0.46, 0.63); grid(wavy(A, sg * 0.8, 0.30, tt), uvs(n, tt, u0, u1), 2); D = A - outward(A) * 0.0028; grid(D, uvs(n, tt * 0.95, u1, u0), 0)
    for k in range(14):
        m = 16; a, b = R.uniform(0.0, 0.16), R.uniform(0.84, 1.0); e = np.linspace(a, b, m); col = np.clip((k + R.uniform(0.1, 0.9)) / 14 * (n - 1) + R.normal(0, 0.35) * e, 0.05, n - 1.05); i = col.astype(int); f = (col - i)[:, None]; x = e * (M - 1); j = np.minimum(x.astype(int), M - 2); g = (x - j)[:, None]
        C = (A[i, j] * (1 - g) + A[i, j + 1] * g) * (1 - f) + (A[i + 1, j] * (1 - g) + A[i + 1, j + 1] * g) * f; z = (e - a) / (b - a); C = C + outward(C) * (np.interp(z, (0, 0.15, 1), (-0.001, 1, 1.6)) * R.uniform(0.0008, 0.0026))[:, None]; lock(C, 0.02 + (tip - 0.02) * e, R.uniform(0.0048, 0.0080) * np.interp(z, (0, 0.15, 0.6, 1), (0.06, 1, 1, 0.12) if H.get("fine") else (0.5, 1, 1, 0.35)), k % 2)


def braid(K, body, scalp, along, grid, uvs, lock, R):
    """Trenza de tres cabos: sale de la nuca, rodea el cuello por encima del traje y descansa en el pecho."""
    s = K["side"]; way = np.array([[-s * 0.030, ey + 0.150, ez - 0.045], [s * 0.028, ey + 0.158, ez - 0.075], [s * 0.078, ey + 0.128, ez - 0.108], [s * 0.112, ey + 0.080, ez - 0.140], [s * 0.112, ey + 0.030, 1.440], [s * 0.103, -0.11, 1.360], [s * 0.097, -0.14, 1.280], [s * 0.094, -0.14, K["end"]]]); m = 84; C = through(way, m)
    for _ in range(14):
        for i in range(m):
            x = C[i]; k = K["clear"]
            if x[2] < 1.40 and x[1] < 0.02:
                h = [b.y for e in (-0.012, 0, 0.012) if (b := body.ray_cast(Vector((x[0] + e, -0.5, x[2])), Vector((0, 1, 0)))[0]) is not None and b.y < 0.03]
                if h: x[1] = min(h) - k * 0.80
            for t in (body, scalp):
                h, nn, _, dist = t.find_nearest(Vector(x))
                if h is not None and dist < 0.06 and (Vector(x) - h).dot(nn) < k * 0.80: x[:] = np.array(h + nn * k * 0.80)
        C[1:-1] = (C[:-2] + 2 * C[1:-1] + C[2:]) / 4
    C = along(C, m); L = np.linalg.norm(np.diff(C, axis=0), axis=1).sum(); T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); N = np.zeros_like(C); v = np.array([0, 1.0, 0.3]); v -= T[0] * v.dot(T[0])
    for i in range(m): v = v - T[i] * v.dot(T[i]); v /= np.linalg.norm(v); N[i] = v                                    # marco sin retorcer
    # la cara ancha de la trenza mira hacia fuera del cuerpo
    for i in range(m):
        h, nn, _, dist = body.find_nearest(Vector(C[i])); w = np.array(nn) if h is not None else N[i]; w = w - T[i] * w.dot(T[i]); N[i] = w / (np.linalg.norm(w) + 1e-9)
    for _ in range(12): N[1:-1] = (N[:-2] + 2 * N[1:-1] + N[2:]) / 4; N /= np.linalg.norm(N, axis=1, keepdims=True)
    B = np.cross(T, N); z = np.linspace(0, 1, m); size = np.interp(z, (0, 0.10, 0.45, 0.90, 1), (1.05, 1.15, 1.10, 0.80, 0.55)) * K["r"]; ang = np.linspace(0, 2 * np.pi, 8); ph = z * L / K["turn"] * 2 * np.pi
    for a in range(3):
        f = ph + a * 2 * np.pi / 3; P = C + B * (1.00 * size * np.sin(f))[:, None] + N * (0.62 * size * np.sin(2 * f))[:, None]; tn = np.gradient(P, axis=0); tn /= np.linalg.norm(tn, axis=1, keepdims=True); b2 = np.cross(tn, N); b2 /= np.linalg.norm(b2, axis=1, keepdims=True); n2 = np.cross(b2, tn)
        tube_ = np.stack([P + b2 * (size * 0.86 * math.cos(q))[:, None] + n2 * (size * 0.66 * math.sin(q))[:, None] for q in ang]); axis = P[None]; grid(tube_, uvs(8, 0.10 + 0.36 * z, 0.08 + a * 0.2, 0.19 + a * 0.2), 1, 1.0, axis)
    k = np.linspace(0, m - 1, 16).astype(int); core = np.stack([C[k] + B[k] * (size[k] * 1.55 * math.cos(q))[:, None] + N[k] * (size[k] * 0.95 * math.sin(q))[:, None] for q in np.linspace(0, 2 * np.pi, 6)]); grid(core, uvs(6, 0.1 + 0.36 * z[k], 0.3, 0.5), 3, 1.0, C[k][None])             # solo de lejos
    e = np.array([-0.006, -0.004, 0.004, 0.006]); rr = np.array([0.6, 1.0, 1.0, 0.6]) * size[-1] * 1.9; tie = np.stack([C[-1] + T[-1] * e[:, None] + B[-1] * (rr * math.cos(q))[:, None] + N[-1] * (rr * 0.8 * math.sin(q))[:, None] for q in np.linspace(0, 2 * np.pi, 11)]); U = np.empty((11, 4, 2)); U[..., 0] = 1541 / 2048; U[..., 1] = 0.5; grid(tie, U, 1, 1.0, (C[-1] + T[-1] * e[:, None])[None])
    for i in range(12):                                                             # la punta suelta, bajo la goma
        a = i * 2.4; o = (B[-1] * math.cos(a) + N[-1] * math.sin(a) * 0.7); y = np.linspace(0, 1, 8); ln = R.uniform(0.050, 0.078); Q = C[-1] + T[-1] * (y * ln)[:, None] + o * (0.005 + 0.013 * np.sin(y * 2.4) - 0.004 * y)[:, None] + [0, 0, 0]; lock(Q, 0.45 + 0.53 * y, 0.0075 * np.interp(y, (0, 0.3, 0.7, 1), (0.6, 1, 0.9, 0.3)), i % 2)
    print("TRENZA largo %.2f" % L)


def front_fall(K, H, sheets, tm, on, body, grid, both, wavy, uvs, outward, lock, R, MH):
    """Melena que cae por delante: sale de la raya, tapa la oreja, enmarca la cara y descansa sobre el pecho."""
    n, m0, m1 = K["cols"], 10, 30; M = m0 + m1; q = np.linspace(0, 1, n)
    for G, sg in sheets:
        A = np.zeros((n, M, 3))
        for i in range(n):
            c0 = q[i] * 10.5; a = int(c0); f = c0 - a; head_ = G[a, :m0] * (1 - f) + G[a + 1, :m0] * f; head_ = head_ + outward(head_) * (0.0022 * np.linspace(0, 1, m0))[:, None]; p = head_[-1]; d = head_[-1] - head_[-2]
            way = np.array([p - d, p, [sg * (0.0700 + 0.013 * q[i]), ey + 0.062 + 0.056 * q[i], ez - 0.045], [sg * (0.067 + 0.026 * q[i]), ey + 0.050 + 0.072 * q[i], ez - 0.125], [sg * (0.076 + 0.044 * q[i]), ey + 0.018 + 0.058 * q[i], 1.385], [sg * (0.080 + 0.040 * q[i]), -0.13, 1.300], [sg * (0.090 + 0.018 * q[i]), -0.14, K["end"] + 0.16 * (q[i] - 0.45) ** 2]])       # acaba en punta, no a tijera
            way = np.vstack([way, 2 * way[-1] - way[-2]]); C = []
            for k in range(1, len(way) - 2):                                       # curva suave por los puntos de paso
                t = np.linspace(0, 1, 12, endpoint=False)[:, None]; a0, a1, a2, a3 = way[k - 1:k + 3]; C.append(0.5 * (2 * a1 + (a2 - a0) * t + (2 * a0 - 5 * a1 + 4 * a2 - a3) * t ** 2 + (3 * a1 - a0 - 3 * a2 + a3) * t ** 3))
            C = np.vstack([*C, way[-2][None]]); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]; A[i, :m0] = head_; A[i, m0:] = np.stack([np.interp(np.linspace(0, L[-1], m1 + 1)[1:], L, C[:, e]) for e in range(3)], 1)
        def clear(A):
            for i in range(n):
                for j in range(m0, M):
                    x = A[i, j]
                    if x[2] < 1.40:
                        h = [b.y for e in (-0.012, 0, 0.012) if (b := body.ray_cast(Vector((x[0] + e, -0.5, x[2])), Vector((0, 1, 0)))[0]) is not None and b.y < 0.03]
                        if h: x[1] = min(h) - K["clear"] if x[2] < 1.33 else min(x[1], min(h) - K["clear"])
                    else:
                        h, nn, _, dist = body.find_nearest(Vector(x))
                        if h is not None and (Vector(x) - h).dot(nn) < K["clear"] * 0.7 and dist < 0.04: x[:] = np.array(h + nn * K["clear"] * 0.7)
            return A
        for _ in range(5):
            A = clear(A)
            for _ in range(3): B = A.copy(); B[1:-1, m0:-1] = (A[:-2, m0:-1] + A[2:, m0:-1] + A[1:-1, m0 - 1:-2] + A[1:-1, m0 + 1:]) / 4; B[[0, -1], m0:-1] = (A[[0, -1], m0 - 1:-2] + 2 * A[[0, -1], m0:-1] + A[[0, -1], m0 + 1:]) / 4; A = B
        A = clear(A); L = np.linalg.norm(np.diff(A, axis=1), axis=2).mean(0); tf = np.r_[0, np.cumsum(L)] / L.sum() * 0.97; ph = np.linspace(0, 2.2, n)[:, None] + sg * 0.7; u0, u1 = (0.05, 0.33) if sg > 0 else (0.62, 0.34)
        both(wavy(A, ph, K["wave"], tf), uvs(n, tf, u0, u1)); D = wavy(A, ph + 1.1, K["wave"], tf)[:, m0 - 1:]; D = D - outward(D) * 0.004; D[..., 1] += 0.003; grid(D, uvs(n, tf[m0 - 1:] * 0.98, u1, u0), 0)
        for k in range(K["locks"]):                                                 # mechones sueltos encima
            m = 14; a, b = R.uniform(0.14, 0.36), R.uniform(0.76, 1.0); tt = np.linspace(a, b, m); col = np.clip((k + R.uniform(0.1, 0.9)) / K["locks"] * (n - 1) + R.normal(0, 0.5) * tt, 0.05, n - 1.05); i = col.astype(int); f = (col - i)[:, None]; At = np.stack([np.stack([np.interp(tt, tf, A[c, :, e]) for e in range(3)], 1) for c in range(n)]); r = np.arange(m); C = At[i, r] * (1 - f) + At[i + 1, r] * f; e = (tt - a) / (b - a)
            C = wavy(C, R.uniform(0, 6.28), K["wave"] * R.uniform(0.7, 1.3), tt); up = outward(C); up[:, 1] -= 0.8 * smooth(1.42, 1.34, C[:, 2]); C = C + up * (np.interp(e, (0, 0.15, 1), (-0.0015, 1, 1)) * R.uniform(0.001, 0.0035))[:, None]; lock(C, tt, R.uniform(0.0060, 0.0095) * np.interp(e, (0, 0.15, 0.6, 1), (0.08, 1, 1, 0.10)), k % 2)


# Volumen del cuerpo de la Médica, en metros: el mismo campo mueve piel, casaca, bandolera, fonendo y cinturón, así nada se atraviesa.
FRONT = {"Medico": 0.040, "Comunicador": 0.017, "Vigia": 0.025}.get(NAME, 0.0)            # cuánto sale el pecho (la Médica, 0,030 hasta el 2026-12-23)
def volume(P):
    x, y, z = P.T; s = np.tanh(x / 0.02); g = lambda v, c, lo, hi: np.exp(-((v - c) / np.where(v < c, lo, hi)) ** 2); D = np.zeros_like(P); ax = np.abs(x); near = smooth(0.24, 0.19, ax)
    if NAME == "Medico": D[:, 1] += medica.bust_at(BUST, P)                         # medica.bust
    else: front = smooth(0.03, -0.06, y) * g(ax, 0.078, 0.075, 0.058) * g(z, 1.268, 0.062, 0.088); D[:, 1] -= FRONT * front; D[:, 0] += 0.23 * FRONT * s * front; D[:, 2] -= 0.13 * FRONT * front
    waist = g(z, 1.085, 0.085, 0.090) * near * smooth(0.16, 0.12, np.abs(y)); knee = smooth(0.70, 0.60, z) * smooth(0.12, 0.22, z) * near      # talle marcado y pernera entallada
    D[:, 0] -= 0.06 * x * waist; D[:, 1] -= 0.04 * y * waist; D[:, 0] -= 0.085 * (x - s * 0.095) * knee; D[:, 1] -= 0.06 * (y + 0.01) * knee
    if NAME not in ("Medico", "Vigia"):
        rear = smooth(0.0, 0.07, y) * g(ax, 0.070, 0.080, 0.060) * g(z, 0.895, 0.088, 0.075); D[:, 1] += 0.012 * rear; hip = g(z, 0.885, 0.16, 0.085) * near; D[:, 0] += 0.034 * x * hip; return D
    rear = smooth(0.0, 0.07, y) * g(ax, 0.070, 0.080, 0.060) * g(z, 0.895, 0.088, 0.100); D[:, 1] += 0.029 * rear; D[:, 0] += 0.003 * s * rear          # suavizado el 2026-12-28, a petición del usuario (era 0,040)
    hip = g(z, 0.875, 0.17, 0.10) * near; D[:, 0] += 0.066 * x * hip
    leg = g(z, 0.72, 0.20, 0.13) * smooth(0.84, 0.76, z) * near; D[:, 0] += 0.09 * (x - s * 0.095) * leg; D[:, 1] += 0.09 * y * leg          # muslos, para que acompañen
    D[:, 1] += 0.035 * y * g(z, 1.18, 0.30, 0.12) * near                                    # torso algo menos plano
    return D


# La Médica no está: el usuario probó una sonrisa y rasgos más finos y prefirió su cara (2026-12-22).
FACE = {"Comunicador": dict(eye=1.07, lid=0.0014, brow=0.0036, slim=0.070, nose=0.15), "Vigia": dict(eye=1.07, lid=0.0008, brow=0.0028, slim=0.030, nose=0.15, up=0.0021, shut=0.0062, round=1.0)}
def features(P):
    """Rasgos más dulces: ojos algo mayores, cejas sin fruncir, mandíbula fina, nariz menuda y comisuras hacia arriba."""
    F = FACE[NAME]; D = np.zeros_like(P); ax = np.abs(P[:, 0]); s = np.sign(P[:, 0]); A = np.c_[ax, P[:, 1], P[:, 2]]; c = np.array([ex, ey + 0.009, ez]); d = np.linalg.norm((A - c) * [1, 0.8, 1], axis=1); w = smooth(0.034, 0.0172, d)[:, None]; E = (A - c) * (F["eye"] - 1) * w; E[:, 0] *= s; D += E
    face_ = smooth(ey + 0.115, ey + 0.070, P[:, 1]); jaw = smooth(ez - 0.040, ez - 0.088, P[:, 2]) * smooth(ez - 0.150, ez - 0.112, P[:, 2]) * face_; D[:, 0] -= F["slim"] * P[:, 0] * jaw
    nose = ball(A, (0, ey - 0.024, ez - 0.038), (0.022, 0.030, 0.026)); D[:, 0] -= F["nose"] * P[:, 0] * nose; D[:, 2] += 0.0010 * nose; D[:, 1] += 0.0010 * nose
    D[:, 2] += F["lid"] * ball(A, (ex, ey + 0.002, ez + 0.0090), (0.016, 0.016, 0.0062))   # párpado de arriba
    D[:, 2] += F["brow"] * ball(A, (0.017, ey - 0.004, ez + 0.025), (0.017, 0.032, 0.012)) - 0.0006 * ball(A, (0.048, ey, ez + 0.026), (0.014, 0.032, 0.012))
    k = ball(A, (0.0245, ey - 0.001, ez - 0.066), (0.013, 0.022, 0.012)); D[:, 2] += 0.0026 * k; D[:, 0] += 0.0010 * s * k; cheek = ball(A, (0.045, ey + 0.004, ez - 0.034), (0.020, 0.030, 0.017)); D[:, 1] -= 0.0014 * cheek; D[:, 0] += 0.0010 * s * cheek
    r = F.get("round", 0)                                                          # cara más redonda: mejillas llenas, mandíbula ancha y barbilla corta
    if r:
        z = P[:, 2] - ez; wide = np.exp(-((z + 0.058) / 0.027) ** 2) * face_ * smooth(0.029, 0.050, ax); D[:, 0] += r * 0.0040 * s * wide
        D[:, 1] -= r * 0.0016 * ball(A, (0.044, ey + 0.008, ez - 0.050), (0.026, 0.036, 0.026))
        chin = smooth(-0.070, -0.106, z) * smooth(-0.150, -0.114, z) * smooth(ey + 0.095, ey + 0.045, P[:, 1]); D[:, 2] += r * 0.0036 * chin; D[:, 0] += r * 0.0016 * s * smooth(0.002, 0.016, ax) * chin
    return D


def close_mouth(o):
    """La boca del modelo base venía entreabierta 4 mm y se veía un hueco negro: el labio de abajo sube y el de arriba baja hasta tocarse."""
    P = verts(o); N = corner_normals(o.data).copy(); ax = np.abs(P[:, 0]); z = P[:, 2] - ez - FACE[NAME].get("up", 0); on_ = (P[:, 1] < ey + 0.020) & (ax < 0.030); gap = FACE[NAME].get("shut", 0.0044) * np.clip(1 - (ax / 0.0235) ** 2, 0, None) * on_; mid = -0.0668
    D = np.where(z < mid, 0.64 * gap * smooth(-0.108, -0.074, z), -0.36 * gap * smooth(-0.050, -0.0625, z)); P[:, 2] += D; P[:, 1] -= 0.0012 * ball(np.c_[ax, P[:, 1:]], (0, ey - 0.016, ez - 0.066), (0.019, 0.016, 0.011)); set_verts(o, P); o.data.normals_split_custom_set(N.tolist())


def shape(o, field=None):
    volume = field or globals()["volume"]; me = o.data; P = verts(o); N = corner_normals(me).copy(); vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", vi); e = 1e-4; J = np.stack([(volume(P + np.eye(3)[k] * e) - volume(P - np.eye(3)[k] * e)) / (2 * e) for k in range(3)], 2) + np.eye(3)
    T = np.linalg.inv(J).transpose(0, 2, 1); M = np.einsum("nij,nj->ni", T[vi], N); M /= np.linalg.norm(M, axis=1, keepdims=True) + 1e-9; set_verts(o, P + volume(P)); me.normals_split_custom_set(M.tolist())


def tuck_tube(o):
    """El tubo del fonendo se pega a la nuca, debajo de la melena: antes la cortaba por la mitad."""
    me = o.data; P = verts(o); tube = np.zeros(len(P), bool)
    for I in islands(me):
        q = P[I]
        if me.materials[mat_index(me, I[0])].name.endswith("_Ropa") and len(I) < 900 and ((np.abs(q[:, 0]) < 0.03) & (q[:, 1] > 0.02) & (q[:, 2] > 1.38) & (q[:, 2] < 1.50)).any() and q[:, 2].min() > 1.05 and np.ptp(q[:, 2]) < 0.45 and q[:, 1].min() < 0: tube[I] = True
    if not tube.any(): print("sin tubo"); return
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v in bm.verts if tube[v.index] or me.materials[mat_index(me, v.index)].name.endswith("_Pelo")], context="VERTS"); tree = BVHTree.FromBMesh(bm); bm.free(); N = corner_normals(me).copy(); Q = P.copy(); back = [i for i in np.nonzero(tube)[0] if P[i, 1] > 0.0 and P[i, 2] > 1.34]; gap = np.full(len(P), np.nan)
    for i in back:
        h = tree.ray_cast(Vector((P[i, 0], 0.4, P[i, 2])), Vector((0, -1, 0)))[0]; gap[i] = P[i, 1] - h.y if h is not None and h.y > -0.02 else np.nan
    for i in back:
        near = [j for j in back if abs(P[j, 0] - P[i, 0]) < 0.012 and not np.isnan(gap[j])]
        if near: Q[i, 1] -= max(0, min(gap[j] for j in near) - 0.001) * float(smooth(0.0, 0.03, P[i, 1]))
    print("tubo", int(tube.sum()), "movido %.1f mm" % (1000 * (P - Q)[:, 1].max())); set_verts(o, Q); me.normals_split_custom_set(N.tolist())


def no_shadow(o):
    """Ojos, cejas, pestañas y gafas pasan a materiales aparte que no dan sombra: con la linterna manchaban toda la cuenca del ojo."""
    me = o.data; P = verts(o); n = len(me.materials); small = np.zeros(len(P), bool)
    for I in islands(me):
        q = P[I]; m = (q.min(0) + q.max(0)) / 2; front = q[:, 1].min() < ey + 0.012 and abs(m[2] - ez) < 0.040 and q[:, 2].max() < ez + 0.045 and q[:, 2].min() > ez - 0.045
        if front and len(I) < 700 and me.materials[mat_index(me, I[0])].name.endswith("_Cabeza"): small[I] = True
    slots = sorted({p.material_index for p in me.polygons if small[p.vertices[0]]}); zone = [me.materials[i].name for i in slots]; N = corner_normals(me).copy()
    for i in slots: me.materials.append(bpy.data.materials.get(me.materials[i].name + "Cerca") or bpy.data.materials.new(me.materials[i].name + "Cerca"))
    for p in me.polygons:
        if small[p.vertices[0]]: p.material_index = n + slots.index(p.material_index)
    me.normals_split_custom_set(N.tolist()); print("CERCA", o.name, zone, "caras", sum(p.material_index >= n for p in me.polygons))


def neckline(o):
    """El borde del cuello se mete bajo la ropa: antes asomaba a dientes por el hombro."""
    me = o.data; P = verts(o); hd = max((I for I in islands(me) if me.materials[mat_index(me, I[0])].name.endswith("_Cabeza") and P[I][:, 2].max() > ez + 0.05), key=len); rest = np.ones(len(P), bool); rest[hd] = False
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); B = np.array([v.co for v in (bm.verts[i] for i in hd) if v.is_boundary and v.co.z < 1.46]); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not rest[v.index] or not any(me.materials[f.material_index].name.endswith("_Ropa") for f in v.link_faces)], context="VERTS"); tree = BVHTree.FromBMesh(bm); bm.free()
    if not len(B): print("cuello sin borde"); return
    N = corner_normals(me).copy()
    for i in hd:
        if P[i, 2] > 1.47: continue
        k = 1 - float(smooth(0.012, 0.030, np.linalg.norm(B - P[i], axis=1).min())); h, nn, _, dist = tree.find_nearest(Vector(P[i]))
        if k > 0 and h is not None and dist < 0.03: d = float((Vector(P[i]) - h).dot(nn)); P[i] = P[i] + np.array(nn) * (min(d, -0.004) - d) * k
    set_verts(o, P); me.normals_split_custom_set(N.tolist())


HAND = 0.87        # la mano de la Médica medía 20,5 cm, como la de un hombre: 17,8
# Grosor del brazo respecto al modelado, de hombro a muñeca (0-1 brazo, 1-2 antebrazo): el antebrazo medía 4 cm.
ARM = [(0.15, 1.0), (0.40, 1.12), (0.75, 1.34), (1.0, 1.50), (1.15, 1.62), (1.35, 1.64), (1.60, 1.56), (1.90, 1.36), (2.0, 1.28)]


def arms(objects):
    """Brazos con volumen de mujer adulta y manos a su medida. Ropa, reloj y banda de color van con la piel."""
    B = {b.name: (np.array(b.head_local), np.array(b.tail_local)) for b in arm.data.bones}; keys = np.array(ARM)
    for side in ("Left", "Right"):
        a, m, w = B[f"SW_{side}UpperArm"][0], B[f"SW_{side}LowerArm"][0], B[f"SW_{side}Hand"][0]; end = w + (w - m) / np.linalg.norm(w - m)
        own = [f"SW_{side}{n}" for n in ("UpperArm", "LowerArm", "Hand")]; hand_dir = end - w
        for o in objects:
            me = o.data; P = verts(o); N = corner_normals(me).copy(); names = {g.index: g.name for g in o.vertex_groups}
            part = lambda n: n in own or any(n.startswith(f"SW_{side}{f}") for f in ("Index", "Fingers", "Thumb"))
            for v in me.vertices:
                k = sum(g.weight for g in v.groups if part(names[g.group])); total = sum(g.weight for g in v.groups)
                if k <= 0 or total <= 0: continue
                p = P[v.index]; u = (m - a) / np.linalg.norm(m - a); l = hand_dir; t = float(np.dot(p - a, u) / np.linalg.norm(m - a)); d = float(np.dot(p - w, l))
                if float(np.dot(p - m, l)) > 0 and t > 0.93: t = 1 + float(np.dot(p - m, l) / np.linalg.norm(w - m)); c, ax = m, l
                else: c, ax = a, u
                if d > 0: r = HAND + (keys[-1, 1] - HAND) * (1 - float(smooth(0.0, 0.035, d))); q = w + l * d * HAND + (p - w - l * d) * r
                else: r = float(np.interp(min(t, 2.0), keys[:, 0], keys[:, 1])); foot = c + ax * float(np.dot(p - c, ax)); q = foot + (p - foot) * r
                P[v.index] = p + (q - p) * (k / total)
            set_verts(o, P); me.normals_split_custom_set(N.tolist())
        only(arm); bpy.ops.object.mode_set(mode="EDIT")                              # los dedos se acortan con la mano
        for b in arm.data.edit_bones:
            if any(b.name.startswith(f"SW_{side}{f}") for f in ("Index", "Fingers", "Thumb")): b.use_connect = False
        for b in arm.data.edit_bones:
            if any(b.name.startswith(f"SW_{side}{f}") for f in ("Index", "Fingers", "Thumb")): h, t = Vector(w) + (b.head - Vector(w)) * HAND, Vector(w) + (b.tail - Vector(w)) * HAND; roll = b.roll; b.head, b.tail = h, t; b.roll = roll
        bpy.ops.object.mode_set(mode="OBJECT")


def mat_index(me, v):
    if me.name not in _mi or len(_mi[me.name]) != len(me.vertices):
        a = np.zeros(len(me.vertices), int)
        for p in me.polygons: a[list(p.vertices)] = p.material_index
        _mi[me.name] = a
    return _mi[me.name][v]


_mi = {}


def texture(path, H):
    """2048 x 1024: a la izquierda la lámina (1536), a la derecha cuatro mechones, abajo las pestañas."""
    w, h = 2048, 1024; R = np.random.default_rng(7); G = np.array([rgb(*c) for c in H["color"]]); base = np.stack([np.interp(np.linspace(0, 1, h), np.linspace(0, 1, len(G)), G[:, k]) for k in range(3)], 1); C = np.repeat(base[:, None] * (0.78 if NAME not in ("Medico", "Vigia") else 0.80), w, 1); A = np.zeros((h, w))
    clump = np.interp(np.arange(1536), np.linspace(0, 1535, 61), R.uniform(-1, 1, 61)); low = np.interp(np.arange(1536), np.linspace(0, 1535, 23), R.uniform(-1, 1, 23))
    def stroke(x0, end, first, wide, tone, wob, lo_, hi__):
        y = np.arange(first, end); u = y / h; x = x0 + wob[0] * np.sin(u * wob[1] + wob[2]) * u + wob[3] * u * u; ww = wide * (1 - 0.8 * smooth(0.80, 1.0, (y - first) / max(1, end - first))) * smooth(-0.02, 0.03, (y - first) / h); L = int(math.ceil(wide)) + 1; X = np.floor(x).astype(int)[:, None] + np.arange(-L, L + 1); a = np.clip(ww[:, None] - np.abs(X - x[:, None]) + 0.5, 0, 1); ok = (X >= lo_) & (X < hi__); Y = np.repeat(y[:, None], X.shape[1], 1)
        sh = (1 - 0.40 * np.abs(X - x[:, None]) / np.maximum(ww, 0.5)[:, None]).clip(0.45); c = base[y][:, None] * tone * sh[..., None]; Y, X, a, c = Y[ok], X[ok], a[ok], c[ok]; C[Y, X] = C[Y, X] * (1 - a[:, None]) + c * a[:, None]; A[Y, X] = np.maximum(A[Y, X], a)
    for q in range(5200):
        x = R.uniform(0, 1536); xi = int(x); edge = min(x, 1536 - x)
        if edge < 70 and R.random() > edge / 70: continue
        end = int(h * np.clip(0.86 + 0.09 * clump[xi] + R.normal(0, 0.055), 0.45, 0.995)); tone = R.uniform(0.50, 1.42) * (1 + 0.22 * low[xi]) * (1 + 0.20 * clump[xi]) * (1.55 if R.random() < 0.11 else 1); stroke(x, end, int(R.uniform(0, 14)), R.uniform(0.75, 1.75), tone, (R.uniform(0, 7), R.uniform(3, 9), R.uniform(0, 6), R.normal(0, 9)), 0, 1536)
    A[:int(h * 0.50), 70:1466] = np.maximum(A[:int(h * 0.50), 70:1466], np.linspace(0.3, 1, 12).repeat(1396).reshape(12, 1396)[np.minimum(np.arange(int(h * 0.50)), 11)] * smooth(h * 0.50, h * 0.42, np.arange(int(h * 0.50)))[:, None])    # maciza hasta media altura
    if NAME == "Vigia":                                                             # mechones gruesos y enteros, con las puntas juntas
        m = np.arange(int(h * 0.90)); A[:len(m), 40:1496] = np.maximum(A[:len(m), 40:1496], (smooth(0, 14, m) * smooth(h * 0.90, h * 0.80, m))[:, None])
    for v in range(4):
        x0 = 1546 + v * 124
        for q in range(130): o = np.clip(R.normal(0, 0.42), -0.95, 0.95); stroke(x0 + 57 + o * 50, int(h * (R.uniform(0.70, 0.97) - 0.08 * abs(o))), int(R.uniform(0, 50)), R.uniform(0.75, 1.6), R.uniform(0.58, 1.60), (R.uniform(0, 5), R.uniform(3, 8), R.uniform(0, 6), R.normal(0, 7)), x0, x0 + 114)
    if NAME == "Comunicador": C[:-64, 1537:1546] = rgb(28, 150, 142); A[:-64, 1537:1546] = 1    # la goma de la trenza
    C *= (0.62 + 0.38 * smooth(0.0, 0.16, np.linspace(0, 1, h)))[:, None, None]      # la raíz, en sombra
    if True:                                                                       # pestañas: misma franja y mismas coordenadas de siempre
        L = np.zeros((64, w)); xs = np.arange(w)
        for q in range(70): x0 = R.uniform(0, w); u = np.arange(64) / 64 / R.uniform(0.7, 1); L = np.maximum(L, np.clip((8.4 * (1 - u) + 0.3)[:, None] - np.abs(xs[None] - x0 - 52 * (u ** 2)[:, None]), 0, 1) * (u < 1)[:, None])
        L[:7] = 1; A[-64:] = L; C[-64:] = rgb(26, 19, 17)
    png(path, np.concatenate([srgb(C), A[..., None]], -1))


def replace_hair(o, level, new):
    """Quita la melena anterior (las pestañas se quedan) y une la nueva, sin perder las normales del resto."""
    me = o.data; slot = next(i for i, m in enumerate(me.materials) if m.name.endswith("_Pelo")); P = verts(o); hair = np.zeros(len(P), bool)
    for p in me.polygons:
        if p.material_index == slot: hair[list(p.vertices)] = True
    for I in islands(me):
        if hair[I[0]] and len(I) < 40 and np.abs(P[I].mean(0) - [0, ey + 0.004, ez]).max() < 0.06 and np.ptp(P[I][:, 2]) < 0.025: hair[I] = False
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v in bm.verts if hair[v.index]], context="VERTS"); bm.to_mesh(me); bm.free(); old = corner_normals(me).copy()
    VV, UU, NN, FF, LOD = new; F = FF[((LOD >= level) & (LOD != 3)) | ((LOD == 3) & (level == 2))]; used, F = np.unique(F, return_inverse=True); F = F.reshape(-1, 4); m = bpy.data.meshes.new("melena"); m.from_pydata(VV[used].tolist(), [], F.tolist()); uv = m.uv_layers.new(name=me.uv_layers[0].name); vi = np.empty(len(m.loops), np.int32); m.loops.foreach_get("vertex_index", vi); uv.data.foreach_set("uv", UU[used][vi].astype(np.float32).ravel()); m.materials.append(me.materials[slot])
    h = bpy.data.objects.new("melena", m); bpy.context.scene.collection.objects.link(h); shade(h); z = VV[used][:, 2]; k = smooth(1.42, 1.54, z); rest = 0.5 * smooth(1.30, 1.42, z); set_weights(h, np.c_[k, (1 - k) * rest, (1 - k) * (1 - rest)], ["SW_Head", "SW_Neck", "SW_Chest"]); add_n = NN[used][vi]; nl = len(me.loops)
    only(o, h); bpy.ops.object.join(); N = corner_normals(o.data).copy(); assert len(N) == nl + len(add_n); N[:nl] = old; N[nl:] = add_n; o.data.normals_split_custom_set(N.tolist()); print(o.name, tris(o))


# ============================================================ cara
def face(o):
    P = verts(o); parts = islands(o.data); balls = [I for I in parts if len(I) == 98 and P[I][:, 2].min() > 1.5 and abs(P[I][:, 0].mean()) < 0.05]; ball = np.zeros(len(P), bool)
    for I in balls: ball[I] = True
    D = {n: np.zeros_like(P) for n in ("Parpadeo", "MiradaX", "MiradaY", "Cejas")}; bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); slots = [m.name.endswith("_Pelo") for m in o.data.materials]; skin = np.zeros(len(P), bool)
    thin_ = []; big = max((I for I in parts if P[I][:, 2].min() > 1.3 and P[I][:, 2].max() > ez + 0.05 and not slots[bm.verts[I[0]].link_faces[0].material_index]), key=len); skin[big] = True
    for I in parts:                                                                # línea de los ojos, pestañas y cejas: van con la piel; las gafas no
        if len(I) < 100 and not ball[I[0]] and abs(abs(P[I][:, 0].mean()) - ex) < 0.02 and abs(P[I][:, 2].mean() - ez) < 0.032 and P[I][:, 1].mean() < ey + 0.012 and np.ptp(P[I][:, 1]) > 0.009: skin[I] = True; thin_.extend(I if P[I][:, 2].mean() - ez < 0.012 else [])
    see = bm.copy(); see.verts.ensure_lookup_table(); bmesh.ops.delete(see, geom=[v for v in see.verts if not (skin[v.index] or ball[v.index])], context="VERTS"); see.faces.ensure_lookup_table(); tree = BVHTree.FromBMesh(see)
    for I in balls:
        lo, hi = P[I].min(0), P[I].max(0); c = np.array([(lo[0] + hi[0]) / 2, 0, (lo[2] + hi[2]) / 2]); r = (hi[2] - lo[2]) / 2 + 0.0002; c[1] = lo[1] + r; sg = 1 if c[0] > 0 else -1
        isball = lambda p: abs(np.linalg.norm(np.array(p) - c) - r) < 0.0004
        X = np.arange(-0.0165, 0.0166, 0.0005); up, dn = np.full(len(X), np.nan), np.full(len(X), np.nan)
        for i, dx in enumerate(X):                                                 # abertura real del ojo, medida con rayos desde delante
            zs = [dz for dz in np.arange(-0.012, 0.0121, 0.0004) if (q := tree.ray_cast(Vector((c[0] + dx, c[1] - 0.06, c[2] + dz)), Vector((0, 1, 0)))[0]) is not None and isball(q)]
            if zs: up[i], dn[i] = max(zs), min(zs)
        ok = ~np.isnan(up); assert ok.sum() > 20, "abertura del ojo"; a, b = X[ok][0], X[ok][-1]; gap = lambda x: np.where((x > a - 0.003) & (x < b + 0.003), np.interp(x, np.r_[a - 0.003, X[ok], b + 0.003], np.r_[0, (up - dn)[ok], 0]), 0); U = lambda x: np.interp(x, X[ok], up[ok]); Lw = lambda x: np.interp(x, X[ok], dn[ok])
        near = skin & (np.abs(P[:, 0] - c[0]) < 0.024) & (np.abs(P[:, 2] - c[2]) < 0.03) & (P[:, 1] < c[1] + 0.004); q = P[near] - c; x, z = q[:, 0], q[:, 2]; edge = U(x); middle = (U(x) + Lw(x)) / 2
        strip = np.isin(np.nonzero(near)[0], thin_)                               # la línea del ojo y las pestañas bajan enteras, sin deformarse
        w = np.where(z > middle, smooth(edge + 0.0125, edge + 0.0005, z), 0.0); w = np.where(strip, smooth(Lw(x) - 0.001, Lw(x) + 0.003, z), w); dz = -(gap(x) * 0.93 + 0.0004) * w; low = np.where(z <= middle, smooth(Lw(x) - 0.010, Lw(x), z), 0.0); dz += gap(x) * 0.07 * low; new = z + dz; rr = r * r - x * x - new * new; front = -np.sqrt(np.clip(rr, 0, None)); lift = np.where(rr > 0, np.minimum(0, front - 0.0011 - q[:, 1]), 0) * np.maximum(w, low) * (q[:, 1] < -0.004); D["Parpadeo"][near] += np.stack([0 * x, lift, dz], 1)
        q = P[I] - c
        for n, ax, ang in (("MiradaX", 2, 0.42), ("MiradaY", 0, 0.32)):              # al valor 1: 24 grados hacia +X del modelo, 18 hacia arriba
            s = ang if n == "MiradaX" else -ang; Q = q @ np.array(Matrix.Rotation(s, 3, "XYZ"[ax])).T; D[n][I] = Q - q
        inner = ball_at(P, (sg * 0.013, ey - 0.006, ez + 0.022), (0.012, 0.03, 0.010)) * skin; outer = ball_at(P, (sg * 0.040, ey, ez + 0.022), (0.014, 0.03, 0.010)) * skin; D["Cejas"][:, 2] += 0.0034 * inner + 0.0008 * outer; D["Cejas"][:, 0] -= sg * 0.0012 * inner
        print("ojo", "x %.4f" % c[0], "abertura %.1f mm" % (1000 * np.nanmax(up - dn)))
    bm.free(); see.free(); o.shape_key_add(name="Basis", from_mix=False)
    for n, d in D.items(): k = o.shape_key_add(name=n, from_mix=False); k.data.foreach_set("co", (P + d).astype(np.float32).ravel()); k.value = 0


def ball_at(P, c, r): return ball(P, c, r)


if NAME in FACE:
    for o in bodies: close_mouth(o); shape(o, features)
    V = verts(bodies[0])
MEN = NAME in ("Tecnico", "Investigador", "Explorador", "Logistica", "Guardabosques")
if MEN:                                                                             # cara y pelo propios (hombres.py)
    import hombres
    for o in bodies: shape(o, hombres.field(NAME, (ex, ey, ez)))
    V = verts(bodies[0]); me = bodies[0].data
if NAME in ("Medico", "Vigia"):
    arms([*bodies, bpy.data.objects["Accent"]])
    for o in bodies: tuck_tube(o)
    before = [verts(o).copy() for o in bodies]
    if NAME == "Medico": import medica; BUST = medica.bust(bodies[0])
    for o in [*bodies, bpy.data.objects["Accent"]]: shape(o)
    if NAME == "Medico":                                                            # cinturón, bandolera, botiquín, fonendo y mangas, otra vez en su sitio
        for i, o in enumerate(bodies): medica.dress(o, before[i], i)
        _mi.clear()
    V = verts(bodies[0]); me = bodies[0].data; mat_of = np.zeros(len(V), int)
    for p in me.polygons: mat_of[list(p.vertices)] = p.material_index
    if NAME == "Medico": isl = islands(me); head = max((I for I in isl if mats[mat_of[I[0]]].endswith("_Cabeza") and V[I][:, 2].min() > 1.3 and V[I][:, 2].max() > ez + 0.05), key=len)
elif FRONT:
    for o in [*bodies, bpy.data.objects["Accent"]]: shape(o)
if NAME in HAIR:
    new = melena(HAIR[NAME]); path = f"{TEX}/T_{NAME}_Pelo_BaseColor.png"; texture(path, HAIR[NAME])
    for i, o in enumerate(bodies): replace_hair(o, (0, 1, 2)[i], new)
    for im in bpy.data.images:
        if im.filepath and "_Pelo_" in im.filepath: im.filepath = path; im.reload()
if MEN:
    path = f"{TEX}/T_{NAME}_Pelo_BaseColor.png"; hombres.texture(path, hombres.HAIR[NAME], png); mat = hombres.material(NAME, path); new = hombres.locks(NAME, bodies[0], head, (ex, ey, ez))
    for i, o in enumerate(bodies): hombres.dress(o, i, new, mat)
    _mi.clear()
if NAME == "Medico": before = [verts(o).copy() for o in bodies[:2]]
if NAME in ("Medico", "Vigia"): neckline(bodies[0]); neckline(bodies[1])
if NAME == "Medico":                                                                # en el escote, la piel del cuello se ve: allí no se mete bajo la ropa
    for o, q in zip(bodies[:2], before): P = verts(o); w = smooth(-0.004, 0.002, medica.vee(q))[:, None]; set_verts(o, P * (1 - w) + q * w); medica.escote(o)
manos.graft(arm, bodies, NAME, TEX, HERE, png)
if NAME == "Medico": medica.detail(bodies, TEX, png)
if NAME == "Vigia": import vanesa; vanesa.dress(bodies, (ex, ey, ez), TEX, png)
import tela; tela.detail(NAME, bodies, TEX, png)
face(bodies[0])
for o in bodies[:2]: no_shadow(o)
bpy.data.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True)
# FBX: los mismos valores que hornear.py; girado 180 grados porque Unity lo recibiría de espaldas
accent = bpy.data.objects["Accent"]; turn = Matrix.Rotation(math.pi, 4, "Z")
for o in [*bodies, accent]:
    N = corner_normals(o.data).copy(); me = o.data; keys = me.shape_keys; me.transform(turn, shape_keys=True); me.normals_split_custom_set((N * [-1, -1, 1]).tolist()); me.update()
only(arm); arm.data.transform(turn)
only(arm, *bodies, accent)
bpy.ops.export_scene.fbx(filepath=f"{TEX}/CH_{NAME}.fbx", use_selection=True, object_types={"ARMATURE", "MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=False,
    mesh_smooth_type="FACE", use_triangles=True, use_armature_deform_only=True, add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", bake_anim=False, path_mode="STRIP", embed_textures=False)
print("FBX", NAME, [(o.name, tris(o)) for o in bodies])
