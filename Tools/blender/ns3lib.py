# ns3lib — shared Night Shift HD vehicle pipeline (exec'd by taxi3/kei3/...): livery node builder, modelling helpers,
# deterministic chart UV packer, studio renders and the atlas bake. Expects nslib + nsm exec'd first, and REN / BAKE / log / sc defined.
import bpy, bmesh, math, os, time, json
from mathutils import Vector, Matrix
# ------------------------------------------------------------------ node builder for the livery shader
class NB:
    def __init__(s, nt): s.nt = nt; s.N = nt.nodes; s.L = nt.links
    def node(s, t, **kw):
        n = s.N.new(t)
        for k, v in kw.items(): setattr(n, k, v)
        return n
    def put(s, v, inp):
        if isinstance(v, (int, float)): inp.default_value = v
        elif isinstance(v, tuple): inp.default_value = v if len(v) == len(inp.default_value) else (*v, 1.0)
        else: s.L.new(v, inp)
    def m(s, op, a, b=0.0, clamp=False):
        n = s.node('ShaderNodeMath', operation=op); n.use_clamp = clamp
        s.put(a, n.inputs[0]); s.put(b, n.inputs[1]); return n.outputs[0]
    def add(s, a, b): return s.m('ADD', a, b)
    def sub(s, a, b): return s.m('SUBTRACT', a, b)
    def mul(s, a, b): return s.m('MULTIPLY', a, b)
    def div(s, a, b): return s.m('DIVIDE', a, b)
    def mx(s, a, b): return s.m('MAXIMUM', a, b)
    def mn(s, a, b): return s.m('MINIMUM', a, b)
    def ab(s, a): return s.m('ABSOLUTE', a)
    def clamp(s, a): return s.m('ADD', a, 0.0, True)
    def inv(s, a): return s.m('SUBTRACT', 1.0, a)
    def ss(s, e0, e1, x):
        n = s.node('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP', clamp=True)
        s.put(x, n.inputs[0]); s.put(e0, n.inputs[1]); s.put(e1, n.inputs[2]); n.inputs[3].default_value = 0; n.inputs[4].default_value = 1
        return n.outputs[0]
    def step(s, e, x, aa=.004):
        if isinstance(e, (int, float)): return s.ss(e - aa, e + aa, x)
        return s.ss(s.sub(e, aa), s.add(e, aa), x)
    def band(s, x, a, b, aa=.004): return s.mul(s.step(a, x, aa), s.inv(s.step(b, x, aa)))
    def line(s, v, v0, w=.0032): return s.inv(s.ss(w * .35, w, s.ab(s.sub(v, v0))))
    def mixc(s, fac, a, b):
        n = s.node('ShaderNodeMix', data_type='RGBA', blend_type='MIX', clamp_factor=True)
        ia = [i for i in n.inputs if i.name == 'A' and i.type == 'RGBA'][0]; ib = [i for i in n.inputs if i.name == 'B' and i.type == 'RGBA'][0]
        s.put(fac, n.inputs[0]); s.put(a, ia); s.put(b, ib)
        return [o for o in n.outputs if o.type == 'RGBA'][0]
    def mulc(s, c, f):
        n = s.node('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY', clamp_factor=True)
        ia = [i for i in n.inputs if i.name == 'A' and i.type == 'RGBA'][0]; ib = [i for i in n.inputs if i.name == 'B' and i.type == 'RGBA'][0]
        n.inputs[0].default_value = 1.0; s.put(c, ia)
        if isinstance(f, (int, float)): ib.default_value = (f, f, f, 1)
        else:
            cc = s.node('ShaderNodeCombineColor'); [s.put(f, cc.inputs[i]) for i in range(3)]; s.L.new(cc.outputs[0], ib)
        return [o for o in n.outputs if o.type == 'RGBA'][0]
    def tex(s, path, sx, ty):
        img = bpy.data.images.get(os.path.basename(path)) or bpy.data.images.load(path)
        t = s.node('ShaderNodeTexImage', image=img, extension='CLIP', interpolation='Cubic')
        c = s.node('ShaderNodeCombineXYZ'); s.put(sx, c.inputs[0]); s.put(ty, c.inputs[1]); s.L.new(c.outputs[0], t.inputs[0])
        return t.outputs['Color'], t.outputs['Alpha']
    def noise(s, vec, scale, detail=6, rough=.6):
        n = s.node('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail
        n.inputs['Roughness'].default_value = rough
        if vec is not None: s.L.new(vec, n.inputs['Vector'])
        return n.outputs['Fac']


# ------------------------------------------------------------------ helpers
def obj(name, bm, mats, parent=None):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); link(ob, parent)
    for m in mats: me.materials.append(m)
    return ob
def prism_x(name, poly_uz, x0, x1, m, parent=None):
    """polygon in (u, z) extruded along x from x0 to x1"""
    bm = bmesh.new(); a = [bm.verts.new(P(x0, u, z)) for (u, z) in poly_uz]; b = [bm.verts.new(P(x1, u, z)) for (u, z) in poly_uz]
    n = len(poly_uz)
    bm.faces.new(a); bm.faces.new(list(reversed(b)))
    for i in range(n):
        j = (i + 1) % n; bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return obj(name, bm, [m], parent)
def prism_z(name, poly_xu, z0, z1, m, parent=None):
    bm = bmesh.new(); a = [bm.verts.new(P(x, u, z0)) for (x, u) in poly_xu]; b = [bm.verts.new(P(x, u, z1)) for (x, u) in poly_xu]
    n = len(poly_xu); bm.faces.new(a); bm.faces.new(list(reversed(b)))
    for i in range(n):
        j = (i + 1) % n; bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return obj(name, bm, [m], parent)
def prism_u(name, poly_xz, u0, u1, m, parent=None):
    bm = bmesh.new(); a = [bm.verts.new(P(x, u0, z)) for (x, z) in poly_xz]; b = [bm.verts.new(P(x, u1, z)) for (x, z) in poly_xz]
    n = len(poly_xz); bm.faces.new(a); bm.faces.new(list(reversed(b)))
    for i in range(n):
        j = (i + 1) % n; bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return obj(name, bm, [m], parent)
def circle(cu, cz, r, n=18, a0=0.0): return [(cu + r * math.cos(a0 + 2 * math.pi * k / n), cz + r * math.sin(a0 + 2 * math.pi * k / n)) for k in range(n)]
def mirror_x(ob):
    md = ob.modifiers.new("Mirror", 'MIRROR'); md.use_axis[0] = True; md.use_mirror_merge = True; md.merge_threshold = .001; md.use_clip = True
def finish(ob, bev=.008, seg=2, angle=30, wn=True):
    if bev: mod_bevel(ob, bev, seg, angle, 'ANGLE')
    if wn: mod_wn(ob)
    apply_all(ob); ob.data.shade_smooth(); return ob
def box(name, c, s, m, parent=None, rot=None, bev=.006):
    bm = bmesh.new(); bm_box(bm, (0, 0, 0), s, 0); ob = obj(name, bm, [m], parent); ob.location = c
    if rot: ob.rotation_euler = rot
    return finish(ob, bev) if bev else ob
def quad_uv(name, corners, m, parent=None):
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap"); vs = [bm.verts.new(c) for c in corners]; f = bm.faces.new(vs)
    for lp, uv in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): lp[uvl].uv = uv
    return obj(name, bm, [m], parent)
def strip(name, a, b, wz, m, parent=None, thick=.012):
    """thin emissive bar between car points a=(x,u,z) and b, height wz"""
    pa, pb = P(*a), P(*b); d = pb - pa; L = d.length
    bm = bmesh.new(); bm_box(bm, (0, 0, 0), (thick, L, wz), 0)
    ob = obj(name, bm, [m], parent); ob.location = (pa + pb) / 2
    ob.rotation_euler = d.to_track_quat('Y', 'Z').to_euler(); return ob


# ------------------------------------------------------------------ studio (white, matched to the reference) + night look
def studio_white(res=(1920, 819), samples=160):
    gpu(); sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = res; sc.view_settings.view_transform = 'AgX'
    try: sc.view_settings.look = 'AgX - Medium High Contrast'
    except Exception: pass
    sc.cycles.max_bounces = 8; sc.cycles.transmission_bounces = 8
    w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = .32
    bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=40)
    fm = bpy.data.materials.new("_floorW"); fm.use_nodes = True; fb = fm.node_tree.nodes.get("Principled BSDF")
    fb.inputs['Base Color'].default_value = (.85, .85, .86, 1); fb.inputs['Roughness'].default_value = .18
    fl = obj("_floor", bm, [fm])
    def area(name, loc, col, power, size):
        L = bpy.data.lights.new(name, 'AREA'); L.color = col; L.energy = power; L.size = size
        o = bpy.data.objects.new(name, L); link(o); o.location = loc
        o.rotation_euler = (Vector((0, 0, .6)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); return o
    area("_top", (0, 0, 7), (1, 1, 1), 1500, 9); area("_left", (-7, -3, 3), (1, .98, .95), 650, 6); area("_back", (4, 6, 4), (1, 1, 1), 450, 6); sc.view_settings.exposure = -0.35
    cam = bpy.data.objects.new("_cam", bpy.data.cameras.new("_cam")); link(cam); sc.camera = cam
    return cam, [fl]
VIEWS = [("front34", (0, -.15, .62), 7.6, -60, 5, 42), ("rear34", (0, .2, .7), 7.8, -128, 9, 42), ("side", (0, 0, .62), 9.5, -90, 2, 42), ("top34", (0, 0, .5), 8.5, -35, 32, 40)]
def render_views(tag, cam, views=None):
    views = views or VIEWS
    for (nm, tgt, dist, yaw, pitch, lens) in views:
        shot(sc, cam, os.path.join(REN, "%s_%s.png" % (tag, nm)), tgt, dist, yaw, pitch, lens)
    log("rendered", tag)


def chart_uvs(objs, gap=.014, angle=40.0):
    """deterministic unwrap: flat charts (faces within `angle` of the seed normal), projected along the car's length,
    shelf-packed at one texel density across all objects; underside / cavity charts at a quarter of the density."""
    lim = math.cos(math.radians(angle)); charts = []; bms = {}
    for o in objs:
        bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); bm.normal_update(); bms[o] = bm
        seen = set()
        for f0 in bm.faces:
            if f0.index in seen: continue
            n0 = f0.normal.copy(); grp = [f0]; seen.add(f0.index); stack = [f0]
            while stack:
                f = stack.pop()
                for e in f.edges:
                    for g in e.link_faces:
                        if g.index not in seen and g.normal.dot(n0) > lim:
                            seen.add(g.index); grp.append(g); stack.append(g)
            ax = Vector((0, -1, 0)); t1 = ax - n0 * ax.dot(n0)
            if t1.length < .3: t1 = Vector((1, 0, 0)) - n0 * n0.x
            t1.normalize(); t2 = n0.cross(t1).normalized()
            low = n0.z < -.55 or all(o.material_slots[f.material_index].material is not None and o.material_slots[f.material_index].material.name in ("Under", "Vent") for f in grp)
            k = .25 if low else 1.0
            pts = {}
            for f in grp:
                for lp in f.loops:
                    q = lp.vert.co; pts[lp] = (q.dot(t1) * k, q.dot(t2) * k)
            xs = [v[0] for v in pts.values()]; ys = [v[1] for v in pts.values()]
            x0, y0 = min(xs), min(ys); w, h = max(xs) - x0 + 1e-4, max(ys) - y0 + 1e-4
            charts.append(dict(o=o, faces=grp, pts=pts, x0=x0, y0=y0, w=w, h=h))
    charts.sort(key=lambda c: -c['h'])
    area = sum((c['w'] + gap) * (c['h'] + gap) for c in charts); W = math.sqrt(area) * 1.02
    def pack(W):
        x = y = rowh = 0.0
        for c in charts:
            if x + c['w'] + gap > W: x = 0.0; y += rowh + gap; rowh = 0.0
            c['px'], c['py'] = x + gap / 2, y + gap / 2; x += c['w'] + gap; rowh = max(rowh, c['h'])
        return y + rowh + gap
    for _ in range(200):
        H = pack(W)
        if H <= W: break
        W *= 1.015
    S = 1.0 / W
    for c in charts:
        bm = bms[c['o']]; uvl = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
        for lp, (a, b) in c['pts'].items(): lp[uvl].uv = ((a - c['x0'] + c['px']) * S, (b - c['y0'] + c['py']) * S)
    for o, bm in bms.items():
        bm.to_mesh(o.data); bm.free()
    log("uv charts", len(charts), "atlas metres", round(W, 2), "px/m", round(4096 / W))


def bake_atlas(objs, livery_mats, prefix, size=4096, small=2048):
    """bake albedo / normal / rough / AO / metal of `objs` (charts already unwrapped) into BAKE/<prefix>_*.png;
    returns the baked material (named prefix_Body) and swaps it in for the livery materials."""
    for o in bpy.context.scene.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; gpu(); sc.render.bake.margin = 10; sc.render.bake.use_selected_to_active = False
    allm = {s_.material for o in objs for s_ in o.material_slots if s_.material}
    imgs = {}
    def target(name, sz, non_color):
        im = bpy.data.images.new(name, sz, sz, alpha=False)
        if non_color: im.colorspace_settings.name = 'Non-Color'
        imgs[name] = im
        for m in allm:
            nt = m.node_tree; t = nt.nodes.get("_bake") or nt.nodes.new('ShaderNodeTexImage'); t.name = "_bake"; t.image = im; nt.nodes.active = t
    def save(n):
        im = imgs[n]; im.filepath_raw = os.path.join(BAKE, n + ".png"); im.file_format = 'PNG'; im.save()
    target(prefix + "_a", size, False); sc.cycles.samples = 64; bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}); save(prefix + "_a"); log("bake albedo")
    target(prefix + "_n", size, True); sc.cycles.samples = 64; bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT'); save(prefix + "_n"); log("bake normal")
    target(prefix + "_r", small, True); bpy.ops.object.bake(type='ROUGHNESS'); save(prefix + "_r")
    target(prefix + "_ao", small, True); sc.cycles.samples = 64; bpy.ops.object.bake(type='AO'); save(prefix + "_ao")
    for m in livery_mats:
        nt = m.node_tree; b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]; out = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]
        em = nt.nodes.new('ShaderNodeEmission')
        if b.inputs['Metallic'].is_linked: nt.links.new(b.inputs['Metallic'].links[0].from_socket, em.inputs['Color'])
        else: em.inputs['Color'].default_value = (0, 0, 0, 1)
        nt.links.new(em.outputs[0], out.inputs[0])
    target(prefix + "_metal", small, True); sc.cycles.samples = 4; bpy.ops.object.bake(type='EMIT'); save(prefix + "_metal"); log("bake rough/ao/metal")
    BK = bpy.data.materials.new(prefix + "_BodyBaked"); BK.use_nodes = True; nt = BK.node_tree; b = nt.nodes.get("Principled BSDF")
    def tex(n, sock):
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = imgs[n]; return t
    nt.links.new(tex(prefix + "_a", 0).outputs[0], b.inputs['Base Color']); nt.links.new(tex(prefix + "_r", 0).outputs[0], b.inputs['Roughness'])
    nt.links.new(tex(prefix + "_metal", 0).outputs[0], b.inputs['Metallic'])
    nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tex(prefix + "_n", 0).outputs[0], nm.inputs['Color']); nt.links.new(nm.outputs[0], b.inputs['Normal'])
    for m in livery_mats: m.name = "_proc_" + m.name
    BK.name = prefix.split("_")[0].upper() + "_Body"
    for o in objs:
        for i, s_ in enumerate(o.material_slots):
            if s_.material in livery_mats: o.material_slots[i].material = BK
    return BK
