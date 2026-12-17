using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Editor-only switches for hunting flicker in Play mode: turn one suspect off at a time and watch whether the
    /// shimmer goes with it. Also saves and restores a viewpoint so the same shot can be studied across sessions.
    /// Nothing here ships: it lives in the Editor assembly.
    /// </summary>
    static class FlickerLab
    {
        const string M = "Night Shift/Diagnostics/Flicker lab/";

        // every global volume in play (the game's Look, the Reclaim atmosphere at priority 100, the look.txt tuner at 200)
        static void All<T>(string label) where T : UnityEngine.Rendering.VolumeComponent
        {
            bool? to = null; int n = 0;
            foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include))
            {
                var p = v.sharedProfile; if (!p || !p.TryGet<T>(out var c)) continue;
                to ??= !c.active; c.active = to.Value; n++;
            }
            Debug.Log($"[FlickerLab] {label} {(to == true ? "ON" : "OFF")} in {n} volumes");
        }

        [MenuItem(M + "Toggle screen-space reflections")]
        static void Ssr() => All<ScreenSpaceReflection>("SSR");

        [MenuItem(M + "SSR algorithm: approximation vs accumulation")]
        static void SsrAlgo()
        {
            ScreenSpaceReflectionAlgorithm? to = null; int n = 0;
            foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include))
            {
                var p = v.sharedProfile; if (!p || !p.TryGet<ScreenSpaceReflection>(out var c)) continue;
                to ??= c.usedAlgorithm.value == ScreenSpaceReflectionAlgorithm.Approximation ? ScreenSpaceReflectionAlgorithm.PBRAccumulation : ScreenSpaceReflectionAlgorithm.Approximation;
                c.usedAlgorithm.Override(to.Value); n++;
            }
            Debug.Log($"[FlickerLab] SSR algorithm {to} in {n} volumes");
        }

        static int thickStep;
        [MenuItem(M + "SSR depth thickness: cycle")]
        static void SsrThick()
        {
            float[] steps = { .06f, .15f, .3f, .6f }; thickStep = (thickStep + 1) % steps.Length;
            foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include))
                if (v.sharedProfile && v.sharedProfile.TryGet<ScreenSpaceReflection>(out var c)) c.depthBufferThickness.Override(steps[thickStep]);
            Debug.Log($"[FlickerLab] SSR thickness {steps[thickStep]}");
        }

        [MenuItem(M + "Toggle contact shadows")]
        static void Contact() => All<ContactShadows>("contact shadows");

        [MenuItem(M + "Toggle film grain")]
        static void GrainT() => All<FilmGrain>("film grain");

        [MenuItem(M + "Toggle SSAO")]
        static void Ao() => All<ScreenSpaceAmbientOcclusion>("SSAO");

        [MenuItem(M + "Toggle DLAA (TAA when off)")]
        static void Dlaa()
        {
            var c = Look.I?.hdCam; if (!c) return;
            bool on = !c.allowDeepLearningSuperSampling; c.allowDeepLearningSuperSampling = on; c.allowDynamicResolution = on;
            c.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            Debug.Log($"[FlickerLab] DLAA {(on ? "on" : "off (TAA)")}");
        }

        [MenuItem(M + "Toggle screen-space lens flare")]
        static void Flare() { if (Look.I?.lensFlare == null) return; Look.I.lensFlare.active = !Look.I.lensFlare.active; Debug.Log($"[FlickerLab] lens flare {(Look.I.lensFlare.active ? "on" : "off")}"); }

        [MenuItem(M + "Toggle anti-aliasing off (no jitter)")]
        static void NoAa()
        {
            var c = Look.I?.hdCam; if (!c) return;
            bool none = c.antialiasing != HDAdditionalCameraData.AntialiasingMode.None || c.allowDeepLearningSuperSampling;
            c.allowDeepLearningSuperSampling = false; c.allowDynamicResolution = false;
            c.antialiasing = none ? HDAdditionalCameraData.AntialiasingMode.None : HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            Debug.Log($"[FlickerLab] anti-aliasing {(none ? "OFF" : "TAA")}");
        }

        [MenuItem(M + "Toggle bloom")]
        static void BloomT() { if (Look.I?.bloom == null) return; Look.I.bloom.active = !Look.I.bloom.active; Debug.Log($"[FlickerLab] bloom {(Look.I.bloom.active ? "on" : "off")}"); }

        [MenuItem(M + "Toggle puddles")]
        static void Puddles()
        {
            int n = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include)) if (r.name.StartsWith("Puddles")) { r.enabled = !r.enabled; n++; }
            Debug.Log($"[FlickerLab] puddles toggled ({n})");
        }

        static float roadN = -1, roadS = -1; static int roadStep;
        [MenuItem(M + "Cycle road (normals off, then matte, then restore)")]
        static void Road()
        {
            var m = Mats.City("Asphalt"); if (!m) return;
            if (roadN < 0) { roadN = m.GetFloat("_NormalScale"); roadS = m.GetFloat("_SmoothnessRemapMax"); }
            roadStep = (roadStep + 1) % 3;
            m.SetFloat("_NormalScale", roadStep == 0 ? roadN : 0);
            m.SetFloat("_SmoothnessRemapMax", roadStep == 2 ? .45f : roadS);
            Debug.Log("[FlickerLab] road " + (roadStep == 1 ? "normals OFF, gloss kept" : roadStep == 2 ? "normals off + matte" : "restored"));
        }

        [MenuItem(M + "Toggle volumetric fog")]
        static void FogT() { if (Look.I?.fog == null) return; bool on = !Look.I.fog.enableVolumetricFog.value; Look.I.fog.enableVolumetricFog.Override(on); Debug.Log($"[FlickerLab] volumetric fog {(on ? "on" : "off")}"); }

        [MenuItem(M + "Toggle SSGI")]
        static void Ssgi() => All<GlobalIllumination>("SSGI");

        [MenuItem(M + "Toggle rain")]
        static void RainToggle() { if (!Rain.I) return; Rain.I.gameObject.SetActive(!Rain.I.gameObject.activeSelf); Debug.Log($"[FlickerLab] rain {(Rain.I.gameObject.activeSelf ? "on" : "off")}"); }

        [MenuItem(M + "Toggle grade pass (look)")]
        static void Grade() { if (!GradeLab.I) return; GradeLab.I.enabled = !GradeLab.I.enabled; Debug.Log($"[FlickerLab] grade pass {(GradeLab.I.enabled ? "on" : "off")}"); }

        [MenuItem(M + "Toggle city lights (pooled)")]
        static void Lights()
        {
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type != LightType.Directional) l.enabled = !l.enabled;
            Debug.Log("[FlickerLab] local lights toggled");
        }

        [MenuItem(M + "Save viewpoint")]
        static void Save()
        {
            var t = Look.I?.cam?.transform; if (!t) return;
            var focus = OnFoot.I ? OnFoot.I.transform : null;
            EditorPrefs.SetString("NS.FlickerView", JsonUtility.ToJson(new View { cam = t.position, rot = t.rotation, body = focus ? focus.position : t.position, yaw = focus ? focus.eulerAngles.y : t.eulerAngles.y, pitch = t.eulerAngles.x }));
            Debug.Log("[FlickerLab] viewpoint saved");
        }

        [MenuItem(M + "Restore viewpoint (on foot)")]
        static void Restore()
        {
            var j = EditorPrefs.GetString("NS.FlickerView", ""); if (j == "" || !OnFoot.I) return;
            var v = JsonUtility.FromJson<View>(j);
            OnFoot.I.Teleport(v.body, v.yaw); OnFoot.I.SetPitch(v.pitch > 180 ? v.pitch - 360 : v.pitch);
            Debug.Log("[FlickerLab] viewpoint restored");
        }

        [System.Serializable] class View { public Vector3 cam, body; public Quaternion rot; public float yaw, pitch; }
    }
}
