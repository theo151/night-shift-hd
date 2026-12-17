using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    /// <summary>
    /// Reads NSM model files exported from Blender (tools/blender/nsm.py): meshes, a node hierarchy, material names and
    /// rigid-bone animation clips. Files live in Resources/Models/*.bytes. Each root becomes a hidden template that
    /// <see cref="Spawn"/> clones. Materials resolve through <see cref="Mats"/> by "file/material" name.
    /// </summary>
    public class Nsm
    {
        public class MatInfo { public string name; public Color baseLin; public float alpha, metal, rough, coat; public Color emit; public string tex; }
        public class Clip { public string name; public int frames; public float fps; public string[] bones; public float[] data; public float Length => (frames - 1) / fps; }
        class MeshInfo { public string name; public int vc, p, n, uv; public List<(string mat, int off, int ic)> sub = new(); }
        class NodeInfo { public string name; public int parent, mesh; public Vector3 t, s; public Quaternion r; public bool bone; }

        public readonly string file;
        public readonly Dictionary<string, MatInfo> mats = new();
        public readonly Dictionary<string, Clip> clips = new();
        readonly List<MeshInfo> meshInfos = new(); readonly List<NodeInfo> nodes = new(); readonly List<int> roots = new();
        readonly Mesh[] meshes; readonly byte[] blob; readonly int blobOff;
        readonly Dictionary<string, GameObject> templates = new();
        static readonly Dictionary<string, Nsm> cache = new();
        static Transform templateRoot;

        public static Nsm Get(string file)
        {
            if (cache.TryGetValue(file, out var n)) return n;
            var ta = Resources.Load<TextAsset>("Models/" + file);
            if (ta == null) { Debug.LogError("[NightShift] missing model " + file); return null; }
            n = new Nsm(file, ta.bytes); cache[file] = n; return n;
        }

        /// <summary>Parse only the header (used by the editor to create materials).</summary>
        public static object Header(byte[] b, out int blobOffset)
        {
            if (b.Length < 8 || b[0] != 'N' || b[1] != 'S' || b[2] != 'M' || b[3] != '1') throw new Exception("not an NSM file");
            int hl = BitConverter.ToInt32(b, 4); blobOffset = 8 + hl;
            return Json.Parse(Encoding.UTF8.GetString(b, 8, hl));
        }

        public static Dictionary<string, MatInfo> ReadMats(object h)
        {
            var r = new Dictionary<string, MatInfo>();
            foreach (var kv in Json.O(h, "mats"))
            {
                var m = kv.Value; var bc = Json.Fa(m, "base"); var em = Json.Fa(m, "emit");
                r[kv.Key] = new MatInfo
                {
                    name = kv.Key, baseLin = new Color(bc[0], bc[1], bc[2]), alpha = Json.F(m, "alpha", 1), metal = Json.F(m, "metal"), rough = Json.F(m, "rough", .5f),
                    coat = Json.F(m, "coat"), emit = new Color(em[0], em[1], em[2]), tex = Json.S(m, "tex")
                };
            }
            return r;
        }

        Nsm(string file, byte[] b)
        {
            this.file = file; blob = b;
            var h = Header(b, out blobOff);
            foreach (var kv in ReadMats(h)) mats[kv.Key] = kv.Value;
            foreach (var mo in Json.A(h, "meshes"))
            {
                var mi = new MeshInfo { name = Json.S(mo, "name"), vc = Json.I(mo, "vc"), p = Json.I(mo, "p"), n = Json.I(mo, "n"), uv = Json.I(mo, "uv") };
                foreach (var so in Json.A(mo, "sub")) mi.sub.Add((Json.S(so, "mat"), Json.I(so, "off"), Json.I(so, "ic")));
                meshInfos.Add(mi);
            }
            foreach (var no in Json.A(h, "nodes"))
            {
                var t = Json.Fa(no, "t"); var r = Json.Fa(no, "r"); var s = Json.Fa(no, "s");
                nodes.Add(new NodeInfo { name = Json.S(no, "name"), parent = Json.I(no, "parent", -1), mesh = Json.I(no, "mesh", -1), t = new Vector3(t[0], t[1], t[2]), r = new Quaternion(r[0], r[1], r[2], r[3]), s = new Vector3(s[0], s[1], s[2]), bone = Json.Has(no, "bone") });
            }
            foreach (var ro in Json.A(h, "roots")) roots.Add((int)(double)ro);
            foreach (var co in Json.A(h, "clips"))
            {
                var bl = Json.A(co, "bones"); var bones = new string[bl.Count]; for (int i = 0; i < bones.Length; i++) bones[i] = (string)bl[i];
                var c = new Clip { name = Json.S(co, "name"), frames = Json.I(co, "frames"), fps = Json.F(co, "fps", 30), bones = bones };
                c.data = Floats(Json.I(co, "off"), bones.Length * c.frames * 10); clips[c.name] = c;
            }
            meshes = new Mesh[meshInfos.Count];
        }

        float[] Floats(int off, int count) { var f = new float[count]; Buffer.BlockCopy(blob, blobOff + off, f, 0, count * 4); return f; }
        int[] Ints(int off, int count) { var f = new int[count]; Buffer.BlockCopy(blob, blobOff + off, f, 0, count * 4); return f; }

        public Mesh GetMesh(int i, out string[] matNames)
        {
            var mi = meshInfos[i]; matNames = new string[mi.sub.Count];
            for (int k = 0; k < mi.sub.Count; k++) matNames[k] = mi.sub[k].mat;
            if (meshes[i] != null) return meshes[i];
            var P = Floats(mi.p, mi.vc * 3); var N = Floats(mi.n, mi.vc * 3); var U = Floats(mi.uv, mi.vc * 2);
            var pv = new Vector3[mi.vc]; var nv = new Vector3[mi.vc]; var uv = new Vector2[mi.vc];
            for (int v = 0; v < mi.vc; v++) { pv[v] = new Vector3(P[v * 3], P[v * 3 + 1], P[v * 3 + 2]); nv[v] = new Vector3(N[v * 3], N[v * 3 + 1], N[v * 3 + 2]); uv[v] = new Vector2(U[v * 2], U[v * 2 + 1]); }
            var m = new Mesh { name = file + "/" + mi.name };
            if (mi.vc > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(pv); m.SetNormals(nv); m.SetUVs(0, uv); m.subMeshCount = mi.sub.Count;
            // files from exporter v1 stored float offsets (3 × index); detect and repair
            var subs = new int[mi.sub.Count][]; int maxI = 0; bool allMul3 = true;
            for (int k = 0; k < subs.Length; k++) { subs[k] = Ints(mi.sub[k].off, mi.sub[k].ic); foreach (var x in subs[k]) { if (x > maxI) maxI = x; if (x % 3 != 0) allMul3 = false; } }
            bool fix = maxI >= mi.vc && allMul3;
            for (int k = 0; k < subs.Length; k++)
            {
                var ii = subs[k];
                if (fix) for (int q = 0; q < ii.Length; q++) ii[q] /= 3;
                for (int q = 0; q < ii.Length; q++) if (ii[q] >= mi.vc) ii[q] = 0;   // never hand Unity a bad index
            }
            if (file == "buildings") { Layer(subs, matNames, pv, nv); m.SetVertices(pv); }
            for (int k = 0; k < subs.Length; k++) m.SetTriangles(subs[k], k, false);
            m.RecalculateBounds(); m.RecalculateTangents(); m.UploadMeshData(false);
            return meshes[i] = m;
        }
        /// <summary>
        /// The facade modules were modelled with trim, glass, shutters and frames lying exactly in the plane of the wall
        /// behind them, so the two fought in the depth buffer and windows flickered on every building. Lift each layer a
        /// few millimetres off the wall along its own normal, in a fixed order (wall, backing, glass, details, frames).
        /// </summary>
        static void Layer(int[][] subs, string[] mats, Vector3[] pv, Vector3[] nv)
        {
            static float Lift(string m) => m switch { "Wall" => 0, "Dark" => .003f, "Glass" => .005f, "ShopGlass" => .005f, "Frame" => .010f, _ => .008f };
            var lift = new float[pv.Length]; var wall = new bool[pv.Length];
            for (int k = 0; k < subs.Length; k++) { float l = Lift(mats[k]); foreach (int v in subs[k]) { if (l == 0) wall[v] = true; lift[v] = Mathf.Max(lift[v], l); } }
            for (int v = 0; v < pv.Length; v++) if (!wall[v] && lift[v] > 0) pv[v] += nv[v].normalized * lift[v];
        }

        public Mesh MeshByName(string name, out string[] matNames)
        {
            for (int i = 0; i < meshInfos.Count; i++) if (meshInfos[i].name == name) return GetMesh(i, out matNames);
            matNames = null; return null;
        }

        public IEnumerable<string> RootNames() { foreach (var r in roots) yield return nodes[r].name; }

        /// <summary>Clone of a root (built once as an inactive template).</summary>
        public GameObject Spawn(string rootName, Transform parent = null)
        {
            if (!templates.TryGetValue(rootName, out var tpl) || !tpl)   // the Editor destroys last session's templates (domain reload is off)
            {
                int ri = roots.Find(r => nodes[r].name == rootName);
                if (!roots.Contains(ri) || nodes[ri].name != rootName) { Debug.LogError($"[NightShift] {file}: no root {rootName}"); return new GameObject(rootName); }
                if (templateRoot == null) { var tr = new GameObject("[templates]"); tr.SetActive(false); UnityEngine.Object.DontDestroyOnLoad(tr); templateRoot = tr.transform; }
                tpl = Build(ri, templateRoot); templates[rootName] = tpl;
            }
            var go = UnityEngine.Object.Instantiate(tpl, parent, false); go.name = rootName; return go;
        }

        GameObject Build(int ri, Transform parent)
        {
            var map = new Dictionary<int, Transform>();
            GameObject rootGo = null;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (i != ri && !IsUnder(i, ri)) continue;
                var nd = nodes[i]; var go = new GameObject(nd.name);
                var p = i == ri ? parent : map[nd.parent];
                go.transform.SetParent(p, false);
                if (i != ri) { go.transform.localPosition = nd.t; go.transform.localRotation = nd.r; go.transform.localScale = nd.s; }
                map[i] = go.transform;
                if (i == ri) rootGo = go;
                if (nd.mesh >= 0)
                {
                    var mesh = GetMesh(nd.mesh, out var mn);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>(); var mm = new Material[mn.Length];
                    for (int k = 0; k < mn.Length; k++) mm[k] = Mats.Model(file, mn[k]);
                    mr.sharedMaterials = mm; mr.shadowCastingMode = ShadowCastingMode.On;
                }
            }
            return rootGo;
        }
        bool IsUnder(int i, int ancestor) { int p = nodes[i].parent; while (p >= 0) { if (p == ancestor) return true; p = nodes[p].parent; } return false; }

        /// <summary>Sample a clip onto a bone transform map at time t (looping).</summary>
        public static void Sample(Clip c, Transform[] bones, float t, float weight = 1)
        {
            float f = Mathf.Repeat(t * c.fps, c.frames - 1); int f0 = (int)f; int f1 = Mathf.Min(f0 + 1, c.frames - 1); float a = f - f0;
            for (int b = 0; b < c.bones.Length && b < bones.Length; b++)
            {
                var tr = bones[b]; if (tr == null) continue;
                int o0 = (b * c.frames + f0) * 10, o1 = (b * c.frames + f1) * 10; var d = c.data;
                var p = Vector3.Lerp(new Vector3(d[o0], d[o0 + 1], d[o0 + 2]), new Vector3(d[o1], d[o1 + 1], d[o1 + 2]), a);
                var q = Quaternion.Slerp(new Quaternion(d[o0 + 3], d[o0 + 4], d[o0 + 5], d[o0 + 6]), new Quaternion(d[o1 + 3], d[o1 + 4], d[o1 + 5], d[o1 + 6]), a);
                if (weight >= .999f) { tr.localPosition = p; tr.localRotation = q; }
                else { tr.localPosition = Vector3.Lerp(tr.localPosition, p, weight); tr.localRotation = Quaternion.Slerp(tr.localRotation, q, weight); }
            }
        }
    }
}
