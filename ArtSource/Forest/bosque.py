"""El bosque en Blender (usuario, 2026-12-24: «mas realismo… mejores texturas»): ramas, suelos y árboles a partir de fotos CC0 de Poly Haven.
blender -b --python bosque.py -- tex|malla|mirar <carpeta de este archivo> <carpeta con las fotos>
tex: Art/Textures/Lab/f_*.jpg/png (ramas, helechos, hierba, suelos, corteza, roca) · malla: salida/Bosque.bin · mirar: BuildLogs/bosque_blender_*.png. Todo ya en ejes de Unity (y arriba)."""
import sys,os,math,time,struct; MODE,HERE_,PH=sys.argv[-3:]; sys.path[:0]=[HERE_+"/../Props",HERE_+"/../Creatures/Rediseno"]
import bpy,numpy as np
from mathutils import Vector,Matrix,Euler
from campo import noise
from cuerpo import reset
T0=time.time(); say=lambda *a: print("[BOSQUE %5.1f]"%(time.time()-T0),*a,flush=True)
OUT=os.path.normpath(HERE_+"/../../Assets/_Project/Art/Textures/Lab")+"/"; TMP=HERE_+"/salida/"; ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1))
def img(name,data=False):
    i=bpy.data.images.load(PH+"/"+name,check_existing=True); i.colorspace_settings.name="Non-Color" if data else "sRGB"; return i
def arr(i): a=np.empty(len(i.pixels),np.float32); i.pixels.foreach_get(a); return a.reshape(i.size[1],i.size[0],i.channels)     # fila 0 = abajo; las de 8 bits, tal cual están guardadas
def half(a,n):
    while a.shape[0]>n: a=(a[::2,::2]+a[1::2,::2]+a[::2,1::2]+a[1::2,1::2])/4
    return a
def save(name,a,jpg=True,q=93):
    h,w=a.shape[:2]; a=np.clip(a,0,1).astype(np.float32); al=a.shape[2]==4; i=bpy.data.images.new(name,w,h,alpha=al); i.colorspace_settings.name="Non-Color"
    if not al: a=np.concatenate([a,np.ones((h,w,1),np.float32)],2)
    i.pixels.foreach_set(a.ravel()); i.filepath_raw=OUT+name+(".jpg" if jpg else ".png"); i.file_format="JPEG" if jpg else "PNG"; i.save(quality=q) if jpg else i.save(); say("guardada",name,w)
def sat(c,k): g=(c[...,:3]*[.3,.59,.11]).sum(-1,keepdims=True); return g+(c[...,:3]-g)*k
def grain(n,s,seed=0,octs=4):
    """Ruido que se repite sin costura en la textura."""
    g=np.linspace(0,1,256,endpoint=False); X,Y=np.meshgrid(g,g); t=2*np.pi; p=np.stack([np.cos(X*t)*s/6.28,np.sin(X*t)*s/6.28,np.cos(Y*t)*s/6.28+seed*3.7],-1).reshape(-1,3); q=np.stack([np.sin(Y*t)*s/6.28,np.cos(X*t)*s/6.28,np.sin(X*t)*s/6.28+seed],-1).reshape(-1,3); a=((noise(p,1.,octs)+noise(q+9,1.,octs))/2).reshape(256,256); k=n//256; return np.kron(a,np.ones((k,k))) if k<2 else blur(np.kron(a,np.ones((k,k))),k)
def blur(a,k):
    for ax in(0,1): c=np.cumsum(np.concatenate([np.take(a,range(-k,0),ax),a,np.take(a,range(0,k),ax)],ax),ax); a=(np.take(c,range(2*k,2*k+a.shape[ax]),ax)-np.take(c,range(0,a.shape[ax]),ax))/(2*k)
    return a
def grow(a,al,it=24):
    """El color sigue más allá del recorte, para que de lejos no salga un borde claro."""
    ok=al>.35; c=np.where(ok[...,None],a,0).astype(np.float32)
    for _ in range(it):
        s=np.zeros_like(c); n=np.zeros(ok.shape,np.float32)
        for ax,d in((0,1),(0,-1),(1,1),(1,-1)): k=np.roll(ok,d,ax); s+=np.roll(c,d,ax)*k[...,None]; n+=k
        j=(~ok)&(n>0); c[j]=s[j]/n[j][:,None]; ok=ok|j
    c[~ok]=a[al>.35].mean(0); return c
# ================= Láminas de textura renderizadas desde arriba =================
class Sheet:
    """Escena vista desde arriba: cada material guarda su color y su normal, y se sacan en dos pasadas."""
    def __init__(s,px,size=(1.,1.),center=(0.,0.)):
        s.sc=reset(); s.sc.cycles.samples=24; s.sc.cycles.use_denoising=False; s.sc.cycles.transparent_max_bounces=64; s.sc.render.film_transparent=True; s.sc.render.resolution_x,s.sc.render.resolution_y=px; s.sc.cycles.filter_width=1.0
        c=bpy.data.cameras.new("c"); c.type="ORTHO"; c.ortho_scale=max(size); o=bpy.data.objects.new("c",c); o.location=(*center,5); c.clip_end=20; bpy.context.collection.objects.link(o); s.sc.camera=o; s.mats=[]; s.sc.render.image_settings.file_format="PNG"; s.sc.render.image_settings.color_mode="RGBA"; s.sc.render.image_settings.color_depth="16"
    def mat(s,name,color=None,normal=None,alpha=None,grade=None,scale=None):
        m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); L=t.links.new; out=t.nodes.new("ShaderNodeOutputMaterial"); em=t.nodes.new("ShaderNodeEmission"); mix=t.nodes.new("ShaderNodeMixShader"); tr=t.nodes.new("ShaderNodeBsdfTransparent"); L(tr.outputs[0],mix.inputs[1]); L(em.outputs[0],mix.inputs[2]); L(mix.outputs[0],out.inputs[0]); mix.inputs[0].default_value=1
        at=t.nodes.new("ShaderNodeVertexColor"); at.layer_name="Tono"; mul=t.nodes.new("ShaderNodeMix"); mul.data_type="RGBA"; mul.blend_type="MULTIPLY"; mul.inputs[0].default_value=1; L(at.outputs[0],mul.inputs[7]); mul.inputs[6].default_value=(1,1,1,1)
        def tex(n,data): x=t.nodes.new("ShaderNodeTexImage"); x.image=img(n,data); return x
        if color: L(tex(color,False).outputs[0],mul.inputs[6])
        if alpha: L(tex(alpha,True).outputs[0],mix.inputs[0])
        ge=t.nodes.new("ShaderNodeNewGeometry"); nsock=ge.outputs["Normal"]
        if normal: nm=t.nodes.new("ShaderNodeNormalMap"); nm.uv_map="UV"; L(tex(normal,True).outputs[0],nm.inputs[1]); nsock=nm.outputs[0]
        h=t.nodes.new("ShaderNodeVectorMath"); h.operation="MULTIPLY_ADD"; h.inputs[1].default_value=(.5,.5,.5); h.inputs[2].default_value=(.5,.5,.5); L(nsock,h.inputs[0]); ao=t.nodes.new("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value=.03; ao.samples=8
        s.mats.append((t,em,mul.outputs[2],h.outputs[0],ao.outputs[1])); return m
    def mesh(s,m,v,f,uv=None,tone=None,smooth=False):
        me=bpy.data.meshes.new("m"); me.from_pydata(np.asarray(v,float).tolist(),[],np.asarray(f).tolist()); li=np.empty(len(me.loops),np.int32); me.loops.foreach_get("vertex_index",li)
        if uv is not None: me.uv_layers.new(name="UV").data.foreach_set("uv",np.asarray(uv,np.float32)[li].ravel())
        a=me.color_attributes.new("Tono","FLOAT_COLOR","POINT"); a.data.foreach_set("color",np.c_[np.broadcast_to(1. if tone is None else tone,(len(v),3)),np.ones(len(v))].astype(np.float32).ravel())
        if smooth: me.polygons.foreach_set("use_smooth",np.ones(len(me.polygons),bool))
        me.materials.append(m); o=bpy.data.objects.new("m",me); bpy.context.collection.objects.link(o); return o
    def shoot(s,kind):
        for t,em,c,n,a in s.mats: t.links.new(dict(color=c,normal=n,ao=a)[kind],em.inputs[0])
        [setattr(o,"hide_render",kind=="ao" and any(m and m.name.startswith("rama seca") for m in o.data.materials)) for o in bpy.data.objects if o.type=="MESH"]; s.sc.view_settings.view_transform="Standard" if kind=="color" else "Raw"; s.sc.view_settings.look="None"; s.sc.render.filepath=TMP+"_"+kind+".png"; bpy.ops.render.render(write_still=True); i=bpy.data.images.load(TMP+"_"+kind+".png"); i.colorspace_settings.name="Non-Color"; a=arr(i).copy(); bpy.data.images.remove(i); os.remove(TMP+"_"+kind+".png"); return a
CELLS=[((.65,.94,.035,.375),.808),((.19,.43,.045,.315),.308),((.31,.645,.405,.78),.482),((.635,.96,.455,.835),.789)]     # ramitas de la foto: caja y por dónde nace
def boughs():
    N=1024; atlas=np.zeros((2*N,2*N,4),np.float32); nor=np.zeros((2*N,2*N,3),np.float32); nor[:]=(.5,.5,1)
    for cell in range(4):
        R=np.random.default_rng(40+cell); dry=cell==3; s=Sheet((N,N),(1.,1.),(0,.5)); tw=s.mat("ramita","fir_tree_01_twig_diff.jpg","fir_tree_01_twig_nor_gl.jpg","fir_tree_01_twig_alpha.png"); wood=s.mat("madera","pine_bark_Diffuse.jpg"); V_,F_,U_,T_=[],[],[],[]; b=0
        def twig(at,ang,l,z,tone,k):
            nonlocal b; (u0,u1,v0,v1),up=CELLS[k]; asp=(u1-u0)/(v1-v0); d=np.array([math.sin(ang),math.cos(ang),0]); e=np.array([d[1],-d[0],0])*(1 if R.random()<.5 else -1); w=l*asp; a=(up-u0)/(u1-u0); roll=R.normal(0,.35); e3=e*math.cos(roll)+np.array([0,0,1])*math.sin(roll); d3=d+[0,0,R.normal(-.05,.22)]
            V_.extend([at+[0,0,z]-e3*w*a,at+[0,0,z]+e3*w*(1-a),at+[0,0,z]+e3*w*(1-a)+d3*l,at+[0,0,z]-e3*w*a+d3*l]); U_.extend([(u0,1-v1),(u1,1-v1),(u1,1-v0),(u0,1-v0)]); F_.append((b,b+1,b+2,b+3)); T_.extend([tone]*4); b+=4
        def stick(p,r):
            p=np.array(p,float); r=np.linspace(r[0],r[1],len(p)); t=np.gradient(p,axis=0); t/=np.linalg.norm(t,axis=1,keepdims=True); e=np.stack([t[:,1],-t[:,0],t[:,2]*0],1); an=np.linspace(0,2*np.pi,7,endpoint=False); v=(p[:,None]+(np.cos(an)[None,:,None]*e[:,None]+np.sin(an)[None,:,None]*np.array([0,0,1.]))*r[:,None,None]).reshape(-1,3); I=np.arange(len(p)-1)[:,None]*7+np.arange(7); J=np.arange(len(p)-1)[:,None]*7+(np.arange(7)+1)%7; s.mesh(wood,v,np.stack([I,J,J+7,I+7],-1).reshape(-1,4),np.c_[v[:,0]*3,v[:,1]*3],np.array([.42,.36,.32])*(1.5 if dry else 1),True)
        bend=R.uniform(-.05,.05); ax=lambda f:np.array([bend*math.sin(f*3),f*.93,0.]); stick([ax(f) for f in np.linspace(0,1,14)],(.0085,.002)); g=.085; side=1
        while g<.985:
            half_=np.interp(g,[0,.12,.3,.6,1],[.20,.38,.44,.31,.06])*R.uniform(.82,1.08); ang=side*math.radians(np.interp(g,[0,.5,1],[66,54,28])+R.uniform(-7,7)); o=ax(g); d=np.array([math.sin(ang),math.cos(ang),0]); sag=R.uniform(-.06,.0)
            if not(dry and R.random()<.12): stick([o+d*half_*q+np.array([0,.05*q*q*half_,sag*q*q]) for q in np.linspace(0,1,7)],(.0042,.0012))
            n=max(2,int(half_/.040))
            for k in range(n):
                q=(k+.6)/n; at=o+d*half_*q+np.array([0,.05*q*q*half_,0]); depth=ss(0,.5,q)*.35+.65; tone=np.array([1.,1.,1.])*depth*R.uniform(.72,1.1)
                if dry:
                    if R.random()<.62: continue
                    tone=np.array([1.15,.62,.36])*R.uniform(.5,1.0)
                for sd in((-1,1) if k<n-1 else (0,)):
                    if R.random()<.1: continue
                    twig(at,ang+sd*math.radians(R.uniform(30,54)),R.uniform(.105,.150)*(1.15 if sd==0 else 1)*np.interp(g,[0,1],[1,.75]),R.uniform(-.02,.03)-q*.02,tone,int(R.integers(0,4)))
            side=-side; g+=R.uniform(.026,.040) if not dry else R.uniform(.05,.08)
        if not dry: twig(ax(.95),0,.12,.02,np.ones(3),0)
        s.mesh(tw,V_,F_,U_,np.array(T_)); c=s.shoot("color"); n=s.shoot("normal"); al=c[...,3]; y,x=divmod(cell,2); sl=(slice(y*N,(y+1)*N),slice(x*N,(x+1)*N)); atlas[sl]=np.dstack([grow(c[...,:3],al),al]); q=grow(n[...,:3],al)*2-1; q[...,2]=np.abs(q[...,2]); q/=np.maximum(np.linalg.norm(q,axis=2,keepdims=True),1e-4); nor[sl]=q*.5+.5; say("rama",cell,len(F_),"ramitas")
    col=sat(atlas,.78)*[.70,.78,.74]; save("f_pine_color",np.dstack([col,np.clip((atlas[...,3]-.12)*1.35,0,1)]),False); save("f_pine_normal",half(nor,1024),True); m=np.zeros((256,256,4)); m[...,1]=1; m[...,3]=.22; save("f_pine_mask",m,False)
def tile(name,base,size,needles,twigs,leaves,cones,grade,seed,px=2048,sk=.72):
    """Un trozo de suelo que se repite: la foto, y encima agujas, ramitas y piñas de verdad."""
    R=np.random.default_rng(seed); s=Sheet((px,px),(size,size),(size/2,size/2)); g=s.mat("foto",base+"_Diffuse.jpg",base+"_nor_gl.jpg"); nd=s.mat("aguja"); wd=s.mat("palo","pine_bark_Diffuse.jpg"); tw=s.mat("rama seca","fir_tree_01_twig_diff.jpg","fir_tree_01_twig_nor_gl.jpg","fir_tree_01_twig_alpha.png"); k=size/2.6; s.mesh(g,[(-.2,-.2,0),(size+.2,-.2,0),(size+.2,size+.2,0),(-.2,size+.2,0)],[(0,1,2,3)],np.array([(-.2,-.2),(size+.2,-.2),(size+.2,size+.2),(-.2,size+.2)])/size,np.array(grade))
    def wrap(v,f,uv,t,m,stride,smooth=False):
        """Copia por el otro lado lo que se sale, para que no haya costura."""
        v=np.asarray(v,float); f=np.asarray(f); n=len(v)//stride; c=v.reshape(n,stride,3); VV,FF,UU,TT=[v],[f],[uv],[t]; b=len(v); fp=f.reshape(n,-1,f.shape[1])
        for dx in(-1,0,1):
            for dy in(-1,0,1):
                if not(dx or dy): continue
                q=c+[dx*size,dy*size,0]; ok=((q[...,0].max(1)>0)&(q[...,0].min(1)<size)&(q[...,1].max(1)>0)&(q[...,1].min(1)<size)).nonzero()[0]
                if not len(ok): continue
                re=np.zeros(n,int); re[ok]=np.arange(len(ok)); VV.append(q[ok].reshape(-1,3)); FF.append((fp[ok]-ok[:,None,None]*stride+np.arange(len(ok))[:,None,None]*stride+b).reshape(-1,f.shape[1])); UU.append(uv.reshape(n,stride,2)[ok].reshape(-1,2)); TT.append(t.reshape(n,stride,3)[ok].reshape(-1,3)); b+=len(ok)*stride
        s.mesh(m,np.concatenate(VV),np.concatenate(FF),np.concatenate(UU),np.concatenate(TT),smooth)
    n=needles; P=R.random((n*4,2))*size; dens=grain(256,5,seed)[(P[:,1]/size*255).astype(int),(P[:,0]/size*255).astype(int)]; P=P[np.argsort(-(dens+R.random(n*4)*.35))[:n]]; an=R.random(n)*np.pi*2; l=R.uniform(.022,.060,n); w=R.uniform(.0011,.0018,n); z=R.random(n)*.010+.002; d=np.stack([np.cos(an),np.sin(an)],1); e=np.stack([-d[:,1],d[:,0]],1); cv=R.normal(0,.12,n)
    pt=[P-d*l[:,None]/2,P+e*(cv*l)[:,None],P+d*l[:,None]/2]; v=[]
    for i,q in enumerate(pt): ww=w*(1 if i<2 else .35); v+= [np.c_[q-e*ww[:,None],z],np.c_[q,z+w*1.6],np.c_[q+e*ww[:,None],z]]
    v=np.stack(v,1).reshape(-1,3); b=np.arange(n)[:,None]*9; f=np.concatenate([b+np.array(x) for x in((0,1,4,3),(1,2,5,4),(3,4,7,6),(4,5,8,7))],1).reshape(-1,4); base_=np.array([(.17,.082,.036),(.11,.056,.028),(.060,.034,.020),(.23,.125,.055)])[R.choice(4,n,p=[.35,.35,.2,.1])]*R.uniform(.6,1.25,(n,1)); wrap(v,f,np.zeros((len(v),2)),np.repeat(base_,9,0),nd,9)
    n=twigs; SG,SD=9,6; v=[];t=[]
    for i in range(n):
        a=R.random()*6.28; l_=R.uniform(.08,.42); r=R.uniform(.0022,.0062); p=np.zeros((SG,3)); p[0]=[*(R.random(2)*size),r*.7]; h=a
        for j in range(1,SG): h+=R.normal(0,.16); p[j]=p[j-1]+np.array([math.cos(h),math.sin(h),0])*l_/SG; p[j,2]=r*.7+R.random()*.003
        tg=np.gradient(p,axis=0); tg/=np.linalg.norm(tg,axis=1,keepdims=True); e=np.stack([-tg[:,1],tg[:,0],tg[:,2]*0],1); aa=np.linspace(0,2*np.pi,SD,endpoint=False); v.append((p[:,None]+(np.cos(aa)[None,:,None]*e[:,None]+np.sin(aa)[None,:,None]*np.array([0,0,1.]))*(r*np.linspace(1,.45,SG))[:,None,None]).reshape(-1,3)); t.append(np.tile(np.array([.55,.46,.40])*R.uniform(.4,1.2),(SG*SD,1)))
    if n: v=np.concatenate(v); I=np.arange(SG-1)[:,None]*SD+np.arange(SD); J=np.arange(SG-1)[:,None]*SD+(np.arange(SD)+1)%SD; f1=np.stack([I,J,J+SD,I+SD],-1).reshape(-1,4); f=(np.arange(n)[:,None,None]*SG*SD+f1).reshape(-1,4); wrap(v,f,v[:,:2]*4,np.concatenate(t),wd,SG*SD,True)
    n=leaves; v=[];uv=[];t=[]
    for i in range(n): (u0,u1,v0,v1),up=CELLS[int(R.integers(0,4))]; l_=R.uniform(.09,.17); w_=l_*(u1-u0)/(v1-v0); a=R.random()*6.28; d=np.array([math.cos(a),math.sin(a)]); e=np.array([d[1],-d[0]]); o=R.random(2)*size; z=.006+R.random()*.01; v+=[[*(o-e*w_/2),z],[*(o+e*w_/2),z],[*(o+e*w_/2+d*l_),z+.006],[*(o-e*w_/2+d*l_),z+.006]]; uv+=[(u0,1-v1),(u1,1-v1),(u1,1-v0),(u0,1-v0)]; c_=np.array([1.3,.70,.38] if R.random()<.7 else [.8,.85,.7])*R.uniform(.35,.95); t+=[c_]*4
    if n: wrap(np.array(v),np.arange(n*4).reshape(-1,4),np.array(uv),np.array(t),tw,4)
    n=cones; v=[];f=[];t=[]; NT=12;NP=10
    for i in range(n):
        o=np.array([*(R.random(2)*size),.010]); a=R.random()*6.28; l_=R.uniform(.045,.075); r=l_*.24; th=np.linspace(0,1,NT*3); ph=np.arange(NP)*2*np.pi/NP; prof=r*np.sin(np.pi*th**.8)**.7; q=[]
        for j,tt in enumerate(th): sc_=1+.30*((j%3)==1); row=np.stack([np.full(NP,(tt-.5)*l_),np.cos(ph+(j//3)*.31)*prof[j]*sc_*(1+.15*np.cos(ph*5)),np.sin(ph+(j//3)*.31)*prof[j]*sc_],1); q.append(row)
        q=np.concatenate(q); q=np.stack([q[:,0]*math.cos(a)-q[:,1]*math.sin(a),q[:,0]*math.sin(a)+q[:,1]*math.cos(a),q[:,2]],1)+o; v.append(q); t.append(np.tile(np.array([.13,.075,.042])*R.uniform(.6,1.2),(len(q),1))*np.repeat(np.tile([.45,1.3,.7],NT),NP)[:,None])
    if n: K=NT*3; I=np.arange(K-1)[:,None]*NP+np.arange(NP); J=np.arange(K-1)[:,None]*NP+(np.arange(NP)+1)%NP; f1=np.stack([I,J,J+NP,I+NP],-1).reshape(-1,4); wrap(np.concatenate(v),(np.arange(n)[:,None,None]*K*NP+f1).reshape(-1,4),np.zeros((n*K*NP,2)),np.concatenate(t),nd,K*NP)
    c=s.shoot("color")[...,:3]; nn=s.shoot("normal")[...,:3]; ao=s.shoot("ao")[...,:1]; c=sat(c,sk)*(.25+.75*ao**1.4); q=nn*2-1; q[...,2]=np.maximum(np.abs(q[...,2]),.25); q/=np.linalg.norm(q,axis=2,keepdims=True); save(name+"_color",c); save(name+"_normal",q*.5+.5)
def textures():
    boughs()
    # helechos y hierba: se recortan de la foto los trozos limpios y se ordenan en casillas
    def atlas(name,src,alpha,nor_,boxes,size,shape,grade,sk,smooth):
        C=half(arr(img(src)),2048)[...,:3]; A=half(arr(img(alpha,True)),2048)[...,0]; N_=half(arr(img(nor_,True)),2048)[...,:3]; w,h=size; n=len(boxes); out=np.zeros((h,w*n,3),np.float32); al=np.zeros((h,w*n),np.float32); no=np.zeros((h,w*n,3),np.float32)
        for i,(u0,u1,v0,v1) in enumerate(boxes):
            yy=np.clip(((1-v1)+(v1-v0)*(np.arange(h)+.5)/h)*2048,0,2047).astype(int); xx=np.clip((u0+(u1-u0)*(np.arange(w)+.5)/w)*2048,0,2047).astype(int); G=np.ix_(yy,xx); a=A[G].copy(); a[:, :2]=a[:, -2:]=0; a[-3:]=0; out[:,i*w:(i+1)*w]=grow(C[G],a,40); al[:,i*w:(i+1)*w]=a; no[:,i*w:(i+1)*w]=grow(N_[G],a,12)
        save(name+"_color",np.dstack([sat(out,sk)*grade,al]),False); save(name+"_normal",no); m=np.zeros((64,64,4)); m[...,1]=1; m[...,3]=smooth; save(name+"_mask",m,False)
    atlas("f_fern","fern_02_Diffuse.jpg","fern_02_Alpha.png","fern_02_nor_gl.jpg",[(.09,.235,.11,.92),(.31,.45,.02,.76),(.545,.665,.02,.46),(.70,.85,.10,.90)],(256,1024),None,[.62,.68,.60],.72,.25)
    atlas("f_grass","grass_medium_01_Diffuse.jpg","grass_medium_01_Alpha.png","grass_medium_01_nor_gl.jpg",[(.185,.500,.745,.885),(.575,.800,.745,.862),(.010,.215,.865,.972),(.235,.520,.902,.985)],(512,512),None,[.95,.92,.74],.60,.18)
    tile("f_litter","forest_floor",2.6,15000,70,26,7,[.17,.135,.105],1); tile("f_moss","brown_mud_leaves_01",2.2,3600,26,8,2,[.36,.42,.32],2,sk=.62); tile("f_path","brown_mud_leaves_01",2.4,1700,16,2,0,[.42,.42,.40],3,sk=.42)
    b=arr(img("pine_bark_Diffuse.jpg"))[...,:3]; a=arr(img("pine_bark_arm.jpg",True)); g=grain(2048,4,5)[...,None]; lum=b.mean(-1,keepdims=True); b=b*np.minimum(1,.46/np.maximum(lum,.01)); b=sat(b,.52)*[.80,.80,.82]*(.72+.28*a[...,:1]); b=b*(1-ss(.52,.66,g)*.45)+np.array([.30,.36,.24])*b.mean(-1,keepdims=True)*2.2*ss(.52,.66,g)*.45; save("f_bark_color",b); save("f_bark_normal",arr(img("pine_bark_nor_gl.jpg",True))[...,:3]); a=half(a,1024); save("f_bark_mask",np.dstack([a[...,0]*0,a[...,0],a[...,0]*0,(1-a[...,1])*.8]),False)
    b=half(arr(img("rock_pitted_mossy_Diffuse.jpg")),1024)[...,:3]; a=half(arr(img("rock_pitted_mossy_arm.jpg",True)),1024); g=grain(1024,9,8)[...,None]; b=sat(b,.18)*[.62,.66,.68]*(.6+.4*a[...,:1]); k=ss(.47,.60,g+(.5-b.mean(-1,keepdims=True))*.35); b=b*(1-k*.6)+np.array([.17,.21,.11])*(.35+1.3*b)*k*.6; save("f_rock_color",b); save("f_rock_normal",half(arr(img("rock_pitted_mossy_nor_gl.jpg",True)),1024)[...,:3]); save("f_rock_mask",np.dstack([a[...,0]*0,a[...,0],a[...,0]*0,(1-a[...,1])*.9]),False)
# ================= Mallas (ejes de Unity) =================
DISP=None
def bark_height(u,v):
    global DISP
    if DISP is None: DISP=half(arr(img("pine_bark_Displacement.jpg",True)),512)[...,0]; DISP=DISP-DISP.mean()
    return DISP[(v%1*512).astype(int)%512,(u%1*512).astype(int)%512]
LITE=False   # la versión de lejos: el mismo árbol, rama a rama, con menos triángulos
class Tree:
    def __init__(s,seed): s.R=np.random.default_rng(seed); s.sub={}; s.seed=seed
    def r(s,a,b): return float(s.R.uniform(a,b))
    def add(s,m,v,n,uv,f):
        v,n,uv,f=(np.asarray(x) for x in(v,n,uv,f)); g=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]); bad=np.einsum("ij,ij->i",g,n[f].sum(1))<0; f=f.copy(); f[bad]=f[bad][:,[0,2,1]]; L=s.sub.setdefault(m,[[],[],[],[],0]); L[0].append(v);L[1].append(n);L[2].append(uv);L[3].append(f+L[4]);L[4]+=len(v)
    def trunk(s,m,at,thick,ys,sides,flares=(),amp=.012,wob=.10,top=None):
        """Tronco con raíces que salen de él y la corteza en relieve."""
        ys=np.asarray(ys,float); full=sides
        if LITE: sides=7 if full>10 else 4; ys=np.r_[ys[:-1:3],ys[-1]]
        an=np.linspace(0,2*np.pi,sides+1); r0=thick(1.); turns=max(1,round(r0*2*np.pi/1.2)); A,Y=np.meshgrid(an,ys); base=np.array([thick(max(y,0)) for y in ys])[:,None]; k=np.stack([np.cos(A),Y*.55,np.sin(A)],-1).reshape(-1,3); lump=(noise(k+s.seed,1.6,3)-.5).reshape(A.shape)
        rad=base*(1+lump*wob*2)
        for a,L_,h in flares: rad=rad+L_*np.clip(1-Y/h,0,1.35)**2.4*.42*np.maximum(0,np.cos(A-a))**9
        U,W=turns*A/2/np.pi,Y/1.2; rad=rad+bark_height(U,W)*amp*2*np.clip(base/.12,0,1)
        if top is not None: Y=Y.copy(); jag=s.R.uniform(-1,1,full); jag=(np.roll(jag,1)+2*jag+np.roll(jag,-1))/4+(s.R.random(full)<.12)*1.2; jag=jag[np.arange(sides)*full//sides]; Y[-1,:-1]+=jag*top; Y[-1,-1]=Y[-1,0]
        c=np.array([at(y) for y in ys]); P=np.stack([c[:,0:1]+np.cos(A)*rad,c[:,1:2]+(Y-ys[:,None]),c[:,2:3]+np.sin(A)*rad],-1); du=np.gradient(P,axis=1); du[:,0]=du[:,-1]=P[:,1]-P[:,-2]; dv=np.gradient(P,axis=0); n=np.cross(dv,du); n/=np.maximum(np.linalg.norm(n,axis=2,keepdims=True),1e-9); out=np.stack([np.cos(A),A*0,np.sin(A)],-1); n*=np.sign((n*out).sum(-1,keepdims=True)+1e-9)
        w=sides+1; I=(np.arange(len(ys)-1)[:,None]*w+np.arange(sides)).ravel(); f=np.concatenate([np.stack([I,I+1,I+w],1),np.stack([I+1,I+w+1,I+w],1)]); s.add(m,P.reshape(-1,3),n.reshape(-1,3),np.stack([U,W],-1).reshape(-1,2)*1.2,f); return P[-1]
    def tube(s,m,p,r,sides,v0=0.):
        if LITE:
            if r[0]<.0085: return
            sides=3; p=np.asarray(p,float); p=p[[0,len(p)//2,-1]]
        p=np.asarray(p,float); r=np.interp(np.linspace(0,1,len(p)),np.linspace(0,1,len(r)),r); t=np.gradient(p,axis=0); t/=np.maximum(np.linalg.norm(t,axis=1,keepdims=True),1e-9); a=np.cross(t,[0,1,0] if abs(t[0][1])<.9 else [1,0,0]); a/=np.maximum(np.linalg.norm(a,axis=1,keepdims=True),1e-9); b=np.cross(t,a); an=np.linspace(0,2*np.pi,sides+1); n=np.cos(an)[None,:,None]*a[:,None]+np.sin(an)[None,:,None]*b[:,None]; al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
        w=sides+1; I=(np.arange(len(p)-1)[:,None]*w+np.arange(sides)).ravel(); f=np.concatenate([np.stack([I,I+1,I+w],1),np.stack([I+1,I+w+1,I+w],1)]); s.add(m,(p[:,None]+n*r[:,None,None]).reshape(-1,3),n.reshape(-1,3),np.stack(np.broadcast_arrays(np.linspace(0,.3,sides+1)[None],al[:,None]+v0),-1).reshape(-1,2),f)
    def branch(s,m,o,d,l,r,subs,sides=5,far=False):
        """Rama muerta: se dobla, se parte y echa ramitas."""
        d=np.asarray(d,float); p=[np.asarray(o,float)]; h=d.copy(); n=3 if far else 6
        for i in range(n): h=h+s.R.normal(0,.13,3)+[0,-.035,0]; h/=np.linalg.norm(h); p.append(p[-1]+h*l/n)
        p=np.array(p); s.tube(m,p,[r,r*.72,r*.28],3 if far else sides)
        if far: return p
        for i in range(subs):
            k=int(s.R.integers(2,n)); q=np.cross(h,s.R.normal(0,1,3)); q/=max(np.linalg.norm(q),1e-6); e=h*.75+q*s.r(.5,1.); e/=np.linalg.norm(e); ll=l*s.r(.12,.30); s.tube(m,[p[k],p[k]+e*ll*.5+s.R.normal(0,.03,3)*ll,p[k]+e*ll+[0,s.r(-.10,.06)*ll,0]],[r*.42,r*.10],3)
        return p
    def bough(s,at,yaw,pitch,roll,L,W,cell,droop,vol,seg=3,fold=.16,m="Pine"):
        """Rama con agujas: lámina doblada en V que se arquea y cae en la punta."""
        if LITE: seg=min(seg,2); at=np.asarray(at,float)-[0,fold*W*.45,0]; fold=0
        cy,sy,cp,sp=math.cos(yaw),math.sin(yaw),math.cos(pitch),math.sin(pitch); fw=np.array([sy*cp,-sp,cy*cp]); rt=np.array([cy,0,-sy]); up=np.cross(fw,rt); up*=np.sign(up[1]+1e-9); rt,up=rt*math.cos(roll)+up*math.sin(roll),up*math.cos(roll)-rt*math.sin(roll); g=np.linspace(0,1,seg+1); lat=np.array([-.5,0,.5] if fold else [-.5,.5]); G_,X=np.meshgrid(g,lat,indexing="ij"); P=np.asarray(at,float)+G_[...,None]*L*fw+X[...,None]*W*rt-(np.abs(X)*2*fold*W)[...,None]*up-np.array([0,1.,0])*(droop*L*(G_**2.2))[...,None]
        n=up*(1-vol)+vol*(fw*.65+np.array([0,.85,0]))+X[...,None]*rt*.9; n/=np.linalg.norm(n,axis=-1,keepdims=True); cx,cy_=cell%2,cell//2; uv=np.stack([(cx+.5+X*.985)/2,(cy_+.004+G_*.985)/2],-1); w=len(lat); q=np.arange(seg)[:,None]*w+np.arange(w-1); q=q.ravel(); s.add(m,P.reshape(-1,3),n.reshape(-1,3),uv.reshape(-1,2),np.concatenate([np.stack([q,q+1,q+w],1),np.stack([q+1,q+w+1,q+w],1)]))
UP=np.array([0,1.,0]); MESH=[]    # (nombre, radio, alto, Tree)
def tall(seed,far):
    t=Tree(seed); H=t.r(12.5,17); r=t.r(.19,.31); crown=t.r(4.6,6.6); bx,bz=t.r(-.5,.5),t.r(-.5,.5); wx,wz=t.r(0,6),t.r(0,6); at=lambda y:np.array([bx*(max(y,0)/H)**2+.05*math.sin(y*.55+wx)*min(1,max(y,0)),y,bz*(max(y,0)/H)**2+.05*math.sin(y*.48+wz)*min(1,max(y,0))]); th=lambda y:r*(1-(y/H)**.95)+.02+max(0,.5-y)*.10; nf=int(t.R.integers(4,7)); a0=t.r(0,6.28); fl=[(a0+i*2*np.pi/nf+t.r(-.3,.3),t.r(.30,.85),t.r(.65,1.15)) for i in range(nf)]
    t.trunk("Bark",at,th,np.r_[-.5,-.25,-.08,.04,.14,.26,.4,.58,.8,1.05,1.35,1.7,2.1,2.6,3.2,4.,5.,6.2,7.6,9.2,11,H] if not far else [-.4,0,.3,1,3.5,7,H],22 if not far else 7,fl,.013)
    if not far:
        for a,L_,h in fl:
            d=np.array([math.cos(a),0,math.sin(a)]); k=np.array([d[2],0,-d[0]])*t.r(-.35,.35); l=t.r(.5,1.2); t.tube("Bark",[d*(r*.3)+UP*.10,d*(r+l*.30)+UP*.055+k*.2,d*(r+l*.62)+UP*.02+k*.6,d*(r+l)-UP*.14+k],[.085,.055,.015],6)
    y=1.3
    while y<crown+.6:
        a=t.r(0,6.28); d=np.array([math.sin(a),t.r(-.42,.12),math.cos(a)]); l=t.r(.12,.4) if y<1.9 or t.R.random()<.35 else t.r(.6,1.75); p=t.branch("Bark",at(y)+d*th(y)*.7,d/np.linalg.norm(d),l,t.r(.012,.026),int(t.R.integers(1,5)),far=far)
        if y>2.3 and l>.6 and t.R.random()<.55: t.bough(at(y)+d*.12,a,t.r(-.05,.45),t.r(-.6,.6),l*1.1,l*.85,3,.22,.3,2 if not far else 1,.10 if not far else 0)
        y+=t.r(.13,.34) if not far else t.r(.4,.7)
    sp=t.r(0,6.28); y=crown
    while y<H-.25:
        q=(y-crown)/(H-crown); l=np.interp(q,[0,.10,.35,1],[2.0,2.9,2.6,.55]); n=(6 if q<.7 else 5) if not far else 4; sp+=.72
        for i in range(n): k=l*t.r(.70,1.14)*(1 if not far else 1.12); t.bough(at(y+t.r(-.18,.18)),sp+i*2*np.pi/n+t.r(-.28,.28),math.radians(np.interp(q,[0,1],[17,-30])+t.r(-9,9)),t.r(-.42,.42),k,k*.86*(1 if not far else 1.15),int(t.R.integers(0,3)),t.r(.14,.30),.42,3 if not far else 1,.17 if not far else 0)
        y+=np.interp(q,[0,1],[.50,.36]) if not far else np.interp(q,[0,1],[.72,.5])
    for i in range(3): t.bough(at(H-.75),i*2.1,math.radians(-80),0,1.2,.62,i,0,.4,1,0)
    return t,r+.05,4.
def young(seed,far):
    t=Tree(seed); H=t.r(1.5,3.7); lean=np.array([t.r(-.06,.06),0,t.r(-.06,.06)]); at=lambda y:lean*y*y*.3+UP*y; t.trunk("Bark",at,lambda y:.012+.030*H/2.6*(1-y/H),np.linspace(-.2,H,9 if not far else 3),8 if not far else 4,(),.003); y=.10; sp=t.r(0,6.28)
    while y<H-.08:
        q=y/H; l=(.40*(1-q)**.85+.05)*H*(.78 if q<.08 else 1); n=(6 if q<.75 else 4) if not far else 4; sp+=.8
        for i in range(n): k=l*t.r(.72,1.15)+.10; t.bough(at(y+t.r(-.05,.05)),sp+i*2*np.pi/n+t.r(-.3,.3),math.radians(np.interp(q,[0,1],[-6,-44])+t.r(-9,9)),t.r(-.5,.5),k,k*.82,3 if q<.16 and t.R.random()<.6 else int(t.R.integers(0,3)),t.r(.12,.34),.45,3 if not far else 1,.20 if not far else 0)
        y+=(.155 if not far else .26)*(H/2.4)**.5
    for i in range(2): t.bough(at(H-.30),i*1.57,math.radians(-88),0,.48,.26,i,0,.4,1,0)
    return t,0.,H
def dead(seed,far):
    t=Tree(seed); H=t.r(4.5,9); r=t.r(.18,.30); lx,lz=t.r(-.13,.13),t.r(-.13,.13); w=t.r(0,6); at=lambda y:np.array([lx*max(y,0)+.09*math.sin(y*.8+w)*min(1,max(y,0)),y,lz*max(y,0)+.09*math.sin(y*.7+w*2)*min(1,max(y,0))]); th=lambda y:r*(1-.62*(y/H)**1.1); fl=[(i*1.35+t.r(-.3,.3),t.r(.35,.95),t.r(.6,1.0)) for i in range(5)]
    P=t.trunk("BarkDead",at,th,np.r_[-.5,-.2,0,.14,.3,.5,.8,1.2,1.7,2.3,3.,3.8,np.linspace(4.2,H-.15,4),H] if not far else [-.4,0,.4,2,H*.7,H],20 if not far else 7,fl,.016,.16,top=.42 if not far else .2); c=P.mean(0)-UP*.5; n=len(P)-1; nn=np.tile(UP,(n+2,1)); t.add("BarkDead",np.r_[P,c[None]],nn,np.r_[P[:,[0,2]],c[None][:,[0,2]]],np.stack([np.arange(n),np.arange(n)+1,np.full(n,n+1)],1)); y=1.5
    while y<H-.3:
        a=t.r(0,6.28); d=np.array([math.sin(a),t.r(-.05,.65),math.cos(a)]); d/=np.linalg.norm(d); l=t.r(.6,2.5); p=t.branch("BarkDead",at(y)+d*th(y)*.6,d,l,t.r(.028,.058),int(t.R.integers(3,8)),6,far)
        if not far and l>1.2: e=d+t.R.normal(0,.6,3); t.branch("BarkDead",p[3],e/np.linalg.norm(e),l*.6,.020,4,4)
        y+=t.r(.26,.62) if not far else .8
    return t,r+.04,H*.8
def stump(seed,far):
    t=Tree(seed); h=t.r(.35,.8); r=t.r(.24,.38); fl=[(i*1.2+t.r(-.3,.3),t.r(.35,.8),t.r(.5,.8)) for i in range(5)]; P=t.trunk("Bark",lambda y:UP*y,lambda y:r,np.r_[-.4,-.15,0,.1,.22,h*.7,h] if not far else [-.3,.1,h],22 if not far else 8,fl,.016,.14,top=.07); n=len(P)-1; c=P[:-1].mean(0)-UP*.05; t.add("WoodWorn",np.r_[P,c[None]],np.tile(UP,(n+2,1)),np.r_[P[:,[0,2]],c[None][:,[0,2]]],np.stack([np.arange(n),np.arange(n)+1,np.full(n,n+1)],1))
    if not far:
        for a,L_,_ in fl: d=np.array([math.cos(a),0,math.sin(a)]); l=t.r(.4,.9); t.tube("Bark",[d*r*.3+UP*.08,d*(r+l*.4)+UP*.05,d*(r+l)-UP*.12],[.08,.05,.015],6)
    return t,r+.04,h
def rock(seed,far):
    t=Tree(seed); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4 if not far else 2,radius=1); o=bpy.context.object; me=o.data; v=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get("co",v); v=v.reshape(-1,3).astype(float); f=np.array([p.vertices[:] for p in me.polygons]); bpy.data.objects.remove(o); st=np.array([t.r(.85,1.35),t.r(.55,.85),t.r(.85,1.35)]); n=v.copy()
    for k in range(11): d=t.R.normal(0,1,3); d/=np.linalg.norm(d); c=t.r(.62,.90); s_=v@d; v=v-np.maximum(s_-c,0)[:,None]*d*.92                       # caras partidas
    v=v*(1+(noise(n*1.6+seed,1,4)-.5)*.42+(noise(n*7+seed,1,3)-.5)*.085)[:,None]*st*.95; v[:,1]=np.maximum(v[:,1],-.32); g=np.zeros_like(v); c=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]); [np.add.at(g,f[:,i],c) for i in range(3)]; g/=np.maximum(np.linalg.norm(g,axis=1,keepdims=True),1e-9); ax=np.argmax(np.abs(c),1); vi=f.ravel(); P=v[vi]; A=np.repeat(ax,3); uv=np.where((A==0)[:,None],P[:,[2,1]],np.where((A==1)[:,None],P[:,[0,2]],P[:,[0,1]])); key=np.c_[vi,A]; _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); t.add("Rock",P[first],g[vi[first]],uv[first],inv.reshape(-1,3)); return t,-1.,.8
def build():
    global LITE
    for name,fn,seeds in(("Pino",tall,[101+i*7 for i in range(7)]),("Abeto",young,[201+i*5 for i in range(6)]),("Seco",dead,[301,304,307,310]),("Tocon",stump,[401,402,403]),("Roca",rock,[501,502,503,504,505])):
        for sd in seeds:
            for far in(False,True): LITE=far; t,r,h=fn(sd,far and name=="Roca"); LITE=False; MESH.append((f"{name}_{sd}"+("_lejos" if far else ""),r,h,t))
def sub(t,m): L=t.sub[m]; return [np.concatenate(L[i]) for i in range(4)]
if MODE=="tex": textures(); say("listo")
else:
    if MODE=="malla": reset()
    else: sc=reset()
    build(); [say(n,{m:sum(len(x) for x in L[3]) for m,L in t.sub.items()},"alto",round(h,1)) for n,r,h,t in MESH if any(k in n for k in("101","201","301","401","501"))]
    with open(HERE_+"/salida/Bosque.bin","wb") as fo:
        S=lambda x:fo.write(struct.pack("<i",len(x.encode()))+x.encode()); fo.write(struct.pack("<i",len(MESH)))
        for n,r,h,t in MESH:
            S(n); fo.write(struct.pack("<ffi",r,h,len(t.sub)))
            for m in t.sub: v,nn,uv,f=sub(t,m); S(m); fo.write(struct.pack("<ii",len(v),len(f))); [fo.write(np.asarray(a,ty).tobytes()) for a,ty in((v,"<f4"),(nn,"<f4"),(uv,"<f4"),(f,"<i4"))]
    say("malla",os.path.getsize(HERE_+"/salida/Bosque.bin")//1024,"KB")
    if MODE=="mirar":
        def pbr(name,tex,per,alpha=False,tint=None):
            m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; L=t.links.new; b=next(x for x in t.nodes if x.type=="BSDF_PRINCIPLED"); mp=t.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value=(1/per,1/per,1); u=t.nodes.new("ShaderNodeUVMap"); L(u.outputs[0],mp.inputs[0])
            def T(k,ext,d): x=t.nodes.new("ShaderNodeTexImage"); x.image=bpy.data.images.load(OUT+tex+k+ext); x.image.colorspace_settings.name="Non-Color" if d else "sRGB"; L(mp.outputs[0],x.inputs[0]); return x
            c=T("_color",".png" if alpha else ".jpg",False); L(c.outputs[0],b.inputs["Base Color"]); n=t.nodes.new("ShaderNodeNormalMap"); L(T("_normal",".jpg",True).outputs[0],n.inputs[1]); L(n.outputs[0],b.inputs["Normal"]); b.inputs["Roughness"].default_value=.85
            if alpha: g=t.nodes.new("ShaderNodeMath"); g.operation="GREATER_THAN"; g.inputs[1].default_value=.42; L(c.outputs[1],g.inputs[0]); L(g.outputs[0],b.inputs["Alpha"])
            return m
        MT=dict(Bark=pbr("b","f_bark",1.2),BarkDead=pbr("bd","f_bark",1.2),Pine=pbr("p","f_pine",1.,True),Rock=pbr("r","f_rock",1.4),WoodWorn=pbr("w","f_bark",1.2)); G=pbr("g","f_litter",2.6)
        swap=lambda a:np.asarray(a)[:,[0,2,1]]
        def show(name,x,y,rz,k=1.):
            t=next(q for q in MESH if q[0]==name)[3]
            for m in t.sub:
                v,nn,uv,f=sub(t,m); me=bpy.data.meshes.new(name); me.from_pydata(swap(v).tolist(),[],f[:,[0,2,1]].tolist()); li=np.empty(len(me.loops),np.int32); me.loops.foreach_get("vertex_index",li); me.uv_layers.new(name="UVMap").data.foreach_set("uv",uv[li].astype(np.float32).ravel()); me.polygons.foreach_set("use_smooth",np.ones(len(f),bool)); me.materials.append(MT[m]); o=bpy.data.objects.new(name,me); o.location=(x,y,0); o.rotation_euler=(0,0,rz); o.scale=(k,)*3; bpy.context.collection.objects.link(o)
        me=bpy.data.meshes.new("s"); me.from_pydata([(-40,-40,0),(40,-40,0),(40,40,0),(-40,40,0)],[],[(0,1,2,3)]); me.uv_layers.new(name="UVMap").data.foreach_set("uv",np.array([(-40,-40),(40,-40),(40,40),(-40,40)],np.float32).ravel()); me.materials.append(G); bpy.context.collection.objects.link(bpy.data.objects.new("s",me))
        show("Pino_101",-1.3,3.6,0); show("Pino_108",1.9,5.2,1); show("Abeto_201",.6,4.6,0); show("Abeto_211",-3.2,5.6,2); show("Seco_301",3.6,8,0); show("Tocon_401",1.4,2.7,0); show("Roca_501",-2.6,2.9,0,.6); show("Pino_115",-4,9,1); show("Pino_122",.2,10,2); show("Pino_129",4.5,12,2); show("Pino_136",-1.8,14,2); show("Pino_143",-7,7,0); show("Abeto_216",2.8,3.6,1,.8)
        w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.42,.48,.55,1); w.node_tree.nodes["Background"].inputs[1].default_value=.55
        l=bpy.data.lights.new("l","SPOT"); l.energy=260; l.spot_size=1.1; l.shadow_soft_size=.05; lo=bpy.data.objects.new("l",l); lo.location=(.25,-.6,1.45); lo.rotation_euler=(math.radians(88),0,0); bpy.context.collection.objects.link(lo)
        c=bpy.data.cameras.new("c"); c.lens=22; co=bpy.data.objects.new("c",c); bpy.context.collection.objects.link(co); sc.camera=co; sc.cycles.samples=40; sc.cycles.transparent_max_bounces=48; sc.render.resolution_x,sc.render.resolution_y=1280,720
        for k,(a,e) in enumerate((((0,-.8,1.6),(86,0,0)),((0,-3,1.6),(108,0,0)),((-.3,1.2,1.5),(55,0,0)))): co.location=a; co.rotation_euler=[math.radians(q) for q in e]; sc.render.filepath=HERE_+f"/../../BuildLogs/bosque_blender_{k}.png"; bpy.ops.render.render(write_still=True)
        say("láminas")
