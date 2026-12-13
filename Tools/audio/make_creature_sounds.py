"""Crea los sonidos de terror del juego mezclando y transformando los audios de origen.

Uso: python make_creature_sounds.py <carpeta con s1.f32...s7.f32> <carpeta de salida> [texto]
Con [texto] solo escribe los sonidos cuyo nombre lo contiene; los demás no se tocan.
Los .f32 son los audios de origen decodificados (cabecera: frecuencia y canales en int32; después, muestras float32).
Los originales no están en el repositorio. Procedencia: Docs/AUDIO_SOURCES.md.
"""
import os, struct, sys, wave
import numpy as np

SRC, OUT = sys.argv[1], sys.argv[2]
ONLY = sys.argv[3] if len(sys.argv) > 3 else ''
SR = 48000
rng = np.random.default_rng(7)
cache = {}

def seg(i, a, b, fade=0.004):
    if i not in cache:
        raw = open(f"{SRC}/s{i}.f32", "rb").read()
        sr, ch = struct.unpack("ii", raw[:8])
        assert sr == SR
        cache[i] = np.frombuffer(raw[8:], np.float32).reshape(-1, ch).mean(1).astype(np.float64)
    x = cache[i][int(a * SR):int(b * SR)].copy()
    x /= np.abs(x).max() + 1e-9
    return edge(x, fade, 0.03)

def edge(x, a, b):
    x = x.copy(); n, m = max(1, int(a * SR)), max(1, int(b * SR))
    x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m) ** 1.5
    return x

def pitch(x, r, bend=0.0):
    """Más lento y grave si r < 1. bend: cuánto cambia la velocidad del principio al final."""
    pos = np.cumsum(np.linspace(r * (1 - bend), r * (1 + bend), int(len(x) / r * 1.3)))
    return np.interp(pos[pos < len(x) - 1], np.arange(len(x)), x)

def eq(x, *points):
    """Puntos (Hz, dB), interpolados en octavas."""
    f = np.fft.rfftfreq(len(x), 1 / SR); p = sorted(points)
    g = np.interp(np.log2(f + 1), [np.log2(a + 1) for a, _ in p], [b for _, b in p])
    return np.fft.irfft(np.fft.rfft(x) * 10 ** (g / 20), len(x))

def growl(x, hz, depth=0.7):
    """Garganta: la amplitud se rompe a golpes irregulares."""
    n = len(x); wob = np.interp(np.arange(n), np.arange(0, n + 2400, 2400), rng.uniform(0.8, 1.25, n // 2400 + 2)[:len(np.arange(0, n + 2400, 2400))])
    ph = np.cumsum(hz * wob) / SR
    return x * (1 - depth + depth * np.abs(np.sin(np.pi * ph)) ** 0.6 * 1.3)

def ring(x, hz, mix=0.5): return x * (1 - mix + mix * np.sin(2 * np.pi * hz * np.arange(len(x)) / SR))
def sat(x, drive): return np.tanh(x * drive) / np.tanh(drive)

def reverb(x, seconds, mix, dark=2500):
    n = int(seconds * SR); ir = rng.normal(size=n) * np.exp(-6.5 * np.arange(n) / n); ir = eq(ir, (60, -8), (200, 0), (dark, 0), (dark * 3, -30)); ir /= np.sqrt((ir ** 2).sum())
    m = len(x) + n; wet = np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(ir, m), m)
    out = wet * mix; out[:len(x)] += x * (1 - mix * 0.6); return out

def boom(seconds, f0=95, f1=38, decay=4.0):
    t = np.arange(int(seconds * SR)) / SR
    return np.sin(2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-t * 14)) / SR) * np.exp(-t * decay)

def mix(seconds, *layers):
    """Capas (sonido, volumen, inicio en segundos)."""
    out = np.zeros(int(seconds * SR))
    for x, g, at in layers:
        a = int(at * SR); n = min(len(x), len(out) - a)
        if n > 0: out[a:a + n] += x[:n] / (np.abs(x).max() + 1e-9) * g
    return out

def loud(x, rms_db, knee=1.0):
    """Sube el cuerpo del sonido hasta el nivel pedido y limita los picos con suavidad: nunca pasa de 0 dBFS."""
    x = x / (np.abs(x).max() + 1e-9); lo, hi = 0.05, 60.0
    for _ in range(30):
        g = (lo * hi) ** 0.5; y = np.tanh(x * g * knee) * 0.97
        n = min(len(y), SR); r = 20 * np.log10(np.sqrt((y[:n] ** 2).mean()) + 1e-9)
        lo, hi = (g, hi) if r < rms_db else (lo, g)
    return y

def loop(x, cross):
    n = int(cross * SR); k = np.linspace(0, np.pi / 2, n); y = x[n:].copy(); y[-n:] = x[-n:] * np.cos(k) + x[:n] * np.sin(k); return y

def save(name, x, peak=None):
    if ONLY not in name: return
    if peak: x = x / (np.abs(x).max() + 1e-9) * peak
    os.makedirs(OUT, exist_ok=True)
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    n = min(len(x), SR); print(f"{name:24s} {len(x)/SR:5.2f}s  rms1s {20*np.log10(np.sqrt((x[:n]**2).mean())+1e-9):6.1f} dB")

# Cortes
LONG, SHRILL, HOARSE, HOARSE2 = seg(2, 398.36, 401.93), seg(7, 210.42, 211.85), seg(4, 22.34, 23.98), seg(4, 24.45, 25.40)
BLARE, BLARE2, SCREAM2 = seg(7, 251.12, 252.60), seg(7, 249.90, 250.80), seg(4, 20.22, 21.75)
BABBLE, ROAR, BUZZ, CACKLE = seg(7, 174.0, 176.4), seg(7, 246.6, 249.2), seg(2, 313.6, 319.6), seg(4, 14.5, 18.6)
BEAST, BEAST2, HOWL, HOWL2 = seg(2, 144.2, 147.8), seg(2, 126.8, 131.5), seg(2, 187.5, 191.5), seg(2, 192.0, 196.4)
hit = lambda a, n=2.2: seg(1, a, a + n, 0.0005)
HIT_WIDE, HIT_PULSE, HIT_DARK, HIT_METAL, HIT_BRIGHT, HIT_LAST = hit(2.62), hit(10.42), hit(31.82), hit(24.28), hit(61.62), hit(92.12)
BITE = ((60, 2), (150, 3), (450, -2), (1500, 4), (3200, 3), (6500, -4), (12000, -14))

# ---- Las caras: lo más fuerte del juego ----
monster = lambda x, r, hz, d=0.75: sat(growl(pitch(x, r), hz, d), 3.0)
save("rastreador_grito", edge(loud(eq(mix(2.3, (HIT_DARK, 1.0, 0), (HIT_WIDE, 0.9, 0), (boom(1.2), 1.0, 0),
    (monster(BLARE, 0.60, 34), 1.2, 0.01), (monster(ROAR, 0.66, 27), 1.1, 0.0), (monster(LONG, 0.48, 41), 0.8, 0.03), (monster(BEAST, 0.75, 22), 0.8, 0.0), (pitch(HOARSE, 0.72), 0.6, 0.04)), *BITE), -6.5), 0.0005, 0.45))
save("huesped_grito", edge(loud(eq(mix(2.3, (HIT_PULSE, 0.8, 0), (HIT_LAST, 1.0, 0), (boom(0.9, 120, 45), 0.9, 0),
    (sat(pitch(LONG, 1.02, 0.05), 2.5), 1.1, 0.01), (sat(pitch(LONG, 0.91, 0.09), 2.5), 0.8, 0.02), (sat(pitch(LONG, 1.33, -0.04), 2.0), 0.35, 0.05), (growl(sat(pitch(LONG, 0.52), 3), 38), 0.8, 0.0),
    (sat(SHRILL, 2), 0.8, 0.0), (sat(HOARSE, 3), 0.9, 0.02), (sat(SCREAM2, 2), 0.6, 0.55), (sat(HOARSE2, 3), 0.7, 1.35)), *BITE), -6.5), 0.0005, 0.45))
save("observador_grito", edge(loud(eq(mix(2.3, (HIT_METAL, 0.9, 0), (HIT_BRIGHT, 1.0, 0), (boom(1.4, 80, 32, 3), 1.0, 0),
    (ring(sat(pitch(BUZZ, 0.62, -0.12), 3), 63, 0.7), 1.1, 0.0), (ring(sat(pitch(BUZZ, 1.45, 0.1), 2), 117, 0.5), 0.7, 0.03), (growl(sat(pitch(LONG[::-1], 0.74, 0.12), 3), 57, 0.85), 1.0, 0.0),
    (sat(pitch(BABBLE, 0.7), 3), 0.9, 0.02), (ring(sat(BLARE, 2), 171, 0.6), 0.7, 0.35)), *BITE), -6.5), 0.0005, 0.45))

# ---- El golpe, justo antes del negro: seco y cortado ----
for name, h, b in (("rastreador_golpe", HIT_DARK, BEAST), ("huesped_golpe", HIT_LAST, HOARSE2), ("observador_golpe", HIT_BRIGHT, BABBLE)):
    save(name, edge(loud(eq(mix(0.42, (h, 1.0, 0), (boom(0.42), 0.9, 0), (sat(growl(pitch(b, 0.6), 30), 3), 0.7, 0)), *BITE), -8), 0.001, 0.10))

# ---- Persiguiendo y avisando ----
save("rastreador_aviso", loud(reverb(eq(mix(2.0, (monster(ROAR, 0.58, 24), 1.0, 0.0), (monster(BLARE, 0.5, 31), 0.9, 0.12), (monster(BEAST2, 0.62, 19), 0.6, 0.0)), (60, 2), (200, 3), (1500, 0), (4000, -4), (9000, -18)), 0.9, 0.25), -11))
save("rastreador_rugido", edge(loud(eq(mix(1.7, (monster(BEAST, 0.6, 21), 1.0, 0.0), (monster(BABBLE, 0.5, 26), 0.8, 0.05), (pitch(BUZZ, 0.3), 0.4, 0.0)), (60, 2), (200, 4), (1500, -1), (4000, -8), (9000, -24)), -13), 0.06, 0.5))
save("huesped_llamada", edge(loud(reverb(eq(mix(4.4, (pitch(CACKLE, 0.86), 1.0, 0.0), (pitch(CACKLE, 0.62), 0.6, 0.06)), (80, -6), (300, 0), (2500, 2), (7000, -8)), 1.4, 0.35), -13), 0.01, 1.0))
save("huesped_alarido", edge(loud(reverb(eq(mix(1.9, (sat(pitch(HOARSE, 0.88, 0.08), 3), 1.0, 0.0), (sat(pitch(SHRILL, 0.80), 2), 0.7, 0.03), (growl(pitch(HOARSE, 0.5), 36), 0.6, 0.0)), (80, -2), (400, 0), (2500, 3), (7000, -8)), 0.8, 0.22), -11), 0.004, 0.5))
save("observador_huida", edge(loud(reverb(eq(mix(1.9, (ring(sat(pitch(SHRILL, 1.1, -0.35), 3), 91, 0.6), 1.0, 0.0), (sat(pitch(BABBLE, 1.05, -0.2), 3), 0.8, 0.0), (ring(pitch(BUZZ, 1.2, -0.4), 67, 0.7), 0.6, 0.0)), (80, -2), (400, 1), (2500, 2), (7000, -8)), 0.9, 0.25), -11), 0.004, 0.5))
save("observador_abre", edge(loud(eq(mix(0.9, (pitch(BABBLE, 0.45)[::-1], 1.0, 0.0), (growl(pitch(BUZZ, 0.35), 33, 0.9), 0.8, 0.1)), (80, 2), (1500, 2), (5000, -8), (9000, -24)), -13), 0.15, 0.05))

# ---- Ambiente y música ----
save("ambiente_fondo", loop(eq(pitch(seg(5, 2.6, 14.9, 0.001), 0.72), (40, -6), (90, 0), (900, 0), (4000, -14)), 2.5), 0.6)
save("ambiente_tension", loop(eq(pitch(seg(6, 0.9, 14.5, 0.001), 0.80), (40, -3), (90, 0), (1500, 0), (4000, -8), (9000, -20)), 2.5), 0.6)
save("golpe_caza", edge(loud(eq(mix(5.0, (hit(35.06, 5), 1.0, 0.0), (hit(48.32, 5), 0.8, 0.0)), (40, 2), (3000, 0), (9000, -10)), -13), 0.001, 2.0), 0.9)
save("golpe_mirada", edge(loud(eq(mix(5.0, (hit(42.12, 5), 1.0, 0.0), (hit(67.22, 5), 0.6, 0.0)), (40, 2), (2500, 0), (9000, -12)), -15), 0.001, 2.0), 0.8)
far = lambda x, r, cut: edge(reverb(eq(pitch(x, r), (70, -12), (200, 0), (cut, 0), (cut * 2.5, -24)), 3.5, 0.75, cut), 0.15, 1.5)
for i, (x, r, cut) in enumerate(((HOWL, 0.62, 900), (HOWL2, 0.5, 800), (LONG, 0.55, 750), (BEAST2, 0.6, 600), (SCREAM2, 0.8, 800), (CACKLE, 0.7, 1000), (seg(2, 301.0, 309.0), 0.8, 1600), (seg(2, 329.8, 332.0), 0.55, 800))):
    save(f"lejos_{i+1}", far(x, r, cut), 0.7)

# ---- La captura: más volumen percibido y distorsión marcada, a partir de los gritos y golpes de arriba ----
def kweighted(x, seconds=1.0):
    """Volumen percibido aproximado (ponderación K de ITU-R BS.1770), en LUFS del primer tramo."""
    x = x[:int(seconds * SR)]; f = np.maximum(np.fft.rfftfreq(len(x), 1 / SR), 1e-3)
    shelf = 4.0 / (1 + (1500 / f) ** 4) ** 0.5; high = -10 * np.log10(1 + (38 / f) ** 4)
    y = np.fft.irfft(np.fft.rfft(x) * 10 ** ((shelf + high) / 20), len(x))
    return -0.691 + 10 * np.log10((y ** 2).mean() + 1e-12)

def true_peak(x):
    """Pico entre muestras (sobremuestreo x4): es el que satura al convertir a analógico."""
    n = len(x); return np.abs(np.fft.irfft(np.fft.rfft(x), n * 4) * 4).max()

def tear(x, drive, crush=0.35):
    """Distorsión rota: satura de forma asimétrica, pliega la onda y la escalona un poco."""
    y = np.tanh(x * drive + 0.25) - np.tanh(0.25)
    fold = np.sin(np.clip(x * drive * 0.9, -3.0, 3.0) * 1.35)
    steps = np.round(np.repeat(x[::6], 6)[:len(x)] * 14) / 14
    return 0.62 * y + 0.30 * fold + crush * 0.35 * np.tanh(steps * drive)

def load(name):
    with wave.open(f"{OUT}/{name}.wav") as w: return np.frombuffer(w.readframes(w.getnframes()), "<i2") / 32768.0

def capture(who, hz, kind, level, tail, x):
    n = len(x)
    low = eq(x, (90, 0), (220, 0), (420, -24), (900, -60)); high = x - low  # el grave se limpia aparte: si no, el corte lo ensucia todo
    body = tear(eq(high, (200, 0), (1800, 4), (3500, 6), (6500, 0), (12000, -10)), 5.5)
    y = 0.75 * low / np.abs(low).max() + body / np.abs(body).max() + 0.35 * growl(tear(pitch(high, 0.5)[:n] if len(pitch(high, 0.5)) >= n else high, 7), hz, 0.85)
    y = loud(eq(y, (30, -12), (60, 0), (2500, 2), (4500, 1), (9000, -8), (14000, -20)), level)
    y = edge(y, 0.0005, tail); y *= 10 ** (-1.0 / 20) / true_peak(y)  # -1 dBTP: nunca recorta
    save(f"{who}_captura_{kind}", y)
    if ONLY in f"{who}_captura_{kind}":
        s = min(1.0, n / SR); print(f"    percibido {kweighted(x, s):6.1f} -> {kweighted(y, s):6.1f} LUFS   pico real {20*np.log10(true_peak(x)):5.2f} -> {20*np.log10(true_peak(y)):5.2f} dBTP")

for who, hz in (("rastreador", 31), ("huesped", 44), ("observador", 58)):
    for kind, level, tail in (("grito", -4.0, 0.45), ("golpe", -4.6, 0.10)):
        capture(who, hz, kind, level, tail, load(f"{who}_{kind}"))

# ================= Segunda tanda: Trepador, Residente y Cabrio =================
# Al final a proposito: asi los de arriba salen identicos (comparten el azar).
def both(who, hz, scream, blow):
    """Captura completa: el grito y el golpe, con la misma cadena que las demas."""
    capture(who, hz, "grito", -4.0, 0.45, edge(loud(eq(scream, *BITE), -6.5), 0.0005, 0.45))
    capture(who, hz, "golpe", -4.6, 0.10, edge(loud(eq(mix(0.42, (blow[0], 1.0, 0), (boom(0.42), 0.9, 0), (sat(growl(pitch(blow[1], 0.6), 30), 3), 0.7, 0)), *BITE), -8), 0.001, 0.10))

def clicks(seconds, start, end, f=1150):
    """Chasquidos de garganta que se aceleran."""
    out = np.zeros(int(seconds * SR)); at = 0.0; n = int(0.022 * SR); t = np.arange(n) / SR
    while at < seconds - 0.03:
        k = f * rng.uniform(0.75, 1.3); a = int(at * SR)
        out[a:a + n] += (np.sin(2 * np.pi * k * t) + 0.6 * np.sin(2 * np.pi * k * 2.37 * t)) * np.exp(-t * 260) * rng.uniform(0.6, 1)
        at += 1 / np.interp(at / seconds, [0, 1], [start, end])
    return out

# ---- Trepador: agudo, humedo, con chasquidos. Inhala gritando ----
both("trepador", 49, mix(2.3, (HIT_BRIGHT, 0.9, 0), (HIT_PULSE, 0.9, 0), (boom(1.0, 110, 40), 0.9, 0),
    (sat(pitch(SHRILL, 0.92, 0.16), 3), 1.1, 0.0), (sat(pitch(HOARSE[::-1], 1.18, -0.1), 3), 0.8, 0.02), (growl(sat(pitch(SCREAM2, 0.63), 3), 52, 0.9), 1.0, 0.0),
    (clicks(2.2, 46, 24), 0.9, 0.05), (sat(pitch(SHRILL, 1.28, -0.22), 2), 0.6, 0.75), (ring(sat(pitch(LONG, 1.2), 2), 139, 0.5), 0.6, 0.3)), (HIT_BRIGHT, SHRILL))
save("trepador_huida", edge(loud(reverb(eq(mix(1.6, (sat(pitch(SHRILL, 1.25, -0.28), 3), 1.0, 0.0), (growl(sat(pitch(HOARSE, 1.35, -0.2), 3), 61, 0.85), 0.8, 0.0), (clicks(1.4, 60, 18, 1500), 0.8, 0.1)), (80, -6), (500, 0), (2500, 3), (7000, -6)), 0.7, 0.22), -12), 0.003, 0.5))

# ---- Residente: enorme, grave, con metal y tuberia. Brama ----
def duct(x, hz=88):
    """Como si sonara dentro de una tuberia: resonancias estrechas."""
    f = np.fft.rfftfreq(len(x), 1 / SR); g = sum(1 / (1 + ((f - hz * k) / (6 + 2.5 * k)) ** 2) for k in (1, 2, 3, 5, 7, 11))
    y = np.fft.irfft(np.fft.rfft(x) * g, len(x)); return y / (np.abs(y).max() + 1e-9)

both("residente", 24, mix(2.3, (HIT_METAL, 1.0, 0), (HIT_DARK, 1.0, 0), (boom(1.8, 72, 27, 2.4), 1.0, 0),
    (monster(ROAR, 0.44, 17), 1.2, 0.0), (monster(HOWL, 0.40, 21), 1.0, 0.02), (monster(BEAST2, 0.50, 15), 0.9, 0.0), (duct(monster(LONG, 0.36, 28), 96), 0.9, 0.05), (sat(pitch(BLARE, 0.46), 3), 0.7, 0.9)), (HIT_METAL, ROAR))
bellow = mix(2.2, (monster(ROAR, 0.42, 16), 1.0, 0.0), (monster(HOWL2, 0.38, 19), 0.8, 0.05), (duct(monster(BEAST, 0.45, 14)), 0.9, 0.0), (boom(1.4, 60, 30, 2.5), 0.6, 0.0))
save("residente_aviso", edge(loud(reverb(eq(bellow, (50, 1), (180, 3), (900, 0), (3000, -6), (8000, -22)), 1.1, 0.30, 1400), -11), 0.05, 0.8))

# ---- Cabrio: balido sintetico, sin grabaciones. Timbre nasal y vibrato rapido de cabra, nunca de persona ----
def bleat(seconds, f0, trem=10.5, depth=0.75, fall=0.12, open_at=0.10):
    n = int(seconds * SR); t = np.arange(n) / SR; u = t / seconds
    rate = trem * (1 + 0.12 * np.sin(2 * np.pi * 0.9 * t)); ph = np.cumsum(rate) / SR
    quake = 0.5 + 0.5 * np.sin(2 * np.pi * ph); f = f0 * (1 + 0.10 * np.minimum(t / 0.12, 1) - fall * u + 0.045 * (quake - 0.5) + 0.006 * np.interp(t, np.arange(0, seconds + 0.02, 0.01), rng.uniform(-1, 1, len(np.arange(0, seconds + 0.02, 0.01)))))
    p = np.cumsum(f) / SR; saw = 2 * (p % 1) - 1; src = np.sign(saw) * np.abs(saw) ** 0.6 + 0.25 * rng.uniform(-1, 1, n)
    spec = np.fft.rfft(src); fr = np.fft.rfftfreq(n, 1 / SR)
    body = sum(g / (1 + ((fr - c) / w) ** 2) for c, w, g in ((780, 130, 1.0), (1650, 190, 0.9), (2900, 260, 0.6), (4100, 400, 0.25))) + 0.02
    y = np.fft.irfft(spec * body, n); y /= np.abs(y).max() + 1e-9
    return edge(y * (1 - depth + depth * quake ** 1.4), open_at, seconds * 0.25)

save("cabrio_balido", edge(loud(reverb(eq(mix(1.7, (bleat(1.15, 215, 9.5), 1.0, 0.0), (pitch(bleat(0.9, 215, 9), 0.5), 0.5, 0.0)), (80, -8), (300, 0), (2500, 1), (7000, -10)), 1.2, 0.30), -14), 0.02, 0.6))
goat = mix(2.2, (sat(bleat(1.5, 262, 11.5, 0.8), 2.5), 1.0, 0.0), (sat(pitch(bleat(1.1, 250, 13), 0.55), 3), 0.9, 0.0), (growl(sat(pitch(bleat(0.9, 240, 9), 0.33), 3), 27), 0.8, 0.02))
save("cabrio_aviso", edge(loud(reverb(eq(goat, (60, 1), (250, 2), (1500, 2), (3500, 0), (8000, -10)), 1.0, 0.24), -11), 0.006, 0.6))
both("cabrio", 33, mix(2.3, (HIT_DARK, 0.9, 0), (HIT_BRIGHT, 0.9, 0), (boom(1.2, 88, 34, 3), 1.0, 0),
    (sat(bleat(1.9, 300, 14, 0.7, 0.05, 0.004), 4), 1.2, 0.0), (sat(bleat(1.7, 222, 12, 0.6, -0.15, 0.004), 4), 0.9, 0.03), (sat(pitch(bleat(1.0, 260, 16, 0.6, 0.1, 0.004), 0.5), 4), 1.1, 0.0), (monster(BEAST2, 0.58, 23), 0.8, 0.0), (sat(bleat(1.0, 410, 17, 0.8, 0.3, 0.004), 3), 0.6, 0.95)), (HIT_DARK, bleat(0.8, 240, 12)))
