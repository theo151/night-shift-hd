using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Building form: instead of one extruded box per lot, buildings are stacked volumes with real silhouettes —
    /// setbacks with roof terraces, towers on podiums, stepped towers, open-gallery apartment slabs (walkways, railings,
    /// a stair tower), cantilevered bay windows — and every top roof is dressed (water towers on stilts, penthouses,
    /// cooling towers, gardens, rooftop bars under string lights, greenhouses, shacks with laundry, masts).
    /// </summary>
    public partial class City
    {
        enum Form { Plain, Setback, Podium, Stepped, Gallery, Bays }
        struct Vol { public float lo, hi, inset, depth; public int f0, f1; }
        static float FloorY(int f) => f <= 0 ? 0 : 4.4f + (f - 1) * 3.2f + 3.2f;   // top of floor f (f=0 is the ground storey)
        static float HOf(int floors) => 4.4f + floors * 3.2f;

        void Lot(float a, float b, float line, Vector3 outward, float depth, float centrality, bool cornerLo, bool cornerHi, Style style, int floors, float hLo, float hHi)
        {
            float width = b - a;
            if (WantsStack(floors, width, centrality)) { LotStack(a, b, line, outward, depth, centrality, cornerLo, cornerHi, style, floors, hLo, hHi); return; }
            var form = Form.Plain;
            float w0 = 1, w1 = floors >= 6 ? 1.3f : 0, w2 = (width >= 16 && floors >= 9) ? 1.2f + centrality : 0, w3 = floors >= 11 ? 1f : 0,
                  w4 = (style == Style.Hive || style == Style.Mansion) && floors >= 3 ? 1.6f : 0, w5 = floors >= 3 && style != Style.Office ? .9f : 0;
            form = (Form)r.Weighted(w0, w1, w2, w3, w4, w5);
            if (cornerLo || cornerHi) { if (form == Form.Gallery || form == Form.Bays) form = Form.Plain; }
            if (form == Form.Plain) { LotFlat(a, b, line, outward, depth, centrality, cornerLo, cornerHi, style, floors, hLo, hHi); return; }

            var W = Frame(outward, line); var rot = Quaternion.LookRotation(outward, Vector3.up);
            var along = outward.x != 0 ? Vector3.forward : Vector3.right;
            string wallName = PickWall(style);
            var wallMat = M(wallName);
            Color tint = WallTint(wallName);
            var C = new Dictionary<string, Material>
            {
                ["Wall"] = wallMat, ["Trim"] = M("Trim"), ["Frame"] = M("Frame"), ["Metal"] = M("Metal"), ["Shutter"] = M("Shutter"), ["Fascia"] = M("Fascia"),
                ["Wood"] = M("Wood"), ["Cloth"] = r.Chance(.5f) ? M("Cloth") : M("ClothBlue"), ["Lamp"] = M("Lamp"), ["Dark"] = M("Dark"), ["Grate"] = M("Metal"), ["Awning"] = M("Cloth")
            };
            string[] upper = style switch
            {
                Style.Mansion => new[] { "U_door", "U_win1", "U_door", "U_win2" },
                Style.Old => new[] { "U_brick", "U_brick", "U_win2", "U_vent" },
                Style.Office => r.Chance(.6f) ? new[] { "U_office" } : new[] { "U_strip" },
                _ => new[] { "U_win2", "U_vent", "U_win1", "U_plain", "U_win2" },
            };
            var vols = new List<Vol>();
            int fs;
            switch (form)
            {
                case Form.Setback:
                    fs = Mathf.Max(2, Mathf.RoundToInt(floors * r.Range(.45f, .7f)));
                    vols.Add(new Vol { lo = a, hi = b, inset = 0, depth = depth, f0 = 0, f1 = fs });
                    vols.Add(new Vol { lo = a + (width > 12 ? 2 : 0), hi = b - (width > 12 ? 2 : 0), inset = 3.2f, depth = depth, f0 = fs, f1 = floors });
                    break;
                case Form.Podium:
                    {
                        int pod = r.Range(2, 5); int top = Mathf.RoundToInt(floors * r.Range(1.3f, 1.9f));
                        float tw = Mathf.Max(8, Mathf.Floor((width - r.Range(4, 9)) / 4) * 4); float tl = a + (width - tw) * r.Range(.2f, .8f); tl = a + Mathf.Round((tl - a) / 4) * 4;
                        vols.Add(new Vol { lo = a, hi = b, inset = 0, depth = depth, f0 = 0, f1 = pod });
                        vols.Add(new Vol { lo = tl, hi = Mathf.Min(b, tl + tw), inset = r.Range(3f, 5f), depth = depth - 1, f0 = pod, f1 = top });
                        style = Style.Office; upper = r.Chance(.65f) ? new[] { "U_office" } : new[] { "U_strip" };
                        break;
                    }
                case Form.Stepped:
                    {
                        int f1 = Mathf.RoundToInt(floors * .45f), f2 = Mathf.RoundToInt(floors * .75f);
                        vols.Add(new Vol { lo = a, hi = b, inset = 0, depth = depth, f0 = 0, f1 = f1 });
                        vols.Add(new Vol { lo = a + 2, hi = b - 2, inset = 2.6f, depth = depth - 1, f0 = f1, f1 = f2 });
                        vols.Add(new Vol { lo = a + 4, hi = b - 4, inset = 5.2f, depth = depth - 2, f0 = f2, f1 = floors });
                        break;
                    }
                default:
                    vols.Add(new Vol { lo = a, hi = b, inset = 0, depth = depth, f0 = 0, f1 = floors });
                    break;
            }
            for (int i = vols.Count - 1; i >= 0; i--) { var v = vols[i]; if (v.hi - v.lo < 8 || v.f1 <= v.f0) vols.RemoveAt(i); }
            if (vols.Count == 0) { LotFlat(a, b, line, outward, depth, centrality, cornerLo, cornerHi, style, floors, hLo, hHi); return; }

            var mb = new MeshBuilder();
            bool glassTower = form == Form.Podium || (form == Form.Stepped && r.Chance(.4f));
            float Htop = 0; Vector3 tmin = Vector3.zero, tmax = Vector3.zero;
            for (int vi = 0; vi < vols.Count; vi++)
            {
                var v = vols[vi]; float y0 = v.f0 == 0 ? 0 : HOf(v.f0), y1 = HOf(v.f1);
                bool gal = form == Form.Gallery && vi == 0;
                float faceIn = v.inset + (gal ? 1.6f : 0);
                // core box
                float innerLo=v.lo+((cornerLo||vi>0)?.36f:.008f),innerHi=v.hi-((cornerHi||vi>0)?.36f:.008f);
                Vector3 c0 = W(innerLo, gal ? 4.4f : y0, -faceIn - .36f), c1 = W(innerHi, y1, -v.depth);
                var bmin = Vector3.Min(c0, c1); var bmax = Vector3.Max(c0, c1);
                mb.Box(wallMat, bmin, bmax, (vi == 0 && !gal ? 4 : 0) | 8);
                if (gal) { var g0 = W(innerLo, 0, -.36f); var g1 = W(innerHi, 4.4f, -v.depth); mb.Box(wallMat, Vector3.Min(g0, g1), Vector3.Max(g0, g1), 4 | 8); bmin = Vector3.Min(bmin, Vector3.Min(g0, g1)); bmax = Vector3.Max(bmax, Vector3.Max(g0, g1)); }
                buildings.Add(new Bounds((bmin + bmax) / 2, bmax - bmin + new Vector3(.6f, 0, .6f)));
                mb.QuadW(M("Roof"), new Vector3(bmin.x, y1 + .01f, bmin.z), new Vector3(bmax.x, y1 + .01f, bmin.z), new Vector3(bmax.x, y1 + .01f, bmax.z), new Vector3(bmin.x, y1 + .01f, bmax.z), bmin.x, bmin.z);
                AddBoxTo(mb, bmin, bmax);
                CourtWindows(mb,bmin,bmax,outward);
                if(vi==0)
                {
                    if(!cornerLo) CourtWindows(mb,bmin,bmax,along);
                    if(!cornerHi) CourtWindows(mb,bmin,bmax,-along);
                }
                // facades
                int cols = Mathf.RoundToInt((v.hi - v.lo) / 4);
                System.Func<float, float, float, Vector3> Wi = (c, y, o) => W(c, y, o - v.inset);
                if (vi == 0)
                {
                    if (gal)
                    {
                        Facade(mb, Wi, rot, v.lo, cols, 0, 4.4f, style, upper, C, true);
                        System.Func<float, float, float, Vector3> Wg = (c, y, o) => W(c, y, o - faceIn);
                        Facade(mb, Wg, rot, v.lo, cols, v.f1, y1, style, new[] { "U_door", "U_win1", "U_door", "U_vent" }, C, false, 1);
                        Gallery(mb, W, v.lo, v.hi, 1, v.f1, faceIn, C);
                    }
                    else Facade(mb, Wi, rot, v.lo, cols, v.f1, y1, style, upper, C, true);
                    if (form == Form.Bays) Bays(mb, W, v.lo, cols, v.f1, C);
                    // corner facades on the side street for the base volume
                    foreach (bool isLo in new[] { true, false })
                    {
                        if (isLo ? !cornerLo : !cornerHi) continue;
                        var out2 = isLo ? -along : along; float line2 = isLo ? v.lo : v.hi;
                        var W2 = Frame(out2, line2); var rot2 = Quaternion.LookRotation(out2, Vector3.up);
                        float sideLen = v.depth - .3f; int scols = Mathf.FloorToInt(sideLen / 4);
                        float s0 = (outward.x != 0 ? outward.x : outward.z) > 0 ? line - .3f - scols * 4 : line + .3f;
                        Facade(mb, W2, rot2, s0, scols, v.f1, y1, style, upper, C, true);
                    }
                }
                else
                {
                    // upper volumes: front from their own floor up, and both sides where they rise clear of the base
                    if (glassTower) Curtain(mb, Wi, rot, v.lo, v.hi, y0, y1, .05f);
                    else Facade(mb, Wi, rot, v.lo, cols, v.f1, y1, style, upper, C, false, v.f0 + 1);
                    float prevLo = vols[vi - 1].lo, prevHi = vols[vi - 1].hi;
                    foreach (bool isLo in new[] { true, false })
                    {
                        var out2 = isLo ? -along : along; float line2 = isLo ? v.lo : v.hi;
                        var Wb = Frame(out2, line2); System.Func<float, float, float, Vector3> W2 = (c, y, o) => Wb(c, y, o + .02f);
                        var rot2 = Quaternion.LookRotation(out2, Vector3.up);
                        float sideLen = v.depth - v.inset - .3f; int scols = Mathf.FloorToInt(sideLen / 4); if (scols <= 0) continue;
                        float s0 = (outward.x != 0 ? outward.x : outward.z) > 0 ? line - v.inset - .3f - scols * 4 : line + v.inset + .3f;
                        if (glassTower) Curtain(mb, W2, rot2, s0, s0 + scols * 4, y0, y1, .05f);
                        else Facade(mb, W2, rot2, s0, scols, v.f1, y1, style, upper, C, false, v.f0 + 1);
                    }
                    // the terrace left on the roof below
                    var prev = vols[vi - 1];
                    Terrace(mb, W, prev.lo, prev.hi, prev.inset, v.inset, HOf(prev.f1), C, style);
                }
                if (y1 >= Htop) { Htop = y1; tmin = bmin; tmax = bmax; }
            }
            // the top roof
            RecordRoof(tmin,tmax,Htop);
            RoofDress(mb, tmin, tmax, Htop, style, rot, outward);
            if (Htop > 28 && r.Chance(.55f))
            {
                var wc = r.Chance(.6f) ? new Color(1f, .7f, .45f) : Neon[r.Range(0, Neon.Length)];
                var face = W(Mathf.Lerp(a, b, .5f), Htop + .6f, -vols[vols.Count - 1].inset + 1.2f);
                WallWash(face, rot * new Vector3(0, -1f, -.38f), wc, Mathf.Min(Htop * .8f, 40), 9000, 120);
            }
            if (Htop > 46) { AircraftLight(new Vector3(tmin.x + .5f, Htop + 1.5f, tmin.z + .5f)); AircraftLight(new Vector3(tmax.x - .5f, Htop + 1.5f, tmax.z - .5f)); }
            for (int iv = 0; iv < (r.Chance(Mathf.Min(1, .8f * Th.vines)) ? r.Range(1, 3) : 0); iv++) { float uc = a + r.Range(1f, width - 1); vines.Ivy(W(uc, Kerb, 0), outward, rot * Vector3.right, r.Range(4f, 12f), r.Range(6f, Mathf.Min(Htop, 34f))); }
            if (r.Chance(Mathf.Min(.9f, .5f * Th.vines))) vines.Curtain(W(a + .5f, vols[0].f1 > 0 ? HOf(vols[0].f1) + .9f : 5, .25f), W(b - .5f, vols[0].f1 > 0 ? HOf(vols[0].f1) + .9f : 5, .25f), r.Range(4f, 14f), outward, 1.2f);
            var go = mb.Bake(form + "_" + buildings.Count, root); go.layer = 10;
            var rend = go.GetComponent<MeshRenderer>();
            if (rend != null) { int ws = Mats.Slot(rend, wallMat.name); if (ws >= 0) Mats.Tint(rend, ws, tint.linear); }
            foreach (var bx in pendingBoxes) AddBox(go, bx.center, bx.size); pendingBoxes.Clear();
            if (r.Chance(.3f)) hailSpots.Add(W((a + b) / 2, Kerb, Walk - .6f));
        }
        readonly List<Bounds> pendingBoxes = new();
        /// <summary>Wall colour: mostly weathered greys and stone, with the odd pastel or painted building so a street never reads as one material.</summary>
        // every block was built, painted and patched by someone different: a wide spread of scanned facades and a real palette
        static readonly string[] OldWalls = { "Wall_brick", "Wall_paintBrick", "Wall_yellowBrick", "Wall_whiteBrick", "Wall_redPlaster", "Wall_peeling", "Wall_mossPlaster", "Wall_render" };
        static readonly string[] HiveWalls = { "Wall_render", "Wall_bluePlaster", "Wall_yellowPlaster", "Wall_redPlaster", "Wall_peeling", "Wall_sqTile", "Wall_rectTile", "Wall_roundTile", "Wall_tile", "Wall_concrete", "Wall_panels", "Wall_mossPlaster", "Wall_tileFacade" };
        static readonly string[] OfficeWalls = { "Wall_metal", "Wall_concrete", "Wall_cladding", "Wall_bluePlate", "Wall_boxSheet", "Wall_ribbed", "Wall_panels", "Wall_patterned", "Wall_tileFacade" };
        static readonly string[] ShackWalls = { "Wall_rustCorr", "Wall_greenRust", "Wall_container", "Wall_boxSheet", "Wall_shutter" };
        static readonly HashSet<string> Coloured = new() { "Wall_bluePlaster", "Wall_redPlaster", "Wall_yellowPlaster", "Wall_peeling", "Wall_mossPlaster", "Wall_bluePlate", "Wall_rustCorr", "Wall_greenRust", "Wall_container", "Wall_paintBrick", "Wall_yellowBrick", "Wall_brick" };
        static readonly Color[] Palette = {
            new(.2f,.55f,.55f), new(.5f,.75f,.62f), new(.86f,.52f,.44f), new(.82f,.64f,.28f), new(.66f,.33f,.22f), new(.24f,.34f,.62f), new(.56f,.16f,.16f),
            new(.62f,.52f,.72f), new(.52f,.7f,.82f), new(.92f,.87f,.74f), new(.24f,.25f,.27f), new(.46f,.5f,.32f), new(.86f,.52f,.62f), new(.95f,.95f,.93f), new(.35f,.6f,.45f) };
        string PickWall(Style st)
        {
            if (r.Chance(.05f)) return ShackWalls[r.Range(0, ShackWalls.Length)];
            var set = st switch { Style.Old => OldWalls, Style.Mansion => r.Chance(.5f) ? OldWalls : HiveWalls, Style.Office => OfficeWalls, _ => HiveWalls };
            return set[r.Range(0, set.Length)];
        }
        Color WallTint(string wallName)
        {
            if (Coloured.Contains(wallName)) { float k = r.Range(.82f, 1f); return new Color(k, k * r.Range(.95f, 1.03f), k * r.Range(.95f, 1.03f)); }
            if (r.Chance(.6f)) { var c = Palette[r.Range(0, Palette.Length)]; float k = r.Range(.85f, 1.05f); return new Color(c.r * k, c.g * k, c.b * k); }
            float g = r.Range(.62f, .95f); return new Color(g, g * r.Range(.97f, 1.02f), g * r.Range(.96f, 1.04f));
        }
        void AddBoxTo(MeshBuilder mb, Vector3 bmin, Vector3 bmax) => pendingBoxes.Add(new Bounds((bmin + bmax) / 2, bmax - bmin + new Vector3(.6f, 0, .6f)));

        /// <summary>The inside of a block, seen from the air: a jumble of low back-buildings with lit windows and busy roofs,
        /// laundry and string lights strung between them, instead of one flat slab.</summary>
        void Courtyard(float x0, float x1, float z0, float z1)
        {
            if (x1 - x0 < 6 || z1 - z0 < 6) return;
            var mb = new MeshBuilder();
            var cells = new List<(float a, float b, float c, float d)> { (x0, x1, z0, z1) };
            for (int it = 0; it < 3; it++)
            {
                var next = new List<(float, float, float, float)>();
                foreach (var q in cells)
                {
                    float w = q.b - q.a, d = q.d - q.c;
                    if (Mathf.Max(w, d) < 9) { next.Add(q); continue; }
                    if (w > d) { float m = Mathf.Lerp(q.a, q.b, r.Range(.35f, .65f)); next.Add((q.a, m - .6f, q.c, q.d)); next.Add((m + .6f, q.b, q.c, q.d)); }
                    else { float m = Mathf.Lerp(q.c, q.d, r.Range(.35f, .65f)); next.Add((q.a, q.b, q.c, m - .6f)); next.Add((q.a, q.b, m + .6f, q.d)); }
                }
                cells = next;
            }
            var tops = new List<Vector3>();
            foreach (var q in cells)
            {
                int fl = r.Range(1, 5); float H = 3.2f + fl * 3f; string wn = r.Pick("Wall_render", "Wall_concrete", "Wall_brick", "Wall_tile", "Wall_metal");
                var lo = new Vector3(q.a, 0, q.c); var hi = new Vector3(q.b, H, q.d);
                mb.Box(M(wn), lo, hi, 4 | 8);
                mb.QuadW(M("Roof"), new Vector3(lo.x, H + .01f, lo.z), new Vector3(hi.x, H + .01f, lo.z), new Vector3(hi.x, H + .01f, hi.z), new Vector3(lo.x, H + .01f, hi.z), lo.x, lo.z);
                // windows on all four faces, many lit (back rooms, kitchens, stairwells)
                for (int f = 0; f < fl; f++)
                {
                    float y = 4.2f + f * 3f;
                    for (float u = q.a + 1.2f; u < q.b - 1.2f; u += r.Range(2.2f, 3.6f))
                    {
                        if (r.Chance(.55f)) Box(mb, M(r.Pick("WinLitWarm", "WinLitWarm", "WinLit", "WinTV", "WinDim")), new Vector3(u, y, q.c - .03f), new Vector3(u + 1f, y + 1.2f, q.c));
                        if (r.Chance(.55f)) Box(mb, M(r.Pick("WinLitWarm", "WinLit", "WinDim", "WinLitCool")), new Vector3(u, y, q.d), new Vector3(u + 1f, y + 1.2f, q.d + .03f));
                    }
                    for (float u = q.c + 1.2f; u < q.d - 1.2f; u += r.Range(2.2f, 3.6f))
                    {
                        if (r.Chance(.55f)) Box(mb, M(r.Pick("WinLitWarm", "WinLit", "WinTV", "WinDim")), new Vector3(q.a - .03f, y, u), new Vector3(q.a, y + 1.2f, u + 1f));
                        if (r.Chance(.55f)) Box(mb, M(r.Pick("WinLitWarm", "WinLit", "WinDim", "WinLitCool")), new Vector3(q.b, y, u), new Vector3(q.b + .03f, y + 1.2f, u + 1f));
                    }
                }
                if (q.b - q.a > 4 && q.d - q.c > 4) RoofDress(mb, lo, hi, H, Style.Old, Quaternion.identity, Vector3.forward);
                tops.Add(new Vector3((q.a + q.b) / 2, H, (q.c + q.d) / 2));
                buildings.Add(new Bounds((lo + hi) / 2, hi - lo));
            }
            // lines strung roof to roof: laundry by day, lights by night
            for (int k = 0; k + 1 < tops.Count; k++)
            {
                var a = tops[k] + Vector3.up * 2.2f; var b = tops[k + 1] + Vector3.up * 2.2f;
                if (r.Chance(.5f)) StringLights(mb, new List<Vector3> { a, b }, r.Chance(.6f) ? "LanternW" : "Lantern"); else Laundry(mb, a, b);
            }
            var go = mb.Bake("Courtyard", root); go.layer = 10;
            if (r.Chance(.5f) && tops.Count > 0) { var t = tops[r.Range(0, tops.Count)]; SpillLight(t + Vector3.up * 2.5f, new Color(1f, .6f, .32f), 14, 2400); }
        }

        /// <summary>Office curtain wall: a mullion grid over dark mirror glass, with lit office floors behind it — ceiling
        /// light strips, a few dark floors and a cleaner's floor here and there — so towers glow at night instead of going black.</summary>
        void Curtain(MeshBuilder mb, System.Func<float, float, float, Vector3> W, Quaternion rot, float lo, float hi, float y0, float y1, float o)
        {
            var glass = M("Curtain"); var mull = M("Frame"); var span = M("Metal");
            var office = new[] { M("WinLitCool"), M("WinLit"), M("WinLitCool"), M("WinLitWarm") };
            float floorH = 3.6f; int floors = Mathf.Max(1, Mathf.FloorToInt((y1 - y0) / floorH));
            float bay = 1.5f; int bays = Mathf.Max(1, Mathf.RoundToInt((hi - lo) / bay)); bay = (hi - lo) / bays;
            // winding: the quads must face outward whichever way u runs along this face
            var t0 = W(0, 0, 0); var nOut = W(0, 0, 1) - t0; var du = W(1, 0, 0) - t0;
            bool flip = Vector3.Dot(Vector3.Cross(du, Vector3.up), nOut) > 0;   // Quad normal = cross(c-a, b-a) = -cross(du, up)
            float occupancy = r.Range(.35f, .85f); var floorMat = office[r.Range(0, office.Length)];
            for (int f = 0; f < floors; f++)
            {
                float fy = y0 + f * floorH; bool floorLit = r.Chance(occupancy);
                // spandrel band (dark metal) and the glass above it
                Box(mb, span, W(lo, fy, o), W(hi, fy + .9f, o + .02f));
                int run = 0; bool lit = false;
                for (int k = 0; k < bays; k++)
                {
                    if (run-- <= 0) { lit = floorLit ? r.Chance(.85f) : r.Chance(.08f); run = r.Range(2, 7); }
                    float u0 = lo + k * bay, u1 = u0 + bay;
                    var a = W(u0, fy + .9f, o + .01f); var b = W(u1, fy + floorH, o + .01f);
                    var q0 = W(u0, fy + .9f, o + .01f); var q1 = W(u1, fy + .9f, o + .01f); var q2 = W(u1, fy + floorH, o + .01f); var q3 = W(u0, fy + floorH, o + .01f);
                    if (flip) { (q0, q1) = (q1, q0); (q2, q3) = (q3, q2); }
                    if (lit) { int tile = r.Range(0, 8); mb.Quad(floorMat, q0, q1, q2, q3, Atlas(tile, new Vector2(0, 0)), Atlas(tile, new Vector2(1, 0)), Atlas(tile, new Vector2(1, 1)), Atlas(tile, new Vector2(0, 1))); }
                    else mb.Quad(glass, q0, q1, q2, q3, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
                // ceiling light line seen through the glass on lit floors
                if (floorLit) Box(mb, M("LampCool"), W(lo + .1f, fy + floorH - .14f, o + .03f), W(hi - .1f, fy + floorH - .08f, o + .04f));
            }
            for (int k = 0; k <= bays; k++) { float u = lo + k * bay; Box(mb, mull, W(u - .04f, y0, o), W(u + .04f, y0 + floors * floorH, o + .12f)); }
        }

        /// <summary>Open walkways along the street face, one per floor, with railings, ceiling lamps and a stair tower.</summary>
        void Gallery(MeshBuilder mb, System.Func<float, float, float, Vector3> W, float lo, float hi, int f0, int f1, float deep, Dictionary<string, Material> C)
        {
            var slab = C["Trim"]; var rail = M("Metal"); var lamp = M("LanternW");
            for (int f = f0; f <= f1; f++)
            {
                float y = 4.4f + (f - 1) * 3.2f;
                Box(mb, slab, W(lo, y - .2f, 0), W(hi, y, -deep));                 // walkway slab
                if (f == f1) continue;
                Box(mb, slab, W(lo, y, -.06f), W(hi, y + .9f, 0));                   // solid balustrade (concrete, Japanese mansion style)
                Box(mb, rail, W(lo, y + .9f, -.05f), W(hi, y + 1.08f, .02f));         // top rail
                for (float u = lo + 2; u < hi - 1; u += 4) Box(mb, lamp, W(u - .12f, y + 2.98f, -deep + .2f), W(u + .12f, y + 3.02f, -deep + .5f));   // ceiling lamps
                if (r.Chance(.35f)) Laundry(mb, W(lo + r.Range(1f, hi - lo - 4), y + 2.4f, -.3f), W(lo + r.Range(1f, hi - lo - 1), y + 2.3f, -.3f));
                for (float u = lo + 1.5f; u < hi - 1; u += r.Range(3.5f, 7f)) if (r.Chance(.3f)) PutKit(mb, "Kit_ac", W(u, y, -deep + .6f), Quaternion.LookRotation(Dir(W, 1), Vector3.up));
            }
            // stair tower at one end
            bool atLo = r.Chance(.5f); float s0 = atLo ? lo : hi - 3.2f, s1 = s0 + 3.2f;
            float top = 4.4f + (f1 - 1) * 3.2f + 3.6f;
            Box(mb, C["Wall"], W(s0, 0, .4f), W(s1, top, -1.0f));
            for (float y = 5.2f; y < top - 1; y += 1.6f) Box(mb, M(r.Chance(.8f) ? "WinLitWarm" : "WinDim"), W(s0 + 1.35f, y, .42f), W(s1 - 1.35f, y + 1.0f, .44f));
        }
        static Vector3 Dir(System.Func<float, float, float, Vector3> W, float o) => (W(0, 0, o) - W(0, 0, 0)).normalized;

        /// <summary>Bay windows hanging over the street on the upper floors.</summary>
        void Bays(MeshBuilder mb, System.Func<float, float, float, Vector3> W, float lo, int cols, int floors, Dictionary<string, Material> C)
        {
            int pattern = r.Range(0, 3);
            for (int c = 0; c < cols; c++)
            {
                if (pattern == 0 && c % 2 == 1) continue; if (pattern == 1 && c % 3 == 1) continue;
                float uc = lo + 2 + c * 4; string win = r.Pick("WinLitWarm", "WinLit", "WinDim", "WinDark", "WinLitWarm");
                for (int f = 1; f < floors; f++)
                {
                    float y = 4.4f + (f - 1) * 3.2f + .5f;
                    Box(mb, C["Wall"], W(uc - 1.4f, y - .25f, 0), W(uc + 1.4f, y, 1.0f));
                    Box(mb, C["Wall"], W(uc - 1.4f, y + 2.2f, 0), W(uc + 1.4f, y + 2.45f, 1.0f));
                    Box(mb, C["Frame"], W(uc - 1.4f, y, .9f), W(uc - 1.32f, y + 2.2f, 1.0f)); Box(mb, C["Frame"], W(uc + 1.32f, y, .9f), W(uc + 1.4f, y + 2.2f, 1.0f));
                    var a = W(uc - 1.32f, y, .96f); var b = W(uc + 1.32f, y + 2.2f, .96f); mb.Box(M(r.Chance(.25f) ? r.Pick("WinLitWarm", "WinDark", "WinTV") : win), Vector3.Min(a, b), Vector3.Max(a, b));
                }
            }
        }

        /// <summary>A setback roof: parapet with rail, planters and small trees, a lit door to the floor above, string lights or a table.</summary>
        void Terrace(MeshBuilder mb, System.Func<float, float, float, Vector3> W, float lo, float hi, float inset0, float inset1, float y, Dictionary<string, Material> C, Style st)
        {
            float d = inset1 - inset0; if (d < 1.5f) return;
            var rail = M("Metal");
            Box(mb, rail, W(lo, y + .9f, -inset0 - .05f), W(hi, y + 1.0f, -inset0 + .02f));
            for (float u = lo + .5f; u < hi; u += 2.5f) Box(mb, rail, W(u - .03f, y, -inset0 - .05f), W(u + .03f, y + 1f, -inset0));
            int kind = r.Range(0, 3);
            for (float u = lo + 1.2f; u < hi - 1; u += r.Range(2.5f, 4.5f))
            {
                Box(mb, M("Wood"), W(u - .5f, y, -inset0 - .3f - .45f), W(u + .5f, y + .55f, -inset0 - .3f));
                if (r.Chance(.6f)) vines.Clump(W(u, y + .55f, -inset0 - .5f), r.Range(.6f, 1.3f), r.Range(5, 9));
            }
            if (kind == 0)
            {
                var pts = new List<Vector3>(); for (float u = lo + .5f; u <= hi - .5f; u += (hi - lo - 1) / 6) pts.Add(W(u, y + 2.4f + Mathf.Sin(u) * .15f, -inset0 - .2f));
                StringLights(mb, pts, r.Chance(.5f) ? "LanternW" : "Lantern");
                if (r.Chance(.4f)) SpillLight(W((lo + hi) / 2, y + 2f, -inset0 - d * .5f), new Color(1f, .62f, .32f), 9, 900);
            }
            else if (kind == 1) Box(mb, M(r.Chance(.5f) ? "Umbrella" : "UmbrellaRimPink"), W((lo + hi) / 2 - 1.2f, y + 2.1f, -inset0 - d * .5f - 1.2f), W((lo + hi) / 2 + 1.2f, y + 2.2f, -inset0 - d * .5f + 1.2f));
        }

        /// <summary>Everything that lives on the top roof.</summary>
        void RoofDress(MeshBuilder mb, Vector3 bmin, Vector3 bmax, float H, Style st, Quaternion rot, Vector3 outward)
        {
            var cen = (bmin + bmax) / 2; cen.y = H; float sx = bmax.x - bmin.x, sz = bmax.z - bmin.z;
            // parapet and an access stair hut on every roof
            float pw = .25f; var pm = M("Trim");
            Box(mb, pm, new Vector3(bmin.x, H, bmin.z), new Vector3(bmax.x, H + 1f, bmin.z + pw)); Box(mb, pm, new Vector3(bmin.x, H, bmax.z - pw), new Vector3(bmax.x, H + 1f, bmax.z));
            Box(mb, pm, new Vector3(bmin.x, H, bmin.z), new Vector3(bmin.x + pw, H + 1f, bmax.z)); Box(mb, pm, new Vector3(bmax.x - pw, H, bmin.z), new Vector3(bmax.x, H + 1f, bmax.z));
            // every placement on the roof is noted, so landing pads can be put where nothing stands
            Vector3 P(float u, float v) { var q = new Vector3(Mathf.Lerp(bmin.x + 1.5f, bmax.x - 1.5f, u), H, Mathf.Lerp(bmin.z + 1.5f, bmax.z - 1.5f, v)); roofClutter.Add(new Vector4(q.x, H, q.z, 2.6f)); return q; }
            var hut = P(r.Range(.1f, .9f), r.Range(.1f, .9f)); Box(mb, M("Wall_concrete"), hut - new Vector3(1.5f, 0, 1.3f), hut + new Vector3(1.5f, 2.8f, 1.3f));
            Box(mb, M(r.Chance(.7f) ? "LanternW" : "LampCool"), hut + new Vector3(-.15f, 2.3f, 1.3f), hut + new Vector3(.15f, 2.5f, 1.36f));
            Box(mb, M(r.Pick("WinLitWarm", "WinLitWarm", "WinLit", "WinDim")), hut + new Vector3(-.5f, 0, 1.3f), hut + new Vector3(.5f, 2.1f, 1.33f));   // the open stair door
            // edge lighting so roofs read from the air: LED strip along the parapet, or neon crown on taller blocks
            if (r.Chance(H > 30 ? .45f : .2f))
            {
                var em = M(r.Pick("Lantern", "LampCool", "WinNeon", "LanternW", "Lantern")); float y = H + 1.0f, t = .07f;
                Box(mb, em, new Vector3(bmin.x - .02f, y, bmin.z - .02f), new Vector3(bmax.x + .02f, y + t, bmin.z + .02f)); Box(mb, em, new Vector3(bmin.x - .02f, y, bmax.z - .02f), new Vector3(bmax.x + .02f, y + t, bmax.z + .02f));
                Box(mb, em, new Vector3(bmin.x - .02f, y, bmin.z), new Vector3(bmin.x + .02f, y + t, bmax.z)); Box(mb, em, new Vector3(bmax.x - .02f, y, bmin.z), new Vector3(bmax.x + .02f, y + t, bmax.z));
            }
            // lit windows in penthouses and roof structures
            if (r.Chance(.35f) && sx > 10 && sz > 10)
            {
                var pc = P(r.Range(.3f, .7f), r.Range(.3f, .7f)); float pw2 = Mathf.Min(sx * .4f, 9), pd = Mathf.Min(sz * .4f, 7);
                roofClutter.Add(new Vector4(pc.x, H, pc.z, Mathf.Max(pw2, pd) * .6f + .5f));
                Box(mb, M("Wall_render"), pc - new Vector3(pw2 / 2, 0, pd / 2), pc + new Vector3(pw2 / 2, 3f, pd / 2));
                Box(mb, M("Trim"), pc - new Vector3(pw2 / 2 + .4f, -3f, pd / 2 + .4f), pc + new Vector3(pw2 / 2 + .4f, 3.25f, pd / 2 + .4f));
                for (float u = -pw2 / 2 + .8f; u < pw2 / 2 - .8f; u += 1.8f) { var wm = M(r.Pick("WinLitWarm", "WinLitWarm", "WinTV", "WinDark", "WinLit")); Box(mb, wm, pc + new Vector3(u - .55f, .7f, -pd / 2 - .03f), pc + new Vector3(u + .55f, 2.4f, -pd / 2)); Box(mb, wm, pc + new Vector3(u - .55f, .7f, pd / 2), pc + new Vector3(u + .55f, 2.4f, pd / 2 + .03f)); }
            }
            int pick = r.Weighted(st == Style.Old || st == Style.Hive ? 2.2f : .6f, st == Style.Office ? 2.2f : .7f, 1.4f * Th.vines, Th.lanterns * 1.1f, Th.vines > 1.5f ? 1.6f : .4f, st == Style.Hive || st == Style.Old ? 1.6f : .5f, H > 40 ? 1.8f : .2f);
            switch (pick)
            {
                case 0: WaterTower(mb, P(r.Range(.2f, .8f), r.Range(.2f, .8f))); if (sx > 14 && r.Chance(.5f)) WaterTower(mb, P(r.Range(.2f, .8f), r.Range(.2f, .8f))); break;
                case 1: for (int k = 0; k < Mathf.Clamp((int)(sx * sz / 120), 1, 4); k++) CoolingTower(mb, P(r.Range(.15f, .85f), r.Range(.15f, .85f))); break;
                case 2: RoofGarden(mb, bmin, bmax, H); roofClutter.Add(new Vector4(cen.x, H, cen.z, Mathf.Max(sx, sz))); break;
                case 3: RoofBar(mb, bmin, bmax, H); roofClutter.Add(new Vector4(cen.x, H, cen.z, Mathf.Max(sx, sz))); break;
                case 4: { var gp = P(r.Range(.3f, .7f), r.Range(.3f, .7f)); Greenhouse(mb, gp, Mathf.Min(sx, sz) * .5f); roofClutter.Add(new Vector4(gp.x, H, gp.z, Mathf.Min(sx, sz) * .45f + 1)); break; }
                case 5: Shack(mb, P(r.Range(.2f, .8f), r.Range(.2f, .8f))); break;
                case 6: Mast(mb, P(.5f, .5f), r.Range(10f, 24f)); break;
            }
            for (int k = 0; k < r.Range(1, 4); k++) PutKit(mb, r.Pick("Kit_hvac", "Kit_hvac", "Kit_tank", "Kit_antenna"), P(r.Value, r.Value), Quaternion.Euler(0, r.Pick(0f, 90f, 180f, 270f), 0));
            // the Bloom on the roofs: trees that seeded in the gravel, with growth spilling over the parapet
            if (r.Chance(Mathf.Min(.85f, .35f * Th.vines)))
            {
                int nt = Mathf.Clamp((int)(sx * sz / 90), 1, 4);
                for (int k = 0; k < nt; k++)
                {
                    var tp = P(r.Range(.15f, .85f), r.Range(.15f, .85f)); float th = r.Range(2.5f, 6f);
                    mb.Tube(M("Wood"), new[] { tp, tp + new Vector3(r.Range(-.4f, .4f), th * .6f, r.Range(-.4f, .4f)), tp + new Vector3(r.Range(-.8f, .8f), th, r.Range(-.8f, .8f)) }, .12f, 5);
                    vines.Clump(tp + Vector3.up * th, r.Range(2f, 3.6f), r.Range(40, 70)); vines.Clump(tp + Vector3.up * th * .7f + new Vector3(r.Range(-1f, 1f), 0, r.Range(-1f, 1f)), r.Range(1.2f, 2.2f), 24);
                }
                vines.Curtain(new Vector3(bmin.x + .3f, H + 1f, bmin.z - .05f), new Vector3(bmax.x - .3f, H + 1f, bmin.z - .05f), r.Range(3f, 9f), Vector3.back, 1.1f);
                vines.Curtain(new Vector3(bmax.x + .05f, H + 1f, bmin.z + .3f), new Vector3(bmax.x + .05f, H + 1f, bmax.z - .3f), r.Range(3f, 9f), Vector3.right, 1.1f);
            }
        }

        void WaterTower(MeshBuilder mb, Vector3 p)
        {
            var wood = M("Wood"); var metal = M("Metal"); float h = r.Range(2.5f, 4.5f), rad = r.Range(1.3f, 2.1f);
            for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 2 + Mathf.PI / 4; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rad * .8f; mb.Tube(metal, new[] { p + o, p + o + Vector3.up * h }, .08f, 5); }
            mb.Tube(metal, new[] { p + new Vector3(-rad * .8f, h * .5f, 0), p + new Vector3(rad * .8f, h * .5f, 0) }, .04f, 4);
            Cyl(mb, wood, p + Vector3.up * h, rad, r.Range(2.6f, 3.6f), 14);
            Cone(mb, metal, p + Vector3.up * (h + 3.1f), rad * 1.05f, 1.1f, 14);
            for (int k = 0; k < 3; k++) mb.Tube(metal, new[] { p + Vector3.up * (h + .5f + k * 1f) }, .01f, 3);
        }
        void CoolingTower(MeshBuilder mb, Vector3 p)
        {
            float rad = r.Range(1.2f, 2f); var metal = M("Metal");
            Box(mb, M("Trim"), p - new Vector3(rad + .3f, 0, rad + .3f), p + new Vector3(rad + .3f, 1.6f, rad + .3f));
            Cyl(mb, M("Shutter"), p + Vector3.up * 1.6f, rad, 1.4f, 16);
            Cyl(mb, M("Dark"), p + Vector3.up * 2.95f, rad * .9f, .1f, 16);
            for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 4; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rad * .85f; mb.Tube(metal, new[] { p + Vector3.up * 3.05f - d, p + Vector3.up * 3.05f + d }, .05f, 4); }
        }
        void RoofGarden(MeshBuilder mb, Vector3 bmin, Vector3 bmax, float H)
        {
            int n = Mathf.Clamp((int)((bmax.x - bmin.x) * (bmax.z - bmin.z) / 30), 3, 12);
            for (int k = 0; k < n; k++)
            {
                var p = new Vector3(r.Range(bmin.x + 1.5f, bmax.x - 1.5f), H, r.Range(bmin.z + 1.5f, bmax.z - 1.5f)); float s = r.Range(.7f, 1.4f);
                Box(mb, M("Wood"), p - new Vector3(s, 0, s * .6f), p + new Vector3(s, .6f, s * .6f));
                vines.Clump(p + Vector3.up * .6f, r.Range(.8f, 2.2f), r.Range(6, 12));
            }
            var pts = new List<Vector3> { new(bmin.x + .5f, H + 2.6f, bmin.z + .5f), new(bmax.x - .5f, H + 2.4f, bmax.z - .5f) }; StringLights(mb, pts, "LanternW");
        }
        void RoofBar(MeshBuilder mb, Vector3 bmin, Vector3 bmax, float H)
        {
            float cx = (bmin.x + bmax.x) / 2, cz = (bmin.z + bmax.z) / 2;
            // a counter with a lit back bar, stools, umbrellas and a canopy of lights from the parapet to poles
            Box(mb, M("Wood"), new Vector3(cx - 2.5f, H, cz - .4f), new Vector3(cx + 2.5f, H + 1.1f, cz + .4f));
            Box(mb, M("Lantern"), new Vector3(cx - 2.3f, H + 1.1f, cz - .05f), new Vector3(cx + 2.3f, H + 1.14f, cz + .05f));
            Box(mb, M("WinNeon"), new Vector3(cx - 2.2f, H + 1.8f, cz + 1.2f), new Vector3(cx + 2.2f, H + 2.9f, cz + 1.3f));
            for (int k = 0; k < 4; k++) { var p = new Vector3(cx - 2.6f + k * 1.7f, H, cz - 2.6f); Box(mb, M(k % 2 == 0 ? "Umbrella" : "UmbrellaRimPink"), p + new Vector3(-1.1f, 2.3f, -1.1f), p + new Vector3(1.1f, 2.4f, 1.1f)); mb.Tube(M("Metal"), new[] { p, p + Vector3.up * 2.3f }, .03f, 4); }
            var poles = new[] { new Vector3(bmin.x + .6f, H, bmin.z + .6f), new Vector3(bmax.x - .6f, H, bmin.z + .6f), new Vector3(bmax.x - .6f, H, bmax.z - .6f), new Vector3(bmin.x + .6f, H, bmax.z - .6f) };
            foreach (var po in poles) mb.Tube(M("Metal"), new[] { po, po + Vector3.up * 3f }, .04f, 4);
            for (int k = 0; k < 4; k++) StringLights(mb, new List<Vector3> { poles[k] + Vector3.up * 3f, new Vector3(cx, H + 3.4f, cz), poles[(k + 2) % 4] + Vector3.up * 3f }, k % 2 == 0 ? "Lantern" : "LanternW");
            SpillLight(new Vector3(cx, H + 2.5f, cz), new Color(1f, .55f, .3f), 12, 1600);
        }
        void Greenhouse(MeshBuilder mb, Vector3 p, float size)
        {
            float w = Mathf.Clamp(size, 3, 8), d = w * .6f, h = 2.6f; var fr = M("Metal"); var gl = M("WinLitCool");
            for (float x = -w / 2; x <= w / 2 + .01f; x += w / 4) { mb.Tube(fr, new[] { p + new Vector3(x, 0, -d / 2), p + new Vector3(x, h, -d / 2), p + new Vector3(x, h + .9f, 0), p + new Vector3(x, h, d / 2), p + new Vector3(x, 0, d / 2) }, .04f, 4); }
            var a = p + new Vector3(-w / 2, .1f, -d / 2 + .05f); var b = p + new Vector3(w / 2, h, -d / 2 + .1f); mb.Box(gl, Vector3.Min(a, b), Vector3.Max(a, b));
            a = p + new Vector3(-w / 2, .1f, d / 2 - .1f); b = p + new Vector3(w / 2, h, d / 2 - .05f); mb.Box(gl, Vector3.Min(a, b), Vector3.Max(a, b));
            for (int k = 0; k < 4; k++) vines.Clump(p + new Vector3(r.Range(-w / 2 + .5f, w / 2 - .5f), .2f, r.Range(-d / 3, d / 3)), r.Range(.5f, 1f), 6);
            SpillLight(p + Vector3.up * 2f, new Color(.55f, 1f, .7f), 8, 700);
        }
        void Shack(MeshBuilder mb, Vector3 p)
        {
            float w = r.Range(2.5f, 4f), d = r.Range(2f, 3f), h = r.Range(2.2f, 2.7f);
            Box(mb, M(r.Pick("Shutter", "Wall_metal", "Wood")), p - new Vector3(w / 2, 0, d / 2), p + new Vector3(w / 2, h, d / 2));
            Box(mb, M("Metal"), p + new Vector3(-w / 2 - .3f, h, -d / 2 - .3f), p + new Vector3(w / 2 + .3f, h + .12f, d / 2 + .3f));
            Box(mb, M(r.Pick("WinLitWarm", "WinTV", "WinLit")), p + new Vector3(-.5f, 1f, -d / 2 - .02f), p + new Vector3(.5f, 1.8f, -d / 2));
            Laundry(mb, p + new Vector3(w / 2, 1.9f, -d / 2), p + new Vector3(w / 2 + r.Range(3f, 6f), 1.8f, -d / 2 + r.Range(-2f, 2f)));
            if (r.Chance(.6f)) PutKit(mb, "Kit_dish", p + new Vector3(0, h + .1f, 0), Quaternion.Euler(0, r.Range(0, 360f), 0));
        }
        void Mast(MeshBuilder mb, Vector3 p, float h)
        {
            var m = M("Metal");
            for (int k = 0; k < 3; k++) { float a = k * Mathf.PI * 2 / 3; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .6f; mb.Tube(m, new[] { p + o, p + o * .25f + Vector3.up * h }, .05f, 4); }
            for (float y = 2; y < h - 1; y += 2.2f) { float k = 1 - y / h * .75f; mb.Tube(m, new[] { p + new Vector3(.6f * k, y, 0), p + new Vector3(-.3f * k, y, .52f * k), p + new Vector3(-.3f * k, y, -.52f * k), p + new Vector3(.6f * k, y, 0) }, .025f, 3); }
            AircraftLight(p + Vector3.up * h);
            for (int k = 0; k < 3; k++) PutKit(mb, "Kit_dish", p + Vector3.up * (h * .4f + k * 2.5f), Quaternion.Euler(0, k * 120 + r.Range(0, 60f), 0));
        }
        void Laundry(MeshBuilder mb, Vector3 a, Vector3 b)
        {
            var mid = (a + b) / 2 + Vector3.down * .25f; mb.Tube(M("Cable"), new[] { a, mid, b }, .008f, 3);
            int n = Mathf.Clamp((int)(Vector3.Distance(a, b) / .7f), 2, 9); var cloth = new[] { "Cloth", "ClothBlue", "Umbrella", "Wall_render", "Trim" };
            var dir = (b - a).normalized; var side = Vector3.Cross(dir, Vector3.up).normalized;
            for (int k = 1; k < n; k++)
            {
                float t = k / (float)n; var p = Vector3.Lerp(Vector3.Lerp(a, mid, t * 2), Vector3.Lerp(mid, b, t * 2 - 1), t < .5f ? 0 : 1); p = t < .5f ? Vector3.Lerp(a, mid, t * 2) : Vector3.Lerp(mid, b, t * 2 - 1);
                float w = r.Range(.3f, .6f), h = r.Range(.4f, .8f); var m = M(cloth[r.Range(0, cloth.Length)]);
                mb.Quad(m, p - dir * w / 2, p + dir * w / 2, p + dir * w / 2 + Vector3.down * h, p - dir * w / 2 + Vector3.down * h, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                mb.Quad(m, p + dir * w / 2, p - dir * w / 2, p - dir * w / 2 + Vector3.down * h, p + dir * w / 2 + Vector3.down * h, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
        }
        void StringLights(MeshBuilder mb, List<Vector3> pts, string bulb)
        {
            var dense = new List<Vector3>();
            for (int i = 0; i < pts.Count - 1; i++) for (int k = 0; k < 8; k++) { float t = k / 8f; dense.Add(Vector3.Lerp(pts[i], pts[i + 1], t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * .35f); }
            dense.Add(pts[^1]);
            mb.Tube(M("Cable"), dense, .01f, 3);
            var bm = M(bulb);
            for (int i = 1; i < dense.Count - 1; i++) { var p = dense[i] + Vector3.down * .08f; Box(mb, bm, p - Vector3.one * .06f, p + Vector3.one * .06f); }
        }

        // ---- primitives
        static void Box(MeshBuilder mb, Material m, Vector3 a, Vector3 b) => mb.Box(m, Vector3.Min(a, b), Vector3.Max(a, b));
        static void Cyl(MeshBuilder mb, Material m, Vector3 baseC, float rad, float h, int n)
        {
            float edge=Mathf.Min(.024f,Mathf.Min(rad*.104f,h*.21f));
            for(int k=0;k<n;k++){
                float a=k*2*Mathf.PI/n,c=(k+1)*2*Mathf.PI/n;
                var x=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var z=new Vector3(Mathf.Cos(c),0,Mathf.Sin(c));
                var top=baseC+Vector3.up*h;
                var u=baseC+x*rad;var v=baseC+z*rad;
                var p=top+x*rad-Vector3.up*edge;var q=top+z*rad-Vector3.up*edge;
                var r=top+x*(rad-edge);var s=top+z*(rad-edge);
                mb.QuadW(m,u,v,q,p,a*rad,0);
                mb.QuadW(m,p,q,s,r,a*rad,h-edge);
                mb.Quad(m,top,r,s,top,Vector2.zero,new(x.x*rad,x.z*rad),new(z.x*rad,z.z*rad),Vector2.zero);
            }
        }
        static void Cone(MeshBuilder mb, Material m, Vector3 baseC, float rad, float h, int n)
        {
            var tip = baseC + Vector3.up * h;
            for (int k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n;
                var p0 = baseC + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * rad; var p1 = baseC + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * rad;
                mb.Quad(m, p0, p1, tip, tip, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
        }
    }
}
