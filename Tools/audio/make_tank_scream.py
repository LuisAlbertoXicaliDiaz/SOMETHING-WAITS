"""Alarido del sujeto que despierta dentro de un tubo (usuario, 2026-12-23): más agudo y más fuerte que el golpe que sonaba antes.

Generado con código (numpy), sin grabaciones. Escribe: tubo_grito.wav
Uso: python Tools/audio/make_tank_scream.py
"""
import os, uuid, wave
import numpy as np

SR = 48000
OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Resources', 'Audio')
rng = np.random.default_rng(2312)
N = int(1.95 * SR); t = np.arange(N) / SR


def shape(x, curve):
    """Filtro por tramos en frecuencia: curve(f) -> ganancia."""
    return np.fft.irfft(np.fft.rfft(x) * curve(np.fft.rfftfreq(len(x), 1 / SR)), len(x))


def slow(rate):
    return np.interp(t, np.arange(0, t[-1] + 1 / rate, 1 / rate), rng.standard_normal(int(t[-1] * rate) + 2))


def voice(base, start, seed_shift, rough):
    """Garganta que se rompe: sube de golpe, tiembla y se quiebra al final."""
    f = base * np.interp(t, [0, .05, .16, .55, 1.0, 1.45, 1.95], [.55, 1.05, 1.32, 1.42, 1.36, 1.12, .70]) * (1 + .020 * slow(38) + .030 * np.sin(2 * np.pi * 8.5 * t + seed_shift))
    ph = 2 * np.pi * np.cumsum(f) / SR
    src = sum(np.sin(k * ph + .7 * k) / k ** .62 for k in range(1, 13) if base * 1.42 * k < 19000)
    crack = (slow(16) > .55).astype(float); crack = np.convolve(crack, np.ones(240) / 240, 'same')
    src = src * (1 - .45 * crack) + crack * .8 * sum(np.sin((k + .5) * ph) / (k + 1) ** .5 for k in range(8))
    src *= 1 + rough * np.sin(2 * np.pi * (74 + 9 * slow(12)) * t)                             # aspereza de 70-80 Hz: lo que el oído entiende como alarma
    return src * (t >= start) * np.clip((t - start) / .012, 0, 1)


peaks = lambda f: .22 / (1 + (f / 9000) ** 4) + 1.0 * np.exp(-((f - 1500) / 420) ** 2) + 1.25 * np.exp(-((f - 3100) / 620) ** 2) + .9 * np.exp(-((f - 4600) / 800) ** 2) + .35 * np.exp(-((f - 8200) / 2200) ** 2)
hp = lambda f: 1 / (1 + (330 / np.maximum(f, 1)) ** 4)
scream = voice(980, 0, 0, .55) + .62 * voice(1395, .03, 2.1, .7) + .40 * voice(655, .015, 4.0, .4)
air = rng.standard_normal(N) * (1 + .5 * np.sin(2 * np.pi * 77 * t))
scream = shape(scream / np.abs(scream).max() + .20 * air, lambda f: peaks(f) * hp(f))
level = np.interp(t, [0, .008, .10, 1.05, 1.45, 1.95], [0, .9, 1, .92, .45, 0])
scream = scream / np.abs(scream).max() * level

glass = np.zeros(N)                                                                             # palmada en el cristal y su zumbido
for at, g in ((0, 1), (.21, .55), (.40, .7), (.63, .45)):
    k = t >= at; q = t[k] - at
    glass[k] += g * ((rng.standard_normal(k.sum()) * .5 + 1.3 * np.sin(2 * np.pi * 92 * q)) * np.exp(-q * 30) + (.30 * np.sin(2 * np.pi * 1240 * q) + .22 * np.sin(2 * np.pi * 2675 * q) + .15 * np.sin(2 * np.pi * 5130 * q)) * np.exp(-q * 9))

tail = rng.standard_normal(int(.5 * SR)) * np.exp(-np.arange(int(.5 * SR)) / SR * 11)           # sala de azulejo
wet = np.fft.irfft(np.fft.rfft(scream, 2 * N) * np.fft.rfft(tail, 2 * N), 2 * N)[:N]
mix = np.tanh(3.4 * scream + .9 * glass + .5 * wet / np.abs(wet).max())
mix *= np.interp(t, [0, 1.75, 1.95], [1, 1, 0]); mix = mix / np.abs(mix).max() * .98
path = os.path.join(OUT, 'tubo_grito.wav')
with wave.open(path, 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype('<i2').tobytes())
if not os.path.exists(path + '.meta'):
    text = open(os.path.join(OUT, 'huesped_alarido.wav.meta'), encoding='utf-8').read()
    old = next(line for line in text.splitlines() if line.startswith('guid:'))
    open(path + '.meta', 'w', encoding='utf-8', newline='\n').write(text.replace(old, 'guid: ' + uuid.uuid4().hex))
f = np.abs(np.fft.rfft(mix)); fr = np.fft.rfftfreq(N, 1 / SR)
print('tubo_grito', round(N / SR, 2), 's  rms', round(float((mix[:int(1.2 * SR)] ** 2).mean() ** .5), 3), 'centroide', int((f * fr).sum() / f.sum()), 'Hz  dominante', int(fr[f.argmax()]), 'Hz')
