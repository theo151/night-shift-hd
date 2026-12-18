using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Turns the KitBash3D kits (Neo City buildings, Mission to Minerva and Cyber District props) and the facet64 /
    /// rigged character models into things the game can spawn:
    ///  · HDRP Lit materials named after the kit's own materials, from the packed texture sets in ThirdParty/KB3D/Tex
    ///    (base colour with cut-out alpha where the kit has opacity, normal, a mask map packed from metal / AO / rough,
    ///    emission where the kit lights up);
    ///  · a prefab per model in Resources/Kit, with mesh colliders on buildings and box colliders on props;
    ///  · the characters in Resources/Cast.
    /// Night Shift → Build kit. Runs by itself once after the kits are imported.
    /// </summary>
    public static class KitFactory
    {
        const string KB = "Assets/ThirdParty/KB3D", Tex = KB + "/Tex", MatOut = KB + "/Materials", Out = "Assets/Resources/Kit";
        const string CastOut = "Assets/Resources/Cast";

        [InitializeOnLoadMethod]
        static void Auto()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying || !AssetDatabase.IsValidFolder(Tex)) return;
                if (AssetDatabase.LoadAssetAtPath<GameObject>(Out + "/NEC_BldgLG_B.prefab") != null
                    && (!File.Exists(Cpk + "/cpk.json") || AssetDatabase.LoadAssetAtPath<GameObject>(Out + "/CPK_TowerC.prefab") != null)) return;
                Build();
            };
        }

        [MenuItem("Night Shift/Build kit")]
        public static void Build()
        {
            Directory.CreateDirectory(Out); Directory.CreateDirectory(MatOut); Directory.CreateDirectory(CastOut);
            AssetDatabase.Refresh();
            FixTextures();
            var mats = new Dictionary<string, Material>();
            int n = 0;
            foreach (var kit in new[] { "NEC", "MTM", "CBD" })
            {
                if (!AssetDatabase.IsValidFolder(KB + "/" + kit)) continue;
                foreach (var f in Directory.GetFiles(KB + "/" + kit, "*.fbx"))
                {
                    var p = f.Replace('\\', '/'); var name = Path.GetFileNameWithoutExtension(p);
                    bool building = kit == "NEC" ? name.Contains("LG") || name.Contains("MD") : name.Contains("Bldg") || name.Contains("Landing") || name.Contains("Tower") || name.Contains("Raised") || name.Contains("Stairs") || name.Contains("Walkway") || name.Contains("Crane") || name.Contains("Printer") || name.Contains("Cargo");
                    if (Prefab(p, Out + "/" + name + ".prefab", slot => KitMat(slot, mats), building)) n++;
                }
            }
            n += CyberpunkKit();
            DepotSurfaces();
            Characters();
            AssetDatabase.SaveAssets();
            Debug.Log($"[NightShift] kit built: {n} prefabs, {mats.Count} materials");
        }

        // ------------------------------------------------------------------ textures
        static void FixTextures()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var f in Directory.GetFiles(Tex, "*.png"))
                {
                    var p = f.Replace('\\', '/'); var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti == null) continue;
                    bool changed = KitTextureImport.Apply(ti, p);
                    if (changed) ti.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        static Texture2D T(string mat, string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/{mat}_{kind}.png");

        // ------------------------------------------------------------------ materials
        static Material KitMat(string slot, Dictionary<string, Material> cache)
        {
            string key = slot.Split(' ')[0];   // Unity can suffix "(Instance)" or numbers
            if (key.Contains(".")) key = key.Substring(0, key.IndexOf('.'));
            if (cache.TryGetValue(key, out var have)) return have;
            string path = $"{MatOut}/{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, path); }
            var bc = T(key, "basecolor"); var nm = T(key, "normal"); var mk = T(key, "mask"); var em = T(key, "emissive");
            string low = key.ToLowerInvariant();
            m.SetTexture("_BaseColorMap", bc); m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_NormalMap", nm); m.SetFloat("_NormalScale", 1);
            if (mk) { m.SetTexture("_MaskMap", mk); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_AORemapMax", 1); }
            else { m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", .5f); }
            // cut-out where the kit has opacity (foliage, gratings, decal sheets, screens with bezels)
            bool alpha = bc && AssetDatabase.GetAssetPath(bc) is string bp && (AssetImporter.GetAtPath(bp) as TextureImporter)?.DoesSourceTextureHaveAlpha() == true;
            m.SetFloat("_AlphaCutoffEnable", alpha ? 1 : 0); m.SetFloat("_AlphaCutoff", .45f);
            m.SetFloat("_DoubleSidedEnable", alpha && (low.Contains("leaf") || low.Contains("leaves") || low.Contains("grating") || low.Contains("cloth") || low.Contains("tarp")) ? 1 : 0);
            // glass reads as dark, wet and reflective; the kit's refraction maps are for offline renders
            if (low.Contains("glass"))
            {
                if (!mk) { m.SetFloat("_Smoothness", .93f); m.SetFloat("_Metallic", .1f); }
                else { m.SetFloat("_SmoothnessRemapMin", .86f); m.SetFloat("_SmoothnessRemapMax", .97f); }
                m.SetColor("_BaseColor", new Color(.55f, .6f, .65f));
            }
            // light sources: the emissive map where there is one, otherwise the base colour itself glows
            float nits = low.Contains("screen") ? 30 : low.Contains("holo") || low.Contains("energy") || low.Contains("hydrogen") ? 45 : 70;
            bool glow = em || low.Contains("emis") || low.Contains("light") && !low.Contains("lightgrey") || low.Contains("holo") || low.Contains("energy") || low.Contains("hydrogen") || low.Contains("lamps");
            if (glow)
            {
                m.SetTexture("_EmissiveColorMap", em ? em : bc); m.SetColor("_EmissiveColor", Color.white * nits);
                m.SetFloat("_UseEmissiveIntensity", 0); m.EnableKeyword("_EMISSIVE_COLOR_MAP");
            }
            else { m.SetTexture("_EmissiveColorMap", null); m.SetColor("_EmissiveColor", Color.black); m.DisableKeyword("_EMISSIVE_COLOR_MAP"); }
            // holograms: additive and see-through
            if (low.Contains("holo") || low.Contains("energy"))
            {
                m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 1); m.SetFloat("_DoubleSidedEnable", 1); m.SetColor("_BaseColor", new Color(1, 1, 1, .25f));
            }
            AntiShimmer.Apply(m);
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m);
            return cache[key] = m;
        }

        // Background Blender exports the actual storefront and a lighter distance mesh.
        [MenuItem("Night Shift/Build Future Slums shops")]
        public static void BuildShops()
        {
            var cache = new Dictionary<string,Material>();
            foreach (string shop in new[] { "FruitShop", "WorkshopRestaurant", "MechanicShop" })
            {
                var host = new GameObject("FTS_"+shop);
                try
                {
                    Renderer[] Level(string suffix)
                    {
                        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{KB}/FTS/{shop}{suffix}.fbx");
                        var go = Object.Instantiate(model, host.transform, false);
                        go.name = suffix;
                        var renderers = go.GetComponentsInChildren<MeshRenderer>();
                        foreach (var mr in renderers)
                        {
                            var slots = mr.sharedMaterials;
                            for (int i=0; i<slots.Length; i++)
                            {
                                string key = slots[i].name.Replace("KB3D_", "").Split('.')[0];
                                if (!T(key,"basecolor")) throw new InvalidDataException("Missing "+key+" on "+mr.name);
                                if (!cache.TryGetValue(key,out var mat))
                                {
                                    mat = KitMat(key,cache);
                                    if (T(key,"emissive"))
                                    {
                                        float power = key.Contains("Lights") ? 12 : 5.5f;
                                        mat.SetColor("_EmissiveColor",Color.white*power);
                                    }
                                    if (key.Contains("Banner") || key.Contains("Fabric") || key.Contains("Tarp"))
                                        mat.SetFloat("_DoubleSidedEnable",1);
                                    HDMaterial.ValidateMaterial(mat);
                                }
                                slots[i] = mat;
                            }
                            mr.sharedMaterials = slots;
                            if (suffix == "Far" && mr.bounds.min.y < 1.7f && mr.bounds.size.magnitude > .7f)
                                mr.gameObject.AddComponent<MeshCollider>().sharedMesh = mr.GetComponent<MeshFilter>().sharedMesh;
                        }
                        return renderers;
                    }
                    var lod = host.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(.23f, Level("Close")), new LOD(.018f, Level("Far")) });
                    lod.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(host, $"{Out}/{host.name}.prefab");
                }
                finally { Object.DestroyImmediate(host); }
            }
            AssetDatabase.SaveAssets();
        }

        // Run Tools/pipeline/split_tokyo.py first. Meshes and packed materials stay in ThirdParty.
        [MenuItem("Night Shift/Build Neo Tokyo")]
        public static void BuildTokyo()
        {
            var mats = new Dictionary<string, Material>();
            foreach (var file in Directory.GetFiles(KB + "/NT2", "NT2_*.obj"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(file.Replace('\\','/'));
                var go = Object.Instantiate(src);
                go.name = name;
                try
                {
                    foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
                    {
                        string slot = mr.name.Substring(mr.name.IndexOf('_') + 1);
                        string key = "NT2_" + slot;
                        if (slot != "Glass" && slot != "Light" && !T(key, "basecolor"))
                            throw new InvalidDataException(key + " needs a base colour");
                        var mat = KitMat(key, mats);
                        if (slot == "Glass")
                        {
                            mat.SetColor("_BaseColor", new Color(.12f,.21f,.28f));
                            mat.SetFloat("_Smoothness", .88f);
                            mat.SetFloat("_Metallic", .44f);
                        }
                        if (slot == "Ads" || slot == "Light")
                        {
                            mat.SetTexture("_EmissiveColorMap", T(key, "basecolor"));
                            mat.SetColor("_EmissiveColor", slot == "Ads" ? Color.white * 9 : new Color(1,.69f,.41f) * 17);
                        }
                        HDMaterial.ValidateMaterial(mat);
                        mr.sharedMaterial = mat;
                        // Keep architectural recesses open. Plinths are sunk into the sidewalk.
                        if (slot != "Light" && slot != "Ads" && slot != "Grass" && slot != "Props")
                            mr.gameObject.AddComponent<MeshCollider>().sharedMesh = mr.GetComponent<MeshFilter>().sharedMesh;
                    }
                    PrefabUtility.SaveAsPrefabAsset(go, $"{Out}/{name}.prefab");
                }
                finally { Object.DestroyImmediate(go); }
            }
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ Cyberpunk Mini Kit
        /// <summary>
        /// The Cyberpunk Mini Kit, split per building by _pipeline/export_cpk.py (modular towers per section) with its
        /// material wiring and packed mask maps from cpk_pack.py (CPK/cpk.json). One box collider per building keeps the
        /// physics cheap: the facades are dense with mullions and pipes that a car never needs to touch.
        /// </summary>
        const string Cpk = KB + "/CPK";
        static int CyberpunkKit()
        {
            if (!File.Exists(Cpk + "/cpk.json")) return 0;
            var spec = (Dictionary<string, object>)Json.Parse(File.ReadAllText(Cpk + "/cpk.json"));
            var cache = new Dictionary<string, Material>(); int n = 0;
            AssetDatabase.StartAssetEditing();
            try { foreach (var f in Directory.GetFiles(Cpk + "/Tex")) { var p = f.Replace('\\', '/'); if (AssetImporter.GetAtPath(p) is TextureImporter ti && KitTextureImport.Apply(ti, p)) ti.SaveAndReimport(); } }
            finally { AssetDatabase.StopAssetEditing(); }
            foreach (var f in Directory.GetFiles(Cpk, "*.fbx"))
            {
                var p = f.Replace('\\', '/'); var name = Path.GetFileNameWithoutExtension(p);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (model == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model); PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
                Bounds? all = null;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var arr = r.sharedMaterials;
                    for (int i = 0; i < arr.Length; i++) arr[i] = CpkMat(arr[i] ? arr[i].name : "Default", spec, cache);
                    r.sharedMaterials = arr; r.gameObject.layer = 10;
                    r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
                    all = all is Bounds b ? Grow(b, r.bounds) : r.bounds;
                }
                go.layer = 10;
                CpkLods(go);
                if (all is Bounds bb && !name.EndsWith("_Top") && !name.EndsWith("_Mid") && !name.EndsWith("_Low"))
                {   // the walls a car can hit: the footprint, a little inset so balconies and signs overhang
                    var bc = go.AddComponent<BoxCollider>(); bc.center = bb.center; bc.size = new Vector3(bb.size.x * .9f, bb.size.y, bb.size.z * .9f);
                }
                PrefabUtility.SaveAsPrefabAsset(go, Out + "/" + name + ".prefab"); Object.DestroyImmediate(go); n++;
            }
            return n;
        }
        /// <summary>
        /// Wall surfaces for the depot interior, built from the kits' scanned sets and put in Resources so the runtime
        /// depot can use them: board-formed concrete with tie holes above the dado (one 3.2 m formwork tile, which reads
        /// as poured in place rather than as wallpaper), dark ribbed steel panelling below it.
        /// </summary>
        static void DepotSurfaces()
        {
            const string dir = "Assets/Resources/Mats/Surfaces";
            Material Make(string name, Texture2D bc, Texture2D nm, Texture2D mk, float tile, Color tint, float smoothMax, float metalMax)
            {
                if (!bc) return null;
                var path = $"{dir}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, path); }
                m.SetTexture("_BaseColorMap", bc); m.SetColor("_BaseColor", tint);
                m.SetTexture("_NormalMap", nm); m.SetFloat("_NormalScale", 1.2f);
                m.SetTexture("_MaskMap", mk); m.SetFloat("_MetallicRemapMax", metalMax); m.SetFloat("_SmoothnessRemapMin", .05f); m.SetFloat("_SmoothnessRemapMax", smoothMax); m.SetFloat("_AORemapMax", 1);
                m.mainTextureScale = Vector2.one / tile;
                AntiShimmer.Apply(m); HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
            }
            Texture2D L(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            Make("depot_concform", L(Cpk + "/Tex/KB3D_ConcFormHoles_Base_Color.jpg"), L(Cpk + "/Tex/KB3D_ConcFormHoles_Normal.jpg"), L(Cpk + "/Tex/ConcFormHoles_cpkmask.png"), 3.2f, new Color(.86f, .85f, .82f), .55f, 0);
            Make("depot_panel", T("KB3D_MTM_MetalPanelDGrayFill", "basecolor"), T("KB3D_MTM_MetalPanelDGrayFill", "normal"), T("KB3D_MTM_MetalPanelDGrayFill", "mask"), 2.0f, Color.white, .8f, 1);
            Make("depot_steelpanel", T("KB3D_CBD_SteelPanelWhiteN", "basecolor"), T("KB3D_CBD_SteelPanelWhiteN", "normal"), T("KB3D_CBD_SteelPanelWhiteN", "mask"), 2.4f, new Color(.62f, .64f, .66f), .8f, 1);
        }

        static Bounds Grow(Bounds a, Bounds b) { a.Encapsulate(b); return a; }

        /// <summary>
        /// The kit's buildings carry hundreds of thousands of vertices of pipes, clothes racks, mullions and awnings.
        /// Those details cast no shadows (every shadow-casting street light would redraw them) and drop out at a distance;
        /// past that only the shell (walls, facades, glass, roofs) stands, and the shell itself goes when it is a speck.
        /// </summary>
        static readonly string[] CpkDetail = { "Piping", "ClothesRack", "Clothes", "Frames", "Scaffolding", "Mull", "Banners", "Railing", "Rails", "Awning", "ACs", "_AC", "Curtain", "Details", "Letters", "Props", "Roof_Assets", "Billboard", "Lights", "Characters", "TrashCan", "Spotlight", "Door", "Int_Office", "ForgedIron", "Brace", "Beams", "Grating" };
        static void CpkLods(GameObject go)
        {
            var all = go.GetComponentsInChildren<Renderer>(true); var shell = new List<Renderer>();
            foreach (var r in all)
            {
                bool detail = CpkDetail.Any(d => r.name.Contains(d));
                if (detail) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; else shell.Add(r);
            }
            if (shell.Count == 0) shell.AddRange(all);
            if (!go.TryGetComponent<LODGroup>(out var lg)) lg = go.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(.25f, all), new LOD(.01f, shell.ToArray()) });
            lg.fadeMode = LODFadeMode.CrossFade; lg.animateCrossFading = true;
            lg.RecalculateBounds();
        }

        static Material CpkMat(string slot, Dictionary<string, object> spec, Dictionary<string, Material> cache)
        {
            string key = System.Text.RegularExpressions.Regex.Replace(slot.Replace(" (Instance)", ""), "[^A-Za-z0-9_]", "_");
            if (cache.TryGetValue(key, out var have)) return have;
            string path = $"{MatOut}/CPK_{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, path); }
            spec.TryGetValue(key, out var o); var d = o as Dictionary<string, object>;
            Texture2D L(string k) { var f = d != null ? Json.S(d, k) : null; return f == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Cpk + "/Tex/" + f); }
            var bc = L("base");
            m.SetTexture("_BaseColorMap", bc);
            var col = d != null && Json.Has(d, "color") ? Json.Fa(d, "color") : new[] { 1f, 1, 1 };
            m.SetColor("_BaseColor", bc ? Color.white : new Color(col[0], col[1], col[2]));
            m.SetTexture("_NormalMap", L("normal")); m.SetFloat("_NormalScale", d != null && Json.B(d, "bump") ? .6f : 1);
            var mk = L("mask"); m.SetTexture("_MaskMap", mk);
            if (mk) { m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", .92f); m.SetFloat("_AORemapMax", 1); }
            bool glass = d != null && Json.B(d, "glass"), glow = d != null && Json.B(d, "glow");
            if (glass) { m.SetColor("_BaseColor", new Color(.04f, .05f, .06f)); m.SetFloat("_SmoothnessRemapMin", .88f); m.SetFloat("_SmoothnessRemapMax", .96f); m.SetFloat("_Smoothness", .94f); m.SetFloat("_Metallic", .2f); }
            if (glow) { m.SetTexture("_EmissiveColorMap", bc); m.SetColor("_EmissiveColor", new Color(1f, .78f, .55f) * 55); m.SetFloat("_UseEmissiveIntensity", 0); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
            else { m.SetColor("_EmissiveColor", Color.black); m.DisableKeyword("_EMISSIVE_COLOR_MAP"); }
            AntiShimmer.Apply(m);
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m);
            return cache[key] = m;
        }

        // ------------------------------------------------------------------ prefabs
        static bool Prefab(string fbx, string outPath, System.Func<string, Material> mat, bool meshCollide)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (model == null) { Debug.LogWarning("[NightShift] kit: missing " + fbx); return false; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model); PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
            if (Path.GetFileNameWithoutExtension(fbx) == "SciFiTerminal") StandUp(go);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++) arr[i] = mat(arr[i] ? arr[i].name : "Default");
                r.sharedMaterials = arr;
                r.gameObject.layer = 10;
                r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
                if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh)
                {
                    if (meshCollide) r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    else { var b = mf.sharedMesh.bounds; if (b.size.magnitude > .4f) { var bc = r.gameObject.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size; } }
                }
            }
            PrefabUtility.SaveAsPrefabAsset(go, outPath); Object.DestroyImmediate(go);
            return true;
        }

        /// <summary>
        /// The terminal came through GLB → Blender → FBX lying on its face: its 1.75 m height ends up along Z. Turn the
        /// mesh so its tallest side is up and its base sits at y = 0 (the pivot stays at the root, so placement code is unchanged).
        /// </summary>
        static void StandUp(GameObject go)
        {
            // the mesh sits on the root itself: move it onto a child we can turn
            var pivot = new GameObject("Upright").transform; pivot.SetParent(go.transform, false);
            if (go.TryGetComponent<MeshFilter>(out var rootMf) && go.TryGetComponent<MeshRenderer>(out var rootMr))
            {
                var m = new GameObject(go.name + " mesh"); m.transform.SetParent(pivot, false);
                m.AddComponent<MeshFilter>().sharedMesh = rootMf.sharedMesh; m.AddComponent<MeshRenderer>().sharedMaterials = rootMr.sharedMaterials;
                Object.DestroyImmediate(rootMr); Object.DestroyImmediate(rootMf);
            }
            foreach (Transform t in go.transform.Cast<Transform>().ToArray()) if (t != pivot) t.SetParent(pivot, true);
            var rs = go.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return;
            Bounds W() { var w = rs[0].bounds; foreach (var r in rs) w.Encapsulate(r.bounds); return w; }
            var b = W(); var s = b.size;
            if (s.y >= s.x && s.y >= s.z) return;
            // Blender's Z (height) arrived as Unity's Z and its front (-Y) as Unity's -Y: turn Z up, which also brings the
            // screen round to face +Z, Unity's forward
            if (s.z >= s.x) pivot.localRotation = Quaternion.Euler(b.center.z > 0 ? -90 : 90, 0, 0); else pivot.localRotation = Quaternion.Euler(0, 0, b.center.x > 0 ? 90 : -90);
            pivot.localPosition -= Vector3.up * W().min.y;   // feet on the floor
        }

        // ------------------------------------------------------------------ characters
        static void Characters()
        {
            const string F = "Assets/ThirdParty/Facet64", C = "Assets/ThirdParty/Characters";
            if (File.Exists(F + "/SciFiTerminal.fbx")) Prefab(F + "/SciFiTerminal.fbx", Out + "/SciFiTerminal.prefab", s => Embedded(F + "/SciFiTerminal.fbx", s), false);
            foreach (var (fbx, name) in new[] { (F + "/MechanicRobot.fbx", "MechanicRobot"), (C + "/AndroidRigged.fbx", "AndroidRigged"), (C + "/CyborgRigged.fbx", "CyborgRigged"), (C + "/CyborgGirl/source/s_robot_FINISH.fbx", "CyborgGirl") })
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); if (model == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model); PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var arr = r.sharedMaterials;
                    for (int i = 0; i < arr.Length; i++) arr[i] = name == "CyborgGirl" ? Girl(arr[i] ? arr[i].name : r.name) : Embedded(fbx, arr[i] ? arr[i].name : "Default");
                    r.sharedMaterials = arr;
                    if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = true; smr.motionVectorGenerationMode = MotionVectorGenerationMode.Object; }
                }
                // fit to a person's height: the GLB rigs came in with odd scales
                var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length > 0)
                {
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    float want = name == "MechanicRobot" ? 1.45f : name == "CyborgGirl" ? 1.72f : 1.82f;
                    if (b.size.y > .1f) go.transform.localScale *= want / b.size.y;
                }
                var an = go.GetComponent<Animator>(); if (an) { an.runtimeAnimatorController = null; an.applyRootMotion = false; }
                if (name == "MechanicRobot") { if (an) Object.DestroyImmediate(an); var la = go.GetComponent<Animation>() ?? go.AddComponent<Animation>(); foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview"))) { string cn = clip.name.Contains("|") ? clip.name.Substring(clip.name.LastIndexOf('|') + 1) : clip.name; la.AddClip(clip, cn); if (cn.Contains("Idle")) la.clip = clip; } la.playAutomatically = true; }
                go.name = name; go.transform.position = Vector3.zero;   // the Animator stays on the root: the people library drives it there
                PrefabUtility.SaveAsPrefabAsset(go, $"{CastOut}/{name}.prefab"); Object.DestroyImmediate(go);
            }
            // their walk and run, as humanoid clips the people library can use
            foreach (var (fbx, tag) in new[] { (C + "/AndroidRigged.fbx", "Android"), (C + "/CyborgRigged.fbx", "Cyborg") })
                foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")))
                {
                    string raw = clip.name.Contains("|") ? clip.name.Substring(clip.name.LastIndexOf('|') + 1) : clip.name;   // Blender names actions "Armature|run"
                    string nm = $"{tag} {char.ToUpperInvariant(raw[0])}{raw.Substring(1)}";
                    var copy = Object.Instantiate(clip); copy.name = nm;
                    var st = AnimationUtility.GetAnimationClipSettings(copy); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(copy, st);
                    AssetDatabase.DeleteAsset($"Assets/Resources/Anim/{nm}.anim"); AssetDatabase.CreateAsset(copy, $"Assets/Resources/Anim/{nm}.anim");
                }
        }

        /// <summary>The GLB models' PBR materials, rebuilt as HDRP Lit from what _pipeline/glbmats.py pulled out of the GLBs
        /// (base colour factor and map, normal, a mask packed from their ORM, emission). Blender's FBX export dropped them.</summary>
        static Material Embedded(string fbx, string slot)
        {
            string name = Path.GetFileNameWithoutExtension(fbx), dir = Path.GetDirectoryName(fbx).Replace('\\', '/') + "/" + name + "_tex/";
            string key = name + "_" + slot.Split(' ')[0];
            string path = $"{MatOut}/{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, path); }
            Dictionary<string, object> d = null;
            if (File.Exists(dir + "materials.json"))
            {
                var all = (Dictionary<string, object>)Json.Parse(File.ReadAllText(dir + "materials.json"));
                if (all.TryGetValue(slot, out var o)) d = (Dictionary<string, object>)o;
                else if (all.Count == 1) foreach (var v in all.Values) d = (Dictionary<string, object>)v;
            }
            Texture2D L(string k)
            {
                var f = d != null ? Json.S(d, k) : null; if (f == null) return null;
                var p = dir + f; var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti != null)
                {
                    bool ch = false;
                    if (k == "normalTex" && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ch = true; }
                    if (k == "maskTex" && ti.sRGBTexture) { ti.sRGBTexture = false; ch = true; }
                    if (ch) ti.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            var bc = d != null && Json.Has(d, "base") ? Json.Fa(d, "base") : new[] { 1f, 1, 1, 1 };
            m.SetColor("_BaseColor", new Color(bc[0], bc[1], bc[2], 1).gamma);
            m.SetTexture("_BaseColorMap", L("baseTex")); m.SetTexture("_NormalMap", L("normalTex"));
            var mk = L("maskTex");
            m.SetTexture("_MaskMap", mk);
            float metal = d != null ? Json.F(d, "metal", 1) : .3f, rough = d != null ? Json.F(d, "rough", 1) : .5f;
            if (mk) { m.SetFloat("_MetallicRemapMax", metal); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_AORemapMax", 1); }
            else { m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", 1 - rough); }
            var e = d != null && Json.Has(d, "emit") ? Json.Fa(d, "emit") : new float[3];
            var et = L("emitTex"); bool glow = et || e[0] + e[1] + e[2] > .01f;
            if (glow) { m.SetTexture("_EmissiveColorMap", et); m.SetColor("_EmissiveColor", new Color(e[0], e[1], e[2]) * 40); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
            else { m.SetColor("_EmissiveColor", Color.black); }
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
        }

        static Material Girl(string slot)
        {
            const string tx = "Assets/ThirdParty/Characters/CyborgGirl/textures/";
            string low = slot.ToLowerInvariant(); string part = low.Contains("head") ? "head" : low.Contains("eye") ? "eye" : low.Contains("wire") ? "wire" : "body";
            string path = $"{MatOut}/CyborgGirl_{part}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, path); }
            Texture2D L(string k) => AssetDatabase.LoadAssetAtPath<Texture2D>(tx + part + "_" + k + ".png");
            m.SetTexture("_BaseColorMap", L("BaseColor")); m.SetColor("_BaseColor", Color.white);
            var nrm = L("Normal"); if (nrm) { var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(nrm)); if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); } }
            m.SetTexture("_NormalMap", nrm); m.SetFloat("_Metallic", part == "body" || part == "wire" ? .7f : .2f); m.SetFloat("_Smoothness", part == "eye" ? .9f : .55f);
            var e = L("Emission"); if (e) { m.SetTexture("_EmissiveColorMap", e); m.SetColor("_EmissiveColor", Color.white * 40); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
        }
    }

    /// <summary>Import settings for the kits: metre-scale static meshes, no imported materials (the factory makes them).</summary>
    public class KitModelImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            var mi = (ModelImporter)assetImporter;
            if (assetPath.StartsWith("Assets/ThirdParty/KB3D/"))
            {
                mi.animationType = ModelImporterAnimationType.None; mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                mi.importCameras = false; mi.importLights = false; mi.meshCompression = ModelImporterMeshCompression.Off;
                mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk;
                mi.isReadable = assetPath.Contains("/NEC/") || assetPath.Contains("/CPK/") || assetPath.Contains("Landing") || assetPath.Contains("Bldg") || assetPath.Contains("Tower");
                mi.useFileScale = true; mi.globalScale = 1;
            }
            else if (assetPath.StartsWith("Assets/ThirdParty/Facet64/") || assetPath.StartsWith("Assets/ThirdParty/Characters/"))
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                mi.importCameras = false; mi.importLights = false;
                if (assetPath.Contains("MechanicRobot")) { mi.animationType = ModelImporterAnimationType.Legacy; mi.importAnimation = true; }
                else if (assetPath.Contains("Rigged") || assetPath.Contains("CyborgGirl"))
                {
                    mi.animationType = ModelImporterAnimationType.Human; mi.importAnimation = true;
                    if (mi.avatarSetup == ModelImporterAvatarSetup.NoAvatar) mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                }
                else { mi.animationType = ModelImporterAnimationType.None; mi.importAnimation = false; }
            }
        }
        void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (assetPath.Contains("MechanicRobot")) clip.wrapMode = clip.name.Contains("Lever") ? WrapMode.Once : WrapMode.Loop;
        }
    }

    public class KitTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/ThirdParty/KB3D/Tex/") || assetPath.StartsWith("Assets/ThirdParty/KB3D/CPK/Tex/")) Apply((TextureImporter)assetImporter, assetPath);
            if (assetPath.StartsWith("Assets/Resources/UI/FUI/"))
            {
                var ti = (TextureImporter)assetImporter; ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.maxTextureSize = 1024;   // v7: BC7, no 4K RGBA32 sprites
            }
        }
        /// <summary>Normal maps as normal maps, mask maps linear, 2K, high-quality compression. Returns whether anything changed.</summary>
        public static bool Apply(TextureImporter ti, string path)
        {
            var n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant(); bool ch = false;
            void Set<T>(T now, T want, System.Action<T> set) { if (!EqualityComparer<T>.Default.Equals(now, want)) { set(want); ch = true; } }
            Set(ti.maxTextureSize, 2048, v => ti.maxTextureSize = v);
            Set(ti.textureCompression, TextureImporterCompression.CompressedHQ, v => ti.textureCompression = v);
            if (n.EndsWith("_normal") || n.Contains("_normal") && path.Contains("/CPK/")) Set(ti.textureType, TextureImporterType.NormalMap, v => ti.textureType = v);
            // the Cyberpunk kit wires some height maps (…_Bump, …_Rough) into its normal inputs: convert those from greyscale
            if (path.Contains("/CPK/") && (n.Contains("_bump") || n.EndsWith("_rough")))
            { Set(ti.textureType, TextureImporterType.NormalMap, v => ti.textureType = v); Set(ti.convertToNormalmap, true, v => ti.convertToNormalmap = v); Set(ti.heightmapScale, .04f, v => ti.heightmapScale = v); }
            if (n.EndsWith("_mask") || n.EndsWith("_cpkmask")) Set(ti.sRGBTexture, false, v => ti.sRGBTexture = v);
            Set(ti.anisoLevel, 8, v => ti.anisoLevel = v);
            return ch;
        }
    }
}
