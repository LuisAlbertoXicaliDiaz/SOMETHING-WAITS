"""Lo impreso en las seis tarjetas de la Instalación 04: color, relieve y brillo de cada una, dibujado a 4 veces su tamaño.
python impresion.py [carpeta/ de salida] [Tarjeta…]    Deja <Tarjeta>_color.png, _normal.png y _mask.png (R metal, G sombra, A brillo), 1024 × 1024.
El reparto de la hoja lo comparte tarjetas.py: cara 500 × 792 en (6, 6), dorso en (518, 6) y tres franjas de materiales debajo (desde y = 806)."""
import sys, os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.normpath(HERE + "/../../..")
OUT = sys.argv[1] if len(sys.argv) > 1 and "/" in sys.argv[1] else ROOT + "/Assets/_Project/Art/Models"
W, H, K, SIZE = 500, 792, 4, 1024          # 54 × 85,6 mm a 9,26 puntos por milímetro
FACE, BACK, STRIPS = (6, 6), (518, 6), 806
F = "C:/Windows/Fonts/"


def font(size, weight=600, width=100):
    f = ImageFont.truetype(F + "bahnschrift.ttf", int(size * K)); f.set_variation_by_axes([weight, width]); return f
def mono(size): return ImageFont.truetype(F + "consolab.ttf", int(size * K))
def pen(size): return ImageFont.truetype(F + "segoepr.ttf", int(size * K))


def noise(w, h, cell, seed, octaves=4):
    """Manchas; la malla va girada para que en los cantos no se note su paso."""
    n = int(math.hypot(w, h)) + 2; a = lattice(n, n, cell, seed, octaves); i = Image.fromarray(a).rotate(33, Image.BILINEAR); x, y = (n - w) // 2, (n - h) // 2; return np.asarray(i.crop((x, y, x + w, y + h)))


def lattice(w, h, cell, seed, octaves):
    r = np.random.default_rng(seed); out = np.zeros((h, w), np.float32); a = 1.; tot = 0
    for o in range(octaves):
        c = max(1, cell / 2 ** o); g = r.random((int(h / c) + 3, int(w / c) + 3)).astype(np.float32)
        out += a * np.asarray(Image.fromarray(g).resize((w, h), Image.BICUBIC)); tot += a; a *= .55
    return out / tot
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


class Sheet:
    """Una cara: color, altura (0,5 = liso), metal y brillo."""
    def __init__(s, base, gloss=.62):
        s.c = Image.new("RGB", (W * K, H * K), base); s.h = Image.new("L", s.c.size, 128); s.m = Image.new("L", s.c.size, 0); s.g = Image.new("L", s.c.size, int(gloss * 255))
        s.d, s.dh, s.dm, s.dg = (ImageDraw.Draw(x) for x in (s.c, s.h, s.m, s.g))
    def box(s, x, y, w, h, col=None, r=0, height=None, metal=None, gloss=None):
        b = [x * K, y * K, (x + w) * K - 1, (y + h) * K - 1]
        for d, v in ((s.d, col), (s.dh, height), (s.dm, metal), (s.dg, gloss)):
            if v is not None: d.rounded_rectangle(b, r * K, v)
    def text(s, x, y, t, f, col, anchor="la", height=None, gloss=None, gap=0):
        if gap:
            total = sum(f.getlength(c) for c in t) + gap * K * (len(t) - 1); cx = x * K - (total if anchor[0] == "r" else total / 2 if anchor[0] == "m" else 0)
            for c in t:
                for d, v in ((s.d, col), (s.dh, height), (s.dg, gloss)):
                    if v is not None: d.text((cx, y * K), c, v, f, "l" + anchor[1])
                cx += f.getlength(c) + gap * K
            return
        for d, v in ((s.d, col), (s.dh, height), (s.dg, gloss)):
            if v is not None: d.text((x * K, y * K), t, v, f, anchor)
    def line(s, p, col, w=1): s.d.line([(a * K, b * K) for a, b in p], col, max(1, int(w * K)), "curve")
    def arc(s, x, y, r, a, b, col, w): s.d.arc([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], a, b, col, int(w * K))
    def ring(s, x, y, r, col, w): s.arc(x, y, r, 0, 360, col, w)
    def disc(s, x, y, r, col): s.d.ellipse([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], col)
    def blend(s, layer, alpha): s.c.paste(Image.composite(layer, s.c, alpha)); 
    def multiply(s, layer): s.c.paste(ImageChops.multiply(s.c, layer))


def mix(a, b, t): return tuple(int(x + (y - x) * t) for x, y in zip(a, b))


def emblem(s, x, y, r, col, bg):
    """El sello de la Instalación 04: un ojo de cerradura dentro de tres anillos cortados, como los tanques vistos desde arriba."""
    s.ring(x, y, r, col, r * .09)
    for k in range(3): s.arc(x, y, r * .78, -80 + k * 120, 10 + k * 120, col, r * .13)
    s.ring(x, y, r * .50, col, r * .07); s.disc(x, y - r * .10, r * .17, col)
    s.d.polygon([((x + a * r) * K, (y + b * r) * K) for a, b in ((-.07, -.05), (.07, -.05), (.14, .30), (-.14, .30))], col)


def guilloche(s, col, seed, box, kind):
    """Trama de seguridad: líneas finas entrelazadas; cada tarjeta lleva la suya."""
    x0, y0, w, h = box; layer = Image.new("L", s.c.size, 0); d = ImageDraw.Draw(layer); r = np.random.default_rng(seed)
    if kind == "ondas":
        for k in range(46):
            p = [((x0 + w * t) * K, (y0 + h * (k / 45) + 15 * math.sin(t * 7 + k * .21) + 8 * math.sin(t * 17 - k * .33)) * K) for t in np.linspace(-.02, 1.02, 160)]; d.line(p, 255, int(.7 * K))
    elif kind == "roseta":
        for k in range(30):
            p = []
            for t in np.linspace(0, 2 * math.pi, 420): q = (60 + k * 13) * (1 + .13 * math.sin(9 * t + k * .19)); p.append(((x0 + w * .5 + q * math.cos(t)) * K, (y0 + h * .5 + q * math.sin(t)) * K))
            d.line(p, 255, int(.7 * K))
    elif kind == "hexagonos":
        a = 19
        for j in range(-1, int(h / (a * 1.5)) + 2):
            for i in range(-1, int(w / (a * 1.732)) + 2):
                cx = x0 + (i + .5 * (j & 1)) * a * 1.732; cy = y0 + j * a * 1.5
                d.polygon([((cx + a * .93 * math.sin(t)) * K, (cy + a * .93 * math.cos(t)) * K) for t in np.arange(6) * math.pi / 3], None, 255, int(.9 * K))
    elif kind == "curvas":
        z = noise(260, 412, 90, seed, 3); z = (z - z.min()) / (z.max() - z.min()) * 17; f = np.asarray(Image.fromarray(z).resize(s.c.size, Image.BICUBIC)); e = np.abs(f - np.round(f)); gy, gx = np.gradient(f); e = e / (np.hypot(gx, gy) + 1e-5)
        layer = Image.fromarray(np.uint8(np.clip(1.7 * K / 4 * 1.0 + .9 - e, 0, 1) * 255)); d = None
    elif kind == "diagonal":
        for k in range(-60, 110): d.line([((x0 + k * 13) * K, y0 * K), ((x0 + k * 13 + h * .62) * K, (y0 + h) * K)], 255 if k % 4 else 110, int((.8 if k % 4 else 3.2) * K))
    elif kind == "circuito":
        for k in range(120):
            x, y = r.integers(0, int(w / 14)) * 14 + x0, r.integers(0, int(h / 14)) * 14 + y0; p = [(x * K, y * K)]
            for _ in range(r.integers(2, 6)): dx, dy = ((14, 0), (-14, 0), (0, 14), (14, 14), (0, -14))[r.integers(5)]; n = r.integers(1, 5); x += dx * n; y += dy * n; p.append((x * K, y * K))
            d.line(p, 255, int(.9 * K)); q = p[-1]; d.ellipse([q[0] - 2.4 * K, q[1] - 2.4 * K, q[0] + 2.4 * K, q[1] + 2.4 * K], 255)
    m = Image.new("L", s.c.size, 0); ImageDraw.Draw(m).rectangle([x0 * K, y0 * K, (x0 + w) * K, (y0 + h) * K], 255)
    s.blend(Image.new("RGB", s.c.size, col), ImageChops.multiply(layer, m))


def chip(s, x, y, w=112, h=88):
    """Contactos dorados con sus ocho pistas, a ras del plástico."""
    s.box(x - 2, y - 2, w + 4, h + 4, (70, 52, 20), 15, height=96); s.box(x, y, w, h, (206, 164, 84), 13, height=140, metal=255, gloss=176)
    cut = (96, 70, 28); cx, cy = x + w / 2, y + h / 2
    for a in (.25, .5, .75):
        for u, v in ((x, cx - 17), (cx + 17, x + w)): s.line([(u, y + h * a), (v, y + h * a)], cut, 1.7); s.dh.line([(u * K, (y + h * a) * K), (v * K, (y + h * a) * K)], 104, int(1.7 * K))
    for u in (cx - 17, cx + 17):
        s.line([(u, y), (u, y + h * .25)], cut, 1.7); s.line([(u, y + h * .75), (u, y + h)], cut, 1.7)
    s.d.rounded_rectangle([(cx - 17) * K, (y + h * .25) * K, (cx + 17) * K, (y + h * .75) * K], 7 * K, (216, 176, 96), cut, int(1.7 * K)); s.dh.rounded_rectangle([(cx - 17) * K, (y + h * .25) * K, (cx + 17) * K, (y + h * .75) * K], 7 * K, None, 104, int(1.7 * K))


def hologram(s, x, y, w, h, seed):
    """Lámina que cambia de color: bandas de arcoíris apagadas y el 04 repetido."""
    yy, xx = np.mgrid[0:h * K, 0:w * K] / K; t = (xx * .9 + yy * 1.4) / 34 + .8 * np.sin(yy / 13) + noise(w * K, h * K, 40 * K, seed, 2) * 2
    rgb = np.stack([.62 + .26 * np.cos(2 * np.pi * (t + p)) for p in (0, .33, .67)], 2) * (.80 + .20 * (np.sin((xx - yy) * 1.1) > 0))[..., None]
    im = Image.fromarray(np.uint8(np.clip(rgb, 0, 1) * 255)); d = ImageDraw.Draw(im); f = font(13, 700)
    for j in range(-1, int(h / 17) + 1):
        for i in range(-1, int(w / 26) + 2): d.text(((i * 26 + (j & 1) * 13) * K, j * 17 * K), "04", (236, 240, 240), f)
    m = Image.new("L", im.size, 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, w * K - 1, h * K - 1], 7 * K, 255); s.c.paste(im, (int(x * K), int(y * K)), m)
    s.box(x, y, w, h, None, 7, height=140, metal=205, gloss=214)


def bars(s, x, y, w, h, seed, col):
    r = np.random.default_rng(seed); u = x
    while u < x + w - 5: n = r.integers(1, 5) * 1.25; s.box(u, y, n, h, col); u += n + r.integers(1, 4) * 1.25


def back(s, name, serial, ink, seed, stripe=(20, 18, 17)):
    s.box(0, 74, W, 108, stripe, gloss=196, height=134)
    s.box(34, 214, 300, 62, (226, 222, 208), 3, gloss=70, height=132)
    for k in range(9): s.text(42 + (k % 3) * 97, 217 + (k // 3) * 20, "INSTALACIÓN 04", font(11, 400, 80), (198, 202, 200))
    s.text(346, 224, serial[-4:], mono(27), ink); s.text(34, 282, "FIRMA DEL TITULAR · SIN FIRMA NO ES VÁLIDA", font(11.5, 500, 85), ink)
    for k, t in enumerate(("Esta tarjeta es propiedad de la Instalación 04 y se devuelve", "al final de cada turno. No la preste. No la doble. No la deje", "a la vista de los sujetos.", "", "Si la encuentra, no la use: entréguela en Seguridad.", "Si no hay nadie en Seguridad, espere sentado y en silencio.")): s.text(34, 318 + k * 22, t, font(16.5, 400, 82), ink)
    s.box(34, 486, W - 68, 2, ink); s.text(34, 500, name, font(30, 700, 82), ink, gap=2); s.text(W - 34, 505, serial, mono(20), ink, "ra")
    bars(s, 34, 552, W - 68, 74, seed, ink); s.text(W / 2, 634, " ".join(serial.replace("-", "")), mono(16), ink, "ma"); emblem(s, W - 72, 716, 34, ink, None); s.text(34, 700, "NO EXPONER AL CALOR", font(13, 500, 90), ink); s.text(34, 720, "NO MOJAR", font(13, 500, 90), ink)


def slot(s, col=(12, 12, 12)): s.box(W / 2 - 66, 26, 132, 30, None, 15, height=112)


def pase(colour, base, dark, light, ink, kind, number, serial, seed, symbol):
    """Pase de color. El nombre del color va escrito y cada una lleva su figura: se distinguen también sin ver el color."""
    s = Sheet(base); g = np.linspace(0, 1, H * K)[:, None] * np.ones((1, W * K)); s.c = Image.composite(Image.new("RGB", s.c.size, dark), s.c, Image.fromarray(np.uint8(g * 190))); s.d = ImageDraw.Draw(s.c)
    guilloche(s, mix(base, light, .55), seed, (0, 0, W, H), kind)
    s.box(0, 0, W, 156, mix(dark, (10, 11, 12), .62)); slot(s); emblem(s, 62, 108, 32, light, None)
    s.text(108, 82, "INSTALACIÓN 04", font(30, 700, 86), (238, 236, 228), gap=1.2); s.text(108, 116, "PASE DE ACCESO", font(19, 400, 92), light, gap=3.2)
    s.box(0, 156, W, 5, light)
    # la figura de cada color, enorme y cortada por el borde
    big = Image.new("L", s.c.size, 0); d = ImageDraw.Draw(big); cx, cy, r = 372, 372, 176
    ang = {"triangulo": 3, "cuadrado": 4, "hexagono": 6}.get(symbol)
    for q, v in ((1, 255), (.74, 0), (.60, 255), (.34, 0)):
        if ang: d.polygon([((cx + r * q * math.sin(t)) * K, (cy - r * q * math.cos(t)) * K) for t in np.arange(ang) * 2 * math.pi / ang], v)
        else: d.ellipse([(cx - r * q) * K, (cy - r * q) * K, (cx + r * q) * K, (cy + r * q) * K], v)
    s.blend(Image.new("RGB", s.c.size, light), big.point(lambda v: int(v * .34)))
    chip(s, 40, 214); s.text(172, 216, number, font(92, 700, 75), (244, 242, 234)); s.text(40, 330, "NIVEL", font(17, 500, 100), light, gap=3)
    hologram(s, W - 122, 214, 88, 88, seed + 5)
    s.text(36, 444, colour, font(118 if len(colour) < 6 else 80, 700, 80), (246, 244, 236), gap=1)
    s.box(36, 574, W - 72, 3, light); s.text(36, 592, serial, mono(41), (240, 238, 230), height=176, gloss=205); s.text(36, 646, "NO TRANSFERIBLE · SE REGISTRA CADA USO", font(16, 500, 84), light, gap=.6)
    s.box(0, 690, W, 102, (228, 224, 212)); bars(s, 36, 706, W - 190, 56, seed + 9, (22, 22, 22)); s.text(36, 766, serial.replace("-", " "), mono(15), (40, 40, 40)); s.text(W - 36, 704, "04", font(62, 700, 80), mix(dark, (0, 0, 0), .3), "ra")
    b = Sheet(mix(base, (232, 228, 216), .80)); guilloche(b, mix(base, (232, 228, 216), .55), seed, (0, 0, W, H), kind); slot(b); back(b, "TARJETA " + colour, serial, mix(dark, (0, 0, 0), .45), seed)
    return s, b


def negra():
    """Dirección: negro mate, filo y dibujo en oro, casi sin palabras."""
    gold = (201, 160, 84); s = Sheet((17, 17, 19), .34); guilloche(s, (31, 31, 35), 71, (0, 0, W, H), "roseta"); slot(s)
    for i, w_ in ((14, 2.6), (22, 1)): s.d.rounded_rectangle([i * K, i * K, (W - i) * K, (H - i) * K], 22 * K, None, gold, int(w_ * K)); s.dm.rounded_rectangle([i * K, i * K, (W - i) * K, (H - i) * K], 22 * K, None, 255, int(w_ * K)); s.dg.rounded_rectangle([i * K, i * K, (W - i) * K, (H - i) * K], 22 * K, None, 200, int(w_ * K))
    m = Sheet((0, 0, 0)); emblem(m, W / 2, 262, 128, (255, 255, 255), None); mk = m.c.convert("L"); s.blend(Image.new("RGB", s.c.size, gold), mk); s.m.paste(255, mask=mk); s.g.paste(196, mask=mk); s.h.paste(160, mask=mk)
    chip(s, 54, 438); s.text(W - 54, 424, "05", font(118, 700, 75), gold, "ra", height=160); s.text(190, 440, "NIVEL", font(17, 500, 100), (150, 124, 74), gap=3)
    s.text(W / 2, 566, "DIRECCIÓN", font(66, 700, 86), gold, "ma", height=160, gap=4); s.text(W / 2, 640, "ACCESO SIN REGISTRO", font(20, 400, 100), (150, 124, 74), "ma", gap=5); s.text(W / 2, 700, "04-N-0001", mono(34), (214, 176, 104), "ma", height=176, gloss=205)
    b = Sheet((20, 20, 22), .34); slot(b); back(b, "TARJETA NEGRA", "04-N-0001", (176, 142, 80), 72, (6, 6, 7)); return s, b


def credencial():
    """La del cuidador de noche: identificación con foto dentro de su funda. El nombre está raspado."""
    s = Sheet((224, 221, 209), .58); navy = (27, 52, 74); teal = (62, 138, 148); guilloche(s, (206, 209, 202), 81, (0, 150, W, H), "ondas")
    s.box(0, 0, W, 156, navy); slot(s); emblem(s, 62, 108, 32, (214, 226, 224), None); s.text(108, 82, "INSTALACIÓN 04", font(30, 700, 86), (240, 240, 232), gap=1.2); s.text(108, 116, "IDENTIFICACIÓN", font(19, 400, 92), (128, 190, 196), gap=3.2); s.box(0, 156, W, 6, teal)
    s.box(34, 190, 262, 326, (120, 124, 122), 4); photo = HERE + "/foto_cuidador.png"
    if os.path.exists(photo):
        p = Image.open(photo).convert("RGB").resize((254 * K, 318 * K), Image.LANCZOS); g = np.asarray(p, np.float32) / 255; l = g.mean(2, keepdims=True); g = np.clip((g * .62 + l * .38) * [1.02, 1.0, .93] * .97 + .035, 0, 1); s.c.paste(Image.fromarray(np.uint8(g * 255)), (38 * K, 194 * K))
    chip(s, 338, 194, 116, 90); hologram(s, 338, 306, 116, 74, 85); s.text(396, 398, "TURNO", font(16, 500, 100), navy, "ma", gap=3); s.text(396, 416, "NOCHE", font(38, 700, 84), navy, "ma"); s.box(338, 470, 116, 46, teal, 4); s.text(396, 477, "NIVEL 03", font(25, 700, 84), (240, 240, 232), "ma")
    s.text(34, 536, "NOMBRE", font(14, 500, 100), (110, 116, 116), gap=2); s.text(34, 552, "J. SALCEDO", font(40, 700, 82), (30, 32, 34))
    r = np.random.default_rng(88)                                                       # raspado con algo de punta: queda el plástico blanco al aire
    for k in range(64): y = r.uniform(556, 594); x = r.uniform(28, 90); e = r.uniform(230, 372); p = [(x, y + r.uniform(-7, 7)), (x * .5 + e * .5, y + r.uniform(-5, 5)), (e, y + r.uniform(-9, 9))]; c = int(r.uniform(196, 236)); s.line(p, (c, c - 3, c - 12), r.uniform(.8, 3.4)); s.dh.line([(a * K, b * K) for a, b in p], 84, int(1.6 * K)); s.dg.line([(a * K, b * K) for a, b in p], 60, int(2 * K))
    s.text(34, 610, "PUESTO", font(14, 500, 100), (110, 116, 116), gap=2); s.text(34, 626, "CUIDADOR DE NOCHE", font(33, 700, 80), (30, 32, 34)); s.text(34, 670, "BIOTERIO", font(26, 500, 90), navy, gap=2)
    s.box(0, 706, W, 86, navy); bars(s, 34, 718, 270, 44, 87, (232, 230, 220)); s.text(34, 766, "04 C 0731", mono(15), (200, 206, 204)); s.text(W - 34, 720, "0731", mono(46), (240, 240, 232), "ra", height=170)
    b = Sheet((216, 214, 203), .58); slot(b); back(b, "CREDENCIAL", "04-C-0731", (34, 52, 66), 86);
    b.text(52, 226, "Se llama Dogdi", pen(25), (24, 34, 92)); return s, b


def age(s, seed, amount, dirt=(58, 48, 36)):
    """Años de bolsillo: arañazos finos, mugre en los cantos y esquinas sin tinta. Devuelve color, normal y máscara a tamaño final."""
    w, h = W * K, H * K; r = np.random.default_rng(seed); sc = Image.new("L", (w, h), 0); d = ImageDraw.Draw(sc)
    for k in range(int(120 * amount)): a = r.normal(1.1, .5); n = r.uniform(20, 230) * K; x, y = r.uniform(-20, W) * K, r.uniform(-20, H) * K; d.line([(x, y), (x + n * math.cos(a) * .5, y + n * math.sin(a) * .5), (x + n * math.cos(a + .06), y + n * math.sin(a + .06))], int(r.uniform(40, 150)), int(r.choice([1, 1, 2, 3])))
    for k in range(int(7 * amount)): a = r.normal(1.3, .3); n = r.uniform(60, 260) * K; x, y = r.uniform(0, W) * K, r.uniform(0, H) * K; d.line([(x, y), (x + n * math.cos(a), y + n * math.sin(a))], 235, int(r.uniform(3, 6)))
    sc = np.asarray(sc.filter(ImageFilter.GaussianBlur(.8)), np.float32) / 255 * step(.36, .60, noise(w, h, 150 * K, seed + 1))
    yy, xx = np.mgrid[0:h, 0:w] / K; edge = np.minimum(np.minimum(xx, W - xx), np.minimum(yy, H - yy)); q = np.maximum(0, 30 - xx) ** 2 + np.maximum(0, 30 - yy) ** 2; n1, n2 = noise(w, h, 60 * K, seed + 2), noise(w, h, 9 * K, seed + 3, 5)
    corner = np.minimum.reduce([np.hypot(xx - a, yy - b) for a in (0, W) for b in (0, H)])
    worn = np.clip(.55 * step(5.5, .5, edge + 3 * (n2 - .5)) * step(.47, .62, noise(w, h, 74 * K, seed + 6, 5)) + step(26, 9, corner) * step(.44, .64, n2) * .75, 0, 1) * amount
    grime = np.clip(step(60, 0, edge) * .5 + step(.56, .84, n1) * .34, 0, 1) * step(.25, .75, n2) * amount
    c = np.asarray(s.c, np.float32) / 255; metal = np.asarray(s.m, np.float32) / 255; g = np.asarray(s.g, np.float32) / 255; ht = np.asarray(s.h.filter(ImageFilter.GaussianBlur(1.6)), np.float32) / 255
    # donde el número está en relieve, la tinta se ha ido de lo más alto
    white = np.array([.83, .82, .77], np.float32); t = np.clip(sc * .55 + worn, 0, 1)[..., None]; c = c * (1 - t) + white * t
    c = c * (1 - .42 * grime[..., None]) + np.array(dirt, np.float32) / 255 * .42 * grime[..., None]; g = np.clip(g - .30 * grime - .35 * worn - .22 * sc + .05 * (n2 - .5), .05, 1)
    ht = ht - sc * .10 - worn * .05 + (noise(w, h, 2.2 * K, seed + 4, 2) - .5) * .012
    return c, ht, metal * (1 - .6 * worn), g


def blood(c, g, seed, spots):
    h, w = g.shape; yy, xx = np.mgrid[0:h, 0:w] / K; n = noise(w, h, 26 * K, seed, 5)
    for x, y, rx, ry, a in spots: u, v = (xx - x) * math.cos(a) + (yy - y) * math.sin(a), -(xx - x) * math.sin(a) + (yy - y) * math.cos(a); m = step(.0, -.12, np.hypot(u / rx, v / ry) - 1 + (n - .5) * 1.5); rim = step(-.30, -.02, np.hypot(u / rx, v / ry) - 1 + (n - .5) * 1.5) * m; k = (m * (.62 + .30 * rim))[..., None]; c[:] = c * (1 - k) + np.array([.17, .018, .014]) * k; g[:] = g * (1 - m) + m * .74


def normal(ht, strength):
    gy, gx = np.gradient(ht); n = np.stack([-gx * strength, gy * strength, np.ones_like(ht)], 2); n /= np.linalg.norm(n, axis=2, keepdims=True); return n * .5 + .5


def sheet(name, faces, seed, amount, strips, stains=()):
    """strips: (color, metal, brillo) de los cantos, el metal y la cinta."""
    col = np.zeros((SIZE, SIZE, 3), np.float32) + .5; nor = np.zeros_like(col) + (.5, .5, 1); mask = np.zeros((SIZE, SIZE, 4), np.float32) + (0, 1, 0, .5)
    small = lambda a: np.asarray(Image.fromarray(np.uint8(np.clip(a, 0, 1) * 255)).resize((W, H), Image.LANCZOS), np.float32) / 255
    for k, (s, (x, y)) in enumerate(zip(faces, (FACE, BACK))):
        c, ht, me, g = age(s, seed + 40 * k, amount)
        for spot in stains:
            if spot[0] == k: blood(c, g, seed + 7, spot[1])
        z = [small(c), small(normal(ht, 24.)), small(me), small(g)]
        pad = lambda a: np.pad(a, ((5, 5), (5, 5)) + ((0, 0),) * (a.ndim - 2), "edge"); w = (slice(y - 5, y + H + 5), slice(x - 5, x + W + 5))
        col[w], nor[w], mask[w + (0,)], mask[w + (3,)] = (pad(a) for a in z)
    for k, (c, me, g) in enumerate(strips):
        y0 = STRIPS + k * 72; n = noise(SIZE, 72, 40, seed + 60 + k, 5); f = noise(SIZE, 72, 3, seed + 70 + k, 2); col[y0:y0 + 72] = np.array(c, np.float32)[None, None] / 255 * (.72 + .5 * n + .08 * f)[..., None]; mask[y0:y0 + 72, :, 0] = me * step(.80, .62, n); mask[y0:y0 + 72, :, 3] = np.clip(g + .35 * (n - .5), 0, 1)
    folder = f"{OUT}/{name}"; os.makedirs(folder, exist_ok=True)
    for suffix, a in (("color", col), ("normal", nor), ("mask", mask)): Image.fromarray(np.uint8(np.clip(a, 0, 1) * 255 + .5)).save(f"{folder}/{name}_{suffix}.png")
    print("[IMPRESIÓN]", name)


STEEL = ((150, 152, 150), 1, .66)
ALL = {
    "TarjetaRoja": lambda: (pase("ROJA", (176, 34, 30), (92, 14, 16), (244, 142, 112), 0, "diagonal", "02", "04-R-2217", 11, "triangulo"), 101, .9, (((150, 30, 26), 0, .55), STEEL, ((190, 192, 186), 0, .70)), ((0, ((430, 650, 92, 40, .5), (470, 560, 26, 15, 1.2), (392, 742, 15, 11, 0))),)),
    "TarjetaAzul": lambda: (pase("AZUL", (30, 78, 164), (12, 32, 88), (138, 190, 240), 0, "hexagonos", "03", "04-A-0386", 21, "hexagono"), 201, .75, (((28, 66, 140), 0, .55), STEEL, ((190, 192, 186), 0, .70)), ()),
    "TarjetaVerde": lambda: (pase("VERDE", (30, 122, 70), (10, 56, 36), (150, 222, 158), 0, "curvas", "03", "04-V-1140", 31, "circulo"), 301, 1.0, (((26, 104, 60), 0, .55), STEEL, ((190, 192, 186), 0, .70)), ()),
    "TarjetaAmarilla": lambda: (pase("AMARILLA", (214, 158, 26), (140, 88, 10), (255, 226, 140), 0, "circuito", "01", "04-M-0092", 41, "cuadrado"), 401, 1.15, (((190, 138, 24), 0, .55), STEEL, ((190, 192, 186), 0, .70)), ()),
    "TarjetaNegra": lambda: (negra(), 501, .45, (((190, 150, 78), 1, .74), STEEL, ((40, 40, 42), 0, .5)), ()),
    "Credencial": lambda: (credencial(), 601, 1.0, (((214, 211, 200), 0, .55), STEEL, ((36, 74, 96), 0, .30)), ((0, ((60, 742, 110, 52, .3), (170, 690, 34, 17, .4), (268, 520, 16, 10, .2))), (1, ((420, 742, 90, 60, .2),)))),
}
if __name__ == "__main__":
    from concurrent.futures import ThreadPoolExecutor
    def make(n): f, seed, amount, strips, stains = ALL[n](); sheet(n, f, seed, amount, strips, stains)
    list(ThreadPoolExecutor(6).map(make, [n for n in ALL if n in sys.argv] or ALL))
