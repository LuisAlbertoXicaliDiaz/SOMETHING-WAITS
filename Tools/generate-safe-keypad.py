"""Placa y tecla del teclado de la caja fuerte (esmalte verde, latón y baquelita). Arte propio, dibujado por este script.
Uso: python Tools/generate-safe-keypad.py  ->  Resources/UI/Expediente/caja_placa.png y caja_tecla.png
Las medidas (en píxeles a 1080p) son las de KeypadHud.Layout: si cambian allí, cambiar aquí."""
import os
import numpy as np
from PIL import Image, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets/_Project/Resources/UI/Expediente')
W, H, K = 372, 560, 4                      # K: se dibuja a 4x y se guarda a 2x
NAME = (96, 24, 276, 62)
SCREEN = (46, 82, 326, 164)
PAD, PITCH, KEY = (48, 184), (92, 88), 76  # primera celda, paso y diámetro
rng = np.random.default_rng(7)


def blur(a, r):
    lo, hi = float(a.min()), float(a.max())
    if hi - lo < 1e-9: return a
    im = Image.fromarray(((a - lo) / (hi - lo) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))
    return np.asarray(im, np.float32) / 255 * (hi - lo) + lo


def noise(h, w, cell):
    small = rng.random((max(2, int(h / cell) + 2), max(2, int(w / cell) + 2))).astype(np.float32)
    im = Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return np.asarray(im, np.float32) / 255


def box(x, y, r, radius):                  # distancia con signo a un rectángulo de esquinas redondas (negativa dentro)
    cx, cy, hx, hy = (r[0] + r[2]) / 2, (r[1] + r[3]) / 2, (r[2] - r[0]) / 2 - radius, (r[3] - r[1]) / 2 - radius
    qx, qy = np.abs(x - cx) - hx, np.abs(y - cy) - hy
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - radius


def ramp(d, a, b): return np.clip((d - a) / (b - a), 0, 1)
def soft(t): return t * t * (3 - 2 * t)


def shade(height, albedo, metal, gloss):
    gy, gx = np.gradient(height * K)
    n = np.stack([-gx, -gy, np.ones_like(gx)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    light = np.array([-0.42, -0.62, 0.66]); light /= np.linalg.norm(light)
    half = light + np.array([0, 0, 1.0]); half /= np.linalg.norm(half)
    diff = np.clip(n @ light, 0, 1)[..., None]
    spec = np.clip(n @ half, 0, 1)[..., None]
    m, g = metal[..., None], gloss[..., None]
    lit = albedo * (0.30 + 0.95 * diff) * (1 - 0.25 * m)
    lit += (albedo * m * 1.5 + (1 - m) * 0.22) * g * spec ** (10 + 50 * g)
    return lit


def save(rgb, alpha, name, size):
    a = np.clip(np.dstack([rgb, alpha]), 0, 1)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8), 'RGBA').resize(size, Image.LANCZOS).save(os.path.join(OUT, name), optimize=True)


BRASS, STEEL = np.array([0.66, 0.47, 0.21]), np.array([0.36, 0.36, 0.34])


def plate():
    h, w = H * K, W * K
    y, x = np.mgrid[0:h, 0:w].astype(np.float32) / K
    edge = box(x, y, (1, 1, W - 1, H - 1), 14)
    fine, mid, big = noise(h, w, 2.2 * K), noise(h, w, 14 * K), noise(h, w, 90 * K)
    height = 5 * soft(ramp(-edge, 0, 7)) + 0.10 * fine
    enamel = np.array([0.050, 0.150, 0.115]) * (0.80 + 0.45 * big[..., None])
    albedo, metal, gloss = enamel.copy(), np.zeros((h, w), np.float32), np.full((h, w), 0.55, np.float32)

    def lay(mask, color, m, g):
        nonlocal albedo, metal, gloss
        t = np.clip(mask, 0, 1)
        albedo = albedo * (1 - t[..., None]) + np.asarray(color) * t[..., None]
        metal, gloss = metal * (1 - t) + m * t, gloss * (1 - t) + g * t

    # Filete de latón embutido, con las esquinas mordidas como en las cajas antiguas.
    frame = box(x, y, (14, 14, W - 14, H - 14), 4)
    for cx, cy in ((14, 14), (W - 14, 14), (14, H - 14), (W - 14, H - 14)):
        frame = np.maximum(frame, 21 - np.hypot(x - cx, y - cy))
    line = 1 - ramp(np.abs(frame), 1.3, 1.9)
    height += 0.9 * line
    lay(line, BRASS * (0.75 + 0.5 * mid[..., None]), 1, 0.7)
    thin = 1 - ramp(np.abs(frame + 5), 0.35, 0.75)
    lay(thin * 0.8, BRASS * 0.8, 1, 0.5)

    # Esmalte saltado en el canto y rayas de uso.
    chip = ramp(mid + 0.35 * fine + 0.45 * np.clip(1 + edge / 9, 0, 1), 1.19, 1.25)
    lay(chip, STEEL * (0.5 + 0.7 * fine[..., None]), 0.8, 0.35)
    height -= 0.5 * chip * ramp(box(x, y, NAME, 4), 0, 2)
    for _ in range(26):
        px, py, a, l = rng.uniform(20, W - 20), rng.uniform(70, H - 20), rng.uniform(-0.5, 0.5), rng.uniform(8, 46)
        u, v = (x - px) * np.cos(a) + (y - py) * np.sin(a), -(x - px) * np.sin(a) + (y - py) * np.cos(a)
        s = (1 - ramp(np.abs(v), 0.1, 0.5)) * (1 - ramp(np.abs(u), l * 0.3, l * 0.5))
        lay(s * rng.uniform(0.15, 0.45), STEEL * 0.8, 0.5, 0.4)

    # Tornillos de latón en las esquinas mordidas.
    for cx, cy, a in ((19, 19, 0.5), (W - 19, 19, 1.9), (19, H - 19, 2.6), (W - 19, H - 19, 0.9)):
        r = np.hypot(x - cx, y - cy)
        height += 2.6 * np.sqrt(np.clip(1 - (r / 8.5) ** 2, 0, 1))
        lay(1 - ramp(r, 8, 8.6), BRASS * 0.9, 1, 0.6)
        slot = (1 - ramp(np.abs(-(x - cx) * np.sin(a) + (y - cy) * np.cos(a)), 0.7, 1.2)) * (1 - ramp(r, 6.4, 7))
        lay(slot, [0.03, 0.025, 0.015], 0, 0.1)

    # Chapa del nombre: latón cepillado. Las letras las pone el juego.
    d = box(x, y, NAME, 4)
    brushed = np.repeat(noise(h, 8, 0.5 * K)[:, :1], w, 1)
    height += 1.8 * soft(ramp(-d, 0, 2.2)) - 0.5 * (1 - ramp(np.abs(d + 5), 0.4, 1.0))
    lay(1 - ramp(d, -0.4, 0.2), BRASS * (0.78 + 0.25 * brushed + 0.35 * (mid - 0.5))[..., None], 1, 0.35)
    lay((1 - ramp(np.abs(d + 5), 0.3, 0.8)) * 0.6, [0.10, 0.07, 0.03], 0, 0.1)

    # Pantalla: marco de latón y cristal hundido.
    d = box(x, y, SCREEN, 5)
    height += 2.4 * (1 - ramp(np.abs(d - 3), 0, 3.4))
    lay(1 - ramp(np.abs(d - 3), 2.8, 3.4), BRASS * 0.9, 1, 0.7)
    glass = 1 - ramp(d, -0.6, 0)
    lay(glass, [0.012, 0.010, 0.007], 0, 0.0)

    # Hueco de cada tecla, con su sombra.
    shadow = np.zeros((h, w), np.float32)
    for i in range(12):
        cx, cy = PAD[0] + (i % 3 + 0.5) * PITCH[0], PAD[1] + (i // 3 + 0.5) * PITCH[1]
        r = np.hypot(x - cx, y - cy)
        height -= 1.6 * (1 - soft(ramp(r, KEY / 2 - 1, KEY / 2 + 4)))
        shadow = np.maximum(shadow, 1 - soft(ramp(np.hypot(x - cx - 2, y - cy - 5), KEY / 2 - 3, KEY / 2 + 9)))
    rgb = shade(height, albedo, metal, gloss) * (1 - 0.72 * shadow[..., None])
    # Suciedad en los bordes de las piezas y viñeta.
    rgb *= (0.62 + 0.38 * soft(ramp(-edge, 0, 46)))[..., None] * (0.86 + 0.28 * big[..., None])
    # Reflejo diagonal en el cristal.
    streak = glass * soft(1 - np.clip(np.abs((x - 250) + (y - 120) * 0.7) / 26, 0, 1)) * 0.045
    rgb += streak[..., None]
    save(rgb, 1 - ramp(edge, -0.6, 0.2), 'caja_placa.png', (W * 2, H * 2))


def key():
    s = KEY * K * 2
    y, x = (np.mgrid[0:s, 0:s].astype(np.float32) + 0.5) / (K * 2) - KEY / 2
    r, R = np.hypot(x, y), KEY / 2 - 0.5
    ring = np.sqrt(np.clip(1 - ((r - (R - 3.4)) / 3.4) ** 2, 0, 1))
    face = 1 - ramp(r, R - 7.4, R - 6.6)
    height = 3.2 * ring + face * (1.0 + 0.0022 * r ** 2) + 0.05 * noise(s, s, 6)
    mid = noise(s, s, 60)
    albedo = BRASS * (0.8 + 0.4 * mid[..., None]) * (1 - face[..., None]) + np.array([0.050, 0.046, 0.042]) * face[..., None]
    rgb = shade(height * 2, albedo, 1 - face, np.where(face > 0.5, 0.45, 0.7))
    rgb *= (1 - 0.6 * (1 - ramp(np.abs(r - (R - 7)), 0, 1.6)))[..., None]
    rgb += (face * soft(np.clip(1 - np.hypot(x + 8, (y + 20) * 1.9) / 26, 0, 1)) * 0.075)[..., None]
    save(rgb, 1 - ramp(r, R - 0.5, R + 0.3), 'caja_tecla.png', (KEY * 3, KEY * 3))


plate()
key()
