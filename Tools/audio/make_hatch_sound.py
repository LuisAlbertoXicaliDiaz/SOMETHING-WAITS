"""Compuerta de la Cisterna al soltarse: golpe de hierro, cerrojo girando y aire que sale (usuario, 2026-12-24). Sin grabaciones.
Escribe: compuerta_suelta.wav · Uso: python Tools/audio/make_hatch_sound.py"""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Resources", "Audio")
rng = np.random.default_rng(515)
N = int(2.8 * SR); t = np.arange(N) / SR

def hit(at, freqs, decay, gain):
    s = np.clip(t - at, 0, None); on = t >= at
    return gain * on * sum(np.sin(2 * np.pi * f * s) * np.exp(-s / (decay / (1 + i * .5))) for i, f in enumerate(freqs))

def band(lo, hi):
    f = np.fft.rfftfreq(N, 1 / SR); s = np.fft.rfft(rng.standard_normal(N))
    x = np.fft.irfft(s / (1 + (lo / np.maximum(f, 1)) ** 6) / (1 + (f / hi) ** 6), N); return x / np.abs(x).max()

x = hit(0, [62, 97, 171, 388, 702], .30, .55) + hit(1.62, [54, 83, 149, 331, 905], .42, .6)
for i, at in enumerate(np.linspace(.35, 1.5, 9)): x = x + hit(at, [540 + 30 * i, 1130, 2380], .035, .16)   # trinquete del volante
x = x + band(180, 900) * np.interp(t, [0, .3, .5, 1.5, 1.65, 2.8], [0, 0, .25, .3, 0, 0])                    # hierro arrastrando
x = x + band(1500, 9000) * np.interp(t, [0, 1.6, 1.68, 2.1, 2.8], [0, 0, .75, .25, 0])                       # aire que sale
x = np.tanh(1.5 * x); x *= np.interp(t, [0, 2.6, 2.8], [1, 1, 0]) * .93 / np.abs(x).max()
with wave.open(os.path.join(OUT, "compuerta_suelta.wav"), "wb") as f:
    f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x * 32767).astype("<i2").tobytes())
print("compuerta_suelta", N / SR, "s")
