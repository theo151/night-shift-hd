# Animated billboard flipbooks: 6 ads x 8 frames of 512x256, frames left to right, ads top to bottom (4096 x 1536).
import math, random, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
F = '/home/claude/nshd/proj/Assets/Resources/Fonts/'
jp = lambda s: ImageFont.truetype(F + 'DotGothic16.ttf', s); en = lambda s: ImageFont.truetype(F + 'BigShoulders.ttf', s)
W, H, NF = 512, 256, 8
atlas = Image.new('RGB', (W * NF, H * 6), (0, 0, 0))
def glow(img, k=6, a=.8):
    b = img.filter(ImageFilter.GaussianBlur(k)); return Image.blend(img, Image.fromarray(__import__('numpy').clip(__import__('numpy').asarray(b, float) * 2.2 + __import__('numpy').asarray(img, float), 0, 255).astype('uint8')), a)
def led(img):   # subtle LED pixel grid + scanlines
    import numpy as np
    a = np.asarray(img, float); yy, xx = np.mgrid[0:H, 0:W]
    m = .82 + .18 * ((xx % 3) != 0) * ((yy % 3) != 0)
    return Image.fromarray(np.clip(a * m[..., None], 0, 255).astype('uint8'))
def ad_ramen(f):
    im = Image.new('RGB', (W, H), (40, 8, 4)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, H], fill=(60, 10, 6)); d.text((350, 70), "ラーメン", font=jp(70), fill=(255, 210, 120), anchor='mm'); d.text((350, 160), "HOT 24H  ¥980", font=en(54), fill=(255, 120, 60), anchor='mm')
    d.ellipse([40, 120, 200, 200], fill=(230, 220, 200)); d.ellipse([50, 118, 190, 150], fill=(200, 120, 50)); d.chord([40, 100, 200, 220], 0, 180, fill=(170, 30, 20))
    for k in range(3):
        x = 80 + k * 40; ph = f / NF * 2 * math.pi + k
        pts = [(x + 10 * math.sin(ph + y / 14), 110 - y) for y in range(0, 80, 4)]
        d.line(pts, fill=(255, 255, 255), width=5)
    return im
def ad_eye(f):
    im = Image.new('RGB', (W, H), (4, 10, 30)); d = ImageDraw.Draw(im)
    open_ = [1, 1, 1, .6, .1, .6, 1, 1][f]
    cx, cy = 130, 128; d.ellipse([cx - 90, cy - 55 * open_, cx + 90, cy + 55 * open_], fill=(230, 240, 255))
    if open_ > .3: d.ellipse([cx - 32, cy - 32, cx + 32, cy + 32], fill=(40, 160, 255)); d.ellipse([cx - 13, cy - 13, cx + 13, cy + 13], fill=(5, 10, 20))
    d.text((360, 95), "HALCYON", font=en(70), fill=(120, 200, 255), anchor='mm'); d.text((360, 170), "LOVES YOU" if f % 4 < 2 else "IS LISTENING", font=en(40), fill=(255, 120, 200), anchor='mm')
    return im
def ad_marquee(f):
    im = Image.new('RGB', (W, H), (10, 0, 20)); d = ImageDraw.Draw(im)
    txt = "DAWN PROTOCOL  •  CARBON ZERO  •  夜明けまで 05:00  •  "
    off = -f * 64
    for k in range(3): d.text((off + k * 1100, 70), txt, font=en(80), fill=(255, 80, 180), anchor='lm')
    d.text((W // 2, 190), "AURUM VERDE", font=en(48), fill=(255, 210, 90), anchor='mm')
    return im
def ad_cat(f):
    im = Image.new('RGB', (W, H), (90, 10, 30)); d = ImageDraw.Draw(im)
    cx, cy = 130, 150; d.ellipse([cx - 70, cy - 60, cx + 70, cy + 90], fill=(250, 245, 235)); d.ellipse([cx - 60, cy - 140, cx + 60, cy - 20], fill=(250, 245, 235))
    d.polygon([(cx - 55, cy - 110), (cx - 40, cy - 165), (cx - 15, cy - 125)], fill=(250, 245, 235)); d.polygon([(cx + 55, cy - 110), (cx + 40, cy - 165), (cx + 15, cy - 125)], fill=(250, 245, 235))
    d.ellipse([cx - 30, cy - 90, cx - 18, cy - 78], fill=(20, 20, 20)); d.ellipse([cx + 18, cy - 90, cx + 30, cy - 78], fill=(20, 20, 20))
    a = math.sin(f / NF * 2 * math.pi) * 25; px, py = cx + 70, cy - 40
    d.ellipse([px - 22 + a * .3, py - 70 - abs(a), px + 22 + a * .3, py - 26 - abs(a)], fill=(250, 245, 235)); d.rectangle([cx - 20, cy - 10, cx + 20, cy + 30], fill=(220, 30, 40))
    d.text((360, 90), "招き猫", font=jp(64), fill=(255, 220, 120), anchor='mm'); d.text((360, 170), "LUCK ¥99", font=en(56), fill=(255, 255, 255), anchor='mm')
    return im
def ad_koi(f):
    im = Image.new('RGB', (W, H), (2, 20, 40)); d = ImageDraw.Draw(im)
    for k in range(3):
        x = (f / NF * W * 1.2 + k * 190) % (W + 160) - 80; y = 90 + k * 55 + math.sin(f + k) * 10
        d.ellipse([x - 50, y - 18, x + 50, y + 18], fill=[(255, 120, 40), (255, 255, 255), (255, 60, 40)][k]); d.polygon([(x - 50, y), (x - 85, y - 22), (x - 85, y + 22)], fill=(255, 150, 80))
        d.ellipse([x + 5, y - 10, x + 30, y + 10], fill=(250, 250, 250) if k != 1 else (255, 60, 30))
    d.text((W - 20, 40), "錦鯉  LUCKY KOI", font=jp(36), fill=(160, 230, 255), anchor='rm')
    return im
def ad_count(f):
    im = Image.new('RGB', (W, H), (20, 4, 4)); d = ImageDraw.Draw(im)
    d.text((W // 2, 80), "夜明け", font=jp(60), fill=(255, 170, 80), anchor='mm')
    t = ["04:59:52", "04:59:53", "04:59:54", "4?5#:55", "04:59:56", "04:59:57", "04:59:58", "05:00:00"][f]
    d.text((W // 2, 175), t, font=en(90), fill=(255, 60, 60) if f != 3 else (80, 255, 200), anchor='mm')
    return im
for row, fn in enumerate([ad_ramen, ad_eye, ad_marquee, ad_cat, ad_koi, ad_count]):
    for f in range(NF):
        fr = led(glow(fn(f), 5, .6)); atlas.paste(fr, (f * W, row * H))
atlas.save(sys.argv[1] if len(sys.argv) > 1 else 'ads.png')
import json
json.dump([{"uv": [0, 1 - (r + 1) / 6, 1 / NF, 1 - r / 6], "col": [1, 1, 1], "aspect": 2.0, "frames": NF, "fw": 1 / NF} for r in range(6)], open(sys.argv[2] if len(sys.argv) > 2 else 'ads.json', 'w'))
print('ok')
