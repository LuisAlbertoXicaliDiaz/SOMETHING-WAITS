"""La nana del Huésped, tarareada a boca cerrada. Todo sintetizado (melodía y voz propias; no usa grabaciones ni imita a nadie).
Uso: python make_guest_hum.py <carpeta de salida>
Escribe huesped_nana.wav y huesped_murmullo.wav, los dos en bucle sin costura: todo se calcula en círculo."""
import sys, wave
import numpy as np
SR = 48000; OUT = sys.argv[1]; rng = np.random.default_rng(29)

def slow(n, hz, amount):
    """Azar lento y circular: el pulso de una garganta que no es firme."""
    k = max(4, int(n / SR * hz)); p = rng.normal(size=k); x = np.arange(n) * k / n; i = x.astype(int); f = x - i; f = f * f * (3 - 2 * f)
    return amount * (p[i % k] * (1 - f) + p[(i + 1) % k] * f)

def spectrum(x, gain):
    f = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(np.fft.rfft(x) * gain(np.maximum(f, 1)), len(x))
def res(f, c, bw): return 1 / np.sqrt((1 - (f / c) ** 2) ** 2 + (f * bw / c ** 2) ** 2)
def humming(f):
    """Boca cerrada: resuena la nariz (270 y 1050 Hz) y la boca, tapada, se come lo de alrededor de 700 Hz."""
    notch = 1 - .85 * np.exp(-((f - 700) / 190) ** 2)
    return (res(f, 270, 130) + .55 * res(f, 1050, 200) + .22 * res(f, 2250, 320)) * notch / (1 + (f / 3200) ** 4) * (f > 70)

def voice(notes, seconds, age=1., breath=.05, loose=1.):
    """notes: (empieza, dura, Hz). Cada nota se alcanza desde abajo, y el vibrato entra tarde."""
    n = int(seconds * SR); t = np.arange(n) / SR; pitch = np.full(n, float(notes[0][2])); amp = np.zeros(n); last = None
    for a, d, hz in notes:
        i, j = int(a * SR), min(n, int((a + d) * SR)); u = np.arange(j - i) / SR; joined = last is not None and a - last[0] < .06
        start = last[1] if joined else hz * .915; glide = .13 if joined else .17
        vib = np.clip((u - .38) / .5, 0, 1) * np.sin(2 * np.pi * (4.7 + .4 * np.sin(u)) * u) * .011
        sag = -.012 * np.clip((u - d + .30) / .30, 0, 1)
        pitch[i:j] = hz * (start / hz) ** np.exp(-u / glide * 2.2) * (1 + vib + sag)
        env = np.clip(u / (.05 if joined else .16), 0, 1) ** .8 * np.clip((d - u) / .20, 0, 1) ** 1.2 * (1 - .28 * u / d)
        amp[i:j] = np.maximum(amp[i:j], env); last = (a + d, hz)
    pitch *= 1 + slow(n, 7, .0032 * loose) + slow(n, 38, .0016 * loose); amp *= 1 + slow(n, 9, .07) + slow(n, 45, .05 * age)
    ph = 2 * np.pi * np.cumsum(pitch) / SR; x = np.zeros(n)
    for h in range(1, 19): x += np.sin(h * ph + .35 * h * h) / h ** 1.05
    crack = 1 - .35 * age * np.clip(slow(n, 3, 1.) - .9, 0, 1) * (np.sin(ph / 2) > 0)      # a ratos la voz se parte a la octava de abajo
    air = rng.normal(size=n) * (.35 + .65 * np.clip(np.sin(ph), 0, 1)) * breath * 6
    return spectrum((x * crack + air) * amp, humming)

def inhale(n, a, d, gain):
    """Aire que entra por la nariz antes de cada frase."""
    x = np.zeros(n); i, m = int(a * SR), int(d * SR); u = np.linspace(0, 1, m); e = np.sin(np.pi * u ** 1.6) ** 1.5; x[np.arange(i, i + m) % n] = rng.normal(size=m) * e * gain
    return spectrum(x, lambda f: res(f, 1250, 700) * (f > 300) / (1 + (f / 4200) ** 4))

def room(x, seconds, mix, dark):
    """Pasillo de baldosa, en círculo: la cola del final suena sobre el principio."""
    n = len(x); m = min(n, int(seconds * SR)); ir = np.zeros(n); ir[:m] = rng.normal(size=m) * np.exp(-6.5 * np.arange(m) / m); ir = spectrum(ir, lambda f: (f > 150) / (1 + (f / dark) ** 2)); ir /= np.sqrt((ir ** 2).sum())
    return x * (1 - .5 * mix) + mix * np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(ir), n)

def save(name, x, rms):
    x = x - x.mean(); loud = np.sqrt(np.mean(x[np.abs(x) > np.abs(x).max() * .05] ** 2)); x = np.tanh(x * rms / loud * 1.1) / 1.1
    w = wave.open(f"{OUT}/{name}.wav", "wb"); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()); w.close()
    print(name, "%.1f s, pico %.2f, costura %.4f, mayor salto %.4f" % (len(x) / SR, np.abs(x).max(), abs(x[0] - x[-1]), np.abs(np.diff(x)).max()))

A3, As3, B3, C4, D4, E4, F3, Gs3, E3 = 220., 233.08, 246.94, 261.63, 293.66, 329.63, 174.61, 207.65, 164.81
def line(at, beat, seq):
    out = []
    for hz, beats in seq:
        if hz: out.append((at, beat * beats * (1. if beats < 2 else .96), hz))
        at += beat * beats
    return out
# La frase de siempre, su respuesta, y un final que cae en una nota que no es (si bemol): pide volver a empezar.
B = .62; T = 32 * B
tune = line(.75, B, [(A3, 2), (C4, 1), (B3, 2), (A3, 1), (F3, 2), (Gs3, 1), (A3, 3)]) + line(.75 + 14 * B, B, [(A3, 2), (C4, 1), (D4, 2), (C4, 1), (B3, 1.5), (Gs3, 1.5), (E3, 2)]) + line(.75 + 26 * B, B, [(Gs3, 1), (As3, 3)])
n = int(T * SR); lead = voice(tune, T, .9)
# Muy por detrás, otra garganta que canta lo mismo tarde y casi a la octava: no se sabe si es eco.
ghost = np.roll(voice([(a, d, hz * 1.978) for a, d, hz in tune if d > 1.], T, .3, .10, 2.2), int(.21 * SR))
lead /= np.abs(lead).max(); ghost /= np.abs(ghost).max()
air = sum(inhale(n, a, d, 1.) for a, d in ((.05, .62), (.75 + 13 * B - .1, .66), (.75 + 25.1 * B, .5))); air /= np.abs(air).max()
save("huesped_nana", room(lead + .10 * ghost + .10 * air, 1.9, .42, 1700), .16)
# Registrando: trozos de la misma frase, más bajos y deprisa, que se cortan en seco para escuchar.
B = .46; T = 13.; bits = line(.7, B, [(A3, 1.4), (C4, .8), (B3, 1.5)]) + line(4.6, B, [(A3, .8), (F3, 1.6)]) + line(7.5, B, [(A3, .7), (C4, .7), (D4, .5)]) + line(10.6, B, [(Gs3, .8), (As3, 2.2)])
n = int(T * SR); low = voice([(a, d, hz * .84) for a, d, hz in bits], T, 1.6, .16, 1.8); low /= np.abs(low).max()
air = sum(inhale(n, a, d, 1.) for a, d in ((.1, .5), (3.2, .9), (6.4, .8), (9.2, 1.1))); air /= np.abs(air).max()
save("huesped_murmullo", room(low + .22 * air, 1.1, .30, 1500), .13)
