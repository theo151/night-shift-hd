# Convert the existing GLB models (cab, wheel, traffic, characters) to NSM for the Unity game.
import bpy, os, json, time, sys
A = os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets")
exec(open(os.path.join(A, "nsm.py")).read())
T0 = time.time(); res = {}
os.makedirs(os.path.join(A, "nsm"), exist_ok=True)
for name in ["cab", "wheel", "traffic", "chars"]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(A, name + ".glb"))
    w = Writer(); roots = [o for o in bpy.data.objects if o.parent is None]
    for r in roots:
        if r.type == 'ARMATURE': w.add_rig(r, -1)
        else: w.add_tree(r)
    arms = [o for o in bpy.data.objects if o.type == 'ARMATURE']
    if arms:
        acts = [a for a in bpy.data.actions if any('pose.bones' in fc.data_path for fc in getattr(a, 'fcurves', []))] or list(bpy.data.actions)
        try: w.clips_from(arms[0], acts)
        except Exception as e: res[name + "_cliperr"] = repr(e)
    res[name] = w.save(os.path.join(A, "nsm", name + ".nsm"), imgdir=os.path.join(A, "nsm", "tex"))
    res[name]["roots"] = [w.nodes[i]["name"] for i in w.roots][:40]
res["t"] = time.time() - T0
print("NSRESULT " + json.dumps(res))
# EXPMARK1
