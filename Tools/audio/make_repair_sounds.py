"""Sonidos de «La camioneta no arranca» (Docs/design/MISIONES_SORPRESA_PLAN.md). Todo sale de grabaciones CC0: aquí solo se corta, se nivela y se empalma.

  pieza_coger        al recoger una pieza                 montar_trinquete   bucle: apretar la manguera o la batería
  montar_gasolina    bucle: vaciar el bidón               capo_cerrar        al montar lo último
  cargador_pinzas    al poner la batería a cargar         cargador_zumbido   bucle mientras carga
  cargador_listo     al terminar de cargar

Los originales están fuera del repositorio, en Downloads/Sonidos/PiezasCamioneta; orígenes en Docs/AUDIO_SOURCES.md.
Uso: python -I Tools/audio/make_repair_sounds.py [carpeta de los originales]
"""
import os
import subprocess
import sys
import wave

import numpy as np

RATE = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Resources', 'Audio')
FROM = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser('~'), 'Downloads', 'Sonidos', 'PiezasCamioneta')


def take(path, a=0., b=None, speed=1., fade=.02):
    """Trozo de una grabación sin clics en los cortes; speed < 1 la hace más grave y pesada."""
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, '<f4').astype(float)[int(a * RATE): int(b * RATE) if b else None]
    if speed != 1.:
        x = np.interp(np.arange(0, len(x) - 1, speed), np.arange(len(x)), x)
    n = int(fade * RATE)
    x[:88] *= np.linspace(0, 1, 88)
    x[-n:] *= np.linspace(1, 0, n)
    return x


def original(name, *a, **k):
    return take(os.path.join(FROM, name), *a, **k)


def shape(x, low, high):
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    return np.fft.irfft(np.fft.rfft(x) / np.sqrt(1 + (low / np.maximum(f, 1)) ** 4) / np.sqrt(1 + (f / high) ** 4), len(x))


def level(x):
    return np.sqrt((x ** 2).mean())


def ring(pieces, seam):
    """Encadena trozos con fundido y cierra el último sobre el primero: el bucle no tiene corte."""
    n = int(seam * RATE)
    total = sum(len(p) - n for p in pieces)
    out, at = np.zeros(total), 0
    ramp = np.sin(np.linspace(0, np.pi / 2, n))
    for p in pieces:
        p = p / level(p)
        p[:n] *= ramp
        p[-n:] *= ramp[::-1]
        np.add.at(out, (at + np.arange(len(p))) % total, p)
        at += len(p) - n
    return out


def firm(x, k):
    """Redondea los picos muy cortos para que se oiga el resto sin subir el pico."""
    return np.tanh(x / np.abs(x).max() * k)


def even(x, amount, window=.25):
    """Acerca las partes flojas a las fuertes. Da la vuelta por el final: sirve en bucles."""
    n = int(window * RATE)
    w = np.hanning(n)
    e = np.fft.irfft(np.fft.rfft(x ** 2) * np.fft.rfft(w / w.sum(), len(x)), len(x))
    e = np.sqrt(np.maximum(np.roll(e, -n // 2), 1e-12))
    return x * (e / e.max()).clip(.02) ** -amount


def save(name, x, peak):
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes((x * 32767).astype('<i2').tobytes())


# Recoger: un toque de metal corto, de una lata que ya estaba en el juego.
save('pieza_coger', shape(take(os.path.join(OUT, 'lata_2.wav'), .08, .38, .9, .15), 90, 7000), .55)

# Carraca: ocho tirones seguidos, cortados en los silencios.
save('montar_trinquete', firm(shape(original('0794.wav', 9.05, 14.05, .94), 60, 9000), 4.), .6)

# Gasolina: dos chorros encadenados, algo más lentos y sordos para que suene a depósito y no a vaso.
pour = [original('verter_%d.mp3' % n, .04, 1.52, s, .005) for n, s in ((700152, .80), (700153, .86), (700152, .88), (700153, .78))]
save('montar_gasolina', firm(even(shape(ring(pour, .28), 90, 4200), .6), 1.8), .5)

# Capó: el portazo, con el mismo más lento debajo para que pese.
hood, under = original('0119.wav', speed=.9, fade=.12), original('0119.wav', speed=.62, fade=.25)
x = np.zeros(len(under))
x[:len(hood)] += hood
save('capo_cerrar', x + .6 * shape(under, 30, 400), .85)

# Pinzas: un chispazo por borne.
x = np.zeros(int(1.1 * RATE))
for at, a, b, g in ((.0, 1.58, 1.86, .8), (.42, 4.0, 4.56, 1.)):
    p = original('0134.wav', a, b, .9, .06)
    s = int(at * RATE)
    x[s:s + len(p)] += p * g
save('cargador_pinzas', firm(shape(x, 120, 8000), 3.), .6)

# Zumbido: el transformador, empalmado donde las dos ondas coinciden.
hum = shape(original('0064.wav', .2, 10.5, fade=.002), 45, 6000)
seam, base = int(.5 * RATE), int(9.2 * RATE)
best = max(range(base - 900, base), key=lambda k: float(hum[k:k + seam] @ hum[:seam]))
x = hum[:best].copy()
t = np.linspace(0, 1, seam)
x[:seam] = hum[:seam] * t + hum[best:best + seam] * (1 - t)
save('cargador_zumbido', x, .45)

# Lista: salta el interruptor.
save('cargador_listo', firm(shape(original('1092.wav', .25, .75, fade=.1), 60, 9000), 3.), .6)
