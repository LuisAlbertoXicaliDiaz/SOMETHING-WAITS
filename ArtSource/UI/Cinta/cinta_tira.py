"""Junta el giro de los carretes en una tira para el juego y copia la cara. Uso: python -I cinta_tira.py [carpeta de salida]
Tira: 4 columnas x 6 filas, 24 fotogramas a 480x109; la ventana ocupa en la cara (222..1179, 490..708) de 1400x790."""
import sys
from pathlib import Path
from PIL import Image
H = Path(__file__).resolve().parent
OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else H / "../../../Assets/_Project/Resources/UI/Salas"
OUT.mkdir(parents=True, exist_ok=True)
W, T = 480, 109
strip = Image.new("RGB", (W * 4, T * 6))
for i in range(24):
    strip.paste(Image.open(H / f"salida/giro_{i + 1:04d}.png").convert("RGB").resize((W, T), Image.LANCZOS), (i % 4 * W, i // 4 * T))
strip.save(OUT / "cinta_giro.png", optimize=True)
Image.open(H / "salida/cinta_cara.png").save(OUT / "cinta_cara.png", optimize=True)

# Letras gastadas (31 signos, 8 x 4) y sellos de error, con la misma tinta que la imagen aprobada. Blanco con transparencia: el juego los tiñe.
import numpy as np
from PIL import ImageDraw, ImageFilter, ImageFont
FONT = str(H / "../../../Assets/_Project/Resources/UI/Fonts/SpecialElite-Regular.ttf")
SIGNS = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"  # el mismo orden que RoomCode.Alphabet
CW, CH = 180, 240


def worn(size, cell, low, seed, dry=70):
    rng = np.random.default_rng(seed)
    grain = Image.fromarray((rng.random((size[1] // cell + 1, size[0] // cell + 1)) * 255).astype("u1")).resize(size, Image.BICUBIC).filter(ImageFilter.GaussianBlur(0.8))
    return np.clip((np.asarray(grain, float) - dry) / 60, low, 1)


atlas = Image.new("L", (CW * 8, CH * 4))
pen = ImageDraw.Draw(atlas)
for i, c in enumerate(SIGNS):
    pen.text((i % 8 * CW + CW // 2, i // 8 * CH + CH // 2), c, font=ImageFont.truetype(FONT, 205), fill=255, anchor="mm")
alpha = np.asarray(atlas.filter(ImageFilter.GaussianBlur(0.6)), float) * worn(atlas.size, 2, 0.55, 3)
Image.merge("RGBA", [Image.new("L", atlas.size, 255)] * 3 + [Image.fromarray(alpha.astype("u1"))]).save(OUT / "signos.png", optimize=True)

for name, text in {"no_existe": "NO EXISTE", "llena": "LLENA", "empezada": "EMPEZADA", "version": "OTRA VERSIÓN", "sin_conexion": "SIN CONEXIÓN", "cerrada": "CERRADA", "error": "ERROR"}.items():
    f = ImageFont.truetype(FONT, 118)
    w = int(f.getlength(text)) + 90
    stamp = Image.new("RGBA", (w, 180))
    pen = ImageDraw.Draw(stamp)
    pen.rounded_rectangle((8, 8, w - 8, 172), 12, fill=(196, 176, 138, 235), outline=(150, 26, 20, 255), width=11)
    pen.text((w // 2, 96), text, font=f, fill=(150, 26, 20, 255), anchor="mm")
    a = np.asarray(stamp, float).copy()
    a[..., 3] *= worn(stamp.size, 5, 0.6, 5, 34)
    Image.fromarray(a.astype("u1")).save(OUT / f"sello_{name}.png", optimize=True)
