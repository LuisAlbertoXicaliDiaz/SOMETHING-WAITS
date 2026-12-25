"""Manos detalladas de los seis personajes. Lo llama acabado.py antes de la cara.

Quita la mano modelada (o el guante) y pone la de Manos.blend: anillos en cada nudillo, uñas, y meñique y anular con huesos propios.
La muñeca se ajusta a la forma que tenía la anterior, así que puños y correas siguen en su sitio. Textura propia: T_<Nombre>_Manos_*.png.
"""
from lib import *
import json, os
S = 1024
FINGERS = {"Thumb": 1, "Index": 2, "Fingers": 3, "Ring": 4, "Pinky": 5}; MH = {"thumb": "Thumb", "index": "Index", "middle": "Fingers", "ring": "Ring", "pinky": "Pinky"}
# base; largo de muñeca a punta (m); guante: grosor, «corto» (dedos al aire); cut: dónde se une a un antebrazo desnudo; uñas: color
LOOKS = {
    "Tecnico": dict(base="Hombre", long=0.196, glove=0.0022, palm=True, band=True),
    "Medico": dict(base="Mujer", long=0.172, cut=-0.045, nails=(176, 14, 44)),
    "Investigador": dict(base="Hombre", long=0.192),
    "Explorador": dict(base="Hombre", long=0.194, glove=0.0018),
    "Comunicador": dict(base="Mujer", long=0.174, glove=0.0012, short=True, nails=(0, 158, 160)),
    "Logistica": dict(base="Hombre", long=0.192, glove=0.0013, short=True),
    "Guardabosques": dict(base="Hombre", long=0.195, glove=0.0019),
    "Vigia": dict(base="Mujer", long=0.172, cut=-0.045, nails=(206, 150, 136)),
}
unit = lambda a: a / np.linalg.norm(a)
linear = lambda c: np.where(np.asarray(c) <= 0.04045, np.asarray(c) / 12.92, ((np.asarray(c) + 0.055) / 1.055) ** 2.4)


def rgb(*c): return linear(np.array(c) / 255)
def mix(a, b, k): k = np.asarray(k); k = k[:, None] if k.ndim == 1 else k; return a * (1 - k) + b * k
def turn(axis, angle): return np.array(Matrix.Rotation(angle, 3, Vector(axis)))
def between(a, b): return np.array(Vector(a).rotation_difference(Vector(b)).to_matrix())
def frame(x, y): x = unit(x); z = unit(np.cross(x, y)); return np.stack([x, np.cross(z, x), z], 1)
def loop_normals(me): N = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get("vector", N); return N.reshape(-1, 3).astype(float)


def pieces(o):
    """Pieza suelta de cada vértice, contando como uno los que repiten las costuras."""
    P = verts(o); weld = np.unique((P * 2e4).round().astype(np.int64), axis=0, return_inverse=True)[1].ravel(); E = np.array([e.vertices[:] for e in o.data.edges]); a, b = weld[E[:, 0]], weld[E[:, 1]]; lab = np.arange(weld.max() + 1)
    while True:
        m = np.minimum(lab[a], lab[b]); new = lab.copy(); np.minimum.at(new, a, m); np.minimum.at(new, b, m); new = new[new]
        if (new == lab).all(): return lab[weld]
        lab = new


def part_weight(o, test): return np.array([sum(q.weight for q in v.groups if test(o.vertex_groups[q.group].name)) for v in o.data.vertices])


class Hand:
    """La mano izquierda de base, con lo que hace falta para pintarla y doblarla."""
    def __init__(self, here, kind):
        with bpy.data.libraries.load(os.path.join(here, "Manos.blend")) as (src, dst): dst.objects = ["Mano_" + kind]
        self.o = o = dst.objects[0]; bpy.context.scene.collection.objects.link(o); me = o.data; self.P = P = verts(o); J = {k: np.array(v) for k, v in json.loads(o["huesos"]).items()}; self.J = J
        names = [g.name for g in o.vertex_groups]; W = np.zeros((len(P), len(names)))
        for v in me.vertices:
            for g in v.groups: W[v.index, g.group] = g.weight
        W /= np.maximum(W.sum(1, keepdims=True), 1e-9); self.W = {("SW_Left" + (MH[n.split("_")[0]] + n.split("_")[1][1] if n.split("_")[0] in MH else {"hand_l": "Hand", "lowerarm_l": "LowerArm"}[n])): W[:, i] for i, n in enumerate(names)}
        self.chain = {f: [J[f"finger-{i}-{j}"] for j in (1, 2, 3, 4)] for f, i in FINGERS.items()}; self.along = unit((self.chain["Fingers"][0] + self.chain["Ring"][0]) / 2 - J["hand"])
        side = self.chain["Index"][0] - self.chain["Ring"][0]; self.side = unit(side - self.along * (side @ self.along)); b = np.cross(self.along, self.side); self.back = b if b[2] > 0 else -b                    # brazos abiertos: el dorso mira arriba
        w = np.stack([sum(self.W.get(f"SW_Left{f}{j}", 0) for j in "123") for f in FINGERS], 1); self.finger = np.where(w.max(1) > 0.5, w.argmax(1), -1); self.nail, self.up = {}, {}
        F = [list(p.vertices) for p in me.polygons]; tree = BVHTree.FromPolygons([Vector(p) for p in P], F); C = np.array([p.center[:] for p in me.polygons]); FN = np.array([p.normal[:] for p in me.polygons]); edges = {}
        for i, p in enumerate(me.polygons):
            for k in p.edge_keys: edges.setdefault(k, []).append(i)
        for f in FINGERS:
            c = self.chain[f]; d = unit(c[3] - c[2]); up = self.back + (self.side * 0.9 if f == "Thumb" else 0); up = unit(up - d * (up @ d)); at = c[2] + (c[3] - c[2]) * 0.62; seed = tree.ray_cast(Vector(at + up * 0.03), Vector(-up), 0.05)[2]
            dirs = lambda i: [(k, j, unit((P[list(k)].mean(0) - C[i]))) for k in me.polygons[i].edge_keys for j in edges[k] if j != i]; s_ = np.cross(d, up); got = set()
            def long(i): q = P[list(me.polygons[i].vertices)] @ d; return np.ptp(q)
            pair = max((x for x in dirs(seed) if abs(x[2] @ s_) > 0.8), key=lambda x: FN[x[1]] @ FN[seed] - abs((P[list(x[0])].mean(0) - at) @ s_) * 200)[1]
            for start in (seed, pair):                                               # la uña son dos columnas de caras entre el pliegue de la base y la punta
                got.add(start)
                for way in (1, -1):
                    i = start
                    for _ in range(6):
                        nxt = [x for x in dirs(i) if x[2] @ d * way > 0.8]
                        if not nxt: break
                        i = nxt[0][1]
                        if FN[i] @ FN[start] < 0.80 or way < 0 and long(i) < 0.0014: break
                        got.add(i)
            self.nail[f] = sorted(got); n = FN[self.nail[f]].mean(0); self.up[f] = unit(n - d * (n @ d))
        print("uñas", {f: len(n) for f, n in self.nail.items()})

    def fingers_t(self, f, Q):
        """A lo largo del dedo, de 0 (nudillo) a 3 (punta), y milímetros a cada articulación."""
        c = self.chain[f]; seg = [c[i + 1] - c[i] for i in range(3)]; t = np.stack([((Q - c[i]) @ s) / (s @ s) for i, s in enumerate(seg)], 1); out = np.where(t[:, 0] < 1, t[:, 0], np.where(t[:, 1] < 1, 1 + np.maximum(t[:, 1], 0), 2 + np.maximum(t[:, 2], 0)))
        mm = np.stack([(Q - c[i]) @ unit(unit(c[i] - c[max(i - 1, 0)] if i else seg[0]) + unit(seg[i])) for i in range(3)], 1) * 1000; return out, mm


def maps(h):
    """Coordenadas nuevas (la mano llena un cuadrado) y, por texel, posición, normal y dedo."""
    me = h.o.data; uv = me.uv_layers.active; U = np.array([l.uv[:] for l in uv.data]); strip = U[:, 1] > 0.5; Q = (U - [0.5665, 0.0035]) / 0.2; u0 = U[strip].min(0) if strip.any() else np.zeros(2); Q[strip] = np.stack([0.02 + (U[strip][:, 1] - u0[1]) * 3.6, 0.985 - (U[strip][:, 0] - u0[0]) * 3.6], 1); uv.data.foreach_set("uv", Q.astype(np.float32).ravel())
    pos, nor, fin, got = np.zeros((S, S, 3)), np.zeros((S, S, 3)), np.full((S, S), -1), np.zeros((S, S), bool); nail = np.full((S, S), False); src, bar = np.zeros((S, S, 3), int), np.zeros((S, S, 3)); FW = np.stack([sum(h.W.get(f"SW_Left{f}{j}", 0) for j in "123") for f in FINGERS], 1); N = normals(h.o); me.calc_loop_triangles(); face_nail = {i for n in h.nail.values() for i in n}; a3 = a2 = 0
    for t in me.loop_triangles:
        T = Q[list(t.loops)] * S; v = list(t.vertices); lo, hi = np.floor(T.min(0) - 1).astype(int).clip(0, S - 1), np.ceil(T.max(0) + 1).astype(int).clip(0, S - 1); x, y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1)); den = (T[1, 1] - T[2, 1]) * (T[0, 0] - T[2, 0]) + (T[2, 0] - T[1, 0]) * (T[0, 1] - T[2, 1])
        if abs(den) < 1e-9: continue
        a = ((T[1, 1] - T[2, 1]) * (x + .5 - T[2, 0]) + (T[2, 0] - T[1, 0]) * (y + .5 - T[2, 1])) / den; b = ((T[2, 1] - T[0, 1]) * (x + .5 - T[2, 0]) + (T[0, 0] - T[2, 0]) * (y + .5 - T[2, 1])) / den; c = 1 - a - b; ok = (a > -1e-6) & (b > -1e-6) & (c > -1e-6); w = np.stack([a[ok], b[ok], c[ok]], 1); y, x = y[ok], x[ok]
        pos[y, x] = w @ h.P[v]; nor[y, x] = w @ N[v]; fw = w @ FW[v]; fin[y, x] = np.where(fw.max(1) > 0.5, fw.argmax(1), -1); src[y, x] = v; bar[y, x] = w; nail[y, x] = t.polygon_index in face_nail; got[y, x] = True; a3 += t.area; a2 += abs(den) / 2
    return pos, nor / np.maximum(np.linalg.norm(nor, axis=2, keepdims=True), 1e-9), fin, nail, got, math.sqrt(a3 / a2), src, bar


def spread(A, got, steps=14):
    """Rellena alrededor de cada isla para que el filtrado no coja el fondo."""
    A, got = A.copy(), got.copy()
    for _ in range(steps):
        s, n = np.zeros_like(A), np.zeros(got.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): g = np.roll(got, (dy, dx), (0, 1)); s += np.roll(A, (dy, dx), (0, 1)) * g[..., None]; n += g
        new = ~got & (n > 0); A[new] = s[new] / n[new][:, None]; got |= new
    A[~got] = A[got].mean(0); return A


def paint_hand(h, L, tone, cloth, cloth2, gloss, before=None):
    """Color, brillo y relieve de cada texel, a partir de dónde está en la mano."""
    pos, nor, fin, nail, got, mpp, src, bar = maps(h); Q, N = pos[got], nor[got]; f, isnail = fin[got], nail[got]; n = len(Q); J = h.J; w = J["hand"]; H = np.zeros(n); line = np.zeros(n); red = np.zeros(n); T, MM, UP = np.zeros(n), np.zeros((n, 3)), N @ h.back
    size = np.linalg.norm(h.chain["Fingers"][3] - w); grain = noise(Q, 900, 5) * 0.5 + noise(Q, 1900, 6) * 0.5; wob = noise(Q, 260, 8) * 0.55 + noise(Q, 90, 9) * 0.5
    for i, k in enumerate(FINGERS):
        m = f == i; t, mm = h.fingers_t(k, Q[m]); T[m], MM[m] = t, mm; UP[m] = N[m] @ h.up[k]; up = UP[m]; dorsal, palmar = smooth(0.25, 0.75, up), smooth(0.05, -0.45, up); hh, ll = np.zeros(m.sum()), np.zeros(m.sum())
        for j in (1, 2):
            r = 1.0 if j == 1 else 0.72; x = mm[:, j] + wob[m]                        # pliegues: dos por la palma, un abanico corto por el dorso
            for off, a in (((-0.9, 1.0), (1.3, 0.6)) if j == 1 else ((0.0, 1.0),)): g = bell(x, off, 0.42) * a; hh -= 0.00034 * g * palmar; ll += 0.55 * g * palmar
            for off, a in ((-3.6, 0.5), (-2.1, 0.85), (-0.6, 1.0), (1.0, 0.9), (2.5, 0.55)): g = bell(x + 0.35 * wob[m], off * r, 0.36) * a; hh -= 0.00022 * g * dorsal; ll += 0.30 * g * dorsal
            red[m] += 0.55 * bell(mm[:, j], 0, 5.5 * r) * dorsal
        base = bell(t, 0.52 if k != "Thumb" else -1, 0.035); hh -= 0.0003 * base * palmar; ll += 0.45 * base * palmar; red[m] += 0.45 * smooth(2.35, 2.9, t) * (palmar + 0.35) + 0.10 * palmar; H[m] += hh; line[m] += ll
    back, palm = smooth(0.15, 0.7, N @ h.back) * (f < 0), smooth(0.0, -0.5, N @ h.back) * (f < 0)
    for k in ("Index", "Fingers", "Ring", "Pinky"):                                   # nudillos y tendones del dorso
        a, b = h.chain[k][0], w + (h.chain[k][0] - w) * 0.30; ab = b - a; t = np.clip(((Q - a) @ ab) / (ab @ ab), 0, 1); off = Q - a - t[:, None] * ab; across = np.linalg.norm(off - np.outer(off @ h.back, h.back), axis=1)
        red += 0.50 * np.exp(-(np.linalg.norm(np.cross(Q - a, h.back), axis=1) / 0.0085) ** 2) * smooth(0.15, 0.7, N @ h.back); H += 0.00050 * np.exp(-(across / 0.0028) ** 2) * np.sin(np.pi * np.clip(t, 0.0, 1)) * back
    ax = (h.chain["Pinky"][0] - h.chain["Index"][0]); u = ((Q - h.chain["Index"][0]) @ ax) / (ax @ ax); v = ((Q - w) @ h.along) / ((h.chain["Fingers"][0] - w) @ h.along)
    for pts, a in (([(1.10, 0.86), (0.78, 0.84), (0.45, 0.90), (0.18, 1.03)], 1.0), ([(-0.22, 0.80), (0.20, 0.76), (0.60, 0.65), (0.95, 0.48)], 0.9), ([(-0.22, 0.80), (0.10, 0.68), (0.32, 0.45), (0.36, 0.16)], 1.0)):   # corazón, cabeza y vida
        s = np.linspace(0, 1, 60); c = np.array(pts); s0 = np.linspace(0, 1, len(c)); co = [np.polyfit(s0, c[:, q], 3) for q in (0, 1)]; line_ = np.stack([np.polyval(co[0], s), np.polyval(co[1], s)], 1); p = np.stack([u + wob * 0.006, v + wob * 0.006], 1); scale = np.array([np.linalg.norm(ax), (h.chain["Fingers"][0] - w) @ h.along]); dist = np.min(np.linalg.norm((p[:, None] - line_[None]) * scale, axis=2), 1)
        g = np.exp(-(dist / 0.00055) ** 2) * a; H -= 0.00036 * g * palm; line += 0.50 * g * palm
    fore = smooth(L.get("cut", -1) + 0.004, L.get("cut", -1) + 0.050, (Q - w) @ unit(w - J["elbow"])) if "cut" in L else np.ones(n)    # junto al antebrazo, liso como él
    C = tone * (1 + 0.035 * fbm(Q, 55, 3) * fore + 0.030 * grain * fore)[:, None]; C = mix(C, C * [1.06, 0.98, 0.95], 0.55 * smooth(0.0, -0.6, UP) * fore); C = mix(C, C * [1.02, 0.76, 0.72], np.clip(red, 0, 1) * 0.42 * fore); C = mix(C, C * [0.66, 0.46, 0.42], np.clip(line, 0, 1) * 0.62 * fore); H += 0.00003 * grain; G = np.full(n, gloss) + 0.05 * smooth(0, -0.6, UP) * fore
    G[isnail] = 0.62; C[isnail] = (C * [1.10, 0.93, 0.92] + 0.02)[isnail]; H[isnail] = 0
    if L.get("nails"): C[isnail] = linear(np.array(L["nails"]) / 255); G[isnail] = 0.88
    if "glove" in L:
        g = np.ones(n); share = np.einsum('nk,nk->n', bar[got], np.stack([sum(h.W.get(f"SW_LeftThumb{j}", 0) for j in '123')] * 1, 1)[src[got]][..., 0]); way = h.back[None] * (1 - share)[:, None] + h.up['Thumb'][None] * share[:, None]; UB = np.where((f > 0), UP, (N * way).sum(1) / np.linalg.norm(way, axis=1))
        if L.get("short"): g = np.where(f >= 0, smooth(1.0, 0.985, T - 0.012 * wob - 0.30 * (f == 0)), 1.0)
        K = np.tile(cloth, (n, 1)); hem = np.zeros(n)
        if L.get("palm"): K = mix(K, cloth2, smooth(0.08, -0.12, UB) * smooth(-0.002, 0.006, (Q - w) @ h.along)); K = np.where((f >= 0)[:, None] & (T > 2.05)[:, None], K * 0.72, K)
        band = np.zeros(n)
        if L.get("band"): x = (Q - (w + (h.chain["Fingers"][0] - w) * 0.93)) @ h.along; band = smooth(0.0085, 0.0075, np.abs(x)) * smooth(0.10, 0.25, N @ h.back) * (f != 0); K = mix(K, rgb(98, 102, 106), band)
        fold = 1 - np.abs(noise(Q * [1, 1, 1], 75, 14)); dirt = smooth(0.1, 0.7, fbm(Q, 40, 33)); K = K * (1 + 0.10 * fbm(Q, 60, 7) + 0.05 * grain)[:, None]; K = mix(K, K * 0.72, 0.35 * dirt); K = mix(K, K * 0.60, np.clip(line, 0, 1) * 0.45)
        if L.get("short"): hem = np.where(f >= 0, bell(T - 0.30 * (f == 0), 0.955, 0.012), 0); K = mix(K, K * 0.55, hem)
        for k in ("Index", "Fingers", "Ring", "Pinky"):                               # costura a lo largo de cada dedo
            m = f == list(FINGERS).index(k); K[m] = mix(K[m], K[m] * 0.62, bell(UP[m], 0.02, 0.05) * 0.8)
        C = mix(C, K, g); G = G * (1 - g) + (0.22 + 0.05 * grain) * g; H = H * (1 - g) + g * (H * 1.5 + 0.00028 * fold * fold - 0.0003 * hem + 0.0006 * band)
    if before is not None: k, old, shine = before(np.einsum('nk,nkd->nd', bar[got], h.done[src[got]])); C = mix(C, old, k); G = G * (1 - k) + shine * k; H = H * (1 - k)
    A = lambda x: (lambda a: (a.__setitem__(got, x), a)[1])(np.zeros((S, S, x.shape[1]))); HH = spread(A(H[:, None]), got)[..., 0]; gy, gx = np.gradient(HH); sl = np.stack([-gx / mpp, -gy / mpp], -1).clip(-0.9, 0.9); nm = np.dstack([sl, np.ones((S, S))]); nm /= np.linalg.norm(nm, axis=2, keepdims=True); ao = 1 - 0.35 * np.clip(line, 0, 1); M = spread(A(np.stack([np.zeros(n), ao, np.zeros(n), G], 1)), got)
    return srgb(spread(A(np.clip(C, 0, 1)), got))[::-1], M[::-1], (nm * 0.5 + 0.5)[::-1]


def srgb(x): x = np.clip(x, 0, 1); return np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - 0.055)


def polish(h, P, tips):
    """Uña larga: una lámina que nace del lecho y asoma un poco por la punta. Devuelve vértices, caras, hueso y vértice de la piel del que sale."""
    me = h.o.data; tree = BVHTree.FromPolygons([Vector(p) for p in P], [list(p.vertices) for p in me.polygons]); V, F, B, UV = [], [], [], []; uv = me.uv_layers.active.data; nu, nv = 7, 8
    for f, faces in h.nail.items():
        c = tips[f]; d = unit(c[3] - c[2]); ids = sorted({v for i in faces for v in me.polygons[i].vertices}); q = P[ids]; n = np.sum([np.array(me.polygons[i].normal) * 0 + np.cross(P[me.polygons[i].vertices[1]] - P[me.polygons[i].vertices[0]], P[me.polygons[i].vertices[2]] - P[me.polygons[i].vertices[0]]) for i in faces], 0); d0 = np.linalg.svd(q - q.mean(0))[2][0]; d = unit(d0 * np.sign(d0 @ d)) if abs(d0 @ d) > 0.9 else d; up = unit(n - d * (n @ d)); s = np.cross(d, up); o = q.mean(0); x, y = (q - o) @ d, (q - o) @ s; a, b = x.min(), x.max(); mid = (y.min() + y.max()) / 2; half = np.ptp(y) / 2 * 1.02
        X = np.r_[np.linspace(a - 0.0002, b, nv - 2), b + 0.0016, b + 0.0032]; base = len(V); H = np.zeros((nv, nu)); wide = half * np.sqrt(np.clip(1 - np.clip((a + half * 0.75 - X) / (half * 0.78), 0, 1) ** 2, 0.10, 1)); wide[-2:] *= (0.93, 0.70)
        for k in range(nv - 2):
            for i in range(nu): at = o + d * X[k] + s * (mid + (i / 3 - 1) * wide[k]); hit = tree.ray_cast(Vector(at + up * 0.006), Vector(-up), 0.012)[0]; H[k, i] = (np.array(hit) - o) @ up if hit is not None else np.nan
        H[:-2] = np.where(np.isnan(H[:-2]), np.nanmin(H[:-2]), H[:-2]); top = np.median(H[1:-3, 2:5]); H[:-2] = np.clip(H[:-2], top - 0.0016, top + 0.0005); slope = np.clip((H[-3, 3] - H[-6, 3]) / (X[-3] - X[-6]), -0.30, 0.0); H[-2], H[-1] = H[-3] + slope * 0.0016, H[-3] + slope * 0.0032
        at = np.mean([uv[l].uv[:] for i in faces for l in me.polygons[i].loop_indices], 0)
        for k in range(nv):
            for i in range(nu): e = i / 3 - 1; V.append(o + d * X[k] + s * (mid + e * wide[k]) + up * (H[k, i] + 0.0003 + 0.00055 * (1 - e * e) * min(1, 0.3 + k / 4))); B.append(f"SW_Left{f}3"); UV.append(at)
        F += [(base + k * nu + i, base + k * nu + i + 1, base + (k + 1) * nu + i + 1, base + (k + 1) * nu + i) for k in range(nv - 1) for i in range(nu - 1)]
        p = [np.array(V[i]) for i in F[-1]]
        if np.cross(p[1] - p[0], p[2] - p[0]) @ up < 0: F[-(nv - 1) * (nu - 1):] = [t[::-1] for t in F[-(nv - 1) * (nu - 1):]]
    return np.array(V), F, B, np.array(UV)


def graft(arm, bodies, name, tex, here, png):
    L = LOOKS[name]; h = Hand(here, L["base"]); o0 = bodies[0]; bone = lambda n: np.array(arm.data.bones["SW_Left" + n].head_local); w, el = bone("Hand"), bone("LowerArm"); ax = unit(w - el); G = lambda n: n.startswith("SW_Left") and any(k in n for k in ("Index", "Fingers", "Thumb"))
    P0 = verts(o0); lab = pieces(o0); touch = part_weight(o0, G) > 0.5; old = np.isin(lab, np.unique(lab[touch])); s0 = (P0 - w) @ ax; low = L.get("cut", s0[old].min() + 0.001); me = o0.data
    # ---- color de lo que había ----
    slot = np.zeros(len(P0), int); at = np.zeros((len(P0), 2)); uv = me.uv_layers.active.data
    for p in me.polygons:
        for l, v in zip(p.loop_indices, p.vertices): slot[v] = p.material_index; at[v] = uv[l].uv[:]
    zone = me.materials[np.bincount(slot[old]).argmax()].name.split("_")[1]; tips = part_weight(o0, lambda n: G(n) and n[-1] == "3") > 0.8; N0 = normals(o0); along0 = unit(bone("Fingers1") - w); side0 = bone("Index1") - bone("Fingers1"); side0 = unit(side0 - along0 * (side0 @ along0)); back0 = np.cross(along0, side0); back0 = back0 if back0[0] > 0 else -back0
    def take(kind, m):
        im = bpy.data.images.load(f"{tex}/T_{name}_{zone}_{kind}.png", check_existing=False); im.colorspace_settings.name = "Non-Color"; W_, H_ = im.size; A = np.empty(W_ * H_ * 4, np.float32); im.pixels.foreach_get(A); A = A.reshape(H_, W_, 4); q = at[m]; r = np.median(A[(q[:, 1] * H_).astype(int).clip(0, H_ - 1), (q[:, 0] * W_).astype(int).clip(0, W_ - 1)], 0); bpy.data.images.remove(im); return r
    hand_ = old & (s0 > 0.03) & ~tips; skin = (old & (np.abs(s0 - low) < 0.03)) if "cut" in L else tips & old if L.get("short") else hand_; tone, gloss = linear(take("BaseColor", skin)[:3]), float(take("Mask", skin)[3]); cloth = linear(take("BaseColor", hand_ & (N0 @ back0 > 0.5))[:3]); cloth2 = linear(take("BaseColor", hand_ & (N0 @ back0 < -0.6))[:3]); print("mano", name, zone, "corte %.0f mm" % (low * 1000), "piel", srgb(tone).round(2), "brillo %.2f" % gloss, "guante", srgb(cloth).round(2), srgb(cloth2).round(2))
    # ---- postura: dedos algo más juntos, y a la medida del personaje ----
    P = h.P.copy(); J = h.J; wm = J["hand"]; N = normals(h.o); up = h.back
    if "glove" in L:
        g = np.ones(len(P)); t = np.zeros(len(P))
        for i, k in enumerate(FINGERS):
            m = h.finger == i; t[m] = h.fingers_t(k, P[m])[0]
        if L.get("short"): g = np.where(h.finger >= 0, smooth(1.0, 0.96, t - 0.30 * (h.finger == 0)), 1.0)
        else:                                                                         # bajo el cuero no se marcan las uñas
            E = np.array([e.vertices[:] for e in h.o.data.edges]); near = np.zeros(len(P)); near[[v for n in h.nail.values() for i in n for v in h.o.data.polygons[i].vertices]] = 1
            for _ in range(3): near = np.maximum(near, np.bincount(E.ravel(), near[E[:, ::-1].ravel()], len(P)) / np.maximum(np.bincount(E.ravel(), minlength=len(P)), 1))
            for _ in range(25): avg = np.stack([np.bincount(E.ravel(), P[E[:, ::-1].ravel(), q], len(P)) for q in range(3)], 1) / np.maximum(np.bincount(E.ravel(), minlength=len(P)), 1)[:, None]; P += (avg - P) * (0.5 * np.clip(near, 0, 1))[:, None]
        P += N * (L["glove"] * g)[:, None]
    Wt = h.W; chain = {k: [c.copy() for c in v] for k, v in h.chain.items()}; mid = chain["Fingers"][3] - chain["Fingers"][0]
    for k in ("Index", "Ring", "Pinky"):
        c = chain[k]; a = c[3] - c[0]; fa, fm = (unit(x - up * (x @ up)) for x in (a, mid)); ang = math.atan2(np.cross(fa, fm) @ up, fa @ fm); R = turn(up, ang * 0.55); tilt = math.asin(np.clip(unit(mid) @ up, -1, 1)) - math.asin(np.clip(unit(a) @ up, -1, 1)); R = turn(np.cross(unit(R @ a), up), tilt * 0.6) @ R; ww = sum(Wt[f"SW_Left{k}{j}"] for j in "123"); P += ((P - c[0]) @ R.T + c[0] - P) * ww[:, None]; chain[k] = [c[0] + R @ (x - c[0]) for x in c]
    scale = L["long"] / np.linalg.norm(chain["Fingers"][3] - wm); R = frame(along0, side0) @ frame(h.along, h.side).T; put = lambda X: w + (np.asarray(X) - wm) @ R.T * scale; fore = turn((1, 0, 0), 0); RA = between(R @ unit(wm - J["elbow"]), ax); P = put(P); P += ((P - w) @ RA.T + w - P) * Wt["SW_LeftLowerArm"][:, None]; chain = {k: [put(x) for x in v] for k, v in chain.items()}; set_verts(h.o, P)
    # ---- la muñeca toma la forma de la anterior ----
    P = verts(h.o); tree = BVHTree.FromPolygons([Vector(p) for p in P0], [list(p.vertices) for p in me.polygons if old[p.vertices[0]]]); s = (P - w) @ ax; k = 1 - smooth(low + 0.006, low + 0.052, s); idx = np.flatnonzero(old); from mathutils.kdtree import KDTree
    kd = KDTree(len(idx)); [kd.insert(P0[i], int(i)) for i in idx]; kd.balance(); NN = normals(h.o); W = {n: x.copy() for n, x in Wt.items()}; miss = 0
    for i in np.flatnonzero(k > 0):
        foot = w + ax * max(s[i], low + 0.0025); r = P[i] - (w + ax * s[i]); l = np.linalg.norm(r); q, n, _, dist = tree.ray_cast(Vector(foot), Vector(r / l), 0.08)
        if q is None: miss += 1
        else: P[i] += r / l * (dist - (0 if "cut" in L else 0.0032) - l) * k[i]             # bajo un puño, algo más fina: no lo atraviesa
        _, j, _ = kd.find(P[i]); NN[i] = unit(NN[i] * (1 - k[i]) + N0[j] * k[i]); own = {o0.vertex_groups[g.group].name: g.weight for g in me.vertices[j].groups}
        for n_ in {*W, *own}: W.setdefault(n_, np.zeros(len(P)))[i] = W.get(n_, np.zeros(1))[i if n_ in W else 0] * (1 - k[i]) + own.get(n_, 0) * k[i]
    def before(X):                                                                   # junto al antebrazo desnudo, el color exacto que tenía
        s = (X - w) @ ax; k = 1 - smooth(low + 0.004, low + 0.045, s); C, G = np.tile(tone, (len(X), 1)), np.full(len(X), gloss); ims = []
        for kind in ("BaseColor", "Mask"): im = bpy.data.images.load(f"{tex}/T_{name}_{zone}_{kind}.png", check_existing=False); im.colorspace_settings.name = "Non-Color"; q = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(q); ims.append(q.reshape(im.size[1], im.size[0], 4)); bpy.data.images.remove(im)
        me.calc_loop_triangles(); T = [t for t in me.loop_triangles if old[t.vertices[0]]]; tr = BVHTree.FromPolygons([Vector(p) for p in P0], [t.vertices[:] for t in T])
        for i in np.flatnonzero(k > 0):
            q, _, j, _ = tr.find_nearest(Vector(X[i])); a, b, c = (P0[v] for v in T[j].vertices); q = np.array(q); u, v_, r_ = b - a, c - a, q - a; uu, uv_, vv, ru, rv = u @ u, u @ v_, v_ @ v_, r_ @ u, r_ @ v_; den = uu * vv - uv_ * uv_ + 1e-18; y = np.clip((vv * ru - uv_ * rv) / den, 0, 1); z = np.clip((uu * rv - uv_ * ru) / den, 0, 1); t = sum(np.array(uv[l].uv[:]) * g for l, g in zip(T[j].loops, (1 - y - z, y, z)))
            px = [im[min(max(int(t[1] * im.shape[0]), 0), im.shape[0] - 1), min(max(int(t[0] * im.shape[1]), 0), im.shape[1] - 1)] for im in ims]; C[i] = linear(px[0][:3]); G[i] = px[1][3]
        return k, C, G
    h.done = P
    for kind, A in zip(("BaseColor", "Mask", "Normal"), paint_hand(h, L, tone, cloth, cloth2, gloss, before if "cut" in L else None)): png(f"{tex}/T_{name}_Manos_{kind}.png", A)
    set_verts(h.o, P); print("muñeca: sin tocar", miss, "de", int((k > 0).sum()))
    names = [n for n in W if W[n].max() > 1e-4]; h.o.vertex_groups.clear()
    for n in names:
        g = h.o.vertex_groups.new(name=n)
        for i in np.flatnonzero(W[n] > 1e-3): g.add([int(i)], float(W[n][i]), "REPLACE")
    # ---- huesos ----
    only(arm); bpy.ops.object.mode_set(mode="EDIT"); eb = arm.data.edit_bones
    for side, m in (("Left", 1), ("Right", -1)):
        for f in FINGERS:
            for j in "123":
                src = eb.get(f"SW_{side}{f}{j}")
                if src is None: ref = eb[f"SW_{side}Fingers{j}"]; src = eb.new(f"SW_{side}{f}{j}"); src.head, src.tail, src.roll, src.use_deform = ref.head, ref.tail, ref.roll, True; src.parent = eb[f"SW_{side}Hand"] if j == "1" else eb[f"SW_{side}{f}{int(j) - 1}"]; src.use_connect = False
        for f in FINGERS:
            for j in "123": eb[f"SW_{side}{f}{j}"].use_connect = False
        for f in FINGERS:
            for j in (1, 2, 3): e = eb[f"SW_{side}{f}{j}"]; z = e.z_axis.copy(); e.head = Vector(chain[f][j - 1] * [m, 1, 1]); e.tail = Vector(chain[f][j] * [m, 1, 1]); e.align_roll(z)
    bpy.ops.object.mode_set(mode="OBJECT")
    # ---- unir a cada nivel de detalle ----
    face = me.materials[next(i for i, x in enumerate(me.materials) if x.name.endswith("_Cabeza"))]; mat = face.copy(); mat.name = f"{name}_Manos"
    for n in mat.node_tree.nodes:
        if n.type == "TEX_IMAGE" and n.image: kind = os.path.splitext(n.image.name)[0].split("_")[-1]; im = bpy.data.images.load(f"{tex}/T_{name}_Manos_{kind}.png", check_existing=True); im.colorspace_settings.name = "sRGB" if kind == "BaseColor" else "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"; n.image = im
    extra = polish(h, P, chain) if L.get("nails") else None
    for level, o in enumerate(bodies[:2]):
        hands = []
        for m in (1, -1):
            q = h.o.copy(); q.data = h.o.data.copy(); bpy.context.scene.collection.objects.link(q); d = q.data; d.materials.clear(); d.materials.append(mat)
            for p in d.polygons: p.use_smooth = True; p.material_index = 0
            d.attributes.new("nn", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", NN.astype(np.float32).ravel()); bm = bmesh.new(); bm.from_mesh(d); lip = 0.003 if "cut" in L else 0.0
            for at_ in ((low, low - lip) if lip else (low,)): bmesh.ops.bisect_plane(bm, geom=[*bm.verts, *bm.edges, *bm.faces], plane_co=Vector(w + ax * at_), plane_no=Vector(ax), clear_inner=at_ < low or not lip)
            for v in bm.verts:                                                       # el labio que queda bajo la piel del antebrazo
                x = np.array(v.co) - w; e = x @ ax
                if lip and e < low - 1e-5: x -= unit(x - ax * e) * 0.0006; v.co = Vector(w + x)
            bm.to_mesh(d); bm.free()
            if level: decimate(q, 900)
            d = q.data; a = np.empty(len(d.vertices) * 3, np.float32); d.attributes["nn"].data.foreach_get("vector", a); a = a.reshape(-1, 3).astype(float); a /= np.linalg.norm(a, axis=1, keepdims=True); vi = np.empty(len(d.loops), np.int32); d.loops.foreach_get("vertex_index", vi); d.attributes.remove(d.attributes["nn"]); d.normals_split_custom_set(a[vi].tolist())
            if extra and not level:
                V, F, B, UV = extra; e = bpy.data.meshes.new("u"); e.from_pydata([tuple(v) for v in V], [], F); e.materials.append(mat); u = bpy.data.objects.new("u", e); bpy.context.scene.collection.objects.link(u); lay = e.uv_layers.new(name=d.uv_layers.active.name)
                for l, x in zip(e.loops, lay.data): x.uv = UV[l.vertex_index]
                for i, b in enumerate(B): (u.vertex_groups.get(b) or u.vertex_groups.new(name=b)).add([i], 1, "REPLACE")
                shade(u); nn = np.r_[loop_normals(d), loop_normals(e)]; only(q, u); bpy.ops.object.join(); d = q.data; d.normals_split_custom_set(nn.tolist())
            if m < 0:
                nn = loop_normals(d); X = verts(q) * [-1, 1, 1]; set_verts(q, X); starts = [(p.loop_start, p.loop_total) for p in d.polygons]; d.flip_normals(); out = np.empty_like(nn)
                key = {}
                for a, c in starts:
                    r = nn[a:a + c]; out[a:a + c] = np.r_[r[:1], r[1:][::-1]]
                d.normals_split_custom_set((out * [-1, 1, 1]).tolist())
                for g in q.vertex_groups: g.name = g.name.replace("Left", "#")
                for g in q.vertex_groups: g.name = g.name.replace("#", "Right")
            hands.append(q)
        X = verts(o); lb = pieces(o); gone = np.zeros(len(X), bool)
        for sd, m in (("Left", 1), ("Right", -1)):
            H = lambda n: n.startswith("SW_" + sd) and any(k in n for k in ("Index", "Fingers", "Thumb")); own = np.isin(lb, np.unique(lb[part_weight(o, H) > 0.5])); gone |= own
        o.data.attributes.new("nn", "FLOAT_VECTOR", "CORNER").data.foreach_set("vector", loop_normals(o.data).astype(np.float32).ravel()); bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
        if "cut" in L:
            for m in (1, -1):
                mir = np.array([m, 1, 1]); c, n = w * mir + ax * mir * low, ax * mir; fs = [f for f in bm.faces if all(v.index >= 0 and v.index < len(gone) and gone[v.index] for v in f.verts) and f.calc_center_median().x * m > 0]; r = bmesh.ops.bisect_plane(bm, geom=list({*fs, *(e for f in fs for e in f.edges), *(v for f in fs for v in f.verts)}), plane_co=Vector(c), plane_no=Vector(n)); bm.verts.ensure_lookup_table(); island = {v for f in fs if f.is_valid for v in f.verts}
                todo = [v for v in bm.verts if v.co.x * m > 0 and (np.array(v.co) - c) @ n > 1e-5 and np.linalg.norm(np.array(v.co) - w * mir) < 0.25 and (v.index < 0 or v.index >= len(gone) or gone[v.index])]; bmesh.ops.delete(bm, geom=todo, context="VERTS"); bm.verts.index_update(); nt = bvh(hands[0 if m > 0 else 1])
                for v in bm.verts:
                    if v.co.x * m > 0 and abs((np.array(v.co) - c) @ n) < 2e-5 and np.linalg.norm(np.array(v.co) - c) < 0.05: v.co = nt.find_nearest(v.co)[0]
                gone = np.ones(len(bm.verts), bool)
        else: bmesh.ops.delete(bm, geom=[v for v in bm.verts if gone[v.index]], context="VERTS")
        bm.to_mesh(o.data); bm.free(); a = np.empty(len(o.data.loops) * 3, np.float32); o.data.attributes["nn"].data.foreach_get("vector", a); a = a.reshape(-1, 3).astype(float); a /= np.maximum(np.linalg.norm(a, axis=1, keepdims=True), 1e-9); o.data.attributes.remove(o.data.attributes["nn"]); Nn = np.r_[a, *(loop_normals(q.data) for q in hands)]; only(o, *hands); bpy.ops.object.join(); o.data.normals_split_custom_set(Nn.tolist()); print("manos", o.name, tris(o))
    bpy.data.objects.remove(h.o)
