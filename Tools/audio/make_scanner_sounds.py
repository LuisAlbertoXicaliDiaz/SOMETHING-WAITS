"""Sonidos del escáner de muestras de Dirección (2026-12-22).

Una centrifugadora vieja y desequilibrada con algo vivo dentro (los cuatro, rehechos el 2026-12-31 a petición del usuario). Todo generado con código (numpy), sin grabaciones:
  escaner_arranque.wav     el vial roza la guía y asienta, la tapa cierra en dos tiempos, la junta traga aire y el rotor arranca
  escaner_centrifuga.wav   bucle de 4 s: rotor pesado y descompensado, aire, rodamientos picados y algo que empuja dentro
  escaner_chirrido.wav     el rodamiento se agarra: tirones de acero, gemido de chapa y golpes. Es el ruido que atrae a las criaturas
  escaner_fin.wav          el rotor se para con el freno rozando, salta el cierre, escapa el aire y suena una campanilla
Uso: python Tools/audio/make_scanner_sounds.py [carpeta de salida]
"""
import os, sys, wave
import numpy as np

SR = 44100
TAU = 2 * np.pi
OUT = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith('-') else os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Resources', 'Audio')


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


def modes(freqs, decays, gains, seconds, seed, strike=0.0004):
    """Un objeto golpeado: cada modo es una pareja casi igual (nada es redondo del todo) que late y se apaga a su ritmo."""
    r = np.random.default_rng(seed); t = times(seconds); x = np.zeros(len(t))
    for f, d, g in zip(freqs, decays, gains):
        for split in (-1, 1):
            x += g * 0.5 * np.sin(TAU * f * (1 + split * r.uniform(0.0008, 0.0035)) * t + r.uniform(0, TAU)) * np.exp(-t * d * r.uniform(0.9, 1.15))
    return x * (1 - np.exp(-t / strike))


# El tubo de cristal lleno de líquido: grave para ser cristal, y sujeto por la mano se apaga pronto.
GLASS = np.array([1480, 2310, 3890, 5270, 7120, 9400])
def glass(seed, hold, gain=1.0):
    r = np.random.default_rng(seed)
    return gain * modes(GLASS * r.uniform(0.985, 1.015), hold * np.array([1, 1.15, 1.5, 2.1, 2.9, 4]), [1, .7, .5, .35, .2, .1], 0.9, seed)


def latch(seed, body, hard=1.0):
    """Cierre de acero de verdad: el trinquete, la pieza que asienta un instante después y la chapa del mueble que responde."""
    t = times(0.8); n = len(t); r = np.random.default_rng(seed); x = np.zeros(n)
    steel = modes([612, 947, 1530, 2270, 3340, 4710], [38, 45, 60, 80, 110, 150], [1, .8, .7, .5, .35, .25], 0.5, seed)
    put(x, 0.000, 0.35 * steel); put(x, 0.017, 0.9 * hard * steel)
    put(x, 0.017, 0.8 * hard * band(int(0.05 * SR), 900, 7000, seed) * np.exp(-times(0.05) * 160))
    x += modes([body, body * 1.62, body * 2.71, body * 4.1], [13, 17, 24, 34], [1.5, .8, .45, .25], 0.8, seed + 1, 0.002) * hard
    return x


def room(x, seconds=0.7, wet=0.16, seed=77):
    """Laboratorio alicatado: primeros rebotes y una cola corta que pierde brillo."""
    n = int(seconds * SR); t = times(seconds); tail = np.zeros(n)
    for lo, hi, d in ((150, 900, 7), (900, 3000, 9.5), (3000, 8000, 15)): tail += band(n, lo, hi, seed + lo) * np.exp(-t * d)
    tail[:int(0.012 * SR)] = 0; tail /= np.sqrt((tail ** 2).sum())
    for at, g in ((0.013, .5), (0.021, .4), (0.034, .33)): tail[int(at * SR)] += g
    m = 1 << int(np.ceil(np.log2(len(x) + n)))
    return x + wet * np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(tail, m), m)[:len(x)]


def start():
    """El vial entra en la máquina (rehecho el 2026-12-31: «muy feo y genérico»). Se sigue con el oído lo que hacen las manos."""
    s = 3.2; t = times(s); n = len(t); out = np.zeros(n)
    # 0,00  el cristal tantea el borde de la ranura
    put(out, 0.02, glass(3, 26, 0.34)); put(out, 0.105, glass(4, 34, 0.18))
    # 0,16  baja rozando la guía de goma y metal: un roce que se agudiza según queda menos hueco, con el cristal cantando debajo
    d = times(0.34); m = len(d); u = d / 0.34
    grip = 0.55 + 0.45 * np.clip(band(m, 18, 70, 9), -1, 1)
    slide = band(m, 700, 2600, 8) * (1 - u) + band(m, 1600, 5200, 10) * u
    put(out, 0.16, slide * grip * np.sin(np.pi * u ** 0.8) ** 1.2 * 0.13 + np.sin(sweep(620 + 520 * u ** 2)) * np.sin(np.pi * u) ** 2 * 0.05)
    # 0,50  asienta en el fondo: golpe sordo, el cristal suena ya dentro de la máquina y el líquido se mueve
    put(out, 0.50, 0.95 * modes([96, 171, 288], [20, 26, 38], [1.4, .8, .4], 0.5, 12, 0.002)); put(out, 0.50, glass(5, 15, 0.42))
    for k, (at, f0) in enumerate(((0.57, 520), (0.64, 690), (0.69, 610))):
        b = times(0.07); put(out, at, np.sin(sweep(f0 * (1 + 1.1 * b / 0.07))) * np.sin(np.pi * b / 0.07) ** 2 * 0.07)
    # 0,86  la tapa cae y el cierre muerde en dos tiempos
    put(out, 0.86, latch(21, 118, 0.75)); put(out, 1.04, latch(25, 84, 1.15))
    # 1,12  la junta traga aire: silba hacia abajo y se cierra
    h = times(0.62); u = h / 0.62; k = len(h)
    air = band(k, 2600, 8200, 31) * (1 - u) ** 2 + band(k, 500, 2100, 32) * u * (1 - u) * 2.2
    put(out, 1.12, air * np.minimum(1, h / 0.012) * 0.17)
    # 1,66  salta el contactor y el rotor arranca con esfuerzo: tirón, vueltas desiguales y el silbido que sube
    put(out, 1.66, latch(41, 63, 0.8))
    u = np.clip((t - 1.68) / (s - 1.68), 0, 1)
    turn = 6 + 46.2 * u ** 1.4
    motor = drum(sweep(turn), turn, np.sin(TAU * 1.1 * t), 111) * np.clip((t - 1.68) / 0.12, 0, 1)
    out += motor * 1.05
    r = np.random.default_rng(60)
    for at in np.cumsum(1 / np.linspace(5, 13, 12)) + 1.80:  # el vial tiembla en su sitio, cada vez más seguido
        if at < s - 0.3: put(out, at, glass(int(at * 997), 60, r.uniform(0.05, 0.11)))
    out = np.tanh(room(out) * 1.05)
    return out * np.minimum(1, (s - t) / 0.4)


def boxed(x, peaks, top=3200):
    """Suena dentro del mueble de chapa: unas resonancias anchas y sin brillo por encima. Circular, para que el bucle no se corte."""
    F = np.fft.rfftfreq(len(x), 1 / SR)
    g = 0.22 + sum(a * np.exp(-((F - c) / w) ** 2) for c, w, a in peaks)
    return np.fft.irfft(np.fft.rfft(x) * g / (1 + (F / top) ** 4), len(x))


CABINET = ((62, 26, 1.0), (118, 34, 1.2), (236, 60, 0.75), (430, 110, 0.4), (960, 260, 0.28))


def drum(phase, turn, wobble, seed):
    """Un rotor pesado: el peso que da vueltas, los rodamientos picados, el aire que arrastra y, muy por debajo, el motor."""
    n = len(phase); r = np.random.default_rng(seed); w = turn / 58.0
    weight = sum(np.sin(k * phase + r.uniform(0, TAU)) * a for k, a in ((1, .60), (2, .50), (3, .42), (4, .30), (6, .22), (8, .15), (11, .08))) * (1 + 0.32 * wobble)
    balls = band(n, 260, 2100, seed + 1) * (0.5 + 0.5 * np.sin(3.25 * phase)) ** 3 * (0.55 + 0.45 * wobble)
    air = band(n, 140, 900, seed + 2) * (0.72 + 0.28 * np.sin(phase + 1.1)) + 0.35 * band(n, 900, 3600, seed + 3)
    coil = np.sin(12 * phase + 0.25 * np.sin(phase)) + 0.4 * np.sin(24 * phase)
    return boxed(weight * 0.50 * np.sqrt(w) + balls * 0.42 * w + air * 0.34 * w ** 1.6 + coil * 0.07 * w, CABINET)


def loop(seconds=4.0):
    """La centrifugadora girando. Todo da un número entero de vueltas en 4 s."""
    t = times(seconds); n = len(t)
    wobble = np.sin(TAU * 0.75 * t) + 0.35 * np.sin(TAU * 1.75 * t + 1.0)  # va descompensada: se acerca y se aleja
    x = drum(TAU * 58 * t + 0.5 * np.sin(TAU * 0.75 * t), np.full(n, 58.0), wobble, 111)
    r = np.random.default_rng(112)
    for i in range(9):  # el vial, suelto en su soporte: pocos golpes y apagados
        c = glass(120 + i, 85, r.uniform(0.02, 0.055)); at = (i + r.uniform(0.1, 0.9)) / 9 * seconds
        x[(int(at * SR) + np.arange(len(c))) % n] += c
    for at in (0.62, 2.66):  # y algo empuja desde dentro: dos golpes blandos, casi fuera del oído
        h = times(0.5); b = np.sin(TAU * 41 * h * (1 + 0.5 * np.exp(-h * 22))) * np.exp(-h * 11) * np.minimum(1, h * 120) + 0.22 * band(len(h), 80, 420, int(at * 90)) * np.exp(-h * 24)
        for d, a in ((0, 0.42), (0.31, 0.27)): x[(int((at + d) * SR) + np.arange(len(b))) % n] += b * a
    return x


def shriek():
    """El rodamiento se agarra: la chapa gime, el metal muerde a tirones y el rotor golpea el mueble antes de soltarse. Es lo que atrae a las criaturas."""
    s = 2.3; t = times(s); n = len(t); u = t / s; r = np.random.default_rng(131); out = np.zeros(n)
    # A tirones: el eje se pega y resbala cada vez más deprisa; cada tirón hace sonar el acero.
    at, k = 0.10, 0
    while at < 1.72:
        p = (at - 0.10) / 1.62; hard = np.sin(np.pi * min(1, p * 1.02)) ** 0.7
        steel = modes(np.array([388, 641, 1043, 1622, 2390, 3310]) * (1 + 0.10 * p) * r.uniform(0.992, 1.008), [24, 26, 32, 44, 60, 90], [.9, 1, .85, .6, .36, .18], 0.22, 140 + k % 7, 0.0012)
        put(out, at, steel * hard * r.uniform(0.10, 0.19)); at += (0.034 - 0.021 * np.sin(np.pi * p)) * r.uniform(0.8, 1.25); k += 1
    # El gemido largo de la chapa: dos voces casi a la vez, que tiemblan juntas y bajan al soltarse.
    slow = band(n, 0.8, 6, 132); f = 176 + 74 * np.sin(np.pi * np.clip(u * 1.12, 0, 1)) ** 1.3 + 3.2 * slow
    voice = sum(np.sin(q * sweep(f)) * a for q, a in ((1, .5), (2, .8), (3, 1.), (4, .7), (5, .5), (7, .3), (9, .16))) + 0.6 * sum(np.sin(q * sweep(f * 1.034)) * a for q, a in ((2, .7), (3, .8), (5, .4)))
    F = np.fft.rfftfreq(n, 1 / SR); throat = 0.12 + np.exp(-((F - 540) / 170) ** 2) + 0.75 * np.exp(-((F - 1120) / 240) ** 2) + 0.25 * np.exp(-((F - 2500) / 500) ** 2)
    voice = np.fft.irfft(np.fft.rfft(voice * (0.75 + 0.25 * np.clip(band(n, 14, 38, 133), -1, 1))) * throat, n)
    env = np.minimum(1, t / 0.30) ** 1.5 * np.clip((1.95 - t) / 0.55, 0, 1) ** 1.3
    out += voice * env * 0.17 + band(n, 1800, 5200, 134) * env * (0.5 + 0.5 * np.clip(slow, -1, 1)) * 0.035
    for at, g in ((0.03, 0.75), (1.62, 0.55), (1.76, 0.9), (1.93, 0.4)): put(out, at, latch(int(at * 100) + 150, 71, 0.7) * g)
    return np.tanh(room(out, 1.0, 0.24) * 1.15) * np.minimum(1, (s - t) / 0.3)


def finish():
    """Se corta el motor, el rotor se va parando con el freno rozando, el cierre salta, escapa el aire y suena la campanilla del temporizador."""
    s = 4.0; t = times(s); n = len(t); out = np.zeros(n); u = np.clip(t / 2.15, 0, 1)
    turn = 71 * (1 - u) ** 1.25 + 0.6; ph = sweep(turn)
    out += drum(ph, turn, np.sin(sweep(0.75 + 2.4 * u)), 161) * np.clip((1 - u) * 3.2, 0, 1) * 1.05
    put(out, 0.0, latch(162, 63, 0.55))  # se abre el contactor
    # La zapata roza una vez por vuelta: al final se oye cada vuelta por separado.
    rub = band(n, 500, 2600, 163) * (0.5 + 0.5 * np.sin(ph)) ** 4 + 0.5 * band(n, 2200, 5200, 164) * (0.5 + 0.5 * np.sin(ph + 0.6)) ** 8
    out += rub * np.clip((t - 0.25) / 0.3, 0, 1) * np.clip((2.12 - t) / 0.25, 0, 1) * (0.35 + 0.65 * u) * 0.12
    put(out, 2.16, 0.8 * modes([88, 152, 263], [16, 22, 34], [1.4, .8, .4], 0.6, 165, 0.002)); put(out, 2.18, glass(166, 20, 0.16))
    put(out, 2.52, latch(167, 96, 1.0))
    h = times(0.75); v = h / 0.75; put(out, 2.58, (band(len(h), 1900, 6800, 168) * (1 - v) ** 2.4 + 0.5 * band(len(h), 400, 1600, 169) * (1 - v) ** 1.5) * np.minimum(1, h / 0.008) * 0.12)
    for at, g in ((2.86, 0.55), (3.04, 0.36)):  # campanilla de cocina, vieja y algo rajada
        put(out, at, g * modes([1870, 1893, 3120, 4980, 7350], [4.2, 4.6, 7, 12, 20], [.6, .45, .35, .18, .08], 1.1, 170 + int(at * 10), 0.0008))
        put(out, at, g * 0.5 * band(int(0.02 * SR), 1200, 7000, 171) * np.exp(-times(0.02) * 260))
    return np.tanh(room(out, 0.9, 0.2)) * np.minimum(1, (s - t) / 0.45)


def save(name, x, peak):
    x = x - x.mean()
    if 'centrifuga' not in name:  # sin chasquido al empezar ni al acabar, y sin empuje continuo del altavoz
        F = np.fft.rfftfreq(len(x), 1 / SR); x = np.fft.irfft(np.fft.rfft(x) * (1 - np.exp(-(F / 24) ** 4)), len(x))
        x[:90] *= np.linspace(0, 1, 90); x[-1500:] *= np.linspace(1, 0, 1500)
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype('<i2').tobytes())
    print(f"{name}: {len(x) / SR:.2f} s, volumen medio {20 * np.log10(x.std()):.1f} dB, salto en el corte {abs(x[0] - x[-1]):.3f}")


if __name__ == '__main__':
    save('escaner_arranque', start(), 0.9)
    if '--solo-arranque' in sys.argv: sys.exit()
    save('escaner_centrifuga', loop(), 0.75)
    save('escaner_chirrido', shriek(), 0.9)
    save('escaner_fin', finish(), 0.85)
