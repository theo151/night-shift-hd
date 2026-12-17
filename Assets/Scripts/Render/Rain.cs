using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Rain you can actually see: three depths of falling streaks around the camera (a dense far curtain, a mid layer and
    /// a few fast, long drops right past the lens), plus small, short-lived splash rings on the ground. Brightness follows
    /// the scene exposure so the streaks read the same in a dark alley and on a lit boulevard, and everything stops under
    /// a roof (car parks, tunnels, the skyline bore).
    /// </summary>
    public class Rain : MonoBehaviour
    {
        ParticleSystem far, mid, near, splashes; Transform follow;
        Material streakMat, nearMat, splashMat;
        bool sheltered; float shelterClock, cover = 1, coverTarget = 1;
        static readonly Vector3 Wind = new(-1.6f, 0, .7f);
        public static Rain I;
        /// <summary>0 under a roof, 1 out in the open.</summary>
        public float Exposed => cover;
        public static Rain Create(Transform cam) { var go = new GameObject("Rain"); var r = go.AddComponent<Rain>(); I = r; r.follow = cam; r.Build(); return r; }

        void Build()
        {
            streakMat = new Material(Mats.City("Rain")) { name = "Rain streaks" };
            nearMat = new Material(Mats.City("Rain")) { name = "Rain near" };
            splashMat = new Material(Mats.City("Splash")) { name = "Rain splash" };

            far = Layer("Far", streakMat, 12000, 7500, new Vector3(76, 1, 76), 24, .005f, .008f, .014f, -27, -23, 1.5f);
            mid = Layer("Mid", streakMat, 3000, 2200, new Vector3(26, 1, 26), 14, .003f, .005f, .013f, -29, -25, 1.0f);
            near = Layer("Near", nearMat, 400, 180, new Vector3(7, 1, 7), 6, .0015f, .0025f, .011f, -33, -29, .55f);

            splashes = Make("Splashes", splashMat);
            var m2 = splashes.main; m2.loop = true; m2.startLifetime = new ParticleSystem.MinMaxCurve(.08f, .16f); m2.startSpeed = 0; m2.maxParticles = 1200; m2.simulationSpace = ParticleSystemSimulationSpace.World;
            m2.startSize = new ParticleSystem.MinMaxCurve(.035f, .09f); m2.startColor = new Color(1, 1, 1, .32f);
            var em2 = splashes.emission; em2.rateOverTime = 950;
            var sh2 = splashes.shape; sh2.shapeType = ParticleSystemShapeType.Box; sh2.scale = new Vector3(30, 0, 30); sh2.position = new Vector3(0, .03f, 0);
            var sz = splashes.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .4f, 1, 1.6f));
            var col = splashes.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); col.color = g;
            var r2 = splashes.GetComponent<ParticleSystemRenderer>(); r2.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            far.Play(); mid.Play(); near.Play(); splashes.Play();
        }

        ParticleSystem Layer(string n, Material mat, int max, float rate, Vector3 box, float height, float w0, float w1, float velScale, float vy0, float vy1, float life)
        {
            var ps = Make(n, mat);
            var m = ps.main; m.loop = true; m.startLifetime = life; m.startSpeed = 0; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startSize3D = true; m.startSizeX = new ParticleSystem.MinMaxCurve(w0, w1); m.startSizeY = 1; m.startSizeZ = 1;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, .25f), new Color(1, 1, 1, .55f));
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; sh.position = new Vector3(0, height, 0);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(Wind.x - .3f, Wind.x + .3f); vel.y = new ParticleSystem.MinMaxCurve(vy0, vy1); vel.z = new ParticleSystem.MinMaxCurve(Wind.z - .2f, Wind.z + .2f);
            // streaks stop on whatever they hit (awnings, the cab roof) instead of falling through
            var c = ps.collision; c.enabled = max <= 3000; c.type = ParticleSystemCollisionType.World; c.mode = ParticleSystemCollisionMode.Collision3D;
            c.quality = ParticleSystemCollisionQuality.Low; c.lifetimeLoss = 1; c.collidesWith = 1 << 0 | 1 << 10 | 1 << 12; c.maxCollisionShapes = 64;
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = velScale; r.lengthScale = 0;
            r.maxParticleSize = 1; r.minParticleSize = 0;
            return ps;
        }

        ParticleSystem Make(string n, Material mat)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
            return ps;
        }

        /// <summary>Unlit additive brightness pinned to the current exposure: a streak lands at a set fraction of mid-grey.</summary>
        void Expose()
        {
            float ev = Look.I != null && Look.I.exposure != null ? Look.I.exposure.fixedExposure.value : 3.2f;
            float unit = 1.2f * Mathf.Pow(2, ev);
            streakMat.SetColor("_UnlitColor", new Color(.62f, .70f, .82f) * (unit * .2f));
            nearMat.SetColor("_UnlitColor", new Color(.7f, .76f, .86f) * (unit * .06f));
            splashMat.SetColor("_UnlitColor", new Color(.75f, .8f, .9f) * (unit * .45f));
        }

        void Rate(float k)
        {
            var a = far.emission; a.rateOverTime = 7500 * k; var b = mid.emission; b.rateOverTime = 2200 * k;
            var c = near.emission; c.rateOverTime = 180 * k; var d = splashes.emission; d.rateOverTime = 950 * k;
        }

        void LateUpdate()
        {
            if (follow == null) return;
            Expose();
            var p = follow.position; var fw = follow.forward; fw.y = 0; if (fw.sqrMagnitude < .01f) fw = Vector3.forward; fw.Normalize();
            transform.position = new Vector3(p.x, 0, p.z);

            // shelter: the old skyline bore check, plus a roof probe straight up from the camera
            bool deck = City.I && City.I.HasSkyline && p.y > City.SkylineHeight && p.y < City.SkylineHeight + 12
                && p.x > 185 && p.x < 418 && Mathf.Abs(p.z - City.SkylineZ) < 10;
            bool bore = deck && p.y < City.SkylineHeight + 5.8f && p.x > City.BoreWest && p.x < City.BoreEast && Mathf.Abs(p.z - City.SkylineZ) < 7.2f;
            shelterClock -= Time.unscaledDeltaTime;
            if (shelterClock <= 0)
            {
                shelterClock = .2f;
                bool roof = Physics.Raycast(p + Vector3.up * .3f, Vector3.up, 40, 1 << 0 | 1 << 10, QueryTriggerInteraction.Ignore)
                         && Physics.Raycast(p + fw * 6 + Vector3.up * .3f, Vector3.up, 40, 1 << 0 | 1 << 10, QueryTriggerInteraction.Ignore);
                bool inBox = false; if (City.I) foreach (var b in City.I.shelters) if (b.Contains(p)) { inBox = true; break; }
                sheltered = bore || roof || inBox;
            }
            coverTarget = sheltered ? 0 : 1;
            cover = Mathf.MoveTowards(cover, coverTarget, Time.unscaledDeltaTime * 1.5f);
            Rate(cover);
            if (sheltered && cover <= 0 && near.particleCount + mid.particleCount + far.particleCount > 0) { near.Clear(); mid.Clear(); far.Clear(); }

            // the curtains sit ahead of the camera so the field of view is full; the near layer hugs the lens
            far.transform.position = new Vector3(p.x + fw.x * 26, p.y - 4, p.z + fw.z * 26);
            mid.transform.position = new Vector3(p.x + fw.x * 9, p.y - 2, p.z + fw.z * 9);
            near.transform.position = new Vector3(p.x + fw.x * 3, p.y - 1, p.z + fw.z * 3);

            var sprayZone = splashes.shape;
            float splashX = p.x + fw.x * 10, splashZ = p.z + fw.z * 10, splashWidth = 30;
            if (deck)
            {
                float min = Mathf.Max(185, splashX - 15), max = Mathf.Min(418, splashX + 15);
                if (p.x < City.BoreWest) max = Mathf.Min(max, City.BoreWest);
                if (p.x > City.BoreEast) min = Mathf.Max(min, City.BoreEast);
                splashX = (min + max) * .5f; splashWidth = Mathf.Max(0, max - min); splashZ = City.SkylineZ;
            }
            sprayZone.scale = new Vector3(splashWidth, 0, deck ? 11 : 30);
            float surface = deck ? City.SkylineHeight : p.y < 25 ? City.Kerb * .45f : -100;
            splashes.transform.position = new Vector3(splashX, surface, splashZ);
        }
    }
}
