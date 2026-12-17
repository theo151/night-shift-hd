using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>Neon Edge UI art (Resources/UIArt, drawn by tools/ui/export.py at 1080p pixel scale): crisp sprites,
    /// no mipmaps or compression, with 9-slice borders on the pieces that stretch.</summary>
    public class UIArtImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/UIArt/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp; ti.spritePixelsPerUnit = 100; ti.sRGBTexture = true; ti.npotScale = TextureImporterNPOTScale.None;
            var n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            ti.spriteBorder = n switch
            {
                "tag" => new Vector4(4, 0, 16, 0),
                "tag_hatch" => new Vector4(4, 0, 64, 0),
                "keycap" => new Vector4(8, 8, 10, 8),
                "hud_inst" or "hud_inst_lit" => new Vector4(12, 0, 12, 0),
                "choice_row" or "choice_row_sel" => new Vector4(16, 14, 84, 14),
                _ => Vector4.zero,
            };
        }
    }
}
