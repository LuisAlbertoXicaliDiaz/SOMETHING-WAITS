"""El abuelo de Vanesa hace doce años (usuario, 2027-01-01): pelo, barba y cejas oscuros con alguna cana. Solo para el recuerdo de la cinemática del bosque.
Repinta las texturas de Guardabosques y las deja en Resources/Cine; las pone IntroCamera.Scenes.cs. En el resto del juego sigue igual.
python ArtSource/Characters/Comun/abuelo_joven.py"""
import os, re, uuid
import numpy as np
from PIL import Image, ImageFilter
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../.."))
SRC, OUT = ROOT + "/Assets/_Project/Art/Characters/Guardabosques/T_Guardabosques_%s_BaseColor.png", ROOT + "/Assets/_Project/Resources/Cine/Abuelo_Joven_%s.png"
DARK, LIGHT, GREY = np.array([30, 20, 14.]), np.array([96, 66, 44.]), np.array([150, 144, 136.])
step = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
rng = np.random.default_rng(12)


def save(image, name):
    path = OUT % name; fresh = not os.path.exists(path + ".meta"); image.save(path)
    if fresh:  # se importa igual que la original
        meta = open(SRC % name + ".meta", encoding="utf-8").read()
        open(path + ".meta", "w", encoding="utf-8", newline="\n").write(re.sub(r"guid: \w+", "guid: " + uuid.uuid4().hex, meta, count=1))


# Cabeza: lo gris es pelo, pero solo donde hay pelo (los ojos, los dientes y el cuello de la camisa también son grises).
im = Image.open(SRC % "Cabeza").convert("RGB"); a = np.asarray(im).astype(float); n = a.shape[0] / 510
hi, lo = a.max(2), a.min(2); sat = (hi - lo) / np.maximum(hi, 1)
where = Image.new("L", im.size, 0); w = np.zeros(a.shape[:2])
for x0, y0, x1, y1 in ((112, 0, 500, 222), (286, 160, 400, 445), (14, 150, 58, 405), (212, 215, 242, 385)):  # cráneo, barba, nuca y cejas
    w[int(y0 * n):int(y1 * n), int(x0 * n):int(x1 * n)] = 1
w[int(248 * n):int(346 * n), :int(36 * n)] = 0; w[int(376 * n):, :int(26 * n)] = 0  # la oreja por dentro y el cuello, que caen encima de la nuca
mask = (1 - step(.29, .44, sat)) * step(30, 60, hi) * w
mask = np.asarray(Image.fromarray((mask * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(.8))) / 255.
lum = a.mean(2); t = np.clip((lum - 70) / 130, 0, 1)[..., None]
hair = DARK + (LIGHT - DARK) * t ** 1.5
stray = (rng.random(lum.shape) > .992).astype(float)  # canas: trazos cortos y sueltos
stray = np.asarray(Image.fromarray((stray * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(1.1))) / 255.
hair += (GREY - hair) * np.clip(stray * 2.2, 0, .55)[..., None]
save(Image.fromarray(np.clip(a + (hair - a) * mask[..., None], 0, 255).astype("uint8")), "Cabeza")

# Mechones sueltos: de la raíz oscura a la punta algo más clara; uno de cada catorce pelos, cano.
im = Image.open(SRC % "Pelo").convert("RGBA"); a = np.asarray(im).astype(float); lum = a[..., :3].mean(2); t = np.clip((lum - 60) / 170, 0, 1)[..., None]
hair = DARK + (LIGHT - DARK) * t ** 1.3; cols = a.shape[1]; grey = np.repeat(rng.random(cols // 3 + 1) < 1 / 14, 3)[:cols].astype(float)
hair += (GREY * (.55 + .45 * t) - hair) * (grey[None, :, None] * .8)
save(Image.fromarray(np.dstack([np.clip(hair, 0, 255), a[..., 3]]).astype("uint8"), "RGBA"), "Pelo")
print("hecho")
