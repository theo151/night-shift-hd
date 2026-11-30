using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// Corp drones. Heat stars call them in (one per star, up to four). They track the cab from above with a red
    /// searchlight, then dip low and charge a zap; ram one while it's low for a takedown. Lose them by breaking line
    /// of sight and keeping your distance long enough.
    /// </summary>
    public class Drones : MonoBehaviour
    {
        public static Drones I;
        readonly List<Drone> live = new(); float spawnCool;
        public int Hunting { get { int n = 0; foreach (var d in live) if (d.hunting) n++; return n; } }
        public static Drones Create() { var go = new GameObject("Drones"); I = go.AddComponent<Drones>(); return I; }
        public void Clear() { foreach (var d in live) if (d != null) Destroy(d.gameObject); live.Clear(); }
        public void LoseAll() { foreach (var d in live) d.Lose(); }
        public void Shockwave(Vector3 p, float radius) { foreach (var d in live.ToArray()) if (d != null && Vector3.Distance(d.transform.position, p) < radius) d.Down(); }
        public void Remove(Drone d) => live.Remove(d);

        void Update()
        {
            var R = Run.I; if (R == null || !R.driving || R.boss) return;
            int want = Mathf.Min(4, R.HeatLevel) + (R.Has("owl") ? 1 : 0);
            if (live.Count < want && (spawnCool -= Time.deltaTime) < 0)
            {
                spawnCool = 4;
                var p = R.car.transform.position + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * 60 + Vector3.up * 30;
                live.Add(Drone.Make(transform, p));
                if (live.Count == 1) Hud.I.Banner("DRONES", "Corp security has your plates. Ram them while they dip low.");
            }
        }
    }

    public class Drone : MonoBehaviour
    {
        public bool hunting = true; float charge, lost, bob; Vector3 vel; Light spot; Rigidbody rb; bool low;
        static Material Mt(string n) => Mats.City(n);
        public static Drone Make(Transform parent, Vector3 p)
        {
            var go = new GameObject("Drone"); go.transform.SetParent(parent, false); go.transform.position = p; go.layer = 13;
            var mb = new MeshBuilder(); var dark = Mt("Frame"); var red = Mt("Aircraft"); var metal = Mt("Metal");
            mb.Box(dark, new Vector3(-.7f, -.18f, -.5f), new Vector3(.7f, .18f, .5f));
            mb.Box(metal, new Vector3(-.35f, .18f, -.3f), new Vector3(.35f, .34f, .3f));
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
            {
                var c = new Vector3(sx * 1.05f, .05f, sz * .8f);
                mb.Box(dark, c - new Vector3(.45f, .03f, .45f), c + new Vector3(.45f, .03f, .45f));
                mb.Box(red, c + new Vector3(-.06f, -.1f, -.06f), c + new Vector3(.06f, -.04f, .06f));
            }
            mb.Box(red, new Vector3(-.5f, -.22f, -.52f), new Vector3(.5f, -.16f, -.48f));
            mb.Bake("Body", go.transform, false);
            var d = go.AddComponent<Drone>();
            var col = go.AddComponent<SphereCollider>(); col.radius = 1.2f;
            d.rb = go.AddComponent<Rigidbody>(); d.rb.isKinematic = true;
            var lg = new GameObject("Search"); lg.transform.SetParent(go.transform, false); lg.transform.localRotation = Quaternion.Euler(90, 0, 0);
            d.spot = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Spot); d.spot.type = LightType.Spot; d.spot.spotAngle = 34; d.spot.innerSpotAngle = 12;
            d.spot.lightUnit = LightUnit.Lumen; d.spot.intensity = 9000; d.spot.range = 60; d.spot.color = new Color(1f, .2f, .18f);
            lg.GetComponent<HDAdditionalLightData>().volumetricDimmer = 1.2f;
            return d;
        }
        public void Lose() { hunting = false; lost = 0; charge = 0; }
        public void Down()
        {
            Events.Takedown(); Hud.I.Pop("TAKEDOWN", 260);
            Drones.I.Remove(this); Destroy(gameObject);
        }
        void Update()
        {
            var R = Run.I; if (R == null || R.car == null) return;
            float dt = Time.deltaTime; var cp = R.car.transform.position; var p = transform.position;
            bob += dt;
            if (!hunting)
            {
                vel = Vector3.Lerp(vel, (p - cp).normalized * 18 + Vector3.up * 6, dt); transform.position += vel * dt;
                spot.color = new Color(.4f, .6f, 1f);
                if ((lost += dt) > 6) { Drones.I.Remove(this); Destroy(gameObject); }
                return;
            }
            spot.color = low ? new Color(1f, .9f, .3f) : new Color(1f, .2f, .18f);
            float dist = Vector3.Distance(new Vector3(cp.x, 0, cp.z), new Vector3(p.x, 0, p.z));
            charge += dt * (dist < 16 ? 1 : -.5f) * Mods.Stats.droneCharge; charge = Mathf.Max(0, charge);
            low = charge > 1.2f;
            float h = low ? 2.6f : 9 + Mathf.Sin(bob * 1.3f);
            var target = cp + R.car.rb.linearVelocity * .6f + Vector3.up * h;
            vel = Vector3.Lerp(vel, (target - p) * 1.8f, dt * 2.2f); vel = Vector3.ClampMagnitude(vel, 46);
            transform.position = p + vel * dt;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(vel.x, 0, vel.z).sqrMagnitude > .1f ? new Vector3(vel.x, 0, vel.z) : transform.forward) * Quaternion.Euler(Mathf.Clamp(vel.magnitude, 0, 20), 0, 0), dt * 4);
            spot.transform.LookAt(cp);
            if (charge > 2.5f) { charge = 0; Sfx.Play("hit", 1, 1.6f); R.Damage(1, "zap"); Hud.I.Banner("ZAPPED", "Ram the drones while they dip low."); }
            // rammed while low?
            if (low && Vector3.Distance(cp + Vector3.up, transform.position) < 2.8f && R.car.Speed > 8) Down();
            else if (Mods.Has("wrecking") && Vector3.Distance(cp + Vector3.up, transform.position) < 2.4f) Down();
            // breaking contact: far and out of sight for a while
            if (dist > 70) { lost += dt * Mods.Stats.lose * (Save.D.CrewOn("kiki") ? 1.25f : 1); if (lost > 5) { Lose(); Hud.I.Pop("LOST THEM", 0); } } else lost = 0;
        }
    }
}
