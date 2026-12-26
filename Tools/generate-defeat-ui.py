"""Expediente del equipo (sala previa y pantallas de derrota y de salida): hoja limpia y manchada, fotos de ficha y sellos.

Uso: python Tools/generate-defeat-ui.py [carpeta de salida]. Mismo resultado siempre (semillas fijas).
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parent.parent / "Assets/_Project/Resources/UI"
OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "Expediente"
OUT.mkdir(parents=True, exist_ok=True)


def cloud(w, h, cell, seed, octaves=5):
    """Ruido suave 0–1 sin repetición."""
    rng, total, amount = np.random.default_rng(seed), np.zeros((h, w)), 0.0
    for o in range(octaves):
        c, a = max(2, cell >> o), 0.5 ** o
        grid = rng.random((h // c + 3, w // c + 3)).astype(np.float32)
        total += a * np.asarray(Image.fromarray(grid).resize((w + 2 * c, h + 2 * c), Image.BICUBIC))[:h, :w]
        amount += a
    n = total / amount
    return np.clip((n - n.min()) / (n.max() - n.min()), 0, 1)


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def sheet(name, bloody):
    w, h, pad = 1280, 1040, 24
    rng = np.random.default_rng(7)
    big, fine = cloud(w, h, 420, 1), cloud(w, h, 14, 2, 3)
    fibre = np.asarray(Image.fromarray((rng.random((h, w)) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.7))) / 255 - 0.5
    rgb = np.array([0.735, 0.700, 0.600])[None, None] * (0.86 + 0.17 * big + 0.05 * fine + 0.16 * fibre)[..., None]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    # Bordes gastados: la hoja no acaba en línea recta.
    edge = np.minimum(np.minimum(xx - pad, w - pad - xx), np.minimum(yy - pad, h - pad - yy)) + (cloud(w, h, 40, 3) - 0.5) * 12
    alpha = step(-0.8, 0.8, edge)
    rgb *= (0.62 + 0.38 * step(0, 90, edge + (big - 0.5) * 90))[..., None]
    # Dobleces de haber ido en un bolsillo.
    for along, at, tilt in ((yy, h * 0.52, 0.010), (xx, w * 0.5, -0.006)):
        d = along - at - ((xx if along is yy else yy) - 500) * tilt + (fine - 0.5) * 3
        rgb *= (1 - 0.20 * np.exp(-(d / 1.6) ** 2) + 0.08 * np.exp(-((d - 4) / 3) ** 2))[..., None]
    # Cerco de una taza.
    r = np.hypot(xx - 1120, yy - 905) + (cloud(w, h, 60, 9) - 0.5) * 8
    ring = np.exp(-((r - 92) / 4.5) ** 2) * (0.25 + 0.75 * step(0.35, 0.7, cloud(w, h, 120, 10)))
    rgb *= 1 - ring[..., None] * np.array([0.22, 0.32, 0.42])
    # Sangre en la esquina superior derecha: charco que se sale de la hoja y salpicaduras. Lejos de los textos.
    n = cloud(w, h, 150, 21)
    d = np.hypot((xx - w + 10) / 1.15, yy - 6)
    blood = step(0.0, 5.0, 150 + (n - 0.5) * 190 - d)
    for _ in range(46):
        a, far = rng.uniform(1.75, 2.95), 150 + abs(rng.normal(0, 95))
        cx, cy, size = w - 10 + np.cos(a) * far * 1.15, 6 + np.sin(a) * far, max(1.3, 9 * np.exp(-far / 170) * rng.uniform(0.3, 1.4))
        dx, dy = xx - cx, yy - cy
        u, v = dx * np.cos(a) + dy * np.sin(a), -dx * np.sin(a) + dy * np.cos(a)
        blood = np.maximum(blood, step(-0.7, 0.7, size - np.hypot(u / 1.7, v)))
    dark = np.array([0.205, 0.022, 0.018]) * (0.65 + 0.7 * cloud(w, h, 60, 22))[..., None]
    k = (blood * (0.93 if bloody else 0))[..., None]
    rgb = rgb * (1 - k) + dark * k
    out = np.dstack([np.clip(rgb, 0, 1), alpha])
    Image.fromarray((out * 255).round().astype(np.uint8), "RGBA").save(OUT / name, optimize=True)


def photos():
    for i, path in enumerate(sorted((ROOT / "Portraits").glob("Retrato_*.png"))):
        grey = np.asarray(Image.open(path).convert("L").resize((320, 400), Image.LANCZOS)).astype(np.float32) / 255
        lo, hi = np.percentile(grey, (2, 99.3))
        grey = np.clip((grey - lo) / (hi - lo), 0, 1) ** 0.86
        rng = np.random.default_rng(100 + i)
        grey = 0.07 + 0.80 * grey + rng.normal(0, 0.035, grey.shape) - 0.10 * step(0.62, 0.9, cloud(320, 400, 90, 200 + i))
        rgb = np.clip(grey, 0, 1)[..., None] * np.array([1.0, 0.955, 0.86])
        Image.fromarray((rgb * 255).round().astype(np.uint8), "RGB").save(OUT / path.name.replace("Retrato_", "ficha_").lower(), optimize=True)


def stamp(name, text, ink, w=640, h=200, least=0.0):
    mask = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(mask)
    d.rectangle([12, 12, w - 13, h - 13], outline=255, width=12)
    d.rectangle([32, 32, w - 33, h - 33], outline=255, width=4)
    size = 120
    while True:
        font = ImageFont.truetype(str(ROOT / "Fonts/IBMPlexMono-SemiBold.ttf"), size)
        if d.textlength(text, font=font) < w - 90: break
        size -= 2
    d.text((w / 2, h / 2 - 2), text, font=font, fill=255, anchor="mm", stroke_width=2, stroke_fill=255)
    a = np.asarray(mask).astype(np.float32) / 255
    worn = step(0.20, 0.40, cloud(w, h, 60, 31)) * (0.55 + 0.45 * step(0.25, 0.6, cloud(w, h, 8, 32, 3)))
    a *= np.maximum(worn, least)
    rgb = np.broadcast_to(np.array(ink), (h, w, 3))
    Image.fromarray((np.dstack([rgb, a]) * 255).round().astype(np.uint8), "RGBA").save(OUT / name, optimize=True)


sheet("hoja.png", True)
sheet("hoja_limpia.png", False)
photos()
stamp("sello.png", "NO REGRESÓ", (0.60, 0.045, 0.035))
stamp("sello_regreso.png", "REGRESÓ", (0.24, 0.64, 0.40), w=560, least=0.62)  # más clara y entera: el verde se pierde sobre las fotos
stamp("sello_listo.png", "LISTO", (0.30, 0.52, 0.92), w=440)


def thud():
    """Golpe del sello: tampón contra papel sobre una mesa. Va en Resources/Audio."""
    import wave
    rate, n = 44100, int(44100 * 0.42)
    t, rng = np.arange(n) / rate, np.random.default_rng(5)
    low = np.sin(2 * np.pi * (62 * t + 2.2 * (1 - np.exp(-t * 38)))) * np.exp(-t * 17)
    wood = sum(np.sin(2 * np.pi * f * t + p) * np.exp(-t * d) * a for f, p, d, a in ((188, 0.3, 34, 0.34), (311, 1.1, 48, 0.20), (527, 2.0, 70, 0.10)))
    hiss = np.convolve(rng.normal(0, 1, n), np.ones(9) / 9, "same") * np.exp(-t * 95) * 0.9
    x = (low + wood + hiss) * np.minimum(1, t / 0.0012) * np.minimum(1, (t[-1] - t) / 0.03)
    folder = OUT if len(sys.argv) > 1 else ROOT.parent / "Audio"
    with wave.open(str(folder / "sello_golpe.wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(rate)
        f.writeframes((x / np.abs(x).max() * 0.8 * 32767).astype("<i2").tobytes())


thud()
