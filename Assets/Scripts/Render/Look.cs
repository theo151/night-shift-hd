using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The picture: a physically lit rainy night. One global HDRP volume (fixed night exposure, volumetric fog that the
    /// lamps and neon cut beams through, a city-glow gradient sky, SSR + SSAO + contact shadows, bloom, a teal/sodium
    /// split grade, grain, light chromatic aberration, motion blur) and a realtime planar reflection probe that follows
    /// the camera at street level so puddles mirror the signs. Quality presets trade the expensive parts.
    /// </summary>
    public class Look : MonoBehaviour
    {
        public static Look I;
        public Camera cam; public HDAdditionalCameraData hdCam;
        public VolumeProfile profile; Volume volume;
        public Fog fog; public Exposure exposure; public Bloom bloom; public ColorAdjustments color; public MotionBlur motion; public DepthOfField dof;
        public ScreenSpaceReflection ssr; public ChromaticAberration ca; public Vignette vignette; public FilmGrain grain; public LensDistortion lens;
        public GradientSky sky; public VisualEnvironment env; public ShadowsMidtonesHighlights smh; public SplitToning split; public WhiteBalance wb;
        PlanarReflectionProbe planar; Light moon;
        public int quality = 2;          // 0 low, 1 high, 2 ultra
        public float baseEV = 3.0f;      // night exposure

        public static Look Create()
        {
            var go = new GameObject("Look"); DontDestroyOnLoad(go); I = go.AddComponent<Look>(); I.Build(); return I;
        }

        static T Add<T>(VolumeProfile p) where T : VolumeComponent { var c = p.Add<T>(true); c.active = true; return c; }

        void Build()
        {
            // camera
            var cgo = new GameObject("MainCamera"); cgo.tag = "MainCamera"; DontDestroyOnLoad(cgo);
            cam = cgo.AddComponent<Camera>(); cam.nearClipPlane = .1f; cam.farClipPlane = 2500; cam.fieldOfView = 62; cam.allowHDR = true;
            hdCam = cgo.AddComponent<HDAdditionalCameraData>();
            hdCam.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            hdCam.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            hdCam.taaSharpenStrength = .55f;
            hdCam.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
            hdCam.volumeLayerMask = ~0;
            cgo.AddComponent<AudioListener>();

            // volume
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var vgo = new GameObject("GlobalVolume"); vgo.transform.SetParent(transform);
            volume = vgo.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 10; volume.sharedProfile = profile;

            env = Add<VisualEnvironment>(profile);
            env.skyType.Override((int)SkyType.Gradient);
            env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            sky = Add<GradientSky>(profile);
            sky.top.Override(new Color(.03f, .03f, .11f)); sky.middle.Override(new Color(.24f, .07f, .26f)); sky.bottom.Override(new Color(.09f, .05f, .16f));
            sky.gradientDiffusion.Override(1.6f);
            sky.exposure.Override(1.5f);
            sky.updateMode.Override(EnvironmentUpdateMode.OnChanged);

            exposure = Add<Exposure>(profile);
            exposure.mode.Override(ExposureMode.Fixed); exposure.fixedExposure.Override(baseEV);

            fog = Add<Fog>(profile);
            fog.enabled.Override(true);
            fog.meanFreePath.Override(42f);
            fog.baseHeight.Override(14f); fog.maximumHeight.Override(160f);
            fog.maxFogDistance.Override(2000f);
            fog.colorMode.Override(FogColorMode.SkyColor);
            fog.mipFogMaxMip.Override(.6f);
            fog.enableVolumetricFog.Override(true);
            fog.albedo.Override(new Color(.86f, .74f, .98f));
            fog.anisotropy.Override(.7f);
            fog.globalLightProbeDimmer.Override(.85f);
            fog.depthExtent.Override(180f); fog.sliceDistributionUniformity.Override(.6f);
            fog.denoisingMode.Override(FogDenoisingMode.Gaussian);

            bloom = Add<Bloom>(profile);
            bloom.intensity.Override(.45f); bloom.scatter.Override(.78f); bloom.threshold.Override(.8f);
            bloom.anamorphic.Override(true);

            var tone = Add<Tonemapping>(profile); tone.mode.Override(TonemappingMode.ACES);

            color = Add<ColorAdjustments>(profile);
            color.contrast.Override(14f); color.saturation.Override(15f); color.postExposure.Override(0f);
            wb = Add<WhiteBalance>(profile); wb.temperature.Override(-3f); wb.tint.Override(6f);
            split = Add<SplitToning>(profile);
            split.shadows.Override(new Color(.5f, .28f, .85f)); split.highlights.Override(new Color(1f, .55f, .42f)); split.balance.Override(-10f);
            smh = Add<ShadowsMidtonesHighlights>(profile);
            smh.shadows.Override(new Vector4(1.04f, .9f, 1.14f, .05f));
            smh.highlights.Override(new Vector4(1.04f, 1f, .96f, 0f));

            grain = Add<FilmGrain>(profile); grain.type.Override(FilmGrainLookup.Thin2); grain.intensity.Override(.22f); grain.response.Override(.8f);
            vignette = Add<Vignette>(profile); vignette.intensity.Override(.28f); vignette.smoothness.Override(.5f);
            ca = Add<ChromaticAberration>(profile); ca.intensity.Override(.07f);
            lens = Add<LensDistortion>(profile); lens.intensity.Override(0f);
            motion = Add<MotionBlur>(profile); motion.intensity.Override(.35f);
            dof = Add<DepthOfField>(profile); dof.focusMode.Override(DepthOfFieldMode.Off);

            ssr = Add<ScreenSpaceReflection>(profile);
            ssr.enabled.Override(true);
            ssr.quality.Override((int)ScalableSettingLevelParameter.Level.High);
            ssr.reflectSky.Override(true);

            var ao = Add<ScreenSpaceAmbientOcclusion>(profile);
            ao.intensity.Override(1.4f); ao.radius.Override(1.6f); ao.quality.Override((int)ScalableSettingLevelParameter.Level.High);
            var cs = Add<ContactShadows>(profile); cs.enable.Override(true); cs.length.Override(.25f);
            var sh = Add<HDShadowSettings>(profile); sh.maxShadowDistance.Override(160f);
            var il = Add<IndirectLightingController>(profile); il.indirectDiffuseLightingMultiplier.Override(2.6f); il.reflectionLightingMultiplier.Override(1f);

            // purple moon key (the v2.1 night palette): facades read in colour, shadows stay violet
            var mgo = new GameObject("Moon"); mgo.transform.SetParent(transform); mgo.transform.rotation = Quaternion.Euler(38, -35, 0);
            moon = mgo.AddComponent<Light>(); mgo.AddHDLight(LightType.Directional);
            moon.type = LightType.Directional; moon.lightUnit = LightUnit.Lux; moon.intensity = 7f; moon.color = new Color(.56f, .58f, 1f);
            moon.shadows = LightShadows.Soft;
            var md = mgo.GetComponent<HDAdditionalLightData>(); md.volumetricDimmer = .6f; md.SetShadowResolution(2048);

            // the wet street mirror
            var pgo = new GameObject("StreetMirror"); pgo.transform.SetParent(transform);
            planar = pgo.AddComponent<PlanarReflectionProbe>();
            planar.mode = ProbeSettings.Mode.Realtime;
            planar.realtimeMode = ProbeSettings.RealtimeMode.EveryFrame;
            planar.influenceVolume.shape = InfluenceShape.Box;
            planar.influenceVolume.boxSize = new Vector3(400, 1.0f, 400);   // street surfaces only, not walls or shop glass
            planar.influenceVolume.boxBlendDistancePositive = new Vector3(30, .3f, 30);
            planar.influenceVolume.boxBlendDistanceNegative = new Vector3(30, 0, 30);
            pgo.transform.rotation = Quaternion.identity;
            SetQuality(quality);
        }

        public void SetQuality(int q)
        {
            quality = q;
            planar.gameObject.SetActive(q >= 1);
            fog.enableVolumetricFog.Override(true);
            fog.quality.Override(q >= 2 ? (int)ScalableSettingLevelParameter.Level.High : (int)ScalableSettingLevelParameter.Level.Medium);
            ssr.quality.Override(q >= 1 ? (int)ScalableSettingLevelParameter.Level.High : (int)ScalableSettingLevelParameter.Level.Low);
            motion.intensity.Override(q >= 1 ? .35f : 0);
        }

        public void SetExposure(float ev) { exposure.fixedExposure.Override(ev); }

        void LateUpdate()
        {
            if (cam == null || planar == null) return;
            // keep the mirror plane on the street under the camera (planar probes reflect about their own transform)
            var p = cam.transform.position; p.y = 0.02f;
            planar.transform.position = new Vector3(Mathf.Round(p.x / 4) * 4, 0.02f, Mathf.Round(p.z / 4) * 4);
            // flying high: the street mirror is pointless, save the cost
            planar.enabled = cam.transform.position.y < 80;
        }
    }
}
