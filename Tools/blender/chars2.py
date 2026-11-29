# Night Shift puppet kit: Jazzpunk deadpan x Muppet felt x Hotline Miami masks.
# One shared rig + animations; every character is a set of meshes named "<kind>__<part>" with its own baked materials.
import bpy, bmesh, math, os, time
from mathutils import Vector, Matrix, Quaternion
exec(open(os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets", "nslib.py")).read())
T0 = time.time()
sc = reset()

def srgb(h):
    v = int(h[1:], 16); c = [((v >> 16) & 255) / 255, ((v >> 8) & 255) / 255, (v & 255) / 255]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)
def felt(name, h, rough=0.95, sheen=1.0):
    m = mat(name, srgb(h), 0.0, rough); b = m.node_tree.nodes.get("Principled BSDF")
    try: b.inputs["Sheen Weight"].default_value = sheen; b.inputs["Sheen Roughness"].default_value = 0.3; b.inputs["Sheen Tint"].default_value = (1, 1, 1, 1)
    except KeyError: pass
    return m
def plastic(name, h, rough=0.3, metal=0.0, emit=None, estr=0.0, alpha=1.0):
    return mat(name, srgb(h), metal, rough, emit=srgb(emit) if emit else None, estr=estr, alpha=alpha)
def pattern(name, kind, cols, size=256):
    """a printed fabric: hawaii flowers, tiger stripes, pinstripes"""
    img = bpy.data.images.new(name, size, size); px = [0.0] * (size * size * 4)
    C = [srgb(c) for c in cols]
    import random; rnd = random.Random(7)
    def put(x, y, c):
        x %= size; y %= size; i = (y * size + x) * 4; px[i:i + 4] = [c[0], c[1], c[2], 1.0]
    for y in range(size):
        for x in range(size): put(x, y, C[0])
    if kind == 'hawaii':
        for _ in range(26):
            cx, cy, r = rnd.randrange(size), rnd.randrange(size), rnd.randint(9, 16); col = C[1 + rnd.randrange(len(C) - 1)]
            for k in range(5):  # petals
                a = k / 5 * 2 * math.pi; px0, py0 = cx + math.cos(a) * r * .55, cy + math.sin(a) * r * .55
                for dy in range(-r // 2, r // 2 + 1):
                    for dx in range(-r // 2, r // 2 + 1):
                        if dx * dx + dy * dy <= (r // 2) ** 2: put(int(px0 + dx), int(py0 + dy), col)
            for dy in range(-3, 4):
                for dx in range(-3, 4):
                    if dx * dx + dy * dy <= 9: put(cx + dx, cy + dy, C[-1])
        for _ in range(18):  # leaves
            cx, cy = rnd.randrange(size), rnd.randrange(size); a = rnd.random() * math.pi
            for t in range(-14, 15):
                w = int(5 * (1 - abs(t) / 15))
                for s in range(-w, w + 1): put(int(cx + math.cos(a) * t - math.sin(a) * s), int(cy + math.sin(a) * t + math.cos(a) * s), srgb('#1a5a2a'))
    elif kind == 'tiger':
        for k in range(14):
            y0 = int(k / 14 * size); ph = rnd.random() * 6
            for x in range(size):
                w = int(4 + 3 * math.sin(x / size * 2 * math.pi * 2 + ph))
                yy = y0 + int(6 * math.sin(x / size * 2 * math.pi + ph))
                for d in range(w): put(x, yy + d, C[1])
    elif kind == 'pin':
        for x in range(0, size, 16):
            for y in range(size): put(x, y, C[1])
    img.pixels = px; img.pack()
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes.get("Principled BSDF"); t = nt.nodes.new("ShaderNodeTexImage"); t.image = img
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .8
    try: b.inputs["Sheen Weight"].default_value = .4
    except KeyError: pass
    return m

# ------------------------------------------------------------------ shared rig (faces -Y = +Z in three.js; +X is the character's left)
arm_data = bpy.data.armatures.new("Rig"); ARM = bpy.data.objects.new("Puppets", arm_data); link(ARM)
bpy.context.view_layer.objects.active = ARM; ARM.select_set(True)
bpy.ops.object.mode_set(mode='EDIT'); EB = arm_data.edit_bones
def bone(name, h, t, parent=None):
    b = EB.new(name); b.head = h; b.tail = t
    if parent: b.parent = EB[parent]; b.use_connect = False
bone("hips", (0, 0, .92), (0, 0, 1.04)); bone("spine", (0, 0, 1.04), (0, 0, 1.22), "hips"); bone("chest", (0, 0, 1.22), (0, 0, 1.44), "spine")
bone("neck", (0, 0, 1.44), (0, 0, 1.53), "chest"); bone("head", (0, 0, 1.53), (0, 0, 1.9), "neck")
bone("jaw", (0, .07, 1.645), (0, -.1, 1.645), "head")          # the puppet hinge: at the back of the mouth
bone("eyes", (0, -.1, 1.73), (0, -.18, 1.73), "head")
for s, x in (("L", 1), ("R", -1)):
    bone("shoulder." + s, (x * .05, 0, 1.41), (x * .19, 0, 1.42), "chest")
    bone("upperarm." + s, (x * .2, 0, 1.41), (x * .235, .01, 1.13), "shoulder." + s)
    bone("forearm." + s, (x * .235, .01, 1.13), (x * .25, -.02, .9), "upperarm." + s)
    bone("hand." + s, (x * .25, -.02, .9), (x * .255, -.03, .79), "forearm." + s)
    bone("thigh." + s, (x * .1, 0, .9), (x * .1, -.005, .5), "hips")
    bone("shin." + s, (x * .1, -.005, .5), (x * .1, .01, .1), "thigh." + s)
    bone("foot." + s, (x * .1, .01, .1), (x * .1, -.13, .03), "shin." + s)
bpy.ops.object.mode_set(mode='OBJECT')
PARTS = []; BY = {}
CUR = [None]
def B(ob, bn):
    ob.name = CUR[0] + "__" + ob.name
    bind(ob, ARM, bn); PARTS.append(ob); BY.setdefault(CUR[0], []).append(ob); return ob

# ------------------------------------------------------------------ puppet heads
MZ = 1.645
def head_shape(H):
    w, d, h, cz = H['w'], H['d'], H['h'], H.get('cz', 1.71)
    tap, snout, top = H.get('taper', .08), H.get('snout', 1.0), H.get('top', 1.0)
    def f(v):
        x, y, z = v
        sx = w * (1 - tap * max(0, -z)) * (1 + .06 * max(0, z) * (top - 1) * 4)
        sy = d * (snout if y < 0 else 1.0) * (1 - .04 * max(0, -z))
        sz = h * (top if z > 0 else 1.0)
        return Vector((x * sx, y * sy, z * sz + cz))
    return f
def surface_y(H, x, z):
    """front surface of the head at (x, z) — to seat eyes and noses"""
    w, d, h, cz = H['w'], H['d'], H['h'], H.get('cz', 1.71)
    zz = (z - cz) / (h * (H.get('top', 1.0) if z > cz else 1.0)); xx = x / (w * (1 - H.get('taper', .08) * max(0, -zz)))
    return -d * H.get('snout', 1.0) * math.sqrt(max(0.0, 1 - xx * xx - zz * zz))
def half_head(name, H, upper, m_skin, m_mouth):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=28, radius=1.0)
    fs = head_shape(H)
    for v in bm.verts: v.co = fs(v.co)
    g = bm.verts[:] + bm.edges[:] + bm.faces[:]
    r = bmesh.ops.bisect_plane(bm, geom=g, plane_co=(0, 0, MZ + (0 if upper else -.003)), plane_no=(0, 0, 1), clear_inner=upper, clear_outer=not upper)
    cut = [e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]
    fl = bmesh.ops.holes_fill(bm, edges=cut, sides=0)
    for f in bm.faces: f.material_index = 0
    for f in fl['faces']: f.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = mesh_obj(name, bm, [m_skin, m_mouth]); smooth(ob, 70); return ob
def eye(H, x, z, r, lid, m_white, m_pupil, m_lid, look=(0, 0), glow=None):
    y = surface_y(H, x, z) + r * .45
    B(ellipsoid("EyeBall", (x, y, z), (r, r * .9, r), m_white, seg=20, rings=14), "eyes")
    py = y - r * .86
    B(ellipsoid("Pupil", (x + look[0] * r * .3, py, z + look[1] * r * .3), (r * .36, r * .12, r * .36), m_pupil, seg=14, rings=8), "eyes")
    if glow: return
    # the heavy lid: a shell over the top of the ball, its edge tilted for the deadpan stare
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * r * 1.1 + x, v.co.y * r * 1.0 + y, v.co.z * r * 1.1 + z))
    ang = 1.0 - 1.6 * lid  # 0 = wide open, 0.62 = half shut
    kill = [v for v in bm.verts if (v.co.z - z) < ang * r - (v.co.x - x) * H.get('lidtilt', 0) * (1 if x > 0 else -1)]
    bmesh.ops.delete(bm, geom=kill, context='VERTS')
    lo = mesh_obj("Lid", bm, [m_lid]); smooth(lo, 70); s_ = lo.modifiers.new("S", 'SOLIDIFY'); s_.thickness = .004; B(lo, "eyes")
def nose(H, kind, size, m, z=1.69):
    y = surface_y(H, 0, z)
    if kind == 'ball': B(ellipsoid("Nose", (0, y - size * .55, z), (size, size * .95, size), m, seg=20, rings=14), "head")
    elif kind == 'button': B(ellipsoid("Nose", (0, y - size * .4, z), (size, size * .8, size * .85), m, seg=16, rings=10), "head")
    elif kind == 'long':
        n = limb("Nose", (0, y + .01, z + .01), (0, y - size * 2.2, z - size * .5), size * .55, size * .42, m, seg=16); B(n, "head")
    elif kind == 'pig':
        B(cyl_obj("Nose", (0, y - .02, z), size, size, .05, m, seg=24, rot=(math.pi / 2, 0, 0), bev=.012), "head")
        for sx in (1, -1): B(ellipsoid("Nostril", (sx * size * .4, y - .047, z), (size * .18, .006, size * .28), M_DARK, seg=10, rings=6), "head")
    elif kind == 'beak':
        n = limb("Nose", (0, y + .01, z + .02), (0, y - size * 1.4, z - size * 1.2), size * .7, size * .1, m, seg=12); B(n, "head")
def head(K, H, C):
    m_skin = C['skin']; m_mouth = C.get('mouth', M_MOUTH)
    B(half_head("HeadTop", H, True, m_skin, m_mouth), "head")
    B(half_head("Jaw", H, False, m_skin, m_mouth), "jaw")
    B(ellipsoid("Tongue", (0, -H['d'] * .35, MZ - .008), (H['w'] * .45, H['d'] * .4, .02), M_TONGUE, seg=16, rings=8), "jaw")
    E = H['eyes']  # (spacing, z, radius, lid)
    for sx in (1, -1): eye(H, sx * E[0], E[1], E[2], E[3], C.get('eyeW', M_EYEW), C.get('pupil', M_PUPIL), C.get('lid', m_skin), E[4] if len(E) > 4 else (0, -.2), glow=H.get('glow'))
    nk = H.get('nose')
    if nk: nose(H, nk[0], nk[1], C.get('noseM', m_skin), nk[2] if len(nk) > 2 else 1.69)
    if H.get('ears'):
        for sx in (1, -1): B(ellipsoid("Ear", (sx * H['w'] * 1.0, .0, 1.7), (.02, H['ears'] * .7, H['ears']), m_skin, seg=14, rings=10), "head")
    br = H.get('brows')
    if br:
        for sx in (1, -1):
            o = box_obj("Brow", (sx * E[0], surface_y(H, E[0], E[1] + E[2] * 1.5) - .012, E[1] + E[2] * 1.45), (br[0], .02, br[1]), C.get('brow', C.get('hair', M_DARK)), bev=br[1] * .45, seg=3)
            o.rotation_euler = (0, sx * br[2], 0); B(o, "head")

def shell(name, H, m, grow=1.06, zcut=1.79, front=-.05, zback=1.62, thick=.02, bone_="head", lower=False):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=20, radius=1.0)
    fs = head_shape(H); c = Vector((0, 0, H.get('cz', 1.71)))
    for v in bm.verts: v.co = (fs(v.co) - c) * grow + c
    if lower: kill = [v for v in bm.verts if v.co.z > zcut or v.co.y > front]
    else: kill = [v for v in bm.verts if (v.co.z < zcut and v.co.y < front) or v.co.z < zback]
    bmesh.ops.delete(bm, geom=kill, context='VERTS')
    ob = mesh_obj(name, bm, [m]); smooth(ob, 80); s_ = ob.modifiers.new("S", 'SOLIDIFY'); s_.thickness = thick; s_.offset = 1
    B(ob, bone_); return ob
def hair(H, kind, m, m2=None):
    if kind == 'tuft':
        for k in range(9):
            a = k / 9 * 2 * math.pi; B(ellipsoid("Tuft", (math.cos(a) * H['w'] * .45, math.sin(a) * H['d'] * .45 + .02, H.get('cz', 1.71) + H['h'] * .95), (.05, .05, .07), m, seg=12, rings=8), "head")
    elif kind == 'wild':  # Moss: a white storm
        for k in range(16):
            a = k / 16 * 2 * math.pi; rr = .9 + .25 * math.sin(k * 2.7)
            B(ellipsoid("Tuft", (math.cos(a) * H['w'] * rr, math.sin(a) * H['d'] * rr * .9 + .03, H.get('cz', 1.71) + H['h'] * (.55 + .2 * math.cos(k * 1.3))), (.06, .06, .075), m, seg=12, rings=8), "head")
    elif kind == 'mop':   # big Muppet hair
        shell("Hair", H, m, grow=1.18, zcut=1.84, front=-.04, zback=1.5, thick=.05)
    elif kind == 'bob': shell("Hair", H, m, grow=1.1, zcut=1.79, front=-.06, zback=1.6, thick=.03)
    elif kind == 'slick': shell("Hair", H, m, grow=1.04, zcut=1.82, front=-.03, zback=1.68, thick=.015)
    elif kind == 'flattop':
        shell("Hair", H, m, grow=1.05, zcut=1.84, front=-.04, zback=1.7, thick=.015)
        B(box_obj("FlatTop", (0, .01, H.get('cz', 1.71) + H['h'] * .98), (H['w'] * 1.6, H['d'] * 1.5, .07), m, bev=.02, seg=3), "head")
    elif kind == 'bun':
        shell("Hair", H, m, grow=1.06, zcut=1.8, front=-.06, zback=1.64, thick=.02)
        B(ellipsoid("Bun", (0, .1, H.get('cz', 1.71) + H['h'] * .85), (.07, .065, .065), m, seg=16, rings=10), "head")
def beard(H, kind, m):
    if kind == 'big':  # a fur beard of tufts hanging off the jaw (it flaps with the mouth)
        cz = H.get('cz', 1.71)
        for k in range(13):
            a = math.pi * (.08 + .84 * k / 12); rr = 1.0
            x = math.cos(a) * H['w'] * .92; y = -math.sin(a) * H['d'] * .9; z = MZ - .04 - .05 * math.sin(a)
            B(ellipsoid("BeardTuft", (x, y, z), (.05, .045, .065), m, seg=12, rings=8), "jaw")
        B(ellipsoid("BeardChin", (0, -H['d'] * .8, MZ - .12), (.07, .05, .07), m, seg=12, rings=8), "jaw")
    elif kind == 'stubble': shell("Stubble", H, m, grow=1.01, zcut=MZ - .005, front=.0, lower=True, thick=.004, bone_="jaw")
def moustache(H, kind, m):
    y = surface_y(H, 0, MZ + .02) - .006
    if kind == 'pencil': B(box_obj("Moustache", (0, y, MZ + .018), (.07, .012, .008), m, bev=.004, seg=2), "head")
    elif kind == 'walrus': B(ellipsoid("Moustache", (0, y - .01, MZ + .01), (.08, .03, .028), m, seg=16, rings=10), "head")

# ------------------------------------------------------------------ headwear + face gear
def cap(H, m, m2):
    shell("Cap", H, m, grow=1.08, zcut=1.8, front=-1, zback=1.8, thick=.012)
    bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, segments=24, radius=1.0)
    cz = H.get('cz', 1.71)
    for v in bm.verts: v.co = Vector((v.co.x * .13, v.co.y * .1 - H['d'] * 1.05, cz + H['h'] * .45 - v.co.y * .02))
    o = mesh_obj("CapBrim", bm, [m2]); s_ = o.modifiers.new("S", 'SOLIDIFY'); s_.thickness = .012; B(o, "head")
def fedora(H, m, m2, band):
    cz = H.get('cz', 1.71); z0 = cz + H['h'] * .55; W, D = H['w'] * 1.12, H['d'] * 1.12
    B(ring_loft("Fedora", [(z0, W, D), (z0 + .02, W, D), (z0 + .06, W * .85, D * .85), (z0 + .14, W * .8, D * .8), (z0 + .17, W * .6, D * .62)], m, seg=28, cap_lo=False), "head")
    B(ring_loft("FedoraBrim", [(z0, W * 1.6, D * 1.55), (z0 + .012, W * 1.6, D * 1.55), (z0 + .015, W, D), (z0 + .004, W, D)], m2, seg=32, cap_lo=False, cap_hi=False), "head")
    B(ring_loft("FedoraBand", [(z0 + .02, W * .96, D * .96), (z0 + .055, W * .87, D * .87)], band, seg=28, cap_lo=False, cap_hi=False), "head")
def hood(H, m, ears=False):
    # a hood with a proper face opening
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=20, radius=1.0)
    fs = head_shape(H); c = Vector((0, 0, H.get('cz', 1.71)))
    for v in bm.verts: v.co = (fs(v.co) - c) * 1.22 + c
    face = lambda v: v.co.y < -H['d'] * .55 and abs(v.co.x) < H['w'] * .95 and 1.54 < v.co.z < c.z + H['h'] * .75
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if face(v) or v.co.z < 1.5], context='VERTS')
    ob = mesh_obj("Hood", bm, [m]); smooth(ob, 80); s_ = ob.modifiers.new("S", 'SOLIDIFY'); s_.thickness = .025; s_.offset = 1; B(ob, "head")
    if ears:
        for sx in (1, -1):
            e = box_obj("HoodEar", (sx * H['w'] * .7, .0, H.get('cz', 1.71) + H['h'] * 1.15), (.07, .03, .08), m, bev=.025, seg=3); e.rotation_euler = (0, sx * -.4, 0); B(e, "head")
def beanie(H, m):
    shell("Beanie", H, m, grow=1.1, zcut=1.76, front=-1, zback=1.76, thick=.02)
    B(ellipsoid("Pompom", (0, .02, H.get('cz', 1.71) + H['h'] * 1.12), (.045, .045, .045), m, seg=12, rings=8), "head")
def glasses(H, E, m_frame, m_lens, shape='round', r=None):
    rr = r or E[2] * 1.35
    for sx in (1, -1):
        x = sx * E[0]; y = surface_y(H, x, E[1]) - E[2] * .55
        if shape == 'star':
            pts = [(math.cos(k / 10 * 2 * math.pi + math.pi / 2) * (rr if k % 2 == 0 else rr * .5), math.sin(k / 10 * 2 * math.pi + math.pi / 2) * (rr if k % 2 == 0 else rr * .5)) for k in range(10)]
            bm = bmesh.new(); vs = [bm.verts.new((x + px_, y, E[1] + pz_)) for px_, pz_ in pts]; bm.faces.new(vs)
            o = mesh_obj("Lens", bm, [m_lens]); s_ = o.modifiers.new("S", 'SOLIDIFY'); s_.thickness = .008; B(o, "head")
        else:
            B(cyl_obj("Lens", (x, y, E[1]), rr, rr, .005, m_lens, seg=24, rot=(math.pi / 2, 0, 0), bev=0), "head")
            rim = revolve("Rim", [(rr, -.005), (rr + .006, -.005), (rr + .006, .005), (rr, .005)], m_frame, seg=24, axis='Y'); rim.data.transform(Matrix.Translation((x, y, E[1]))); B(rim, "head")
    B(box_obj("Bridge", (0, surface_y(H, 0, E[1]) - E[2] * .6, E[1] + .005), (E[0] * .6, .006, .006), m_frame, bev=.002), "head")
def goggles(H, m_lens, m_strap):
    cz = H.get('cz', 1.71); z = cz + H['h'] * .55
    for sx in (1, -1): B(cyl_obj("Goggle", (sx * .055, surface_y(H, sx * .055, z) - .02, z), .04, .036, .035, m_lens, seg=20, rot=(math.pi / 2 - .5, 0, 0), bev=.005), "head")
    B(ring_loft("GoggleStrap", [(z - .015, H['w'] * 1.05, H['d'] * 1.05), (z + .015, H['w'] * 1.03, H['d'] * 1.03)], m_strap, seg=28, cap_lo=False, cap_hi=False), "head")

# ------------------------------------------------------------------ Hotline Miami masks (rubber, whole head)
def mask(kind, Cm):
    H = {'w': .175, 'd': .185, 'h': .2, 'cz': 1.72}
    if kind == 'rabbit':
        B(ellipsoid("Mask", (0, -.005, 1.72), (.17, .18, .2), Cm['a'], seg=28, rings=18, sub=1), "head")
        for sx in (1, -1):
            B(limb("Ear", (sx * .06, .0, 1.86), (sx * .1, .03, 2.13), .036, .026, Cm['a'], seg=12), "head")
            B(limb("EarIn", (sx * .06, -.024, 1.88), (sx * .1, .006, 2.1), .02, .014, Cm['b'], seg=10), "head")
            B(ellipsoid("Eye", (sx * .06, -.168, 1.75), (.022, .01, .03), M_PUPIL, seg=12, rings=8), "head")
        B(ellipsoid("Nose", (0, -.19, 1.69), (.022, .014, .016), Cm['b'], seg=12, rings=8), "head")
        B(box_obj("Teeth", (0, -.182, 1.64), (.035, .008, .03), M_EYEW, bev=.006), "head")
    elif kind == 'tiger':
        B(ellipsoid("Mask", (0, -.01, 1.72), (.18, .19, .2), Cm['a'], seg=28, rings=18, sub=1), "head")
        B(ellipsoid("Muzzle", (0, -.16, 1.66), (.09, .06, .06), Cm['b'], seg=20, rings=12), "head")
        B(ellipsoid("Nose", (0, -.205, 1.685), (.028, .015, .02), M_DARK, seg=12, rings=8), "head")
        for sx in (1, -1):
            B(ellipsoid("Ear", (sx * .12, .02, 1.88), (.045, .025, .05), Cm['a'], seg=12, rings=8), "head")
            B(ellipsoid("Eye", (sx * .065, -.17, 1.75), (.026, .01, .018), M_GOLDEYE, seg=12, rings=8), "head")
    elif kind == 'pig':
        B(ellipsoid("Mask", (0, -.005, 1.72), (.18, .18, .19), Cm['a'], seg=28, rings=18, sub=1), "head")
        H2 = {'w': .18, 'd': .18, 'h': .19, 'cz': 1.72}; nose(H2, 'pig', .05, Cm['b'], 1.69)
        for sx in (1, -1):
            e = ellipsoid("Ear", (sx * .12, .0, 1.87), (.05, .02, .06), Cm['a'], seg=12, rings=8); e.rotation_euler = (0, sx * .6, 0); B(e, "head")
            B(ellipsoid("Eye", (sx * .06, -.165, 1.76), (.014, .008, .014), M_PUPIL, seg=10, rings=6), "head")
    elif kind == 'owl':
        B(ellipsoid("Mask", (0, -.005, 1.72), (.19, .18, .2), Cm['a'], seg=28, rings=18, sub=1), "head")
        for sx in (1, -1):
            B(cyl_obj("EyeDisc", (sx * .068, -.165, 1.75), .062, .058, .02, Cm['b'], seg=28, rot=(math.pi / 2, 0, 0), bev=.008), "head")
            B(ellipsoid("Eye", (sx * .068, -.178, 1.75), (.034, .012, .034), M_GOLDEYE, seg=16, rings=10), "head")
            B(ellipsoid("Pupil", (sx * .068, -.188, 1.75), (.016, .006, .016), M_PUPIL, seg=10, rings=6), "head")
            t = box_obj("Tuft", (sx * .12, 0, 1.9), (.04, .03, .1), Cm['a'], bev=.015, seg=3); t.rotation_euler = (0, sx * -.4, 0); B(t, "head")
        H2 = {'w': .19, 'd': .18, 'h': .2, 'cz': 1.72}; nose(H2, 'beak', .04, M_GOLDEYE, 1.7)
    elif kind == 'horse':
        B(ellipsoid("Mask", (0, -.02, 1.76), (.13, .17, .2), Cm['a'], seg=28, rings=18, sub=1), "head")
        B(limb("Snout", (0, -.1, 1.72), (0, -.27, 1.6), .1, .075, Cm['a'], seg=20), "head")
        for sx in (1, -1):
            B(ellipsoid("Eye", (sx * .1, -.08, 1.8), (.012, .022, .022), M_PUPIL, seg=10, rings=6), "head")
            B(limb("Ear", (sx * .06, .03, 1.92), (sx * .08, .05, 2.04), .025, .012, Cm['a'], seg=10), "head")
        B(ring_loft("Mane", [(1.98, .03, .12, 0, .05), (1.6, .03, .1, 0, .15)], Cm['b'], seg=12), "head")

# ------------------------------------------------------------------ bodies
TORSO = [(.86, .19, .125), (.95, .185, .12), (1.05, .172, .115), (1.18, .19, .125), (1.3, .205, .13), (1.39, .215, .12), (1.45, .15, .095), (1.49, .07, .065)]
def torso_rings(build):
    out = []
    for z, rx, ry in TORSO:
        k = 1.0
        if build == 'stout': k = 1.0 + .35 * math.exp(-((z - 1.08) / .16) ** 2); ry2 = ry * (1 + .5 * math.exp(-((z - 1.08) / .14) ** 2))
        elif build == 'lanky': k = .88; ry2 = ry * .9
        elif build == 'wide': k = 1.18; ry2 = ry * 1.1
        else: ry2 = ry
        out.append((z, rx * k, ry2 if build != 'normal' else ry))
    return out
def body(C, kind, build='normal', letter=None, tie=False, sleeves_short=False, rolled=False, skirt=None, sneakers=False, stripes=None):
    R = torso_rings(build); wide = R[4][1] / .205
    tor = ring_loft("Torso", R, C['coat'], seg=28); mod_subsurf(tor, 1); B(tor, "chest")
    front = lambda z: -[r[2] for r in R if abs(r[0] - z) < .07][0] if any(abs(r[0] - z) < .07 for r in R) else -.13
    if kind in ('suit', 'labcoat', 'uniform', 'hawaii'):
        bm = bmesh.new(); v = [bm.verts.new(p) for p in ((0, -.136 * wide, 1.47), (.075, -.132 * wide, 1.46), (0, -.141 * wide, 1.22 if kind != 'hawaii' else 1.3), (-.075, -.132 * wide, 1.46))]
        bm.faces.new(v); B(mesh_obj("ShirtV", bm, [C.get('shirt', C['coat'])]), "chest")
        if tie: B(sweep("Tie", [(0, -.143 * wide, 1.44), (0, -.149 * wide, 1.3), (0, -.147 * wide, 1.2)], [(-.02, 0), (.02, 0), (.013, -.004), (-.013, -.004)], C.get('tie', M_DARK)), "chest")
        for sx in (1, -1):
            bm = bmesh.new(); pts = [(.075 * sx, -.134 * wide, 1.46), (.125 * sx, -.128 * wide, 1.43), (.03 * sx, -.142 * wide, 1.24), (0, -.142 * wide, 1.21)]
            vs = [bm.verts.new(p) for p in pts]; vs2 = [bm.verts.new((p[0], p[1] - .008, p[2])) for p in pts]
            bm.faces.new(vs); bm.faces.new(list(reversed(vs2)))
            for i in range(4): j = (i + 1) % 4; bm.faces.new((vs[i], vs[j], vs2[j], vs2[i]))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces); lp = mesh_obj("Lapel", bm, [C.get('coat2', C['coat'])]); B(lp, "chest")
        B(sweep("Collar", fillet_path([(.11, -.02, 1.47), (.09, .06, 1.5), (-.09, .06, 1.5), (-.11, -.02, 1.47)], .05, 4), rrect(.02, .045, .008, 2), C.get('coat2', C['coat'])), "chest")
        if kind != 'hawaii':
            for z in (1.13, 1.04): B(cyl_obj("Button", (0, front(z) - .004, z), .011, .011, .008, C.get('coat2', C['coat']), seg=12, rot=(math.pi / 2, 0, 0), bev=.002), "spine")
    if kind == 'uniform':
        B(ellipsoid("Belt", (0, 0, 1.0), (R[2][1] * 1.03, R[2][2] * 1.05, .028), C['coat2'], seg=24, rings=8), "spine")
        for sx in (1, -1): B(box_obj("Epaulette", (sx * .17, 0, 1.45), (.09, .1, .015), C['coat2'], bev=.006), "chest")
        B(box_obj("Badge", (.09, front(1.3) - .006, 1.32), (.035, .006, .045), M_GOLD, bev=.005), "chest")
    if kind == 'letterman':
        for z in (.87, 1.47): B(ring_loft("Rib", [(z - .02, R[0][1] * 1.02 if z < 1 else .09, R[0][2] * 1.02 if z < 1 else .075), (z + .02, R[0][1] * 1.02 if z < 1 else .085, R[0][2] * 1.02 if z < 1 else .07)], C['coat2'], seg=28, cap_lo=False, cap_hi=False), "chest")
        if letter:
            cu = bpy.data.curves.new("L", 'FONT'); cu.body = letter; cu.size = .12; cu.extrude = .006; cu.align_x = 'CENTER'
            to = bpy.data.objects.new("Letter", cu); link(to); to.rotation_euler = (math.pi / 2, 0, 0); to.location = (.1, front(1.3) - .006, 1.27)
            to.data.materials.append(C.get('letterM', C['coat2'])); lo = to_mesh_obj(to); B(lo, "chest")
        B(box_obj("Zip", (0, front(1.15) - .003, 1.15), (.008, .006, .55), M_METAL, bev=.002), "chest")
    if kind == 'track':
        B(box_obj("Zip", (0, front(1.15) - .003, 1.15), (.008, .006, .55), M_METAL, bev=.002), "chest")
    if kind == 'hoodie':
        B(box_obj("Pouch", (0, front(1.05) - .006, 1.05), (.22, .012, .12), C.get('coat2', C['coat']), bev=.02, seg=2), "spine")
        for sx in (1, -1): B(tube("String", [(sx * .04, front(1.4) - .01, 1.45), (sx * .045, front(1.3) - .012, 1.3)], .005, M_EYEW), "chest")
    if kind == 'overalls':
        B(box_obj("Bib", (0, front(1.2) - .006, 1.2), (.22, .014, .28), C['over'], bev=.02, seg=2), "chest")
        for sx in (1, -1): B(sweep("Strap", [(sx * .09, front(1.33) - .008, 1.33), (sx * .1, -.05, 1.47), (sx * .1, .1, 1.44), (sx * .09, .13, 1.2)], rrect(.035, .005, .002, 1), C['over']), "chest")
        B(ellipsoid("OverHips", (0, 0, .92), (R[0][1] * 1.04, R[0][2] * 1.06, .07), C['over'], seg=24, rings=10), "hips")
    if skirt:  # trench / lab coat / robe skirt
        B(ring_loft("Skirt", [(.95, R[0][1] * 1.02, R[0][2] * 1.02), (.8, R[0][1] * 1.12, R[0][2] * 1.12), (.6, R[0][1] * 1.25, R[0][2] * 1.24), (skirt, R[0][1] * 1.32, R[0][2] * 1.3)], C['coat'], seg=28, cap_lo=False, cap_hi=False), "hips")
    else: B(ellipsoid("Belt", (0, 0, .92), (R[0][1] * .98, R[0][2] * 1.02, .03), C.get('belt', M_DARK), seg=24, rings=8), "hips")
    # arms
    for s, x in (("L", 1), ("R", -1)):
        sx = x * (.2 * wide ** .5)
        B(ellipsoid("Shoulder", (sx, 0, 1.4), (.072, .074, .07), C.get('sleeve', C['coat']), seg=16, rings=10), "shoulder." + s)
        up = limb("UpperArm", (sx, 0, 1.4), (x * .235, .01, 1.15), .064, .054, C.get('sleeve', C['coat']), seg=16); B(up, "upperarm." + s)
        if sleeves_short:
            B(limb("ArmSkin", (x * .232, .008, 1.2), (x * .25, -.02, .93), .045, .04, C['skin'], seg=14), "forearm." + s)
            B(cyl_obj("Hem", (x * .232, .008, 1.2), .058, .058, .03, C.get('sleeve', C['coat']), seg=16, bev=.004), "upperarm." + s)
        elif rolled:
            B(limb("Forearm", (x * .235, .01, 1.14), (x * .245, -.01, 1.02), .052, .05, C.get('sleeve', C['coat']), seg=16), "forearm." + s)
            B(limb("ArmSkin", (x * .245, -.01, 1.03), (x * .25, -.02, .93), .043, .04, C['skin'], seg=14), "forearm." + s)
        else:
            B(limb("Forearm", (x * .235, .01, 1.14), (x * .25, -.02, .93), .054, .048, C.get('sleeve', C['coat']), seg=16), "forearm." + s)
            B(cyl_obj("Cuff", (x * .249, -.018, .925), .051, .051, .025, C.get('cuff', C.get('shirt', C['coat'])), seg=16, bev=.003), "forearm." + s)
        if stripes:
            B(sweep("Stripe", [(x * .27, .0, 1.41), (x * .292, .01, 1.15), (x * .3, -.02, .94)], rrect(.008, .02, .003, 1), stripes), "upperarm." + s)
        # Muppet hands: a felt mitt, three fingers, a thumb
        hm = C.get('hands', C['skin'])
        B(ellipsoid("Palm", (x * .253, -.03, .86), (.04, .05, .052), hm, seg=16, rings=10), "hand." + s)
        for k in range(3): B(limb("Finger", (x * (.24 + k * .013 + .004), -.045 + k * .012, .83), (x * (.24 + k * .014), -.05 + k * .012, .775), .014, .012, hm, seg=10), "hand." + s)
        B(limb("Thumb", (x * .236, -.06, .87), (x * .23, -.085, .835), .015, .013, hm, seg=10), "hand." + s)
        # legs
        B(limb("Thigh", (x * .1, 0, .9), (x * .1, -.005, .5), .086 * (1.1 if build == 'stout' else 1), .066, C['pants'], seg=16), "thigh." + s)
        B(limb("Shin", (x * .1, -.005, .5), (x * .1, .01, .12), .065, .056, C['pants'], seg=16), "shin." + s)
        if stripes: B(sweep("LegStripe", [(x * .186, .0, .88), (x * .165, .0, .5), (x * .156, .01, .14)], rrect(.006, .02, .002, 1), stripes), "thigh." + s)
        shoe = ring_loft("Shoe", [(.0, .058, .12, x * .1, -.045), (.04, .064, .135, x * .1, -.05), (.085, .056, .115, x * .1, -.035), (.12, .046, .07, x * .1, .0)], C.get('shoe', M_SHOE), seg=20)
        mod_subsurf(shoe, 1); B(shoe, "foot." + s)
        B(box_obj("Sole", (x * .1, -.06, .012), (.115, .245, .024 if sneakers else .014), M_EYEW if sneakers else M_SOLE, bev=.008, seg=2), "foot." + s)

# held props
def prop(kind, C):
    if kind == 'baton':
        B(limb("Baton", (-.27, -.08, .82), (-.27, -.32, 1.0), .016, .014, M_DARK, seg=10), "hand.R")
        B(cyl_obj("BatonGlow", (-.27, -.31, .995), .018, .018, .02, M_GLOWC, seg=12, rot=(math.radians(50), 0, 0), bev=0), "hand.R")
    elif kind == 'chain': B(ring_loft("Chain", [(1.3, .1, .07, 0, -.072), (1.312, .1, .07, 0, -.072)], M_GOLD, seg=28, cap_lo=False, cap_hi=False), "chest")
    elif kind == 'tablet':
        B(box_obj("Tablet", (.27, -.12, .9), (.17, .012, .23), M_DARK, bev=.01), "hand.L")
        B(box_obj("TabletScreen", (.27, -.127, .9), (.15, .004, .2), M_TABLET, bev=.006), "hand.L")
    elif kind == 'duffel':
        B(box_obj("Duffel", (.3, 0, .62), (.16, .45, .22), C.get('bag', M_BAG), bev=.07, seg=4), "hand.L")
        B(tube("DuffelStrap", [(.3, -.12, .72), (.27, -.03, .85), (.3, .12, .72)], .01, C.get('bag', M_BAG)), "hand.L")
    elif kind == 'umbrella':
        B(tube("UmbShaft", [(.26, -.04, .86), (.26, -.04, 2.05)], .008, M_DARK), "hand.L")
        um = revolve("Umbrella", [(0.0, 2.12), (.25, 2.08), (.48, 1.98), (.58, 1.9), (.575, 1.89), (0.0, 2.105)], M_UMB, seg=16, axis='Z'); um.data.transform(Matrix.Translation((.26, -.04, 0))); B(um, "hand.L")
    elif kind == 'lantern':
        B(tube("LanternPole", [(.26, -.06, .86), (.3, -.32, 1.08)], .007, M_BAG), "hand.L")
        ln = revolve("Lantern", [(0.0, -.1), (.05, -.09), (.075, -.04), (.08, 0.0), (.075, .04), (.05, .09), (0.0, .1)], M_LANTERN, seg=16, axis='Z'); ln.data.transform(Matrix.Translation((.3, -.32, .96))); B(ln, "hand.L")
    elif kind == 'cloak': B(ring_loft("MossCloak", [(1.48, .24, .16, 0, .02), (1.2, .28, .19, 0, .03), (.9, .3, .21, 0, .03)], M_MOSS, seg=24, cap_lo=False, cap_hi=False), "chest")
    elif kind == 'antenna':
        B(tube("Antenna", [(0.08, 0, 1.84), (0.1, 0, 1.98)], .004, M_METAL), "head")
        B(ellipsoid("AntennaTip", (0.1, 0, 1.99), (.012, .012, .012), M_GLOWR, seg=10, rings=8), "head")
    elif kind == 'pens':
        for k in range(3): B(cyl_obj("Pen", (.1 + k * .012, -.14, 1.35), .005, .005, .07, [M_GLOWR, M_EYEW, M_DARK][k], seg=8, bev=0), "chest")

# ------------------------------------------------------------------ shared materials
M_MOUTH = felt("Mouth", "#3a0a12", .9, .4); M_TONGUE = felt("Tongue", "#c84a5a", .8, .5)
M_EYEW = plastic("EyeWhite", "#f4f0e6", .25); M_PUPIL = plastic("Pupil", "#08060a", .1); M_DARK = plastic("DarkPlastic", "#141418", .35)
M_SHOE = plastic("Shoe", "#141010", .3); M_SOLE = plastic("Sole", "#2a2420", .8); M_METAL = plastic("Metal", "#9a9aa0", .3, 1.0); M_GOLD = plastic("Gold", "#ffc860", .22, 1.0)
M_GLOWR = plastic("GlowRed", "#ff2a3a", .3, emit="#ff2a3a", estr=6); M_GLOWC = plastic("GlowCyan", "#40e8ff", .3, emit="#40e8ff", estr=5)
M_TABLET = plastic("TabletScreen", "#20a0c0", .1, emit="#40c0e8", estr=2); M_BAG = felt("Bag", "#3a2a1a", .8, .3); M_UMB = plastic("Umbrella", "#101014", .3)
M_LANTERN = plastic("Lantern", "#ff6a2a", .7, emit="#ff7a30", estr=3); M_MOSS = felt("MossCloth", "#2a4a1a"); M_GOLDEYE = plastic("GoldEye", "#ffb020", .2)
M_LENS = plastic("Lens", "#101820", .05, alpha=.55); M_SHADES = plastic("Shades", "#08080c", .05)

# ------------------------------------------------------------------ the cast
def P_(K, **k): return {kk: (felt(K + "_" + kk, v) if isinstance(v, str) and v.startswith('#') else v) for kk, v in k.items()}
CAST = []
def char(K, build):
    CUR[0] = K; build(); CAST.append(K)

def cabbie():
    C = P_("cabbie", skin="#d8a07a", coat="#18181e", coat2="#ffb000", sleeve="#ffb000", pants="#2a2a34", hair="#2a1a14", cuff="#18181e", letterM="#18181e")
    H = {'w': .165, 'd': .17, 'h': .2, 'eyes': (.056, 1.745, .036, .62), 'nose': ('long', .05), 'ears': .045, 'brows': (.06, .014, .12)}
    head("cabbie", H, C); beard(H, 'stubble', felt("cabbie_stub", "#5a4a40")); cap(H, felt("cabbie_cap", "#ffb000"), felt("cabbie_capb", "#18181e"))
    body(C, 'letterman', letter='N', sneakers=True)
char("cabbie", cabbie)
def moss():
    C = P_("moss", skin="#9a6a48", coat="#c8b490", pants="#3a5a2a", over="#3a5a2a", hair="#efe8dc", shoe="#3a2418", noseM="#c84a3a", sleeve="#c8b490")
    H = {'w': .19, 'd': .18, 'h': .21, 'taper': .02, 'eyes': (.062, 1.75, .032, .42, (0, -.1)), 'nose': ('ball', .048, 1.7), 'ears': .05, 'brows': (.075, .03, -.2), 'top': 1.05}
    head("moss", H, C); hair(H, 'wild', C['hair']); beard(H, 'big', C['hair']); goggles(H, M_LENS, M_BAG)
    body(C, 'overalls', build='stout', rolled=True)
char("moss", moss)
def kiki():
    C = P_("kiki", skin="#f0c49a", coat="#ff3ec4", coat2="#c82a9a", pants="#1a1a24", hair="#141018", lid="#f0c49a")
    H = {'w': .15, 'd': .15, 'h': .175, 'cz': 1.705, 'eyes': (.056, 1.74, .047, .18, (.1, -.1)), 'nose': ('button', .02, 1.69), 'brows': (.04, .01, -.1)}
    head("kiki", H, C); hair(H, 'bob', C['hair']); hood(H, C['coat'], ears=True)
    body(C, 'hoodie', build='lanky', sneakers=True)
char("kiki", kiki)
def juno():
    C = P_("juno", skin="#e0b088", coat="#ece8e0", coat2="#d8d2c8", shirt="#3a8a5a", pants="#2a2a30", hair="#7a3418")
    H = {'w': .148, 'd': .16, 'h': .225, 'cz': 1.72, 'top': 1.1, 'eyes': (.052, 1.75, .03, .38), 'nose': ('long', .04), 'ears': .04, 'brows': (.045, .01, .05)}
    head("juno", H, C); hair(H, 'bun', C['hair']); glasses(H, H['eyes'], M_DARK, M_LENS)
    body(C, 'labcoat', skirt=.55); prop('pens', C)
char("juno", juno)
def fence():
    C = {**P_("fence", skin="#d8a888", pants="#e8dcc8", coat2="#c8b8a0", hair="#2a1810", shirt="#d8a888"), 'coat': pattern("fence_hawaii", 'hawaii', ['#0e7a7a', '#ff5ec4', '#ffd040', '#ff8a2a', '#fff0c0'])}
    H = {'w': .16, 'd': .19, 'h': .2, 'snout': 1.15, 'eyes': (.054, 1.75, .03, .55, (-.3, 0)), 'nose': ('long', .065, 1.7), 'ears': .045, 'brows': (.05, .012, .25), 'lidtilt': .3}
    head("fence", H, C); moustache(H, 'pencil', C['hair'])
    B(cyl_obj("CyberEye", (.054, surface_y(H, .054, 1.75) - .02, 1.75), .034, .03, .02, M_DARK, seg=20, rot=(math.pi / 2, 0, 0), bev=.004), "head")
    B(cyl_obj("CyberGlow", (.054, surface_y(H, .054, 1.75) - .031, 1.75), .016, .016, .004, M_GLOWR, seg=16, rot=(math.pi / 2, 0, 0), bev=0), "head")
    fedora(H, felt("fence_hat", "#e8dcc8"), felt("fence_brim", "#e8dcc8"), felt("fence_band", "#ff3ec4"))
    body(C, 'hawaii', sleeves_short=True); prop('chain', C)
char("fence", fence)
def vip():
    C = P_("vip", skin="#c8906a", coat="#f4f0e8", coat2="#e8e2d8", shirt="#ff3ec4", pants="#f4f0e8", hair="#ffd0f0", shoe="#f4f0e8")
    H = {'w': .158, 'd': .16, 'h': .2, 'eyes': (.055, 1.745, .036, .3), 'nose': ('button', .022), 'brows': (.04, .008, -.15)}
    head("vip", H, C); hair(H, 'mop', C['hair']); glasses(H, H['eyes'], M_GOLD, plastic("vip_star", "#ff3ec4", .1, alpha=.8), shape='star', r=.05)
    body(C, 'suit'); prop('chain', C)
char("vip", vip)
def guard():
    C = P_("guard", skin="#5a3a28", coat="#0e0e12", coat2="#1a1a20", shirt="#e8e4dc", pants="#0e0e12", hair="#0a0808", tie="#0e0e12")
    H = {'w': .2, 'd': .17, 'h': .2, 'taper': -.12, 'eyes': (.06, 1.745, .025, .6), 'nose': ('ball', .03), 'ears': .05, 'brows': (.07, .018, .05)}
    head("guard", H, C); hair(H, 'flattop', C['hair']); glasses(H, H['eyes'], M_DARK, M_SHADES, r=.042)
    body(C, 'suit', build='wide', tie=True); prop('umbrella', C)
char("guard", guard)
def robber():
    C = P_("robber", skin="#e0b090", coat="#5a5a66", pants="#5a5a66", sleeve="#5a5a66", bag="#2a2a30")
    mask('rabbit', {'a': felt("robber_fur", "#f0ece4", .9, .8), 'b': felt("robber_pink", "#f08a9a")})
    body(C, 'track', sneakers=True, stripes=felt("robber_stripe", "#f0ece4")); prop('duffel', C)
char("robber", robber)
def jacker():
    C = P_("jacker", skin="#c89070", coat="#121216", coat2="#c8302a", sleeve="#c8302a", pants="#1a1a20", letterM="#c8302a")
    mask('tiger', {'a': pattern("jacker_tiger", 'tiger', ['#e87a1a', '#100c08']), 'b': felt("jacker_white", "#f4ecdc")})
    body(C, 'letterman', letter='7', sneakers=True); prop('baton', C)
char("jacker", jacker)
def inspector():
    C = P_("inspector", skin="#b88868", coat="#6a7888", coat2="#2a3440", shirt="#d8dce0", pants="#2a3038", hair="#8a8a8a", tie="#2a3440")
    H = {'w': .16, 'd': .17, 'h': .19, 'eyes': (.05, 1.74, .022, .5), 'nose': ('long', .045, 1.68), 'ears': .045, 'brows': (.05, .012, .3)}
    head("inspector", H, C); moustache(H, 'walrus', C['hair']); cap(H, felt("inspector_cap", "#2a3440"), felt("inspector_brim", "#101418"))
    body(C, 'uniform', tie=True); prop('tablet', C)
char("inspector", inspector)
def android():
    C = P_("android", skin="#e8e8ee", coat="#d8dce4", coat2="#a8b0bc", shirt="#c8ccd4", pants="#c8ccd4", hands="#e8e8ee")
    B(box_obj("ScreenHead", (0, 0, 1.71), (.3, .24, .26), M_DARK, bev=.05, seg=4), "head")
    B(box_obj("ScreenFace", (0, -.121, 1.71), (.24, .004, .19), plastic("android_scr", "#06141a", .15, emit="#0a2a34", estr=1), bev=.03, seg=3), "head")
    for sx in (1, -1): B(box_obj("ScreenEye", (sx * .055, -.125, 1.735), (.04, .004, .05), M_GLOWC, bev=.014, seg=3), "eyes")
    B(box_obj("ScreenMouth", (0, -.125, 1.66), (.08, .004, .012), M_GLOWC, bev=.004), "jaw")
    body(C, 'suit', build='lanky'); prop('antenna', C)
char("android", android)
def exec_():
    C = P_("exec", skin="#e0b898", coat="#0e0e14", coat2="#1a1a22", shirt="#ffd36a", pants="#0e0e14", hair="#9a9aa2", tie="#0e0e14")
    H = {'w': .14, 'd': .16, 'h': .24, 'taper': .2, 'top': 1.08, 'eyes': (.05, 1.76, .028, .58, (0, -.3)), 'nose': ('long', .05), 'ears': .04, 'brows': (.045, .01, -.25), 'lidtilt': .2}
    head("exec", H, C); hair(H, 'slick', C['hair'])
    body(C, 'suit', build='lanky', tie=True); prop('chain', C)
char("exec", exec_)
def monk():
    C = P_("monk", skin="#6a7a5a", coat="#2a3a20", coat2="#1a2a14", pants="#1a2a14", lid="#4a5a3a")
    H = {'w': .16, 'd': .165, 'h': .2, 'eyes': (.05, 1.73, .024, .3), 'nose': ('ball', .03), 'glow': 1}
    head("monk", H, {**C, 'eyeW': M_GLOWC, 'pupil': M_GLOWC}); hood(H, C['coat'])
    body(C, 'labcoat', skirt=.12); prop('lantern', C); prop('cloak', C)
char("monk", monk)
# street people (also the crowd templates)
def pedA():
    C = P_("pedA", skin="#f0a8a0", coat="#3a3a48", coat2="#2a2a34", shirt="#e8e4dc", pants="#2a2a34", hair="#e85a2a", tie="#c83a3a")
    H = {'w': .17, 'd': .16, 'h': .19, 'eyes': (.06, 1.74, .038, .5), 'nose': ('ball', .035), 'brows': (.05, .012, 0)}
    head("pedA", H, C); hair(H, 'tuft', C['hair']); body(C, 'suit', tie=True)
char("pedA", pedA)
def pedB():
    C = {**P_("pedB", skin="#d8a080", pants="#e8dcc8", coat2="#e8dcc8", shirt="#d8a080"), 'coat': pattern("pedB_hawaii", 'hawaii', ['#c83a5a', '#ffd040', '#40c8e8', '#f4f0e0'])}
    mask('owl', {'a': felt("pedB_owl", "#7a5a3a", .9, .8), 'b': felt("pedB_owlface", "#e8dcc0")}); body(C, 'hawaii', sleeves_short=True)
char("pedB", pedB)
def pedC():
    C = P_("pedC", skin="#e0b090", coat="#1a3a8a", pants="#1a3a8a", sleeve="#1a3a8a")
    mask('pig', {'a': felt("pedC_pig", "#f0a0a8", .85, .6), 'b': felt("pedC_snout", "#e88a96")}); body(C, 'track', sneakers=True, stripes=felt("pedC_str", "#f4f0e8"))
char("pedC", pedC)
def pedD():
    C = P_("pedD", skin="#7a5038", coat="#3a7a3a", coat2="#2a5a2a", pants="#202024", hair="#141010")
    H = {'w': .16, 'd': .165, 'h': .195, 'eyes': (.055, 1.745, .034, .45, (.3, 0)), 'nose': ('button', .028), 'brows': (.045, .012, .1)}
    head("pedD", H, C); beanie(H, felt("pedD_beanie", "#ffb000")); body(C, 'hoodie', sneakers=True)
char("pedD", pedD)
def pedE():
    C = P_("pedE", skin="#e8c0a0", coat="#7a6a50", coat2="#5a4a38", shirt="#d8d0c0", pants="#2a2420", hair="#3a2a20")
    H = {'w': .155, 'd': .175, 'h': .21, 'snout': 1.1, 'eyes': (.052, 1.75, .03, .55, (-.2, -.2)), 'nose': ('long', .055), 'ears': .045, 'brows': (.05, .012, .2)}
    head("pedE", H, C); fedora(H, felt("pedE_hat", "#3a3028"), felt("pedE_brim", "#3a3028"), felt("pedE_band", "#141010")); body(C, 'suit', skirt=.5)
char("pedE", pedE)
def pedF():
    C = P_("pedF", skin="#e0b090", coat="#e8e4dc", coat2="#c8c0b4", shirt="#3a3a40", pants="#e8e4dc", tie="#ff3ec4")
    mask('horse', {'a': felt("pedF_horse", "#6a4428", .85, .5), 'b': felt("pedF_mane", "#1a1010")}); body(C, 'suit', tie=True)
char("pedF", pedF)

# ------------------------------------------------------------------ animation (same as v1: world-axis rotations into bone space)
PB = ARM.pose.bones
for pb in PB: pb.rotation_mode = 'QUATERNION'
def rot_world(n, axis, deg):
    b = ARM.data.bones[n]; ax = (b.matrix_local.to_3x3().inverted() @ Vector(axis)).normalized(); return Quaternion(ax, math.radians(deg))
def pose(frame, spec, loc=None):
    for pb in PB:
        q = Quaternion()
        for (ax, d) in spec.get(pb.name, []): q = rot_world(pb.name, ax, d) @ q
        pb.rotation_quaternion = q; pb.keyframe_insert("rotation_quaternion", frame=frame)
    w = Vector(loc or (0, 0, 0)); PB["hips"].location = ARM.data.bones["hips"].matrix_local.to_3x3().inverted() @ w; PB["hips"].keyframe_insert("location", frame=frame)
X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
def merge(*ds):
    o = {}
    for d in ds:
        for k, v in d.items(): o.setdefault(k, []).extend(v)
    return o
def relaxed(s=1.0): return {"upperarm.L": [(Y, -6 * s)], "upperarm.R": [(Y, 6 * s)], "forearm.L": [(X, -12)], "forearm.R": [(X, -12)]}
ACTIONS = {}
def action(name, frames):
    if ARM.animation_data is None: ARM.animation_data_create()
    act = bpy.data.actions.new(name); ARM.animation_data.action = act
    for f, spec, loc in frames: pose(f, spec, loc)
    ACTIONS[name] = act; tr = ARM.animation_data.nla_tracks.new(); tr.name = name
    st = tr.strips.new(name, int(frames[0][0]), act); ARM.animation_data.action = None
# puppets bob and lean more than people do: a little theatrical
action("Idle", [(1, merge(relaxed(), {"chest": [(X, 2)], "head": [(Z, 7), (Y, 3)]}), None),
                (49, merge(relaxed(1.4), {"chest": [(X, -1.5)], "head": [(Z, -9), (X, 4), (Y, -3)], "hips": [(Y, 2.5)], "spine": [(Y, -2.5)]}), (0, 0, -.008)),
                (97, merge(relaxed(), {"chest": [(X, 2)], "head": [(Z, 7), (Y, 3)]}), None)])
def walk_pose(ph):
    s = math.sin(ph * 2 * math.pi); c = math.cos(ph * 2 * math.pi)
    return {"thigh.L": [(X, -28 * s)], "thigh.R": [(X, 28 * s)], "shin.L": [(X, 34 * max(0, c) + 6)], "shin.R": [(X, 34 * max(0, -c) + 6)],
            "foot.L": [(X, -10 * s)], "foot.R": [(X, 10 * s)], "upperarm.L": [(X, 24 * s), (Y, -7)], "upperarm.R": [(X, -24 * s), (Y, 7)],
            "forearm.L": [(X, -20 - 10 * max(0, -s))], "forearm.R": [(X, -20 - 10 * max(0, s))], "hips": [(Z, 7 * s), (Y, 3 * s)], "chest": [(Z, -8 * s), (X, 4)], "head": [(Z, 3 * s), (Y, -4 * s)]}
action("Walk", [(1 + k * 3, walk_pose(k / 8), (0, 0, -.03 * abs(math.cos(k / 8 * 2 * math.pi)) + .012)) for k in range(9)])
action("Talk", [(1, merge(relaxed(), {"forearm.R": [(X, -55)], "upperarm.R": [(X, -12)], "head": [(X, 5), (Y, 4)]}), None),
                (13, merge(relaxed(), {"forearm.R": [(X, -80), (Z, -25)], "upperarm.R": [(X, -24), (Y, 12)], "forearm.L": [(X, -45)], "head": [(X, -4), (Z, 7), (Y, -5)], "chest": [(Z, 5)]}), None),
                (25, merge(relaxed(), {"forearm.R": [(X, -50)], "upperarm.R": [(X, -8)], "forearm.L": [(X, -70), (Z, 18)], "upperarm.L": [(X, -18)], "head": [(X, 6), (Z, -6), (Y, 4)]}), None),
                (37, merge(relaxed(), {"forearm.R": [(X, -72)], "upperarm.R": [(X, -18)], "head": [(X, -3), (Y, -3)], "chest": [(Z, -4)]}), None),
                (49, merge(relaxed(), {"forearm.R": [(X, -55)], "upperarm.R": [(X, -12)], "head": [(X, 5), (Y, 4)]}), None)])
def wave_pose(k): return {"upperarm.R": [(Y, 150)], "forearm.R": [(Y, 28 * k)], "hand.R": [(Y, 12 * k)], "upperarm.L": [(Y, -6)], "forearm.L": [(X, -12)], "head": [(Z, -10), (Y, 8 * k)], "chest": [(Y, -5)]}
action("Wave", [(1 + i * 6, wave_pose(1 if i % 2 == 0 else -1), None) for i in range(5)])
def knock_pose(k): return {"upperarm.R": [(X, -70), (Y, 8)], "forearm.R": [(X, -55 - 18 * k)], "hand.R": [(X, -10)], "chest": [(X, 10)], "head": [(X, 6)], "upperarm.L": [(Y, -6)], "forearm.L": [(X, -15)]}
action("Knock", [(1, knock_pose(0), None), (4, knock_pose(1), None), (7, knock_pose(0), None), (10, knock_pose(1), None), (13, knock_pose(0), None), (21, knock_pose(0), None)])
LEAN = {"spine": [(X, 14)], "chest": [(X, 16)], "neck": [(X, -8)], "head": [(X, -10)], "upperarm.R": [(X, -60), (Y, 15)], "forearm.R": [(X, -80)], "upperarm.L": [(X, -30)], "forearm.L": [(X, -60)], "thigh.L": [(X, -6)], "shin.L": [(X, 8)]}
action("Lean", [(1, LEAN, None), (49, merge(LEAN, {"head": [(Z, 5), (Y, 4)]}), (0, 0, -.006)), (97, LEAN, None)])
SHR = {"shoulder.L": [(Y, -14)], "shoulder.R": [(Y, 14)], "upperarm.L": [(Y, -25)], "upperarm.R": [(Y, 25)], "forearm.L": [(X, -80), (Z, 30)], "forearm.R": [(X, -80), (Z, -30)], "head": [(Y, 10), (X, -5)]}
action("Shrug", [(1, relaxed(), None), (10, SHR, (0, 0, .012)), (24, SHR, (0, 0, .012)), (36, relaxed(), None)])

# ------------------------------------------------------------------ export
path = os.path.join(ASSETS, "chars.glb")
for o in sc.objects: o.select_set(False)
ARM.select_set(True)
for o in PARTS: o.select_set(True)
bpy.context.view_layer.objects.active = ARM
bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_apply=False, export_yup=True, export_materials='EXPORT', export_image_format='AUTO',
                          export_skins=True, export_animations=True, export_animation_mode='NLA_TRACKS', export_force_sampling=True, export_def_bones=False)
tris = {k: sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in v) for k, v in BY.items()}

# ------------------------------------------------------------------ lineup: the whole cast, posed
ACT_FOR = ["Idle", "Talk", "Shrug", "Wave", "Idle", "Talk", "Idle", "Shrug", "Talk", "Idle", "Wave", "Talk", "Idle", "Idle", "Talk", "Shrug", "Wave", "Idle", "Talk"]
for i, K in enumerate(CAST):
    a2 = ARM.copy(); a2.data = ARM.data; link(a2)
    row, col = divmod(i, 10); a2.location = (-4.5 + col * 1.0, row * 1.8, 0)
    a2.animation_data_create(); a2.animation_data.action = ACTIONS[ACT_FOR[i % len(ACT_FOR)]]
    for tr in list(a2.animation_data.nla_tracks): a2.animation_data.nla_tracks.remove(tr)
    for o in BY[K]:
        c = o.copy(); link(c); c.parent = a2; c.matrix_parent_inverse = Matrix.Identity(4)
        for md in c.modifiers:
            if md.type == 'ARMATURE': md.object = a2
for o in PARTS: o.hide_render = True
sc.frame_set(16)
cam = studio(sc, target=(0, 1, 1.0), samples=64, res=(1920, 1080))
R_DIR = os.path.join(ASSETS, "renders")
shot_at(sc, cam, os.path.join(R_DIR, "cast_a.png"), (0.4, -8.6, 1.9), (0, .6, 1.15), 42)
shot_at(sc, cam, os.path.join(R_DIR, "cast_b.png"), (-2.7, -2.2, 1.75), (-3.0, 0, 1.6), 40)
shot_at(sc, cam, os.path.join(R_DIR, "cast_c.png"), (1.8, -2.2, 1.75), (1.5, 0, 1.6), 40)
out({"tris": tris, "cast": CAST, "actions": list(ACTIONS), "glb": os.path.getsize(path), "t": time.time() - T0})
