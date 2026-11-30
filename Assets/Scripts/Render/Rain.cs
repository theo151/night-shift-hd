using UnityEngine;

namespace NightShift
{
    /// <summary>Rain around the camera: stretched streaks that catch the neon, and splashes spawning on the street.</summary>
    public class Rain : MonoBehaviour
    {
        ParticleSystem streaks, splashes; Transform follow;
        public static Rain Create(Transform cam) { var go = new GameObject("Rain"); var r = go.AddComponent<Rain>(); r.follow = cam; r.Build(); return r; }

        void Build()
        {
            streaks = Make("Streaks", Mats.City("Rain"));
            var m = streaks.main; m.loop = true; m.startLifetime = 1.4f; m.startSpeed = 0; m.maxParticles = 9000; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startSize3D = true; m.startSizeX = new ParticleSystem.MinMaxCurve(.005f, .009f); m.startSizeY = new ParticleSystem.MinMaxCurve(.35f, .55f); m.startSizeZ = 1;
            m.startColor = new Color(1, 1, 1, .18f);
            var em = streaks.emission; em.rateOverTime = 4200;
            var sh = streaks.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(60, 1, 60); sh.position = new Vector3(0, 18, 0);
            var vel = streaks.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(-1.2f, -.8f); vel.y = new ParticleSystem.MinMaxCurve(-24f, -20f); vel.z = new ParticleSystem.MinMaxCurve(.3f, .6f);
            var r = streaks.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .03f; r.lengthScale = 1f;

            splashes = Make("Splashes", Mats.City("Splash"));
            var m2 = splashes.main; m2.loop = true; m2.startLifetime = .22f; m2.startSpeed = 0; m2.maxParticles = 1500; m2.simulationSpace = ParticleSystemSimulationSpace.World;
            m2.startSize = new ParticleSystem.MinMaxCurve(.08f, .2f); m2.startColor = new Color(1, 1, 1, .6f);
            var em2 = splashes.emission; em2.rateOverTime = 1800;
            var sh2 = splashes.shape; sh2.shapeType = ParticleSystemShapeType.Box; sh2.scale = new Vector3(36, 0, 36); sh2.position = new Vector3(0, .05f, 0);
            var sz = splashes.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .3f, 1, 1.4f));
            var r2 = splashes.GetComponent<ParticleSystemRenderer>(); r2.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            streaks.Play(); splashes.Play();
        }
        ParticleSystem Make(string n, Material mat)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }
        void LateUpdate()
        {
            if (follow == null) return;
            var p = follow.position; transform.position = new Vector3(p.x + follow.forward.x * 12, 0, p.z + follow.forward.z * 12);
            // splashes sit on the street unless we're high above it
            splashes.transform.position = new Vector3(transform.position.x, p.y < 60 ? City.Kerb * .5f : -100, transform.position.z);
            streaks.transform.position = new Vector3(transform.position.x, p.y - 2, transform.position.z);
        }
    }
}
