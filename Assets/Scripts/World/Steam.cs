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
            r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.minParticleSize = 0; r.maxParticleSize = 4;
            return ps;
        }

        public static float Density = .36f;
        public static void Spawn(Vector3 pos, Transform parent)
        {
            uint hash = (uint)(Mathf.RoundToInt(pos.x * 7.3f) * 73856093 ^ Mathf.RoundToInt(pos.z * 5.1f) * 19349663);
            if ((hash % 1000) / 1000f <= Density) Vent(pos + Vector3.up * .06f, parent, Vector3.up, 1.25f);
        }

        public static void Vent(Vector3 pos, Transform parent, Vector3 direction, float width, bool pressure = false)
        {
            var city = City.I;
            var owner = city ? city.gameObject : parent.gameObject;
            if (!owner.TryGetComponent<VaporField>(out var field)) field = owner.AddComponent<VaporField>();
            field.Add(pos, direction, width, pressure);
        }

        public static ParticleSystem TyreSpray(Transform car)
        {
            var particles = Make(car, Vector3.zero, Quaternion.identity, "Tyre spray");
            var main = particles.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.29f, .53f);
            main.maxParticles = 72;
            main.startSpeed = 0;
            main.gravityModifier = .2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = particles.shape; shape.enabled = false;
            var emission = particles.emission; emission.enabled = false;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .65f, 1, 2.75f));
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            var block = new MaterialPropertyBlock();
            block.SetColor("_UnlitColor", new Color(.67f, .78f, .84f, .32f));
            renderer.SetPropertyBlock(block);
            particles.Play();
            return particles;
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
