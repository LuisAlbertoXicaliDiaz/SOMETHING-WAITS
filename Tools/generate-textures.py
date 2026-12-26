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
SHARP = 1                              # cuántas veces más fina que a 1024 (ver at_size)


def noise(freq, seed, octaves=4, stretch=(1, 1)):
    """Ruido de valor periódico (repite sin cortes), 0–1."""
    rng = np.random.default_rng(seed)
    octaves += SHARP - 1                # a más resolución, un grano más fino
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
        x, y, a, l = rng.random() * N, rng.random() * N, rng.random() * np.pi * 2, rng.uniform(*length) * SHARP
        c = int(rng.uniform(60, 220))
        for ox in (0, N, 2 * N):
            for oy in (0, N, 2 * N):
                d.line([(x + ox, y + oy), (x + ox + np.cos(a) * l, y + oy + np.sin(a) * l)], fill=c, width=1)
    return np.asarray(img)[N:2 * N, N:2 * N] / 255.0


def grit(seed):
    """Arenilla y picaduras que solo existen a 2048: es lo que se ve con la cara pegada a la pared. Centrada en 0."""
    if SHARP == 1:
        return np.zeros((N, N))
    return 0.6 * (noise(330, seed, 1) - 0.5) + 0.4 * (noise(700, seed + 1, 1) - 0.5) - 0.5 * step(0.80, 0.90, noise(230, seed + 2, 1))


def color(rgb):
    return np.ones((N, N, 3)) * np.array(rgb)


def mix(a, b, t):
    return a + (b - a) * t[..., None]


def save(name, albedo, height, strength, metallic, smooth, occlusion=None):
    os.makedirs(ROOT, exist_ok=True)
    strength *= SHARP                   # la pendiente se mide entre píxeles: con más píxeles, cada paso es menor
    Image.fromarray((np.clip(albedo, 0, 1) * 255).astype(np.uint8)).save(f"{ROOT}/{name}_color.png", optimize=N <= 1024)
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, 1, 0) - np.roll(height, -1, 0)) * strength   # hacia arriba
    n = np.dstack([-dx, -dy, np.ones_like(dx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(f"{ROOT}/{name}_normal.png", optimize=N <= 1024)
    occ = np.ones((N, N)) if occlusion is None else occlusion
    mask = np.dstack([np.clip(metallic * np.ones((N, N)), 0, 1), np.clip(occ, 0, 1), np.zeros((N, N)), np.clip(smooth * np.ones((N, N)), 0, 1)])
    Image.fromarray((mask * 255).astype(np.uint8), "RGBA").save(f"{ROOT}/{name}_mask.png", optimize=N <= 1024)
    print(name)


def floor_tile():
    s = seams(4, 4, 0.004)
    dirt, fine = noise(4, 1), noise(90, 2, 2)
    stain = step(0.56, 0.72, noise(3, 3, 5))
    checker = ((X * 4).astype(int) + (Y * 4).astype(int)) % 2
    c = mix(color((0.50, 0.53, 0.52)), color((0.40, 0.44, 0.44)), checker * 1.0)
    c *= (0.90 + 0.14 * per_cell(4, 4, 5) + 0.10 * (fine - 0.5))[..., None]
    c = mix(c, color((0.20, 0.19, 0.16)), 0.55 * stain + 0.25 * step(0.45, 0.8, dirt))
    c *= (1 + 0.20 * grit(900))[..., None]
    c = mix(c, color((0.10, 0.10, 0.09)), s * 0.9)
    scr = scratches(7, 160)
    c += (scr * 0.08)[..., None]
    save("floor_tile", c, -s * 1.0 + fine * 0.05 - scr * 0.05 + grit(900) * 0.03, 5, 0, 0.62 - 0.35 * stain - 0.2 * dirt - 0.3 * s - 0.15 * scr, 1 - 0.6 * s)


def tile_wet():
    """Baldosas industriales húmedas con juntas oscuras, manchas de humedad y brillo de agua."""
    s = seams(8, 8, 0.022)
    tile = per_cell(8, 8, 170)
    wet = step(0.42, 0.68, noise(4, 171, 5))
    grime = step(0.55, 0.78, noise(6, 172, 5))
    fine = noise(160, 173, 2)
    c = color((0.46, 0.50, 0.49)) * (0.84 + 0.16 * (tile - 0.5))[..., None]
    c = mix(c, color((0.22, 0.24, 0.20)), grime * 0.55)
    c = mix(c, color((0.30, 0.36, 0.36)), wet * 0.32)
    c = mix(c, color((0.12, 0.13, 0.13)), s * 0.92)
    smooth = np.clip(0.55 + 0.35 * wet - 0.30 * grime - 0.40 * s, 0.05, 0.94)
    save("tile_wet", c, -s * 1.15 + fine * 0.04, 5.5, 0.04 * wet, smooth, 1 - 0.65 * s)


def concrete(name, base, seed, panels=None):
    big, mid, fine = noise(3, seed, 5), noise(14, seed + 1, 4), noise(160, seed + 2, 2)
    pores = step(0.74, 0.80, noise(70, seed + 3, 2))
    cracks = 1 - step(0.0, 0.010, np.abs(noise(4, seed + 4, 5) - 0.5))
    cracks *= step(0.52, 0.66, noise(2, seed + 5, 2))
    c = color(base) * (0.74 + 0.34 * big + 0.16 * (mid - 0.5) + 0.12 * (fine - 0.5))[..., None]
    c *= (1 + 0.42 * grit(seed + 50))[..., None]
    c = mix(c, color((0.10, 0.10, 0.10)), 0.5 * pores + 0.75 * cracks)
    h = mid * 0.4 + fine * 0.15 + grit(seed + 50) * 0.13 - pores * 0.35 - cracks * 0.9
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
    c *= (0.88 + 0.18 * big + 0.06 * (fine - 0.5) + grit(920) * (0.14 + 0.35 * chips))[..., None]
    c = mix(c, color((0.17, 0.13, 0.09)), drip * 0.42)
    c = mix(c, color((0.10, 0.09, 0.07)), grime * 0.6)
    c = mix(c, color((0.36, 0.34, 0.31)), chips * 0.9)
    c = mix(c, color((0.06, 0.06, 0.06)), seam * 0.8)
    h = fine * 0.05 + grit(920) * (0.03 + 0.12 * chips) - chips * 0.5 - seam * 1.2 + base * 0.8 + stripe * 0.15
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


def metal_corrugated():
    """Chapa ondulada industrial con óxido y golpes para contenedores de carga."""
    rib = 0.5 + 0.5 * np.sin(X * 2 * np.pi * 10)
    rib = np.clip((rib - 0.12) / 0.76, 0, 1)
    fine, big = noise(180, 140, 2), noise(5, 141, 5)
    drip = noise(8, 142, 4, (6, 1))
    rust = step(0.50, 0.72, noise(7, 143, 5)) * (0.45 + 0.55 * (1 - rib)) + step(0.66, 0.80, drip) * 0.45
    rust = np.clip(rust, 0, 1)
    wear = step(0.64, 0.70, noise(12, 144, 5)) * rib
    scr = scratches(145, 340)
    c = color((0.76, 0.77, 0.76)) * (0.78 + 0.24 * rib + 0.16 * (big - 0.5))[..., None]
    c = mix(c, color((0.46, 0.47, 0.46)), wear * 0.8)
    c = mix(c, color((0.36, 0.18, 0.09)), rust * 0.78)
    c += (scr * 0.16)[..., None]
    h = rib * 1.15 + fine * 0.06 + rust * 0.16 - wear * 0.25 - scr * 0.14
    occ = 0.68 + 0.32 * rib - rust * 0.12
    save("metal_corrugated", c, h, 5, 0.16 + 0.48 * wear - 0.12 * rust, 0.44 - 0.32 * rust + 0.14 * wear, occ)


def wood_worn():
    """Tablas de madera gastada con vetas, manchas de aceite y rozaduras (suelo de contenedor)."""
    planks = 8
    plank_seam = seams(1, planks, 0.025)
    plank_var = per_cell(1, planks, 150)
    grain = noise(10, 151, 5, (1, 18))
    fine = noise(140, 152, 2, (1, 6))
    stain = step(0.54, 0.76, noise(4, 153, 5))
    scr = scratches(154, 240)
    c = color((0.50, 0.38, 0.26)) * (0.76 + 0.24 * grain + 0.20 * (plank_var - 0.5))[..., None]
    c = mix(c, color((0.18, 0.14, 0.10)), stain * 0.52)
    c = mix(c, color((0.10, 0.08, 0.06)), plank_seam * 0.90)
    c += (scr * 0.10)[..., None]
    h = grain * 0.28 + fine * 0.06 - plank_seam * 1.1 - scr * 0.12
    save("wood_worn", c, h, 4.5, 0, 0.18 - 0.10 * stain + 0.06 * grain, 1 - 0.55 * plank_seam)


def crate_wood():
    """Panel de caja de carga industrial: listones de madera gastada, manchas y marcas de envío."""
    slat = seams(1, 5, 0.022)
    slat_var = per_cell(1, 5, 160)
    grain = noise(12, 161, 4, (1, 16))
    grime = step(0.50, 0.74, noise(5, 162, 5))
    scr = scratches(163, 220)
    c = color((0.58, 0.47, 0.33)) * (0.80 + 0.20 * grain + 0.16 * (slat_var - 0.5))[..., None]
    c = mix(c, color((0.24, 0.19, 0.13)), grime * 0.48)
    c = mix(c, color((0.14, 0.11, 0.08)), slat * 0.85)
    # Marca de plantilla industrial (dos franjas oscuras + flecha de carga arriba).
    band = ((Y > 0.14) & (Y < 0.19) & (X > 0.16) & (X < 0.84)).astype(float)
    tri = ((Y > 0.72) & (Y < 0.86) & (np.abs(X - 0.76) < (0.86 - Y) * 0.45)).astype(float)
    stem = ((Y > 0.62) & (Y < 0.73) & (np.abs(X - 0.76) < 0.022)).astype(float)
    stencil = np.clip(band + tri + stem, 0, 1) * (1 - grime * 0.35)
    c = mix(c, color((0.14, 0.13, 0.11)), stencil * 0.78)
    c += (scr * 0.10)[..., None]
    h = grain * 0.24 - slat * 0.9 - scr * 0.10
    save("crate_wood", c, h, 4, 0, 0.16 - 0.08 * grime, 1 - 0.45 * slat)


def cardboard():
    """Cartón de embalar viejo: ondas del canal, fibras, dobleces, cercos de humedad y roces."""
    flute = 0.5 + 0.5 * np.sin(X * np.pi * 2 * 96)
    fibre, big, fine = noise(26, 181, 4, (1, 9)), noise(3, 182, 5), noise(200, 183, 2)
    damp = noise(3, 184, 6)
    ring = np.exp(-((damp - 0.60) / 0.010) ** 2)
    crease = (1 - step(0.0, 0.007, np.abs(noise(3, 185, 4) - 0.5))) * step(0.50, 0.66, noise(3, 186, 3))
    scr = scratches(187, 170)
    c = color((0.40, 0.285, 0.175)) * (0.78 + 0.26 * fibre + 0.18 * (big - 0.5) + 0.12 * (fine - 0.5) + 0.05 * (flute - 0.5))[..., None]
    c = mix(c, color((0.20, 0.135, 0.08)), 0.50 * step(0.60, 0.70, damp) + 0.45 * ring)
    c = mix(c, color((0.15, 0.10, 0.06)), 0.60 * crease)
    c = mix(c, color((0.56, 0.44, 0.30)), 0.40 * scr)
    save("cardboard", c, flute * 0.10 + fibre * 0.16 + fine * 0.05 - crease * 0.6 - scr * 0.08, 4, 0, 0.12 + 0.05 * fibre, 1 - 0.35 * crease)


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


class Big:
    """Dibuja con las medidas de siempre en un lienzo S veces mayor: el mismo cartel, más nítido."""
    S = 2

    def __init__(self, img):
        self.d = ImageDraw.Draw(img)

    def _k(self, v):
        return [self._k(i) for i in v] if isinstance(v, (tuple, list)) else v * self.S

    def _font(self, f):
        return f.font_variant(size=f.size * self.S)

    def _shape(self, fn, pts, kw):
        if "width" in kw: kw["width"] = int(kw["width"] * self.S)
        pts = self._k([tuple(p) if isinstance(p, (tuple, list)) else p for p in pts])
        fn([tuple(p) if isinstance(p, list) else p for p in pts], **kw)

    def rectangle(self, box, **kw): self._shape(self.d.rectangle, box, kw)
    def ellipse(self, box, **kw): self._shape(self.d.ellipse, box, kw)
    def line(self, pts, **kw): self._shape(self.d.line, pts, {"width": 1, **kw})
    def polygon(self, pts, **kw): self._shape(self.d.polygon, pts, {"width": 1, **kw} if "outline" in kw else kw)
    def text(self, xy, text, font, fill): self.d.text(tuple(self._k(xy)), text, font=self._font(font), fill=fill)
    def textlength(self, text, font): return self.d.textlength(text, font=self._font(font)) / self.S
    def textbbox(self, xy, text, font): return tuple(v / self.S for v in self.d.textbbox(tuple(self._k(xy)), text, font=self._font(font)))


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
    wear(img, sum(map(ord, name))).save(f"{ROOT}/sign_{name}.png", optimize=N <= 1024)


def warning(name, title, lines):
    img = Image.new("RGB", (512 * Big.S, 640 * Big.S), (214, 206, 180))
    d = Big(img)
    d.rectangle((0, 0, 511, 150), fill=(196, 142, 28))
    centered(d, (0, 0, 511, 150), title, fit(d, title, 460, 90), (20, 18, 14))
    d.polygon([(256, 180), (376, 390), (136, 390)], fill=(196, 142, 28), outline=(20, 18, 14))
    d.polygon([(256, 214), (346, 374), (166, 374)], fill=(214, 206, 180))
    centered(d, (136, 240, 376, 380), "!", font(120), (20, 18, 14))
    for i, line in enumerate(lines):
        centered(d, (0, 410 + i * 54, 511, 464 + i * 54), line, fit(d, line, 460, 40), (30, 28, 24))
    d.rectangle((8, 8, 503, 631), outline=(60, 56, 46), width=5)
    wear(img, sum(map(ord, name)), 0.7).save(f"{ROOT}/poster_{name}.png", optimize=N <= 1024)


def floor_plan(name, title, bounds, rooms, doors, crawls, stairs):
    """Plano de evacuación. Medidas en metros del nivel (x, z); el norte, arriba. FloorPlan() del generador usa la misma escala."""
    img = Image.new("RGB", (1024, 1280), (206, 200, 178))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, 1023, 120), fill=(36, 72, 62))
    centered(d, (30, 0, 994, 120), title, fit(d, title, 900, 66), (222, 222, 208))
    x0, x1, z0, z1 = bounds
    s = min(944 / (x1 - x0), 960 / (z1 - z0))
    ox, oy = 512 - (x0 + x1) * 0.5 * s, 640 + (z0 + z1) * 0.5 * s
    X, Z = (lambda x: ox + x * s), (lambda z: oy - z * s)
    ink, paper = (32, 40, 38), (226, 221, 202)
    for text, a, b, c, e in rooms:
        d.rectangle((X(a), Z(e), X(b), Z(c)), fill=paper, outline=ink, width=7)
    for a, b, c, e in stairs:
        d.rectangle((X(a), Z(e), X(b), Z(c)), fill=(168, 178, 160), outline=ink, width=7)
        steps = 9
        for i in range(1, steps):
            y = Z(c + (e - c) * i / steps)
            d.line((X(a) + 5, y, X(b) - 5, y), fill=ink, width=2)
    for pts in crawls:
        for (ax, az), (bx, bz) in zip(pts, pts[1:]):
            n = max(2, int((abs(bx - ax) + abs(bz - az)) / 0.8))
            for i in range(n):
                k, j = i / n, (i + 0.55) / n
                d.line((X(ax + (bx - ax) * k), Z(az + (bz - az) * k), X(ax + (bx - ax) * j), Z(az + (bz - az) * j)), fill=(150, 92, 24), width=9)
    for x, z, w, along_x, locked in doors:
        c = (172, 44, 34) if locked else paper
        h = w * 0.5
        d.line((X(x - h), Z(z), X(x + h), Z(z)) if along_x else (X(x), Z(z - h), X(x), Z(z + h)), fill=c, width=13)
    for text, a, b, c, e in rooms:
        lines = text.split("|")
        size = min(30, *(fit(d, line, (b - a) * s - 18, 30).size for line in lines))
        f = font(size)
        my = (Z(c) + Z(e)) * 0.5
        for i, line in enumerate(lines):
            y = my + (i - (len(lines) - 1) * 0.5) * (size + 4)
            centered(d, (X(a), y - size, X(b), y + size), line, f, ink)
    y = 1176
    f = font(27)
    d.rectangle((44, y + 12, 92, y + 24), fill=(172, 44, 34)); d.text((104, y), "CERRADA", font=f, fill=ink)
    for i in range(3): d.rectangle((300 + i * 18, y + 12, 310 + i * 18, y + 22), fill=(150, 92, 24))
    d.text((362, y), "PASO DE MANTENIMIENTO", font=f, fill=ink)
    d.ellipse((800, y + 4, 826, y + 30), fill=(206, 30, 22)); d.text((838, y), "USTED", font=f, fill=ink)
    d.text((44, 1226), "EN CASO DE CIERRE, NO USE EL ASCENSOR SIN ENERGÍA", font=font(24), fill=(80, 78, 68))
    d.rectangle((6, 6, 1017, 1273), outline=(60, 56, 46), width=6)
    # Papel viejo y oscuro: de cerca, la linterna quema los tonos claros.
    wear(img, sum(map(ord, name)), 0.35).point(lambda v: int(v * 0.42)).save(f"{ROOT}/plan_{name}.png", optimize=N <= 1024)


def floor_plans():
    floor_plan("baja", "PLANTA BAJA", (-27, 67, -33, 64), [
        ("ESCLUSA", -4, 4, -32, -24), ("SEGURIDAD", -6, 6, -24, -14), ("PASILLO", -2, 2, -14, 14), ("LABORATORIO", -20, -2, -6, 5),
        ("", -13, -2, 5, 12), ("DESPACHO", -20, -13, 5, 12), ("ALMACÉN", 2, 16, -14, -2), ("GENERADOR", 2, 16, -2, 10), ("TALLER", 12, 22, -22, -14),
        ("CONTENCIÓN", -12, 6, 14, 26), ("EXTRACCIÓN", 6, 16, 14, 26), ("ASC.", 9.5, 12.5, 26, 29),
        ("VESTUARIOS", -20, -6, -24, -15), ("DORMITORIOS", -20, -6, -15, -6), ("SALA DE|BOMBAS", 16, 30, -14, -1), ("ARCHIVO", 16, 30, -1, 10),
        ("INVERNADERO", 16, 30, 10, 24), ("CRIO-|GENIA", -20, -12, 12, 26),
        ("MUELLE DE CARGA", 36, 66, -32, 22), ("OFICINA", 36, 44, 14, 22), ("", 30, 36, -8.75, -6.75), ("", 19, 21, -26, -22), ("", 19, 36, -28, -26),
        ("RECEPCIÓN|ANIMALES", -14, -2, 32, 46), ("GALERÍA DE JAULAS", -2, 22, 32, 46), ("LAVADO", 22, 36, 32, 46),
        ("CUIDA-|DOR", -14, -6, 46, 62), ("FRIGO-|RÍFICA", -6, 4, 46, 62), ("CORRALES", 4, 24, 46, 62), ("QUIRÓFANO|VET.", 24, 36, 46, 62),
        ("", -14, -12, 26, 32), ("", 25, 27, 24, 32), ("", 46.5, 48.5, 22, 36), ("", 36, 48.5, 36, 38)]
        + [("", x - 0.55, x + 0.55, a, b) for x in (42, 48, 54, 60) for a, b in ((-19, -7), (-3, 9))],
        [(0, -24, 2.4, 1, 0), (-6, -22.4, 1.2, 0, 0), (6, -22.7, 1.2, 0, 0), (0, -14, 1.4, 1, 0), (4.2, -14, 1.2, 1, 0), (13.7, -14, 1.2, 1, 0),
         (-2, -2, 1.2, 0, 0), (-2, 8, 1.2, 0, 0), (2, -6, 1.2, 0, 0), (2, 6, 1.4, 0, 0), (-10.75, -6, 1.2, 1, 0), (-16.9, 12, 1.2, 1, 1), (9, -2, 1.2, 1, 1),
         (16, -8.95, 1.2, 0, 0), (16, 6.5, 1.4, 0, 0), (0, 14, 2.4, 1, 1), (11, 26, 1.9, 1, 1), (-12, 20, 2.0, 0, 1), (6, 20, 1.4, 0, 0), (16, 20, 2.0, 0, 1),
         (-9, -15, 1.2, 1, 0), (26, -1, 1.2, 1, 0), (22, 10, 1.4, 1, 1), (30, 1.5, 1.2, 0, 0), (-15.5, 5, 1.2, 1, 1), (-7.5, 5, 10.2, 1, 0), (-20, 13, 1.2, 0, 1),
         (30, -7.75, 1.2, 0, 0), (36, -7.75, 1.2, 0, 0), (20, -22, 1.2, 1, 0), (36, -27, 1.4, 0, 0), (41.5, 14, 1.2, 1, 0),
         (-13, 26, 1.2, 1, 1), (-13, 32, 1.2, 1, 1), (26, 24, 1.2, 1, 1), (26, 32, 1.2, 1, 0), (47.5, 22, 1.4, 1, 0), (36, 37, 1.4, 0, 0),
         (-2, 38, 1.4, 0, 0), (22, 38, 1.4, 0, 0), (-10, 46, 1.2, 1, 0), (-4, 46, 1.2, 1, 0), (6, 46, 1.4, 1, 0), (16, 46, 1.4, 1, 0), (29, 46, 1.4, 1, 0),
         (-6, 54, 1.2, 0, 0), (4, 54, 1.4, 0, 0), (24, 54, 1.4, 0, 0)],
        [[(-4, -14), (-4, -6)], [(22, -18.5), (25, -18.5), (25, -14)], [(11.2, 45), (11.2, 47)], [(33.8, 45), (33.8, 47)], [(21, 34), (23, 34)]],
        [(6, 12, -24, -14), (30, 36, 0, 10), (-26, -20, 12, 22), (-11.4, -9.8, -12.8, -7.6), (16.4, 18.6, -7.8, -1.4)])
    floor_plan("alta", "PLANTA SUPERIOR", (-27, 43, -27, 25), [
        ("RECEPCIÓN", 12, 20, -24, -14), ("QUIRÓFANO", 20, 30, -24, -14), ("DEPÓSITO", 6, 18, -14, -4), ("OBSERVACIÓN", 6, 18, -4, 10),
        ("PASILLO", 18, 22, -14, 10), ("ALA|TÉCNICA", 22, 30, -14, -2), ("CRUCE", 22, 30, -2, 3), ("DIRECCIÓN", 22, 30, 3, 10),
        ("CELDAS", -19, -4, -9, 2), ("TERAPIA", -19, -4, -24, -9), ("", -4, -1, -24, 2), ("ARCHIVO|MÉDICO", -1, 3.1, -24, -9), ("", -1, 6, -8, -5),
        ("SUB-|ESTACIÓN", -4, 6, 2, 15), ("GALERÍA", -20, -4, 12, 15), ("MUESTRAS", 30, 36, -14, 0), ("ENTRE-|PLANTA", 36, 41.2, -3, 13)],
        [(12, -22.3, 1.2, 0, 0), (20, -19, 1.4, 0, 0), (19, -14, 1.2, 1, 0), (26, -14, 1.2, 1, 0), (18, -9, 1.4, 0, 0), (18, 3, 1.2, 0, 1), (9, -4, 1.2, 1, 1),
         (22, -6, 1.8, 0, 0), (22, 0.5, 2.2, 0, 0), (22, 7.8, 1.2, 0, 1), (26, 3, 1.2, 1, 1), (30, 1.5, 1.2, 0, 0), (6, 3.7, 1.2, 0, 0), (-4, 13.5, 1.8, 0, 0), (-20, 13.5, 1.2, 0, 0),
         (-2.5, 2, 1.2, 1, 1), (-4, -3, 1.2, 0, 0), (-4, -16, 1.2, 0, 0), (-1, -6.5, 1.2, 0, 0), (6, -6.5, 1.2, 0, 0), (-1, -13, 1.2, 0, 0), (-11, -9, 1.2, 1, 0),
         (30, -12.7, 1.2, 0, 0), (34.5, 0, 1.2, 1, 0), (36, 1.5, 1.2, 0, 0), (39.4, 9.6, 1.0, 0, 0)],
        [[(6, -10.5), (4.5, -10.5), (4.5, -25.5), (26.4, -25.5), (26.4, -24)], [(15.4, -25.5), (15.4, -24)], [(4.5, -17), (3.1, -17)], [(30, -19), (37.2, -19), (37.2, -3)]],
        [(6, 12, -24, -14), (30, 36, 0, 10), (-26, -20, 12, 22), (39.6, 40.8, -9.5, -3)])
    floor_plan("sotano", "SÓTANO · PLANTA -1", (-22, 32, -26, 14), [
        ("TALLER|MANT.", -20, -4, -24, -6), ("ARCHIVO|HUNDIDO", -20, -4, -6, 12), ("CISTERNA", -4, 14, -24, -6),
        ("GALERÍA DE|TUBERÍAS", -4, 14, -6, 12), ("CUADROS|ELÉCTRICOS", 14, 30, -24, -10), ("SALA DE|ACHIQUE", 14, 30, -10, 12)],
        [(-12, -6, 1.4, 1, 0), (-4, -15, 1.4, 0, 0), (-4, 3, 1.4, 0, 0), (5, -6, 1.6, 1, 0), (14, -15, 1.4, 0, 0), (14, 3, 1.4, 0, 0), (22, -10, 1.4, 1, 0)],
        [[(-5, -4), (-3, -4)]],
        [(-11.4, -9.8, -12.8, -7.6), (16.4, 18.6, -7.8, -1.4)])


# ---------------- Ala oeste: pacientes, terapia y archivo médico ----------------

# Trazos de cada letra en una caja de 1 × 1 (y hacia abajo): así las pintadas no dependen de ninguna fuente.
STROKES = {
    "A": [[(0, 1), (0.5, 0), (1, 1)], [(0.2, 0.62), (0.8, 0.6)]], "D": [[(0.05, 0), (0, 1), (0.7, 0.85), (0.95, 0.45), (0.65, 0.08), (0.05, 0)]],
    "E": [[(0.9, 0.02), (0.05, 0), (0, 1), (0.95, 0.97)], [(0.03, 0.5), (0.7, 0.48)]], "M": [[(0, 1), (0.1, 0), (0.5, 0.6), (0.9, 0), (1, 1)]],
    "N": [[(0, 1), (0.05, 0), (0.9, 1), (0.95, 0)]], "O": [[(0.5, 0), (0.05, 0.35), (0.1, 0.8), (0.5, 1), (0.92, 0.75), (0.9, 0.25), (0.5, 0)]],
    "R": [[(0, 1), (0.05, 0), (0.8, 0.1), (0.8, 0.42), (0.05, 0.52), (0.95, 1)]], "S": [[(0.92, 0.12), (0.4, 0), (0.08, 0.25), (0.85, 0.65), (0.6, 0.98), (0.05, 0.88)]],
    "T": [[(0, 0.03), (1, 0)], [(0.5, 0), (0.48, 1)]], "U": [[(0, 0), (0.08, 0.85), (0.5, 1), (0.9, 0.82), (0.97, 0)]],
    "Á": [[(0, 1), (0.5, 0), (1, 1)], [(0.2, 0.62), (0.8, 0.6)], [(0.5, -0.12), (0.75, -0.32)]],
}


def scrawl(name, lines, seed, aspect=2.0):
    """Pintada con los dedos: letras desiguales y churretes. La imagen es cuadrada; en la pared mide aspect × 1."""
    rng = np.random.default_rng(seed)
    w, h = int(N * aspect), N
    img = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(img)
    row = h * 0.86 / len(lines)
    for r, text in enumerate(lines):
        cell = min(w * 0.90 / len(text), row * 0.85)
        x, top = (w - cell * len(text)) / 2, h * 0.07 + r * row + row * 0.24
        for ch in text:
            if ch != " ":
                sx, sy, dy = cell * (0.66 + rng.random() * 0.12), row * (0.56 + rng.random() * 0.1), rng.normal() * row * 0.03
                for line in STROKES[ch]:
                    pts = [(x + a * sx + rng.normal() * cell * 0.02, top + dy + b * sy) for a, b in line]
                    for k in range(3):  # tres dedos
                        o = (k - 1) * cell * 0.045
                        d.line([(a + o, b + o * 0.6) for a, b in pts], fill=235 - 30 * k, width=int(cell * 0.055), joint="curve")
                    if rng.random() < 0.75:
                        a, b = pts[-1]
                        d.line([(a, b), (a + rng.normal() * 4, b + row * (0.08 + rng.random() * 0.22))], fill=170, width=max(3, int(cell * 0.022)))
            x += cell
    m = np.asarray(img.filter(ImageFilter.GaussianBlur(2)).resize((N, N), Image.LANCZOS)).astype(float) / 255
    blood_decal(name, (0.17, 0.018, 0.012), m * step(0.26, 0.46, noise(70, seed, 3) * 0.6 + noise(14, seed + 1, 4) * 0.5), 0.25, seed + 2)


def tally():
    """Días contados a arañazos en el yeso: grupos de cinco que se van torciendo."""
    rng = np.random.default_rng(841)
    img = Image.new("L", (N, N), 0)
    d = ImageDraw.Draw(img)
    for r in range(6):
        x, mess = N * 0.07, r / 5
        while x < N * (0.90 - 0.25 * rng.random() * (r == 5)):
            y, h = N * (0.07 + r * 0.15) + rng.normal() * 6, N * 0.095
            for i in range(4):
                a = x + i * N * 0.021
                d.line([(a + rng.normal() * 3, y + rng.normal() * 9 * mess), (a + rng.normal() * (3 + 9 * mess), y + h + rng.normal() * 9)], fill=220, width=5)
            if rng.random() > 0.12:
                d.line([(x - N * 0.012, y + h * 0.82), (x + N * 0.078, y + h * 0.2)], fill=235, width=5)
            x += N * 0.115
    m = np.asarray(img.filter(ImageFilter.GaussianBlur(1.2))).astype(float) / 255
    decal("tally", (0.13, 0.10, 0.08), m * step(0.30, 0.50, noise(90, 842, 3) * 0.6 + noise(20, 843, 3) * 0.5), 0.15, 844)


def blackboard():
    """Pizarra de la sala de terapia: el orden del día, y debajo lo que nadie ha conseguido borrar."""
    w, h = 1536, 768
    rng = np.random.default_rng(851)
    img = Image.new("RGB", (w, h), (24, 40, 34))
    d = ImageDraw.Draw(img, "RGBA")
    for _ in range(46):  # pasadas de borrador
        x, y, l = rng.integers(-100, w), rng.integers(0, h), rng.integers(200, 700)
        d.line([(x, y), (x + l, y + rng.integers(-60, 60))], fill=(150, 165, 155, 9), width=int(rng.integers(30, 90)))
    chalk = (214, 216, 204)
    def write(text, x, y, size, tilt=0.0, fill=chalk, shake=1.6):
        for i, ch in enumerate(text):
            f = font(int(size * (0.94 + rng.random() * 0.12)), False)
            d.text((x, y + tilt * i + rng.normal() * shake), ch, font=f, fill=fill + (int(190 + rng.random() * 50),))
            x += d.textlength(ch, font=f) + 2
    write("SESIÓN 14 · GRUPO B", 60, 36, 62)
    d.line([(60, 118), (760, 112)], fill=chalk + (200,), width=5)
    for i, t in enumerate(["1. Di tu nombre.", "2. Di qué has soñado.", "3. No mires la silla vacía."]): write(t, 80, 150 + i * 74, 50)
    d.line([(84, 372), (700, 364)], fill=chalk + (210,), width=7)  # tachado
    d.line([(84, 380), (690, 384)], fill=chalk + (190,), width=6)
    for i in range(7): write("LA SILLA NO ESTÁ VACÍA", 70 + i * 26, 408 + i * 46, 44 + i * 2, 0.35 * i, shake=1.5 + i * 1.3)
    # La silla, dibujada a la derecha; encima, algo alto que no cabe en el marco.
    def chalkline(pts, wd=6):
        for _ in range(2): d.line([(a + rng.normal() * 2, b + rng.normal() * 2) for a, b in pts], fill=chalk + (200,), width=wd, joint="curve")
    chalkline([(1130, 700), (1130, 560), (1290, 560), (1290, 700)]); chalkline([(1290, 560), (1290, 400)]); chalkline([(1130, 560), (1160, 590), (1320, 590), (1290, 560)])
    for i in range(60):
        a = rng.random() * 6.28
        chalkline([(1215 + np.cos(a) * 62, 300 + i * 4.2), (1215 - np.cos(a) * 70, 306 + i * 4.2)], 3)
    chalkline([(1215 + np.cos(a) * 74, 210 + np.sin(a) * 96) for a in np.linspace(0, 6.4, 30)], 7)
    for s in (-1, 1): d.ellipse([1215 + s * 28 - 13, 184, 1215 + s * 28 + 13, 216], fill=chalk + (235,))
    grit_ = Image.fromarray((np.clip(noise(260, 852, 2), 0, 1) * 255).astype(np.uint8)).resize((w, h))
    a = np.asarray(img).astype(float) * (0.80 + 0.34 * np.asarray(grit_).astype(float)[..., None] / 255)
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(f"{ROOT}/pizarra_terapia.png")


def team_board():
    """Corcho del archivo médico: las fichas de los seis que acaban de entrar, con fecha de hace años."""
    w, h = 1536, 1024
    rng = np.random.default_rng(861)
    n = Image.fromarray((np.clip(noise(170, 862, 3), 0, 1) * 255).astype(np.uint8)).resize((w, h))
    a = np.asarray(n).astype(float)[..., None] / 255
    img = Image.fromarray((np.clip(np.array([0.50, 0.35, 0.21]) * (0.55 + 0.75 * a), 0, 1) * 255).astype(np.uint8)).convert("RGBA")
    photos = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(ROOT))), "Resources", "UI", "Expediente")
    pins = []
    def stick(card, x, y, tilt):
        shadow = Image.new("RGBA", card.size, (0, 0, 0, 120)).rotate(tilt, expand=True, resample=Image.BICUBIC).filter(ImageFilter.GaussianBlur(5))
        img.alpha_composite(shadow, (x + 7, y + 9))
        img.alpha_composite(card.rotate(tilt, expand=True, resample=Image.BICUBIC), (x, y))
    people = [("tecnico", "HERRERA, T."), ("medico", "VIDAL, E."), ("investigador", "SALAS, H."), ("explorador", "ROJAS, D."), ("comunicador", "MONTES, V."), ("logistica", "CRUZ, M.")]
    for i, (role, name) in enumerate(people):
        photo = Image.open(os.path.join(photos, f"ficha_{role}.png")).convert("RGB").resize((224, 280), Image.LANCZOS)
        card = Image.new("RGBA", (256, 356), (214, 208, 188, 255))
        card.paste(photo, (16, 16))
        d = ImageDraw.Draw(card)
        centered(d, (0, 298, 256, 328), name, font(26), (34, 30, 28))
        centered(d, (0, 326, 256, 350), ["APTO", "APTA", "APTO", "APTO", "APTA", "APTO"][i], font(20), (150, 34, 26))
        x, y = 70 + (i % 3) * 330 + int(rng.normal() * 10), 60 + (i // 3) * 470 + int(rng.normal() * 14)
        stick(card, x, y, rng.normal() * 3.5)
        pins.append((x + 132, y + 16))
    paper = Image.new("RGBA", (330, 430), (206, 200, 176, 255))
    d = ImageDraw.Draw(paper)
    d.text((22, 20), "ADMISIÓN", font=font(38), fill=(34, 30, 28))
    for i, t in enumerate(["Grupo C · seis plazas", "", "Fecha de selección:", "hace tres años", "", "No avisar.", "Vendrán solos."]): d.text((22, 84 + i * 42), t, font=font(26, False), fill=(40, 38, 46))
    d.ellipse([170, 330, 316, 412], outline=(150, 34, 26), width=6)
    stick(paper, 1130, 90, -4)
    pins.append((1290, 112))
    empty = Image.new("RGBA", (256, 330), (214, 208, 188, 255))
    d = ImageDraw.Draw(empty)
    d.rectangle((16, 16, 239, 260), fill=(20, 18, 18))
    for s in (-1, 1): d.ellipse([128 + s * 26 - 7, 118, 128 + s * 26 + 7, 132], fill=(196, 190, 170))
    centered(d, (0, 272, 256, 320), "07", font(44), (150, 34, 26))
    stick(empty, 1170, 610, 5)
    pins.append((1310, 632))
    d = ImageDraw.Draw(img)
    for p in pins[:-1]:  # hilo rojo: todos acaban en el 07
        q = pins[-1]
        mid = ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2 + 26)
        d.line([(p[0] * (1 - t) ** 2 + 2 * mid[0] * t * (1 - t) + q[0] * t * t, p[1] * (1 - t) ** 2 + 2 * mid[1] * t * (1 - t) + q[1] * t * t) for t in np.linspace(0, 1, 24)], fill=(150, 24, 20, 255), width=5)
    for x, y in pins:
        d.ellipse([x - 11, y - 11, x + 11, y + 11], fill=(172, 30, 24, 255))
        d.ellipse([x - 5, y - 7, x + 1, y - 1], fill=(236, 150, 140, 255))
    wear(img.convert("RGB"), 863, 0.0).save(f"{ROOT}/tablero_equipo.png")


def west_wing():
    B, R, A = (92, 148, 150), (176, 74, 58), (176, 138, 62)
    sign("celdas", "Q", "CELDAS", R)
    sign("terapia", "R", "TERAPIA", B)
    sign("archivo_medico", "S", "ARCHIVO MÉDICO", A)
    sign("ala_oeste", "Q", "ALA OESTE", R)
    warning("aislamiento", "AISLAMIENTO", ["NO ABRA LA CELDA", "AUNQUE LE LLAMEN", "POR SU NOMBRE"])
    tally()
    scrawl("no_duermas", ["NO", "DUERMAS"], 871, 1.7)
    scrawl("esta_dentro", ["ESTÁ DENTRO"], 881, 3.4)
    blackboard()
    team_board()


def screen(name, draw_fn, tint):
    img = Image.new("RGB", (512 * Big.S, 320 * Big.S), tuple(int(c * 0.06) for c in tint))
    d = Big(img)
    draw_fn(d, tint)
    glow = img.filter(ImageFilter.GaussianBlur(5 * Big.S))
    a = np.clip(np.asarray(img).astype(float) + np.asarray(glow) * 0.7, 0, 255)
    a[np.arange(len(a)) // Big.S % 3 == 0] *= 0.72
    Image.fromarray(a.astype(np.uint8)).save(f"{ROOT}/screen_{name}.png", optimize=N <= 1024)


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

    def barrier(d, c):
        centered(d, (0, 14, 511, 100), "CARRETERA", mono(60), c)
        d.rectangle((96, 150, 132, 214), fill=c)
        d.line((114, 158, 420, 112), fill=c, width=12)
        centered(d, (0, 226, 511, 304), "ABRIR BARRERA", mono(44), c)

    screen("wave", wave, (90, 235, 150))
    screen("log", log, (240, 170, 70))
    screen("access", access, (90, 190, 240))
    screen("lift", lift, (240, 110, 80))
    screen("barrier", barrier, (240, 150, 60))


def icons():
    def icon(name, fn):
        s = 4
        img = Image.new("RGBA", (128 * s, 128 * s), (0, 0, 0, 0))
        fn(ImageDraw.Draw(img), s)
        img.resize((128, 128), Image.LANCZOS).save(f"{ROOT}/icon_{name}.png", optimize=N <= 1024)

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


def guest_skin():
    """Piel de El Huésped: blanca como cera vieja, cuarteada, con cercos amarillentos y venas que se transparentan."""
    big, mid, fine = noise(3, 611, 5), noise(14, 612, 4), noise(140, 613, 2)
    crack = 1 - step(0.0, 0.012, np.abs(noise(11, 614, 4) - 0.5))
    crack *= step(0.46, 0.66, noise(4, 615, 3))
    veins = (1 - step(0.0, 0.02, np.abs(noise(5, 616, 4) - 0.5))) * step(0.45, 0.65, noise(3, 617, 3))
    c = mix(color((0.83, 0.80, 0.73)), color((0.60, 0.55, 0.44)), step(0.42, 0.78, big))
    c = mix(c, color((0.47, 0.42, 0.45)), 0.40 * veins)
    c = mix(c, color((0.42, 0.28, 0.23)), 0.35 * step(0.62, 0.82, mid))
    c = mix(c, color((0.22, 0.17, 0.15)), 0.75 * crack)
    c *= (0.93 + 0.12 * (fine - 0.5))[..., None]
    save("guest_skin", c, fine * 0.10 - crack * 0.8 + veins * 0.12 + mid * 0.2, 4, 0, 0.46 + 0.16 * (mid - 0.5) - 0.2 * crack, 1 - 0.5 * crack)


def gown():
    """Algodón viejo: pliegues, agua seca y mugre. Manchas con borde blando, sin dibujo reconocible al repetirse."""
    weave = 0.5 + 0.25 * np.sin(X * N * 0.8) + 0.25 * np.sin(Y * N * 0.8)
    big, mid, folds, dirt = noise(3, 621, 6), noise(7, 622, 6), noise(7, 623, 4, stretch=(4, 1)), noise(5, 624, 6)
    c = mix(color((0.76, 0.75, 0.69)), color((0.52, 0.47, 0.36)), step(0.45, 0.85, big))
    ring = np.exp(-((mid - 0.60) / 0.012) ** 2)
    c = mix(c, color((0.40, 0.32, 0.20)), 0.40 * ring + 0.22 * step(0.60, 0.70, mid))
    c = mix(c, color((0.20, 0.17, 0.13)), 0.45 * step(0.55, 0.80, dirt))
    c = mix(c, color((0.22, 0.05, 0.035)), 0.75 * step(0.67, 0.78, noise(4, 625, 6)))
    c *= (0.80 + 0.26 * folds + 0.06 * (weave - 0.5))[..., None]
    save("gown", c, folds * 1.4 + weave * 0.03, 4, 0, 0.14, 0.75 + 0.25 * folds)


def at_size(size, sharp=False):
    """Cambia la resolución de trabajo. Con sharp añade grano fino y conserva el relieve: suelos, paredes y sangre a 2048."""
    global N, X, Y, V, SHARP
    SHARP = size // 1024 if sharp else 1
    N = size
    Y, X = np.mgrid[0:N, 0:N] / N
    V = 1 - Y


def guest_face():
    """Cara de El Huésped desplegada: ángulo alrededor de la cabeza (±2,1 rad) y altura. Coincide con GuestFactory."""
    ang, y = (X - 0.5) * 4.2, 1.77 + 0.36 * V
    a = np.abs(ang)
    big, mid, fine, pore = noise(4, 801, 6), noise(16, 802, 5), noise(160, 803, 3), noise(420, 804, 2)
    warp = (noise(7, 805, 5) - 0.5)
    c = mix(color((0.80, 0.79, 0.75)), color((0.60, 0.58, 0.52)), step(0.38, 0.78, big))
    c = mix(c, color((0.52, 0.50, 0.55)), 0.35 * step(0.50, 0.78, mid))
    # Venas: azuladas, ramificadas, más densas en sienes y mandíbula.
    v1 = 1 - step(0.0, 0.020, np.abs(noise(6, 806, 5) - 0.5))
    v2 = 1 - step(0.0, 0.022, np.abs(noise(11, 807, 5) - 0.5))
    where = step(0.30, 0.75, a) * 0.8 + step(2.02, 2.07, y) * 0.6
    veins = np.clip(v1 * 0.8 + v2 * 0.5, 0, 1) * np.clip(where, 0.12, 1)
    c = mix(c, color((0.30, 0.27, 0.36)), 0.50 * veins)
    # Cuencas: negras por dentro, moradas alrededor, y lo que ha resbalado de ellas.
    dx, dy = (a - 0.352) * 0.098, y - 1.972
    d = np.hypot(dx, dy * np.where(dy < 0, 0.82, 1.10)) + warp * 0.012
    c = mix(c, color((0.25, 0.14, 0.17)), 0.90 * np.exp(-(d / 0.041) ** 2))
    c = mix(c, color((0.030, 0.014, 0.016)), 0.98 * (1 - step(0.021, 0.036, d)))
    drip = step(0.50, 0.66, noise(64, 808, 3, stretch=(1, 0.05)) + 0.10 * (1 - np.abs(dx) / 0.02))
    tears = drip * np.exp(-(dx / 0.013) ** 2) * step(1.885, 1.95, y + 0.02 * warp) * (1 - step(1.955, 1.972, y))
    c = mix(c, color((0.045, 0.018, 0.018)), 0.85 * tears)
    # Boca: carne viva en el borde, sangre vieja alrededor y barbilla empapada.
    t = np.clip(np.sin(a) * 0.098 / 0.066, 0, 1.6)
    center = 1.858 + 0.048 * t ** 2
    h = 0.021 * np.clip(1 - t ** 2, 0, 1) ** 0.6
    out = np.abs(y - center) - h + np.clip(t - 1, 0, 1) * 0.05
    c = mix(c, color((0.34, 0.10, 0.09)), 0.85 * np.exp(-(np.clip(out + warp * 0.008, 0, 1) / 0.011) ** 2))
    c = mix(c, color((0.13, 0.016, 0.014)), 0.95 * np.exp(-(np.clip(out + warp * 0.010, 0, 1) / 0.0048) ** 2))
    run = step(0.46, 0.60, noise(70, 809, 3, stretch=(1, 0.06))) * (y < center) * (1 - step(0.80, 1.05, t))
    c = mix(c, color((0.12, 0.014, 0.012)), 0.88 * run * step(1.775, 1.80, y + warp * 0.03))
    spat = step(0.70, 0.74, noise(90, 810, 2)) * np.exp(-(np.clip(out, 0, 1) / 0.032) ** 2)
    c = mix(c, color((0.15, 0.02, 0.016)), 0.8 * spat)
    # Frente: rajas finas y cuero cabelludo sucio.
    crack = (1 - step(0.0, 0.010, np.abs(noise(9, 811, 5) - 0.5))) * step(0.48, 0.64, noise(5, 812, 3))
    c = mix(c, color((0.16, 0.10, 0.09)), 0.80 * crack)
    c = mix(c, color((0.22, 0.20, 0.19)), 0.70 * step(2.075, 2.115, y + warp * 0.03))
    c *= (0.90 + 0.16 * (fine - 0.5) + 0.12 * (pore - 0.5))[..., None]
    # Relieve: poros, arrugas de la frente, patas de gallo y pliegues que tiran hacia la boca.
    lines = np.sin((y + warp * 0.012) * 620) * np.exp(-((y - 2.035) / 0.022) ** 2) * (1 - step(0.35, 0.6, a))
    crow = np.sin((np.arctan2(dy, dx) + warp * 0.6) * 22) * np.exp(-((d - 0.034) / 0.012) ** 2)
    pull = np.sin((ang + warp * 0.10) * 120) * np.exp(-((np.clip(out, 0, 1) - 0.009) / 0.009) ** 2)
    height = fine * 0.10 + pore * 0.16 + mid * 0.45 + veins * 0.22 - crack * 1.1 + lines * 0.42 + crow * 0.22 + pull * 0.30
    wet = np.clip(run + np.exp(-(np.clip(out, 0, 1) / 0.010) ** 2) + tears, 0, 1)
    save("guest_face", c, height, 5, 0, 0.25 + 0.16 * (mid - 0.5) + 0.40 * wet - 0.15 * (1 - step(0.021, 0.040, d)), 1 - 0.6 * crack - 0.5 * (1 - step(0.016, 0.034, d)))


def guest_robe():
    """Bata de El Huésped desplegada: ángulo alrededor del cuerpo y altura (0–1,65 m)."""
    front, y = np.abs(X - 0.5) * 2 * np.pi, V * 1.65
    weave = 0.5 + 0.25 * np.sin(X * N * 1.6) + 0.25 * np.sin(Y * N * 1.6)
    big, mid, fine = noise(4, 821, 6), noise(9, 822, 6), noise(120, 823, 3)
    warp = noise(6, 824, 6) - 0.5
    c = mix(color((0.74, 0.73, 0.68)), color((0.50, 0.46, 0.37)), step(0.42, 0.82, big))
    ring = np.exp(-((mid - 0.58) / 0.010) ** 2)
    c = mix(c, color((0.38, 0.31, 0.21)), 0.45 * ring + 0.20 * step(0.58, 0.68, mid))
    # El bajo arrastra: barro, humedad y sangre absorbida.
    hem = 1 - step(0.02, 0.50, y + warp * 0.35)
    c = mix(c, color((0.115, 0.090, 0.070)), 0.92 * hem)
    c = mix(c, color((0.13, 0.025, 0.020)), 0.65 * (1 - step(0.10, 0.34, y + warp * 0.30)) * step(0.45, 0.60, noise(5, 825, 5)))
    # Lo que le ha caído de la boca: salpica el pecho a rachas y chorrea; nada de bordes limpios.
    tear, rag = noise(15, 830, 6) - 0.5, noise(34, 831, 5) - 0.5
    streak = noise(52, 826, 4, stretch=(1, 0.04)) * 0.55 + noise(17, 827, 4, stretch=(1, 0.09)) * 0.45
    side = front + warp * 2.4 + tear * 1.3
    reach = step(0.62, 1.50, y + warp * 0.55 + tear * 0.30) * np.exp(-(side / 0.75) ** 2)
    blood = step(0.66, 0.76, streak * 0.80 + reach * 0.50 + rag * 0.22)
    soak = step(0.58, 0.95, reach * 0.95 + tear * 0.9 + rag * 0.5 + warp * 0.5)
    blood = np.clip(blood * step(0.05, 0.25, reach) + soak, 0, 1)
    c = mix(c, color((0.17, 0.026, 0.020)), 0.93 * blood)
    c = mix(c, color((0.060, 0.010, 0.010)), 0.60 * soak * step(0.45, 0.65, mid))
    spat = step(0.715, 0.745, noise(60, 828, 2)) * np.exp(-((front) / 1.1) ** 2) * step(0.3, 0.8, y)
    c = mix(c, color((0.16, 0.024, 0.018)), 0.85 * spat)
    c *= (0.90 + 0.14 * (fine - 0.5) + 0.05 * (weave - 0.5))[..., None]
    save("guest_robe", c, weave * 0.05 + fine * 0.16 + mid * 0.8 + noise(30, 829, 4, stretch=(1, 0.3)) * 0.5, 4, 0, 0.12 + 0.38 * soak + 0.10 * hem, 0.92 + 0.08 * big)


def guest_hand():
    """Manos: v = 0 en la muñeca, v = 1 en la punta. La piel se va muriendo hacia los dedos."""
    mid, fine, warp = noise(8, 841, 6), noise(150, 842, 3), noise(6, 843, 5) - 0.5
    veins = 1 - step(0.0, 0.03, np.abs(noise(6, 844, 4, stretch=(1, 0.4)) - 0.5))
    c = mix(color((0.74, 0.72, 0.68)), color((0.48, 0.43, 0.43)), step(0.35, 0.75, mid))
    c = mix(c, color((0.28, 0.25, 0.34)), 0.5 * veins)
    c = mix(c, color((0.20, 0.10, 0.11)), 0.85 * step(0.22, 0.62, V + warp * 0.35))
    c = mix(c, color((0.040, 0.024, 0.026)), 0.96 * step(0.42, 0.88, V + warp * 0.30))
    c *= (0.90 + 0.2 * (fine - 0.5))[..., None]
    save("guest_hand", c, fine * 0.3 + mid * 0.6 + veins * 0.5 + 0.06 * np.sin((V + warp * 0.05) * 210), 5, 0, 0.36 + 0.24 * step(0.45, 0.9, V))


def guest_eye():
    """Ojo visto de frente: esclerótica inyectada en sangre, iris velado y pupila diminuta."""
    x, y = (X - 0.5) * 2, (V - 0.5) * 2
    r, t = np.hypot(x, y), np.arctan2(y, x)
    warp = noise(6, 851, 5) - 0.5
    c = mix(color((0.80, 0.76, 0.64)), color((0.56, 0.42, 0.32)), step(0.45, 0.95, r + warp * 0.2))
    branch = 1 - step(0.0, 0.030, np.abs(noise(8, 852, 5) - 0.5))
    c = mix(c, color((0.50, 0.05, 0.04)), 0.85 * branch * step(0.34, 0.75, r))
    c = mix(c, color((0.30, 0.03, 0.03)), 0.80 * step(0.70, 0.98, r + warp * 0.2))
    fibre = 0.5 + 0.5 * np.sin(t * 46 + warp * 9)
    iris = 1 - step(0.285, 0.315, r)
    c = mix(c, mix(color((0.62, 0.64, 0.58)), color((0.26, 0.29, 0.27)), fibre * 0.6 + step(0.20, 0.30, r) * 0.5), iris)
    c = mix(c, color((0.004, 0.004, 0.004)), 1 - step(0.095, 0.115, r))
    save("guest_eye", c, warp * 0.5 + branch * 0.15, 3, 0, 0.96)


def guest_tooth():
    """Diente: v = 0 en la encía, v = 1 en la punta."""
    streak, mid = noise(20, 861, 4, stretch=(1, 0.06)), noise(6, 862, 5)
    c = mix(color((0.16, 0.055, 0.030)), color((0.50, 0.38, 0.20)), step(0.02, 0.22, V + 0.16 * (streak - 0.5)))
    c = mix(c, color((0.72, 0.66, 0.50)), step(0.25, 0.75, V))
    c = mix(c, color((0.28, 0.18, 0.08)), 0.65 * step(0.52, 0.72, streak) * (1 - step(0.6, 1.0, V)))
    c = mix(c, color((0.20, 0.02, 0.015)), 0.75 * step(0.60, 0.70, mid))
    save("guest_tooth", c, streak * 0.8, 3, 0, 0.80)


def hair():
    """Pelo negro mojado: hebras verticales."""
    strand = noise(150, 631, 3, stretch=(1, 0.02)) * 0.6 + noise(48, 632, 3, stretch=(1, 0.04)) * 0.4
    s = step(0.30, 0.70, strand)
    c = color((0.035, 0.030, 0.030)) * (0.35 + 0.9 * s)[..., None]
    save("hair", c, s * 1.6, 5, 0, 0.20 + 0.34 * s, 0.45 + 0.55 * s)


# ---------------- Manchas con transparencia ----------------

def blur(a, share):
    """Desenfoque con el radio en partes de la imagen."""
    return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(share * N))).astype(float) / 255


def blood_decal(name, rgb, alpha, dark, seed):
    """Sangre a 2048: reborde seco y más oscuro, coágulos, zonas finas que dejan ver el suelo y relieve propio."""
    a = np.clip(alpha, 0, 1)
    a = step(0.26, 0.54, a + (noise(120, seed + 3, 3) - 0.5) * 1.6 * a * (1 - a))  # borde definido y algo mordido
    a = a * step(0.0, 0.04, np.minimum(np.minimum(X, 1 - X), np.minimum(Y, 1 - Y)))
    depth = blur(a, 0.010)              # cuánto hay: poca junto al borde, mucha en el centro
    rim = a * np.clip(1 - np.abs(depth - 0.62) * 5, 0, 1)
    clots, grain = step(0.56, 0.72, noise(18, seed + 1, 5)) * depth, noise(24, seed, 5)
    c = color(rgb) * (1.12 - dark * step(0.5, 1.0, depth) - 0.30 * (grain - 0.5) - 0.45 * rim - 0.35 * clots)[..., None]
    thin = 1 - 0.22 * (1 - depth) * step(0.45, 0.62, noise(40, seed + 2, 4))
    Image.fromarray((np.dstack([np.clip(c, 0, 1), a * thin]) * 255).astype(np.uint8), "RGBA").save(f"{ROOT}/decal_{name}.png", optimize=N <= 1024)
    h = blur(a, 0.004) * 0.9 + 0.5 * rim + 0.5 * clots + 0.10 * grain * a
    dx, dy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 5, (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * 5
    n = np.dstack([-dx, -dy, np.ones_like(dx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(f"{ROOT}/decal_{name}_normal.png", optimize=N <= 1024)
    print("decal_" + name)


def decal(name, rgb, alpha, dark=0.45, seed=700):
    """rgb seco; donde hay más cantidad (alpha alta) se oscurece."""
    a = np.clip(alpha, 0, 1)
    edge = np.minimum(np.minimum(X, 1 - X), np.minimum(Y, 1 - Y))
    a = a * step(0.0, 0.04, edge)
    c = color(rgb) * (1 - dark * step(0.5, 1.0, a) - 0.25 * (noise(24, seed, 4) - 0.5))[..., None]
    img = np.dstack([np.clip(c, 0, 1), a])
    Image.fromarray((img * 255).astype(np.uint8), "RGBA").save(f"{ROOT}/decal_{name}.png", optimize=N <= 1024)


def splats(seed, count, spread, radius, center=(0.5, 0.5)):
    rng = np.random.default_rng(seed)
    a = np.zeros((N, N))
    for _ in range(count):
        ang, r = rng.random() * np.pi * 2, abs(rng.normal()) * spread
        cx, cy, rad = center[0] + np.cos(ang) * r, center[1] + np.sin(ang) * r, radius * rng.random() ** 2 + 0.002
        a = np.maximum(a, 1 - step(rad * 0.75, rad, np.hypot(X - cx, Y - cy)))
    return a


def decals():
    warp = noise(5, 701, 5) - 0.5
    blood = (0.20, 0.018, 0.012)
    d = np.hypot(X - 0.5, (Y - 0.5) * 1.15) + warp * 0.34
    blood_decal("pool", blood, np.maximum(1 - step(0.27, 0.285, d), splats(702, 60, 0.26, 0.018)), 0.5, 703)
    streak = noise(90, 711, 3, stretch=(0.04, 1)) * 0.6 + noise(22, 712, 3, stretch=(0.08, 1)) * 0.5
    width = np.abs(Y - 0.5 - 0.06 * np.sin(X * 4)) + warp * 0.08
    start = 0.07 + 1.9 * width ** 2 + 0.10 * (noise(14, 714, 4) - 0.5)  # arranque redondeado, no un corte recto
    smear = (1 - step(0.10, 0.22, width)) * step(0.36 + 0.34 * X, 0.60 + 0.34 * X, streak + 0.22 * (1 - X)) * step(start, start + 0.02, X)
    blood_decal("smear", blood, smear.T, 0.3, 713)  # a lo largo del lado largo: así se colocan todos
    drops = np.maximum(splats(721, 230, 0.20, 0.03), splats(722, 12, 0.07, 0.10))
    rng = np.random.default_rng(723)
    for _ in range(9):
        x, y0, l, w = 0.5 + rng.normal() * 0.13, 0.5 + rng.normal() * 0.07, 0.12 + rng.random() * 0.3, 0.003 + rng.random() * 0.004
        drops = np.maximum(drops, (1 - step(w * 0.6, w, np.abs(X - x - 0.004 * np.sin(Y * 40)))) * step(y0, y0 + 0.01, Y) * (1 - step(y0 + l, y0 + l + 0.01, Y)))
    blood_decal("splat", blood, drops, 0.4, 724)

    # Manos: palma y cinco dedos, una de ellas resbalando.
    img = Image.new("L", (N, N), 0)
    g = ImageDraw.Draw(img)
    def hand(cx, cy, s, tilt, slide, mirror):
        t = np.radians(tilt)
        def at(x, y): return (cx + s * (x * np.cos(t) - y * np.sin(t)) * mirror, cy + s * (x * np.sin(t) + y * np.cos(t)))
        g.ellipse([*(np.array(at(0, 0)) - s * 0.36), *(np.array(at(0, 0)) + s * 0.36)], fill=205)
        for i, (bx, by, l) in enumerate([(-0.42, -0.02, 0.5), (-0.25, -0.34, 0.80), (-0.06, -0.40, 0.92), (0.13, -0.37, 0.84), (0.30, -0.27, 0.62)]):
            ex, ey = bx * (2.0 if i == 0 else 1.5), by - l if i else by - 0.34
            for k in np.linspace(0, 1, 14):
                if 0.30 < k < 0.36 or 0.64 < k < 0.69: continue
                x, y = at(bx + (ex - bx) * k, by + (ey - by) * k)
                r = s * (0.088 - 0.02 * k)
                g.ellipse([x - r, y - r, x + r, y + r], fill=235)
            if slide:
                x, y = at(ex, ey)
                g.line([(x, y), (x + s * 0.1, y + s * slide * (1 + 0.2 * i))], fill=120, width=int(s * 0.10))
    k = N / 1024
    hand(300 * k, 420 * k, 190 * k, -14, 0, 1)
    hand(690 * k, 360 * k, 190 * k, 10, 2.1, -1)
    m = np.asarray(img.filter(ImageFilter.GaussianBlur(3 * k))).astype(float) / 255
    blood_decal("hands", (0.19, 0.02, 0.014), m * step(0.30, 0.52, noise(60, 731, 3) * 0.6 + noise(12, 732, 4) * 0.5), 0.2, 733)

    claw = np.zeros((N, N))
    for i, (x0, w) in enumerate([(0.24, 0.012), (0.40, 0.017), (0.56, 0.016), (0.71, 0.011)]):
        line = x0 + 0.16 * (Y - 0.5) + 0.03 * np.sin(Y * 3 + i) + (noise(30, 740 + i, 3) - 0.5) * 0.012
        taper = step(0.06 + 0.03 * i, 0.24, Y) * (1 - step(0.70 + 0.05 * i, 0.95, Y))
        claw = np.maximum(claw, (1 - step(0.5, 1.0, np.abs(X - line) / (w * taper + 1e-5))) * step(0.01, 0.1, taper))
    decal("claws", (0.028, 0.026, 0.024), claw, 0.1, 745)

    r = np.hypot(X - 0.5, Y - 0.5) * 2
    soft = np.clip(1 - r, 0, 1) ** 2.8
    Image.fromarray((np.dstack([np.ones((N, N, 3)), soft]) * 255).astype(np.uint8), "RGBA").resize((64, 64), Image.LANCZOS).save(f"{ROOT}/decal_dust.png", optimize=N <= 1024)


# ---------------- Dibujos a cera de los pacientes ----------------

def drawings():
    """Lo que dibujaban los pacientes: siempre el mismo amigo, cada vez más cerca."""
    def crayon(d, rng, pts, rgb, w, passes=3):
        for _ in range(passes):
            j = [(x + rng.normal() * w * 0.35, y + rng.normal() * w * 0.35) for x, y in pts]
            d.line(j, fill=rgb, width=max(1, int(w * (0.6 + rng.random() * 0.5))), joint="curve")

    def scribble(d, rng, box, rgb, w, n):
        x0, y0, x1, y1 = box
        crayon(d, rng, [(x0 + (x1 - x0) * (i % 2 * 0.9 + rng.random() * 0.1), y0 + (y1 - y0) * i / n) for i in range(n)], rgb, w, 2)

    def person(d, rng, x, y, h, rgb):
        crayon(d, rng, [(x + np.cos(a) * h * 0.13, y - h * 0.86 + np.sin(a) * h * 0.13) for a in np.linspace(0, 6.6, 24)], rgb, 6)
        crayon(d, rng, [(x, y - h * 0.72), (x, y - h * 0.32)], rgb, 6)
        crayon(d, rng, [(x - h * 0.2, y), (x, y - h * 0.32), (x + h * 0.2, y)], rgb, 6)
        crayon(d, rng, [(x - h * 0.24, y - h * 0.5), (x, y - h * 0.62), (x + h * 0.24, y - h * 0.52)], rgb, 6)

    def friend(d, rng, x, y, h):
        black = (26, 22, 24)
        head = h * 0.15
        top = y - h + head
        crayon(d, rng, [(x - h * 0.10, y), (x - h * 0.07, top + head), (x + h * 0.07, top + head), (x + h * 0.10, y)], (120, 120, 112), 7)
        for s in (-1, 1):
            crayon(d, rng, [(x + s * h * 0.07, top + head * 1.5), (x + s * h * 0.20, y - h * 0.45), (x + s * h * 0.23, y - h * 0.12)], (120, 120, 112), 6)
            for k in range(4):
                crayon(d, rng, [(x + s * h * 0.23, y - h * 0.12), (x + s * (h * 0.19 + k * h * 0.025), y - h * 0.03)], (120, 120, 112), 3, 2)
            scribble(d, rng, (x + s * head * 0.75 - 13, top - head * 0.7, x + s * head * 0.75 + 13, top + h * 0.34), black, 9, 26)
        scribble(d, rng, (x - head * 0.8, top - head * 1.15, x + head * 0.8, top - head * 0.6), black, 9, 12)
        for s in (-1, 1):
            e = [(x + s * head * 0.38 + np.cos(a) * head * 0.24, top - head * 0.1 + np.sin(a) * head * 0.24) for a in np.linspace(0, 12, 34)]
            crayon(d, rng, e, black, 5)
        crayon(d, rng, [(x + np.cos(a) * head * 0.68, top + head * 0.25 + np.sin(a) * head * 0.55) for a in np.linspace(0.1, 3.04, 16)], (168, 30, 26), 8)
        crayon(d, rng, [(x - head * 0.66, top + head * 0.28), (x + head * 0.66, top + head * 0.28)], (168, 30, 26), 5)
        for k in range(7):
            tx = x - head * 0.5 + k * head * 0.166
            crayon(d, rng, [(tx, top + head * 0.28), (tx, top + head * 0.55)], (168, 30, 26), 2, 2)

    def sheet(name, seed, draw_fn, lines):
        rng = np.random.default_rng(seed)
        img = Image.new("RGB", (512 * Big.S, 640 * Big.S), (206, 200, 180))
        d = Big(img)
        draw_fn(d, rng)
        for i, (text, y, size) in enumerate(lines):
            x = 40
            for ch in text:  # letra temblona
                d.text((x, y + rng.normal() * 5), ch, font=font(int(size * (0.9 + rng.random() * 0.2)), False), fill=(34, 40, 96))
                x += d.textlength(ch, font=font(size, False)) + 3
        wear(img, seed, 0.5).save(f"{ROOT}/poster_{name}.png", optimize=N <= 1024)

    def hands(d, rng):
        friend(d, rng, 310, 560, 430)
        person(d, rng, 168, 560, 170, (40, 90, 60))
        crayon(d, rng, [(20, 566), (490, 560)], (60, 110, 50), 8)

    def door(d, rng):
        crayon(d, rng, [(150, 600), (150, 150), (360, 150), (360, 600)], (110, 70, 40), 9)
        scribble(d, rng, (160, 165, 350, 590), (30, 26, 30), 11, 60)
        for s in (-1, 1):
            d.ellipse([255 + s * 42 - 24, 270, 255 + s * 42 + 24, 318], fill=(230, 226, 206))
            d.ellipse([255 + s * 42 - 5, 289, 255 + s * 42 + 5, 299], fill=(16, 14, 16))
        crayon(d, rng, [(255 + np.cos(a) * 72, 345 + np.sin(a) * 46) for a in np.linspace(0.1, 3.04, 16)], (230, 226, 206), 8)

    def many(d, rng):
        for x, h in ((90, 230), (215, 300), (380, 380)):
            friend(d, rng, x, 585, h)
        person(d, rng, 270, 600, 90, (40, 90, 60))

    sheet("dibujo_amigo", 811, hands, [("MI AMIGO", 40, 54)])
    sheet("dibujo_puerta", 812, door, [("ESTA NOCHE", 30, 44), ("TE TOCA A TI", 82, 40)])
    sheet("dibujo_muchos", 813, many, [("SONRÍE O SE", 26, 44), ("ACERCA MÁS", 78, 44)])


if __name__ == "__main__":
    os.makedirs(ROOT, exist_ok=True)
    at_size(2048, sharp=True)  # lo que se mira de cerca y ocupa media pantalla
    floor_tile()
    concrete("concrete_floor", (0.40, 0.40, 0.39), 100)
    concrete("concrete_wall", (0.46, 0.46, 0.44), 120, (2, 2))
    wall_lab()
    decals()
    at_size(1024)
    tile_wet()
    cardboard()
    ceiling()
    metal_painted()
    metal_corrugated()
    wood_worn()
    crate_wood()
    metal_bare()
    metal_grate()
    hazard()
    fabric()
    creature_skin()
    guest_skin()
    gown()
    hair()
    at_size(2048)
    guest_face()
    guest_robe()
    at_size(1024)
    guest_hand()
    guest_eye()
    guest_tooth()
    drawings()
    west_wing()
    A, B, R = (176, 138, 62), (92, 148, 150), (176, 74, 58)
    sign("entrada", "A", "ENTRADA", B)
    sign("pasillo", "B", "PASILLO CENTRAL", B)
    sign("laboratorio", "C", "LABORATORIO", B)
    sign("almacen", "D", "ALMACÉN", A)
    sign("taller", "T", "TALLER", A)
    sign("generador", "E", "GENERADOR", A)
    sign("contencion", "F", "CONTENCIÓN", R)
    sign("extraccion", "G", "EXTRACCIÓN", R)
    sign("vestuarios", "H", "VESTUARIOS", B)
    sign("dormitorios", "H", "DORMITORIOS", B)
    sign("bombas", "I", "SALA DE BOMBAS", A)
    sign("archivo", "I", "ARCHIVO", A)
    sign("muestras", "M", "MUESTRAS", A)
    sign("entreplanta", "E", "ENTREPLANTA", (176, 138, 62))
    sign("invernadero", "J", "INVERNADERO", B)
    sign("muelle", "E", "MUELLE DE CARGA", A)
    sign("bioterio", "N", "BIOTERIO", A)
    sign("sotano", "S", "SÓTANO", A)
    sign("criogenia", "K", "CRIOGENIA", R)
    sign("quirofano", "L", "QUIRÓFANO", R)
    sign("morgue", "M", "DEPÓSITO", R)
    sign("observacion", "N", "OBSERVACIÓN", B)
    sign("direccion", "O", "DIRECCIÓN", A)
    sign("subestacion", "P", "SUBESTACIÓN", A)
    sign("planta2", "2", "PLANTA SUPERIOR", B)
    sign("planta1", "1", "PLANTA BAJA", B)
    floor_plans()
    warning("ruido", "SILENCIO", ["REDUZCA EL RUIDO", "EN TODO MOMENTO", "PROTOCOLO 7"])
    warning("tension", "PELIGRO", ["ALTA TENSIÓN", "SOLO PERSONAL", "AUTORIZADO"])
    warning("contencion", "ATENCIÓN", ["NO MIRE DIRECTAMENTE", "A LOS SUJETOS", "NIVEL 4"])
    warning("rastro", "RASTRO", ["SIGUE SU OLOR", "EL AGUA LO BORRA", "CIERRE LAS PUERTAS"])
    warning("esconderse", "REFUGIO", ["SI LO OYE CERCA", "ENTRE Y NO SALGA", "QUE NO LE VEA ENTRAR"])
    screens()
    icons()
