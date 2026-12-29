"""Lo propio de la Médica (2026-12-28): cada prenda y cada objeto vuelve a descansar sobre la ropa después de darle volumen al cuerpo.

Lo llama acabado.py entre el volumen y la melena. `volume` movía los puntos uno a uno: el cinturón se hundía en la cadera, la bandolera se
abría como una vela, la piel del brazo asomaba por la manga y el fonendo quedaba cortado. Aquí no se dibuja nada nuevo salvo el tubo del
fonendo: se recoloca lo que hay, con su textura, en los tres niveles de detalle.
"""
from lib import *

S = 0.955                                                                           # escala final de la Médica (HEIGHT)
# grados desde delante, bajada (m) y tamaño. Medido con todos los movimientos: a los lados, la mano atravesaba el botiquín en cada paso.
KIT, POUCH = (180.0, -0.015, 0.80), (-20.0, -0.006, 0.84)
SIDES = (10, 6, 4)


def islands(me):
    n = len(me.vertices); E = np.empty(len(me.edges) * 2, np.int64); me.edges.foreach_get("vertices", E); E = E.reshape(-1, 2); lab = np.arange(n)
    while True:
        m = np.minimum(lab[E[:, 0]], lab[E[:, 1]]); new = lab.copy(); np.minimum.at(new, E[:, 0], m); np.minimum.at(new, E[:, 1], m); new = new[new]
        if (new == lab).all(): break
        lab = new
    order = np.argsort(lab, kind="stable"); return np.split(order, np.nonzero(np.diff(lab[order]))[0] + 1)


def corner_normals(me): N = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get("vector", N); return N.reshape(-1, 3)


def pieces(me, P):
    """Las piezas del uniforme por su sitio y su tamaño antes del volumen: son las mismas en los tres niveles."""
    mat = np.zeros(len(P), int)
    for p in me.polygons: mat[list(p.vertices)] = p.material_index
    R = {}
    for I in islands(me):
        q = P[I]; lo, hi = q.min(0), q.max(0); size = hi - lo; c = (lo + hi) / 2; z = me.materials[mat[I[0]]].name
        if z.endswith("_Pelo"): continue
        if z.endswith("_Cabeza"):
            if size[2] > 0.25 and abs(c[0]) < 0.03: R["cabeza"] = I
            if size[0] > 0.25 and lo[2] < 1.0: R["piel" + "DI"[int(c[0] > 0)]] = I
            continue
        if size[2] > 1.0: n = "traje"
        elif size[0] > 0.35 and lo[2] < 0.85: n = "casaca"
        elif size[0] > 0.30 and size[2] < 0.05: n = "cinturon"
        elif size[2] > 0.45: n = "correa"
        elif size[2] > 0.25 and lo[2] > 1.05: n = "tubo"
        elif 0.75 < lo[2] < 0.91 and c[0] > 0.14: n = "botiquin" if size[2] > 0.08 else "botiquinTapa"
        elif 0.80 < lo[2] < 0.91 and c[0] < -0.13: n = "estuche" if lo[2] < 0.85 else ("estucheTapa" if size[0] > 0.03 else "estucheBroche")
        elif 0.92 < lo[2] < 0.95 and size[0] < 0.06: n = "hebilla"
        elif 1.09 < lo[2] < 1.13 and size[0] < 0.06: n = "campana"
        elif 1.15 < lo[2] < 1.20 and size[0] < 0.07 and abs(c[0]) < 0.15: n = "tarjeta"
        else: continue
        assert n not in R, n; R[n] = I
    need = {"traje", "casaca", "cinturon", "hebilla", "correa", "tubo", "campana", "tarjeta", "botiquin", "botiquinTapa", "estuche", "estucheTapa", "estucheBroche", "pielI", "pielD", "cabeza"}
    assert need == set(R), need ^ set(R); return R


def surface(me, P, use):
    F = [tuple(p.vertices) for p in me.polygons if all(use[v] for v in p.vertices)]; return BVHTree.FromPolygons(P.tolist(), F)


def ring(way, turns):
    for _ in range(turns): way = (np.roll(way, 1, 0) + 2 * way + np.roll(way, -1, 0)) / 4
    return way


def around(a, A, X): return np.stack([np.interp(a, np.r_[A - 2 * math.pi, A, A + 2 * math.pi], np.tile(X[:, k], 3)) for k in range(X.shape[1])], 1)


def outline(tree, c, u, v, A, reach=0.36, spread=(0,), ax=None):
    """Radio de la ropa en cada dirección del plano (u, v), el mayor en el ancho de la cinta."""
    R = np.zeros(len(A))
    for i, a in enumerate(A):
        d = Vector(u * math.cos(a) + v * math.sin(a))
        for e in spread:
            o = Vector(c + (ax * e if ax is not None else 0)); h = tree.ray_cast(o + d * reach, -d, reach)[0]
            if h is not None: R[i] = max(R[i], (h - o).dot(d))
    bad = R == 0; R[bad] = np.interp(np.nonzero(bad)[0], np.nonzero(~bad)[0], R[~bad]) if bad.any() else 0; return R


def envelope(a, r, A, k=0.16):
    """El borde exterior de la propia cinta antes de moverla."""
    d = np.abs((a[None] - A[:, None] + math.pi) % (2 * math.pi) - math.pi); near = d < k; return np.array([r[n].max() if n.any() else r[np.argsort(q)[:4]].max() for n, q in zip(near, d)])


def rigid_fit(P, I, at, forward, old_at, old_forward):
    """Gira y traslada sin deformar: old_forward pasa a mirar hacia forward."""
    f0, f1 = (np.array(Vector(v).normalized()) for v in (old_forward, forward)); z = np.array([0, 0, 1.0])
    def base(f): x = np.cross(z, f); x /= np.linalg.norm(x); return np.stack([x, f, np.cross(f, x) * -1 if np.cross(f, x) @ z < 0 else np.cross(f, x)], 1)
    M = base(f1) @ base(f0).T; return (P[I] - old_at) @ M.T + at, M


def soft_weights(o, src, tgt, P, Q, k=6):
    """Pesos de la ropa que queda debajo, mezclando los puntos más cercanos."""
    names = [g.name for g in o.vertex_groups]; W = np.zeros((len(src), len(names))); at = {v: i for i, v in enumerate(src)}
    for v in src:
        for g in o.data.vertices[int(v)].groups: W[at[v], g.group] = g.weight
    d = np.linalg.norm(Q[:, None] - P[src][None], axis=2); j = np.argsort(d, 1)[:, :k]; w = 1 / (np.take_along_axis(d, j, 1) + 0.004) ** 2; R = (W[j] * w[..., None]).sum(1); R[:, [i for i, n in enumerate(names) if "Arm" in n or "Hand" in n]] = 0; return R / R.sum(1, keepdims=True), names


def put_weights(o, I, W, names):
    for g in o.vertex_groups: g.remove([int(i) for i in I])
    for r, i in enumerate(I):
        for k in np.nonzero(W[r] > 0.01)[0]: o.vertex_groups[names[k]].add([int(i)], float(W[r, k]), "REPLACE")


def smooth_normals(me, P, moved):
    """Normales nuevas solo de las piezas flexibles que se han movido."""
    A = np.zeros((len(P), 3))
    for p in me.polygons:
        v = list(p.vertices)
        if moved[v[0]]:
            q = P[v]; n = sum(np.cross(q[i] - q[0], q[i + 1] - q[0]) for i in range(1, len(q) - 1)); A[v] += n
    return A / (np.linalg.norm(A, axis=1, keepdims=True) + 1e-12)


def tube_mesh(way, r, sides):
    C = np.array(way, float); T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-12; n = np.array([0, -1.0, 0.2]); G, N = [], []; r = np.broadcast_to(r, len(C)); a = np.linspace(0, 2 * math.pi, sides, endpoint=False)
    for c, t, k in zip(C, T, r):
        n = n - t * (n @ t); n /= np.linalg.norm(n); d = np.cos(a)[:, None] * n + np.sin(a)[:, None] * np.cross(t, n); G.append(c + d * k); N.append(d)
    m = len(C); F = [(i * sides + j, i * sides + (j + 1) % sides, (i + 1) * sides + (j + 1) % sides, (i + 1) * sides + j) for i in range(m - 1) for j in range(sides)]
    return np.vstack(G), np.vstack(N), F + [tuple(range(sides))[::-1], tuple((m - 1) * sides + j for j in range(sides))]


def path(way, m):
    w = np.vstack([2 * way[0] - way[1], way, 2 * way[-1] - way[-2]]); C = []
    for k in range(1, len(w) - 2):
        t = np.linspace(0, 1, 12, endpoint=False)[:, None]; a, b, c, d = w[k - 1:k + 3]; C.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    C = np.vstack([*C, w[-2][None]]); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]; return np.stack([np.interp(np.linspace(0, L[-1], m), L, C[:, e]) for e in range(3)], 1)


def dress(o, P0, level):
    """P0: los puntos antes del volumen. Deja la malla colocada."""
    me = o.data; P = verts(o); R = pieces(me, P0); N = corner_normals(me).copy(); vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", vi); n = len(P); flag = lambda *k: np.isin(np.arange(n), np.concatenate([R[x] for x in k])); soft = np.zeros(n, bool); turned = {}
    limb = np.zeros(n)
    names = {g.index: g.name for g in o.vertex_groups}
    for v in me.vertices: limb[v.index] = sum(g.weight for g in v.groups if any(k in names[g.group] for k in ("Arm", "Hand", "Index", "Thumb", "Fingers")))
    Z = np.array([0, 0, 1.0]); C = np.array([0, -0.012 * S, 0]); X_, Y_ = np.array([1.0, 0, 0]), np.array([0, 1.0, 0])

    # ---- casaca: el borde de arriba queda entero por fuera, y el traje se mete debajo ----
    I = R["casaca"]; suit = R["traje"]; ts = surface(me, P, flag("traje") & (limb < 0.4)); top = P0[I][:, 2].max()
    for i in I:
        k = float(smooth(top - 0.050, top - 0.006, P0[i, 2]))
        if k <= 0: continue
        d = np.array([P[i, 0], P[i, 1] + 0.005, 0]); r = np.linalg.norm(d); d /= r; h = ts.ray_cast(Vector((0, -0.005, P[i, 2])) + Vector(d) * 0.3, Vector(-d), 0.3)[0]
        if h is not None: want = (Vector((h.x, h.y + 0.005, 0))).length + 0.0030; P[i, :2] += d[:2] * max(0, want - r) * k
    soft[I] = True; tc = surface(me, P, flag("casaca")); hem = P0[I][:, 2].min(); tucked = 0
    for i in suit:
        if limb[i] > 0.1 or not hem + 0.004 < P[i, 2] < top - 0.004: continue
        d = np.array([P[i, 0], P[i, 1] + 0.005, 0]); r = np.linalg.norm(d)
        if r < 0.03: continue
        d /= r; h = tc.ray_cast(Vector((0, -0.005, P[i, 2])) + Vector(d) * 0.3, Vector(-d), 0.3)[0]
        if h is not None: want = Vector((h.x, h.y + 0.005, 0)).length - 0.011; P[i, :2] -= d[:2] * max(0, r - want); tucked += r > want

    # ---- cinturón: el mismo grueso, sobre el contorno nuevo de la cadera ----
    A = np.linspace(-math.pi, math.pi, 144, endpoint=False); I = np.concatenate([R["cinturon"], R["hebilla"]]); B = R["cinturon"]; ang = lambda q: np.arctan2(q[:, 0] - C[0], -(q[:, 1] - C[1])); rad = lambda q: np.hypot(q[:, 0] - C[0], q[:, 1] - C[1]); zc = P0[B][:, 2].mean()
    own = around(ang(P0[I]), A, envelope(ang(P0[B]), rad(P0[B]), A)[:, None])[:, 0]; tb = surface(me, P, flag("casaca", "traje") & (limb < 0.1)); E = outline(tb, C + Z * zc, -Y_, X_, A, spread=(-0.015, -0.0075, 0, 0.0075, 0.015), ax=Z); E = np.maximum(E, ring(E, 10)); E = np.maximum(ring(E, 6), E) + 0.0050
    r = around(ang(P0[I]), A, E[:, None])[:, 0] + (rad(P0[I]) - own); a = ang(P0[I]); P[I] = np.stack([C[0] + np.sin(a) * r, C[1] - np.cos(a) * r, P0[I][:, 2]], 1); soft[I] = True

    # ---- bandolera: tumbada sobre la ropa, no de canto ----
    I = R["correa"]; c = np.array([0.045, -0.010, 1.185]) * S; ax = np.array([0.50, 0, 0.27]); ax /= np.linalg.norm(ax); u = np.array([0, -1.0, 0]); v = np.cross(ax, u); q0 = P0[I] - c; a = np.arctan2(q0 @ v, q0 @ u); w = q0 @ ax; r = np.hypot(q0 @ u, q0 @ v); h = r - around(a, A, envelope(a, r, A, 0.12)[:, None])[:, 0]; h = np.clip(h, -0.0085, 0)
    tq = surface(me, P, (flag("casaca", "traje", "cinturon", "hebilla")) & (limb < 0.45)); E = outline(tq, c, u, v, A, 0.42, (-0.010, 0, 0.010), ax)
    H_ = np.stack([np.cos(A) * E, np.sin(A) * E], 1); hull = np.zeros(len(A))
    for i, b in enumerate(A):                                                       # tensa: salva a medias los huecos, como una correa de verdad
        d = np.array([math.cos(b), math.sin(b)]); best = E[i]
        for s1 in range(1, 40):
            p, q = H_[(i - s1) % len(A)], H_[(i + 1) % len(A)]
            for s2 in range(1, 40, 3):
                q = H_[(i + s2) % len(A)]; e = q - p; k = d[0] * e[1] - d[1] * e[0]
                if abs(k) > 1e-9: best = max(best, (p[0] * e[1] - p[1] * e[0]) / k) if 0 < (p[0] * e[1] - p[1] * e[0]) / k < 0.4 else best
        hull[i] = best
    E = ring(E + 0.35 * (hull - E), 4); W = c + np.cos(A)[:, None] * E[:, None] * u + np.sin(A)[:, None] * E[:, None] * v
    # por la cadera baja hasta el botiquín y de él sube al hombro: la cinta lo sujeta de verdad
    deg = np.degrees(A); i0, i1 = np.argmin(np.abs(deg - 40)), np.argmin(np.abs(deg + 104)); way = [W[i0 - 6], W[i0]]; e0 = W[i0]; f_ = math.degrees(math.atan2(e0[0] - C[0], -(e0[1] - C[1])))
    for f, z in ((68, 0.915), (92, 0.893), (125, 0.880), (155, 0.878), (178, 0.902), (189, 0.960), (196, 1.060), (203, 1.160), (212, 1.250), (226, 1.330)):
        d = np.array([math.sin(math.radians(f)), -math.cos(math.radians(f)), 0]); g = tq.ray_cast(Vector(C + Z * z + d * 0.36), Vector(-d), 0.36)[0]; way.append(np.array(g))
    way = path(np.array(way + [W[i1], W[(i1 + 6) % len(A)]]), 200); a_, b_ = (np.argmin(np.linalg.norm(way - W[x], axis=1)) for x in (i0, i1)); way = way[a_:b_ + 1]; span = np.r_[i0:len(A), 0:i1 + 1]; W[span] = np.stack([np.interp(np.linspace(0, 1, len(span)), np.linspace(0, 1, len(way)), way[:, e]) for e in range(3)], 1)
    for _ in range(14): W[span] = (W[span - 1] + 2 * W[span] + W[(span + 1) % len(A)]) / 4
    NN = np.zeros_like(W)
    for i in range(len(A)): p, nn, _, _ = tq.find_nearest(Vector(W[i])); d = W[i] - C; d[2] = 0; d /= np.linalg.norm(d); nn = np.array(nn); NN[i] = nn if nn @ d > 0.1 or W[i][2] > 1.34 else d
    NN = ring(NN, 14); T = np.roll(W, -1, 0) - np.roll(W, 1, 0); T /= np.linalg.norm(T, axis=1, keepdims=True); NN -= T * (NN * T).sum(1, keepdims=True); NN /= np.linalg.norm(NN, axis=1, keepdims=True); BB = np.cross(T, NN); BB *= np.sign((BB[np.abs(deg) < 60] @ ax).sum())
    half = 0.015 * S; lift = np.zeros(len(A))
    for i in range(len(A)):
        for e in (-1, -0.5, 0, 0.5, 1):
            p = W[i] + BB[i] * half * e; k = tq.ray_cast(Vector(p + NN[i] * 0.06), Vector(-NN[i]), 0.09)[0]
            if k is not None: lift[i] = max(lift[i], (np.array(k) - p) @ NN[i])
    lift = np.maximum(ring(np.maximum(lift, np.maximum(np.roll(lift, 1), np.roll(lift, -1))), 3), lift) + 0.0052; lift = np.maximum.reduce([np.roll(lift, k) for k in (-2, 0, 2)]) + np.where((deg > 55) | (deg < -165), 0.0034, 0.0004); W = W + NN * lift[:, None]
    P[I] = around(a, A, W) + around(a, A, BB) * w[:, None] + around(a, A, NN) * h[:, None]
    own = np.zeros(len(P), bool); own[I] = True; quads = [list(p.vertices) for p in me.polygons if own[p.vertices[0]]]                 # en el hombro la cinta tiene pocos cortes: se levanta donde la cara, no solo el vértice, tocaría la tela
    for _ in range(8):
        push = np.zeros((len(P), 3)); much = np.zeros(len(P))
        for q in quads:
            for wt in (np.ones(len(q)) / len(q), *[np.eye(len(q))[k] * 0.5 + np.roll(np.eye(len(q))[k], 1) * 0.5 for k in range(len(q))]):
                p = wt @ P[q]
                if p[2] < 1.20: continue
                hit, nn, _, _ = tq.find_nearest(Vector(p)); nn = np.array(nn); out = p - np.array([0, 0.0, 1.20]); nn = nn if nn @ out > 0 else -nn; d = 0.0022 - (p - np.array(hit)) @ nn
                if d > 0:
                    for v in q:
                        if d > much[v]: much[v] = d; push[v] = nn * d
        if much.max() < 0.0003: break
        P[I] += push[I]
    print("CORREA hombro", o.name, "queda %.1f mm" % (1000 * much.max())); soft[I] = True; src = np.array([i for i in np.concatenate([suit, R["casaca"]]) if limb[i] < 0.3]); Wt, gn = soft_weights(o, src, I, P, P[I]); put_weights(o, I, Wt, gn)

    # ---- botiquín y estuche: rígidos, en el lado de la cadera, sin tocar la mano ----
    th = surface(me, P, flag("casaca", "traje", "cinturon") & (limb < 0.1))
    for group, (to, dz, big) in ((("botiquin", "botiquinTapa"), KIT), (("estuche", "estucheTapa", "estucheBroche"), POUCH)):
        J = np.concatenate([R[k] for k in group]); q = P0[J]; mid = (q.min(0) + q.max(0)) / 2; box_ = P0[R[group[0]]]; face = box_ - box_.mean(0); w = np.linalg.svd(face[:, :2] - face[:, :2].mean(0), full_matrices=False)[2][1]; f0 = np.array([w[0], w[1], 0]); f0 *= np.sign(f0 @ (mid - C)); t = math.radians(to); f1 = np.array([math.sin(t), -math.cos(t), 0])
        Q, M = rigid_fit(P0, J, C + f1 * 0.35 + Z * (mid[2] + dz), f1, mid, f0); Q = (Q - Q.mean(0)) * big + Q.mean(0); push = -1.0
        for p in np.vstack([Q, *[Q * (1 - e) + Q[::-1] * e for e in (0.25, 0.5)]]):   # también entre las esquinas
            h = th.ray_cast(Vector(p), Vector(-f1), 0.6)[0]
            if h is not None: push = max(push, -(np.array(p) - np.array(h)) @ f1)
        P[J] = Q + f1 * (push + (0.0065 if group[0] == "botiquin" else 0.0020)); turned[to] = (J, M)

    # ---- la piel del brazo, por dentro de la manga ----
    tm = surface(me, P, flag("traje") & (limb > 0.3)); arm = next(x for x in bpy.data.objects if x.type == "ARMATURE"); inside = 0
    for side, s in (("Left", "I"), ("Right", "D")):
        a0, a1 = (np.array(arm.data.bones[f"SW_{side}{b}"].head_local) for b in ("UpperArm", "LowerArm")); d = (a1 - a0) / np.linalg.norm(a1 - a0); rim = max((P[i] - a0) @ d for i in suit if limb[i] > 0.9 and (P[i, 0] > 0) == (side == "Left"))
        for i in R["piel" + s]:
            t = (P[i] - a0) @ d
            if t > rim + 0.002: continue
            foot = a0 + d * t; e = P[i] - foot; r = np.linalg.norm(e); e /= r; k = tm.ray_cast(Vector(foot + e * 0.12), Vector(-e), 0.12)[0]
            if k is not None: want = max(0.012, (np.array(k) - foot) @ e - 0.0065); inside += r > want; P[i] = foot + e * min(r, want)
    # ---- tarjeta y campana, rígidas sobre el pecho; el tubo, nuevo y entero ----
    tp = surface(me, P, flag("traje", "casaca", "correa") & (limb < 0.3)); front = lambda x, z: next((h for h in [tp.ray_cast(Vector((x, -0.5, z)), Vector((0, 1, 0)), 0.6)] if h[0] is not None), None)
    def rest(names_, x, z, gap):                                                    # la tarjeta, colgada del cinturón: en el pecho la tapaba el pelo y quedaba al aire
        J = np.concatenate([R[k] for k in names_]); q = P0[J]; mid = q.mean(0); hs = [h for e in (-0.015, 0, 0.015) for f in (-0.02, 0, 0.02) if (h := front(x + e, z + f))]; nn = np.mean([h[1] for h in hs], 0); nn = np.array([nn[0], nn[1], 0.0]); nn /= np.linalg.norm(nn); w = np.linalg.svd(q - mid, full_matrices=False)[2][2]; f0 = w if names_[0] == "tarjeta" else np.array([w[0], w[1], 0]) if abs(w[2]) < 0.7 else np.array([0, -1.0, 0]); f0 = f0 * -np.sign(f0[1])
        Q, M = rigid_fit(P0, J, np.array(front(x, z)[0]) + nn * 0.06, nn, mid, f0); push = 1.0
        for p in Q:
            h = tp.ray_cast(Vector(p), Vector(-nn), 0.6)[0]
            if h is not None: push = min(push, (np.array(p) - np.array(h[:])) @ nn)
        P[J] = Q - nn * (push - gap); turned[names_[0]] = (J, M); Wt, gn = soft_weights(o, src, J, P, P[J].mean(0)[None]); put_weights(o, J, np.repeat(Wt, len(J), 0), gn); return P[J].mean(0)
    rest(("tarjeta",), -0.112, 0.896, 0.0015); bell = rest(("campana",), -0.050, 1.115, 0.0010)
    tag = me.attributes.get("pieza") or me.attributes.new("pieza", "INT", "POINT"); T_ = np.zeros(n, np.int32)
    for k, x in enumerate(("traje", "casaca", "cinturon", "correa"), 1): T_[R[x]] = k
    tag.data.foreach_set("value", T_); set_verts(o, P); moved = smooth_normals(me, P, soft); K = np.zeros(n, int); N2 = np.where(soft[vi][:, None], moved[vi], N)
    for J, M in turned.values(): k = np.isin(vi, J); N2[k] = N[k] @ M.T
    N2 = N2 / (np.linalg.norm(N2, axis=1, keepdims=True) + 1e-12)

    rr = 0.0040; tf = surface(me, P, flag("traje", "correa", "cabeza") & (limb < 0.45)); hn = tf.find_nearest
    def lay(way, m, pin=False):
        W = path(np.array(way), m)
        for _ in range(6):
            for i, p in enumerate(W):
                h, nn, _, dist = hn(Vector(p))
                if h is None: continue
                gap = (Vector(p) - h).dot(nn)
                if gap < rr + 0.0012 or (p[1] < -0.05 and p[2] < 1.36) or (p[1] > 0.0 and dist < 0.045): W[i] = np.array(h + nn * (rr + 0.0012))
            W[1:-1] = (W[:-2] + 2 * W[1:-1] + W[2:]) / 4
        return W
    fr = lambda x, z: np.array(front(x, z)[0]) + [0, -0.006, 0]; neck = [np.array([0.068 * math.sin(a), 0.000 - 0.070 * math.cos(a), 1.480 - 0.026 * math.cos(a)]) * S for a in np.linspace(math.radians(66), math.radians(294), 11)]; m = (64, 34, 16)[level]
    main = lay([fr(0.050, 1.232), fr(0.060, 1.27), fr(0.072, 1.315), fr(0.080, 1.352)] + neck + [fr(-0.080, 1.352), fr(-0.072, 1.31), fr(-0.060, 1.26), fr(-0.052, 1.19), fr(-0.050, 1.142)], m); main = np.vstack([main, (main[-1] + bell) / 2, bell + [0, -0.001, 0]]); fork = main[0]; parts = [(main, rr, "tela")]
    for s in (-1, 1):                                                               # las dos olivas: antes el tubo acababa en el aire
        ear = lay([fork, fr(0.050 + s * 0.007, 1.212), fr(0.050 + s * 0.015, 1.180), fr(0.050 + s * 0.013, 1.150)], (14, 8, 5)[level]); parts.append((ear, 0.0022, "tela")); d = ear[-1] - ear[-2]; d /= np.linalg.norm(d); parts.append((np.array([ear[-1] + d * k for k in (-0.001, 0.001, 0.006, 0.010, 0.012)]), np.array([0.0024, 0.0042, 0.0046, 0.0032, 0.0008]), "tela"))
    L = np.array([p.loop_start for p in me.polygons]); UV = np.empty(len(vi) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", UV); UV = UV.reshape(-1, 2); kill = np.isin(np.arange(n), R["tubo"]); T0 = P0[R["tubo"]]; best = R["tubo"][np.argmin(np.abs(T0[:, 2] - 1.36))]; spot = UV[vi == best].mean(0)
    VV, NV, FF, k = [], [], [], 0
    for way, r, _ in parts: a, b, f = tube_mesh(way, r, SIDES[level]); VV.append(a); NV.append(b); FF += [tuple(x + k for x in q) for q in f]; k += len(a)
    VV, NV = np.vstack(VV), np.vstack(NV); Wt, gn = soft_weights(o, src, None, P, VV, 8); keep = N2[~kill[vi]]; bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.nonzero(kill)[0]], context="VERTS"); bm.to_mesh(me); bm.free(); assert len(keep) == len(me.loops)
    mm = bpy.data.meshes.new("fonendo"); mm.from_pydata(VV.tolist(), [], FF); vj = np.empty(len(mm.loops), np.int32); mm.loops.foreach_get("vertex_index", vj); mm.uv_layers.new(name=me.uv_layers[0].name).data.foreach_set("uv", np.tile(spot, len(vj)).astype(np.float32)); mm.materials.append(next(x for x in me.materials if x.name.endswith("_Ropa"))); q = bpy.data.objects.new("fonendo", mm); bpy.context.scene.collection.objects.link(q); shade(q); used = Wt.sum(0) > 0; set_weights(q, Wt[:, used], [g for g, x in zip(gn, used) if x])
    only(o, q); bpy.ops.object.join(); o.data.normals_split_custom_set(np.concatenate([keep, NV[vj]]).tolist()); T_ = look_up(o.data); T_[-len(VV):] = 5; o.data.attributes["pieza"].data.foreach_set("value", T_); print("MEDICA", o.name, tris(o), "traje metido", int(tucked), "piel metida", int(inside))


def bust(o, amount=0.069):
    """Pecho con forma: pared del torso, una curva redonda a cada lado y la tela tensa entre las dos. Devuelve cuánto se mueve cada punto (x, z).
    El modelo de base lo traía en rampa y acabado en pico; sumarle volumen encima lo afilaba más."""
    me = o.data; P = verts(o); I = pieces(me, P)["traje"]; k = np.zeros(len(P), bool); k[I] = True; t = surface(me, P, k & (limbs(o, ("Arm",)) < 0.4)); X, Z = np.linspace(-0.16, 0.16, 65), np.linspace(1.08, 1.40, 69); H = np.full((65, 69), np.nan)
    for i, x in enumerate(X):
        for j, z in enumerate(Z): h = t.ray_cast(Vector((x, -0.5, z)), Vector((0, 1, 0)), 0.52)[0]; H[i, j] = h.y if h is not None else np.nan
    for j in range(69): ok = ~np.isnan(H[:, j]); H[:, j] = np.interp(X, X[ok], H[ok, j])
    top, low = 1.378, 1.130; a, b = (np.array([np.interp(q, Z, row) for row in H]) for q in (top, low)); u = np.clip((Z - low) / (top - low), 0, 1)[None]; wall = b[:, None] * (1 - u) + a[:, None] * u - 0.006 * np.sin(np.pi * u); inside = (Z > low) & (Z < top); ax = np.abs(X)[:, None]
    def dome(ax): q = ((ax - 0.074) / 0.066) ** 2 + ((Z[None] - 1.256) / np.where(Z > 1.256, 0.098, 0.070)[None]) ** 2; return np.clip(1 - q, 0, 1) ** 0.80
    d = dome(ax); d = np.where(ax < 0.074, d + (np.maximum(dome(np.full_like(ax, 0.074)), d) - d) * 0.58, d); goal = np.where(inside[None], wall - amount * d, H); D = (goal - H) * smooth(0.142, 0.112, ax)
    for _ in range(7): D[1:-1] = (D[:-2] + 2 * D[1:-1] + D[2:]) / 4; D[:, 1:-1] = (D[:, :-2] + 2 * D[:, 1:-1] + D[:, 2:]) / 4
    print("PECHO", "apice %.0f mm" % (1000 * (H + D).min()), np.round(1000 * (H + D)[np.argmin(np.abs(X - 0.075)), ::6]).astype(int)); return X, Z, D


def bust_at(field, P):
    X, Z, D = field; i = np.clip((P[:, 0] - X[0]) / (X[1] - X[0]), 0, len(X) - 1.001); j = np.clip((P[:, 2] - Z[0]) / (Z[1] - Z[0]), 0, len(Z) - 1.001); a, b = i.astype(int), j.astype(int); f, g = i - a, j - b
    return ((D[a, b] * (1 - g) + D[a, b + 1] * g) * (1 - f) + (D[a + 1, b] * (1 - g) + D[a + 1, b + 1] * g) * f) * smooth(0.02, -0.04, P[:, 1]) * ((P[:, 2] > Z[0]) & (P[:, 2] < Z[-1]) & (np.abs(P[:, 0]) < 0.16))


# ============================================================ detalle del traje
NAVY, LIGHT, TEAL, THREAD = np.array((58, 84, 104)) / 255, np.array((206, 216, 214)) / 255, np.array((28, 142, 136)) / 255, np.array((176, 196, 204)) / 255
SWATCH = [np.array(c) / 255 for c in ((34, 38, 42), (196, 200, 202), (28, 142, 136), (150, 40, 38), (40, 66, 120), (226, 228, 222), (92, 98, 104), (20, 24, 26))]


def vee(P):
    """Metros por dentro del escote (positivo = piel)."""
    return np.where((P[:, 1] < 0) & (np.abs(P[:, 0]) < 0.0907) & (P[:, 2] > 1.27), (P[:, 2] - 1.352 * S - 1.35 * np.abs(P[:, 0])) * 0.595, -1.0)


def escote(o):
    """La piel del cuello sigue hasta el escote sin escalón: donde las dos se solapan, la del uniforme pasa por debajo, y al acabar la del cuello quedan a ras."""
    me = o.data; P = verts(o); T = look_up(me); N = corner_normals(me).copy(); vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", vi); mat = np.zeros(len(P), int)
    for p in me.polygons: mat[list(p.vertices)] = p.material_index
    hd = max((I for I in islands(me) if me.materials[mat[I[0]]].name.endswith("_Cabeza") and P[I][:, 2].max() > 1.6), key=len); isin = np.zeros(len(P), bool); isin[hd] = True; count = {}
    for p in me.polygons:
        if isin[p.vertices[0]]:
            for e in p.edge_keys: count[e] = count.get(e, 0) + 1
    B = P[sorted({v for e, c in count.items() if c == 1 for v in e if P[v, 2] < 1.46})]; th, ts = surface(me, P, isin), surface(me, P, T == 1); Q = P.copy(); near = lambda p: np.linalg.norm(B - p, axis=1).min(); VN = {}
    for i in np.nonzero((T == 1) & (vee(P) > 0.001))[0]:
        h, nn, _, dist = th.find_nearest(Vector(P[i]))
        if h is not None and dist < 0.03: k = float(smooth(0.003, 0.012, near(np.array(h)))); d = (Vector(P[i]) - h).dot(nn); Q[i] = P[i] + np.array(nn) * (-0.0030 - d) * k if d > -0.0030 else P[i]
    for i in hd:
        w = float(smooth(-0.002, 0.004, vee(P[i][None])[0])); k = (1 - float(smooth(0.004, 0.030, near(P[i])))) * w
        if k <= 0: continue
        h, nn, _, dist = ts.find_nearest(Vector(P[i]))
        if h is not None and dist < 0.03: Q[i] = P[i] + (np.array(h + nn * 0.0004) - P[i]) * k; VN[i] = (np.array(nn), k)
    for j, v in enumerate(vi):
        if v in VN: n, k = VN[v]; q = N[j] * (1 - k) + n * k; N[j] = q / np.linalg.norm(q)
    set_verts(o, Q); me.normals_split_custom_set(N.tolist()); print("ESCOTE", o.name, "a ras", len(VN))


def look_up(me):
    n = len(me.vertices); T = np.zeros(n, np.int32); me.attributes["pieza"].data.foreach_get("value", T); return T


def limbs(o, keys):
    names = {g.index: g.name for g in o.vertex_groups}; return np.array([sum(g.weight for g in v.groups if any(k in names[g.group] for k in keys)) for v in o.data.vertices])


def attach(o, parts):
    """parts: (puntos, normales, caras, uv, pesos, huesos). Se unen sin tocar las normales del resto."""
    me = o.data; keep = corner_normals(me).copy(); ropa = next(x for x in me.materials if x.name.endswith("_Ropa")); objs, NN = [], []
    for V, N, F, U, W, bones in parts:
        m = bpy.data.meshes.new("d"); m.from_pydata(np.asarray(V).tolist(), [], [tuple(int(i) for i in f) for f in F]); vj = np.empty(len(m.loops), np.int32); m.loops.foreach_get("vertex_index", vj); m.uv_layers.new(name=me.uv_layers[0].name).data.foreach_set("uv", np.asarray(U)[vj].astype(np.float32).ravel()); m.materials.append(ropa)
        q = bpy.data.objects.new("d", m); bpy.context.scene.collection.objects.link(q); shade(q); used = np.asarray(W).sum(0) > 0; set_weights(q, np.asarray(W)[:, used], [b for b, x in zip(bones, used) if x]); objs.append(q); NN.append(np.asarray(N)[vj])
    only(o, *objs); bpy.ops.object.join(); o.data.normals_split_custom_set(np.concatenate([keep, *NN]).tolist())


def faces(a, b, k=0): i, j = np.meshgrid(np.arange(a - 1), np.arange(b - 1), indexing="ij"); q = (i * b + j).ravel() + k; return np.stack([q, q + b, q + b + 1, q + 1], 1)


def oriented(V, F, out):
    """Caras y normales suaves mirando hacia fuera."""
    fn = np.cross(V[F[:, 2]] - V[F[:, 0]], V[F[:, 3]] - V[F[:, 1]])
    if (fn @ out).sum() < 0 if np.ndim(out) == 1 else (fn * out).sum() < 0: F = F[:, ::-1]; fn = -fn
    N = np.zeros_like(V)
    for c in range(4): np.add.at(N, F[:, c], fn)
    return F, N / (np.linalg.norm(N, axis=1, keepdims=True) + 1e-12)


def patch(tree, at, out, w, h, thick, nu, nv, uv, bag=0.0, flat_top=False):
    """Pieza de tela cosida: sigue la superficie y se levanta en los bordes. uv = rectángulo de la textura."""
    out = np.array(out, float); out /= np.linalg.norm(out); up = np.array([0, 0, 1.0]); up -= out * (up @ out); up /= np.linalg.norm(up); side = np.cross(up, out); e = 0.0022
    X = np.r_[-w / 2 - 1e-4, np.linspace(-w / 2, w / 2, nu), w / 2 + 1e-4]; Y = np.r_[-h / 2 - 1e-4, np.linspace(-h / 2, h / 2, nv), h / 2 + 1e-4]; H = np.zeros((len(X), len(Y))); 
    for i, x in enumerate(X):
        for j, y in enumerate(Y):
            p = at + side * x + up * y; k = tree.ray_cast(Vector(p + out * 0.08), Vector(-out), 0.16)[0]; H[i, j] = (np.array(k) - at) @ out if k is not None else np.nan
    H = np.where(np.isnan(H), np.nanmedian(H), H); K = H.copy()
    for _ in range(4): K[1:-1] = (K[:-2] + 2 * K[1:-1] + K[2:]) / 4; K[:, 1:-1] = (K[:, :-2] + 2 * K[:, 1:-1] + K[:, 2:]) / 4
    H = np.maximum(H, K); s, t = np.clip((X + w / 2) / w, 0, 1), np.clip((Y + h / 2) / h, 0, 1); lift = np.full(H.shape, thick); lift[[0, -1]] = -0.003; lift[:, [0, -1]] = -0.003; lift += bag * np.outer(np.sin(np.pi * s), np.sin(np.pi * np.clip(t * 0.9, 0, 1))) * (lift > 0)
    V = at + side * X[:, None, None] + up * Y[None, :, None] + out * (H + lift)[..., None]; V = V.reshape(-1, 3); F, N = oriented(V, faces(len(X), len(Y)), out); x0, y0, x1, y1 = uv; U = np.stack(np.broadcast_arrays(x0 + (x1 - x0) * s[:, None], y0 + (y1 - y0) * t[None]), -1).reshape(-1, 2); return V, N, F, U


def rod(way, r, sides, spot): V, N, F = tube_mesh(way, r, sides); return V, N, F, np.tile(spot, (len(V), 1))


def detail(bodies, tex, png):
    """Uniforme con costuras, ribetes, refuerzos y bolsillos. La tela se pinta por su sitio en el cuerpo; no hay materiales nuevos."""
    import vanesa
    W = 2048; o = bodies[0]; me = o.data; P = verts(o); T = look_up(me); slot = next(i for i, m in enumerate(me.materials) if m.name.endswith("_Ropa")); arm_ = limbs(o, ("Arm",)); busy = np.zeros((W, W), bool)
    for b in bodies: sl = next(i for i, m in enumerate(b.data.materials) if m.name.endswith("_Ropa")); busy |= ~np.isnan(vanesa.raster(b.data, verts(b), lambda t: t.material_index == sl, W, W, 0.02)[..., 0])
    x0, y0, a, _ = vanesa.free_rect(busy, [(128, 128)], 3); busy[y0 - 3:y0 + a + 3, x0 - 3:x0 + a + 3] = True; x1, y1, b, _ = vanesa.free_rect(busy, [(96, 96)], 3); busy[y1 - 3:y1 + b + 3, x1 - 3:x1 + b + 3] = True; x2, y2, c, _ = vanesa.free_rect(busy, [(64, 64), (48, 48)], 3)
    def image(m): im = next(i for i in bpy.data.images if f"T_Medico_Ropa_{m}" in i.filepath); im.filepath = f"{tex}/T_Medico_Ropa_{m}.png"; im.reload(); A = np.empty(W * W * 4, np.float32); im.pixels.foreach_get(A); return im, A.reshape(W, W, 4)
    def save(im, A): png(bpy.path.abspath(im.filepath), A[::-1, :, : 4 if "_Mask" in im.filepath else 3]); im.reload()
    ic, C = image("BaseColor"); im, M = image("Mask"); in_, NM = image("Normal")
    R = np.random.default_rng(12); done = all(np.abs(C[y2 + (i // 4) * (c // 4) + 4, x2 + (i % 4) * (c // 4) + 4, :3] - k).max() < 0.02 for i, k in enumerate(SWATCH)); print("DETALLE huecos", (x0, y0, a), (x1, y1, b), (x2, y2, c), "ya pintado" if done else "")
    if not done:
        H = np.zeros((W, W)); bones = next(x for x in bpy.data.objects if x.type == "ARMATURE").data.bones; knee = np.array(bones["SW_LeftLowerLeg"].head_local)
        def cloth(sel): p = vanesa.raster(me, P, sel, W, W, 0.10); ok = ~np.isnan(p[..., 0]); return ok, p[ok]
        def seam(ok, d, along, keep=1.0, gap=0.0024, color=THREAD):
            """Surco con doble pespunte a los lados."""
            w = np.broadcast_to(keep, d.shape); groove = np.exp(-(d / 0.0011) ** 2) * w; dash = smooth(0.30, 0.42, np.abs((along / 0.0052) % 1 - 0.5) * -1 + 0.72) ; th = np.exp(-((np.abs(d) - gap) / 0.00062) ** 2) * dash * w
            q = C[ok]; q[:, :3] *= (1 - 0.42 * groove)[:, None]; q[:, :3] += (color - q[:, :3]) * (0.72 * th)[:, None]; C[ok] = q; H[ok] += -0.0010 * groove + 0.00035 * th - 0.0004 * np.exp(-((np.abs(d) - gap) / 0.0014) ** 2) * w * (1 - dash)
        def tint(ok, k, color, amount): q = C[ok]; lum = q[:, :3].mean(1, keepdims=True) / 0.47; q[:, :3] += (color * np.clip(lum, 0.6, 1.3) - q[:, :3]) * (k * amount)[:, None]; C[ok] = q
        def piping(ok, d, keep): k = smooth(0.0019, 0.0011, np.abs(d)) * keep; q = C[ok]; q[:, :3] += (LIGHT * 0.92 - q[:, :3]) * (0.9 * k)[:, None]; C[ok] = q; H[ok] += 0.0009 * k
        # ---- casaca y tronco ----
        ok, Q = cloth(lambda t: T[t.vertices[0]] in (1, 2) and arm_[t.vertices[0]] < 0.5 and P[list(t.vertices)][:, 2].mean() > (0.80 if T[t.vertices[0]] == 2 else 0.985)); x, y, z = Q.T; ax = np.abs(x); f = np.degrees(np.arctan2(ax, -(y + 0.012))); body = smooth(1.330, 1.300, z)
        # las sombras de lo que ya no está ahí (tarjeta, tubo, borde de la casaca) venían pintadas: fuera
        q = C[ok]; mid = np.median(q[:, :3], 0); dr = q[:, 0] - q[:, 2]; q[(dr > -0.03) & (dr < 0.15), :3] = mid; lum = q[:, :3].mean(1) / mid.mean(); k = smooth(0.97, 0.86, lum) * np.where(z > 1.0, smooth(1.315, 1.295, z), 1.0) * smooth(0.835, 0.845, z); q[:, :3] += (mid * 0.96 - q[:, :3]) * k[:, None]; C[ok] = q; v = NM[ok]; v[:, :3] += (np.array([0.5, 0.5, 1]) - v[:, :3]) * (0.75 * k)[:, None]; NM[ok] = v
        seam(ok, x, z, (y > 0) * smooth(1.335, 1.325, z))
        lo_, hi_ = 64 + 10 * smooth(1.0, 1.25, z), 116 - 4 * smooth(1.0, 1.25, z); rr = np.hypot(x, y + 0.012); d0, d1 = np.radians(f - lo_) * rr, np.radians(hi_ - f) * rr; tint(ok, smooth(0, 0.0012, np.minimum(d0, d1)) * body, NAVY, 0.80); piping(ok, d0, body); piping(ok, d1, body)
        front = y < 0; line_ = np.interp(z, (0.82, 1.02, 1.12, 1.26, 1.36), (0.088, 0.070, 0.066, 0.088, 0.112)); seam(ok, ax - line_, z, front * smooth(1.375, 1.360, z)); seam(ok, ax - np.interp(z, (0.82, 1.05, 1.32), (0.090, 0.066, 0.092)), z, ~front * smooth(1.335, 1.325, z)); seam(ok, z - (1.330 + 0.10 * ax), x, ~front * 1.0); seam(ok, z - (1.352 - 0.06 * ax), x, front * smooth(0.082, 0.090, ax)); seam(ok, z - 0.836, x, (z < 0.90) * 1.0, 0.0030)
        # ---- mangas: parche sanitario y costura ----
        ok, Q = cloth(lambda t: T[t.vertices[0]] == 1 and arm_[t.vertices[0]] >= 0.5); x, y, z = Q.T; s0 = np.array(bones["SW_RightUpperArm"].head_local); s1 = np.array(bones["SW_RightLowerArm"].head_local); u = (s1 - s0) / np.linalg.norm(s1 - s0); n = np.array([-1.0, 0, 0]); n -= u * (n @ u); n /= np.linalg.norm(n); w = np.cross(u, n); q = Q - (s0 + u * 0.070); p, r_, e = q @ u, q @ w, q @ n; rho = np.hypot(p, r_); on = (e > 0) & (x < 0)
        c_ = C[ok]; disc = smooth(0.0190, 0.0182, rho) * on; c_[:, :3] += (TEAL * 0.95 - c_[:, :3]) * disc[:, None]; rim = smooth(0.0012, 0.0006, np.abs(rho - 0.0168)) * on; cross = ((np.maximum(np.abs(p), np.abs(r_)) < 0.0110) & (np.minimum(np.abs(p), np.abs(r_)) < 0.0038) & on).astype(float); c_[:, :3] += (LIGHT * 1.05 - c_[:, :3]) * np.maximum(rim, cross)[:, None]; C[ok] = c_; H[ok] += 0.0012 * disc + 0.0004 * np.maximum(rim, cross)
        # ---- pantalón: franja lateral, rodilleras y bajos ----
        ok, Q = cloth(lambda t: T[t.vertices[0]] == 1 and arm_[t.vertices[0]] < 0.5 and P[list(t.vertices)][:, 2].mean() <= 0.985); x, y, z = Q.T; ax = np.abs(x); zs = np.linspace(0.11, 0.84, 38); mids = np.array([[(lambda g: np.percentile(g, (3, 97)).mean())(c_[np.abs(z - h) < 0.012]) for c_ in (ax, y)] for h in zs]); mids = np.array([[np.convolve(np.pad(m, 2, 'edge'), np.ones(5) / 5, 'valid')] for m in mids.T])[:, 0]; cx, y0_ = np.interp(z, zs, mids[0]), np.interp(z, zs, mids[1])      # el centro de cada pernera, a su altura
        out = smooth(0.0, 0.02, ax - cx); d = np.abs(y - y0_) - 0.0145; tint(ok, smooth(0.0006, -0.0006, d) * out, NAVY, 0.80); piping(ok, d, out)
        kx, kz = (ax - abs(knee[0])) / 0.046, (z - knee[2] - 0.004) / 0.082; fr = smooth(0.012, -0.006, y - y0_); sq = (np.abs(kx) ** 4 + np.abs(kz) ** 4) ** 0.25; d = (sq - 1) * 0.050; tint(ok, smooth(0.0006, -0.0006, d) * fr, NAVY, 0.72); seam(ok, d + 0.0030, np.arctan2(kz, kx) * 0.06, fr); H[ok] += 0.0011 * smooth(0.001, -0.001, d) * fr
        for k in (-0.030, 0.0, 0.030): seam(ok, z - knee[2] - 0.004 - k, x, fr * smooth(-0.006, -0.009, d), 0.0, NAVY)
        seam(ok, z - 0.128, np.arctan2(y, ax - cx) * 0.05, 1.0, 0.0028); C[ok] = np.c_[C[ok][:, :3] * (1 - 0.16 * smooth(0.34, 0.10, z) * (0.6 + 0.4 * np.sin(x * 90 + y * 70)))[:, None], C[ok][:, 3]]
        # ---- escote: piel, del color del cuello ----
        hm = next(i for i in bpy.data.images if "T_Medico_Cabeza_BaseColor" in i.filepath); hm.filepath = f"{tex}/T_Medico_Cabeza_BaseColor.png"; hm.reload(); hw, hh = hm.size; HC = np.empty(hw * hh * 4, np.float32); hm.pixels.foreach_get(HC); HC = HC.reshape(hh, hw, 4); LV, LU = np.empty(len(me.loops), np.int32), np.empty(len(me.loops) * 2, np.float32); me.loops.foreach_get("vertex_index", LV); me.uv_layers[0].data.foreach_get("uv", LU); LU = LU.reshape(-1, 2); ms = np.zeros(len(P), int)
        for p in me.polygons: ms[list(p.vertices)] = p.material_index
        nk = np.array([me.materials[k].name.endswith("_Cabeza") for k in ms]) & (vee(P) > 0.004) & (P[:, 2] < 1.45); uv = LU[nk[LV]]; tone = np.median(HC[(uv[:, 1] * hh).astype(int) % hh, (uv[:, 0] * hw).astype(int) % hw, :3], 0); print("PIEL", tone.round(3), int(nk.sum()))
        ok, Q = cloth(lambda t: T[t.vertices[0]] == 1 and arm_[t.vertices[0]] < 0.5 and P[list(t.vertices)][:, 2].mean() > 1.27); ve = vee(Q); x, y, z = Q.T; ax = np.abs(x); k = smooth(-0.0003, 0.0006, ve); collar = 1.402 + 0.22 * np.maximum(ax - 0.012, 0) + 0.010 * np.sin(np.clip((ax - 0.012) / 0.075, 0, 1) * np.pi); bone = np.exp(-((z - collar) / 0.0065) ** 2) * smooth(0.010, 0.024, ax); notch = np.exp(-(ax / 0.011) ** 2 - ((z - 1.398) / 0.012) ** 2)
        col = tone * (1 + 0.035 * noise(Q, 45, 5)[:, None] + 0.020 * noise(Q, 420, 6)[:, None]); col = col * (1 + 0.045 * bone - 0.10 * np.exp(-((z - collar + 0.013) / 0.006) ** 2) * smooth(0.010, 0.024, ax) - 0.12 * notch)[:, None]; col = col * (1 - 0.42 * smooth(0.0060, 0.0, ve))[:, None]      # la tela da sombra en su borde
        q = C[ok]; q[:, :3] += (np.clip(col, 0, 1) - q[:, :3]) * k[:, None]; C[ok] = q; v = NM[ok]; v[:, :3] += (np.array([0.5, 0.5, 1]) - v[:, :3]) * k[:, None]; NM[ok] = v; H[ok] = H[ok] * (1 - k) + k * (0.0022 * bone - 0.0022 * notch) + 0.0018 * smooth(0.0004, -0.0006, ve) * smooth(-0.020, -0.004, ve); q = M[ok]; q[:, 3] += (0.36 - q[:, 3]) * k; M[ok] = q
        # ---- trama de la tela en todo el uniforme ----
        ok, Q = cloth(lambda t: T[t.vertices[0]] in (1, 2)); keep = ok.copy(); keep[ok] = vee(Q) < 0; ok, Q = keep, Q[vee(Q) < 0]; yy, xx = np.nonzero(ok); H[ok] += 0.00010 * np.sin((xx + yy) * 2 * np.pi / 3.0) + R.normal(0, 0.00005, len(Q)); c_ = C[ok]; c_[:, :3] *= (1 + 0.030 * np.sin((xx + yy) * 2 * np.pi / 3.0) + R.normal(0, 0.018, len(Q)))[:, None]; C[ok] = np.clip(c_, 0, 1)
        base = np.median(C[ok][:, :3], 0)
        def tile(px, py, n, flap, open_):
            s, t = np.meshgrid((np.arange(n) + 0.5) / n, (np.arange(n) + 0.5) / n); mm = 0.09 / n; e = np.minimum(np.minimum(s, 1 - s), np.minimum(t, 1 - t)) * n * mm; K = np.zeros((n, n)); c = np.repeat(base[None], n * n, 0).reshape(n, n, 3) * (0.97 + R.normal(0, 0.018, (n, n)))[..., None]; c *= (1 + 0.03 * np.sin((s + t) * n * 2 * np.pi / 3))[..., None]
            def st(d, al): nonlocal c, K; k = np.exp(-(d / 0.0008) ** 2) * (np.abs((al * n * mm / 0.0052) % 1 - 0.5) < 0.32); c = c + (THREAD - c) * (0.75 * k)[..., None]; K += 0.0003 * k - 0.0003 * np.exp(-(d / 0.0016) ** 2)
            st(e - 0.0035, np.where(np.minimum(s, 1 - s) < np.minimum(t, 1 - t), t, s)); c *= (1 - 0.30 * smooth(0.0016, 0.0, e))[..., None]
            if flap:
                f_ = t > 0.66; c = np.where(f_[..., None], c * (NAVY / base) * 1.05, c); sh = smooth(0.58, 0.66, t) * ~f_; c *= (1 - 0.45 * sh)[..., None]; st((t - 0.66) * n * mm - 0.0030, s); K += 0.0016 * smooth(0.655, 0.665, t); bt = np.hypot(s - 0.5, (t - 0.745)) * n * mm; k = smooth(0.0052, 0.0046, bt); c += (SWATCH[6] * (1.1 - 0.5 * smooth(0.0030, 0.0036, bt)[..., None]) - c) * k[..., None]; K += 0.0012 * k; st((s - 0.5) * n * mm, t + 0 * s) if not f_.all() else None; c = np.where((f_ & (np.abs((s - 0.5) * n * mm) < 0.002) & (bt > 0.0052))[..., None], NAVY, c)
            if open_: st((1 - t) * n * mm - 0.0120, s); c = np.where((t > 1 - 0.006 / 0.09)[..., None], LIGHT * 0.9, c)
            C[py - 2:py + n + 2, px - 2:px + n + 2, :3] = np.pad(np.clip(c, 0, 1), ((2, 2), (2, 2), (0, 0)), "edge"); g1, g0 = np.gradient(K, mm); v = np.stack([-g0, -g1, np.ones_like(K)], -1); NM[py - 2:py + n + 2, px - 2:px + n + 2, :3] = np.pad(v / np.linalg.norm(v, axis=-1, keepdims=True) * 0.5 + 0.5, ((2, 2), (2, 2), (0, 0)), "edge"); M[py - 2:py + n + 2, px - 2:px + n + 2] = (0, 0.95, 0, 0.14)
        g1, g0 = np.gradient(H, 0.00088); v = NM[..., :3] * 2 - 1; hit = busy & (H != 0); v[..., 0] -= g0 * hit; v[..., 1] -= g1 * hit; NM[..., :3] = np.where(hit[..., None], v / np.linalg.norm(v, axis=-1, keepdims=True) * 0.5 + 0.5, NM[..., :3]); tile(x0, y0, a, True, False); tile(x1, y1, b, False, True); q = c // 4
        for i, col in enumerate(SWATCH): u_, v_ = x2 + (i % 4) * q, y2 + (i // 4) * q; C[v_:v_ + q, u_:u_ + q, :3] = col; NM[v_:v_ + q, u_:u_ + q, :3] = (0.5, 0.5, 1); M[v_:v_ + q, u_:u_ + q] = (0.6 if i in (1, 6) else 0, 1, 0, 0.55)
        save(ic, C); save(in_, NM); save(im, M)
    q = c // 4; spot = lambda i: np.array([(x2 + (i % 4 + 0.5) * q) / W, (y2 + (i // 4 + 0.5) * q) / W]); rect = lambda x, y, n: ((x + 0.5) / W, (y + 0.5) / W, (x + n - 0.5) / W, (y + n - 0.5) / W)

    # ---------------- piezas con volumen
    for level, o in enumerate(bodies[:2]):
        me = o.data; P = verts(o); T = look_up(me); L = limbs(o, ("Arm", "Hand")); fine = level == 0; use = lambda *k: np.isin(T, k) & (L < 0.1); tr = surface(me, P, use(1, 2)); src = np.nonzero(use(1, 2))[0]; tb = surface(me, P, use(1, 2, 3)); parts = []; Z = np.array([0, 0, 1.0]); C0 = np.array([0, -0.0115, 0])
        def spot_at(tree, deg, z): d = np.array([math.sin(math.radians(deg)), -math.cos(math.radians(deg)), 0]); h = tree.ray_cast(Vector(C0 + Z * z + d * 0.36), Vector(-d), 0.36); return np.array(h[0]), d, np.array(h[1])
        def add(piece, weights=None): W_ = soft_weights(o, src, None, P, piece[0]) if weights is None else weights; parts.append((*piece, *W_))
        # bolsillo de la casaca, con bolígrafos y tijeras
        at, d, nn = spot_at(tr, 40, 0.868); nn[2] = 0; nn /= np.linalg.norm(nn); pw = soft_weights(o, src, None, P, at[None]); whole = lambda n: (np.repeat(pw[0], n, 0), pw[1]); add(patch(tr, at, nn, 0.074, 0.060, 0.0042, *((9, 8) if fine else (4, 3)), rect(x1, y1, b), 0.0035)); side = np.cross(Z, nn)
        if fine:
            for dx, col, tip in ((-0.022, 4, 0.016), (-0.013, 0, 0.013)):
                p = at + side * dx + nn * 0.0065; k = rod([p + Z * 0.012, p + Z * (0.030 + tip), p + Z * (0.032 + tip)], np.array([0.0034, 0.0034, 0.0016]), 7, spot(col)); add(k, whole(len(k[0]))); k = rod([p + nn * 0.0042 + Z * (0.031 + tip), p + nn * 0.0044 + Z * 0.018], 0.0010, 4, spot(1)); add(k, whole(len(k[0])))
            for s in (-1, 1): cen = at + side * (0.014 + s * 0.0085) + nn * 0.0070 + Z * 0.041; t = np.linspace(0, 2 * math.pi, 15); k = rod(np.array([cen + side * 0.0070 * math.cos(q_) + Z * 0.0088 * math.sin(q_) for q_ in t]), 0.0020, 5, spot(2)); add(k, whole(len(k[0]))); k = rod([cen - Z * 0.008, cen - Z * 0.024 - side * s * 0.006], 0.0024, 5, spot(1)); add(k, whole(len(k[0])))
        # bolsillos con solapa en los muslos
        for s in (1, -1):
            h = tr.ray_cast(Vector((s * 0.34, -0.012, 0.660)), Vector((-s, 0, 0)), 0.3)[0]; add(patch(tr, np.array(h), (s, -0.10, 0), 0.088, 0.112, 0.0055, *((9, 9) if fine else (4, 4)), rect(x0, y0, a), 0.0050))
        # trabillas del cinturón
        for deg in (-62, 52, 108, -108):
            at, d, nn = spot_at(tb, deg, 0.945); nn[2] = 0; nn /= np.linalg.norm(nn); k = patch(tb, at, nn, 0.012, 0.043, 0.0022, 2, 7 if fine else 3, (0, 0, 0, 0)); u0 = np.array([(x1 + b * 0.5) / W, (y1 + b * 0.55) / W]); add((k[0], k[1], k[2], np.tile(u0, (len(k[0]), 1))), None)
        # reloj de pulsera, en la muñeca izquierda
        B = next(x for x in bpy.data.objects if x.type == "ARMATURE").data.bones; e0, e1 = np.array(B["SW_LeftLowerArm"].head_local), np.array(B["SW_LeftHand"].head_local); u = (e1 - e0) / np.linalg.norm(e1 - e0); cen = e1 - u * 0.030; mt = np.zeros(len(P), bool)
        for p in me.polygons:
            if not me.materials[p.material_index].name.endswith("_Ropa"): mt[list(p.vertices)] = True
        near = mt & (np.abs((P - cen) @ u) < 0.05) & (np.linalg.norm(P - cen, axis=1) < 0.07); ts = surface(me, P, near); back = np.array([0.55, -0.1, 0.0]) + np.array([0, 0, 0.0]); back = back - u * (back @ u); back /= np.linalg.norm(back); v = np.cross(u, back); na = 20 if fine else 10; prof = ((-0.0085, -0.001), (-0.0080, 0.0022), (0.0080, 0.0022), (0.0085, -0.001)); G = []
        for i in range(na + 1):
            d = back * math.cos(2 * math.pi * i / na) + v * math.sin(2 * math.pi * i / na); r = max([(np.array(h) - cen) @ d for e in (-0.008, 0, 0.008) if (h := ts.ray_cast(Vector(cen + u * e + d * 0.06), Vector(-d), 0.06)[0]) is not None], default=0.024); G.append([cen + u * e + d * (r + t + 0.0006) for e, t in prof])
        G = np.array(G); V = G.reshape(-1, 3); F = faces(na + 1, 4); mid = V[F].mean(1); F, N = oriented(V, F, mid - cen - np.outer((mid - cen) @ u, u)); fore = (np.ones((1, 1)), ["SW_LeftLowerArm"]); same = lambda n: (np.ones((n, 1)), ["SW_LeftLowerArm"]); add((V, N, F, np.tile(spot(0), (len(V), 1))), same(len(V)))
        top = G[0, 1:3].mean(0); ns = 16 if fine else 8
        for r, z0_, z1_, col in ((0.0150, -0.002, 0.0055, 1), (0.0125, 0.0040, 0.0060, 7)): k = rod([top + back * z0_, top + back * (z1_ - 0.001), top + back * z1_], np.array([r, r, r * 0.93]), ns, spot(col)); add(k, same(len(k[0])))
        attach(o, parts); print("DETALLE", o.name, tris(o))
