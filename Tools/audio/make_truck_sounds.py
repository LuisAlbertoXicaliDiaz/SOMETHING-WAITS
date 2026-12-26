"""La camioneta del final del bosque, con carros de verdad (usuario, 2026-12-26: «los sonidos me gustaría que sonaran más a carros de verdad»; «sí, descárgalas»).
Grabaciones de BigSoundBank (Joseph Sardin), CC0: 0872 «Car: Difficult Start» (arranque, acelerones y ralentí) y 1286 «Car on a Road» (rodadura).
El motor se monta con granos de la 0872: para cada instante se busca un trozo que gire parecido, se ajusta a las revoluciones que pide la película y se casa con el anterior.
Todo va un 18 % más grave que el coche grabado: es una camioneta. El derrape y el golpe en la chapa siguen siendo síntesis.
Escribe camioneta_huida.wav (de 6,95 s a 22 s de ForestEscapeFilm), camioneta_marcha.wav y camioneta_ralenti.wav (bucles), camioneta_intento.wav,
camioneta_derrape.wav y camioneta_golpe.wav · Uso: python -I Tools/audio/make_truck_sounds.py <carpeta con 0872/0872.wav y 1286/1286.wav> [carpeta de salida]"""
import os, sys, wave
import numpy as np

SR = 44100
SRC = sys.argv[1]
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Resources", "Audio")
rng = np.random.default_rng(1986)
BIG = .82                                                  # tamaño del motor frente al grabado

def ss(a, b, x): t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def bell(f, c, w): return np.exp(-((f - c) / w) ** 2)
def low(f, c, n=2): return 1 / np.sqrt(1 + (f / c) ** (2 * n))
def high(f, c, n=1): return 1 - low(f, c, n) if n == 1 else (f / c) ** n / np.sqrt(1 + (f / c) ** (2 * n))
def band(f, a, b, n=2): return high(f, a, n) * low(f, b, n)
def filt(x, H): return np.fft.irfft(np.fft.rfft(x) * H(np.fft.rfftfreq(len(x), 1 / SR)), len(x))
def noise(N, H): x = filt(rng.standard_normal(N), H); return x / x.std()
def res(f, c, q): return 1 / np.sqrt((1 - (f / c) ** 2) ** 2 + (f / (c * q)) ** 2) * (f / c)
def wander(N, hz): return np.interp(np.arange(N), np.linspace(0, N, max(3, int(N / SR * hz) + 2)), rng.standard_normal(max(3, int(N / SR * hz) + 2)))

def save(name, x, peak):
    x = x - x.mean(); x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x * 32767).astype("<i2").tobytes())
    print(name, round(len(x) / SR, 2), "s · rms", round(float(np.sqrt((x ** 2).mean())), 3))

def load(name):
    with wave.open(os.path.join(SRC, name, name + ".wav")) as f:
        n, sr, ch, w = f.getnframes(), f.getframerate(), f.getnchannels(), f.getsampwidth(); b = np.frombuffer(f.readframes(n), np.uint8).reshape(-1, w)
    x = sum(b[:, k].astype(np.int64) << (8 * k) for k in range(w)); x = np.where(x >= 1 << (8 * w - 1), x - (1 << (8 * w)), x) / (1 << (8 * w - 1)); x = x.reshape(-1, ch)[:, 0]
    return np.interp(np.arange(0, len(x) - 1, sr / SR), np.arange(len(x)), filt_at(x, sr, 20000))

def filt_at(x, sr, c): return np.fft.irfft(np.fft.rfft(x) * low(np.fft.rfftfreq(len(x), 1 / sr), c, 8), len(x))

CAR, ROAD = load("0872"), load("1286")
# Encendidos por segundo de la 0872 (medidos en el espectro; se afinan solos abajo).
MARKS = [(9.9, 122), (10.5, 114), (11.4, 107), (12.5, 102), (13.5, 95), (14.5, 94), (17.4, 96), (18.4, 94), (19, 88), (19.6, 83), (20.1, 75), (20.7, 73), (21.8, 73.5), (22.5, 75), (23.2, 80), (24, 82.7), (25, 84), (26.4, 84),
         (26.8, 76), (27.2, 73), (28, 70), (28.7, 66), (29.3, 40), (31, 38), (34, 40), (44.4, 40)]
FT = np.arange(10.0, 44.2, .05)

def firing(at):
    n = int(.12 * SR); i = int(at * SR); F = np.abs(np.fft.rfft(CAR[i - n:i + n] * np.hanning(2 * n), 1 << 17)); f = np.fft.rfftfreq(1 << 17, 1 / SR); guess = np.interp(at, *zip(*MARKS))
    c = guess * np.linspace(.95, 1.05, 81); return c[np.argmax(sum(np.log(1e-3 + np.interp(k * c, f, F)) for k in (1, 2, 3, 4, 6)))]

FF = np.array([firing(a) for a in FT]); FF = np.convolve(np.pad(FF, 3, "edge"), np.ones(7) / 7, "valid")
STEADY = np.convolve(np.pad(np.abs(np.gradient(FF)), 2, "edge"), np.ones(5) / 5, "valid")
LEVEL = np.array([CAR[int((a - .1) * SR):int((a + .1) * SR)].std() for a in FT])

def engine(target):
    """target: encendidos por segundo, uno por muestra. Granos de unas nueve explosiones, medio solapados y puestos en fase."""
    N = len(target); out, norm = np.zeros(N + SR), np.zeros(N + SR) + 1e-6; i, last = 0, -9.
    while i < N:
        want = target[min(i, N - 1)]; G = int(9 / want * SR) // 2 * 2; rate_of = want / (FF * BIG)                     # 1 = tal cual, ya más grave
        cost = 5 * np.abs(np.log(rate_of)) + 2.5 * STEADY + .30 * np.exp(-((FT - last - .1) / .5) ** 2) * (FT != last) + .10 * rng.random(len(FT)); at = FT[np.argmin(cost)]; last = at
        r = want / np.interp(at, FT, FF); need = np.arange(G) * r; period = SR / np.interp(at, FT, FF); base = at * SR - need[-1] / 2; best = 0.
        if i > 0:                                                                                                       # busca, dentro de dos explosiones, dónde encaja con lo que ya suena
            H = G // 2; ref = out[i:i + H] / norm[i:i + H] * (norm[i:i + H] > .02); ref = ref[::4]; score = -9
            for shift in np.arange(0, 2 * period, 12):
                y = CAR[(base + shift + need[:H:4]).astype(int)]; c = (y * ref).sum() / (np.sqrt((y * y).sum() * (ref * ref).sum()) + 1e-9)
                if c > score: score, best = c, shift
        p = base + best + need; k = p.astype(int); q = p - k; grain = (CAR[k] * (1 - q) + CAR[k + 1] * q) / np.interp(at, FT, LEVEL); w = np.hanning(G); out[i:i + G] += grain * w; norm[i:i + G] += w; i += G // 2
    return (out / norm)[:N]

def piece(at, seconds, rate=1.):
    """Un trozo de la 0872 tal cual, a otra velocidad."""
    p = at * SR + np.arange(int(seconds * SR)) * rate; k = p.astype(int); return CAR[k] * (1 - (p - k)) + CAR[k + 1] * (p - k)

def gassed(x, gas):
    """Pisando se abre y ruge; sin gas se queda en el cuerpo."""
    fat = filt(x, lambda f: (1 + 2.2 * band(f, 55, 260, 1)) * (.45 + .55 * low(f, 1500, 1))); open_ = np.tanh(1.1 * (fat + .35 * filt(fat, lambda f: band(f, 500, 2600, 1)))); shut = filt(fat, lambda f: low(f, 650, 1)); return open_ * gas + .55 * shut * (1 - gas)

def tyres(N, at=38.):
    x = ROAD[int(at * SR):int(at * SR) + N]; x = filt(x, lambda f: high(f, 70, 2) * (1 + .8 * high(f, 900, 1))); return x / x.std()

def loop(x, S):
    """x dura S más un poco: ese poco se funde con el principio."""
    N = S * SR; k = len(x) - N; fade = np.linspace(0, 1, k); y = x[:N].copy(); y[:k] = y[:k] * np.sqrt(fade) + x[N:] * np.sqrt(1 - fade); return y

def clack(N, at, size=1.):
    """El contacto del solenoide."""
    q = np.arange(N) / SR - at; on = q > 0; return size * on * (np.sin(2 * np.pi * 1450 * q) * np.exp(-np.abs(q) / .006) + .8 * np.sin(2 * np.pi * 3100 * q) * np.exp(-np.abs(q) / .003) + .9 * np.sin(2 * np.pi * 210 * q) * np.exp(-np.abs(q) / .016))

def rattles(N, spots, loop):
    """Baches: ballestas, chapa y trastos de la batea."""
    x = np.zeros(N)
    for at, g in spots:
        n = int(.35 * SR); q = np.arange(n) / SR; s = 1.6 * np.sin(2 * np.pi * rng.uniform(52, 70) * q) * np.exp(-q / .055)
        for k in range(rng.integers(2, 5)):
            d = q - rng.uniform(.0, .11); s += (d > 0) * rng.uniform(.10, .34) * sum(np.sin(2 * np.pi * h * d + h) * np.exp(-np.clip(d, 0, 1) / e) for h, e in ((rng.uniform(380, 520), .020), (rng.uniform(900, 1300), .012), (rng.uniform(2100, 2900), .007)))
        j = int(at * SR) + np.arange(n); ok = np.ones(n, bool) if loop else j < N; np.add.at(x, j[ok] % N, g * s[ok])
    return x

def squash(x, k): return np.tanh(x * k) / np.tanh(k * 2)

# ---- Intento que no cuaja: el arranque de verdad, hasta que sueltan la llave ----
x = piece(3.22 - 2.5 * .93, 2.6, .93); t = np.arange(len(x)) / SR
save("camioneta_intento", x * ss(0, .015, t) * ss(2.6, 2.5, t), .88)

# ---- La huida: de 6,95 s a 22 s de la película, de un tirón ----
T0, T1 = 6.95, 22.0; N = int((T1 - T0) * SR); t = np.arange(N) / SR + T0
key = [(6.95, 100), (9.0, 100), (9.2, 97), (9.42, 82), (9.7, 84), (11.20, 110), (11.27, 109), (11.55, 75), (11.62, 74), (14.05, 107), (14.12, 106), (14.42, 77), (14.5, 77), (15.33, 86), (15.45, 80), (15.9, 86), (16.83, 95), (16.95, 87), (17.4, 91),
       (18.2, 99), (18.28, 98), (18.62, 69), (18.7, 68), (20.2, 74), (22.0, 72)]
gas = [(6.95, 1), (9.0, 1), (11.22, 1), (11.27, 0), (11.52, 0), (11.62, 1), (14.06, 1), (14.11, 0), (14.40, 0), (14.50, 1), (15.33, 1), (15.40, .4), (15.65, 1), (16.83, 1), (16.90, .4), (17.15, 1), (18.22, 1), (18.28, 0), (18.58, 0), (18.72, .75), (22.0, .7)]
hz = np.interp(t, *zip(*key)); hz = filt(np.r_[hz[::-1], hz, hz[::-1]], lambda f: low(f, 7, 1))[N:2 * N]; g = filt(np.interp(t, *zip(*gas)), lambda f: low(f, 14, 1))
motor = gassed(engine(hz) * .9, np.clip(g, 0, 1))
CATCH = 9.32                                                                                                             # cuándo prende en la grabación; en la película, a los 8,36 s
key_on = piece(CATCH - (8.36 - T0) * .93, 2.6, .93); n = len(key_on); join = int((9.05 - T0) * SR); k = int(.22 * SR); key_on = key_on / key_on[int(1.9 * SR):int(2.1 * SR)].std() * motor[join:join + k].std()
x = motor.copy(); x[:join] = key_on[:join]; f = np.linspace(0, 1, k); x[join:join + k] = key_on[join:join + k] * np.sqrt(1 - f) + motor[join:join + k] * np.sqrt(f); x *= ss(T0, T0 + .02, t)
speed = np.interp(t, [8.95, 11, 14, 18, 22], [0, .35, .7, .9, .8]); x += tyres(N) * speed * .30
for at in (11.42, 14.27, 18.45): x += .35 * clack(N, at - T0, .5) + .5 * rattles(N, [(at - T0, .6)], False)                                 # entra la marcha
x += .42 * rattles(N, [(a - T0, rng.uniform(.35, .9)) for a in np.sort(rng.uniform(9.6, 21.8, 26))] + [(15.38 - T0, 1.6), (16.88 - T0, 1.5)], False)
far = ss(18.3, 21.4, t); x = x * (1 - far) + far * (.75 * filt(x, lambda f: low(f, 700, 1)) + .16 * np.roll(filt(x, lambda f: band(f, 120, 900, 1)), int(.23 * SR)))   # se aleja: el cuerpo y el eco de los árboles
save("camioneta_huida", squash(x, .22) * ss(T1, T1 - .10, t), .93)

# ---- Marcha tranquila y ralentí ----
S = 8; N = int((S + .5) * SR); t = np.arange(N) / SR
x = gassed(engine(62 * (1 + .02 * np.sin(2 * np.pi * t / S))) * .9, np.full(N, .45)) + tyres(N, 30) * .26 + .35 * rattles(N, [(a, rng.uniform(.3, .8)) for a in np.sort(rng.uniform(.6, S - .4, 11))], False)
save("camioneta_marcha", squash(loop(x, S), .28), .84)
S = 5; save("camioneta_ralenti", loop(piece(36., S + .4, BIG), S), .8)

# ---- Ruedas que patinan y zarpazo en la chapa ----
N = int(1.9 * SR); t = np.arange(N) / SR; grip = np.interp(t, [0, .06, .8, 1.3, 1.9], [0, 1, .8, .25, 0])
pitch = 2 * np.pi * np.cumsum(np.interp(t, [0, .15, .9, 1.9], [620, 880, 760, 560]) * (1 + .018 * wander(N, 38) + .012 * wander(N, 9))) / SR                              # goma que se agarra y suelta
squeal = filt(np.sign(np.sin(pitch)) * .5 + np.sin(pitch), lambda f: band(f, 500, 4200, 1) * (1 + 1.6 * bell(f, 900, 260) + .8 * bell(f, 1800, 400))) * np.clip(.6 + .4 * wander(N, 24), .1, 1.4)
grains = np.zeros(N); i = (rng.uniform(.03, 1.5, 420) * SR).astype(int); grains[i] = rng.exponential(1, 420) * np.interp(i / SR, [0, .1, .7, 1.5], [.4, 1, .7, .2]); grains = filt(grains, lambda f: res(f, 900, 3) + .8 * res(f, 2100, 4) + .5 * res(f, 4300, 4)); grains /= grains.std()
save("camioneta_derrape", squash((.75 * squeal / squeal.std() + .8 * noise(N, lambda f: band(f, 350, 2600, 1)) * (1 + .3 * wander(N, 30))) * grip + .7 * grains * ss(1.8, 1.2, t) + .6 * noise(N, lambda f: band(f, 60, 240, 1)) * grip, .42) * ss(1.9, 1.5, t), .85)
N = int(1.3 * SR); t = np.arange(N) / SR
x = 3.0 * np.sin(2 * np.pi * (70 * t + 1.4 * (1 - np.exp(-t * 30)))) * np.exp(-t / .10) + 2.4 * noise(N, lambda f: band(f, 90, 1800, 1)) * np.exp(-t / .018)
for f, a, d in ((97, 1.2, .20), (163, 1.1, .19), (241, 1, .17), (318, .8, .15), (467, .7, .12), (634, .55, .10), (905, .45, .08), (1290, .35, .06), (1822, .25, .045), (2570, .18, .03)): x += a * np.sin(2 * np.pi * f * (1 + .012 * np.exp(-t / .03)) * t + f) * np.exp(-t / d)
scr = noise(N, lambda f: band(f, 1500, 6000, 1)) * (.5 + .5 * wander(N, 60)) + .7 * sum(np.sin(2 * np.pi * np.cumsum(np.interp(t, [0, .85], [h, h * .72]) * (1 + .02 * wander(N, 50))) / SR) / k for k, h in ((1, 1700), (1.6, 2630), (2.5, 3900))); x += .42 * scr * ss(.13, .2, t) * ss(.85, .45, t)
save("camioneta_golpe", squash(x + rattles(N, [(.05, 1.), (.16, .6)], False), .42) * ss(1.3, 1.1, t), .95)
