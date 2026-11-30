# Livery artwork for the T-42 taxi bake (transparent RGBA, lightly distressed). Output dir = argv[1].
import sys, os, random, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
O = sys.argv[1]; os.makedirs(O, exist_ok=True)
JP = '/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc'
BS = '/home/claude/nshd/proj/Assets/Resources/Fonts/BigShoulders.ttf'
PM = '/home/claude/nshd/proj/Assets/Resources/Fonts/PlexMono.ttf'
def jp(s, idx=0): return ImageFont.truetype(JP, s, index=idx)
def bs(s, w=800):
    f = ImageFont.truetype(BS, s)
    try: f.set_variation_by_axes([w])
    except Exception: pass
    return f
def pm(s): return ImageFont.truetype(PM, s)
rng = np.random.default_rng(3)
def distress(im, amt=.18, seed=1):
    a = np.asarray(im).astype(float); h, w = a.shape[:2]
    r = np.random.default_rng(seed)
    n = r.random((h // 4 + 1, w // 4 + 1)); n = np.asarray(Image.fromarray((n * 255).astype(np.uint8)).resize((w, h), Image.BILINEAR)) / 255
    s = r.random((h, w))
    keep = 1 - ((n > 1 - amt) & (s > .35)) * 1.0 - (s > .985) * 1.0
    a[..., 3] *= np.clip(keep, 0, 1); return Image.fromarray(a.astype(np.uint8))
DARK = (24, 22, 20, 255); WHITE = (228, 224, 214, 255)

# 1 yellow-panel text: タクシー / TAXI / stencil bars, + hazard /// toward the front (texture right)
im = Image.new('RGBA', (2048, 700), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.text((40, 10), "タクシー", font=jp(330), fill=DARK)
d.text((52, 430), "TAXI", font=bs(150), fill=DARK)
for i, (x, w) in enumerate([(52, 70), (140, 26), (180, 110), (310, 40)]): d.rectangle([x, 625, x + w, 650], fill=DARK)
for i in range(3):
    x0 = 1480 + i * 150; d.polygon([(x0 + 130, 390), (x0 + 210, 390), (x0 + 80, 680), (x0, 680)], fill=DARK)
distress(im, .14, 2).save(O + '/lv_taxi.png')
# 2 dark-panel ID: T-42 + barcode (white)
im = Image.new('RGBA', (2048, 440), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.text((20, -30), "T-42", font=bs(430), fill=WHITE)
x = 900
while x < 1990:
    w = int(rng.choice([6, 6, 10, 16, 24])); d.rectangle([x, 70, x + w, 350], fill=WHITE); x += w + int(rng.choice([6, 10, 14]))
d.text((900, 365), "TMC 0042 · 東京 · 個人", font=jp(54), fill=WHITE)
distress(im, .16, 3).save(O + '/lv_t42.png')
# 3 hood number (reads along the car from the left side)
im = Image.new('RGBA', (1600, 560), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.text((40, -50), "T-42", font=bs(580), fill=WHITE)
distress(im, .22, 4).save(O + '/lv_hood.png')
# 4 small stencils (dark, for white panels)
im = Image.new('RGBA', (1024, 512), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.text((10, 10), "TOKYO METRO CAB CO.", font=pm(54), fill=DARK)
d.text((10, 80), "認可 42-0917   ⚠ 800V", font=jp(50), fill=DARK)
d.text((10, 150), "LIFT POINT  //  NO STEP", font=pm(44), fill=DARK)
for yy in range(4):
    for xx in range(4):
        if rng.random() > .3: d.rectangle([720 + xx * 60, 240 + yy * 60, 770 + xx * 60, 290 + yy * 60], fill=DARK)
d.rectangle([10, 230, 640, 252], fill=DARK); d.rectangle([10, 270, 420, 284], fill=DARK)
distress(im, .2, 5).save(O + '/lv_stencil.png')
# 4b white stencils for dark panels
w = Image.new('RGBA', im.size, (0, 0, 0, 0)); a = np.asarray(im).copy(); a[..., :3] = WHITE[:3]; Image.fromarray(a).save(O + '/lv_stencil_w.png')
# 5 roof sign face: glowing amber with dark checker + TAXI
im = Image.new('RGB', (1024, 256), (255, 176, 40)); d = ImageDraw.Draw(im)
for i in range(4):
    for j in range(3):
        if (i + j) % 2 == 0: d.rectangle([40 + i * 44, 62 + j * 44, 84 + i * 44, 106 + j * 44], fill=(30, 14, 4))
d.text((600, 128), "TAXI", font=bs(210), fill=(30, 14, 4), anchor='mm')
im = im.filter(ImageFilter.GaussianBlur(1.2)); im.save(O + '/t3_sign.png')
# 6 dashboard screen
im = Image.new('RGB', (1024, 400), (8, 5, 2)); d = ImageDraw.Draw(im)
A_ = (255, 150, 30)
d.rectangle([20, 20, 1004, 380], outline=A_, width=3)
d.text((40, 36), "TAXI", font=bs(60), fill=A_); d.rectangle([40, 110, 220, 290], outline=A_, width=4)
d.text((130, 200), "42", font=bs(110), fill=A_, anchor='mm')
pts = [(300, 330), (380, 260), (470, 280), (540, 190), (640, 210), (720, 120), (820, 150)]
for k in range(40):
    x0, y0 = rng.integers(260, 980), rng.integers(60, 360); d.line([(x0, y0), (x0 + rng.integers(-90, 90), y0 + rng.integers(-60, 60))], fill=(110, 60, 12), width=2)
d.line(pts, fill=A_, width=6); d.ellipse([808, 138, 832, 162], fill=A_)
d.text((860, 40), "12:08", font=bs(56), fill=A_); d.text((300, 40), "¥ 2,480   空車", font=jp(44), fill=A_)
im.save(O + '/t3_screen.png')
# 7 rear number plate (light plate, dark characters)
im = Image.new('RGB', (1024, 320), (226, 222, 205)); d = ImageDraw.Draw(im)
d.rectangle([6, 6, 1017, 313], outline=(30, 40, 30), width=8)
d.text((40, 30), "品川 500", font=jp(80), fill=(30, 60, 40)); d.text((40, 120), "た 42-17", font=jp(150), fill=(30, 60, 40))
d.text((720, 40), "T-42", font=bs(120), fill=(30, 60, 40))
im.save(O + '/t3_plate.png')
print('ok', sorted(os.listdir(O)))
