import bpy, json, sys, mathutils
out = {}
def bbox(objs):
    lo = mathutils.Vector((1e9,)*3); hi = -lo
    for o in objs:
        if o.type != 'MESH': continue
        for c in o.bound_box:
            w = o.matrix_world @ mathutils.Vector(c)
            lo = mathutils.Vector(map(min, lo, w)); hi = mathutils.Vector(map(max, hi, w))
    return [round(x,3) for x in lo], [round(x,3) for x in hi]
for c in bpy.data.collections:
    objs = list(c.all_objects)
    meshes = [o for o in objs if o.type=='MESH']
    vis = [o for o in meshes if '_COL' not in o.name]
    verts = sum(len(o.data.vertices) for o in vis)
    mats = sorted({s.material.name for o in vis for s in o.material_slots if s.material})
    lo, hi = bbox(vis) if vis else ([0,0,0],[0,0,0])
    out[c.name] = {"objs": len(objs), "vis": len(vis), "col": len(meshes)-len(vis), "verts": verts, "lo": lo, "hi": hi, "mats": mats, "types": sorted({o.type for o in objs})}
json.dump(out, open(sys.argv[-1], "w"), indent=1)
