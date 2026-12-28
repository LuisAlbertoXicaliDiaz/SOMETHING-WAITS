"""Lámina de plantillas de la bomba de achique (rotulos.png): tapa con franjas arriba; esfera del manómetro y placa del cuadro abajo."""
import os,math
from PIL import Image,ImageDraw,ImageFont
H=os.path.dirname(os.path.abspath(__file__)); F=H+"/../../../Assets/_Project/Resources/UI/Fonts/IBMPlexMono-SemiBold.ttf"; N=2048; im=Image.new("RGBA",(N,N),(200,196,170,0)); d=ImageDraw.Draw(im)
def text(s,x,y,size,c=(28,26,22,255)): d.text((x,y),s,font=ImageFont.truetype(F,size),fill=c,anchor="mm")
# Tapa: 2048 x 1024
d.rectangle((0,0,N,1023),fill=(24,24,24,255)); w=150
for x in range(-1024,N+1024,2*w): d.polygon([(x,1023),(x+1024,0),(x+1024+w,0),(x+w,1023)],fill=(214,150,34,255))
d.rectangle((190,190,N-190,834),fill=(122,116,98,255)); d.rectangle((215,215,N-215,809),outline=(28,26,22,255),width=10)
text("BOMBAS DE ACHIQUE",N/2,400,140); text("retirar la tapa con desarmador",N/2,590,76); text("MUCHO RUIDO AL ARRANCAR",N/2,700,76,(92,10,6,255))
# Esfera: centro (512,1536)
cx,cy=512,1536; d.ellipse((cx-500,cy-500,cx+500,cy+500),fill=(140,134,116,255))
for i in range(51):
    a=math.radians(225-270*i/50); r=330 if i%5==0 else 390; d.line((cx+r*math.cos(a),cy-r*math.sin(a),cx+440*math.cos(a),cy-440*math.sin(a)),fill=(170,30,18,255) if i>38 else (28,26,22,255),width=20 if i%5==0 else 8)
a=math.radians(200); d.line((cx-90*math.cos(a),cy+90*math.sin(a),cx+360*math.cos(a),cy-360*math.sin(a)),fill=(170,30,18,255),width=24); d.ellipse((cx-45,cy-45,cx+45,cy+45),fill=(28,26,22,255)); text("bar",cx,cy+230,110)
# Placa del cuadro: 1024 x 484 desde (1024,1024)
text("MARCHA",1024+256,1024+400,74); text("AVISO",1024+768,1024+400,74); text("ACHIQUE",1024+512,1024+70,84)
im.save(H+"/rotulos.png")
