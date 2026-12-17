using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;
using NightShift;

namespace Reclaim
{
    /// <summary>
    /// The picture: blue hour over a drowned megacity. A higher-priority global volume lays over the game's own look:
    /// pale teal-grey haze that swallows the megastructures in layers, a low cold key light that cuts volumetric shafts,
    /// sodium-orange street lamps, a teal-shadow / amber-highlight grade, heavier bloom and grain. A noise-masked
    /// local fog volume keeps mist and steam pooled at street level. A 2.39:1 letterbox frames it (F9), F8 compares.
    /// </summary>
    public static class Atmos
    {
        static Volume vol; static VolumeProfile prof; static Light key; static GameObject bars; static bool graded = true;
        public static City city; public static Fog fog; public static GradientSky sky; public static Exposure exposure;
        public static float Bar => (1f - (16f / 9f) / 2.39f) * .5f;

        static T Add<T>(VolumeProfile p) where T : VolumeComponent { var c = p.Add<T>(true); c.active = true; return c; }

        public static void Create()
        {
            var go = new GameObject("ReclaimVolume"); Object.DontDestroyOnLoad(go);
            vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 100; vol.weight = 1;
            prof = vol.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();

            sky = Add<GradientSky>(prof);
            sky.top.Override(new Color(.10f, .14f, .19f));
            sky.middle.Override(new Color(.33f, .41f, .45f));
            sky.bottom.Override(new Color(.20f, .25f, .28f));
            sky.gradientDiffusion.Override(1.25f);
            sky.exposure.Override(4.6f);
            sky.updateMode.Override(EnvironmentUpdateMode.OnChanged);

            exposure = Add<Exposure>(prof);
            exposure.mode.Override(ExposureMode.Fixed); exposure.fixedExposure.Override(3.45f);

            fog = Add<Fog>(prof);
            fog.enabled.Override(true);
            fog.meanFreePath.Override(330f);
            fog.baseHeight.Override(6f); fog.maximumHeight.Override(420f);
            fog.maxFogDistance.Override(5000f);
            fog.colorMode.Override(FogColorMode.SkyColor);
            fog.mipFogMaxMip.Override(.75f); fog.mipFogNear.Override(0); fog.mipFogFar.Override(900);
            fog.enableVolumetricFog.Override(true);
            fog.albedo.Override(new Color(.66f, .76f, .80f));
            fog.anisotropy.Override(.62f);
            fog.globalLightProbeDimmer.Override(1f);
            fog.depthExtent.Override(260f);
            fog.sliceDistributionUniformity.Override(.55f);

            var bloom = Add<Bloom>(prof);
            bloom.intensity.Override(.32f); bloom.scatter.Override(.78f); bloom.threshold.Override(.9f);

            var ca = Add<ColorAdjustments>(prof);
            ca.contrast.Override(14f); ca.saturation.Override(-6f); ca.postExposure.Override(0f);
            var wb = Add<WhiteBalance>(prof); wb.temperature.Override(-6f); wb.tint.Override(-2f);
            var split = Add<SplitToning>(prof);
            split.shadows.Override(new Color(.32f, .52f, .56f)); split.highlights.Override(new Color(1f, .72f, .48f)); split.balance.Override(-15f);
            var smh = Add<ShadowsMidtonesHighlights>(prof);
            smh.shadows.Override(new Vector4(.90f, 1.0f, 1.04f, -.01f));
            smh.midtones.Override(new Vector4(.98f, 1.0f, 1.01f, 0f));
            smh.highlights.Override(new Vector4(1.05f, 1.0f, .94f, 0f));
            var vig = Add<Vignette>(prof); vig.intensity.Override(.3f); vig.smoothness.Override(.45f);
            var grain = Add<FilmGrain>(prof); grain.type.Override(FilmGrainLookup.Thin2); grain.intensity.Override(.094f); grain.response.Override(.82f);
            var ab = Add<ChromaticAberration>(prof); ab.intensity.Override(.012f);
            var il = Add<IndirectLightingController>(prof); il.indirectDiffuseLightingMultiplier.Override(2.2f);
            var ao = Add<ScreenSpaceAmbientOcclusion>(prof); ao.intensity.Override(1.3f); ao.radius.Override(1.8f);
            // rain-soaked streets: screen-space reflections of every lamp, sign and window in the wet asphalt
            var ssr = Add<ScreenSpaceReflection>(prof);
            ssr.enabled.Override(true); ssr.quality.Override((int)ScalableSettingLevelParameter.Level.High);
            // v9 FLICKER FIX. This volume outranks the game's own look (priority 100), so these are the SSR settings that
            // actually render the street. They were per-frame "approximation" rays with a 6 cm depth thickness: each
            // frame's sub-pixel camera jitter made a ray hit or miss a distant lamp, sign or window, so its reflection
            // in the wet road blinked on and off. Proven in the Flicker lab: SSR off in all volumes = a dead-still frame.
            // Now: PBR accumulation (rays averaged over frames and denoised), a thicker depth test so thin geometry is
            // not missed, a brightness clamp so one hot pixel cannot spike, and no reflections on near-matte surfaces.
            ssr.usedAlgorithm.Override(ScreenSpaceReflectionAlgorithm.PBRAccumulation);
            ssr.accumulationFactor.Override(.92f); ssr.biasFactor.Override(.85f);   // bias toward the mirror direction: far less sparkle noise
            ssr.speedRejectionParam.Override(.5f); ssr.speedRejectionScalerFactor.Override(.2f); ssr.enableWorldSpeedRejection.Override(true);
            ssr.minSmoothness = .5f; ssr.smoothnessFadeStart = .62f; ssr.reflectSky.Override(true);
            ssr.screenFadeDistance.Override(.12f); ssr.depthBufferThickness.Override(.3f);
            ssr.clampValue = 1.2f;
            var cs = Add<ContactShadows>(prof); cs.enable.Override(true); cs.length.Override(.35f); cs.opacity.Override(.9f);
            var sh = Add<HDShadowSettings>(prof); sh.maxShadowDistance.Override(210f);

            Letterbox(Entry.Arg("-letterbox") && !Entry.Arg("-noletterbox"));
        }

        /// <summary>Per district: re-key the light and the lamps (the game builds lamps per city).</summary>
        static void Wet(string name, float smooth)
        {
            var m = K.M(name); if (m == null) return;
            if (m.HasProperty("_Smoothness") && m.GetFloat("_Smoothness") < smooth) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_SmoothnessRemapMax") && m.GetFloat("_SmoothnessRemapMax") < smooth) { m.SetFloat("_SmoothnessRemapMax", smooth); m.SetFloat("_SmoothnessRemapMin", Mathf.Min(m.GetFloat("_SmoothnessRemapMin"), smooth * .5f) + smooth * .3f); }
        }
        public static void Dress(City c, Transform root)
        {
            city = c;
            var moon = Look.I ? Look.I.transform.Find("Moon") : null;
            key = moon ? moon.GetComponent<Light>() : null;
            // wet surfaces
            Wet("Asphalt", .66f); Wet("Paving", .5f); Wet("Kerb", .45f); Wet("Gutter", .85f); Wet("PaintWhite", .55f); Wet("PaintYellow", .55f);
            // sodium city: three in four lamps burn orange
            int k = 0;
            foreach (var l in c.lamps)
            {
                if (!l) continue;
                bool cool = (k++ % 4) == 3;
                l.color = cool ? new Color(.59f, .77f, 1f) : new Color(1f, .61f, .32f);
                l.intensity = cool ? 5300 : 7400;
                if (l.TryGetComponent<HDAdditionalLightData>(out var hd)) hd.volumetricDimmer = .75f;
            }
            var lm = Mats.City("Lamp"); var e = lm.GetColor("_EmissiveColor"); lm.SetColor("_EmissiveColor", new Color(1f, .5f, .18f) * Mathf.Max(e.r, Mathf.Max(e.g, e.b)));
            GroundMist(c, root);
        }

        /// <summary>Street-level mist: one big noise-masked local fog slab over the whole district, drifting.</summary>
        static Texture3D noise;
        static void GroundMist(City c, Transform root)
        {
            if (noise == null)
            {
                const int N = 32; noise = new Texture3D(N, N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                var px = new Color32[N * N * N]; var rnd = new System.Random(5);
                var g = new float[8, 8, 8]; for (int a = 0; a < 8; a++) for (int b = 0; b < 8; b++) for (int d = 0; d < 8; d++) g[a, b, d] = (float)rnd.NextDouble();
                for (int z = 0; z < N; z++) for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float fx = x / 4f, fy = y / 4f, fz = z / 4f; int x0 = (int)fx, y0 = (int)fy, z0 = (int)fz; float tx = fx - x0, ty = fy - y0, tz = fz - z0;
                    tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty); tz = tz * tz * (3 - 2 * tz);
                    float V(int i, int j, int l) => g[(x0 + i) & 7, (y0 + j) & 7, (z0 + l) & 7];
                    float v = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(V(0, 0, 0), V(1, 0, 0), tx), Mathf.Lerp(V(0, 1, 0), V(1, 1, 0), tx), ty), Mathf.Lerp(Mathf.Lerp(V(0, 0, 1), V(1, 0, 1), tx), Mathf.Lerp(V(0, 1, 1), V(1, 1, 1), tx), ty), tz);
                    v = Mathf.Clamp01((v - .25f) * 1.6f);
                    px[x + y * N + z * N * N] = new Color32(255, 255, 255, (byte)(v * 255));
                }
                noise.SetPixels32(px); noise.Apply();
            }
            var go = new GameObject("StreetMist"); go.transform.SetParent(root, false);
            go.transform.position = new Vector3(c.SizeX / 2, 3.6f, c.SizeZ / 2);
            var f = go.AddComponent<LocalVolumetricFog>();
            var p = f.parameters;
            p.albedo = new Color(.78f, .84f, .86f);
            p.meanFreePath = 260f;   // a breath of ground mist, never a wall: the street ahead must stay readable
            p.size = new Vector3(c.SizeX + 700, 4f, c.SizeZ + 700);
            p.positiveFade = new Vector3(0, .9f, 0); p.negativeFade = new Vector3(0, .05f, 0);
            p.distanceFadeStart = 160; p.distanceFadeEnd = 240;
            p.volumeMask = noise; p.textureTiling = new Vector3(14, 1, 14); p.textureScrollingSpeed = new Vector3(.004f, 0, .002f);
            f.parameters = p;
        }

        public static void Tick()
        {
            if (!graded || key == null || Tune.Get("sun.elev") != null || NightShift.Wilds.World.Active) return;
            // low cold key from behind the towers: long shafts through the haze
            key.transform.rotation = Quaternion.Euler(17f, -24f, 0);
            if (Mathf.Abs(key.intensity - 9f) > .01f) key.intensity = 9f;
            key.color = new Color(.78f, .86f, 1f);
            var hd = key.GetComponent<HDAdditionalLightData>(); if (hd && hd.volumetricDimmer != 2.2f) hd.volumetricDimmer = 2.2f;
        }

        public static void ToggleGrade() { graded = !graded; if (vol) vol.weight = graded ? 1 : 0; }
        public static void ToggleLetterbox() => Letterbox(bars == null || !bars.activeSelf);
        static void Letterbox(bool on)
        {
            if (bars == null)
            {
                bars = new GameObject("Letterbox"); Object.DontDestroyOnLoad(bars);
                var cv = bars.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = -500;
                for (int k = 0; k < 2; k++)
                {
                    var b = new GameObject(k == 0 ? "Top" : "Bottom"); b.transform.SetParent(bars.transform, false);
                    var img = b.AddComponent<Image>(); img.color = Color.black; img.raycastTarget = false;
                    var rt = img.rectTransform; rt.anchorMin = new Vector2(0, k == 0 ? 1 - Bar : 0); rt.anchorMax = new Vector2(1, k == 0 ? 1 : Bar); rt.offsetMin = rt.offsetMax = Vector2.zero;
                }
            }
            bars.SetActive(on);
        }
        public static bool LetterboxOn => bars != null && bars.activeSelf;
    }
}
