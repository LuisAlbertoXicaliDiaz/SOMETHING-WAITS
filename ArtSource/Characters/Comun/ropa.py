"""Vestuario y equipo del Técnico. Cada pieza sale por duplicado: detallada (para hornear texturas) y ligera (la del juego)."""
from lib import *

def rgb(r, g, b):
    c = np.array([r, g, b]) / 255; return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)

YELLOW, GREY, ORANGE = rgb(186, 141, 38), rgb(84, 87, 88), rgb(171, 84, 34)
BLACK, LEATHER, BOOT = rgb(42, 43, 45), rgb(70, 58, 48), rgb(104, 100, 92)
STEEL, PLASTIC, DIRT = rgb(140, 142, 143), rgb(158, 158, 150), rgb(52, 42, 30)
SHIRT, RED = rgb(50, 52, 55), rgb(140, 34, 24)

PARTS = []  # (nombre, detallada, ligera, atlas)


def mix(a, b, t): return a + (np.asarray(b) - a) * np.asarray(t)[:, None]
def flat(n, c): return np.tile(c, (n, 1)).astype(float)
def line(d, w): return smooth(w, w * 0.45, np.abs(d))
def stripe(d, w): return smooth(w + 0.0007, w - 0.0007, np.abs(d))                    # franja de borde nítido


def worn(P, C, amount=1.0, edge=None):
    """Suciedad de trabajo: manchas grandes, grano fino y roce en los bordes."""
    big = smooth(0.05, 0.55, fbm(P, 7, 11)); fine = fbm(P, 60, 23, 3)
    C = mix(C, DIRT, 0.38 * amount * big) * (1 + 0.10 * amount * fine)[:, None]
    if edge is not None: C = mix(C, C * 1.35 + 0.03, 0.5 * edge * smooth(-0.3, 0.4, fine))
    return C


def add(name, hi, lo, atlas="Ropa"):
    hi.name, lo.name = name + "_hi", name; shade(hi); shade(lo); PARTS.append((name, hi, lo, atlas)); return lo


def solid(name, make, color, weight, rough=0.6, metal=0.0, bump=0.0, atlas="Ropa", dirt=0.7):
    """Pieza rígida: make(detalle) la construye en sus dos versiones."""
    hi, lo = make(True), make(False); m = hi.modifiers.new('S', 'SUBSURF'); m.subdivision_type = 'SIMPLE'; m.levels = 2; apply_mods(hi); P = verts(hi); c = color(P) if callable(color) else flat(len(P), color)
    paint(hi, worn(P, c, dirt), rough, metal, bump); add(name, hi, lo, atlas); weight(lo); return lo


def mirror(o, name):
    n = copy(o, name); P = verts(n); P[:, 0] *= -1; set_verts(n, P); n.data.flip_normals()
    new = [g.name.replace("Left", "#").replace("Right", "Left").replace("#", "Right") for g in n.vertex_groups]
    for g in n.vertex_groups: g.name = "tmp_" + g.name                    # en dos pasadas: si el nombre ya existe, Blender lo cambia por «….001»
    for g, w in zip(n.vertex_groups, new): g.name = w
    return n


def mirrored(name):
    _, hi, lo, atlas = next(p for p in PARTS if p[0] == name); return add(name + "_R", mirror(hi, "x"), mirror(lo, "y"), atlas)


# ---------- overol ----------
CFG = dict(arm=('Lower', 0.46), leg='bota', relax=14, inflate=0.018, legs=0.011, belly=0.016, blouse=1.0, folds=1.0, neck=0.080, clamp=True)


def coverall(skin, J):
    g = CFG
    o = copy(skin, "Overol"); bm = bmesh.new(); bm.from_mesh(o.data)
    def cut(co, no, test):
        fs = [f for f in bm.faces if test(f.calc_center_median())]
        geo = list({v for f in fs for v in f.verts}) + list({e for f in fs for e in f.edges}) + fs
        r = bmesh.ops.bisect_plane(bm, geom=geo, plane_co=co, plane_no=no)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if test(f.calc_center_median()) and (f.calc_center_median() - Vector(co)).dot(Vector(no)) > 0], context="FACES")
    for s, side in ((1, "Left"), (-1, "Right")):
        a, b = (J[f"SW_{side}LowerArm"], J[f"SW_{side}Hand"]) if g['arm'][0] == 'Lower' else (J[f"SW_{side}UpperArm"], J[f"SW_{side}LowerArm"])
        lim = 0.33 if g['arm'][0] == 'Lower' else 0.24
        cut(a.lerp(b, g['arm'][1]), (b - a).normalized(), lambda c, s=s: c.x * s > lim and c.z > 0.7)
    cut((0, 0, 0.262 if g['leg'] == 'bota' else 0.100), (0, 0, -1), lambda c: c.z < 0.5)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if (lambda c: math.hypot(c.x / g['neck'], (c.y + 0.004) / (g['neck'] + 0.002)) < 1 and c.z > 1.40 or c.z > 1.52)(f.calc_center_median())], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # solo la isla mayor
    seen, best = set(), []
    for v in bm.verts:
        if v in seen: continue
        st, isl = [v], []; seen.add(v)
        while st:
            x = st.pop(); isl.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y not in seen: seen.add(y); st.append(y)
        if len(isl) > len(best): best = isl
    keep = set(best); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in keep], context="VERTS")
    bm.to_mesh(o.data); bm.free()
    relax(o, g['relax'], 0.5); P = verts(o); N = normals(o); z = P[:, 2]; ax = np.abs(P[:, 0]); arm = smooth(0.20, 0.27, ax) * (z > 0.95)
    amt = g['inflate'] + g['legs'] * smooth(0.95, 0.8, z) * (1 - arm) + 0.016 * (g['leg'] == 'bota') * bell(z, 0.345, 0.055) * (1 - arm) + 0.010 * g['blouse'] * bell(z, 1.045, 0.04) * (1 - arm) - 0.006 * g['blouse'] * bell(z, 0.985, 0.022) * (1 - arm) - (0.022 * smooth(0.305, 0.275, z) if g['leg'] == 'bota' else 0)
    P = P + N * amt[:, None]
    P[:, 1] -= g['belly'] * bell(z, 1.08, 0.10) * smooth(0.0, -0.08, P[:, 1]) * (1 - arm)     # barriga discreta
    leg = (z < 0.80) & (ax > 1e-4); P[leg, 0] = np.sign(P[leg, 0]) * np.maximum(np.abs(P[leg, 0]), 0.006)
    set_verts(o, P); relax(o, 3, 0.4); P = verts(o)
    r = np.hypot(P[:, 0], P[:, 1]); top = 1.469 + 0.30 * P[:, 1] - 0.004 - 0.13 * np.maximum(r - 0.088, 0); m = (r < 0.17) & (P[:, 2] > 1.40) & g['clamp']   # el escote queda bajo el cuello
    P[m, 2] = np.minimum(P[m, 2], top[m]); k = (r < g['neck']) & (P[:, 2] > 1.42) & (r > 0); P[k, :2] *= (g['neck'] / r[k])[:, None]
    for s in (1, -1):                                                                                     # el bajo queda dentro de la bota
        d = P[:, :2] - [0.109 * s, 0.030]; r = np.hypot(*d.T); m = (P[:, 2] < 0.33) & (P[:, 0] * s > 0); lim = np.interp(P[:, 2], (0.300, 0.33), (0.056, 0.095)); f = np.where(m, np.minimum(1, lim / np.maximum(r, 1e-6)), 1)
        if g['leg'] != 'bota':                                                                            # pantalón suelto: cae recto por fuera del zapato
            f = np.where(m & (P[:, 2] < 0.30), 1 + smooth(0.30, 0.16, P[:, 2]) * (np.maximum(1, 0.072 / np.maximum(r, 1e-6)) - 1), 1); P[:, :2] = np.where(m[:, None], [0.109 * s, 0.030] + d * f[:, None], P[:, :2])
    set_verts(o, P); return smooth_border(o, 12)


def fold(P, J): return CFG["folds"] * _fold(P, J)


def _fold(P, J):
    """Relieve de la tela, en metros: pliegues, costuras."""
    h = 0.0022 * fbm(P, 9, 5, 3); z = P[:, 2]; ax = np.abs(P[:, 0]); y = P[:, 1]; arm = smooth(0.21, 0.27, ax) * (z > 0.95)
    def rings(axis, k_along, k_round, seed):
        a = np.array(axis, float); a /= np.linalg.norm(a); s = P @ a; Q = (P - np.outer(s, a)) * k_round + np.outer(s, a) * k_along
        Q = Q + 0.6 * np.c_[noise(P, 11, seed + 7), noise(P, 11, seed + 8), noise(P, 11, seed + 9)]
        r = 1 - np.abs(noise(Q, 1.0, seed)); return r * r - 0.4
    M = np.c_[ax, y, z]
    e = np.array(J["SW_LeftLowerArm"]); d = np.array((J["SW_LeftHand"] - J["SW_LeftUpperArm"]).normalized()); s = (M - e) @ d
    for seed, sg in ((31, 1), (47, -1)):
        m = arm * (np.sign(P[:, 0]) == sg); axis = np.array([sg * d[0], d[1] + 0.35 * sg, d[2]])
        h += m * rings(axis, 34, 8, seed) * (0.0055 * bell(s, 0.0, 0.07) + 0.0035 * bell(s, 0.09, 0.05) + 0.0018)
    leg = (1 - arm) * smooth(0.93, 0.84, z)
    for seed, sg in ((61, 1), (83, -1)):
        m = leg * (np.sign(P[:, 0]) == sg)
        h += m * rings((0.18 * sg, 0.25, 1), 27, 7, seed) * ((0.0085 * bell(z, 0.345, 0.06) if CFG['leg'] == 'bota' else 0.006 * bell(z, 0.16, 0.05)) + 0.0045 * bell(z, 0.53, 0.07) * (0.5 + 0.5 * smooth(-0.02, 0.04, y)) + 0.0014)
        h += m * rings((0.75 * sg, 0.1, 1), 22, 6, seed + 3) * 0.0050 * bell(z, 0.83, 0.07) * smooth(0.19, 0.09, ax)
    tor = (1 - arm) * smooth(0.96, 1.0, z)
    h += tor * rings((0.12, 0.05, 1), 24, 6, 97) * (0.0055 * bell(z, 1.045, 0.045) + 0.0012)
    h += rings((0.8, 0, -0.6), 22, 7, 113) * 0.0040 * bell(ax, 0.185, 0.045) * bell(z, 1.33, 0.07) * (P[:, 0] > 0) + rings((-0.8, 0, -0.6), 22, 7, 127) * 0.0040 * bell(ax, 0.185, 0.045) * bell(z, 1.33, 0.07) * (P[:, 0] < 0)
    return h


def zones(P, J):
    """Distancias con signo a cada zona del patrón (negativo = dentro)."""
    z = P[:, 2]; ax = np.abs(P[:, 0]); y = P[:, 1]; arm = (ax > 0.205) & (z > 0.95)
    torso = np.where(arm, 1.0, np.maximum(np.abs(y + 0.022) - 0.043 * smooth(1.335, 1.20, z) + 0.003, np.maximum(1.005 - z, 0.09 - ax)))
    torso = np.where(z > 1.33, 1.0, torso)
    ly = np.interp(z, (0.1, 0.53, 0.94), (0.03, -0.006, -0.007)); ox = np.interp(z, (0.1, 0.53, 0.94), (0.109, 0.112, 0.125))
    leg = np.where((z < 0.955) & (ax > ox), np.abs(y - ly) - 0.024, 1.0)
    d = J["SW_LeftLowerArm"] - J["SW_LeftUpperArm"]; d = np.array(d.normalized()); r = np.c_[ax, y, z] - np.array(J["SW_LeftUpperArm"]); s = r @ d
    top = r - np.outer(s, d); up = np.array([d[2] * -1, 0, d[0]]); w = top @ up
    yoke = np.where((s > -0.10) & (s < 0.115) & (z > 1.30) & (w > 0), np.maximum(np.abs(top[:, 1]) - 0.036, s - 0.10), 1.0); yoke = np.maximum(yoke, 0.085 - ax)
    return torso, leg, yoke


def coverall_paint(o, J, H):
    P = verts(o); n = len(P); z = P[:, 2]; ax = np.abs(P[:, 0]); y = P[:, 1]
    C = flat(n, YELLOW); seam = np.zeros(n); torso, leg, yoke = zones(P, J); g = np.minimum(np.minimum(torso, leg), yoke)
    C = mix(C, GREY, smooth(0.0014, -0.0014, g)); C = mix(C, ORANGE, line(g - 0.0035, 0.0042))
    seam = np.maximum(seam, line(g - 0.0075, 0.0018)); front = y < -0.02; back = ~front
    seam = np.maximum(seam, line(P[:, 0], 0.0018) * (z > 0.80))
    seam = np.maximum(seam, line(z - 1.315 - 0.25 * ax * ax, 0.0018) * back * (ax < 0.19))
    d = np.array((J["SW_LeftLowerArm"] - J["SW_LeftUpperArm"]).normalized()); s = (np.c_[ax, y, z] - np.array(J["SW_LeftUpperArm"])) @ d
    seam = np.maximum(seam, line(s - 0.012 - 0.03 * bell(y, 0.0, 0.05), 0.0018) * (z > 1.25) * (ax > 0.15))
    stitch = np.zeros(n)
    stitch = np.maximum(stitch, line(np.abs(P[:, 0]) - 0.007, 0.0012) * (z > 1.0) * back)
    C = mix(C, C * 0.45, seam); C = mix(C, C * 0.6 + 0.10, 0.7 * stitch * (np.sin(z * 900) > -0.2))
    dirt = 0.55 * smooth(0.55, 0.28, z) + 0.35 * bell(z, 0.53, 0.06) * front + 0.30 * bell(s, 0.40, 0.07) * (ax > 0.3)
    C = worn(P, C, 0.8); C = mix(C, DIRT, np.clip(dirt * (0.55 + 0.8 * fbm(P, 16, 41)), 0, 0.75))
    C = C * (1 + np.clip(H * 55, -0.35, 0.18))[:, None]                                    # polvo en lo alto, sombra en el pliegue
    paint(o, C, 0.86, 0.0, 1.0); return -0.0016 * seam + 0.0008 * line(g - 0.0035, 0.0042)


def build_coverall(skin, J, level_hi=4, target=7600, painter=None):
    base = coverall(skin, J); hi = subdivide(copy(base, "h"), level_hi); mid = subdivide(copy(base, "m"), 2)
    P, N = verts(hi), normals(hi); H = fold(P, J); set_verts(hi, P + N * H[:, None])
    s = (painter or coverall_paint)(hi, J, H); P, N = verts(hi), normals(hi); set_verts(hi, P + N * s[:, None])
    P, N = verts(mid), normals(mid); set_verts(mid, P + N * fold(P, J)[:, None])
    lo = decimate(copy(mid, "Overol"), target); add("Overol", hi, lo); bpy.data.objects.remove(base); return mid


# ---------- botas ----------
def boot(J, fine, top=0.302):
    x0 = J["SW_LeftFoot"].x; g = BOOTS; nz, na = (150, 220) if fine else (13, 18)
    zs = np.linspace(0.302, 0.018, nz) if fine else np.array([0.302, 0.292, 0.25, 0.205, 0.165, 0.135, 0.112, 0.092, 0.075, 0.058, 0.042, 0.028, 0.018])
    Z = (0.302, 0.25, 0.19, 0.145, 0.12, 0.10, 0.08, 0.062, 0.045, 0.018)
    zs = zs[zs <= top + 1e-6]; zs = np.r_[top, zs] if zs[0] < top - 0.003 else zs; nz = len(zs)
    toe = np.interp(zs, Z[::-1], (-0.050, -0.040, -0.024, -0.030, -0.048, -0.075, -0.112, -0.140, -0.158, -0.166)[::-1])
    heel = np.interp(zs, Z[::-1], (0.108, 0.104, 0.098, 0.096, 0.097, 0.099, 0.101, 0.102, 0.102, 0.100)[::-1])
    wide = np.interp(zs, Z[::-1], (0.070, 0.064, 0.056, 0.051, 0.049, 0.048, 0.048, 0.049, 0.051, 0.052)[::-1])
    if fine:
        k = np.ones(9) / 9; f = lambda a: np.convolve(np.pad(a, 4, mode="edge"), k, "valid"); toe, heel, wide = f(toe), f(heel), f(wide)
    V, UV = [], []
    for i, z in enumerate(zs):
        for j in range(na):
            a = 2 * math.pi * j / na; c, s = math.cos(a), math.sin(a); mid, half = (toe[i] + heel[i]) / 2, (heel[i] - toe[i]) / 2
            y = mid - half * math.copysign(abs(c) ** 0.85, c); w = wide[i] * (1 - 0.20 * math.exp(-((y - 0.0) / 0.035) ** 2) * (z < 0.10)) * (1 + 0.06 * math.exp(-((y + 0.09) / 0.04) ** 2) * (z < 0.10))
            V.append((x0 + g['width'] * w * math.copysign(abs(s) ** 0.82, s) - 0.004 * (y < -0.06), y, z)); UV.append((a if a < math.pi else a - 2 * math.pi, z))
    F = [(i * na + j, i * na + (j + 1) % na, (i + 1) * na + (j + 1) % na, (i + 1) * na + j) for i in range(nz - 1) for j in range(na)]
    o = mesh("Bota", V, F)
    f = o.data.polygons[na * 2]
    if f.normal.dot(f.center - Vector((x0, 0.03, f.center.z))) < 0: o.data.flip_normals()
    return shade(o), np.array(UV)


BOOTS = dict(main=None, toe=None, tongue=None, line=None, top=0.302, width=1.0, straps=True, sole=None, shine=0.72)


def boots(J):
    g = BOOTS; top = g['top']; tall = top > 0.2; BOOT_, TOE, TON, LIN = [d if g[k] is None else g[k] for k, d in (('main', BOOT), ('toe', GREY), ('tongue', BLACK * 1.6), ('line', rgb(168, 128, 36)))]
    hi, UV = boot(J, True, top); lo, _ = boot(J, False, top); P, N = verts(hi), normals(hi); a, z = UV.T; y = P[:, 1]
    C = flat(len(P), BOOT_); h = 0.0012 * fbm(P, 22, 3) + 0.0028 * (1 - np.abs(noise(P * [8, 14, 55], 1, 9))) ** 2 * bell(z, 0.135, 0.04)
    toe = smooth(-0.083, -0.087, y + 0.25 * (z - 0.05)) * (z < 0.10); heel = smooth(0.070, 0.074, y + 0.15 * z) * (z < 0.13)
    guard = smooth(0.0, 0.003, 0.021 - np.abs(z - 0.036) * (z > 0.036))
    tongue = smooth(0.030, 0.027, np.abs(P[:, 0] - J["SW_LeftFoot"].x)) * (y < 0.02) * (z > 0.095) * (z < 0.29)
    for m, c, t in ((tongue, TON, 0.0022), (toe, TOE, 0.0028), (heel, TOE, 0.0024)):
        C = mix(C, c, m); h += t * m; C = mix(C, C * 0.4, line(m - 0.5, 0.35))
    h += 0.004 * smooth(top - 0.014, top - 0.010, z); C = mix(C, TOE, smooth(top - 0.014, top - 0.010, z)); C = mix(C, LIN, line(z - 0.0275, 0.0035) * (np.abs(a) < 2.6))
    for k in range(7):
        c = 0.115 + 0.024 * k; lace = line(z - c - 0.35 * np.abs(P[:, 0] - 0.109), 0.0034) * tongue; h += 0.0030 * lace; C = mix(C, BLACK, lace)
    set_verts(hi, P + N * h[:, None]); C = mix(worn(P, C, 1.0), DIRT, 0.55 * smooth(0.10, 0.02, z) * (0.6 + 0.6 * fbm(P, 20, 2))); paint(hi, C, g['shine'], 0, 0.35)
    add("Bota", hi, lo); boot_weights(lo, J)
    def sole(fine):
        na = 160 if fine else 22; V = []; Z = [0.026, 0.026, 0.022, 0.006, 0.0] if fine else [0.026, 0.026, 0.0]
        for i, z in enumerate(Z):
            for j in range(na):
                t = 2 * math.pi * j / na; c, s = math.cos(t), math.sin(t); y = -0.033 - (0.139 if not i else 0.143) * math.copysign(abs(c) ** 0.85, c)
                w = (0.050 if not i else 0.056) * (1 - 0.17 * math.exp(-((y - 0.0) / 0.035) ** 2)) * (1 + 0.05 * math.exp(-((y + 0.09) / 0.04) ** 2))
                notch = 0.0045 * BOOTS['width'] ** 6 if fine and i >= 3 and (j * 28 // na) % 2 else 0; r = 1 - notch / 0.06
                V.append((J["SW_LeftFoot"].x - 0.004 * (y < -0.06) + BOOTS['width'] * w * r * math.copysign(abs(s) ** 0.82, s), -0.033 + (y + 0.033) * r, z))
        n = len(Z); F = [(i * na + j, i * na + (j + 1) % na, (i + 1) * na + (j + 1) % na, (i + 1) * na + j) for i in range(n - 1) for j in range(na)] + [tuple(range((n - 1) * na, n * na))]
        o = mesh("s", V, F); only(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT")
        return o
    solid("Suela", sole, BLACK if g["sole"] is None else g["sole"], lambda o: boot_weights(o, J), 0.85); tree = bvh(hi)
    leg = Vector((0.109, 0.035, 0.20)); st = STRAP
    for i, (c, off) in enumerate(() if not (tall and g['straps']) else (((0.109, 0.030, 0.245), 0.0), ((0.109, 0.036, 0.158), 0.0))):
        st(f"CorreaBota{i}", tree, c, (0, 0, 1), (0, -1, 0), 0.022, 0.0050, LEATHER, lambda o: boot_weights(o, J), 16, buckle=62)
    for n in ("Bota", "Suela") + (("CorreaBota0", "CorreaBota0_heb", "CorreaBota1", "CorreaBota1_heb") if tall and g["straps"] else ()): mirrored(n)


def boot_weights(o, J):
    P = verts(o); foot = smooth(0.155, 0.095, P[:, 2] + 0.25 * np.minimum(P[:, 1] - 0.03, 0)); toes = smooth(-0.075, -0.115, P[:, 1]) * foot
    set_weights(o, np.c_[1 - foot, foot - toes, toes], ["SW_LeftLowerLeg", "SW_LeftFoot", "SW_LeftToes"])


# ---------- correas ----------
def STRAP(name, tree, c, axis, ref, width, thick, color, weight, n, height=None, buckle=None, trim=None, off=0.0, metal=STEEL, outer=False, hug=False):
    made = []
    for fine in (True, False):
        o, UV = band(name, tree, c, axis, ref, width, thick, n * 6 if fine else n, height, off, 9 if fine else 3, outer=outer, hug=hug); made.append(o)
        if fine:
            C = flat(len(UV), color); v = UV[:, 1]; C = mix(C, C * 0.55, line(np.abs(v - 0.5) - 0.36, 0.05))
            if trim is not None: C = mix(C, trim, smooth(0.40, 0.42, np.abs(v - 0.5)))
            P = verts(o); paint(o, worn(P, C, 0.8, smooth(0.4, 0.5, np.abs(v - 0.5))), 0.75, 0, 0.6)
    lo = add(name, *made); weight(lo)
    if buckle is not None:
        ax = Vector(axis).normalized(); rf = Vector(ref); rf = (rf - ax * rf.dot(ax)).normalized(); sd = ax.cross(rf); t = math.radians(buckle)
        out = rf * math.cos(t) + sd * math.sin(t); p = Vector(c) + ax * (height(buckle) if height else 0); hit = outer_hit(tree, p, out) if outer else tree.ray_cast(p, out, 0.45)[0]
        M = frame(hit + out * (thick + off + 0.002), out, ax); w = width
        def mk(fine):
            return join([box("b", M, (w * 1.5, 0.006, w * 1.12), 0.0018, 3 if fine else 1)] + ([box("b", M @ Matrix.Translation((0, 0.003, 0)), (w * 0.8, 0.004, w * 0.6), 0.0012, 2)] if fine or w > 0.03 else []))
        solid(name + "_heb", mk, metal, lambda o: weights_from(o, lo, whole=True), 0.42, 1.0)
        return name, name + "_heb"
    return (name,)


def join(objs):
    if len(objs) > 1: only(*objs); bpy.ops.object.join()
    return objs[0]


# ---------- bolsillos y placas ----------
def plate(name, tree, color, weight, dims, detail, rough=0.85, metal=0.0, bump=1.0, look=None, **k):
    """look(u, v, P) -> color, relieve. detail: (nu, nv) de la versión ligera."""
    made = []
    for fine in (True, False):
        nu, nv = [int(min(320, max(90, x / 0.0014))) for x in dims[:2]] if fine else detail
        o, UV = patch(name, tree, w=dims[0], h=dims[1], thick=dims[2], nu=nu, nv=nv, **k); made.append(o)
        if fine:
            P = verts(o); C = flat(len(P), color); h = 0
            if look: C, h = look(UV[:, 0], UV[:, 1], P, C)
            e = np.minimum(np.minimum(UV[:, 0], 1 - UV[:, 0]) * dims[0], np.minimum(UV[:, 1], 1 - UV[:, 1]) * dims[1])
            paint(o, worn(P, C, 0.8, line(e - 0.006, 0.006)), rough, metal, bump); set_verts(o, P + normals(o) * np.broadcast_to(h, len(P))[:, None])
    lo = add(name, *made); weight(lo); return lo


def stitched(dims, inset=0.005):
    def f(u, v, P, C):
        e = np.minimum(np.minimum(u, 1 - u) * dims[0], np.minimum(v, 1 - v) * dims[1]); s = line(e - inset, 0.0013) * (np.sin((u * dims[0] + v * dims[1]) * 1300) > -0.3)
        return mix(C, C * 0.5 + 0.06, s), -0.0010 * line(e - inset, 0.003)
    return f
