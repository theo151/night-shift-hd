using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>Texture import settings by name: *_n normal maps, *_m linear mask maps, chars/ crisp pixel textures,
    /// big atlases (signs, interiors) at full resolution with trilinear + anisotropic filtering.</summary>
    public class ImportRules : AssetPostprocessor
    {
        public override uint GetVersion() => 3;   // bump to reimport every texture when these rules change
        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/Resources/Sky/"))
            {   // Poly Haven lat-long HDRIs → cubemaps for the HDRI sky
                var si = (TextureImporter)assetImporter; si.textureShape = TextureImporterShape.TextureCube; si.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
                si.maxTextureSize = 2048; si.mipmapEnabled = true; si.textureCompression = TextureImporterCompression.CompressedHQ; si.sRGBTexture = false; return;
            }
            if (!assetPath.StartsWith("Assets/Art/")) return;
            var ti = (TextureImporter)assetImporter; var n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            ti.maxTextureSize = 4096; ti.mipmapEnabled = true; ti.anisoLevel = 8; ti.filterMode = FilterMode.Trilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.wrapMode = TextureWrapMode.Repeat;
            ti.streamingMipmaps = true;   // only the mips the camera needs stay in video memory
            if (n.EndsWith("_n")) { ti.textureType = TextureImporterType.NormalMap; ti.sRGBTexture = false; }
            else if (n.EndsWith("_m") || n.EndsWith("_d")) { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; }
            else { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; }
            if (assetPath.Contains("/chars/")) { ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; }
            if (n.StartsWith("fx_") || n == "signs" || n == "interiors" || n == "cabsign" || n == "ads" || n.StartsWith("decal_") || n.StartsWith("t3_") || n.StartsWith("k3_") || n.StartsWith("kv_")) ti.wrapMode = TextureWrapMode.Clamp;
            if (n.StartsWith("fx_") || n == "leaves" || (n.StartsWith("decal_") && n.EndsWith("_a")) || assetPath.Contains("/decals/")) ti.alphaIsTransparency = true;
            if (n == "fx_puff" || n == "fx_moon") { ti.wrapMode = TextureWrapMode.Clamp; ti.alphaIsTransparency = true; }
            if (n == "icon") { ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; }
        }
    }
}
