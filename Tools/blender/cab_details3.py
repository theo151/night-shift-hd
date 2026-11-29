# ------------------------------------------------------------------ detail parts: Syd Mead taxi
D = empty("Details", ROOT)
def part(o): o.parent = D; return o
M['decal'] = mat("Decal", (1, 1, 1), 0.0, 0.4)
M['sglow'] = mat("StripeGlow", (1.0, 0.55, 0.05), 0.0, 0.3, emit=(1.0, 0.55, 0.05), estr=5)
M['vent'] = mat("Vent", (0.01, 0.01, 0.012), 0.3, 0.5)
# ---- nose: a wraparound light bar, four projector eyes in the intake, a splitter
bar = fillet_path([P(0.875, 2.08, 0.61), P(0.80, 2.42, 0.585), P(-0.80, 2.42, 0.585), P(-0.875, 2.08, 0.61)], 0.16, 8)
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
    pts = [P(sx * (0.925 + flare(u) + 0.006), u, 0.845) for u in [2.05 - k * 0.2 for k in range(21)]]
    part(sweep("StripeLight", pts, rrect(0.01, 0.012, 0.004, 1), M['sglow']))
    for u in (0.52, -0.62): part(box_obj("Handle", P(sx * 0.929, u, 0.8), (0.012, 0.16, 0.014), M['sglow'], bev=0.004))
    part(box_obj("Repeater", P(sx * 0.94, 1.8, 0.7), (0.012, 0.08, 0.016), M['amberL'], bev=0.005))
    # rear wheel skirt: the Mead touch
    sk = box_obj("RearSkirt", P(sx * 0.945, -1.36, 0.6), (0.03, 1.0, 0.38), M['paint'], bev=0.012, seg=3); part(sk)
    part(box_obj("SkirtLip", P(sx * 0.955, -1.36, 0.42), (0.02, 0.98, 0.02), M['chrome'], bev=0.006))
    part(box_obj("SkirtVent", P(sx * 0.962, -1.36, 0.62), (0.006, 0.6, 0.06), M['vent'], bev=0.004))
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
