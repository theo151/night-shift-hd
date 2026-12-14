using System.Collections.Generic;
using UnityEngine;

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
        ParticleSystem sparks, smoke, fire; float scrapeT;

        public static Crash Attach(CabController c) { var x = c.gameObject.GetComponent<Crash>() ?? c.gameObject.AddComponent<Crash>(); x.cc = c; x.rb = c.GetComponent<Rigidbody>(); I = x; return x; }

        void Start()
        {
            sparks = Fx("Sparks", Mats.City("NeonOrange") ?? Mats.City("Lamp"), true);
            smoke = Fx("DamageSmoke", Mats.City("Puff"), false);
            fire = Fx("DamageFire", Mats.City("NeonOrange") ?? Mats.City("Lamp"), false);
            var sm = smoke.main; sm.startColor = new Color(.16f, .16f, .17f, .85f); sm.startSize = new ParticleSystem.MinMaxCurve(.5f, 1.1f); sm.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3f); sm.startSpeed = new ParticleSystem.MinMaxCurve(.6f, 1.6f); sm.gravityModifier = -.12f;
            var fm = fire.main; fm.startSize = new ParticleSystem.MinMaxCurve(.12f, .3f); fm.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .55f); fm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.4f); fm.gravityModifier = -.4f;
            smoke.transform.localPosition = fire.transform.localPosition = new Vector3(0, .95f, 1.4f);
            smoke.transform.localRotation = fire.transform.localRotation = Quaternion.LookRotation(Vector3.up);
        }

        ParticleSystem Fx(string name, Material m, bool burst)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = !burst; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = burst ? 220 : 120;
            if (burst) { main.startLifetime = new ParticleSystem.MinMaxCurve(.2f, .55f); main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f); main.startSize = new ParticleSystem.MinMaxCurve(.025f, .05f); main.gravityModifier = 1.1f; }
            var em = ps.emission; em.rateOverTime = 0;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = burst ? 55 : 14; sh.radius = burst ? .05f : .25f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m;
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
        public static int Pips(Hit h) => h.severity < 7.5f ? 0 : h.severity < 14 ? 1 : h.severity < 21 ? 2 : 3;

        public void Feel(Hit h)
        {
            // sparks: hard hits, and metal scraping along a wall at speed
            int n = Mathf.RoundToInt(Mathf.Clamp(h.severity * 4 + (h.scrape > 6 ? h.scrape * 1.5f : 0), 0, 90));
            if (n > 6 && sparks != null)
            {
                sparks.transform.SetPositionAndRotation(h.point + h.normal * .05f, Quaternion.LookRotation(Vector3.Lerp(h.normal, Vector3.up, .35f)));
                sparks.Emit(n);
            }
            if (h.severity > 3) Dent(h.point, -h.normal, Mathf.Clamp(h.severity * .011f, 0, .2f));
        }

        // ------------------------------------------------------------------ dents
        void Collect()
        {
            if (panels.Count > 0 || Cab.I == null || Cab.I.body == null) return;
            foreach (var mf in Cab.I.body.GetComponentsInChildren<MeshFilter>(true))
            {
                var nm = mf.name.ToLowerInvariant(); if (nm.Contains("wheel") || nm.Contains("tyre") || nm.Contains("tire") || nm.Contains("rim") || nm.Contains("glow") || nm.Contains("cockpit")) continue;
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.sharedMesh.vertexCount > 40000) continue;
                var m = Instantiate(mf.sharedMesh); m.MarkDynamic(); mf.sharedMesh = m; var v = m.vertices; panels.Add((mf, (Vector3[])v.Clone(), v));
            }
        }
        public void Dent(Vector3 worldPoint, Vector3 worldDir, float depth)
        {
            Collect(); const float R = .85f, MaxDent = .22f;
            foreach (var (mf, rest, cur) in panels)
            {
                if (mf == null) continue; var t = mf.transform; var lp = t.InverseTransformPoint(worldPoint); var ld = t.InverseTransformDirection(worldDir).normalized;
                float sc = t.lossyScale.x; float r = R / Mathf.Max(.01f, sc), md = MaxDent / Mathf.Max(.01f, sc), dd = depth / Mathf.Max(.01f, sc);
                bool any = false;
                for (int i = 0; i < cur.Length; i++)
                {
                    float d = (rest[i] - lp).magnitude; if (d > r) continue;
                    float f = 1 - d / r; f *= f * (3 - 2 * f);                               // smooth falloff
                    var nv = cur[i] + ld * dd * f + new Vector3(Mathf.Sin(i * 12.9898f), Mathf.Sin(i * 78.233f), Mathf.Sin(i * 37.719f)) * dd * .08f * f;   // a little crumple
                    var off = nv - rest[i]; if (off.magnitude > md) nv = rest[i] + off.normalized * md;
                    cur[i] = nv; any = true;
                }
                if (any) { var m = mf.sharedMesh; m.vertices = cur; m.RecalculateNormals(); m.RecalculateBounds(); }
            }
        }
        public void Repair() { foreach (var (mf, rest, cur) in panels) { if (mf == null) continue; System.Array.Copy(rest, cur, rest.Length); var m = mf.sharedMesh; m.vertices = cur; m.RecalculateNormals(); } SetHealth(1); }

        // ------------------------------------------------------------------ condition
        /// <summary>k = hull fraction left. Under half the bonnet smokes; on the last pip it smokes black and flickers flame.</summary>
        public void SetHealth(float k)
        {
            if (smoke == null) return;
            var se = smoke.emission; se.rateOverTime = k > .5f ? 0 : k > .2f ? 6 : 16;
            var sm = smoke.main; sm.startColor = k > .2f ? new Color(.42f, .42f, .43f, .55f) : new Color(.1f, .1f, .1f, .85f);
            var fe = fire.emission; fe.rateOverTime = k > .2f ? 0 : 22;
        }

        /// <summary>The wreck: the engine dies, it rolls to a stop on its own physics, smoke and fire take over, the camera drifts.</summary>
        public System.Collections.IEnumerator Wreck()
        {
            SetHealth(0); var fe = fire.emission; fe.rateOverTime = 60; var se = smoke.emission; se.rateOverTime = 30;
            sparks?.Emit(80); CamShake.Kick(1.4f); Sfx.Play("boom", .9f);
            Time.timeScale = .35f; float t = 0;
            while (t < 1.1f) { t += Time.unscaledDeltaTime; yield return null; }
            float ts = .35f; while (ts < 1) { ts = Mathf.MoveTowards(ts, 1, Time.unscaledDeltaTime * 1.2f); Time.timeScale = ts; yield return null; }
            t = 0; while (t < 2.6f) { t += Time.unscaledDeltaTime; yield return null; }
        }
    }
}
