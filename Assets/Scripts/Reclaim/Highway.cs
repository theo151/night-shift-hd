using System.Collections;
using UnityEngine;
using NightShift;

namespace Reclaim
{
    /// <summary>
    /// Two abandoned elevated expressways over the grid, running on to the horizon both ways: a heavy concrete deck on
    /// a box girder and hammerhead piers (set on the avenue's centre line between junctions), parapets, sodium lamps,
    /// faded lane paint, and the Bloom: grass in the joints, shrubs along the barriers, vines hanging off the edges.
    /// </summary>
    public static class Highway
    {
        const float P = City.P, Half = 8.6f;
        static Material con, dark, metal, asphalt, white, yellow, leaves, lamp;
        public static IEnumerator Build(City c, Transform parent, Rng r)
        {
            var root = new GameObject("Expressways").transform; root.SetParent(parent, false);
            con = K.M("Wall_concrete"); dark = K.M("Dark"); metal = K.M("Metal"); asphalt = K.M("Asphalt"); white = K.M("PaintWhite"); yellow = K.M("PaintYellow"); leaves = K.M("Leaves"); lamp = K.M("Lamp");
            // in open country the old expressways end in broken spans just past the apron
            float reach = NightShift.Wilds.World.Planned != null ? 330 : 2600;
            Deck(c, root, r, new Vector3(10 * P, 0, -reach), new Vector3(10 * P, 0, c.SizeZ + reach), 31f);
            yield return null;
            Deck(c, root, r, new Vector3(-reach, 0, 9 * P), new Vector3(c.SizeX + reach, 0, 9 * P), 21f);
            yield return null;
        }

        static void Deck(City c, Transform root, Rng r, Vector3 a, Vector3 b, float y)
        {
            var mb = new MeshBuilder(); var glow = new MeshBuilder(); var leaf = new MeshBuilder(); var vines = new Vines(new Rng(r.Range(1, 99999)));
            var dir = (b - a).normalized; var side = new Vector3(dir.z, 0, -dir.x); float len = Vector3.Distance(a, b);
            bool alongZ = Mathf.Abs(dir.z) > .5f;
            Vector3 W(float s, float o, float h) => a + dir * s + side * o + Vector3.up * h;
            void Bx(MeshBuilder m, Material mat, Vector3 p, Vector3 q, int skip = 0) => m.Box(mat, Vector3.Min(p, q), Vector3.Max(p, q), skip);
            float inX0 = -60, inX1 = (alongZ ? c.SizeZ : c.SizeX) + 60; float along0 = Vector3.Dot(a, dir);
            const float seg = 120;
            for (float s0 = 0; s0 < len; s0 += seg)
            {
                float s1 = Mathf.Min(len, s0 + seg);
                // deck slab, girder, parapets, wearing course
                Bx(mb, con, W(s0, -Half, y - 1.1f), W(s1, Half, y));
                Bx(mb, con, W(s0, -Half * .55f, y - 3.4f), W(s1, Half * .55f, y - 1.1f), 8);
                Bx(mb, con, W(s0, -Half, y), W(s1, -Half + .45f, y + 1.15f));
                Bx(mb, con, W(s0, Half - .45f, y), W(s1, Half, y + 1.15f));
                Bx(mb, metal, W(s0, -Half + .1f, y + 1.15f), W(s1, -Half + .25f, y + 1.3f));
                Bx(mb, metal, W(s0, Half - .25f, y + 1.15f), W(s1, Half - .1f, y + 1.3f));
                mb.QuadW(asphalt, W(s0, -Half + .45f, y + .06f), W(s0, Half - .45f, y + .06f), W(s1, Half - .45f, y + .06f), W(s1, -Half + .45f, y + .06f));
                // centre barrier
                Bx(mb, con, W(s0, -.3f, y), W(s1, .3f, y + .85f));
                // underside drip edge lights (dead mostly)
            }
            // lane paint, worn: dashes that give out
            for (float s = 2; s < len; s += 12)
            {
                if (r.Chance(.35f)) continue;
                foreach (float o in new[] { -4.1f, 4.1f }) mb.QuadW(white, W(s, o - .08f, y + .09f), W(s, o + .08f, y + .09f), W(s + 4.5f, o + .08f, y + .09f), W(s + 4.5f, o - .08f, y + .09f));
            }
            // piers: mid-block on the avenue centre line inside the city (clear of both lanes), every 45 m outside it
            float size = alongZ ? c.SizeZ : c.SizeX; var piers = new System.Collections.Generic.List<float>();
            for (int j = 0; (j + .5f) * P < size; j++) piers.Add((j + .5f) * P);
            for (float g = -60; g > along0; g -= 45) piers.Add(g);
            for (float g = size + 60; g < along0 + len; g += 45) piers.Add(g);
            foreach (float g in piers)
            {
                float s = g - along0; if (s < 0 || s > len) continue;
                bool inside = g > 0 && g < size;
                var p = W(s, 0, 0);
                Vector3 lo = p - side * .9f - dir * 1.3f, hi = p + side * .9f + dir * 1.3f + Vector3.up * (y - 4.6f);
                Bx(mb, con, lo, hi);
                Bx(mb, con, p - side * (Half * .75f) - dir * 1.4f + Vector3.up * (y - 4.9f), p + side * (Half * .75f) + dir * 1.4f + Vector3.up * (y - 3.4f));
                if (inside)
                {
                    // Recessed service lights beneath the near edges of the hammerhead.
                    var tube = alongZ ? K.M("LampCool") : lamp;
                    var tint = alongZ ? new Color(.23f, .81f, 1f) : new Color(1f, .39f, .13f);
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        float o = sign * 4.4f, h = y - 4.9f;
                        Bx(mb, dark, W(s-1.23f, o-.45f, h-.22f), W(s+1.23f, o+.45f, h+.03f));
                        for (int row = -1; row <= 1; row++)
                            Bx(glow, tube, W(s-1.07f, o+row*.25f-.07f, h-.28f), W(s+1.07f, o+row*.25f+.07f, h-.23f));
                        c.SpillLight(W(s, o, h-.85f), tint, h+6f, h*680f);
                        // Shielded vertical markers at wheel height, recessed inside the traffic envelope.
                        float face = sign * 1.3f;
                        for (int edge = -1; edge <= 1; edge += 2)
                        {
                            float x = edge * .74f;
                            Bx(mb, dark, W(s+face, x-.11f, .24f), W(s+face+sign*.055f, x+.11f, 1.08f));
                            Bx(glow, tube, W(s+face+sign*.057f, x-.046f, .34f), W(s+face+sign*.07f, x+.046f, .98f));
                        }
                        c.SpillLight(W(s+face+sign*.82f, 0, .68f), tint, 4.8f, 490f);
                        // Reflective bands on the traffic-facing edges of the pier.
                        for (int stripe = 0; stripe < 3; stripe++)
                        {
                            float level = 1.14f + stripe * .43f;
                            Bx(glow, stripe == 2 ? white : yellow, W(s+sign*1.31f,-.84f,level), W(s+sign*1.33f,.84f,level+.19f));
                        }
                    }
                    K.Collider(root, Vector3.Min(lo, hi), Vector3.Max(lo, hi), "Expressway pier");
                    Solid(s-1.4f,s+1.4f,-Half*.75f,Half*.75f,y-4.9f,y-3.4f,"Expressway pier cap");
                }
                // the Bloom climbing the pier, and weeds round its foot
                if (r.Chance(.75f)) vines.Ivy(p + side * .92f, side, dir, 2.2f, r.Range(5f, y - 5));
                if (r.Chance(.6f)) vines.Ivy(p - side * .92f, -side, -dir, 2.2f, r.Range(5f, y - 5));
                for (int k = 0; k < 10; k++) K.Tuft(leaf, leaves, p + side * r.Range(-1.4f, 1.4f) + dir * r.Range(-1.9f, 1.9f), r.Range(.3f, .7f), r);
            }
            // lamps every 34 m, staggered, sodium; most still burn
            for (float s = 10; s < len; s += 34)
            {
                int k = ((int)(s / 34)) % 2 == 0 ? 1 : -1; var foot = W(s, k * (Half - .3f), y + 1.15f);
                var head = foot + Vector3.up * 7.6f - side * k * 2.2f;
                mb.Tube(metal, new[] { foot, foot + Vector3.up * 7.2f, head + side * k * .3f, head }, .12f, 5);
                bool live = r.Chance(.75f);
                (live ? glow : mb).Box(live ? lamp : dark, head + new Vector3(-.35f, -.12f, -.35f), head + new Vector3(.35f, 0, .35f));
                float g = along0 + s;
                if (live && g > -150 && g < (alongZ ? c.SizeZ : c.SizeX) + 150) K.Spot(c, head - Vector3.up * .2f, Vector3.down, new Color(1f, .5f, .18f), 30, 9000, 100);
            }
            // the Bloom on the deck: grass in the joints and along the barriers, shrubs, and curtains over the edges
            for (float s = 0; s < len; s += r.Range(.35f, 1.1f))
            {
                float g = along0 + s; float wild = Mathf.PerlinNoise(g * .013f, y) ;
                if (wild < .3f) continue;
                float o = r.Chance(.5f) ? r.Range(-Half + .6f, -Half + 2.2f) : r.Range(Half - 2.2f, Half - .6f);
                if (r.Chance(.25f)) o = r.Range(-.9f, .9f);
                K.Tuft(leaf, leaves, W(s, o, y), r.Range(.4f, 1.1f) * (.6f + wild), r);
                if (wild > .5f && r.Chance(.07f)) { float bs = r.Range(1.4f, 3f); K.Bush(leaf, leaves, W(s, o, y + bs * .4f), bs, r, 9); }
            }
            for (float s = 0; s < len; s += r.Range(6f, 22f))
            {
                float g = along0 + s; bool near = g > -400 && g < (alongZ ? c.SizeZ : c.SizeX) + 400;
                if (!near && r.Chance(.6f)) continue;
                int k = r.Chance(.5f) ? 1 : -1; float w = r.Range(3f, 12f);
                vines.Curtain(W(s, k * (Half + .15f), y + 1f), W(s + w, k * (Half + .15f), y + 1f), r.Range(3f, near ? 11f : 7f), side * k, near ? .9f : .4f);
                if (vines.Verts > 180000) vines.Bake(root, "Bloom");
            }
            K.Flush(mb, "Expressway", root, true); K.Flush(glow, "ExpresswayLamps", root, false); K.Flush(leaf, "ExpresswayWeeds", root, false);
            if (vines.Verts > 0) vines.Bake(root, "Bloom");
            void Solid(float start,float end,float left,float right,float bottom,float top,string name)
            {
                var a0=W(start,left,bottom); var b0=W(end,right,top);
                K.Collider(root,Vector3.Min(a0,b0),Vector3.Max(a0,b0),name);
            }
            Solid(0,len,-Half,Half,y-1.1f,y+.06f,"Expressway road surface");
            Solid(0,len,-Half*.55f,Half*.55f,y-3.4f,y-1.1f,"Expressway girder");
            Solid(0,len,-Half,-Half+.45f,y,y+1.15f,"Expressway west parapet");
            Solid(0,len,Half-.45f,Half,y,y+1.15f,"Expressway east parapet");
            Solid(0,len,-.3f,.3f,y,y+.85f,"Expressway median");
        }
    }
}
