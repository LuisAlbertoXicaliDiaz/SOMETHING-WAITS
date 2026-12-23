import struct,numpy as np
def rest(path):
    b=open(path,"rb").read(); o=0
    def rd(f):
        nonlocal o; r=struct.unpack_from("<"+f,b,o); o+=struct.calcsize("<"+f); return r if len(r)>1 else r[0]
    def st():
        nonlocal o; n=0;s=0
        while True:
            c=b[o]; o+=1; n|=(c&127)<<s; s+=7
            if c<128: break
        r=b[o:o+n].decode(); o+=n; return r
    def arr(t,n,w):
        nonlocal o; a=np.frombuffer(b,t,n*w,o).reshape(-1,w); o+=a.nbytes; return a
    out=[]
    for _ in range(rd("i")):
        d=dict(name=st(),skin=rd("?")); d["v"]=arr("<f4",rd("i"),3).astype(float); n=rd("i"); d["bones"]=[]; d["parent"]=[]; J=[]
        for _ in range(n): d["bones"].append(st()); d["parent"].append(rd("i")); J.append(rd("3f"))
        d["joint"]=np.array(J)
        if d["skin"]:
            d["bind"]=arr("<f4",n,3).astype(float); w=np.frombuffer(b,np.dtype([("i","<i4",4),("w","<f4",4)]),len(d["v"]),o); o+=w.nbytes; d["wi"]=w["i"].copy(); d["ww"]=w["w"].astype(float)
        out.append(d)
    return out
def posed(path):
    b=open(path,"rb").read(); o=4; out=[]
    for _ in range(struct.unpack_from("<i",b,0)[0]):
        n,hu,hc=struct.unpack_from("<i??",b,o); o+=6; v=np.frombuffer(b,"<f4",n*3,o).reshape(-1,3).astype(float); o+=n*12+(n*8 if hu else 0)+(n*16 if hc else 0); m=struct.unpack_from("<i",b,o)[0]; o+=4
        for _ in range(m): k=struct.unpack_from("<i",b,o)[0]; o+=4+4*k
        out.append(v)
    return out
def fit(d,p):
    """Matrices de cada hueso (3x4) que llevan la malla en reposo a la postura del volcado."""
    n=len(d["bones"]); M=np.zeros((n,3,4)); M[:,:3,:3]=np.eye(3); V=np.c_[d["v"],np.ones(len(d["v"]))]; ok=np.zeros(n,bool)
    for j in range(n):
        s=(d["wi"][:,0]==j)&(d["ww"][:,0]>.97)
        if s.sum()<12: s=(d["wi"][:,0]==j)&(d["ww"][:,0]>.8)
        if s.sum()<8: continue
        a,q=d["v"][s],p[s]; ca,cq=a.mean(0),q.mean(0); u,_,vt=np.linalg.svd((a-ca).T@(q-cq)); R=(vt.T*[1,1,np.sign(np.linalg.det(vt.T@u.T))])@u.T; M[j]=np.c_[R,cq-R@ca]; ok[j]=True
    return M,ok
def skin(M,wi,ww,v): B=np.einsum("nk,nkij->nij",ww,M[wi]); return np.einsum("nij,nj->ni",B[:,:,:3],v)+B[:,:,3]
