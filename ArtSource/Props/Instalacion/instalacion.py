"""El exterior de la Instalación 04 (usuario, 2027-01-01: «no parece un laboratorio secreto, parece una bodega»; «se supone que debe salir hacia arriba»):
un portón blindado metido en la ladera y, delante, una trampilla en el suelo por la que emerge la cabina.
  Portal       la bocamina de hormigón con las dos hojas blindadas, el 04, las rotativas y las cámaras     (origen: el suelo, en el umbral; mira a -y)
  Marco        el brocal de la trampilla, a ras de suelo                                                   (origen: el centro del hueco)
  Hoja_I, Hoja_D  las dos hojas de acero                                                                   (origen: su bisagra)
  Blindaje     lo que se ve de la cabina por fuera cuando sale: caja de acero con nervios y balizas         (origen: el de la cabina: suelo, frente en y=0, fondo hacia +y)
  Seta         respiradero; Garita; Mastil (foco alto); Senal (cartel de la valla); Antena
  y Ladera.bin, la roca: solo forma, con la textura de roca del juego repetida.
blender -b --python instalacion.py -- Instalacion [mirar] <carpeta de este archivo>     Metros; z arriba (Unity: x, z, y)."""
import sys,os,struct; HERE_=sys.argv[-1]
src_=open(HERE_+"/../Laboratorio/laboratorio.py",encoding="utf8").read(); exec(src_[src_.index("import sys"):src_.index("# ======")])
concrete=lambda di=.75,low=.9: paint((.24,.235,.215),.86,0,0,di,(.33,.32,.29),low,.35); steel=lambda ru=.55: paint((.115,.130,.125),.46,.55,ru,.45,(.36,.35,.32),.5,.5); OLIVE=(.085,.100,.060)
def ribs(k,x0,x1,z0,z1,n,y,t=.06,w=.045):
    for x in np.linspace(x0,x1,n): k.box((x,y,(z0+z1)/2),(w,t,(z1-z0)/2),.012)
# ---- Portal: 10,4 de ancho, 6,2 de alto y 2,6 de fondo ----
part("Portal"); k=Low(); W,T,D=2.45,4.05,2.3
for s in(-1,1): k.box((s*3.45,D*.5-.75,2.2),(1.00,D*.5+.75,2.2),.10); k.box((s*4.85,D*.5+.10,1.55),(.55,D*.5,1.55),.12,Matrix.Rotation(math.radians(s*7),3,"Y"))
k.box((0,D*.5-.85,T+.70),(4.75,D*.5+.90,.72),.14); k.box((0,-.95,T+1.50),(3.4,.50,.20),.08); k.box((0,-.62,-.03),(3.6,1.2,.06),.02); put(k,"Hormigon",concrete())
k=Low(); [k.box((s*3.45,-1.56,z),(.86,.035,.04),.01) for s in(-1,1) for z in(.9,1.9,2.9,3.9)]; [k.tube((s*(3.45+a*.62),-1.60,z),(s*(3.45+a*.62),-1.52,z),.040,8) for s in(-1,1) for a in(-1,1) for z in(.45,1.4,2.4,3.4)]; put(k,"Zunchos",steel(.75))
k=Low()                                                                                       # las dos hojas: planchas con nervios y cerrojos
for s in(-1,1): k.box((s*W*.5,.55,T*.5),(W*.5-.012,.13,T*.5),.03); ribs(k,s*.28,s*(W-.22),.25,T-.25,5,.40); [k.box((s*W*.5,.385,z),(W*.5-.05,.06,.075),.015) for z in(.32,1.35,2.70,T-.32)]; [k.tube((s*(W-.12),.30,z),(s*(W+.16),.30,z),.085,12) for z in(.85,2.02,3.2)]
put(k,"Hojas",steel(.60)); k=Low(); [lathe(k,(s*.62,.27,2.02),(0,-1,0),[(.26,0),(.31,0),(.31,.045),(.26,.045)],26) for s in(-1,1)]; [k.tube((s*.62+.28*math.cos(a),.245,2.02+.28*math.sin(a)),(s*.62-.28*math.cos(a),.245,2.02-.28*math.sin(a)),.018,8) for s in(-1,1) for a in(0,1.047,2.094)]; [lathe(k,(s*.62,.36,2.02),(0,-1,0),[(0,0),(.085,0),(.085,.15),(0,.15)],16) for s in(-1,1)]; put(k,"Volantes",paint(RED,.45,.2,.45,.4,(.4,.36,.3)))
k=Low(); [k.box((s*(.012+.0),.405,T*.5),(.055,.035,T*.5-.02),.006) for s in(-1,1)]; [k.box((s*(W+.02),-.15,T*.5),(.045,.55,T*.5),.006) for s in(-1,1)]; k.box((0,-.15,T-.02),(W+.05,.55,.045),.006); put(k,"Amarillo",paint(YEL,.5,.1,.45,.5,(.14,.13,.11)))
def digits(k,y,cx,cz,h,t,dep):
    """04, en planchas."""
    w=h*.56
    for dx in(-1,1): k.box((cx-h*.42+dx*(w/2-t/2),y,cz),(t/2,dep,h/2),.01)
    for dz in(-1,1): k.box((cx-h*.42,y,cz+dz*(h/2-t/2)),(w/2,dep,t/2),.01)
    k.box((cx+h*.42+(w/2-t/2),y,cz),(t/2,dep,h/2),.01); k.box((cx+h*.42-(w/2-t/2),y,cz+h*.24),(t/2,dep,h*.26),.01); k.box((cx+h*.42,y,cz-h*.03),(w/2,dep,t/2),.01)
k=Low(); digits(k,-1.76,0,T+.72,.92,.155,.035); put(k,"Numero",paint((.60,.585,.53),.6,0,.35,.55,(.22,.21,.19)),30,1.3); k=Low(); letters(k,"PROGRAMA VIGIL",(-2.9,-1.758,T+.86),.155); letters(k,"NIVEL DE ACCESO 4",(-2.9,-1.758,T+.60),.10); letters(k,"SIN SALIDA",(2.95,-1.758,T+.86),.155); letters(k,"DURANTE EL CICLO",(2.95,-1.758,T+.60),.10); put(k,"Letras",paint((.56,.545,.49),.65,0,.3,.5),30,1.5)
k=Low()
for s in(-1,1): k.tube((s*2.75,-1.45,T-.02),(s*2.75,-1.45,T-.16),.11,16); k.box((s*4.35,-1.50,3.95),(.10,.22,.07),.015); k.tube((s*4.35,-1.72,3.95),(s*4.35,-1.84,3.95),.055,14); k.path([(s*4.35,-1.35,3.98),(s*4.35,-1.30,4.20)],.03,8)
k.box((3.45,-1.60,1.35),(.17,.05,.25),.012); k.box((3.45,-1.655,1.45),(.11,.008,.07),.004); [k.box((3.45+.06*(i%3-1),-1.655,1.32-.055*(i//3)),(.020,.008,.018),.003) for i in range(9)]; put(k,"Camaras",black())
k=Low(); [k.path([(s*4.55,-.9,T+1.35),(s*4.55,-1.35,T+.9),(s*4.55,-1.52,3.6),(s*4.60,-1.52,.1)],.035,8) for s in(-1,1)]; [k.path([(s*4.38,-.9,T+1.35),(s*4.38,-1.42,T+.9),(s*4.38,-1.52,3.3),(s*4.2,-1.55,.1)],.022,8) for s in(-1,1)]; k.path([(3.45,-1.56,1.1),(3.45,-1.58,.05)],.02,6); put(k,"Cables",rubber())
part("Portal_Luz"); k=Low(); [lathe(k,(s*2.75,-1.45,T-.16),(0,0,-1),[(.085,0),(.090,.06),(.060,.12),(0,.13)],16) for s in(-1,1)]; put(k,"Rotativas",paint((.9,.35,.06),.2),30,.3)
# ---- Trampilla: hueco de 3,90 x 3,50 ----
HX,HY=1.95,1.75
part("Marco"); k=Low(); [k.box((s*(HX+.28),0,.045),(.28,HY+.56,.075),.02) for s in(-1,1)]; [k.box((0,s*(HY+.28),.045),(HX,.28,.075),.02) for s in(-1,1)]; put(k,"Acero",steel(.55)); k=Low()
for s in(-1,1):
    for i in range(13): k.box((s*(HX+.28),-HY-.45+i*(2*HY+.9)/12,.121),(.20,.065,.003),.001,Matrix.Rotation(math.radians(s*32),3,"Z"))
    for i in range(12): k.box((-HX+.15+i*(2*HX-.3)/11,s*(HY+.28),.121),(.065,.20,.003),.001,Matrix.Rotation(math.radians(s*32),3,"Z"))
put(k,"Franjas",paint(YEL,.6,0,.4,.6,(.12,.11,.1))); k=Low(); [k.tube((a*(HX+.42),b*(HY+.42),.10),(a*(HX+.42),b*(HY+.42),.24),.07,12) for a in(-1,1) for b in(-1,1)]; [k.box((s*(HX+.06),y,.14),(.07,.14,.05),.012) for s in(-1,1) for y in(-1.15,0,1.15)]; put(k,"Bisagras",black())
part("Marco_Luz"); k=Low(); [lathe(k,(a*(HX+.42),b*(HY+.42),.24),(0,0,1),[(.062,0),(.062,.05),(.035,.085),(0,.09)],12) for a in(-1,1) for b in(-1,1)]; put(k,"Balizas",paint((.9,.35,.06),.2),30,.3)
for s,n in((1,"Hoja_I"),(-1,"Hoja_D")):                                                       # cerradas, sin giro; se abren hacia fuera alrededor de y
    part(n); k=Low(); k.box((s*HX*.5,0,.055),(HX*.5-.006,HY-.01,.055),.015); ribs(k,s*.30,s*(HX-.18),-.075,.0,4,0,HY-.12,.05); [k.box((s*HX*.5,y,-.045),(HX*.5-.05,.05,.05),.012) for y in(-1.3,0,1.3)]; put(k,"Acero",steel(.50)); k=Low(); [k.box((s*(.25+.34*i),y,.1115),(.10,.012,.003),.001,Matrix.Rotation(math.radians(45 if (i+j)%2 else -45),3,"Z")) for i in range(5) for j,y in enumerate(np.linspace(-1.5,1.5,13))]; put(k,"Relieve",paint((.20,.21,.20),.4,.7,.3,.4,(.45,.44,.42))); k=Low(); k.box((s*(HX-.035),0,.113),(.035,HY-.03,.003),.001); put(k,"Canto",paint(YEL,.6,0,.45,.5,(.12,.11,.1)))
# ---- Blindaje de la cabina: 3,62 de ancho, 3,10 de fondo y 3,05 de alto; por dentro caben los 3,26 x 2,90 ----
part("Blindaje"); k=Low(); [k.box((s*1.76,1.43,1.50),(.045,1.53,1.55),.02) for s in(-1,1)]; k.box((0,2.95,1.50),(1.76,.045,1.55),.02); k.box((0,1.43,3.02),(1.80,1.56,.055),.02); [k.box((s*1.36,-.075,1.30),(.40,.035,1.30),.012) for s in(-1,1)]; k.box((0,-.075,2.75),(1.76,.035,.24),.012); put(k,"Planchas",steel(.45)); k=Low(); [k.box((s*1.815,y,1.48),(.035,.05,1.48),.010) for s in(-1,1) for y in np.linspace(.05,2.85,6)]; [k.box((s*1.815,1.45,z),(.030,1.48,.05),.010) for s in(-1,1) for z in(.10,1.55,2.90)]; [k.box((s*1.60,-.12,1.50),(.06,.035,1.50),.010) for s in(-1,1)]; k.box((0,-.12,2.93),(1.64,.035,.06),.010); [k.box((x,3.005,1.48),(.05,.03,1.48),.01) for x in np.linspace(-1.6,1.6,5)]; [k.tube((a*1.60,y,3.05),(a*1.60,y,3.16),.05,10) for a in(-1,1) for y in(.12,2.74)]; put(k,"Nervios",steel(.65))
k=Low(); [k.box((s*1.03,-.1135,1.20),(.055,.004,1.18),.002) for s in(-1,1)]; k.box((0,-.1135,2.45),(1.085,.004,.055),.002); [k.box((-1.5+.30*i,-.1135,2.66),(.075,.004,.035),.001,Matrix.Rotation(math.radians(30),3,"Y")) for i in range(11)]; put(k,"Amarillo",paint(YEL,.55,0,.4,.5,(.14,.13,.11))); k=Low(); digits(k,-.116,-1.31,1.98,.235,.045,.004); put(k,"Numero",paint((.58,.57,.52),.6,0,.3,.5),30,1.4); k=Low(); letters(k,"CARGA MÁXIMA",(1.315,-.114,2.05),.036); letters(k,"6 PERSONAS",(1.315,-.114,1.97),.046); put(k,"Letras",paint((.58,.57,.52),.6,0,.3,.5),30,1.6)
part("Blindaje_Luz"); k=Low(); [lathe(k,(a*1.60,y,3.16),(0,0,1),[(.075,0),(.078,.06),(.045,.12),(0,.13)],14) for a in(-1,1) for y in(.12,2.74)]; put(k,"Balizas",paint((.9,.35,.06),.2),30,.3)
# ---- Alrededor ----
part("Seta"); k=Low(); lathe(k,(0,0,0),(0,0,1),[(.62,0),(.62,.22),(.40,.26),(.40,1.15),(0,1.15)],22); put(k,"Fuste",concrete(.8,.5)); k=Low(); lathe(k,(0,0,1.15),(0,0,1),[(.34,0),(.34,.30),(.72,.16),(.76,.20),(.66,.42),(.30,.56),(0,.58)],22); [k.box((.37*math.cos(a),.37*math.sin(a),1.30),(.012,.012,.15),0) for a in np.linspace(0,6.28,13)[:-1]]; put(k,"Sombrero",steel(.7))
part("Garita"); k=Low(); k.box((0,0,.06),(1.05,1.05,.06),.02); k.box((0,.95,1.25),(.95,.05,1.15),.01); [k.box((s*.95,0,.60),(.05,.95,.50),.01) for s in(-1,1)]; k.box((-.45,-.95,.60),(.50,.05,.50),.01); [k.box((a*.95,b*.95,1.75),(.05,.05,.65),.01) for a in(-1,1) for b in(-1,1)]; k.box((0,0,2.46),(1.20,1.20,.07),.03); k.box((0,.60,1.05),(.85,.28,.025),.008); put(k,"Cuerpo",paint(OLIVE,.6,.1,.5,.6,(.24,.22,.18),.7)); k=Low(); [k.box((s*.95,0,1.72),(.004,.90,.62),0) for s in(-1,1)]; k.box((-.45,-.95,1.72),(.45,.004,.62),0); put(k,"Cristal",paint((.05,.07,.07),.08,0,0,.6),30,.3); k=Low(); k.box((.15,.62,1.22),(.16,.14,.14),.01); k.box((-.35,.60,1.10),(.10,.12,.02),.003); put(k,"Dentro",black())
part("Mastil"); k=Low(); [k.tube((a*.28,b*.28,0),(a*.14,b*.14,7.0),.030,8) for a in(-1,1) for b in(-1,1)]
for i in range(9):
    z0,z1=.25+.75*i,1.0+.75*i; r=lambda z: .28-.14*z/7
    for a,b,c,d in((-1,-1,1,-1),(1,-1,1,1),(1,1,-1,1),(-1,1,-1,-1)): k.tube((a*r(z0),b*r(z0),z0),(c*r(z1),d*r(z1),z1),.012,6); k.tube((a*r(z1),b*r(z1),z1),(c*r(z1),d*r(z1),z1),.012,6)
k.box((0,0,7.05),(.95,.10,.05),.01); put(k,"Torre",steel(.8)); k=Low(); [k.box((x,-.16,7.20),(.20,.12,.16),.02,Matrix.Rotation(math.radians(26),3,"X")) for x in(-.66,0,.66)]; put(k,"Cajas",black()); k=Low(); k.box((0,0,.10),(.45,.45,.10),.02); put(k,"Base",concrete())
part("Mastil_Luz"); k=Low(); [k.box((x,-.285,7.14),(.17,.006,.13),.004,Matrix.Rotation(math.radians(26),3,"X")) for x in(-.66,0,.66)]; put(k,"Lentes",paint((.85,.82,.70),.2),30,.3)
part("Senal"); k=Low(); k.box((0,-.02,0),(.62,.008,.44),.004); put(k,"Chapa",paint((.62,.60,.52),.55,.1,.14,.16,(.42,.38,.31))); k=Low(); k.box((0,-.030,.335),(.60,.002,.085),0); put(k,"Franja",paint(RED,.5,0,.3,.4)); k=Low(); letters(k,"PELIGRO",(0,-.0335,.335),.105); put(k,"Blanca",paint((.62,.60,.54),.6),30,1.4); k=Low(); letters(k,"ESTACIÓN METEOROLÓGICA",(0,-.0300,.150),.074); letters(k,"PROHIBIDO EL PASO",(0,-.0300,.025),.072); letters(k,"SE DISPARA SIN AVISO",(0,-.0300,-.110),.060); letters(k,"D.G. VIGIL",(0,-.0300,-.300),.050); put(k,"Negra",black(),30,1.4)
part("Antena"); k=Low(); k.tube((0,0,0),(0,0,11.5),.085,12,.035); [k.tube((0,0,10.2+.45*i),(a*(.62-.13*i),0,10.2+.45*i),.016,6) for i in range(3) for a in(-1,1)]; [k.tube((0,0,8.6),(4.0*math.cos(a),4.0*math.sin(a),0),.010,5) for a in(.5,2.6,4.7)]; lathe(k,(0,-.18,7.2),(0,-1,.35),[(.05,0),(.35,.05),(.62,.18),(.80,.36),(.78,.37),(.60,.20),(.34,.075),(0,.03)],26); k.tube((0,-.18,7.2),(0,-.72,7.39),.016,6); put(k,"Hierro",steel(.8)); k=Low(); k.box((.30,0,1.0),(.20,.14,.32),.02); put(k,"Cuadro",paint(OLIVE,.6,.1,.5,.6))
part("Antena_Luz"); k=Low(); lathe(k,(0,0,11.5),(0,0,1),[(.07,0),(.08,.07),(.04,.14),(0,.15)],12); put(k,"Piloto",paint((.9,.06,.03),.2),30,.3)
# ---- La ladera: 64 m de roca con el hueco del portal. Textura repetida, así que solo forma y uv ----
def ladera():
    nx,nz=321,121; X=np.linspace(-32,32,nx); S=np.linspace(0,1,nz); xx,ss_=np.meshgrid(X,S,indexing="ij"); n_=lambda sx,sz,sc_,o: noise(np.stack([xx.ravel()*sx,ss_.ravel()*17*sz,0*xx.ravel()+o],1),sc_,4).reshape(xx.shape)-.5
    top=11.5+5.5*n_(1,0,.055,3.)+2.2*np.exp(-(xx/9)**2); z=ss_*top; lean=.16+.34*ss_**2; y=2.2+z*lean+.014*xx**2*.30
    y+=3.2*n_(1,1,.085,1.); rr=np.random.default_rng(21); q=np.stack([xx+1.1*n_(1,1,.35,13.),z+1.1*n_(1,1,.35,17.)],2).reshape(-1,2)
    for cell,jut,tilt in((3.4,1.5,.42),(1.25,.62,.55),(.55,.17,.45)):                         # planos de roca partida, a tres tamaños: cada trozo, con su salida y su inclinación
        m0=int(66*20/cell**2); P_=rr.uniform((-33,-1),(33,19),(m0,2)); off=rr.normal(0,1,m0)*jut*.55; G_=rr.normal(0,1,(m0,2))*tilt*.5; add=np.empty(len(q)); wall=np.array([1.,.62])
        for a in range(0,len(q),3000): d=np.linalg.norm((q[a:a+3000,None]-P_[None])*wall,axis=2); k=d.argmin(1); v_=q[a:a+3000]-P_[k]; add[a:a+3000]=off[k]+(v_*G_[k]).sum(1)
        y+=add.reshape(xx.shape)
    y+=.10*n_(1,1,2.2,7.)
    hole=np.clip(1-np.maximum(np.abs(xx)/6.3,np.clip(z-5.9,0,9)/1.2+(z<5.9)*0),0,1); m_=np.clip((6.9-np.abs(xx))/1.6,0,1)*np.clip((7.4-z)/1.5,0,1); y=y*(1-m_)+m_*np.maximum(y,2.45); y-=.5*np.exp(-((np.abs(xx)-6.6)/.9)**2)*np.clip((7.-z)/2,0,1)
    z=z-.25; z[:,-4:]+=0; x=xx+1.1*n_(1,1,.22,11.)*np.clip((np.abs(xx)-6)/3,0,1)
    V_=np.stack([x,y,z],2); dx=np.linalg.norm(np.diff(V_,axis=0),axis=2); dz=np.linalg.norm(np.diff(V_,axis=1),axis=2); u=np.zeros(xx.shape); u[1:]=np.cumsum(dx.mean(1,keepdims=True)*np.ones_like(dx),0); v=np.zeros(xx.shape); v[:,1:]=np.cumsum(dz.mean(0,keepdims=True)*np.ones_like(dz),1)
    i=np.arange(nx*nz).reshape(nx,nz); a,b,c,d=i[:-1,:-1],i[1:,:-1],i[1:,1:],i[:-1,1:]; F_=np.concatenate([np.stack([a,b,c],2).reshape(-1,3),np.stack([a,c,d],2).reshape(-1,3)]); P=V_.reshape(-1,3); N=np.zeros_like(P); fn=np.cross(P[F_[:,1]]-P[F_[:,0]],P[F_[:,2]]-P[F_[:,0]]); [np.add.at(N,F_[:,q],fn) for q in range(3)]; N/=np.linalg.norm(N,axis=1)[:,None]
    if N[:,1].mean()>0: N=-N; F_=F_[:,::-1]
    sw=lambda q: q[...,[0,2,1]]; os.makedirs(HERE_+"/salida",exist_ok=True)
    with open(HERE_+"/salida/Ladera.bin","wb") as fo: nb=b"Ladera"; fo.write(struct.pack("<i",1)+struct.pack("<i",len(nb))+nb+struct.pack("<ii",len(P),len(F_))); [fo.write(np.asarray(q,t).tobytes()) for q,t in((sw(P),"<f4"),(sw(N),"<f4"),(np.stack([u,v],2).reshape(-1,2)/3.2,"<f4"),(F_[:,[0,2,1]],"<i4"))]
    return P,F_
LP,LF=ladera(); say("ladera",len(LF)); say("partes",len(JO),"piezas",len(PIECES),"caras",sum(len(o.data.polygons) for _,o,_ in PIECES))
if LOOK:
    sc.render.engine="CYCLES"; sc.cycles.samples=40; sc.cycles.use_denoising=True
    try: bpy.context.preferences.addons["cycles"].preferences.compute_device_type="OPTIX"; bpy.context.preferences.addons["cycles"].preferences.get_devices(); sc.cycles.device="GPU"
    except Exception as e: say(e)
    me=bpy.data.meshes.new("Roca"); me.from_pydata(LP.tolist(),[],LF.tolist()); me.polygons.foreach_set("use_smooth",np.ones(len(LF),bool)); roca=bpy.data.objects.new("Roca",me); bpy.context.collection.objects.link(roca); roca.location=(0,0,0); g=bpy.data.materials.new("r"); g.use_nodes=True; next(x for x in g.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(.11,.105,.095,1); me.materials.append(g)
    GLOW={"Portal_Luz":"Portal","Marco_Luz":"Marco","Blindaje_Luz":"Blindaje","Mastil_Luz":"Mastil","Antena_Luz":"Antena"}
    AT=dict(Portal=(0,0,0),Marco=(0,-9.6,0),Hoja_I=(-1.95,-9.6,.0),Hoja_D=(1.95,-9.6,.0),Blindaje=(0,-11.05,.0),Seta=(-8.2,-4.5,0),Garita=(7.4,-7.5,0),Mastil=(-6.6,-11.5,0),Senal=(5.2,-13.2,1.5),Antena=(12.5,-.5,0))
    for p,o,_ in PIECES:
        h=GLOW.get(p,p); o.location=Vector(AT[h])-Vector(JO[p])
        if p in GLOW: m=bpy.data.materials.new("luz"); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=="BSDF_PRINCIPLED"); b.inputs["Emission Color"].default_value=(1,.42,.10,1); b.inputs["Emission Strength"].default_value=14; o.data.materials[0]=m
        if p=="Hoja_I": o.rotation_euler=(0,math.radians(-112),0); 
        if p=="Hoja_D": o.rotation_euler=(0,math.radians(112),0)
    bpy.ops.mesh.primitive_plane_add(size=120,location=(0,0,0)); g=bpy.data.materials.new("s"); g.use_nodes=True; q=next(x for x in g.node_tree.nodes if x.type=="BSDF_PRINCIPLED"); q.inputs["Base Color"].default_value=(.045,.045,.042,1); q.inputs["Roughness"].default_value=.35; bpy.context.object.data.materials.append(g)
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; bg=next((x for x in w.node_tree.nodes if x.type=="BACKGROUND"),None) or w.node_tree.nodes.new("ShaderNodeBackground"); wo=next((x for x in w.node_tree.nodes if x.type=="OUTPUT_WORLD"),None) or w.node_tree.nodes.new("ShaderNodeOutputWorld"); w.node_tree.links.new(bg.outputs[0],wo.inputs[0]); bg.inputs[0].default_value=(.10,.14,.20,1); bg.inputs[1].default_value=.5
    def lamp(at,to,e,s,c): d=bpy.data.lights.new("l","AREA"); d.energy=e; d.size=s; d.color=c; o=bpy.data.objects.new("l",d); o.location=at; o.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    lamp((-14,-20,14),(0,0,3),5200,3,(.65,.80,1)); lamp((-6.6,-11.8,7.0),(0,-4,1),900,.5,(1,.85,.62)); lamp((8,-16,5),(1,-8,1),500,1.,(1,.8,.55)); [lamp((s*2.75,-1.5,3.8),(s*2.2,-2.2,0),90,.2,(1,.45,.12)) for s in(-1,1)]
    cam=bpy.data.cameras.new("c"); co_=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co_); sc.camera=co_; sc.render.resolution_x,sc.render.resolution_y=1100,620; os.makedirs(HERE_+"/../../../BuildLogs/Instalacion",exist_ok=True)
    for name,at,to,lens in(("conjunto",(-5,-27,3.2),(0.5,-2,3.2),30),("portal",(-3.2,-12.5,1.7),(.3,0,2.9),34),("trampilla",(3.8,-17.0,2.6),(-.3,-9.4,1.2),32),("garita",(3,-15,1.7),(7.4,-7.5,1.5),40)):
        cam.lens=lens; co_.location=at; co_.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/Instalacion/{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
sc.render.engine="CYCLES"; CAGE,RAY,AOD=.010,.030,.9
for _,o,_ in PIECES:
    if o.modifiers: me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=me
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
