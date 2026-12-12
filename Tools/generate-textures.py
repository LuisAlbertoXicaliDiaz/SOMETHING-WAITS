"""Genera las texturas originales del laboratorio (color, relieve y máscara) y la rotulación.

Uso:  python Tools/generate-textures.py
Requisitos: numpy y Pillow. Determinista: misma semilla, mismas imágenes. Sin material de terceros.
Máscara: R = metálico, G = oclusión, A = suavidad (URP/Lit).
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "_Project", "Art", "Textures", "Lab")
N = 1024
Y, X = np.mgrid[0:N, 0:N] / N          # Y = 0 arriba
V = 1 - Y                              # V = 0 abajo, como en Unity


def noise(freq, seed, octaves=4, stretch=(1, 1)):
    """Ruido de valor periódico (repite sin cortes), 0–1."""
    rng = np.random.default_rng(seed)
    total, amp, norm = np.zeros((N, N)), 1.0, 0.0
    for o in range(octaves):
        fx, fy = int(freq * stretch[0]) * 2 ** o, int(freq * stretch[1]) * 2 ** o
        fx, fy = max(1, min(fx, N)), max(1, min(fy, N))
        g = rng.random((fy, fx))
        x, y = X * fx, Y * fy
        x0, y0 = x.astype(int), y.astype(int)
        tx, ty = x - x0, y - y0
        tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
        x0, y0 = x0 % fx, y0 % fy
        x1, y1 = (x0 + 1) % fx, (y0 + 1) % fy
        total += amp * ((g[y0, x0] * (1 - tx) + g[y0, x1] * tx) * (1 - ty) + (g[y1, x0] * (1 - tx) + g[y1, x1] * tx) * ty)
        norm += amp
        amp *= 0.5
    return total / norm


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def seams(count_x, count_y, width):
    """1 en las juntas, 0 dentro de la placa."""
    u, v = (X * count_x) % 1, (Y * count_y) % 1
    d = np.minimum(np.minimum(u, 1 - u) / count_x, np.minimum(v, 1 - v) / count_y)
    return 1 - step(width * 0.4, width, d)


def per_cell(count_x, count_y, seed):
    rng = np.random.default_rng(seed)
    g = rng.random((count_y, count_x))
    return g[(Y * count_y).astype(int) % count_y, (X * count_x).astype(int) % count_x]


def scratches(seed, count, length=(40, 220)):
    """Arañazos finos que envuelven los bordes."""
    rng = np.random.default_rng(seed)
    img = Image.new("L", (N * 3, N * 3), 0)
    d = ImageDraw.Draw(img)
    for _ in range(count):
        x, y, a, l = rng.random() * N, rng.random() * N, rng.random() * np.pi * 2, rng.uniform(*length)
        c = int(rng.uniform(60, 220))
        for ox in (0, N, 2 * N):
            for oy in (0, N, 2 * N):
                d.line([(x + ox, y + oy), (x + ox + np.cos(a) * l, y + oy + np.sin(a) * l)], fill=c, width=1)
    return np.asarray(img)[N:2 * N, N:2 * N] / 255.0


def color(rgb):
    return np.ones((N, N, 3)) * np.array(rgb)


def mix(a, b, t):
    return a + (b - a) * t[..., None]


def save(name, albedo, height, strength, metallic, smooth, occlusion=None):
    os.makedirs(ROOT, exist_ok=True)
    Image.fromarray((np.clip(albedo, 0, 1) * 255).astype(np.uint8)).save(f"{ROOT}/{name}_color.png", optimize=True)
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, 1, 0) - np.roll(height, -1, 0)) * strength   # hacia arriba
    n = np.dstack([-dx, -dy, np.ones_like(dx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(f"{ROOT}/{name}_normal.png", optimize=True)
    occ = np.ones((N, N)) if occlusion is None else occlusion
    mask = np.dstack([np.clip(metallic * np.ones((N, N)), 0, 1), np.clip(occ, 0, 1), np.zeros((N, N)), np.clip(smooth * np.ones((N, N)), 0, 1)])
    Image.fromarray((mask * 255).astype(np.uint8), "RGBA").save(f"{ROOT}/{name}_mask.png", optimize=True)
    print(name)


def floor_tile():
    s = seams(4, 4, 0.004)
    dirt, fine = noise(4, 1), noise(90, 2, 2)
    stain = step(0.56, 0.72, noise(3, 3, 5))
    checker = ((X * 4).astype(int) + (Y * 4).astype(int)) % 2
    c = mix(color((0.50, 0.53, 0.52)), color((0.40, 0.44, 0.44)), checker * 1.0)
    c *= (0.90 + 0.14 * per_cell(4, 4, 5) + 0.10 * (fine - 0.5))[..., None]
    c = mix(c, color((0.20, 0.19, 0.16)), 0.55 * stain + 0.25 * step(0.45, 0.8, dirt))
    c = mix(c, color((0.10, 0.10, 0.09)), s * 0.9)
    scr = scratches(7, 160)
    c += (scr * 0.08)[..., None]
    save("floor_tile", c, -s * 1.0 + fine * 0.05 - scr * 0.05, 5, 0, 0.62 - 0.35 * stain - 0.2 * dirt - 0.3 * s - 0.15 * scr, 1 - 0.6 * s)


def concrete(name, base, seed, panels=None):
    big, mid, fine = noise(3, seed, 5), noise(14, seed + 1, 4), noise(160, seed + 2, 2)
    pores = step(0.74, 0.80, noise(70, seed + 3, 2))
    cracks = 1 - step(0.0, 0.010, np.abs(noise(4, seed + 4, 5) - 0.5))
    cracks *= step(0.52, 0.66, noise(2, seed + 5, 2))
    c = color(base) * (0.74 + 0.34 * big + 0.16 * (mid - 0.5) + 0.12 * (fine - 0.5))[..., None]
    c = mix(c, color((0.10, 0.10, 0.10)), 0.5 * pores + 0.75 * cracks)
    h = mid * 0.4 + fine * 0.15 - pores * 0.35 - cracks * 0.9
    occ = 1 - 0.4 * pores - 0.5 * cracks
    if panels:
        s = seams(*panels, 0.004)
        u, v = (X * panels[0]) % 1, (Y * panels[1]) % 1
        holes = np.zeros((N, N))
        for hx in (0.12, 0.88):
            for hy in (0.15, 0.85):
                holes = np.maximum(holes, 1 - step(0.009, 0.013, np.hypot((u - hx) / panels[0], (v - hy) / panels[1])))
        c = mix(c, color((0.08, 0.08, 0.08)), np.maximum(s * 0.8, holes * 0.8))
        h -= s + holes * 1.4
        occ -= 0.5 * np.maximum(s, holes)
        drip = step(0.5, 0.9, noise(40, seed + 8, 3, (1, 0.05))) * step(0.1, 0.9, V)
        c = mix(c, color((0.16, 0.13, 0.10)), drip * 0.5)
    save(name, c, h, 4, 0, 0.22 + 0.15 * (big - 0.5), occ)


def wall_lab():
    """3.2 m de alto: zócalo, parte baja pintada, franja y parte alta clara. V = 0 en el suelo."""
    fine, big = noise(150, 20, 2), noise(3, 21, 5)
    upper, lower = color((0.60, 0.62, 0.58)), color((0.22, 0.34, 0.34))
    c = np.where((V > 0.36)[..., None], upper, lower)
    stripe = step(0.355, 0.357, V) * (1 - step(0.385, 0.387, V))
    c = mix(c, color((0.66, 0.46, 0.16)), stripe)
    base = 1 - step(0.040, 0.043, V)
    c = mix(c, color((0.09, 0.10, 0.10)), base)
    u = (X * 2) % 1
    seam = 1 - step(0.0016, 0.0032, np.minimum(u, 1 - u) / 2)
    # Pintura desconchada y churretes
    chips = step(0.665, 0.685, noise(9, 22, 5)) * (1 - base)
    drip = step(0.50, 0.85, noise(34, 23, 3, (1, 0.06))) * step(0.05, 1.0, 1 - np.abs(V - 0.55))
    grime = (1 - step(0.03, 0.30, V)) * (0.4 + 0.6 * noise(8, 24, 4))
    c *= (0.88 + 0.18 * big + 0.06 * (fine - 0.5))[..., None]
    c = mix(c, color((0.17, 0.13, 0.09)), drip * 0.42)
    c = mix(c, color((0.10, 0.09, 0.07)), grime * 0.6)
    c = mix(c, color((0.36, 0.34, 0.31)), chips * 0.9)
    c = mix(c, color((0.06, 0.06, 0.06)), seam * 0.8)
    h = fine * 0.05 - chips * 0.5 - seam * 1.2 + base * 0.8 + stripe * 0.15
    save("wall_lab", c, h, 4, 0, 0.42 - 0.25 * chips - 0.25 * grime - 0.1 * drip, 1 - 0.5 * seam - 0.2 * chips)


def ceiling():
    s = seams(2, 2, 0.011)
    pores = step(0.66, 0.74, noise(120, 30, 2))
    stain = step(0.60, 0.74, noise(2, 31, 5))
    ring = np.exp(-((noise(2, 31, 5) - 0.62) / 0.02) ** 2)
    c = color((0.52, 0.52, 0.49)) * (0.92 + 0.12 * per_cell(2, 2, 32))[..., None]
    c = mix(c, color((0.22, 0.21, 0.19)), pores * 0.55)
    c = mix(c, color((0.34, 0.26, 0.15)), stain * 0.45 + ring * 0.35)
    c = mix(c, color((0.28, 0.29, 0.29)), s)
    save("ceiling", c, s * 0.9 - pores * 0.5, 4, 0, 0.12 + 0.2 * s, 1 - 0.4 * pores)


def metal_painted():
    """Gris claro neutro para teñir desde el material."""
    fine, big = noise(200, 40, 2), noise(4, 41, 5)
    wear = step(0.68, 0.71, noise(11, 42, 5))
    rust = step(0.60, 0.74, noise(6, 43, 5)) * step(0.45, 0.7, big)
    scr = scratches(44, 260)
    c = color((0.78, 0.78, 0.78)) * (0.86 + 0.22 * big)[..., None]
    c = mix(c, color((0.52, 0.51, 0.49)), wear)
    c = mix(c, color((0.34, 0.20, 0.11)), rust * 0.65)
    c += (scr * 0.14)[..., None]
    save("metal_painted", c, fine * 0.08 - wear * 0.35 - scr * 0.12 + rust * 0.12, 4, 0.12 + 0.45 * wear, 0.50 - 0.3 * rust + 0.1 * wear - 0.12 * (big - 0.5))


def metal_bare():
    brushed, big = noise(6, 50, 4, (1, 60)), noise(4, 51, 5)
    stain = step(0.58, 0.75, noise(5, 52, 5))
    scr = scratches(53, 420)
    c = color((0.56, 0.57, 0.58)) * (0.82 + 0.16 * brushed + 0.14 * (big - 0.5))[..., None]
    c = mix(c, color((0.26, 0.22, 0.18)), stain * 0.45)
    c += (scr * 0.16)[..., None]
    save("metal_bare", c, brushed * 0.12 - scr * 0.15, 4, 0.45, 0.62 - 0.35 * stain - 0.1 * brushed)


def metal_grate():
    """Chapa antideslizante con relieve de lágrimas."""
    k = 8
    u, v = X * k, Y * k
    cell = (u.astype(int) + v.astype(int)) % 2
    fu, fv = u % 1 - 0.5, v % 1 - 0.5
    a = np.where(cell == 0, 1, -1)
    p, q = (fu + a * fv) / np.sqrt(2), (fu - a * fv) / np.sqrt(2)
    bump = 1 - step(0.75, 1.0, np.sqrt((p / 0.42) ** 2 + (q / 0.12) ** 2))
    big, fine = noise(4, 60, 5), noise(150, 61, 2)
    c = color((0.36, 0.37, 0.38)) * (0.75 + 0.3 * big)[..., None]
    c = mix(c, color((0.62, 0.62, 0.61)), bump * 0.55)
    c = mix(c, color((0.22, 0.15, 0.10)), step(0.58, 0.75, noise(6, 62, 5)) * 0.6 * (1 - bump))
    save("metal_grate", c, bump * 1.0 + fine * 0.05, 5, 0.4, 0.40 + 0.2 * bump - 0.15 * big, 0.75 + 0.25 * bump)


def hazard():
    d = ((X + Y) * 4) % 1
    t = step(0.49, 0.51, d) * (1 - step(0.985, 1.0, d)) + (1 - step(0.0, 0.012, d)) * 0
    wear = step(0.60, 0.66, noise(12, 70, 5))
    c = mix(color((0.07, 0.07, 0.07)), color((0.80, 0.56, 0.08)), t)
    c = mix(c, color((0.33, 0.32, 0.30)), wear * 0.85)
    c *= (0.8 + 0.25 * noise(5, 71, 4))[..., None]
    save("hazard", c, -wear * 0.4 + noise(120, 72, 2) * 0.05, 4, 0.05, 0.38 - 0.2 * wear)


def fabric():
    """Tejido técnico: gris claro para teñir."""
    k = 96
    wa, wb = np.abs(np.sin(np.pi * k * X)), np.abs(np.sin(np.pi * k * Y))
    over = ((X * k).astype(int) + (Y * k).astype(int)) % 2
    weave = np.where(over == 0, wa, wb)
    big = noise(5, 80, 5)
    dirt = step(0.52, 0.8, noise(4, 81, 5))
    c = color((0.76, 0.76, 0.74)) * (0.80 + 0.16 * weave + 0.16 * (big - 0.5))[..., None]
    c = mix(c, color((0.30, 0.27, 0.22)), dirt * 0.38)
    save("fabric", c, weave * 0.6 + noise(10, 82, 4) * 1.2, 3, 0, 0.24 - 0.12 * dirt, 0.82 + 0.18 * weave)


# ---------------- Rotulación y pantallas ----------------

def creature_skin():
    """Piel pálida y húmeda: manchas, venas finas y poros."""
    big, mid, fine = noise(3, 301, 5), noise(16, 302, 4), noise(150, 303, 2)
    veins = 1 - step(0.0, 0.016, np.abs(noise(6, 304, 4) - 0.5))
    veins *= step(0.40, 0.62, noise(3, 305, 3))
    folds = np.abs(noise(9, 306, 4, stretch=(3, 1)) - 0.5) * 2
    pores = step(0.70, 0.80, noise(110, 307, 2))
    c = mix(color((0.47, 0.42, 0.37)), color((0.27, 0.21, 0.20)), step(0.35, 0.70, big))
    c = mix(c, color((0.36, 0.17, 0.15)), 0.45 * step(0.55, 0.75, mid))
    c = mix(c, color((0.22, 0.15, 0.19)), 0.65 * veins)
    c *= (0.86 + 0.20 * folds + 0.12 * (fine - 0.5) - 0.16 * pores)[..., None]
    save("creature_skin", c, folds * 0.9 + veins * 0.25 - pores * 0.35 + fine * 0.08, 4, 0, 0.50 + 0.22 * (mid - 0.5) + 0.12 * veins - 0.15 * pores, 0.72 + 0.28 * folds)


def font(size, bold=True):
    for f in (("arialbd.ttf", "arial.ttf")[0 if bold else 1], "DejaVuSans-Bold.ttf"):
        try:
            return ImageFont.truetype(f, size)
        except OSError:
            pass
    return ImageFont.load_default(size)


def wear(img, seed, amount=0.5):
    w, h = img.size
    n = Image.fromarray((np.clip(noise(8, seed, 5), 0, 1) * 255).astype(np.uint8)).resize((w, h))
    a = np.asarray(img).astype(float) / 255
    m = np.asarray(n).astype(float)[..., None] / 255
    a = a * (0.78 + 0.35 * m)
    chips = np.clip((m - 0.68) * 20, 0, 1) * amount
    return Image.fromarray((np.clip(a * (1 - chips) + np.array([0.3, 0.3, 0.29]) * chips, 0, 1) * 255).astype(np.uint8))


def centered(d, box, text, f, fill):
    x0, y0, x1, y1 = box
    l, t, r, b = d.textbbox((0, 0), text, font=f)
    d.text(((x0 + x1 - (r - l)) / 2 - l, (y0 + y1 - (b - t)) / 2 - t), text, font=f, fill=fill)


def fit(d, text, width, start):
    s = start
    while s > 12 and d.textlength(text, font=font(s)) > width:
        s -= 2
    return font(s)


def sign(name, letter, text, accent):
    img = Image.new("RGB", (1024, 256), (28, 33, 34))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, 255, 255), fill=accent)
    centered(d, (0, 0, 255, 255), letter, font(200), (18, 20, 20))
    centered(d, (280, 0, 1004, 255), text, fit(d, text, 690, 110), (222, 222, 208))
    d.rectangle((6, 6, 1017, 249), outline=(90, 94, 92), width=4)
    wear(img, sum(map(ord, name))).save(f"{ROOT}/sign_{name}.png", optimize=True)


def warning(name, title, lines):
    img = Image.new("RGB", (512, 640), (214, 206, 180))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, 511, 150), fill=(196, 142, 28))
    centered(d, (0, 0, 511, 150), title, fit(d, title, 460, 90), (20, 18, 14))
    d.polygon([(256, 180), (376, 390), (136, 390)], fill=(196, 142, 28), outline=(20, 18, 14))
    d.polygon([(256, 214), (346, 374), (166, 374)], fill=(214, 206, 180))
    centered(d, (136, 240, 376, 380), "!", font(120), (20, 18, 14))
    for i, line in enumerate(lines):
        centered(d, (0, 410 + i * 54, 511, 464 + i * 54), line, fit(d, line, 460, 40), (30, 28, 24))
    d.rectangle((8, 8, 503, 631), outline=(60, 56, 46), width=5)
    wear(img, sum(map(ord, name)), 0.7).save(f"{ROOT}/poster_{name}.png", optimize=True)


def screen(name, draw_fn, tint):
    img = Image.new("RGB", (512, 320), tuple(int(c * 0.06) for c in tint))
    d = ImageDraw.Draw(img)
    draw_fn(d, tint)
    glow = img.filter(ImageFilter.GaussianBlur(5))
    a = np.clip(np.asarray(img).astype(float) + np.asarray(glow) * 0.7, 0, 255)
    a[::3] *= 0.72
    Image.fromarray(a.astype(np.uint8)).save(f"{ROOT}/screen_{name}.png", optimize=True)


def mono(size):
    for f in ("consolab.ttf", "consola.ttf"):
        try:
            return ImageFont.truetype(f, size)
        except OSError:
            pass
    return ImageFont.load_default(size)


def screens():
    def wave(d, c):
        d.text((18, 12), "SEÑAL BIOLÓGICA 04", font=mono(26), fill=c)
        pts = [(x, 170 + (70 * np.exp(-((x % 128) - 64) ** 2 / 60.0) * (1 if (x // 128) != 2 else 0.1)) * -1 + 5 * np.sin(x * 0.4)) for x in range(10, 502, 2)]
        d.line(pts, fill=c, width=3)
        for x in range(0, 512, 32):
            d.line([(x, 60), (x, 250)], fill=tuple(int(v * 0.22) for v in c))
        d.text((18, 270), "SUJETO: SIN CONTACTO", font=mono(26), fill=c)

    def log(d, c):
        rows = ["> REGISTRO DE SEGURIDAD", "02:14  SENSOR B-3  MOVIMIENTO", "02:16  SENSOR B-3  MOVIMIENTO", "02:16  CELDA 02  ABIERTA",
                "02:17  ENERGÍA PRINCIPAL  OFF", "02:41  SENSOR C-1  MOVIMIENTO", "02:41  ¿HAY ALGUIEN AHÍ?", "> _"]
        for i, r in enumerate(rows):
            d.text((18, 14 + i * 37), r, font=mono(25), fill=c)

    def access(d, c):
        d.rectangle((14, 14, 497, 305), outline=c, width=3)
        centered(d, (0, 40, 511, 130), "CONTROL DE ACCESO", mono(44), c)
        centered(d, (0, 140, 511, 210), "AUTORIZAR ENTRADA", mono(38), c)
        centered(d, (0, 230, 511, 290), "[ E ]", mono(44), c)

    def lift(d, c):
        centered(d, (0, 20, 511, 110), "EXTRACCIÓN", mono(60), c)
        d.polygon([(256, 120), (330, 200), (182, 200)], fill=c)
        centered(d, (0, 220, 511, 300), "LLAMAR ASCENSOR", mono(40), c)

    screen("wave", wave, (90, 235, 150))
    screen("log", log, (240, 170, 70))
    screen("access", access, (90, 190, 240))
    screen("lift", lift, (240, 110, 80))


def icons():
    def icon(name, fn):
        s = 4
        img = Image.new("RGBA", (128 * s, 128 * s), (0, 0, 0, 0))
        fn(ImageDraw.Draw(img), s)
        img.resize((128, 128), Image.LANCZOS).save(f"{ROOT}/icon_{name}.png", optimize=True)

    def r(d, s, box, fill, rad=4):
        d.rounded_rectangle([v * s for v in box], rad * s, fill=fill)

    def torch(d, s):
        d.polygon([(v[0] * s, v[1] * s) for v in ((92, 40), (126, 20), (126, 108), (92, 88))], fill=(255, 226, 150, 90))
        r(d, s, (14, 52, 70, 76), (92, 98, 104, 255))
        r(d, s, (66, 42, 92, 86), (126, 132, 138, 255))
        r(d, s, (86, 44, 94, 84), (255, 232, 170, 255), 2)
        r(d, s, (34, 48, 48, 54), (200, 70, 50, 255), 2)

    def battery(d, s):
        r(d, s, (50, 14, 78, 26), (190, 190, 186, 255))
        r(d, s, (36, 24, 92, 116), (46, 50, 54, 255), 8)
        r(d, s, (36, 24, 92, 60), (226, 178, 52, 255), 8)
        d.polygon([(v[0] * s, v[1] * s) for v in ((70, 64), (50, 92), (62, 92), (58, 112), (80, 82), (67, 82))], fill=(236, 214, 130, 255))

    def key(d, s):
        r(d, s, (18, 34, 110, 96), (206, 66, 54, 255), 8)
        r(d, s, (18, 46, 110, 60), (40, 22, 20, 255), 0)
        r(d, s, (28, 70, 54, 88), (226, 190, 110, 255), 3)
        r(d, s, (64, 72, 100, 77), (240, 214, 204, 255), 2)
        r(d, s, (64, 81, 90, 86), (240, 214, 204, 255), 2)

    def fuse(d, s):
        r(d, s, (44, 8, 84, 34), (192, 150, 90, 255), 5)
        r(d, s, (48, 32, 80, 96), (120, 226, 214, 200), 2)
        r(d, s, (61, 32, 67, 96), (255, 244, 200, 255), 2)
        r(d, s, (44, 94, 84, 120), (192, 150, 90, 255), 5)

    icon("linterna", torch)
    icon("bateria", battery)
    icon("llave", key)
    icon("fusible", fuse)


if __name__ == "__main__":
    os.makedirs(ROOT, exist_ok=True)
    floor_tile()
    concrete("concrete_floor", (0.40, 0.40, 0.39), 100)
    concrete("concrete_wall", (0.46, 0.46, 0.44), 120, (2, 2))
    wall_lab()
    ceiling()
    metal_painted()
    metal_bare()
    metal_grate()
    hazard()
    fabric()
    creature_skin()
    A, B, R = (176, 138, 62), (92, 148, 150), (176, 74, 58)
    sign("entrada", "A", "ENTRADA", B)
    sign("pasillo", "B", "PASILLO CENTRAL", B)
    sign("laboratorio", "C", "LABORATORIO", B)
    sign("almacen", "D", "ALMACÉN", A)
    sign("generador", "E", "GENERADOR", A)
    sign("contencion", "F", "CONTENCIÓN", R)
    sign("extraccion", "G", "EXTRACCIÓN", R)
    sign("vestuarios", "H", "VESTUARIOS", B)
    sign("dormitorios", "H", "DORMITORIOS", B)
    sign("bombas", "I", "SALA DE BOMBAS", A)
    sign("archivo", "I", "ARCHIVO", A)
    sign("invernadero", "J", "INVERNADERO", B)
    sign("criogenia", "K", "CRIOGENIA", R)
    warning("ruido", "SILENCIO", ["REDUZCA EL RUIDO", "EN TODO MOMENTO", "PROTOCOLO 7"])
    warning("tension", "PELIGRO", ["ALTA TENSIÓN", "SOLO PERSONAL", "AUTORIZADO"])
    warning("contencion", "ATENCIÓN", ["NO MIRE DIRECTAMENTE", "A LOS SUJETOS", "NIVEL 4"])
    warning("rastro", "RASTRO", ["SIGUE SU OLOR", "EL AGUA LO BORRA", "CIERRE LAS PUERTAS"])
    warning("esconderse", "REFUGIO", ["SI LO OYE CERCA", "ENTRE Y NO SALGA", "QUE NO LE VEA ENTRAR"])
    screens()
    icons()
