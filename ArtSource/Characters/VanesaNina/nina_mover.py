"""Movimientos de Vanesa de niña: los de mover.py y cine.py hechos sobre su esqueleto, para que los pies y las manos lleguen a su sitio.
Se animan a la talla de un adulto (las zancadas están en metros de adulto) y al exportar se devuelven a la suya.

  blender -b CH_VanesaNina.blend --python nina_mover.py -- <CINE_VanesaNina.blend> <Cine_VanesaNina.bytes>
"""
import os, sys, struct; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE + "/../Comun")
import mover, cine, bpy
from mathutils import Matrix
BLEND, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); HIPS = arm.data.bones["SW_Hips"].head_local.z; K = .8925 / HIPS
S = Matrix.Scale(K, 4); arm.data.transform(S)
for o in bpy.data.objects:
    if o.type == "MESH": o.data.transform(S, shape_keys=True)
mover.WHO["VanesaNina"] = mover.Who(.000, 7, .05, 1.25, 1, -2, 1.1, 6, 21, 1.5, (.15, -.40, .33))
base = mover.clips; only = ("Andar", "Correr", "Agachado", "AgachadoQuieto")
mover.clips = lambda rig, who: {**{k: v for k, v in base(rig, who).items() if k in ("Reposo",) + only}, **cine.clips(rig, who)}
mover.crear("VanesaNina", BLEND); mover.exportar("VanesaNina", OUT)
# ---- de vuelta a su talla: reposo, cadera y metros por ciclo ----
d = bytearray(open(OUT, "rb").read()); o = 4; _, count = struct.unpack_from("<ii", d, o); o += 8
def shrink(at, n): v = struct.unpack_from("<%df" % n, d, at); struct.pack_into("<%df" % n, d, at, *[x / K for x in v])
shrink(o, 51); o += 204
for _ in range(count):
    l, = struct.unpack_from("<i", d, o); name = d[o + 4:o + 4 + l].decode(); o += 4 + l; shrink(o + 8, 1); frames, = struct.unpack_from("<i", d, o + 16); seconds, loop, metres = struct.unpack_from("<fif", d, o); o += 24
    for _ in range(frames): shrink(o, 3); o += 12 + 17 * 8 + 5 * 4
    print("NINA", name, "%.2f s" % seconds, loop, "%.2f m" % metres, frames)
assert o == len(d), (o, len(d)); open(OUT, "wb").write(d); print("NINA escala", round(K, 3), len(d), "bytes")
