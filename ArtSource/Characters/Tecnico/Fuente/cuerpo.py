"""Cuerpo del Técnico: lleva el cuerpo base CC0 a las medidas del plan (§5.2) y le da una complexión y una cara propias."""
from lib import *

BASE = "../../../Prototypes/Esqueletos/Maniqui_Hombre.blend"
S = 0.957  # escala general: 1,80 m como máximo, con gorra


def load(here):
    import os
    bpy.ops.wm.open_mainfile(filepath=os.path.normpath(os.path.join(here, BASE)))
    bpy.data.objects.remove(bpy.data.objects["Accent"])
    return bpy.data.objects["Armature"], bpy.data.objects["Body"]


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


def retarget(arm, body):
    bones = arm.data.bones; old = {b.name: b.head_local.copy() for b in bones}; new = joints(old)
    CH = {f"SW_{s}{a}": f"SW_{s}{b}" for s in ("Left", "Right") for a, b in (("UpperArm", "LowerArm"), ("LowerArm", "Hand"), ("UpperLeg", "LowerLeg"), ("LowerLeg", "Foot"))}
    T = {}
    for b in bones:
        n = b.name; a0, a1 = old[n], new[n]
        if n in CH:
            v0, v1 = old[CH[n]] - a0, new[CH[n]] - a1; rot = v0.rotation_difference(v1).to_matrix(); ax = np.array(v0.normalized()); k = v1.length / v0.length
            rad = S * (0.93 if "Arm" in n else 0.97)
            L = np.array(rot) @ (np.eye(3) * rad + np.outer(ax, ax) * (k - rad))
        elif "Foot" in n or "Toes" in n: L = np.diag([S, S, 1.0])
        else: L = np.eye(3) * S
        T[n] = (L, np.array(a0), np.array(a1))
    W, names = weights(body); P = verts(body); Q = np.zeros_like(P)
    for j, n in enumerate(names):
        L, a0, a1 = T[n]; Q += W[:, j:j + 1] * ((P - a0) @ L.T + a1)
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


def face(P, eye):
    """Hombre de unos 45 años: mandíbula ancha, nariz gruesa, bolsas en los ojos y surcos. eye: centro del ojo izquierdo."""
    ex, ey, ez = eye; Q = P.copy(); ax = np.abs(P[:, 0]); sg = np.sign(P[:, 0]); A = np.c_[ax, P[:, 1], P[:, 2]]
    front = smooth(0.02, -0.06, P[:, 1] - ey)
    def push(c, r, d):
        w = ball(A, c, r)[:, None] * np.asarray(d); w[:, 0] *= sg; Q[:] += w
    nose_z, mouth_z, chin_z = ez - 0.043, ez - 0.071, ez - 0.112
    push((0.055, ey + 0.055, ez - 0.085), (0.022, 0.045, 0.032), (0.0055, -0.001, -0.002))   # mandíbula
    push((0.0, ey - 0.02, chin_z), (0.024, 0.03, 0.016), (0, -0.0025, -0.003))               # barbilla
    push((0.0, ey + 0.035, chin_z - 0.004), (0.035, 0.035, 0.018), (0, -0.004, -0.007))      # papada
    push((0.013, ey - 0.035, nose_z), (0.010, 0.022, 0.011), (0.0032, -0.0005, -0.001))      # aletas de la nariz
    push((0.0, ey - 0.045, nose_z + 0.003), (0.012, 0.02, 0.012), (0, 0.004, -0.002))        # punta menos afilada
    push((0.005, ey - 0.028, ez - 0.014), (0.009, 0.016, 0.012), (0.0022, -0.0030, 0))       # caballete
    push((ex, ey - 0.015, ez + 0.019), (0.022, 0.02, 0.008), (0, -0.0022, -0.0022))          # ceja más pesada
    push((ex + 0.004, ey - 0.012, ez - 0.0155), (0.014, 0.016, 0.0055), (0, -0.0024, -0.0004))  # bolsas
    push((0.048, ey - 0.005, ez - 0.05), (0.017, 0.03, 0.02), (0.0028, -0.002, -0.003))      # mejilla caída
    push((0.022, ey - 0.02, mouth_z), (0.010, 0.02, 0.010), (0, -0.0012, -0.0016))           # comisuras
    push((0.0, ey - 0.03, mouth_z), (0.022, 0.02, 0.007), (0, 0.0010, 0))                    # labios más finos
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
