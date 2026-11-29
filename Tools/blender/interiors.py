# Night Shift HD: interior atlas for windows and shopfronts. 16 small rooms rendered in Cycles, seen from just outside
# the glass, packed 4x4 into a 2048x2048 atlas (rows 0-1 apartments/offices, rows 2-3 shops). Each tile 512 px.
import bpy, math, os, random, time
from mathutils import Vector
A = os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets")
exec(open(os.path.join(A, "nslib.py")).read())
T0 = time.time(); R = random.Random(5)
OUTD = os.path.join(A, "nsm", "tex"); os.makedirs(OUTD, exist_ok=True)
def M(name, c, rough=.6, metal=0, e=None, es=0): return mat(name + str(R.random())[2:6], c, metal, rough, emit=e, estr=es)
def bx(c, s, m, rot=0):
    o = box_obj("b", c, s, m, bev=0.01); o.rotation_euler = (0, 0, rot); return o
def light(kind, loc, energy, col, size=.3, rot=(0, 0, 0)):
    L = bpy.data.lights.new("L", kind); L.energy = energy; L.color = col
    if kind == 'AREA': L.size = size
    elif kind in ('POINT', 'SPOT'): L.shadow_soft_size = size
    o = bpy.data.objects.new("L", L); bpy.context.collection.objects.link(o); o.location = loc; o.rotation_euler = rot; return o
def room(wall, floor, ceil=(0.6, 0.6, 0.58)):
    W, D, H = 4.4, 4.5, 3.0
    bx((0, D / 2, -.05), (W, D, .1), M('fl', floor, .5)); bx((0, D / 2, H + .05), (W, D, .1), M('ce', ceil, .9))
    bx((0, D + .05, H / 2), (W, .1, H), M('wa', wall, .85)); bx((-W / 2 - .05, D / 2, H / 2), (.1, D, H), M('wl', wall, .85)); bx((W / 2 + .05, D / 2, H / 2), (.1, D, H), M('wr', wall, .85))
def shelf(x, y, w, h, n, cols, depth=.35, rot=0):
    bx((x, y, h / 2), (w, depth, h), M('sh', (.15, .12, .1), .6))
    for k in range(n):
        z = .25 + k * (h - .3) / n
        for j in range(int(w / .12)):
            c = R.choice(cols); hh = R.uniform(.1, .25)
            bx((x - w / 2 + .08 + j * .12, y - .05, z + hh / 2), (.09, .2, hh), M('it', c, .4))
def person(x, y, col=(.05, .05, .06), sit=False):
    h = 1.2 if sit else 1.7
    bx((x, y, h * .45), (.45, .3, h * .9), M('pp', col, .7)); ellipsoid("hd", (x, y, h * .98), (.12, .12, .14), M('hd', col, .7))
def scene_reset():
    MATS.clear()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; gpu(); sc.cycles.samples = 96; sc.cycles.use_denoising = True
    sc.render.resolution_x = sc.render.resolution_y = 512; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'None'
    sc.world = bpy.data.worlds.new("w"); sc.world.color = (0, 0, 0); return sc
def cam(sc, lens=22):
    c = bpy.data.cameras.new("c"); c.lens = lens; o = bpy.data.objects.new("c", c); sc.collection.objects.link(o)
    o.location = (0, -1.2, 1.5); o.rotation_euler = (math.radians(88), 0, 0); sc.camera = o; return o
WARM = (1, .72, .45); COOL = (.85, .95, 1); TUNG = (1, .6, .3)
def t_living():
    room((.55, .45, .35), (.3, .2, .12)); bx((-.8, 3.6, .35), (2.0, .8, .7), M('so', (.35, .15, .12)))
    bx((1.4, 3.8, 1.0), (.8, .3, 2.0), M('bk', (.2, .14, .1))); shelf(1.4, 3.6, .7, 1.9, 4, [(.6, .2, .1), (.1, .3, .5), (.8, .7, .5), (.2, .4, .2)])
    bx((-1.2, 4.38, 1.8), (.7, .03, .5), M('pic', (.7, .5, .3), .3)); light('POINT', (.6, 3.2, 1.7), 60, WARM, .15)
    bx((.6, 3.2, .8), (.04, .04, 1.6), M('la', (.1, .1, .1))); ellipsoid("sh", (.6, 3.2, 1.75), (.18, .18, .15), M('sh', (1, .8, .5), .5, e=(1, .75, .4), es=4))
    person(-.3, 3.0, sit=True)
def t_kitchen():
    room((.75, .78, .74), (.5, .5, .48)); bx((0, 4.2, .45), (4.0, .6, .9), M('cb', (.8, .8, .78), .3)); bx((0, 4.3, 2.0), (4.0, .4, .7), M('ub', (.82, .82, .8), .3))
    bx((1.6, 3.9, 1.0), (.7, .7, 2.0), M('fr', (.85, .85, .87), .2, .3)); light('AREA', (0, 2.6, 2.95), 120, COOL, 1.2, (math.pi, 0, 0))
    bx((0, 2.6, 2.98), (1.2, .2, .03), M('tube', (1, 1, 1), e=COOL, es=12)); person(-.6, 3.3, (.25, .2, .3))
def t_tv():
    room((.3, .32, .38), (.2, .18, .2)); bx((0, 3.0, .3), (2.2, 1.9, .6), M('bed', (.4, .4, .5))); bx((0, 2.2, .5), (2.2, .3, .3), M('pl', (.7, .7, .75)))
    bx((1.6, 4.3, 1.2), (1.1, .05, .65), M('tv', (.2, .4, .9), e=(.3, .55, 1), es=6)); light('AREA', (1.6, 4.1, 1.2), 25, (.4, .6, 1), .9, (math.radians(90), 0, math.pi))
    light('POINT', (-1.5, 3.5, 1.0), 4, WARM, .1)
def t_office():
    room((.62, .62, .6), (.32, .33, .35), (.7, .7, .7))
    for x in (-1.2, 1.2):
        for y in (2.2, 3.8):
            bx((x, y, .74), (1.4, .7, .04), M('dk', (.6, .58, .55), .4)); bx((x, y + .2, 1.0), (.5, .04, .32), M('mn', (.3, .5, .7), e=(.4, .6, .9), es=3))
            person(x, y - .5, (.15, .15, .2), True) if R.random() < .5 else None
    for y in (1.8, 3.4): bx((0, y, 2.96), (3.5, .5, .03), M('pn', (1, 1, 1), e=COOL, es=8)); light('AREA', (0, y, 2.9), 160, COOL, 2.0, (math.pi, 0, 0))
def t_curtain():
    room((.5, .4, .3), (.3, .2, .1)); light('POINT', (0, 3.0, 1.8), 120, WARM, .4)
    # wavy curtain across the room front, lit from behind (translucent)
    bm = bmesh.new(); n = 40
    rows = [[bm.verts.new((-2.2 + 4.4 * i / n, .5 + .06 * math.sin(i * 1.3), z)) for z in (0, 3.0)] for i in range(n + 1)]
    for i in range(n): bm.faces.new((rows[i][0], rows[i + 1][0], rows[i + 1][1], rows[i][1]))
    m = bpy.data.materials.new("cur"); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (.9, .6, .35, 1); b.inputs['Transmission Weight'].default_value = .0
    b.inputs['Subsurface Weight'].default_value = .6; b.inputs['Roughness'].default_value = .9
    b.inputs['Emission Color'].default_value = (1, .55, .25, 1); b.inputs['Emission Strength'].default_value = .5
    mesh_obj("curtain", bm, [m])
def t_blinds():
    room((.6, .6, .55), (.3, .3, .3)); light('POINT', (.5, 3.0, 2.2), 140, (1, .9, .75), .3)
    for k in range(28): bx((0, .45, .1 + k * .105), (4.4, .02, .06), M('bl', (.85, .82, .75), .5))
def t_storage():
    room((.35, .33, .3), (.2, .19, .18), (.3, .3, .3))
    for i in range(14): s = R.uniform(.4, .8); bx((R.uniform(-1.8, 1.8), R.uniform(2.5, 4.2), s / 2 + R.choice([0, 0, .6])), (s, s * .8, s), M('bx', (.5, .38, .22), .8), R.uniform(-.2, .2))
    light('POINT', (0, 3.0, 2.6), 25, TUNG, .05); ellipsoid("bulb", (0, 3.0, 2.6), (.05, .05, .07), M('bu', (1, .7, .3), e=(1, .6, .3), es=30))
def t_neon():
    room((.15, .12, .2), (.1, .08, .12)); bx((0, 4.38, 2.2), (3.0, .04, .05), M('ne', (1, .2, .6), e=(1, .15, .55), es=30)); light('AREA', (0, 4.2, 2.2), 60, (1, .2, .6), 3, (math.radians(90), 0, math.pi))
    for x in (-1.3, -.2, .9): bx((x, 4.38, 1.3), (.6, .02, .85), M('ps', (R.random(), R.random() * .5, R.random()), .5))
    bx((-1.4, 3.6, .4), (1.2, .7, .8), M('so', (.2, .1, .25))); person(.8, 3.2, (.08, .05, .1))
def t_konbini():
    room((.92, .93, .92), (.85, .86, .85), (.95, .95, .95))
    for x in (-1.4, 0, 1.4): shelf(x, 3.0, 1.0, 1.6, 4, [(.9, .2, .2), (.2, .5, .9), (.95, .8, .2), (.3, .8, .4), (.9, .9, .9), (.9, .5, .1)], .5)
    bx((0, 4.35, 1.0), (4.4, .2, 2.0), M('fr', (.8, .85, .9), .2, e=(.9, .95, 1), es=1.5))
    for y in (1.6, 2.8, 4.0): bx((0, y, 2.96), (3.8, .3, .03), M('pn', (1, 1, 1), e=COOL, es=10)); light('AREA', (0, y, 2.9), 180, COOL, 2.5, (math.pi, 0, 0))
    person(-.7, 2.0, (.2, .3, .6))
def t_ramen():
    room((.35, .22, .12), (.25, .15, .08)); bx((0, 3.2, .55), (4.0, .6, 1.1), M('ct', (.45, .28, .14), .4))
    for x in (-1.5, -.5, .5, 1.5): bx((x, 2.6, .35), (.35, .35, .7), M('st', (.6, .1, .08), .4))
    bx((0, 4.38, 2.1), (3.0, .03, .8), M('mn', (.95, .9, .75), e=(1, .9, .7), es=1.2)); light('POINT', (-1, 3.0, 2.4), 80, TUNG, .2); light('POINT', (1.2, 3.0, 2.4), 80, TUNG, .2)
    for x in (-1, 1.2): ellipsoid("lan", (x, 3.0, 2.5), (.22, .22, .3), M('la', (1, .3, .1), e=(1, .35, .1), es=5))
    person(-.5, 3.7, (.9, .9, .9)); person(.5, 2.5, (.2, .2, .25), True)
def t_pharmacy():
    room((.95, .97, .95), (.9, .92, .9), (1, 1, 1))
    for x in (-1.5, 1.5): shelf(x, 4.0, 1.2, 2.0, 5, [(.9, .9, .9), (.3, .8, .5), (.9, .3, .3), (.4, .6, .9)], .4)
    bx((0, 3.0, .5), (1.6, .6, 1.0), M('cn', (.2, .7, .45), .3)); bx((0, 4.38, 2.3), (1.2, .03, 1.2), M('crs', (.1, 1, .4), e=(.1, 1, .4), es=8))
    light('AREA', (0, 2.5, 2.9), 220, COOL, 3, (math.pi, 0, 0))
def t_arcade():
    room((.08, .06, .12), (.1, .05, .15))
    for i, x in enumerate((-1.6, -.55, .5, 1.55)):
        c = [(1, .2, .5), (.2, .8, 1), (1, .8, .1), (.5, 1, .3)][i]
        bx((x, 3.6, .9), (.75, .7, 1.8), M('cab', (.1, .1, .15), .4)); bx((x, 3.24, 1.3), (.55, .03, .45), M('scr', c, e=c, es=6))
        light('AREA', (x, 3.0, 1.3), 12, c, .5, (math.radians(-90), 0, 0))
    bx((0, 4.38, 2.6), (4.0, .04, .08), M('nl', (.6, .2, 1), e=(.6, .2, 1), es=25)); person(-.2, 2.6, (.1, .1, .2))
def t_bar():
    room((.18, .06, .05), (.12, .07, .05)); bx((0, 3.3, .55), (4.0, .5, 1.1), M('ct', (.25, .1, .06), .3))
    for k in range(3):
        for j in range(16): bx((-1.8 + j * .24, 4.3, 1.3 + k * .4), (.08, .08, .3), M('bt', (R.uniform(.3, .9), R.uniform(.1, .6), .1), .1, e=(.5, .2, .05), es=.3))
    light('AREA', (0, 4.1, 2.0), 45, (1, .25, .15), 3.5, (math.radians(90), 0, math.pi)); light('POINT', (0, 3.0, 2.5), 15, TUNG, .2)
    person(-1, 2.7, (.05, .05, .05), True); person(.9, 2.8, (.3, .05, .05), True)
def t_laundry():
    room((.85, .88, .9), (.6, .62, .65), (.9, .9, .9))
    for i in range(5):
        x = -1.8 + i * .9; bx((x, 4.0, .5), (.8, .7, 1.0), M('wm', (.9, .9, .92), .2))
        o = cyl_obj("door", (x, 3.64, .55), .26, .26, .03, M('dr', (.4, .5, .6), .05, .5), seg=24, rot=(math.radians(90), 0, 0))
    light('AREA', (0, 2.6, 2.9), 200, (.9, .95, 1), 3, (math.pi, 0, 0)); person(.4, 2.6, (.5, .2, .5))
def t_repair():
    room((.3, .3, .28), (.2, .2, .2), (.35, .35, .35)); bx((0, 4.0, .9), (3.4, .8, .05), M('bn', (.4, .35, .3)))
    for k in range(20): bx((-1.6 + (k % 10) * .34, 4.38, 1.4 + (k // 10) * .45), (.05, .03, R.uniform(.2, .4)), M('tl', (.5, .5, .55), .3, .9))
    bx((-1.2, 3.9, 1.1), (.6, .4, .35), M('tv', (.1, .1, .1))); bx((-1.2, 3.69, 1.1), (.5, .02, .28), M('ts', (.2, .9, .6), e=(.2, .9, .6), es=4))
    light('SPOT', (0, 3.6, 2.6), 400, (1, .85, .6), .1, (0, 0, 0)); person(.3, 3.4, (.3, .25, .1))
def t_clinic():
    room((.8, .9, .9), (.7, .78, .78), (.95, 1, 1)); bx((-1.2, 3.6, .45), (1.0, 2.0, .2), M('bd', (.9, .95, .95)))
    bx((1.2, 4.2, 1.0), (1.2, .5, 2.0), M('cb', (.85, .9, .92), .3)); bx((0, 4.38, 2.2), (.8, .03, .8), M('crs', (.2, .9, 1), e=(.2, .8, 1), es=5))
    light('AREA', (0, 2.8, 2.9), 180, (.85, 1, 1), 2.5, (math.pi, 0, 0))
TILES = [t_living, t_kitchen, t_tv, t_office, t_curtain, t_blinds, t_storage, t_neon,
         t_konbini, t_ramen, t_pharmacy, t_arcade, t_bar, t_laundry, t_repair, t_clinic]
paths = []
for i, fn in enumerate(TILES):
    sc = scene_reset(); fn(); cam(sc)
    p = os.path.join(OUTD, f"_int_{i:02d}.png"); sc.render.filepath = p; bpy.ops.render.render(write_still=True); paths.append(p)
# pack into the atlas
import numpy as np
atlas = bpy.data.images.new("interiors", 2048, 2048, alpha=False)
px = np.zeros((2048, 2048, 4), np.float32)
for i, p in enumerate(paths):
    im = bpy.data.images.load(p); src = np.zeros(512 * 512 * 4, np.float32); im.pixels.foreach_get(src); tx, ty = i % 4, 3 - i // 4
    px[ty * 512:(ty + 1) * 512, tx * 512:(tx + 1) * 512] = src.reshape(512, 512, 4)
atlas.pixels.foreach_set(px.ravel()); atlas.filepath_raw = os.path.join(OUTD, "interiors.png"); atlas.file_format = 'PNG'; atlas.save()
out({"tiles": len(paths), "t": time.time() - T0})
# INTMARK2
