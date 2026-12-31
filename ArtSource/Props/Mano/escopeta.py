"""La escopeta de dos cañones superpuestos que se abre para recargar, y su cartucho (usuario, 2026-12-30: modelo propio, sus dos imágenes solo de referencia).
blender -b --python escopeta.py -- Escopeta [mirar|crear] <carpeta de este archivo>     «mirar» saca fotos en BuildLogs; «crear», lo que usa el juego.
Partes: Cuerpo (origen en el centro del puño), Canones (origen en la bisagra), Palanca (origen en su eje, encima) y Cartucho (de pie, la base en el origen)."""
import sys, os; HERE_ = sys.argv[-1].replace("\\", "/"); NAME = "Escopeta"; SIZE = 2048
exec(compile(open(HERE_ + "/taller.py", encoding="utf8").read(), "taller.py", "exec"))
HAND, HINGE, LEVER = (0, .022, -.018), (0, .0575, .1660), (0, .1165, .0760)
TOP, LOW, X1, X2, X3 = .0985, .0735, 1., 1.4, 1.8          # alturas de los cañones y sitio de cada parte al hornear

def build():
    part("Cuerpo", 0, HAND); part("Canones", X1, HINGE); part("Palanca", X2, LEVER); part("Cartucho", X3)
    # ---- Culata de nogal, con empuñadura de pistola y rayado
    def checks(n, co):
        x, y, z = n.xyz(co); m = n.op("MULTIPLY", n.op("MULTIPLY", n.band(z, -.050, .006), n.band(y, -.014, .066)), n.rng(n.op("ABSOLUTE", x), .0125, .0140)); return n.op("MULTIPLY", n.diamonds(y, z, .0020, .00035), m, False)
    k = Pieza("Cuerpo", "Culata"); k.loft([(.0490, .1100, .0480, .0190, 3.4), (.0340, .1090, .0425, .0186, 2.9), (.0160, .1052, .0290, .0180, 2.6), (-.0020, .1000, .0105, .0176, 2.5), (-.0200, .0950, -.0085, .0178, 2.4), (-.0360, .0918, -.0215, .0182, 2.4), (-.0500, .0903, -.0245, .0183, 2.4), (-.0640, .0900, -.0155, .0180, 2.4), (-.0780, .0905, .0000, .0177, 2.4), (-.0960, .0918, .0125, .0178, 2.4),
            (-.1300, .0935, .0165, .0190, 2.4), (-.1850, .0920, .0040, .0208, 2.4), (-.2500, .0880, -.0165, .0220, 2.5), (-.3200, .0830, -.0400, .0224, 2.6)], 28, fine=3); k.done(wood(checks), 60)
    k = Pieza("Cuerpo", "Cantonera"); k.loft([(-.3195, .0834, -.0404, .0227, 2.7), (-.3230, .0833, -.0410, .0229, 2.7), (-.3420, .0810, -.0440, .0227, 2.7), (-.3455, .0775, -.0410, .0195, 2.6)], 28, fine=3)
    k.done(stuff(**RUBBER, relief=lambda n, co: n.op("MULTIPLY", n.wave(n.xyz(co)[2], .0046), .0007, False)), 60)
    k = Pieza("Cuerpo", "FiloCantonera"); k.loft([(-.3182, .0836, -.0404, .0228, 2.7), (-.3196, .0836, -.0406, .0229, 2.7)], 28, fine=1); k.done(stuff((.55, .52, .44), .4), 40, .6)
    # ---- Báscula: bloque trasero, dos costados y el fondo, abierta por arriba para que bajen los cañones
    pic = bpy.data.images.load(HERE_ + "/salida/grabado.png")
    def engrave(n, co): x, y, z = n.xyz(co); return n.op("MULTIPLY", n.op("MULTIPLY", n.op("SUBTRACT", n.picture(z, y, (.0530, .1720, .0500, .0860), pic), 1., False), n.rng(n.op("ABSOLUTE", x), .0198, .0204), False), .00050, False)
    def inked(n, co, c): x, y, z = n.xyz(co); return n.mix(c, (.035, .030, .024), n.op("MULTIPLY", n.op("SUBTRACT", 1., n.picture(z, y, (.0530, .1720, .0500, .0860), pic)), n.op("MULTIPLY", n.rng(n.op("ABSOLUTE", x), .0198, .0204), .75)))
    case = dict(STEEL, base=(.27, .255, .235), rough=.36, dirt=.18, rust=.08)
    k = Pieza("Cuerpo", "Bascula"); k.plate([(.0465, .0480), (.0465, .1090), (.0560, .1140), (.0720, .1165), (.1090, .1165), (.1120, .1150), (.1120, .0980), (.1165, .0915), (.1250, .0885), (.1740, .0865), (.1790, .0820), (.1790, .0520), (.1740, .0455), (.0520, .0455)], -.0210, .0210, .0032, 3, [((0, .1010, .1630), (.0330, .1010, .1020))])
    for s in (-1, 1): k.rod((s * .0205, HINGE[1], HINGE[2]), (s * .0222, HINGE[1], HINGE[2]), .0054, 22)
    k.done(stuff(**case, relief=engrave, tint=inked))
    k = Pieza("Cuerpo", "CaraCierre"); [k.rod((0, y, .1112), (0, y, .1130), .0112, 26, .0003) for y in (TOP - .002, LOW + .001)]; k.box((0, .0865, .1122), (.030, .056, .0016), .0004); k.done(stuff(**dict(STEEL, dirt=.45)))
    k = Pieza("Cuerpo", "Percutores"); [k.rod((0, y, .1124), (0, y, .1137), .0016, 10, .0002) for y in (TOP - .002, LOW + .001)]; k.done(stuff(**BLACK))
    # ---- Guardamonte y gatillo
    k = Pieza("Cuerpo", "Guardamonte"); g = [(0, .0470, .1080), (0, .0410, .1070), (0, .0320, .1040), (0, .0240, .0970), (0, .0195, .0870), (0, .0185, .0750), (0, .0195, .0620), (0, .0225, .0500), (0, .0260, .0380), (0, .0270, .0290), (0, .0235, .0190), (0, .0150, .0110)]; k.tube(g, [.0034, .0030, .0028, .0028, .0029, .0030, .0030, .0029, .0028, .0028, .0026, .0022], 12, 1.9); k.done(stuff(**BLUED))
    k = Pieza("Cuerpo", "Gatillo"); k.tube([(0, .0480, .0700), (0, .0410, .0705), (0, .0350, .0690), (0, .0295, .0655), (0, .0262, .0610)], [.0034, .0034, .0032, .0030, .0024], 12, 1.25); k.done(stuff(**CHROME))
    k = Pieza("Cuerpo", "Seguro"); k.box((0, .1085, .0190), (.0085, .0045, .0150), .0016, RX(-15)); [k.box((0, .1108 - .00093 * i, .0245 - i * .0035), (.0072, .0014, .0014), .0004, RX(-15)) for i in range(4)]; k.done(stuff(**BLUED))
    # ---- Palanca de apertura
    k = Pieza("Palanca", "Pestillo", X2); k.rev((0, .1150, .0760), (0, 1, 0), [(0, 0), (.0085, 0), (.0085, .0030), (.0060, .0046), (0, .0050)], 24)
    k.tube([(0, .1183, .0740), (0, .1184, .0640), (.0008, .1180, .0540), (.0026, .1176, .0460), (.0048, .1180, .0400), (.0056, .1182, .0370)], [.0042, .0034, .0032, .0042, .0048, .0030], 14, .55); k.done(stuff(**BLUED, relief=lambda n, co: n.op("MULTIPLY", n.op("MULTIPLY", n.wave(n.xyz(co)[2], .0017), n.band(n.xyz(co)[2], .037, .048)), .0003, False)))
    # ---- Cañones: dos tubos huecos, bloque de cierre, banda ventilada, punto de mira
    k = Pieza("Canones", "Tubos", X1)
    for y in (TOP, LOW): k.rev((0, y, .1145), (0, 0, 1), [(.0104, .020), (.0104, 0), (.0136, 0), (.0136, .060), (.0126, .110), (.0117, .200), (.0114, .4155), (.0118, .4200), (.0118, .4450), (.0094, .4450), (.0094, .4000)], 28, .0006)
    for s in (-1, 1): k.box((s * .0052, (TOP + LOW) / 2, .3700), (.0030, .0070, .3700), .0008)          # solera lateral entre los dos
    k.done(stuff(**BLUED))
    k = Pieza("Canones", "Anima", X1)
    for y in (TOP, LOW): k.rev((0, y, .1345), (0, 0, 1), [(0, 0), (.0104, 0), (.0104, .001), (.0100, .003), (0, .003)], 24, 0); k.rev((0, y, .5145), (0, 0, 1), [(0, 0), (.00945, 0), (.00945, .002), (0, .002)], 24, 0)
    k.done(stuff(**BLACK), weight=.4)
    k = Pieza("Canones", "Monobloque", X1); k.box((0, .0670, .1480), (.0322, .0195, .0660), .0016)
    for s in (-1, 1): k.box((s * .0135, .0850, .1480), (.0052, .0300, .0660), .0014)
    k.box((0, .0590, .1690), (.0140, .0130, .0200), .0020); k.done(stuff(**dict(STEEL, dirt=.35)))
    k = Pieza("Canones", "Extractor", X1); k.box((0, .0860, .1142), (.0060, .0100, .0020), .0004); [k.box((s * .0118, .0865, .1142), (.0060, .0052, .0020), .0004) for s in (-1, 1)]; k.done(stuff(**CHROME))
    k = Pieza("Canones", "Banda", X1); k.box((0, .1158, .3370), (.0080, .0022, .4440), .0004); [k.box((0, .1128, .1200 + i * .0268), (.0052, .0050, .0085), .0008) for i in range(17)]
    k.done(stuff(**dict(BLUED, rough=.5), relief=lambda n, co: n.op("MULTIPLY", n.op("MULTIPLY", n.wave(n.xyz(co)[2], .0016), n.rng(n.xyz(co)[1], .1164, .1167)), .0002, False)))
    k = Pieza("Canones", "PuntoMira", X1); k.rod((0, .1165, .5525), (0, .1185, .5525), .0014, 12); k.rev((0, .1196, .5525), (0, 1, 0), [(0, -.0018), (.0013, -.0013), (.0018, 0), (.0013, .0013), (0, .0018)], 14, 0); k.done(stuff(**BRASS), weight=2)
    # ---- Guardamanos de nogal
    def grip(n, co): x, y, z = n.xyz(co); m = n.op("MULTIPLY", n.band(z, .235, .355), n.band(y, .046, .078)); return n.op("MULTIPLY", n.diamonds(y, z, .0022, .00045), m, False)
    k = Pieza("Canones", "Guardamanos", X1); k.loft([(.1860, .0800, .0480, .0190, 3.2), (.1900, .0812, .0465, .0202, 3.2), (.2200, .0815, .0445, .0212, 2.9), (.2900, .0812, .0445, .0216, 2.8), (.3500, .0800, .0460, .0208, 2.8), (.3830, .0790, .0490, .0190, 2.7), (.4000, .0775, .0540, .0165, 2.5), (.4070, .0740, .0600, .0125, 2.3)], 26, fine=3); k.done(wood(grip), 60)
    k = Pieza("Canones", "Herraje", X1); k.box((0, .0640, .1845), (.0400, .0340, .0050), .0014); k.rod((0, .0452, .3000), (0, .0436, .3000), .0048, 18); k.done(stuff(**case))
    # ---- Cartucho del 12: vaina roja estriada, culote de latón y cierre en estrella
    k = Pieza("Cartucho", "Vaina", X3); k.rev((0, .0145, 0), (0, 1, 0), [(0, 0), (.0100, 0), (.0101, .0010), (.0101, .0490), (.0098, .0520), (.0084, .0535), (.0066, .0528), (.0050, .0505), (0, .0500)], 20)
    def ribs(n, co):
        x, y, z = n.xyz(co); a = n.op("ARCTAN2", n.op("SUBTRACT", x, X3, False), z, False); return n.op("ADD", n.op("MULTIPLY", n.op("MULTIPLY", n.op("SINE", n.op("MULTIPLY", a, 36, False), 0, False), n.band(y, .020, .058)), .00012, False), n.op("MULTIPLY", n.op("MULTIPLY", n.op("COSINE", n.op("MULTIPLY", a, 6, False), 0, False), n.rng(y, .0640, .0655)), .0006, False), False)
    k.done(stuff((.42, .018, .014), .34, relief=ribs, dirt=.12, worn=(.55, .10, .08), edge=.0006, wear=.1), weight=1.3)
    k = Pieza("Cartucho", "Culote", X3); k.rev((0, 0, 0), (0, 1, 0), [(0, .0006), (.0030, .0006), (.0032, 0), (.0110, 0), (.0110, .0016), (.0103, .0024), (.0103, .0152), (.0100, .0158), (0, .0158)], 20, .0003); k.done(stuff(**BRASS), weight=1.3)
    k = Pieza("Cartucho", "Piston", X3); k.rev((0, 0, 0), (0, 1, 0), [(0, -.0001), (.0026, -.0001), (.0028, .0003), (0, .0008)], 12, 0); k.done(stuff((.55, .25, .14), .3, 1.), weight=1.5)

def show(ang=0.):
    """Cerrada, o abierta «ang» grados con los dos cartuchos en su sitio y otros dos al lado."""
    T = Matrix.Translation; h, g, l = P(*HAND), P(*HINGE), P(*LEVER); turn = T(g) @ RX(ang).to_4x4(); up = Matrix.Rotation(math.radians(90), 4, "X")
    SHOW.update(Cuerpo=T(h), Canones=turn, Palanca=T(l) @ RY(28 if ang else 0).to_4x4()); lie = Matrix.Rotation(math.radians(-90), 4, "X")
    SHOW["Cartucho"] = ([turn @ T(-g) @ T(P(0, y, .1125 - ang * .0006)) @ lie for y in (TOP, LOW)] if ang else []) + [T((.16, .02, -.05)), T((.19, .035, -.05))]

A_ = sys.argv[sys.argv.index("--") + 1:-1] if "--" in sys.argv else []
if "mirar" in A_ or "crear" in A_:
    clean(); build(); say("piezas", len(PIECES), "triángulos", {p: sum(len(f.vertices) - 2 for a, o, _ in PIECES if a == p for f in o.data.polygons) for p in JO})
    OUT = os.path.normpath(HERE_ + "/../../../BuildLogs/Mano").replace("\\", "/") + "/escopeta"
if "mirar" in A_:
    show(0); shoot(OUT, dict(lado=((-1.62, .11, .14), (0, .11, .05), 55), tres=((-.95, .95, .45), (0, .12, .04), 55), cerca=((-.36, -.06, .22), (0, .04, .06), 50)))
    [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o.name.startswith(("V_", "Luz", "c"))]; show(38); shoot(OUT, dict(abierta=((-1.15, -.45, .50), (0, .09, .03), 55), recamara=((-.20, -.20, .34), (0, .12, .09), 50)))
if "crear" in A_:
    gpu(bpy.context.scene, 4); exec(open(HERE_ + "/../hornear.py", encoding="utf8").read()); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=HERE_ + f"/salida/{NAME.lower()}.blend", compress=True)
