# TAXI3MARK1 — Night Shift HD: T-42 taxi rebuilt from the user's reference (white / gunmetal / yellow wedge racer).
# Proper asset pipeline: lofted faceted hull + boolean arches / scoops / vents, bevels + weighted normals,
# glass canopy with a real interior, rear fins + wing, roof sign, disc wheels with glowing rings.
# The livery is a procedural Cycles shader (yellow side panel, hood stripe, T-42, タクシー, panel lines, edge wear,
# grime) that the 'bake' stage bakes into a texture atlas (albedo / normal / rough / metal / AO).
# NS_STAGE = preview (build + studio renders) | bake (build + UV + bake + export NSM + renders of the baked result)
# Car coords: x = lateral, u = forward, z = up; P(x, u, z) -> Blender (x, -u, z). Ground at z = 0.
import bpy, bmesh, math, os, sys, time, json
from mathutils import Vector, Matrix
A = os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets")
exec(open(os.path.join(A, "nslib.py")).read())
exec(open(os.path.join(A, "nsm.py")).read())
STAGE = os.environ.get("NS_STAGE", "preview")
OUT = os.path.join(A, "taxi3"); SRC = os.path.join(OUT, "src"); REN = os.path.join(OUT, "renders"); BAKE = os.path.join(OUT, "bake")
for d in (OUT, REN, BAKE): os.makedirs(d, exist_ok=True)
T0 = time.time(); sc = reset(); MATS.clear()
def log(*a): print("T3", round(time.time() - T0, 1), *a, flush=True)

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

WHITE = (.52, .51, .48); GUN = (.034, .036, .04); DGREY = (.06, .063, .068); YEL = (.80, .38, .008)
VARIANT = os.environ.get("NS_VARIANT", "")
METAL = (.17, .165, .16)
if VARIANT: YEL = {"v1": (.0, .20, .26), "v2": (.46, .025, .02)}[VARIANT]

def livery_material(name, dark=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nb = NB(nt)
    for n in list(nt.nodes):
        if n.type != 'OUTPUT_MATERIAL': nt.nodes.remove(n)
    out = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]
    bsdf = nb.node('ShaderNodeBsdfPrincipled')
    tc = nb.node('ShaderNodeTexCoord'); geo = nb.node('ShaderNodeNewGeometry')
    so = nb.node('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Object'], so.inputs[0])
    sn = nb.node('ShaderNodeSeparateXYZ'); nt.links.new(geo.outputs['Normal'], sn.inputs[0])
    x, z = so.outputs[0], so.outputs[2]; u = nb.mul(so.outputs[1], -1.0); ax = nb.ab(x)
    nx, nz = sn.outputs[0], sn.outputs[2]
    side = nb.ss(.38, .55, nb.ab(nx)); top = nb.ss(.42, .6, nz); under = nb.ss(-.4, -.6, nz)
    # ---------------- paint zones
    yfront = nb.sub(.22, nb.mul(nb.sub(z, .34), .75)); yrear = nb.sub(-1.18, nb.mul(nb.sub(z, .34), .55))
    yel = nb.mul(nb.mul(side, nb.band(z, .40, .82)), nb.mul(nb.inv(nb.step(yfront, u)), nb.step(yrear, u)))
    dpan = nb.mul(nb.mul(side, nb.band(z, .48, .80)), nb.mul(nb.step(yfront, u), nb.inv(nb.step(1.16, u))))
    stripe = nb.mul(top, nb.mul(nb.inv(nb.step(.37, ax)), nb.clamp(nb.add(nb.step(.95, u), nb.inv(nb.step(-1.40, u))))))
    low = nb.clamp(nb.add(nb.inv(nb.step(.40, z)), under))
    col = WHITE
    col = nb.mixc(yel, col, YEL); col = nb.mixc(dpan, col, DGREY); col = nb.mixc(stripe, col, GUN); col = nb.mixc(low, col, GUN)
    if dark: col = GUN
    paintwhite = nb.inv(nb.clamp(nb.add(nb.add(yel, dpan), nb.add(stripe, low)))) if not dark else 0.0
    # ---------------- decals (side text reads left-to-right on both sides; hood number reads from the left)
    sgn = nb.step(0.0, x, .0005)
    def side_st(u0, w, z0, h):
        sl = nb.div(nb.sub(u, u0), w); sr = nb.div(nb.sub(u0 + w, u), w)
        return nb.add(sl, nb.mul(sgn, nb.sub(sr, sl))), nb.div(nb.sub(z, z0), h)
    if not dark:
        for (f, u0, w, z0, aspect, msk) in (("lv_taxi.png", -1.04, .98, .43, 700 / 2048, None),
                                            ("lv_t42.png", .34, .78, .565, 440 / 2048, None),
                                            ("lv_stencil.png", -2.02, .34, .60, .5, None),
                                            ("lv_stencil_w.png", .22, .30, .245, .5, None)):
            s_, t_ = side_st(u0, w, z0, w * aspect)
            c, a = nb.tex(os.path.join(SRC, f), s_, t_)
            col = nb.mixc(nb.mul(a, side), col, c)
        s_ = nb.div(nb.sub(u, 1.30), 1.05); t_ = nb.div(nb.sub(x, -.18), 1.05 * 560 / 1600)
        c, a = nb.tex(os.path.join(SRC, "lv_hood.png"), s_, t_); col = nb.mixc(nb.mul(a, top), col, c)
    # ---------------- panel seams (dark grooves + bump)
    g = 0.0
    seams_side = [nb.mul(nb.line(u, u0), nb.band(z, .25, .93)) for u0 in (2.06, 1.20, .30, -.98, -1.30, -2.30)]
    seams_side += [nb.mul(nb.line(z, .80), nb.band(u, -1.30, 1.18)), nb.line(z, .40), nb.mul(nb.line(z, .62), nb.band(u, -2.7, -1.32))]
    seams_top = [nb.mul(nb.line(ax, .37), nb.clamp(nb.add(nb.step(.95, u), nb.inv(nb.step(-1.4, u))))), nb.line(u, 1.05), nb.line(u, 2.28),
                 nb.mul(nb.line(ax, .70), nb.step(1.0, u)), nb.line(u, -1.85)]
    for sm in seams_side: g = nb.add(g, nb.mul(sm, side))
    for sm in seams_top: g = nb.add(g, nb.mul(sm, top))
    g = nb.clamp(g)
    col = nb.mulc(col, nb.sub(1.0, nb.mul(g, .72)))
    # ---------------- wear: chipped edges, scratches, specks, cavity dirt, streaks
    bev = nb.node('ShaderNodeBevel', samples=16); bev.inputs['Radius'].default_value = .03
    dot = nb.node('ShaderNodeVectorMath', operation='DOT_PRODUCT'); nt.links.new(bev.outputs[0], dot.inputs[0]); nt.links.new(geo.outputs['Normal'], dot.inputs[1])
    edge = nb.ss(.03, .16, nb.inv(dot.outputs['Value']))
    n1 = nb.noise(tc.outputs['Object'], 9.0, 12, .7)
    chips = nb.ss(.69, .72, nb.add(n1, nb.mul(edge, .42)))
    mp = nb.node('ShaderNodeMapping'); nt.links.new(tc.outputs['Object'], mp.inputs[0]); mp.inputs['Scale'].default_value = (1.0, 1.0, .12)
    streak = nb.mul(nb.ss(.55, .8, nb.noise(mp.outputs[0], 14.0, 3, .5)), nb.mul(side, nb.inv(nb.step(.95, z, .3))))
    specks = nb.ss(.70, .73, nb.noise(tc.outputs['Object'], 260.0, 2, .5))
    vor = nb.node('ShaderNodeTexVoronoi', feature='DISTANCE_TO_EDGE'); vor.inputs['Scale'].default_value = 7.0
    mp2 = nb.node('ShaderNodeMapping'); nt.links.new(tc.outputs['Object'], mp2.inputs[0]); mp2.inputs['Scale'].default_value = (1, 4.0, 1)
    nt.links.new(mp2.outputs[0], vor.inputs['Vector'])
    scr = nb.mul(nb.inv(nb.ss(.0, .01, vor.outputs['Distance'])), nb.ss(.58, .64, nb.noise(tc.outputs['Object'], 3.0, 2, .5)))
    ao = nb.node('ShaderNodeAmbientOcclusion', samples=32, only_local=True); ao.inputs['Distance'].default_value = .3
    dirt = nb.inv(ao.outputs['AO'])
    col = nb.mulc(col, nb.sub(1.0, nb.mul(dirt, .55)))
    col = nb.mixc(nb.mul(streak, .35), col, (.16, .15, .13))
    col = nb.mixc(nb.mul(scr, .45), col, (.30, .29, .27))
    col = nb.mixc(nb.mul(specks, nb.mul(paintwhite, .8) if not dark else .3), col, (.10, .095, .09))
    col = nb.mixc(chips, col, METAL)
    rough = nb.add(nb.add(.44 if not dark else .58, nb.mul(dirt, .25)), nb.add(nb.mul(g, .2), nb.mul(streak, .15)))
    rough = nb.add(nb.mul(rough, nb.inv(chips)), nb.mul(chips, .32))
    metal = nb.mul(chips, .85)
    # ---------------- normal: rounded bevels + seam grooves
    bev2 = nb.node('ShaderNodeBevel', samples=16); bev2.inputs['Radius'].default_value = .012
    bump = nb.node('ShaderNodeBump'); bump.inputs['Strength'].default_value = .7; bump.inputs['Distance'].default_value = .004
    nb.put(nb.add(nb.mul(g, -1.0), nb.mul(chips, -.25)), bump.inputs['Height']); nt.links.new(bev2.outputs[0], bump.inputs['Normal'])
    nt.links.new(col, bsdf.inputs['Base Color']); nb.put(rough, bsdf.inputs['Roughness']); nb.put(metal, bsdf.inputs['Metallic'])
    nt.links.new(bump.outputs[0], bsdf.inputs['Normal'])
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    m["livery"] = 1
    m["_rough"] = rough.node.name; m["_metal"] = metal.node.name
    return m

BODY = livery_material("T3_Body"); BODYD = livery_material("T3_BodyDark", dark=True)
def M_(n, c, metal=0, rough=.6, e=None, es=0, alpha=1): return mat(n, c, metal, rough, emit=e, estr=es, alpha=alpha)
MT = dict(
    under=M_("Under", (.018, .018, .02), .1, .75), vent=M_("Vent", (.012, .012, .013), .6, .5), trim=M_("TrimBlack", (.02, .02, .022), .2, .45),
    metal=M_("Metal", (.25, .25, .26), .9, .32), glow=M_("StripOrange", (1, .5, .1), 0, .3, e=(1, .42, .06), es=14),
    tail=M_("TailLight", (1, .08, .03), 0, .3, e=(1, .07, .02), es=10), sign=M_("SignFace", (1, .6, .1), 0, .4, e=(1, .62, .18), es=5),
    screen=M_("Screen", (1, .55, .12), 0, .25, e=(1, .55, .12), es=3), seat=M_("Seat", (.055, .03, .016), 0, .5),
    seat2=M_("SeatDark", (.035, .03, .028), 0, .6), tyre=M_("Rubber", (.016, .016, .018), 0, .8), disc=M_("WheelDisc", (.28, .275, .26), .55, .45),
    ring=M_("RingGlow", (1, .5, .1), 0, .3, e=(1, .42, .06), es=16), warm=M_("CabinGlow", (1, .55, .2), 0, .4, e=(1, .5, .16), es=4),
    lens=M_("LensDark", (.01, .01, .012), 0, .1), plate=M_("Plate", (.8, .8, .75), 0, .4, e=(1, 1, .95), es=.6))
# sign + screen images
def img_mat(name, f, strength, base):
    m = MT[base]; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(SRC, f))
    b = m.node_tree.nodes.get("Principled BSDF"); m.node_tree.links.new(t.outputs[0], b.inputs['Emission Color']); m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    b.inputs['Emission Strength'].default_value = strength
img_mat("SignFace", "t3_sign.png", 5, 'sign'); img_mat("Screen", "t3_screen.png", 3, 'screen'); img_mat("Plate", "t3_plate.png", .6, 'plate')
# glass: amber-tinted, transmissive in Cycles; the game reads alpha
G = bpy.data.materials.new("Glass"); G.use_nodes = True; gb = G.node_tree.nodes.get("Principled BSDF")
gb.inputs['Base Color'].default_value = (.07, .045, .03, 1); gb.inputs['Roughness'].default_value = .0; gb.inputs['Transmission Weight'].default_value = .45
gb.inputs['Alpha'].default_value = .62; G.diffuse_color = (.04, .03, .02, .62); MT['glass'] = G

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

# ------------------------------------------------------------------ hull
root = empty("Cab")
# u,   zb,  xs,  xl,  zl,   xw,  zw,   xsh, zsh,  xt,  zt,   zc
S = [
 (2.84, .395, .03, .07, .40, .09, .415, .07, .425, .035, .43, .43),
 (2.66, .335, .22, .40, .35, .48, .42, .44, .465, .20, .495, .495),
 (2.34, .275, .44, .70, .29, .80, .43, .76, .62, .38, .63, .62),
 (2.04, .245, .55, .85, .26, .955, .46, .915, .78, .47, .745, .72),
 (1.70, .232, .60, .905, .25, 1.015, .50, .98, .93, .52, .885, .80),
 (1.36, .222, .62, .918, .24, 1.02, .52, .972, .935, .54, .90, .86),
 (1.02, .212, .63, .91, .23, 1.0, .52, .95, .928, .64, .926, .90),
 (0.93, .21, .63, .91, .23, .995, .52, .945, .925, .86, .934, .56),
 (0.40, .202, .64, .89, .22, .975, .49, .925, .925, .86, .945, .52),
 (-0.30, .20, .64, .882, .22, .965, .49, .916, .93, .86, .958, .52),
 (-0.95, .202, .64, .90, .22, .99, .50, .94, .94, .86, .972, .52),
 (-1.32, .21, .62, .918, .24, 1.03, .52, .985, .948, .84, .982, .60),
 (-1.42, .212, .62, .92, .24, 1.035, .52, .99, .953, .55, .99, .99),
 (-1.65, .222, .60, .925, .26, 1.04, .53, .995, .958, .52, 1.0, 1.0),
 (-2.10, .25, .58, .91, .30, 1.01, .55, .975, .957, .50, .995, .995),
 (-2.55, .32, .54, .86, .37, .95, .57, .92, .94, .48, .962, .962),
 (-2.80, .38, .50, .80, .41, .88, .58, .85, .90, .45, .92, .92),
]
bm = bmesh.new(); rows = []
for r in S:
    u, zb, xs, xl, zl, xw, zw, xsh, zsh, xt, zt, zc = r
    rows.append([bm.verts.new(P(x, u, z)) for (x, z) in ((0, zb), (xs, zb), (xl, zl), (xw, zw), (xsh, zsh), (xt, zt), (0, zc))])
for a, b in zip(rows, rows[1:]):
    for j in range(6): bm.faces.new((a[j], a[j + 1], b[j + 1], b[j]))
bm.faces.new(rows[0]); bm.faces.new(list(reversed(rows[-1])))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
hull = obj("Body", bm, [BODY, MT['under'], MT['vent']], root); mirror_x(hull); apply_all(hull)
bm = bmesh.new(); bm.from_mesh(hull.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(hull.data); bm.free()
WF, WR, WZ, WRAD, ARCH = 1.70, -1.65, .40, .40, .475
hull0 = hull.copy(); hull0.data = hull.data.copy(); link(hull0, root); hull0.name = "_hull0"

cutters = []
for side in (1, -1):
    for (cu, nm) in ((WF, "F"), (WR, "R")):
        c = prism_x("_arch%s%d" % (nm, side), circle(cu, WZ, ARCH, 20, math.pi / 20), .62 * side, 1.35 * side, MT['under']); cutters.append((c, nm, side))
for c, nm, side in cutters:
    boolean(hull, c, delete=False)
# arch covers for flight mode = the cut-away part of the original hull
covers = []
for c, nm, side in cutters:
    cv_ = hull0.copy(); cv_.data = hull0.data.copy(); link(cv_, root)
    cv_.name = "ArchCover_%s%s" % (nm, "L" if side > 0 else "R")
    boolean(cv_, c, op='INTERSECT', delete=True)
    # keep only the outer skin of the cover (drop faces from the cutter interior)
    bm = bmesh.new(); bm.from_mesh(cv_.data)
    dead = [f for f in bm.faces if f.material_index != 0]
    bmesh.ops.delete(bm, geom=dead, context='FACES'); bm.to_mesh(cv_.data); bm.free()
    cv_.data.materials.clear(); cv_.data.materials.append(BODY); covers.append(cv_)
bpy.data.objects.remove(hull0, do_unlink=True)
log("arches", len(hull.data.polygons))
# side scoops behind the front wheel, rear intakes ahead of the rear wheel, hood vents
for side in (1, -1):
    boolean(hull, prism_x("_scoop", [(1.15, .265), (0.44, .265), (0.37, .475), (1.08, .495)], .80 * side, 1.35 * side, MT['vent']))
    boolean(hull, prism_x("_intake", [(-0.66, .285), (-1.10, .285), (-1.10, .63), (-0.80, .63)], .83 * side, 1.35 * side, MT['vent']))
    boolean(hull, prism_z("_hvent", [(.50 * side, 2.26), (.76 * side, 2.15), (.76 * side, 1.98), (.50 * side, 2.05)], .672, 1.2, MT['vent']))
    boolean(hull, prism_u("_lip", [(.10 * side, .27), (.62 * side, .29), (.66 * side, .36), (.12 * side, .36)], 2.40, 3.2, MT['vent']))
# rear: recessed tail panel + engine-cover louvres on the deck
# rear: recessed engine deck inside the wing hoop
boolean(hull, prism_z("_deck", [(-.62, -1.95), (.62, -1.95), (.62, -2.86), (-.62, -2.86)], .935, 1.3, MT['under']))
log("cuts", len(hull.data.polygons))
for ob in [hull] + covers: finish(ob, .009, 2, 28)

# rear fins + wing (dark livery)
fins = []
for side in (1, -1):
    f = prism_x("Fin%s" % ("L" if side > 0 else "R"), [(-1.36, .90), (-2.84, .88), (-2.95, 1.47), (-2.40, 1.49), (-1.92, 1.21)], .80 * side, .93 * side, BODYD, root)
    fins.append(finish(f, .006, 2, 30))
wing = prism_x("Wing", [(-1.90, 1.43), (-2.02, 1.468), (-2.97, 1.49), (-2.97, 1.40), (-2.02, 1.40)], -.93, .93, BODYD, root)
fins.append(finish(wing, .006, 2, 30))
body_objs = [hull] + covers + fins

# ------------------------------------------------------------------ canopy, frames
C = [
 (0.975, [(.86, .934), (.76, .938), (.45, .944), (0, .948)]),
 (0.72, [(.86, .944), (.80, 1.04), (.50, 1.095), (0, 1.115)]),
 (0.30, [(.86, .950), (.825, 1.135), (.53, 1.255), (0, 1.30)]),
 (-0.20, [(.86, .957), (.83, 1.16), (.54, 1.305), (0, 1.345)]),
 (-0.70, [(.86, .966), (.82, 1.14), (.53, 1.265), (0, 1.30)]),
 (-1.10, [(.85, .975), (.79, 1.075), (.50, 1.145), (0, 1.17)]),
 (-1.36, [(.835, .984), (.75, 1.0), (.45, 1.012), (0, 1.018)]),
]
bm = bmesh.new(); rows = [[bm.verts.new(P(x, u, z)) for (x, z) in pr] for (u, pr) in C]
for a, b in zip(rows, rows[1:]):
    for j in range(3): bm.faces.new((a[j], a[j + 1], b[j + 1], b[j]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
can = obj("Canopy", bm, [MT['glass']], root); mirror_x(can)
md = can.modifiers.new("Sub", 'SUBSURF'); md.levels = 2; md.render_levels = 2
apply_all(can)
bm = bmesh.new(); bm.from_mesh(can.data)
for f in bm.faces: f.smooth = True
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
if sum(f.normal.z for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
bm.to_mesh(can.data); bm.free()
def band_from_canopy(name, cut):
    """frame strip = canopy faces inside a band (bisected), solidified outward"""
    bm = bmesh.new(); bm.from_mesh(can.data)
    for (co, no, keep_pos) in cut:
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=co, plane_no=no, clear_outer=keep_pos is False, clear_inner=keep_pos is True)
    ob = obj(name, bm, [MT['trim']], root)
    s_ = ob.modifiers.new("Sol", 'SOLIDIFY'); s_.thickness = .02; s_.offset = 1.0
    apply_all(ob); ob.data.shade_smooth(); return ob
frames = []
for (u0, w) in ((0.70, .07), (-0.48, .085), (-1.30, .09)):
    frames.append(band_from_canopy("Frame_u%d" % int(u0 * 100), [(P(0, u0 - w / 2, 0), Vector((0, -1, 0)), True), (P(0, u0 + w / 2, 0), Vector((0, -1, 0)), False)]))
frames.append(band_from_canopy("Frame_spine", [(Vector((-.075, 0, 0)), Vector((1, 0, 0)), True), (Vector((.075, 0, 0)), Vector((1, 0, 0)), False),
                                                (P(0, .70, 0), Vector((0, -1, 0)), False), (P(0, -1.30, 0), Vector((0, -1, 0)), True)]))
for side in (1, -1):   # canopy sill rails
    frames.append(finish(prism_x("Rail", [(.98, .918), (-1.38, .968), (-1.38, .995), (.98, .945)], .835 * side, .885 * side, MT['trim'], root), .004))

# ------------------------------------------------------------------ interior
inter = []
inter.append(box("Floor", P(0, -.18, .455), (1.50, 2.3, .03), MT['seat2'], root, bev=0))
inter.append(finish(prism_x("Dash", [(1.0, .70), (.70, .70), (.66, .84), (.80, .905), (.99, .925)], -.84, .84, MT['trim'], root), .01))
inter.append(quad_uv("DashScreen", [P(-.36, .70, .898), P(.36, .70, .898), P(.36, .93, .923), P(-.36, .93, .923)], MT['screen'], root))
inter[-1].location.z += .006
def seat(name, x, u, wide=.50):
    parts = [box(name + "_base", P(x, u, .555), (wide, .52, .13), MT['seat'], root, bev=.03),
             box(name + "_back", P(x, u - .30, .86), (wide, .14, .62), MT['seat'], root, rot=(math.radians(-14), 0, 0), bev=.035),
             box(name + "_head", P(x, u - .40, 1.20), (wide * .55, .12, .15), MT['seat'], root, rot=(math.radians(-14), 0, 0), bev=.03)]
    for sx in (1, -1):
        parts.append(box(name + "_bol", P(x + sx * wide * .47, u - .27, .84), (.07, .2, .5), MT['seat2'], root, rot=(math.radians(-14), 0, 0), bev=.025))
    return parts
for sx in (1, -1): inter += seat("SeatF%d" % sx, .33 * sx, .02)
inter += [box("SeatR_base", P(0, -.72, .55), (1.25, .45, .12), MT['seat'], root, bev=.03), box("SeatR_back", P(0, -.98, .76), (1.25, .13, .40), MT['seat'], root, rot=(math.radians(-18), 0, 0), bev=.035)]
bpy.ops.mesh.primitive_torus_add(major_radius=.17, minor_radius=.018, major_segments=40, minor_segments=10, location=P(-.33, .56, .86), rotation=(math.radians(62), 0, 0))
sw = bpy.context.active_object; sw.name = "Steer"; sw.data.materials.append(MT['trim']); sw.parent = root; sw.data.shade_smooth(); inter.append(sw)
inter.append(box("Console", P(0, .25, .60), (.22, .9, .22), MT['trim'], root, bev=.02))
for sx in (1, -1): inter.append(strip("CabinStrip", (.82 * sx, .85, .905), (.82 * sx, -1.25, .95), .012, MT['warm'], root))

# ------------------------------------------------------------------ lights, sign, details
glows = []
for sx in (1, -1):
    glows.append(strip("NoseLED", (.16 * sx, 2.705, .418), (.74 * sx, 2.39, .432), .022, MT['glow'], root))
    glows.append(strip("NoseLED2", (.80 * sx, 2.33, .438), (.93 * sx, 2.10, .46), .02, MT['glow'], root))
    glows.append(strip("SillLED", (.905 * sx, .30, .232), (.905 * sx, -.62, .232), .02, MT['glow'], root))
    glows.append(strip("WingLED", (.84 * sx, -1.905, 1.432), (.12 * sx, -1.905, 1.432), .018, MT['glow'], root))
    for k in range(3): glows.append(strip("IntakeGlow", (.86 * sx, -.86 - k * .08, .33), (.86 * sx, -.80 - k * .08, .60), .02, MT['glow'], root))
    glows.append(strip("ScoopMark", (.99 * sx, 1.10, .50), (.99 * sx, 1.02, .56), .015, MT['glow'], root))
    for k in range(6):   # vertical slats in the front scoop
        inter.append(box("ScoopFin", P(.86 * sx, 1.04 - k * .11, .37), (.05, .018, .2), MT['metal'], root, bev=.003))
    for k in range(5):   # hood vent slats
        inter.append(box("HVentFin", P(.63 * sx, 2.18 - k * .04, .684), (.22, .01, .02), MT['metal'], root, bev=0))
# tail (matched to the reference): a gunmetal fascia with four louvred grille blocks, a centre plate panel,
# amber corner markers and a slim red lamp strip under the wing; ribs inside the wing hoop; spine on the deck
TU = -2.806
inter.append(box("Fascia", P(0, TU - .012, .645), (1.62, .03, .50), MT['trim'], root, bev=.02))
for gx in (-.62, -.33, .33, .62):
    inter.append(box("Grille", P(gx, TU - .03, .60), (.25, .02, .30), MT['vent'], root, bev=.006))
    for k in range(6): inter.append(box("GrilleSlat", P(gx - .1 + k * .04, TU - .045, .60), (.014, .03, .28), MT['metal'], root, bev=0))
inter.append(box("PlatePanel", P(0, TU - .035, .62), (.30, .025, .36), MT['trim'], root, bev=.008))
glows.append(quad_uv("Plate", [P(.12, TU - .049, .50), P(-.12, TU - .049, .50), P(-.12, TU - .049, .58), P(.12, TU - .049, .58)], MT['plate'], root))
glows.append(box("TailStrip", P(0, TU - .03, .865), (1.5, .012, .022), MT['tail'], root, bev=0))
for sx in (1, -1):
    glows.append(box("TailMarker", P(sx * .74, TU - .032, .80), (.08, .012, .03), MT['glow'], root, bev=0))
    glows.append(box("TailLamp", P(sx * .47, TU - .032, .80), (.22, .012, .03), MT['tail'], root, bev=0))
    glows.append(strip("WingTail", (.84 * sx, -2.975, 1.445), (.10 * sx, -2.975, 1.445), .018, MT['tail'], root))
    for k in range(5): inter.append(box("HoopRib", P(.79 * sx, -2.62, 1.0 + k * .085), (.03, .26, .022), MT['metal'], root, bev=0))
inter.append(box("DeckSpine", P(0, -2.38, .96), (.16, .85, .07), MT['trim'], root, bev=.012))
for k in range(4): inter.append(box("DeckVent", P(0, -2.05 - k * .2, .997), (.10, .06, .012), MT['vent'], root, bev=0))
inter.append(box("Diffuser", P(0, -2.70, .30), (1.3, .25, .06), MT['vent'], root, bev=.004))
for k in range(5): inter.append(box("DiffFin", P(-.5 + k * .25, -2.74, .27), (.02, .3, .1), MT['vent'], root, bev=0))
# roof sign
SU, SZ = .02, 1.30
inter.append(box("SignBox", P(0, SU, SZ + .095), (.86, .30, .17), MT['trim'], root, bev=.012))
inter.append(box("SignLeg", P(0, SU, SZ + .005), (.5, .2, .04), MT['trim'], root, bev=.005))
glows.append(quad_uv("SignFront", [P(-.36, SU + .152, SZ + .035), P(.36, SU + .152, SZ + .035), P(.36, SU + .152, SZ + .155), P(-.36, SU + .152, SZ + .155)], MT['sign'], root))
glows.append(quad_uv("SignBack", [P(.36, SU - .152, SZ + .035), P(-.36, SU - .152, SZ + .035), P(-.36, SU - .152, SZ + .155), P(.36, SU - .152, SZ + .155)], MT['sign'], root))
inter.append(cyl_obj("Antenna", P(.30, -1.12, 1.45), .006, .004, .62, MT['metal'], root, seg=8, bev=0))
inter.append(box("AntBase", P(.30, -1.12, 1.15), (.05, .07, .03), MT['trim'], root, bev=.006))
glows.append(box("Beacon", P(0, .55, 1.12), (.12, .06, .035), MT['glow'], root, bev=.004))
inter.append(box("Diffuser", P(0, -2.70, .30), (1.3, .25, .06), MT['vent'], root, bev=.004))
for k in range(5): inter.append(box("DiffFin", P(-.5 + k * .25, -2.72, .26), (.02, .3, .1), MT['vent'], root, bev=0))

# ------------------------------------------------------------------ wheel (left side: outer face toward +x), at the origin
wroot = empty("Wheel")
R, W = WRAD, .30
tyre_prof = [(.300, -.150), (.335, -.152), (.372, -.146), (.392, -.128), (.400, -.10), (.400, -.075), (.393, -.07), (.393, -.055), (.400, -.05),
             (.400, -.012), (.393, -.008), (.393, .008), (.400, .012), (.400, .05), (.393, .055), (.393, .07), (.400, .075), (.400, .10),
             (.392, .128), (.372, .146), (.335, .152), (.300, .150)]
ty = revolve("Tyre", tyre_prof, MT['tyre'], 56, wroot, 'X')
disc = revolve("Disc", [(.0, .162), (.18, .158), (.29, .150), (.300, .140), (.300, .10)], MT['disc'], 56, wroot, 'X')
ring = revolve("Ring", [(.296, .156), (.316, .156), (.316, .146), (.296, .146)], MT['ring'], 56, wroot, 'X')
hub = revolve("Hub", [(.0, .170), (.05, .168), (.06, .160)], MT['metal'], 24, wroot, 'X')
inner = revolve("WheelInner", [(.30, -.14), (.20, -.10), (.0, -.09)], MT['under'], 32, wroot, 'X')
for ob in (ty, disc, ring, hub, inner): ob.data.shade_smooth()

def place_wheels(on):
    """preview-only copies at the four corners"""
    out = []
    for (cu, side) in ((WF, 1), (WF, -1), (WR, 1), (WR, -1)):
        for ch in wroot.children:
            d = ch.copy(); d.data = ch.data; link(d)
            M = Matrix.Translation(P(.88 * side, cu, WZ)) @ (Matrix.Scale(-1, 4, (1, 0, 0)) if side < 0 else Matrix.Identity(4))
            d.parent = None; d.matrix_world = M @ ch.matrix_basis; out.append(d)
    return out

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
def render_views(tag, cam):
    views = [("front34", (0, -.15, .62), 7.6, -60, 5, 42), ("rear34", (0, .2, .7), 7.8, -128, 9, 42), ("side", (0, 0, .62), 9.5, -90, 2, 42), ("top34", (0, 0, .5), 8.5, -35, 32, 40)]
    for (nm, tgt, dist, yaw, pitch, lens) in views:
        shot(sc, cam, os.path.join(REN, "%s_%s.png" % (tag, nm)), tgt, dist, yaw, pitch, lens)
    log("rendered", tag)

# ------------------------------------------------------------------ stage: bake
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

def uv_and_bake():
    for o in bpy.context.scene.objects: o.select_set(False)
    for o in body_objs: o.select_set(True)
    bpy.context.view_layer.objects.active = hull
    for o in body_objs:
        while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
        o.data.uv_layers.new(name="UVMap")
    chart_uvs(body_objs)
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; gpu()
    sc.render.bake.margin = 10; sc.render.bake.use_selected_to_active = False
    imgs = {}
    def target(name, size, non_color):
        im = bpy.data.images.new(name, size, size, alpha=False, float_buffer=non_color and name.endswith("_n"))
        if non_color: im.colorspace_settings.name = 'Non-Color'
        imgs[name] = im
        for m in {s_.material for o in body_objs for s_ in o.material_slots if s_.material}:
            nt = m.node_tree; t = nt.nodes.get("_bake") or nt.nodes.new('ShaderNodeTexImage'); t.name = "_bake"; t.image = im
            nt.nodes.active = t
        return im
    def save(im, path):
        im.filepath_raw = path; im.file_format = 'PNG'; im.save()
    # albedo
    target("t3_body_a", 4096, False); sc.cycles.samples = 64
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}); save(imgs["t3_body_a"], os.path.join(BAKE, "t3_body_a%s.png" % ("_" + VARIANT if VARIANT else ""))); log("bake albedo")
    if VARIANT: return None
    target("t3_body_n", 4096, True); sc.cycles.samples = 64
    bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT'); save(imgs["t3_body_n"], os.path.join(BAKE, "t3_body_n.png")); log("bake normal")
    target("t3_body_r", 2048, True); bpy.ops.object.bake(type='ROUGHNESS'); save(imgs["t3_body_r"], os.path.join(BAKE, "t3_body_r.png")); log("bake rough")
    target("t3_body_ao", 2048, True); sc.cycles.samples = 64
    bpy.ops.object.bake(type='AO'); save(imgs["t3_body_ao"], os.path.join(BAKE, "t3_body_ao.png")); log("bake ao")
    # metallic via emission
    for m in (BODY, BODYD):
        nt = m.node_tree; b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]; out = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]
        em = nt.nodes.new('ShaderNodeEmission'); src = b.inputs['Metallic'].links[0].from_socket if b.inputs['Metallic'].is_linked else None
        if src: nt.links.new(src, em.inputs['Color'])
        else: em.inputs['Color'].default_value = (0, 0, 0, 1)
        m["_em"] = em.name; nt.links.new(em.outputs[0], out.inputs[0])
    target("t3_body_metal", 2048, True); sc.cycles.samples = 4
    bpy.ops.object.bake(type='EMIT'); save(imgs["t3_body_metal"], os.path.join(BAKE, "t3_body_metal.png")); log("bake metal")
    # swap to the baked material for the check render + export
    BK = bpy.data.materials.new("T3_Body"); BK.use_nodes = True; nt = BK.node_tree; b = nt.nodes.get("Principled BSDF")
    ta = nt.nodes.new('ShaderNodeTexImage'); ta.image = imgs["t3_body_a"]; nt.links.new(ta.outputs[0], b.inputs['Base Color'])
    tr = nt.nodes.new('ShaderNodeTexImage'); tr.image = imgs["t3_body_r"]; nt.links.new(tr.outputs[0], b.inputs['Roughness'])
    tm = nt.nodes.new('ShaderNodeTexImage'); tm.image = imgs["t3_body_metal"]; nt.links.new(tm.outputs[0], b.inputs['Metallic'])
    tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = imgs["t3_body_n"]; nmap = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tn.outputs[0], nmap.inputs['Color'])
    nt.links.new(nmap.outputs[0], b.inputs['Normal'])
    BODY.name = "_T3_Body_proc"; BK.name = "T3_Body"
    for o in body_objs:
        for i, s_ in enumerate(o.material_slots):
            if s_.material in (BODY, BODYD): o.material_slots[i].material = BK
    return BK

def export():
    wobs = list(wroot.children)
    w = Writer(); w.add_tree(root); w.add_tree(wroot)
    info = w.save(os.path.join(OUT, "cab3.nsm"), extra=dict(wheelbase=[WF, WR], track=.88, wheelR=WRAD, wheelZ=WZ))
    tris = sum(len(o.data.polygons) for o in bpy.context.scene.objects if o.type == 'MESH')
    log("export", json.dumps(info), "faces", tris)

# ------------------------------------------------------------------ run
log("built", len(bpy.context.scene.objects), "objects")
if STAGE == "bake":
    uv_and_bake()
    if VARIANT:
        out(dict(stage="variant", v=VARIANT)); raise SystemExit(0)
    export()
cam, extra = studio_white(samples=128 if STAGE == "preview" else 96)
wh = place_wheels(True)
for ch in wroot.children: ch.hide_render = True
render_views("bake" if STAGE == "bake" else "prev", cam)
# night look-dev shot (wet floor, neon rims)
for o in extra: bpy.data.objects.remove(o, do_unlink=True)
for o in [o for o in sc.objects if o.type == 'LIGHT']: bpy.data.objects.remove(o, do_unlink=True)
cam2 = studio(sc, target=(0, .1, .6), dist=7.4, yaw=-62, pitch=6, lens=42, res=(1920, 819), samples=128)
sc.render.filepath = os.path.join(REN, "%s_night.png" % ("bake" if STAGE == "bake" else "prev")); bpy.ops.render.render(write_still=True)
out(dict(stage=STAGE, t=round(time.time() - T0, 1)))
log("done")
