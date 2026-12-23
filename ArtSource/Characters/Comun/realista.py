"""Paso 1, personajes realistas: cuerpo de MPFB, ropa con caída simulada y equipo.  blender -b --python realista.py -- <carpeta Comun> <Nombre> <salida.blend>

Deja las mismas piezas (detallada y ligera) que modelar.py, así que después vale hornear.py.
"""
import sys; HERE, NAME, OUT = sys.argv[sys.argv.index("--") + 1:][:3]; sys.path.insert(0, HERE)
from personajes import *
from humano import *
import ropa, time
t0 = time.time(); QUICK = int(os.environ.get('RAPIDO', 0))                       # RAPIDO=1: menos detalle, para probar formas
def say(*a): print("PASO", round(time.time() - t0), *a)


# ============================================================ tela
def field(o, name, values):
    if name in o.vertex_groups: o.vertex_groups.remove(o.vertex_groups[name])
    g = o.vertex_groups.new(name=name)
    for i in np.nonzero(values > 0)[0]: g.add([int(i)], float(min(values[i], 1)), "REPLACE")


def simulate(o, colliders, frames=45, pin=None, bend=0.6, mass=0.22, gap=0.004, extra_=0.0):
    """Deja caer la prenda sobre el cuerpo. Solo cambia su forma."""
    sc = bpy.context.scene; tmp = join([copy(c, "choque") for c in colliders]); tmp.vertex_groups.clear(); tmp.modifiers.new("C", "COLLISION"); tmp.collision.thickness_outer = gap; tmp.collision.cloth_friction = 12
    if pin is not None: field(o, "fijo", pin)
    m = o.modifiers.new("Tela", "CLOTH"); s = m.settings; s.quality = 7 - 2 * QUICK; s.mass = mass; s.tension_stiffness = s.compression_stiffness = 18; s.shear_stiffness = 6; s.bending_stiffness = bend; s.tension_damping = s.compression_damping = 12; s.air_damping = 2.5; s.shrink_min = -extra_
    if pin is not None: s.vertex_group_mass = "fijo"; s.pin_stiffness = 1
    k = m.collision_settings; k.collision_quality = 3; k.distance_min = 0.003; k.use_self_collision = True; k.self_distance_min = 0.003; m.point_cache.frame_start, m.point_cache.frame_end = 1, frames; sc.frame_start, sc.frame_end = 1, frames
    for f in range(1, frames + 1): sc.frame_set(f)
    P = np.empty(len(o.data.vertices) * 3); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); e.data.vertices.foreach_get("co", P); o.modifiers.remove(m); sc.frame_set(1); before = verts(o); set_verts(o, P.reshape(-1, 3)); bpy.data.objects.remove(tmp)
    if pin is not None: o.vertex_groups.remove(o.vertex_groups["fijo"])
    say("tela", o.name, len(P) // 3, "movida %.1f cm" % (100 * np.abs(P.reshape(-1, 3) - before).max())); return o


def hem(o, width=0.012, thick=0.0035):
    """Dobladillo: el borde se vuelve hacia dentro, para que la tela tenga grosor."""
    N = normals(o); bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); edges = [e for e in bm.edges if e.is_boundary]; r = bmesh.ops.extrude_edge_only(bm, edges=edges); new = [g for g in r["geom"] if isinstance(g, bmesh.types.BMVert)]
    old = {v: next(e.other_vert(v) for e in v.link_edges if e.other_vert(v) not in set(new)) for v in new}
    inner = {v: sum((e.other_vert(u).co for e in u.link_edges if e.other_vert(u) not in old and not e.is_boundary and e.other_vert(u) not in old.values()), Vector()) for v, u in old.items()}
    for v, u in old.items():
        n = sum(e.other_vert(u) not in old and not e.is_boundary and e.other_vert(u) not in old.values() for e in u.link_edges); d = (inner[v] / n - u.co).normalized() if n else Vector(); v.co = u.co + d * width - Vector(N[u.index]) * thick
    bm.to_mesh(o.data); bm.free(); return o


def cut_at(o, field_of):
    """Recorta la malla por la línea donde field_of(P) pasa a ser positivo: borde limpio, no dentado."""
    f = field_of(verts(o)); bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); F = {v: f[v.index] for v in bm.verts}
    for e in list(bm.edges):                                                          # los vértices casi en la línea se llevan a ella, para no dejar astillas
        a, b = e.verts
        if F[a] * F[b] < 0:
            t = F[a] / (F[a] - F[b])
            if t < 0.2: a.co = a.co.lerp(b.co, t); F[a] = 0
            elif t > 0.8: b.co = b.co.lerp(a.co, 1 - t); F[b] = 0
    for e in [e for e in bm.edges if F[e.verts[0]] * F[e.verts[1]] < 0]: a, b = e.verts; t = F[a] / (F[a] - F[b]); _e, v = bmesh.utils.edge_split(e, a, t); F[v] = 0
    bmesh.ops.connect_verts(bm, verts=[v for v in bm.verts if F[v] == 0], check_degenerate=True)
    bmesh.ops.delete(bm, geom=[q for q in bm.faces if sum(F[v] for v in q.verts) >= 0], context="FACES"); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS"); bm.to_mesh(o.data); bm.free(); return o


def garment_part(body, name, test, level=1):
    o = keep_faces(copy(body, name), test(np.array([p.center for p in body.data.polygons]))); return subdivide(o, level)


def biggest(o):
    """Solo la pieza mayor."""
    bm = bmesh.new(); bm.from_mesh(o.data); seen, best = set(), []
    for v in bm.verts:
        if v in seen: continue
        st, isl = [v], []; seen.add(v)
        while st:
            x = st.pop(); isl.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y not in seen: seen.add(y); st.append(y)
        if len(isl) > len(best): best = isl
    k = set(best); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in k], context="VERTS"); bm.to_mesh(o.data); bm.free(); return o


def straight(P, z0, z1, cy, keep=0.10):
    """Radio del tronco sin entrar en la cintura ni bajo el pecho: la prenda cuelga recta entre los puntos que más salen."""
    a = np.arctan2(P[:, 0], -(P[:, 1] - cy)); r = np.hypot(P[:, 0], P[:, 1] - cy); na, nz = 48, 40; Z = np.linspace(z0, z1, nz); R = np.zeros((na, nz)); ia = np.round((a + np.pi) / (2 * np.pi) * na).astype(int) % na
    for i in range(na):
        near = np.minimum((ia - i) % na, (i - ia) % na) <= 1
        for j, z in enumerate(Z): m = near & (np.abs(P[:, 2] - z) < 0.022); R[i, j] = r[m].max() if m.any() else np.nan
        ok = ~np.isnan(R[i]); R[i] = np.interp(Z, Z[ok], R[i, ok]); H = [0]                 # envolvente convexa a lo alto
        for j in range(1, nz):
            while len(H) > 1 and (R[i, H[-1]] - R[i, H[-2]]) * (Z[j] - Z[H[-2]]) <= (R[i, j] - R[i, H[-2]]) * (Z[H[-1]] - Z[H[-2]]): H.pop()
            H.append(j)
        R[i] = np.interp(Z, Z[H], R[i, H])
    for _ in range(6): R = R * 0.5 + 0.25 * (np.roll(R, 1, 0) + np.roll(R, -1, 0))
    fa = (a + np.pi) / (2 * np.pi) * na; i = np.floor(fa).astype(int); f = fa - i; j = np.clip((P[:, 2] - z0) / (z1 - z0) * (nz - 1), 0, nz - 1.001); jj = j.astype(int); g = j - jj; at_ = lambda p, q: R[p % na, q]
    return r, (at_(i, jj) * (1 - f) + at_(i + 1, jj) * f) * (1 - g) + (at_(i, jj + 1) * (1 - f) + at_(i + 1, jj + 1) * f) * g


# ============================================================ piel
def skin_color(o, tint, tex): c = sample(tex, vertex_uv(o))[:, :3]; return c * np.array(tint)


def uncovered(body, cover, rings=2):
    """Caras de piel que no tapa la ropa, con un margen por debajo del borde."""
    trees = [bvh(c) for c in cover]; P, N = verts(body), normals(body); hid = np.zeros(len(P), bool)
    for i, (p, n) in enumerate(zip(P, N)):
        if not (p[2] > 0.5): continue
        hid[i] = any(t.ray_cast(Vector(p), Vector(n), 0.09)[0] is not None for t in trees)
    hid[P[:, 2] <= 0.5] = True; F = [list(p.vertices) for p in body.data.polygons]; show = ~hid
    for _ in range(rings):
        s = show.copy()
        for f in F:
            if show[f].any(): s[f] = True
        show = s
    return np.array([show[f].all() for f in F]), hid


def person_skin(body, G, extra, J, tint, hair, cover, under):
    """Cabeza con el escote, brazos y ojos, con la piel fotográfica de MakeHuman."""
    tex = bpy.data.images["piel"]; faces, hid = uncovered(body, cover); cen = np.array([p.center for p in body.data.polygons]); W, names = weights(body); arm_w = W[:, [i for i, n in enumerate(names) if any(k in n for k in ("UpperArm", "LowerArm", "Hand", "Index", "Fingers", "Thumb"))]].sum(1); fa = np.array([arm_w[list(p.vertices)].mean() for p in body.data.polygons])
    n = len(body.data.vertices)
    for g in ("lips", "scalp", "ears"): v = np.zeros(n); v[G[g]] = 1; field(body, "_" + g, v)
    field(body, "_bajo", hid.astype(float)); eyes = extra["Ojos"]; E = verts(eyes); al = sample(bpy.data.images["iris"], vertex_uv(eyes)); keep_faces(eyes, np.array([al[list(p.vertices), 3].min() > 0.5 for p in eyes.data.polygons])); E = verts(eyes); L = E[E[:, 0] > 0]; eye = np.array([(L[:, 0].min() + L[:, 0].max()) / 2, L[:, 1].min(), (L[:, 2].min() + L[:, 2].max()) / 2]); brow = extra["Ceja"]; bt = bvh(brow); buv = vertex_uv(brow); bim = image(brow, "eyebrow")
    def clean(o):
        for g in ("_lips", "_scalp", "_ears", "_bajo"):
            if g in o.vertex_groups: o.vertex_groups.remove(o.vertex_groups[g])
    def make(name, faces_, level):
        base = keep_faces(copy(body, name + "b"), faces_); low = take(base, "_bajo"); set_verts(base, verts(base) - normals(base) * (0.0045 * low)[:, None]); lo = copy(base, name); hi = subdivide(copy(base, name + "h"), level - QUICK); P, N = verts(hi), normals(hi); C = skin_color(hi, tint, tex); lips, scalp = take(hi, "_lips"), take(hi, "_scalp")
        lum = C.mean(1); h = 0.00009 * noise(P, 700, 8) + 0.00006 * noise(P, 1500, 4)
        if name == "Cabeza":
            C = mix(C, np.asarray(hair) * 0.55, 0.93 * smooth(0.25, 0.75, scalp + 0.18 * noise(P * [300, 60, 60], 1, 3)))
            hb = bvh(extra["Melena"]); up = np.nonzero(P[:, 2] > eye[2] + 0.025)[0]; under_ = np.zeros(len(P))       # bajo la melena, cuero cabelludo de su color: por las rendijas no asoma piel
            under_[up] = [hb.ray_cast(Vector(P[i]) - Vector(N[i]) * 0.004, Vector(N[i]), 0.045)[0] is not None for i in up]; C = mix(C, np.tile(rgb(80, 60, 44) * 0.75, (len(P), 1)), under_); scalp = np.maximum(scalp, under_)
            near = np.nonzero((np.abs(P[:, 2] - eye[2] - 0.018) < 0.028) & (P[:, 1] < eye[1] + 0.035))[0]
            for i in near:                                                            # cejas pelo a pelo, pintadas en la piel
                q, m, f, d = bt.find_nearest(Vector(P[i]), 0.010)
                if q is None or (d > 0.0015 and abs((Vector(P[i]) - q).dot(m)) < 0.6 * d): continue      # más allá del borde de la ceja no hay pelo
                ix = list(brow.data.polygons[f].vertices); V_ = np.array([brow.data.vertices[k].co for k in ix]); w = None
                A = np.vstack([V_.T, np.ones(len(ix))]); w, *_ = np.linalg.lstsq(A, np.r_[np.array(q), 1], rcond=None); near_uv[i] = w @ buv[ix]
            I = np.array(sorted(near_uv)); a = sample(bim, np.array([near_uv[i] for i in I]))[:, 3] if len(I) else np.zeros(0)
            if len(I): C[I] = mix(C[I], np.asarray(hair) * 0.42, 0.95 * smooth(0.06, 0.45, a)); h[I] += 0.0004 * a
        rough = 0.50 - 0.13 * lips + 0.06 * noise(P, 90, 6) + 0.30 * smooth(0.3, 0.7, scalp) * (name == "Cabeza"); set_verts(hi, P + N * h[:, None]); paint(hi, C, rough, 0, 0.22 * (1 - 0.5 * lips)); clean(hi); clean(lo); clean(base); bpy.data.objects.remove(base); add(name, hi, lo, "Cabeza"); say(name, tris(lo), tris(hi)); return lo
    near_uv = {}
    head = make("Cabeza", faces & (fa < 0.4) & (cen[:, 2] > 1.2), 4); left = make("Antebrazo", faces & (fa >= 0.4) & (cen[:, 0] > 0), 3); mirrored("Antebrazo")
    hi = subdivide(copy(eyes, "oh"), 2); c = sample(bpy.data.images["iris"], vertex_uv(hi))[:, :3]; q = verts(hi); shade_ = 1 - 0.45 * smooth(eye[2] + 0.002, eye[2] + 0.009, q[:, 2]); paint(hi, c * shade_[:, None] * 0.92, 0.10); lo = decimate(copy(eyes, "ol"), 900); rigid(lo, "SW_Head"); add("Ojos", hi, lo, "Cabeza"); return head, eye


def same_strap(name, target):
    """La cinta ligera sale de la detallada: apoyadas cada una por su cuenta se separaban y el horneado salía negro."""
    i = next(k for k, p in enumerate(PARTS) if p[0] == name); n, hi, lo, at = PARTS[i]; new = decimate(copy(hi, name + "l"), target); new.vertex_groups.clear(); weights_from(new, lo)
    for a_ in ("Col", "Mat"):
        if a_ in new.data.attributes: new.data.attributes.remove(new.data.attributes[a_])
    bpy.data.objects.remove(lo); new.name = name; PARTS[i] = type(PARTS[i])((n, hi, new, at))


def dye(name, stops):
    """Tiñe la melena de MakeHuman: conserva sus hebras y su transparencia; el color va de la raíz a las puntas."""
    im = bpy.data.images[name]; w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(h, w, 4); lum = a[..., :3].mean(2); m = a[..., 3] > 0.5; row = np.array([lum[y][m[y]].mean() if m[y].any() else 0.2 for y in range(h)]); k = np.ones(61) / 61
    low = np.stack([np.convolve(np.pad(lum[y], 30, "edge"), k, "valid") for y in range(h)]); d = np.clip(lum / np.maximum(low, 0.02), 0.45, 1.7); t = np.repeat(1 - (np.arange(h) / h)[:, None], w, 1); x = np.arange(w) / w; t = np.where(x > 0.62, (t - 0.11) / 0.61, t); big = np.interp(x, np.arange(0, 1.001, 0.02), np.random.default_rng(3).uniform(-0.09, 0.09, 51)); t = np.clip(t + big[None], 0, 1)
    S = np.array(stops) / 255; q = np.linspace(0, 1, len(S)); C = np.stack([np.interp(t, q, S[:, i]) for i in range(3)], 2) * (0.35 + 0.65 * d)[..., None]; a[..., :3] = np.clip(C, 0, 1); im.pixels.foreach_set(a.ravel()); im.update(); im.pack()


# ============================================================ uniforme sanitario
def scrubs(body, shoes, J, color, trim):
    """Pantalón recto y casaca de pico. Devuelve la casaca y el pantalón terminados (malla media)."""
    P = verts(body); hip, knee = J["SW_LeftUpperLeg"], J["SW_LeftLowerLeg"]; a, e = J["SW_LeftUpperArm"], J["SW_LeftLowerArm"]; u = (e - a).normalized(); La = (e - a).length
    sleeve = lambda c: (np.c_[np.abs(c[:, 0]), c[:, 1:]] - np.array(a)) @ np.array(u) / La
    W, names = weights(body); aw = W[:, [i for i, n in enumerate(names) if any(k in n for k in ("UpperArm", "LowerArm", "Hand", "Index", "Fingers", "Thumb"))]].sum(1); farm = np.array([aw[list(p.vertices)].mean() for p in body.data.polygons])
    inner = P[(np.abs(P[:, 0]) < 0.012) & (P[:, 2] > 0.6) & (P[:, 2] < 1.0)]; crotch = inner[:, 2].min(); say("entrepierna %.3f" % crotch, "cadera %.3f" % hip.z)
    # ---- pantalón ----
    p = garment_part(body, "Pantalon", lambda c: (c[:, 2] < 1.045) & (c[:, 2] > 0.03) & (farm < 0.3)); cut_at(p, lambda Q: 0.062 - Q[:, 2]); biggest(p); relax(p, 10, 0.5); Q = verts(p); N = normals(p); Q = Q + N * 0.006; leg = smooth(crotch + 0.02, crotch - 0.10, Q[:, 2]); sg = np.sign(Q[:, 0]) + (Q[:, 0] == 0); yc = np.interp(Q[:, 2], [J["SW_LeftFoot"].z, knee.z, hip.z], [J["SW_LeftFoot"].y - 0.012, knee.y + 0.006, hip.y]); xc = sg * hip.x
    d = np.stack([Q[:, 0] - xc, Q[:, 1] - yc], 1); r = np.hypot(*d.T) + 1e-6; want = np.interp(Q[:, 2], [0.05, 0.30, knee.z, crotch - 0.08, crotch], [0.064, 0.060, 0.064, 0.078, 0.090]); R = np.maximum(r + 0.004, want); Q[:, :2] = np.where(leg[:, None] > 0, Q[:, :2] + d / r[:, None] * ((R - r) * leg)[:, None], Q[:, :2]); m = leg > 0.5; Q[m, 0] = sg[m] * np.maximum(np.abs(Q[m, 0]), 0.006); set_verts(p, Q); relax(p, 3, 0.4); smooth_border(p, 25)
    even(p, body, 6400); pin = smooth(0.985, 1.02, verts(p)[:, 2]); simulate(p, [body, shoes], 40, pin, 0.25, 0.25, extra_=0.018)
    # ---- casaca ----
    z0 = crotch + 0.090; neck = J["SW_Neck"]; ny, nz = neck.y, neck.z; vz = nz - 0.150
    def opening(Q):                                                                  # escote: óvalo al pie del cuello más el pico delantero
        e_ = (1 - np.hypot(Q[:, 0] / 0.078, (Q[:, 1] - ny - 0.004) / 0.074)) * 0.076; e_ = np.where(Q[:, 2] > nz - 0.12, e_, -1); v_ = np.where(Q[:, 1] < ny, (Q[:, 2] - vz - 1.55 * (np.hypot(Q[:, 0], 0.020) - 0.020)) / 1.85, -1); return np.maximum(e_, v_)
    t = garment_part(body, "Overol", lambda c: (c[:, 2] > z0 - 0.05) & np.where(farm > 0.5, sleeve(c) < 0.85, c[:, 2] < nz + 0.06)); cut_at(t, opening); cut_at(t, lambda Q: np.where(np.abs(Q[:, 0]) > a.x, (sleeve(Q) - 0.68) * La, -1)); cut_at(t, lambda Q: z0 - Q[:, 2]); biggest(t); O = opening(verts(t)); relax(t, 12, 0.5); Q = verts(t); N = normals(t); Q = Q + N * 0.007; s = sleeve(Q); arm = smooth(0.05, 0.35, s) * (np.abs(Q[:, 0]) > a.x); torso = 1 - smooth(0.0, 0.12, np.abs(Q[:, 0]) - (a.x - 0.035)) * (Q[:, 2] > 1.10); cy = np.median(Q[(np.abs(Q[:, 0]) < 0.2) & (Q[:, 2] < 1.2)][:, 1])
    r, R = straight(Q[torso > 0.5], z0, a.z - 0.075, cy); T = np.nonzero(torso > 0.5)[0]; low = smooth(1.06, 0.98, Q[T, 2]); k = np.maximum(1 - 0.5 * low, R / np.maximum(r, 1e-6)); k = 1 + (k - 1) * smooth(a.z - 0.02, a.z - 0.10, Q[T, 2]) * torso[T] * (0.50 + 0.50 * low) + 0.010 * smooth(1.15, z0, Q[T, 2]); Q[T, 0] *= k; Q[T, 1] = cy + (Q[T, 1] - cy) * k
    A = np.c_[np.abs(Q[:, 0]), Q[:, 1:]] - np.array(a); along = A @ np.array(u); foot = np.outer(along, np.array(u)); rad = A - foot; rr = np.linalg.norm(rad, axis=1); kk = 1 + arm * (np.maximum(rr, np.interp(s, (0.2, 0.7), (0.052, 0.061))) / np.maximum(rr, 1e-6) - 1) ; B = foot + rad * kk[:, None] + np.array(a); sg = np.where(Q[:, 0] < 0, -1, 1); Q = np.where((arm > 0)[:, None], np.c_[B[:, 0] * sg, B[:, 1:]], Q); set_verts(t, Q); relax(t, 3, 0.35); Q = verts(t)
    even(t, body, 7600); Q = verts(t); O = opening(Q); field(t, 'sisa', np.clip(0.5 + (np.abs(Q[:, 0]) - a.x + 0.012) * 8, 0, 1) * smooth(a.z - 0.135, a.z - 0.115, Q[:, 2])); top_ = Q[:, 2] > nz - 0.13; pin = np.maximum(smooth(-0.075, -0.030, O) * top_, smooth(-0.045, -0.018, O)); simulate(t, [body, p], 45, pin, 0.18, 0.20, extra_=0.015); cinch(t, 0.985, cy, 0.012); return t, p


def take(o, name):
    """Valores de un grupo de vértices."""
    a = np.zeros(len(o.data.vertices))
    if name in o.vertex_groups:
        i = o.vertex_groups[name].index
        for v in o.data.vertices:
            for g in v.groups:
                if g.group == i: a[v.index] = g.weight
    return a


def even(o, body, faces):
    """Tela de cuadros iguales (la del cuerpo es muy densa en algunos sitios y ahí la tela se frunce). Recupera los pesos."""
    src = copy(o, "pesos"); only(o); o.vertex_groups.clear(); bpy.ops.object.quadriflow_remesh(use_preserve_boundary=True, use_mesh_symmetry=False, target_faces=faces, seed=1); weights_from(o, src); say("cuadros", o.name, len(o.data.polygons)); bpy.data.objects.remove(src); return o


def cinch(o, z, cy, tight=0.006):
    """La prenda se ciñe donde va el cinturón."""
    P = verts(o); a = np.arctan2(P[:, 0], -(P[:, 1] - cy)); r_ = np.hypot(P[:, 0], P[:, 1] - cy); near = np.abs(P[:, 2] - z) < 0.022; n = 60; B = np.linspace(-np.pi, np.pi, n, endpoint=False); R = np.array([np.median(r_[near & (np.abs((a - b + np.pi) % (2 * np.pi) - np.pi) < 0.12)]) for b in B])
    for _ in range(5): R = 0.5 * R + 0.25 * (np.roll(R, 1) + np.roll(R, -1))
    w = smooth(0.060, 0.022, np.abs(P[:, 2] - z)); k = 1 + w * ((np.interp(a, B, R, period=2 * np.pi) - tight) / r_ - 1); P[:, 0] *= k; P[:, 1] = cy + (P[:, 1] - cy) * k; set_verts(o, P); return o


def cloth_paint(color, extra_, dirt=0.3, rough=0.84):
    """Pintor de tela: color, costuras de extra_(P, o, C), uso y sombra de los pliegues."""
    def f(o, J, H):
        P = verts(o); C = flat(len(P), color); C, h = extra_(P, o, C); C = worn(P, C, dirt); C = mix(C, DIRT, np.clip(dirt * 0.5 * smooth(0.45, 0.08, P[:, 2]) * (0.4 + 0.8 * fbm(P, 16, 41)), 0, 0.5)); paint(o, C, rough, 0, 1.0); return h
    return f


def finish_cloth(o, name, painter, J, target, level=3):
    """De la tela simulada salen la malla detallada (con costuras y grano) y la ligera."""
    flat_ = copy(o, name + 'p'); hem(o); mid = o; hi = subdivide(copy(mid, name + "h"), level - QUICK); P, N = verts(hi), normals(hi); H = 0.0005 * fbm(P, 26, 5, 3); set_verts(hi, P + N * H[:, None]); s = painter(hi, J, H); P, N = verts(hi), normals(hi); set_verts(hi, P + N * s[:, None]); lo = hem(decimate(flat_, target - 700)); lo.name = name; [lo.vertex_groups.remove(g) for g in list(lo.vertex_groups) if not g.name.startswith("SW_")]; add(name, hi, lo); [mid.vertex_groups.remove(g) for g in list(mid.vertex_groups) if not g.name.startswith("SW_")]; say(name, tris(mid), tris(lo), tris(hi)); return mid


def medica():
    BONE_, tint = rgb(196, 192, 180), (0.97, 0.98, 1.0); hair = rgb(104, 76, 54)
    b, extra, joint, G, D = person(dict(gender=0.0, age=0.54, muscle=0.52, weight=0.46, proportions=0.72, height=0.50, cupsize=0.42, firmness=0.62, race=dict(asian=0.0, caucasian=1.0, african=0.0)),
        {"head/head-oval": .72, "cheek/*-cheek-bones-incr": .35, "cheek/*-cheek-volume-decr": .48, "nose/nose-scale-horiz-decr": .38, "nose/nose-point-up": .32, "nose/nose-width3-decr": .30, "eyes/*-eye-scale-incr": .32, "eyes/*-eye-corner2-up": .22, "eyes/*-eye-height2-incr": .12, "eyebrows/eyebrows-trans-up": .10, "eyebrows/eyebrows-angle-up": .60, "mouth/mouth-upperlip-volume-incr": .22, "mouth/mouth-lowerlip-volume-incr": .32, "mouth/mouth-angles-up": .38, "chin/chin-width-decr": .68, "chin/chin-jaw-drop-decr": .18, "neck/neck-scale-horiz-decr": .22},
        dict(Ojos=("Eyes", "eyes", "high-poly"), Pestanas=("Eyelashes", "eyelashes", "eyelashes01"), Ceja=("Eyebrows", "eyebrows", "eyebrow001"), Melena=("Hair", "hair", "long01"), Zapatos=("Clothes", "clothes", "shoes01")), 1.78)
    from bl_ext.user_default.mpfb.services.locationservice import LocationService as L_; root = L_.get_user_data(); im = bpy.data.images.load(glob.glob(os.path.join(root, "skins", "toigo_light_skin_female_bronze", "*.png"))[0]); im.name = "piel"; im = bpy.data.images.load(os.path.join(root, "eyes", "materials", "green_eye.png")); im.name = "iris"
    arm = base_armature(HERE + "/Base_Mujer.blend"); N = repose(b, extra, places(joint), arm); J = bones(arm, N); keep_faces(b, np.array([p.index < 0 or all(v in body_set for v in p.vertices) for body_set in (set(G["body"]),) for p in b.data.polygons])) if False else None
    body = copy(b, "Cuerpo"); inside = np.zeros(len(b.data.vertices), bool); inside[G["body"]] = True; keep = np.array([inside[list(p.vertices)].all() for p in body.data.polygons]); idx = np.zeros(len(b.data.vertices), int)
    used = np.zeros(len(b.data.vertices), bool)
    for p, k_ in zip(body.data.polygons, keep):
        if k_: used[list(p.vertices)] = True
    keep_faces(body, keep); idx[np.nonzero(used)[0]] = np.arange(used.sum()); G2 = {g: idx[[i for i in G[g] if used[i]]] for g in ("lips", "scalp", "ears")}; bpy.data.objects.remove(b); say("persona", len(body.data.vertices))
    shoes = extra["Zapatos"]; top, pants = scrubs(body, shoes, J, BLUE, TEAL)
    a, e = np.array(J["SW_LeftUpperArm"]), np.array(J["SW_LeftLowerArm"]); vz, ny = J["SW_Neck"].z - 0.150, J["SW_Neck"].y; edge = {}
    def border(o):
        bm = bmesh.new(); bm.from_mesh(o.data); E = np.array([e.verts[0].co.lerp(e.verts[1].co, k / 6)[:] for e in bm.edges if e.is_boundary for k in range(6)]); bm.free(); return E
    from mathutils.kdtree import KDTree
    def near(P, E): t = KDTree(len(E)); [t.insert(p, i) for i, p in enumerate(E)]; t.balance(); return np.array([t.find(p)[2] for p in P])
    ET, EP = border(top), border(pants)
    def top_paint(P, o, C):
        g = take(o, 'sisa'); o.vertex_groups.remove(o.vertex_groups['sisa']); arm_ = line((g - 0.5) / 8, 0.0017) * (g > 0.30) * (g < 0.70); C = mix(C, C * 0.6, arm_)
        d = near(P, ET); neck_ = P[:, 2] > vz - 0.03; h = line(d - np.where(neck_ & (np.abs(P[:, 0]) < 0.16), 0.030, 0.024), 0.0016); band_ = smooth(0.031, 0.029, d) * neck_ * (np.abs(P[:, 0]) < 0.16); C = mix(C, color * 0.80, band_); C = mix(C, C * 0.55, h)
        x, z = P[:, 0] - 0.082, P[:, 2] - 1.225; f = P[:, 1] < ny; box_ = np.maximum(np.abs(x) - 0.048, np.abs(z) - 0.056); pk = smooth(0.0006, -0.0006, box_) * f; st = line(box_ + 0.004, 0.0011) * f + line(z - 0.040, 0.0011) * pk; C = mix(C, C * 0.62, st); C = mix(C, C * 0.45, line(box_, 0.0012) * f); return C, 0.0014 * pk + 0.0010 * band_ - 0.0007 * h - 0.0005 * st - 0.0008 * arm_
    def pants_paint(P, o, C): d = near(P, EP); h = line(d - 0.030, 0.0016) * (P[:, 2] < 0.4); side = line(P[:, 1] - np.interp(P[:, 2], (0.1, 0.9), (J["SW_LeftFoot"].y, J["SW_LeftUpperLeg"].y)), 0.0016) * (np.abs(P[:, 0]) > J["SW_LeftUpperLeg"].x); C = mix(C, C * 0.6, np.maximum(h, side)); return C, -0.0008 * np.maximum(h, side)
    color = BLUE * 0.92; top = finish_cloth(top, "Overol", cloth_paint(color, top_paint), J, 5600); pants = finish_cloth(pants, "Pantalon", cloth_paint(color * 0.96, pants_paint, 0.4), J, 4600)
    dye(image(extra["Melena"]).name, [(74, 54, 40), (92, 69, 50), (122, 93, 66), (160, 127, 90), (186, 154, 112)]); m_ = extra["Melena"]; relax(m_, 8, 0.5, weight=0.12 + 0.88 * smooth(1.70, 1.74, verts(m_)[:, 2])); shade(extra["Melena"]); shade(extra["Pestanas"])
    head, eye = person_skin(body, G2, extra, J, tint, hair, [top], None)
    # ---- zapatos sanitarios claros: los de MakeHuman, sin su color de cuero ----
    hi = subdivide(copy(shoes, "zh"), 2); c = sample(image(shoes, "diffuse"), vertex_uv(hi))[:, :3]; l = c.mean(1); sock = smooth(0.02, 0.05, c[:, 2] - c[:, 0]); g = np.clip(l / np.median(l), 0.15, 1.7); C = mix(BONE_[None] * (0.45 + 0.50 * g)[:, None], np.tile(rgb(120, 124, 128), (len(g), 1)), sock); low = verts(hi)[:, 2]; C = mix(C, np.tile(rgb(96, 98, 98), (len(g), 1)), smooth(0.020, 0.016, low)); paint(hi, worn(verts(hi), C, 0.45), 0.55, 0, 0.25); set_verts(hi, verts(hi) + normals(hi) * (0.0007 * np.clip(g - 1, -1, 1))[:, None]); add("Zapatos", hi, decimate(copy(shoes, "Zapatos"), 1800)); bpy.data.objects.remove(shoes)
    # ---- equipo ----
    tr = bvh(top); wc = lambda o: weights_from(o, top, tr, True); both = join([copy(top, "u"), copy(pants, "v")]); tb = bvh(both); badge(tr, wc, (-0.088, -0.20, 1.225), TEAL)
    def front(x, z): h, *_ = tr.ray_cast(Vector((x, -0.45, z)), Vector((0, 1, 0)), 0.6); return Vector((x, (h.y if h else -0.08) - 0.0065, z))
    neck = J["SW_Neck"]; tn = bvh(join([copy(top, "w"), copy(PART("Cabeza")[2], "q")])); ring = []
    for a_ in np.linspace(math.radians(50), math.radians(310), 15):                 # goma del fonendo: posada sobre cuello y hombros, no los atraviesa
        x, y = 0.100 * math.sin(a_), neck.y + 0.004 - 0.088 * math.cos(a_); h = tn.ray_cast(Vector((x, y, neck.z + 0.05)), Vector((0, 0, -1)), 0.3)[0]; ring.append(Vector((x, y, h.z if h else neck.z - 0.04)))
    P = [front(0.046, 1.215), front(0.062, 1.27), front(0.078, 1.33)] + ring + [front(-0.078, 1.33), front(-0.068, 1.27), front(-0.058, 1.20), front(-0.056, 1.15)]
    q_ = np.array(P); t_ = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q_, axis=0), axis=1))]; u_ = np.linspace(0, t_[-1], 90); q_ = np.stack([np.interp(u_, t_, q_[:, i]) for i in range(3)], 1)
    for _ in range(8):
        q_[1:-1] = (q_[:-2] + 2 * q_[1:-1] + q_[2:]) / 4
        for i, c in enumerate(q_):
            p, n, _f, d = tn.find_nearest(Vector(c)); out = Vector((c[0], c[1] - neck.y, 0.05)); n = -n if n.dot(out) < 0 else n; g = (Vector(c) - p).dot(n); q_[i] = c if g > 0.0055 and d < 0.012 else p + n * 0.0058
    P = [Vector(c) for c in q_]
    solid("Fonendo", lambda f: tube("f", P, 0.0040, 12 if f else 6), rgb(38, 46, 52), lambda o: weights_from(o, top, tr), 0.42); M = frame(front(-0.056, 1.138) + Vector((0, -0.003, 0)), (0, -1, 0), (0, 0, 1)) @ Matrix.Rotation(math.radians(-90), 4, "X")
    solid("Campana", lambda f: lathe("c", M, [(0.001, -0.006), (0.017, -0.006), (0.019, 0.0), (0.0155, 0.006), (0.001, 0.0075)], 48 if f else 14), STEEL, wc, 0.28, 1.0)
    belt = Belt(tb, rgb(52, 60, 66), None, 0.030, buckle=10, z=0.985); M = belt.at(76, -0.080, 0.036); I = np.array(M.inverted())
    def cross(P): q = np.c_[P, np.ones(len(P))] @ I.T; x, y, z = q[:, 0], q[:, 1], q[:, 2] + 0.016; k = (np.maximum(np.abs(x), np.abs(z)) < 0.022) & (np.minimum(np.abs(x), np.abs(z)) < 0.0078) & (y > 0.02); C = flat(len(P), BONE * 0.95); C = mix(C, TEAL, smooth(0.0305, 0.0295, np.hypot(x, z)) * (y > 0.02)); C[k] = WHITE; return C
    solid("Botiquin", lambda f: box("b", M, (0.145, 0.058, 0.110), 0.013, 4 if f else 1), BONE, belt.hip, 0.8, 0, 0.7); o = PART("Botiquin")[1]; subdivide_simple(o, 3); Q = verts(o); paint(o, worn(Q, cross(Q), 0.6), 0.8, 0, 0.6)
    solid("BotiquinTapa", lambda f: box("b", M @ Matrix.Translation((0, 0.002, 0.041)), (0.150, 0.063, 0.032), 0.010, 3 if f else 1), TEAL, belt.hip, 0.8, 0, 0.7)
    STRAP("Bandolera", tb, Vector((0.045, -0.010, 1.170)), Vector((0.50, 0, 0.27)), (0, -1, 0), 0.028, 0.0040, rgb(52, 60, 66), lambda o: weights_from(o, both), 48, outer=0.42, hug=True, off=0.004); belt.pouch("Estuche", -64, -0.050, (0.075, 0.030, 0.080), rgb(52, 60, 66), TEAL)
    same_strap("Bandolera", 460); same_strap("Cinturon", 380)
    m_ = extra["Melena"]; over = bvh(join([copy(top, "a"), copy(PART("Bandolera")[2], "b"), copy(PART("Fonendo")[2], "c")]))
    Q = verts(m_); low = Q[:, 2].min(); top_z = 1.50; Q[:, 2] = np.where(Q[:, 2] < top_z, top_z - (top_z - Q[:, 2]) * (top_z - 1.235) / (top_z - low), Q[:, 2])      # largo: hasta media espalda
    gx, gz = np.arange(-0.22, 0.221, 0.01), np.arange(1.16, 1.60, 0.01); G = np.full((len(gx), len(gz)), np.nan); HM = G.copy(); back = Q[:, 1] > neck.y - 0.03
    for i, x in enumerate(gx):
        for j, z in enumerate(gz):
            h = over.ray_cast(Vector((x, 0.5, z)), Vector((0, -1, 0)), 0.7)[0]; G[i, j] = h.y if h else np.nan; m = back & (np.abs(Q[:, 0] - x) < 0.012) & (np.abs(Q[:, 2] - z) < 0.016); HM[i, j] = Q[m, 1].min() if m.any() else np.nan
    D_ = np.nan_to_num(np.maximum(G + 0.008 - HM, 0)); pad = np.pad(D_, 1, "edge"); D_ = np.max([np.roll(np.roll(pad, a_, 0), b_, 1)[1:-1, 1:-1] for a_ in (-1, 0, 1) for b_ in (-1, 0, 1)], 0)      # cuánto hay que apartar el pelo de la espalda, igual para todas sus capas
    for _ in range(4): pad = np.pad(D_, 1, "edge"); D_ = np.mean([np.roll(np.roll(pad, a_, 0), b_, 1)[1:-1, 1:-1] for a_ in (-1, 0, 1) for b_ in (-1, 0, 1)], 0)
    fx, fz = np.clip((Q[:, 0] - gx[0]) / 0.01, 0, len(gx) - 1.001), np.clip((Q[:, 2] - gz[0]) / 0.01, 0, len(gz) - 1.001); i, j = fx.astype(int), fz.astype(int); u, v = fx - i, fz - j
    Q[:, 1] += (D_[i, j] * (1 - u) * (1 - v) + D_[i + 1, j] * u * (1 - v) + D_[i, j + 1] * (1 - u) * v + D_[i + 1, j + 1] * u * v) * smooth(neck.y - 0.05, neck.y - 0.01, Q[:, 1]); set_verts(m_, Q); say("melena apartada hasta %.1f cm" % (100 * D_.max()))
    acc = armband(tr, J, 0.44, rgb(44, 52, 58), 0.034); acc.append(backmark(tr, wc)); return arm, J, body, extra, D, eye, acc, idx, used


# ============================================================ principal
if __name__ == "__main__":
    arm, J, body, extra, D, eye, acc, idx, used = globals()[{"Medico": "medica"}[NAME]](); accent = join(acc); accent.name = accent.data.name = "Accent"; shade(accent); strips = [extra["Melena"], extra["Pestanas"]]
    keep = {o for p in PARTS for o in p[1:3]} | {accent, arm, *strips}
    for o in list(bpy.data.objects):
        if o not in keep: bpy.data.objects.remove(o)
    k = 0.955                                                                       # altura final: 1,70 m descalza
    for o in keep - {arm}: set_verts(o, verts(o) * k)
    only(arm); arm.data.transform(Matrix.Scale(k, 4)); total = 0
    np.savez_compressed(OUT.replace(".blend", ".npz"), eye=np.array(eye) * k, **{n: d[0] * k for n, d in D.items()}, **{f"{n}_Pestanas": d[1]["Pestanas"] * k for n, d in D.items()})
    for n, hi, lo, at in PARTS: hi.name = n + "~h"; lo.name = n + "~"
    for n, hi, lo, at in PARTS: lo.name = n; lo["atlas"] = at; hi["de"] = n; total += tris(lo); print(f"  {n:18s} {tris(lo):6d} {tris(hi):8d}")
    print("LOD0", total, "+ pelo", tris(strips[0]))
    for kind in ("hi", "lo", "tiras"):
        c = bpy.data.collections.new(kind); bpy.context.scene.collection.children.link(c)
        for o in (strips if kind == "tiras" else [p[1 if kind == "hi" else 2] for p in PARTS]):
            for u in list(o.users_collection): u.objects.unlink(o)
            c.objects.link(o)
    bpy.ops.wm.save_as_mainfile(filepath=OUT); say("listo")
