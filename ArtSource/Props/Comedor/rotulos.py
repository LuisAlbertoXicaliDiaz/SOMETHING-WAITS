"""Lámina de plantillas del comedor (rotulos.png): franja de peligro y rótulos de la tolva arriba; el del mando, abajo a la izquierda."""
import os
from PIL import Image,ImageDraw,ImageFont
H=os.path.dirname(os.path.abspath(__file__)); F=H+"/../../../Assets/_Project/Resources/UI/Fonts/IBMPlexMono-SemiBold.ttf"; N=2048; im=Image.new("RGBA",(N,N),(200,196,170,0)); d=ImageDraw.Draw(im)
Z=lambda z: int((2.30-z)/.99*.75*N); mm=N/.88                                       # la tolva: 0,88 m de ancho en x, 1,31 a 2,30 en z
y0,y1=Z(2.275),Z(2.212); d.rectangle((0,y0,N,y1),fill=(24,24,24,255)); h=y1-y0
for x in range(-h,N,2*h): d.polygon([(x,y1),(x+h,y0),(x+2*h,y0),(x+h,y1)],fill=(214,150,34,255))
def text(s,x,y,size,c=(214,210,188,255),sy=1.):
    f=ImageFont.truetype(F,200); l,t,r,b=d.textbbox((0,0),s,font=f); g=Image.new("RGBA",(r-l+8,b-t+8),(*c[:3],0)); ImageDraw.Draw(g).text((4-l,4-t),s,font=f,fill=c); w=size/200; g=g.resize((int(g.width*w),int(g.height*w*sy))); im.alpha_composite(g,(int(x-g.width/2),int(y-g.height/2)))
text("COMEDERO 02",N/2,Z(1.625),.070*mm,sy=.62); text("tocar la sirena antes de servir",N/2,Z(1.560),.024*mm,sy=.62)
text("PIENSO",N/8,N*.75+N*.25*(1.37-1.345)/.34+22,62,sy=.55)
im.save(H+"/rotulos.png")
