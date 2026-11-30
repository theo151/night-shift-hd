# Road decal textures (RGBA albedo with alpha mask; normal; mask): asphalt patch, crack, manhole cover, oil stain, drain grate.
import numpy as np, math, sys, os
from PIL import Image, ImageDraw, ImageFilter
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True); N = 512; R = np.random.default_rng(3)
yy, xx = np.mgrid[0:N, 0:N] / N
def noise(scale, seed):
    r = np.random.default_rng(seed); g = r.random((scale + 1, scale + 1))
    from PIL import Image as I; return np.asarray(I.fromarray((g * 255).astype(np.uint8)).resize((N, N), I.BICUBIC), float) / 255
def nrm(h, k=4.0):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k
    nz = 1 / np.sqrt(dx * dx + dy * dy + 1); return np.stack([-dx * nz * .5 + .5, dy * nz * .5 + .5, nz], -1)
def save(name, rgb, a, h, smooth):
    Image.fromarray((np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)]) * 255).astype(np.uint8), 'RGBA').save(f'{OUT}/decal_{name}_a.png')
    Image.fromarray((nrm(h) * 255).astype(np.uint8)).save(f'{OUT}/decal_{name}_n.png')
    m = np.dstack([np.zeros((N, N)), np.ones((N, N)), np.clip(a, 0, 1), np.clip(smooth, 0, 1)])
    Image.fromarray((m * 255).astype(np.uint8), 'RGBA').save(f'{OUT}/decal_{name}_m.png')
# patch: a darker resurfaced rectangle with ragged edges
edge = np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy)) + (noise(12, 1) - .5) * .06
a = np.clip((edge - .03) * 30, 0, 1); g = .06 + .02 * noise(64, 2)
save('patch', np.dstack([g, g, g * 1.05]), a * .95, noise(128, 3) * .3 + a * .2, .35 + .2 * noise(16, 4))
# crack network
im = Image.new('L', (N, N), 0); d = ImageDraw.Draw(im)
for k in range(9):
    x, y = R.uniform(0, N), R.uniform(0, N); ang = R.uniform(0, 6.28)
    pts = [(x, y)]
    for s in range(30): ang += R.normal(0, .5); x += math.cos(ang) * 10; y += math.sin(ang) * 10; pts.append((x, y))
    d.line(pts, fill=255, width=int(R.integers(2, 5)))
c = np.asarray(im.filter(ImageFilter.GaussianBlur(1.2)), float) / 255; a = np.clip(c * 2, 0, 1) * np.clip((.5 - np.hypot(xx - .5, yy - .5)) * 6, 0, 1)
save('crack', np.dstack([.02 + 0 * c] * 3), a, -c * .6, .2 + .6 * c)
# manhole cover: round iron disc with a waffle pattern and kanji ring
r = np.hypot(xx - .5, yy - .5); a = np.clip((.46 - r) * 80, 0, 1)
waffle = ((np.floor(xx * 18) + np.floor(yy * 18)) % 2) * (r < .36); ring = (np.abs(r - .41) < .02)
h = .5 * waffle + .8 * ring - (r > .44) * .4 + noise(64, 9) * .1
rust = noise(16, 7); base = .08 + .06 * waffle + .1 * ring
save('manhole', np.dstack([base + .05 * rust, base + .02 * rust, base]), a, h, .55 + .3 * waffle)
# oil stain: glossy dark blob with rainbow sheen hints
r = np.hypot(xx - .5, yy - .5) + (noise(8, 11) - .5) * .25; a = np.clip((.38 - r) * 8, 0, 1) * .8
sheen = .5 + .5 * np.sin(r * 60 + noise(16, 12) * 6)
save('oil', np.dstack([.02 + .05 * sheen, .02 + .03 * sheen * 0, .03 + .06 * (1 - sheen)]), a, noise(64, 13) * .02, .95 * np.ones((N, N)))
# drain grate by the kerb
a = ((xx > .1) & (xx < .9) & (yy > .3) & (yy < .7)).astype(float); bars = ((xx * 24) % 1 < .45) * a
save('drain', np.dstack([.04 + .06 * bars] * 3), a, bars * .8 - a * .2, .5 + .3 * bars)
print('ok')
