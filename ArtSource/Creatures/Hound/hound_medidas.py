"""Articulaciones y medidas de Dogdi de pie (Blender: x derecha, y delante, z arriba; las de la izquierda, en espejo)."""
import numpy as np
P=lambda *a: np.array(a,float)
# lado derecho
J=dict(Scapula=P(.055,.130,.655),UpperArm=P(.088,.225,.500),Forearm=P(.098,.125,.385),Hand=P(.088,.158,.150),Fingers=P(.088,.176,.038),
       Thigh=P(.072,-.335,.550),Shin=P(.108,-.215,.335),Foot=P(.094,-.450,.195),Toes=P(.098,-.385,.034),
       Hips=P(0,-.335,.585),Spine=P(0,-.170,.625),Chest=P(0,.010,.630),Neck=P(0,.185,.610),Neck2=P(0,.278,.700),Head=P(0,.378,.800),Jaw=P(0,.370,.815))
CB=P(.033,.075,.545); RIBTILT=-84.                                              # costillar: centro (lado derecho) y tumbado
SPINE=np.array([(0,-.415,.585),(0,-.335,.640),(0,-.230,.668),(0,-.120,.680),(0,.0,.684),(0,.090,.690),(0,.165,.690),(0,.215,.690)])
CH=P(0,.415,.815)                                                               # centro de la cabeza
TAIL=np.array([(0,-.405,.590),(0,-.475,.560),(0,-.530,.495),(0,-.562,.415),(0,-.585,.330),(0,-.612,.255)])
CN=P(0,.70,.714); CC=P(0,.262,.672)                                            # collar: eje y centro
ER=.0168
