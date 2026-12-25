"""Lo propio de Vanesa (la «Vigia»), aprobado por el usuario el 2026-12-24: más pecas, lentes redondos de oro viejo y pañuelo de tela anudado.

Lo llama acabado.py después de las manos y antes de la cara. Los lentes y el pañuelo usan huecos libres de la textura de la cabeza:
no hay materiales nuevos. Se puede repetir sobre texturas ya pintadas: las pecas solo se ponen una vez.
"""
from lib import *


def rgb(*c): c = np.array(c) / 255; return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


CLOTH, DOT, GOLD = np.array((158, 46, 32)) / 255, np.array((222, 206, 178)) / 255, np.array((214, 168, 96)) / 255
# por nivel de detalle: vueltas y lados del rollo, nudo, puntas, aro, patilla y grueso de la montura
DETAIL = [dict(roll=(72, 14), knot=(10, 14), tail=(12, 9), rim=(40, 6), wire=0.00110), dict(roll=(36, 8), knot=(6, 9), tail=(7, 5), rim=(24, 5), wire=0.00125), dict(roll=(16, 5), knot=(4, 6), tail=(4, 3), rim=(12, 3), wire=0.0016)]
RING, AROUND = 0.265, 0.076                                                         # metros de tela de la tira pintada: media vuelta, reflejada al otro lado


def arrays(me):
    L = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", L); UV = np.empty(len(L) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", UV); return L, UV.reshape(-1, 2)


def raster(me, P, sel, w, h, edge=0.12):
    """Posición en el modelo de cada píxel de los triángulos elegidos."""
    pos = np.full((h, w, 3), np.nan); _, UV = arrays(me); me.calc_loop_triangles()
    for t in me.loop_triangles:
        if not sel(t): continue
        uv = UV[list(t.loops)] * [w, h] - 0.5; X = P[list(t.vertices)]; lo = np.maximum(np.floor(uv.min(0)).astype(int) - 1, 0); hi = np.minimum(np.ceil(uv.max(0)).astype(int) + 2, [w, h])
        if (hi <= lo).any(): continue
        x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1])); d = (uv[1, 1] - uv[2, 1]) * (uv[0, 0] - uv[2, 0]) + (uv[2, 0] - uv[1, 0]) * (uv[0, 1] - uv[2, 1])
        if abs(d) < 1e-9: continue
        a = ((uv[1, 1] - uv[2, 1]) * (x - uv[2, 0]) + (uv[2, 0] - uv[1, 0]) * (y - uv[2, 1])) / d; b = ((uv[2, 1] - uv[0, 1]) * (x - uv[2, 0]) + (uv[0, 0] - uv[2, 0]) * (y - uv[2, 1])) / d; c = 1 - a - b; ok = (a > -edge) & (b > -edge) & (c > -edge)
        pos[y[ok], x[ok]] = a[ok][:, None] * X[0] + b[ok][:, None] * X[1] + c[ok][:, None] * X[2]
    return pos


def free_rect(busy, sizes, margin=5):
    """Primer hueco vacío de la textura donde quepa alguno de los tamaños (ancho, alto), en píxeles."""
    I = np.pad(busy.astype(np.int64), ((1, 0), (1, 0))).cumsum(0).cumsum(1)
    for w, h in sizes:
        W, H = w + 2 * margin, h + 2 * margin; s = I[H:, W:] - I[:-H, W:] - I[H:, :-W] + I[:-H, :-W]; y, x = np.nonzero(s == 0)
        if len(x): return x[0] + margin, y[0] + margin, w, h
    raise AssertionError("no hay hueco en la textura")


def tube_grid(way, r, sides, closed=False):
    """Alambre: rejilla (puntos, lados + 1) a lo largo de un camino."""
    C = np.array(way, float); C = np.vstack([C, C[:1]]) if closed else C; T = np.gradient(C, axis=0)
    if closed: T[0] = T[-1] = C[1] - C[-2]
    T /= np.linalg.norm(T, axis=1, keepdims=True); up = np.array([0, -1.0, 0]) if abs(T[0, 1]) < 0.8 else np.array([0, 0, 1.0]); G = []
    for c, t in zip(C, T): n = up - t * (up @ t); n /= np.linalg.norm(n); b = np.cross(t, n); up = n; a = np.linspace(0, 2 * math.pi, sides + 1); G.append(c + r * (np.cos(a)[:, None] * n + np.sin(a)[:, None] * b))
    return np.array(G)


def dress(bodies, eye, tex, png):
    ex, ey, ez = eye; o = bodies[0]; me = o.data; P = verts(o); mats = [m.name for m in me.materials]; isl = islands(me); vm = np.zeros(len(P), int)
    for p in me.polygons: vm[list(p.vertices)] = p.material_index
    zone = lambda i, z: mats[vm[i]].endswith(z)
    old = lambda q: q[:, 2].min() > 1.28 and q[:, 2].max() < 1.50 and np.abs(q[:, 0]).max() < 0.115
    scarf = [I for I in isl if zone(I[0], "_Ropa") and old(P[I])]; strap = [I for I in isl if zone(I[0], "_Ropa") and 0.40 < np.ptp(P[I][:, 2]) < 0.60 and P[I][:, 2].min() > 0.85 and len(I) > 150]; assert len(scarf) == 4 and len(strap) == 1, "pañuelo y correa"
    flag = lambda G: np.isin(np.arange(len(P)), np.concatenate(G)); is_scarf, is_strap = flag(scarf), flag(strap)
    head = max((I for I in isl if zone(I[0], "_Cabeza") and P[I][:, 2].max() > ez + 0.05), key=len); skin = flag([head])
    # ---- tela del cuerpo sobre la que descansa el pañuelo, y pesos del anterior ----
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v in bm.verts if zone(v.index, "_Pelo") or is_scarf[v.index]], context="VERTS"); T = BVHTree.FromBMesh(bm); bm.free()
    names = [g.name for g in o.vertex_groups]; Wo = np.zeros((len(P), len(names)))
    for v in me.vertices:
        if is_scarf[v.index]:
            for g in v.groups: Wo[v.index, g.group] = g.weight
    So, Wo = P[is_scarf], Wo[is_scarf]; used = Wo.sum(0) > 0; Wo, wn = Wo[:, used], [n for n, u in zip(names, used) if u]
    def soft_weights(Q): d = np.linalg.norm(Q[:, None] - So[None], axis=2); k = 1 / (d + 0.006) ** 3; W = k @ Wo; return W / W.sum(1, keepdims=True)

    # ---------------- texturas
    def image(z, m): im = next(i for i in bpy.data.images if f"T_Vigia_{z}_{m}" in i.filepath); im.filepath = f"{tex}/T_Vigia_{z}_{m}.png"; im.reload(); w, h = im.size; A = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(A); return im, A.reshape(h, w, 4)
    def save(im, A): alpha = "_Mask" in im.filepath; png(bpy.path.abspath(im.filepath), A[::-1, :, : 4 if alpha else 3]); im.reload()
    im, A = image("Cabeza", "BaseColor"); h, w = A.shape[:2]; slot = lambda z: next(i for i, n in enumerate(mats) if n.endswith(z)); taken = ~np.isnan(raster(me, P, lambda t: t.material_index == slot("_Cabeza"), w, h, 0.02)[..., 0]); gx0, gy0, gw, gh = free_rect(taken, [(28, 28), (18, 18), (10, 10)], 3)
    if np.abs(A[gy0 + gh // 2, gx0 + gw // 2, :3] - GOLD).max() > 0.02: freckles(A, raster(me, P, lambda t: skin[t.vertices[0]] and P[t.vertices[0], 2] > 1.48 and P[t.vertices[0], 1] < 0, w, h), ex, ez)
    taken[gy0 - 4:gy0 + gh + 4, gx0 - 4:gx0 + gw + 4] = True; rx, ry, rw, rh = free_rect(taken, [(b, a) for a in (680, 640, 600, 480) for b in (160, 144, 128)]); print("VANESA tela", rx, ry, rw, rh, "oro", gx0, gy0, gw)
    x, y = np.meshgrid(np.arange(-4, rw + 4), np.arange(-4, rh + 4)); t, s = (x + 0.5) / rw, (y + 0.5) / rh; tm, sm = t * AROUND, s * RING; R = np.random.default_rng(6)
    H = 0.00105 * np.sin(2 * np.pi * (4.0 * t + 0.35 * np.sin(2 * np.pi * s) + 0.4 * s)) + 0.00060 * np.sin(2 * np.pi * (7.0 * t - 0.45 * np.sin(2 * np.pi * 1.5 * s + 1)))      # pliegues a lo largo
    shade_ = 1 - 0.20 * smooth(0.0002, -0.0015, H) + 0.05 * smooth(0.0002, 0.0014, H); pitch = 0.0106; row = np.round(sm / (pitch * 0.87)); cx = (np.round(tm / pitch - 0.5 * (row % 2)) + 0.5 * (row % 2)) * pitch; key = row * 57 + np.round(cx / pitch * 2) * 131; jit = lambda n: (np.sin(key * n) * 43758.5) % 1 - 0.5
    dot = 1 - smooth(0.00135, 0.00175, np.hypot(tm - cx - jit(1.3) * 0.0022, sm - row * pitch * 0.87 - jit(2.1) * 0.0022) + jit(3.7) * 0.0004); gt, gs = np.gradient(H, axis=1) * rw / AROUND, np.gradient(H, axis=0) * rh / RING; N = np.stack([-gt + R.normal(0, 0.05, t.shape), -gs + R.normal(0, 0.05, t.shape), np.ones_like(t)], -1); one = np.ones_like(t)[..., None]
    cloth = dict(BaseColor=np.concatenate([np.clip((CLOTH * (1 - dot[..., None]) + DOT * dot[..., None]) * (shade_ * (1 + R.normal(0, 0.035, t.shape)))[..., None], 0, 1), one], -1), Normal=np.concatenate([N / np.linalg.norm(N, axis=-1, keepdims=True) * 0.5 + 0.5, one], -1), Mask=np.broadcast_to((0, 0.92, 0, 0.12), t.shape + (4,)))
    for m, val in (("BaseColor", (*GOLD, 1)), ("Normal", (0.5, 0.5, 1, 1)), ("Mask", (0.35, 1, 0, 0.70))):      # medio metal: a oscuras, el metal puro sale negro
        if m != "BaseColor": im, A = image("Cabeza", m); assert A.shape[:2] == (h, w)
        A[gy0 - 2:gy0 + gh + 2, gx0 - 2:gx0 + gw + 2] = val; A[ry - 4:ry + rh + 4, rx - 4:rx + rw + 4] = cloth[m]; save(im, A)
    gold_uv = np.array([(gx0 + gw / 2) / w, (gy0 + gh / 2) / h]); cloth_uv = lambda t, s: np.stack([(rx + np.clip(t, 0, 1) * rw) / w, (ry + np.clip(s, 0, 1) * rh) / h], -1)
    im, A = image("Ropa", "BaseColor"); h, w = A.shape[:2]; pos = raster(me, P, lambda t: is_strap[t.vertices[0]], w, h); ok = ~np.isnan(pos[..., 0]); col = A[ok]; lum = col[:, :3].mean(1); ref = np.median(col[lum > np.median(lum[lum > 0.12]) * 0.72][:, :3], 0); k = (1 - smooth(0.10, 0.22, lum))[:, None]; col[:, :3] = col[:, :3] * (1 - k) + ref * k; A[ok] = col; save(im, A)      # la melena tapaba una mancha negra
    im, A = image("Ropa", "Normal"); A[A[..., 2] * 2 - 1 < 0.30, :3] = (0.5, 0.5, 1); save(im, A)                             # normales que miraban hacia dentro: salían negras
    im, A = image("Ropa", "Mask"); q = A[ok]; q[:, 1] = np.maximum(q[:, 1], 0.6); A[ok] = q; save(im, A)

    # ---------------- formas, iguales para los tres niveles
    A_ = np.linspace(0, 2 * math.pi, 260, endpoint=False); near = np.exp(-(np.minimum(A_, 2 * math.pi - A_) / 0.42) ** 2); zc = 1.4180 + 0.034 * (0.5 - 0.5 * np.cos(A_)) - 0.012 * near; cy = -0.004; rad = np.zeros(260)
    for i, a in enumerate(A_):
        d = Vector((math.sin(a), -math.cos(a), 0)); hit = []
        for dz in (-0.012, -0.006, 0, 0.006, 0.012):
            c = Vector((0, cy, zc[i] + dz)); q = T.ray_cast(c + d * 0.13, -d)[0]
            if q is not None: hit.append((q - c).dot(d))
        rad[i] = max(hit) if hit else 0.06
    rad = np.minimum(rad, 0.098)
    for _ in range(3): rad = np.maximum(rad, (np.roll(rad, 2) + np.roll(rad, -2)) / 2)
    for _ in range(14): rad = (np.roll(rad, 1) + 2 * rad + np.roll(rad, -1)) / 4
    kz, ky = float(zc[0]), float(cy - rad[0] - 0.0125); wrapped = lambda X, a: np.interp(a, np.r_[A_, 2 * math.pi], np.r_[X, X[0]])
    def roll(na, nk):
        a = np.linspace(0, 2 * math.pi, na + 1)[:, None]; q = np.linspace(-math.pi, math.pi, nk + 1)[None]; n = np.stack([np.sin(a), -np.cos(a), 0 * a], -1); nr = wrapped(near, a); hh = (0.0165 - 0.0060 * nr) * (1 + 0.07 * np.sin(3 * a + 1)); tt = 0.0062 + 0.0018 * nr; out, up = np.cos(q), np.sin(q)
        c = np.concatenate([0 * a, 0 * a + cy, wrapped(zc, a)], 1)[:, None] + n * (wrapped(rad, a) + tt * 0.80)[..., None]; f = 0.0012 * np.sin(3 * q + 1.1 * np.sin(2 * a)) * np.maximum(0, out)
        G = c + n * (out * tt + f - 0.004 * up)[..., None] + np.array([0, 0, 1]) * (np.sign(up) * np.abs(up) ** 0.8 * hh)[..., None]; L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(G, axis=1), axis=2).mean(0))]
        return G, cloth_uv(*np.broadcast_arrays((L / L[-1])[None], 1 - np.abs(a / math.pi - 1)))      # la tela, por longitud real: así no se estiran los lunares
    def knot(m, k):
        th = np.linspace(0, math.pi, m + 1)[:, None]; ph = np.linspace(math.pi / 2, math.pi * 2.5, k + 1)[None]; d = np.stack(np.broadcast_arrays(np.sin(th) * np.cos(ph), np.sin(th) * np.sin(ph), np.cos(th)), -1); r = 1 + 0.055 * np.sin(10.5 * d[..., 0] + 2 * d[..., 1])
        return np.array([0, ky, kz - 0.001]) + d * [0.0125, 0.0095, 0.0135] * r[..., None], cloth_uv(*np.broadcast_arrays(0.15 + 0.7 * (ph - math.pi / 2) / (2 * math.pi), 0.10 + 0.10 * th / math.pi))
    def tail(sg, length, spread, lean, m, w):
        S_ = np.linspace(0, 1, 46); X = sg * (0.004 + spread * S_ ** 0.9); Z = kz - 0.006 - length * S_; Y = np.zeros(46)
        for i, s in enumerate(S_): q = T.ray_cast(Vector((X[i], -0.5, Z[i])), Vector((0, 1, 0)))[0]; y = (q.y if q else ky) - 0.0060; Y[i] = min(y, ky + 0.004 + 0.004 * s) if s < 0.35 else y
        for _ in range(12): Y[1:-1] = (Y[:-2] + 2 * Y[1:-1] + Y[2:]) / 4
        s = np.linspace(0, 1, m); s = (0.55 * s + 0.45 * np.interp(s, (0, 0.5, 1), (0, 0.62, 1)))[:, None]; u = np.linspace(-1, 1, w)[None]; wide = np.interp(s, (0, 0.12, 0.45, 0.74, 1), (0.0050, 0.0085, 0.0165, 0.0190, 0.0012)); f = np.sin(math.pi * (1.6 * u + 0.3 * sg + 0.5 * s)); amp = 0.0036 * (1 - 0.55 * s) * smooth(0, 0.1, s) + 0.0008
        F = np.stack(np.broadcast_arrays(np.interp(s, S_, X) + u * wide, np.interp(s, S_, Y) - amp * (1 + f) - 0.0020 * s * (1 - u * u), np.interp(s, S_, Z) - 0.010 * u * sg * lean * s), -1); B = F[:, ::-1] + [0, 0.0017, 0]; t0 = np.broadcast_to(0.18 + 0.62 * (u + 1) / 2, F.shape[:2]); v = np.broadcast_to((0.35 if sg > 0 else 0.68) + s * length / RING, F.shape[:2])
        return np.concatenate([F, B, F[:, :1]], 1), cloth_uv(np.concatenate([t0, t0[:, ::-1], t0[:, :1]], 1), np.concatenate([v, v, v[:, :1]], 1))
    RR, gx, gz = 0.0222, ex + 0.0012, ez - 0.0030; H_ = P[head]; f_ = H_[(np.abs(np.abs(H_[:, 0]) - gx) < RR) & (np.abs(H_[:, 2] - gz) < RR) & (np.abs(H_[:, 0]) > 0.016)][:, 1].min(); gy = min(ey - 0.0125, f_ - 0.0015); wrap, tilt = math.radians(7), math.radians(5)
    def lens(sg, a, r): x, z = r * math.cos(a), r * math.sin(a); return np.array([sg * (gx + x * math.cos(wrap)), gy + x * math.sin(wrap) - z * math.sin(tilt), gz + z * math.cos(tilt)])
    def glasses(rim, wire, level):
        n, k = rim; G = []
        for sg in (1, -1):
            G.append(tube_grid([lens(sg, 2 * math.pi * i / n, RR) for i in range(n)], wire, k, True)); s = lens(sg, math.radians(12), RR); hinge = s + np.array([sg * 0.0045, 0.0035, 0.0006]); way = [s, (s + hinge) / 2 + [0, -0.0008, 0], hinge]
            for y in np.linspace(hinge[1] + 0.012, -0.004, (9, 5, 3)[level]):                # patilla: pegada a la sien, por encima de la oreja
                u = (y - hinge[1]) / (-0.004 - hinge[1]); z = hinge[2] + 0.004 * u; q = T.ray_cast(Vector((sg * 0.2, y, z)), Vector((-sg, 0, 0)))[0]; x = (abs(q.x) if q is not None else 0.07) + 0.0018; way.append(np.array([sg * (max(x, abs(hinge[0]) * (1 - 0.35 * u)) if u < 0.35 else x), y, z]))
            e = way[-1]; W = np.array(way + [e + np.array([sg * 0.0015, 0.010, -0.0005]), e + np.array([sg * 0.001, 0.019, -0.008]), e + np.array([0, 0.023, -0.020])])
            for _ in range(4 if level == 0 else 1): W[2:-1] = (W[1:-2] + 2 * W[2:-1] + W[3:]) / 4
            G.append(tube_grid(W, wire * 0.9, max(3, k - 1)))
            if level == 0:
                G.append(tube_grid([hinge + [0, 0.0008, d] for d in (-0.0022, 0, 0.0022)], 0.0016, 6)); c = lens(sg, math.radians(205), RR); q = T.ray_cast(Vector((sg * 0.0095, -0.3, c[2] - 0.003)), Vector((0, 1, 0)))[0]; pad = np.array([sg * 0.0098, (q.y if q is not None else gy) - 0.0012, c[2] - 0.003]); G.append(tube_grid([c, (c + pad) / 2 + [0, 0.0016, 0.001], pad], 0.0006, 4)); G.append(tube_grid([pad + [0, 0, d] for d in (-0.0022, 0, 0.0022)], 0.0012, 5))
        a, b = lens(1, math.radians(158), RR), lens(-1, math.radians(158), RR); G.append(tube_grid([a * (1 - t) + b * t + np.array([0, -0.0022, 0.0040]) * math.sin(math.pi * t) for t in np.linspace(0, 1, (11, 7, 4)[level])], wire, k)); return G

    # ---------------- se cambian en los tres niveles, sin perder las normales del resto
    for level, o in enumerate(bodies):
        D = DETAIL[level]; me = o.data; P = verts(o); mt = [m.name for m in me.materials]; sl = np.zeros(len(P), int)
        for p in me.polygons: sl[list(p.vertices)] = p.material_index
        kill = np.zeros(len(P), bool); gone = [I for I in islands(me) if mt[sl[I[0]]].endswith("_Ropa") and old(P[I])]; assert len(gone) == 4, (o.name, len(gone)); kill[np.concatenate(gone)] = True
        L, _ = arrays(me); N0 = np.empty(len(L) * 3, np.float32); me.corner_normals.foreach_get("vector", N0); N0 = N0.reshape(-1, 3)[~kill[L]]; bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v in bm.verts if kill[v.index]], context="VERTS"); bm.to_mesh(me); bm.free(); assert len(me.loops) == len(N0)
        cloth = [roll(*D["roll"]), knot(*D["knot"]), tail(1, 0.074, 0.026, 0.8, *D["tail"]), tail(-1, 0.062, 0.030, 1.0, *D["tail"])]; parts = [(G, U, None) for G, U in cloth] + [(G, np.broadcast_to(gold_uv, G.shape[:2] + (2,)), "SW_Head") for G in glasses(D["rim"], D["wire"], level)]
        for bones in (wn, ["SW_Head"]):
            VV, UU, FF, WW = [], [], [], []; n = 0
            for G, U, bone in parts:
                if (bone is None) != (bones is wn): continue
                a, b = G.shape[:2]; i, j = np.meshgrid(np.arange(a - 1), np.arange(b - 1), indexing="ij"); k = (i * b + j).ravel(); F = np.stack([k, k + b, k + b + 1, k + 1], 1); Q = G.reshape(-1, 3); fn = np.cross(Q[F[:, 2]] - Q[F[:, 0]], Q[F[:, 3]] - Q[F[:, 1]]); mid = Q[F].mean(1); core = G.mean(1, keepdims=True).repeat(b, 1).reshape(-1, 3)[F].mean(1)
                if (fn * (mid - core)).sum() < 0: F = F[:, ::-1]
                VV.append(Q); UU.append(np.asarray(U).reshape(-1, 2)); FF.append(F + n); WW.append(soft_weights(Q) if bone is None else np.ones((len(Q), 1))); n += len(Q)
            VV, UU, FF, WW = map(np.concatenate, (VV, UU, FF, WW)); fn = np.cross(VV[FF[:, 2]] - VV[FF[:, 0]], VV[FF[:, 3]] - VV[FF[:, 1]]); good = np.linalg.norm(fn, axis=1) > 1e-12; FF, fn = FF[good], fn[good]; _, same = np.unique(np.round(VV * 1e5).astype(np.int64), axis=0, return_inverse=True); same = same.ravel(); acc = np.zeros((same.max() + 1, 3))
            for c in range(4): np.add.at(acc, same[FF[:, c]], fn)
            VN = acc[same]; VN /= np.linalg.norm(VN, axis=1, keepdims=True) + 1e-12; m = bpy.data.meshes.new("vanesa"); m.from_pydata(VV.tolist(), [], FF.tolist()); vi = np.empty(len(m.loops), np.int32); m.loops.foreach_get("vertex_index", vi); m.uv_layers.new(name=me.uv_layers[0].name).data.foreach_set("uv", UU[vi].astype(np.float32).ravel()); m.materials.append(next(x for x in me.materials if x.name.endswith("_Cabeza"))); q = bpy.data.objects.new("vanesa", m); bpy.context.scene.collection.objects.link(q); shade(q); set_weights(q, WW, bones)
            only(o, q); bpy.ops.object.join(); me = o.data; N0 = np.concatenate([N0, VN[vi]]); assert len(N0) == len(me.loops); me.normals_split_custom_set(N0.tolist())
        print("VANESA", o.name, tris(o))


def freckles(A, pos, ex, ez):
    """Pecas sueltas en nariz y pómulos, y unas pocas en la frente y la barbilla."""
    R = np.random.default_rng(20); ok = ~np.isnan(pos[..., 0]); Y, X = np.nonzero(ok); Q = pos[ok]; ax = np.abs(Q[:, 0]); z = Q[:, 2] - ez; e = np.exp
    dens = e(-((ax - 0.026) / 0.021) ** 2 - ((z + 0.027) / 0.011) ** 2) + 0.95 * e(-(ax / 0.013) ** 2 - ((z + 0.022) / 0.016) ** 2) + 0.16 * e(-(ax / 0.045) ** 2 - ((z - 0.043) / 0.014) ** 2) + 0.10 * e(-(ax / 0.035) ** 2 - ((z + 0.085) / 0.012) ** 2) + 0.10 * e(-((ax - 0.045) / 0.018) ** 2 - ((z + 0.050) / 0.016) ** 2)
    dens = dens * ~((np.abs(ax - ex) < 0.019) & (np.abs(z) < 0.0115)) * ~((ax < 0.031) & (np.abs(z + 0.0655) < 0.012)); keep = []; M = np.zeros(len(Q))
    for i in R.choice(len(Q), 9000, p=dens / dens.sum()):
        if all(((Q[i] - Q[j]) ** 2).sum() > (0.0019 + 0.0016 * R.random()) ** 2 for j in keep): keep.append(i)
        if len(keep) >= 250: break
    for i in keep: r = float(np.clip(R.lognormal(math.log(0.00068), 0.33), 0.0004, 0.00135)); d = np.linalg.norm((Q - Q[i]) * [1, 1, R.uniform(0.8, 1.25)], axis=1); M = np.maximum(M, R.uniform(0.38, 0.80) * (1 - smooth(r * 0.55, r * 1.25, d)))
    for k in range(3): A[Y, X, k] = A[Y, X, k] * (1 - M) + A[Y, X, k] * [0.70, 0.45, 0.35][k] * M
    print("VANESA pecas", len(keep))


def islands(me):
    n = len(me.vertices); E = np.empty(len(me.edges) * 2, np.int64); me.edges.foreach_get("vertices", E); E = E.reshape(-1, 2); lab = np.arange(n)
    while True:
        m = np.minimum(lab[E[:, 0]], lab[E[:, 1]]); new = lab.copy(); np.minimum.at(new, E[:, 0], m); np.minimum.at(new, E[:, 1], m); new = new[new]
        if (new == lab).all(): break
        lab = new
    order = np.argsort(lab, kind="stable"); cut = np.nonzero(np.diff(lab[order]))[0] + 1; return np.split(order, cut)
