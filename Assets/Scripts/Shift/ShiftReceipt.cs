using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// THE SHIFT RECEIPT: the shareable card at the end of every night. A thermal-paper receipt (every job, every Red
    /// Light, the chemistry you found, the anomalies, "Passenger 4: no record"), a grade, tonight's Night Code so viewers
    /// can drive the same night, and the GPS trace of the whole night drawn as neon art. F12 saves the card as a PNG.
    /// </summary>
    public class ShiftReceipt : MonoBehaviour
    {
        bool done; Text savedTxt; float openT;
        static readonly Color PaperCol = new(.94f, .92f, .86f), InkCol = new(.10f, .09f, .11f), Navy = UI.Hex("0D1330");
        static readonly Color[] TraceCols = { UI.Hex("F2A65A"), UI.Hex("2BB3A6"), UI.Hex("E8467C"), UI.Hex("c6b5df"), UI.Hex("FFC857") };

        public static IEnumerator Show(string kind, RunState S)
        {
            var sh = Shift.I; if (sh == null || Capture.Requested(out _)) yield break;
            sh.log.outcome = kind;
            var layer = ShiftUI.Layer("ShiftReceipt", new Color(.01f, .015f, .03f, .94f));
            var r = layer.gameObject.AddComponent<ShiftReceipt>(); r.Build(layer, sh, S, kind);
            var g = layer.gameObject.AddComponent<CanvasGroup>(); yield return ShiftUI.Fade(g, 0, 1, .5f);
            while (!r.done) yield return null;
            yield return ShiftUI.Fade(g, 1, 0, .35f);
            Destroy(layer.gameObject);
        }

        public static (string letter, string line) Grade(ShiftLog log, RunState S, string kind)
        {
            int jobs = log.jobs.FindAll(j => !j.phantom).Count; float stars = 0; foreach (var j in log.jobs) if (!j.phantom) stars += j.stars;
            float avgStars = jobs > 0 ? stars / jobs : 0;
            float score = S.total / 260f / Mathf.Max(1, S.di + 1) * 40      // earnings against the night's quotas
                        + avgStars * 6 + log.redLightsClean * 4 - log.blackouts * 6 + (kind == "dawn" ? 25 : kind == "bloom" ? -5 : kind == "wreck" ? -10 : 0);
            string L = score >= 95 ? "S" : score >= 80 ? "A" : score >= 65 ? "B" : score >= 50 ? "C" : score >= 35 ? "D" : "F";
            string mod = L != "S" && L != "F" ? (score % 15 > 10 ? "+" : score % 15 < 4 ? "−" : "") : "";
            string line = L switch { "S" => "The city will talk about this night.", "A" => "Moss is going to frame this one.", "B" => "A good night's work.", "C" => "Rent's paid. Mostly.", "D" => "You've had better nights. You've also had worse.", _ => "Go home. Sleep. Try again." };
            return (L + mod, line);
        }

        void Build(RectTransform layer, Shift sh, RunState S, string kind)
        {
            var log = sh.log;
            // ---- the receipt
            var paper = UI.Img(layer, PaperCol, new Vector2(.5f, .5f), new Vector2(-330, 0), new Vector2(600, 1010)); paper.raycastTarget = false;
            var p = paper.rectTransform; float y = -34;
            Text Line(string s, int size = 17, TextAnchor a = TextAnchor.UpperLeft, Font f = null, float h = 24, float track = .02f)
            {
                var t = UI.Txt(p, s, f ?? UI.Mono, size, InkCol, a, new Vector2(.5f, 1), new Vector2(0, y), new Vector2(536, h), new Vector2(.5f, 1), track); y -= h; return t;
            }
            void Rule() { Line(new string('-', 52), 14, TextAnchor.UpperCenter, null, 18); }
            Line("NIGHT SHIFT", 34, TextAnchor.UpperCenter, UI.Disp, 44, .04f);
            Line("VESPER NIGHT DESK  ·  SHIFT RECEIPT", 14, TextAnchor.UpperCenter, UI.Px, 22, .2f);
            Line($"{NightCode.Date}   00:00 – 05:00", 15, TextAnchor.UpperCenter);
            Line($"NIGHT CODE {log.code}{(sh.daily ? "  (TONIGHT'S NIGHT)" : "")}", 16, TextAnchor.UpperCenter, UI.Px, 24, .14f);
            Line($"PLATE  {log.plate}", 15, TextAnchor.UpperCenter);
            Rule();
            Line(" #  PASSENGER            JOB              FARE", 14, TextAnchor.UpperLeft, null, 20);
            int shown = 0;
            foreach (var j in log.jobs)
            {
                if (shown++ >= 11) { Line($"    … and {log.jobs.Count - 11} more", 15); break; }
                string trait = j.special == "onemore" ? "ONE MORE FARE" : Pax.TraitName(j.trait ?? "").ToUpperInvariant();
                if (trait.Length > 15) trait = trait.Substring(0, 15);
                string name = (j.name ?? "").ToUpperInvariant(); if (name.Length > 18) name = name.Substring(0, 18);
                string pay = j.phantom ? "NO RECORD" : "¢" + j.pay;
                Line($"{j.no,2}  {name,-18}   {trait,-15}  {pay,9}", 15, TextAnchor.UpperLeft, null, 21);
            }
            if (log.jobs.Count == 0) Line("    no fares tonight", 15);
            Rule();
            Line($"RED LIGHTS {log.redLights}  ·  CLEAN {log.redLightsClean}  ·  MAX HEAT {log.maxHeat}", 15, TextAnchor.UpperCenter);
            if (log.chemistry.Count > 0) Line($"CHEMISTRY  {string.Join(" · ", log.chemistry)}", 13, TextAnchor.UpperCenter, null, log.chemistry.Count > 2 ? 40 : 22);
            Line($"LEDGER  {Chemistry.Known} / {Chemistry.Rules.Count} REACTIONS KNOWN", 13, TextAnchor.UpperCenter, null, 20);
            foreach (var n in log.notes) Line(n.ToUpperInvariant(), 14, TextAnchor.UpperCenter, null, 20);
            Rule();
            Line($"TOTAL  ¢{S.total}", 30, TextAnchor.UpperCenter, UI.Num, 42);
            var (letter, gradeLine) = Grade(log, S, kind);
            Line("GRADE", 13, TextAnchor.UpperCenter, UI.Px, 18, .3f);
            Line(letter, 74, TextAnchor.UpperCenter, UI.Disp, 82);
            Line(gradeLine, 15, TextAnchor.UpperCenter, UI.Body, 24);
            string outcome = kind switch { "dawn" => "HOME BEFORE THE DAWN WAVE", "bloom" => "CLAIMED BY THE DAWN WAVE", "wreck" => "WRECKED", "quit" => "SHIFT ABANDONED", _ => kind.ToUpperInvariant() };
            Line(outcome, 16, TextAnchor.UpperCenter, UI.Px, 26, .16f);
            if (sh.ridersSeen > 0 || log.jobs.Exists(j => j.phantom)) Line("WHO'S DRIVING?", 14, TextAnchor.UpperCenter, UI.Px, 22, .4f);
            // torn edges
            for (int i = 0; i < 30; i++) { UI.Img(p, new Color(.01f, .015f, .03f, 1), new Vector2(0, 0), new Vector2(i * 20 + 10, -6), new Vector2(14, 14)).rectTransform.localRotation = Quaternion.Euler(0, 0, 45); }

            // ---- the night from above
            var art = Trace(log, 720);
            var frame = Screens.Console(layer, "GPS trace", new Vector2(.5f, .5f), new Vector2(330, 60), new Vector2(760, 800), UI.Amber, new Vector2(.5f, .5f));
            UI.Lbl(frame, "Your night, from above", new Vector2(0, 1), new Vector2(24, -20), new Vector2(500, 20), UI.Amber, TextAnchor.UpperLeft, 13, null, .2f);
            UI.Raw(frame, art, new Vector2(.5f, 1), new Vector2(0, -56), new Vector2(720, 720), new Vector2(.5f, 1)).raycastTarget = false;
            float lx = 24;
            for (int i = 0; i < log.districts.Count; i++)
            {
                var c = TraceCols[i % TraceCols.Length];
                var t = UI.Txt(frame, $"<color={ShiftUI.Hex(c)}>■</color> {log.districts[i].ToUpperInvariant()}", UI.Px, 11, UI.Paper, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(lx, -26), new Vector2(240, 18), new Vector2(0, 0), .1f);
                lx += Mathf.Min(240, t.preferredWidth + 26);
            }
            savedTxt = UI.Txt(layer, "", UI.Mono, 14, UI.Dim, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-60, 70), new Vector2(1100, 22), new Vector2(1, 0));
            UI.Txt(layer, "F12  save this card      ENTER  continue", UI.Px, 14, UI.Paper, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-60, 36), new Vector2(900, 22), new Vector2(1, 0), .16f);
            Sfx.Play("coin", .8f, .9f);
        }

        /// <summary>Every district's route as neon light on Ink Navy, each in its own colour, normalised and overlaid.</summary>
        static Texture2D Trace(ShiftLog log, int N)
        {
            var acc = new Color[N * N];
            for (int d = 0; d < log.traces.Count; d++)
            {
                var tr = log.traces[d]; if (tr.Count < 2) continue;
                Vector2 mn = tr[0], mx = tr[0]; foreach (var q in tr) { mn = Vector2.Min(mn, q); mx = Vector2.Max(mx, q); }
                float span = Mathf.Max(mx.x - mn.x, mx.y - mn.y, 40); var c = TraceCols[d % TraceCols.Length];
                Vector2 P(Vector2 q) => new((q.x - mn.x - (mx.x - mn.x) * .5f) / span * (N * .82f) + N * .5f, (q.y - mn.y - (mx.y - mn.y) * .5f) / span * (N * .82f) + N * .5f);
                for (int i = 1; i < tr.Count; i++)
                {
                    var a = P(tr[i - 1]); var b = P(tr[i]); float L = Vector2.Distance(a, b); int steps = Mathf.Max(1, Mathf.CeilToInt(L));
                    for (int s = 0; s <= steps; s++)
                    {
                        var q = Vector2.Lerp(a, b, s / (float)steps); int x0 = (int)q.x, y0 = (int)q.y;
                        for (int oy = -4; oy <= 4; oy++) for (int ox = -4; ox <= 4; ox++)
                        {
                            int x = x0 + ox, y = y0 + oy; if (x < 0 || y < 0 || x >= N || y >= N) continue;
                            float r2 = ox * ox + oy * oy; float k = r2 <= 1.5f ? .55f : Mathf.Exp(-r2 / 6f) * .05f;
                            acc[y * N + x] += c * k;
                        }
                    }
                }
                // where the district started and ended
                foreach (var (q, size) in new[] { (P(tr[0]), 5), (P(tr[^1]), 7) })
                    for (int oy = -size; oy <= size; oy++) for (int ox = -size; ox <= size; ox++)
                    { int x = (int)q.x + ox, y = (int)q.y + oy; if (x >= 0 && y >= 0 && x < N && y < N && ox * ox + oy * oy <= size * size) acc[y * N + x] += c * .8f; }
            }
            var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                var a = acc[y * N + x]; var bg = Navy * (1 - .25f * Mathf.Abs((float)y / N - .5f));
                if ((x % 48 == 0) || (y % 48 == 0)) bg += new Color(.035f, .045f, .07f);   // the grid of the city
                var c = bg + new Color(1 - Mathf.Exp(-a.r * 2.2f), 1 - Mathf.Exp(-a.g * 2.2f), 1 - Mathf.Exp(-a.b * 2.2f));
                float bayer = (((x & 1) * 2 + (y & 1) * 3) & 3) / 4f - .375f;
                c.r = Mathf.Round(c.r * 24 + bayer) / 24; c.g = Mathf.Round(c.g * 24 + bayer) / 24; c.b = Mathf.Round(c.b * 24 + bayer) / 24; c.a = 1;
                px[y * N + x] = c;
            }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; t.SetPixels(px); t.Apply(); return t;
        }

        void Update()
        {
            openT += Time.unscaledDeltaTime; if (openT < .8f) return;
            if (Input.GetKeyDown(KeyCode.F12))
            {
                try
                {
                    var dir = System.IO.Path.Combine(Application.persistentDataPath, "Receipts"); System.IO.Directory.CreateDirectory(dir);
                    var file = System.IO.Path.Combine(dir, $"NightShift_{System.DateTime.Now:yyyyMMdd_HHmmss}_{Shift.I?.code}.png");
                    ScreenCapture.CaptureScreenshot(file); savedTxt.text = "Saved  " + file; Sfx.Play("chime", .6f, 1.3f);
                }
                catch (System.Exception e) { savedTxt.text = "Couldn't save: " + e.Message; }
            }
            if (Controls.Confirm || Input.GetMouseButtonDown(0)) done = true;
        }
    }
}
