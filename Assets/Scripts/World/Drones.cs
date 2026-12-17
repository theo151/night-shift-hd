using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The city's background surveillance: quadcopter drones drifting between rooftops with strobing police lights,
    /// some sweeping the streets with volumetric searchlights. Separate from the Halcyon drones that hunt the cab.
    /// </summary>
    public class AmbientDrones : MonoBehaviour
    {
        class D { public Transform t, spot; public GameObject red, blue; public Light strobe; public Vector3 a, b; public float s, speed, phase, alt; public TrafficCar chase; public float chaseT; }
        public static AmbientDrones I; float chaseClock = 8;
        readonly List<D> ds = new();
        public static AmbientDrones Create(City c, int n, int withSpot)
        {
            var go = new GameObject("AmbientDrones"); go.transform.SetParent(c.transform, false); var ad = go.AddComponent<AmbientDrones>(); I = ad;
            var r = new Rng(404);
            for (int k = 0; k < n; k++)
            {
                var d = new D { alt = r.Range(16f, 46f), speed = r.Range(4f, 9f), phase = r.Range(0, 6.28f) };
                d.t = Body(go.transform, out d.red, out d.blue).transform; d.t.localScale = Vector3.one * 1.6f;
                Mats.Emit(d.red.GetComponent<MeshRenderer>(), 0, new Color(1, .05f, .08f) * 700); Mats.Emit(d.blue.GetComponent<MeshRenderer>(), 0, new Color(.1f, .3f, 1f) * 700);
                if (k < 10) { var lg = new GameObject("Strobe"); lg.transform.SetParent(d.t, false); lg.transform.localPosition = Vector3.up * .4f; d.strobe = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); d.strobe.type = LightType.Point; d.strobe.range = 16; d.strobe.lightUnit = LightUnit.Lumen; d.strobe.intensity = 1600; d.strobe.shadows = LightShadows.None; lg.GetComponent<HDAdditionalLightData>().affectsVolumetric = false; }
                d.a = new Vector3(r.Range(0, c.SizeX), d.alt, r.Range(0, c.SizeZ)); d.b = new Vector3(r.Range(0, c.SizeX), d.alt, r.Range(0, c.SizeZ));
                if (k < withSpot)
                {
                    var sg = new GameObject("Searchlight"); sg.transform.SetParent(d.t, false); sg.transform.localPosition = new Vector3(0, -.25f, .2f);
                    var l = sg.AddComponent<Light>(); sg.AddHDLight(LightType.Spot); l.type = LightType.Spot; l.spotAngle = 16; l.innerSpotAngle = 6; l.color = new Color(.85f, .93f, 1f);
                    l.lightUnit = LightUnit.Lumen; l.intensity = 30000; l.range = 80; l.shadows = LightShadows.None;
                    var hd = sg.GetComponent<HDAdditionalLightData>(); hd.volumetricDimmer = 2.5f; hd.fadeDistance = 500; hd.volumetricFadeDistance = 350;
                    d.spot = sg.transform;
                }
                ad.ds.Add(d);
            }
            return ad;
        }
        static GameObject Body(Transform parent, out GameObject red, out GameObject blue)
        {
            var mb = new MeshBuilder(); var shell = Mats.City("Fascia"); var metal = Mats.City("Metal");
            mb.Box(shell, new Vector3(-.32f, -.12f, -.42f), new Vector3(.32f, .12f, .42f));
            mb.Box(metal, new Vector3(-.2f, -.22f, -.2f), new Vector3(.2f, -.12f, .25f));
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -.7f : .7f, z = i < 2 ? -.6f : .6f;
                mb.Box(metal, new Vector3(Mathf.Min(0, x) * .95f, -.03f, z * .9f - .03f), new Vector3(Mathf.Max(0, x) * .95f, .03f, z * .9f + .03f));
                mb.Box(metal, new Vector3(x - .04f, -.06f, z - .04f), new Vector3(x + .04f, .1f, z + .04f));
                mb.Box(Mats.City("Dark"), new Vector3(x - .28f, .1f, z - .28f), new Vector3(x + .28f, .115f, z + .28f));   // rotor disc (blur)
            }
            mb.Box(Mats.City("LampCool"), new Vector3(-.1f, -.05f, .42f), new Vector3(.1f, .03f, .44f));
            var go = mb.Bake("Drone", parent, false); go.layer = 13;
            var rm = new MeshBuilder(); rm.Box(Mats.City("SigRed"), new Vector3(-.34f, .12f, -.1f), new Vector3(-.1f, .18f, .1f)); red = rm.Bake("Red", go.transform, false);
            var bm = new MeshBuilder(); bm.Box(Mats.City("LampCool"), new Vector3(.1f, .12f, -.1f), new Vector3(.34f, .18f, .1f)); blue = bm.Bake("Blue", go.transform, false);
            return go;
        }
        /// <summary>A patrol drone within range with a clear line to the point.</summary>
        public bool Sees(Vector3 p, float range)
        {
            foreach (var d in ds)
            {
                var to = p + Vector3.up - d.t.position; if (to.magnitude > range) continue;
                if (!Physics.Raycast(d.t.position, to.normalized, to.magnitude - 1.5f, 1 << 10 | 1 << 0, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        /// <summary>Every so often a patrol drone picks a car to pull over: the car floors it, the drone drops in behind with its strobes going.</summary>
        void Chases(float dt)
        {
            chaseClock -= dt;
            if (chaseClock <= 0 && Traffic.I != null && Traffic.I.cars.Count > 0)
            {
                chaseClock = Random.Range(14f, 26f);
                var cam = Camera.main ? Camera.main.transform.position : Vector3.zero;
                TrafficCar pick = null; float best = 1e9f;
                for (int i = 0; i < 12; i++) { var c = Traffic.I.cars[Random.Range(0, Traffic.I.cars.Count)]; if (!c) continue; float dd = (c.transform.position - cam).sqrMagnitude; if (dd > 40 * 40 && dd < 160 * 160 && dd < best) { best = dd; pick = c; } }
                D free = null; float fd = 1e9f;
                if (pick) foreach (var d in ds) if (d.chase == null) { float dd = (d.t.position - pick.transform.position).sqrMagnitude; if (dd < fd) { fd = dd; free = d; } }
                if (pick && free != null) { free.chase = pick; free.chaseT = Random.Range(18f, 30f); pick.cruise = 27; pick.speeder = true; }
            }
            foreach (var d in ds)
            {
                if (d.chase == null) continue;
                d.chaseT -= dt;
                if (d.chaseT <= 0 || !d.chase) { if (d.chase) { d.chase.cruise = 12; d.chase.speeder = false; } d.chase = null; d.a = d.t.position; d.s = 0; continue; }
                var cp = d.chase.transform.position; var f = d.chase.transform.forward;
                var want = cp - f * 7 + Vector3.up * 7;
                d.t.position = Vector3.Lerp(d.t.position, want, 1 - Mathf.Exp(-2.2f * dt));
                d.t.rotation = Quaternion.Slerp(d.t.rotation, Quaternion.LookRotation(cp - d.t.position) * Quaternion.Euler(-10, 0, 0), 1 - Mathf.Exp(-4 * dt));
                if (d.spot) d.spot.rotation = Quaternion.LookRotation(cp - d.spot.position);
            }
        }

        void Update()
        {
            float t = Time.time;
            Chases(Time.deltaTime);
            foreach (var d in ds)
            {
                if (d.chase != null)
                {
                    bool fast = Mathf.Repeat(t * 6 + d.phase, 1) < .5f; if (d.red.activeSelf != fast) d.red.SetActive(fast); if (d.blue.activeSelf == fast) d.blue.SetActive(!fast);
                    if (d.strobe) { d.strobe.enabled = true; d.strobe.color = fast ? new Color(1, .08f, .1f) : new Color(.15f, .35f, 1f); }
                    continue;
                }
                d.s += d.speed * Time.deltaTime / Mathf.Max(1, Vector3.Distance(d.a, d.b));
                if (d.s >= 1) { d.s = 0; d.a = d.b; var c = City.I; d.b = new Vector3(Random.Range(0, c.SizeX), d.alt + Random.Range(-6f, 6f), Random.Range(0, c.SizeZ)); }
                var p = Vector3.Lerp(d.a, d.b, Mathf.SmoothStep(0, 1, d.s)) + new Vector3(0, Mathf.Sin(t * 1.3f + d.phase) * .4f, 0);
                var dir = d.b - d.a; dir.y = 0; var rot = dir.sqrMagnitude > .1f ? Quaternion.LookRotation(dir) * Quaternion.Euler(8, 0, Mathf.Sin(t + d.phase) * 4) : d.t.rotation;
                d.t.SetPositionAndRotation(p, rot);
                bool on = Mathf.Repeat(t * 2.2f + d.phase, 1) < .5f; if (d.red.activeSelf != on) d.red.SetActive(on); if (d.blue.activeSelf == on) d.blue.SetActive(!on);
                // a soft beacon pulse instead of a hard 8 Hz strobe: hard on/off flashes mirrored in every wet street were
                // the brightest flicker in the game
                if (d.strobe) { d.strobe.enabled = true; float pulse = .5f + .5f * Mathf.Sin((t * .9f + d.phase) * Mathf.PI * 2); d.strobe.intensity = 1600 * pulse * pulse; d.strobe.color = new Color(.15f, .35f, 1f); }
                if (d.spot != null) d.spot.localRotation = Quaternion.Euler(62 + Mathf.Sin(t * .5f + d.phase) * 18, Mathf.Sin(t * .37f + d.phase * 2) * 60, 0);
            }
        }
    }
}
