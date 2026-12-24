"""Lanzadardos: disparo de aire comprimido, impacto en un cuerpo e impacto en algo duro. Generado aquí, sin grabaciones.
python Tools/audio/make_dart_sounds.py"""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Resources", "Audio")
rng = np.random.default_rng(909)

def silence(s): return np.zeros(int(s * SR))
def noise(n, lo, hi):
    s = np.fft.rfft(rng.normal(0, 1, n)); f = np.fft.rfftfreq(n, 1 / SR)
    x = np.fft.irfft(s / (1 + (lo / np.maximum(f, 1)) ** 6) / (1 + (f / hi) ** 6), n); return x / np.abs(x).max()
def ring(freqs, decays, gains, s):
    t = np.arange(int(s * SR)) / SR
    return sum(g * np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28)) * np.exp(-t / d) for f, d, g in zip(freqs, decays, gains)) * np.minimum(1, t / .0004)
def thump(f0, f1, fall, decay, s):
    t = np.arange(int(s * SR)) / SR
    return np.sin(2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-t / fall)) / SR) * np.exp(-t / decay) * np.minimum(1, t / .001)
def puff(lo, hi, rise, decay, s):
    n = int(s * SR); t = np.arange(n) / SR; return noise(n, lo, hi) * np.minimum(1, t / rise) * np.exp(-t / decay)
def put(x, at, y, g): i = int(at * SR); y = y[:len(x) - i]; x[i:i + len(y)] += y * g
def room(x, wet):
    """Cola corta de pasillo de hormigón."""
    n = int(.45 * SR); t = np.arange(n) / SR; ir = noise(n, 250, 3800) * np.exp(-t / .10); ir[: int(.011 * SR)] = 0
    y = np.fft.irfft(np.fft.rfft(x, len(x) + n) * np.fft.rfft(ir, len(x) + n), len(x) + n)[: len(x)]
    return x + y / np.abs(y).max() * np.abs(x).max() * wet
def save(name, x, drive):
    x = np.tanh(x / np.abs(x).max() * drive); x *= np.minimum(1, np.arange(len(x))[::-1] / (.04 * SR)); x = x / np.abs(x).max() * .96
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x * 32767).astype("<i2").tobytes())
    h = x[: int(.25 * SR)]; print(name, round(len(x) / SR, 2), "s  primer cuarto de segundo", round(20 * np.log10(np.sqrt((h ** 2).mean())), 1), "dB")

# Disparo: gatillo, válvula que salta, golpe de aire con cuerpo, el dardo saliendo por el cañón y el muelle que vuelve.
x = silence(.95)
put(x, 0, ring([2650, 4100, 6200], [.006, .004, .003], [1, .7, .5], .05), .30)
put(x, .016, ring([540, 1130, 2370, 3900], [.028, .02, .012, .007], [1, .8, .6, .4], .15), .55)
put(x, .018, thump(210, 62, .022, .075, .4), 1.15)
put(x, .018, puff(350, 3200, .0008, .042, .4), 1.10)
put(x, .022, puff(2600, 10500, .002, .028, .25), .55)
t = np.arange(int(.09 * SR)) / SR; put(x, .024, np.sin(2 * np.pi * np.cumsum(420 + 2300 * t / .09) / SR) * np.exp(-t / .03) * noise(len(t), 300, 6000), .5)
put(x, .06, puff(3200, 9000, .01, .11, .6), .16)
put(x, .135, ring([760, 1490, 2980], [.03, .02, .012], [1, .6, .4], .15), .22)
save("dardo_disparo", room(x, .22), 2.1)

# En un cuerpo: latigazo corto, pinchazo, golpe sordo y húmedo, y el émbolo que inyecta.
x = silence(.75)
put(x, 0, puff(1800, 8000, .008, .012, .06), .30)
put(x, .012, ring([1850, 3300, 5200], [.007, .005, .003], [1, .7, .4], .05), .55)
put(x, .013, thump(170, 74, .02, .055, .3), 1.25)
put(x, .014, puff(180, 1100, .001, .038, .25), 1.0)
for k in range(5): put(x, .035 + k * .013 + rng.uniform(0, .005), puff(500, 2600, .002, .007, .04), .26 * .8 ** k)
put(x, .10, puff(3000, 7500, .02, .085, .4), .15)
put(x, .098, ring([1240, 2510], [.012, .008], [1, .5], .06), .16)
save("dardo_impacto", room(x, .10), 1.9)

# En pared, suelo o metal: chasquido de la aguja, rebote y el dardo rodando.
x = silence(1.25)
def tick(g): return ring([2150 * g, 3420 * g, 5230 * g, 7900 * g], [.030, .022, .014, .008], [1, .8, .6, .35], .16)
put(x, 0, tick(1), 1.0); put(x, 0, puff(700, 5200, .0005, .016, .12), .8); put(x, .001, thump(320, 140, .01, .025, .12), .55)
at, gap, g = .20, .135, .42
while gap > .018: put(x, at, tick(rng.uniform(.82, 1.12)), g); put(x, at, puff(500, 2600, .001, .01, .06), g * .5); at += gap; gap *= .70; g *= .76
put(x, at, puff(1500, 5200, .03, .09, .4), .035)
save("dardo_pared", room(x, .20), 1.7)
