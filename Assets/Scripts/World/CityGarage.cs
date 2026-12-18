using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The multi-storey car park: four decks and a roof round a helix. Built like the real thing: a slab with downstand
    /// beams and column girders, sprinkler mains, cable trays, caged fluorescent battens; painted bays, aisle arrows and
    /// a hatched edge round the ramp well; each level has its own colour on the column bases and its number stencilled on
    /// the columns and the floor; oil stains in the bays. Every surface carries world-scale UVs, so nothing smears.
    /// Scanned surfaces come from Art/Surfaces (built into Resources/Mats/Surfaces by the editor's SurfaceFactory);
    /// until they exist the stand-ins are the project's own concrete stocks at the right scale.
    /// </summary>
    public partial class City
    {
        static readonly Color[] LevelColours = { new(.06f, .55f, .55f), new(.85f, .52f, .06f), new(.78f, .1f, .42f), new(.42f, .72f, .1f), new(.2f, .4f, .9f) };

        static Material Surface(string key, Material fallback)
        {
            var m = Resources.Load<Material>("Mats/Surfaces/" + key);
            return m ? m : fallback;
        }

        static Material Paint(Material from, Color c, string name)
        {
            var m = new Material(from) { name = name }; m.SetColor("_BaseColor", c); return m;
        }

        void BuildGarage()
        {
            var c = GarageCenter; float half = P * .5f - Road - Walk + 1.5f;   // 31.5: the whole lot
            const int decks = 4; const float storey = 4.4f, slab = .5f, holeR = 17.0f; float roofY = decks * storey + Kerb;   // holeR: the helix wall (11.5 + 5.2 + .28) closes the well exactly, no gap to the sky
            var floorM = Surface("garage_floor", Mats.Finish("Car park floor", "Precast", new Color(.46f, .46f, .45f), 0, .28f, .72f, 1f / 4, .45f));
            var ceilM = Surface("garage_ceiling", Mats.Finish("Car park soffit", "Precast", new Color(.66f, .65f, .62f), 0, .08f, .32f, 1f / 5, .55f));
            var colM = Surface("garage_column", Mats.Finish("Car park column", "Precast", new Color(.72f, .71f, .68f), 0, .12f, .42f, 1f / 3, .4f));
            var rampM = Surface("garage_ramp", null);
            var wallM = Surface("garage_wall", Mats.Finish("Car park wall", "Precast", new Color(.58f, .57f, .54f), 0, .1f, .45f, 1f / 4, .6f));
            var white = Paint(M("PaintWhite"), new Color(.82f, .82f, .78f), "Bay line"); var yellow = Paint(M("PaintYellow"), new Color(.86f, .62f, .08f), "Hatch");
            var red = Paint(M("PaintRed"), new Color(.62f, .05f, .04f), "Sprinkler main"); var dark = M("Dark"); var metal = M("Metal");
            var levelPaint = new Material[decks + 1]; for (int l = 0; l <= decks; l++) levelPaint[l] = Paint(M("PaintWhite"), LevelColours[l], "Level " + l);
            var mb = new MeshBuilder(); var glow = new MeshBuilder(); var r = new Rng(9137);
            Vector2 XZ(Vector3 p) => new(p.x, p.z);
            Vector3 Pt(float a, float rad, float y) => c + new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
            float Sq(float a) => half / Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a)));
            var cols = new List<Vector2>();
            for (float u = -half + 2; u <= half - 2; u += 14.5f) for (float v = -half + 2; v <= half - 2; v += 14.5f) if (u * u + v * v >= (holeR + 2.5f) * (holeR + 2.5f)) cols.Add(new Vector2(u, v));
            // a segment of a straight run along x (or z) with the ramp well cut out of it
            IEnumerable<(float, float)> Clip(float lo, float hi, float across, float clear)
            {
                float rr = holeR + clear; if (Mathf.Abs(across) >= rr) { yield return (lo, hi); yield break; }
                float k = Mathf.Sqrt(rr * rr - across * across); if (-k > lo) yield return (lo, -k); if (k < hi) yield return (k, hi);
            }
            const int segs = 96;
            for (int d = 0; d <= decks; d++)
            {
                float y = d == 0 ? .02f : d * storey + Kerb;
                // ---- the slab: deck surface and (for decks above ground) its soffit, planar UVs so nothing stretches
                for (int s = 0; s < segs; s++)
                {
                    float a0 = s * Mathf.PI * 2 / segs, a1 = (s + 1) * Mathf.PI * 2 / segs;
                    Vector3 p0 = Pt(a0, holeR, y), p1 = Pt(a0, Sq(a0), y), p2 = Pt(a1, Sq(a1), y), p3 = Pt(a1, holeR, y);
                    mb.Quad(floorM, p0, p1, p2, p3, XZ(p0), XZ(p1), XZ(p2), XZ(p3));
                    if (d > 0)
                    {
                        var dn = Vector3.down * slab;
                        mb.Quad(ceilM, p3 + dn, p2 + dn, p1 + dn, p0 + dn, XZ(p3), XZ(p2), XZ(p1), XZ(p0));
                        // slab edge round the well (seen from the helix), and the upstand round the well: inner face, top, deck face
                        float u0 = a0 * holeR, u1 = a1 * holeR; var inward = c - Pt((a0 + a1) * .5f, holeR, y); inward.y = 0; inward.Normalize();
                        Facing(mb, wallM, p0 + dn, p3 + dn, p3, p0, inward, new(u0, y - slab), new(u1, y - slab), new(u1, y), new(u0, y));
                        float mid = (a0 + a1) * .5f * Mathf.Rad2Deg;
                        if (Mathf.Abs(Mathf.DeltaAngle(mid, 0)) > 24)
                        {
                            var up = Vector3.up * .9f; Vector3 q0 = Pt(a0, holeR + .25f, y), q3 = Pt(a1, holeR + .25f, y);
                            Facing(mb, wallM, p0, p3, p3 + up, p0 + up, inward, new(u0, y), new(u1, y), new(u1, y + .9f), new(u0, y + .9f));
                            Facing(mb, wallM, q0, q3, q3 + up, q0 + up, -inward, new(u0, y), new(u1, y), new(u1, y + .9f), new(u0, y + .9f));
                            Facing(mb, wallM, p0 + up, p3 + up, q3 + up, q0 + up, Vector3.up, XZ(p0), XZ(p3), XZ(q3), XZ(q0));
                            Facing(glow, M("LampCool"), q0 + up * .84f - inward * .01f, q3 + up * .84f - inward * .01f, q3 + up * .9f - inward * .01f, q0 + up * .9f - inward * .01f, -inward, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                        }
                    }
                    // hatched yellow edge round the well: alternate stripes
                    if (s % 2 == 0)
                    {
                        var h0 = Pt(a0, holeR + .27f, y + .008f); var h1 = Pt(a0, holeR + 1.0f, y + .008f); var h2 = Pt(a1, holeR + 1.0f, y + .008f); var h3 = Pt(a1, holeR + .27f, y + .008f);
                        Facing(mb, yellow, h0, h1, h2, h3, Vector3.up, XZ(h0), XZ(h1), XZ(h2), XZ(h3));
                    }
                }
                // ---- perimeter: parapets on the decks above ground
                if (d > 0)
                {
                    var keep = spineCon; spineCon = Surface("garage_grime", wallM);
                    foreach (var (o, n) in new[] { (new Vector3(-half, 0, 0), Vector3.left), (new Vector3(half, 0, 0), Vector3.right), (new Vector3(0, 0, -half), Vector3.back), (new Vector3(0, 0, half), Vector3.forward) })
                    {
                        var side = new Vector3(n.z, 0, -n.x) * half; var basePt = c + o + Vector3.up * y;
                        ParapetWall(mb, basePt - side, basePt + side, n, 1.1f, slab, 0, 2 * half);
                        // a steel rail above the upstand
                        var inn = -n * .16f + Vector3.up * 1.55f;
                        mb.Tube(metal, new[] { basePt - side + inn, basePt + side + inn }, .045f, 6);
                    }
                    spineCon = keep;
                }
                // ---- floor paint: bays along the walls, aisle arrows round the ring, the level number at the ramp mouth
                foreach (var n in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
                {
                    var t = new Vector3(n.z, 0, -n.x);
                    for (float s = -half + 6.5f; s <= half - 6.5f; s += 2.5f)
                    {
                        var a = c + n * (half - .35f) + t * s; var b = c + n * (half - 5.6f) + t * s;
                        bool hitsColumn = false; foreach (var cp in cols) { var q = c + new Vector3(cp.x, 0, cp.y); if (DistToSegmentXZ(q, a, b) < .75f) { hitsColumn = true; break; } }
                        if (hitsColumn) continue;
                        Stripe(mb, white, a + Vector3.up * (y + .008f), b + Vector3.up * (y + .008f), .11f);
                        if (r.Chance(.42f) && s < half - 8) StainAt(c + n * (half - 3.1f) + t * (s + 1.25f) + Vector3.up * y, r);
                    }
                    // a stop line across the aisle and an arrow pointing the way round (counter-clockwise, as the helix runs)
                    var mid = c + n * ((holeR + .9f + half - 5.8f) * .5f);
                    var along = Vector3.Cross(Vector3.up, n).normalized * -1;   // counter-clockwise tangent seen from above
                    Arrow(mb, white, mid + Vector3.up * (y + .008f), along, 1);
                }
                Digit7(mb, levelPaint[d], c + new Vector3(holeR + 3.4f, y + .009f, -2.6f), Vector3.forward, Vector3.left, 2.4f, d + 1, true);
                // ---- under the slab above: girders, beams, sprinkler mains, cable trays and light battens
                if (d < decks)
                {
                    float cy = (d + 1) * storey + Kerb - slab;   // soffit height of this level
                    var colXs = new SortedSet<float>(); foreach (var cp in cols) colXs.Add(cp.x);
                    foreach (float x in colXs)
                        foreach (var (z0, z1) in Clip(-half, half, x, .3f))
                            mb.Box(ceilM, c + new Vector3(x - .3f, cy - .78f, z0), c + new Vector3(x + .3f, cy, z1));
                    for (float z = -half + 2.9f; z < half - 1; z += 2.9f)
                        foreach (var (x0, x1) in Clip(-half, half, z, .2f))
                            mb.Box(ceilM, c + new Vector3(x0, cy - .46f, z - .13f), c + new Vector3(x1, cy, z + .13f));
                    // sprinkler mains with pendant heads, and a cable tray along the west wall
                    foreach (float z in new[] { -half + 7.2f, half - 7.2f })
                    {
                        mb.Tube(red, new[] { c + new Vector3(-half + .5f, cy - .62f, z), c + new Vector3(half - .5f, cy - .62f, z) }, .07f, 8);
                        for (float x = -half + 2; x < half - 1; x += 3.1f) mb.Box(metal, c + new Vector3(x - .03f, cy - .74f, z - .03f), c + new Vector3(x + .03f, cy - .62f, z + .03f));
                    }
                    var tx = -half + 1.6f;
                    mb.Box(metal, c + new Vector3(tx - .25f, cy - .74f, -half + .5f), c + new Vector3(tx + .25f, cy - .72f, half - .5f));
                    mb.Box(metal, c + new Vector3(tx - .25f, cy - .74f, -half + .5f), c + new Vector3(tx - .23f, cy - .64f, half - .5f));
                    mb.Box(metal, c + new Vector3(tx + .23f, cy - .74f, -half + .5f), c + new Vector3(tx + .25f, cy - .64f, half - .5f));
                    mb.Tube(dark, new[] { c + new Vector3(tx - .1f, cy - .69f, -half + .5f), c + new Vector3(tx - .1f, cy - .69f, half - .5f) }, .04f, 6);
                    mb.Tube(dark, new[] { c + new Vector3(tx + .08f, cy - .69f, -half + .5f), c + new Vector3(tx + .08f, cy - .69f, half - .5f) }, .03f, 6);
                    // caged battens in every other beam bay; one in five has failed
                    int lit = 0;
                    for (float z = -half + 4.35f; z < half - 2; z += 5.8f)
                        for (float x = -half + 4; x < half - 3; x += 6.2f)
                        {
                            if (x * x + z * z < (holeR + 2.2f) * (holeR + 2.2f)) continue;
                            var lp = c + new Vector3(x, cy - .5f, z);
                            mb.Box(metal, lp - new Vector3(.78f, 0, .09f), lp + new Vector3(.78f, .06f, .09f));
                            bool dead = r.Chance(.12f);
                            (dead ? mb : glow).Box(dead ? dark : M("LampCool"), lp - new Vector3(.72f, .07f, .05f), lp + new Vector3(.72f, 0, .05f));
                            if (!dead && lit++ % 9 == 0) RecordLight(lp + Vector3.down * .3f, Vector3.zero, new Color(.86f, .95f, 1f), 13, 1500, 0);
                        }
                    shelters.Add(new Bounds(c + Vector3.up * (cy - storey * .5f + slab), new Vector3(half * 2, storey, half * 2)));
                }
            }
            // ---- columns: painted shafts, a level-colour base band, the level number stencilled on all four faces
            foreach (var cp in cols)
            {
                var b0 = c + new Vector3(cp.x, 0, cp.y);
                Reclaim.K.Collider(spineRoot, b0 - new Vector3(.5f, 0, .5f), b0 + new Vector3(.5f, roofY, .5f), "Car park column");
                for (int d = 0; d < decks; d++)
                {
                    float y0 = d == 0 ? 0 : d * storey + Kerb, y1 = (d + 1) * storey + Kerb - slab - .78f;
                    mb.Box(colM, b0 + new Vector3(-.45f, y0 + 1.25f, -.45f), b0 + new Vector3(.45f, y1, .45f));
                    mb.Box(levelPaint[d], b0 + new Vector3(-.46f, y0, -.46f), b0 + new Vector3(.46f, y0 + 1.25f, .46f));
                    mb.Box(white, b0 + new Vector3(-.465f, y0 + 1.25f, -.465f), b0 + new Vector3(.465f, y0 + 1.33f, .465f));
                    foreach (var f in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
                    {
                        var right = Vector3.Cross(Vector3.up, f) * -1; var face = b0 + f * .455f + Vector3.up * (y0 + 1.75f);
                        Vector3 pa = face - right * .32f - f * .01f + Vector3.down * .02f, pb = face + right * .32f + f * .012f + Vector3.up * .98f;
                        mb.Box(dark, Vector3.Min(pa, pb), Vector3.Max(pa, pb));
                        Digit7(mb, levelPaint[d], face + f * .016f + Vector3.up * .12f - right * .2f, right, Vector3.up, .74f, d + 1, false, f);
                    }
                }
            }
            // ---- roof: a tall P on a mast
            var sign = c + new Vector3(half - 3, roofY, half - 3);
            mb.Box(metal, sign - new Vector3(.2f, 0, .2f), sign + new Vector3(.2f, 9, .2f));
            glow.Box(M("LampCool"), sign + new Vector3(-2.2f, 9, -.2f), sign + new Vector3(2.2f, 14.5f, .2f));
            glow.Box(M("NeonPink"), sign + new Vector3(-1.4f, 10, -.26f), sign + new Vector3(-.9f, 13.6f, .26f));
            glow.Box(M("NeonPink"), sign + new Vector3(-.9f, 13.1f, -.26f), sign + new Vector3(.9f, 13.6f, .26f));
            glow.Box(M("NeonPink"), sign + new Vector3(.9f, 11.8f, -.26f), sign + new Vector3(1.4f, 13.6f, .26f));
            glow.Box(M("NeonPink"), sign + new Vector3(-.9f, 11.8f, -.26f), sign + new Vector3(.9f, 12.3f, .26f));
            RecordLight(sign + Vector3.up * 12, Vector3.zero, new Color(1f, .3f, .6f), 26, 5000, 0);
            var go = mb.Bake("Car park", spineRoot, true, true); go.layer = 10;
            if (go.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            glow.Bake("Car park lights", spineRoot, false);
            // the helix through the middle, in the car park's own concrete, meeting every deck at angle 0 (and the roof)
            var (keepCon, keepDeck) = (spineCon, spineAsphalt); var keepWhite = spineWhite; spineWhite = white; spineCon = Surface("garage_grime", wallM); spineAsphalt = floorM; spineSoffit = ceilM;
            BuildHelix(c, 11.5f, Kerb + .03f, roofY, 0, 360 * decks, "Car park helix", 5.2f, a => Mathf.Abs(Mathf.DeltaAngle(a, 0)) < 30 && a > 20, false);
            (spineCon, spineAsphalt) = (keepCon, keepDeck); spineSoffit = null; spineWhite = keepWhite;
        }

        static float DistToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = new Vector2(b.x - a.x, b.z - a.z); var ap = new Vector2(p.x - a.x, p.z - a.z);
            float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude)); return (ap - ab * t).magnitude;
        }

        /// <summary>A painted line on a floor (planar UVs, so the paint picks up the concrete's wear).</summary>
        static void Stripe(MeshBuilder mb, Material m, Vector3 a, Vector3 b, float w)
        {
            var side = Vector3.Cross(Vector3.up, (b - a).normalized) * (w * .5f);
            Vector3 p0 = a - side, p1 = a + side, p2 = b + side, p3 = b - side;
            Facing(mb, m, p0, p1, p2, p3, Vector3.up, new(p0.x, p0.z), new(p1.x, p1.z), new(p2.x, p2.z), new(p3.x, p3.z));
        }

        /// <summary>A quad wound so its face points along <paramref name="toward"/>, whatever order the corners came in.</summary>
        static void Facing(MeshBuilder mb, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 toward, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            if (Vector3.Dot(Vector3.Cross(c - a, b - a), toward) >= 0) mb.Quad(m, a, b, c, d, ua, ub, uc, ud);
            else mb.Quad(m, d, c, b, a, ud, uc, ub, ua);
        }

        /// <summary>A painted aisle arrow: a shaft and a head, 3.2 m long.</summary>
        static void Arrow(MeshBuilder mb, Material m, Vector3 at, Vector3 dir, float scale)
        {
            dir.y = 0; dir.Normalize(); var side = Vector3.Cross(Vector3.up, dir);
            Stripe(mb, m, at - dir * 1.6f * scale, at + dir * .4f * scale, .32f * scale);
            Vector3 tip = at + dir * 1.6f * scale, l = at + dir * .35f * scale - side * .7f * scale, rr = at + dir * .35f * scale + side * .7f * scale;
            Vector3 tl = tip - side * .03f, tr = tip + side * .03f;
            Facing(mb, m, l, tl, tr, rr, Vector3.up, new(l.x, l.z), new(tl.x, tl.z), new(tr.x, tr.z), new(rr.x, rr.z));
        }

        // seven-segment stencils: a b c d e f g (top, top-right, bottom-right, bottom, bottom-left, top-left, middle)
        static readonly int[] SevenSeg = { 0b0111111, 0b0000110, 0b1011011, 0b1001111, 0b1100110, 0b1101101, 0b1111101, 0b0000111, 0b1111111, 0b1101111 };
        /// <summary>A stencilled digit: on the floor (flat) or on a column face (raised 6 mm, facing <paramref name="face"/>).</summary>
        static void Digit7(MeshBuilder mb, Material m, Vector3 origin, Vector3 right, Vector3 up, float h, int digit, bool flat, Vector3 face = default)
        {
            int bits = SevenSeg[Mathf.Clamp(digit, 0, 9)]; float w = h * .55f, t = h * .14f, g = t * .25f;
            void Seg(float x0, float y0, float x1, float y1)
            {
                Vector3 P(float x, float y) => origin + right * x + up * y;
                Vector3 p0 = P(x0, y0), p1 = P(x1, y0), p2 = P(x1, y1), p3 = P(x0, y1);
                if (flat) Facing(mb, m, p0, p1, p2, p3, Vector3.up, new(p0.x, p0.z), new(p1.x, p1.z), new(p2.x, p2.z), new(p3.x, p3.z));
                else { var o = face * .006f; Facing(mb, m, p0 + o, p1 + o, p2 + o, p3 + o, face, Vector2.zero, new(x1 - x0, 0), new(x1 - x0, y1 - y0), new(0, y1 - y0)); }
            }
            float hh = h * .5f;
            if ((bits & 1) != 0) Seg(g, h - t, w - g, h);
            if ((bits & 2) != 0) Seg(w - t, hh + g, w, h - g);
            if ((bits & 4) != 0) Seg(w - t, g, w, hh - g);
            if ((bits & 8) != 0) Seg(g, 0, w - g, t);
            if ((bits & 16) != 0) Seg(0, g, t, hh - g);
            if ((bits & 32) != 0) Seg(0, hh + g, t, h - g);
            if ((bits & 64) != 0) Seg(g, hh - t * .5f, w - g, hh + t * .5f);
        }

        Material oilDecal, tyreDecal; bool decalsLooked;
        /// <summary>An oil stain where a car has stood: an HDRP decal from the surface library, if the library has one.</summary>
        void StainAt(Vector3 p, Rng r)
        {
            if (!decalsLooked) { decalsLooked = true; oilDecal = Resources.Load<Material>("Mats/Surfaces/decal_oil"); tyreDecal = Resources.Load<Material>("Mats/Surfaces/decal_tyre"); }
            var m = r.Chance(.7f) ? oilDecal : tyreDecal; if (!m) return;
            var go = new GameObject("Stain"); go.SetActive(false); go.transform.SetParent(spineRoot, false);
            go.transform.SetPositionAndRotation(p + Vector3.up * .3f, Quaternion.Euler(90, r.Range(0f, 360f), 0));
            var dp = go.AddComponent<DecalProjector>(); dp.material = m;
            float s = r.Range(1.1f, 2.1f); dp.size = new Vector3(s, s * r.Range(.7f, 1.2f), .8f); dp.fadeFactor = r.Range(.55f, 1f);
            dp.drawDistance = 60;
            go.SetActive(true);
        }
    }
}
