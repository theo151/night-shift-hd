using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NightShift;

namespace Reclaim
{
    /// <summary>
    /// Scanned set dressing (Quixel Megascans prefabs from Resources/Megascans): scanned foliage along
    /// building bases, leafy weeds where walls meet the pavement, rubble piles, trash bags, dustbins and concrete
    /// barriers. Grouped per block and shown within ~230 m of the camera so it costs nothing far away.
    /// </summary>
    public class Scatter : MonoBehaviour
    {
        const float P = City.P, Road = City.Road, Walk = City.Walk, Kerb = City.Kerb, Show = 230;
        static readonly Dictionary<string, GameObject[]> sets = new();
        readonly List<(Transform t, Bounds b)> groups = new(); Vector3 lastEye = Vector3.one * 1e6f;

        static GameObject[] Set(string prefix)
        {
            if (sets.TryGetValue(prefix, out var s)) return s;
            var all = new List<GameObject>();
            foreach (var g in Resources.LoadAll<GameObject>("Megascans")) if (g.name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)) all.Add(g);
            return sets[prefix] = all.ToArray();
        }
        public static bool Available => Set("Curbside_Weeds").Length > 0;

        public static IEnumerator Build(City c, Transform parent, Rng r)
        {
            var host = new GameObject("Scanned").AddComponent<Scatter>(); host.transform.SetParent(parent, false);
            var weeds = Concat(Set("Curbside_Weeds"), Set("Leafy_Weeds"));
            var rubble = Concat(Set("Urban_Ruin_Rubble"), Set("Asphalt_Debris"));
            var trash = Concat(Set("Trash_Bag"), Set("Urban_Trash")); var barrier = Set("Concrete_Barrier");
            var wallKit = Concat(Set("Industrial_AbandonedFactory_Box"), Concat(Set("Industrial_AbandonedFactory_Panel"), Concat(Set("Industrial_AbandonedFactory_Switch"), Concat(Set("Industrial_AbandonedFactory_Installation"), Set("Industrial_Purification_Plant_Console")))));
            var junk = Concat(Set("Construction_Barrel"), Concat(Set("Industrial_Construction"), Concat(Set("Industrial_Junkyard"), Concat(Set("Industrial_AbandonedFactory_Debris"), Concat(Set("Industrial_Purification_Plant_Pipe"), Concat(Set("Industrial_Purification_Plant_Elbow"), Set("Industrial_Purification_Plant_Valve")))))));
            Debug.Log($"[Reclaim] scanned sets: wall kit {wallKit.Length}, junk {junk.Length}, weeds {weeds.Length}, rubble {rubble.Length}, trash {trash.Length}, barriers {barrier.Length}");
            if (weeds.Length == 0) { Destroy(host.gameObject); yield break; }
            int placed = 0;
            for (int bi = 0; bi < c.nx; bi++) for (int bj = 0; bj < c.nz; bj++)
            {
                var g = new GameObject($"Block {bi},{bj}").transform; g.SetParent(host.transform, false);
                float x0 = bi * P + Road, x1 = (bi + 1) * P - Road, z0 = bj * P + Road, z1 = (bj + 1) * P - Road;
                // four kerb edges: start corner, direction along the kerb, outward normal (toward the road)
                var edges = new[] {
                    (new Vector3(x0, 0, z0), Vector3.right, Vector3.back, x1 - x0), (new Vector3(x1, 0, z1), Vector3.left, Vector3.forward, x1 - x0),
                    (new Vector3(x0, 0, z1), Vector3.back, Vector3.left, z1 - z0), (new Vector3(x1, 0, z0), Vector3.forward, Vector3.right, z1 - z0) };
                foreach (var (a, d, n, len) in edges)
                {
                    float seed = a.x * .013f + a.z * .029f;
                    for (float s = 2.5f; s < len - 2.5f; s += r.Range(1.2f, 3.4f))
                    {
                        var basis = a + d * s;
                        if (City.MarketFront(basis) || c.InDepotDrive(basis, 1.5f)) continue;
                        float dens = Mathf.PerlinNoise(seed + s * .05f, seed * 1.7f);
                        // wall base: the pavement's inner edge
                        var wall = basis - n * (Walk - .25f) + Vector3.up * Kerb;
                        if (dens > .62f && r.Chance(.26f) && s > 6 && s < len - 6)
                        {
                            var plant = Put(g, weeds, wall, r.Range(1.2f, 1.8f), r);
                            var renderers = plant.GetComponentsInChildren<Renderer>();
                            float bottom = float.PositiveInfinity;
                            foreach (var part in renderers) bottom = Mathf.Min(bottom, part.bounds.min.y);
                            if (!float.IsInfinity(bottom)) plant.transform.position += Vector3.up * (Kerb - bottom - .005f);
                            placed++;
                        }
                        if (r.Chance(.035f) && trash.Length > 0) { for (int k = 0; k < r.Range(1, 4); k++) Put(g, trash, wall + d * r.Range(-.9f, .9f) + n * r.Range(0f, .5f), r.Range(.9f, 1.1f), r); placed++; }
                        // utility boxes and consoles bolted to the walls, facing the street; junk left on the pavement
                        if (r.Chance(.03f) && wallKit.Length > 0) { Put(g, wallKit, wall - n * .05f, 1, r, Quaternion.LookRotation(n)); placed++; }
                        bool clearOfCorner = s >= 8 && s <= len - 8;
                        if (r.Chance(.025f) && junk.Length > 0) { var o = Put(g, junk, wall + n * r.Range(.3f, 1.2f) + d * r.Range(-1f, 1f), r.Range(.85f, 1.1f), r); if (clearOfCorner) Solid(o, true); placed++; }
                        if (r.Chance(.012f) && rubble.Length > 0) { Put(g, rubble, basis - n * r.Range(1.2f, 2.4f) + Vector3.up * Kerb, r.Range(.5f, .8f), r); placed++; }
                        if (r.Chance(.008f) && barrier.Length > 0 && clearOfCorner) { var o = Put(g, barrier, basis + n * .9f, 1, r, Quaternion.LookRotation(d)); Solid(o); placed++; }
                    }
                }
                var bb = new Bounds(new Vector3((x0 + x1) / 2, 5, (z0 + z1) / 2), new Vector3(x1 - x0 + 6, 10, z1 - z0 + 6));
                host.groups.Add((g, bb));
                if ((bi * c.nz + bj) % 12 == 0) yield return null;
            }
            Debug.Log("[Reclaim] scanned props placed: " + placed);
            host.lastEye = Vector3.one * 1e6f;
        }
        static GameObject[] Concat(GameObject[] a, GameObject[] b) { var l = new List<GameObject>(a); l.AddRange(b); return l.ToArray(); }
        static GameObject Put(Transform g, GameObject[] set, Vector3 p, float scale, Rng r, Quaternion? rot = null)
        {
            var o = Instantiate(set[r.Range(0, set.Length)], p, rot ?? Quaternion.Euler(0, r.Range(0f, 360f), 0), g);
            o.transform.localScale *= scale; o.layer = 10; return o;
        }
        static void Solid(GameObject o, bool streetJunk = false)
        {
            var rs = o.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
            // Fit in prop space. Rotating a world AABB back onto the prop inflated angled barriers.
            var local = new Bounds();
            bool first = true;
            foreach (var r in rs)
            {
                var m = o.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                var bounds = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    var p = m.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, sign));
                    if (first) { local = new Bounds(p, Vector3.zero); first = false; }
                    else local.Encapsulate(p);
                }
            }
            var bc = o.AddComponent<BoxCollider>();
            bc.center = local.center;
            bc.size = local.size * .85f;
            if (!streetJunk || (!o.name.StartsWith("Construction_Barrel") && !o.name.StartsWith("Industrial_Construction_Sack"))) return;
            o.layer = 12;
            var rb = o.AddComponent<Rigidbody>();
            rb.mass = o.name.StartsWith("Construction_Barrel") ? 24f : 38f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.Sleep();
        }
        void Update()
        {
            var cam = Camera.main; if (cam == null) return; var p = cam.transform.position;
            if ((p - lastEye).sqrMagnitude < 25) return; lastEye = p;
            foreach (var (t, b) in groups) { bool on = b.SqrDistance(p) < Show * Show; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
        }
    }
}
