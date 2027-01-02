"""Objetos de las cinemáticas: la mesa, la silla, el plato y la lámpara de la habitación sin puerta; la radio de mano y el maletín con los seis frascos.
Mesa, silla y maletín: origen en el suelo, en su centro; quien se sienta mira a -y. Plato, cuchara y frasco: donde se apoyan. Lámpara: el casquillo, con el cable hacia arriba. Radio: en medio del agarre, con el altavoz a -y."""
import sys; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
NAME="Cine"; ME,SI,PL,CU,LA,BO,RA,MA,FR,VI,LI=(0,0,0),(3.,0,0),(4.,0,0),(4.5,0,0),(5.2,0,0),(5.8,0,0),(6.2,0,0),(7.,0,0),(7.8,0,0),(8.,0,0),(8.2,0,0)
JO=dict(Mesa=ME,Silla=SI,Plato=PL,Cuchara=CU,Lampara=LA,Bombilla=BO,Radio=RA,Maletin=MA,Frasco=FR,Vidrio=VI,Muestra=LI)
WEIGHT={"Radio":2.6,"Plato":1.9,"Maletin":1.2,"Silla":1.3,"Frasco":1.8,"Cuchara":1.5}
exec(open(HERE_+"/../taller.py",encoding="utf8").read())
OAK=C(.120,.066,.032); rng=np.random.default_rng(11)
def grain(p,axis,seed=0.,tone=OAK):
    """Madera vieja sin barniz: veta larga, grietas finas y nudos."""
    q=p.copy()+seed; q[:,axis]*=.055; g=noise(q,30,4); f=noise(q,150,3); c=np.broadcast_to(tone,p.shape)*(.45+1.05*g)[:,None]; c=c*(1-.55*ss(.60,.72,f)*ss(.35,.6,g))[:,None]; kn=ss(.74,.82,noise(p+seed*3,7,2)); return lerp(c,tone*.35,kn*.8)
def worn(p,n,c,edge,k=1.):
    """Cantos gastados y grasa de manos."""
    c=lerp(c,C(.24,.155,.090),np.clip(edge,0,1)*.65); gr=ss(.50,.70,noise(p,6,4)); return c*(1-.35*gr*k)[:,None]
# ================= Mesa: 1,70 x 0,84 x 0,75, cinco tablones y patas cuadradas =================
TOP=.75; f=F((-.90,-.46,-.01),(.90,.46,.79),H*1.5); W_=.84/5
for i in range(5): y=-.42+W_*(i+.5); bx(f,(rng.uniform(-.006,.006),y,TOP-.0175+rng.uniform(-.0015,.0015)),(.85,W_/2-.0022,.0175),.0045,math.radians(rng.uniform(-.5,.5)))
for sx in(-1,1):
    for sy in(-1,1): box(f,(sx*.745,sy*.335,.36),(.037,.037,.36),.005)
    box(f,(sx*.745,0,.655),(.016,.315,.052),.004); box(f,(sx*.745,0,.150),(.016,.315,.026),.004)
for sy in(-1,1): box(f,(0,sy*.335,.655),(.72,.016,.052),.004)
box(f,(0,0,.150),(.73,.022,.022),.004)
o=f.mesh("Tabla"); p,n=V(o),Nv(o); x,y,z=p.T; top=z>TOP-.040; leg=(~top)*(np.abs(np.abs(x)-.745)<.045)*(np.abs(np.abs(y)-.335)<.045); rail=(~top)&(~leg); i_=np.clip(np.floor((y+.42)/W_),0,4)
c=np.where(top[:,None],grain(p+np.stack([i_*3.1,i_*1.7,0*x],1),0),np.where(leg[:,None],grain(p,2,5.),np.where((np.abs(y)>.30)[:,None]|(np.abs(y)<.03)[:,None],grain(p,0,9.),grain(p,1,2.))))
ed=ss(.010,0,np.minimum(.85-np.abs(x),.42-np.abs(y)))*top+ss(.008,0,z)*.2; c=worn(p,n,c,ed*ss(.35,.6,noise(p,18,3)))
t_=top*(n[:,2]>.5); ring=np.zeros(len(p))
for cx,cy,r in((.30,.10,.045),(-.42,-.16,.040),(.52,-.20,.043),(-.12,.20,.038)): ring=np.maximum(ring,bell(np.hypot(x-cx,y-cy),r,.0028)*ss(.38,.6,noise(p,26,3)))
c=lerp(c,OAK*.25,ring*t_*.8); pale=ss(.20,.16,np.hypot((x)*.9,(y+.24)*1.25))*t_; c=lerp(c,c*1.55+.012,pale*.55)                   # un sitio gastado: el suyo, siempre el mismo
sc_=np.zeros(len(p))
for k in range(5): u=x-(-.052+k*.026)+(y+.33)*.10*math.sin(k*2.1); sc_=np.maximum(sc_,ss(.0030,.0008,np.abs(u))*ss(-.405,-.385,y)*ss(-.245-.02*math.sin(k*1.7),-.285,y))   # cinco surcos de uñas en el borde
c=lerp(c,C(.33,.22,.13),sc_*t_*.85); c=lerp(c,DARK*.4,np.clip(ss(W_/2-.0055,W_/2-.0025,np.abs(y+.42-W_*(i_+.5)))*t_,0,1)*.8); ro=.72+.15*noise(p,20,3)-.14*pale*t_; c,ro=dirty(p,n,c,ro,.9); piece("Mesa",o,c,ro,0,0,3600,(.45,240)); say("mesa")
# ================= Silla: recta, de cocina, con tres travesaños y el asiento de tabla =================
SH=.455; f=F(at(SI,-.27,-.27,-.01),at(SI,.27,.31,1.02),H*1.15)
bx(f,at(SI,0,-.005,SH-.011),(.212,.208,.011),.006); f.ell(at(SI,0,-.02,SH+.060),(.19,.17,.064),.010,True)
for s in(-1,1):
    f.path([at(SI,s*.180,-.178,0),at(SI,s*.180,-.178,.20),at(SI,s*.180,-.176,SH-.018)],[.0150,.0185,.0190],.004)
    f.path([at(SI,s*.180,.196,0),at(SI,s*.180,.184,.22),at(SI,s*.180,.184,SH),at(SI,s*.176,.208,.72),at(SI,s*.172,.246,.985)],[.0150,.0180,.0190,.0170,.0130],.004); f.ell(at(SI,s*.172,.248,.992),(.0165,.0165,.0165),.006)
    f.path([at(SI,s*.180,-.178,.150),at(SI,s*.180,.186,.150)],.0095,.005); f.path([at(SI,s*.180,-.178,.265),at(SI,s*.180,.184,.265)],.0095,.005); box(f,at(SI,s*.180,.002,SH-.040),(.0085,.180,.020),.003)
f.path([at(SI,-.18,-.178,.215),at(SI,.18,-.178,.215)],.0105,.005); f.path([at(SI,-.18,.186,.215),at(SI,.18,.186,.215)],.0095,.005); [box(f,at(SI,0,y,SH-.040),(.180,.0085,.020),.003) for y in(-.178,.184)]
for z,y,h in((.615,.196,.026),(.755,.213,.026),(.905,.234,.034)): f.path([at(SI,x,y+.014*(1-(x/.17)**2)+.002,z+dz) for dz in(0,) for x in np.linspace(-.172,.172,9)],.010,.003); w_,(X,Y,Z)=f.win(at(SI,-.172,y-.03,z-h-.02),at(SI,.172,y+.05,z+h+.02)); X=X-SI[0]; f.put(w_,np.maximum(np.maximum(np.abs(Y-y-.014*(1-(X/.17)**2))-.0062,np.abs(Z-z-.006*(1-(X/.17)**2))-h),np.abs(X)-.170).astype(np.float32),.003)
o=f.mesh("Silla"); p,n=V(o)-np.array(SI),Nv(o); x,y,z=p.T; seat=(np.abs(z-SH+.011)<.022)*(np.abs(x)<.214)*(y<.205); post=(np.abs(np.abs(x)-.178)<.026)*(~seat.astype(bool)); c=np.where(seat.astype(bool)[:,None],grain(p,1,3.),np.where(post[:,None],grain(p,2,7.),grain(p,0,1.)))
ed=ss(.014,0,np.minimum(.212-np.abs(x),.208-np.abs(y+.005)))*seat+ss(.92,.99,z)*.7+ss(.05,.0,z)*.5; c=worn(p,n,c,ed*ss(.35,.6,noise(p,22,3))); sat=seat*(n[:,2]>.5)*ss(.16,.08,np.hypot(x,y+.02)); c=lerp(c,c*1.4+.008,sat*.6)
rope=np.zeros(len(p))                                                                                                     # rozaduras de cuerda en los brazos del respaldo y en las patas
for z0 in(.560,.573,.586,.110,.122): rope=np.maximum(rope,bell(z,z0,.0042)*post*(y>.1 if z0>.3 else 1))
c=lerp(c,C(.30,.20,.12),rope*.75); ro=.70+.15*noise(p,24,3)-.16*sat; c,ro=dirty(p,n,c,ro,.8); piece("Silla",o,c,ro,0,0,3400,(.45,260)); say("silla")
# ================= Plato de loza desportillado y cuchara =================
f=F(at(PL,-.135,-.135,-.006),at(PL,.135,.135,.04),.0022 if LOOK else .0013); w_,(X,Y,Z)=f.win(at(PL,-.135,-.135,-.006),at(PL,.135,.135,.04)); X=X-PL[0]; r=np.hypot(X,Y); prof=.0035+.0175*np.clip((r-.066)/.052,0,1)**1.15+.0035*np.clip((r-.085)/.035,0,1); f.put(w_,np.maximum(np.abs(Z-prof-.0015)-.0026,r-.1205).astype(np.float32),.002); cyl(f,at(PL,0,0,0),at(PL,0,0,.004),.064,.002)
f.ell(at(PL,.113,.050,.026),(.011,.008,.010),.001,True); f.ell(at(PL,-.070,.101,.026),(.006,.007,.008),.001,True)
o=f.mesh("Plato"); p,n=V(o)-np.array(PL),Nv(o); x,y,z=p.T; r=np.hypot(x,y); c=np.broadcast_to(C(.60,.57,.49),p.shape)*(.88+.18*noise(p,20,3))[:,None]; c=lerp(c,C(.06,.10,.17),(bell(r,.1135,.0016)+bell(r,.1085,.0008))*(n[:,2]>.2)*ss(.72,.60,noise(p,30,3))); cr=ss(.012,.004,np.abs(noise(p+3,13,4)-.5))*(r>.05); c=lerp(c,C(.16,.12,.08),cr*.55); chip=ss(.017,.011,np.hypot(x-.113,y-.050))+ss(.011,.007,np.hypot(x+.070,y-.101)); c=lerp(c,C(.33,.25,.17),np.clip(chip,0,1)); st=ss(.060,.030,np.hypot(x+.008,y-.006)*(1+.5*noise(p,40,3)))*(n[:,2]>.4); c=lerp(c,C(.085,.020,.012),st*.75*ss(.30,.62,noise(p,34,4)))
c,ro=dirty(p,n,c,.24+.5*np.clip(chip,0,1)+.15*st,.35); piece("Plato",o,c,ro,0,0,900,(.03,600))
f=F(at(CU,-.025,-.11,-.004),at(CU,.025,.11,.022),.0016 if LOOK else .0009); f.ell(at(CU,0,-.078,.0055),(.0205,.0300,.0075),.002); f.ell(at(CU,0,-.078,.0115),(.0180,.0270,.0078),.001,True); f.path([at(CU,0,-.050,.0050),at(CU,0,-.030,.0095),at(CU,0,.030,.0080),at(CU,0,.095,.0035)],[.0035,.0028,.0032,.0050],.003,False,.55); o=f.mesh("Cuchara"); p,n=V(o)-np.array(CU),Nv(o); t=ss(.50,.72,noise(p,40,4)); c=lerp(np.broadcast_to(STEEL*.95,p.shape),C(.09,.075,.05),t*.8); piece("Cuchara",o,c,.30+.4*t,.95*(1-t*.6),0,420,(.05,600)); say("plato")
# ================= Lámpara: pantalla de chapa esmaltada, casquillo y 1,2 m de cable =================
f=F(at(LA,-.22,-.22,-.15),at(LA,.22,.22,1.22),.0052 if LOOK else .0036); w_,(X,Y,Z)=f.win(at(LA,-.22,-.22,-.15),at(LA,.22,.22,.06)); X=X-LA[0]; r=np.hypot(X,Y); zc=-.018-.100*np.clip((r-.030)/.160,0,1)**1.5; f.put(w_,np.maximum(np.maximum(np.abs(Z-zc)-.0034,r-.190),-(r-.020)).astype(np.float32),.003); an=np.linspace(0,2*math.pi,41); f.path([at(LA,.189*math.cos(a),.189*math.sin(a),-.118) for a in an],.0050,.002)
cyl(f,at(LA,0,0,-.045),at(LA,0,0,.032),.0235,.004); cyl(f,at(LA,0,0,.025),at(LA,0,0,.050),.0120,.004); f.path([at(LA,.004*math.sin(t*7),.004*math.cos(t*5),.04+t*1.16) for t in np.linspace(0,1,13)],.0062,.002)
o=f.mesh("Lampara"); p,n=V(o)-np.array(LA),Nv(o); x,y,z=p.T; r=np.hypot(x,y); ins=(n[:,2]<-.1)*(r>.03)*(z<0); c,ro=enamel(p*2,n,C(.045,.075,.062),.3+0*x); c=lerp(c,C(.55,.50,.40)*(.8+.3*noise(p,30,3))[:,None],ins*1.); c=lerp(c,BAKE if "BAKE" in globals() else C(.03,.018,.013),(r<.030)*(z<.05)); c=lerp(c,RUBBER*1.2,(r<.014)*(z>.045)); ru=ss(.62,.74,noise(p,14,4)+.25*ss(.170,.190,r))*(r>.03); c=lerp(c,RUST*1.1,ru); c,ro=dirty(p,n,c,np.where(ru>.4,.85,ro),.9); piece("Lampara",o,c,ro,0,0,1500)
f=F(at(BO,-.04,-.04,-.11),at(BO,.04,.04,.012),.0022 if LOOK else .0015); f.ell(at(BO,0,0,-.062),(.030,.030,.032),.004); f.cone(at(BO,0,0,-.042),at(BO,0,0,0),.022,.013,.016); o=f.mesh("Bombilla"); piece("Bombilla",o,np.broadcast_to(C(.62,.52,.36),V(o).shape),.15,0,0,300,(0,600)); say("lampara")
# ================= Radio de mano: 62 x 36 x 150 mm, antena corta, altavoz ranurado y botón lateral =================
f=F(at(RA,-.045,-.032,-.085),at(RA,.045,.030,.240),.0022 if LOOK else .00125); box(f,at(RA,0,0,0),(.0300,.0160,.0740),.0055); box(f,at(RA,0,.004,-.034),(.0315,.0165,.0400),.0045,.002); box(f,at(RA,0,-.0155,.028),(.0240,.0025,.0330),.003,.001)
for k in range(8): box(f,at(RA,0,-.0180,.006+k*.0062),(.0195,.0032,.0013),.0006,.0004,True)
cyl(f,at(RA,-.0185,.001,.070),at(RA,-.0185,.001,.088),.0082,.002,False,.002); f.path([at(RA,-.0185,.001,.084),at(RA,-.0185,.001,.140),at(RA,-.0185,.001,.215)],[.0066,.0054,.0042],.002); f.ell(at(RA,-.0185,.001,.216),(.0052,.0052,.0052),.001)
for x0,h in((.0060,.0125),(.0215,.0100)): cyl(f,at(RA,x0,.001,.070),at(RA,x0,.001,.074+h),.0068,.001,False,.0015); [cyl(f,at(RA,x0+.0068*math.cos(a),.001+.0068*math.sin(a),.077),at(RA,x0+.0068*math.cos(a),.001+.0068*math.sin(a),.076+h),.0009,.0005,True) for a in np.linspace(0,2*math.pi,13)[:-1]]
box(f,at(RA,-.0315,-.001,.020),(.0026,.0085,.0200),.0015,.0008); [cyl(f,at(RA,a*.0255,-.014,z),at(RA,a*.0255,-.0178,z),.0026,.0005) for a in(-1,1) for z in(-.066,.062)]; box(f,at(RA,0,.0215,.012),(.0075,.0035,.0330),.0025,.0015)
o=f.mesh("Radio"); p,n=V(o)-np.array(RA),Nv(o); x,y,z=p.T; c=np.broadcast_to(C(.026,.028,.027),p.shape)*(.8+.4*noise(p,50,3))[:,None]; c=lerp(c,C(.060,.066,.050),((z<.0055)*(z>-.0745)*(np.abs(x)>-1)*(np.abs(z+.034)<.0398))*1.); c=lerp(c,DARK*.35,(np.abs(x)<.0195)*(y<-.0155)*(z>.004)*(z<.0515)*(np.abs(((z-.006)/.0062+.5)%1-.5)<.20)); c=lerp(c,OCHRE*1.1,(x<-.0332)*(np.abs(z-.020)<.0205)*.8); ed=np.clip(ss(.0045,.0005,.0315-np.abs(x))*ss(.0045,.0005,.0170-np.abs(y)),0,1)*ss(.38,.60,noise(p,60,3)); c=lerp(c,C(.20,.20,.19),ed*.8)
c=lerp(c,CREAM2*1.1,(y<-.012)*(n[:,1]<-.4)*np.maximum(text(x,z,"CENTRAL",0,-.022,.0076),text(x,z,"CANAL 7",0,-.040,.0076))*ss(.74,.62,noise(p,80,3))); c,ro=dirty(p,n,c,.50-.18*ed,.55); piece("Radio",o,c,ro,0,0,2100,(.12,700)); say("radio")
# ================= Maletín abierto con seis alojamientos; el frasco, aparte =================
f=F(at(MA,-.29,-.20,-.01),at(MA,.29,.33,.44),H*.9); box(f,at(MA,0,0,.062),(.262,.168,.060),.010); box(f,at(MA,0,0,.118),(.246,.152,.022),.004,.002,True); box(f,at(MA,0,0,.088),(.245,.151,.016),.004)
SLOT=[(-.155+.155*(k%3),-.070+.140*(k//3)) for k in range(6)]; [cyl(f,at(MA,a,b,.060),at(MA,a,b,.13),.0345,.002,True) for a,b in SLOT]
L=math.radians(14); lid=lambda u,v,w: at(MA,u,.176+math.sin(L)*v+math.cos(L)*w,.126+math.cos(L)*v-math.sin(L)*w); w_,(X,Y,Z)=f.win(at(MA,-.28,.13,.10),at(MA,.28,.32,.44)); X=X-MA[0]; Y=Y-.176; Z=Z-.126; v=Y*math.sin(L)+Z*math.cos(L); w2=Y*math.cos(L)-Z*math.sin(L); lid_=np.maximum(np.maximum(np.abs(X)-.262,np.abs(v-.160)-.160),np.abs(w2-.018)-.018); hol=np.maximum(np.maximum(np.abs(X)-.248,np.abs(v-.160)-.146),np.abs(w2-.006)-.020); f.put(w_,lid_.astype(np.float32),.004); f.put(w_,hol.astype(np.float32),.002,True)
for s in(-1,1): cyl(f,at(MA,s*.170-.030,.172,.124),at(MA,s*.170+.030,.172,.124),.0080,.002); box(f,at(MA,s*.150,-.170,.098),(.020,.006,.022),.003); [f.ell(at(MA,s*.256,b*.162,.010),(.014,.014,.012),.004) for b in(-1,1)]
f.path([at(MA,-.060,-.168,.070),at(MA,-.055,-.196,.070),at(MA,.055,-.196,.070),at(MA,.060,-.168,.070)],.0085,.004)
o=f.mesh("Maletin"); p,n=V(o)-np.array(MA),Nv(o); x,y,z=p.T; foam=(np.abs(x)<.2465)*(np.abs(y)<.1525)*(z<.1055)*(z>.05)*(n[:,2]>-.2); c,ro=enamel(p*1.6,n,C(.070,.078,.060),.34+0*x); c=lerp(c,C(.018,.018,.019)*(.7+.7*noise(p,120,2))[:,None],foam*1.); ro=np.where(foam>.5,.95,ro); st=(np.abs(y+.168)<.012)*(n[:,1]<-.5); c=lerp(c,CREAM2,st*text(x,z,"07",.097,.062,.034)*ss(.72,.62,noise(p,50,3))); c,ro=dirty(p,n,c,ro,.8); piece("Maletin",o,c,ro,0,0,3000); say("maletin")
f=F(at(FR,-.04,-.04,-.005),at(FR,.04,.04,.15),.0022 if LOOK else .0013); cyl(f,at(FR,0,0,0),at(FR,0,0,.018),.0310,.002,False,.003); cyl(f,at(FR,0,0,.104),at(FR,0,0,.128),.0310,.002,False,.003); cyl(f,at(FR,0,0,.126),at(FR,0,0,.136),.0140,.002); [cyl(f,at(FR,.0270*math.cos(a),.0270*math.sin(a),.014),at(FR,.0270*math.cos(a),.0270*math.sin(a),.108),.0022,.001) for a in np.linspace(0,2*math.pi,4)[:-1]+.5]
o=f.mesh("Frasco"); p,n=V(o)-np.array(FR),Nv(o); c,ro=enamel(p*3,n,STEEL*.55,.3+0*p[:,0]); c,ro=dirty(p,n,c,ro*0+.38,.5); piece("Frasco",o,c,ro,.8,0,800)
f=F(at(VI,-.035,-.035,.010),at(VI,.035,.035,.115),.0026 if LOOK else .0018); cyl(f,at(VI,0,0,.016),at(VI,0,0,.106),.0245,.001); o=f.mesh("Vidrio"); piece("Vidrio",o,np.broadcast_to(C(.6,.62,.58),V(o).shape),.08,0,0,220,(0,600))
f=F(at(LI,-.035,-.035,.010),at(LI,.035,.035,.115),.0026 if LOOK else .0018); cyl(f,at(LI,0,0,.018),at(LI,0,0,.078),.0218,.001); o=f.mesh("Muestra"); p=V(o)-np.array(LI); piece("Muestra",o,lerp(np.broadcast_to(C(.30,.020,.016),p.shape),C(.60,.08,.03),ss(.45,.7,noise(p,40,4))),.3,0,0,260,(0,600)); say("frasco"); say("piezas",len(PIECES),sum(len(o.data.vertices) for _,o,_ in PIECES))
if LOOK:
    studio(); z3=(0,0,0); glass("Vidrio",(.7,.8,.75),.12); glow("Muestra",(.8,.05,.03),1.2); glow("Bombilla",(1,.66,.28),3.)
    room=[("Mesa",z3,z3),("Silla",(0,-.62,0),(0,0,180)),("Plato",(0,-.24,TOP),z3),("Cuchara",(.17,-.22,TOP),(0,0,8)),("Lampara",(0,-.05,1.62),z3),("Bombilla",(0,-.05,1.60),z3)]
    shot("sala",room,(2.1,-2.5,1.65),(0,-.15,.72),42); shot("mesa",[("Mesa",z3,z3),("Plato",(0,-.24,TOP),z3),("Cuchara",(.17,-.22,TOP),(0,0,8))],(.15,-1.15,1.45),(0,-.16,TOP),45); shot("silla",[("Silla",z3,z3)],(-.95,-1.55,1.10),(0,0,.48),50)
    shot("radio",[("Radio",(0,0,.085),(0,0,20))],(-.16,-.52,.26),(0,0,.135),60); shot("maletin",[("Maletin",z3,z3)]+[(q,(a,b,.062),z3) for a,b in SLOT for q in("Frasco","Vidrio","Muestra")],(-.60,-.95,.75),(0,.02,.13),50)
    say("láminas"); sys.exit()
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
