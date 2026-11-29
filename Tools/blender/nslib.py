# Night Shift modelling library for background Blender. Car coordinates: x = left (+), u = forward (+), z = up.
# Blender wants forward = -Y so that glTF (+Z forward in three.js) comes out right: P(x, u, z) -> (x, -u, z).
import bpy, bmesh, math, os, json
from mathutils import Vector, Matrix

ASSETS = os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets")

def P(x, u, z): return Vector((x, -u, z))

# ------------------------------------------------------------------ scene
def reset():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.curves, bpy.data.cameras, bpy.data.lights, bpy.data.images, bpy.data.node_groups):
        for d in list(coll):
            try: coll.remove(d)
            except Exception: pass
    for c in list(bpy.data.collections): bpy.data.collections.remove(c)
    return bpy.context.scene

def link(ob, parent=None):
    bpy.context.scene.collection.objects.link(ob)
    if parent: ob.parent = parent
    return ob

def empty(name, parent=None, loc=(0, 0, 0)):
    e = bpy.data.objects.new(name, None); e.location = loc; return link(e, parent)

# ------------------------------------------------------------------ materials
MATS = {}
def mat(name, col=(0.05, 0.05, 0.05), metal=0.0, rough=0.5, emit=None, estr=0.0, coat=0.0, coat_rough=0.03, alpha=1.0, spec=0.5, aniso=0.0):
    if name in MATS: return MATS[name]
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*col, 1)
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = rough
    try: b.inputs["Specular IOR Level"].default_value = spec
    except KeyError: pass
    if coat:
        b.inputs["Coat Weight"].default_value = coat; b.inputs["Coat Roughness"].default_value = coat_rough
    if emit:
        b.inputs["Emission Color"].default_value = (*emit, 1); b.inputs["Emission Strength"].default_value = estr
    if alpha < 1:
        b.inputs["Alpha"].default_value = alpha
        try: m.surface_render_method = 'BLENDED'
        except Exception: pass
    if aniso:
        try: b.inputs["Anisotropic"].default_value = aniso
        except KeyError: pass
    m.diffuse_color = (*col, alpha)
    MATS[name] = m
    return m

def set_mats(ob, mats):
    for m in mats: ob.data.materials.append(m)

# ------------------------------------------------------------------ mesh building
def mesh_obj(name, bm, mats, parent=None):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); set_mats(ob, mats); return link(ob, parent)

def smooth(ob, angle=35):
    me = ob.data
    me.shade_smooth()
    try: me.set_sharp_from_angle(angle=math.radians(angle))
    except Exception: pass
    return ob

def mod_bevel(ob, w=0.01, seg=3, angle=30, limit='ANGLE', harden=True):
    m = ob.modifiers.new("Bevel", 'BEVEL'); m.width = w; m.segments = seg; m.limit_method = limit
    m.angle_limit = math.radians(angle); m.harden_normals = harden; m.miter_outer = 'MITER_ARC'
    try: m.use_clamp_overlap = True
    except Exception: pass
    return m

def mod_subsurf(ob, lv=2):
    m = ob.modifiers.new("Sub", 'SUBSURF'); m.levels = lv; m.render_levels = lv
    try: m.use_creases = True
    except Exception: pass
    return m

def mod_wn(ob):
    m = ob.modifiers.new("WN", 'WEIGHTED_NORMAL'); m.keep_sharp = True; m.weight = 100; return m

def apply_all(ob):
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    ev = ob.evaluated_get(dg)
    me = bpy.data.meshes.new_from_object(ev, preserve_all_data_layers=True, depsgraph=dg)
    old = ob.data; ob.modifiers.clear(); ob.data = me
    if old.users == 0: bpy.data.meshes.remove(old)
    return ob

def boolean(ob, cutter, op='DIFFERENCE', solver='EXACT', delete=True):
    m = ob.modifiers.new("Bool", 'BOOLEAN'); m.operation = op; m.object = cutter; m.solver = solver
    try: m.material_mode = 'TRANSFER'
    except Exception: pass
    apply_all(ob)
    if delete: bpy.data.objects.remove(cutter, do_unlink=True)
    return ob

def join(obs, name=None):
    obs = [o for o in obs if o]
    base = obs[0]
    for o in obs: apply_all(o)
    with bpy.context.temp_override(active_object=base, object=base, selected_editable_objects=obs, selected_objects=obs):
        bpy.ops.object.join()
    if name: base.name = name; base.data.name = name
    return base

# primitives into a bmesh with a transform, material index
def bm_box(bm, c, s, mi=0, M=None):
    r = bmesh.ops.create_cube(bm, size=1.0)
    vs = r['verts']
    for v in vs: v.co = Vector((v.co.x * s[0], v.co.y * s[1], v.co.z * s[2])) + Vector(c)
    if M is not None:
        for v in vs: v.co = M @ v.co
    faces = {f for v in vs for f in v.link_faces}
    for f in faces: f.material_index = mi
    return vs

def bm_cyl(bm, c, r1, r2, depth, seg=24, mi=0, M=None, cap=True):
    res = bmesh.ops.create_cone(bm, cap_ends=cap, cap_tris=False, segments=seg, radius1=r1, radius2=r2, depth=depth)
    vs = res['verts']
    for v in vs: v.co = v.co + Vector(c)
    if M is not None:
        for v in vs: v.co = M @ v.co
    faces = {f for v in vs for f in v.link_faces}
    for f in faces: f.material_index = mi
    return vs

def box_obj(name, c, s, m, parent=None, bev=0.012, seg=2, M=None):
    bm = bmesh.new(); bm_box(bm, (0, 0, 0), s, 0)
    ob = mesh_obj(name, bm, [m], parent); ob.location = c
    if M is not None: ob.matrix_world = M
    if bev: mod_bevel(ob, bev, seg, 30, 'ANGLE')
    mod_wn(ob); smooth(ob, 30); return ob

def cyl_obj(name, c, r1, r2, depth, m, parent=None, seg=32, rot=(0, 0, 0), bev=0.006):
    bm = bmesh.new(); bm_cyl(bm, (0, 0, 0), r1, r2, depth, seg, 0)
    ob = mesh_obj(name, bm, [m], parent); ob.location = c; ob.rotation_euler = rot
    if bev: mod_bevel(ob, bev, 2, 30, 'ANGLE')
    mod_wn(ob); smooth(ob, 40); return ob

def revolve(name, prof, m, seg=48, parent=None, axis='X', mats=None):
    """prof: list of (r, a) points; revolved around the given axis (a along axis)."""
    bm = bmesh.new()
    rings = []
    for k in range(seg):
        t = k / seg * 2 * math.pi; ring = []
        for (r, a) in prof:
            if axis == 'X': co = (a, r * math.cos(t), r * math.sin(t))
            elif axis == 'Z': co = (r * math.cos(t), r * math.sin(t), a)
            else: co = (r * math.cos(t), a, r * math.sin(t))
            ring.append(bm.verts.new(co))
        rings.append(ring)
    for k in range(seg):
        a, b = rings[k], rings[(k + 1) % seg]
        for i in range(len(prof) - 1):
            try: bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
            except ValueError: pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = mesh_obj(name, bm, mats or [m], parent); smooth(ob, 50); return ob

def tube(name, pts, r, m, parent=None, seg=10):
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = r; cu.bevel_resolution = 3; cu.use_fill_caps = True
    sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts): sp.points[i].co = (*p, 1)
    ob = bpy.data.objects.new(name, cu); link(ob, parent); ob.data.materials.append(m)
    ob = to_mesh_obj(ob); smooth(ob, 50)
    return ob

def to_mesh_obj(ob):
    """Curves and text become meshes."""
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), depsgraph=dg)
    nob = bpy.data.objects.new(ob.name, me); link(nob, ob.parent); nob.matrix_world = ob.matrix_world.copy()
    if len(me.materials) == 0:
        for m in ob.data.materials: me.materials.append(m)
    bpy.data.objects.remove(ob, do_unlink=True)
    return nob

# ------------------------------------------------------------------ loft
def loft(name, sections, mats, closed_profile=False, mirror=True, cap_front=True, cap_back=True):
    """sections: list of (u, [(x, z, mat_index_of_face_above, crease)...]) half profiles, same count each.
    Builds the half (x >= 0) and mirrors.
    Face material index for face between section i,i+1 and profile point j,j+1 comes from sections[i][2][j] (per strip map)."""
    bm = bmesh.new(); cr = bm.edges.layers.float.get('crease_edge') or bm.edges.layers.float.new('crease_edge')
    grid = []
    for (u, prof, fm, ecr) in sections:
        grid.append([bm.verts.new(P(x, u, z)) for (x, z) in prof])
    n = len(sections[0][1])
    for i in range(len(grid) - 1):
        fm = sections[i][2]
        for j in range(n - 1):
            a, b, c, d = grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j]
            try:
                f = bm.faces.new((a, d, c, b)); f.material_index = fm[j]
            except ValueError: pass
    bm.edges.ensure_lookup_table()
    # creases: along-length edges at profile points flagged in sections[i][3][j]; across edges per section flag
    for i in range(len(grid) - 1):
        for j in range(n):
            w = sections[i][3][j]
            if w:
                e = bm.edges.get((grid[i][j], grid[i + 1][j]))
                if e: e[cr] = w
    # caps (front and back): fan to centre line
    def cap(row, front):
        vs = row[:]
        if len(set(v.co.to_tuple(5) for v in vs)) < 3: return
        try:
            f = bm.faces.new(vs if front else list(reversed(vs))); f.material_index = sections[0 if not front else -1][2][0]
        except ValueError: pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = mesh_obj(name, bm, mats)
    if mirror:
        m = ob.modifiers.new("Mirror", 'MIRROR'); m.use_axis[0] = True; m.use_clip = True; m.use_mirror_merge = True; m.merge_threshold = 0.002
    return ob

# ------------------------------------------------------------------ export / render
def export_glb(root, path):
    for o in bpy.context.scene.objects: o.select_set(False)
    def sel(o):
        o.select_set(True)
        for c in o.children: sel(c)
    sel(root)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_apply=True, export_yup=True,
                              export_materials='EXPORT', export_extras=True, export_normals=True, export_tangents=False)
    return os.path.getsize(path)

def gpu():
    p = bpy.context.preferences.addons['cycles'].preferences
    p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'

def studio(sc, target=(0, 0, .7), dist=7.5, yaw=35, pitch=12, lens=55, res=(1600, 900), samples=96, neon=True, floor=True):
    """Night street look-dev: dark wet floor, sodium key, magenta + cyan neon rims, soft env."""
    gpu(); sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = res; sc.view_settings.view_transform = 'AgX'
    try: sc.view_settings.look = 'AgX - Medium High Contrast'
    except Exception: pass
    w = bpy.data.worlds.new("W") if not bpy.data.worlds else bpy.data.worlds[0]; sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (0.012, 0.014, 0.03, 1); bg.inputs[1].default_value = 1.0
    if floor:
        bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=30)
        fm = mat("_floor", (0.02, 0.02, 0.025), 0.0, 0.12)
        mesh_obj("_floor", bm, [fm])
    def area(name, loc, col, power, size=2.0, look=target):
        L = bpy.data.lights.new(name, 'AREA'); L.color = col; L.energy = power; L.size = size
        o = bpy.data.objects.new(name, L); link(o); o.location = loc
        d = Vector(look) - Vector(loc); o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); return o
    area("_key", (4, -5, 6), (1.0, 0.78, 0.5), 900, 3)
    if neon:
        area("_rimM", (-5, 3, 2.2), (1.0, 0.15, 0.6), 1100, 4)
        area("_rimC", (5, 4, 1.8), (0.1, 0.8, 1.0), 900, 4)
        area("_strip", (0, 0, 6), (0.6, 0.65, 1.0), 400, 8)
    cam = bpy.data.objects.new("_cam", bpy.data.cameras.new("_cam")); link(cam); sc.camera = cam
    cam.data.lens = lens
    y, p = math.radians(yaw), math.radians(pitch)
    cam.location = Vector(target) + Vector((math.sin(y) * math.cos(p) * dist, -math.cos(y) * math.cos(p) * dist, math.sin(p) * dist))
    cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    return cam

def shot(sc, cam, path, target, dist, yaw, pitch, lens=None):
    y, p = math.radians(yaw), math.radians(pitch)
    cam.location = Vector(target) + Vector((math.sin(y) * math.cos(p) * dist, -math.cos(y) * math.cos(p) * dist, math.sin(p) * dist))
    cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    if lens: cam.data.lens = lens
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)

def stats(root):
    tris = 0; n = 0
    def walk(o):
        nonlocal tris, n
        if o.type == 'MESH':
            n += 1; tris += sum(len(p.vertices) - 2 for p in o.data.polygons)
        for c in o.children: walk(c)
    walk(root); return {"objects": n, "tris": tris}

def out(d): print("NSRESULT " + json.dumps(d))

# ------------------------------------------------------------------ sweep a 2D section along a 3D path (bumpers, visors, trims)
def sweep(name, path, section, m, parent=None, closed=True, cap=True, twist_up=(0, 0, 1)):
    """path: list of Vector/tuple points; section: list of (n, b) in a frame where b is 'up' and n is 'out'."""
    path = [Vector(p) for p in path]
    up = Vector(twist_up)
    bm = bmesh.new(); rings = []
    for i, p in enumerate(path):
        t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        n = t.cross(up)
        if n.length < 1e-4: n = t.cross(Vector((1, 0, 0)))
        n.normalize(); b = n.cross(t).normalized()
        rings.append([bm.verts.new(p + n * sn + b * sb) for (sn, sb) in section])
    k = len(section)
    for i in range(len(rings) - 1):
        for j in range(k if closed else k - 1):
            a, b2 = rings[i][j], rings[i][(j + 1) % k]; c, d = rings[i + 1][(j + 1) % k], rings[i + 1][j]
            try: bm.faces.new((a, b2, c, d))
            except ValueError: pass
    if cap and closed:
        try: bm.faces.new(list(reversed(rings[0])))
        except ValueError: pass
        try: bm.faces.new(rings[-1])
        except ValueError: pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = mesh_obj(name, bm, [m], parent); smooth(ob, 40); return ob

def rrect(w, h, r, seg=3):
    """rounded rectangle section, centred, as (n, b) points (n = width axis)."""
    pts = []
    for (cx, cy, a0) in ((w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)):
        for s in range(seg + 1):
            a = math.radians(a0 + s / seg * 90); pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts

def fillet_path(pts, r, seg=6):
    """round the corners of a polyline with radius r."""
    pts = [Vector(p) for p in pts]; out = [pts[0]]
    for i in range(1, len(pts) - 1):
        a, b, c = pts[i - 1], pts[i], pts[i + 1]
        d1 = (a - b).normalized(); d2 = (c - b).normalized()
        rr = min(r, (a - b).length * .45, (c - b).length * .45)
        p1 = b + d1 * rr; p2 = b + d2 * rr
        for s in range(seg + 1):
            t = s / seg
            q = (1 - t) ** 2 * p1 + 2 * (1 - t) * t * b + t * t * p2
            out.append(q)
    out.append(pts[-1]); return out

def uv_plane(name, corners, m, parent=None):
    """a quad with UV 0..1 (corners in order BL, BR, TR, TL) — for decals the game textures at runtime."""
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    vs = [bm.verts.new(c) for c in corners]; f = bm.faces.new(vs)
    for lp, uv in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): lp[uvl].uv = uv
    return mesh_obj(name, bm, [m], parent)

def shot_at(sc, cam, path, loc, target, lens=50):
    cam.location = Vector(loc); cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = lens; sc.render.filepath = path; bpy.ops.render.render(write_still=True)

# ------------------------------------------------------------------ generic vehicle body (lofted, subdivided, glass inset)
def vehicle_body(name, sections, M, sub=2, glass_inset=(0.026, -0.009), frame_mat_index=3):
    """sections: list of (u, half-profile [(x,z)...], strip material indices, crease-per-point).
    Material slots: 0 paint, 1 accent, 2 glass, 3 trim, 4 under, 5 chrome."""
    body = loft(name, sections, [M['paint'], M.get('accent', M['paint']), M['glass'], M['trim'], M['under'], M['chrome']])
    bm = bmesh.new(); bm.from_mesh(body.data); bm.verts.ensure_lookup_table()
    n = len(sections[0][1])
    for row in (bm.verts[0:n], bm.verts[(len(sections) - 1) * n:len(sections) * n]):
        try: f = bm.faces.new(list(row)); f.material_index = 0
        except ValueError: pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(body.data); bm.free()
    apply_all(body)
    bm = bmesh.new(); bm.from_mesh(body.data)
    cr = bm.edges.layers.float.get('crease_edge') or bm.edges.layers.float.new('crease_edge')
    gl = [f for f in bm.faces if f.material_index == 2]; seen = set()
    for f in gl:
        if f in seen: continue
        stack = [f]; grp = []
        while stack:
            g = stack.pop()
            if g in seen: continue
            seen.add(g); grp.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.material_index == 2 and h not in seen: stack.append(h)
        r = bmesh.ops.inset_region(bm, faces=grp, thickness=glass_inset[0], depth=glass_inset[1], use_even_offset=True, use_boundary=True)
        for g in r['faces']: g.material_index = frame_mat_index
        for e in {e for g in r['faces'] for e in g.edges}: e[cr] = 0.75
    bm.to_mesh(body.data); bm.free()
    mod_subsurf(body, sub); apply_all(body); smooth(body, 60)
    return body

def wheel_simple(name, R=0.31, W=0.2, M=None, parent=None, loc=(0, 0, 0), side=1, hub='disc'):
    """a compact traffic wheel: rounded tyre + dished rim with slots. Axis X; outer face toward +x*side."""
    g = empty(name, parent, loc)
    pts = [(R * 0.62, -W / 2)] + [(R - 0.02 + 0.02 * max(math.cos(a), 0) ** .4, W / 2 * math.sin(a)) for a in [(-math.pi / 2 + k / 10 * math.pi) for k in range(11)]] + [(R * 0.62, W / 2)]
    ty = revolve(name + "_Tyre", pts, M['rubber'], seg=40, axis='X'); ty.parent = g
    rp = [(0.0, side * (W / 2 - 0.01)), (R * 0.2, side * (W / 2 - 0.005)), (R * 0.55, side * (W / 2 - 0.03)), (R * 0.64, side * (W / 2 - 0.005)), (R * 0.64, side * -W / 3), (0.0, side * -W / 3)]
    rim = revolve(name + "_Rim", rp, M['rim'], seg=40, axis='X'); rim.parent = g
    cap = cyl_obj(name + "_Cap", (side * (W / 2 - 0.004), 0, 0), R * 0.12, R * 0.1, 0.01, M['chrome'], seg=20, rot=(0, math.pi / 2, 0), bev=0.002); cap.parent = g
    if 'glow' in M:
        gr = revolve(name + "_GlowRing", [(R * 0.5, side * (W / 2 - 0.02)), (R * 0.56, side * (W / 2 - 0.02)), (R * 0.56, side * (W / 2 - 0.01)), (R * 0.5, side * (W / 2 - 0.01))], M['glow'], seg=40, axis='X'); gr.parent = g
    return g

# ------------------------------------------------------------------ organic shapes + rigid skinning (characters)
def ellipsoid(name, c, r, m, parent=None, seg=24, rings=14, sub=0):
    bm = bmesh.new(); bm.loops.layers.uv.new("UVMap"); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0, calc_uvs=True)
    for v in bm.verts: v.co = Vector((v.co.x * r[0], v.co.y * r[1], v.co.z * r[2])) + Vector(c)
    ob = mesh_obj(name, bm, [m], parent); smooth(ob, 80)
    if sub: mod_subsurf(ob, sub)
    return ob

def ring_loft(name, rings, m, parent=None, seg=24, cap_lo=True, cap_hi=True, mats=None):
    """rings: list of (z, rx, ry, cx, cy[, fmat]) ellipses stacked along z (cx, cy offset the centre)."""
    bm = bmesh.new(); R = []
    for rg in rings:
        z, rx, ry = rg[0], rg[1], rg[2]; cx = rg[3] if len(rg) > 3 else 0; cy = rg[4] if len(rg) > 4 else 0
        R.append([bm.verts.new((cx + math.cos(k / seg * 2 * math.pi) * rx, cy + math.sin(k / seg * 2 * math.pi) * ry, z)) for k in range(seg)])
    for i in range(len(R) - 1):
        fm = rings[i][5] if len(rings[i]) > 5 else 0
        for k in range(seg):
            f = bm.faces.new((R[i][k], R[i][(k + 1) % seg], R[i + 1][(k + 1) % seg], R[i + 1][k])); f.material_index = fm
    if cap_lo: bm.faces.new(list(reversed(R[0])))
    if cap_hi: bm.faces.new(R[-1])
    # cylindrical UVs (u around, v up in metres x 2) so fabrics can carry a printed pattern
    uvl = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for lp in f.loops:
            co = lp.vert.co; a = math.atan2(co.y, co.x) / (2 * math.pi) + .5
            lp[uvl].uv = (a * 2.0, co.z * 2.0)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = mesh_obj(name, bm, mats or [m], parent); smooth(ob, 70); return ob

def limb(name, p0, p1, r0, r1, m, parent=None, seg=16, caps=True):
    """a tapered rounded tube from p0 to p1 (radius r0 → r1), ends domed."""
    p0, p1 = Vector(p0), Vector(p1); d = p1 - p0; L = d.length
    rings = [(-r0 * .6, r0 * .55, r0 * .55), (-r0 * .2, r0 * .92, r0 * .92), (0, r0, r0), (L, r1, r1), (L + r1 * .2, r1 * .92, r1 * .92), (L + r1 * .6, r1 * .5, r1 * .5)]
    ob = ring_loft(name, rings, m, parent, seg, caps, caps)
    q = Vector((0, 0, 1)).rotation_difference(d.normalized())
    ob.matrix_world = Matrix.Translation(p0) @ q.to_matrix().to_4x4()
    apply_transform(ob); return ob

def apply_transform(ob):
    me = ob.data; me.transform(ob.matrix_world); ob.matrix_world = Matrix.Identity(4)

def bind(ob, arm, bone):
    """rigidly skin a mesh to one bone of an armature (every vertex weight 1)."""
    if ob.type != 'MESH': return ob
    apply_all(ob)
    mw = ob.matrix_world.copy(); ob.parent = arm; ob.matrix_world = mw
    apply_transform_keep_parent(ob)
    vg = ob.vertex_groups.new(name=bone); vg.add(list(range(len(ob.data.vertices))), 1.0, 'REPLACE')
    md = ob.modifiers.new("Armature", 'ARMATURE'); md.object = arm
    return ob

def apply_transform_keep_parent(ob):
    # bake the object's transform relative to its parent into the mesh
    pinv = ob.parent.matrix_world.inverted() if ob.parent else Matrix.Identity(4)
    local = pinv @ ob.matrix_world
    ob.data.transform(local); ob.matrix_parent_inverse = Matrix.Identity(4); ob.matrix_basis = Matrix.Identity(4)
