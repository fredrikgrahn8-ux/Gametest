"""Where the joints of today's body are, for make_person.py: body_bones.py -- body.gltf out.json"""
import bpy,json,os,sys
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from tool_paths import allowed  # noqa: E402
BODY,OUT=(allowed(p) for p in sys.argv[sys.argv.index("--")+1:][:2])
bpy.ops.import_scene.gltf(filepath=BODY)
arm=[o for o in bpy.data.objects if o.type=="ARMATURE"][0]
out={}
for b in arm.data.bones:
    h=arm.matrix_world@b.head_local; out[b.name]=[round(x,4) for x in h]
zs=[]
for o in bpy.data.objects:
    if o.type=="MESH":
        vs=[o.matrix_world@v.co for v in o.data.vertices]; o.data.calc_loop_triangles()
        print("MESH",o.name,len(o.data.loop_triangles),[round(min(v[i] for v in vs),3) for i in range(3)],[round(max(v[i] for v in vs),3) for i in range(3)])
json.dump(out,open(OUT,"w"))
for k,v in out.items(): print(k,v)
