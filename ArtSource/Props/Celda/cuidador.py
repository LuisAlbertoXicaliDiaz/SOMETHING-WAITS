"""El cuidador de noche, muerto en la celda de Dogdi (Docs/design/DOGDI.md): sentado en el rincón, con la chaqueta y la gorra puestas, la cabeza caída y el diario en la mano.
Sale del cuerpo del operario de ArtSource/Characters/Personal, posado aquí; la gorra y la cabeza baja le tapan la cara: no es nadie que se reconozca.
blender -b --python cuidador.py -- [mirar] <carpeta de este archivo>    Sale en salida/Cuidador.bin y Art/Models/Cuidador/. Metros; mira hacia -y y la espalda queda en y=0 (Unity: x, z, y)."""
import sys,os,math,time; HERE_=sys.argv[-1]; sys.path[:0]=[HERE_+"/.."]
import bpy,bmesh,numpy as np
from mathutils import Vector,Matrix,Quaternion
A_=sys.argv[sys.argv.index("--")+1:-1]; LOOK="mirar" in A_; SIZE=int(os.environ.get("ATLAS","2048")); T0=time.time(); say=lambda *a: print("[CUIDADOR %5.1f]"%(time.time()-T0),*a,flush=True)
ROOT=HERE_+"/../../.."; TEX=ROOT+"/Assets/_Project/Art/Characters/Personal/T_Operario_"
bpy.ops.wm.open_mainfile(filepath=ROOT+"/ArtSource/Characters/Personal/PE_Operario.blend")
from campo import Field,noise
sc=bpy.context.scene; arm=bpy.data.objects["Armature"]; pb=arm.pose.bones; dg=lambda: bpy.context.evaluated_depsgraph_get()
for b in pb: b.matrix_basis=Matrix()
for o in list(bpy.data.objects):
    if o.type in("CAMERA","LIGHT"): bpy.data.objects.remove(o)
bpy.context.view_layer.update()
def turn(name,axis,deg):
    """Gira un hueso alrededor de un eje del mundo que pasa por su cabeza."""
    b=pb["SW_"+name]; M=arm.matrix_world@b.matrix; p=M.translation.copy(); R=Matrix.Rotation(math.radians(deg),4,Vector(axis)); b.matrix=arm.matrix_world.inverted()@Matrix.Translation(p)@R@Matrix.Translation(-p)@M; bpy.context.view_layer.update()
def head(name): return (arm.matrix_world@pb["SW_"+name].matrix).translation
def aim(name,child,to):
    """Apunta un hueso hacia donde se quiere que vaya el siguiente."""
    a=head(name); b=head(child); q=(b-a).rotation_difference(Vector(to)); turn(name,q.axis,math.degrees(q.angle))
if "huesos" in A_:
    for n in("Hips","Spine","Chest","Neck","Head","LeftUpperArm","LeftLowerArm","LeftHand","LeftFingers1","LeftUpperLeg","LeftLowerLeg","LeftFoot","LeftToes","RightUpperArm"): print("@",n,[round(x,3) for x in head(n)])
    sys.exit()
# ================= Postura =================
SINK=.105                                                                                   # altura de la cadera sentado
root=pb["SW_Hips"]; M=arm.matrix_world@root.matrix; M.translation=Vector((0,-.215,SINK)); root.matrix=arm.matrix_world.inverted()@M; bpy.context.view_layer.update()
turn("Hips",(1,0,0),-16); turn("Hips",(0,1,0),4)                                           # recostado hacia atrás y vencido a un lado
turn("Spine",(1,0,0),9); turn("Chest",(1,0,0),13); turn("Chest",(0,1,0),7); turn("Neck",(1,0,0),24); turn("Neck",(0,1,0),8); turn("Head",(1,0,0),30); turn("Head",(0,1,0),12); turn("Head",(0,0,1),-14)
aim("LeftUpperLeg","LeftLowerLeg",(.20,-1,.035)); aim("LeftLowerLeg","LeftFoot",(.10,-1,-.10)); turn("LeftFoot",(1,0,0),-8); turn("LeftFoot",(0,1,0),34)
aim("RightUpperLeg","RightLowerLeg",(-.26,-.60,.76)); aim("RightLowerLeg","RightFoot",(-.10,-.66,-.745)); turn("RightLowerLeg",(0,1,0),-10)
f_=head("RightFoot"); turn("RightFoot",(1,0,0),2)
def reach(sd,to,pole):
    """Lleva la mano a un punto con el codo hacia donde se diga."""
    to=Vector(to); a=head(sd+"UpperArm"); l1=(head(sd+"LowerArm")-a).length; l2=(head(sd+"Hand")-head(sd+"LowerArm")).length; d=to-a; D=min(d.length,(l1+l2)*.995); u=d.normalized(); q=(Vector(pole)-u*Vector(pole).dot(u)).normalized(); c=(l1*l1+D*D-l2*l2)/(2*l1*D); e=a+u*l1*c+q*l1*math.sqrt(max(0,1-c*c)); aim(sd+"UpperArm",sd+"LowerArm",e-a); aim(sd+"LowerArm",sd+"Hand",a+u*D-e)
reach("Left",(.150,-.50,.292),(.7,.5,-.3)); aim("LeftHand","LeftFingers1",(.06,-.97,-.20)); reach("Right",(-.40,-.42,.062),(-.8,.3,.1)); aim("RightHand","RightFingers1",(-.30,-.93,-.20))
for s in("Left","Right"):
    for k,(a,b) in enumerate((("1","2"),("2","3"))):
        for g in("Index","Fingers"):
            h=(head(s+g+b)-head(s+g+a)).normalized(); d=(h+Vector((0,0,-.30-.22*k))).normalized(); aim(s+g+a,s+g+b,d)
MESH={o.name:o for o in bpy.data.objects if o.type=="MESH"}
def bake_pose(o):
    me=bpy.data.meshes.new_from_object(o.evaluated_get(dg())); me.transform(o.matrix_world); n=bpy.data.objects.new("M_"+o.name,me); bpy.context.collection.objects.link(n); return n
def V(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("co",a); return a.reshape(-1,3).astype(float)
def Nv(o): a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get("normal",a); return a.reshape(-1,3).astype(float)
def setV(o,v): o.data.vertices.foreach_set("co",np.asarray(v,np.float32).ravel()); o.data.update()
def groups(o,*names):
    ix=[o.vertex_groups[n].index for n in names if n in o.vertex_groups]; w=np.zeros(len(o.data.vertices))
    for v in o.data.vertices: w[v.index]=sum(g.weight for g in v.groups if g.group in ix)
    return w
skin,cloth,shoes,eyes=(bake_pose(MESH[n]) for n in("Piel","Ropa","Zapatos","Ojos"))
low=min(V(o)[:,2].min() for o in(skin,cloth,shoes)); say("lo más bajo",round(low,3),"espalda",round(V(cloth)[:,1].max(),3))
# Nada se hunde en el suelo ni en la pared: la carne se aplasta.
def rest_on(o,up=0.,back=0.):
    v=V(o); z=v[:,2]; v[:,2]=np.where(z<.03+up,up+.03*np.exp((z-.03-up)/.03),z); y=v[:,1]; v[:,1]=np.where(y>-.03-back,-back-.03*np.exp((-.03-back-y)/.03),y); setV(o,v)
G_ARM=groups(MESH["Ropa"],"SW_LeftUpperArm","SW_LeftLowerArm","SW_RightUpperArm","SW_RightLowerArm","SW_LeftShoulder","SW_RightShoulder"); G_LEG=groups(MESH["Ropa"],*("SW_"+s+n for s in("Left","Right") for n in("UpperLeg","LowerLeg","Foot")))
rv=np.empty(len(MESH["Ropa"].data.vertices)*3,np.float32); MESH["Ropa"].data.vertices.foreach_get("co",rv); rv=rv.reshape(-1,3)
# ================= Chaqueta: la ropa de cintura para arriba, un dedo por fuera, abierta por delante =================
jk=cloth.copy(); jk.data=cloth.data.copy(); jk.name="Chaqueta"; bpy.context.collection.objects.link(jk)
keep=(G_LEG<.55)&(rv[:,2]>.86)&(G_ARM<.80); front=(np.abs(rv[:,0])<np.interp(rv[:,2],[.86,1.10,1.38],[.075,.045,.012]))&(rv[:,1]<-.02)
bm=bmesh.new(); bm.from_mesh(jk.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not keep[v.index] or front[v.index]],context="VERTS"); bm.to_mesh(jk.data); bm.free()
v,n=V(jk),Nv(jk); v+=n*(.013+.012*(noise(v*[1,1,.6],15,3)-.5)+.010*(noise(v,34,2)-.5))[:,None]; setV(jk,v)
m=jk.modifiers.new("s","SUBSURF"); m.levels=1; m=jk.modifiers.new("g","SOLIDIFY"); m.thickness=.006; m.offset=1; me=bpy.data.meshes.new_from_object(jk.evaluated_get(dg())); jk.modifiers.clear(); jk.data=me
# Mangas: el operario va en manga corta.
A_L=[head(s_+n) for s_ in("Left","Right") for n in("UpperArm","LowerArm","Hand")]; lo=np.min(np.array(A_L),0)-.16; hi=np.max(np.array(A_L),0)+.16; f=Field(lo,hi,.006)
for s_ in("Left","Right"):
    a,e,w=[np.array(head(s_+n)) for n in("UpperArm","LowerArm","Hand")]; c_=np.array(head("Chest")); a=a+(np.array([c_[0],a[1],a[2]])-a)*.12; w=e+(w-e)*.97
    f.ell(a+(a-e)*.10+[0,0,-.01],(.095,.095,.088),.03); f.cone(a,e*.55+a*.45,.090,.074,.02); f.cone(e*.55+a*.45,e,.074,.060,.02); f.cone(e,w,.060,.046,.02); f.cone(e+(w-e)*.90,w,.049,.049,.004); d=(w-e)/np.linalg.norm(w-e); f.cone(w+d*.004,w+d*.09,.036,.030,.003,True)
G3=np.stack(np.meshgrid(*[np.arange(f.n[i])*f.h+f.lo[i] for i in range(3)],indexing="ij"),-1).reshape(-1,3); f.D+=((noise(G3*[1,1,1],13,3)-.5)*.034+(noise(G3+3,30,2)-.5)*.014).reshape(f.n).astype(np.float32)
slv=f.mesh("Mangas",smooth=1)
for o in(skin,cloth,shoes,jk,slv): rest_on(o)
# ================= Gorra: se modela en su sitio de pie y va con la cabeza =================
MH=arm.matrix_world@pb["SW_Head"].matrix@(arm.matrix_world@arm.data.bones["SW_Head"].matrix_local).inverted()
hv=np.empty(len(MESH["Piel"].data.vertices)*3,np.float32); MESH["Piel"].data.vertices.foreach_get("co",hv); hv=hv.reshape(-1,3); hv=hv[hv[:,2]>1.60]; top=hv[:,2].max(); mid=(hv[:,1].min()+hv[:,1].max())/2+.006; rx=np.abs(hv[:,0]).max()-.012; ry=(hv[:,1].max()-hv[:,1].min())/2-.004; say("cabeza",round(top,3),round(mid,3),round(rx,3),round(ry,3))
f=Field((-.14,-.26,1.58),(.14,.13,1.80),.0028); f.ell((0,mid,top-.078),(rx+.012,ry+.012,.096),.01); f.ell((0,mid,top-.083),(rx+.006,ry+.006,.090),.004,True); X,Y,Z=[(np.arange(f.n[i])*f.h+f.lo[i]).reshape([-1 if j==i else 1 for j in range(3)]) for i in range(3)]
brim=top-.072+.10*(Y-mid); f.D=np.maximum(f.D,(brim-Z)).astype(np.float32)
vis=np.maximum(np.sqrt((X/.082)**2+((Y-mid+ry*.72)/.105)**2)*.09-.09,np.abs(Z-(brim-.004-.55*np.abs(X)**1.6))-.0032); vis=np.maximum(vis,Y-(mid-ry*.55)); f.D=np.minimum(f.D,vis.astype(np.float32)); f.ell((0,mid,top+.018),(.008,.008,.004),.003)
cap=f.mesh("Gorra"); cap.data.transform(MH)
# ================= Diario: cuaderno de tapas negras con la goma suelta, sobre el muslo y bajo la mano =================
hand=(head("LeftHand")+head("LeftFingers2"))/2; dv=(head("LeftFingers2")-head("LeftHand")).normalized(); side=dv.cross(Vector((0,0,1))).normalized(); upv=side.cross(dv).normalized(); DP=hand-upv*.036+dv*.035
MD=Matrix.Translation(DP)@Matrix((side.to_4d()[:3]+[0],dv.to_4d()[:3]+[0],upv.to_4d()[:3]+[0],[0,0,0,1])).transposed() if False else Matrix(((side.x,dv.x,upv.x,DP.x),(side.y,dv.y,upv.y,DP.y),(side.z,dv.z,upv.z,DP.z),(0,0,0,1)))
def bx(lo,hi,name,bev=.0015):
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); [setattr(v,"co",Vector([(lo[i]+hi[i])/2+v.co[i]*(hi[i]-lo[i]) for i in range(3)])) for v in bm.verts]; bmesh.ops.bevel(bm,geom=bm.edges[:],offset=bev,segments=1); me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); me.transform(MD); return o
covers=[bx((-.056,-.080,-.0085),(.056,.080,-.0062),"Tapa"),bx((-.056,-.080,.0062),(.056,.080,.0085),"Tapa"),bx((-.0575,-.080,-.0085),(-.0535,.080,.0085),"Tapa")]; pages=bx((-.054,-.0775,-.0062),(.0535,.0775,.0062),"Hojas",.0008); band=bx((.034,-.0808,-.0093),(.039,.0808,.0093),"Goma",.0004)
# ================= Materiales: textura del personal, muerte, polvo y sangre =================
def mat(o,base,rough=.8,tex=None,dirt=.5,blood=0.,pale=0.,scale=30.,hairline=False,metal=0.):
    m=bpy.data.materials.new("m_"+o.name); m.use_nodes=True; t=m.node_tree; N=t.nodes; L=t.links.new; b=next(x for x in N if x.type=="BSDF_PRINCIPLED"); co=N.new("ShaderNodeTexCoord").outputs["Object"]
    def mix(a,c,f,mode="MIX"):
        x=N.new("ShaderNodeMixRGB"); x.blend_type=mode
        for i,q in((0,f),(1,a),(2,c)):
            if hasattr(q,"node"): L(q,x.inputs[i])
            else: x.inputs[i].default_value=q if i==0 else (*q,1)
        return x.outputs[0]
    def grain(s,lo,hi,det=5,warp=None):
        x=N.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value=s; x.inputs["Detail"].default_value=det; L(co,x.inputs["Vector"]); r=N.new("ShaderNodeMapRange"); r.inputs[1].default_value=lo; r.inputs[2].default_value=hi; L(x.outputs[0],r.inputs[0]); return r.outputs[0]
    def ball(c,r0,r1):
        x=N.new("ShaderNodeVectorMath"); x.operation="DISTANCE"; L(co,x.inputs[0]); x.inputs[1].default_value=c; r=N.new("ShaderNodeMapRange"); r.inputs[1].default_value=r1; r.inputs[2].default_value=r0; L(x.outputs["Value"],r.inputs[0]); return r.outputs[0]
    def mul(a,c):
        x=N.new("ShaderNodeMath"); x.operation="MULTIPLY"; L(a,x.inputs[0]); (L(c,x.inputs[1]) if hasattr(c,"node") else setattr(x.inputs[1],"default_value",c)); return x.outputs[0]
    if tex: i=N.new("ShaderNodeTexImage"); i.image=bpy.data.images.load(TEX+tex+".png",check_existing=True); u=N.new("ShaderNodeUVMap"); u.uv_map="Orig"; L(u.outputs[0],i.inputs[0]); c=mix(i.outputs[0],base,1.,"MULTIPLY")
    else: c=mix(base,tuple(x*1.35 for x in base),grain(scale,.35,.7))
    if pale: h=N.new("ShaderNodeHueSaturation"); h.inputs["Saturation"].default_value=1-pale; h.inputs["Value"].default_value=.42; L(c,h.inputs["Color"]); c=mix(h.outputs[0],(.145,.125,.105),.45); c=mix(c,(.10,.065,.075),mul(grain(9,.50,.68),.6))
    if hairline: c=mix(c,(.05,.042,.036),mul(ball(tuple(MH@Vector((0,mid+.05,top-.045))),.118,.128),.85))
    c=mix(c,(.085,.070,.050),mul(grain(6,.42,.70),dirt)); z=N.new("ShaderNodeSeparateXYZ"); L(co,z.inputs[0]); r=N.new("ShaderNodeMapRange"); r.inputs[1].default_value=.16; r.inputs[2].default_value=.0; L(z.outputs[2],r.inputs[0]); c=mix(c,(.060,.046,.032),mul(r.outputs[0],.7*dirt+.2))
    rg=N.new("ShaderNodeMath"); rg.operation="ADD"; rg.inputs[0].default_value=rough; rg.inputs[1].default_value=0; ro=rg.outputs[0]
    if blood:
        ch=head("Chest"); nk=head("Neck"); w=mul(ball(tuple(nk+Vector((.03,-.13,-.12))),.09,.27),grain(11,.30,.46)); w2=mul(ball(tuple(ch+Vector((-.05,-.20,.02))),.06,.21),grain(15,.34,.48)); mx=N.new("ShaderNodeMath"); mx.operation="MAXIMUM"; L(w,mx.inputs[0]); L(w2,mx.inputs[1]); w=mul(mx.outputs[0],blood); c=mix(c,(.036,.007,.004),w); q=mix((rough,)*3,(.42,)*3,w); ro=q
    fin=N.new("ShaderNodeMixRGB"); fin.name="TONO"; fin.inputs[0].default_value=0; L(c,fin.inputs[1]); k=N.new("ShaderNodeCombineColor"); k.name="BRILLO"; k.inputs[0].default_value=metal; L(ro,k.inputs[1]); L(fin.outputs[0],b.inputs["Base Color"]); L(ro,b.inputs["Roughness"]); b.inputs["Metallic"].default_value=metal
    x=N.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value=scale*9; L(co,x.inputs["Vector"]); u=N.new("ShaderNodeBump"); u.inputs["Strength"].default_value=.35; u.inputs["Distance"].default_value=.0010; L(x.outputs[0],u.inputs["Height"]); L(u.outputs[0],b.inputs["Normal"])
    o.data.materials.clear(); o.data.materials.append(m)
for o in(skin,cloth,shoes,eyes): o.data.uv_layers[0].name="Orig"
PIECES=[]
def piece(part,o,goal): PIECES.append((part,o,goal)); [p.__setattr__("use_smooth",True) for p in o.data.polygons]
# La camiseta no asoma por los hombros de la chaqueta.
bm=bmesh.new(); bm.from_mesh(cloth.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if G_ARM[v.index]>.18],context="VERTS"); bm.to_mesh(cloth.data); bm.free()
# De la piel solo hace falta la que asoma: cabeza, cuello y manos.
gs=groups(MESH["Piel"],"SW_Neck","SW_Head",*("SW_"+s+n+k for s in("Left","Right") for n,ks in(("LowerArm",("",)),("Hand",("",)),("Index","123"),("Fingers","123"),("Thumb","123")) for k in ks))
bm=bmesh.new(); bm.from_mesh(skin.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if gs[v.index]<.10],context="VERTS"); bm.to_mesh(skin.data); bm.free()
mat(skin,(1,1,1),.62,"Piel",.35,.9,.55,60,True); mat(cloth,(.30,.34,.40),.88,"Ropa",.7,.8); mat(shoes,(.55,.5,.45),.7,"Zapatos",.8); mat(eyes,(.35,.33,.30),.4,"Ojos",0); mat(jk,(.060,.050,.030),.92,None,.55,.9,0,45); mat(slv,(.060,.050,.030),.92,None,.55,.9,0,45); mat(cap,(.032,.036,.044),.9,None,.5,0,0,60)
for o in covers: mat(o,(.018,.017,.018),.55,None,.35,.0,0,60)
mat(pages,(.36,.31,.21),.95,None,.3,0,0,90); mat(band,(.10,.012,.010),.8,None,.2)
piece("Cuidador",skin,3600); piece("Cuidador",cloth,3000); piece("Cuidador",shoes,900); piece("Cuidador",eyes,200); piece("Cuidador",jk,3000); piece("Cuidador",slv,1900); piece("Cuidador",cap,900); [piece("Diario",o,99999) for o in covers]; piece("Diario",pages,99999); piece("Diario",band,99999)
for o in list(bpy.data.objects):
    if o not in[p[1] for p in PIECES]: o.hide_render=True; o.hide_viewport=o.type!="MESH" and False
say("mano",[round(x,3) for x in DP])
if LOOK:
    sc.render.engine="CYCLES"; sc.cycles.samples=32; sc.cycles.use_denoising=True
    try: bpy.context.preferences.addons["cycles"].preferences.compute_device_type="OPTIX"; bpy.context.preferences.addons["cycles"].preferences.get_devices(); sc.cycles.device="GPU"
    except Exception as e: say(e)
    def plane(loc,rot,c):
        bpy.ops.mesh.primitive_plane_add(size=6,location=loc,rotation=rot); g=bpy.data.materials.new("s"); g.use_nodes=True; next(x for x in g.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(*c,1); bpy.context.object.data.materials.append(g)
    plane((0,0,0),(0,0,0),(.10,.095,.085)); plane((0,.002,0),(math.pi/2,0,0),(.16,.17,.16))
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; bg=next((x for x in w.node_tree.nodes if x.type=="BACKGROUND"),None) or w.node_tree.nodes.new("ShaderNodeBackground"); wo=next((x for x in w.node_tree.nodes if x.type=="OUTPUT_WORLD"),None) or w.node_tree.nodes.new("ShaderNodeOutputWorld"); w.node_tree.links.new(bg.outputs[0],wo.inputs[0]); bg.inputs[0].default_value=(.3,.35,.4,1); bg.inputs[1].default_value=.5
    def lamp(at,e,s): d=bpy.data.lights.new("l","AREA"); d.energy=e; d.size=s; o=bpy.data.objects.new("l",d); o.location=at; o.rotation_euler=(Vector((0,-.4,.4))-Vector(at)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    lamp((-1.6,-2.4,2.2),90,.7); lamp((2.2,-1.2,1.4),30,1.); sc.render.resolution_x,sc.render.resolution_y=800,800; cam=bpy.data.cameras.new("c"); co_=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co_); sc.camera=co_; cam.lens=45
    for name,at,to in(("frente",(-.7,-2.7,1.45),(0,-.45,.35)),("lado",(2.3,-1.5,1.0),(0,-.45,.33)),("arriba",(.35,-1.25,1.55),(.05,-.35,.30))):
        co_.location=at; co_.rotation_euler=(Vector(to)-Vector(at)).to_track_quat("-Z","Y").to_euler(); sc.render.filepath=ROOT+f"/BuildLogs/Celda/cuidador_{name}.png"; bpy.ops.render.render(write_still=True)
    os.makedirs(HERE_+"/salida",exist_ok=True); bpy.ops.file.pack_all(); bpy.data.libraries.write(HERE_+"/salida/Cuidador_vista.blend",{p[1] for p in PIECES}); say("láminas"); sys.exit()   # la vista de conjunto la usa celda.py
TUF=[]; RAMP=[((.05,.05,.05),(.05,.05,.05))]*4; STRIP=.004; NAME="Cuidador"; CAGE,RAY,AOD=.012,.03,.22; WEIGHT={"M_Piel":1.6,"Tapa":1.8,"Hojas":1.4,"Goma":1.4}; JO=dict(Cuidador=(0,0,0),Diario=tuple(DP))
for o in list(bpy.data.objects):
    if o.type=="MESH" and o not in[p[1] for p in PIECES]: bpy.data.objects.remove(o)
sc.render.engine="CYCLES"
exec(open(HERE_+"/../hornear.py",encoding="utf8").read())
