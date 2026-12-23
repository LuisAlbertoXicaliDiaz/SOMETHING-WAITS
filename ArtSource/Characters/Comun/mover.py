"""Paso aparte: las animaciones de cada personaje.

  Crear:    blender -b CH_Nombre.blend --python mover.py -- crear <Nombre> <AN_Nombre.blend>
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
}

# ---------------------------------------------------------------- andar y correr

# Ángulos por porcentaje del paso (0 = el talón toca el suelo): cadera, rodilla y tobillo (+ = flexión / punta arriba).
GAITS = {
    # nombre: velocidad (m/s), metros por ciclo, parte del ciclo con el pie en el suelo
    "Andar": dict(v=1.5, L=1.45, duty=.61, lift=1., foot=[(0, 20), (.07, 2), (.13, 0), (.38, 0), (.48, -14), (.61, -56), (.70, -50), (.82, -8), (.92, 16)],
        hip=[(0, 27), (.12, 21), (.30, 3), (.50, -11), (.62, -1), (.75, 22), (.86, 30), (.94, 29)], knee=[(0, 6), (.13, 17), (.28, 10), (.42, 6), (.52, 16), (.62, 42), (.72, 62), (.82, 46), (.92, 12)],
        bob=.025, peak=.31, lean=3.5, pelvis=(8, 5.2, 1.8), side=.028, chest=9, arm=(24, -3), elbow=(23, 14), inn=9, press=1., drop=.008, nod=2.0),
    "Ligero": dict(v=3.2, L=2.22, duty=.44, lift=1., foot=[(0, 12), (.06, 1), (.10, 0), (.23, 0), (.32, -18), (.44, -58), (.54, -72), (.70, -34), (.84, 2), (.94, 14)],
        hip=[(0, 32), (.12, 25), (.25, 5), (.42, -13), (.52, -4), (.68, 28), (.80, 41), (.91, 37)], knee=[(0, 14), (.12, 33), (.22, 30), (.38, 16), (.48, 32), (.62, 78), (.72, 74), (.86, 30), (.95, 11)],
        bob=.038, peak=.47, lean=8, pelvis=(10, 5.4, 2.6), side=.018, chest=14, arm=(35, -6), elbow=(72, 20), inn=21, press=.6, drop=.014, nod=2.8),
    "Correr": dict(v=5.2, L=3.25, duty=.33, lift=1., foot=[(0, 7), (.05, 0), (.08, 0), (.16, 0), (.24, -20), (.33, -60), (.45, -88), (.62, -58), (.80, -6), (.93, 10)],
        hip=[(0, 37), (.10, 28), (.20, 6), (.34, -18), (.44, -8), (.62, 38), (.75, 56), (.88, 48)], knee=[(0, 18), (.10, 38), (.18, 36), (.32, 18), (.42, 46), (.56, 104), (.66, 98), (.82, 44), (.94, 15)],
        bob=.050, peak=.415, lean=14, pelvis=(14, 6.4, 3.4), side=.012, chest=21, arm=(50, -8), elbow=(90, 24), inn=26, press=.5, drop=.020, nod=3.6),
    "Agachado": dict(v=1.8, L=1.18, duty=.60, lift=1., foot=[(0, 6), (.08, 0), (.14, 0), (.34, 0), (.46, -20), (.60, -46), (.70, -38), (.84, -4), (.94, 8)],
        hip=None, knee=None, bob=.010, peak=.31, lean=0, pelvis=(6, 2., 1.), side=.022, chest=5, arm=(9, 6), elbow=(58, 8), inn=22, press=.4),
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
        via = [(duty + T * .5, np.array([(a0[0] + a1[0]) / 2 + .03, rig.ankle + .115]))]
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
    g = dict(GAITS[name]); low = name == "Agachado"; duty = g["duty"]
    if not low: g["hipf"] = spline([a for a, _ in g["hip"]], [b for _, b in g["hip"]], 1.); g["kneef"] = spline([a for a, _ in g["knee"]], [b for _, b in g["knee"]], 1.)
    leg = sum(rig.leg_len); joint = rig.at["LeftUpperLeg"] - rig.at["Hips"]; lane = abs(rig.at["LeftFoot"].x)
    g["height"] = rig.ankle + leg * .95
    ankle, pitch = feet_of(rig, g, low); yaw_a, list_a, tilt_a = g["pelvis"]; list_a *= who.sway
    width = lane + (.035 if low else (-.030 if name == "Andar" else -.045 if name == "Ligero" else -.055)) + who.wide * .3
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
        o.hips = Vector((side, rig.at["Hips"].y - (.0 if not low else -.12), z + bob(p)))
        if low:
            o.q["Hips"] = turn(21 + tilt, yaw, lst); o.q["Spine"] = turn(36, -yaw * .2, -lst * .4); o.q["Chest"] = turn(43 + 1.2 * math.cos(4 * math.pi * (p - .12)), -g["chest"] / yaw_a * yaw, -lst * .7)
            o.q["Neck"] = turn(18, -yaw * .3, 0); o.q["Head"] = turn(3, 0, 0)
        else:
            nod = g.get("nod", 1.1) * math.cos(4 * math.pi * (p - .10))
            o.q["Hips"] = turn(lean * .55 + tilt, yaw, lst); o.q["Spine"] = turn(lean * .85, yaw * .15, -lst * .45); o.q["Chest"] = turn(lean * 1.1 + nod * .8, -g["chest"] / yaw_a * yaw, -lst * .75)
            o.q["Neck"] = turn(lean * .55 + nod * .5, -g["chest"] / yaw_a * yaw * .35, -lst * .3); o.q["Head"] = turn(lean * .1 - nod * .4, 0, who.tilt * .6)
        return o
    def feet(o, p):
        out = []
        for s, side, q in ((1, "Left", p), (-1, "Right", p + .5)):
            fwd, z = ankle(q % 1.); w = q % 1.; air = max(0., math.sin(math.pi * (w - duty) / (1 - duty))) if w > duty else 0.
            out.append((side, Vector((s * (width + .012 * air), rig.at["LeftFoot"].y - fwd, z)), pitch(w), s * (who.turn * .55 if not low else 14), Vector((s * (.45 if low else .10), -1, .15 if low else 0))))
        return out
    if low: base = .40 * rig.at["Hips"].z / .884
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
            o.swing_arm(side, flex + (18 if low else 0), who.out * (.85 if not low else 1.1), el + ea * lag + (who.bend - 17), g["inn"] * (.7 + .3 * lag), 6 - 9 * late, 8)
        return o
    return pose


LATERAL = dict(v=3.2, L=1.05, duty=.38, wide=.155)


def sidestep(rig, who):
    """Paso lateral hacia su derecha: el pie de delante abre, el otro cierra sin llegar a cruzarse. Peso bajo y tronco hacia donde va."""
    L, D, C = LATERAL["L"], LATERAL["duty"], LATERAL["wide"]; leg = sum(rig.leg_len); half = L * D / 2; start = {"Left": .10, "Right": .34}
    def foot(side, p):
        s = 1 if side == "Left" else -1; q = (p - start[side]) % 1.; mid = s * (abs(rig.at["LeftFoot"].x) * .55 + C)
        if q <= D: k = q / D; return mid - half + L * q, 0., (-24 * ease((k - .55) / .45) if side == "Left" else -10 * ease((k - .6) / .4)), True      # va hacia -X: el suelo corre hacia +X
        t = (q - D) / (1 - D); T = 1 - D; x = hermite(mid + half, L * .8, mid - half, L * .8, T, q - D); air = math.sin(math.pi * t); return x, .075 * air ** 1.3, (-24 if side == "Left" else -10) * (1 - ease(t / .6)) + 5 * air, False
    def body(p, z):
        o = Pose(rig); w = 2 * math.pi * p; o.hips = Vector((-.02 + .018 * math.cos(w - .6), rig.at["Hips"].y, z + .020 * math.cos(2 * math.pi * (p - .02))))
        o.q["Hips"] = turn(5, -14 + 3 * math.sin(w), -3 + 2.5 * math.cos(w)); o.q["Spine"] = turn(7, -9 + 1.5 * math.sin(w), -4); o.q["Chest"] = turn(8, -4 - 3 * math.sin(w), -4 - 1.5 * math.cos(w)); o.q["Neck"] = turn(4, -2, -1.5); o.q["Head"] = turn(0, 0, who.tilt * .5); return o
    base = 9.
    for i in range(120):
        o = body(i / 120, 0.)
        for side in ("Left", "Right"):
            x, up, toe, down = foot(side, i / 120)
            if down: r = o.pos(side + "UpperLeg"); base = min(base, rig.ankle + math.sqrt((leg * .975) ** 2 - (x - r.x) ** 2) - r.z)
    def pose(p):
        o = body(p, base); w = 2 * math.pi * p
        for s, side in ((1, "Left"), (-1, "Right")):
            x, up, toe, down = foot(side, p); q = R(X, -toe); off = -(q @ rig.ball) if toe < 0 else -rig.ball
            o.foot(side, Vector((x, rig.at["LeftFoot"].y + off.y + rig.ball.y, off.z + up)), toe, -8 + s * 6, Vector((s * .22 - .05, -1, 0)))
            o.swing_arm(side, 4 + 7 * math.sin(w + (0 if s > 0 else 2.4)), who.out + 7 + 5 * math.cos(w - .5), 48 + 7 * math.cos(w - .9), 14, 2, 8)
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


def crouched(rig, who, T=8.):
    def pose(t):
        b = math.sin(2 * math.pi * t / 4); s = math.sin(2 * math.pi * t / 8); o = Pose(rig); a = rig.at; k = a["Hips"].z / .884
        o.hips = Vector((.012 * s, a["Hips"].y + .13, .395 * k + .003 * b)); o.q["Hips"] = turn(18, 4, -1.5 * s); o.q["Spine"] = turn(32 - .5 * b, 2, 0); o.q["Chest"] = turn(38 - 1.4 * b, -2 + s, 1.0 * s); o.q["Neck"] = turn(18 - .5 * b, 0, 0); o.q["Head"] = turn(3 + b * .4, 2 * s, who.tilt * .6)
        # Un pie plano delante y el otro apoyado en la punta, como se agacha la gente.
        o.foot("Left", Vector((abs(a["LeftFoot"].x) + .045, a["LeftFoot"].y - .16, rig.ankle)), 0, 16, Vector((.42, -1, .2)))
        lift = 38; q = R(X, lift); off = -(q @ rig.ball); o.foot("Right", Vector((-abs(a["LeftFoot"].x) - .035, a["LeftFoot"].y + .20 + off.y + rig.ball.y, off.z)), -lift, -12, Vector((-.38, -1, 0)))
        for side in ("Left", "Right"): o.swing_arm(side, 32 + b, 13, 62 + b, 24, 6, 8)
        return o
    return pose


# ---------------------------------------------------------------- gestos (mano izquierda, cabeza y tronco)

ANCHORS = ("Head", "Chest", "Hips", "Torch")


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
        hand=[(.38, "Torch", V(-.075, -0.043, -.165), n(.8, .2, .55), n(-.15, .9, .2), n(-1, -.8, -.2)), (.58, "Torch", V(-.085, -0.048, -.225), n(.8, .2, .55), n(-.45, .8, .1), n(-1, -.8, -.3)), (1.08, "Hips", V(-.225, .015, .060), n(.40, -.85, .40), n(.8, .45, .25), n(-1, .1, -.6)), (1.22, "Hips", V(-.225, -.005, .060), n(.40, -.85, .40), n(.8, .45, .25), n(-1, .1, -.6)),
              (1.80, "Torch", V(-.085, -0.048, -.225), n(.8, .2, .55), n(-.15, .9, .2), n(-1, -.8, -.3)), (2.08, "Torch", V(-.075, -0.043, -.150), n(.8, .2, .55), n(-.15, .9, .2), n(-1, -.8, -.2)), (2.30, "Torch", V(-.075, -0.058, -.155), n(.8, .3, .5), n(-.45, .8, .1), n(-1, -.7, -.2)), (2.50, "Torch", V(-.075, -0.033, -.150), n(.8, .2, .55), n(-.15, .9, .2), n(-1, -.9, -.2))])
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
        if anchor == "Torch": p, _d = torch_at(rig, who); q = Quaternion()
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
        if ta == 0. or tb == T or far > .22: p += (Vector((.10, -.17, -.02)) if name != "Bateria" else Vector((.05, -.05, .02))) * min(1., far / .5) * math.sin(math.pi * k)   # rodea el cuerpo, no lo atraviesa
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


def revive(rig, who):
    def pose(p):
        """Compresiones: una rodilla en el suelo, brazos rectos y todo el tronco bajando."""
        o = Pose(rig); a = rig.at; k = ease(p / .36) if p < .36 else 1 - ease((p - .36) / .64); z = a["Hips"].z
        o.hips = Vector((-.02, a["Hips"].y - .02 - .045 * k, z - .44 * z / .90 - .022 * k)); o.q["Hips"] = turn(16 + 5 * k, 0, 0); o.q["Spine"] = turn(32 + 6 * k); o.q["Chest"] = turn(45 + 8 * k); o.q["Neck"] = turn(32 + 2 * k); o.q["Head"] = turn(40 - 5 * k)
        h = o.hips; o.reach("RightUpperLeg", Vector((h.x - .11, h.y + .40, .09)), Vector((-.1, -1, -.6))); o.q["RightFoot"] = R(X, 70); o.foot("Left", Vector((h.x + .13, h.y - .36, rig.ankle)), 0, 8, Vector((.15, -1, .3)))
        chest = Vector((0, -.58, .30 - .045 * k)); o.reach("LeftUpperArm", chest + Vector((.03, 0, .03)), Vector((1, .3, -.2))); o.reach("RightUpperArm", chest + Vector((-.03, 0, 0)), Vector((-1, .3, -.2)))
        o.hand("Left", Vector((-.5, -.8, -.25)), Vector((0, .2, -1))); o.hand("Right", Vector((.5, -.8, -.25)), Vector((0, .2, -1))); return o
    return pose


# ---------------------------------------------------------------- acciones

def clips(rig, who):
    """nombre -> (segundos, claves por segundo, bucle, metros por ciclo, apoyo, función de 0..1 o de segundos)"""
    out = {}
    T = 16.; f = idle(rig, who, T); out["Reposo"] = (T, 10, 1, 0, 1, f)
    for n, g in GAITS.items(): t = g["L"] / g["v"]; f = gait(rig, who, n); out[n] = (t, 30 / t, 1, g["L"], g["duty"], lambda s, f=f, t=t: f(s / t))
    t = LATERAL["L"] / LATERAL["v"]; f = sidestep(rig, who); out["Lateral"] = (t, 30 / t, 1, LATERAL["L"], LATERAL["duty"], lambda s, f=f, t=t: f(s / t))
    T = 8.; out["AgachadoQuieto"] = (T, 10, 1, 0, 1, crouched(rig, who, T))
    f = crawl(rig, who, False); out["Arrastrarse"] = (1.4, 24, 1, 1., 1, lambda s, f=f: f(s / 1.4))
    f2 = crawl(rig, who, True); out["Caido"] = (3., 12, 1, 0, 1, lambda s: f2(s / 3.))
    f3 = revive(rig, who); t3 = 1 / 1.85; out["Reanimar"] = (t3, 40, 1, 0, 1, lambda s: f3(s / t3))
    for n, g in gestures(rig, who).items(): out[n] = (g["T"], 24, 0, 0, 1, gesture(rig, who, n, g))
    return out


FPS = 60


def crear(name, path):
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); rig = Rig(arm); who = WHO[name]; sc = bpy.context.scene; sc.render.fps = FPS
    for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
    arm.animation_data_create(); info = {}
    for clip, (T, rate, loop, L, duty, f) in clips(rig, who).items():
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
    mode, name, path = sys.argv[sys.argv.index("--") + 1:][:3]; (crear if mode == "crear" else exportar)(name, path)
