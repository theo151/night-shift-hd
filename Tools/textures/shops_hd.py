"""Shop-sign atlas for Arcology.ShopSign: StreamingAssets/Shops.png (albedo) + Shops_E.png (emission), 4096x4096.
Top half: 32 fascia signs (4 x 8, 1024x256). Bottom half: 32 blade signs (16 x 2, 256x1024).
Each business is hand-specified: its own construction (lightbox, neon, channel letters, halo letters, LED matrix,
painted tin, timber boards, corrugated stencil, vinyl banner, enamel plate, window gilding, letterboard marquee),
its own sans-serif face, layout, extras and age. Age drives fading, grime, rust runs, chips, cracks, dead tubes.
Fonts: Tools/fonts (Google Fonts, OFL / Apache) and Assets/Resources/Fonts.
usage: python -I shops_hd.py <project dir> <out dir>"""
import sys, os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
PROJ, OUT = sys.argv[1], sys.argv[2]
FONT_DIRS = [os.path.join(PROJ, 'Tools', 'fonts'), os.path.join(PROJ, 'Assets', 'Resources', 'Fonts')]
_fc = {}
JP_FONTS = {'DelaGothicOne-Regular.ttf', 'MochiyPopOne-Regular.ttf', 'RocknRollOne-Regular.ttf', 'DotGothic16.ttf'} | {f'ZenKakuGothicNew-{w}.ttf' for w in ('Black', 'Bold', 'Medium', 'Regular')}
def font(spec, size):
    name, _, var = spec.partition(':'); key = (spec, size)
    if key in _fc: return _fc[key]
    for d in FONT_DIRS:
        p = os.path.join(d, name)
        if os.path.exists(p):
            f = ImageFont.truetype(p, size)
            if var: f.set_variation_by_name(var)
            _fc[key] = f; return f
    raise FileNotFoundError(name)

# ---------------------------------------------------------------- noise / materials (float RGB 0..1)
def noise(w, h, scale, seed, octaves=4):
    r = np.random.RandomState(seed & 0xffffffff); out = np.zeros((h, w), np.float32); amp = 1; tot = 0
    for o in range(octaves):
        s = max(1, int(scale / (2 ** o))); g = r.rand(h // s + 3, w // s + 3).astype(np.float32)
        im = Image.fromarray((g * 255).astype(np.uint8)).resize(((w // s + 3) * s, (h // s + 3) * s), Image.BICUBIC)
        out += amp * (np.asarray(im, np.float32)[s:s + h, s:s + w] / 255); tot += amp; amp *= .5
    return out / tot
def C(c): return np.array(c, np.float32) / 255
def mat(kind, w, h, col, seed):
    col = C(col); n = noise(w, h, 40, seed, 3)[..., None]
    if kind == 'paint': return col * (.9 + .18 * n)
    if kind == 'acrylic': return col * (.96 + .06 * n)
    if kind == 'metal':
        if w > h: br = noise(1, h, 1, seed + 5, 1)[:, 0][:, None, None]
        else: br = noise(w, 1, 1, seed + 5, 1)[0][None, :, None]
        return col * (.82 + .2 * n + .14 * br)
    if kind == 'wood':
        if w > h:
            g = noise(max(1, w // 24), h, 2, seed + 1, 2)
            g = np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32)[..., None] / 255
        else:
            g = noise(w, max(1, h // 24), 2, seed + 1, 2)
            g = np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32)[..., None] / 255
        a = col * (.7 + .45 * g) * (.9 + .15 * n)
        if w > h:
            for k in range(1, 3): y = h * k // 3; a[y - 2:y + 2] *= .35
        else:
            for k in range(1, 5): y = h * k // 5; a[y - 2:y + 2] *= .35
        return a
    if kind == 'corrugated':
        x = np.arange(w); wave = (np.sin(x / 7.0) * .5 + .5)[None, :, None]
        return col * (.62 + .45 * wave) * (.85 + .25 * n)
    if kind == 'vinyl':
        a = col * (.95 + .08 * n); yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        r = np.random.RandomState(seed)
        for k in range(5):
            ang = r.uniform(-.6, .6); ph = r.uniform(0, 6); fr = r.uniform(.01, .03)
            band = np.sin((xx * math.cos(ang) + yy * math.sin(ang)) * fr + ph)
            a = a * (1 + .06 * band[..., None])
        return a
    if kind == 'glass':
        a = np.ones((h, w, 3), np.float32) * C((14, 18, 24)); r = np.random.RandomState(seed)
        blobs = Image.new('RGB', (w, h)); d = ImageDraw.Draw(blobs)
        for k in range(14):
            x, y, rr = r.randint(0, w), r.randint(0, h), r.randint(10, 60)
            c = [(255, 190, 120), (120, 200, 255), (255, 120, 120), (200, 255, 200)][r.randint(0, 4)]
            d.ellipse((x - rr, y - rr, x + rr, y + rr), fill=tuple(int(v * .35) for v in c))
        return a + np.asarray(blobs.filter(ImageFilter.GaussianBlur(18)), np.float32) / 255
    raise ValueError(kind)

# ---------------------------------------------------------------- masks
def A(m):
    if isinstance(m, np.ndarray): return m if m.ndim == 3 else m[..., None]
    return np.asarray(m, np.float32)[..., None] / 255
def L(m): return Image.fromarray((np.clip(A(m)[..., 0], 0, 1) * 255).astype(np.uint8))
def blur(m, r): return A(L(m).filter(ImageFilter.GaussianBlur(r)))
def dilate(m, k): return A(L(m).filter(ImageFilter.MaxFilter(k)))
def shift(m, dx, dy): return np.roll(np.roll(A(m), dy, 0), dx, 1)
def over(a, col, m):
    col = col if isinstance(col, np.ndarray) else C(col)
    return a * (1 - m) + col * m

def text_mask(w, h, text, spec, box, align='c', track=0.0, jitter=0.0, seed=0, stroke=0, fill=True):
    """fit text into box (x0,y0,x1,y1); track = letter spacing as a fraction of size; jitter = hand-painted wobble"""
    layer = Image.new('L', (w, h), 0)
    if not text: return A(layer)
    x0, y0, x1, y1 = box; bw, bh = x1 - x0, y1 - y0; r = random.Random(seed)
    jp = spec.split(':')[0] in JP_FONTS
    def fo(ch, size): return font(spec, size) if jp or ord(ch) < 0x2E80 else font('ZenKakuGothicNew-Bold.ttf', size)
    def measure(size):
        f = font(spec, size); widths = [fo(ch, size).getlength(ch) for ch in text]
        tw = sum(widths) + track * size * (len(text) - 1) + 2 * stroke
        probe = ''.join(ch if ord(ch) < 0x2E80 else 'H' for ch in text)
        bb = f.getbbox(probe, stroke_width=stroke); return f, widths, tw, bb[3] - bb[1], bb[1]
    lo, hi = 6, int(bh * 1.8) + 2
    while lo < hi:
        mid = (lo + hi + 1) // 2; _, _, tw, th, _ = measure(mid)
        if tw <= bw and th <= bh: lo = mid
        else: hi = mid - 1
    f, widths, tw, th, top = measure(lo)
    x = x0 + (0 if align == 'l' else bw - tw if align == 'r' else (bw - tw) / 2) + stroke; y = y0 + (bh - th) / 2 - top
    d = ImageDraw.Draw(layer)
    for ch, cw in zip(text, widths):
        if jitter:
            g = Image.new('L', (int(cw + lo), int(lo * 1.8)), 0)
            ImageDraw.Draw(g).text((lo * .25, lo * .2), ch, font=fo(ch, lo), fill=255)
            g = g.rotate(r.uniform(-jitter, jitter) * 60, resample=Image.BICUBIC)
            layer.paste(255, (int(x - lo * .25), int(y + r.uniform(-jitter, jitter) * lo - lo * .2)), g)
        else:
            fc = fo(ch, lo); dy = 0 if fc is f else (f.getbbox('H')[1] + f.getbbox('H')[3]) / 2 - (fc.getbbox(ch)[1] + fc.getbbox(ch)[3]) / 2
            d.text((x, y + dy), ch, font=fc, fill=255 if fill else 0, stroke_width=stroke, stroke_fill=255)
        x += cw + track * lo
    return A(layer)
def vtext_mask(w, h, text, spec, box, gap=.06):
    """stack characters vertically (Japanese style, or latin capitals on a blade)"""
    m = np.zeros((h, w, 1), np.float32); chars = [('｜' if c == 'ー' else c) for c in text if c != ' ']
    if not chars: return m
    x0, y0, x1, y1 = box; step = (y1 - y0) / len(chars)
    for i, ch in enumerate(chars):
        m = np.maximum(m, text_mask(w, h, ch, spec, (x0, y0 + step * i + step * gap, x1, y0 + step * (i + 1) - step * gap)))
    return m

def shape_mask(w, h, kind, box, width=0):
    m = Image.new('L', (w, h), 0); d = ImageDraw.Draw(m); x0, y0, x1, y1 = box; cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; s = min(x1 - x0, y1 - y0)
    if kind == 'cross':
        t = s * .18; d.rectangle((cx - t, cy - s / 2, cx + t, cy + s / 2), fill=255); d.rectangle((cx - s / 2, cy - t, cx + s / 2, cy + t), fill=255)
    elif kind == 'disc': d.ellipse((cx - s / 2, cy - s / 2, cx + s / 2, cy + s / 2), fill=255)
    elif kind == 'bowl':
        d.chord((cx - s / 2, cy - s * .3, cx + s / 2, cy + s * .6), 0, 180, fill=255)
        for k in (-1, 0, 1): d.arc((cx + k * s * .18 - s * .06, cy - s * .5, cx + k * s * .18 + s * .06, cy - s * .05), 90, 270, fill=255, width=max(2, int(s * .04)))
    elif kind == 'tooth':
        d.rounded_rectangle((cx - s * .35, cy - s * .45, cx + s * .35, cy + s * .05), radius=s * .2, fill=255)
        d.polygon([(cx - s * .35, cy), (cx - s * .2, cy + s * .48), (cx - s * .05, cy + s * .1), (cx + s * .05, cy + s * .1), (cx + s * .2, cy + s * .48), (cx + s * .35, cy)], fill=255)
    elif kind == 'star':
        pts = [(cx + math.cos(math.pi / 2 + k * math.pi / 5) * (s / 2 if k % 2 == 0 else s / 5), cy - math.sin(math.pi / 2 + k * math.pi / 5) * (s / 2 if k % 2 == 0 else s / 5)) for k in range(10)]
        d.polygon(pts, fill=255)
    elif kind == 'rect': d.rectangle(box, outline=255, width=width or 4)
    elif kind == 'rrect': d.rounded_rectangle(box, radius=s * .18, outline=255, width=width or 4)
    elif kind == 'rrect_fill': d.rounded_rectangle(box, radius=s * .18, fill=255)
    elif kind == 'fill': d.rectangle(box, fill=255)
    return A(m)

# ---------------------------------------------------------------- weathering
def weather(a, e, age, seed, kind):
    h, w = a.shape[:2]; r = np.random.RandomState(seed & 0xffffffff)
    n1 = noise(w, h, 64, seed + 11); n2 = noise(w, h, 10, seed + 12, 3)
    y = np.linspace(0, 1, h)[:, None]
    fade = age * (.25 + .35 * noise(w, h, 160, seed + 13, 2))[..., None]       # sun-bleached toward chalky grey
    lum = a.mean(-1, keepdims=True); a = a * (1 - fade * .8) + (lum * .6 + C((150, 155, 165)) * .4) * fade * .8
    grime = (np.clip((n1 - .4) * 1.8, 0, 1) * .6 + np.clip((n2 - .55) * 2.2, 0, 1) * .35 + .5 * y ** 2.5) * age
    streak = np.zeros((h, w), np.float32)
    for k in range(int(2 + age * 10)):                                         # runs from the fixings along the top
        x0 = r.randint(0, w); ww = r.randint(1, 7); length = r.uniform(.15, 1.0); s = r.uniform(.3, 1) * age
        fall = np.clip(1 - y[:, 0] / length, 0, 1) ** 1.3 * s
        sl = slice(max(0, x0 - ww), x0 + ww); streak[:, sl] = np.maximum(streak[:, sl], fall[:, None])
    streak = blur(streak, 2)
    rust = C((92, 46, 20)) if kind in ('metal', 'corrugated', 'paint') else C((40, 36, 30))
    a = a * (1 - grime[..., None] * .75); a = a * (1 - streak * .55) + rust * streak * .5
    if kind in ('paint', 'metal', 'wood', 'corrugated') and age > .4:          # chipped paint showing the substrate
        chips = ((noise(w, h, 5, seed + 14, 2) > 1 - .12 * age) & (n1 > .45))[..., None]
        sub = C((110, 104, 96)) if kind != 'wood' else C((70, 55, 40))
        a = np.where(chips, a * .2 + sub * .8, a)
    e = e * (1 - grime[..., None] * .55) * (1 - streak * .6)
    return np.clip(a, 0, 1), np.clip(e, 0, 4)

# ---------------------------------------------------------------- sign builder
class Sign:
    def __init__(s, w, h, seed):
        s.w, s.h, s.seed = w, h, seed; s.sx = s.sy = 1.0; s.a = np.zeros((h, w, 3), np.float32); s.e = np.zeros((h, w, 3), np.float32); s.r = random.Random(seed); s.kind = 'paint'
    def base(s, kind, col): s.a = mat(kind, s.w, s.h, col, s.seed); s.kind = kind; return s
    def paint(s, m, col, alpha=1.0, rough=0.0):
        m = A(m)
        if rough: m = m * np.clip((noise(s.w, s.h, 3, s.seed + 21, 2)[..., None] - rough * .5) * 3, 0, 1)
        s.a = over(s.a, col, m * alpha); return s
    def shadow(s, m, dx=4, dy=5, alpha=.6, soft=2): s.a = s.a * (1 - blur(shift(m, dx, dy), soft) * alpha); return s
    def glow(s, m, col, strength=1.0, radius=8):
        m = A(m); s.e += C(col) * (m + blur(m, radius) * .9 + blur(m, radius * 3) * .5) * strength; return s
    def neon(s, m, col, thickness=5, dead=0.0):
        """m: the tube path (thin text or an outline). A dark backing shadow, pale glass, coloured light."""
        tube = blur(dilate(m, thickness | 1), 1.2) if thickness > 1 else A(m)
        band = 0
        if dead > 0:
            x = s.r.uniform(.1, .9) * s.w; band = np.exp(-((np.arange(s.w) - x) / (s.w * dead)) ** 2)[None, :, None]
        s.a = s.a * (1 - blur(tube, 5) * .5)
        s.a = over(s.a, np.clip(C(col) * .5 + .45, 0, 1), tube * .9)
        lit = tube * (1 - band)
        s.e += C(col) * (lit * 2.4 + blur(lit, 6) * 1.0 + blur(lit, 22) * .45)
        s.a = s.a * (1 - tube * band * .4); return s
    def channel(s, m, face, side, depth=8, lit=True, deadletter=False, light=None):
        m = A(m)
        for k in range(depth, 0, -1): s.a = over(s.a, side, shift(m, k, k) * (1 - m))
        s.shadow(m, depth + 3, depth + 5, .5, 4)
        s.a = over(s.a, face, m)
        if lit:
            on = m.copy()
            if deadletter:
                if s.w > s.h:
                    cols = np.where(m[..., 0].sum(0) > 0)[0]
                    if len(cols): c0 = cols[s.r.randrange(len(cols))]; sp = int(s.h * .35); on[:, max(0, c0 - sp // 2):c0 + sp // 2] *= .03
                else:
                    rows = np.where(m[..., 0].sum(1) > 0)[0]
                    if len(rows): c0 = rows[s.r.randrange(len(rows))]; sp = int(s.w * .6); on[max(0, c0 - sp // 2):c0 + sp // 2] *= .03
            s.e += C(light or face) * (on * 1.6 + blur(on, 7) * .35)
        return s
    def halo(s, m, letter_col, halo_col, strength=1.4):
        m = A(m); hal = np.clip(blur(dilate(m, 9), 10) - m, 0, 1)
        s.a = over(s.a, np.clip(C(halo_col) * .5 + .2, 0, 1), hal * .5); s.shadow(m, 3, 3, .4, 3); s.a = over(s.a, letter_col, m)
        s.e += C(halo_col) * hal * strength; return s
    def led(s, m, col, pitch=7):
        yy, xx = np.mgrid[0:s.h, 0:s.w]
        dots = ((((xx % pitch) - pitch / 2) ** 2 + ((yy % pitch) - pitch / 2) ** 2) < (pitch * .36) ** 2).astype(np.float32)[..., None]
        on = (dilate(m, 3) > .5).astype(np.float32) * dots
        s.a = over(s.a, (30, 30, 30), dots * .7); s.a = over(s.a, np.clip(C(col) * .7 + .2, 0, 1), on)
        s.e += C(col) * (on * 1.8 + blur(on, 5) * .4); return s
    def lightbox(s, tint, brightness=.7, tubes=3):
        n = s.h if s.w > s.h else s.w; y = np.linspace(0, math.pi * tubes, n)
        prof = np.sin(y) ** 2 * .35 + .65; prof = prof[:, None, None] if s.w > s.h else prof[None, :, None]
        s.e += s.a * C(tint) * prof * brightness; return s
    def bulbs(s, box, col=(255, 200, 120), spacing=34, dead=.15, r=6):
        x0, y0, x1, y1 = box; x0 *= s.sx; x1 = min(x1 * s.sx, s.w - 14); y0 *= s.sy; y1 = min(y1 * s.sy, s.h - 14); m = Image.new('L', (s.w, s.h), 0); d = ImageDraw.Draw(m); md = Image.new('L', (s.w, s.h), 0); dd = ImageDraw.Draw(md)
        pts = []
        for x in np.arange(x0, x1 + 1, spacing): pts += [(x, y0), (x, y1)]
        for y in np.arange(y0 + spacing, y1, spacing): pts += [(x0, y), (x1, y)]
        for (x, y) in pts: (dd if s.r.random() < dead else d).ellipse((x - r, y - r, x + r, y + r), fill=255)
        s.a = over(s.a, (255, 240, 210), A(m)); s.a = over(s.a, (90, 80, 70), A(md))
        s.e += C(col) * (A(m) * 2.5 + blur(m, 6) * .8); return s
    def frame(s, col, width=10, kind='rect', inset=0):
        s.a = over(s.a, col, shape_mask(s.w, s.h, kind, (inset, inset, s.w - 1 - inset, s.h - 1 - inset), width=width)); return s
    def screws(s, inset=18, col=(60, 55, 50), rr=5):
        m = Image.new('L', (s.w, s.h), 0); d = ImageDraw.Draw(m)
        for (x, y) in [(inset, inset), (s.w - inset, inset), (inset, s.h - inset), (s.w - inset, s.h - inset)]: d.ellipse((x - rr, y - rr, x + rr, y + rr), fill=255)
        s.a = over(s.a, col, A(m)); return s
    def stickers(s, n=4, region=None):
        x0, y0, x1, y1 = [int(v) for v in (sc(s, region) if region else (s.w * .7, s.h * .55, s.w - 10, s.h - 10))]
        for k in range(n):
            w = s.r.randint(22, 60); h = s.r.randint(14, 40); x = s.r.randint(x0, max(x0 + 1, x1 - w)); y = s.r.randint(y0, max(y0 + 1, y1 - h))
            col = s.r.choice([(240, 240, 235), (250, 210, 40), (230, 60, 50), (60, 140, 230), (30, 30, 30), (120, 220, 120)])
            s.a = over(s.a, col, shape_mask(s.w, s.h, 'fill', (x, y, x + w, y + h)) * .95)
            ink = (20, 20, 20) if sum(col) > 400 else (240, 240, 240)
            for l in range(2): s.a = over(s.a, ink, shape_mask(s.w, s.h, 'fill', (x + 4, y + 4 + l * 8, x + w - 4 - s.r.randint(0, 12), y + 7 + l * 8)) * .8)
        return s
    def tag(s, word, col, box, alpha=.75):
        m = text_mask(s.w, s.h, word, 'PermanentMarker-Regular.ttf', (box[0] * s.sx, box[1] * s.sy, box[2] * s.sx, box[3] * s.sy), jitter=.08, seed=s.seed + 31)
        s.a = over(s.a, col, m * alpha * (.75 + .25 * noise(s.w, s.h, 4, s.seed + 32, 1)[..., None])); return s
    def crack(s, n=2):
        m = Image.new('L', (s.w, s.h), 0); d = ImageDraw.Draw(m)
        for k in range(n):
            x, y = s.r.uniform(.2, .8) * s.w, s.r.uniform(.1, .9) * s.h; pts = [(x, y)]
            for j in range(s.r.randint(4, 8)): x += s.r.uniform(-40, 40); y += s.r.uniform(-25, 25); pts.append((x, y))
            d.line(pts, fill=255, width=2)
        s.a = over(s.a, (25, 25, 25), A(m) * .8); s.e *= (1 - blur(m, 1.5) * .6); return s
    def peel(s, corner=0, size=.25):
        sz = int(min(s.w, s.h) * size); x = 0 if corner in (0, 2) else s.w; y = 0 if corner in (0, 1) else s.h
        dx = sz if x == 0 else -sz; dy = sz if y == 0 else -sz
        m = Image.new('L', (s.w, s.h), 0); ImageDraw.Draw(m).polygon([(x, y), (x + dx, y), (x, y + dy)], fill=255)
        s.a = over(s.a, (120, 116, 108), A(m)); s.e *= (1 - A(m)); return s
    def lamps(s, n=3, col=(255, 214, 160), strength=.45):
        yy, xx = np.mgrid[0:s.h, 0:s.w].astype(np.float32); g = np.zeros((s.h, s.w), np.float32)
        for k in range(n):
            if s.w > s.h: cx, cy = s.w * (k + .5) / n, -s.h * .15; sx, sy = s.w / n * .5, s.h * .9
            else: cx, cy = s.w * .5, s.h * (k + .5) / n - s.h / n * .45; sx, sy = s.w * .7, s.h / n * .55
            g += np.exp(-(((xx - cx) / sx) ** 2 + ((yy - cy) / sy) ** 2))
        s.e += s.a * C(col) * np.clip(g, 0, 1.2)[..., None] * strength; return s
    def screen(s, L, glitch=2, dead=1, pitch=3, bright=1.7, scan=4):
        """LCD / LED video panel: RGB sub-pixels, scanlines, torn glitch bands with chroma split, dead blocks."""
        h, w = s.h, s.w; L = L.copy(); r = s.r
        for k in range(glitch):
            y0 = r.randint(0, max(1, h - 12)); hh = r.randint(3, max(4, h // 10)); dx = r.randint(-50, 50)
            L[y0:y0 + hh] = np.roll(L[y0:y0 + hh], dx, axis=1); L[y0:y0 + hh, :, 0] = np.roll(L[y0:y0 + hh, :, 0], r.randint(5, 14), axis=1)
            L[y0:y0 + hh] *= r.uniform(.7, 1.4)
        xx = np.arange(w) % pitch; sub = np.stack([xx == 0, xx == 1, xx == 2], -1).astype(np.float32) * .7 + .5
        L = L * sub[None]; L = L * (1 - .35 * ((np.arange(h) % scan) == 0))[:, None, None]
        for k in range(dead):
            x0, y0 = r.randint(0, max(1, w - 40)), r.randint(0, max(1, h - 24))
            L[y0:y0 + r.randint(4, 22), x0:x0 + r.randint(8, 40)] = C(r.choice([(0, 0, 0), (0, 0, 0), (255, 0, 200), (0, 255, 90)]))
        s.a = np.clip(C((12, 13, 16)) + L * .45, 0, 1); s.e += L * bright; s.kind = 'paint'; return s
    def holo(s, L, strength=2.2, emitter=(90, 230, 255)):
        """holographic panel: additive light over dark glass, interference bands, flicker noise, an emitter bar."""
        h, w = s.h, s.w; yy = np.arange(h)[:, None, None]
        bands = .72 + .28 * np.sin(yy * .9) * np.sin(yy * .07 + s.seed)
        fl = .8 + .4 * noise(w, h, 24, s.seed + 41, 2)[..., None]
        Lh = L * bands * fl
        s.a = np.clip(s.a * .25 + Lh * .2, 0, 1); s.e += Lh * strength
        bar = shape_mask(w, h, 'fill', (0, h - max(6, h // 24), w, h) if w > h else (0, 0, max(6, w // 14), h))
        s.a = over(s.a, (40, 44, 50), bar); s.e += C(emitter) * bar * 1.5; return s
    def done(s, age): s.a, s.e = weather(s.a, s.e, age, s.seed, s.kind); return s

def layer(s, col=(0, 0, 0)): return np.ones((s.h, s.w, 3), np.float32) * C(col)
def lay(L, m, col, a=1.0): m = A(m) * a; return L * (1 - m) + C(col) * m
def grad(s, c0, c1, vertical=True):
    t = np.linspace(0, 1, s.h if vertical else s.w); t = t[:, None, None] if vertical else t[None, :, None]
    return C(c0) * (1 - t) + C(c1) * t + np.zeros((s.h, s.w, 3), np.float32)

# ---------------------------------------------------------------- the businesses (fascia 1024x256, blade 256x1024)
W, H = 1024, 256
def sc(s, box): x0, y0, x1, y1 = box; return (x0 * s.sx, y0 * s.sy, x1 * s.sx, y1 * s.sy)
def T(s, text, spec, box, **kw): return text_mask(s.w, s.h, text, spec, sc(s, box), seed=s.seed, **kw)
def V(s, text, spec, box, **kw): return vtext_mask(s.w, s.h, text, spec, sc(s, box), **kw)
def SH(s, kind, box, **kw): return shape_mask(s.w, s.h, kind, sc(s, box), **kw)
JP_BOLD, JP_ROUND, JP_GOTH = 'DelaGothicOne-Regular.ttf', 'MochiyPopOne-Regular.ttf', 'ZenKakuGothicNew-Black.ttf'
JP_ROCK, JP_MED = 'RocknRollOne-Regular.ttf', 'ZenKakuGothicNew-Medium.ttf'

def yamada(s, v):
    s.base('acrylic', (238, 236, 228))
    if not v:
        s.paint(SH(s, 'fill', (0, 0, W, 40)), (200, 20, 30)).paint(SH(s, 'fill', (0, H - 40, W, H)), (200, 20, 30))
        s.paint(T(s, '山田電機', JP_BOLD, (40, 52, 600, 204)), (205, 22, 30)); s.paint(T(s, 'YAMADA DENKI', 'Kanit-Black.ttf', (630, 64, 990, 140)), (30, 40, 110))
        s.paint(T(s, 'TV · PC · PARTS · 修理', 'Kanit-Medium.ttf', (630, 150, 990, 200)), (30, 30, 30))
    else:
        s.paint(SH(s, 'fill', (0, 0, 40, 1024)), (200, 20, 30)); s.paint(V(s, '山田電機', JP_BOLD, (55, 60, 230, 960)), (205, 22, 30))
    return s.lightbox((255, 250, 240), .9, 3).crack(1), .55
def chens(s, v):
    s.base('wood', (34, 62, 44))
    if not v:
        s.paint(T(s, 'CHEN BROS SUPPLY', 'Oswald-Var.ttf:Bold', (60, 30, 964, 170)), (200, 200, 190), alpha=.14)   # old name ghosting through
        s.paint(T(s, "CHEN'S HARDWARE", 'Oswald-Var.ttf:Bold', (60, 30, 964, 170), track=.04), (232, 220, 186), rough=.25)
        s.paint(T(s, 'SINCE 1979  ·  KEYS CUT  ·  TEL 03-4417-2290', 'BarlowCondensed-SemiBold.ttf', (90, 180, 934, 228), track=.12), (210, 170, 70), rough=.3)
    else: s.paint(V(s, 'HARDWARE', 'Oswald-Var.ttf:Bold', (40, 40, 216, 990)), (232, 220, 186), rough=.25)
    s.lamps(3 if not v else 2)
    return s.frame((180, 150, 80), 8, inset=6).screws(), .85
def pachinko(s, v):
    s.base('metal', (40, 20, 30))
    if not v:
        s.channel(T(s, 'PACHINKO 777', 'Bungee-Regular.ttf', (70, 40, 954, 176)), (255, 210, 80), (120, 70, 20), 9, deadletter=True, light=(255, 190, 70))
        m = T(s, 'パチンコ  キング', JP_ROUND, (300, 190, 724, 234)); s.paint(m, (255, 90, 120)); s.glow(m, (255, 70, 110), .8, 5)
        s.bulbs((14, 14, W - 14, H - 14), spacing=38, dead=.2)
    else:
        s.channel(V(s, 'キング', JP_ROUND, (40, 60, 216, 960)), (255, 210, 80), (120, 70, 20), 7, light=(255, 190, 70)); s.bulbs((14, 14, 242, 1010), spacing=40)
    return s, .45
def ramen(s, v):
    s.base('vinyl', (196, 30, 26))
    if not v:
        s.paint(T(s, '一番', JP_GOTH, (30, 20, 330, 236)), (255, 255, 255)); s.paint(SH(s, 'disc', (350, 40, 530, 216)), (255, 205, 40))
        s.paint(SH(s, 'bowl', (372, 60, 508, 196)), (150, 20, 20))
        s.paint(T(s, 'RAMEN', 'Anton-Regular.ttf', (560, 26, 990, 150), track=.03), (255, 230, 60)); s.paint(T(s, 'TONKOTSU · SHOYU · 大盛り無料', 'BarlowCondensed-Bold.ttf', (560, 160, 990, 214)), (255, 255, 255))
    else: s.paint(V(s, 'ラーメン一番', JP_GOTH, (30, 30, 226, 990)), (255, 255, 255))
    return s.peel(1, .18).lightbox((255, 240, 220), .6, 2), .65
def northstar(s, v):
    s.base('acrylic', (18, 110, 70))
    if not v:
        s.paint(SH(s, 'cross', (40, 48, 200, 208)), (255, 255, 255)); s.paint(T(s, 'NORTHSTAR', 'BarlowCondensed-SemiBold.ttf', (240, 30, 990, 160), align='l', track=.06), (255, 255, 255))
        s.paint(T(s, 'PHARMACY  薬局  OPEN 24 HOURS', 'BarlowCondensed-Medium.ttf', (244, 170, 900, 218), align='l', track=.08), (190, 255, 220))
    else: s.paint(SH(s, 'cross', (48, 40, 208, 200)), (255, 255, 255)); s.paint(V(s, '薬局', JP_MED, (40, 260, 216, 980)), (255, 255, 255))
    return s.lightbox((235, 255, 245), .8, 3).frame((200, 205, 205), 7), .15
def laundry(s, v):
    s.base('paint', (232, 228, 212))
    if not v:
        s.paint(SH(s, 'rrect_fill', (14, 14, W - 14, H - 14)), (28, 70, 150)); s.paint(SH(s, 'rrect', (26, 26, W - 26, H - 26), width=5), (240, 240, 230))
        s.paint(SH(s, 'disc', (60, 60, 196, 196)), (250, 200, 40)); s.paint(T(s, '¥', 'Righteous-Regular.ttf', (80, 70, 176, 186)), (28, 70, 150))
        s.paint(T(s, 'Lucky Coin', 'Righteous-Regular.ttf', (230, 36, 990, 164)), (255, 255, 255)); s.paint(T(s, 'COIN LAUNDRY  コインランドリー', 'Rajdhani-Bold.ttf', (240, 170, 980, 220), track=.06), (250, 200, 40))
    else: s.paint(SH(s, 'rrect_fill', (12, 12, 244, 1012)), (28, 70, 150)); s.paint(V(s, 'ランドリー', JP_ROUND, (40, 50, 216, 980)), (255, 255, 255))
    s.kind = 'metal'; return s.screws(40, rr=7), .7
def nocturne(s, v):
    s.base('metal', (16, 14, 18))
    if not v:
        s.neon(T(s, 'NOCTURNE', 'Michroma-Regular.ttf', (90, 40, 934, 160), track=.08), (255, 40, 160), 3, dead=.05)
        s.neon(T(s, 'B A R', 'Rajdhani-Medium.ttf', (420, 178, 604, 230)), (80, 200, 255), 3)
    else: s.neon(V(s, 'BAR', 'Michroma-Regular.ttf', (50, 80, 206, 940)), (255, 40, 160), 3)
    s.lamps(3 if not v else 2)
    return s, .5
def mori(s, v):
    s.base('corrugated', (120, 120, 112))
    if not v:
        s.paint(T(s, 'MORI MOTORS', 'BlackOpsOne-Regular.ttf', (50, 30, 974, 160)), (240, 190, 20), rough=.35)
        s.paint(T(s, 'バイク修理 · TYRES · OIL', JP_GOTH, (180, 168, 844, 226), track=.05), (20, 20, 20), rough=.3)
        s.tag('KRU', (60, 200, 255), (780, 150, 1000, 250))
    else: s.paint(V(s, 'MOTORS', 'BlackOpsOne-Regular.ttf', (30, 40, 226, 990)), (240, 190, 20), rough=.35)
    s.lamps(3 if not v else 2)
    return s, .9
def volt(s, v):
    s.base('paint', (14, 14, 14))
    if not v:
        s.led(T(s, 'VOLT', 'pixelify-600.ttf', (30, 20, 420, 236)), (120, 255, 60)); s.led(T(s, 'CELLS · SWAP · ¥990', 'Silkscreen-Regular.ttf', (450, 40, 1000, 120)), (255, 180, 40))
        s.led(T(s, '充電 OK  >>>', 'DotGothic16.ttf', (450, 140, 1000, 220)), (120, 255, 60))
    else: s.led(V(s, 'VOLT', 'pixelify-600.ttf', (20, 40, 236, 980)), (120, 255, 60))
    return s.frame((60, 60, 60), 10), .3
def sushi(s, v):
    s.base('wood', (150, 112, 70))
    if not v:
        s.paint(T(s, '寿司 鷹', JP_GOTH, (60, 30, 640, 226), track=.1), (24, 18, 14)); s.paint(SH(s, 'fill', (680, 40, 690, 216)), (24, 18, 14))
        s.paint(T(s, 'SUSHI', 'Rajdhani-SemiBold.ttf', (720, 50, 980, 140), track=.3), (24, 18, 14)); s.paint(T(s, 'TAKA', 'Rajdhani-SemiBold.ttf', (720, 140, 980, 210), track=.3), (170, 30, 20))
    else: s.paint(V(s, '寿司鷹', JP_GOTH, (30, 40, 226, 990)), (24, 18, 14))
    s.lamps(3 if not v else 2)
    return s, .6
def pho(s, v):
    s.base('vinyl', (250, 210, 40))
    if not v:
        s.paint(SH(s, 'fill', (0, 0, 330, H)), (190, 30, 30)); s.paint(T(s, 'PHO', 'ArchivoBlack-Regular.ttf', (20, 30, 310, 160)), (255, 255, 255))
        s.paint(T(s, '88', 'ArchivoBlack-Regular.ttf', (90, 160, 250, 236)), (250, 210, 40))
        s.paint(T(s, 'NOODLE HOUSE', 'ArchivoBlack-Regular.ttf', (360, 40, 1000, 140)), (190, 30, 30)); s.paint(T(s, 'BUN · COM · BANH MI    TEL 090-2231-8808', 'BarlowCondensed-Bold.ttf', (370, 156, 1000, 210)), (40, 30, 20))
    else: s.paint(SH(s, 'fill', (0, 0, 256, 1024)), (190, 30, 30)); s.paint(V(s, 'PHO88', 'ArchivoBlack-Regular.ttf', (30, 40, 226, 990)), (255, 255, 255))
    return s.peel(3, .22).stickers(3), .75
def vera(s, v):
    s.base('metal', (180, 184, 186))
    if not v:
        s.channel(T(s, 'OPTIKA VERA', 'Michroma-Regular.ttf', (90, 60, 934, 170), track=.12), (40, 44, 48), (20, 20, 20), 4, lit=False)
        s.paint(T(s, 'EYE EXAMS · LENSES · 眼鏡', JP_MED, (260, 186, 764, 226), track=.2), (60, 64, 70))
    else: s.channel(V(s, 'VERA', 'Michroma-Regular.ttf', (50, 80, 206, 940)), (40, 44, 48), (20, 20, 20), 4, lit=False)
    return s, .12
def dusk(s, v):
    s.base('metal', (30, 28, 34))
    if not v:
        s.channel(T(s, 'HOTEL DUSK', 'Orbitron-Var.ttf:Bold', (60, 50, 964, 176), track=.1), (255, 225, 180), (60, 50, 50), 7, deadletter=True, light=(255, 200, 150))
        m = T(s, 'ホテル  空室あり  VACANCY', JP_MED, (300, 194, 724, 236)); s.paint(m, (255, 90, 80)); s.glow(m, (255, 60, 50), .7, 4)
    else: s.channel(V(s, 'HOTEL', 'Orbitron-Var.ttf:Bold', (50, 60, 206, 960)), (255, 225, 180), (60, 50, 50), 6, deadletter=True, light=(255, 200, 150))
    return s, .55
def dragon(s, v):
    s.base('paint', (150, 18, 16))
    if not v:
        s.frame((220, 170, 60), 6, inset=10).frame((220, 170, 60), 3, inset=24)
        m = T(s, '金龍酒家', JP_BOLD, (50, 40, 560, 216)); s.shadow(m, 5, 5, .7); s.paint(m, (238, 190, 70))
        s.paint(T(s, 'GOLDEN DRAGON', 'BebasNeue-Regular.ttf', (590, 50, 980, 150), track=.06), (238, 190, 70)); s.paint(T(s, 'CANTONESE · DIM SUM', 'BarlowCondensed-SemiBold.ttf', (590, 160, 980, 206), track=.1), (250, 230, 200))
    else: s.frame((220, 170, 60), 6, inset=10); s.paint(V(s, '金龍酒家', JP_BOLD, (40, 50, 216, 980)), (238, 190, 70))
    s.lamps(3 if not v else 2)
    return s, .65
def mart(s, v):
    s.base('acrylic', (250, 250, 248))
    if not v:
        for i, c in enumerate([(240, 110, 20), (30, 150, 90), (30, 90, 200)]): s.paint(SH(s, 'fill', (0, 150 + i * 30, W, 174 + i * 30)), c)
        s.paint(T(s, '24H', 'Kanit-Black.ttf', (40, 20, 300, 146)), (240, 110, 20)); s.paint(T(s, 'DAILY MART', 'Kanit-Bold.ttf', (320, 30, 990, 140)), (30, 90, 200))
    else:
        s.paint(SH(s, 'fill', (0, 0, 256, 220)), (240, 110, 20)); s.paint(T(s, '24H', 'Kanit-Black.ttf', (20, 40, 236, 180)), (255, 255, 255)); s.paint(V(s, 'MART', 'Kanit-Bold.ttf', (40, 260, 216, 990)), (30, 90, 200))
    return s.lightbox((245, 250, 255), .9, 3), .08
def fixit(s, v):
    s.base('wood', (196, 170, 120))
    if not v:
        s.paint(T(s, 'FIX-IT', 'PermanentMarker-Regular.ttf', (30, 20, 470, 180), jitter=.03), (180, 20, 20)); s.paint(T(s, 'phone repair', 'PermanentMarker-Regular.ttf', (480, 30, 1000, 130), jitter=.04), (20, 20, 20))
        s.paint(T(s, 'SCREENS ¥3000 · BATTERIES · UNLOCK', 'BarlowCondensed-Bold.ttf', (480, 140, 1000, 200)), (20, 20, 20)); s.paint(T(s, 'TEL 080-5512-0047', 'BarlowCondensed-Bold.ttf', (60, 190, 420, 240)), (20, 20, 20))
        s.stickers(5)
    else: s.paint(V(s, 'FIXIT', 'PermanentMarker-Regular.ttf', (30, 40, 226, 990)), (180, 20, 20)); s.stickers(4, (10, 10, 250, 140))
    return s, .8
def karaoke(s, v):
    s.base('metal', (12, 10, 22))
    if not v:
        s.neon(T(s, 'KARAOKE', 'Monoton-Regular.ttf', (40, 30, 700, 170)), (60, 220, 255), 1, dead=.04)
        s.neon(T(s, 'カラオケ', JP_ROUND, (720, 40, 990, 160)), (255, 80, 220), 3); s.neon(T(s, 'MOON  ·  ROOMS  ·  ¥500/H', 'Rajdhani-Medium.ttf', (160, 186, 864, 234), track=.1), (255, 220, 80), 2)
    else: s.neon(V(s, 'カラオケ', JP_ROUND, (40, 60, 216, 960)), (60, 220, 255), 3)
    return s, .45
def dental(s, v):
    s.base('acrylic', (220, 240, 238))
    if not v:
        s.paint(SH(s, 'tooth', (40, 40, 210, 216)), (30, 150, 150)); s.paint(T(s, 'DR. KIM', 'BarlowCondensed-Medium.ttf', (240, 30, 700, 150), align='l', track=.05), (20, 90, 100))
        s.paint(T(s, 'DENTAL CLINIC · 歯科 · 2F', JP_MED, (244, 160, 980, 210), align='l', track=.1), (40, 60, 70))
    else: s.paint(SH(s, 'tooth', (40, 40, 216, 216)), (30, 150, 150)); s.paint(V(s, '歯科', JP_MED, (40, 280, 216, 980)), (20, 90, 100))
    return s.lightbox((240, 250, 255), .6, 2).frame((160, 170, 170), 6), .35
def ferry(s, v):
    s.base('paint', (24, 40, 70))
    if not v:
        s.paint(T(s, 'BAY SIX', 'Staatliches-Regular.ttf', (50, 26, 560, 200), track=.04), (245, 205, 70)); s.paint(SH(s, 'fill', (590, 30, 598, 226)), (245, 205, 70))
        s.paint(T(s, 'FERRY OFFICE', 'Staatliches-Regular.ttf', (630, 40, 990, 120)), (240, 240, 230)); s.paint(T(s, 'TICKETS · TIMETABLE · 渡船', JP_MED, (630, 140, 990, 200)), (200, 210, 220))
    else: s.paint(V(s, 'FERRY', 'Staatliches-Regular.ttf', (40, 60, 216, 960)), (245, 205, 70))
    s.kind = 'metal'; return s.screws(16, rr=6), .92
def grill(s, v):
    s.base('corrugated', (110, 60, 36))
    if not v:
        s.halo(T(s, 'SMOKE & GRILL', 'SquadaOne-Regular.ttf', (60, 40, 760, 180)), (30, 24, 20), (255, 130, 40))
        s.paint(T(s, '焼肉', JP_BOLD, (790, 30, 990, 226)), (230, 220, 200), rough=.2)
    else: s.halo(V(s, 'GRILL', 'SquadaOne-Regular.ttf', (40, 50, 216, 970)), (30, 24, 20), (255, 130, 40))
    s.lamps(3 if not v else 2)
    return s, .7
def cinema(s, v):
    s.base('paint', (30, 26, 24))
    if not v:
        s.paint(SH(s, 'fill', (40, 96, W - 40, 222)), (236, 230, 214))
        for y in (124, 176): s.paint(SH(s, 'fill', (40, y, W - 40, y + 3)), (150, 140, 130))
        m = T(s, 'PARALLAX', 'Oswald-Var.ttf:Bold', (220, 14, 804, 88), track=.25); s.paint(m, (255, 210, 120)); s.glow(m, (255, 180, 80), .9, 6)
        s.paint(T(s, 'NOW SHOWING  TH  LAST CITY', 'BarlowCondensed-Bold.ttf', (70, 128, 954, 172), track=.15), (20, 20, 20))
        s.paint(T(s, 'MIDNIGHT  ·  RAIN  2  ·  映画', JP_MED, (70, 180, 954, 220), track=.15), (20, 20, 20))
        s.lightbox((255, 245, 225), .25, 2); s.bulbs((14, 14, W - 14, H - 14), spacing=30, dead=.25, r=5)
    else: s.paint(V(s, 'CINEMA', 'Oswald-Var.ttf:Bold', (40, 50, 216, 970)), (255, 210, 120)); s.bulbs((14, 14, 242, 1010), spacing=32, dead=.25, r=5)
    return s, .7
def tattoo(s, v):
    s.base('glass', (0, 0, 0))
    if not v:
        s.neon(T(s, 'TATTOO', 'BebasNeue-Regular.ttf', (60, 30, 600, 220), track=.08, stroke=3, fill=False), (255, 30, 30), 3, dead=.06)
        s.paint(T(s, 'WALK-INS · PIERCING', 'Teko-Var.ttf:SemiBold', (640, 50, 990, 130)), (220, 180, 90)); s.paint(T(s, 'INK & IRON  刺青', JP_MED, (640, 140, 990, 210)), (220, 180, 90))
    else: s.neon(V(s, 'INK', 'BebasNeue-Regular.ttf', (40, 80, 216, 940)), (255, 30, 30), 3)
    s.kind = 'paint'; return s, .5
def dumpling(s, v):
    s.base('vinyl', (255, 244, 220))
    if not v:
        s.paint(T(s, '餃子', JP_ROUND, (30, 20, 330, 236)), (220, 40, 30)); s.paint(T(s, "MAMA'S", 'Kanit-ExtraBold.ttf', (360, 20, 760, 116)), (40, 120, 60))
        s.paint(T(s, 'DUMPLINGS', 'Kanit-ExtraBold.ttf', (360, 110, 990, 196)), (220, 40, 30)); s.paint(T(s, '6 FOR ¥480 · HANDMADE DAILY', 'Kanit-Medium.ttf', (360, 202, 990, 240)), (60, 50, 40))
    else: s.paint(V(s, '餃子', JP_ROUND, (30, 60, 226, 960)), (220, 40, 30))
    return s.peel(0, .16).lightbox((255, 240, 220), .55, 2), .78
def video(s, v):
    s.base('acrylic', (40, 90, 160))
    if not v:
        s.paint(SH(s, 'fill', (0, 150, W, 200)), (230, 50, 90)); s.paint(T(s, 'ECHO VIDEO', 'RussoOne-Regular.ttf', (60, 26, 964, 146)), (250, 230, 120))
        s.paint(T(s, 'RENTAL · GAMES · ビデオ', JP_MED, (200, 154, 824, 196)), (255, 255, 255))
    else: s.paint(V(s, 'VIDEO', 'RussoOne-Regular.ttf', (40, 50, 216, 970)), (250, 230, 120))
    return s.lightbox((255, 235, 200), .75, 3).crack(3), .95
def radio(s, v):
    s.base('paint', (20, 16, 12))
    if not v:
        s.led(T(s, 'SOFT SIGNAL', 'Silkscreen-Bold.ttf', (40, 30, 984, 140)), (255, 160, 30), 6); s.led(T(s, 'RADIO · REPAIR · 87.6', 'Silkscreen-Regular.ttf', (120, 160, 904, 226)), (255, 80, 40), 6)
    else: s.led(V(s, 'RADIO', 'Silkscreen-Bold.ttf', (30, 50, 226, 970)), (255, 160, 30), 6)
    return s.frame((90, 80, 70), 8), .4
def fieldwork(s, v):
    s.base('wood', (90, 64, 40))
    if not v:
        s.channel(T(s, 'FIELDWORK', 'Oswald-Var.ttf:Light', (70, 30, 954, 170), track=.2), (226, 214, 190), (70, 60, 50), 3, lit=False)
        s.paint(T(s, 'OUTFITTERS · EST. 2041', 'BarlowCondensed-Medium.ttf', (260, 182, 764, 226), track=.3), (226, 214, 190))
    else: s.channel(V(s, 'FIELD', 'Oswald-Var.ttf:Light', (40, 60, 216, 960)), (226, 214, 190), (70, 60, 50), 3, lit=False)
    s.lamps(3 if not v else 2)
    return s, .5
def pawn(s, v):
    s.base('paint', (238, 236, 228))
    if not v:
        s.paint(SH(s, 'disc', (40, 28, 240, 228)), (20, 20, 20)); s.paint(T(s, '質', JP_GOTH, (70, 50, 210, 206)), (238, 236, 228))
        s.paint(T(s, '質屋  PAWN', JP_GOTH, (280, 40, 990, 160)), (20, 20, 20)); s.paint(T(s, 'GOLD · WATCHES · CAMERAS  買取', JP_GOTH, (280, 172, 990, 222)), (190, 30, 30))
        s.stickers(4)
    else: s.paint(SH(s, 'disc', (28, 28, 228, 228)), (20, 20, 20)); s.paint(T(s, '質', JP_GOTH, (58, 58, 198, 198)), (238, 236, 228)); s.paint(V(s, '質屋', JP_GOTH, (40, 290, 216, 980)), (20, 20, 20))
    s.kind = 'metal'; return s.screws(14), .85
def bloom(s, v):
    s.base('glass', (0, 0, 0))
    if not v:
        m = T(s, 'Bloom', 'Teko-Var.ttf:Light', (220, 10, 804, 186), track=.1); s.shadow(m, 2, 2, .8, 1); s.paint(m, (214, 170, 80))
        s.paint(T(s, 'FLORIST & PLANTS', 'Teko-Var.ttf:Medium', (330, 190, 694, 240), track=.3), (214, 170, 80))
        s.paint(SH(s, 'star', (110, 70, 200, 160)), (214, 170, 80)); s.paint(SH(s, 'star', (824, 70, 914, 160)), (214, 170, 80))
    else: s.paint(V(s, 'BLOOM', 'Teko-Var.ttf:Medium', (40, 50, 216, 970)), (214, 170, 80))
    s.kind = 'paint'; return s, .3
def mercury(s, v):
    s.base('metal', (130, 132, 128))
    if not v:
        yy, xx = np.mgrid[0:s.h, 0:s.w]; stripe = ((((xx + yy) // 30) % 2) == 0).astype(np.float32); band = ((yy < 40 * s.sy) | (yy >= s.h - 40 * s.sy)).astype(np.float32)
        s.paint((stripe * band)[..., None], (240, 170, 20)); s.paint(((1 - stripe) * band)[..., None], (20, 20, 20))
        s.paint(T(s, 'MERCURY LIFT REPAIR', 'ChakraPetch-Bold.ttf', (50, 56, 974, 160), track=.03), (240, 110, 20), rough=.12)
        s.paint(T(s, 'ELEVATORS · HOISTS · 24H CALL OUT', 'ChakraPetch-SemiBold.ttf', (150, 164, 874, 206), track=.08), (20, 20, 20))
    else: s.paint(V(s, 'LIFTS', 'ChakraPetch-Bold.ttf', (40, 50, 216, 970)), (240, 110, 20), rough=.25)
    s.lamps(3 if not v else 2)
    s.lamps(3 if not v else 2)
    return s.screws(), .82
def kissaten(s, v):
    s.base('paint', (236, 222, 190))
    if not v:
        s.paint(SH(s, 'rrect', (16, 16, W - 16, H - 16), width=6), (90, 50, 30))
        s.paint(T(s, '喫茶 すみ', JP_ROCK, (50, 30, 600, 226)), (90, 50, 30)); s.paint(T(s, 'KISSATEN SUMI', 'BarlowCondensed-SemiBold.ttf', (630, 60, 980, 140), track=.1), (160, 60, 40))
        s.paint(T(s, 'COFFEE · CAKE · ナポリタン', JP_MED, (630, 150, 980, 200)), (90, 50, 30))
    else: s.paint(V(s, '喫茶すみ', JP_ROCK, (40, 40, 216, 990)), (90, 50, 30))
    s.kind = 'metal'; return s.screws(32, rr=6), .7
def orbit(s, v):
    s.base('paint', (18, 22, 40))
    if not v:
        s.channel(T(s, 'ORBIT AUDIO', 'RubikMonoOne-Regular.ttf', (60, 40, 964, 170)), (130, 200, 255), (30, 50, 90), 6, deadletter=True, light=(110, 180, 255))
        s.paint(T(s, 'SPEAKERS · VINYL · REPAIRS', 'BarlowCondensed-SemiBold.ttf', (300, 188, 724, 230), track=.2), (130, 200, 255))
    else: s.channel(V(s, 'AUDIO', 'RubikMonoOne-Regular.ttf', (40, 50, 216, 970)), (130, 200, 255), (30, 50, 90), 5, light=(110, 180, 255))
    s.lamps(3 if not v else 2)
    return s, .5
def daybreak(s, v):
    s.base('metal', (24, 18, 14))
    if not v:
        s.neon(T(s, 'ラーメン', JP_ROUND, (40, 30, 380, 170)), (255, 140, 30), 3); s.neon(T(s, 'DAYBREAK NOODLES', 'Teko-Var.ttf:Medium', (400, 34, 990, 166), track=.04), (255, 230, 140), 3, dead=.06)
        s.paint(T(s, 'OPEN TIL DAWN', 'Teko-Var.ttf:Medium', (420, 180, 790, 236), track=.2), (200, 150, 110))
    else: s.neon(V(s, 'ラーメン', JP_ROUND, (40, 60, 216, 960)), (255, 140, 30), 3)
    return s, .4

SHAPES = {
    'yamada': ((1024, 256), 4.2, 'board', (256, 1024), 3.6), 'chens': ((1024, 200), 4.6, 'raised', (200, 1024), 2.4),
    'pachinko': ((1024, 256), 5.2, 'board', (256, 768), 3.2), 'ramen': ((640, 256), 2.4, 'projecting', (256, 1024), 2.8),
    'northstar': ((512, 256), 1.5, 'projecting', (256, 640), 1.6), 'laundry': ((640, 200), 2.6, 'board', (200, 768), 2.2),
    'nocturne': ((640, 256), 2.2, 'letters', (160, 768), 2.0), 'mori': ((1024, 256), 5.6, 'raised', (256, 1024), 3.0),
    'volt': ((512, 256), 1.3, 'projecting', (200, 640), 1.4), 'sushi': ((768, 256), 2.6, 'board', (256, 768), 2.0),
    'pho': ((768, 256), 3.4, 'raised', (256, 1024), 2.6), 'vera': ((1024, 256), 3.0, 'letters', (160, 640), 1.5),
    'dusk': ((1024, 256), 4.6, 'raised', (256, 1024), 4.2), 'dragon': ((1024, 256), 3.8, 'board', (256, 1024), 3.4),
    'mart': ((1024, 180), 3.6, 'board', (256, 768), 2.2), 'fixit': ((640, 256), 1.8, 'plaque', (200, 640), 1.4),
    'karaoke': ((768, 256), 3.4, 'letters', (256, 1024), 3.8), 'dental': ((512, 256), 1.1, 'plaque', (200, 640), 1.6),
    'ferry': ((1024, 256), 3.6, 'raised', (200, 768), 2.0), 'grill': ((1024, 200), 3.6, 'letters', (256, 768), 2.4),
    'cinema': ((1024, 256), 5.6, 'raised', (256, 1024), 4.6), 'tattoo': ((512, 256), 1.6, 'plaque', (160, 768), 1.8),
    'dumpling': ((768, 256), 2.8, 'board', (256, 640), 1.6), 'video': ((1024, 220), 3.4, 'board', (256, 1024), 2.8),
    'radio': ((768, 160), 2.6, 'board', (200, 768), 1.8), 'fieldwork': ((1024, 160), 3.2, 'letters', (160, 768), 1.6),
    'pawn': ((512, 256), 1.8, 'projecting', (256, 1024), 3.0), 'bloom': ((768, 256), 2.2, 'plaque', (200, 768), 1.8),
    'mercury': ((1024, 180), 4.0, 'board', (200, 768), 2.0), 'kissaten': ((512, 256), 1.4, 'projecting', (200, 768), 1.8),
    'orbit': ((1024, 200), 3.4, 'letters', (256, 1024), 2.6), 'daybreak': ((1024, 256), 3.6, 'raised', (256, 1024), 3.2),
}
# ---- digital rewrites (the city runs on screens; the old analogue signs that survive are relics)
def yamada(s, v):
    s.base('metal', (30, 30, 34)); L = grad(s, (230, 20, 40), (120, 0, 60))
    if not v:
        L = lay(L, SH(s, 'fill', (0, 190, W, H)), (10, 10, 20)); L = lay(L, T(s, '山田電機', JP_BOLD, (30, 26, 560, 186)), (255, 255, 255))
        L = lay(L, T(s, 'YAMADA DENKI', 'Orbitron-Var.ttf:Bold', (580, 40, 1000, 110)), (255, 230, 80)); L = lay(L, T(s, '8K TV ¥19,800  ▶  NEURAL BUDS  ▶  DRONES', 'Rajdhani-Bold.ttf', (20, 196, 1004, 244)), (80, 230, 255))
        L = lay(L, T(s, '-40% OFF', 'Kanit-Black.ttf', (600, 118, 1000, 184)), (255, 255, 255))
    else: L = lay(L, V(s, '山田電機', JP_BOLD, (30, 40, 226, 980)), (255, 255, 255))
    return s.screen(L, glitch=3, dead=2).frame((40, 40, 44), 8), .45
def northstar(s, v):
    s.base('paint', (14, 16, 16))
    if not v:
        s.led(SH(s, 'cross', (24, 30, 210, 226)), (60, 255, 120), 9)
        L = layer(s, (4, 30, 20)); L = lay(L, T(s, 'NORTHSTAR', 'BarlowCondensed-SemiBold.ttf', (240, 30, 1000, 150), align='l', track=.06), (210, 255, 230))
        L = lay(L, T(s, 'PHARMACY 薬局 · 24H · STIM · ANTIVIRAL', 'BarlowCondensed-Medium.ttf', (244, 165, 1000, 220), align='l'), (90, 255, 160))
        m = SH(s, 'fill', (230, 0, W, H)); s.e += L * m * 1.4; s.a = np.clip(s.a * (1 - m) + (C((8, 20, 14)) + L * .4) * m, 0, 1)
    else: s.led(SH(s, 'cross', (40, 40, 216, 216)), (60, 255, 120), 9); s.led(V(s, '薬局', JP_MED, (40, 280, 216, 980)), (200, 255, 220), 8)
    return s.frame((60, 64, 64), 6), .3
def laundry(s, v):
    s.base('metal', (180, 184, 188)); L = grad(s, (20, 80, 200), (10, 20, 70))
    if not v:
        L = lay(L, SH(s, 'disc', (40, 50, 200, 210)), (255, 200, 40)); L = lay(L, T(s, '¥', 'Righteous-Regular.ttf', (70, 70, 170, 190)), (20, 50, 140))
        L = lay(L, T(s, 'Lucky Coin', 'Righteous-Regular.ttf', (230, 26, 990, 140)), (255, 255, 255)); L = lay(L, T(s, 'WASHERS 07 FREE   DRYERS 02 FREE', 'Silkscreen-Regular.ttf', (240, 160, 980, 210)), (120, 255, 200))
    else: L = lay(L, V(s, 'ランドリー', JP_ROUND, (40, 50, 216, 980)), (255, 255, 255))
    return s.screen(L, glitch=1, dead=1, pitch=3).frame((150, 154, 160), 10).screws(18), .55
def pho(s, v):
    s.base('metal', (24, 24, 24)); L = layer(s, (250, 205, 30))
    if not v:
        L = lay(L, SH(s, 'fill', (0, 0, 330, H)), (200, 20, 30)); L = lay(L, T(s, 'PHO', 'ArchivoBlack-Regular.ttf', (20, 30, 310, 160)), (255, 255, 255))
        L = lay(L, T(s, '88', 'ArchivoBlack-Regular.ttf', (90, 160, 250, 236)), (250, 210, 40)); L = lay(L, SH(s, 'bowl', (370, 40, 560, 230)), (120, 40, 20))
        L = lay(L, T(s, 'NOODLE HOUSE', 'ArchivoBlack-Regular.ttf', (580, 40, 1000, 120)), (190, 20, 30)); L = lay(L, T(s, 'BUN · COM · BANH MI', 'BarlowCondensed-Bold.ttf', (590, 140, 1000, 200)), (40, 20, 10))
    else: L = lay(L, SH(s, 'fill', (0, 0, 256, 1024)), (200, 20, 30)); L = lay(L, V(s, 'PHO88', 'ArchivoBlack-Regular.ttf', (30, 40, 226, 990)), (255, 255, 255))
    return s.screen(L, glitch=4, dead=2, bright=1.2).frame((30, 30, 30), 8), .7
def mart(s, v):
    s.base('acrylic', (240, 240, 238))
    if not v:
        s.paint(T(s, '24H', 'Kanit-Black.ttf', (30, 16, 280, 120)), (240, 110, 20)); s.paint(T(s, 'DAILY MART', 'Kanit-Bold.ttf', (300, 20, 1000, 116)), (30, 90, 200)); s.lightbox((245, 250, 255), .9, 3)
        L = grad(s, (255, 120, 20), (20, 140, 255), vertical=False); L = lay(L, T(s, 'HOT ONIGIRI ¥120 · RATION CARDS ACCEPTED · 水 2L ¥90', 'Rajdhani-Bold.ttf', (20, 130, 1004, 176)), (255, 255, 255))
        m = SH(s, 'fill', (0, 124, W, H)); s.a = s.a * (1 - m); s.e *= (1 - m)
        sub = Sign(s.w, s.h, s.seed + 5); sub.screen(L, glitch=2, dead=1); s.a += sub.a * m; s.e += sub.e * m
    else:
        s.paint(SH(s, 'fill', (0, 0, 256, 220)), (240, 110, 20)); s.paint(T(s, '24H', 'Kanit-Black.ttf', (20, 40, 236, 180)), (255, 255, 255)); s.paint(V(s, 'MART', 'Kanit-Bold.ttf', (40, 260, 216, 990)), (30, 90, 200)); s.lightbox((245, 250, 255), .9, 3)
    return s, .2
def dental(s, v):
    s.base('glass', (0, 0, 0)); L = layer(s)
    if not v:
        L = lay(L, SH(s, 'tooth', (40, 40, 210, 216)), (90, 230, 255)); L = lay(L, T(s, 'DR. KIM', 'Michroma-Regular.ttf', (240, 40, 980, 140), align='l', track=.08), (180, 245, 255))
        L = lay(L, T(s, 'DENTAL · IMPLANTS · 歯科 · 2F', JP_MED, (244, 160, 980, 210), align='l', track=.1), (90, 200, 255))
    else: L = lay(L, SH(s, 'tooth', (40, 40, 216, 216)), (90, 230, 255)); L = lay(L, V(s, '歯科', JP_MED, (40, 280, 216, 980)), (180, 245, 255))
    return s.holo(L), .3
def ferry(s, v):
    s.base('paint', (12, 12, 12))
    if not v:
        s.led(T(s, 'BAY SIX FERRIES', 'Silkscreen-Bold.ttf', (30, 10, 994, 70)), (255, 170, 30), 6)
        s.led(T(s, '06 SOUTH DOCKS    23:40  ON TIME', 'Silkscreen-Regular.ttf', (30, 84, 994, 124)), (255, 200, 80), 5)
        s.led(T(s, '09 ESTUARY LOOP   23:55  DELAYED', 'Silkscreen-Regular.ttf', (30, 128, 994, 168)), (255, 80, 40), 5)
        s.led(T(s, '渡船  TICKETS AT WINDOW 3', 'DotGothic16.ttf', (30, 176, 994, 232)), (255, 170, 30), 5)
    else: s.led(V(s, 'FERRY', 'Silkscreen-Bold.ttf', (30, 50, 226, 970)), (255, 170, 30), 7)
    return s.frame((70, 70, 74), 8).screws(14), .6
def mercury(s, v):
    s.base('metal', (60, 62, 60))
    if not v:
        yy, xx = np.mgrid[0:s.h, 0:s.w]; stripe = ((((xx + yy) // 30) % 2) == 0).astype(np.float32); band = ((yy < 34 * s.sy) | (yy >= s.h - 34 * s.sy)).astype(np.float32)
        s.paint((stripe * band)[..., None], (240, 170, 20)); s.paint(((1 - stripe) * band)[..., None], (20, 20, 20))
        s.paint(SH(s, 'fill', (0, 34, W, H - 34)), (8, 8, 8))
        s.led(T(s, 'MERCURY LIFT REPAIR', 'Silkscreen-Bold.ttf', (30, 44, 994, 128)), (255, 150, 20), 6); s.led(T(s, 'ELEVATORS · HOISTS · 24H CALL OUT ▶', 'Silkscreen-Regular.ttf', (30, 138, 994, 182)), (255, 90, 30), 5)
    else: s.paint(SH(s, 'fill', (0, 0, 256, 1024)), (8, 8, 8)); s.led(V(s, 'LIFTS', 'Silkscreen-Bold.ttf', (30, 50, 226, 970)), (255, 150, 20), 7)
    return s.screws(), .75
def fieldwork(s, v):
    s.base('metal', (40, 36, 34)); L = layer(s)
    if not v:
        L = lay(L, T(s, 'FIELDWORK', 'Oswald-Var.ttf:Light', (70, 20, 954, 150), track=.2), (255, 190, 120)); L = lay(L, T(s, 'OUTFITTERS · FILTERS · RAIN SHELLS', 'BarlowCondensed-Medium.ttf', (160, 160, 864, 210), track=.2), (255, 150, 90))
    else: L = lay(L, V(s, 'FIELD', 'Oswald-Var.ttf:Light', (40, 60, 216, 960)), (255, 190, 120))
    return s.holo(L, 2.0, (255, 160, 90)), .5
def bloom(s, v):
    s.base('glass', (0, 0, 0)); L = layer(s)
    if not v:
        L = lay(L, T(s, 'Bloom', 'Teko-Var.ttf:Light', (220, 6, 804, 180), track=.1), (120, 255, 150)); L = lay(L, T(s, 'GENE-SAFE SEEDS · PLANTS', 'Teko-Var.ttf:Medium', (280, 184, 744, 236), track=.3), (90, 255, 200))
        L = lay(L, SH(s, 'star', (110, 60, 200, 150)), (120, 255, 150)); L = lay(L, SH(s, 'star', (824, 60, 914, 150)), (120, 255, 150))
    else: L = lay(L, V(s, 'BLOOM', 'Teko-Var.ttf:Medium', (40, 50, 216, 970)), (120, 255, 150))
    return s.holo(L, 2.0, (120, 255, 160)), .35
def cinema(s, v):
    s.base('metal', (26, 24, 24)); L = grad(s, (20, 10, 40), (200, 40, 90), vertical=False)
    if not v:
        L = lay(L, T(s, 'PARALLAX', 'Orbitron-Var.ttf:Black', (40, 20, 600, 120), track=.15), (255, 220, 140))
        L = lay(L, T(s, 'LAST CITY', 'Anton-Regular.ttf', (40, 130, 600, 236)), (255, 255, 255)); L = lay(L, SH(s, 'disc', (650, 30, 850, 230)), (255, 180, 60)); L = lay(L, SH(s, 'disc', (690, 60, 820, 200)), (60, 10, 40))
        L = lay(L, T(s, '23:15 · 映画', JP_MED, (860, 90, 1000, 170)), (255, 255, 255))
        s.screen(L, glitch=3, dead=2); s.bulbs((14, 14, W - 14, H - 14), spacing=34, dead=.3, r=5)
    else: L = lay(L, V(s, 'CINEMA', 'Orbitron-Var.ttf:Black', (40, 50, 216, 970)), (255, 220, 140)); s.screen(L, glitch=3)
    return s, .6

BRANDS = [yamada, chens, pachinko, ramen, northstar, laundry, nocturne, mori, volt, sushi, pho, vera, dusk, dragon, mart, fixit,
          karaoke, dental, ferry, grill, cinema, tattoo, dumpling, video, radio, fieldwork, pawn, bloom, mercury, kissaten, orbit, daybreak]
assert len(BRANDS) == 32
SIZE = 4096
atlas = np.zeros((SIZE, SIZE, 3), np.float32); emis = np.zeros((SIZE, SIZE, 3), np.float32)
only = sys.argv[3] if len(sys.argv) > 3 else None
import json
table = []
for i, fn in enumerate(BRANDS):
    (fw, fh), width_m, mount, (bw, bh), blade_m = SHAPES[fn.__name__]
    entry = {'name': fn.__name__, 'width': width_m, 'mount': mount, 'bladeH': blade_m}
    for vert in (False, True):
        W, H = (256, 1024) if vert else (1024, 256)
        cw, ch = (bw, bh) if vert else (fw, fh)
        if only and fn.__name__ != only: continue
        s = Sign(cw, ch, 1000 + i * 7 + vert); s.sx, s.sy = cw / W, ch / H
        s, age = fn(s, vert); s.done(age)
        x, y = ((i % 16) * 256, SIZE // 2 + (i // 16) * 1024) if vert else ((i % 4) * 1024, (i // 4) * 256)
        atlas[y:y + ch, x:x + cw] = s.a; emis[y:y + ch, x:x + cw] = np.clip(s.e / 2.5, 0, 1)
        uv = [x / SIZE, 1 - (y + ch) / SIZE, (x + cw) / SIZE, 1 - y / SIZE]
        if vert: entry['blade'] = uv; entry['bladeAspect'] = cw / ch
        else: entry['uv'] = uv; entry['aspect'] = cw / ch
    table.append(entry)
    print(fn.__name__, end=' ', flush=True)
W, H = 1024, 256
json.dump({'shops': table}, open(os.path.join(OUT, 'Shops.json'), 'w'), indent=1)
Image.fromarray((atlas * 255).astype(np.uint8)).save(os.path.join(OUT, 'Shops.png'))
Image.fromarray((emis * 255).astype(np.uint8)).save(os.path.join(OUT, 'Shops_E.png'))
print('ok')
