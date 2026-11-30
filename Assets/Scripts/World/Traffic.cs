using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// Ground traffic on the street grid (left-hand driving, curved turns through junctions, queueing behind the car
    /// ahead and stopping for the cab) and flying spinners on sky lanes. Cars are kinematic bodies, so the cab can hit
    /// them. A pool of real headlight spots follows the nearest cars.
    /// </summary>
    public class Traffic : MonoBehaviour
    {
        public static Traffic I;
        class Car { public Transform t; public Rigidbody rb; public int ai, aj, bi, bj; public float s, speed, want; public bool turning; public Vector3 p0, p1, pc; public float tt, tlen; public int ci, cj; }
        class Spinner { public Transform t; public Vector3 dir; public float speed; }
        readonly List<Car> cars = new(); readonly List<Spinner> spinners = new();
        readonly List<Light> pool = new();
        City city; Rng r; Nsm nsm; float poolT;
        const float Lane = 2.0f;
        static readonly Color[] Paints = { new(.02f, .02f, .025f), new(.45f, .46f, .47f), new(.05f, .08f, .16f), new(.22f, .03f, .05f), new(.09f, .09f, .1f), new(.55f, .36f, .05f), new(.03f, .14f, .14f), new(.7f, .7f, .68f), new(.3f, .04f, .22f) };

        public static Traffic Create(City c, int count, int sky) { var go = new GameObject("Traffic"); I = go.AddComponent<Traffic>(); I.Build(c, count, sky); return I; }

        void Build(City c, int count, int sky)
        {
            city = c; r = new Rng(77); nsm = Nsm.Get("traffic");
            string[] kinds = { "Veh_0", "Veh_0", "Veh_1", "Veh_2", "Veh_3", "Veh_3" };
            for (int k = 0; k < count; k++)
            {
                var go = nsm.Spawn(kinds[r.Range(0, kinds.Length)], transform); go.layer = 9;
                foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 9;
                Mats.TintNamed(go, "Paint", Paints[r.Range(0, Paints.Length)].linear);
                var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
                var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, .9f, 0); bc.size = new Vector3(1.8f, 1.6f, 4.4f);
                var car = new Car { t = go.transform, rb = rb, want = r.Range(9f, 14f) };
                bool alongZ = r.Chance(.5f);
                if (alongZ) { car.ai = r.Range(0, c.nx + 1); car.aj = r.Range(0, c.nz); car.bi = car.ai; car.bj = car.aj + 1; }
                else { car.ai = r.Range(0, c.nx); car.aj = r.Range(0, c.nz + 1); car.bi = car.ai + 1; car.bj = car.aj; }
                if (r.Chance(.5f)) { (car.ai, car.bi) = (car.bi, car.ai); (car.aj, car.bj) = (car.bj, car.aj); }
                car.s = r.Range(City.Road + 2, City.P - City.Road - 2); car.speed = car.want;
                cars.Add(car); Place(car);
            }
            var sn = nsm;
            for (int k = 0; k < sky; k++)
            {
                var go = sn.Spawn("Spinner", transform);
                Mats.TintNamed(go, "Paint", Paints[r.Range(0, Paints.Length)].linear);
                var dir = r.Pick(Vector3.forward, Vector3.back, Vector3.right, Vector3.left);
                float alt = r.Pick(34f, 48f, 62f, 80f, 100f);
                float lane = r.Range(0, Mathf.Max(c.nx, c.nz) + 1) * City.P + (dir.x + dir.z > 0 ? -3 : 3);
                var p = dir.x != 0 ? new Vector3(r.Range(0, c.SizeX), alt, lane) : new Vector3(lane, alt, r.Range(0, c.SizeZ));
                go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir));
                var lg = new GameObject("Glow"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0, -.3f, 0);
                var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); l.type = LightType.Point; l.color = new Color(.4f, .7f, 1f); l.lightUnit = LightUnit.Lumen; l.intensity = 1600; l.range = 14;
                lg.GetComponent<HDAdditionalLightData>().fadeDistance = 300;
                spinners.Add(new Spinner { t = go.transform, dir = dir, speed = r.Range(16f, 30f) });
            }
            for (int k = 0; k < 10; k++)
            {
                var lg = new GameObject("CarLight"); lg.transform.SetParent(transform, false);
                var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Spot); l.type = LightType.Spot; l.spotAngle = 60; l.innerSpotAngle = 20; l.color = new Color(1, .93f, .82f); l.lightUnit = LightUnit.Lumen; l.intensity = 1800; l.range = 40; l.shadows = LightShadows.None;
                var hd = lg.GetComponent<HDAdditionalLightData>(); hd.volumetricDimmer = 1.2f; hd.fadeDistance = 200;
                pool.Add(l);
            }
        }

        Vector3 NodeP(int i, int j) => city.Node(i, j);
        static Vector3 Left(Vector3 d) => new Vector3(-d.z, 0, d.x);

        void Place(Car c)
        {
            if (c.turning)
            {
                float t = c.tt / c.tlen; var a = Vector3.Lerp(c.p0, c.pc, t); var b = Vector3.Lerp(c.pc, c.p1, t); var p = Vector3.Lerp(a, b, t);
                var dir = (b - a); if (dir.sqrMagnitude < 1e-4f) dir = c.p1 - c.p0;
                c.rb.MovePosition(p); c.rb.MoveRotation(Quaternion.LookRotation(dir.normalized, Vector3.up));
                return;
            }
            var A = NodeP(c.ai, c.aj); var B = NodeP(c.bi, c.bj); var d = (B - A).normalized;
            var pos = A + d * c.s + Left(d) * Lane;
            if (Time.inFixedTimeStep) { c.rb.MovePosition(pos); c.rb.MoveRotation(Quaternion.LookRotation(d, Vector3.up)); }
            else c.t.SetPositionAndRotation(pos, Quaternion.LookRotation(d, Vector3.up));
        }

        void StartTurn(Car c)
        {
            // pick the next node: anything but straight back, inside the grid
            var opts = new List<(int, int)>();
            int[] di = { 1, -1, 0, 0 }, dj = { 0, 0, 1, -1 };
            for (int k = 0; k < 4; k++)
            {
                int ni = c.bi + di[k], nj = c.bj + dj[k];
                if (ni < 0 || nj < 0 || ni > city.nx || nj > city.nz) continue;
                if (ni == c.ai && nj == c.aj) continue;
                opts.Add((ni, nj));
            }
            if (opts.Count == 0) opts.Add((c.ai, c.aj));
            var (ci, cj) = opts[r.Range(0, opts.Count)];
            var A = NodeP(c.ai, c.aj); var B = NodeP(c.bi, c.bj); var C = NodeP(ci, cj);
            var d1 = (B - A).normalized; var d2 = (C - B).normalized;
            float e = City.Road + 1.5f;
            c.p0 = B - d1 * e + Left(d1) * Lane; c.p1 = B + d2 * e + Left(d2) * Lane;
            c.pc = (c.p0 + c.p1) / 2;
            if (Vector3.Dot(d1, d2) < .9f) c.pc = new Vector3(Mathf.Abs(d1.x) > .5f ? c.p1.x : c.p0.x, 0, Mathf.Abs(d1.z) > .5f ? c.p1.z : c.p0.z);
            c.tlen = Vector3.Distance(c.p0, c.pc) + Vector3.Distance(c.pc, c.p1); c.tt = 0; c.turning = true; c.ci = ci; c.cj = cj;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            var cab = Cab.I != null ? Cab.I.transform.position : Vector3.one * 1e6f;
            foreach (var c in cars)
            {
                // brake for the cab or the car ahead
                var fwd = c.t.forward; float want = c.want;
                var toCab = cab - c.t.position; float ahead = Vector3.Dot(toCab, fwd);
                if (ahead > 0 && ahead < 11 && Mathf.Abs(Vector3.Dot(toCab, c.t.right)) < 2.2f && Mathf.Abs(toCab.y) < 3) want = 0;
                foreach (var o in cars)
                {
                    if (o == c) continue; var to = o.t.position - c.t.position; float a = Vector3.Dot(to, fwd);
                    if (a > 0 && a < 9 && Mathf.Abs(Vector3.Dot(to, c.t.right)) < 1.6f) { want = Mathf.Min(want, o.speed * .8f); if (a < 6) want = 0; }
                }
                c.speed = Mathf.MoveTowards(c.speed, want, dt * (want < c.speed ? 14 : 4));
                if (c.turning)
                {
                    c.tt += c.speed * .7f * dt;
                    if (c.tt >= c.tlen) { c.turning = false; c.ai = c.bi; c.aj = c.bj; c.bi = c.ci; c.bj = c.cj; c.s = City.Road + 1.5f; }
                }
                else
                {
                    c.s += c.speed * dt;
                    if (c.s >= City.P - City.Road - 1.5f) StartTurn(c);
                }
                Place(c);
            }
            foreach (var s in spinners)
            {
                var p = s.t.position + s.dir * s.speed * dt;
                if (p.x < -300) p.x += city.SizeX + 600; if (p.x > city.SizeX + 300) p.x -= city.SizeX + 600;
                if (p.z < -300) p.z += city.SizeZ + 600; if (p.z > city.SizeZ + 300) p.z -= city.SizeZ + 600;
                s.t.position = p + Vector3.up * Mathf.Sin(Time.time * .7f + p.x) * .01f;
            }
        }

        void Update()
        {
            poolT -= Time.deltaTime; if (poolT > 0) return; poolT = .2f;
            var cam = Camera.main; if (cam == null) return; var cp = cam.transform.position;
            cars.Sort((a, b) => (a.t.position - cp).sqrMagnitude.CompareTo((b.t.position - cp).sqrMagnitude));
            for (int k = 0; k < pool.Count; k++)
            {
                if (k >= cars.Count) { pool[k].enabled = false; continue; }
                var c = cars[k]; pool[k].enabled = true;
                pool[k].transform.SetParent(c.t, false); pool[k].transform.localPosition = new Vector3(0, .75f, 2.3f); pool[k].transform.localRotation = Quaternion.Euler(8, 0, 0);
            }
        }
    }
}
