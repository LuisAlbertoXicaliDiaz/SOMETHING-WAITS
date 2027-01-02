"""El laboratorio del Nido y de Contención (usuario, 2027-01-01: «que se sienta como un laboratorio real», «más objetos»).
  LabMuebles  Campana, Mesada, Nevera, MesaAutopsia, Bombonas, Ducha, Vitrina, Sujecion (silla con correas), Armario (de pared)
  LabUtiles   Carro, Microscopio, Centrifuga, Bidon, Frasco (peana y tapa) con FrascoMano, FrascoOjos y FrascoCria dentro, Gradilla, Matraces, Foco, Pizarra, Guantes
blender -b --python laboratorio.py -- <LabMuebles|LabUtiles> [mirar] <carpeta de este archivo>
Metros; el frente mira a -y (Unity: -z), z arriba, y el origen está en el suelo, en el centro (los de pared, en la pared). Los cristales van en partes aparte («…_Vidrio»)."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/..",HERE_+"/../../Creatures/Rediseno"]
import bpy,bmesh,numpy as np
from mathutils import Vector,Matrix,Euler
from cuerpo import reset
from campo import Field,noise
A_=sys.argv[sys.argv.index("--")+1:-1]; NAME=A_[0]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print(f"[{NAME.upper()} %5.1f]"%(time.time()-T0),*a,flush=True)
sc=reset(); PIECES=[]; TUF=[]; STRIP=.004; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; CAGE,RAY,AOD=.004,.012,.25; WEIGHT={}; JO={}; R=np.random.default_rng(5)
src=open(HERE_+"/../Celda/celda.py",encoding="utf8").read(); kit=src[src.index("def V(o)"):src.index("IRON=")]
# El roce, solo en los cantos: en una caja grande la «puntiagudez» de Blender mancha la cara entera, así que se mira cuánto gira la normal a un centímetro.
old_='g=N.new("ShaderNodeNewGeometry"); e=N.new("ShaderNodeMapRange"); e.inputs[1].default_value=.505; e.inputs[2].default_value=.56; L(g.outputs["Pointiness"],e.inputs[0])'; assert old_ in kit
kit=kit.replace(old_,'g=N.new("ShaderNodeNewGeometry"); v_=N.new("ShaderNodeBevel"); v_.samples=6; v_.inputs[0].default_value=.009; d_=N.new("ShaderNodeVectorMath"); d_.operation="DOT_PRODUCT"; L(v_.outputs[0],d_.inputs[0]); L(g.outputs["Normal"],d_.inputs[1]); e=N.new("ShaderNodeMapRange"); e.inputs[1].default_value=.985; e.inputs[2].default_value=.88; L(d_.outputs["Value"],e.inputs[0])'); exec(kit)
src=open(HERE_+"/../Comedor/comedor.py",encoding="utf8").read(); exec(src[src.index("def sheet("):src.index("def done(")])
INOX,GREY,PALE,BLACK,YEL,RED,TEAL,CHROME,RUB,GREEN=(.46,.47,.46),(.22,.24,.24),(.52,.54,.50),(.022,.023,.025),(.62,.38,.04),(.34,.025,.018),(.055,.125,.115),(.62,.62,.61),(.020,.020,.021),(.05,.26,.12)
WORN=(.40,.39,.36); CUR=[None,0.]
def part(name,w=1.):
    """Empieza una parte: cada una se modela en su propio sitio, a tres metros de la anterior."""
    CUR[0]=name; CUR[1]=len(JO)*3.; JO[name]=(CUR[1],0,0); return name
FLAT=("Letras","Tinta","Cifra","Negra","Blanca","Simbolo")
def put(k,name,m,ang=35,w=None):
    o=k.done(name+"_"+CUR[0]); bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); [f.normal_flip() for f in bm.faces if name in FLAT and f.normal.y>0]; bm.to_mesh(o.data); bm.free(); o.data.transform(Matrix.Translation((CUR[1],0,0))); m(o); smooth(o,ang); PIECES.append((CUR[0],o,1e9))
    if w: WEIGHT[o.name]=w
    return o
def paint(c,r=.5,me=.0,ru=.15,di=.4,worn=WORN,low=.0,scale=1.): return lambda o: mat(o,c,r,me,ru,di,worn,scale,low)
inox=lambda di=.35,ru=.10: paint(INOX,.30,.85,ru,di,(.66,.66,.64)); white=lambda di=.45,ru=.22: paint(PALE,.42,.0,ru*.40,di*.85,(.30,.28,.24)); black=lambda: paint(BLACK,.48,.0,0.,.35,(.10,.10,.10)); chrome=lambda: paint(CHROME,.16,.95,.05,.22,(.7,.7,.7)); rubber=lambda: paint(RUB,.78,0,0,.3)
def bloody(o,spots,k=1.):
    """Sangre seca sobre lo que ya hay: (centro, dentro, fuera), desde el origen de la parte."""
    t=o.data.materials[0].node_tree; N=t.nodes; L=t.links.new; tono,br=N["TONO"],N["BRILLO"]; was=tono.inputs[1].links[0].from_socket; co=N.new("ShaderNodeTexCoord").outputs["Object"]; w=None
    def op(a,c,kind="MULTIPLY"):
        x=N.new("ShaderNodeMath"); x.operation=kind; x.use_clamp=True
        for i,q in enumerate((a,c)): L(q,x.inputs[i]) if hasattr(q,"node") else setattr(x.inputs[i],"default_value",q)
        return x.outputs[0]
    for i,(c,a,z) in enumerate(spots):
        x=N.new("ShaderNodeVectorMath"); x.operation="DISTANCE"; L(co,x.inputs[0]); x.inputs[1].default_value=(c[0]+CUR[1],c[1],c[2]); r=N.new("ShaderNodeMapRange"); r.inputs[1].default_value=z; r.inputs[2].default_value=a; L(x.outputs["Value"],r.inputs[0]); g=N.new("ShaderNodeTexNoise"); g.inputs["Scale"].default_value=14+5*i; g.inputs["Detail"].default_value=6; L(co,g.inputs["Vector"]); h=N.new("ShaderNodeMapRange"); h.inputs[1].default_value=.36; h.inputs[2].default_value=.50; L(g.outputs[0],h.inputs[0]); q=op(r.outputs[0],h.outputs[0]); w=q if w is None else op(w,q,"MAXIMUM")
    w=op(w,k); x=N.new("ShaderNodeMixRGB"); L(w,x.inputs[0]); L(was,x.inputs[1]); x.inputs[2].default_value=(.055,.006,.004,1); L(x.outputs[0],tono.inputs[1]); return o
def legs(k,x,y,z,r=.016):
    for a in(-1,1):
        for b in(-1,1): k.tube((a*x,b*y,0),(a*x,b*y,z),r,8); k.tube((a*x,b*y,0),(a*x,b*y,.018),r*1.7,10)
def drawer(k,c,hx,hz): k.box(c,(hx,.011,hz),.003); k.path([(c[0]-hx*.42,c[1]-.012,c[2]+hz*.35),(c[0]-hx*.42,c[1]-.036,c[2]+hz*.35),(c[0]+hx*.42,c[1]-.036,c[2]+hz*.35),(c[0]+hx*.42,c[1]-.012,c[2]+hz*.35)],.0058,6)
# ---- Letra: la misma de los rótulos del juego, como malla fina ----
FONT=None
def letters(k,s,c,h,align="CENTER",face=(0,-1,0)):
    global FONT
    FONT=FONT or bpy.data.fonts.load(os.path.abspath(HERE_+"/../../../Assets/_Project/Resources/UI/Fonts/IBMPlexMono-SemiBold.ttf")); q=bpy.data.curves.new("t","FONT"); q.body=s; q.font=FONT; q.size=h/.698; q.align_x=align; q.align_y="CENTER"; q.extrude=0; q.resolution_u=1; o=bpy.data.objects.new("t",q); bpy.context.collection.objects.link(o); me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); M=Matrix.Translation(c)@(Matrix.Rotation(math.pi/2,4,"X") if face[1] else Matrix()); me.transform(M); k.bm.from_mesh(me)
def sdf(name,build,lo,hi,h,m,goal,sm=1,w=None):
    """Formas blandas: con campos, y luego se aligeran."""
    f=Field(np.array(lo)+[CUR[1],0,0],np.array(hi)+[CUR[1],0,0],h); build(f,np.array([CUR[1],0,0])); o=f.mesh(name+"_"+CUR[0],smooth=sm); m(o); PIECES.append((CUR[0],o,goal))
    if w: WEIGHT[o.name]=w
    return o
def organ(o,a,b,vein,ro=.28):
    p=V(o); g=noise(p,30,4); c=np.array(a)*(1-g)[:,None]+np.array(b)*g[:,None]; v=np.clip(1-np.abs(noise(p+5,24,3)-.5)*22,0,1); c=c*(1-v[:,None]*.6)+np.array(vein)*v[:,None]*.6; n=len(p); me=o.data
    x=me.color_attributes.new("Tono","FLOAT_COLOR","POINT"); x.data.foreach_set("color",np.c_[np.clip(c,0,1),np.ones(n)].astype(np.float32).ravel()); m=bpy.data.materials.new("m_"+o.name); m.use_nodes=True; t=m.node_tree; q=next(x for x in t.nodes if x.type=="BSDF_PRINCIPLED"); L=t.links.new; s=t.nodes.new("ShaderNodeVertexColor"); s.layer_name="Tono"; s.name="TONO"; k=t.nodes.new("ShaderNodeCombineColor"); k.name="BRILLO"; k.inputs[1].default_value=ro; L(s.outputs[0],q.inputs["Base Color"]); q.inputs["Roughness"].default_value=ro; me.materials.clear(); me.materials.append(m)
def glass_(k,name="Vidrio"): return put(k,name,paint((.50,.58,.56),.10,0,0,.10,(0,0,0)),30,.25)
# =====================================================================================================================================
if NAME=="LabMuebles":
    # ---- Campana de gases: 1,50 x 0,80 x 2,35 ----
    part("Campana"); k=Low(); k.box((0,.02,.45),(.74,.37,.40),.006); k.box((0,.04,.025),(.70,.33,.025),.004); [k.box((s*.365,-.358,.45),(.350,.012,.365),.006) for s in(-1,1)]; put(k,"Cuerpo",white())
    k=Low(); [k.path([(s*.06,-.372,.56),(s*.06,-.400,.56),(s*.06,-.400,.70),(s*.06,-.372,.70)],.007,6) for s in(-1,1)]; put(k,"Tiradores",chrome())
    k=Low(); k.box((0,0,.885),(.76,.40,.030),.008); k.box((0,-.385,.925),(.76,.015,.012),.005); put(k,"Encimera",black())
    k=Low(); [k.box((s*.715,.02,1.50),(.045,.37,.60),.006) for s in(-1,1)]; k.box((0,.36,1.50),(.70,.03,.60),.004); k.box((0,.02,2.20),(.76,.38,.135),.008); k.box((0,-.335,2.02),(.68,.030,.062),.005); put(k,"Cajon",white(.5,.30))
    k=Low(); [k.box((0,.325-.03*i,1.20+.30*i),(.66,.008,.125),.003,Matrix.Rotation(math.radians(-9),3,"X")) for i in range(3)]; put(k,"Deflector",bloodless:=paint((.30,.31,.28),.55,.2,.35,.7,(.20,.19,.17)))
    k=Low(); [k.box((s*.70,-.345,1.50),(.012,.012,.56),.002) for s in(-1,1)]; k.box((0,-.345,1.28),(.69,.014,.018),.004); k.tube((-.30,-.372,1.28),(.30,-.372,1.28),.009,8); put(k,"Guillotina",inox())
    k=Low(); k.box((.50,-.368,2.20),(.17,.008,.090),.003); k.box((-.30,-.368,2.20),(.30,.006,.060),.002); put(k,"Panel",paint((.09,.10,.10),.5,0,.1,.3,(.3,.3,.28)))
    k=Low(); [k.tube((.42+.055*i,-.374,2.165),(.42+.055*i,-.388,2.165),.014,12) for i in range(4)]; lathe(k,(.46,-.374,2.235),(0,-1,0),[(.030,0),(.030,.010),(.026,.014),(0,.014)],20); put(k,"Mandos",paint(RED,.4,0,0,.3,(.2,.1,.1)))
    k=Low(); letters(k,"CAMPANA 2",(-.30,-.3755,2.222),.034); letters(k,"NO ABRIR CON MUESTRA VIVA",(-.30,-.3755,2.178),.018); put(k,"Letras",paint((.66,.64,.56),.6,0,0,.25),30,1.5)
    k=Low(); [(k.tube((x,.28,.915),(x,.28,1.02),.010,8),k.tube((x,.28,1.02),(x,.20,1.05),.008,8),k.tube((x-.022,.28,.985),(x+.022,.28,.985),.007,6)) for x in(-.52,-.40)]; k.box((.22,.10,.945),(.13,.13,.030),.008); k.tube((.22,.10,.975),(.22,.10,.988),.085,24); put(k,"Grifos",paint((.35,.33,.28),.4,.6,.2,.4))
    part("Campana_Vidrio"); k=Low()                                                          # la hoja, rota por abajo
    for a in range(-6,7): x=a*.110; h=.20+.16*abs(math.sin(a*2.3))+.08*R.random(); k.box((x,-.345,2.0-h),(.0535,.0025,h),0)
    glass_(k)
    # ---- Mesada con pila y estante de reactivos: 2,40 x 0,80 x 0,92 (1,62 con el estante) ----
    part("Mesada"); k=Low(); k.box((0,.02,.46),(1.18,.36,.39),.006); k.box((0,.05,.035),(1.14,.32,.035),.004); put(k,"Cuerpo",white(.55,.28))
    k=Low()
    for i in range(6):
        x=-1.0+.40*i
        if i in(1,4): [drawer(k,(x,-.348,.235+.198*j),.187,.088) for j in range(4)]
        else: k.box((x,-.348,.53),(.187,.011,.30),.004); k.path([(x+.13,-.360,.66),(x+.13,-.386,.66),(x+.13,-.386,.78),(x+.13,-.360,.78)],.006,6)
    put(k,"Frentes",white(.5,.24)); k=Low(); k.box((-.22,0,.885),(.98,.40,.032),.008); k.box((1.08,0,.885),(.12,.40,.032),.008); [k.box((.86,s*.30,.885),(.105,.10,.032),.004) for s in(-1,1)]; put(k,"Encimera",black())
    k=Low(); sheet(k,[(.86,0,.100,.195,.912),(.86,0,.096,.190,.740),(.86,0,.070,.160,.730)]); k.box((.86,0,.728),(.075,.165,.004),0); o=put(k,"Pila",inox(.6,.3)); k=Low(); k.tube((.86,.255,.915),(.86,.255,1.20),.012,10); k.path([(.86,.255+.0,1.20),(.86,.22,1.245),(.86,.15,1.255),(.86,.09,1.235),(.86,.075,1.19)],.011,10); [k.tube((.86+s*.055,.265,.915),(.86+s*.055,.265,.965),.014,10) for s in(-1,1)]; put(k,"Grifo",chrome())
    k=Low(); [k.box((x,.17,1.27),(.016,.016,.36),.003) for x in(-1.10,-.30,.50)]; [k.box((-.30,.17,z),(.82,.13,.010),.003) for z in(1.27,1.60)]; [k.box((-.30,.17+s*.125,z+.032),(.82,.004,.010),.001) for s in(-1,1) for z in(1.27,1.60)]; put(k,"Estante",inox(.4,.15))
    k=Low(); cols=[]; rr=np.random.default_rng(3)                                             # botes de reactivos, cada uno con su etiqueta
    for z in(1.28,1.61):
        x=-1.05
        while x<.46:
            q=rr.uniform(.026,.046); h=rr.uniform(.09,.20); cols.append((x+q,z,q,h)); x+=2*q+rr.uniform(.004,.06)
    for i,t in enumerate(((.20,.085,.025),(.34,.35,.30),(.05,.09,.05),(.09,.10,.11))):
        k=Low(); [lathe(k,(x,.17+.03*math.sin(x*40),z),(0,0,1),[(0,0),(q,0),(q,h*.72),(q*.42,h*.86),(q*.42,h),(0,h)],12) for j,(x,z,q,h) in enumerate(cols) if j%4==i]; put(k,f"Botes{i}",paint(t,.18,0,0,.25),40,.9)
    k=Low(); [k.tube((x,.17+.03*math.sin(x*40),z+h*.99),(x,.17+.03*math.sin(x*40),z+h*1.12),q*.48,12) for x,z,q,h in cols]; put(k,"Tapones",black())
    k=Low(); [lathe(k,(x,.17+.03*math.sin(x*40),z),(0,0,1),[(q*1.012,h*.18),(q*1.012,h*.56)],12) for j,(x,z,q,h) in enumerate(cols) if j%3]; put(k,"Etiquetas",paint((.60,.57,.46),.85,0,0,.5),40)
    # ---- Nevera de muestras, con puerta de cristal: 0,76 x 0,72 x 1,98 ----
    part("Nevera"); k=Low(); [k.box((s*.355,.0,1.03),(.025,.34,.93),.006) for s in(-1,1)]; k.box((0,.335,1.03),(.34,.02,.93),.004); k.box((0,0,.13),(.38,.345,.10),.008); k.box((0,0,1.90),(.38,.345,.085),.010); put(k,"Cuerpo",white(.45,.26)); k=Low(); [(k.box((s*.325,-.352,1.02),(.030,.016,.79),.005)) for s in(-1,1)]; [k.box((0,-.352,z),(.355,.016,.030),.005) for z in(.26,1.78)]; k.path([(-.325,-.372,.92),(-.325,-.405,.92),(-.325,-.405,1.22),(-.325,-.372,1.22)],.010,8); put(k,"Puerta",inox())
    k=Low()
    for z in(.42,.76,1.10,1.44): [k.tube((-.33,y,z),(.33,y,z),.0030,5) for y in np.linspace(-.30,.30,13)]; [k.tube((x,-.30,z),(x,.30,z),.0042,5) for x in(-.32,0,.32)]
    put(k,"Baldas",chrome()); k=Low(); k.box((.14,-.352,1.90),(.10,.004,.032),.002); put(k,"Visor",paint((.03,.16,.12),.2,0,0,.1)); k=Low(); letters(k,"-04",(.14,-.358,1.90),.034); put(k,"Cifra",paint((.25,1.,.62),.3),30,2.); k=Low(); letters(k,"MUESTRAS 07",(-.17,-.3475,1.915),.026); letters(k,"NO APAGAR",(-.17,-.3475,1.880),.020); put(k,"Letras",paint((.30,.02,.015),.6),30,1.6)
    k=Low(); rr=np.random.default_rng(9)
    for z in(.425,.765,1.105,1.445):
        x=-.28
        while x<.27:
            q=rr.uniform(.030,.055); h=rr.uniform(.07,.17); y=rr.uniform(-.20,.12)
            if rr.random()<.72: lathe(k,(x+q,y,z),(0,0,1),[(0,0),(q,0),(q,h*.8),(q*.9,h*.84),(q*.9,h),(0,h)],14)
            x+=2*q+rr.uniform(.01,.10)
    put(k,"Tarros",paint((.18,.050,.030),.20,0,0,.3),40)
    part("Nevera_Vidrio"); k=Low(); k.box((0,-.352,1.02),(.296,.004,.73),0); glass_(k)
    # ---- Mesa de autopsias: 2,15 x 0,80 x 0,88; la tabla del cuerpo, a 0,845 ----
    part("MesaAutopsia"); k=Low(); k.box((0,0,.825),(.375,1.05,.012),.004); [k.box((s*.385,0,.850),(.014,1.065,.038),.010) for s in(-1,1)]; [k.box((0,s*1.055,.850),(.385,.014,.038),.010) for s in(-1,1)]; [k.box((0,-.90+.20*i,.840),(.30,.012,.0035),.002) for i in range(10)]; o=put(k,"Tabla",inox(.5,.20)); bloody(o,[((0,.25,.84),.18,.62),((.25,.05,.84),.10,.40),((.37,.22,.80),.03,.22)])
    k=Low(); sheet(k,[(0,-.70,.25,.32,.815),(0,-.55,.10,.12,.60),(0,-.50,.045,.045,.52)]); k.box((0,.30,.44),(.13,.34,.37),.012); k.box((0,-.02,.035),(.27,.70,.035),.010); k.tube((0,-.50,.03),(0,-.50,.56),.030,12); put(k,"Pie",inox(.55,.30)); k=Low(); k.path([(-.33,-1.00,.86),(-.33,-1.02,1.18),(-.33,-.96,1.24),(-.33,-.86,1.22)],.011,10); k.path([(.34,-.98,.84),(.40,-.96,.70),(.42,-.80,.42),(.40,-.55,.30),(.41,-.25,.42),(.40,-.05,.72)],.011,10); put(k,"Grifo",rubber()); k=Low(); k.box((-.142,.34,.62),(.008,.11,.07),.003); [k.tube((-.15,.28+.05*i,.60),(-.160,.28+.05*i,.60),.012,10) for i in range(3)]; put(k,"Mandos",black())
    # ---- Bombonas: dos, con cadena y manorreductores ----
    part("Bombonas"); 
    for x,c,n in((-.135,TEAL,"A"),(.135,(.30,.05,.03),"B")): k=Low(); lathe(k,(x,-.15,0),(0,0,1),[(0,0),(.108,0),(.112,.02),(.112,1.18),(.100,1.27),(.060,1.345),(.034,1.37),(.034,1.41),(0,1.41)],22); put(k,"Botella"+n,paint(c,.45,0,.42,.5,(.35,.33,.30)))
    k=Low(); [(k.tube((x,-.15,1.40),(x,-.15,1.50),.016,10),k.tube((x-.05,-.15,1.47),(x+.05,-.15,1.47),.010,8),k.tube((x,-.15,1.50),(x,-.15,1.53),.034,8),lathe(k,(x+.045,-.18,1.49),(0,-1,0),[(0,0),(.030,0),(.030,.018),(0,.018)],16),k.path([(x-.05,-.15,1.47),(x-.10,-.13,1.60),(x-.06,-.06,1.90),(x-.04,-.02,2.35)],.008,8)) for x in(-.135,.135)]; put(k,"Valvulas",paint((.50,.36,.13),.35,.7,.1,.35)); k=Low(); k.box((0,-.012,.95),(.30,.012,.035),.003); k.box((0,-.15,.006),(.28,.14,.006),.002); [k.box((s*.265,-.04,.95),(.010,.04,.012),.002) for s in(-1,1)]; an=np.linspace(math.pi*.92,math.pi*2.08,23); [k.tube((.262*math.cos(a),-.10+.170*math.sin(a),.95-.02*math.sin((a-an[0])*2.7)),(.262*math.cos(b),-.10+.170*math.sin(b),.95-.02*math.sin((b-an[0])*2.7)),.0055 if i%2 else .0085,6) for i,(a,b) in enumerate(zip(an[:-1],an[1:]))]; put(k,"Cadena",paint((.28,.28,.27),.45,.7,.35,.4))
    # ---- Ducha de emergencia con lavaojos (de pared) ----
    part("Ducha"); k=Low(); k.tube((0,-.16,0),(0,-.16,2.22),.021,12); k.tube((0,-.16,2.22),(0,-.52,2.22),.021,12); k.tube((0,-.16,0),(0,-.16,.02),.085,20); lathe(k,(0,-.52,2.225),(0,0,-1),[(.022,0),(.030,.03),(.130,.085),(.130,.100),(.118,.100),(.03,.06)],24); k.tube((0,-.16,1.02),(0,-.34,1.02),.018,10); k.box((0,-.05,1.60),(.05,.05,.012),.003); k.tube((0,-.01,1.60),(0,-.16,1.60),.012,8); put(k,"Tubo",paint(YEL,.45,0,.35,.45,(.34,.30,.22)))
    k=Low(); lathe(k,(0,-.37,.985),(0,0,1),[(.03,0),(.10,.008),(.142,.045),(.150,.052),(.138,.050),(.095,.018),(0,.012)],26); [k.path([(s*.045,-.37,1.0),(s*.050,-.36,1.06),(s*.035,-.37,1.075)],.009,8) for s in(-1,1)]; put(k,"Pila",inox(.5,.25)); k=Low(); k.tube((.0,-.30,2.20),(.0,-.30,1.72),.0042,6); k.path([(0,-.30,1.72),(-.085,-.30,1.60),(.085,-.30,1.60),(0,-.30,1.72)],.0075,8); k.box((.17,-.34,.90),(.05,.06,.006),.002); k.tube((.02,-.30,1.0),(.17,-.34,.90),.007,6); put(k,"Tirador",chrome()); k=Low(); k.box((0,-.006,1.86),(.14,.004,.10),.002); put(k,"Cartel",paint(GREEN,.5,0,.1,.4)); k=Low(); letters(k,"DUCHA DE",(0,-.0115,1.895),.030); letters(k,"EMERGENCIA",(0,-.0115,1.845),.030); put(k,"Letras",paint((.66,.66,.60),.6),30,1.5)
    # ---- Vitrina de cría: una urna con lámpara de calor y, dentro, un trozo de nido ----
    part("Vitrina"); k=Low(); legs(k,.40,.22,.80,.018); k.box((0,0,.80),(.44,.26,.022),.006); k.box((0,0,.28),(.40,.22,.010),.003); [k.box((a*.425,b*.245,1.13),(.013,.013,.31),.003) for a in(-1,1) for b in(-1,1)]; k.box((0,0,1.455),(.445,.265,.030),.008); k.box((0,-.10,.55),(.20,.12,.10),.008); put(k,"Bastidor",inox(.5,.3)); k=Low(); [k.tube((x,0,1.425),(x,0,1.395),.045,16) for x in(-.20,.20)]; [k.box((0,-.266,1.455),(.10,.003,.018),.002)]; put(k,"Calor",paint((.30,.06,.02),.35,.2,.2,.3)); k=Low(); letters(k,"CRÍA 3 · 41°",(0,-.2705,1.455),.018); put(k,"Letras",paint((.9,.55,.2),.5),30,1.6)
    def nest(f,o_):
        rr=np.random.default_rng(6); f.ell(o_+[0,0,.83],(.37,.20,.045),.03)
        for i in range(11): a=rr.uniform(0,6.28); d=rr.random()**.5; r=rr.uniform(.035,.070); f.ell(o_+[math.cos(a)*d*.27,math.sin(a)*d*.13,.875+r*.3],(r,r,r*1.35),.018)
        for i in range(36): a=np.array((rr.uniform(-.40,.40),rr.uniform(-.22,.22),.84)); b=np.array((rr.uniform(-.40,.40),rr.choice((-.225,.225)),rr.uniform(.95,1.40))); t=np.linspace(0,1,9)[:,None]; q=a+(b-a)*t; q[:,2]-=.05*np.sin(t[:,0]*math.pi); f.path(list(o_+q),.0035+.006*np.abs(2*t[:,0]-1)**2,.012)
    o=sdf("Cria",nest,(-.43,-.25,.78),(.43,.25,1.43),.0062 if LOOK else .0042,lambda o: organ(o,(.055,.016,.010),(.30,.12,.055),(.025,.006,.006),.24),4200)
    part("Vitrina_Vidrio"); k=Low(); [k.box((0,s*.250,1.125),(.412,.0025,.30),0) for s in(-1,1)]; [k.box((s*.430,0,1.125),(.0025,.232,.30),0) for s in(-1,1)]; glass_(k)
    # ---- Silla de sujeción: reclinada, con correas, casco y pedestal ----
    part("Sujecion"); k=Low(); k.tube((0,0,0),(0,0,.035),.33,28); k.tube((0,0,.03),(0,0,.40),.060,16); k.box((0,.02,.41),(.17,.20,.035),.008); [k.tube((s*.255,-.02,.47),(s*.255,-.02,.655),.014,8) for s in(-1,1)]; k.path([(0,.34,.52),(0,.62,1.02),(0,.66,1.42)],.022,10); put(k,"Pie",inox(.5,.35))
    rot=lambda d: Matrix.Rotation(math.radians(d),3,"X"); k=Low(); k.box((0,-.02,.49),(.235,.245,.045),.025); k.box((0,.395,.86),(.225,.050,.40),.028,rot(-28)); k.box((0,-.42,.34),(.205,.045,.24),.022,rot(-34)); [k.box((s*.275,.02,.675),(.048,.215,.024),.014) for s in(-1,1)]; k.box((0,.63,1.36),(.115,.040,.095),.022,rot(-22)); o=put(k,"Tapizado",paint((.060,.085,.075),.55,0,0,.55,(.20,.19,.15))); bloody(o,[((.0,.02,.53),.06,.30),((-.28,-.05,.70),.03,.14),((0,.62,1.34),.03,.14)])
    k=Low(); [k.box((s*.275,y,.703),(.058,.020,.0035),.001) for s in(-1,1) for y in(-.09,.11)]; [lathe(k,(s*.275,-.09,.72),(0,1,0),[(.050,-.018),(.052,-.018),(.052,.018),(.050,.018)],18) for s in(-1,1)]; k.box((0,.345,.80),(.242,.020,.0035),.001,rot(62)); [k.box((0,y,z),(.222,.0035,.022),.001,rot(-34)) for y,z in((-.455,.38),(-.53,.25))]; put(k,"Correas",paint((.115,.062,.030),.72,0,0,.5,(.25,.16,.09)))
    k=Low(); [k.box((s*.322,y,.700),(.010,.016,.010),.002) for s in(-1,1) for y in(-.09,.11)]; k.path([(.145*math.cos(a),.585-.01*math.sin(a),1.30+.145*math.sin(a)) for a in np.linspace(-.25,math.pi+.25,15)],.009,8); [k.tube((.145*math.cos(a),.585,1.30+.145*math.sin(a)),(.10*math.cos(a),.565,1.30+.10*math.sin(a)),.0055,6) for a in(.35,1.1,1.57,2.05,2.8)]; put(k,"Casco",chrome()); k=Low(); [k.path([(.10*math.cos(a),.60,1.42),(.16*math.cos(a),.72,1.50),(.10*math.cos(a)+.03,.80,1.10),(.05*math.cos(a),.74,.45),(.04,.50,.03)],.0042,6) for a in(.5,1.1,1.6,2.1,2.7)]; put(k,"Cables",rubber())
    # ---- Armario de pared con puertas de cristal: 1,20 x 0,34 x 0,72; origen en la pared, abajo ----
    part("Armario"); k=Low(); [k.box((x,-.165,.36),(.011,.165,.36),.003) for x in(-.59,0,.59)]; [k.box((0,-.165,z),(.60,.165,.011),.003) for z in(.011,.36,.709)]; k.box((0,-.006,.36),(.60,.006,.36),.002); [(k.box((x+s*.278,-.338,.36),(.018,.009,.35),.003),k.box((x,-.338,.36+s*.332),(.262,.009,.018),.003)) for x in(-.297,.297) for s in(-1,1)]; put(k,"Cuerpo",white(.5,.3)); rr=np.random.default_rng(12); items=[]
    for z in(.025,.373):
        x=-.55
        while x<.53: q=rr.uniform(.022,.045); h=rr.uniform(.08,.24); items.append((x+q,z,q,h)); x+=2*q+rr.uniform(.004,.07)
    for i,t in enumerate(((.34,.34,.30),(.16,.060,.020),(.045,.085,.075))): k=Low(); [lathe(k,(x,-.15+.05*math.sin(x*31),z),(0,0,1),[(0,0),(q,0),(q,h*.75),(q*.5,h*.88),(q*.5,h),(0,h)],12) for j,(x,z,q,h) in enumerate(items) if j%3==i and abs(x)>.06]; put(k,f"Frascos{i}",paint(t,.2,0,0,.3),40,.9)
    part("Armario_Vidrio"); k=Low(); k.box((.297,-.338,.36),(.260,.0022,.314),0); [k.box((-.297+.13*a,-.338,.05+h),(.064,.0022,h),0) for a,h in((-1.5,.20),(-.5,.06),(.5,.11),(1.5,.27))]; glass_(k)
else:
    # ---- Carro de instrumental: 0,62 x 0,44 x 0,90 ----
    part("Carro"); k=Low(); legs(k,.29,.20,.86,.011); [(k.box((0,0,z),(.305,.215,.007),.003),[k.box((0,s*.212,z+.022),(.305,.005,.022),.002) for s in(-1,1)],[k.box((s*.302,0,z+.022),(.005,.215,.022),.002) for s in(-1,1)]) for z in(.28,.845)]; o=put(k,"Bastidor",inox(.45,.2)); bloody(o,[((.06,0,.85),.06,.24)]); k=Low(); [(k.tube((a*.29,b*.20-.012,.030),(a*.29,b*.20+.012,.030),.030,14)) for a in(-1,1) for b in(-1,1)]; put(k,"Ruedas",rubber())
    k=Low()
    for i,(x,L,r_) in enumerate(((-.24,.14,4),(-.20,.15,-6),(-.16,.17,3),(-.115,.13,-3),(-.07,.19,8))): q=rot_=Matrix.Rotation(math.radians(r_),3,"Z"); k.box((x,-.02,.857),(.0042,L/2,.0022),.001,q); k.box(Vector((x,-.02,.857))+q@Vector((0,-L/2-.015,0)),(.0060,.020,.0009),.0003,q)
    [k.path([(x,.05,.858),(x+.012,-.02,.858),(x+.004,-.11,.858)],.0028,6) for x in(.0,.016)]; [lathe(k,(.008+s*.014,.065,.858),(0,0,1),[(.013,-.0025),(.017,-.0025),(.017,.0025),(.013,.0025)],14) for s in(-1,1)]; k.box((.20,-.03,.868),(.075,.125,.004),.003); [k.box((.20+s*.073,-.03,.880),(.003,.125,.014),.001) for s in(-1,1)]; [k.box((.20,-.03+s*.123,.880),(.075,.003,.014),.001) for s in(-1,1)]; k.box((.06,.14,.870),(.11,.016,.014),.004); k.box((-.09,.14,.862),(.06,.030,.0012),.0004); put(k,"Instrumental",chrome(),35,1.6)
    def gauze(f,o_):
        rr=np.random.default_rng(8)
        for c,n,s in(((.20,-.02,.885),9,.045),((-.12,.02,.318),14,.075)):
            for i in range(n): f.ell(o_+np.array(c)+rr.normal(0,1,3)*[s*.6,s*.8,s*.18],(rr.uniform(.018,.034),rr.uniform(.018,.034),.012),.012)
    sdf("Gasas",gauze,(-.30,-.20,.28),(.30,.20,.94),.0042 if LOOK else .0032,lambda o: organ(o,(.42,.38,.30),(.16,.018,.012),(.05,.006,.004),.85),1500)
    k=Low(); k.box((.13,.0,.34),(.10,.15,.055),.008); k.box((-.20,.10,.315),(.06,.07,.030),.005); put(k,"Cajas",paint((.16,.20,.19),.6,0,.1,.4))
    # ---- Microscopio ----
    part("Microscopio"); k=Low(); k.box((0,.01,.022),(.085,.115,.022),.010); k.box((0,.085,.17),(.028,.030,.135),.010); k.box((0,.035,.300),(.030,.075,.024),.010); put(k,"Pie",paint((.50,.49,.43),.38,0,.1,.3,(.3,.28,.24))); k=Low(); k.box((0,-.030,.135),(.075,.070,.007),.003); lathe(k,(0,-.030,.262),(0,0,-1),[(0,0),(.030,0),(.034,.012),(.028,.022),(0,.022)],18); [k.tube((.014*math.cos(a),-.030+.014*math.sin(a),.242),(.026*math.cos(a),-.030+.026*math.sin(a),.190-.01*i),.0075,10) for i,a in enumerate((-1.57,.5,2.6))]; [k.tube((s*.030,.062,.10),(s*.060,.062,.10),.022,16) for s in(-1,1)]; put(k,"Platina",black()); k=Low(); [k.tube((s*.030,-.005,.318),(s*.032,-.085,.395),.0145,14) for s in(-1,1)]; k.box((0,.01,.322),(.045,.030,.016),.006); put(k,"Oculares",paint((.06,.06,.065),.3,.2)); k=Low(); k.box((0,-.030,.1435),(.013,.038,.0010),.0002); put(k,"Porta",paint((.20,.03,.025),.15))
    # ---- Centrífuga ----
    part("Centrifuga"); k=Low(); k.box((0,.02,.125),(.205,.245,.115),.018); put(k,"Cuerpo",white(.4,.15)); k=Low(); lathe(k,(0,.05,.240),(0,0,1),[(0,.032),(.06,.032),(.150,.020),(.172,.004),(.172,0),(0,0)],28); k.box((0,-.130,.252),(.045,.012,.010),.004); put(k,"Tapa",paint((.15,.17,.17),.35,0,0,.35,(.4,.4,.38))); k=Low(); k.box((0,-.228,.110),(.170,.006,.055),.003,Matrix.Rotation(math.radians(14),3,"X")); put(k,"Panel",black()); k=Low(); letters(k,"3200",(-.07,-.2405,.125),.030); put(k,"Cifra",paint((1.,.22,.08),.3),30,2.); k=Low(); [k.tube((.05+.045*i,-.232,.105),(.05+.045*i,-.250,.100),.013,12) for i in range(3)]; put(k,"Mandos",paint(RED,.4))
    # ---- Bidón de residuos biológicos ----
    part("Bidon"); k=Low(); sheet(k,[(0,0,.185,.165,.02),(0,0,.205,.185,.10),(0,0,.225,.200,.62),(0,0,.235,.210,.64),(0,0,.235,.210,.66)],True); put(k,"Cubo",paint(YEL,.5,0,.05,.5,(.30,.22,.06),.20)); k=Low(); k.box((.02,.09,.74),(.240,.012,.215),.006,Matrix.Rotation(math.radians(-16),3,"X")); k.box((0,-.20,.045),(.06,.05,.008),.003); put(k,"Tapa",paint(YEL,.45,0,.05,.45,(.3,.22,.06)))
    def bag(f,o_):
        rr=np.random.default_rng(2)
        for i in range(26): a=rr.uniform(0,6.28); d=rr.random()**.5; f.ell(o_+[math.cos(a)*d*.17,math.sin(a)*d*.14-.01,.66+rr.uniform(-.02,.07)*(1-d*.6)],(rr.uniform(.035,.07),rr.uniform(.035,.07),rr.uniform(.025,.045)),.020)
        for a in np.linspace(0,6.28,90): f.ell(o_+[math.cos(a)*.226*(1+.02*math.sin(a*13)),math.sin(a)*.201*(1+.02*math.sin(a*11)),.656+.010*math.sin(a*9)],(.022,.020,.020),.016)
    sdf("Bolsa",bag,(-.28,-.26,.60),(.28,.26,.84),.0050 if LOOK else .0036,lambda o: organ(o,(.085,.010,.008),(.17,.020,.014),(.03,.005,.004),.30),1700); k=Low(); k.box((0,-.1965,.36),(.085,.0025,.085),.001,Matrix.Rotation(math.radians(2.2),3,"X")); put(k,"Placa",paint((.58,.55,.44),.7,0,0,.4)); k=Low(); [lathe(k,(.030*math.cos(a),-.2000,.372+.030*math.sin(a)),(0,-1,0),[(.018,0),(.026,0),(.026,.0012),(.018,.0012)],20) for a in(1.57,3.67,5.76)]; letters(k,"RIESGO BIOLÓGICO",(0,-.2005,.300),.0125); put(k,"Simbolo",black(),30,1.6)
    # ---- Frascos de muestra: la peana y la tapa, el cristal, el líquido y lo que flota ----
    part("Frasco"); k=Low(); lathe(k,(0,0,0),(0,0,1),[(0,0),(.085,0),(.085,.012),(.074,.016),(0,.016)],26); lathe(k,(0,0,.262),(0,0,1),[(0,0),(.077,0),(.077,.022),(.060,.030),(0,.030)],26); put(k,"Peana",paint((.10,.10,.095),.45,.3,.25,.35,(.3,.29,.26))); k=Low(); k.box((0,-.0755,.050),(.030,.0012,.016),.0004); put(k,"Etiqueta",paint((.60,.56,.44),.8,0,0,.45))
    part("Frasco_Vidrio"); k=Low(); lathe(k,(0,0,0),(0,0,1),[(.072,.015),(.074,.03),(.074,.235),(.066,.255),(.066,.264)],26); glass_(k)
    flesh=lambda a,b,v_: (lambda o: organ(o,a,b,v_,.22)); HQ=.0026 if LOOK else .0017
    part("FrascoMano"); HAND=[((-.024,0,.118),(-.040,-.006,.158),(-.046,-.016,.190)),((-.008,0,.126),(-.013,-.004,.176),(-.014,-.018,.208)),((.008,0,.126),(.011,-.002,.178),(.012,-.020,.206)),((.023,.002,.118),(.033,-.002,.158),(.037,-.016,.184))]
    def hand(f,o_):
        f.ell(o_+[0,.002,.095],(.031,.014,.036),.012); f.cone(o_+[.0,.004,.030],o_+[0,.003,.075],.0200,.0215,.014)
        for a,b,c in HAND: f.path([o_+a,o_+b,o_+c],[.0088,.0078,.0062],.006)
        f.path([o_+[-.026,.0,.078],o_+[-.050,-.010,.104],o_+[-.056,-.024,.128]],[.0100,.0088,.0070],.008)
        for a in np.linspace(0,6.28,10)[:-1]: f.ell(o_+[.016*math.cos(a),.004+.016*math.sin(a),.026+.005*math.sin(a*3)],(.006,.006,.009),.005)
    sdf("Mano",hand,(-.07,-.045,.014),(.07,.035,.22),HQ,flesh((.30,.27,.19),(.44,.38,.27),(.16,.14,.17)),1900)
    part("FrascoOjos")
    def eyes(f,o_):
        rr=np.random.default_rng(4); P_=[]
        while len(P_)<11:
            p=np.array((rr.uniform(-.046,.046),rr.uniform(-.046,.046),rr.uniform(.036,.20)))
            if np.hypot(p[0],p[1])<.052 and all(np.linalg.norm(p-q)>.026 for q in P_): P_.append(p)
        for p in P_: f.ell(o_+p,(.0135,)*3,.003); q=p+rr.normal(0,1,3)*[.5,.5,1]*.016; f.path([o_+p,o_+(p+q)/2+[.006,0,-.008],o_+q+[0,0,-.014]],[.0042,.0030,.0018],.006)
        f.ell(o_+[0,0,.022],(.050,.050,.012),.01)
    sdf("Ojos",eyes,(-.072,-.072,.014),(.072,.072,.23),HQ,flesh((.46,.40,.30),(.52,.42,.32),(.34,.03,.02)),2200)
    part("FrascoCria")
    def brood(f,o_):                                                                          # lo que había en un capullo: a medio hacer, encogido, con demasiadas patas
        rr=np.random.default_rng(3); sp=[(0,.018,.060),(.004,.030,.090),(.002,.026,.122),(-.004,.004,.148),(-.006,-.016,.150)]; f.path([o_+np.array(p) for p in sp],[.018,.024,.023,.017,.016],.012); f.ell(o_+[-.006,-.030,.140],(.020,.024,.019),.010); f.ell(o_+[-.006,-.050,.132],(.009,.012,.007),.006)
        for s in(-1,1):
            for i,(z,l) in enumerate(((.128,1.),(.108,1.15),(.088,1.1),(.070,.9))): a=np.array((s*.016,.014,z)); b=a+[s*.030*l,-.016,.016]; c=b+[-s*.006,-.030*l,-.030*l]; d=c+[-s*.010,-.004,-.018]; f.path([o_+a,o_+b,o_+c,o_+d],[.0058,.0044,.0032,.0012],.005)
        f.path([o_+[0,.016,.055],o_+[.014,.000,.036],o_+[-.006,-.024,.030],o_+[-.026,-.010,.044]],[.012,.009,.006,.0025],.008)
    sdf("Cria",brood,(-.072,-.072,.014),(.072,.072,.20),HQ,flesh((.25,.19,.13),(.40,.28,.18),(.15,.05,.06)),2400)
    # ---- Gradilla con tubos; matraces ----
    part("Gradilla"); k=Low(); [k.box((0,0,z),(.130,.035,.0035),.001) for z in(.006,.050,.085)]; [k.box((s*.128,0,.045),(.0035,.035,.045),.001) for s in(-1,1)]; put(k,"Bastidor",inox(.3,.1)); 
    for i,t in enumerate(((.30,.02,.015),(.44,.30,.05),(.10,.24,.12),(.50,.50,.46))): k=Low(); [lathe(k,(-.108+.027*a,-.018+.036*b,.010),(0,0,1),[(0,0),(.006,.002),(.0085,.010),(.0085,.120),(0,.120)],9) for a in range(9) for b in(0,1) if (a*5+b*3)%4==i and (a,b)!=(4,0)]; put(k,f"Tubos{i}",paint(t,.15),40)
    part("Matraces"); k=Low(); lathe(k,(-.11,0,0),(0,0,1),[(0,0),(.055,.002),(.058,.012),(.020,.105),(.020,.150),(.025,.154),(.021,.154),(.016,.105)],22); lathe(k,(.04,.03,0),(0,0,1),[(0,0),(.040,0),(.042,.006),(.042,.115),(.046,.120),(.038,.118),(.038,.008)],22); lathe(k,(.145,-.03,0),(0,0,1),[(0,0),(.030,.004),(.045,.040),(.030,.075),(.013,.090),(.013,.150),(.009,.150)],20); put(k,"Cristal",paint((.42,.48,.44),.10,0,0,.25),40); k=Low(); lathe(k,(-.11,0,.003),(0,0,1),[(0,0),(.052,0),(.054,.010),(.040,.045),(0,.045)],20); lathe(k,(.04,.03,.003),(0,0,1),[(0,0),(.037,0),(.037,.060),(0,.060)],20); put(k,"Dentro",paint((.20,.30,.04),.12),40)
    # ---- Foco de trabajo caído; pizarra blanca; caja de guantes ----
    part("Foco"); k=Low(); [k.tube((0,0,.62),(.34*math.cos(a),.34*math.sin(a),0),.011,8) for a in(1.57,3.67,5.76)]; k.tube((0,0,.60),(0,0,1.42),.013,10); k.tube((0,0,1.40),(0,0,1.48),.018,10); put(k,"Tripode",paint(YEL,.5,0,.25,.5,(.3,.25,.12))); k=Low(); k.box((0,-.03,1.58),(.155,.050,.100),.012,Matrix.Rotation(math.radians(12),3,"X")); [k.box((0,.024+.006*i,1.50+.036*i),(.14,.012,.006),.002) for i in range(5)]; k.path([(-.17,-.02,1.50),(-.185,-.02,1.60),(-.17,-.02,1.70),(.17,-.02,1.70),(.185,-.02,1.60),(.17,-.02,1.50)],.007,8); put(k,"Caja",black())
    part("Foco_Luz"); k=Low(); k.box((0,-.086,1.570),(.132,.003,.078),.002,Matrix.Rotation(math.radians(12),3,"X")); put(k,"Lente",paint((.8,.75,.6),.2),30,.3)
    part("Pizarra"); k=Low(); [k.box((0,-.014,.0+s*.505),(.82,.014,.016),.004) for s in(-1,1)]; [k.box((s*.812,-.014,0),(.014,.014,.505),.004) for s in(-1,1)]; k.box((0,-.040,-.515),(.50,.030,.006),.002); put(k,"Marco",inox(.4,.15)); k=Low(); k.box((0,-.008,0),(.80,.005,.492),.001); o=put(k,"Tablero",paint((.58,.59,.55),.28,0,0,.55)); bloody(o,[((.55,-.01,-.20),.05,.34),((.40,-.01,-.42),.02,.18)],.95)
    k=Low(); ink=[("MUESTRA 07 · DÍA 9",-.74,.395,.046),("no es tejido",-.74,.290,.034),("41° ............ crece",-.70,.215,.030),("oscuridad ...... crece",-.70,.160,.030),("si la miras .... PARA",-.70,.105,.030),("si le hablas ... escucha",-.70,.050,.030),("NO HABLARLE",-.74,-.060,.052),("faltan 2 capullos",-.74,-.170,.036),("faltan 2 de nosotros",-.74,-.235,.036)]; [letters(k,s,(x,-.0140,z),h,"LEFT") for s,x,z,h in ink]; k.box((-.44,-.0135,-.100),(.30,.0006,.0035),0); put(k,"Tinta",paint((.020,.022,.060),.5),30,1.3); k=Low(); rr=np.random.default_rng(1); [k.path([(.50+.16*math.cos(a),-.0140,.18+.22*math.sin(a)) for a in np.linspace(a0,a0+5.9,26)],.0028,4) for a0 in(.2,)]; [k.path([(.50+.09*math.cos(a)+.01*i,-.0140,.16+.12*math.sin(a*1.02)) for a in np.linspace(0,6.2,18)],.0022,4) for i in range(3)]; [k.path([(.50,-.0140,.40),(.50+.05*i,-.0140,.47)],.0024,4) for i in(-2,-1,0,1,2)]; k.path([(.30,-.0140,.16),(.16,-.0140,.10)],.0022,4); letters(k,"¿LATE?",(.13,-.0140,.075),.030); put(k,"Dibujo",paint((.32,.02,.015),.5),30,1.3)
    part("Guantes"); k=Low(); k.box((0,0,.055),(.12,.065,.055),.004); put(k,"Caja",paint((.07,.16,.21),.6,0,0,.35,(.3,.3,.28))); k=Low(); k.box((0,0,.1105),(.055,.022,.0015),.0006); k.box((.01,.0,.125),(.035,.012,.018),.008,Matrix.Rotation(.4,3,"Y")); put(k,"Guante",paint((.34,.42,.52),.7))
say("partes",len(JO),"piezas",len(PIECES),"caras",sum(len(o.data.polygons) for _,o,_ in PIECES))
if LOOK:
    sc.render.engine="CYCLES"; sc.cycles.samples=40; sc.cycles.use_denoising=True
    try: bpy.context.preferences.addons["cycles"].preferences.compute_device_type="OPTIX"; bpy.context.preferences.addons["cycles"].preferences.get_devices(); sc.cycles.device="GPU"
    except Exception as e: say(e)
    for p,o,_ in PIECES:
        if p.endswith("_Vidrio"): b=next(x for x in o.data.materials[0].node_tree.nodes if x.type=="BSDF_PRINCIPLED"); b.inputs["Alpha"].default_value=.16
    bpy.ops.mesh.primitive_plane_add(size=200,location=(30,0,0)); g=bpy.data.materials.new("s"); g.use_nodes=True; next(x for x in g.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(.10,.095,.085,1); bpy.context.object.data.materials.append(g); floor=bpy.context.object
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; bg=next((x for x in w.node_tree.nodes if x.type=="BACKGROUND"),None) or w.node_tree.nodes.new("ShaderNodeBackground"); wo=next((x for x in w.node_tree.nodes if x.type=="OUTPUT_WORLD"),None) or w.node_tree.nodes.new("ShaderNodeOutputWorld"); w.node_tree.links.new(bg.outputs[0],wo.inputs[0]); bg.inputs[0].default_value=(.35,.39,.43,1); bg.inputs[1].default_value=.55
    for p,o,_ in PIECES:                                                                      # cada cristal y cada contenido, con su mueble
        home=p.replace("_Vidrio","").replace("_Luz",""); home="Frasco" if p in("FrascoMano",) else home
        if home!=p and home in JO: o.location.x=JO[home][0]-JO[p][0]
    cam=bpy.data.cameras.new("c"); co_=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co_); sc.camera=co_; cam.lens=45; sc.render.resolution_x=sc.render.resolution_y=560; os.makedirs(HERE_+"/../../../BuildLogs/Laboratorio",exist_ok=True)
    for name,(x,_,_) in JO.items():
        if os.environ.get("SOLO") and name not in os.environ["SOLO"].split(","): continue
        if name.endswith(("_Vidrio","_Luz")) or name=="FrascoMano": continue
        P=np.concatenate([V(o)+[o.location.x,0,0] for p,o,_ in PIECES if p==name or p in(name+"_Vidrio",name+"_Luz") or (name=="Frasco" and p=="FrascoMano")]); lo,hi=P.min(0),P.max(0); c=(lo+hi)/2; r=np.linalg.norm(hi-lo)/2; floor.location.z=min(0,lo[2])
        for l in [o for o in bpy.data.objects if o.type=="LIGHT"]: bpy.data.objects.remove(l)
        for at,e,s in(((-1.3,-1.9,1.6),38,.7),((1.9,-.9,1.),13,1.)): d=bpy.data.lights.new("l","AREA"); d.energy=e*r*r*3.2; d.size=s*r; o=bpy.data.objects.new("l",d); o.location=Vector(c)+Vector(at)*r*1.5; o.rotation_euler=(-Vector(at)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
        co_.location=Vector(c)+Vector((-.62,-1.,.52)).normalized()*r*3.0; co_.rotation_euler=(Vector(c)-co_.location).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=HERE_+f"/../../../BuildLogs/Laboratorio/{name}.png"; bpy.ops.render.render(write_still=True)
    say("láminas"); sys.exit()
sc.render.engine="CYCLES"
for _,o,_ in PIECES:
    if o.modifiers: me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=me
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
