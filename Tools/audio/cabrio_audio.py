"""Vuelve aterradoras las grabaciones CC0 de BigSoundBank para el Cabrío.
uso: python -I cabrio_audio.py <carpeta_origen> <carpeta_Resources_Audio>
Cada archivo se reconoce por su id de BigSoundBank en el nombre ("(ID 1380)").
"""
import sys, os, re, glob, wave
import numpy as np

SR = 44100
src_dir, out_dir = sys.argv[1], sys.argv[2]


def load(path):
    with wave.open(path, 'rb') as w:
        n, ch, sw, sr = w.getnframes(), w.getnchannels(), w.getsampwidth(), w.getframerate()
        raw = w.readframes(n)
    if sw == 3:
        b = np.frombuffer(raw, np.uint8).reshape(-1, 3)
        x = (b[:, 0].astype(np.int32) | (b[:, 1].astype(np.int32) << 8) | (b[:, 2].astype(np.int32) << 16))
        x = np.where(x >= 1 << 23, x - (1 << 24), x) / float(1 << 23)
    elif sw == 2:
        x = np.frombuffer(raw, np.int16) / 32768.0
    else:
        raise ValueError(sw)
    x = x.reshape(-1, ch).mean(axis=1)
    return resample(x, sr / SR)


def resample(x, factor):
    """factor < 1 alarga y agrava (como bajar la velocidad de una cinta)."""
    n = int(len(x) / factor)
    return np.interp(np.arange(n) * factor, np.arange(len(x)), x)


def lowpass(x, hz):
    a = np.exp(-2 * np.pi * hz / SR)
    y = np.empty_like(x)
    s = 0.0
    for i, v in enumerate(x):
        s = (1 - a) * v + a * s
        y[i] = s
    return y


def highpass(x, hz):
    return x - lowpass(x, hz)


def reverb(x, wet, size=1.0, tail=1.6):
    """Pasillo de hormigón vacío: peines en paralelo y dos pasa-todo (Schroeder)."""
    x = np.concatenate([x, np.zeros(int(SR * tail))])
    out = np.zeros_like(x)
    for d, g in ((1557, .84), (1617, .83), (1491, .85), (1422, .86), (1277, .87), (1356, .86)):
        d = int(d * size)
        y = x.copy()
        for i in range(d, len(y), d):
            y[i:i + d] += g * y[i - d:i][:len(y[i:i + d])]
        out += lowpass(y, 3200)
    out /= 6
    for d, g in ((225, .5), (556, .5)):
        y = np.zeros_like(out)
        buf = np.concatenate([np.zeros(d), out])
        prev = np.zeros(len(out) + d)
        for i in range(len(out)):
            prev[i + d] = buf[i + d] + g * prev[i]
            y[i] = -g * prev[i + d] + prev[i]
        out = y
    return x * (1 - wet * 0.4) + out * wet


def drive(x, amount):
    return np.tanh(x * amount) / np.tanh(amount)


def trim(x, threshold=0.02, pad=0.03):
    idx = np.where(np.abs(x) > threshold * np.abs(x).max())[0]
    if len(idx) == 0:
        return x
    a, b = max(0, idx[0] - int(pad * SR)), min(len(x), idx[-1] + int(pad * SR))
    return x[a:b]


def fade(x, inn=0.005, out=0.25):
    x = x.copy()
    i, o = int(inn * SR), min(len(x), int(out * SR))
    x[:i] *= np.linspace(0, 1, i)
    x[-o:] *= np.linspace(1, 0, o) ** 2
    return x


def save(name, x, peak=0.89):
    x = x / (np.abs(x).max() + 1e-9) * peak
    path = os.path.join(out_dir, name + '.wav')
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())
    print(f'{name}.wav  {len(x) / SR:.2f} s')


def bleat(x, pitch, rasp, wet):
    """Balido de algo enorme: más grave y lento, una octava fantasma debajo, garganta rota y eco."""
    x = trim(x)
    low = resample(x, pitch)
    ghost = resample(x, pitch * 0.5)[:len(low)]
    ghost = np.pad(ghost, (0, len(low) - len(ghost)))
    y = low + 0.35 * lowpass(ghost, 900)
    noise = np.random.default_rng(7).standard_normal(len(y)) * np.abs(lowpass(np.abs(y), 30))
    y = drive(y + rasp * 0.25 * highpass(noise, 1500), 1 + rasp * 3)
    y = highpass(y, 70)
    return fade(reverb(y, wet), out=0.6)


def snort(x, pitch):
    x = trim(x)
    y = resample(x, pitch)
    y = drive(lowpass(y, 2600), 2.2)
    return fade(reverb(y, 0.25, size=0.8, tail=0.8), out=0.3)


def thump(length=0.9, f0=48.0):
    t = np.arange(int(length * SR)) / SR
    return np.sin(2 * np.pi * (f0 + 70 * np.exp(-t * 25)) * t) * np.exp(-t * 7)


def impact(x, pitch, sub, wet, size=0.9):
    x = trim(x, 0.05, 0.01)
    y = resample(x, pitch)
    y = drive(y, 2.5)
    t = thump()
    y = np.pad(y, (0, max(0, len(t) - len(y))))
    y[:len(t)] += sub * t
    return fade(reverb(y, wet, size=size, tail=1.2), out=0.4)


def loudest_hit(x, before=0.03, after=0.7):
    env = lowpass(np.abs(x), 60)
    i = int(np.argmax(env))
    return x[max(0, i - int(before * SR)): i + int(after * SR)]


files = {}
for path in glob.glob(os.path.join(src_dir, '**', '*.wav'), recursive=True):
    m = re.search(r'ID (\d+)', os.path.basename(path))
    if m:
        files[int(m.group(1))] = path
print('encontrados:', sorted(files))

made = []
bleats = [(1380, 'macho'), (1381, 'macho'), (279, ''), (280, '')]
# Cada grabación tiene sus dos huecos fijos: si falta una, no se pisan los balidos ya hechos de las demás.
for slot, (fid, kind) in enumerate(bleats):
    if fid not in files:
        continue
    x = load(files[fid])
    for j, (pitch, rasp, wet) in enumerate(((0.72, 0.5, 0.45), (0.60, 0.8, 0.55))):
        k = slot * 2 + j + 1
        save(f'cabrio_balido_{k}', bleat(x, pitch * (1.0 if kind else 0.9), rasp, wet))
if 1380 in files:
    # El aviso antes de ir a por alguien: el balido más grave y roto, largo.
    save('cabrio_aviso_grabado', bleat(load(files[1380]), 0.5, 1.0, 0.6))
r = 0
for fid in (286, 287):
    if fid in files:
        r += 1
        save(f'cabrio_resoplido_{r}', snort(load(files[fid]), 0.72))
g = 0
for fid in (2460, 2461):
    if fid in files:
        g += 1
        save(f'cabrio_embestida_{g}', impact(load(files[fid]), 0.62, 0.9, 0.35))
if 1389 in files:
    save('cabrio_golpe_puerta', impact(loudest_hit(load(files[1389])), 0.8, 0.7, 0.4, size=1.1))
