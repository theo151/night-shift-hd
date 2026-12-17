using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    public partial class MeshBuilder
    {
        /// <summary>Flat-shaded triangles (three verts each, wound so Cross(b-a, c-a) faces out) placed by m, with
        /// world-planar UVs on each face's dominant axis, so rocks of every size wear the texture at the same scale.</summary>
        public void Triangles(Material mat, Vector3[] v, Matrix4x4 m, float uvScale)
        {
            var part = Get(mat); bool flip = m.determinant < 0;
            for (int t = 0; t + 2 < v.Length; t += 3)
            {
                Vector3 a = m.MultiplyPoint3x4(v[t]), b = m.MultiplyPoint3x4(v[t + 1]), c = m.MultiplyPoint3x4(v[t + 2]);
                if (flip) (b, c) = (c, b);
                var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize();
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                Vector2 Uv(Vector3 p) => (ay >= ax && ay >= az ? new Vector2(p.x, p.z) : ax >= az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) * uvScale;
                int o = P.Count;
                P.Add(a); P.Add(b); P.Add(c); N.Add(n); N.Add(n); N.Add(n); U.Add(Uv(a)); U.Add(Uv(b)); U.Add(Uv(c));
                part.idx.Add(o); part.idx.Add(o + 1); part.idx.Add(o + 2);
            }
        }
    }
}

namespace NightShift.Wilds
{
    /// <summary>
    /// What lies on the land: angular boulders (from pebbles near the road to house-sized monoliths), clusters of
    /// hexagonal basalt columns where lava plateaus break into cliffs and along the river, and grass streamed in around
    /// the camera.
    /// </summary>
    public static class Scatter
    {
        const float ChunkSize = 256;
        static Vector3[][] boulders;
        public static readonly List<(Vector3 pos, Vector3 down)> ColumnSites = new();
        public static Vector3[][] Shapes => boulders;

        // ------------------------------------------------------------------ rock shapes
        static Vector3[] Boulder(int seed, int subdiv)
        {
            // icosahedron
            float t = (1 + Mathf.Sqrt(5)) / 2;
            var verts = new List<Vector3> { new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1) };
            var faces = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            for (int s = 0; s < subdiv; s++)
            {
                var mid = new Dictionary<long, int>(); var nf = new List<int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int k)) return k;
                    verts.Add(((verts[a] + verts[b]) * .5f).normalized); mid[key] = verts.Count - 1; return verts.Count - 1;
                }
                for (int f = 0; f < faces.Count; f += 3)
                {
                    int a = faces[f], b = faces[f + 1], c = faces[f + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                faces = nf;
            }
            var r = new Rng(seed * 7919 + 13);
            // lumpy, squashed, then cut by a few planes into facets: the angular look of broken lava rock
            var cuts = new List<(Vector3 n, float d)>();
            int ncut = r.Range(4, 8);
            for (int k = 0; k < ncut; k++) { var n = Reclaim.K.Random3(r).normalized; if (n.sqrMagnitude < .1f) n = Vector3.up; cuts.Add((n, r.Range(.55f, .85f))); }
            var stretch = new Vector3(r.Range(.8f, 1.35f), r.Range(.45f, .8f), r.Range(.8f, 1.35f));
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i];
                float lump = 1 + .22f * Noise.Fbm(v.x * 1.3f + seed, v.z * 1.3f, 3, seed) + .18f * Noise.Fbm(v.y * 1.4f, v.x * 1.4f + seed, 3, seed + 5);
                v *= lump;
                foreach (var (n, d) in cuts) { float k = Vector3.Dot(v, n); if (k > d) v -= n * (k - d); }
                v = Vector3.Scale(v, stretch);
                if (v.y < -.3f) v.y = -.3f + (v.y + .3f) * .25f;
                verts[i] = v;
            }
            var tri = new Vector3[faces.Count];
            for (int f = 0; f < faces.Count; f += 3)
            {
                Vector3 a = verts[faces[f]], b = verts[faces[f + 1]], c = verts[faces[f + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0) (b, c) = (c, b);
                tri[f] = a; tri[f + 1] = b; tri[f + 2] = c;
            }
            return tri;
        }

        static Vector3[] Column(float radius, float bottom, float top, Vector2 tilt)
        {
            var list = new List<Vector3>(); var ring0 = new Vector3[6]; var ring1 = new Vector3[6];
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI / 3 + .52f; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius;
                ring0[k] = o + Vector3.up * bottom; ring1[k] = o + Vector3.up * (top + o.x * tilt.x + o.z * tilt.y);
            }
            var cTop = Vector3.up * top;
            for (int k = 0; k < 6; k++)
            {
                int j = (k + 1) % 6;
                // side quad, outward winding
                void T(Vector3 a, Vector3 b, Vector3 c) { if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3 - Vector3.up * ((a + b + c).y / 3)) < 0) (b, c) = (c, b); list.Add(a); list.Add(b); list.Add(c); }
                T(ring0[k], ring1[k], ring1[j]); T(ring0[k], ring1[j], ring0[j]);
                // cap
                var a2 = cTop; var b2 = ring1[k]; var c2 = ring1[j];
                if (Vector3.Cross(b2 - a2, c2 - a2).y < 0) (b2, c2) = (c2, b2);
                list.Add(a2); list.Add(b2); list.Add(c2);
            }
            return list.ToArray();
        }

        // ------------------------------------------------------------------ static scatter
        public static System.Collections.IEnumerator Build(Transform parent, Land land, Roads roads, List<Vector3> keepClear, Biome b, Rng r)
        {
            ColumnSites.Clear();
            boulders ??= new[] { Boulder(1, 1), Boulder(2, 1), Boulder(3, 1), Boulder(4, 1), Boulder(5, 1), Boulder(6, 2), Boulder(7, 2), Boulder(8, 2) };
            var rockMat = Stock.Lit("WildsRock", "Basalt", new Color(.92f, .94f, 1f), 1, .2f, .78f, 1.1f);
            var mossRock = Stock.Lit("WildsMossRock", "Moss", new Color(.85f, .9f, .8f), 1, .15f, .45f, 1);
            var colMat = Stock.Lit("WildsColumns", "Basalt", new Color(.7f, .72f, .78f), 1, .3f, .85f, 1.3f);
            var root = new GameObject("Wilds Scatter").transform; root.SetParent(parent, false);
            int nChunks = Mathf.CeilToInt(Land.Size / ChunkSize);
            var chunks = new Dictionary<int, MeshBuilder>();
            MeshBuilder Chunk(Vector3 p) { int cx = Mathf.Clamp((int)((p.x - Land.Origin.x) / ChunkSize), 0, nChunks - 1), cz = Mathf.Clamp((int)((p.z - Land.Origin.z) / ChunkSize), 0, nChunks - 1); int key = cz * nChunks + cx; if (!chunks.TryGetValue(key, out var mb)) { mb = new MeshBuilder(); chunks[key] = mb; } return mb; }
            bool Clear(Vector3 p, float rad)
            {
                if (Land.ApronDist(p.x, p.z) < 40 + rad) return false;
                if (roads.DistanceTo(p.x, p.z) < Roads.Core + 3 + rad) return false;
                foreach (var k in keepClear) if ((new Vector2(p.x - k.x, p.z - k.z)).sqrMagnitude < (70 + rad) * (70 + rad)) return false;
                return land.Inside(p.x, p.z, 60);
            }

            // boulders: a power law of sizes, gathered by a density field, heavier on slopes and below cliffs
            int placed = 0, target = Mathf.RoundToInt(9000 * b.rocks);
            for (int tries = 0; tries < target * 6 && placed < target; tries++)
            {
                var p = new Vector3(Land.Origin.x + r.Value * Land.Size, 0, Land.Origin.z + r.Value * Land.Size);
                float field = Noise.Fbm(p.x / 520f, p.z / 520f, 3, 901) * .5f + .5f;
                var nrm = land.Normal(p.x, p.z, 3); float slope = 1 - nrm.y;
                float want = Mathf.Clamp01(field * 1.4f - .35f) + slope * 1.6f;
                if (r.Value > want) continue;
                float size = Mathf.Lerp(1.1f, 4.2f, Mathf.Pow(r.Value, 2.4f));
                if (r.Chance(.012f * b.monoliths)) size = r.Range(9f, 22f);
                if (!Clear(p, size)) continue;
                p.y = land.Sample(p.x, p.z) - size * .22f;
                if (p.y < b.water - 1 && size < 6) continue;
                var rot = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, nrm, .6f)) * Quaternion.Euler(0, r.Range(0f, 360f), 0);
                var shape = size > 6 ? boulders[r.Range(5, 8)] : boulders[r.Range(0, 5)];
                var m = Matrix4x4.TRS(p, rot, Vector3.one * size * r.Range(.85f, 1.15f));
                Chunk(p).Triangles(slope < .2f && r.Chance(.45f) ? mossRock : rockMat, shape, m, .32f);
                placed++;
                if ((placed & 511) == 0) yield return null;
            }

            // basalt columns: hexagonal prisms packed in clusters where the ground breaks into a cliff
            int clusters = 0, clusterTarget = Mathf.RoundToInt(150 * b.columns);
            for (int tries = 0; tries < 30000 && clusters < clusterTarget; tries++)
            {
                var p = new Vector3(Land.Origin.x + r.Value * Land.Size, 0, Land.Origin.z + r.Value * Land.Size);
                var nrm = land.Normal(p.x, p.z, 4); float slope = 1 - nrm.y;
                bool river = land.RiverDist(p.x, p.z) < 140;
                if (slope < (river ? .22f : .34f)) continue;
                if (land.Sample(p.x, p.z) > 230) continue;            // columns belong to the lava shelves and the river, not the high peaks
                if (!Clear(p, 22)) continue;
                var down = new Vector3(nrm.x, 0, nrm.z).normalized; var along = new Vector3(down.z, 0, -down.x);
                float L = r.Range(14f, 46f), D = r.Range(8f, 16f), rad = r.Range(.48f, .68f), pitch = rad * 1.74f;
                var mb = Chunk(p);
                for (float u = -L / 2; u <= L / 2; u += pitch)
                    for (int row = 0; row * pitch * .87f < D; row++)
                    {
                        float off = (row & 1) * pitch * .5f;
                        var q = p + along * (u + off) - down * (row * pitch * .87f - D * .35f);
                        float ground = land.Sample(q.x, q.z);
                        float edge = Mathf.Clamp01(1 - Mathf.Abs(u) / (L * .5f));
                        float top = ground + .2f + edge * r.Range(.2f, 1.6f) + Noise.Perlin(q.x * .3f, q.z * .3f, 77) * .5f;
                        if (r.Chance(.06f)) continue;
                        var shape = Column(rad * r.Range(.9f, 1.05f), -(14 + r.Range(0f, 6f)), 0, new Vector2(r.Range(-.12f, .12f), r.Range(-.12f, .12f)));
                        mb.Triangles(colMat, shape, Matrix4x4.Translate(new Vector3(q.x, top, q.z)), .5f);
                    }
                // a few broken stubs fallen at the foot of the cliff
                for (int k = 0; k < 6; k++)
                {
                    var q = p + down * r.Range(D * .7f, D * 1.6f) + along * r.Range(-L / 2, L / 2);
                    if (!Clear(q, 3)) continue;
                    float len = r.Range(1.2f, 3.5f);
                    var shape = Column(rad, -len / 2, len / 2, Vector2.zero);
                    var rot = Quaternion.Euler(r.Range(60f, 100f), r.Range(0f, 360f), 0);
                    mb.Triangles(colMat, shape, Matrix4x4.TRS(new Vector3(q.x, land.Sample(q.x, q.z) + rad * .5f, q.z), rot, Vector3.one), .5f);
                }
                clusters++; ColumnSites.Add((new Vector3(p.x, land.Sample(p.x, p.z), p.z), down));
                if ((clusters & 15) == 0) yield return null;
            }

            foreach (var kv in chunks)
            {
                var go = kv.Value.Bake("Rocks", root, true, true);
                if (go.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            Debug.Log($"[Wilds] scatter: {placed} boulders, {clusters} basalt column clusters, {chunks.Count} chunks");
        }
    }

    /// <summary>Grass and pebbles streamed in around the camera in 32 m chunks, so the ground near the road is alive
    /// without carpeting 64 km² with geometry.</summary>
    public sealed class Grass : MonoBehaviour
    {
        const float Cell = 32, Radius = 150;
        public Land land; public Roads roads; public Biome b; public List<Vector3> keepClear;
        readonly Dictionary<Vector2Int, GameObject> live = new();
        Material blades, pebbles;
        float next;

        void Start()
        {
            blades = new Material(Mats.City("Leaves")) { name = "WildGrass" };
            blades.SetColor("_BaseColor", b.grassTint);
            pebbles = Stock.Lit("WildsPebbles", "Basalt", new Color(.8f, .82f, .86f), 1, .25f, .7f, 1);
        }

        void Update()
        {
            if (Time.unscaledTime < next || !Look.I || !Look.I.cam) return;
            next = Time.unscaledTime + .1f;
            var eye = Look.I.cam.transform.position;
            if (eye.y - land.Sample(eye.x, eye.z) > 160) return;
            int cx = Mathf.FloorToInt(eye.x / Cell), cz = Mathf.FloorToInt(eye.z / Cell), rad = Mathf.CeilToInt(Radius / Cell);
            int built = 0;
            for (int ring = 0; ring <= rad && built < 3; ring++)
                for (int dz = -ring; dz <= ring && built < 3; dz++)
                    for (int dx = -ring; dx <= ring && built < 3; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != ring) continue;
                        var key = new Vector2Int(cx + dx, cz + dz);
                        if (live.ContainsKey(key)) continue;
                        var center = new Vector3((key.x + .5f) * Cell, 0, (key.y + .5f) * Cell);
                        if ((new Vector2(center.x - eye.x, center.z - eye.z)).magnitude > Radius + Cell) continue;
                        live[key] = Make(key); built++;
                    }
            if (Time.frameCount % 20 == 0)
            {
                var drop = new List<Vector2Int>();
                foreach (var kv in live)
                {
                    var c = new Vector3((kv.Key.x + .5f) * Cell, 0, (kv.Key.y + .5f) * Cell);
                    if ((new Vector2(c.x - eye.x, c.z - eye.z)).magnitude > Radius + Cell * 2.5f) drop.Add(kv.Key);
                }
                foreach (var k in drop) { if (live[k]) { var mf = live[k].GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) Destroy(mf.sharedMesh); Destroy(live[k]); } live.Remove(k); }
            }
        }

        GameObject Make(Vector2Int key)
        {
            var mb = new MeshBuilder(); var r = new Rng(key.x * 92821 + key.y * 68917 + 5);
            float x0 = key.x * Cell, z0 = key.y * Cell;
            if (!land.Inside(x0, z0, 40) || Land.ApronDist(x0 + Cell / 2, z0 + Cell / 2) < -10) return new GameObject("Grass");
            int tufts = Mathf.RoundToInt(260 * b.grass);
            for (int k = 0; k < tufts; k++)
            {
                float x = x0 + r.Value * Cell, z = z0 + r.Value * Cell;
                if (Land.ApronDist(x, z) < 8) continue;
                float rd = roads.DistanceTo(x, z); if (rd < Roads.Half + 1.2f) continue;
                float y = land.Sample(x, z); if (y < b.water + .3f) continue;
                var nrm = land.Normal(x, z, 2); if (nrm.y < .82f) continue;
                float field = Noise.Fbm(x / 60f, z / 60f, 2, 311) * .5f + .5f;
                if (r.Value > field * 1.3f) continue;
                Reclaim.K.Tuft(mb, blades, new Vector3(x, y, z), r.Range(.18f, .42f) * (rd < 10 ? .7f : 1), r);
            }
            for (int k = 0; k < 18; k++)
            {
                float x = x0 + r.Value * Cell, z = z0 + r.Value * Cell;
                if (Land.ApronDist(x, z) < 8 || roads.DistanceTo(x, z) < Roads.Half + .5f) continue;
                float y = land.Sample(x, z); float s = r.Range(.18f, .6f);
                var m = Matrix4x4.TRS(new Vector3(x, y - s * .2f, z), Quaternion.Euler(r.Range(0f, 30f), r.Range(0f, 360f), 0), Vector3.one * s);
                if (Scatter.Shapes != null) mb.Triangles(pebbles, Scatter.Shapes[r.Range(0, 5)], m, .35f);
            }
            var go = mb.Bake("Grass", transform, true);
            return go;
        }
    }
}
