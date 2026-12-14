using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Turns the Megascans packs under Art/Megascans/&lt;key&gt;/ (meshes + _a/_n/_m textures written by
    /// Work/tools/ms_models.py) into one HDRP material per pack and one prefab per mesh variant, so the runtime can
    /// <c>Resources.LoadAll&lt;GameObject&gt;("Megascans/&lt;key&gt;")</c>. Plants get alpha clipping, double-sided lighting
    /// and the translucent material type (rain-lit leaves glow a little when backlit by lamps).
    /// </summary>
    public static class MegascansFactory
    {
        const string Root = "Assets/Art/Megascans", Out = "Assets/Resources/Megascans";
        public static void BuildAll()
        {
            if (!Directory.Exists(Root)) return;
            var lit = Shader.Find("HDRP/Lit"); int n = 0;
            foreach (var dir in Directory.GetDirectories(Root))
            {
                var key = Path.GetFileName(dir).Replace('\\', '/'); var p = Root + "/" + key + "/";
                Texture2D T(string s) => AssetDatabase.LoadAssetAtPath<Texture2D>(p + key + s + ".png");
                var a = T("_a"); if (a == null) continue;
                bool plant = key.Contains("ivy") || key.Contains("weeds") || key.Contains("grass");
                var matPath = p + key + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, matPath); }
                m.SetTexture("_BaseColorMap", a); m.SetTexture("_NormalMap", T("_n")); m.SetTexture("_MaskMap", T("_m"));
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", key.Contains("dustbin") ? 1 : 0);
                m.SetFloat("_SmoothnessRemapMin", plant ? .1f : .05f); m.SetFloat("_SmoothnessRemapMax", plant ? .75f : .85f);   // rain sheen
                m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
                if (plant)
                {
                    m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", .45f);
                    m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_DoubleSidedNormalMode", 1);   // mirror
                    var t = T("_t");
                    if (t != null) { m.SetFloat("_MaterialID", 5); m.SetTexture("_ThicknessMap", t); m.SetFloat("_Thickness", .5f); }
                }
                m.enableInstancing = true;
                HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m);
                foreach (var fbx in Directory.GetFiles(dir, "*.fbx"))
                {
                    var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx.Replace('\\', '/')); if (src == null) continue;
                    var go = Object.Instantiate(src); go.name = Path.GetFileNameWithoutExtension(fbx);
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
                        if (plant) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    }
                    foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                    Directory.CreateDirectory(Out + "/" + key); PrefabUtility.SaveAsPrefabAsset(go, Out + "/" + key + "/" + go.name + ".prefab"); Object.DestroyImmediate(go); n++;
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[NightShift] megascans prefabs: " + n);
        }
    }

    public class MegascansImportRules : AssetPostprocessor
    {
        public override int GetPostprocessOrder() => 10;   // after ImportRules
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Art/Megascans/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.importCameras = false; mi.importLights = false;
            mi.isReadable = false; mi.meshCompression = ModelImporterMeshCompression.Off; mi.addCollider = false;
            mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk;
        }
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/Megascans/")) return;
            var ti = (TextureImporter)assetImporter; var n = Path.GetFileNameWithoutExtension(assetPath);
            ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.anisoLevel = 8; ti.filterMode = FilterMode.Trilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            if (n.EndsWith("_n")) { ti.textureType = TextureImporterType.NormalMap; ti.sRGBTexture = false; }
            else if (n.EndsWith("_m") || n.EndsWith("_t")) { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; }
            else { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = .45f; }
        }
    }
}
