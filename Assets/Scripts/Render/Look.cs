using System.Collections.Generic;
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
        public Fog fog; public Exposure exposure; public Bloom bloom; public ColorAdjustments color; public MotionBlur motion; public DepthOfField dof; public ScreenSpaceLensFlare lensFlare; public VolumetricClouds clouds;
        public ScreenSpaceReflection ssr; public GlobalIllumination gi; public ScreenSpaceAmbientOcclusion ao; public bool rayTraced; public ChromaticAberration ca; public Vignette vignette; public FilmGrain grain; public LensDistortion lens;
        public GradientSky sky; public VisualEnvironment env; public ShadowsMidtonesHighlights smh; public SplitToning split; public WhiteBalance wb;
        PlanarReflectionProbe planar; Light moon;
        public int quality = 2;          // 0 low, 1 high, 2 ultra
        public float baseEV = 3.13f;      // night exposure

        public static Look Create()
        {
            var go = new GameObject("Look"); DontDestroyOnLoad(go); I = go.AddComponent<Look>(); I.Build(); return I;
        }

        static T Add<T>(VolumeProfile p) where T : VolumeComponent { var c = p.Add<T>(true); c.active = true; return c; }

        void Build()
        {
            // camera
            var cgo = new GameObject("MainCamera"); cgo.tag = "MainCamera"; DontDestroyOnLoad(cgo);
            cam = cgo.AddComponent<Camera>(); cam.nearClipPlane = .3f; cam.farClipPlane = 2500; cam.fieldOfView = 62; cam.allowHDR = true;
            hdCam = cgo.AddComponent<HDAdditionalCameraData>();
            hdCam.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            hdCam.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            hdCam.taaSharpenStrength = .035f;
            // anti-flicker: lean on history for thin neon, window grids and rain-wet speculars; reject it where things move
            hdCam.taaAntiFlicker = 1f; hdCam.taaBaseBlendFactor = .92f; hdCam.taaHistorySharpening = .2f;
            hdCam.taaAntiHistoryRinging = true; hdCam.taaMotionVectorRejection = .15f;
            // screen-space GI: neon, shop windows and lit flats bounce colour onto the walls around them
            hdCam.customRenderingSettings = true;
            var fs = hdCam.renderingPathCustomFrameSettings; fs.SetEnabled(FrameSettingsField.SSGI, true); fs.SetEnabled(FrameSettingsField.RayTracing, true); hdCam.renderingPathCustomFrameSettings = fs;
            var fm = hdCam.renderingPathCustomFrameSettingsOverrideMask; fm.mask[(uint)FrameSettingsField.SSGI] = true; fm.mask[(uint)FrameSettingsField.RayTracing] = true; hdCam.renderingPathCustomFrameSettingsOverrideMask = fm;
            // Schedule independent light-list and fog work without changing scene content.
            foreach (var feature in new[]{FrameSettingsField.AsyncCompute, FrameSettingsField.LightListAsync,
                FrameSettingsField.SSRAsync, FrameSettingsField.SSAOAsync,
                FrameSettingsField.ContactShadowsAsync, FrameSettingsField.VolumeVoxelizationsAsync})
            {
                fs.SetEnabled(feature,true);
                fm.mask[(uint)feature]=true;
            }
            hdCam.renderingPathCustomFrameSettings=fs;
            hdCam.renderingPathCustomFrameSettingsOverrideMask=fm;
            // DLSS (RTX): render below native and reconstruct, which pays for the ray tracing
            cam.allowDynamicResolution = true; hdCam.allowDynamicResolution = true; hdCam.allowDeepLearningSuperSampling = true;
            hdCam.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
            hdCam.volumeLayerMask = ~0;
            GradeLab.Install(hdCam);
            cgo.AddComponent<AudioListener>();

            // volume
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var vgo = new GameObject("GlobalVolume"); vgo.transform.SetParent(transform);
            volume = vgo.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 10; volume.sharedProfile = profile;

            env = Add<VisualEnvironment>(profile);
            env.skyType.Override((int)SkyType.Gradient);
            env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            sky = Add<GradientSky>(profile);
            sky.top.Override(new Color(.03f, .022f, .07f)); sky.middle.Override(new Color(.22f, .09f, .16f)); sky.bottom.Override(new Color(.05f,.14f,.21f));
            sky.gradientDiffusion.Override(1.6f);
            sky.exposure.Override(3.35f);
            sky.updateMode.Override(EnvironmentUpdateMode.OnChanged);

            exposure = Add<Exposure>(profile);
            exposure.mode.Override(ExposureMode.Fixed); exposure.fixedExposure.Override(baseEV);

            fog = Add<Fog>(profile);
            fog.enabled.Override(true);
            fog.meanFreePath.Override(75f);
            fog.baseHeight.Override(12f); fog.maximumHeight.Override(320f);
            fog.maxFogDistance.Override(2000f);
            fog.colorMode.Override(FogColorMode.SkyColor);
            fog.mipFogMaxMip.Override(.6f);
            fog.enableVolumetricFog.Override(true);
            fog.albedo.Override(new Color(.85f, .74f, .72f));
            fog.anisotropy.Override(.54f);
            fog.globalLightProbeDimmer.Override(1.3f);
            fog.depthExtent.Override(180f); fog.sliceDistributionUniformity.Override(.6f);
            fog.denoisingMode.Override(FogDenoisingMode.Gaussian);

            bloom = Add<Bloom>(profile);
            bloom.intensity.Override(.235f); bloom.scatter.Override(.71f); bloom.threshold.Override(1.2f);
            bloom.anamorphic.Override(false);
            // a lens that has been out in the rain: faint smudges and dried droplets that only show where a bright light
            // blooms across them (Time Ghost's camera is a real, imperfect lens; ours is too)
            bloom.dirtTexture.Override(LensDirt()); bloom.dirtIntensity.Override(1.6f);

            var tone = Add<Tonemapping>(profile); tone.mode.Override(TonemappingMode.ACES);

            color = Add<ColorAdjustments>(profile);
            color.contrast.Override(5f); color.saturation.Override(-4f); color.postExposure.Override(0f);
            wb = Add<WhiteBalance>(profile); wb.temperature.Override(9f); wb.tint.Override(2f);
            split = Add<SplitToning>(profile);
            split.shadows.Override(new Color(.36f, .26f, .62f)); split.highlights.Override(new Color(1f, .64f, .36f)); split.balance.Override(18f); split.active = false;
            smh = Add<ShadowsMidtonesHighlights>(profile);
            smh.shadows.Override(new Vector4(.91f, 1.012f, 1.08f, .004f));
            smh.highlights.Override(new Vector4(1.06f, 1f, .9f, 0f));

            grain = Add<FilmGrain>(profile); grain.type.Override(FilmGrainLookup.Thin2); grain.intensity.Override(.105f); grain.active = true; grain.response.Override(.8f);
            vignette = Add<Vignette>(profile); vignette.intensity.Override(.19f); vignette.smoothness.Override(.5f);
            ca = Add<ChromaticAberration>(profile); ca.intensity.Override(.06f); ca.active = true;   // a whisper of fringing at the frame edges, like real glass
            lens = Add<LensDistortion>(profile); lens.intensity.Override(0f);
            motion = Add<MotionBlur>(profile); motion.intensity.Override(.35f);
            dof = Add<DepthOfField>(profile); dof.focusMode.Override(DepthOfFieldMode.Off);
            dof.quality.Override((int)ScalableSettingLevelParameter.Level.High); dof.highQualityFiltering = true; dof.physicallyBased = true;
            dof.nearFocusStart.Override(0); dof.nearFocusEnd.Override(.01f);

            // ---- the Time Ghost layer (v8): what makes Unity's own cinematic read as photographed, applied to a wet city
            //  · screen-space lens flare: soft ghosts and long horizontal streaks off neon, headlights and the moon, the
            //    way an anamorphic lens catches a sign at night; kept low so it is felt more than seen
            //  · volumetric clouds over the city, lit from underneath by the haze colour, so the skyline has a ceiling
            //  · a physically based depth of field that pulls focus onto whoever is talking
            lensFlare = Add<ScreenSpaceLensFlare>(profile);
            lensFlare.intensity.Override(.55f); lensFlare.tintColor.Override(new Color(1f, .93f, .96f));
            lensFlare.firstFlareIntensity.Override(.12f); lensFlare.secondaryFlareIntensity.Override(.08f); lensFlare.warpedFlareIntensity.Override(.05f);
            lensFlare.streaksIntensity.Override(.55f); lensFlare.streaksLength.Override(.62f); lensFlare.streaksThreshold.Override(.42f);
            lensFlare.chromaticAbberationIntensity.Override(.35f); lensFlare.bloomMip.Override(2);
            clouds = Add<VolumetricClouds>(profile);
            // a night deck: broken cloud high above the towers (over the moon disc), barely touched by moonlight and
            // tinted from below by the city's sodium and neon, so the sky stays dark and the skyline reads against it
            clouds.enable.Override(true); clouds.cloudPreset = VolumetricClouds.CloudPresets.Sparse;
            clouds.bottomAltitude.Override(1900f); clouds.altitudeRange.Override(1100f);
            clouds.sunLightDimmer.Override(.18f); clouds.ambientLightProbeDimmer.Override(.22f);
            clouds.scatteringTint.Override(new Color(.32f, .22f, .3f));

            ssr = Add<ScreenSpaceReflection>(profile);
            ssr.enabled.Override(true);
            ssr.quality.Override((int)ScalableSettingLevelParameter.Level.High);
            ssr.reflectSky.Override(true);
            // steady reflections: only on genuinely glossy surfaces, soft edges where the screen runs out, and a clamp
            // on hot pixels (neon) that otherwise sparkle
            // v7: PBR accumulation. Reflections are gathered over several frames and rejected where things move, which
            // is what stops distant wet asphalt and glass from crawling and sparkling as the camera moves.
            // v9: note the Reclaim atmosphere volume (priority 100) outranks this profile in the city; its SSR block is the
            // one that renders the street (see Reclaim/Atmos.cs). Keep the two in step.
            ssr.usedAlgorithm.Override(ScreenSpaceReflectionAlgorithm.PBRAccumulation);
            ssr.accumulationFactor.Override(.92f); ssr.biasFactor.Override(.85f);
            ssr.speedRejectionParam.Override(.6f); ssr.speedRejectionScalerFactor.Override(.2f); ssr.enableWorldSpeedRejection.Override(true);
            ssr.minSmoothness = .55f; ssr.smoothnessFadeStart = .7f; ssr.screenFadeDistance.Override(.14f);
            // v9: far down a wet street the reflection rays meet the city at a grazing angle; with a paper-thin depth test a
            // ray hits a lit window one frame and misses it the next (the camera's sub-pixel jitter is enough), so the
            // distant road blinked. A thicker depth test makes a hit stay a hit.
            ssr.depthBufferThickness.Override(.25f);
            ssr.clampValue = .9f;   // neon in a puddle 300 m away is one hot pixel: clamp it before it sparkles

            ao = Add<ScreenSpaceAmbientOcclusion>(profile);
            ao.intensity.Override(.8f); ao.radius.Override(1.2f); ao.quality.Override((int)ScalableSettingLevelParameter.Level.High);
            var cs = Add<ContactShadows>(profile); cs.enable.Override(true); cs.length.Override(.25f);
            var sh = Add<HDShadowSettings>(profile); sh.maxShadowDistance.Override(160f);
            gi = Add<GlobalIllumination>(profile); gi.enable.Override(true); gi.fullResolutionSS.Override(false); gi.depthBufferThickness.Override(.25f);
            gi.denoiseSS = true; gi.secondDenoiserPassSS = true; gi.halfResolutionDenoiserSS = false; gi.denoiserRadiusSS = .9f;
            gi.rayMiss.Override(RayMarchingFallbackHierarchy.ReflectionProbesAndSky);
            var il = Add<IndirectLightingController>(profile); il.indirectDiffuseLightingMultiplier.Override(5f); il.reflectionLightingMultiplier.Override(1f);

            // faint violet moon: the city is lit by its own sodium lamps and shopfronts (the v2.1 palette)
            var mgo = new GameObject("Moon"); mgo.transform.SetParent(transform); mgo.transform.rotation = Quaternion.Euler(38, -35, 0);
            moon = mgo.AddComponent<Light>(); mgo.AddHDLight(LightType.Directional);
            moon.type = LightType.Directional; moon.lightUnit = LightUnit.Lux; moon.intensity = 1.4f; moon.color = new Color(.6f, .52f, .85f);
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
            q = Mathf.Clamp(q, 0, 2);   // the ray-traced tier is off: switching RT on at runtime took the player down
            quality = q;
            planar.gameObject.SetActive(false);   // SSR handles the wet street; the planar probe re-rendered the whole city every frame
            fog.enableVolumetricFog.Override(true);
            fog.quality.Override(q >= 2 ? (int)ScalableSettingLevelParameter.Level.High : (int)ScalableSettingLevelParameter.Level.Medium);
            ssr.quality.Override(q >= 1 ? (int)ScalableSettingLevelParameter.Level.High : (int)ScalableSettingLevelParameter.Level.Low);
            motion.intensity.Override(q >= 1 ? .13f : 0);
            lensFlare.active = q >= 1; clouds.active = q >= 2;
            if (gi != null) { gi.enable.Override(q >= 1); gi.quality.Override(q >= 2 ? (int)ScalableSettingLevelParameter.Level.High : (int)ScalableSettingLevelParameter.Level.Medium); }
            // "Ray traced" on a DXR GPU: ray-traced reflections and AO; GI stays screen-space (RTGI cost ~3x for a darker result)
            rayTraced = q >= 3 && SystemInfo.supportsRayTracing;   // opt-in: "Ray traced" in Settings
            var mode = rayTraced ? RayCastingMode.RayTracing : RayCastingMode.RayMarching;
            ssr.tracing.Override(mode); if (ao != null) ao.rayTracing.Override(rayTraced);
            // v8: DLAA on NVIDIA cards (DLSS at 100% resolution). It is the strongest anti-aliaser HDRP has for exactly
            // what kept flickering: sub-pixel wires, cables, railings, window mullions and distant specular glints.
            // Other cards keep TAA with anti-flicker.
            // no ray tracing in any tier: switch it off in the camera's frame settings so HDRP never builds an
            // acceleration structure (with the kit city it ran the GPU out of memory in the player)
            hdCam.customRenderingSettings = true;
            var fs = hdCam.renderingPathCustomFrameSettings; fs.SetEnabled(FrameSettingsField.RayTracing, rayTraced); hdCam.renderingPathCustomFrameSettings = fs;
            var fm = hdCam.renderingPathCustomFrameSettingsOverrideMask; fm.mask[(uint)FrameSettingsField.RayTracing] = true; hdCam.renderingPathCustomFrameSettingsOverrideMask = fm;
            bool dlaa = q >= 1 && HDDynamicResolutionPlatformCapabilities.DLSSDetected;
            hdCam.allowDynamicResolution = dlaa; hdCam.allowDeepLearningSuperSampling = dlaa;
            hdCam.deepLearningSuperSamplingUseCustomQualitySettings = true;
            hdCam.deepLearningSuperSamplingQuality = (uint)UnityEngine.NVIDIA.DLSSQuality.DLAA;
            hdCam.deepLearningSuperSamplingUseOptimalSettings = false;
            DynamicResolutionHandler.SetDynamicResScaler(() => 100f, DynamicResScalePolicyType.ReturnsPercentage);
            Debug.Log($"[NightShift] quality {q}, ray tracing {(rayTraced ? "on" : "off")} (supported {SystemInfo.supportsRayTracing})");
        }

        public void SetExposure(float ev) { exposure.fixedExposure.Override(ev); }

        float nightK, dawnK, startLux, visibility; Color horizon, zenith, haze, keyLight;
        /// <summary>The night wears on: a touch cooler and darker toward the small hours.</summary>
        public void Night(float k)
        {
            if (dawnK>0 || Mathf.Abs(k-nightK)<.025f) return;
            nightK=k;
            float deep=Mathf.Sin(k*Mathf.PI*.85f);
            sky.middle.Override(Color.Lerp(horizon,new Color(.03f,.09f,.158f),deep*.55f));
            sky.top.Override(Color.Lerp(zenith,new Color(.006f,.009f,.032f),deep*.75f));
            fog.albedo.Override(Color.Lerp(haze,new Color(.53f,.67f,.92f),deep*.3f));
            fog.meanFreePath.Override(visibility*(1-.14f*deep));
            moon.intensity=startLux*(1-.23f*deep);
            moon.color=Color.Lerp(keyLight,new Color(.42f,.65f,1),deep*.42f);
        }
        /// <summary>The finale's climb into the sunrise (0..1).</summary>
        public void Dawn(float k)
        {
            if (Mathf.Abs(k - dawnK) < .02f) return; dawnK = k;
            sky.middle.Override(Color.Lerp(horizon, new Color(.95f, .45f, .4f), k)); sky.top.Override(Color.Lerp(zenith, new Color(.15f, .14f, .32f), k));
            exposure.fixedExposure.Override(Mathf.Lerp(baseEV, baseEV + 2.2f, k)); moon.intensity = Mathf.Lerp(startLux, 40, k); moon.color = Color.Lerp(keyLight, new Color(1, .64f, .5f), k);
            fog.albedo.Override(Color.Lerp(haze, new Color(1, .82f, .78f), k));
        }
        /// <summary>Per-district mood on top of the base night: a little warmer, pinker or more sodium; and dawn.</summary>
        public void Mood(string key)
        {
            float temp = -5, tint = -3, sat = -8, ev = baseEV, moonLux = 9f;
            Color mid=new(.044f,.138f,.178f),top=new(.01f,.025f,.062f),fogA=new(.46f,.71f,.87f),moonC=new(.38f,.65f,.94f);
            switch (key)
            {
                case "stacks": tint = 7; sat = 0; mid = new Color(.26f, .08f, .2f); break;
                case "orchard": temp = 12; sat = 1; fogA = new Color(.85f, .78f, .68f); break;
                case "drowned": temp = 16; sat = 2; mid = new Color(.24f, .12f, .08f); fogA = new Color(.9f, .75f, .6f); break;
                case "spire": temp = 4; tint = 3; mid = new Color(.18f, .08f, .22f); break;
                case "dawn": temp = 6; tint = 6; sat = 2; ev = baseEV - 1.6f; moonLux = 30; moonC = new Color(1f, .62f, .55f); top = new Color(.12f, .1f, .25f); mid = new Color(.9f, .42f, .38f); fogA = new Color(1f, .8f, .78f); break;
            }
            sky.exposure.Override(key=="lantern"?4.15f:3.35f);
            // v7: you must be able to read the road three blocks ahead; the haze lives in the distance and above the streets
            visibility = key switch {
                "drowned"=>300, "orchard"=>360, "stacks"=>380, "spire"=>440, _=>420 };
            if(key=="drowned") { temp=-5; mid=new Color(.034f,.155f,.21f); fogA=new Color(.52f,.8f,.89f); moonC=new Color(.38f,.78f,1); }
            if(key=="orchard") { mid=new Color(.12f,.19f,.155f); fogA=new Color(.71f,.86f,.65f); moonC=new Color(.72f,.88f,.62f); }
            if(key=="stacks") { mid=new Color(.29f,.046f,.082f); fogA=new Color(.9f,.56f,.61f); }
            if(key=="spire") { mid=new Color(.14f,.15f,.34f); moonC=new Color(.68f,.78f,1); }
            if(key=="lantern"){
                mid=new Color(.24f,.335f,.37f); top=new Color(.14f,.19f,.23f);
                fogA=new Color(.71f,.81f,.83f); moonC=new Color(.79f,.84f,1);
                moonLux=6.1f; temp=1; sat=-16; ev+=.67f; visibility=480;
            }
            nightK=dawnK=0; horizon=mid; zenith=top; haze=fogA; startLux=moonLux; keyLight=moonC;
            fog.meanFreePath.Override(visibility);
            bloom.scatter.Override(.73f);
            bloom.intensity.Override(.16f);
            var road=Mats.City("Asphalt");
            // a calm wet road: the fine normal detail is what turned every lamp's highlight into sparkling noise
            road.SetFloat("_NormalScale",.18f);
            road.SetFloat("_DetailNormalScale",0f);
            road.SetFloat("_SmoothnessRemapMin",.45f);
            road.SetFloat("_SmoothnessRemapMax",.82f);   // reflections sample a blurrier level: streaks of light, not single pixels that pop   // a mirror finish sparkles at distance; wet, not chrome
            wb.temperature.Override(temp); wb.tint.Override(tint); color.saturation.Override(sat); exposure.fixedExposure.Override(ev);
            sky.middle.Override(mid); sky.top.Override(top); fog.albedo.Override(fogA); moon.intensity = moonLux; moon.color = moonC;
        }

        static Texture2D LensDirt()
        {
            const int W = 1024, H = 576; var px = new Color32[W * H]; var acc = new float[W * H]; var r = new System.Random(5150);
            float R() => (float)r.NextDouble();
            void Blob(float cx, float cy, float rad, float a)
            {
                int x0 = Mathf.Max(0, (int)(cx - rad)), x1 = Mathf.Min(W - 1, (int)(cx + rad)), y0 = Mathf.Max(0, (int)(cy - rad)), y1 = Mathf.Min(H - 1, (int)(cy + rad));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float d = ((x - cx) * (x - cx) + (y - cy) * (y - cy)) / (rad * rad); if (d < 1) acc[y * W + x] += a * (1 - d) * (1 - d); }
            }
            for (int i = 0; i < 26; i++) Blob(R() * W, R() * H, 40 + R() * 160, .05f + R() * .1f);     // smudges
            for (int i = 0; i < 420; i++) { float rad = 2 + R() * 9; Blob(R() * W, R() * H, rad, .25f + R() * .5f); Blob(R() * W, R() * H, rad * .45f, -.2f); }   // dried drops with clear centres
            for (int i = 0; i < W * H; i++) { byte v = (byte)(Mathf.Clamp01(acc[i]) * 255); px[i] = new Color32(v, v, v, 255); }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Lens dirt" }; t.SetPixels32(px); t.Apply(true, true); return t;
        }

        Transform moonDisc;
        /// <summary>How far out the moon disc rides (the Wilds push it beyond their mountains).</summary>
        public float moonDistance = 1400, moonScale = 34;
        /// <summary>Pull focus onto a speaker (null lets it go). The background softens over half a second, like a focus puller's hand.</summary>
        public void FocusOn(Transform t) { focusTarget = t; }
        Transform focusTarget; float focusK;
        void Cinematic()
        {
            if (dof == null || cam == null) return;
            // only a face-to-face conversation pulls focus; someone across the room (or a radio voice) doesn't
            bool near = focusTarget && Vector3.Distance(cam.transform.position, focusTarget.position) < 6f;
            focusK = Mathf.MoveTowards(focusK, near ? 1 : 0, Time.unscaledDeltaTime * 2f);
            if (focusK <= 0) { if (dof.focusMode.value != DepthOfFieldMode.Off) dof.focusMode.Override(DepthOfFieldMode.Off); return; }
            float d = near ? Vector3.Distance(cam.transform.position, focusTarget.position) : 3;
            dof.focusMode.Override(DepthOfFieldMode.Manual);
            dof.farFocusStart.Override(d + Mathf.Lerp(40, 1.2f, focusK)); dof.farFocusEnd.Override(d + Mathf.Lerp(80, 9f, focusK));
            dof.farMaxBlur = Mathf.Lerp(0, 3.6f, focusK);
        }

        // ---- v9 flicker fix: every punctual light gets a physical size. HDRP lights default to a zero-size point, so on a
        // wet, near-mirror street a light's highlight is smaller than a pixel; as TAA/DLAA jitters the view by a sub-pixel
        // each frame that highlight lands on a pixel or misses it, and the distant road blinks frame to frame even with
        // the game paused. A 20-30 cm emitter (the real size of a lamp head) spreads the highlight over several pixels.
        float shapeClock;
        readonly HashSet<HDAdditionalLightData> shaped = new();
        void ShapeLights()
        {
            shapeClock -= Time.unscaledDeltaTime; if (shapeClock > 0) return; shapeClock = 1.5f;
            foreach (var hd in Object.FindObjectsByType<HDAdditionalLightData>(FindObjectsInactive.Include))
            {
                if (!hd || shaped.Contains(hd)) continue;
                var l = hd.GetComponent<Light>(); if (!l || l.type == LightType.Directional) { shaped.Add(hd); continue; }
                if (l.type == LightType.Point || l.type == LightType.Spot) l.shapeRadius = Mathf.Max(l.shapeRadius, l.type == LightType.Spot ? .22f : .3f);
                shaped.Add(hd);
            }
        }

        void LateUpdate()
        {
            ShapeLights();
            Cinematic();
            // the moon: a disc far out along the moonlight's direction, always facing the camera, riding with it like the sky
            if (moonDisc == null && cam != null && moon != null)
            {
                var mb = new MeshBuilder(); mb.Quad(Mats.City("Moon"), new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                mb.Quad(Mats.City("Moon"), new Vector3(1, -1, 0), new Vector3(-1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0), Vector2.right, Vector2.zero, Vector2.up, Vector2.one);
                moonDisc = mb.Bake("Moon", transform, false).transform;
            }
            // the moon sits above the cloud deck on Ultra; the disc would only show as a dark blot through the clouds
            if (moonDisc != null) moonDisc.gameObject.SetActive(clouds == null || !clouds.active);
            if (moonDisc != null && cam != null)
            {
                var dir = -moon.transform.forward; dir.y = Mathf.Max(dir.y, .32f); dir.Normalize();
                moonDisc.position = cam.transform.position + dir * moonDistance; moonDisc.rotation = Quaternion.LookRotation(-dir, Vector3.up) * Quaternion.Euler(0, 180, 0); moonDisc.localScale = Vector3.one * moonScale;
            }
            if (cam == null || planar == null) return;
            // keep the mirror plane on the street under the camera (planar probes reflect about their own transform)
            var p = cam.transform.position; p.y = 0.02f;
            planar.transform.position = new Vector3(Mathf.Round(p.x / 4) * 4, 0.02f, Mathf.Round(p.z / 4) * 4);
            // flying high: the street mirror is pointless, save the cost
            planar.enabled = cam.transform.position.y < 80;
        }
    }
}
