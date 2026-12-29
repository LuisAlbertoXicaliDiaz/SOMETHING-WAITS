"""Sonidos de los menús, recortados de grabaciones reales de BigSoundBank (CC0; ver Docs/AUDIO_SOURCES.md).

  menu_mover_1..3.wav  pasar de una opción a otra: teclas de máquina de escribir (2835)
  menu_valor.wav       cambiar un valor en Opciones: una tecla floja y más corta (2835)
  menu_elegir.wav      aceptar: interruptor de pared (0026)
  menu_volver.wav      volver atrás: el mismo interruptor, en dos chasquidos (0026)

Sin nada por debajo de 250 Hz: la primera versión, sintética y con golpe grave, sonaba a eructo.

Uso: python -I Tools/audio/make_menu_sounds.py <carpeta con 2835.wav y 0026.wav> Assets/_Project/Resources/Audio
"""
import subprocess
import sys
import wave

import numpy as np

RATE = 44100


def load(path):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-ac', '1', '-ar', str(RATE), '-f', 's16le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, '<i2') / 32768


def cut(source, near, length, top, drive=1.5):
    """Recorta un golpe: empieza 2 ms antes de que salte, entre 250 Hz y <top>, y acaba en silencio."""
    a, b = int((near - 0.02) * RATE), int((near + 0.05) * RATE)
    part = np.abs(source[a:b])
    start = a + int(np.argmax(part > 0.2 * part.max())) - int(0.002 * RATE)
    n = int(length * RATE)
    x = source[start:start + n].copy()
    f = np.fft.rfftfreq(2 * n, 1 / RATE)
    keep = 1 / np.sqrt(1 + (250 / np.maximum(f, 1)) ** 8) / np.sqrt(1 + (f / top) ** 4)
    x = np.fft.irfft(np.fft.rfft(x, 2 * n) * keep)[:n]
    x = np.tanh(drive * x / np.abs(x).max())  # el pico es de un milisegundo: se aplana algo para que el resto se oiga
    fade, rise = int(0.35 * n), int(0.001 * RATE)
    x[-fade:] *= np.linspace(1, 0, fade) ** 2
    x[:rise] *= np.linspace(0, 1, rise)
    return x


def save(folder, name, x, peak):
    x = x * peak / np.abs(x).max()
    with wave.open(f'{folder}/{name}.wav', 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((x * 32767).astype('<i2').tobytes())
    power, f = np.abs(np.fft.rfft(x)) ** 2, np.fft.rfftfreq(len(x), 1 / RATE)
    print(f'{name}: {len(x) / RATE:.3f} s, centro {(power * f).sum() / power.sum():.0f} Hz, bajo 250 Hz {100 * power[f < 250].sum() / power.sum():.1f} %')


def main(source, out):
    typewriter, switch = load(f'{source}/2835.wav'), load(f'{source}/0026.wav')
    for i, at in enumerate((1.766, 2.464, 3.407), 1):
        save(out, f'menu_mover_{i}', cut(typewriter, at, 0.11, 5200), 0.60)
    save(out, 'menu_valor', cut(typewriter, 4.051, 0.05, 6500), 0.45)
    save(out, 'menu_elegir', cut(switch, 1.861, 0.16, 6000, 2.2), 0.80)
    save(out, 'menu_volver', cut(switch, 0.254, 0.14, 4500, 1.8), 0.65)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
