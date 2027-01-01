"""«El traslado» (Docs/design/MISIONES_SORPRESA.md): la cápsula con lo que late dentro, su anclaje de pared con dos garras, la llave de anclaje y la base junto al ascensor.
La cápsula va tumbada a lo ancho (x) y tiene el origen en su centro: en el suelo queda a 0,170 de altura. Se coge por dos barras verticales, a ±0,276 de su centro; la postura de
llevarla está en Characters/Comun/llevar_capsula.py, que lee de aquí esas medidas."""
import sys; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
NAME="Traslado"; CA,VI,LT,AN,GI,GD,LL,BA,PB=(0,0,0),(1.2,0,0),(2.,0,0),(3.2,0,0),(4.4,0,0),(5.,0,0),(5.6,0,0),(6.6,0,0),(7.6,0,0)
JO=dict(Capsula=CA,Vidrio=VI,Latido=LT,Anclaje=AN,Garra_Izquierda=GI,Garra_Derecha=GD,Llave=LL,Base=BA,Piloto=PB)
WEIGHT={"Latido":1.5,"Chapa":1.7,"Llave":1.5}
GRIP_X,GRIP_R,GRIP_H,FLOOR=.276,.0135,.062,.170                                         # barras de agarre: sitio, grueso, medio largo; y altura del centro con la cápsula en el suelo
exec(open(HERE_+"/../taller.py",encoding="utf8").read())
STEELW=C(.50,.51,.50)
def bolt(f,a,b,r): cyl(f,a,b,r,.002,False,.0015)
def done(part,name,f,base,goal,edge=.25,o_=(0,0,0),k=1.,metal=0.,fr=0.,also=None):
    o=f.mesh(name); p,n=V(o),Nv(o); q=p-np.array(o_); c,ro=enamel(q*1.7+11.,n,base,np.broadcast_to(edge,len(p)).astype(float),k)
    if also: c,ro=also(q,n,c,ro)
    c,ro=dirty(q,n,c,ro,.9); c,ro=frost(q,n,c,ro,fr) if fr else (c,ro); return piece(part,o,c,ro,metal,0,goal)
# ================= Cápsula: 44 cm entre tapas, 29 de alto =================
f=F((-.34,-.20,-.19),(.34,.20,.20))
for s in(-1,1):
    X0=lambda v: s*v
    cyl(f,(X0(.112),0,0),(X0(.208),0,0),.136,.004,False,.012); cyl(f,(X0(.108),0,0),(X0(.130),0,0),.146,.004,False,.005); cyl(f,(X0(.200),0,0),(X0(.222),0,0),.112,.006,False,.010); cyl(f,(X0(.215),0,0),(X0(.232),0,0),.052,.004,False,.006)
    for k in range(3): w=.150+k*.018; f.path([(X0(w),.1375*math.cos(a),.1375*math.sin(a)) for a in np.linspace(0,2*math.pi,49)],.0042,.003)
    for k in range(8): a=math.pi/8+k*math.pi/4; bolt(f,(X0(.218),.092*math.cos(a),.092*math.sin(a)),(X0(.229),.092*math.cos(a),.092*math.sin(a)),.0085)
    f.path([(X0(.212),0,.088),(X0(.254),0,.085),(X0(GRIP_X),0,GRIP_H),(X0(GRIP_X),0,-GRIP_H),(X0(.254),0,-.085),(X0(.212),0,-.088)],[.0125,.0125,.0115,.0115,.0125,.0125],.006)    # asa: barra vertical
    box(f,(X0(.160),0,-.146),(.030,.105,.012),.005); box(f,(X0(.160),0,-.162),(.034,.120,.0070),.004); [box(f,(X0(.160),b*.085,-.120),(.022,.010,.034),.004) for b in(-1,1)]           # patín
    cyl(f,(X0(.118),0,0),(X0(.100),0,0),.118,.001,True)
for k in range(6): a=k*math.pi/3+math.pi/6; f.path([(-.125,.1375*math.cos(a),.1375*math.sin(a)),(.125,.1375*math.cos(a),.1375*math.sin(a))],.0068,.003)
cyl(f,(-.165,-.02,.125),(-.165,-.02,.168),.017,.003); cyl(f,(-.165,-.02,.155),(-.165,-.02,.166),.026,.002); box(f,(.160,0,.143),(.030,.040,.012),.004); cyl(f,(.160,-.0,.150),(.160,-.0,.163),.020,.002,False,.003)
def stripes(q,n,c,ro):
    x=np.abs(q[:,0]); r=np.hypot(q[:,1],q[:,2]); a=np.arctan2(q[:,2],q[:,1]); b=ss(.0012,-.0012,np.abs(x-.1195)-.0105)*(r>.141); s_=((a*6/np.pi*2+x*0)%1<.5)*1.; worn=ss(.70,.62,noise(q,30,4)); c=lerp(c,np.where((s_>0)[:,None],OCHRE*1.35,DARK*.7),b*worn); cap=(x>.1145+.0)*(x<.5)*(r<.120)*(np.abs(q[:,0])<.125); bar_=(x>GRIP_X-.018)*(np.abs(q[:,2])<GRIP_H-.004); c=lerp(c,DARK*.9,bar_*1.); ro=np.where(bar_,.62,ro); return c,ro
done("Capsula","Armazon",f,C(.26,.275,.265),9800,.34,also=stripes,fr=.08)
f=F((-.32,-.06,-.075),(.32,.06,.075),.0030 if LOOK else .0019)                                                                       # encordado de goma en las asas
for s in(-1,1): f.path([(s*GRIP_X,0,-GRIP_H+.008),(s*GRIP_X,0,GRIP_H-.008)],GRIP_R,.001); [f.path([(s*GRIP_X+(GRIP_R)*math.cos(a),GRIP_R*math.sin(a),z) for a in np.linspace(0,2*math.pi,17)],.0016,.0012) for z in np.arange(-.050,.051,.010)]
o=f.mesh("Empunaduras"); p,n=V(o),Nv(o); c=np.broadcast_to(RUBBER*1.7,p.shape)*(.8+.4*noise(p,40,3))[:,None]; c,ro=dirty(p,n,c,.72+0*p[:,0],.6); piece("Capsula",o,c,ro,0,0,900)
plate("Capsula","Chapa",(.0,-.1455,-.0),.118,.046,[("MUESTRA VIVA",0,.0095,.0115),("NO ABRIR",0,-.0105,.0125)],CREAM2*1.05,C(.22,.012,.008),150,.0022); say("cápsula")
f=F(at(VI,-.14,-.14,-.14),at(VI,.14,.14,.14),.0055 if LOOK else .0042); cyl(f,at(VI,-.118,0,0),at(VI,.118,0,0),.1215,.001,False,.003); o=f.mesh("Vidrio"); piece("Vidrio",o,np.broadcast_to(C(.30,.42,.38),V(o).shape),.06,0,0,420,(0,600))
# Lo que late: un corazón que no es un corazón, sujeto por sus propios cordones. Origen en el centro: se hincha al latir.
f=F(at(LT,-.125,-.124,-.124),at(LT,.125,.124,.124),.0034 if LOOK else .0019); f.ell(at(LT,-.016,0,.006),(.064,.060,.062),.02); f.ell(at(LT,.034,-.010,-.018),(.050,.048,.050),.03); f.ell(at(LT,-.040,.016,-.030),(.042,.042,.042),.028); f.ell(at(LT,.010,-.030,.038),(.036,.034,.034),.022); f.ell(at(LT,.046,.022,.026),(.026,.028,.026),.018); f.ell(at(LT,-.052,-.030,.016),(.024,.022,.026),.016); w_,(X,Y,Z)=f.win(at(LT,-.09,-.09,-.09),at(LT,.10,.09,.09)); P_=np.stack([np.broadcast_to(a,f.D[w_].shape).ravel() for a in(X,Y,Z)],1)-np.array(LT); f.D[w_]+=((np.abs(noise(P_,26,3)-.5)*2)**.6*.010-.005).reshape(f.D[w_].shape).astype(np.float32)
rng=np.random.default_rng(7); lim=.1185
def cord(a,b,r0,r1,bend,k=.012):
    a,b=np.array(a,float),np.array(b,float); t=np.linspace(0,1,15)[:,None]; side=np.cross(b-a,rng.normal(size=3)); side/=np.linalg.norm(side); q=a*(1-t)+b*t+side*np.sin(t*math.pi)*bend+side[[1,2,0]]*np.sin(t*2*math.pi)*bend*.4; f.path([at(LT,*w) for w in q],r0+(r1-r0)*np.sin(t[:,0]*math.pi*.5),k)
for s in(-1,1):
    for k in range(8): a=k*math.pi/4+rng.uniform(-.3,.3); r=rng.uniform(.03,.100); cord((s*.045,.030*math.cos(a),.030*math.sin(a)),(s*lim,r*math.cos(a),r*math.sin(a)),.0062,.0019,.010,.007)
for k in range(20): a=k*2*math.pi/20*3+rng.uniform(-.2,.2); x=rng.uniform(-.05,.05); e=a+rng.uniform(-.45,.45); q=(x*1.6,.1165*math.cos(e),.1165*math.sin(e)); cord((x,.042*math.cos(a),.042*math.sin(a)),q,.0046,.0015,.008,.006); f.ell(at(LT,*q),(.0075,.0045,.0075) if abs(math.cos(e))>.7 else (.0075,.0075,.0045),.005)
for k in range(13): a=rng.uniform(0,2*math.pi); x=rng.uniform(-.055,.055); R_=.056; cord((x,R_*math.cos(a),R_*math.sin(a)*1.05),(x+rng.uniform(-.05,.05),R_*math.cos(a+1.1),R_*math.sin(a+1.1)*1.05),.0026,.0022,.014,.004)
o=f.mesh("Latido"); p,n=V(o)-np.array(LT),Nv(o); r=np.linalg.norm(p*[.8,1,1],axis=1); g=noise(p,38,4); v_=noise(p*[1,1,1],22,4); vein=ss(.035,.008,np.abs(v_-.5))*ss(.09,.05,r); c=lerp(np.broadcast_to(C(.20,.020,.018),p.shape),C(.075,.008,.014),ss(.35,.65,g)); c=lerp(c,C(.42,.20,.13),ss(.060,.105,r)*.75); c=lerp(c,C(.035,.010,.040),vein*.85); c=lerp(c,C(.50,.27,.19),ss(.66,.80,noise(p,60,3))*.45); piece("Latido",o,c,.16+.22*ss(.4,.7,g),0,0,5200,(.35,260)); say("latido")
# ================= Anclaje: placa de pared; el origen es el punto de la pared a la altura del centro de la cápsula, que queda a y = -0,215 =================
D_=-.215; f=F(at(AN,-.36,-.38,-.30),at(AN,.36,.02,.31),H*1.15); box(f,at(AN,0,-.014,0),(.315,.016,.235),.008); [box(f,at(AN,0,-.034,z),(.300,.008,.022),.004) for z in(-.205,.205)]
for s in(-1,1):
    box(f,at(AN,s*.160,-.100,-.055),(.020,.080,.150),.006); w_,(X,Y,Z)=f.win(at(AN,s*.160-.03,-.37,-.24),at(AN,s*.160+.03,0,.20)); X=X-AN[0]-s*.160; rr=np.hypot(Y-D_,Z); f.D[w_]=np.maximum(f.D[w_],np.where(np.abs(X)<.03,.1400-rr,-1)).astype(np.float32)
    an_=np.degrees(np.arctan2(Y-D_,-Z)); cr=np.maximum(np.maximum(np.abs(rr-.1485)-.0095,np.abs(X)-.022),np.radians(np.abs(an_-10)-78)*.148); f.put(w_,cr.astype(np.float32),.004)
    for z in(-.16,.09): bolt(f,at(AN,s*.285,-.026,z),at(AN,s*.285,-.046,z),.0155)
    cyl(f,at(AN,s*.160,-.028,.175),at(AN,s*.160,-.075,.175),.016,.003); cyl(f,at(AN,s*.160-.034,-.072,.175),at(AN,s*.160+.034,-.072,.175),.0135,.003)                                                       # bisagra de la garra
    cyl(f,at(AN,s*.268,-.026,.180),at(AN,s*.268,-.062,.180),.034,.003,False,.004); cyl(f,at(AN,s*.268,-.055,.180),at(AN,s*.268,-.074,.180),.026,.002,False,.003); box(f,at(AN,s*.268,-.07,.180),(.0105,.05,.0105),.001,.001,True)   # cerradura de la llave
done("Anclaje","Placa",f,TEAL*1.05,6000,.38,AN); f=F(at(AN,-.14,-.07,-.05),at(AN,.14,-.02,.05)); plate("Anclaje","Chapa",at(AN,0,-.0305,.115),.200,.056,[("ANCLAJE 2 LLAVES",0,.0115,.0135),("NO SOLTAR SIN ORDEN",0,-.0125,.0115)],OCHRE*1.3,DARK*.4,200,.0024); say("anclaje")
# Garras: origen en su bisagra (±0,160 · -0,072 · 0,175 del anclaje). Cerradas, sin giro; abiertas, 75° hacia arriba (giro X).
HZ=(D_+.072,-.175)
for part,O in(("Garra_Izquierda",GI),("Garra_Derecha",GD)):
    f=F(at(O,-.05,-.34,-.28),at(O,.05,.03,.06),.0040 if LOOK else .0026); w_,(X,Y,Z)=f.win(at(O,-.05,-.34,-.28),at(O,.05,.03,.06)); X=X-O[0]; rr=np.hypot(Y-HZ[0],Z-HZ[1]); an_=np.degrees(np.arctan2(-(Y-HZ[0]),Z-HZ[1])); d=np.maximum(np.maximum(np.abs(rr-.1575)-.0100,np.abs(X)-.0190),np.radians(np.abs(an_-26)-62)*.157); f.put(w_,d.astype(np.float32),.003)
    cyl(f,at(O,-.018,0,0),at(O,.018,0,0),.0215,.004); f.path([at(O,0,0,0),at(O,0,-.035,-.016),at(O,0,-.060,-.022)],[.015,.014,.012],.012); E=C(0,HZ[0]-.158*math.sin(math.radians(86)),HZ[1]+.158*math.cos(math.radians(86))); cyl(f,at(O,-.024,*E[1:]),at(O,.024,*E[1:]),.0165,.004); cyl(f,at(O,0,E[1]-.005,E[2]),at(O,0,E[1]-.030,E[2]),.0125,.003)
    rb=F(at(O,-.05,-.34,-.28),at(O,.05,.03,.06),.0040 if LOOK else .0026)
    def pad(q,n,c,ro): r=np.hypot(q[:,1]-HZ[0],q[:,2]-HZ[1]); k=ss(.1496,.1472,r)*(np.hypot(q[:,1],q[:,2])>.03); return lerp(c,RUBBER*1.5,k),np.where(k>.5,.8,ro)
    done(part,"Garra",f,OCHRE*1.05,1500,.55,O,also=pad)
# ================= Llave de anclaje: 24 cm, de muletilla. Origen en el tope: el cuadradillo entra hacia +y =================
f=F(at(LL,-.10,-.20,-.05),at(LL,.10,.055,.05),.0026 if LOOK else .0017); box(f,at(LL,0,.020,0),(.0095,.024,.0095),.0018); cyl(f,at(LL,0,.002,0),at(LL,0,-.010,0),.0195,.002,False,.003); cyl(f,at(LL,0,-.005,0),at(LL,0,-.150,0),.0105,.003); cyl(f,at(LL,0,-.045,0),at(LL,0,-.060,0),.0145,.002,False,.003); cyl(f,at(LL,0,-.136,0),at(LL,0,-.164,0),.0175,.004,False,.006); f.path([at(LL,x,-.150,0) for x in(-.060,-.032,0,.032,.060)],[.0115,.0098,.0105,.0098,.0115],.003); [f.ell(at(LL,s*.062,-.150,0),(.0150,.0150,.0150),.004) for s in(-1,1)]
f.path([at(LL,.017*math.cos(a)+.0,-.0525,.030+.020*math.sin(a)) for a in np.linspace(0,2*math.pi,25)],.0022,.001)
o=f.mesh("Llave"); p,n=V(o)-np.array(LL),Nv(o); y=p[:,1]; r_=ss(.56,.70,noise(p,26,4)*.7+noise(p,90,2)*.3); red=ss(-.126,-.131,y)+((y<-.0445)&(y>-.0605)&(np.abs(p[:,2])<.0155)); red=np.clip(red,0,1)*ss(.70,.64,noise(p,44,4)); c=lerp(np.broadcast_to(STEELW*.75,p.shape)*(.8+.35*noise(p,50,3))[:,None],RUST*1.35,r_*.75); c=lerp(c,RED*1.15,red); c,ro=dirty(p,n,c,.36+.35*r_,.6); piece("Llave",o,c,ro,.9*(1-r_*.9)*(1-red),0,1500,(.1,600))
f=F(at(LL,-.05,-.075,.03),at(LL,.05,-.03,.12),.0018 if LOOK else .0010); box(f,at(LL,0,-.0525,.077),(.0190,.0016,.030),.001,.0008); cyl(f,at(LL,0,-.06,.0985),at(LL,0,-.045,.0985),.0042,.0005,True); o=f.mesh("Etiqueta",smooth=0); p,n=V(o)-np.array(LL),Nv(o); u,v=p[:,0]*np.where(n[:,1]>0,-1,1),p[:,2]; c=np.broadcast_to(CREAM2*1.1,p.shape)*(.82+.3*noise(p,30,3))[:,None]; c=lerp(c,C(.25,.012,.008),np.clip(text(u,v,"ANCLAJE",0,.076,.0078)+text(u,v,"07",0,.060,.0130),0,1)*(np.abs(n[:,1])>.5)); c,ro=dirty(p,n,c,.6+0*u,.7); piece("Llave",o,c,ro,0,0,110,(.05,600)); say("llave")
# ================= Base: pie de suelo junto al ascensor; la cápsula se posa con el centro a z = 0,640 =================
TZ=.640; f=F(at(BA,-.40,-.34,-.01),at(BA,.40,.34,.80),H*1.35); box(f,at(BA,0,0,.028),(.345,.255,.028),.012); box(f,at(BA,0,0,.070),(.235,.165,.025),.014,.02); box(f,at(BA,0,.01,.250),(.150,.105,.190),.012); box(f,at(BA,0,0,TZ-.196),(.255,.150,.022),.010); [bolt(f,at(BA,a*.300,b*.210,.05),at(BA,a*.300,b*.210,.074),.0175) for a in(-1,1) for b in(-1,1)]
for s in(-1,1):
    box(f,at(BA,s*.160,0,TZ-.1735),(.046,.138,.0045),.003); [box(f,at(BA,s*.160,b*.136,TZ-.160),(.046,.0075,.0180),.004) for b in(-1,1)]; [box(f,at(BA,s*(.160+q*.044),0,TZ-.162),(.0045,.110,.014),.002) for q in(-1,1)]                                # cuna de los patines
    for k in range(5): box(f,at(BA,s*.150,-.01,.170+k*.038),(.02,.060,.0085),.003,.002,True)
box(f,at(BA,0,-.100,.330),(.118,.012,.090),.006); box(f,at(BA,0,-.108,.330),(.106,.010,.078),.004,.001,True); cyl(f,at(BA,.062,-.098,.372),at(BA,.062,-.114,.372),.0235,.002,False,.003); cyl(f,at(BA,.062,-.106,.372),at(BA,.062,-.13,.372),.0185,.001,True)
f.path([at(BA,-.03,.112,.20),at(BA,-.03,.165,.17),at(BA,-.04,.185,.09),at(BA,-.05,.215,.070),at(BA,-.05,.245,.064)],.0145,.005)
def floorline(q,n,c,ro):
    edge_=np.maximum(np.abs(q[:,0])/.345,0); b=(q[:,2]>.045)*(q[:,2]<.060)*(np.maximum(np.abs(q[:,0])-.345+.045,np.abs(q[:,1])-.255+.045)>0)*(n[:,2]>.5); s_=((q[:,0]+q[:,1])*13%1<.5); c=lerp(c,np.where(s_[:,None],OCHRE*1.3,DARK*.7),b*ss(.68,.60,noise(q,22,4))); cu=(np.abs(q[:,2]-TZ+.1692)<.0016)*(np.abs(np.abs(q[:,0])-.160)<.040)*(np.abs(np.abs(q[:,1])-.06)<.030)*(n[:,2]>.5); c=lerp(c,COPPER*1.1,cu*1.); pan=(np.abs(q[:,0])<.1065)*(np.abs(q[:,2]-.330)<.0785)*(q[:,1]<-.095)*(q[:,1]>-.1075); return lerp(c,DARK*.9,pan*.9),ro
done("Base","Pie",f,GREY*1.15,6400,.36,BA,also=floorline); plate("Base","Chapa",at(BA,-.028,-.0975,.372),.120,.034,[("TRASLADO",0,0,.0170)],CREAM2*1.05,DARK*.5,120,.0025,False); plate("Base","Chapa2",at(BA,0,-.0975,.300),.190,.060,[("DEPOSITAR CÁPSULA",0,.0115,.0125),("LLAMAR ASCENSOR",0,-.0125,.0125)],DARK*1.4,CREAM2*1.1,200,.0025)
f=F(at(PB,-.03,-.03,-.03),at(PB,.03,.008,.03),.0016 if LOOK else .0011); f.ell(at(PB,0,-.006,0),(.0175,.0150,.0175),.001); o=f.mesh("Piloto"); piece("Piloto",o,np.broadcast_to(C(.60,.55,.48),V(o).shape),.18,0,0,200,(0,600)); say("base"); say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
if LOOK:
    studio(); glass("Vidrio",(.55,.80,.70),.07); glow("Piloto",(.1,1,.2),3.); z3=(0,0,0); caps=lambda q,r=z3:[("Capsula",q,r),("Vidrio",q,r),("Latido",q,r)]; tr=lambda o,*p:at(o,*p)
    shot("capsula",caps((0,0,FLOOR)),(-.38,-1.0,.60),(0,0,.165),50,1.1); A0=(0,0,1.25); keys=[("Llave",tr(A0,s*.268,-.075,.180),z3) for s in(-1,1)]; claw=lambda a:[(q,tr(A0,s*.160,-.072,.175),(a,0,0)) for q,s in(("Garra_Izquierda",-1),("Garra_Derecha",1))]
    shot("anclaje",[("Anclaje",A0,z3)]+claw(0)+caps(tr(A0,0,D_,0)),(-.75,-1.45,1.62),(0,-.10,1.24),48,wall=0.); shot("anclaje_abierto",[("Anclaje",A0,z3)]+claw(-75)+keys,(.65,-1.45,1.55),(0,-.10,1.28),48,wall=0.)
    shot("llave",[("Llave",(0,0,.0195),(0,90,35))],(.10,-.50,.42),(-.02,.0,.01),55); shot("base",[("Base",z3,z3),("Piloto",(.062,-.108,.372),z3)]+caps((0,0,TZ)),(-.85,-1.65,1.35),(0,0,.42),48); shot("base_vacia",[("Base",z3,z3),("Piloto",(.062,-.108,.372),z3)],(.55,-1.25,1.25),(0,0,.36),46)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
