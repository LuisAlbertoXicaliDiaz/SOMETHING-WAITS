"""La sonrisa que se le ve de lejos a oscuras: colmillos separados en un arco muy ancho, blanco sobre negro (se suma y la tiñe HoundEyeShine).

Uso: python -I hound_sonrisa.py   (escribe Hound_sonrisa.png)
De lejos mide unos cuarenta píxeles: pocos dientes, finos y con hueco negro entre ellos, o se vuelve una mancha.
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
W, H, K = 256, 128, 8
im = Image.new('L', (W * K, H * K)); d = ImageDraw.Draw(im); rng = np.random.default_rng(9)
line = lambda u: 92 - 16 * u ** 2 - 52 * abs(u) ** 5  # casi recta, y las comisuras se disparan hacia arriba
N = 9
for up in (True, False):
    for i in range(N if up else N - 1):
        u = (i + (.5 if up else 1.)) / N * 2 - 1; half = .60 / N
        size = (46 if up else 27) * (1 - .55 * abs(u) ** 2.2) * rng.uniform(.80, 1.05)
        if up and i in (2, N - 3): size *= 1.35  # colmillos
        s = 1 if up else -1; x = lambda v: (W / 2 + v * (W / 2 - 14)) * K; lean = -.03 * np.sign(u) * abs(u)
        root = lambda v: line(v) + (-30 if up else 24) * (1 - .55 * abs(v) ** 2)
        d.polygon([(x(u - half), root(u - half) * K), (x(u - half * .55 + lean * .5), (root(u) + s * size * .5) * K), (x(u + lean), (root(u) + s * size) * K), (x(u + half * .55 + lean * .5), (root(u) + s * size * .5) * K), (x(u + half), root(u + half) * K)], fill=255)
small = im.resize((W, H), Image.LANCZOS); sharp, glow = np.asarray(small, float), np.asarray(small.filter(ImageFilter.GaussianBlur(7)), float)
out = np.clip(sharp + glow * .10, 0, 255); edge = np.minimum(np.minimum(np.arange(W), np.arange(W)[::-1])[None] / 8, np.minimum(np.arange(H), np.arange(H)[::-1])[:, None] / 8).clip(0, 1)
Image.fromarray((out * edge).astype('u1')).convert('RGB').save(os.path.dirname(os.path.abspath(__file__)) + '/../../../Assets/_Project/Art/Creatures/Hound/Hound_sonrisa.png')
