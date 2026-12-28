"""Bombas de achique del sótano: arranque, marcha (bucle sin corte) y parada. Todo generado aquí, sin grabaciones. SUSTITUIDO el 2026-12-27 por make_water_elevator_sounds.py: ejecutarlo pisa los sonidos nuevos.
python Tools/audio/make_pump_sounds.py"""
import os, wave
import numpy as np

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Resources", "Audio")
rng = np.random.default_rng(4040)

def ring(freqs, decays, gains, seconds):
    """Pieza de hierro golpeada: suma de modos que se apagan."""
    t = np.arange(int(seconds * RATE)) / RATE
    return sum(g * np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28)) * np.exp(-t / d) for f, d, g in zip(freqs, decays, gains))

def band(n, lo, hi):
    """Ruido entre dos frecuencias, sin corte entre el final y el principio."""
    s = np.fft.rfft(rng.normal(0, 1, n)); f = np.fft.rfftfreq(n, 1 / RATE)
    s *= 1 / (1 + (lo / np.maximum(f, 1)) ** 6) / (1 + (f / hi) ** 6)
    x = np.fft.irfft(s, n); return x / np.abs(x).std() * .3

def hits(n, times, sounds, gains, wrap):
    x = np.zeros(n)
    for k, (t, g) in enumerate(zip(times, gains)):
        s = sounds[k % len(sounds)] * g; i = int(t * RATE); idx = np.arange(i, i + len(s))
        if wrap: np.add.at(x, idx % n, s)
        else: s = s[idx < n]; x[idx[idx < n]] += s
    return x

boom = [ring([46 * k, 71 * k, 118 * k], [.11, .08, .05], [1, .6, .35], .5) for k in (1, .94, 1.05, .97)]            # pistón
clack = [ring([410 * k, 733 * k, 1190 * k, 2140 * k, 3350 * k], [.05, .04, .03, .018, .010], [.8, .7, .6, .45, .3], .3) for k in (1, 1.09, .93, 1.17)]  # válvulas
clang = [ring([188 * k, 327 * k, 561 * k, 902 * k, 1475 * k], [.32, .26, .18, .12, .07], [1, .8, .55, .4, .25], 1.3) for k in (1, 1.12)]  # carcasa suelta

def machine(phase, power, n, wrap):
    """phase: vueltas del cigüeñal en cada muestra; power 0-1: cuánto empuja."""
    turns = np.interp(np.arange(0, phase[-1] + (0 if wrap else 1), .25), phase, np.arange(n) / RATE, right=1e9); turns = turns[turns < (n - 1) / RATE]
    p = np.interp(turns, np.arange(n) / RATE, power); beat = np.arange(len(turns)) % 4
    body = hits(n, turns, boom, p * np.array([1.0, .62, .84, .58])[beat] * rng.uniform(.88, 1.1, len(turns)), wrap)
    valves = hits(n, np.minimum(turns + .031, (n - 1) / RATE), clack, p * np.array([.9, .5, .7, .55])[beat] * rng.uniform(.6, 1.15, len(turns)), wrap)
    loose = hits(n, turns[::8], clang, p[::8] * rng.uniform(.7, 1.0, len(turns[::8])), wrap)
    w = 2 * np.pi * phase
    motor = sum(g * np.sin(w * h + a) for h, g, a in ((16, .55, 0), (32, .42, 1.1), (48, .30, 2.3), (64, .17, .4), (96, .10, 1.9)))   # motor cargado
    motor = np.tanh(motor * 1.8) * (.72 + .28 * np.cos(w * 4))
    gears = (np.sin(w * 232 + 1.5 * np.sin(w)) + .5 * np.sin(w * 348 + np.sin(w * 2))) * (.6 + .4 * np.sin(w * 4 + 1))
    suck = band(n, 160, 900) * (.45 + .55 * np.maximum(0, np.sin(w * 2)) ** 2)                      # agua entrando a golpes
    air = band(n, 1400, 5200) * (.25 + .75 * np.maximum(0, np.sin(w * 4 + .8)) ** 4)                 # escape de aire
    x = body * .50 + valves * .46 + loose * .34 + power * (motor * .34 + gears * .075 + suck * .50 + air * .17)
    return np.tanh(x * 1.25)

def save(name, x, peak=.94):
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE); f.writeframes((x * 32767).astype("<i2").tobytes())
    print(name, round(len(x) / RATE, 2), "s  RMS", round(20 * np.log10(np.sqrt((x ** 2).mean())), 1), "dB")

SPEED = 3.0                                                       # vueltas por segundo
n = RATE * 8; t = np.arange(n) / RATE
loop = machine(t * SPEED + .012 * np.sin(2 * np.pi * t / 8 * 3), np.ones(n), n, True)

n = int(RATE * 2.6); t = np.arange(n) / RATE                      # relé, dos intentos y coge velocidad
speed = SPEED * np.interp(t, [0, .35, .8, 1.0, 2.3, 2.6], [0, 0, .34, .22, 1, 1]); power = np.interp(t, [0, .3, .5, .95, 1.1, 2.2, 2.6], [0, 0, .7, .45, .8, 1, 1])
start = machine(np.cumsum(speed) / RATE + 1e-9 * t, power, n, False)
start[: len(clang[0])] += clang[0] * .6 + np.pad(clack[0], (0, len(clang[0]) - len(clack[0]))) * .8

n = int(RATE * 3.4); t = np.arange(n) / RATE                      # pierde fuerza, traga aire y se queda en silencio
speed = SPEED * np.interp(t, [0, 2.1, 2.5], [1, .12, 0]); power = np.interp(t, [0, .5, 2.2, 2.6], [1, .7, .12, 0])
stop = machine(np.cumsum(speed) / RATE + 1e-9 * t, power, n, False)
gulp = band(n, 180, 700) * np.interp(t, [0, .8, 1.6, 2.6, 3.3], [0, .2, .55, .25, 0]) * (np.sin(2 * np.pi * np.cumsum(np.interp(t, [0, 3.4], [9, 3])) / RATE) > -.2)
stop += np.convolve(gulp, np.ones(200) / 200, "same") * 1.6
i = int(2.45 * RATE); stop[i:] += np.resize(np.pad(clang[1], (0, n)), n - i) * .55; stop *= np.interp(t, [3.1, 3.4], [1, 0])

save("achique_marcha", loop)
def thick(x): return np.tanh(x / np.abs(x).max() * 3.2)               # para que no se queden cortos junto a la marcha
save("achique_arranque", thick(start)); save("achique_parada", thick(stop))
