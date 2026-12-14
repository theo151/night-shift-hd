# Night Shift HD: modular building kit. Every module: width along X (centred), facade plane at y = 0, wall body
# going INTO the building (+Y, 0.3 m), details sticking OUT toward -Y, height along Z from 0.
# Material slot names are a contract with the game, which swaps them per building (Wall = tile/render/brick/...).
# UVs are world-scale (1 unit = 1 m) projected on the dominant axis; glass panes get 0..1 UVs for interior atlases.
import bpy, bmesh, math, os, time, json
from mathutils import Vector, Matrix
A = os.environ.get("NS_ASSETS") or os.path.join(os.path.expanduser("~"), "Claude", "NightShift-assets")
exec(open(os.path.join(A, "nslib.py")).read())
exec(open(os.path.join(A, "nsm.py")).read())
T0 = time.time(); sc = reset()
MN = ['Wall', 'Trim', 'Frame', 'Glass', 'Metal', 'Shutter', 'ShopGlass', 'Fascia', 'Wood', 'Cloth', 'Lamp', 'Dark', 'Awning', 'Grate']
COL = {'Wall': (.6, .6, .6), 'Trim': (.45, .44, .42), 'Frame': (.12, .12, .13), 'Glass': (.02, .02, .025), 'Metal': (.08, .08, .09), 'Shutter': (.4, .4, .42),
       'ShopGlass': (.03, .03, .03), 'Fascia': (.1, .1, .1), 'Wood': (.25, .15, .08), 'Cloth': (.5, .08, .06), 'Lamp': (1, .8, .5), 'Dark': (.02, .02, .02), 'Awning': (.6, .6, .6), 'Grate': (.1, .1, .1)}
MAT = {n: mat(n, COL[n], .9 if n in ('Frame', 'Metal', 'Grate') else 0, .35 if n in ('Frame', 'Metal') else (.05 if 'Glass' in n else .8),
              emit=COL[n] if n == 'Lamp' else None, estr=6 if n == 'Lamp' else 0) for n in MN}
FH = 3.2; GH = 4.4; T = .3
class Mod:
    """accumulates boxes/quads per material, builds one object with material slots"""
    def __init__(s, name): s.name = name; s.bm = bmesh.new(); s.uvl = s.bm.loops.layers.uv.new('UVMap'); s.glass = []
    def mi(s, m): return MN.index(m)
    def box(s, m, x0, y0, z0, x1, y1, z1):
        c = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); sz = (abs(x1 - x0), abs(y1 - y0), abs(z1 - z0))
        if min(sz) <= 1e-5: return
        bm_box(s.bm, c, sz, s.mi(m))
    def quad(s, m, pts, uv=None):
        vs = [s.bm.verts.new(p) for p in pts]; f = s.bm.faces.new(vs); f.material_index = s.mi(m)
        if uv:
            for l, t in zip(f.loops, uv): l[s.uvl].uv = t
            f.tag = True
        return f
    def pane(s, m, x0, z0, x1, z1, y):
        """a glass pane facing -Y with 0..1 UVs"""
        return s.quad(m, [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], [(0, 0), (1, 0), (1, 1), (0, 1)])
    def wall(s, m, W, H, holes, t=T, y0=0.0):
        """wall slab x in [-W/2, W/2], z in [0, H], y in [y0, y0 + t] minus rectangular holes, with reveals"""
        xs = sorted({-W / 2, W / 2} | {h[0] for h in holes} | {h[2] for h in holes})
        for a, b in zip(xs, xs[1:]):
            mid = (a + b) / 2; zs = [0.0]
            cut = sorted([h for h in holes if h[0] < mid < h[2]], key=lambda h: h[1])
            z = 0.0
            for h in cut:
                s.box(m, a, y0, z, b, y0 + t, h[1]); z = h[3]
            s.box(m, a, y0, z, b, y0 + t, H)
    def finish(s, parent=None):
        bm = s.bm
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        for f in bm.faces:
            if f.tag: continue
            n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
            for l in f.loops:
                p = l.vert.co
                l[s.uvl].uv = (p.y, p.z) if ax == 0 else ((p.x, p.z) if ax == 1 else (p.x, p.y))
        me = bpy.data.meshes.new(s.name); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new(s.name, me); link(ob, parent)
        for n in MN: me.materials.append(MAT[n])
        # drop unused slots so the export stays lean
        used = {p.material_index for p in me.polygons}
        for p in me.polygons: pass
        for poly in me.polygons: poly.use_smooth = False
        return ob

def window(M, x0, z0, x1, z1, kind='slide', depth=.12, sill=True, bars=False, frame='Frame'):
    """window set into an opening: reveal depth, aluminium frame, panes, sill"""
    y = depth; fw = .045
    M.box(frame, x0, y, z0, x1, y + .05, z0 + fw); M.box(frame, x0, y, z1 - fw, x1, y + .05, z1)
    M.box(frame, x0, y, z0, x0 + fw, y + .05, z1); M.box(frame, x1 - fw, y, z0, x1, y + .05, z1)
    if kind == 'slide':
        xm = (x0 + x1) / 2
        M.box(frame, xm - .03, y - .01, z0, xm + .015, y + .06, z1)
        M.pane('Glass', x0 + fw, z0 + fw, xm, z1 - fw, y + .025)
        M.pane('Glass', xm, z0 + fw, x1 - fw, z1 - fw, y + .035)
    elif kind == 'grid':
        nx = max(1, round((x1 - x0) / .6)); nz = max(1, round((z1 - z0) / .7))
        for i in range(1, nx): xx = x0 + (x1 - x0) * i / nx; M.box(frame, xx - .02, y - .005, z0, xx + .02, y + .05, z1)
        for j in range(1, nz): zz = z0 + (z1 - z0) * j / nz; M.box(frame, x0, y - .005, zz - .02, x1, y + .05, zz + .02)
        M.pane('Glass', x0 + fw, z0 + fw, x1 - fw, z1 - fw, y + .03)
    else:
        M.pane('Glass', x0 + fw, z0 + fw, x1 - fw, z1 - fw, y + .03)
    if sill: M.box('Trim', x0 - .06, -.07, z0 - .05, x1 + .06, y, z0)
    if bars:
        n = max(2, int((x1 - x0) / .14))
        for i in range(1, n): xx = x0 + (x1 - x0) * i / n; M.box('Metal', xx - .008, -.05, z0, xx + .008, -.035, z1)
        for zz in (z0 + .1, z1 - .1): M.box('Metal', x0, -.06, zz - .01, x1, -.03, zz + .01)

ROOT = empty("Buildings"); OUT = []
def module(name, fn):
    M = Mod(name); fn(M); ob = M.finish(ROOT); OUT.append(ob); return ob
W = 4.0
# --- upper floors (4.0 x 3.2)
module("U_plain", lambda M: M.wall('Wall', W, FH, []))
def u_win1(M):
    h = (-1.2, .9, 1.2, 2.5); M.wall('Wall', W, FH, [h]); window(M, *h)
module("U_win1", u_win1)
def u_win2(M):
    hs = [(-1.55, .95, -.45, 2.45), (.45, .95, 1.55, 2.45)]; M.wall('Wall', W, FH, hs)
    for h in hs: window(M, *h, kind='fixed')
module("U_win2", u_win2)
def u_door(M):   # french door onto a balcony (balconies are kit pieces placed by the game)
    h = (-.85, .05, .85, 2.35); M.wall('Wall', W, FH, [h]); window(M, *h, kind='slide', sill=False)
    M.box('Trim', -1.0, -.03, 2.35, 1.0, T, 2.48)
module("U_door", u_door)
def u_office(M):   # curtain wall bay: spandrel + full-height glazing with mullions
    M.box('Wall', -W / 2, .05, 0, W / 2, T, FH)          # backing
    M.box('Metal', -W / 2, -.02, 0, W / 2, .1, .85)      # spandrel panel
    window(M, -W / 2 + .02, .85, W / 2 - .02, FH - .05, kind='grid', depth=.02, sill=False, frame='Metal')
    for x in (-W / 2, W / 2): M.box('Metal', x - .05, -.12, 0, x + .05, .1, FH)   # vertical fins
    M.box('Metal', -W / 2, -.06, FH - .05, W / 2, .1, FH)
module("U_office", u_office)
def u_brick(M):   # old block: tall window with stone lintel, sill and bars
    h = (-.65, .75, .65, 2.55); M.wall('Wall', W, FH, [h]); window(M, *h, kind='grid', bars=True)
    M.box('Trim', -.85, -.06, 2.55, .85, T, 2.78)
    h2 = (1.15, 1.2, 1.75, 2.2)
module("U_brick", u_brick)
def u_vent(M):    # service bay: louvre, small window, pipes
    hs = [(-1.6, 1.4, -.6, 2.4), (.4, 1.0, 1.3, 2.4)]; M.wall('Wall', W, FH, hs)
    window(M, *hs[1], kind='fixed', sill=True)
    for k in range(9): z = 1.45 + k * .11; M.box('Metal', -1.6, .02, z, -.6, .08, z + .05)
    M.box('Dark', -1.6, .2, 1.4, -.6, .25, 2.4)
    for x in (-1.85, -1.75): M.box('Metal', x - .03, -.1, 0, x + .03, -.04, FH)
module("U_vent", u_vent)
def u_strip(M):   # ribbon window (mid-century office block)
    h = (-W / 2, 1.0, W / 2, 2.4); M.box('Wall', -W / 2, 0, 0, W / 2, T, 1.0); M.box('Wall', -W / 2, 0, 2.4, W / 2, T, FH)
    window(M, *h, kind='grid', sill=False); M.box('Trim', -W / 2, -.1, .92, W / 2, .05, 1.0)
module("U_strip", u_strip)
# --- floor bands, corners, crowns
module("Band", lambda M: (M.box('Trim', -W / 2, -.14, -.12, W / 2, .05, .2), M.box('Trim', -W / 2, -.18, .14, W / 2, -.12, .2)))
module("Pilaster", lambda M: (M.box('Trim', -.3, -.16, 0, .3, .05, FH)))
def cornice(M):
    M.box('Trim', -W / 2, -.1, 0, W / 2, .1, .3); M.box('Trim', -W / 2, -.25, .3, W / 2, .1, .45); M.box('Trim', -W / 2, -.42, .45, W / 2, .1, .7)
    for k in range(10): x = -W / 2 + .2 + k * .4; M.box('Trim', x - .06, -.3, .2, x + .06, -.1, .3)
module("Cornice", cornice)
def parapet(M):
    M.box('Wall', -W / 2, 0, 0, W / 2, .25, 1.05); M.box('Trim', -W / 2, -.05, 1.05, W / 2, .3, 1.15)
module("Parapet", parapet)
# --- ground floor (4.0 x 4.4): fascia band 3.4..4.2 carries the shop sign
def fascia(M, sign=True):
    M.box('Wall', -W / 2, 0, 3.4, W / 2, T, GH)
    if sign: M.box('Fascia', -W / 2 + .1, -.12, 3.45, W / 2 - .1, 0, 4.15)
    M.box('Trim', -W / 2, -.2, 4.15, W / 2, .05, 4.3)
def g_shop(M):
    fascia(M); M.box('Wall', -W / 2, 0, 0, -W / 2 + .2, T, 3.4); M.box('Wall', W / 2 - .2, 0, 0, W / 2, T, 3.4)
    M.box('Metal', -W / 2 + .2, .02, 0, W / 2 - .2, .12, .35)                         # kick plate
    window(M, -W / 2 + .2, .35, W / 2 - .2, 3.35, kind='fixed', depth=.08, sill=False, frame='Metal')
    for x in (-.6, .6): M.box('Metal', x - .03, .07, .35, x + .03, .14, 3.35)
    # swap the generic glass for the shop interior material
module("G_shop", g_shop)
def g_shutter(M):
    fascia(M); M.box('Wall', -W / 2, 0, 0, -W / 2 + .2, T, 3.4); M.box('Wall', W / 2 - .2, 0, 0, W / 2, T, 3.4)
    M.box('Shutter', -W / 2 + .2, .05, 0, W / 2 - .2, .1, 3.0)
    M.box('Metal', -W / 2 + .15, -.2, 3.0, W / 2 - .15, .05, 3.4)                      # roller box
    for x in (-W / 2 + .2, W / 2 - .2): M.box('Metal', x - .04, 0, 0, x + .04, .12, 3.0)
    M.box('Metal', -.15, .0, .25, .15, .05, .3)                                         # handle
module("G_shutter", g_shutter)
def g_halfshutter(M):   # shutter half up over a lit shop
    fascia(M); M.box('Wall', -W / 2, 0, 0, -W / 2 + .2, T, 3.4); M.box('Wall', W / 2 - .2, 0, 0, W / 2, T, 3.4)
    M.box('Shutter', -W / 2 + .2, .02, 1.9, W / 2 - .2, .07, 3.0)
    M.box('Metal', -W / 2 + .15, -.2, 3.0, W / 2 - .15, .05, 3.4)
    M.pane('ShopGlass', -W / 2 + .2, 0, W / 2 - .2, 1.9, .3)
    M.box('Metal', -W / 2 + .2, .0, 1.85, W / 2 - .2, .08, 1.95)
module("G_halfshutter", g_halfshutter)
def g_door(M):
    fascia(M, sign=False); h = (-.7, 0, .7, 2.4)
    M.wall('Wall', W, 3.4, [h])
    M.box('Dark', -.7, .25, 0, .7, .3, 2.4); M.box('Frame', -.65, .2, .05, .65, .24, 2.35)
    M.pane('Glass', -.55, 1.2, .55, 2.2, .19)
    M.box('Trim', -.9, -.6, 2.5, .9, .05, 2.6)                                          # canopy
    M.box('Lamp', -.12, -.35, 2.42, .12, -.2, 2.5)
    M.box('Metal', 1.1, -.04, 1.2, 1.5, .0, 1.7)                                        # mail/intercom panel
    for k in range(6): M.box('Dark', 1.14 + (k % 2) * .18, -.05, 1.25 + (k // 2) * .14, 1.28 + (k % 2) * .18, -.035, 1.35 + (k // 2) * .14)
module("G_door", g_door)
def g_noren(M):   # izakaya / ramen front: timber slats, sliding door, noren, lantern hooks
    fascia(M); M.box('Wood', -W / 2, -.02, 0, W / 2, T, 3.4)
    M.box('Dark', -1.0, .1, 0, 1.0, .3, 2.3)
    for k in range(9): x = -.95 + k * .2375; M.box('Wood', x - .02, .05, 0, x + .02, .1, 2.3)
    M.pane('ShopGlass', -.95, .9, .95, 2.2, .12)
    for k in range(-10, 11):
        if abs(k * .18) > 1.0: M.box('Wood', k * .18 - .03, -.06, .1, k * .18 + .03, 0, 3.3)
    M.box('Wood', -1.1, -.25, 2.3, 1.1, -.05, 2.38)
    for k in range(4): x = -.84 + k * .56; M.box('Cloth', x - .27, -.22, 1.65, x + .27, -.205, 2.3)
module("G_noren", g_noren)
def g_wall(M):
    fascia(M, sign=False); M.wall('Wall', W, 3.4, [])
    M.box('Trim', -W / 2, -.04, 0, W / 2, .05, .45)
module("G_wall", g_wall)
exec(open(os.path.join(os.environ.get('NS_TOOLS') or os.path.dirname(os.path.abspath(__file__)), 'buildings_more.py'), encoding='utf8').read())
# --- street pieces (in the street's own frame: X along the kerb, -Y toward the road)
def kerb(M):   # 4 m of kerb + gutter
    M.box('Trim', -2, -.18, 0, 2, .0, .16); M.box('Dark', -2, -.5, -.02, 2, -.18, 0.0)
module("S_kerb", kerb)
print("modules", len(OUT))
# ---------------------------------------------------------------- export + preview
w = Writer()
for ob in OUT: w.add_tree(ob)
info = w.save(os.path.join(A, "nsm", "buildings.nsm"))
# preview: a small street of modules
for i, ob in enumerate(OUT): ob.location = ((i % 8) * 4.6 - 16, 0, (i // 8) * 5)
cam = studio(sc, target=(0, 0, 4), samples=48, floor=False)
shot_at(sc, cam, os.path.join(A, "renders", "bld_a.png"), (2, -26, 9), (0, 0, 5.5), 35)
out({"info": info, "t": time.time() - T0})
# BLDMARK1
