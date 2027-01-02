"""Paso aparte: las animaciones de cada personaje.

  Crear:    blender -b CH_Nombre.blend --python mover.py -- crear <Nombre> <AN_Nombre.blend>
  Agachado: blender -b AN_Nombre.blend --python mover.py -- agachado <Nombre> <AN_Nombre.blend>   (rehace solo esos cuatro movimientos)
  Salto:    blender -b AN_Nombre.blend --python mover.py -- salto <Nombre> <AN_Nombre.blend>      (rehace solo los tres del salto)
  Correr:   blender -b AN_Nombre.blend --python mover.py -- correr <Nombre> <AN_Nombre.blend>     (rehace solo la carrera)
  Derribo:  blender -b AN_Nombre.blend --python mover.py -- derribo <Nombre> <AN_Nombre.blend>    (rehace solo caer por el escopetazo y levantarse)
  Escopeta: blender -b AN_Nombre.blend --python mover.py -- escopeta <Nombre> <AN_Nombre.blend>   (rehace solo apuntar con ella)
  Exportar: blender -b AN_Nombre.blend --python mover.py -- exportar <Nombre> <Movimientos_Nombre.bytes>

«Crear» pone en el esqueleto del personaje una acción por movimiento, con claves normales de Blender que se pueden retocar a mano.
«Exportar» lee las acciones tal como estén en el archivo (también las retocadas) y escribe lo que carga el juego.

Andar y correr parten de los ángulos de cadera, rodilla y tobillo de una persona a lo largo del paso (forma de las curvas
normales de marcha y carrera). El pie apoyado rueda de talón a punta sobre un suelo que se mueve a velocidad constante: no patina.
Ejes de Blender: X = izquierda del personaje, -Y = delante, Z = arriba.
"""
import math, struct, sys
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

BONES = ["Hips", "Spine", "Chest", "Neck", "Head", "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand",
         "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "RightUpperLeg", "RightLowerLeg", "RightFoot"]
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
rad = math.radians


def R(axis, deg): return Quaternion(axis, rad(deg))
def turn(pitch=0., yaw=0., roll=0.):
    """pitch: hacia delante; yaw: hacia su izquierda; roll: ladea hacia su izquierda."""
    return R(Z, yaw) @ R(X, pitch) @ R(Y, roll)


def ease(t):
    """Movimiento humano de un punto a otro: arranca y frena sin tirones (mínima sacudida)."""
    t = min(1., max(0., t)); return t * t * t * (10 + t * (6 * t - 15))


# ---------------------------------------------------------------- curvas

def spline(xs, ys, period=None):
    """Curva suave (segunda derivada continua) por los puntos; periódica si se da el periodo. ys puede ser vectorial."""
    xs = np.array(xs, float); ys = np.array(ys, float)
    if ys.ndim == 1: ys = ys[:, None]
    n = len(xs)
    if period:
        h = np.diff(np.append(xs, xs[0] + period)); d = (np.roll(ys, -1, 0) - ys) / h[:, None]; A = np.zeros((n, n)); b = np.zeros_like(ys)
        for i in range(n):
            j, k = (i - 1) % n, (i + 1) % n
            A[i, j] += h[j]; A[i, i] += 2 * (h[j] + h[i]); A[i, k] += h[i]; b[i] = 6 * (d[i] - d[j])
    else:
        h = np.diff(xs); d = np.diff(ys, axis=0) / h[:, None]; A = np.eye(n); b = np.zeros_like(ys)
        for i in range(1, n - 1): A[i, i - 1:i + 2] = h[i - 1], 2 * (h[i - 1] + h[i]), h[i]; b[i] = 6 * (d[i] - d[i - 1])
    m = np.linalg.solve(A, b)

    def f(x):
        if period: x = (x - xs[0]) % period + xs[0]
        else: x = min(max(x, xs[0]), xs[-1])
        i = min(int(np.searchsorted(xs, x, "right")) - 1, len(h) - 1); k = (i + 1) % n; t, H = x - xs[i], h[i]
        v = ys[i] + t * ((ys[k] - ys[i]) / H - H * (2 * m[i] + m[k]) / 6) + t * t * m[i] / 2 + t ** 3 * (m[k] - m[i]) / (6 * H)
        return v if len(v) > 1 else float(v[0])
    return f


def hermite(p0, v0, p1, v1, T, t):
    s = t / T
    return (2 * s**3 - 3 * s**2 + 1) * p0 + (s**3 - 2 * s**2 + s) * T * v0 + (-2 * s**3 + 3 * s**2) * p1 + (s**3 - s**2) * T * v1


# ---------------------------------------------------------------- esqueleto

class Rig:
    def __init__(self, arm):
        self.arm = arm; B = arm.data.bones
        self.rest = {b: B["SW_" + b].matrix_local.to_quaternion() for b in BONES}
        self.at = {b: B["SW_" + b].head_local.copy() for b in BONES}
        self.parent = {}
        for b in BONES:
            p = B["SW_" + b].parent
            while p and p.name[3:] not in BONES: p = p.parent
            self.parent[b] = p.name[3:] if p else None
        a = self.at
        self.arm_len = [(a["LeftLowerArm"] - a["LeftUpperArm"]).length, (a["LeftHand"] - a["LeftLowerArm"]).length]
        self.leg_len = [(a["LeftLowerLeg"] - a["LeftUpperLeg"]).length, (a["LeftFoot"] - a["LeftLowerLeg"]).length]
        toe = B["SW_LeftToes"].head_local; ank = a["LeftFoot"]
        self.ball = Vector((0, toe.y - ank.y, -ank.z)); self.heel = Vector((0, 0.055, -ank.z)); self.ankle = ank.z

    def frame(self, bone):
        """Marco en reposo de una extremidad: -Z a lo largo del hueso, X = eje de la bisagra."""
        i = BONES.index(bone); a = self.at[bone]
        d = (self.at[BONES[i + 1]] - a) if not bone.endswith(("Hand", "Foot")) else (a - self.at[BONES[i - 1]])
        return basis(-d.normalized(), None, X)


def basis(z, y=None, x=None):
    """Giro cuyo eje Z es z y cuyo Y (o X) es lo más parecido a lo pedido."""
    z = z.normalized()
    if y is not None: y = (y - z * y.dot(z)).normalized(); x = y.cross(z)
    else: x = (x - z * x.dot(z)).normalized(); y = z.cross(x)
    return Matrix((x, y, z)).transposed().to_quaternion()


class Pose:
    """Postura completa: giro de cada hueso respecto al reposo, en el espacio del personaje, y sitio de la cadera."""
    def __init__(self, rig):
        self.r = rig; self.q = {b: Quaternion() for b in BONES}; self.hips = rig.at["Hips"].copy(); self.ex = {}

    def pos(self, bone):
        p = self.r.parent[bone]
        return self.hips.copy() if p is None else self.pos(p) + self.q[p] @ (self.r.at[bone] - self.r.at[p])

    def swing_arm(self, side, flex, out, elbow, twist=0., wrist=0., roll=0.):
        """Brazo suelto, colgando del pecho: flex hacia delante, out separación, twist mete el antebrazo hacia el centro."""
        s = 1 if side == "Left" else -1
        u = self.q["Chest"] @ R(X, -flex) @ R(Y, -s * out) @ R(Z, -s * twist); f = u @ R(X, -elbow); h = f @ R(Z, -s * roll) @ R(X, -wrist)
        for b, q in ((side + "UpperArm", u), (side + "LowerArm", f), (side + "Hand", h)): self.q[b] = q @ self.r.frame(b).inverted()

    def reach(self, upper, target, pole):
        """Dos huesos hasta un punto. pole: hacia dónde sobresale el codo o la rodilla."""
        i = BONES.index(upper); mid, end = BONES[i + 1], BONES[i + 2]; leg = upper.endswith("Leg"); a, b = self.r.leg_len if leg else self.r.arm_len
        root = self.pos(upper); to = target - root; d = min(max(to.length, abs(a - b) + .02), (a + b) * .998); n = to.normalized()
        bend = (pole - n * pole.dot(n)).normalized(); c = (a * a + d * d - b * b) / (2 * a * d); c = min(1, max(-1, c)); m = root + n * a * c + bend * a * math.sqrt(1 - c * c); e = root + n * d
        x = n.cross(bend) * (-1 if leg else 1)                  # eje de la bisagra: perpendicular a los dos huesos aunque el codo se cierre del todo
        self.q[upper] = basis(root - m, None, x) @ self.r.frame(upper).inverted(); self.q[mid] = basis(m - e, None, x) @ self.r.frame(mid).inverted()
        return to.length / (a + b)

    def swivel(self, target, pole):
        """Hacia dónde sale el codo izquierdo, en grados alrededor de la línea hombro-mano; 0 = hacia fuera, atrás y abajo. Nunca pasa por dentro del pecho."""
        n = (target - self.pos("LeftUpperArm")).normalized(); z = Vector((1, .5, -.6)); z = (z - n * z.dot(n)).normalized(); v = (pole - n * pole.dot(n)).normalized()
        return math.atan2(n.dot(z.cross(v)), z.dot(v))

    def elbow_at(self, target, angle):
        n = (target - self.pos("LeftUpperArm")).normalized(); z = Vector((1, .5, -.6)); z = (z - n * z.dot(n)).normalized()
        return z * math.cos(angle) + n.cross(z) * math.sin(angle)

    def leg(self, side, thigh, knee, toe_up, out=3.):
        """Pierna en el aire: muslo hacia delante, rodilla doblada y punta del pie hacia arriba (negativo, estirada), en grados."""
        s = 1 if side == "Left" else -1
        u = self.q["Hips"] @ R(Y, -s * out) @ R(X, -thigh); f = u @ R(X, knee)
        self.q[side + "UpperLeg"] = u @ self.r.frame(side + "UpperLeg").inverted(); self.q[side + "LowerLeg"] = f @ self.r.frame(side + "LowerLeg").inverted()
        self.q[side + "Foot"] = R(Z, s * 5) @ R(X, -toe_up)

    def hand(self, side, fingers, palm):
        s = 1 if side == "Left" else -1
        self.q[side + "Hand"] = basis(-fingers, None, palm * -s) @ self.r.frame(side + "Hand").inverted()

    def foot(self, side, ankle, toe_up, yaw, knee=None):
        s = 1 if side == "Left" else -1
        k = self.reach(side + "UpperLeg", ankle, knee if knee is not None else Vector((s * .10 + math.sin(rad(yaw)) * .6, -1, 0)))
        self.q[side + "Foot"] = R(Z, yaw) @ R(X, -toe_up); return k


# ---------------------------------------------------------------- cómo es cada uno

class Who:
    def __init__(self, wide, turn_out, lead, hip, lean, tilt, swing, out, bend, sway, torch):
        self.wide, self.turn, self.lead, self.hip, self.lean, self.tilt, self.swing, self.out, self.bend, self.sway, self.torch = wide, turn_out, lead, hip, lean, tilt, swing, out, bend, sway, torch


WHO = {
    "Tecnico": Who(.030, 10, .05, .6, 2, 1, 1.0, 11, 16, 1.0, (.21, -.44, .37)),
    "Medico": Who(.000, 7, .06, 1.1, 0, -2.5, .9, 7, 18, 1.5, (.17, -.41, .35)),
    "Investigador": Who(.010, 6, .03, .4, 5, 3, .8, 8, 22, .8, (.18, -.38, .33)),
    "Explorador": Who(.045, 13, .09, .8, 3, 0, 1.15, 12, 17, 1.1, (.23, -.45, .40)),
    "Comunicador": Who(.005, 8, .05, .9, 1, 2.5, .95, 7, 20, 1.4, (.18, -.42, .34)),
    "Logistica": Who(.050, 12, .04, .5, 3, 0, 1.05, 13, 15, .9, (.24, -.46, .36)),
    "Guardabosques": Who(.040, 13, .06, .7, 4, -1, .95, 12, 19, 1.0, (.22, -.44, .37)),
    "Vigia": Who(.004, 8, .07, 1.05, 1, -1.5, 1.05, 7, 17, 1.35, (.17, -.41, .36)),
}

# ---------------------------------------------------------------- andar y correr

# Ángulos por porcentaje del paso (0 = el talón toca el suelo): cadera, rodilla y tobillo (+ = flexión / punta arriba).
GAITS = {
    # nombre: velocidad (m/s), metros por ciclo, parte del ciclo con el pie en el suelo
    "Andar": dict(v=1.5, L=1.45, duty=.61, lift=1., foot=[(0, 20), (.07, 2), (.13, 0), (.38, 0), (.48, -14), (.61, -56), (.70, -50), (.82, -8), (.92, 16)],
        hip=[(0, 27), (.12, 21), (.30, 3), (.50, -11), (.62, -1), (.75, 22), (.86, 30), (.94, 29)], knee=[(0, 6), (.13, 17), (.28, 10), (.42, 6), (.52, 16), (.62, 42), (.72, 62), (.82, 46), (.92, 12)],
        bob=.025, peak=.31, lean=3.5, pelvis=(8, 5.2, 1.8), side=.028, chest=9, arm=(24, -3), elbow=(23, 14), inn=9, press=1., drop=.008, nod=2.0),
    # La marcha normal del juego: paso largo y vivo, talón primero, rodilla casi recta al pisar y brazos sueltos (no de corredor).
    "Deprisa": dict(v=3.2, L=2.02, duty=.50, lift=1., foot=[(0, 21), (.06, 4), (.11, 0), (.29, 0), (.39, -16), (.50, -57), (.60, -55), (.76, -12), (.89, 15)],
        hip=[(0, 33), (.12, 25), (.27, 4), (.42, -14), (.52, -9), (.66, 21), (.80, 36), (.91, 36)], knee=[(0, 6), (.11, 20), (.23, 13), (.34, 9), (.43, 20), (.53, 46), (.64, 66), (.76, 48), (.90, 10)],
        bob=.026, peak=.27, lean=5, pelvis=(12, 5.0, 2.0), side=.022, chest=12, arm=(29, -2), elbow=(34, 17), inn=11, press=.8, drop=.010, nod=2.0),
    # Pisa cerca del cuerpo y con el pie casi plano, apoya poco y vuela: el talón sube hacia el glúteo, la rodilla tira hacia delante y el tronco va echado.
    "Correr": dict(v=5.2, L=3.15, duty=.29, lift=1., foot=[(0, 5), (.04, 0), (.14, 0), (.21, -20), (.29, -60), (.41, -78), (.57, -60), (.76, -10), (.92, 7)],
        hip=[(0, 34), (.08, 27), (.18, 6), (.30, -21), (.40, -12), (.58, 40), (.71, 63), (.85, 53)], knee=[(0, 19), (.08, 35), (.15, 34), (.28, 15), (.38, 50), (.52, 116), (.62, 110), (.79, 56), (.93, 21)],
        bob=.040, peak=.395, lean=17, pelvis=(11, 5.0, 3.0), side=.010, chest=17, arm=(42, -13), elbow=(88, 13), inn=20, press=.5, drop=.010, nod=2.4, centre=.40),
    # Agachado se avanza con pasos largos y pegados al suelo: el tronco casi no sube ni baja y las rodillas van hacia delante, no abiertas.
    "Agachado": dict(v=1.8, L=1.26, duty=.59, lift=1., foot=[(0, 13), (.07, 3), (.13, 0), (.34, 0), (.46, -20), (.59, -46), (.70, -42), (.83, -6), (.93, 12)],
        hip=None, knee=None, bob=.012, peak=.31, lean=0, pelvis=(10, 3., 1.5), side=.030, chest=9, arm=(13, -6), elbow=(84, 10), inn=26, press=.4, drop=.008, centre=.49),
}


def feet_of(rig, g, crouched):
    """Recorrido del tobillo respecto a la vertical de la cadera: (delante, alto) y giro del pie, para todo el ciclo."""
    L, duty = g["L"], g["duty"]; pitch = spline([a for a, _ in g["foot"]], [b for _, b in g["foot"]], 1.); up, low = rig.leg_len
    def fk(p):
        th, kn = rad(g["hipf"](p)), rad(g["kneef"](p)); return np.array([up * math.sin(th) + low * math.sin(th - kn), -up * math.cos(th) - low * math.cos(th - kn)])
    def contact(p):
        """Tobillo del pie apoyado si el punto de apoyo pasa de talón a punta; el suelo corre hacia atrás a L por ciclo."""
        a = pitch(p); q = R(X, -a); c = rig.heel if a > 0 else rig.ball; off = -(q @ c); flat = -c
        return np.array([-(off.y - flat.y), off.z]) + np.array([-L * p, 0.])
    # Pisa por delante y despega por detrás, repartido como en las curvas reales (algo más por detrás).
    centre = g.get("centre", .47 if crouched else .455)
    x0 = L * duty * centre + (0 if crouched else .0); e = 1e-3
    def stance(p): return contact(p) + np.array([x0, 0.])
    a0, a1 = stance(duty), stance(0.) ; v0 = (stance(duty) - stance(duty - e)) / e; v1 = (stance(e) - stance(0.)) / e
    T = 1 - duty
    if crouched:
        via = [(duty + T * .5, np.array([(a0[0] + a1[0]) / 2 + .02, rig.ankle + .100]))]
    else:
        # El vuelo sale de los ángulos reales, corregido para que empiece y acabe donde el pie deja y toca el suelo.
        hz = g["height"]; w = [fk(duty) + [0, hz], fk(1.) + [0, hz]]; via = []
        for s in (.30, .60, .84):
            p = duty + T * s; k = ease(s); f = fk(p) + [0, hz] + (a0 - w[0]) * (1 - k) + (a1 - w[1]) * k
            toe = (R(X, -pitch(p)) @ rig.ball).z; f[1] = max(f[1], .030 * math.sin(math.pi * s) + .012 - toe); via.append((p, f))
    ps = [duty] + [p for p, _ in via] + [1.]; pts = [a0] + [f for _, f in via] + [a1]
    vel = [v0] + [(pts[i + 1] - pts[i - 1]) / (ps[i + 1] - ps[i - 1]) for i in range(1, len(ps) - 1)] + [v1]
    # Velocidades interiores con aceleración continua.
    n = len(ps); A = np.eye(n); b = np.array(vel); h = np.diff(ps); d = np.diff(np.array(pts), axis=0) / h[:, None]
    for i in range(1, n - 1): A[i, i - 1:i + 2] = h[i], 2 * (h[i - 1] + h[i]), h[i - 1]; b[i] = 3 * (h[i] * d[i - 1] + h[i - 1] * d[i])
    vel = np.linalg.solve(A, b)
    def ankle(p):
        p %= 1.
        if p <= duty: return stance(p)
        i = min(int(np.searchsorted(ps, p, "right")) - 1, n - 2); return hermite(pts[i], vel[i], pts[i + 1], vel[i + 1], h[i], p - ps[i])
    return ankle, pitch


def gait(rig, who, name):
    """Un paso completo hacia delante. De lado y en diagonal el juego usa estos mismos pasos y gira la cadera hacia donde se va."""
    g = dict(GAITS[name]); low = name == "Agachado"; duty = g["duty"]
    if not low: g["hipf"] = spline([a for a, _ in g["hip"]], [b for _, b in g["hip"]], 1.); g["kneef"] = spline([a for a, _ in g["knee"]], [b for _, b in g["knee"]], 1.)
    leg = sum(rig.leg_len); joint = rig.at["LeftUpperLeg"] - rig.at["Hips"]; lane = abs(rig.at["LeftFoot"].x)
    g["height"] = rig.ankle + leg * .95
    ankle, pitch = feet_of(rig, g, low); yaw_a, list_a, tilt_a = g["pelvis"]; list_a *= who.sway
    width = lane + (.012 if low else (-.030 if name == "Andar" else -.045 if name == "Deprisa" else -.055)) + who.wide * .3
    def pelvis(p):
        c, s = math.cos(2 * math.pi * p), math.sin(2 * math.pi * p)
        yaw = -yaw_a * math.cos(2 * math.pi * (p - .02))        # al pisar con la izquierda, la cadera izquierda va por delante
        lst = list_a * math.sin(2 * math.pi * (p + .02))        # la cadera cae hacia la pierna que vuela
        side = g["side"] * (.6 + .4 * who.sway) * math.sin(2 * math.pi * (p - duty * .5 + .25))   # el peso va sobre el pie apoyado
        return yaw, lst, tilt_a * math.cos(4 * math.pi * (p - .05)), side
    # Altura de la cadera: la más alta con la que las dos piernas llegan sin estirarse del todo.
    # Tras cada pisada el cuerpo se hunde un instante: es lo que da la sensación de peso.
    sink = lambda p: sum(math.exp(-(((p * 2 - .20 + k) % 1. - .5) / .13) ** 2) for k in (.5,))
    bob = lambda p: g["bob"] * math.cos(4 * math.pi * (p - g["peak"])) - g.get("drop", 0.) * sink(p)
    def body(p, z):
        o = Pose(rig); yaw, lst, tilt, side = pelvis(p); lean = g["lean"] + who.lean * (.0 if low else .6)
        o.hips = Vector((side, rig.at["Hips"].y - (.0 if not low else -.075), z + bob(p)))
        if low:
            nod = math.cos(4 * math.pi * (p - .12)); l = who.lean * .5
            o.q["Hips"] = turn(20 + l + tilt, yaw, lst); o.q["Spine"] = turn(33 + l + .6 * nod, yaw * .1, -lst * .4); o.q["Chest"] = turn(39 + l + 1.6 * nod, -g["chest"] / yaw_a * yaw, -lst * .8)
            o.q["Neck"] = turn(20 + .8 * nod, -yaw * .3, -lst * .2); o.q["Head"] = turn(2 - .5 * nod, 0, who.tilt * .5)
        else:
            nod = g.get("nod", 1.1) * math.cos(4 * math.pi * (p - .10))
            o.q["Hips"] = turn(lean * .55 + tilt, yaw, lst); o.q["Spine"] = turn(lean * .85, yaw * .15, -lst * .45); o.q["Chest"] = turn(lean * 1.1 + nod * .8, -g["chest"] / yaw_a * yaw, -lst * .75)
            o.q["Neck"] = turn(lean * .55 + nod * .5, -g["chest"] / yaw_a * yaw * .35, -lst * .3); o.q["Head"] = turn(lean * .1 - nod * .4, 0, who.tilt * .6)
        return o
    def feet(o, p):
        out = []
        for s, side, q in ((1, "Left", p), (-1, "Right", p + .5)):
            fwd, z = ankle(q % 1.); w = q % 1.; air = max(0., math.sin(math.pi * (w - duty) / (1 - duty))) if w > duty else 0.
            out.append((side, Vector((s * (width + .012 * air), rig.at["LeftFoot"].y - fwd, z)), pitch(w), s * who.turn * (.8 if low else .55), Vector((s * (.17 if low else .10), -1, .10 if low else 0))))
        return out
    if low: base = LOW * rig.at["Hips"].z / .884
    else:
        base = 9.
        for i in range(200):
            p = i / 200; o = body(p, 0.)
            for side, a, toe, yaw, knee in feet(o, p):
                w = (p if side == "Left" else p + .5) % 1.
                if w > duty * 1.02 and w < .97: continue
                r = o.pos(side + "UpperLeg"); flat = math.hypot(a.x - r.x, a.y - r.y); reachz = math.sqrt(max(1e-4, (leg * .987) ** 2 - flat * flat)); base = min(base, a.z + reachz - r.z)
    def pose(p):
        o = body(p, base); worst = 0
        for side, a, toe, yaw, knee in feet(o, p): worst = max(worst, o.foot(side, a, toe, yaw, knee))
        o.ex["stretch"] = worst
        for s, side, q in ((1, "Left", p), (-1, "Right", p + .5)):
            # El brazo va a la contra de su pierna; el codo y la muñeca llegan un poco después que el hombro.
            amp, mid = g["arm"]; amp *= who.swing; w = -math.cos(2 * math.pi * (q - .03)); lag = -math.cos(2 * math.pi * (q - .09)); late = -math.cos(2 * math.pi * (q - .15))
            flex = mid + amp * w + 2.5 * math.cos(4 * math.pi * (q - .1)); el, ea = g["elbow"]
            o.swing_arm(side, flex + (22 if low else 0), (who.out * .85 if not low else who.out * .8 + 19), el + ea * lag + (who.bend - 17), g["inn"] * (.7 + .3 * lag), 6 - 9 * late, 8)
        return o
    return pose


# ---------------------------------------------------------------- parado

def stand(rig, who, t=0., shift=0., breath=0., look=0., nod=0.):
    """De pie con el peso en una pierna (shift 1 = la izquierda): cadera hacia ella, tronco y hombros a la contra."""
    o = Pose(rig); h = who.hip; a = rig.at; bent = abs(shift)
    o.hips = a["Hips"] + Vector((shift * .034 * h, .006 * breath * .3, -.007 - .004 * bent * h + .0015 * breath))
    o.q["Hips"] = turn(who.lean * .3, shift * 3.5 * h, -shift * 4.2 * h); o.q["Spine"] = turn(who.lean * .8 - .5 * breath, shift * 1.5 * h, shift * 1.0 * h)
    o.q["Chest"] = turn(who.lean * 1.3 - 1.3 * breath, -shift * 2.0 * h, shift * 3.0 * h); o.q["Neck"] = turn(who.lean * 1.0 + nod * .4 - .4 * breath, look * .45, who.tilt * .4 + shift * .8 * h)
    o.q["Head"] = turn(who.lean * .1 + nod, look, who.tilt - shift * 1.2 * h)
    for s, side in ((1, "Left"), (-1, "Right")):
        o.foot(side, Vector((s * (abs(a["LeftFoot"].x) - .012 + who.wide), a["LeftFoot"].y + s * who.lead - .02, rig.ankle)), 0, s * (who.turn + s * 3), Vector((s * (.16 + .10 * max(0, -s * shift)), -1, 0)))
    return o


def hang(o, who, side, shift=0., breath=0., lag=0.):
    s = 1 if side == "Left" else -1
    o.swing_arm(side, 2 + lag * 2.2 + .5 * breath, who.out + .9 * breath + s * shift * 1.5, who.bend + lag * 2 + .8 * breath, 24, 4 - lag * 2, 10)


def idle(rig, who, T=16.):
    # El peso cambia de pierna con un gesto claro y luego descansa; la respiración va aparte.
    S = spline([0, 1.2, 5.0, 6.3, 9.2, 10.5, 14.4, 15.4], [.85, .95, 1.0, -.55, -.9, -.75, -.2, .55], T); K = spline([0, 2.5, 5.5, 8, 10, 13, 15], [3, -7, -2, 9, 6, -4, 1], T); N = spline([0, 3, 6.4, 9, 12, 14.5], [0, 2.5, -1, 1.5, 3, 0], T)
    def pose(t):
        b = math.sin(2 * math.pi * t / 4 - .4 * math.sin(2 * math.pi * t / 4)); sh, later = S(t), S(t - .28); o = stand(rig, who, t, sh, b, K(t), N(t)); lag = (later - sh) * 2.2
        hang(o, who, "Left", later, b, lag); hang(o, who, "Right", later, b, -lag); return o
    return pose


LOW = .525   # altura de la cadera agachado (m), en una persona con la cadera a 0,884 de pie


def crouched(rig, who, T=8.):
    def pose(t):
        """Un pie plano delante y el otro detrás, sobre la punta y con la rodilla cerca del suelo. El peso se mece muy poco entre los dos."""
        b = math.sin(2 * math.pi * t / 4 - .4 * math.sin(2 * math.pi * t / 4)); s = math.sin(2 * math.pi * t / 8); o = Pose(rig); a = rig.at; k = a["Hips"].z / .884; l = who.lean * .5; h = who.hip
        o.hips = Vector((.010 * s * h + .012, a["Hips"].y + .055 + .008 * s, (LOW - .055) * k + .003 * b)); o.q["Hips"] = turn(12 + l, -13 + s, -2. - 1.2 * s * h)
        o.q["Spine"] = turn(23 + l - .6 * b, -9 + .5 * s, -.5); o.q["Chest"] = turn(28 + l - 1.5 * b, -5 - s, 1.5 + .8 * s * h); o.q["Neck"] = turn(14 - .6 * b, -2, who.tilt * .3); o.q["Head"] = turn(2 + b * .4, 1.5 * s, who.tilt * .7)
        lane = abs(a["LeftFoot"].x); wide = who.wide * .4
        o.foot("Left", Vector((lane + .010 + wide, a["LeftFoot"].y - .235, rig.ankle)), 0, 4 + who.turn * .5, Vector((.13, -1, .2)))
        lift = 46; q = R(X, lift); off = -(q @ rig.ball); ball = a["LeftFoot"].y + rig.ball.y + .335
        o.foot("Right", Vector((-lane - .020 - wide, ball + off.y, off.z)), -lift, -10 - who.turn * .4, Vector((-.30, -1, -.25)))
        # El antebrazo izquierdo descansa sobre el muslo, con la mano suelta por delante de la rodilla; el derecho, recogido, listo para lo que lleve.
        knee = o.pos("LeftLowerLeg"); o.reach("LeftUpperArm", knee + Vector((-.02, .085, .095 + .002 * b)), Vector((1, .75, -.2)))
        o.q["LeftHand"] = o.q["LeftLowerArm"] @ R(X, 24)
        o.swing_arm("Right", 14 + b, 12 + who.out * .2, 88 + b, 34, 2, 8)
        return o
    return pose


def lowering(rig, who, up):
    """Bajar o levantarse entero, desde la postura de pie hasta la de agachado (o al revés).
    Bajar: el cuerpo se deja caer, se hunde un poco de más y se asienta; el pecho y la cabeza llegan tarde y los brazos se abren para equilibrar.
    Levantarse: primero se echa el pecho encima de los pies y luego empujan las piernas."""
    T = .56 if up else .50; tall, small = idle(rig, who)(0.), crouched(rig, who)(0.); A, B = (small, tall) if up else (tall, small)
    if up:
        hip = spline([0, .12, .34, .60, .82, 1.], [0, .015, .40, .93, 1.0, 1.]); trunk = spline([0, .20, .45, .75, 1.], [0, -.02, .28, .86, 1.])
        tip = spline([0, .20, .42, .72, .90, 1.], [0, 7, 9, 1, -1.5, 0]); arms = spline([0, .25, .55, .85, 1.], [0, -4, -13, 4, 0])
    else:
        hip = spline([0, .10, .30, .52, .64, .82, 1.], [0, .05, .56, 1.04, 1.085, 1.01, 1.]); trunk = spline([0, .14, .42, .68, 1.], [0, .06, .78, 1.03, 1.])
        tip = spline([0, .16, .38, .62, .84, 1.], [0, 3, 10, 5, -1.5, 0]); arms = spline([0, .18, .42, .70, 1.], [0, 5, -15, -5, 0])
    steps = (("Right", .04, .52), ("Left", .22, .70)) if not up else (("Left", .10, .58), ("Right", .30, .80))
    def pose(s):
        u = min(1., max(0., s / T)); o = Pose(rig); h, k = hip(u), trunk(u); o.hips = A.hips.lerp(B.hips, h); add = tip(u); swing = arms(u)
        for b, w in (("Hips", .45), ("Spine", .8), ("Chest", 1.), ("Neck", .55), ("Head", -.15)): o.q[b] = R(X, add * w) @ A.q[b].slerp(B.q[b], min(1., max(0., k)))
        for side, t0, t1 in steps:
            e = ease((u - t0) / (t1 - t0)); a, b = A.pos(side + "Foot"), B.pos(side + "Foot"); p = a.lerp(b, e); p.z += .045 * math.sin(math.pi * e)
            sd = 1 if side == "Left" else -1; o.reach(side + "UpperLeg", p, Vector((sd * .16, -1, .1))); o.q[side + "Foot"] = R(X, 10 * math.sin(math.pi * e)) @ A.q[side + "Foot"].slerp(B.q[side + "Foot"], e)
        for sd, side in ((1, "Left"), (-1, "Right")):
            for b in ("UpperArm", "LowerArm", "Hand"):
                rel = lambda P: P.q["Chest"].inverted() @ P.q[side + b]
                o.q[side + b] = o.q["Chest"] @ R(Y, -sd * max(0., -swing) * .8) @ R(X, -swing * (1.25 if b != "UpperArm" else 1.)) @ rel(A).slerp(rel(B), min(1., max(0., k)))
        return o
    return T, pose


# ---------------------------------------------------------------- saltar

AIR = .47   # segundos en el aire de un salto normal (MovementSettings.JumpHeight y Gravity)


def leap(rig, who, running):
    """En el aire: 0 = los pies dejan el suelo, .5 = lo más alto, 1 = a punto de tocar. La altura la pone el juego; aquí solo el cuerpo.
    Parado: impulso con las puntas y los brazos, rodillas recogidas arriba y piernas que buscan el suelo.
    Corriendo: zancada con la izquierda por delante y la derecha, la que ha empujado, estirada atrás."""
    c = lambda *k: spline([0, .22, .50, .78, 1.], k)
    if running:
        trunk = c(13, 12, 9, 11, 15); hip = c(.035, .01, -.01, -.01, -.015); yaw = c(-9, -8, -5, -2, 0)
        L = c(52, 62, 56, 40, 27), c(74, 72, 50, 24, 13), c(-8, -5, 0, 6, 9); D = c(-26, -24, -10, 4, 8), c(14, 34, 58, 66, 58), c(-58, -48, -36, -28, -20)
        AL = c(-30, -34, -26, -8, 6), c(12, 18, 26, 24, 16), c(62, 58, 50, 48, 54); AR = c(38, 50, 46, 26, 8), c(10, 16, 26, 26, 16), c(88, 80, 62, 52, 56)
    else:
        trunk = c(3, 5, 12, 11, 9); hip = c(.05, .015, -.03, -.02, -.01); yaw = c(0, 0, 0, 0, 0)
        L = c(-2, 26, 60, 38, 17), c(5, 40, 92, 52, 24), c(-52, -40, -20, -8, -4); D = c(-5, 15, 44, 30, 12), c(5, 34, 82, 50, 22), c(-55, -44, -26, -10, -6)
        AL = c(24, 30, 12, 0, 4), c(14, 26, 40, 42, 28), c(78, 96, 84, 62, 46); AR = c(16, 24, 18, 8, 6), c(14, 24, 36, 38, 26), c(84, 100, 92, 68, 50)
    def pose(s):
        u = min(1., max(0., s / AIR)); o = Pose(rig); a = rig.at; l = trunk(u) + who.lean * .4; y = yaw(u); o.hips = a["Hips"] + Vector((0, 0, hip(u)))
        o.q["Hips"] = turn(l * .5, y, 0); o.q["Spine"] = turn(l * .85, y * .2, 0); o.q["Chest"] = turn(l, -y * .9, 0); o.q["Neck"] = turn(l * .4, -y * .3, 0); o.q["Head"] = turn(-1, 0, who.tilt * .5)
        for side, K in (("Left", L), ("Right", D)): o.leg(side, K[0](u), K[1](u), K[2](u), 3 + who.wide * 40)
        for side, K in (("Left", AL), ("Right", AR)): o.swing_arm(side, K[0](u) * who.swing, K[1](u) + who.out * .3, K[2](u), 22, 4, 8)
        return o
    return pose


def landing(rig, who):
    """Caer: las rodillas y la cadera se tragan el golpe, el pecho se adelanta, los brazos bajan abiertos y todo vuelve a su sitio."""
    T = .46; base = idle(rig, who)(0.)
    sink = spline([0, .12, .30, .52, .78, 1.], [0, .10, .165, .085, .012, 0.]); tip = spline([0, .14, .34, .58, .82, 1.], [0, 7, 17, 9, 1, 0]); arms = spline([0, .16, .40, .66, 1.], [0, 10, 16, 5, 0]); nod = spline([0, .22, .44, .75, 1.], [0, 7, 5, -1, 0])
    def pose(s):
        u = min(1., max(0., s / T)); o = Pose(rig); o.q.update({b: q.copy() for b, q in base.q.items()}); o.hips = base.hips + Vector((0, .055 * tip(u) / 17, -sink(u))); k = tip(u)
        for b, w in (("Hips", .55), ("Spine", .9), ("Chest", 1.15), ("Neck", .6)): o.q[b] = R(X, k * w) @ base.q[b]
        o.q["Head"] = R(X, nod(u)) @ base.q["Head"]
        for sd, side in ((1, "Left"), (-1, "Right")):
            o.reach(side + "UpperLeg", base.pos(side + "Foot"), Vector((sd * .22, -1, 0)))
            for b in ("UpperArm", "LowerArm", "Hand"): o.q[side + b] = R(Y, -sd * arms(u) * .9) @ R(X, -arms(u) * (.5 if b == "UpperArm" else 1.7)) @ base.q[side + b]
        return o
    return T, pose


# ---------------------------------------------------------------- gestos (mano izquierda, cabeza y tronco)

ANCHORS = ("Head", "Chest", "Hips", "Torch")


# Cambiando la batería: dónde (desde los ojos) y cómo sostiene el cuerpo la linterna, en los ejes del juego. Los mismos números, en HandRig.ChangeAt y ChangeTurn.
CHANGE = (.06, -.40, .37), (-29, 30)


def change_turn():
    """Giro de la linterna en ese momento, en los ejes de Blender: cristal arriba y a la derecha, tapa hacia la mano izquierda."""
    p, y = (rad(a) for a in CHANGE[1]); cp, sp, cy, sy = math.cos(p), math.sin(p), math.cos(y), math.sin(y)
    def go(v):
        a, b, c = -v.x, v.z, -v.y; b, c = b * cp - c * sp, b * sp + c * cp; a, c = a * cy + c * sy, -a * sy + c * cy; return Vector((-a, -c, b))
    m = Matrix([go(X), go(Y), go(Z)]).transposed(); return m.to_quaternion()


def torch_at(rig, who):
    """Eje de la linterna y hacia dónde apunta, como la lleva el cuerpo en el juego (los ojos, a 1,66 m)."""
    x, y, z = who.torch; return Vector((-x, -z, 1.66 + y)), Vector((0, -1, 0))


def V(x, y, z): return Vector((-x, -z, y))   # de los ejes del juego (derecha, arriba, delante) a los de Blender


def gestures(rig, who):
    """Cada gesto: duración y claves (segundo, ancla, sitio de la muñeca, dedos, palma, codo). El camino entre claves es una curva con frenada humana."""
    n = lambda *a: V(*a).normalized()
    G = {}
    G["LookAround"] = dict(T=4.8, head=[(0, 0, 0, 0), (.55, 2, 34, 3), (1.7, 3, 40, 3), (2.6, 1, -30, -2), (3.6, 2, -36, -3), (4.8, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.75, 0, 10, 0), (1.8, 0, 12, 0), (2.85, 0, -9, 0), (3.7, 0, -11, 0), (4.8, 0, 0, 0)])
    G["LookBehind"] = dict(T=3.2, head=[(0, 0, 0, 0), (.5, 4, -56, 6), (1.6, 6, -64, 7), (2.05, 3, -58, 5), (3.2, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.7, 1, -24, 0), (1.7, 1, -30, -1), (3.2, 0, 0, 0)])
    G["WipeForehead"] = dict(T=2.9, head=[(0, 0, 0, 0), (.55, 9, 5, -4), (1.2, 7, -6, 3), (1.7, 3, -4, 2), (2.9, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.6, 3, 2, 0), (1.5, 1, -2, 0), (2.9, 0, 0, 0)],
        hand=[(.62, "Head", V(.045, .195, .160), n(1, .30, -.10), n(0, .15, -1), n(-1, -.45, .35)), (1.28, "Head", V(-.125, .190, .125), n(.75, .45, -.2), n(.35, .1, -1), n(-1, -.35, .1)), (1.62, "Head", V(-.23, .03, .16), n(.35, .55, .5), n(.4, -.6, -.4), n(-1, -.6, 0))])
    G["RubNeck"] = dict(T=4.2, head=[(0, 0, 0, 0), (.7, 14, 8, -9), (1.5, 17, 3, -13), (2.4, 12, 12, -6), (3.1, 15, 5, -10), (4.2, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.8, 4, 3, -1), (3.0, 4, 2, -1), (4.2, 0, 0, 0)],
        hand=[(.88, "Head", V(-.150, -.015, -.035), n(.45, .25, -1), n(1, -.05, .45), n(-1, .0, .35))] + [(1.27 + i * .41, "Head", V(-.143, -.030 + (.022 if i % 2 else -.012), -.035 + (.012 if i % 2 else 0)), n(.5, .2 - .1 * (i % 2), -1), n(1, -.05, .5), n(-1, .03, .35)) for i in range(5)])
    G["CheckWrist"] = dict(T=3.3, head=[(0, 0, 0, 0), (.6, 24, 12, -3), (1.9, 27, 13, -3), (2.3, 18, 8, -2), (3.3, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.7, 5, 4, 0), (2.0, 5, 4, 0), (3.3, 0, 0, 0)],
        hand=[(.70, "Chest", V(-.055, -.06, .285), n(1, .12, .25), n(.05, -1, .30), n(-1, -.55, -.1)), (1.15, "Chest", V(-.045, -.045, .275), n(1, .15, .2), n(.05, -.85, .55), n(-1, -.45, -.1)), (2.05, "Chest", V(-.050, -.050, .278), n(1, .13, .2), n(.05, -.9, .45), n(-1, -.5, -.1))])
    G["FixStrap"] = dict(T=3.0, head=[(0, 0, 0, 0), (.5, 17, 9, -2), (1.7, 13, 6, 2), (3.0, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.6, 2, 2, 0), (1.15, -3, -3, 4), (1.55, 1, 1, -2), (3.0, 0, 0, 0)],
        hand=[(.62, "Chest", V(-.095, -.015, .215), n(.55, .75, -.1), n(.25, .0, -1), n(-1, -.8, -.1)), (1.15, "Chest", V(-.100, .060, .200), n(.45, 1, -.2), n(.2, .1, -1), n(-1, -.55, .0)), (1.6, "Chest", V(-.092, .005, .213), n(.5, .8, -.1), n(.25, 0, -1), n(-1, -.8, -.1)), (1.85, "Chest", V(-.092, .000, .216), n(.5, .8, -.1), n(.25, 0, -1), n(-1, -.8, -.1))])
    G["HandOnHip"] = dict(T=6.5, head=[(0, 0, 0, 0), (.9, -3, -10, 3), (2.6, 1, -14, 3), (3.7, 2, 12, -2), (5.3, 0, 8, -2), (6.5, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.9, -3, 4, 1.5), (3.6, -2, -3, 1.5), (5.4, -2, -2, 1), (6.5, 0, 0, 0)],
        hand=[(.75, "Hips", V(-.225, .130, .010), n(.40, -.40, 1), n(1, -.25, -.2), n(-1, .05, -.55)), (3.2, "Hips", V(-.222, .124, .005), n(.42, -.42, 1), n(1, -.25, -.2), n(-1, .02, -.6)), (5.5, "Hips", V(-.225, .128, .008), n(.40, -.40, 1), n(1, -.25, -.2), n(-1, .05, -.55))])
    tap = [(.62, 1.), (.86, 0.), (1.06, .75), (1.24, 0.), (1.44, .8), (1.62, 0.), (1.86, .7)]
    G["TapTorch"] = dict(T=2.9, head=[(0, 0, 0, 0), (.45, 19, -11, 0), (1.9, 22, -13, 2), (2.9, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.5, 4, -4, 0), (1.9, 4, -4, 0), (2.9, 0, 0, 0)],
        hand=[(t, "Torch", V(-.115 - .075 * o, .035 + .03 * o, -.015), n(.75, .12 + .25 * o, .8), n(.85, -.25, -.55), n(-1, -.9, -.15)) for t, o in tap])
    G["RollShoulders"] = dict(T=3.6, head=[(0, 0, 0, 0), (.6, 4, 0, -14), (1.3, 15, 0, -4), (2.0, 6, 0, 14), (2.7, -4, 0, 5), (3.6, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.7, 3, -3, -3), (1.4, -5, 2, 0), (2.2, -4, 3, 3), (2.8, 1, 0, 0), (3.6, 0, 0, 0)])
    G["TouchEar"] = dict(T=3.9, head=[(0, 0, 0, 0), (.6, 6, -10, -7), (1.7, 8, -14, -8), (2.8, 5, -8, -6), (3.9, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.7, 2, -3, 0), (2.8, 2, -4, 0), (3.9, 0, 0, 0)],
        hand=[(.70, "Head", V(-.190, -.045, .060), n(.38, 1, -.35), n(1, -.25, .0), n(-1, -.75, .25)), (1.05, "Head", V(-.176, -.040, .055), n(.32, 1, -.35), n(1, -.25, 0), n(-1, -.75, .25)), (2.75, "Head", V(-.178, -.043, .057), n(.32, 1, -.35), n(1, -.25, 0), n(-1, -.75, .25))])
    G["FixGlasses"] = dict(T=2.3, head=[(0, 0, 0, 0), (.55, 10, 2, 0), (.95, 5, 0, 0), (2.3, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.6, 2, 1, 0), (2.3, 0, 0, 0)],
        hand=[(.60, "Head", V(-.100, -.080, .215), n(.55, 1, -.20), n(.55, -.2, -1), n(-1, -.95, .1)), (.92, "Head", V(-.100, -.062, .210), n(.55, 1, -.22), n(.55, -.2, -1), n(-1, -.95, .1)), (1.12, "Head", V(-.112, -.068, .225), n(.5, 1, -.12), n(.55, -.2, -1), n(-1, -.95, .1))])
    G["CatchBreath"] = dict(T=5.2, pant=1, head=[(0, 0, 0, 0), (.8, 12, 0, 0), (2.4, 16, 4, 2), (3.7, 4, 0, 0), (5.2, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.9, 27, 0, 0), (3.7, 25, 0, 0), (5.2, 0, 0, 0)],
        hand=[(.95, "Thigh", V(-.015, .010, .115), n(.22, -1, .30), n(.10, -.25, -1), n(-1, .1, -.45)), (3.75, "Thigh", V(-.015, .010, .115), n(.22, -1, .30), n(.10, -.25, -1), n(-1, .1, -.45))])
    # Cosas del juego: usar algo y cambiar la batería. El sitio final lo ajusta el juego.
    G["Usar"] = dict(T=.95, head=[(0, 0, 0, 0), (.25, 5, 4, 0), (.95, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.30, 5, -7, 0), (.95, 0, 0, 0)],
        hand=[(.36, "Chest", V(-.02, .05, .50), n(.15, .25, 1), n(.45, -1, .1), n(-.8, -1, -.2)), (.48, "Chest", V(-.02, .04, .515), n(.15, .2, 1), n(.45, -1, .1), n(-.8, -1, -.2))])
    G["Bateria"] = dict(T=3., head=[(0, 0, 0, 0), (.3, 22, -8, 0), (1.05, 24, 6, -2), (1.5, 24, -6, 0), (2.5, 22, -8, 0), (3., 0, 0, 0)], trunk=[(0, 0, 0, 0), (.4, 6, -2, 0), (1.05, 5, 6, -2), (1.6, 6, -2, 0), (2.6, 5, -2, 0), (3., 0, 0, 0)],
        # La pila va entre las yemas (CharacterSkeleton: 13,5 cm por delante de la muñeca) y los tiempos son los de TorchBattery.cs: abre la tapa, se aparta para que caiga la gastada, al bolsillo, la mete y cierra.
        change=True, hand=[(.42, "Torch", V(-.055, -.055, -.262), n(.30, .22, .92), n(.90, .10, -.35), n(-1, -.7, -.3)), (.62, "Torch", V(-.095, -.085, -.275), n(.30, .22, .92), n(.75, .65, -.35), n(-1, -.7, -.3)), (1.05, "Hips", V(-.235, .015, .070), n(.35, -.85, .40), n(.8, .45, .25), n(-1, .1, -.5)), (1.20, "Hips", V(-.235, -.005, .070), n(.35, -.85, .40), n(.8, .45, .25), n(-1, .1, -.5)),
              (1.76, "Torch", V(-.065, -.051, -.276), n(.30, .22, .92), n(.75, .65, -.35), n(-1, -.7, -.3)), (2.02, "Torch", V(-.062, -.049, -.250), n(.30, .22, .92), n(.75, .65, -.35), n(-1, -.7, -.3)), (2.16, "Torch", V(-.075, -.070, -.288), n(.30, .22, .92), n(.75, .65, -.35), n(-1, -.7, -.3)), (2.34, "Torch", V(-.055, -.048, -.268), n(.30, .22, .92), n(.90, .10, -.35), n(-1, -.7, -.3)), (2.50, "Torch", V(-.055, -.048, -.268), n(.30, .22, .92), n(.75, .65, -.35), n(-1, -.7, -.3))])
    return G


def gesture(rig, who, name, g):
    T = g["T"]; H = spline([k[0] for k in g["head"]], [k[1:] for k in g["head"]]); K = spline([k[0] for k in g["trunk"]], [k[1:] for k in g["trunk"]])
    def track(keys, t):
        """Entre clave y clave, con parada suave (cabeza y tronco se mueven a golpes, no flotando)."""
        for a, b in zip(keys, keys[1:]):
            if t <= b[0]: k = ease((t - a[0]) / (b[0] - a[0])); return [x + (y - x) * k for x, y in zip(a[1:], b[1:])]
        return list(keys[-1][1:])
    def body(t):
        b = math.sin(2 * math.pi * t / 4); pant = 0.
        if g.get("pant"): pant = math.sin(2 * math.pi * t / 1.45) * ease(t / .8) * (1 - ease((t - 3.9) / 1.3))
        o = stand(rig, who, t, .5, b); h, k = track(g["head"], t), track(g["trunk"], t)
        q = turn(*k); half = turn(*(v * .5 for v in k)); o.q["Hips"] = turn(k[0] * .28, k[1] * .15, 0) @ o.q["Hips"]
        o.hips += Vector((0, abs(k[0]) * .0030, -abs(k[0]) * .0012))
        for s, side in ((1, "Left"), (-1, "Right")): o.foot(side, Vector((s * (abs(rig.at["LeftFoot"].x) - .012 + who.wide), rig.at["LeftFoot"].y + s * who.lead - .02, rig.ankle)), 0, s * (who.turn + s * 3), Vector((s * .2, -1, 0)))
        o.q["Spine"] = half @ o.q["Spine"] @ R(X, -1.5 * pant); o.q["Chest"] = q @ o.q["Chest"] @ R(X, -4 * pant); o.q["Neck"] = turn(k[0] * .6 + h[0] * .45, k[1] * .8 + h[1] * .45, h[2] * .45) @ o.q["Neck"]; o.q["Head"] = turn(k[0] * .35 + h[0], k[1] * .7 + h[1], h[2]) @ o.q["Head"]
        hang(o, who, "Left", .5, b); hang(o, who, "Right", .5, b); return o
    def spot(o, key):
        _, anchor, at, fingers, palm, pole = key
        if anchor == "Torch" and g.get("change"): c = CHANGE[0]; p = V(c[0], 1.66 + c[1], c[2]); q = change_turn()
        elif anchor == "Torch": p, _d = torch_at(rig, who); q = Quaternion()
        elif anchor == "Thigh": a, b = o.pos("LeftUpperLeg"), o.pos("LeftLowerLeg"); p = a.lerp(b, .60); q = Quaternion()
        else: p = o.pos(anchor); q = o.q[anchor]
        side = Vector((-1 if False else 1, 1, 1)); return p + q @ at, q @ fingers, q @ palm, q.slerp(Quaternion(), .5) @ pole
    def pose(t):
        o = body(t)
        if "hand" not in g: o.ex["w"] = 0.; return o
        keys = g["hand"]; free = (o.pos("LeftHand"), ) ; rest_q = {b: o.q[b].copy() for b in ("LeftUpperArm", "LeftLowerArm", "LeftHand")}
        i0 = BONES.index("LeftHand"); fr = rig.frame("LeftHand"); hq = o.q["LeftHand"] @ fr; loose = (free[0], hq @ -Z, hq @ -X, (o.pos("LeftLowerArm") - (o.pos("LeftUpperArm") + free[0]) * .5).normalized())
        end = keys[-1][0]; line = [(0., loose)] + [(k[0], spot(o, k)) for k in keys] + [(T, loose)]
        for (ta, a), (tb, b) in zip(line, line[1:]):
            if t <= tb: break
        u = (t - ta) / max(1e-4, tb - ta); k = ease(u); far = (b[0] - a[0]).length
        p = a[0].lerp(b[0], k)
        if ta == 0. or tb == T or far > .22: p += (Vector((.10, -.17, -.02)) if name != "Bateria" else Vector((.06, -.12, .04))) * min(1., far / .5) * math.sin(math.pi * k)   # rodea el cuerpo, no lo atraviesa
        # Codo y muñeca van de una postura a la otra por la articulación, no por el aire: ni medias vueltas ni muñecas imposibles.
        def joints(key):
            o.reach("LeftUpperArm", key[0], key[3]); o.hand("Left", key[1], key[2]); return o.swivel(key[0], key[3]), o.q["LeftLowerArm"].inverted() @ o.q["LeftHand"]
        (sa, wa), (sb, wb) = joints(a), joints(b)
        o.reach("LeftUpperArm", p, o.elbow_at(p, sa + (sb - sa) * k)); o.q["LeftHand"] = o.q["LeftLowerArm"] @ wa.slerp(wb, ease(u * 1.15 - .075))
        o.ex["w"] = ease(t / keys[0][0]) if t < keys[0][0] else 1 - ease((t - end) / (T - end)) if t > end else 1.
        if o.ex["w"] < .02: o.q.update({b: rest_q[b].slerp(o.q[b], max(0., o.ex["w"] / .02)) for b in rest_q})
        name_of = lambda key: "Hips" if key[1] == "Thigh" else key[1]
        A = name_of(keys[0]) if ta == 0. else name_of(keys[min(len(keys), max(1, [x[0] for x in line].index(ta))) - 1]); B = A if tb == T else name_of(keys[[x[0] for x in line].index(tb) - 1])
        for n in ANCHORS: o.ex["a_" + n] = (0. if n != A else 1 - (k if A != B else 0)) + (k if n == B and A != B else 0)
        return o
    return pose


# ---------------------------------------------------------------- en el suelo

def crawl(rig, who, still):
    def pose(p):
        """Boca abajo sobre los antebrazos: tira con un brazo y empuja con la pierna contraria."""
        o = Pose(rig); c, s = math.cos(2 * math.pi * p), math.sin(2 * math.pi * p); m = 0. if still else 1.; b = math.sin(2 * math.pi * p) if still else 0.
        o.hips = Vector((.030 * s * m, .30, .165 + .012 * math.cos(4 * math.pi * p) * m)); o.q["Hips"] = turn(85, 0, 0) @ turn(0, 0, 0); o.q["Hips"] = R(Z, 9 * c * m) @ R(Y, 5 * s * m) @ R(X, 85)
        o.q["Spine"] = R(Z, 4 * c * m) @ R(X, 77 - b); o.q["Chest"] = R(Z, -8 * c * m) @ R(Y, -6 * s * m) @ R(X, 60 - 2.5 * b + 2 * math.cos(4 * math.pi * p) * m); o.q["Neck"] = R(Z, -3 * c * m) @ R(X, 34 - 2 * b); o.q["Head"] = R(Z, (3 * s * m) + (4 if still else 0)) @ R(Y, 6 if still else 0) @ R(X, (12 if still else 9) - 2 * b)
        for sd, side, q in ((1, "Left", p), (-1, "Right", p + .5)):
            q %= 1.; pull = .56; k = q / pull if q < pull else 0; air = 0.
            if m == 0: y = -.02
            elif q < pull: y = -.20 + .30 * k                       # apoyado: el cuerpo pasa por encima
            else: k = ease((q - pull) / (1 - pull)); y = .10 - .30 * k; air = math.sin(math.pi * k)
            hand = Vector((sd * (.21 + .05 * air), -.46 + y - .02, .055 + .075 * air)); o.reach(side + "UpperArm", hand, Vector((sd, .35, -.10 + .3 * air))); o.hand(side, Vector((-sd * .35, -1, -.12 - .3 * air)), Vector((-sd * .15, 0, -1)))
            q2 = (q + .5) % 1.; y2 = 0.; bend = 0.
            if m: bend = (1 - ease(q2 / pull)) if q2 < pull else ease((q2 - pull) / (1 - pull))
            foot = Vector((sd * (.15 + .11 * bend), 1.10 - .27 * bend, .085 + .015 * bend)); o.reach(side + "UpperLeg", foot, Vector((sd * 1., -.10, -.15))); o.q[side + "Foot"] = R(Z, sd * (12 + 18 * bend)) @ R(X, 78 - 12 * bend)
        return o
    return pose


def blend(rig, A, B, k):
    """De una postura a otra, articulación a articulación."""
    o = Pose(rig); o.hips = A.hips.lerp(B.hips, k)
    for b in BONES:
        p = rig.parent[b]; la, lb = (A.q[p].inverted() @ A.q[b], B.q[p].inverted() @ B.q[b]) if p else (A.q[b], B.q[b]); q = la.slerp(lb, k); o.q[b] = o.q[p] @ q if p else q
    return o


FALL, RISE = .80, 1.40   # segundos de caer y de levantarse (CharacterAnimator.Knock los lee del movimiento)


def knocked(rig, who):
    """El escopetazo de un compañero: el golpe le dobla el pecho hacia atrás, los pies dejan el suelo, cae de culo, luego de espaldas, y la cabeza y las piernas rebotan.
    El empujón lo pone el juego; aquí el cuerpo cae casi en el sitio."""
    base = idle(rig, who)(0.); K = rig.at["Hips"].z / .884; c = lambda *k: spline([0, .12, .32, .54, .68, .80, 1.], k)
    z = c(.884, .90, .74, .155, .135, .145, .128); y = c(0, .03, .13, .22, .24, .25, .25)
    hip = c(0, -6, -30, -48, -76, -86, -87); spine = c(2, -16, -30, -42, -80, -87, -88); chest = c(3, -26, -22, -32, -80, -90, -89); neck = c(3, -4, 6, 0, -66, -84, -82); head = c(1, 16, 26, 14, -72, -70, -84)
    L = c(4, 6, 42, 74, 66, 46, 12), c(8, 12, 40, 58, 44, 36, 14), c(0, 6, 22, 30, 62, 76, 74); D = c(-4, 12, 54, 88, 70, 52, 34), c(6, 26, 62, 82, 70, 66, 62), c(0, 0, 14, 20, 48, 60, 40)
    AL = c(4, 34, 74, 52, 40, 18, 4), c(12, 24, 40, 62, 74, 72, 66), c(16, 40, 34, 30, 34, 22, 16); AR = c(4, 26, 62, 30, 24, 14, 2), c(12, 28, 48, 50, 56, 52, 48), c(18, 52, 44, 26, 40, 30, 26)
    def pose(s):
        u = min(1., max(0., s / FALL)); o = Pose(rig); o.hips = Vector((0, rig.at["Hips"].y + y(u), z(u) * K)); side = 5 * math.sin(math.pi * min(1., u * 1.3))
        for b, f, w in (("Hips", hip, 1.), ("Spine", spine, 1.), ("Chest", chest, 1.), ("Neck", neck, .6), ("Head", head, .3)): o.q[b] = R(Y, side * w) @ R(X, f(u))
        for sd, C in (("Left", L), ("Right", D)): o.leg(sd, C[0](u), C[1](u), C[2](u), 7)
        for sd, C in (("Left", AL), ("Right", AR)): o.swing_arm(sd, C[0](u), C[1](u), C[2](u), 10, 6, 8)
        return blend(rig, base, o, ease(u / .15))
    return pose


def rising(rig, who):
    """Desde el suelo: se incorpora sobre un codo, se sienta, mete los pies debajo y se levanta por la postura de agachado."""
    flat = knocked(rig, who)(FALL); low = crouched(rig, who)(0.); T, stand_up = lowering(rig, who, True); K = rig.at["Hips"].z / .884; A = .48; B = RISE - T - A
    sit = Pose(rig); sit.hips = Vector((0, rig.at["Hips"].y + .23, .135 * K)); [sit.q.__setitem__(b, turn(p, w)) for b, p, w in (("Hips", -28, -6), ("Spine", -4, -9), ("Chest", 14, -12), ("Neck", 18, -4), ("Head", 12, 6))]
    lane = abs(rig.at["LeftFoot"].x) + .03; feet = {"Left": Vector((lane, -.36, rig.ankle)), "Right": Vector((-lane - .03, -.24, rig.ankle))}
    for s, side in ((1, "Left"), (-1, "Right")): sit.foot(side, feet[side], 0, s * 8, Vector((s * .25, -1, .9)))
    sit.reach("RightUpperArm", Vector((-.27, rig.at["Hips"].y + .42, .05)), Vector((-.6, 1, .2))); sit.hand("Right", Vector((-.5, .7, -.2)), Vector((0, 0, -1))); sit.swing_arm("Left", 52, 16, 40, 20, 4, 8)
    def pose(s):
        if s >= A + B: return stand_up(s - A - B)
        if s < A:
            k = ease(s / A); o = blend(rig, flat, sit, k)                              # primero la cabeza y el pecho, la cadera casi no se mueve
            up = ease(s / A * 1.25); o.q["Neck"] = flat.q["Neck"].slerp(sit.q["Neck"], up); o.q["Head"] = flat.q["Head"].slerp(sit.q["Head"], up); P, Q, t = flat, sit, k
        else: t = ease((s - A) / B); o = blend(rig, sit, low, t); P, Q = sit, low; o.hips.y -= .05 * math.sin(math.pi * t)
        for sd, side in ((1, "Left"), (-1, "Right")):
            e = ease(t * 1.5 - (.5 if side == "Right" else 0)) if s >= A else t; a, b = P.pos(side + "Foot"), Q.pos(side + "Foot"); p = a.lerp(b, e); p.z = max(p.z, rig.ankle) + .05 * math.sin(math.pi * e)
            if s >= A: o.reach(side + "UpperLeg", p, Vector((sd * .25, -1, .6))); o.q[side + "Foot"] = P.q[side + "Foot"].slerp(Q.q[side + "Foot"], e)
        return o
    return pose


def revive(rig, who):
    def pose(p):
        """Compresiones: una rodilla en el suelo, brazos rectos y todo el tronco bajando."""
        o = Pose(rig); a = rig.at; k = ease(p / .36) if p < .36 else 1 - ease((p - .36) / .64); z = a["Hips"].z
        o.hips = Vector((-.02, a["Hips"].y - .02 - .045 * k, z - .44 * z / .90 - .022 * k)); o.q["Hips"] = turn(16 + 5 * k, 0, 0); o.q["Spine"] = turn(32 + 6 * k); o.q["Chest"] = turn(45 + 8 * k); o.q["Neck"] = turn(32 + 2 * k); o.q["Head"] = turn(40 - 5 * k)
        h = o.hips; o.reach("RightUpperLeg", Vector((h.x - .11, h.y + .40, .09)), Vector((-.1, -1, -.6))); o.q["RightFoot"] = R(X, 70); o.foot("Left", Vector((h.x + .13, h.y - .36, rig.ankle)), 0, 8, Vector((.15, -1, .3)))
        chest = Vector((0, -.58, .30 - .045 * k)); o.reach("LeftUpperArm", chest + Vector((.03, 0, .03)), Vector((1, .3, -.2))); o.reach("RightUpperArm", chest + Vector((-.03, 0, 0)), Vector((-1, .3, -.2)))
        o.hand("Left", Vector((-.5, -.8, -.25)), Vector((0, .2, -1))); o.hand("Right", Vector((.5, -.8, -.25)), Vector((0, .2, -1))); return o
    return pose


# ---------------------------------------------------------------- escopeta

# Dónde apoya la culata: desde la articulación del hombro izquierdo, en los ejes del juego (derecha, arriba, delante). Los mismos números, en HandRig.Pocket.
POCKET = (-.022, -.018, .118)
# El arma, desde el centro de la cantonera y a su tamaño en la mano: puño, guardamanos por debajo y boca (derecha, arriba, delante).
GUN = dict(grip=(0, .002, .311), fore=(0, .039, .538), muzzle=(0, .078, .862))


def shotgun(rig, who, T=4.):
    """Apuntar con la escopeta (foto del usuario, 2026-12-31): espalda encorvada hacia delante, hombros subidos, la cabeza adelantada y caída sobre la culata,
    y el brazo de delante a medio doblar, con la palma por debajo. El arma va en la izquierda (la derecha lleva la linterna), así que el hombro adelantado es el derecho.
    De aquí el juego usa el tronco, la cabeza y los codos; las piernas, las de andar o correr."""
    def pose(t):
        b = math.sin(2 * math.pi * t / T); o = stand(rig, who, 0., 0., 0.); a = rig.at; lane = abs(a["LeftFoot"].x)
        o.hips = a["Hips"] + Vector((.0, -.015, -.045)); o.q["Hips"] = turn(8, 14, 0)
        o.foot("Right", Vector((-lane - .02, a["RightFoot"].y - .20, rig.ankle)), 0, -4); o.foot("Left", Vector((lane + .03, a["LeftFoot"].y + .17, rig.ankle)), 0, 24)
        o.q["Spine"] = turn(24 - .3 * b, 21, 0); o.q["Chest"] = turn(45 - .7 * b, 30, 3); o.q["Neck"] = turn(58 - .3 * b, 15, 9); o.q["Head"] = turn(12, 5, 14)
        at = o.pos("LeftUpperArm") + V(*POCKET); G = {k: at + V(*v) for k, v in GUN.items()}; o.gun = at
        o.reach("LeftUpperArm", G["grip"] + V(-.030, -.045, -.060), V(-.75, -.75, -.10)); o.hand("Left", V(.45, .35, .80), V(.80, -.10, -.55))
        o.reach("RightUpperArm", G["fore"] + V(.030, -.045, -.075), V(.18, -1., -.10)); o.hand("Right", V(-.55, .15, .80), V(-.25, .95, .10))
        return o
    return pose


# ---------------------------------------------------------------- acciones

def clips(rig, who):
    """nombre -> (segundos, claves por segundo, bucle, metros por ciclo, apoyo, función de 0..1 o de segundos)"""
    out = {}
    T = 16.; f = idle(rig, who, T); out["Reposo"] = (T, 10, 1, 0, 1, f)
    for n, g in GAITS.items(): t = g["L"] / g["v"]; f = gait(rig, who, n); out[n] = (t, 30 / t, 1, g["L"], g["duty"], lambda s, f=f, t=t: f(s / t))
    T = 8.; out["AgachadoQuieto"] = (T, 10, 1, 0, 1, crouched(rig, who, T))
    for n, up in (("Agacharse", False), ("Levantarse", True)): T, f = lowering(rig, who, up); out[n] = (T, 60, 0, 0, 1, f)
    out["Saltar"] = (AIR, 60, 0, 0, 1, leap(rig, who, False)); out["SaltarCorriendo"] = (AIR, 60, 0, 0, 1, leap(rig, who, True)); T, f = landing(rig, who); out["Aterrizar"] = (T, 60, 0, 0, 1, f)
    f = crawl(rig, who, False); out["Arrastrarse"] = (1.4, 24, 1, 1., 1, lambda s, f=f: f(s / 1.4))
    f2 = crawl(rig, who, True); out["Caido"] = (3., 12, 1, 0, 1, lambda s: f2(s / 3.))
    out["Derribo"] = (FALL, 60, 0, 0, 1, knocked(rig, who)); out["Incorporarse"] = (RISE, 60, 0, 0, 1, rising(rig, who))
    out["ApuntarEscopeta"] = (4., 12, 1, 0, 1, shotgun(rig, who))
    f3 = revive(rig, who); t3 = 1 / 1.85; out["Reanimar"] = (t3, 40, 1, 0, 1, lambda s: f3(s / t3))
    for n, g in gestures(rig, who).items(): out[n] = (g["T"], 24, 0, 0, 1, gesture(rig, who, n, g))
    return out


FPS = 60


CROUCH = ("Agachado", "AgachadoQuieto", "Agacharse", "Levantarse")
JUMP = ("Saltar", "SaltarCorriendo", "Aterrizar")
PARTS = {"agachado": CROUCH, "salto": JUMP, "correr": ("Correr",), "pila": ("Bateria",), "derribo": ("Derribo", "Incorporarse"), "escopeta": ("ApuntarEscopeta",)}


def crear(name, path, only=None):
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); rig = Rig(arm); who = WHO[name]; sc = bpy.context.scene; sc.render.fps = FPS
    for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
    arm.animation_data_create(); info = {}
    for clip, (T, rate, loop, L, duty, f) in clips(rig, who).items():
        if only and clip not in only: continue
        if clip in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[clip])
        act = bpy.data.actions.new(clip); act.use_fake_user = True; arm.animation_data.action = act
        n = max(2, round(T * rate)); last = {}; track = {}; worst = 0.
        for i in range(n + 1):
            t = T * i / n; o = f(0. if loop and i == n else t); frame = t * FPS; worst = max(worst, o.ex.get("stretch", 0))
            for b in BONES:
                p = rig.parent[b]; q = rig.rest[b].inverted() @ (o.q[p].inverted() if p else Quaternion()) @ o.q[b] @ rig.rest[b]
                if b in last and last[b].dot(q) < 0: q = -q
                last[b] = q; [track.setdefault((f'pose.bones["SW_{b}"].rotation_quaternion', k), []).append((frame, q[k])) for k in range(4)]
            v = rig.rest["Hips"].inverted() @ (o.hips - rig.at["Hips"]); [track.setdefault(('pose.bones["SW_Hips"].location', k), []).append((frame, v[k])) for k in range(3)]
            for e, val in o.ex.items():
                if e != "stretch": track.setdefault((f'["{e}"]', 0), []).append((frame, val))
        for (dp, k), pts in track.items():
            if dp.startswith("["): arm[dp[2:-2]] = 0.
            c = act.fcurve_ensure_for_datablock(arm, dp, index=k); c.keyframe_points.add(len(pts)); c.keyframe_points.foreach_set("co", [x for p in pts for x in p])
            for kp in c.keyframe_points: kp.interpolation = "BEZIER"; kp.handle_left_type = kp.handle_right_type = "AUTO"
            if loop: c.modifiers.new("CYCLES")
            c.update()
        act["segundos"], act["bucle"], act["metros"], act["apoyo"] = T, loop, float(L), float(duty); info[clip] = round(worst, 3)
    print("ACCIONES", name, info); arm.animation_data.action = bpy.data.actions["Reposo"]; sc.frame_start = 0; sc.frame_end = round(16 * FPS)
    if only: bpy.ops.wm.save_as_mainfile(filepath=path, compress=True); return
    for m in [o for o in bpy.data.objects if o.type == "MESH" and o.name not in ("Body_LOD0", "Accent")]: bpy.data.objects.remove(m)
    bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=path, compress=True)


def unity_v(v): return (-v.x, v.z, -v.y)
def unity_q(q): return (q.x, -q.z, q.y, q.w)     # misma vuelta vista desde ejes de mano izquierda


def exportar(name, path):
    """Formato: 'SWMV', versión, nº de movimientos, reposo; por movimiento: nombre, segundos, bucle, metros, apoyo, fotogramas y por fotograma
    cadera (respecto al reposo, m), 17 giros y 5 valores (peso de la mano y de cada ancla)."""
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); rig = Rig(arm); sc = bpy.context.scene; out = bytearray(b"SWMV"); acts = [a for a in bpy.data.actions if "segundos" in a]; out += struct.pack("<ii", 1, len(acts))
    for b in BONES: out += struct.pack("<3f", *unity_v(rig.at[b]))
    for a in sorted(acts, key=lambda a: a.name):
        arm.animation_data.action = a
        if not arm.animation_data.action_slot and a.slots: arm.animation_data.action_slot = a.slots[0]
        T = a["segundos"]; n = max(2, round(T * (30 if not a["bucle"] or T < 4 else 10))); n = max(n, 32) if a["bucle"] else n; raw = a.name.encode(); out += struct.pack("<i", len(raw)) + raw + struct.pack("<fifii", T, int(a["bucle"]), a["metros"], 0, n + 1) + struct.pack("<f", a["apoyo"])
        keys = {c.data_path for l in a.layers for s in l.strips for bag in s.channelbags for c in bag.fcurves}
        for e in ("w",) + tuple("a_" + x for x in ANCHORS):
            if f'["{e}"]' not in keys and e in arm: arm[e] = 0.
        for i in range(n + 1):
            fr = T * i / n * FPS; sc.frame_set(int(fr), subframe=fr - int(fr)); pb = arm.pose.bones
            out += struct.pack("<3f", *unity_v(pb["SW_Hips"].matrix.to_translation() - rig.at["Hips"]))
            for b in BONES: q = pb["SW_" + b].matrix.to_quaternion() @ rig.rest[b].inverted(); q.normalize(); out += struct.pack("<4h", *(max(-32767, min(32767, round(v * 32767))) for v in unity_q(q)))
            out += struct.pack("<5f", *(float(arm.get(e, 0.)) for e in ("w",) + tuple("a_" + x for x in ANCHORS)))
    open(path, "wb").write(out); print("EXPORTADO", name, len(acts), len(out))


if __name__ == "__main__":
    mode, name, path = sys.argv[sys.argv.index("--") + 1:][:3]; crear(name, path, PARTS[mode]) if mode in PARTS else (crear if mode == "crear" else exportar)(name, path)
