"""Esculpir con campos de distancias (la misma clase que usa cerdo.py): se suman formas suaves y sale una malla."""
import bpy,openvdb,numpy as np
from mathutils import Matrix
class Field:
    def __init__(s,lo,hi,h): s.lo=np.array(lo,float); s.h=h; s.n=np.ceil((np.array(hi)-lo)/h).astype(int)+1; s.D=np.full(s.n,.2,np.float32)
    def win(s,lo,hi):
        a=np.clip(np.floor((np.asarray(lo)-s.lo)/s.h).astype(int),0,s.n); b=np.clip(np.ceil((np.asarray(hi)-s.lo)/s.h).astype(int)+1,0,s.n)
        g=[(np.arange(a[i],b[i])*s.h+s.lo[i]).astype(np.float32).reshape([-1 if j==i else 1 for j in range(3)]) for i in range(3)]; return tuple(slice(a[i],b[i]) for i in range(3)),g
    def put(s,w,d,k,cut=False):
        c=s.D[w]
        if not c.size: return
        d=-d if cut else d; q=-1 if cut else 1; x=q*c; y=q*d; h=np.clip(.5+.5*(y-x)/k,0,1); s.D[w]=q*(y+(x-y)*h-k*h*(1-h))
    def cone(s,a,b,ra,rb=None,k=.02,cut=False,flat=1.):
        a=np.asarray(a,float); b=np.asarray(b,float); rb=ra if rb is None else rb; m=max(ra,rb)+k*1.5+.012; w,(X,Y,Z)=s.win(np.minimum(a,b)-m,np.maximum(a,b)+m); d=b-a; L=max(d@d,1e-12)
        t=np.clip(((X-a[0])*d[0]+(Y-a[1])*d[1]+(Z-a[2])*d[2])/L,0,1); s.put(w,np.sqrt((X-a[0]-d[0]*t)**2+(Y-a[1]-d[1]*t)**2+((Z-a[2]-d[2]*t)/flat)**2)-(ra+(rb-ra)*t),k,cut); return s
    def ell(s,c,r,k=.02,cut=False,rot=None):
        c=np.asarray(c,float); r=np.asarray(r,float); m=(max(r) if rot is not None else r)+k*1.5+.012; w,(X,Y,Z)=s.win(c-m,c+m); X=X-c[0];Y=Y-c[1];Z=Z-c[2]
        if rot is not None: M=np.array(Matrix(rot.to_matrix()) if hasattr(rot,"to_matrix") else rot).T; X,Y,Z=(M[i,0]*X+M[i,1]*Y+M[i,2]*Z for i in range(3))
        k0=np.sqrt((X/r[0])**2+(Y/r[1])**2+(Z/r[2])**2)+1e-6; k1=np.sqrt((X/r[0]**2)**2+(Y/r[1]**2)**2+(Z/r[2]**2)**2)+1e-6; s.put(w,k0*(k0-1)/k1,k,cut); return s
    def path(s,p,r,k=.01,cut=False,flat=1.):
        r=np.broadcast_to(r,len(p)); [s.cone(p[i],p[i+1],r[i],r[i+1],k,cut,flat) for i in range(len(p)-1)]; return s
    def at(s,p,D=None):
        D=s.D if D is None else D; q=np.clip((np.asarray(p)-s.lo)/s.h,0,s.n-1.001); i=q.astype(int); f=q-i; o=0
        for a in(0,1):
            for b in(0,1):
                for c in(0,1): o=o+D[i[:,0]+a,i[:,1]+b,i[:,2]+c]*(f[:,0] if a else 1-f[:,0])*(f[:,1] if b else 1-f[:,1])*(f[:,2] if c else 1-f[:,2])
        return o
    def grad(s,p,D=None): e=s.h; g=np.stack([s.at(p+np.eye(3)[i]*e,D)-s.at(p-np.eye(3)[i]*e,D) for i in range(3)],1); return g/np.maximum(np.linalg.norm(g,axis=1),1e-9)[:,None]
    def mesh(s,name,D=None,smooth=1):
        D=s.D if D is None else D; g=openvdb.FloatGrid(); g.background=.05; g.copyFromArray(np.clip(D,-.05,.05).astype(np.float32)); p,q=g.convertToQuads(isovalue=0.); v=p*s.h+s.lo; q=q.astype(int); a,b,c=v[q[:,0]],v[q[:,1]],v[q[:,2]]
        if ((np.cross(b-a,c-a)*s.grad(a,D)).sum(1)).mean()<0: q=q[:,::-1]
        me=bpy.data.meshes.new(name); me.from_pydata(v.tolist(),[],q.tolist()); me.polygons.foreach_set("use_smooth",np.ones(len(q),bool)); o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active=o
        if smooth: m=o.modifiers.new("s","SMOOTH"); m.factor=.5; m.iterations=smooth; n=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=n
        return o
LAT=np.random.default_rng(3).random((32,32,32))
def noise(p,sc,oct_=4):
    o=0;a=.5;t=0; p=np.asarray(p,float)
    for k in range(oct_):
        q=p*sc*2**k+k*7.3; i=np.floor(q).astype(int); f=q-i; f=f*f*(3-2*f); s_=0
        for x in(0,1):
            for y in(0,1):
                for z in(0,1): s_=s_+LAT[(i[:,0]+x)%32,(i[:,1]+y)%32,(i[:,2]+z)%32]*(f[:,0] if x else 1-f[:,0])*(f[:,1] if y else 1-f[:,1])*(f[:,2] if z else 1-f[:,2])
        o=o+a*s_; t+=a; a*=.5
    return o/t
