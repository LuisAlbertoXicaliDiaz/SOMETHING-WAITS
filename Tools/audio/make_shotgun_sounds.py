"""Escopeta con grabaciones (Docs/AUDIO_SOURCES.md). Los originales están fuera del repositorio, en Downloads/Sonidos/Escopeta.
Solo el pitido de oídos se calcula. python Tools/audio/make_shotgun_sounds.py [carpeta de los originales]"""
import os, subprocess, sys
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "make_dart_sounds.py"), encoding="utf8").read()
exec(compile(src.split("# Disparo:")[0], "make_dart_sounds.py", "exec")); rng = np.random.default_rng(1231)
FROM = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser("~"), "Downloads", "Sonidos", "Escopeta")

def take(name, a=0., b=None, speed=1., fade=.02):
    """Trozo de una grabación, sin clics en los cortes; speed < 1 lo hace más grave y pesado."""
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(FROM, name), "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, "<f4").astype(float); x = x[int(a * SR): int(b * SR) if b else None]
    if speed != 1.: x = np.interp(np.arange(0, len(x) - 1, speed), np.arange(len(x)), x)
    n = int(fade * SR); x[:60] *= np.linspace(0, 1, 60); x[-n:] *= np.linspace(1, 0, n); return x

def hall(x, wet, long, dark):
    """Eco de pasillo largo: primeros rebotes y una cola que se va quedando sorda."""
    n = int(long * 4 * SR); t = np.arange(n) / SR; ir = noise(n, 90, dark) * np.exp(-t / long)
    for at, g in ((.019, .9), (.034, .7), (.057, .55), (.083, .4), (.121, .3)): ir[int(at * SR)] += g * 9
    ir[: int(.012 * SR)] = 0; N = len(x) + n; y = np.fft.irfft(np.fft.rfft(x, N) * np.fft.rfft(ir, N), N)[: len(x)]; return x + y / np.abs(y).max() * np.abs(x).max() * wet

# Disparo: una Benelli Nova del calibre 12 (elegido por el usuario entre cuatro, 2026-12-31). De cerca, el golpe; la misma más lenta y sorda, el cuerpo;
# a media distancia, el retumbe. Detrás, el eco del edificio.
def low(x, hz): X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(X / (1 + (f / hz) ** 4), len(x))
def squash(x, k):
    """Sube lo que queda detrás del golpe sin tocar el golpe."""
    n = int(.03 * SR); e = np.sqrt(np.convolve(x ** 2, np.ones(n) / n, "same")); e = np.maximum(e / e.max(), .004); t = np.arange(len(x)) / SR; return x * e ** (-k * np.exp(-(t / .55) ** 2))
def clean(x): t = np.arange(len(x)) / SR; return x / np.abs(x).max() * np.where(t > .6, np.exp(-(t - .6) / .22), 1.)   # fuera la corredera del tirador
NOVA, NEAR, MID = "firearm_library/Prepared SFX Library/Nova/", 0.42718, 3.70434
x = silence(2.6); put(x, 0, clean(take(NOVA + "O_21P.wav", NEAR, NEAR + 1.304, .86)), 1.)
body = low(take(NOVA + "O_21P.wav", NEAR, NEAR + .804, .43), 190); put(x, .001, body / np.abs(body).max(), 1.1)
put(x, .006, clean(take(NOVA + "O_17P.wav", MID, MID + 2.004, .86)), .9)
x = squash(x, .62); x += 1.6 * (x - low(x, 2200)); keep, rng = rng, np.random.default_rng(1231)
for s in (.40, .40, .55): noise(int(s * 4 * SR), 90, 2600)   # el mismo eco, al azar, del que escuchó el usuario
save("escopeta_disparo", hall(x, .34, .40, 2600), 4.); rng = keep; noise(int(1.6 * SR), 90, 2600)

CHAMBER, RACK, FIRST, NEXT = ("recarga/%s.mp3" % n for n in ("Shell in Chamber", "Rack", "First Shell", "Subsequent Shells"))
x = silence(.35); put(x, 0, take(NEXT, .675, .765), 1.); save("escopeta_vacia", room(x, .12), 1.2)

# Abrir: el cierre se suelta y los cañones bajan hasta el tope.
x = silence(.9); put(x, .04, take(RACK, .615, .80, .88), 1.); save("escopeta_abre", room(x, .14), 1.2)

# Dos cartuchos, uno por cañón: roce y golpe al entrar.
x = silence(.75)
for at, a, b in ((.0, .495, .64), (.23, .685, .86)): put(x, at, take(FIRST, .66, .775, 1.1), .5); put(x, at + .085, take(CHAMBER, a, b), 1.)
save("escopeta_carga", room(x, .12), 1.2)

# Cerrar: el golpe de acero.
x = silence(.8); put(x, .055, take(CHAMBER, 1.06, 1.5, .92), 1.); save("escopeta_cierra", room(x, .18), 1.4)

# Vaina: el toque suelto de un cartucho, que rebota cada vez más bajo.
x = silence(.9); at, gap, g = 0., .16, 1.
for _ in range(5): put(x, at, take(CHAMBER, .505, .56, rng.uniform(1.25, 1.5), .03), g); at += gap; gap *= .62; g *= .6
save("escopeta_vaina", room(x, .18), 1.1)

# A quien lo recibe: los oídos le pitan y todo queda lejos.
n = int(3.4 * SR); t = np.arange(n) / SR; x = (np.sin(2 * np.pi * 3870 * t) + .5 * np.sin(2 * np.pi * 5230 * t)) * np.minimum(1, t / .05) * np.exp(-t / 1.05); x += thump(90, 30, .05, .25, 3.4) * 2.2; save("escopeta_pitido", x, .8)
