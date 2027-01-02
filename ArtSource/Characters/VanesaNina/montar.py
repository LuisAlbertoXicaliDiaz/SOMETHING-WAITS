# Materiales, fotos y (sin «mirar») horneado, pesos, esqueleto y exportación. Lo ejecuta nina.py.
def image_mat(name,base,normal=None,alpha=False,rough=.55):
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; b=next(x for x in t.nodes if x.type=="BSDF_PRINCIPLED"); i=t.nodes.new("ShaderNodeTexImage"); i.image=bpy.data.images.load(os.path.abspath(base)); i.image.colorspace_settings.name="sRGB"; t.links.new(i.outputs[0],b.inputs["Base Color"]); b.inputs["Roughness"].default_value=rough
    if alpha: t.links.new(i.outputs[1],b.inputs["Alpha"])
    if normal: k=t.nodes.new("ShaderNodeTexImage"); k.image=bpy.data.images.load(os.path.abspath(normal),check_existing=True); k.image.colorspace_settings.name="Non-Color"; q=t.nodes.new("ShaderNodeNormalMap"); t.links.new(k.outputs[0],q.inputs["Color"]); t.links.new(q.outputs[0],b.inputs["Normal"])
    return m
exec(open(HERE_+"/piel_nina.py",encoding="utf8").read())
MATS={"Cabeza":image_mat(NAME+"_Cabeza",FACE_TEX,ADULT+"T_Vigia_Cabeza_Normal.png"),"CabezaCerca":image_mat(NAME+"_CabezaCerca",FACE_TEX,None,False,.25),"Pelo":image_mat(NAME+"_Pelo",HAIR_TEX,None,True,.5),"Manos":image_mat(NAME+"_Manos",ADULT+"T_Vigia_Manos_BaseColor.png",ADULT+"T_Vigia_Manos_Normal.png")}
def dress(o,names):
    use=sorted(set(names)); o.data.materials.clear(); [o.data.materials.append(MATS[k]) for k in use]; o.data.polygons.foreach_set("material_index",np.array([use.index(k) for k in names],np.int32)); o.data.update()
dress(HEAD,HM); dress(SCARF,SM); dress(HANDS,DM); dress(HAIR,["Pelo"]*len(HAIR.data.polygons))
def lights(k=1.):
    w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.50,.55,.62,1); w.node_tree.nodes["Background"].inputs[1].default_value=.55
    for p,e,s in(((-1.3,-2.0,2.1),75,1.0),((1.7,-1.2,1.1),22,1.2),((.6,1.9,1.9),70,.9)): d=bpy.data.lights.new("l","AREA"); d.energy=e*k; d.size=s; o=bpy.data.objects.new("luz_",d); o.location=p; o.rotation_euler=(Vector((0,0,.8))-Vector(p)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(o)
    bpy.ops.mesh.primitive_plane_add(size=14); g_=bpy.data.materials.new("suelo"); g_.use_nodes=True; next(x for x in g_.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(.13,.13,.13,1); bpy.context.object.data.materials.append(g_); bpy.context.object.name="Suelo"
    c=bpy.data.cameras.new("c"); cam=bpy.data.objects.new("c",c); bpy.context.collection.objects.link(cam); sc.camera=cam; sc.render.engine="CYCLES"; sc.cycles.samples=22; sc.cycles.use_denoising=True
VIEWS={"frente":((0,-3.6,.80),(0,0,.645),80,(520,900)),"tres":((-2.1,-2.9,.95),(0,0,.645),80,(520,900)),"lado":((-3.6,0,.80),(0,0,.645),80,(520,900)),"atras":((1.0,3.5,1.0),(0,0,.645),80,(520,900)),"cara":((-.16,-.92,1.165),(0,-.01,1.135),80,(900,900)),"perfil":((-.92,-.10,1.165),(0,.0,1.135),80,(900,900)),"mano":((.75,-.95,.80),(.315,0,.66),100,(900,900)),"torso":((-.35,-1.45,.92),(0,-.02,.80),80,(900,900)),"espalda":((.55,1.35,1.10),(0,.02,.95),80,(900,900)),"pies":((-.7,-1.2,.45),(0,0,.17),80,(900,900)),"cara3":((.50,-.78,1.20),(0,-.01,1.13),80,(900,900))}
def photos(tag,names=None):
    os.makedirs(ROOT+"/BuildLogs/VanesaNina",exist_ok=True)
    for k in [k for k in names or VIEWS if k in VIEWS]:
        a,to,l,size=VIEWS[k]; cam=sc.camera; cam.location=a; cam.data.lens=l; cam.rotation_euler=(Vector(to)-Vector(a)).to_track_quat("-Z","Y").to_euler(); sc.render.resolution_x,sc.render.resolution_y=size; sc.render.filepath=ROOT+f"/BuildLogs/VanesaNina/{tag}{k}.png"; bpy.ops.render.render(write_still=True)
if LOOK and not BAKED:
    lights(); photos("m_",ONLY or None); say("láminas"); sys.exit()
# ================= Horneado de la ropa =================
import re
_h=open(PROPS+"/hornear.py",encoding="utf8").read(); _h=_h[:_h.index("swap=lambda")]; _h,k_=re.subn(r'DEST=os\.path[^;]+;','DEST=UNITY;',_h); assert k_==1
for a,b in(("color","BaseColor"),("normal","Normal"),("mask","Mask")): q=f'save(NAME+"_{a}"'; assert _h.count(q)==1; _h=_h.replace(q,f'save("T_{NAME}_Ropa_{b}"')
exec(_h); MATS["Ropa"]=image_mat(NAME+"_Ropa",UNITY+f"T_{NAME}_Ropa_BaseColor.png",UNITY+f"T_{NAME}_Ropa_Normal.png",False,.8)
# ================= Pesos =================
orig=lambda P: (np.asarray(P,float)/TALL+[0,0,LOW]-[0,0,.018]-NECK0)/BODY+NECK0; unit=lambda v: v/np.linalg.norm(v)
def seg(p,a,b): t=np.clip(((p-a)@(b-a))/((b-a)@(b-a)),0,1); return np.linalg.norm(p-a-t[:,None]*(b-a),axis=1),t
def w_coat(p):
    left=p[:,0]>=0; q=np.c_[np.abs(p[:,0]),p[:,1:]]; U,L,W_=J0["UpperArm"],J0["LowerArm"],J0["Hand"]; d1,t1=seg(q,U,L); d2,_=seg(q,L,W_+armdir*.05); da=np.where(d1<d2,d1-(.056-.012*t1),d2-.044); dt=torso(*q.astype(np.float32).T); arm=ss(-.014,.014,dt-da)
    up=ss(-.020,.045,(q-U)@unit(L-U)); el=ss(-.034,.034,(q-L)@unit(unit(L-U)+unit(W_-L))); z=q[:,2]; ch=ss(.785,.875,z); sp=np.clip(ss(.665,.735,z)-ch,0,1); hi=np.clip(1-ch-sp,0,1); leg=.94*ss(.655,.515,z)*hi; lf=ss(-.05,.05,p[:,0]); b=1-arm
    D={"SW_Chest":b*ch,"SW_Spine":b*sp,"SW_Hips":b*(hi-leg),"SW_LeftUpperLeg":b*leg*lf,"SW_RightUpperLeg":b*leg*(1-lf)}
    for s,m in(("Left",left),("Right",~left)): D[f"SW_{s}Shoulder"]=arm*(1-up)*(1-el)*m; D[f"SW_{s}UpperArm"]=arm*up*(1-el)*m; D[f"SW_{s}LowerArm"]=arm*el*m
    return D
def w_pants(p): z=p[:,2]; hi=ss(.585,.650,z); lf=ss(-.012,.012,p[:,0]); kn=ss(.387,.317,z); D={"SW_Hips":hi}; [D.update({f"SW_{s}UpperLeg":(1-hi)*(1-kn)*m,f"SW_{s}LowerLeg":(1-hi)*kn*m}) for s,m in(("Left",lf),("Right",1-lf))]; return D
def w_boot(p): z=p[:,2]; lo=ss(.055,.115,z); to=(1-lo)*ss(-.045,-.078,p[:,1]); s="Left" if p[:,0].mean()>0 else "Right"; return {f"SW_{s}LowerLeg":lo,f"SW_{s}Foot":1-lo-to,f"SW_{s}Toes":to}
def w_hair(P): k=ss(ezr-.185,ezr-.075,P[:,2]); return {"SW_Head":k,"SW_Chest":1-k}
ezr=real([[0,0,ez]])[0][2]; flat_=lambda **k: (lambda p: {"SW_"+a:np.full(len(p),b) for a,b in k.items()})
def weigh(o,D):
    tot=np.maximum(sum(D.values()),1e-6)
    for b,w in D.items():
        g=o.vertex_groups.new(name=b); w=w/tot
        for i in np.nonzero(w>.004)[0]: g.add([int(i)],float(w[i]),"REPLACE")
OF={"Chaqueton":lambda o:w_coat(orig(V(o))),"Capucha":lambda o:flat_(Chest=.9,Neck=.1)(V(o)),"Cuello":lambda o:flat_(Chest=.5,Neck=.5)(V(o)),"Botones":lambda o:w_coat(orig(V(o))),"Bolsillos":lambda o:w_coat(orig(V(o))),"Pantalon":lambda o:w_pants(orig(V(o))),"Bota":lambda o:w_boot(orig(V(o))),"Goma":lambda o:w_hair(V(o))}
for l in LO: weigh(l,OF[l.name[2:].split(".")[0]](l)); l.data.materials.clear(); l.data.materials.append(MATS["Ropa"])
from_adult=lambda I: {g:AW[I,i] for i,g in enumerate(GROUP) if g.startswith("SW_") and AW[I,i].max()>.004}
weigh(HEAD,from_adult(HI)); weigh(HANDS,from_adult(DI)); weigh(SCARF,flat_(Chest=.85,Neck=.15)(V(SCARF))); weigh(HAIR,w_hair(V(HAIR)))
# ================= Esqueleto: los mismos huesos y ejes que la adulta, en su sitio =================
TURN=mathutils.Matrix.Rotation(math.pi,4,"Z") if "mathutils" in globals() else __import__("mathutils").Matrix.Rotation(math.pi,4,"Z")
def only(*obs): bpy.ops.object.select_all(action="DESELECT"); [(x.hide_set(False),x.select_set(True)) for x in obs]; bpy.context.view_layer.objects.active=obs[0]
for o in bpy.data.objects: o.hide_render=False
only(ARM_); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); ARM_.data.transform(TURN); bpy.ops.object.mode_set(mode="EDIT"); eb=ARM_.data.edit_bones; kept={b.name:(np.array(b.head),np.array(b.tail),b.z_axis.copy()) for b in eb}
for b in eb: b.use_connect=False
def place(name,p):
    k=name[3:]; s=-1 if k.startswith("Right") else 1; k=k.replace("Left","").replace("Right","")
    return J[k]*[s,1,1] if k in J else real(small(hands(p[None])))[0] if abs(p[0])>.3 else None
free=[]
for b in eb:
    h_,t_,zx=kept[b.name]; new=place(b.name,h_); r_=BODY*TALL*(HS if abs(h_[0])>.3 else .73)
    if new is None: free.append(b.name); new=h_*[.72,.72,.72] if b.name!="SW_Root" else h_*0
    b.head=new; b.tail=new+(t_-h_)*r_; b.align_roll(zx)
bpy.ops.object.mode_set(mode="OBJECT"); say("huesos",len(kept),"sin sitio propio",free)
# ================= Uniones, formas de la cara y exportación =================
def corner(me): a=np.empty(len(me.loops)*3,np.float32); me.corner_normals.foreach_get("vector",a); return a.reshape(-1,3)
def far():
    """Nivel lejano: las mismas piezas aligeradas y el pelo sin mechones sueltos."""
    out=[]
    for o,r_ in[(HEAD,.45),(SCARF,.25),(HANDS,.28)]+[(l,.38) for l in LO]:
        c=o.copy(); c.data=o.data.copy(); bpy.context.collection.objects.link(c); m=c.modifiers.new("d","DECIMATE"); m.ratio=r_; m.use_collapse_triangulate=True; only(c); bpy.ops.object.modifier_apply(modifier="d"); out.append(c)
    c=HAIR.copy(); c.data=HAIR.data.copy(); bpy.context.collection.objects.link(c); lv=np.concatenate(HLV); N=corner(c.data).copy(); keep=np.repeat(lv>0,4); bm=bmesh.new(); bm.from_mesh(c.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[f for f in bm.faces if not lv[f.index]],context="FACES"); bm.to_mesh(c.data); bm.free(); c.data.normals_split_custom_set(N[keep].tolist()); out.append(c); return out
def unite(obs,name):
    N=np.concatenate([corner(o.data) for o in obs]); only(*obs); bpy.ops.object.join(); o=bpy.context.view_layer.objects.active; o.name=o.data.name=name
    for uvl in list(o.data.uv_layers)[1:]: o.data.uv_layers.remove(uvl)
    o.data.normals_split_custom_set(N.tolist()); o.parent=ARM_; o.modifiers.clear(); o.modifiers.new("Armature","ARMATURE").object=ARM_; return o
FAR=unite(far(),"Body_LOD1"); NEAR=unite([HEAD,SCARF,HANDS,HAIR,*LO],"Body_LOD0"); nb=len(HK["Basis"]); base_=V(NEAR).copy(); assert np.abs(base_[:nb]-HK["Basis"]).max()<1e-4,"orden de vértices"
NEAR.shape_key_add(name="Basis",from_mix=False)
for k in("Parpadeo","MiradaX","MiradaY","Cejas"): P=base_.copy(); P[:nb]=HK[k]; s_=NEAR.shape_key_add(name=k,from_mix=False); s_.data.foreach_set("co",P.astype(np.float32).ravel()); s_.value=0
tri=lambda o: sum(len(p.vertices)-2 for p in o.data.polygons)
for o in list(bpy.data.objects):
    if o not in(ARM_,NEAR,FAR): bpy.data.objects.remove(o)
FAR.hide_render=True; FAR.hide_set(True); ARM_.name="Armature"; bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=HERE_+f"/CH_{NAME}.blend",compress=True); FAR.hide_set(False)
for o in(NEAR,FAR): N=corner(o.data).copy(); o.data.transform(TURN,shape_keys=True); o.data.normals_split_custom_set((N*[-1,-1,1]).tolist()); o.data.update()
only(ARM_); ARM_.data.transform(TURN); only(ARM_,NEAR,FAR)
bpy.ops.export_scene.fbx(filepath=UNITY+f"CH_{NAME}.fbx",use_selection=True,object_types={"ARMATURE","MESH"},apply_unit_scale=True,apply_scale_options="FBX_SCALE_ALL",axis_forward="-Z",axis_up="Y",bake_space_transform=False,mesh_smooth_type="FACE",use_triangles=True,use_armature_deform_only=True,add_leaf_bones=False,primary_bone_axis="Y",secondary_bone_axis="X",bake_anim=False,path_mode="STRIP",embed_textures=False)
say("LISTA",{o.name:(len(o.data.vertices),tri(o)) for o in(NEAR,FAR)},[m.name for m in NEAR.data.materials],"alto",base_[:,2].max().round(3),"suelo",base_[:,2].min().round(3))
