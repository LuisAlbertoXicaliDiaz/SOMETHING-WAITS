"""Sonidos de Presión en Criogenia, Pedir auxilio y El traslado (Docs/design/MISIONES_SORPRESA_PLAN.md). Todo sale de grabaciones CC0: aquí solo se corta, se nivela y se empalma.

  valvula_giro       media vuelta de una válvula          vapor_revienta     la línea revienta
  radio_ruido        bucle: la radio sin señal            radio_telegrafo    bucle: transmitiendo
  chispas            bucle: interruptor saltado           interruptor_salta, interruptor_sube
  capsula_latido     un latido: dos golpes

Los nombres los pide SurpriseSounds.cs. Originales fuera del repositorio, en Downloads/Sonidos/MisionesSorpresa (y 1092.wav en PiezasCamioneta); orígenes en Docs/AUDIO_SOURCES.md.
Uso: python -I Tools/audio/make_surprise_sounds.py [carpeta de los originales]
"""
import os
import subprocess
import sys
import wave

import numpy as np

RATE = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Resources', 'Audio')
FROM = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser('~'), 'Downloads', 'Sonidos', 'MisionesSorpresa')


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


# Válvula: un tirón de rueda oxidada, más lento para que pese.
save('valvula_giro', firm(shape(original('volante_559470.mp3', .25, 1.05, .78, .25), 70, 6500), 2.5), .6)

# Vapor: la olla en el instante en que suelta la presión, que se va apagando.
x = original('0805.wav', 22.72, 25.9, .85, .4)
x *= np.exp(-np.arange(len(x)) / RATE / 1.3)
save('vapor_revienta', firm(shape(x, 110, 9000), 2.), .85)

# Radio sin señal: onda corta, con los huecos levantados.
save('radio_ruido', firm(even(shape(ring([original('radio_257879.mp3', 6.5, 11.6, fade=.005)], .6), 180, 5000), .5), 1.5), .45)

# Telégrafo: seis llamadas y vuelta a empezar, cortando siempre en el silencio de delante.
save('radio_telegrafo', shape(original('morse_347147.mp3', .70, 14.21, fade=.01), 250, 5000), .45)

# Chispas: tres ráfagas de soldadura con pausas.
x = np.zeros(int(4.2 * RATE))
for at, a, b in ((.05, 2.75, 3.70), (1.75, 5.33, 5.92), (2.75, 7.95, 8.82)):
    p = original('0952.wav', a, b, 1., .06)
    s = int(at * RATE)
    x[s:s + len(p)] += p / level(p)
save('chispas', firm(shape(x, 250, 9500), 2.5), .5)

# Interruptor: salta de golpe (con el mismo más lento debajo) y se sube con un chasquido.
SWITCH = os.path.join(os.path.dirname(FROM.rstrip('/\\')), 'PiezasCamioneta', '1092.wav')
trip, under = take(SWITCH, 4.035, 4.5, .9, .15), take(SWITCH, 4.035, 4.5, .55, .3)
x = np.zeros(len(under))
x[:len(trip)] += trip
save('interruptor_salta', firm(x + .7 * shape(under, 40, 600), 3.), .8)
save('interruptor_sube', firm(shape(take(SWITCH, 2.425, 2.85, .95, .15), 60, 9000), 3.), .6)

# Latido: una pareja de golpes de un corazón tranquilo, con los graves recortados para que se oiga también en altavoces pequeños. El primero cae a 0,10 s, como el bulto del modelo (CapsuleBody).
save('capsula_latido', firm(shape(original('1929.wav', 5.75, 6.4, 1., .15), 110, 1400), 5.), .8)
