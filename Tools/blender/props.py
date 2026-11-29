# Night Shift street prop kit. Origins at the ground, fronts facing -Y (= +Z in three.js). Materials ending in "Tint"
# take a per-instance colour in the game (stall paint, vending glow).
import bpy, bmesh, math, os, time
exec(open(os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets", "nslib.py")).read())
T0 = time.time(); sc = reset()
def srgb(h):
    v = int(h[1:], 16); c = [((v >> 16) & 255) / 255, ((v >> 8) & 255) / 255, (v & 255) / 255]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)
M = {
  'metal': mat("Metal", srgb('#3a3a40'), 0.8, 0.4), 'dark': mat("DarkMetal", srgb('#16161a'), 0.6, 0.45), 'chrome': mat("Chrome", (0.9, 0.9, 0.92), 1.0, 0.1),
  'lamp': mat("LampGlow", (1, .85, .6), 0, .3, emit=(1, .82, .55), estr=8), 'glass': mat("Glass", (0.05, 0.06, 0.07), 0.0, 0.05, alpha=0.5),
  'wood': mat("Wood", srgb('#6a4a2a'), 0, .7), 'woodD': mat("WoodDark", srgb('#3a2414'), 0, .75),
  'stall': mat("StallTint", (0.8, 0.8, 0.8), 0.1, 0.45), 'noren': mat("Noren", srgb('#e8e0d0'), 0, .85), 'norenR': mat("NorenRed", srgb('#b8202a'), 0, .85),
  'paper': mat("PaperLantern", srgb('#ff5a2a'), 0, .7, emit=srgb('#ff6a30'), estr=3), 'pot': mat("Pot", srgb('#8a8a90'), 1.0, .3),
  'stool': mat("Stool", srgb('#c8202a'), 0.0, 0.35), 'steam': mat("Broth", srgb('#c89040'), 0, .2, emit=srgb('#ffb060'), estr=1.2),
  'rust': mat("Rust", srgb('#5a2a14'), 0.4, 0.8), 'fire': mat("Fire", (1, .5, .1), 0, .5, emit=(1, .45, .08), estr=10),
  'vend': mat("VendBody", srgb('#d8d8dc'), 0.2, 0.35), 'vglow': mat("VendTint", (1, 1, 1), 0, .3, emit=(1, 1, 1), estr=3),
  'can': mat("Cans", srgb('#c83a3a'), 0.6, 0.3), 'can2': mat("Cans2", srgb('#3a8ac8'), 0.6, 0.3), 'can3': mat("Cans3", srgb('#e8c040'), 0.6, 0.3),
  'crate': mat("Crate", srgb('#7a5a34'), 0, .75), 'bin': mat("Bin", srgb('#2a5a42'), 0.3, .5), 'hazard': mat("Hazard", srgb('#ffb000'), 0.1, .5), 'black': mat("Black", srgb('#141414'), 0, .5),
  'cone': mat("Cone", srgb('#ff5a10'), 0, .45), 'white': mat("White", srgb('#eeeeee'), 0, .4), 'refl': mat("Reflector", srgb('#ffffff'), 0, .2, emit=(1, 1, 1), estr=.6),
}
ROOTS = []
def root(n): g = empty(n); ROOTS.append(g); return g
def kp(g, o): o.parent = g; return o
# ------------------------------------------------------------------ street lamp: a tapered pole, a swan-neck arm, a lamp head (arm along -Y)
g = root("Prop_lamp")
kp(g, revolve("Pole", [(0.0, 0.0), (0.16, 0.0), (0.16, 0.25), (0.11, 0.32), (0.085, 4.5), (0.07, 8.4), (0.0, 8.45)], M['metal'], seg=16, axis='Z'))
kp(g, box_obj("Base", (0, 0, 0.12), (0.4, 0.4, 0.24), M['dark'], bev=0.03))
kp(g, box_obj("Door", (0, -0.17, 0.9), (0.12, 0.02, 0.3), M['dark'], bev=0.01))
kp(g, sweep("Arm", fillet_path([(0, 0, 8.3), (0, -0.4, 8.8), (0, -1.6, 9.0), (0, -2.4, 8.9)], 0.5, 8), rrect(0.07, 0.07, 0.03, 2), M['metal']))
kp(g, box_obj("Head", (0, -2.4, 8.78), (0.42, 0.85, 0.16), M['dark'], bev=0.05, seg=3))
kp(g, box_obj("HeadLens", (0, -2.4, 8.69), (0.34, 0.75, 0.02), M['lamp'], bev=0.01))
kp(g, box_obj("SignBracket", (0, -0.15, 3.0), (0.03, 0.3, 0.03), M['metal'], bev=0.005))
# ------------------------------------------------------------------ yatai noodle stall: cart, counter, noren, awning, lanterns, stools, steaming pot
g = root("Prop_stall")
kp(g, box_obj("Cart", (0, 0.05, 0.5), (2.5, 1.1, 0.9), M['stall'], bev=0.03))
kp(g, box_obj("Counter", (0, -0.6, 1.0), (2.7, 0.4, 0.06), M['wood'], bev=0.012))
kp(g, box_obj("Skirt", (0, -0.5, 0.5), (2.5, 0.02, 0.8), M['woodD'], bev=0.01))
for k in range(-4, 5): kp(g, box_obj("Slat", (k * 0.28, -0.51, 0.5), (0.03, 0.02, 0.78), M['wood'], bev=0.004))
for sx in (1, -1):
    kp(g, cyl_obj("Wheel", (sx * 1.3, 0.05, 0.32), 0.32, 0.32, 0.08, M['woodD'], seg=20, rot=(0, math.pi / 2, 0), bev=0.01))
    kp(g, box_obj("Post", (sx * 1.25, -0.35, 1.6), (0.07, 0.07, 1.2), M['woodD'], bev=0.01))
    kp(g, box_obj("PostBack", (sx * 1.25, 0.5, 1.6), (0.07, 0.07, 1.2), M['woodD'], bev=0.01))
roofp = [(-1.6, -0.75, 2.25), (1.6, -0.75, 2.25), (1.6, 0.7, 2.4), (-1.6, 0.7, 2.4)]
bm = bmesh.new(); vs = [bm.verts.new(P(x, -u, z)) for x, u, z in roofp]; bm.faces.new(vs)
rf = mesh_obj("Awning", bm, [M['stall']]); s_ = rf.modifiers.new("S", 'SOLIDIFY'); s_.thickness = 0.05; mod_bevel(rf, 0.01, 1); kp(g, rf)
for k in range(5):   # noren: split cloth panels with a red stripe
    x = -1.0 + k * 0.5
    kp(g, box_obj("Noren", (x, -0.78, 1.95), (0.46, 0.012, 0.5), M['noren'], bev=0.004))
    kp(g, box_obj("NorenBand", (x, -0.788, 2.12), (0.46, 0.012, 0.08), M['norenR'], bev=0.003))
for k in range(4):
    lan = revolve("Lantern", [(0.0, -0.18), (0.08, -0.16), (0.13, -0.08), (0.14, 0.0), (0.13, 0.08), (0.08, 0.16), (0.0, 0.18)], M['paper'], seg=16, axis='Z')
    lan.location = (-1.2 + k * 0.8, 0.82, 2.0); kp(g, lan)
    kp(g, cyl_obj("LanternCap", (-1.2 + k * 0.8, 0.82, 2.2), 0.06, 0.06, 0.03, M['black'], seg=12))
kp(g, revolve("Pot", [(0.0, 0.0), (0.28, 0.0), (0.3, 0.05), (0.3, 0.35), (0.32, 0.37), (0.0, 0.37)], M['pot'], seg=24, axis='Z')).location = (0.6, 0.0, 1.03)
kp(g, cyl_obj("Broth", (0.6, 0.0, 1.38), 0.28, 0.28, 0.01, M['steam'], seg=24, bev=0))
kp(g, box_obj("MenuBoard", (-0.9, -0.0, 1.55), (0.6, 0.03, 0.45), M['woodD'], bev=0.01))
for k in range(-1, 2):   # stools out front
    s0 = (k * 0.85, -1.15)
    kp(g, cyl_obj("StoolSeat", (s0[0], s0[1], 0.62), 0.17, 0.17, 0.05, M['stool'], seg=16, bev=0.01))
    for a in range(3):
        an = a / 3 * math.pi * 2
        kp(g, tube("StoolLeg", [(s0[0] + math.cos(an) * 0.12, s0[1] + math.sin(an) * 0.12, 0.6), (s0[0] + math.cos(an) * 0.17, s0[1] + math.sin(an) * 0.17, 0.0)], 0.012, M['chrome']))
# ------------------------------------------------------------------ fire barrel: a ribbed, dented oil drum with flames
g = root("Prop_barrel")
kp(g, revolve("Drum", [(0.0, 0.02), (0.38, 0.0), (0.4, 0.04), (0.39, 0.33), (0.41, 0.35), (0.39, 0.37), (0.39, 0.63), (0.41, 0.65), (0.39, 0.67), (0.4, 0.96), (0.37, 1.0), (0.35, 0.98), (0.35, 0.9), (0.0, 0.9)], M['rust'], seg=24, axis='Z'))
for k in range(5):
    a = k / 5 * math.pi * 2
    f = revolve("Flame", [(0.0, 0.0), (0.12, 0.08), (0.08, 0.3), (0.0, 0.55)], M['fire'], seg=8, axis='Z'); f.location = (math.cos(a) * 0.15, math.sin(a) * 0.15, 0.88); f.scale = (1, 1, 0.7 + (k % 3) * 0.25); kp(g, f)
# ------------------------------------------------------------------ vending machine: body, glowing front, product rows, buttons, slot
g = root("Prop_vend")
kp(g, box_obj("Body", (0, 0, 1.0), (1.0, 0.8, 2.0), M['vend'], bev=0.04))
kp(g, box_obj("Top", (0, -0.02, 1.92), (1.02, 0.84, 0.16), M['vglow'], bev=0.02))
kp(g, box_obj("Window", (-0.08, -0.405, 1.2), (0.72, 0.02, 1.1), M['glass'], bev=0.01))
kp(g, box_obj("Backlight", (-0.08, -0.33, 1.2), (0.7, 0.02, 1.08), M['vglow'], bev=0.005))
for r_ in range(4):
    kp(g, box_obj("Shelf", (-0.08, -0.36, 0.72 + r_ * 0.27), (0.7, 0.08, 0.015), M['chrome'], bev=0.002))
    for c_ in range(6):
        kp(g, cyl_obj("Can", (-0.38 + c_ * 0.12, -0.37, 0.79 + r_ * 0.27), 0.032, 0.032, 0.12, [M['can'], M['can2'], M['can3']][(r_ + c_) % 3], seg=10, bev=0.004))
for r_ in range(6): kp(g, box_obj("Button", (0.4, -0.405, 1.5 - r_ * 0.12), (0.06, 0.02, 0.05), M['vglow'], bev=0.006))
kp(g, box_obj("CoinSlot", (0.4, -0.405, 0.75), (0.08, 0.02, 0.14), M['dark'], bev=0.006))
kp(g, box_obj("Tray", (0.0, -0.405, 0.35), (0.7, 0.04, 0.18), M['dark'], bev=0.01))
# ------------------------------------------------------------------ smashables (origins at the ground, matching their physics shapes)
g = root("Prop_crate")
kp(g, box_obj("Crate", (0, 0, 0.4), (0.8, 0.8, 0.8), M['crate'], bev=0.02))
for sx in (1, -1):
    for ax in ('x', 'y'):
        s = (0.82, 0.06, 0.06) if ax == 'x' else (0.06, 0.82, 0.06)
        kp(g, box_obj("Batten", (0, sx * 0.41 if ax == 'x' else 0, 0.08), s, M['woodD'], bev=0.005)); kp(g, box_obj("Batten", (0 if ax == 'x' else sx * 0.41, 0 if ax == 'y' else sx * 0.41, 0.72), s, M['woodD'], bev=0.005))
kp(g, box_obj("Stencil", (0, -0.405, 0.42), (0.4, 0.004, 0.14), M['black'], bev=0.002))
g = root("Prop_bin")
kp(g, revolve("Bin", [(0.0, 0.02), (0.3, 0.0), (0.34, 0.8), (0.36, 0.84), (0.36, 0.88), (0.0, 0.88)], M['bin'], seg=20, axis='Z'))
kp(g, revolve("Lid", [(0.0, 0.9), (0.37, 0.88), (0.38, 0.86), (0.0, 0.86)], M['dark'], seg=20, axis='Z'))
kp(g, box_obj("Handle", (0, 0, 0.93), (0.2, 0.03, 0.04), M['dark'], bev=0.01))
g = root("Prop_barrier")
kp(g, box_obj("Board", (0, 0, 0.55), (1.6, 0.06, 0.3), M['hazard'], bev=0.015))
for k in range(-3, 4): kp(g, box_obj("Chevron", (k * 0.22, -0.032, 0.55), (0.08, 0.004, 0.3), M['black'], bev=0.0), ).rotation_euler = (0, 0.5, 0)
for sx in (1, -1):
    kp(g, box_obj("Leg", (sx * 0.65, 0, 0.35), (0.06, 0.06, 0.7), M['metal'], bev=0.008))
    kp(g, box_obj("Foot", (sx * 0.65, 0, 0.04), (0.1, 0.4, 0.06), M['black'], bev=0.01))
    kp(g, cyl_obj("BlinkLamp", (sx * 0.65, 0, 0.75), 0.06, 0.06, 0.06, M['hazard'], seg=12))
g = root("Prop_cone")
kp(g, revolve("Cone", [(0.0, 0.7), (0.035, 0.7), (0.2, 0.06), (0.0, 0.06)], M['cone'], seg=20, axis='Z'))
kp(g, revolve("Stripe", [(0.12, 0.42), (0.145, 0.32), (0.155, 0.32), (0.13, 0.42)], M['refl'], seg=20, axis='Z'))
kp(g, box_obj("ConeBase", (0, 0, 0.03), (0.48, 0.48, 0.06), M['cone'], bev=0.015))

# ================================================================== building detail kit (wall plane = y 0, sticking out toward -Y)
M.update({
  'slab': mat("Slab", srgb('#8a8680'), 0, .85), 'rail': mat("RailMetal", srgb('#202226'), .7, .45),
  'acb': mat("ACBody", srgb('#c4c4bc'), .3, .45), 'grille': mat("Grille", srgb('#2a2a2c'), .6, .5), 'fan': mat("Fan", srgb('#101012'), .1, .6),
  'copper': mat("Copper", srgb('#b06a3a'), 1, .35), 'insul': mat("Insul", srgb('#d8d4c8'), 0, .7),
  'frost': mat("Frost", srgb('#a8b4b8'), 0, .25, alpha=.75), 'awn': mat("AwnTint", (.8, .8, .8), 0, .8),
  'tank': mat("TankBody", srgb('#9cacb4'), .1, .55), 'steel': mat("Steel", srgb('#5a5c60'), .9, .4), 'galv': mat("Galv", srgb('#8a8e92'), .9, .35),
  'box': mat("MeterBox", srgb('#a8a49a'), .2, .6), 'redlamp': mat("RedLamp", (1, .1, .05), 0, .3, emit=(1, .08, .04), estr=6),
})
def bxs(name, boxes, m, bev=.006, parent=None):
    bm = bmesh.new()
    for c, sz in boxes: bm_box(bm, c, sz, 0)
    ob = mesh_obj(name, bm, [m], parent)
    if bev: mod_bevel(ob, bev, 1, 30, 'ANGLE')
    mod_wn(ob); smooth(ob, 30); return ob
def rail_run(x0, x1, y, z0, z1, step=.12, w=.022):
    out = [((((x0 + x1) / 2), y, z1), (x1 - x0 + .04, .05, .04)), ((((x0 + x1) / 2), y, z0 + .06), (x1 - x0, .03, .03))]
    n = max(1, int((x1 - x0) / step))
    for k in range(n + 1): out.append(((x0 + (x1 - x0) * k / n, y, (z0 + z1) / 2), (w, w, z1 - z0)))
    return out
# --- balcony A: concrete slab, steel balusters (3.0 x 1.2)
g = root("Kit_balcony")
kp(g, bxs("Slab", [((0, -.6, 0), (3.0, 1.2, .16)), ((0, -1.19, -.1), (3.0, .04, .06))], M['slab'], .01))
kp(g, bxs("Rail", rail_run(-1.48, 1.48, -1.16, .08, 1.08) + [((sx * 1.48, -.6, .58), (.04, 1.15, .04)) for sx in (1, -1)] + [((sx * 1.48, -.6, 1.08), (.05, 1.15, .05)) for sx in (1, -1)]
          + [((sx * 1.48, -1.16 + k * .14, .55), (.022, .022, 1.)) for sx in (1, -1) for k in range(1, 8)], M['rail'], .004))
# --- balcony B: Japanese mansion balcony, concrete parapet + frosted panel, with an AC unit sitting on it
g = root("Kit_balconyB")
kp(g, bxs("SlabB", [((0, -.6, 0), (3.2, 1.2, .18)), ((0, -1.15, .5), (3.2, .1, .82))] + [((sx * 1.55, -.6, .5), (.1, 1.2, .82)) for sx in (1, -1)], M['slab'], .015))
kp(g, bxs("FrostB", [((0, -1.15, 1.05), (3.0, .02, .3))], M['frost'], 0))
kp(g, bxs("RailB", [((0, -1.15, 1.22), (3.22, .07, .04)), ((0, -1.15, .91), (3.22, .12, .02))] + [((x, -1.15, 1.06), (.03, .03, .32)) for x in (-1.5, -.5, .5, 1.5)], M['galv'], .004))
# --- split AC outdoor unit on wall brackets (0.8 x 0.28 x 0.55)
def ac_unit(parent, ox=0, oy=0, oz=0, brackets=True):
    kp(parent, bxs("ACCase", [((ox, oy - .17, oz + .3), (.8, .28, .55))], M['acb'], .02))
    gr = revolve("ACGrille", [(.0, 0), (.2, 0), (.205, .01), (.21, .0)], M['grille'], seg=28, axis='Y'); gr.location = (ox + .14, oy - .312, oz + .3); kp(parent, gr)
    rings = []
    for k, r in enumerate((.06, .1, .14, .18)):
        t = bpy.data.curves.new("r", 'CURVE'); t.dimensions = '3D'; t.bevel_depth = .006; t.bevel_resolution = 1
        sp = t.splines.new('POLY'); n = 24; sp.points.add(n)
        for i in range(n + 1): a = i / n * 2 * math.pi; sp.points[i].co = (ox + .14 + math.cos(a) * r, oy - .318, oz + .3 + math.sin(a) * r, 1)
        ob = bpy.data.objects.new("ring", t); link(ob); ob.data.materials.append(M['grille']); rings.append(to_mesh_obj(ob))
    for k in range(-1, 2): rings.append(bxs("bar", [((ox + .14 + k * .0, oy - .318, oz + .3), (.42, .008, .008)), ((ox + .14, oy - .318, oz + .3), (.008, .008, .42))], M['grille'], 0))
    kp(parent, join(rings, "ACGuard"))
    kp(parent, bxs("ACFan", [((ox + .14, oy - .27, oz + .3), (.36, .01, .05)), ((ox + .14, oy - .27, oz + .3), (.05, .01, .36))], M['fan'], 0))
    kp(parent, bxs("ACVents", [((ox - .27, oy - .312, oz + .1 + k * .04), (.2, .006, .012)) for k in range(10)], M['grille'], 0))
    if brackets: kp(parent, bxs("ACBracket", [((ox + sx * .3, oy - .17, oz + .015), (.04, .34, .03)) for sx in (1, -1)] + [((ox + sx * .3, oy - .02, oz - .15), (.04, .03, .34)) for sx in (1, -1)], M['rail'], .003))
    kp(parent, tube("ACPipe", [(ox + .42, oy - .12, oz + .2), (ox + .52, oy - .12, oz + .2), (ox + .55, oy - .06, oz + .2), (ox + .55, oy, oz + .2)], .022, M['insul']))
g = root("Kit_ac"); ac_unit(g)
ac_unit(bpy.data.objects["Kit_balconyB"], -.9, -.9, .09, False)
# --- fire escape module: grated landing + one stair flight to the next floor (3.6 m), mirror in game for zig-zag
g = root("Kit_fire")
kp(g, bxs("Grate", [((0, -.62, 0), (4.0, .025, .04))] + [((0, -.06 - k * .05, 0), (4.0, .02, .03)) for k in range(24)] + [((sx * 2, -.62, 0), (.05, 1.25, .08)) for sx in (1, -1)] + [((0, -1.24, 0), (4.0, .06, .1))], M['rail'], .002))
kp(g, bxs("FRail", rail_run(-2, 2, -1.22, .0, 1.0, .16, .02) + [((sx * 2, -.62, 1.0), (.04, 1.2, .04)) for sx in (1, -1)], M['rail'], .003))
L = math.hypot(3.4, 3.6); ang = math.atan2(3.6, 3.4)
from mathutils import Matrix
def stair(parent):
    bm = bmesh.new()
    for yy in (-.36, -.92):
        Mx = Matrix.Translation((0, yy, 1.8)) @ Matrix.Rotation(-ang, 4, 'Y'); bm_box(bm, (0, 0, 0), (L, .04, .2), 0, Mx)
    n = 18
    for k in range(n):
        t = (k + .5) / n; bm_box(bm, (-1.7 + 3.4 * t, -.64, 3.6 * t), (.18, .56, .02), 0)
    Mh = Matrix.Translation((0, -.95, 2.7)) @ Matrix.Rotation(-ang, 4, 'Y'); bm_box(bm, (0, 0, 0), (L, .035, .035), 0, Mh)
    ob = mesh_obj("Stair", bm, [M['rail']], parent); mod_bevel(ob, .003, 1); mod_wn(ob); return ob
stair(g)
kp(g, bxs("Hanger", [((sx * 1.9, -1.2, -.6), (.03, .03, 1.2)) for sx in (1, -1)], M['rail'], 0))
# --- satellite dish
g = root("Kit_dish")
d = revolve("Dish", [(0, 0), (.15, .006), (.3, .025), (.42, .05), (.45, .058), (.44, .066), (.29, .033), (.14, .014), (0, .008)], M['white'], seg=32, axis='Y')
d.rotation_euler = (math.radians(-20), 0, 0); d.location = (0, -.45, .1); kp(g, d)
kp(g, tube("DishArm", [(0, -.42, -.15), (0, -.7, -.05), (0, -.82, .25)], .012, M['galv']))
kp(g, bxs("LNB", [((0, -.84, .3), (.06, .1, .06))], M['grille'], .01))
kp(g, bxs("DishMount", [((0, -.02, 0), (.12, .04, .25)), ((0, -.22, 0), (.04, .4, .04))], M['galv'], .004))
# --- fabric awning (3 m), tint per instance
g = root("Kit_awning")
bm = bmesh.new(); W = 3.0; rows = []
prof = [(0, 0), (-.3, -.08), (-.6, -.2), (-.85, -.36), (-1.0, -.5)]
for xi in range(13):
    x = -W / 2 + W * xi / 12; rows.append([bm.verts.new((x, y, z)) for (y, z) in prof])
for xi in range(12):
    for j in range(len(prof) - 1): bm.faces.new((rows[xi][j], rows[xi + 1][j], rows[xi + 1][j + 1], rows[xi][j + 1]))
val = []
for xi in range(25):
    x = -W / 2 + W * xi / 24; val.append((bm.verts.new((x, -1.0, -.5)), bm.verts.new((x, -1.0, -.72 + .06 * math.cos(xi * math.pi)))))
for xi in range(24): bm.faces.new((val[xi][0], val[xi + 1][0], val[xi + 1][1], val[xi][1]))
ob = mesh_obj("Awning", bm, [M['awn']], g); sol = ob.modifiers.new("s", 'SOLIDIFY'); sol.thickness = .015; mod_wn(ob)
kp(g, bxs("AwnArms", [((sx * 1.45, -.5, -.25), (.03, 1.0, .03)) for sx in (1, -1)] + [((0, -.02, 0), (3.0, .04, .06))], M['rail'], .004))
# --- electric meter cluster + conduit
g = root("Kit_meter")
kp(g, bxs("Meters", [((-.25, -.08, 0), (.3, .16, .45)), ((.12, -.07, .05), (.24, .14, .34)), ((.42, -.06, -.1), (.2, .12, .2))], M['box'], .012))
kp(g, bxs("MeterGlass", [((-.25, -.165, .05), (.18, .01, .14))], M['glass'], 0))
for k, x in enumerate((-.3, -.2, .12, .42)): kp(g, tube("Conduit", [(x, -.06, .2 if k < 2 else .1), (x, -.06, 2.6 + k * .2)], .018, M['dark']))
kp(g, cyl_obj("MeterLamp", (.12, -.145, .15), .015, .015, .01, M['redlamp'], seg=10, rot=(math.pi / 2, 0, 0)))
# --- rooftop: FRP panel water tank on a steel stand
g = root("Kit_tank")
kp(g, bxs("TankStand", [((x, y, .6), (.08, .08, 1.2)) for x in (-1, 1) for y in (-.8, .8)] + [((0, y, 1.2), (2.1, .08, .1)) for y in (-.8, .8)] + [((x, 0, 1.2), (.1, 1.7, .1)) for x in (-1, 1)], M['steel'], .006))
kp(g, bxs("Tank", [((0, 0, 2.15), (2.0, 1.6, 1.8))], M['tank'], .04))
kp(g, bxs("TankRibs", [((x, 0, 2.15), (.04, 1.64, 1.84)) for x in (-.5, 0, .5)] + [((0, y, 2.15), (2.04, .04, 1.84)) for y in (-.4, .4)] + [((0, 0, z), (2.04, 1.64, .04)) for z in (1.7, 2.6)], M['tank'], .01))
kp(g, bxs("TankLadder", [((sx * .2, -.84, 1.6), (.03, .03, 3.2)) for sx in (1, -1)] + [((0, -.84, .2 + k * .3), (.4, .02, .02)) for k in range(10)], M['galv'], 0))
kp(g, tube("TankPipe", [(.7, .82, 1.5), (.7, .9, 1.5), (.7, .9, .05)], .04, M['galv']))
# --- rooftop condenser block with two fans
g = root("Kit_hvac")
kp(g, bxs("HVACBody", [((0, 0, .55), (2.2, 1.1, 1.0))], M['acb'], .03))
kp(g, bxs("HVACLouvre", [((0, -.555, .2 + k * .07), (2.0, .01, .025)) for k in range(10)], M['grille'], 0))
for x in (-.55, .55):
    r = revolve("HVACFanRing", [(.0, 1.05), (.42, 1.05), (.44, 1.12), (.40, 1.14), (.38, 1.08), (0, 1.08)], M['grille'], seg=32, axis='Z'); r.location = (x, 0, 0); kp(g, r)
    kp(g, bxs("HVACBlades", [((x, 0, 1.09), (.7, .07, .01)), ((x, 0, 1.09), (.07, .7, .01))], M['fan'], 0))
kp(g, bxs("HVACFeet", [((x, 0, .03), (.12, 1.2, .06)) for x in (-.9, .9)], M['steel'], .005))
# --- antenna mast with yagi elements and an aircraft lamp
g = root("Kit_antenna")
kp(g, cyl_obj("Mast", (0, 0, 2.5), .03, .025, 5.0, M['galv'], seg=10))
kp(g, bxs("Yagi", [((0, -k * .18, 4.2), (.6 - k * .05, .012, .012)) for k in range(7)] + [((0, -.55, 4.2), (.02, 1.2, .02))] + [((0, -k * .14, 3.4), (.45 - k * .04, .01, .01)) for k in range(5)] + [((0, -.3, 3.4), (.02, .7, .02))], M['galv'], 0))
kp(g, bxs("MastBase", [((0, 0, .05), (.4, .4, .1))], M['steel'], .01))
for a in (0, 2.1, 4.2): kp(g, tube("Guy", [(0, 0, 3.0), (math.cos(a) * 1.4, math.sin(a) * 1.4, .02)], .004, M['steel']))
kp(g, cyl_obj("MastLamp", (0, 0, 5.05), .04, .04, .08, M['redlamp'], seg=10))
# ------------------------------------------------------------------ export + preview
path = os.path.join(ASSETS, "props.glb")
for o in sc.objects: o.select_set(False)
def sel(o):
    o.select_set(True)
    for c in o.children: sel(c)
for r in ROOTS: sel(r)
bpy.context.view_layer.objects.active = ROOTS[0]
bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_apply=True, export_yup=True, export_materials='EXPORT')
st = {r.name: stats(r) for r in ROOTS}
xs = [-5, -2.4, 0, 1.6, 3.1, 4.3, 5.4, 6.4]
for r, x in zip(ROOTS[:8], xs): r.location = (x, 0, 0); r.rotation_euler = (0, 0, math.radians(-25))
for i, r in enumerate(ROOTS[8:]): r.location = (-8 + (i % 6) * 4.2, 7 + (i // 6) * 6, 1.5 if r.name in ('Kit_balcony','Kit_balconyB','Kit_ac','Kit_fire','Kit_dish','Kit_awning','Kit_meter') else 0); r.rotation_euler = (0, 0, math.radians(-25))
cam = studio(sc, target=(0, 0, 1.2), samples=64)
shot_at(sc, cam, os.path.join(ASSETS, "renders", "props_a.png"), (1.2, -11, 3.2), (0.8, 0, 1.6), 40)
shot_at(sc, cam, os.path.join(ASSETS, "renders", "kit_a.png"), (2.5, -6, 5.5), (2.5, 9.5, 2.0), 35)
# KITMARK2
out({"stats": st, "glb": os.path.getsize(path), "t": time.time() - T0})
# ------------------------------------------------------------------ NSM export for the Unity game
exec(open(os.path.join(ASSETS, "nsm.py")).read())
for i, r in enumerate(ROOTS): r.location = (0, 0, 0); r.rotation_euler = (0, 0, 0)
w = Writer()
for r in ROOTS: w.add_tree(r)
os.makedirs(os.path.join(ASSETS, "nsm"), exist_ok=True)
print("NSRESULT_NSM", json.dumps(w.save(os.path.join(ASSETS, "nsm", "props.nsm"))))
