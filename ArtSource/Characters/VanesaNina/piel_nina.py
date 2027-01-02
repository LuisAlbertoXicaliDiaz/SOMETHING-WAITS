# Texturas propias de la niña a partir de las de la adulta: piel sin ojeras, mejillas rosadas, más pecas y pelo cobrizo parejo. Lo ejecuta montar.py.
def read_img(path): i=bpy.data.images.load(os.path.abspath(path)); i.colorspace_settings.name="Non-Color"; a=np.empty(len(i.pixels),np.float32); i.pixels.foreach_get(a); w,h=i.size; bpy.data.images.remove(i); return a.reshape(h,w,4)
def write_img(path,a): h,w=a.shape[:2]; i=bpy.data.images.new("t",w,h,alpha=True); i.colorspace_settings.name="Non-Color"; i.pixels.foreach_set(np.clip(a,0,1).astype(np.float32).ravel()); i.filepath_raw=os.path.abspath(path); i.file_format="PNG"; i.save(); bpy.data.images.remove(i)
FACE_TEX=UNITY+f"T_{NAME}_Cabeza_BaseColor.png"; HAIR_TEX=UNITY+f"T_{NAME}_Pelo_BaseColor.png"
def raster(size):
    """Posición 3D de cada punto de la textura, solo de la piel de la cara."""
    me=HEAD.data; P=V(HEAD); U=np.empty(len(me.loops)*2,np.float32); me.uv_layers[0].data.foreach_get("uv",U); U=U.reshape(-1,2)*size-.5; me.calc_loop_triangles(); out=np.full((size,size,3),np.nan,np.float32); sk_=KIND[HI]=="piel"
    for t in me.loop_triangles:
        if not sk_[t.vertices[0]]: continue
        a,b,c=U[list(t.loops)]; lo=np.floor(np.minimum(np.minimum(a,b),c)).astype(int)-1; hi=np.ceil(np.maximum(np.maximum(a,b),c)).astype(int)+2; lo=np.maximum(lo,0); hi=np.minimum(hi,size); d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(d)<1e-9 or (hi<=lo).any(): continue
        X,Y=np.meshgrid(np.arange(lo[0],hi[0]),np.arange(lo[1],hi[1])); u=((X-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y-a[1]))/d; v=((b[0]-a[0])*(Y-a[1])-(X-a[0])*(b[1]-a[1]))/d; I=(u>-.06)&(v>-.06)&(u+v<1.06); q=P[list(t.vertices)]; out[Y[I],X[I]]=(q[0]+(q[1]-q[0])*u[I][:,None]+(q[2]-q[0])*v[I][:,None])
    return out
def face_texture():
    A=read_img(ADULT+"T_Vigia_Cabeza_BaseColor.png"); S=A.shape[0]; PO=raster(S); ok=~np.isnan(PO[...,0]); p=PO[ok].astype(float); c=A[ok][:,:3].astype(float); e=(HK["Basis"][KIND[HI]=="ojo"]); e=e[e[:,0]>0]; eye_=(e.min(0)+e.max(0))/2; x=np.abs(p[:,0]); u,v=x-eye_[0],p[:,2]-eye_[2]; front_=p[:,1]<-.02
    base=np.array([.905,.700,.600]); lum=c.mean(1)
    lid=np.exp(-((u/.031)**4+((v+.001)/.021)**4))*front_; warm=(c[:,0]-c[:,2]); dark=ss(.70,.58,lum); brow=ss(.0135,.0165,v)*ss(.036,.030,v)*ss(.64,.52,lum)*(u>-.03)*front_                                        # las cejas no se tocan
    k=np.clip(lid*1.15,0,1)*(1-np.clip(brow,0,1)); crease=np.exp(-((v-.0135)/.0020)**2)*ss(.022,.010,np.abs(u))*front_; c=lerp(c,base*(.97+.10*(noise(p,60,3)-.5))[:,None],k); c=c*(1-.13*crease)[:,None]; c=lerp(c,c*[1.02,.90,.88],np.exp(-((u/.022)**2+((v)/.012)**2))*.5*front_)
    c=lerp(c,np.array([.52,.235,.135]),np.clip(brow,0,1)*.55)                                                                # cejas más claras
    skin_=(lum>.55)*ss(eye_[2]+.085,eye_[2]+.055,p[:,2]); c=lerp(c,c*[1.035,1.01,1.0],skin_*1.)
    ch=np.exp(-(((x-eye_[0]-.012)/.021)**2+((v+.034)/.016)**2))*front_; no=np.exp(-((x/.012)**2+((v+.036)/.011)**2))*ss(-.09,-.10,p[:,1]); chin_=np.exp(-((x/.016)**2+((v+.082)/.010)**2))*front_; c=lerp(c,c*[1.03,.80,.76],np.clip(ch*.85+no*.50+chin_*.25,0,1)*.62)
    Rr=np.random.default_rng(12); fk=np.zeros(len(p))                                                                          # pecas: sobre la nariz y los pómulos
    for i in range(165):
        fx=abs(Rr.normal(0,.026)); fz=-.029+Rr.normal(0,.0095)+.10*fx*(1 if fx>.02 else 0)*.5; sd=1 if Rr.random()<.5 else -1; r_=Rr.uniform(.00045,.00120)*(1 if Rr.random()<.85 else 1.35); d=np.hypot(p[:,0]-sd*fx,(v-fz)*Rr.uniform(.85,1.15)); fk=np.maximum(fk,ss(r_*1.35,r_*.5,d)*Rr.uniform(.30,.72)*front_*ss(.058,.046,np.abs(p[:,0])))
    c=lerp(c,np.array([.600,.300,.190]),fk); A[...,:3][ok]=np.clip(c,0,1); write_img(FACE_TEX,A)
    M_=read_img(ADULT+"T_Vigia_Cabeza_Mask.png"); g=M_[...,1]; M_[...,1]=np.where(ok if ok.shape==g.shape else True,.80+.20*g,g); write_img(UNITY+f"T_{NAME}_Cabeza_Mask.png",M_)              # la melena de la adulta dejaba la nuca en sombra
def hair_texture():
    A=read_img(ADULT+"T_Vigia_Pelo_BaseColor.png"); h,w=A.shape[:2]; n0=int(h*.035); B=A[n0:]; a=B[...,3]>.5; c=B[...,:3]; row=(c*a[...,None]).sum(1)/np.maximum(a.sum(1),1)[:,None]; row=np.stack([np.convolve(np.pad(row[:,i],20,mode="edge"),np.ones(41)/41,"valid") for i in range(3)],1); v=np.linspace(0,1,len(row)); goal=np.stack([np.interp(v,(0,.5,.9,1),t) for t in((.600,.555,.510,.460),(.300,.265,.235,.205),(.195,.166,.146,.128))],1); d=(c/np.maximum(row,.03)[:,None,:]); d=1+(d-1)*.85; B[...,:3]=np.clip(goal[:,None,:]*d,0,1); A[n0:]=B; write_img(HAIR_TEX,A)
if "piel" in sys.argv or not os.path.exists(FACE_TEX) or not LOOK: face_texture(); say("textura de la cara")
hair_texture(); say("textura del pelo")
