using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>Colour helpers for the painted portraits (sRGB hex).</summary>
    public static class C
    {
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        public static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        public static Color ToS(Color c) => c;
    }

    /// <summary>
    /// 40×40 portraits in a manga-meets-Hotline-Miami style: a diagonal two-tone backdrop with halftone, a hard-shaded face
    /// with big inked eyes and a highlight, sculpted hair, animal masks, props, a 1-px ink outline and a coloured rim light.
    /// </summary>
    public static class Painter
    {
        const int S = 40;
        static Color32[] px; static Color32 BG0, BG1;
        static Color32 C32(string h, float k = 1) { var c = C.ToS(C.Mul(C.Hex(h), k)); return new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), 255); }
        static void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < S && y < S) px[y * S + x] = c; }
        static void F(int x, int y, int w, int h, Color32 c) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) P(x + i, y + j, c); }
        static void Ell(int cx, int cy, int rx, int ry, Color32 c) { for (int y = -ry; y <= ry; y++) for (int x = -rx; x <= rx; x++) if (x * x / (float)(rx * rx + .01f) + y * y / (float)(ry * ry + .01f) <= 1) P(cx + x, cy + y, c); }
        static bool IsBg(Color32 c) => c.Equals(BG0) || c.Equals(BG1);

        static readonly string[] Masks = { "", "", "", "rabbit", "tiger", "owl", "horse", "pig", "", "" };
        static readonly string[] Hairs = { "spiky", "bob", "long", "slick", "mohawk", "bun", "dreads", "buzz" };
        static readonly string[] Props = { "", "shades", "cig", "scar", "earring", "visor", "", "headset" };
        static readonly string[] Skins = { "f2d0b0", "e8c0a0", "c89870", "a87050", "7a4a30", "f0d8c8", "d8b090" };
        static readonly string[] HairCols = { "1a1418", "3a2418", "c8c8d0", "ff6ab0", "3ad6ff", "e83a3a", "ffd36a", "5a3a8a", "e8e8f0", "2a6a5a" };
        static readonly string[] Tops = { "3a3a48", "8a3ac8", "c8302a", "2ab6c8", "5a6a3a", "e8e4dc", "1a1a22", "6a4aa8", "c87a2a" };
        /// <summary>A random passenger face, deterministic per seed.</summary>
        public static FaceSpec Random(int seed)
        {
            var r = new Rng(seed);
            string[] bgs = { "2a1e44", "3a1a2a", "1a2a3a", "2a2a1a", "3a1a3a", "1a3a3a" };
            return new FaceSpec { skin = r.Pick(Skins), hair = r.Pick(HairCols), top = r.Pick(Tops), accent = r.Pick(new[] { "ff4fa0", "3ad6ff", "ffd36a", "5affb0", "c84cff" }), bg = r.Pick(bgs),
                iris = r.Pick(new[] { "3ad6ff", "ff4fa0", "5affb0", "ffd36a", "2a2a2a" }), hairStyle = r.Pick(Hairs), mask = r.Pick(Masks), props = r.Pick(Props), brow = r.I(-1, 2), mouth = r.Pick(new[] { "smirk", "flat", "grin", "open" }) };
        }
        static readonly Dictionary<int, Texture2D> faces = new();
        public static Texture2D Face(int seed) => faces.TryGetValue(seed, out var t) ? t : faces[seed] = Paint(Random(seed), seed);

        public static Texture2D Paint(FaceSpec f, int seed)
        {
            px = new Color32[S * S]; var r = new Rng(seed);
            BG0 = C32(f.bg); BG1 = C32(f.bg, .62f);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                bool split = x + y * .6f > 30; bool dot = split && ((x % 3 == 0 && y % 3 == 0) && y > 20);
                px[y * S + x] = split ? (dot ? BG0 : BG1) : BG0;
            }
            Color32 ink = new(14, 10, 22, 255), white = new(250, 246, 255, 255);
            var skin = C32(f.skin); var skinD = C32(f.skin, .7f); var skinL = C32(f.skin, 1.15f);
            var hair = C32(f.hair); var hairD = C32(f.hair, .6f); var hairL = C32(f.hair, 1.5f);
            var top = C32(f.top); var topD = C32(f.top, .6f); var acc = C32(f.accent);
            // shoulders and jacket with a collar
            for (int y = 0; y < 10; y++) { int w = 15 + y / 3; F(20 - w, y, w * 2, 1, top); }
            F(5, 0, 4, 9, topD); F(31, 0, 4, 9, topD);
            for (int y = 0; y < 9; y++) { P(16 + y / 3, y, acc); P(23 - y / 3, y, acc); }
            F(18, 0, 4, 6, C32(f.top, .35f));
            // neck
            F(17, 8, 6, 5, skinD);
            bool masked = f.mask != "" && f.mask != "monitor";
            if (f.mask == "monitor")
            {
                F(9, 12, 22, 20, new Color32(30, 30, 40, 255)); F(11, 14, 18, 16, new Color32(8, 8, 14, 255));
                var y8 = new Color32(255, 214, 80, 255);
                F(14, 23, 2, 3, y8); F(24, 23, 2, 3, y8);
                for (int x = 13; x <= 26; x++) { int yy = 18 - (int)(Mathf.Sin((x - 13) / 13f * Mathf.PI) * 3); P(x, yy, y8); }
                F(19, 32, 2, 4, new Color32(60, 60, 70, 255)); P(20, 36, new Color32(255, 60, 90, 255));
            }
            else if (!masked)
            {
                // face: jaw profile, hard shadow on the left, highlight on the right cheek
                for (int y = 12; y <= 31; y++)
                {
                    int half = y < 14 ? 3 + (y - 12) * 2 : y < 18 ? 7 + (y - 14) / 2 : y < 28 ? 9 : 9 - (y - 28);
                    F(20 - half, y, half * 2, 1, skin);
                    P(20 - half, y, skinD); P(20 - half + 1, y, skinD);
                }
                F(13, 12, 3, 4, skinD);
                P(26, 19, skinL); P(27, 20, skinL);
                // eyes: heavy upper lash, iris, highlight
                var iris = C32(f.iris);
                foreach (int ex in new[] { 14, 22 })
                {
                    F(ex - 1, 24, 6, 1, ink); F(ex, 22, 4, 2, white); F(ex + 1, 22, 2, 2, iris); P(ex + 2, 23, white); F(ex + 1, 21, 2, 1, ink);
                    if (ex == 14) P(ex - 2, 25, ink); else P(ex + 5, 25, ink);
                }
                // brows
                for (int k = 0; k < 4; k++) { P(14 + k, 26 + (f.brow == 1 ? (k > 1 ? -1 : 0) : f.brow == -1 ? (k < 2 ? -1 : 0) : 0), hairD); P(25 - k, 26 + (f.brow == 1 ? (k > 1 ? -1 : 0) : f.brow == -1 ? (k < 2 ? -1 : 0) : 0), hairD); }
                P(20, 20, skinD); P(21, 19, skinD);   // nose
                var lip = new Color32(150, 60, 80, 255);
                switch (f.mouth)
                {
                    case "grin": F(17, 16, 7, 2, white); F(17, 15, 7, 1, lip); if (f.props.Contains("gold")) P(19, 16, new Color32(255, 210, 60, 255)); break;
                    case "open": F(18, 15, 4, 2, ink); F(19, 15, 2, 1, lip); break;
                    case "flat": F(17, 16, 6, 1, lip); break;
                    default: F(17, 16, 5, 1, lip); P(22, 17, lip); P(23, 17, lip); break;
                }
            }
            // hair
            bool longSides = f.hairStyle == "long" || f.hairStyle == "bob" || f.hairStyle == "dreads";
            if ((!masked && f.mask != "monitor") || f.mask == "rabbit") switch (f.hairStyle)
            {
                case "spiky": F(10, 27, 20, 5, hair); for (int k = 0; k < 6; k++) { int bx = 9 + k * 4; for (int y = 0; y < 5 + k % 2 * 2; y++) F(bx + y / 3, 32 + y, Mathf.Max(1, 4 - y / 2), 1, hair); } for (int k = 0; k < 4; k++) F(13 + k * 4, 24 + k % 2, 2, 4, hair); break;
                case "bob": Ell(20, 29, 12, 8, hair); F(8, 16, 4, 14, hair); F(28, 16, 4, 14, hair); F(12, 25, 16, 3, hair); break;
                case "long": Ell(20, 30, 11, 7, hair); F(8, 4, 4, 26, hair); F(28, 4, 4, 26, hair); F(13, 26, 14, 2, hair); break;
                case "slick": Ell(20, 30, 11, 5, hair); F(10, 27, 20, 3, hair); for (int x = 12; x < 28; x += 3) P(x, 31, hairL); break;
                case "mohawk": F(17, 28, 6, 10, hair); F(12, 27, 16, 2, hairD); break;
                case "bun": Ell(20, 30, 11, 5, hair); Ell(20, 36, 4, 3, hair); F(16, 36, 8, 1, C32("c83a3a")); break;
                case "dreads": Ell(20, 30, 12, 6, hair); for (int k = 0; k < 7; k++) F(8 + k * (k < 3 ? 2 : 0) + (k >= 3 ? 20 + (k - 3) * 2 : 0), 10 + k % 2 * 3, 2, 20, k % 2 == 0 ? hair : hairD); break;
                default: Ell(20, 29, 10, 4, hairD); break;
            }
            if (!longSides && !masked) { P(10, 26, hair); P(29, 26, hair); }
            // animal masks (full head)
            switch (f.mask)
            {
                case "rabbit":
                    { var w = new Color32(240, 236, 244, 255); var wd = new Color32(200, 192, 212, 255); var pink = new Color32(255, 140, 180, 255);
                      Ell(20, 21, 10, 11, w); F(12, 30, 4, 9, w); F(24, 30, 4, 9, w); F(13, 31, 2, 7, pink); F(25, 31, 2, 7, pink); F(10, 12, 3, 10, wd);
                      Ell(16, 23, 2, 2, ink); Ell(24, 23, 2, 2, ink); P(16, 24, new Color32(255, 80, 120, 255)); F(19, 18, 3, 2, pink); F(18, 14, 5, 1, ink); P(20, 15, ink); break; }
                case "tiger":
                    { var o = new Color32(255, 150, 40, 255); var od = new Color32(200, 100, 20, 255); var w = new Color32(250, 240, 220, 255);
                      Ell(20, 22, 11, 11, o); Ell(12, 32, 3, 3, o); Ell(28, 32, 3, 3, o); Ell(20, 16, 6, 4, w); F(11, 12, 4, 12, od);
                      for (int k = 0; k < 3; k++) { F(10, 26 - k * 4, 4, 1, ink); F(26, 26 - k * 4, 4, 1, ink); } F(19, 29, 2, 4, ink);
                      F(14, 22, 4, 2, new Color32(255, 240, 80, 255)); F(22, 22, 4, 2, new Color32(255, 240, 80, 255)); P(15, 22, ink); P(23, 22, ink); F(19, 18, 3, 2, new Color32(220, 80, 100, 255)); break; }
                case "owl":
                    { var b = new Color32(120, 84, 60, 255); var bd = new Color32(90, 60, 44, 255); var y = new Color32(255, 220, 60, 255);
                      Ell(20, 22, 12, 11, b); F(9, 31, 4, 4, b); F(27, 31, 4, 4, b); Ell(15, 23, 4, 4, white); Ell(25, 23, 4, 4, white); Ell(15, 23, 2, 2, y); Ell(25, 23, 2, 2, y); P(15, 23, ink); P(25, 23, ink);
                      F(19, 16, 2, 4, new Color32(255, 170, 40, 255)); for (int k = 0; k < 5; k++) P(12 + k * 4, 13, bd); break; }
                case "horse":
                    { var b = new Color32(140, 90, 60, 255); Ell(20, 20, 8, 13, b); F(17, 8, 6, 5, new Color32(110, 70, 50, 255)); F(14, 30, 12, 6, hair); Ell(15, 24, 1, 1, ink); Ell(25, 24, 1, 1, ink); F(18, 10, 1, 2, ink); F(22, 10, 1, 2, ink); break; }
                case "pig":
                    { var p = new Color32(255, 170, 190, 255); Ell(20, 21, 11, 11, p); Ell(20, 17, 4, 3, new Color32(240, 130, 160, 255)); P(19, 17, ink); P(21, 17, ink); Ell(15, 24, 1, 1, ink); Ell(25, 24, 1, 1, ink); F(10, 30, 4, 4, p); F(26, 30, 4, 4, p); break; }
            }
            // props
            if (f.props.Contains("welder")) { F(10, 28, 20, 4, new Color32(60, 64, 72, 255)); F(13, 29, 14, 2, new Color32(40, 200, 220, 255)); P(14, 30, white); F(9, 27, 22, 1, ink); }
            if (f.props.Contains("shades")) { Ell(16, 23, 3, 2, ink); Ell(24, 23, 3, 2, ink); F(19, 23, 2, 1, ink); P(15, 24, new Color32(200, 160, 255, 255)); P(23, 24, new Color32(200, 160, 255, 255)); }
            if (f.props.Contains("visor")) { F(11, 22, 18, 3, acc); F(11, 24, 18, 1, ink); }
            if (f.props.Contains("eyepatch")) { Ell(16, 23, 3, 2, ink); for (int x = 10; x < 30; x++) P(x, 26 + (x < 16 ? (16 - x) / 3 : 0), ink); }
            if (f.props.Contains("scar")) { for (int k = 0; k < 6; k++) P(23 + k / 2, 27 - k, new Color32(230, 90, 110, 255)); }
            if (f.props.Contains("earring")) { P(10, 18, acc); P(10, 17, acc); }
            if (f.props.Contains("headset")) { F(8, 18, 3, 7, ink); F(8, 31, 24, 1, ink); F(9, 15, 5, 1, ink); P(14, 15, acc); }
            if (f.props.Contains("cig") && !masked) { F(22, 15, 5, 1, white); P(27, 15, new Color32(255, 110, 40, 255)); P(28, 17, new Color32(200, 200, 210, 255)); P(29, 19, new Color32(170, 170, 190, 255)); P(28, 21, new Color32(150, 150, 170, 255)); }
            // ink outline + rim light on the right edge
            var copy = (Color32[])px.Clone();
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                if (!IsBg(copy[y * S + x])) continue;
                bool near = false;
                for (int k = 0; k < 4; k++) { int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0); if (nx < 0 || ny < 0 || nx >= S || ny >= S) continue; if (!IsBg(copy[ny * S + nx])) near = true; }
                if (near) px[y * S + x] = ink;
            }
            for (int y = 1; y < S; y++) for (int x = S - 2; x > 0; x--)
                if (!IsBg(copy[y * S + x]) && IsBg(copy[y * S + x + 1])) { px[y * S + x] = acc; break; }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply(); return t;
        }
    }

}
