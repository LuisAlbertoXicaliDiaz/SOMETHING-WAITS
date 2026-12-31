"""Inquietud: lo que crece en el edificio cuando no pasa nada, y lo que suena al cortarse.

  inquietud_fondo.wav   bucle estéreo de 32 s: metal y ascensor estirados hasta ser un gemido lento
  inquietud_cerca_1..6  golpes de tubería, chapa que cede y algo que se arrastra, en la sala de al lado

Sale solo de grabaciones CC0 que ya están en el juego (lata_1..4, ascensor_*; ver Docs/AUDIO_SOURCES.md).
El peso va entre 100 y 1000 Hz a propósito: el fondo anterior estaba por debajo de 120 Hz y un portátil no lo reproduce.

Uso: python -I Tools/audio/make_unease_sounds.py Assets/_Project/Resources/Audio
"""
import glob
import subprocess
import sys
import wave

import numpy as np

RATE = 44100
rng = np.random.default_rng(30)


def load(path):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, '<f4').astype(float)


def shape(x, low, high, order=4):
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    keep = 1 / np.sqrt(1 + (low / np.maximum(f, 1)) ** (2 * order)) / np.sqrt(1 + (f / high) ** (2 * order))
    return np.fft.irfft(np.fft.rfft(x) * keep, len(x))


def slow(x, factor):
    return np.interp(np.arange(0, len(x) - 1, factor), np.arange(len(x)), x)


def stretch(x, seconds, size=16384):
    """Estira sin bajar el tono, con fases al azar, y envuelto sobre sí mismo: el bucle no tiene corte."""
    n, hop = int(seconds * RATE), size // 4
    n -= n % hop
    out, window = np.zeros(n), np.hanning(size)
    level = np.sqrt(np.convolve(x ** 2, np.ones(2048) / 2048, 'same'))
    x = np.pad(x[:np.nonzero(level > 0.08 * level.max())[0][-1]], (0, size))  # sin la cola callada: dejaba un hueco en el bucle
    for k in range(n // hop):
        # ida y vuelta por la grabación, para que el final enlace con el principio
        u = 1 - abs(2 * k * hop / n - 1)
        a = int(u * (len(x) - size) * 0.8)
        spectrum = np.abs(np.fft.rfft(x[a:a + size] * window))
        spectrum /= np.sqrt((spectrum ** 2).mean()) + 1e-9  # todo igual de fuerte: el golpe original no se nota
        grain = np.fft.irfft(spectrum * np.exp(2j * np.pi * rng.random(len(spectrum)))) * window
        np.add.at(out, (k * hop + np.arange(size)) % n, grain)
    return out / np.sqrt((out ** 2).mean())


def room(x, seconds=2.6, wet=0.75):
    n = int(seconds * RATE)
    tail = shape(rng.standard_normal(n) * np.exp(-np.arange(n) / RATE * 6.9 / seconds), 120, 1600, 2)
    tail /= np.sqrt((tail ** 2).sum())
    size = len(x) + n
    echo = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(tail, size), size)
    return np.pad(x, (0, n)) * (1 - wet) + echo * wet


def save(folder, name, x, peak):
    x = x / np.abs(x).max() * peak
    with wave.open(f'{folder}/{name}.wav', 'wb') as w:
        w.setnchannels(1 if x.ndim == 1 else x.shape[1])
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((x * 32767).astype('<i2').tobytes())
    m = x if x.ndim == 1 else x.mean(1)
    power, f = np.abs(np.fft.rfft(m)) ** 2, np.fft.rfftfreq(len(m), 1 / RATE)
    print(f'{name}: {len(m) / RATE:.1f} s, rms {20 * np.log10(np.sqrt((x ** 2).mean())):.1f} dB, 100-1000 Hz {100 * power[(f > 100) & (f < 1000)].sum() / power.sum():.0f} %')


def bed(cans, lift):
    seconds = 32
    layers = [(slow(cans[1], 0.30), 150, 420, 1.0, 1), (slow(cans[0], 0.42), 260, 900, 0.55, 2), (slow(lift, 0.55), 100, 300, 0.8, 1), (slow(cans[3], 0.5), 500, 1500, 0.18, 3)]
    sides = []
    for side in range(2):
        total = 0
        for i, (source, low, high, gain, turns) in enumerate(layers):
            y = shape(stretch(source, seconds), low, high)
            y /= np.sqrt((y ** 2).mean())
            t = np.arange(len(y)) / len(y)
            total = total + y * gain * (0.6 + 0.4 * np.sin(2 * np.pi * (turns * t + i * 0.27 + side * 0.18)))
        sides.append(total)
    x = np.stack(sides, 1)
    mid = x.mean(1, keepdims=True)
    return np.tanh((mid * 0.6 + x * 0.7) / np.sqrt((x ** 2).mean()) * 0.45)


def main(folder):
    cans = [load(glob.glob(f'{folder}/lata_{i}.*[!a]')[0]) for i in range(1, 5)]
    doors, lift = load(f'{folder}/ascensor_puertas.wav'), load(f'{folder}/ascensor_sube.wav')
    save(folder, 'inquietud_fondo', bed(cans, lift), 0.7)

    def knocks(can, speed, at):
        hit = slow(can, speed)[:int(1.1 * RATE)]
        hit = hit * np.exp(-np.arange(len(hit)) / RATE * 5)
        x = np.zeros(int((max(t for t, _ in at) + 1.3) * RATE))
        for t, g in at:
            a = int(t * RATE)
            x[a:a + len(hit)] += hit * g
        return room(shape(x, 110, 1300, 2))

    save(folder, 'inquietud_cerca_1', knocks(cans[0], 0.45, [(0, 1), (0.52, 0.7), (1.04, 0.85)]), 0.8)  # tres golpes, demasiado regulares
    save(folder, 'inquietud_cerca_2', knocks(cans[1], 0.38, [(0, 1)]), 0.8)
    save(folder, 'inquietud_cerca_3', knocks(cans[2], 0.5, [(0, 0.5), (0.9, 1)]), 0.8)
    save(folder, 'inquietud_cerca_4', room(shape(slow(doors, 0.55), 120, 1100, 2), 3), 0.7)
    drag = stretch(slow(cans[3], 0.6), 3.4)
    t = np.arange(len(drag)) / RATE
    pull = np.maximum(0, np.sin(2 * np.pi * t / 1.15)) ** 1.5 * np.minimum(1, (t[-1] - t) * 3)
    save(folder, 'inquietud_cerca_5', room(shape(drag * pull, 180, 1500, 2), 1.8, 0.6), 0.6)  # a tirones, como quien arrastra peso
    creak = stretch(slow(cans[1], 0.7), 2.6)
    u = np.arange(len(creak)) / len(creak)
    save(folder, 'inquietud_cerca_6', room(shape(creak * np.sin(np.pi * u ** 0.6) ** 2, 220, 900, 3), 2.2), 0.6)


main(sys.argv[1])
