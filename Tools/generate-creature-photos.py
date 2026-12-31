"""Expediente de las criaturas (crear partida): fotos en papel, marca de lápiz rojo.

Uso: python Tools/generate-creature-photos.py [carpeta de salida] [una sola criatura]
Lee BuildLogs/Captures/foto_<id>.png, que hace la prueba CreaturePhotoTests.PhotographTheSix; la de Dogdi es la cara de su concepto (7_hound.png). Mismo resultado siempre.
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

BASE = Path(__file__).resolve().parent.parent
OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else BASE / "Assets/_Project/Resources/UI/Expediente"
OUT.mkdir(parents=True, exist_ok=True)
# Solo se ve un trozo de cada una, para que siga habiendo misterio (usuario, 2026-12-23). En tantos por uno de la foto original:
# recorte (izquierda, arriba, ancho) y luces (x, y, radio x, radio y, fuerza); lo demás se pierde en lo oscuro.
IDS = {
    "rastreador": ((0.10, 0.20, 0.62), ((0.36, 0.42, 0.085, 0.045, 0.9),)),            # unos dientes
    "huesped": ((0.14, 0.14, 0.60), ((0.44, 0.34, 0.048, 0.034, 1.0), (0.445, 0.45, 0.05, 0.03, 0.28))),   # un ojo
    "observador": ((0.26, 0.02, 0.66), ((0.576, 0.18, 0.050, 0.036, 1.6),)),          # un ojo entre alambres
    "trepador": ((0.22, 0.14, 0.72), ((0.47, 0.418, 0.046, 0.036, 0.85), (0.84, 0.32, 0.07, 0.07, 0.22))),  # un ojo y una pata
    "residente": ((0.24, 0.12, 0.62), ((0.625, 0.41, 0.050, 0.050, 0.9),)),            # los dientes de la grieta
    "cabrio": ((0.24, 0.06, 0.66), ((0.65, 0.14, 0.075, 0.055, 0.55), (0.565, 0.372, 0.032, 0.024, 0.9))),  # la punta de un cuerno y un ojo
    "carnicero": ((0.09, 0.21, 0.62), ((0.385, 0.622, 0.070, 0.030, 1.0), (0.365, 0.548, 0.060, 0.034, 0.60))),   # los dientes y la jeta
    "dogdi": ((0.12, 0.13, 0.76), ((0.53, 0.68, 0.115, 0.040, 1.0), (0.615, 0.415, 0.036, 0.034, 0.75))),   # la sonrisa y un ojo
}

def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def cloud(w, h, cell, rng):
    grid = rng.random((h // cell + 3, w // cell + 3)).astype(np.float32)
    return np.asarray(Image.fromarray(grid).resize((w + 2 * cell, h + 2 * cell), Image.BICUBIC))[:h, :w]


def photo(i, name, crop, lights):
    w, h = 480, 528
    img = Image.open(BASE / f"BuildLogs/Captures/foto_{name}.png").convert("RGB")
    left, top, share = crop
    wide, high = share, share * img.width * h / w / img.height
    img = img.crop((int(left * img.width), int(top * img.height), int((left + wide) * img.width), int((top + high) * img.height))).resize((w, h), Image.LANCZOS)
    rgb = np.asarray(img).astype(np.float32) / 255
    grey = rgb @ np.array([0.36, 0.50, 0.14], np.float32)
    lo, hi = np.percentile(grey, (2, 98.6))
    grey = np.clip((grey - lo) / max(hi - lo, 0.05), 0, 1) ** 0.86
    rng = np.random.default_rng(300 + i)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    away = np.hypot((xx - w / 2) / (w * 0.62), (yy - h * 0.46) / (h * 0.62))
    grey = 0.035 + 1.0 * grey * (1 - 0.60 * step(0.55, 1.25, away))
    seen = np.zeros_like(grey)
    ragged = 0.55 * (cloud(w, h, 60, rng) - 0.5) + 0.25 * (cloud(w, h, 17, rng) - 0.5)  # borde irregular, como mal revelado
    for x, y, rx, ry, power in lights:
        d = np.hypot(((xx / w) * wide + left - x) / rx, ((yy / h) * high + top - y) / ry)
        seen = np.maximum(seen, power * (1 - step(0.35, 2.4, d + 0.7 * ragged)) ** 1.15)
        seen = np.maximum(seen, 0.20 * min(power, 1) * (1 - step(1.0, 6.0, d + ragged)))  # alrededor, apenas se adivina
    grey = 0.035 + (grey - 0.035) * (0.012 + 0.988 * seen)
    grey += rng.normal(0, 0.024, grey.shape)
    grey += 0.012 * step(0.72, 0.95, cloud(w, h, 70, rng))  # manchas del revelado
    for _ in range(5):  # rayas del negativo
        x0, lean, top, tall = rng.uniform(0, w), rng.uniform(-0.03, 0.03), rng.uniform(0, h * 0.6), rng.uniform(60, 260)
        d = np.abs(xx - x0 - (yy - top) * lean)
        grey += 0.16 * np.exp(-(d / 0.7) ** 2) * ((yy > top) & (yy < top + tall))
    out = np.clip(grey, 0, 1)[..., None] * np.array([1.0, 0.955, 0.86])
    Image.fromarray((np.clip(out, 0, 1) * 255).round().astype(np.uint8), "RGB").save(OUT / f"criatura_{name}.png", optimize=True)


def circle():
    """Vuelta y pico de lápiz graso rojo alrededor de la foto."""
    w, h = 580, 640
    rng = np.random.default_rng(41)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    ink = np.zeros((h, w), np.float32)
    turns = np.linspace(-0.55, 2 * np.pi * 1.22 - 0.55, 1500)
    wobble = np.interp(np.arange(1500), np.linspace(0, 1500, 26), rng.normal(0, 1, 26))
    press = np.interp(np.arange(1500), np.linspace(0, 1500, 60), rng.uniform(0.55, 1, 60))
    for k, a in enumerate(turns):
        grow = 1 - 0.055 * (k / 1500)
        # Casi un rectángulo redondeado: rodea la foto sin taparla.
        c, s, p = np.cos(a), np.sin(a), 0.50
        x = w / 2 + np.sign(c) * abs(c) ** p * (w * 0.455 * grow) + wobble[k] * 3.2
        y = h / 2 + np.sign(s) * abs(s) ** p * (h * 0.462 * grow) + wobble[(k + 400) % 1500] * 3.2
        x0, x1, y0, y1 = int(max(0, x - 9)), int(min(w, x + 10)), int(max(0, y - 9)), int(min(h, y + 10))
        if x0 >= x1 or y0 >= y1: continue
        d = np.hypot(xx[y0:y1, x0:x1] - x, yy[y0:y1, x0:x1] - y)
        ink[y0:y1, x0:x1] = np.maximum(ink[y0:y1, x0:x1], (1 - step(2.6, 4.6, d)) * press[k])
    wax = 0.45 + 0.55 * step(0.25, 0.62, cloud(w, h, 4, rng))
    a = np.asarray(Image.fromarray((np.clip(ink * wax, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6))).astype(np.float32) / 255
    rgb = np.broadcast_to(np.array([0.70, 0.055, 0.04]), (h, w, 3))
    Image.fromarray((np.dstack([rgb, a]) * 255).round().astype(np.uint8), "RGBA").save(OUT / "marca_roja.png", optimize=True)


ONLY = sys.argv[2] if len(sys.argv) > 2 else None
for n, creature in enumerate(IDS):
    if ONLY in (None, creature): photo(n, creature, *IDS[creature])
if ONLY is None: circle()
