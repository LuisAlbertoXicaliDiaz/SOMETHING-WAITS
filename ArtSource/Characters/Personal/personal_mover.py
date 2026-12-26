"""Movimientos del personal de las cintas, con las curvas de marcha de Comun/mover.py y actuaciones propias a dos manos.

  blender -b PE_<Quien>.blend --python personal_mover.py -- <carpeta Comun> <Quien> <Movimientos_PE_Quien.bytes>

Mismo formato que los demás (SWMV, lo lee MotionSet). Los dos primeros valores extra son lo cerrada que va cada mano: izquierda y derecha.
"""
import sys; HERE, WHO, OUT = sys.argv[sys.argv.index("--") + 1:][:3]; sys.path.insert(0, HERE)
from mover import *
from mover import V as G          # de los ejes del juego (derecha, arriba, delante) a los de Blender
WHO = sys.argv[sys.argv.index("--") + 2]          # mover trae otro WHO

LOOKS = {
    "Direccion": Who(.010, 9, .03, .4, 3, 1, .80, 9, 19, .8, (.2, -.42, .35)), "Doctora": Who(.000, 7, .06, 1.0, 1, -2, .95, 7, 18, 1.3, (.2, -.42, .35)),
    "Becaria": Who(.000, 5, .04, .9, 2, 3, 1.05, 6, 22, 1.2, (.2, -.42, .35)), "Quimico": Who(.020, 9, .05, .6, 3, -1, 1.0, 9, 17, 1.0, (.2, -.42, .35)),
    "Ayudante": Who(.010, 8, .05, .7, 4, 2, 1.1, 8, 20, 1.0, (.2, -.42, .35)), "Guardia": Who(.050, 13, .05, .5, 1, 0, 1.0, 14, 16, .8, (.2, -.42, .35)),
    "Operario": Who(.045, 14, .04, .5, 5, -2, .9, 13, 20, 1.2, (.2, -.42, .35)), "Recepcion": Who(-.004, 6, .07, 1.1, 0, -2, .9, 6, 18, 1.45, (.2, -.42, .35)),
    "Mozo": Who(.030, 11, .05, .6, 2, 0, 1.0, 12, 19, 1.0, (.2, -.42, .35)), "Veterinario": Who(.015, 10, .04, .5, 4, 1, .9, 9, 18, .9, (.2, -.42, .35)), "Enfermera": Who(-.002, 6, .06, 1.1, 0, -1, 1.0, 6, 18, 1.35, (.2, -.42, .35)),
}
n = lambda *a: G(*a).normalized()
S = dict(Left=1, Right=-1)


def mix(keys, t, loop):
    """Entre claves, arranque y frenada humanos."""
    if t <= keys[0][0]: return keys[0][1:]
    for a, b in zip(keys, keys[1:]):
        if t <= b[0]:
            k = ease((t - a[0]) / (b[0] - a[0])); return tuple(x.lerp(y, k) if isinstance(x, Vector) else x + (y - x) * k for x, y in zip(a[1:], b[1:]))
    return keys[-1][1:]


def hands(o, side, key):
    """key: ancla fija, sitio de la muñeca, dedos, palma, codo y puño."""
    anchor, (at, fingers, palm, pole, fist) = key; p = o.pos(anchor); q = o.q[anchor]
    o.reach(side + "UpperArm", p + q @ at, q.slerp(Quaternion(), .5) @ pole); o.hand(side, q @ fingers, q @ palm); o.ex[side] = fist


def acted(rig, who, T, head=None, trunk=None, left=None, right=None, hips=None, feet=None, tremble=0., breath=1., shift=.5, loop=True, legs=None):
    zero = [(0, 0., 0., 0.)]; head, trunk, hips, feet = head or zero, trunk or zero, hips or zero, feet or [(0, 0., 0., 0., 0.)]
    def pose(t):
        b = math.sin(2 * math.pi * t / 3.2) * breath; j = tremble * (math.sin(t * 61) + .6 * math.sin(t * 97 + 1)); o = stand(rig, who, t, shift, b); h, k, v, f = mix(head, t, loop), mix(trunk, t, loop), mix(hips, t, loop), mix(feet, t, loop)
        o.hips += G(v[0], v[1], v[2]); o.q["Hips"] = turn(k[0] * .30, k[1] * .30, k[2] * .3) @ o.q["Hips"]; o.q["Spine"] = turn(k[0] * .6, k[1] * .6, k[2] * .6) @ o.q["Spine"]; o.q["Chest"] = turn(k[0] + j * .4, k[1], k[2]) @ o.q["Chest"]
        o.q["Neck"] = turn(k[0] * .6 + h[0] * .45, k[1] * .8 + h[1] * .45, h[2] * .4) @ o.q["Neck"]; o.q["Head"] = turn(k[0] * .3 + h[0] + j, k[1] * .7 + h[1], h[2] + j * .6) @ o.q["Head"]
        for i, side in enumerate(("Left", "Right")):
            s = S[side]
            if legs: legs(o, side, t)
            else: o.foot(side, Vector((s * (abs(rig.at["LeftFoot"].x) - .012 + who.wide), rig.at["LeftFoot"].y + s * who.lead - .02, rig.ankle)) + G(f[i * 2] * (-1 if s > 0 else 1), 0, f[i * 2 + 1]), 0, s * (who.turn + s * 3), Vector((s * .22, -1, .05)))
            keys = left if side == "Left" else right
            if keys: hands(o, side, (keys[0], mix(keys[1], t, loop)))
            else: hang(o, who, side, shift, b); o.ex[side] = .15
        return o
    return pose


def both(keys):
    """Lo mismo con las dos manos, en espejo (x va hacia fuera)."""
    f = lambda s: [(t, G(at[0] * s, *at[1:]), n(fi[0] * s, *fi[1:]), n(pa[0] * s, *pa[1:]), n(po[0] * s, *po[1:]), c) for t, at, fi, pa, po, c in keys]
    return ("Chest", f(-1)), ("Chest", f(1))


def one(side, keys, anchor="Chest"): s = -1 if side == "Left" else 1; return (anchor, [(t, G(at[0] * s, *at[1:]), n(fi[0] * s, *fi[1:]), n(pa[0] * s, *pa[1:]), n(po[0] * s, *po[1:]), c) for t, at, fi, pa, po, c in keys])


DOWN = (.8, -1, -.35)


def actions(rig, who):
    A = {}; front = (-.35, .15, 1); inn = (-1, -.1, .1)
    # ---- la bienvenida: gente que trabaja y habla
    A["Hablar"] = (6.4, 1, 0, acted(rig, who, 6.4,
        head=[(0, 2, 4, 0), (.9, -3, -6, 3), (2.0, 3, 5, -3), (3.0, 7, 0, 0), (4.1, -4, -9, 2), (5.3, 2, 6, -2), (6.4, 2, 4, 0)], trunk=[(0, 1, 2, 0), (1.0, 2, -4, 1), (2.2, 0, 4, -1), (4.2, 3, -5, 1), (6.4, 1, 2, 0)],
        right=one("Right", [(0, (.17, -.17, .24), (-.5, .1, 1), (-.5, .6, .1), DOWN, .3), (.8, (.25, -.03, .36), (-.1, .25, 1), (-.4, 1, 0), DOWN, .1), (1.4, (.20, -.09, .33), (-.3, .1, 1), (-.7, .6, 0), DOWN, .25), (2.0, (.29, -.01, .34), (.1, .3, 1), (-.3, 1, -.1), DOWN, .05), (3.0, (.15, -.15, .25), (-.6, .1, 1), (-.8, .3, -.2), DOWN, .35), (4.0, (.24, .04, .35), (-.2, .7, .8), (-.7, -.1, -.6), DOWN, .2), (4.7, (.20, -.05, .34), (-.3, .3, 1), (-.8, .4, 0), DOWN, .3), (6.4, (.17, -.17, .24), (-.5, .1, 1), (-.5, .6, .1), DOWN, .3)]),
        left=one("Left", [(0, (.14, -.20, .22), (-.6, .05, 1), (-.4, .8, .1), DOWN, .3), (1.1, (.20, -.13, .30), (-.3, .1, 1), (-.4, 1, 0), DOWN, .15), (2.6, (.13, -.19, .22), (-.7, .05, 1), (-.5, .6, .1), DOWN, .35), (4.2, (.23, -.07, .31), (-.1, .25, 1), (-.3, 1, 0), DOWN, .1), (6.4, (.14, -.20, .22), (-.6, .05, 1), (-.4, .8, .1), DOWN, .3)])))
    scribble = [(i * .28, (.05 + .022 * (i % 3), -.055 - .010 * (i // 3 % 4), .285), (-.75, .1, .75), (-.35, -1, .1), (1, -.55, -.2), .75) for i in range(20)]
    A["Carpeta"] = (6., 1, 0, acted(rig, who, 6., head=[(0, 24, -3, 0), (3.4, 25, 2, 1), (3.9, 2, 6, -2), (5.0, 1, -8, 1), (5.5, 23, -3, 0), (6, 24, -3, 0)], trunk=[(0, 4, 2, 0), (6, 4, 2, 0)],
        left=one("Left", [(0, (.04, -.13, .245), (-1, .02, .55), (-.1, 1, -.35), (1, -.75, -.1), .35), (6, (.04, -.13, .245), (-1, .02, .55), (-.1, 1, -.35), (1, -.75, -.1), .35)]),
        right=one("Right", scribble[:13] + [(3.9, (.13, -.09, .27), (-.7, .1, .8), (-.4, -1, .1), (1, -.6, -.2), .75), (5.2, (.13, -.09, .27), (-.7, .1, .8), (-.4, -1, .1), (1, -.6, -.2), .75), (6., (.05, -.055, .285), (-.75, .1, .75), (-.35, -1, .1), (1, -.55, -.2), .75)])))
    A["Senalar"] = (5.2, 1, 0, acted(rig, who, 5.2, head=[(0, 2, -16, 0), (1.0, 0, -34, 2), (2.6, 1, -30, 1), (3.3, 0, 12, -2), (4.4, 1, 10, 0), (5.2, 2, -16, 0)], trunk=[(0, 0, -6, 0), (1.0, 2, -14, 0), (2.8, 1, -12, 0), (3.6, 0, 3, 0), (5.2, 0, -6, 0)],
        right=one("Right", [(0, (.24, -.08, .30), (.1, .1, 1), (-.8, .5, 0), DOWN, .3), (.9, (.40, .10, .40), (.55, .12, 1), (-.8, -.5, .3), (.7, -1, -.2), .45), (2.5, (.42, .08, .39), (.6, .08, 1), (-.8, -.5, .3), (.7, -1, -.2), .45), (3.4, (.25, -.10, .30), (0, .2, 1), (-.4, 1, 0), DOWN, .15), (5.2, (.24, -.08, .30), (.1, .1, 1), (-.8, .5, 0), DOWN, .3)])))
    A["Saludar"] = (3.0, 0, 0, acted(rig, who, 3., head=[(0, 0, 0, 0), (.5, -3, 0, 4), (2.2, -3, 0, 4), (3, 0, 0, 0)], trunk=[(0, 0, 0, 0), (.5, -1, 0, -2), (2.2, -1, 0, -2), (3, 0, 0, 0)],
        right=one("Right", [(0, (.20, -.42, .06), (0, -1, .2), (-1, 0, 0), DOWN, .2), (.55, (.27, .17, .20), (.15, 1, .1), (0, 0, 1), DOWN, .05)] + [(.55 + .22 * i, (.27, .17, .20), (.34 if i % 2 else -.12, 1, .1), (0, 0, 1), DOWN, .05) for i in range(1, 7)] + [(3, (.20, -.42, .06), (0, -1, .2), (-1, 0, 0), DOWN, .2)])))
    keyb = lambda s, ph: [(i * .25, (.11 + .03 * math.sin(i * 1.7 + ph), -.17 + .012 * (i % 2 if s else (i + 1) % 2), .37 + .012 * math.sin(i * 2.3 + ph)), (-.15, -.1, 1), (0, -1, .1), (1, -.8, -.4), .35) for i in range(17)]
    fixloop = lambda k: k[:-1] + [(k[-1][0],) + k[0][1:]]
    A["Teclear"] = (4., 1, 0, acted(rig, who, 4., head=[(0, 12, 0, 0), (1.6, 15, 6, 0), (2.8, 6, -5, 0), (4, 12, 0, 0)], trunk=[(0, 10, 0, 0), (4, 10, 0, 0)], left=one("Left", fixloop(keyb(0, 0))), right=one("Right", fixloop(keyb(1, 2)))))
    A["Cruzados"] = (6., 1, 0, acted(rig, who, 6., head=[(0, 0, 10, 2), (2.2, 2, -14, -2), (4.4, -1, 4, 2), (6, 0, 10, 2)], trunk=[(0, -2, 2, 0), (3, -1, -2, 0), (6, -2, 2, 0)],
        left=one("Left", [(0, (-.09, -.10, .225), (-1, .25, .1), (.1, -.1, -1), (1, -.9, .25), .3), (6, (-.09, -.10, .225), (-1, .25, .1), (.1, -.1, -1), (1, -.9, .25), .3)]), right=one("Right", [(0, (-.07, -.045, .195), (-1, .1, -.1), (.1, -.1, -1), (1, -.9, .25), .3), (6, (-.07, -.045, .195), (-1, .1, -.1), (.1, -.1, -1), (1, -.9, .25), .3)])))
    # ---- la noche: miedo
    A["Susto"] = (1.3, 0, 0, acted(rig, who, 1.3, tremble=.6, loop=False, head=[(0, 0, 0, 0), (.16, -14, 0, 3), (.6, -4, 0, -3), (1.3, -2, 0, -2)], trunk=[(0, 0, 0, 0), (.2, -17, 5, 0), (.7, -9, 3, 0), (1.3, -7, 2, 0)], hips=[(0, 0, 0, 0), (.24, 0, -.07, -.16), (1.3, 0, -.10, -.20)], feet=[(0, 0, 0, 0, 0), (.12, .02, -.04, 0, 0), (.34, .05, -.36, .03, 0), (.7, .05, -.36, .05, -.10), (1.3, .05, -.36, .05, -.10)],
        **dict(zip(("left", "right"), both([(0, (.20, -.40, .06), (0, -1, .2), (-1, 0, 0), DOWN, .2), (.20, (.24, .06, .26), (-.1, 1, .2), (-.2, -.1, 1), (1, -.7, -.3), .0), (.7, (.17, .08, .34), (-.1, 1, .15), (-.3, -.1, 1), (1, -.8, -.2), .15), (1.3, (.16, .06, .33), (-.1, 1, .15), (-.3, -.1, 1), (1, -.8, -.2), .2)])))))
    A["Proteger"] = (1.2, 1, 0, acted(rig, who, 1.2, tremble=1.3, head=[(0, 12, 22, 8), (.6, 15, 26, 9), (1.2, 12, 22, 8)], trunk=[(0, -12, 14, 0), (.6, -15, 16, 2), (1.2, -12, 14, 0)], hips=[(0, 0, -.13, -.12), (1.2, 0, -.13, -.12)], feet=[(0, .05, -.18, .05, .10)],
        left=one("Left", [(0, (.03, .20, .30), (-.6, 1, .0), (-.1, 0, 1), (1, -.4, .3), .1), (.6, (.02, .23, .28), (-.6, 1, .0), (-.1, 0, 1), (1, -.4, .3), .1), (1.2, (.03, .20, .30), (-.6, 1, .0), (-.1, 0, 1), (1, -.4, .3), .1)]), right=one("Right", [(0, (.10, .10, .38), (-.3, 1, .15), (-.1, -.1, 1), (1, -.6, .2), .0), (.6, (.12, .12, .40), (-.3, 1, .15), (-.1, -.1, 1), (1, -.6, .2), .0), (1.2, (.10, .10, .38), (-.3, 1, .15), (-.1, -.1, 1), (1, -.6, .2), .0)])))
    far, hit = (.15, .20, .22), (.13, .17, .45); fst = dict(f=(-.1, .8, .6), p=(-1, -.1, .1), e=(1, -.7, -.1))
    pound = lambda order: [(t, at, fst["f"], fst["p"], fst["e"], 1.) for t, at in order]
    A["Aporrear"] = (.72, 1, 0, acted(rig, who, .72, tremble=.5, head=[(0, -6, 4, 2), (.36, -2, -6, -2), (.72, -6, 4, 2)], trunk=[(0, 9, -6, 0), (.36, 9, 6, 0), (.72, 9, -6, 0)], hips=[(0, 0, -.05, .04)], feet=[(0, .03, .10, .03, -.16)],
        left=one("Left", pound([(0, hit), (.20, far), (.36, far), (.50, hit), (.72, hit)])), right=one("Right", pound([(0, far), (.14, hit), (.36, hit), (.55, far), (.72, far)]))))
    def kick(o, side, t):
        ph = 2 * math.pi * t / .84 + (0 if side == "Left" else math.pi * .8); s = S[side]; a = math.sin(ph); h = o.pos(side + "UpperLeg"); o.reach(side + "UpperLeg", h + G(-s * (.05 + .05 * math.cos(ph)), -.70 + .15 * max(0, a), .20 * a - .06), Vector((s * .2, -1, .2))); o.q[side + "Foot"] = R(X, 38 - 20 * a)
    A["Colgado"] = (.84, 1, 0, acted(rig, who, .84, tremble=1., shift=0., head=[(0, -20, 3, 6), (.42, -24, -5, -6), (.84, -20, 3, 6)], trunk=[(0, -4, 7, 3), (.42, -7, -7, -3), (.84, -4, 7, 3)], legs=kick,
        **dict(zip(("left", "right"), both([(0, (.085, .165, .155), (-.75, .45, -.2), (-.3, .1, -1), (1, -.7, .4), .7), (.42, (.095, .175, .165), (-.75, .45, -.2), (-.3, .1, -1), (1, -.6, .45), .75), (.84, (.085, .165, .155), (-.75, .45, -.2), (-.3, .1, -1), (1, -.7, .4), .7)])))))
    A["Recular"] = (1.0, 1, -.50, lambda t: scoot(rig, who, t / 1.0)); A["Arrastrado"] = (1.1, 1, 0, lambda t: dragged(rig, who, t / 1.1)); A["Arrastrarse"] = (1.4, 1, 1., lambda t, f=crawl(rig, who, False): f(t / 1.4))
    A["Reposo"] = (16., 1, 0, idle(rig, who, 16.))
    for g in ("Andar", "Deprisa", "Correr"): q = GAITS[g]; T = q["L"] / q["v"]; A[g] = (T, 1, q["L"], lambda t, f=gait(rig, who, g), T=T: f(t / T))
    return A


def scoot(rig, who, p):
    """Sentado en el suelo, de espaldas a la marcha: empuja con los talones y las manos mirando a lo que viene."""
    o = Pose(rig); c, s = math.cos(2 * math.pi * p), math.sin(2 * math.pi * p); o.hips = G(.02 * s, .135 + .035 * max(0., math.sin(4 * math.pi * p)), 0); o.q["Hips"] = turn(-28, 5 * s, 3 * c); o.q["Spine"] = turn(-24, 4 * s, 2 * c); o.q["Chest"] = turn(-14, -6 * s, -3 * c); o.q["Neck"] = turn(2, 0, 0); o.q["Head"] = turn(8 + 2 * math.sin(p * 50), 3 * s, 2 * c)
    for side, q in (("Left", p), ("Right", (p + .5) % 1.)):
        sd = -S[side]; back = -.30 + (.22 * (1 - q / .6) if q < .6 else .22 * ease((q - .6) / .4)) * -1 + .10; air = math.sin(math.pi * (q - .6) / .4) if q > .6 else 0.
        o.reach(side + "UpperArm", G(sd * .27, .07 + .10 * air, back), G(sd * .8, .1, -1)); o.hand(side, G(sd * .7, -.15, -.6), G(0, -1, 0)); q2 = (q + .3) % 1.; push = q2 / .55 if q2 < .55 else 1 - ease((q2 - .55) / .45); up = math.sin(math.pi * (q2 - .55) / .45) if q2 > .55 else 0.
        o.reach(side + "UpperLeg", G(sd * .15, .085 + .07 * up, .40 + .27 * push), G(sd * .25, 1, .3)); o.q[side + "Foot"] = R(X, -18 - 12 * push); o.ex[side] = 0.
    return o


def dragged(rig, who, p):
    """Boca abajo, tirado del tobillo izquierdo: araña el suelo con las dos manos y levanta la cabeza."""
    o = Pose(rig); c, s = math.cos(2 * math.pi * p), math.sin(2 * math.pi * p); o.hips = G(.03 * s, .19, 0); o.q["Hips"] = R(Z, 7 * s) @ R(Y, 10 * c) @ R(X, 96); o.q["Spine"] = R(Z, 3 * s) @ R(Y, 5 * c) @ R(X, 82); o.q["Chest"] = R(Z, -8 * s) @ R(Y, -7 * c) @ R(X, 66); o.q["Neck"] = R(Z, -4 * s) @ R(X, 38); o.q["Head"] = R(Z, 10 * c) @ R(Y, 8 * s) @ R(X, 8)
    for side, q in (("Left", p), ("Right", (p + .5) % 1.)):
        sd = -S[side]; grip = q < .62; k = q / .62 if grip else ease((q - .62) / .38); reach = (.42 + .30 * k) if grip else (.72 - .30 * k); air = 0. if grip else math.sin(math.pi * k)
        o.reach(side + "UpperArm", G(sd * (.17 + .10 * air), .05 + .12 * air, reach), G(sd, .5, -.3)); o.hand(side, G(-sd * .1, -.35 if grip else .1, 1), G(0, -1, .1)); o.ex[side] = .55 if grip else .1
    o.reach("LeftUpperLeg", G(-.10, .44 + .03 * s, -.78), G(-.3, -1, .1)); o.q["LeftFoot"] = R(X, 128); a = max(0., math.sin(2 * math.pi * p * 2)); o.reach("RightUpperLeg", G(.22 + .06 * a, .10 + .20 * a, -.72 + .24 * a), G(.8, -1, .2)); o.q["RightFoot"] = R(X, 82 + 22 * a); return o


def posed(arm, rig):
    """Lo animado a mano en el .blend (brazos.py): cada acción SW_<Movimiento> manda sobre la de aquí."""
    found = {}
    for act in bpy.data.actions:
        if not act.name.startswith("SW_"): continue
        def pose(t, act=act):
            if arm.animation_data is None: arm.animation_data_create()
            if arm.animation_data.action != act: arm.animation_data.action = act; arm.animation_data.action_slot = act.slots[0]
            f = act.frame_range[0] + t * 30; bpy.context.scene.frame_set(int(f), subframe=f % 1); o = Pose(rig)
            for b in BONES: o.q[b] = arm.pose.bones["SW_" + b].matrix.to_quaternion() @ rig.rest[b].inverted()
            o.hips = arm.pose.bones["SW_Hips"].matrix.to_translation(); o.ex = dict(Left=act["puno_izquierdo"], Right=act["puno_derecho"]); return o
        found[act.name[3:]] = ((act.frame_range[1] - act.frame_range[0]) / 30, 1, 0, pose)
    return found


if __name__ == "__main__":
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); rig = Rig(arm); acts = actions(rig, LOOKS[WHO]); acts.update(posed(arm, rig)); out = bytearray(b"SWMV"); out += struct.pack("<ii", 1, len(acts))
    for b in BONES: out += struct.pack("<3f", *unity_v(rig.at[b]))
    for name, (T, loop, metres, f) in sorted(acts.items()):
        N_ = max(round(T * (30 if T < 9 else 12)), 32); raw = name.encode(); out += struct.pack("<i", len(raw)) + raw + struct.pack("<fifii", T, loop, metres, 0, N_ + 1) + struct.pack("<f", 1.)
        for i in range(N_ + 1):
            o = f(0. if loop and i == N_ else T * i / N_); out += struct.pack("<3f", *unity_v(o.hips - rig.at["Hips"]))
            for b in BONES: q = o.q[b].normalized(); out += struct.pack("<4h", *(max(-32767, min(32767, round(v * 32767))) for v in unity_q(q)))
            out += struct.pack("<5f", o.ex.get("Left", .2), o.ex.get("Right", .2), 0., 0., 0.)
    open(OUT, "wb").write(out); print("MOVIMIENTOS", WHO, len(acts), len(out))
