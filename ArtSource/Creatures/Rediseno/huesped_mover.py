"""Movimientos del Huésped, hechos en Blender sobre la malla y el esqueleto que deja juego.py (salida/Guest.bin y Guest.json).
blender -b --python huesped_mover.py -- revisar            piernas y brazos que no llegan, y pies bajo el suelo
  ... -- hoja A,B    fotos de esos movimientos (o «todos») de frente y de lado, en BuildLogs/Huesped/
  ... -- crear       guarda Guest_animado.blend, con una acción editable por movimiento, y exporta Movimientos_Guest.bytes
Ángulos en grados: cabeceo + hacia delante, giro + a su izquierda, ladeo + a su derecha. Medidas en metros; y es el frente y z, arriba."""
import sys, os, math, json, struct, time; sys.dont_write_bytecode = True
HERE_ = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/"); sys.path.insert(0, HERE_)
import bpy, numpy as np
from mathutils import Matrix, Vector
A = sys.argv[sys.argv.index("--") + 1:]; T0 = time.time()
say = lambda *a: print("[MOVER %5.1f]" % (time.time() - T0), *a, flush=True)
ROOT = os.path.abspath(HERE_ + "/../../..").replace("\\", "/"); OV = ROOT + "/BuildLogs/Huesped/"; os.makedirs(OV, exist_ok=True)
ART = ROOT + "/Assets/_Project/Art/Creatures/Guest/"

# ---------- malla y esqueleto ----------
info = json.load(open(HERE_ + "/salida/Guest.json", encoding="utf-8")); H = info["huesos"]; BN = [b["nombre"] for b in H]; PAR = [b["padre"] for b in H]
RESTP = np.array([[b["x"], b["z"], b["y"]] for b in H]); I = {n: i for i, n in enumerate(BN)}; MOVED = [n for n in BN if not n.startswith("Colgante")]
def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    raw = open(HERE_ + "/salida/Guest.bin", "rb").read(); n, t = struct.unpack("ii", raw[:8]); at = 8
    def take(c, k, r):
        nonlocal at; a = np.frombuffer(raw, k, r * c, at).reshape(r, c); at += r * c * 4; return a
    v, _no, uv, wi, ww, tr = take(3, "f4", n), take(3, "f4", n), take(2, "f4", n), take(4, "i4", n), take(4, "f4", n), take(3, "i4", t)
    me = bpy.data.meshes.new("Guest"); me.from_pydata(v[:, [0, 2, 1]].tolist(), [], tr.tolist()); me.polygons.foreach_set("use_smooth", np.ones(t, bool))
    ul = me.uv_layers.new(name="UV"); li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li); ul.data.foreach_set("uv", uv[li].ravel())
    ob = bpy.data.objects.new("Guest", me); bpy.context.collection.objects.link(ob)
    for j, name in enumerate(BN):
        g = ob.vertex_groups.new(name=name); s = np.where(wi == j, ww, 0).sum(1)
        for w in np.unique(np.round(s[s > .001], 2)): g.add(np.flatnonzero((s > .001) & (np.round(s, 2) == w)).tolist(), float(w), "REPLACE")
    m = bpy.data.materials.new("Guest"); m.use_nodes = True; T = m.node_tree; b = next(x for x in T.nodes if x.type == "BSDF_PRINCIPLED")
    def tex(f, data):
        x = T.nodes.new("ShaderNodeTexImage"); x.image = bpy.data.images.load(ART + f); x.image.colorspace_settings.name = "Non-Color" if data else "sRGB"; return x
    T.links.new(tex("Guest_color.png", False).outputs[0], b.inputs["Base Color"]); T.links.new(tex("Guest_emision.png", False).outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 1.6; b.inputs["Roughness"].default_value = .6
    me.materials.append(m)
    ar = bpy.data.armatures.new("Esqueleto"); ao = bpy.data.objects.new("Esqueleto", ar); bpy.context.collection.objects.link(ao); bpy.context.view_layer.objects.active = ao; bpy.ops.object.mode_set(mode="EDIT")
    for j, name in enumerate(BN):                                              # todos apuntan hacia arriba y sin girar: el reposo del juego no tiene giros
        e = ar.edit_bones.new(name); e.head = RESTP[j]; e.tail = RESTP[j] + np.array([0, 0, .06]); e.roll = 0
        if PAR[j] >= 0: e.parent = ar.edit_bones[BN[PAR[j]]]
    bpy.ops.object.mode_set(mode="OBJECT"); a = ob.modifiers.new("Esqueleto", "ARMATURE"); a.object = ao; ob.parent = ao
    for p in ao.pose.bones: p.rotation_mode = "QUATERNION"
    return ob, ao

# ---------- postura ----------
def rx(a): c, s = math.cos(a), math.sin(a); return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
def ry(a): c, s = math.cos(a), math.sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
def rz(a): c, s = math.cos(a), math.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
def rot(p=0., y=0., r=0.): return rz(math.radians(y)) @ rx(-math.radians(p)) @ ry(math.radians(r))
def frame(d, pole):
    d = d / np.linalg.norm(d); p = pole - d * (pole @ d); p = p / max(np.linalg.norm(p), 1e-9); return np.stack([d, p, np.cross(d, p)], 1)
SHORT = {}
def limb(D, P, names, target, pole, rest_pole):
    """Dos tramos hasta target, doblando hacia pole."""
    a, b, c = (I[n] for n in names); l1 = np.linalg.norm(RESTP[b] - RESTP[a]); l2 = np.linalg.norm(RESTP[c] - RESTP[b]); to = target - P[a]; far = np.linalg.norm(to); lim = (l1 + l2) * .998
    if far > lim: SHORT[names[2]] = max(SHORT.get(names[2], 0), far - lim)
    d = min(max(far, .08), lim); to = to / max(far, 1e-9); q = pole - to * (pole @ to); q = q / max(np.linalg.norm(q), 1e-9); x = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0, l1 * l1 - x * x))
    P[b] = P[a] + to * x + q * h; P[c] = P[a] + to * d
    for i, j, u, w in ((a, b, RESTP[b] - RESTP[a], P[b] - P[a]), (b, c, RESTP[c] - RESTP[b], P[c] - P[b])): D[i] = frame(w, q) @ frame(u, rest_pole).T
BASE = dict(hipx=0., hipy=0., hipz=1.0, hp=2., hy=0., hr=0., sp=8., sy=0., sr=0., cp=8., cy=0., cr=0., np=16., ny=0., nr=0., n2p=-8., n2y=0., n2r=0., look=4., lyaw=0., tilt=0., jaw=2.)
for s in "LR": BASE.update({s + "o": .045, s + "f": .17, s + "u": -.715, s + "p": 8., s + "t": 0., s + "c": 14., s + "k": .45, s + "e": 0., s + "x": .095, s + "y": -.02, s + "z": .085, s + "h": 0., s + "w": 5.})
def solve(d):
    """Giro y sitio de cada hueso. Brazo: o hacia fuera, f al frente, u arriba (desde el hombro), p la mano (0 cuelga, 90 al frente), t muñeca, c dedos, k codo hacia fuera, e codo hacia arriba. Pierna: x, y, z del tobillo, h talón, w punta hacia fuera."""
    n = len(BN); D = [np.eye(3)] * n; P = RESTP.copy()
    P[0] = [d["hipx"], d["hipy"], d["hipz"]]; D[0] = rot(d["hp"], d["hy"], d["hr"])
    def chain(name, R):
        i = I[name]; k = PAR[i]; P[i] = P[k] + D[k] @ (RESTP[i] - RESTP[k]); D[i] = R
    chain("Spine", D[0] @ rot(d["sp"], d["sy"], d["sr"])); chain("Chest", D[I["Spine"]] @ rot(d["cp"], d["cy"], d["cr"])); chest = D[I["Chest"]]
    chain("Neck", chest @ rot(d["np"], d["ny"], d["nr"])); chain("Neck2", D[I["Neck"]] @ rot(d["n2p"], d["n2y"], d["n2r"])); chain("Head", rot(d["look"], d["lyaw"], d["tilt"])); chain("Jaw", D[I["Head"]] @ rot(d["jaw"]))
    face = rz(math.atan2(-chest[0, 1], chest[1, 1]))
    for s, side, w in (("L", "Left", -1.), ("R", "Right", 1.)):
        chain(side + "UpperArm", chest); a = I[side + "UpperArm"]
        limb(D, P, (side + "UpperArm", side + "Forearm", side + "Hand"), P[a] + face @ np.array([w * d[s + "o"], d[s + "f"], d[s + "u"]]), face @ np.array([w * d[s + "k"], -1., d[s + "e"]]), np.array([0, -1., 0]))
        hand = I[side + "Hand"]; D[hand] = face @ rz(-w * math.radians(4)) @ rx(math.radians(d[s + "p"])) @ rz(w * math.radians(d[s + "t"])); chain(side + "Fingers", D[hand] @ rx(math.radians(d[s + "c"])))
        chain(side + "Thigh", D[0]); limb(D, P, (side + "Thigh", side + "Shin", side + "Foot"), np.array([w * d[s + "x"], d[s + "y"], d[s + "z"]]), np.array([w * .12, 1., 0]) @ D[0].T * [1, 1, 0], np.array([0, 1., 0])); D[I[side + "Foot"]] = rot(d[s + "h"], -w * d[s + "w"])
    for i in range(n):
        if BN[i].startswith("Colgante"): k = PAR[i]; P[i] = P[k] + D[k] @ (RESTP[i] - RESTP[k]); D[i] = D[k]
    return D, P
def put(ao, d):
    D, P = solve(d); bone = ao.data.bones; pb = ao.pose.bones
    for i, name in enumerate(BN):
        if name not in MOVED: continue
        k = PAR[i]; B = np.array(bone[name].matrix_local.to_3x3()); L = (D[k].T @ D[i]) if k >= 0 else D[i]; pb[name].rotation_quaternion = Matrix((B.T @ L @ B).tolist()).to_quaternion()
        if k < 0: pb[name].location = Vector((B.T @ (P[0] - RESTP[0])).tolist())

# ---------- herramientas de animar ----------
smooth = lambda t: (lambda t: t * t * (3 - 2 * t))(min(1., max(0., t))); mix = lambda a, b, t: a + (b - a) * t; S = lambda ph, o=0.: math.sin(2 * math.pi * (ph - o)); C = lambda ph, o=0.: math.cos(2 * math.pi * (ph - o))
def st(base=None, **kw):
    """Postura a partir de otra. A+letra vale para los dos brazos; F+letra, para las dos piernas."""
    d = dict(base or BASE)
    for k, v in kw.items():
        if k in d: d[k] = float(v)
        elif k[0] in "AF" and "L" + k[1:] in d: d["L" + k[1:]] = d["R" + k[1:]] = float(v)
        else: raise KeyError(k)
    return d
def keys(T, K, loop=False):
    """Curva suave por las posturas clave, sin pasarse de ellas (tangentes monótonas)."""
    ks = list(BASE); x = np.array([t for t, _ in K]); y = np.array([[d[k] for k in ks] for _, d in K])
    if loop: x = np.concatenate([[x[-1] - T], x, [x[0] + T]]); y = np.concatenate([y[-1:], y, y[:1]])
    h = np.diff(x)[:, None]; s_ = np.diff(y, axis=0) / h; m = np.zeros_like(y); a, b = s_[:-1], s_[1:]; ok = a * b > 0; w1 = 2 * h[1:] + h[:-1]; w2 = h[1:] + 2 * h[:-1]; m[1:-1] = np.where(ok, (w1 + w2) / (w1 / np.where(ok, a, 1) + w2 / np.where(ok, b, 1)), 0)
    if loop: m[0], m[-1] = m[-2], m[1]
    def f(t):
        i = int(np.clip(np.searchsorted(x, t, "right") - 1, 0, len(x) - 2)); L = x[i + 1] - x[i]; u = np.clip((t - x[i]) / L, 0, 1); v = (1 + 2 * u) * (1 - u) ** 2 * y[i] + u * (1 - u) ** 2 * L * m[i] + u * u * (3 - 2 * u) * y[i + 1] + u * u * (u - 1) * L * m[i + 1]; return dict(zip(ks, v))
    return f
def with_(f, g):
    def h(t):
        d = f(t)
        for k, v in g(t).items(): d[k] += v
        return d
    return h
def steps(d, ph, M, duty, lift, drag=1., ahead=0., narrow=.075):
    """Apoyado, el pie va hacia atrás a la velocidad del suelo: no patina. En el aire vuelve; el izquierdo se arrastra."""
    go = M * duty
    for s, o in (("L", 0.), ("R", .5)):
        q = (ph - o) % 1; k = drag if s == "L" else 1.
        if q < duty: u = q / duty; y = mix(go / 2, -go / 2, u); h = mix(-9, 0, smooth(u / .2)) + 34 * smooth((u - .55) / .45); z = .085 + .075 * smooth((u - .55) / .45)
        else: u = (q - duty) / (1 - duty); e = smooth(u); y = mix(-go / 2, go / 2, e); h = mix(34, -9, e); z = .085 + mix(.075, 0, e) + lift * k * math.sin(math.pi * u)
        d[s + "y"] = y + ahead; d[s + "z"] = z; d[s + "h"] = h; d[s + "x"] = narrow; d[s + "w"] = 16 if s == "L" and drag < 1 else 5
    return d

# ---------- los movimientos ----------
MOT = {}
def motion(name, T, f, loop=False, metres=0., fps=30): MOT[name] = (T, f, loop, metres, fps)
STAND = st(hipz=1.0, tilt=9, nr=4, n2r=4)
# Tararea para sí: se mece como quien duerme a un niño, y la cabeza llega tarde.
motion("Quieto", 4.8, with_(keys(4.8, [(0, STAND), (1.2, st(STAND, hipx=.030, hr=-2.5, sr=4, cr=3, cy=-5, tilt=17, nr=8, lyaw=-7, look=8, Rf=.13, Lf=.20)), (2.4, st(STAND, tilt=2, nr=1, look=3)), (3.6, st(STAND, hipx=-.030, hr=2.5, sr=-4, cr=-3, cy=5, tilt=-13, nr=-6, n2r=-6, lyaw=8, look=9, Rf=.20, Lf=.13))], True),
    lambda t: dict(cp=1.4 * S(t / 2.4), Lc=9 * S(t / 1.6), Rc=9 * S(t / 1.2, .3), Lp=4 * S(t / 2.4, .2), Rp=4 * S(t / 2.4, .6), jaw=1.5 + 1.5 * S(t / 1.2))), True)
def walk(ph):
    d = st(hipz=.955 + .012 * C(2 * ph, .30), hipx=.032 * S(ph, .06), hp=4, hy=7 * C(ph), hr=5 * S(ph, .02), sp=9 + 1.5 * C(2 * ph), sr=-4 * S(ph, .06), cp=11 + 2 * C(2 * ph, .1), cy=-9 * C(ph, .04), cr=-4 * S(ph, .10), np=17 + 3 * C(2 * ph, .16), nr=7 * S(ph, .16), n2p=-10, n2r=8 * S(ph, .22), look=8 + 4 * C(2 * ph, .22), lyaw=5 * S(ph, .30), tilt=6 + 13 * S(ph, .26), jaw=3 + 2 * C(2 * ph, .3))
    d.update(Lf=.15 - .15 * C(ph, .10), Rf=.15 + .13 * C(ph, .10), Lo=.05 + .02 * S(ph, .2), Ro=.05 - .02 * S(ph, .2), Lp=10 - 16 * C(ph, .18), Rp=10 + 16 * C(ph, .18), Lc=16 + 8 * C(ph, .28), Rc=16 - 8 * C(ph, .28)); return steps(d, ph, .84, .60, .045, .45, -.06)
motion("Anda", .74, lambda t: walk(t / .74), True, .84, 60)
# Busca: casi doblada, palpa el aire con una mano y estira el cuello delante del cuerpo.
def seek(ph):
    d = st(hipz=.915 + .016 * C(2 * ph, .30), hipx=.026 * S(ph, .06), hipy=-.04, hp=14, hy=8 * C(ph), hr=4 * S(ph), sp=15, cp=16 + 2 * C(2 * ph, .1), cy=-8 * C(ph, .04), np=16, n2p=-12, look=6 + 4 * C(2 * ph, .2), lyaw=20 * S(ph, .1), n2y=7 * S(ph, .05), tilt=-8 + 9 * S(ph, .24), jaw=9 + 4 * C(2 * ph, .3))
    d.update(Lf=.44 - .10 * C(ph, .1), Lu=-.42 + .06 * S(ph), Lo=.10, Lp=62 + 12 * S(2 * ph, .1), Lc=-12 + 14 * S(2 * ph, .3), Lk=.8, Rf=.38 + .12 * C(ph, .1), Ru=-.55 + .05 * C(ph), Ro=.08, Rp=48 + 12 * S(2 * ph, .5), Rc=-6 + 14 * S(2 * ph, .7), Rk=.8); return steps(d, ph, 1.05, .52, .07, .7, -.09)
motion("Busca", .55, lambda t: seek(t / .55), True, 1.05, 60)
# Persigue: se vuelca hacia delante, las manos arañan el aire por turnos y la cabeza va a latigazos sin dejar de mirar.
def run(ph):
    d = st(hipz=.905 + .035 * C(2 * ph, .42), hipx=.030 * S(ph, .05), hipy=-.05, hp=17, hy=13 * C(ph), hr=6 * S(ph), sp=13 + 3 * C(2 * ph, .4), sr=-5 * S(ph), cp=13 + 4 * C(2 * ph, .45), cy=-20 * C(ph, .03), cr=-6 * S(ph, .05), np=4 + 6 * C(2 * ph, .5), nr=10 * S(ph, .12), n2p=-18 - 5 * C(2 * ph, .5), n2r=10 * S(ph, .18), look=-2 + 7 * C(2 * ph, .55), lyaw=4 * S(ph, .3), tilt=19 * S(ph, .22), jaw=24 + 9 * C(2 * ph, .1))
    for s, o in (("L", .5), ("R", 0.)):
        g = C(ph, o + .04); d[s + "f"] = .47 + .19 * g; d[s + "u"] = -.22 + .20 * S(ph, o - .10); d[s + "o"] = .10 + .05 * S(ph, o); d[s + "p"] = 78 + 26 * S(ph, o - .06); d[s + "c"] = 8 - 34 * S(ph, o + .02); d[s + "k"] = 1.0; d[s + "e"] = .25
    return steps(d, ph, 1.40, .36, .11, .85, -.13)   # el pie apenas pasa por delante de la túnica: si no, asoma la pierna
motion("Persigue", .40, lambda t: run(t / .40), True, 1.40, 60)
# Escucha: se corta en seco. La cabeza cae de lado a tirones, como si faltaran fotogramas, y se queda clavada.
EAR = st(STAND, hipz=.985, sp=12, cp=14, np=20, nr=14, n2r=20, n2y=-10, look=2, lyaw=-24, tilt=44, Rf=.34, Ru=-.38, Ro=.10, Rp=74, Rc=-16, Rk=.9, Lf=.16, jaw=0)
motion("Escucha", 1.6, with_(keys(1.6, [(0, STAND), (.09, st(EAR, tilt=-16, nr=-6, n2r=-6, lyaw=16, n2y=6, Rf=.20, Ru=-.64, Rp=24)), (.42, st(EAR, tilt=-18, nr=-7, n2r=-7, lyaw=18, n2y=6, Rf=.24, Ru=-.58, Rp=34)), (.50, st(EAR, tilt=24, nr=8, n2r=10)), (.80, st(EAR, tilt=25, nr=8, n2r=10)), (.87, EAR), (1.6, st(EAR, tilt=47))]), lambda t: dict(Rc=5 * S(t * 7), Rp=1.5 * S(t * 11))), False, 0., 60)
# Mira: se endereza más de lo que debería, ladea la cabeza muy despacio y la boca se abre al final.
TALL = st(hipz=1.015, hp=-1, sp=1, cp=1, np=6, n2p=-6, look=2, Ao=.10, Af=.06, Au=-.735, Ap=-4, Ac=-20)
motion("Mira", 2.6, with_(keys(2.6, [(0, STAND), (.55, st(TALL, tilt=0)), (1.5, st(TALL, tilt=34, nr=10, n2r=16, jaw=4)), (2.25, st(TALL, tilt=62, nr=18, n2r=26, look=0, jaw=9, Ac=-30)), (2.6, st(TALL, tilt=66, nr=19, n2r=27, look=0, jaw=22, Ac=-34))]), lambda t: dict(Lc=5 * S(t * 1.7), Rc=5 * S(t * 1.3, .4))))
# Elige: se arquea hacia atrás con los brazos abiertos, grita al techo y la cara vuelve de golpe.
ARCH = st(hipz=.985, hipy=.05, hp=-12, sp=-14, cp=-16, np=-18, n2p=-16, look=-46, jaw=46, Ao=.44, Af=.02, Au=-.22, Ap=58, Ac=-34, At=20, Ak=.5, Ly=.06, Ry=-.10)
SNAPF = st(hipz=.955, hipy=-.02, hp=15, sp=16, cp=18, np=14, n2p=-20, look=0, jaw=34, Ao=.22, Af=.46, Au=-.20, Ap=84, Ac=-26, Ak=1., Ly=.10, Ry=-.12)
motion("Elige", .95, with_(keys(.95, [(0, st(TALL, tilt=40, nr=12, n2r=16, jaw=14)), (.10, st(STAND, hipz=.955, sp=16, cp=18, tilt=0, look=16, jaw=4, Af=.24, Au=-.55, Ap=30)), (.26, ARCH), (.58, st(ARCH, tilt=9, jaw=50)), (.70, SNAPF), (.95, st(SNAPF, tilt=-10, jaw=30))]), lambda t: dict(tilt=3 * S(t * 13), jaw=3 * S(t * 17), Lc=8 * S(t * 11), Rc=8 * S(t * 9)) if t > .2 else {}), False, 0., 60)
# Agarra: 0,45 s de aviso (el golpe lo decide el host ahí); los brazos se cierran y muerde.
COIL = st(hipz=.915, hipy=-.09, hp=2, sp=4, cp=2, cy=14, np=2, n2p=-14, look=-6, tilt=-14, jaw=26, Lo=.26, Lf=.12, Lu=.12, Lp=96, Lc=-34, Ro=.34, Rf=-.04, Ru=.20, Rp=104, Rc=-36, Ak=1., Ae=-.2, Ly=.12, Ry=-.16)
GRAB = st(hipz=.915, hipy=.17, hp=20, sp=17, cp=17, cy=-8, np=8, n2p=-18, look=0, tilt=6, jaw=50, Lo=-.02, Lf=.71, Lu=.10, Lp=92, Lc=-4, Ro=.0, Rf=.70, Ru=.20, Rp=96, Rc=-6, Ak=.8, Ly=.26, Ry=-.20)
CLOSE = st(GRAB, hipy=.13, Lf=.44, Lo=-.06, Lu=.02, Lc=52, Lp=76, Rf=.42, Ro=-.06, Ru=.10, Rc=52, Rp=80, look=10, np=16, jaw=4, tilt=20)
motion("Agarra", 1.15, keys(1.15, [(0, SNAPF), (.16, COIL), (.36, st(COIL, hipz=.905, cy=18, jaw=32)), (.46, GRAB), (.56, st(GRAB, jaw=54)), (.66, CLOSE), (.78, st(CLOSE, jaw=40, tilt=-6, look=4)), (.88, st(CLOSE, jaw=3, tilt=-18)), (1.15, st(CLOSE, jaw=14, tilt=-10, hipy=.06))]), False, 0., 60)
# Se recobra: queda colgando de su propio cuello y se recompone por partes, de abajo arriba.
LIMP = st(hipz=.93, hp=12, sp=22, cp=24, np=30, n2p=16, look=62, tilt=-12, jaw=16, Af=.30, Au=-.68, Ac=20)
motion("Recobra", 1.9, with_(keys(1.9, [(0, st(CLOSE, jaw=14)), (.30, LIMP), (.80, st(LIMP, tilt=14, cp=21)), (1.20, st(STAND, cp=16, np=30, n2p=14, look=44, tilt=20, jaw=8)), (1.32, st(STAND, look=-6, tilt=-24, n2p=-14, jaw=4)), (1.9, STAND)]), lambda t: dict(cp=2.5 * S(t * 2.4), tilt=2 * S(t * 9) if .3 < t < 1.2 else 0)), False, 0., 60)
# Registra: metida de cabeza en el rincón, mira a un lado y a otro a sacudidas.
POKE = st(hipz=.945, hipy=-.03, hp=14, sp=18, cp=20, np=18, n2p=-14, look=14, jaw=7, Lf=.50, Lu=-.30, Lo=.14, Lp=80, Lc=-20, Lk=.9, Rf=.30, Ru=-.60, Rp=36, Ly=.10, Ry=-.10)
motion("Registra", 2.6, with_(keys(2.6, [(0, st(POKE, lyaw=30, n2y=12, tilt=-12)), (.62, st(POKE, lyaw=34, n2y=13, tilt=-16, look=20)), (.76, st(POKE, lyaw=-6, tilt=22, look=4, Lu=-.22)), (1.2, st(POKE, lyaw=-8, tilt=26, look=6, Lu=-.20)), (1.34, st(POKE, lyaw=-38, n2y=-14, tilt=8)), (2.0, st(POKE, lyaw=-40, n2y=-14, tilt=12, look=22, Lf=.44)), (2.2, st(POKE, lyaw=6, tilt=-20, look=2))], True), lambda t: dict(Lc=12 * S(t / .65), Lp=6 * S(t / 1.3), Rc=8 * S(t / .65, .4), cp=1.5 * S(t / 1.3))), True, 0., 60)
# Araña el escondite: tres pasadas largas de arriba abajo, con todo el hombro.
UPC = st(hipz=.985, hipy=.03, hp=4, sp=6, cp=6, cy=16, np=10, n2p=-14, look=-2, tilt=10, jaw=10, Rf=.52, Ru=.30, Ro=-.02, Rp=112, Rc=12, Rk=.9, Lf=.18, Ly=.08, Ry=-.08)
DOWN = st(UPC, hipz=.94, hp=10, sp=14, cp=16, cy=-12, look=16, tilt=-8, jaw=22, Rf=.50, Ru=-.42, Rp=92, Rc=30)
motion("Araña", 2.2, keys(2.2, [(0, UPC), (.42, DOWN), (.62, st(UPC, tilt=18, Ro=.05)), (1.06, st(DOWN, Ro=.05)), (1.24, st(UPC, tilt=26, Ro=-.07, Ru=.36)), (1.98, st(DOWN, tilt=-14, Ro=-.07)), (2.2, st(DOWN, hipz=.96, Rf=.36, Rc=10, tilt=-6))]), False, 0., 60)   # las pasadas, a la medida de ProceduralSounds.ClawScrape
# Golpea la puerta con los dos puños.
motion("Aporrea", .70, keys(.70, [(0, STAND), (.16, st(UPC, cy=0, Lf=.42, Lu=.34, Lp=120, Lc=50, Rf=.42, Ru=.38, Rp=120, Rc=50, cp=-6, look=-8, jaw=30)), (.26, st(UPC, cy=0, hipy=.10, Lf=.58, Lu=.06, Lp=86, Lc=56, Rf=.58, Ru=.10, Rp=86, Rc=56, cp=20, look=8, jaw=12)), (.42, st(UPC, cy=0, hipy=.05, Lf=.46, Lu=.02, Lp=86, Lc=44, Rf=.46, Ru=.04, Rp=86, Rc=44, cp=14)), (.70, STAND)]), False, 0., 60)

def frames(n): T, f, loop, _, fps = MOT[n]; k = max(2, round(T * fps)); return [T * i / k for i in range(k if loop else k + 1)]
def check():
    for n, (T, f, *_r) in MOT.items():
        SHORT.clear(); low = 9.; worst = 0.; last = None
        for t in frames(n):
            D, P = solve(f(t)); low = min(low, *(P[I[s + "Foot"]][2] for s in ("Left", "Right")))
            if last is not None: worst = max(worst, max(math.degrees(math.acos(min(1, max(-1, (np.trace(a.T @ b) - 1) / 2)))) for a, b in zip(last, D)))
            last = D
        say(n, "corto", {k: round(v * 1000) for k, v in SHORT.items() if v > .004}, "mm; tobillo más bajo %.0f mm; mayor giro entre fotogramas %.0f°" % (low * 1000, worst))
if "revisar" in A: check()
if "hoja" in A:
    from cuerpo import light, camera, world
    want = A[A.index("hoja") + 1]; want = list(MOT) if want == "todos" else want.split(","); ob, ao = build(); ao.hide_render = True; sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 8; W_, H_ = 230, 330; sc.render.resolution_x, sc.render.resolution_y = W_, H_; sc.render.image_settings.file_format = "PNG"; sc.view_settings.view_transform = "AgX"
    bpy.ops.mesh.primitive_plane_add(size=12); fl = bpy.data.materials.new("suelo"); fl.use_nodes = True; next(x for x in fl.node_tree.nodes if x.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (.10, .11, .12, 1); bpy.context.object.data.materials.append(fl)
    world((.10, .12, .15), 1.); c = np.array([0, .05, 1.08]); light("AREA", (2.2, 2.6, 2.8), c, 170, (1, .95, .88), 1.2); light("AREA", (-2.4, -1.4, 2.4), c, 120, (1, .2, .1), 1.); light("AREA", (-2, 2.4, 1.6), c, 70, (.5, .7, 1), 1.); N = 7
    for n in want:
        sheet = np.zeros((H_ * 2, W_ * N, 4), np.float32); fr = frames(n); pick = [fr[int(i * len(fr) / N)] for i in range(N)] if MOT[n][2] else [fr[round(i * (len(fr) - 1) / (N - 1))] for i in range(N)]
        for r, d in enumerate(((.45, 1, .06), (1, .12, .05))):
            for o in [o for o in bpy.data.objects if o.type == "CAMERA"]: bpy.data.objects.remove(o)
            d = np.array(d) / np.linalg.norm(d); camera(c + d * 4.6, c, 62)
            for i, t in enumerate(pick):
                put(ao, MOT[n][1](t)); sc.render.filepath = OV + "_f.png"; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(OV + "_f.png"); a = np.empty(W_ * H_ * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); sheet[H_ * (1 - r):H_ * (2 - r), W_ * i:W_ * (i + 1)] = a.reshape(H_, W_, 4)
        im = bpy.data.images.new(n, W_ * N, H_ * 2); im.pixels.foreach_set(sheet.ravel()); im.filepath_raw = OV + f"m_{n}.png"; im.file_format = "PNG"; im.save(); say(n)
if "crear" in A:
    check(); ob, ao = build(); ad = ao.animation_data_create(); NM = MOVED; ix = [I[n] for n in NM]; par = [NM.index(BN[PAR[i]]) if PAR[i] >= 0 else -1 for i in ix]; txt = lambda x: struct.pack("<i", len(x.encode())) + x.encode(); sw = lambda v: (v[0], v[2], v[1])
    out = bytearray(b"SWHM") + struct.pack("<ii", 1, len(NM))
    for n, q, i in zip(NM, par, ix): out += txt(n) + struct.pack("<i3f", q, *sw(RESTP[i]))
    out += struct.pack("<i", len(MOT))
    for name, (T, f, loop, metres, fps) in MOT.items():
        act = bpy.data.actions.new(name); act.use_fake_user = True; ad.action = act; fr = frames(name); out += txt(name) + struct.pack("<fifi", T, int(loop), metres, len(fr))
        for t in fr:
            d = f(t); D, P = solve(d); put(ao, d)
            for n in NM: ao.pose.bones[n].keyframe_insert("rotation_quaternion", frame=1 + t * 30)
            ao.pose.bones["Hips"].keyframe_insert("location", frame=1 + t * 30); out += struct.pack("<3f", *sw(P[0]))
            for i, q in zip(ix, par):
                l = Matrix(((D[ix[q]].T @ D[i]) if q >= 0 else D[i]).tolist()).to_quaternion(); l = -l if l.w < 0 else l; out += struct.pack("<4h", *(round(max(-1, min(1, c)) * 32767) for c in (-l.x, -l.z, -l.y, l.w)))
        say(name, len(fr), "fotogramas")
    open(ART + "Movimientos_Guest.bytes", "wb").write(out); say("exportado", len(out) // 1024, "KB"); ad.action = bpy.data.actions["Quieto"]; bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.file.make_paths_relative() if bpy.data.filepath else None; bpy.ops.wm.save_as_mainfile(filepath=HERE_ + "/Guest_animado.blend", compress=True, relative_remap=True)
