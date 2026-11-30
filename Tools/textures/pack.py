# pack a baked set: <dir>/<p>_a,_n,_r,_ao,_metal.png -> project Tex <p>_a, <p>_n, <p>_m (R metal, G AO, B 0, A smooth)
import sys
from PIL import Image; import numpy as np
d, p, T = sys.argv[1], sys.argv[2], '/home/claude/nshd/proj/Assets/Art/Tex/'
Image.open(f'{d}/{p}_a.png').convert('RGB').save(T + p + '_a.png', optimize=True)
n = np.asarray(Image.open(f'{d}/{p}_n.png'))
if n.dtype != np.uint8: n = (n / 257).astype(np.uint8)
Image.fromarray(n[..., :3]).save(T + p + '_n.png', optimize=True)
def g(f):
    x = np.asarray(Image.open(f)).astype(np.float64)
    if x.ndim == 3: x = x[..., 0]
    return x / (65535 if x.max() > 255 else 255)
r, ao, me = g(f'{d}/{p}_r.png'), g(f'{d}/{p}_ao.png'), g(f'{d}/{p}_metal.png')
Image.fromarray((np.clip(np.dstack([me, ao, np.zeros_like(me), 1 - r]), 0, 1) * 255).astype(np.uint8), 'RGBA').save(T + p + '_m.png', optimize=True)
print('packed', p)
