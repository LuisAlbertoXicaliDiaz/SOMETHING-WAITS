"""Pasos y cadena del Carnicero, hechos con código. La voz son grabaciones reales: Tools/audio/cerdo_audio.py.

Uso: python make_swine_sounds.py <carpeta de salida> [texto]
Con [texto] solo escribe los que lo contienen.
"""
import os, sys, wave
import numpy as np

OUT = sys.argv[1]
ONLY = sys.argv[2] if len(sys.argv) > 2 else ''
SR = 48000
rng = np.random.default_rng(707)

T = lambda s: np.arange(int(s * SR)) / SR
def noise(n): return rng.uniform(-1, 1, n)
def slow(n, hz):
    """Azar suave, de -1 a 1, que cambia hz veces por segundo."""
    k = max(4, int(n / SR * hz) + 4); return np.interp(np.linspace(0, k - 3, n), np.arange(k), rng.uniform(-1, 1, k))
def eq(x, *points):
    f = np.fft.rfftfreq(len(x), 1 / SR); p = sorted(points)
    g = np.interp(np.log2(f + 1), [np.log2(a + 1) for a, _ in p], [b for _, b in p]); return np.fft.irfft(np.fft.rfft(x) * 10 ** (g / 20), len(x))
def tract(x, *formants, floor=0.03):
    """Resonancias (Hz, ancho, fuerza)."""
    f = np.fft.rfftfreq(len(x), 1 / SR); g = sum(a / (1 + ((f - c) / w) ** 2) for c, w, a in formants) + floor; return np.fft.irfft(np.fft.rfft(x) * g, len(x))
def env(n, *points): return np.interp(np.arange(n) / SR, [a for a, _ in points], [b for _, b in points])
def norm(x): return x / (np.abs(x).max() + 1e-9)
def sat(x, d): return np.tanh(norm(x) * d) / np.tanh(d)
def edge(x, a, b):
    x = x.copy(); n, m = max(1, int(a * SR)), max(1, int(b * SR)); x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m) ** 1.5; return x
def slower(x, r): return np.interp(np.arange(0, len(x) - 1, r), np.arange(len(x)), x)
def mix(seconds, *layers):
    out = np.zeros(int(seconds * SR))
    for x, g, at in layers:
        a = int(at * SR); n = min(len(x), len(out) - a)
        if n > 0: out[a:a + n] += norm(x[:n]) * g
    return out
def reverb(x, seconds, amount, dark=2500):
    n = int(seconds * SR); ir = eq(rng.normal(size=n) * np.exp(-6.5 * np.arange(n) / n), (60, -8), (200, 0), (dark, 0), (dark * 3, -30)); ir /= np.sqrt((ir ** 2).sum()); m = len(x) + n
    out = np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(ir, m), m) * amount; out[:len(x)] += x * (1 - amount * 0.6); return out
def loud(x, rms_db):
    x = norm(x); lo, hi = 0.05, 60.0
    for _ in range(30):
        g = (lo * hi) ** 0.5; y = np.tanh(x * g) * 0.97; n = min(len(y), SR); lo, hi = (g, hi) if 20 * np.log10(np.sqrt((y[:n] ** 2).mean()) + 1e-9) < rms_db else (lo, g)
    return y
def loop(x, cross):
    n = int(cross * SR); k = np.linspace(0, 1, n); y = x[n:].copy(); y[-n:] = y[-n:] * np.sqrt(1 - k) + x[:n] * np.sqrt(k); return y
def save(name, x):
    if ONLY not in name: return
    os.makedirs(OUT, exist_ok=True)
    with wave.open(f"{OUT}/{name}.wav", "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    n = min(len(x), SR); print(f"{name:24s} {len(x)/SR:5.2f}s  rms {20*np.log10(np.sqrt((x[:n]**2).mean())+1e-9):6.1f} dB  pico {np.abs(x).max():.2f}")

# ---------- Garganta ----------
def chain(seconds, hits):
    n = int(seconds * SR); out = np.zeros(n)
    for _ in range(hits):
        i = int(rng.uniform(0, 0.75) ** 1.3 * n); k = min(n - i, int(0.22 * SR)); t = np.arange(k) / SR; g = rng.uniform(0.25, 1)
        for h in rng.uniform(1500, 7600, 5): out[i:i + k] += g * np.sin(2 * np.pi * h * t + rng.uniform(0, 6)) * np.exp(-t * rng.uniform(30, 85))
        out[i:i + k] += 0.6 * g * noise(k) * np.exp(-t * 260)
    return eq(out, (100, -20), (900, -4), (2500, 0), (6000, 0), (12000, -14))
def thud(seconds, f, wet): t = T(seconds); return np.sin(2 * np.pi * (f + 45 * np.exp(-t * 40)) * t) * np.exp(-t * 26) + wet * eq(noise(len(t)), (100, 0), (900, 0), (3500, -14)) * np.exp(-t * 34)

# ---------- Pasos, cadena y golpe ----------
for i, f in enumerate((62, 55, 70)): save(f"cerdo_paso_{i+1}", edge(loud(mix(0.32, (thud(0.30, f, 0.9), 1.0, 0), (thud(0.2, f * 1.7, 1.2), 0.4, 0.035)), -19), 0.001, 0.08))
for i, (s, h) in enumerate(((0.7, 11), (0.9, 16), (0.55, 8))): save(f"cerdo_cadena_{i+1}", edge(loud(reverb(chain(s, h), 0.35, 0.15, 5000), -22), 0.001, 0.2))
