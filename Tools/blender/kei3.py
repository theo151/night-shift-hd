# KEI3MARK1 — Night Shift HD: T-917 kei delivery truck rebuilt from the user's reference (worn white cab-over, purple /
# orange bed livery with a big white arrow, dark chassis, roof light module, tall rear tower, huge tinted windscreen).
# Same pipeline as taxi3 (ns3lib): lofted faceted cab + boxes and booleans, procedural livery baked to a 4K atlas.
# NS_STAGE = preview | bake.  Car coords: x lateral, u forward, z up; P(x, u, z) -> Blender (x, -u, z).
import bpy, bmesh, math, os, sys, time, json
from mathutils import Vector, Matrix
A = os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets")
exec(open(os.path.join(A, "nslib.py")).read())
exec(open(os.path.join(A, "nsm.py")).read())
STAGE = os.environ.get("NS_STAGE", "preview")
OUT = os.path.join(A, "kei3"); SRC = os.path.join(A, "taxi3", "src"); REN = os.path.join(OUT, "renders"); BAKE = os.path.join(OUT, "bake")
for d in (OUT, REN, BAKE): os.makedirs(d, exist_ok=True)
T0 = time.time(); sc = reset(); MATS.clear()
def log(*a): print("K3", round(time.time() - T0, 1), *a, flush=True)
exec(open(os.path.join(A, "ns3lib.py")).read())

WHITE = (.50, .49, .46); GUN = (.03, .032, .036); PURPLE = (.06, .018, .135); WIN = (.008, .008, .009)
WF, WR, WZ, WRAD, TRACK = 1.02, -1.02, .30, .30, .64

def livery(name, dark=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nb = NB(nt)
    for n in list(nt.nodes):
        if n.type != 'OUTPUT_MATERIAL': nt.nodes.remove(n)
    out = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]; bsdf = nb.node('ShaderNodeBsdfPrincipled')
    tc = nb.node('ShaderNodeTexCoord'); geo = nb.node('ShaderNodeNewGeometry')
    so = nb.node('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Object'], so.inputs[0])
    sn = nb.node('ShaderNodeSeparateXYZ'); nt.links.new(geo.outputs['Normal'], sn.inputs[0])
    x, z = so.outputs[0], so.outputs[2]; u = nb.mul(so.outputs[1], -1.0); ax = nb.ab(x)
    nx, ny, nz = sn.outputs[0], sn.outputs[1], sn.outputs[2]
    side = nb.ss(.45, .6, nb.ab(nx)); front = nb.ss(.4, .6, nb.mul(ny, -1.0)); top = nb.ss(.5, .7, nz); under = nb.ss(-.4, -.6, nz)
    cab = nb.step(.36, u)
    # zones
    low = nb.clamp(nb.add(nb.inv(nb.step(.60, z)), under))
    bumper = nb.mul(nb.step(1.60, u), nb.inv(nb.step(.99, z)))
    # windows (painted deep tint under the glass quads)
    wside = nb.mul(side, nb.mul(nb.band(z, 1.09, 1.74), nb.mul(nb.step(.50, u), nb.inv(nb.step(nb.sub(1.38, nb.mul(nb.sub(z, 1.09), .30)), u)))))
    wfront = nb.mul(front, nb.mul(nb.band(z, 1.04, 1.80), nb.inv(nb.step(.60, ax))))
    win = nb.clamp(nb.add(wside, nb.mul(nb.mul(nb.step(1.37, u), nb.band(z, 1.04, 1.82)), nb.inv(nb.step(.62, ax)))))
    # purple band: bed sides + lower rear of the door, slanted front edge
    pfront = nb.sub(.62, nb.mul(nb.sub(z, .60), .9))
    purple = nb.mul(side, nb.mul(nb.band(z, .60, 1.07), nb.mul(nb.inv(nb.step(pfront, u)), nb.step(-1.30, u))))
    col = WHITE
    col = nb.mixc(purple, col, PURPLE); col = nb.mixc(low, col, GUN); col = nb.mixc(bumper, col, GUN)
    if dark: col = GUN
    sgn = nb.step(0.0, x, .0005)
    def side_st(u0, w, z0, h):
        sl = nb.div(nb.sub(u, u0), w); sr = nb.div(nb.sub(u0 + w, u), w)
        return nb.add(sl, nb.mul(sgn, nb.sub(sr, sl))), nb.div(nb.sub(z, z0), h)
    if not dark:
        for (f, u0, w, z0, asp, msk) in (("kv_arrow.png", -1.20, 1.55, .66, 560 / 2048, side), ("kv_slash.png", -1.50, .38, .64, 1.0, side),
                                         ("kv_door.png", .66, .52, .72, 760 / 1400, side), ("kv_qr.png", .44, .14, .80, 1.0, side),
                                         ("kv_hazard.png", -1.72, .20, .72, .5, side), ("kv_t917.png", -.64, .32, .37, 420 / 1400, side)):
            s_, t_ = side_st(u0, w, z0, w * asp); c, a = nb.tex(os.path.join(SRC, f), s_, t_); col = nb.mixc(nb.mul(a, msk), col, c)
        s_ = nb.div(nb.sub(x, .14), .48); t_ = nb.div(nb.sub(z, .56), .48 * 420 / 1400)
        c, a = nb.tex(os.path.join(SRC, "kv_t917.png"), s_, t_); col = nb.mixc(nb.mul(a, front), col, c)
        rear = nb.ss(.4, .6, ny)   # tailgate: big T-917 and hazard stripes, read by the car behind
        s_ = nb.div(nb.sub(.30, x), .60); t_ = nb.div(nb.sub(z, .80), .60 * 420 / 1400)
        c, a = nb.tex(os.path.join(SRC, "kv_t917d.png"), s_, t_); col = nb.mixc(nb.mul(a, rear), col, c)
        s_ = nb.div(nb.sub(.70, x), .34); t_ = nb.div(nb.sub(z, .63), .17)
        c, a = nb.tex(os.path.join(SRC, "kv_hazard.png"), s_, t_); col = nb.mixc(nb.mul(a, rear), col, c)
        s_ = nb.div(nb.sub(-.36, x), .34); t_ = nb.div(nb.sub(z, .63), .17)
        c, a = nb.tex(os.path.join(SRC, "kv_hazard.png"), s_, t_); col = nb.mixc(nb.mul(a, rear), col, c)
    col = nb.mixc(win, col, WIN)
    # seams
    g = 0.0
    for sm in [nb.mul(nb.line(u, u0), nb.band(z, .30, 1.80)) for u0 in (.44, 1.37)] + [nb.mul(nb.line(z, 1.07), cab), nb.line(z, .60),
               nb.mul(nb.line(z, .99), nb.step(1.5, u))] + [nb.mul(nb.line(u, u0), nb.band(z, .62, 1.06)) for u0 in (-.30, -1.0)]:
        g = nb.add(g, nb.mul(sm, nb.clamp(nb.add(side, front))))
    g = nb.clamp(nb.mul(g, nb.inv(win))); col = nb.mulc(col, nb.sub(1.0, nb.mul(g, .7)))
    # heavy wear (this truck works for a living)
    bev = nb.node('ShaderNodeBevel', samples=16); bev.inputs['Radius'].default_value = .035
    dot = nb.node('ShaderNodeVectorMath', operation='DOT_PRODUCT'); nt.links.new(bev.outputs[0], dot.inputs[0]); nt.links.new(geo.outputs['Normal'], dot.inputs[1])
    edge = nb.ss(.03, .16, nb.inv(dot.outputs['Value']))
    n1 = nb.noise(tc.outputs['Object'], 8.0, 12, .72)
    chips = nb.mul(nb.ss(.64, .67, nb.add(n1, nb.mul(edge, .45))), nb.inv(win))
    mp = nb.node('ShaderNodeMapping'); nt.links.new(tc.outputs['Object'], mp.inputs[0]); mp.inputs['Scale'].default_value = (1.0, 1.0, .12)
    streak = nb.mul(nb.ss(.5, .8, nb.noise(mp.outputs[0], 16.0, 3, .5)), nb.mul(side, nb.inv(win)))
    specks = nb.ss(.68, .71, nb.noise(tc.outputs['Object'], 240.0, 2, .5))
    vor = nb.node('ShaderNodeTexVoronoi', feature='DISTANCE_TO_EDGE'); vor.inputs['Scale'].default_value = 8.0
    mp2 = nb.node('ShaderNodeMapping'); nt.links.new(tc.outputs['Object'], mp2.inputs[0]); mp2.inputs['Scale'].default_value = (1, 3.0, 1.4)
    nt.links.new(mp2.outputs[0], vor.inputs['Vector'])
    scr = nb.mul(nb.inv(nb.ss(.0, .008, vor.outputs['Distance'])), nb.mul(nb.ss(.64, .72, nb.noise(tc.outputs['Object'], 3.0, 2, .5)), nb.inv(win)))
    ao = nb.node('ShaderNodeAmbientOcclusion', samples=32, only_local=True); ao.inputs['Distance'].default_value = .3
    dirt = nb.inv(ao.outputs['AO'])
    col = nb.mulc(col, nb.sub(1.0, nb.mul(dirt, .6)))
    col = nb.mixc(nb.mul(streak, .45), col, (.15, .13, .11))
    col = nb.mixc(nb.mul(scr, .3), col, (.28, .27, .25))
    col = nb.mixc(nb.mul(specks, .6), col, (.09, .085, .08))
    col = nb.mixc(chips, col, (.15, .14, .13))
    rough = nb.add(nb.add(.5 if not dark else .58, nb.mul(dirt, .25)), nb.add(nb.mul(g, .2), nb.mul(streak, .2)))
    rough = nb.add(nb.mul(rough, nb.inv(chips)), nb.mul(chips, .35)); rough = nb.add(nb.mul(rough, nb.inv(win)), nb.mul(win, .08))
    metal = nb.mul(chips, .8)
    bev2 = nb.node('ShaderNodeBevel', samples=16); bev2.inputs['Radius'].default_value = .012
    bump = nb.node('ShaderNodeBump'); bump.inputs['Strength'].default_value = .7; bump.inputs['Distance'].default_value = .004
    nb.put(nb.add(nb.mul(g, -1.0), nb.mul(chips, -.3)), bump.inputs['Height']); nt.links.new(bev2.outputs[0], bump.inputs['Normal'])
    nt.links.new(col, bsdf.inputs['Base Color']); nb.put(rough, bsdf.inputs['Roughness']); nb.put(metal, bsdf.inputs['Metallic'])
    nt.links.new(bump.outputs[0], bsdf.inputs['Normal']); nt.links.new(bsdf.outputs[0], out.inputs[0])
    return m

BODY = livery("K3_Body"); BODYD = livery("K3_BodyDark", dark=True)
def M_(n, c, metal=0, rough=.6, e=None, es=0, alpha=1): return mat(n, c, metal, rough, emit=e, estr=es, alpha=alpha)
MT = dict(under=M_("Under", (.018, .018, .02), .1, .75), vent=M_("Vent", (.012, .012, .013), .6, .5), trim=M_("TrimBlack", (.02, .02, .022), .2, .45),
          metal=M_("Metal", (.25, .25, .26), .9, .32), glow=M_("StripOrange", (1, .5, .1), 0, .3, e=(1, .42, .06), es=14),
          tail=M_("TailLight", (1, .08, .03), 0, .3, e=(1, .07, .02), es=10), screen=M_("Screen", (1, .55, .12), 0, .25, e=(1, .55, .12), es=3),
          tyre=M_("Rubber", (.016, .016, .018), 0, .8), disc=M_("WheelDisc", (.26, .25, .24), .5, .5), warm=M_("CabinGlow", (1, .55, .2), 0, .4, e=(1, .5, .16), es=5), plate=M_("Plate", (.8, .8, .75), 0, .4, e=(1, 1, .95), es=.6))
t_ = MT['screen'].node_tree.nodes.new('ShaderNodeTexImage'); t_.image = bpy.data.images.load(os.path.join(SRC, "kv_screen.png"))
b_ = MT['screen'].node_tree.nodes.get("Principled BSDF"); MT['screen'].node_tree.links.new(t_.outputs[0], b_.inputs['Emission Color']); MT['screen'].node_tree.links.new(t_.outputs[0], b_.inputs['Base Color'])
t2 = MT['plate'].node_tree.nodes.new('ShaderNodeTexImage'); t2.image = bpy.data.images.load(os.path.join(SRC, "t3_plate.png"))
b2 = MT['plate'].node_tree.nodes.get("Principled BSDF"); MT['plate'].node_tree.links.new(t2.outputs[0], b2.inputs['Base Color']); MT['plate'].node_tree.links.new(t2.outputs[0], b2.inputs['Emission Color'])
G = bpy.data.materials.new("Glass"); G.use_nodes = True; gb = G.node_tree.nodes.get("Principled BSDF")
gb.inputs['Base Color'].default_value = (.05, .035, .025, 1); gb.inputs['Roughness'].default_value = .0; gb.inputs['Transmission Weight'].default_value = .3
gb.inputs['Alpha'].default_value = .55; G.diffuse_color = (.03, .02, .015, .55); MT['glass'] = G

root = empty("Veh_kei")
# ------------------------------------------------------------------ cab (lofted, faceted)
CAB = [
 (0.36, [(0, .30), (.72, .30), (.745, .34), (.745, .96), (.735, 1.06), (.69, 1.86), (0, 1.875)]),
 (1.34, [(0, .30), (.72, .30), (.745, .34), (.745, .96), (.735, 1.06), (.69, 1.86), (0, 1.875)]),
 (1.40, [(0, .30), (.72, .30), (.745, .34), (.745, .96), (.735, 1.06), (.675, 1.80), (0, 1.82)]),
 (1.52, [(0, .30), (.715, .30), (.742, .34), (.742, .96), (.73, 1.06), (.655, 1.47), (0, 1.49)]),
 (1.62, [(0, .30), (.70, .30), (.735, .34), (.735, .96), (.72, 1.02), (.64, 1.035), (0, 1.04)]),
 (1.67, [(0, .32), (.68, .32), (.725, .36), (.725, .90), (.70, .975), (.60, .985), (0, .99)]),
 (1.73, [(0, .36), (.60, .36), (.67, .40), (.67, .80), (.63, .86), (.53, .87), (0, .875)]),
 (1.76, [(0, .40), (.50, .40), (.57, .43), (.57, .76), (.53, .80), (.46, .81), (0, .815)]),
]
bm = bmesh.new(); rows = [[bm.verts.new(P(x, u, z)) for (x, z) in pr] for (u, pr) in CAB]
for a, b in zip(rows, rows[1:]):
    for j in range(6): bm.faces.new((a[j], a[j + 1], b[j + 1], b[j]))
bm.faces.new(rows[0]); bm.faces.new(list(reversed(rows[-1]))); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
cab = obj("Cab", bm, [BODY, MT['under'], MT['vent']], root); mirror_x(cab); apply_all(cab)
bm = bmesh.new(); bm.from_mesh(cab.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(cab.data); bm.free()
# chassis under the bed, bed floor, walls, headboard, tailgate
chassis = prism_x("Chassis", [(.40, .28), (-1.62, .28), (-1.72, .36), (-1.72, .62), (.40, .62)], -.70, .70, BODY, root)
for o, cu in ((cab, WF), (chassis, WR)):
    for side in (1, -1):
        boolean(o, prism_x("_arch", circle(cu, WZ, .355, 18, math.pi / 18), .40 * side, 1.0 * side, MT['under']))
for side in (1, -1):
    boolean(chassis, prism_x("_vent", [(.32, .33), (-.08, .33), (-.08, .52), (.27, .52)], .64 * side, 1.0 * side, MT['vent']))
    boolean(cab, prism_x("_cvent", [(1.58, .40), (1.40, .40), (1.40, .55), (1.56, .55)], .70 * side, 1.0 * side, MT['vent']))
boolean(cab, prism_u("_grille", [(-.48, .44), (.48, .44), (.50, .54), (-.50, .54)], 1.70, 2.0, MT['vent']))
for o in (cab, chassis): finish(o, .012, 2, 28)
bed = []
bed.append(box("BedFloor", P(0, -.66, .635), (1.46, 2.12, .03), BODY, root, bev=.004))
for side in (1, -1):
    bed.append(finish(prism_x("BedWall", [(.34, .62), (-1.72, .62), (-1.72, 1.07), (.34, 1.07)], .69 * side, .745 * side, BODY, root), .01, 2))
bed.append(finish(prism_x("Tailgate", [(-1.68, .62), (-1.745, .62), (-1.745, 1.07), (-1.68, 1.07)], -.69, .69, BODY, root), .01, 2))
bed.append(finish(prism_x("Headboard", [(.36, .62), (.30, .62), (.30, 1.32), (.36, 1.32)], -.70, .70, BODYD, root), .008, 2))
# tower (rear-left of the cab) + roof module
tower = finish(prism_x("Tower", [(.46, .62), (.18, .62), (.18, 1.98), (.26, 2.06), (.46, 2.06)], -.745, -.40, BODY, root), .014, 2)
roofm = finish(prism_x("RoofModule", [(.42, 1.86), (1.36, 1.86), (1.42, 1.92), (1.36, 1.99), (.48, 1.99)], -.63, .63, BODYD, root), .01, 2)
body_objs = [cab, chassis, tower, roofm] + bed

# ------------------------------------------------------------------ glass, interior, details
def glass_quad(name, pts):
    return quad_uv(name, [P(*p) for p in pts], MT['glass'], root)
glass = [glass_quad("Windscreen", [(-.63, 1.635, 1.045), (.63, 1.635, 1.045), (.615, 1.395, 1.815), (-.615, 1.395, 1.815)])]
for side in (1, -1):
    xb, xt = .741 * side, .705 * side
    pts = [(xb, .50, 1.10), (xb, 1.36, 1.10), (xt, 1.17, 1.74), (xt, .50, 1.74)]
    glass.append(glass_quad("SideWin", pts if side < 0 else list(reversed(pts))))
det = []
det.append(quad_uv("WinScreen", [P(-.10, 1.617, 1.07), P(.56, 1.617, 1.07), P(.555, 1.545, 1.32), P(-.095, 1.545, 1.32)], MT['screen'], root))
for side in (1, -1):
    det.append(box("Mirror", P(.86 * side, 1.40, 1.42), (.07, .16, .26), MT['trim'], root, bev=.012))
    det.append(box("MirrorArm", P(.79 * side, 1.40, 1.32), (.10, .03, .03), MT['trim'], root, bev=0))
    det.append(strip("HeadLED", (.40 * side, 1.672, .965), (.66 * side, 1.672, .965), .03, MT['glow'], root))
    det.append(strip("SideLED", (.748 * side, 1.62, .46), (.748 * side, 1.52, .46), .02, MT['glow'], root))
    det.append(strip("BedLED", (.75 * side, -.12, .60), (.75 * side, -.40, .60), .018, MT['glow'], root))
    det.append(box("TailHousing", P(.56 * side, -1.735, .50), (.30, .05, .14), MT['trim'], root, bev=.01))
    det.append(strip("Tail", (.68 * side, -1.765, .52), (.44 * side, -1.765, .52), .05, MT['tail'], root))
    det.append(strip("TailAmber", (.68 * side, -1.765, .465), (.56 * side, -1.765, .465), .03, MT['glow'], root))
    det.append(strip("Rail", (.72 * side, .30, 1.10), (.72 * side, -1.72, 1.10), .03, MT['metal'], root, thick=.03))
    for k in range(4): det.append(box("Post", P(.72 * side, .2 - k * .62, 1.085), (.03, .03, .05), MT['metal'], root, bev=0))
    det.append(box("Step", P(.73 * side, .55, .36), (.06, .3, .03), MT['metal'], root, bev=0))
    det.append(box("Handle", P(.752 * side, .62, 1.02), (.02, .1, .025), MT['trim'], root, bev=0))
det.append(quad_uv("Plate", [P(.20, -1.738, .38), P(-.20, -1.738, .38), P(-.20, -1.738, .47), P(.20, -1.738, .47)], MT['plate'], root))
det.append(box("RearBumper", P(0, -1.70, .32), (1.44, .14, .08), MT['trim'], root, bev=.01))
det.append(strip("RoofLED", (-.45, 1.43, 1.935), (.45, 1.43, 1.935), .035, MT['glow'], root))
det.append(strip("LowLED", (-.25, 1.765, .47), (.25, 1.765, .47), .02, MT['glow'], root))
for k in range(4): det.append(box("RoofVent", P(-.15 + k * .1, .95, 1.995), (.05, .3, .01), MT['vent'], root, bev=0))
for k in range(3): det.append(box("TowerVent", P(-.749, .32, 1.55 + k * .06), (.01, .2, .025), MT['vent'], root, bev=0))
det.append(cyl_obj("Antenna", P(-.60, .32, 2.40), .006, .004, .66, MT['metal'], root, seg=8, bev=0))
for k in range(5): det.append(box("BedSlat", P(0, -.10 - k * .36, .652), (1.36, .05, .01), MT['metal'], root, bev=0))

# ------------------------------------------------------------------ wheel
wroot = empty("KeiWheel")
tp = [(.21, -.10), (.245, -.102), (.278, -.096), (.296, -.08), (.300, -.05), (.300, .05), (.296, .08), (.278, .096), (.245, .102), (.21, .10)]
for ob in (revolve("Tyre", tp, MT['tyre'], 48, wroot, 'X'), revolve("Disc", [(.0, .108), (.15, .105), (.205, .098), (.212, .085)], MT['disc'], 48, wroot, 'X'),
           revolve("Hub", [(.0, .114), (.04, .112), (.05, .106)], MT['metal'], 20, wroot, 'X'), revolve("WheelInner", [(.21, -.09), (.1, -.06), (.0, -.05)], MT['under'], 24, wroot, 'X')):
    ob.data.shade_smooth()
def place_wheels():
    for (cu, side) in ((WF, 1), (WF, -1), (WR, 1), (WR, -1)):
        for ch in wroot.children:
            d = ch.copy(); d.data = ch.data; link(d); d.parent = None
            d.matrix_world = Matrix.Translation(P(TRACK * side, cu, WZ)) @ (Matrix.Scale(-1, 4, (1, 0, 0)) if side < 0 else Matrix.Identity(4))

def export():
    w = Writer(); w.add_tree(root); w.add_tree(wroot)
    info = w.save(os.path.join(OUT, "kei3.nsm"), extra=dict(wheelbase=[WF, WR], track=TRACK, wheelR=WRAD, wheelZ=WZ))
    log("export", json.dumps(info))

log("built", len(sc.objects))
if STAGE == "bake":
    for o in body_objs:
        while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
        o.data.uv_layers.new(name="UVMap")
    chart_uvs(body_objs); bake_atlas(body_objs, [BODY, BODYD], "k3_body"); export()
cam, extra = studio_white(samples=128 if STAGE == "preview" else 96)
place_wheels()
for ch in wroot.children: ch.hide_render = True
V = [("front34", (0, .05, .92), 7.6, -58, 6, 42), ("rear34", (0, -.2, .92), 7.8, -130, 9, 42), ("side", (0, 0, .92), 8.6, -90, 2, 42), ("top34", (0, 0, .8), 8.4, -35, 30, 40)]
render_views("bake" if STAGE == "bake" else "prev", cam, V)
out(dict(stage=STAGE, t=round(time.time() - T0, 1)))
log("done")
