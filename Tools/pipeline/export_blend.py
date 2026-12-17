# Background Blender: renders the FUI kit to white-on-transparent sprites and exports every prop collection to FBX.
import bpy, sys, os, json, shutil, mathutils
ROOT = r"E:\Night Shift V3 Project\NightShiftHD\NightShiftHD\Assets"
FUI_OUT = ROOT + r"\Resources\UI\FUI"
KIT_OUT = ROOT + r"\ThirdParty\KB3D"
os.makedirs(FUI_OUT, exist_ok=True); os.makedirs(KIT_OUT + r"\Textures", exist_ok=True)
what = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "all"
report = {}
scene = bpy.context.scene

def vis_meshes(col):
    return [o for o in col.all_objects if o.type == 'MESH' and '_COL' not in o.name]

def bbox(objs):
    lo = mathutils.Vector((1e9,) * 3); hi = -lo
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ mathutils.Vector(c); lo = mathutils.Vector(map(min, lo, w)); hi = mathutils.Vector(map(max, hi, w))
    return lo, hi

def hide_all():
    for o in bpy.data.objects: o.hide_render = True

if what in ("all", "fui"):
    # white emission so the game can tint each element in its own palette; bloom is added in the UI
    white = bpy.data.materials.new("FUI_White"); white.use_nodes = True
    nt = white.node_tree; nt.nodes.clear()
    em = nt.nodes.new("ShaderNodeEmission"); em.inputs[0].default_value = (1, 1, 1, 1); em.inputs[1].default_value = 1
    out = nt.nodes.new("ShaderNodeOutputMaterial"); nt.links.new(em.outputs[0], out.inputs[0])
    scene.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else scene.render.engine
    scene.render.film_transparent = True
    scene.view_settings.view_transform = 'Standard'; scene.view_settings.look = 'None'
    scene.render.image_settings.file_format = 'PNG'; scene.render.image_settings.color_mode = 'RGBA'
    try: scene.eevee.taa_render_samples = 16
    except Exception: pass
    if scene.world: scene.world.color = (0, 0, 0)
    cam_data = bpy.data.cameras.new("FUICam"); cam_data.type = 'ORTHO'
    cam = bpy.data.objects.new("FUICam", cam_data); scene.collection.objects.link(cam); scene.camera = cam
    for col in bpy.data.collections:
        if not col.name.startswith("KB3D_FUI_"): continue
        objs = vis_meshes(col)
        if not objs: continue
        hide_all()
        for o in objs:
            o.hide_render = False
            for s in o.material_slots: s.material = white
            if not o.material_slots: o.data.materials.append(white)
        lo, hi = bbox(objs); c = (lo + hi) / 2; w, h = hi.x - lo.x, hi.y - lo.y
        w = max(w, .002); h = max(h, .002)
        long_px = 2048 if ("Map" in col.name or "Grid" in col.name or "Topographic" in col.name or "Graph" in col.name) else (512 if "Icon" in col.name else 1024)
        pad = 1.06
        if w >= h: rx, ry = long_px, max(8, int(round(long_px * h / w)))
        else: ry, rx = long_px, max(8, int(round(long_px * w / h)))
        scene.render.resolution_x, scene.render.resolution_y = rx, ry; scene.render.resolution_percentage = 100
        cam_data.ortho_scale = max(w, h) * pad
        cam.location = (c.x, c.y, hi.z + 1); cam.rotation_euler = (0, 0, 0)
        cam_data.clip_start = .001; cam_data.clip_end = 10
        name = col.name.replace("KB3D_FUI_", "")
        scene.render.filepath = os.path.join(FUI_OUT, name + ".png")
        bpy.ops.render.render(write_still=True)
        report[name] = [rx, ry, round(w, 4), round(h, 4)]

if what in ("all", "props"):
    tex_done = set()
    for col in bpy.data.collections:
        if not (col.name.startswith("KB3D_MTM_") or col.name.startswith("KB3D_CBD_")): continue
        objs = vis_meshes(col)
        if not objs: continue
        bpy.ops.object.select_all(action='DESELECT')
        lo, hi = bbox(objs); off = mathutils.Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
        roots = {o if o.parent is None else o.parent for o in objs}
        roots = {r for r in roots if r.parent is None} | {o for o in objs if o.parent is None}
        for r in roots: r.location -= off
        for o in objs: o.hide_set(False); o.select_set(True)
        kit = "MTM" if "_MTM_" in col.name else "CBD"
        dst = os.path.join(KIT_OUT, kit); os.makedirs(dst, exist_ok=True)
        path = os.path.join(dst, col.name.replace("KB3D_", "") + ".fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                                 axis_forward='-Z', axis_up='Y', object_types={'MESH', 'EMPTY'}, use_mesh_modifiers=True,
                                 mesh_smooth_type='FACE', path_mode='STRIP', embed_textures=False, bake_space_transform=True)
        for r in roots: r.location += off
        mats = sorted({s.material.name for o in objs for s in o.material_slots if s.material})
        for m in [bpy.data.materials[n] for n in mats]:
            if not m.use_nodes: continue
            for n in m.node_tree.nodes:
                if n.type == 'TEX_IMAGE' and n.image and n.image.filepath:
                    src = bpy.path.abspath(n.image.filepath)
                    if src.lower().endswith('.exr') or src in tex_done or not os.path.exists(src): continue
                    shutil.copy2(src, os.path.join(KIT_OUT, "Textures", os.path.basename(src))); tex_done.add(src)
        report[col.name] = {"fbx": path, "size": [round(x, 2) for x in (hi - lo)], "mats": mats}
json.dump(report, open(os.path.join(r"E:\Night Shift V3 Project\_pipeline", "export_" + what + ".json"), "w"), indent=1)
print("DONE", len(report))
