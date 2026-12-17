using System.Collections.Generic;
using UnityEngine;

namespace NightShift.Wilds
{
    /// <summary>
    /// People in the Wilds: relay stations at the ends of the highways (a bunker cut into the ground with a great round
    /// door, a floodlit landing pad, containers, and a lattice mast with red beacons you can see from kilometres away),
    /// lone relay masts on the ridgelines, and on the horizon the other knots of Vesper and Halcyon Spire itself.
    /// </summary>
    public sealed class Outposts
    {
        public sealed class Site { public string name; public Vector3 pos, facing; public float radius = 46; }
        public readonly List<Site> sites = new();
        readonly Land land; readonly Rng r; readonly Biome b;
        public readonly List<Material> blinkers = new();

        public Outposts(Land land, Biome b, Rng r) { this.land = land; this.b = b; this.r = r; }

        public Site Add(string name, Vector3 pos, Vector3 facing) { var s = new Site { name = name, pos = pos, facing = facing.normalized }; sites.Add(s); return s; }

        /// <summary>Level the ground for each station: a flat pad blended into the land around it.</summary>
        public void Flatten()
        {
            foreach (var s in sites)
            {
                float R = s.radius, blend = 40; int rad = Mathf.CeilToInt((R + blend) / Land.Step);
                int cx = Mathf.RoundToInt((s.pos.x - Land.Origin.x) / Land.Step), cz = Mathf.RoundToInt((s.pos.z - Land.Origin.z) / Land.Step);
                for (int z = cz - rad; z <= cz + rad; z++)
                    for (int x = cx - rad; x <= cx + rad; x++)
                    {
                        if (x < 0 || z < 0 || x >= Land.Res || z >= Land.Res) continue;
                        float wx = Land.Origin.x + x * Land.Step - s.pos.x, wz = Land.Origin.z + z * Land.Step - s.pos.z;
                        float d = Mathf.Sqrt(wx * wx + wz * wz); float t = Mathf.Clamp01((d - R) / blend); t = t * t * (3 - 2 * t);
                        int i = z * Land.Res + x; land.h[i] = Mathf.Lerp(s.pos.y - .3f, land.h[i], t);
                    }
            }
        }

        Material Blink(string baseMat, Color c, float nits)
        {
            var m = new Material(Mats.City(baseMat)) { name = "WildsBeacon" }; m.SetColor("_EmissiveColor", c * nits); blinkers.Add(m); return m;
        }

        public void Build(Transform parent, City city)
        {
            var con = Mats.City("Wall_concrete"); var dark = Mats.City("Dark"); var metal = Mats.City("Metal"); var fascia = Mats.City("Fascia");
            var warm = Mats.City("WinLitWarm"); var cool = Mats.City("LampCool"); var yellow = Mats.City("PaintYellow"); var container = Mats.City("Wall_container");
            var red = Blink("Aircraft", b.beacon, 60);
            var root = new GameObject("Wilds Outposts").transform; root.SetParent(parent, false);
            foreach (var s in sites)
            {
                var mb = new MeshBuilder(); var glow = new MeshBuilder();
                var f = s.facing; var side = new Vector3(f.z, 0, -f.x); var c = s.pos;
                Vector3 W(float x, float y, float z) => c + side * x + Vector3.up * y + f * z;
                // the pad: an octagon of concrete with a yellow ring and a ring of landing lights
                int segs = 24; float pr = 30;
                for (int k = 0; k < segs; k++)
                {
                    float a0 = k * Mathf.PI * 2 / segs, a1 = (k + 1) * Mathf.PI * 2 / segs;
                    Vector3 P(float a, float rr, float y = .05f) => c + new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr);
                    mb.Quad(con, P(a0, 0), P(a0, pr), P(a1, pr), P(a1, 0), Vector2.zero, new Vector2(0, pr), new Vector2(1, pr), Vector2.right);
                    mb.Quad(con, P(a1, pr, .05f), P(a0, pr, .05f), P(a0, pr, -.6f), P(a1, pr, -.6f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    mb.Quad(yellow, P(a0, 17.6f, .07f), P(a0, 18.2f, .07f), P(a1, 18.2f, .07f), P(a1, 17.6f, .07f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    var lp = P(a0, pr - .8f, .05f); glow.Box(cool, lp - new Vector3(.18f, 0, .18f), lp + new Vector3(.18f, .12f, .18f));
                }
                // the hall: a long wedge of concrete set behind the pad, its face leaning back, a great round door
                float hw = 24, depth = 20, hgt = 13, back = 40;
                Vector3 fl = W(-hw, 0, back), fr = W(hw, 0, back), tl = W(-hw, hgt, back + 6), tr = W(hw, hgt, back + 6);
                Vector3 bl = W(-hw, 0, back + depth), br = W(hw, 0, back + depth), btl = W(-hw, hgt, back + depth), btr = W(hw, hgt, back + depth);
                mb.QuadW(con, fl, fr, tr, tl);                               // sloped face toward the pad
                mb.QuadW(con, tl, tr, btr, btl);                             // roof
                mb.QuadW(con, br, bl, btl, btr);                             // back
                mb.QuadW(con, bl, fl, tl, btl);                              // ends
                mb.QuadW(con, fr, br, btr, tr);
                // door: a dark disc in a ring of light
                var dc = W(0, 6.4f, back + 2.9f); var n = (W(0, 0, back) - W(0, hgt, back + 6)); var faceN = Vector3.Cross(side, n).normalized; if (Vector3.Dot(faceN, -f) < 0) faceN = -faceN;
                var upOnFace = Vector3.Cross(faceN, side).normalized; if (upOnFace.y < 0) upOnFace = -upOnFace;
                int ringN = 40; float rIn = 5.1f, rOut = 5.6f;
                for (int k = 0; k < ringN; k++)
                {
                    float a0 = k * Mathf.PI * 2 / ringN, a1 = (k + 1) * Mathf.PI * 2 / ringN;
                    Vector3 Q(float a, float rr, float o) => dc + (side * Mathf.Cos(a) + upOnFace * Mathf.Sin(a)) * rr + faceN * o;
                    glow.Quad(cool, Q(a1, rIn, .12f), Q(a0, rIn, .12f), Q(a0, rOut, .12f), Q(a1, rOut, .12f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    mb.Quad(dark, Q(a1, 0, .06f), Q(a0, 0, .06f), Q(a0, rIn, .06f), Q(a1, rIn, .06f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
                // a slit of warm windows across the face, and a lit cabin at one end
                var s0 = W(-hw + 3, 9.6f, back + 4.42f); var s1 = W(hw - 3, 9.6f, back + 4.42f);
                glow.Quad(warm, s0 + faceN * .1f, s1 + faceN * .1f, s1 + faceN * .1f + upOnFace * .9f, s0 + faceN * .1f + upOnFace * .9f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                mb.Box(fascia, Vector3.Min(W(hw - 6, hgt, back + 8), W(hw - 1, hgt + 4, back + 14)), Vector3.Max(W(hw - 6, hgt, back + 8), W(hw - 1, hgt + 4, back + 14)));
                var cab = W(hw - 3.5f, hgt + 2.2f, back + 7.9f); glow.Box(warm, cab - new Vector3(1.6f, .8f, .1f), cab + new Vector3(1.6f, .8f, .1f));
                // roof plant: dishes, boxes, antennas
                for (int k = 0; k < 5; k++)
                {
                    var p = W(r.Range(-hw + 4, hw - 8), hgt, back + r.Range(9f, depth - 2));
                    if (r.Chance(.5f)) mb.Box(metal, p - new Vector3(1.2f, 0, 1.2f), p + new Vector3(1.2f, r.Range(1.2f, 2.6f), 1.2f));
                    else { mb.Tube(metal, new[] { p, p + Vector3.up * 2 }, .12f, 5); mb.Tube(fascia, new[] { p + Vector3.up * 2.2f + f * .3f, p + Vector3.up * 2.6f - f * .2f }, 1.3f, 10); }
                }
                // containers by the hall
                for (int k = 0; k < 4; k++)
                {
                    var p = W(-hw - 8 + (k % 2) * 2.6f, (k / 2) * 2.6f, back + 4 + k * .4f);
                    Roads.OrientedBox(mb, container, p + Vector3.up * 1.3f, f, side, new Vector3(12.2f, 2.6f, 2.45f));
                }
                // the mast: four legs, braces every 6 m, red beacons at thirds and on top
                float mh = r.Range(58f, 84f); var mp = W(-hw - 18, 0, back + depth * .6f);
                Mast(mb, glow, metal, red, mp, mh, 2.4f);
                // flood poles on the pad's edge, their light cutting through the rain
                foreach (int sgn in new[] { -1, 1 })
                {
                    var pole = W(sgn * (pr + 2), 0, 6);
                    mb.Box(metal, pole - new Vector3(.2f, 0, .2f), pole + new Vector3(.2f, 14, .2f));
                    var head = pole + Vector3.up * 14; glow.Box(cool, head - new Vector3(.8f, .3f, .8f), head + new Vector3(.8f, .1f, .8f));
                    if (city) Reclaim.K.Spot(city, head, ((c - head).normalized + Vector3.down).normalized, new Color(.86f, .93f, 1f), 70, 42000, 62);
                }
                if (city) { city.SpillLight(W(0, 10, back - 1), b.outpostLight, 34, 9000); city.SpillLight(dc + faceN * 3, new Color(.6f, .85f, 1f), 16, 3500); }
                var go = mb.Bake("Outpost " + s.name, root, true, true);
                if (go.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                glow.Bake("OutpostLights", root, false);
            }
        }

        public static void Mast(MeshBuilder mb, MeshBuilder glow, Material metal, Material red, Vector3 basePos, float h, float half)
        {
            var legs = new Vector3[4];
            for (int k = 0; k < 4; k++) legs[k] = new Vector3((k & 1) == 0 ? -1 : 1, 0, (k & 2) == 0 ? -1 : 1);
            Vector3 L(int k, float y) { float t = y / h; return basePos + legs[k] * half * (1 - t * .6f) + Vector3.up * y; }
            for (int k = 0; k < 4; k++) mb.Tube(metal, new[] { L(k, 0), L(k, h) }, .16f, 5);
            int[] ring = { 0, 1, 3, 2, 0 };
            for (float y = 6; y < h; y += 6)
                for (int e = 0; e < 4; e++) { mb.Tube(metal, new[] { L(ring[e], y), L(ring[e + 1], y) }, .07f, 4); mb.Tube(metal, new[] { L(ring[e], y - 6), L(ring[e + 1], y) }, .05f, 4); }
            mb.Box(metal, basePos + new Vector3(-half * .5f, h, -half * .5f), basePos + new Vector3(half * .5f, h + .4f, half * .5f));
            mb.Tube(metal, new[] { basePos + Vector3.up * h, basePos + Vector3.up * (h + 9) }, .1f, 5);
            foreach (float y in new[] { h / 3, h * 2 / 3, h + .5f, h + 9 })
            {
                float w = y > h ? .35f : .28f;
                for (int k = 0; k < (y > h ? 1 : 4); k++)
                {
                    var p = y > h ? basePos + Vector3.up * y : L(k, y) + legs[k] * .3f;
                    glow.Box(red, p - Vector3.one * w, p + Vector3.one * w);
                }
            }
        }

        /// <summary>Lone relay masts on high ground, dotting the ridgelines with red.</summary>
        public void RidgeMasts(Transform parent, Roads roads, int count)
        {
            var metal = Mats.City("Metal"); var red = blinkers.Count > 0 ? blinkers[0] : Blink("Aircraft", b.beacon, 60);
            var mb = new MeshBuilder(); var glow = new MeshBuilder(); int made = 0;
            for (int tries = 0; tries < 4000 && made < count; tries++)
            {
                var p = new Vector3(Land.Origin.x + r.Range(500f, Land.Size - 500), 0, Land.Origin.z + r.Range(500f, Land.Size - 500));
                float y = land.Sample(p.x, p.z); if (y < 120 || y > 700) continue;
                bool peak = true; for (int k = 0; k < 8 && peak; k++) { float a = k * Mathf.PI / 4; if (land.Sample(p.x + Mathf.Cos(a) * 60, p.z + Mathf.Sin(a) * 60) > y + 1) peak = false; }
                if (!peak || roads.DistanceTo(p.x, p.z) < 30) continue;
                p.y = y - .5f; Mast(mb, glow, metal, red, p, r.Range(40f, 70f), 1.8f); made++;
            }
            mb.Bake("RidgeMasts", parent, true); glow.Bake("RidgeBeacons", parent, false);
        }

        /// <summary>The horizon: Halcyon Spire far off in one direction, and the other knots of Vesper glowing in the haze.</summary>
        public void Horizon(Transform parent, float spireBearing)
        {
            var dark = Mats.City("Dark"); var cool = Mats.City("LampCool"); var warm = Mats.City("WinLitWarm"); var win = Mats.City("WinLit"); var lamp = Mats.City("Lantern");
            var red = blinkers.Count > 0 ? blinkers[0] : Blink("Aircraft", b.beacon, 60);
            var root = new GameObject("Wilds Horizon").transform; root.SetParent(parent, false);
            var mb = new MeshBuilder(); var glow = new MeshBuilder();
            // the Spire: an octagonal shaft 1.7 km tall, banded with light, a beam from its crown into the cloud
            var dir = new Vector3(Mathf.Sin(spireBearing), 0, Mathf.Cos(spireBearing));
            var sp = Land.Center + dir * 7600 + Vector3.down * 40; float H = 1750;
            for (int k = 0; k < 8; k++)
            {
                float a0 = k * Mathf.PI / 4, a1 = (k + 1) * Mathf.PI / 4;
                for (float y = 0; y < H; y += 50)
                {
                    float y1 = Mathf.Min(H, y + 50);
                    float R0 = Mathf.Lerp(120, 34, y / H), R1 = Mathf.Lerp(120, 34, y1 / H);
                    Vector3 P(float a, float rr, float yy) => sp + new Vector3(Mathf.Cos(a) * rr, yy, Mathf.Sin(a) * rr);
                    mb.Quad(dark, P(a0, R0, y), P(a1, R0, y), P(a1, R1, y1), P(a0, R1, y1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    if (((int)(y / 50)) % 3 == 1)
                    {
                        float yb = y + 22; float Rb = Mathf.Lerp(120, 34, yb / H) + .6f;
                        glow.Quad(k % 2 == 0 ? cool : warm, P(a0, Rb, yb), P(a1, Rb, yb), P(a1, Rb, yb + 3), P(a0, Rb, yb + 3), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    }
                }
            }
            var crown = sp + Vector3.up * H;
            glow.Box(cool, crown - new Vector3(40, 6, 40), crown + new Vector3(40, 0, 40));
            for (int k = 0; k < 4; k++) { var p = crown + new Vector3((k & 1) == 0 ? -36 : 36, 2, (k & 2) == 0 ? -36 : 36); glow.Box(red, p - Vector3.one * 3, p + Vector3.one * 3); }
            var beamM = Mats.City("BeaconFx");
            var beam = new MeshBuilder();
            for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 4; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 9; beam.Quad(beamM, crown - d, crown + d, crown + d + Vector3.up * 2600, crown - d + Vector3.up * 2600, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); }
            var beamGo = beam.Bake("SpireBeam", root, false);
            if (beamGo.TryGetComponent<MeshRenderer>(out var br)) { var mpb = new MaterialPropertyBlock(); mpb.SetVector("_UnlitColor", new Vector4(.5f, .75f, 1f, 1) * 2.4f); br.SetPropertyBlock(mpb); }
            // the other knots: clusters of towers glowing on the horizon
            for (int knot = 0; knot < 3; knot++)
            {
                float bearing = spireBearing + 1.7f + knot * 1.45f + r.Range(-.25f, .25f);
                var kc = Land.Center + new Vector3(Mathf.Sin(bearing), 0, Mathf.Cos(bearing)) * r.Range(6500f, 8800f) + Vector3.down * 30;
                int towers = r.Range(26, 44);
                for (int t = 0; t < towers; t++)
                {
                    var p = kc + new Vector3(r.Range(-320f, 320f), 0, r.Range(-320f, 320f));
                    float w = r.Range(24f, 48f), h = Mathf.Lerp(80, r.Range(160f, 520f), 1 - (p - kc).magnitude / 460);
                    mb.Box(dark, p - new Vector3(w / 2, 0, w / 2), p + new Vector3(w / 2, h, w / 2), 4);
                    var face = (Land.Center - p); face.y = 0; face.Normalize();
                    var fs = new Vector3(face.z, 0, -face.x);
                    for (float y = 20; y < h - 4; y += 7)
                        for (float u = -w / 2 + 3; u < w / 2 - 3; u += 5)
                        {
                            if (r.Value > .3f) continue;
                            var q = p + face * (w / 2 + .3f) + fs * u + Vector3.up * y;
                            var m = r.Chance(.7f) ? warm : r.Chance(.5f) ? win : lamp;
                            glow.Quad(m, q + fs * 1.6f, q - fs * 1.6f, q - fs * 1.6f + Vector3.up * 2.2f, q + fs * 1.6f + Vector3.up * 2.2f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                        }
                    if (h > 300) { var top = p + Vector3.up * (h + 2); glow.Box(red, top - Vector3.one * 2, top + Vector3.one * 2); }
                }
            }
            mb.Bake("HorizonShapes", root, false); glow.Bake("HorizonLights", root, false);
        }
    }
}
