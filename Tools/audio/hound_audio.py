"""Voz de Dogdi (The Hound) a partir de grabaciones CC0 de perros, lobos, un tigre y un león (lista en Docs/AUDIO_SOURCES.md).

Uso: python -I hound_audio.py <carpeta con los .ogg> <Assets/_Project/Resources/Audio> [texto]
Con [texto] solo escribe los que lo contienen. Necesita ffmpeg.
Receta: el perro manda y se entiende; debajo, la misma voz una octava más grave y un felino que le da pecho; se rasga, retumba y suena en un sótano.
"""
import subprocess, sys, wave
import numpy as np

SRC, OUT = sys.argv[1], sys.argv[2]
ONLY = sys.argv[3] if len(sys.argv) > 3 else ''
SR = 48000
rng = np.random.default_rng(12)
_cache = {}


def load(name):
    if name not in _cache:
        raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{SRC}/{name}.ogg', '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
        _cache[name] = np.frombuffer(raw, '<f4').astype(float)
    return _cache[name]


def norm(x): return x / (np.abs(x).max() + 1e-9)


def fade(x, a=0.006, b=0.05):
    x = x.copy(); n, m = max(1, int(a * SR)), max(1, int(b * SR))
    x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m) ** 1.4
    return x


def eq(x, *points):
    n = len(x) + 2 * SR // 5  # con sitio a los lados: sin él, el principio reaparece como eco al final
    f = np.fft.rfftfreq(n, 1 / SR); p = sorted(points)
    g = np.interp(np.log2(f + 1), [np.log2(a + 1) for a, _ in p], [b for _, b in p])
    return np.fft.irfft(np.fft.rfft(x, n) * 10 ** (g / 20), n)[:len(x)]


def clean(x, noise, amount, floor=0.05):
    """Resta el ruido de fondo de la grabación, medido en sus momentos más callados."""
    n, h = 1024, 256
    w = np.hanning(n + 1)[:n]
    pad = np.concatenate([np.zeros(n), x, np.zeros(n)])
    k = np.arange(0, len(pad) - n, h)
    S = np.fft.rfft(np.stack([pad[i:i + n] for i in k]) * w, axis=1)
    N = np.abs(np.fft.rfft(np.stack([noise[i:i + n] for i in np.arange(0, len(noise) - n, h * 2)]) * w, axis=1))
    prof = N[np.argsort(N.sum(1))[:max(4, len(N) // 10)]].mean(0) * amount
    G = np.maximum(1 - prof / (np.abs(S) + 1e-9), floor)
    G[1:-1] = (G[:-2] + G[1:-1] * 2 + G[2:]) / 4
    out = np.zeros(len(pad)); den = np.full(len(pad), 1e-6)
    y = np.fft.irfft(S * G, n, axis=1) * w
    for i, a in enumerate(k): out[a:a + n] += y[i]; den[a:a + n] += w * w
    return (out / den)[n:n + len(x)]


def speed(x, rate):
    """rate < 1: más lento y más grave. Puede ser una curva (principio, final): la voz se cae o se levanta."""
    if np.isscalar(rate): rate = (rate, rate)
    n = int(len(x) / (sum(rate) / 2)); at = np.cumsum(np.linspace(rate[0], rate[1], n))
    return np.interp(at[at < len(x)], np.arange(len(x)), x)


def cut(name, at=0.0, seconds=None, rate=1.0, wash=1.4):
    whole = load(name); a = int(at * SR); b = len(whole) if seconds is None else min(len(whole), a + int(seconds * SR))
    x = clean(whole[a:b], whole, wash) if wash else whole[a:b]
    return fade(norm(speed(eq(x, (35, -30), (65, -6), (100, 0), (20000, 0)), rate)))


def mix(seconds, *layers):
    out = np.zeros(int(seconds * SR))
    for x, g, at in layers:
        a = int(at * SR); n = min(len(x), len(out) - a)
        if n > 0: out[a:a + n] += x[:n] * g
    return out


def under(x, g=0.5):
    """La misma voz una octava por debajo, a la vez."""
    n = len(x); low = np.interp(np.arange(n) * 0.5, np.arange(n), x)
    return x + g * eq(low, (50, 3), (350, 0), (1400, -10), (5000, -30))


def tear(x, amount=0.5, drive=5.0, hz=43.0):
    """Garganta rota: la voz tiembla a golpes irregulares y se satura solo por arriba, para que el pecho siga limpio."""
    t = np.arange(len(x)) / SR; wob = np.cumsum(hz * (1 + 0.22 * np.interp(t, np.arange(0, t[-1] + 0.2, 0.06), rng.normal(size=len(np.arange(0, t[-1] + 0.2, 0.06)))))) / SR
    gate = 0.45 + 0.55 * np.abs(np.sin(np.pi * wob)) ** 0.7
    dirty = np.tanh(eq(x, (150, -20), (400, 0), (6000, 0)) * drive) * gate
    return x * (1 - 0.35 * amount) + eq(dirty, (200, -14), (700, 0), (3500, 1), (9000, -12)) * 0.5 * amount


def cellar(x, amount, seconds=1.3, dark=3200):
    """Pasillo de hormigón: rebotes cercanos y una cola metálica."""
    n = int(seconds * SR); ir = rng.normal(size=n) * np.exp(-6.5 * np.arange(n) / n) * 0.5
    for _ in range(18):
        t = rng.uniform(0.006, 0.09); ir[int(t * SR)] += rng.choice([-1, 1]) * rng.uniform(4, 10) * np.exp(-14 * t)
    ir = eq(ir, (80, -14), (200, 0), (dark, 0), (dark * 3, -24)); ir /= np.sqrt((ir ** 2).sum())
    m = len(x) + n; wet = np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(ir, m), m) * amount
    wet[:len(x)] += x * (1 - amount * 0.5)
    return wet


def swell(x, seconds=0.5, amount=0.6):
    """El eco llega antes que la voz (eco al revés): se te encoge el estómago sin saber por qué."""
    head = x[:int(0.6 * SR)][::-1]; tail = cellar(head, 1.0, seconds + 0.3)[len(head) - int(0.15 * SR):][:int(seconds * SR)][::-1]
    tail = norm(tail) * np.linspace(0, 1, len(tail)) ** 2.2 * amount * np.abs(x).max()
    return np.concatenate([tail, x])


def loud(x, rms_db):
    x = norm(x); lo, hi = 0.05, 60.0
    for _ in range(30):
        g = (lo * hi) ** 0.5; y = np.tanh(x * g) * 0.97; h = 2400
        e = np.sqrt((y[:max(h, len(y) // h * h)].reshape(-1, h) ** 2).mean(1)) if len(y) >= h else np.array([np.sqrt((y ** 2).mean())])
        now = 20 * np.log10(np.sqrt((np.sort(e)[-max(1, len(e) // 2):] ** 2).mean()) + 1e-9)
        lo, hi = (g, hi) if now < rms_db else (lo, g)
    return y


def loop(x, cross=0.5):
    n = int(cross * SR); k = np.linspace(0, 1, n); y = x[n:].copy()
    y[-n:] = y[-n:] * np.sqrt(1 - k) + x[:n] * np.sqrt(k)
    return y


def boom(seconds, a, b, d):
    t = np.arange(int(seconds * SR)) / SR; return np.sin(2 * np.pi * (b * t + (a - b) * (1 - np.exp(-9 * t)) / 9)) * np.exp(-d * t)


def slap(seconds, d):
    t = np.arange(int(seconds * SR)) / SR; return norm(eq(rng.uniform(-1, 1, len(t)), (70, 0), (900, 2), (3500, -6), (9000, -20))) * np.exp(-d * t)


def snap():
    """Dientes que se cierran."""
    t = np.arange(int(0.09 * SR)) / SR
    return norm(sum(np.sin(2 * np.pi * f * t + p) * np.exp(-d * t) for f, p, d in ((1850, 0, 90), (2930, 1, 120), (4470, 2, 160), (760, 0, 70))) + rng.normal(size=len(t)) * np.exp(-260 * t))


def save(name, x):
    if ONLY not in name: return
    with wave.open(f'{OUT}/{name}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())
    print(f'{name:24s} {len(x) / SR:5.2f} s  pico {np.abs(x).max():.2f}  rms {20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9):5.1f}')


CLEAR = ((45, 0), (110, 3), (260, 1), (500, -2), (1200, 1), (2600, 3), (5000, 0), (9000, -6), (16000, -16))
LION = [(11.52, 1.46), (13.92, 1.50), (18.16, 1.32), (20.0, 1.38), (21.88, 1.30), (23.58, 1.06)]


def lion(i, rate=0.9): return cut('leon', *LION[i % len(LION)], rate)


def bark(at, seconds, name='grande', rate=0.74, i=0):
    """Un ladrido de perro enorme: ladrido + octava + arranque de león + golpe en el pecho."""
    d = cut(name, at, seconds, (rate * 1.10, rate * 0.86)); n = len(d) / SR
    return mix(n + 0.25, (tear(under(d, 0.75), 0.7, 6), 1.0, 0), (fade(lion(i, 1.0)[:int((n + 0.15) * SR)], 0.004, 0.2), 0.55, 0), (boom(0.25, 150, 52, 13), 0.55, 0))


# ---------- El ladrido del ataque: dos ladridos (a 0,18 y 0,37 s del gesto) y el rugido con el que salta (0,70 s) ----------
PAIRS = [((13.84, 0.17), (10.84, 0.19)), ((18.38, 0.18), (24.70, 0.20)), ((20.52, 0.19), (3.62, 0.21)), ((6.16, 0.22), (13.84, 0.17))]
ROARS = [('atacando', 12.98, 1.5), ('atacando', 31.94, 1.6), ('atacando', 24.64, 1.5), ('furioso', 5.60, 1.25)]
for i, (a, b) in enumerate(PAIRS):
    n, at, s = ROARS[i]
    roar = tear(under(cut(n, at, s, (0.80, 0.70)), 0.7), 0.9, 7)
    x = mix(3.1, (bark(*a, i=i), 1.0, 0.17), (bark(*b, i=i + 1), 1.0, 0.36), (roar, 0.95, 0.66), (lion(i + 2, 0.92), 0.85, 0.66), (boom(0.6, 110, 38, 5), 0.6, 0.68))
    save(f'perro_ataque_{i + 1}', fade(loud(cellar(eq(x, *CLEAR), 0.24), -9), 0.004, 0.7))

# ---------- Ladridos sueltos, al perseguir ----------
for i, (n, at, s) in enumerate([('grande', 13.84, 0.17), ('grande', 10.84, 0.19), ('grande', 20.52, 0.19), ('grande', 1.20, 0.24), ('furioso', 10.24, 0.36), ('grande', 24.70, 0.22)]):
    save(f'perro_ladrido_{i + 1}', fade(loud(cellar(eq(bark(at, s, n, 0.72, i), *CLEAR), 0.24), -10), 0.002, 0.5))

# ---------- Gruñidos de aviso: graves, largos, sin prisa ----------
LOW = [((4.42, 0.70), (5.38, 0.45), (6.82, 0.5)), ((19.38, 1.12), (20.66, 0.55)), ((18.32, 0.7), (24.0, 0.5), (32.4, 0.5)), ((24.62, 1.05), (35.36, 0.58)), ((9.68, 0.52), (10.34, 0.52), (23.98, 0.48))]
for i, parts in enumerate(LOW):
    layers = []; at = 0.0
    for a, s in parts:
        g = cut('grunidos', a, s, 0.66); layers += [(g, 1.0, at)]; at += len(g) / SR - 0.06
    body = mix(at + 0.3, *layers)
    bed = mix(at + 0.3, *[(cut('grave', 0.05, 0.66, 0.60 + 0.03 * (k % 3)), 0.7, k * 0.85) for k in range(int(at / 0.85) + 1)])
    x = tear(under(body, 0.9), 0.45, 4, 31) + bed + mix(at + 0.3, (lion(i, 0.72), 0.5, 0.1))
    save(f'perro_grunido_{i + 1}', fade(loud(cellar(eq(x, (45, 2), (100, 5), (300, 2), (900, 2), (2400, 4), (6000, 0), (14000, -14)), 0.16, 0.9), -12), 0.12, 0.6))

# ---------- Rugidos de persecución: gruñe y tira dentelladas ----------
for i, (n, at, s, r) in enumerate([('atacando', 6.44, 1.05, 0.76), ('atacando', 18.10, 1.7, 0.74), ('atacando', 36.75, 1.2, 0.74), ('furioso', 2.30, 1.15, 0.72), ('atacando', 49.6, 1.6, 0.76), ('furioso', 0.04, 1.2, 0.72)]):
    v = cut(n, at, s, r)
    x = mix(len(v) / SR + 0.3, (tear(under(v, 0.8), 0.9, 7), 1.0, 0), (lion(i, 0.86), 0.7, 0.02))
    save(f'perro_rugido_{i + 1}', fade(loud(cellar(eq(x, *CLEAR), 0.22), -10.5), 0.01, 0.5))

# ---------- Aullidos: un lobo que se queda sin aire, con otro medio tono por debajo que no encaja ----------
HOWLS = [(1.80, 7.4, 0.80, 9.2, 1.46), (29.28, 6.6, 0.76, 18.8, 1.42), (40.54, 6.8, 0.78, 12.6, 2.06), (11.44, 6.6, 0.74, 3.46, 1.34)]
for i, (at, s, r, h, hs) in enumerate(HOWLS):
    w = cut('lobo', at, s, (r, r * 0.86)); n = len(w) / SR
    off = cut('lobo', at, s, (r * 0.945, r * 0.80))
    grow = np.linspace(0, 1, len(w)) ** 1.5
    dog = cut('husky', h, hs, (0.62, 0.50))
    x = mix(n + 0.6, (w, 1.0, 0), (off * 0.8, 0.55, 0.05), (tear(w, 1.0, 9, 37) * grow, 0.75, 0), (dog, 0.55, 0.25), (dog, 0.45, n * 0.52), (eq(lion(i, 0.55), (400, 0), (1500, -20)), 0.5, n * 0.42))
    x = under(x, 0.8)
    x = eq(x, (45, -4), (120, 3), (300, 2), (700, 0), (1500, 3), (3000, 2), (7000, -8), (14000, -20))
    # De cerca dura lo que el gesto: la subida, y la caída rota del final.
    a, b, c = int(1.7 * SR), len(x) - int(3.9 * SR), int(0.25 * SR); k = np.linspace(0, 1, c)
    close = np.concatenate([x[:a], x[a:a + c] * np.cos(k * np.pi / 2) + x[b:b + c] * np.sin(k * np.pi / 2), x[b + c:-int(0.7 * SR)]])
    save(f'perro_aullido_{i + 1}', fade(loud(cellar(fade(close, 0.05, 0.6), 0.45, 2.6, 2600), -9.5), 0.02, 1.8))
    # A lo lejos, cuando él ya va cayendo, le contestan otros. En el edificio no queda ningún perro más.
    pack = cut('manada', (7.6, 10.4, 2.6, 14.4)[i], 5.5, (0.78, 0.66), 2.0)
    far = mix(len(x) / SR + 2.0, (norm(x), 1.0, 0), (pack, 0.42, len(x) / SR * 0.45))
    far = eq(far, (90, -14), (240, 0), (900, 0), (1900, -9), (4000, -28), (9000, -44))
    save(f'perro_lejos_{i + 1}', fade(loud(cellar(far, 0.85, 3.8, 1200), -17), 0.3, 2.4))

# ---------- Desiste con la luz: un quejido de dolor que se le vuelve gruñido ----------
for i, (at, s) in enumerate([(5.78, 0.64), (7.58, 1.0), (10.20, 0.24)]):
    y = cut('ataque', at, s, (0.80, 0.62)); g = cut('grunidos', (19.38, 24.62, 4.42)[i], 0.9, 0.66)
    x = mix(len(y) / SR + len(g) / SR + 0.1, (tear(under(y, 0.6), 0.8, 6), 1.0, 0), (under(g, 0.9), 0.8, len(y) / SR * 0.8), (lion(i, 0.8), 0.35, len(y) / SR * 0.7))
    save(f'perro_quejido_{i + 1}', fade(loud(cellar(eq(x, *CLEAR), 0.26), -11), 0.003, 0.5))

# ---------- Jadeo de carrera (bucle), uñas y pasos ----------
wet = [eq(cut('grunidos', a, s, 0.8), (200, -8), (900, 0), (3000, 4), (9000, 0)) for a, s in ((1.84, 0.2), (6.12, 0.26), (9.16, 0.3), (13.6, 0.3))]
air = [eq(rng.normal(size=int(n * SR)), (200, -30), (500, -4), (c, 6), (c * 2, -4), (9000, -14)) * np.sin(np.linspace(0, np.pi, int(n * SR))) ** 1.3 for n, c in ((0.15, 900), (0.13, 1500), (0.16, 1000), (0.14, 1350))]
pant = np.zeros(int(8.5 * SR)); at = 0.0; k = 0
while at < 8.2:
    a = norm(air[k % 4]) * rng.uniform(0.7, 1.0); i = int(at * SR); m = min(len(a), len(pant) - i); pant[i:i + m] += a[:m]
    if k % 2 == 0: g = wet[rng.integers(4)]; m = min(len(g), len(pant) - i); pant[i:i + m] += g[:m] * 0.9
    at += 0.165; k += 1
real = eq(clean(load('jadeo')[:int(8.5 * SR)], load('jadeo'), 2.0), (400, -40), (900, 0), (6000, 2))
save('perro_jadeo', loop(loud(under(pant + norm(real)[:len(pant)] * 0.5, 0.5), -17)))
for i, (at, s) in enumerate([(2.96, 1.3), (7.36, 0.74), (11.74, 1.16), (16.80, 0.7), (17.60, 1.28)]):
    x = eq(cut('unas', at, s, 0.86), (60, 0), (150, 2), (800, 0), (3000, 3), (9000, -4))
    save(f'perro_unas_{i + 1}', fade(loud(cellar(x, 0.30, 0.9), -17), 0.004, 0.4))
for i, at in enumerate((2.22, 2.74, 5.56, 6.74, 20.78)):
    c = cut('unas', at - 0.01, 0.10, 0.84); x = mix(0.24, (c, 1.0, 0), (np.roll(c, int(0.018 * SR)), 0.45, 0), (boom(0.14, 95, 60, 26), 0.9, 0), (slap(0.1, 60), 0.35, 0))
    save(f'perro_paso_{i + 1}', fade(loud(cellar(x, 0.18, 0.5), -18), 0.001, 0.15))

# ---------- Mordisco: el rugido va creciendo y a 0,42 s cierran los dientes ----------
for i, (n, at) in enumerate([('atacando', 12.98), ('atacando', 55.86), ('furioso', 6.1)]):
    x = mix(1.5, (tear(under(cut(n, at, 0.95, 0.80), 0.7), 0.9, 7), 0.85, 0), (lion(i, 1.0), 0.6, 0.1), (snap(), 0.9, 0.42), (slap(0.3, 24), 0.7, 0.425), (boom(0.4, 130, 45, 9), 0.8, 0.42))
    x = loud(cellar(eq(x, *CLEAR), 0.2), -9.5)
    save(f'perro_mordisco_{i + 1}', fade(x, 0.02, 0.4))
    save(f'perro_dentellada_{i + 1}', fade(x[int(0.37 * SR):], 0.004, 0.4))  # en pleno salto ya llega con la boca abierta

# ---------- Captura ----------
save('perro_captura_golpe', fade(loud(mix(0.46, (boom(0.44, 130, 38, 6), 1.0, 0), (slap(0.35, 18), 0.9, 0), (snap(), 0.8, 0), (bark(13.84, 0.17, i=1), 0.9, 0.01)), -5) * 0.9, 0.0005, 0.1))
high = cut('ataque', 7.58, 1.0, (0.98, 0.78)); husk = cut('husky', 18.80, 1.42, (0.96, 0.74)); tig = cut('tigre', 1.0, 1.2, (0.95, 0.75))
fury = cut('furioso', 5.60, 1.3, 0.84); fury2 = cut('atacando', 13.4, 2.2, 0.82)
scream = mix(3.2, (tear(husk, 1.0, 9, 61), 1.0, 0), (high, 0.85, 0.0), (tear(tig, 0.8, 7), 1.0, 0), (tear(fury, 0.9, 8), 0.9, 0.0), (fury2, 0.8, 0.45), (lion(2, 0.9), 0.9, 0.02), (lion(3, 0.8), 0.8, 1.1), (cut('husky', 9.22, 1.4, (0.90, 0.60)), 0.8, 1.0),
             *[(boom(0.7, 120, 36, 5), 0.8, h) for h in (0, 0.50, 0.98, 1.46)], *[(snap(), 0.7, h + 0.02) for h in (0.50, 0.98, 1.46)])
save('perro_captura_grito', fade(loud(eq(under(scream, 0.8), (45, 2), (150, 3), (450, -1), (1500, 3), (3200, 3), (7000, -3), (14000, -12)), -3.9) * 0.93, 0.0005, 0.6))
