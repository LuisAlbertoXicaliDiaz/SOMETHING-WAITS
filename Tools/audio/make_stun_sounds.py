"""Sonidos de criatura aturdida por un dardo (2026-12-15): quejido grave y respiración pesada.

Generados con código (numpy), sin grabaciones. Escribe solo archivos nuevos:
  aturdido_quejido_1.wav, aturdido_quejido_2.wav, aturdido_respiracion.wav
Uso: python Tools/audio/make_stun_sounds.py
"""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Resources', 'Audio')
rng = np.random.default_rng(1215)


def lowpass(x, cut):
    a = np.exp(-2 * np.pi * cut / SR)
    y = np.empty_like(x); acc = 0.0
    for i, v in enumerate(x):
        acc = (1 - a) * v + a * acc; y[i] = acc
    return y


def bandpass(x, f, q):
    w = 2 * np.pi * f / SR; al = np.sin(w) / (2 * q)
    b0, b2, a0, a1, a2 = al, -al, 1 + al, -2 * np.cos(w), 1 - al
    y = np.zeros_like(x); x1 = x2 = y1 = y2 = 0.0
    for i, v in enumerate(x):
        o = (b0 * v + b2 * x2 - a1 * y1 - a2 * y2) / a0
        x2, x1, y2, y1 = x1, v, y1, o; y[i] = o
    return y


def reverb(x, mix=0.25):
    y = x.copy()
    for d, g in ((1557, .78), (1617, .76), (1491, .77), (1422, .75)):
        buf = np.zeros(len(x) + d)
        for i in range(len(x)):
            buf[i + d] += (x[i] + buf[i] * g) * 0.25
        y += mix * buf[:len(x)]
    return y


def env(n, att, rel):
    e = np.ones(n); a = int(att * SR); r = int(rel * SR)
    e[:a] = np.linspace(0, 1, a) ** 1.5; e[-r:] = np.linspace(1, 0, r) ** 2
    return e


def groan(seconds, f0, f1, seed):
    r = np.random.default_rng(seed)
    n = int(seconds * SR); t = np.arange(n) / SR
    f = np.geomspace(f0, f1, n) * (1 + 0.03 * np.sin(2 * np.pi * 5.3 * t) + 0.02 * lowpass(r.standard_normal(n), 8) * 20)
    ph = np.cumsum(2 * np.pi * f / SR)
    voice = sum(np.sin(k * ph) / k ** 1.1 for k in range(1, 14))
    rasp = r.standard_normal(n) * (0.5 + 0.5 * np.sin(ph * 0.5) ** 2)
    src = voice * 0.7 + rasp * 0.35
    out = bandpass(src, 420, 2.5) * 1.2 + bandpass(src, 900, 4) * 0.6 + bandpass(src, 2300, 6) * 0.25 + lowpass(src, 300) * 0.5
    out *= env(n, 0.12, seconds * 0.45)
    return reverb(out, 0.3)


def breathing(seconds):
    n = int(seconds * SR); t = np.arange(n) / SR
    noise = rng.standard_normal(n)
    cycle = 2.4
    ph = (t % cycle) / cycle
    inhale = np.where(ph < 0.38, np.sin(np.pi * ph / 0.38) ** 2, 0)
    exhale = np.where((ph > 0.45) & (ph < 0.95), np.clip(np.sin(np.pi * (ph - 0.45) / 0.5), 0, None) ** 1.5, 0)
    a = bandpass(noise, 1300, 1.2) * inhale * 0.8
    b = (bandpass(noise, 520, 1.5) * 1.2 + lowpass(noise, 200) * 0.8) * exhale
    hum = np.sin(2 * np.pi * 72 * t + 0.4 * np.sin(2 * np.pi * 3 * t)) * exhale * 0.25
    out = a + b + hum
    fade = int(0.02 * SR)  # para que se pueda repetir sin chasquido
    out[:fade] *= np.linspace(0, 1, fade); out[-fade:] *= np.linspace(1, 0, fade)
    return reverb(out, 0.15)


def save(name, x, peak=0.85):
    x = x / (np.abs(x).max() + 1e-9) * peak
    path = os.path.join(OUT, name + '.wav')
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype('<i2').tobytes())
    print(path, round(len(x) / SR, 2), 's')


save('aturdido_quejido_1', groan(1.9, 150, 95, 3))
save('aturdido_quejido_2', groan(2.4, 125, 70, 8))
save('aturdido_respiracion', breathing(4.8), 0.6)
