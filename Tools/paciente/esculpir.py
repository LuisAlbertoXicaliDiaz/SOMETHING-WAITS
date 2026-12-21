"""La Paciente (criatura del nivel 2): prueba de cabeza, cuello y mano asomando por una puerta.
Uso: python esculpir.py <archivo .bin>; luego Unity: PatientBust.Shoot lo monta y lo fotografía. Medidas en cm: x derecha, f hacia delante, z arriba."""
import os, sys, math, time
import struct
from concurrent.futures import ThreadPoolExecutor
import numpy as np
OUT = sys.argv[1]; DRAFT = float(sys.argv[2]) if len(sys.argv) > 2 else 1.  # 1.4 = borrador rápido
rng = np.random.default_rng(9)
A = lambda *v: np.array(v, np.float32)

# ---------- volúmenes ----------
def su(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * .25
def ss(a, b, k): return -su(-a, b, k)             # a menos b
class Pts(list):
    """Puntos de un bloque pequeño, con su centro y radio: las piezas lejanas se descartan sin calcularlas."""
    c = None; r = 0.
def far(P, a, b, size):
    if getattr(P, 'c', None) is None: return None
    a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; L = d @ d
    h = min(max((P.c - a) @ d / L, 0), 1) if L > 0 else 0
    g = np.linalg.norm(P.c - a - h*d) - P.r - size
    return np.float32(g) if g > 4.5 else None
def ell(P, c, r):
    g = far(P, c, c, max(r))
    if g is not None: return g
    q = [(P[i] - c[i]) / r[i] for i in range(3)]
    n = np.sqrt(q[0]**2 + q[1]**2 + q[2]**2)
    return (n - 1) * min(r)
def sph(P, c, r):
    g = far(P, c, c, r)
    return g if g is not None else np.sqrt(sum((P[i] - c[i])**2 for i in range(3))) - r
def cap(P, a, b, r0, r1=None):
    r1 = r0 if r1 is None else r1
    g = far(P, a, b, max(r0, r1))
    if g is not None: return g
    a, b = np.asarray(a, np.float32), np.asarray(b, np.float32); d = b - a
    h = np.clip(sum((P[i] - a[i]) * d[i] for i in range(3)) / float(d @ d), 0, 1)
    return np.sqrt(sum((P[i] - a[i] - h * d[i])**2 for i in range(3))) - (r0 + (r1 - r0) * h)
def curve(pts, n=10):                               # Catmull-Rom
    p = np.array([pts[0], *pts, pts[-1]], np.float32); o = []
    for i in range(1, len(p) - 2):
        for t in np.linspace(0, 1, n, endpoint=False):
            o.append(.5 * ((2*p[i]) + (p[i+1]-p[i-1])*t + (2*p[i-1]-5*p[i]+4*p[i+1]-p[i+2])*t*t + (3*p[i]-p[i-1]-3*p[i+1]+p[i+2])*t**3))
    return np.array(o + [p[-2]], np.float32)
def chain(P, pts, r0, r1=None, n=5):
    c = curve(pts, n); r1 = r0 if r1 is None else r1; m = len(c) - 1; d = None
    for i in range(m):
        e = cap(P, c[i], c[i+1], r0 + (r1-r0)*i/m, r0 + (r1-r0)*(i+1)/m); d = e if d is None else np.minimum(d, e)
    return d
def wob(P, s, seed=0.):                             # irregularidad barata
    x, y, z = (P[i] * s for i in range(3))
    return (np.sin(x + 1.7*np.sin(y*.9 + seed) + seed) * np.sin(y*1.3 + 1.3*np.sin(z*.8)) + .5*np.sin(2.3*z + 2*np.sin(x*1.1 + seed)) * np.sin(1.9*x + y)) * .6

# ---------- cabeza ----------
MX, MF, MZ, MC = 7.5, 8.6, 7.6, A(0, 0, -3.9)
def surf(x, z):                                     # f de la cara ovalada en (x, z)
    a = 1 - (x/MX)**2 - ((z-MC[2])/MZ)**2; b = 1 - (x/7.7)**2 - ((z-3.6)/7.2)**2
    return max(MF*math.sqrt(max(a, 0)), -1.6 + 9.2*math.sqrt(max(b, 0)))
SCAR = [(-6.3, 4.4), (-4.7, 7.0), (-1.8, 8.5), (1.6, 8.6), (4.5, 7.1), (6.2, 4.5)]   # le abrieron el cráneo
def line(P, pts, rad): return chain(P, [(x, surf(x, z) + .02, z) for x, z in pts], rad)
def mouth(P):
    """Boca: ángulo normalizado u, centro vertical, semialtura y radio relativo a la superficie."""
    x, f = P[0] / MX, (P[1] - MC[1]) / MF
    t = np.arctan2(x, f); u = t / 1.22
    au = np.minimum(np.abs(u), 1.6)
    zc = -6.6 + .75 * au**2 - 2.5 * np.minimum(au, 1.15)**4 + .25 * u
    h = .88 * np.clip(1 - np.minimum(au, 1)**2.8, 0, 1) + .05
    rho = np.sqrt(x*x + f*f)
    rs = np.sqrt(np.clip(1 - ((P[2] - MC[2]) / MZ)**2, .05, 1))
    return u, zc, h, (rho - rs) * 7.9
EYE = [A(-3.3, 5.25, .95), A(3.3, 5.2, .85)]; ER = [1.50, 1.44]
def head(P):
    if P.c is not None and np.linalg.norm(P.c - A(0, 0, -2)) - P.r > 24: return np.float32(8)
    d = ell(P, (0, -1.6, 3.6), (7.7, 9.2, 7.2))                 # un óvalo ancho y liso, sin barbilla marcada
    d = su(d, ell(P, MC, (MX, MF, MZ)), 4)
    for s in (-1, 1): d = su(d, line(P, [(s*.9, 5.3), (s*2.5, 4.2), (s*4.5, 2.6), (s*6.0, .5)], .62), 1.0)
    d = su(d, ell(P, (0, 4.9, -10.3), (2.4, 1.2, .9)), 2.2)
    for s in (-1, 1):
        d = su(d, ell(P, (s*5.1, 4.7, -1.5), (1.6, 1.9, .9)), 1.3)
        d = ss(d, sph(P, (s*9.6, 2.6, 3.6), 2.6), 2.2)
    for i, e in enumerate(EYE):
        s = -1 if i == 0 else 1
        d = ss(d, ell(P, (s*3.4, 7.6, .85), (2.45, 2.8, 2.15)), 1.0)
        droop = (P[2] - e[2]) - (.62 - .58*s*(P[0] - e[0]))      # el párpado cae hacia fuera
        lid = ss(sph(P, e, ER[i] + .17), np.maximum(droop, ell(P, e + A(0, 2.0, .05), (1.50 - .06*i, 2.6, 1.24 - .10*i))), .2)
        d = su(d, lid, .55)
        for k, r in enumerate((2.75, 3.35, 3.95)):            # bolsas y arrugas del párpado
            q = [e + A(math.sin(a)*r*s*.95, 1.15 - .28*k - .9*abs(math.sin(a))**2, -math.cos(a)*r*.82) for a in np.linspace(-.9, 1.25, 5)]
            d = ss(d, chain(P, q, .10), .5)
    # nariz pequeña
    d = su(d, cap(P, (0, 6.9, 1.4), (.2, 9.5, -2.3), .42, .58), .7)
    for s in (-1, 1):
        d = su(d, sph(P, (s*.72 + .2, 9.0, -2.6), .48), .4)
        d = ss(d, ell(P, (s*.50 + .2, 9.5, -3.05), (.28, .9, .38)), .18)
        for w in range(4):                                     # pliegues que rodean la boca
            d = ss(d, line(P, [(s*(1.5+.5*w), -2.6+.35*w), (s*(3.5+.35*w), -3.1+.45*w), (s*(5.5+.2*w), -3.4+.4*w), (s*(6.7+.1*w), -4.6+.3*w), (s*(6.85+.1*w), -6.2)], .15-.02*w), .6)
            d = ss(d, line(P, [(s*(6.7-.2*w), -6.1-.5*w), (s*(5.3-.3*w), -8.2-.45*w), (s*2.6, -9.4-.4*w)], .11), .5)
            a = -.75 + .45*w                                   # patas de gallo
            d = ss(d, line(P, [(s*(5.1), .9+.9*a), (s*(6.0), .9+1.7*a), (s*(6.8), .7+2.6*a)], .08), .4)
    for k in range(14):                                        # labios agrietados
        x = -4.6 + .7*k; d = ss(d, line(P, [(x, -4.7+.03*x*x), (x*1.04+.1, -3.7+.03*x*x)], .05), .25)
    for k in range(4):                                         # frente arqueada por la angustia
        z = 5.5 + .8*k; d = ss(d, line(P, [(-4.6+.4*k, z-1.5), (-2.4, z-.35), (0, z+.25), (2.4, z-.4), (4.6-.4*k, z-1.5)], .09), .55)
    d = su(d, line(P, SCAR, .10), .35); d = ss(d, line(P, SCAR, .05), .12)
    TEAR = [(6.2, 3.0, -8.0), (6.8, 2.2, -6.8), (7.1, 1.7, -5.2)]
    for s in (-1, 1): d = ss(d, chain(P, [(s*a, b, c_) for a, b, c_ in TEAR], .20, .06), .3)
    # orejas
    for s in (-1, 1):
        ear = ell(P, (s*7.7, -1.4, -.9), (.8, 1.8, 2.5)); ear = ss(ear, ell(P, (s*8.7, -.9, -.6), (.55, 1.0, 1.6)), .3)
        d = su(d, ear, .6)
    # cicatriz cosida en el cráneo
    u, zc, h, dr = mouth(P)
    dz = np.abs(P[2] - zc)
    over = np.maximum(np.abs(u) - 1, 0) * 6
    lip = np.sqrt((dz - h - .22)**2 + (dr + .12)**2 + over**2) - .50 - .05*np.sin(P[0]*5.3)*np.sin(P[0]*2.1 + 1)
    d = su(d, lip, .55)
    cut = np.maximum(np.maximum(dz - h, over - .05), -(dr + 2.6))
    d = ss(d, cut, .28)
    return d + .08 * wob(P, 1.15) + .05 * wob(P, 2.9, 2.)

# ---------- pose: asoma por la izquierda, cuello largo, cabeza torcida ----------
def rot(roll, yaw, pitch):
    r, y, p = map(math.radians, (roll, yaw, pitch)); c, s = math.cos, math.sin
    R = np.array([[c(r), 0, s(r)], [0, 1, 0], [-s(r), 0, c(r)]])
    Y = np.array([[c(y), s(y), 0], [-s(y), c(y), 0], [0, 0, 1]])
    X = np.array([[1, 0, 0], [0, c(p), s(p)], [0, -s(p), c(p)]])
    return (R @ Y @ X).astype(np.float32)
HP, HR = A(5, 7, 0), rot(25, -9, 8)
W = lambda *v: HR @ A(*v) + HP                       # cabeza -> mundo
def local(P):
    q = [P[i] - HP[i] for i in range(3)]
    o = Pts(sum(HR[j, i] * q[j] for j in range(3)) for i in range(3))
    if getattr(P, 'c', None) is not None: o.c = HR.T @ (P.c - HP); o.r = P.r
    return o
BASE = A(-7, -17, -33)
def body(P):
    d = chain(P, [W(0, -3.5, -5), W(0, -4.5, -13), (-4, -9, -24), BASE], 3.1, 3.4)
    for s in (-1, 1):
        d = su(d, chain(P, [W(s*6.2, -1.8, -6), W(s*5.4, -1.2, -14), BASE + A(s*4.6, 5.5, 9), BASE + A(s*1.7, 6.2, 1)], .95, .8), .9)
    for k, x in enumerate(np.linspace(-5.6, 5.6, 11)):          # tendones que cuelgan de la mandíbula
        j = 1 - abs(x) / 7
        d = su(d, chain(P, [W(x, 1.4 + 3.0*j, -9.2 - .8*j), W(x*.92, -.1 + 2.0*j, -14), BASE + A(x*.85, 4.6 + 1.1*j, 10), BASE + A(x*.8 + math.sin(k*2.1), 5.2, 1.5)], .58 + .14*math.sin(k*1.7)), .5)
    d = su(d, chain(P, [W(0, .2, -14), BASE + A(.2, 4.4, 12), BASE + A(.3, 4.8, 2)], 1.1), .9)
    for t in np.linspace(.15, .85, 9):
        c = W(0, .5, -15) * (1 - t) + (BASE + A(.2, 5.0, 3)) * t; d = su(d, sph(P, c, .85), 1.4)
    d = su(d, ell(P, BASE + A(0, -2, -15), (14.5, 8.5, 15)), 4)
    for s in (-1, 1):
        d = su(d, chain(P, [BASE + A(s*1.6, 5.6, -.6), BASE + A(s*8, 4.6, 1.2), BASE + A(s*17, -1, 1.8)], 1.0), 1.2)
        d = su(d, sph(P, BASE + A(s*18, -3, -1.5), 4.2), 3)
        d = su(d, chain(P, [BASE + A(0, -4, 11), BASE + A(s*9, -4, 4), BASE + A(s*17, -3, 2)], 2.2), 3)
        d = ss(d, sph(P, BASE + A(s*7, 5.0, 4.4), 2.6), 2)     # huecos sobre la clavícula
        for k in range(6):
            d = su(d, chain(P, [BASE + A(s*1.3, 7.0, -4.5 - 3.4*k), BASE + A(s*8, 5.6, -4 - 3.6*k), BASE + A(s*14, -1, -6 - 3.2*k)], .62), .9)
    return d
def skin_sdf(P): return su(head(local(P)), body(P) + .06*wob(P, .9, 1.), 1.3)

def evaluate(fn, pts, size=3.2):
    """Calcula fn en puntos sueltos agrupándolos en bloques, en seis hilos."""
    pts = np.asarray(pts, np.float32); key = np.floor(pts/size).astype(np.int64); key -= key.min(0); m = key.max(0) + 1
    k = key[:, 0]*m[1]*m[2] + key[:, 1]*m[2] + key[:, 2]; order = np.argsort(k, kind='stable'); parts = np.split(order, np.flatnonzero(np.diff(k[order])) + 1)
    out = np.empty(len(pts), np.float32)
    def job(ix):
        q = pts[ix]; P = Pts(q[:, i] for i in range(3)); lo, hi = q.min(0), q.max(0); P.c = (lo+hi)/2; P.r = float(np.linalg.norm(hi-lo))/2; out[ix] = fn(P)
    with ThreadPoolExecutor(6) as ex: list(ex.map(job, parts))
    return out
def mesh_from(fn, lo, hi, res, name):
    res *= DRAFT
    if name == 'Mano':                                          # caché: se invalida si cambian la función, los dedos o la resolución
        import hashlib; src = open(__file__, encoding='utf-8').read(); src = src[src.index('JX, JF ='):src.index('ho, hv =')]
        ck = f"{OUT}.mano_{hashlib.md5((src + repr((lo, hi, res))).encode()).hexdigest()[:10]}.npz"
        if os.path.exists(ck): z = np.load(ck); return add(name, z['v'], z['q'])
    n = [int((hi[i] - lo[i]) / res) for i in range(3)]
    ax = [np.linspace(lo[i], lo[i] + res*(n[i]-1), n[i], dtype=np.float32) for i in range(3)]
    B = 16; m = [(k+B-1)//B for k in n]; cen = np.stack(np.meshgrid(*[lo[i] + res*(np.arange(m[i])*B + B/2) for i in range(3)], indexing='ij'), -1).reshape(-1, 3)
    coarse = evaluate(fn, cen, 13.); near = np.abs(coarse) < res*B*.87 + .7
    vol = np.repeat(np.repeat(np.repeat(np.sign(coarse).reshape(m)*3, B, 0), B, 1), B, 2)[:n[0], :n[1], :n[2]].astype(np.float32).copy()
    msk = np.repeat(np.repeat(np.repeat(near.reshape(m), B, 0), B, 1), B, 2)[:n[0], :n[1], :n[2]]; I = np.argwhere(msk)
    vol[tuple(I.T)] = evaluate(fn, I*res + np.array(lo), res*B); log(f'{name}: {len(I)/1e6:.1f} M puntos')
    v, q = nets(vol); v = v * res + np.array(lo)
    if name == 'Mano': np.savez(ck, v=v, q=q)
    return add(name, v, q)
def nets(vol):
    """Superficie suave (surface nets): un vértice por celda cruzada y un cuadrado por arista cruzada."""
    neg = (vol < 0).astype(np.uint8); n = np.array(vol.shape) - 1
    off = [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]
    cnt = sum(neg[o[0]:n[0]+o[0], o[1]:n[1]+o[1], o[2]:n[2]+o[2]] for o in off)
    I = np.argwhere((cnt > 0) & (cnt < 8)); idx = np.full(n, -1, np.int32); idx[tuple(I.T)] = np.arange(len(I))
    val = [vol[I[:, 0]+o[0], I[:, 1]+o[1], I[:, 2]+o[2]] for o in off]; acc = np.zeros((len(I), 3)); num = np.zeros(len(I))
    for a in range(8):
        for b in range(a+1, 8):
            if sum(x != y for x, y in zip(off[a], off[b])) != 1: continue
            m = (val[a] < 0) != (val[b] < 0); t = np.where(m, val[a] / np.where(m, val[a]-val[b], 1), 0)
            acc += np.where(m[:, None], np.array(off[a]) + t[:, None]*(np.array(off[b])-np.array(off[a])), 0); num += m
    Q = []
    for ax in range(3):
        u, w = [(1, 2), (2, 0), (0, 1)][ax]; sl0 = [slice(1, n[i]) for i in range(3)]; sl0[ax] = slice(0, n[ax]); sl1 = list(sl0); sl1[ax] = slice(1, n[ax]+1)
        a, b = neg[tuple(sl0)], neg[tuple(sl1)]; E = np.argwhere(a != b); fl = a[tuple(E.T)] == 1; base = E.copy(); base[:, u] += 1; base[:, w] += 1
        c = []
        for du, dw in ((-1, -1), (0, -1), (0, 0), (-1, 0)): e = base.copy(); e[:, u] += du; e[:, w] += dw; c.append(idx[tuple(e.T)])
        q = np.stack(c, 1); q[~fl] = q[~fl][:, ::-1]; Q.append(q)
    return I + acc/num[:, None], np.concatenate(Q)
MESHES = []
def add(name, v, faces):
    v = np.asarray(v, float); f = np.asarray(faces); t = np.concatenate([f[:, [0, 1, 2]], f[:, [0, 2, 3]]]) if f.shape[1] == 4 else f
    w = np.stack([v[:, 0], v[:, 2], -v[:, 1]], 1) * .01           # cm -> metros de Unity
    c = w - w.mean(0)
    if np.einsum('ij,ij->i', c[t[:, 0]], np.cross(c[t[:, 1]], c[t[:, 2]])).sum() < 0: t = t[:, ::-1]
    o = {'name': name, 'v': w, 't': t, 'mat': '', 'c': None}; MESHES.append(o); return o, v
def normals(o, v):                                               # en cm, hacia fuera
    e = np.cross(o['v'][o['t'][:, 1]]-o['v'][o['t'][:, 0]], o['v'][o['t'][:, 2]]-o['v'][o['t'][:, 0]]); n = np.zeros_like(o['v'])
    for i in range(3): np.add.at(n, o['t'][:, i], e)
    n /= np.linalg.norm(n, axis=1)[:, None] + 1e-12; return np.stack([n[:, 0], -n[:, 2], n[:, 1]], 1)
def cavity(fn, o, v):
    """Oscurece pliegues y huecos midiendo cuánto se aleja la superficie al salir de ella."""
    n = normals(o, v); a = np.ones(len(v))
    for d, w in ((.35, .75), (1.1, .6), (3., .6)):
        q = v + n*d; a *= 1 - w*(1 - np.clip(evaluate(fn, q)/d, 0, 1))
    return a
def color(o, rgb): o['c'] = np.clip(rgb, 0, 1)
def paint(o, m): o['mat'] = m
T0 = time.time(); log = lambda s: print(f'[{time.time()-T0:5.1f}s] {s}', flush=True)
SKIN, TOOTH, GUM, EYEM, NAIL, HAIR, CLOTH = 'Piel', 'Diente', 'Encia', 'Ojo', 'Una', 'Pelo', 'Bata'

# ---------- cabeza + cuello + pecho ----------
obj, v = mesh_from(skin_sdf, (-30, -30, -58), (22, 20, 19), .2, 'Piel'); log(f'piel {len(v)} vertices')
sm = lambda e0, e1, x: (lambda t: t*t*(3-2*t))(np.clip((x-e0)/(e1-e0), 0, 1))
def mix(c, t, w): return c*(1-w[:, None]) + np.array(t)*w[:, None]
PV = Pts(v[:, i].astype(np.float32) for i in range(3)); L = local(PV); inhead = sm(-17, -12, L[2])
c = np.tile(np.array([[.41, .325, .27]]), (len(v), 1))
c = mix(c, (.28, .12, .105), .75*sm(-.1, .9, wob(PV, .33, 4.))); c = mix(c, (.19, .215, .18), .7*sm(.1, .9, wob(PV, .21, 7.)))
vn = np.abs(wob(PV, .62, 21.)); c = mix(c, (.075, .05, .085), .6*(1-sm(.0, .075, vn))*sm(-.4, .5, wob(PV, .17, 3.)))
u, zc, h, dr = mouth(L); dl = np.sqrt(np.maximum(np.abs(L[2]-zc)-h, 0)**2 + (np.maximum(np.abs(u)-1, 0)*7)**2)
front = sm(0, 2.5, L[1]) * inhead
c = mix(c, (.25, .075, .065), .75*(1-sm(.3, 2.3, dl))*front); c = mix(c, (.29, .085, .08), .9*(1-sm(.15, .7, dl))*front)
for i, e in enumerate(EYE):
    de = np.sqrt((L[0]-e[0])**2 + ((L[1]-e[1])*.6)**2 + (L[2]-e[2])**2)
    c = mix(c, (.07, .02, .02), .9*(1-sm(1.8, 3.6, de))*front); c = mix(c, (.17, .022, .02), .9*(1-sm(1.55, 1.85, de))*front)
    run = np.zeros(len(v))                                      # regueros oscuros que bajan de los ojos
    for k in range(4):
        x0 = e[0] - .9 + .6*k + .25*np.sin(L[2]*.9 + k*2); run = np.maximum(run, (1-sm(.08, .26, np.abs(L[0]-x0)))*sm(-5.-1.6*((k*3+i) % 4), -3.5-1.2*((k*3+i) % 4), L[2])*(1-sm(-1.2, -.4, L[2])))
    c = mix(c, (.07, .02, .02), .4*run*front)
for s in (-1, 1):
    q = curve([(s*6.2, 3.0, -8.0), (s*6.8, 2.2, -6.8), (s*7.1, 1.7, -5.2)], 6); dm = np.min([np.sqrt(sum((L[j]-p[j])**2 for j in range(3))) for p in q], 0)
    c = mix(c, (.20, .035, .03), .8*(1-sm(.2, .9, dm)))
inner = (dr < -.55) & (np.abs(L[2]-zc) < h+.5) & (np.abs(u) < 1.06) & (L[1] > 0); c[inner] = (.035, .006, .006)
cv = cavity(skin_sdf, obj, v); c = c * (cv[:, None] ** np.array([.75, 1.1, 1.15])); c = mix(c, (.20, .13, .10), .6*sm(.25, 1., wob(PV, .75, 11.))*(1-.5*inhead))
sc_ = curve([(x, surf(x, z), z) for x, z in SCAR], 8); ds = np.full(len(v), 9.)
for q_ in sc_: ds = np.minimum(ds, np.sqrt(sum((L[j]-q_[j])**2 for j in range(3))))
c = mix(c, (.30, .07, .06), .7*(1-sm(.15, 1.1, ds))); c = mix(c, (.07, .012, .012), .9*(1-sm(.05, .3, ds)))
for s in (-1, 1):                                                # quemaduras de electrodos en las sienes
    b_ = (s*5.9, surf(s*5.9, 3.0), 3.0); dq = np.sqrt(sum((L[j]-b_[j])**2 for j in range(3)))
    c = mix(c, (.10, .03, .025), .8*(1-sm(.9, 1.5, dq))); c = mix(c, (.36, .17, .13), .8*(1-sm(.3, .75, dq)))
from PIL import Image, ImageDraw, ImageFont                      # número de sujeto tatuado en el cuello
im = Image.new('L', (200, 140)); ImageDraw.Draw(im).text((100, 70), '09', 255, ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 130), anchor='mm')
tk = np.asarray(im, float)/255; nn = normals(obj, v); ca, sa = math.cos(.40), math.sin(.40); X_, Z_ = v[:, 0]+1.2, v[:, 2]+18.5
tu, tw = X_*ca - Z_*sa, X_*sa + Z_*ca; iu, iw = np.clip((tu/6.4+.5)*200, 0, 199).astype(int), np.clip((.5-tw/4.5)*140, 0, 139).astype(int)
c = mix(c, (.035, .045, .06), .78*tk[iw, iu]*(nn[:, 1] > .1)*(np.abs(tu) < 3.1)*(np.abs(tw) < 2.2))
wet = np.zeros(len(v))                                           # lágrimas: piel mojada y enrojecida
for i, e in enumerate(EYE):
    for dx, L_, w_ in ((-.6, 4.2, .17), (.3, 7.5, .24), (1.0, 3.0, .15)):
        zz = L[2] - e[2]; xs = e[0] + dx + .20*np.sin(zz*1.3 + i*2 + dx) + .05*dx*zz
        wet = np.maximum(wet, (1-sm(w_*.7, w_*1.3, np.abs(L[0]-xs)))*(1-sm(-1.2, -.9, zz))*sm(-1.-L_, -.7-L_, zz)*(L[1] > 1)*inhead)
    de = np.sqrt((L[0]-e[0])**2 + ((L[1]-e[1])*.6)**2 + (L[2]-e[2])**2); wet = np.maximum(wet, .8*(1-sm(1.6, 2.1, de))*front)
c = mix(c, (.20, .085, .07), .55*wet); obj['w'] = wet
color(obj, c); paint(obj, SKIN)

# ---------- dientes y encías ----------
def superq(c, r, R, n=3.2, seg=14):
    vs, fs = [], []
    for i in range(seg+1):
        a = -math.pi/2 + math.pi*i/seg
        for j in range(seg*2):
            b = math.pi*j/seg; f = lambda w: math.copysign(abs(w)**(2/n), w)
            vs.append(c + R @ (np.array([f(math.cos(a))*f(math.cos(b)), f(math.cos(a))*f(math.sin(b)), f(math.sin(a))]) * r))
    m = seg*2
    for i in range(seg):
        for j in range(m): fs.append((i*m+j, i*m+(j+1) % m, (i+1)*m+(j+1) % m, (i+1)*m+j))
    return vs, fs
tv, tf, gv, gf, tc = [], [], [], [], []
def rail(uu, dz, inset):
    t = uu*1.22; zc = -6.6 + .75*abs(uu)**2 - 2.5*abs(uu)**4 + .25*uu; z = zc + dz
    rs = math.sqrt(max(.05, 1-((z-MC[2])/MZ)**2)) - inset
    return np.array([MX*rs*math.sin(t), MC[1]+MF*rs*math.cos(t), z]), t
for upper in (1, -1):
    uu = -.93
    while uu < .93:
        wdt = (.56 if upper > 0 else .45) * (1.15 if abs(uu) < .16 and upper > 0 else 1) * rng.uniform(.86, 1.12); du = wdt*1.95/(1.22*7.4)
        um = uu + du/2; uu += du
        if upper < 0 and .28 < um < .36: continue              # le falta uno
        hh = .88*(1-min(abs(um), 1)**2.8) + .05; ln = (hh*.42 + .17) * rng.uniform(.88, 1.08)
        p, t = rail(um, upper*(hh - ln + .34), .135 + rng.uniform(-.012, .012))
        a = -t + rng.uniform(-.14, .14); b = rng.uniform(-.09, .09)
        R = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]]) @ np.array([[math.cos(b), 0, math.sin(b)], [0, 1, 0], [-math.sin(b), 0, math.cos(b)]])
        vs, fs = superq(p, np.array([wdt*.86, .34, ln]), R)
        lv = (np.array(vs)-p) @ R; tip = sm(-.3, 1., -lv[:, 2]*upper/ln); rot_ = rng.random() < .12      # puntas astilladas y raíces al aire
        lv[:, 0] *= (1 - (rng.uniform(.45, .8) if rot_ else rng.uniform(0, .2))*tip) * (1 - .25*(1-sm(-1., .1, -lv[:, 2]*upper/ln)))
        lv[:, 2] += lv[:, 0]*rng.uniform(-.45, .45)*tip + .07*np.sin(lv[:, 0]*17 + um*40)*tip
        vs = list(lv @ R.T + p); o0 = len(tv); tv += vs; tf += [tuple(k+o0 for k in f) for f in fs]
        e = np.clip((np.array(vs)[:, 2]-p[2])*upper/ln, -1, 1); y = rng.uniform(.42, .95)
        tc.append(mix(np.tile([[.37*y, .28*y, .15*y]], (len(vs), 1)), (.13, .055, .025), .95*sm(-.25, .9, e)))
        if abs(um) > .8: continue
        g, t2 = rail(um, upper*(hh + .12), .13); vs, fs = superq(g, np.array([wdt*1.25, .46, .60]), R, 2.2); o0 = len(gv); gv += vs; gf += [tuple(k+o0 for k in f) for f in fs]
for nm, vv, ff, m, col in (('Dientes', tv, tf, TOOTH, np.concatenate(tc)), ('Encias', gv, gf, GUM, np.tile([[.17, .035, .03]], (len(gv), 1)))):
    o, _ = add(nm, np.array(vv) @ HR.T + HP, ff); color(o, col); paint(o, m)

# ---------- ojos ----------
CAM = np.array([4., 92., -14.])
for i, e in enumerate(EYE):
    cw = W(*e); vs, fs = superq(np.zeros(3), np.ones(3)*ER[i], np.eye(3), 2, 110); vs = np.array(vs)
    gz = (CAM - cw)/np.linalg.norm(CAM - cw) + (np.array([.10, 0, .07]) if i else 0); gz = gz/np.linalg.norm(gz); dd = vs/ER[i]; ang = np.degrees(np.arccos(np.clip(dd @ gz, -1, 1)))
    col = np.tile([[.36, .235, .19]], (len(vs), 1)); vein = np.abs(wob([dd[:, 0]*9, dd[:, 1]*9, dd[:, 2]*9], 1.6, i))
    col = mix(col, (.45, .05, .03), sm(22, 60, ang)*.75 + .6*(1-sm(0, .10, vein))*sm(20, 30, ang)*(1-sm(22, 60, ang)*.75))
    tang = np.cross(gz, [0, 0, 1.]); ph = np.arctan2(dd @ np.cross(gz, tang), dd @ tang)
    iris = np.array([.062, .011, .006])*(.55 + .5*np.abs(np.sin(ph*23 + 3*np.sin(ph*7))))[:, None] * (1.5 - 1.1*sm(20, 33, ang))[:, None]
    w = 1 - sm(30, 34, ang); col = col*(1-w[:, None]) + iris*w[:, None]; col = mix(col, (.004, .002, .002), 1-sm(8, 11, ang))
    o, _ = add(f'Ojo{i}', vs + cw, fs); color(o, col); paint(o, EYEM)

# ---------- pelo ralo, mojado ----------
hv_, hf_ = [], []
for cl in range(150):                                            # mechones grasientos; algunos cruzan la cara
    if cl < 0: a, zz = (.30, .42, -.45)[cl]*math.pi, rng.uniform(.6, .85)
    else: a, zz = rng.uniform(.56*math.pi, 1.44*math.pi), rng.uniform(-.5, .85)
    n0 = np.array([math.sin(a)*math.sqrt(1-zz*zz), math.cos(a)*math.sqrt(1-zz*zz), zz]); k = 18; LN = rng.uniform(7, 21); bend = np.repeat(rng.normal(0, .22, (6, 3)), 3, 0); v0 = rng.normal(0, .4, 3)
    for _ in range(13):
        n = n0 + rng.normal(0, .045, 3); n /= np.linalg.norm(n); p = W(*(n*np.array([7.6, 9.1, 7.1]) + np.array([0, -1.6, 3.6])))
        dr_ = HR @ n; ln = LN*rng.uniform(.6, 1.05); pts = []; q = p - dr_*.3; vel = dr_*.3 + v0
        for j in range(k):
            pts.append(q.copy())
            vel = vel*.62 + np.array([0, 0, -1.])*.42 + bend[j] + rng.normal(0, .075, 3); q = q + vel*ln/k*1.1
            for ce, ra in ((np.array([0, -1.6, 3.6]), np.array([7.85, 9.35, 7.35])), (np.array([0, 0, -3.9]), np.array([7.7, 8.8, 7.8]))):
                lc = HR.T @ (q - HP) - ce; m_ = math.sqrt(((lc/ra)**2).sum())
                if m_ < 1: q = HP + HR @ (lc/m_ + ce)
            if j == k-1:
                o0 = len(hv_); sd = np.cross(pts[-1]-pts[0], [0, 1., .3]); sd /= np.linalg.norm(sd) + 1e-9; sd2 = np.array([0, 1., 0])
                for m, q_ in enumerate(pts):
                    w_ = .045*(1 - .75*m/k); hv_ += [q_ + sd*w_, q_ - sd*w_*.5 + sd2*w_*.87, q_ - sd*w_*.5 - sd2*w_*.87]
                hf_ += [(o0+m*3+a, o0+m*3+(a+1) % 3, o0+m*3+3+(a+1) % 3, o0+m*3+3+a) for m in range(k-1) for a in range(3)]
for i, e in enumerate(EYE):                                   # pestañas ralas
    for a in np.linspace(-1.15, 1.15, 17) + rng.normal(0, .03, 17):
        b0 = e + A(math.sin(a)*(ER[i]+.12), 1.0, math.cos(a)*(ER[i]+.02)*.9); o0 = len(hv_); L_ = rng.uniform(.5, 1.1)
        for m in range(5):
            s_ = m/4; q_ = W(*(b0 + np.array([math.sin(a)*.5*s_, 1.0*s_, math.cos(a)*.25*s_ + .5*s_*s_])*L_)); w_ = .035*(1-.8*s_); hv_ += [q_ + np.array([w_, 0, 0]), q_ + np.array([-w_, 0, w_]), q_ - np.array([0, 0, w_])]
        hf_ += [(o0+m*3+k_, o0+m*3+(k_+1) % 3, o0+m*3+3+(k_+1) % 3, o0+m*3+3+k_) for m in range(4) for k_ in range(3)]
def tube(pts, ws):
    o0 = len(tb_v); K = 6; pts = [np.asarray(q, float) for q in pts]
    for m, (q_, w_) in enumerate(zip(pts, ws)):
        t_ = pts[min(m+1, len(pts)-1)] - pts[max(m-1, 0)]; t_ /= np.linalg.norm(t_); a_ = np.cross(t_, [.3, .2, .93]); a_ /= np.linalg.norm(a_); b_ = np.cross(t_, a_)
        tb_v.extend(W(*(q_ + (a_*math.cos(2*math.pi*j/K) + b_*math.sin(2*math.pi*j/K))*w_)) for j in range(K))
    tb_f.extend((o0+m*K+j, o0+m*K+(j+1) % K, o0+m*K+K+(j+1) % K, o0+m*K+K+j) for m in range(len(pts)-1) for j in range(K))
tb_v, tb_f = [], []                                              # hilo de sutura: cráneo y comisuras
cen_ = np.array([0, -1.6, 0.])
seams = [sc_] + [curve([(s*6.2, 3.0, -8.0), (s*6.8, 2.2, -6.8), (s*7.1, 1.7, -5.2)], 8) for s in (-1, 1)]
for sn, sm_ in enumerate(seams):
    for m in range(1, len(sm_)-1, 3 if sn == 0 else 4):
        p_ = sm_[m]; t_ = sm_[m+1]-sm_[m-1]; t_ = t_/np.linalg.norm(t_); n_ = p_ - cen_; n_ = n_ - t_*(n_@t_); n_ /= np.linalg.norm(n_); x_ = np.cross(t_, n_) + t_*rng.uniform(-.35, .35)
        L_ = rng.uniform(.5, .75); tube([p_ + x_*L_*g + n_*(.28 - .42*g*g) for g in (-1, -.6, 0, .6, 1)], [.055]*5)
o, _ = add('Sutura', tb_v, tb_f); color(o, np.tile([[.018, .014, .016]], (len(tb_v), 1))); paint(o, HAIR)
o, _ = add('Pelo', hv_, hf_); color(o, np.tile([[.15, .145, .135]], (len(hv_), 1))); paint(o, HAIR)

# ---------- mano agarrada al marco (canto en x=-12, cara delantera en f=1.5) ----------
JX, JF = -12., 1.5
FING = []
for k, (z, ln, sp) in enumerate(((5.2, .92, 1.5), (1.9, 1.06, .5), (-1.4, 1.0, -.6), (-4.4, .80, -1.7))):
    FING.append([(JX+3.2, -9.5, -1+z*.55), (JX+2.6, -2.5, z), (JX+2.2, JF+2.6+.3*math.sin(k*2), z+.5), (JX-4.6*ln, JF+3.0, z+sp*.6+.4), (JX-10.6*ln, JF+.8, z+sp)])
def hand(P):
    d = ell(P, (JX+4.2, -11.5, .2), (2.0, 5.2, 5.0)); d = su(d, chain(P, [(JX+4.2, -15, -1), (JX+5, -24, -9), (JX+2, -30, -30)], 2.6, 2.9), 2)
    for k, f in enumerate(FING):
        for i in range(4): d = su(d, cap(P, f[i], f[i+1], (.82, .64, .54, .46)[i], (.66, .56, .47, .40)[i]), .35 if i else 1)
        for i in (1, 2, 3): d = su(d, sph(P, f[i], (.90, .84, .68)[i-1]), .8)
        for i in (2, 3):                                         # pliegues de los nudillos
            a, b = np.array(f[i]), np.array(f[i+1]); w = (b-a)/np.linalg.norm(b-a)
            for t in (-.35, 0, .35):
                cc = a + w*t; pl = sum((P[j]-cc[j])*w[j] for j in range(3)); d = d + .06*np.exp(-(pl/.09)**2)*np.exp(-(sum((P[j]-cc[j])**2 for j in range(3)))/2.2)
    return d + .035*wob(P, 2.3, 5.)
ho, hv = mesh_from(hand, (-28, -32, -34), (0, 9, 11), .14, 'Mano')
HP_ = [hv[:, i].astype(np.float32) for i in range(3)]; hc = np.tile([[.31, .285, .24]], (len(hv), 1)); hc = mix(hc, (.30, .30, .27), .5*sm(.1, .9, wob(HP_, .4, 3.)))
for f in FING:
    for i, w in ((2, .5), (3, .6), (4, .95)): hc = mix(hc, (.20, .075, .06) if i < 4 else (.10, .05, .04), w*(1-sm(.4, 2.1 if i < 4 else 2.8, np.linalg.norm(hv-np.array(f[i]), axis=1))))
hc = hc * (cavity(hand, ho, hv)[:, None] ** np.array([.75, 1.1, 1.15])); color(ho, hc); paint(ho, SKIN)
nv, nf, nc = [], [], []
for f in FING:                                                   # uñas largas, curvas y astilladas
    a, b = np.array(f[3]), np.array(f[4]); w = (b-a)/np.linalg.norm(b-a); up = np.array([0, 1., 0]); up -= w*(up@w); up /= np.linalg.norm(up); sd = np.cross(w, up); L_ = rng.uniform(5.0, 7.6); o0 = len(nv); M, N = 22, 9
    for i in range(M):
        s = i/(M-1); cen = b - w*.9 + up*(.40 + .5*s - 1.15*s*s*.9) + w*L_*s; hw = .44*(1-.85*s**2.2)
        for j in range(N):
            q = (j/(N-1)-.5)*2; nv.append(cen + sd*q*hw - up*(q*q*.26) + w*rng.uniform(-.05, .05)*(i == M-1)); nc.append(np.array([.17, .12, .065])*(1-.75*s) + rng.uniform(-.015, .015))
    nf += [(o0+i*N+j, o0+i*N+j+1, o0+(i+1)*N+j+1, o0+(i+1)*N+j) for i in range(M-1) for j in range(N-1)]
no, _ = add('Unas', nv, nf); color(no, np.array(nc)); paint(no, NAIL)
log('cabeza, dientes, ojos, pelo y mano')

# ---------- bata rota ----------
def gown(P):
    s = body(P) - 1.0 - .35*np.sin(P[0]*.9 + 1.2*np.sin(P[2]*.12)) - .25*wob(P, .5, 3.); sh = np.maximum(s, -(s + .35))
    rel = [P[i]-BASE[i] for i in range(3)]; neck = -3.5 - 1.6*np.abs(rel[0])*-.55 - 7*np.exp(-(rel[0]/5)**2)
    return np.maximum(sh, rel[2] - neck - .5*np.sin(P[0]*2.1))
go, gvv = mesh_from(gown, (-30, -30, -58), (22, 4, -30), .22, 'Bata')
GP = [gvv[:, i].astype(np.float32) for i in range(3)]; gc = mix(np.tile([[.36, .39, .36]], (len(gvv), 1)), (.16, .10, .06), .8*sm(-.1, .8, wob(GP, .22, 2.))); color(go, gc); paint(go, CLOTH)

with open(OUT, 'wb') as f:
    f.write(struct.pack('<i', len(MESHES)))
    for o in MESHES:
        for t in (o['name'], o['mat']): b = t.encode(); f.write(struct.pack('<B', len(b)) + b)
        f.write(struct.pack('<ii', len(o['v']), o['t'].size)); f.write(o['v'].astype('<f4').tobytes()); f.write(np.column_stack([o['c'], o.get('w', np.zeros(len(o['v'])))]).astype('<f4').tobytes()); f.write(o['t'].astype('<i4').tobytes())
log('guardado ' + ', '.join(f"{o['name']} {len(o['t'])//1000}k" for o in MESHES))
