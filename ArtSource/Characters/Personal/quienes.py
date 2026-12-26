"""Quién es quién en las cintas. (género, edad, músculo, peso, raza, altura, piel, ojos, pelo, ceja, ropa, zapatos, bata, tono del pelo, rasgos)"""
race = lambda a=0., c=0., n=0.: dict(asian=a, caucasian=c, african=n)
W, M = 0.02, 0.98
STAFF = {
    "Direccion": (M, .80, .45, .62, race(c=1), 1.80, "old_caucasian_male", "grey", "short02", "eyebrow004", "male_elegantsuit01", "shoes03", True, (.62, .61, .58), {"head/head-square": .5, "nose/nose-hump-incr": .5, "nose/nose-scale-vert-incr": .35, "chin/chin-width-incr": .4, "cheek/*-cheek-volume-decr": .5}),
    "Doctora": (W, .60, .45, .50, race(n=1), 1.70, "middleage_african_female", "brown", "braid01", "eyebrow002", "male_elegantsuit01", "shoes03", True, (.05, .042, .04), {"head/head-oval": .5, "cheek/*-cheek-bones-incr": .5}),
    "Becaria": (W, .50, .42, .38, race(a=1), 1.63, "young_asian_female", "brown", "ponytail01", "eyebrow001", "male_elegantsuit01", "shoes03", True, (.045, .04, .042), {"head/head-round": .45, "chin/chin-width-decr": .4}),
    "Quimico": (M, .62, .55, .58, race(n=1), 1.83, "middleage_african_male", "brown", "afro01", "eyebrow003", "male_elegantsuit01", "shoes03", True, (.035, .03, .03), {"head/head-rectangular": .4, "chin/chin-width-incr": .3}),
    "Ayudante": (M, .50, .46, .42, race(c=1), 1.76, "young_caucasian_male", "blue", "short04", "eyebrow005", "male_elegantsuit01", "shoes03", True, (.20, .125, .07), {"head/head-oval": .5, "nose/nose-scale-depth-incr": .4, "chin/chin-width-decr": .3}),
    "Guardia": (M, .64, .74, .66, race(c=.7, n=.3), 1.87, "middleage_caucasian_male", "brown", "short01", "eyebrow006", "male_casualsuit01", "shoes03", False, (.05, .045, .04), {"head/head-square": .7, "chin/chin-width-incr": .6, "neck/neck-scale-horiz-incr": .4}),
    "Operario": (M, .74, .58, .74, race(c=.6, a=.4), 1.72, "old_caucasian_male", "brownlight", "short02", "eyebrow008", "male_worksuit01", "shoes03", False, (.30, .27, .25), {"head/head-round": .6, "nose/nose-volume-incr": .5}),
    "Recepcion": (W, .64, .42, .52, race(c=1), 1.68, "middleage_caucasian_female", "green", "bob02", "eyebrow007", "female_elegantsuit01", "shoes04", False, (.42, .27, .15), {"head/head-oval": .6, "nose/nose-point-up": .3}),
    # solo para el almacén, el Bioterio y la planta alta: los otros ocho ya mueren en otra escena
    "Mozo": (M, .46, .66, .50, race(n=.8, c=.2), 1.79, "mindfront_skin_male_african_middleage", "brown", "short01", "eyebrow006", "male_worksuit01", "shoes03", False, (.04, .035, .035), {"head/head-oval": .5, "chin/chin-width-incr": .3}),
    "Veterinario": (M, .66, .50, .60, race(a=1), 1.73, "middleage_asian_male", "brown", "short03", "eyebrow003", "male_elegantsuit01", "shoes03", True, (.09, .085, .085), {"head/head-round": .4, "nose/nose-volume-incr": .3}),
    "Enfermera": (W, .52, .44, .46, race(c=.7, a=.3), 1.69, "onlytheghosts_young_eurasian_female", "brownlight", "bob01", "eyebrow002", "male_elegantsuit01", "shoes03", True, (.24, .09, .045), {"head/head-oval": .5, "chin/chin-width-decr": .3}),
}
