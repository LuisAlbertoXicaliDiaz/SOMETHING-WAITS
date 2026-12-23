"""Cuerpo del Técnico: lleva el cuerpo base CC0 a las medidas del plan (§5.2) y le da una complexión y una cara propias."""
from lib import *

BASE = {"H": "../../Prototypes/Esqueletos/Maniqui_Hombre.blend", "M": "Base_Mujer.blend"}
S = 0.957  # escala general: 1,80 m como máximo, con gorra


def load(here, sex="H"):
    import os
    bpy.ops.wm.open_mainfile(filepath=os.path.normpath(os.path.join(here, BASE[sex])))
    if "Accent" in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects["Accent"])
    return bpy.data.objects["Armature"], bpy.data.objects["Body"]


CANON = {}


def joints(old):
    """Dónde va cada articulación."""
    sh = 0.041  # el cuerpo entero se adelanta: el hombro queda casi en el plano central
    J = {n: Vector((p.x * S, p.y * S - sh, p.z * S)) for n, p in old.items()}
    J["SW_Root"] = Vector((0, 0, 0))
    for side, s in (("Left", 1), ("Right", -1)):
        g = lambda n: J[f"SW_{side}{n}"]
        g("Foot").z = 0.10; g("Toes").z = 0.022
        d_up = (g("LowerArm") - g("UpperArm")).normalized(); d_lo = (g("Hand") - g("LowerArm")).normalized()
        hand0 = g("Hand").copy()
        J[f"SW_{side}UpperArm"] = Vector((0.196 * s, 0.011, 1.43))
        J[f"SW_{side}LowerArm"] = J[f"SW_{side}UpperArm"] + d_up * 0.279
        J[f"SW_{side}Hand"] = J[f"SW_{side}LowerArm"] + d_lo * 0.246
        for f in ("Index", "Fingers", "Thumb"):
            for i in "123": J[f"SW_{side}{f}{i}"] += J[f"SW_{side}Hand"] - hand0
    return J


def retarget(arm, body, canon=None, girth=1.0, limb=1.0, arms=1.0, fem=0.0):
    bones = arm.data.bones; old = {b.name: b.head_local.copy() for b in bones}; new = canon(old) if canon else joints(old)
    CH = {f"SW_{s}{a}": f"SW_{s}{b}" for s in ("Left", "Right") for a, b in (("UpperArm", "LowerArm"), ("LowerArm", "Hand"), ("UpperLeg", "LowerLeg"), ("LowerLeg", "Foot"))}
    T = {}
    for b in bones:
        n = b.name; a0, a1 = old[n], new[n]
        if n in CH:
            v0, v1 = old[CH[n]] - a0, new[CH[n]] - a1; rot = v0.rotation_difference(v1).to_matrix(); ax = np.array(v0.normalized()); k = v1.length / v0.length
            rad = S * (0.93 * arms if "Arm" in n else 0.97) * limb
            L = np.array(rot) @ (np.eye(3) * rad + np.outer(ax, ax) * (k - rad))
        elif "Foot" in n or "Toes" in n: L = np.diag([S, S, 1.0])
        else: L = np.eye(3) * S if n in ("SW_Head", "SW_Neck", "SW_Root") or "Hand" in n or n[-1] in "123" else np.diag([S * girth, S * girth, S])
        T[n] = (L, np.array(a0), np.array(a1))
    W, names = weights(body); P = verts(body); Q = np.zeros_like(P)
    for j, n in enumerate(names):
        L, a0, a1 = T[n]; Q += W[:, j:j + 1] * ((P - a0) @ L.T + a1)
    if fem:                                                                       # cuello fino, cintura y cadera: proporciones naturales
        z, t = Q[:, 2], (np.abs(Q[:, 0]) < 0.25)
        k = 1 - fem * (0.085 * bell(z, 1.500, 0.045) * (np.hypot(Q[:, 0], Q[:, 1]) < 0.10)); Q[:, 0] *= k; Q[:, 1] = 0.010 + (Q[:, 1] - 0.010) * k
        Q[:, 0] *= 1 + fem * t * (0.035 * bell(z, 0.925, 0.085) - 0.085 * bell(z, 1.135, 0.075)); Q[:, 1] *= 1 - fem * t * 0.05 * bell(z, 1.135, 0.075)
    set_verts(body, Q)
    only(arm); bpy.ops.object.mode_set(mode="EDIT")
    for b in arm.data.edit_bones:
        L, a0, a1 = T[b.name]; tail = np.array(b.tail); roll = b.roll
        b.head, b.tail = Vector(a1), Vector(L @ (tail - a0) + a1); b.roll = roll
    bpy.ops.object.mode_set(mode="OBJECT")
    return {b.name: b.head_local.copy() for b in arm.data.bones}


def split(body):
    """Separa ojos y cejas de la piel."""
    mats = [m.name for m in body.data.materials]; mi = np.array([p.material_index for p in body.data.polygons])
    pick = lambda key, name: keep_faces(copy(body, name), np.isin(mi, [i for i, m in enumerate(mats) if key in m]))
    return pick("Superhero", "Piel"), pick("Eyes", "Ojos"), pick("Hair", "Cejas")


def smile_curve(ax): return np.clip(ax / 0.026, 0, 1.15) ** 1.7


def face(P, eye, F=None):
    """Rasgos propios. F cambia la fuerza de cada retoque; sin F, el Técnico (unos 45 años, mandíbula ancha, nariz gruesa, bolsas). eye: centro del ojo izquierdo."""
    ex, ey, ez = eye; Q = P.copy(); ax = np.abs(P[:, 0]); sg = np.sign(P[:, 0]); A = np.c_[ax, P[:, 1], P[:, 2]]
    F = {**dict(jaw=1, chin=1, papada=1, alae=1, tip=1, bridge=1, brow=1, bags=1, cheek=1, mouth=1, thin=1, nose=0, wide=0, long=0, cheekbone=0, eye=0, soft=0, lipfull=0, slim=0, smile=0, lipopen=0), **(F or {})}
    def push(c, r, d, k=1):
        w = ball(A, c, r)[:, None] * np.asarray(d) * k; w[:, 0] *= sg; Q[:] += w
    nose_z, mouth_z, chin_z = ez - 0.043, ez - 0.071, ez - 0.112
    push((0.055, ey + 0.055, ez - 0.085), (0.022, 0.045, 0.032), (0.0055, -0.001, -0.002), F["jaw"])   # mandíbula
    push((0.0, ey - 0.02, chin_z), (0.024, 0.03, 0.016), (0, -0.0025, -0.003), F["chin"])               # barbilla
    push((0.0, ey + 0.035, chin_z - 0.004), (0.035, 0.035, 0.018), (0, -0.004, -0.007), F["papada"])      # papada
    push((0.013, ey - 0.035, nose_z), (0.010, 0.022, 0.011), (0.0032, -0.0005, -0.001), F["alae"])      # aletas de la nariz
    push((0.0, ey - 0.045, nose_z + 0.003), (0.012, 0.02, 0.012), (0, 0.004, -0.002), F["tip"])        # punta menos afilada
    push((0.005, ey - 0.028, ez - 0.014), (0.009, 0.016, 0.012), (0.0022, -0.0030, 0), F["bridge"])       # caballete
    push((ex, ey - 0.015, ez + 0.019), (0.022, 0.02, 0.008), (0, -0.0022, -0.0022), F["brow"])          # ceja más pesada
    push((ex + 0.004, ey - 0.012, ez - 0.0155), (0.014, 0.016, 0.0055), (0, -0.0024, -0.0004), F["bags"])  # bolsas
    push((0.048, ey - 0.005, ez - 0.05), (0.017, 0.03, 0.02), (0.0028, -0.002, -0.003), F["cheek"])      # mejilla caída
    push((0.022, ey - 0.02, mouth_z), (0.010, 0.02, 0.010), (0, -0.0012, -0.0016), F["mouth"])           # comisuras
    push((0.0, ey - 0.03, mouth_z), (0.022, 0.02, 0.007), (0, 0.0010, 0), F["thin"])                    # labios más finos
    push((0.0, ey - 0.035, nose_z + 0.004), (0.011, 0.024, 0.016), (0, -0.004, -0.001), F["nose"])
    push((0.052, ey + 0.01, ez - 0.026), (0.018, 0.03, 0.013), (0.003, -0.002, 0), F["cheekbone"])
    if F["eye"]:                                                                  # ojos más abiertos
        w = np.exp(-(((A - [ex, ey - 0.004, ez]) / [0.022, 0.024, 0.017]) ** 2).sum(1) ** 1.5) * F["eye"]; Q[:, 0] += sg * (ax - ex) * w * 0.75; Q[:, 2] += (P[:, 2] - ez) * w * 1.35
    if F["soft"]:                                                                 # nariz más fina y punta algo más alta
        w = ball(A, (0, ey - 0.034, nose_z + 0.004), (0.020, 0.026, 0.024)) * F["soft"]; Q[:, 0] *= 1 - 0.24 * w; Q[:, 1] += 0.0022 * w; Q[:, 2] += 0.0022 * ball(A, (0, ey - 0.045, nose_z), (0.010, 0.016, 0.011)) * F["soft"]
        push((0.0, ey - 0.026, ez + 0.012), (0.018, 0.02, 0.020), (0, 0.0012, 0), F["soft"])
    if F["lipfull"]:
        push((0.006, ey - 0.030, mouth_z - 0.0065), (0.014, 0.018, 0.0052), (0, -0.0026, -0.0010) if F["lipopen"] else (0, -0.0022, 0.0004), F["lipfull"]); push((0.006, ey - 0.030, mouth_z + 0.0050), (0.012, 0.018, 0.0042), (0, -0.0018, 0.0008) if F["lipopen"] else (0, -0.0016, -0.0002), F["lipfull"])
    if F["smile"]:                                                                # sonrisa: comisuras arriba y afuera, mejillas y párpado inferior acompañan
        w = smile_curve(ax) * np.exp(-((P[:, 2] - mouth_z) / 0.013) ** 2) * smooth(0.046, 0.030, ax) * smooth(ey + 0.03, ey + 0.005, P[:, 1]) * F["smile"]; Q[:, 2] += 0.0036 * w; Q[:, 0] += sg * 0.0030 * w; Q[:, 1] += 0.0014 * w
        push((0.0, ey - 0.030, mouth_z - 0.0060), (0.017, 0.018, 0.0050), (0, 0, 0.0016), F["smile"])                    # labios casi cerrados
        push((0.040, ey - 0.008, ez - 0.040), (0.016, 0.026, 0.013), (0.0008, -0.0026, 0.0026), F["smile"]); push((ex, ey - 0.012, ez - 0.0095), (0.014, 0.016, 0.0045), (0, -0.0004, 0.0010), F["smile"])
    Q[:, 0] *= 1 - F["slim"] * smooth(ez - 0.045, ez - 0.105, P[:, 2]) * smooth(0.045, 0.0, P[:, 1] - ey) * smooth(ez - 0.150, ez - 0.120, P[:, 2])   # óvalo hacia la barbilla
    h = smooth(ez - 0.18, ez - 0.10, Q[:, 2])                                     # cráneo más ancho o más largo
    Q[:, 0] *= 1 + F["wide"] * h; Q[:, 2] = np.where(Q[:, 2] < ez, ez + (Q[:, 2] - ez) * (1 + F["long"] * smooth(ez - 0.15, ez - 0.10, Q[:, 2])), Q[:, 2])
    return Q


def wrinkles(P, eye):
    """Arrugas finas, solo para la malla detallada (metros)."""
    ex, ey, ez = eye; ax = np.abs(P[:, 0]); y, z = P[:, 1], P[:, 2]; f = smooth(0.03, 0.0, y - ey); h = np.zeros(len(P))
    wob = 0.0016 * noise(P, 55, 3)
    for k, (dz, a) in enumerate(((0.036, 0.8), (0.044, 1), (0.053, 0.7))):
        h -= 0.0011 * a * bell(z + wob, ez + dz + 0.003 * np.cos(ax * 60), 0.0011) * smooth(0.045, 0.02, ax) * f
    t = np.clip((ez - 0.040 - z) / 0.036, -0.2, 1.2)                    # surco de la nariz a la boca
    h -= 0.0019 * bell(ax, 0.0185 + 0.0125 * np.maximum(t, 0) ** 0.8, 0.0021) * smooth(-0.15, 0.15, t) * smooth(1.15, 0.8, t) * f
    h -= 0.0012 * bell(z, ez - 0.0125 - 0.25 * np.abs(ax - ex) ** 1.0 * 0.2, 0.0012) * bell(ax, ex + 0.002, 0.013) * f    # bajo el ojo
    for s in (-0.45, 0.0, 0.45):                                                     # patas de gallo
        u = ax - (ex + 0.0195); h -= 0.0008 * smooth(0, 0.004, u) * smooth(0.019, 0.009, u) * bell(z - ez, 0.002 + s * u, 0.0009) * smooth(0.05, 0.03, y - ey)
    h -= 0.0012 * bell(ax, 0.0062, 0.0013) * bell(z, ez + 0.0175, 0.007) * f                 # entrecejo
    return h
