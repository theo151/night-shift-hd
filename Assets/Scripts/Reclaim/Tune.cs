using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using NightShift;

namespace Reclaim
{
    /// <summary>
    /// Live look-development: StreamingAssets/look.txt (key = value lines, # comments) is re-read whenever it changes and
    /// pushed into the top volume, the sun, the lamps and the mist, so the picture can be tuned in a running build.
    /// The shipped file holds the final values; every key is optional.
    /// </summary>
    public class Tune : MonoBehaviour
    {
        public static Tune I;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        string path; System.DateTime stamp; float next;
        readonly Dictionary<string, string> kv = new();
        VolumeProfile prof; Volume vol;
        VisualEnvironment env; PhysicallyBasedSky pb; VolumetricClouds clouds; GlobalIllumination gi; ScreenSpaceReflection ssr;
        ScreenSpaceAmbientOcclusion ao; ColorAdjustments ca; WhiteBalance wb; SplitToning split; Bloom bloom; IndirectLightingController il;
        Exposure exposure; ShadowsMidtonesHighlights smh; LiftGammaGain lgg; Tonemapping tone; RayTracingSettings rts;
        public static string Get(string k, string d = null) => I != null && I.kv.TryGetValue(k, out var v) ? v : d;

        public static void Install()
        {
            if (I != null) return;
            var go = new GameObject("ReclaimTune"); DontDestroyOnLoad(go); I = go.AddComponent<Tune>();
        }
        void Awake()
        {
            path = Path.Combine(Application.streamingAssetsPath, "look.txt");
            vol = new GameObject("ReclaimTuneVolume").AddComponent<Volume>(); DontDestroyOnLoad(vol.gameObject);
            vol.isGlobal = true; vol.priority = 200; vol.weight = 1;
            prof = vol.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            T Add<T>() where T : VolumeComponent { var c = prof.Add<T>(false); c.active = true; return c; }
            env = Add<VisualEnvironment>(); pb = Add<PhysicallyBasedSky>(); clouds = Add<VolumetricClouds>(); gi = Add<GlobalIllumination>();
            ssr = Add<ScreenSpaceReflection>(); ao = Add<ScreenSpaceAmbientOcclusion>(); ca = Add<ColorAdjustments>(); wb = Add<WhiteBalance>();
            split = Add<SplitToning>(); bloom = Add<Bloom>(); il = Add<IndirectLightingController>(); exposure = Add<Exposure>();
            smh = Add<ShadowsMidtonesHighlights>(); lgg = Add<LiftGammaGain>(); tone = Add<Tonemapping>(); rts = Add<RayTracingSettings>(); lc = Add<LightCluster>(); hdri = Add<HDRISky>();
        }
        void LateUpdate() { if (kv.Count > 0) Live(); }
        LightCluster lc; HDRISky hdri;
        float diagAt = -1;
        void Update()
        {
            if (diagAt > 0 && Time.unscaledTime > diagAt) { diagAt = Atmos.city != null ? -1 : Time.unscaledTime + 5; if (diagAt < 0) RtDiag(); }
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 1;
            if (!File.Exists(path)) return;
            var t = File.GetLastWriteTimeUtc(path); if (t == stamp) return; stamp = t;
            kv.Clear();
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw; int h = line.IndexOf('#'); if (h >= 0) line = line.Substring(0, h);
                int e = line.IndexOf('='); if (e < 0) continue;
                kv[line.Substring(0, e).Trim().ToLowerInvariant()] = line.Substring(e + 1).Trim();
            }
            Apply(); Debug.Log($"[Reclaim] look.txt applied ({kv.Count} keys)");
            // the vertex cap keeps huge merged meshes out of the ray-tracing scene; without it busy streets fall to single-digit fps
            if (Get("rt.diag") == "1" || Has("rt.maxverts")) diagAt = Time.unscaledTime + 3;
        }
        bool Has(string k) => kv.ContainsKey(k);
        // what is in the ray-tracing scene, and optional switches to take whole groups out of it
        void RtDiag()
        {
            var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            int stat = 0, dyn = 0, off = 0, skin = 0, part = 0, verts = 0, cut = 0;
            var byRoot = new Dictionary<string, int>();
            foreach (var r in rs)
            {
                var m = r.rayTracingMode;
                if (r is SkinnedMeshRenderer) skin++; if (r is ParticleSystemRenderer) part++;
                if (m == UnityEngine.Experimental.Rendering.RayTracingMode.Off) { off++; continue; }
                if (m == UnityEngine.Experimental.Rendering.RayTracingMode.Static) stat++; else dyn++;
                var root = r.transform.root.name; byRoot[root] = byRoot.TryGetValue(root, out var c) ? c + 1 : 1;
                if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null) verts += mf.sharedMesh.vertexCount;
                if (Get("rt.dynoff") == "1" && m != UnityEngine.Experimental.Rendering.RayTracingMode.Static) r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
                if (Has("rt.maxverts") && r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf2) && mf2.sharedMesh != null && mf2.sharedMesh.vertexCount > F("rt.maxverts", 1e9f)) { r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off; if (cut++ < 12) Debug.Log($"[Reclaim]   RT cut {r.name} ({mf2.sharedMesh.vertexCount / 1000}k verts)"); }
                if (Get("rt.skinoff") == "1" && (r is SkinnedMeshRenderer || r is ParticleSystemRenderer)) r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
            }
            var ls = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            int sh = 0, vol = 0; foreach (var l in ls) { if (l.shadows != LightShadows.None) sh++; if (l.TryGetComponent<HDAdditionalLightData>(out var hd) && hd.affectsVolumetric) vol++; }
            Debug.Log($"[Reclaim] lights: {ls.Length}, shadowed {sh}, volumetric {vol}");
            Debug.Log($"[Reclaim] RT scene: {rs.Length} renderers, static {stat}, dynamic {dyn}, off {off}, skinned {skin}, particles {part}, {verts / 1000}k verts, lights {ls.Length}, cut by vertex cap {cut}");
            foreach (var kvp in byRoot) if (kvp.Value > 50) Debug.Log($"[Reclaim]   RT root {kvp.Key}: {kvp.Value}");
        }
        float F(string k, float d) => kv.TryGetValue(k, out var v) && float.TryParse(v, NumberStyles.Float, Inv, out var f) ? f : d;
        bool B(string k, bool d) => kv.TryGetValue(k, out var v) ? v == "1" || v == "true" || v == "on" : d;
        Color Col(string k, Color d)
        {
            if (!kv.TryGetValue(k, out var v)) return d; var p = v.Split(',');
            if (p.Length < 3) return d;
            float c(int i) => float.Parse(p[i].Trim(), Inv);
            return new Color(c(0), c(1), c(2), p.Length > 3 ? c(3) : 1);
        }
        Vector4 V4(string k, Vector4 d) { var c = Col(k, new Color(d.x, d.y, d.z, d.w)); return Has(k) ? new Vector4(c.r, c.g, c.b, c.a) : d; }

        void Apply()
        {
            // ---- sky
            string sky = Get("sky", "gradient");
            if (sky == "pb")
            {
                env.skyType.Override((int)SkyType.PhysicallyBased);
                pb.exposure.Override(F("pb.exposure", 0)); pb.multiplier.Override(F("pb.multiplier", 1));
                pb.zenithTint.Override(Col("pb.zenith", Color.white)); pb.horizonTint.Override(Col("pb.horizon", Color.white));
                pb.groundTint.Override(Col("pb.ground", new Color(.12f, .13f, .14f)));
                pb.aerosolDensity.Override(F("pb.aerosol", .01192f)); pb.aerosolTint.Override(Col("pb.aerosoltint", new Color(.9f, .9f, .9f)));
                pb.airDensityR.Override(F("pb.airr", .04534f)); pb.airDensityG.Override(F("pb.airg", .10237f)); pb.airDensityB.Override(F("pb.airb", .23264f));
                pb.horizonZenithShift.Override(F("pb.shift", 0));
            }
            else if (sky == "hdri" && Resources.Load<Cubemap>("Sky/" + Get("hdri", "kloppenheim_07_puresky")) is Cubemap cm)
            {
                env.skyType.Override((int)SkyType.HDRI); hdri.hdriSky.Override(cm);
                hdri.rotation.Override(F("hdri.rot", 0)); hdri.exposure.Override(F("hdri.exposure", 0)); hdri.multiplier.Override(F("hdri.mult", 1));
            }
            else { env.skyType.Override((int)SkyType.Gradient); }
            env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            clouds.enable.Override(B("clouds", false));
            if (B("clouds", false))
            {
                clouds.cloudControl.Override(VolumetricClouds.CloudControl.Simple);
                var preset = Get("clouds.preset", "overcast");
                clouds.cloudPreset = (preset == "sparse" ? VolumetricClouds.CloudPresets.Sparse : preset == "cloudy" ? VolumetricClouds.CloudPresets.Cloudy : preset == "stormy" ? VolumetricClouds.CloudPresets.Stormy : VolumetricClouds.CloudPresets.Overcast);
                clouds.bottomAltitude.Override(F("clouds.bottom", 900)); clouds.altitudeRange.Override(F("clouds.range", 1600));
                clouds.densityMultiplier.Override(F("clouds.density", .45f)); clouds.shapeFactor.Override(F("clouds.shape", .85f));
                clouds.erosionFactor.Override(F("clouds.erosion", .8f)); clouds.ambientLightProbeDimmer.Override(F("clouds.ambient", 1));
                clouds.sunLightDimmer.Override(F("clouds.sun", 1)); clouds.scatteringTint.Override(Col("clouds.tint", new Color(0, 0, 0)));
                clouds.globalWindSpeed.Override(new WindParameter.WindParamaterValue { mode = WindParameter.WindOverrideMode.Custom, customValue = F("clouds.wind", 30) });
                clouds.shadows.Override(B("clouds.shadows", true));
            }
            // ---- fog (Atmos owns the component; drive it directly)
            var fog = Atmos.fog;
            if (fog != null)
            {
                fog.meanFreePath.Override(F("fog.mfp", fog.meanFreePath.value)); fog.baseHeight.Override(F("fog.base", fog.baseHeight.value));
                fog.maximumHeight.Override(F("fog.max", fog.maximumHeight.value)); fog.albedo.Override(Col("fog.albedo", fog.albedo.value));
                fog.anisotropy.Override(F("fog.aniso", fog.anisotropy.value)); fog.depthExtent.Override(F("fog.depth", fog.depthExtent.value));
                fog.globalLightProbeDimmer.Override(F("fog.ambient", fog.globalLightProbeDimmer.value));
                fog.mipFogFar.Override(F("fog.mipfar", fog.mipFogFar.value)); fog.mipFogMaxMip.Override(F("fog.mip", fog.mipFogMaxMip.value));
                if (Get("fog.color") == "const") { fog.colorMode.Override(FogColorMode.ConstantColor); fog.color.Override(Col("fog.tint", fog.color.value)); }
                else if (Has("fog.color")) { fog.colorMode.Override(FogColorMode.SkyColor); fog.tint.Override(Col("fog.tint", Color.white)); }
                fog.sliceDistributionUniformity.Override(F("fog.slices", fog.sliceDistributionUniformity.value));
            }
            if (Atmos.sky != null)
            {
                Atmos.sky.top.Override(Col("grad.top", Atmos.sky.top.value)); Atmos.sky.middle.Override(Col("grad.mid", Atmos.sky.middle.value));
                Atmos.sky.bottom.Override(Col("grad.bottom", Atmos.sky.bottom.value)); Atmos.sky.exposure.Override(F("grad.exposure", Atmos.sky.exposure.value));
                Atmos.sky.gradientDiffusion.Override(F("grad.diffusion", Atmos.sky.gradientDiffusion.value));
            }
            // ---- exposure / grade
            if (Has("ev")) { exposure.mode.Override(ExposureMode.Fixed); exposure.fixedExposure.Override(F("ev", 3.4f)); }
            if (Has("tonemap")) { var tm = Get("tonemap"); tone.mode.Override(tm == "neutral" ? TonemappingMode.Neutral : TonemappingMode.ACES); }
            ca.contrast.Override(F("grade.contrast", 14)); ca.saturation.Override(F("grade.sat", -6)); ca.postExposure.Override(F("grade.post", 0));
            ca.colorFilter.Override(Col("grade.filter", Color.white));
            wb.temperature.Override(F("grade.temp", -6)); wb.tint.Override(F("grade.tint", -2));
            split.shadows.Override(Col("split.shadows", new Color(.32f, .52f, .56f))); split.highlights.Override(Col("split.highlights", new Color(1f, .72f, .48f))); split.balance.Override(F("split.balance", -15));
            smh.shadows.Override(V4("smh.shadows", new Vector4(.9f, 1, 1.04f, -.01f))); smh.midtones.Override(V4("smh.mid", new Vector4(.98f, 1, 1.01f, 0))); smh.highlights.Override(V4("smh.high", new Vector4(1.05f, 1, .94f, 0)));
            lgg.lift.Override(V4("lgg.lift", new Vector4(1, 1, 1, 0))); lgg.gamma.Override(V4("lgg.gamma", new Vector4(1, 1, 1, 0))); lgg.gain.Override(V4("lgg.gain", new Vector4(1, 1, 1, 0)));
            bloom.intensity.Override(F("bloom.int", .32f)); bloom.scatter.Override(F("bloom.scatter", .78f)); bloom.threshold.Override(F("bloom.threshold", .9f));
            il.indirectDiffuseLightingMultiplier.Override(F("gi.mult", 2.2f)); il.reflectionLightingMultiplier.Override(F("refl.mult", 1));
            // ---- ray tracing (RTX): reflections, GI and AO traced against the real scene instead of the screen
            bool rt = B("rt", false) && SystemInfo.supportsRayTracing;
            var mode = rt ? RayCastingMode.RayTracing : RayCastingMode.RayMarching;
            if (Has("rt"))
            {
                ssr.tracing.Override(B("rt.refl", true) ? mode : RayCastingMode.RayMarching);
                gi.tracing.Override(B("rt.gi", false) ? mode : RayCastingMode.RayMarching);
                ao.rayTracing.Override(rt && B("rt.ao", true));
            }
            if (rt)
            {
                ssr.mode.Override(RayTracingMode.Performance); ssr.rayLength = F("rt.refl.len", 220); ssr.minSmoothness = F("rt.refl.min", .3f); ssr.smoothnessFadeStart = F("rt.refl.fade", .4f);
                ssr.clampValue = F("rt.refl.clamp", 6);
                gi.mode.Override(RayTracingMode.Performance); gi.rayLength = F("rt.gi.len", 80); gi.clampValue = F("rt.gi.clamp", 3);
                gi.denoise = true; gi.halfResolutionDenoiser = B("rt.gi.half", false); gi.denoiserRadius = F("rt.gi.denoise", .7f); gi.secondDenoiserPass = B("rt.gi.second", true);
                gi.sampleCount.Override((int)F("rt.gi.samples", 2)); gi.fullResolution = B("rt.gi.full", true);
                rts.directionalShadowRayLength.Override(F("rt.shadowlen", 1000));
                lc.cameraClusterRange.Override(F("rt.cluster", 30));
                if (Has("rt.culling")) rts.cullingMode.Override(RTASCullingMode.Sphere); if (Has("rt.culling")) rts.cullingDistance.Override(F("rt.culling", 200));
            }
            var cam = Look.I ? Look.I.cam : null;
            if (Has("rt") && cam != null) { var hd = cam.GetComponent<HDAdditionalCameraData>(); if (hd) { hd.allowDeepLearningSuperSampling = rt && B("dlss", true); hd.allowDynamicResolution = rt && B("dlss", true); } }
            // ---- lamps
            var c = Atmos.city;
            if (c != null && Has("lamp.lumens"))
            {
                int k = 0; float warm = F("lamp.lumens", 9500), cool = F("lamp.cool", 7000); var wc = Col("lamp.color", new Color(1f, .5f, .18f)); var cc = Col("lamp.coolcolor", new Color(.7f, .82f, 1f));
                float vd = F("lamp.vol", 1);
                foreach (var l in c.lamps)
                {
                    if (l == null) continue; bool isCool = (k++ % 4) == 3; l.color = isCool ? cc : wc; l.intensity = isCool ? cool : warm;
                    var hd = l.GetComponent<HDAdditionalLightData>(); if (hd) hd.volumetricDimmer = vd;
                }
            }
            Live();
        }
        /// <summary>Values the game re-asserts every frame (the sun) are re-applied continuously.</summary>
        void Live()
        {
            var moon = Look.I ? Look.I.transform.Find("Moon") : null; var key = moon ? moon.GetComponent<Light>() : null;
            if (key == null || !Has("sun.elev")) return;
            key.transform.rotation = Quaternion.Euler(F("sun.elev", 17), F("sun.az", -24), 0);
            key.intensity = F("sun.lux", 9); key.color = Col("sun.color", new Color(.78f, .86f, 1f));
            var hd = key.GetComponent<HDAdditionalLightData>();
            if (hd) { hd.volumetricDimmer = F("sun.vol", 2.2f); hd.angularDiameter = F("sun.size", .53f); }
        }
    }
}
