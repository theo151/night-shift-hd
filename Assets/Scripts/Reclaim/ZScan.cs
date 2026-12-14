using System.Collections.Generic;
using UnityEngine;
namespace Reclaim
{
    /// <summary>Finds coincident, overlapping triangles across the scene: the geometry that z-fights.</summary>
    public static class ZScan
    {
        struct Tri { public int r; public float u0, v0, u1, v1, area; }
        public static void Run()
        {
            var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var names = new List<string>(); var planes = new Dictionary<(int, int, int, int), List<Tri>>();
            long tris = 0;
            foreach (var mr in rs)
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var m = mf.sharedMesh; var v = m.vertices; var ix = m.triangles; var M = mr.transform.localToWorldMatrix;
                int id = names.Count; string mat = mr.sharedMaterial ? mr.sharedMaterial.name : "?";
                names.Add(PathOf(mr.transform) + " [" + mat + "]");
                for (int i = 0; i < ix.Length; i += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(v[ix[i]]), b = M.MultiplyPoint3x4(v[ix[i + 1]]), c = M.MultiplyPoint3x4(v[ix[i + 2]]);
                    var n = Vector3.Cross(b - a, c - a); float ar = n.magnitude * .5f; if (ar < .25f) continue; n /= (2 * ar);
                    if (n.x < 0 || (n.x == 0 && (n.y < 0 || (n.y == 0 && n.z < 0)))) n = -n; // both facings share a plane
                    float d = Vector3.Dot(n, a);
                    var key = (Mathf.RoundToInt(n.x * 200), Mathf.RoundToInt(n.y * 200), Mathf.RoundToInt(n.z * 200), Mathf.RoundToInt(d * 50));
                    Vector3 t = Mathf.Abs(n.y) < .9f ? Vector3.Cross(Vector3.up, n).normalized : Vector3.right; Vector3 s = Vector3.Cross(n, t);
                    float ua = Vector3.Dot(a, t), ub = Vector3.Dot(b, t), uc = Vector3.Dot(c, t), va = Vector3.Dot(a, s), vb = Vector3.Dot(b, s), vc = Vector3.Dot(c, s);
                    if (!planes.TryGetValue(key, out var list)) planes[key] = list = new List<Tri>();
                    list.Add(new Tri { r = id, u0 = Mathf.Min(ua, Mathf.Min(ub, uc)), u1 = Mathf.Max(ua, Mathf.Max(ub, uc)), v0 = Mathf.Min(va, Mathf.Min(vb, vc)), v1 = Mathf.Max(va, Mathf.Max(vb, vc)), area = ar });
                    tris++;
                }
            }
            var pairs = new Dictionary<(int, int), float>(); var where = new Dictionary<(int, int), string>();
            foreach (var kv in planes)
            {
                var L = kv.Value; if (L.Count < 2 || L.Count > 4000) continue;
                for (int i = 0; i < L.Count; i++) for (int j = i + 1; j < L.Count; j++)
                {
                    var A = L[i]; var B = L[j];
                    float ou = Mathf.Min(A.u1, B.u1) - Mathf.Max(A.u0, B.u0), ov = Mathf.Min(A.v1, B.v1) - Mathf.Max(A.v0, B.v0);
                    if (ou < .3f || ov < .3f) continue;
                    float o = ou * ov * .5f; if (o < .2f) continue;
                    var k = A.r < B.r ? (A.r, B.r) : (B.r, A.r);
                    pairs.TryGetValue(k, out float acc); pairs[k] = acc + o;
                    if (!where.ContainsKey(k)) where[k] = $"n=({kv.Key.Item1 / 200f:0.00},{kv.Key.Item2 / 200f:0.00},{kv.Key.Item3 / 200f:0.00}) d={kv.Key.Item4 / 50f:0.0} u={A.u0:0}..{A.u1:0} v={A.v0:0}..{A.v1:0}";
                }
            }
            var top = new List<KeyValuePair<(int, int), float>>(pairs); top.Sort((x, y) => y.Value.CompareTo(x.Value));
            Debug.Log($"[ZScan] {names.Count} meshes, {tris} tris, {planes.Count} planes, {pairs.Count} coincident pairs");
            for (int i = 0; i < Mathf.Min(60, top.Count); i++)
                Debug.Log($"[ZScan] {top[i].Value:0} m2  {names[top[i].Key.Item1]}  <>  {names[top[i].Key.Item2]}  @ {where[top[i].Key]}");
        }
        static string PathOf(Transform t) => t.parent ? t.parent.name + "/" + t.name : t.name;
    }
}
