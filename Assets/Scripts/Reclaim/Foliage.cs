using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using NightShift;

namespace Reclaim
{
    /// <summary>
    /// A new, painted-from-code foliage atlas that replaces the game's flat cartoon leaf sheet for every leaf card in the
    /// city (the Bloom's ivy and curtains as well as Reclaim's grass and shrubs). Same tile layout: 0 ivy, 1 grass
    /// blades, 2 dense foliage, 3 weeds and small flowers. Mips keep alpha-test coverage so grass doesn't thin out
    /// with distance.
    /// </summary>
    public static class Foliage
    {
        const int S = 2048, T = 1024; static Color32[] px; static System.Random rnd;
        static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        public static void Install()
        {
            try
            {
                var orig = Mats.City("Leaves");
                var m = new Material(orig) { name = "Leaves" };
                m.SetTexture("_BaseColorMap", Build());
                m.SetColor("_BaseColor", new Color(1f, 1f, 1f));
                m.SetFloat("_AlphaCutoff", .5f); m.SetFloat("_Smoothness", .38f);
                var cache = (Dictionary<string, Material>)typeof(Mats).GetField("cache", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
                cache["City/Leaves"] = m;
                Debug.Log("[Reclaim] foliage atlas installed");
            }
            catch (System.Exception e) { Debug.LogWarning("[Reclaim] foliage: " + e); }
        }

        static Color32 Green(float light, float yellow)
        {
            var dark = new Color(.07f, .14f, .05f); var mid = new Color(.2f, .34f, .1f); var lite = new Color(.42f, .52f, .2f);
            var c = light < .5f ? Color.Lerp(dark, mid, light * 2) : Color.Lerp(mid, lite, (light - .5f) * 2);
            c = Color.Lerp(c, new Color(.5f, .48f, .2f) * (.5f + light * .6f), yellow);
            c.a = 1; return c;
        }
        static void Put(int x, int y, Color32 c) { if (x < 0 || y < 0 || x >= S || y >= S) return; px[y * S + x] = c; }

        /// <summary>Tapered curved blade from base (bx,by), length L, width w, lean (radians), bend.</summary>
        static void Blade(int ox, int oy, float bx, float by, float L, float w, float lean, float bend, Color32 c0, Color32 c1)
        {
            int steps = (int)(L * 1.2f);
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps; float ang = lean + bend * t * t;
                float x = bx + Mathf.Sin(lean) * L * t + Mathf.Sin(bend) * L * .5f * t * t, y = by + Mathf.Cos(ang) * L * t;
                float hw = w * (1 - t) * .5f + .6f;
                var c = Color32.Lerp(c0, c1, t);
                for (float k = -hw; k <= hw; k += .7f) { int xx = (int)(x + k), yy = (int)y; if (xx >= 0 && xx < T && yy >= 0 && yy < T) Put(ox + xx, oy + yy, c); }
            }
        }
        /// <summary>Rotated leaf ellipse with a darker midrib.</summary>
        static void LeafShape(int ox, int oy, float cx, float cy, float len, float wid, float ang, Color32 c, float lobes = 0)
        {
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang); int r = (int)(len + 2);
            var rib = Color32.Lerp(c, new Color32(20, 30, 12, 255), .45f);
            for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
            {
                float u = (dx * ca + dy * sa) / len, v = (-dx * sa + dy * ca) / wid;
                float edge = 1 - u * u; if (lobes > 0) edge *= .75f + .25f * Mathf.Cos(Mathf.Atan2(v, u) * lobes);
                // pointed tip
                float vv = v / Mathf.Max(.05f, Mathf.Sqrt(Mathf.Max(0, edge)) * (1 - .35f * Mathf.Max(0, u)));
                if (u < -1 || u > 1 || Mathf.Abs(vv) > 1) continue;
                int x = (int)(cx + dx), y = (int)(cy + dy); if (x < 0 || y < 0 || x >= T || y >= T) continue;
                float shade = .85f + .15f * u - .12f * Mathf.Abs(vv);
                var col = Mathf.Abs(v) < .06f && u > -.9f ? rib : new Color32((byte)(c.r * shade), (byte)(c.g * shade), (byte)(c.b * shade), 255);
                Put(ox + x, oy + y, col);
            }
        }

        static Texture2D Build()
        {
            rnd = new System.Random(1234); px = new Color32[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(40, 60, 25, 0);
            // tile 1 (top right): grass blades
            {
                int ox = T, oy = T;
                for (int k = 0; k < 230; k++)
                {
                    float bx = T * .5f + R(-170, 170) * (k < 120 ? .6f : 1); float L = R(380, 990) * (k < 40 ? .55f : 1);
                    float lean = R(-.35f, .35f) + (bx - T * .5f) / 900f; float bend = lean * R(.5f, 1.8f) + R(-.25f, .25f);
                    float l = R(0, 1); var c0 = Green(l * .4f, R(0, .3f)); var c1 = Green(.35f + l * .65f, R(0, .7f));
                    Blade(ox, oy, bx, R(0, 12), L, R(9, 20), lean, bend, c0, c1);
                }
            }
            // tile 0 (top left): ivy
            {
                int ox = 0, oy = T;
                for (int k = 0; k < 120; k++)
                {
                    float a = R(0, 6.283f), d = Mathf.Sqrt(R(0, 1)) * 400; float cx = T * .5f + Mathf.Cos(a) * d, cy = T * .5f + Mathf.Sin(a) * d;
                    float s = R(70, 125);
                    LeafShape(ox, oy, cx, cy, s, s * .9f, R(0, 6.283f), Green(R(.1f, .75f), R(0, .25f)), 3);
                }
            }
            // tile 2 (bottom left): dense foliage clump
            {
                int ox = 0, oy = 0;
                for (int k = 0; k < 1300; k++)
                {
                    float a = R(0, 6.283f), d = Mathf.Sqrt(R(0, 1)); float cx = T * .5f + Mathf.Cos(a) * d * 470, cy = T * .5f + Mathf.Sin(a) * d * 440;
                    float light = Mathf.Clamp01(.15f + (1 - d) * .25f + (cy / T) * .45f + R(-.2f, .2f)) * (k < 400 ? .55f : 1);
                    LeafShape(ox, oy, cx, cy, R(28, 54), R(10, 19), R(0, 6.283f), Green(light, R(0, .4f)));
                }
            }
            // tile 3 (bottom right): weeds with tiny pale flowers
            {
                int ox = T, oy = 0;
                for (int k = 0; k < 90; k++) { float bx = T * .5f + R(-220, 220); Blade(ox, oy, bx, 0, R(300, 800), R(10, 22), R(-.4f, .4f), R(-.6f, .6f), Green(.15f, .1f), Green(.6f, R(0, .6f))); }
                for (int k = 0; k < 60; k++) LeafShape(ox, oy, T * .5f + R(-300, 300), R(40, 500), R(40, 80), R(18, 30), R(0, 6.283f), Green(R(.2f, .8f), R(0, .3f)));
                for (int k = 0; k < 45; k++) { float cx = T * .5f + R(-330, 330), cy = R(420, 900); var fc = new Color32(225, 222, 200, 255); for (int p = 0; p < 5; p++) { float a = p * 1.2566f + R(0, .3f); LeafShape(ox, oy, cx + Mathf.Cos(a) * 9, cy + Mathf.Sin(a) * 9, 11, 7, a, fc); } LeafShape(ox, oy, cx, cy, 4, 4, 0, new Color32(240, 200, 60, 255)); }
            }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true, false) { name = "ReclaimFoliage", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels32(px, 0);
            // coverage-preserving mips
            var prev = px; int w = S; float cut = .5f; float cov0 = Coverage(prev, 1);
            for (int mip = 1; mip < tex.mipmapCount; mip++)
            {
                int nw = Mathf.Max(1, w / 2); var next = new Color32[nw * nw];
                for (int y = 0; y < nw; y++) for (int x = 0; x < nw; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { var c = prev[Mathf.Min(w - 1, y * 2 + j) * w + Mathf.Min(w - 1, x * 2 + i)]; if (c.a > 0) { r += c.r; g += c.g; b += c.b; n++; } a += c.a; }
                    if (n == 0) { next[y * nw + x] = new Color32(40, 60, 25, 0); continue; }
                    next[y * nw + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / 4));
                }
                // scale alpha so the share of texels above the cutoff matches mip 0
                float lo = .5f, hi = 4f;
                for (int it = 0; it < 12; it++) { float mid = (lo + hi) * .5f; if (Coverage(next, mid) < cov0) lo = mid; else hi = mid; }
                float sc = (lo + hi) * .5f;
                var outp = new Color32[next.Length]; for (int i = 0; i < next.Length; i++) { var c = next[i]; c.a = (byte)Mathf.Min(255, c.a * sc); outp[i] = c; }
                tex.SetPixels32(outp, mip); prev = next; w = nw;
            }
            tex.Apply(false, true);
            px = null; return tex;
        }
        static float Coverage(Color32[] p, float scale) { int n = 0; for (int i = 0; i < p.Length; i += 7) if (p[i].a * scale > 127) n++; return n / (float)((p.Length + 6) / 7); }
    }
}
