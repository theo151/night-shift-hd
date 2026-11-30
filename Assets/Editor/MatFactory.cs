using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Creates every HDRP material as an asset under Resources/Mats (so the player build compiles exactly the variants we
    /// use): one per material in each NSM model header, plus the hand-tuned city library (PBR texture sets, glass with
    /// interior atlases, neon signs, lamps, road paint) and the FX materials (rain, steam, beacons, holograms).
    /// Emission is in nits; the night exposure (Look.cs) puts ~10 nits at white, so neon (200+) blooms.
    /// </summary>
    public static class MatFactory
    {
        const string Root = "Assets/Resources/Mats";
        const float EmitNitsPerBlender = 26f;
        static Shader lit, unlit;

        public static void BuildAll()
        {
            lit = Shader.Find("HDRP/Lit"); unlit = Shader.Find("HDRP/Unlit");
            if (lit == null) { Debug.LogError("[NightShift] HDRP/Lit not found"); return; }
            Directory.CreateDirectory(Root);
            var def = Get("Default", lit); SetBase(def, new Color(.5f, .5f, .5f)); def.SetFloat("_Smoothness", .4f); Done(def);
            foreach (var f in Directory.GetFiles("Assets/Resources/Models", "*.bytes")) ModelMats(f);
            CityMats();
            AssetDatabase.SaveAssets();
            Debug.Log("[NightShift] materials built");
        }

        static Material Get(string rel, Shader sh)
        {
            var p = Root + "/" + rel + ".mat"; Directory.CreateDirectory(Path.GetDirectoryName(p));
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            else if (m.shader != sh) m.shader = sh;
            m.enableInstancing = true;
            return m;
        }
        static void Done(Material m) { HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); }
        static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Tex/" + name + ".png");
        static void SetBase(Material m, Color linear, float alpha = 1) { var g = linear.gamma; g.a = alpha; m.SetColor("_BaseColor", g); }
        static void Emissive(Material m, Color linearColor, float nits, Texture2D map = null)
        {
            float mx = Mathf.Max(linearColor.r, Mathf.Max(linearColor.g, linearColor.b)); if (mx <= 0) return;
            var ldr = new Color(linearColor.r / mx, linearColor.g / mx, linearColor.b / mx);
            if (map != null) m.SetTexture("_EmissiveColorMap", map);
            HDMaterial.SetUseEmissiveIntensity(m, true);
            HDMaterial.SetEmissiveColor(m, ldr.gamma);
            HDMaterial.SetEmissiveIntensity(m, nits, EmissiveIntensityUnit.Nits);
        }

        static void ModelMats(string file)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var h = Nsm.Header(File.ReadAllBytes(file), out _);
            foreach (var mi in Nsm.ReadMats(h).Values)
            {
                var m = Get(name + "/" + Mats.Clean(mi.name), lit);
                var n = mi.name.ToLowerInvariant();
                bool glass = n.Contains("glass") || n == "lens" || n == "frost" || n == "shades";
                SetBase(m, mi.baseLin, glass ? Mathf.Min(mi.alpha, .35f) : 1);
                m.SetFloat("_Metallic", Mathf.Clamp01(mi.metal));
                m.SetFloat("_Smoothness", Mathf.Clamp(1 - mi.rough, 0, .97f));
                m.SetTexture("_BaseColorMap", null); m.SetTexture("_EmissiveColorMap", null);
                if (mi.coat > 0) m.SetFloat("_CoatMask", Mathf.Clamp01(mi.coat));
                if (!string.IsNullOrEmpty(mi.tex))
                {
                    var t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Tex/chars/" + mi.tex + ".png");
                    if (t != null) { m.SetTexture("_BaseColorMap", t); SetBase(m, Color.white); }
                }
                if (glass) { HDMaterial.SetSurfaceType(m, true); m.SetFloat("_Smoothness", .96f); m.SetFloat("_Metallic", 0); }
                if (mi.name == "Paint" || mi.name == "Accent" || mi.name == "Stripe") { m.SetFloat("_CoatMask", 1); m.SetFloat("_Smoothness", .9f); m.SetFloat("_Metallic", .45f); }
                if (mi.name == "Chrome" || mi.name == "Rim") { m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", .93f); }
                float e = Mathf.Max(mi.emit.r, Mathf.Max(mi.emit.g, mi.emit.b));
                if (e > 0.001f) Emissive(m, mi.emit, e * EmitNitsPerBlender);
                if (name == "cab" && mi.name == "SignFace") { var st = Tex("cabsign"); if (st != null) { m.SetTexture("_BaseColorMap", st); SetBase(m, new Color(.2f, .2f, .2f)); Emissive(m, Color.white, 160, st); } }
                Done(m);
            }
        }

        // texture sets: name, metres covered by one tile
        static readonly (string tex, float metres)[] Sets = { ("concrete", 2), ("render", 2), ("tile", 1), ("metal", 2), ("brick", 1), ("shutter", 1), ("asphalt", 4), ("paving", 2), ("wood", 1), ("kerb", 1) };

        static Material Pbr(string matName, string tex, float metres, Color tint, float normalScale = 1, float smoothMax = 1)
        {
            var m = Get("City/" + matName, lit);
            SetBase(m, tint);
            var a = Tex(tex + "_a"); var nn = Tex(tex + "_n"); var mm = Tex(tex + "_m");
            m.SetTexture("_BaseColorMap", a); m.SetTexture("_NormalMap", nn); m.SetTexture("_MaskMap", mm);
            m.SetFloat("_NormalScale", normalScale);
            m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", smoothMax);
            m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
            m.SetTextureScale("_BaseColorMap", Vector2.one / metres);
            Done(m); return m;
        }
        static Material Plain(string matName, Color lin, float metal, float smooth)
        {
            var m = Get("City/" + matName, lit); SetBase(m, lin); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            m.SetTexture("_BaseColorMap", null); m.SetTexture("_NormalMap", null); m.SetTexture("_MaskMap", null); Done(m); return m;
        }
        static Material Glow(string matName, Color lin, float nits, float smooth = .5f)
        {
            var m = Plain(matName, lin * .3f, 0, smooth); Emissive(m, lin, nits); Done(m); return m;
        }
        static Material Glass(string matName, string emitTex, float nits, Color tint)
        {
            var m = Get("City/" + matName, lit); SetBase(m, new Color(.012f, .013f, .016f)); m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", .94f);
            m.SetTexture("_BaseColorMap", null); m.SetTexture("_NormalMap", null); m.SetTexture("_MaskMap", null);
            if (emitTex != null) Emissive(m, tint, nits, Tex(emitTex));
            Done(m); return m;
        }
        static Material Fx(string matName, string tex, Color lin, float intensity, bool additive)
        {
            var m = Get("City/" + matName, unlit);
            HDMaterial.SetSurfaceType(m, true);
            m.SetFloat("_BlendMode", additive ? 1 : 0);   // 0 alpha, 1 additive
            m.SetColor("_UnlitColor", (lin * intensity).gamma);
            var t = Tex(tex); if (t != null) m.SetTexture("_UnlitColorMap", t);
            m.SetFloat("_DoubleSidedEnable", 1);
            m.SetFloat("_TransparentWritingMotionVec", 0);
            Done(m); return m;
        }

        static void CityMats()
        {
            // walls (tinted per building through a property block; base tint here is neutral)
            Pbr("Wall_tile", "tile", 4, new Color(.9f, .9f, .88f), .6f);
            Pbr("Wall_render", "render", 4, new Color(.85f, .83f, .8f));
            Pbr("Wall_concrete", "concrete", 4, new Color(.8f, .8f, .8f), 1.2f);
            Pbr("Wall_brick", "brick", 4, new Color(1, 1, 1), 1.0f);
            Pbr("Wall_metal", "metal", 2, new Color(.75f, .78f, .8f), .8f);
            Pbr("Trim", "concrete", 4, new Color(.62f, .6f, .57f), .8f);
            Pbr("Shutter", "shutter", 1, new Color(.8f, .8f, .82f), 1.2f);
            Pbr("Wood", "wood", 1, new Color(1, .95f, .9f));
            Pbr("Asphalt", "asphalt", 4, new Color(1, 1, 1), 1.0f);
            Pbr("Paving", "paving", 2, new Color(.9f, .9f, .9f), 1.0f, .85f);
            Pbr("Kerb", "kerb", 1, new Color(.85f, .85f, .85f));
            Plain("Frame", new Color(.18f, .19f, .2f), .9f, .6f);
            Plain("Metal", new Color(.05f, .05f, .055f), .7f, .45f);
            Plain("Dark", new Color(.015f, .015f, .017f), 0, .2f);
            Plain("Fascia", new Color(.02f, .02f, .025f), .5f, .5f);
            Plain("Cloth", new Color(.45f, .05f, .04f), 0, .1f);
            Plain("ClothBlue", new Color(.04f, .07f, .25f), 0, .1f);
            Plain("Cable", new Color(.01f, .01f, .01f), .2f, .5f);
            Plain("PaintWhite", new Color(.55f, .55f, .52f), 0, .55f);
            Plain("PaintYellow", new Color(.6f, .42f, .08f), 0, .55f);
            Plain("Roof", new Color(.12f, .12f, .12f), 0, .35f);
            Glow("Lamp", new Color(1f, .78f, .5f), 900);
            Glow("LampCool", new Color(.8f, .9f, 1f), 700);
            Glow("Lantern", new Color(1f, .32f, .1f), 160, .3f);
            Glow("LanternW", new Color(1f, .85f, .6f), 140, .3f);
            Glow("Beacon", new Color(.2f, .9f, 1f), 300);
            Glow("Aircraft", new Color(1f, .05f, .03f), 600);
            // windows: interiors atlas as emission (lit / dim) and plain reflective glass
            Glass("WinLit", "interiors", 45, new Color(1, .95f, .88f));
            Glass("WinDim", "interiors", 12, new Color(1, .9f, .8f));
            Glass("WinDark", null, 0, Color.black);
            Glass("ShopGlass", "interiors", 110, Color.white);
            // neon signs: the HD atlas from the web build (Resources/Data/signs.json holds the slot rectangles)
            var sign = Get("City/Sign", lit); var st = Tex("signs");
            SetBase(sign, new Color(.22f, .22f, .22f)); sign.SetTexture("_BaseColorMap", st); sign.SetFloat("_Smoothness", .75f); sign.SetFloat("_Metallic", 0);
            sign.SetTexture("_NormalMap", null); sign.SetTexture("_MaskMap", null); sign.SetFloat("_DoubleSidedEnable", 1);
            Emissive(sign, Color.white, 220, st); Done(sign);
            var screen = Get("City/Screen", lit);
            SetBase(screen, new Color(.05f, .05f, .05f)); screen.SetTexture("_BaseColorMap", st); screen.SetFloat("_Smoothness", .9f);
            Emissive(screen, Color.white, 320, st); Done(screen);
            // the Bloom: foliage cards (alpha cut, double sided), glowing flowers, stems
            var leaves = Get("City/Leaves", lit); SetBase(leaves, new Color(.75f, .8f, .7f)); leaves.SetTexture("_BaseColorMap", Tex("leaves"));
            leaves.SetTexture("_NormalMap", null); leaves.SetTexture("_MaskMap", null); leaves.SetFloat("_Smoothness", .55f); leaves.SetFloat("_Metallic", 0);
            leaves.SetFloat("_DoubleSidedEnable", 1); leaves.SetFloat("_DoubleSidedNormalMode", 1);
            HDMaterial.SetAlphaClipping(leaves, true); HDMaterial.SetAlphaCutoff(leaves, .45f); Done(leaves);
            foreach (var (n, c) in new[] { ("LeafGlowCyan", new Color(.3f, .95f, 1f)), ("LeafGlowPink", new Color(1f, .35f, .8f)) })
            {
                var g = Get("City/" + n, lit); SetBase(g, c * .5f); g.SetTexture("_BaseColorMap", Tex("leaves")); g.SetFloat("_Smoothness", .5f);
                g.SetTexture("_NormalMap", null); g.SetTexture("_MaskMap", null);
                g.SetFloat("_DoubleSidedEnable", 1); HDMaterial.SetAlphaClipping(g, true); HDMaterial.SetAlphaCutoff(g, .45f);
                Emissive(g, c, 140, Tex("leaves")); Done(g);
            }
            Plain("Vine", new Color(.035f, .05f, .025f), 0, .45f);
            var umb = Get("City/Umbrella", lit); HDMaterial.SetSurfaceType(umb, true); SetBase(umb, new Color(.6f, .8f, 1f), .35f);
            umb.SetTexture("_BaseColorMap", null); umb.SetFloat("_Smoothness", .9f); umb.SetFloat("_DoubleSidedEnable", 1); Emissive(umb, new Color(.4f, .8f, 1f), 18); Done(umb);
            Glow("UmbrellaRim", new Color(.4f, .9f, 1f), 260);
            Glow("UmbrellaRimPink", new Color(1f, .3f, .7f), 260);
            Glow("Searchlight", new Color(.9f, .95f, 1f), 1200);
            // fx
            Fx("Rain", "fx_rain", new Color(.6f, .65f, .75f), 3.5f, true);
            Fx("Splash", "fx_soft", new Color(.7f, .75f, .85f), 3f, true);
            Fx("Steam", "fx_soft", new Color(.55f, .55f, .6f), 1.5f, false);
            Fx("BeaconFx", "fx_beam", new Color(.15f, .8f, 1f), 30, true);
            Fx("RingFx", "fx_ring", new Color(1f, .75f, .15f), 40, true);
            Fx("Holo", "signs", new Color(1, 1, 1), 14, true);
            Fx("Spore", "fx_soft", new Color(.5f, 1f, .8f), 25, true);
        }
    }
}
