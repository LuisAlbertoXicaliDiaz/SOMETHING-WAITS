"""Las ocho criaturas alcanzadas por el dardo, animadas en Blender sobre la malla y el esqueleto de salida/<Nombre>.bin y .json.
Tres movimientos cada una: «Cae» (respingo y de rodillas), «Rendida» (en bucle, sin fuerzas) y «Levanta».
blender -b --python aturdir.py -- Guest,Goat revisar      lo que se hunde en el suelo y lo que no llega
  ... -- Guest hoja      fotos de los tres movimientos, de tres cuartos y de lado, en BuildLogs/Aturdidas/
  ... -- todas crear     guarda aturdidas/<Nombre>.blend, con una acción editable por movimiento, y exporta Resources/Aturdidas/<Nombre>.bytes
Ángulos en grados: cabeceo + hacia delante, giro + a su izquierda, ladeo + a su derecha. Medidas en metros; y es el frente y z, arriba."""
import sys, os, math, json, struct, time; sys.dont_write_bytecode = True
HERE_ = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/"); sys.path.insert(0, HERE_)
import bpy, numpy as np
from mathutils import Matrix, Vector
A = sys.argv[sys.argv.index("--") + 1:]; T0 = time.time()
say = lambda *a: print("[ATURDIR %5.1f]" % (time.time() - T0), *a, flush=True)
ROOT = os.path.abspath(HERE_ + "/../../..").replace("\\", "/"); OV = ROOT + "/BuildLogs/Aturdidas/"; OUT_ = ROOT + "/Assets/_Project/Resources/Aturdidas/"; BL = HERE_ + "/aturdidas/"
for p in (OV, OUT_, BL): os.makedirs(p, exist_ok=True)
FPS = 30; HIT = .60                                                            # las rodillas tocan el suelo a los 0,60 s en todas: CreatureBodyPose pone ahí el golpe

def rx(a): c, s = math.cos(a), math.sin(a); return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
def ry(a): c, s = math.cos(a), math.sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
def rz(a): c, s = math.cos(a), math.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
def rot(p=0., y=0., r=0.): return rz(math.radians(y)) @ rx(-math.radians(p)) @ ry(math.radians(r))
unit = lambda v: v / max(np.linalg.norm(v), 1e-9)
def frame(d, pole): d = unit(d); p = unit(pole - d * (pole @ d)); return np.stack([d, p, np.cross(d, p)], 1)
def between(a, b):
    a, b = unit(a), unit(b); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + max(c, -.999))
def blend(a, b, k): return np.array(Matrix(a.tolist()).to_quaternion().slerp(Matrix(b.tolist()).to_quaternion(), k).to_matrix())
smooth = lambda t: (lambda t: t * t * (3 - 2 * t))(min(1., max(0., t))); S = lambda ph, o=0.: math.sin(2 * math.pi * (ph - o))

class Body:
    """Malla, huesos y postura de una criatura."""
    def __init__(b, name):
        b.name = name; info = json.load(open(HERE_ + f"/salida/{name}.json", encoding="utf-8")); H = info["huesos"]
        b.bn = [h["nombre"] for h in H]; b.par = [h["padre"] for h in H]; b.P0 = np.array([[h["x"], h["z"], h["y"]] for h in H]); b.I = {n: i for i, n in enumerate(b.bn)}
        raw = open(HERE_ + f"/salida/{name}.bin", "rb").read(); n, t = struct.unpack("ii", raw[:8]); at = 8
        def take(c, k, r):
            nonlocal at; a = np.frombuffer(raw, k, r * c, at).reshape(r, c); at += r * c * 4; return a
        v, _, b.uv, b.wi, b.ww, b.tri = take(3, "f4", n), take(3, "f4", n), take(2, "f4", n), take(4, "i4", n), take(4, "f4", n), take(3, "i4", t); b.V = v[:, [0, 2, 1]].astype(float)
        b.main = b.wi[np.arange(n), b.ww.argmax(1)]; b.quad = name in ("Tracker", "Climber", "Swine", "Hound"); b.two = "Neck2" in b.I
        body = ["Hips", "Spine", "Chest", "Neck", "Neck2", "Head"] + (["Jaw"] if name in ("Guest", "Tracker", "Hound") else [])   # las demás abren la boca por su cuenta
        limbs = [s + p for s in ("Left", "Right") for p in ("Scapula", "UpperArm", "Forearm", "Hand", "Fingers", "Thigh", "Shin", "Foot", "Toes")]
        b.moved = [x for x in b.bn if x in body + limbs or name == "Hound" and x.startswith("Tail") or name == "Hound" and x.endswith("Ear")]
        b.groups = {}
        for s, side in (("L", "Left"), ("R", "Right")):
            for g, names in (("hand", ("Hand", "Fingers")), ("elbow", ("Forearm",)), ("knee", ("Shin", "Thigh")), ("foot", ("Foot", "Toes"))):
                ids = [b.I[side + x] for x in names if side + x in b.I]; ok = np.isin(b.main, ids)
                if g in ("elbow", "knee"):                                      # solo lo que rodea la articulación
                    c = b.P0[b.I[side + ("Forearm" if g == "elbow" else "Shin")]]; ok &= np.linalg.norm(b.V - c, axis=1) < .16
                b.groups[s + g] = np.flatnonzero(ok)
        solid = np.isin(b.main, [b.I[x] for x in b.moved]) | np.array([not x.startswith("Colgante") for x in b.bn])[b.main]; b.solid = np.flatnonzero(solid & ~((b.name == "Tracker") & (b.main == b.I["Chest"])))[::8]   # pelo, lengua y trapos no cuentan: cuelgan solos
        b.groups["head"] = np.flatnonzero(solid & np.isin(b.main, [b.I[x] for x in ("Head", "Jaw") if x in b.I]))
        b.base = dict(hipx=0., hipy=b.P0[0][1], hipz=b.P0[0][2], hp=0., hy=0., hr=0., look=0., lyaw=0., tilt=0., jaw=2., tail=0., ears=0., sc=0.)
        for k in ("s", "c", "n", "m"): b.base.update({k + "p": 0., k + "y": 0., k + "r": 0.})
        for s, side in (("L", "Left"), ("R", "Right")):
            w = -1 if s == "L" else 1; hand, sh, foot = (b.P0[b.I[side + x]] for x in ("Hand", "UpperArm", "Foot")); off = hand - sh
            b.base.update({s + "x": w * hand[0], s + "y": hand[1], s + "z": hand[2], s + "g": 1. if b.quad else 0., s + "o": w * off[0], s + "f": off[1], s + "u": off[2], s + "p": 0., s + "t": 0., s + "c": 0., s + "k": .5, s + "e": 0.,
                           s + "a": w * foot[0], s + "b": foot[1], s + "h": foot[2], s + "q": 0., s + "w": 0., s + "j": .25, s + "i": 0.})
        b.short = {}
    def limb(b, D, P, names, target, pole):
        i, j, k = (b.I[n] for n in names); R = b.P0; l1 = np.linalg.norm(R[j] - R[i]); l2 = np.linalg.norm(R[k] - R[j]); to = target - P[i]; far = np.linalg.norm(to); lim = (l1 + l2) * .998
        if far > lim: b.short[names[2]] = max(b.short.get(names[2], 0), far - lim)
        d = min(max(far, abs(l1 - l2) * 1.02 + .02), lim); to = unit(to); q = unit(pole - to * (pole @ to)); x = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0, l1 * l1 - x * x))
        P[j] = P[i] + to * x + q * h; P[k] = P[i] + to * d; line = unit(R[k] - R[i]); bend = (R[j] - R[i]) - line * ((R[j] - R[i]) @ line)
        if np.linalg.norm(bend) < .02: bend = np.array([0, 1. if "Thigh" in names[0] else -1., 0])
        for m, u, w in ((i, R[j] - R[i], P[j] - P[i]), (j, R[k] - R[j], P[k] - P[j])): D[m] = frame(w, np.cross(to, q)) @ frame(u, np.cross(line, bend)).T   # por la normal del plano: no se da la vuelta al cerrar la rodilla
    def solve(b, d):
        """Brazo con g=1: muñeca en el sitio x, y, z del mundo; con g=0 cuelga del hombro (o fuera, f delante, u arriba). p y t giran la mano, c los dedos, k y e el codo.
        Pierna: a fuera, b delante, h alto del tobillo; q cabeceo del pie, w punta hacia fuera, j rodilla hacia fuera, i rodilla hacia arriba."""
        I, R = b.I, b.P0; D = [np.eye(3)] * len(b.bn); P = R.copy(); P[0] = [d["hipx"], d["hipy"], d["hipz"]]; D[0] = rot(d["hp"], d["hy"], d["hr"])
        def chain(n, M): i = I[n]; k = b.par[i]; P[i] = P[k] + D[k] @ (R[i] - R[k]); D[i] = M
        chain("Spine", D[0] @ rot(d["sp"], d["sy"], d["sr"])); chain("Chest", D[I["Spine"]] @ rot(d["cp"], d["cy"], d["cr"])); C = D[I["Chest"]]; chain("Neck", C @ rot(d["np"], d["ny"], d["nr"])); last = "Neck"
        if b.two: chain("Neck2", D[I["Neck"]] @ rot(d["mp"], d["my"], d["mr"]))
        chain("Head", rot(d["look"], d["lyaw"], d["tilt"]))
        if "Jaw" in I: chain("Jaw", D[I["Head"]] @ rot(d["jaw"]))
        for s, side, w in (("L", "Left", -1.), ("R", "Right", 1.)):
            if side + "Ear" in I: chain(side + "Ear", D[I["Head"]] @ rot(-d["ears"]))
            top = C
            if side + "Scapula" in I: top = C @ rot(d["sc"]); chain(side + "Scapula", top)
            chain(side + "UpperArm", top); sh = P[I[side + "UpperArm"]]; face = rz(math.atan2(C[1, 0], C[0, 0])); g = d[s + "g"]
            hang = sh + face @ np.array([w * d[s + "o"], d[s + "f"], d[s + "u"]]); put_ = np.array([w * d[s + "x"], d[s + "y"], d[s + "z"]]); pole = np.array([w * d[s + "k"], -1., d[s + "e"]])
            b.limb(D, P, [side + x for x in ("UpperArm", "Forearm", "Hand")], hang + (put_ - hang) * g, face @ pole); h = I[side + "Hand"]; f = I[side + "Forearm"]
            loose = between(R[h] - R[f], P[h] - P[f]); own = rx(-math.radians(d[s + "p"])) @ rz(-w * math.radians(d[s + "t"])); D[h] = blend(own @ loose, rz(-w * math.radians(d[s + "t"])) @ rx(-math.radians(d[s + "p"])), g)
            if side + "Fingers" in I: chain(side + "Fingers", D[h] @ rx(-math.radians(d[s + "c"])))
            chain(side + "Thigh", D[0]); b.limb(D, P, [side + x for x in ("Thigh", "Shin", "Foot")], np.array([w * d[s + "a"], d[s + "b"], d[s + "h"]]), np.array([w * d[s + "j"], 1., d[s + "i"]])); D[I[side + "Foot"]] = rot(d[s + "q"], -w * d[s + "w"])
            if side + "Toes" in I: chain(side + "Toes", D[I[side + "Foot"]] @ rot(-d[s + "q"] * .45))
        for i, n in enumerate(b.bn):
            if n.startswith("Tail"): k = b.par[i]; P[i] = P[k] + D[k] @ (R[i] - R[k]); D[i] = D[k] @ rot(-d["tail"] * (1 if n == "Tail0" else .55))
        done = set(b.moved)
        for i, n in enumerate(b.bn):
            if n not in done and i: k = b.par[i]; P[i] = P[k] + D[k] @ (R[i] - R[k]); D[i] = D[k]
        return D, P
    def skin(b, D, P, ids=None):
        ids = slice(None) if ids is None else ids; v = b.V[ids]; out = np.zeros_like(v); D = np.array(D)
        for c in range(4): j = b.wi[ids, c]; out += b.ww[ids, c:c + 1] * (np.einsum("nij,nj->ni", D[j], v - b.P0[j]) + P[j])
        return out
    def low(b, d, g):
        """Lo más bajo de una rodilla, un codo, una mano o un pie."""
        ids = b.groups[g]; return np.percentile(b.skin(*b.solve(d), ids)[:, 2], 1.5) if len(ids) else 0.
    # ---------- posturas ----------
    def st(b, base=None, **kw):
        """A partir de otra. Con «A» o «F» delante, los dos brazos o las dos piernas."""
        d = dict(base or b.base)
        for k, v in kw.items():
            if k in d: d[k] = float(v)
            elif k[0] in "AF" and "L" + k[1:] in d: d["L" + k[1:]] = d["R" + k[1:]] = float(v)
            else: raise KeyError(k)
        return d
    def kneel(b, d, knee, sides="LR", out=None, toes=70., pull=1.):
        """Rodillas en el suelo a «knee» metros por delante del centro; la espinilla va hacia atrás. La altura de la cadera sale sola."""
        d = dict(d); R, I = b.P0, b.I; r = .07; hk = .10
        for _ in range(7):
            for s in sides:
                side = "Left" if s == "L" else "Right"; l1 = np.linalg.norm(R[I[side + "Shin"]] - R[I[side + "Thigh"]]); l2 = np.linalg.norm(R[I[side + "Foot"]] - R[I[side + "Shin"]]); x = out if out is not None else abs(R[I[side + "Shin"]][0]) + .03
                d[s + "a"] = x; d[s + "h"] = hk; d[s + "q"] = toes; d[s + "b"] = knee - math.sqrt(max(.01, l2 * l2 - (hk - r) ** 2)) * pull; d[s + "j"] = .05; d[s + "i"] = -.9   # la rodilla, hacia delante y abajo
            for _ in range(5):
                gap = 0
                for s in sides:
                    side = "Left" if s == "L" else "Right"; w = -1 if s == "L" else 1; _, P = b.solve(d); th = P[I[side + "Thigh"]]; l1 = np.linalg.norm(R[I[side + "Shin"]] - R[I[side + "Thigh"]]); flat = (th[0] - w * d[s + "a"]) ** 2 + (th[1] - knee) ** 2
                    gap += r + math.sqrt(max(.0004, l1 * l1 - flat)) - th[2]
                d["hipz"] += gap / len(sides)
            r -= np.mean([b.low(d, s + "knee") for s in sides]) * .8; hk -= np.mean([b.low(d, s + "foot") for s in sides]) * .8
        return d
    def plant(b, d, sides="LR", feet=""):
        """Baja o sube manos (y pies) hasta que toquen el suelo."""
        d = dict(d)
        for _ in range(4):
            for s in sides: d[s + "z"] -= b.low(d, s + "hand")
            for s in feet: d[s + "h"] -= b.low(d, s + "foot")
        return d
    def bow(b, d, sides="LR"):
        """Inclina el cuerpo hasta que los codos tocan el suelo."""
        lo, hi = -40., 80.; d = dict(d)
        for _ in range(16):
            d["hp"] = (lo + hi) / 2; q = b.plant(d, sides)
            if min(b.low(q, s + "elbow") for s in sides) > 0: lo = d["hp"]
            else: hi = d["hp"]
        return b.plant(d, sides)
    def chin(b, d, at=.01, k="np"):
        """Dobla el cuello hasta que la cabeza descansa a esa altura."""
        lo, hi = -80., 80.; d = dict(d)
        for _ in range(14):
            d[k] = (lo + hi) / 2
            if b.low(d, "head") > at: lo = d[k]
            else: hi = d[k]
        return d

def keys(T, K, loop=False):
    """Curva suave por las posturas clave, sin pasarse de ellas (tangentes monótonas)."""
    ks = list(K[0][1]); x = np.array([t for t, _ in K]); y = np.array([[d[k] for k in ks] for _, d in K])
    if loop: x = np.concatenate([[x[-1] - T], x, [x[0] + T]]); y = np.concatenate([y[-1:], y, y[:1]])
    h = np.diff(x)[:, None]; s_ = np.diff(y, axis=0) / h; m = np.zeros_like(y); a, c = s_[:-1], s_[1:]; ok = a * c > 0; w1 = 2 * h[1:] + h[:-1]; w2 = h[1:] + 2 * h[:-1]; m[1:-1] = np.where(ok, (w1 + w2) / (w1 / np.where(ok, a, 1) + w2 / np.where(ok, c, 1)), 0)
    if loop: m[0], m[-1] = m[-2], m[1]
    def f(t):
        i = int(np.clip(np.searchsorted(x, t, "right") - 1, 0, len(x) - 2)); L = x[i + 1] - x[i]; u = np.clip((t - x[i]) / L, 0, 1); v = (1 + 2 * u) * (1 - u) ** 2 * y[i] + u * (1 - u) ** 2 * L * m[i] + u * u * (3 - 2 * u) * y[i + 1] + u * u * (u - 1) * L * m[i + 1]; return dict(zip(ks, v))
    return f
def with_(f, g):
    def h(t):
        d = f(t)
        for k, v in g(t).items():
            if k in d: d[k] += v
            else: d["L" + k[1:]] += v; d["R" + k[1:]] += v
        return d
    return h
def spasm(t, at, n=3, f=15.): return math.exp(-(t - at) * 7) * math.sin((t - at) * f * 2) if at <= t < at + .5 else 0.

# ---------- cada una a su manera ----------
def guest(b):
    """Una marioneta a la que cortan los hilos: cae a plomo y queda colgando de su propio cuello. La cabeza vuelve a tirones."""
    s = b.st(sp=8, cp=8, np=16, mp=-8, look=4, tilt=8, Af=.10); fl = b.st(s, hp=-8, sp=-12, cp=-14, np=-14, mp=-14, look=-34, tilt=-14, jaw=34, Ao=.34, Af=-.04, Au=-.50, hipy=-.05)
    k0 = b.kneel(b.st(s, hipy=-.02, hp=4, sp=6, cp=4, np=6, look=-6, tilt=20, jaw=26, Ao=.26, Af=.16, Au=-.58), .10)
    k1 = b.plant(b.kneel(b.st(s, hipy=-.17, hp=16, sp=26, cp=30, np=34, mp=26, look=104, tilt=16, lyaw=-10, jaw=22, Ag=1, Lx=.24, Ly=.20, Rx=.27, Ry=.10, Ap=-160, Ac=-10, Ak=.9), .06, toes=80))
    j = b.st(k1, look=60, tilt=-30, lyaw=16, np=22, mp=6, jaw=8)
    up = b.plant(b.kneel(b.st(k1, hp=4, sp=2, cp=-4, np=-10, mp=-20, look=-40, tilt=0, lyaw=0, jaw=30, hipy=-.06), .08), "")
    one = b.plant(b.st(s, hipz=.72, hipy=-.02, hp=14, sp=18, cp=18, np=22, mp=4, look=30, tilt=-20, Lb=.26, Lq=0, Rb=-.30, Rh=.16, Rq=52, Af=.24, Au=-.66), "", "LR")
    return (1.5, [(0, s), (.10, fl), (.30, b.st(fl, hipz=.80, hipy=.0, hp=6, sp=2, cp=0, look=-20, Fj=.5)), (HIT, k0), (.72, b.st(k0, hipy=-.06, sp=16, cp=20, look=46, tilt=6)), (1.02, k1), (1.2, b.st(k1, cp=26, look=94, np=30)), (1.5, k1)]), \
        (4.6, with_(keys(4.6, [(0, k1), (1.5, b.st(k1, tilt=20, look=100)), (1.62, j), (2.2, b.st(j, tilt=-34, look=58)), (2.32, b.st(k1, tilt=-22, lyaw=10)), (3.6, b.st(k1, tilt=-18, lyaw=8, look=100))], True), lambda t: dict(cp=2.6 * S(t / 2.3), sp=1.6 * S(t / 2.3, .06), np=2 * S(t / 2.3, .14), jaw=5 * S(t / 2.3, .1)))), \
        (1.5, [(0, k1), (.32, up), (.44, b.st(up, tilt=30, look=-20)), (.80, one), (1.15, b.st(s, hipz=.95, sp=16, cp=16, np=26, look=40, tilt=-16, Fb=0)), (1.5, s)])
def observer(b):
    """Se tapa los ojos: le ciega. Se mece de rodillas con la cara entre las manos y, al levantarse, la descubre despacio."""
    s = b.st(sp=2, cp=3, np=4, Af=.04); L = .44 + .45; rec = b.st(s, hp=-5, sp=-10, cp=-12, np=-12, look=-24, hipy=-.06, Ao=.20, Af=.30, Au=-.10, Ak=1.)
    face = dict(Ao=-.10, Af=.27, Au=.12, Ak=1.1, Ae=-.6, Ap=-10, Ac=-30)
    k0 = b.kneel(b.st(s, hipy=.0, hp=6, sp=6, cp=8, np=14, look=22, **face), .10, toes=150)
    k1 = b.kneel(b.st(s, hipy=-.16, hp=16, sp=24, cp=26, np=26, look=76, tilt=6, **{**face, "Af": .34, "Au": -.02}), .08, toes=150)
    one = b.plant(b.st(s, hipz=.80, hipy=-.02, hp=12, sp=14, cp=14, np=16, look=40, Rb=.28, Lb=-.34, Lh=.17, Lq=52, **face), "", "LR")
    return (1.5, [(0, s), (.12, rec), (.32, b.st(rec, hipz=.88, hipy=0, hp=6, sp=2, cp=4, look=8, Fj=.4, **face)), (HIT, k0), (.76, b.st(k0, sp=16, cp=18, look=48)), (1.15, k1), (1.5, b.st(k1, cp=24))]), \
        (4.0, with_(keys(4.0, [(0, b.st(k1, cp=24)), (1.0, b.st(k1, hipx=.030, hr=3, sr=3, tilt=12, cp=28)), (2.0, b.st(k1, sp=28, cp=30, look=84, tilt=0)), (3.0, b.st(k1, hipx=-.030, hr=-3, sr=-3, tilt=-10, cp=27))], True), lambda t: dict(tilt=1.2 * S(t * 9), Au=.004 * S(t * 11), cp=1.6 * S(t / 1.333)))), \
        (1.5, [(0, b.st(k1, cp=24)), (.35, b.kneel(b.st(k1, hipy=-.04, hp=8, sp=12, cp=12, np=12, look=34), .08, toes=150)), (.80, one), (1.12, b.st(s, hipz=1.06, sp=6, cp=8, np=10, look=18, **{**face, "Af": .36, "Au": -.10})), (1.5, s)])
def resident(b):
    """Es enorme: hinca una rodilla y se sostiene sobre el puño grande, resoplando. El tronco se le vence y lo recupera."""
    s = b.st(hp=6, sp=10, cp=14, np=2, look=10, hipz=.88, Rg=1, Ry=.42, Rz=.37, Rk=.9, Re=.15); s.update(b.plant(s, "R")); hold = dict(Lo=-.14, Lf=.36, Lu=-.20, Lk=.9, Le=-.5)
    s = b.st(s, **hold); rec = b.st(s, hp=-4, sp=-6, cp=-10, look=-20, tilt=-12, hipy=-.12, Lo=.40, Lf=.10, Lu=-.10)
    k0 = b.plant(b.kneel(b.st(s, hipy=-.02, hp=12, sp=18, cp=20, look=26, tilt=10, hr=5, Rx=.62, Ry=.58, Lo=.26, Lu=-.36, Lf=.16), .12, "L", toes=70), "R")
    k0.update({"Rb": .34, "Ra": .30, "Rq": 0., "Rj": .45}); k0 = b.plant(k0, "R", "R")
    k1 = b.plant(b.kneel(b.st(k0, hipy=-.10, hp=20, sp=30, cp=30, np=14, look=64, tilt=14, hr=8, cr=6, Rx=.60, Ry=.62, Lg=1, Lx=.40, Ly=.40, Lz=.10, Lp=-40), .12, "L", toes=74), "LR", "R")
    k2 = b.plant(b.st(k1, sp=22, cp=22, look=38, tilt=2, np=6), "LR")
    return (1.6, [(0, s), (.14, rec), (.36, b.st(rec, hipz=.74, hipy=0, hp=10, sp=8, cp=8, look=12, Lb=-.20, Lh=.16, Lq=40, Rb=.26, Rx=.60, Ry=.56)), (HIT, k0), (.78, b.st(k0, sp=26, cp=28, look=48)), (1.20, k1), (1.6, b.st(k1, cp=26, look=58))]), \
        (4.4, with_(keys(4.4, [(0, b.st(k1, cp=26, look=58)), (1.3, k2), (2.0, b.st(k2, cp=25, tilt=-6)), (2.35, b.st(k1, look=70, tilt=20)), (3.5, b.st(k1, tilt=12))], True), lambda t: dict(cp=3.2 * S(t / 2.2), sp=2 * S(t / 2.2, .05), look=3 * S(t / 2.2, .15)))), \
        (1.6, [(0, b.st(k1, cp=26, look=58)), (.40, b.st(k2, hp=16, look=20)), (.62, b.st(k2, hp=16, look=16, tilt=-10)), (1.10, b.st(s, hipz=.74, hipy=.06, hp=16, sp=20, cp=20, look=20, Rx=.60, Ry=.60, Rb=.24, Lb=-.12, Lh=.12, Lq=20, Lo=.10)), (1.6, s)])
def goat(b):
    """Las rodillas ceden y los cuernos lo arrastran al suelo. Los apoya, sacude la cabeza y no consigue levantarla."""
    s = b.st(hp=8, sp=12, cp=16, np=10, look=8, hipz=1.05, Ao=.22, Af=.10, Au=-.70, Ak=.8); rec = b.st(s, hp=-4, sp=-10, cp=-14, np=-12, look=-36, tilt=14, Ao=.52, Af=.10, Au=-.30, hipy=-.12)
    k0 = b.kneel(b.st(s, hipy=-.02, hp=14, sp=18, cp=20, np=20, look=40, tilt=-8, Ao=.36, Af=.36, Au=-.52), .16, toes=72)
    k1 = b.plant(b.kneel(b.st(s, hipy=-.12, hp=34, sp=32, cp=26, np=26, look=74, tilt=8, Ag=1, Lx=.36, Ly=.72, Rx=.42, Ry=.60, Ap=-70, Ak=1.2, Ae=.1), .10, toes=76)); k1 = b.chin(k1)
    k2 = b.plant(b.st(k1, look=50, np=k1["np"] - 22, cp=20, tilt=-10))
    return (1.6, [(0, s), (.12, rec), (.34, b.st(rec, hipz=.84, hipy=0, hp=10, sp=6, cp=4, look=0, tilt=-6)), (HIT, k0), (.92, b.chin(b.st(k1, look=84, tilt=-6))), (1.10, b.chin(b.st(k1, look=68, tilt=12))), (1.6, k1)]), \
        (4.8, with_(keys(4.8, [(0, k1), (1.4, b.chin(b.st(k1, look=78, tilt=4))), (2.0, k2), (2.6, b.st(k2, tilt=6, look=52)), (3.0, b.chin(b.st(k1, look=84, tilt=-10))), (4.0, b.chin(b.st(k1, tilt=-4)))], True), lambda t: dict(cp=2.4 * S(t / 2.4), sp=1.4 * S(t / 2.4, .05), lyaw=(9 * S(t * 2.6) if 2.0 < t < 3.0 else 0) * smooth((t - 2.0) / .2) * smooth((3.0 - t) / .2)))), \
        (1.6, [(0, k1), (.36, b.st(k2, look=30, np=k2["np"] - 10)), (.50, b.st(k2, look=30, np=k2["np"] - 10, lyaw=22, tilt=14)), (.64, b.st(k2, look=28, np=k2["np"] - 10, lyaw=-22, tilt=-14)), (1.10, b.st(s, hipz=.80, hp=20, sp=22, cp=22, np=16, look=30, Af=.34, Au=-.60, Lb=-.05, Rb=-.22, Rq=20)), (1.6, s)])
def quad(b, s, rec, fall, down, loop, rise, T=(1.5, 4.2, 1.5)):
    return (T[0], [(0, s), (.12, rec)] + fall + [(T[0], down)]), (T[1], with_(keys(T[1], loop[0], True), loop[1])), (T[2], [(0, down)] + rise + [(T[2], s)])
def tracker(b):
    """Se le doblan los brazos, cae sobre los codos con el hocico contra el suelo, y las rodillas de atrás ceden después. Espasmos."""
    s = b.st(look=4, np=4, mp=4, hipz=.98); rec = b.st(s, hp=-12, look=-34, np=-20, mp=-16, jaw=34, hipy=-.70, hipz=.90)
    e0 = b.chin(b.bow(b.st(s, hipz=.93, hipy=-.50, look=34, np=-30, mp=10, jaw=22, Ax=.24, Ay=.84, Ak=.35, Ae=-.4, Ap=0)), .10)
    e1 = b.bow(b.kneel(b.st(e0, hipy=-.62, hp=20, look=52, np=30, mp=26, tilt=18, jaw=26, Ay=.80, Ax=.26), -.42, toes=66)); e1 = b.chin(b.kneel(e1, -.42, toes=66))
    k = b.chin(b.st(e1, look=44, tilt=-12, lyaw=14))
    return quad(b, s, rec, [(.34, b.st(rec, hipz=.93, hipy=-.56, hp=2, look=-10, np=-4, Az=b.base["Lz"] + .10, Ay=.50)), (HIT, e0), (.74, b.st(e0, look=52, tilt=10)), (1.10, e1)], b.st(e1, look=48),
                ([(0, b.st(e1, look=48)), (1.4, b.st(e1, look=54, tilt=22)), (2.2, k), (3.2, b.st(k, tilt=-6))], lambda t: dict(cp=1.6 * S(t / 1.4), sp=1.0 * S(t / 1.4, .1), jaw=5 * S(t / 1.4), look=6 * spasm(t, 1.5) + 7 * spasm(t, 3.3), tilt=9 * spasm(t, 1.5), np=4 * spasm(t, 3.3))),
                [(.35, b.st(e1, look=10, np=e1["np"] - 34, tilt=-14)), (.55, b.st(e1, look=6, np=e1["np"] - 38, tilt=16, lyaw=10)), (1.0, b.st(s, hipz=.86, hp=8, look=20, np=14, hipy=-.60))])
def climber(b):
    """Cae del techo sobre las cuatro patas; los codos, que lleva hacia arriba, se le vencen y queda sobre los antebrazos, con las rodillas en alto y temblando."""
    s = b.st(look=0, Ak=1.2, Ae=1.4, Fj=1.2, Fi=1.6); low = b.st(s, hipz=.70, look=-16, np=-8, hipy=-.38)
    e0 = b.chin(b.bow(b.st(s, hipz=.56, look=34, Ax=.42, Ay=1.0, Ak=1., Ae=-.7, Fa=.50, Fb=-.74, hipy=-.34)), .04)
    e1 = b.chin(b.bow(b.st(e0, hipz=.40, look=50, tilt=16, hipy=-.34, Fa=.54, Fb=-.80, Ax=.44)))
    k = b.chin(b.st(e1, look=40, tilt=-14))
    return quad(b, s, low, [(.34, b.st(low, hipz=.76, look=-26, hp=-4, Ay=.74, Ak=1.3, Ae=.6)), (HIT, e0), (.76, b.st(e0, hipz=.52, tilt=6)), (1.12, e1)], e1,
                ([(0, e1), (1.2, b.chin(b.st(e1, look=56, tilt=24, lyaw=8))), (2.1, b.st(e1, look=22, tilt=-6, np=e1["np"] - 26)), (2.6, k)], lambda t: dict(hipx=.004 * S(t * 11), hr=.9 * S(t * 9), cp=.6 * S(t * 12, .3) + 1.0 * S(t / 1.4), look=1.6 * S(t * 10))),
                [(.40, b.st(e1, look=8, np=e1["np"] - 34)), (.60, b.st(e1, look=14, np=e1["np"] - 26, tilt=-18)), (1.05, b.st(s, hipz=.72, look=-6, Ax=.46, Ay=.70, Ae=.6))])
def swine(b):
    """Las manos le fallan: clava los codos, estrella la careta en el suelo con la grupa en alto, y luego se le doblan las de atrás."""
    s = b.st(look=8, np=6); rec = b.st(s, hp=-10, look=-28, np=-16, hipy=-.60, hipz=.86)
    e0 = b.bow(b.st(s, hipz=.86, hipy=-.42, look=36, np=10, tilt=-8, Ax=.32, Ay=.44, Ak=.6, Ae=-.3)); e0 = b.chin(e0, .0)
    e1 = b.bow(b.kneel(b.st(e0, hipy=-.50, hp=16, look=44, np=30, tilt=24, lyaw=10), -.26, toes=60, out=.30)); e1 = b.kneel(e1, -.26, toes=60, out=.30)
    return quad(b, s, rec, [(.34, b.st(rec, hipz=.84, hipy=-.46, hp=2, look=-6, np=0, Az=b.base["Lz"] + .08, Ay=.30)), (HIT, e0), (.74, b.st(e0, look=30, tilt=6)), (.90, b.st(e0, look=42, tilt=14)), (1.25, e1)], b.st(e1, look=40),
                ([(0, b.st(e1, look=40)), (1.6, b.st(e1, look=48, tilt=30)), (2.4, b.st(e1, look=30, tilt=12, np=20)), (2.8, b.st(e1, look=48, tilt=20))], lambda t: dict(cp=2.4 * S(t / 1.5), sp=2 * S(t / 1.5, .08), hr=1.2 * S(t / 3), look=4 * spasm(t, 2.8), tilt=5 * spasm(t, 1.0))),
                [(.40, b.st(e1, look=8, np=8, tilt=0)), (.56, b.st(e1, look=10, np=8, tilt=-20)), (.72, b.st(e1, look=10, np=8, tilt=20)), (1.15, b.st(s, hipz=.74, hp=6, look=20, np=14))], (1.6, 4.5, 1.6))
def hound(b):
    """Las patas de delante se doblan, clava los codos y mete la cabeza entre ellas, con las orejas gachas; luego se rinden las de atrás."""
    s = b.st(look=0); rec = b.st(s, hp=-10, look=-30, np=-16, mp=-10, jaw=26, ears=30, hipy=-.42, hipz=.52, tail=-20)
    e0 = b.bow(b.st(s, hipz=.55, hipy=-.30, look=26, np=26, mp=16, jaw=16, ears=40, tail=-26, Ax=.10, Ay=.34, Az=.05, Ap=-80, Ac=60, Ak=.2, Ae=-.5))
    e1 = b.bow(b.kneel(b.st(e0, hipy=-.40, look=34, np=40, mp=22, tilt=20, jaw=12, ears=46, tail=-34), -.26, toes=40, out=.13)); e1 = b.kneel(e1, -.26, toes=40, out=.13)
    return quad(b, s, rec, [(.34, b.st(rec, hipz=.54, hipy=-.32, hp=2, look=-6, np=4, Ay=.24, Az=.20)), (HIT, e0), (.74, b.st(e0, look=36, tilt=8)), (1.10, e1)], b.st(e1, look=30),
                ([(0, b.st(e1, look=30)), (1.3, b.st(e1, look=36, tilt=24)), (2.1, b.st(e1, look=20, tilt=6, np=32)), (2.6, b.st(e1, look=36, tilt=-14))], lambda t: dict(cp=2.6 * S(t / .70), sp=1.6 * S(t / .70, .1), jaw=5 * S(t / .70), look=5 * spasm(t, 1.4), hr=.6 * S(t * 7))),
                [(.35, b.st(e1, look=4, np=16, tilt=0)), (.47, b.st(e1, look=4, np=16, tilt=-26, lyaw=12)), (.59, b.st(e1, look=4, np=16, tilt=26, lyaw=-12)), (.71, b.st(e1, look=4, np=16, tilt=-20, lyaw=8)), (1.10, b.st(s, hipz=.48, look=10, np=8, ears=20))], (1.5, 4.2, 1.5))
ACT = dict(Guest=guest, Observer=observer, Resident=resident, Goat=goat, Tracker=tracker, Climber=climber, Swine=swine, Hound=hound)

def bake(b):
    """Los tres movimientos por fotogramas; si algo se hunde, la cadera sube lo justo."""
    out = {}
    for name, (T, f) in zip(("Cae", "Rendida", "Levanta"), ACT[b.name](b)):
        loop = name == "Rendida"; f = keys(T, f) if isinstance(f, list) else f; n = round(T * FPS); fr = [f(T * i / n) for i in range(n if loop else n + 1)]; b.short = {}; pick = b.solid
        def sink(): return np.array([max(0., -.004 - np.percentile(b.skin(*b.solve(d), pick)[:, 2], .15)) for d in fr])
        for d in fr:                                                            # primero, cada pie y cada mano que se hunda
            for s in "LR":
                for g, k in (("foot", "h"), ("hand", "z")):
                    if g == "hand" and d[s + "g"] < .5: continue
                    for _ in range(2): d[s + k] += max(0., -b.low(d, s + g))
        first = sink(); total = 0
        for _ in range(4):
            up = sink()
            if up.max() < .003: break
            w = np.pad(up, 3, mode="wrap" if loop else "edge"); up = np.array([w[i:i + 7].max() * .5 + w[i + 1:i + 6].mean() * .5 for i in range(len(fr))])
            for d, u in zip(fr, up): d["hipz"] += u
            total = max(total, up.max())
        b.short = {}; last = None; jump = 0
        for d in fr:
            D, _ = b.solve(d)
            if last is not None: jump = max(jump, max(math.degrees(math.acos(min(1, max(-1, (np.trace(x.T @ y) - 1) / 2)))) for x, y in zip(last, D)))
            last = D
        say(b.name, name, "%.1f s; se hundía %.0f mm, queda %.0f; subida %.0f; mayor giro %.0f°; no llega" % (T, first.max() * 1000, sink().max() * 1000, total * 1000, jump), {k: round(v * 1000) for k, v in b.short.items() if v > .01})
        out[name] = (T, loop, fr)
    return out

def build(b):
    bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new(b.name); me.from_pydata(b.V.tolist(), [], b.tri.tolist()); me.polygons.foreach_set("use_smooth", np.ones(len(b.tri), bool))
    ul = me.uv_layers.new(name="UV"); li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li); ul.data.foreach_set("uv", b.uv[li].ravel()); ob = bpy.data.objects.new(b.name, me); bpy.context.collection.objects.link(ob)
    for j, name in enumerate(b.bn):
        g = ob.vertex_groups.new(name=name); s = np.where(b.wi == j, b.ww, 0).sum(1)
        for w in np.unique(np.round(s[s > .001], 2)): g.add(np.flatnonzero((s > .001) & (np.round(s, 2) == w)).tolist(), float(w), "REPLACE")
    m = bpy.data.materials.new(b.name); m.use_nodes = True; T = m.node_tree; p = next(x for x in T.nodes if x.type == "BSDF_PRINCIPLED"); art = ROOT + f"/Assets/_Project/Art/Creatures/{b.name}/{b.name}_"
    def tex(f): x = T.nodes.new("ShaderNodeTexImage"); x.image = bpy.data.images.load(art + f); return x
    c = tex("color.png"); T.links.new(c.outputs[0], p.inputs["Base Color"]); p.inputs["Roughness"].default_value = .6
    if b.name == "Hound": T.links.new(c.outputs[1], p.inputs["Alpha"])
    if os.path.exists(art + "emision.png"): T.links.new(tex("emision.png").outputs[0], p.inputs["Emission Color"]); p.inputs["Emission Strength"].default_value = 1.6
    me.materials.append(m); ar = bpy.data.armatures.new("Esqueleto"); ao = bpy.data.objects.new("Esqueleto", ar); bpy.context.collection.objects.link(ao); bpy.context.view_layer.objects.active = ao; bpy.ops.object.mode_set(mode="EDIT")
    for j, name in enumerate(b.bn):                                             # todos hacia arriba y sin girar, como el reposo del juego
        e = ar.edit_bones.new(name); e.head = b.P0[j]; e.tail = b.P0[j] + np.array([0, 0, .06]); e.roll = 0
        if b.par[j] >= 0: e.parent = ar.edit_bones[b.bn[b.par[j]]]
    bpy.ops.object.mode_set(mode="OBJECT"); a = ob.modifiers.new("Esqueleto", "ARMATURE"); a.object = ao; ob.parent = ao
    for q in ao.pose.bones: q.rotation_mode = "QUATERNION"
    return ob, ao
def put(b, ao, d):
    D, P = b.solve(d); bone = ao.data.bones; pb = ao.pose.bones
    for n in b.moved:
        i = b.I[n]; k = b.par[i]; B = np.array(bone[n].matrix_local.to_3x3()); L = D[k].T @ D[i] if k >= 0 else D[i]; pb[n].rotation_quaternion = Matrix((B.T @ L @ B).tolist()).to_quaternion()
        if k < 0: pb[n].location = Vector((B.T @ (P[0] - b.P0[0])).tolist())
    return D, P

def sheet(b, mot):
    from cuerpo import light, camera, world
    _, ao = build(b); ao.hide_render = True; sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 10; sc.cycles.use_denoising = True; sc.render.use_persistent_data = True; pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices(); [setattr(x, "use", x.type == "OPTIX") for x in pr.devices]; sc.cycles.device = "GPU"; W, H = 270, 270; sc.render.resolution_x, sc.render.resolution_y = W, H; sc.render.image_settings.file_format = "PNG"; sc.view_settings.view_transform = "AgX"
    bpy.ops.mesh.primitive_plane_add(size=12); fl = bpy.data.materials.new("suelo"); fl.use_nodes = True; next(x for x in fl.node_tree.nodes if x.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (.16, .17, .18, 1); bpy.context.object.data.materials.append(fl)
    tall = b.V[:, 2].max(); size = max(tall, 1.5 if b.name != "Hound" else 1.1); world((.16, .18, .21), 1.); c = np.array([0, .05, size * .42]); light("AREA", (2.2, 2.6, 2.8), c, 230, (1, .95, .88), 1.2); light("AREA", (-2.4, -1.4, 2.4), c, 120, (.6, .7, 1), 1.); light("AREA", (-2, 2.4, 1.6), c, 110, (.8, .9, 1), 1.)
    pick = [(m, t) for m, ts in (("Cae", (.12, .34, .60, .80, 1.1, 9)), ("Rendida", (1.5, 2.3)), ("Levanta", (.35, .60, .85, 1.15))) for t in ts]; N = len(pick); img = np.zeros((H * 2, W * N, 4), np.float32)
    for r, v in enumerate(((.8, 1, .18), (1, .04, .05))):
        for o in [o for o in bpy.data.objects if o.type == "CAMERA"]: bpy.data.objects.remove(o)
        v = np.array(v) / np.linalg.norm(v); camera(c + v * size * 2.35, c, 62)
        for i, (m, t) in enumerate(pick):
            fr = mot[m][2]; put(b, ao, fr[min(len(fr) - 1, round(t * FPS))]); sc.render.filepath = OV + f"_{b.name}.png"; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(OV + f"_{b.name}.png"); a = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); img[H * (1 - r):H * (2 - r), W * i:W * (i + 1)] = a.reshape(H, W, 4)
    os.remove(OV + f"_{b.name}.png"); im = bpy.data.images.new(b.name, W * N, H * 2); im.pixels.foreach_set(img.ravel()); im.filepath_raw = OV + b.name + ".png"; im.file_format = "PNG"; im.save(); say(b.name, "hoja")

def export(b, mot):
    _, ao = build(b); ad = ao.animation_data_create(); ix = [b.I[n] for n in b.moved]; par = [ix.index(b.par[i]) if b.par[i] >= 0 else -1 for i in ix]; txt = lambda x: struct.pack("<i", len(x.encode())) + x.encode(); sw = lambda v: (v[0], v[2], v[1])
    out = bytearray(b"SWHM") + struct.pack("<ii", 1, len(ix))
    for i, q in zip(ix, par): out += txt(b.bn[i]) + struct.pack("<i3f", q, *sw(b.P0[i]))
    out += struct.pack("<i", len(mot))
    for name, (T, loop, fr) in mot.items():
        act = bpy.data.actions.new(name); act.use_fake_user = True; ad.action = act; out += txt(name) + struct.pack("<fifi", T, int(loop), 0., len(fr))
        for t, d in enumerate(fr):
            D, P = put(b, ao, d)
            for n in b.moved: ao.pose.bones[n].keyframe_insert("rotation_quaternion", frame=1 + t)
            ao.pose.bones["Hips"].keyframe_insert("location", frame=1 + t); out += struct.pack("<3f", *sw(P[0]))
            for i, q in zip(ix, par): l = Matrix((D[ix[q]].T @ D[i] if q >= 0 else D[i]).tolist()).to_quaternion(); l = -l if l.w < 0 else l; out += struct.pack("<4h", *(round(max(-1, min(1, c)) * 32767) for c in (-l.x, -l.z, -l.y, l.w)))
    open(OUT_ + b.name + ".bytes", "wb").write(out); ad.action = bpy.data.actions["Cae"]; bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=BL + b.name + ".blend", compress=True, relative_remap=True); say(b.name, "exportada", len(out) // 1024, "KB")

for n in (list(ACT) if A[0] == "todas" else A[0].split(",")):
    b = Body(n); mot = bake(b)
    if "hoja" in A: sheet(b, mot)
    if "crear" in A: export(b, mot)
