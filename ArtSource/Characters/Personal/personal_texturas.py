"""Texturas del personal de las cintas, a partir de las de MakeHuman (CC0).  python personal_texturas.py <carpeta de datos de MPFB> <carpeta de Unity> [Quien ...]"""
import glob, os, sys
import numpy as np
from PIL import Image
from quienes import STAFF

DATA, TEXOUT = sys.argv[1:3]
for WHO in sys.argv[3:] or STAFF:
    gender, age, muscle, weight, folk, height, skin, eyes, hair, brow, suit, shoes, coat, tone, face = STAFF[WHO]
    def save(img_path, slot, edit=None, size=1024):
        im = Image.open(img_path).convert("RGBA"); a = np.asarray(im, np.float32) / 255; a = edit(a.copy()) if edit else a; Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((size, size), Image.LANCZOS).save(f"{TEXOUT}/T_{WHO}_{slot}.png")


    png = lambda *p: sorted(q for q in glob.glob(os.path.join(DATA, *p)) if not any(x in q for x in ("_NRM", "_SPEC", "normal", "_ao")))[0]


    def whiten(a):
        """El paño oscuro de la americana pasa a blanco conservando costuras y sombras; camisa, corbata y puños se quedan."""
        l = a[..., :3].mean(2); h, w = l.shape; yy, xx = np.mgrid[0:h, 0:w]; u, v = xx / w, yy / h; tie = (v < .19) & (u > .345) & (u < .42) & (a[..., 2] - a[..., 0] > .015) | (v < .19) & (u > .352) & (u < .405) & (v > .07); cloth = (l < .33) & ~tie; k = np.clip((l / .17) ** .8, .25, 1.25)[..., None]
        white = np.array([.80, .81, .80]) * k; a[..., :3] = np.where(cloth[..., None], white, a[..., :3]); TIE = dict(Direccion=(.30, .07, .07), Quimico=(.10, .20, .16), Ayudante=(.16, .18, .30), Veterinario=(.24, .17, .06), Enfermera=(.12, .24, .26)).get(WHO, (.62, .62, .60)); a[..., :3] = np.where(tie[..., None], np.array(TIE) * np.clip(l[..., None] / .35, .55, 1.25), a[..., :3]); a[..., 3] = 1; return a


    def fabric(col, keep_light=True):
        def f(a):
            l = a[..., :3].mean(2, keepdims=True); m = np.median(l); mask = (l < .40) if keep_light else np.ones_like(l, bool); a[..., :3] = np.where(mask, np.array(col) * np.clip(l / max(m, .05), .3, 1.8), a[..., :3]); a[..., 3] = 1; return a
        return f


    def hair_tone(a):
        op = a[..., 3] > .3; l = a[..., :3].mean(2, keepdims=True); m = l[op].mean(); a[..., :3] = np.array(tone) * np.clip(l / m, .25, 2.4); return a


    save(png("skins", skin, "*.png"), "Piel", size=2048); save(png("eyes", "materials", eyes + "_eye.png"), "Ojos", size=512); save(png("teeth", "teeth_base", "*.png"), "Dientes", size=512); save(png("hair", hair, "*diffuse*.png") if glob.glob(os.path.join(DATA, "hair", hair, "*diffuse*.png")) else png("hair", hair, "*.png"), "Pelo", hair_tone)
    save(png("eyebrows", brow, "*.png"), "Cejas", lambda a: np.concatenate([np.ones_like(a[..., :3]) * np.array(tone) * .7, a[..., 3:]], 2), 512)
    if os.path.exists(os.path.join(DATA, "tongue", "tongue01")): save(png("tongue", "tongue01", "*.png"), "Lengua", size=256)
    cloth = png("clothes", suit, "*diffuse*.png")
    if coat:
        save(cloth, "Bata", whiten); PANTS = dict(Direccion=(.20, .19, .18), Doctora=(.14, .17, .24), Becaria=(.12, .12, .13), Quimico=(.25, .21, .16), Ayudante=(.16, .20, .20), Veterinario=(.22, .20, .13), Enfermera=(.16, .26, .27)); save(cloth, "Ropa", fabric(PANTS[WHO]))
    elif WHO == "Guardia":
        def uniform(a): b_ = a[..., 2] - a[..., 0] > .10; l = a[..., :3].mean(2, keepdims=True); a[..., :3] = np.where(b_[..., None], np.array([.42, .47, .56]) * np.clip(l / .32, .3, 1.7), np.where(a[..., 0:1] - a[..., 2:3] > .06, a[..., :3] * .30, np.array([.075, .08, .10]) * np.clip(l / .25, .3, 2.2))); a[..., 3] = 1; return a
        save(cloth, "Ropa", uniform)
    elif WHO in ("Operario", "Mozo"):
        def overall(a): b_ = a[..., 2] - a[..., 0] > .10; l = a[..., :3].mean(2, keepdims=True); a[..., :3] = np.where(b_[..., None], np.array([.42, .36, .20] if WHO == "Operario" else [.17, .23, .34]) * np.clip(l / np.median(l[b_[..., None]]), .3, 1.8), a[..., :3] * np.array([.80, .80, .78])); a[..., 3] = 1; return a
        save(cloth, "Ropa", overall)
    else:
        def blouse(a): r = a[..., 0] - a[..., 1] > .04; l = a[..., :3].mean(2, keepdims=True); a[..., :3] = np.where((r | (l[..., 0] < .17))[..., None], a[..., :3].mean(2, keepdims=True) * np.array([.5, .8, 1.0]) + .18, np.array([.13, .14, .17]) * np.clip(l / .28, .5, 1.5)); a[..., 3] = 1; return a
        save(cloth, "Ropa", blouse)
    if shoes: save(png("clothes", shoes, "*diffuse*.png"), "Zapatos", lambda a: np.concatenate([np.where((a[..., 2:3] - a[..., 0:1] > .02) & (a[..., :1] > .3), np.array([.10, .10, .115]), a[..., :3]), np.ones_like(a[..., 3:])], 2), 512)


