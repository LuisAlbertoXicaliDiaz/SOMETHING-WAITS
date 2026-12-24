"""Sirena de comida del Bioterio y las criaturas comiendo (usuario, 2026-12-24). Generado con numpy, sin grabaciones.
Escribe: comedero_sirena.wav, comedero_comer.wav · Uso: python Tools/audio/make_feed_siren.py"""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Resources", "Audio")
rng = np.random.default_rng(1224)

def shape(x, curve): return np.fft.irfft(np.fft.rfft(x) * curve(np.fft.rfftfreq(len(x), 1 / SR)), len(x))
def bell(f, c, w): return np.exp(-((f - c) / w) ** 2)

def save(name, x, peak=.95):
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x * 32767).astype("<i2").tobytes())
    print(name, round(len(x) / SR, 2), "s · rms", round(float(np.sqrt((x ** 2).mean())), 3))

# Sirena mecánica vieja: el rotor coge velocidad, dos bocinas desafinadas, y vuelve a caer. Tres llamadas.
N = int(6.4 * SR); t = np.arange(N) / SR
rise = np.interp(t, [0, .75, 1.55, 1.95, 2.6, 3.4, 3.8, 4.35, 5.1, 6.4], [.18, 1, 1.02, .66, 1.05, 1.07, .70, 1.12, 1.13, .14])
rise *= 1 + .006 * np.sin(2 * np.pi * 6.3 * t)
siren = 0
for base, gain, off in ((392, 1.0, 0), (466, .8, 1.1), (98, .55, 2.0)):      # tercera menor sucia y el zumbido del motor
    ph = 2 * np.pi * np.cumsum(base * rise) / SR + off
    siren = siren + gain * np.tanh(3.2 * (np.sin(ph) + .35 * np.sin(2 * ph + .4) + .2 * np.sin(3 * ph)))
siren = siren * (1 + .22 * np.sin(2 * np.pi * np.cumsum(31 * rise) / SR))     # las palas cortando el aire
siren = shape(siren, lambda f: .12 + bell(f, 850, 420) + .9 * bell(f, 1900, 700) + .5 * bell(f, 3300, 900) + .5 * bell(f, 240, 160))
siren *= np.interp(t, [0, .25, .8, 5.2, 6.4], [0, .5, 1, 1, 0])
# Debajo, el pienso cayendo por la tolva de chapa.
grain = np.zeros(N)
for at in rng.uniform(.5, 5.9, 1500):
    n = int(SR * rng.uniform(.004, .014)); i = int(at * SR); n = min(n, N - i)
    f = rng.choice([1450, 2100, 2750, 3900, 5200]) * rng.uniform(.93, 1.07)
    grain[i:i + n] += rng.uniform(.2, 1) * np.sin(2 * np.pi * f * np.arange(n) / SR) * np.exp(-np.arange(n) / (n * .3))
x = siren / np.abs(siren).max() + .16 * grain / np.abs(grain).max()
echo = np.zeros(N)                                                            # nave grande de hormigón
for d, g in ((.061, .32), (.113, .24), (.187, .18), (.290, .12), (.43, .07)):
    k = int(d * SR); echo[k:] += g * x[:-k]
save("comedero_sirena", np.tanh(1.7 * (x + echo)))

# Comer: mordiscos húmedos, crujidos y gruñido de garganta. Bucle sin corte (todo se suma en redondo).
N = 6 * SR; loop = np.zeros(N)
def add(at, s):
    np.add.at(loop, (int(at * SR) + np.arange(len(s))) % N, s)
at = 0.05
while at < 5.85:
    n = int(SR * rng.uniform(.10, .19)); e = np.sin(np.pi * np.linspace(0, 1, n)) ** 1.6
    wet = shape(rng.standard_normal(n), lambda f: bell(f, rng.uniform(420, 800), 260) + .5 * bell(f, 1700, 500)) * e
    add(at, wet / np.abs(wet).max() * rng.uniform(.5, .9))
    for _ in range(rng.integers(3, 9)):                                       # crujido
        n = int(SR * rng.uniform(.002, .008)); s = rng.standard_normal(n) * np.exp(-np.arange(n) / (n * .25))
        add(at + rng.uniform(0, .13), s * rng.uniform(.10, .32))
    at += rng.uniform(.20, .46)
t = np.arange(N) / SR
growl = sum(np.sin(2 * np.pi * 54 * k * t + .9 * np.sin(2 * np.pi * t / 2 + k)) / k for k in range(1, 9)) * (1 + .7 * np.sin(2 * np.pi * 23 * t))
growl *= np.clip(np.sin(2 * np.pi * t / 3 - .6), 0, 1) ** 2
save("comedero_comer", np.tanh(1.4 * (loop + .16 * growl)), .85)
