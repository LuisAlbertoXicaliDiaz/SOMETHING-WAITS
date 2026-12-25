"""Cabeza, guantes, gorra y equipo del Técnico."""
from ropa import *
import cuerpo

LOOK = dict(skin=None, hair=None, grey=None, beard='barba', face=None, wrinkle=1.0, muffs=True, cap=True, cut=None, lips=0.75, iris=None, brow=(1.0, 0.0042), stubble=0.35, rosy=1.0, muff=None, nape=None, short=None, sweep=(0, 0, 0))

SKIN, LIP, HAIR = rgb(178, 128, 103), rgb(150, 92, 80), rgb(74, 66, 59)


def clip(o, co, no, box_=None):
    """Corta la malla por un plano y tira el lado de la normal."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no, clear_outer=True)
    bm.to_mesh(o.data); bm.free(); return o


def head(skin, eyes, brows, J):
    keep_faces(eyes, np.array([p.center.z > 1 for p in eyes.data.polygons])); keep_faces(brows, np.array([p.center.z > 1 for p in brows.data.polygons]))
    g = LOOK; E = verts(eyes); L = E[E[:, 0] > 0]
    L0 = L
    for _ in range(12):                                                   # ajuste robusto de la esfera, sin las pestañas
        fs, *_r = np.linalg.lstsq(np.c_[2 * L, np.ones(len(L))], (L ** 2).sum(1), rcond=None); r = math.sqrt(fs[3] + (fs[:3] ** 2).sum()); e = np.abs(np.linalg.norm(L - fs[:3], axis=1) - r); L = L[e <= max(np.quantile(e, 0.93), 1e-5)]
    eye = np.array([fs[0], L0[:, 1].min() + 0.012, fs[2]]); ex, ey, ez = eye; skinc = SKIN if g['skin'] is None else g['skin']; hairc = HAIR if g['hair'] is None else g['hair']
    base = copy(skin, "c"); keep_faces(base, np.array([p.center.z > 1.40 and abs(p.center.x) < 0.115 for p in base.data.polygons]))
    clip(base, (0, 0, 1.425), (0, -0.25, -1)); sr = g.get('skin_r', 0.081); P = verts(base)
    if sr < 0.1: q = np.abs(P[:, 0]); over = np.maximum(q - 0.060, 0) * smooth(1.552, 1.530, P[:, 2] - 0.2 * np.minimum(P[:, 1] + 0.02, 0)); P[:, 0] -= np.sign(P[:, 0]) * over * 0.8; set_verts(base, P)      # el cuello baja recto, sin trapecio
    keep_faces(base, np.array([not (math.hypot(p.center.x, p.center.y) > sr and p.center.z < 1.504 + 0.30 * p.center.y) for p in base.data.polygons])); P = cuerpo.face(verts(base), eye, g['face']); ear = (np.abs(P[:, 0]) > 0.071) & (P[:, 1] > -0.045) & (P[:, 2] > 1.575) & g['muffs']; P[ear, 0] = np.sign(P[ear, 0]) * (0.071 + (np.abs(P[ear, 0]) - 0.071) * 0.22); set_verts(base, P)   # orejas aplastadas por las orejeras
    def detail(P):
        ax = np.abs(P[:, 0]); y, z = P[:, 1], P[:, 2]; w = 0.004 * noise(P, 45, 5)
        cheek = ez - 0.052 - 0.020 * bell(ax, 0.036, 0.018) + 0.032 * smooth(-0.05, 0.0, y) + w           # borde alto de la barba
        jaw = smooth(cheek + 0.003, cheek - 0.004, z) * smooth(-0.006, 0.006, z + w - (1.521 + 0.46 * np.maximum(y - ey - 0.02, 0))) * smooth(0.010, 0.0, y) * smooth(0.018, 0.026, ax + 3 * np.maximum(0, (ez - 0.082) - z) + 0.2 * np.maximum(0, y - ey - 0.02))
        mous = bell(z, ez - 0.0615 - 0.10 * ax, 0.0068) * smooth(0.033, 0.026, ax) * smooth(ey + 0.03, ey + 0.01, y) * (z < ez - 0.053)
        sm = (g['face'] or {}).get('smile', 0); lips = np.exp(-((ax / (0.026 + 0.0028 * sm)) ** 4)) * bell(z, ez - 0.0745 + g.get('lipz', 0) + 0.0036 * sm * cuerpo.smile_curve(ax) + 0.0055 * bool(sm), (0.0068 + 0.6 * g.get('lipz', 0) + 0.0010 * bool(sm)) * (1 - 0.45 * bool(sm) * np.clip(ax / 0.027, 0, 1) ** 2)) * (y < ey + 0.01)
        beard = np.clip(np.maximum(jaw, mous) * (1 - lips), 0, 1)
        hair = smooth(-0.020, -0.012, y + w - 0.6 * np.maximum(0, z - ez - 0.02)) * smooth(1.572, 1.584, z + w - 0.035 * smooth(0.04, 0.0, y))
        if g['beard'] != 'barba': beard = beard * 0
        if g['cut']: hair = smooth(*((-0.008, 0.006) if g.get('arch') else (-0.004, 0.003)), z - ez - hairline(y, ey, ax) + 0.6 * w * g.get('edge', 1) + (0.0020 * noise(P * [330, 40, 90], 1.0, 19) if g.get('arch') else 0)); hair = hair * smooth(0.0, 0.004, z - 1.48) * np.where(z - ez < 0.040, smooth(0.0790, 0.0770, ax / (1 + (g['face'] or {}).get('wide', 0))), 1)
        return beard, hair, lips
    def bulk(P, hr):
        if not g['cut']: return 0 * hr
        return hr * g['cut'](np.abs(P[:, 0]), P[:, 1] - ey, P[:, 2] - ez, P[:, 0]) * ((0.12 if not g.get('arch') else 0.02) + 0.86 * smooth(0.0, 0.026 if not g.get('arch') else 0.034, P[:, 2] - ez - hairline(P[:, 1], ey, np.abs(P[:, 0]))))
    hi = subdivide(copy(base, "h"), 4); P = verts(hi); set_verts(hi, P + normals(hi) * g['wrinkle'] * cuerpo.wrinkles(P, eye)[:, None])
    P, N = verts(hi), normals(hi); b, hr, lips = detail(P); ax = np.abs(P[:, 0]); y, z = P[:, 1], P[:, 2]
    st = 1 - np.abs(noise(P * np.where((hr > 0.5)[:, None] & bool(g['cut']), g.get('comb', [1, 1, 0.28]), [1, 1, 0.28]), 420 if not g['cut'] else 260, 71)); fz = np.maximum(b, hr)
    set_verts(hi, P + N * (bulk(P, hr) * (1 + 0.10 * st) + fz * (0.0022 + 0.0016 * st) + 0.00012 * g.get('pore', 1) * noise(P, 700, 8) * (1 - fz))[:, None])
    C = flat(len(P), skinc) * (1 + 0.10 * fbm(P, 30, 51) + 0.05 * g.get('pore', 1) * noise(P, 500, 52))[:, None]
    red = 0.8 * ball(np.c_[ax, y, z], (0, ey - 0.03, ez - 0.043), (0.018, 0.03, 0.014)) + 0.45 * ball(np.c_[ax, y, z], (0.048, ey, ez - 0.035), (0.02, 0.04, 0.017)) + 0.5 * (ax > 0.076) * (y > -0.02)
    C = mix(C, rgb(168, 96, 78), np.clip(red * 0.6 * g['rosy'], 0, 1)); C = mix(C, g.get('lip', LIP), g['lips'] * lips)
    C = mix(C, rgb(118, 80, 72), 0.55 * ball(np.c_[ax, y, z], (ex, ey - 0.01, ez - 0.013), (0.018, 0.02, 0.0065)) + 0.35 * ball(np.c_[ax, y, z], (ex - 0.016, ey, ez), (0.006, 0.02, 0.008)))
    if g.get('makeup'):                                                             # párpado y línea de pestañas, muy discretos
        A = np.c_[ax, y, z]; C = mix(C, skinc * [0.62, 0.50, 0.46], 0.55 * ball(A, (ex + 0.002, ey, ez + 0.0095), (0.017, 0.03, 0.0055))); C = mix(C, skinc * ([1.0, 0.72, 0.66] if g.get('fine') else [1.0, 0.66, 0.60]), (0.24 if g.get('fine') else 0.40) * ball(A, (0.050, ey + 0.005, ez - 0.034), (0.017, 0.03, 0.014)))
    if g.get('freckles'):                                                           # pecas sobre la nariz y los pómulos
        zone = ball(np.c_[ax, y, z], (0.020, ey - 0.012, ez - 0.030), (0.036, 0.040, 0.015)); C = mix(C, skinc * [0.62, 0.42, 0.34], g['freckles'] * zone * smooth(0.42, 0.56, noise(P, 520, 63)))
    stub = smooth(ez - 0.04, ez - 0.06, z) * smooth(0.01, -0.01, y) * smooth(-0.006, 0.012, z - (1.514 + 0.46 * np.maximum(y - ey - 0.02, 0))) * (1 - lips); C = mix(C, rgb(112, 92, 84), g['stubble'] * stub)
    if g.get('fine'): hairc = hairc * 0.72
    grey = np.clip(0.35 + 0.55 * noise(P * [1, 1, 0.3], 300, 77) + 0.45 * bell(ax, 0.018, 0.014) * (z < ez - 0.08) + 0.25 * (y > -0.02), 0, 1)
    grey = grey if g['grey'] is None else grey * g['grey']
    C = mix(C, mix(flat(len(P), hairc), rgb(142, 136, 128), grey) * (0.55 + 0.6 * st)[:, None], np.clip(fz * 1.15, 0, 0.94))
    C = mix(C, C * 0.6 + DIRT * 0.4, 0.35 * g.get('pore', 1) ** 2 * smooth(0.25, 0.6, fbm(P, 24, 90)) * (1 - fz))
    neck = smooth(1.477, 1.474, z - 0.10 * (y + 0.03) - 0.022 * smooth(-0.01, 0.03, y)); neck = neck * (g.get('neck', True) is True); C = mix(C, SHIRT, neck)
    if g.get('nape') is not None: C = mix(C, g['nape'], neck * smooth(0.0, 0.012, y))
    paint(hi, C, 0.52 + 0.35 * np.maximum(fz, neck), 0, 0.4 * g.get('pore', 1) * (1 - fz))
    if g.get('short'): hi = short_hair(hi, np.maximum(b, hr), b, eye, hairc)
    lo = subdivide(copy(base, "l"), 1); P, N = verts(lo), normals(lo); b, hr, _ = detail(P); set_verts(lo, P + N * (np.maximum(b, hr) * 0.0030 + bulk(P, hr))[:, None])
    capd = cap_line(verts(lo)[:, 1])
    cen = np.array([p.center for p in lo.data.polygons]); keep_faces(lo, ((cen[:, 2] < cap_line(cen[:, 1]) + 0.014) | (not g['cap'])) & ~(g['muffs'] & (np.abs(cen[:, 0]) > 0.079) & (cen[:, 1] > -0.03) & (cen[:, 2] > 1.57)))
    decimate(lo, 5000); add("Cabeza", hi, lo, "Cabeza"); full = subdivide(copy(base, "completa"), 2); P, N = verts(full), normals(full); hr = detail(P)[1]; set_verts(full, P + N * (bulk(P, hr) + 0.003 * hr * bool(g["cut"]))[:, None]); bpy.data.objects.remove(base)

    # cejas: más planas, canosas y menos enfadadas
    if g.get('fine') or g.get('short'): fine_brows(brows, full, eye, hairc * (1.25 if g.get('fine') else 1.0))
    else:
        P = cuerpo.face(verts(brows), eye, g['face']); ax = np.abs(P[:, 0]); P[:, 2] += g['brow'][1] * smooth(0.045, 0.012, ax) - 0.0012 * (g['brow'][1] > 0.004); P[:, 1] += g.get('sunk', 0.0016); mz = np.interp(ax, np.linspace(ax.min(), ax.max(), 8), [P[np.argsort(np.abs(ax - q))[:12], 2].mean() for q in np.linspace(ax.min(), ax.max(), 8)]); P[:, 2] = mz + (P[:, 2] - mz) * g['brow'][0]; set_verts(brows, P)
        keep_faces(brows, np.ones(len(brows.data.polygons), bool)); relax(brows, 7, 0.5, pin_border=False); hb = subdivide(copy(brows, "hb"), 2); P = verts(hb); s = 1 - np.abs(noise(P * [0.5, 1, 1.4], 420, 5))
        paint(hb, mix(flat(len(P), hairc * 0.8), rgb(120, 114, 106), 0.5 * s * (1 if g['grey'] is None else g['grey'])) * (0.5 + 0.7 * s)[:, None], 0.9); lb = decimate(copy(brows, "lb"), 260); add("Cejas", hb, lb, "Cabeza"); bpy.data.objects.remove(brows)

    if g.get('makeup'):                                                             # pestañas: nacen del borde real del párpado superior
        from mathutils.bvhtree import BVHTree
        tf = BVHTree.FromPolygons([v.co for v in full.data.vertices], [p.vertices[:] for p in full.data.polygons]); E = []
        for x in np.linspace(fs[0] - 0.95 * r, fs[0] + 1.15 * r, 60):
            top = None
            for z in np.arange(fs[2] - 0.012, fs[2] + 0.014, 0.0002):
                q = r * r - (x - fs[0]) ** 2 - (z - fs[2]) ** 2; h = tf.ray_cast(Vector((x, -0.4, z)), Vector((0, 1, 0)), 0.6)[0]
                if q > 0 and (h is None or h.y > fs[1] - math.sqrt(q) + 0.0004): top = z
            if top is not None: h = tf.ray_cast(Vector((x, -0.4, top + 0.0006)), Vector((0, 1, 0)), 0.6)[0]; E.append((x, h.y if h else fs[1] - r, top))
        E = np.array(E); assert len(E) > 12, ("párpado no encontrado", len(E)); print("PARPADO", len(E), E[0].round(4), E[-1].round(4))
        fy, fz_ = np.polyfit(E[:, 0], E[:, 1], 4), np.polyfit(E[:, 0], E[:, 2], 4); (lashes if g.get('fine') else lash_line)(E, fy, fz_)
    # ojos
    print("OJO centro", fs[:3].round(4), "radio", round(r, 4))
    for sg, n in ((1, "OjoIzq"), (-1, "OjoDer")):
        M = Matrix.Translation((fs[0] * sg, fs[1], fs[2])) @ Matrix.Rotation(math.radians(90), 4, "X")
        def mk(fine):
            k, na = (90, 120) if fine else (7, 14)
            return lathe(n, M, [(max(r * math.sin(t), 1e-5), r * math.cos(t)) for t in np.linspace(math.radians(100), 0.0, k)], na)
        def col(P):
            q = (P - np.array([fs[0] * sg, fs[1], fs[2]])) / r; d = np.hypot(q[:, 0], q[:, 2]) / (1.12 if g.get('fine') else 1.14 if g.get('makeup') else 1); t = np.arctan2(q[:, 2], q[:, 0]); f = q[:, 1] < 0
            C = flat(len(P), rgb(178, 168, 158)); C = mix(C, rgb(150, 96, 84), 0.45 * smooth(0.55, 0.95, d)); ir = smooth(0.50, 0.47, d) * f
            C = mix(C, (rgb(82, 66, 44) if g['iris'] is None else g['iris']), ir); C = mix(C, (rgb(122, 104, 68) if g['iris'] is None else g['iris'] * 1.9), ir * bell(d, 0.27, 0.09) * ((0.6 + 0.4 * np.sin(t * 23)) if not g.get('fine') else 0.55 + 0.35 * noise(np.c_[np.cos(t) * 9, np.sin(t) * 9, d * 1.5], 1.0, 4))); C = mix(C, rgb(28, 22, 18), line(d - 0.48, 0.05) * f if not g.get('fine') else 0.62 * bell(d, 0.47, 0.075) * f)
            C = mix(C, rgb(6, 6, 6), smooth(0.20, 0.175, d) * f); return C * (1 - 0.55 * smooth(0.25, 0.75, q[:, 2]))[:, None]
        solid(n, mk, col, lambda o: rigid(o, "SW_Head"), 0.12, 0, 0, "Cabeza", dirt=0.0)
    bpy.data.objects.remove(eyes); return full, eye


def strands_mesh(name, S, color, rough):
    """Hebras sueltas como cintas finas: S es una lista de (puntos, ancho, normal)."""
    V, F, C = [], [], []; k0 = 0
    for P, w, N, c in S:
        T = np.gradient(P, axis=0); B = np.cross(T, N); B /= np.linalg.norm(B, axis=1, keepdims=True) + 1e-12; m = len(P); V.append(np.stack([P - B * w[:, None], P + B * w[:, None]], 1).reshape(-1, 3)); k = np.arange(m - 1) * 2 + k0; F += np.stack([k, k + 1, k + 3, k + 2], 1).tolist(); k0 += 2 * m; C.append(np.tile(np.asarray(color) * np.asarray(c), (2 * m, 1)))
    o = mesh(name, np.concatenate(V).tolist(), F); paint(o, np.concatenate(C), rough); return o


def short_hair(hi, mask, beard, eye, hairc):
    """Pelo corto y barba con hebras propias, sobre el volumen ya modelado. Se hornean en la cabeza: no añaden triángulos al juego."""
    g = LOOK; R = np.random.default_rng(12); P, N = verts(hi), normals(hi); ex, ey, ez = eye; idx = np.where(mask > 0.45)[0]; idx = R.choice(idx, min(26000, 3 * len(idx))); p, n, be = P[idx], N[idx], beard[idx] > 0.4; m = len(idx)
    top = smooth(ez + 0.045, ez + 0.075, p[:, 2])[:, None]; d = np.asarray(g['sweep'])[None] * top + np.array([0, 0.45, -1.0])[None] * (1 - top); d = np.where(be[:, None], np.array([0, -0.15, -1.0])[None], d) + R.normal(0, 0.22, (m, 3)); d -= n * (d * n).sum(1, keepdims=True); d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-9
    L = R.uniform(*g['short'], m) * (0.45 + 0.55 * top[:, 0]); L = np.where(be, R.uniform(0.006, 0.011, m), L); q = np.linspace(0, 1, 5); B = np.cross(d, n); w = R.uniform(0.00022, 0.00040, m); wq = np.array([0.8, 1, 0.9, 0.6, 0.1]); rise = R.uniform(0.0004, 0.0022, m)
    C = p[:, None] + d[:, None] * (L[:, None] * q)[..., None] + n[:, None] * (rise[:, None] * np.sin(q * 2.4) - (L[:, None] * q) ** 2 / 0.18 - 0.0004)[..., None]; e = B[:, None] * (w[:, None] * wq)[..., None]; V = np.stack([C - e, C + e], 2).reshape(-1, 3)
    k = (np.arange(m)[:, None] * 10 + np.arange(4) * 2).ravel(); F = np.stack([k, k + 1, k + 3, k + 2], 1); gr = np.where(be, 0.75, 0.45) * (1 if g['grey'] is None else g['grey']); base = np.where((R.random(m) < gr)[:, None], np.array(rgb(142, 136, 128)), np.asarray(hairc)[None]); C = np.repeat(base * R.uniform(0.55, 1.35, m)[:, None], 10, 0)
    s = mesh("hebras", V.tolist(), F.tolist()); paint(s, C, 0.72); return join([hi, s])


def fine_brows(brows, full, eye, hairc):
    """Cejas de pelo a pelo sobre la forma de la ceja base."""
    ex, ey, ez = eye; g = LOOK; P = cuerpo.face(verts(brows), eye, g['face']); P = P[(P[:, 2] > ez + 0.0125) & (P[:, 0] > 0)]; tf = bvh(full); R = np.random.default_rng(4); x0, x1 = P[:, 0].min(), P[:, 0].max(); xs = np.linspace(x0, x1, 9)
    lo_, hi_ = [np.array([np.quantile(P[np.argsort(np.abs(P[:, 0] - x))[:10], 2], q) for x in xs]) for q in (0.1, 0.9)]; mid_ = np.polyfit(xs, (lo_ + hi_) / 2, 3); S, V, F = [], [], []
    def on(x, z, off): h, n, *_ = tf.ray_cast(Vector((x, -0.4, z)), Vector((0, 1, 0)), 0.6); return np.array(h + n * off), np.array(n)
    man = bool(g.get('short')); lift = 0.0 if man else g['brow'][1]; half = lambda u: (0.0040 if man else 0.0030) * min(g['brow'][0], 1.2 if not man else 1.0) * (0.55 + 0.45 * smooth(0, 0.18, u)) * (1 - 0.58 * smooth(0.6, 1.0, u)); zc = lambda x: np.polyval(mid_, x) + lift
    for sg in (1, -1):
        for _ in range(430 if man else 330):
            u = R.random() ** 0.9; v = np.clip(R.normal(0, 0.5), -1, 1); x = x0 + u * (x1 - x0); L = R.uniform(0.0050, 0.0085) * (1 - 0.35 * u); up = (0.85 - 1.05 * smooth(0.0, 0.5, u)) - 0.35 * v; d = np.array([1.0, up]) / math.hypot(1, up); Q, N = [], []
            for q in np.linspace(0, 1, 5):
                X = min(x + d[0] * L * q, x1 + 0.002); p, n = on(X, zc(X) + v * half(u) + (d[1] - (np.polyval(np.polyder(mid_), x))) * L * q * 0.45, 0.0004 + 0.0006 * q); Q.append(p); N.append(n)
            Q, N = np.array(Q), np.array(N); Q[:, 0] *= sg; N[:, 0] *= sg; S.append((Q, 0.00022 * R.uniform(0.7, 1.3) * np.array([0.7, 1, 1, 0.7, 0.15]), N, R.uniform(0.55, 1.0) if not man or R.random() > 0.45 * (1 if g['grey'] is None else g['grey']) else np.array([128, 124, 118]) / 255 / np.maximum(np.asarray(hairc) * 0.62, 0.02) * 0.35))
        o0 = len(V)
        for x in np.linspace(x0 - 0.001, x1 + 0.002, 9):
            for s in (-1, 1): p, _n = on(x, zc(x) + s * 0.0046, 0.0010); V.append((p[0] * sg, p[1], p[2]))
        F += [(o0 + 2 * i, o0 + 2 * i + 2, o0 + 2 * i + 3, o0 + 2 * i + 1)[::sg] for i in range(8)]
    add("Cejas", strands_mesh("cj", S, hairc * 0.62, 0.8), mesh("cl", V, F), "Cabeza"); rigid(PART("Cejas")[2], "SW_Head"); bpy.data.objects.remove(brows)


def lash_line(E, fy, fz_):
    """Pestañas en una sola pieza, con el rabillo alargado."""
    n = 17; X = np.linspace(E[0, 0], E[-1, 0], n); Y, Z = np.polyval(fy, X), np.polyval(fz_, X); u = np.linspace(0, 1, n)
    ln = 0.0016 + 0.0052 * smooth(0.0, 0.9, u); ox = 0.0026 * smooth(0.45, 1.0, u); V, Fc = [], []
    for sg in (1, -1):
        o0 = len(V)
        for i in range(n):
            for k, (fw, up) in enumerate(((0.0, 0.0010), (0.55, 0.10), (1.0, 0.62), (0.52, -0.06), (0.0, -0.0008 / ln[i]))): V.append((sg * (X[i] + ox[i] * fw), Y[i] - 0.0004 - ln[i] * fw * 0.80, Z[i] + ln[i] * up * (1 if k else 0) + (0.0009 if k == 0 else 0)))
        for i in range(n - 1):
            for k in range(5): q = (o0 + i * 5 + k, o0 + i * 5 + (k + 1) % 5, o0 + (i + 1) * 5 + (k + 1) % 5, o0 + (i + 1) * 5 + k); Fc.append(q if sg > 0 else q[::-1])
    la = mesh("pes", V, Fc); shade(la); hl = subdivide(copy(la, "hl"), 1); paint(hl, flat(len(hl.data.vertices), rgb(22, 16, 15)), 0.85); add("Pestanas", hl, la, "Cabeza"); rigid(la, "SW_Head")


def lashes(E, fy, fz_):
    """Pestañas finas, una a una, y una línea muy delgada en el borde del párpado."""
    R = np.random.default_rng(6); a, b = E[0, 0], E[-1, 0]; S, V, F = [], [], []; at = lambda x: np.array([x, np.polyval(fy, x), np.polyval(fz_, x)])
    for sg in (1, -1):
        L_ = np.array([at(x) for x in np.linspace(a, b, 24)]) + [0, -0.0005, 0.0003]; L_[:, 0] *= sg; S.append((L_, 0.00065 * LOOK.get('lash', 1) ** 1.8 * (0.35 + 0.65 * np.sin(np.linspace(0.15, 2.9, 24))), np.tile([0, -0.8, 0.6], (24, 1)), 1.0))
        for u in np.sort(R.random(72)):
            x = a + u * (b - a); p = at(x) + [0, -0.0004, 0.0001]; ln = LOOK.get('lash', 1) * (0.0036 + 0.0032 * smooth(0.1, 0.85, np.array([u]))[0]) * R.uniform(0.75, 1.1); fan = -0.25 + 0.85 * u + R.normal(0, 0.10); q = np.linspace(0, 1, 6)
            Q = p + np.stack([fan * ln * q, -ln * 0.85 * q, ln * (0.02 * q + 0.62 * q ** 2)], 1); Q[:, 0] *= sg; S.append((Q, 0.00020 * LOOK.get('lash', 1) * np.array([1, 1, 0.9, 0.7, 0.45, 0.1]), np.tile([0, -0.5, 0.85], (6, 1)), 1.0))
        o0 = len(V)
        for x in np.linspace(a, b, 9):
            u = (x - a) / (b - a); ln = LOOK.get('lash', 1) * (0.0034 + 0.0030 * u)
            for q in (0, 0.55, 1.0): p = at(x) + np.array([(-0.25 + 0.85 * u) * ln * q, -0.0004 - ln * 0.85 * q, ln * 0.62 * q * q]); V.append((p[0] * sg, p[1], p[2]))
        F += [(o0 + 3 * i + j, o0 + 3 * i + 3 + j, o0 + 3 * i + 4 + j, o0 + 3 * i + 1 + j)[::sg] for i in range(8) for j in (0, 1)]
    add("Pestanas", strands_mesh("ps", S, rgb(34, 24, 20), 0.8), mesh("pl", V, F), "Cabeza"); rigid(PART("Pestanas")[2], "SW_Head")


def hairline(y, ey, ax=None):
    """Altura del nacimiento del pelo sobre los ojos, de la frente a la nuca."""
    d = y - ey; return np.interp(d, (-0.01, 0.008, 0.030, 0.056, 0.068, 0.080, 0.100, 0.118, 0.140, 0.175), (0.062, 0.061, 0.050, 0.034, 0.008, -0.006, 0.010, 0.004, -0.045, -0.075)) + LOOK.get("high", 0) + (0 if ax is None or not LOOK.get('arch') else LOOK['arch'] * (np.exp(-(ax / 0.034) ** 2) - 0.35) * smooth(0.055, 0.02, d))


def cap_line(y): return 1.6965 - 0.27 * (y + 0.11)


def cap(tree):
    c = Vector((0, -0.012, 1.655))
    def grid(fine):
        na, nt = (560, 200) if fine else (26, 8); T = np.linspace(0, 1, nt); R = np.zeros((na, nt)); D = np.zeros((na, nt, 3))
        for i in range(na):
            a = 2 * math.pi * i / na; hz = Vector((math.sin(a), -math.cos(a), 0)); hit, *_ = tree.ray_cast(c + Vector((0, 0, 0.03)), hz, 0.3); y0 = hit.y
            e0 = math.atan2(cap_line(y0) - c.z, (Vector((hit.x, hit.y)) - Vector((c.x, c.y))).length)
            for j, t in enumerate(T):
                e = e0 + (math.pi / 2 - e0) * t; d = hz * math.cos(e) + Vector((0, 0, math.sin(e))); h, *_ = tree.ray_cast(c, d, 0.3); D[i, j] = d; R[i, j] = (h - c).length if h else 0.1
        for _ in range(260 if fine else 2): R = R * 0.5 + 0.125 * (np.roll(R, 1, 0) + np.roll(R, -1, 0) + np.c_[R[:, :1], R[:, :-1]] + np.c_[R[:, 1:], R[:, -1:]])
        A = np.repeat(np.arange(na)[:, None] * 2 * math.pi / na, nt, 1); TT = np.repeat(T[None], na, 0); A = np.where(A > math.pi, A - 2 * math.pi, A)
        R = R + 0.0065 + 0.004 * np.sin(np.pi * TT); bandz = smooth(0.40, 0.385, TT); front = smooth(0.80, 0.77, np.abs(A) + 0.25 * TT); up = smooth(0.62, 0.60, TT)
        panel = front * up; P0 = np.array(c) + D * R[..., None]; Q = P0.reshape(-1, 3)
        if fine: R = R + 0.0022 * smooth(0.40, 0.385, TT) + 0.0014 * panel - 0.0014 * line(np.abs((A / (math.pi / 3)) % 1 - 0.5) - 0.5, 0.05) * (TT > 0.4) + 0.0012 * fbm(Q, 30, 4).reshape(na, nt) * (TT > 0.4)
        else: R = R + 0.0016 * (TT < 0.42)
        V = np.array(c) + D * R[..., None]; V[:, -1] = V[:, -1].mean(0)
        rim = np.array(c) + D[:, 0] * (R[:, 0] - 0.0075)[:, None] + [0, 0, 0.003]; V = np.concatenate([rim[:, None], V], 1); m = nt + 1
        F = [(i * m + j, ((i + 1) % na) * m + j, ((i + 1) % na) * m + j + 1, i * m + j + 1) for i in range(na) for j in range(m - 1)]
        o = mesh("Gorra", V.reshape(-1, 3), F); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
        return shade(o)
    hi, lo = grid(True), grid(False); P = verts(hi); d = P - np.array(c); a = np.arctan2(d[:, 0], -d[:, 1]); z = P[:, 2]; dz = z - cap_line(P[:, 1])
    C = flat(len(P), GREY * 1.25); fr = smooth(0.80, 0.77, np.abs(a)) * smooth(0.047, 0.045, dz); C = mix(C, ORANGE, fr); C = mix(C, GREY * 0.45, line(np.abs(a) - 0.79, 0.02) * (dz < 0.047)); C = mix(C, GREY * 0.45, line(dz - 0.0465, 0.003) * (np.abs(a) < 0.8)); C = mix(C, BLACK, smooth(0.007, 0.006, dz))
    # insignia propia: gota de aceite dentro de una tuerca hexagonal
    u, w = d[:, 0], dz - 0.026; k = np.maximum(np.abs(w), np.abs(w) * 0.5 + np.abs(u) * 0.866); f = d[:, 1] < 0; C = mix(C, BLACK, smooth(0.0135, 0.0130, k) * f)
    drop = np.hypot(u, (w + 0.002) * np.where(w > -0.002, 0.62, 1)) + 0.25 * np.maximum(w, 0) * 0; C = mix(C, PLASTIC, smooth(0.0062, 0.0056, drop) * f)
    paint(hi, worn(P, C, 0.9), 0.88, 0, 1.0); add("Gorra", hi, lo); rigid(lo, "SW_Head")


def muffs(eye):
    for s in (1, -1):
        n = "Orejera" + ("I" if s > 0 else "D"); M = Matrix.Translation((0.079 * s, 0.001, 1.622)) @ Matrix.Rotation(math.radians(90 * s), 4, "Y") @ Matrix.Diagonal((1.18, 0.95, 1, 1))
        prof = [(0.030, -0.006), (0.036, -0.004), (0.037, 0.006), (0.034, 0.010), (0.034, 0.013), (0.031, 0.021), (0.022, 0.026), (0.020, 0.0235), (0.001, 0.0235)]
        def mk(fine): return lathe(n, M, prof, 64 if fine else 14)
        def col(P):
            d = np.abs(P[:, 0]) - 0.079; rad = np.hypot(P[:, 1] - 0.001, (P[:, 2] - 1.622) / 1.18); C = flat(len(P), BLACK); C = mix(C, ORANGE if LOOK['muff'] is None else LOOK['muff'], line(d - 0.0115, 0.0022)); return mix(C, GREY, smooth(0.0205, 0.0195, rad) * (d > 0.02))
        solid(n, mk, col, lambda o: rigid(o, "SW_Head"), 0.55)
        A = frame(Vector((0.087 * s, 0.0, 1.660)), (s, 0, 0), (0, 0, 1)); solid(n + "_brazo", lambda f: box("b", A, (0.012, 0.006, 0.034), 0.0018, 3 if f else 1), STEEL, lambda o: rigid(o, "SW_Head"), 0.42, 1)


def arms(skin, J, glove=True, colors=None, trims=None, band_at=0.60, hem=True, bare=0.36):
    a, b = J["SW_LeftLowerArm"], J["SW_LeftHand"]; d = (b - a).normalized(); at = lambda t: a.lerp(b, t)
    left = lambda n: keep_faces(copy(skin, n), np.array([p.center.x > 0.36 and 0.7 < p.center.z < 1.32 for p in skin.data.polygons]))
    f = left("Antebrazo"); clip(f, at(0.36), -d); clip(f, at(0.90), d); hi = subdivide(copy(f, "h"), 3); P = verts(hi); hairs = smooth(0.35, 0.8, noise(P * [1, 1, 0.4], 330, 6))
    C = flat(len(P), SKIN) * (1 + 0.12 * fbm(P, 28, 3))[:, None]; C = mix(C, HAIR, 0.22 * hairs); C = mix(C, DIRT, 0.4 * smooth(0.1, 0.6, fbm(P, 20, 33))); paint(hi, C, 0.55, 0, 0.4)
    add("Antebrazo", hi, decimate(copy(f, "l"), 230), "Cabeza"); bpy.data.objects.remove(f)
    g = left("Guante"); clip(g, at(0.84), -d); relax(g, 2, 0.35); P = verts(g); fing = smooth(0.09, 0.12, (P - np.array(b)) @ np.array(d)); set_verts(g, P + normals(g) * (0.0032 - 0.0008 * fing)[:, None])
    hi = subdivide(copy(g, "h"), 4); P, N = verts(hi), normals(hi); s = (P - np.array(b)) @ np.array(d); back = N @ np.array(Vector((0, -1, 0)).cross(d)); sgn = np.sign((np.array([1.0, 0, 0.6])) @ np.array(Vector((0, -1, 0)).cross(d))); back = back * sgn
    C = flat(len(P), LEATHER); palm = smooth(-0.25, -0.35, back); C = mix(C, ORANGE * 0.75, 0.75 * palm * (s > 0.02)); kn = bell(s, 0.098, 0.011) * smooth(0.4, 0.6, back); C = mix(C, GREY, smooth(0.45, 0.55, kn))
    r = 1 - np.abs(noise(P * [1, 0.5, 1], 60, 14)); h = 0.0012 * r * r + 0.0022 * smooth(0.4, 0.6, kn); W, names = weights(hi); tip = W[:, [i for i, n in enumerate(names) if n.endswith("3")]].sum(1); C = mix(C, C * 0.6, smooth(0.5, 0.7, tip))
    set_verts(hi, P + N * h[:, None]); paint(hi, worn(P, C, 1.0), 0.78, 0, 0.6); add("Guante", hi, decimate(copy(g, "l"), 1350)); bpy.data.objects.remove(g)
    tr = bvh(PART("Guante")[1]); wf = lambda o: rigid(o, "SW_LeftLowerArm"); fw = Vector((0, -1, 0))
    STRAP("Puno", tr, at(0.905), d, fw, 0.056, 0.0065, LEATHER * 0.8, wf, 16, trim=GREY); STRAP("PunoCorrea", tr, at(0.90), d, fw, 0.022, 0.0085, BLACK, wf, 16, buckle=-60)
    tc = bvh(PART("Overol")[2]); STRAP("Dobladillo", tc, at(0.325), d, fw, 0.046, 0.0045, YELLOW * 0.9, lambda o: rigid(o, "SW_LeftLowerArm"), 16, trim=ORANGE)
    u0, u1 = J["SW_LeftUpperArm"], J["SW_LeftLowerArm"]; ud = (u1 - u0).normalized(); wu = lambda o: rigid(o, "SW_LeftUpperArm"); C0 = u0.lerp(u1, 0.60)
    STRAP("Brazal", tc, C0, ud, fw, 0.048, 0.0040, BLACK, wu, 18)
    for n in ("Antebrazo", "Guante", "Puno", "PunoCorrea", "PunoCorrea_heb", "Dobladillo", "Brazal"): mirrored(n)
    acc = [band("a", tc, C0, ud, fw, 0.025, 0.0074, 36, profile=3, sample=0.044, ease=3)[0]]; wu(acc[0]); acc.append(mirror(acc[0], "a2")); return acc


def PART(n): return next(p for p in PARTS if p[0] == n)


def collar(tree):
    prof0 = [(0.000, -0.004), (0.003, 0.012), (0.008, 0.050), (0.0105, 0.054), (0.014, 0.050), (0.011, 0.012), (0.016, -0.016)]; Q = {}
    def mk(fine):
        na = 280 if fine else 20; t = np.linspace(0, 6, 60 if fine else 7); prof = list(zip(np.interp(t, range(7), [p[0] for p in prof0]), np.interp(t, range(7), [p[1] for p in prof0]))); V, I = [], []
        for i in range(na + 1):
            a = math.radians(20 + 320 * i / na); open_ = math.exp(-((min(a, 2 * math.pi - a) - math.radians(20)) / 0.45) ** 2); s, c = math.sin(a), math.cos(a)
            for (off, z), u in zip(prof, t):
                k = max(z, 0) / 0.05; rx, ry = 0.073 + off + 0.006 * k + 0.012 * open_ * k, 0.071 + off + 0.004 * k + 0.018 * open_ * k
                V.append((rx * s, 0.000 - ry * c, 1.469 + 0.30 * (-ry * c) + z * (1 - 0.18 * open_))); I.append((u, z))
        Q['I'] = np.array(I); m = len(prof); return shade(mesh("Cuello", V, [(i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1) for i in range(na) for j in range(m - 1)]))
    def col(P): u, z = Q['I'].T; return mix(mix(flat(len(P), YELLOW), GREY, smooth(2.6, 2.3, u)), ORANGE, line(z - 0.050, 0.007))
    hi = mk(True); P = verts(hi); paint(hi, worn(P, col(P), 0.7), 0.86, 0, 1.0); lo = add("Cuello", hi, mk(False)); set_weights(lo, np.c_[1 - 0.45 * smooth(1.47, 1.52, verts(lo)[:, 2]), 0.45 * smooth(1.47, 1.52, verts(lo)[:, 2])], ["SW_Chest", "SW_Neck"])


def gear(J):
    cov = PART("Overol")[2]; tree = bvh(cov); wc = lambda o: weights_from(o, cov, tree, True); hip = lambda o: rigid(o, "SW_Hips")
    # pecho
    for s in (1, -1):
        n = "I" if s > 0 else "D"; dm = (0.105, 0.115, 0.008); c, inn = (0.092 * s, -0.13, 1.235), (-0.22 * s, 1, 0)
        plate("Bolsillo" + n, tree, YELLOW, wc, dm, (4, 4), center=c, inward=inn, up=(0, 0, 1), look=stitched(dm)); fl = (0.112, 0.042, 0.0125)
        def look(u, v, P, C): C = mix(C, ORANGE, smooth(0.16, 0.13, v)); C = mix(C, STEEL, smooth(0.006, 0.005, np.hypot((u - 0.5) * 0.112, (v - 0.36) * 0.042))); return C, 0.0015 * smooth(0.006, 0.005, np.hypot((u - 0.5) * 0.112, (v - 0.36) * 0.042))
        plate("Solapa" + n, tree, YELLOW * 0.92, wc, fl, (4, 2), center=(c[0], c[1], 1.281), inward=inn, up=(0, 0, 1), look=look)
    def zipper(u, v, P, C):
        d = np.abs(u - 0.5) * 0.034; C = mix(C, BLACK, smooth(0.0085, 0.0075, d)); t = smooth(0.0035, 0.003, d); C = mix(C, STEEL * (0.45 + 0.55 * (np.sin(v * 0.46 * 1700) > 0))[:, None], t); return C, 0.0012 * t - 0.001 * line(d - 0.008, 0.002)
    plate("Cierre", tree, YELLOW * 0.95, lambda o: weights_from(o, cov, tree), (0.034, 0.452, 0.0045), (2, 11), fit=False, center=(0, -0.14, 1.226), inward=(0, 1, 0), up=(0, 0, 1), look=zipper, bevel=0.004, round_=0.003)
    def badge(u, v, P, C):
        C = mix(C, PLASTIC, smooth(0.30, 0.31, v)); ph = (u > 0.08) & (u < 0.40) & (v > 0.38) & (v < 0.92); C[ph] = GREY; hd = np.hypot((u - 0.24) * 0.066, (v - 0.70) * 0.044) < 0.0065; sh = np.hypot((u - 0.24) * 0.066, (v - 0.36) * 0.044) < 0.0095; C[ph & (hd | sh)] = BLACK
        for k, w in ((0.84, 0.92), (0.68, 0.80), (0.52, 0.88)): C[(u > 0.48) & (u < w) & (np.abs(v - k) < 0.045)] = BLACK * 1.5
        return C, 0
    plate("Credencial", tree, ORANGE, wc, (0.066, 0.044, 0.006), (2, 2), center=(-0.098, -0.13, 1.352), inward=(0.25, 1, -0.25), up=(0, 0, 1), look=badge, rough=0.45, bump=0, bevel=0.003, round_=0.004)
    dm = (0.070, 0.024, 0.0035); 
    def tape(u, v, P, C): C[(np.abs(v - 0.5) < 0.16) & (u > 0.12) & (u < 0.88) & (np.sin(u * 95) + 0.8 * np.sin(u * 41 + 1) > -0.55)] = PLASTIC; return C, 0
    plate("Nombre", tree, GREY, wc, dm, (2, 1), center=(0.098, -0.13, 1.345), inward=(-0.25, 1, -0.2), up=(0, 0, 1), look=tape, bevel=0.002, round_=0.003)
    # linterna de bolsillo en el pecho
    hit, nrm, *_ = tree.ray_cast(Vector((-0.120, -0.4, 1.30)), Vector((0, 1, 0)), 0.6); M = frame(hit + Vector((0, -0.017, 0)), (0, -1, 0), (0.08, 0, 1))
    solid("Boligrafo", lambda f: lathe("b", M, [(0.001, -0.035), (0.0055, -0.034), (0.0055, 0.030), (0.0075, 0.032), (0.0075, 0.046), (0.001, 0.047)], 32 if f else 8), lambda P: mix(flat(len(P), STEEL), RED, smooth(1.330, 1.331, P[:, 2])), wc, 0.4, 0.0)
    # espalda
    def back(u, v, P, C): C = mix(C, PLASTIC * 0.9, ((np.abs(v - 0.5) < 0.09) & (u > 0.06) & (u < 0.94)).astype(float)); return C, stitched((0.23, 0.062))(u, v, P, C)[1]
    plate("Espalda", tree, GREY, wc, (0.23, 0.062, 0.004), (8, 3), center=(0, 0.14, 1.262), inward=(0, -1, 0), up=(0, 0, 1), look=back)
    # muslos y rodillas
    for s in (1, -1):
        n = "I" if s > 0 else "D"; w = lambda o, s=s: rigid(o, f"SW_{'Left' if s > 0 else 'Right'}UpperLeg"); c, inn = (0.185 * s, -0.045, 0.705), (-1, 0.55 * s, 0)
        inn = (-1 * s, 0.75, 0); dm = (0.135, 0.165, 0.034)
        def bag(u, v, P, C): C = mix(C, C * 1.7, line(np.abs(u - 0.5) - 0.24, 0.05)); return C, -0.002 * line(np.abs(u - 0.5) - 0.24, 0.03) + 0.0010 * fbm(P, 40, 3)
        plate("Bolsa" + n, tree, BLACK, w, dm, (3, 4), center=c, inward=inn, up=(0, 0, 1), look=bag, bevel=0.014, round_=0.016, taper=0.10, sink=0.016); fl = (0.147, 0.060, 0.041)
        def flap(u, v, P, C): C = mix(C, BLACK * 1.3, smooth(0.62, 0.60, v)); b = smooth(0.010, 0.009, np.maximum(np.abs(u - 0.5) * 0.147, np.abs(v - 0.28) * 0.06 * 0.8)); return mix(C, STEEL * 0.7, b), 0.002 * b
        plate("TapaBolsa" + n, tree, ORANGE, w, fl, (3, 3), center=(c[0], c[1], 0.770), inward=inn, up=(0, 0, 1), look=flap, bevel=0.010, round_=0.010, sink=0.016)
        kd = (0.128, 0.176, 0.017)
        def pad(u, v, P, C):
            x, y = (u - 0.5) * 0.128, (v - 0.5) * 0.176; e = np.maximum(np.abs(x) / 0.064, np.abs(y) / 0.088); C = mix(C, BLACK, smooth(0.80, 0.83, e)); h = 0.004 * smooth(0.83, 0.79, e)
            for k in (-0.036, 0.0, 0.036): g = line(y - k - 0.35 * np.abs(x), 0.004) * (np.abs(x) < 0.045); C = mix(C, C * 0.45, g); h = h - 0.003 * g
            for a in (-1, 1):
                for b in (-1, 1): r = smooth(0.0052, 0.0045, np.hypot(x - a * 0.039, y - b * 0.057)); C = mix(C, STEEL, r); h = h + 0.0022 * r
            return C, h
        plate("Rodillera" + n, tree, GREY * 1.15, lambda o: weights_from(o, cov, tree), kd, (6, 8), center=(0.111 * s, -0.10, 0.520), inward=(-0.12 * s, 1, 0), up=(0, 0, 1), look=pad, bevel=0.018, round_=0.050, taper=0.14, sink=0.016, bump=0.2, rough=0.6)
    # cinturones
    bc = Vector((0, -0.012, 0.985)); F = Vector((0, -1, 0)); up = Vector((0, 0, 1))
    STRAP("Cinturon", tree, bc, up, F, 0.044, 0.006, BLACK, hip, 40, buckle=0, trim=GREY)
    hang = lambda a: -0.030 - 0.022 * math.sin(math.radians(a + 20)) - 0.004 * math.cos(math.radians(a))
    STRAP("Portaherramientas", tree, bc, up, F, 0.036, 0.007, LEATHER, hip, 40, height=hang, buckle=14, trim=ORANGE, off=0.004)
    def at(a, dz, out=0.0):
        t = math.radians(a); o = Vector((math.sin(t), -math.cos(t), 0)); h, *_ = tree.ray_cast(Vector((0, -0.012, 0.955)), o, 0.4); p = Vector((0, -0.012, 0)) + o * ((h - Vector((0, -0.012, 0.955))).length + out); p.z = 0.955 + dz; return frame(p, o, up)
    side = 1 if frame(Vector(), F, up).col[0].x > 0 else -1
    # medidor
    M = at(-58, -0.030, 0.034)
    def meter(P):
        q = np.array([(M.inverted() @ Vector(p))[:] for p in P]); C = flat(len(P), PLASTIC); C = mix(C, ORANGE, smooth(0.0265, 0.0275, np.abs(q[:, 0])) ); f = q[:, 1] > 0.013; x, z = q[:, 0], q[:, 2]
        C[f & (np.abs(x) < 0.020) & (np.abs(z - 0.026) < 0.015)] = rgb(30, 62, 58); C[f & (np.abs(z - 0.029) < 0.003) & (np.abs(x) < 0.013)] = rgb(98, 150, 132); C = mix(C, BLACK, smooth(0.0125, 0.0118, np.hypot(x, z + 0.018)) * f); C[f & (np.abs(x) < 0.0012) & (z > -0.018) & (z < -0.007)] = PLASTIC; return C
    solid("Medidor", lambda f: box("m", M, (0.062, 0.030, 0.110), 0.007, 4 if f else 1), meter, hip, 0.5)
    if True:
        o = PART("Medidor")[1]; only(o); subdivide_simple(o, 4); P = verts(o); paint(o, worn(P, meter(P), 0.7), 0.5)
    solid("MedidorFunda", lambda f: join([box("m", M @ Matrix.Translation((0, -0.010, -0.022)), (0.070, 0.036, 0.070), 0.005, 3 if f else 1), box("m", M @ Matrix.Translation((0, -0.020, 0.045)), (0.030, 0.012, 0.060), 0.003, 2 if f else 1)]), BLACK, hip, 0.8, 0, 0.5)
    # linterna de reserva
    M2 = at(-92, -0.045, 0.030); solid("LinternaFunda", lambda f: lathe("l", M2, [(0.001, -0.072), (0.019, -0.070), (0.021, 0.020), (0.0225, 0.021), (0.0225, 0.030), (0.018, 0.030)], 40 if f else 10), BLACK, hip, 0.8, 0, 0.5)
    solid("LinternaRoja", lambda f: lathe("l", M2, [(0.0165, 0.026), (0.0165, 0.052), (0.0205, 0.060), (0.0205, 0.082), (0.017, 0.084), (0.016, 0.079), (0.001, 0.079)], 40 if f else 10), RED, hip, 0.42)
    # bolsa de herramientas y destornilladores
    M3 = at(62, -0.050, 0.030)
    solid("Funda", lambda f: join([box("p", M3, (0.115, 0.046, 0.120), 0.008, 3 if f else 1), box("p", M3 @ Matrix.Translation((0, 0.026, -0.020)), (0.090, 0.018, 0.070), 0.005, 3 if f else 1)]), lambda P: mix(flat(len(P), BLACK), LEATHER, smooth(0.898, 0.896, P[:, 2])), hip, 0.82, 0, 0.6)
    solid("FundaTapa", lambda f: box("p", M3 @ Matrix.Translation((0, 0.004, 0.050)), (0.119, 0.052, 0.028), 0.006, 3 if f else 1), ORANGE, hip, 0.82, 0, 0.8)
    for i, (x, h, c) in enumerate(((-0.036, 0.050, PLASTIC), (-0.010, 0.040, RED), (0.018, 0.046, YELLOW))):
        T = M3 @ Matrix.Translation((x, 0.004, 0.060)); solid(f"Mango{i}", lambda f: lathe("h", T, [(0.004, 0), (0.005, 0.006), (0.0085, 0.010), (0.0075, h * 0.6), (0.0090, h - 0.004), (0.006, h), (0.001, h)], 24 if f else 7), c, hip, 0.45)
    # mosquetón con llave
    M4 = at(33, -0.075, 0.013); pts = [M4 @ Vector((0.013 * math.cos(t), 0, 0.024 * math.sin(t))) for t in np.linspace(0, 2 * math.pi, 48, endpoint=False)]
    solid("Mosqueton", lambda f: tube("m", pts if f else pts[::4], 0.0032, 12 if f else 5, True), lambda P: mix(flat(len(P), STEEL), ORANGE, smooth(0.868, 0.866, P[:, 2])), hip, 0.4, 0.8)
    # bolsa trasera y rollo de cinta
    M5 = at(200, -0.040, 0.026); solid("BolsaTrasera", lambda f: join([box("p", M5, (0.120, 0.044, 0.090), 0.009, 3 if f else 1), box("p", M5 @ Matrix.Translation((0, 0.004, 0.026)), (0.124, 0.046, 0.042), 0.006, 3 if f else 1)]), lambda P: mix(flat(len(P), BLACK), GREY, smooth(0.918, 0.920, P[:, 2])), hip, 0.82, 0, 0.8)
    M6 = at(146, -0.050, 0.018) @ Matrix.Rotation(math.radians(-90), 4, "X"); solid("Cinta", lambda f: lathe("c", M6, [(0.020, -0.012), (0.036, -0.012), (0.036, 0.012), (0.020, 0.012), (0.020, -0.010)], 48 if f else 14), lambda P: flat(len(P), GREY * 1.2), hip, 0.5)
    # color del jugador: brazos y marca en la espalda
    m, _ = patch("a3", tree, (0, 0.14, 1.325), (0, -1, 0), (0, 0, 1), 0.095, 0.022, 0.0045, 4, 2, 0.002, 0.004); wc(m)
    marco = (0.105, 0.032, 0.0030); plate("MarcaBorde", tree, BLACK, wc, marco, (4, 2), center=(0, 0.14, 1.325), inward=(0, -1, 0), up=(0, 0, 1), bevel=0.002, round_=0.005)
    return m


def subdivide_simple(o, n):
    m = o.modifiers.new("S", "SUBSURF"); m.subdivision_type = "SIMPLE"; m.levels = n; apply_mods(o)
