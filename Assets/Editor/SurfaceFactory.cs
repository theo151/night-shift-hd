using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Scanned surfaces: unzip a Megascans (or any PBR) texture set into Art/Surfaces/&lt;key&gt;/ and this builds
    /// Resources/Mats/Surfaces/&lt;key&gt;.mat for HDRP. It finds the maps by name (BaseColor/Albedo, Normal, Roughness or
    /// Gloss, AO), packs HDRP's mask map (metal, AO, detail, smoothness) into &lt;key&gt;_mask.png beside them, and tiles the
    /// material at the scan's real size (2 m unless the folder name ends in _1m / _4m). DirectX normal maps (named DX)
    /// get their green channel flipped. Also makes the oil-stain and tyre-mark decals the car park uses.
    /// Runs by itself whenever files land in Art/Surfaces; Night Shift → Build surfaces runs it by hand.
    /// </summary>
    public static class SurfaceFactory
    {
        const string Root = "Assets/Art/Surfaces", Out = "Assets/Resources/Mats/Surfaces";
        static readonly string[] Images = { ".png", ".jpg", ".jpeg", ".tga", ".tif", ".tiff", ".exr" };

        [MenuItem("Night Shift/Build surfaces")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Root); Directory.CreateDirectory(Out);
            int n = 0;
            foreach (var dir in Directory.GetDirectories(Root)) if (Build(dir.Replace('\\', '/'))) n++;
            Decals();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log($"[NightShift] surfaces built: {n}");
        }

        static string Find(string[] files, params string[] keys) =>
            files.FirstOrDefault(f => { var s = Path.GetFileNameWithoutExtension(f).ToLowerInvariant(); return !s.EndsWith("_mask") && keys.Any(k => s.Contains(k)); });

        static bool Build(string dir)
        {
            var key = Path.GetFileName(dir);
            var files = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).Where(f => Images.Contains(Path.GetExtension(f).ToLowerInvariant())).ToArray();
            string albedo = Find(files, "basecolor", "base_color", "albedo", "diffuse", "_color"), normal = Find(files, "normal");
            string rough = Find(files, "roughness", "rough"), gloss = Find(files, "gloss"), ao = Find(files, "_ao", "ambientocclusion", "occlusion", "ao_", "-ao");
            if (albedo == null) { Debug.LogWarning($"[NightShift] surface {key}: no base colour map found"); return false; }
            Texture2D Load(string p) => p == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            // the mask: built at the roughness map's size, at most 2K
            var src = Load(rough) ?? Load(gloss); var occ = Load(ao);
            Texture2D mask = null;
            if (src != null || occ != null)
            {
                int size = Mathf.Min(2048, (src ?? occ).width);
                Color[] R = Sample(src, size), A = Sample(occ, size); bool fromGloss = src != null && rough == null;
                var px = new Color[size * size];
                for (int i = 0; i < px.Length; i++)
                {
                    float sm = R != null ? (fromGloss ? R[i].r : 1 - R[i].r) : .4f, o = A != null ? A[i].r : 1;
                    px[i] = new Color(0, o, 1, sm);
                }
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false, true); t.SetPixels(px); t.Apply();
                var maskPath = dir + "/" + key + "_mask.png"; File.WriteAllBytes(maskPath, t.EncodeToPNG()); Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(maskPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(maskPath); ti.sRGBTexture = false; ti.mipmapEnabled = true; ti.anisoLevel = 8; ti.SaveAndReimport();
                mask = Load(maskPath);
            }
            var scan = ScanArea(dir, key);
            var matPath = Out + "/" + key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, matPath); }
            m.SetTexture("_BaseColorMap", Load(albedo)); m.SetColor("_BaseColor", Color.white);
            m.SetTextureScale("_BaseColorMap", new Vector2(1 / scan.x, 1 / scan.y));
            if (normal != null) { m.SetTexture("_NormalMap", Load(normal)); m.SetFloat("_NormalScale", 1); }
            if (mask != null)
            {
                m.SetTexture("_MaskMap", mask);
                m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 0);
                m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
                m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            }
            else { m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", .4f); }
            m.enableInstancing = true; HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m);
            Debug.Log($"[NightShift] surface {key}: {Path.GetFileName(albedo)}, {Path.GetFileName(normal ?? "-")}, {Path.GetFileName(rough ?? gloss ?? "-")}, {Path.GetFileName(ao ?? "-")} ({scan.x}x{scan.y} m)");
            return true;
        }

        /// <summary>The scan's real size: Megascans' json "scanArea" (e.g. "2x1 m"), else a _1m/_4m folder suffix, else 2 m.</summary>
        static Vector2 ScanArea(string dir, string key)
        {
            foreach (var j in Directory.GetFiles(dir, "*.json"))
            {
                var m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(j), "\"scanArea\"[^}]*?\"value\"\\s*:\\s*\"([0-9.]+)\\s*x\\s*([0-9.]+)");
                if (m.Success && float.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w) && float.TryParse(m.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h) && w > 0 && h > 0) return new Vector2(w, h);
            }
            float s = key.EndsWith("_1m") ? 1 : key.EndsWith("_4m") ? 4 : 2; return new Vector2(s, s);
        }

        /// <summary>Reads a texture's red channel at size×size through the GPU (no need for the importer's read flag).</summary>
        static Color[] Sample(Texture2D t, int size)
        {
            if (t == null) return null;
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(t, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
            var read = new Texture2D(size, size, TextureFormat.RGBA32, false, true); read.ReadPixels(new Rect(0, 0, size, size), 0, 0); read.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels(); Object.DestroyImmediate(read); return px;
        }

        // ------------------------------------------------------------------ decals: oil where cars stand, rubber where they turn
        static void Decals()
        {
            MakeDecal("decal_oil", 512, (u, v, rnd) =>
            {
                float d = new Vector2(u - .5f, v - .5f).magnitude * 2;
                float n = Mathf.PerlinNoise(u * 6 + rnd, v * 6) * .6f + Mathf.PerlinNoise(u * 19, v * 19 + rnd) * .4f;
                float a = Mathf.Clamp01((1 - d * (1.1f + n * .7f)) * 2.2f) * (.55f + .45f * Mathf.PerlinNoise(u * 40, v * 40));
                return new Color(.035f, .03f, .028f, a * .85f);
            });
            MakeDecal("decal_tyre", 512, (u, v, rnd) =>
            {
                float lane = Mathf.Min(Mathf.Abs(u - .3f), Mathf.Abs(u - .7f));
                float a = Mathf.Clamp01(1 - lane / .07f) * Mathf.Sin(v * Mathf.PI) * (.4f + .6f * Mathf.PerlinNoise(u * 30, v * 4 + rnd));
                return new Color(.02f, .02f, .02f, a * .6f);
            });
        }

        static void MakeDecal(string key, int size, System.Func<float, float, float, Color> f)
        {
            var texPath = Root + "/" + key + ".png";
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size]; float rnd = key.Length * 3.7f;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) px[y * size + x] = f((x + .5f) / size, (y + .5f) / size, rnd);
            t.SetPixels(px); t.Apply(); File.WriteAllBytes(texPath, t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(texPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
            var matPath = Out + "/" + key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(Shader.Find("HDRP/Decal")); AssetDatabase.CreateAsset(m, matPath); }
            m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath)); m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_AffectAlbedo", 1); m.SetFloat("_AffectNormal", 0);
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m);
        }
    }

    /// <summary>Builds surfaces when new texture sets are dropped into Art/Surfaces.</summary>
    public class SurfaceImportWatch : AssetPostprocessor
    {
        static bool queued;
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (queued || Application.isPlaying) return;
            bool fresh = imported.Any(p => p.StartsWith("Assets/Art/Surfaces/") && p.Count(ch => ch == '/') >= 4 && !p.EndsWith("_mask.png") && !p.EndsWith(".meta"));
            if (!fresh) return;
            queued = true; EditorApplication.delayCall += () => { queued = false; SurfaceFactory.BuildAll(); };
        }
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/Surfaces/")) return;
            var ti = (TextureImporter)assetImporter; var n = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            ti.maxTextureSize = 2048;   // 4K scans at 2K: the scans hold up and the memory budget does too ti.mipmapEnabled = true; ti.anisoLevel = 8; ti.filterMode = FilterMode.Trilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            bool colour = n.Contains("basecolor") || n.Contains("base_color") || n.Contains("albedo") || n.Contains("diffuse") || n.Contains("decal_");
            if (n.Contains("normal")) { ti.textureType = TextureImporterType.NormalMap; ti.sRGBTexture = false; }
            else ti.sRGBTexture = colour;
            if (n.Contains("normal") && (n.Contains("_dx") || n.Contains("directx"))) ti.flipGreenChannel = true;
        }
    }
}
