using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// THE SPINE and the multi-storey. A knot in open country needs a way out: an elevated expressway runs the length of
    /// the eighth avenue 21 m up, over every cross street, the metro and under the old expressway, and comes down to
    /// the ground at both apron gates where the Wilds highways begin. You get up to it by a concrete helix in a cleared
    /// block that lets you out onto the deck through a gap in the parapet. Across the avenue stands a five-level car
    /// park with its own helix: fluorescent decks, a lit roof, somewhere to sit out the Heat.
    /// </summary>
    public partial class City
    {
        public const int SpineLine = 8;                 // the avenue z = 8P
        public const float SpineY = 21, SpineHalf = 7.0f;   // v6: two lanes each way, wide enough to race
        public static readonly Vector2Int HelixBlock = new(3, 7), GarageBlock = new(8, 8);
        public static bool SpineOn => Wilds.World.Planned != null;
        public static bool Reserved(int i, int j) => SpineOn && (new Vector2Int(i, j) == HelixBlock || new Vector2Int(i, j) == GarageBlock);
        public float SpineZ => SpineLine * P;
        public Vector3 GarageCenter => new((GarageBlock.x + .5f) * P, 0, (GarageBlock.y + .5f) * P);
        public readonly List<Bounds> shelters = new();   // places out of sight of the sky (garage decks)

        Material spineSoffit; Material spineCon, spineDark, spineLamp, spineCool, spineMetal, spineAsphalt, spineWhite, spineYellow;
        Transform spineRoot;

        void BuildSpine()
        {
            if (!SpineOn) return;
            spineRoot = new GameObject("The Spine").transform; spineRoot.SetParent(root, false);
            spineCon = M("Wall_concrete"); spineDark = M("Dark"); spineLamp = M("Lamp"); spineCool = M("LampCool"); spineMetal = M("Metal");
            spineAsphalt = M("Asphalt"); spineWhite = M("PaintWhite"); spineYellow = M("PaintYellow");
            float z = SpineZ, xa = -260, xb = SizeX + 260;
            // height profile: up from the west gate, level across the city, down to the east gate (6% ramps, eased)
            var pts = new List<Vector3>();
            for (float x = xa; x <= xb + .01f; x += 4)
            {
                float up = Mathf.InverseLerp(xa, 1.0f * P, x), down = Mathf.InverseLerp(xb, SizeX - 1.0f * P, x);
                pts.Add(new Vector3(x, SpineY * Mathf.Min(up, down), z));
            }
            for (int pass = 0; pass < 3; pass++)
            {
                var s = new List<Vector3>(pts);
                for (int i = 1; i < pts.Count - 1; i++) { float y = 0; int c = 0; for (int k = -5; k <= 5; k++) { int j = Mathf.Clamp(i + k, 0, pts.Count - 1); y += pts[j].y; c++; } s[i] = new Vector3(pts[i].x, y / c, z); }
                pts = s;
            }
            pts[0] = new Vector3(xa, .02f, z); pts[pts.Count - 1] = new Vector3(xb, .02f, z);
            // the helix lets out onto the deck from the south through this gap in the parapet
            var helixC = new Vector3((HelixBlock.x + .5f) * P, 0, (HelixBlock.y + .5f) * P);
            float gapX = helixC.x + 22;
            Ribbon(pts, "Spine deck", gx => Mathf.Abs(gx - gapX) < SpineHalf + .3f ? 1 : 0);
            // piers on the avenue's median, mid-block so the cross streets stay open
            for (int k = -3; k <= nx + 3; k++)
                foreach (float off in new[] { 21.5f, 64.5f })
                {
                    float x = k * P + off; if (x < xa + 30 || x > xb - 30) continue;
                    float y = Height(pts, x); if (y < 3.5f) continue;
                    Pier(new Vector3(x, 0, z), y);
                }
            BuildHelix(helixC, 22, Kerb + .03f, SpineY, 270, 1080, "Spine helix", 3.6f);
            // the connector from the helix top north onto the deck
            var conn = new List<Vector3>();
            for (float zz = helixC.z; zz <= z - SpineHalf - 1.2f + .01f; zz += 2) conn.Add(new Vector3(gapX, SpineY, zz));
            conn.Add(new Vector3(gapX, SpineY, z - SpineHalf - 1.12f));
            Ribbon(conn, "Spine connector", null, 3.6f);
            SpineLamps(pts);
            BuildGarage();
            Debug.Log("[City] the Spine: " + (int)(xb - xa) + " m of elevated expressway, helix at " + HelixBlock + ", car park at " + GarageBlock);
        }

        static float Height(List<Vector3> pts, float x)
        {
            for (int i = 0; i < pts.Count - 1; i++) if (x >= pts[i].x && x <= pts[i + 1].x) return Mathf.Lerp(pts[i].y, pts[i + 1].y, Mathf.InverseLerp(pts[i].x, pts[i + 1].x, x));
            return 0;
        }

        /// <summary>A deck along a polyline: asphalt, lines, fascia, soffit and parapets, one mesh collider.
        /// gap(x) = 1 opens the right-hand (south, for an eastward line) parapet there.</summary>
        void Ribbon(List<Vector3> pts, string name, System.Func<float, int> gap, float half = SpineHalf)
        {
            var mb = new MeshBuilder(); var lines = new MeshBuilder();
            float shoulder = half + .9f; const float parapet = 1.05f, thick = 1.5f;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                Vector3 Tan(int k) { var t = pts[Mathf.Min(pts.Count - 1, k + 1)] - pts[Mathf.Max(0, k - 1)]; t.y = 0; return t.normalized; }
                Vector3 ra = new Vector3(Tan(i).z, 0, -Tan(i).x), rb = new Vector3(Tan(i + 1).z, 0, -Tan(i + 1).x);
                float v0 = i * 4, v1 = v0 + Vector3.Distance(a, b);
                mb.Quad(spineAsphalt, a - ra * shoulder, a + ra * shoulder, b + rb * shoulder, b - rb * shoulder, new Vector2(0, v0), new Vector2(2 * shoulder, v0), new Vector2(2 * shoulder, v1), new Vector2(0, v1));
                var dn = Vector3.down * thick;
                // soffit and fascia (skipped where the deck sits on the ground)
                if (a.y > 1.2f || b.y > 1.2f)
                {
                    mb.Quad(spineCon, b - rb * shoulder + dn, b + rb * shoulder + dn, a + ra * shoulder + dn, a - ra * shoulder + dn, Vector2.zero, new Vector2(2 * shoulder, 0), new Vector2(2 * shoulder, 4), new Vector2(0, 4));
                }
                // parapets: right side unless gapped, left side always
                bool openRight = gap != null && (gap(a.x) == 1 || gap(b.x) == 1);
                if (!openRight) ParapetWall(mb, a + ra * shoulder, b + rb * shoulder, ra, parapet, thick, v0, v1);
                else mb.Quad(spineCon, a + ra * shoulder + dn, b + rb * shoulder + dn, b + rb * shoulder, a + ra * shoulder, new Vector2(v0, 0), new Vector2(v1, 0), new Vector2(v1, thick), new Vector2(v0, thick));
                ParapetWall(mb, a - ra * shoulder, b - rb * shoulder, -ra, parapet, thick, v0, v1);
                // lines
                var up = Vector3.up * .025f;
                LineStrip(lines, spineWhite, a + up + ra * (half - .35f), b + up + rb * (half - .35f), ra, rb, .14f);
                LineStrip(lines, spineWhite, a + up - ra * (half - .35f), b + up - rb * (half - .35f), ra, rb, .14f);
                if (half > 4 && (i / 2) % 3 == 0) LineStrip(lines, spineYellow, a + up, b + up, ra, rb, .13f);
            }
            var go = mb.Bake(name, spineRoot, true, true); go.layer = 10;
            if (go.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            lines.Bake(name + " lines", spineRoot, false);
        }

        void ParapetWall(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 outward, float h, float down, float v0, float v1)
        {
            var o = outward.normalized * .32f; var up = Vector3.up * h; var dn = Vector3.down * down;
            if (Vector3.Dot(Vector3.Cross(Vector3.up, b - a), outward) < 0) { (a, b) = (b, a); (v0, v1) = (v1, v0); }
            mb.Quad(spineCon, a + o + dn, b + o + dn, b + o + up, a + o + up, new Vector2(v0, 0), new Vector2(v1, 0), new Vector2(v1, h + down), new Vector2(v0, h + down));
            mb.Quad(spineCon, b, a, a + up, b + up, new Vector2(v1, 0), new Vector2(v0, 0), new Vector2(v0, h), new Vector2(v1, h));
            mb.Quad(spineCon, a + up + o, b + up + o, b + up, a + up, new Vector2(v0, 0), new Vector2(v1, 0), new Vector2(v1, .32f), new Vector2(v0, .32f));
        }

        static void LineStrip(MeshBuilder mb, Material m, Vector3 a, Vector3 b, Vector3 ra, Vector3 rb, float w)
        {
            var wa = ra.normalized * w * .5f; var wb = rb.normalized * w * .5f;
            mb.Quad(m, a - wa, a + wa, b + wb, b - wb, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        }

        void Pier(Vector3 basePos, float deckY)
        {
            var mb = new MeshBuilder(); float top = deckY - 1.5f;
            mb.Box(spineCon, basePos + new Vector3(-1.2f, 0, -.9f), basePos + new Vector3(1.2f, top - 1.2f, .9f));
            mb.Box(spineCon, basePos + new Vector3(-1.6f, top - 1.2f, -SpineHalf - .6f), basePos + new Vector3(1.6f, top, SpineHalf + .6f));
            // a band of amber hazard light at the foot, where the street traffic passes
            mb.Box(spineLamp, basePos + new Vector3(-1.22f, 1.1f, -.92f), basePos + new Vector3(1.22f, 1.25f, .92f));
            var go = mb.Bake("Spine pier", spineRoot, true); go.layer = 10;
            Reclaim.K.Collider(spineRoot, basePos + new Vector3(-1.2f, 0, -.9f), basePos + new Vector3(1.2f, top, .9f), "Spine pier");
        }

        void SpineLamps(List<Vector3> pts)
        {
            var mb = new MeshBuilder(); var glow = new MeshBuilder(); int n = 0;
            foreach (var p in pts)
            {
                if (((int)(p.x) % 44 + 44) % 44 > 3 || p.y < 4) continue;
                int side = (n++ & 1) == 0 ? 1 : -1;
                var basePos = p + Vector3.forward * side * (SpineHalf + 1.25f);
                mb.Box(spineMetal, basePos + new Vector3(-.1f, 0, -.1f), basePos + new Vector3(.1f, 9, .1f));
                var arm = basePos + Vector3.up * 9 - Vector3.forward * side * 2.4f;
                mb.Box(spineMetal, Vector3.Min(basePos + Vector3.up * 8.9f, arm) - new Vector3(.06f, 0, .06f), Vector3.Max(basePos + Vector3.up * 9.05f, arm) + new Vector3(.06f, 0, .06f));
                bool alive = n % 4 != 2;
                if (alive) { glow.Box(spineLamp, arm - new Vector3(.32f, .16f, .32f), arm + new Vector3(.32f, 0, .32f)); RecordLight(arm + Vector3.down * .5f, Vector3.down, new Color(1f, .58f, .28f), 30, 7000, 120); }
            }
            mb.Bake("Spine lamp posts", spineRoot, true); glow.Bake("Spine lamps", spineRoot, false);
        }

        /// <summary>A concrete helix: a lane climbing round a lit core from angle a0 to a1 (degrees, counter-clockwise
        /// seen from above). Smooth: 2.5° steps, a round core, a rounded kerb and a wall with a rounded coping. The deck
        /// carries world-planar UVs, so where it meets a floor of the same material there is no seam.</summary>
        void BuildHelix(Vector3 c, float radius, float y0, float y1, float a0, float a1, string name, float half, System.Func<float, bool> wallGap = null, bool columns = true)
        {
            var mb = new MeshBuilder(); var glow = new MeshBuilder();
            int steps = Mathf.CeilToInt((a1 - a0) / 2.5f);
            Vector3 P(float a, float r, float y) { float t = a * Mathf.Deg2Rad; return c + new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); }
            float Y(float a) => Mathf.Lerp(y0, y1, Mathf.InverseLerp(a0, a1, a));
            Vector2 XZ(Vector3 p) => new(p.x, p.z);
            Vector2 Arc(float a, float r, float y) => new(a * Mathf.Deg2Rad * r, y);
            float rin = radius - half, rout = radius + half; const float thick = .55f, wallH = 1.05f, wallT = .28f;
            var soffit = spineSoffit ? spineSoffit : spineCon;
            // a ring band between two radii at heights ya/yb (vertical when r0 == r1), wound to face `outward` (+1 out, -1 in, 0 up/down by dy)
            // a band between two (radius, height) points swept from aa to ab, wound to face sr·outward + su·up
            void Band(Material m, float aa, float ab, float r0, float r1, float ya0, float ya1, float yb0, float yb1, float sr, float su, bool planar)
            {
                Vector3 p0 = P(aa, r0, ya0), p1 = P(aa, r1, ya1), p2 = P(ab, r1, yb1), p3 = P(ab, r0, yb0);
                Vector2 u0, u1, u2, u3;
                if (planar) { u0 = XZ(p0); u1 = XZ(p1); u2 = XZ(p2); u3 = XZ(p3); }
                else { u0 = Arc(aa, r0, ya0); u1 = Arc(aa, r1, ya1); u2 = Arc(ab, r1, yb1); u3 = Arc(ab, r0, yb0); }
                var mid = (p0 + p2) * .5f; var outward = mid - c; outward.y = 0; outward.Normalize();
                var want = outward * sr + Vector3.up * su;
                if (Vector3.Dot(Vector3.Cross(p2 - p0, p1 - p0), want) >= 0) mb.Quad(m, p0, p1, p2, p3, u0, u1, u2, u3); else mb.Quad(m, p3, p2, p1, p0, u3, u2, u1, u0);
            }
            for (int s = 0; s < steps; s++)
            {
                float aa = a0 + (a1 - a0) * s / steps, ab = a0 + (a1 - a0) * (s + 1) / steps;
                float ya = Y(aa), yb = Y(ab);
                // deck (up), soffit (down)
                Band(spineAsphalt, aa, ab, rin, rout, ya, ya, yb, yb, 0, 1, true);
                if (ya > .6f) Band(soffit, aa, ab, rin, rout, ya - thick, ya - thick, yb - thick, yb - thick, 0, -1, true);
                // outer wall: inside face, rounded coping (three facets), outside face; open where a deck joins
                if (wallGap == null || !wallGap(aa))
                {
                    float ro = rout + wallT;
                    Band(spineCon, aa, ab, rout, rout, ya, ya + wallH - .06f, yb, yb + wallH - .06f, -1, 0, false);
                    Band(spineCon, aa, ab, rout, rout + .07f, ya + wallH - .06f, ya + wallH, yb + wallH - .06f, yb + wallH, -1, 1, false);
                    Band(spineCon, aa, ab, rout + .07f, ro - .07f, ya + wallH, ya + wallH, yb + wallH, yb + wallH, 0, 1, true);
                    Band(spineCon, aa, ab, ro - .07f, ro, ya + wallH, ya + wallH - .06f, yb + wallH, yb + wallH - .06f, 1, 1, false);
                    Band(spineCon, aa, ab, ro, ro, ya - thick, ya + wallH - .06f, yb - thick, yb + wallH - .06f, 1, 0, false);
                    // a recessed light line in the inside face, every step
                    glow.Quad(spineCool, P(ab, rout - .01f, yb + .74f), P(aa, rout - .01f, ya + .74f), P(aa, rout - .01f, ya + .78f), P(ab, rout - .01f, yb + .78f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
                // inner kerb: a rounded nose (face, round, top)
                Band(spineCon, aa, ab, rin, rin, ya, ya + .12f, yb, yb + .12f, 1, 0, false);
                Band(spineCon, aa, ab, rin, rin - .06f, ya + .12f, ya + .17f, yb + .12f, yb + .17f, 1, 1, false);
                Band(spineCon, aa, ab, rin - .06f, rin - .45f, ya + .17f, ya + .17f, yb + .17f, yb + .17f, 0, 1, true);
                // painted lane edges
                Band(spineWhite, aa, ab, rout - .5f, rout - .38f, ya + .006f, ya + .006f, yb + .006f, yb + .006f, 0, 1, true);
                Band(spineWhite, aa, ab, rin + .38f, rin + .5f, ya + .006f, ya + .006f, yb + .006f, yb + .006f, 0, 1, true);
                if (columns && s % 16 == 8 && ya > 3) mb.Box(spineCon, P(aa, rout + 1.0f, 0) - new Vector3(.45f, 0, .45f), P(aa, rout + 1.0f, ya - thick) + new Vector3(.45f, 0, .45f));
            }
            // the core: a round shaft with a band of light at every turn
            float coreR = rin - .45f, topY = y1 + 3;
            const int cs = 40;
            for (int k = 0; k < cs; k++)
            {
                float ka = k * 360f / cs, kb = (k + 1) * 360f / cs;
                mb.Quad(spineCon, P(ka, coreR, 0), P(kb, coreR, 0), P(kb, coreR, topY), P(ka, coreR, topY), Arc(ka, coreR, 0), Arc(kb, coreR, 0), Arc(kb, coreR, topY), Arc(ka, coreR, topY));
            }
            for (float y = 2.6f; y < topY - 1; y += 4.4f)
                for (int k = 0; k < cs; k++)
                {
                    float ka = k * 360f / cs, kb = (k + 1) * 360f / cs;
                    glow.Quad(spineLamp, P(ka, coreR + .02f, y), P(kb, coreR + .02f, y), P(kb, coreR + .02f, y + .06f), P(ka, coreR + .02f, y + .06f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
            var go = mb.Bake(name, spineRoot, true, true); go.layer = 10;
            if (go.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            glow.Bake(name + " lights", spineRoot, false);
            RecordLight(c + Vector3.up * (y1 * .5f), Vector3.zero, new Color(1f, .78f, .55f), 26, 5000, 0);
            RecordLight(c + Vector3.up * (y1 + 2), Vector3.zero, new Color(.8f, .9f, 1f), 24, 3500, 0);
        }

    }
}
