"""The skin of the head and the hands: middle age with some of the older skin in it, a form made of its dark and light, and nothing kept of the rest of the body.
  skin.py -- people.json who person.blend skins-folder out-folder"""
import bpy,sys,os,json,numpy as np
a=sys.argv[sys.argv.index("--")+1:]
spec=json.load(open(a[0]))[a[1]]; OLD=0.45
bpy.ops.wm.open_mainfile(filepath=a[2])
def load(p):
    i=bpy.data.images.load(p); w,h=i.size; x=np.empty(w*h*4,np.float32); i.pixels.foreach_get(x); return x.reshape(h,w,4)[:,:,:3]
def save(x,p,data=False):
    h,w=x.shape[:2]; i=bpy.data.images.new("o",w,h,alpha=False,float_buffer=False); i.colorspace_settings.name="Non-Color" if data else "sRGB"
    i.pixels.foreach_set(np.concatenate([x,np.ones((h,w,1),np.float32)],2).astype(np.float32).ravel()); i.filepath_raw=p; i.file_format="PNG"; i.save()
young=load(os.path.join(a[3],spec["skin"])); old=load(os.path.join(a[3],spec["skin"].replace("middleage_","old_")))
x=young*(1-OLD)+old*OLD; n=x.shape[0]
mask=np.zeros((n,n),np.float32)
for part in ("Head","Hands"):
    me=bpy.data.objects[part].data; uv=np.array([l.uv[:] for l in me.uv_layers.active.data])*n; me.calc_loop_triangles()
    for t in me.loop_triangles:
        p=uv[list(t.loops)]; x0,y0=np.maximum(np.floor(p.min(0)).astype(int),0); x1,y1=np.minimum(np.ceil(p.max(0)).astype(int)+1,n)
        gx,gy=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5); s=[]
        for i in range(3):
            q,r=p[i],p[(i+1)%3]; s.append((r[0]-q[0])*(gy-q[1])-(r[1]-q[1])*(gx-q[0]))
        s=np.array(s); mask[y0:y1,x0:x1][(s>=-1).all(0)|(s<=1).all(0)]=1
def blur(v,r):
    for ax in (0,1):
        c=np.cumsum(np.concatenate([np.take(v,range(-r-1,0),ax),v,np.take(v,range(0,r),ax)],ax),ax,dtype=np.float64); k=2*r+1
        v=(np.take(c,range(k,c.shape[ax]),ax)-np.take(c,range(0,c.shape[ax]-k),ax))/k
    return v.astype(np.float32)
near=blur(mask,8)>0.001
base=(x*mask[:,:,None]).sum((0,1))/mask.sum()
fill=np.stack([blur(x[:,:,c]*mask,8) for c in range(3)],2)/np.maximum(blur(mask,8),1e-4)[:,:,None]
out=np.where((mask>0)[:,:,None],x,np.where(near[:,:,None],fill,base))
save(out,os.path.join(a[4],f"skin_{a[1]}.png"))
grey=(out@np.array([.3,.59,.11],np.float32)); fine=blur(grey,1)-blur(blur(grey,9),9)   # pores and folds, and not the light in the photograph
gy,gx=np.gradient(fine*9.0); nm=np.stack([-gx,-gy,np.ones_like(gx)],2); nm/=np.linalg.norm(nm,axis=2,keepdims=True)
save(nm*.5+.5,os.path.join(a[4],f"skin_{a[1]}_normal.png"),True)
print("SKIN",a[1],"used share",mask.mean())
