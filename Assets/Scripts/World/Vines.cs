using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// The Bloom: VERDANT overgrowth on Lantern Row. Ivy climbs facades along branching stems (leaf cards a few cm off
    /// the wall), strands hang from cables, balconies and roof edges, and bioluminescent flowers glow cyan and pink in
    /// the clusters. Everything accumulates into a few merged meshes. Leaf atlas tiles: 0 ivy, 1 blades, 2 foliage, 3 flowers.
    /// </summary>
    public class Vines
    {
        readonly MeshBuilder mb = new(); readonly Rng r;
        readonly Material leaf, stem, glowC, glowP;
        public Vines(Rng rng) { r = rng; leaf = Mats.City("Leaves"); stem = Mats.City("Vine"); glowC = Mats.City("LeafGlowCyan"); glowP = Mats.City("LeafGlowPink"); }

        static Vector2 T(int tile, float u, float v) { int tx = tile % 2, ty = 1 - tile / 2; return new Vector2((tx + u) * .5f, (ty + v) * .5f); }

        /// <summary>A leaf card centred at p, facing n, size s, using an atlas tile.</summary>
        void Card(Vector3 p, Vector3 n, Vector3 up, float s, int tile, Material m)
        {
            var right = Vector3.Cross(up, n).normalized; var u = Vector3.Cross(n, right).normalized;
            float a = r.Range(0f, Mathf.PI * 2); var rr = right * Mathf.Cos(a) + u * Mathf.Sin(a); var uu = Vector3.Cross(n, rr);
            var h = s * .5f;
            mb.Quad(m, p - rr * h - uu * h, p + rr * h - uu * h, p + rr * h + uu * h, p - rr * h + uu * h, T(tile, 0, 0), T(tile, 1, 0), T(tile, 1, 1), T(tile, 0, 1));
        }

        /// <summary>Ivy climbing a wall: origin on the wall foot, n = wall normal, along = wall tangent.</summary>
        public void Ivy(Vector3 origin, Vector3 n, Vector3 along, float width, float height)
        {
            int stems = Mathf.Max(2, (int)(width / 1.2f));
            var pts = new List<Vector3>();
            for (int k = 0; k < stems; k++)
            {
                var p = origin + along * r.Range(-width / 2, width / 2) + n * .04f; float h = height * r.Range(.45f, 1f);
                pts.Clear(); pts.Add(p);
                var dir = Vector3.up;
                for (float y = 0; y < h; y += .35f)
                {
                    dir = (dir + along * r.Range(-.5f, .5f) * .5f).normalized; dir.y = Mathf.Max(dir.y, .55f); dir = (dir - n * Vector3.Dot(dir, n)).normalized;
                    p += dir * .35f; pts.Add(p);
                    // leaves on both sides of the stem, dense near the bottom, thinning up high
                    int nl = y < h * .7f ? 3 : 1;
                    for (int q = 0; q < nl; q++)
                    {
                        var lp = p + along * r.Range(-.35f, .35f) + Vector3.up * r.Range(-.15f, .15f) + n * r.Range(.03f, .14f);
                        var ln = (n + along * r.Range(-.4f, .4f) + Vector3.up * r.Range(-.2f, .4f)).normalized;
                        bool flower = r.Chance(.025f);
                        Card(lp, ln, Vector3.up, flower ? r.Range(.25f, .4f) : r.Range(.45f, .8f), flower ? 3 : r.Pick(0, 0, 2), flower ? (r.Chance(.6f) ? glowC : glowP) : leaf);
                    }
                    // side shoots
                    if (r.Chance(.06f)) Hang(p + n * .1f, r.Range(.8f, 2.5f), n);
                }
                if (pts.Count > 1) mb.Tube(stem, pts, .025f, 4);
            }
        }

        /// <summary>A strand hanging from an anchor, with leaves and the odd glowing flower.</summary>
        public void Hang(Vector3 top, float length, Vector3 bias)
        {
            var pts = new List<Vector3>(); var p = top; float sway = r.Range(-.25f, .25f); var side = Vector3.Cross(Vector3.up, bias.sqrMagnitude > 0 ? bias : Vector3.forward).normalized;
            for (float t = 0; t <= length; t += .3f)
            {
                p = top + Vector3.down * t + side * Mathf.Sin(t * 1.3f) * sway + bias * t * .05f; pts.Add(p);
                if (r.Chance(.8f))
                {
                    var n = (new Vector3(r.Range(-1f, 1f), r.Range(-.3f, .3f), r.Range(-1f, 1f))).normalized;
                    bool flower = r.Chance(.05f);
                    Card(p + n * .05f, n, Vector3.down, flower ? r.Range(.2f, .35f) : r.Range(.35f, .7f), flower ? 3 : r.Pick(1, 2, 0), flower ? (r.Chance(.5f) ? glowC : glowP) : leaf);
                }
            }
            if (pts.Count > 1) mb.Tube(stem, pts, .015f, 4);
        }

        /// <summary>A curtain of strands along an edge (roof parapet, balcony, cable).</summary>
        public void Curtain(Vector3 a, Vector3 b, float maxLen, Vector3 outward, float density = 1.2f)
        {
            float len = Vector3.Distance(a, b); int n = Mathf.Max(1, (int)(len * density));
            for (int k = 0; k < n; k++) if (r.Chance(.75f)) Hang(Vector3.Lerp(a, b, r.Value) + outward * .1f, maxLen * r.Range(.25f, 1f), outward);
        }

        /// <summary>A bush/clump of foliage (balcony pots, ledges, kerbside).</summary>
        public void Clump(Vector3 c, float size, int count)
        {
            for (int k = 0; k < count; k++)
            {
                var o = Random.insideUnitSphere; o.y = Mathf.Abs(o.y);
                var n = (o + Vector3.up * .5f).normalized;
                Card(c + o * size, n, Vector3.up, r.Range(.4f, .7f) * size * 1.5f, r.Chance(.04f) ? 3 : 2, r.Chance(.04f) ? glowC : leaf);
            }
        }

        public int Verts => mb.VertexCount;
        public GameObject Bake(Transform parent, string name) { var g = mb.Bake(name, parent, false); mb.Clear(); return g; }
    }
}
