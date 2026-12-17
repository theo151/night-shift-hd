# Background Blender: splits the Neo City kit into one FBX per building (origin at the base centre, metres, Y up),
# and converts the facet64 / rigged GLB characters to FBX for Unity's importer.
import bpy, sys, os, json, re, mathutils
P = r"E:\Night Shift V3 Project"
ROOT = P + r"\NightShiftHD\NightShiftHD\Assets\ThirdParty"
report = {}
def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def bbox(objs):
    lo = mathutils.Vector((1e9,) * 3); hi = -lo
    for o in objs:
        if o.type != 'MESH': continue
        for c in o.bound_box:
            w = o.matrix_world @ mathutils.Vector(c); lo = mathutils.Vector(map(min, lo, w)); hi = mathutils.Vector(map(max, hi, w))
    return lo, hi
what = sys.argv[sys.argv.index("--") + 1]
if what == "nec":
    clear()
    bpy.ops.import_scene.fbx(filepath=P + r"\_pipeline\neocity\kb3d_neocity-native.fbx", use_custom_normals=True, use_image_search=False)
    objs = [o for o in bpy.context.scene.objects]
    report["all"] = [(o.name, o.type, o.parent.name if o.parent else None) for o in objs]
    groups = {}
    for o in objs:
        if o.type != 'MESH': continue
        m = re.match(r'(KB3D_NEC_Bldg[A-Z]+_[A-Z])', o.name)
        if m: groups.setdefault(m.group(1), []).append(o)
    out = ROOT + r"\KB3D\NEC"; os.makedirs(out, exist_ok=True)
    for g, members in groups.items():
        # unparent (keep transforms) so each building moves on its own
        for o in members:
            if o.parent:
                mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
        lo, hi = bbox(members); off = mathutils.Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
        for o in members: o.location -= off
        bpy.ops.object.select_all(action='DESELECT')
        for o in members: o.select_set(True)
        path = os.path.join(out, g.replace("KB3D_", "") + ".fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                                 axis_forward='-Z', axis_up='Y', object_types={'MESH'}, mesh_smooth_type='FACE', path_mode='STRIP', bake_space_transform=True)
        for o in members: o.location += off
        mats = sorted({s.material.name for o in members for s in o.material_slots if s.material})
        report[g] = {"size": [round(x, 2) for x in (hi - lo)], "parts": [o.name for o in members], "verts": sum(len(o.data.vertices) for o in members), "mats": mats}
if what == "glb":
    jobs = [(P + r"\_pipeline\glb\sci-fi-computer-terminal.glb", ROOT + r"\Facet64\SciFiTerminal.fbx"),
            (P + r"\_pipeline\glb\mechanic-robot.glb", ROOT + r"\Facet64\MechanicRobot.fbx"),
            (P + r"\Assets\Characters\android-rigged.glb", ROOT + r"\Characters\AndroidRigged.fbx"),
            (P + r"\Assets\Characters\cyborg-rigged.glb", ROOT + r"\Characters\CyborgRigged.fbx")]
    for src, dst in jobs:
        clear(); os.makedirs(os.path.dirname(dst), exist_ok=True)
        bpy.ops.import_scene.gltf(filepath=src)
        objs = list(bpy.context.scene.objects); lo, hi = bbox(objs)
        acts = [a.name for a in bpy.data.actions]
        arm = [o for o in objs if o.type == 'ARMATURE']
        bpy.ops.object.select_all(action='SELECT')
        bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                                 object_types={'MESH', 'ARMATURE', 'EMPTY'}, add_leaf_bones=False, bake_anim=bool(acts), bake_anim_use_all_actions=True,
                                 bake_anim_use_nla_strips=False, path_mode='COPY', embed_textures=True, mesh_smooth_type='FACE')
        report[os.path.basename(dst)] = {"size": [round(x, 2) for x in (hi - lo)], "actions": acts, "armature": [a.name for a in arm],
                                         "bones": [b.name for b in arm[0].data.bones][:80] if arm else [], "meshes": len([o for o in objs if o.type == 'MESH'])}
json.dump(report, open(P + r"\_pipeline\export_" + what + ".json", "w"), indent=1)
print("DONE", what)
