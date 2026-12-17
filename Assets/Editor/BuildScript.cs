using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Configures the whole project from code (the repo carries only scripts, art and ProjectVersion.txt): an HDRP asset
    /// tuned for a rainy neon night (volumetrics, SSR, planar reflections, area lights, 16-bit colour), HDRP global
    /// settings, the HDRP materials (MatFactory), Windows player settings and the boot scene. Called by the cloud build.
    /// </summary>
    public static class BuildScript
    {
        public const string Version = "5.0.0";
        const string RenderDir = "Assets/Settings";

        [MenuItem("Night Shift/Configure Project")]
        public static void Configure()
        {
            Directory.CreateDirectory(RenderDir);
            var path = RenderDir + "/NightShiftHDRP.asset";
            var hd = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(path);
            if (hd == null) { hd = ScriptableObject.CreateInstance<HDRenderPipelineAsset>(); AssetDatabase.CreateAsset(hd, path); }
            var s = hd.currentPlatformRenderPipelineSettings;
            s.supportSSR = true; s.supportSSGI = true; s.supportSSRTransparent = false; s.supportSSAO = true; s.supportVolumetrics = true; s.supportDecals = true;
            s.supportMotionVectors = true; s.supportShadowMask = false; s.supportVolumetricClouds = true; s.supportWater = false;
            s.colorBufferFormat = RenderPipelineSettings.ColorBufferFormat.R16G16B16A16;
            s.supportedLitShaderMode = RenderPipelineSettings.SupportedLitShaderMode.DeferredOnly;
            s.lightProbeSystem = RenderPipelineSettings.LightProbeSystem.LegacyLightProbes;
            // DXR: ray-traced reflections, GI and AO on RTX cards (Ultra); DLSS pays for it
            s.supportRayTracing = true; s.supportedRayTracingMode = RenderPipelineSettings.SupportedRayTracingMode.Both;
            var dr = s.dynamicResolutionSettings; dr.enabled = true; dr.advancedUpscalersByPriority = new System.Collections.Generic.List<AdvancedUpscalers> { AdvancedUpscalers.DLSS }; dr.dynResType = DynamicResolutionType.Hardware;
            dr.DLSSUseOptimalSettings = true; dr.DLSSPerfQualitySetting = 2; dr.maxPercentage = 100; dr.minPercentage = 50; s.dynamicResolutionSettings = dr;
            var ll = s.lightLoopSettings;
            ll.planarReflectionAtlasSize = PlanarReflectionAtlasResolution.Resolution4096;
            ll.maxPunctualLightsOnScreen = 2048; ll.maxAreaLightsOnScreen = 128; ll.maxLightsPerClusterCell = 24; ll.maxPlanarReflectionOnScreen = 2; ll.maxCubeReflectionOnScreen = 16;
            ll.reflectionProbeTexCacheSize = ReflectionProbeTextureCacheResolution.Resolution4096x4096;
            s.lightLoopSettings = ll;
            hd.currentPlatformRenderPipelineSettings = s;
            EditorUtility.SetDirty(hd);

            GraphicsSettings.defaultRenderPipeline = hd;
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = hd; }
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, false);
            QualitySettings.vSyncCount = 1; QualitySettings.antiAliasing = 0; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.lodBias = 2; QualitySettings.shadowDistance = 150;

            // HDRP global settings (normally created by the HDRP wizard)
            try
            {
                var gsType = typeof(HDRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDRenderPipelineGlobalSettings");
                var ensure = gsType?.GetMethod("Ensure", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
                var gs = ensure?.Invoke(null, new object[] { true });
                Debug.Log("[NightShift] HDRP global settings: " + (gs != null ? AssetDatabase.GetAssetPath((UnityEngine.Object)gs) : "none"));
            }
            catch (Exception e) { Debug.LogWarning("[NightShift] HDRP global settings: " + e); }

            ConfigurePlayer();
            MatFactory.BuildAll(); MegascansFactory.BuildAll();
            ConfigureScene();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[NightShift] project configured");
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Night Shift"; PlayerSettings.productName = "Night Shift";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.enableFrameTimingStats = true;
            for (int q = 0; q < QualitySettings.names.Length; q++) { QualitySettings.SetQualityLevel(q, false); QualitySettings.streamingMipmapsActive = true; QualitySettings.streamingMipmapsMemoryBudget = 2500; QualitySettings.streamingMipmapsAddAllCameras = true; }
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = false; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;   // VideoMode applies the saved size at boot
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D12 });
            PlayerSettings.meshDeformation = MeshDeformation.GPU;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(.02f, .01f, .04f);
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps != null) { var so = new SerializedObject(ps); var p = so.FindProperty("activeInputHandler"); if (p != null) { p.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); } }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/icon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            if (layers != null && layers.arraySize > 12)
            {
                layers.GetArrayElementAtIndex(8).stringValue = "Car"; layers.GetArrayElementAtIndex(9).stringValue = "Traffic"; layers.GetArrayElementAtIndex(10).stringValue = "World"; layers.GetArrayElementAtIndex(11).stringValue = "Peds"; layers.GetArrayElementAtIndex(12).stringValue = "Props";
                tm.ApplyModifiedPropertiesWithoutUndo();
            }
            Physics.gravity = new Vector3(0, -9.81f * 1.6f, 0);
        }

        static void ConfigureScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            const string path = "Assets/Scenes/Main.unity";
            if (!File.Exists(path))
            {
                var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("NightShift").AddComponent<Boot>();
                EditorSceneManager.SaveScene(sc, path);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        }

        static string Env(string k, string d) { var v = Environment.GetEnvironmentVariable(k); return string.IsNullOrEmpty(v) ? d : v; }

        public static void BuildWindows()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            Configure();
            BuildConfiguredWindows();
        }

        public static void BuildConfiguredWindows()
        {
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.graphicsJobs = true;
            PlayerSettings.graphicsJobMode = GraphicsJobMode.Native;
            var asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(RenderDir + "/NightShiftHDRP.asset");
            var settings = asset.currentPlatformRenderPipelineSettings;
            var resolution = settings.dynamicResolutionSettings;
            resolution.advancedUpscalerNames = new System.Collections.Generic.List<string> { "DLSS", "STP" };
            resolution.DLSSPerfQualitySetting = (uint)UnityEngine.NVIDIA.DLSSQuality.MaximumQuality;
            resolution.DLSSUseOptimalSettings = true;
            resolution.useMipBias = true;
            settings.dynamicResolutionSettings = resolution;
            asset.currentPlatformRenderPipelineSettings = settings;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            var outDir = Env("OUTPUT", "Builds/Windows");
            var opts = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(),
                locationPathName = Path.Combine(outDir, "NightShift.exe"), target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[NightShift] windows build {report.summary.result} · {report.summary.totalErrors} errors · {report.summary.totalSize / 1048576f:0.0} MB");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        public static void Validate() { Configure(); Debug.Log("[NightShift] validate ok"); }
    }
}
