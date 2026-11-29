import bpy, bmesh, math, os, time
exec(open(os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets", "nslib.py")).read())
T0 = time.time()
sc = reset()
M = {
  'paint':  mat("Paint", (0.8, 0.8, 0.8), 0.35, 0.28, coat=0.8, coat_rough=0.04),   # tinted per car by instance colour
  'accent': mat("Accent", (0.03, 0.03, 0.035), 0.2, 0.4),
  'glass':  mat("Glass", (0.01, 0.012, 0.016), 0.0, 0.03, spec=0.9),
  'trim':   mat("Trim", (0.012, 0.012, 0.014), 0.0, 0.3),
  'under':  mat("Under", (0.02, 0.02, 0.022), 0.1, 0.8),
  'chrome': mat("Chrome", (0.9, 0.9, 0.92), 1.0, 0.08),
  'gap':    mat("Gap", (0.0, 0.0, 0.0), 0.0, 0.9),
  'head':   mat("HeadLight", (1, .96, .9), 0.0, 0.1, emit=(1.0, 0.95, 0.85), estr=8),
  'tail':   mat("TailLight", (.6, 0, .02), 0.0, 0.2, emit=(1.0, 0.03, 0.05), estr=5),
  'amber':  mat("Indicator", (1, .45, 0), 0.0, 0.15, emit=(1.0, 0.42, 0.0), estr=2),
  'rubber': mat("Rubber", (0.018, 0.018, 0.02), 0.0, 0.8),
  'rim':    mat("Rim", (0.5, 0.5, 0.53), 1.0, 0.25),
  'plate':  mat("Plate", (0.85, 0.82, 0.62), 0.0, 0.4),
  'liner':  mat("Liner", (0.015, 0.015, 0.017), 0.0, 0.85),
  'thrust': mat("Thrust", (0.2, 0.9, 1.0), 0.0, 0.2, emit=(0.3, 0.9, 1.0), estr=10),
  'wood':   mat("Wood", (0.3, 0.17, 0.08), 0.0, 0.7),
  'tarp':   mat("Tarp", (0.08, 0.16, 0.3), 0.0, 0.85),
  'rope':   mat("Rope", (0.6, 0.5, 0.3), 0.0, 0.9),
}
PI, AC, GL, TR, UN = 0, 1, 2, 3, 4
CR = [0, 0.5, 0, 0, 0, 0, 0.85, 0.7, 0.8, 0]

def vprof(W, zb, zbelt, top, scale=1.0, tumble=0.85, zsill=None):
    W *= scale; kind, z, wt = top
    zbl = min(zbelt, z - 0.03) if kind != 'roof' else zbelt; H = zbl - zb
    pts = [(0, zb), (W * .84, zb), (W * .97, zb + .07), (W, zb + H * .45), (W, zb + H * .75), (W * .997, zb + H * .87), (W * .975, zbl)]
    if kind == 'roof': pts += [(W * tumble, zbl + .05), (wt * scale, z), (0, z + 0.03)]
    else: pts += [(W * .9, z - .012), (wt * scale, z), (0, z + 0.03)]
    return pts

def zone(z, accent=False):
    base = [UN, PI, PI, PI, AC if accent else PI, PI, PI]
    return base + {'hood': [PI, PI], 'screen': [TR, GL], 'side': [GL, PI], 'pillar': [TR, PI], 'rear': [PI, GL]}[z]

def build(name, secs, W, zb, zbelt, wheels, R, accent=False, tumble=0.85, sub=2):
    S = [(u, vprof(W, zb, zbelt, top, sc_, tumble), zone(z, accent and abs(u) < secs[0][0] - .2), CR) for (u, z, top, sc_) in secs]
    S.reverse()
    b = vehicle_body(name + "_Body", S, M, sub=sub)
    for (x, u) in wheels:
        for sx in (1, -1):
            c = cyl_obj("_arch", P(sx * (W + .05), u, R), R + .07, R + .07, 0.5, M['liner'], seg=48, rot=(0, math.pi / 2, 0), bev=0); c.modifiers.clear(); boolean(b, c)
    mod_bevel(b, 0.005, 2, 45); mod_wn(b); apply_all(b); smooth(b, 50)
    return b

def lamps(G, W, uf, ur, zf, zr, wf=0.24, wr=0.26, round_=False):
    for sx in (1, -1):
        x = sx * (W - wf * .7)
        if round_:
            box_obj("HeadBezel", P(x, uf - .01, zf), (wf * .7, .03, wf * .7), M['chrome'], bev=0.05, seg=4).parent = G
            box_obj("Head", P(x, uf, zf), (wf * .55, .02, wf * .55), M['head'], bev=0.045, seg=4).parent = G
        else:
            box_obj("HeadBezel", P(x, uf - .01, zf), (wf + .02, .03, .1), M['trim'], bev=0.012).parent = G
            box_obj("Head", P(x, uf, zf), (wf, .02, .075), M['head'], bev=0.012).parent = G
        box_obj("Ind", P(sx * (W - .04), uf - .03, zf - .01), (.05, .03, .05), M['amber'], bev=0.01).parent = G
        box_obj("Tail", P(sx * (W - wr * .6), ur, zr), (wr, .02, .09), M['tail'], bev=0.012).parent = G

def bumpers(G, W, uf, ur, z=0.42, h=0.13):
    for u, s in ((uf, 1), (ur, -1)):
        path = fillet_path([P(W * .98, u - s * .35, z), P(W * 1.0, u - s * .05, z), P(W * .9, u + s * .03, z), P(-W * .9, u + s * .03, z), P(-W * 1.0, u - s * .05, z), P(-W * .98, u - s * .35, z)], .12, 6)
        sweep("Bumper", path, rrect(.07, h, .03, 3), M['trim']).parent = G

def plates(G, uf, ur, zf=0.45, zr=0.62):
    for u, z in ((uf, zf), (ur, zr)):
        box_obj("Plate", P(0, u, z), (.3, .012, .15), M['plate'], bev=0.004).parent = G

def mirrors(G, W, u, z):
    for sx in (1, -1):
        box_obj("Mirror", P(sx * (W + .07), u, z), (.1, .08, .07), M['trim'], bev=0.02, seg=3).parent = G

def wheels4(G, W, wheels, R, Wd=0.2):
    for (x, u) in wheels:
        for sx in (1, -1): wheel_simple("Wheel", R, Wd, M, G, tuple(P(sx * x, u, R)), side=sx)

def handles(G, W, us, z):
    for sx in (1, -1):
        for u in us: box_obj("Handle", P(sx * (W + .002), u, z), (.02, .12, .02), M['chrome'], bev=0.008).parent = G

M['glow'] = mat("Glow", (0.15, 0.9, 1.0), 0.0, 0.3, emit=(0.15, 0.9, 1.0), estr=5)
M['vent'] = mat("Vent", (0.01, 0.01, 0.012), 0.3, 0.5)
def lightbar(G, W, u, z, wrap=0.25, h=0.03, m=None):
    s_ = 1 if u > 0 else -1
    path = fillet_path([P(W * 1.0, u - s_ * wrap, z + .01), P(W * .9, u, z), P(-W * .9, u, z), P(-W * 1.0, u - s_ * wrap, z + .01)], .12, 6)
    sweep("LightBar", path, rrect(.026, h, .01, 2), m or (M['head'] if u > 0 else M['tail'])).parent = G
def skirt(G, W, u, R, length=0.95):
    for sx in (1, -1):
        box_obj("Skirt", P(sx * (W + .03), u, R + .2), (.035, length, .4), M['paint'], bev=0.014, seg=3).parent = G
        box_obj("SkirtGlow", P(sx * (W + .05), u, R + .15), (.006, length * .7, .03), M['glow'], bev=0.003).parent = G
def strake(G, W, u0, u1, z):
    for sx in (1, -1): box_obj("Strake", P(sx * (W + .006), (u0 + u1) / 2, z), (.012, abs(u1 - u0), .012), M['glow'], bev=0.004).parent = G
ROOTS = []
# ------------------------------------------------------------------ 0: Mead saloon (long low wedge, skirted rear wheels)
G = empty("Veh_0"); ROOTS.append(G)
W, zb, zbelt = 0.86, 0.30, 0.86
secs = [(2.25, 'hood', ('deck', .52, .4), .8), (2.18, 'hood', ('deck', .6, .5), .9), (1.95, 'hood', ('deck', .7, .58), .98), (1.3, 'hood', ('deck', .8, .62), 1), (0.9, 'hood', ('deck', .86, .64), 1), (0.85, 'screen', ('deck', .865, .66), 1),
        (0.35, 'screen', ('roof', 1.18, .6), 1), (0.0, 'side', ('roof', 1.3, .58), 1), (-0.6, 'side', ('roof', 1.27, .58), 1), (-1.05, 'rear', ('roof', 1.08, .62), 1),
        (-1.4, 'hood', ('deck', .96, .64), 1), (-2.0, 'hood', ('deck', .95, .62), .99), (-2.18, 'hood', ('deck', .9, .56), .95), (-2.24, 'hood', ('deck', .84, .5), .9)]
WH = [(.74, 1.35), (.74, -1.33)]
b = build("Veh_0", secs, W, zb, zbelt, WH, .31, accent=True); b.parent = G
lightbar(G, .8, 2.235, .5); lightbar(G, .82, -2.245, .82, wrap=.18); skirt(G, W, -1.33, .31); strake(G, W, -1.2, 1.3, .78)
box_obj("Splitter", P(0, 2.16, .33), (1.5, .2, .03), M['trim'], bev=0.01).parent = G
box_obj("Intake", P(0, 2.2, .4), (1.0, .03, .06), M['vent'], bev=0.01).parent = G
for sx in (1, -1): box_obj("TailFin", P(sx * .6, -1.95, 1.02), (.02, .4, .12), M['paint'], bev=0.008).parent = G
plates(G, 2.24, -2.27, .4, .6); wheels4(G, W, WH, .31)
# ------------------------------------------------------------------ 1: delivery van (one box, a wall of glass, sensor pod)
G = empty("Veh_1"); ROOTS.append(G)
W, zb, zbelt = 0.94, 0.32, 0.98
secs = [(2.25, 'hood', ('deck', .78, .68), .92), (2.18, 'hood', ('deck', .9, .78), .97), (2.08, 'screen', ('deck', .96, .82), 1), (1.4, 'screen', ('roof', 1.86, .84), 1),
        (1.2, 'side', ('roof', 1.9, .84), 1), (0.6, 'pillar', ('roof', 1.9, .84), 1), (0.45, 'hood', ('roof', 1.9, .84), 1), (-1.95, 'hood', ('roof', 1.9, .84), 1),
        (-2.18, 'hood', ('deck', 1.86, .8), .99), (-2.25, 'hood', ('deck', 1.8, .74), .96)]
WH = [(.8, 1.42), (.8, -1.35)]
b = build("Veh_1", secs, W, zb, zbelt, WH, .3, tumble=.95); b.parent = G
lightbar(G, .88, 2.255, .7); lightbar(G, .9, -2.262, 1.7, wrap=.1)
skirt(G, W, -1.35, .3); skirt(G, W, 1.42, .3, .8); strake(G, W, -1.9, .4, 1.5); strake(G, W, -1.9, .4, .7)
box_obj("CargoPanel", P(.945, -.75, 1.2), (.012, 2.0, .7), M['accent'], bev=0.02).parent = G
box_obj("CargoPanelL", P(-.945, -.75, 1.2), (.012, 2.0, .7), M['accent'], bev=0.02).parent = G
box_obj("SensorPod", P(0, .9, 1.97), (.5, .3, .12), M['trim'], bev=0.04, seg=3).parent = G
box_obj("SensorEye", P(0, .74, 1.97), (.3, .01, .04), M['glow'], bev=0.006).parent = G
box_obj("RearDoorSeam", P(0, -2.262, 1.2), (.012, .01, 1.3), M['gap'], bev=0).parent = G
plates(G, 2.3, -2.31, .45, .55); wheels4(G, W, WH, .3)
# ------------------------------------------------------------------ 2: cab-over hauler with a banded tank and a beacon
G = empty("Veh_2"); ROOTS.append(G)
W, zb, zbelt = 0.93, 0.36, 1.08
secs = [(2.1, 'hood', ('deck', .9, .7), .94), (2.02, 'hood', ('deck', 1.02, .78), .98), (1.95, 'screen', ('deck', 1.08, .82), 1), (1.55, 'screen', ('roof', 1.92, .8), 1),
        (1.4, 'side', ('roof', 1.96, .8), 1), (0.85, 'side', ('roof', 1.96, .8), 1), (0.7, 'hood', ('deck', 1.92, .78), 1), (0.6, 'hood', ('deck', 1.84, .7), .96)]
WH = [(.8, 1.45), (.8, -1.25)]
b = build("Veh_2", secs, W, zb, zbelt, WH[:1], .32, tumble=.94); b.parent = G
box_obj("Chassis", P(0, -.75, .5), (1.2, 3.0, .18), M['under'], bev=0.02).parent = G
box_obj("BedFloor", P(0, -.8, .74), (1.86, 2.7, .08), M['trim'], bev=0.015).parent = G
tank = cyl_obj("Tank", P(0, -.8, 1.3), .7, .7, 2.4, M['chrome'], seg=40, rot=(math.pi / 2, 0, 0), bev=.08); tank.parent = G
for u in (-1.8, -.8, .2): cyl_obj("TankBand", P(0, u, 1.3), .715, .715, .08, M['accent'], seg=40, rot=(math.pi / 2, 0, 0), bev=.01).parent = G
for u in (-1.6, 0.0): box_obj("Saddle", P(0, u, .86), (1.5, .12, .2), M['trim'], bev=0.02).parent = G
box_obj("Hazard", P(0, -.8, 2.02), (.5, .5, .02), M['amber'], bev=0.01).parent = G
cyl_obj("Beacon", P(0, 1.1, 2.03), .07, .06, .1, M['amber'], seg=16).parent = G
lightbar(G, .86, 2.105, .58); lightbar(G, .86, -2.16, .7, wrap=.05)
box_obj("FrontBumper", P(0, 2.13, .45), (1.9, .12, .16), M['trim'], bev=0.03).parent = G
skirt(G, W, 1.45, .32, .8); strake(G, W, .7, 1.95, 1.0)
plates(G, 2.15, -2.17, .48, .62); wheels4(G, W, WH, .32, .22)
# ------------------------------------------------------------------ 3: bubble pod (nearly all canopy)
G = empty("Veh_3"); ROOTS.append(G)
W, zb, zbelt = 0.76, 0.26, 0.72
secs = [(1.5, 'hood', ('deck', .56, .4), .8), (1.42, 'hood', ('deck', .64, .5), .92), (1.15, 'hood', ('deck', .7, .55), 1), (0.95, 'screen', ('deck', .72, .58), 1),
        (0.45, 'screen', ('roof', 1.3, .52), 1), (0.0, 'side', ('roof', 1.42, .5), 1), (-0.6, 'rear', ('roof', 1.34, .5), 1), (-1.0, 'rear', ('roof', .98, .56), 1),
        (-1.3, 'hood', ('deck', .82, .56), .96), (-1.45, 'hood', ('deck', .74, .5), .9), (-1.5, 'hood', ('deck', .66, .42), .82)]
WH = [(.64, 1.0), (.64, -.98)]
b = build("Veh_3", secs, W, zb, zbelt, WH, .27, accent=False, tumble=.7); b.parent = G
lightbar(G, .66, 1.49, .52, wrap=.15); lightbar(G, .66, -1.495, .66, wrap=.12)
skirt(G, W, -.98, .27, .7); skirt(G, W, 1.0, .27, .7)
box_obj("RoofLight", P(0, -.1, 1.45), (.08, .3, .02), M['glow'], bev=0.006).parent = G
plates(G, 1.53, -1.53, .36, .5); wheels4(G, W, WH, .27, .17)
# ------------------------------------------------------------------ spinner: hover saloon, four thruster pods
G = empty("Spinner"); ROOTS.append(G)
W, zb, zbelt = 0.88, 0.28, 0.8
secs = [(2.5, 'hood', ('deck', .5, .38), .6), (2.35, 'hood', ('deck', .62, .5), .8), (1.9, 'hood', ('deck', .74, .58), .93), (1.2, 'hood', ('deck', .84, .64), 1), (1.05, 'screen', ('deck', .86, .66), 1),
        (0.55, 'screen', ('roof', 1.18, .6), 1), (0.0, 'side', ('roof', 1.3, .56), 1), (-0.8, 'rear', ('roof', 1.26, .56), 1), (-1.4, 'rear', ('roof', .98, .6), 1),
        (-1.7, 'hood', ('deck', .86, .62), 1), (-2.2, 'hood', ('deck', .78, .55), .9), (-2.45, 'hood', ('deck', .62, .42), .72)]
b = build("Spinner", secs, W, zb, zbelt, [], .3, accent=True, tumble=.75); b.parent = G
for sx in (1, -1):
    for u in (1.3, -1.25):
        pod = revolve("Pod", [(0.0, -.42), (.12, -.4), (.19, -.25), (.21, 0.0), (.19, .25), (.13, .38), (.0, .4)], M['paint'], seg=32, axis='Y'); pod.location = P(sx * 1.08, u, .4); pod.parent = G
        cyl_obj("PodGlow", P(sx * 1.08, u, .2), .15, .15, .02, M['thrust'], seg=32).parent = G
        box_obj("PodStrut", P(sx * .95, u, .48), (.3, .18, .06), M['trim'], bev=0.02).parent = G
        box_obj("PodLight", P(sx * 1.08, u + (.38 if u > 0 else -.38), .42), (.1, .02, .03), M['head'] if u > 0 else M['tail'], bev=0.006).parent = G
    fb = bmesh.new(); prof_ = [(-1.4, .82), (-2.3, .76), (-2.45, 1.32), (-2.1, 1.3)]
    a_ = [fb.verts.new(P(sx * .6 - .012, u_, z_)) for u_, z_ in prof_]; b_ = [fb.verts.new(P(sx * .6 + .012, u_, z_)) for u_, z_ in prof_]
    fb.faces.new(a_); fb.faces.new(list(reversed(b_)))
    for i in range(4): j = (i + 1) % 4; fb.faces.new((a_[i], a_[j], b_[j], b_[i]))
    bmesh.ops.recalc_face_normals(fb, faces=fb.faces); f_ = mesh_obj("Fin", fb, [M['paint']], G); mod_bevel(f_, 0.008, 2); mod_wn(f_)
    box_obj("FinLight", P(sx * .6, -2.38, 1.3), (.03, .1, .02), M['tail'], bev=0.005).parent = G
lightbar(G, .5, 2.49, .47, wrap=.3); lightbar(G, .66, -2.44, .62, wrap=.2); strake(G, W, -1.6, 1.8, .74)
box_obj("BellyGlow", P(0, 0, .27), (1.2, 3.4, .02), M['thrust'], bev=0.01).parent = G

# ------------------------------------------------------------------ export + lineup preview
path = os.path.join(ASSETS, "traffic.glb")
for o in sc.objects: o.select_set(False)
def sel(o):
    o.select_set(True)
    for c in o.children: sel(c)
for r in ROOTS: sel(r)
bpy.context.view_layer.objects.active = ROOTS[0]
bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_apply=True, export_yup=True, export_materials='EXPORT')
st = {r.name: stats(r) for r in ROOTS}
for i, r in enumerate(ROOTS): r.location = (-6 + i * 3.0, 0, 0); r.rotation_euler = (0, 0, math.radians(-30))
ROOTS[4].location.z = 0.9
cam = studio(sc, target=(0, 0, 0.8), samples=64)
R_DIR = os.path.join(ASSETS, "renders")
shot_at(sc, cam, os.path.join(R_DIR, "traffic_a.png"), (3, -13, 3.2), (0, 0, 0.8), 40)
shot_at(sc, cam, os.path.join(R_DIR, "traffic_b.png"), (-4, 12, 2.6), (0, 0, 0.8), 40)
out({"stats": st, "glb": os.path.getsize(path), "t": time.time() - T0})
