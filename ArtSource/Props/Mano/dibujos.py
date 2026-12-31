"""Lo dibujado de los objetos de la mano: el grabado de la escopeta (relieve) y los papeles. python dibujos.py  -> salida/*.png"""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "salida"); os.makedirs(OUT, exist_ok=True); F = "C:/Windows/Fonts/"
def font(name, size): return ImageFont.truetype(F + name, size)
def save(im, name): im.save(os.path.join(OUT, name + ".png")); print("[DIBUJOS]", name, im.size)

def engraving(w=1560, h=840):
    """Volutas de hojas alrededor de un óvalo. Blanco = metal, negro = surco."""
    im = Image.new("L", (w, h), 255); d = ImageDraw.Draw(im); rnd = random.Random(12)
    def stroke(p, a, b): [d.ellipse([x - r, y - r, x + r, y + r], 0) for (x, y), r in zip(p, np.linspace(a, b, len(p)))]
    def scroll(x, y, r, a, s, deep):
        p = [(x + r * math.exp(-t * .26) * math.cos(a + s * t), y + r * math.exp(-t * .26) * math.sin(a + s * t)) for t in np.linspace(0, 8.4, 240)]; stroke(p, r * .040 + 1.4, 1.2)
        for i in range(6, 170, 13):                       # hojas hacia fuera de la voluta
            (px, py), t = p[i], a + s * 8.4 * i / 240; L = r * .42 * math.exp(-8.4 * i / 240 * .22); q = [(px + L * u * math.cos(t + s * .9 * u), py + L * u * math.sin(t + s * .9 * u)) for u in np.linspace(0, 1, 26)]; stroke(q, 2.6, .7); q = [(px + L * .7 * u * math.cos(t + s * (.5 + 1.1 * u)), py + L * .7 * u * math.sin(t + s * (.5 + 1.1 * u))) for u in np.linspace(0, 1, 20)]; stroke(q, 1.8, .6)
        if deep:
            for k in range(2): b = a + s * (.5 + 2.1 * k) + rnd.uniform(-.2, .2); scroll(x + r * 1.18 * math.cos(b), y + r * 1.18 * math.sin(b), r * .52, b + math.pi, -s, deep - 1)
    c = (w / 2, h / 2)
    for sx in (-1, 1):
        for sy in (-1, 1): scroll(c[0] + sx * 390, c[1] + sy * 150, 150, math.atan2(-sy, -sx), sx * sy, 1); scroll(c[0] + sx * 165, c[1] + sy * 245, 92, math.atan2(-sy * .2, sx), -sx * sy, 1)
    d.ellipse([c[0] - 150, c[1] - 98, c[0] + 150, c[1] + 98], 255, 0, 6); d.ellipse([c[0] - 134, c[1] - 84, c[0] + 134, c[1] + 84], 255, 0, 3)
    for i in range(46): t = 2 * math.pi * i / 46; d.line([c[0] + 141 * math.cos(t), c[1] + 90 * math.sin(t), c[0] + 149 * math.cos(t), c[1] + 97 * math.sin(t)], 0, 3)
    # un ciervo sencillo dentro del óvalo: cabeza con cuernos
    x, y = c; d.polygon([(x - 14, y + 4), (x + 14, y + 4), (x + 9, y + 44), (x + 4, y + 56), (x - 4, y + 56), (x - 9, y + 44)], 40); d.polygon([(x - 14, y + 6), (x - 36, y - 2), (x - 18, y + 16)], 40); d.polygon([(x + 14, y + 6), (x + 36, y - 2), (x + 18, y + 16)], 40)
    for s in (-1, 1): stroke([(x + s * (8 + 46 * u - 14 * u * u), y - 62 * u) for u in np.linspace(0, 1, 40)], 4, 2); [stroke([(x + s * (8 + 46 * v - 14 * v * v + b * u), y - 62 * v - 24 * u) for u in np.linspace(0, 1, 16)], 2.6, 1.4) for v, b in ((.35, -8), (.62, -4), (.85, 14))]
    m = Image.new("L", (w, h), 0); e = ImageDraw.Draw(m); e.rounded_rectangle([26, 26, w - 26, h - 26], 60, 255); im = Image.composite(im, Image.new("L", (w, h), 255), m); d = ImageDraw.Draw(im); d.rounded_rectangle([22, 22, w - 22, h - 22], 64, None, 0, 6); d.rounded_rectangle([36, 36, w - 36, h - 36], 52, None, 0, 3)
    save(im.filter(ImageFilter.GaussianBlur(1.6)), "grabado")

def paper(w, h, base, seed, stain=.10):
    r = np.random.default_rng(seed); a = np.ones((h, w, 3), np.float32) * np.array(base, np.float32) / 255
    for c, k in ((9, .07), (40, .04), (200, .03)): g = np.asarray(Image.fromarray(r.random((c, max(2, c * w // h))).astype(np.float32)).resize((w, h), Image.BICUBIC)); a *= (1 - k + 2 * k * g)[:, :, None]
    y, x = np.mgrid[0:h, 0:w]; e = np.minimum(np.minimum(x, w - x) / w, np.minimum(y, h - y) / h); a *= (1 - stain * np.clip(1 - e * 9, 0, 1))[:, :, None]; return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))

def note(w=1050, h=1480):
    """Hoja de libreta escrita a mano. El código va emborronado a propósito: el de verdad cambia en cada partida y se lee en pantalla."""
    im = paper(w, h, (222, 210, 180), 3, .16); d = ImageDraw.Draw(im); rnd = random.Random(7)
    for y in range(150, h - 30, 74): d.line([0, y, w, y], (150, 172, 188), 2)
    d.line([128, 0, 128, h], (186, 96, 88), 3); f = font("segoesc.ttf", 50); ink = (34, 38, 62)
    def write(y, t, f=f, c=ink, x=150):
        for ch in t: d.text((x, y + rnd.uniform(-3, 3)), ch, c, f, "ls"); x += f.getlength(ch) * .97
    for i, t in enumerate(("Lo cambiaron otra vez.", "No lo digas por la radio,", "ellos también escuchan.")): write(216 + i * 74, t)
    r = np.random.default_rng(5); b = font("segoescb.ttf", 150)
    for i in range(4): d.text((255 + i * 160, 660), "8035"[i], (28, 30, 48), b, "ms")
    for _ in range(90): x = rnd.uniform(190, 800); y = rnd.uniform(560, 660); d.line([x, y, x + rnd.uniform(60, 150), y + rnd.uniform(-60, 60)], (30, 32, 50), rnd.randint(6, 12))      # tachado y corrido: no se lee
    im.paste(im.crop((150, 510, 900, 700)).filter(ImageFilter.GaussianBlur(9)), (150, 510)); d = ImageDraw.Draw(im)
    for k in range(3): d.ellipse([112 + k * 7, 478 - k * 5, 938 - k * 4, 736 + k * 6], None, (158, 26, 22), 6)
    for i, t in enumerate(("Quémala cuando la leas.", "Si no vuelvo, no bajes", "a buscarme.")): write(884 + i * 74, t)
    write(1180, "R.", font("segoescb.ttf", 74), (150, 26, 22), 700); s = Image.new("L", (w, h), 0); e = ImageDraw.Draw(s); e.ellipse([640, 1130, 960, 1440], 90); e.ellipse([662, 1150, 940, 1420], 34); s = s.filter(ImageFilter.GaussianBlur(7)); im = Image.composite(Image.new("RGB", (w, h), (112, 74, 38)), im, s); save(im, "nota")

def vial(w=1000, h=420):
    im = paper(w, h, (226, 220, 200), 9); d = ImageDraw.Draw(im); d.rectangle([0, 0, w, 66], (206, 158, 34)); ink = (24, 24, 28); r = random.Random(3)
    for i in range(0, w, 66): d.polygon([(i, 66), (i + 33, 66), (i + 66, 0), (i + 33, 0)], (30, 28, 26))
    for ox in (0, 500):
        d.text((ox + 34, 92), "MUESTRA 07", ink, font("bahnschrift.ttf", 62)); d.text((ox + 34, 168), "NO AGITAR · BIOSEG. 4", ink, font("bahnschrift.ttf", 32)); x = ox + 34
        while x < ox + 380: q = r.choice((3, 3, 5, 8)); d.rectangle([x, 226, x + q, 330], ink); x += q + r.choice((3, 5, 7))
        d.text((ox + 34, 344), "LAB-01 / 4.071", ink, font("consola.ttf", 34)); d.ellipse([ox + 398, 226, ox + 474, 302], None, (170, 28, 24), 8); d.text((ox + 436, 264), "4", (170, 28, 24), font("bahnschrift.ttf", 54), "mm")
    save(im, "vial")

def plates():
    im = paper(900, 260, (214, 206, 180), 21); d = ImageDraw.Draw(im); d.rectangle([0, 0, 900, 58], (150, 28, 22)); d.text((450, 30), "FUSIBLE DE ALTA CAPACIDAD", (240, 232, 214), font("bahnschrift.ttf", 38), "mm"); d.text((40, 130), "250 A", (26, 26, 30), font("bahnschrift.ttf", 92), "lm"); d.text((420, 104), "690 V~   gG / gL", (26, 26, 30), font("bahnschrift.ttf", 44), "lm"); d.text((420, 160), "NH2 · 120 kA", (26, 26, 30), font("bahnschrift.ttf", 40), "lm"); d.text((420, 214), "NO ABRIR BAJO CARGA", (150, 28, 22), font("bahnschrift.ttf", 34), "lm"); save(im, "fusible")
    im = paper(700, 300, (206, 204, 196), 31); d = ImageDraw.Draw(im); d.rectangle([0, 0, 700, 74], (28, 72, 118)); d.text((350, 38), "CO2", (238, 238, 232), font("bahnschrift.ttf", 62), "mm"); d.text((350, 132), "12 g · 60 bar", (28, 30, 34), font("bahnschrift.ttf", 52), "mm"); d.text((350, 200), "NO PERFORAR", (164, 30, 24), font("bahnschrift.ttf", 44), "mm"); d.text((350, 258), "USO VETERINARIO", (28, 30, 34), font("bahnschrift.ttf", 38), "mm"); save(im, "co2")
    im = paper(560, 320, (232, 228, 212), 41); d = ImageDraw.Draw(im); d.rectangle([0, 0, 560, 60], (168, 30, 26)); d.text((280, 32), "ADRENALINA", (244, 238, 224), font("bahnschrift.ttf", 48), "mm"); d.text((280, 110), "1 mg / ml", (26, 26, 30), font("bahnschrift.ttf", 54), "mm"); d.text((280, 176), "UNA SOLA DOSIS", (26, 26, 30), font("bahnschrift.ttf", 40), "mm"); [d.rectangle([40 + i * 16, 222, 40 + i * 16 + (4 if i % 3 else 9), 296], (26, 26, 30)) for i in range(31)]; save(im, "adrenalina")
engraving(); note(); vial(); plates()
