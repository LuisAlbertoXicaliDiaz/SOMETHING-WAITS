"""Texturas del mapa del bosque: musgo de los tejados, troncos cortados, tejas, alambrada, carteles de madera y plano de senderos.

Uso:  python Tools/generate-forest-textures.py
Usa las mismas herramientas que generate-textures.py. Determinista y sin material de terceros.
El suelo, la corteza y las plantas salen de ArtSource/Forest/bosque.py (fotos CC0 y Blender).
El plano se dibuja con Tools/forest-layout.json, el mismo archivo con el que Unity levanta el mapa.
"""
import importlib.util
import json
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("texturas", os.path.join(HERE, "generate-textures.py"))
T = importlib.util.module_from_spec(spec)
spec.loader.exec_module(T)
noise, step, seams, per_cell, color, mix, save, N, ROOT = T.noise, T.step, T.seams, T.per_cell, T.color, T.mix, T.save, T.N, T.ROOT
X, Y = T.X, T.Y


def strokes(seed, count, length, width, tones):
    """Agujas, ramitas y briznas sueltas que envuelven los bordes: color y altura."""
    rng = np.random.default_rng(seed)
    img, hgt = Image.new("RGBA", (N * 3, N * 3), (0, 0, 0, 0)), Image.new("L", (N * 3, N * 3), 0)
    d, dh = ImageDraw.Draw(img), ImageDraw.Draw(hgt)
    for i in range(count):
        x, y, a, l = rng.random() * N, rng.random() * N, rng.random() * np.pi * 2, rng.uniform(*length)
        c = np.array(tones[rng.integers(len(tones))]) * rng.uniform(0.6, 1.25)
        c = tuple(int(np.clip(v, 0, 1) * 255) for v in c) + (255,)
        w = int(rng.integers(width[0], width[1] + 1))
        bend = rng.uniform(-0.25, 0.25)
        p = [(x, y), (x + np.cos(a) * l * 0.5, y + np.sin(a) * l * 0.5), (x + np.cos(a + bend) * l, y + np.sin(a + bend) * l)]
        for ox in (0, N, 2 * N):
            for oy in (0, N, 2 * N):
                q = [(px + ox, py + oy) for px, py in p]
                d.line(q, fill=c, width=w)
                dh.line(q, fill=int(90 + 165 * i / count), width=w)
    box = (N, N, 2 * N, 2 * N)
    a = np.asarray(img.crop(box)).astype(float) / 255
    return a[..., :3], a[..., 3], np.asarray(hgt.crop(box)).astype(float) / 255


def over(base, layer, alpha):
    return base * (1 - alpha[..., None]) + layer * alpha[..., None]


def moss():
    big, mid, fine = noise(5, 1311, 5), noise(26, 1312, 4), noise(120, 1313, 3)
    tuft = step(0.25, 0.8, mid * 0.6 + fine * 0.4)
    c = mix(color((0.050, 0.065, 0.024)), color((0.165, 0.200, 0.070)), tuft)
    c = mix(c, color((0.20, 0.17, 0.08)), step(0.58, 0.75, big) * 0.5)
    layer, a, lh = strokes(1314, 1400, (14, 36), (1, 2), [(0.32, 0.20, 0.10), (0.25, 0.16, 0.08)])
    c = over(c, layer, a * 0.8)
    save("forest_moss", c, tuft * 0.7 + mid * 0.5 + lh * 0.15, 6, 0, 0.12, 0.55 + 0.45 * tuft)


def logs():
    """Pared de troncos: cinco troncos horizontales por placa, con la junta de barro oscura."""
    rows = 5
    v = (Y * rows) % 1
    row = per_cell(1, rows, 1341)
    dome = np.sqrt(np.clip(1 - (2 * v - 1) ** 2, 0, 1))
    grain, fine = noise(5, 1342, 5, (1, 16)), noise(26, 1343, 3, (1, 7))
    split = 1 - step(0.0, 0.020, np.abs(noise(3, 1344, 4, (1, 9)) - 0.5))
    split *= step(0.45, 0.62, noise(3, 1345, 3))
    c = color((0.300, 0.215, 0.140)) * (0.52 + 0.48 * grain + 0.24 * (row - 0.5) + 0.20 * (fine - 0.5))[..., None]
    c *= (0.35 + 0.65 * dome)[..., None]
    c = mix(c, color((0.05, 0.04, 0.03)), split * 0.8)
    grey = step(0.45, 0.75, noise(3, 1346, 5))
    c = mix(c, color((0.21, 0.205, 0.185)) * (0.5 + 0.7 * grain * dome)[..., None], grey * 0.55)
    gap = 1 - step(0.10, 0.34, dome)
    c = mix(c, color((0.055, 0.050, 0.042)), gap * 0.85)
    save("logs", c, dome * 2.2 + grain * 0.16 - split * 0.3, 7, 0, 0.14, 0.45 + 0.55 * dome)


def boards():
    """Tablas verticales de interior, con clavos y manchas de humedad."""
    cols = 7
    gap = seams(cols, 1, 0.006) * (1 - step(0.0, 1.0, np.zeros((N, N))))
    u = (X * cols) % 1
    gap = 1 - step(0.010, 0.030, np.minimum(u, 1 - u))
    col = per_cell(cols, 1, 1351)
    grain, fine = noise(5, 1352, 5, (14, 1)), noise(30, 1353, 2, (5, 1))
    damp = step(0.50, 0.75, noise(3, 1354, 5) * 0.7 + Y * 0.35)
    c = color((0.330, 0.245, 0.160)) * (0.55 + 0.45 * grain + 0.26 * (col - 0.5) + 0.14 * (fine - 0.5))[..., None]
    c = mix(c, color((0.095, 0.080, 0.060)), damp * 0.62)
    c = mix(c, color((0.02, 0.017, 0.013)), gap * 0.95)
    save("boards", c, grain * 0.30 + (col - 0.5) * 0.25 - gap * 1.3, 5, 0, 0.16 + 0.10 * damp, 1 - 0.7 * gap)


def shingle():
    """Tejas de madera en hileras, con musgo en las juntas."""
    rows, cols = 6, 8
    r = (Y * rows).astype(int)
    v = (Y * rows) % 1
    shift = (r % 2) * 0.5
    u = (X * cols + shift) % 1
    cell = np.random.default_rng(1361).random((rows, cols))[r % rows, ((X * cols + shift).astype(int)) % cols]
    side = 1 - step(0.02, 0.07, np.minimum(u, 1 - u))
    low = step(0.93, 0.99, v)
    grain = noise(6, 1362, 5, (9, 1))
    c = color((0.150, 0.130, 0.110)) * (0.55 + 0.45 * grain + 0.6 * (cell - 0.5))[..., None]
    green = step(0.52, 0.70, noise(5, 1363, 5))
    c = mix(c, color((0.085, 0.105, 0.040)) * (0.6 + 0.6 * grain)[..., None], green * 0.7)
    c = mix(c, color((0.02, 0.02, 0.018)), np.clip(side + low, 0, 1) * 0.9)
    save("shingle", c, v * 0.9 + grain * 0.2 + cell * 0.2 - side * 0.9 - low * 1.2, 5, 0, 0.12, 1 - 0.6 * np.clip(side + low, 0, 1))


def cutout(name, img, normal_strength=2.0, smooth=0.25):
    """Recorte con el color extendido fuera del borde (sin halos) y relieve sacado del brillo."""
    a = np.asarray(img).astype(float) / 255
    rgb, al = a[..., :3], a[..., 3]
    fill, weight = rgb * al[..., None], al.copy()
    for r in (4, 12, 40):
        fb = np.asarray(Image.fromarray((np.clip(fill, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(float) / 255
        wb = np.asarray(Image.fromarray((np.clip(weight, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(float) / 255
        hole = weight < 0.02
        fill = np.where(hole[..., None], fb, fill)
        weight = np.where(hole, wb, weight)
    out = np.dstack([np.clip(fill / np.maximum(weight, 1e-3)[..., None], 0, 1), al])
    Image.fromarray((out * 255).astype(np.uint8), "RGBA").save(f"{ROOT}/{name}_color.png", optimize=True)
    h = out[..., :3].mean(axis=2) * al
    dx, dy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * normal_strength, (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * normal_strength
    n = np.dstack([-dx, -dy, np.ones_like(dx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(f"{ROOT}/{name}_normal.png", optimize=True)
    s = al.shape
    m = np.dstack([np.zeros(s), np.ones(s), np.zeros(s), np.full(s, smooth)])
    Image.fromarray((m * 255).astype(np.uint8), "RGBA").save(f"{ROOT}/{name}_mask.png", optimize=True)
    print(name)


def chain():
    """Alambrada de rombos; se repite."""
    S, k = 2048, 8
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cell = S // k
    for i in range(-k, 2 * k + 1):
        for s in (1, -1):
            x = i * cell
            pts = [(x, 0), (x + s * S, S)]
            d.line(pts, fill=(60, 58, 54, 255), width=26)
            d.line([(pts[0][0] - 5, 0), (pts[1][0] - 5, S)], fill=(128, 126, 118, 255), width=9)
    a = img.resize((1024, 1024), Image.LANCZOS)
    rust = (step(0.50, 0.68, noise(6, 1395, 5)) * 0.7)[..., None]
    arr = np.asarray(a).astype(float) / 255
    arr[..., :3] = arr[..., :3] * (1 - rust) + np.array([0.24, 0.12, 0.06]) * rust
    cutout("fence_chain", Image.fromarray((arr * 255).astype(np.uint8), "RGBA"), 2.0, 0.4)


def wood_sign(name, text, arrow=0):
    """Tabla tallada con letras claras; con flecha a izquierda (-1) o derecha (1)."""
    W, H = 1024, 256
    grain = np.asarray(Image.fromarray((noise(6, 1401 + sum(map(ord, name)), 5, (1, 14)) * 255).astype(np.uint8)).resize((W, H))).astype(float) / 255
    base = np.array([0.27, 0.185, 0.115]) * (0.45 + 0.8 * grain)[..., None]
    img = Image.fromarray((np.clip(base, 0, 1) * 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    pad = 150 if arrow else 40
    x0, x1 = (pad, W - 30) if arrow < 0 else (30, W - pad) if arrow else (pad, W - pad)
    f = T.fit(d, text, x1 - x0, 128)
    for off, c in (((4, 5), (30, 20, 13)), ((0, 0), (206, 196, 160))):
        T.centered(d, (x0 + off[0], off[1], x1 + off[0], H + off[1]), text, f, c)
        if arrow:
            cx = 80 if arrow < 0 else W - 80
            d.polygon([(cx + arrow * 48 + off[0], 128 + off[1]), (cx - arrow * 34 + off[0], 74 + off[1]), (cx - arrow * 34 + off[0], 182 + off[1])], fill=c)
    d.rectangle((5, 5, W - 6, H - 6), outline=(44, 30, 19), width=7)
    T.wear(img, sum(map(ord, name)), 0.35).save(f"{ROOT}/madera_{name}.png", optimize=True)


def label07():
    """Etiqueta de los frascos con las muestras del 07 (misión del bosque)."""
    n, rng = 256, np.random.default_rng(707)
    img = Image.new("RGB", (n, n), (196, 186, 158))
    d = ImageDraw.Draw(img)
    d.rectangle((8, 8, n - 9, n - 9), outline=(60, 20, 16), width=4)
    d.rectangle((8, 8, n - 9, 58), fill=(120, 26, 20))
    big, small = ImageFont.truetype("arialbd.ttf", 132), ImageFont.truetype("arialbd.ttf", 30)
    d.text((n / 2, 34), "MUESTRA", font=small, fill=(214, 204, 178), anchor="mm")
    d.text((n / 2, 140), "07", font=big, fill=(34, 26, 22), anchor="mm")
    d.text((n / 2, 226), "NO JUNTAR", font=small, fill=(120, 26, 20), anchor="mm")
    a = np.asarray(img).astype(float)
    a *= (0.86 + 0.14 * rng.random((n, n, 1))) * (1 - 0.35 * (np.linspace(0, 1, n)[:, None, None] ** 3))
    Image.fromarray(a.clip(0, 255).astype(np.uint8)).save(f"{ROOT}/etiqueta_07.png", optimize=True)


def trail_map():
    """Plano de senderos sobre papel viejo. Escala y centro: los mismos que usa PrototypeAssetBuilder.ForestPlan."""
    with open(os.path.join(HERE, "forest-layout.json"), encoding="utf-8") as f:
        L = json.load(f)
    img = Image.new("RGB", (1024 * T.Big.S, 1280 * T.Big.S), (206, 194, 160))
    d = T.Big(img)
    K = 944 / 120
    at = lambda x, z: (512 + (x + 14) * K, 640 - (z + 2) * K)
    ink, soft, water, tree = (44, 38, 28), (120, 104, 74), (128, 150, 148), (128, 136, 96)
    f = L["fence"]
    a, b = at(f["x0"], f["z1"]), at(f["x1"], f["z0"])
    d.rectangle((a[0], a[1], b[0], b[1]), fill=(190, 184, 144))
    rng = np.random.default_rng(9)
    lake = L["lake"]
    placed = []
    for _ in range(5200):
        x, z = rng.uniform(f["x0"], f["x1"]), rng.uniform(f["z0"], f["z1"])
        if ((x - lake["cx"]) / (lake["rx"] + 1.5)) ** 2 + ((z - lake["cz"]) / (lake["rz"] + 1.5)) ** 2 < 1: continue
        if any(s["x0"] - 1.8 < x < s["x1"] + 1.8 and s["z0"] - 1.8 < z < s["z1"] + 1.8 for s in L["sites"]): continue
        near = False
        for p in L["paths"]:
            q = np.array(p["points"], float).reshape(-1, 2)
            for i in range(len(q) - 1):
                ab, ap = q[i + 1] - q[i], np.array([x, z]) - q[i]
                t = np.clip(ap @ ab / (ab @ ab), 0, 1)
                if np.linalg.norm(ap - ab * t) < p["width"] * 0.5 + 1.4: near = True
        if near or any((x - u) ** 2 + (z - v) ** 2 < 5.5 for u, v in placed): continue
        placed.append((x, z))
    lx0, ly0 = at(lake["cx"] - lake["rx"], lake["cz"] + lake["rz"])
    lx1, ly1 = at(lake["cx"] + lake["rx"], lake["cz"] - lake["rz"])
    d.ellipse((lx0, ly0, lx1, ly1), fill=water, outline=ink, width=3)
    for i in range(1, 4):
        d.ellipse((lx0 + 16 * i, ly0 + 15 * i, lx1 - 16 * i, ly1 - 15 * i), outline=(150, 170, 164), width=1)
    d.rectangle((0, 100, 1023, a[1] - 1), fill=(206, 194, 160))
    for p in L["paths"]:
        q = [at(p["points"][i], max(p["points"][i + 1], -41)) for i in range(0, len(p["points"]), 2)]
        w = 13 if p["slab"] else 7
        d.line(q, fill=soft, width=w + 4)
        d.line(q, fill=(222, 212, 180), width=w)
    for x, z in placed:
        px, py = at(x, z)
        d.polygon([(px, py - 9), (px - 5, py + 4), (px + 5, py + 4)], fill=tree)
    d.rectangle((a[0], a[1], b[0], b[1]), outline=ink, width=4)
    for s in L["sites"]:
        p, q = at(s["x0"], s["z1"]), at(s["x1"], s["z0"])
        d.rectangle((p[0], p[1], q[0], q[1]), fill=(150, 126, 92), outline=ink, width=3)
    for s in L["sites"]:
        if not s["label"]: continue
        p, q = at(s["x0"], s["z1"]), at(s["x1"], s["z0"])
        if len(s["label"]) == 1:
            T.centered(d, (p[0], p[1], q[0], q[1]), s["label"], T.font(30), (240, 232, 204))
            continue
        fo = T.font(22)
        w = d.textlength(s["label"], font=fo)
        cx, cy = (p[0] + q[0]) / 2, q[1] + 17
        cx = min(max(cx, a[0] + w / 2 + 8), b[0] - w / 2 - 8)
        d.rectangle((cx - w / 2 - 5, cy - 13, cx + w / 2 + 5, cy + 13), fill=(222, 212, 180), outline=soft, width=1)
        T.centered(d, (cx - w / 2, cy - 13, cx + w / 2, cy + 13), s["label"], fo, ink)
    camp = L["camp"]
    tx, ty = at(camp["cx"], camp["cz"])
    d.ellipse((tx - 30, ty - 26, tx + 30, ty + 26), fill=(206, 196, 158), outline=soft, width=2)
    for ox, oy in ((-13, 4), (13, 2), (0, -11)):
        d.polygon([(tx + ox, ty + oy - 9), (tx + ox - 9, ty + oy + 6), (tx + ox + 9, ty + oy + 6)], fill=(150, 126, 92), outline=ink, width=2)
    T.centered(d, (tx - 80, ty + 28, tx + 80, ty + 52), "ACAMPADA", T.font(22), ink)
    wx, wy = at(L["tower"]["cx"], L["tower"]["cz"])
    d.rectangle((wx - 27, wy - 34, wx + 27, wy + 30), fill=(206, 196, 158))
    for s in (-1, 1):
        d.line([(wx + s * 17, wy + 26), (wx + s * 11, wy - 8)], fill=ink, width=4)
        d.line([(wx - s * 16, wy + 20), (wx + s * 12, wy - 4)], fill=soft, width=2)
    d.rectangle((wx - 16, wy - 22, wx + 16, wy - 8), fill=(150, 126, 92), outline=ink, width=3)
    d.polygon([(wx, wy - 36), (wx - 21, wy - 22), (wx + 21, wy - 22)], fill=(150, 126, 92), outline=ink)
    T.centered(d, (wx - 60, wy + 28, wx + 60, wy + 52), "TORRE", T.font(22), ink)
    mx, my = at(34, 9)
    d.polygon([(mx, my - 24), (mx - 12, my + 14), (mx + 12, my + 14)], outline=(150, 40, 28), width=4)
    d.ellipse((mx - 5, my - 31, mx + 5, my - 21), fill=(170, 40, 28))
    T.centered(d, (0, 26, 1023, 92), "ESTACIÓN FORESTAL 02", T.font(58), ink)
    T.centered(d, (0, 96, 1023, 134), "SENDEROS · NO SE ALEJE DE LA VALLA", T.font(27, False), (96, 80, 54))
    d.line([(940, 1180), (940, 1080)], fill=ink, width=4)
    d.polygon([(940, 1062), (930, 1090), (950, 1090)], fill=ink)
    T.centered(d, (920, 1186, 960, 1216), "N", T.font(28), ink)
    d.line([(90, 1196), (90 + 20 * K, 1196)], fill=ink, width=5)
    T.centered(d, (90, 1204, 90 + 20 * K, 1234), "20 m", T.font(22, False), ink)
    d.rectangle((10, 10, 1013, 1269), outline=(96, 80, 54), width=6)
    T.wear(img, 77, 0.35).save(f"{ROOT}/plan_bosque.png", optimize=True)
    print("plan_bosque")


if __name__ == "__main__":
    import sys
    if sys.argv[1:] == ["plano"]:       # solo el plano: basta cuando cambia forest-layout.json
        trail_map()
        sys.exit()
    if sys.argv[1:] == ["torre"]:       # los rótulos de la torre
        wood_sign("torre", "TORRE DE VIGILANCIA")
        wood_sign("torre_i", "TORRE", -1)
        wood_sign("torre_d", "TORRE", 1)
        sys.exit()
    if sys.argv[1:] == ["colonia"]:     # los rótulos de las cabañas del oeste
        for n in range(4, 9): wood_sign(f"cabana{n}", f"CABAÑA {n}")
        wood_sign("cabanas_oeste_i", "CABAÑAS 4-8", -1)
        wood_sign("cabanas_oeste_d", "CABAÑAS 4-8", 1)
        sys.exit()
    if sys.argv[1:] == ["etiqueta"]:
        label07()
        sys.exit()
    label07()
    moss(); logs(); boards(); shingle()
    chain()
    for n, t in (("estacion", "ESTACIÓN FORESTAL 02"), ("comedor", "COMEDOR"), ("cabana1", "CABAÑA 1"), ("cabana2", "CABAÑA 2"), ("cabana3", "CABAÑA 3"),
                 *((f"cabana{n}", f"CABAÑA {n}") for n in range(4, 9)),
                 ("guarda", "GUARDA"), ("embarcadero", "CASA DE BOTES"), ("garaje", "GARAJE"), ("calderas", "CALDERAS"), ("teleferico", "TELEFÉRICO"), ("torre", "TORRE DE VIGILANCIA")):
        wood_sign(n, t)
    for n, t in (("estacion", "ESTACIÓN"), ("comedor", "COMEDOR"), ("cabanas", "CABAÑAS"), ("cabanas_oeste", "CABAÑAS 4-8"), ("lago", "LAGO"), ("antena", "ANTENA"),
                 ("garaje", "GARAJE"), ("calderas", "CALDERAS"), ("bunker", "BÚNKER"), ("teleferico", "TELEFÉRICO"), ("salida", "CARRETERA"), ("torre", "TORRE")):
        wood_sign(n + "_i", t, -1)
        wood_sign(n + "_d", t, 1)
    A, B, R = (176, 138, 62), (92, 148, 150), (176, 74, 58)
    T.sign("control", "C", "SALA DE CONTROL", A)
    T.sign("enfermeria", "E", "ENFERMERÍA", B)
    T.sign("transmision", "T", "TRANSMISIÓN", R)
    T.sign("bunker", "B", "BÚNKER", R)
    T.sign("camara", "F", "CÁMARA FRÍA", B)
    T.warning("sendero", "DE NOCHE", ["NO DEJE EL SENDERO", "NO SIGA LAS LUCES", "NO ESPERE A NADIE"])
    trail_map()
