# Night Shift block kit: Minecraft blocks x Jazzpunk deadpan x Hotline Miami masks and 80s jackets.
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

MZ = 1.645
# ------------------------------------------------------------------ block kit (Minecraft x Jazzpunk x Hotline Miami)
def pixtex(name, kind, cols, n=16):
    """a pixel-art print, sampled with hard pixels"""
    img = bpy.data.images.new(name, n, n); C = [srgb(c) for c in cols]; px = []
    import random; rnd = random.Random(hash(name) & 0xffff)
    grid = [[0] * n for _ in range(n)]
    if kind == 'hawaii':
        for _ in range(7):
            x, y = rnd.randrange(n), rnd.randrange(n); c = 1 + rnd.randrange(len(C) - 2)
            for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)): grid[(y + dy) % n][(x + dx) % n] = c
            grid[y][x] = len(C) - 1
        for _ in range(5):
            x, y = rnd.randrange(n), rnd.randrange(n)
            for k in range(3): grid[(y + k) % n][(x + k) % n] = len(C) - 2 if len(C) > 3 else 1
    elif kind == 'tiger':
        for y in range(n):
            for x in range(n):
                if (y + (x // 3) % 2) % 4 == 0: grid[y][x] = 1
    elif kind == 'check':
        for y in range(n):
            for x in range(n): grid[y][x] = ((x // 2) + (y // 2)) % 2
    elif kind == 'stripe':
        for y in range(n):
            for x in range(n): grid[y][x] = 1 if x % 4 == 0 else 0
    for y in range(n):
        for x in range(n): c = C[grid[y][x]]; px += [c[0], c[1], c[2], 1.0]
    img.pixels = px; img.pack()
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree
    b = nt.nodes.get("Principled BSDF"); t = nt.nodes.new("ShaderNodeTexImage"); t.image = img; t.interpolation = 'Closest'
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .75
    return m

def blk(name, c, s, m, bone_, bev=.014, uv=False, rot=None):
    bm = bmesh.new()
    if uv: bm.loops.layers.uv.new("UVMap")
    bmesh.ops.create_cube(bm, size=1.0, calc_uvs=uv)
    for v in bm.verts: v.co = Vector((v.co.x * s[0], v.co.y * s[1], v.co.z * s[2]))
    ob = mesh_obj(name, bm, [m]); ob.location = c
    if rot: ob.rotation_euler = rot
    if bev: mod_bevel(ob, bev, 2, 30)
    mod_wn(ob); smooth(ob, 30)
    return B(ob, bone_)

M_MOUTH = plastic("Mouth", "#3a0a12", .7); M_TONGUE = plastic("Tongue", "#c84a5a", .6)
M_EYEW = plastic("EyeWhite", "#f4f0e6", .35); M_PUPIL = plastic("Pupil", "#08060a", .3); M_DARK = plastic("DarkPlastic", "#141418", .4)
M_SHOE = plastic("Shoe", "#141010", .4); M_SOLE = plastic("Sole", "#2a2420", .8); M_METAL = plastic("Metal", "#9a9aa0", .3, 1.0); M_GOLD = plastic("Gold", "#ffc860", .25, 1.0)
M_GLOWR = plastic("GlowRed", "#ff2a3a", .3, emit="#ff2a3a", estr=6); M_GLOWC = plastic("GlowCyan", "#40e8ff", .3, emit="#40e8ff", estr=5)
M_TABLET = plastic("TabletScreen", "#20a0c0", .2, emit="#40c0e8", estr=2); M_BAG = plastic("Bag", "#3a2a1a", .8); M_UMB = plastic("Umbrella", "#101014", .35)
M_LANTERN = plastic("Lantern", "#ff6a2a", .7, emit="#ff7a30", estr=3); M_MOSS = plastic("MossCloth", "#2a4a1a", .9); M_GOLDEYE = plastic("GoldEye", "#ffb020", .3)
M_LENS = plastic("Lens", "#101820", .05, alpha=.55); M_SHADES = plastic("Shades", "#08080c", .08)

# head layout (shared by every block head so the jaw hinge lines up): a .36 cube, mouth line at 1.645
HW, HD, HZ0, HZ1 = .36, .34, 1.54, 1.9
FY = -HD / 2                       # the face plane
def head(H, C):
    sk = C['skin']; w = H.get('w', HW); d = H.get('d', HD); top = H.get('top', HZ1)
    blk("HeadTop", (0, 0, (MZ + top) / 2), (w, d, top - MZ), sk, "head", bev=.03)
    blk("Jaw", (0, 0, (HZ0 + MZ) / 2 - .002), (w * H.get('jaw', 1.0), d * .98, MZ - HZ0 - .004), sk, "jaw", bev=.03)
    blk("MouthIn", (0, .02, MZ - .02), (w * .82, d * .8, .04), M_MOUTH, "head", bev=0)
    blk("Tongue", (0, -.03, MZ - .03), (w * .45, d * .4, .02), M_TONGUE, "jaw", bev=.006)
    fy = -d / 2 - .004
    # eyes: dot / wide / sleepy / glow, all flat and deadpan
    ex, ez, es = H.get('eyes', (.075, 1.75, .05)); style = H.get('eyestyle', 'wide')
    for sx in (1, -1):
        x = sx * ex
        if style == 'dot': blk("Eye", (x, fy, ez), (es * .7, .01, es * .7), M_PUPIL, "eyes", bev=.004)
        elif style == 'glow': blk("Eye", (x, fy, ez), (es, .01, es * .5), M_GLOWC, "eyes", bev=.004)
        else:
            blk("EyeWhite", (x, fy, ez), (es * 1.3, .01, es), M_EYEW, "eyes", bev=.004)
            px_ = H.get('look', 0) * es * .3
            blk("Pupil", (x + px_, fy - .006, ez - es * .1), (es * .55, .01, es * .55), M_PUPIL, "eyes", bev=.003)
            if style == 'sleepy': blk("Lid", (x, fy - .009, ez + es * .3), (es * 1.4, .012, es * .55), C.get('lid', sk), "eyes", bev=.003)
    br = H.get('brows')
    if br:
        for sx in (1, -1): blk("Brow", (sx * ex, fy - .006, ez + es * .9), (es * 1.5, .014, br[0]), C.get('hair', M_DARK), "head", bev=.004, rot=(0, sx * br[1], 0))
    n = H.get('nose')
    if n:  # a block nose: Jazzpunk length
        blk("Nose", (0, fy - n[1] / 2, n[2] if len(n) > 2 else 1.69), (n[0], n[1], n[0] * 1.1), C.get('noseM', sk), "head", bev=.01)
    blk("MouthLine", (0, fy - .002, MZ - .028), (H.get('mouthw', .12), .01, .016), M_MOUTH, "jaw", bev=.003)
    if H.get('ears', 1):
        for sx in (1, -1): blk("Ear", (sx * (w / 2 + .015), .01, 1.71), (.03, .07, .08), sk, "head", bev=.008)
    if H.get('blush'):
        for sx in (1, -1): blk("Blush", (sx * (ex + .04), fy - .002, 1.675), (.05, .006, .025), C['blush'], "head", bev=.002)

def hair(H, kind, m):
    w = H.get('w', HW); d = H.get('d', HD); top = H.get('top', HZ1)
    if kind == 'cap':     # a short voxel crop with a fringe
        blk("Hair", (0, .01, top + .025), (w + .02, d + .02, .06), m, "head", bev=.012)
        blk("Fringe", (0, -d / 2 - .005, top - .03), (w + .02, .03, .07), m, "head", bev=.008)
        blk("HairBack", (0, d / 2 + .008, (top + 1.66) / 2), (w + .02, .03, top - 1.66), m, "head", bev=.008)
    elif kind == 'flattop': blk("Hair", (0, .01, top + .07), (w + .01, d + .01, .14), m, "head", bev=.01)
    elif kind == 'mohawk':
        for k in range(5): blk("Hawk", (0, -d / 2 + .05 + k * .065, top + .06 + (.03 if k in (1, 2) else 0)), (.05, .06, .12), m, "head", bev=.008)
    elif kind == 'wild':  # Moss's white explosion
        import random; rr = random.Random(3)
        for k in range(18):
            a = k / 18 * 2 * math.pi
            blk("Tuft", (math.cos(a) * (w / 2 + .02), math.sin(a) * (d / 2) + .02, top - .02 + rr.random() * .06), (.08, .08, .08), m, "head", bev=.012, rot=(rr.random(), rr.random(), rr.random()))
    elif kind == 'bob':
        blk("Hair", (0, .02, top + .02), (w + .04, d + .04, .06), m, "head", bev=.012)
        for sx in (1, -1): blk("HairSide", (sx * (w / 2 + .02), .02, 1.7), (.04, d + .02, .3), m, "head", bev=.01)
        blk("HairBack", (0, d / 2 + .02, 1.72), (w + .04, .04, .32), m, "head", bev=.01)
        blk("Fringe", (0, -d / 2 - .012, top - .035), (w + .04, .025, .08), m, "head", bev=.008)
    elif kind == 'slick':
        blk("Hair", (0, .025, top + .015), (w + .01, d - .01, .035), m, "head", bev=.01)
        blk("HairBack", (0, d / 2 + .006, 1.78), (w + .01, .02, .2), m, "head", bev=.006)
    elif kind == 'bun':
        hair(H, 'cap', m); blk("Bun", (0, d / 2 + .02, top + .02), (.12, .1, .1), m, "head", bev=.02)
    elif kind == 'mop':
        blk("Hair", (0, .03, top + .05), (w + .12, d + .1, .14), m, "head", bev=.03)
        for sx in (1, -1): blk("HairSide", (sx * (w / 2 + .05), .04, 1.66), (.09, d + .06, .42), m, "head", bev=.025)
        blk("HairBack", (0, d / 2 + .05, 1.66), (w + .1, .09, .44), m, "head", bev=.025)
        blk("Fringe", (0, -d / 2 - .03, top - .02), (w + .1, .06, .1), m, "head", bev=.015)
def beard(H, kind, m):
    w = H.get('w', HW); d = H.get('d', HD)
    if kind == 'big':
        blk("Beard", (0, -d / 2 - .03, 1.56), (w + .04, .07, .2), m, "jaw", bev=.02)
        for sx in (1, -1): blk("BeardSide", (sx * (w / 2 + .015), -.04, 1.6), (.04, d * .7, .16), m, "jaw", bev=.012)
    elif kind == 'stubble': blk("Stubble", (0, -d / 2 - .003, 1.585), (w * .9, .008, .09), m, "jaw", bev=.004)
def moustache(H, kind, m):
    d = H.get('d', HD)
    if kind == 'pencil': blk("Moustache", (0, -d / 2 - .008, MZ + .012), (.11, .012, .012), m, "head", bev=.003)
    elif kind == 'walrus': blk("Moustache", (0, -d / 2 - .02, MZ + .005), (.16, .04, .045), m, "head", bev=.012)

def cap(H, m, m2):
    w = H.get('w', HW); d = H.get('d', HD); top = H.get('top', HZ1)
    blk("Cap", (0, .005, top + .04), (w + .03, d + .03, .1), m, "head", bev=.02)
    blk("CapBrim", (0, -d / 2 - .08, top - .005), (w * .85, .17, .02), m2, "head", bev=.006)
def fedora(H, m, m2, band):
    w = H.get('w', HW); d = H.get('d', HD); top = H.get('top', HZ1)
    blk("FedoraBrim", (0, 0, top + .005), (w + .22, d + .22, .025), m2, "head", bev=.008)
    blk("Fedora", (0, 0, top + .085), (w * .82, d * .82, .15), m, "head", bev=.02)
    blk("FedoraBand", (0, 0, top + .035), (w * .84, d * .84, .035), band, "head", bev=.005)
def beanie(H, m):
    w = H.get('w', HW); d = H.get('d', HD); top = H.get('top', HZ1)
    blk("Beanie", (0, .005, top + .03), (w + .04, d + .04, .14), m, "head", bev=.02)
    blk("Pompom", (0, .005, top + .14), (.08, .08, .08), m, "head", bev=.02)
def hood(H, m, ears=False):
    w = H.get('w', HW); d = H.get('d', HD); top = H.get('top', HZ1); t = .045
    blk("HoodTop", (0, .02, top + t / 2), (w + 2 * t, d + t, t), m, "head", bev=.015)
    blk("HoodBack", (0, d / 2 + t / 2, (top + 1.48) / 2), (w + 2 * t, t, top - 1.48), m, "head", bev=.015)
    for sx in (1, -1): blk("HoodSide", (sx * (w / 2 + t / 2), 0, (top + 1.5) / 2), (t, d + .02, top - 1.5), m, "head", bev=.015)
    if ears:
        for sx in (1, -1): blk("HoodEar", (sx * w * .32, .02, top + t + .05), (.09, .05, .1), m, "head", bev=.02, rot=(0, sx * .5, 0))
def glasses(H, m_frame, m_lens, shape='square'):
    ex, ez, es = H.get('eyes', (.075, 1.75, .05)); fy = -H.get('d', HD) / 2 - .016
    for sx in (1, -1):
        if shape == 'star':
            pts = [(math.cos(k / 10 * 2 * math.pi + math.pi / 2) * (.06 if k % 2 == 0 else .03), math.sin(k / 10 * 2 * math.pi + math.pi / 2) * (.06 if k % 2 == 0 else .03)) for k in range(10)]
            bm = bmesh.new(); vs = [bm.verts.new((sx * ex + p[0], fy, ez + p[1])) for p in pts]; bm.faces.new(vs)
            o = mesh_obj("Lens", bm, [m_lens]); s_ = o.modifiers.new("S", 'SOLIDIFY'); s_.thickness = .01; B(o, "head")
        else:
            blk("Frame", (sx * ex, fy + .004, ez), (es * 1.9, .012, es * 1.4), m_frame, "head", bev=.004)
            blk("Lens", (sx * ex, fy - .003, ez), (es * 1.6, .01, es * 1.1), m_lens, "head", bev=.003)
    blk("Bridge", (0, fy, ez + .01), (ex * .8, .012, .014), m_frame, "head", bev=.003)
def goggles(H, m_lens, m_strap):
    w = H.get('w', HW); d = H.get('d', HD); top = H.get('top', HZ1); z = top - .04
    blk("GoggleStrap", (0, 0, z), (w + .02, d + .02, .03), m_strap, "head", bev=.006)
    for sx in (1, -1): blk("Goggle", (sx * .07, -d / 2 - .025, z), (.1, .05, .07), m_lens, "head", bev=.012)

def mask(kind, Cm):
    w, d = HW + .02, HD + .02; fy = -d / 2 - .004
    if kind == 'rabbit':
        blk("Mask", (0, 0, 1.72), (w, d, .38), Cm['a'], "head", bev=.035)
        for sx in (1, -1):
            blk("Ear", (sx * .09, .02, 2.04), (.08, .05, .28), Cm['a'], "head", bev=.02, rot=(0, sx * -.08, 0))
            blk("EarIn", (sx * .09, -.006, 2.04), (.04, .02, .2), Cm['b'], "head", bev=.008, rot=(0, sx * -.08, 0))
            blk("Eye", (sx * .085, fy, 1.77), (.05, .01, .06), M_PUPIL, "head", bev=.005)
        blk("Nose", (0, fy - .01, 1.7), (.06, .03, .04), Cm['b'], "head", bev=.008)
        blk("Teeth", (0, fy - .004, 1.635), (.06, .012, .05), M_EYEW, "head", bev=.005)
    elif kind == 'tiger':
        blk("Mask", (0, 0, 1.72), (w + .02, d, .37), Cm['a'], "head", bev=.03, uv=True)
        blk("Muzzle", (0, fy - .03, 1.65), (.2, .08, .12), Cm['b'], "head", bev=.02)
        blk("Nose", (0, fy - .07, 1.69), (.06, .02, .04), M_DARK, "head", bev=.008)
        for sx in (1, -1):
            blk("Ear", (sx * .14, .03, 1.93), (.08, .05, .08), Cm['a'], "head", bev=.015, uv=True)
            blk("Eye", (sx * .085, fy, 1.77), (.06, .01, .03), M_GOLDEYE, "head", bev=.004)
            blk("Pupil", (sx * .085, fy - .006, 1.77), (.02, .01, .03), M_PUPIL, "head", bev=.002)
    elif kind == 'pig':
        blk("Mask", (0, 0, 1.72), (w, d, .36), Cm['a'], "head", bev=.035)
        blk("Snout", (0, fy - .035, 1.68), (.14, .07, .1), Cm['b'], "head", bev=.02)
        for sx in (1, -1):
            blk("Nostril", (sx * .03, fy - .072, 1.68), (.025, .01, .04), M_DARK, "head", bev=.004)
            blk("Ear", (sx * .14, .0, 1.92), (.1, .03, .08), Cm['a'], "head", bev=.012, rot=(0, sx * .6, 0))
            blk("Eye", (sx * .08, fy, 1.78), (.035, .01, .035), M_PUPIL, "head", bev=.004)
    elif kind == 'owl':
        blk("Mask", (0, 0, 1.72), (w + .03, d, .38), Cm['a'], "head", bev=.035)
        for sx in (1, -1):
            blk("EyeDisc", (sx * .085, fy - .004, 1.76), (.14, .012, .14), Cm['b'], "head", bev=.02)
            blk("Eye", (sx * .085, fy - .012, 1.76), (.07, .01, .07), M_GOLDEYE, "head", bev=.01)
            blk("Pupil", (sx * .085, fy - .018, 1.76), (.035, .01, .035), M_PUPIL, "head", bev=.005)
            blk("Tuft", (sx * .15, 0, 1.95), (.07, .06, .12), Cm['a'], "head", bev=.015, rot=(0, sx * -.4, 0))
        blk("Beak", (0, fy - .04, 1.67), (.05, .08, .07), M_GOLDEYE, "head", bev=.012, rot=(-.4, 0, 0))
    elif kind == 'horse':
        blk("Mask", (0, .02, 1.78), (.26, .3, .36), Cm['a'], "head", bev=.03)
        blk("Snout", (0, -.24, 1.66), (.2, .26, .17), Cm['a'], "head", bev=.03)
        blk("NoseTip", (0, -.37, 1.66), (.18, .02, .12), M_DARK, "head", bev=.008)
        for sx in (1, -1):
            blk("Eye", (sx * .131, -.06, 1.82), (.01, .05, .05), M_PUPIL, "head", bev=.004)
            blk("Ear", (sx * .07, .06, 2.02), (.05, .04, .12), Cm['a'], "head", bev=.012)
        for k in range(4): blk("Mane", (0, .18 - k * .0, 1.95 - k * .1), (.06, .06, .12), Cm['b'], "head", bev=.01)

# ------------------------------------------------------------------ bodies: blocks
def body(C, kind, build='normal', letter=None, tie=False, sleeves_short=False, rolled=False, skirt=None, sneakers=False, stripes=None):
    W = {'stout': .46, 'lanky': .36, 'wide': .5}.get(build, .4); D = {'stout': .3, 'lanky': .2, 'wide': .26}.get(build, .22)
    fy = -D / 2 - .004; coat = C['coat']; uv = coat.node_tree.nodes.get("Image Texture") is not None if coat.use_nodes else False
    blk("Chest", (0, 0, 1.25), (W, D, .46), coat, "chest", bev=.025, uv=uv)
    blk("Belly", (0, 0, 1.0), (W * (1.06 if build == 'stout' else .96), D * (1.15 if build == 'stout' else 1), .2), coat if kind not in ('overalls',) else C['over'], "spine", bev=.025, uv=uv)
    blk("Hips", (0, 0, .87), (W * .94, D * .96, .1), C.get('belt', M_DARK) if not skirt else coat, "hips", bev=.015)
    if kind in ('suit', 'uniform', 'labcoat'):
        blk("Shirt", (0, fy, 1.3), (.1, .01, .3), C.get('shirt', M_EYEW), "chest", bev=.003)
        if tie: blk("Tie", (0, fy - .008, 1.27), (.04, .012, .3), C.get('tie', M_DARK), "chest", bev=.004)
        for sx in (1, -1): blk("Lapel", (sx * .07, fy - .004, 1.36), (.05, .012, .22), C.get('coat2', coat), "chest", bev=.004, rot=(0, sx * .3, 0))
        for z in (1.12, 1.04): blk("Button", (0, fy - .006, z), (.02, .01, .02), C.get('coat2', M_DARK), "spine", bev=.003)
    if kind == 'hawaii':
        blk("ShirtV", (0, fy, 1.4), (.1, .01, .14), C['skin'], "chest", bev=.003)
        for sx in (1, -1): blk("Collar", (sx * .07, fy - .004, 1.44), (.08, .012, .06), coat, "chest", bev=.004, uv=True, rot=(0, sx * .5, 0))
    if kind == 'uniform':
        blk("Belt", (0, 0, 1.0), (W * 1.0, D * 1.08, .04), C['coat2'], "spine", bev=.006)
        for sx in (1, -1): blk("Epaulette", (sx * W * .4, 0, 1.485), (.1, .12, .02), C['coat2'], "chest", bev=.005)
        blk("Badge", (.1, fy - .006, 1.34), (.04, .01, .05), M_GOLD, "chest", bev=.006)
    if kind == 'letterman':
        blk("Rib", (0, 0, .91), (W * .98, D * 1.06, .04), C['coat2'], "spine", bev=.006)
        blk("Zip", (0, fy - .002, 1.15), (.012, .008, .55), M_METAL, "chest", bev=.002)
        if letter:
            cu = bpy.data.curves.new("L", 'FONT'); cu.body = letter; cu.size = .13; cu.extrude = .006; cu.align_x = 'CENTER'
            to = bpy.data.objects.new("Letter", cu); link(to); to.rotation_euler = (math.pi / 2, 0, 0); to.location = (.1, fy - .006, 1.27)
            to.data.materials.append(C.get('letterM', C['coat2'])); B(to_mesh_obj(to), "chest")
    if kind == 'track':
        blk("Zip", (0, fy - .002, 1.15), (.012, .008, .55), M_METAL, "chest", bev=.002)
        blk("Collar", (0, 0, 1.49), (W * .55, D * .8, .05), coat, "chest", bev=.01)
    if kind == 'hoodie':
        blk("Pouch", (0, fy - .006, 1.03), (.26, .015, .12), C.get('coat2', coat), "spine", bev=.01)
        for sx in (1, -1): blk("String", (sx * .045, fy - .008, 1.38), (.012, .01, .12), M_EYEW, "chest", bev=.002)
    if kind == 'overalls':
        blk("Bib", (0, fy - .006, 1.22), (.24, .014, .3), C['over'], "chest", bev=.008)
        for sx in (1, -1): blk("Strap", (sx * .1, 0, 1.47), (.04, D + .02, .02), C['over'], "chest", bev=.004)
    if skirt:
        blk("Skirt", (0, 0, (.86 + skirt) / 2), (W * 1.06, D * 1.15, .86 - skirt), coat, "hips", bev=.02)
    # arms: Minecraft blocks hinged at the elbow; hands are cubes
    sleeve = C.get('sleeve', coat); aw = .13 if build != 'stout' else .145
    for s, x in (("L", 1), ("R", -1)):
        ax = x * (W / 2 + aw / 2 + .005)
        blk("UpperArm", (ax, 0, 1.33), (aw, aw, .26), sleeve, "upperarm." + s, bev=.02, uv=uv and sleeve is coat)
        if sleeves_short or rolled:
            blk("Forearm", (ax, -.005, 1.06), (aw * .9, aw * .9, .26), C['skin'], "forearm." + s, bev=.018)
            if rolled: blk("Roll", (ax, -.005, 1.17), (aw * 1.02, aw * 1.02, .05), sleeve, "forearm." + s, bev=.01)
        else:
            blk("Forearm", (ax, -.005, 1.07), (aw * .95, aw * .95, .26), sleeve, "forearm." + s, bev=.018, uv=uv and sleeve is coat)
            blk("Cuff", (ax, -.005, .955), (aw * 1.0, aw * 1.0, .03), C.get('cuff', C.get('shirt', sleeve)), "forearm." + s, bev=.006)
        blk("Hand", (ax, -.01, .87), (.1, .11, .12), C.get('hands', C['skin']), "hand." + s, bev=.02)
        if stripes:
            blk("Stripe", (ax + x * (aw / 2 + .002), 0, 1.2), (.008, .03, .5), stripes, "upperarm." + s, bev=.002)
        # legs
        lw = .17 if build != 'stout' else .19
        blk("Thigh", (x * .1, 0, .66), (lw, lw * 1.05, .42), C['pants'], "thigh." + s, bev=.02)
        blk("Shin", (x * .1, 0, .28), (lw * .95, lw, .36), C['pants'], "shin." + s, bev=.02)
        if stripes: blk("LegStripe", (x * (.1 + lw / 2 + .002), 0, .5), (.008, .03, .76), stripes, "thigh." + s, bev=.002)
        blk("Shoe", (x * .1, -.04, .06), (.17, .26, .1), C.get('shoe', M_SHOE), "foot." + s, bev=.025)
        blk("Sole", (x * .1, -.04, .012), (.175, .265, .024), M_EYEW if sneakers else M_SOLE, "foot." + s, bev=.006)

def prop(kind, C):
    if kind == 'baton': blk("Baton", (-.28, -.18, .9), (.035, .32, .035), M_DARK, "hand.R", bev=.008, rot=(.5, 0, 0)); blk("BatonGlow", (-.28, -.31, .98), (.04, .03, .04), M_GLOWC, "hand.R", bev=.006)
    elif kind == 'chain':
        for k in range(9): blk("Chain", (math.cos(k / 8 * math.pi) * .09, -.13, 1.36 - math.sin(k / 8 * math.pi) * .1), (.025, .012, .025), M_GOLD, "chest", bev=.004)
    elif kind == 'tablet': blk("Tablet", (.28, -.13, .9), (.18, .015, .24), M_DARK, "hand.L", bev=.01); blk("TabletScreen", (.28, -.14, .9), (.16, .006, .21), M_TABLET, "hand.L", bev=.004)
    elif kind == 'duffel': blk("Duffel", (.32, 0, .66), (.16, .44, .2), C.get('bag', M_BAG), "hand.L", bev=.04)
    elif kind == 'umbrella':
        blk("UmbShaft", (.27, -.04, 1.45), (.02, .02, 1.2), M_DARK, "hand.L", bev=.004)
        um = revolve("Umbrella", [(0.0, 2.1), (.3, 2.06), (.56, 1.94), (.555, 1.93), (0.0, 2.085)], M_UMB, seg=8, axis='Z'); um.data.transform(Matrix.Translation((.27, -.04, 0))); B(um, "hand.L")
    elif kind == 'lantern': blk("LanternPole", (.28, -.18, .95), (.02, .3, .02), M_BAG, "hand.L", bev=.004, rot=(.5, 0, 0)); blk("Lantern", (.28, -.33, .9), (.12, .12, .16), M_LANTERN, "hand.L", bev=.03)
    elif kind == 'cloak': blk("MossCloak", (0, .03, 1.15), (.5, .3, .62), M_MOSS, "chest", bev=.03)
    elif kind == 'antenna': blk("Antenna", (.09, 0, 1.98), (.012, .012, .16), M_METAL, "head", bev=.003); blk("AntennaTip", (.09, 0, 2.07), (.03, .03, .03), M_GLOWR, "head", bev=.008)
    elif kind == 'pens':
        for k in range(3): blk("Pen", (.1 + k * .014, -.12, 1.4), (.008, .008, .07), [M_GLOWR, M_EYEW, M_DARK][k], "chest", bev=0)

# ------------------------------------------------------------------ the cast
def P_(K, **k): return {kk: (plastic(K + "_" + kk, v, .75) if isinstance(v, str) and v.startswith('#') else v) for kk, v in k.items()}
CAST = []
def char(K, build): CUR[0] = K; build(); CAST.append(K)
def cabbie():
    C = P_("cabbie", skin="#d8a07a", coat="#18181e", coat2="#ffb000", sleeve="#ffb000", pants="#2a2a34", hair="#2a1a14", cuff="#18181e", letterM="#18181e")
    H = {'eyes': (.075, 1.75, .05), 'eyestyle': 'sleepy', 'nose': (.05, .08, 1.69), 'brows': (.016, .1)}
    head(H, C); beard(H, 'stubble', plastic("cabbie_stub", "#4a3a32", .9)); cap(H, plastic("cabbie_cap", "#ffb000", .7), plastic("cabbie_capb", "#18181e", .6))
    body(C, 'letterman', letter='N', sneakers=True)
char("cabbie", cabbie)
def moss():
    C = P_("moss", skin="#9a6a48", coat="#c8b490", pants="#3a5a2a", over="#3a5a2a", hair="#efe8dc", shoe="#3a2418", noseM="#c84a3a", sleeve="#c8b490")
    H = {'w': .4, 'd': .36, 'eyes': (.085, 1.76, .05), 'eyestyle': 'wide', 'look': .5, 'nose': (.09, .07, 1.7), 'brows': (.03, -.2)}
    head(H, C); hair(H, 'wild', C['hair']); beard(H, 'big', C['hair']); goggles(H, M_LENS, M_BAG)
    body(C, 'overalls', build='stout', rolled=True)
char("moss", moss)
def kiki():
    C = P_("kiki", skin="#f0c49a", coat="#ff3ec4", coat2="#c82a9a", pants="#1a1a24", hair="#141018", blush="#ff8aa8")
    H = {'w': .34, 'd': .32, 'top': 1.88, 'eyes': (.075, 1.745, .065), 'eyestyle': 'wide', 'look': -.5, 'nose': (.03, .025, 1.69), 'brows': (.012, -.1), 'mouthw': .07, 'blush': 1, 'ears': 0}
    head(H, C); hair(H, 'bob', C['hair']); hood(H, C['coat'], ears=True)
    body(C, 'hoodie', build='lanky', sneakers=True)
char("kiki", kiki)
def juno():
    C = P_("juno", skin="#e0b088", coat="#ece8e0", coat2="#d8d2c8", shirt="#3a8a5a", pants="#2a2a30", hair="#7a3418")
    H = {'w': .32, 'top': 1.94, 'eyes': (.07, 1.76, .045), 'eyestyle': 'wide', 'nose': (.04, .07, 1.7), 'brows': (.012, .05)}
    head(H, C); hair(H, 'bun', C['hair']); glasses(H, M_DARK, M_LENS)
    body(C, 'labcoat', skirt=.55); prop('pens', C)
char("juno", juno)
def fence():
    C = {**P_("fence", skin="#d8a888", pants="#e8dcc8", coat2="#c8b8a0", hair="#2a1810", shirt="#d8a888"), 'coat': pixtex("fence_hawaii", 'hawaii', ['#0e7a7a', '#ff5ec4', '#ffd040', '#1a5a2a', '#fff0c0'])}
    H = {'eyes': (.075, 1.75, .045), 'eyestyle': 'sleepy', 'look': -.6, 'nose': (.06, .14, 1.7), 'brows': (.014, .3)}
    head(H, C); moustache(H, 'pencil', C['hair'])
    blk("CyberEye", (.075, -HD / 2 - .02, 1.75), (.08, .03, .07), M_DARK, "head", bev=.01); blk("CyberGlow", (.075, -HD / 2 - .036, 1.75), (.035, .006, .035), M_GLOWR, "head", bev=.004)
    fedora(H, plastic("fence_hat", "#e8dcc8", .7), plastic("fence_brim", "#e8dcc8", .7), plastic("fence_band", "#ff3ec4", .6))
    body(C, 'hawaii', sleeves_short=True); prop('chain', C)
char("fence", fence)
def vip():
    C = P_("vip", skin="#c8906a", coat="#f4f0e8", coat2="#e8e2d8", shirt="#ff3ec4", pants="#f4f0e8", hair="#ffd0f0", shoe="#f4f0e8")
    H = {'eyes': (.075, 1.75, .05), 'eyestyle': 'dot', 'nose': (.03, .03, 1.69), 'mouthw': .09}
    head(H, C); hair(H, 'mop', C['hair']); glasses(H, M_GOLD, plastic("vip_star", "#ff3ec4", .2, alpha=.85), shape='star')
    body(C, 'suit'); prop('chain', C)
char("vip", vip)
def guard():
    C = P_("guard", skin="#5a3a28", coat="#0e0e12", coat2="#1a1a20", shirt="#e8e4dc", pants="#0e0e12", hair="#0a0808", tie="#0e0e12")
    H = {'w': .42, 'd': .34, 'jaw': 1.06, 'eyes': (.09, 1.75, .045), 'eyestyle': 'dot', 'nose': (.05, .04, 1.7), 'brows': (.02, .05)}
    head(H, C); hair(H, 'flattop', C['hair']); glasses(H, M_DARK, M_SHADES)
    body(C, 'suit', build='wide', tie=True); prop('umbrella', C)
char("guard", guard)
def robber():
    C = P_("robber", skin="#e0b090", coat="#5a5a66", pants="#5a5a66", sleeve="#5a5a66", bag="#2a2a30")
    mask('rabbit', {'a': plastic("robber_mask", "#f0ece4", .6), 'b': plastic("robber_pink", "#f08a9a", .6)})
    body(C, 'track', sneakers=True, stripes=plastic("robber_stripe", "#f0ece4", .7)); prop('duffel', C)
char("robber", robber)
def jacker():
    C = P_("jacker", skin="#c89070", coat="#121216", coat2="#c8302a", sleeve="#c8302a", pants="#1a1a20", letterM="#c8302a")
    mask('tiger', {'a': pixtex("jacker_tiger", 'tiger', ['#e87a1a', '#100c08'], 8), 'b': plastic("jacker_white", "#f4ecdc", .7)})
    body(C, 'letterman', letter='7', sneakers=True); prop('baton', C)
char("jacker", jacker)
def inspector():
    C = P_("inspector", skin="#b88868", coat="#6a7888", coat2="#2a3440", shirt="#d8dce0", pants="#2a3038", hair="#8a8a8a", tie="#2a3440")
    H = {'eyes': (.07, 1.75, .035), 'eyestyle': 'dot', 'nose': (.05, .1, 1.69), 'brows': (.016, .3)}
    head(H, C); moustache(H, 'walrus', C['hair']); cap(H, plastic("inspector_cap", "#2a3440", .6), plastic("inspector_brim", "#101418", .5))
    body(C, 'uniform', tie=True); prop('tablet', C)
char("inspector", inspector)
def android():
    C = P_("android", skin="#e8e8ee", coat="#d8dce4", coat2="#a8b0bc", shirt="#c8ccd4", pants="#c8ccd4", hands="#e8e8ee")
    blk("ScreenHead", (0, 0, 1.72), (.38, .3, .32), M_DARK, "head", bev=.04)
    blk("ScreenFace", (0, -.151, 1.72), (.32, .006, .25), plastic("android_scr", "#06141a", .15, emit="#0a2a34", estr=1), "head", bev=.02)
    for sx in (1, -1): blk("ScreenEye", (sx * .07, -.156, 1.745), (.05, .006, .06), M_GLOWC, "eyes", bev=.006)
    blk("ScreenMouth", (0, -.156, 1.65), (.1, .006, .015), M_GLOWC, "jaw", bev=.003)
    body(C, 'suit', build='lanky'); prop('antenna', C)
char("android", android)
def exec_():
    C = P_("exec", skin="#e0b898", coat="#0e0e14", coat2="#1a1a22", shirt="#ffd36a", pants="#0e0e14", hair="#9a9aa2", tie="#0e0e14")
    H = {'w': .32, 'top': 1.98, 'eyes': (.068, 1.77, .045), 'eyestyle': 'sleepy', 'nose': (.045, .11, 1.71), 'brows': (.014, -.25)}
    head(H, C); hair(H, 'slick', C['hair'])
    body(C, 'suit', build='lanky', tie=True); prop('chain', C)
char("exec", exec_)
def monk():
    C = P_("monk", skin="#6a7a5a", coat="#2a3a20", coat2="#1a2a14", pants="#1a2a14")
    H = {'eyes': (.07, 1.74, .05), 'eyestyle': 'glow', 'nose': (.05, .05, 1.69), 'ears': 0}
    head(H, C); hood(H, C['coat'])
    body(C, 'labcoat', skirt=.1); prop('lantern', C); prop('cloak', C)
char("monk", monk)
def pedA():
    C = P_("pedA", skin="#f0a8a0", coat="#3a3a48", coat2="#2a2a34", shirt="#e8e4dc", pants="#2a2a34", hair="#e85a2a", tie="#c83a3a")
    H = {'eyes': (.075, 1.75, .05), 'eyestyle': 'wide', 'look': .4, 'nose': (.05, .05, 1.69), 'brows': (.014, 0)}
    head(H, C); hair(H, 'mohawk', C['hair']); body(C, 'suit', tie=True)
char("pedA", pedA)
def pedB():
    C = {**P_("pedB", skin="#d8a080", pants="#e8dcc8", coat2="#e8dcc8"), 'coat': pixtex("pedB_hawaii", 'hawaii', ['#c83a5a', '#ffd040', '#40c8e8', '#1a5a2a', '#f4f0e0'])}
    mask('owl', {'a': plastic("pedB_owl", "#7a5a3a", .8), 'b': plastic("pedB_owlface", "#e8dcc0", .7)}); body(C, 'hawaii', sleeves_short=True)
char("pedB", pedB)
def pedC():
    C = P_("pedC", skin="#e0b090", coat="#1a3a8a", pants="#1a3a8a", sleeve="#1a3a8a")
    mask('pig', {'a': plastic("pedC_pig", "#f0a0a8", .6), 'b': plastic("pedC_snout", "#e88a96", .6)}); body(C, 'track', sneakers=True, stripes=plastic("pedC_str", "#f4f0e8", .7))
char("pedC", pedC)
def pedD():
    C = P_("pedD", skin="#7a5038", coat="#3a7a3a", coat2="#2a5a2a", pants="#202024", hair="#141010")
    H = {'eyes': (.075, 1.745, .045), 'eyestyle': 'sleepy', 'look': .5, 'nose': (.04, .04, 1.69), 'brows': (.014, .1)}
    head(H, C); beanie(H, plastic("pedD_beanie", "#ffb000", .8)); body(C, 'hoodie', sneakers=True)
char("pedD", pedD)
def pedE():
    C = P_("pedE", skin="#e8c0a0", coat="#7a6a50", coat2="#5a4a38", shirt="#d8d0c0", pants="#2a2420", hair="#3a2a20")
    H = {'eyes': (.072, 1.75, .04), 'eyestyle': 'dot', 'nose': (.05, .12, 1.7), 'brows': (.014, .2)}
    head(H, C); fedora(H, plastic("pedE_hat", "#3a3028", .7), plastic("pedE_brim", "#3a3028", .7), plastic("pedE_band", "#141010", .6)); body(C, 'suit', skirt=.5)
char("pedE", pedE)
def pedF():
    C = P_("pedF", skin="#e0b090", coat="#e8e4dc", coat2="#c8c0b4", shirt="#3a3a40", pants="#e8e4dc", tie="#ff3ec4")
    mask('horse', {'a': plastic("pedF_horse", "#6a4428", .7), 'b': plastic("pedF_mane", "#1a1010", .8)}); body(C, 'suit', tie=True)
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
