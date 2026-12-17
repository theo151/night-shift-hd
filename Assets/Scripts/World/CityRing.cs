using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// THE HALO LOOP: a four-lane elevated expressway ringing the whole district, 90 m out from its last street. It
    /// closes the city's edge (no more streets running into empty asphalt). Its lit barriers, gantries and pillars read
    /// as a wall of light from inside, and outside it the freight yards stack containers and billboard towers up to
    /// the land. The corners are banked and carry quarter-pipe walls you can ride (<see cref="WallRide"/>). Four on-ramps
    /// climb from the apron, and the Spine still passes overhead at the west and east gates, where the highways run out
    /// into the Wilds.
    /// </summary>
    public partial class City
    {
        public const float RingOffset = 90, RingR = 70, RingY = 5.0f, RingHalf = 11;
        Transform ringRoot;

        static void Q2(MeshBuilder mb, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        { mb.Quad(m, a, b, c, d, ua, ub, uc, ud); mb.Quad(m, d, c, b, a, ud, uc, ub, ua); }
        struct RingPt { public Vector3 p, t, n; public float bank, pipe; public bool corner; }

        List<RingPt> RingPath(float step)
        {
            var pts = new List<RingPt>();
            float D = RingOffset, R = RingR;
            var cs = new[] { new Vector3(-D + R, 0, -D + R), new Vector3(SizeX + D - R, 0, -D + R), new Vector3(SizeX + D - R, 0, SizeZ + D - R), new Vector3(-D + R, 0, SizeZ + D - R) };
            // walk the rounded rectangle anticlockwise seen from above: south edge eastward, east edge north, ...
            float[] startA = { 270, 0, 90, 180 };
            for (int k = 0; k < 4; k++)
            {
                var c0 = cs[k]; var c1 = cs[(k + 1) % 4];
                // corner arc around c0 from startA-90 ... startA (we enter the side at angle startA)
                float a0 = startA[k] - 90, a1 = startA[k]; int arcN = Mathf.CeilToInt(R * Mathf.PI * .5f / step);
                for (int s = 0; s < arcN; s++)
                {
                    float a = Mathf.Lerp(a0, a1, s / (float)arcN) * Mathf.Deg2Rad; var n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    float mid = 1 - Mathf.Abs(s / (float)arcN - .5f) * 2;   // 0 at the arc ends, 1 in the middle
                    pts.Add(new RingPt { p = c0 + n * R, n = n, t = new Vector3(-n.z, 0, n.x), corner = true, bank = 18 * Mathf.SmoothStep(0, 1, Mathf.Clamp01(mid * 1.6f)), pipe = Mathf.SmoothStep(0, 1, Mathf.Clamp01(mid * 3.2f)) });
                }
                // the straight from the end of this corner to the next corner
                var nOut = new Vector3(Mathf.Cos(a1 * Mathf.Deg2Rad), 0, Mathf.Sin(a1 * Mathf.Deg2Rad));
                var from = c0 + nOut * R; var to = c1 + nOut * R; float len = Vector3.Distance(from, to); int sn = Mathf.CeilToInt(len / step);
                var tan = (to - from).normalized;
                for (int s = 0; s < sn; s++) pts.Add(new RingPt { p = Vector3.Lerp(from, to, s / (float)sn), n = nOut, t = tan });
            }
            return pts;
        }

        void BuildRing()
        {
            ringRoot = new GameObject("Halo Loop").transform; ringRoot.SetParent(root, false);
            var asphalt = M("Asphalt"); var con = M("Wall_concrete"); var dark = M("Dark"); var white = M("PaintWhite"); var yellow = M("PaintYellow");
            var neon = M("LampCool"); var red = M("SigRed"); var metal = M("Metal");
            var path = RingPath(3);
            var deck = new MeshBuilder(); var walls = new MeshBuilder(); var pipes = new MeshBuilder(); var glow = new MeshBuilder(); var lines = new MeshBuilder(); var piers = new MeshBuilder();
            const float thick = 1.2f, barrier = 1.25f, Rq = 8f, pipeTop = 6f;
            float spineZ = SpineLine * P;
            // cross-section at a path point, lateral u (+ = outward)
            Vector3 X(RingPt q, float u, float dy = 0) => q.p + q.n * u + Vector3.up * (RingY + u * Mathf.Tan(q.bank * Mathf.Deg2Rad) + dy);
            // the quarter-pipe profile for a corner point: deck edge, an arc up to vertical, then a straight wall
            List<Vector3> Pipe(RingPt q)
            {
                var l = new List<Vector3>(); var e = X(q, RingHalf); l.Add(e);
                float b = q.bank * Mathf.Deg2Rad, r = Mathf.Lerp(1.2f, Rq, q.pipe); int N = 8; var p = e;
                for (int k = 1; k <= N; k++)
                {
                    float th = Mathf.Lerp(b, Mathf.PI * .5f, (k - .5f) / N), seg = r * (Mathf.PI * .5f - b) / N;
                    p += (q.n * Mathf.Cos(th) + Vector3.up * Mathf.Sin(th)) * seg; l.Add(p);
                }
                l.Add(p + Vector3.up * Mathf.Lerp(barrier, pipeTop, q.pipe)); return l;
            }
            float v = 0;
            for (int i = 0; i < path.Count; i++)
            {
                var a = path[i]; var b = path[(i + 1) % path.Count]; float d = Vector3.Distance(a.p, b.p); float v1 = v + d;
                // deck top (wound to face up), soffit, inner fascia
                deck.Quad(asphalt, X(a, RingHalf), X(b, RingHalf), X(b, -RingHalf), X(a, -RingHalf), new Vector2(2 * RingHalf, v) * .25f, new Vector2(2 * RingHalf, v1) * .25f, new Vector2(0, v1) * .25f, new Vector2(0, v) * .25f);
                deck.Quad(con, X(a, -RingHalf, -thick), X(b, -RingHalf, -thick), X(b, RingHalf, -thick), X(a, RingHalf, -thick), Vector2.zero, new Vector2(d, 0), new Vector2(d, 22), new Vector2(0, 22));
                // inner barrier: concrete with a cyan strip (open where an on-ramp merges)
                Vector3 ia = X(a, -RingHalf), ib = X(b, -RingHalf);
                bool merge = RampMerge(a.p);
                if (!merge) Q2(walls, con, ia + Vector3.down * thick, ib + Vector3.down * thick, ib + Vector3.up * barrier, ia + Vector3.up * barrier, new Vector2(v, 0), new Vector2(v1, 0), new Vector2(v1, 2.4f), new Vector2(v, 2.4f));
                if (!merge) Q2(walls, con, ib + Vector3.up * barrier + a.n * .35f, ia + Vector3.up * barrier + a.n * .35f, ia + a.n * .35f, ib + b.n * .35f, new Vector2(v1, 2.4f), new Vector2(v, 2.4f), new Vector2(v, 0), new Vector2(v1, 0));
                if (!merge) Q2(walls, con, ia + Vector3.up * barrier, ib + Vector3.up * barrier, ib + Vector3.up * barrier + b.n * .35f, ia + Vector3.up * barrier + a.n * .35f, Vector2.zero, Vector2.one, Vector2.one, Vector2.zero);
                if (!merge) Q2(glow, neon, ib + Vector3.up * .55f + b.n * .36f, ia + Vector3.up * .55f + a.n * .36f, ia + Vector3.up * .65f + a.n * .36f, ib + Vector3.up * .65f + b.n * .36f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                // outer: a plain barrier on the straights, the quarter-pipe on the corners (always the pipe mesh, so it blends)
                var pa = Pipe(a); var pb = Pipe(b); var ow = a.corner && b.corner && (a.pipe > .05f || b.pipe > .05f) ? pipes : walls;
                for (int k = 0; k < pa.Count - 1; k++)
                    Q2(ow, con, pa[k], pb[k], pb[k + 1], pa[k + 1], new Vector2(v, k), new Vector2(v1, k), new Vector2(v1, k + 1), new Vector2(v, k + 1));
                // back of the wall, the outer fascia down to the soffit
                var ta = pa[pa.Count - 1] + a.n * .35f; var tb = pb[pb.Count - 1] + b.n * .35f;
                Q2(ow, con, pb[pb.Count - 1], pa[pa.Count - 1], ta, tb, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                Q2(ow, con, tb, ta, X(a, RingHalf + .35f, -thick), X(b, RingHalf + .35f, -thick), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                // neon along the top of the pipe: magenta on the riding walls, red on the straights
                Q2(glow, a.corner ? M("SigAmber") : red, pa[pa.Count - 1] + Vector3.down * .3f - a.n * .01f, pb[pb.Count - 1] + Vector3.down * .3f - b.n * .01f, pb[pb.Count - 1] + Vector3.down * .15f - b.n * .01f, pa[pa.Count - 1] + Vector3.down * .15f - a.n * .01f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                // lane lines: edges solid, three dashed dividers
                var lift = Vector3.up * .03f;
                LineStrip(lines, white, X(a, -RingHalf + .5f) + lift, X(b, -RingHalf + .5f) + lift, a.n, b.n, .16f);
                LineStrip(lines, white, X(a, RingHalf - .5f) + lift, X(b, RingHalf - .5f) + lift, a.n, b.n, .16f);
                if (((int)(v / 6)) % 2 == 0) foreach (float u in new[] { -5f, 0f, 5f }) LineStrip(lines, u == 0 ? yellow : white, X(a, u) + lift, X(b, u) + lift, a.n, b.n, .14f);
                // piers every ~24 m: twin columns with a cap beam
                if (Mathf.Floor(v1 / 24) != Mathf.Floor(v / 24))
                {
                    var c = a.p; float top = RingY - thick;
                    foreach (float u in new[] { -6.5f, 6.5f }) { var cp = c + a.n * u; piers.Box(con, cp + new Vector3(-.9f, 0, -.9f), cp + new Vector3(.9f, top + u * Mathf.Tan(a.bank * Mathf.Deg2Rad), .9f)); }
                    var lo = c - a.n * 9 + Vector3.up * (top - 1.2f); var hi = c + a.n * 9 + Vector3.up * top;
                    if (!a.corner) piers.Box(con, Vector3.Min(lo, hi) - a.t * .9f + Vector3.down * 0, Vector3.Max(lo, hi) + a.t * .9f);
                }
                // gantries every 132 m: a steel frame over the lanes with lights and a HALO sign strip
                if (Mathf.Floor(v1 / 132) != Mathf.Floor(v / 132) && !a.corner && Mathf.Abs(a.p.z - spineZ) > 25)
                {
                    foreach (float u in new[] { -RingHalf - .3f, RingHalf + .3f }) { var gp = X(a, u); piers.Box(metal, gp + new Vector3(-.25f, 0, -.25f), gp + new Vector3(.25f, 7.2f, .25f)); }
                    var g0 = X(a, -RingHalf - .3f) + Vector3.up * 7.2f; var g1 = X(a, RingHalf + .3f) + Vector3.up * 7.2f;
                    piers.Box(metal, Vector3.Min(g0, g1) + new Vector3(-.3f, 0, -.3f) - a.t * .2f, Vector3.Max(g0, g1) + new Vector3(.3f, .9f, .3f) + a.t * .2f);
                    var m0 = Vector3.Lerp(g0, g1, .2f); var m1 = Vector3.Lerp(g0, g1, .8f);
                    glow.Box(neon, Vector3.Min(m0, m1) - a.t * .32f + Vector3.up * .1f, Vector3.Max(m0, m1) - a.t * .3f + Vector3.up * .8f);
                    RecordLight(X(a, 0) + Vector3.up * 6.8f, Vector3.down, new Color(.6f, .9f, 1f), 26, 9000, 120);
                }
                // lamps between gantries
                else if (Mathf.Floor(v1 / 44) != Mathf.Floor(v / 44)) RecordLight(X(a, -RingHalf + 1) + Vector3.up * 5, Vector3.down, new Color(1f, .58f, .3f), 22, 5000, 120);
                v = v1;
            }
            var deckGo = deck.Bake("Halo deck", ringRoot, true, true); deckGo.layer = 10;
            if (deckGo.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) deckGo.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            var wallGo = walls.Bake("Halo walls", ringRoot, true, true); wallGo.layer = 10;
            var pipeGo = pipes.Bake("Halo riding walls", ringRoot, true, true); pipeGo.layer = 10; pipeGo.AddComponent<WallRide>();
            if (pipeGo.TryGetComponent<MeshFilter>(out var pmf) && pmf.sharedMesh) pipeGo.AddComponent<MeshCollider>().sharedMesh = pmf.sharedMesh;
            if (wallGo.TryGetComponent<MeshFilter>(out var wf) && wf.sharedMesh) wallGo.AddComponent<MeshCollider>().sharedMesh = wf.sharedMesh;
            var pierGo = piers.Bake("Halo piers", ringRoot, true, true); pierGo.layer = 10;
            if (pierGo.TryGetComponent<MeshFilter>(out var pf) && pf.sharedMesh) pierGo.AddComponent<MeshCollider>().sharedMesh = pf.sharedMesh;
            glow.Bake("Halo neon", ringRoot, false); lines.Bake("Halo lines", ringRoot, false);
            RingRamps(con, asphalt, white, neon);
            Freight(); FreightKit();
        }

        (Vector3 start, Vector3 dir)[] RampDefs()
        {
            float len = 130, inner = RingOffset - RingHalf - 5.5f, cx = SizeX * .5f;
            return new[] { (new Vector3(cx - len, 0, -inner), Vector3.right), (new Vector3(cx + len, 0, SizeZ + inner), Vector3.left),
                           (new Vector3(-inner, 0, 3 * P - len * .5f), Vector3.forward), (new Vector3(SizeX + inner, 0, 3 * P + len * .5f), Vector3.back) };
        }
        bool RampMerge(Vector3 ringPoint)
        {
            foreach (var (st, dir) in RampDefs())
            {
                var d = ringPoint - st; d.y = 0; float along = Vector3.Dot(d, dir), across = Vector3.Cross(dir, d).magnitude;
                if (along > 130 * .72f && along < 133 && across < 20) return true;
            }
            return false;
        }

        /// <summary>Four on-ramps from the apron, each rising alongside the inner edge of the loop and merging into it.</summary>
        void RingRamps(Material con, Material asphalt, Material white, Material neon)
        {
            var mb = new MeshBuilder(); var lines = new MeshBuilder(); var glow = new MeshBuilder();
            const float half = 5.5f, len = 130, thick = 1.0f;
            float D = RingOffset, inner = D - RingHalf - half;   // ramp centreline, just inside the loop
            float cx = SizeX * .5f, cz = SizeZ * .5f;
            // each ramp: start on the ground, run parallel to its side of the loop, finish level with the deck
            var ramps = new[]
            {
                (start: new Vector3(cx - len, 0, -inner), dir: Vector3.right, side: Vector3.back),
                (start: new Vector3(cx + len, 0, SizeZ + inner), dir: Vector3.left, side: Vector3.forward),
                (start: new Vector3(-inner, 0, 3 * P - len * .5f), dir: Vector3.forward, side: Vector3.left),
                (start: new Vector3(SizeX + inner, 0, 3 * P + len * .5f), dir: Vector3.back, side: Vector3.right),
            };
            foreach (var (start, dir, side) in ramps)
            {
                var right = Vector3.Cross(Vector3.up, dir);
                for (int k = 0; k < 40; k++)
                {
                    float s0 = len * k / 40f, s1 = len * (k + 1) / 40f;
                    float y0 = RingY * Mathf.SmoothStep(0, 1, s0 / len), y1 = RingY * Mathf.SmoothStep(0, 1, s1 / len);
                    var a = start + dir * s0 + Vector3.up * y0; var b = start + dir * s1 + Vector3.up * y1;
                    // the outer edge (toward the loop) widens at the top so the ramp merges with the deck
                    float wOut = half;
                    Q2(mb, asphalt, a - right * half, b - right * half, b + right * wOut, a + right * wOut, new Vector2(0, s0) * .25f, new Vector2(0, s1) * .25f, new Vector2(1, s1) * .25f, new Vector2(1, s0) * .25f);
                    if (y0 > .3f) Q2(mb, con, b - right * half + Vector3.down * thick, a - right * half + Vector3.down * thick, a + right * wOut + Vector3.down * thick, b + right * wOut + Vector3.down * thick, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    // side walls: the city side always, the loop side until the merge
                    foreach (var sgn in new[] { -1f, 1f })
                    {
                        if (sgn > 0 && k > 28) continue;
                        float w = sgn > 0 ? wOut : half; var ea = a + right * sgn * w; var eb = b + right * sgn * w;
                        Q2(mb, con, ea + Vector3.down * Mathf.Max(.2f, y0), eb + Vector3.down * Mathf.Max(.2f, y1), eb + Vector3.up * 1.1f, ea + Vector3.up * 1.1f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                        Q2(mb, con, eb + Vector3.down * Mathf.Max(.2f, y1), ea + Vector3.down * Mathf.Max(.2f, y0), ea + Vector3.up * 1.1f, eb + Vector3.up * 1.1f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                        Q2(glow, neon, ea + Vector3.up * .5f - right * sgn * .02f, eb + Vector3.up * .5f - right * sgn * .02f, eb + Vector3.up * .6f - right * sgn * .02f, ea + Vector3.up * .6f - right * sgn * .02f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    }
                    if (k % 2 == 0) LineStrip(lines, white, a + Vector3.up * .03f, b + Vector3.up * .03f, right, right, .14f);
                }
                // a lit sign at the foot of each ramp
                var foot = start + Vector3.up * 4.6f; glow.Box(M("SigAmber"), foot - right * 3 - dir * .1f, foot + right * 3 + Vector3.up * .5f - dir * .05f);
                RecordLight(foot, Vector3.down, new Color(1f, .7f, .35f), 16, 3500, 120);
            }
            var go = mb.Bake("Halo ramps", ringRoot, true, true); go.layer = 10;
            if (go.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            lines.Bake("Halo ramp lines", ringRoot, false); glow.Bake("Halo ramp neon", ringRoot, false);
        }

        /// <summary>Outside the loop: freight yards of stacked containers and billboard towers, so the horizon is a working edge, not a void.</summary>
        void Freight()
        {
            var mb = new MeshBuilder(); var glow = new MeshBuilder(); var r = new Rng(9911);
            var cols = new[] { new Color(.45f, .08f, .05f), new Color(.06f, .2f, .35f), new Color(.5f, .35f, .05f), new Color(.12f, .3f, .15f), new Color(.3f, .3f, .32f), new Color(.6f, .55f, .5f) };
            var mats = new Material[cols.Length]; for (int k = 0; k < cols.Length; k++) mats[k] = Paint(M("Frame"), cols[k], "Container " + k);
            float spineZ = SpineLine * P;
            void Row(Vector3 a, Vector3 b, bool alongX)
            {
                float len = Vector3.Distance(a, b); var dir = (b - a).normalized;
                for (float s = 0; s < len; s += r.Range(12.5f, 15f))
                {
                    var p = a + dir * s; if (Mathf.Abs(p.z - spineZ) < 40 && !alongX) continue;   // keep the highway gates open
                    int stack = r.Range(1, 5);
                    for (int h = 0; h < stack; h++)
                    {
                        var m = mats[r.Range(0, mats.Length)]; float y = h * 2.6f; var off = (alongX ? Vector3.forward : Vector3.right) * r.Range(-.4f, .4f);
                        Vector3 lo = alongX ? new Vector3(p.x, y, p.z - 1.22f) : new Vector3(p.x - 1.22f, y, p.z), hi = alongX ? new Vector3(p.x + 12.2f, y + 2.59f, p.z + 1.22f) : new Vector3(p.x + 1.22f, y + 2.59f, p.z + 12.2f);
                        mb.Box(m, lo + off, hi + off);
                        // ribs on the long faces
                        for (float t = .4f; t < 12; t += .6f)
                        {
                            if (alongX) { mb.Box(m, new Vector3(lo.x + t, y + .1f, lo.z - .04f) + off, new Vector3(lo.x + t + .12f, y + 2.5f, lo.z) + off); mb.Box(m, new Vector3(lo.x + t, y + .1f, hi.z) + off, new Vector3(lo.x + t + .12f, y + 2.5f, hi.z + .04f) + off); }
                            else { mb.Box(m, new Vector3(lo.x - .04f, y + .1f, lo.z + t) + off, new Vector3(lo.x, y + 2.5f, lo.z + t + .12f) + off); mb.Box(m, new Vector3(hi.x, y + .1f, lo.z + t) + off, new Vector3(hi.x + .04f, y + 2.5f, lo.z + t + .12f) + off); }
                        }
                    }
                }
            }
            float o1 = RingOffset + 40, o2 = RingOffset + 75;
            foreach (float o in new[] { o1, o2 })
            {
                Row(new Vector3(-o, 0, -o), new Vector3(SizeX + o - 12, 0, -o), true);
                Row(new Vector3(-o, 0, SizeZ + o), new Vector3(SizeX + o - 12, 0, SizeZ + o), true);
                Row(new Vector3(-o, 0, -o + 14), new Vector3(-o, 0, SizeZ + o - 14), false);
                Row(new Vector3(SizeX + o, 0, -o + 14), new Vector3(SizeX + o, 0, SizeZ + o - 14), false);
            }
            // billboard towers: a mast and a lit screen facing the city, every ~190 m around the outside
            var ads = M("Sign");
            for (int side = 0; side < 4; side++)
                for (float s = 140; s < (side % 2 == 0 ? SizeX : SizeZ); s += 190)
                {
                    Vector3 p, face;
                    switch (side) { case 0: p = new Vector3(s, 0, -RingOffset - 55); face = Vector3.forward; break; case 1: p = new Vector3(SizeX + RingOffset + 55, 0, s); face = Vector3.left; break; case 2: p = new Vector3(SizeX - s, 0, SizeZ + RingOffset + 55); face = Vector3.back; break; default: p = new Vector3(-RingOffset - 55, 0, SizeZ - s); face = Vector3.right; break; }
                    if (Mathf.Abs(p.z - spineZ) < 50) continue;
                    var right = Vector3.Cross(Vector3.up, face);
                    mb.Box(M("Metal"), p + new Vector3(-.8f, 0, -.8f), p + new Vector3(.8f, 26, .8f));
                    mb.Box(M("Fascia"), p + Vector3.up * 26 - right * 12 - face * .5f, p + Vector3.up * 38 + right * 12 + face * .2f);
                    Q2(glow, r.Chance(.5f) ? M("SigRed") : M("LampCool"), p + Vector3.up * 26.6f - right * 11.4f + face * .22f, p + Vector3.up * 26.6f + right * 11.4f + face * .22f, p + Vector3.up * 37.4f + right * 11.4f + face * .22f, p + Vector3.up * 37.4f - right * 11.4f + face * .22f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    RecordLight(p + Vector3.up * 30 + face * 8, Vector3.zero, new Color(1f, .45f, .5f), 40, 20000, 0);
                }
            var go = mb.Bake("Freight yards", ringRoot, true, true); go.layer = 10;
            if (go.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            glow.Bake("Freight yard signs", ringRoot, false);
        }
    }

    /// <summary>A surface the cab can ride at speed: while the wheels are on it, gravity pulls into the surface.</summary>
    public class WallRide : MonoBehaviour { }
}
