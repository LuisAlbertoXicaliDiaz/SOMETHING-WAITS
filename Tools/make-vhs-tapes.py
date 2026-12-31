"""Monta las dos cintas VHS del bosque: rótulos, defectos de cinta y sonido.

Orden:
    python Tools/make-vhs-tapes.py paredes  paredes y suelo limpios, para rodar la primera cinta
    python Tools/make-blood.py               las manchas de sangre de la segunda
    (rodar en el laboratorio: prueba VhsTapeRecorder con SW_CINTAS=1 o 2)
    python Tools/make-vhs-tapes.py 1        (o 2)
    python Tools/make-vhs-tapes.py etiquetas  las pegatinas de las dos cintas
Entrada: BuildLogs/Cintas/<n>/*.jpg y tomas.txt. Salida: Assets/_Project/Art/Video/cinta_<n>.mp4.
"""
import subprocess, sys, wave
from multiprocessing import Pool
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

W, H, FPS, SR = 640, 480, 25, 44100
AUDIO = Path("Assets/_Project/Resources/Audio")
FONTS = "Assets/_Project/Resources/UI/Fonts/"
TAPE = sys.argv[1] if len(sys.argv) > 1 else "1"
SRC = Path("BuildLogs/Cintas") / TAPE
OUT = Path("Assets/_Project/Art/Video")


def font(size, face="IBMPlexMono-SemiBold.ttf"):
    return ImageFont.truetype(FONTS + face, size)


# ---------------- Guion ----------------

CAPTIONS = {
    "recepcion": "Bienvenido a su primer día.",
    "pasillo": "Somos ochenta y cuatro. Nos conocemos todos.",
    "almacen": "Todo lo que entra se apunta. Lo que sale, también.",
    "tanques": "El Programa VIGIL cuida de sus muestras.",
    "invernadero": "Cultivamos lo que comemos. Casi todo.",
    "corrales": "Los animales están tranquilos.",
    "criogenia": "Los sujetos duermen. No sienten nada.",
    "quirofano": "El servicio médico es gratuito.",
    "observacion": "Siempre hay alguien pendiente de usted.",
    "contencion": "Estas celdas no se han abierto nunca.",
    "grupo": "Somos una gran familia.",
}
CAMERAS = {  # sensor, sitio, hora de inicio en segundos y aviso (texto, segundo en que sale)
    "ronda": ("CAM 11", "CRIOGENIA", 2 * 3600 + 13 * 60 + 37, None),
    "capsula": ("CAM 11", "CRIOGENIA", 2 * 3600 + 13 * 60 + 58, ("TUBO 3: PRESIÓN PERDIDA", 3.5)),
    "sensor": ("CAM 03", "PASILLO CENTRAL", 2 * 3600 + 15 * 60 + 8, ("SENSOR B-3: MOVIMIENTO", 1.5)),
    "almacen": ("CAM 04", "ALMACÉN", 2 * 3600 + 15 * 60 + 49, ("SENSOR D-2: MOVIMIENTO", 1.3)),
    "celda": ("CAM 07", "CONTENCIÓN", 2 * 3600 + 16 * 60 + 41, ("CELDA 02: ABIERTA", 1.7)),
    "laboratorio": ("CAM 05", "LABORATORIO", 2 * 3600 + 17 * 60 + 12, ("ENERGÍA PRINCIPAL: OFF", 1.0)),
    "huida": ("CAM 02", "PUERTA A RECEPCIÓN", 2 * 3600 + 18 * 60 + 25, ("PUERTA BLOQUEADA", 0.9)),
    "jaulas": ("CAM 14", "BIOTERIO · JAULAS", 2 * 3600 + 20 * 60 + 3, ("JAULA 4: CERRADA", 0.6)),
    "pasillo_alto": ("CAM 21", "PLANTA ALTA", 2 * 3600 + 21 * 60 + 34, ("BATERÍA DE RESERVA: 4 %", 0.5)),
    "quirofano": ("CAM 23", "PLANTA ALTA · QUIRÓFANO", 2 * 3600 + 21 * 60 + 52, ("BATERÍA DE RESERVA: 1 %", 2.6)),
    "final": ("CAM 03", "PASILLO CENTRAL", 2 * 3600 + 41 * 60 + 5, ("SENSOR C-1: MOVIMIENTO", 0.6)),
}
SCRIPT = {
    "1": [("azul", 1.4), ("titulo", 3.8), *[("toma", n) for n in CAPTIONS], ("despedida", 5.0), ("nieve", 0.8)],
    "2": [("azul", 1.2), ("aviso", 3.2), *[("toma", n) for n in ("ronda", "capsula", "sensor", "almacen", "celda", "laboratorio", "huida", "jaulas", "pasillo_alto", "quirofano", "mano", "final")], ("nieve", 1.4)],
    "3": [("azul", 1.0), ("ficha", 4.0), *[("toma", n) for n in ("viv_recepcion", "viv_galeria", "viv_comedor", "viv_perro", "viv_quirofano", "viv_frigorifica", "muelle", "sotano_achique", "ala_oeste")], ("cierre", 4.8), ("nieve", 1.0)],
    "4": [("azul", 1.0), ("exp02_inicio", 4.6), ("toma", "guest_foto"), ("toma", "guest_bata"), ("toma", "guest_asoma"), ("toma", "guest_celda"), ("toma", "guest_acelera"), ("toma", "guest_registra"), ("exp02_fin", 5.2), ("nieve", 1.2)],
    "5": [("azul", 1.0), ("f5_inicio", 4.2), *[("toma", n) for n in ("f5_llegada", "f5_hoguera_abuelo", "f5_sendero_paseo", "f5_lago_muelle", "f5_torre_vigia", "f5_comedor_vida", "f5_cocina_cocinero", "f5_colonia_noche", "f5_bunker_aviso", "f5_humo_torre")], ("f5_cierre", 5.0), ("nieve", 1.2)],
    "6": [("azul", 1.0), ("f6_inicio", 4.6), *[("toma", n) for n in ("f6_intro_bunker", "f6_caminata_cocina", "f6_prueba_quietud", "f6_prueba_despertar", "f6_matadero", "f6_cabana8", "f6_andres_reloj", "f6_camara_vacia", "f6_epilogo_vanesa")], ("f6_cierre", 5.4), ("nieve", 1.4)],
}
CAMP_NOTES = {
    "f5_llegada": ("ESTACIÓN 02 · PUERTA", 18 * 3600 + 42 * 60 + 10, "Andrés recibe a Vanesa antes del cierre."),
    "f5_hoguera_abuelo": ("ACAMPADA · HOGUERA", 19 * 3600 + 14 * 60 + 3, "«Aprendió a leer el monte a sus hombros.»"),
    "f5_sendero_paseo": ("CABAÑAS · SENDERO", 19 * 3600 + 28 * 60 + 41, "Treinta años cuidando el mismo bosque."),
    "f5_lago_muelle": ("EMBARCADERO · LAGO", 19 * 3600 + 46 * 60 + 19, "Tres faroles encendidos cada noche."),
    "f5_torre_vigia": ("TORRE DE VIGILANCIA", 20 * 3600 + 5 * 60 + 8, "Cuatro meses de guardia. Radio y prismáticos."),
    "f5_comedor_vida": ("COMEDOR · TURNO TARDE", 20 * 3600 + 31 * 60 + 22, "«Somos veintiuno. Se ponen veintiún platos.»"),
    "f5_cocina_cocinero": ("COCINA · CÁMARA FRÍA", 20 * 3600 + 44 * 60 + 50, "El cocinero llegó con su propia careta."),
    "f5_colonia_noche": ("COLONIA OESTE · FUEGO", 21 * 3600 + 12 * 60 + 16, "Una noche tranquila antes de septiembre."),
    "f5_bunker_aviso": ("SECTOR ESTE · BÚNKER", 21 * 3600 + 38 * 60 + 55, "Últimas cajas selladas bajo la lluvia."),
    "f5_humo_torre": ("NOCHE · LÍMITE SUR", 23 * 3600 + 19 * 60 + 4, "«Esa columna de humo no está en ningún mapa.»"),
}
BUTCHER_FILE = {
    "f6_intro_bunker": ("EXP. 08 · BÚNKER", "Pidió dormir en la cámara fría. Nadie lo vio comer."),
    "f6_caminata_cocina": ("ENSAYO 08-A · CÁMARA FRÍA", "Pieza 1: ciervo. Pieza 2: ciervo. Pieza 3: con reloj."),
    "f6_prueba_quietud": ("ENSAYO 08-B · QUIETUD", "Inmóvil y a oscuras, pasa oliendo y sigue de largo."),
    "f6_prueba_despertar": ("ENSAYO 08-C · MOVIMIENTO", "Si corres, se levanta hueso a hueso y te caza."),
    "f6_matadero": ("CAMPO · MATADERO", "Caretas clavadas hacia el sendero. Cadena arrastrada."),
    "f6_cabana8": ("COLONIA · CABAÑA 8", "Las sillas volvían a mirar a la pared. Había una más."),
    "f6_andres_reloj": ("RONDA · ANDRÉS ROBLES", "Devolvió las llaves ese mismo día. No volvió."),
    "f6_camara_vacia": ("INVENTARIO · CIERRE", "No faltaba nada. Al alba la mesa estaba vacía."),
    "f6_epilogo_vanesa": ("EPÍLOGO · CARRETERA", "«El delantal seguía colgado en su sitio.»"),
}
INSPECTION = {
    "viv_recepcion": ("BIOTERIO · RECEPCIÓN", 10 * 3600 + 18 * 60 + 4, "01 · Control de entradas y pesaje."),
    "viv_galeria": ("BIOTERIO · GALERÍA", 10 * 3600 + 21 * 60 + 19, "02 · Doce módulos de jaulas operativos."),
    "viv_comedor": ("BIOTERIO · CORRALES", 10 * 3600 + 25 * 60 + 42, "03 · Sistema de alimentación automática."),
    "viv_perro": ("BIOTERIO · CORRAL NORTE", 10 * 3600 + 29 * 60 + 11, "04 · Sujeto canino en observación."),
    "viv_quirofano": ("BIOTERIO · QUIRÓFANO", 10 * 3600 + 34 * 60 + 8, "05 · Quirófano veterinario y sedación."),
    "viv_frigorifica": ("BIOTERIO · FRIGORÍFICA", 10 * 3600 + 38 * 60 + 27, "06 · Cámara a -4 °C. Reserva biológica."),
    "muelle": ("MUELLE DE CARGA", 10 * 3600 + 46 * 60 + 53, "07 · Envíos sellados desde la Estación 02."),
    "sotano_achique": ("PLANTA -1 · ACHIQUE", 10 * 3600 + 54 * 60 + 16, "08 · Bombas de achique. Sótano seco."),
    "ala_oeste": ("PLANTA ALTA · ALA OESTE", 11 * 3600 + 3 * 60 + 35, "09 · Terapia y observación conductual."),
}
GUEST_FILE = {
    "guest_foto": ("EXPEDIENTE 02 · ARCHIVO", "En la lista hay 31 nombres. En la foto hay 32 personas."),
    "guest_bata": ("QUIRÓFANO · NOTA DE LA CIRUJANA", "Me faltaba la bata. Lleva mi nombre bordado."),
    "guest_asoma": ("VIGILANCIA · CONDUCTA", "Alto, pelo largo. Se asoma en silencio por esquinas y marcos."),
    "guest_celda": ("CONTENCIÓN · CELDA 02", "Dice que no está enfermo: dice que es una puerta."),
    "guest_acelera": ("INFORME DE CAMPO · VIGIL", "Anda tarareando. Acelera cuanto más te ve y corta tu ruta."),
    "guest_registra": ("PROTOCOLO · ESCONDITES", "Abre donde te ve entrar o nota luz. Al alba lo entrega abajo."),
}


def timeline():
    takes = {}
    for line in (SRC / "tomas.txt").read_text(encoding="utf-8-sig").split("\n"):
        if line.strip():
            name, first, count = line.split()
            takes[name] = (int(first), int(count))
    shots, at = [], 0
    for kind, value in SCRIPT[TAPE]:
        count = takes[value][1] if kind == "toma" else round(value * FPS)
        shots.append((kind, value, at, count, takes[value][0] if kind == "toma" else -1))
        at += count
    return shots, at


# ---------------- Rótulos ----------------

def centred(d, y, text, f, fill, shadow=(0, 0, 0)):
    x = (W - d.textlength(text, font=f)) / 2
    d.text((x + 2, y + 2), text, font=f, fill=shadow)
    d.text((x, y), text, font=f, fill=fill)


def card(kind, t):
    if kind == "nieve":
        return Image.new("RGB", (W, H), (60, 60, 62))
    if kind == "azul":
        im = Image.new("RGB", (W, H), (22, 30, 170))
        ImageDraw.Draw(im).text((52, 44), "PLAY", font=font(34), fill=(235, 235, 235))
        ImageDraw.Draw(im).polygon([(150, 53), (150, 81), (172, 67)], fill=(235, 235, 235))
        return im
    if kind == "aviso":
        im = Image.new("RGB", (W, H), (6, 6, 7))
        d = ImageDraw.Draw(im)
        for i, line in enumerate(("INSTALACIÓN 04", "COPIA DE LAS CÁMARAS", "NOCHE DEL CIERRE", "", "NO BORRAR")):
            if t > 0.25 + i * 0.35:
                d.text((70, 130 + i * 40), line, font=font(28), fill=(214, 222, 214))
        return im
    if kind in ("ficha", "cierre"):
        im = Image.new("RGB", (W, H), (14, 22, 26))
        d = ImageDraw.Draw(im)
        d.rectangle((34, 34, W - 34, H - 34), outline=(88, 124, 128), width=2)
        d.rectangle((34, 34, W - 34, 78), fill=(24, 46, 52))
        d.text((52, 44), "PROGRAMA VIGIL  //  ARCHIVO INTERNO", font=font(20), fill=(212, 232, 226))
        if kind == "ficha":
            lines = [
                ("CINTA DE INSPECCIÓN Nº 09", 28, (238, 240, 226)),
                ("SECTOR BIOTERIO Y ANEXOS", 24, (182, 224, 210)),
                ("", 18, (180, 190, 190)),
                ("FECHA:  14 OCT 1994  ·  10:18", 20, (206, 214, 210)),
                ("CÁMARA: PORTÁTIL VHS-04 (SP)", 20, (206, 214, 210)),
                ("ESTADO: OPERACIÓN NORMAL", 20, (206, 214, 210)),
            ]
            y0 = 122
            for i, (line, sz, col) in enumerate(lines):
                if t > 0.2 + i * 0.28 and line:
                    d.text((58, y0), line, font=font(sz), fill=col)
                y0 += sz + 18
        else:
            lines = [
                ("FIN DE INSPECCIÓN · SECTOR BIOTERIO", 22, (236, 238, 226)),
                ("", 18, (180, 190, 190)),
                ("NOTA DEL OPERADOR:", 20, (176, 218, 204)),
                ("«Los animales no miran a los cuidadores.", 20, (230, 230, 218)),
                (" Miran al techo y a las paredes.»", 20, (230, 230, 218)),
                ("", 18, (180, 190, 190)),
                ("ARCHIVO DE DIRECCIÓN · NO DIFUNDIR", 18, (196, 150, 130)),
            ]
            y0 = 126
            for i, (line, sz, col) in enumerate(lines):
                if t > 0.25 + i * 0.42 and line:
                    d.text((54, y0), line, font=font(sz), fill=col)
                y0 += sz + 16
        return im
    if kind in ("exp02_inicio", "exp02_fin"):
        im = Image.new("RGB", (W, H), (11, 10, 13))
        d = ImageDraw.Draw(im)
        d.rectangle((28, 28, W - 28, H - 28), outline=(120, 48, 44), width=2)
        d.rectangle((28, 28, W - 28, 74), fill=(46, 18, 18))
        d.text((46, 40), "PROGRAMA VIGIL  ·  EXPEDIENTE 02", font=font(20), fill=(236, 224, 214))
        if kind == "exp02_inicio":
            lines = [
                ("THE GUEST  /  EL HUÉSPED", 28, (242, 236, 224)),
                ("PROCEDENCIA: NO CONSTA", 20, (208, 128, 118)),
                ("", 14, (180, 180, 180)),
                ("CLASIFICACIÓN: SUJETO ACTIVO · CELDA 02", 18, (214, 212, 204)),
                ("RESUMEN: ALTO, BATA DE PERSONAL.", 18, (214, 212, 204)),
                ("SONRÍE EN TODAS LAS FOTOS.", 18, (214, 212, 204)),
                ("", 12, (180, 180, 180)),
                ("ARCHIVO DE DIRECCIÓN · SÓLO PERSONAL", 16, (166, 158, 152)),
            ]
            y0 = 104
            for i, (line, sz, col) in enumerate(lines):
                if t > 0.2 + i * 0.30 and line:
                    d.text((48, y0), line, font=font(sz), fill=col)
                y0 += sz + 14
        else:
            lines = [
                ("CIERRE DEL EXPEDIENTE 02", 24, (238, 232, 222)),
                ("", 16, (180, 180, 180)),
                ("«Preguntó quién era el del fondo y todos", 19, (226, 222, 212)),
                (" contestaron que llevaba años aquí.»", 19, (226, 222, 212)),
                ("", 16, (180, 180, 180)),
                ("SIEMPRE SONRÍE, TAMBIÉN SIN AVISAR.", 19, (210, 118, 108)),
                ("INSTALACIÓN 04 · NO DESTRUIR", 17, (166, 158, 152)),
            ]
            y0 = 114
            for i, (line, sz, col) in enumerate(lines):
                if t > 0.25 + i * 0.42 and line:
                    d.text((48, y0), line, font=font(sz), fill=col)
                y0 += sz + 15
        return im
    if kind in ("f5_inicio", "f5_cierre"):
        im = Image.new("RGB", (W, H), (22, 20, 14))
        d = ImageDraw.Draw(im)
        d.rectangle((30, 30, W - 30, H - 30), outline=(172, 134, 78), width=2)
        d.rectangle((30, 30, W - 30, 74), fill=(62, 46, 26))
        d.text((48, 41), "ESTACIÓN FORESTAL 02  ·  CUADERNO DE CAMPO", font=font(18), fill=(244, 232, 206))
        if kind == "f5_inicio":
            lines = [
                ("VERANO EN LA 02", 34, (246, 234, 204)),
                ("19 AGO 1991  ·  CINTA PERSONAL (SP)", 19, (214, 178, 120)),
                ("", 14, (200, 200, 200)),
                ("ANDRÉS Y VANESA ROBLES", 20, (236, 224, 198)),
                ("Campamento, lago, torre y comedor.", 18, (208, 200, 180)),
                ("Antes de que se cerrara la valla.", 18, (208, 200, 180)),
            ]
            y0 = 118
            for i, (line, sz, col) in enumerate(lines):
                if t > 0.18 + i * 0.30 and line:
                    d.text((48, y0), line, font=font(sz), fill=col)
                y0 += sz + 16
        else:
            lines = [
                ("FIN DE LA CINTA  ·  21 AGO 1991", 22, (244, 232, 204)),
                ("", 16, (200, 200, 200)),
                ("«Le contestaron que ese valle no existe.", 18, (230, 220, 194)),
                (" Su abuelo leyó el cuaderno, se quedó", 18, (230, 220, 194)),
                (" blanco y le pidió que no volviera.", 18, (230, 220, 194)),
                (" Ella ya tenía hecha la mochila.»", 18, (226, 172, 118)),
            ]
            y0 = 122
            for i, (line, sz, col) in enumerate(lines):
                if t > 0.22 + i * 0.42 and line:
                    d.text((48, y0), line, font=font(sz), fill=col)
                y0 += sz + 16
        return im
    if kind in ("f6_inicio", "f6_cierre"):
        im = Image.new("RGB", (W, H), (10, 10, 12))
        d = ImageDraw.Draw(im)
        d.rectangle((28, 28, W - 28, H - 28), outline=(146, 44, 38), width=2)
        d.rectangle((28, 28, W - 28, 74), fill=(52, 18, 18))
        d.text((46, 40), "PROGRAMA VIGIL  ·  EXPEDIENTE 08", font=font(20), fill=(238, 224, 214))
        if kind == "f6_inicio":
            lines = [
                ("THE BUTCHER  /  EL CARNICERO", 26, (244, 234, 222)),
                ("PROCEDENCIA: ESTACIÓN FORESTAL 02", 18, (214, 118, 106)),
                ("", 14, (180, 180, 180)),
                ("NOTA: «El expediente 07 no está en el", 17, (216, 212, 204)),
                (" archivador. Cuatro años de cocinero.", 17, (216, 212, 204)),
                (" Careta sin costuras por detrás.»", 17, (216, 212, 204)),
                ("", 12, (180, 180, 180)),
                ("REGISTRO DE ENSAYOS · NO DIFUNDIR", 16, (172, 156, 150)),
            ]
            y0 = 104
            for i, (line, sz, col) in enumerate(lines):
                if t > 0.18 + i * 0.28 and line:
                    d.text((46, y0), line, font=font(sz), fill=col)
                y0 += sz + 14
        else:
            lines = [
                ("CIERRE DEL EXPEDIENTE 08", 24, (242, 234, 224)),
                ("", 16, (180, 180, 180)),
                ("«Pesaron las piezas una a una para ver", 18, (226, 222, 212)),
                (" qué faltaba. No faltaba nada.", 18, (226, 222, 212)),
                (" Por la mañana la mesa estaba vacía", 18, (226, 222, 212)),
                (" y el delantal, colgado en su sitio.»", 18, (216, 112, 102)),
                ("", 12, (180, 180, 180)),
                ("ESTACIÓN FORESTAL 02 · CLAUSURADA", 16, (172, 156, 150)),
            ]
            y0 = 110
            for i, (line, sz, col) in enumerate(lines):
                if t > 0.22 + i * 0.38 and line:
                    d.text((46, y0), line, font=font(sz), fill=col)
                y0 += sz + 15
        return im
    top, low = np.array([24, 74, 92.0]), np.array([4, 16, 30.0])
    k = np.linspace(0, 1, H)[:, None, None]
    im = Image.fromarray(np.repeat(top * (1 - k) + low * k, W, 1).astype("u1"))
    d = ImageDraw.Draw(im)
    for i in range(5):  # el paquete de rayas de los vídeos de empresa de la época
        d.rectangle((0, 300 + i * 13, W * min(1, t * 1.6 - i * 0.12) if t * 1.6 > i * 0.12 else 0, 306 + i * 13), fill=[(222, 150, 44), (206, 120, 52), (176, 92, 62), (120, 84, 84), (70, 84, 104)][i])
    if kind == "titulo":
        centred(d, 128, "INSTALACIÓN 04", font(52), (240, 236, 220))
        centred(d, 200, "Vídeo de bienvenida", font(30, "IBMPlexMono-Medium.ttf"), (240, 236, 220))
        if t > 0.9:
            centred(d, 392, "Para el personal nuevo", font(24, "IBMPlexMono-Medium.ttf"), (214, 214, 204))
    else:
        centred(d, 118, "Gracias por venir.", font(38), (240, 236, 220))
        if t > 1.6:
            centred(d, 196, "Si de noche oye golpes,", font(28, "IBMPlexMono-Medium.ttf"), (240, 236, 220))
            centred(d, 234, "no conteste.", font(28, "IBMPlexMono-Medium.ttf"), (240, 236, 220))
    return im


def caption(im, text, t):
    if t < 0.5:
        return
    f = font(22)
    lines, line = [], ""
    for word in text.split():
        if ImageDraw.Draw(im).textlength(line + word, font=f) > W - 110:
            lines.append(line.strip())
            line = ""
        line += word + " "
    lines.append(line.strip())
    d = ImageDraw.Draw(im)
    for i, l in enumerate(lines):
        y = 420 - (len(lines) - 1 - i) * 30
        x = (W - d.textlength(l, font=f)) / 2
        for o in ((-2, 0), (2, 0), (0, -2), (0, 2), (2, 2)):
            d.text((x + o[0], y + o[1]), l, font=f, fill=(10, 10, 12))
        d.text((x, y), l, font=f, fill=(246, 236, 150))


def security(im, name, t):
    d = ImageDraw.Draw(im)
    f, white = font(22), (232, 236, 230)

    def put(x, y, text, fill=white):
        d.text((x + 2, y + 2), text, font=f, fill=(0, 0, 0))
        d.text((x, y), text, font=f, fill=fill)

    if name == "mano":
        if t % 1 < 0.6:
            d.ellipse((52, 46, 66, 60), fill=(220, 40, 30))
        put(76, 38, "REC")
        put(W - 190, 38, "02:24:%02d" % (10 + int(t)))
        return
    cam, place, start, alert = CAMERAS[name]
    now = start + int(t)
    put(44, 34, cam)
    put(44, 62, place)
    put(W - 182, 34, "%02d:%02d:%02d" % (now // 3600, now // 60 % 60, now % 60))
    if alert and t > alert[1] and (t - alert[1]) % 0.8 < 0.55:
        put(44, 418, alert[0])
    if name == "final" and t > 3.8:
        text = "¿HAY ALGUIEN AHÍ?"
        y = 384
        put(44, y, text[: int((t - 3.8) * 9)])


def inspection_osd(im, name, t):
    """OSD de videocámara portátil de inspección (Cinta 3): sello SP + fecha, sector y nota técnica."""
    d = ImageDraw.Draw(im)
    f_small, f_note = font(18), font(19, "IBMPlexMono-Medium.ttf")
    place, start, note = INSPECTION[name]
    now = start + int(t)

    def put(x, y, text, f=f_small, fill=(230, 238, 232)):
        for ox, oy in ((1, 1), (2, 2), (-1, 0), (0, -1)):
            d.text((x + ox, y + oy), text, font=f, fill=(8, 10, 10))
        d.text((x, y), text, font=f, fill=fill)

    if t % 1.2 < 0.75:
        d.ellipse((34, 34, 46, 46), fill=(216, 44, 36))
    put(54, 28, "SP  14 OCT 1994")
    put(54, 50, "%02d:%02d:%02d" % (now // 3600, now // 60 % 60, now % 60), fill=(210, 224, 218))
    pw = d.textlength(place, font=f_small)
    put(W - pw - 34, 28, place, fill=(208, 236, 224))
    if t > 0.45:
        d.rectangle((28, H - 58, W - 28, H - 24), fill=(10, 16, 18))
        d.rectangle((28, H - 58, 34, H - 24), fill=(96, 174, 152))
        put(46, H - 52, note, f=f_note, fill=(234, 236, 224))


def guest_osd(im, name, t):
    """OSD de expediente clasificado (Cinta 4 · The Guest): cabecera de archivo rojo oscuro y ficha inferior."""
    d = ImageDraw.Draw(im)
    f_hdr = font(18)
    hdr, line = GUEST_FILE[name]

    def put(x, y, text, f=f_hdr, fill=(234, 230, 222)):
        for ox, oy in ((1, 1), (2, 2), (-1, 0), (0, -1)):
            d.text((x + ox, y + oy), text, font=f, fill=(8, 8, 10))
        d.text((x, y), text, font=f, fill=fill)

    d.rectangle((26, 24, W - 26, 56), fill=(14, 12, 14))
    d.rectangle((26, 24, 33, 56), fill=(154, 48, 42))
    put(44, 30, hdr, f=f_hdr, fill=(232, 218, 210))
    tag = "THE GUEST"
    tw = d.textlength(tag, font=f_hdr)
    put(W - tw - 38, 30, tag, f=f_hdr, fill=(208, 114, 106))
    if t > 0.55:
        sz = 18
        f_txt = font(sz, "IBMPlexMono-Medium.ttf")
        while sz > 12 and d.textlength(line, font=f_txt) > W - 88:
            sz -= 1
            f_txt = font(sz, "IBMPlexMono-Medium.ttf")
        d.rectangle((26, H - 62, W - 26, H - 24), fill=(12, 11, 13))
        d.rectangle((26, H - 62, 33, H - 24), fill=(154, 48, 42))
        put(44, H - 53 + (18 - sz) // 2, line, f=f_txt, fill=(240, 234, 222))


def camp_osd(im, name, t):
    """OSD cálido de videocámara personal Hi8/VHS (Cinta 5 · Verano en la 02)."""
    d = ImageDraw.Draw(im)
    f_small = font(18)
    place, start, note = CAMP_NOTES[name]
    now = start + int(t)

    def put(x, y, text, f=f_small, fill=(246, 238, 214)):
        for ox, oy in ((1, 1), (2, 2), (-1, 0), (0, -1)):
            d.text((x + ox, y + oy), text, font=f, fill=(18, 14, 10))
        d.text((x, y), text, font=f, fill=fill)

    if t % 1.2 < 0.78:
        d.ellipse((34, 34, 46, 46), fill=(224, 58, 36))
    put(54, 28, "SP  19 AGO 1991")
    put(54, 50, "%02d:%02d:%02d" % (now // 3600, now // 60 % 60, now % 60), fill=(230, 214, 178))
    pw = d.textlength(place, font=f_small)
    put(W - pw - 34, 28, place, fill=(242, 218, 168))
    if t > 0.55:
        sz = 18
        f_note = font(sz, "IBMPlexMono-Medium.ttf")
        while sz > 12 and d.textlength(note, font=f_note) > W - 88:
            sz -= 1
            f_note = font(sz, "IBMPlexMono-Medium.ttf")
        d.rectangle((26, H - 60, W - 26, H - 24), fill=(20, 17, 12))
        d.rectangle((26, H - 60, 33, H - 24), fill=(214, 148, 68))
        put(44, H - 52 + (18 - sz) // 2, note, f=f_note, fill=(246, 236, 208))


def butcher_osd(im, name, t):
    """OSD de expediente clasificado (Cinta 6 · The Butcher / El Carnicero)."""
    d = ImageDraw.Draw(im)
    f_hdr = font(18)
    hdr, line = BUTCHER_FILE[name]

    def put(x, y, text, f=f_hdr, fill=(234, 230, 222)):
        for ox, oy in ((1, 1), (2, 2), (-1, 0), (0, -1)):
            d.text((x + ox, y + oy), text, font=f, fill=(8, 8, 10))
        d.text((x, y), text, font=f, fill=fill)

    d.rectangle((26, 24, W - 26, 56), fill=(14, 11, 12))
    d.rectangle((26, 24, 33, 56), fill=(168, 42, 34))
    put(44, 30, hdr, f=f_hdr, fill=(234, 220, 212))
    tag = "THE BUTCHER"
    tw = d.textlength(tag, font=f_hdr)
    put(W - tw - 38, 30, tag, f=f_hdr, fill=(218, 106, 94))
    if t > 0.55:
        sz = 18
        f_txt = font(sz, "IBMPlexMono-Medium.ttf")
        while sz > 12 and d.textlength(line, font=f_txt) > W - 88:
            sz -= 1
            f_txt = font(sz, "IBMPlexMono-Medium.ttf")
        d.rectangle((26, H - 62, W - 26, H - 24), fill=(12, 10, 11))
        d.rectangle((26, H - 62, 33, H - 24), fill=(168, 42, 34))
        put(44, H - 53 + (18 - sz) // 2, line, f=f_txt, fill=(240, 234, 222))


# ---------------- Defectos de cinta ----------------

def blur_rows(a, n):
    pad = np.pad(a, ((0, 0), (n, n)), mode="edge").cumsum(1)
    pad = np.pad(pad, ((0, 0), (1, 0)))
    return (pad[:, 2 * n + 1:] - pad[:, :-2 * n - 1])[:, : a.shape[1]] / (2 * n + 1)


def shift_rows(a, by):
    x = np.arange(W)[None, :] - by[:, None]
    i = np.clip(np.floor(x), 0, W - 2).astype(int)
    k = np.clip(x - i, 0, 1)
    rows = np.arange(H)[:, None]
    return a[rows, i] * (1 - k) + a[rows, i + 1] * k


def tape(im, n, damage):
    """damage: 0 = cinta sana, 1 = corte con la imagen rota."""
    rng = np.random.default_rng(n * 7919 + int(TAPE))
    a = np.asarray(im).astype(np.float32)
    if TAPE == "2":
        a = np.clip((a - 6) * 1.42, 0, 255)
    y = a @ np.array([0.299, 0.587, 0.114], np.float32)
    cb, cr = (a[..., 2] - y) * 0.564, (a[..., 0] - y) * 0.713
    if TAPE == "2":
        blood = np.clip((a[..., 0] - np.maximum(a[..., 1], a[..., 2]) - 14) / 40, 0, 1)  # la cámara apenas da color, pero el rojo se queda
        cb, cr = cb * (0.45 + 0.5 * blood) - 2, cr * (0.45 + 0.75 * blood) - 3
    elif TAPE == "3":
        # Videocámara documental a color fría-industrial (menos saturada que la corporativa, con contraste marcado).
        cb, cr = cb * 0.86 + 2, cr * 0.84 - 4
    elif TAPE == "4":
        # Cinta de expediente clasificado: desaturada con contraste frío y tintes pálidos inquietantes.
        a = np.clip((a - 4) * 1.18, 0, 255)
        y = a @ np.array([0.299, 0.587, 0.114], np.float32)
        cb, cr = (a[..., 2] - y) * 0.564 * 0.62 + 3, (a[..., 0] - y) * 0.713 * 0.68 + 1
    elif TAPE == "5":
        # Cinta doméstica cálida de verano (Hi8/VHS 1991): tonos ámbar suaves y negros levantados.
        a = np.clip(a * 1.06 + 4, 0, 255)
        y = a @ np.array([0.299, 0.587, 0.114], np.float32)
        cb, cr = (a[..., 2] - y) * 0.564 * 1.08 - 6, (a[..., 0] - y) * 0.713 * 1.10 + 7
    elif TAPE == "6":
        # Registro nocturno clasificado: azul acero frío desaturado donde el rojo de la sangre permanece vivo.
        a = np.clip((a - 5) * 1.28, 0, 255)
        blood = np.clip((a[..., 0] - np.maximum(a[..., 1], a[..., 2]) - 14) / 38, 0, 1)
        y = a @ np.array([0.299, 0.587, 0.114], np.float32)
        cb = (a[..., 2] - y) * 0.564 * (0.48 + 0.42 * blood) + 4 * (1 - blood)
        cr = (a[..., 0] - y) * 0.713 * (0.48 + 0.85 * blood) - 2 * (1 - blood)
    else:
        cb, cr = cb * 1.12 - 4, cr * 1.12 + 5
    soft = blur_rows(y, 1)
    y = soft + (soft - blur_rows(soft, 4)) * 0.55  # contorno doble del vídeo doméstico
    cb, cr = blur_rows(blur_rows(cb, 9), 5), blur_rows(blur_rows(cr, 9), 5)
    rows = np.arange(H)
    wave_ = np.sin(rows / 47.0 + n * 0.21) * 0.7 + np.interp(rows, np.linspace(0, H, 60), rng.normal(0, 0.45, 60))
    low = rows > H - 11
    wave_[low] += 26 + rng.normal(0, 6, low.sum())
    band = np.zeros(H, np.float32)
    cycle = (n % 260) / 260
    if cycle < 0.24 or damage > 0:  # banda de seguimiento que sube de vez en cuando
        centre = H * (1.1 - cycle * 5) if damage <= 0 else H * rng.random()
        band = np.exp(-((rows - centre) / (10 + 70 * damage)) ** 2).astype(np.float32)
        wave_ += band * rng.normal(0, 5 + 34 * damage, H)
    y, cb, cr = shift_rows(y, wave_), shift_rows(cb, wave_ + 5), shift_rows(cr, wave_ + 5)
    grain = blur_rows(rng.normal(0, 1, (H, W)).astype(np.float32), 1) * 1.7
    y += grain * (7 + 30 * band[:, None] + 60 * damage)
    drop = rng.random((H, W)) < 0.000004 + 0.012 * band[:, None] ** 2
    if drop.any():
        y += blur_rows(drop.astype(np.float32), 9) * 19 * 150
    cb += np.repeat(np.repeat(rng.normal(0, 3.4, (H // 8, W // 16)), 8, 0), 16, 1)
    cr += np.repeat(np.repeat(rng.normal(0, 3.4, (H // 8, W // 16)), 8, 0), 16, 1)
    cb, cr = cb * (1 - band[:, None] * 0.8), cr * (1 - band[:, None] * 0.8)
    y = y * np.where(rows % 2 == 0, 1.0, 0.93)[:, None] * 0.93 + 11
    out = np.stack([y + 1.403 * cr, y - 0.344 * cb - 0.714 * cr, y + 1.773 * cb], -1)
    return np.clip(out, 0, 255).astype(np.uint8)


def frame(job):
    n, (kind, value, at, count, first) = job
    i = n - at
    t = i / FPS
    if kind == "toma":
        im = Image.open(SRC / f"{first + i:05d}.jpg").convert("RGB")
        if TAPE == "1":
            caption(im, CAPTIONS[value], t)
        elif TAPE == "3":
            inspection_osd(im, value, t)
        elif TAPE == "4":
            guest_osd(im, value, t)
        elif TAPE == "5":
            camp_osd(im, value, t)
        elif TAPE == "6":
            butcher_osd(im, value, t)
        else:
            security(im, value, t)
    else:
        im = card(kind, t)
    left = count - i
    damage = 1.0 if kind == "nieve" else 0.0
    if TAPE == "2" and kind == "toma":
        damage = max(damage, 0.7 if i < 3 else 0, 0.8 if left < 4 else 0)
        if value in ("capsula", "mano", "final") and left < 12:
            damage = 1.0
        if value == "final" and any(abs(t - c) < 0.09 for c in (2.2, 3.8, 5.4)):
            damage = 0.9
    if TAPE == "1" and kind == "toma" and (i < 2 or value == "criogenia" and left < 8):
        damage = 0.35
    if TAPE == "3" and kind == "toma":
        if i < 3 or left < 3:
            damage = max(damage, 0.45)
        if value == "viv_perro" and (5.7 <= t <= 5.82 or 6.48 <= t <= 6.6):  # en medio, limpio: es cuando brilla la sonrisa
            damage = max(damage, 0.55)
        if value == "ala_oeste" and (5.2 <= t <= 5.42 or 5.7 <= t <= 5.98 or left < 14):
            damage = max(damage, 0.85)
    if TAPE == "4" and kind == "toma":
        if i < 3 or left < 3:
            damage = max(damage, 0.50)
        if value == "guest_acelera" and (4.15 <= t <= 4.4 or left < 14):
            damage = max(damage, 0.90)
        if value == "guest_registra" and left < 10:
            damage = max(damage, 0.75)
    if TAPE == "5" and kind == "toma":
        if i < 3 or left < 3:
            damage = max(damage, 0.40)
        if value == "f5_cocina_cocinero" and (4.6 <= t <= 4.78):
            damage = max(damage, 0.48)
        if value == "f5_humo_torre" and (t > 6.8 or left < 18):
            damage = max(damage, 0.85 if left < 12 else 0.50)
    if TAPE == "6" and kind == "toma":
        if i < 3 or left < 3:
            damage = max(damage, 0.58)
        if value == "f6_caminata_cocina" and (4.2 <= t <= 4.42 or 6.65 <= t <= 6.88):
            damage = max(damage, 0.85)
        if value == "f6_prueba_despertar" and (2.3 <= t <= 2.52 or 7.3 <= t <= 7.62 or left < 10):
            damage = max(damage, 0.92)
        if value == "f6_cabana8" and (4.1 <= t <= 4.5 or 6.5 <= t <= 6.85):
            damage = max(damage, 0.92)
        if value == "f6_epilogo_vanesa" and (6.8 <= t <= 7.05 or left < 18):
            damage = max(damage, 0.95 if left < 12 else 0.60)
    return tape(im, n, damage).tobytes()


# ---------------- Sonido ----------------

def load(name, rate=1.0):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(next(AUDIO.glob(name + ".*[!a]"))), "-ac", "1", "-ar", str(int(SR / rate)), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32)


def add(mix, sound, at, gain=1.0):
    i = int(at * SR)
    if i >= len(mix) or i < 0:
        return
    part = sound[: len(mix) - i]
    mix[i: i + len(part)] += part * gain


def loop(name, seconds, rate=1.0):
    s = load(name, rate)
    return np.tile(s, int(seconds * SR / len(s)) + 2)[: int(seconds * SR)]


def filtered(a, low, high):
    f = np.fft.rfft(a)
    w = np.fft.rfftfreq(len(a), 1 / SR)
    return np.fft.irfft(f / np.sqrt(1 + (w / high) ** 6) * (w / low) ** 2 / (1 + (w / low) ** 2), len(a))


def tune(seconds):
    """Hilo musical de empresa, compuesto aquí: piano eléctrico, bajo y caja de ritmos blandita."""
    out = np.zeros(int(seconds * SR) + SR * 3)
    beat = 60 / 92

    def note(midi, at, length, gain, bright):
        t = np.arange(int(length * SR)) / SR
        f = 440 * 2 ** ((midi - 69) / 12)
        env = np.exp(-t * 2.1) * np.minimum(1, t * 220) * np.minimum(1, (length - t) * 30)
        add(out, np.sin(2 * np.pi * f * t + bright * np.exp(-t * 5) * np.sin(2 * np.pi * f * 2 * t)) * env, at, gain)

    chords = [(60, 64, 67, 71), (57, 60, 64, 67), (62, 65, 69, 72), (55, 59, 65, 69)]
    lead = [76, 79, 83, 79, 76, 72, 74, 76, 77, 81, 84, 81, 79, 77, 74, 71]
    bar, at = 0, 0.0
    while at < seconds:
        c = chords[bar % 4]
        for hit in (0, 1.5, 2.5):
            for m in c:
                note(m, at + hit * beat, beat * 1.4, 0.055, 1.1)
        note(c[0] - 24, at, beat * 1.8, 0.16, 0.5)
        note(c[2] - 24, at + 2 * beat, beat * 1.6, 0.13, 0.5)
        for k in range(4):
            if bar >= 2:
                note(lead[(bar * 4 + k) % 16], at + (k + (0.5 if k % 2 else 0)) * beat, beat * 1.2, 0.075, 2.0)
            n = np.random.default_rng(bar * 4 + k).normal(0, 1, int(0.05 * SR)) * np.exp(-np.arange(int(0.05 * SR)) / SR * 90)
            add(out, n, at + k * beat, 0.02)
        at += 4 * beat
        bar += 1
    return out[: int(seconds * SR)]


def tune_inspection(seconds):
    """Música synth-documental analógica de los 90 para la Cinta 3: pad frío, arpegio eléctrico suave y pulso bajo."""
    out = np.zeros(int(seconds * SR) + SR * 4)
    beat = 60 / 82

    def pad(midi, at, length, gain):
        t = np.arange(int(length * SR)) / SR
        f = 440 * 2 ** ((midi - 69) / 12)
        env = np.minimum(1, t / 0.45) * np.minimum(1, (length - t) / 0.65)
        sig = (np.sin(2 * np.pi * f * t) * 0.65
               + np.sin(2 * np.pi * f * 1.003 * t) * 0.35
               + np.sin(2 * np.pi * f * 2.0 * t) * 0.14)
        add(out, sig * env, at, gain)

    def bell(midi, at, length, gain):
        t = np.arange(int(length * SR)) / SR
        f = 440 * 2 ** ((midi - 69) / 12)
        env = np.exp(-t * 2.6) * np.minimum(1, t * 180) * np.minimum(1, (length - t) * 25)
        sig = np.sin(2 * np.pi * f * t + 1.3 * np.exp(-t * 4.5) * np.sin(2 * np.pi * f * 3 * t))
        add(out, sig * env, at, gain)

    # Progresión dórica de documental científico (Re menor 9 -> Do maj7 -> Sib maj7 -> La menor 7)
    chords = [(50, 57, 62, 65, 69), (48, 55, 60, 64, 67), (46, 53, 58, 62, 65), (45, 52, 57, 60, 64)]
    arp = [62, 65, 69, 72, 69, 65, 64, 67, 60, 64, 67, 71, 67, 64, 62, 65]
    bar, at = 0, 0.0
    while at < seconds:
        c = chords[bar % 4]
        for m in c[1:]:
            pad(m, at, beat * 4.2, 0.038)
        pad(c[0] - 12, at, beat * 3.9, 0.11)
        for k in range(8):
            if k % 2 == 0 or bar >= 1:
                bell(arp[(bar * 4 + k) % len(arp)], at + k * beat * 0.5, beat * 1.1, 0.048)
        at += 4 * beat
        bar += 1
    return out[: int(seconds * SR)]


def tune_guest(seconds):
    """Tema sombrío de piano analógico lento y dron grave para el Expediente 02 (The Guest)."""
    out = np.zeros(int(seconds * SR) + SR * 4)
    beat = 60 / 64

    def key(midi, at, length, gain):
        t = np.arange(int(length * SR)) / SR
        f = 440 * 2 ** ((midi - 69) / 12)
        env = np.exp(-t * 1.35) * np.minimum(1, t * 140) * np.minimum(1, (length - t) * 18)
        sig = (np.sin(2 * np.pi * f * t) * 0.72
               + np.sin(2 * np.pi * f * 2.002 * t) * 0.20 * np.exp(-t * 2.5)
               + np.sin(2 * np.pi * f * 3.0 * t) * 0.08 * np.exp(-t * 4.0))
        add(out, sig * env, at, gain)

    # Motivo hipnótico minimalista (como un tarareo lento en piano viejo) + dron grave en Re.
    t_all = np.arange(int(seconds * SR)) / SR
    drone = (np.sin(2 * np.pi * 73.42 * t_all) * 0.09
             + np.sin(2 * np.pi * 110.0 * t_all) * 0.045
             + np.sin(2 * np.pi * 146.83 * t_all) * 0.025) * (0.75 + 0.25 * np.sin(2 * np.pi * 0.12 * t_all))
    add(out, drone, 0, 1.0)
    melody = [62, 65, 69, 68, 65, 62, 61, 62, 65, 70, 69, 65, 64, 62, 61, 57]
    bass = [38, 38, 41, 41, 40, 40, 37, 37]
    step, at = 0, 0.0
    while at < seconds:
        if step % 2 == 0:
            key(bass[(step // 2) % len(bass)], at, beat * 3.6, 0.14)
        key(melody[step % len(melody)], at, beat * 2.4, 0.075)
        if step % 4 == 3:
            key(melody[step % len(melody)] + 12, at + beat * 0.5, beat * 1.6, 0.032)
        at += beat * 1.5
        step += 1
    return out[: int(seconds * SR)]


def tune_camp(seconds):
    """Música cálida de guitarra acústica / pad nostálgico en Sol mayor (Cinta 5 · Verano en la 02)."""
    out = np.zeros(int(seconds * SR) + SR * 4)
    beat = 60 / 82

    def pluck(midi, at, length, gain):
        t = np.arange(int(length * SR)) / SR
        f = 440 * 2 ** ((midi - 69) / 12)
        env = np.exp(-t * 2.15) * np.minimum(1, t * 240) * np.minimum(1, (length - t) * 20)
        sig = (np.sin(2 * np.pi * f * t) * 0.66
               + np.sin(2 * np.pi * f * 2.001 * t) * 0.24 * np.exp(-t * 3.0)
               + np.sin(2 * np.pi * f * 3.0 * t) * 0.08 * np.exp(-t * 5.2))
        add(out, sig * env, at, gain)

    def warm_pad(midi, at, length, gain):
        t = np.arange(int(length * SR)) / SR
        f = 440 * 2 ** ((midi - 69) / 12)
        env = np.minimum(1, t / 0.55) * np.minimum(1, (length - t) / 0.75)
        sig = np.sin(2 * np.pi * f * t) * 0.72 + np.sin(2 * np.pi * f * 1.0025 * t) * 0.28
        add(out, sig * env, at, gain)

    # Gmaj7 -> Em7 -> Cmaj7 -> Dadd9
    chords = [
        (43, 55, 59, 62, 66),
        (40, 52, 55, 59, 62),
        (48, 55, 60, 64, 67),
        (50, 57, 62, 64, 66),
    ]
    melody = [74, 71, 67, 69, 71, 74, 76, 74, 71, 67, 64, 67, 69, 71, 69, 66]
    bar, at = 0, 0.0
    while at < seconds:
        c = chords[bar % 4]
        warm_pad(c[0], at, beat * 4.4, 0.095)
        for m in c[2:]:
            warm_pad(m, at, beat * 4.2, 0.025)
        pattern = [c[1], c[2], c[3], c[4], c[3], c[2], c[4], c[3]]
        for k, m in enumerate(pattern):
            pluck(m, at + k * beat * 0.5, beat * 1.65, 0.062 if k % 2 == 0 else 0.044)
        if bar >= 1:
            pluck(melody[(bar * 2) % len(melody)], at, beat * 2.1, 0.068)
            pluck(melody[(bar * 2 + 1) % len(melody)], at + beat * 2.0, beat * 2.1, 0.060)
        at += 4 * beat
        bar += 1
    return out[: int(seconds * SR)]


def tune_butcher(seconds):
    """Banda sonora industrial-oscura para el Expediente 08 (The Butcher): pulso subgrave, cadena metálica y cuerdas disonantes."""
    out = np.zeros(int(seconds * SR) + SR * 4)
    rng = np.random.default_rng(808)
    beat = 60 / 68

    t_all = np.arange(int(seconds * SR)) / SR
    sub = (np.sin(2 * np.pi * 55.0 * t_all) * 0.11
           + np.sin(2 * np.pi * 82.41 * t_all) * 0.055
           + np.sin(2 * np.pi * 58.27 * t_all) * 0.042 * (0.5 + 0.5 * np.sin(2 * np.pi * 0.13 * t_all)))
    add(out, sub * (0.70 + 0.30 * np.sin(2 * np.pi * 0.09 * t_all)), 0, 1.0)

    def thump(at, gain):
        n = int(0.45 * SR)
        x = np.arange(n) / SR
        s = np.sin(2 * np.pi * (92 * np.exp(-x * 11) + 38) * x) * np.exp(-x * 7.5)
        add(out, s, at, gain)

    def clang(at, gain, pitch=1.0):
        n = int(1.3 * SR)
        x = np.arange(n) / SR
        hit = (np.sin(2 * np.pi * 392 * pitch * x) * 0.35
               + np.sin(2 * np.pi * 614 * pitch * x) * 0.25
               + np.sin(2 * np.pi * 972 * pitch * x) * 0.15) * np.exp(-x * 3.8)
        scrape = filtered(rng.normal(0, 1, n), 1200, 4200) * np.exp(-x * 11.0) * 0.25
        add(out, (hit + scrape), at, gain)

    def bowed(midi, at, length, gain):
        t = np.arange(int(length * SR)) / SR
        f = 440 * 2 ** ((midi - 69) / 12)
        env = np.minimum(1, t / 0.85) * np.minimum(1, (length - t) / 0.95)
        sig = np.sin(2 * np.pi * f * t) * 0.65 + np.sin(2 * np.pi * f * 1.004 * t) * 0.35 + np.sin(2 * np.pi * f * 2.0 * t) * 0.14
        add(out, sig * env, at, gain)

    notes = [(45, 52, 57), (46, 52, 58), (45, 51, 57), (41, 48, 53)]
    bar, at = 0, 0.0
    while at < seconds:
        chord = notes[bar % 4]
        for m in chord:
            bowed(m + 12, at, beat * 4.2, 0.030)
        thump(at, 0.24)
        thump(at + beat * 1.45, 0.16)
        if bar % 2 == 1:
            clang(at + beat * 2.5, 0.09, 0.92 + (bar % 3) * 0.08)
        at += 4 * beat
        bar += 1
    return out[: int(seconds * SR)]


def bent(a, seconds, stops):
    """Velocidad de la cinta: stops = [(segundo, velocidad)], con el temblor de siempre."""
    t = np.arange(int(seconds * SR)) / SR
    speed = np.interp(t, *zip(*stops)) * (1 + 0.004 * np.sin(2 * np.pi * 0.7 * t) + 0.0015 * np.sin(2 * np.pi * 6.1 * t))
    return np.interp(np.cumsum(speed), np.arange(len(a)), a, right=0)


def sound(shots, total):
    seconds = total / FPS
    mix = np.zeros(int(seconds * SR))
    at = {v if k == "toma" else k: s / FPS for k, v, s, _, _ in shots}
    rng = np.random.default_rng(5)
    if TAPE == "3":
        # Sonido documental de cámara de mano: zumbido de cinta, pasos, maquinaria real y clics de pausa/REC.
        hum = np.arange(len(mix)) / SR
        mix += 0.012 * np.sin(2 * np.pi * 60 * hum) + 0.006 * np.sin(2 * np.pi * 120 * hum)
        add(mix, loop("ambiente_fondo", seconds), 0, 0.28)
        step = [load(f"bosque_paso_{i}", 1.25) for i in range(1, 7)]

        def steps(start, end, every, gain):
            t, i = start, 0
            while t < end:
                add(mix, step[i % 6], t, gain)
                t += every
                i += 1

        def cam_click(at_s):
            n = int(0.06 * SR)
            x = np.arange(n) / SR
            cl = rng.normal(0, 1, n) * np.exp(-x * 110) + np.sin(2 * np.pi * 920 * x) * np.exp(-x * 95) * 0.5
            add(mix, cl, at_s, 0.28)

        for k, _, s, _, _ in shots:
            if k in ("toma", "cierre"):
                cam_click(s / FPS)

        # 1. Recepción del Bioterio: pasos del mozo con caja.
        steps(at["viv_recepcion"] + 0.2, at["viv_recepcion"] + 4.8, 0.52, 0.28)
        # 2. Galería de jaulas: pasos del operador caminando y eco metálico lejano.
        steps(at["viv_galeria"] + 0.1, at["viv_galeria"] + 6.0, 0.56, 0.32)
        add(mix, load("compuerta_suelta", 1.2)[: SR // 2], at["viv_galeria"] + 3.2, 0.16)
        # 3. Corrales y comedor: sirena/comedero echando pienso real + resoplido del Cabrío al fondo.
        c = at["viv_comedor"]
        add(mix, load("comedero_sirena"), c + 0.45, 0.48)
        add(mix, load("cabrio_resoplido_1", 0.9), c + 5.1, 0.34)
        # 4. Corral norte (Dogdi): jadeo tranquilo, gruñido suave/ladrido contenido en el parpadeo de luz.
        c = at["viv_perro"]
        add(mix, loop("perro_jadeo", 5.2), c + 0.3, 0.28)
        add(mix, load("perro_paso_1"), c + 3.7, 0.24)
        add(mix, load("perro_grunido_1", 0.95), c + 5.65, 0.42)
        # 5. Quirófano veterinario: ambiente clínico + ladrido lejano fuera de la sala.
        c = at["viv_quirofano"]
        add(mix, load("perro_lejos_1", 1.0), c + 4.1, 0.32)
        # 6. Cámara frigorífica: zumbido grave de refrigeración + pasos lentos + rasguño leve al fondo.
        c = at["viv_frigorifica"]
        t_f = np.arange(int(6.0 * SR)) / SR
        add(mix, 0.055 * np.sin(2 * np.pi * 88 * t_f) + 0.025 * np.sin(2 * np.pi * 176 * t_f), c, 1.0)
        steps(c + 0.2, c + 3.6, 0.58, 0.26)
        add(mix, load("perro_unas_1", 0.9), c + 3.8, 0.22)
        # 7. Muelle de carga: pasos en nave amplia y eco industrial.
        c = at["muelle"]
        steps(c + 0.2, c + 4.4, 0.50, 0.30)
        add(mix, load("compuerta_suelta", 0.85)[: int(0.8 * SR)], c + 3.9, 0.24)
        # 8. Sótano · Bombas de achique: grabación real de bombas en marcha + dos golpes pesados tras el muro.
        c = at["sotano_achique"]
        add(mix, loop("achique_marcha", 6.8), c + 0.1, 0.52)
        add(mix, load("huesped_golpe", 0.72), c + 4.55, 0.65)
        add(mix, load("huesped_golpe", 0.68), c + 5.45, 0.72)
        # 9. Ala oeste · Terapia: pasos, zumbido de tubo que falla y golpe seco al aparecer el Observador.
        c = at["ala_oeste"]
        steps(c + 0.3, c + 4.2, 0.54, 0.26)
        add(mix, load("compuerta_suelta", 1.15)[: SR // 3], c + 5.2, 0.35)
        add(mix, load("observador_golpe", 0.95), c + 5.3, 0.52)
        add(mix, load("compuerta_suelta", 1.1)[: SR // 3], c + 5.72, 0.42)
        add(mix, load("observador_abre", 0.95), c + 6.35, 0.48)
        # Canción synth-documental analógica de fondo, con ligero wow & flutter que decae al final en el Ala Oeste.
        song = tune_inspection(seconds + 4)
        a0, dip_dog, dip_end, fin = at["ficha"], at["viv_perro"] + 5.75, at["ala_oeste"] + 5.2, at["cierre"]
        music = bent(song, seconds - a0, [
            (0, 0.35), (0.6, 1.0),
            (dip_dog - a0 - 0.2, 1.0), (dip_dog - a0 + 0.1, 0.90), (dip_dog - a0 + 0.7, 1.0),
            (dip_end - a0 - 0.2, 1.0), (dip_end - a0 + 0.2, 0.86),
            (fin - a0 + 0.8, 0.78), (fin - a0 + 3.6, 0.42), (fin - a0 + 4.7, 0.12),
        ])
        add(mix, music, a0, 0.72)
        # Cierre: zumbido apagándose + golpe leve al final.
        add(mix, load("huesped_golpe", 0.75), at["cierre"] + 3.4, 0.35)
    elif TAPE == "4":
        # Expediente 02 (The Guest): tema lento de piano analógico + tarareo y sonidos propios de El Huésped (sin voces humanas).
        hum = np.arange(len(mix)) / SR
        mix += 0.012 * np.sin(2 * np.pi * 60 * hum)
        add(mix, loop("ambiente_fondo", seconds), 0, 0.34)
        song = tune_guest(seconds + 4)
        a0, accel, end_t = at["exp02_inicio"], at["guest_acelera"] + 3.2, at["exp02_fin"]
        music = bent(song, seconds - a0, [
            (0, 0.4), (0.7, 1.0),
            (accel - a0, 1.0), (accel - a0 + 2.8, 0.92),
            (end_t - a0 + 1.0, 0.85), (end_t - a0 + 4.2, 0.48), (end_t - a0 + 5.1, 0.15),
        ])
        add(mix, music, a0, 0.88)
        step = [load(f"bosque_paso_{i}", 1.2) for i in range(1, 7)]

        def steps(start, end, every, gain):
            t, i = start, 0
            while t < end:
                add(mix, step[i % 6], t, gain)
                t += every
                i += 1

        def slide_click(at_s):
            n = int(0.055 * SR)
            x = np.arange(n) / SR
            cl = rng.normal(0, 1, n) * np.exp(-x * 130) + np.sin(2 * np.pi * 760 * x) * np.exp(-x * 110) * 0.4
            add(mix, cl, at_s, 0.26)

        for k, _, s, _, _ in shots:
            if k in ("toma", "exp02_fin"):
                slide_click(s / FPS)

        # 1. Foto de personal: flash sutil de cámara y silencio tenso al hacer zoom.
        c = at["guest_foto"]
        click = rng.normal(0, 1, int(0.03 * SR)) * np.exp(-np.arange(int(0.03 * SR)) / SR * 160)
        add(mix, click, c + 1.4, 0.55)
        add(mix, load("huesped_golpe", 0.75), c + 3.7, 0.25)
        # 2. Bata en quirófano: respiración/ambiente frío y paso lento.
        c = at["guest_bata"]
        steps(c + 2.5, c + 5.5, 0.78, 0.28)
        add(mix, load("huesped_llamada", 0.92), c + 3.2, 0.36)
        # 3. Se asoma en pasillo: pasos del químico alejándose y pasos lentos detrás.
        c = at["guest_asoma"]
        steps(c + 0.1, c + 4.8, 0.52, 0.28)
        add(mix, load("huesped_llamada", 0.98), c + 3.6, 0.42)
        # 4. Celda 02: tarareo inquietante y golpe en el cristal al acercarse.
        c = at["guest_celda"]
        add(mix, load("huesped_llamada", 0.95), c + 0.6, 0.52)
        add(mix, load("huesped_golpe", 0.85), c + 6.1, 0.52)
        # 5. Acelera en pasillo: pasos que se aceleran progresivamente + alarido al final.
        c = at["guest_acelera"]
        steps(c + 0.2, c + 2.6, 0.62, 0.30)
        steps(c + 2.7, c + 4.4, 0.36, 0.45)
        steps(c + 4.5, c + 6.4, 0.20, 0.65)
        add(mix, load("huesped_alarido", 0.96), c + 5.5, 0.58)
        add(mix, load("huesped_captura_golpe", 0.9), c + 6.55, 0.55)
        # 6. Registra escondites: pasos pausados en dormitorios + alarido contenido al inclinarse hacia cámara.
        c = at["guest_registra"]
        steps(c + 0.2, c + 3.5, 0.72, 0.32)
        add(mix, load("huesped_llamada", 0.88), c + 1.0, 0.42)
        add(mix, load("huesped_grito", 0.85), c + 4.8, 0.45)
        # Cierre: golpe grave lejano.
        add(mix, load("huesped_golpe", 0.7), at["exp02_fin"] + 3.6, 0.40)
    elif TAPE == "5":
        # Verano en la 02: videocámara cálida de campamento con guitarra acústica, hoguera, viento y presagio del cocinero.
        hum = np.arange(len(mix)) / SR
        mix += 0.009 * np.sin(2 * np.pi * 60 * hum)
        add(mix, loop("bosque_viento", seconds), 0, 0.20)
        step = [load(f"bosque_paso_{i}", 1.15) for i in range(1, 7)]

        def steps(start, end, every, gain):
            t, i = start, 0
            while t < end:
                add(mix, step[i % 6], t, gain)
                t += every
                i += 1

        def cam_click(at_s):
            n = int(0.055 * SR)
            x = np.arange(n) / SR
            cl = rng.normal(0, 1, n) * np.exp(-x * 120) + np.sin(2 * np.pi * 880 * x) * np.exp(-x * 100) * 0.4
            add(mix, cl, at_s, 0.22)

        for k, _, s, _, _ in shots:
            if k in ("toma", "f5_cierre"):
                cam_click(s / FPS)

        # Música cálida que empieza en el rótulo y se ralentiza/oscurece en el final.
        song = tune_camp(seconds + 4)
        a0, cook, end_shot, fin = at["f5_inicio"], at["f5_cocina_cocinero"], at["f5_humo_torre"], at["f5_cierre"]
        music = bent(song, seconds - a0, [
            (0, 0.45), (0.8, 1.0),
            (cook - a0, 1.0), (cook - a0 + 2.5, 0.94), (cook - a0 + 6.5, 1.0),
            (end_shot - a0 + 2.0, 0.96), (end_shot - a0 + 5.0, 0.80),
            (fin - a0 + 1.0, 0.72), (fin - a0 + 3.8, 0.36), (fin - a0 + 4.9, 0.12),
        ])
        add(mix, music, a0, 0.95)

        add(mix, loop("camioneta_ralenti", 7.6), at["f5_llegada"], 0.16)
        steps(at["f5_llegada"] + 0.3, at["f5_llegada"] + 4.5, 0.56, 0.22)
        add(mix, loop("bosque_hoguera", 9.8), at["f5_hoguera_abuelo"], 0.38)
        steps(at["f5_sendero_paseo"] + 0.1, at["f5_sendero_paseo"] + 8.1, 0.54, 0.26)
        add(mix, loop("bosque_viento", 8.6), at["f5_torre_vigia"], 0.26)
        steps(at["f5_comedor_vida"] + 0.2, at["f5_comedor_vida"] + 5.5, 0.56, 0.20)
        # Cocina: se presagia el cocinero con un resoplido suave y grave.
        c = at["f5_cocina_cocinero"]
        steps(c + 0.2, c + 3.2, 0.58, 0.24)
        add(mix, load("cerdo_resoplido_1", 0.92), c + 4.6, 0.42)
        add(mix, load("cerdo_olfateo", 0.88), c + 6.1, 0.30)
        add(mix, loop("bosque_hoguera", 8.6), at["f5_colonia_noche"], 0.36)
        # Búnker: comienzan las primeras gotas.
        c = at["f5_bunker_aviso"]
        add(mix, loop("bosque_lluvia", 7.8), c, 0.24)
        steps(c + 0.2, c + 4.8, 0.52, 0.26)
        # Última noche: lluvia ligera, rama rota y chillido lejano cuando se levanta la silueta.
        c = at["f5_humo_torre"]
        add(mix, loop("bosque_lluvia", 9.6), c, 0.20)
        add(mix, load("bosque_rama_1"), c + 3.2, 0.42)
        add(mix, load("cerdo_lejos_1", 0.92), c + 5.8, 0.46)
        add(mix, load("cerdo_resoplido_2", 0.85), c + 7.9, 0.38)
        add(mix, load("huesped_golpe", 0.72), fin + 3.2, 0.30)
    elif TAPE == "6":
        # Expediente 08 (The Butcher): lluvia, niebla, banda industrial-oscura y grabaciones reales de cerdo CC0.
        hum = np.arange(len(mix)) / SR
        mix += 0.015 * np.sin(2 * np.pi * 60 * hum)
        add(mix, loop("ambiente_fondo", seconds), 0, 0.30)
        step = [load(f"bosque_paso_{i}", 1.15) for i in range(1, 7)]

        def steps(start, end, every, gain):
            t, i = start, 0
            while t < end:
                add(mix, step[i % 6], t, gain)
                t += every
                i += 1

        def flesh(t, gain=1.0, deep=1.0):
            n = int(0.42 * SR)
            x = np.arange(n) / SR
            wet = filtered(rng.normal(0, 1, n), 480, 2500) * np.exp(-x * 9) * (0.35 + 0.65 * (np.interp(x, np.linspace(0, 0.42, 26), rng.random(26)) > 0.45))
            thump = np.sin(2 * np.pi * (145 * np.exp(-x * 16) + 58) * x) * np.exp(-x * 14)
            add(mix, wet * 0.52 + thump * 0.95 * deep, t, gain)

        def slide_click(at_s):
            n = int(0.055 * SR)
            x = np.arange(n) / SR
            cl = rng.normal(0, 1, n) * np.exp(-x * 125) + np.sin(2 * np.pi * 720 * x) * np.exp(-x * 105) * 0.45
            add(mix, cl, at_s, 0.28)

        for k, _, s, _, _ in shots:
            if k in ("toma", "f6_cierre"):
                slide_click(s / FPS)

        song = tune_butcher(seconds + 4)
        a0, quiet, wake, fin = at["f6_inicio"], at["f6_prueba_quietud"], at["f6_prueba_despertar"], at["f6_cierre"]
        music = bent(song, seconds - a0, [
            (0, 0.45), (0.8, 1.0),
            (quiet - a0, 0.92), (quiet - a0 + 8.5, 0.85),
            (wake - a0 + 2.0, 1.0), (wake - a0 + 7.5, 1.05),
            (fin - a0 + 1.0, 0.82), (fin - a0 + 4.4, 0.42), (fin - a0 + 5.2, 0.14),
        ])
        add(mix, music, a0, 0.86)

        # 1. Búnker: hocico y resoplido junto a los tanques.
        c = at["f6_intro_bunker"]
        add(mix, loop("cerdo_hozar", 4.5), c + 0.5, 0.36)
        add(mix, load("cerdo_olfateo"), c + 4.2, 0.48)
        add(mix, load("cerdo_grunido_1", 0.92), c + 6.2, 0.52)
        add(mix, load("cerdo_cadena_1"), c + 7.4, 0.38)
        # 2. Cocina / cámara fría: golpes pesados y cadena en la puerta de acero.
        c = at["f6_caminata_cocina"]
        steps(c + 0.1, c + 3.1, 0.34, 0.36)
        add(mix, load("cerdo_aviso", 0.94), c + 2.3, 0.50)
        add(mix, load("compuerta_suelta", 0.82), c + 4.2, 0.72)
        add(mix, load("cerdo_grunido_4", 0.9), c + 4.35, 0.58)
        add(mix, load("cerdo_cadena_2"), c + 5.3, 0.46)
        add(mix, load("compuerta_suelta", 0.76), c + 6.7, 0.84)
        add(mix, load("cerdo_chillido_2", 0.9), c + 6.8, 0.62)
        # 3. Ensayo 08-B · Quietud: lluvia constante, pasos pesados de pezuña y olfateo pasando de largo.
        c = at["f6_prueba_quietud"]
        add(mix, loop("bosque_lluvia", 10.6), c, 0.40)
        add(mix, loop("aturdido_respiracion", 6.2), c + 2.6, 0.40)
        for i in range(9):
            add(mix, load(f"cerdo_paso_{(i % 3) + 1}"), c + 0.6 + i * 0.95, 0.38)
        add(mix, load("cerdo_olfateo"), c + 4.3, 0.65)
        add(mix, load("cerdo_grunido_2", 0.88), c + 4.9, 0.52)
        add(mix, load("cerdo_cadena_3"), c + 6.8, 0.36)
        # 4. Ensayo 08-C · Despertar: carreras, chillido al levantarse, carga y golpe brutal.
        c = at["f6_prueba_despertar"]
        add(mix, loop("bosque_lluvia", 11.6), c, 0.42)
        steps(c, c + 3.5, 0.22, 0.48)
        add(mix, load("bosque_rama_2"), c + 1.2, 0.52)
        add(mix, load("cerdo_aviso", 0.95), c + 1.4, 0.68)
        add(mix, load("cerdo_chillido_1", 0.96), c + 2.35, 0.84)
        for i in range(6):
            add(mix, load(f"cerdo_paso_{(i % 3) + 1}"), c + 4.35 + i * 0.34, 0.58)
        add(mix, load("cerdo_resuello"), c + 4.6, 0.55)
        add(mix, load("cerdo_captura_golpe"), c + 7.35, 1.05)
        flesh(c + 7.38, 1.25, 1.4)
        add(mix, load("cerdo_captura_grito"), c + 7.55, 0.88)
        flesh(c + 8.3, 0.85, 1.1)
        # 5. Matadero: lluvia fuerte, cadenas y resuello.
        c = at["f6_matadero"]
        add(mix, loop("bosque_lluvia", 10.6), c, 0.48)
        add(mix, load("cerdo_cadena_1"), c + 1.8, 0.58)
        add(mix, load("cerdo_cadena_2"), c + 4.1, 0.54)
        add(mix, load("cerdo_resuello"), c + 4.8, 0.50)
        add(mix, load("cerdo_grunido_7", 0.86), c + 6.8, 0.60)
        add(mix, load("cerdo_resoplido_4", 0.9), c + 8.6, 0.48)
        # 6. Cabaña 8: pasos sobre madera, silencio al apagarse la luz, golpe y sangre.
        c = at["f6_cabana8"]
        add(mix, loop("bosque_lluvia", 10.1), c, 0.22)
        steps(c + 0.1, c + 3.4, 0.56, 0.32)
        add(mix, load("compuerta_suelta", 1.1)[: SR // 3], c + 4.1, 0.48)
        add(mix, load("cerdo_grunido_5", 0.88), c + 4.5, 0.62)
        add(mix, load("cerdo_captura_golpe"), c + 6.55, 1.0)
        flesh(c + 6.58, 1.15, 1.35)
        add(mix, load("cerdo_chillido_4", 0.92), c + 6.72, 0.78)
        # 7. Ronda de Andrés: lluvia, chillido lejano y retirada rápida.
        c = at["f6_andres_reloj"]
        add(mix, loop("bosque_lluvia", 9.6), c, 0.32)
        add(mix, load("cerdo_lejos_2", 0.94), c + 3.45, 0.70)
        add(mix, load("bosque_rama_3"), c + 4.8, 0.40)
        steps(c + 5.8, c + 9.2, 0.30, 0.42)
        # 8. Cámara vacía: silencio frío y un último gruñido lejano.
        c = at["f6_camara_vacia"]
        t_f = np.arange(int(9.5 * SR)) / SR
        add(mix, 0.040 * np.sin(2 * np.pi * 84 * t_f) + 0.018 * np.sin(2 * np.pi * 168 * t_f), c, 1.0)
        add(mix, load("cerdo_grunido_10", 0.84), c + 5.6, 0.38)
        add(mix, load("compuerta_suelta", 0.95)[: SR // 2], c + 7.4, 0.34)
        # 9. Epílogo Vanesa: lluvia intensa, pasos, se gira y gruñido/chillido final.
        c = at["f6_epilogo_vanesa"]
        add(mix, loop("bosque_lluvia", 11.1), c, 0.46)
        steps(c + 0.2, c + 3.8, 0.56, 0.30)
        add(mix, load("cerdo_cadena_3"), c + 4.8, 0.48)
        add(mix, load("cerdo_grunido_8", 0.85), c + 6.8, 0.64)
        add(mix, load("cerdo_chillido_5", 0.9), c + 8.6, 0.68)
        add(mix, load("huesped_golpe", 0.68), fin + 3.6, 0.48)
    elif TAPE == "1":
        # Lo que se oye por debajo de la música en las salas nuevas.
        for i in range(5):
            add(mix, load(f"bosque_paso_{i + 1}", 1.25), at["almacen"] + 0.1 + i * 0.55, 0.22)
        add(mix, load("cabrio_embestida_1", 0.85), at["corrales"] + 3.3, 0.22)
        song = tune(seconds + 4)
        a, wake, flash, bye = at["titulo"], at["criogenia"] + 6.55, at["grupo"] + 5.16, at["despedida"]
        music = bent(song, seconds - a, [(0, 0.2), (0.5, 1), (wake - a - 0.3, 1), (wake - a + 0.1, 0.55), (wake - a + 0.8, 1), (flash - a, 1), (flash - a + 0.5, 0.86), (bye - a + 1.2, 0.80), (bye - a + 3.6, 0.35), (bye - a + 4.8, 0.05)])
        add(mix, music, a, 1.0)
        add(mix, loop("ambiente_fondo", 8), at["contencion"], 0.35)
        add(mix, load("huesped_golpe"), at["contencion"] + 4.6, 0.35)
        click = rng.normal(0, 1, int(0.03 * SR)) * np.exp(-np.arange(int(0.03 * SR)) / SR * 160)
        add(mix, click, flash, 0.7)
        t = np.arange(int(1.6 * SR)) / SR
        add(mix, np.sin(2 * np.pi * (2600 + 1900 * t) * t) * 0.05 * np.minimum(1, t * 3), flash + 0.1)  # el flash recargando
        for k in range(3):
            add(mix, load("huesped_golpe", 0.8), bye + 3.1 + k * 0.45, 0.55)
    else:
        hum = np.arange(len(mix)) / SR
        mix += 0.018 * np.sin(2 * np.pi * 100 * hum) + 0.008 * np.sin(2 * np.pi * 200 * hum)
        add(mix, loop("ambiente_fondo", seconds), 0, 0.5)
        step = [load(f"bosque_paso_{i}", 1.25) for i in range(1, 7)]

        def steps(start, end, every, gain):
            t, i = start, 0
            while t < end:
                add(mix, step[i % 6], t, gain)
                t += every
                i += 1

        def flesh(t, gain=1.0, deep=1.0):
            """Carne: un golpe sordo y un desgarro húmedo, distinto cada vez."""
            n = int(0.42 * SR)
            x = np.arange(n) / SR
            wet = filtered(rng.normal(0, 1, n), 500, 2600) * np.exp(-x * 9) * (0.35 + 0.65 * (np.interp(x, np.linspace(0, 0.42, 26), rng.random(26)) > 0.45))
            thump = np.sin(2 * np.pi * (150 * np.exp(-x * 16) + 62) * x) * np.exp(-x * 15)
            add(mix, wet * 0.55 + thump * 0.9 * deep, t, gain)

        def tearing(start, end, every, gain):
            t = start
            while t < end:
                flesh(t, gain * rng.uniform(0.8, 1.15))
                t += every

        c = at["ronda"]
        steps(c + 0.2, c + 3.1, 0.54, 0.35)
        add(mix, load("huesped_golpe", 0.8), c + 3.75, 0.45)
        c = at["capsula"]
        for t in (1.2, 2.5, 2.85):
            add(mix, load("huesped_golpe", 0.9), c + t, 0.9)
        for i in range(3):
            add(mix, load(f"pisada_cristal_{i + 1}"), c + 3.5 + i * 0.09, 1.6)
        add(mix, load("trepador_captura_golpe"), c + 3.55, 1.0)
        add(mix, load("tubo_grito"), c + 3.65, 0.8)
        add(mix, load("trepador_captura_grito"), c + 4.2, 0.9)
        tearing(c + 4.25, c + 6.5, 0.28, 0.75)
        add(mix, load("trepador_huida"), c + 6.8, 0.7)
        c = at["sensor"]
        steps(c + 0.05, c + 0.9, 0.55, 0.4)
        for t in (1.5, 2.5, 3.4, 6.2):
            add(mix, load("compuerta_suelta")[: SR // 3], c + t, 0.3)
        add(mix, load("observador_golpe"), c + 2.75, 0.6)
        add(mix, load("aturdido_respiracion", 1.35), c + 1.7, 0.7)
        add(mix, load("huesped_grito"), c + 3.65, 0.55)
        flesh(c + 4.3, 0.7)
        flesh(c + 5.2, 1.3, 1.4)
        flesh(c + 5.33, 1.0)
        add(mix, load("huesped_captura_golpe"), c + 6.35, 0.8)
        add(mix, load("observador_abre"), c + 6.7, 0.6)
        c = at["almacen"]
        steps(c, c + 2.3, 0.52, 0.4)
        for t in (1.2, 2.4):
            add(mix, load("compuerta_suelta")[: SR // 3], c + t, 0.3)
        add(mix, load("huesped_golpe", 1.2), c + 1.45, 0.35)  # las patas en la balda
        add(mix, load("huesped_golpe", 1.35), c + 2.55, 0.45)
        add(mix, load("aturdido_respiracion", 1.4), c + 2.6, 0.7)
        add(mix, load("trepador_captura_golpe"), c + 3.65, 0.9)
        add(mix, load("tubo_grito", 0.9), c + 3.8, 0.7)
        add(mix, load("compuerta_suelta", 1.4)[: SR // 3], c + 4.15, 0.5)  # la caja contra el suelo
        flesh(c + 4.7, 0.8)
        flesh(c + 5.7, 1.4, 1.5)
        flesh(c + 5.83, 1.0)
        add(mix, load("huesped_captura_golpe"), c + 6.2, 0.9)
        add(mix, load("trepador_captura_grito"), c + 6.45, 0.9)
        tearing(c + 6.95, c + 8.0, 0.25, 0.8)
        c = at["celda"]
        add(mix, load("compuerta_suelta"), c + 1.55, 0.6)
        add(mix, load("huesped_alarido"), c + 3.0, 0.7)
        add(mix, load("tubo_grito", 0.92), c + 3.8, 0.6)
        for i, t in enumerate((5.5, 6.22, 6.94)):
            add(mix, load("huesped_captura_golpe"), c + t, 1.0)
            flesh(c + t, 1.0 + i * 0.15, 1.5)
        c = at["laboratorio"]
        add(mix, load("compuerta_suelta", 0.7), c + 0.85, 0.9)
        t = np.arange(int((at["final"] - c - 1.5) * SR)) / SR
        siren = np.sign(np.sin(2 * np.pi * np.where(t % 1.2 < 0.6, 620, 470) * t)) * 0.030
        add(mix, siren, c + 1.3)
        steps(c, c + 3.0, 0.17, 0.55)
        add(mix, load("rastreador_rugido"), c + 2.0, 0.9)
        flesh(c + 3.05, 0.9)
        add(mix, load("rastreador_captura_grito"), c + 3.2, 0.9)
        add(mix, load("tubo_grito", 0.88), c + 4.7, 0.6)
        add(mix, load("rastreador_captura_golpe"), c + 5.4, 1.0)
        tearing(c + 5.65, c + 8.05, 0.25, 0.8)
        c = at["huida"]
        steps(c, c + 0.85, 0.17, 0.6)
        for i in range(17):  # él con los puños y ella con las palmas: una mano cada 0,18 s
            add(mix, load("huesped_golpe", 0.9 if i % 2 == 0 else 1.25), c + 0.95 + i * 0.18, 0.6 if i % 2 == 0 else 0.35)
        for t in (2.39, 3.47):
            add(mix, load("pisada_cristal_2"), c + t, 0.7)
        add(mix, load("aturdido_respiracion", 1.6), c + 0.2, 0.7)
        for i in range(9):
            add(mix, step[i % 6], c + 1.9 + i * 0.23, 0.3 + i * 0.07)
        add(mix, load("cabrio_embestida_1"), c + 2.5, 0.9)
        add(mix, load("cabrio_captura_golpe"), c + 3.98, 1.2)
        flesh(c + 4.0, 1.5, 1.6)
        flesh(c + 4.12, 1.1)
        add(mix, load("cabrio_captura_grito"), c + 4.2, 0.9)
        for i in range(7):
            add(mix, load("huesped_golpe", 1.2), c + 4.4 + i * 0.21, 0.4)
        add(mix, load("tubo_grito", 1.05), c + 4.7, 0.7)
        for i, t in enumerate((6.44, 7.24)):
            add(mix, load("huesped_golpe", 0.75), c + t, 1.0)
            add(mix, load("pisada_cristal_2"), c + t + 0.02, 1.0)
            flesh(c + t, 1.3 + i * 0.2, 1.4)
        c = at["jaulas"]
        steps(c, c + 4.0, 0.62, 0.75)
        add(mix, load("aturdido_respiracion", 1.35), c + 0.1, 0.55)
        add(mix, load("aturdido_respiracion", 1.5), c + 3.6, 0.7)
        add(mix, load("cabrio_embestida_1"), c + 5.0, 0.9)
        add(mix, load("tubo_grito", 0.86), c + 5.7, 0.7)
        for i in range(4):  # la cabeza contra los barrotes
            t = c + 5.6 + (i + 0.75) * 0.62
            add(mix, load("compuerta_suelta", 1.25)[: SR // 2], t, 0.6)
            add(mix, load("huesped_golpe", 0.75), t, 0.9)
            flesh(t, 1.0 + i * 0.12, 1.4)
        add(mix, load("cabrio_captura_grito"), c + 8.3, 0.7)
        c = at["pasillo_alto"]
        steps(c, c + 3.3, 0.18, 0.55)
        add(mix, load("aturdido_respiracion", 1.6), c + 0.2, 0.7)
        for i, t in enumerate((0.5, 1.6, 2.7, 3.7)):  # cada lámpara que se apaga, más cerca
            add(mix, load("compuerta_suelta", 1.1)[: SR // 3], c + t, 0.35 + i * 0.13)
        add(mix, load("tubo_grito", 1.08), c + 1.9, 0.5)
        add(mix, load("huesped_alarido", 0.9), c + 4.0, 0.6)
        c = at["quirofano"]
        steps(c, c + 1.0, 0.32, 0.45)
        add(mix, load("aturdido_respiracion", 1.5), c + 0.3, 0.9)
        add(mix, load("compuerta_suelta")[: SR // 3], c + 2.6, 0.5)
        add(mix, load("huesped_alarido"), c + 3.7, 0.7)
        add(mix, load("tubo_grito", 1.05), c + 4.1, 0.7)
        for i in range(3):
            t = c + 4.7 + (i + 0.28) * 0.68
            add(mix, load("huesped_captura_golpe"), t, 1.0)
            flesh(t, 1.0 + i * 0.15, 1.5)
        tearing(c + 6.8, c + 8.2, 0.24, 0.8)
        add(mix, load("huesped_grito"), c + 8.2, 0.6)
        c = at["mano"]
        steps(c, c + 3.2, 0.29, 0.9)
        add(mix, load("aturdido_respiracion", 1.5), c, 1.1)
        add(mix, load("rastreador_rugido"), c + 1.3, 0.8)
        flesh(c + 3.05, 0.8)
        add(mix, load("rastreador_captura_grito"), c + 3.15, 0.85)
        add(mix, load("aturdido_respiracion", 1.7), c + 4.0, 0.9)
        tearing(c + 5.2, c + 6.4, 0.23, 0.7)
        add(mix, load("rastreador_grito"), c + 7.0, 0.9)
        add(mix, load("trepador_captura_golpe"), c + 7.95, 1.3)
        add(mix, load("aturdido_respiracion", 1.8), c + 8.1, 0.9)
        add(mix, load("tubo_grito", 1.06), c + 8.7, 0.8)
        add(mix, load("trepador_captura_grito", 1.05), c + 9.7, 0.9)
        tearing(c + 9.7, c + 11.5, 0.22, 0.95)
        add(mix, load("rastreador_rugido", 0.85), c + 11.7, 0.8)
        c = at["final"]
        mix[int(c * SR):] *= 0.7
        for t in (2.2, 3.8, 5.4):
            add(mix, load("observador_golpe"), c + t, 0.6)
        add(mix, load("observador_abre"), c + 6.0, 0.7)
        add(mix, load("observador_grito"), c + 7.0, 0.9)
        for k, _, s, n, _ in shots:  # chasquido de cada corte
            if k == "toma":
                add(mix, rng.normal(0, 1, int(0.12 * SR)) * np.linspace(1, 0, int(0.12 * SR)), s / FPS, 0.10)
    snow = [(s, n) for k, _, s, n, _ in shots if k == "nieve"]
    for s, n in snow:
        add(mix, rng.normal(0, 0.16, int(n / FPS * SR)), s / FPS)
    mix = filtered(mix, 130, 4300) + filtered(rng.normal(0, 1, len(mix)), 1200, 6500) * 0.012
    mix = np.tanh(mix / max(1e-6, np.percentile(np.abs(mix), 99.7)) * 0.95)
    edge = int(0.03 * SR)
    mix[:edge] *= np.linspace(0, 1, edge)
    mix[-edge:] *= np.linspace(1, 0, edge)
    return mix * 0.82


def clean_walls():
    """El laboratorio de antes: la misma pared y el mismo suelo, sin desconchones ni manchas."""
    textures, out = Path("Assets/_Project/Art/Textures/Lab"), Path("BuildLogs/Cintas")
    out.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(3)
    a = np.asarray(Image.open(textures / "wall_lab_color.png").convert("RGB")).astype(float)
    wall = np.repeat(np.median(a, axis=1, keepdims=True) * 1.45, a.shape[1], 1) + rng.normal(0, 3, (a.shape[0], a.shape[1], 1))
    tiles = np.asarray(Image.open(textures / "floor_tile_color.png").convert("RGB")).astype(float)
    n = 4  # baldosas por lado
    s = tiles.shape[0] // n
    for y in range(n):
        for x in range(n):
            t = tiles[y * s:(y + 1) * s, x * s:(x + 1) * s]
            edge = max(2, s // 40)
            t[edge:-edge, edge:-edge] = np.median(t.reshape(-1, 3), axis=0)
    for name, image in (("wall_lab", wall), ("floor_tile", tiles * 1.4)):
        Image.fromarray(image.clip(0, 255).astype("u1")).resize((1024, 1024)).save(out / f"{name}.png")


def labels():
    """Pegatinas escritas a máquina, con el papel amarillento."""
    typed, w, h = "SpecialElite-Regular.ttf", 620, 512
    paper, light, ink = (206, 196, 166), (226, 218, 192), (34, 32, 40)
    for n, band, lines in (
        (1, (46, 92, 108), [("BIENVENIDA", 84, 146, ink), ("personal nuevo", 62, 246, ink), ("INST. 04", 56, 350, ink)]),
        (2, (128, 34, 26), [("NOCHE DEL", 92, 146, ink), ("CIERRE", 92, 240, ink), ("NO BORRAR", 56, 350, (138, 30, 24))]),
    ):
        rng = np.random.default_rng(n)
        im = Image.new("RGB", (w, h), paper)
        d = ImageDraw.Draw(im)
        d.rectangle((0, 0, w, 86), fill=band)
        d.text((26, 18), "VHS", font=font(50), fill=light)
        d.text((430, 26), "E-60", font=font(38), fill=light)
        for y in (232, 322, 412):
            d.line((30, y, w - 30, y), fill=(150, 140, 118), width=3)
        for text, size, y, colour in lines:
            d.text((34, y), text, font=font(size, typed), fill=colour)
        x = np.asarray(im).astype(float)
        stains = np.asarray(Image.fromarray((rng.random((9, 11)) * 255).astype("u1")).resize((w, h), 3)).astype(float) / 255
        x = x * (0.80 + 0.26 * stains)[..., None] + rng.normal(0, 5, (h, w, 1))
        across, down = np.arange(w), np.arange(h)
        edge = np.minimum(np.minimum(across, w - 1 - across)[None, :], np.minimum(down, h - 1 - down)[:, None])
        x *= np.clip(0.68 + edge / 60, 0, 1)[..., None]
        out = Path("Assets/_Project/Art/Textures/Lab") / f"etiqueta_cinta_{n}.png"
        Image.fromarray(x.clip(0, 255).astype("u1")).filter(ImageFilter.GaussianBlur(0.7)).resize((512, 512)).save(out)


def main():
    if TAPE == "paredes":
        return clean_walls()
    if TAPE == "etiquetas":
        return labels()
    shots, total = timeline()
    OUT.mkdir(parents=True, exist_ok=True)
    wav = SRC / "sonido.wav"
    with wave.open(str(wav), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((sound(shots, total) * 32000).astype("<i2").tobytes())
    out = OUT / f"cinta_{TAPE}.mp4"
    enc = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-", "-i", str(wav),
                            "-c:v", "libx264", "-profile:v", "main", "-preset", "medium", "-crf", "27", "-g", "25", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "112k", "-movflags", "+faststart", str(out)], stdin=subprocess.PIPE)
    jobs = [(n, s) for s in shots for n in range(s[2], s[2] + s[3])]
    with Pool(6) as pool:
        for data in pool.imap(frame, jobs, 8):
            enc.stdin.write(data)
    enc.stdin.close()
    if enc.wait():
        raise SystemExit("ffmpeg ha fallado")
    print(out, f"{total / FPS:.1f} s", f"{out.stat().st_size / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
