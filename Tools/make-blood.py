"""Manchas de sangre para las cintas VHS (solo rodaje, no van en el juego). Deja PNG con transparencia en BuildLogs/Cintas/sangre."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

out = "BuildLogs/Cintas/sangre"; os.makedirs(out, exist_ok=True); N = 512; rng = np.random.default_rng(7)
yy, xx = np.mgrid[0:N, 0:N] / N - .5


def noise(scale, seed):
    r = np.random.default_rng(seed); a = np.zeros((N, N)); amp = 1.
    for o in range(5): k = min(N, int(scale * 2 ** o)); a += amp * np.asarray(Image.fromarray((r.random((k, k)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), float) / 255; amp *= .55
    return (a - a.mean()) / a.std()


def save(name, field, thick=.02):
    a = np.clip(field / thick, 0, 1); d = np.clip(field / (thick * 5), 0, 1); n = noise(12, hash(name) % 1000) * .06; k = (1 - .45 * d + n)[..., None]
    rgb = np.array([.36, .012, .010]) * k; im = np.concatenate([np.clip(rgb, 0, 1), a[..., None]], 2); Image.fromarray((im * 255).astype(np.uint8)).save(f"{out}/{name}.png")


def blobs(parts, warp=.02, seed=1):
    f = np.full((N, N), -1.); wx, wy = noise(5, seed) * warp, noise(5, seed + 9) * warp
    for x, y, r in parts: f = np.maximum(f, r - np.hypot(xx + wx - x, yy + wy - y))
    return f


for i in range(4):                                          # salpicaduras: un centro, brazos y gotas sueltas
    p = [(0, 0, rng.uniform(.07, .13))]
    for _ in range(26):
        a = rng.uniform(0, 6.28); d = rng.uniform(.08, .44); r = rng.uniform(.006, .035) * (1.15 - d * 1.6)
        for s in np.linspace(.3, 1, 30): p.append((np.cos(a) * d * s, np.sin(a) * d * s, r * (.35 + .65 * s ** 3)))
    p += [(rng.normal(0, .2), rng.normal(0, .2), rng.uniform(.002, .010)) for _ in range(90)]
    save(f"salpica_{i}", blobs(p, .008, 20 + i), .008)
p = [(0, .30 - .0 * i, .0) for i in range(1)]               # chorro contra una pared, con regueros
for _ in range(16): x = rng.normal(0, .17); y = rng.normal(-.24, .07); l = rng.uniform(.1, .62); r = rng.uniform(.006, .016); p += [(x + .004 * np.sin(s * 9), y + l * s, r * (1 - .45 * s)) for s in np.linspace(0, 1, 130)] + [(x, y + l, r * 1.1), (x, y, r * 3.2)]
p += [(rng.normal(0, .19), rng.normal(-.25, .09), rng.uniform(.003, .022)) for _ in range(120)]; save("pared", blobs(p, .006, 41), .007)
save("charco", .40 - np.hypot(xx, yy) + noise(4, 61) * .035, .012)
u = np.linspace(-.5, .5, N); band = .30 - np.abs(xx) + noise(6, 71) * .02; streak = np.asarray(Image.fromarray((np.random.default_rng(5).random((1, 90)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), float) / 255
m = np.clip(band / .03, 0, 1) * np.clip((streak - .28) * 2.6 + noise(9, 77) * .16, 0, 1); im = np.concatenate([np.broadcast_to(np.array([.30, .010, .009]), (N, N, 3)) * (.75 + .35 * streak[..., None]), m[..., None]], 2); Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8)).save(f"{out}/arrastre.png")
hand = [(-.02, .10, .11), (.05, .12, .09)]                  # huella de mano resbalada
for a, l, r in ((-28, .30, .028), (-9, .36, .031), (6, .35, .030), (22, .29, .025), (68, .22, .032)): t = np.radians(a); hand += [(.01 + np.sin(t) * (.08 + l * s), .06 - np.cos(t) * (.04 + l * s), r) for s in np.linspace(0, 1, 14)]
hand += [(x + .01 * s, .14 + .28 * s, .028 * (1 - s)) for x in (-.07, -.02, .04, .09) for s in np.linspace(0, 1, 20)]; save("mano", blobs(hand, .005, 81) + noise(24, 88) * .004, .014)


# ---- lo del cristal de la puerta: malla de alambre, huellas y grietas
def glass(name, a, tone): Image.fromarray((np.concatenate([np.broadcast_to(np.array(tone, float), (N, N, 3)), np.clip(a, 0, 1)[..., None]], 2) * 255).astype(np.uint8)).save(f"{out}/{name}.png")


g = np.abs(((np.stack([xx, yy]) + .5) * 22) % 1 - .5) / 22; glass("malla", np.clip((.0021 - g.min(0)) / .0010, 0, 1) * .62, (.16, .18, .18))
palm = [(0, .10, .10), (.03, .14, .09)]
for a, l, r in ((-24, .27, .027), (-8, .33, .029), (7, .32, .028), (22, .26, .024), (62, .20, .030)): t = np.radians(a); palm += [(np.sin(t) * (.08 + l * s), .06 - np.cos(t) * (.04 + l * s), r) for s in np.linspace(0, 1, 14)]
glass("huella", np.clip(blobs(palm, .004, 91) / .02, 0, 1) * np.clip(.34 + noise(30, 93) * .10, .08, .6), (.80, .86, .85))
for i in range(2):                                          # grietas: rayos quebrados y anillos partidos
    r = np.random.default_rng(100 + i); im = Image.new("L", (N * 2, N * 2)); d = ImageDraw.Draw(im); rays = []
    for k in range(13 + 3 * i):
        a = 6.283 * (k + r.uniform(-.3, .3)) / (13 + 3 * i); end = r.uniform(.22, .49); pts = [(0., 0.)]; q = .02
        while q < end: pts.append((np.cos(a) * q, np.sin(a) * q)); a += r.normal(0, .07); q += r.uniform(.03, .07)
        rays.append(pts); d.line([((x + .5) * N * 2, (y + .5) * N * 2) for x, y in pts], fill=int(r.integers(110, 210)), width=int(r.integers(1, 3)))
    for ring in (2, 3, 5):
        for k in range(len(rays)):
            u, v = rays[k], rays[(k + 1) % len(rays)]
            if r.random() < .4 and min(len(u), len(v)) > ring: d.line([((x + .5) * N * 2, (y + .5) * N * 2) for x, y in (u[ring], v[ring])], fill=90, width=1)
    d.ellipse([N - 12, N - 12, N + 12, N + 12], fill=200); glass(f"grieta_{i}", np.asarray(im.filter(ImageFilter.GaussianBlur(.7)).resize((N, N), Image.LANCZOS), float) / 255, (.86, .92, .91))
print(sorted(os.listdir(out)))
