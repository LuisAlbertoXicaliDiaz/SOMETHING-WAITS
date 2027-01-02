"""Paso aparte: las actuaciones de las cinemáticas (la inicial y el final de los dos mapas). Usa las piezas de mover.py.

  Crear:    blender -b CH_Nombre.blend --python cine.py -- crear <Nombre> <CINE_Nombre.blend>     (borra los retoques hechos a mano)
  Exportar: blender -b CINE_Nombre.blend --python cine.py -- exportar <Nombre> <Cine_Nombre.bytes>
  Fotos:    blender -b CINE_Nombre.blend --python cine.py -- fotos <Nombre> <carpeta> [movimiento…]

Como en mover.py: una acción por movimiento, con claves normales que se pueden retocar a mano. «Exportar» lee lo que haya en el archivo.
Los dos primeros valores extra son lo cerrada que va cada mano (0 abierta, 1 puño): «w», la izquierda; «a_Head», la derecha.
La derecha lleva la linterna y la izquierda, la radio.
Ejes de las claves, los del juego: derecha, arriba, delante; las manos en espejo usan «hacia fuera» en lugar de derecha.
"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mover
from mover import *
from mover import V as G

S = dict(Left=1, Right=-1)
n = lambda *a: G(*a).normalized()
DOWN = (.8, -1, -.35)
wave = lambda t, T, k=1, ph=0.: math.sin(2 * math.pi * (k * t / T + ph))


def mix(keys, t):
    """Entre claves, arranque y frenada humanos."""
    if t <= keys[0][0]: return keys[0][1:]
    for a, b in zip(keys, keys[1:]):
        if t <= b[0]:
            k = ease((t - a[0]) / (b[0] - a[0])); return tuple(x.lerp(y, k) if isinstance(x, Vector) else x + (y - x) * k for x, y in zip(a[1:], b[1:]))
    return keys[-1][1:]


def fist(o, left=None, right=None):
    if left is not None: o.ex["w"] = left
    if right is not None: o.ex["a_Head"] = right


def arm(o, side, at, fingers, palm, pole, closed=.25, anchor="Chest", loose=.5):
    """La mano en un sitio medido desde un hueso. x de at, fingers, palm y pole: hacia fuera."""
    s = -1 if side == "Left" else 1; v = lambda a: G(a[0] * s, a[1], a[2]); p, q = o.pos(anchor), o.q[anchor]
    o.reach(side + "UpperArm", p + q @ v(at), q.slerp(Quaternion(), loose) @ v(pole)); o.hand(side, (q @ v(fingers)).normalized(), (q @ v(palm)).normalized())
    fist(o, **{side.lower(): closed})


def lean(o, pitch, yaw=0., roll=0., head=(0., 0., 0.)):
    """Inclina el tronco repartido por la espalda; la cabeza, aparte."""
    for b, w in (("Hips", .28), ("Spine", .62), ("Chest", 1.)): o.q[b] = turn(pitch * w, yaw * w, roll * w) @ o.q[b]
    o.q["Neck"] = turn(pitch * .6 + head[0] * .45, yaw * .8 + head[1] * .45, roll * .5 + head[2] * .4) @ o.q["Neck"]
    o.q["Head"] = turn(pitch * .2 + head[0], yaw * .7 + head[1], roll * .3 + head[2]) @ o.q["Head"]


def feet(o, who, left=(0., 0.), right=(0., 0.), up=(0., 0.), toe=(0., 0.), turned=(0., 0.), knees=.18):
    """Los pies en el suelo: (hacia fuera, delante) desde su sitio de siempre."""
    r = o.r
    for i, (side, off) in enumerate((("Left", left), ("Right", right))):
        s = S[side]; at = Vector((s * (abs(r.at["LeftFoot"].x) - .012 + who.wide + off[0]), r.at["LeftFoot"].y + s * who.lead - .02 - off[1], r.ankle + up[i]))
        o.foot(side, at, toe[i], s * (who.turn + s * 3) + turned[i], Vector((s * knees, -1, .05)))


TORCH = dict(at=(.05, -.235, .33), fingers=(-.18, .16, 1), palm=(-1, .35, .05), pole=(.7, -1, -.45), closed=.95)
def torch(o, b=0., sway=0., high=0.):
    """La linterna por delante, a la altura de las costillas: codo doblado y pegado al cuerpo."""
    k = dict(TORCH); k["at"] = (k["at"][0] + sway, k["at"][1] + .004 * b + high, k["at"][2]); arm(o, "Right", **k)


# ---------------------------------------------------------------- andar

def steps(rig, who, L, left, right, body, width=.0):
    """Marcha a medida: cada pie con su apoyo (parte del ciclo), su desfase, lo que levanta y lo que gira la punta. Ninguno patina."""
    lane = abs(rig.at["LeftFoot"].x) - .02 + who.wide * .4 + width; leg = sum(rig.leg_len)
    def ankle(p, duty, lift, drag):
        p %= 1.; reach = L * duty * .5
        if p < duty:
            u = p / duty; pitch = 16 * (1 - ease(u * 6)) * (1 - drag) - 34 * ease((u - .66) / .34) * (1 - .45 * drag); c = rig.heel if pitch > 0 else rig.ball; off = -(R(X, -pitch) @ c)
            return reach - L * p - (off.y + c.y), off.z, pitch
        u = (p - duty) / (1 - duty); k = ease(u); a = -34 * (1 - .45 * drag); off = -(R(X, -a) @ rig.ball); z0 = off.z; x0 = -reach - (off.y + rig.ball.y); off1 = -(R(X, -16 * (1 - drag)) @ rig.heel); x1 = reach - (off1.y + rig.heel.y)
        pitch = a + (16 * (1 - drag) - a) * ease(u * 1.25); return x0 + (x1 - x0) * k, z0 + (off1.z - z0) * k + lift * math.sin(math.pi * u) ** 1.3, pitch
    def put(o, p):
        worst = 0.
        for side, (ph, duty, lift, drag) in (("Left", left), ("Right", right)):
            s = S[side]; fwd, z, pitch = ankle(p + ph, duty, lift, drag); worst = max(worst, o.foot(side, Vector((s * lane, rig.at["LeftFoot"].y - fwd, z)), pitch, s * who.turn * .6, Vector((s * .11, -1, 0))))
        return worst
    low = 9.
    for i in range(160):
        p = i / 160; o = body(p, 0.)
        for side, (ph, duty, lift, drag) in (("Left", left), ("Right", right)):
            if (p + ph) % 1. > duty: continue
            fwd, z, _ = ankle(p + ph, duty, lift, drag); r = o.pos(side + "UpperLeg"); flat = math.hypot(S[side] * lane - r.x, rig.at["LeftFoot"].y - fwd - r.y); low = min(low, z + math.sqrt(max(1e-4, (leg * .985) ** 2 - flat * flat)) - r.z)
    def pose(p): o = body(p, low); o.ex["stretch"] = put(o, p); return o
    return pose


def limping(rig, who):
    """Malherido: la pierna derecha apoya poco y se arrastra, el cuerpo cae hacia quien lo sostiene (a su derecha) y la izquierda aprieta las costillas."""
    def body(p, z):
        o = Pose(rig); bad = math.exp(-(((p - .78 + .5) % 1. - .5) / .16) ** 2); c = math.cos(2 * math.pi * p); o.hips = Vector((-.030 + .022 * math.cos(2 * math.pi * (p - .28)), rig.at["Hips"].y, z - .012 - .030 * bad)); roll = -6 - 6 * bad
        o.q["Hips"] = turn(7, 5 * c, roll * .35); o.q["Spine"] = turn(14 + 4 * bad, 2 * c, roll * .8); o.q["Chest"] = turn(20 + 7 * bad, -5 * c, roll); o.q["Neck"] = turn(24 + 8 * bad, -2, roll * .6); o.q["Head"] = turn(25 + 11 * bad, -4 + 3 * c, roll * .4 - 5)
        arm(o, "Right", (.335, .085, .03), (.55, -.60, .60), (.25, -1, -.10), (.45, -.55, -.9), .30); arm(o, "Left", (-.045, -.245, .165), (-.9, -.15, .30), (-.1, .1, -1), (1, -.75, -.20), .18); return o
    return steps(rig, who, .92, (0., .70, .075, 0.), (.55, .52, .030, 1.), body)


def helping(rig, who):
    """Quien lo lleva: pasos cortos a su compás, el brazo izquierdo por la cintura del otro y la mano derecha sujetando la muñeca que le cuelga del hombro."""
    def body(p, z):
        o = Pose(rig); bad = math.exp(-(((p - .78 + .5) % 1. - .5) / .18) ** 2); c = math.cos(2 * math.pi * p); o.hips = Vector((.018 * math.cos(2 * math.pi * (p - .30)), rig.at["Hips"].y, z - .010 - .008 * math.cos(4 * math.pi * p)))
        roll = -3 + 4 * bad; o.q["Hips"] = turn(5, 5 * c, roll * .3); o.q["Spine"] = turn(11, c, roll * .7); o.q["Chest"] = turn(14 + 2 * bad, -3 * c, roll); o.q["Neck"] = turn(7, 5, roll * .4); o.q["Head"] = turn(2, 9 + 8 * bad, 0.)
        arm(o, "Left", (.33, -.285, -.035), (.75, -.15, .55), (-.10, .1, 1), (.5, -.9, -.5), .35); arm(o, "Right", (.045, .065, .185), (-.15, .9, -.40), (-.35, -.15, -1), (1, -1, .10), .65); return o
    return steps(rig, who, .92, (.02, .62, .085, 0.), (.52, .62, .085, 0.), body)


def spent(rig, who):
    """Ya no puede más: pasos pesados, hombros caídos, brazos que solo cuelgan y la cabeza que se vence y vuelve."""
    def body(p, z):
        o = Pose(rig); c, d = math.cos(2 * math.pi * p), math.cos(4 * math.pi * (p - .10)); o.hips = Vector((.030 * math.cos(2 * math.pi * (p - .30)), rig.at["Hips"].y, z - .012 - .014 * d)); roll = 3.2 * math.sin(2 * math.pi * p)
        o.q["Hips"] = turn(6, -6 * c, roll); o.q["Spine"] = turn(13 + d, -2 * c, -roll * .5); o.q["Chest"] = turn(20 + 1.8 * d, 6 * c, -roll); o.q["Neck"] = turn(22 + 2 * d, 2 * c, 0.); o.q["Head"] = turn(20 + 3.5 * d, 2 * c, who.tilt + 2.)
        for s, side, q in ((1, "Left", p), (-1, "Right", p + .5)):
            w = -math.cos(2 * math.pi * (q - .10)); o.swing_arm(side, 9 + 10 * w, who.out * .7, 15 + 6 * -math.cos(2 * math.pi * (q - .20)), 20, 2 + 5 * w, 10); fist(o, **{side.lower(): .15})
        return o
    return steps(rig, who, 1.08, (0., .64, .06, .35), (.5, .64, .06, .35), body)


def torchwalk(rig, who):
    """Avanza con cuidado detrás de su linterna."""
    base = gait(rig, who, "Andar")
    def pose(p):
        o = base(p); b = math.cos(4 * math.pi * (p - .1)); lean(o, 4., 0., 0., (-1., 0., 0.)); torch(o, b); w = -math.cos(2 * math.pi * (p - .05)); o.swing_arm("Left", 8 + 13 * w, who.out + 2, 30 + 8 * w, 16, 4, 8); fist(o, left=.2); return o
    return pose


# ---------------------------------------------------------------- parado

def panting(rig, who, T=3.):
    def pose(t):
        """Doblado, las manos en los muslos: coge aire a bocanadas y levanta la cabeza para mirar atrás un momento."""
        b = wave(t, T, 2); look = ease((t - 1.5) / .4) - ease((t - 2.45) / .4); o = stand(rig, who, t, .15, b * .5); o.hips += G(0, -.085 + .008 * b, -.085); lean(o, 40 - 4.5 * b, 0, 0, (-4 - 17 * look, 26 * look, 0)); feet(o, who, (.05, -.02), (.05, .05), knees=.30)
        for side in ("Left", "Right"):
            s = S[side]; a, k = o.pos(side + "UpperLeg"), o.pos(side + "LowerLeg"); at = a.lerp(k, .74) + G(-s * .015, .065, .065); o.reach(side + "UpperArm", at, G(-s * 1., .1, -.45)); o.hand(side, n(s * .30, -.9, .45), n(s * .05, -.35, -1)); fist(o, **{side.lower(): .25})
        return o
    return pose


def alert(rig, who, T=6.):
    def pose(t):
        """Con la linterna por delante, barre lo oscuro: primero los ojos, luego la cabeza y detrás el haz."""
        b = wave(t, T, 2); yaw = 20 * wave(t, T) + 6 * wave(t, T, 2, .1); late = 20 * wave(t - .35, T) + 6 * wave(t - .35, T, 2, .1); o = stand(rig, who, t, .35 * wave(t, T, 1, .1), b); o.hips += G(0, -.035, .01); lean(o, 8 - b, late * .42, 0, (-3, yaw * .55, 0)); feet(o, who, (.03, .10), (.04, -.12), knees=.24)
        torch(o, b); arm(o, "Left", (.085, -.255, .215), (-.35, .25, 1), (-.6, -.6, .1), DOWN, .30); return o
    return pose


def cowering(rig, who, T=1.2):
    def pose(t):
        """Encogido, con los brazos por encima de la cabeza. El juego lo mezcla con cada golpe."""
        j = math.sin(t * 2 * math.pi * 10 / T) * .7; o = stand(rig, who, t, 0., 0.); o.hips += G(0, -.16, -.05); lean(o, 26 + j, -12, 4, (20 + j, -14, 5)); feet(o, who, (.05, .08), (.05, -.10), knees=.25)
        arm(o, "Left", (.02, .235, .185), (-.75, .55, -.10), (-.1, -.35, -1), (1, .0, .35), .35); arm(o, "Right", (.05, .190, .245), (-.70, .60, -.05), (-.1, -.25, -1), (1, -.25, .35), .35); return o
    return pose


def frozen(rig, who, T=4.):
    def pose(t):
        """Helado: el peso atrás, los hombros subidos, las manos a medio levantar. Solo tiemblan los dedos y el pecho."""
        b, j = wave(t, T, 3), .35 * math.sin(t * 2 * math.pi * 34 / T); o = stand(rig, who, t, -.2, b); o.hips += G(0, -.050, -.045); lean(o, -4 - 1.6 * b + j * .3, -5, 0, (7 + j, 5, 2)); feet(o, who, (.02, .13), (.05, -.16), turned=(0, -14), knees=.20)
        arm(o, "Left", (.075, -.155 + .003 * j, .255), (-.20, .75, .65), (-.35, -.35, 1), (.9, -1, -.25), .10); arm(o, "Right", (.115, -.235 + .003 * j, .215), (-.10, .55, .85), (-.45, -.45, .9), (.9, -1, -.30), .15); return o
    return pose


def scare(rig, who, T=1.3):
    """El susto: se echa atrás de golpe, un pie busca dónde apoyar y se queda clavado (acaba donde empieza «Paralizado»)."""
    A, B = idle(rig, who)(0.), frozen(rig, who)(0.); K = spline([0, .10, .24, .45, .70, 1.], [0, .30, 1.12, 1.10, .98, 1.]); hop = spline([0, .12, .26, .50, 1.], [0, .018, -.045, -.02, 0.])
    def pose(t):
        u = min(1., t / T); k = K(u); o = blend(rig, A, B, min(1., k)); over = max(0., k - 1.) * 60 + 9 * math.sin(math.pi * min(1., u * 2.1)) * (u < .48); lean(o, -over, 0, 0, (-over * .4, 0, 0)); o.hips += G(0, hop(u), -.03 * over / 9)
        for side, t0, t1 in (("Right", .06, .30), ("Left", .22, .44)):
            e = ease((u - t0) / (t1 - t0)); a, b = A.pos(side + "Foot"), B.pos(side + "Foot"); p = a.lerp(b, e); p.z += .05 * math.sin(math.pi * e); o.reach(side + "UpperLeg", p, Vector((S[side] * .2, -1, .05))); o.q[side + "Foot"] = A.q[side + "Foot"].slerp(B.q[side + "Foot"], e)
        up = math.sin(math.pi * min(1., u * 1.7)) if u < .59 else 0.
        for side in S: o.q[side + "UpperArm"] = R(X, -16 * up) @ R(Y, -S[side] * 12 * up) @ o.q[side + "UpperArm"]; o.q[side + "LowerArm"] = R(X, -24 * up) @ o.q[side + "LowerArm"]; o.q[side + "Hand"] = R(X, -24 * up) @ o.q[side + "Hand"]
        fist(o, .12 * u + .2 * (1 - u), .15); return o
    return pose


def turning(rig, who, T=1.9):
    """Se vuelve despacio hacia atrás: primero la cabeza, luego el pecho, y los pies la siguen en cuatro pasos cortos. Acaba en «Paralizado», de espaldas a como empezó."""
    A, B = idle(rig, who)(0.), frozen(rig, who)(0.); spin = lambda u, t0, t1: 180 * ease((u - t0) / (t1 - t0)); walk = {"Left": [(0, 0), (.16, 0), (.36, 85), (.58, 85), (.78, 180)], "Right": [(0, 0), (.36, 0), (.58, 125), (.78, 125), (.96, 180)]}
    def pose(t):
        u = min(1., t / T); k = ease((u - .15) / .85); base = blend(rig, A, B, k); o = blend(rig, A, B, k); yaw = {"Hips": spin(u, .14, .92), "Spine": spin(u, .11, .89), "Chest": spin(u, .08, .86), "Neck": spin(u, .05, .80), "Head": spin(u, .00, .76)}
        c = Vector((0, rig.at["LeftFoot"].y, 0)); go = lambda v, a: c + R(Z, a) @ (v - c); o.hips = go(base.hips, yaw["Hips"]); o.hips.z -= .022 * math.sin(math.pi * u)
        for b, a in yaw.items(): o.q[b] = R(Z, a) @ base.q[b]
        for side in S:
            for b in ("UpperArm", "LowerArm", "Hand"): o.q[side + b] = R(Z, yaw["Chest"]) @ base.q[side + b]
            line = walk[side]; a = line[-1][1]; air = 0.
            for (ta, x), (tb, y) in zip(line, line[1:]):
                if u <= tb: e = ease((u - ta) / (tb - ta)); a = x + (y - x) * e; air = math.sin(math.pi * e) if x != y else 0.; break
            p = go(base.pos(side + "Foot") if False else A.pos(side + "Foot").lerp(B.pos(side + "Foot"), k), a); p.z += .045 * air; o.reach(side + "UpperLeg", p, R(Z, (a + yaw["Hips"]) * .5) @ Vector((S[side] * .2, -1, .05))); o.q[side + "Foot"] = R(Z, a) @ A.q[side + "Foot"].slerp(B.q[side + "Foot"], k)
        fist(o, .15, .15); return o
    return pose


def lookup(rig, who, T=5.):
    def pose(t):
        """En la cabina: la mirada en lo alto, una mano contra el pecho y la otra buscando la barandilla."""
        b = wave(t, T, 2); d = wave(t, T); o = stand(rig, who, t, .5 + .2 * d, b); lean(o, -5 - 1.5 * b, 5 * d, 1.5, (-22 + 2 * d, 7 * d, 3)); arm(o, "Left", (-.055, -.105 + .006 * b, .205), (-.95, .30, .15), (-.1, .0, -1), (1, -.95, .10), .25); hang(o, who, "Right", .5, b); fist(o, right=.35); return o
    return pose


def hugging(rig, who, T=3.2):
    def pose(t):
        """Empapado y temblando: se abraza a sí mismo, se encoge y mira de reojo."""
        b, j = wave(t, T, 2), .8 * math.sin(t * 2 * math.pi * 30 / T) * (.6 + .4 * wave(t, T)); o = stand(rig, who, t, .4, b); o.hips += G(0, -.02, 0); lean(o, 15 + j * .4, 4 * wave(t, T), 0, (9 + j * .5, 12 * wave(t, T, 1, .2), 3))
        arm(o, "Left", (-.085, -.170, .165), (-.80, .30, -.55), (-.30, -.1, -1), (1, -1, .30), .35); arm(o, "Right", (-.080, -.105, .205), (-.78, .28, -.60), (-.30, -.1, -1), (1, -.95, .30), .35); return o
    return pose


def pointing(rig, who, T=3.):
    def pose(t):
        """Señala algo que está delante y más arriba que los ojos; el brazo no está firme."""
        b, j = wave(t, T, 2), .5 * math.sin(t * 2 * math.pi * 25 / T); o = stand(rig, who, t, .6, b); lean(o, -2 - b, 9, 0, (-15, -4, 0)); o.q["Chest"] = turn(0, 8, 0) @ o.q["Chest"]
        arm(o, "Right", (.175, .175 + .004 * j, .455), (-.05, .32, 1), (-.75, -.6, .1), (.8, -1, -.1), .62); arm(o, "Left", (.02, -.20, .215), (-.75, .35, .5), (-.3, -.2, -1), DOWN, .30); return o
    return pose


def pushing(rig, who, T=.62):
    def pose(t):
        """Aporrea el botón con la palma, mirando a la puerta."""
        h = ease(math.sin(math.pi * t / T) ** 2); o = stand(rig, who, t, -.5, 0.); o.hips += G(.02, -.03, .02); lean(o, 9 + 4 * (1 - h), -14, -3, (-4, 22, 0)); feet(o, who, (.02, -.08), (.03, .12)); arm(o, "Right", (.20, -.02 + .07 * h, .47 - .17 * h), (-.05, 1, .25 - .2 * h), (-.1, -.1, 1), (.9, -1, -.1), .08); arm(o, "Left", (.09, -.20, .24), (-.3, .5, .8), (-.6, -.5, .3), DOWN, .45); return o
    return pose


# ---------------------------------------------------------------- la radio

def talking(rig, who, T=4.8):
    def pose(t):
        """La radio pegada a la boca: habla bajo, niega un poco, mira alrededor entre frase y frase."""
        b, d = wave(t, T, 2), wave(t, T); nod = 3.5 * math.sin(t * 2 * math.pi * 9 / T) * (.5 + .5 * math.sin(t * 2 * math.pi * 2 / T + .6)); o = stand(rig, who, t, .6, b); lean(o, 8 - b, 4 * d, 0, (7 + nod, 9 + 7 * wave(t, T, 1, .15), 6)); arm(o, "Right", (.02, -.265, .145), (-.95, .10, .30), (-.1, .2, -1), (1, -.9, -.1), .30)
        arm(o, "Left", (-.062, -.105, .150), (-.34, .92, .06), (-.30, .10, -.95), (.85, -1, .15), .72, anchor="Head", loose=.8); return o
    return pose


def listening(rig, who, T=4.8):
    def pose(t):
        """La radio separada de la oreja: escucha quieto, con los ojos en ninguna parte."""
        b, d = wave(t, T, 2), wave(t, T); o = stand(rig, who, t, .7, b); lean(o, 4 - b, 3 * d, 1, (9 + 1.5 * d, 15 + 3 * d, 9)); arm(o, "Left", (.055, -.085, .265), (-.42, .88, .15), (-.55, -.10, -.80), (.85, -1, -.05), .72); hang(o, who, "Right", .7, b); fist(o, right=.35); return o
    return pose


# ---------------------------------------------------------------- de rodillas

def kneeling(rig, who, T=4.):
    K = rig.at["Hips"].z / .884
    def pose(t):
        """Sentado sobre los talones, vencido: las manos en los muslos, los hombros subiendo y bajando."""
        b = wave(t, T, 2); o = Pose(rig); y = rig.at["Hips"].y; o.hips = Vector((0, y + .10, .335 * K + .004 * b)); o.q["Hips"] = turn(6); o.q["Spine"] = turn(15 - 1.5 * b, 0, 1); o.q["Chest"] = turn(23 - 4 * b, 0, 2); o.q["Neck"] = turn(30 - 2 * b, 2, 2); o.q["Head"] = turn(34 - 2 * b, 3, 3)
        for side in S:
            s = S[side]; h = o.pos(side + "UpperLeg"); knee = Vector((s * .155, 0, .065 * K)); a, c = rig.leg_len; d = math.sqrt(max(.01, a * a - (h.z - knee.z) ** 2 - (h.x - knee.x) ** 2)); knee.y = h.y - d; foot = knee + Vector((-s * .03, math.sqrt(max(.01, c * c - .0016)), .030)); o.reach(side + "UpperLeg", foot, Vector((s * .15, -1, -.25))); o.q[side + "Foot"] = R(Z, s * 6) @ R(X, 62)
            at = h.lerp(knee, .66) + G(-s * .01, .085, .0); o.reach(side + "UpperArm", at, G(-s * 1., -.1, -.6)); o.hand(side, n(s * .35, -.25, 1), n(0, -1, -.2)); fist(o, **{side.lower(): .15})
        return o
    return pose


def dropping(rig, who, T=1.9):
    """Le fallan las piernas: se hunde, toca primero la rodilla derecha, luego la izquierda, y el tronco cae detrás y se asienta. Acaba en «DeRodillas»."""
    A, B = spent(rig, who)(.30), kneeling(rig, who)(0.); H = spline([0, .14, .34, .46, .60, .80, 1.], [0, .07, .52, .80, .90, 1.02, 1.]); tip = spline([0, .2, .42, .58, .74, 1.], [0, 3, 13, 20, 6, 0]); nod = spline([0, .3, .5, .66, .85, 1.], [0, -8, 4, 16, 2, 0])
    def pose(t):
        u = min(1., t / T); k = H(u); o = blend(rig, A, B, min(1., k)); o.hips = A.hips.lerp(B.hips, k); o.hips.y -= .05 * math.sin(math.pi * u); lean(o, tip(u), 0, -5 * math.sin(math.pi * min(1., u * 1.5)), (nod(u), 0, 0))
        for side, t0, t1 in (("Right", .06, .46), ("Left", .22, .62)):
            e = ease((u - t0) / (t1 - t0)); a, b = A.pos(side + "Foot"), B.pos(side + "Foot"); p = a.lerp(b, e); p.z = max(p.z, rig.ankle * .8) + .02 * math.sin(math.pi * e); o.reach(side + "UpperLeg", p, Vector((S[side] * .15, -1, -.25 * e))); o.q[side + "Foot"] = A.q[side + "Foot"].slerp(B.q[side + "Foot"], e)
        fist(o, .15, .15); return o
    return pose


# ---------------------------------------------------------------- acciones

def clips(rig, who):
    """Como mover.clips: nombre -> (segundos, claves por segundo, bucle, metros por ciclo, apoyo, función de los segundos)."""
    out = {}; loop = lambda name, T, f, rate=12: out.__setitem__(name, (T, rate, 1, 0, 1, f)); once = lambda name, T, f: out.__setitem__(name, (T, 30, 0, 0, 1, f))
    for name, T, L, f in (("Cojear", 1.24, .92, limping(rig, who)), ("Sostener", 1.24, .92, helping(rig, who)), ("Agotado", 1.20, 1.08, spent(rig, who)), ("AndarLinterna", GAITS["Andar"]["L"] / 1.5, GAITS["Andar"]["L"], torchwalk(rig, who))): out[name] = (T, 30, 1, L, .62, lambda t, f=f, T=T: f(t / T))
    loop("Jadear", 3., panting(rig, who)); loop("Alerta", 6., alert(rig, who)); loop("Encogido", 1.2, cowering(rig, who), 30); loop("Paralizado", 4., frozen(rig, who), 24); loop("MirarArriba", 5., lookup(rig, who)); loop("Abrazo", 3.2, hugging(rig, who), 30)
    loop("Senalar", 3., pointing(rig, who), 24); loop("Pulsar", .62, pushing(rig, who), 40); loop("RadioHabla", 4.8, talking(rig, who), 20); loop("RadioEscucha", 4.8, listening(rig, who)); loop("DeRodillas", 4., kneeling(rig, who))
    once("Susto", 1.3, scare(rig, who)); once("Volverse", 1.9, turning(rig, who)); once("CaerRodillas", 1.9, dropping(rig, who)); return out


def fotos(name, folder, only):
    """Cada movimiento en seis momentos, de frente a tres cuartos, en una tira. Para mirarlo antes de llevarlo al juego."""
    rigo = next(o for o in bpy.data.objects if o.type == "ARMATURE"); sc = bpy.context.scene; os.makedirs(folder, exist_ok=True)
    sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading; sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sh.show_cavity = True; sh.show_shadows = True; sc.render.resolution_x, sc.render.resolution_y = 300, 400; sc.render.film_transparent = False
    cam = bpy.data.objects.new("ojo", bpy.data.cameras.new("ojo")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
    bpy.ops.mesh.primitive_plane_add(size=6)
    for act in [a for a in bpy.data.actions if "segundos" in a and (not only or a.name in only)]:
        rigo.animation_data.action = act
        if not rigo.animation_data.action_slot and act.slots: rigo.animation_data.action_slot = act.slots[0]
        for i in range(6):
            sc.frame_set(round(act["segundos"] * FPS * i / (6 if act["bucle"] else 5)))
            for v, at in enumerate(((-1.5, -2.9, 1.45), (3.1, -.5, 1.25))):
                cam.location = at; cam.rotation_euler = (Vector((0, -.05, .90)) - cam.location).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = f"{folder}/{name}_{act.name}_{v}_{i}.png"; bpy.ops.render.render(write_still=True)
    print("FOTOS", name)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]; mover.clips = clips
    if a[0] == "crear":
        idle_first = mover.idle; mover.clips = lambda rig, who: {"Reposo": (16., 10, 1, 0, 1, idle_first(rig, who, 16.)), **clips(rig, who)}; mover.crear(a[1], a[2])
    elif a[0] == "exportar": mover.exportar(a[1], a[2])
    else: fotos(a[1], a[2], a[3:])
