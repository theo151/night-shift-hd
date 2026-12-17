using System.Collections.Generic;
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
            WildsMats();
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
        static void Done(Material m) { AntiShimmer.Apply(m); HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); }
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

        static readonly System.Collections.Generic.HashSet<string> Worn = new() { "PanelWhite", "PanelDark", "PanelYellow", "KeiWhite", "KeiPurple", "Paint", "Accent", "Stripe", "Under", "WheelDisc", "TrimBlack", "Trim" };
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
                // vehicles: worn satin paint (grime, chips, scratches) instead of showroom gloss
                if (Worn.Contains(mi.name) && (name == "cab2" || name == "kei" || name == "traffic" || name == "cab"))
                {
                    m.SetTexture("_BaseColorMap", Tex("wear_a")); m.SetTexture("_NormalMap", Tex("wear_n")); m.SetTexture("_MaskMap", Tex("wear_m"));
                    m.SetFloat("_NormalScale", .8f); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", Mathf.Clamp01(mi.metal) * .6f + .1f);
                    m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1); m.SetFloat("_CoatMask", 0); m.SetTextureScale("_BaseColorMap", Vector2.one * .5f);
                }
                if (mi.name.StartsWith("Decal_"))
                {
                    var t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Tex/decals/decal_" + mi.name.Substring(6) + ".png");
                    if (t != null) { m.SetTexture("_BaseColorMap", t); SetBase(m, Color.white); }
                    m.SetFloat("_Smoothness", .35f); m.SetFloat("_Metallic", 0); HDMaterial.SetAlphaClipping(m, true); HDMaterial.SetAlphaCutoff(m, .45f);
                }
                if (mi.name == "Chrome" || mi.name == "Rim") { m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", .93f); }
                float e = Mathf.Max(mi.emit.r, Mathf.Max(mi.emit.g, mi.emit.b));
                if (e > 0.001f) Emissive(m, mi.emit, e * EmitNitsPerBlender);
                if (name == "cab3")
                {
                    // T-42 rebuilt: hand-built body with a baked livery atlas (albedo / normal / mask: metal, AO, -, smoothness)
                    if (mi.name == "T3_Body")
                    {
                        m.SetTexture("_BaseColorMap", Tex("t3_body_a")); SetBase(m, Color.white);
                        m.SetTexture("_NormalMap", Tex("t3_body_n")); m.SetFloat("_NormalScale", 1f);
                        m.SetTexture("_MaskMap", Tex("t3_body_m"));
                        m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
                        m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
                        // a lacquered body: clear coat over the livery so street light runs along the panels
                        m.SetFloat("_CoatMask", 1); m.EnableKeyword("_MATERIAL_FEATURE_CLEAR_COAT"); m.SetFloat("_SmoothnessRemapMin", .25f);
                    }
                    if (mi.name == "Glass") { m.SetFloat("_Smoothness", .98f); SetBase(m, new Color(.05f, .07f, .08f, .45f)); }
                    if (mi.name == "SignFace") { var st = Tex("t3_sign"); if (st != null) { m.SetTexture("_BaseColorMap", st); SetBase(m, new Color(.25f, .25f, .25f)); Emissive(m, Color.white, 140, st); } }
                    if (mi.name == "Plate") { var st = Tex("t3_plate"); if (st != null) { m.SetTexture("_BaseColorMap", st); SetBase(m, Color.white); Emissive(m, Color.white, 6, st); } }
                    if (mi.name == "Screen") { var st = Tex("t3_screen"); if (st != null) { m.SetTexture("_BaseColorMap", st); SetBase(m, new Color(.1f, .1f, .1f)); Emissive(m, Color.white, 55, st); } }
                }
                if (name == "kei3")
                {
                    if (mi.name == "K3_Body")
                    {
                        m.SetTexture("_BaseColorMap", Tex("k3_body_a")); SetBase(m, Color.white);
                        m.SetTexture("_NormalMap", Tex("k3_body_n")); m.SetFloat("_NormalScale", 1f); m.SetTexture("_MaskMap", Tex("k3_body_m"));
                        m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
                        m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1); m.SetFloat("_CoatMask", 0);
                    }
                    if (mi.name == "Plate") { var st = Tex("t3_plate"); if (st != null) { m.SetTexture("_BaseColorMap", st); SetBase(m, Color.white); Emissive(m, Color.white, 6, st); } }
                    if (mi.name == "Screen") { var st = Tex("kv_screen"); if (st != null) { m.SetTexture("_BaseColorMap", st); SetBase(m, new Color(.1f, .1f, .1f)); Emissive(m, Color.white, 50, st); } }
                }
                if (mi.name == "HY_taxi" || mi.name == "HY_kei")
                {
                    // the player's Hunyuan vehicles: their own PBR maps, plus a glow mask from the light strips
                    var t = mi.name.Substring(3);
                    m.SetTexture("_BaseColorMap", Tex("hy_" + t + "_a")); SetBase(m, Color.white);
                    m.SetTexture("_NormalMap", Tex("hy_" + t + "_n")); m.SetFloat("_NormalScale", .7f); m.SetTexture("_MaskMap", Tex("hy_" + t + "_m"));
                    m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", .8f);
                    m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1); m.SetFloat("_CoatMask", .2f);
                    var et = Tex("hy_" + t + "_e"); if (et != null) Emissive(m, Color.white, 60, et);
                }
                if ((name == "cab" || name == "cab2") && mi.name == "SignFace") { var st = Tex("cabsign"); if (st != null) { m.SetTexture("_BaseColorMap", st); SetBase(m, new Color(.2f, .2f, .2f)); Emissive(m, Color.white, 160, st); } }
                Done(m);
                if (mi.name == "HY_taxi")   // rival liveries: the orange panels re-hued
                    foreach (var v in new[] { "v1", "v2" })
                    {
                        var tv = Tex("hy_taxi_a_" + v); if (tv == null) continue;
                        var mv = Get(name + "/HY_taxi_" + v, lit); mv.CopyPropertiesFromMaterial(m); mv.SetTexture("_BaseColorMap", tv); Done(mv);
                    }
                if (name == "cab3" && mi.name == "T3_Body")   // rival cab companies: same model, re-baked livery colour
                    foreach (var v in new[] { "v1", "v2" })
                    {
                        var tv = Tex("t3_body_a_" + v); if (tv == null) continue;
                        var mv = Get(name + "/T3_Body_" + v, lit); mv.CopyPropertiesFromMaterial(m); mv.SetTexture("_BaseColorMap", tv); Done(mv);
                    }
            }
        }

        // texture sets: name, metres covered by one tile
        static readonly (string tex, float metres)[] Sets = { ("concrete", 2), ("render", 2), ("tile", 1), ("metal", 2), ("brick", 1), ("shutter", 1), ("asphalt", 4), ("paving", 2), ("wood", 1), ("kerb", 1) };

        // macro synthesis factor per texture set (see Tools texmacro.py): how many source tiles one macro texture spans
        static readonly Dictionary<string, float> Macro = new() { ["asphalt"] = 8, ["concrete"] = 4, ["render"] = 4, ["brick"] = 4, ["tile"] = 4, ["metal"] = 4, ["shutter"] = 4, ["paving"] = 8, ["kerb"] = 8, ["wood"] = 4 };
        static Material Pbr(string matName, string tex, float metres, Color tint, float normalScale = 1, float smoothMax = 1)
        {
            var m = Get("City/" + matName, lit);
            SetBase(m, tint);
            // non-repeating macro set (synthesised offline; repeats only every Macro x metres) plus a detail map on top
            float k = 1;
            if (Tex(tex + "x_a") != null && Macro.TryGetValue(tex, out var mk)) { k = mk; tex += "x"; }
            var a = Tex(tex + "_a"); var nn = Tex(tex + "_n"); var mm = Tex(tex + "_m");
            m.SetTexture("_BaseColorMap", a); m.SetTexture("_NormalMap", nn); m.SetTexture("_MaskMap", mm);
            metres *= k;
            var dm = k > 1 ? Tex(tex + "_d") : null;
            if (dm != null)
            {
                m.SetTexture("_DetailMap", dm); m.SetTextureScale("_DetailMap", Vector2.one * k * 1.31f);
                m.SetFloat("_DetailAlbedoScale", .35f); m.SetFloat("_DetailNormalScale", .35f); m.SetFloat("_DetailSmoothnessScale", .3f);
            }
            else m.SetTexture("_DetailMap", null);
            m.SetFloat("_NormalScale", normalScale);
            m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", smoothMax);
            m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
            m.SetTextureScale("_BaseColorMap", Vector2.one / metres);
            Done(m); return m;
        }
        /// <summary>A scanned Megascans surface (converted by Work/tools/ms_convert.py into _a/_n/_m), tiled every <paramref name="metres"/> m,
        /// with its smoothness range remapped (rain-wet ground gets a high floor).</summary>
        static Material Ms(string matName, string tex, float metres, Color tint, float normalScale, float smoothMin, float smoothMax)
        {
            if (Tex(tex + "_a") == null) { Debug.LogWarning("[NightShift] missing " + tex); return null; }
            var m = Get("City/" + matName, lit);
            SetBase(m, tint);
            m.SetTexture("_BaseColorMap", Tex(tex + "_a")); m.SetTexture("_NormalMap", Tex(tex + "_n")); m.SetTexture("_MaskMap", Tex(tex + "_m"));
            m.SetTexture("_DetailMap", null);
            m.SetFloat("_NormalScale", normalScale);
            m.SetFloat("_SmoothnessRemapMin", smoothMin); m.SetFloat("_SmoothnessRemapMax", smoothMax);
            m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 0);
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

        /// <summary>The Wilds terrain: HDRP TerrainLit with normal and mask maps and height-based blending, so the
        /// variant the land uses is compiled into the player (the land builds its layers at run time).</summary>
        static void WildsMats()
        {
            var shader = Shader.Find("HDRP/TerrainLit"); if (shader == null) { Debug.LogError("[NightShift] HDRP/TerrainLit not found"); return; }
            var m = Get("Wilds/Terrain", shader);
            if (m.HasProperty("_EnableHeightBlend")) m.SetFloat("_EnableHeightBlend", 1);
            if (m.HasProperty("_HeightTransition")) m.SetFloat("_HeightTransition", .18f);
            if (m.HasProperty("_EnableInstancedPerPixelNormal")) m.SetFloat("_EnableInstancedPerPixelNormal", 1);
            HDMaterial.ValidateMaterial(m);
            foreach (var k in new[] { "_NORMALMAP", "_MASKMAP", "_TERRAIN_BLEND_HEIGHT", "_TERRAIN_INSTANCED_PERPIXEL_NORMAL" }) m.EnableKeyword(k);
            EditorUtility.SetDirty(m);
        }

        static void CityMats()
        {
            // walls (tinted per building through a property block; base tint here is neutral)
            Pbr("Wall_tile", "tile", 4, new Color(.9f, .9f, .88f), .3f, .5f);
            Pbr("Wall_render", "render", 4, new Color(.85f, .83f, .8f), .35f, .35f);
            Ms("Wall_concrete", "ms_concrete_dirty", 1.6f, new Color(.85f, .85f, .85f), 1f, .05f, .55f);
            Pbr("Wall_brick", "brick", 4, new Color(1, 1, 1), .5f, .35f);
            Pbr("Wall_metal", "metal", 2, new Color(.75f, .78f, .8f), .4f, .6f);
            // Poly Haven CC0 facades (Work/tools/ph_fetch.py): coloured plasters, tiles, cladding, sheet metal
            foreach (var (n, t, mt, s0, s1) in new (string, string, float, float, float)[] {
                ("Wall_bluePlaster","blue_plaster_weathered",2f,0f,.45f), ("Wall_redPlaster","red_plaster_weathered",2f,0f,.45f), ("Wall_yellowPlaster","yellow_plaster_02",2f,0f,.45f),
                ("Wall_peeling","peeling_painted_wall",1.8f,0f,.5f), ("Wall_mossPlaster","worn_mossy_plasterwall",1.8f,0f,.5f), ("Wall_sqTile","square_tiled_wall",2f,.1f,.8f),
                ("Wall_rectTile","rectangular_facade_tiles",2f,.1f,.8f), ("Wall_tileFacade","concrete_tile_facade",2.1f,0f,.6f), ("Wall_roundTile","rounded_square_tiled_wall",2f,.1f,.85f),
                ("Wall_cladding","exterior_wall_cladding_02",2f,.05f,.7f), ("Wall_bluePlate","blue_metal_plate",2.5f,.05f,.75f), ("Wall_rustCorr","rusty_corrugated_iron",2f,0f,.6f),
                ("Wall_boxSheet","box_profile_metal_sheet",2f,.05f,.75f), ("Wall_greenRust","green_metal_rust",1f,0f,.6f), ("Wall_container","container_side",1.94f,.05f,.7f),
                ("Wall_ribbed","ribbed_concrete_wall",2f,0f,.5f), ("Wall_panels","concrete_panels",8f,0f,.55f), ("Wall_patterned","patterned_concrete_wall",2f,0f,.5f),
                ("Wall_paintBrick","painted_brick",1.8f,0f,.5f), ("Wall_yellowBrick","yellow_bricks",2f,0f,.45f), ("Wall_whiteBrick","whitewashed_brick",2f,0f,.5f), ("Wall_shutter","painted_metal_shutter",2f,.05f,.65f) })
                Ms(n, "ph_" + t, mt, Color.white, 1f, s0, s1);
            Ms("Trim", "ms_concrete_stained", 2f, new Color(.7f, .68f, .65f), 1f, .05f, .5f);
            Pbr("Shutter", "shutter", 1, new Color(.8f, .8f, .82f), .6f, .5f);
            Pbr("Wood", "wood", 1, new Color(1, .95f, .9f));
            Ms("Asphalt", "ms_asphalt", 3f, new Color(.92f, .92f, .92f), 1f, .35f, .88f);   // scanned road, wet: smoothness lifted
            Ms("Paving", "ms_paving_dirty", 2f, new Color(.9f, .9f, .9f), 1f, .25f, .8f);
            Ms("Kerb", "ms_concrete_precast", 1.2f, new Color(.85f, .85f, .85f), 1f, .2f, .75f);
            Ms("Gutter", "ms_asphalt_wet", 2f, new Color(.5f, .5f, .55f), 1f, .6f, .97f);
            Plain("Frame", new Color(.18f, .19f, .2f), .9f, .6f);
            Plain("Metal", new Color(.05f, .05f, .055f), .7f, .45f);
            Plain("Dark", new Color(.015f, .015f, .017f), 0, .2f);
            Plain("Fascia", new Color(.02f, .02f, .025f), .5f, .5f);
            Plain("Cloth", new Color(.45f, .05f, .04f), 0, .1f);
            Plain("ClothBlue", new Color(.04f, .07f, .25f), 0, .1f);
            Plain("Cable", new Color(.01f, .01f, .01f), .2f, .5f);
            Plain("PaintWhite", new Color(.55f, .55f, .52f), 0, .55f);
            Plain("PaintYellow", new Color(.6f, .42f, .08f), 0, .55f);
            Plain("PaintGreen", new Color(.06f, .2f, .12f), .1f, .45f); Plain("PaintBlue", new Color(.05f, .1f, .24f), .1f, .45f); Plain("PaintRed", new Color(.35f, .04f, .03f), .1f, .5f);
            Plain("SigOff", new Color(.02f, .02f, .02f), 0, .8f);
            Plain("Roof", new Color(.12f, .12f, .12f), 0, .35f);
            Plain("Curtain", new Color(.025f, .035f, .05f), .85f, .92f);     // office curtain-wall glass: dark, mirror-like
            Plain("TrainBody", new Color(.42f, .44f, .46f), .6f, .55f);
            Glow("Lamp", new Color(1f, .62f, .3f), 900);
            Glow("LampCool", new Color(.8f, .9f, 1f), 700);
            Glow("Lantern", new Color(1f, .32f, .1f), 160, .3f);
            Glow("LanternW", new Color(1f, .85f, .6f), 140, .3f);
            Glow("Beacon", new Color(.2f, .9f, 1f), 300);
            Glow("NeonPink", new Color(1f, .12f, .5f), 520); Glow("NeonCyan", new Color(.15f, .85f, 1f), 520); Glow("NeonPurple", new Color(.62f, .2f, 1f), 520);
            Glow("NeonOrange", new Color(1f, .38f, .08f), 520); Glow("NeonGreen", new Color(.25f, 1f, .45f), 480); Glow("NeonWhite", new Color(.85f, .92f, 1f), 420);
            Glow("Aircraft", new Color(1f, .05f, .03f), 600);
            // windows: interiors atlas as emission (lit / dim) and plain reflective glass
            Glass("WinLit", "interiors", 45, new Color(1, .95f, .88f));
            Glass("WinDim", "interiors", 12, new Color(1, .9f, .8f));
            Glass("WinLitWarm", "interiors", 50, new Color(1f, .74f, .46f));
            Glass("WinLitCool", "interiors", 38, new Color(.76f, .87f, 1f));
            Glass("WinTV", "interiors", 22, new Color(.42f, .58f, 1f));
            Glass("WinNeon", "interiors", 28, new Color(1f, .4f, .78f));
            Glass("WinDark", null, 0, Color.black);
            Glass("ShopGlass", "interiors", 34, new Color(1f, .86f, .7f));
            // neon signs: the HD atlas from the web build (Resources/Data/signs.json holds the slot rectangles)
            var sign = Get("City/Sign", lit); var st = Tex("signs");
            SetBase(sign, new Color(.22f, .22f, .22f)); sign.SetTexture("_BaseColorMap", st); sign.SetFloat("_Smoothness", .75f); sign.SetFloat("_Metallic", 0);
            sign.SetTexture("_NormalMap", null); sign.SetTexture("_MaskMap", null); sign.SetFloat("_DoubleSidedEnable", 0);
            Emissive(sign, Color.white, 42, st); Done(sign);
            var screen = Get("City/Screen", lit);
            SetBase(screen, new Color(.05f, .05f, .05f)); screen.SetTexture("_BaseColorMap", st); screen.SetFloat("_Smoothness", .9f);
            Emissive(screen, Color.white, 60, st); Done(screen);
            var ads = Get("City/Ads", lit); var at = Tex("ads");
            SetBase(ads, new Color(.04f, .04f, .04f)); ads.SetTexture("_BaseColorMap", at); ads.SetFloat("_Smoothness", .9f); ads.SetTexture("_NormalMap", null); ads.SetTexture("_MaskMap", null);
            Emissive(ads, Color.white, 62, at); Done(ads);
            // road decals (HDRP/Decal): patches, cracks, manholes, oil, drains
            var dsh = Shader.Find("HDRP/Decal");
            if (dsh != null)
                foreach (var n in new[] { "patch", "crack", "manhole", "oil", "drain" })
                {
                    var d = Get("City/Decal_" + n, dsh);
                    d.SetTexture("_BaseColorMap", Tex("decal_" + n + "_a")); d.SetTexture("_NormalMap", Tex("decal_" + n + "_n")); d.SetTexture("_MaskMap", Tex("decal_" + n + "_m"));
                    d.SetFloat("_AffectAlbedo", 1); d.SetFloat("_AffectNormal", 1); d.SetFloat("_AffectSmoothness", 1); d.SetFloat("_AffectMetal", 0); d.SetFloat("_AffectAO", 0);
                    d.SetFloat("_NormalBlendSrc", 0); d.SetFloat("_MaskBlendSrc", 1); d.SetFloat("_DecalBlend", 1); d.SetFloat("_SmoothnessRemapMax", 1);
                    d.SetFloat("_DrawOrder", n == "oil" ? 1 : 0);
                    Done(d);
                }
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
            Glow("SigRed", new Color(1f, .06f, .04f), 260); Glow("SigAmber", new Color(1f, .5f, .04f), 240); Glow("SigGreen", new Color(.1f, 1f, .55f), 240);
            Glow("SigWalk", new Color(.9f, .95f, 1f), 140);
            // fx
            Fx("Rain", "fx_rain", new Color(.6f, .65f, .75f), 1.6f, true);
            Fx("Splash", "fx_soft", new Color(.7f, .75f, .85f), 3f, true);
            Fx("Steam", "fx_soft", new Color(.55f, .55f, .6f), 1.5f, false);
            { var mm = Fx("Moon", "fx_moon", new Color(1f, .95f, .88f), 3.0f, false); mm.SetFloat("_EnableFogOnTransparent", 0); Done(mm); }
            Fx("Puff", "fx_puff", new Color(.62f, .62f, .68f), 1.3f, false);     // 8-frame fading puff atlas: alpha fades by frame (HDRP Unlit has no vertex colour)
            Fx("BeaconFx", "fx_beam", new Color(.15f, .8f, 1f), 30, true);
            Fx("RingFx", "fx_ring", new Color(1f, .75f, .15f), 40, true);
            var ho = Fx("Holo", "signs", new Color(1, 1, 1), 14, true); ho.SetFloat("_DoubleSidedEnable", 0); Done(ho);
            var ha = Fx("HoloAds", "ads", new Color(1, 1, 1), 16, true); ha.SetFloat("_DoubleSidedEnable", 0); Done(ha);
            Fx("Spore", "fx_soft", new Color(.5f, 1f, .8f), 25, true);
        }
    }
}
