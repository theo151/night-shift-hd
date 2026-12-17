using System.Collections.Generic;
using UnityEngine;

namespace NightShift.Wilds
{
    /// <summary>
    /// The highways out of the knot. Each one leaves a city gate on a straight run, then finds its way across the land
    /// toward an outpost by picking the gentlest ground between waypoints. Its height is the land smoothed and held to a
    /// 7.5% grade; where the land drops away (the river, a lake, a gorge) it stands on a viaduct, elsewhere the ground is
    /// cut and filled to meet it. Built as asphalt with lines, shoulders, reflector posts, guard rails, concrete decks,
    /// parapets and piers, plus a few sodium lamps near the city (most of them dead out here).
    /// </summary>
    public sealed class Roads
    {
        public const float Spacing = 2f, Half = 4.2f, Core = 7.5f;
        public sealed class Road
        {
            public string name; public readonly List<Vector3> p = new(); public readonly List<bool> bridge = new();
            public Vector3 Tangent(int i) { int a = Mathf.Max(0, i - 2), b = Mathf.Min(p.Count - 1, i + 2); var t = p[b] - p[a]; t.y = 0; return t.normalized; }
            public Vector3 Right(int i) { var t = Tangent(i); return new Vector3(t.z, 0, -t.x); }
            public Vector3 End => p[p.Count - 1];
            public float Length => (p.Count - 1) * Spacing;
        }
        public readonly List<Road> list = new();
        readonly Land land; readonly Rng r;

        // coarse distance field to the nearest road centreline (8 m cells), for splat and scatter
        const float FieldCell = 8f; const int FieldRes = (int)(Land.Size / FieldCell);
        float[] field;

        public Roads(Land land, Rng r) { this.land = land; this.r = r; }

        // ------------------------------------------------------------------ planning
        public Road Plan(string name, Vector3 gate, Vector3 dir, Vector3 target)
        {
            var road = new Road { name = name };
            var way = new List<Vector3> { gate, gate + dir * 120, gate + dir * 260 };
            var from = way[way.Count - 1];
            float total = Vector3.Distance(from, target); int legs = Mathf.Max(2, Mathf.RoundToInt(total / 520));
            float h0 = land.Sample(from.x, from.z), h1 = land.Sample(target.x, target.z);
            var prev = from;
            for (int k = 1; k < legs; k++)
            {
                float t = k / (float)legs; var straight = Vector3.Lerp(from, target, t);
                var fwd = (target - prev); fwd.y = 0; fwd.Normalize(); var side = new Vector3(fwd.z, 0, -fwd.x);
                float want = Mathf.Lerp(h0, h1, t), best = float.MaxValue; var pick = straight;
                for (int c = -4; c <= 4; c++)
                {
                    var q = straight + side * (c * 95 + r.Range(-30f, 30f));
                    if (!land.Inside(q.x, q.z, 700) || Land.ApronDist(q.x, q.z) < 120) continue;
                    float hq = land.Sample(q.x, q.z), climb = Mathf.Abs(hq - want) + Mathf.Abs(hq - land.Sample(prev.x, prev.z)) * .6f;
                    float rough = 0; for (int s = 1; s <= 4; s++) { var m = Vector3.Lerp(prev, q, s / 5f); rough += Mathf.Abs(land.Sample(m.x, m.z) - Mathf.Lerp(land.Sample(prev.x, prev.z), hq, s / 5f)); }
                    float cost = climb + rough * .5f + Mathf.Abs(c) * 6;
                    if (cost < best) { best = cost; pick = q; }
                }
                way.Add(pick); prev = pick;
            }
            way.Add(target);
            // Catmull-Rom through the waypoints, then resample evenly by arc length
            var dense = new List<Vector3>();
            for (int i = 0; i < way.Count - 1; i++)
            {
                var a = way[Mathf.Max(0, i - 1)]; var b = way[i]; var c2 = way[i + 1]; var d = way[Mathf.Min(way.Count - 1, i + 2)];
                int steps = Mathf.Max(4, Mathf.CeilToInt(Vector3.Distance(b, c2) / .5f));
                for (int s = 0; s < steps; s++) dense.Add(CatmullRom(a, b, c2, d, s / (float)steps));
            }
            dense.Add(target);
            float acc = 0; road.p.Add(new Vector3(dense[0].x, 0, dense[0].z));
            for (int i = 1; i < dense.Count; i++)
            {
                var seg = dense[i] - dense[i - 1]; seg.y = 0; float len = seg.magnitude;
                while (acc + len >= Spacing) { float t = (Spacing - acc) / len; var q = dense[i - 1] + seg * t; q.y = 0; road.p.Add(q); dense[i - 1] = q; seg = dense[i] - q; seg.y = 0; len = seg.magnitude; acc = 0; }
                acc += len;
            }
            Profile(road);
            list.Add(road);
            return road;
        }

        static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return .5f * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (-a + 3 * b - 3 * c + d) * t3);
        }

        /// <summary>Heights: the land smoothed over ~90 m, held to the grade limit and above flood level; viaducts where
        /// the land falls well below.</summary>
        void Profile(Road road)
        {
            int n = road.p.Count; var raw = new float[n]; var y = new float[n];
            for (int i = 0; i < n; i++) { var q = road.p[i]; raw[i] = Land.OnApron(q.x, q.z) ? 0 : land.Sample(q.x, q.z); y[i] = raw[i]; }
            for (int pass = 0; pass < 3; pass++)
            {
                var s = new float[n]; const int win = 22;
                for (int i = 0; i < n; i++) { float sum = 0; int c = 0; for (int k = -win; k <= win; k++) { int j = Mathf.Clamp(i + k, 0, n - 1); sum += y[j]; c++; } s[i] = sum / c; }
                for (int i = 0; i < n; i++) y[i] = Mathf.Max(s[i], land.b.water + 5.5f);
            }
            for (int i = 0; i < n; i++) if (Land.ApronDist(road.p[i].x, road.p[i].z) < 30) y[i] = 0;
            const float grade = .075f * Spacing;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 1; i < n; i++) y[i] = Mathf.Clamp(y[i], y[i - 1] - grade, y[i - 1] + grade);
                for (int i = n - 2; i >= 0; i--) y[i] = Mathf.Clamp(y[i], y[i + 1] - grade, y[i + 1] + grade);
            }
            // the gate end stays level with the city's asphalt; climb away from it at the grade limit
            for (int i = 0; i < n; i++) if (Land.ApronDist(road.p[i].x, road.p[i].z) < 30) y[i] = 0;
            for (int i = 1; i < n; i++) y[i] = Mathf.Clamp(y[i], y[i - 1] - grade, y[i - 1] + grade);
            var br = new bool[n];
            for (int i = 0; i < n; i++) br[i] = raw[i] < y[i] - 4.5f;
            // close small gaps; drop stubs too short to be worth a viaduct (they become embankments)
            for (int i = 0; i < n; i++) if (!br[i]) { int j = i; while (j < n && !br[j]) j++; if (i > 0 && j < n && j - i < 12) for (int k = i; k < j; k++) br[k] = true; i = j; }
            for (int i = 0; i < n; i++) if (br[i]) { int j = i; while (j < n && br[j]) j++; if (j - i < 8) for (int k = i; k < j; k++) br[k] = false; i = j; }
            for (int i = 0; i < n; i++) { var q = road.p[i]; q.y = y[i]; road.p[i] = q; road.bridge.Add(br[i]); }
        }

        // ------------------------------------------------------------------ cut and fill
        public void Carve()
        {
            foreach (var road in list)
            {
                // a local window over the road's footprint, holding the nearest road sample per land sample
                float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue; const float R = Core + 46;
                foreach (var q in road.p) { minX = Mathf.Min(minX, q.x); minZ = Mathf.Min(minZ, q.z); maxX = Mathf.Max(maxX, q.x); maxZ = Mathf.Max(maxZ, q.z); }
                int x0 = Mathf.Max(0, Mathf.FloorToInt((minX - R - Land.Origin.x) / Land.Step)), z0 = Mathf.Max(0, Mathf.FloorToInt((minZ - R - Land.Origin.z) / Land.Step));
                int x1 = Mathf.Min(Land.Res - 1, Mathf.CeilToInt((maxX + R - Land.Origin.x) / Land.Step)), z1 = Mathf.Min(Land.Res - 1, Mathf.CeilToInt((maxZ + R - Land.Origin.z) / Land.Step));
                int w = x1 - x0 + 1, d = z1 - z0 + 1;
                var bestD = new float[w * d]; var bestY = new float[w * d]; var bestB = new bool[w * d];
                for (int k = 0; k < bestD.Length; k++) bestD[k] = float.MaxValue;
                int rad = Mathf.CeilToInt(R / Land.Step);
                for (int i = 0; i < road.p.Count; i++)
                {
                    var q = road.p[i]; int cx = Mathf.RoundToInt((q.x - Land.Origin.x) / Land.Step) - x0, cz = Mathf.RoundToInt((q.z - Land.Origin.z) / Land.Step) - z0;
                    for (int zz = Mathf.Max(0, cz - rad); zz <= Mathf.Min(d - 1, cz + rad); zz++)
                        for (int xx = Mathf.Max(0, cx - rad); xx <= Mathf.Min(w - 1, cx + rad); xx++)
                        {
                            float wx = Land.Origin.x + (xx + x0) * Land.Step - q.x, wz = Land.Origin.z + (zz + z0) * Land.Step - q.z;
                            float dd = wx * wx + wz * wz; int k = zz * w + xx;
                            if (dd < bestD[k]) { bestD[k] = dd; bestY[k] = q.y; bestB[k] = road.bridge[i]; }
                        }
                }
                for (int zz = 0; zz < d; zz++)
                    for (int xx = 0; xx < w; xx++)
                    {
                        int k = zz * w + xx; if (bestD[k] == float.MaxValue) continue;
                        float dist = Mathf.Sqrt(bestD[k]); if (dist > R) continue;
                        int idx = (zz + z0) * Land.Res + xx + x0; float hOld = land.h[idx];
                        if (Land.OnApron(Land.Origin.x + (xx + x0) * Land.Step, Land.Origin.z + (zz + z0) * Land.Step)) continue;
                        float target = bestY[k] - .35f;
                        if (bestB[k] && hOld < target) continue;                  // never fill under a viaduct
                        float W = Mathf.Min(44, 5 + Mathf.Abs(hOld - target) * 1.7f);
                        float t = Mathf.Clamp01((dist - Core) / W); t = t * t * (3 - 2 * t);
                        land.h[idx] = Mathf.Lerp(target, hOld, t);
                    }
            }
            BuildField();
        }

        void BuildField()
        {
            field = new float[FieldRes * FieldRes];
            for (int k = 0; k < field.Length; k++) field[k] = 999;
            foreach (var road in list)
                for (int i = 0; i < road.p.Count; i += 2)
                {
                    var q = road.p[i]; int cx = (int)((q.x - Land.Origin.x) / FieldCell), cz = (int)((q.z - Land.Origin.z) / FieldCell);
                    for (int zz = cz - 4; zz <= cz + 4; zz++)
                        for (int xx = cx - 4; xx <= cx + 4; xx++)
                        {
                            if (xx < 0 || zz < 0 || xx >= FieldRes || zz >= FieldRes) continue;
                            float wx = Land.Origin.x + (xx + .5f) * FieldCell - q.x, wz = Land.Origin.z + (zz + .5f) * FieldCell - q.z;
                            float dd = Mathf.Sqrt(wx * wx + wz * wz); int k = zz * FieldRes + xx;
                            if (dd < field[k]) field[k] = dd;
                        }
                }
        }

        /// <summary>Approximate distance (m) to the nearest road centreline; 999 when far from any road.</summary>
        public float DistanceTo(float x, float z)
        {
            if (field == null) return 999;
            float fx = (x - Land.Origin.x) / FieldCell - .5f, fz = (z - Land.Origin.z) / FieldCell - .5f;
            int ix = Mathf.FloorToInt(fx), iz = Mathf.FloorToInt(fz); float tx = fx - ix, tz = fz - iz;
            float F(int a, int b) => a < 0 || b < 0 || a >= FieldRes || b >= FieldRes ? 999 : field[b * FieldRes + a];
            return Mathf.Lerp(Mathf.Lerp(F(ix, iz), F(ix + 1, iz), tx), Mathf.Lerp(F(ix, iz + 1), F(ix + 1, iz + 1), tx), tz);
        }

        // ------------------------------------------------------------------ meshes
        public void Build(Transform parent, Biome b)
        {
            var asphalt = Mats.City("Asphalt"); var white = Mats.City("PaintWhite"); var yellow = Mats.City("PaintYellow");
            var con = Mats.City("Wall_concrete"); var metal = Mats.City("Metal");
            var reflector = new Material(Mats.City("Lamp")) { name = "Reflector" }; reflector.SetColor("_EmissiveColor", new Color(1f, .5f, .16f) * 9f);
            var redRef = new Material(reflector) { name = "ReflectorRed" }; redRef.SetColor("_EmissiveColor", new Color(1f, .08f, .05f) * 7f);
            var lampHead = Mats.City("Lamp");
            foreach (var road in list)
            {
                var root = new GameObject("Highway " + road.name).transform; root.SetParent(parent, false);
                int n = road.p.Count; const int chunk = 120;
                for (int c0 = 0; c0 < n - 1; c0 += chunk)
                {
                    int c1 = Mathf.Min(n - 1, c0 + chunk);
                    var surf = new MeshBuilder(); var lines = new MeshBuilder(); var deck = new MeshBuilder(); var glow = new MeshBuilder();
                    for (int i = c0; i < c1; i++)
                    {
                        Vector3 a = road.p[i], bq = road.p[i + 1]; Vector3 ra = road.Right(i) * Half, rb = road.Right(i + 1) * Half;
                        float v0 = i * Spacing, v1 = v0 + Spacing;
                        surf.Quad(asphalt, a - ra, a + ra, bq + rb, bq - rb, new Vector2(0, v0), new Vector2(2 * Half, v0), new Vector2(2 * Half, v1), new Vector2(0, v1));
                        // skirts hide the seam where the cut ground meets the road edge
                        var down = Vector3.down * .9f;
                        surf.Quad(asphalt, a + ra + down, bq + rb + down, bq + rb, a + ra, new Vector2(v0, 0), new Vector2(v1, 0), new Vector2(v1, 1), new Vector2(v0, 1));
                        surf.Quad(asphalt, bq - rb + down, a - ra + down, a - ra, bq - rb, new Vector2(v1, 0), new Vector2(v0, 0), new Vector2(v0, 1), new Vector2(v1, 1));
                        // lines: solid white edges, dashed yellow centre
                        var up = Vector3.up * .025f; var ua = road.Right(i); var ub = road.Right(i + 1);
                        Strip(lines, white, a + up + ua * (Half - .45f), bq + up + ub * (Half - .45f), ua, ub, .14f);
                        Strip(lines, white, a + up - ua * (Half - .45f), bq + up - ub * (Half - .45f), ua, ub, .14f);
                        if ((i / 3) % 3 == 0) Strip(lines, yellow, a + up, bq + up, ua, ub, .13f);
                        bool bridge = road.bridge[i] || road.bridge[i + 1];
                        if (bridge)
                        {
                            // deck slab under the road and a parapet each side
                            var lo = Vector3.down * 1.7f;
                            deck.Quad(con, bq - rb * 1.12f + lo, bq + rb * 1.12f + lo, a + ra * 1.12f + lo, a - ra * 1.12f + lo, Vector2.zero, Vector2.right * 9, new Vector2(9, 2), Vector2.up * 2);
                            foreach (int sgn in new[] { -1, 1 })
                            {
                                var oa = a + ra * 1.12f * sgn; var ob = bq + rb * 1.12f * sgn;
                                Wall(deck, con, oa + lo, ob + lo, ra.normalized * sgn, 1.7f + .95f, .32f, v0, v1);
                            }
                        }
                        // furniture every 32 m: reflector posts (or parapet reflectors on viaducts), lamps near the city
                        if (i % 16 == 0)
                        {
                            foreach (int sgn in new[] { -1, 1 })
                            {
                                var basePos = a + ua * sgn * (Half + (bridge ? .9f : 1.3f)) + (bridge ? Vector3.up * .95f : Vector3.zero);
                                var face = -ua * sgn; var tan = road.Tangent(i);
                                if (!bridge) deck.Box(white, basePos - new Vector3(.06f, 0, .06f), basePos + new Vector3(.06f, 1.05f, .06f));
                                var rp = basePos + Vector3.up * (bridge ? .12f : .88f) + face * .08f;
                                var refl = sgn > 0 ? reflector : redRef;
                                glow.Quad(refl, rp - tan * .05f, rp + tan * .05f, rp + tan * .05f + Vector3.up * .12f, rp - tan * .05f + Vector3.up * .12f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                                glow.Quad(refl, rp + tan * .05f, rp - tan * .05f, rp - tan * .05f + Vector3.up * .12f, rp + tan * .05f + Vector3.up * .12f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                            }
                        }
                        if (i % 24 == 0 && i * Spacing < 520 && City.I)
                        {
                            var pole = a - ua * (Half + 1.6f);
                            deck.Box(metal, pole - new Vector3(.12f, 0, .12f), pole + new Vector3(.12f, 8.6f, .12f));
                            var arm = pole + Vector3.up * 8.5f + ua * 2.2f;
                            deck.Box(metal, Vector3.Min(pole + Vector3.up * 8.4f, arm), Vector3.Max(pole + Vector3.up * 8.6f, arm) + new Vector3(.08f, .08f, .08f));
                            bool alive = (i / 24) % 3 != 1;
                            if (alive) { glow.Box(lampHead, arm - new Vector3(.3f, .15f, .3f), arm + new Vector3(.3f, 0, .3f)); City.I.SpillLight(arm + Vector3.down * .4f, new Color(1f, .58f, .28f), 26, 5200); }
                            else deck.Box(metal, arm - new Vector3(.3f, .15f, .3f), arm + new Vector3(.3f, 0, .3f));
                        }
                    }
                    // piers under the viaducts, every 30 m
                    for (int i = c0; i < c1; i++)
                    {
                        if (!road.bridge[i] || i % 15 != 7) continue;
                        var q = road.p[i]; float ground = land.Sample(q.x, q.z) - 2;
                        if (q.y - 1.7f - ground < 1.5f) continue;
                        var ra = road.Right(i); var t = road.Tangent(i);
                        foreach (int sgn in new[] { -1, 1 })
                        {
                            var cpos = q + ra * sgn * 2.6f;
                            OrientedBox(deck, con, new Vector3(cpos.x, (ground + q.y - 1.7f) * .5f, cpos.z), t, ra, new Vector3(1.6f, q.y - 1.7f - ground, 1.6f));
                        }
                        OrientedBox(deck, con, q + Vector3.down * 2.3f, t, ra, new Vector3(2.2f, 1.2f, 2 * Half + 1.6f));   // pier cap
                    }
                    // guard rails where the fill drops away beside the road
                    for (int i = c0; i < c1; i++)
                    {
                        if (road.bridge[i]) continue;
                        var q = road.p[i]; var ra = road.Right(i);
                        foreach (int sgn in new[] { -1, 1 })
                        {
                            var o = q + ra * sgn * 9.5f;
                            if (q.y - land.Sample(o.x, o.z) < 2.2f) continue;
                            var q2 = road.p[i + 1]; var rb = road.Right(i + 1);
                            var p0 = q + ra * sgn * (Half + .9f) + Vector3.up * .55f; var p1 = q2 + rb * sgn * (Half + .9f) + Vector3.up * .55f;
                            Strip(deck, metal, p0, p1, Vector3.up, Vector3.up, .32f, true, ra * sgn);
                            if (i % 2 == 0) deck.Box(metal, p0 - new Vector3(.05f, .55f, .05f), p0 + new Vector3(.05f, .05f, .05f));
                        }
                    }
                    var sgo = surf.Bake("Road", root, false, true); sgo.AddComponent<MeshCollider>().sharedMesh = sgo.GetComponent<MeshFilter>().sharedMesh;
                    lines.Bake("RoadLines", root, false);
                    var dgo = deck.Bake("Viaduct", root, true, true);
                    if (dgo.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) dgo.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    glow.Bake("RoadGlow", root, false);
                }
            }
        }

        /// <summary>A flat ribbon of the given width between two points (lines on the road, a guard-rail band).</summary>
        static void Strip(MeshBuilder mb, Material m, Vector3 a, Vector3 b, Vector3 ra, Vector3 rb, float width, bool vertical = false, Vector3 face = default)
        {
            if (vertical)
            {
                var h = Vector3.up * width * .5f; var f = face.normalized * .02f;
                mb.Quad(m, a - h + f, b - h + f, b + h + f, a + h + f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                mb.Quad(m, b - h - f, a - h - f, a + h - f, b + h - f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                return;
            }
            var wa = ra.normalized * width * .5f; var wb = rb.normalized * width * .5f;
            mb.Quad(m, a - wa, a + wa, b + wb, b - wb, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        }

        static void Wall(MeshBuilder mb, Material m, Vector3 a, Vector3 b, Vector3 outward, float height, float thick, float v0, float v1)
        {
            var up = Vector3.up * height; var o = outward * thick;
            if (Vector3.Dot(Vector3.Cross(Vector3.up, b - a), outward) < 0) { (a, b) = (b, a); (v0, v1) = (v1, v0); }
            mb.Quad(m, a + o, b + o, b + o + up, a + o + up, new Vector2(v0, 0), new Vector2(v1, 0), new Vector2(v1, height), new Vector2(v0, height));
            mb.Quad(m, b, a, a + up, b + up, new Vector2(v1, 0), new Vector2(v0, 0), new Vector2(v0, height), new Vector2(v1, height));
            mb.Quad(m, a + up + o, b + up + o, b + up, a + up, new Vector2(v0, 0), new Vector2(v1, 0), new Vector2(v1, thick), new Vector2(v0, thick));
        }

        /// <summary>Box centred at c with its axes along forward (x size), up (y size) and right (z size).</summary>
        public static void OrientedBox(MeshBuilder mb, Material m, Vector3 c, Vector3 forward, Vector3 right, Vector3 size)
        {
            var f = forward.normalized * size.x * .5f; var u = Vector3.up * size.y * .5f; var s = right.normalized * size.z * .5f;
            Vector3 P(int x, int y, int z) => c + f * x + u * y + s * z;
            void Q(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, float w, float h) => mb.Quad(m, a, b, cc, d, Vector2.zero, new Vector2(w, 0), new Vector2(w, h), new Vector2(0, h));
            float X = size.x, Y = size.y, Z = size.z;
            Q(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), X, Y);
            Q(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), X, Y);
            Q(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), Z, Y);
            Q(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), Z, Y);
            Q(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), X, Z);
        }
    }
}
