"""Prepara las imágenes de referencia de las criaturas para que el generador las pinte sobre los modelos.

Uso: python Tools/prepare-creature-art.py <carpeta con las láminas .webp> [salida]
- Muestras de piel: quita las sombras grandes y las hace continuas por los bordes.
- Cabezas: recorta cada vista, quita el contorno y el fondo y extiende el color hacia fuera (así no se cuela el gris).
Las láminas originales no están en el repositorio. Salida: ArtSource/Creatures.
"""
import os, sys
import numpy as np
from PIL import Image, ImageFilter

SRC = sys.argv[1]
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "ArtSource", "Creatures")


def load(name): return Image.open(f"{SRC}/{name}.webp").convert("RGB")


def blur(a, r):
    """Desenfoque que da la vuelta por los bordes (a: alto x ancho x canales)."""
    for ax in (0, 1, 0, 1):
        k = int(r); n = a.shape[ax]; k = min(k, n // 2 - 1)
        p = np.concatenate([np.take(a, range(n - k - 1, n), ax), a, np.take(a, range(0, k), ax)], ax)
        c = np.cumsum(p, ax); m = 2 * k + 1
        a = (np.take(c, range(m, m + n), ax) - np.take(c, range(0, n), ax)) / m
    return a


def swatch(name, out, flatten, gain=(1, 1, 1), contrast=1.0, saturation=1.0, size=1024):
    im = load(name); s = min(im.size); im = im.crop((0, 0, s, s)).resize((size, size), Image.LANCZOS)
    a = np.asarray(im).astype(np.float64) / 255
    # Continua: funde cada borde con la misma imagen desplazada media vuelta.
    b = np.roll(a, (size // 2, size // 2), (0, 1)); t = np.abs(np.linspace(-1, 1, size)); w = np.clip((np.maximum.outer(t, t) - 0.72) / 0.24, 0, 1)
    w = (w * w * (3 - 2 * w))[..., None]; a = a * (1 - w) + b * w
    # Sin sombras grandes: la luz la pone el juego.
    lum = a.mean(2, keepdims=True); a = a * (1 - flatten + flatten * lum.mean() / np.maximum(0.05, blur(lum, 70)))
    m = a.mean((0, 1)); a = m + (a - m) * contrast
    g = a.mean(2, keepdims=True); a = (g + (a - g) * saturation) * np.array(gain)
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(f"{OUT}/{out}.png"); print(out, a.mean((0, 1)).round(3))


def view(name, out, box, erode):
    """box: izquierda, arriba, derecha, abajo en fracción de la lámina."""
    im = load(name); W, H = im.size
    im = im.crop((int(box[0] * W), int(box[1] * H), int(box[2] * W), int(box[3] * H))); a = np.asarray(im).astype(np.float64) / 255
    h, w = a.shape[:2]
    bg = np.median(np.concatenate([a[:8].reshape(-1, 3), a[:, :8].reshape(-1, 3)]), 0)
    sat = a.max(2) - a.min(2); flat = (np.abs(a - bg).max(2) < 0.085) & (sat < 0.045)
    # Solo el gris que toca el marco es fondo.
    seen = np.zeros((h, w), bool); seen[0], seen[:, 0], seen[:, -1] = flat[0], flat[:, 0], flat[:, -1]
    while True:
        g = seen.copy()
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): g |= np.roll(g, d, ax)
        g &= flat
        if (g == seen).all(): break
        seen = g
    mask = Image.fromarray((~seen * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(9))
    for _ in range(erode): mask = mask.filter(ImageFilter.MinFilter(3))
    m = (np.asarray(mask) > 128).astype(np.float64)[..., None]
    # Extiende el color de dentro hacia fuera.
    c, k = a * m, m.copy()
    for r in (2, 4, 8, 16, 32, 64, 128):
        cc, kk = blur(c, r), blur(k, r); fill = cc / np.maximum(kk, 1e-4); grow = (k < 0.02) & (kk > 0.002)
        c = np.where(grow, fill, c); k = np.where(grow, 1.0, k)
    c = np.where(k > 0.02, c / np.maximum(k, 0.02), bg)
    Image.fromarray((np.dstack([np.clip(c, 0, 1), m[..., 0]]) * 255).astype(np.uint8)).save(f"{OUT}/{out}.png"); print(out, w, h)


os.makedirs(OUT, exist_ok=True)
swatch("trepador_D_piel_seca", "climber_dry", 0.7, (0.80, 0.80, 0.78), 1.15)
swatch("trepador_E_piel_humeda", "climber_wet", 1.0, (0.80, 0.80, 0.82), 1.0, 0.8)
swatch("residente_C_piel", "resident_skin", 0.6, (1.25, 1.2, 1.15), 1.25)
swatch("residente_D_corteza", "resident_bark", 0.6, (0.78, 0.80, 0.82), 1.0, 0.62)
swatch("cabrio_C_piel", "goat_skin", 0.7, (0.74, 0.73, 0.72), 1.2)
swatch("cabrio_D_pelaje", "goat_fur", 0.5, (1.0, 0.98, 0.95), 1.0)
swatch("cabrio_E_cuerno", "goat_horn", 0.3, (0.9, 0.88, 0.84), 1.1)
view("trepador_B_cabeza", "climber_head_front", (0.070, 0.255, 0.275, 0.790), 9)
view("trepador_B_cabeza", "climber_head_side", (0.300, 0.255, 0.510, 0.790), 9)
view("residente_B_cabeza", "resident_head_front", (0.055, 0.240, 0.290, 0.752), 3)
view("residente_B_cabeza", "resident_head_left", (0.290, 0.240, 0.515, 0.752), 3)
view("residente_B_cabeza", "resident_head_right", (0.523, 0.240, 0.745, 0.752), 3)
view("cabrio_B_cabeza", "goat_head_front", (0.045, 0.235, 0.300, 0.752), 3)
view("cabrio_B_cabeza", "goat_head_left", (0.290, 0.235, 0.515, 0.752), 3)
