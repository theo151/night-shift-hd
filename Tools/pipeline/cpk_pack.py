# Packs the Cyberpunk Mini Kit's material set for HDRP: a mask map per material (R metal, G AO, B 0, A smoothness),
# 1K, from the glossiness/roughness map Blender wires into each material; writes cpk.json for the Unity kit factory.
import json, os, re, numpy as np
from PIL import Image
P = r"/mnt/e" if False else os.path.expanduser("~/mnt/Night Shift V3 Project")
CPK = P + "/NightShiftHD/NightShiftHD/Assets/ThirdParty/KB3D/CPK"; TEX = CPK + "/Tex"
SRC = P + "/Assets/Models/Kitbash3D – Mini Kit Cyberpunk"
mats = json.load(open(P + "/_pipeline/cpk_mats.json"))["materials"]
def key(n): return re.sub(r"[^A-Za-z0-9_]", "_", n)
def find(f):
    p = os.path.join(TEX, f)
    if os.path.exists(p): return p
    for root, _, files in os.walk(SRC):
        if f in files: return os.path.join(root, f)
out = {}
for name, d in mats.items():
    k = key(name); low = name.lower(); e = {}
    metal = .75 if any(w in low for w in ("metal", "steel", "mullion", "railing", "cyberpunk")) else 0
    if "base" in d and find(d["base"]): e["base"] = d["base"]
    else: e["color"] = d.get("base_v", [.5, .5, .5, 1])[:3]
    if "normal" in d and find(d["normal"]):
        e["normal"] = d["normal"]; e["bump"] = not ("normal" in d["normal"].lower())
    sm = None
    if "rough" in d and find(d["rough"]):
        g = Image.open(find(d["rough"])).convert("L").resize((1024, 1024))
        a = np.asarray(g, dtype=np.float32) / 255
        if not d.get("rough_invert", True): a = 1 - a
        if not any(w in d["rough"].lower() for w in ("gloss", "rough")): a = .25 + a * .45   # a diffuse or bump map standing in: keep it mid
        sm = (np.clip(a, 0, 1) * 255).astype(np.uint8)
    else:
        sm = np.full((64, 64), int(255 * (1 - d.get("rough_v", .5))), np.uint8)
    h, w = sm.shape
    mask = np.stack([np.full((h, w), int(metal * 255), np.uint8), np.full((h, w), 255, np.uint8), np.zeros((h, w), np.uint8), sm], -1)
    Image.fromarray(mask, "RGBA").save(f"{TEX}/{k}_cpkmask.png"); e["mask"] = f"{k}_cpkmask.png"
    e["glass"] = any(w in low for w in ("glass", "gls", "window", "material__25", "material #25"))
    e["glow"] = any(w in low for w in ("emissive", "signs_lights", "light"))
    out[k] = e
    for f in (e.get("base"), e.get("normal")):
        if f and not os.path.exists(os.path.join(TEX, f)):
            import shutil; shutil.copy2(find(f), os.path.join(TEX, f))
json.dump(out, open(CPK + "/cpk.json", "w"), indent=1)
print(len(out), "materials;", len(os.listdir(TEX)), "files in Tex")
