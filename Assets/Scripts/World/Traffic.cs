using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// Street traffic and sky traffic. Ground cars are full physics vehicles (<see cref="TrafficCar"/>) following lane
    /// waypoints that this class generates node to node (left-hand driving, curved turns through junctions). Flying
    /// spinners cruise sky lanes. A pool of real headlight spots follows the cars nearest the camera.
    /// </summary>
    public class Traffic : MonoBehaviour
    {
        public static Traffic I;
        class Spinner { public Transform t; public Vector3 dir; public float speed; }
        public readonly List<TrafficCar> cars = new(); readonly List<Spinner> spinners = new(); readonly List<Light> pool = new();
        City city; Rng r; float poolT;
        const float Lane = 2.0f;
        static readonly Color[] Paints = { new(.5f, .49f, .46f), new(.05f, .055f, .06f), new(.12f, .14f, .2f), new(.3f, .05f, .05f), new(.38f, .36f, .3f), new(.45f, .3f, .05f), new(.06f, .16f, .16f), new(.2f, .06f, .26f) };

        public static Traffic Create(City c, int count, int sky) { var go = new GameObject("Traffic"); I = go.AddComponent<Traffic>(); I.Build(c, count, sky); return I; }

        struct Kind { public string file, root, wheel; public Vector3 half; public float wheelZf, wheelZr, track, radius; }

        void Build(City c, int count, int sky)
        {
            city = c; r = new Rng(77);
            var kinds = new List<Kind>
            {
                new() { file = "traffic", root = "Veh_0", half = new(.9f, .65f, 2.25f), wheelZf = 1.45f, wheelZr = -1.4f, track = .78f, radius = .32f },
                new() { file = "traffic", root = "Veh_1", half = new(.98f, 1f, 2.3f), wheelZf = 1.5f, wheelZr = -1.45f, track = .8f, radius = .33f },
                new() { file = "traffic", root = "Veh_2", half = new(.97f, 1f, 2.2f), wheelZf = 1.4f, wheelZr = -1.4f, track = .8f, radius = .34f },
                new() { file = "traffic", root = "Veh_3", half = new(.8f, .72f, 1.52f), wheelZf = .95f, wheelZr = -.95f, track = .65f, radius = .3f },
            };
            if (Resources.Load<TextAsset>("Models/kei") != null) { var k = new Kind { file = "kei", root = "Veh_kei", wheel = "KeiWheel", half = new(.85f, .95f, 1.6f), wheelZf = .75f, wheelZr = -1.35f, track = .72f, radius = .3f }; kinds.Add(k); kinds.Add(k); kinds.Add(k); }
            // rebuilt fleet (hand-built bodies, baked liveries) replaces the old blockout cars
            bool kei3 = Resources.Load<TextAsset>("Models/kei3") != null, cab3 = Resources.Load<TextAsset>("Models/cab3") != null;
            if (kei3 || cab3) kinds.Clear();
            if (kei3) { var k = new Kind { file = "kei3", root = "Veh_kei", wheel = "KeiWheel", half = new(.75f, .95f, 1.76f), wheelZf = 1.02f, wheelZr = -1.02f, track = .64f, radius = .30f }; kinds.Add(k); kinds.Add(k); kinds.Add(k); }
            if (cab3) { var k = new Kind { file = "cab3", root = "Cab", wheel = "Wheel", half = new(1.04f, .55f, 2.86f), wheelZf = 1.70f, wheelZr = -1.65f, track = .88f, radius = .40f }; kinds.Add(k); kinds.Add(k); }
            if (Resources.Load<TextAsset>("Models/hy_kei_lo") != null)
            {
                kinds.Clear();
                var k = new Kind { file = "hy_kei_lo", root = "Body", wheel = null, half = new(.9f, 1.0f, 1.7f), wheelZf = 1.01f, wheelZr = -1.08f, track = .64f, radius = .33f }; kinds.Add(k); kinds.Add(k); kinds.Add(k);
                var hc = new Kind { file = "hy_taxi_lo", root = "Body", wheel = null, half = new(.95f, .6f, 2.3f), wheelZf = 1.51f, wheelZr = -1.43f, track = .80f, radius = .36f }; kinds.Add(hc); kinds.Add(hc);
            }
            for (int n = 0; n < count; n++) Spawn(kinds[r.Range(0, kinds.Count)]);
            var sn = Nsm.Get("traffic");
            for (int k = 0; k < sky; k++)
            {
                var go = sn.Spawn("Spinner", transform);
                Mats.TintNamed(go, "Paint", Paints[r.Range(0, Paints.Length)].linear);
                var dir = r.Pick(Vector3.forward, Vector3.back, Vector3.right, Vector3.left);
                float alt = r.Pick(28f, 40f, 55f, 75f, 100f);
                float lane = r.Range(0, Mathf.Max(c.nx, c.nz) + 1) * City.P + (dir.x + dir.z > 0 ? -3 : 3);
                var p = dir.x != 0 ? new Vector3(r.Range(0, c.SizeX), alt, lane) : new Vector3(lane, alt, r.Range(0, c.SizeZ));
                go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir));
                var lg = new GameObject("Glow"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0, -.3f, 0);
                var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); l.type = LightType.Point; l.color = new Color(1f, .6f, .25f); l.lightUnit = LightUnit.Lumen; l.intensity = 1600; l.range = 14;
                lg.GetComponent<HDAdditionalLightData>().fadeDistance = 300;
                spinners.Add(new Spinner { t = go.transform, dir = dir, speed = r.Range(16f, 30f) });
            }
            for (int k = 0; k < 10; k++)
            {
                var lg = new GameObject("CarLight"); lg.transform.SetParent(transform, false);
                var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Spot); l.type = LightType.Spot; l.spotAngle = 60; l.innerSpotAngle = 20; l.color = new Color(1, .9f, .75f); l.lightUnit = LightUnit.Lumen; l.intensity = 1800; l.range = 40; l.shadows = LightShadows.None;
                var hd = lg.GetComponent<HDAdditionalLightData>(); hd.volumetricDimmer = 1.2f; hd.fadeDistance = 200;
                pool.Add(l);
            }
        }

        void Spawn(Kind k)
        {
            var root = new GameObject(k.root); root.transform.SetParent(transform, false); root.layer = 9;
            var model = Nsm.Get(k.file).Spawn(k.root, root.transform);
            var paint = Paints[r.Range(0, Paints.Length)].linear;
            Mats.TintNamed(model, "Paint", paint); Mats.TintNamed(model, "KeiWhite", Color.Lerp(paint, new Color(.5f, .48f, .44f), .5f));
            if (k.file == "cab3" || k.file == "hy_taxi_lo")
            {
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("ArchCover_")) t.gameObject.SetActive(false);
                string bn = k.file == "cab3" ? "T3_Body" : "HY_taxi";
                var pick = r.Range(0, 3); var alt = pick == 0 ? null : Mats.Model(k.file, pick == 1 ? bn + "_v1" : bn + "_v2");
                if (alt != null && alt.name.StartsWith(bn))
                    foreach (var rr in model.GetComponentsInChildren<Renderer>(true))
                    {
                        var sm = rr.sharedMaterials; bool ch = false;
                        for (int q = 0; q < sm.Length; q++) if (sm[q] != null && sm[q].name == bn) { sm[q] = alt; ch = true; }
                        if (ch) rr.sharedMaterials = sm;
                    }
            }
            var centres = new[] { new Vector3(-k.track, k.radius, k.wheelZf), new Vector3(k.track, k.radius, k.wheelZf), new Vector3(-k.track, k.radius, k.wheelZr), new Vector3(k.track, k.radius, k.wheelZr) };
            var rb = root.AddComponent<Rigidbody>();
            var h = k.half; float mass = k.root == "Veh_2" ? 2200 : k.root == "Veh_3" ? 800 : 1150;
            Vehicle.SetupBody(rb, mass, new Vector3(0, .5f, 0), new Vector3(mass * (4 * h.y * h.y + 4 * h.z * h.z) / 12, mass * (4 * h.x * h.x + 4 * h.z * h.z) / 12, mass * (4 * h.x * h.x + 4 * h.y * h.y) / 12 * 1.4f));
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, h.y + .32f, 0); bc.size = new Vector3(h.x * 2, h.y * 2 - .3f, h.z * 2);
            bc.sharedMaterial = new PhysicsMaterial("Car") { dynamicFriction = .3f, staticFriction = .35f, bounciness = .1f };
            var veh = new Vehicle(rb, centres, k.radius + .32f) { radius = k.radius, rest = .38f, spring = mass * 30, damperBump = mass * 2.6f, damperRebound = mass * 3.6f, antiRoll = mass * 5, engine = mass * 5.5f, topSpeed = 22, brake = mass * 11, grip = 1.0f, downforce = .5f };
            if (k.wheel != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var pv = new GameObject("W" + i).transform; pv.SetParent(model.transform, false); pv.localPosition = centres[i];
                    var w = Nsm.Get(k.file).Spawn(k.wheel, pv); if (centres[i].x > 0) w.transform.localScale = new Vector3(-1, 1, 1);
                    veh.wheels[i].visual = pv;
                }
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 9;
            var tc = root.AddComponent<TrafficCar>(); tc.Init(this, veh); tc.cruise = r.Range(9f, 14f); tc.halfExtents = h;
            cars.Add(tc); Respawn(tc, true);
            root.AddComponent<WheelVisuals>().veh = veh;
        }

        public void Respawn(TrafficCar c, bool initial = false)
        {
            var cam = Camera.main != null ? Camera.main.transform.position : Vector3.one * -999;
            for (int tries = 0; tries < 20; tries++)
            {
                bool alongZ = r.Chance(.5f);
                if (alongZ) { c.ai = r.Range(0, city.nx + 1); c.aj = r.Range(0, city.nz); c.bi = c.ai; c.bj = c.aj + 1; }
                else { c.ai = r.Range(0, city.nx); c.aj = r.Range(0, city.nz + 1); c.bi = c.ai + 1; c.bj = c.aj; }
                if (r.Chance(.5f)) { (c.ai, c.bi) = (c.bi, c.ai); (c.aj, c.bj) = (c.bj, c.aj); }
                var A = city.Node(c.ai, c.aj); var B = city.Node(c.bi, c.bj); var d = (B - A).normalized;
                var p = A + d * r.Range(City.Road + 8, City.P - City.Road - 12) + Left(d) * Lane;
                if (!initial && (p - cam).magnitude < 70) continue;
                if (Physics.CheckBox(p + Vector3.up * 1, new Vector3(1, .8f, 2.6f), Quaternion.LookRotation(d), 1 << 8 | 1 << 9)) continue;
                c.rb.position = p + Vector3.up * .05f; c.rb.rotation = Quaternion.LookRotation(d); c.transform.SetPositionAndRotation(c.rb.position, c.rb.rotation);
                c.rb.linearVelocity = d * c.cruise * .6f; c.rb.angularVelocity = Vector3.zero; c.stunned = 0;
                c.path.Clear(); c.path.Add(B - d * (City.Road + 1.5f) + Left(d) * Lane);
                return;
            }
        }

        static Vector3 Left(Vector3 d) => new Vector3(-d.z, 0, d.x);

        /// <summary>Append the next turn and edge to a car's waypoint list.</summary>
        public void Extend(TrafficCar c)
        {
            var opts = new List<(int, int)>(); int[] di = { 1, -1, 0, 0 }, dj = { 0, 0, 1, -1 };
            for (int k = 0; k < 4; k++)
            {
                int ni = c.bi + di[k], nj = c.bj + dj[k];
                if (ni < 0 || nj < 0 || ni > city.nx || nj > city.nz || (ni == c.ai && nj == c.aj)) continue;
                opts.Add((ni, nj));
            }
            if (opts.Count == 0) opts.Add((c.ai, c.aj));
            var (ci, cj) = opts[r.Range(0, opts.Count)];
            var A = city.Node(c.ai, c.aj); var B = city.Node(c.bi, c.bj); var C = city.Node(ci, cj);
            var d1 = (B - A).normalized; var d2 = (C - B).normalized; float e = City.Road + 1.5f;
            var p0 = B - d1 * e + Left(d1) * Lane; var p1 = B + d2 * e + Left(d2) * Lane;
            var pc = Vector3.Dot(d1, d2) > .9f ? (p0 + p1) / 2 : new Vector3(Mathf.Abs(d1.x) > .5f ? p1.x : p0.x, 0, Mathf.Abs(d1.z) > .5f ? p1.z : p0.z);
            for (int s = 1; s <= 4; s++) { float t = s / 4f; c.path.Add(Vector3.Lerp(Vector3.Lerp(p0, pc, t), Vector3.Lerp(pc, p1, t), t)); }
            var exit = C - d2 * e + Left(d2) * Lane;
            c.path.Add(Vector3.Lerp(p1, exit, .5f)); c.path.Add(exit);
            c.ai = c.bi; c.aj = c.bj; c.bi = ci; c.bj = cj;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var s in spinners)
            {
                var p = s.t.position + s.dir * s.speed * dt;
                if (p.x < -300) p.x += city.SizeX + 600; if (p.x > city.SizeX + 300) p.x -= city.SizeX + 600;
                if (p.z < -300) p.z += city.SizeZ + 600; if (p.z > city.SizeZ + 300) p.z -= city.SizeZ + 600;
                s.t.position = p;
            }
            poolT -= dt; if (poolT > 0) return; poolT = .2f;
            var cam = Camera.main; if (cam == null) return; var cp = cam.transform.position;
            cars.Sort((a, b) => (a.transform.position - cp).sqrMagnitude.CompareTo((b.transform.position - cp).sqrMagnitude));
            for (int k = 0; k < pool.Count; k++)
            {
                if (k >= cars.Count) { pool[k].enabled = false; continue; }
                pool[k].enabled = true; pool[k].transform.SetParent(cars[k].transform, false);
                pool[k].transform.localPosition = new Vector3(0, .75f, cars[k].halfExtents.z + .1f); pool[k].transform.localRotation = Quaternion.Euler(8, 0, 0);
            }
        }
    }

    public class WheelVisuals : MonoBehaviour
    {
        public Vehicle veh;
        void LateUpdate()
        {
            if (veh == null) return; veh.UpdateVisuals();
            for (int i = 0; i < veh.wheels.Length; i++) { var w = veh.wheels[i]; if (w.visual == null) continue; w.visual.localRotation = Quaternion.Euler(w.spin, w.front ? veh.SteerAngle : 0, 0); }
        }
    }
}
