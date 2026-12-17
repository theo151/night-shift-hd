using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Stacked towers: a building that was added to for a century. An old shop-house base, then tiers from different
    /// eras and owners piled on top: each with its own material, window rhythm, floor count and footprint. Tiers set back
    /// into terraces or cantilever out over the street, a mechanical floor or an open sky garden separates some of them,
    /// vertical neon climbs the upper tiers, and the crown is a helipad, a heap of rooftop shacks, a mast or a water tower.
    /// </summary>
    public partial class City
    {
        struct Tier { public float lo, hi, inset; public int f0, f1; public Style st; public string wall; public string[] upper; public bool glass, garden, mech; }
        static readonly string[] WallNames = { "Wall_render", "Wall_concrete", "Wall_brick", "Wall_tile", "Wall_metal", "Wall_bluePlaster", "Wall_yellowPlaster", "Wall_redPlaster", "Wall_sqTile", "Wall_rectTile", "Wall_roundTile",
            "Wall_cladding", "Wall_bluePlate", "Wall_boxSheet", "Wall_ribbed", "Wall_panels", "Wall_patterned", "Wall_tileFacade", "Wall_paintBrick", "Wall_whiteBrick", "Wall_container", "Wall_rustCorr", "Wall_peeling", "Wall_mossPlaster" };

        string[] UpperFor(Style st) => st switch
        {
            Style.Mansion => r.Pick(new[] { "U_door", "U_win1", "U_door", "U_win2" }, new[] { "U_win1", "U_door" }),
            Style.Old => r.Pick(new[] { "U_brick", "U_brick", "U_win2", "U_vent" }, new[] { "U_brick", "U_win1" }),
            Style.Office => r.Pick(new[] { "U_office" }, new[] { "U_strip" }, new[] { "U_fins" }, new[] { "U_louvre" }, new[] { "U_egg" }, new[] { "U_tech" }, new[] { "U_port", "U_port", "U_tech" }),
            _ => r.Pick(new[] { "U_win2", "U_vent", "U_win1", "U_plain", "U_win2" }, new[] { "U_win1", "U_win1", "U_vent" }, new[] { "U_strip", "U_win2" },
                        new[] { "U_balbox", "U_cage", "U_shut", "U_shack" }, new[] { "U_panel", "U_panel", "U_balbox" }, new[] { "U_bay", "U_bay", "U_cage" }, new[] { "U_garden", "U_garden", "U_win1" }, new[] { "U_egg" }, new[] { "U_port", "U_panel" }),
        };

        bool WantsStack(int floors, float width, float centrality) => floors >= 6 && width >= 12 && r.Chance(.42f + .35f * Mathf.Max(0, centrality));

        void LotStack(float a, float b, float line, Vector3 outward, float depth, float centrality, bool cornerLo, bool cornerHi, Style style, int floors, float hLo, float hHi)
        {
            var W = Frame(outward, line); var rot = Quaternion.LookRotation(outward, Vector3.up);
            var along = outward.x != 0 ? Vector3.forward : Vector3.right;
            float width = b - a;
            int total = Mathf.Clamp(Mathf.RoundToInt(floors * r.Range(1.5f, 2.9f) + 6 * Mathf.Max(0, centrality)), floors + 4, 48);

            // ---- plan the tiers
            var tiers = new List<Tier>();
            int f = 0; float inset = 0, lo = a, hi = b; string lastWall = null; Style st = style;
            int baseF = Mathf.Clamp(r.Range(2, 6), 2, total - 3);
            while (f < total)
            {
                bool first = tiers.Count == 0;
                int n = first ? baseF : Mathf.Min(total - f, r.Range(3, 11));
                if (!first && total - f - n < 3) n = total - f;
                var t = new Tier { lo = lo, hi = hi, inset = inset, f0 = f, f1 = f + n, st = st };
                // a different hand on every tier
                string wall; int guard = 0; do { wall = WallNames[r.Range(0, WallNames.Length)]; } while (wall == lastWall && guard++ < 8);
                if (first) wall = PickWall(style);
                t.wall = wall; lastWall = wall; t.upper = UpperFor(t.st);
                t.glass = !first && (t.st == Style.Office) && r.Chance(.55f);
                tiers.Add(t); f += n;
                if (f >= total) break;
                // separator floor between some tiers: plant room (louvres) or an open sky garden
                if (!first && total - f > 5 && r.Chance(.35f))
                {
                    bool garden = r.Chance(.55f);
                    tiers.Add(new Tier { lo = lo + 1, hi = hi - 1, inset = inset + (garden ? 3.2f : 1.2f), f0 = f, f1 = f + 1, st = Style.Hive, wall = "Wall_concrete", upper = new[] { "U_vent" }, garden = garden, mech = !garden });
                    f += 1;
                }
                // next tier: style change, then setback, cantilever or a sideways shift
                st = (Style)r.Weighted(1f, 1.2f, 1.4f + centrality, 1.6f);
                int move = r.Weighted(1.4f, f >= 3 ? 1.1f : 0, 1f, 1f);
                float nlo = lo, nhi = hi, nin = inset;
                switch (move)
                {
                    case 0: nin = inset + r.Pick(2f, 3.2f, 4.4f); break;                                   // setback terrace
                    case 1: nin = Mathf.Max(inset - r.Pick(1.6f, 2.4f, 3f), -3f); break;                    // cantilever over the street
                    case 2: { float cut = Mathf.Floor(width * r.Range(.15f, .35f) / 4) * 4; if (r.Chance(.5f)) nlo = lo + cut; else nhi = hi - cut; nin = inset + r.Range(0, 1.5f); break; }
                    case 3: { float cut = 4; nlo = lo + cut; nhi = hi - cut; nin = inset + 1.2f; break; }
                }
                if (nhi - nlo < 8) { nlo = lo; nhi = hi; }
                if (depth - nin < 8) nin = depth - 8;
                lo = nlo; hi = nhi; inset = nin;
            }

            // ---- build
            var mb = new MeshBuilder(); var tints = new Dictionary<string, Color>();
            float Htop = 0; Vector3 tmin = Vector3.zero, tmax = Vector3.zero; Tier top = tiers[0];
            for (int ti = 0; ti < tiers.Count; ti++)
            {
                var t = tiers[ti]; float y0 = t.f0 == 0 ? 0 : HOf(t.f0), y1 = HOf(t.f1);
                var wallMat = M(t.wall); if (!tints.ContainsKey(t.wall)) tints[t.wall] = WallTint(t.wall);
                var C = new Dictionary<string, Material>
                {
                    ["Wall"] = wallMat, ["Trim"] = M("Trim"), ["Frame"] = M("Frame"), ["Metal"] = M("Metal"), ["Shutter"] = M("Shutter"), ["Fascia"] = M("Fascia"),
                    ["Wood"] = M("Wood"), ["Cloth"] = r.Chance(.5f) ? M("Cloth") : M("ClothBlue"), ["Lamp"] = M("Lamp"), ["Dark"] = M("Dark"), ["Grate"] = M("Metal"), ["Awning"] = M("Cloth")
                };
                float innerLo = t.lo + ((cornerLo || ti > 0) ? .36f : .008f), innerHi = t.hi - ((cornerHi || ti > 0) ? .36f : .008f);
                Vector3 c0 = W(innerLo, y0, -t.inset - .36f), c1 = W(innerHi, y1, -depth);
                var bmin = Vector3.Min(c0, c1); var bmax = Vector3.Max(c0, c1);
                bool overhang = ti > 0 && t.inset < tiers[ti - 1].inset - .5f;
                mb.Box(t.garden ? M("Dark") : wallMat, bmin, bmax, (ti == 0 ? 4 : overhang ? 0 : 4) | 8);
                buildings.Add(new Bounds((bmin + bmax) / 2, bmax - bmin + new Vector3(.6f, 0, .6f)));
                mb.QuadW(M("Roof"), new Vector3(bmin.x, y1 + .01f, bmin.z), new Vector3(bmax.x, y1 + .01f, bmin.z), new Vector3(bmax.x, y1 + .01f, bmax.z), new Vector3(bmin.x, y1 + .01f, bmax.z), bmin.x, bmin.z);
                AddBoxTo(mb, bmin, bmax);
                CourtWindows(mb, bmin, bmax, outward);
                int cols = Mathf.RoundToInt((t.hi - t.lo) / 4);
                System.Func<float, float, float, Vector3> Wi = (c, y, o) => W(c, y, o - t.inset);
                if (t.garden) SkyGarden(mb, Wi, t.lo, t.hi, y0, y1, depth - t.inset);
                else if (ti == 0)
                {
                    Facade(mb, Wi, rot, t.lo, cols, t.f1, y1, t.st, t.upper, C, true);
                    foreach (bool isLo in new[] { true, false })
                    {
                        if (isLo ? !cornerLo : !cornerHi) continue;
                        var out2 = isLo ? -along : along; float line2 = isLo ? t.lo : t.hi;
                        var W2 = Frame(out2, line2); var rot2 = Quaternion.LookRotation(out2, Vector3.up);
                        int scols = Mathf.FloorToInt((depth - .3f) / 4);
                        float s0 = (outward.x != 0 ? outward.x : outward.z) > 0 ? line - .3f - scols * 4 : line + .3f;
                        Facade(mb, W2, rot2, s0, scols, t.f1, y1, t.st, t.upper, C, true);
                    }
                }
                else
                {
                    if (t.glass) Curtain(mb, Wi, rot, t.lo, t.hi, y0, y1, .05f);
                    else Facade(mb, Wi, rot, t.lo, cols, t.f1, y1, t.st, t.upper, C, false, t.f0 + 1);
                    // the sides, where this tier rises above the neighbours or stands clear of the tier below
                    foreach (bool isLo in new[] { true, false })
                    {
                        float nh = isLo ? hLo : hHi; if (!(isLo ? cornerLo : cornerHi) && nh >= y1 - 2) continue;
                        var out2 = isLo ? -along : along; float line2 = isLo ? t.lo : t.hi;
                        var Wb = Frame(out2, line2); System.Func<float, float, float, Vector3> W2 = (c, y, o) => Wb(c, y, o + .02f);
                        var rot2 = Quaternion.LookRotation(out2, Vector3.up);
                        float sideLen = depth - Mathf.Max(0, t.inset) - .3f; int scols = Mathf.FloorToInt(sideLen / 4); if (scols <= 0) continue;
                        float s0 = (outward.x != 0 ? outward.x : outward.z) > 0 ? line - t.inset - .3f - scols * 4 : line + t.inset + .3f;
                        if (t.glass) Curtain(mb, W2, rot2, s0, s0 + scols * 4, y0, y1, .05f);
                        else Facade(mb, W2, rot2, s0, scols, t.f1, y1, t.st, t.upper, C, false, t.f0 + 1);
                    }
                    var prev = tiers[ti - 1];
                    if (t.inset > prev.inset + 1.4f) Terrace(mb, W, prev.lo, prev.hi, prev.inset, t.inset, HOf(prev.f1), C, prev.st);
                    else
                    {
                        // roof strips left beside a narrower tier get their own clutter
                        if (t.lo >= prev.lo + 4) { var p0 = W(prev.lo, 0, -prev.inset - .4f); var p1 = W(t.lo - .4f, 0, -depth + .4f); RoofDress(mb, Vector3.Min(p0, p1), Vector3.Max(p0, p1), HOf(prev.f1), prev.st, rot, outward); }
                        if (t.hi <= prev.hi - 4) { var p0 = W(t.hi + .4f, 0, -prev.inset - .4f); var p1 = W(prev.hi, 0, -depth + .4f); RoofDress(mb, Vector3.Min(p0, p1), Vector3.Max(p0, p1), HOf(prev.f1), prev.st, rot, outward); }
                    }
                    if (overhang) Soffit(mb, Wi, t.lo, t.hi, y0, tiers[ti - 1].inset - t.inset);
                    if (t.mech) Louvres(mb, Wi, t.lo, t.hi, y0, y1);
                    // vertical neon climbing an upper tier
                    if (!t.mech && y1 - y0 > 12 && r.Chance(.45f))
                    {
                        float h = Mathf.Min(y1 - y0 - 3, r.Range(8f, 16f)), u = r.Chance(.5f) ? t.lo + 1.4f : t.hi - 1.4f;
                        var cpos = Wi(u, y0 + 1.5f + h / 2, 1.0f);
                        SignQuad(signs, cpos, Quaternion.LookRotation(along, Vector3.up), 2.2f, h, PickSlot("v"), true);
                        frames.Box(M("Fascia"), cpos - new Vector3(.12f, h / 2 + .2f, .12f), cpos + new Vector3(.12f, h / 2 + .2f, .12f) - (Wi(0, 0, .8f) - Wi(0, 0, 0)));
                        SpillLight(cpos + (Wi(0, 0, 1.5f) - Wi(0, 0, 0)), Neon[r.Range(0, Neon.Length)], 14, 2600);
                    }
                }
                if (y1 >= Htop) { Htop = y1; tmin = bmin; tmax = bmax; top = t; }
            }
            // ---- crown
            RecordRoof(tmin, tmax, Htop);
            float sx = tmax.x - tmin.x, sz = tmax.z - tmin.z;
            int crown = r.Weighted(Htop > 60 && sx >= 13 && sz >= 13 ? 2.2f : 0, 1.4f, 1f);
            if (crown == 0) Helipad(mb, tmin, tmax, Htop);
            else if (crown == 1) { RoofDress(mb, tmin, tmax, Htop, top.st, rot, outward); ShackPile(mb, tmin, tmax, Htop); roofClutter.Add(new Vector4((tmin.x + tmax.x) * .5f, Htop, (tmin.z + tmax.z) * .5f, Mathf.Max(tmax.x - tmin.x, tmax.z - tmin.z))); }
            else RoofDress(mb, tmin, tmax, Htop, top.st, rot, outward);
            if (Htop > 46) { AircraftLight(new Vector3(tmin.x + .5f, Htop + 1.5f, tmin.z + .5f)); AircraftLight(new Vector3(tmax.x - .5f, Htop + 1.5f, tmax.z - .5f)); }
            // the Bloom: ivy from the pavement, curtains off the terraces
            for (int iv = 0; iv < (r.Chance(Mathf.Min(1, .8f * Th.vines)) ? r.Range(1, 3) : 0); iv++) { float uc = a + r.Range(1f, width - 1); vines.Ivy(W(uc, Kerb, 0), outward, rot * Vector3.right, r.Range(4f, 12f), r.Range(6f, Mathf.Min(HOf(tiers[0].f1) + 8, 34f))); }
            foreach (var t in tiers) if (t.f0 > 0 && r.Chance(.35f * Th.vines)) vines.Curtain(W(t.lo + .5f, HOf(t.f1) + .9f, -t.inset + .25f), W(t.hi - .5f, HOf(t.f1) + .9f, -t.inset + .25f), r.Range(4f, 14f), outward, 1.2f);
            if (Htop > 28 && r.Chance(.5f)) WallWash(W(Mathf.Lerp(a, b, .5f), Htop + .6f, -top.inset + 1.2f), rot * new Vector3(0, -1f, -.38f), r.Chance(.6f) ? new Color(1f, .7f, .45f) : Neon[r.Range(0, Neon.Length)], Mathf.Min(Htop * .8f, 40), 9000, 120);
            var go = mb.Bake("Stack_" + buildings.Count, root); go.layer = 10;
            var rend = go.GetComponent<MeshRenderer>();
            if (rend != null) foreach (var kv in tints) { int ws = Mats.Slot(rend, kv.Key); if (ws >= 0) Mats.Tint(rend, ws, kv.Value.linear); }
            foreach (var bx in pendingBoxes) AddBox(go, bx.center, bx.size); pendingBoxes.Clear();
            if (r.Chance(.3f)) hailSpots.Add(W((a + b) / 2, Kerb, Walk - .6f));
        }

        /// <summary>Underside of a cantilevered tier: a lit soffit with downlights.</summary>
        void Soffit(MeshBuilder mb, System.Func<float, float, float, Vector3> W, float lo, float hi, float y, float reach)
        {
            for (float u = lo + 1.5f; u < hi - 1; u += 3f)
                for (float o = .6f; o < reach; o += 1.8f) Box(mb, M(r.Chance(.85f) ? "LanternW" : "LampCool"), W(u - .25f, y - .06f, o - .25f), W(u + .25f, y - .01f, o + .25f));
            if (reach > 1.5f && r.Chance(.6f)) SpillLight(W((lo + hi) / 2, y - 1.2f, reach * .5f), new Color(1f, .72f, .46f), 12, 1800);
        }
        /// <summary>Plant-room floor: continuous louvres and a dark band.</summary>
        void Louvres(MeshBuilder mb, System.Func<float, float, float, Vector3> W, float lo, float hi, float y0, float y1)
        {
            var m = M("Metal");
            for (float y = y0 + .3f; y < y1 - .2f; y += .32f) Box(mb, m, W(lo + .2f, y, .02f), W(hi - .2f, y + .08f, .22f));
            for (float u = lo + .2f; u < hi; u += 4f) Box(mb, M("Trim"), W(u, y0, 0), W(u + .3f, y1, .3f));
        }
        /// <summary>Open sky-garden floor: columns, trees and hanging growth between two slabs.</summary>
        void SkyGarden(MeshBuilder mb, System.Func<float, float, float, Vector3> W, float lo, float hi, float y0, float y1, float deep)
        {
            var slab = M("Trim");
            Box(mb, slab, W(lo, y0 - .35f, .6f), W(hi, y0, -deep)); Box(mb, slab, W(lo, y1 - .35f, .6f), W(hi, y1, -deep));
            for (float u = lo + .4f; u < hi; u += r.Range(5f, 7f)) Box(mb, slab, W(u - .3f, y0, -.3f), W(u + .3f, y1 - .35f, .3f));
            for (float u = lo + 2f; u < hi - 1.5f; u += r.Range(2.5f, 4.5f))
            {
                var tp = W(u, y0, -r.Range(.5f, 2.5f)); float th = Mathf.Min(y1 - y0 - 1, r.Range(1.6f, 2.6f));
                mb.Tube(M("Wood"), new[] { tp, tp + new Vector3(r.Range(-.2f, .2f), th, r.Range(-.2f, .2f)) }, .08f, 5);
                vines.Clump(tp + Vector3.up * th, r.Range(1.1f, 1.9f), r.Range(18, 34));
            }
            vines.Curtain(W(lo + .4f, y0 - .3f, .62f), W(hi - .4f, y0 - .3f, .62f), r.Range(3f, 9f), Dir(W, 1), 1.3f);
            for (float u = lo + 2; u < hi - 1; u += 4) Box(mb, M("LanternW"), W(u - .3f, y1 - .42f, -.4f), W(u + .3f, y1 - .36f, .2f));
            SpillLight(W((lo + hi) / 2, y0 + 1.6f, -.5f), new Color(.75f, 1f, .7f), 10, 1400);
        }
        /// <summary>Helipad on the top roof: raised deck, painted circle and H, edge lights, a windsock and a floodlight.</summary>
        void Helipad(MeshBuilder mb, Vector3 bmin, Vector3 bmax, float H)
        {
            var c = (bmin + bmax) / 2; c.y = H; float s = Mathf.Min(Mathf.Min(bmax.x - bmin.x, bmax.z - bmin.z) - 1, 22); float y = H + 1.4f;
            Box(mb, M("Trim"), new Vector3(bmin.x, H, bmin.z), new Vector3(bmax.x, H + .9f, bmin.z + .25f)); Box(mb, M("Trim"), new Vector3(bmin.x, H, bmax.z - .25f), new Vector3(bmax.x, H + .9f, bmax.z));
            Box(mb, M("Trim"), new Vector3(bmin.x, H, bmin.z), new Vector3(bmin.x + .25f, H + .9f, bmax.z)); Box(mb, M("Trim"), new Vector3(bmax.x - .25f, H, bmin.z), new Vector3(bmax.x, H + .9f, bmax.z));
            Box(mb, M("Asphalt"), c + new Vector3(-s / 2, 1.1f, -s / 2), c + new Vector3(s / 2, 1.4f, s / 2));
            foreach (var k in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) }) mb.Tube(M("Metal"), new[] { c + new Vector3(k.x * s * .4f, 0, k.y * s * .4f), c + new Vector3(k.x * s * .4f, 1.1f, k.y * s * .4f) }, .15f, 6);
            float R = s * .38f; int n = 28;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2 / n, a1 = (i + .8f) * Mathf.PI * 2 / n;
                var p0 = c + new Vector3(Mathf.Cos(a0) * R, 1.41f, Mathf.Sin(a0) * R); var p1 = c + new Vector3(Mathf.Cos(a1) * R, 1.41f, Mathf.Sin(a1) * R); var nrm = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * .3f;
                mb.Quad(M("PaintYellow"), p0 - nrm, p0 + nrm, p1 + nrm, p1 - nrm, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
            float hh = s * .22f, hw = s * .16f, st = s * .04f; var pw = M("PaintWhite");
            Box(mb, pw, c + new Vector3(-hw - st, 1.4f, -hh), c + new Vector3(-hw + st, 1.42f, hh)); Box(mb, pw, c + new Vector3(hw - st, 1.4f, -hh), c + new Vector3(hw + st, 1.42f, hh)); Box(mb, pw, c + new Vector3(-hw, 1.4f, -st), c + new Vector3(hw, 1.42f, st));
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2 / 16; var p = c + new Vector3(Mathf.Cos(a) * s * .48f, y + .05f, Mathf.Sin(a) * s * .48f);
                Box(mb, M(i % 2 == 0 ? "LampCool" : "Lantern"), p - new Vector3(.1f, 0, .1f), p + new Vector3(.1f, .14f, .1f));
            }
            var ws = c + new Vector3(s * .46f, y, s * .46f); mb.Tube(M("Metal"), new[] { ws, ws + Vector3.up * 3.5f }, .04f, 4); Box(mb, M("Lantern"), ws + new Vector3(.05f, 3.05f, -.15f), ws + new Vector3(1.2f, 3.35f, .15f));
            SpillLight(c + Vector3.up * 4f, new Color(.8f, .9f, 1f), 18, 2600);
            buildings.Add(new Bounds(c + Vector3.up * .7f, new Vector3(s, 1.4f, s)));
        }
        /// <summary>Informal rooms piled on the roof: shacks on shacks, ladders, laundry, satellite dishes.</summary>
        void ShackPile(MeshBuilder mb, Vector3 bmin, Vector3 bmax, float H)
        {
            int piles = Mathf.Clamp((int)((bmax.x - bmin.x) * (bmax.z - bmin.z) / 140), 1, 3);
            for (int k = 0; k < piles; k++)
            {
                var p = new Vector3(r.Range(bmin.x + 3, bmax.x - 3), H, r.Range(bmin.z + 3, bmax.z - 3));
                int levels = r.Range(2, 5);
                for (int l = 0; l < levels; l++)
                {
                    Shack(mb, p);
                    var ladder = p + new Vector3(r.Range(-1.5f, 1.5f), 0, 1.6f);
                    mb.Tube(M("Metal"), new[] { ladder, ladder + Vector3.up * 2.9f }, .03f, 3); mb.Tube(M("Metal"), new[] { ladder + Vector3.right * .45f, ladder + Vector3.right * .45f + Vector3.up * 2.9f }, .03f, 3);
                    p += new Vector3(r.Range(-1.2f, 1.2f), 2.85f, r.Range(-1f, 1f));
                }
                if (r.Chance(.6f)) SpillLight(p, new Color(1f, .6f, .3f), 10, 900);
            }
        }
    }
}
