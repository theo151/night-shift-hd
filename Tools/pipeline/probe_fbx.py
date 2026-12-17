import bpy, sys, json
f = sys.argv[sys.argv.index("--") + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=f)
out = []
for o in bpy.data.objects:
    out.append((o.name, o.type, [round(x,3) for x in o.dimensions], [round(x,3) for x in o.rotation_euler], o.parent.name if o.parent else None))
lo=[1e9]*3; hi=[-1e9]*3
import mathutils
for o in bpy.data.objects:
    if o.type!='MESH': continue
    for c in o.bound_box:
        w=o.matrix_world@mathutils.Vector(c)
        lo=[min(a,b) for a,b in zip(lo,w)]; hi=[max(a,b) for a,b in zip(hi,w)]
open(f + ".probe.json", "w").write(json.dumps({"objs": out[:20], "lo": lo, "hi": hi}))
