"""Lo impreso en la pila de la linterna y sus materiales: color, relieve y brillo, dibujado a 3 veces su tamaño.
python etiqueta.py    Deja Pila_color.png, Pila_normal.png y Pila_mask.png (R metal, G sombra, A brillo), 1024 × 1024, en Art/Models/Pila.
El reparto lo comparte pila.py: la etiqueta desenrollada (la vuelta entera × 70,7 mm) ocupa 1024 × 768 arriba; debajo, ocho franjas de 32."""
import os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.normpath(HERE + "/../../../Assets/_Project/Art/Models/Pila"); os.makedirs(OUT, exist_ok=True)
S, LH, K, BAND = 1024, 768, 3, 32
F = "C:/Windows/Fonts/"; rng = np.random.default_rng(4)
INK, AMBER, PALE, RED = (24, 25, 27), (232, 158, 22), (226, 220, 204), (178, 44, 30)
def font(size, weight=700, width=100): f = ImageFont.truetype(F + "bahnschrift.ttf", int(size * K)); f.set_variation_by_axes([weight, width]); return f
def noise(w, h, cell, seed, octaves=4):
    r = np.random.default_rng(seed); out = np.zeros((h, w), np.float32); a, tot = 1., 0.
    for o in range(octaves):
        c = max(1, cell / 2 ** o); k = max(2, round(w / c)); g = r.random((int(h / c) + 3, k)).astype(np.float32); g = np.c_[g[:, -2:], g, g[:, :2]]      # da la vuelta sin costura
        p = 2 * w / k; i = Image.fromarray(g).resize((round((k + 4) * w / k), int(g.shape[0] * c)), Image.BICUBIC); out += a * np.asarray(i)[:h, round(p):round(p) + w]; tot += a; a *= .55
    return out / tot

c = Image.new("RGB", (S * K, LH * K), INK); d = ImageDraw.Draw(c); g = Image.new("L", c.size, 132); dg = ImageDraw.Draw(g); h = Image.new("L", c.size, 128)
def box(x, y, w, t, col, r=0): d.rounded_rectangle([x * K, y * K, (x + w) * K - 1, (y + t) * K - 1], r * K, col)
def text(x, y, t, f, col, anchor="mm"): d.text((x * K, y * K), t, col, f, anchor)
def upright(cx, cy, t, f, col, gap=0):
    """Texto a lo largo de la pila, leído con el polo positivo a la derecha."""
    w = sum(f.getlength(q) for q in t) + gap * K * (len(t) - 1); i = Image.new("L", (int(w) + 8, int(f.size * 1.3)), 0); e = ImageDraw.Draw(i); x = 4
    for q in t: e.text((x, i.size[1] / 2), q, 255, f, "lm"); x += f.getlength(q) + gap * K
    i = i.rotate(90, expand=True); c.paste(Image.new("RGB", i.size, col), (int(cx * K - i.size[0] / 2), int(cy * K - i.size[1] / 2)), i)

box(0, 0, S, 196, AMBER)                                              # el tercio del polo positivo, en ámbar
for k in range(-2, 40):                                               # y la franja de aviso que lo separa
    d.polygon([((k * 32 + a) * K, y * K) for a, y in ((0, 230), (16, 230), (32, 198), (16, 198))], AMBER)
box(0, 196, S, 3, INK); box(0, 229, S, 3, AMBER)
box(0, 724, S, 5, AMBER); box(0, 736, S, 2, (90, 88, 82))
for x in (0, 512):                                                    # dos caras iguales: se lee desde cualquier lado
    cx = x + 256
    box(cx - 9, 36, 18, 64, INK, 2); box(cx - 32, 59, 64, 18, INK, 2)      # el +
    d.polygon([((cx + a) * K, y * K) for a, y in ((-26, 150), (26, 150), (0, 118))], INK); text(cx, 170, "ESTE LADO AL CRISTAL", font(13.5, 700, 92), INK)
    upright(cx - 62, 478, "CENTELLA", font(98, 700, 88), PALE, 3)
    upright(cx + 6, 478, "CELDA RECARGABLE PARA LINTERNA", font(20.5, 600, 92), AMBER, 1.4)
    box(cx + 34, 250, 2, 458, (92, 90, 84))
    upright(cx + 58, 545, "3,7 V   ·   5000 mAh   ·   18,5 Wh", font(18, 600, 92), PALE); upright(cx + 82, 545, "NO ABRIR · NO MOJAR · NO TIRAR AL FUEGO", font(12.5, 500, 92), (168, 162, 148))
    for k in range(4): box(cx + 50, 262 + k * 28, 30, 20, (9, 9, 10), 3)       # las cuatro ventanas del indicador (la luz es otra pieza)
    # a la vuelta: datos, código de barras y sello de la instalación
    qx = x + 440; box(qx - 34, 262, 118, 190, PALE, 4); u = qx - 26
    while u < qx + 74:
        w = rng.choice([1.6, 2.4, 3.6]); box(u, 270, w, 118, INK); u += w + rng.choice([1.8, 2.8])
    text(qx + 25, 401, "04 7731 0986", font(14, 600), INK); text(qx + 25, 421, "INSTALACIÓN 04", font(12.5, 700, 88), INK); text(qx + 25, 438, "ALMACÉN B · LOTE 86-11", font(9.5, 600, 88), INK)
    d.ellipse([(qx - 6) * K, 486 * K, (qx + 56) * K, 548 * K], None, PALE, int(3 * K)); text(qx + 25, 517, "Li", font(30, 700), PALE)
    d.polygon([((qx + 25 + a) * K, y * K) for a, y in ((-32, 628), (32, 628), (0, 572))], RED); text(qx + 25, 608, "!", font(36, 700), PALE); text(qx + 25, 648, "PELIGRO", font(14, 700), RED)
    text(qx + 25, 694, "–", font(60, 700), PALE)

lab = np.asarray(c.resize((S, LH), Image.LANCZOS)).astype(np.float32) / 255; ink = np.asarray(c.convert("L").resize((S, LH), Image.LANCZOS)).astype(np.float32) / 255
col = np.zeros((S, S, 3), np.float32); met = np.zeros((S, S), np.float32); glo = np.zeros((S, S), np.float32); hei = np.zeros((S, S), np.float32); occ = np.ones((S, S), np.float32)
# desgaste del plástico: roces a lo largo, cantos pelados y mugre
n = noise(S, LH, 150, 1); f = noise(S, LH, 14, 2, 3); y = np.arange(LH)[:, None]; edge = np.exp(-y / 9.) + np.exp(-(LH - 1 - y) / 9.)
rub = np.clip((edge * .9 + np.clip(n - .5, 0, 1) * 1.1 + f * .55 - .83) * 7, 0, 1); scr = Image.new("L", (S, LH), 0); ds = ImageDraw.Draw(scr)
for _ in range(110):
    x0, y0, L, a = rng.integers(0, S), rng.integers(0, LH), rng.exponential(34), rng.normal(math.pi / 2, .5); ds.line([(x0, y0), (x0 + L * math.cos(a), y0 + L * math.sin(a))], int(rng.integers(50, 190)), 1)
scr = np.asarray(scr.filter(ImageFilter.GaussianBlur(.5))).astype(np.float32) / 255
lab = lab * (.86 + .22 * n)[..., None]; lab = lab + (np.array([.50, .49, .47]) - lab) * (rub * .75)[..., None]; lab = lab + (np.array([.62, .60, .56]) - lab) * (scr * .5)[..., None]
dirt = np.clip((noise(S, LH, 210, 5) - .52) * 3.2, 0, 1) * .45; lab = lab * (1 - dirt[..., None] * np.array([.45, .55, .7]))
col[:LH] = lab; met[:LH] = rub * .55; glo[:LH] = np.clip(.60 - .16 * n - dirt * .4 - scr * .2 + rub * .05, 0, 1); hei[:LH] = ink * .10 - rub * .25 - scr * .3 + f * .05
# franjas: aluminio moleteado, aluminio liso, cobre, plástico negro, goma estriada, metal oscuro, junta blanca, fondo del tubo
u = np.arange(S)[None, :]; v = np.arange(BAND)[:, None]; brush = noise(S, S - LH, 60, 7, 5)
saw = lambda x, p: np.abs((x / p) % 1 - .5) * 2
spec = [((.60, .60, .60), 1, .62), ((.66, .66, .65), 1, .72), ((.78, .44, .25), 1, .74), ((.045, .046, .05), 0, .42), ((.050, .050, .053), 0, .26), ((.16, .165, .175), 1, .56), ((.72, .70, .64), 0, .40), ((.004, .004, .005), 0, .0)]
for k, (rgb, m, gl) in enumerate(spec):
    a, b = LH + k * BAND, LH + (k + 1) * BAND; q = brush[k * BAND:(k + 1) * BAND]; t = .78 + .44 * q
    if k == 0: x = np.minimum(saw(u + v, 16), saw(u - v, 16)); hei[a:b] = x * 1.6; occ[a:b] = .55 + .45 * x; t = t * (.62 + .45 * x)
    if k == 4: x = np.clip(saw(u, 32) * 2.2 - .5, 0, 1); hei[a:b] = x * 1.8; occ[a:b] = .5 + .5 * x; t = t * (.7 + .4 * x)
    col[a:b] = np.array(rgb) * t[..., None]; met[a:b] = m; glo[a:b] = gl - .22 * q + .1 if gl else 0.
    if k == 7: occ[a:b] = 0.; hei[a:b] = 0.
gy = (np.roll(hei, -1, 0) - np.roll(hei, 1, 0)); gx = (np.roll(hei, -1, 1) - np.roll(hei, 1, 1)); nr = np.stack([-gx * 1.6, gy * 1.6, np.ones_like(gx)], 2); nr /= np.linalg.norm(nr, axis=2, keepdims=True)
b8 = lambda a: np.uint8(np.clip(a, 0, 1) * 255 + .5)
Image.fromarray(b8(col)).save(OUT + "/Pila_color.png"); Image.fromarray(b8(nr * .5 + .5)).save(OUT + "/Pila_normal.png")
Image.fromarray(np.dstack([b8(met), b8(occ), np.zeros((S, S), np.uint8), b8(glo)]), "RGBA").save(OUT + "/Pila_mask.png"); print("etiqueta hecha")
