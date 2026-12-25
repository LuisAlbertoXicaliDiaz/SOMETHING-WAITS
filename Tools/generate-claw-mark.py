"""Arañazo del selector de dificultad: un tajo que entra fino, se abre y sale en punta, con el borde deshilachado. Blanco; el juego lo tiñe.
Escribe Resources/UI/Expediente/aranazo.png · Uso: python Tools/generate-claw-mark.py"""
from pathlib import Path
import numpy as np
from PIL import Image
OUT = Path(__file__).resolve().parent.parent / "Assets/_Project/Resources/UI/Expediente/aranazo.png"
W, H, K = 160, 384, 3
rng = np.random.default_rng(11)
y, x = np.mgrid[0:H * K, 0:W * K].astype(np.float32); u = y / (H * K); x = x / K
def rough(n, a): return np.interp(u[:, 0], np.linspace(0, 1, n), rng.normal(0, a, n))[:, None]
mid = 104 - 58 * u + 9 * np.sin(u * 3.0) + rough(14, 1.1)
def cut(u0, u1, wide, off):
    v = np.clip((u - u0) / (u1 - u0), 0, 1); w = wide * np.maximum(np.sin(np.pi * v ** 0.72), 0) ** 0.8 * (u > u0) * (u < u1)
    left, right = mid + off - w + rough(60, .7) + rough(150, .5), mid + off + w * .82 + rough(60, .7) + rough(150, .5)
    return np.clip(np.minimum(x - left, right - x), 0, 1) * (w > .4)
a = cut(.02, .97, 15, 0)
a = np.maximum(a, cut(.10, .55, 2.6, 25) * .9); a = np.maximum(a, cut(.42, .90, 2.2, -23) * .85)
grain = np.asarray(Image.fromarray((rng.random((H, W)) * 255).astype(np.uint8)).resize((W * K, H * K), Image.BICUBIC)) / 255
a *= np.where(np.abs(x - mid) > 7, .55 + .45 * (grain > .30), 1)
light = .78 + .22 * np.clip(1 - np.abs(x - mid - 3) / 9, 0, 1)
im = np.stack([light, light, light, a], -1)
Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8), "RGBA").resize((W, H), Image.LANCZOS).save(OUT); print(OUT.name)
