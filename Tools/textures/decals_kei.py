# T-917 kei delivery truck livery artwork (transparent RGBA). argv[1] = output dir.
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'decals3.py')).read().split("# 1 yellow-panel")[0].replace("O = sys.argv[1]; os.makedirs(O, exist_ok=True)", "O = sys.argv[1]; os.makedirs(O, exist_ok=True)"))
# door: 配送 / DELIVERY
im = Image.new('RGBA', (1400, 760), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.text((20, -40), "配送", font=jp(470), fill=DARK); d.text((34, 560), "DELIVERY", font=bs(170), fill=DARK)
distress(im, .16, 11).save(O + '/kv_door.png')
# bed arrow (white), points toward texture right = forward on the near side
im = Image.new('RGBA', (2048, 560), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.polygon([(60, 170), (1360, 170), (1260, 40), (1580, 40), (1990, 280), (1580, 520), (1260, 520), (1360, 390), (60, 390), (200, 280)], fill=WHITE)
d.polygon([(330, 230), (1200, 230), (1150, 330), (280, 330)], fill=(0, 0, 0, 0))
distress(im, .2, 12).save(O + '/kv_arrow.png')
# orange slash
im = Image.new('RGBA', (600, 600), (0, 0, 0, 0)); d = ImageDraw.Draw(im); d.polygon([(260, 0), (600, 0), (340, 600), (0, 600)], fill=(214, 92, 22, 255))
distress(im, .18, 13).save(O + '/kv_slash.png')
# T-917 plates (white) and hazard /// (dark)
for nm, txt, fill in (("kv_t917", "T-917", WHITE), ("kv_t917d", "T-917", DARK)):
    im = Image.new('RGBA', (1400, 420), (0, 0, 0, 0)); d = ImageDraw.Draw(im); d.text((20, -40), txt, font=bs(430), fill=fill); distress(im, .2, 14).save(O + '/' + nm + '.png')
im = Image.new('RGBA', (800, 400), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for i in range(3): x0 = 40 + i * 220; d.polygon([(x0 + 150, 20), (x0 + 270, 20), (x0 + 120, 380), (x0, 380)], fill=DARK)
distress(im, .2, 15).save(O + '/kv_hazard.png')
# QR
im = Image.new('RGBA', (420, 420), (0, 0, 0, 0)); d = ImageDraw.Draw(im); r_ = np.random.default_rng(5)
for yy in range(21):
    for xx in range(21):
        fin = (xx < 7 and yy < 7) or (xx > 13 and yy < 7) or (xx < 7 and yy > 13)
        if fin: on = (xx % 6 == 0 or yy % 6 == 0 or (2 <= xx % 14 <= 4 and 2 <= yy % 14 <= 4)) if True else 0
        else: on = r_.random() > .5
        if fin:
            lx, ly = xx % 14 if xx > 13 else xx, yy % 14 if yy > 13 else yy
            on = lx in (0, 6) or ly in (0, 6) or (2 <= lx <= 4 and 2 <= ly <= 4)
        if on: d.rectangle([xx * 20, yy * 20, xx * 20 + 19, yy * 20 + 19], fill=DARK)
distress(im, .1, 16).save(O + '/kv_qr.png')
# windshield display
im = Image.new('RGB', (1024, 400), (8, 5, 2)); d = ImageDraw.Draw(im); A_ = (255, 140, 30)
d.rectangle([14, 14, 1010, 386], outline=A_, width=3); d.text((40, 30), "配送", font=jp(110), fill=A_); d.text((44, 170), "DELIVERY", font=bs(60), fill=A_)
for k in range(40):
    x0, y0 = r_.integers(380, 990), r_.integers(60, 360); d.line([(x0, y0), (x0 + r_.integers(-80, 80), y0 + r_.integers(-50, 50))], fill=(110, 55, 12), width=2)
d.line([(400, 330), (500, 250), (620, 270), (720, 160), (860, 190), (960, 90)], fill=A_, width=6)
d.rectangle([800, 30, 990, 100], outline=A_, width=3); d.text((895, 66), "T-917", font=bs(54), fill=A_, anchor='mm')
for i, w in enumerate((60, 60, 60, 60)): d.rectangle([44 + i * 74, 290, 44 + i * 74 + w, 330], fill=A_)
im.save(O + '/kv_screen.png')
print('ok', sorted(f for f in os.listdir(O) if f.startswith('kv_')))
