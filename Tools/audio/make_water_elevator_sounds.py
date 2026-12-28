"""Válvula de achique y ascensor, con grabaciones reales de BigSoundBank (CC0; Docs/AUDIO_SOURCES.md).
Escribe achique_arranque, achique_marcha (bucle sin corte), achique_parada, ascensor_llega, ascensor_sube, ascensor_puertas y ascensor_campana.
python Tools/audio/make_water_elevator_sounds.py [carpeta de los originales]   (necesita ffmpeg)"""
import os, subprocess, sys, wave
import numpy as np

RATE = 44100
SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.expanduser("~/Downloads/Sonidos/BigSoundBank_valvula_ascensor")
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Resources", "Audio")
rng = np.random.default_rng(77)

def load(name):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(SRC, name + ".wav"), "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, "<f4").astype(float)

def cut(x, a, b, speed=1.0):
    """De a a b segundos; speed < 1: más lento y más grave."""
    x = x[int(a * RATE):int(b * RATE)]
    return np.interp(np.arange(0, len(x) - 1, speed), np.arange(len(x)), x)

def eq(x, lo=30, hi=18000):
    pad = RATE // 4; s = np.fft.rfft(np.pad(x, pad)); f = np.fft.rfftfreq(len(x) + 2 * pad, 1 / RATE)
    s *= 1 / np.sqrt(1 + (lo / np.maximum(f, 1)) ** 6) / np.sqrt(1 + (f / hi) ** 6)
    return np.fft.irfft(s, len(x) + 2 * pad)[pad:pad + len(x)]

def level(x, rms): return x * rms / (x.std() + 1e-9)
def env(n, *points): t, g = zip(*points); return np.interp(np.arange(n) / RATE, t, g)
def add(x, y, at, gain=1.0):
    i = int(at * RATE); y = y[:max(0, len(x) - i)]; x[i:i + len(y)] += y * gain

def join(a, b, seconds):
    n = int(seconds * RATE); w = np.linspace(0, np.pi / 2, n)
    return np.concatenate([a[:-n], a[-n:] * np.cos(w) + b[:n] * np.sin(w), b[n:]])

def circle(x, seconds, fade=1.0):
    """Bucle: lo que sigue al final se funde con el principio."""
    n, k = int(seconds * RATE), int(fade * RATE); w = np.linspace(0, np.pi / 2, k); y = x[:n].copy()
    y[:k] = x[:k] * np.sin(w) + x[n:n + k] * np.cos(w); return y

def room(x, seconds, wet):
    """Eco de sala de hormigón."""
    n = int(seconds * RATE); h = eq(rng.normal(0, 1, n), 120, 3500) * np.exp(-np.arange(n) / RATE * 6 / seconds); h /= np.sqrt((h ** 2).sum()); m = len(x) + n
    return x + wet * np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(h, m), m)[:len(x)]

def struck(freqs, decays, gains, seconds):
    t = np.arange(int(seconds * RATE)) / RATE
    return sum(g * np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28)) * np.exp(-t / d) for f, d, g in zip(freqs, decays, gains)) * np.minimum(1, t * 900)

def squeal(seconds, f0, f1):
    """Un tirón del volante: rosca seca que se agarra y se suelta."""
    n = int(seconds * RATE); t = np.arange(n) / RATE
    wander = np.interp(t, np.arange(0, seconds + .03, .03), rng.normal(0, .035, len(np.arange(0, seconds + .03, .03))))
    phase = np.cumsum((f0 + (f1 - f0) * t / seconds) * (1 + wander)) / RATE; saw = 2 * (phase % 1) - 1
    x = sum(g * eq(saw, f * .88, f * 1.12) for f, g in ((720, .7), (1480, 1.0), (2350, .7), (3900, .3)))
    grip = np.interp(t, np.arange(0, seconds + .02, .02), rng.uniform(.25, 1, len(np.arange(0, seconds + .02, .02))))
    return x * grip * np.sin(np.pi * np.clip(t / seconds, 0, 1)) ** .6

def save(name, x, peak=.94):
    x = np.clip(x, -peak, peak)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE); f.writeframes((x * 32767).astype("<i2").tobytes())
    print(f"{name:18s} {len(x) / RATE:5.2f} s  RMS {20 * np.log10(x.std()):6.1f} dB  pico {abs(x).max():.2f}")

# ---- Válvula y bomba de achique ----
pump, drain = load("0710"), load("2439")
LOOP = 10.0
motor = level(eq(cut(pump, 1.6, 14.2, .76), 45, 9000), .16)
stream = level(eq(cut(drain, 1, 12, .80), 90, 9000), .13)          # agua por la tubería
depth = level(eq(cut(drain, 14, 25, .50), 60, 900), .07)            # la misma, lenta: caudal grande
n = int((LOOP + 1.1) * RATE); water = stream[:n] + depth[:n]
loop = circle(np.tanh((motor[:n] + water) * 1.5), LOOP)
knock = struck([96, 171, 263, 610, 1240], [.16, .13, .09, .05, .03], [1, .8, .5, .3, .2], .7)
iron = struck([212, 388, 655, 1130, 1870, 2900], [.30, .24, .16, .09, .06, .03], [1, .8, .6, .5, .35, .2], 1.2)

START, END = 5.2, .05                                                # el código encadena la marcha 0,05 s antes del final
n = int(START * RATE); start = np.zeros(n)
for at, long, a, b, g in ((.05, .50, 300, 390, .9), (.72, .62, 330, 455, 1.0), (1.50, .55, 350, 500, .75), (2.15, .45, 380, 520, .45)): add(start, squeal(long, a, b), at, .20 * g / .35)
add(start, iron, .0, .10); add(start, knock, 1.42, .35)
jet = level(eq(rng.normal(0, 1, n), 900, 7000), .11) * env(n, (0, 0), (.75, 0), (1.3, .35), (2.2, 1), (3.2, .35), (4.4, 0))   # el agua entrando a presión
rush = level(eq(cut(drain, 3, 9, .95), 150, 9000), .15)[:n]; rush = np.pad(rush, (0, n - len(rush))) * env(n, (0, 0), (.8, 0), (2.4, 1), (3.6, .9), (4.4, 0))
spin = level(cut(pump, .0, 3.2, .76), .16); start = room(start, .7, .5) + jet + rush; add(start, spin * env(len(spin), (0, .2), (.5, 1), (1.6, 1), (2.3, 0)), 2.1)
start = np.tanh(start * 1.4)
tail = np.roll(loop, int((START - END) * RATE))[:n]                  # así el arranque acaba justo donde empieza la marcha
w = env(n, (0, 0), (3.5, 0), (4.7, 1)); start = start * np.cos(w * np.pi / 2) + tail * np.sin(w * np.pi / 2)
start *= env(n, (0, 1), (START - END, 1), (START - END + .008, 0))

off = level(eq(cut(pump, 13.9, 21.6, .80), 45, 9000), .15); n = len(off)                # parada de verdad: se vacía y traga aire
gush = level(eq(cut(drain, 20, 30, .9), 90, 6000), .13)[:n]; gush = np.pad(gush, (0, n - len(gush))) * env(n, (0, 1), (1.2, .5), (4, .22), (8, 0))
stop = off * 1.25 + gush; dry = np.zeros(n); add(dry, squeal(.55, 470, 330), .45, .30); add(dry, squeal(.40, 420, 290), 1.15, .28); add(dry, knock, 1.62, .55); add(dry, iron, 1.62, .22)
stop = np.tanh((stop + room(dry, .9, .5)) * 1.5) * env(n, (0, 0), (.02, 1), (n / RATE - 1.2, 1), (n / RATE - .02, 0))
save("achique_marcha", loop); save("achique_arranque", start); save("achique_parada", stop)

# ---- Ascensor ----
lift = load("1712")
def hoist(x):
    """El motor en su hueco: con cuerpo abajo, un cable que se queja y eco."""
    n = len(x); t = np.arange(n) / RATE; x = level(eq(x, 38, 5500), .17)
    x += .055 * np.sin(2 * np.pi * 41 * t + .6 * np.sin(2 * np.pi * .7 * t)) + .030 * np.sin(2 * np.pi * 62.3 * t)
    return x
ride = join(cut(lift, 7.2, 19.6, .82), cut(lift, 25.2, 31.9, .82), 1.2); body = hoist(ride)                  # arranca, viaja y frena
for at in (3.1, 8.7, 12.9, 16.8): add(body, squeal(rng.uniform(.5, .9), rng.uniform(150, 210), rng.uniform(170, 240)), at, .045)
k = np.abs(ride[int(.8 * len(ride)):]); stopAt = (int(.8 * len(ride)) + int(np.argmax(k))) / RATE              # el golpe de frenada de la grabación
body[:RATE] *= np.linspace(0, 1, RATE)
T = 21.4; shift = 19.75 - stopAt; body = np.pad(body, (max(0, int(shift * RATE)), 0))[max(0, -int(shift * RATE)):]
body = np.pad(body, (0, max(0, int(T * RATE) - len(body))))[:int(T * RATE)]; n = len(body)
body *= env(n, (0, .0), (.25, .45), (7, .6), (17, 1), (19.8, 1), (20.6, .25), (T, 0)); add(body, knock, .0, .5); add(body, iron, 19.75, .28); add(body, knock, 19.75, .8)
save("ascensor_llega", np.tanh(room(body, 1.3, .45) * 1.6))                                                 # 20 s hasta que abre
up = hoist(cut(lift, 7.3, 13.4, .80)); n = len(up); up *= env(n, (0, .2), (.35, 1), (5.6, 1), (n / RATE - .05, 0)); add(up, knock, .02, .9); add(up, iron, .05, .25)
save("ascensor_sube", np.tanh(room(up, 1.1, .4) * 1.6))
doors = level(eq(cut(lift, 35.0, 37.2, .92), 45, 9000), .19); n = len(doors); doors *= env(n, (0, 0), (.06, 1), (1.9, 1), (n / RATE - .02, 0))
save("ascensor_puertas", np.tanh(room(np.pad(doors, (0, RATE // 2)), .7, .35) * 1.3))
f = 698; bell = struck([f, f * 1.004, f * 2.01, f * 2.76, f * 4.07, f * 5.43, f * 7.9], [1.1, .9, .7, .45, .28, .18, .06], [1, .5, .45, .40, .25, .18, .15], 2.6) * .22
save("ascensor_campana", room(bell, 1.2, .35) * env(len(bell), (0, 1), (2.2, .6), (2.58, 0)))
print("frenada de la grabación en", round(stopAt, 2), "s")
