using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Material library. Every material is an HDRP asset made by the editor build step (EditorTools/MatFactory) in
    /// Resources/Mats, so all shader variants are compiled into the player. Runtime code only loads, clones and tints.
    /// </summary>
    public static partial class Mats
    {
        static readonly Dictionary<string, Material> cache = new();
        static readonly MaterialPropertyBlock mpb = new();
        public static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissiveColor = Shader.PropertyToID("_EmissiveColor"), BaseMapST = Shader.PropertyToID("_BaseColorMap_ST");

        /// <summary>Start a session from the material assets again. With domain reload off, the Editor keeps this cache
        /// between play sessions while destroying the runtime materials in it, so each session must rebuild its own.</summary>
        public static void Reset() => cache.Clear();
        public static Material Load(string path)
        {
            if (cache.TryGetValue(path, out var m) && (m || path == "Default")) return m;
            m = Resources.Load<Material>("Mats/" + path);
            if (m == null) { if (path != "Default") Debug.LogWarning("[NightShift] missing material " + path); m = path == "Default" ? null : Load("Default"); }
            cache[path] = m; return m;
        }
        public static Material Model(string file, string name) => Load(file + "/" + Clean(name));
        public static Material City(string name) => Load("City/" + name);
        public static string Clean(string n) { var c = n.ToCharArray(); for (int i = 0; i < c.Length; i++) if ("/\\:*?\"<>|. ".IndexOf(c[i]) >= 0) c[i] = '_'; return new string(c); }

        /// <summary>Per-renderer colour override for one material slot (keeps the shared material). Linear colour.</summary>
        public static void Tint(Renderer r, int slot, Color linear)
        {
            r.GetPropertyBlock(mpb, slot); mpb.SetVector(BaseColor, new Vector4(linear.r, linear.g, linear.b, 1)); r.SetPropertyBlock(mpb, slot); mpb.Clear();
        }
        /// <summary>Emission override in linear nits (HDRP's _EmissiveColor = colour × intensity).</summary>
        public static void Emit(Renderer r, int slot, Color nitsLinear)
        {
            r.GetPropertyBlock(mpb, slot); mpb.SetVector(EmissiveColor, new Vector4(nitsLinear.r, nitsLinear.g, nitsLinear.b, 1)); r.SetPropertyBlock(mpb, slot); mpb.Clear();
        }
        /// <summary>Tint every slot whose material name matches.</summary>
        public static void TintNamed(GameObject root, string matName, Color c, bool emissive = false, float nits = 0)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var sm = r.sharedMaterials;
                for (int i = 0; i < sm.Length; i++)
                    if (sm[i] != null && sm[i].name == matName) { Tint(r, i, c); if (emissive) Emit(r, i, c * nits); }
            }
        }
        public static int Slot(Renderer r, string matName) { var sm = r.sharedMaterials; for (int i = 0; i < sm.Length; i++) if (sm[i] != null && sm[i].name == matName) return i; return -1; }
    }
}
