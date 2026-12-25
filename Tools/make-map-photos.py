"""Fotos de los mapas para «Crear partida» y la pantalla de carga, a partir de capturas del juego (BuildLogs/Captures).
bosque_17_cabanas sale de ForestTests e intro_2_criogenia de IntroSequenceTests. Uso: python Tools/make-map-photos.py"""
import os
from PIL import Image, ImageEnhance, ImageFilter
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
OUT = os.path.join(ROOT, "Assets", "_Project", "Resources", "UI", "Mapas")
os.makedirs(OUT, exist_ok=True)
for name, shot, light in (("mapa_bosque", "bosque_17_cabanas", 1.45), ("mapa_laboratorio", "intro_2_criogenia", 1.35)):
    im = Image.open(os.path.join(ROOT, "BuildLogs", "Captures", shot + ".png")).convert("RGB").resize((1920, 1080), Image.LANCZOS)
    im = ImageEnhance.Brightness(im.filter(ImageFilter.UnsharpMask(2.2, 70, 2))).enhance(light)
    im.save(os.path.join(OUT, name + ".jpg"), quality=92)
    print(name, im.size)
