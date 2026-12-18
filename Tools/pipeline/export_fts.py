"""Run in background Blender from the Unity project. The source file is never saved."""
import bpy, mathutils, json
from pathlib import Path
src=next(Path('../../Assets/Models').glob('*Slums*/*.blend')).resolve()
out=Path('Assets/ThirdParty/KB3D/FTS').resolve()
out.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(src),load_ui=False,use_scripts=False)
keys=['FruitShop','WorkshopRestaurant','MechanicShop']
def parts(k):
    return [o for o in bpy.data.objects if k in o.name and o.type=='MESH']
mats=sorted(set(m.name for k in keys for o in parts(k) for m in o.data.materials if m))
(out/'slots.json').write_text(json.dumps(mats))
for k in keys:
    objs=parts(k)
    pts=[o.matrix_world@mathutils.Vector(p) for o in objs for p in o.bound_box]
    offset=mathutils.Vector([(min(v)+max(v))/2 if i<2 else min(v) for i,v in enumerate(zip(*pts))])
    for o in objs:
        o.modifiers.clear()
        matrix=o.matrix_world.copy()
        o.parent=None
        o.matrix_world=matrix
        o.location-=offset
        o.hide_set(False)
        o.hide_viewport=False
        if o.data.uv_layers.active:
            o.data.uv_layers.active.name='UVMap'
    for level,ratio in [('Close',.24),('Far',.043)]:
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs:
            o.select_set(True)
            o.modifiers.clear()
            if len(o.data.polygons)>160:
                mod=o.modifiers.new('Reduce','DECIMATE')
                mod.ratio=max(ratio, min(1,110/len(o.data.polygons)))
        bpy.ops.export_scene.fbx(filepath=str(out/(k+level+'.fbx')),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
        print(k,level,flush=True)
