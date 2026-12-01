using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// People from the block-character kit (chars.nsm, one shared rig, meshes named "kind__part"): walkers circling the
    /// blocks on the sidewalks, idlers loitering at shopfronts, and passengers waving for a cab. Animation is the rig's
    /// own clips (Walk, Idle, Talk, Wave, Lean, Shrug, Knock) sampled onto the bone transforms.
    /// </summary>
    public class Peds : MonoBehaviour
    {
        public static Peds I;
        public class Ped
        {
            public Transform t; public Transform[] bones; public string clip = "Idle"; public float time, rate = 1;
            public Vector3[] path; public int seg; public float s, speed; public bool walker; public string kind;
            public bool down; public float downT; public Rigidbody rb;
        }
        readonly List<Ped> peds = new(); Nsm nsm; Rng r; City city;
        readonly Dictionary<string, GameObject> templates = new(); Transform tplRoot;
        public static readonly string[] Walkers = { "pedA", "pedB", "pedC", "pedD", "pedE", "pedF" };
        public static readonly string[] Passengers = { "kiki", "juno", "fence", "vip", "exec", "monk", "android", "guard", "inspector", "moss", "pedA", "pedC", "pedE" };
        const float Scale = .88f;

        public static Peds Create(City c, int walkers, int idlers) { var go = new GameObject("Peds"); I = go.AddComponent<Peds>(); I.Build(c, walkers, idlers); return I; }

        GameObject Template(string kind)
        {
            if (templates.TryGetValue(kind, out var t)) return t;
            if (tplRoot == null) { var g = new GameObject("[ped templates]"); g.SetActive(false); g.transform.SetParent(transform); tplRoot = g.transform; }
            t = nsm.Spawn("Puppets", tplRoot); t.name = kind;
            var prefix = kind + "__";
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) if (!mf.name.StartsWith(prefix)) DestroyImmediate(mf.gameObject);
            templates[kind] = t; return t;
        }

        public Ped Spawn(string kind, Vector3 pos, Quaternion rot)
        {
            var go = Instantiate(Template(kind), transform); go.name = kind; go.SetActive(true);
            go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = Vector3.one * Scale;
            var map = new Dictionary<string, Transform>(); foreach (var tr in go.GetComponentsInChildren<Transform>(true)) map[tr.name] = tr;
            var clip = nsm.clips["Idle"]; var bones = new Transform[clip.bones.Length];
            for (int i = 0; i < bones.Length; i++) map.TryGetValue(clip.bones[i], out bones[i]);
            var p = new Ped { t = go.transform, bones = bones, kind = kind, time = r.Range(0f, 5f) };
            foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 11;
            foreach (var mr in go.GetComponentsInChildren<Renderer>(true)) mr.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;   // hundreds of moving parts: keep them out of the RT scene
            var cap = go.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0, 1.0f, 0); cap.height = 2.0f; cap.radius = .32f;
            p.rb = go.AddComponent<Rigidbody>(); p.rb.isKinematic = true; p.rb.mass = 75; p.rb.interpolation = RigidbodyInterpolation.Interpolate;
            go.AddComponent<PedBody>().ped = p;
            peds.Add(p); return p;
        }
        public void Remove(Ped p) { peds.Remove(p); if (p.t != null) Destroy(p.t.gameObject); }

        void Build(City c, int walkers, int idlers)
        {
            city = c; r = new Rng(91); nsm = Nsm.Get("chars");
            for (int k = 0; k < walkers; k++)
            {
                int bi = r.Range(0, c.nx), bj = r.Range(0, c.nz);
                float o = City.Road + City.Walk * r.Range(.28f, .82f);   // each walker keeps its own line on the pavement
                float x0 = bi * City.P + o, x1 = (bi + 1) * City.P - o, z0 = bj * City.P + o, z1 = (bj + 1) * City.P - o;
                var path = new[] { new Vector3(x0, City.Kerb, z0), new Vector3(x1, City.Kerb, z0), new Vector3(x1, City.Kerb, z1), new Vector3(x0, City.Kerb, z1) };
                if (r.Chance(.5f)) System.Array.Reverse(path);
                int seg = r.Range(0, 4); float s = r.Range(0f, 1f);
                var a = path[seg]; var b = path[(seg + 1) % 4];
                var ped = Spawn(Walkers[r.Range(0, Walkers.Length)], Vector3.Lerp(a, b, s), Quaternion.LookRotation(b - a));
                ped.walker = true; ped.path = path; ped.seg = seg; ped.s = s * Vector3.Distance(a, b); ped.speed = r.Range(1.1f, 1.6f); ped.clip = "Walk"; ped.rate = ped.speed / 1.35f;
                if (r.Chance(.45f)) Umbrella(ped.t, r.Chance(.5f));
            }
            for (int k = 0; k < idlers; k++)
            {
                if (c.hailSpots.Count == 0) break;
                var hp = c.hailSpots[r.Range(0, c.hailSpots.Count)];
                // step back from the kerb toward the shopfront
                var toward = NearestFacadeDir(hp);
                var pos = hp + toward * r.Range(1.6f, 2.6f) + new Vector3(r.Range(-2f, 2f), 0, r.Range(-2f, 2f)) * .3f;
                var ped = Spawn(Walkers[r.Range(0, Walkers.Length)], pos, Quaternion.LookRotation(-toward + Random.insideUnitSphere * .5f));
                ped.clip = r.Pick("Idle", "Talk", "Lean", "Shrug", "Idle");
                if (r.Chance(.3f)) Umbrella(ped.t, r.Chance(.5f));
            }
        }

        static Mesh umbMesh, rimMesh;
        /// <summary>A Blade Runner umbrella: translucent canopy with a glowing neon rim and shaft, held over the head.</summary>
        void Umbrella(Transform ped, bool pink)
        {
            if (umbMesh == null)
            {
                var mb = new MeshBuilder(); var rb = new MeshBuilder(); var m = Mats.City("Umbrella"); var rm = Mats.City("UmbrellaRim"); int n = 10; float R = .62f;
                for (int k = 0; k < n; k++)
                {
                    float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n;
                    var p0 = new Vector3(Mathf.Cos(a0) * R, -.22f, Mathf.Sin(a0) * R); var p1 = new Vector3(Mathf.Cos(a1) * R, -.22f, Mathf.Sin(a1) * R);
                    mb.Quad(m, p1, p0, Vector3.up * .01f, Vector3.up * .02f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    rb.Tube(rm, new[] { p0, p1 }, .012f, 4);
                }
                rb.Tube(rm, new[] { Vector3.zero, Vector3.down * .85f }, .01f, 4);
                var g1 = mb.Bake("u", null, false); var g2 = rb.Bake("r", null, false); umbMesh = g1.GetComponent<MeshFilter>().sharedMesh; rimMesh = g2.GetComponent<MeshFilter>().sharedMesh; Destroy(g1); Destroy(g2);
            }
            var go = new GameObject("Umbrella"); go.transform.SetParent(ped, false); go.transform.localPosition = new Vector3(.12f, 2.25f, .05f); go.transform.localRotation = Quaternion.Euler(r.Range(-8f, 8f), 0, r.Range(-10f, 4f));
            go.AddComponent<MeshFilter>().sharedMesh = umbMesh; go.AddComponent<MeshRenderer>().sharedMaterial = Mats.City("Umbrella");
            var rim = new GameObject("Rim"); rim.transform.SetParent(go.transform, false); rim.AddComponent<MeshFilter>().sharedMesh = rimMesh; rim.AddComponent<MeshRenderer>().sharedMaterial = Mats.City(pink ? "UmbrellaRimPink" : "UmbrellaRim");
        }

        public static void Knock(Ped p, Vector3 impulse)
        {
            if (p.down) return;
            p.down = true; p.downT = 7f; p.rb.isKinematic = false;
            p.rb.AddForce(impulse + Vector3.up * impulse.magnitude * .35f, ForceMode.Impulse);
            p.rb.AddTorque(Random.onUnitSphere * impulse.magnitude * 1.5f, ForceMode.Impulse);
            Sfx.PlayAt("bump", p.t.position, .5f);
        }

        public Vector3 NearestFacadeDir(Vector3 p)
        {
            // which way is the nearest building line from a sidewalk point
            float lx = Mathf.Repeat(p.x, City.P), lz = Mathf.Repeat(p.z, City.P);
            float dxl = lx, dxr = City.P - lx, dzl = lz, dzr = City.P - lz;
            float m = Mathf.Min(Mathf.Min(dxl, dxr), Mathf.Min(dzl, dzr));
            if (m == dxl) return Vector3.right; if (m == dxr) return Vector3.left; if (m == dzl) return Vector3.forward; return Vector3.back;
        }

        int frame;
        void Update()
        {
            float dt = Time.deltaTime; frame++;
            var cam = Camera.main; var cp = cam != null ? cam.transform.position : Vector3.zero;
            for (int i = 0; i < peds.Count; i++)
            {
                var p = peds[i]; if (p.t == null) continue;
                if (p.down)
                {
                    p.downT -= dt;
                    if (p.downT <= 0) { p.down = false; p.rb.isKinematic = true; var e = p.t.eulerAngles; p.t.rotation = Quaternion.Euler(0, e.y, 0); var q = p.t.position; q.y = p.walker ? City.Kerb : Mathf.Max(q.y, 0); p.t.position = q; if (p.walker) p.t.position = Vector3.Lerp(p.path[p.seg], p.path[(p.seg + 1) % 4], .5f); }
                    continue;
                }
                // keep the crowd where the player is: walkers far from the camera re-enter the pavements of nearby blocks
                var old = p.path;
                if (p.walker && p.rb.isKinematic && (frame + i) % 20 == 0 && cam != null && cp.y < 120 && (p.t.position - cp).sqrMagnitude > 170 * 170)
                {
                    int bi = Mathf.Clamp(Mathf.FloorToInt(cp.x / City.P) + r.Range(-1, 2), 0, city.nx - 1), bj = Mathf.Clamp(Mathf.FloorToInt(cp.z / City.P) + r.Range(-1, 2), 0, city.nz - 1);
                    float o = City.Road + City.Walk * r.Range(.35f, .75f);
                    float x0 = bi * City.P + o, x1 = (bi + 1) * City.P - o, z0 = bj * City.P + o, z1 = (bj + 1) * City.P - o;
                    var np = new[] { new Vector3(x0, City.Kerb, z0), new Vector3(x1, City.Kerb, z0), new Vector3(x1, City.Kerb, z1), new Vector3(x0, City.Kerb, z1) };
                    if (r.Chance(.5f)) System.Array.Reverse(np);
                    p.path = np; p.seg = r.Range(0, 4);
                    var na = np[p.seg]; var nb = np[(p.seg + 1) % 4]; float sl = Vector3.Distance(na, nb);
                    p.s = r.Range(0f, sl); var spot = Vector3.Lerp(na, nb, p.s / sl);
                    if ((spot - cp).sqrMagnitude < 45 * 45) { p.path = old; continue; }   // never appear in view nearby
                    p.speed = r.Range(1.0f, 1.7f); p.rate = p.speed / 1.35f;
                    p.t.position = spot;
                }
                if (p.walker)
                {
                    var a = p.path[p.seg]; var b = p.path[(p.seg + 1) % 4]; float len = Vector3.Distance(a, b);
                    p.s += p.speed * dt;
                    if (p.s >= len) { p.s -= len; p.seg = (p.seg + 1) % 4; a = p.path[p.seg]; b = p.path[(p.seg + 1) % 4]; len = Vector3.Distance(a, b); }
                    p.t.position = Vector3.Lerp(a, b, p.s / len);
                    p.t.rotation = Quaternion.Slerp(p.t.rotation, Quaternion.LookRotation(b - a), dt * 6);
                }
                p.time += dt * p.rate;
                float d2 = (p.t.position - cp).sqrMagnitude;
                if (d2 > 90 * 90 && (frame + i) % 6 != 0) continue;
                if (nsm.clips.TryGetValue(p.clip, out var clip)) Nsm.Sample(clip, p.bones, p.time);
            }
        }
    }
}
