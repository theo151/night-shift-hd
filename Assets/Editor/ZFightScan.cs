using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Editor-only: lists surfaces that lie in (nearly) the same plane and overlap, i.e. the geometry that z-fights.
    /// Arm it before pressing Play so baked meshes keep their CPU copy, start a shift, then run the scan.
    /// The report goes to Temp/zfight.txt in the project.
    /// </summary>
    public static class ZFightScan
    {
        [MenuItem("Night Shift/Diagnostics/Arm z-fight scan (before Play)")]
        static void Arm() { SessionState.SetBool("ns.zscan", true); MeshBuilder.KeepReadable = true; Debug.Log("Z-fight scan armed: baked meshes stay readable for the next shift."); }
        [InitializeOnLoadMethod] static void Restore() { MeshBuilder.KeepReadable = SessionState.GetBool("ns.zscan", false); }
        [MenuItem("Night Shift/Diagnostics/Disarm z-fight scan")]
        static void Disarm() { SessionState.SetBool("ns.zscan", false); MeshBuilder.KeepReadable = false; }

        struct Tri { public int r, i0, i1, i2; public string mat; public float d, u0, v0, u1, v1, area; public Vector2 p, q, w; public Vector3 at; }

        [MenuItem("Night Shift/Diagnostics/Run z-fight scan")]
        static void Scan()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Start a shift first."); return; }
            const float tol = .006f;   // same-facing surfaces closer than this fight in the depth buffer; further apart they don't
            var names = new List<string>(); var planes = new Dictionary<(int, int, int, int), List<Tri>>();
            int skipped = 0;
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var m = mf.sharedMesh; if (!m.isReadable) { skipped++; continue; }
                var v = m.vertices; var M = mr.transform.localToWorldMatrix; var mats = mr.sharedMaterials;
                int id = names.Count; names.Add(Path(mr.transform));
                for (int sm = 0; sm < m.subMeshCount; sm++)
                {
                    var ix = m.GetTriangles(sm); string mat = sm < mats.Length && mats[sm] ? mats[sm].name : "?";
                    for (int i = 0; i < ix.Length; i += 3)
                    {
                        Vector3 a = M.MultiplyPoint3x4(v[ix[i]]), b = M.MultiplyPoint3x4(v[ix[i + 1]]), c = M.MultiplyPoint3x4(v[ix[i + 2]]);
                        var n = Vector3.Cross(b - a, c - a); float ar = n.magnitude * .5f; if (ar < .04f) continue; n /= 2 * ar;
                        float d = Vector3.Dot(n, a);
                        var key = (Mathf.RoundToInt(n.x * 100), Mathf.RoundToInt(n.y * 100), Mathf.RoundToInt(n.z * 100), Mathf.FloorToInt(d / tol));
                        Vector3 t = Mathf.Abs(n.y) < .9f ? Vector3.Cross(Vector3.up, n).normalized : Vector3.right, s = Vector3.Cross(n, t);   // facing kept: back-to-back faces never both show
                        float ua = Vector3.Dot(a, t), ub = Vector3.Dot(b, t), uc = Vector3.Dot(c, t), va = Vector3.Dot(a, s), vb = Vector3.Dot(b, s), vc = Vector3.Dot(c, s);
                        if (!planes.TryGetValue(key, out var list)) planes[key] = list = new List<Tri>();
                        list.Add(new Tri { r = id, i0 = ix[i], i1 = ix[i + 1], i2 = ix[i + 2], mat = mat, d = d, at = (a + b + c) / 3, area = ar, p = new Vector2(ua, va), q = new Vector2(ub, vb), w = new Vector2(uc, vc),
                            u0 = Mathf.Min(ua, Mathf.Min(ub, uc)), u1 = Mathf.Max(ua, Mathf.Max(ub, uc)), v0 = Mathf.Min(va, Mathf.Min(vb, vc)), v1 = Mathf.Max(va, Mathf.Max(vb, vc)) });
                    }
                }
            }
            var area = new Dictionary<string, float>(); var where = new Dictionary<string, string>(); var count = new Dictionary<string, int>();
            void Compare(List<Tri> A, List<Tri> B, bool same)
            {
                if (A.Count * (long)B.Count > 6_000_000) return;
                for (int i = 0; i < A.Count; i++) for (int j = same ? i + 1 : 0; j < B.Count; j++)
                {
                    var x = A[i]; var y = B[j]; float gap = Mathf.Abs(x.d - y.d); if (gap > tol) continue;
                    float ou = Mathf.Min(x.u1, y.u1) - Mathf.Max(x.u0, y.u0), ov = Mathf.Min(x.v1, y.v1) - Mathf.Max(x.v0, y.v0);
                    if (ou < .12f || ov < .12f) continue;
                    if (x.r == y.r && Shared(x, y) >= 2) continue;   // neighbours in one mesh (the two halves of a quad)
                    if (!Overlap(x, y)) continue;   // bounding boxes meet, triangles don't (a wall's frame around its window hole)
                    string k = string.CompareOrdinal(names[x.r] + x.mat, names[y.r] + y.mat) < 0
                        ? $"{names[x.r]} [{x.mat}]  <>  {names[y.r]} [{y.mat}]" : $"{names[y.r]} [{y.mat}]  <>  {names[x.r]} [{x.mat}]";
                    area.TryGetValue(k, out float acc); area[k] = acc + Mathf.Min(x.area, y.area); count.TryGetValue(k, out int nn); count[k] = nn + 1;
                    if (!where.ContainsKey(k)) where[k] = $"gap {gap * 100:0.0} cm at ({x.at.x:0.0}, {x.at.y:0.0}, {x.at.z:0.0})";
                }
            }
            foreach (var kv in planes)
            {
                Compare(kv.Value, kv.Value, true);
                var nk = (kv.Key.Item1, kv.Key.Item2, kv.Key.Item3, kv.Key.Item4 + 1);
                if (planes.TryGetValue(nk, out var next)) Compare(kv.Value, next, false);
            }
            var top = new List<string>(area.Keys); top.Sort((a, b) => area[b].CompareTo(area[a]));
            var sb = new StringBuilder();
            sb.AppendLine($"meshes {names.Count}, unreadable skipped {skipped}, planes {planes.Count}, pairs {top.Count}");
            for (int i = 0; i < Mathf.Min(150, top.Count); i++) sb.AppendLine($"{area[top[i]],8:0.0} m2  {count[top[i]],6}x  {top[i]}  ({where[top[i]]})");
            System.IO.Directory.CreateDirectory("Temp"); System.IO.File.WriteAllText("Temp/zfight.txt", sb.ToString());
            Debug.Log("Z-fight scan written to Temp/zfight.txt (" + top.Count + " pairs)");
        }
        // separating-axis test on the two triangles in their shared plane, needing 4 cm of real overlap
        static bool Overlap(Tri a, Tri b)
        {
            var A = new[] { a.p, a.q, a.w }; var B = new[] { b.p, b.q, b.w };
            foreach (var T in new[] { A, B })
                for (int e = 0; e < 3; e++)
                {
                    var ed = T[(e + 1) % 3] - T[e]; var n = new Vector2(-ed.y, ed.x); float len = n.magnitude; if (len < 1e-5f) continue; n /= len;
                    float a0 = float.MaxValue, a1 = float.MinValue, b0 = float.MaxValue, b1 = float.MinValue;
                    foreach (var v in A) { float t = Vector2.Dot(v, n); a0 = Mathf.Min(a0, t); a1 = Mathf.Max(a1, t); }
                    foreach (var v in B) { float t = Vector2.Dot(v, n); b0 = Mathf.Min(b0, t); b1 = Mathf.Max(b1, t); }
                    if (Mathf.Min(a1, b1) - Mathf.Max(a0, b0) < .04f) return false;
                }
            return true;
        }
        static int Shared(Tri a, Tri b) { int n = 0; foreach (int p in new[] { a.i0, a.i1, a.i2 }) if (p == b.i0 || p == b.i1 || p == b.i2) n++; return n; }
        static string Path(Transform t) { var p = t.name; for (int k = 0; k < 2 && t.parent; k++) { t = t.parent; p = t.name + "/" + p; } return p; }
    }
}
