"""Retoca la cara del Huésped después de juego.py: quita los mechones que cruzan los ojos y dibuja unos ojos que se ven de lejos.
python cara_huesped.py   (desde cualquier carpeta; repetible). Luego, en Unity, CreatureModels.RefreshGuest."""
import json, os, struct
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

Image.MAX_IMAGE_PIXELS = None
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "salida", "Guest")
ART = os.path.join(HERE, "..", "..", "..", "Assets", "_Project", "Art", "Creatures", "Guest", "Guest_")
EYES = np.array([[-.0185, 2.1625, .0485], [.0695, 2.1635, .0485]])  # centro de cada ojo en reposo
R_EYE = .0215
CLEAR = .0215   # ningún mechón pasa a menos de esto del centro del ojo
SIDE = 244      # lado del hueco libre en la imagen de 4096

raw = open(OUT + ".bin", "rb").read()
n, t = struct.unpack("ii", raw[:8])
at = 8
def take(c, kind, rows):
    global at
    a = np.frombuffer(raw, kind, rows * c, at).reshape(rows, c).copy(); at += rows * c * 4
    return a
v, no, uv, bi, bw = take(3, "f4", n), take(3, "f4", n), take(2, "f4", n), take(4, "i4", n), take(4, "f4", n)
tr = take(3, "i4", t)

# ---- piezas sueltas de la malla ----
same = np.unique(np.round(v, 5), axis=0, return_inverse=True)[1].ravel()
up = np.arange(same.max() + 1)
def root(a):
    while up[a] != a:
        up[a] = up[up[a]]; a = up[a]
    return a
for a, b, c in same[tr]:
    c = root(c); up[root(a)] = c; up[root(b)] = c
piece = np.array([root(a) for a in same])
eye = np.zeros(n, int) - 1
for k, e in enumerate(EYES):
    near = np.abs(v - e).max(1) < R_EYE + .001
    eye[piece == np.bincount(piece[near]).argmax()] = k
assert (eye == 0).sum() == (eye == 1).sum() == 296, "han cambiado los ojos: revisar EYES"

# ---- mechones delante de los ojos ----
mix = np.array([[1, 0, 0], [0, 1, 0], [0, 0, 1], [.5, .5, 0], [0, .5, .5], [.5, 0, .5], [.75, .25, 0], [.25, .75, 0], [0, .75, .25], [0, .25, .75], [.75, 0, .25], [.25, 0, .75]])
drop = np.zeros(n, bool)
for p in np.unique(piece):
    own = piece == p
    if own.sum() != 27: continue  # cada mechón son 9 anillos de 3 puntos
    pts = np.einsum("ij,njk->nik", mix, v[tr[own[tr[:, 0]]]]).reshape(-1, 3)
    if any((np.hypot(pts[:, 0] - e[0], pts[:, 1] - e[1])[pts[:, 2] > e[2] - .005] < CLEAR).any() for e in EYES): drop |= own
print("mechones fuera:", drop.sum() // 27)

# ---- hueco libre en la imagen ----
free = Image.new("L", (1024, 1024)); pen = ImageDraw.Draw(free)
for q in tr[eye[tr[:, 0]] < 0]: pen.polygon([(uv[i, 0] * 1024, (1 - uv[i, 1]) * 1024) for i in q], fill=255, outline=255)
busy = np.array(free) > 0
run = np.zeros((1025, 1025), int)
for y in range(1024):
    for x in range(1024):
        if not busy[y, x]: run[y + 1, x + 1] = 1 + min(run[y, x + 1], run[y + 1, x], run[y, x])
low = np.unravel_index(run.argmax(), run.shape)
assert run.max() * 4 >= SIDE, f"el hueco libre es de {run.max() * 4}"
cx, cy = (low[1] - run.max() / 2) * 4, (low[0] - run.max() / 2) * 4   # píxeles de 4096, desde arriba
print("hueco en", cx, cy)

# ---- cada ojo, proyectado desde donde mira: al frente, algo abajo y un poco hacia dentro ----
REACH, DISC = np.radians(105), SIDE / 2 - 8
SPREAD, SPIN = (.70, 1.), (0., 2.3)   # el mismo dibujo, girado, y con una pupila bastante más abierta que la otra
for k, e in enumerate(EYES):
    look = np.array([(.0255 - e[0]) * 1.6, -.17, 1.]); look /= np.linalg.norm(look)
    right = np.cross([0, 1., 0], look); right /= np.linalg.norm(right); top = np.cross(look, right)
    d = v[eye == k] - e; d /= np.linalg.norm(d, axis=1)[:, None]
    ang = np.minimum(np.arccos(np.clip(d @ look, -1, 1)) / REACH, 1) * SPREAD[k]; side, high = d @ right, d @ top; flat = np.maximum(np.hypot(side, high), 1e-6)
    side, high = side * np.cos(SPIN[k]) - high * np.sin(SPIN[k]), side * np.sin(SPIN[k]) + high * np.cos(SPIN[k])
    uv[eye == k] = np.stack([(cx + DISC * ang * side / flat) / 4096, 1 - (cy - DISC * ang * high / flat) / 4096], 1)

# ---- dibujo del ojo: sin iris. Blanco turbio encharcado en sangre y una pupila rota de la que salen grietas negras ----
# (usuario, 2026-12-23: la primera versión, con iris de borde negro, parecía una diana)
S = SIDE * 4
rng = np.random.default_rng(23)
yy, xx = np.mgrid[0:S, 0:S]; dx, dy = (xx - S / 2) / (DISC * 4), (yy - S / 2) / (DISC * 4)
rad = np.hypot(dx, dy); turn = np.arctan2(dy, dx)
def step(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
def lerp(a, b, k): return a + (np.asarray(b, float) - a) * k[..., None]
def cloud(cells):
    """Manchas suaves, 0-1."""
    return np.array(Image.fromarray((rng.random((cells, cells)) * 255).astype(np.uint8)).resize((S, S), Image.BICUBIC), float) / 255
def wave(lows, highs, count):
    return sum(np.sin(turn * f + q) / f ** .5 for f, q in zip(rng.integers(lows, highs, count), rng.uniform(0, 6.3, count))) / count ** .5
def crack(pen, a, r, end, wide, wander, ink, split):
    """Una grieta que serpentea hacia fuera, se afina y a veces se parte en dos."""
    start, last = r, None
    while r < end:
        at = (S / 2 + np.cos(a) * r * DISC * 4, S / 2 + np.sin(a) * r * DISC * 4)
        w = max(1, wide * (1 - (r - start) / (end - start)) ** .8)
        if last: pen.line([last, at], fill=ink, width=int(round(w))); pen.ellipse([at[0] - w / 2, at[1] - w / 2, at[0] + w / 2, at[1] + w / 2], fill=ink)
        if split and rng.random() < .10: crack(pen, a + rng.choice([-1, 1]) * rng.uniform(.15, .4), r, r + (end - r) * rng.uniform(.4, .8), w * .6, wander, ink, split - 1)
        last = at; r += .016; a += rng.normal(0, wander) / max(r, .12)
def layer(draw, blur): im = Image.new("L", (S, S)); draw(ImageDraw.Draw(im)); return np.array(im.filter(ImageFilter.GaussianBlur(blur)), float) / 255
col = lerp(np.zeros((S, S, 3)) + [228, 222, 200], [176, 172, 138], cloud(7) * .75)          # catarata: turbio y amarillento
blood = step(.40, .92, rad + (cloud(6) - .5) * .5 + wave(2, 9, 5) * .10)
col = lerp(col, [142, 20, 14], blood * .90); col = lerp(col, [58, 4, 4], step(.70, 1., rad + (cloud(9) - .5) * .25) * .9)
def reds(pen):
    for _ in range(54): crack(pen, rng.uniform(0, 2 * np.pi), rng.uniform(.26, .55), 1.02, rng.uniform(2, 5), .012, int(rng.uniform(120, 240)), 1)
col = lerp(col, [128, 8, 8], layer(reds, 1.4) * .9)
PUPIL = .135
torn = PUPIL * (1 + .34 * wave(2, 6, 4) + .22 * wave(7, 23, 7)) * (1 + .22 * np.cos(2 * turn))
col = lerp(col, [70, 26, 20], step(PUPIL * 2.6, PUPIL * 1.05, rad + (cloud(12) - .5) * .12) * .62)   # cerco amoratado, sin borde
def blacks(pen):
    for k in range(11): crack(pen, 2 * np.pi * (k + rng.uniform(-.38, .38)) / 11, PUPIL * .7, rng.uniform(.30, .74), rng.uniform(9, 19), .011, 255, 2)
col = lerp(col, [3, 1, 1], layer(blacks, 1.2)); col = lerp(col, [1, 0, 0], step(1.10, .94, rad / torn))
def small(a, size): return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).resize((size, size), Image.LANCZOS)
x0, y0 = int(cx - SIDE / 2), int(cy - SIDE / 2)

i = Image.open(ART + "color.png").convert("RGB"); i.paste(small(col, SIDE), (x0, y0)); i.save(ART + "color.png")
i = Image.open(ART + "normal.png").convert("RGB"); i.paste((128, 128, 255), (x0, y0, x0 + SIDE, y0 + SIDE)); i.save(ART + "normal.png")
i = Image.open(ART + "mask.png").convert("RGBA"); i.paste((0, 0, 0, 245), (x0 // 2, y0 // 2, (x0 + SIDE) // 2, (y0 + SIDE) // 2)); i.save(ART + "mask.png")
# Brillo propio, como el de un animal: se ven en la oscuridad y la pupila sigue negra.
glow = col / 255. * (1 - step(.50, .92, rad))[..., None] * [1., .95, .84] * 255
m = Image.new("RGB", (1024, 1024)); m.paste(small(glow, SIDE // 4), (x0 // 4, y0 // 4)); m.save(ART + "emision.png")
small(col, 512).save(os.path.join(HERE, "..", "..", "..", "BuildLogs", "ojo_huesped.png")) if os.path.isdir(os.path.join(HERE, "..", "..", "..", "BuildLogs")) else None

info = json.load(open(OUT + ".json", encoding="utf-8")); info["emision"] = 4.   # el usuario los pidió más brillantes (2026-12-26); con más se pierde la sangre del ojo
json.dump(info, open(OUT + ".json", "w", encoding="utf-8"))
stay = ~drop; new = np.cumsum(stay) - 1; tr = new[tr[stay[tr[:, 0]]]].astype("i4")
with open(OUT + ".bin", "wb") as f:
    f.write(struct.pack("ii", int(stay.sum()), len(tr)))
    for a in (v, no, uv, bi, bw): f.write(a[stay].tobytes())
    f.write(tr.tobytes())
print("puntos", int(stay.sum()), "triángulos", len(tr))
