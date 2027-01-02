"""Ladrillo viejo que se repite (1,6 x 1,6 m) y la huella de un pie descalzo mojado. Uso: python ladrillo.py"""
import os, numpy as np
from PIL import Image, ImageFilter
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../Assets/_Project/Art/Models/Cine/"); rng = np.random.default_rng(4)
N, ROWS, COLS = 1024, 20, 7
def noise(n, cells, oct_=4, seed=0):
    """Ruido de valores que casa por los bordes."""
    r = np.random.default_rng(seed); out = np.zeros((n, n)); amp = total = 1.; total = 0.
    for o in range(oct_):
        c = cells * 2 ** o; g = r.random((c, c)); x = np.arange(n) * c / n; i = np.floor(x).astype(int); f = x - i; f = f * f * (3 - 2 * f); j = (i + 1) % c; i %= c
        a = g[np.ix_(i, i)] * (1 - f)[None] + g[np.ix_(i, j)] * f[None]; b = g[np.ix_(j, i)] * (1 - f)[None] + g[np.ix_(j, j)] * f[None]; out += amp * (a * (1 - f)[:, None] + b * f[:, None]); total += amp; amp *= .5
    return out / total
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
y, x = np.meshgrid(np.arange(N) / N, np.arange(N) / N, indexing="ij"); big, mid, fine = noise(N, 4, 5, 1), noise(N, 14, 4, 2), noise(N, 90, 3, 3)
wob = (mid - .5) * .010; row = np.floor((y + wob * .6) * ROWS).astype(int); off = (row % 2) * .5; u = (x + wob) * COLS + off; col = np.floor(u).astype(int); fu = u - col; fv = (y + wob * .6) * ROWS - row
ids = (row % ROWS) * 50 + (col % COLS); val, hue, out_ = rng.random(5000)[ids], rng.random(5000)[ids], rng.random(5000)[ids]
W, H = 1.6 / COLS, 1.6 / ROWS; du = np.minimum(fu, 1 - fu) * W; dv = np.minimum(fv, 1 - fv) * H; edge = np.minimum(du, dv) + (fine - .5) * .006 + (mid - .5) * .007
brick = ss(.0045, .0095, edge); chip = ss(.62, .74, mid) * ss(.025, .006, np.minimum(du, dv)); brick *= 1 - chip * .8
height = brick * (.7 + .3 * out_) + fine * .16 * brick + (1 - brick) * (fine * .22 + mid * .12); pits = ss(.70, .80, noise(N, 60, 2, 7)) * brick; height -= pits * .25
a = np.array([.215, .085, .052]); b = np.array([.120, .052, .040]); c3 = np.array([.285, .145, .088]); base = a[None, None] * (1 - val[..., None]) + b[None, None] * val[..., None]; base = np.where((hue > .82)[..., None], c3, base); base = np.where((hue < .08)[..., None], np.array([.055, .034, .030]), base)
base = base * (.65 + .7 * fine)[..., None] * (.8 + .4 * big)[..., None]; mortar = np.array([.165, .148, .125]) * (.55 + .7 * fine)[..., None]; col_ = mortar * (1 - brick[..., None]) + base * brick[..., None]
salt = ss(.60, .78, big * .6 + mid * .4)[..., None] * .45; col_ = col_ * (1 - salt) + np.array([.34, .31, .27]) * (.5 + .6 * fine)[..., None] * salt; damp = ss(.52, .30, big)[..., None] * .55; col_ *= 1 - damp; col_ *= (1 - pits * .5)[..., None]
srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 1e-6, None) ** (1 / 2.4) - .055); save = lambda a_, n: Image.fromarray((np.clip(a_, 0, 1) * 255 + .5).astype(np.uint8)[::-1]).save(OUT + n)
save(srgb(col_), "Ladrillo_color.png"); k = 7.; gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * k; gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * k; n = np.stack([-gx, -gy, np.ones_like(gx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); save(n * .5 + .5, "Ladrillo_normal.png")
ao = np.clip(.45 + .55 * brick + .1 * fine, 0, 1); save(np.stack([0 * ao, ao, 0 * ao, .10 + .34 * damp[..., 0] + .05 * fine], -1), "Ladrillo_mask.png")
# Huella izquierda descalza, los dedos hacia arriba: transparencia = humedad.
M = 512; v, h = np.meshgrid(np.linspace(1, -1, M), np.linspace(-1, 1, M), indexing="ij"); g = noise(M, 9, 4, 11); q = noise(M, 40, 3, 12); ink = np.zeros((M, M))
def ell(cx, cy, rx, ry, rot=0.):
    c_, s_ = np.cos(rot), np.sin(rot); X, Y = h - cx, v - cy; d = np.hypot((X * c_ + Y * s_) / rx, (-X * s_ + Y * c_) / ry) + (g - .5) * .22; return ss(1.05, .82, d)
for e in (ell(-.02, -.66, .165, .225), ell(-.085, -.25, .105, .36, .06), ell(.02, .22, .235, .215, -.25), ell(-.06, .08, .17, .23, .1), ell(.195, .640, .088, .125, -.05), ell(.045, .700, .058, .090), ell(-.060, .665, .052, .080, .08), ell(-.155, .600, .047, .070, .16), ell(-.235, .505, .043, .062, .25)): ink = np.maximum(ink, e)
ink *= .45 + .55 * ss(.25, .6, g * .6 + q * .4); drip = ss(.80, .9, noise(M, 22, 2, 15)) * ss(.95, .5, np.hypot(h * 1.6, v)) * .5; ink = np.maximum(ink, drip)
Image.fromarray((np.clip(np.stack([np.ones_like(ink)] * 3 + [ink], -1), 0, 1) * 255).astype(np.uint8)).save(OUT + "Huella_descalza.png")
Image.fromarray((np.clip(srgb(np.tile(col_, (2, 2, 1))), 0, 1) * 255).astype(np.uint8)).resize((1024, 1024)).save("BuildLogs/Cine/ladrillo.jpg"); Image.fromarray((ink * 255).astype(np.uint8)).save("BuildLogs/Cine/huella.png")
