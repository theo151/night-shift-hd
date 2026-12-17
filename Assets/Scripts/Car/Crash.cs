using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// What a crash does to the cab, worked out from the contact rather than "you touched something":
    /// the closing speed along the contact normal, how heavy the other thing is (walls and pillars count as immovable,
    /// a parked kei car gives way, a bin barely registers) and whether it was a head-on hit or a scrape along a wall.
    /// The body panels dent where they were struck (vertices pushed in along the hit, capped so it never turns to
    /// spaghetti), sparks fly on scrapes and hard hits, the bonnet smokes as the hull runs down, and a wreck plays out
    /// in the world (it stalls, smokes, burns, the camera drifts round it) before the night ends.
    /// </summary>
    public class Crash : MonoBehaviour
    {
        public static Crash I;
        CabController cc; Rigidbody rb;
        readonly List<(MeshFilter mf, Vector3[] rest, Vector3[] cur)> panels = new();
        ParticleSystem sparks, smoke, fire, embers, fireTips;
        Material sparkMaterial, smokeMaterial, fireMaterial, debrisMaterial; ParticleSystem debris;
        Material plumeMaterial;
        MeshRenderer plume;
        float smokeAmount, fuelAmount, slipstream;
        Light fireLight;
        AudioSource crackle;
        float firePower;

        public static Crash Attach(CabController c) { var x = c.gameObject.GetComponent<Crash>() ?? c.gameObject.AddComponent<Crash>(); x.cc = c; x.rb = c.GetComponent<Rigidbody>(); I = x; return x; }

        void Start()
        {
            sparkMaterial = new Material(Mats.City("Rain"));
            sparkMaterial.SetColor("_UnlitColor", new Color(2.9f, 1.37f, .42f, 1));
            sparks = Fx("Sparks", sparkMaterial, true);
            debrisMaterial = new Material(Mats.City("Rain"));
            debrisMaterial.SetColor("_UnlitColor", new Color(.9f, 1.1f, 1.3f, 1) * 3);
            debris = Fx("Glass and trim", debrisMaterial, true);
            { var dm = debris.main; dm.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7f); dm.startLifetime = new ParticleSystem.MinMaxCurve(.6f, 1.4f); dm.startSize = new ParticleSystem.MinMaxCurve(.02f, .07f); dm.gravityModifier = 1.6f; dm.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
              var dr = debris.GetComponent<ParticleSystemRenderer>(); dr.renderMode = ParticleSystemRenderMode.Billboard;
              var dc = debris.collision; dc.enabled = true; dc.type = ParticleSystemCollisionType.World; dc.bounce = .35f; dc.dampen = .4f; dc.quality = ParticleSystemCollisionQuality.Low;
              var rot = debris.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-12, 12); }

            smokeMaterial = new Material(Mats.City("Puff"));
            smoke = Fx("DamageSmoke", smokeMaterial, false);
            AnimateSheet(smoke, 8, 1);
            var sm = smoke.main;
            sm.startSize = new ParticleSystem.MinMaxCurve(.42f, .78f);
            sm.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3.2f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(.55f, 1.05f);
            sm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            sm.gravityModifier = -.08f;

            fireMaterial = new Material(Mats.City("Puff"));
            fireMaterial.SetTexture("_UnlitColorMap", Resources.Load<Texture2D>("DamageFlame"));
            fireMaterial.SetColor("_UnlitColor", new Color(1.85f, 1.55f, 1.25f, 1));
            fire = Fx("DamageFire", fireMaterial, false);
            AnimateSheet(fire, 4, 4);
            var fm = fire.main;
            fm.startSize = new ParticleSystem.MinMaxCurve(.36f, .64f);
            fm.startLifetime = new ParticleSystem.MinMaxCurve(.36f, .67f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(.4f, 1.15f);
            fm.startRotation = new ParticleSystem.MinMaxCurve(-.17f, .17f);
            var flameSize = fire.sizeOverLifetime;
            flameSize.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .85f, 1, 1.35f));
            var turbulence = fire.noise; turbulence.strength = .19f;
            fireTips = Fx("Flame tongues", fireMaterial, false);
            AnimateSheet(fireTips, 4, 4);
            var tips = fireTips.main;
            tips.startSize = new ParticleSystem.MinMaxCurve(.14f, .39f);
            tips.startSpeed = new ParticleSystem.MinMaxCurve(1.25f, 2.35f);
            tips.startLifetime = new ParticleSystem.MinMaxCurve(.22f, .49f);
            tips.startRotation = new ParticleSystem.MinMaxCurve(-.53f, .53f);
            var tipSize = fireTips.sizeOverLifetime;
            tipSize.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .75f, 1, 1.42f));
            embers = Fx("Rising embers", sparkMaterial, true);
            var embersMain = embers.main;
            embersMain.loop = true;
            embersMain.startLifetime = new ParticleSystem.MinMaxCurve(.43f, 1.09f);
            embersMain.startSpeed = new ParticleSystem.MinMaxCurve(.75f, 2.35f);
            embersMain.startSize = new ParticleSystem.MinMaxCurve(.009f, .028f);
            embersMain.gravityModifier = -.3f;
            smoke.transform.localPosition = fire.transform.localPosition = new Vector3(0, .85f, 1.45f);
            fireTips.transform.localPosition = new Vector3(-.24f, .82f, 1.63f);
            embers.transform.localPosition = new Vector3(.11f, .9f, 1.51f);
            smoke.transform.localRotation = fire.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            fireTips.transform.localRotation = embers.transform.localRotation = fire.transform.localRotation;
            embers.Play();
            crackle = Sfx.AmbientSource(fire.transform, "fireBed", 1.07f, 16);

            var lamp = new GameObject("Firelight");
            lamp.transform.SetParent(fire.transform, false);
            lamp.transform.localPosition = Vector3.forward * .28f;
            fireLight = lamp.AddComponent<Light>();
            lamp.AddHDLight(LightType.Point);
            fireLight.lightUnit = LightUnit.Lumen;
            fireLight.color = new Color(1, .34f, .075f);
            fireLight.range = 5.5f;
            InstallPlume();
            SetHealth(1);
        }

        void InstallPlume()
        {
            var shader = Resources.Load<Shader>("EnginePlume");
            if (!shader || !shader.isSupported) return;
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Engine fire volume";
            box.transform.SetParent(transform,false);
            box.transform.localPosition = new Vector3(0,1.86f,.66f);
            box.transform.localScale = new Vector3(1.86f,2.46f,3.55f);
            var collider=box.GetComponent<Collider>();
            collider.enabled=false;
            Destroy(collider);
            plume=box.GetComponent<MeshRenderer>();
            plumeMaterial=new Material(shader);
            plumeMaterial.SetTexture("_DensityMask",VaporField.DensityMask);
            plume.sharedMaterial=plumeMaterial;
            plume.shadowCastingMode=ShadowCastingMode.Off;
            plume.receiveShadows=false;
            plume.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;
        }

        static void AnimateSheet(ParticleSystem ps, int columns, int rows)
        {
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = columns;
            sheet.numTilesY = rows;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, .999f));
        }

        ParticleSystem Fx(string name, Material m, bool burst)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = !burst; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = burst ? 220 : 120;
            if (burst) { main.startLifetime = new ParticleSystem.MinMaxCurve(.2f, .55f); main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f); main.startSize = new ParticleSystem.MinMaxCurve(.025f, .05f); main.gravityModifier = 1.1f; }
            var em = ps.emission; em.rateOverTime = 0;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = burst ? 55 : 14; sh.radius = burst ? .05f : .25f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m;
            r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.minParticleSize = 0; r.maxParticleSize = 1;
            if (burst) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .06f; r.lengthScale = 1.5f; }
            else { r.renderMode = ParticleSystemRenderMode.Billboard; var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .6f, 1, 3.2f)); var no = ps.noise; no.enabled = true; no.strength = .5f; no.frequency = .6f; }
            ps.Play(); return ps;
        }

        // ------------------------------------------------------------------ the physics of a hit
        public struct Hit { public float closing, scrape, severity; public bool immovable; public Vector3 point, normal; }

        /// <summary>Reads a collision: closing speed along the normal, sliding speed along the surface, the other body's mass.</summary>
        public static Hit Read(Collision c, Rigidbody self)
        {
            var h = new Hit(); if (c.contactCount == 0) return h;
            Vector3 p = Vector3.zero, n = Vector3.zero; for (int i = 0; i < c.contactCount; i++) { var k = c.GetContact(i); p += k.point; n += k.normal; }
            h.point = p / c.contactCount; h.normal = n.sqrMagnitude > 1e-4f ? n.normalized : -self.transform.forward;
            var rv = c.relativeVelocity; h.closing = Mathf.Abs(Vector3.Dot(rv, h.normal)); h.scrape = Vector3.ProjectOnPlane(rv, h.normal).magnitude;
            // how much of the closing speed the cab itself has to lose: all of it against a wall, less against something light
            float other = c.rigidbody != null && !c.rigidbody.isKinematic ? c.rigidbody.mass : 1e6f; h.immovable = other >= 1e5f;
            float share = other / (other + self.mass);
            float dv = h.closing * share;
            // ground hits (landing, kerbs) are mostly vertical and the suspension takes them
            if (Vector3.Dot(h.normal, Vector3.up) > .7f) dv *= .25f;
            h.severity = dv;
            return h;
        }

        /// <summary>Hull pips lost for a hit: nothing for knocks and scrapes, one for a solid hit, up to three for a big one.</summary>
        public static int Pips(Hit h) => h.severity < 13f ? 0 : h.severity < 21 ? 1 : h.severity < 30 ? 2 : 3;

        public void Feel(Hit h)
        {
            // sparks: hard hits, and metal scraping along a wall at speed
            int n = Mathf.RoundToInt(Mathf.Clamp(h.severity * 4 + (h.scrape > 6 ? h.scrape * 1.5f : 0), 0, 90));
            if (n > 6 && sparks != null)
            {
                sparks.transform.SetPositionAndRotation(h.point + h.normal * .05f, Quaternion.LookRotation(Vector3.Lerp(h.normal, Vector3.up, .35f)));
                sparks.Emit(n);
            }
            if (h.severity > 3) Controls.Rumble(Mathf.Clamp01(h.severity / 25f), Mathf.Clamp01(h.severity / 35f), .12f + Mathf.Min(.3f, h.severity * .01f));
            else if (h.scrape > 6) Controls.Rumble(0, .25f, .08f);
            if (h.severity > 3) Dent(h.point, -h.normal, Mathf.Clamp(h.severity * .011f, 0, .2f));
            if (h.severity > 9)
            {
                // the hit lands: a beat of hit-stop, glass and trim flying off, and the body thrown into a spin off the corner it took
                HitStop(Mathf.Lerp(.05f, .16f, Mathf.InverseLerp(9, 30, h.severity)));
                if (debris) { debris.transform.SetPositionAndRotation(h.point + h.normal * .1f, Quaternion.LookRotation(Vector3.Lerp(h.normal, Vector3.up, .5f))); debris.Emit(Mathf.RoundToInt(Mathf.Clamp(h.severity * 1.6f, 10, 60))); }
                if (rb && !h.immovable)
                {
                    var arm = h.point - rb.worldCenterOfMass; float side = Vector3.Dot(Vector3.Cross(arm, -h.normal), Vector3.up);
                    rb.AddTorque(Vector3.up * Mathf.Clamp(side, -1.5f, 1.5f) * h.severity * 260, ForceMode.Impulse);
                }
                CamShake.Kick(Mathf.Clamp(h.severity * .05f, .4f, 1.4f));
            }
        }

        static float stopUntil; static bool stopping;
        /// <summary>A short freeze-frame on impact (real time), then straight back to speed.</summary>
        public void HitStop(float seconds)
        {
            if (Time.timeScale < .99f && !stopping) return;   // a slow-mo is already running (wreck, cinematic)
            stopUntil = Mathf.Max(stopUntil, Time.unscaledTime + seconds);
            if (!stopping) StartCoroutine(HitStopCo());
        }
        System.Collections.IEnumerator HitStopCo()
        {
            stopping = true; Time.timeScale = .06f;
            while (Time.unscaledTime < stopUntil) yield return null;
            float ts = .25f; while (ts < 1) { ts = Mathf.MoveTowards(ts, 1, Time.unscaledDeltaTime * 4.5f); Time.timeScale = ts; yield return null; }
            Time.timeScale = 1; stopping = false;
        }

        // ------------------------------------------------------------------ dents
        void Collect()
        {
            if (panels.Count > 0 || Cab.I == null || Cab.I.body == null) return;
            foreach (var mf in Cab.I.body.GetComponentsInChildren<MeshFilter>(true))
            {
                var nm = mf.name.ToLowerInvariant(); if (nm.Contains("wheel") || nm.Contains("tyre") || nm.Contains("tire") || nm.Contains("rim") || nm.Contains("glow") || nm.Contains("cockpit")) continue;
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.sharedMesh.vertexCount > 40000) continue;
                if (mf.TryGetComponent<MeshRenderer>(out var renderer))
                    renderer.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
                var m = Instantiate(mf.sharedMesh); m.MarkDynamic(); mf.sharedMesh = m; var v = m.vertices; panels.Add((mf, (Vector3[])v.Clone(), v));
            }
        }
        public void Dent(Vector3 worldPoint, Vector3 worldDir, float depth)
        {
            Collect(); const float R = .85f, MaxDent = .22f;
            foreach (var (mf, rest, cur) in panels)
            {
                if (mf == null) continue; var t = mf.transform; var lp = t.InverseTransformPoint(worldPoint);
                bool any = false;
                for (int i = 0; i < cur.Length; i++)
                {
                    float d = t.TransformVector(rest[i] - lp).magnitude; if (d >= R) continue;
                    float f = 1 - d / R; f *= f * (3 - 2 * f);
                    var currentOffset = t.TransformVector(cur[i] - rest[i]);
                    // Identical source positions must stay welded across UV and material seams.
                    var offset = Vector3.ClampMagnitude(currentOffset + worldDir * (depth * f), MaxDent);
                    cur[i] = rest[i] + t.InverseTransformVector(offset); any = true;
                }
                if (any) { var m = mf.sharedMesh; m.vertices = cur; m.RecalculateNormals(); m.RecalculateBounds(); }
            }
        }
        public void Repair()
        {
            foreach (var (mf, rest, cur) in panels)
            {
                if (!mf) continue;
                System.Array.Copy(rest, cur, rest.Length);
                var mesh = mf.sharedMesh;
                mesh.vertices = cur; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            }
            SetHealth(1);
            if (smoke) { smoke.Clear(); fire.Clear(); sparks.Clear(); fireTips.Clear(); embers.Clear(); }
        }

        void OnDestroy()
        {
            foreach (var (mf, _, _) in panels) if (mf) Destroy(mf.sharedMesh);
            if (plumeMaterial) Destroy(plumeMaterial);
            if (fireMaterial) Destroy(fireMaterial);
            if (smokeMaterial) Destroy(smokeMaterial);
            if (sparkMaterial) Destroy(sparkMaterial);
            if (debrisMaterial) Destroy(debrisMaterial);
        }

        // ------------------------------------------------------------------ condition
        /// <summary>k = hull fraction left. Under half the bonnet smokes; on the last pip it smokes black and flickers flame.</summary>
        public void SetHealth(float k)
        {
            if (smoke == null) return;
            smokeAmount = k > .5f ? 0 : k > .2f ? .66f : 1.37f;
            fuelAmount = k > .2f ? 0 : 1.4f;
            if (plume) plume.enabled = smokeAmount > 0;
            var se = smoke.emission; se.rateOverTime = plume || k > .5f ? 0 : k > .2f ? 6 : 16;
            smokeMaterial.SetColor("_UnlitColor", k > .2f ? new Color(.65f, .66f, .69f, .62f) : new Color(.29f, .28f, .29f, .92f));
            var fe = fire.emission; fe.rateOverTime = plume || k > .2f ? 0 : 34;
            var tips = fireTips.emission; tips.rateOverTime = plume || k > .2f ? 0 : 17;
            var hot = embers.emission; hot.rateOverTime = k > .2f ? 0 : 21;
            firePower = k > .2f ? 0 : 175;
            fireLight.enabled = firePower > 0;
            if (crackle)
            {
                if (firePower > 0 && !crackle.isPlaying) crackle.Play();
                if (firePower == 0) crackle.Stop();
            }
        }

        void LateUpdate()
        {
            if (plume && plume.enabled)
            {
                slipstream = Mathf.MoveTowards(slipstream,Mathf.Clamp01(Vector3.Dot(rb.linearVelocity,transform.forward)/27),Time.deltaTime*3f);
                plumeMaterial.SetFloat("_Wind",slipstream);
                plumeMaterial.SetFloat("_Fuel",fuelAmount);
                plumeMaterial.SetFloat("_Smoke",smokeAmount);
            }
            if (fireLight && fireLight.enabled)
            {
                float flicker = Mathf.PerlinNoise(Time.time * 8.9f, 1.7f);
                fireLight.intensity = firePower * Mathf.Lerp(.43f, 1.5f, flicker);
                if (crackle) crackle.volume = Mathf.Lerp(.38f, .63f, flicker) * Save.D.volume;
            }
        }

        /// <summary>The wreck: the engine dies, it rolls to a stop on its own physics, smoke and fire take over, the camera drifts.</summary>
        public System.Collections.IEnumerator Wreck()
        {
            while (stopping) yield return null;
            SetHealth(0);
            if (plume) { fuelAmount = 2f; smokeAmount = 2.15f; }
            else { var fe = fire.emission; fe.rateOverTime = 68; var se = smoke.emission; se.rateOverTime = 25; }
            firePower = 325;
            sparks?.Emit(80); CamShake.Kick(1.4f); Sfx.Play("boom", .9f);
            Time.timeScale = .35f; float t = 0;
            while (t < 1.1f) { t += Time.unscaledDeltaTime; yield return null; }
            float ts = .35f; while (ts < 1) { ts = Mathf.MoveTowards(ts, 1, Time.unscaledDeltaTime * 1.2f); Time.timeScale = ts; yield return null; }
            t = 0; while (t < 2.6f) { t += Time.unscaledDeltaTime; yield return null; }
        }
    }
}
