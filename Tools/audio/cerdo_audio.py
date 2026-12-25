"""Voz del Carnicero a partir de grabaciones reales de cerdos (Freesound, CC0; lista en Docs/AUDIO_SOURCES.md).

Uso: python cerdo_audio.py <carpeta con las grabaciones .ogg> <Assets/_Project/Resources/Audio> [texto]
Con [texto] solo escribe los que lo contienen. Necesita ffmpeg. Pasos y cadena salen de make_swine_sounds.py.
Se tocan lo justo: algo más lentas y graves (es enorme), sin ruido de fondo y con el eco del bosque. Tiene que seguir siendo un cerdo.
"""
import os, subprocess, sys, wave
import numpy as np

SRC, OUT = sys.argv[1], sys.argv[2]
ONLY = sys.argv[3] if len(sys.argv) > 3 else ''
SR = 48000
rng = np.random.default_rng(11)
_cache = {}


def load(name):
    if name not in _cache:
        raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{SRC}/{name}.ogg', '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
        _cache[name] = np.frombuffer(raw, '<f4').astype(float)
    return _cache[name]


def norm(x): return x / (np.abs(x).max() + 1e-9)


def fade(x, a=0.008, b=0.05):
    x = x.copy(); n, m = max(1, int(a * SR)), max(1, int(b * SR))
    x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m) ** 1.4
    return x


def eq(x, *points):
    f = np.fft.rfftfreq(len(x), 1 / SR); p = sorted(points)
    g = np.interp(np.log2(f + 1), [np.log2(a + 1) for a, _ in p], [b for _, b in p])
    return np.fft.irfft(np.fft.rfft(x) * 10 ** (g / 20), len(x))


def clean(x, noise, amount=1.6, floor=0.06):
    """Resta el ruido de fondo de la grabación, medido en sus momentos más callados."""
    n, h = 1024, 256
    w = np.hanning(n + 1)[:n]
    pad = np.concatenate([np.zeros(n), x, np.zeros(n)])
    k = np.arange(0, len(pad) - n, h)
    S = np.fft.rfft(np.stack([pad[i:i + n] for i in k]) * w, axis=1)
    kn = np.arange(0, len(noise) - n, h)
    N = np.abs(np.fft.rfft(np.stack([noise[i:i + n] for i in kn]) * w, axis=1))
    quiet = np.argsort(N.sum(1))[:max(4, len(N) // 8)]
    prof = N[quiet].mean(0) * amount
    A = np.abs(S)
    G = np.maximum(1 - prof / (A + 1e-9), floor)
    G[1:-1] = (G[:-2] + G[1:-1] * 2 + G[2:]) / 4
    out = np.zeros(len(pad)); den = np.full(len(pad), 1e-6)
    y = np.fft.irfft(S * G, n, axis=1) * w
    for i, a in enumerate(k):
        out[a:a + n] += y[i]; den[a:a + n] += w * w
    return (out / den)[n:n + len(x)]


def cut(name, at=0.0, seconds=None, rate=1.0, wash=1.6):
    """Un trozo de una grabación. rate < 1: más lento y más grave, como un animal mayor."""
    whole = load(name); a = int(at * SR); b = len(whole) if seconds is None else min(len(whole), a + int(seconds * SR))
    x = clean(whole[a:b], whole, wash) if wash else whole[a:b]
    x = eq(x, (40, -30), (75, -4), (110, 0), (20000, 0))
    n = int(len(x) / rate)
    return fade(norm(np.interp(np.arange(n) * rate, np.arange(len(x)), x)))


def mix(seconds, *layers):
    out = np.zeros(int(seconds * SR))
    for x, g, at in layers:
        a = int(at * SR); n = min(len(x), len(out) - a)
        if n > 0: out[a:a + n] += x[:n] * g
    return out


def under(x, g=0.35):
    """La misma voz una octava por debajo, a la vez: el pecho de un animal enorme."""
    n = len(x); low = np.interp(np.arange(n) * 0.5, np.arange(n), x)
    return x + g * eq(low, (60, 2), (400, 0), (1500, -10), (5000, -30))


def woods(x, amount, seconds=1.1, dark=2600):
    """Eco de bosque: rebotes sueltos en los troncos y una cola corta y oscura."""
    n = int(seconds * SR); ir = rng.normal(size=n) * np.exp(-7 * np.arange(n) / n) * 0.35
    for _ in range(26):
        t = rng.uniform(0.018, seconds * 0.7); ir[int(t * SR)] += rng.choice([-1, 1]) * rng.uniform(3, 9) * np.exp(-4.5 * t / seconds)
    ir = eq(ir, (90, -14), (250, 0), (dark, 0), (dark * 3, -26)); ir /= np.sqrt((ir ** 2).sum())
    m = len(x) + n; wet = np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(ir, m), m) * amount
    wet[:len(x)] += x * (1 - amount * 0.5)
    return wet


def loud(x, rms_db):
    x = norm(x); lo, hi = 0.05, 60.0
    for _ in range(30):
        g = (lo * hi) ** 0.5; y = np.tanh(x * g) * 0.97
        h = 4800; e = np.sqrt((y[:max(h, len(y) // h * h)].reshape(-1, h) ** 2).mean(1)) if len(y) >= h else np.array([np.sqrt((y ** 2).mean())])
        now = 20 * np.log10(np.sqrt((np.sort(e)[-max(1, len(e) // 2):] ** 2).mean()) + 1e-9)
        lo, hi = (g, hi) if now < rms_db else (lo, g)
    return y


def loop(x, cross=0.6):
    n = int(cross * SR); k = np.linspace(0, 1, n); y = x[n:].copy()
    y[-n:] = y[-n:] * np.sqrt(1 - k) + x[:n] * np.sqrt(k)
    return y


def save(name, x):
    if ONLY not in name: return
    with wave.open(f'{OUT}/{name}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())
    print(f'{name:22s} {len(x) / SR:5.2f} s  pico {np.abs(x).max():.2f}  rms {20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9):5.1f}')


# ---------- Gruñidos: sueltos y en series, como gruñe un cerdo ----------
GRUNTS = [
    [('233169', 0.0, 0.62, 0.80, 0)],
    [('233170', 0.0, 0.76, 0.76, 0)],
    [('233171', 0.24, 0.80, 0.78, 0)],
    [('352698', 0.03, 0.68, 0.84, 0), ('352698', 0.83, 0.38, 0.84, 0.95)],
    [('352698', 2.28, 0.95, 0.80, 0)],
    [('344972', 0.48, 2.45, 0.86, 0)],
    [('579553', 5.06, 0.45, 0.82, 0), ('579553', 7.25, 0.36, 0.80, 0.72)],
    [('579553', 12.03, 0.55, 0.78, 0)],
    [('233181', 1.27, 0.62, 0.82, 0), ('233181', 2.10, 0.50, 0.82, 0.95)],
    [('725919', 16.05, 1.08, 0.80, 0)],
]
for i, parts in enumerate(GRUNTS):
    cuts = [(cut(n, a, s, r), 1.0, at) for n, a, s, r, at in parts]
    save(f'cerdo_grunido_{i + 1}', fade(loud(woods(under(mix(max(len(x) / SR + at for x, _, at in cuts), *cuts), 0.28), 0.10, 0.7), -14), 0.004, 0.3))

SNORTS = [('233182', 0.10, 1.20, 0.82), ('233183', 0.26, 1.35, 0.82), ('233180', 0.05, 0.95, 0.80), ('233147', 0.33, 0.34, 0.74), ('233164', 0.12, 0.30, 0.72)]
for i, (n, a, s, r) in enumerate(SNORTS):
    save(f'cerdo_resoplido_{i + 1}', fade(loud(woods(under(cut(n, a, s, r), 0.28), 0.10, 0.7), -15), 0.004, 0.25))

# ---------- Chillidos ----------
SQUEALS = [('344972', 3.06, 1.36, 0.86), ('344972', 4.48, 1.18, 0.88), ('725919', 5.98, 2.25, 0.86), ('725919', 1.90, 2.45, 0.88), ('707788', 3.88, 1.42, 0.86), ('707788', 14.92, 1.80, 0.84)]
for i, (n, a, s, r) in enumerate(SQUEALS):
    save(f'cerdo_chillido_{i + 1}', fade(loud(woods(under(cut(n, a, s, r), 0.5), 0.22, 1.5), -12), 0.004, 0.6))

# ---------- Se pone de pie: un gruñido que se convierte en chillido y no se acaba ----------
rise = mix(5.6, (cut('352698', 2.28, 0.95, 0.66), 0.8, 0), (cut('344972', 3.06, 3.95, 0.84), 1.0, 0.75), (cut('233152', 0.05, 2.0, 0.62), 0.45, 0.95), (cut('725919', 5.98, 2.2, 0.62), 0.38, 1.7))
save('cerdo_aviso', fade(loud(woods(under(rise, 0.6), 0.28, 2.0), -10.5), 0.01, 1.2))

# ---------- Bucles ----------
def series(seconds, pieces, gap, gain=(0.6, 1.0)):
    out = np.zeros(int(seconds * SR)); at = 0.0; last = None
    while at < seconds:
        pick = [p for p in pieces if p is not last]; last = pick[rng.integers(len(pick))]
        x = last; a = int(at * SR); n = min(len(x), len(out) - a); out[a:a + n] += x[:n] * rng.uniform(*gain); at += len(x) / SR + rng.uniform(*gap)
    return out

breaths = [cut(n, a, s, 0.86, 1.2) for n, a, s in (('233118', 0.15, 0.50), ('233117', 0.12, 0.60), ('233114', 0.12, 0.55), ('233119', 0.02, 0.45), ('233186', 0.05, 0.42), ('233186', 1.12, 0.48), ('233186', 2.45, 0.50), ('233186', 3.55, 0.50))]
small = [cut(n, a, s, 0.84) for n, a, s in (('233179', 0.86, 0.14), ('233179', 1.70, 0.20), ('233179', 4.12, 0.20), ('233179', 6.30, 0.20), ('233179', 9.90, 0.24), ('233184', 0.0, 0.25), ('233184', 0.62, 0.25))]
big = [under(cut(n, a, s, 0.78), 0.5) for n, a, s in (('579553', 3.22, 0.36), ('579553', 14.55, 0.42), ('579553', 34.40, 0.30), ('233179', 13.0, 0.36), ('233179', 14.1, 0.34))]
save('cerdo_olfateo', loop(loud(mix(11, (series(11, breaths, (0.02, 0.22), (0.5, 0.9)), 1.0, 0), (series(11, small, (0.7, 1.7)), 0.55, 0.3)), -20)))
pant = [cut(n, a, s, 0.70, 1.2) for n, a, s in (('233118', 0.15, 0.50), ('233117', 0.12, 0.60), ('233186', 1.12, 0.48), ('233186', 2.45, 0.50))]
save('cerdo_resuello', loop(loud(under(mix(9, (series(9, pant, (0.0, 0.10), (0.7, 1.0)), 1.0, 0), (series(9, big, (0.5, 1.3)), 0.85, 0.35)), 0.4), -16)))
chew = mix(12, (cut('233168', 0, None, 0.86, 1.0), 1.0, 0), (cut('233110', 0, None, 0.86, 1.0), 1.0, 5.6), (cut('233168', 0, 3, 0.86, 1.0), 1.0, 9.2))
save('cerdo_hozar', loop(loud(mix(12, (chew, 0.9, 0), (series(12, big + small, (0.5, 1.5)), 0.8, 0.4)), -18)))

# ---------- A lo lejos, entre los árboles ----------
FAR = [('725919', 5.98, 2.25, 0.80), ('344972', 3.06, 3.90, 0.82), ('707788', 14.92, 1.80, 0.76), ('839526', 0.25, 1.40, 0.74), ('344972', 0.10, 2.85, 0.76)]
for i, (n, a, s, r) in enumerate(FAR):
    x = eq(under(cut(n, a, s, r), 0.4), (70, -12), (220, 0), (1500, 0), (3500, -12), (8000, -34))
    save(f'cerdo_lejos_{i + 1}', fade(loud(woods(x, 0.75, 3.4, 1300), -17), 0.05, 1.6))

# ---------- El golpe y la captura ----------
def boom(seconds, a, b, d):
    t = np.arange(int(seconds * SR)) / SR; return np.sin(2 * np.pi * (b * t + (a - b) * (1 - np.exp(-9 * t)) / 9)) * np.exp(-d * t)
def slap(seconds, d):
    t = np.arange(int(seconds * SR)) / SR; return norm(eq(rng.uniform(-1, 1, len(t)), (70, 0), (900, 2), (3500, -8), (9000, -22))) * np.exp(-d * t)
save('cerdo_golpe', fade(loud(mix(1.0, (boom(0.8, 120, 40, 7), 1.0, 0), (slap(0.6, 22), 0.9, 0), (cut('233163', 0.05, 0.25, 0.7), 0.8, 0.03)), -12), 0.001, 0.25))
scream = mix(3.0, (boom(1.2, 100, 33, 3), 0.7, 0), (cut('344972', 4.62, 1.05, 0.92), 1.0, 0), (cut('725919', 6.3, 1.9, 0.94), 1.0, 0.75), (cut('770339', 0, None, 0.80), 0.55, 0.05), (cut('233152', 0.1, 1.8, 0.66), 0.6, 0.0), (cut('344972', 4.62, 1.05, 0.74), 0.6, 1.1), (cut('352698', 0.03, 0.68, 0.6), 0.8, 0))
save('cerdo_captura_grito', fade(loud(eq(under(scream, 0.6), (60, 2), (150, 3), (450, -1), (1500, 3), (3200, 2), (7000, -4), (14000, -12)), -5) * 0.9, 0.0005, 0.5))
save('cerdo_captura_golpe', fade(loud(mix(0.45, (boom(0.42, 130, 40, 6), 1.0, 0), (slap(0.35, 18), 0.9, 0), (cut('233169', 0, 0.4, 0.8), 0.9, 0)), -5) * 0.9, 0.0005, 0.1))
