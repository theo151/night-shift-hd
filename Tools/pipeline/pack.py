import os, sys, glob, numpy as np
from PIL import Image
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
srcs = sys.argv[2:]
mats = {}
for d in srcs:
    for f in glob.glob(os.path.join(d, "*.png")):
        b = os.path.basename(f)[:-4]; m, k = b.rsplit("_", 1); mats.setdefault(m, {})[k] = f
def load(p, mode): 
    im = Image.open(p).convert(mode)
    if im.size != (2048, 2048) and max(im.size) > 2048: im = im.resize((2048, 2048), Image.LANCZOS)
    return im
done = 0
for m, maps in sorted(mats.items()):
    dst = lambda k: os.path.join(OUT, f"{m}_{k}.png")
    if os.path.exists(dst("mask")): done += 1; continue
    base = maps.get("basecolor")
    if base:
        im = load(base, "RGB")
        if "opacity" in maps:
            a = load(maps["opacity"], "L").resize(im.size); im = im.convert("RGBA"); im.putalpha(a)
        im.save(dst("basecolor"))
        size = im.size
    else: size = (1024, 1024)
    if "normal" in maps: load(maps["normal"], "RGB").save(dst("normal"))
    if "emissive" in maps: load(maps["emissive"], "RGB").save(dst("emissive"))
    def ch(k, default):
        if k in maps: return np.asarray(load(maps[k], "L").resize(size), dtype=np.uint8)
        return np.full((size[1], size[0]), default, np.uint8)
    met = ch("metallic", 0); ao = ch("ao", 255); rough = ch("roughness", 128)
    mask = np.dstack([met, ao, np.zeros_like(met), 255 - rough])
    Image.fromarray(mask, "RGBA").save(dst("mask"))
    done += 1
    print(done, m, flush=True)
print("DONE", done)
