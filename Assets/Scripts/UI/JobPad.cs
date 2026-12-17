using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The dispatch pad clipped to the dash: tonight's open jobs as a list you can pick from while you drive. Tab or
    /// d-pad right opens it; up/down to browse; Enter or X / Square to accept. An accepted job becomes your route
    /// (gold line on the map, beacon on the street). In cockpit view it sits low and centred like a real tablet on
    /// the dash; in the chase view it slides in on the right.
    /// </summary>
    public class JobPad : MonoBehaviour
    {
        public static JobPad I;
        RectTransform root, panel, list; Text header, footer; readonly List<(Image back, Text title, Text sub, Text dist)> rows = new();
        bool open; int sel; float slide;
        const int Max = 5;

        public static void Ensure()
        {
            if (I) return;
            var cgo = new GameObject("Job pad", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); DontDestroyOnLoad(cgo);
            var c = cgo.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 9;
            var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1;
            I = cgo.AddComponent<JobPad>(); I.root = (RectTransform)cgo.transform; I.Build();
        }

        void Build()
        {
            panel = UI.Node(root, "Pad", new Vector2(1, .5f), new Vector2(-40, 40), new Vector2(560, 420), new Vector2(1, .5f));
            var bg = UI.Img(panel, Color.white, new Vector2(0, 1), Vector2.zero, new Vector2(560, 420), new Vector2(0, 1));
            bg.sprite = Resources.Load<Sprite>("UIArt/dlg_device"); bg.type = Image.Type.Simple;
            UI.Fui(panel, "Frame09", new Color(UI.Cyan.r, UI.Cyan.g, UI.Cyan.b, .55f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(590, 350), null);
            UI.Fui(panel, "Graph05", new Color(UI.Amber.r, UI.Amber.g, UI.Amber.b, .4f), new Vector2(1, 0), new Vector2(-24, 22), new Vector2(150, 72), new Vector2(1, 0));
            UI.Img(panel, UI.Amber, new Vector2(0, 1), new Vector2(22, -22), new Vector2(6, 26), new Vector2(0, 1));
            header = UI.Txt(panel, "DISPATCH  //  OPEN JOBS", UI.PxB, 17, UI.Amber, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(38, -22), new Vector2(480, 26), new Vector2(0, 1), .2f);
            list = UI.Node(panel, "Rows", new Vector2(0, 1), new Vector2(22, -62), new Vector2(516, 300), new Vector2(0, 1));
            for (int i = 0; i < Max; i++)
            {
                var back = UI.Img(list, new Color(1, 1, 1, .05f), new Vector2(0, 1), new Vector2(0, -i * 60), new Vector2(516, 54), new Vector2(0, 1));
                back.sprite = Resources.Load<Sprite>("UIArt/choice_row"); back.type = Image.Type.Sliced;
                var t = UI.Txt(back.transform, "", UI.BodyB, 19, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(16, -6), new Vector2(380, 24), new Vector2(0, 1));
                var s = UI.Txt(back.transform, "", UI.Body, 14, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(16, -30), new Vector2(380, 20), new Vector2(0, 1));
                var d = UI.Txt(back.transform, "", UI.Num2, 24, UI.Cyan, TextAnchor.MiddleRight, new Vector2(1, .5f), new Vector2(-14, 0), new Vector2(120, 40), new Vector2(1, .5f));
                rows.Add((back, t, s, d));
            }
            footer = UI.Txt(panel, "", UI.Px, 13, UI.Dim, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(38, 22), new Vector2(480, 20), new Vector2(0, 0), .14f);
            panel.gameObject.SetActive(false);
        }

        void Update()
        {
            var R = Run.I; bool can = R != null && R.driving && Game.I.state == Game.State.Drive && R.fares.active == null && R.heat.hail == null;
            bool toggle = Input.GetKeyDown(KeyCode.Tab) || Controls.Choice == 2 && (R == null || R.heat.hail == null);
            if (toggle && can) { open = !open; Sfx.Play("tick", .4f, open ? 1.3f : .9f); }
            if (!can) open = false;
            slide = Mathf.MoveTowards(slide, open ? 1 : 0, Time.unscaledDeltaTime * 6);
            panel.gameObject.SetActive(slide > 0);
            if (slide <= 0) return;
            // cockpit: a tablet low on the dash; chase view: slides in from the right
            bool cockpit = ChaseCam.I && ChaseCam.I.view == 3;
            var e = 1 - Mathf.Pow(1 - slide, 3);
            if (cockpit) { panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0); panel.pivot = new Vector2(.5f, 0); panel.anchoredPosition = new Vector2(0, Mathf.Lerp(-440, 60, e)); panel.localScale = Vector3.one * 1.15f; panel.localEulerAngles = new Vector3(0, 0, 0); }
            else { panel.anchorMin = panel.anchorMax = new Vector2(1, .5f); panel.pivot = new Vector2(1, .5f); panel.anchoredPosition = new Vector2(Mathf.Lerp(600, -40, e), 40); panel.localScale = Vector3.one; }
            var offers = R != null ? R.fares.offers : new List<Offer>(); var cp = R != null && R.car ? R.car.transform.position : Vector3.zero;
            offers.Sort((a, b) => (a.spot.pos - cp).sqrMagnitude.CompareTo((b.spot.pos - cp).sqrMagnitude));
            int n = Mathf.Min(Max, offers.Count); if (sel >= n) sel = Mathf.Max(0, n - 1);
            if (open)
            {
                if (Input.GetKeyDown(KeyCode.DownArrow) || Controls.Choice == 3) { sel = n > 0 ? (sel + 1) % n : 0; Sfx.Play("tick", .25f, 1.4f); }
                if (Input.GetKeyDown(KeyCode.UpArrow) || Controls.Choice == 1) { sel = n > 0 ? (sel - 1 + n) % n : 0; Sfx.Play("tick", .25f, 1.4f); }
                if (n > 0 && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Controls.PadDown(2)))
                {
                    R.fares.chosen = offers[sel]; open = false; Sfx.Play("confirm", .6f);
                    Hud.I.Banner("JOB ACCEPTED", $"{offers[sel].pax?.name ?? "Fare"}  ·  {Mathf.RoundToInt(Vector3.Distance(cp, offers[sel].spot.pos))} m  ·  follow the gold line", "#f4e83a", 3f);
                }
            }
            header.text = n == 0 ? "DISPATCH  //  NO OPEN JOBS" : $"DISPATCH  //  {n} OPEN JOB{(n == 1 ? "" : "S")}";
            footer.text = Controls.Connected ? "D-PAD  browse     X / □  accept     D-PAD →  close" : "↑ ↓  browse     ENTER  accept     TAB  close";
            for (int i = 0; i < Max; i++)
            {
                var (back, t, s, d) = rows[i]; bool on = i < n; back.gameObject.SetActive(on); if (!on) continue;
                var o = offers[i]; bool chosen = R.fares.chosen == o, hot = i == sel;
                back.sprite = Resources.Load<Sprite>(hot ? "UIArt/choice_row_sel" : "UIArt/choice_row");
                back.color = hot ? Color.white : new Color(1, 1, 1, .55f);
                string who = o.story != null ? "★ " + (o.pax?.name ?? "STORY") : o.pax?.name ?? "FARE";
                t.text = (chosen ? "<color=#f4e83a>▶ </color>" : "") + who;
                string trait = o.pax != null && !string.IsNullOrEmpty(o.pax.trait) ? Pax.TraitName(o.pax.trait) + "  ·  " + Pax.TraitRule(o.pax.trait) : "Standard fare";
                s.text = (o.spot.pad != null ? "ROOFTOP  ·  " : "") + trait + (o.expire > 0 ? $"  ·  {Mathf.CeilToInt(o.expire)}s" : "");
                d.text = $"{Mathf.RoundToInt(Vector3.Distance(cp, o.spot.pos))}<size=14> M</size>";
            }
        }
    }
}
