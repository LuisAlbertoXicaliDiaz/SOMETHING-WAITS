"""Brazos posados en Blender: cruzados, cargando una caja y agarrado a unos barrotes. Las manos se apoyan en el cuerpo de cada uno.

  blender -b PE_<Quien>.blend --python brazos.py -- <carpeta Comun> <Quien> <carpeta de fotos o -> [guardar]

Monta controles de mano y codo (IK), posa, y deja las acciones SW_Cruzados, SW_Cargar y SW_Barrotes en el .blend, con pocas claves para retocarlas a mano. Después, personal_mover.py las exporta.
"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from personal_mover import *
from mathutils import Matrix
args = sys.argv[sys.argv.index("--") + 1:]; SHOTS, SAVE = args[2], "guardar" in args
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); rig = Rig(arm); who = LOOKS[WHO]; pb = {b: arm.pose.bones["SW_" + b] for b in BONES}
scene = bpy.context.scene; scene.render.fps = 30
for a in [a for a in bpy.data.actions if a.name.startswith("SW_")]: bpy.data.actions.remove(a)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode="POSE")
for b in arm.pose.bones: b.rotation_mode = "QUATERNION"; b.matrix_basis = Matrix()


def lay(o):
    """Pone en el esqueleto una postura de cuerpo entero (piernas, tronco y cabeza de siempre)."""
    for b in BONES:
        m = (o.q[b] @ rig.rest[b]).to_matrix().to_4x4(); m.translation = o.hips if b == "Hips" else arm.pose.bones["SW_" + b].matrix.translation
        pb[b].matrix = m; bpy.context.view_layer.update()


def front(z, x=0.):
    """Hasta dónde llega la ropa por delante, a esa altura."""
    dg = bpy.context.evaluated_depsgraph_get(); best = 0.
    for m in bpy.data.objects:
        if m.type != "MESH" or m.name not in ("Bata", "Ropa", "Piel"): continue
        hit, at, *_ = m.evaluated_get(dg).ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))
        if hit: best = min(best, at.y)
    return -best


def control(name): o = bpy.data.objects.new(name, None); scene.collection.objects.link(o); return o
CTRL = {s: (control("mano_" + s), control("codo_" + s)) for s in S}


def turned(side, along, palm):
    """Giro de la mano para que los dedos vayan hacia along y la palma mire a palm."""
    B = arm.data.bones; h = B["SW_" + side + "Hand"]; a = (B["SW_" + side + "Fingers1"].head_local - h.head_local).normalized(); th = (B["SW_" + side + "Thumb1"].head_local - h.head_local).normalized()
    p = a.cross(th).normalized() * (1 if side == "Left" else -1)
    f = lambda u, v: Matrix((u, (v - u * v.dot(u)).normalized(), u.cross((v - u * v.dot(u)).normalized()))).transposed()
    if p.dot(Vector((-S[side], 0, 0))) < 0: p = -p              # de pie, con los brazos caídos, la palma mira al cuerpo
    return (f(along.normalized(), palm) @ f(a, p).inverted()).to_quaternion() @ h.matrix_local.to_quaternion()


def arms(spec):
    """spec[lado] = muñeca, codo (hacia dónde), dedos y palma, en metros del mundo. Brazo con IK y mano orientada."""
    for side, (wrist, elbow, along, palm) in spec.items():
        hand, pole = CTRL[side]; up, low, h = pb[side + "UpperArm"], pb[side + "LowerArm"], pb[side + "Hand"]; root = up.matrix.translation.copy()
        a, b = rig.arm_len; to = wrist - root; d = min(to.length, (a + b) * .995); n_ = to.normalized(); wrist = root + n_ * d
        bend = elbow - root; bend = (bend - n_ * bend.dot(n_)).normalized(); c = (a * a + d * d - b * b) / (2 * a * d); mid = root + n_ * a * c + bend * a * math.sqrt(max(0, 1 - c * c))
        # el codo solo dobla en su bisagra: el giro del brazo sale de los dos huesos
        x = n_.cross(bend); o = Pose(rig)
        for bone, frm, to_, m in ((up, root, mid, "UpperArm"), (low, mid, wrist, "LowerArm")):
            q = basis(frm - to_, None, x) @ rig.frame(side + m).inverted() @ rig.rest[side + m]; M = q.to_matrix().to_4x4(); M.translation = frm; bone.matrix = M; bpy.context.view_layer.update()
        q = turned(side, along, palm); hand.location = wrist; hand.rotation_mode = "QUATERNION"; hand.rotation_quaternion = q; pole.location = mid + bend * .3
        M = q.to_matrix().to_4x4(); M.translation = wrist; h.matrix = M; bpy.context.view_layer.update()


def key(frame):
    for b in BONES: pb[b].keyframe_insert("rotation_quaternion", frame=frame)
    pb["Hips"].keyframe_insert("location", frame=frame)


W = lambda s, x, y, z: Vector((S[s] * x, -y, z))                # x hacia fuera, y hacia delante, z arriba
sh = rig.at["LeftUpperArm"]; chest = rig.at["Chest"].z; k = (rig.arm_len[0] + rig.arm_len[1]) / .54; wide = sh.x
lay(stand(rig, who, 0., .5, 0.)); Z0 = sh.z - .235 * k; DEEP = max(front(Z0 + dz, dx) for dz in (-.03, 0., .04) for dx in (-.09, 0., .09))
print("CUERPO", WHO, "hombro", [round(v, 3) for v in sh], "brazo", [round(v, 3) for v in rig.arm_len], "pecho", round(DEEP, 3), "k", round(k, 3))


def crossed(p):
    """El derecho por encima, con la mano sobre el bíceps izquierdo; la izquierda, metida bajo el brazo derecho."""
    s = .006 * math.sin(2 * math.pi * p)
    return {"Left": (W("Left", -.045 * k, DEEP + .040, Z0 - .010), W("Left", wide + .09, .12, Z0 - .03), W("Left", -1, -.62, .06), W("Left", .5, -1, .0)),
            "Right": (W("Right", -.085 * k + s, DEEP + .094, Z0 + .056), W("Right", wide + .07, .15, Z0 + .01), W("Right", -1, -.80, .16), W("Right", .75, -1, -.12))}


BOX = Vector((.42, .32, .30)); BELLY = max(front(rig.at["Hips"].z + dz) for dz in (.05, .12, .2)); BOXAT = Vector((0, -(BELLY + .17), sh.z - .345 * k))
def carrying(p): return {s: (W(s, BOX.x / 2 + .028, BELLY + .07, BOXAT.z - .075), W(s, wide + .10, -.12, BOXAT.z - .02), W(s, -.10, 1, -.16), W(s, -1, .0, .22)) for s in S}
def bars(p): return {s: (W(s, .262, .285, sh.z - .13 * k), W(s, wide + .16, .02, sh.z - .32), W(s, -.12, .8, .5), W(s, -.75, .65, -.1)) for s in S}


def build(name, seconds, spec, fists, trunk, head, lean=0.):
    act = bpy.data.actions.new("SW_" + name); act.use_fake_user = True; arm.animation_data_create() if arm.animation_data is None else None; arm.animation_data.action = act
    act["puno_izquierdo"], act["puno_derecho"] = fists; steps = 8
    for i in range(steps + 1):
        p = (i % steps) / steps; b = math.sin(2 * math.pi * p * 2); o = stand(rig, who, 0., .5 + .12 * math.sin(2 * math.pi * p), b)
        t = trunk[0] + .5 * b, trunk[1] + 1.5 * math.sin(2 * math.pi * p), 0.
        o.q["Spine"] = turn(t[0] * .5, t[1] * .5, 0) @ o.q["Spine"]; o.q["Chest"] = turn(t[0], t[1], 0) @ o.q["Chest"]; o.q["Neck"] = turn(head[0] * .4, 3 * math.sin(2 * math.pi * p), 0) @ o.q["Neck"]; o.q["Head"] = turn(head[0], head[1] + 6 * math.sin(2 * math.pi * p), 1.5 * math.sin(2 * math.pi * p + 1)) @ o.q["Head"]
        lay(o)
        # las manos se posan sobre el pecho quieto y luego lo siguen al respirar
        move = pb["Chest"].matrix @ REST.inverted() if REST is not None else Matrix()
        arms({s: (move @ w, move @ e, move.to_3x3() @ a, move.to_3x3() @ q) for s, (w, e, a, q) in spec(p).items()}); key(1 + i * seconds * 30 / steps)
    return act


lay(stand(rig, who, 0., .5, 0.)); REST = pb["Chest"].matrix.copy()
build("Cruzados", 6., crossed, (.25, .12), (-1., 0.), (0., 0.)); build("Cargar", 4., carrying, (.18, .18), (-3., 0.), (4., 0.)); build("Barrotes", 4., bars, (.92, .92), (4., 0.), (-2., 0.))

if SHOTS != "-":
    scene.render.engine = "BLENDER_WORKBENCH"; sh_ = scene.display.shading; sh_.light = "STUDIO"; sh_.color_type = "TEXTURE"; sh_.show_cavity = True; sh_.show_shadows = True
    scene.render.resolution_x, scene.render.resolution_y = 420, 480; cam = bpy.data.objects.new("ojo", bpy.data.cameras.new("ojo")); scene.collection.objects.link(cam); scene.camera = cam; cam.data.lens = 60
    bpy.ops.object.mode_set(mode="OBJECT"); bpy.ops.mesh.primitive_cube_add(size=1); box = bpy.context.object; box.scale = BOX; bars_ = []
    for x in (-.24, 0., .24): bpy.ops.mesh.primitive_cube_add(size=1, location=(x, -.37, 1.1)); bpy.context.object.scale = (.028, .028, 2.2); bars_.append(bpy.context.object)
    for name in ("Cruzados", "Cargar", "Barrotes"):
        act = bpy.data.actions["SW_" + name]; arm.animation_data.action = act; arm.animation_data.action_slot = act.slots[0]; scene.frame_set(1)
        box.location = BOXAT if name == "Cargar" else (0, 0, -9)
        for b in bars_: b.hide_render = name != "Barrotes"
        # dedos como los cierra Unity
        for i, side in enumerate(("Left", "Right")):
            fist = act["puno_izquierdo" if i == 0 else "puno_derecho"]
            B = arm.data.bones; h = B["SW_" + side + "Hand"].head_local; al = (B["SW_" + side + "Fingers1"].head_local - h).normalized(); th = (B["SW_" + side + "Thumb1"].head_local - h).normalized(); pal = al.cross(th).normalized(); pal = -pal if pal.dot(Vector((-S[side], 0, 0))) < 0 else pal; ax = al.cross(pal).normalized()
            for f in ("Index", "Fingers", "Thumb"):
                for j in (1, 2, 3):
                    q = arm.pose.bones[f"SW_{side}{f}{j}"]; ang = (28 if f == "Thumb" else (72, 88, 58)[j - 1]) * (.14 + .86 * fist); q.rotation_quaternion = Quaternion(B[q.name].matrix_local.to_3x3().inverted() @ ax, math.radians(ang))
        for i, (x, y, z) in enumerate(((0, -2.1, 1.5), (1.5, -1.6, 1.6), (-1.5, -1.6, 1.6), (.35, -1.1, 2.6))):
            cam.location = (x, y, z); cam.rotation_euler = (Vector((0, -.08, sh.z - .17)) - cam.location).to_track_quat("-Z", "Y").to_euler(); scene.render.filepath = f"{SHOTS}/{WHO}_{name}_{i}.png"; bpy.ops.render.render(write_still=True)
if SAVE and SHOTS == "-":
    bpy.ops.object.mode_set(mode="OBJECT"); bpy.ops.wm.save_mainfile()
print("BRAZOS", WHO, "ok")
