"""Sonidos del mono de cuerda con platillos (2026-12-15).

Generados con código (numpy), sin grabaciones. Escribe solo archivos nuevos:
  mono_cuerda.wav       clic-clic de dar cuerda (trinquete)
  mono_platillos_1.wav  choque de platillos pequeños de lata
  mono_platillos_2.wav  otro choque, algo distinto, para alternar
  mono_engranaje.wav    zumbido de engranajes en bucle
Uso: python Tools/audio/make_decoy_sounds.py
"""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Resources', 'Audio')
rng = np.random.default_rng(2026_12_15)


def onepole_hp(x, cut):
    a = np.exp(-2 * np.pi * cut / SR); y = np.zeros_like(x); px = py = 0.0
    for i, v in enumerate(x):
        py = a * (py + v - px); px = v; y[i] = py
    return y


def click(n, f, decay, seed):
    r = np.random.default_rng(seed)
    t = np.arange(n) / SR
    body = sum(np.sin(2 * np.pi * f * k * t + r.uniform(0, 6)) / k for k in (1, 2.7, 4.1, 6.3))
    noise = onepole_hp(r.standard_normal(n), 2500)
    return (body * 0.6 + noise * 0.5) * np.exp(-t / decay)


def winding():
    """Diez clics de trinquete cada vez más seguidos: alguien gira la llave."""
    total = int(0.62 * SR); out = np.zeros(total)
    at = 0.0
    for i in range(10):
        n = int(0.03 * SR); s = int(at * SR)
        if s + n > total: break
        out[s:s + n] += click(n, 2100 + 160 * (i % 3), 0.004, i) * (0.75 + 0.25 * (i % 2))
        at += 0.068 - i * 0.0025
    return out


def cymbal(seed, base):
    """Platillos pequeños de lata: muchos parciales inarmónicos, ataque seco, cola corta y algo de ruido metálico."""
    r = np.random.default_rng(seed)
    n = int(0.55 * SR); t = np.arange(n) / SR
    partials = base * np.array([1, 1.47, 2.09, 2.56, 3.17, 3.91, 4.63, 5.42, 6.8, 8.3])
    ring = sum(np.sin(2 * np.pi * (p * r.uniform(0.985, 1.015)) * t + r.uniform(0, 6)) * np.exp(-t * (6 + 2.2 * k)) / (1 + 0.35 * k)
               for k, p in enumerate(partials))
    hiss = onepole_hp(r.standard_normal(n), 4200) * np.exp(-t * 14)
    hit = r.standard_normal(n) * np.exp(-t * 400)
    return ring * 0.55 + hiss * 0.6 + hit * 0.35


def gears(seconds=2.0):
    """Engranajes de juguete: tictac rápido sobre un zumbido; se repite sin corte."""
    n = int(seconds * SR); t = np.arange(n) / SR
    hum = np.sin(2 * np.pi * 96 * t) * 0.25 + np.sin(2 * np.pi * 192 * t + 1) * 0.12
    out = hum * (0.7 + 0.3 * np.sin(2 * np.pi * 8 * t))
    period = int(SR / 24)  # 24 dientes por segundo, cabe un número entero en el bucle
    for i, s in enumerate(range(0, n - 600, period)):
        out[s:s + 600] += click(600, 3200 + 300 * (i % 4), 0.0018, 100 + i) * 0.5
    fade = int(0.01 * SR)
    out[:fade] *= np.linspace(0, 1, fade); out[-fade:] *= np.linspace(1, 0, fade)
    return out


def save(name, x, peak=0.85):
    x = x / (np.abs(x).max() + 1e-9) * peak
    path = os.path.join(OUT, name + '.wav')
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype('<i2').tobytes())
    print(path, round(len(x) / SR, 2), 's')


save('mono_cuerda', winding(), 0.7)
save('mono_platillos_1', cymbal(1, 1180))
save('mono_platillos_2', cymbal(2, 1265), 0.8)
save('mono_engranaje', gears(), 0.5)
