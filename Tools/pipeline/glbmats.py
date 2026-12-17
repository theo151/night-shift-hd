# Pulls the PBR materials and textures out of the GLBs (Blender's FBX export lost them) for the Unity kit factory.
import json, struct, os, io, sys
import numpy as np
from PIL import Image
A = "NightShiftHD/NightShiftHD/Assets/ThirdParty"
jobs = [("_pipeline/glb/sci-fi-computer-terminal.glb", "SciFiTerminal", A + "/Facet64/SciFiTerminal_tex"),
        ("_pipeline/glb/mechanic-robot.glb", "MechanicRobot", A + "/Facet64/MechanicRobot_tex"),
        ("Assets/Characters/android-rigged.glb", "AndroidRigged", A + "/Characters/AndroidRigged_tex"),
        ("Assets/Characters/cyborg-rigged.glb", "CyborgRigged", A + "/Characters/CyborgRigged_tex")]
for src, name, out in jobs:
    b = open(src, "rb").read(); os.makedirs(out, exist_ok=True)
    jl = struct.unpack("<I", b[12:16])[0]; js = json.loads(b[20:20 + jl]); bin0 = 20 + jl + 8
    def img(i):
        im = js["images"][i]; bv = js["bufferViews"][im["bufferView"]]; o = bin0 + bv.get("byteOffset", 0)
        return Image.open(io.BytesIO(b[o:o + bv["byteLength"]]))
    def tex(t): return js["textures"][t["index"]]["source"] if t else None
    mats = {}
    for mi, m in enumerate(js.get("materials", [])):
        pbr = m.get("pbrMetallicRoughness", {}); key = m.get("name", f"Material_{mi}")
        safe = "".join(c if c.isalnum() or c in "_-" else "_" for c in key)
        d = {"base": pbr.get("baseColorFactor", [1, 1, 1, 1]), "metal": pbr.get("metallicFactor", 1), "rough": pbr.get("roughnessFactor", 1), "emit": m.get("emissiveFactor", [0, 0, 0])}
        bi = tex(pbr.get("baseColorTexture"))
        if bi is not None: img(bi).convert("RGBA").save(f"{out}/{safe}_basecolor.png"); d["baseTex"] = f"{safe}_basecolor.png"
        ni = tex(m.get("normalTexture"))
        if ni is not None: img(ni).convert("RGB").save(f"{out}/{safe}_normal.png"); d["normalTex"] = f"{safe}_normal.png"
        oi = tex(pbr.get("metallicRoughnessTexture")); ai = tex(m.get("occlusionTexture"))
        if oi is not None:
            orm = np.asarray(img(oi).convert("RGB")); ao = np.asarray(img(ai).convert("RGB"))[..., 0] if ai is not None else orm[..., 0]
            if ao.shape != orm.shape[:2]: ao = np.asarray(Image.fromarray(ao).resize(orm.shape[1::-1]))
            mask = np.dstack([orm[..., 2], ao, np.zeros_like(ao), 255 - orm[..., 1]]).astype(np.uint8)
            Image.fromarray(mask, "RGBA").save(f"{out}/{safe}_mask.png"); d["maskTex"] = f"{safe}_mask.png"
        ei = tex(m.get("emissiveTexture"))
        if ei is not None: img(ei).convert("RGB").save(f"{out}/{safe}_emissive.png"); d["emitTex"] = f"{safe}_emissive.png"
        mats[key] = d
    json.dump(mats, open(f"{out}/materials.json", "w"), indent=1)
    print(name, len(mats), [ (k, sorted(x for x in v if x.endswith('Tex'))) for k, v in mats.items()][:12])
