"""Pasa los maniquíes CC0 de Quaternius al esqueleto común de 40 huesos y los exporta a FBX (prueba técnica, etapa 1).
No son personajes del juego.  Uso: blender -b --python convertir_maniqui.py -- <carpeta con los FBX> <carpeta de salida>"""
import bpy, math, sys, os
from mathutils import Matrix, Vector

SRC, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
HERE = os.path.dirname(os.path.abspath(__file__))
ANKLE = 0.10  # altura del tobillo que da por supuesta CharacterAnimator

NAMES = {"root": "Root", "pelvis": "Hips", "spine_01": "Spine", "spine_03": "Chest", "neck_01": "Neck", "Head": "Head"}
MERGE = {"spine_02": "spine_01"}
for s, S in (("l", "Left"), ("r", "Right")):
    NAMES |= {f"clavicle_{s}": f"{S}Shoulder", f"upperarm_{s}": f"{S}UpperArm", f"lowerarm_{s}": f"{S}LowerArm", f"hand_{s}": f"{S}Hand",
              f"thigh_{s}": f"{S}UpperLeg", f"calf_{s}": f"{S}LowerLeg", f"foot_{s}": f"{S}Foot", f"ball_{s}": f"{S}Toes"}
    MERGE[f"ball_leaf_{s}"] = f"ball_{s}"
    for i in (1, 2, 3):
        NAMES |= {f"thumb_0{i}_{s}": f"{S}Thumb{i}", f"index_0{i}_{s}": f"{S}Index{i}", f"middle_0{i}_{s}": f"{S}Fingers{i}"}
        for f in ("ring", "pinky"): MERGE[f"{f}_0{i}_{s}"] = f"middle_0{i}_{s}"
    for f in ("thumb", "index", "middle"): MERGE[f"{f}_04_leaf_{s}"] = f"{f}_03_{s}"
    for f in ("ring", "pinky"): MERGE[f"{f}_04_leaf_{s}"] = f"middle_03_{s}"


def only(*objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def apply_mods(o):
    only(o)
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)


def bind(o, arm):
    o.parent = arm
    o.matrix_parent_inverse = Matrix()
    o.modifiers.new("Armature", "ARMATURE").object = arm


def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)


def convert(source, name, arms_down):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = "METRIC"; sc.unit_settings.scale_length = 1.0
    bpy.ops.import_scene.fbx(filepath=os.path.join(SRC, source))
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    parts = [o for o in bpy.data.objects if o.type == "MESH"]
    arm.animation_data_clear()
    # Mirando a -Y, con giro y escala aplicados.
    for o in parts:
        w = o.matrix_world.copy(); o.parent = None; o.matrix_world = w
        for m in list(o.modifiers): o.modifiers.remove(m)
    for o in [arm] + parts: o.matrix_world = Matrix.Rotation(math.pi, 4, "Z") @ o.matrix_world
    only(arm, *parts); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    only(max(parts, key=tris), *parts)
    bpy.context.view_layer.objects.active = max(parts, key=tris); bpy.ops.object.join()
    body = bpy.context.view_layer.objects.active

    # Unir los huesos sobrantes con los que se quedan.
    for old, new in MERGE.items():
        if old not in body.vertex_groups: continue
        a, b = body.vertex_groups[old], body.vertex_groups.get(new) or body.vertex_groups.new(name=new)
        for v in body.data.vertices:
            for g in v.groups:
                if g.group == a.index: b.add([v.index], g.weight, "ADD")
        body.vertex_groups.remove(a)
    only(arm); bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.data.edit_bones
    eb["spine_03"].parent = eb["spine_01"]
    for b in list(eb):
        if b.name not in NAMES: eb.remove(b)
    # Tobillo a 0,10 m: se estira solo lo que queda por debajo y se sube el resto.
    ankle = eb["foot_l"].head.z
    fix = lambda z: z * ANKLE / ankle if z < ankle else z + ANKLE - ankle
    for b in eb:
        b.use_connect = False
    for b in eb:
        b.head.z, b.tail.z = fix(b.head.z), fix(b.tail.z)
    for v in body.data.vertices: v.co.z = fix(v.co.z)
    bpy.ops.object.mode_set(mode="OBJECT")
    for b in arm.data.bones: b.name = "SW_" + NAMES[b.name]
    for g in body.vertex_groups:
        if g.name in NAMES: g.name = "SW_" + NAMES[g.name]
    bind(body, arm)

    if arms_down:  # misma dirección que la pose de reposo del juego: brazo a 48° y antebrazo a 54,3°
        only(arm); bpy.ops.object.mode_set(mode="POSE")
        for side, s in (("Left", 1), ("Right", -1)):
            for bone, deg in ((f"SW_{side}UpperArm", 48.0), (f"SW_{side}LowerArm", 6.3)):
                pb = arm.pose.bones[bone]
                at = pb.head.copy()
                pb.matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(deg * s), 4, "Y") @ Matrix.Translation(-at) @ pb.matrix
                bpy.context.view_layer.update()
        bpy.ops.object.mode_set(mode="OBJECT")
        apply_mods(body)
        only(arm); bpy.ops.object.mode_set(mode="POSE"); bpy.ops.pose.armature_apply(selected=False); bpy.ops.object.mode_set(mode="OBJECT")
        bind(body, arm)

    only(body)
    bpy.ops.object.vertex_group_limit_total(limit=4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    body.name = body.data.name = "Body"

    # Banda de color: tira de los dos brazos separada 4 mm. Malla aparte, como pide el plan.
    keep = set()
    for side in ("Left", "Right"):
        b = arm.data.bones[f"SW_{side}UpperArm"]; e = arm.data.bones[f"SW_{side}LowerArm"].head_local
        axis = e - b.head_local
        idx = body.vertex_groups[b.name].index
        for p in body.data.polygons:
            t = (p.center - b.head_local).dot(axis) / axis.length_squared
            if 0.42 < t < 0.68 and all(any(g.group == idx and g.weight > 0.5 for g in body.data.vertices[v].groups) for v in p.vertices): keep.add(p.index)
    accent = body.copy(); accent.data = body.data.copy(); bpy.context.collection.objects.link(accent)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(accent.data); bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in keep], context="FACES")
    bm.normal_update()
    for v in bm.verts: v.co += v.normal * 0.004
    for f in bm.faces: f.material_index = 0
    bm.to_mesh(accent.data); bm.free()
    accent.name = accent.data.name = "Accent"
    accent.data.materials.clear(); accent.data.materials.append(bpy.data.materials.new("Accent"))

    print("CONV", name, "huesos", len(arm.data.bones), "tri", tris(body), "banda", tris(accent), "alto %.3f" % max(v.co.z for v in body.data.vertices))
    if name == "Maniqui_Hombre": bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, name + ".blend"), compress=True)
    export(name, arm, body, accent)

    if name == "Maniqui_Hombre":  # misma figura con el objetivo de 25.000 triángulos y LOD, para medir rendimiento
        def variant(label, subdivide, target):
            o = body.copy(); o.data = body.data.copy(); bpy.context.collection.objects.link(o)
            while o.modifiers: o.modifiers.remove(o.modifiers[0])
            if subdivide: o.modifiers.new("S", "SUBSURF").levels = 1; apply_mods(o)
            d = o.modifiers.new("D", "DECIMATE"); d.ratio = min(1.0, target / tris(o)); apply_mods(o)
            bind(o, arm); o.name = o.data.name = label
            only(o); bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
            print("LOD", label, tris(o)); return o
        lods = [variant("Body_LOD0", True, 25000), variant("Body_LOD1", False, 12000), variant("Body_LOD2", False, 4000)]
        bpy.data.objects.remove(body)
        export("Maniqui_Hombre_25k", arm, accent, *lods)


def turn(objs):
    for o in objs:
        if o.parent is None: o.matrix_world = Matrix.Rotation(math.pi, 4, "Z") @ o.matrix_world
    only(*objs); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def export(name, arm, *meshes):
    # En Blender se modela mirando a -Y. Con «Bake Axis Conversion» Unity lo recibe de espaldas: se gira solo al exportar.
    turn([arm, *meshes])
    write(name, arm, *meshes)
    turn([arm, *meshes])


def write(name, arm, *meshes):
    only(arm, *meshes)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=False,
        mesh_smooth_type="FACE", use_triangles=True, use_armature_deform_only=True, add_leaf_bones=False,
        primary_bone_axis="Y", secondary_bone_axis="X", bake_anim=False, path_mode="STRIP", embed_textures=False)


convert("Superhero_Male_FullBody.fbx", "Maniqui_Hombre", True)
convert("Superhero_Female_FullBody.fbx", "Maniqui_Mujer", True)
convert("Superhero_Male_FullBody.fbx", "Maniqui_Hombre_PoseT", False)
