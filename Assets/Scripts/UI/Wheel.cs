using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The skill check as a spinning wheel instead of dice. The wheel is cut into your real odds: a lit arc in the skill's
    /// colour for success, a dark red arc for failure and a thin gold "jackpot" sliver for a natural twelve. It spins,
    /// clicks over the pegs, slows, creeps toward the line and lands. The odds are visible before it spins, which is the
    /// whole point: you always know what you are gambling.
    /// </summary>
    public class Wheel : MonoBehaviour
    {
        RawImage disc; Text label, verdict; Image needle; RectTransform spin; Texture2D tex; float flick;
        float pWin, pCrit;
        const int Px = 256;

        /// <summary>Chance a check passes: 2d6 + skill ≥ difficulty, a natural 12 always passes and a natural 2 always fails.</summary>
        public static float Odds(int sk, int diff, out float crit)
        {
            int win = 0; crit = 1 / 36f;
            for (int a = 1; a <= 6; a++) for (int b = 1; b <= 6; b++) { int s = a + b; if (s == 12 || (s != 2 && s + sk >= diff)) win++; }
            return win / 36f;
        }

        public static Wheel Make(Transform parent, Vector2 pos, float size, Roll res)
        {
            var rt = UI.Node(parent, "wheel", new Vector2(0, 1), pos, new Vector2(size + 340, size)); var w = rt.gameObject.AddComponent<Wheel>();
            w.pWin = Odds(res.sk, res.diff, out w.pCrit);
            var col = UI.Hex(D.SkillCol(res.skill));
            w.spin = UI.Node(rt, "spin", new Vector2(0, 1), new Vector2(size * .5f, -size * .5f), new Vector2(size, size), new Vector2(.5f, .5f));
            w.tex = Paint(w.pWin, w.pCrit, col);
            w.disc = UI.Raw(w.spin, w.tex, new Vector2(.5f, .5f), Vector2.zero, new Vector2(size, size), new Vector2(.5f, .5f));
            // the needle: a chevron pointing down into the rim at twelve o'clock
            w.needle = UI.Img(rt, UI.Paper, new Vector2(0, 1), new Vector2(size * .5f, 6), new Vector2(16, 22), new Vector2(.5f, 1));
            w.needle.sprite = Resources.Load<Sprite>("UIArt/chevron"); w.needle.rectTransform.localEulerAngles = new Vector3(0, 0, -90);
            UI.Txt(rt, res.skill, UI.PxB, 15, col, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(size + 18, -6), new Vector2(320, 20), null, .2f);
            string mod = res.sk == 0 ? "" : (res.sk > 0 ? $"  +{res.sk}" : $"  −{-res.sk}");
            w.label = UI.Txt(rt, $"{Mathf.RoundToInt(w.pWin * 100)}%{mod}  vs {res.diff}", UI.Num2, 26, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(size + 18, -26), new Vector2(320, 32));
            w.verdict = UI.Txt(rt, "", UI.PxB, 18, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(size + 18, -62), new Vector2(320, 24), null, .22f);
            return w;
        }

        static Texture2D Paint(float p, float crit, Color col)
        {
            var t = new Texture2D(Px, Px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[Px * Px]; float c = (Px - 1) * .5f;
            var fail = new Color(.55f, .04f, .05f); var ink = new Color(.03f, .035f, .045f); var gold = UI.Gold;
            float winA = (p - crit) * 360f, critA = crit * 360f;   // success arc, then the crit sliver, then failure
            for (int y = 0; y < Px; y++) for (int x = 0; x < Px; x++)
            {
                float dx = x - c, dy = y - c, r = Mathf.Sqrt(dx * dx + dy * dy) / c;
                float a = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360);   // 0 at twelve o'clock, clockwise
                Color o = Color.clear;
                if (r <= 1)
                {
                    bool rim = r > .9f, hub = r < .3f;
                    Color seg = a < winA ? col : a < winA + critA ? gold : fail;
                    float hatch = Mathf.Repeat((dx + dy) * .09f, 1) < .5f ? 1 : .78f;
                    o = hub ? ink : Color.Lerp(ink, seg, (a < winA + critA ? .85f : .55f) * hatch);
                    if (rim) o = Color.Lerp(ink, seg, .95f) * 1.1f;
                    // pegs every 15°, a hairline between segments
                    if (r > .86f && r < .9f && Mathf.Repeat(a, 15) < 1.2f) o = UI.Paper;
                    if (!hub && (Mathf.Abs(a - winA) < .7f || Mathf.Abs(a - winA - critA) < .7f || a < .7f)) o = UI.Paper;
                    if (r > .3f && r < .32f) o = UI.Paper;
                    o.a = Mathf.Clamp01((1 - r) * c * .9f + .0f);
                }
                px[y * Px + x] = o;
            }
            t.SetPixels32(px); t.Apply(); return t;
        }

        /// <summary>Spin to a landing that matches the result. crit = landed on the gold sliver.</summary>
        public IEnumerator Spin(Roll res)
        {
            bool crit = res.d1 + res.d2 == 12;
            float winA = (pWin - pCrit) * 360f, critA = pCrit * 360f;
            float land = crit ? winA + critA * .5f : res.win ? Random.Range(winA * .08f, winA * .92f) : Random.Range(winA + critA + (360 - winA - critA) * .08f, winA + critA + (360 - winA - critA) * .92f);
            // a near-miss creep: half the time the needle stops just past the edge of the other colour
            if (Random.value < .5f && !crit) land = res.win ? (Random.value < .5f ? winA * .04f + 2 : winA - 3) : winA + critA + 3;
            float total = 360 * 4 + land, T = 2.4f, t = 0, lastPeg = 0;
            while (t < T)
            {
                t += Time.unscaledDeltaTime; float k = Mathf.Clamp01(t / T); float e = 1 - Mathf.Pow(1 - k, 3.6f);
                float ang = total * e; spin.localEulerAngles = new Vector3(0, 0, ang);
                // the needle stays put at twelve o'clock; each peg only flicks it a few degrees and it settles back.
                // (Kept as a plain float: lerping euler angles read back as 0..360 sent it spinning round with the wheel.)
                if (Mathf.Floor(ang / 15) != lastPeg) { lastPeg = Mathf.Floor(ang / 15); Sfx.Play("tick", .22f, 1.1f + (1 - k) * .5f); flick = 14; }
                else flick = Mathf.Lerp(flick, 0, Time.unscaledDeltaTime * 18);
                needle.rectTransform.localRotation = Quaternion.Euler(0, 0, -90 + flick);
                if (Controls.Confirm && t > .3f) t = Mathf.Max(t, T * .92f);
                yield return null;
            }
            spin.localEulerAngles = new Vector3(0, 0, total); needle.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
            verdict.text = crit ? "<color=#f4e83a>JACKPOT</color>" : res.win ? "<color=#5ef4ff>SUCCESS</color>" : "<color=#ff5c50>FAILURE</color>";
            Sfx.Play(res.win ? "chime" : "hit", .6f);
            float pulse = 0; while (pulse < .35f) { pulse += Time.unscaledDeltaTime; transform.localScale = Vector3.one * (1 + .06f * Mathf.Sin(pulse / .35f * Mathf.PI)); yield return null; }
            transform.localScale = Vector3.one;
        }
        void OnDestroy() { if (tex) Destroy(tex); }
    }
}
