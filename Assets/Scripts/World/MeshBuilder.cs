using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    /// <summary>
    /// Accumulates geometry per material and bakes it into one mesh with a submesh per material, so a whole building
    /// (modules, balconies, AC units, signs) costs one renderer. Mirrored transforms flip winding automatically.
    /// </summary>
    public partial class MeshBuilder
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
        /// <summary>Edge bevel width for boxes (0 = sharp). Chamfered edges catch a line of light, so nothing reads as a raw cube.</summary>
        public static float Bevel = .035f;
        // 24 shared vertices per box. Each corner has one vertex on each of its three adjoining faces.
        static readonly int[][] boxTopology=MakeTopology();
        static int[][] MakeTopology(){
            var indices=new int[4][];
            for(int mode=0;mode<4;mode++){
                var list=new List<int>();
                Vector3 V(int id){
                    int c=id/3;var pt=new Vector3((c&1)==0?-1:1,(c&2)==0?-1:1,(c&4)==0?-1:1);
                    pt[id%3]*=1.25f;return pt;
                }
                void Tri(int a,int b,int c){
                    if(Vector3.Dot(Vector3.Cross(V(b)-V(a),V(c)-V(a)),V(a))<0)(b,c)=(c,b);
                    list.Add(a);list.Add(b);list.Add(c);
                }
                void Quad(int a,int b,int c,int d){Tri(a,b,c);Tri(a,c,d);}
                for(int axis=0;axis<3;axis++){
                    int u=(axis+1)%3,v=(axis+2)%3,du=1<<u,dv=1<<v;
                    for(int side=0;side<2;side++){
                        if(axis==1 && (mode&(1<<side))!=0)continue;
                        int a=side<<axis;
                        Quad(a*3+axis,(a+du)*3+axis,(a+du+dv)*3+axis,(a+dv)*3+axis);
                    }
                    for(int a=0;a<8;a++)if((a&(1<<axis))==0){
                        int b=a+(1<<axis);
                        Quad(a*3+u,a*3+v,b*3+v,b*3+u);
                    }
                }
                for(int a=0;a<24;a+=3)Tri(a,a+1,a+2);
                indices[mode]=list.ToArray();
            }
            return indices;
        }
        public void Box(Material mat, Vector3 lo, Vector3 hi, int skip = 0)
        {
            Vector3 a = lo, b = hi; var sz = hi - lo; float mn = Mathf.Min(sz.x, Mathf.Min(sz.y, sz.z));
            float bv = Mathf.Min(Bevel, mn * .2f);
            if (bv > .002f && (skip & (1 | 2 | 16 | 32)) == 0)
            {
                int first=P.Count;
                for(int k=0;k<8;k++){
                    float x=(k&1)==0?a.x:b.x,y=(k&2)==0?a.y:b.y,z=(k&4)==0?a.z:b.z;
                    int sx=(k&1)==0?-1:1,sy=(k&2)==0?-1:1,sz0=(k&4)==0?-1:1;
                    float ix=x-sx*bv,iy=y-sy*bv,iz=z-sz0*bv;
                    P.Add(new(x,iy,iz));N.Add(new(sx,0,0));U.Add(new(iz,iy));
                    P.Add(new(ix,y,iz));N.Add(new(0,sy,0));U.Add(new(ix,iz));
                    P.Add(new(ix,iy,z));N.Add(new(0,0,sz0));U.Add(new(ix,iy));
                }
                var target=Get(mat).idx;
                foreach(int index in boxTopology[(skip>>2)&3])target.Add(first+index);
                return;
            }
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
                    part.idx.Add(a); part.idx.Add(b); part.idx.Add(c); part.idx.Add(b); part.idx.Add(d); part.idx.Add(c);
                }
        }

#if UNITY_EDITOR
        /// <summary>Editor diagnostics (the z-fight scan) need the CPU copy of baked meshes.</summary>
        public static bool KeepReadable;
#else
        const bool KeepReadable = false;
#endif
        public GameObject Bake(string name, Transform parent, bool shadows = true, bool readable = false)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            if (P.Count == 0) return go;
            var mesh = new Mesh { name = name, indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            // Only the district that baked this mesh owns its lifetime. Imported prefab meshes are shared.
            if (parent && parent.GetComponentInParent<City>(true) is City city) city.OwnBakedMesh(mesh);
            mesh.SetVertices(P); mesh.SetNormals(N); mesh.SetUVs(0, U); mesh.subMeshCount = order.Count;
            for (int s = 0; s < order.Count; s++) mesh.SetTriangles(parts[order[s]].idx, s, false);
            mesh.RecalculateBounds(); if(name!="Bloom" && name!="Signs" && name!="Cables" && name!="Lanterns")mesh.RecalculateTangents(); mesh.UploadMeshData(!readable && !KeepReadable);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = order.ToArray();
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
        public void Clear() { P.Clear(); N.Clear(); U.Clear(); parts.Clear(); order.Clear(); }
    }
}
