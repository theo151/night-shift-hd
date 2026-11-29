using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    /// <summary>
    /// Accumulates geometry per material and bakes it into one mesh with a submesh per material, so a whole building
    /// (modules, balconies, AC units, signs) costs one renderer. Mirrored transforms flip winding automatically.
    /// </summary>
    public class MeshBuilder
    {
        class Part { public List<int> idx = new(); }
        readonly List<Vector3> P = new(); readonly List<Vector3> N = new(); readonly List<Vector2> U = new();
        readonly Dictionary<Material, Part> parts = new(); readonly List<Material> order = new();
        public int VertexCount => P.Count;

        Part Get(Material m) { if (!parts.TryGetValue(m, out var p)) { p = new Part(); parts[m] = p; order.Add(m); } return p; }

        static readonly List<Vector3> tv = new(), tn = new(); static readonly List<Vector2> tu = new(); static readonly List<int> ti = new();

        /// <summary>Add a mesh with per-submesh materials. uvRemap (optional) transforms the UVs of a given submesh.</summary>
        public void Add(Mesh mesh, Material[] mats, Matrix4x4 m, System.Func<int, Vector2, Vector2> uvRemap = null)
        {
            mesh.GetVertices(tv); mesh.GetNormals(tn); mesh.GetUVs(0, tu);
            bool flip = m.determinant < 0; var nm = m.inverse.transpose;
            for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
            {
                if (mats[s] == null) continue;
                var part = Get(mats[s]); mesh.GetTriangles(ti, s);
                var map = new Dictionary<int, int>();
                for (int k = 0; k < ti.Count; k += 3)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        int src = ti[k + (flip ? 2 - c : c)];
                        if (!map.TryGetValue(src, out int dst))
                        {
                            dst = P.Count; map[src] = dst;
                            P.Add(m.MultiplyPoint3x4(tv[src])); N.Add(nm.MultiplyVector(tn[src]).normalized);
                            var uv = tu.Count > src ? tu[src] : Vector2.zero; U.Add(uvRemap != null ? uvRemap(s, uv) : uv);
                        }
                        part.idx.Add(dst);
                    }
                }
            }
        }

        /// <summary>Quad with corners given counter-clockwise as seen from its front (bottom-left, bottom-right, top-right, top-left).</summary>
        public void Quad(Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            var part = Get(mat); int o = P.Count; var n = Vector3.Cross(c - a, b - a).normalized;
            P.Add(a); P.Add(b); P.Add(c); P.Add(d); N.Add(n); N.Add(n); N.Add(n); N.Add(n); U.Add(ua); U.Add(ub); U.Add(uc); U.Add(ud);
            part.idx.Add(o); part.idx.Add(o + 2); part.idx.Add(o + 1); part.idx.Add(o); part.idx.Add(o + 3); part.idx.Add(o + 2);
        }
        /// <summary>World-scale UV quad (u along a→b, v along a→d, metres).</summary>
        public void QuadW(Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0 = 0, float v0 = 0)
        {
            float w = Vector3.Distance(a, b), h = Vector3.Distance(a, d);
            Quad(mat, a, b, c, d, new Vector2(u0, v0), new Vector2(u0 + w, v0), new Vector2(u0 + w, v0 + h), new Vector2(u0, v0 + h));
        }
        /// <summary>Axis-aligned box with world-scale UVs; skip faces by flag (1 -x, 2 +x, 4 -y, 8 +y, 16 -z, 32 +z).</summary>
        public void Box(Material mat, Vector3 lo, Vector3 hi, int skip = 0)
        {
            Vector3 a = lo, b = hi;
            if ((skip & 32) == 0) QuadW(mat, new Vector3(b.x, a.y, b.z), new Vector3(a.x, a.y, b.z), new Vector3(a.x, b.y, b.z), new Vector3(b.x, b.y, b.z), b.x + b.z, a.y); // +z face, seen from +z
            if ((skip & 16) == 0) QuadW(mat, new Vector3(a.x, a.y, a.z), new Vector3(b.x, a.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(a.x, b.y, a.z), a.x + a.z, a.y);
            if ((skip & 2) == 0) QuadW(mat, new Vector3(b.x, a.y, a.z), new Vector3(b.x, a.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, b.y, a.z), a.z + b.x, a.y);
            if ((skip & 1) == 0) QuadW(mat, new Vector3(a.x, a.y, b.z), new Vector3(a.x, a.y, a.z), new Vector3(a.x, b.y, a.z), new Vector3(a.x, b.y, b.z), b.z + a.x, a.y);
            if ((skip & 8) == 0) QuadW(mat, new Vector3(a.x, b.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z), a.x, a.z);
            if ((skip & 4) == 0) QuadW(mat, new Vector3(a.x, a.y, b.z), new Vector3(b.x, a.y, b.z), new Vector3(b.x, a.y, a.z), new Vector3(a.x, a.y, a.z), a.x, a.z);
        }
        /// <summary>Thin tube (cable) along a polyline.</summary>
        public void Tube(Material mat, IList<Vector3> pts, float r, int sides = 5)
        {
            var part = Get(mat); int baseI = P.Count;
            for (int i = 0; i < pts.Count; i++)
            {
                var t = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                var nrm = Vector3.Cross(t, Vector3.up); if (nrm.sqrMagnitude < 1e-4f) nrm = Vector3.right; nrm.Normalize(); var bi = Vector3.Cross(nrm, t);
                for (int s = 0; s < sides; s++) { float a = s * Mathf.PI * 2 / sides; var d = nrm * Mathf.Cos(a) + bi * Mathf.Sin(a); P.Add(pts[i] + d * r); N.Add(d); U.Add(new Vector2(s / (float)sides, i)); }
            }
            for (int i = 0; i < pts.Count - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = baseI + i * sides + s, b = baseI + i * sides + (s + 1) % sides, c = a + sides, d = b + sides;
                    part.idx.Add(a); part.idx.Add(c); part.idx.Add(b); part.idx.Add(b); part.idx.Add(c); part.idx.Add(d);
                }
        }

        public GameObject Bake(string name, Transform parent, bool shadows = true)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            if (P.Count == 0) return go;
            var mesh = new Mesh { name = name, indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(P); mesh.SetNormals(N); mesh.SetUVs(0, U); mesh.subMeshCount = order.Count;
            for (int s = 0; s < order.Count; s++) mesh.SetTriangles(parts[order[s]].idx, s, false);
            mesh.RecalculateBounds(); mesh.RecalculateTangents(); mesh.UploadMeshData(true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = order.ToArray();
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
        public void Clear() { P.Clear(); N.Clear(); U.Clear(); parts.Clear(); order.Clear(); }
    }
}
