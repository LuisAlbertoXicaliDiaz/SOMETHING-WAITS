"""Detalle de la ropa de todos (2026-12-28). Lo llama acabado.py al final, sobre las texturas que deja hornear.py.

Se pinta por el sitio del cuerpo, no por la hoja: costuras con pespunte, pliegues donde la tela se dobla, desgaste y trama. Encima, piezas
cosidas de verdad (bolsillos, trabillas, hombreras). No añade materiales. No es repetible sobre su propio resultado: partir siempre de lo horneado.
"""
from lib import *
import vanesa
from medica import patch, rod, attach, soft_weights, surface, limbs, corner_normals

RED, STEEL, BRASS, DARK = (150, 48, 40), (150, 154, 158), (170, 136, 70), (30, 32, 34)
# folds: fuerza de los pliegues; yoke/front/sides: costuras del torso; elbow/knee: refuerzos; back: bolsillos traseros
STYLE = {
    "Tecnico": dict(folds=1.0, yoke=True, front=False, elbow=True, knee=False, back="flap", loops=True),
    "Medico": dict(folds=0.75, only=True),
    "Investigador": dict(folds=0.9, yoke=True, front=False, elbow=False, knee=False, back=None, loops=False, belt=True),
    "Explorador": dict(folds=1.0, yoke=True, front=False, elbow=True, knee=False, back="flap", loops=True, webbing=True),
    "Comunicador": dict(folds=0.75, yoke=True, front=True, elbow=False, knee=True, back="open", loops=True, thigh=True),
    "Logistica": dict(folds=1.0, yoke=True, front=False, elbow=True, knee=False, back="open", loops=True),
    "Guardabosques": dict(folds=1.0, yoke=True, front=False, elbow=True, knee=False, back="flap", loops=True),
    "Vigia": dict(folds=0.75, yoke=True, front=True, elbow=False, knee=True, back="flap", loops=True, shoulder=True),
}


def ridge(Q, f, seed): return np.clip(1 - np.abs(noise(Q * f, 1.0, seed)) * 1.9, 0, 1) ** 2


def detail(name, bodies, tex, png):
    G = dict(yoke=False, front=False, elbow=False, knee=False, back=None, loops=False, only=False); G.update(STYLE[name]); W = 2048; o = bodies[0]; me = o.data; P = verts(o); mats = [m.name for m in me.materials]; vm = np.zeros(len(P), int); R = np.random.default_rng(31)
    for p in me.polygons: vm[list(p.vertices)] = p.material_index
    slot = next(i for i, m in enumerate(mats) if m.endswith("_Ropa")); isl = [I for I in vanesa.islands(me) if vm[I[0]] == slot]; ext = [np.ptp(P[I], axis=0) for I in isl]; suit = isl[int(np.argmax([e[2] for e in ext]))]; kind = np.zeros(len(P)); kind[np.concatenate([I for I, e in zip(isl, ext) if e.max() > 0.075 and len(I) > 40])] = 3
    for I, e in zip(isl, ext):
        if I is not suit and e[0] > 0.27 and e[2] > 0.20: kind[I] = 2                         # chaleco, faldón o casaca
    kind[suit] = 1; arm_ = limbs(o, ("Arm", "Hand")); bones = next(x for x in bpy.data.objects if x.type == "ARMATURE").data.bones; J = lambda n: np.array(bones["SW_" + n].head_local); k_ = J("LeftUpperArm")[2] / 1.41
    pos = vanesa.raster(me, P, lambda t: t.material_index == slot, W, W, 0.10); lab = vanesa.raster(me, np.c_[kind, arm_, 0 * arm_], lambda t: t.material_index == slot, W, W, 0.10); ok = ~np.isnan(pos[..., 0]); Q = pos[ok]; K = np.round(lab[ok][:, 0]).astype(int); A = lab[ok][:, 1]
    def image(m): im = next(i for i in bpy.data.images if f"T_{name}_Ropa_{m}" in i.filepath); im.filepath = f"{tex}/T_{name}_Ropa_{m}.png"; im.reload(); X = np.empty(W * W * 4, np.float32); im.pixels.foreach_get(X); return im, X.reshape(W, W, 4)
    (ic, C), (im_, M), (in_, NM) = image("BaseColor"), image("Mask"), image("Normal"); c, m, H = C[ok][:, :3].astype(float), M[ok], np.zeros(len(Q)); x, y, z = Q.T; ax = np.abs(x); hip = J("LeftUpperLeg")[2]; knee, foot, elb, sho, wri = (J("Left" + n) for n in ("LowerLeg", "Foot", "LowerArm", "UpperArm", "Hand")); belt = 0.985 * k_ if name != "Medico" else 0.94
    body, arm_px, leg = (K == 1) & (A < 0.5) & (z > belt), (K == 1) & (A >= 0.5), (K == 1) & (A < 0.5) & (z <= belt); outer = K == 2; soft = (K > 0) & (m[:, 0] < 0.3) & (m[:, 3] < 0.45); lum = c.mean(1)
    cx, cy = 0 * z + 0.095, 0 * z
    if leg.any(): zs = np.linspace(z[leg].min(), z[leg].max(), 34); mid = np.array([[np.percentile(v[leg][np.abs(z[leg] - h) < 0.014], (3, 97)).mean() if (np.abs(z[leg] - h) < 0.014).sum() > 9 else np.nan for v in (ax, y)] for h in zs]); good = ~np.isnan(mid[:, 0]); mid = np.stack([np.interp(zs, zs[good], mid[good, i]) for i in (0, 1)], 1); mid = np.stack([np.convolve(np.pad(v, 3, "edge"), np.ones(7) / 7, "valid") for v in mid.T], 1); cx, cy = np.interp(z, zs, mid[:, 0]), np.interp(z, zs, mid[:, 1])
    M3 = np.c_[ax, y, z]; ua, fa = elb - sho, wri - elb; la, lf = np.linalg.norm(ua), np.linalg.norm(fa); ua, fa = ua / la, fa / lf; s = (M3 - elb) @ fa; s = np.where((M3 - elb) @ (ua + fa) > 0, s, (M3 - elb) @ ua); back_ = np.array([0, 1.0, 0])

    def seam(on, d, along, keep=1.0, gap=0.0026, twin=True):
        """Surco con pespunte: doble a los lados, o solo uno."""
        w = keep * on; groove = np.exp(-(d / 0.0011) ** 2) * w; dash = (np.abs((along / 0.0056) % 1 - 0.5) < 0.31).astype(float); t = np.abs(np.abs(d) - gap) if twin else np.abs(d - gap); th = np.exp(-(t / 0.00068) ** 2) * dash * w; near = np.exp(-(d / 0.006) ** 2) * w; pucker = near * np.sin(along / 0.0075 * 2 * np.pi + 3 * noise(Q, 60, 9))
        c[:] = c * (1 - 0.46 * groove + 0.030 * pucker)[:, None]; light = np.clip(c * 1.30 + 0.10, 0, 0.86); c[:] += (light - c) * (0.80 * th)[:, None]; H[:] += -0.0011 * groove + 0.00040 * th + 0.00022 * pucker
    def panel(on, d, shade_, edge=0.0032):
        """Refuerzo cosido encima: algo más oscuro, con relieve y su pespunte. d < 0 por dentro."""
        k = smooth(0.0007, -0.0007, d) * on; c[:] *= (1 - (1 - shade_) * k)[:, None]; H[:] += 0.0013 * smooth(0.0012, -0.0012, d) * on; c[:] *= (1 - 0.30 * np.exp(-((d - 0.0012) / 0.0014) ** 2) * on)[:, None]; return k

    # ---------------- desgaste, manchas suaves y pliegues
    n1, n2 = noise(Q, 7, 3), noise(Q, 26, 4); c *= (1 + soft * (0.065 * n1 + 0.045 * n2))[:, None]
    fr, bk = smooth(cy + 0.004, cy - 0.022, y), smooth(cy - 0.004, cy + 0.022, y); wear = leg * (0.8 * np.exp(-((z - knee[2] - 0.01) / 0.075) ** 2) * fr + 0.7 * np.exp(-((z - hip + 0.035) / 0.055) ** 2) * bk + 0.45 * np.exp(-((z - 0.72 * k_) / 0.09) ** 2) * fr) + arm_px * 0.7 * np.exp(-(s / 0.045) ** 2) * smooth(0.0, 0.02, (M3 - elb) @ back_); wear *= np.clip(0.55 + 0.9 * noise(Q, 34, 8), 0, 1); grey = c.mean(1, keepdims=True); c += (np.clip(0.45 * grey + 0.55 * c + 0.09, 0, 1) - c) * (0.55 * wear)[:, None]
    def fold(w, F, seed, depth):
        """Pliegues: lomos claros y valles oscuros, estirados a lo largo de la tela."""
        r = ridge(F, 1.0, seed); r = 0.68 * r + 0.32 * ridge(F * 1.9, 1.0, seed + 5); H[:] += G["folds"] * depth * w * r; c[:] *= (1 + G["folds"] * w * (0.15 * (r - 0.35)))[:, None]
    F = np.c_[x * 9, y * 9, (z + 0.35 * ax) * 34]; g = lambda v, a, b: np.exp(-((v - a) / b) ** 2)
    fold(leg * g(z, knee[2], 0.075) * (0.35 + 0.65 * bk), F, 11, 0.0036); fold(leg * g(z, hip - 0.075, 0.055) * smooth(0.13, 0.03, ax) , np.c_[x * 10, y * 10, (z - 0.75 * ax) * 40], 12, 0.0034); fold(leg * g(z, foot[2] + 0.13, 0.085), F, 13, 0.0034); fold(body * g(z, belt + 0.040, 0.050), np.c_[x * 22, y * 22, z * 15], 14, 0.0030); fold(body * g(z, belt + 0.11, 0.05) * smooth(0.04, 0.10, ax), F, 15, 0.0026); fold(body * g(z, sho[2] - 0.075, 0.055) * smooth(0.085, 0.13, ax), np.c_[(ax + 0.6 * (z - 1.3)) * 34, y * 10, z * 9], 16, 0.0028)
    U = np.c_[s * 34, (M3 - elb) @ np.array([0, 1.0, 0]) * 11, (M3 - elb) @ np.cross(ua, [0, 1.0, 0]) * 11 + 5 * (x > 0)]; fold(arm_px * g(s, 0.0, 0.060), U, 17, 0.0034); fold(arm_px * smooth(0.05, 0.14, s) * 0.6, U, 18, 0.0026); fold(outer * 0.45, np.c_[x * 16, y * 16, z * 8], 19, 0.0022)

    # ---------------- costuras y refuerzos
    if not G["only"]:
        rear, front = y > 0.0, y < -0.01; rr = np.arctan2(ax, -(y + 0.005)); side = (rr - math.radians(95)) * np.hypot(x, y + 0.005)
        seam(body, side, z, smooth(sho[2] - 0.07, sho[2] - 0.09, z))
        if G["yoke"]: yk = z - (sho[2] - 0.082 + 0.10 * ax); seam(body | arm_px * (ax < sho[0] + 0.01), yk, x, rear * 1.0); seam(body, ax - (0.058 + 0.10 * (z - belt)), z, rear * smooth(0.0, -0.003, yk))
        if G["front"]: seam(body, ax - np.interp(z, (belt, 1.12, 1.27, 1.37), (0.066, 0.060, 0.082, 0.112)), z, front * smooth(sho[2] - 0.045, sho[2] - 0.06, z))
        seam(arm_px, (M3 - sho) @ ua - 0.030, np.arctan2(y, z - sho[2]) * 0.055, 1.0)                                                   # sisa
        inner = -np.array([ua[2], 0, -ua[0]]); inner *= -np.sign(inner[2]); seam(arm_px, y - np.interp(s, (-la, 0, lf), (sho[1], elb[1], wri[1])), s, smooth(-0.004, -0.012, (M3 - elb) @ inner) * (s > -la + 0.05))
        if G["elbow"]: e = (M3 - elb) @ back_; v = (M3 - elb) @ np.cross(ua, back_); q = np.sqrt((s / 0.052) ** 2 + (v / 0.036) ** 2); d = (q - 1) * 0.040; on = arm_px * smooth(0.0, 0.010, e); panel(on, d, 0.80); seam(on, d + 0.0034, np.arctan2(v, s) * 0.045, 1.0, 0.0, False)
        out, inn = smooth(0.0, 0.02, ax - cx), smooth(0.0, -0.02, ax - cx)
        seam(leg, y - cy, z, out); seam(leg, y - cy, z, inn * smooth(hip - 0.07, hip - 0.09, z), twin=False); seam(leg, x, z, rear * smooth(hip - 0.11, hip - 0.09, z))
        seam(leg, z - (belt - 0.052 - 0.16 * np.maximum(0.10 - ax, 0)), x, bk * smooth(0.0, 0.01, y)); hem = z[leg].min() + 0.016; seam(leg, z - hem, np.arctan2(y - cy, ax - cx) * 0.05, 1.0, 0.0030)
        fly = np.where(z > hip - 0.03, x - 0.030, np.hypot(x, (z - hip + 0.03) * 1.0) - 0.030); seam(leg, fly, z, front * (x > -0.002) * (z > hip - 0.065) * (z < belt - 0.02), 0.0, False)                         # bragueta
        t = np.clip((belt - 0.018 - z) / 0.115, 0, 1); slant = ax - (0.066 + 0.052 * t ** 0.8); seam(leg, slant, z, front * smooth(1.0, 0.97, t) * smooth(0, 0.03, t), 0.0028, False); c *= (1 - 0.22 * np.exp(-((slant - 0.0025) / 0.003) ** 2) * leg * front * (t > 0.03) * (t < 0.97))[:, None]
        if G["knee"]:
            kx, kz = (ax - knee[0]) / 0.047, (z - knee[2] - 0.006) / 0.086; d = ((np.abs(kx) ** 4 + np.abs(kz) ** 4) ** 0.25 - 1) * 0.050; on = leg * smooth(0.012, -0.006, y - cy); panel(on, d, 0.84); seam(on, d + 0.0034, np.arctan2(kz, kx) * 0.06, 1.0, 0.0, False)
            for q in (-0.028, 0.0, 0.028): seam(on, z - knee[2] - 0.006 - q, x, smooth(-0.006, -0.009, d), 0.0014)
        if outer.any():
            lo, hi = z[outer].min(), z[outer].max(); seam(outer, z - lo - 0.010, np.arctan2(x, -y) * 0.14, 1.0, 0.0, False); seam(outer, side, z, smooth(hi - 0.10, hi - 0.13, z) * 1.0); seam(outer, x, z, rear * 1.0)
            if G.get("webbing"):                                                    # cintas cosidas del chaleco, con sus pasadores
                for q in np.arange(lo + 0.045, hi - 0.075, 0.034): d = np.abs(z - q) - 0.0095; on = outer * (smooth(0.045, 0.055, ax)) * (np.abs(z - q) < 0.02); on = on * (lum < 0.33); panel(on, d, 0.80); seam(on, d + 0.0022, x, 1.0, 0.0, False); seam(on, ((ax + 0.019) % 0.038) - 0.019, z, d < -0.001, 0.0, False)
    # ---------------- trama
    if not G["only"]: yy, xx = np.nonzero(ok); tw = np.sin((xx + yy) * 2 * np.pi / 3.2); H += soft * (0.00011 * tw + R.normal(0, 0.00005, len(Q))); c *= (1 + soft * (0.032 * tw + R.normal(0, 0.020, len(Q))))[:, None]
    # ---------------- relieve a mapa de normales, sin saltos en el borde de cada pieza
    c = np.clip(c, 0, 1); C[ok, :3] = c; X = np.zeros((W, W)); X[ok] = H; full = ok.copy()
    for _ in range(4):
        w = np.zeros((W, W)); a = np.zeros((W, W))
        for d_, e_ in ((1, 0), (-1, 0), (0, 1), (0, -1)): r = np.roll(full, (d_, e_), (0, 1)); w += r; a += np.roll(X, (d_, e_), (0, 1)) * r
        new = ~full & (w > 0); X[new] = a[new] / w[new]; C[new, :3] = sum(np.roll(C[..., :3], q, (0, 1))[new] * np.roll(full, q, (0, 1))[new][:, None] for q in ((1, 0), (-1, 0), (0, 1), (0, -1))) / w[new][:, None]; full |= new
    dx = np.linalg.norm(np.diff(pos, axis=1), axis=2); px = float(np.nanmedian(dx[dx < 0.004])); g1, g0 = np.gradient(X, px); g0, g1 = np.clip(g0, -1.2, 1.2), np.clip(g1, -1.2, 1.2); v = NM[ok][:, :3] * 2 - 1; v[:, 0] -= g0[ok]; v[:, 1] -= g1[ok]; NM[ok, :3] = v / np.linalg.norm(v, axis=1, keepdims=True) * 0.5 + 0.5; m[:, 3] = np.clip(m[:, 3] * (1 + 0.25 * soft * n2) + 0.05 * wear, 0, 1); M[ok] = m; print("TELA", name, "píxel %.2f mm" % (1000 * px), "piezas", len(isl))

    # ---------------- piezas cosidas
    if not G["only"]:
        busy = ok.copy()
        for b in bodies[1:]: sl = next(i for i, q in enumerate(b.data.materials) if q.name.endswith("_Ropa")); busy |= ~np.isnan(vanesa.raster(b.data, verts(b), lambda t: t.material_index == sl, W, W, 0.02)[..., 0])
        def room(*sizes): x0, y0, n, _ = vanesa.free_rect(busy, [(q, q) for q in sizes], 3); busy[y0 - 3:y0 + n + 3, x0 - 3:x0 + n + 3] = True; return x0, y0, n
        med = lambda on: np.median(c[on], 0) if on.sum() > 50 else np.median(c[K == 1], 0)
        low, top = med(leg & (z > knee[2] + 0.1) & (y > 0)), med((outer if outer.any() and name == "Investigador" else body) & (y > 0)); sw = [np.array(q) / 255 for q in (RED, STEEL, BRASS, DARK)] + [low, low * 0.80, top, top * 0.80]
        pk, pl, spots = room(112, 96, 80, 64), room(80, 64, 48), room(48, 40, 32)
        def tile(r, base, flap, plain=False):
            px_, py, n = r; a, t = np.meshgrid((np.arange(n) + 0.5) / n, (np.arange(n) + 0.5) / n); mm = 0.10 / n; e = np.minimum(np.minimum(a, 1 - a), np.minimum(t, 1 - t)) * n * mm; L = np.zeros((n, n)); q = np.repeat(base[None], n * n, 0).reshape(n, n, 3) * (1 + 0.03 * np.sin((a + t) * n * 2 * np.pi / 3) + R.normal(0, 0.02, (n, n)))[..., None]
            def st(d, al, on=1.0): nonlocal q, L; k = np.exp(-(d / 0.0009) ** 2) * (np.abs((al * 0.10 / 0.0060) % 1 - 0.5) < 0.31) * on; q = q + (np.clip(base * 1.30 + 0.10, 0, 0.86) - q) * (0.8 * k)[..., None]; L += 0.0004 * k - 0.0003 * np.exp(-(d / 0.002) ** 2) * on
            al = np.where(np.minimum(a, 1 - a) < np.minimum(t, 1 - t), t, a); st(e - 0.0040, al); q *= (1 - 0.34 * smooth(0.0022, 0.0, e))[..., None]; q *= (1 + 0.05 * smooth(0.004, 0.010, e) * smooth(0.02, 0.01, e))[..., None]
            if flap: f = t > 0.64; q = np.where(f[..., None], q * 0.93, q); q *= (1 - 0.48 * smooth(0.54, 0.64, t) * ~f)[..., None]; st((t - 0.64) * 0.10 - 0.0036, a, f); L += 0.0018 * smooth(0.633, 0.645, t); b = np.hypot(a - 0.5, t - 0.73) * 0.10; k = smooth(0.0058, 0.0050, b); q += (sw[1] * (1.05 - 0.45 * smooth(0.0032, 0.0040, b)[..., None]) - q) * k[..., None]; L += 0.0014 * k
            elif not plain: st((1 - t) * 0.10 - 0.012, a); st((t - 0.42 - 0.28 * np.abs(a - 0.5)) * 0.10, a)
            z_ = np.s_[py - 2:py + n + 2, px_ - 2:px_ + n + 2]; C[z_][..., :3] = np.pad(np.clip(q, 0, 1), ((2, 2), (2, 2), (0, 0)), "edge"); h1, h0 = np.gradient(L, mm); w = np.stack([-h0, -h1, np.ones_like(L)], -1); NM[z_][..., :3] = np.pad(w / np.linalg.norm(w, axis=-1, keepdims=True) * 0.5 + 0.5, ((2, 2), (2, 2), (0, 0)), "edge"); M[z_] = (0, 0.95, 0, 0.15)
        tile(pk, low, G["back"] == "flap"); tile(pl, top, False, True); q = spots[2] // 4
        for i, col in enumerate(sw): a, b = spots[0] + (i % 4) * q, spots[1] + (i // 4) * q; C[b:b + q, a:a + q, :3] = col; NM[b:b + q, a:a + q, :3] = (0.5, 0.5, 1); M[b:b + q, a:a + q] = (0.7 if i in (1, 2) else 0, 1, 0, 0.55 if i in (1, 2) else 0.2)
        spot = lambda i: np.array([(spots[0] + (i % 4 + 0.5) * q) / W, (spots[1] + (i // 4 + 0.5) * q) / W]); rect = lambda r: ((r[0] + 0.5) / W, (r[1] + 0.5) / W, (r[0] + r[2] - 0.5) / W, (r[1] + r[2] - 0.5) / W)
        for level, b in enumerate(bodies[:2]): sew(name, G, b, level, spot, rect(pk), rect(pl), belt, hip, k_, sho)
    for im, X in ((ic, C), (in_, NM), (im_, M)): png(bpy.path.abspath(im.filepath), X[::-1, :, : 4 if im is im_ else 3]); im.reload()


def sew(name, G, o, level, spot, pk, pl, belt, hip, k_, sho):
    me = o.data; P = verts(o); fine = level == 0; vm = np.zeros(len(P), int); Z = np.array([0, 0, 1.0])
    for p in me.polygons: vm[list(p.vertices)] = p.material_index
    slot = next(i for i, m in enumerate(me.materials) if m.name.endswith("_Ropa")); isl = [I for I in vanesa.islands(me) if vm[I[0]] == slot]; ext = [np.ptp(P[I], axis=0) for I in isl]; big = int(np.argmax([e[2] for e in ext])); L = limbs(o, ("Arm", "Hand")); on = lambda sel: np.isin(np.arange(len(P)), np.concatenate(sel)) if len(sel) else np.zeros(len(P), bool)
    suit = on([isl[big]]); outer = on([I for i, (I, e) in enumerate(zip(isl, ext)) if i != big and e[0] > 0.27 and e[2] > 0.20]); belts = on([I for I, e in zip(isl, ext) if e[0] > 0.25 and e[2] < 0.10 and abs(P[I][:, 2].mean() - belt) < 0.09]); all_ = vm == slot; body = suit & (L < 0.1); parts = []
    ts, tall, tb = surface(me, P, body), surface(me, P, all_ & (L < 0.1)), surface(me, P, (body | belts | outer) & (L < 0.1)); tc = surface(me, P, (body | belts) & (L < 0.1))
    def add(piece, W_): parts.append((*piece, *W_))
    def stiff(at, n, src): w = soft_weights(o, src, None, P, np.asarray(at)[None]); return np.repeat(w[0], n, 0), w[1]
    src = np.nonzero(body)[0]; C0 = np.array([0, 0.0, 0])
    def hit(tree, deg, z): d = np.array([math.sin(math.radians(deg)), -math.cos(math.radians(deg)), 0]); h = tree.ray_cast(Vector(C0 + Z * z + d * 0.4), Vector(-d), 0.4); return (np.array(h[0]), d, np.array(h[1])) if h[0] is not None else (None, d, None)
    def clear(at, d): h = tall.ray_cast(Vector(at + d * 0.10), Vector(-d), 0.2)[0]; return h is not None and np.linalg.norm(np.array(h) - at) < 0.006
    def button(at, n, r, col, W_=None): k = rod([at - n * 0.001, at + n * 0.0014, at + n * 0.0022], np.array([r, r, r * 0.8]), 12 if fine else 6, spot(col)); add(k, W_(len(k[0])) if W_ else stiff(at, len(k[0]), src))
    if G["back"]:
        for s in (1, -1):
            h = ts.ray_cast(Vector((s * 0.076 * k_, 0.4, hip - 0.030)), Vector((0, -1, 0)), 0.4)
            if h[0] is None: continue
            at, n = np.array(h[0]), np.array([s * 0.22, 1.0, 0.0]); piece = patch(ts, at, n, 0.080, 0.088, 0.0030, *((9, 9) if fine else (4, 4)), pk, 0.0012); add(piece, soft_weights(o, src, None, P, piece[0]))
            if fine and G["back"] == "open":
                for e in (-0.036, 0.036): h2 = ts.ray_cast(Vector((at[0] + e, 0.4, at[2] + 0.040)), Vector((0, -1, 0)), 0.4); button(np.array(h2[0]) + np.array(h2[1]) * 0.0030, np.array(h2[1]), 0.0022, 2)
    if G["loops"] and belts.any():
        zb = P[belts][:, 2].mean()
        for deg in (-38, 38, -100, 100, -150, 150, 180):
            at, d, n = hit(tc, deg, zb)                                              # si el chaleco tapa el cinturón, ahí no hay trabilla
            if at is None or not clear(at, d): continue
            n = d * 1.0; piece = patch(tc, at, n, 0.013, 0.050, 0.0024, 2, 7 if fine else 3, (*spot(5), *spot(5))); add(piece, soft_weights(o, src, None, P, piece[0]))
    if G.get("thigh"):
        for s in (1, -1):
            h = ts.ray_cast(Vector((s * 0.4, -0.004, 0.655 * k_)), Vector((-s, 0, 0)), 0.4)[0]
            if h is not None: piece = patch(ts, np.array(h), (s, -0.12, 0), 0.090, 0.112, 0.0052, *((9, 9) if fine else (4, 4)), pk, 0.0045); add(piece, soft_weights(o, src, None, P, piece[0]))
    if G.get("belt") :                                                              # trabilla trasera de la bata, con dos botones
        at, d, n = hit(tb, 180, 1.075); piece = patch(tb, at, (0, 1, 0), 0.150, 0.034, 0.0030, 11 if fine else 5, 4 if fine else 2, pl); add(piece, soft_weights(o, src, None, P, piece[0]))
        for s in (-1, 1): h = tb.ray_cast(Vector((s * 0.060, 0.4, 1.075)), Vector((0, -1, 0)), 0.4); button(np.array(h[0]) + np.array(h[1]) * 0.0036, np.array(h[1]), 0.0070, 3)
    if G.get("shoulder"):                                                           # hombreras abotonadas
        tt = surface(me, P, suit)
        for s in (1, -1):
            X = np.linspace(0.088, 0.150, 8 if fine else 4) * k_; rows = []
            for x in X:
                row = []
                for e in (-0.0175, -0.0165, 0.0165, 0.0175): h = tt.ray_cast(Vector((s * x, 0.004 + e, 1.7)), Vector((0, 0, -1)), 0.5); row.append(np.array(h[0]) + np.array(h[1]) * (0.0042 if abs(e) < 0.017 else -0.001))
                rows.append(row)
            from medica import faces, oriented
            V = np.array(rows).reshape(-1, 3); F, N = oriented(V, faces(len(X), 4), Z); x0, y0, x1, y1 = pl; U = np.array([[x0 + (x1 - x0) * t, y0 + (y1 - y0) * u] for t in np.linspace(0, 1, len(X)) for u in (0, 0.03, 0.97, 1)]); add((V, N, F, U), soft_weights(o, np.nonzero(suit)[0], None, P, V)); h = tt.ray_cast(Vector((s * 0.100 * k_, 0.004, 1.7)), Vector((0, 0, -1)), 0.5); W_ = lambda n: stiff(np.array(h[0]), n, np.nonzero(suit)[0]); button(np.array(h[0]) + np.array(h[1]) * 0.0048, np.array(h[1]), 0.0052, 2, W_)
    attach(o, parts); print("TELA", o.name, "piezas", len(parts), tris(o))
