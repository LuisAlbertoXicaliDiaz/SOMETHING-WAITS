"""Fusible, vial, jeringa, bengala, cuña y nota del código, con una sola lámina de texturas (usuario, 2026-12-31).
blender -b --python utiles.py -- Utiles [mirar|crear] <carpeta de este archivo>
Mismas medidas, ejes y origen que los de antes. El cristal, los líquidos y lo que brilla van en partes aparte (…Vidrio, …Liquido, …Luz): en el juego llevan sus materiales transparentes y con luz."""
import sys, os; HERE_ = sys.argv[-1].replace("\\", "/"); NAME = "Utiles"; SIZE = 2048
exec(compile(open(HERE_ + "/taller.py", encoding="utf8").read(), "taller.py", "exec"))
S_ = math.sin; C_ = math.cos; rad = math.radians; img = lambda n: bpy.data.images.load(HERE_ + "/salida/" + n + ".png"); UP = (0, 1, 0)
def around(r, y0, y1, a0, a1, n=17): return [[(r * S_(a), y, r * C_(a)) for a in np.linspace(rad(a1), rad(a0), n)] for y in (y0, y1)]
def plain(c, r=.3): return stuff(c, r, dirt=0, edge=0)

def fuse(p="Fusible", at=0.):
    """Fusible de cuchillas: cuerpo de vidrio con la tira de cobre dentro, casquillos de cobre atornillados y placa de datos."""
    part(p, at); cop = dict(base=(.46, .20, .095), rough=.34, metal=1., worn=(.78, .46, .30), dirt=.24, rust=.0)
    def green(n, co, c): return n.mix(c, (.10, .22, .17), n.op("MULTIPLY", n.noise(co, 30, .58, .74), .7))
    k = Pieza(p, "Casquillos", at); k.rev((0, 0, 0), UP, [(0, 0), (.0530, 0), (.0550, .0030), (.0550, .0120), (.0535, .0135), (.0535, .0165), (.0550, .0180), (.0550, .0560), (.0535, .0640), (.0440, .0650), (0, .0650)], 32, .0008); k.rev((0, .2150, 0), UP, [(0, 0), (.0440, 0), (.0535, .0010), (.0550, .0090), (.0550, .0470), (.0535, .0485), (.0535, .0515), (.0550, .0530), (.0550, .0620), (.0530, .0650), (0, .0650)], 32, .0008); k.done(stuff(**cop, tint=green))
    k = Pieza(p, "Borne", at); k.rev((0, .2790, 0), UP, [(0, 0), (.0250, 0), (.0250, .0040), (.0215, .0050), (.0215, .0190), (.0195, .0210), (0, .0210)], 6, .0010); k.done(stuff(**STEEL), 25)
    k = Pieza(p, "TornillosF", at); [k.rod((.0545 * C_(rad(a)), y, .0545 * S_(rad(a))), (.0575 * C_(rad(a)), y, .0575 * S_(rad(a))), .0050, 10, .0008) for a in range(30, 360, 60) for y in (.0400, .2400)]; k.done(stuff(**STEEL), weight=.8)
    k = Pieza(p, "Varillas", at); [k.rod((.0460 * C_(rad(a)), .0620, .0460 * S_(rad(a))), (.0460 * C_(rad(a)), .2180, .0460 * S_(rad(a))), .0046, 10) for a in (0, 120, 240)]; k.done(stuff((.10, .075, .050), .6, dirt=.3), weight=.7)
    label(p, "PlacaF", at, around(.0427, .1050, .1750, -58, 58), img("fusible"))
    k = Pieza(p + "Vidrio", "VidrioF", at + .3); part(p + "Vidrio", at + .3); k.rev((0, 0, 0), UP, [(.0420, .0630), (.0420, .2170)], 28, 0); k.done(plain((.6, .7, .7), .05), weight=.08)
    k = Pieza(p + "Luz", "Filamento", at + .5); part(p + "Luz", at + .5); k.tube([(.0060 * C_(t * 4), .0600 + .1600 * t / 6, .0060 * S_(t * 4)) for t in np.linspace(0, 6, 44)], .0026, 7, fine=1); k.done(plain((.3, .9, 1.)), weight=.08)

def vial(p="Vial", at=1.):
    """Vial de muestra: tubo de vidrio con su líquido, tapón rojo estriado con precinto y etiqueta de laboratorio."""
    part(p, at); n_ = 30
    k = Pieza(p, "Tapon", at); rows = []
    for y, r, f in ((.1180, .0160, 0), (.1185, .0170, 0), (.1200, .0176, 0), (.1212, .0177, 1), (.1425, .0177, 1), (.1440, .0174, 0), (.1470, .0166, 0), (.1482, .0150, 0), (.1482, .0100, 0), (.1476, .0096, 0)): rows.append([P((r - .0008 * f * (i % 2)) * S_(2 * math.pi * i / 48), y, (r - .0008 * f * (i % 2)) * C_(2 * math.pi * i / 48)) for i in range(48)])
    k.grid(rows); k.done(stuff((.34, .020, .016), .48, dirt=.18, worn=(.55, .12, .10), edge=.0007, wear=.1), 30)
    k = Pieza(p, "Septo", at); k.rev((0, .1474, 0), UP, [(0, 0), (.0096, 0), (.0096, .0012), (.0040, .0020), (0, .0020)], 20, .0002); k.done(stuff((.42, .43, .42), .7, dirt=.2), weight=.8)
    k = Pieza(p, "Precinto", at); k.rev((0, 0, 0), UP, [(.0150, .1140), (.0161, .1142), (.0161, .1178), (.0150, .1180)], 28, .0002); k.done(stuff((.45, .45, .44), .35, .9, dirt=.2), weight=.8)
    label(p, "EtiquetaV", at, around(.01585, .0770, .1120, -176, 176, 33), img("vial"))
    k = Pieza(p + "Vidrio", "VidrioV", at + .3); part(p + "Vidrio", at + .3); k.rev((0, 0, 0), UP, [(0, 0), (.0070, .0010), (.0122, .0045), (.0150, .0105), (.0155, .0160), (.0155, .1120), (.0140, .1160), (.0140, .1190), (0, .1190)], 26, 0); k.done(plain((.6, .7, .7), .05), weight=.08)
    k = Pieza(p + "Liquido", "LiquidoV", at + .5); part(p + "Liquido", at + .5); k.rev((0, 0, 0), UP, [(0, .0022), (.0062, .0032), (.0110, .0064), (.0133, .0118), (.0137, .0170), (.0137, .0735), (.0130, .0722), (0, .0718)], 24, 0); k.done(plain((.1, .5, .2)), weight=.08)

def syringe(p="Jeringa", at=2.):
    """Jeringa de adrenalina: cuerpo de vidrio graduado, émbolo con su aro, aletas para los dedos y aguja."""
    part(p, at); k = Pieza(p, "Embolo", at); k.rev((0, 0, 0), UP, [(0, -.0920), (.0155, -.0920), (.0170, -.0905), (.0170, -.0862), (.0150, -.0845), (.0070, -.0835), (.0052, -.0815), (.0050, -.0360), (0, -.0360)], 22); k.done(stuff(**CHROME))
    k = Pieza(p, "Aletas", at); k.grid([[P(x, y, z) for y, z in ((-.0390, -h), (-.0330, -h), (-.0330, h), (-.0390, h))] for x, h in ((-.0215, .0035), (-.0205, .0055), (-.0130, .0085), (0, .0135), (.0130, .0085), (.0205, .0055), (.0215, .0035))]); k.rev((0, 0, 0), UP, [(.0120, -.0360), (.0134, -.0350), (.0134, -.0290), (.0122, -.0280)], 24, .0003); k.done(stuff(**dict(STEEL, rust=.05)), 30)
    k = Pieza(p, "Junta", at); k.rev((0, 0, 0), UP, [(0, -.0340), (.0095, -.0340), (.0109, -.0330), (.0109, -.0300), (.0098, -.0290), (.0098, -.0280), (.0109, -.0270), (.0109, -.0240), (.0070, -.0215), (0, -.0205)], 20, .0002); k.done(stuff(**RUBBER), weight=.8)
    k = Pieza(p, "Cono", at); k.rev((0, 0, 0), UP, [(.0125, .0455), (.0134, .0462), (.0134, .0510), (.0100, .0525), (.0076, .0535), (.0066, .0600), (.0050, .0612), (.0044, .0660), (.0022, .0680), (0, .0680)], 22, .0003); k.done(stuff(**CHROME))
    k = Pieza(p, "Aguja", at); k.rev((0, 0, 0), UP, [(0, .0660), (.00085, .0660), (.00085, .0915), (.0003, .0960), (0, .0960)], 9, 0); k.done(stuff((.7, .7, .7), .15, 1., dirt=0, edge=0), weight=1.2)
    label(p, "EtiquetaJ", at, around(.01285, .0020, .0380, -72, 72), img("adrenalina")); k = Pieza(p, "Graduacion", at)
    for i in range(12):
        w = 38 if i % 3 == 0 else 22; g = around(.01275, -.0180 + i * .0050, -.0174 + i * .0050, 110, 110 + w, 5); k.grid([[P(*q) for q in r] for r in g], False, (False, False))
    k.done(stuff((.02, .02, .02), .6, dirt=0, edge=0), weight=.4)
    k = Pieza(p + "Vidrio", "VidrioJ", at + .3); part(p + "Vidrio", at + .3); k.rev((0, 0, 0), UP, [(.0125, -.0350), (.0125, .0470)], 24, 0); k.done(plain((.6, .7, .7), .05), weight=.08)
    k = Pieza(p + "Liquido", "LiquidoJ", at + .5); part(p + "Liquido", at + .5); k.rev((0, 0, 0), UP, [(0, -.0200), (.0104, -.0200), (.0104, .0440), (.0060, .0490), (0, .0490)], 20, 0); k.done(plain((.1, .5, .2)), weight=.08)

def flare(p="Bengala", at=3.):
    """Bengala de emergencia: cartón encerado rojo y blanco, tapas negras, rascador y su etiqueta."""
    part(p, at); k = Pieza(p, "TapaBaja", at); k.rev((0, 0, 0), UP, [(0, -.1550), (.0215, -.1550), (.0235, -.1530), (.0238, -.1340), (.0228, -.1315), (.0215, -.1315)], 26); k.done(stuff(**RUBBER, relief=lambda n, co: n.op("MULTIPLY", n.op("SINE", n.op("MULTIPLY", n.op("ARCTAN2", n.op("SUBTRACT", n.xyz(co)[0], at, False), n.xyz(co)[2], False), 40, False), 0, False), .00035, False)))
    seam = lambda n, co: n.op("MULTIPLY", n.op("POWER", n.wave(n.op("ADD", n.xyz(co)[1], n.op("MULTIPLY", n.op("ARCTAN2", n.op("SUBTRACT", n.xyz(co)[0], at, False), n.xyz(co)[2], False), .0052, False), False), .0327), 24.), -.00035, False)      # la espiral del cartón
    k = Pieza(p, "CartonRojo", at); k.rev((0, 0, 0), UP, [(.0216, -.1325), (.0220, -.1320), (.0220, .0000), (.0216, .0004)], 26, .0002); k.done(stuff((.36, .022, .016), .5, dirt=.3, worn=(.62, .50, .40), edge=.0012, relief=seam))
    k = Pieza(p, "Anillos", at); [k.rev((0, -.1110 + i * .0240, 0), UP, [(.0216, -.0036), (.0229, -.0030), (.0229, .0030), (.0216, .0036)], 26, .0004) for i in range(4)]; k.done(stuff(**RUBBER), weight=.8)
    k = Pieza(p, "CartonBlanco", at); k.rev((0, 0, 0), UP, [(.0216, .0000), (.0219, .0004), (.0219, .1350), (.0214, .1354)], 26, .0002); k.done(stuff((.58, .55, .48), .6, dirt=.35, worn=(.40, .32, .24), edge=.0012, relief=seam))
    src = bpy.data.images.load(HERE_ + "/../../../Assets/_Project/Art/Textures/Proto/Label_Bengala.png"); [label(p, "EtiquetaB", at, around(.0222, .0130, .1230, a - 38, a + 38, 9), src) for a in (0, 180)]
    k = Pieza(p, "TapaAlta", at); k.rev((0, 0, 0), UP, [(.0215, .1345), (.0232, .1350), (.0240, .1370), (.0240, .1530), (.0222, .1552), (.0130, .1552)], 26); k.done(stuff(**RUBBER))
    k = Pieza(p, "Boquilla", at); k.rev((0, 0, 0), UP, [(.0140, .1520), (.0140, .1600), (.0128, .1622), (.0100, .1622), (.0092, .1590), (0, .1590)], 22, .0004); k.done(stuff(**DARK)); k = Pieza(p, "Mecha", at); k.rev((0, .1585, 0), UP, [(0, 0), (.0088, 0), (.0080, .0018), (.0030, .0030), (0, .0032)], 14, 0); k.done(stuff((.16, .045, .030), .95, dirt=.5, grain=.0006, edge=0), weight=.8)
    k = Pieza(p, "Cordel", at); k.tube([(.0236 * S_(t), -.1240 - .0008 * S_(3 * t), .0236 * C_(t)) for t in np.linspace(0, 2 * math.pi, 22)], .0011, 6, fine=1); k.tube([(.0236, -.1240, 0), (.0270, -.1330, .0040), (.0265, -.1460, .0060), (.0280, -.1560, .0050)], .0010, 6); k.done(stuff((.30, .22, .12), .9, dirt=.3), weight=.8)

def wedge(p="Cuna", at=4.):
    """Cuña de goma naranja: escalones que agarran, base negra con ranuras, hueco para colgarla y bordes mordidos."""
    part(p, at); z0, z1 = -.0800, .0800; H = lambda z: .0080 + (z - z0) / .16 * .0400
    def bite(n, co): x, y, z = n.xyz(co); return n.op("ADD", n.op("MULTIPLY", n.noise(co, 130, 0, 1), .0009, False), n.op("MULTIPLY", n.op("GREATER_THAN", n.noise(co, 55, .60, .66), .5), -.0007, False), False)
    top = []
    for i in range(12): a = z0 + .0100 + i * .0125; top += [(a, H(a) - .0008), (a + .0090, H(a + .0090) + .0014), (a + .0104, H(a + .0104) - .0008)]
    k = Pieza(p, "Goma_", at); k.plate([(z0, .0040), (z0, .0070)] + top + [(z1, H(z1)), (z1, .0040)], -.0365, .0365, .0009, 2); k.done(stuff((.46, .105, .012), .74, dirt=.42, worn=(.62, .24, .08), edge=.0016, wear=.4, relief=bite), 30)
    k = Pieza(p, "Base", at); k.plate([(z0 - .0006, .0008), (z0 - .0006, .0044), (z1 + .0006, .0044), (z1 + .0006, .0008)], -.0380, .0380, .0009, 2); [k.box((-.030 + i * .012, .0006, 0), (.0070, .0012, .1500), .0004) for i in range(6)]; k.done(stuff(**dict(RUBBER, dirt=.4)))
    k = Pieza(p, "Hueco", at); k.box((0, .0250, z1 - .0002), (.0400, .0200, .0010), .0004); k.done(stuff(**BLACK), weight=.5); k = Pieza(p, "Marco", at); [k.box(c, s, .0008) for c, s in (((0, .0362, .0802), (.0460, .0030, .0020)), ((0, .0138, .0802), (.0460, .0030, .0020)), ((-.0215, .0250, .0802), (.0030, .0240, .0020)), ((.0215, .0250, .0802), (.0030, .0240, .0020)))]; k.done(stuff((.40, .090, .012), .74, dirt=.4))

def note(p="Nota", at=5.):
    """La nota: papel de libreta doblado en tres, con el borde arrancado y una tira de cinta."""
    part(p, at); W, L = .0525, .0740; r = np.random.default_rng(3)
    def bend(x, v):                                            # v: de abajo a arriba de la hoja, en metros
        z = v; y = .0006 + .0016 * abs(S_(x * 34 + v * 12)) * .5 + .0007 * S_(v * 70 + 1)
        if v > .0250: y += (v - .0250) * .14
        if v < -.0250: y += (-.0250 - v) * .25
        return y
    xs = np.linspace(-W, W, 15); vs = np.r_[np.linspace(-L, -.0262, 8), -.0250, -.0238, np.linspace(-.0150, .0150, 6), .0238, .0250, .0262, np.linspace(.0340, L, 7)]; rows = [[(x, bend(x, v), v) for x in xs] for v in vs]; torn = [L + r.uniform(-.0016, .0016) + (.0022 if i % 2 else 0) for i in range(15)]; rows[-1] = [(x, bend(x, v), v) for x, v in zip(xs, torn)]
    label(p, "Hoja", at, rows, img("nota"), .82, dirt=.12); back = [[(x, y - .0004, z) for x, y, z in row[::-1]] for row in rows]; WEIGHT["Hoja"] = 1.5
    k = Pieza(p, "Reverso", at); k.grid([[P(*q) for q in row] for row in back], False, (False, False)); k.done(stuff((.60, .53, .40), .85, dirt=.3, edge=0), weight=.5)
    k = Pieza(p, "Cinta", at); k.grid([[P(x * C_(.10) - z * S_(.10), bend(x, .0610 + z) + .0007, .0610 + x * S_(.10) + z * C_(.10)) for x in np.linspace(-.0170, .0170, 7)] for z in (-.0060, .0060)], False, (False, False)); k.done(stuff((.50, .42, .24), .28, dirt=.25, edge=0), weight=.9)

def build(): fuse(); vial(); syringe(); flare(); wedge(); note()
def show(ang=0):
    T = Matrix.Translation; tilt = lambda a: Matrix.Rotation(rad(a), 4, "Y")
    for i, p in enumerate(("Fusible", "Vial", "Jeringa", "Bengala", "Cuna", "Nota")):
        x = (-.30, -.17, -.09, .00, .13, .28)[i]; M = T((x, 0, (.0, .02, .12, .17, .03, .10)[i])) @ (tilt((0, 8, -8, 10, 0, 0)[i])); M = M @ (Matrix.Rotation(rad(130), 4, "Z") if p == "Cuna" else Matrix.Rotation(rad(180), 4, "Z") if p in ("Vial", "Jeringa", "Bengala", "Fusible") else Matrix.Rotation(rad(62), 4, "X"))
        for q in (p, p + "Vidrio", p + "Liquido", p + "Luz"):
            if q in JO and not q.endswith("Vidrio"): SHOW[q] = M
VIEWS = dict(todas=((0, -1.3, .38), (0, 0, .13), 56), izquierda=((-.22, -.62, .24), (-.19, 0, .12), 55), derecha=((.17, -.62, .32), (.17, 0, .10), 55))

A_ = sys.argv[sys.argv.index("--") + 1:-1] if "--" in sys.argv else []
if "mirar" in A_ or "crear" in A_: clean(); build(); say("piezas", len(PIECES), "triángulos", {p: sum(len(f.vertices) - 2 for a, o, _ in PIECES if a == p for f in o.data.polygons) for p in JO})
if "mirar" in A_: show(); shoot(os.path.normpath(HERE_ + "/../../../BuildLogs/Mano").replace("\\", "/") + "/utiles", VIEWS, (1500, 900), .5)
if "crear" in A_: gpu(bpy.context.scene, 4); exec(open(HERE_ + "/../hornear.py", encoding="utf8").read()); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=HERE_ + f"/salida/{NAME.lower()}.blend", compress=True)
