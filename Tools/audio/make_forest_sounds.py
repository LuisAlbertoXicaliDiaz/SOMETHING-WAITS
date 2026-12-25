"""Sonidos del mapa del bosque (usuario, 2026-12-24). Generados con numpy, sin grabaciones.
Escribe: bosque_viento.wav , bosque_hoguera.wav y bosque_lluvia.wav (bucles), bosque_hoguera_plano.wav, bosque_rama_1..3.wav y bosque_paso_1..6.wav · Uso: python Tools/audio/make_forest_sounds.py"""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Resources", "Audio")
rng = np.random.default_rng(707)

def shape(x, curve): return np.fft.irfft(np.fft.rfft(x) * curve(np.fft.rfftfreq(len(x), 1 / SR)), len(x))
def bell(f, c, w): return np.exp(-((f - c) / w) ** 2)

def save(name, x, peak=.9):
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x * 32767).astype("<i2").tobytes())
    print(name, round(len(x) / SR, 2), "s · rms", round(float(np.sqrt((x ** 2).mean())), 3))

# Viento: el ruido filtrado en frecuencia es periódico, así que el bucle no tiene corte.
SECONDS = 24; N = SECONDS * SR; t = np.arange(N) / SR
def swell(parts, floor):                                   # rachas que cierran el ciclo
    s = sum(a * np.sin(2 * np.pi * k * t / SECONDS + p) for k, a, p in parts)
    s = (s - s.min()) / (s.max() - s.min())
    return floor + (1 - floor) * s ** 1.6
gust = swell([(2, 1, .3), (3, .8, 2.1), (7, .35, 4)], .22)
high = swell([(2, 1, .0), (5, .7, 1.0), (11, .3, 5)], .06)
low = shape(rng.standard_normal(N), lambda f: bell(f, 150, 130) + .4 * bell(f, 420, 240))
needles = shape(rng.standard_normal(N), lambda f: bell(f, 2600, 1500) + .5 * bell(f, 5200, 1800))
moan = shape(rng.standard_normal(N), lambda f: bell(f, 312, 9) + .6 * bell(f, 467, 12))   # el viento en los cables de la antena
wind = low / low.std() * gust + .34 * needles / needles.std() * high + .22 * moan / moan.std() * high ** 2
for _ in range(9):                                         # algún grillo, lejos, que se calla
    at, f0 = rng.uniform(0, SECONDS), rng.uniform(3900, 4500)
    for k in range(rng.integers(3, 7)):
        n = int(.045 * SR); i = (int((at + k * .11) * SR) + np.arange(n)) % N
        np.add.at(wind, i, .10 * np.sin(2 * np.pi * f0 * np.arange(n) / SR) * np.hanning(n))
save("bosque_viento", np.tanh(wind * .5), .8)

# Ramas: chasquidos secos y su eco entre los troncos.
for i in range(1, 4):
    N = int(1.5 * SR); x = np.zeros(N)
    for at in np.cumsum(np.r_[.02, rng.exponential(.035, rng.integers(3, 8))]):
        n = int(rng.uniform(.012, .05) * SR); k = int(at * SR)
        if k + n >= N: break
        x[k:k + n] += rng.uniform(.4, 1) * shape(rng.standard_normal(n), lambda f: bell(f, rng.uniform(900, 1700), 700) + .4 * bell(f, 3200, 1200)) * np.exp(-np.arange(n) / (n * .2))
    echo = np.zeros(N)
    for d, g in ((.09, .30), (.17, .20), (.31, .14), (.52, .08)):
        k = int(d * SR); echo[k:] += g * shape(x, lambda f: 1 / (1 + (f / 1100) ** 2))[:-k]
    save(f"bosque_rama_{i}", x + echo, .85)

# Pasos sobre hojarasca: el golpe sordo de la tierra y, encima, muchas hojas pequeñas.
for i in range(1, 7):
    N = int(.42 * SR); t = np.arange(N) / SR
    x = .7 * np.sin(2 * np.pi * (70 - 25 * t) * t) * np.exp(-t / .035)
    for _ in range(70):
        at = min(rng.gamma(2.0, .045), .36); n = int(rng.uniform(.002, .012) * SR); k = int(at * SR); n = min(n, N - k)
        s = shape(rng.standard_normal(n), lambda f: (f > 1200) * bell(f, rng.uniform(2200, 5200), 1800)) if n > 8 else np.zeros(n)
        x[k:k + n] += rng.uniform(.1, .6) * s * np.exp(-np.arange(n) / (n * .35)) * np.exp(-at / .16)
    save(f"bosque_paso_{i}", x * np.minimum(1, (N - np.arange(N)) / (.03 * SR)), .75)

# Hoguera (usuario, 2026-12-24): soplo grave que respira, siseo de la savia y chasquidos sueltos o a puñados. Bucle de 14 s.
rng = np.random.default_rng(1107)
SECONDS = 14; N = SECONDS * SR; t = np.arange(N) / SR
breath = swell([(3, 1, .4), (5, .8, 1.9), (11, .5, 3)], .45)
roar = shape(rng.standard_normal(N), lambda f: bell(f, 95, 70) + .35 * bell(f, 260, 160))
hiss = shape(rng.standard_normal(N), lambda f: bell(f, 5200, 2400))
fire = .55 * roar / roar.std() * breath + .05 * hiss / hiss.std() * swell([(2, 1, 0), (7, .6, 2)], .1)
def snap(at, loud, f0):
    n = int(rng.uniform(.012, .05) * SR); k = np.arange(n) / SR
    s = rng.standard_normal(n) * np.exp(-k * rng.uniform(140, 420)) + .6 * np.sin(2 * np.pi * f0 * k) * np.exp(-k * 160)
    np.add.at(fire, (int(at * SR) + np.arange(n)) % N, loud * s)
for _ in range(150): snap(rng.uniform(0, SECONDS), rng.uniform(.25, 1.1), rng.uniform(900, 3200))
for _ in range(9):
    at = rng.uniform(0, SECONDS)
    for _ in range(rng.integers(5, 14)): snap(at + rng.exponential(.07), rng.uniform(.8, 2.6), rng.uniform(600, 2400))
for _ in range(6): snap(rng.uniform(0, SECONDS), rng.uniform(3.2, 4.6), rng.uniform(320, 700))
save("bosque_hoguera", np.tanh(fire * .32), .85)
# La misma, para el plano de la cinemática: entra y sale sola.
cut = np.tanh(fire * .32)[:int(4.6 * SR)].copy(); m = int(.7 * SR)
cut[:m] *= np.linspace(0, 1, m); cut[-m:] *= np.linspace(1, 0, m)
save("bosque_hoguera_plano", cut, .8)

# Lluvia (usuario, 2026-12-24): el manto lejano, las gotas en las agujas y goterones sueltos en la hojarasca. Bucle de 17 s.
rng = np.random.default_rng(1224); SECONDS = 17; N = SECONDS * SR; t = np.arange(N) / SR
sheet = shape(rng.standard_normal(N), lambda f: bell(f, 900, 900) + .55 * bell(f, 3600, 2600) + .25 * bell(f, 8200, 3200))
rumble = shape(rng.standard_normal(N), lambda f: bell(f, 210, 150))
rain = .55 * sheet / sheet.std() * swell([(1, 1, .4), (3, .6, 2.0), (5, .3, 1.1)], .72) + .20 * rumble / rumble.std()
drops = np.zeros(N)
for count, lo, hi, loud in ((5200, 2400, 7000, .35), (900, 700, 2300, .8)):
    for _ in range(count):
        n = int(rng.uniform(.002, .012) * SR); i = (rng.integers(N) + np.arange(n)) % N; f0 = rng.uniform(lo, hi)
        np.add.at(drops, i, loud * rng.random() ** 2.5 * np.sin(2 * np.pi * f0 * (1 + .25 * np.arange(n) / n) * np.arange(n) / SR + rng.uniform(0, 6)) * np.exp(-np.arange(n) / (n * .25)))
save("bosque_lluvia", np.tanh((rain + 2.2 * drops) * .45), .8)
