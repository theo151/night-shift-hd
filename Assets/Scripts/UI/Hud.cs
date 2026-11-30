using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The HUD and screens, built from code with uGUI: meter panel (VACANT 空車 / HIRED 賃走, passenger, fare clock),
    /// the shift clock and quota, speed and lift gauges, a heading arrow to the beacon, passenger subtitles, toasts,
    /// and the title, pause and end-of-shift screens. Big Shoulders for display, IBM Plex Mono for data.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        Font display, mono, jp; Canvas canvas;
        Text meterTag, meterJp, meterLine1, meterLine2, clock, district, earn, speed, mode, toast, subName, subLine, hint, arrowDist;
        Image liftBar, boostBar, arrow; RectTransform arrowRt;
        GameObject title, pause, end, hudRoot; Text endText;
        float toastT, subT;
        static readonly Color Amber = new(1f, .72f, .25f), Cyan = new(.45f, .9f, 1f), Ink = new(0, 0, 0, .55f), Pink = new(1f, .35f, .6f);

        public static Hud Create() { var go = new GameObject("HUD"); DontDestroyOnLoad(go); I = go.AddComponent<Hud>(); I.Build(); return I; }

        Text T(Transform p, string s, Font f, int size, Color c, TextAnchor a, Vector2 anchor, Vector2 pos, Vector2 sizeD)
        {
            var go = new GameObject("T"); go.transform.SetParent(p, false);
            var t = go.AddComponent<Text>(); t.font = f; t.fontSize = size; t.color = c; t.alignment = a; t.text = s; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = sizeD;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .6f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
        Image Box(Transform p, Color c, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Box"); go.transform.SetParent(p, false); var im = go.AddComponent<Image>(); im.color = c; im.raycastTarget = false;
            var rt = im.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size; return im;
        }
        Image Panel(Transform p, Vector2 anchor, Vector2 pos, Vector2 size, Color edge)
        {
            var bg = Box(p, Ink, anchor, pos, size);
            var top = Box(bg.transform, edge, new Vector2(0, 1), Vector2.zero, new Vector2(size.x, 2)); top.rectTransform.pivot = new Vector2(0, 1);
            var l = Box(bg.transform, edge * new Color(1, 1, 1, .7f), new Vector2(0, 1), Vector2.zero, new Vector2(2, size.y)); l.rectTransform.pivot = new Vector2(0, 1);
            return bg;
        }

        void Build()
        {
            display = Resources.Load<Font>("Fonts/BigShoulders"); mono = Resources.Load<Font>("Fonts/PlexMono"); jp = Resources.Load<Font>("Fonts/DotGothic16");
            if (display == null) display = Font.CreateDynamicFontFromOSFont("Arial", 32); if (mono == null) mono = display; if (jp == null) jp = display;
            var cgo = new GameObject("Canvas"); cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var sc = cgo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
            var root = cgo.transform;
            hudRoot = new GameObject("HudRoot", typeof(RectTransform)); hudRoot.transform.SetParent(root, false); Stretch(hudRoot);
            var h = hudRoot.transform;

            // meter (top left)
            var mp = Panel(h, new Vector2(0, 1), new Vector2(36, -36), new Vector2(440, 150), Amber);
            meterJp = T(mp.transform, "空車", jp, 44, Amber, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(22, -14), new Vector2(200, 60));
            meterTag = T(mp.transform, "VACANT", display, 30, Amber, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(122, -24), new Vector2(240, 40));
            meterLine1 = T(mp.transform, "Find a hail on the kerb", mono, 20, Color.white, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(24, -78), new Vector2(400, 30));
            meterLine2 = T(mp.transform, "", mono, 20, new Color(1, 1, 1, .7f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(24, -108), new Vector2(400, 30));
            // clock + quota (top centre)
            var cp = Panel(h, new Vector2(.5f, 1), new Vector2(-170, -36), new Vector2(340, 112), Cyan); cp.rectTransform.pivot = new Vector2(0, 1);
            district = T(cp.transform, "LANTERN ROW", display, 20, Cyan, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -10), new Vector2(320, 26));
            clock = T(cp.transform, "22:00", display, 50, Color.white, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -30), new Vector2(320, 60));
            earn = T(cp.transform, "¥0 / ¥20,000", mono, 18, new Color(1, 1, 1, .8f), TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -84), new Vector2(320, 24));
            // speed (bottom centre)
            var sp = Panel(h, new Vector2(.5f, 0), new Vector2(-160, 34), new Vector2(320, 116), Amber); sp.rectTransform.pivot = new Vector2(0, 0);
            speed = T(sp.transform, "0", display, 64, Color.white, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(22, 8), new Vector2(150, 80));
            T(sp.transform, "KM/H", mono, 16, new Color(1, 1, 1, .6f), TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(26, -36), new Vector2(80, 20));
            mode = T(sp.transform, "DRIVE", display, 22, Amber, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(160, -14), new Vector2(150, 26));
            T(sp.transform, "LIFT", mono, 14, new Color(1, 1, 1, .6f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(160, -50), new Vector2(60, 18));
            liftBar = Box(sp.transform, Cyan, new Vector2(0, 1), new Vector2(210, -54), new Vector2(90, 8));
            T(sp.transform, "BOOST", mono, 14, new Color(1, 1, 1, .6f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(160, -76), new Vector2(60, 18));
            boostBar = Box(sp.transform, Pink, new Vector2(0, 1), new Vector2(210, -80), new Vector2(90, 8));
            // heading arrow (top right)
            var ap = Panel(h, new Vector2(1, 1), new Vector2(-36, -36), new Vector2(150, 150), Cyan); ap.rectTransform.pivot = new Vector2(1, 1);
            arrow = Box(ap.transform, Cyan, new Vector2(.5f, .5f), new Vector2(0, 12), new Vector2(16, 70)); arrowRt = arrow.rectTransform; arrowRt.pivot = new Vector2(.5f, .2f);
            var tip = Box(arrow.transform, Cyan, new Vector2(.5f, 1), Vector2.zero, new Vector2(34, 34)); tip.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); tip.rectTransform.pivot = new Vector2(.5f, .5f);
            arrowDist = T(ap.transform, "", mono, 18, Color.white, TextAnchor.LowerCenter, new Vector2(.5f, 0), new Vector2(0, 10), new Vector2(140, 24));
            // subtitles + toasts
            subName = T(h, "", display, 26, Amber, TextAnchor.LowerCenter, new Vector2(.5f, 0), new Vector2(0, 230), new Vector2(1200, 34));
            subLine = T(h, "", mono, 24, Color.white, TextAnchor.LowerCenter, new Vector2(.5f, 0), new Vector2(0, 190), new Vector2(1200, 34));
            toast = T(h, "", display, 40, Color.white, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 200), new Vector2(1400, 60));
            hint = T(h, "W/S DRIVE · A/D STEER · SPACE DRIFT · SHIFT BOOST · E LIFT OFF/LAND · SPACE/C CLIMB/DIVE · V CAMERA · ESC PAUSE", mono, 14, new Color(1, 1, 1, .45f), TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-24, 14), new Vector2(1400, 20));

            // title
            title = new GameObject("Title", typeof(RectTransform)); title.transform.SetParent(root, false); Stretch(title);
            var shade = Box(title.transform, new Color(0, 0, 0, .25f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000));
            var t1 = T(title.transform, "NIGHT SHIFT", display, 180, new Color(1f, .45f, .7f), TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(1600, 200));
            var ol = t1.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(1, .2f, .5f, .35f); ol.effectDistance = new Vector2(3, -3);
            T(title.transform, "夜 勤", jp, 64, Cyan, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(600, 80));
            T(title.transform, "LAST LICENSED LIFT-CAB IN LOW VESPER · TONIGHT THE BLOOM FLOWERS", mono, 22, new Color(1, 1, 1, .8f), TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, -80), new Vector2(1600, 30));
            T(title.transform, "PRESS ENTER", display, 40, Amber, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, -220), new Vector2(800, 50));
            // pause
            pause = new GameObject("Pause", typeof(RectTransform)); pause.transform.SetParent(root, false); Stretch(pause);
            Box(pause.transform, new Color(0, 0, 0, .6f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000));
            T(pause.transform, "PAUSED", display, 90, Color.white, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(800, 110));
            T(pause.transform, "ESC  RESUME\n1 / 2 / 3  QUALITY  (LOW · HIGH · ULTRA)\nQ  QUIT", mono, 26, new Color(1, 1, 1, .85f), TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, -40), new Vector2(1000, 160));
            pause.SetActive(false);
            // end
            end = new GameObject("End", typeof(RectTransform)); end.transform.SetParent(root, false); Stretch(end);
            Box(end.transform, new Color(0, 0, 0, .65f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000));
            T(end.transform, "05:00 · DAWN", display, 96, Amber, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 150), new Vector2(1200, 120));
            endText = T(end.transform, "", mono, 28, Color.white, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, -20), new Vector2(1200, 200));
            end.SetActive(false);
            ShowTitle(true);
        }
        static void Stretch(GameObject g) { var rt = (RectTransform)g.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        public void ShowTitle(bool on) { title.SetActive(on); hudRoot.SetActive(!on); }
        public void Pause(bool on) { pause.SetActive(on); }
        public void End(bool on)
        {
            end.SetActive(on); hudRoot.SetActive(!on);
            if (on) { var g = Game.I; endText.text = $"FARES  {g.fares}\nTAKINGS  ¥{g.money:N0}\nQUOTA  ¥{g.quota:N0}  ·  {(g.money >= g.quota ? "MET. MOSS OWES YOU A NOODLE." : "MISSED. THE METER NEVER LIES.")}\n\nENTER  ANOTHER NIGHT"; }
        }
        public void Toast(string s, float secs) { toast.text = s; toastT = secs; }
        public bool Talking => subT > .3f;
        public void Say(string who, string line, float secs) { subName.text = who; subLine.text = "“" + line + "”"; subT = secs; }
        public void SetVisible(bool on) { canvas.enabled = on; }

        void Update()
        {
            var g = Game.I; if (g == null || g.car == null) return;
            float dt = Time.unscaledDeltaTime;
            toastT -= dt; toast.color = new Color(1, 1, 1, Mathf.Clamp01(toastT * 2)); subT -= dt; var a = Mathf.Clamp01(subT * 2); subName.color = new Color(Amber.r, Amber.g, Amber.b, a); subLine.color = new Color(1, 1, 1, a);
            if (g.state != Game.State.Drive && g.state != Game.State.Paused) return;
            var c = g.car;
            clock.text = g.ClockText; earn.text = $"¥{g.money:N0} / ¥{g.quota:N0}";
            earn.color = g.money >= g.quota ? Amber : new Color(1, 1, 1, .8f);
            speed.text = Mathf.RoundToInt(c.SpeedKmh).ToString();
            mode.text = c.flying ? "FLIGHT" : (c.driftCharge > 0 ? "DRIFT " + new string('▮', Mathf.CeilToInt(c.driftCharge * 5)) : "DRIVE");
            liftBar.rectTransform.sizeDelta = new Vector2(90 * c.lift, 8); boostBar.rectTransform.sizeDelta = new Vector2(90 * c.boost, 8);
            if (g.hired)
            {
                meterJp.text = "賃走"; meterTag.text = "HIRED"; meterJp.color = meterTag.color = Pink;
                meterLine1.text = g.passenger; int fare = Mathf.RoundToInt(g.fareBase / 10) * 10;
                meterLine2.text = $"¥{fare:N0}   ·   {Mathf.Max(0, Mathf.CeilToInt(g.timeLeft))}s";
                meterLine2.color = g.timeLeft < 10 ? Pink : new Color(1, 1, 1, .7f);
                var cam = Look.I.cam.transform; var to = g.dest - c.transform.position; to.y = 0;
                var f = cam.forward; f.y = 0;
                float ang = Vector3.SignedAngle(f, to, Vector3.up);
                arrowRt.localRotation = Quaternion.Euler(0, 0, -ang); arrow.color = Cyan;
                arrowDist.text = $"{Mathf.RoundToInt(to.magnitude)} m";
            }
            else
            {
                meterJp.text = "空車"; meterTag.text = "VACANT"; meterJp.color = meterTag.color = Amber;
                meterLine1.text = "Find a hail on the kerb"; meterLine2.text = "Amber rings · stop beside them";
                arrow.color = new Color(1, 1, 1, .15f); arrowDist.text = "";
            }
        }
    }
}
