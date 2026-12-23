"""Melena de hebras: cada mechón nace en el cuero cabelludo, sigue la cabeza y cae por su peso.

La versión detallada son hebras finas; la del juego, una tira por mechón (la transparencia sale del horneado).
"""
from equipo import *


def melena(name, trees, scalp, eye, color, *, part=0.018, count=170, length=(0.30, 0.38), width=0.011, wave=0.0025, curl=0.09, strands=46, lift=(0.002, 0.010), back=0.8, gravity=0.16, seed=3, floor=1.40, tips=None, puff=0.0, baby=26, seg=13):
    ex, ey, ez = eye; R = np.random.default_rng(seed); me = scalp.data
    c = np.array([p.center for p in me.polygons]); a = np.array([p.area for p in me.polygons]); nr = np.array([p.normal for p in me.polygons]); ax = np.abs(c[:, 0])
    ok = (c[:, 2] - ez - hairline(c[:, 1], ey, ax) > 0.003) & (c[:, 2] > 1.52) & (ax < 0.0785) & (c[:, 2] > ez - 0.02 - 0.05 * (c[:, 1] > ey + 0.12)); w = a * ok * (1 + 2.0 * (c[:, 2] > ez + 0.05) + 2.5 * (np.abs(c[:, 0] - part) < 0.02) + 2.0 * (c[:, 2] - ez - hairline(c[:, 1], ey, ax) < 0.014) * (c[:, 2] > ez + 0.03)); idx = []
    for i in R.choice(len(c), 6000, p=w / w.sum()):                       # raíces repartidas, sin amontonarse
        if all(((c[i] - c[j]) ** 2).sum() > 0.0080 ** 2 for j in idx): idx.append(i)
        if len(idx) >= count: break
    edge = ok & (c[:, 2] - ez - hairline(c[:, 1], ey, ax) < 0.009) & (c[:, 2] > ez + 0.02); first = len(idx); bi = []
    for i in R.permutation(np.where(edge)[0]):                              # pelillos cortos en el borde de la frente
        if all(((c[i] - c[j]) ** 2).sum() > 0.0065 ** 2 for j in bi): bi.append(i)
        if len(bi) >= baby: break
    idx += bi
    HV, HF, HC, HR, LV, LF = [], [], [], [], [], []; nh = 0; nl = 0; lost = 0
    for n_i, i in enumerate(idx):
        short = n_i >= first; s = 1.0 if c[i, 0] > part else -1.0; off = R.uniform(*lift); off0 = off; L = R.uniform(0.07, 0.12) if short else R.uniform(*length); off = off0 = 0.0012 if short else off; step = 0.010; p = Vector(c[i]) + Vector(nr[i]) * off
        fr = float(smooth(ey + 0.075, ey + 0.015, np.array([c[i, 1]]))[0]); sd = float(smooth(ey + 0.125, ey + 0.045, np.array([c[i, 1]]))[0]); sx = s * sd + (1 - sd) * float(np.clip((c[i, 0] + R.normal(0, 0.012)) / 0.10, -1, 1)); d = Vector((sx, back * (0.6 + 0.8 * fr), 0.10)).normalized(); path = [p.copy()]; free = fr > 0.3 and R.random() < 0.30; ph = R.uniform(0, 6.28)
        for k in range(int(L / step)):
            on = p.z > ez - 0.005; g = gravity * (0.55 if p.z > ez + 0.05 else 1.0 if on else 2.6); d = Vector((d.x, d.y, d.z - g)) if on else Vector((d.x * 0.70, d.y * 0.70, d.z - g)); d.normalize()
            if p.y < ey + 0.058 and p.z > (ez + 0.028 if free else ez - 0.16) and abs(p.x) < 0.074: d = (d + Vector((s * 0.12, 0.16, 0))).normalized()     # despeja la cara
            off = off0 + puff * (0.35 + 0.65 * fr) * float(smooth(0, 4, np.array([k]))[0] * smooth(20, 6, np.array([k]))[0])          # volumen en la raíz
            if 1.38 < p.z < ez - 0.075 and p.y < 0.03: d = (d + Vector((0, 0.45, 0))).normalized()                            # por detrás del hombro
            q = p + d * step
            if on:                                                          # asentado sobre la cabeza hasta la altura de las orejas
                h, n_, _, dist = trees[0].find_nearest(q)
                if h is not None: q = h + n_ * (off + 0.004 * float(smooth(ez + 0.06, ez, np.array([q.z]))[0]))
            for t in trees:
                h, n_, _, dist = t.find_nearest(q)
                if h is not None and dist < 0.045 and (q - h).dot(n_) < off: q = h + n_ * off
            d = ((q - p).normalized() * 0.8 + d * 0.2).normalized(); p = q; path.append(p.copy())
            if p.z < floor: break
        if len(path) < 6: continue
        P = np.array(path); 
        for _ in range(16): P[1:-1] = (P[:-2] + 2 * P[1:-1] + P[2:]) / 4
        if ((P[:, 2] < ez - 0.012) & (P[:, 2] > ez - 0.19) & (P[:, 1] < ey + 0.088)).any(): lost += 1; continue      # ningún mechón cae por delante de la oreja
        def frame_at(m):
            t = np.linspace(0, 1, m); u = np.linspace(0, 1, len(P)); C = np.stack([np.interp(t, u, P[:, j]) for j in range(3)], 1); T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
            N = C - np.array([0, ey + 0.090, 0]); N[:, 2] = np.where(C[:, 2] > ez + 0.01, C[:, 2] - ez - 0.01, 0); N -= T * (N * T).sum(1, keepdims=True); N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9
            return t, C, T, N, np.cross(T, N)
        W = width * R.uniform(0.75, 1.25); total = len(P) * step; prof = lambda t: 0.30 + 0.70 * smooth(0, 0.25, t) - 0.50 * smooth(0.60, 1.0, t)
        def wavy(t, C, N, B, amp): z = t * total / curl * 2 * math.pi + ph; e = smooth(0.12, 0.45, t) * amp; return C + B * (e * np.sin(z))[:, None] + N * (e * (0.6 + 0.6 * np.cos(z)))[:, None]
        t, C, T, N, B = frame_at(36); C = wavy(t, C, N, B, wave); tint = R.uniform(0.80, 1.18)
        for _ in range(strands if not short else strands // 2):
            o = R.uniform(-1, 1); dp = R.normal(0, 0.0014); end = R.uniform(0.72, 1.0); tt = t * end; b2, f2 = R.uniform(0, 6.28), R.uniform(1.0, 2.2); r = 0.00062 * R.uniform(0.7, 1.3) * (1 - 0.85 * smooth(0.75, 1.0, t)) * (0.25 + 0.75 * smooth(0, 0.10, t))
            ip = lambda X: np.stack([np.interp(tt, t, X[:, j]) for j in range(3)], 1); q, n_, b = ip(C), ip(N), ip(B)
            q = q - ip(T) * (R.uniform(-0.003, 0.012) * (1 - smooth(0, 0.12, tt)))[:, None]; q = q + b * (o * W * prof(tt) + 0.0011 * np.sin(tt * f2 * 6.28 + b2))[:, None] + n_ * (dp * (0.5 + tt) + (1 - o * o) * 0.0022)[:, None]
            if R.random() < 0.07: q += (b * R.normal(0, 0.007) + n_ * abs(R.normal(0, 0.004))) * (smooth(0.35, 1.0, tt) ** 1.5)[:, None]          # hebra rebelde
            til = R.normal(0, 0.45) + 0.7 * o; e = b * math.cos(til) - n_ * math.sin(til); HV.append(np.stack([q - e * r[:, None], q + e * r[:, None]], 1).reshape(-1, 3))
            k = np.arange(35) * 2 + nh; HF.append(np.stack([k, k + 1, k + 3, k + 2], 1)); nh += 72
            br = tint * R.uniform(0.62, 1.38) * (0.55 + 0.45 * smooth(0, 0.22, tt) + 0.22 * smooth(0.6, 1.0, tt)); warm = R.uniform(-0.06, 0.06); base_ = flat(36, color) if tips is None else mix(flat(36, color), tips, smooth(0.18, 0.85, tt + R.normal(0, 0.10))); cc = base_ * br[:, None] * np.array([1 + warm, 1, 1 - warm]); HC.append(np.repeat(cc, 2, 0)); HR.append(np.full(72, R.uniform(0.58, 0.78)))
        t, C, T, N, B = frame_at(5 if short else seg); C = wavy(t, C, N, B, wave) + N * (0.0015 - 0.0042 * (1 - smooth(0, 0.09, t)))[:, None];   # la raíz nace dentro de la cabeza
        ww = (W * 1.05 * prof(t))[:, None]; LV.append(np.stack([C - B * ww, C + B * ww], 1).reshape(-1, 3)); k = np.arange(len(t) - 1) * 2 + nl; LF.append(np.stack([k, k + 1, k + 3, k + 2], 1)); nl += 2 * len(t)
    def build(n, V, F):
        V, F = np.concatenate(V), np.concatenate(F); m = bpy.data.meshes.new(n); m.vertices.add(len(V)); m.vertices.foreach_set("co", V.ravel().astype(np.float32)); m.loops.add(F.size); m.loops.foreach_set("vertex_index", F.ravel().astype(np.int32)); m.polygons.add(len(F)); m.polygons.foreach_set("loop_start", np.arange(0, F.size, 4, dtype=np.int32)); m.update(calc_edges=True)
        o = bpy.data.objects.new(n, m); bpy.context.scene.collection.objects.link(o); return o
    hi, lo = build(name + "h", HV, HF), build(name, LV, LF); paint(hi, np.concatenate(HC), np.concatenate(HR)); add(name, hi, lo, "Cabeza")
    k = smooth(1.45, 1.56, verts(lo)[:, 2]); set_weights(lo, np.c_[k, (1 - k) * 0.45, (1 - k) * 0.55], ["SW_Head", "SW_Neck", "SW_Chest"]); print("MELENA", len(idx) - lost, "descartados", lost, "mechones", tris(lo), "triángulos en juego", tris(hi), "detallada"); return lo
