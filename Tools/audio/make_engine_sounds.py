"""Generadores del bosque y timbre de la barrera (usuario, 2026-12-26). Generados con numpy, sin grabaciones. La camioneta, en make_truck_sounds.py.
Escribe: generador_arranque.wav, generador_marcha.wav (bucle) y barrera_timbre.wav (bucle) · Uso: python Tools/audio/make_engine_sounds.py"""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Resources", "Audio")
rng = np.random.default_rng(1986)

def shape(x, curve): return np.fft.irfft(np.fft.rfft(x) * curve(np.fft.rfftfreq(len(x), 1 / SR)), len(x))
def bell(f, c, w): return np.exp(-((f - c) / w) ** 2)
def ss(a, b, x): t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def save(name, x, peak=.9):
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x * 32767).astype("<i2").tobytes())
    print(name, round(len(x) / SR, 2), "s · rms", round(float(np.sqrt((x ** 2).mean())), 3))

def motor(N, rate, load, cylinders, knock, uneven=.10, loop=True):
    """Explosiones una a una: golpe grave del escape, picado metálico y soplido. rate: explosiones por segundo (vector); load: fuerza 0–1 (vector)."""
    phase = np.cumsum(rate) / SR
    if loop: phase *= round(phase[-1] / cylinders) * cylinders / phase[-1]        # ciclos enteros: el bucle no tiene corte
    x = np.zeros(N); own = 1 + uneven * rng.standard_normal(cylinders)
    n = int(.11 * SR); t = np.arange(n) / SR
    body = [(np.sin(2 * np.pi * (58 + 5 * c) * t * (1 - .9 * t)) * np.exp(-t / .024) + .55 * np.sin(2 * np.pi * (121 + 7 * c) * t) * np.exp(-t / .014)) for c in range(cylinders)]
    tick = [shape(rng.standard_normal(n), lambda f: bell(f, 1500 + 160 * c, 620) + .5 * bell(f, 3300, 900)) * np.exp(-t / .0045) for c in range(cylinders)]
    puff = [shape(rng.standard_normal(n), lambda f: bell(f, 260, 230)) * np.exp(-t / .030) for c in range(cylinders)]
    at = np.searchsorted(phase, np.arange(int(np.ceil(phase[-1] - 1e-6))))
    for k, i in enumerate(at):
        if i >= N: break
        c = k % cylinders; g = load[i] * own[c] * (1 + .07 * rng.standard_normal())
        s = g * (body[c] + knock * tick[c] * 9 + .8 * puff[c] * 5)
        j = i + np.arange(n)
        if loop: np.add.at(x, j % N, s)
        else: j = j[j < N]; x[j] += s[:len(j)]
    pipe = shape(x, lambda f: 1 / (1 + (f / 5200) ** 4) * (1 + 1.3 * bell(f, 92, 26) + .8 * bell(f, 186, 40) + .5 * bell(f, 410, 90)))
    return pipe / pipe.std()

def hiss(N, c, w): x = shape(rng.standard_normal(N), lambda f: bell(f, c, w)); return x / x.std()

def crank(N, hz, strength):
    """Motor de arranque: gemido que se frena en cada compresión."""
    t = np.arange(N) / SR; p = np.cumsum(hz * (1 + .22 * np.sin(2 * np.pi * hz * t))) / SR; beat = .5 + .5 * np.sin(2 * np.pi * p)
    whine = np.cumsum(330 + 130 * beat) / SR; gear = np.sin(2 * np.pi * whine) + .6 * np.sin(4 * np.pi * whine + .4) + .35 * np.sin(6 * np.pi * whine)
    return strength * (gear * (.35 + .65 * beat) + .8 * hiss(N, 900, 500) * beat ** 3 + 1.3 * np.sin(2 * np.pi * 62 * t) * beat ** 4)

# ---- Generador: diésel de dos cilindros, lento y con picado ----
S = 6; N = S * SR; t = np.arange(N) / SR
x = motor(N, np.full(N, 25.) * (1 + .012 * np.sin(2 * np.pi * t * 2 / S)), np.ones(N), 2, .62)
whirr = sum(np.sin(2 * np.pi * round(f * S) / S * t) * a for f, a in ((100, .5), (200, .26), (300, .12), (612, .05)))
rattle = hiss(N, 2900, 700) * (.5 + .5 * np.sin(2 * np.pi * 25 * t)) ** 6
save("generador_marcha", np.tanh((x + .55 * whirr + .10 * hiss(N, 700, 420) + .12 * rattle) * .42), .88)

S = 6.2; N = int(S * SR); t = np.arange(N) / SR
turn = crank(N, 3.4, .55) * ss(.05, .15, t) * ss(3.0, 2.75, t)
rate = np.interp(t, [0, 2.0, 2.6, 3.4, 4.6, S], [7, 8, 11, 19, 25.5, 25]); load = np.interp(t, [0, 1.1, 1.15, 1.3, 1.9, 2.0, 2.5, 3.2, 4.2, S], [0, 0, .7, .0, 0, .8, .7, 1.25, 1.1, 1])
fire = motor(N, rate, load, 2, .62, .22, loop=False)
save("generador_arranque", np.tanh((turn + fire * 1.05 + .10 * hiss(N, 700, 420) * ss(2.4, 3.4, t)) * .46) * ss(S, S - .5, t), .92)

# Timbre de la barrera: campana de paso a nivel, dos golpes por segundo.
S = 2; N = S * SR; x = np.zeros(N); n = N; q = np.arange(n) / SR
for k in range(4):
    ring = sum(a * np.sin(2 * np.pi * f * q + f) * np.exp(-q / d) for f, a, d in ((1046, 1, .20), (2093 * 1.19, .55, .12), (2790, .4, .09), (4710, .22, .04), (523, .35, .26)))
    np.add.at(x, (int(k * .5 * SR) + np.arange(n)) % N, ring * (1 if k % 2 == 0 else .86))
save("barrera_timbre", np.tanh(x * .7), .8)
