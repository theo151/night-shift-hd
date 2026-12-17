using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Turns the Adam Character Pack models (Assets/ThirdParty/AdamPack: the Guard, Adam, the crowd android and Lu)
    /// into HDRP characters the game can spawn: every material slot gets an HDRP Lit material built from the pack's
    /// albedo / normal / AO / gloss maps (mask map packed here: metal, AO, smoothness), and a ready prefab is saved to
    /// Resources/Cast. Night Shift → Build cast. Runs by itself once after the pack is imported.
    /// </summary>
    public static class CastFactory
    {
        const string Src = "Assets/ThirdParty/AdamPack", Out = "Assets/Resources/Cast", MatOut = "Assets/Resources/Cast/Materials";

        [InitializeOnLoadMethod]
        static void Auto()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying || !AssetDatabase.IsValidFolder(Src)) return;
                if (AssetDatabase.LoadAssetAtPath<GameObject>(Out + "/Guard.prefab") != null) return;
                Build();
            };
        }

        [MenuItem("Night Shift/Build cast")]
        public static void Build()
        {
            Directory.CreateDirectory(Out); Directory.CreateDirectory(MatOut); AssetDatabase.Refresh();
            // make sure the models went through CastModelImport (they may have been imported before it existed)
            foreach (var f in Directory.GetFiles(Src, "*.*", SearchOption.AllDirectories))
                if (f.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) AssetDatabase.ImportAsset(f.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            Make("Guard", Src + "/Guard/Guard.FBX", slot =>
            {
                string tx = Src + "/Guard/Textures/";
                if (slot.Contains("Body_01")) return Set(slot, tx + "Guard_albedo_01.TIF", tx + "Guard_NM_01.TIF", tx + "Guard_AO_01.TIF", tx + "Guard_Refl_01.TIF", .6f);
                if (slot.Contains("Body_02")) return Set(slot, tx + "Guard_albedo_02.TIF", tx + "Guard_NM_02.TIF", tx + "Guard_AO_02.TIF", tx + "Guard_Refl_02.TIF", .6f);
                if (slot.Contains("Head")) return Set(slot, tx + "Guard_Head_white_albedo.TIF", tx + "Guard_Head_white_NM.TIF", null, tx + "Guard_Head_white_reflect_Asmoothness.TIF", .4f);
                return Plain(slot, new Color(.02f, .02f, .02f), .8f);
            });
            Make("Adam", Src + "/Adam/Adam.FBX", slot => AdamSlot(slot, false));
            Make("Android", Src + "/Adam/Crowd_LOD0.FBX", slot =>
            {
                string tx = Src + "/Adam/Textures/LOD_Textures/Adam_LOD_02_";
                return slot.Contains("Torso") ? Set(slot, tx + "Torso_a.tif", tx + "Torso_n.tif", tx + "Torso_o.tif", tx + "Torso_sg.tif", .3f, tx + "Torso_glow.tif")
                                              : Set(slot, tx + "Limbs_a.tif", tx + "Limbs_n.tif", tx + "Limbs_o.tif", tx + "Limbs_sg.tif", .3f);
            });
            Make("Lu", Src + "/Lu/Lu.FBX", slot =>
            {
                string tx = Src + "/Lu/Textures/";
                if (slot.Contains("Head")) return Set(slot, tx + "Lieutenant_head_diffuse.tif", tx + "Lieutenant_head_normal.tif", tx + "Lieutenant_head_ao.tif", null, 0, null, .45f);
                if (slot.Contains("Jacket")) return Set(slot, tx + "Lieutenant_jacket_diffuse.tif", tx + "Lieutenant_jacket_normal.tif", tx + "Lieutenant_jacket_ao.tif", null, 0, null, .35f);
                return Set(slot, tx + "Lieutenant_Body_diffuse.tif", tx + "Lieutenant_body_normal.tif", tx + "Lieutenant_Body_ao.tif", null, 0, null, .4f);
            });
            // the pack's own motions, as standalone humanoid clips the people library picks up
            foreach (var (fbx, name) in new[] { (Src + "/Guard/Guard_Idle.FBX", "Guard Idle"), (Src + "/Adam/Adam_Walk.FBX", "Android Walk"), (Src + "/Lu/Lu_Walk.FBX", "Lu Walk") })
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                if (clip == null) continue;
                var copy = Object.Instantiate(clip); copy.name = name;
                var st = AnimationUtility.GetAnimationClipSettings(copy); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(copy, st);
                AssetDatabase.CreateAsset(copy, $"Assets/Resources/Anim/{name}.anim");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[NightShift] cast built: " + string.Join(", ", Directory.GetFiles(Out, "*.prefab").Select(Path.GetFileNameWithoutExtension)));
        }

        static Material AdamSlot(string slot, bool _)
        {
            string tx = Src + "/Adam/Textures/Adam_";
            foreach (var part in new[] { "Arms", "Legs", "Torso", "Head" })
                if (slot.ToLowerInvariant().Contains(part.ToLowerInvariant()))
                {
                    float metal = slot.Contains("metal") ? 1 : 0;
                    return Set(slot, tx + part + "_a.tif", tx + part + "_n.tif", tx + part + "_o.tif", tx + part + "_sg.tif", metal);
                }
            if (slot.ToLowerInvariant().Contains("monitor")) return Plain(slot, new Color(.05f, .3f, .35f), .9f, new Color(.2f, 1f, 1f) * 40);
            if (slot.ToLowerInvariant().Contains("red")) return Plain(slot, new Color(.5f, .05f, .03f), .6f);
            return Plain(slot, new Color(.06f, .06f, .065f), .6f, default, 1);
        }

        static void Make(string name, string fbx, System.Func<string, Material> mat)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (model == null) { Debug.LogWarning("[NightShift] cast: missing " + fbx); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            var cache = new Dictionary<string, Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    string slot = arr[i] ? arr[i].name : r.name + "_" + i;
                    if (!cache.TryGetValue(slot, out var m)) cache[slot] = m = mat(slot);
                    arr[i] = m;
                }
                r.sharedMaterials = arr;
                if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = true; smr.motionVectorGenerationMode = MotionVectorGenerationMode.Object; }
            }
            var an = go.GetComponent<Animator>(); if (an) { an.runtimeAnimatorController = null; an.applyRootMotion = false; }
            PrefabUtility.SaveAsPrefabAsset(go, $"{Out}/{name}.prefab"); Object.DestroyImmediate(go);
        }

        static Texture2D Tex(string p) => string.IsNullOrEmpty(p) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(p);

        static Material New(string slot)
        {
            string path = $"{MatOut}/{San(slot)}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, path); }
            return m;
        }
        static string San(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s; }

        static Material Plain(string slot, Color c, float smooth, Color emit = default, float metal = 0)
        {
            var m = New(slot); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (emit.maxColorComponent > 0) { m.SetColor("_EmissiveColor", emit); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>HDRP Lit from a spec/gloss set: gloss comes from the alpha of the gloss/reflection map.</summary>
        static Material Set(string slot, string albedo, string normal, string ao, string gloss, float metal, string glow = null, float smooth = .45f)
        {
            var m = New(slot);
            var a = Tex(albedo); m.SetTexture("_BaseColorMap", a); m.SetColor("_BaseColor", Color.white);
            var n = Tex(normal); if (n) { FixNormal(normal); m.SetTexture("_NormalMap", n); m.SetFloat("_NormalScale", 1); }
            var maskPath = $"{MatOut}/{San(slot)}_mask.png";
            var aoT = Tex(ao); var gT = Tex(gloss);
            if (aoT || gT)
            {
                const int S = 1024; var aoPx = Read(aoT, S); var gPx = Read(gT, S); var px = new Color[S * S];
                for (int i = 0; i < px.Length; i++) px[i] = new Color(metal, aoPx != null ? aoPx[i].r : 1, 0, gPx != null ? gPx[i].a : smooth);
                var t = new Texture2D(S, S, TextureFormat.RGBA32, true, true); t.SetPixels(px); t.Apply();
                File.WriteAllBytes(maskPath, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(maskPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(maskPath); ti.sRGBTexture = false; ti.mipmapEnabled = true; ti.SaveAndReimport();
                m.SetTexture("_MaskMap", Tex(maskPath));
                m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
                m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            }
            else { m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); }
            var gl = Tex(glow); if (gl) { m.SetTexture("_EmissiveColorMap", gl); m.SetColor("_EmissiveColor", new Color(.4f, 1f, 1f) * 30); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
        }

        static void FixNormal(string p)
        {
            var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti == null || ti.textureType == TextureImporterType.NormalMap) return;
            ti.textureType = TextureImporterType.NormalMap; ti.maxTextureSize = 2048; ti.SaveAndReimport();
        }

        static Color[] Read(Texture2D t, int size)
        {
            if (t == null) return null;
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(t, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
            var read = new Texture2D(size, size, TextureFormat.RGBA32, false, true); read.ReadPixels(new Rect(0, 0, size, size), 0, 0); read.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels(); Object.DestroyImmediate(read); return px;
        }
    }

    /// <summary>The pack's models: humanoid, with their own materials embedded (named after the FBX's) instead of the
    /// pack's Standard-shader .mat files, which were not imported.</summary>
    public class CastModelImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/ThirdParty/AdamPack/")) return;
            var mi = (ModelImporter)assetImporter;
            foreach (var kv in mi.GetExternalObjectMap()) mi.RemoveRemap(kv.Key);
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.animationType = ModelImporterAnimationType.Human;
            if (mi.avatarSetup == ModelImporterAvatarSetup.NoAvatar) mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }
    }

    /// <summary>The pack's tif textures are 4K; cap them at 2K so the build and memory stay sane.</summary>
    public class CastTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/ThirdParty/AdamPack/")) return;
            var ti = (TextureImporter)assetImporter; ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.CompressedHQ;
            var n = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            if (n.EndsWith("_n") || n.Contains("_nm") || n.Contains("normal")) { ti.textureType = TextureImporterType.NormalMap; }
            if (n.EndsWith("_o") || n.Contains("_ao") || n.EndsWith("_sg") || n.Contains("refl")) ti.sRGBTexture = false;
        }
    }
}
