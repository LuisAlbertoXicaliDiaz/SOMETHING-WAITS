"""De las piezas de un objeto (PIECES, TUF, RAMP, STRIP, JO) a una malla ligera por parte, con un atlas. Lo ejecuta mono.py.
Formato de salida .bin: nº de partes; por parte: nombre (int + utf8), vértices, triángulos, posiciones, normales, uv, índices. Ejes de Unity, origen en la articulación."""
import struct
if "CAGE" not in globals(): CAGE,RAY,AOD=.0008,.0025,.035                              # jaula, alcance y sombra de contacto (metros), según el tamaño del objeto
NAME=globals().get("NAME","Mono"); DEST=os.path.normpath(HERE_+f"/../../../Assets/_Project/Art/Models/{NAME}")+"/"; os.makedirs(DEST,exist_ok=True); os.makedirs(HERE_+"/salida",exist_ok=True)
dg=lambda: bpy.context.evaluated_depsgraph_get(); LO=[]
for part,o,goal in PIECES:
    me=o.data.copy(); l=bpy.data.objects.new("L_"+o.name,me); bpy.context.collection.objects.link(l); me.calc_loop_triangles(); n=len(me.loop_triangles)
    m=l.modifiers.new("d","DECIMATE"); m.ratio=min(1,goal*.68/n); m.use_collapse_triangulate=True; me=bpy.data.meshes.new_from_object(l.evaluated_get(dg())); l.modifiers.clear(); l.data=me; me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool)); me.materials.clear()
    for a in list(me.color_attributes): me.color_attributes.remove(a)
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    me.uv_layers.new(name="Atlas"); LO.append(l)
say("ligero",sum(len(l.data.polygons) for l in LO))
bpy.ops.object.select_all(action="DESELECT")
for l in LO: l.select_set(True); bpy.context.view_layer.objects.active=l
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(64),island_margin=0,area_weight=0,correct_aspect=False,scale_to_bounds=False); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode="OBJECT")
def uvs(l): a=np.empty(len(l.data.loops)*2,np.float32); l.data.uv_layers["Atlas"].data.foreach_get("uv",a); return a.reshape(-1,2)
def setuv(l,a): l.data.uv_layers["Atlas"].data.foreach_set("uv",np.asarray(a,np.float32).ravel()); l.data.update()
WEIGHT=globals().get("WEIGHT",{})
for l,(_,o,_) in zip(LO,PIECES): setuv(l,uvs(l)*WEIGHT.get(o.name.split(".")[0],1.))
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(rotate=True,scale=True,margin_method="FRACTION",margin=.0018,shape_method="CONCAVE"); bpy.ops.object.mode_set(mode="OBJECT")
for l in LO: setuv(l,uvs(l)*[.998,.998-STRIP]+[.001,STRIP+.001])
say("desplegado")
sc=bpy.context.scene; sc.cycles.samples=4; sc.cycles.use_denoising=False; bk=sc.render.bake; bk.use_clear=False; bk.margin=0
im={k:bpy.data.images.new(k,SIZE,SIZE,alpha=True,float_buffer=True) for k in("color","brillo","normal","sombra")}
for i in im.values(): i.colorspace_settings.name="Non-Color"; i.pixels.foreach_set(np.zeros(len(i.pixels),np.float32))
sock={}
for m in {o.data.materials[0] for _,o,_ in PIECES}: t=m.node_tree; sock[m]=(t,next(n for n in t.nodes if n.type=="BSDF_PRINCIPLED").outputs[0],t.nodes.new("ShaderNodeEmission"),next(n for n in t.nodes if n.type=="OUTPUT_MATERIAL").inputs[0])
def mode(k):
    for t,b,e,out in sock.values():
        if k in("color","brillo"): t.links.new(t.nodes["TONO" if k=="color" else "BRILLO"].outputs[0],e.inputs[0]); t.links.new(e.outputs[0],out)
        else: t.links.new(b,out)
tm=bpy.data.materials.new("destino"); tm.use_nodes=True; tn=tm.node_tree.nodes.new("ShaderNodeTexImage"); tm.node_tree.nodes.active=tn
for l in LO: l.data.materials.append(tm)
for k in im:
    mode(k); tn.image=im[k]
    if k=="sombra":                                                                      # la sombra de contacto, con todas las piezas a la vista
        sc.cycles.samples=48; sc.world=sc.world or bpy.data.worlds.new("w"); sc.world.light_settings.distance=AOD; bk.use_selected_to_active=False
        for o in bpy.data.objects: o.hide_render=o not in LO
        for l in LO: bpy.ops.object.select_all(action="DESELECT"); l.select_set(True); bpy.context.view_layer.objects.active=l; bpy.ops.object.bake(type="AO")
    else:
        bk.use_selected_to_active=True; bk.cage_extrusion=CAGE; bk.max_ray_distance=RAY
        for o in bpy.data.objects: o.hide_render=True
        for l,(_,o,_) in zip(LO,PIECES): bpy.ops.object.select_all(action="DESELECT"); o.hide_render=l.hide_render=False; o.select_set(True); l.select_set(True); bpy.context.view_layer.objects.active=l; bpy.ops.object.bake(type="NORMAL" if k=="normal" else "EMIT"); o.hide_render=l.hide_render=True
    say("textura",k)
def fill(a):
    ok=a[:,:,3]>.5; c=a[:,:,:3]
    for _ in range(8):
        s_=np.zeros_like(c); n=np.zeros(ok.shape,np.float32)
        for ax,dv in((0,1),(0,-1),(1,1),(1,-1)): k=np.roll(ok,dv,ax); s_+=np.roll(c,dv,ax)*k[:,:,None]; n+=k
        j=(~ok)&(n>0); c[j]=s_[j]/n[j][:,None]; ok=ok|j
    c[~ok]=c[a[:,:,3]>.5].mean(0); return c
def save(name,c,srgb):
    h,w=c.shape[:2]; i=bpy.data.images.new(name,w,h,alpha=c.shape[2]==4); i.colorspace_settings.name="Non-Color"; c=np.clip(c,0,1)
    if srgb: c=np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-6)**(1/2.4)-.055)
    if c.shape[2]==3: c=np.concatenate([c,np.ones((h,w,1),c.dtype)],2)
    i.pixels.foreach_set(c.astype(np.float32).ravel()); i.filepath_raw=DEST+name+".png"; i.file_format="PNG"; i.save()
M={}
for k,i in im.items(): a=np.empty(len(i.pixels),np.float32); i.pixels.foreach_get(a); M[k]=fill(a.reshape(SIZE,SIZE,4))
q=int(SIZE*STRIP*.9); w4=SIZE//len(RAMP)
for r,(a,b) in enumerate(RAMP): t=np.linspace(0,1,w4)[None,:,None]; M["color"][:q,r*w4:(r+1)*w4]=np.array(a)*(1-t)+np.array(b)*t; M["sombra"][:q,r*w4:(r+1)*w4]=.45+.55*t
M["brillo"][:q]=(0,.74,0); M["normal"][:q]=(.5,.5,1); ao=M["sombra"][:,:,:1]; col=M["color"]*(.35+.65*ao)
save(NAME+"_color",col,True); save(NAME+"_normal",M["normal"],False); save(NAME+"_mask",np.dstack([M["brillo"][:,:,0],ao[:,:,0],np.zeros_like(ao[:,:,0]),1-M["brillo"][:,:,1]]),False); say("guardadas")
swap=lambda a: np.asarray(a)[...,[0,2,1]]; tot=0
with open(HERE_+f"/salida/{NAME}.bin","wb") as fo:
    fo.write(struct.pack("<i",len(JO)))
    for part,j in JO.items():
        vv,nn,uu,ff,b0=[],[],[],[],0
        for l,(p_,_,_) in zip(LO,PIECES):
            if p_!=part: continue
            me=l.data; me.calc_loop_triangles(); lt=np.array([t.loops[:] for t in me.loop_triangles]); lv=np.empty(len(me.loops),np.int32); me.loops.foreach_get("vertex_index",lv); uv=uvs(l); key=np.c_[lv,np.round(uv*65536).astype(np.int64)]; _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True)
            vv.append(V(l)[lv[first]]); nn.append(Nv(l)[lv[first]]); uu.append(uv[first]); ff.append(inv.reshape(-1)[lt]+b0); b0+=len(first)
        for p_,v,n,f_,U in TUF:
            if p_==part: vv.append(v); nn.append(n); uu.append(U); ff.append(f_+b0); b0+=len(v)
        v,n,U,f_=map(np.concatenate,(vv,nn,uu,ff)); v=swap(v-np.array(j)); n=swap(n); geo=np.cross(v[f_[:,1]]-v[f_[:,0]],v[f_[:,2]]-v[f_[:,0]]); fl=np.einsum("ij,ij->i",geo,n[f_].sum(1))<0
        base=sum(len(x) for x in ff[:sum(1 for a,_,_ in PIECES if a==part)]); fl[base:]=True; f_[fl]=f_[fl][:,[0,2,1]]    # las púas ya vienen orientadas; el cambio de ejes les da la vuelta
        nb=part.encode(); fo.write(struct.pack("<i",len(nb))+nb+struct.pack("<ii",len(v),len(f_))); [fo.write(np.asarray(a,t).tobytes()) for a,t in((v,"<f4"),(n,"<f4"),(U,"<f4"),(f_,"<i4"))]; tot+=len(f_); say(part,len(v),"vértices",len(f_),"triángulos",v.min(0).round(3),v.max(0).round(3))
say("FINAL",tot,"triángulos")
