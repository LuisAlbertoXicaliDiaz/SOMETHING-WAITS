"""Ventana de Blender para ver cómo se modela: monta las piezas una a una, gira despacio y se rehace sola cuando cambia el script.
blender --python ver.py -- escopeta.py <carpeta de este archivo>"""
import bpy, os, sys, math, traceback
from mathutils import Quaternion, Vector
HERE_ = sys.argv[-1].replace("\\", "/"); FILE = HERE_ + "/" + sys.argv[-2]; G = {}; S = dict(stamp=0, queue=[], wait=0, touched=None, open=False)
def stamp(): return max(os.path.getmtime(f) for f in (FILE, HERE_ + "/taller.py"))
def view():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == "VIEW_3D": return a.spaces.active
def redo():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    G.clear(); G.update(__name__="ver", __file__=FILE); old = sys.argv; sys.argv = [HERE_]
    try: exec(compile(open(FILE, encoding="utf8").read(), FILE, "exec"), G); G["clean"](); G["build"](); G["show"](38 if S["open"] else 0); made = G["together"]()
    except Exception: traceback.print_exc(); made = []
    finally: sys.argv = old
    for o in made: o.hide_set(True)
    S["queue"] = made; v = view()
    if v:
        v.shading.type = "MATERIAL"; v.overlay.show_overlays = True; v.overlay.show_extras = v.overlay.show_relationship_lines = v.overlay.show_outline_selected = False; r = v.region_3d
        if S["touched"] is None: r.view_location = Vector((0, .10, .04)); r.view_distance = 1.05; r.view_rotation = Quaternion((0, 0, 1), math.radians(-62)) @ Quaternion((1, 0, 0), math.radians(72)); r.view_perspective = "PERSP"; v.lens = 60; v.clip_start = .005
def tick():
    if stamp() != S["stamp"]: S["stamp"] = stamp(); redo(); return .6
    v = view()
    if S["queue"]:
        o = S["queue"].pop(0); o.hide_set(False); print("[VER]", o.name, flush=True); S["wait"] = 0; return .45
    if v:                                                      # gira despacio hasta que el usuario mueva la vista
        r = v.region_3d; q = tuple(round(x, 4) for x in r.view_rotation)
        if S["touched"] not in (None, "suya") and q != S["touched"]: S["touched"] = "suya"
        if S["touched"] != "suya": r.view_rotation = Quaternion((0, 0, 1), math.radians(.35)) @ r.view_rotation; S["touched"] = tuple(round(x, 4) for x in r.view_rotation)
    return .04
def start():
    try: bpy.context.preferences.view.show_splash = False
    except Exception: pass
    bpy.app.timers.register(tick, first_interval=1., persistent=True)
start()
