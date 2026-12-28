"""Saca los volantes de las partes Bomba y Panel de salida/Achique.bin a partes propias, con el origen en su eje, para que giren. Lo llama achique.py al final;
suelto: python volantes.py. Repetirlo no hace nada."""
import os,struct,numpy as np
def split(path):
    b=open(path,"rb").read(); o=0; P={}
    def rd(n): nonlocal o; o+=n; return b[o-n:o]
    for _ in range(struct.unpack("<i",rd(4))[0]):
        name=rd(struct.unpack("<i",rd(4))[0]).decode(); n,t=struct.unpack("<ii",rd(8)); P[name]=[np.frombuffer(rd(4*n*k),"<f4").reshape(n,k) for k in(3,3,2)]+[np.frombuffer(rd(12*t),"<i4").reshape(t,3)]
    if "Volante" in P: return
    def part(v,n,u,f): used,inv=np.unique(f,return_inverse=True); return [v[used],n[used],u[used],inv.reshape(-1,3)]
    for src,dst,c,r,z in(("Bomba","Volante",(.27,1.57,-.76),.26,(-.80,-.70)),("Panel","VolanteCuadro",(-.03,.72,-.35),.16,(-.39,-.29))):   # ejes de Unity
        v,n,u,f=P[src]; q=(np.hypot(v[:,0]-c[0],v[:,1]-c[1])<r)&(v[:,2]>z[0])&(v[:,2]<z[1]); w=q[f].all(1); P[src]=part(v,n,u,f[~w]); v,n,u,f=part(v,n,u,f[w]); P[dst]=[v-np.array(c,"f4"),n,u,f]; print(dst,len(f),"triángulos",P[dst][0].min(0).round(3),P[dst][0].max(0).round(3))
    with open(path,"wb") as fo:
        fo.write(struct.pack("<i",len(P)))
        for name,(v,n,u,f) in P.items(): e=name.encode(); fo.write(struct.pack("<i",len(e))+e+struct.pack("<ii",len(v),len(f))); [fo.write(np.asarray(a,t).tobytes()) for a,t in((v,"<f4"),(n,"<f4"),(u,"<f4"),(f,"<i4"))]
if __name__=="__main__": split(os.path.dirname(os.path.abspath(__file__))+"/salida/Achique.bin")
