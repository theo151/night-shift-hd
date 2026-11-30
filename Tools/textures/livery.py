# Vehicle livery decals (alpha), roof sign, and the worn-paint detail set (wear_a/n/m) used on every vehicle panel.
import numpy as np, math, sys, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
F = '/home/claude/nshd/proj/Assets/Resources/Fonts/'; T = sys.argv[1]
def jp(s):
    f = ImageFont.truetype('/tmp/notojp.ttf', s)
    try: f.set_variation_by_axes([800])
    except Exception: pass
    return f
en = lambda s: ImageFont.truetype(F + 'BigShoulders.ttf', s)
def worn(im, seed):
    a = np.asarray(im).astype(float); r = np.random.default_rng(seed)
    n = np.asarray(Image.fromarray((r.random((im.height // 6, im.width // 6)) * 255).astype(np.uint8)).resize(im.size, Image.BICUBIC), float) / 255
    a[..., 3] *= np.clip(1.75 - n * .9, 0, 1) * (r.random(a.shape[:2]) > .006)
    return Image.fromarray(a.astype(np.uint8), 'RGBA')
D = T + '/decals/'
# taxi side: タクシー / TAXI + hazard bars
im = Image.new('RGBA', (1300, 400), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.text((140, 150), "タクシー", font=jp(150), fill=(18, 16, 14, 255), anchor='lm'); d.text((150, 300), "TAXI", font=en(90), fill=(18, 16, 14, 255), anchor='lm')
for k in range(3): d.polygon([(900 + k * 90, 360), (960 + k * 90, 360), (1060 + k * 90, 140), (1000 + k * 90, 140)], fill=(18, 16, 14, 255))
worn(im, 1).save(D + 'decal_taxi.png')
# T-42 + barcode
im = Image.new('RGBA', (950, 220), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.text((20, 110), "T-42", font=en(170), fill=(225, 222, 210, 255), anchor='lm')
r = np.random.default_rng(5); x = 430
while x < 900: w = int(r.integers(3, 12)); d.rectangle([x, 50, x + w, 170], fill=(225, 222, 210, 255)); x += w + int(r.integers(3, 10))
worn(im, 2).save(D + 'decal_t42.png')
im = Image.new('RGBA', (640, 950), (0, 0, 0, 0)); d = ImageDraw.Draw(im); d.text((320, 475), "T-42", font=en(230), fill=(225, 222, 210, 255), anchor='mm')
worn(im, 3).save(D + 'decal_hood.png')
im = Image.new('RGBA', (512, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for k in range(4): d.polygon([(40 + k * 110, 240), (100 + k * 110, 240), (180 + k * 110, 16), (120 + k * 110, 16)], fill=(255, 150, 20, 255))
worn(im, 4).save(D + 'decal_stripes.png')
# kei: 配送 DELIVERY, and the purple/white arrow side graphic
im = Image.new('RGBA', (800, 300), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.text((40, 120), "配送", font=jp(150), fill=(20, 18, 16, 255), anchor='lm'); d.text((48, 255), "DELIVERY", font=en(70), fill=(20, 18, 16, 255), anchor='lm')
worn(im, 5).save(D + 'decal_kei.png')
im = Image.new('RGBA', (1500, 300), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.polygon([(0, 300), (260, 300), (430, 0), (170, 0)], fill=(220, 90, 30, 255))
d.polygon([(380, 120), (1000, 120), (900, 30), (1180, 150), (900, 270), (1000, 180), (380, 180)], fill=(230, 226, 214, 255))
d.rectangle([1250, 230, 1480, 270], fill=(230, 226, 214, 255))
worn(im, 6).save(D + 'decal_arrow.png')
# roof sign: checker + TAXI, warm lightbox
im = Image.new('RGB', (512, 192), (255, 170, 40)); d = ImageDraw.Draw(im)
for i in range(3):
    for j in range(3):
        if (i + j) % 2 == 0: d.rectangle([24 + i * 36, 42 + j * 36, 24 + i * 36 + 36, 42 + j * 36 + 36], fill=(30, 12, 2))
d.text((330, 96), "TAXI", font=en(150), fill=(30, 12, 2), anchor='mm')
im.save(T + '/cabsign.png')
# worn paint detail set: 1 m tile; albedo multiplier (grime, chips), normal (scratches, dents), mask (satin smoothness)
N = 1024; r = np.random.default_rng(9)
def fn(scale, seed):
    g = np.random.default_rng(seed).random((scale, scale)); g = np.pad(g, ((0, 1), (0, 1)), mode='wrap')
    return np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((N + N // scale, N + N // scale), Image.BICUBIC), float)[:N, :N] / 255
# mostly clean satin paint: soft low-contrast grime, rare chip clusters, faint scratches (tile covers 2 m)
grime = fn(4, 1) * .55 + fn(12, 2) * .3 + fn(48, 5) * .15
cluster = np.clip((fn(5, 6) - .72) / .12, 0, 1)
chips = ((fn(110, 3) > .86) * cluster).astype(float)
yy, xx = np.mgrid[0:N, 0:N]
sc = Image.new('L', (N, N), 0); d = ImageDraw.Draw(sc)
for k in range(70):
    x, y = r.uniform(0, N), r.uniform(0, N); a = r.uniform(-.5, .5); L = r.uniform(20, 160)
    d.line([(x, y), (x + math.cos(a) * L, y + math.sin(a) * L)], fill=int(r.uniform(60, 160)), width=1)
scr = np.asarray(sc, float) / 255
drip = np.clip(fn(1 * 24, 8) - .5, 0, 1) * np.clip(yy / N, 0, 1) * .0  # reserved
alb = np.clip(.96 - .14 * grime - .55 * chips + .05 * scr, 0, 1)
Image.fromarray((np.dstack([alb, alb, alb * .985]) * 255).astype(np.uint8)).save(T + '/wear_a.png')
h = -scr * .12 - chips * .3 + fn(10, 7) * .04
dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 3; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 3; nz = 1 / np.sqrt(dx * dx + dy * dy + 1)
Image.fromarray((np.dstack([-dx * nz * .5 + .5, dy * nz * .5 + .5, nz]) * 255).astype(np.uint8)).save(T + '/wear_n.png')
sm = np.clip(.5 - .18 * grime + .08 * scr - .25 * chips, .05, 1)
Image.fromarray((np.dstack([chips * .7, 1 - .2 * grime, np.ones((N, N)), sm]) * 255).astype(np.uint8), 'RGBA').save(T + '/wear_m.png')
print('ok')
