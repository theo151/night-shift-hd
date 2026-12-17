using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The dashboard as the inner monologue: four instruments (ENGINE, NAV, RADIO, SHADOW) that light in a voice's colour
    /// when it speaks, tonight's plate, the COMPOSURE track, the FATIGUE gauge, and the three warning lights nobody can
    /// explain: amber (check engine), red (brake), blue (high beam).
    /// </summary>
    public class DashCluster : MonoBehaviour
    {
        public static DashCluster I;
        class Tile { public Image glow, frame; public Text name, who; public Image[] seg; public float lit; public Color col; }
        readonly Tile[] tiles = new Tile[4]; readonly Image[] pips = new Image[Shift.ComposureMax]; readonly Image[] warn = new Image[3];
        Image plateChip; Text plateName, compLbl; RectTransform fatigueFill; CanvasGroup g; float t;
        public static readonly Color[] WarnCol = { UI.Hex("ffb000"), UI.Hex("ff2a3a"), UI.Hex("3f7bff") };

        public static DashCluster Create(RectTransform hudRoot)
        {
            var rt = UI.Node(hudRoot, "Dash parliament", new Vector2(.5f, 0), new Vector2(-31, 30), new Vector2(718, 60), new Vector2(.5f, 0));
            I = rt.gameObject.AddComponent<DashCluster>(); I.Build(rt); return I;
        }

        static Image Pic(Transform p, string sprite, Vector2 pos, Vector2 size, Color col, Image.Type type = Image.Type.Sliced)
        {
            var i = UI.Img(p, col, new Vector2(0, 1), pos, size); i.sprite = Resources.Load<Sprite>("UIArt/" + sprite); i.type = type; return i;
        }
        void Build(RectTransform rt)
        {
            // Neon Edge: a yellow plate tag with the composure pips, four slanted instrument tiles that light in the voice's
            // colour, the fatigue cells and the three warning lights
            g = rt.gameObject.AddComponent<CanvasGroup>(); g.blocksRaycasts = false; g.interactable = false; g.alpha = 0;
            rt.sizeDelta = new Vector2(718, 60);
            plateChip = Pic(rt, "tag_hatch", new Vector2(0, -6), new Vector2(168, 40), UI.Gold);
            plateName = UI.Txt(rt, "", UI.PxB, 13, UI.Ink, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(10, -9), new Vector2(150, 16), null, .14f);
            compLbl = UI.Txt(rt, "", UI.PxB, 9, UI.Ink, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(10, -26), new Vector2(10, 10), null, .2f); compLbl.enabled = false;
            for (int i = 0; i < pips.Length; i++) { pips[i] = Pic(rt, "diamond", new Vector2(12 + i * 15, -28), new Vector2(10, 10), UI.Ink, Image.Type.Simple); }
            UI.Txt(rt, "FATIGUE", UI.PxB, 10, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, -50), new Vector2(70, 14), null, .2f);
            UI.Bar(rt, new Vector2(0, 1), new Vector2(64, -56), new Vector2(96, 3), "c", out fatigueFill);
            for (int i = 0; i < 4; i++)
            {
                var x = 186 + i * 118; var tl = new Tile();
                tl.frame = Pic(rt, "hud_inst", new Vector2(x, -6), new Vector2(110, 40), new Color(1f, .36f, .31f, .6f));
                tl.glow = Pic(rt, "hud_inst_lit", new Vector2(x, -6), new Vector2(110, 40), new Color(1, 1, 1, 0));
                tl.name = UI.Txt(rt, Parliament.Instruments[i], UI.PxB, 11, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(x + 12, -9), new Vector2(96, 14), null, .2f);
                tl.seg = new Image[9];
                for (int s2 = 0; s2 < tl.seg.Length; s2++) tl.seg[s2] = UI.Img(rt, UI.Faint, new Vector2(0, 1), new Vector2(x + 10 + s2 * 9, -42 + (4 + s2)), new Vector2(6, 4 + s2), new Vector2(0, 0));
                tl.who = UI.Txt(rt, "", UI.PxB, 10, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(x + 12, -48), new Vector2(100, 14), null, .14f);
                tiles[i] = tl;
            }
            var wp = new[] { new Vector2(664, -10), new Vector2(688, -10), new Vector2(676, -30) };
            for (int i = 0; i < 3; i++) warn[i] = Pic(rt, "diamond", wp[i], new Vector2(16, 16), new Color(1, 1, 1, .08f), Image.Type.Simple);
            UI.Txt(rt, "LIGHTS", UI.PxB, 9, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(660, -50), new Vector2(60, 12), null, .2f);
        }

        public void SetPlate(Plate p)
        {
            if (p == null) return; var c = UI.Hex(p.col.TrimStart('#'));
            plateChip.color = c; plateName.text = p.name.ToUpperInvariant();
        }

        /// <summary>A voice is talking: light its instrument (the cab lights all four).</summary>
        public void Speak(string who)
        {
            int inst = Parliament.Instrument(who); if (inst == -1) return;
            var col = UI.Hex(Parliament.DisplayCol(who).TrimStart('#'));
            for (int i = 0; i < 4; i++)
            {
                if (inst != -2 && i != inst) continue;
                tiles[i].lit = 3.2f; tiles[i].col = col; tiles[i].who.text = inst == -2 ? "DOLORES" : Parliament.DisplayName(who); tiles[i].who.color = col;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; t += dt; var sh = Shift.I;
            g.alpha = Mathf.MoveTowards(g.alpha, sh != null ? 1 : 0, dt * 3);
            if (sh == null) return;
            for (int i = 0; i < 4; i++)
            {
                var tl = tiles[i]; tl.lit = Mathf.Max(0, tl.lit - dt); float k = Mathf.Clamp01(tl.lit / 1.2f);
                tl.glow.color = new Color(tl.col.r, tl.col.g, tl.col.b, .9f * k);
                tl.name.color = Color.Lerp(UI.Dim, tl.col, k);
                tl.who.color = new Color(tl.who.color.r, tl.who.color.g, tl.who.color.b, k);
                for (int s = 0; s < tl.seg.Length; s++)
                {
                    float level = k > 0 ? (.5f + .5f * Mathf.Sin(t * 13 + s * .8f + i)) * k * tl.seg.Length : 0;
                    tl.seg[s].color = s < level ? tl.col : UI.Faint;
                }
            }
            for (int i = 0; i < pips.Length; i++) pips[i].color = i < sh.composure ? (sh.composure <= 2 ? UI.Red : UI.Ink) : new Color(0, 0, 0, .25f);
            compLbl.color = sh.composure <= 2 ? UI.Hex("E8467C") : UI.Dim;
            UI.SetBar(fatigueFill, sh.fatigue);
            for (int i = 0; i < 3; i++) { float a = NightRiders.Warn[i]; var c = WarnCol[i]; warn[i].color = a > .02f ? new Color(c.r, c.g, c.b, .25f + .75f * a) : new Color(1, 1, 1, .08f); }
        }
    }
}
