using System.Collections;
using System.Reflection;
using UnityEngine;
using NightShift;

namespace Reclaim
{
    /// <summary>
    /// RECLAIM: the megacity overhaul for Night Shift. Loaded by the player beside Assembly-CSharp; every time the game
    /// finishes building a district it dresses it: brutalist megastructures (some rising out of city blocks, a ring
    /// beyond the edge), overgrown elevated highways, the street reclaimed by grass, shrubs, debris, barriers,
    /// abandoned cars and puddles, low street mist, and a blue-hour teal/sodium grade with a 2.39:1 letterbox.
    /// -reclaimoff skips all of it (for before/after); -reclaimshots &lt;dir&gt; renders the review stills and quits.
    /// </summary>
    public static class Entry
    {
        public static bool Off;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            var args = System.Environment.GetCommandLineArgs();
            Off = System.Array.IndexOf(args, "-reclaimoff") >= 0;
            Debug.Log("[Reclaim] init, off=" + Off);
            var go = new GameObject("Reclaim"); Object.DontDestroyOnLoad(go); go.AddComponent<Director>(); Tune.Install();
            if (Off) return;
            // denser, taller, greener districts: the Bloom has had decades
            Foliage.Install();
            foreach (var t in City.Themes) { t.vines = Mathf.Max(t.vines * 2f, 2.6f); t.floors *= 1.22f; t.signs *= 1.15f; }
        }
        public static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;
        public static string ArgValue(string a) { var v = System.Environment.GetCommandLineArgs(); for (int i = 0; i < v.Length - 1; i++) if (v[i] == a) return v[i + 1]; return null; }
    }

    public class Director : MonoBehaviour
    {
        public static Director I;
        public City dressed; public bool ready;
        void Awake() { I = this; }
        void Start()
        {
            var dir = Entry.ArgValue("-reclaimshots");
            if (dir != null) gameObject.AddComponent<Shots>().dir = dir;
            if (Entry.Arg("-reclaimdiag")) gameObject.AddComponent<Diag>();
            if (!Entry.Off) gameObject.AddComponent<Life>();
            if (!Entry.Off) Atmos.Create();
        }
        void Update()
        {
            if (Entry.Off) { var c0 = City.I; if (c0 != null && c0.enabled && c0 != dressed) { dressed = c0; ready = true; } return; }
            var c = City.I;
            if (c != null && c.enabled && c != dressed) { dressed = c; ready = false; StartCoroutine(Dress(c)); }
            if (Cab.I != null && !Entry.Arg("-reclaimnoshellfix")) ShellFix.Attach(Cab.I);
            Atmos.Tick();
            if (Input.GetKeyDown(KeyCode.F9)) Atmos.ToggleLetterbox();
            if (Input.GetKeyDown(KeyCode.F8)) Atmos.ToggleGrade();
        }
        IEnumerator Dress(City c)
        {
            float t0 = Time.realtimeSinceStartup;
            yield return null;
            var root = new GameObject("Reclaimed").transform; root.SetParent(c.transform, false);
            int seed = 7919 + c.buildings.Count * 31 + City.Th.key.GetHashCode() % 1000;
            Atmos.Dress(c, root);
            yield return Mega.Build(c, root, new Rng(seed + 1));
            yield return Highway.Build(c, root, new Rng(seed + 2));
            Kerbs.Build(c, root);
            yield return Street.Build(c, root, new Rng(seed + 3));
            yield return Scatter.Build(c, root, new Rng(seed + 4));
            foreach (var mr in root.GetComponentsInChildren<Renderer>(true)) mr.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;   // see City: no RT scene
            ready = true;
            Debug.Log($"[Reclaim] dressed {City.Th.key} in {Time.realtimeSinceStartup - t0:0.0}s");
        }
    }

    /// <summary>Shared building bits: leaf cards from the game's Bloom atlas, oriented boxes, prisms, lights.</summary>
    public static class K
    {
        public static Material M(string n) => Mats.City(n);
        static readonly MethodInfo record = typeof(City).GetMethod("RecordLight", BindingFlags.NonPublic | BindingFlags.Instance);
        public static void Spot(City c, Vector3 p, Vector3 dir, Color col, float reach, float lumens, float angle)
        { try { record.Invoke(c, new object[] { p, dir, col, reach, lumens, angle }); } catch { } }

        public static Vector2 LeafUV(int tile, float u, float v) { int tx = tile % 2, ty = 1 - tile / 2; return new Vector2((tx + u) * .5f, (ty + v) * .5f); }
        /// <summary>Bottom-centred upright card.</summary>
        public static void Card(MeshBuilder mb, Material m, Vector3 p, Vector3 right, Vector3 up, float w, float h, int tile)
        {
            var a = p - right * (w * .5f); var b = p + right * (w * .5f);
            mb.Quad(m, a, b, b + up * h, a + up * h, LeafUV(tile, 0, 0), LeafUV(tile, 1, 0), LeafUV(tile, 1, 1), LeafUV(tile, 0, 1));
        }
        /// <summary>Centred card facing n.</summary>
        public static void Leaf(MeshBuilder mb, Material m, Vector3 p, Vector3 n, float s, int tile, Rng r)
        {
            var right = Vector3.Cross(Vector3.up, n); if (right.sqrMagnitude < 1e-3f) right = Vector3.right; right.Normalize();
            var u = Vector3.Cross(n, right).normalized; float a = r.Range(0f, 6.283f);
            var rr = right * Mathf.Cos(a) + u * Mathf.Sin(a); var uu = Vector3.Cross(n, rr); float h = s * .5f;
            mb.Quad(m, p - rr * h - uu * h, p + rr * h - uu * h, p + rr * h + uu * h, p - rr * h + uu * h, LeafUV(tile, 0, 0), LeafUV(tile, 1, 0), LeafUV(tile, 1, 1), LeafUV(tile, 0, 1));
        }
        /// <summary>A grass tuft: three crossed blade cards.</summary>
        public static void Tuft(MeshBuilder mb, Material m, Vector3 p, float h, Rng r)
        {
            float a0 = r.Range(0f, 180f);
            for (int k = 0; k < 3; k++)
            {
                var dir = Quaternion.Euler(0, a0 + k * 60, 0) * Vector3.right;
                var up = (Vector3.up + new Vector3(r.Range(-.3f, .3f), 0, r.Range(-.3f, .3f))).normalized;
                Card(mb, m, p - Vector3.up * .04f, dir, up, h * r.Range(.9f, 1.5f), h * r.Range(.75f, 1.1f), 1);
            }
        }
        /// <summary>A shrub or tree crown: a squashed ball of foliage cards.</summary>
        public static void Bush(MeshBuilder mb, Material m, Vector3 c, float size, Rng r, int n, float squash = .7f)
        {
            for (int k = 0; k < n; k++)
            {
                var o = Random3(r); o.y *= squash; var p = c + o * size * .5f;
                var nrm = (o + Random3(r) * .6f).normalized; if (nrm.sqrMagnitude < .01f) nrm = Vector3.up;
                Leaf(mb, m, p, nrm, size * r.Range(.35f, .6f), r.Chance(.75f) ? 2 : 0, r);
            }
        }
        public static Vector3 Random3(Rng r) { Vector3 v; int g = 0; do v = new Vector3(r.Range(-1f, 1f), r.Range(-1f, 1f), r.Range(-1f, 1f)); while (v.sqrMagnitude > 1 && ++g < 8); return v; }

        /// <summary>Oriented box (world-scale UVs per face).</summary>
        public static void OBox(MeshBuilder mb, Material m, Vector3 c, Quaternion q, Vector3 size)
        {
            var x = q * Vector3.right * (size.x * .5f); var y = q * Vector3.up * (size.y * .5f); var z = q * Vector3.forward * (size.z * .5f);
            Vector3 P(int sx, int sy, int sz) => c + x * sx + y * sy + z * sz;
            mb.QuadW(m, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));     // +z
            mb.QuadW(m, P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1)); // -z
            mb.QuadW(m, P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1));     // +x
            mb.QuadW(m, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1)); // -x
            mb.QuadW(m, P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1));     // +y
        }
        /// <summary>Vertical prism (n sides) from y0 to y1.</summary>
        public static void Prism(MeshBuilder mb, Material m, Vector3 c, float radius, float y0, float y1, int sides, bool cap = true)
        {
            for (int s = 0; s < sides; s++)
            {
                float a0 = s * Mathf.PI * 2 / sides, a1 = (s + 1) * Mathf.PI * 2 / sides;
                var p0 = c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radius; var p1 = c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius;
                mb.QuadW(m, new Vector3(p1.x, y0, p1.z), new Vector3(p0.x, y0, p0.z), new Vector3(p0.x, y1, p0.z), new Vector3(p1.x, y1, p1.z), s * radius, y0);
                if (cap) { var cc = new Vector3(c.x, y1, c.z); mb.Quad(m, new Vector3(p1.x, y1, p1.z), new Vector3(p0.x, y1, p0.z), cc, cc, Vector2.zero, Vector2.right, Vector2.one, Vector2.one); }
            }
        }
        public static void Collider(Transform parent, Vector3 lo, Vector3 hi, string name = "Solid")
        {
            var go = new GameObject(name); go.layer = 10; go.transform.SetParent(parent, false);
            var bc = go.AddComponent<BoxCollider>(); bc.center = (lo + hi) * .5f; bc.size = hi - lo;
        }
        /// <summary>Bake when a builder grows big, so meshes stay cullable and under the 32-bit budget.</summary>
        public static void Flush(MeshBuilder mb, string name, Transform root, bool shadows = true, int at = 0)
        {
            if (mb.VertexCount > at && mb.VertexCount > 0) { var g = mb.Bake(name, root, shadows); g.layer = 10; mb.Clear(); }
        }
    }
}
