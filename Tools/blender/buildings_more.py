# Night Shift HD: second wave of facade modules (exec'd by buildings.py, same contract: 4.0 x 3.2, facade at y = 0,
# body to +Y no deeper than 0.3 (the core box starts behind that), details out toward -Y).
# The aim is range: informal add-ons, brutalist concrete, prefab panel blocks, late-century futurism, service floors.

def dq(M, m, pts):
    M.quad(m, pts); M.quad(m, pts[::-1])

def oct_ring(M, m, cx, cz, r, t=.09, d0=-.12, d1=.05):
    """octagonal frame (porthole) made of boxes"""
    for k in range(8):
        a = k * math.pi / 4
        x, z = cx + math.cos(a) * r, cz + math.sin(a) * r
        hw = r * math.tan(math.pi / 8) + .01
        if k % 2 == 0:
            if k in (0, 4): M.box(m, x - t / 2, d0, z - hw, x + t / 2, d1, z + hw)
            else: M.box(m, x - hw, d0, z - t / 2, x + hw, d1, z + t / 2)
        else:
            s = r * .72
            M.box(m, cx + math.copysign(s, math.cos(a)) - t * .7, d0, cz + math.copysign(s, math.sin(a)) - t * .7,
                  cx + math.copysign(s, math.cos(a)) + t * .7, d1, cz + math.copysign(s, math.sin(a)) + t * .7)

def rail(M, x0, x1, y, z0, h=1.05, step=.12, m='Metal'):
    M.box(m, x0, y - .025, z0 + h - .04, x1, y + .025, z0 + h)                     # handrail
    M.box(m, x0, y - .015, z0 + .08, x1, y + .015, z0 + .11)
    n = max(2, int((x1 - x0) / step))
    for i in range(n + 1): x = x0 + (x1 - x0) * i / n; M.box(m, x - .01, y - .01, z0, x + .01, y + .01, z0 + h)

def ac(M, x, z, y=-.02):
    """split AC unit on brackets"""
    M.box('Shutter', x - .42, y - .3, z, x + .42, y, z + .55); M.box('Grate', x - .3, y - .31, z + .08, x + .2, y - .3, z + .47)
    for xx in (x - .35, x + .35): M.box('Metal', xx - .02, y - .34, z - .05, xx + .02, y, z - .01)

def u_bay(M):        # projecting bay window box (late-century apartment)
    M.wall('Wall', W, FH, [(-1.3, .55, 1.3, 2.75)])
    d = -.75
    M.box('Trim', -1.45, d, .4, 1.45, 0, .55); M.box('Trim', -1.45, d, 2.75, 1.45, 0, 2.95)          # floor + roof of the box
    for x in (-1.45, 1.45): M.box('Frame', x - .06 * (x > 0), d, .55, x + .06 * (x < 0), d + .06, 2.75)
    M.box('Frame', -1.39, d, 1.55, 1.39, d + .05, 1.6)
    M.pane('Glass', -1.39, .6, 1.39, 2.7, d + .03)
    for x in (-1.39, 1.39):                                                                            # side panes
        M.quad('Glass', [(x, 0, .6), (x, d + .03, .6), (x, d + .03, 2.7), (x, 0, 2.7)], [(0, 0), (1, 0), (1, 1), (0, 1)]); M.quad('Glass', [(x, 0, 2.7), (x, d + .03, 2.7), (x, d + .03, .6), (x, 0, .6)], [(0, 1), (1, 1), (1, 0), (0, 0)])
    M.box('Metal', -1.5, d - .05, 2.95, 1.5, .02, 3.0)
module("U_bay", u_bay)

def u_balcony_box(M):   # deep enclosed balcony bolted onto the facade, half glazed in, laundry, a bulb
    h = (-.8, .05, .8, 2.35); M.wall('Wall', W, FH, [h]); window(M, *h, kind='slide', sill=False)
    d = -1.15
    M.box('Trim', -1.9, d, -.12, 1.9, 0, .05)                                                          # slab
    for x in (-1.9, 1.9): M.box('Wall', x - .1 * (x > 0), d, .05, x + .1 * (x < 0), 0, FH - .05)     # side cheeks
    M.box('Trim', -1.9, d, FH - .15, 1.9, 0, FH)
    M.box('Wall', -1.8, d, .05, 1.8, d + .1, .95)                                                     # solid parapet
    M.box('Frame', -1.8, d, 1.95, 1.8, d + .05, 2.0); M.pane('Glass', -1.8, 1.0, -.2, 1.95, d + .04)   # half the front glazed in later
    for x in (-1.0, -.2): M.box('Frame', x - .02, d, .95, x + .02, d + .05, 2.0)
    rail(M, -.2, 1.8, d + .03, .95, h=.25, step=.3)
    M.box('Metal', -1.7, d + .3, 2.55, 1.7, d + .32, 2.57)                                            # washing line
    for k, x in enumerate((-1.3, -.7, .2, .9, 1.4)): M.box('Cloth' if k % 2 else 'Shutter', x - .22, d + .3, 1.85 + .1 * (k % 2), x + .22, d + .32, 2.55)
    M.box('Lamp', -.08, -.2, 2.85, .08, -.08, 2.95)
module("U_balbox", u_balcony_box)

def u_cage(M):       # window with a welded security cage sticking out, plants and junk in it
    h = (-1.1, .8, 1.1, 2.5); M.wall('Wall', W, FH, [h]); window(M, *h, kind='slide')
    d = -.55; x0, x1, z0, z1 = -1.25, 1.25, .7, 2.65
    M.box('Metal', x0, d - .02, z0 - .03, x1, 0, z0 + .03)                                              # floor grid frame
    for i in range(12): x = x0 + (x1 - x0) * i / 11; M.box('Metal', x - .012, d - .012, z0, x + .012, d + .012, z1)
    for z in (z0 + .5, z1 - .02): M.box('Metal', x0, d - .015, z - .015, x1, d + .015, z + .015)
    for x in (x0, x1):
        for z in (z0 + .5, z1 - .02): M.box('Metal', x - .015, d, z - .015, x + .015, 0, z + .015)
    M.box('Metal', x0 - .03, d - .03, z1, x1 + .03, .02, z1 + .05)
    M.box('Wood', -1.15, d + .05, z0 + .03, -.2, d + .3, z0 + .25)                                      # planter
    M.box('Dark', .3, d + .05, z0 + .03, .75, d + .4, z0 + .42)                                         # crate
module("U_cage", u_cage)

def u_panel(M):      # prefab concrete panel block: joints, small square windows
    hs = [(-1.4, 1.0, -.3, 2.2), (.6, 1.2, 1.4, 2.2)]; M.wall('Wall', W, FH, hs)
    window(M, *hs[0], kind='fixed', depth=.1); window(M, *hs[1], kind='slide', depth=.1)
    M.box('Dark', -W / 2, -.005, FH - .03, W / 2, .0, FH)                                             # horizontal joint
    M.box('Dark', W / 2 - .03, -.005, 0, W / 2, 0, FH)                                                 # vertical joint
    for x in (-1.75, .2): M.box('Trim', x, -.04, .2, x + .02, 0, FH - .2)                              # cast grooves
module("U_panel", u_panel)

def u_egg(M):        # brutalist egg-crate: deep concrete fins and slabs in front of a glass wall
    M.box('Wall', -W / 2, .1, 0, W / 2, T, FH)
    window(M, -W / 2 + .1, .3, W / 2 - .1, FH - .1, kind='grid', depth=.05, sill=False)
    for x in (-W / 2, 0, W / 2): M.box('Wall', x - .14, -.85, 0, x + .14, .1, FH)
    M.box('Wall', -W / 2, -.85, FH - .22, W / 2, .1, FH); M.box('Wall', -W / 2, -.85, 0, W / 2, .1, .3)
module("U_egg", u_egg)

def u_port(M):       # portholes: two octagonal windows in a smooth wall (futurist housing)
    M.wall('Wall', W, FH, [(-1.6, .9, -.4, 2.1), (.4, .9, 1.6, 2.1)])
    r = .6; k = r * math.tan(math.pi / 8)
    for cx in (-1.0, 1.0):
        cz = 1.5
        oc = [(cx + r, cz - k), (cx + r, cz + k), (cx + k, cz + r), (cx - k, cz + r), (cx - r, cz + k), (cx - r, cz - k), (cx - k, cz - r), (cx + k, cz - r)]
        y = .14
        M.quad('Glass', [(x, y, z) for x, z in oc][::-1], [((x - cx + r) / (2 * r), (z - cz + r) / (2 * r)) for x, z in oc][::-1])
        for (x0, z0), (sx, sz) in (((cx + r, cz - r), (-1, 1)), ((cx + r, cz + r), (-1, -1)), ((cx - r, cz + r), (1, -1)), ((cx - r, cz - r), (1, 1))):
            tri = [(x0, 0, z0), (x0 + sx * (r - k), 0, z0), (x0, 0, z0 + sz * (r - k))]
            M.quad('Wall', tri); M.quad('Wall', tri[::-1])
        for i in range(8):                                                                 # metal ring, one bar per edge
            (x1, z1), (x2, z2) = oc[i], oc[(i + 1) % 8]
            mx, mz = (x1 + x2) / 2, (z1 + z2) / 2; L = math.hypot(x2 - x1, z2 - z1) / 2 + .04
            ux, uz = (x2 - x1) / (2 * L - .08 + 1e-9), (z2 - z1) / (2 * L - .08 + 1e-9); nx, nz = -uz * .05, ux * .05
            pts = [(mx - ux * L - nx, mz - uz * L - nz), (mx + ux * L - nx, mz + uz * L - nz), (mx + ux * L + nx, mz + uz * L + nz), (mx - ux * L + nx, mz - uz * L + nz)]
            M.quad('Metal', [(x, -.1, z) for x, z in pts][::-1]); M.quad('Metal', [(x, -.1, z) for x, z in pts])
    M.box('Lamp', -W / 2, -.06, .55, W / 2, -.02, .58)                                     # LED strip under the windows
module("U_port", u_port)

def u_fins(M):       # angled aluminium sun fins over full-height glass (corporate, 2030s)
    M.box('Wall', -W / 2, .1, 0, W / 2, T, FH)
    window(M, -W / 2 + .05, .05, W / 2 - .05, FH - .05, kind='fixed', depth=.05, sill=False, frame='Metal')
    for k in range(8):
        x = -W / 2 + .25 + k * .5
        dq(M, 'Metal', [(x - .2, -.55, 0), (x + .05, 0, 0), (x + .05, 0, FH), (x - .2, -.55, FH)])
    M.box('Metal', -W / 2, -.6, FH - .08, W / 2, .05, FH)
module("U_fins", u_fins)

def u_louvre(M):     # deep horizontal brise-soleil bands
    M.box('Wall', -W / 2, .1, 0, W / 2, T, FH)
    window(M, -W / 2 + .05, .4, W / 2 - .05, FH - .3, kind='grid', depth=.05, sill=False)
    for k in range(5): z = .9 + k * .45; M.box('Metal', -W / 2, -.7, z, W / 2, -.1, z + .06)
    M.box('Wall', -W / 2, -.75, 0, W / 2, .1, .4)
    for x in (-W / 2 + .05, W / 2 - .05): M.box('Metal', x - .04, -.72, .4, x + .04, -.1, FH)
module("U_louvre", u_louvre)

def u_shuttered(M):  # window behind a part-closed roller shutter, an AC unit, cables
    h = (-1.3, .8, 1.3, 2.5); M.wall('Wall', W, FH, [h]); window(M, *h, kind='slide')
    M.box('Shutter', -1.3, -.02, 1.6, 1.3, .06, 2.5)
    M.box('Metal', -1.35, -.15, 2.5, 1.35, .05, 2.75)
    ac(M, 1.5, .1, y=-.02)
    M.box('Dark', -1.7, -.06, .3, -1.6, -.04, FH)                                                       # cable riser
module("U_shut", u_shuttered)

def u_pipes(M):      # service floor: a chase of pipes and conduit, junction boxes, one small window
    h = (.6, 1.3, 1.5, 2.3); M.wall('Wall', W, FH, [h]); window(M, *h, kind='fixed', bars=True)
    for k, (x, r) in enumerate(((-1.75, .09), (-1.5, .06), (-1.3, .11), (-1.05, .04), (-.9, .04))):
        M.box('Metal' if k % 2 == 0 else 'Frame', x - r, -.05 - 2 * r, 0, x + r, -.05, FH)
    for z in (.6, 1.9): M.box('Metal', -1.9, -.32, z, -.8, -.03, z + .06)
    M.box('Frame', -.6, -.18, 1.4, .1, -.02, 2.1); M.box('Lamp', -.55, -.19, 1.95, -.45, -.18, 2.0)  # electrical panel + pilot light
    for z in (.4, .8): M.box('Metal', -.8, -.06, z, 2.0, -.02, z + .03)                                # conduits along
module("U_pipes", u_pipes)

def u_shack(M):      # informal corrugated add-on room hung off the facade on steel struts
    M.wall('Wall', W, FH, [])
    d = -1.35; x0, x1 = -1.7, 1.5
    M.box('Metal', x0, d, .25, x1, 0, .35)                                                            # floor frame
    M.box('Shutter', x0, d, .35, x1, d + .04, 2.55)                                                   # front sheet
    for x in (x0, x1 - .04): M.box('Shutter', x, d, .35, x + .04, 0, 2.55)
    for i in range(int((x1 - x0) / .09)): x = x0 + i * .09; M.box('Shutter', x, d - .025, .35, x + .035, d, 2.55)   # corrugation
    M.box('Metal', x0 - .1, d - .15, 2.55, x1 + .1, .05, 2.65)                                        # overhanging roof sheet
    M.pane('Glass', -.6, 1.2, .5, 2.0, d - .03); M.box('Frame', -.65, d - .06, 1.15, .55, d - .02, 1.2); M.box('Frame', -.65, d - .06, 2.0, .55, d - .02, 2.05)
    for x in (x0 + .1, x1 - .1):                                                                       # diagonal struts back to the wall
        for t in range(10):
            a = t / 10; M.box('Metal', x - .03, d * (1 - a) - .03, .25 - a * 1.1 - .03, x + .03, d * (1 - a) + .03, .25 - a * 1.1 + .03)
    M.box('Lamp', -1.2, d - .12, 2.35, -1.05, d - .05, 2.45)
    ac(M, .9, 2.68, y=-.2)
module("U_shack", u_shack)

def u_screenwall(M):  # blank wall carrying a big lit ad panel (glass slot shows a lit tile)
    M.wall('Wall', W, FH, [])
    M.box('Metal', -1.85, -.22, .25, 1.85, -.02, 3.0)
    M.pane('Glass', -1.75, .35, 1.75, 2.9, -.23)
    for x in (-1.0, 1.0): M.box('Metal', x - .03, -.4, 3.0, x + .03, -.05, 3.15); M.box('Lamp', x - .08, -.45, 3.1, x + .08, -.35, 3.16)
module("U_screen", u_screenwall)

def u_garden(M):      # balcony overgrown into a hanging garden: deep planters, timber screen
    h = (-1.2, .05, 1.2, 2.4); M.wall('Wall', W, FH, [h]); window(M, *h, kind='slide', sill=False)
    d = -.9
    M.box('Trim', -W / 2, d, -.1, W / 2, 0, .05)
    M.box('Wood', -W / 2, d, .05, W / 2, d + .35, .7)                                                 # planter trough
    M.box('Dark', -W / 2 + .05, d + .05, .6, W / 2 - .05, d + .3, .68)                                # soil
    for k in range(14): x = -W / 2 + .14 + k * .28; M.box('Wood', x - .03, d + .05, .7, x + .03, d + .09, FH - .2)   # timber screen
    M.box('Wood', -W / 2, d, FH - .2, W / 2, d + .1, FH - .1)
module("U_garden", u_garden)

def u_tech(M):        # late-futurist chamfered window pod with LED reveal
    h = (-1.5, .7, 1.5, 2.6); M.wall('Wall', W, FH, [h])
    window(M, *h, kind='fixed', depth=.05, sill=False, frame='Metal')
    d = -.5
    dq(M, 'Trim', [(-1.7, d, .55), (1.7, d, .55), (1.5, 0, .7), (-1.5, 0, .7)])                     # chamfered hood, all four sides
    dq(M, 'Trim', [(-1.5, 0, 2.6), (1.5, 0, 2.6), (1.7, d, 2.75), (-1.7, d, 2.75)])
    dq(M, 'Trim', [(-1.7, d, 2.75), (-1.7, d, .55), (-1.5, 0, .7), (-1.5, 0, 2.6)])
    dq(M, 'Trim', [(1.7, d, .55), (1.7, d, 2.75), (1.5, 0, 2.6), (1.5, 0, .7)])
    M.box('Trim', -1.75, d - .02, .5, 1.75, d + .04, .58); M.box('Trim', -1.75, d - .02, 2.72, 1.75, d + .04, 2.8)
    M.box('Lamp', -1.55, d + .02, .58, 1.55, d + .06, .61)                                            # LED reveal
    M.box('Metal', -W / 2, -.04, 0, W / 2, 0, .12)
module("U_tech", u_tech)

# ---------------------------------------------------------------- ground floors, second wave (4.0 x 4.4, fascia band 3.4..4.2)
def g_vend(M):        # a bay of vending machines under a canopy: drinks, cigarettes, capsule toys
    fascia(M, sign=False); M.wall('Wall', W, 3.4, [])
    for k, x in enumerate((-1.45, -.5, .45, 1.4)):
        M.box('Metal', x - .45, -.85, 0, x + .45, -.02, 1.95)                              # cabinet
        M.pane('ShopGlass', x - .38, .55, x + .38, 1.8, -.86)                              # lit display window
        M.box('Lamp', x - .38, -.87, 1.82, x + .38, -.84, 1.9)                             # header light
        M.box('Dark', x - .2, -.88, .2, x + .2, -.85, .42)                                 # pickup slot
    M.box('Metal', -2.0, -1.1, 2.4, 2.0, .05, 2.5); M.box('Lamp', -1.9, -1.08, 2.36, 1.9, -1.0, 2.4)   # canopy + strip
module("G_vend", g_vend)

def g_kiosk(M):       # open-fronted stall: counter, goods hung from the lintel, a bare bulb
    fascia(M); M.box('Wall', -W / 2, 0, 0, -W / 2 + .25, T, 3.4); M.box('Wall', W / 2 - .25, 0, 0, W / 2, T, 3.4)
    M.box('Dark', -1.75, .2, 0, 1.75, .3, 3.4)                                              # dark interior back
    M.pane('ShopGlass', -1.7, .9, 1.7, 3.1, .18)                                           # shelves of stock
    M.box('Wood', -1.75, -.55, 0, 1.75, .1, 1.0); M.box('Metal', -1.8, -.6, 1.0, 1.8, .1, 1.05)   # counter
    for k in range(9): x = -1.6 + k * .4; M.box('Cloth' if k % 3 else 'Shutter', x - .12, -.3, 2.4 - (k % 2) * .25, x + .12, -.25, 3.2)
    M.box('Metal', -1.9, -.32, 3.2, 1.9, -.28, 3.24); M.box('Lamp', -.08, -.4, 2.85, .08, -.25, 3.0)
    M.box('Awning', -2.0, -1.3, 3.25, 2.0, -.05, 3.32)
module("G_kiosk", g_kiosk)

def g_garage(M):      # workshop: wide roller door half up, a lit pit inside, tyres stacked
    fascia(M); M.box('Wall', -W / 2, 0, 0, -W / 2 + .15, T, 3.4); M.box('Wall', W / 2 - .15, 0, 0, W / 2, T, 3.4)
    M.box('Shutter', -1.85, .05, 1.5, 1.85, .1, 3.0); M.box('Metal', -1.9, -.2, 3.0, 1.9, .05, 3.4)
    M.pane('ShopGlass', -1.85, 0, 1.85, 1.5, .28)
    for k in range(4): M.box('Dark', 1.2, -.6 + 0, k * .22, 1.75, -.05, k * .22 + .2)      # tyre stack
    M.box('Lamp', -1.5, .0, 1.42, 1.5, .04, 1.48)
    for x in (-1.95, 1.95): M.box('Fascia', x - .05, -.08, 0, x + .05, .0, 1.2)           # hazard posts
module("G_garage", g_garage)

def g_cafe(M):        # corner café: full-height glass in a thin black frame, LED edge, stools at a counter inside the glass
    fascia(M); M.box('Wall', -W / 2, 0, 0, -W / 2 + .1, T, 3.4); M.box('Wall', W / 2 - .1, 0, 0, W / 2, T, 3.4)
    window(M, -W / 2 + .1, .05, W / 2 - .1, 3.35, kind='fixed', depth=.03, sill=False, frame='Frame')
    M.box('Lamp', -W / 2 + .1, -.02, 3.36, W / 2 - .1, .02, 3.4)
    M.box('Wood', -1.8, .2, 1.05, 1.8, .45, 1.1)                                           # counter behind glass
    for x in (-1.3, -.4, .5, 1.4): M.box('Metal', x - .03, .25, 0, x + .03, .31, .75); M.box('Dark', x - .17, .12, .75, x + .17, .44, .8)
module("G_cafe", g_cafe)

def g_stair(M):       # a narrow lit stairway up to the floors above, buzzer panel, light box sign
    fascia(M, sign=False); h = (-.6, 0, .6, 2.6); M.wall('Wall', W, 3.4, [h])
    for k in range(8): M.box('Trim', -.6, .3 + k * .25, k * .3, .6, .55 + k * .25, k * .3 + .3)   # steps going in
    M.box('Lamp', -.4, .1, 2.45, .4, .2, 2.55)
    M.box('Metal', .85, -.05, 1.2, 1.2, .0, 1.9)
    for k in range(8): M.box('Lamp' if k % 3 == 0 else 'Dark', .9, -.06, 1.25 + k * .08, 1.15, -.05, 1.3 + k * .08)
    M.box('Metal', -1.85, -.35, 1.4, -.95, -.05, 3.2); M.pane('Glass', -1.8, 1.45, -1.0, 3.15, -.36)   # tall light-box sign
module("G_stair", g_stair)
