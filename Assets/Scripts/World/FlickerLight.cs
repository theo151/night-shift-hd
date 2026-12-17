using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// A dying tube. It burns steady for long stretches, then, rarely, has an episode: a stutter of short drop-outs, a
    /// half-second blackout with the starter ticking, a struggling restart, and back to steady. Ballast hum the whole time,
    /// louder while it fights. The tube's glow and the light it throws move together, so it reads as one failing lamp.
    /// Used sparingly: one in the depot; a few in abandoned buildings at most.
    /// </summary>
    public sealed class FlickerLight : MonoBehaviour
    {
        Light lamp; Renderer tube; Color glow; float lumens; AudioSource hum;
        float steadyUntil, k = 1, target = 1, segEnd; int stutters; bool episode;

        public static FlickerLight Fixture(Transform parent, Material tubeMat, Vector3 lo, Vector3 hi, Vector3 lightAt, Color tint, float lm, float range)
        {
            var go = new GameObject("Failing tube"); go.transform.SetParent(parent, false);
            var mb = new MeshBuilder(); mb.Box(tubeMat, lo, hi);
            var tubeGo = mb.Bake("Tube", go.transform, false);
            var f = go.AddComponent<FlickerLight>(); f.tube = tubeGo.GetComponent<Renderer>();
            f.glow = tubeMat.HasProperty("_EmissiveColor") ? tubeMat.GetColor("_EmissiveColor") : Color.white * 300;
            var lg = new GameObject("Light"); lg.transform.SetParent(go.transform, false); lg.transform.position = lightAt; lg.transform.rotation = Quaternion.LookRotation(Vector3.down);
            var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Spot);
            l.type = LightType.Spot; l.spotAngle = 150; l.innerSpotAngle = 90; l.color = tint; l.lightUnit = LightUnit.Lumen; l.intensity = lm; l.range = range; l.shadows = LightShadows.None;
            f.lamp = l; f.lumens = lm;
            f.hum = Sfx.AmbientSource(lg.transform, "buzz", 1, 9); if (f.hum) { f.hum.volume = .05f; f.hum.Play(); }
            f.steadyUntil = Time.time + Random.Range(4f, 9f);
            return f;
        }

        void Update()
        {
            float t = Time.time;
            if (!episode && t > steadyUntil) { episode = true; stutters = Random.Range(3, 9); segEnd = t; }
            if (episode && t >= segEnd)
            {
                if (stutters-- > 0)
                {
                    // a drop-out: brief and deep, or the long blackout with the starter clicking
                    bool blackout = stutters == 1 && Random.value < .6f;
                    target = target > .5f ? (blackout ? 0 : Random.Range(0f, .35f)) : 1;
                    segEnd = t + (target > .5f ? Random.Range(.04f, .22f) : blackout ? Random.Range(.45f, .9f) : Random.Range(.03f, .11f));
                    if (target < .5f) Sfx.PlayAt("flickTick", transform.position, .35f, Random.Range(.9f, 1.15f), 10);
                }
                else { episode = false; target = 1; steadyUntil = t + Random.Range(14f, 38f); }
            }
            // a tube doesn't snap fully on: a quick but visible rise, an instant fall
            k = target > k ? Mathf.MoveTowards(k, target, Time.deltaTime * 18) : target;
            if (lamp) lamp.intensity = lumens * k;
            if (tube) Mats.Emit(tube, 0, glow * Mathf.Max(.02f, k));
            if (hum) hum.volume = Mathf.Lerp(hum.volume, (episode ? .16f : .05f) * Save.D.volume, Time.deltaTime * 6);
        }
    }
}
