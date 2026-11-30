# Leaf atlas for the Bloom vines: ivy (TL), hanging blades (TR), dense foliage (BL), glowing flowers (BR, white = tinted).
import math, random, sys
from PIL import Image, ImageDraw, ImageFilter
S = 2048; T = S // 2; R = random.Random(7)
im = Image.new('RGBA', (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
def poly(cx, cy, ang, pts): ca, sa = math.cos(ang), math.sin(ang); return [(cx + x * ca - y * sa, cy + x * sa + y * ca) for x, y in pts]
def almond(L, W): return [(W * math.sin(t) * abs(math.sin(t)) ** .35, -L * math.cos(t)) for t in [k / 48 * 2 * math.pi for k in range(49)]]
def ivy(s):
    out = []
    for k in range(73):
        t = k / 72 * 2 * math.pi; r = s * (0.55 + 0.45 * abs(math.cos(2.5 * t)) ** 1.6) * (1 - .18 * math.cos(t))
        out.append((r * math.sin(t), -r * math.cos(t) + s * .25))
    return out
def shade(c, k): return tuple(int(min(255, max(0, v * k))) for v in c)
G = [(34, 62, 28), (46, 80, 32), (28, 54, 32), (58, 90, 38), (40, 72, 48), (70, 88, 34)]
def draw_leaf(pts, cx, cy, ang, col, vl, wide):
    d.polygon(poly(cx, cy, ang, pts), fill=col + (255,))
    half = [p for p in pts if p[0] >= 0] + [(0, pts[0][1])]
    d.polygon(poly(cx, cy, ang, half), fill=shade(col, 1.16) + (255,))
    vc = shade(col, .72) + (255,)
    d.line(poly(cx, cy, ang, [(0, -vl * .85), (0, vl * .85)]), fill=vc, width=4)
    for k in range(-2, 3):
        y = k * vl / 3.5; w = wide * .55 * (1 - abs(k) / 3.5)
        d.line(poly(cx, cy, ang, [(0, y), (w, y - w * .6)]), fill=vc, width=2); d.line(poly(cx, cy, ang, [(0, y), (-w, y - w * .6)]), fill=vc, width=2)
for i in range(16):
    s = R.uniform(120, 190); cx, cy = R.uniform(160, T - 160), R.uniform(160, T - 160)
    d.line([(cx, cy + s * .8), (cx + R.uniform(-60, 60), cy + s * 1.6)], fill=(40, 50, 25, 255), width=6)
    draw_leaf(ivy(s), cx, cy, R.uniform(-.7, .7), R.choice(G), s * .6, s * .6)
for i in range(18):
    a = R.uniform(-.5, .5); L = R.uniform(220, 380); W = L * R.uniform(.16, .26)
    bx = T + T / 2 + R.uniform(-80, 80); by = 80 + R.uniform(0, 60)
    draw_leaf(almond(L, W), bx + math.sin(a) * L, by + math.cos(a) * L, -a + math.pi, R.choice(G), L * .9, W)
for i in range(70):
    L = R.uniform(70, 130); draw_leaf(almond(L, L * .45), R.uniform(90, T - 90), T + R.uniform(90, T - 90), R.uniform(0, 6.28), R.choice(G), L * .8, L * .45)
for i in range(9):
    cx, cy = T + R.uniform(150, T - 150), T + R.uniform(150, T - 150); rr = R.uniform(70, 120); n = R.choice([5, 6, 8])
    for p in range(n):
        a = p / n * 6.28; d.polygon(poly(cx + math.cos(a) * rr * .45, cy + math.sin(a) * rr * .45, a + 1.57, almond(rr * .55, rr * .3)), fill=(225, 232, 255, 255))
    d.ellipse([cx - rr * .18, cy - rr * .18, cx + rr * .18, cy + rr * .18], fill=(255, 255, 240, 255))
im = im.filter(ImageFilter.SMOOTH).resize((1024, 1024), Image.LANCZOS)
im.save(sys.argv[1] if len(sys.argv) > 1 else 'leaves.png')
