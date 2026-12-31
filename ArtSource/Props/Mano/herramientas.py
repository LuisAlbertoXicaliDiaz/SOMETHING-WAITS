"""Linterna, lanzadardos, palanca, cizalla, desarmador y manivela, con una sola lámina de texturas (usuario, 2026-12-31).
blender -b --python herramientas.py -- Herramientas [mirar|crear] <carpeta de este archivo>
Mismas medidas, ejes y origen que los de antes (PrototypeAssetBuilder.Items.cs), para que las manos sigan cogiéndolos igual: lo que se empuña está en el origen y mira hacia +z."""
import sys, os; HERE_ = sys.argv[-1].replace("\\", "/"); NAME = "Herramientas"; SIZE = 2048
exec(compile(open(HERE_ + "/taller.py", encoding="utf8").read(), "taller.py", "exec"))
S_ = math.sin; C_ = math.cos; rad = math.radians

def torch(p="Linterna", at=0.):
    """Linterna de aluminio: mango moleteado, aletas para el calor, cabeza grande con reflector y aro amarillo. La tapa y la boca son las de la pila."""
    part(p, at); prof = [(0, -.1150), (.0160, -.1150), (.0210, -.1100), (.0210, -.0930), (.0186, -.0900), (.0186, .0330), (.0205, .0360), (.0205, .0420), (.0215, .0440), (.0220, .0500)]
    def knurl(n, co): x, y, z = n.xyz(co); a = n.op("MULTIPLY", n.op("ARCTAN2", n.op("SUBTRACT", x, at, False), y, False), .0186, False); m = n.op("ADD", n.band(z, -.0860, -.0220), n.band(z, -.0120, .0110)); return n.op("MULTIPLY", n.diamonds(a, n.op("MULTIPLY", z, 1.66, False), .00195, .00055), m, False)
    k = Pieza(p, "Mango", at); k.rev((0, 0, 0), (0, 0, 1), prof, 24); anod = dict(base=(.026, .028, .031), rough=.40, metal=.9, worn=(.46, .45, .43), dirt=.16, edge=.0010, wear=.3); k.done(stuff(**anod, relief=knurl))
    k = Pieza(p, "Cabeza", at); f = [(0, .0480), (.0220, .0480)]
    for i in range(4): z = .0520 + i * .0062; q = .0232 + i * .0030; f += [(q, z), (q, z + .0034), (q - .0030, z + .0036), (q - .0024, z + .0060)]
    f += [(.0350, .0780), (.0372, .0830), (.0380, .0880), (.0380, .1330), (.0366, .1362), (.0338, .1362), (.0330, .1290)]; k.rev((0, 0, 0), (0, 0, 1), f, 28, .0006); k.done(stuff(**anod))
    k = Pieza(p, "AroAmarillo", at); k.rev((0, 0, 0), (0, 0, 1), [(.0374, .1040), (.0391, .1046), (.0391, .1112), (.0374, .1118)], 28, .0004); k.done(stuff(**YELLOW))
    k = Pieza(p, "Reflector", at); k.rev((0, 0, 0), (0, 0, 1), [(.0335, .1300)] + [(.0325 * math.sqrt(t), .0985 + .0300 * t) for t in np.linspace(1, .04, 9)] + [(0, .0985)], 24, 0); k.done(stuff((.75, .75, .73), .14, 1., dirt=.06, edge=0), weight=.7)
    k = Pieza(p, "Bombilla", at); k.rev((0, 0, 0), (0, 0, 1), [(.0052, .0990), (.0052, .1030), (.0036, .1044), (.0034, .1060), (0, .1072)], 16, .0002); k.done(stuff((.80, .72, .42), .25, dirt=.05), weight=.7)
    k = Pieza(p, "Almenas", at); [k.box((.0356 * C_(rad(a)), .0356 * S_(rad(a)), .1366), (.0036, .0085, .0022), .0006, RZ(a)) for a in range(0, 360, 45)]; k.done(stuff(**anod))
    k = Pieza(p, "Boton", at); k.box((0, .0202, .0225), (.0165, .0060, .0300), .0022); k.done(stuff(**anod)); k = Pieza(p, "Goma", at); k.box((0, .0238, .0300), (.0115, .0054, .0130), .0022); [k.box((0, .0266, .0265 + i * .0024), (.0085, .0010, .0011), .0004) for i in range(4)]; k.done(stuff((.24, .020, .016), .7, dirt=.25), weight=1.4)
    k = Pieza(p, "Argolla", at); k.tube([(.0050 * C_(rad(a)), -.0208 - .0045 + .0060 * S_(rad(a)), -.1000) for a in range(0, 361, 30)], .0011, 7, fine=1); k.done(stuff(**STEEL), weight=.7)

def dart(p="Lanzadardos", at=1.):
    """Lanzadardos veterinario de CO2: cañón fino, bombona debajo, cachas de goma, cerrojo y mira de punto rojo. El cristal y el punto, en Mirilla."""
    part(p, at); q = RX(22); u = lambda y, z: (0, y * C_(rad(22)) - z * S_(rad(22)), y * S_(rad(22)) + z * C_(rad(22)))
    body = dict(base=(.058, .064, .058), rough=.52, metal=.25, worn=(.36, .35, .33), dirt=.22, edge=.0011)      # polímero y aluminio verde grisáceo
    k = Pieza(p, "Empunadura", at); rows = []
    for t, w, f, b in ((-.058, .0150, .0215, -.0235), (-.050, .0160, .0210, -.0232), (-.030, .0156, .0185, -.0212), (-.008, .0150, .0195, -.0205), (.014, .0146, .0190, -.0212), (.034, .0150, .0205, -.0235), (.052, .0158, .0240, -.0290)):
        rows.append([P(*(lambda v: (w * math.copysign(abs(C_(a)) ** .75, C_(a)), v[1], v[2]))(u(t, (f + b) / 2 + (f - b) / 2 * math.copysign(abs(S_(a)) ** .8, S_(a))))) for a in np.linspace(0, 2 * math.pi, 26, endpoint=False)])
    k.grid(rows); g = bpy.data.objects  # cachas estriadas a los lados y en el lomo
    def pebble(n, co): x, y, z = n.xyz(co); m = n.op("MULTIPLY", n.rng(n.op("ABSOLUTE", n.op("SUBTRACT", x, at, False)), .0115, .0135), n.band(y, -.044, .036)); return n.op("ADD", n.op("MULTIPLY", n.diamonds(y, z, .0024, .0005), m, False), n.op("MULTIPLY", n.op("MULTIPLY", n.wave(n.op("SUBTRACT", y, n.op("MULTIPLY", z, .4, False), False), .0090), n.op("SUBTRACT", 1., m)), .0006, False), False)
    k.done(stuff((.026, .027, .027), .78, relief=pebble, dirt=.2), 60)
    k = Pieza(p, "Talon", at); k.box(u(-.0600, -.0010), (.0330, .0060, .0470), .0018, q); k.done(stuff(**DARK))
    k = Pieza(p, "Cuerpo_", at); k.plate([(-.0600, .0620), (-.0600, .1000), (-.0540, .1055), (.0920, .1055), (.0990, .1010), (.0990, .0520), (.0800, .0505), (.0350, .0505), (.0200, .0530), (-.0300, .0560)], -.0165, .0165, .0028, 2); k.done(stuff(**body))
    k = Pieza(p, "Laterales", at)
    for s in (-1, 1): k.box((s * .0162, .0905, .0300), (.0022, .0100, .1050), .0008); k.box((s * .0162, .0640, .0620), (.0024, .0120, .0400), .0010); [k.rod((s * .0160, y, z), (s * .0182, y, z), .0032, 12) for y, z in ((.0640, .0480), (.0640, .0760), (.0990, -.0440), (.0600, .0230))]
    k.done(stuff(**DARK)); k = Pieza(p, "Cerrojo", at); k.rod((.0150, .0905, -.0150), (.0270, .0905, -.0150), .0040, 14); k.rev((.0270, .0905, -.0150), (1, 0, 0), [(.0030, 0), (.0066, .0010), (.0072, .0050), (.0060, .0085), (0, .0095)], 16); k.done(stuff(**STEEL))
    k = Pieza(p, "Camara", at); k.rev((0, .0840, 0), (0, 0, 1), [(0, -.1110), (.0165, -.1110), (.0205, -.1080), (.0205, -.1010), (.0240, -.0985), (.0250, -.0930), (.0250, -.0600), (.0225, -.0540), (0, -.0540)], 28); k.done(stuff(**DARK, relief=lambda n, co: n.op("MULTIPLY", n.op("MULTIPLY", n.wave(n.xyz(co)[2], .0036), n.band(n.xyz(co)[2], -.0920, -.0640)), .0006, False)))
    k = Pieza(p, "Bloque", at); k.plate([(.0960, .0500), (.0960, .1030), (.1250, .1030), (.1290, .0980), (.1290, .0520), (.1250, .0480), (.1000, .0480)], -.0155, .0155, .0024, 2); k.done(stuff(**DARK))
    k = Pieza(p, "Canon", at); k.rev((0, .0920, 0), (0, 0, 1), [(0, .1250), (.0118, .1250), (.0118, .1420), (.0092, .1450), (.0078, .1500), (.0074, .3660), (.0100, .3680), (.0100, .3860), (.0048, .3860), (.0048, .3560)], 22); k.done(stuff(**BLUED))
    k = Pieza(p, "AroBoca", at); k.rev((0, .0920, 0), (0, 0, 1), [(.0098, .3720), (.0104, .3724), (.0104, .3776), (.0098, .3780)], 22, .0002); k.rev((0, .0920, 0), (0, 0, 1), [(.0074, .1560), (.0081, .1564), (.0081, .1630), (.0074, .1634)], 20, .0002); k.done(stuff((.72, .20, .02), .5, dirt=.2))
    k = Pieza(p, "Anima_", at); k.rev((0, .0920, .3570), (0, 0, 1), [(0, 0), (.0047, 0), (.0047, .001), (0, .001)], 14, 0); k.done(stuff(**BLACK), weight=.4)
    k = Pieza(p, "Bombona", at); k.rev((0, .0580, 0), (0, 0, 1), [(0, .1240), (.0124, .1240), (.0126, .1300), (.0126, .2330), (.0112, .2430), (.0078, .2500), (.0050, .2525), (.0050, .2570), (0, .2570)], 24); k.done(stuff((.50, .50, .49), .3, 1., worn=(.7, .7, .7), dirt=.15))
    label(p, "EtiquetaCO2", at, [[(.01285 * S_(a), .0580 + .01285 * C_(a) * -1, z) for a in np.linspace(rad(70), rad(-70), 11) for z in (z0,)] for z0 in (.1720, .2220)], bpy.data.images.load(HERE_ + "/salida/co2.png"))
    k = Pieza(p, "Abrazadera", at); k.box((0, .0745, .1550), (.0070, .0180, .0090), .0014); k.rev((0, .0580, 0), (0, 0, 1), [(.0124, .1500), (.0140, .1504), (.0140, .1596), (.0124, .1600)], 24, .0003); k.done(stuff(**DARK))
    k = Pieza(p, "Guardamonte_", at); k.tube([(0, .0320 + .0215 * S_(rad(a)), .0500 + .0215 * C_(rad(a))) for a in range(80, -171, -25)], .0029, 10, 1.5, 2); k.done(stuff(**DARK)); k = Pieza(p, "Gatillo_", at); k.tube([(0, .0500, .0450), (0, .0420, .0470), (0, .0330, .0465), (0, .0255, .0425)], [.0032, .0032, .0028, .0022], 10, 1.2, 3); k.done(stuff(**CHROME))
    k = Pieza(p, "Carril", at); k.box((0, .1085, .0100), (.0170, .0060, .1120), .0010); [k.box((0, .1120, -.0400 + i * .0100), (.0205, .0034, .0056), .0006) for i in range(11)]; k.done(stuff(**DARK))
    k = Pieza(p, "Mira", at); k.box((0, .1200, .0180), (.0220, .0140, .0300), .0022); k.rev((0, .1420, 0), (0, 0, 1), [(.0126, .0350), (.0126, .0010), (.0140, 0), (.0160, .0010), (.0160, .0060), (.0150, .0070), (.0150, .0290), (.0160, .0300), (.0160, .0350), (.0140, .0360), (.0126, .0350)], 28, .0003, caps=False); k.rod((.0150, .1420, .0180), (.0205, .1420, .0180), .0052, 14); k.rod((0, .1560, .0180), (0, .1600, .0180), .0045, 12); k.done(stuff(**DARK))
    k = Pieza("Mirilla", "Cristal", at + .3); part("Mirilla", at + .3, (0, .1420, .0310)); k.rev((0, .1420, .0305), (0, 0, 1), [(0, 0), (.0126, 0), (.0126, .0008), (0, .0008)], 24, 0); k.done(stuff((.5, .5, .5), .1), weight=.1)

def ring(p, d, ht, hw, c):
    """Sección de la barra: achaflanada, con «right» en el plano y el ancho en y."""
    d = Vector(d).normalized(); r = Vector((0, 1, 0)).cross(d).normalized(); c = min(c, min(ht, hw) * .48); p = Vector(p); y = Vector((0, 1, 0)); return [P(*(p + r * a + y * b)) for a, b in ((ht, hw - c), (ht - c, hw), (-ht + c, hw), (-ht, hw - c), (-ht, -hw + c), (-ht + c, -hw), (ht - c, -hw), (ht, -hw + c))]
def crowbar(p="Palanca", at=2.):
    """Palanca forjada: barra octogonal roja saltada, gancho con uña partida y cola en cincel, de acero desnudo."""
    part(p, at); H, K = .0092, .0038; F = Vector((0, 0, 1)); raw = dict(STEEL, base=(.20, .195, .185), rough=.42, rust=.22, dirt=.25)
    k = Pieza(p, "Cola", at); k.grid([ring(q, d, a, b, c) for q, d, a, b, c in (((-.0365, 0, -.279), (.46, 0, .89), .0006, .0112, .0003), ((-.033, 0, -.272), (.45, 0, .89), .0018, .0116, .0006), ((-.024, 0, -.256), (.42, 0, .91), .0038, .0116, .0012), ((-.012, 0, -.236), (.32, 0, .95), .0070, .0108, .0024), ((-.002, 0, -.214), (.12, 0, .99), .0088, .0095, .0034), ((0, 0, -.194), F, H, H, K), ((0, 0, -.170), F, H, H, K))]); k.done(stuff(**raw), 25)
    k = Pieza(p, "Barra", at); k.grid([ring((0, 0, z), F, H + g, H + g, K) for z, g in ((-.1722, .0001), (-.1716, .00035), (-.10, .00035), (0, .00035), (.08, .00035), (.1470, .00035), (.1476, .0001))]); k.done(stuff(**dict(RED, wear=.9, rust=.16)), 25)
    R_ = .036; A0, A1 = math.pi, .29 * math.pi; rows = [ring((0, 0, .146), F, H, H, K), ring((0, 0, .178), F, H, H, K)]
    for i in range(1, 15):
        t = i / 14; a = A0 + (A1 - A0) * t; f = max(0, min(1, (t - .35) / .65)); f = f * f * (3 - 2 * f); rows.append(ring((R_ + R_ * C_(a), 0, .178 + R_ * S_(a)), (S_(a), 0, -C_(a)), H + (.0056 - H) * f, H + (.0155 - H) * f, K + (.0020 - K) * f))
    e = Vector((R_ + R_ * C_(A1), 0, .178 + R_ * S_(A1))); d = Vector((S_(A1), 0, -C_(A1))).normalized(); rows += [ring(e + d * .016, d, .0050, .0172, .0017), ring(e + d * .031, d, .0045, .0185, .0015)]; k = Pieza(p, "Gancho", at); k.grid(rows)
    b = e + d * .029; tip = (d + Vector((-d.z, 0, d.x)) * .04).normalized()
    for s in (-1, 1): y = Vector((0, s, 0)); k.grid([ring(b + y * .0103, d, .0045, .0080, .0015), ring(b + d * .018 + y * .0108, d, .0038, .0076, .0013), ring(b + d * .036 + tip * .004 + y * .0112, tip, .0026, .0070, .0009), ring(b + d * .036 + tip * .017 + y * .0114, tip, .0008, .0062, .0003)])
    k.done(stuff(**raw), 30)

def cutter(p="Cizalla", at=3.):
    """Cizalla de cadenas: mordazas forjadas, placas atornilladas, brazos rojos y puños de goma."""
    part(p, at); raw = dict(STEEL, base=(.24, .235, .225), rough=.4, rust=.16)
    k = Pieza(p, "Mordazas", at)
    for s in (-1, 1): k.grid([[P(s * x, y, z) for x, y in ((a, -h), (b, -h), (b, h), (a, h))] for z, a, b, h in ((.124, .0010, .0150, .0068), (.146, .0008, .0190, .0070), (.166, .0008, .0200, .0070), (.180, .0030, .0185, .0068), (.194, .0022, .0140, .0060), (.206, .0008, .0082, .0044), (.211, .0008, .0045, .0030))])
    k.done(stuff(**raw), 25); k = Pieza(p, "Filos", at); [k.box((s * .0016, 0, .1900), (.0026, .0070, .0300), .0008, RY(s * -4)) for s in (-1, 1)]; k.done(stuff(**CHROME))
    k = Pieza(p, "Placas", at)
    for y in (-.0092, .0092): k.plate([(.0840, -1), (.0840, 1), (.1540, 1), (.1540, -1)], 0, .001, 0) if False else k.box((0, y, .1210), (.0420, .0036, .0700), .0014)
    k.done(stuff(**DARK)); k = Pieza(p, "Tornillos_", at)
    for z in (.0960, .1210, .1460):
        for x in (-.0130, .0130): [k.rod((x, s * .0106, z), (x, s * .0142, z), .0046, 6, .0005) for s in (-1, 1)]; k.rod((x, -.0156, z), (x, .0156, z), .0026, 10, .0003)
    k.rod((-.0190, 0, .0800), (.0190, 0, .0800), .0028, 10); k.rod((.0190, 0, .0800), (.0236, 0, .0800), .0055, 6, .0006); k.done(stuff(**CHROME))
    k = Pieza(p, "Horquillas", at); [k.box((s * .0152, 0, .0690), (.0236, .0232, .0300), .0024, RY(s * 5)) for s in (-1, 1)]; k.done(stuff(**DARK))
    k = Pieza(p, "Brazos", at); [k.tube([(s * .0125, 0, .0880), (s * .0170, 0, .0500), (s * .0250, 0, .0000), (s * .0380, 0, -.0850), (s * .0480, 0, -.1600), (s * .0520, 0, -.2300), (s * .0540, 0, -.2960)], .0104, 14, fine=2) for s in (-1, 1)]; k.done(stuff(**dict(RED, wear=.7)))
    k = Pieza(p, "Punos", at)
    for s in (-1, 1):
        a = Vector((s * .0482, 0, -.1640)); d = (Vector((s * .0540, 0, -.3000)) - a).normalized(); f = [(.0100, 0), (.0138, 0), (.0150, .004)]
        for i in range(9): h = .012 + i * .013; f += [(.0149, h - .0045), (.0162, h - .0015), (.0162, h + .0015), (.0149, h + .0045)]
        k.rev(a, d, f + [(.0158, .128), (.0170, .133), (.0166, .139), (.0120, .143), (0, .144)], 14, .0003)
    k.done(stuff(**RUBBER)); k = Pieza(p, "Virolas", at); [k.rod(Vector((s * .0476, 0, -.1570)), Vector((s * .0482, 0, -.1640)), .0152, 20, .0008) for s in (-1, 1)]; k.done(stuff(**YELLOW))

def driver(p="Desarmador", at=4.):
    """Desarmador de estrella: mango azul con canales y tiras amarillas, collarín hexagonal, varilla y punta imantada."""
    part(p, at); prof = [(-.1050, .0040), (-.1042, .0085), (-.0970, .0140), (-.0870, .0170), (-.0730, .0178), (-.0570, .0171), (-.0410, .0145), (-.0270, .0119), (-.0150, .0126), (-.0060, .0142)]; rows = []
    z = np.array([q[0] for q in prof]); w = np.array([q[1] for q in prof])
    for zz in np.linspace(-.1050, -.0060, 34):
        r = np.interp(zz, z, w); f = max(0, min(1, min((zz + .098) / .012, (-.030 - zz) / .012))); rows.append([P((r - .0011 * f * max(0, C_(6 * a)) ** 2) * S_(a), (r - .0011 * f * max(0, C_(6 * a)) ** 2) * C_(a), zz) for a in np.linspace(0, 2 * math.pi, 48, endpoint=False)])
    k = Pieza(p, "MangoAzul", at); k.grid(rows); blue = dict(base=(.018, .060, .230), rough=.38, dirt=.2, worn=(.10, .18, .42), edge=.0012, wear=.2)
    def bars(n, co, c): x, y, zz = n.xyz(co); return n.mix(c, (.60, .36, .03), n.op("MULTIPLY", n.op("LESS_THAN", n.op("ABSOLUTE", y), .0050), n.op("MULTIPLY", n.op("GREATER_THAN", zz, -.0960), n.op("LESS_THAN", zz, -.0330))))
    k.done(stuff(**blue, tint=bars), 60)
    k = Pieza(p, "Collarin", at); k.rev((0, 0, 0), (0, 0, 1), [(0, -.0070), (.0140, -.0070), (.0182, -.0020), (.0182, .0150), (.0145, .0200), (.0062, .0200), (0, .0200)], 6, .0010); k.done(stuff(**blue), 25)
    k = Pieza(p, "Varilla", at); k.rod((0, 0, .0180), (0, 0, .1745), .0037, 18); k.done(stuff(**CHROME)); k = Pieza(p, "Punta", at); rows = []
    for zz, r, c in ((.1735, .0037, 0), (.1790, .0037, 0), (.1830, .0036, .35), (.1900, .0026, .7), (.1960, .0014, .75), (.1980, .0006, .6)): rows.append([P(r * (1 - c * (.5 - .5 * C_(4 * a))) * C_(a), r * (1 - c * (.5 - .5 * C_(4 * a))) * S_(a), zz) for a in np.linspace(0, 2 * math.pi, 32, endpoint=False)])
    k.grid(rows); k.done(stuff((.030, .030, .032), .42, .9, worn=(.4, .39, .37), edge=.0006, dirt=.1), 50, 1.5)
    k = Pieza(p, "Ojal", at); [k.rev((s * .0168, 0, -.0880), (s, 0, 0), [(0, -.0020), (.0032, -.0020), (.0032, .0002), (.0042, .0004), (.0046, -.0006)], 16, 0) for s in (-1, 1)]; k.done(stuff(**BLACK), weight=.7)

def crank(p="Manivela", at=5.):
    """Manivela de persiana: boca cuadrada, barra con collarín, brazo plano soldado y puño que gira."""
    part(p, at); raw = dict(STEEL, base=(.23, .225, .215), rough=.45, rust=.34, dirt=.3)
    k = Pieza(p, "Boca_", at); [k.box(c, s, .0014) for c, s in (((0, .0095, .214), (.024, .0050, .036)), ((0, -.0095, .214), (.024, .0050, .036)), ((.0095, 0, .214), (.0050, .0150, .036)), ((-.0095, 0, .214), (.0050, .0150, .036)))]; k.box((0, 0, .1965), (.0230, .0230, .0050), .0014); k.done(stuff(**dict(DARK, rust=.25)))
    k = Pieza(p, "Pasador", at); k.rod((0, -.0145, .2050), (0, .0145, .2050), .0033, 12); k.done(stuff(**CHROME)); k = Pieza(p, "Eje", at); k.rod((0, 0, .0080), (0, 0, .1960), .0085, 18); k.rev((0, 0, 0), (0, 0, 1), [(.0084, .1800), (.0125, .1800), (.0132, .1830), (.0132, .1900), (.0112, .1945), (.0084, .1950)], 20); k.done(stuff(**raw))
    k = Pieza(p, "Brazo", at); k.plate([(-.0120, -.0050), (-.0120, .0050), (.0120, .0050), (.0120, -.0050)], .0020, .1660, .0022, 2); k.box((.0040, 0, .0020), (.0270, .0220, .0260), .0036); k.done(stuff(**raw))
    k = Pieza(p, "Soldadura", at); r = np.random.default_rng(2)
    for z0, x in ((-.0110, .0185), (.0120, .0020)):
        for i in range(9): t = i / 8; c = (x + (.0010 if z0 < 0 else .012 * t) + r.uniform(-.0004, .0004), .0062, (z0 + .022 * t) if z0 < 0 else z0 + .0030); k.rev(c, (0, 1, 0), [(0, -.0022), (.0026, -.0010), (.0027, .0004), (.0016, .0015), (0, .0019)], 6, 0)
    k.done(stuff((.12, .115, .11), .5, .9, rust=.4), weight=.8)
    k = Pieza(p, "Arandela", at); k.rod((.155, 0, .0060), (.155, 0, -.0100), .0110, 18, .0008); k.rod((.155, 0, .0060), (.155, 0, .0110), .0072, 6, .0006); k.done(stuff(**CHROME)); f = [(0, .0100), (.0118, .0100), (.0136, .0116)]
    for i in range(8): h = .0190 + i * .0110; f += [(.0139, h - .0040), (.0152, h - .0014), (.0152, h + .0014), (.0139, h + .0040)]
    k = Pieza(p, "Puno", at); k.rev((.155, 0, 0), (0, 0, -1), f + [(.0142, .1040), (.0120, .1062), (0, .1066)], 14, .0003); k.done(stuff(**RUBBER)); k = Pieza(p, "TuercaPuno", at); k.rod((.155, 0, -.1060), (.155, 0, -.1120), .0074, 6, .0006); k.done(stuff(**CHROME))

def build(): torch(); dart(); crowbar(); cutter(); driver(); crank()
def show(ang=0):
    T = Matrix.Translation; I = Matrix.Identity(4)
    SHOW.update(Linterna=T((-.52, -.10, .10)), Lanzadardos=T((-.32, -.12, .02)), Mirilla=T((-.32, -.12, .02)) @ T(P(0, .1420, .0310)), Palanca=T((-.10, .02, .05)) @ RZ(-90).to_4x4() @ I, Cizalla=T((.13, .08, .05)) @ RZ(90).to_4x4(), Desarmador=T((.30, .0, .06)), Manivela=T((.38, -.06, .06)) @ RZ(20).to_4x4())
    for p, a in (("Linterna", 28), ("Lanzadardos", 78), ("Palanca", 90), ("Cizalla", 90), ("Desarmador", 90), ("Manivela", 60)): SHOW[p] = T(((-.62, -.34, -.10, .12, .32, .44)[("Linterna", "Lanzadardos", "Palanca", "Cizalla", "Desarmador", "Manivela").index(p)], 0, .0)) @ Matrix.Rotation(rad(90 if p != "Lanzadardos" else 0), 4, "X") @ (Matrix.Rotation(rad(35), 4, "Z") if p == "Linterna" else I)
    SHOW["Lanzadardos"] = T((-.36, .05, -.02)) @ Matrix.Rotation(rad(200), 4, "Z"); SHOW["Mirilla"] = SHOW["Lanzadardos"] @ T(P(0, .1420, .0310))
VIEWS = dict(todas=((0, -2.2, .55), (-.07, 0, .02), 62), izquierda=((-.35, -.85, .40), (-.42, 0, .02), 50), centro=((.02, -.80, .30), (.01, 0, .02), 50), derecha=((.42, -.72, .28), (.42, 0, .04), 50))

A_ = sys.argv[sys.argv.index("--") + 1:-1] if "--" in sys.argv else []
if "mirar" in A_ or "crear" in A_: clean(); build(); say("piezas", len(PIECES), "triángulos", {p: sum(len(f.vertices) - 2 for a, o, _ in PIECES if a == p for f in o.data.polygons) for p in JO})
if "mirar" in A_: show(); shoot(os.path.normpath(HERE_ + "/../../../BuildLogs/Mano").replace("\\", "/") + "/herramientas", VIEWS, (1500, 900), .7)
if "crear" in A_: gpu(bpy.context.scene, 4); exec(open(HERE_ + "/../hornear.py", encoding="utf8").read()); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=HERE_ + f"/salida/{NAME.lower()}.blend", compress=True)
