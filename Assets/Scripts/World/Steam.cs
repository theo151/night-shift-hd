using UnityEngine;

namespace NightShift
{
    /// <summary>Steam venting from a manhole: a slow, soft particle column lit by whatever neon is nearby.</summary>
    public static class Steam
    {
        public static void Spawn(Vector3 pos, Transform parent)
        {
            var go = new GameObject("Steam"); go.transform.SetParent(parent, false); go.transform.position = pos + Vector3.up * .05f;
            go.transform.rotation = Quaternion.Euler(-90, 0, 0);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f); main.startSpeed = new ParticleSystem.MinMaxCurve(.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f); main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.startColor = new Color(1, .92f, .88f, .07f); main.maxParticles = 120; main.simulationSpace = ParticleSystemSimulationSpace.World; main.prewarm = true;
            var em = ps.emission; em.rateOverTime = 9;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .35f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .5f, 1, 2.6f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(.25f, .6f); vel.y = new ParticleSystem.MinMaxCurve(0, 0); vel.z = new ParticleSystem.MinMaxCurve(-.1f, .2f);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-.3f, .3f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mats.City("Steam"); r.renderMode = ParticleSystemRenderMode.Billboard; r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }
    }
}
