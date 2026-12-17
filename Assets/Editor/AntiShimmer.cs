using UnityEditor;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Turns on HDRP geometric specular anti-aliasing for every Lit material the game loads. Wet, glossy surfaces seen
    /// at a distance (window glass, puddles, rain-dark facades, chrome) otherwise sparkle from pixel to pixel as the
    /// camera moves: the highlight lands on a different sub-pixel normal each frame. Specular AA widens the highlight
    /// where the normal varies faster than a pixel, which is exactly the distant case. Runs once per version.
    /// </summary>
    [InitializeOnLoad]
    public static class AntiShimmer
    {
        const int Version = 1;
        static AntiShimmer() { EditorApplication.delayCall += () => { if (EditorPrefs.GetInt("ns.antishimmer", 0) < Version) ApplyAll(); }; }

        public static bool Apply(Material m)
        {
            if (!m || !m.HasProperty("_EnableGeometricSpecularAA") || !m.shader || !m.shader.name.StartsWith("HDRP/")) return false;
            m.SetFloat("_EnableGeometricSpecularAA", 1);
            m.SetFloat("_SpecularAAScreenSpaceVariance", .18f);
            m.SetFloat("_SpecularAAThreshold", .22f);
            return true;
        }

        [MenuItem("Night Shift/Diagnostics/Apply specular anti-aliasing")]
        public static void ApplyAll()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Resources" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!Apply(m)) continue;
                HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); n++;
            }
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt("ns.antishimmer", Version);
            Debug.Log($"[NightShift] specular anti-aliasing on {n} materials");
        }
    }
}
