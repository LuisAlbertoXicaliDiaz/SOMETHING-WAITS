"""Monta las dos cintas VHS del bosque: rótulos, defectos de cinta y sonido.

Orden:
    python Tools/make-vhs-tapes.py paredes  paredes y suelo limpios, para rodar la primera cinta
    (rodar en el laboratorio: prueba VhsTapeRecorder con SW_CINTAS=1 o 2)
    python Tools/make-vhs-tapes.py 1        (o 2)
    python Tools/make-vhs-tapes.py etiquetas  las pegatinas de las dos cintas
Entrada: BuildLogs/Cintas/<n>/*.jpg y tomas.txt. Salida: Assets/_Project/Art/Video/cinta_<n>.mp4.
"""
import subprocess, sys, wave
from multiprocessing import Pool
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

W, H, FPS, SR = 640, 480, 25, 44100
AUDIO = Path("Assets/_Project/Resources/Audio")
FONTS = "Assets/_Project/Resources/UI/Fonts/"
TAPE = sys.argv[1] if len(sys.argv) > 1 else "1"
SRC = Path("BuildLogs/Cintas") / TAPE
OUT = Path("Assets/_Project/Art/Video")


def font(size, face="IBMPlexMono-SemiBold.ttf"):
    return ImageFont.truetype(FONTS + face, size)


# ---------------- Guion ----------------

CAPTIONS = {
    "recepcion": "Bienvenido a su primer día.",
    "pasillo": "Somos ochenta y cuatro. Nos conocemos todos.",
    "tanques": "El Programa Espera cuida de sus muestras.",
    "invernadero": "Cultivamos lo que comemos. Casi todo.",
    "criogenia": "Los sujetos duermen. No sienten nada.",
    "contencion": "Estas celdas no se han abierto nunca.",
    "grupo": "Somos una gran familia.",
}
CAMERAS = {  # sensor, sitio, hora de inicio en segundos y aviso (texto, segundo en que sale)
    "ronda": ("CAM 11", "CRIOGENIA", 2 * 3600 + 13 * 60 + 37, None),
    "sensor": ("CAM 03", "PASILLO CENTRAL", 2 * 3600 + 14 * 60 + 8, ("SENSOR B-3: MOVIMIENTO", 1.7)),
    "capsula": ("CAM 11", "CRIOGENIA", 2 * 3600 + 16 * 60 + 2, ("TUBO 3: PRESIÓN PERDIDA", 3.3)),
    "celda": ("CAM 07", "CONTENCIÓN", 2 * 3600 + 16 * 60 + 41, ("CELDA 02: ABIERTA", 1.9)),
    "laboratorio": ("CAM 05", "LABORATORIO", 2 * 3600 + 17 * 60 + 12, ("ENERGÍA PRINCIPAL: OFF", 1.0)),
    "huida": ("CAM 02", "PASILLO CENTRAL", 2 * 3600 + 18 * 60 + 25, None),
    "final": ("CAM 03", "PASILLO CENTRAL", 2 * 3600 + 41 * 60 + 5, ("SENSOR C-1: MOVIMIENTO", 0.6)),
}
SCRIPT = {
    "1": [("azul", 1.4), ("titulo", 3.8), *[("toma", n) for n in CAPTIONS], ("despedida", 5.0), ("nieve", 0.8)],
    "2": [("azul", 1.2), ("aviso", 3.2), *[("toma", n) for n in ("ronda", "sensor", "capsula", "celda", "laboratorio", "huida", "mano", "final")], ("nieve", 1.4)],
}


def timeline():
    takes = {}
    for line in (SRC / "tomas.txt").read_text(encoding="utf-8-sig").split("\n"):
        if line.strip():
            name, first, count = line.split()
            takes[name] = (int(first), int(count))
    shots, at = [], 0
    for kind, value in SCRIPT[TAPE]:
        count = takes[value][1] if kind == "toma" else round(value * FPS)
        shots.append((kind, value, at, count, takes[value][0] if kind == "toma" else -1))
        at += count
    return shots, at


# ---------------- Rótulos ----------------

def centred(d, y, text, f, fill, shadow=(0, 0, 0)):
    x = (W - d.textlength(text, font=f)) / 2
    d.text((x + 2, y + 2), text, font=f, fill=shadow)
    d.text((x, y), text, font=f, fill=fill)


def card(kind, t):
    if kind == "nieve":
        return Image.new("RGB", (W, H), (60, 60, 62))
    if kind == "azul":
        im = Image.new("RGB", (W, H), (22, 30, 170))
        ImageDraw.Draw(im).text((52, 44), "PLAY", font=font(34), fill=(235, 235, 235))
        ImageDraw.Draw(im).polygon([(150, 53), (150, 81), (172, 67)], fill=(235, 235, 235))
        return im
    if kind == "aviso":
        im = Image.new("RGB", (W, H), (6, 6, 7))
        d = ImageDraw.Draw(im)
        for i, line in enumerate(("INSTALACIÓN 04", "COPIA DE LAS CÁMARAS", "NOCHE DEL CIERRE", "", "NO BORRAR")):
            if t > 0.25 + i * 0.35:
                d.text((70, 130 + i * 40), line, font=font(28), fill=(214, 222, 214))
        return im
    top, low = np.array([24, 74, 92.0]), np.array([4, 16, 30.0])
    k = np.linspace(0, 1, H)[:, None, None]
    im = Image.fromarray(np.repeat(top * (1 - k) + low * k, W, 1).astype("u1"))
    d = ImageDraw.Draw(im)
    for i in range(5):  # el paquete de rayas de los vídeos de empresa de la época
        d.rectangle((0, 300 + i * 13, W * min(1, t * 1.6 - i * 0.12) if t * 1.6 > i * 0.12 else 0, 306 + i * 13), fill=[(222, 150, 44), (206, 120, 52), (176, 92, 62), (120, 84, 84), (70, 84, 104)][i])
    if kind == "titulo":
        centred(d, 128, "INSTALACIÓN 04", font(52), (240, 236, 220))
        centred(d, 200, "Vídeo de bienvenida", font(30, "IBMPlexMono-Medium.ttf"), (240, 236, 220))
        if t > 0.9:
            centred(d, 392, "Para el personal nuevo", font(24, "IBMPlexMono-Medium.ttf"), (214, 214, 204))
    else:
        centred(d, 118, "Gracias por venir.", font(38), (240, 236, 220))
        if t > 1.6:
            centred(d, 196, "Si de noche oye golpes,", font(28, "IBMPlexMono-Medium.ttf"), (240, 236, 220))
            centred(d, 234, "no conteste.", font(28, "IBMPlexMono-Medium.ttf"), (240, 236, 220))
    return im


def caption(im, text, t):
    if t < 0.5:
        return
    f = font(22)
    lines, line = [], ""
    for word in text.split():
        if ImageDraw.Draw(im).textlength(line + word, font=f) > W - 110:
            lines.append(line.strip())
            line = ""
        line += word + " "
    lines.append(line.strip())
    d = ImageDraw.Draw(im)
    for i, l in enumerate(lines):
        y = 420 - (len(lines) - 1 - i) * 30
        x = (W - d.textlength(l, font=f)) / 2
        for o in ((-2, 0), (2, 0), (0, -2), (0, 2), (2, 2)):
            d.text((x + o[0], y + o[1]), l, font=f, fill=(10, 10, 12))
        d.text((x, y), l, font=f, fill=(246, 236, 150))


def security(im, name, t):
    d = ImageDraw.Draw(im)
    f, white = font(22), (232, 236, 230)

    def put(x, y, text, fill=white):
        d.text((x + 2, y + 2), text, font=f, fill=(0, 0, 0))
        d.text((x, y), text, font=f, fill=fill)

    if name == "mano":
        if t % 1 < 0.6:
            d.ellipse((52, 46, 66, 60), fill=(220, 40, 30))
        put(76, 38, "REC")
        put(W - 190, 38, "02:24:%02d" % (10 + int(t)))
        return
    cam, place, start, alert = CAMERAS[name]
    now = start + int(t)
    put(44, 34, cam)
    put(44, 62, place)
    put(W - 182, 34, "%02d:%02d:%02d" % (now // 3600, now // 60 % 60, now % 60))
    if alert and t > alert[1] and (t - alert[1]) % 0.8 < 0.55:
        put(44, 418, alert[0])
    if name == "final" and t > 3.8:
        text = "¿HAY ALGUIEN AHÍ?"
        y = 384
        put(44, y, text[: int((t - 3.8) * 9)])


# ---------------- Defectos de cinta ----------------

def blur_rows(a, n):
    pad = np.pad(a, ((0, 0), (n, n)), mode="edge").cumsum(1)
    pad = np.pad(pad, ((0, 0), (1, 0)))
    return (pad[:, 2 * n + 1:] - pad[:, :-2 * n - 1])[:, : a.shape[1]] / (2 * n + 1)


def shift_rows(a, by):
    x = np.arange(W)[None, :] - by[:, None]
    i = np.clip(np.floor(x), 0, W - 2).astype(int)
    k = np.clip(x - i, 0, 1)
    rows = np.arange(H)[:, None]
    return a[rows, i] * (1 - k) + a[rows, i + 1] * k


def tape(im, n, damage):
    """damage: 0 = cinta sana, 1 = corte con la imagen rota."""
    rng = np.random.default_rng(n * 7919 + int(TAPE))
    a = np.asarray(im).astype(np.float32)
    if TAPE == "2":
        a = np.clip((a - 6) * 1.42, 0, 255)
    y = a @ np.array([0.299, 0.587, 0.114], np.float32)
    cb, cr = (a[..., 2] - y) * 0.564, (a[..., 0] - y) * 0.713
    if TAPE == "2":
        cb, cr = cb * 0.42 - 2, cr * 0.42 - 3
    else:
        cb, cr = cb * 1.12 - 4, cr * 1.12 + 5
    soft = blur_rows(y, 1)
    y = soft + (soft - blur_rows(soft, 4)) * 0.55  # contorno doble del vídeo doméstico
    cb, cr = blur_rows(blur_rows(cb, 9), 5), blur_rows(blur_rows(cr, 9), 5)
    rows = np.arange(H)
    wave_ = np.sin(rows / 47.0 + n * 0.21) * 0.7 + np.interp(rows, np.linspace(0, H, 60), rng.normal(0, 0.45, 60))
    low = rows > H - 11
    wave_[low] += 26 + rng.normal(0, 6, low.sum())
    band = np.zeros(H, np.float32)
    cycle = (n % 260) / 260
    if cycle < 0.24 or damage > 0:  # banda de seguimiento que sube de vez en cuando
        centre = H * (1.1 - cycle * 5) if damage <= 0 else H * rng.random()
        band = np.exp(-((rows - centre) / (10 + 70 * damage)) ** 2).astype(np.float32)
        wave_ += band * rng.normal(0, 5 + 34 * damage, H)
    y, cb, cr = shift_rows(y, wave_), shift_rows(cb, wave_ + 5), shift_rows(cr, wave_ + 5)
    grain = blur_rows(rng.normal(0, 1, (H, W)).astype(np.float32), 1) * 1.7
    y += grain * (7 + 30 * band[:, None] + 60 * damage)
    drop = rng.random((H, W)) < 0.000004 + 0.012 * band[:, None] ** 2
    if drop.any():
        y += blur_rows(drop.astype(np.float32), 9) * 19 * 150
    cb += np.repeat(np.repeat(rng.normal(0, 3.4, (H // 8, W // 16)), 8, 0), 16, 1)
    cr += np.repeat(np.repeat(rng.normal(0, 3.4, (H // 8, W // 16)), 8, 0), 16, 1)
    cb, cr = cb * (1 - band[:, None] * 0.8), cr * (1 - band[:, None] * 0.8)
    y = y * np.where(rows % 2 == 0, 1.0, 0.93)[:, None] * 0.93 + 11
    out = np.stack([y + 1.403 * cr, y - 0.344 * cb - 0.714 * cr, y + 1.773 * cb], -1)
    return np.clip(out, 0, 255).astype(np.uint8)


def frame(job):
    n, (kind, value, at, count, first) = job
    i = n - at
    t = i / FPS
    if kind == "toma":
        im = Image.open(SRC / f"{first + i:05d}.jpg").convert("RGB")
        caption(im, CAPTIONS[value], t) if TAPE == "1" else security(im, value, t)
    else:
        im = card(kind, t)
    left = count - i
    damage = 1.0 if kind == "nieve" else 0.0
    if TAPE == "2" and kind == "toma":
        damage = max(damage, 0.7 if i < 3 else 0, 0.8 if left < 4 else 0)
        if value in ("capsula", "mano", "final") and left < 12:
            damage = 1.0
        if value == "final" and any(abs(t - c) < 0.09 for c in (2.2, 3.8, 5.4)):
            damage = 0.9
    if TAPE == "1" and kind == "toma" and (i < 2 or value == "criogenia" and left < 8):
        damage = 0.35
    return tape(im, n, damage).tobytes()


# ---------------- Sonido ----------------

def load(name, rate=1.0):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(next(AUDIO.glob(name + ".*[!a]"))), "-ac", "1", "-ar", str(int(SR / rate)), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32)


def add(mix, sound, at, gain=1.0):
    i = int(at * SR)
    if i >= len(mix) or i < 0:
        return
    part = sound[: len(mix) - i]
    mix[i: i + len(part)] += part * gain


def loop(name, seconds, rate=1.0):
    s = load(name, rate)
    return np.tile(s, int(seconds * SR / len(s)) + 2)[: int(seconds * SR)]


def filtered(a, low, high):
    f = np.fft.rfft(a)
    w = np.fft.rfftfreq(len(a), 1 / SR)
    return np.fft.irfft(f / np.sqrt(1 + (w / high) ** 6) * (w / low) ** 2 / (1 + (w / low) ** 2), len(a))


def tune(seconds):
    """Hilo musical de empresa, compuesto aquí: piano eléctrico, bajo y caja de ritmos blandita."""
    out = np.zeros(int(seconds * SR) + SR * 3)
    beat = 60 / 92

    def note(midi, at, length, gain, bright):
        t = np.arange(int(length * SR)) / SR
        f = 440 * 2 ** ((midi - 69) / 12)
        env = np.exp(-t * 2.1) * np.minimum(1, t * 220) * np.minimum(1, (length - t) * 30)
        add(out, np.sin(2 * np.pi * f * t + bright * np.exp(-t * 5) * np.sin(2 * np.pi * f * 2 * t)) * env, at, gain)

    chords = [(60, 64, 67, 71), (57, 60, 64, 67), (62, 65, 69, 72), (55, 59, 65, 69)]
    lead = [76, 79, 83, 79, 76, 72, 74, 76, 77, 81, 84, 81, 79, 77, 74, 71]
    bar, at = 0, 0.0
    while at < seconds:
        c = chords[bar % 4]
        for hit in (0, 1.5, 2.5):
            for m in c:
                note(m, at + hit * beat, beat * 1.4, 0.055, 1.1)
        note(c[0] - 24, at, beat * 1.8, 0.16, 0.5)
        note(c[2] - 24, at + 2 * beat, beat * 1.6, 0.13, 0.5)
        for k in range(4):
            if bar >= 2:
                note(lead[(bar * 4 + k) % 16], at + (k + (0.5 if k % 2 else 0)) * beat, beat * 1.2, 0.075, 2.0)
            n = np.random.default_rng(bar * 4 + k).normal(0, 1, int(0.05 * SR)) * np.exp(-np.arange(int(0.05 * SR)) / SR * 90)
            add(out, n, at + k * beat, 0.02)
        at += 4 * beat
        bar += 1
    return out[: int(seconds * SR)]


def bent(a, seconds, stops):
    """Velocidad de la cinta: stops = [(segundo, velocidad)], con el temblor de siempre."""
    t = np.arange(int(seconds * SR)) / SR
    speed = np.interp(t, *zip(*stops)) * (1 + 0.004 * np.sin(2 * np.pi * 0.7 * t) + 0.0015 * np.sin(2 * np.pi * 6.1 * t))
    return np.interp(np.cumsum(speed), np.arange(len(a)), a, right=0)


def sound(shots, total):
    seconds = total / FPS
    mix = np.zeros(int(seconds * SR))
    at = {v if k == "toma" else k: s / FPS for k, v, s, _, _ in shots}
    rng = np.random.default_rng(5)
    if TAPE == "1":
        song = tune(seconds + 4)
        a, wake, flash, bye = at["titulo"], at["criogenia"] + 6.55, at["grupo"] + 5.16, at["despedida"]
        music = bent(song, seconds - a, [(0, 0.2), (0.5, 1), (wake - a - 0.3, 1), (wake - a + 0.1, 0.55), (wake - a + 0.8, 1), (flash - a, 1), (flash - a + 0.5, 0.86), (bye - a + 1.2, 0.80), (bye - a + 3.6, 0.35), (bye - a + 4.8, 0.05)])
        add(mix, music, a, 1.0)
        add(mix, loop("ambiente_fondo", 8), at["contencion"], 0.35)
        add(mix, load("huesped_golpe"), at["contencion"] + 4.6, 0.35)
        click = rng.normal(0, 1, int(0.03 * SR)) * np.exp(-np.arange(int(0.03 * SR)) / SR * 160)
        add(mix, click, flash, 0.7)
        t = np.arange(int(1.6 * SR)) / SR
        add(mix, np.sin(2 * np.pi * (2600 + 1900 * t) * t) * 0.05 * np.minimum(1, t * 3), flash + 0.1)  # el flash recargando
        for k in range(3):
            add(mix, load("huesped_golpe", 0.8), bye + 3.1 + k * 0.45, 0.55)
    else:
        hum = np.arange(len(mix)) / SR
        mix += 0.018 * np.sin(2 * np.pi * 100 * hum) + 0.008 * np.sin(2 * np.pi * 200 * hum)
        add(mix, loop("ambiente_fondo", seconds), 0, 0.5)
        step = [load(f"bosque_paso_{i}", 1.25) for i in range(1, 7)]

        def steps(start, end, every, gain):
            t, i = start, 0
            while t < end:
                add(mix, step[i % 6], t, gain)
                t += every
                i += 1

        c = at["ronda"]
        steps(c + 0.2, c + 5.2, 0.56, 0.35)
        c = at["sensor"]
        for t in (1.7, 3.3):
            add(mix, load("compuerta_suelta")[: SR // 3], c + t, 0.25)
        c = at["capsula"]
        for t in (1.4, 2.3, 2.7):
            add(mix, load("huesped_golpe", 0.9), c + t, 0.9)
        for i in range(3):
            add(mix, load(f"pisada_cristal_{i + 1}"), c + 3.2 + i * 0.09, 1.6)
        add(mix, load("trepador_captura_golpe"), c + 3.25, 1.0)
        add(mix, load("tubo_grito"), c + 3.35, 0.7)
        add(mix, load("trepador_captura_grito"), c + 3.8, 0.8)
        add(mix, load("trepador_huida"), c + 5.3, 0.8)
        c = at["celda"]
        add(mix, load("compuerta_suelta"), c + 1.75, 0.6)
        add(mix, load("huesped_alarido"), c + 3.75, 0.75)
        add(mix, load("huesped_captura_golpe"), c + 5.0, 1.0)
        c = at["laboratorio"]
        add(mix, load("compuerta_suelta", 0.7), c + 0.85, 0.9)
        t = np.arange(int((at["mano"] + 9 - c - 1.3) * SR)) / SR
        siren = np.sign(np.sin(2 * np.pi * np.where(t % 1.2 < 0.6, 620, 470) * t)) * 0.035
        add(mix, siren, c + 1.3)
        steps(c + 1.4, c + 5.0, 0.17, 0.55)
        add(mix, load("rastreador_rugido"), c + 3.3, 0.9)
        add(mix, load("rastreador_captura_grito"), c + 4.5, 0.85)
        add(mix, load("rastreador_captura_golpe"), c + 4.55, 1.0)
        c = at["huida"]
        steps(c, c + 4.0, 0.15, 0.6)
        add(mix, load("cabrio_embestida_1"), c + 1.2, 0.9)
        add(mix, load("cabrio_captura_golpe"), c + 2.72, 1.1)
        add(mix, load("cabrio_captura_grito"), c + 2.75, 0.8)
        add(mix, load("huesped_grito"), c + 4.4, 0.25)
        c = at["mano"]
        steps(c, c + 3.1, 0.29, 0.9)
        add(mix, load("aturdido_respiracion", 1.5), c, 1.1)
        add(mix, load("rastreador_rugido"), c + 1.5, 0.8)
        add(mix, load("trepador_captura_golpe"), c + 3.4, 1.3)
        add(mix, load("aturdido_respiracion"), c + 4.0, 0.8)
        steps(c + 4.2, c + 7.4, 0.8, 0.8)
        add(mix, load("rastreador_grito"), c + 8.3, 0.9)
        c = at["final"]
        mix[int(c * SR):] *= 0.7
        for t in (2.2, 3.8, 5.4):
            add(mix, load("observador_golpe"), c + t, 0.6)
        add(mix, load("observador_abre"), c + 6.0, 0.7)
        add(mix, load("observador_grito"), c + 7.0, 0.9)
        for k, _, s, n, _ in shots:  # chasquido de cada corte
            if k == "toma":
                add(mix, rng.normal(0, 1, int(0.12 * SR)) * np.linspace(1, 0, int(0.12 * SR)), s / FPS, 0.10)
    snow = [(s, n) for k, _, s, n, _ in shots if k == "nieve"]
    for s, n in snow:
        add(mix, rng.normal(0, 0.16, int(n / FPS * SR)), s / FPS)
    mix = filtered(mix, 130, 4300) + filtered(rng.normal(0, 1, len(mix)), 1200, 6500) * 0.012
    mix = np.tanh(mix / max(1e-6, np.percentile(np.abs(mix), 99.7)) * 0.95)
    edge = int(0.03 * SR)
    mix[:edge] *= np.linspace(0, 1, edge)
    mix[-edge:] *= np.linspace(1, 0, edge)
    return mix * 0.82


def clean_walls():
    """El laboratorio de antes: la misma pared y el mismo suelo, sin desconchones ni manchas."""
    textures, out = Path("Assets/_Project/Art/Textures/Lab"), Path("BuildLogs/Cintas")
    out.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(3)
    a = np.asarray(Image.open(textures / "wall_lab_color.png").convert("RGB")).astype(float)
    wall = np.repeat(np.median(a, axis=1, keepdims=True) * 1.45, a.shape[1], 1) + rng.normal(0, 3, (a.shape[0], a.shape[1], 1))
    tiles = np.asarray(Image.open(textures / "floor_tile_color.png").convert("RGB")).astype(float)
    n = 4  # baldosas por lado
    s = tiles.shape[0] // n
    for y in range(n):
        for x in range(n):
            t = tiles[y * s:(y + 1) * s, x * s:(x + 1) * s]
            edge = max(2, s // 40)
            t[edge:-edge, edge:-edge] = np.median(t.reshape(-1, 3), axis=0)
    for name, image in (("wall_lab", wall), ("floor_tile", tiles * 1.4)):
        Image.fromarray(image.clip(0, 255).astype("u1")).resize((1024, 1024)).save(out / f"{name}.png")


def labels():
    """Pegatinas escritas a máquina, con el papel amarillento."""
    typed, w, h = "SpecialElite-Regular.ttf", 620, 512
    paper, light, ink = (206, 196, 166), (226, 218, 192), (34, 32, 40)
    for n, band, lines in (
        (1, (46, 92, 108), [("BIENVENIDA", 84, 146, ink), ("personal nuevo", 62, 246, ink), ("INST. 04", 56, 350, ink)]),
        (2, (128, 34, 26), [("NOCHE DEL", 92, 146, ink), ("CIERRE", 92, 240, ink), ("NO BORRAR", 56, 350, (138, 30, 24))]),
    ):
        rng = np.random.default_rng(n)
        im = Image.new("RGB", (w, h), paper)
        d = ImageDraw.Draw(im)
        d.rectangle((0, 0, w, 86), fill=band)
        d.text((26, 18), "VHS", font=font(50), fill=light)
        d.text((430, 26), "E-60", font=font(38), fill=light)
        for y in (232, 322, 412):
            d.line((30, y, w - 30, y), fill=(150, 140, 118), width=3)
        for text, size, y, colour in lines:
            d.text((34, y), text, font=font(size, typed), fill=colour)
        x = np.asarray(im).astype(float)
        stains = np.asarray(Image.fromarray((rng.random((9, 11)) * 255).astype("u1")).resize((w, h), 3)).astype(float) / 255
        x = x * (0.80 + 0.26 * stains)[..., None] + rng.normal(0, 5, (h, w, 1))
        across, down = np.arange(w), np.arange(h)
        edge = np.minimum(np.minimum(across, w - 1 - across)[None, :], np.minimum(down, h - 1 - down)[:, None])
        x *= np.clip(0.68 + edge / 60, 0, 1)[..., None]
        out = Path("Assets/_Project/Art/Textures/Lab") / f"etiqueta_cinta_{n}.png"
        Image.fromarray(x.clip(0, 255).astype("u1")).filter(ImageFilter.GaussianBlur(0.7)).resize((512, 512)).save(out)


def main():
    if TAPE == "paredes":
        return clean_walls()
    if TAPE == "etiquetas":
        return labels()
    shots, total = timeline()
    OUT.mkdir(parents=True, exist_ok=True)
    wav = SRC / "sonido.wav"
    with wave.open(str(wav), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((sound(shots, total) * 32000).astype("<i2").tobytes())
    out = OUT / f"cinta_{TAPE}.mp4"
    enc = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-", "-i", str(wav),
                            "-c:v", "libx264", "-profile:v", "main", "-preset", "medium", "-crf", "27", "-g", "25", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "112k", "-movflags", "+faststart", str(out)], stdin=subprocess.PIPE)
    jobs = [(n, s) for s in shots for n in range(s[2], s[2] + s[3])]
    with Pool(6) as pool:
        for data in pool.imap(frame, jobs, 8):
            enc.stdin.write(data)
    enc.stdin.close()
    if enc.wait():
        raise SystemExit("ffmpeg ha fallado")
    print(out, f"{total / FPS:.1f} s", f"{out.stat().st_size / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
