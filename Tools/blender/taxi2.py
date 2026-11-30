# Night Shift HD taxi T-42 (from the user's references): a faceted wedge racer with a rear wing frame, glass canopy,
# TAXI roof box, orange light strips, disc wheels with glowing rings, and a worn white / gunmetal / yellow livery.
# Also the T-917 kei delivery truck. Exports NSM: cab2.nsm (Cab, Wheel) and kei.nsm (Veh_kei, KeiWheel).
# Coordinates: P(x, u, z) with u = forward (Blender -Y), z up. Box UVs (1 unit = 1 m) for the wear textures.
import bpy, bmesh, math, os, time, json
from mathutils import Vector, Matrix
A = os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets")
exec(open(os.path.join(A, "nslib.py")).read())
exec(open(os.path.join(A, "nsm.py")).read())
T0 = time.time(); sc = reset()
def M_(n, c, metal=0, rough=.6, e=None, es=0, alpha=1): return mat(n, c, metal, rough, emit=e, estr=es, alpha=alpha)
MT = {
    'white': M_("PanelWhite", (.62, .6, .55), .1, .55), 'dark': M_("PanelDark", (.06, .065, .07), .3, .5), 'yellow': M_("PanelYellow", (.75, .42, .03), .1, .5),
    'under': M_("Under", (.02, .02, .02), .2, .7), 'trim': M_("TrimBlack", (.012, .012, .014), .4, .45), 'glass': M_("Glass", (.02, .015, .01), 0, .05, alpha=.4),
    'glow': M_("StripOrange", (1, .45, .08), 0, .3, e=(1, .42, .06), es=12), 'tail': M_("TailLight", (1, .05, .03), 0, .3, e=(1, .05, .02), es=8),
    'vent': M_("Vent", (.01, .01, .01), .5, .6), 'sign': M_("SignFace", (1, .55, .1), 0, .4, e=(1, .5, .1), es=6), 'screen': M_("Screen", (1, .5, .1), 0, .3, e=(1, .45, .08), es=3),
    'seat': M_("Seat", (.12, .07, .04), 0, .6), 'tyre': M_("Rubber", (.02, .02, .02), 0, .85), 'disc': M_("WheelDisc", (.5, .49, .46), .4, .45),
    'ring': M_("RingGlow", (1, .45, .08), 0, .3, e=(1, .42, .06), es=10), 'metal': M_("Metal", (.2, .2, .21), .9, .35),
    'dtaxi': M_("Decal_taxi", (1, 1, 1)), 'dnum': M_("Decal_t42", (1, 1, 1)), 'dhood': M_("Decal_hood", (1, 1, 1)), 'dstripe': M_("Decal_stripes", (1, 1, 1)),
    'kwhite': M_("KeiWhite", (.6, .58, .54), .1, .55), 'kpurple': M_("KeiPurple", (.16, .06, .3), .1, .5), 'dkei': M_("Decal_kei", (1, 1, 1)), 'darrow': M_("Decal_arrow", (1, 1, 1)),
}
ORDER = list(MT.keys())
def P(x, u, z): return Vector((x, -u, z))

def box_uv(ob):
    me = ob.data
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    uvl = me.uv_layers.active.data; mw = ob.matrix_world
    for poly in me.polygons:
        n = poly.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for li in poly.loop_indices:
            p = mw @ me.vertices[me.loops[li].vertex_index].co
            uvl[li].uv = (p.y, p.z) if ax == 0 else ((p.x, p.z) if ax == 1 else (p.x, p.y))

def obj_from_bm(name, bm, mats, parent=None):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); link(ob, parent)
    for m in mats: me.materials.append(m)
    for p in me.polygons: p.use_smooth = False
    return ob

def hull(name, stations, parent, closed_ends=True):
    """faceted hull from half-profiles (x>=0, bottom centre → top centre) mirrored to full rings"""
    bm = bmesh.new(); rings = []
    for (u, prof) in stations:
        full = [(-x, z) for (x, z) in reversed(prof[1:-1])] + list(prof)   # left side reversed, then right side incl. centres
        # ring order: bottom-centre, right side up, top-centre, left side down
        ring_pts = list(prof) + [(-x, z) for (x, z) in reversed(prof[1:-1])]
        rings.append([bm.verts.new(P(x, u, z)) for (x, z) in ring_pts])
    n = len(rings[0])
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            try: bm.faces.new((a[i], a[j], b[j], b[i]))
            except ValueError: pass
    if closed_ends:
        bm.faces.new(rings[0]); bm.faces.new(list(reversed(rings[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj_from_bm(name, bm, [MT[k] for k in ORDER], parent)

def livery(ob, rule):
    me = ob.data
    for p in me.polygons:
        c = ob.matrix_world @ p.center; n = (ob.matrix_world.to_3x3() @ p.normal).normalized()
        p.material_index = ORDER.index(rule(c.x, -c.y, c.z, n))

def bx(name, c, s, m, parent, rot=None):
    bm = bmesh.new(); bm_box(bm, (0, 0, 0), s, ORDER.index(m))
    ob = obj_from_bm(name, bm, [MT[k] for k in ORDER], parent); ob.location = c
    if rot: ob.rotation_euler = rot
    return ob

def decal(name, m, corners, parent):
    """textured quad from 4 corners (bl, br, tr, tl) with 0..1 UVs"""
    bm = bmesh.new(); vs = [bm.verts.new(c) for c in corners]; f = bm.faces.new(vs); f.material_index = ORDER.index(m)
    uvl = bm.loops.layers.uv.new('UVMap')
    for l, uv in zip(f.loops, [(0, 0), (1, 0), (1, 1), (0, 1)]): l[uvl].uv = uv
    ob = obj_from_bm(name, bm, [MT[k] for k in ORDER], parent); ob["keepuv"] = 1; return ob

# =============================================================== TAXI T-42
ROOT = empty("Cab"); KIDS = []
ST = [
    (-2.60, [(0, .36), (.95, .36), (1.0, .55), (.98, .82), (.62, .92), (0, .94)]),
    (-2.25, [(0, .26), (1.04, .26), (1.10, .50), (1.07, .88), (.74, .99), (0, 1.01)]),
    (-1.45, [(0, .24), (1.06, .24), (1.12, .52), (1.08, .92), (.76, 1.04), (0, 1.06)]),
    (-0.50, [(0, .24), (1.02, .24), (1.07, .48), (1.04, .84), (.71, .93), (0, .95)]),
    (0.60, [(0, .24), (1.00, .24), (1.04, .45), (1.00, .74), (.62, .81), (0, .83)]),
    (1.50, [(0, .25), (1.04, .25), (1.08, .44), (1.03, .69), (.56, .73), (0, .73)]),
    (2.15, [(0, .28), (.94, .28), (.97, .40), (.90, .55), (.42, .59), (0, .59)]),
    (2.62, [(0, .35), (.76, .35), (.80, .42), (.72, .46), (.24, .48), (0, .48)]),
]
body = hull("Body", ST, ROOT)
# wheel arches
for u in (1.50, -1.45):
    for sx in (1, -1):
        cut = cyl_obj("arch", (sx * .98, -u, .37), .45, .45, .56, MT['trim'], seg=14, rot=(0, math.radians(90), 0), bev=0)
        boolean(body, cut)
def taxi_rule(x, u, z, n):
    if n.z < -.6: return 'under'
    if z < .46: return 'dark'
    if abs(n.x) > .45 and -1.55 < u < .05 and .46 < z < .95: return 'yellow'
    if abs(n.x) > .45 and .05 < u < 1.2 and .46 < z < .74: return 'dark'
    if n.z > .45 and abs(x) < .36 and u > .35: return 'dark'
    if u < -2.4: return 'dark'
    return 'white'
livery(body, taxi_rule)
KIDS.append(body)
# canopy glass with frame
CAN = [(-1.25, [(0, 1.0), (.70, 1.0), (.52, 1.24), (0, 1.30)]), (-0.25, [(0, .92), (.68, .92), (.52, 1.28), (0, 1.35)]),
       (0.55, [(0, .82), (.60, .82), (.42, 1.08), (0, 1.13)]), (1.05, [(0, .76), (.52, .76), (.2, .80), (0, .80)])]
can = hull("Canopy", CAN, ROOT); livery(can, lambda x, u, z, n: 'glass'); KIDS.append(can)
for (u0, u1, s) in ((-1.25, -.25, 1), (-.25, .55, 1)):
    pass
for sgn in (1, -1):   # canopy side frames and centre spine
    KIDS.append(tube("CanFrame", [P(sgn * .70, -1.25, 1.0), P(sgn * .68, -.25, .93), P(sgn * .60, .55, .83), P(sgn * .52, 1.05, .77)], .025, MT['trim'], ROOT))
    KIDS.append(tube("CanRail", [P(sgn * .52, -1.25, 1.24), P(sgn * .52, -.25, 1.28), P(sgn * .42, .55, 1.08)], .02, MT['trim'], ROOT))
KIDS.append(tube("CanSpine", [P(0, -1.25, 1.31), P(0, -.25, 1.36), P(0, .55, 1.14), P(0, 1.05, .81)], .03, MT['trim'], ROOT))
KIDS.append(tube("BPillar", [P(.69, -.25, .93), P(.52, -.25, 1.28), P(0, -.25, 1.36), P(-.52, -.25, 1.28), P(-.69, -.25, .93)], .03, MT['trim'], ROOT))
# interior: seats, dash screen
for x in (-.32, .32):
    KIDS.append(bx("Seat", P(x, -.6, .62), (.42, .5, .12), 'seat', ROOT)); KIDS.append(bx("SeatBack", P(x, -.85, .85), (.42, .1, .45), 'seat', ROOT))
KIDS.append(bx("Dash", P(0, .35, .74), (1.1, .25, .1), 'trim', ROOT)); KIDS.append(bx("DashScreen", P(.15, .3, .82), (.4, .02, .14), 'screen', ROOT, rot=(math.radians(-60), 0, 0)))
# rear wing frame
for sgn in (1, -1):
    KIDS.append(bx("WingPlate", P(sgn * .98, -2.55, 1.12), (.08, .75, .55), 'dark', ROOT))
    KIDS.append(bx("WingStrut", P(sgn * .98, -2.2, .98), (.07, .35, .2), 'dark', ROOT, rot=(math.radians(-25), 0, 0)))
    for k in range(4): KIDS.append(bx("WingVent", P(sgn * 1.025, -2.5 - k * .08 + .1, 1.1 + 0 * k), (.01, .04, .3), 'vent', ROOT))
KIDS.append(bx("Wing", P(0, -2.62, 1.42), (2.08, .7, .08), 'dark', ROOT, rot=(math.radians(-4), 0, 0)))
KIDS.append(bx("WingLip", P(0, -2.28, 1.46), (1.9, .06, .04), 'glow', ROOT))
KIDS.append(bx("WingRear", P(0, -2.98, 1.3), (2.08, .06, .28), 'dark', ROOT))
KIDS.append(bx("TailBar", P(0, -2.6, .62), (1.7, .04, .07), 'tail', ROOT))
# side intakes with glowing slats
for sgn in (1, -1):
    KIDS.append(bx("Intake", P(sgn * 1.09, -.75, .63), (.06, .9, .3), 'vent', ROOT))
    for k in range(3): KIDS.append(bx("IntakeGlow", P(sgn * 1.125, -1.05 + k * .14, .63), (.012, .03, .22), 'glow', ROOT))
    KIDS.append(bx("SideStrip", P(sgn * 1.03, .1, .28), (.02, 1.1, .03), 'glow', ROOT))
    KIDS.append(bx("RearStrip", P(sgn * 1.07, -1.95, .28), (.02, .5, .03), 'glow', ROOT))
    KIDS.append(bx("Skirt", P(sgn * 1.02, -.05, .24), (.07, 1.8, .08), 'trim', ROOT))
    # nose light bar segments + intake
    KIDS.append(bx("NoseLight", P(sgn * .45, 2.58, .41), (.5, .03, .035), 'glow', ROOT, rot=(0, 0, math.radians(sgn * -12))))
    KIDS.append(bx("NoseIntake", P(sgn * .55, 2.1, .33), (.35, .25, .05), 'vent', ROOT))
    KIDS.append(bx("Mirror", P(sgn * .78, .85, .9), (.06, .14, .07), 'dark', ROOT))
KIDS.append(bx("Splitter", P(0, 2.45, .31), (1.5, .4, .025), 'trim', ROOT))
# roof sign box and antenna
KIDS.append(bx("SignBox", P(0, -.55, 1.47), (.92, .34, .2), 'trim', ROOT))
for sgn in (1, -1): KIDS.append(decal("SignFace", 'sign', [P(-sgn * .43, -.55 + sgn * .175, 1.385), P(sgn * .43, -.55 + sgn * .175, 1.385), P(sgn * .43, -.55 + sgn * .175, 1.56), P(-sgn * .43, -.55 + sgn * .175, 1.56)], ROOT))
KIDS.append(cyl_obj("Antenna", P(.45, -2.0, 1.25), .008, .004, .7, MT['metal'], seg=6))
KIDS[-1].parent = ROOT
# decals: タクシー TAXI on the yellow panel, T-42 + barcode, hood number, hazard bars
for sgn in (1, -1):
    xs = sgn * 1.13; f = 1 if sgn > 0 else -1
    a, b = (-.15, -1.45) if sgn > 0 else (-1.45, -.15)
    KIDS.append(decal("DTaxi", 'dtaxi', [P(xs, a, .5), P(xs, b, .5), P(xs, b, .9), P(xs, a, .9)], ROOT))
    a, b = (1.1, .15) if sgn > 0 else (.15, 1.1)
    KIDS.append(decal("DNum", 'dnum', [P(xs - sgn * .06, a, .48), P(xs - sgn * .06, b, .48), P(xs - sgn * .06, b, .7), P(xs - sgn * .06, a, .7)], ROOT))
KIDS.append(decal("DHood", 'dhood', [P(.32, 1.0, .79), P(-.32, 1.0, .79), P(-.32, 1.95, .62), P(.32, 1.95, .62)], ROOT))
for k in KIDS:
    if k.parent is None: k.parent = ROOT
# ---- wheel: chunky tyre, flat disc cover, glowing ring
WR = empty("Wheel")
def wheel_parts(root, R=.37, W=.3, ringm='ring'):
    t = revolve("Tyre", [(R * .72, -W / 2), (R * .96, -W / 2), (R, -W / 2 + .03), (R, W / 2 - .03), (R * .96, W / 2), (R * .72, W / 2)], MT['tyre'], seg=40, axis='X'); t.parent = root
    for i in range(40):   # tread blocks
        a = i / 40 * 2 * math.pi
        b = bx("Tread", (0, math.cos(a) * (R + .002), math.sin(a) * (R + .002)), (W * .78, .035, .008), 'tyre', root, rot=(a, 0, 0))
    d = revolve("Disc", [(0, W / 2 - .01), (R * .7, W / 2 - .02), (R * .72, W / 2 - .05)], MT['disc'], seg=40, axis='X'); d.parent = root
    r = revolve("Ring", [(R * .62, W / 2 - .005), (R * .66, W / 2 - .005), (R * .66, W / 2 - .02), (R * .62, W / 2 - .02)], MT[ringm], seg=48, axis='X'); r.parent = root
    for k in range(3): bx("DiscCut", (W / 2 - .008, math.cos(k * 2.1) * R * .35, math.sin(k * 2.1) * R * .35), (.005, .02, R * .35), 'trim', root, rot=(k * 2.1, 0, 0))
    h = revolve("Hub", [(0, -W / 2 + .02), (R * .7, -W / 2 + .03)], MT['dark'], seg=24, axis='X'); h.parent = root
wheel_parts(WR)
rim = empty("Rim_stock"); rim.parent = WR
# =============================================================== KEI TRUCK T-917
KR = empty("Veh_kei")
KST = [(-1.85, [(0, .42), (.78, .42), (.8, .55), (.8, .82), (0, .82)]), (-0.15, [(0, .42), (.78, .42), (.8, .55), (.8, .82), (0, .82)])]
bed = hull("Bed", KST, KR); livery(bed, lambda x, u, z, n: 'kpurple' if (abs(n.x) > .5 and -1.3 < u < -.2 and z > .5) else ('dark' if z < .5 else 'kwhite'))
CST = [(-0.15, [(0, .42), (.8, .42), (.82, .55), (.82, 1.55), (.62, 1.75), (0, 1.77)]), (0.55, [(0, .42), (.8, .42), (.82, .55), (.82, 1.5), (.62, 1.72), (0, 1.74)]),
       (1.05, [(0, .38), (.8, .38), (.82, .5), (.8, .85), (.7, 1.45), (0, 1.5)]), (1.25, [(0, .38), (.78, .38), (.78, .5), (.74, .8), (.3, .81), (0, .82)])]
cab_k = hull("KeiCab", CST, KR)
for u in (.75, -1.35):
    cut = cyl_obj("arch", (0, -u, .3), .38, .38, 3, MT['trim'], seg=12, rot=(0, math.radians(90), 0), bev=0); boolean(cab_k if u > 0 else bed, cut)
def kei_rule(x, u, z, n):
    if n.z < -.6: return 'under'
    if z < .52: return 'dark'
    if u > .95 and n.y < -.3 and z > .9: return 'glass'      # windscreen (faces forward = -Y)
    if abs(n.x) > .6 and .1 < u < .95 and z > 1.0: return 'glass'
    return 'kwhite'
livery(cab_k, kei_rule)
for sgn in (1, -1):
    bx("BedRail", P(sgn * .78, -1.0, .9), (.04, 1.7, .04), 'metal', KR); bx("BedPost", P(sgn * .78, -1.82, .86), (.05, .05, .1), 'metal', KR)
    bx("KeiLight", P(sgn * .55, 1.26, .56), (.35, .02, .04), 'glow', KR); bx("KeiTail", P(sgn * .62, -1.86, .55), (.2, .02, .1), 'tail', KR)
    bx("KeiMirror", P(sgn * .92, .95, 1.15), (.06, .12, .16), 'dark', KR)
    bx("KeiStrip", P(sgn * .81, -.3, .45), (.02, .4, .03), 'glow', KR)
    xs = sgn * .835; a, b = (.85, .05) if sgn > 0 else (.05, .85)
    decal("DKei", 'dkei', [P(xs, a, .75), P(xs, b, .75), P(xs, b, 1.05), P(xs, a, 1.05)], KR)
    xs = sgn * .815; a, b = (-.25, -1.75) if sgn > 0 else (-1.75, -.25)
    decal("DArrow", 'darrow', [P(xs, a, .5), P(xs, b, .5), P(xs, b, .8), P(xs, a, .8)], KR)
bx("RoofPod", P(0, .1, 1.86), (1.2, .5, .16), 'dark', KR); bx("RoofBar", P(0, .36, 1.88), (.6, .02, .05), 'glow', KR)
bx("Tower", P(.62, -.25, 1.3), (.3, .3, 1.0), 'kwhite', KR); bx("Bumper", P(0, 1.27, .42), (1.6, .1, .14), 'dark', KR)
cyl_obj("KeiAntenna", P(.5, -.1, 2.2), .008, .004, .6, MT['metal'], seg=6).parent = KR
KW = empty("KeiWheel"); wheel_parts(KW, R=.3, W=.22, ringm='glow')
# =============================================================== UVs, export, preview
for ob in bpy.data.objects:
    if ob.type == 'MESH':
        for m in ob.modifiers: pass
for ob in list(bpy.data.objects):
    if ob.type == 'MESH' and not ob.get("keepuv"):
        apply_all(ob) if ob.modifiers else None
        box_uv(ob)
os.makedirs(os.path.join(A, "nsm"), exist_ok=True)
w = Writer(); w.add_tree(ROOT); w.add_tree(WR); i1 = w.save(os.path.join(A, "nsm", "cab2.nsm"))
w = Writer(); w.add_tree(KR); w.add_tree(KW); i2 = w.save(os.path.join(A, "nsm", "kei.nsm"))
# preview render: taxi with wheels placed, kei behind
for (x, u) in ((-.86, 1.5), (.86, 1.5), (-.86, -1.45), (.86, -1.45)):
    c = WR.copy(); bpy.context.collection.objects.link(c)
    for ch in WR.children:
        cc = ch.copy(); bpy.context.collection.objects.link(cc); cc.parent = c
    c.location = P(x, u, .37); c.scale = (-1 if x < 0 else 1, 1, 1)
KR.location = (3.2, 2.5, 0)
cam = studio(sc, target=(0, 0, .7), samples=96)
shot_at(sc, cam, os.path.join(A, "renders", "taxi2_a.png"), (5.5, -6.5, 2.2), (0.4, 0, .7), 40)
shot_at(sc, cam, os.path.join(A, "renders", "taxi2_b.png"), (-4.5, 5.5, 2.6), (0.4, 0, .8), 40)
out({"cab2": i1, "kei": i2, "t": time.time() - T0})
# TAXI2MARK3
