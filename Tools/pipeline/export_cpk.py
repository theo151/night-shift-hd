# Background Blender: splits the KitBash3D Cyberpunk Mini Kit into one FBX per building (modular towers per section),
# origin at the base centre of the whole building, and records each material's texture wiring for Unity.
import bpy, json, os, re, shutil, mathutils
P = r"E:\Night Shift V3 Project"
OUT = P + r"\NightShiftHD\NightShiftHD\Assets\ThirdParty\KB3D\CPK"; TEX = OUT + r"\Tex"
os.makedirs(TEX, exist_ok=True)
def bbox(objs):
    lo = mathutils.Vector((1e9,) * 3); hi = -lo
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ mathutils.Vector(c); lo = mathutils.Vector(map(min, lo, w)); hi = mathutils.Vector(map(max, hi, w))
    return lo, hi
prefixes = ["TowerC", "TowerF", "M_Bldg_B", "BldgLG_E", "BldgM_D", "BldgS_B", "XL_Bldg_C", "L_Bldg_H", "MidRiseG", "Tower_02", "Tower_03", "Tower_08"]
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
for o in meshes:
    if o.parent:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
groups = {}
for o in meshes:
    p = next((p for p in prefixes if o.name.startswith(p + "_")), None)
    if p: groups.setdefault(p, []).append(o)
report = {"buildings": {}, "materials": {}}
import sys
MATS_ONLY = '--mats' in sys.argv
for p, objs in ([] if MATS_ONLY else groups.items()):
    lo, hi = bbox(objs); off = mathutils.Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    modular = p.startswith("Tower_0")
    parts = {}
    for o in objs:
        sec = "All"
        if modular:
            m = re.search(r"_(Base|Low|Mid|Top)", o.name); sec = m.group(1) if m else ("Mid" if "Scaffold" in o.name else "Base")
        parts.setdefault(sec, []).append(o)
    info = {"size": [round(x, 2) for x in hi - lo], "parts": {}}
    for sec, os_ in parts.items():
        for o in os_: o.location -= off
        bpy.ops.object.select_all(action='DESELECT')
        for o in os_: o.select_set(True)
        name = f"CPK_{p}" + ("" if sec == "All" else "_" + sec)
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                                 axis_forward='-Z', axis_up='Y', object_types={'MESH'}, mesh_smooth_type='FACE', path_mode='STRIP', bake_space_transform=True)
        slo, shi = bbox(os_)
        info["parts"][sec] = {"fbx": name, "z0": round(slo.z, 3), "z1": round(shi.z, 3)}
        for o in os_: o.location += off
    report["buildings"][p] = info
# material wiring: which image feeds which Principled input (through Normal Map / Bump / Invert nodes)
def feed(node, seen=0):
    if node is None or seen > 6: return None
    if node.type == 'TEX_IMAGE' and node.image: return node.image
    for i in node.inputs:
        if i.is_linked:
            r = feed(i.links[0].from_node, seen + 1)
            if r: return r
    return None
for m in bpy.data.materials:
    if not m.use_nodes: continue
    bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if not bsdf: continue
    d = {}
    for key, sock in [("base", "Base Color"), ("rough", "Roughness"), ("metal", "Metallic"), ("normal", "Normal"), ("emit", "Emission Color"), ("alpha", "Alpha")]:
        s = bsdf.inputs.get(sock)
        if s is None or not s.is_linked: 
            if s is not None and key in ("metal", "rough"): d[key + "_v"] = float(s.default_value)
            if s is not None and key == "base": d["base_v"] = list(s.default_value)
            continue
        img = feed(s.links[0].from_node)
        if img is None: continue
        src = bpy.path.abspath(img.filepath)
        if not os.path.exists(src):
            alt = os.path.join(P, r"Assets\Models\Kitbash3D – Mini Kit Cyberpunk\KB3DTextures", os.path.basename(src))
            src = alt if os.path.exists(alt) else src
        if os.path.exists(src):
            dst = os.path.join(TEX, os.path.basename(src))
            if not os.path.exists(dst):
                try: shutil.copy2(src, dst)
                except OSError: pass
            d[key] = os.path.basename(src)
            d[key + "_invert"] = any(n.type == 'INVERT' for n in m.node_tree.nodes) and key == "rough"
    s = bsdf.inputs.get("Emission Strength"); d["emit_s"] = float(s.default_value) if s else 0
    report["materials"][m.name] = d
json.dump(report, open(P + r"\_pipeline\cpk_mats.json" if MATS_ONLY else OUT + r"\cpk.json", "w"), indent=1)
print("DONE", len(report["buildings"]), len(report["materials"]))
