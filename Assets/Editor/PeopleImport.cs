using System.IO;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Import rules for the scanned people and their motion: bodies in Resources/People become humanoid rigs (avatar
    /// from the model, no imported materials: Peds builds HDRP skin at runtime); clips in Resources/Anim become humanoid
    /// clips named after their file, looping, with rotation and height baked into the pose and travel left as root
    /// motion (which Peds ignores: it moves people itself). Textures there are capped at 2K. Night Shift → Reimport
    /// people forces a fresh import if anything was imported before these rules existed.
    /// </summary>
    public class PeopleImport : AssetPostprocessor
    {
        const string People = "Assets/Resources/People/", Anim = "Assets/Resources/Anim/";
        public override uint GetVersion() => 4;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(People) && !assetPath.StartsWith(Anim)) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importCameras = false; mi.importLights = false;
            mi.isReadable = false; mi.importBlendShapes = false;
            if (assetPath.StartsWith(People)) { mi.importAnimation = false; mi.optimizeGameObjects = false; }
            else mi.importAnimation = true;
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Anim)) return;
            var mi = (ModelImporter)assetImporter; var file = Path.GetFileNameWithoutExtension(assetPath);
            var clips = mi.defaultClipAnimations; if (clips == null || clips.Length == 0) return;
            bool loop = !(file.StartsWith("Stop") || file.Contains("Look Back"));
            for (int i = 0; i < clips.Length; i++)
            {
                var c = clips[i];
                c.name = clips.Length == 1 ? file : file + " " + i;
                c.loopTime = loop; c.loopPose = loop;
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = false; c.heightFromFeet = true;   // feet on the root: nobody sinks into the floor
                c.lockRootPositionXZ = false;
                clips[i] = c;
            }
            mi.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(People)) return;
            var ti = (TextureImporter)assetImporter; var n = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.anisoLevel = 4; ti.textureCompression = TextureImporterCompression.CompressedHQ;
            if (n.EndsWith("_norm")) { ti.textureType = TextureImporterType.NormalMap; ti.sRGBTexture = false; }
        }

        [MenuItem("Night Shift/Reimport people")]
        static void Reimport()
        {
            foreach (var root in new[] { "Assets/Resources/People", "Assets/Resources/Anim" })
                if (AssetDatabase.IsValidFolder(root))
                    foreach (var guid in AssetDatabase.FindAssets("", new[] { root }))
                        AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            Debug.Log("[NightShift] people reimported");
        }
    }
}
