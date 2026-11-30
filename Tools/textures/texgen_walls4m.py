# Night Shift material library: tileable PBR texture sets for the photoreal city.
# Every noise is FFT-filtered (so it wraps perfectly), every cell pattern uses wrapped distances.
# Output per set: <name>_a.jpg (albedo with baked cavity AO) and <name>_n.jpg (R,G = normal xy, B = roughness).
import numpy as np, os, sys
from PIL import Image
N = 2048; OUT = sys.argv[1] if len(sys.argv) > 1 else 'public/tex'
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)
yy, xx = np.mgrid[0:N, 0:N] / N

def fnoise(beta=2.0, lo=1, hi=None, sx=1.0, sy=1.0, seed=None):
    """periodic fractal noise with a 1/f^beta spectrum between frequencies lo..hi; sx/sy stretch (anisotropy)"""
    r = np.random.default_rng(seed if seed is not None else rng.integers(1e9))
    w = r.standard_normal((N, N))
    F = np.fft.fft2(w); fx = np.fft.fftfreq(N) * N; fy = np.fft.fftfreq(N) * N
    FX, FY = np.meshgrid(fx * sx, fy * sy); f = np.sqrt(FX ** 2 + FY ** 2); f[0, 0] = 1
    amp = f ** (-beta / 2); amp[f < lo] = 0
    if hi: amp *= np.exp(-(f / hi) ** 2)
    n = np.real(np.fft.ifft2(F * amp)); n -= n.mean(); n /= (n.std() + 1e-9)
    return n
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def worley(cells, seed=1, jitter=1.0):
    """wrapped Worley: returns (F1, F2) distances in cell units"""
    r = np.random.default_rng(seed); pts = (np.arange(cells)[:, None, None] * 0)
    P = r.random((cells, cells, 2)) * jitter + (1 - jitter) * .5
    gx, gy = xx * cells, yy * cells; ix, iy = np.floor(gx).astype(int), np.floor(gy).astype(int)
    F1 = np.full((N, N), 9.0); F2 = np.full((N, N), 9.0)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            cx, cy = ix + dx, iy + dy; p = P[cy % cells, cx % cells]
            d = np.sqrt((cx + p[..., 0] - gx) ** 2 + (cy + p[..., 1] - gy) ** 2)
            F2 = np.where(d < F1, F1, np.minimum(F2, d)); F1 = np.minimum(F1, d)
    return F1, F2
def normal_from(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5 * N * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * .5 * N * strength
    nz = 1 / np.sqrt(dx * dx + dy * dy + 1)
    return -dx * nz, dy * nz   # tangent-space x right, y up (image rows go down)
def blur(a, k=3):
    F = np.fft.fft2(a); f = np.sqrt(np.add.outer(np.fft.fftfreq(N) ** 2, np.fft.fftfreq(N) ** 2)) * N
    return np.real(np.fft.ifft2(F * np.exp(-(f / (N / k / 6)) ** 2)))
def cavity(h, k=40):
    return np.clip(1 - np.maximum(blur(h, k) - h, 0) * 6, .35, 1)
METAL = {'metal': 1.0, 'shutter': .6}
MACRO = {'brick', 'tile', 'concrete', 'render'}
def save(name, alb, h, rough, nstr=1.0, metal=None):
    if name in MACRO:
        m1 = fnoise(2.8, 1, 5); m2 = fnoise(2.6, 1, 8); st = smooth(.3, 2.2, fnoise(2.0, 1, 40, sx=.3, sy=9))
        alb = alb * (1 + .14 * m1)[..., None] * (1 + np.stack([.04 * m2, 0 * m2, -.04 * m2], -1))
        alb = alb * (1 - .28 * st * smooth(-.2, .9, yy))[..., None]
        rough = rough - .12 * st
    ao = cavity(h)
    a = np.clip(alb * (.55 + .45 * ao)[..., None], 0, 1)
    nx, ny = normal_from(h, nstr); nz = np.sqrt(np.clip(1 - nx * nx - ny * ny, 0, 1))
    Image.fromarray((a ** (1 / 2.2) * 255 + .5).astype(np.uint8)).save(f'{OUT}/{name}_a.png')
    Image.fromarray((np.stack([nx, ny, nz], -1) * 127.5 + 127.5).astype(np.uint8)).save(f'{OUT}/{name}_n.png')
    mt = np.full((N, N), METAL.get(name, 0.0)) if metal is None else metal
    m = np.stack([mt, ao, np.ones((N, N)), 1 - np.clip(rough, 0, 1)], -1)
    Image.fromarray((np.clip(m, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(f'{OUT}/{name}_m.png')
    print(name, 'ok')
def col(*c): return np.array(c, dtype=float)
def mixc(a, b, t): return a * (1 - t[..., None]) + b * t[..., None]

# 1 · concrete (2 m tile): stained board-formed concrete with tie holes and pitting
def concrete():
    big = fnoise(2.6, 1, 8); mid = fnoise(2.0, 4, 60); fine = fnoise(1.0, 60)
    base = .42 + .06 * mid + .03 * fine
    stain = smooth(.3, 1.6, big)
    alb = np.stack([base, base * .99, base * .97], -1) * (1 - .35 * stain[..., None])
    alb = mixc(alb, alb * col(.85, .8, .7), smooth(.8, 2.2, fnoise(2.2, 2, 20)))      # rust-brown water stains
    streak = smooth(.4, 2.0, fnoise(2.0, 1, 40, sx=.4, sy=6)) * smooth(.2, .9, yy)       # drips gather lower down
    alb *= (1 - .3 * streak)[..., None]
    board = np.abs(((yy * 8) % 1) - .5) * 2; seam = smooth(.96, 1.0, board)              # formwork joints every 0.5 m
    th = np.sqrt(((xx * 6.66) % 1 - .5) ** 2 * (4 / 6.66) ** 2 + ((yy * 8) % 1 - .5) ** 2 * (4 / 8) ** 2)
    hole = 1 - smooth(.006, .01, th)
    pits = smooth(2.6, 3.4, fine) * .8
    h = .5 * mid * .02 + fine * .004 - seam * .01 - hole * .03 - pits * .01 + big * .01
    alb *= (1 - .45 * hole - .25 * seam - .3 * pits)[..., None]
    rough = .78 + .12 * fine * .3 - .25 * streak - .1 * stain
    save('concrete', alb, h, rough, 1.6)
# 2 · render (2 m): painted plaster, near white (tinted per building), cracked, peeling to grey concrete
def render():
    big = fnoise(2.6, 1, 6); mid = fnoise(2.0, 4, 80); fine = fnoise(1.2, 80)
    F1, F2 = worley(14, 3); crack = 1 - smooth(.0, .025, F2 - F1); crack *= smooth(-.2, .8, fnoise(2, 2, 16))
    peel = smooth(1.75, 1.85, fnoise(2.0, 3, 60)) * smooth(.3, 1.2, fnoise(2.6, 1, 6))
    paint = .78 + .04 * mid + .02 * fine
    alb = np.stack([paint] * 3, -1)
    con = np.stack([.4 + .05 * mid] * 3, -1)
    alb = mixc(alb, con, peel)
    dirt = smooth(.0, 2.0, big) * .35 + smooth(.5, 2.5, fnoise(2.0, 1, 40, sx=.35, sy=8)) * smooth(.0, .8, yy) * .4
    alb *= (1 - dirt)[..., None]; alb *= (1 - .6 * crack)[..., None]
    h = mid * .006 + fine * .003 - crack * .02 - peel * .012
    rough = .82 - .1 * dirt + .1 * peel
    save('render', alb, h, rough, 1.4)
# 3 · tile (1 m): small glazed mosaic tiles (95 x 45 mm), the Tokyo apartment skin; light and neutral (tinted)
def tile():
    tw, th, g = 1 / 42, 1 / 88, .0009
    ty = np.floor(yy / th); tx = np.floor((xx + (ty % 2) * tw * .5) / tw)
    fx = ((xx + (ty % 2) * tw * .5) % tw) / tw; fy = (yy % th) / th
    ex = np.minimum(fx, 1 - fx) * tw; ey = np.minimum(fy, 1 - fy) * th; e = np.minimum(ex, ey)
    grout = 1 - smooth(g * .5, g, e)
    r = np.random.default_rng(5); var = r.random((int(1 / th) + 2, int(1 / tw) + 3))
    tv = var[ty.astype(int) % var.shape[0], tx.astype(int) % var.shape[1]]
    tone = .72 + .12 * tv
    alb = np.stack([tone, tone * .985, tone * .96], -1)
    dirt = smooth(-.2, 2.2, fnoise(2.4, 1, 10)) * .15 + smooth(.4, 2.4, fnoise(2.0, 1, 30, sx=.4, sy=8)) * .15
    alb = mixc(alb, col(.25, .24, .22), grout * .8)
    alb *= (1 - dirt)[..., None]
    bevel = smooth(0, g * 3, e)
    h = bevel * .01 - grout * .006 + tv * .002
    rough = np.where(grout > .5, .9, .22 + .1 * tv) + dirt * .35
    save('tile', alb, h, rough, .55)
# 4 · metal cladding (2 m): panels with seams, rivets, brushed streaks and rust bloom
def metal():
    pw, ph = .5, .25
    fx = (xx % pw) / pw; fy = (yy % ph) / ph
    e = np.minimum(np.minimum(fx, 1 - fx) * pw, np.minimum(fy, 1 - fy) * ph)
    seam = 1 - smooth(.002, .005, e)
    rv = np.sqrt(((xx % (pw / 4)) - pw / 8) ** 2 + (np.minimum(fy, 1 - fy) * ph - .012) ** 2); riv = 1 - smooth(.004, .007, rv)
    brush = fnoise(1.0, 20, None, sx=.05, sy=4)
    rust = smooth(1.0, 2.0, fnoise(2.3, 2, 30)) * (.5 + .5 * smooth(0, .6, yy))
    base = .32 + .04 * brush
    alb = np.stack([base, base * 1.01, base * 1.04], -1)
    alb = mixc(alb, col(.32, .14, .06), rust); alb *= (1 - .5 * seam)[..., None]
    h = -seam * .01 + riv * .006 + brush * .0004 + rust * .002
    rough = .38 + .08 * brush + .45 * rust
    save('metal', alb, h, rough, .8)
# 5 · brick (1 m): running bond, 215 x 65 mm with 10 mm mortar, varied fired reds
def brick():
    bw, bh = .225 / 4, .075 / 4
    row = np.floor(yy / bh); off = (row % 2) * bw * .5
    fx = ((xx + off) % bw) / bw; fy = (yy % bh) / bh
    e = np.minimum(np.minimum(fx, 1 - fx) * bw, np.minimum(fy, 1 - fy) * bh)
    mortar = 1 - smooth(.001, .0016, e)
    bx = np.floor((xx + off) / bw)
    r = np.random.default_rng(9); var = r.random((160, 160, 3))
    v = var[row.astype(int) % 160, bx.astype(int) % 160]
    c0 = col(.42, .16, .1); c1 = col(.3, .12, .09); c2 = col(.5, .26, .16)
    alb = c0 * (1 - v[..., :1]) + c1 * v[..., :1]; alb = mixc(alb, c2, (v[..., 1] > .85).astype(float))
    alb *= (.85 + .3 * fnoise(1.0, 60)[..., None] * .2)
    alb = mixc(alb, col(.42, .4, .37), mortar)
    soot = smooth(-.5, 2, fnoise(2.4, 1, 8)) * .35; alb *= (1 - soot)[..., None]
    h = smooth(0, .0025, e) * .012 - mortar * .006 + fnoise(1.2, 240) * .0015
    rough = .85 - .05 * v[..., 2]
    save('brick', alb, h, rough, 1.4)
# 6 · shutter (1 m): corrugated roller shutter, chipped paint
def shutter():
    rib = np.sin(yy * np.pi * 2 * 12.5) * .5 + .5
    chip = smooth(1.3, 1.5, fnoise(2.0, 4, 80))
    base = .5 + .03 * fnoise(1.0, 40)
    alb = np.stack([base, base, base * 1.02], -1); alb = mixc(alb, col(.25, .14, .08), chip)
    alb *= (.8 + .2 * rib)[..., None]
    dirt = smooth(.0, .9, yy) * .35 * smooth(-1, 2, fnoise(2, 1, 12)); alb *= (1 - dirt)[..., None]
    h = rib * .012 - chip * .002
    rough = .55 + .3 * chip + .2 * dirt
    save('shutter', alb, h, rough, 1.6)
# 7 · asphalt (4 m): aggregate, patching, cracks, oil
def asphalt():
    agg = fnoise(.6, 120); mid = fnoise(2.0, 4, 60); big = fnoise(2.6, 1, 6)
    F1, F2 = worley(5, 11); crack = (1 - smooth(.0, .012, F2 - F1)) * smooth(.3, 1.2, fnoise(2.2, 2, 12))
    patch = smooth(.9, 1.0, fnoise(2.6, 1, 8))
    base = .07 + .015 * agg + .01 * mid
    alb = np.stack([base, base, base * 1.05], -1)
    alb *= (1 - .25 * patch)[..., None]
    oil = smooth(1.4, 2.4, fnoise(2.4, 2, 30)); alb *= (1 - .4 * oil)[..., None]
    stones = smooth(2.2, 2.8, agg); alb = mixc(alb, col(.16, .16, .16), stones * .6)
    alb *= (1 - .6 * crack)[..., None]
    h = agg * .004 + mid * .004 - crack * .015 + patch * .003
    rough = .72 + .1 * agg * .3 - .35 * oil - .1 * patch
    pud = smooth(.55, 1.1, fnoise(2.4, 1, 14) + .35 * fnoise(2.0, 6, 40))
    rough = rough * (1 - pud) + .03 * pud
    alb = alb * (1 - .45 * pud[..., None]); h = h * (1 - pud) + h.mean() * pud - pud * .004
    rough = np.minimum(rough, .55)    # it is raining: everything is damp
    save('asphalt', alb, h, rough, 2.0)
# 8 · paving (2 m): 50 cm slabs with bevelled joints, chips and moss in the cracks
def paving():
    s = .25
    fx = (xx % s) / s; fy = (yy % s) / s; e = np.minimum(np.minimum(fx, 1 - fx), np.minimum(fy, 1 - fy)) * s
    joint = 1 - smooth(.003, .008, e)
    ix, iy = np.floor(xx / s).astype(int), np.floor(yy / s).astype(int)
    r = np.random.default_rng(13); var = r.random((8, 8))
    v = var[iy % 8, ix % 8]
    base = .3 + .08 * v + .03 * fnoise(1.0, 80)
    alb = np.stack([base, base * .98, base * .95], -1)
    moss = smooth(.5, 1.5, fnoise(2.0, 4, 40)) * joint; alb = mixc(alb, col(.08, .14, .05), moss * .8)
    alb = mixc(alb, col(.06, .06, .06), joint * .6)
    stain = smooth(.5, 2.5, fnoise(2.5, 1, 10)) * .3; alb *= (1 - stain)[..., None]
    h = smooth(0, .012, e) * .01 + fnoise(1.0, 80) * .002 - joint * .006
    rough = .7 + .1 * v - .2 * stain + .15 * joint
    save('paving', alb, h, rough, 1.4)
# 9 · grime (4 m): vertical drip mask (R) + soot cloud (G) + damp (B), stored in the albedo slot
def grime():
    drip = smooth(.2, 2.4, fnoise(2.0, 1, 60, sx=10, sy=.25))
    soot = smooth(-.5, 2.0, fnoise(2.6, 1, 10))
    damp = smooth(.0, 2.0, fnoise(2.4, 1, 20))
    im = np.stack([drip, soot, damp], -1)
    Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/grime_a.jpg', quality=90)
    nx, ny = normal_from(fnoise(1.5, 20) * .003, 1.0)
    Image.fromarray((np.stack([nx * .5 + .5, ny * .5 + .5, .5 + 0 * nx], -1) * 255).astype(np.uint8)).save(f'{OUT}/grime_n.jpg', quality=90)
    print('grime ok')

def wood():
    grain = fnoise(1.6, 2, 200, sx=.03, sy=3); ring = np.sin(xx * 60 + grain * 3) * .5 + .5
    base = .32 + .08 * ring + .04 * grain
    alb = np.stack([base * 1.0, base * .66, base * .4], -1)
    plank = smooth(.985, 1.0, np.abs(((xx * 8) % 1) - .5) * 2)
    alb *= (1 - .5 * plank)[..., None]; h = grain * .002 - plank * .006
    save('wood', alb, h, .65 + .1 * ring, 1.2)
def kerbstone():
    mid = fnoise(2.0, 4, 80); fine = fnoise(1.0, 80)
    base = .5 + .05 * mid + .03 * fine; alb = np.stack([base, base * .98, base * .95], -1)
    alb *= (1 - .3 * smooth(.2, 2.0, fnoise(2.4, 1, 10)))[..., None]
    joint = 1 - smooth(.002, .006, np.minimum(xx % .25, .25 - xx % .25))
    alb *= (1 - .6 * joint)[..., None]; h = mid * .004 + fine * .002 - joint * .01
    save('kerb', alb, h, .55 - .2 * smooth(.3, 1.5, fnoise(2, 2, 20)), 1.4)

for f in (brick, tile, concrete, render): f()
