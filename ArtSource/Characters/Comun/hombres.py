"""Caras y pelo propios de los cinco hombres (2026-12-28). Lo llama acabado.py sobre el modelo ya horneado.

La cabeza base es la misma para todos: aquí un solo campo mueve a la vez piel, ojos, cejas y gafas, en milímetros, para que cada
uno tenga su cráneo, su nariz y su mandíbula. El pelo y la barba son mechones sueltos sobre el pelo pintado que deja equipo.py.
Medidas desde el centro del ojo: ax = distancia al eje, d = hacia la nuca, h = hacia arriba.
"""
from lib import *

# mm salvo los factores (eye, nose_w, mouth_w): mandíbula, mentón, mejilla, pómulo, nariz, cejas, ojos, boca, orejas
FACES = {
    "Tecnico": dict(jaw=6.5, jowl=5.5, chin_w=4.0, chin_z=2.5, chin_y=1.0, cheek=4.5, bone=1.5, nose_w=1.34, nose_y=-3.5, nose_z=-1.5, hump=0.5, brow_y=-2.0, brow_z=-1.0, eye=0.93, eye_x=0.6, tilt=-1.6, mouth_w=1.06, lip=-0.6, ear=1.12, neck=4.0),
    "Investigador": dict(jaw=-5.0, jowl=-2.0, chin_w=-3.5, chin_z=-8.0, chin_y=-3.0, cheek=-5.0, bone=2.4, nose_w=0.84, nose_y=-4.5, nose_z=-3.6, hump=-4.2, brow_y=-1.2, brow_z=1.8, eye=0.97, eye_x=-1.3, tilt=-0.8, mouth_w=0.92, lip=-0.8, ear=1.10, temple=-2.5),
    "Explorador": dict(jaw=6.0, jowl=0.0, chin_w=5.0, chin_z=-1.0, chin_y=-3.0, cheek=-1.0, bone=4.2, nose_w=1.42, nose_y=0.5, nose_z=1.0, hump=1.5, brow_y=-3.6, brow_z=-1.6, eye=0.98, eye_x=1.4, tilt=1.4, mouth_w=1.13, lip=2.6, ear=0.94, neck=3.0),
    "Logistica": dict(jaw=2.0, jowl=1.0, chin_w=2.0, chin_z=2.0, chin_y=0.5, cheek=3.0, bone=0.5, nose_w=0.95, nose_y=2.8, nose_z=3.4, hump=2.2, brow_y=1.2, brow_z=2.2, eye=1.10, eye_x=0.8, tilt=0.6, mouth_w=1.05, lip=1.2, ear=1.06),
    "Guardabosques": dict(jaw=-1.0, jowl=2.0, chin_w=0.0, chin_z=-3.0, chin_y=-1.0, cheek=-5.5, bone=4.4, nose_w=1.12, nose_y=-5.0, nose_z=-5.5, hump=-3.6, brow_y=-4.0, brow_z=-2.2, eye=0.92, eye_x=-0.4, tilt=-2.4, mouth_w=0.96, lip=-0.8, ear=1.20, temple=-2.0),
}

# high/arch: nacimiento del pelo, igual que en look() de personajes.py. zones: (zona, mechones, largo, ancho, separación, rizo, peinado)
HAIR = {
    "Tecnico": dict(color=[(48, 44, 41), (82, 77, 72), (112, 107, 101)], grey=0.16, zones=[("bigote", 150, (0.022, 0.032), 0.0036, 0.0046, 0.0005, None)]),
    "Investigador": dict(color=[(40, 30, 25), (66, 50, 41), (92, 74, 62)], grey=0.09, high=0.013, arch=-0.030, zones=[("pelo", 700, (0.060, 0.095), 0.0046, 0.0055, 0.0010, "atras"), ("bigote", 80, (0.009, 0.014), 0.0022, 0.0012, 0.0002, None), ("perilla", 150, (0.012, 0.021), 0.0028, 0.0024, 0.0006, None)]),
    "Explorador": dict(color=[(17, 13, 12), (27, 21, 19), (38, 30, 27)], grey=0.0, zones=[("rizos", 760, (0.0042, 0.0066), 0.0024, 0.0030, 0.0, "rizo")]),
    "Logistica": dict(color=[(86, 60, 36), (142, 104, 62), (190, 150, 98)], grey=0.0, zones=[("pelo", 1150, (0.050, 0.085), 0.0038, 0.0110, 0.0032, "revuelto")]),
    "Guardabosques": dict(color=[(128, 124, 118), (176, 172, 165), (208, 205, 198)], grey=0.6, zones=[("pelo", 680, (0.045, 0.075), 0.0042, 0.0050, 0.0018, "caido"), ("barba", 1200, (0.026, 0.078), 0.0034, 0.0046, 0.0010, None), ("bigote", 220, (0.026, 0.040), 0.0034, 0.0050, 0.0008, None)]),
}


def rgb(*c): c = np.array(c) / 255; return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def srgb(x): x = np.clip(x, 0, 1); return np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - 0.055)


def field(name, eye):
    """El campo que lleva la cabeza común a la de cada uno. No baja del cuello ni sube del borde de la gorra."""
    F = dict(jaw=0, jowl=0, chin_w=0, chin_z=0, chin_y=0, cheek=0, bone=0, nose_w=1, nose_y=0, nose_z=0, hump=0, brow_y=0, brow_z=0, eye=1, eye_x=0, tilt=0, mouth_w=1, lip=0, ear=1, neck=0, temple=0); F.update(FACES[name]); ex, ey, ez = eye; mm = 0.001
    def f(P):
        D = np.zeros_like(P); x, y, z = P.T; ax = np.abs(x); s = np.tanh(x / 0.004); d, h = y - ey, z - ez; A = np.c_[ax, d, h]; side = smooth(0.012, 0.040, ax); b = lambda c, r: ball(A, c, r)
        back = smooth(0.125, 0.075, d)
        jaw = np.exp(-((h + 0.088) / np.where(h > -0.088, 0.034, 0.024)) ** 2) * back * side; D[:, 0] += F["jaw"] * mm * s * jaw
        D += b((0.050, 0.035, -0.098), (0.026, 0.040, 0.026))[:, None] * np.c_[0.6 * s, 0 * s - 0.35, 0 * s - 0.55] * F["jowl"] * mm
        chin = b((0, 0.005, -0.112), (0.034, 0.042, 0.024)); D[:, 1] += F["chin_y"] * mm * chin; D[:, 0] += F["chin_w"] * mm * s * smooth(0.003, 0.020, ax) * chin
        low = smooth(-0.052, -0.112, h) * smooth(-0.158, -0.122, h) * smooth(0.105, 0.045, d); D[:, 2] += F["chin_z"] * mm * low
        cheek = b((0.044, 0.012, -0.058), (0.021, 0.034, 0.022)); D[:, 0] += 0.75 * F["cheek"] * mm * s * cheek; D[:, 1] -= 0.55 * F["cheek"] * mm * cheek
        bone = b((0.057, 0.014, -0.027), (0.021, 0.034, 0.014)); D[:, 0] += 0.8 * F["bone"] * mm * s * bone; D[:, 1] -= 0.6 * F["bone"] * mm * bone
        nose = b((0, -0.024, -0.040), (0.023, 0.030, 0.019)); D[:, 0] += (F["nose_w"] - 1) * x * nose; tip = b((0, -0.036, -0.042), (0.017, 0.026, 0.017)); D[:, 1] += F["nose_y"] * mm * tip; D[:, 2] += F["nose_z"] * mm * tip
        D[:, 1] += F["hump"] * mm * b((0, -0.022, -0.016), (0.011, 0.024, 0.014)); D[:, 0] += 0.5 * (F["nose_w"] - 1) * x * b((0, -0.018, -0.012), (0.013, 0.022, 0.018))
        brow = np.exp(-((h - 0.021) / 0.010) ** 2) * smooth(0.040, 0.012, d) * smooth(0.062, 0.044, ax); D[:, 1] += F["brow_y"] * mm * brow; D[:, 2] += F["brow_z"] * mm * brow
        c = np.array([ex, 0.009, 0]); r = np.linalg.norm((A - c) * [1, 0.8, 1], axis=1); w = smooth(0.034, 0.0172, r); E = (A - c) * (F["eye"] - 1); D[:, 0] += s * (E[:, 0] + F["eye_x"] * mm) * w; D[:, 1] += E[:, 1] * w; D[:, 2] += E[:, 2] * w
        lid = np.exp(-((r - 0.0165) / 0.007) ** 2) * (d < 0.012); D[:, 2] += F["tilt"] * mm * (ax - ex) / 0.014 * lid * smooth(0.030, 0.018, np.abs(ax - ex)) * (r > 0.0128)
        mouth = b((0, -0.008, -0.070), (0.036, 0.030, 0.014)); D[:, 0] += (F["mouth_w"] - 1) * x * mouth
        for hz, k in ((-0.0635, 1), (-0.0780, -1)): m = b((0, -0.018, hz), (0.021, 0.018, 0.0055)); D[:, 1] -= 0.8 * F["lip"] * mm * m; D[:, 2] += 0.35 * F["lip"] * mm * k * m
        e = b((0.083, 0.088, -0.012), (0.016, 0.030, 0.036)) * smooth(0.070, 0.077, ax); D[:, 2] += (F["ear"] - 1) * (h + 0.010) * e; D[:, 0] += (F["ear"] - 1) * 0.05 * s * e
        D[:, 0] += F["temple"] * mm * s * b((0.070, 0.030, 0.028), (0.020, 0.036, 0.022)); D[:, 0] += F["neck"] * mm * s * side * np.exp(-((h + 0.140) / 0.024) ** 2) * smooth(0.150, 0.110, d) * smooth(0.080, 0.070, ax)
        return D * smooth(0.075, 0.050, h)[:, None] * smooth(-0.180, -0.150, h)[:, None]
    return f


def hairline(d, ax, H):
    return np.interp(d, (-0.01, 0.008, 0.030, 0.056, 0.068, 0.080, 0.100, 0.118, 0.140, 0.175), (0.062, 0.061, 0.050, 0.034, 0.008, -0.006, 0.010, 0.004, -0.045, -0.075)) + H.get("high", 0) + H.get("arch", 0) * (np.exp(-(ax / 0.034) ** 2) - 0.35) * smooth(0.055, 0.02, d)


def texture(path, H, png):
    """Ocho mechones de 128 x 512, de la raíz (arriba) a la punta, con canas repartidas."""
    w, h = 1024, 512; R = np.random.default_rng(3); G = np.array([rgb(*c) for c in H["color"]]); base = np.stack([np.interp(np.linspace(0, 1, h), (0, 0.45, 1), G[:, k]) for k in range(3)], 1); white = rgb(196, 193, 187); C = np.repeat(base[:, None] * 0.7, w, 1); A = np.zeros((h, w)); X = np.arange(w)
    for v in range(8):
        x0 = v * 128 + 64
        for q in range(120):
            o = np.clip(R.normal(0, 0.42), -0.95, 0.95); end = int(h * (R.uniform(0.78, 0.99) - 0.16 * abs(o))); y = np.arange(end); u = y / end; x = x0 + o * 52 * (1 - 0.55 * u ** 2) + R.uniform(0, 4) * np.sin(u * R.uniform(3, 8) + R.uniform(0, 6)); wide = R.uniform(0.9, 1.9) * (1 - 0.75 * smooth(0.7, 1, u)); a = np.clip(wide[:, None] - np.abs(X[None, v * 128 + 2:v * 128 + 126] - x[:, None]) + 0.5, 0, 1); tone = R.uniform(0.48, 1.55); col = (white[None] * 0.9 if R.random() < H["grey"] else base[y]) * tone
            sl = np.s_[:end, v * 128 + 2:v * 128 + 126]; C[sl] = C[sl] * (1 - a[..., None]) + col[:, None] * a[..., None]; A[sl] = np.maximum(A[sl], a)
    C *= (0.55 + 0.45 * smooth(0, 0.30, np.linspace(0, 1, h)))[:, None, None]; png(path, np.concatenate([srgb(C), A[..., None]], -1))


def material(name, path):
    m = bpy.data.materials.new(name + "_Pelo"); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); i = t.nodes.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(path); t.links.new(i.outputs[0], b.inputs["Base Color"]); g = t.nodes.new("ShaderNodeMath"); g.operation = "GREATER_THAN"; g.inputs[1].default_value = 0.4; t.links.new(i.outputs[1], g.inputs[0]); t.links.new(g.outputs[0], b.inputs["Alpha"]); b.inputs["Roughness"].default_value = 0.85; b.inputs["Specular IOR Level"].default_value = 0.2; return m


def tree(me, P, keep):
    F = [p.vertices[:] for p in me.polygons if keep[p.vertices[0]]]; return BVHTree.FromPolygons(P.tolist(), F)


def locks(name, o, head, eye):
    """Mechones sobre la cabeza ya deformada: (vértices, uv, normales, caras, orden). El orden permite quitar parte en el nivel medio."""
    H = HAIR[name]; ex, ey, ez = eye; me = o.data; P = verts(o); R = np.random.default_rng(11); ishead = np.zeros(len(P), bool); ishead[head] = True; T = tree(me, P, ishead); small = np.zeros(len(P), bool)
    from __main__ import islands
    for I in islands(me):
        c = P[I].mean(0)
        if not ishead[I[0]] and abs(c[2] - ez) < 0.045 and c[1] < ey + 0.03 and len(I) < 700: small[I] = True                                        # ojos y cejas no estorban
    gear = tree(me, P, ~ishead & ~small & (P[:, 2] > 1.38)); poly = [p for p in me.polygons if ishead[p.vertices[0]]]; cen = np.array([p.center for p in poly]); nor = np.array([p.normal for p in poly]); ar = np.array([p.area for p in poly]); VV, UU, NN, FF, order = [], [], [], [], []; n0 = 0; lost = 0
    for zone, count, length, width, lift, curl, style in H["zones"]:
        ax, d, h = np.abs(cen[:, 0]), cen[:, 1] - ey, cen[:, 2] - ez; line_ = h - hairline(d, ax, H)
        if zone in ("pelo", "rizos"): ok = smooth(-0.001, 0.004, line_) * ((h > 0.040) | (ax < 0.077)) * (d > (0.060 if style == "caido" else -1)) * (h > (-0.062 if zone == "pelo" else -0.02)) * (1 if zone == "pelo" else smooth(0.030, 0.060, h) * (line_ > 0.006))
        elif zone == "bigote": ok = np.exp(-((h + 0.0585 + 0.10 * ax) / 0.0042) ** 2) * (ax < 0.026) * (d < 0.02) * (h > -0.0665)
        elif zone == "perilla": ok = (h < -0.084) * (h > -0.122) * (ax < 0.021) * (d < 0.030) * 1.0
        else:                                                                       # barba completa, de la patilla al mentón
            top = np.interp(d, (-0.02, 0.010, 0.035, 0.060, 0.075), (-0.078, -0.070, -0.055, -0.020, 0.0)); ok = (h < top - 0.004 * noise(cen, 60, 2)) * (h > -0.128 + 0.46 * np.maximum(d - 0.02, 0)) * (d < 0.076) * (1 - np.exp(-(ax / 0.022) ** 4) * (h > -0.083)); ok = np.clip(ok, 0, 1)
        w = ar * ok; 
        if w.sum() <= 0: print("sin sitio", zone); continue
        for i in R.choice(len(cen), count, p=w / w.sum()):
            t0 = poly[i]; q = P[list(t0.vertices)]; k = R.dirichlet(np.ones(len(q))); p = k @ q; n = nor[i].copy()
            if (p - [0, ey + 0.08, ez]) @ n < 0: n = -n
            if gear.ray_cast(Vector(p + n * 0.0005), Vector(n), 0.060)[0] is not None and zone in ("pelo", "rizos"): lost += 1; continue
            L = R.uniform(*length); a, dd, hh = abs(p[0]), p[1] - ey, p[2] - ez; s = 1.0 if p[0] > 0 else -1.0; ph = R.uniform(0, 6.28); up = float(smooth(0.040, 0.085, hh))
            if style == "atras": g = np.array([s * 0.10 * (1 - up), 1.0, 0.25 * float(smooth(0.05, 0.0, dd)) - 0.75 * (1 - up)]); L *= 0.45 + 0.55 * up
            elif style == "revuelto": g = np.array([0.55 * up + s * 0.35 + R.normal(0, 0.35), -0.15 + 0.9 * float(smooth(-0.01, 0.07, dd)) + R.normal(0, 0.35), -0.9 * (1 - up) + 0.25 * up]); L *= 0.62 + 0.38 * up
            elif style == "caido": g = np.array([s * 0.10, 0.45, -1.0]) + R.normal(0, 0.12, 3)
            elif style == "rizo": g = R.normal(0, 1, 3)
            elif zone == "bigote": g = np.array([s * (0.55 + 18 * a), -0.10, -0.62 - 10 * a]); L *= 0.75 + 0.35 * a / 0.026
            elif zone == "perilla": g = np.array([-2.0 * p[0], -0.25, -1.0]) + R.normal(0, 0.10, 3); L *= 1.1 - 0.5 * a / 0.021
            else: g = np.array([s * 0.10 - 3.0 * p[0] * float(smooth(-0.07, -0.12, hh)), -0.22, -1.0]) + R.normal(0, 0.13, 3); L = length[0] * 0.55 + (length[1] - length[0] * 0.55) * float(smooth(0.060, 0.0, dd) * smooth(-0.050, -0.112, hh)) * R.uniform(0.7, 1.05)
            if style == "rizo":                                                     # bucle cerrado que nace y vuelve al cuero cabelludo
                u = np.cross(n, g); u /= np.linalg.norm(u); side = np.cross(n, u); th = np.linspace(-1.9, 3.6, 9); Q = p + n * (L * 0.55 + R.uniform(0, 0.005)) + (np.cos(th)[:, None] * u + np.sin(th)[:, None] * n) * L + side * (np.linspace(-1, 1, 9) * L * 0.55)[:, None]
                if min(gear.find_nearest(Vector(c))[3] for c in Q[::2]) < 0.003: lost += 1; continue
                M = np.cos(th)[:, None] * u + np.sin(th)[:, None] * n + n * 0.6; M /= np.linalg.norm(M, axis=1, keepdims=True); wide = width * R.uniform(0.8, 1.25) * np.array([0.7, 1, 1, 1, 1, 1, 1, 0.8, 0.5]); v = int(R.integers(8)); m = 9
                VV.append(np.stack([Q - side * wide[:, None], Q + side * wide[:, None]], 1).reshape(-1, 3)); vv = 1 - np.linspace(0.05, 0.72, m); UU.append(np.stack([np.c_[np.full(m, (v * 128 + 14) / 1024), vv], np.c_[np.full(m, (v * 128 + 114) / 1024), vv]], 1).reshape(-1, 2)); NN.append(np.repeat(M, 2, 0)); k = np.arange(m - 1) * 2 + n0; FF.append(np.stack([k, k + 1, k + 3, k + 2], 1)); order.append(np.full(m - 1, len(order))); n0 += 2 * m; continue
            g /= np.linalg.norm(g) + 1e-9; seg = 6; step = L / seg; Q = [p - n * 0.0012]; M = [n]; c = p.copy(); dirn = g - n * (g @ n); dirn /= np.linalg.norm(dirn) + 1e-9; step *= 0.55 + 0.45 * float(smooth(-0.045, -0.005, hh)) if zone == "pelo" and style != "caido" else 1; hang = zone in ("barba", "perilla", "bigote"); bad = False; sd0 = R.uniform(0.35, 1.0) * lift * (0.45 + 0.55 * up if style == "revuelto" else 1)
            for j in range(1, seg + 1):
                t = j / seg
                if style != "rizo": dirn = dirn * 0.72 + g * 0.28 + np.array([0, 0, -0.10 if not hang else -0.12])
                dirn /= np.linalg.norm(dirn); c = c + dirn * step; hit, nn, _, _ = T.find_nearest(Vector(c)); hit, nn = np.array(hit), np.array(nn)
                if nn @ n < -0.2 and not hang: nn = -nn
                sd = (c - hit) @ nn; want = sd0 * math.sin(min(1.0, t * 1.9) * math.pi / 2) * (1.0 if style != "atras" else 1.0 - 0.5 * t) + 0.0012
                if style == "rizo": want = 0.0015 + sd0 * t
                if sd < want or (not hang and np.linalg.norm(c - hit) < 0.03 and hh > -0.05 and style != "caido"): c = c + nn * (want - sd)
                gh, gn, _, gd = gear.find_nearest(Vector(c))
                if gh is not None and gd < 0.0035:
                    if hang or c[2] < 1.53: c = np.array(gh) + np.array(gn) * 0.0045 * (1 if np.array(gn) @ (c - np.array([0, ey + 0.08, c[2]])) > 0 else -1)
                    else: bad = True; break
                dirn = c - Q[-1]; dirn /= np.linalg.norm(dirn) + 1e-9; Q.append(c.copy()); m = nn if np.linalg.norm(c - hit) < 0.02 else c - np.array([0, ey + 0.07, c[2]]); M.append(m / (np.linalg.norm(m) + 1e-9))
            if bad and len(Q) < 4: lost += 1; continue
            Q, M = np.array(Q), np.array(M); t = np.linspace(0, len(Q) / (seg + 1), len(Q)); D = np.gradient(Q, axis=0); D /= np.linalg.norm(D, axis=1, keepdims=True) + 1e-9; M = M - D * (M * D).sum(1, keepdims=True); M /= np.linalg.norm(M, axis=1, keepdims=True) + 1e-9; B = np.cross(D, M); turns = 1.6 if style == "rizo" else 1.0
            z = t * turns * 6.28 + ph; Q = Q + (B * (np.sin(z) - math.sin(ph))[:, None] + M * (0.5 + 0.5 * np.cos(z))[:, None] * 0.6) * curl * smooth(0, 0.35, t)[:, None]; ro = R.normal(0, 0.28); B = B * math.cos(ro) + M * math.sin(ro); wide = width * R.uniform(0.75, 1.3) * (0.55 + 0.45 * smooth(0, 0.25, t)) * (1 - 0.45 * smooth(0.55, 1, t)); v = int(R.integers(8)); m = len(Q)
            VV.append(np.stack([Q - B * wide[:, None] / 1.0, Q + B * wide[:, None] / 1.0], 1).reshape(-1, 3)); u0, u1 = (v * 128 + 4) / 1024, (v * 128 + 124) / 1024; vv = 1 - np.linspace(0, 1, m) * 0.985 - 0.005; UU.append(np.stack([np.c_[np.full(m, u0), vv], np.c_[np.full(m, u1), vv]], 1).reshape(-1, 2)); NN.append(np.repeat(M, 2, 0)); k = np.arange(m - 1) * 2 + n0; FF.append(np.stack([k, k + 1, k + 3, k + 2], 1)); order.append(np.full(m - 1, len(order))); n0 += 2 * m
    print("PELO", name, "mechones", len(order), "descartados", lost); return np.concatenate(VV), np.concatenate(UU), np.concatenate(NN), np.concatenate(FF), np.concatenate(order)


def dress(o, level, new, mat):
    """Une los mechones a un nivel: todos de cerca, uno de cada dos (más anchos) a media distancia, uno de cada seis lejos."""
    from __main__ import corner_normals
    VV, UU, NN, FF, order = new; every = (1, 2, 6)[level]; F = FF[order % every == 0]; me = o.data; old = corner_normals(me).copy(); V = VV.copy()
    if level: a, b = V[0::2].copy(), V[1::2].copy(); c = (a + b) / 2; k = (1, 1.35, 2.1)[level]; V[0::2], V[1::2] = c + (a - c) * k, c + (b - c) * k
    used, F = np.unique(F, return_inverse=True); F = F.reshape(-1, 4); m = bpy.data.meshes.new("mechones"); m.from_pydata(V[used].tolist(), [], F.tolist()); vi = np.empty(len(m.loops), np.int32); m.loops.foreach_get("vertex_index", vi); m.uv_layers.new(name=me.uv_layers[0].name).data.foreach_set("uv", UU[used][vi].astype(np.float32).ravel()); m.materials.append(mat); h = bpy.data.objects.new("mechones", m); bpy.context.scene.collection.objects.link(h); shade(h); rigid(h, "SW_Head"); nl = len(me.loops)
    only(o, h); bpy.ops.object.join(); N = corner_normals(o.data).copy(); N[:nl] = old; N[nl:] = NN[used][vi]; o.data.normals_split_custom_set(N.tolist()); print("PELO", o.name, tris(o))
