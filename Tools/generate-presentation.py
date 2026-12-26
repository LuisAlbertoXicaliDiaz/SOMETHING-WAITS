"""Pantalla de presentación con el nombre del autor: las letras gastadas, su resplandor y las mismas letras tras el zarpazo.
Escribe Resources/UI/Presentacion/*.png · Uso: python Tools/generate-presentation.py [carpeta de salida]"""
from pathlib import Path
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
ROOT = Path(__file__).resolve().parent.parent
OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "Assets/_Project/Resources/UI/Presentacion"
OUT.mkdir(parents=True, exist_ok=True)
NAME, W, H, K = "LUIS DIAZ", 2048, 768, 2
rng = np.random.default_rng(7)
w, h = W * K, H * K

def noise(cells, detail=3):
    out = np.zeros((h, w), np.float32); amp = 1.0
    for _ in range(detail):
        g = Image.fromarray((rng.random((max(2, cells * h // w), cells)) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
        out += amp * (np.asarray(g, np.float32) / 255 - .5); amp *= .55; cells *= 2
    return out

# Letras anchas y separadas, con cada una un pelo fuera de su sitio.
font = ImageFont.truetype(str(ROOT / "Assets/_Project/Resources/UI/Fonts/SpecialElite-Regular.ttf"), 400 * K // 1)
gap = 26 * K
widths = [font.getlength(c) * (.62 if c == " " else 1) for c in NAME]
total = sum(widths) + gap * (len(NAME) - 1)
scale = min(1, w * .86 / total)
font = ImageFont.truetype(font.path, int(font.size * scale)); gap *= scale
im = Image.new("L", (w, h)); d = ImageDraw.Draw(im); x = (w - total * scale) / 2
for c, cw in zip(NAME, widths):
    d.text((x, h / 2 + rng.normal(0, 3 * K)), c, 255, font, anchor="lm"); x += cw * scale + gap
soft = np.asarray(im.filter(ImageFilter.GaussianBlur(5 * K)), np.float32) / 255
shape = np.clip((soft - .47 + noise(150) * .16) * 9, 0, 1)                       # borde comido
wear = np.clip((noise(60, 5) + .34) * 5, .10, 1) * np.clip((noise(420, 2) + .52) * 4, .35, 1)
streak = np.asarray(Image.fromarray((rng.random((6, 260)) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32) / 255
ink = shape * wear * (.72 + .28 * streak)
yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)

def save(name, rgb, a, size=(W, H)):
    px = np.dstack([np.broadcast_to(np.asarray(c, np.float32), (h, w)) for c in rgb] + [a])
    art = Image.fromarray((np.clip(px, 0, 1) * 255).astype(np.uint8), "RGBA").resize(size, Image.LANCZOS)
    page = Image.new("RGBA", (size[0], size[0] // 2)); page.paste(art, (0, (page.height - art.height) // 2)) # 2:1, para que Unity no la estire
    page.save(OUT / name)

shade = .74 + .26 * np.clip(1.25 - yy / h, 0, 1)
save("nombre.png", (shade, shade * .965, shade * .90), ink)
halo = np.asarray(im.filter(ImageFilter.GaussianBlur(34 * K)), np.float32) / 255
save("nombre_halo.png", (1, 1, 1), np.clip(halo * 1.5, 0, 1), (W // 4, H // 4))

# El zarpazo: cuatro tajos en diagonal que se llevan la tinta y dejan el borde al rojo.
cut = np.zeros((h, w), np.float32); rim = np.zeros((h, w), np.float32)
for i, (off, wide, a, b) in enumerate(((-.150, 11, .10, .84), (-.050, 17, .04, .95), (.052, 15, .07, .97), (.150, 9, .20, .88))):
    v = yy / h; t = np.clip((v - a) / (b - a), 0, 1)
    mid = w * (.60 + off - .20 * v + .018 * np.sin(v * 3 + i))
    rough = np.interp(yy[:, 0], np.linspace(0, h, 90), rng.normal(0, 1.5 * K, 90))[:, None]
    r = wide * K * np.maximum(np.sin(np.pi * t ** .7), 0) ** .8
    dist = np.abs(xx - mid + rough) - r; on = (v > a) & (v < b) & (r > .5)
    cut = np.maximum(cut, np.clip(.5 - dist / K, 0, 1) * on)
    rim = np.maximum(rim, np.exp(-np.maximum(dist, 0) / (5 * K)) * on * (.55 + .45 * np.clip(noise(200, 2) * 2 + .5, 0, 1)))
deep = np.clip(noise(90, 4) * .9 + .55, .25, 1)                                   # sangre: más oscura a trozos
edge = np.clip(rim * (1 - cut), 0, 1) * (.16 + .84 * shape)
rest = ink * (1 - cut) * (1 - edge)
a = np.clip(rest + edge * .95 + cut * .96, 0, 1); n = np.maximum(rest + edge + cut, 1e-4)
save("nombre_tajo.png", [(rest * shade * t + edge * e + cut * c * deep) / n for t, e, c in ((1, .78, .40), (.965, .045, .010), (.90, .030, .012))], a)
print("ok", OUT)
