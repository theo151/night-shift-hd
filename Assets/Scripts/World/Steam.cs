using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Vapour: steam from manholes and vents, exhaust from cars. HDRP's Unlit shader ignores particle vertex colour, so
    /// fading is done by the texture itself: an 8-frame atlas of a soft puff that thins and breaks up frame by frame,
    /// stepped through over each particle's life. Puffs start above the ground and grow as they rise, so nothing clips the road.
    /// </summary>
    public static class Steam
    {
        static ParticleSystem Make(Transform parent, Vector3 localPos, Quaternion localRot, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPos; go.transform.localRotation = localRot;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var ts = ps.textureSheetAnimation; ts.enabled = true; ts.mode = ParticleSystemAnimationMode.Grid; ts.numTilesX = 8; ts.numTilesY = 1;
            ts.animation = ParticleSystemAnimationType.WholeSheet; ts.frameOverTime = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, .999f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mats.City("Puff"); r.renderMode = ParticleSystemRenderMode.Billboard; r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.minParticleSize = 0; r.maxParticleSize = 4;
            return ps;
        }

        /// <summary>A slow column from a manhole or grate.</summary>
        public static float Density = .22f;   // most vents are cold: only about one in five still breathes
        public static void Spawn(Vector3 pos, Transform parent)
        {
            uint h = (uint)(Mathf.RoundToInt(pos.x * 7.3f) * 73856093 ^ Mathf.RoundToInt(pos.z * 5.1f) * 19349663); if ((h % 1000) / 1000f > Density) return;
            var ps = Make(parent, parent.InverseTransformPoint(pos + Vector3.up * .45f), Quaternion.Euler(-90, 0, 0), "Steam");
            var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f); main.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(.5f, .9f); main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.maxParticles = 80; main.simulationSpace = ParticleSystemSimulationSpace.World; main.prewarm = true; main.gravityModifier = -.02f;
            var em = ps.emission; em.rateOverTime = 4;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .25f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .6f, 1, 3.4f));
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(.1f, .45f); vel.y = new ParticleSystem.MinMaxCurve(.05f, .2f); vel.z = new ParticleSystem.MinMaxCurve(-.15f, .15f);
            var no = ps.noise; no.enabled = true; no.strength = .25f; no.frequency = .35f; no.scrollSpeed = .2f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-.4f, .4f);
            ps.Play();
        }

        /// <summary>Exhaust vapour: short puffs behind a car that thicken with throttle (driven by <see cref="ExhaustDriver"/>).</summary>
        public static ParticleSystem Exhaust(Transform car, Vector3 localPos)
        {
            var ps = Make(car, localPos, Quaternion.LookRotation(Vector3.back), "Exhaust");
            var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(.9f, 1.6f); main.startSpeed = new ParticleSystem.MinMaxCurve(.8f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(.14f, .26f); main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.maxParticles = 40; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = -.03f;
            var em = ps.emission; em.rateOverTime = 8;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12; sh.radius = .03f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .5f, 1, 4.5f));
            var no = ps.noise; no.enabled = true; no.strength = .3f; no.frequency = .8f;
            ps.Play(); return ps;
        }
    }

    /// <summary>Exhaust follows the throttle: idle wisps, heavy puffs when accelerating, nothing when flying or far away.</summary>
    public class ExhaustDriver : MonoBehaviour
    {
        public ParticleSystem[] systems; public System.Func<float> throttle; float t;
        void Update()
        {
            if ((t -= Time.deltaTime) > 0) return; t = .15f;
            var cam = Camera.main; bool near = cam != null && (cam.transform.position - transform.position).sqrMagnitude < 90 * 90;
            float k = throttle != null ? Mathf.Clamp01(throttle()) : 0;
            foreach (var ps in systems) { if (ps == null) continue; var em = ps.emission; em.rateOverTime = near ? 4 + 26 * k : 0; }
        }
    }
}
