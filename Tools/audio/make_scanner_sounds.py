"""Sonidos del escáner de muestras de Dirección (2026-12-22).

Una centrifugadora vieja y desequilibrada con algo vivo dentro. Todo generado con código (numpy), sin grabaciones:
  escaner_arranque.wav     el vial encaja, la abrazadera suelta aire y el rotor coge vueltas
  escaner_centrifuga.wav   bucle de 4 s: rotor que cojea, cristal que vibra y un latido dentro
  escaner_chirrido.wav     el eje se queja: chirrido de metal con algo de voz. Es el ruido que atrae a las criaturas
  escaner_fin.wav          frenazo, golpe del cierre y zumbador roto
Uso: python Tools/audio/make_scanner_sounds.py [carpeta de salida]
"""
import os, sys, wave
import numpy as np

SR = 44100
TAU = 2 * np.pi
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Resources', 'Audio')


def times(s): return np.arange(int(s * SR)) / SR


def band(n, lo, hi, seed):
    """Ruido entre dos frecuencias. Es circular: en un bucle no se nota el corte."""
    f = np.fft.rfftfreq(n, 1 / SR)
    spec = np.fft.rfft(np.random.default_rng(seed).standard_normal(n))
    x = np.fft.irfft(spec * np.exp(-(np.maximum(lo - f, 0) / (0.15 * lo + 20)) ** 2 - (np.maximum(f - hi, 0) / (0.15 * hi)) ** 2), n)
    return x / x.std()


def sweep(freq): return TAU * np.cumsum(freq) / SR


def put(out, at, x):
    s = int(at * SR); e = min(len(out), s + len(x)); out[s:e] += x[:e - s]


def ring(partials, decay, seconds, seed):
    r = np.random.default_rng(seed); t = times(seconds)
    return sum(np.sin(TAU * p * t + r.uniform(0, 6)) * np.exp(-t * decay * (1 + 0.45 * k)) / (1 + 0.5 * k) for k, p in enumerate(partials))


def clunk(seed, low=74):
    """Pieza pesada de metal que encaja."""
    t = times(0.5); n = len(t)
    return (np.sin(TAU * low * t * (1 + 0.5 * np.exp(-t * 40))) * np.exp(-t * 15)
            + 0.35 * ring([318, 507, 811, 1290, 2010], 17, 0.5, seed) + 0.3 * band(n, 300, 3500, seed) * np.exp(-t * 70))


def rotor(phase, rough):
    """Motor con escobillas: dientes de sierra suaves y una vuelta más fuerte que otra."""
    x = sum(np.sin(k * phase + 0.7 * k) / k ** 1.15 for k in range(1, 15))
    return np.tanh(x * (1 + rough * np.sin(phase / 4)))


def start():
    t = times(2.4); n = len(t); out = np.zeros(n)
    put(out, 0.0, 0.5 * ring([2650, 4120, 6230], 30, 0.25, 3))  # cristal en la ranura
    put(out, 0.14, clunk(4))
    hiss = band(n, 1800, 7500, 5) * np.clip((t - 0.34) * 40, 0, 1) * np.exp(-np.maximum(t - 0.34, 0) * 6.5)
    put(out, 0.78, 0.7 * clunk(6, 96))  # relé
    u = np.clip((t - 0.8) / 1.6, 0, 1)
    spin = rotor(sweep(14 + 44 * u ** 1.6), 0.5) * u ** 0.8 * 0.55
    whine = np.sin(sweep(180 + 760 * u ** 1.8)) * u * 0.10
    return (out + 0.28 * hiss + spin + whine) * np.minimum(1, (2.4 - t) / 0.35)


def loop(seconds=4.0):
    t = times(seconds); n = len(t)
    # Todas las frecuencias dan un número entero de vueltas en 4 s.
    phase = TAU * 58 * t + 0.9 * np.sin(TAU * 1.5 * t)
    limp = 0.62 + 0.38 * np.abs(np.sin(TAU * 1.5 * t)) ** 1.5
    x = rotor(phase, 0.45) * limp * 0.42
    x += np.sin(TAU * 940 * t + 2.2 * np.sin(TAU * 1.5 * t)) * 0.035 * limp
    x += band(n, 250, 1500, 11) * 0.06 * limp
    r = np.random.default_rng(12)
    for i in range(24):  # el vial golpea en su soporte, a golpes desiguales
        at = (i + r.uniform(-0.22, 0.22)) / 24 * seconds
        c = ring(np.array([2380, 3710, 5540]) * r.uniform(0.98, 1.02), 75, 0.08, 20 + i) * r.uniform(0.05, 0.16)
        x[(int(at * SR) + np.arange(len(c))) % n] += c
    for i in range(4):  # un latido por segundo
        for off, amp in ((0.05, 1.0), (0.33, 0.7)):
            h = times(0.26); b = np.sin(TAU * 47 * h * (1 + 0.6 * np.exp(-h * 30))) * np.exp(-h * 17) * np.minimum(1, h * 250)
            b += 0.5 * np.sin(TAU * 118 * h) * np.exp(-h * 30) * np.minimum(1, h * 250)  # para que se oiga en altavoces pequeños
            x[(int((i + off) * SR) + np.arange(len(b))) % n] += b * amp * 0.75
    return x


def shriek():
    """Eje sin grasa: sube, tiembla y cae. Pasa por dos resonancias de garganta para que no sea del todo una máquina."""
    s = 2.1; t = times(s); n = len(t); u = t / s
    slow = band(n, 1, 9, 31)
    f = 250 + 250 * np.sin(np.pi * u ** 0.7) + 9 * slow + 11 * np.sin(TAU * 6.3 * t) * u
    ph = sweep(f)
    src = sum(np.sin(k * ph) / k ** 0.75 for k in range(1, 26)) + 0.45 * sum(np.sin(k * ph * 1.029) / k ** 0.8 for k in range(1, 16))
    grit = 0.62 + 0.38 * np.sign(np.sin(sweep(31 + 26 * u)))
    src = src * np.convolve(grit, np.ones(90) / 90, 'same')
    F = np.fft.rfftfreq(n, 1 / SR); S = np.fft.rfft(src)
    throat = 0.10 + np.exp(-((F - 760) / 190) ** 2) + 0.8 * np.exp(-((F - 1240) / 230) ** 2) + 0.55 * np.exp(-((F - 2900) / 520) ** 2)
    x = np.fft.irfft(S * throat, n); x /= np.abs(x).max()
    scrape = band(n, 2200, 6000, 33) * (0.5 + 0.5 * np.clip(slow, -1, 1)) * 0.09
    env = np.minimum(1, t / 0.16) * np.minimum(1, (s - t) / 0.75) ** 1.4
    out = np.tanh((x * 1.5 + scrape) * 1.5) * env
    for d, g in ((0.083, 0.30), (0.171, 0.20), (0.293, 0.12)):  # rebote en la sala
        k = int(d * SR); out[k:] += out[:-k] * g
    return out


def finish():
    s = 2.9; t = times(s); n = len(t); out = np.zeros(n)
    u = np.clip(t / 1.15, 0, 1)
    out += rotor(sweep(58 * (1 - u) ** 1.3 + 5), 0.6) * (1 - u) ** 0.6 * 0.5
    brake = np.sin(sweep(1750 - 900 * u) + 3 * np.sin(TAU * 41 * t)) + 0.5 * np.sin(sweep(2630 - 1300 * u))
    out += brake * np.clip(t / 0.08, 0, 1) * (1 - u) ** 1.2 * 0.22 + band(n, 2500, 7000, 41) * (1 - u) ** 2 * 0.05
    put(out, 1.12, 1.1 * clunk(42, 66))
    for at, f0, length in ((1.5, 233, 0.34), (1.96, 174, 0.72)):  # zumbador con la membrana rota
        b = times(length); e = np.minimum(1, b / 0.01) * np.minimum(1, (length - b) / 0.09)
        put(out, at, np.tanh(sum(np.sin(TAU * f0 * k * b) / k for k in (1, 3, 5, 7, 9)) * 2 + 0.5 * np.sin(TAU * f0 * 1.51 * b)) * e * 0.42)
    return out


def save(name, x, peak):
    x = x - x.mean()
    if 'centrifuga' not in name: x[:90] *= np.linspace(0, 1, 90)  # sin chasquido al empezar
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype('<i2').tobytes())
    print(f"{name}: {len(x) / SR:.2f} s, volumen medio {20 * np.log10(x.std()):.1f} dB, salto en el corte {abs(x[0] - x[-1]):.3f}")


if __name__ == '__main__':
    save('escaner_arranque', start(), 0.85)
    save('escaner_centrifuga', loop(), 0.7)
    save('escaner_chirrido', shriek(), 0.9)
    save('escaner_fin', finish(), 0.85)
