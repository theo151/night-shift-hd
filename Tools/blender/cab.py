import bpy, bmesh, math, os, sys, time
exec(open(os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets", "nslib.py")).read())
T0 = time.time()
sc = reset()

# ------------------------------------------------------------------ materials (names are the contract with the game)
M = {
  'paint':  mat("Paint", (0.012, 0.012, 0.016), 0.08, 0.2, coat=1.0, coat_rough=0.02),
  'stripe': mat("Stripe", (1.0, 0.52, 0.0), 0.2, 0.3, coat=1.0, coat_rough=0.02),
  'glass':  mat("Glass", (0.01, 0.012, 0.016), 0.0, 0.02, alpha=0.55, spec=0.9),
  'trim':   mat("Trim", (0.008, 0.008, 0.009), 0.0, 0.18),
  'under':  mat("Under", (0.02, 0.02, 0.022), 0.2, 0.75),
  'gap':    mat("Gap", (0.0, 0.0, 0.0), 0.0, 0.9),
  'chrome': mat("Chrome", (0.9, 0.9, 0.92), 1.0, 0.07),
  'liner':  mat("Liner", (0.015, 0.015, 0.017), 0.0, 0.85),
  'head':   mat("HeadLight", (1, 0.96, 0.9), 0.0, 0.1, emit=(1.0, 0.95, 0.85), estr=12),
  'drl':    mat("DRL", (1, 0.97, 0.92), 0.0, 0.1, emit=(1.0, 0.97, 0.9), estr=8),
  'lens':   mat("Lens", (0.9, 0.92, 0.95), 0.0, 0.0, alpha=0.25, spec=1.0),
  'refl':   mat("Reflector", (0.85, 0.85, 0.88), 1.0, 0.12),
  'tail':   mat("TailLight", (0.6, 0.0, 0.02), 0.0, 0.2, emit=(1.0, 0.02, 0.04), estr=9),
  'tailoff':mat("TailLens", (0.25, 0.0, 0.01), 0.0, 0.05, alpha=0.8, spec=1.0),
  'amberL': mat("Indicator", (1, 0.45, 0), 0.0, 0.15, emit=(1.0, 0.42, 0.0), estr=3),
  'rubber': mat("Rubber", (0.018, 0.018, 0.02), 0.0, 0.8),
  'tread':  mat("Tread", (0.012, 0.012, 0.013), 0.0, 0.92),
  'rim':    mat("Rim", (0.55, 0.55, 0.58), 1.0, 0.22),
  'rimdark':mat("RimDark", (0.05, 0.05, 0.055), 0.9, 0.35),
  'brake':  mat("Brake", (0.3, 0.3, 0.32), 1.0, 0.45),
  'caliper':mat("Caliper", (1.0, 0.5, 0.0), 0.1, 0.35, coat=0.6),
  'glow':   mat("Glow", (0.1, 0.9, 1.0), 0.0, 0.3, emit=(0.12, 0.9, 1.0), estr=6),
  'thrust': mat("Thrust", (0.2, 0.9, 1.0), 0.0, 0.2, emit=(0.3, 0.9, 1.0), estr=14),
  'metal':  mat("Metal", (0.35, 0.35, 0.37), 1.0, 0.35),
  'plate':  mat("Plate", (0.85, 0.8, 0.55), 0.0, 0.4),
  'sign':   mat("SignFace", (1, 1, 1), 0.0, 0.3, emit=(1, 1, 1), estr=2),
  'seat':   mat("Seat", (0.05, 0.04, 0.035), 0.0, 0.6),
  'seatcov':mat("SeatCover", (0.85, 0.83, 0.78), 0.0, 0.85),
  'dash':   mat("Dash", (0.03, 0.03, 0.032), 0.0, 0.55),
  'screen': mat("Screen", (0.05, 0.2, 0.25), 0.0, 0.2, emit=(0.3, 0.9, 1.0), estr=1.5),
}
ROOT = empty("Cab")

# ------------------------------------------------------------------ body loft
# half profile points: 0 under-centre, 1 under-edge, 2 sill, 3 lower side, 4 stripe lo, 5 stripe hi, 6 shoulder,
# 7 window base, 8 roof edge / glass corner, 9 roof centre
PI, ST, GL, TR, UN = 0, 1, 2, 3, 4
WHEEL_U = (1.42, -1.36)
def flare(u):  # fender bulge around the wheels
    return 0.022 * sum(math.exp(-((u - wu) / 0.55) ** 2) for wu in WHEEL_U)

def prof(u, scale=1.0, top=('roof', 1.43, 0.66), zb=0.34):
    """lower body bands scale with the local belt height, so a low wedge nose keeps its proportions"""
    f = flare(u); W = lambda w: w * scale
    kind, z, w = top
    zbelt = min(0.92, z - 0.03) if kind != 'roof' else 0.92
    H = zbelt - zb
    pts = [(0, zb), (W(0.78), zb), (W(0.885 + f * .6), zb + .07), (W(0.92 + f), zb + H * .42), (W(0.925 + f), zb + H * .74), (W(0.92 + f), zb + H * .86), (W(0.9 + f * .25), zbelt)]
    if kind == 'roof': pts += [(W(0.76), zbelt + 0.05), (W(w), z), (0, z + 0.035)]
    else:              pts += [(W(0.82), z - 0.012), (W(w), z), (0, z + 0.04)]
    return pts

def strips(zone, stripe=True):
    # face material per strip j (between point j and j+1); the amber band runs along the flanks only
    base = [UN, PI, PI, PI, ST if stripe else PI, PI, PI]
    if zone == 'hood':   return base + [PI, PI]
    if zone == 'screen': return base + [TR, GL]
    if zone == 'side':   return base + [GL, PI]
    if zone == 'pillar': return base + [TR, PI]
    if zone == 'rear':   return base + [PI, GL]
    return base + [PI, PI]

CR_ALONG = [0, 0.6, 0, 0, 0.5, 0.5, 0.95, 0.75, 0.85, 0]   # crease the character line, stripe edges, window base, roof edge
S = []
def sec(u, zone, **kw): S.append((u, prof(u, **kw), strips(zone, -2.2 < u < 2.2), CR_ALONG))
sec(2.47, 'hood', scale=0.80, top=('deck', 0.56, 0.42), zb=0.40)
sec(2.43, 'hood', scale=0.89, top=('deck', 0.62, 0.52), zb=0.36)
sec(2.28, 'hood', scale=0.965, top=('deck', 0.70, 0.6))
sec(1.92, 'hood', scale=0.995, top=('deck', 0.80, 0.64))
sec(1.42, 'hood', top=('deck', 0.88, 0.66))
sec(1.05, 'hood', top=('deck', 0.94, 0.68))
sec(0.98, 'screen', top=('deck', 0.955, 0.70))
sec(0.55, 'screen', top=('roof', 1.22, 0.66))
sec(0.18, 'side', top=('roof', 1.36, 0.62))
sec(-0.12, 'pillar', top=('roof', 1.37, 0.62))
sec(-0.20, 'side', top=('roof', 1.37, 0.62))
sec(-0.75, 'side', top=('roof', 1.33, 0.62))
sec(-1.15, 'rear', top=('roof', 1.17, 0.66))
sec(-1.45, 'hood', top=('deck', 1.02, 0.69))
sec(-1.95, 'hood', top=('deck', 1.0, 0.69))
sec(-2.25, 'hood', scale=0.985, top=('deck', 0.97, 0.66))
sec(-2.37, 'hood', scale=0.955, top=('deck', 0.92, 0.6), zb=0.36)
sec(-2.41, 'hood', scale=0.92, top=('deck', 0.86, 0.55), zb=0.40)
S.reverse()  # back → front so caps face the right way

body = loft("Body", S, [M['paint'], M['stripe'], M['glass'], M['trim'], M['under'], M['chrome']])
# caps: close front and back ends
bm = bmesh.new(); bm.from_mesh(body.data)
bm.verts.ensure_lookup_table()
n = len(S[0][1])
rows = [bm.verts[0:n], bm.verts[(len(S) - 1) * n:len(S) * n]]
for row in rows:
    try: f = bm.faces.new(list(row)); f.material_index = PI
    except ValueError: pass
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
bm.to_mesh(body.data); bm.free()
apply_all(body)  # mirror

# glass: inset the glass regions so they sit inside a black rubber frame
bm = bmesh.new(); bm.from_mesh(body.data)
cr = bm.edges.layers.float.get('crease_edge') or bm.edges.layers.float.new('crease_edge')
gl = [f for f in bm.faces if f.material_index == GL]
# group connected glass faces into windows
seen = set(); groups = []
for f in gl:
    if f in seen: continue
    stack = [f]; grp = []
    while stack:
        g = stack.pop()
        if g in seen: continue
        seen.add(g); grp.append(g)
        for e in g.edges:
            for h in e.link_faces:
                if h.material_index == GL and h not in seen: stack.append(h)
    groups.append(grp)
for grp in groups:
    r = bmesh.ops.inset_region(bm, faces=grp, thickness=0.028, depth=-0.010, use_even_offset=True, use_boundary=True)
    for f in r['faces']: f.material_index = 5
    for f in grp:
        for e in f.edges: e[cr] = 0.0
    edges = {e for f in r['faces'] for e in f.edges}
    for e in edges: e[cr] = 0.75
bm.to_mesh(body.data); bm.free()
mod_subsurf(body, 3); apply_all(body)
smooth(body, 60)

# wheel arches: cut wells, lined in matte black
for wu in WHEEL_U:
    for sx in (1, -1):
        c = cyl_obj("_arch", P(sx * 0.98, wu, 0.37), 0.455, 0.455, 0.6, M['liner'], seg=64, rot=(0, math.pi / 2, 0), bev=0)
        c.modifiers.clear(); boolean(body, c)
# panel gaps
def slab(c, s, rot=None):
    o = box_obj("_gap", c, s, M['gap'], bev=0); o.modifiers.clear()
    if rot: o.rotation_euler = rot
    return o
GAPS = [
  (P(0, 0.99, .96), (1.30, 0.007, 0.16)), (P(0.68, 1.7, .86), (0.007, 1.42, 0.2)), (P(-0.68, 1.7, .86), (0.007, 1.42, 0.2)),
  (P(0, -1.48, 1.03), (1.25, 0.007, 0.14)), (P(0.70, -1.9, 1.0), (0.007, 0.9, 0.12)), (P(-0.70, -1.9, 1.0), (0.007, 0.9, 0.12)),
  (P(0.93, 0.98, 0.64), (0.4, 0.007, 0.6)), (P(-0.93, 0.98, 0.64), (0.4, 0.007, 0.6)),
  (P(0.93, -0.16, 0.64), (0.4, 0.007, 0.6)), (P(-0.93, -0.16, 0.64), (0.4, 0.007, 0.6)),
  (P(0.93, -1.2, 0.64), (0.4, 0.007, 0.6)), (P(-0.93, -1.2, 0.64), (0.4, 0.007, 0.6)),
]
for c, s_ in GAPS: boolean(body, slab(c, s_))

# headlamp pockets, grille, tail bar: recesses cut into the nose and tail
def rbox(c, s, bev=0.03):
    o = box_obj("_cut", c, s, M['trim'], bev=bev, seg=3); apply_all(o); return o
boolean(body, rbox(P(0, 2.46, 0.45), (1.2, 0.16, 0.1), 0.03))                 # nose intake
boolean(body, rbox(P(0, -2.44, 0.84), (1.5, 0.12, 0.05), 0.015))               # full-width tail band recess
boolean(body, rbox(P(0, -2.45, 0.6), (0.4, 0.10, 0.19), 0.02))                 # plate recess
mod_bevel(body, 0.006, 2, 45); mod_wn(body); apply_all(body)
smooth(body, 50)
body.parent = ROOT

# ------------------------------------------------------------------ detail parts: Syd Mead taxi
D = empty("Details", ROOT)
def part(o): o.parent = D; return o
M['decal'] = mat("Decal", (1, 1, 1), 0.0, 0.4)
M['sglow'] = mat("StripeGlow", (1.0, 0.55, 0.05), 0.0, 0.3, emit=(1.0, 0.55, 0.05), estr=5)
M['vent'] = mat("Vent", (0.01, 0.01, 0.012), 0.3, 0.5)
# ---- nose: a wraparound light bar, four projector eyes in the intake, a splitter
bar = fillet_path([P(0.905, 2.1, 0.6), P(0.82, 2.462, 0.578), P(-0.82, 2.462, 0.578), P(-0.905, 2.1, 0.6)], 0.16, 8)
part(sweep("LightBar", bar, rrect(0.028, 0.034, 0.012, 2), M['head']))
part(sweep("LightBarHousing", [P(p.x, -p.y, p.z - 0.002) for p in []] or bar, rrect(0.04, 0.05, 0.016, 2), M['trim'])).location = (0, 0.006, 0)
part(box_obj("IntakeBack", P(0, 2.38, 0.45), (1.16, 0.02, 0.09), M['vent'], bev=0.01))
for k in range(-6, 7): part(box_obj("IntakeFin", P(k * 0.085, 2.42, 0.45), (0.008, 0.07, 0.08), M['trim'], bev=0.002, seg=1))
for xo in (0.3, 0.42):
    for sx in (1, -1):
        part(cyl_obj("ProjBezel", P(sx * xo, 2.425, 0.45), 0.038, 0.034, 0.03, M['chrome'], seg=24, rot=(math.pi / 2, 0, 0), bev=0.004))
        part(cyl_obj("ProjLens", P(sx * xo, 2.44, 0.45), 0.027, 0.027, 0.01, M['head'], seg=24, rot=(math.pi / 2, 0, 0), bev=0.003))
part(box_obj("Splitter", P(0, 2.33, 0.37), (1.66, 0.22, 0.03), M['trim'], bev=0.01))
for sx in (1, -1): part(box_obj("SplitterFin", P(sx * 0.7, 2.36, 0.36), (0.02, 0.18, 0.05), M['trim'], bev=0.004))
part(box_obj("PlateFrameF", P(0, 2.452, 0.45), (0.34, 0.012, 0.11), M['chrome'], bev=0.005))
part(uv_plane("Decal_PlateF", [P(0.155, 2.46, 0.40), P(-0.155, 2.46, 0.40), P(-0.155, 2.46, 0.50), P(0.155, 2.46, 0.50)], M['plate']))
# hood: twin intake vents and a centre crease light
for sx in (1, -1):
    v = box_obj("HoodVent", P(sx * 0.32, 1.55, 0.89), (0.22, 0.38, 0.02), M['vent'], bev=0.008); v.rotation_euler = (math.radians(-8), 0, 0); part(v)
    for k in range(5): part(box_obj("HoodVentFin", P(sx * 0.32, 1.40 + k * 0.075, 0.898), (0.2, 0.012, 0.01), M['trim'], bev=0.002, seg=1))
# ---- flanks: the amber light line along the character line, flush handles, side repeaters
for sx in (1, -1):
    pts = [P(sx * (0.925 + flare(u) + 0.007), u, 0.83) for u in [1.5 - k * 0.18 for k in range(21)]]
    part(sweep("StripeLight", pts, rrect(0.01, 0.012, 0.004, 1), M['sglow']))
    for u in (0.52, -0.62): part(box_obj("Handle", P(sx * 0.929, u, 0.8), (0.012, 0.16, 0.014), M['sglow'], bev=0.004))
    part(box_obj("Repeater", P(sx * 0.94, 1.8, 0.7), (0.012, 0.08, 0.016), M['amberL'], bev=0.005))
    # rear wheel skirt: the Mead touch
    sk = box_obj("RearSkirt", P(sx * 0.975, -1.36, 0.6), (0.035, 1.02, 0.38), M['paint'], bev=0.014, seg=3); part(sk)
    part(box_obj("SkirtLip", P(sx * 0.99, -1.36, 0.42), (0.02, 1.0, 0.02), M['chrome'], bev=0.006))
    part(box_obj("SkirtVent", P(sx * 0.994, -1.36, 0.64), (0.006, 0.6, 0.05), M['sglow'], bev=0.003))
# ---- rear: full-width tail band, corner fin lamps, plate, diffuser + nozzles, thruster nacelles
part(box_obj("TailBand", P(0, -2.405, 0.84), (1.46, 0.02, 0.028), M['tail'], bev=0.006))
for sx in (1, -1):
    part(box_obj("TailFin", P(sx * 0.86, -2.33, 0.8), (0.04, 0.12, 0.2), M['tail'], bev=0.01))
    part(box_obj("Reverse", P(sx * 0.42, -2.41, 0.78), (0.14, 0.012, 0.02), M['drl'], bev=0.005))
part(box_obj("PlateFrameR", P(0, -2.452, 0.6), (0.35, 0.012, 0.18), M['chrome'], bev=0.006))
part(uv_plane("Decal_PlateR", [P(-0.16, -2.459, 0.525), P(0.16, -2.459, 0.525), P(0.16, -2.459, 0.675), P(-0.16, -2.459, 0.675)], M['plate']))
part(box_obj("Diffuser", P(0, -2.33, 0.37), (1.45, 0.16, 0.06), M['trim'], bev=0.015))
for k in range(-3, 4): part(box_obj("DiffuserFin", P(k * 0.18, -2.38, 0.36), (0.008, 0.14, 0.05), M['trim'], bev=0.003, seg=1))
for sx in (1, -1):
    nac = revolve("Nacelle", [(0.0, -0.32), (0.09, -0.31), (0.135, -0.24), (0.15, -0.1), (0.15, 0.2), (0.14, 0.3), (0.12, 0.32), (0.105, 0.28)], M['paint'], seg=36, axis='Y')
    nac.location = P(sx * 0.9, -2.1, 0.6); part(nac); mod_wn(nac)
    part(revolve("NacelleRing", [(0.118, 0.3), (0.142, 0.3), (0.142, 0.33), (0.118, 0.33)], M['chrome'], seg=36, axis='Y')).location = P(sx * 0.9, -2.1, 0.6)
    part(cyl_obj("NacelleCore", P(sx * 0.9, -2.415, 0.6), 0.1, 0.1, 0.01, M['thrust'], seg=32, rot=(math.pi / 2, 0, 0), bev=0))
    part(cyl_obj("NacelleIntake", P(sx * 0.9, -1.79, 0.6), 0.075, 0.075, 0.012, M['vent'], seg=24, rot=(math.pi / 2, 0, 0), bev=0))
    for k in range(10):
        a = k / 10 * math.pi * 2
        vv = box_obj("Vane", P(sx * 0.9 + math.cos(a) * 0.055, -2.405, 0.6 + math.sin(a) * 0.055), (0.006, 0.008, 0.08), M['metal'], bev=0); vv.rotation_euler = (0, a, 0); part(vv)
    nz = revolve("Nozzle", [(0.062, -0.03), (0.08, -0.03), (0.085, 0.0), (0.08, 0.012), (0.066, 0.012), (0.062, 0.0)], M['chrome'], seg=32, axis='Y'); nz.location = P(sx * 0.42, -2.395, 0.405); part(nz)
    part(cyl_obj("ThrustCore", P(sx * 0.42, -2.392, 0.405), 0.064, 0.064, 0.01, M['thrust'], seg=32, rot=(math.pi / 2, 0, 0), bev=0))
# ---- fender mirrors (kept: the Tokyo taxi signature), corner pole, antenna spine, charge port
for sx in (1, -1):
    part(tube("MirrorStalk", [tuple(P(sx * 0.70, 1.9, 0.80)), tuple(P(sx * 0.75, 1.92, 0.9)), tuple(P(sx * 0.78, 1.94, 0.94))], 0.008, M['chrome']))
    part(box_obj("MirrorHead", P(sx * 0.795, 1.945, 0.96), (0.045, 0.1, 0.05), M['paint'], bev=0.02, seg=4))
    part(box_obj("MirrorLED", P(sx * 0.795, 1.895, 0.96), (0.036, 0.004, 0.008), M['amberL'], bev=0.002))
part(tube("CornerPole", [tuple(P(0.82, 2.3, 0.62)), tuple(P(0.82, 2.3, 1.12))], 0.007, M['chrome']))
part(cyl_obj("CornerPoleTip", P(0.82, 2.3, 1.13), 0.014, 0.012, 0.03, M['amberL'], seg=16))
fin = box_obj("RoofFin", P(0, -0.95, 1.34), (0.04, 0.3, 0.07), M['trim'], bev=0.02, seg=3); part(fin)
part(box_obj("RoofFinLED", P(0, -1.08, 1.37), (0.02, 0.04, 0.012), M['tail'], bev=0.004))
part(box_obj("ChargePort", P(0.928, -1.75, 0.72), (0.01, 0.14, 0.09), M['vent'], bev=0.012))
part(box_obj("ChargeLED", P(0.934, -1.75, 0.76), (0.006, 0.06, 0.006), M['glow'], bev=0.002))
# ---- side skirts with the underglow strip, under tray
for sx in (1, -1):
    part(box_obj("Skirt", P(sx * 0.88, 0.1, 0.37), (0.06, 1.9, 0.05), M['trim'], bev=0.018))
    part(box_obj("GlowStrip", P(sx * 0.85, 0.1, 0.338), (0.02, 1.85, 0.01), M['glow'], bev=0.004))
part(box_obj("UnderTray", P(0, 0, 0.33), (1.5, 4.3, 0.02), M['under'], bev=0.01))
# ---- door livery decals (the game draws NIGHT SHIFT + the cab number onto these)
for sx in (1, -1):
    x = sx * 0.926; z0, z1 = 0.6, 0.72; ua, ub = 0.06, 0.86
    c = [P(x, ua, z0), P(x, ub, z0), P(x, ub, z1), P(x, ua, z1)] if sx > 0 else [P(x, ub, z0), P(x, ua, z0), P(x, ua, z1), P(x, ub, z1)]
    part(uv_plane("Decal_Door" + ("L" if sx > 0 else "R"), c, M['decal']))

# ------------------------------------------------------------------ roof andon: a lantern-shaped lamp with two lit faces
SIGN = empty("Sign", ROOT, tuple(P(0, -0.3, 1.36)))
shape = fillet_path([(-0.30, 0.0), (0.30, 0.0), (0.26, 0.16), (0.16, 0.215), (-0.16, 0.215), (-0.26, 0.16), (-0.30, 0.0)], 0.05, 4)
bm = bmesh.new()
depth = 0.15
fv = [bm.verts.new((p[0], -depth / 2, p[1] + 0.03)) for p in shape[:-1]]; bv = [bm.verts.new((p[0], depth / 2, p[1] + 0.03)) for p in shape[:-1]]
bm.faces.new(fv); bm.faces.new(list(reversed(bv)))
for i in range(len(fv)):
    j = (i + 1) % len(fv); bm.faces.new((fv[i], fv[j], bv[j], bv[i]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
sh = mesh_obj("SignShell", bm, [M['stripe']], SIGN); mod_bevel(sh, 0.01, 3, 40); mod_wn(sh); smooth(sh, 40)
part_s = lambda o: (setattr(o, 'parent', SIGN), o)[1]
part_s(box_obj("SignBase", (0, 0, 0.012), (0.66, 0.24, 0.024), M['trim'], bev=0.01))
for sx in (0.24, -0.24): part_s(box_obj("SignFoot", (sx, 0, 0.0), (0.06, 0.2, 0.015), M['rubber'], bev=0.005))
part_s(sweep("SignTrim", [(p[0] * 1.002, 0, p[1] + 0.03) for p in shape[:-1]] + [(shape[0][0] * 1.002, 0, shape[0][1] + 0.03)], rrect(0.012, 0.155, 0.004, 1), M['chrome'], twist_up=(0, 1, 0)))
for s in (1, -1):
    inner = fillet_path([(-0.24, 0.025), (0.24, 0.025), (0.21, 0.15), (0.13, 0.19), (-0.13, 0.19), (-0.21, 0.15), (-0.24, 0.025)], 0.035, 4)[:-1]
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    yy = s * -(depth / 2 + 0.002)
    vs = [bm.verts.new((p[0] * (1 if s > 0 else -1), yy, p[1] + 0.03)) for p in inner]
    f = bm.faces.new(vs)
    for lp in f.loops:
        x, _, z = lp.vert.co; u_ = (x * (1 if s > 0 else -1) + 0.24) / 0.48; v_ = (z - 0.055) / 0.165
        lp[uvl].uv = (u_ if s > 0 else 1 - u_, v_)
    bmesh.ops.recalc_face_normals(bm, faces=[f])
    fo = mesh_obj("SignFace_F" if s > 0 else "SignFace_B", bm, [M['sign']], SIGN)
    n = fo.data.polygons[0].normal
    if (s > 0 and n.y > 0) or (s < 0 and n.y < 0):
        fo.data.flip_normals()

# ------------------------------------------------------------------ interior (seen through the glass)
I = empty("Interior", ROOT)
def ip(o): o.parent = I; return o
ip(box_obj("Dash", P(0, 0.80, 0.92), (1.6, 0.36, 0.14), M['dash'], bev=0.03, seg=3))
ip(box_obj("DashTop", P(0, 0.70, 0.99), (1.55, 0.2, 0.04), M['dash'], bev=0.015))
ip(box_obj("Cluster", P(-0.39, 0.62, 1.01), (0.34, 0.06, 0.08), M['dash'], bev=0.015))
ip(box_obj("ClusterScreen", P(-0.39, 0.59, 1.015), (0.30, 0.005, 0.055), M['screen'], bev=0.003))
ip(box_obj("Meter", P(0.05, 0.62, 1.02), (0.16, 0.08, 0.06), M['trim'], bev=0.01))
ip(box_obj("MeterScreen", P(0.05, 0.578, 1.02), (0.13, 0.004, 0.035), M['screen'], bev=0.002))
for sx in (-0.42, 0.42):
    ip(box_obj("SeatBase", P(sx, -0.05, 0.56), (0.5, 0.52, 0.12), M['seat'], bev=0.04, seg=3))
    ip(box_obj("SeatBack", P(sx, -0.33, 0.86), (0.48, 0.12, 0.56), M['seat'], bev=0.05, seg=3))
    ip(box_obj("SeatLace", P(sx, -0.265, 0.88), (0.42, 0.01, 0.4), M['seatcov'], bev=0.01))  # the white lace seat cover
    ip(box_obj("Headrest", P(sx, -0.36, 1.2), (0.26, 0.1, 0.14), M['seat'], bev=0.04, seg=3))
ip(box_obj("RearBench", P(0, -1.05, 0.56), (1.45, 0.5, 0.12), M['seat'], bev=0.04, seg=3))
ip(box_obj("RearBack", P(0, -1.32, 0.86), (1.45, 0.14, 0.5), M['seat'], bev=0.05, seg=3))
ip(box_obj("Partition", P(0, -0.48, 1.06), (1.4, 0.01, 0.34), M['lens'], bev=0.006))
w = revolve("SteeringRim", [(0.165 + 0.018 * math.cos(t / 12 * 2 * math.pi), 0.018 * math.sin(t / 12 * 2 * math.pi)) for t in range(13)], M['rubber'], seg=48, axis='Z')
w.location = P(-0.39, 0.38, 0.94); w.rotation_euler = (math.radians(62), 0, 0); ip(w)
ip(cyl_obj("SteeringHub", P(-0.39, 0.40, 0.935), 0.05, 0.045, 0.04, M['dash'], seg=24, rot=(math.radians(62), 0, 0)))
ip(box_obj("Floor", P(0, -0.2, 0.40), (1.6, 3.0, 0.03), M['seat'], bev=0))
# ------------------------------------------------------------------ wheels (one asset, cloned by the game into the 4 pivots)
WH = empty("Wheel", None)
# tyre: revolve a section with rounded shoulders, then cut tread blocks into the crown
R, Wd = 0.37, 0.13
sec_pts = []
for k in range(17):
    a = -math.pi / 2 + k / 16 * math.pi
    x = Wd * math.sin(a) * 1.0; r = R - 0.022 + 0.022 * max(math.cos(a), 0) ** 0.35
    sec_pts.append((r, x))
sec_pts = [(0.255, -Wd * 0.92), (0.30, -Wd * 1.02), (0.33, -Wd * 1.0)] + sec_pts + [(0.33, Wd * 1.0), (0.30, Wd * 1.02), (0.255, Wd * 0.92)]
ty = revolve("Tyre", sec_pts, M['rubber'], seg=72, axis='X', mats=[M['rubber'], M['tread']]); ty.parent = WH
# tread: grooves cut with an array of slanted slabs
groove = []
for k in range(64):
    a = k / 64 * math.pi * 2
    for sgn in (1, -1):
        o = box_obj("_g", (sgn * 0.075, math.cos(a) * (R + 0.002), math.sin(a) * (R + 0.002)), (0.05, 0.006, 0.014), M['tread'], bev=0)
        o.rotation_euler = (a, 0, sgn * 0.6); o.modifiers.clear(); groove.append(o)
for xg in (-0.025, 0.025):
    o = revolve("_c", [(R + 0.02, xg - 0.006), (R - 0.012, xg - 0.006), (R - 0.012, xg + 0.006), (R + 0.02, xg + 0.006)], M['tread'], seg=72, axis='X'); groove.append(o)
gg = join(groove, "_grooves")
m_ = ty.modifiers.new("Bool", 'BOOLEAN'); m_.operation = 'DIFFERENCE'; m_.object = gg; m_.solver = 'EXACT'; m_.use_self = True; m_.material_mode = 'TRANSFER'; apply_all(ty); bpy.data.objects.remove(gg, do_unlink=True)
mod_wn(ty); apply_all(ty); smooth(ty, 40)
# brake disc + caliper (same for every rim)
disc = cyl_obj("Disc", (0.0, 0, 0), 0.20, 0.20, 0.02, M['brake'], seg=48, rot=(0, math.pi / 2, 0)); disc.parent = WH
cal = box_obj("Caliper", (0.0, 0.0, 0.2), (0.06, 0.12, 0.05), M['caliper'], bev=0.015); cal.parent = WH
# rims: each a child empty the game shows by kit id. Outer face is +x (left side); right wheels are mirrored in game.
def rim_base(name, mm=None):
    prof_r = [(0.05, 0.10), (0.235, 0.10), (0.255, 0.11), (0.262, 0.085), (0.255, 0.06), (0.25, -0.12), (0.26, -0.135), (0.235, -0.14)]
    return revolve(name, prof_r, mm or M['rim'], seg=64, axis='X')
RIMS = {}
# stock: a turbine disc — seven swept blades in a dark dish, a glowing ring, an amber cap
g = empty("Rim_stock", WH); RIMS['stock'] = g
rb = rim_base("Barrel", M['rimdark']); rb.parent = g
dsk = cyl_obj("TurbineDish", (0.09, 0, 0), 0.24, 0.24, 0.014, M['rimdark'], seg=64, rot=(0, math.pi / 2, 0)); dsk.parent = g
for k in range(7):
    a = k / 7 * math.pi * 2
    bl = box_obj("TurbineBlade", (0, 0, 0), (0.03, 0.05, 0.19), M['rim'], bev=0.01, seg=2)
    bl.location = (0.105, math.cos(a) * 0.13, math.sin(a) * 0.13); bl.rotation_euler = (a + math.pi / 2 + 0.5, 0.35, 0); bl.parent = g
ring = revolve("TurbineRing", [(0.215, 0.1), (0.228, 0.1), (0.228, 0.112), (0.215, 0.112)], M['glow'], seg=64, axis='X'); ring.parent = g
cap = revolve("CenterCap", [(0.0, 0.15), (0.035, 0.146), (0.05, 0.135), (0.055, 0.12), (0.0, 0.12)], M['stripe'], seg=40, axis='X'); cap.parent = g
# turbofan
g = empty("Rim_fan", WH); RIMS['fan'] = g
rb = rim_base("Barrel", M['rimdark']); rb.parent = g
dsk = cyl_obj("FanDisc", (0.09, 0, 0), 0.245, 0.245, 0.012, M['rimdark'], seg=64, rot=(0, math.pi / 2, 0)); dsk.parent = g
for k in range(16):
    a = k / 16 * math.pi * 2
    bl = box_obj("Blade", (0.0, 0, 0), (0.025, 0.04, 0.16), M['rim'], bev=0.006, seg=1)
    bl.location = (0.105, math.cos(a) * 0.16, math.sin(a) * 0.16); bl.rotation_euler = (a + math.pi / 2, 0.6, 0); bl.parent = g
hub = cyl_obj("Hub", (0.115, 0, 0), 0.06, 0.05, 0.04, M['chrome'], seg=32, rot=(0, math.pi / 2, 0)); hub.parent = g
# wire lace
g = empty("Rim_wire", WH); RIMS['wire'] = g
rb = rim_base("Barrel", M['chrome']); rb.parent = g
hub = cyl_obj("Hub", (0.06, 0, 0), 0.05, 0.05, 0.12, M['chrome'], seg=32, rot=(0, math.pi / 2, 0)); hub.parent = g
for k in range(36):
    a = k / 36 * math.pi * 2; b = a + (0.5 if k % 2 else -0.5)
    p0 = (0.02 + 0.08 * (k % 2), math.cos(a) * 0.04, math.sin(a) * 0.04); p1 = (0.07, math.cos(b) * 0.24, math.sin(b) * 0.24)
    t = tube("Wire", [p0, p1], 0.0035, M['chrome']); t.parent = g
kn = cyl_obj("Knockoff", (0.13, 0, 0), 0.04, 0.03, 0.03, M['stripe'], seg=6, rot=(0, math.pi / 2, 0), bev=0.004); kn.parent = g
# halo rims: thin dark dish + emissive ring (recoloured by the glow choice)
g = empty("Rim_neon", WH); RIMS['neon'] = g
rb = rim_base("Barrel", M['rimdark']); rb.parent = g
dsk = cyl_obj("HaloDisc", (0.09, 0, 0), 0.24, 0.22, 0.02, M['rimdark'], seg=64, rot=(0, math.pi / 2, 0)); dsk.parent = g
ring = revolve("HaloRing", [(0.225 + 0.008 * math.cos(t / 8 * 2 * math.pi), 0.105 + 0.008 * math.sin(t / 8 * 2 * math.pi)) for t in range(9)], M['glow'], seg=64, axis='X'); ring.parent = g
hub = cyl_obj("Hub", (0.11, 0, 0), 0.05, 0.05, 0.03, M['glow'], seg=32, rot=(0, math.pi / 2, 0)); hub.parent = g
# hub thruster ring (glows when the wheels fold into hover mode)
hr = revolve("HubThruster", [(0.27, -0.13), (0.29, -0.13), (0.29, -0.11), (0.27, -0.11)], M['thrust'], seg=64, axis='X'); hr.parent = WH

# ------------------------------------------------------------------ garage kit parts: one empty per option, the game shows the chosen one
KIT = empty("Kit", ROOT)
def kit(slot, kid):
    return empty("Kit_%s_%s" % (slot, kid), KIT)
M['steel'] = mat("Steel", (0.06, 0.06, 0.065), 0.8, 0.45)
M['hazard'] = mat("Hazard", (1.0, 0.75, 0.0), 0.1, 0.4)
M['paper'] = mat("PaperLantern", (0.9, 0.12, 0.08), 0.0, 0.7, emit=(1.0, 0.3, 0.1), estr=2.5)
M['wood'] = mat("Wood", (0.25, 0.14, 0.07), 0.0, 0.6)
M['canvas'] = mat("Canvas", (0.28, 0.25, 0.18), 0.0, 0.9)
M['gold'] = mat("Gold", (1.0, 0.75, 0.3), 1.0, 0.2)
M['white'] = mat("Ceramic", (0.92, 0.9, 0.86), 0.0, 0.25)
M['koi'] = mat("Koi", (1.0, 0.4, 0.1), 0.0, 0.05, alpha=0.75, spec=1.0)
M['leaf'] = mat("Leaf", (0.08, 0.3, 0.08), 0.0, 0.6)
M['fuzz'] = mat("Fuzz", (0.95, 0.95, 0.95), 0.0, 1.0)
def kp(g, o): o.parent = g; return o
# nose: bull bar
g = kit('nose', 'bull')
for sx in (1, -1):
    kp(g, sweep("BullHoop", fillet_path([P(sx * 0.62, 2.50, 0.40), P(sx * 0.62, 2.62, 0.50), P(sx * 0.62, 2.62, 0.66), P(sx * 0.30, 2.60, 0.72)], 0.1, 6), rrect(0.03, 0.03, 0.014, 3), M['chrome']))
kp(g, sweep("BullTop", [P(0.30, 2.60, 0.72), P(-0.30, 2.60, 0.72)], rrect(0.03, 0.03, 0.014, 3), M['chrome']))
kp(g, sweep("BullCross", [P(0.62, 2.62, 0.55), P(-0.62, 2.62, 0.55)], rrect(0.026, 0.026, 0.012, 3), M['chrome']))
for sx in (0.2, -0.2): kp(g, sweep("BullBrace", [P(sx, 2.62, 0.55), P(sx, 2.60, 0.72)], rrect(0.02, 0.02, 0.009, 3), M['chrome']))
# nose: ram wedge
g = kit('nose', 'ram')
bm = bmesh.new()
pts = [(0.9, 2.50, 0.36), (-0.9, 2.50, 0.36), (-0.75, 2.78, 0.42), (0.75, 2.78, 0.42), (0.85, 2.50, 0.62), (-0.85, 2.50, 0.62)]
v = [bm.verts.new(P(*p)) for p in pts]
for f in ((0, 1, 2, 3), (3, 2, 5, 4), (0, 3, 4), (1, 5, 2), (0, 4, 5, 1)): bm.faces.new([v[i] for i in f])
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
w = mesh_obj("RamWedge", bm, [M['steel']], g); mod_bevel(w, 0.015, 2); mod_wn(w)
for k in range(6):
    st_ = box_obj("RamStripe", P(-0.6 + k * 0.24, 2.64, 0.52), (0.08, 0.01, 0.2), M['hazard'], bev=0.004); st_.rotation_euler = (math.radians(-28), 0, math.radians(30)); kp(g, st_)
for sx in (0.5, -0.5): kp(g, cyl_obj("RamBolt", P(sx, 2.55, 0.56), 0.02, 0.02, 0.02, M['chrome'], seg=6, rot=(math.pi / 2.6, 0, 0)))
# nose: fog lamps
g = kit('nose', 'lamps')
for sx in (0.42, -0.42):
    kp(g, revolve("FogBucket", [(0.0, -0.06), (0.06, -0.05), (0.075, 0.0), (0.072, 0.02), (0.0, 0.02)], M['chrome'], seg=32, axis='Y')).location = P(sx, 2.5, 0.48)
    kp(g, cyl_obj("FogLens", P(sx, 2.525, 0.48), 0.066, 0.066, 0.01, M['amberL'], seg=32, rot=(math.pi / 2, 0, 0), bev=0.002))
    kp(g, box_obj("FogBracket", P(sx, 2.46, 0.42), (0.03, 0.06, 0.08), M['trim'], bev=0.006))
# aero: twin fin wing (default), ducktail, tower fins
g = kit('aero', 'twin')
for sx in (0.55, -0.55): kp(g, box_obj("WingUpright", P(sx, -2.12, 1.12), (0.03, 0.12, 0.17), M['trim'], bev=0.01))
wing = sweep("Wing", [P(0.78, -2.16, 1.22), P(-0.78, -2.16, 1.22)], [(-0.09, 0.0), (0.08, 0.025), (0.10, 0.012), (-0.09, -0.01)], M['paint'], twist_up=(0, 0, 1)); kp(g, wing)
for sx in (0.78, -0.78): kp(g, box_obj("WingEnd", P(sx, -2.16, 1.21), (0.012, 0.22, 0.09), M['trim'], bev=0.005))
g = kit('aero', 'duck')
kp(g, sweep("Ducktail", [P(0.66, -2.30, 1.0), P(-0.66, -2.30, 1.0)], [(-0.07, 0.0), (0.06, 0.05), (0.075, 0.045), (-0.06, -0.008)], M['paint']))
g = kit('aero', 'tower')
for sx in (0.5, -0.5):
    bm = bmesh.new(); prof_ = [(-1.55, 1.04), (-2.30, 1.02), (-2.38, 1.40), (-2.05, 1.40)]
    a_ = [bm.verts.new(P(sx - 0.015, u, z)) for u, z in prof_]; b_ = [bm.verts.new(P(sx + 0.015, u, z)) for u, z in prof_]
    bm.faces.new(a_); bm.faces.new(list(reversed(b_)))
    for i in range(4): j = (i + 1) % 4; bm.faces.new((a_[i], a_[j], b_[j], b_[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    f_ = mesh_obj("TowerFin", bm, [M['paint']], g); mod_bevel(f_, 0.01, 2); mod_wn(f_)
    kp(g, box_obj("FinLight", P(sx, -2.30, 1.38), (0.035, 0.04, 0.02), M['tail'], bev=0.006))
# roof: paper lantern, scrambler dish, cargo rack
g = kit('roof', 'lantern')
kp(g, tube("LanternMast", [tuple(P(0.45, -0.85, 1.36)), tuple(P(0.45, -0.85, 1.69)), tuple(P(0.30, -0.85, 1.74))], 0.008, M['trim']))
lan = revolve("Lantern", [(0.0, -0.13), (0.06, -0.12), (0.09, -0.06), (0.1, 0.0), (0.09, 0.06), (0.06, 0.12), (0.0, 0.13)], M['paper'], seg=24, axis='Z'); lan.location = P(0.30, -0.85, 1.56); kp(g, lan)
for z in (1.43, 1.69): kp(g, cyl_obj("LanternCap", P(0.30, -0.85, z), 0.05, 0.05, 0.02, M['trim'], seg=16))
for k in range(5): kp(g, revolve("LanternRib", [(0.1 * math.cos(math.asin((k - 2) / 2.2)), (k - 2) * 0.052 - 0.002), (0.1 * math.cos(math.asin((k - 2) / 2.2)) + 0.004, (k - 2) * 0.052), (0.1 * math.cos(math.asin((k - 2) / 2.2)), (k - 2) * 0.052 + 0.002)], M['trim'], seg=24, axis='Z')).location = P(0.30, -0.85, 1.56)
g = kit('roof', 'dish')
kp(g, cyl_obj("DishMount", P(0, -0.85, 1.39), 0.06, 0.05, 0.06, M['trim'], seg=16))
dsh = revolve("Dish", [(0.0, 0.0), (0.08, 0.008), (0.16, 0.03), (0.2, 0.05), (0.205, 0.056), (0.16, 0.038), (0.08, 0.016), (0.0, 0.008)], M['metal'], seg=40, axis='Z'); dsh.location = P(0, -0.85, 1.46); dsh.rotation_euler = (math.radians(-40), 0, 0); kp(g, dsh)
kp(g, tube("DishFeed", [tuple(P(0, -0.85, 1.47)), tuple(P(0, -0.95, 1.62))], 0.006, M['trim']))
kp(g, box_obj("DishLED", P(0, -0.95, 1.63), (0.025, 0.025, 0.025), M['glow'], bev=0.005))
g = kit('roof', 'rack')
for sx in (0.55, -0.55): kp(g, sweep("RackRail", [P(sx, 0.05, 1.41), P(sx, -1.0, 1.36)], rrect(0.025, 0.025, 0.01, 2), M['chrome']))
for u in (0.0, -0.95): kp(g, sweep("RackBar", [P(0.6, u, 1.41 - (0 if u > -.5 else .05)), P(-0.6, u, 1.41 - (0 if u > -.5 else .05))], rrect(0.022, 0.022, 0.009, 2), M['chrome']))
for sx in (0.55, -0.55):
    for u in (0.05, -1.0): kp(g, box_obj("RackFoot", P(sx, u, 1.37 - (0 if u > -.5 else .04)), (0.04, 0.05, 0.05), M['trim'], bev=0.008))
kp(g, box_obj("Crate", P(0.25, -0.75, 1.5), (0.42, 0.34, 0.2), M['wood'], bev=0.012))
kp(g, box_obj("Duffel", P(-0.25, -0.62, 1.48), (0.38, 0.5, 0.16), M['canvas'], bev=0.06, seg=4))
kp(g, sweep("Strap", [P(0.6, -0.75, 1.4), P(0.45, -0.75, 1.61), P(0.05, -0.75, 1.61), P(-0.05, -0.75, 1.4)], rrect(0.04, 0.004, 0.001, 1), M['trim']))
# rear-view mirror + charms hanging from it (interior)
RV = empty("RearView", ROOT, tuple(P(-0.02, 0.32, 1.27)))
kp(RV, box_obj("RVMirror", (0, 0, 0), (0.24, 0.025, 0.07), M['trim'], bev=0.02, seg=3))
kp(RV, box_obj("RVGlass", (0, 0.014, 0), (0.22, 0.004, 0.055), M['chrome'], bev=0.004))
kp(RV, tube("RVStem", [(0, 0, 0.03), (0, -0.04, 0.09)], 0.008, M['trim']))
CH = empty("Charm", RV, (0, 0, -0.04))
def charm(kid): return empty("Kit_charm_" + kid, CH)
g = charm('cat')
kp(g, tube("String", [(0, 0, 0), (0, 0, -0.08)], 0.0012, M['stripe']))
cat = box_obj("CatBody", (0, 0, -0.115), (0.04, 0.03, 0.045), M['white'], bev=0.015, seg=3); kp(g, cat)
kp(g, box_obj("CatHead", (0, 0, -0.075), (0.045, 0.032, 0.035), M['white'], bev=0.015, seg=3))
for sx in (0.016, -0.016): kp(g, box_obj("CatEar", (sx, 0, -0.054), (0.012, 0.01, 0.014), M['white'], bev=0.004))
kp(g, box_obj("CatPaw", (0.024, 0.0, -0.06), (0.012, 0.012, 0.03), M['white'], bev=0.005))
kp(g, box_obj("CatCoin", (0, -0.017, -0.12), (0.02, 0.004, 0.026), M['gold'], bev=0.003))
kp(g, box_obj("CatCollar", (0, 0, -0.093), (0.044, 0.034, 0.006), M['tail'], bev=0.002))
g = charm('dice')
kp(g, tube("String", [(0, 0, 0), (0.025, 0, -0.07)], 0.0012, M['trim'])); kp(g, tube("String2", [(0, 0, 0), (-0.03, 0, -0.09)], 0.0012, M['trim']))
d1 = box_obj("Die", (0.025, 0, -0.095), (0.045, 0.045, 0.045), M['fuzz'], bev=0.012, seg=3); d1.rotation_euler = (0.3, 0.2, 0.5); kp(g, d1)
d2 = box_obj("Die", (-0.03, 0, -0.115), (0.045, 0.045, 0.045), M['fuzz'], bev=0.012, seg=3); d2.rotation_euler = (0.6, -0.3, 0.2); kp(g, d2)
g = charm('koi')
kp(g, tube("String", [(0, 0, 0), (0, 0, -0.06)], 0.0012, M['trim']))
koi = revolve("KoiBody", [(0.0, -0.06), (0.012, -0.05), (0.022, -0.02), (0.02, 0.02), (0.008, 0.05), (0.0, 0.06)], M['koi'], seg=16, axis='Y'); koi.location = (0, 0, -0.085); koi.rotation_euler = (0, 0, math.pi / 2); kp(g, koi)
kp(g, box_obj("KoiTail", (0.065, 0, -0.085), (0.03, 0.004, 0.03), M['koi'], bev=0.003))
g = charm('skull')
kp(g, tube("Chain", [(0, 0, 0), (0, 0, -0.06)], 0.0018, M['chrome']))
sk = revolve("Skull", [(0.0, -0.035), (0.022, -0.03), (0.03, -0.01), (0.032, 0.012), (0.026, 0.03), (0.0, 0.036)], M['chrome'], seg=24, axis='Z'); sk.location = (0, 0, -0.095); kp(g, sk)
for sx in (0.012, -0.012): kp(g, box_obj("Eye", (sx, -0.028, -0.095), (0.012, 0.01, 0.012), M['gap'], bev=0.004))
g = charm('bonsai')
BN = empty("BonsaiOnDash", g, (0.32, -0.25, -0.30))   # sits on the dash, not on a string
kp(BN, box_obj("Pot", (0, 0, 0), (0.09, 0.06, 0.035), M['white'], bev=0.008))
kp(BN, tube("Trunk", [(0, 0, 0.02), (0.01, 0, 0.06), (-0.015, 0, 0.09), (0.0, 0, 0.11)], 0.007, M['wood']))
for (x, z, r) in ((-0.03, 0.11, 0.03), (0.025, 0.12, 0.028), (0.0, 0.14, 0.032), (0.03, 0.09, 0.022)):
    lf = revolve("Foliage", [(0.0, -r), (r * 0.8, -r * 0.5), (r, 0.0), (r * 0.8, r * 0.5), (0.0, r * 0.7)], M['leaf'], seg=12, axis='Z'); lf.location = (x, 0, z); kp(BN, lf)

# ------------------------------------------------------------------ export
st = stats(ROOT); stw = stats(WH)
p1 = export_glb(ROOT, os.path.join(ASSETS, "cab.glb"))
p2 = export_glb(WH, os.path.join(ASSETS, "wheel.glb"))
# preview: wheels placed at the four pivots
for (x, u) in ((0.86, 1.42), (-0.86, 1.42), (0.86, -1.36), (-0.86, -1.36)):
    c = WH.copy(); link(c)
    for ch in WH.children:
        cc = ch.copy(); link(cc, c)
        for g2 in ch.children:
            c3 = g2.copy(); link(c3, cc)
    c.location = P(x, u, 0.37)
    if x < 0: c.scale = (-1, 1, 1)
    def hide(o):
        o.hide_render = True
        for k in o.children: hide(k)
    for ch in c.children:
        if ch.name.startswith("Rim_") and not ch.name.startswith("Rim_stock"): hide(ch)
def hide_all(o):
    o.hide_render = True
    for k in o.children: hide_all(k)
hide_all(WH)
for o in KIT.children:
    if o.name not in ("Kit_aero_twin",):
        hide_all(o)
for o in CH.children:
    if o.name != "Kit_charm_cat": hide_all(o)
cam = studio(sc, target=(0, 0, 0.75), samples=80)
R_DIR = os.path.join(ASSETS, "renders"); os.makedirs(R_DIR, exist_ok=True)
tgt = (0, 0, 0.72)
shot(sc, cam, os.path.join(R_DIR, "cab_a.png"), tgt, 7.2, 38, 9, 50)   # front three-quarter
shot(sc, cam, os.path.join(R_DIR, "cab_b.png"), tgt, 7.2, 215, 11, 50)   # rear three-quarter
shot(sc, cam, os.path.join(R_DIR, "cab_c.png"), tgt, 8.5, 90, 2, 60)   # side
shot_at(sc, cam, os.path.join(R_DIR, "cab_d.png"), (1.7, -5.0, 1.05), (0.1, -2.2, 0.68), 50)   # nose close-up
shot_at(sc, cam, os.path.join(R_DIR, "cab_e.png"), (-1.8, 5.2, 1.5), (0, 2.1, 0.75), 50)   # tail close-up
shot_at(sc, cam, os.path.join(R_DIR, "cab_f.png"), (2.2, -1.6, 0.55), (0.9, -1.42, 0.4), 45)   # wheel close-up
out({"body": st, "wheel": stw, "glb": p1, "wheelglb": p2, "t": time.time() - T0})
