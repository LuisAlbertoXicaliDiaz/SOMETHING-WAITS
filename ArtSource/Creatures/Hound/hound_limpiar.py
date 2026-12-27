"""Arregla lo que solo se ve con la boca abierta: mechones dentro, la punta del cuello y dientes con las normales al revés. Va después de hound_juego.py y de hound_mover.py -- crear.

Uso: python -I hound_limpiar.py   (reescribe salida/Hound.bin de Rediseno; repetible)
Mueve la malla con los movimientos ya exportados y mira qué tiras de pelo caen en la cuña entre el paladar y la mandíbula.
"""
import json, os, struct
import numpy as np
H = os.path.dirname(os.path.abspath(__file__)); BIN = H + '/../Rediseno/salida/Hound.bin'
info = json.load(open(H + '/../Rediseno/salida/Hound.json', encoding='utf-8')); bones = info['huesos']
rest = np.array([[b['x'], b['y'], b['z']] for b in bones]); parent = [b['padre'] for b in bones]; index = {b['nombre']: i for i, b in enumerate(bones)}
raw = open(BIN, 'rb').read(); n, t = struct.unpack_from('<2i', raw)
at = 8
def take(kind, k):
    global at
    a = np.frombuffer(raw, kind, n * k, at).reshape(n, k); at += n * k * 4; return a.copy()
V, N, UV, B, W = take('<f4', 3), take('<f4', 3), take('<f4', 2), take('<i4', 4), take('<f4', 4)
T = np.frombuffer(raw, '<i4', t * 3, at).reshape(t, 3).copy()

data = open(H + '/../../../Assets/_Project/Art/Creatures/Hound/Movimientos_Hound.bytes', 'rb').read(); p = 8
def i32():
    global p
    v = struct.unpack_from('<i', data, p)[0]; p += 4; return v
def text():
    global p
    k = i32(); s = data[p:p + k].decode(); p += k; return s
names = []
for _ in range(i32()): names.append(text()); p += 16
moves = {}
for _ in range(i32()):
    name = text(); seconds, loops, metres, frames = struct.unpack_from('<fifi', data, p); p += 16
    size = 12 + len(names) * 8; hips = []; turns = []
    for f in range(frames):
        hips.append(struct.unpack_from('<3f', data, p)); turns.append(np.frombuffer(data, '<i2', len(names) * 4, p + 12).reshape(-1, 4) / 32767); p += size
    moves[name] = (seconds, bool(loops), hips, turns)

def matrix(q):
    x, y, z, w = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])

def pose(name, second):
    seconds, loops, hips, turns = moves[name]; k = len(hips); f = int(round(second / seconds * (k if loops else k - 1))) % k if loops else min(k - 1, int(round(second / seconds * (k - 1))))
    R = [None] * len(bones); P = np.zeros((len(bones), 3)); local = {index[m]: matrix(turns[f][i]) for i, m in enumerate(names)}
    for i in range(len(bones)):
        r = local.get(i, np.eye(3))
        if parent[i] < 0: R[i], P[i] = r, np.array(hips[f])
        else: R[i] = R[parent[i]] @ r; P[i] = P[parent[i]] + R[parent[i]] @ (rest[i] - rest[parent[i]])
    return np.array(R), P

# tiras sueltas: trozos de malla pequeños y sin unir
root = np.arange(n)
def find(a):
    while root[a] != a: root[a] = root[root[a]]; a = root[a]
    return a
for a, b, c in T: root[find(b)] = find(a); root[find(c)] = find(a)
group = np.array([find(i) for i in range(n)]); ids, inverse, count = np.unique(group, return_inverse=True, return_counts=True)
card = count[inverse] <= 12
hinge = rest[index['Jaw']]; d = np.array([0, -.085, .19]); d /= np.linalg.norm(d); up = np.array([0, d[2], -d[1]])
inside = np.zeros(n, int); head, jaw = index['Head'], index['Jaw']
for name, second in (('Ladrido', .18), ('Ladrido', .37), ('Salto', .42), ('Salto', .68), ('Mordisco', .3), ('Aullido', 1.3), ('Aullido', 1.9), ('Susto', .84), ('Susto', 1.05), ('Susto', 1.3), ('Susto', 1.6), ('Aviso', .5), ('Carrera', .1)):
    R, P = pose(name, second)
    X = sum(W[:, k:k + 1] * (np.einsum('nij,nj->ni', R[B[:, k]], V - rest[B[:, k]]) + P[B[:, k]]) for k in range(4))
    h = (X - P[head]) @ R[head] + rest[head]; j = (X - P[jaw]) @ R[jaw] + rest[jaw]
    a, b = h - hinge, j - hinge
    s = np.maximum(a @ d, b @ d)
    inside += (a @ up < -.004) & (b @ up > .004) & (s > -.04) & (s < .24) & (np.abs(h[:, 0]) < .048)
hit = np.zeros(len(ids)); np.add.at(hit, inverse, inside > 0)
gone = card & (hit[inverse] >= 1)
print('tiras', (count <= 12).sum(), 'dentro de la boca', len(np.unique(group[gone])))

# Piezas enteras: la misma posición cuenta como el mismo punto, aunque la textura la parta.
key = np.unique(np.round(V, 5), axis=0, return_inverse=True)[1].ravel(); weld = np.arange(key.max() + 1)
def top(a):
    while weld[a] != a: weld[a] = weld[weld[a]]; a = weld[a]
    return a
for a, b, c in key[T]: weld[top(b)] = top(a); weld[top(c)] = top(a)
piece = np.array([top(k) for k in key]); names_, sizes = np.unique(piece, return_counts=True)

# La mitad de los dientes son un reflejo de la otra: les quedaron las normales hacia dentro y se verían negros.
from PIL import Image
turned = np.zeros(n, bool); faces = np.bincount(piece[T[:, 0]], minlength=n)
for g in names_[(faces[names_] == 30)]:
    v = np.where(piece == g)[0]
    if W[v][(B[v] == index['Head']) | (B[v] == index['Jaw'])].sum() < len(v) * .9: continue
    if ((V[v] - V[v].mean(0)) * N[v]).sum() < 0: N[v] *= -1; turned[v] = True
f = turned[T[:, 0]]; T[f] = T[f][:, ::-1]
print('dientes del revés', len(np.unique(piece[turned])))
# Con ellas del revés se hornearon también la sombra (toda negra) y el relieve: sombra media y liso.
for file, channel, value in (('Hound_mask.png', 1, 95), ('Hound_normal.png', None, (128, 128, 255))):
    path = H + '/../../../Assets/_Project/Art/Creatures/Hound/' + file
    image = np.array(Image.open(path)); size = image.shape[0]
    for tri in UV[T[f]]:
        q = np.c_[tri[:, 0], 1 - tri[:, 1]] * size; x0, y0 = np.maximum(np.floor(q.min(0)).astype(int) - 3, 0); x1, y1 = np.minimum(np.ceil(q.max(0)).astype(int) + 4, size)
        yy, xx = np.mgrid[y0:y1, x0:x1]; near = np.full(xx.shape, True); u_, v_ = q[1] - q[0], q[2] - q[0]; area = u_[0] * v_[1] - u_[1] * v_[0]
        if abs(area) < 1e-6: continue
        for a in range(3):
            e = q[(a + 1) % 3] - q[a]; near &= ((e[0] * (yy + .5 - q[a, 1]) - e[1] * (xx + .5 - q[a, 0])) * np.sign(area) / (np.linalg.norm(e) + 1e-9)) > -2.5
        block = image[y0:y1, x0:x1]
        if channel is None: block[near, :3] = value
        else: block[near, channel] = value
    Image.fromarray(image).save(path)

# La punta del cuello: lo del cuerpo que cae dentro de la boca o de la cabeza.
first, second = names_[sizes.argsort()[::-1][:2]]
if B[piece == first][:, 0].tolist().count(index['Head']) > (piece == first).sum() / 2: first, second = second, first
A = V[T[piece[T[:, 0]] == second]]
def winding(q):
    a, b, c = (A[:, i] - q for i in range(3)); la, lb, lc = (np.linalg.norm(x, axis=1) for x in (a, b, c))
    return (2 * np.arctan2(np.einsum('ij,ij->i', a, np.cross(b, c)), la * lb * lc + (a * b).sum(1) * lc + (b * c).sum(1) * la + (c * a).sum(1) * lb)).sum() / (4 * np.pi)
body = piece == first; near = np.where(body & (V[:, 2] > hinge[2] - .12) & (V[:, 1] > hinge[1] - .2))[0]
hidden = np.zeros(n, bool)
for i in near:
    q = V[i]; s = (q - hinge) @ d
    # con margen, para que en la nuca y la garganta las dos mallas sigan cruzándose
    hidden[i] = all(abs(winding(q + o)) > .5 or ((q - hinge) @ d > 0 and abs(q[0]) < .05) for o in ((0, 0, 0), (0, .012, 0), (0, -.012, 0), (.012, 0, 0), (-.012, 0, 0), (0, 0, -.016)))
print('cuello: cerca', len(near), 'dentro', hidden.sum(), 'delante de la bisagra', (((V[near] - hinge) @ d) > 0).sum())
T = T[~hidden[T].all(1)]

# Los dientes, al final de la lista: el juego les pone su propio material para que brillen a oscuras.
tooth = np.zeros(n, bool)
for g in names_[(faces[names_] == 30)]:
    v = np.where(piece == g)[0]
    if W[v][(B[v] == index['Head']) | (B[v] == index['Jaw'])].sum() >= len(v) * .9: tooth[v] = True
T = np.concatenate([T[~tooth[T[:, 0]]], T[tooth[T[:, 0]]]])

keep = ~gone; new = np.cumsum(keep) - 1; T = new[T[keep[T].all(1)]]
with open(BIN, 'wb') as w:
    w.write(struct.pack('<2i', keep.sum(), len(T)))
    for a, kind in ((V, '<f4'), (N, '<f4'), (UV, '<f4'), (B, '<i4'), (W, '<f4')): w.write(a[keep].astype(kind).tobytes())
    w.write(T.astype('<i4').tobytes())
info['dientes'] = int(tooth[np.where(keep)[0]][T[:, 0]].sum()); json.dump(info, open(H + '/../Rediseno/salida/Hound.json', 'w', encoding='utf-8'), ensure_ascii=False)
print('dientes', info['dientes'], 'quedan', keep.sum(), 'vértices y', len(T), 'triángulos')
