using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>Texture import settings by name: *_n normal maps, *_m linear mask maps, chars/ crisp pixel textures,
    /// big atlases (signs, interiors) at full resolution with trilinear + anisotropic filtering.</summary>
    public class ImportRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;
            var ti = (TextureImporter)assetImporter; var n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            ti.maxTextureSize = 4096; ti.mipmapEnabled = true; ti.anisoLevel = 8; ti.filterMode = FilterMode.Trilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.wrapMode = TextureWrapMode.Repeat;
            if (n.EndsWith("_n")) { ti.textureType = TextureImporterType.NormalMap; ti.sRGBTexture = false; }
            else if (n.EndsWith("_m")) { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; }
            else { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; }
            if (assetPath.Contains("/chars/")) { ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; }
            if (n.StartsWith("fx_") || n == "signs" || n == "interiors" || n == "cabsign") ti.wrapMode = TextureWrapMode.Clamp;
            if (n.StartsWith("fx_") || n == "leaves") ti.alphaIsTransparency = true;
            if (n == "icon") { ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; }
        }
    }
}
