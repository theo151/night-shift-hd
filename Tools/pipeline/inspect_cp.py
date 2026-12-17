import bpy, json, sys, mathutils
out={}
for o in bpy.data.objects:
    if o.parent is not None or o.type not in ('MESH','EMPTY'): continue
    objs=[o]+list(o.children_recursive)
    ms=[x for x in objs if x.type=='MESH']
    if not ms: continue
    lo=mathutils.Vector((1e9,)*3); hi=-lo
    for x in ms:
        for c in x.bound_box:
            w=x.matrix_world@mathutils.Vector(c); lo=mathutils.Vector(map(min,lo,w)); hi=mathutils.Vector(map(max,hi,w))
    out[o.name]={"n":len(ms),"v":sum(len(x.data.vertices) for x in ms),"size":[round(a-b,2) for a,b in zip(hi,lo)],"lo":[round(a,1) for a in lo],"mats":sorted({s.material.name for x in ms for s in x.material_slots if s.material})[:12]}
out["_scale"]=bpy.context.scene.unit_settings.scale_length
out["_mats"]={m.name:[n.image.filepath for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image] for m in bpy.data.materials if m.use_nodes}
json.dump(out,open(sys.argv[-1],"w"),indent=1)
