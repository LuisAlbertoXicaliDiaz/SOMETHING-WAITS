"""Los ocho personajes. Cada función viste el mismo cuerpo común con su cara, ropa y equipo."""
import equipo, ropa
from equipo import *
from pelo import melena

BONE, BLUE, TEAL, NAVY = rgb(166, 163, 152), rgb(98, 128, 146), rgb(40, 122, 124), rgb(66, 80, 98)
WHITE, BROWN, DARK = rgb(172, 170, 162), rgb(58, 42, 34), rgb(46, 42, 42)


def coords(P, J):
    ax = np.abs(P[:, 0]); y, z = P[:, 1], P[:, 2]; M = np.c_[ax, y, z]; a, e, h = [np.array(J["SW_Left" + n]) for n in ("UpperArm", "LowerArm", "Hand")]
    u, v = (e - a) / np.linalg.norm(e - a), (h - e) / np.linalg.norm(h - e); return ax, y, z, (M - a) @ u, (M - e) @ v, (ax > 0.215) & (z > 0.95), y < -0.02


def garment(color, extra, dirt=0.8, rough=0.86):
    """Pintor de prenda: color base, función extra(P, q, C) -> color, relieve; añade suciedad y sombra de pliegues."""
    def f(o, J, H):
        P = verts(o); q = coords(P, J); ax, y, z, s, sl, arm, front = q; C = flat(len(P), color); C, h = extra(P, q, C); h = h + np.zeros(len(P))
        seam = np.maximum(line(s - 0.012 - 0.03 * bell(y, 0.0, 0.05), 0.0030) * (z > 1.25) * (ax > 0.15), line(P[:, 0], 0.0026) * (z > 0.80) * ~front); C = mix(C, C * 0.5, seam)
        C = worn(P, C, dirt); low = 0.5 * smooth(0.50, 0.12, z) + 0.25 * bell(z, 0.53, 0.05) * front; C = mix(C, DIRT, np.clip(dirt * low * (0.5 + 0.8 * fbm(P, 16, 41)), 0, 0.7))
        C = C * (1 + np.clip(H * 55, -0.35, 0.18))[:, None]; paint(o, C, rough, 0, 1.0); return h - 0.0009 * seam
    return f


def look(**k): equipo.LOOK.update(dict(muffs=False, cap=False, beard="no", stubble=0.0, wrinkle=0.0, grey=0.0, rosy=0.6), **k)


def hair_strand(name, pts, radii, color, weight, n=9, comb=1.0, flat_=1.0):
    """Mechón o coleta: tubo de grosor variable con hebras marcadas."""
    P0 = [Vector(p) for p in pts]
    def mk(fine):
        T = np.linspace(0, len(P0) - 1, 70 if fine else 9); na = 90 if fine else n; V = []
        at = lambda t: P0[int(min(t, len(P0) - 1.001))].lerp(P0[int(min(t, len(P0) - 1.001)) + 1], t - int(min(t, len(P0) - 1.001)))
        sm = [sum((at(min(max(t + d, 0), len(P0) - 1)) for d in (-0.6, -0.3, 0, 0.3, 0.6)), Vector()) / 5 for t in T]
        for i, (t, p) in enumerate(zip(T, sm)):
            d = (sm[min(i + 1, len(sm) - 1)] - sm[max(i - 1, 0)]).normalized(); x = Vector((1, 0, 0)); x = (x - d * x.dot(d)).normalized(); w = d.cross(x); r = np.interp(t, range(len(radii)), radii)
            for k in range(na):
                a = 2 * math.pi * k / na; g = 1 + (0.10 * math.sin(a * 13 + 2.2 * math.sin(t * 2.0)) + 0.06 * math.sin(a * 29 + t)) * (1 if fine else 0); V.append(p + (x * math.cos(a) + w * math.sin(a) * flat_) * r * g)
        m = len(T); F = [(i * na + k, i * na + (k + 1) % na, (i + 1) * na + (k + 1) % na, (i + 1) * na + k) for i in range(m - 1) for k in range(na)] + [tuple(range(na)), tuple(range((m - 1) * na, m * na))]
        o = mesh(name, V, F); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
        return o
    hi, lo = mk(True), mk(False); P = verts(hi); s = 1 - np.abs(noise(P * [1, 1, 0.12], 330, 9)); paint(hi, flat(len(P), color) * (0.5 + 0.75 * s)[:, None], 0.55); add(name, hi, lo, "Cabeza"); weight(lo)


head_w = lambda o: rigid(o, "SW_Head")


def glasses(eye, color, w=0.0225, h=0.0145, square=0.65, r=0.0014):
    """Gafas de montura fina; los cristales no se modelan."""
    ex, ey, ez = eye; f = ey - 0.026
    def rim(s, fine):
        n = 48 if fine else 12; p = []
        for i in range(n):
            a = 2 * math.pi * i / n; c, d = math.cos(a), math.sin(a); p.append((s * (ex + 0.001 + w * math.copysign(abs(c) ** square, c)), f + 0.10 * (abs(ex + w * c) - 0.02), ez - 0.003 + h * math.copysign(abs(d) ** square, d)))
        return tube("g", p, r, 10 if fine else 4, True)
    def mk(fine):
        O = [rim(1, fine), rim(-1, fine), tube("g", [(-(ex - w), f, ez), (0, f - 0.003, ez + 0.003), (ex - w, f, ez)], r, 8 if fine else 4)]
        for s in (1, -1): O.append(tube("g", [(s * (ex + w), f + 0.004, ez + 0.002), (s * 0.0685, f + 0.022, ez + 0.003), (s * 0.0785, ey + 0.055, ez + 0.002), (s * 0.0795, ey + 0.092, ez - 0.004)], r, 8 if fine else 4))
        return join(O)
    solid("Gafas", mk, color, head_w, 0.35, 0, 0, "Cabeza", 0.2)


def headband(name, tree, z, tilt, width, color, thick=0.0035, trim=None, buckle=None):
    n = Vector((0, -math.sin(math.radians(tilt)), math.cos(math.radians(tilt)))); STRAP(name, tree, Vector((0, -0.010, z)), n, (0, -1, 0), width, thick, color, head_w, 24, trim=trim, buckle=buckle)


def neck_ring(color, r=0.070, h=0.030, fold=False, gap=14.0, trim=None, inner=None, lift=0.0, flare=0.004, wfun=None, lean=0.30):
    """Cuello de prenda: recto, alto o de camisa (doblado hacia fuera)."""
    prof = [(-0.002, -0.034), (0.002, h * 0.6), (flare, h), (flare + 0.004, h * 1.02), (flare + 0.007, h * 0.92), (0.016, -0.036)] if not fold else [(-0.002, -0.034), (0.002, h * 0.7), (0.004, h), (0.008, h * 1.04), (0.0125, h * 0.86), (0.020, h * 0.10), (0.0215, h * 0.02), (0.018, 0.0)]
    base = prof
    def dense(p, n): t = np.linspace(0, len(p) - 1, n); return list(zip(np.interp(t, range(len(p)), [q[0] for q in p]), np.interp(t, range(len(p)), [q[1] for q in p])))
    def mk(fine):
        na = 280 if fine else 22; V = []; g0 = math.radians(gap); prof = dense(base, 56) if fine else base; last = prof[-1][0]
        for i in range(na + 1):
            a = g0 + (2 * math.pi - 2 * g0) * i / na; near = math.exp(-((min(a, 2 * math.pi - a) - g0) / 0.35) ** 2); s, c = math.sin(a), math.cos(a)
            for k, (off, z) in enumerate(prof):
                tail = smooth(h * 0.25, -0.036, np.array([z]))[0] * (k > len(prof) * 0.6); bk = (0.5 - 0.5 * c) ** 2; off = off + 0.010 * tail * bk; drop = near * 0.020 * float(fold) * (k > len(prof) * 0.7) * smooth(h * 0.4, 0, np.array([z]))[0] + 0.028 * tail * bk; rr = r + off + near * (0.004 if fold else 0.35 * flare); V.append((rr * s, -(rr - 0.002) * c, 1.469 + lean * (-(rr - 0.002) * c) + lift + z - drop))
        m = len(prof); return shade(mesh("Cuello", V, [(i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1) for i in range(na) for j in range(m - 1)]))
    def col(P):
        rad, zz = np.hypot(P[:, 0], P[:, 1]), P[:, 2] - lean * P[:, 1] - 1.469 - lift; C = color(P) if callable(color) else flat(len(P), color)
        if inner is not None: C = mix(C, inner, smooth(0.0012, 0.0002, rad - r - np.interp(zz, [p[1] for p in base[:3]], [p[0] for p in base[:3]]) - 0.35 * flare * np.exp(-((np.minimum(np.arctan2(np.abs(P[:, 0]), -P[:, 1]), 9) - math.radians(gap)) / 0.35) ** 2) * (not fold)))
        return C if trim is None else mix(C, trim, stripe(zz - h * 0.94, 0.006))
    solid("Cuello", mk, col, wfun or (lambda o: set_weights(o, np.c_[1 - 0.4 * smooth(1.47, 1.52, verts(o)[:, 2]), 0.4 * smooth(1.47, 1.52, verts(o)[:, 2])], ["SW_Chest", "SW_Neck"])), 0.86, 0, 1.0)


def skirt(tree, top, bottom, flare, gap, painter, J, thick=0.004, vent=0.0, name="Faldon"):
    """Faldón que rodea la cadera (bata o casaca), abierto por delante si gap > 0. Los muslos lo arrastran."""
    c = Vector((0, -0.005, 0)); g0 = math.radians(gap)
    def mk(fine):
        na, nz = (260, 130) if fine else (30, 8); A = np.linspace(g0, 2 * math.pi - g0, na + 1); Z = np.linspace(top, bottom, nz); R = np.zeros((nz, na + 1))
        for j, z in enumerate(Z):
            for i, a in enumerate(A):
                o = Vector((math.sin(a), -math.cos(a), 0)); hit, *_ = tree.ray_cast(c + Vector((0, 0, z)) + o * 0.29, -o, 0.29); R[j, i] = (hit - c - Vector((0, 0, z))).length if hit else 0.10
        for _ in range(40 if fine else 4): R[:, 1:-1] = np.maximum(R[:, 1:-1], 0.5 * (R[:, :-2] + R[:, 2:]))                       # tela tensa entre las dos piernas
        R = np.maximum.accumulate(R, 0); k = (top - Z)[:, None] / (top - bottom); wave = np.sin(A * 7 + 0.6)[None] * 0.006 * k ** 1.3 + np.sin(A * 13 + 2)[None] * 0.0025 * k ** 1.3
        R = R - 0.003 + 0.0085 * smooth(0, 0.16, k) + flare * k ** 1.2 + wave; out = np.stack([np.sin(A), -np.cos(A)], 1); V, F = [], []
        for side in (0, 1):
            for j in range(nz):
                for i in range(na + 1): r = R[j, i] - (thick if side else 0); V.append((c.x + out[i, 0] * r, c.y + out[i, 1] * r, Z[j]))
        m = na + 1; q = lambda s, j, i: s * nz * m + j * m + i
        for j in range(nz - 1):
            for i in range(na): F += [(q(0, j, i), q(0, j, i + 1), q(0, j + 1, i + 1), q(0, j + 1, i)), (q(1, j, i + 1), q(1, j, i), q(1, j + 1, i), q(1, j + 1, i + 1))]
            for i in ((0, na) if gap else ()): F.append((q(0, j, i), q(0, j + 1, i), q(1, j + 1, i), q(1, j, i)))
        for i in range(na): F.append((q(0, nz - 1, i), q(0, nz - 1, i + 1), q(1, nz - 1, i + 1), q(1, nz - 1, i)))
        o = mesh(name, V, F); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); return shade(o)
    hi, lo = mk(True), mk(False); set_verts(hi, verts(hi) + normals(hi) * (_paint := painter(hi, J, np.zeros(len(hi.data.vertices))))[:, None]); add(name, hi, lo)
    P = verts(lo); k = smooth(0.0, 1.0, np.clip((0.99 - P[:, 2]) / 0.20, 0, 1)) * 0.96; l = smooth(-0.045, 0.045, P[:, 0]); set_weights(lo, np.c_[1 - k, k * l, k * (1 - l)], ["SW_Hips", "SW_LeftUpperLeg", "SW_RightUpperLeg"])


def badge(tree, w, at_=(-0.095, -0.13, 1.335), color=None):
    def f(u, v, P, C):
        C = mix(C, color if color is not None else GREY, smooth(0.80, 0.81, v)); C[(u > 0.10) & (u < 0.42) & (v > 0.18) & (v < 0.70)] = GREY
        hd = np.hypot((u - 0.26) * 0.046, (v - 0.52) * 0.062) < 0.005; sh = np.hypot((u - 0.26) * 0.046, (v - 0.22) * 0.062) < 0.0075; C[hd | (sh & (v > 0.18))] = BLACK
        for k, e in ((0.62, 0.90), (0.48, 0.80), (0.34, 0.86), (0.10, 0.70)): C[(u > (0.50 if k > 0.2 else 0.1)) & (u < e) & (np.abs(v - k) < 0.032)] = BLACK * 1.4
        return C, 0
    plate("Credencial", tree, PLASTIC, w, (0.046, 0.062, 0.005), (2, 2), center=at_, inward=(0.2 * -np.sign(at_[0]), 1, -0.15), up=(0, 0, 1), look=f, rough=0.45, bump=0, bevel=0.003, round_=0.004)


def armband(tc, J, t=0.60, edge=BLACK, w=0.044, bone="UpperArm", nxt="LowerArm"):
    a, b = J["SW_Left" + bone], J["SW_Left" + nxt]; d = (b - a).normalized(); c = a.lerp(b, t); fw = Vector((0, -1, 0)); wu = lambda o: rigid(o, "SW_Left" + bone)
    STRAP("Brazal", tc, c, d, fw, w, 0.0040, edge, wu, 18); mirrored("Brazal"); o = band("a", tc, c, d, fw, w * 0.52, 0.0074, 36, profile=3, sample=w, ease=3)[0]; wu(o); return [o, mirror(o, "a2")]


def backmark(tree, w, z=1.325):
    m, _ = patch("a3", tree, (0, 0.14, z), (0, -1, 0), (0, 0, 1), 0.095, 0.022, 0.0045, 4, 2, 0.002, 0.004); w(m)
    plate("MarcaBorde", tree, BLACK, w, (0.105, 0.032, 0.0030), (4, 2), center=(0, 0.14, z), inward=(0, -1, 0), up=(0, 0, 1), bevel=0.002, round_=0.005); return m


def bare_arm(skin, J, start, tone, sleeve_bone="Lower", hand=True, grime=0.3, end=0.92):
    """Brazo descubierto; con hand, llega hasta los dedos."""
    a, b = (J["SW_LeftLowerArm"], J["SW_LeftHand"]) if sleeve_bone == "Lower" else (J["SW_LeftUpperArm"], J["SW_LeftLowerArm"]); d = (b - a).normalized()
    f = keep_faces(copy(skin, "Antebrazo"), np.array([p.center.x > 0.24 and 0.7 < p.center.z < 1.45 for p in skin.data.polygons])); clip(f, a.lerp(b, start), -d)
    if not hand: d2 = (J["SW_LeftHand"] - J["SW_LeftLowerArm"]).normalized(); clip(f, J["SW_LeftLowerArm"].lerp(J["SW_LeftHand"], end), d2)
    if LOOK.get('makeup'):                                                        # antebrazo de mujer: sin músculo marcado; la mano no se toca
        P0 = verts(f); W, names = weights(f); h = W[:, [i for i, n in enumerate(names) if "Arm" not in n]].sum(1); relax(f, 14, 0.5); k = smooth(0.35, 0.0, h)[:, None]; set_verts(f, P0 * (1 - k) + verts(f) * k)
    hi = subdivide(copy(f, "h"), 4 if hand else 3); P = verts(hi); C = flat(len(P), tone) * (1 + 0.10 * fbm(P, 28, 3))[:, None]; W, names = weights(hi); tip = W[:, [i for i, n in enumerate(names) if n.endswith("3")]].sum(1)
    C = mix(C, tone * [1.0, 0.72, 0.66], 0.5 * smooth(0.5, 0.9, tip)); C = mix(C, DIRT, grime * smooth(0.1, 0.6, fbm(P, 20, 33))); set_verts(hi, P + normals(hi) * ((0.00012 if LOOK.get('makeup') else 0.0004) * noise(P, 240, 6))[:, None]); paint(hi, C, 0.55, 0, 0.3)
    add("Antebrazo", hi, decimate(copy(f, "l"), 1500 if hand else 230), "Cabeza"); bpy.data.objects.remove(f); mirrored("Antebrazo")


def gloves(skin, J, color, palm=None, fingerless=None, start=0.86, cuff=None, trim=None, knuckle=None):
    a, b = J["SW_LeftLowerArm"], J["SW_LeftHand"]; d = (b - a).normalized(); fw = Vector((0, -1, 0))
    g = keep_faces(copy(skin, "Guante"), np.array([p.center.x > 0.36 and 0.7 < p.center.z < 1.32 for p in skin.data.polygons])); clip(g, a.lerp(b, start), -d); relax(g, 1, 0.3); set_verts(g, verts(g) + normals(g) * 0.0025)
    hi = subdivide(copy(g, "h"), 4); P, N = verts(hi), normals(hi); s = (P - np.array(b)) @ np.array(d); W, names = weights(hi); ix = lambda e: W[:, [i for i, n in enumerate(names) if n[-1] == e]].sum(1); tip = ix("3") + (ix("2") if fingerless is not None else 0)
    C = flat(len(P), color); r = 1 - np.abs(noise(P * [1, 0.5, 1], 60, 14)); h = 0.0011 * r * r
    if fingerless is not None: k = smooth(0.45, 0.55, tip); C = mix(C, fingerless, k); h = h * (1 - k) - 0.0022 * k
    set_verts(hi, P + N * h[:, None]); paint(hi, worn(P, C, 0.8), 0.75, 0, 0.6); add("Guante", hi, decimate(copy(g, "l"), 1400)); bpy.data.objects.remove(g); mirrored("Guante")
    if cuff is not None:
        STRAP("Puno", bvh(PART("Guante")[1]), a.lerp(b, start + 0.095), d, fw, 0.038, 0.0050, cuff, lambda o: rigid(o, "SW_LeftLowerArm"), 16, trim=trim); mirrored("Puno")


def cuff(tc, J, t, color, trim=None, w=0.034, bone="LowerArm", nxt="Hand", thick=0.0045, name="Dobladillo"):
    a, b = J["SW_Left" + bone], J["SW_Left" + nxt]; STRAP(name, tc, a.lerp(b, t), (b - a).normalized(), (0, -1, 0), w, thick, color, lambda o: rigid(o, "SW_Left" + bone), 16, trim=trim); mirrored(name)


class Belt:
    """Cinturón y sitio donde colgar cosas."""
    def __init__(s, tree, color, trim=None, width=0.042, metal=STEEL, buckle=0, off=0.0, z=0.985):
        s.t = tree; s.hip = lambda o: rigid(o, "SW_Hips"); STRAP("Cinturon", tree, Vector((0, -0.012, z)), (0, 0, 1), (0, -1, 0), width, 0.006, color, s.hip, 40, buckle=buckle, trim=trim, metal=metal, off=off, outer=True)
    def at(s, a, dz, out=0.0):
        t = math.radians(a); o = Vector((math.sin(t), -math.cos(t), 0)); c = Vector((0, -0.012, 0.955)); h = outer_hit(s.t, c, o); p = Vector((0, -0.012, 0)) + o * ((h - c).length + out); p.z = 0.955 + dz; return frame(p, o, (0, 0, 1))
    def pouch(s, name, a, dz, size, color, flap=None, fh=0.35):
        M = s.at(a, dz, size[1] * 0.60); W, D, H = size; k = lambda f: 3 if f else 1
        solid(name, lambda f: box("p", M, size, min(size) * 0.18, k(f)), color, s.hip, 0.82, 0, 0.7)
        solid(name + "Tapa", lambda f: box("p", M @ Matrix.Translation((0, 0.003, H * (0.5 - fh / 2) + 0.002)), (W + 0.005, D + 0.005, H * fh), min(size) * 0.14, k(f)), flap if flap is not None else color * 1.3, s.hip, 0.82, 0, 0.7)
        solid(name + "Broche", lambda f: box("p", M @ Matrix.Translation((0, D / 2 + 0.006, H * (0.5 - fh) + 0.004)), (0.018, 0.006, 0.016), 0.002, k(f)), STEEL * 0.8, s.hip, 0.45, 0.8)
    def device(s, name, a, dz, size, body, screen, accent):
        M = s.at(a, dz, size[1] * 0.75); I = np.array(M.inverted()); W, D, H = size
        def col(P):
            q = np.c_[P, np.ones(len(P))] @ I.T; x, y, z = q[:, 0], q[:, 1], q[:, 2]; f = y > D * 0.40; C = flat(len(P), body); C = mix(C, accent, smooth(W * 0.43, W * 0.45, np.abs(x)))
            sc = f & (np.abs(x) < W * 0.34) & (z > 0.02 * H) & (z < 0.40 * H); C[sc] = screen; C[sc & (np.abs(z - H * (0.2 + 0.08 * np.sin(x * 420))) < H * 0.02)] = screen * 3 + 0.03
            for i in (-1, 0, 1): C[f & (np.hypot(x - i * W * 0.24, z + H * 0.16) < W * 0.075)] = accent; C[f & (np.hypot(x - i * W * 0.24, z + H * 0.31) < W * 0.075)] = BLACK
            return C
        solid(name, lambda f: box("m", M, size, 0.005, 3 if f else 1), body, s.hip, 0.5); o = PART(name)[1]; subdivide_simple(o, 3); P = verts(o); paint(o, worn(P, col(P), 0.6), 0.45); return M


# =====================================================================================================================
def tecnico(b):
    LOOK.update(beard='no', stubble=0.75, rosy=1.5, skin=rgb(186, 128, 104), hair=rgb(70, 64, 58), iris=rgb(74, 54, 36), brow=(1.0, 0.0), short=(0.006, 0.011), sweep=(0.0, 0.6, -0.6)); mid = build_coverall(b.skin, b.J); full, eye = head(b.skin, b.eyes, b.brows, b.J); t = bvh(full); cap(t); muffs(eye); collar(t); acc = arms(b.skin, b.J); boots(b.J); acc.append(gear(b.J)); return acc, [mid, full]


def medico(b):
    """Uniforme sanitario azul grisáceo, cabello largo en coleta, fonendo y botiquín en bandolera."""
    J = b.J; tone = rgb(204, 156, 134); hc = rgb(94, 70, 52)
    look(skin=tone, hair=hc, lip=rgb(182, 88, 88), lips=0.88, iris=rgb(92, 118, 106), brow=(1.18, 0.0012), arch=0.016, pore=0.3, makeup=True, neck=False, skin_r=0.118, sunk=-0.0004, rosy=0.55, comb=[1.0, 0.18, 0.55], edge=0.4,
         face=dict(jaw=-0.3, chin=0.0, papada=-0.2, alae=-0.3, tip=0, bridge=-0.2, brow=-0.7, bags=0, cheek=-0.2, mouth=-0.9, thin=-0.3, cheekbone=0.8, eye=0.34, soft=0.9, lipfull=1.25, slim=0.08, lipopen=1),
         cut=lambda ax, y, z, x: 0.0015 + 0.004 * smooth(0.03, 0.09, z))
    ropa.CFG.update(arm=("Upper", 0.80), leg="libre", relax=7, inflate=0.011, legs=0.010, belly=0.0, blouse=0.0, folds=0.75, neck=0.084, clamp=False)
    def top(P, q, C):
        ax, y, z, s, sl, arm, front = q; v = 1.352 + 1.35 * ax - z; inside = smooth(-0.0026, 0.0026, -v) * front * (z > 1.33) * (ax < 0.095)
        hem = line(v - 0.010, 0.017) * front * (z > 1.32) * (ax < 0.10); C = mix(C, C * 0.72, hem); C = mix(C, tone, inside); C = mix(C, C * 0.45, line(v - 0.0185, 0.0018) * front * (z > 1.32) * (ax < 0.10))
        C = mix(C, BLUE * 0.72, line(s - 0.193, 0.022) * arm); side = line(y - 0.004, 0.0030) * (ax > 0.09) * (z < 0.95); return mix(C, C * 0.6, side), 0.0016 * hem - 0.004 * inside
    mid = build_coverall(b.skin, J, painter=garment(BLUE, top, 0.55)); tr = bvh(mid)
    def low(P, q, C): z = q[2]; return mix(mix(C, C * 0.72, smooth(0.872, 0.870, z)), C * 0.5, line(z - 0.872, 0.002)), 0 * z
    skirt(tr, 1.06, 0.850, 0.010, 0, garment(BLUE, low, 0.55), J, thick=0.003, name="Casaca")
    full, eye = head(b.skin, b.eyes, b.brows, J); t = bvh(full); ex, ey, ez = eye
    melena("Melena", [t, tr], full, eye, hc, part=-0.022, count=235, length=(0.44, 0.60), width=0.0120, wave=0.0028, curl=0.30, lift=(0.002, 0.014), gravity=0.17, seed=5, floor=1.17, tips=rgb(178, 146, 108), puff=0.006, baby=0)
    for o in PART("Cabeza")[1:3]: q = np.array([f.center for f in o.data.polygons]); keep_faces(o, (np.hypot(q[:, 0], q[:, 1]) < 0.104) | (q[:, 2] > 1.50))      # la piel no asoma por el hombro
    cuff(tr, J, 0.750, BLUE * 0.75, None, 0.022, "UpperArm", "LowerArm", 0.0035, "Vuelta"); bare_arm(b.skin, J, 0.60, tone, "Upper", True, 0.05); wc = lambda o: weights_from(o, mid, tr, True); badge(tr, wc, (-0.088, -0.13, 1.255), TEAL)
    # fonendoscopio sobre los hombros
    def front(x, z): h, *_ = tr.ray_cast(Vector((x, -0.45, z)), Vector((0, 1, 0)), 0.6); return Vector((x, (h.y if h else -0.08) - 0.007, z))
    ring = [Vector((0.076 * math.sin(a), 0.004 - 0.074 * math.cos(a), 1.488 - 0.026 * math.cos(a))) for a in np.linspace(math.radians(62), math.radians(298), 13)]
    P = [front(0.045, 1.245), front(0.062, 1.30), front(0.078, 1.36), front(0.083, 1.415)] + ring + [front(-0.083, 1.415), front(-0.080, 1.36), front(-0.068, 1.30), front(-0.060, 1.235), front(-0.058, 1.19)]
    solid("Fonendo", lambda f: tube("f", P, 0.0042, 12 if f else 5), rgb(44, 54, 60), lambda o: weights_from(o, mid, tr), 0.45); M = frame(front(-0.058, 1.178) + Vector((0, -0.002, 0)), (0, -1, 0), (0, 0, 1)) @ Matrix.Rotation(math.radians(-90), 4, "X")
    solid("Campana", lambda f: lathe("c", M, [(0.001, -0.006), (0.019, -0.006), (0.021, 0.0), (0.017, 0.006), (0.001, 0.008)], 48 if f else 12), STEEL, wc, 0.3, 1.0)
    # botiquín con símbolo propio: cruz clara sobre verde azulado
    belt = Belt(bvh(PART("Casaca")[2]), rgb(60, 70, 76), None, 0.030, buckle=10); M = belt.at(72, -0.075, 0.042); I = np.array(M.inverted())
    def cross(P): q = np.c_[P, np.ones(len(P))] @ I.T; x, y, z = q[:, 0], q[:, 1], q[:, 2] + 0.018; k = (np.maximum(np.abs(x), np.abs(z)) < 0.024) & (np.minimum(np.abs(x), np.abs(z)) < 0.0085) & (y > 0.02); C = flat(len(P), BONE * 0.95); C = mix(C, TEAL, smooth(0.0335, 0.0325, np.hypot(x, z)) * (y > 0.02)); C[k] = WHITE; return C
    solid("Botiquin", lambda f: box("b", M, (0.165, 0.070, 0.125), 0.014, 4 if f else 1), BONE, belt.hip, 0.8, 0, 0.7); o = PART("Botiquin")[1]; subdivide_simple(o, 3); P = verts(o); paint(o, worn(P, cross(P), 0.8), 0.8, 0, 0.6)
    solid("BotiquinTapa", lambda f: box("b", M @ Matrix.Translation((0, 0.002, 0.047)), (0.170, 0.075, 0.036), 0.011, 3 if f else 1), TEAL, belt.hip, 0.8, 0, 0.7)
    n = Vector((0.50, 0, 0.27)); full_t = bvh(join([copy(mid, "u"), copy(PART("Casaca")[1], "v")])); STRAP("Bandolera", full_t, Vector((0.045, -0.010, 1.185)), n, (0, -1, 0), 0.030, 0.0045, rgb(60, 70, 76), lambda o: weights_from(o, mid, tr), 40, outer=0.42, hug=True, off=0.005); bpy.data.objects.remove(bpy.data.objects["u"])
    belt.pouch("Estuche", -62, -0.050, (0.080, 0.032, 0.085), rgb(60, 70, 76), TEAL)
    ropa.BOOTS.update(main=BONE * 0.95, toe=BONE * 0.8, tongue=BONE * 0.7, line=TEAL, top=0.118, width=0.88, sole=rgb(120, 120, 114)); boots(J)
    acc = armband(tr, J, 0.50, rgb(50, 60, 66), 0.036); acc.append(backmark(tr, wc)); return acc, [mid, full]


def investigador(b):
    """Bata gris hueso sobre camisa de cuadros y corbata, gafas, analizador y tubos de muestras."""
    J = b.J; tone = rgb(194, 152, 132); hc = rgb(58, 44, 36); coat = BONE * 1.03; pants = rgb(58, 50, 46)
    look(nape=coat, short=(0.012, 0.022), sweep=(0.0, 1.0, 0.1), high=0.013, arch=-0.030, skin=tone, hair=hc, grey=0.45, wrinkle=0.85, stubble=0.30, brow=(0.8, 0.0), iris=rgb(70, 78, 82), comb=[1.0, 0.14, 0.5], lips=0.35,
         face=dict(jaw=0.1, chin=1.4, papada=-0.6, alae=0.1, tip=-0.4, bridge=1.5, brow=0.5, bags=1.0, cheek=-0.8, mouth=1.0, thin=1.3, nose=1.0, wide=-0.050, long=0.055, cheekbone=1.3),
         cut=lambda ax, y, z, x: 0.0015 + 0.005 * smooth(0.035, 0.085, z))
    ropa.CFG.update(arm=("Lower", 0.90), leg="libre", relax=12, inflate=0.013, legs=0.006, belly=0.004, blouse=0.0, folds=0.8, neck=0.078)
    def shirt(P): u, v = np.abs((P[:, 0] / 0.011) % 1 - 0.5), np.abs((P[:, 2] / 0.011) % 1 - 0.5); a = (u < 0.24).astype(float) + (v < 0.24); return mix(flat(len(P), rgb(172, 166, 140)), rgb(142, 108, 34), a * 0.5)
    def cut(P, q, C):
        ax, y, z, s, sl, arm, front = q; f = front & (z > 0.95) & ~arm; v = ax - np.interp(z, (1.16, 1.24, 1.34, 1.46), (0.0, 0.024, 0.044, 0.062)); ins = smooth(0.0044, -0.0044, v) * f * (z > 1.16)
        lap = f * (z > 1.165) * smooth(-0.001, 0.007, v) * smooth(0.0044, -0.0044, v - np.interp(z, (1.165, 1.30, 1.345, 1.35, 1.46), (0.002, 0.046, 0.054, 0.034, 0.040)))
        C = mix(C, shirt(P), ins); tw = np.interp(z, (1.10, 1.30, 1.415, 1.42, 1.45), (0.034, 0.026, 0.013, 0.019, 0.016)); tie_ = smooth(0.001, -0.001, ax - tw) * ins; C = mix(C, rgb(40, 44, 40) * (1 + 0.5 * (np.sin((P[:, 0] + z) * 420) > 0.6))[:, None], tie_)
        C = mix(C, C * 0.55, line(lap - 0.5, 0.45) * f + line(P[:, 0] - 0.012, 0.002) * f * (z < 1.165)); bt = np.zeros(len(P))
        for k in (1.135, 1.045): bt = np.maximum(bt, smooth(0.0068, 0.006, np.hypot(P[:, 0] + 0.004, z - k)) * f)
        C = mix(C, rgb(120, 116, 104), bt); leg = smooth(0.952, 0.950, z) * ~arm; C = mix(C, pants, leg); return C, 0.0035 * lap - 0.004 * ins + 0.005 * tie_ + 0.002 * bt - 0.0035 * leg
    mid = build_coverall(b.skin, J, painter=garment(coat, cut, 0.6)); tr = bvh(mid)
    def low(P, q, C): ax, y, z = q[:3]; return mix(C, C * 0.55, line(z - 0.655, 0.0018)), -0.001 * line(z - 0.655, 0.003)
    skirt(tr, 1.040, 0.635, 0.030, 9, garment(coat, low, 0.8), J); sk = PART("Faldon")[2]; ts = bvh(sk); full, eye = head(b.skin, b.eyes, b.brows, J); glasses(eye, rgb(74, 38, 28), 0.0225, 0.0135, 0.55, 0.0016)
    neck_ring(shirt, 0.0690, 0.034, True, 9, inner=rgb(150, 142, 112)); h = tr.ray_cast(Vector((0, -0.4, 1.428)), Vector((0, 1, 0)), 0.6)[0]; M = frame(h + Vector((0, -0.006, 0.006)), (0, -1, 0.25), (0, 0, 1))
    solid("Nudo", lambda f: lathe("n", M @ Matrix.Diagonal((1.15, 0.62, 1, 1)), [(0.001, -0.020), (0.0105, -0.019), (0.0165, 0.012), (0.0140, 0.018), (0.001, 0.019)], 40 if f else 8), rgb(44, 48, 44), lambda o: weights_from(o, mid, tr, True), 0.8); wc = lambda o: weights_from(o, mid, tr, True); wk = lambda o: weights_from(o, sk, ts, True)
    dm = (0.092, 0.100, 0.006); plate("BolsilloPecho", tr, coat, wc, dm, (3, 3), center=(0.098, -0.13, 1.262), inward=(-0.25, 1, 0), up=(0, 0, 1), look=stitched(dm)); badge(tr, wc, (-0.096, -0.13, 1.275), rgb(142, 108, 34))
    for i, (x, c) in enumerate(((0.084, rgb(40, 74, 104)), (0.098, BLACK), (0.112, RED))):
        h, *_ = tr.ray_cast(Vector((x, -0.4, 1.312)), Vector((0, 1, 0)), 0.6); M = frame(h + Vector((0, -0.007, 0)), (0, -1, 0), (0, 0, 1)); solid(f"Boligrafo{i}", lambda f: lathe("b", M, [(0.001, -0.02), (0.0038, -0.02), (0.0038, 0.022), (0.001, 0.024)], 20 if f else 6), c, wc, 0.4)
    for s in (1, -1): dm = (0.150, 0.150, 0.007); plate("BolsilloFaldon" + "ID"[s < 0], ts, coat, wk, dm, (4, 3), center=(0.125 * s, -0.10, 0.800), inward=(-0.75 * s, 1, 0), up=(0, 0, 1), look=stitched(dm))
    full_t = bvh(join([copy(mid, "u"), copy(sk, "v")])); bpy.data.objects.remove(bpy.data.objects["u"]); belt = Belt(full_t, LEATHER, None, 0.034, off=0.002)
    belt.device("Analizador", 52, -0.030, (0.088, 0.036, 0.125), GREY * 1.2, rgb(28, 60, 50), rgb(142, 108, 34)); belt.pouch("Muestras", -58, -0.035, (0.095, 0.040, 0.080), LEATHER * 1.1)
    for i in range(3):
        M = belt.at(-58, 0.018, 0.024) @ Matrix.Translation(((i - 1) * 0.026, 0, 0)); solid(f"Tubo{i}", lambda f: lathe("t", M, [(0.001, -0.02), (0.0078, -0.018), (0.0078, 0.018), (0.0092, 0.019), (0.0092, 0.030), (0.001, 0.031)], 24 if f else 8), lambda P: mix(flat(len(P), rgb(120, 134, 128)), (RED, rgb(142, 108, 34), TEAL)[i], smooth(0.991, 0.992, P[:, 2])), belt.hip, 0.3)
    cuff(tr, J, 0.79, coat * 0.96, None, 0.026); bare_arm(b.skin, J, 0.82, tone, "Lower", True, 0.12)
    ropa.BOOTS.update(main=rgb(58, 38, 30), toe=rgb(52, 34, 27), tongue=rgb(48, 32, 26), line=rgb(40, 30, 26), top=0.120, width=0.90, sole=rgb(34, 30, 28), shine=0.42); boots(J)
    acc = armband(tr, J, 0.62, rgb(70, 72, 70)); acc.append(backmark(tr, wc)); return acc, [mid, full]


def explorador(b):
    """Overol gris, chaleco funcional con cinta reflectante, protecciones en brazos, frontal y equipo de exploración."""
    J = b.J; tone = rgb(112, 74, 54); hc = rgb(26, 21, 20); suit = rgb(122, 123, 121); vest = rgb(56, 62, 56); OCHRE = rgb(166, 118, 36)
    look(beard="barba", nape=suit, short=(0.004, 0.008), sweep=(0.1, -0.5, 0.2), skin=tone, hair=hc, lip=rgb(116, 66, 56), grey=0.0, wrinkle=0.35, stubble=0.0, brow=(1.0, 0.0036), iris=rgb(52, 36, 24), lips=0.4, comb=[1.0, 0.3, 0.6],
         face=dict(jaw=1.7, chin=-0.6, papada=0.2, alae=1.8, tip=1.2, bridge=1.9, brow=1.5, bags=0.5, cheek=0.3, mouth=0.6, thin=0.4, wide=0.045, long=-0.030, cheekbone=0.8),
         cut=lambda ax, y, z, x: 0.0020 + 0.009 * smooth(0.045, 0.09, z) + 0.005 * bell(y, 0.01, 0.03) * smooth(0.05, 0.07, z))
    ropa.CFG.update(arm=("Lower", 0.90), belly=0.004, inflate=0.016)
    def suit_(P, q, C):
        ax, y, z, s, sl, arm, front = q; k = smooth(0.0, 0.002, 0.028 - np.abs(y + 0.004)) * (ax > 0.115) * (z < 0.93) * ~arm; C = mix(C, suit * 0.62, k); p = np.minimum(np.abs(z - 0.53) < 0.10, front); C = mix(C, suit * 0.7, line(np.abs(z - 0.60) - 0.0, 0.002) * front * (z < 0.9)); return mix(C, C * 0.5, line(P[:, 0], 0.003) * front * (z > 0.85)), 0
    mid = build_coverall(b.skin, J, painter=garment(suit, suit_, 0.9)); tr = bvh(mid)
    # chaleco
    def shell(level, off):
        o = copy(mid, "Chaleco"); q = coords(np.array([p.center for p in o.data.polygons]), J); ax, y, z, s = q[:4]; r = np.hypot(ax, y + 0.0); keep_faces(o, (z > 1.000) & (ax < np.interp(z, (1.20, 1.26, 1.31, 1.40), (0.215, 0.190, 0.160, 0.150))) & ~((y < 0) & (z > 1.385 + 0.9 * np.maximum(ax - 0.05, 0))) & (r > 0.076)); smooth_border(o, 25)
        bm = bmesh.new(); bm.from_mesh(o.data); E = np.array([v.co[:] for v in bm.verts if v.is_boundary]); bm.free(); P = verts(o); near = np.sqrt(((P[:, None] - E[None]) ** 2).sum(2)).min(1)
        set_verts(o, P + normals(o) * (off * (0.30 + 0.70 * smooth(0.0, 0.030, near)))[:, None]); return subdivide(o, level)
    hi, lo = shell(4, 0.013), shell(0, 0.013); P = verts(hi); ax, y, z, s, sl, arm, front = coords(P, J); C = flat(len(P), vest); C = mix(C, OCHRE, stripe(z - 1.120, 0.034)); C = mix(C, rgb(168, 168, 160), stripe(z - 1.120, 0.022)); C = mix(C, BLACK, stripe(P[:, 0], 0.007) * front)
    st = line(np.abs(z - 1.120) - 0.022, 0.002); C = mix(C, C * 0.5, st); set_verts(hi, P + normals(hi) * (0.0015 * line(z - 1.120, 0.050) + 0.003 * line(P[:, 0], 0.012) * front + 0.0014 * fbm(P, 24, 9))[:, None]); paint(hi, worn(P, C, 0.9), 0.85, 0, 1.0); add("Chaleco", hi, decimate(lo, 2600))
    tv = bvh(PART("Chaleco")[1]); wv = lambda o: weights_from(o, mid, tr, True)
    for s in (1, -1):
        n = "ID"[s < 0]
        for k, (z0, h, d) in enumerate(((1.300, 0.085, 0.020), (1.050, 0.095, 0.030))):
            dm = (0.100, h, d); c = (0.095 * s, -0.14, z0); inn = (-0.28 * s, 1, 0); plate(f"BolsaChaleco{n}{k}", tv, vest * 0.85, wv, dm, (3, 3), center=c, inward=inn, up=(0, 0, 1), look=stitched(dm), bevel=0.010, round_=0.010, sink=0.012); f = (0.106, 0.034, d + 0.005)
            plate(f"TapaChaleco{n}{k}", tv, vest * 1.25, wv, f, (3, 2), center=(c[0], c[1], z0 + h * 0.36), inward=inn, up=(0, 0, 1), look=stitched(f), bevel=0.007, round_=0.008, sink=0.012)
    badge(tv, wv, (0.098, -0.15, 1.225), OCHRE)
    neck_ring(suit * 0.9, 0.073, 0.036, True, 16, inner=SHIRT); full, eye = head(b.skin, b.eyes, b.brows, J); th = bvh(full)
    # frontal
    headband("Cinta", th, 1.696, -8, 0.024, BLACK, 0.004, OCHRE); h, *_ = th.ray_cast(Vector((0, -0.4, 1.708)), Vector((0, 1, 0)), 0.6); M = frame(h + Vector((0, -0.012, 0)), (0, 0, 1), (0, -1, 0.12)); solid("FrontalBase", lambda f: box("f", M, (0.052, 0.030, 0.016), 0.004, 3 if f else 1), GREY, head_w, 0.6)
    solid("Frontal", lambda f: lathe("f", M, [(0.017, 0.004), (0.019, 0.018), (0.0195, 0.024), (0.0165, 0.025), (0.015, 0.021), (0.001, 0.020)], 48 if f else 12), lambda P: mix(flat(len(P), BLACK), rgb(176, 172, 150), (np.hypot(P[:, 0], P[:, 2] - M.translation.z) < 0.0152).astype(float)), head_w, 0.35)
    # protecciones: codera y placa de antebrazo
    a, e, hnd = J["SW_LeftUpperArm"], J["SW_LeftLowerArm"], J["SW_LeftHand"]; d = (hnd - e).normalized(); out = Vector((0.80, 0.25, 0.62)); out = (out - d * out.dot(d)).normalized(); wl = lambda o: rigid(o, "SW_LeftLowerArm")
    def guard(u, v, P, C): e_ = np.maximum(np.abs(u - 0.5), np.abs(v - 0.5)); C = mix(C, OCHRE, line(np.abs(u - 0.5) - 0.20, 0.03)); return C, 0.0025 * smooth(0.44, 0.40, e_) - 0.002 * line(v - 0.5, 0.03)
    plate("PlacaBrazo", tr, GREY, wl, (0.088, 0.125, 0.012), (5, 3), center=e.lerp(hnd, 0.50) + out * 0.05, inward=-out, up=d, look=guard, bevel=0.010, round_=0.020, sink=0.014, reach=0.16, rough=0.55, bump=0.2)
    el = Vector((0.35, 0.90, 0.15)); plate("Codera", tr, GREY * 0.9, lambda o: weights_from(o, mid, tr, True), (0.090, 0.110, 0.016), (4, 4), center=e + Vector((0.01, 0.05, 0.0)), inward=-el, up=d, look=guard, bevel=0.016, round_=0.040, sink=0.016, reach=0.16, rough=0.6, bump=0.2); mirrored("PlacaBrazo"); mirrored("Codera")
    for i, t in enumerate((0.28, 0.72)): cuff(tr, J, t, BLACK, None, 0.018, name=f"CorreaBrazo{i}", thick=0.0035)
    gloves(b.skin, J, rgb(62, 60, 56), start=0.84, cuff=GREY, trim=OCHRE); belt = Belt(tr, BLACK, None, 0.044); belt.pouch("BolsaA", 58, -0.040, (0.105, 0.046, 0.100), vest, vest * 1.3); belt.pouch("BolsaB", -62, -0.040, (0.085, 0.040, 0.090), vest, vest * 1.3)
    M = belt.at(-100, -0.060, 0.030)
    solid("Cuerda", lambda f: join([tube("c", [M @ Vector(((0.040 + 0.004 * (k % 2)) * math.cos(t), (k - 1.5) * 0.010, 0.062 * math.sin(t))) for t in np.linspace(0, 2 * math.pi, 40 if f else 12, endpoint=False)], 0.0056, 10 if f else 4, True) for k in range(4)]), lambda P: mix(flat(len(P), OCHRE), BLACK, (np.sin((P[:, 2] + P[:, 1]) * 900) > 0.6) * 0.7), belt.hip, 0.8, 0, 0.8)
    belt.device("Detector", 24, -0.050, (0.060, 0.030, 0.095), GREY * 1.2, rgb(60, 50, 20), OCHRE)
    for s in (1, -1):
        w = lambda o, s=s: weights_from(o, mid, tr); kd = (0.120, 0.165, 0.015); plate("Rodillera" + "ID"[s < 0], tr, GREY * 0.9, w, kd, (6, 7), center=(0.111 * s, -0.10, 0.520), inward=(-0.12 * s, 1, 0), up=(0, 0, 1), look=lambda u, v, P, C: (mix(C, C * 0.5, line(np.abs(v - 0.5) - 0.18, 0.02)), -0.002 * line(np.abs(v - 0.5) - 0.18, 0.03)), bevel=0.016, round_=0.045, taper=0.12, sink=0.014, bump=0.2, rough=0.6)
        dm = (0.125, 0.150, 0.016); plate("BolsaPierna" + "ID"[s < 0], tr, suit * 0.85, lambda o, s=s: rigid(o, f"SW_{'Left' if s > 0 else 'Right'}UpperLeg"), dm, (3, 3), center=(0.185 * s, -0.045, 0.730), inward=(-1 * s, 0.5, 0), up=(0, 0, 1), look=stitched(dm), bevel=0.010, round_=0.010, sink=0.014)
    # mochila corta
    yb = tv.ray_cast(Vector((0, 0.4, 1.28)), Vector((0, -1, 0)), 0.6)[0].y; M = frame(Vector((0, yb + 0.046, 1.235)), (0, 1, 0), (0, 0, 1)); wb = lambda o: rigid(o, "SW_Chest"); solid("Mochila", lambda f: join([box("m", M, (0.235, 0.105, 0.290), 0.028, 4 if f else 1), box("m", M @ Matrix.Translation((0, 0.055, -0.050)), (0.180, 0.045, 0.140), 0.016, 3 if f else 1)]), lambda P: mix(flat(len(P), vest * 0.95), BLACK, line(np.abs(P[:, 0]) - 0.070, 0.022)), wb, 0.85, 0, 1.0)
    solid("Esterilla", lambda f: lathe("e", frame(Vector((0, yb + 0.050, 1.408)), (0, 1, 0), (1, 0, 0)), [(0.001, -0.135), (0.034, -0.133), (0.036, 0.0), (0.034, 0.133), (0.001, 0.135)], 48 if f else 10), lambda P: mix(flat(len(P), OCHRE * 0.8), BLACK, line(np.abs(P[:, 0]) - 0.080, 0.016)), wb, 0.9, 0, 0.8)
    acc = armband(tr, J, 0.56, BLACK); m, _ = patch("a3", bvh(PART("Mochila")[1]), (0, 0.24, 1.325), (0, -1, 0), (0, 0, 1), 0.095, 0.022, 0.004, 3, 2, 0.002, 0.004); wb(m); acc.append(m)
    ropa.BOOTS.update(main=rgb(78, 70, 60), toe=rgb(56, 52, 48), line=rgb(48, 46, 42)); boots(J); return acc, [mid, full]


def comunicador(b):
    """Traje gris hueso y gris con toques turquesa, cuello alto, auriculares con micrófono, gafas y radio a la espalda."""
    J = b.J; tone = rgb(150, 102, 78); hc = rgb(26, 23, 24); suit = BONE
    look(nape=suit, skin=tone, hair=hc, lip=rgb(142, 68, 62), lips=0.8, iris=rgb(48, 32, 22), brow=(1.0, 0.0008), rosy=0.4, arch=0.013, fine=True, pore=0.35, makeup=True, muffs=True, muff=TEAL, sunk=-0.0004, comb=[0.8, 0.22, 0.6], edge=1.2,
         face=dict(jaw=-0.6, chin=0.0, papada=-0.3, alae=0.1, tip=0.2, bridge=0.0, brow=-0.8, bags=0, cheek=-0.4, mouth=-0.8, thin=-0.8, wide=0.022, long=-0.015, cheekbone=1.4, eye=0.24, soft=0.75, lipfull=1.2, slim=0.09),
         cut=lambda ax, y, z, x: 0.0015 + 0.005 * smooth(0.03, 0.09, z))
    ropa.CFG.update(arm=("Lower", 0.86), relax=9, inflate=0.017, legs=0.014, belly=0.0, blouse=0.8, folds=1.15, neck=0.064)
    def suit_(P, q, C):
        ax, y, z, s, sl, arm, front = q; x = P[:, 0]; t = np.zeros(len(P)); g = np.zeros(len(P))
        g = np.maximum(g, smooth(0.002, -0.002, np.abs(y + 0.02) - 0.045 * smooth(1.32, 1.20, z) + 0.003) * (ax > 0.09) * (z > 1.0) * (z < 1.32) * ~arm); g = np.maximum(g, smooth(0.115, 0.118, s) * smooth(0.205, 0.202, s) * arm); t = np.maximum(t, line(sl - 0.055, 0.050) * arm * (sl > 0))
        g = np.maximum(g, smooth(0.0, 0.002, 0.030 - np.abs(y)) * (ax > 0.115) * (z < 0.94) * ~arm); C = mix(C, GREY * 1.35, g); C = mix(C, TEAL, t); e = np.maximum(line(g - 0.5, 0.45), line(t - 0.5, 0.45)); C = mix(C, C * 0.5, e)
        return mix(C, BLACK, line(x, 0.004) * front * (z > 0.98)), 0.0015 * np.maximum(g, t)
    mid = build_coverall(b.skin, J, painter=garment(suit, suit_, 1.0)); tr = bvh(mid); wc = lambda o: weights_from(o, mid, tr, True)
    full, eye = head(b.skin, b.eyes, b.brows, J); th = bvh(full); ex, ey, ez = eye; muffs(eye)
    solid("Diadema", lambda f: band("d", th, Vector((0, 0.0, 1.64)), (0, 1, 0.05), (0, 0, 1), 0.026, 0.009, 60 if f else 16, a0=-82, a1=82, profile=5, off=0.0175)[0], lambda P: mix(flat(len(P), BONE), TEAL, line(P[:, 1], 0.009)), head_w, 0.55)
    solid("Microfono", lambda f: join([tube("m", [(0.092, -0.020, 1.602), (0.090, ey + 0.030, ez - 0.055), (0.066, ey - 0.012, ez - 0.077), (0.038, ey - 0.034, ez - 0.080)], 0.0026, 10 if f else 5), lathe("m", frame(Vector((0.032, ey - 0.037, ez - 0.080)), (0, -1, 0), (-0.9, -0.4, 0)), [(0.001, -0.010), (0.0062, -0.007), (0.0062, 0.007), (0.001, 0.010)], 24 if f else 7)]), BLACK, head_w, 0.7)
    glasses(eye, BLACK, 0.0235, 0.0150, 0.60, 0.0017)
    neck_ring(suit, 0.076, 0.058, False, 10, trim=TEAL, inner=GREY, flare=0.017); melena("Melena", [th, tr] + [bvh(PART(n)[2]) for n in ("OrejeraI", "OrejeraD", "Cuello")], full, eye, hc, part=-0.020, count=195, length=(0.23, 0.30), width=0.0100, wave=0.0085, curl=0.095, lift=(0.0015, 0.0085), gravity=0.17, seed=8, floor=1.47); badge(tr, wc, (0.043, -0.13, 1.300), TEAL)
    belt = Belt(tr, BLACK, None, 0.046); M = belt.device("Consola", -14, 0.045, (0.112, 0.046, 0.078), BLACK * 1.5, rgb(26, 74, 64), TEAL); belt.pouch("BolsaC", 60, -0.040, (0.100, 0.044, 0.095), GREY, BLACK); belt.pouch("BolsaD", -66, -0.045, (0.085, 0.040, 0.105), GREY, TEAL)
    M2 = belt.at(26, -0.045, 0.020); solid("Walkie", lambda f: join([box("w", M2, (0.044, 0.026, 0.100), 0.005, 3 if f else 1), lathe("w", M2 @ Matrix.Translation((0.012, 0, 0.05)), [(0.005, 0), (0.0045, 0.045), (0.001, 0.047)], 16 if f else 6)]), GREY * 0.8, belt.hip, 0.5)
    # radio compacta: queda dentro de 0,35 m
    yb = tr.ray_cast(Vector((0, 0.4, 1.32)), Vector((0, -1, 0)), 0.6)[0].y; B = frame(Vector((0, yb + 0.040, 1.265)), (0, 1, 0), (0, 0, 1)); wb = lambda o: rigid(o, "SW_Chest"); I = np.array(B.inverted())
    def radio(P):
        q = np.c_[P, np.ones(len(P))] @ I.T; x, y, z = q[:, 0], q[:, 1], q[:, 2]; C = flat(len(P), GREY * 0.8); f = y > 0.043; C[f & (np.abs(x) < 0.070) & (z > 0.045) & (z < 0.085)] = rgb(26, 74, 64); C[f & (np.abs(x) < 0.075) & (z < -0.02) & (np.sin(z * 520) > 0)] = BLACK
        return C
    solid("Radio", lambda f: box("r", B, (0.205, 0.092, 0.230), 0.012, 3 if f else 1), GREY, wb, 0.6); o = PART("Radio")[1]; subdivide_simple(o, 4); P = verts(o); paint(o, worn(P, radio(P), 0.9), 0.55, 0, 0.2)
    solid("Mandos", lambda f: join([lathe("k", B @ Matrix.Translation((i * 0.045, 0.046, 0.015)) @ Matrix.Rotation(math.radians(-90), 4, "X"), [(0.0125, -0.002), (0.0125, 0.003), (0.0100, 0.0075), (0.001, 0.0078)], 40 if f else 8) for i in (-1, 0, 1)]), BONE, wb, 0.6)
    solid("Antena", lambda f: lathe("a", frame(Vector((-0.075, yb + 0.045, 1.378)), (0, 1, 0), (0, 0, 1)), [(0.008, 0), (0.008, 0.022), (0.004, 0.026), (0.003, 0.175), (0.005, 0.177), (0.005, 0.185), (0.001, 0.186)], 24 if f else 6), BLACK, wb, 0.6)
    for s in (1, -1): solid("Tirante" + "ID"[s < 0], lambda f: band("t", tr, Vector((0.088 * s, 0.0, 1.27)), (1, 0, 0), (0, 0, 1), 0.034, 0.007, 110 if f else 32, a0=-160, a1=160, profile=5)[0], lambda P: mix(flat(len(P), BLACK), TEAL, line(np.abs(P[:, 0]) - 0.088, 0.010)), lambda o: weights_from(o, mid, tr), 0.8, 0, 0.7)
    gloves(b.skin, J, BLACK * 1.2, fingerless=tone, start=0.80, cuff=TEAL, trim=BLACK); cuff(tr, J, 0.76, suit * 0.92, GREY, 0.034); acc = armband(tr, J, 0.34, BLACK); m, _ = patch("a3", bvh(PART("Radio")[1]), (0, 0.24, 1.366), (0, -1, 0), (0, 0, 1), 0.095, 0.018, 0.004, 3, 2, 0.002, 0.003); wb(m); acc.append(m)
    ropa.BOOTS.update(main=GREY * 1.35, toe=TEAL * 0.8, tongue=GREY, line=BONE); boots(J); return acc, [mid, full]


def logistica(b):
    """Mono gris azulado remangado, cinturón y riñonera naranjas, gafas de protección en la frente y rodilleras."""
    J = b.J; tone = rgb(204, 156, 130); hc = rgb(126, 92, 56); suit = NAVY; org = rgb(164, 80, 34)
    look(nape=suit, short=(0.012, 0.026), sweep=(0.45, -0.25, 0.55), skin=tone, hair=hc, wrinkle=0.0, stubble=0.12, freckles=0.40, rosy=1.0, brow=(0.9, 0.0026), iris=rgb(82, 92, 66), lips=0.45, comb=[1.0, 0.5, 0.5],
         face=dict(jaw=0.9, chin=0.9, papada=-0.9, alae=0.2, tip=0.8, bridge=0.2, brow=0.6, bags=-0.4, cheek=-1.0, mouth=-0.4, thin=-0.5, wide=-0.005, long=0.02, cheekbone=0.7),
         cut=lambda ax, y, z, x: 0.0015 + 0.010 * smooth(0.05, 0.095, z))
    ropa.CFG.update(arm=("Lower", 0.30), relax=9, inflate=0.016, legs=0.013, belly=0.0, folds=1.1)
    def suit_(P, q, C):
        ax, y, z, s, sl, arm, front = q; f = front & ~arm; v = ax - np.interp(z, (1.27, 1.46), (0.0, 0.070)); ins = smooth(0.0044, -0.0044, v) * f * (z > 1.27); lap = f * (z > 1.27) * smooth(-0.001, 0.007, v) * smooth(0.0044, -0.0044, v - np.interp(z, (1.27, 1.36, 1.365, 1.46), (0.004, 0.050, 0.036, 0.036)))
        C = mix(C, rgb(74, 74, 62), ins); st = np.maximum(np.maximum(line(ax - 0.013, 0.0016) * f * (z < 1.27) * (z > 0.98), line(z - 1.375 - 0.1 * ax, 0.0016) * ~arm * ~front), line(np.abs(np.abs(y) - 0.006), 0.0016) * (ax > 0.1) * ~arm * (z < 0.95))
        C = mix(C, C * 0.5 + 0.09, st * 0.8); C = mix(C, C * 0.6, line(lap - 0.5, 0.45) * f); bt = np.zeros(len(P))
        for k in (1.235, 1.165, 1.095, 1.03): bt = np.maximum(bt, smooth(0.0068, 0.006, np.hypot(P[:, 0], z - k)) * f)
        return mix(C, BLACK, bt), 0.0035 * lap - 0.004 * ins + 0.002 * bt
    mid = build_coverall(b.skin, J, painter=garment(suit, suit_, 0.8)); tr = bvh(mid); wc = lambda o: weights_from(o, mid, tr, True)
    for s in (1, -1):
        n = "ID"[s < 0]; dm = (0.098, 0.108, 0.007); c = (0.100 * s, -0.13, 1.262); inn = (-0.24 * s, 1, 0); plate("Bolsillo" + n, tr, suit, wc, dm, (4, 4), center=c, inward=inn, up=(0, 0, 1), look=stitched(dm)); fl = (0.104, 0.036, 0.011); plate("Solapa" + n, tr, suit * 1.12, wc, fl, (4, 2), center=(c[0], c[1], 1.303), inward=inn, up=(0, 0, 1), look=stitched(fl, 0.004))
        kd = (0.108, 0.150, 0.016)
        def pad(u, v, P, C): e = np.hypot((u - 0.5) / 0.5, (v - 0.5) / 0.5); C = mix(C, BLACK, smooth(0.80, 0.84, e)); C = mix(C, org, ((np.abs(u - 0.5) < (v - 0.70) * 0.9) & (v < 0.80)).astype(float)); return C, 0.004 * smooth(0.84, 0.78, e) - 0.002 * line(np.abs(v - 0.45) - 0.4 * np.abs(u - 0.5) - 0.05, 0.03)
        plate("Rodillera" + n, tr, suit * 1.3, lambda o: weights_from(o, mid, tr), kd, (7, 9), center=(0.111 * s, -0.10, 0.520), inward=(-0.12 * s, 1, 0), up=(0, 0, 1), look=pad, bevel=0.014, round_=0.053, sink=0.014, bump=0.2, rough=0.5)
        dm = (0.120, 0.140, 0.010); plate("BolsaPierna" + n, tr, suit * 0.92, lambda o, s=s: rigid(o, f"SW_{'Left' if s > 0 else 'Right'}UpperLeg"), dm, (3, 3), center=(0.185 * s, -0.030, 0.735), inward=(-1 * s, 0.4, 0), up=(0, 0, 1), look=stitched(dm), bevel=0.008, round_=0.008, sink=0.012)
    badge(tr, wc, (-0.108, -0.12, 1.366), org); neck_ring(suit * 1.05, 0.075, 0.034, True, 17, inner=suit * 0.7); full, eye = head(b.skin, b.eyes, b.brows, J); th = bvh(full)
    # gafas de protección subidas a la frente
    headband("CintaGafas", th, 1.700, -9, 0.026, BLACK, 0.004, org); gz = 1.712
    def gog(u, v, P, C): e = np.maximum(np.abs(u - 0.5) / 0.5, np.abs(v - 0.5) / 0.5); C = mix(C, rgb(58, 30, 20), smooth(0.80, 0.76, e)); return mix(C, rgb(120, 66, 40), smooth(0.80, 0.76, e) * line(u + 0.3 * v - 0.55, 0.12) * 0.6), -0.003 * smooth(0.80, 0.76, e)
    plate("GafasProteccion", th, org, head_w, (0.128, 0.050, 0.022), (9, 3), center=(0, -0.11, gz), inward=(0, 1, -0.22), up=(0, 0, 1), look=gog, rough=0.25, bump=0, bevel=0.008, round_=0.020, sink=0.010)
    cuff(tr, J, 0.17, suit * 1.1, org, 0.042); bare_arm(b.skin, J, 0.12, tone, "Lower", False, 0.3); gloves(b.skin, J, BLACK * 1.1, fingerless=tone, start=0.86, cuff=BLACK, trim=org)
    belt = Belt(tr, org, BLACK, 0.044, buckle=0); belt.pouch("Rinonera", -34, -0.060, (0.175, 0.058, 0.092), org, org * 0.85); belt.pouch("BolsaTrasera", 168, -0.045, (0.120, 0.046, 0.090), GREY, org); belt.device("Lector", 48, -0.045, (0.062, 0.032, 0.115), GREY, rgb(24, 50, 66), org)
    M = belt.at(84, -0.050, 0.022) @ Matrix.Rotation(math.radians(90), 4, "X"); solid("Precinto", lambda f: lathe("p", M, [(0.022, -0.014), (0.040, -0.014), (0.040, 0.014), (0.022, 0.014), (0.022, -0.012)], 48 if f else 14), rgb(140, 104, 66), belt.hip, 0.6)
    acc = armband(tr, J, 0.56, BLACK); acc.append(backmark(tr, wc)); ropa.BOOTS.update(main=rgb(46, 45, 45), toe=rgb(58, 58, 58), tongue=rgb(38, 38, 38), line=rgb(30, 30, 30), straps=False); boots(J); return acc, [mid, full]


def hat(tree, color, band_, pin, pad=0.0, up=0.0):
    """Sombrero de guarda: ala plana y ancha, copa alta con cuatro pellizcos y cinta de cuero."""
    c = Vector((0, -0.012, 0)); level = lambda y: 1.702 + up - 0.12 * (y + 0.11)                      # pad y up: sitio para la melena
    PROF = [(0.000, -0.004, 0), (0.030, -0.003, 0), (0.060, 0.000, 0), (0.084, 0.004, 0), (0.088, 0.0065, 0), (0.084, 0.0085, 0), (0.060, 0.0045, 0), (0.030, 0.002, 0), (0.0045, 0.002, 0), (0.0035, 0.012, 0), (0.0030, 0.030, 0), (-0.001, 0.052, 0.10), (-0.007, 0.076, 0.45), (-0.018, 0.098, 0.9), (-0.034, 0.114, 1.0), (-0.052, 0.119, 0.8), (-0.078, 0.112, 0.2)]
    def make(fine):
        na = 288 if fine else 28; prof = PROF
        if fine: k = np.linspace(0, len(PROF) - 1, 120); A = np.array(PROF); prof = [tuple(np.interp(q, range(len(PROF)), A[:, i]) for i in range(3)) for q in k]
        A = np.arange(na) * 2 * math.pi / na; R = []
        for a in A:
            d = Vector((math.sin(a), -math.cos(a), 0)); r = [0.08]
            for dz in (-0.004, 0.006, 0.016):
                q = c + d * 0.3; h, *_ = tree.ray_cast(Vector((q.x, q.y, level(d.y * 0.095) + dz)), -d, 0.3)
                if h: r.append(math.hypot(h.x - c.x, h.y - c.y))
            R.append(max(r))
        R = np.array(R) + 0.006 + pad
        for _ in range(60 if fine else 2): R = 0.5 * R + 0.25 * (np.roll(R, 1) + np.roll(R, -1))
        V = []
        for dr, dz, dent in prof:
            for a, r in zip(A, R):
                q = max(r + dr, 0.0) if dr > -0.077 else 0.012; q *= 1 - 0.17 * dent * abs(math.cos(2 * a)) ** 3 * (1 if dent else 0); x, y = math.sin(a) * q, -math.cos(a) * q - 0.012
                curl = 0.016 * max(0, dr - 0.02) / 0.066 * math.sin(a) ** 2 if dr > 0.02 else 0
                V.append((x, y, level(y if dr < 0.01 else -math.cos(a) * r - 0.012) + dz + curl - 0.010 * dent * abs(math.cos(2 * a)) ** 3 * 0.8))
        n = len(prof); F = [(j * na + i, j * na + (i + 1) % na, (j + 1) * na + (i + 1) % na, (j + 1) * na + i) for j in range(n - 1) for i in range(na)] + [tuple(range((n - 1) * na, n * na))]
        o = mesh("Sombrero", V, F); only(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT"); return shade(o)
    def col(P):
        h = P[:, 2] - level(P[:, 1]); r = np.hypot(P[:, 0], P[:, 1] + 0.012); C = flat(len(P), color) * (1 + 0.16 * fbm(P, 60, 12) + 0.08 * noise(P, 420, 13))[:, None]
        sweat = smooth(0.052, 0.034, h + 0.006 * noise(P, 40, 15)) * (h > 0.02) * (r < 0.125 + pad); C = mix(C, C * 0.62, sweat); C = mix(C, band_, smooth(0.0265, 0.0255, h) * (h > 0.004) * (r < 0.118 + pad)); return mix(C, C * 0.5, line(h - 0.0265, 0.0012) * (r < 0.118 + pad))
    solid("Sombrero", make, col, head_w, 0.92, 0, 0.6, dirt=0.9)
    h, *_ = tree.ray_cast(Vector((0, -0.4, level(-0.11) + 0.016)), Vector((0, 1, 0)), 0.6); y = (h.y if h else -0.115) - 0.0125 - pad
    solid("Insignia", lambda f: lathe("i", frame(Vector((0, y, level(-0.11) + 0.016)), (0, 0, 1), (0, -1, 0.05)), [(0.0095, 0.0), (0.0105, 0.0016), (0.0085, 0.0030), (0.0010, 0.0034)], 40 if f else 8), pin, head_w, 0.35, 0.9)


def guardabosques(b):
    """Guarda forestal mayor: camisa verde de campo, pantalón pardo, chaleco encerado, sombrero de ala, barba cana, manta y farol al cinto."""
    J = b.J; tone = rgb(176, 124, 98); hc = rgb(168, 163, 155); shirt = rgb(108, 112, 80); pants = rgb(84, 70, 52); vest = rgb(58, 60, 42); LEA = rgb(92, 62, 40); BRASS = rgb(168, 132, 62); RUST = rgb(150, 66, 34)
    look(beard="barba", nape=shirt, short=(0.006, 0.011), sweep=(0.0, 0.6, -0.6), skin=tone, hair=hc, wrinkle=1.0, grey=1.0, stubble=0.35, brow=(1.0, 0.0040), iris=rgb(86, 104, 112), lips=0.45, rosy=0.95,
         face=dict(jaw=0.5, chin=0.3, papada=0.5, alae=0.9, tip=1.0, bridge=1.0, brow=1.0, bags=1.0, cheek=0.2, mouth=0.1, thin=0.3, wide=0.010, long=0.012, cheekbone=0.9))
    ropa.CFG.update(arm=("Lower", 0.90), relax=8, inflate=0.016, legs=0.014, belly=0.010, folds=1.1)
    def cloth(P, q, C):
        ax, y, z, s, sl, arm, front = q; low = smooth(0.985, 0.980, z) * ~arm; C = mix(C, pants, low); f = front & ~arm
        chk = 0.5 * stripe((P[:, 0] + 0.02) % 0.040 - 0.020, 0.004) + 0.5 * stripe(z % 0.040 - 0.020, 0.004); C = mix(C, C * 0.72, chk * (1 - low) * 0.6)                  # cuadro apagado de la camisa
        pl = line(P[:, 0] - 0.016, 0.0016) * f * (z > 0.985); C = mix(C, C * 0.5, pl); bt = np.zeros(len(P))
        for k in (1.40, 1.33, 1.26, 1.19, 1.12): bt = np.maximum(bt, smooth(0.0060, 0.0052, np.hypot(P[:, 0], z - k)) * f)
        seam = line(ax - 0.013, 0.0016) * f * (z < 0.98) * (z > 0.86); mud = smooth(0.42, 0.16, z + 0.05 * noise(P, 22, 4)) * low; C = mix(C, DIRT * 1.1, 0.55 * mud); C = mix(C, C * 0.55, seam); return mix(C, BONE * 0.55, bt), 0.002 * bt - 0.001 * pl
    mid = build_coverall(b.skin, J, painter=garment(shirt, cloth, 0.8)); tr = bvh(mid); wc = lambda o: weights_from(o, mid, tr, True)
    def shell(level, off):
        o = copy(mid, "Chaleco"); q = coords(np.array([p.center for p in o.data.polygons]), J); ax, y, z = q[:3]; r = np.hypot(ax, y)
        keep_faces(o, (z > 0.965) & (ax < np.interp(z, (1.20, 1.26, 1.31, 1.40), (0.215, 0.190, 0.160, 0.150))) & ~((y < 0) & (ax < np.interp(z, (0.97, 1.20, 1.44), (0.030, 0.040, 0.082)))) & ((r > 0.080) | (z < 1.36))); smooth_border(o, 25)
        bm = bmesh.new(); bm.from_mesh(o.data); E = np.array([v.co[:] for v in bm.verts if v.is_boundary]); bm.free(); P = verts(o); near = np.sqrt(((P[:, None] - E[None]) ** 2).sum(2)).min(1)
        set_verts(o, P + normals(o) * (off * (0.35 + 0.65 * smooth(0.0, 0.026, near)))[:, None]); return subdivide(o, level), E
    (hi, E), (lo, _) = shell(4, 0.013), shell(0, 0.013); P = verts(hi); ax, y, z, s, sl, arm, front = coords(P, J); C = flat(len(P), vest) * (1 + 0.18 * fbm(P, 14, 8))[:, None]
    near = np.full(len(P), 9.0)
    for i in range(0, len(P), 20000): near[i:i + 20000] = np.sqrt(((P[i:i + 20000, None] - E[None]) ** 2).sum(2)).min(1)
    C = mix(C, LEA * 0.9, smooth(0.0140, 0.0125, near)); C = mix(C, C * 0.55, line(near - 0.0150, 0.0014)); yoke = line(z - 1.345 - 0.06 * ax, 0.0018) * ~arm; C = mix(C, C * 0.55, yoke)
    set_verts(hi, P + normals(hi) * (0.0016 * smooth(0.0140, 0.0120, near) + 0.0022 * fbm(P, 20, 9))[:, None]); paint(hi, worn(P, C, 1.0), 0.62, 0, 0.9); add("Chaleco", hi, decimate(lo, 2600))
    tv = bvh(PART("Chaleco")[1]); wv = lambda o: weights_from(o, mid, tr, True)
    for s in (1, -1):
        n = "ID"[s < 0]
        for k, (z0, h, d) in enumerate(((1.285, 0.085, 0.014), (1.055, 0.115, 0.022))):
            dm = (0.092, h, d); c = (0.105 * s, -0.14, z0); inn = (-0.32 * s, 1, 0); plate(f"BolsaChaleco{n}{k}", tv, vest * 0.9, wv, dm, (3, 3), center=c, inward=inn, up=(0, 0, 1), look=stitched(dm), bevel=0.009, round_=0.010, sink=0.012); f = (0.098, 0.036, d + 0.005)
            plate(f"TapaChaleco{n}{k}", tv, LEA, wv, f, (3, 2), center=(c[0], c[1], z0 + h * 0.36), inward=inn, up=(0, 0, 1), look=stitched(f), bevel=0.006, round_=0.008, sink=0.012)
        kd = (0.118, 0.170, 0.007); plate("Rodillera" + n, tr, LEA * 0.9, lambda o: weights_from(o, mid, tr), kd, (5, 6), center=(0.111 * s, -0.10, 0.525), inward=(-0.12 * s, 1, 0), up=(0, 0, 1), look=stitched(kd), bevel=0.005, round_=0.035, sink=0.008)
        dm = (0.120, 0.140, 0.010); plate("BolsaPierna" + n, tr, pants * 0.92, lambda o, s=s: rigid(o, f"SW_{'Left' if s > 0 else 'Right'}UpperLeg"), dm, (3, 3), center=(0.185 * s, -0.030, 0.735), inward=(-1 * s, 0.4, 0), up=(0, 0, 1), look=stitched(dm), bevel=0.008, round_=0.008, sink=0.012)
    badge(tv, wv, (0.104, -0.15, 1.372), BRASS); neck_ring(shirt * 1.05, 0.074, 0.034, True, 17, inner=shirt * 0.6)
    full, eye = head(b.skin, b.eyes, b.brows, J); th = bvh(full); hat(th, rgb(118, 92, 62), LEA * 0.8, BRASS)
    gloves(b.skin, J, LEA * 1.05, start=0.84, cuff=LEA * 0.75, trim=BRASS * 0.7)
    belt = Belt(tr, LEA * 0.85, None, 0.046, metal=BRASS); belt.pouch("Cartuchera", 40, -0.045, (0.105, 0.046, 0.095), LEA, LEA * 0.8); belt.pouch("BolsaTrasera", 165, -0.045, (0.130, 0.050, 0.095), vest, LEA)
    # farol de mano: su señal en la partida
    M = belt.at(-72, -0.130, 0.052); I = np.array(M.inverted())
    def lamp(f):
        n = 48 if f else 12; parts = [lathe("f", M, [(0.030, -0.070), (0.034, -0.066), (0.034, -0.044), (0.026, -0.038), (0.029, -0.020), (0.031, 0.000), (0.029, 0.020), (0.023, 0.036), (0.030, 0.040), (0.026, 0.052), (0.012, 0.062), (0.010, 0.070)], n)]
        return join(parts + [tube("f", [M @ Vector((0.040 * math.cos(t), 0, 0.034 + 0.062 * math.sin(t))) for t in np.linspace(-0.55, math.pi + 0.55, 24 if f else 9)], 0.0022, 8 if f else 4)])
    def lampc(P):
        q = np.c_[P, np.ones(len(P))] @ I.T; z = q[:, 2]; r = np.hypot(q[:, 0], q[:, 1]); g = smooth(-0.038, -0.034, z) * smooth(0.036, 0.032, z) * (r < 0.0335); return mix(flat(len(P), RUST), rgb(226, 178, 96), g)
    solid("Farol", lamp, lampc, belt.hip, 0.34, 0.2)
    M2 = belt.at(-104, -0.060, 0.026); solid("Cuerda", lambda f: join([tube("c", [M2 @ Vector(((0.040 + 0.004 * (k % 2)) * math.cos(t), (k - 1.5) * 0.010, 0.062 * math.sin(t))) for t in np.linspace(0, 2 * math.pi, 40 if f else 12, endpoint=False)], 0.0056, 10 if f else 4, True) for k in range(4)]), lambda P: mix(flat(len(P), rgb(150, 126, 86)), DIRT, (np.sin((P[:, 2] + P[:, 1]) * 900) > 0.6) * 0.6), belt.hip, 0.85, 0, 0.8)
    # manta enrollada a la espalda, con dos correas
    yb = tv.ray_cast(Vector((0, 0.4, 1.28)), Vector((0, -1, 0)), 0.6)[0].y; wb = lambda o: rigid(o, "SW_Chest"); MB = frame(Vector((0, yb + 0.056, 1.270)), (0, 1, 0), (1, 0, 0))
    solid("Manta", lambda f: lathe("e", MB, [(0.001, -0.165), (0.044, -0.163), (0.052, -0.150), (0.054, 0.0), (0.052, 0.150), (0.044, 0.163), (0.001, 0.165)], 56 if f else 12), lambda P: mix(mix(flat(len(P), rgb(112, 52, 40)), rgb(176, 164, 136), stripe(np.abs(P[:, 0]) - 0.130, 0.008)), LEA * 0.7, stripe(np.abs(P[:, 0]) - 0.085, 0.011)), wb, 0.95, 0, 1.0)
    acc = armband(tr, J, 0.56, BLACK); m, _ = patch("a3", bvh(PART("Manta")[1]), (0, 0.30, 1.270), (0, -1, 0), (0, 0, 1), 0.095, 0.022, 0.004, 4, 2, 0.002, 0.004); wb(m); acc.append(m)
    ropa.BOOTS.update(main=rgb(86, 62, 42), toe=rgb(70, 52, 38), tongue=rgb(60, 46, 34), line=rgb(44, 34, 26), straps=False); boots(J); return acc, [mid, full]


def vigia(b):
    """Vanesa Robles, 20 años, vigía de incendios: camisa caqui remangada, pantalón verde de monte, pañuelo, sombrero de guarda, prismáticos y melena cobriza."""
    J = b.J; tone = rgb(222, 172, 150); hc = rgb(150, 68, 40); shirt = rgb(150, 134, 100); pants = rgb(62, 72, 52); LEA = rgb(104, 64, 38); BRASS = rgb(176, 140, 70); RUST = rgb(158, 58, 34)
    look(skin=tone, hair=hc, lip=rgb(206, 96, 84), lips=0.95, iris=rgb(42, 96, 152), lash=1.5, lipz=0.0034, brow=(1.0, 0.0012), arch=0.015, pore=0.18, makeup=True, fine=True, neck=False, skin_r=0.118, sunk=-0.0006, rosy=0.85, comb=[1.0, 0.18, 0.55], edge=0.4, freckles=0.50,
         face=dict(jaw=-0.7, chin=-0.5, papada=-0.4, alae=-0.6, tip=-0.2, bridge=-0.5, brow=-1.0, bags=-0.3, cheek=0.0, mouth=-1.1, thin=-0.7, wide=0.026, long=-0.030, cheekbone=0.6, eye=0.36, soft=1.15, lipfull=1.3, slim=0.075, lipopen=1),
         cut=lambda ax, y, z, x: 0.0010 + 0.002 * smooth(0.03, 0.09, z))
    ropa.CFG.update(arm=("Lower", 0.20), leg="libre", relax=8, inflate=0.010, legs=0.009, belly=0.0, blouse=0.35, folds=0.85, neck=0.080, clamp=False)
    def cloth(P, q, C):
        ax, y, z, s, sl, arm, front = q; low = smooth(0.985, 0.980, z) * ~arm; C = mix(C, pants, low); f = front & ~arm; x = P[:, 0]
        v = 1.375 + 1.25 * ax - z; open_ = smooth(-0.0026, 0.0026, -v) * front * (z > 1.35) * (ax < 0.085); C = mix(C, tone, open_); C = mix(C, C * 0.70, line(v - 0.008, 0.014) * front * (z > 1.34) * (ax < 0.09))
        pl = line(x - 0.016, 0.0016) * f * (z > 0.985) * (z < 1.375); C = mix(C, C * 0.5, pl); bt = np.zeros(len(P))
        for k in (1.345, 1.275, 1.205, 1.135, 1.065): bt = np.maximum(bt, smooth(0.0056, 0.0048, np.hypot(x, z - k)) * f)
        yoke = line(z - 1.372 - 0.05 * ax, 0.0018) * ~arm * (ax > 0.05); side = line(y - 0.004, 0.0030) * (ax > 0.09) * (z < 0.95); mud = smooth(0.36, 0.14, z + 0.05 * noise(P, 22, 4)) * low
        C = mix(C, DIRT * 1.1, 0.45 * mud); C = mix(C, C * 0.55, np.maximum(yoke, side)); return mix(C, BONE * 0.6, bt), 0.002 * bt - 0.001 * pl - 0.004 * open_
    mid = build_coverall(b.skin, J, painter=garment(shirt, cloth, 0.45)); tr = bvh(mid); wc = lambda o: weights_from(o, mid, tr, True)
    full, eye = head(b.skin, b.eyes, b.brows, J); th = bvh(full); ex, ey, ez = eye
    melena("Melena", [th, tr], full, eye, hc, part=0.0, count=160, length=(0.40, 0.52), width=0.0120, wave=0.0010, curl=0.30, lift=(0.0010, 0.005), gravity=0.17, seed=11, floor=1.20, tips=rgb(196, 96, 52), puff=0.002, baby=0)
    for o in PART("Cabeza")[1:3]: q = np.array([f.center for f in o.data.polygons]); keep_faces(o, (np.hypot(q[:, 0], q[:, 1]) < 0.104) | (q[:, 2] > 1.50))
    hat(th, rgb(134, 104, 70), LEA * 0.8, BRASS, pad=0.0125, up=0.010)
    cuff(tr, J, 0.095, shirt * 0.86, None, 0.030, "LowerArm", "Hand", 0.0050, "Remangue"); bare_arm(b.skin, J, 0.06, tone, "Lower", True, 0.05)
    # galones de tela en el hombro, bolsillos del pecho y chapa
    for s in (1, -1):
        n = "ID"[s < 0]; dm = (0.082, 0.088, 0.008); c = (0.084 * s, -0.14, 1.292); inn = (-0.20 * s, 1, 0.10); plate("BolsilloPecho" + n, tr, shirt * 0.92, wc, dm, (4, 4), center=c, inward=inn, up=(0, 0, 1), look=stitched(dm), bevel=0.006, round_=0.010, sink=0.008); f = (0.086, 0.030, 0.012)
        plate("TapaPecho" + n, tr, shirt * 0.84, wc, f, (4, 2), center=(c[0], c[1], c[2] + 0.034), inward=inn, up=(0, 0, 1), look=stitched(f), bevel=0.005, round_=0.008, sink=0.008)
        dm = (0.112, 0.135, 0.008); plate("BolsaPierna" + n, tr, pants * 0.90, lambda o, s=s: rigid(o, f"SW_{'Left' if s > 0 else 'Right'}UpperLeg"), dm, (3, 3), center=(0.180 * s, -0.020, 0.740), inward=(-1 * s, 0.4, 0), up=(0, 0, 1), look=stitched(dm), bevel=0.007, round_=0.008, sink=0.010)
    badge(tr, wc, (0.100, -0.15, 1.352), BRASS)
    # pañuelo anudado
    neck_ring(lambda P: mix(flat(len(P), RUST), BONE * 0.8, (np.hypot((P[:, 0] * 60) % 1 - 0.5, (P[:, 2] * 60) % 1 - 0.5) < 0.16) * 0.7), 0.083, 0.024, True, 0.6, flare=0.006, lift=-0.010)
    h, *_ = tr.ray_cast(Vector((0, -0.45, 1.405)), Vector((0, 1, 0)), 0.6); y0 = min((h.y if h else -0.08), -0.075) - 0.010
    solid("Nudo", lambda f: join([lathe("n", frame(Vector((0, y0 + 0.002, 1.426)), (0, -1, 0), (1, 0, 0)), [(0.001, -0.015), (0.011, -0.010), (0.013, 0.0), (0.011, 0.010), (0.001, 0.015)], 28 if f else 9)] + [tube("n", [(0.004 * s, y0, 1.420), (0.014 * s, y0 - 0.004, 1.392), (0.022 * s, y0 - 0.001, 1.366)], 0.0085, 12 if f else 5) for s in (1, -1)]), RUST, wc, 0.85, 0, 0.8)
    belt = Belt(tr, LEA * 0.9, None, 0.042, metal=BRASS); belt.pouch("Cartuchera", 52, -0.045, (0.090, 0.040, 0.085), LEA, LEA * 0.8); belt.pouch("BolsaTrasera", 168, -0.045, (0.120, 0.045, 0.090), LEA * 0.8, LEA)
    M2 = belt.at(-60, -0.045, 0.022); solid("Walkie", lambda f: join([box("w", M2, (0.044, 0.026, 0.100), 0.005, 3 if f else 1), lathe("w", M2 @ Matrix.Translation((0.012, 0, 0.05)), [(0.005, 0), (0.0045, 0.055), (0.001, 0.057)], 16 if f else 6)]), GREY * 0.8, belt.hip, 0.5)
    # bandolera con los prismáticos en la cadera
    n = Vector((0.50, 0, 0.27)); STRAP("Bandolera", tr, Vector((0.045, -0.010, 1.185)), n, (0, -1, 0), 0.024, 0.0045, LEA * 0.8, lambda o: weights_from(o, mid, tr), 40, outer=0.42, hug=True, off=0.004)
    M = belt.at(98, -0.060, 0.036)
    def glass(f): k = 36 if f else 11; return join([lathe("g", M @ Matrix.Translation((s * 0.021, 0, 0)), [(0.001, -0.052), (0.021, -0.052), (0.022, -0.030), (0.016, -0.012), (0.014, 0.028), (0.017, 0.032), (0.017, 0.046), (0.001, 0.046)], k) for s in (1, -1)] + [box("g", M, (0.030, 0.014, 0.034), 0.003, 3 if f else 1)])
    solid("Prismaticos", glass, BLACK * 1.4, belt.hip, 0.45, 0.1)
    acc = armband(tr, J, 0.50, LEA * 0.6, 0.034); acc.append(backmark(tr, wc))
    ropa.BOOTS.update(main=rgb(112, 74, 44), toe=rgb(88, 58, 36), tongue=rgb(74, 52, 34), line=rgb(52, 38, 28), top=0.150, width=0.90, straps=False); boots(J); return acc, [mid, full]


SEX = dict(Medico="M", Comunicador="M", Vigia="M")
HEIGHT = dict(Tecnico=1.0, Medico=0.955, Investigador=1.0, Explorador=1.005, Comunicador=0.965, Logistica=1.008, Guardabosques=1.004, Vigia=0.965)      # escala final del conjunto
BODY = dict(Tecnico={}, Medico=dict(limb=0.97, arms=0.85, fem=1.0), Investigador=dict(girth=0.94, limb=0.94), Explorador=dict(girth=1.04, limb=1.04), Comunicador=dict(arms=0.88, fem=1.0), Logistica=dict(girth=1.02, limb=1.06), Guardabosques=dict(girth=1.05, limb=1.02), Vigia=dict(limb=0.99, arms=0.88, fem=1.0))
