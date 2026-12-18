# Packs a KitBash3D kit's texture folder for HDRP, keyed by the kit's .mtl material names:
#   <KIT>_<Mat>_basecolor.png (opacity in alpha when the kit has it), _normal.png, _emissive.png,
#   _mask.png (R metal, G AO, B 0, A smoothness from glossiness, or 1 - roughness). 2K max. Skips done materials.
# usage: kit_pack.py <KIT> <mtl> <texdir> <outdir> [budget_seconds]
import sys, os, re, time, glob
import numpy as np
from PIL import Image
kit, mtl, texdir, out = sys.argv[1:5]; budget = float(sys.argv[5]) if len(sys.argv) > 5 else 150
t0 = time.time(); os.makedirs(out, exist_ok=True)
mats = re.findall(r"^newmtl\s+(.+?)\s*$", open(mtl, errors="ignore").read(), re.M)
files = {os.path.basename(f).lower(): f for f in glob.glob(os.path.join(texdir, "**", "*.*"), recursive=True)}
def find(m, kinds):
    for k in kinds:
        for pre in ("kb3d_ntt_", "kb3d_nsh_", "kb3d_"):
            for ext in (".jpg", ".png", ".tga"):
                f = files.get(f"{pre}{m}_{k}{ext}".lower())
                if f: return f
    return None
def load(p, mode, size=None):
    im = Image.open(p).convert(mode)
    if max(im.size) > 2048: im = im.resize((2048, 2048) if im.size[0] == im.size[1] else (2048, int(2048 * im.size[1] / im.size[0])), Image.LANCZOS)
    if size and im.size != size: im = im.resize(size, Image.LANCZOS)
    return im
done = 0; missing = []
for m in mats:
    if time.time() - t0 > budget: break
    key = re.sub(r"[^A-Za-z0-9_]", "_", m)
    dst = lambda k: os.path.join(out, f"{kit}_{key}_{k}.png")
    if os.path.exists(dst("mask")): done += 1; continue
    bc = find(m, ["basecolor", "diffuse", "base_color", "albedo"])
    if not bc: missing.append(m); Image.new("RGBA", (4, 4), (0, 0, 0, 255)).save(dst("mask")); continue
    im = load(bc, "RGB"); size = im.size
    op = find(m, ["opacity"])
    if op: im = im.convert("RGBA"); im.putalpha(load(op, "L", size))
    im.save(dst("basecolor"))
    nm = find(m, ["normal", "altnormal"])
    if nm: load(nm, "RGB").save(dst("normal"))
    em = find(m, ["emissive", "emission"])
    if em: load(em, "RGB").save(dst("emissive"))
    half = (max(4, size[0] // 2), max(4, size[1] // 2))
    def ch(kinds, default, invert=False):
        f = find(m, kinds)
        if not f: return np.full((half[1], half[0]), default, np.uint8)
        a = np.asarray(load(f, "L", half), dtype=np.uint8)
        return 255 - a if invert else a
    met = ch(["metallic", "metalness"], 0)
    ao = ch(["ao", "ambient_occlusion"], 255)
    g = find(m, ["glossiness"])
    sm = ch(["glossiness"], 128) if g else ch(["roughness"], 128, invert=True)
    Image.fromarray(np.stack([met, ao, np.zeros_like(met), sm], -1), "RGBA").save(dst("mask"))
    done += 1
print(f"{kit}: {done}/{len(mats)} materials packed, missing {missing[:8]}, {time.time()-t0:.0f}s")
