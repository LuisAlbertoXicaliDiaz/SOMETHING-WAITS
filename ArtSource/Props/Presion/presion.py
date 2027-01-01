"""«Presión en Criogenia» (Docs/design/MISIONES_SORPRESA.md): manómetro con sus cuatro franjas, avisador, repetidor de la válvula, válvula y volante.
Todo va en la pared: el origen está en la pared, en el centro de la pieza, y sobresale hacia -y.
Escala del manómetro: de 0 a 90, de -120° a +120° desde arriba y a la derecha (2,6667° por punto). La franja es una sola pieza que se gira hasta la presión buscada: verde a los lados
y roja desde 15 puntos más; lo que sobra por abajo lo tapa la chapa. Hay una por dificultad (6, 4, 3 y 2 puntos a cada lado)."""
import sys; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
NAME="Presion"; MA,AV,RE,VA,VO=(0,0,0),(1.,0,0),(1.5,0,0),(2.3,0,0),(3.2,0,0); FR=[(4.2+i*.8,0,0) for i in range(4)]; PU,MAS,QUI,MEN=(7.6,0,0),(7.8,0,0),(8.0,0,0),(8.2,0,0); RO=[(8.6+i*.3,0,0) for i in range(3)]; AG,IN=(9.8,0,0),(10.4,0,0)
JO=dict(Manometro=MA,Aguja=AG,Franja_Facil=FR[0],Franja_Normal=FR[1],Franja_Dificil=FR[2],Franja_Pesadilla=FR[3],Avisador=AV,Pulsador=PU,Mas=MAS,Quieta=QUI,Menos=MEN,Repetidor=RE,Rotulo_Contencion=RO[0],Rotulo_Laboratorio=RO[1],Rotulo_Bombas=RO[2],Valvula=VA,Indice=IN,Volante=VO)
WEIGHT={"Esfera":1.9,"Volante":1.25,"Chapa_Nombre":2.6,"Chapa_Abrir":1.8,"Chapa_Cerrar":1.8,"Chapa_Escala":1.9,"Franja":1.5}
exec(open(HERE_+"/../taller.py",encoding="utf8").read())
DEG=240/90.; ang=lambda v:-120+v*DEG
def bolt(f,a,b,r): cyl(f,a,b,r,.002,False,.0015)
def steelwork(part,name,f,base,goal,fr=0.,edge=.25,o_=(0,0,0),k=1.):
    o=f.mesh(name); p,n=V(o),Nv(o); q=p-np.array(o_); c,ro=enamel(q*1.5+7.,n,base,np.full(len(p),edge),k); c,ro=dirty(q,n,c,ro,.9); c,ro=frost(q,n,c,ro,fr); return piece(part,o,c,ro,0,0,goal)
# ================= Manómetro: 72 cm de caja =================
f=F((-.42,-.20,-.52),(.42,.02,.45)); cyl(f,(0,.002,0),(0,-.110,0),.345,.006,False,.012); cyl(f,(0,-.085,0),(0,-.160,0),.362,.010,False,.014); cyl(f,(0,-.098,0),(0,-.20,0),.326,.003,True)
for i in range(8): a=math.radians(22.5+i*45); bolt(f,(.344*math.sin(a),-.150,.344*math.cos(a)),(.344*math.sin(a),-.1685,.344*math.cos(a)),.0125)
for s in(-1,1): box(f,(s*.30,-.012,.30),(.075,.014,.045),.006); bolt(f,(s*.345,-.01,.31),(s*.345,-.036,.31),.013); box(f,(s*.30,-.012,-.30),(.075,.014,.045),.006); bolt(f,(s*.345,-.01,-.31),(s*.345,-.036,-.31),.013)
cyl(f,(0,-.065,-.33),(0,-.065,-.385),.050,.006); cyl(f,(0,-.065,-.375),(0,-.065,-.505),.030,.005); cyl(f,(0,-.065,-.415),(0,-.065,-.440),.042,.003)
steelwork("Manometro","Caja",f,TEAL*1.1,6200,.55)
f=F((-.34,-.115,-.34),(.34,-.085,.34),.0032 if LOOK else .0019); cyl(f,(0,-.088,0),(0,-.1005,0),.329,.001,False,.001); o=f.mesh("Esfera",smooth=0); p,n=V(o),Nv(o); x,z=p[:,0],p[:,2]; r=np.hypot(x,z); a=np.degrees(np.arctan2(x,z)); ink=np.zeros(len(p))
for v in range(0,91,2):
    big=v%10==0; L_=.034 if big else .016; wd=.0032 if big else .0016; t=math.radians(ang(v)); along=x*math.sin(t)+z*math.cos(t); off=np.abs(x*math.cos(t)-z*math.sin(t)); ink=np.maximum(ink,ss(wd+.0010,wd-.0006,off)*(along>.246-L_)*(along<.246))
    if big: ink=np.maximum(ink,text(x,z,str(v),.172*math.sin(t),.172*math.cos(t),.033))
ink=np.maximum(ink,ss(.0018,.0008,np.abs(r-.247))*(np.abs(a)<=120.4)); ink=np.maximum(ink,text(x,z,"PRESIÓN",0,.088,.026)); ink=np.maximum(ink,text(x,z,"LÍNEA DE FRÍO",0,-.083,.0225)); ink=np.maximum(ink,text(x,z,"kPa",0,-.126,.024))
c=np.broadcast_to(WHITE*1.02,p.shape)*(.86+.2*noise(p,9,3))[:,None]; c=lerp(c,C(.40,.30,.14),ss(.55,.80,noise(p,5,4)*.6+ss(.20,.33,r)*.35)*.5); c=lerp(c,DARK*.7,ink*.93); c,ro=dirty(p,n,c,.42+0*x,.5); piece("Manometro",o,c,ro,0,0,300,(.05,500))
f=F((-.34,-.135,-.34),(.34,-.100,-.06),.0032 if LOOK else .0022); sector(f,(0,-.1155,0),.238,.325,.0035,122.5,237.5); [bolt(f,(.283*math.sin(math.radians(q)),-.115,.283*math.cos(math.radians(q))),(.283*math.sin(math.radians(q)),-.1215,.283*math.cos(math.radians(q))),.0075) for q in(130,180-26,206,230)]
o=f.mesh("Chapa_Baja"); p,n=V(o),Nv(o); x,z=p[:,0],p[:,2]; c=np.broadcast_to(DARK*1.5,p.shape)*(.8+.4*noise(p,20,3))[:,None]; c=lerp(c,WHITE*.9,text(x,z,"NO GOLPEAR",0,-.285,.0235)*(n[:,1]<-.5)); c,ro=dirty(p,n,c,.5+0*x,.8); piece("Manometro",o,c,ro,0,0,1700,(.1,500)); say("manómetro")
# Aguja: origen en su eje, pegado a la esfera; en reposo apunta hacia arriba. Va a y = -0,100.
f=F(at(AG,-.05,-.045,-.11),at(AG,.05,.006,.30),.0026 if LOOK else .0016)
w_,(X,Y,Z)=f.win(at(AG,-.05,-.04,-.11),at(AG,.05,.0,.30)); X=X-AG[0]; half=.0115-.0090*np.clip(Z/.285,0,1)+.006*(Z<-.03); f.put(w_,np.maximum(np.maximum(np.abs(X)-half,np.abs(Y+.0235)-.0022),np.maximum(Z-.288,-.090-Z)).astype(np.float32),.0008); cyl(f,at(AG,0,-.090+.09,-.085),at(AG,0,-.0265,-.085),.0001,.0001); cyl(f,at(AG,0,-.0195,-.085),at(AG,0,-.0275,-.085),.024,.001,False,.002); cyl(f,at(AG,0,.0,0),at(AG,0,-.0360,0),.027,.002,False,.004)
o=f.mesh("Aguja"); p,n=V(o)-np.array(AG),Nv(o); c=np.broadcast_to(C(.030,.028,.028),p.shape)*(.8+.4*noise(p,30,3))[:,None]; c=lerp(c,RED*1.25,ss(.168,.172,p[:,2])); hub=ss(.0285,.0265,np.hypot(p[:,0],p[:,2])); c=lerp(c,BRASS*.8,hub); piece("Aguja",o,c,.4,hub*.8,0,420,(.05,600))
# Franjas: origen en el eje; apuntan hacia arriba con la presión buscada en el centro de lo verde. Van a y = -0,106.
for (part,half),O in zip((("Franja_Facil",6),("Franja_Normal",4),("Franja_Dificil",3),("Franja_Pesadilla",2)),FR):
    f=F(at(O,-.325,-.012,-.325),at(O,.325,.010,.325),.0030 if LOOK else .0020); sector(f,O,.253,.312,.0026,-half*DEG,half*DEG); sector(f,O,.253,.312,.0026,15*DEG,68*DEG); sector(f,at(O,0,.0018,0),.305,.3165,.0024,-180,180)
    o=f.mesh("Franja",smooth=0); p,n=V(o)-np.array(O),Nv(o); a=np.degrees(np.arctan2(p[:,0],p[:,2])); r=np.hypot(p[:,0],p[:,2]); w_=((a+360)%360); red=(w_>13*DEG)&(w_<70*DEG); c=np.where(red[:,None],RED*1.15,GREEN*1.15); c=c*(.85+.25*noise(p,25,3))[:,None]; st=((r*60+np.radians(w_)*11)%1<.42)&red; c=np.where(st[:,None],c*.45,c); band=(w_<(half+1)*DEG)|(w_>360-(half+1)*DEG)|red; c=lerp(c,DARK*1.4,((r>.3118)|~band)*1.); c,ro=dirty(p,n,c,.42+0*r,.6); piece(part,o,c,ro,0,0,1500,(.03,500))
say("franjas")
# ================= Avisador (en Criogenia) y repetidor (junto a cada válvula) =================
LZ=(.062,0.,-.062)
def lampbox(part,O,w,lx,goal):
    f=F(at(O,-w/2-.04,-.15,-.20),at(O,w/2+.04,.01,.21)); box(f,at(O,0,-.040,0),(w/2,.042,.155),.010); box(f,at(O,0,-.082,0),(w/2-.010,.006,.145),.004,.002)
    for z in LZ: cyl(f,at(O,lx,-.084,z),at(O,lx,-.108,z),.0295,.003,False,.003); cyl(f,at(O,lx,-.094,z),at(O,lx,-.13,z),.0245,.001,True)
    box(f,at(O,0,-.086,.122),(min(.089,w/2+.001),.005,.0195),.002,.002)
    for sx in(-1,1):
        for sz in(-1,1): bolt(f,at(O,sx*(w/2-.016),-.086,sz*.137),at(O,sx*(w/2-.016),-.0925,sz*.137),.0055)
    cyl(f,at(O,lx if w<.17 else 0,-.035,-.150),at(O,lx if w<.17 else 0,-.035,-.195),.0165,.004); cyl(f,at(O,lx if w<.17 else 0,-.035,-.155),at(O,lx if w<.17 else 0,-.035,-.172),.023,.002)
    return f
f=lampbox("Avisador",AV,.20,-.045,0); cyl(f,at(AV,.048,-.084,0),at(AV,.048,-.100,0),.040,.003,False,.003); cyl(f,at(AV,.048,-.094,0),at(AV,.048,-.13,0),.0325,.001,True); steelwork("Avisador","Caja_Avisador",f,GREY*1.25,2500,.45,.3,AV)
f=lampbox("Repetidor",RE,.165,0.,0); steelwork("Repetidor","Caja_Repetidor",f,GREY*1.25,2100,.25,.3,RE)
# Pulsador: origen en el centro de su base; entra 6 mm al apretarlo. Va a (0,048 · -0,092 · 0) del avisador.
f=F(at(PU,-.04,-.04,-.04),at(PU,.04,.006,.04),.0018 if LOOK else .0013); cyl(f,at(PU,0,0,0),at(PU,0,-.020,0),.0305,.002,False,.006); o=f.mesh("Pulsador"); p,n=V(o)-np.array(PU),Nv(o); wear=ss(.020,.006,np.hypot(p[:,0],p[:,2]))*ss(.45,.62,noise(p,70,3)); c=lerp(np.broadcast_to(OCHRE*1.15,p.shape)*(.85+.25*noise(p,40,3))[:,None],CREAM2,wear*.45); c,ro=dirty(p,n,c,.38+0*wear,.7); piece("Pulsador",o,c,ro,0,0,380,(.05,500))
# Luces: la forma dice qué hacer. Origen en el centro de la base de cada una.
for part,O,shape in(("Mas",MAS,1),("Quieta",QUI,0),("Menos",MEN,-1)):
    f=F(at(O,-.032,-.03,-.032),at(O,.032,.006,.032),.0016 if LOOK else .0011); w_,(X,Y,Z)=f.win(at(O,-.03,-.025,-.03),at(O,.03,.004,.03)); X=X-O[0]
    if shape: q=Z*shape; d=np.maximum(np.maximum(-.0145-q,(np.abs(X)*.857+(q-.0195)*.515)),0*X-.02)
    else: d=np.maximum(np.abs(X)-.0185,np.abs(Z)-.0062)
    f.put(w_,(np.maximum(d,np.abs(Y+.008)-.0085)).astype(np.float32),.002); o=f.mesh("Lente"); piece(part,o,np.broadcast_to(C(.55,.53,.47),V(o).shape),.2,0,0,150,(0,600))
for part,O,s in zip(("Rotulo_Contencion","Rotulo_Laboratorio","Rotulo_Bombas"),RO,("CONTENCIÓN","LABORATORIO","BOMBAS")): plate(part,"Chapa_Nombre",O,.172,.032,[(s,0,0,.0160)],WHITE*.95,DARK*.5,120,.003,False)
say("avisadores")
# ================= Válvula: la tubería vertical, con el husillo a la vista =================
f=F(at(VA,-.30,-.33,-.56),at(VA,.30,.02,.56)); PY=-.115
cyl(f,at(VA,0,PY,-.55),at(VA,0,PY,.55),.052,.004); 
for z in(-.215,.215): cyl(f,at(VA,0,PY,z-.014),at(VA,0,PY,z-.001),.092,.003); cyl(f,at(VA,0,PY,z+.001),at(VA,0,PY,z+.014),.092,.003); [cyl(f,at(VA,.075*math.cos(q),PY+.075*math.sin(q),z-.026),at(VA,.075*math.cos(q),PY+.075*math.sin(q),z+.026),.0085,.002,False,.001) for q in(k*math.pi/3+.5 for k in range(6))]
f.ell(at(VA,0,PY,0),(.090,.090,.125),.035); cyl(f,at(VA,0,PY,0),at(VA,0,PY-.115,0),.056,.012); cyl(f,at(VA,0,PY-.100,0),at(VA,0,PY-.118,0),.074,.004); [cyl(f,at(VA,.061*math.cos(q),PY-.095,.061*math.sin(q)),at(VA,.061*math.cos(q),PY-.127,.061*math.sin(q)),.0078,.002,False,.001) for q in(k*math.pi/3 for k in range(6))]
for z in(-.40,.40): box(f,at(VA,0,-.010,z),(.095,.011,.034),.004); box(f,at(VA,0,-.045,z),(.020,.045,.020),.004); cyl(f,at(VA,0,PY,z-.019),at(VA,0,PY,z+.019),.062,.003); [bolt(f,at(VA,s*.073,-.015,z),at(VA,s*.073,-.033,z),.0105) for s in(-1,1)]
steelwork("Valvula","Cuerpo",f,TEAL*1.15,6400,.8,.42,VA)
f=F(at(VA,-.30,-.345,-.35),at(VA,.30,-.15,.36),.0032 if LOOK else .0022); cyl(f,at(VA,0,PY-.11,0),at(VA,0,-.262,0),.027,.003); cyl(f,at(VA,0,-.255,0),at(VA,0,-.272,0),.034,.002); box(f,at(VA,0,-.300,0),(.0105,.034,.0105),.002,.002); cyl(f,at(VA,0,-.325,0),at(VA,0,-.3415,0),.0068,.001)
box(f,at(VA,0,-.2145,.250),(.006,.0045,.120),.002); box(f,at(VA,0,-.2145,-.240),(.006,.0045,.115),.002); box(f,at(VA,0,-.2145,-.290),(.215,.0045,.008),.002)
o=f.mesh("Husillo"); p,n=V(o)-np.array(VA),Nv(o); r=ss(.58,.72,noise(p,26,4)); c=lerp(np.broadcast_to(STEEL*.8,p.shape)*(.8+.35*noise(p,40,3))[:,None],RUST*1.3,r*.8); c,ro=dirty(p,n,c,.36+.3*r,.8); piece("Valvula",o,c,ro,.85*(1-r),0,1500)
plate("Valvula","Chapa_Abrir",at(VA,-.140,-.218,-.290),.150,.050,[("◄ ABRIR" if False else "< ABRIR",0,0,.0175)],GREEN*.75,WHITE,140); plate("Valvula","Chapa_Cerrar",at(VA,.140,-.218,-.290),.150,.050,[("CERRAR >",0,0,.0175)],RED*.95,WHITE,140)
f=F(at(VA,-.14,-.235,.225),at(VA,.14,-.205,.335),.0022 if LOOK else .0012); box(f,at(VA,0,-.2205,.280),(.122,.0035,.044),.002,.001); box(f,at(VA,0,-.222,.262),(.096,.02,.0045),.001,.001,True); o=f.mesh("Chapa_Escala",smooth=0); p,n=V(o)-np.array(VA),Nv(o); u,v=p[:,0],p[:,2]; ink=np.zeros(len(p))
for k in range(5): X_=-.08+k*.04; ink=np.maximum(ink,text(u,v,str(k),X_,.303,.0185)); ink=np.maximum(ink,bar(u,v,X_,.2805,.0014,.0080)*1.)
ink=np.maximum(ink,bar(u,v,0,.2725,.0815,.0010)*1.); c=lerp(np.broadcast_to(CREAM2*1.1,p.shape)*(.82+.3*noise(p,25,3))[:,None],DARK*.5,ink*(n[:,1]<-.5)); c,ro=dirty(p,n,c,.45+0*u,.8); piece("Valvula",o,c,ro,0,0,260,(.05,500))
# Índice: origen en su centro; en la posición 0 va a (-0,08 · -0,224 · 0,262) de la válvula y corre 4 cm a la derecha por posición.
f=F(at(IN,-.02,-.02,-.03),at(IN,.02,.014,.03),.0016 if LOOK else .0011); cyl(f,at(IN,0,.008,0),at(IN,0,-.008,0),.0078,.001,False,.002); w_,(X,Y,Z)=f.win(at(IN,-.016,-.014,-.026),at(IN,.016,.0,.022)); X=X-IN[0]; f.put(w_,np.maximum(np.maximum(np.abs(X)*.94+(Z-.0165)*.34,-.0205-Z),np.abs(Y+.0055)-.0024).astype(np.float32),.001); o=f.mesh("Indice"); p,n=V(o)-np.array(IN),Nv(o); c,ro=dirty(p,n,np.broadcast_to(RED*1.35,p.shape).copy(),.4+0*p[:,0],.5); piece("Indice",o,c,ro,0,0,220,(.03,500)); say("válvula")
# ================= Volante: 38 cm; suelto es la pieza que se busca y puesto gira en el husillo =================
f=F(at(VO,-.22,-.045,-.22),at(VO,.22,.035,.22),.0034 if LOOK else .0024); R_=.178; q=np.linspace(0,2*np.pi,61); f.path([at(VO,R_*math.sin(a),0,R_*math.cos(a)) for a in q],.0155,.002)
for k in range(15): a=(k+.5)*2*math.pi/15; f.ell(at(VO,(R_+.0125)*math.sin(a),0,(R_+.0125)*math.cos(a)),(.0125,.0125,.0125),.010)                       # bultos para los dedos
for k in range(5):
    a=k*2*math.pi/5; u_=np.linspace(0,1,15); f.path([at(VO,(.028+.146*t)*math.sin(a+.20*math.sin(t*math.pi)-.08*(1-t)),.009*math.sin(t*math.pi),(.028+.146*t)*math.cos(a+.20*math.sin(t*math.pi)-.08*(1-t))) for t in u_],.0098+.0042*(2*u_-1)**2,.004)
cyl(f,at(VO,0,.024,0),at(VO,0,-.022,0),.038,.006,False,.005); box(f,at(VO,0,0,0),(.0118,.06,.0118),.001,.001,True)
o=f.mesh("Volante"); p,n=V(o)-np.array(VO),Nv(o); r=np.hypot(p[:,0],p[:,2]); c,ro=enamel(p*2.0,n,RED*1.05,.60*ss(.184,.198,r)+.35*ss(.03,.0,np.abs(r-.03)),1.); hole=ss(.0155,.0125,np.maximum(np.abs(p[:,0]),np.abs(p[:,2]))); c=lerp(c,DARK*.8,hole); c,ro=dirty(p,n,c,ro,.8); piece("Volante",o,c,ro,0,0,3000,(.25,420)); say("volante"); say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
if LOOK:
    studio(); glow("Mas",(.1,1,.2),0.); glow("Quieta",(1,.5,.05),4.); glow("Menos",(1,.06,.03),0.); Z_=1.55; v=47; tgt=52
    def boxat(x,z): return [("Avisador",(x,0,z),(0,0,0)),("Pulsador",(x+.048,-.092,z),(0,0,0))]+[(k,(x-.045,-.096,z+d),(0,0,0)) for k,d in zip(("Mas","Quieta","Menos"),LZ)]
    gauge=[("Manometro",(0,0,Z_),(0,0,0)),("Aguja",(0,-.100,Z_),(0,ang(v),0)),("Franja_Normal",(0,-.106,Z_),(0,ang(tgt),0))]
    trio=[q for x,n_ in((-.30,"Rotulo_Contencion"),(0,"Rotulo_Laboratorio"),(.30,"Rotulo_Bombas")) for q in boxat(x,.80)+[(n_,(x,-.0915,.922),(0,0,0))]]
    shot("criogenia",gauge+trio,(-.55,-2.3,1.35),(0,0,1.22),50,wall=.0); shot("manometro",[("Manometro",(0,0,Z_),(0,0,0)),("Aguja",(0,-.100,Z_),(0,ang(20),0)),("Franja_Facil",(0,-.106,Z_),(0,ang(66),0))],(.25,-1.25,Z_),(0,0,Z_-.03),50,wall=.0)
    shot("avisador",boxat(0,1.)+[("Rotulo_Laboratorio",(0,-.0915,1.122),(0,0,0))],(-.25,-.72,1.06),(0,-.03,1.),60,wall=.0)
    valve=[("Valvula",(0,0,1.25),(0,0,0)),("Indice",(-.08+.08,-.224,1.512),(0,0,0)),("Repetidor",(.40,0,1.30),(0,0,0)),("Rotulo_Bombas",(.40,-.0915,1.422),(0,0,0))]+[(k,(.40,-.096,1.30+d),(0,0,0)) for k,d in zip(("Mas","Quieta","Menos"),LZ)]
    shot("valvula",valve+[("Volante",(0,-.300,1.25),(0,15,0))],(-.55,-1.55,1.42),(.08,-.05,1.24),48,wall=.0); shot("valvula_sin_volante",valve,(.45,-1.35,1.45),(.10,-.05,1.24),48,wall=.0); shot("volante",[("Volante",(0,0,.030),(-90,0,20))],(.1,-.62,.50),(0,0,.01),55)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
