"""What the holds need of a body, measured on its form as it stands at rest: fit.py -- <person.blend | body.gltf> out.json"""
import bpy,sys,json,numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
a=sys.argv[sys.argv.index("--")+1:]
if a[0].endswith("blend"): bpy.ops.wm.open_mainfile(filepath=a[0])
else:
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.gltf(filepath=a[0])
arm=[o for o in bpy.data.objects if o.type=="ARMATURE"][0]; dg=bpy.context.evaluated_depsgraph_get()
def tree(names):
    v=[];f=[]
    for o in bpy.data.objects:
        if o.type!="MESH" or not any(o.name.startswith(n) for n in names): continue
        e=o.evaluated_get(dg); m=e.to_mesh(); n=len(v); v+=[e.matrix_world@x.co for x in m.vertices]; f+=[[n+i for i in p.vertices] for p in m.polygons]
    return BVHTree.FromPolygons(v,f),v,f
def outside(t,v,f):
    # Only what is seen from without: the mouth has an inside.
    keep=[]
    for q in f:
        p=[Vector(v[i]) for i in q]; c=sum(p,Vector())/len(p); n=(p[1]-p[0]).cross(p[2]-p[0]).normalized()
        if not t.ray_cast(c+n*1e-4,n,.12)[0]: keep.append(q)
    return BVHTree.FromPolygons(v,keep)
everything=tree(["Head","Hands","SuperHero"]); skin=everything[0]; outer=outside(*everything); suit=tree(["Undersuit","SuperHero"])[0]
j={b.name.lower():arm.matrix_world@b.head for b in arm.pose.bones}
def g(v): return [round(v.x,4),round(v.z,4),round(-v.y,4)]          # Godot's directions
# The right hand, by Godot's profile: y to the fingers, z out of the palm (down here), x to the thumb (ahead).
w=j["hand_r"]; H=lambda p:w+Vector((-p[1],-p[0],-p[2])); down=Vector((0,0,-1)); out={}
scale=(j["middle_01_r"]-w).length/0.1161
P=[(-.02,.105),(.02,.105),(.002,.098),(-.02,.07),(.015,.065),(0,.045)]
def depth(x,y):
    h=skin.ray_cast(H((x,y,.08)),-down,.12); return .08-h[3] if h[0] else None
out["skin"]=[[round(x,4),round(y*scale,4),round(depth(x,y*scale) or 0,4)] for x,y in P]
R=[]
for f in ("thumb","index","middle","ring","pinky"):
    d=[]
    for i in (1,2,3):
        p,q=j[f"{f}_0{i}_r"],j[f"{f}_0{i+1}"+("_leaf" if i==3 else "")+"_r"]
        for t in (.4,.6,.8):
            # To the finger's inside, square to it.
            along=(q-p).normalized(); side=(down-down.dot(along)*along).normalized()
            if f=="thumb": side=(Vector((-.5,.5,-1))-Vector((-.5,.5,-1)).dot(along)*along).normalized()
            h=skin.ray_cast(p.lerp(q,t),side,.05)
            if h[0] and (i>1 or f!="thumb"): d.append(h[3])
    R.append(round(float(np.median(d)),4))
out["radii"]=R
head=j["head"]
if "eye_r" in j: e=j["eye_r"]
else: e=None
ey=[o for o in bpy.data.objects if o.name.startswith("Eyes")][0].evaluated_get(dg); vs=np.array([(ey.matrix_world@v.co)[:] for v in ey.to_mesh().vertices]); vs=vs[vs[:,0]<0]
eye=Vector(((vs[:,0].min()+vs[:,0].max())/2,vs[:,1].min(),(vs[:,2].min()+vs[:,2].max())/2)); out["eye"]=g(eye-head)
T=np.array([-.034,.1,.095]); D=np.array(out["eye"])-T
C=[(-.012,.05,.04),(-.008,.065,0),(-.008,.02,-.01),(-.028,.07,.045),(-.016,.055,.06),(-.028,.065,.065),(-.016,.02,.055),(-.016,.01,.075),(-.02,.04,.085),(-.07,.066,-.003)]
ch=[]
for c in C:
    m=np.array(c)+D; q=head+Vector((m[0],-m[2],m[1])); co,no,i,d=outer.find_nearest(q); inside=(co-q).dot(no)>0; ch.append([*m.round(4).tolist(),round(d if inside else -d,4)])
out["cheek"]=ch
sh=j["upperarm_r"]; k=(-sh.x)/.212
def front(x,z): h=suit.ray_cast(Vector((x,-1,z)),Vector((0,1,0))); return round(-h[0].y,4) if h[0] else None
out["front"]=[[y,front(-.13*k,sh.z-1.4555+y)] for y in (1.40,1.445,1.47,1.5)]; out["shoulder"]=g(sh); out["aside"]=round(k,3)
n=suit.ray_cast(Vector((-.13*k,-1,sh.z-1.4555+1.47)),Vector((0,1,0)))[1]; out["slope"]=g(n)
json.dump(out,open(a[1],"w"),indent=1); print("FIT",json.dumps(out))
