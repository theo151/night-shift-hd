using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// Every screen outside the drive, laid out as in the web build: the title over the city, the chapter scenes (big
    /// painted portrait, a dialogue log with small portraits, typewriter text), the district card, Moss's mobile pit
    /// with the Owl's table, the night's route, the receipt, Moss's garage (paint, tuning, crew), settings, pause,
    /// loading, and the letterboxed street encounters with their dice.
    /// </summary>
    public class Screens : MonoBehaviour
    {
        public static Screens I;
        public Canvas canvas; RectTransform root, layer, encLayer; CanvasGroup fade; float fadeT;

        public static Screens Create()
        {
            UI.Init();
            var go = new GameObject("UI"); DontDestroyOnLoad(go); I = go.AddComponent<Screens>(); I.Build(); return I;
        }
        void Build()
        {
            var cgo = new GameObject("Canvas"); cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var sc = cgo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1;
            cgo.AddComponent<GraphicRaycaster>();
            if (FindFirstObjectByType<EventSystem>() == null) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>(); DontDestroyOnLoad(es); }
            root = (RectTransform)cgo.transform;
            Hud.Create(root);
            encLayer = UI.Fill(root, "Encounter");
            layer = UI.Fill(root, "Screens");
            var f = UI.Fill(root, "Fade"); var fi = f.gameObject.AddComponent<Image>(); fi.color = Color.black; fi.raycastTarget = false; fade = f.gameObject.AddComponent<CanvasGroup>(); fade.alpha = 0; fade.blocksRaycasts = false;
        }
        public void ClearAll() { Clear(); }
        void Clear() { foreach (Transform c in layer) Destroy(c.gameObject); }
        public void Flash(float secs = .6f) { fadeT = secs; fade.alpha = 1; }
        void Update() { if (fadeT > 0) { fadeT -= Time.unscaledDeltaTime; fade.alpha = Mathf.Clamp01(fadeT / .6f); } }

        // ------------------------------------------------------------------ helpers
        RectTransform Screen(string scrim = "radial")
        {
            Clear(); var s = UI.Fill(layer, "Screen");
            var img = s.gameObject.AddComponent<RawImage>(); img.texture = Scrim(scrim); img.raycastTarget = true; return s;
        }
        static readonly Dictionary<string, Texture2D> scrims = new();
        /// <summary>The CSS scrims: .scrim (radial, darker at the edges), .scrim-l (dark on the left, clear on the right).</summary>
        static Texture2D Scrim(string kind)
        {
            if (scrims.TryGetValue(kind, out var t)) return t;
            int W = 256, H = 144; t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float u = x / (W - 1f), v = y / (H - 1f), a;
                    if (kind == "left") a = .13f+.82f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.23f,.73f,u)));
                    else if (kind == "none") a = 0;
                    else if (kind == "scene") a = Mathf.Lerp(.15f, .5f, Mathf.Clamp01(Vector2.Distance(new Vector2(u * 1.6f, v), new Vector2(.48f, .4f)) / 1.1f));
                    else a = Mathf.Lerp(.2f, .78f, Mathf.Clamp01(Vector2.Distance(new Vector2(u * 1.6f, v), new Vector2(.48f, .4f)) / 1.0f));
                    px[y * W + x] = new Color(4 / 255f, 3 / 255f, 6 / 255f, a);
                }
            t.SetPixels(px); t.Apply(); scrims[kind] = t; return t;
        }
        Menu NewMenu(Transform t, bool horiz = false) { var m = t.gameObject.AddComponent<Menu>(); m.horizontal = horiz; return m; }
        void Head(Transform s, string jp, string en, string sub, Vector2 pos)
        {
            var jt = UI.Txt(s, jp, UI.Jp, 30, UI.Mag, TextAnchor.UpperLeft, new Vector2(0, 1), pos, new Vector2(200, 40));
            float w = jt.preferredWidth + 14;
            UI.Txt(s, en.ToUpperInvariant(), UI.PxB, 32, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), pos + new Vector2(w, 2), new Vector2(1100, 40), null, .14f);
            if (sub != null) UI.Txt(s, sub, UI.Body, 20, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), pos + new Vector2(0, -44), new Vector2(1100, 30));
        }
        static void Stat(Transform p, string label, string value, Color col, Vector2 anchor, Vector2 pos, int size = 26)
        {
            UI.Lbl(p, label, anchor, pos, new Vector2(200, 18), null, TextAnchor.UpperLeft, 12, null, .14f);
            UI.Txt(p, value, UI.Jp, size, col, TextAnchor.UpperLeft, anchor, pos + new Vector2(0, -22), new Vector2(300, size + 8));
        }

        // ------------------------------------------------------------------ title
        public void Title()
        {
            Hud.I.Show(false); var s = Screen("left"); var S = Save.D;
            float x = 140;
            UI.Lbl(s, "ASTRA   /   MUNICIPAL TAXI SERVICE   /   NIGHT " + (S.nights + 1).ToString("00"), new(0, 1), new(x, -86), new(900, 16), UI.Dim, TextAnchor.UpperLeft, 11, null, .26f);
            var dotL = UI.Img(s, UI.Amber, new(0, 1), new(x - 22, -92), new(7, 7), new(0, .5f)); dotL.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0);
            var word = UI.Txt(s, "Night Shift", UI.Disp, 168, UI.Paper, TextAnchor.LowerLeft, new(0, .5f), new(x - 8, 120), new(1500, 200), new(0, 0), -.035f, .9f);
            word.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .25f);
            UI.Txt(s, "The Bloom is flowering. Get everyone home before dawn.", UI.Body, 24, UI.Dim, TextAnchor.UpperLeft, new(0, .5f), new(x, 100), new(760, 40), new(0, 1));
            var m = NewMenu(s); float y = 10; int n = 1; const float W = 520;
            bool cont = S.chapter > 0 && S.chapterPlan.Count > S.chapter && !string.IsNullOrEmpty(S.chapterPlan[S.chapter]);
            if (cont)
            {
                m.Add(UIRows.Row(s, n++, $"Continue", new Vector2(0, .5f), new Vector2(x, y), W, () => { Flash(); Game.I.NewNight(S.chapter); }, $"Chapter {S.chapter + 1} · {D.ThemeName(S.chapterPlan[S.chapter])}")); y -= 58;
                m.Add(UIRows.Row(s, n++, "New night", new Vector2(0, .5f), new Vector2(x, y), W, () => { Flash(); Game.I.NewNight(0); }, "Chapter 1")); y -= 58;
            }
            else { m.Add(UIRows.Row(s, n++, S.nights > 0 ? "Start the night" : "Start your shift", new Vector2(0, .5f), new Vector2(x, y), W, () => { Flash(); Game.I.NewNight(0); }, "22:00 — dawn")); y -= 58; }
            m.Add(UIRows.Row(s, n++, "Moss's garage", new Vector2(0, .5f), new Vector2(x, y), W, () => Garage(), "Paint · tuning · crew")); y -= 58;
            m.Add(UIRows.Row(s, n++, "Settings", new Vector2(0, .5f), new Vector2(x, y), W, () => Settings(Title))); y -= 58;
            m.Add(UIRows.Row(s, n++, "Quit", new Vector2(0, .5f), new Vector2(x, y), W, Application.Quit));
            // giant dot-matrix numerals with a tiny mono qualifier at the baseline
            float fx = x;
            foreach (var (l, v) in new[] { ("NIGHTS", S.nights.ToString("00")), ("DAWNS", S.dawns.ToString("00")), ("BEST ¢", S.bestCash.ToString()), ("SCRAP", S.scrap.ToString()) })
            {
                var num = UI.Txt(s, v, UI.Num, 64, UI.Paper, TextAnchor.LowerLeft, new(0, 0), new(fx, 66), new(260, 72), new(0, 0));
                UI.Lbl(s, l, new(0, 0), new(fx + 2, 50), new(200, 14), UI.Dim, TextAnchor.UpperLeft, 10, new(0, 1), .24f);
                fx += Mathf.Max(150, num.preferredWidth + 56);
            }
            UI.Lbl(s, "BUILD 45   /   ↑ ↓  SELECT   ⏎  CONFIRM", new Vector2(1, 0), new Vector2(-40, 40), new Vector2(600, 14), UI.Dim, TextAnchor.LowerRight, 10, new Vector2(1, 0), .22f);
            Game.I.state = Game.State.Title; Game.I.Orbit("title");
        }

        // ------------------------------------------------------------------ settings, pause, loading
        public void Settings(Action back)
        {
            var s = Screen(); Head(s, "設定", "Settings", null, new Vector2(134, -120)); var S = Save.D;
            var m = NewMenu(s); m.numbers = false; float y = -220;
            void Seg(string label, string[] opts, int cur, Action<int> set)
            {
                UI.Lbl(s, label, new Vector2(0, 1), new Vector2(134, y - 15), new Vector2(300, 18), null, TextAnchor.UpperLeft, 13);
                float x = 440, bw = opts.Length > 3 ? 150 : 170;
                for (int i = 0; i < opts.Length; i++)
                {
                    int k = i; var b = UI.Button(s, opts[i], new Vector2(0, 1), new Vector2(x, y), new Vector2(bw, 46), () => { set(k); Save.Write(); Settings(back); }, false, null, 14);
                    if (i == cur) { b.accent = UI.Paper; b.img.sprite = UI.Frame(UI.Paper, new Color(.94f, .9f, .85f, .95f)); b.label.color = UI.Ink; b.enabled = false; }
                    m.Add(b); x += bw + 10;
                }
                y -= 66;
            }
            Seg("Graphics", new[] { "Low", "High", "Ultra", "Ray traced" }, S.quality, k => { S.quality = k; Look.I.SetQuality(k); });
            Seg("Inner voices", new[] { "On", "Off" }, S.voices ? 0 : 1, k => S.voices = k == 0);
            Seg("Music", new[] { "On", "Off" }, S.music ? 0 : 1, k => S.music = k == 0);
            Seg("Volume", new[] { "20%", "40%", "60%", "80%", "100%" }, Mathf.Clamp(Mathf.RoundToInt(S.volume * 5) - 1, 0, 4), k => S.volume = (k + 1) / 5f);
            m.Add(UI.Button(s, "Done", new Vector2(0, 1), new Vector2(134, y - 20), new Vector2(200, 50), back, true, null, 16));
            m.back = back;
        }
        public void Pause(bool on)
        {
            if (!on) { Clear(); Hud.I.Show(true); return; }
            var s = Screen();
            var p = UI.Panel(s, new Vector2(.5f, .5f), Vector2.zero, new Vector2(520, 530), null, null, new Color(.035f, .04f, .05f, .86f)).rectTransform;
            var R = Run.I;
            UI.Lbl(p, "PAUSED   /   " + (R != null ? D.ThemeName(R.ThemeId).ToUpperInvariant() : "ASTRA"), new Vector2(0, 1), new Vector2(40, -36), new Vector2(440, 14), UI.Dim, TextAnchor.UpperLeft, 10, null, .26f);
            var pd = UI.Img(p, UI.Amber, new Vector2(1, 1), new Vector2(-40, -42), new Vector2(7, 7), new Vector2(1, .5f)); pd.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0);
            UI.Txt(p, R != null ? R.clockStr.Replace(":", ".") : "--.--", UI.Num, 84, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(34, -58), new Vector2(440, 96));
            UI.Lbl(p, R != null ? R.leftStr + " TO DAWN" : "", new Vector2(0, 1), new Vector2(40, -158), new Vector2(440, 14), UI.Dim, TextAnchor.UpperLeft, 10, null, .22f);
            var m = NewMenu(s); m.back = () => Game.I.TogglePause(); float y = -196;
            m.Add(UIRows.Row(p, 1, "Resume", new Vector2(0, 1), new Vector2(40, y), 440, () => Game.I.TogglePause(), "Esc")); y -= 58;
            m.Add(UIRows.Row(p, 2, "Settings", new Vector2(0, 1), new Vector2(40, y), 440, () => Settings(() => Pause(true)))); y -= 58;
            m.Add(UIRows.Row(p, 3, "End the shift", new Vector2(0, 1), new Vector2(40, y), 440, () => { Time.timeScale = 1; Game.I.Abandon(); }, "Back to title"));
            UI.Lbl(p, "DRIVE  WASD     DRIFT  SPACE     BOOST  SHIFT     LIFT  E\nCLIMB · DIVE  SPACE · C     MASK  F     VIEW  V", new Vector2(0, 0), new Vector2(40, 30), new Vector2(440, 34), UI.Dim, TextAnchor.LowerLeft, 9, new Vector2(0, 0), .16f);
        }
        public void Loading(string name, string kana, string blurb)
        {
            Hud.I.Show(false); Clear(); DispatchLoad.Begin(name,blurb);
        }
        public void Loaded() { DispatchLoad.Finish(); Flash(.5f); }

        // ------------------------------------------------------------------ chapter scenes
        public void Scene((string who, string text)[] lines, string title, Action done)
        {
            Hud.I.Show(false); var s = Screen("scene"); Game.I.state = Game.State.Menu;
            var bigFrame = UI.Img(s, UI.Hex("05040a"), new Vector2(0, 0), new Vector2(115, 96), new Vector2(408, 508), new Vector2(0, 0));
            bigFrame.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(10, -10);
            var big = UI.Raw(bigFrame.transform, null, new Vector2(.5f, .5f), Vector2.zero, new Vector2(400, 500));
            var capName = UI.Txt(s, "", UI.PxB, 38, UI.Paper, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(113, 46), new Vector2(600, 44), new Vector2(0, 0), .06f);
            var capRole = UI.Lbl(s, "", new Vector2(0, 0), new Vector2(117, 26), new Vector2(700, 16), null, TextAnchor.LowerLeft, 12, new Vector2(0, 0), .2f);
            var col = UI.Node(s, "col", new Vector2(1, 0), Vector2.zero, new Vector2(720, 1080), new Vector2(1, 0));
            var cg = col.gameObject.AddComponent<RawImage>(); cg.texture = ColGrad(); cg.raycastTarget = false;
            var log = UI.Node(col, "log", new Vector2(0, 0), new Vector2(96, 132), new Vector2(580, 900), new Vector2(0, 0));
            UI.Lbl(col, title ?? "", new Vector2(0, 0), new Vector2(96, 62), new Vector2(360, 32), null, TextAnchor.MiddleLeft, 11, new Vector2(0, 0), .16f);
            int i = -1; Text typing = null; string full = ""; float k = 0;
            void Layout()
            {
                float y = 0;
                for (int c = log.childCount - 1; c >= 0; c--) { var ln = (RectTransform)log.GetChild(c); ln.anchoredPosition = new Vector2(0, y); y += ln.sizeDelta.y + 20; ln.GetComponent<CanvasGroup>().alpha = c == log.childCount - 1 ? 1 : Mathf.Max(.12f, .45f - (log.childCount - 2 - c) * .1f); }
                while (log.childCount > 5) DestroyImmediate(log.GetChild(0).gameObject);
            }
            void Next()
            {
                if (typing != null && k < full.Length) { k = full.Length; typing.text = full; return; }
                i++; Sfx.Play("tick", .35f, 1.2f);
                if (i >= lines.Length) { Clear(); done?.Invoke(); return; }
                var (who, text) = lines[i]; bool narr = who == "narr";
                var name = narr ? "" : D.CastName(who); var role = D.CastRole(who); var c = UI.Hex(D.CastCol(who));
                var ln = UI.Node(log, "ln", new Vector2(0, 0), Vector2.zero, new Vector2(580, 120), new Vector2(0, 0)); ln.gameObject.AddComponent<CanvasGroup>();
                float tx = 0; var face = narr ? null : Portraits.Get(who);
                if (face != null)
                {
                    var fb = UI.Img(ln, UI.Hex("05040a"), new Vector2(0, 1), Vector2.zero, new Vector2(76, 95)); UI.Raw(fb.transform, face, new Vector2(.5f, .5f), Vector2.zero, new Vector2(72, 91)); tx = 94;
                    big.texture = face; capName.text = name; capName.color = c; capRole.text = role.ToUpperInvariant();
                }
                if (!narr) UI.Txt(ln, $"{name}  <color=#efe6d88c>{role.ToUpperInvariant()}</color>", UI.Px, 11, c, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(tx, 0), new Vector2(580 - tx, 18), null, .1f);
                var t = UI.Txt(ln, text, UI.Body, narr ? 24 : 26, narr ? UI.Dim : UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(tx, narr ? 0 : -24), new Vector2(580 - tx, 220), null, 0, 1.08f);
                Canvas.ForceUpdateCanvases(); float h = Mathf.Max(face != null ? 95 : 0, t.preferredHeight + (narr ? 4 : 28)); t.text = "";
                ln.sizeDelta = new Vector2(580, h); bigFrame.gameObject.SetActive(big.texture != null);
                typing = t; full = text; k = 0; Layout();
            }
            UI.Button(col, "Continue >", new Vector2(1, 0), new Vector2(-44, 50), new Vector2(210, 54), Next, true, new Vector2(1, 0), 16);
            var click = s.gameObject.AddComponent<Button>(); click.transition = Selectable.Transition.None; click.onClick.AddListener(Next);
            var ka = s.gameObject.AddComponent<SceneKeys>(); ka.next = Next; ka.skip = () => { typing = null; k = 0; i = lines.Length - 1; Next(); };
            ka.tick = dt => { if (typing != null && k < full.Length) { k += dt * 70; typing.text = full.Substring(0, Mathf.Min(full.Length, (int)k)); } };
            bigFrame.gameObject.SetActive(false);
            Next();
            Game.I.Orbit("scene");
        }
        class SceneKeys : MonoBehaviour
        {
            public Action next, skip; public Action<float> tick;
            void Update()
            {
                tick?.Invoke(Time.unscaledDeltaTime);
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.KeypadEnter)) next();
                else if (Input.GetKeyDown(KeyCode.Escape)) skip();
            }
        }
        static Texture2D colGrad;
        static Texture2D ColGrad()
        {
            if (colGrad) return colGrad; colGrad = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++) colGrad.SetPixel(x, 0, new Color(5 / 255f, 4 / 255f, 8 / 255f, Mathf.Clamp01(x / 7.7f) * .93f)); colGrad.Apply(); return colGrad;
        }
        public bool HasScene => layer.GetComponentInChildren<SceneKeys>() != null;
        public void SkipScene() { foreach (var k in layer.GetComponentsInChildren<SceneKeys>()) { k.skip(); return; } }
        public void PressFirst() { var m = layer.GetComponentInChildren<Menu>(); if (m != null && m.items.Count > 0) m.items[0].Press(); }
        public void PressLast() { var m = layer.GetComponentInChildren<Menu>(); if (m != null && m.items.Count > 0) m.items[^1].Press(); }

        // ------------------------------------------------------------------ district card
        public void DistrictCard(string th, int idx, int quota, Mod mod, Action done)
        {
            var s = Screen("left"); float x = 134;
            var shade=UI.Img(s,new Color(.018f,.04f,.065f,.72f),new(0,.5f),new(98,-6),new(967,728),new(0,.5f));
            UI.Img(s,UI.Amber,new(0,.5f),new(98,339),new(90,3));
            var ck = UI.Lbl(s, $"Chapter {idx + 1}", new Vector2(0, .5f), new Vector2(x, 246), new Vector2(300, 18), UI.Amber, TextAnchor.UpperLeft, 14, null, .4f);
            UI.Txt(s, D.ThemeKana(th), UI.Jp, 18, UI.Mag, TextAnchor.UpperLeft, new Vector2(0, .5f), new Vector2(x + 240, 250), new Vector2(400, 24));
            UI.Txt(s, D.ThemeName(th), UI.Disp, 94, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, .5f), new Vector2(x - 4, 184), new Vector2(1400, 130), new Vector2(0,1), 0, 1);
            UI.Txt(s, D.ThemeBlurb(th), UI.Body, 27, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, .5f), new Vector2(x, 4), new Vector2(880, 125), new Vector2(0,1), 0, 1.1f);
            float fx = x;
            Stat(s, "QUOTA", "¢" + quota, UI.Amber, new Vector2(0, .5f), new Vector2(fx, -150)); fx += 150;
            Stat(s, "SHIFT", $"{Mathf.RoundToInt(Run.I.shiftNow / 60)} MIN", UI.Paper, new Vector2(0, .5f), new Vector2(fx, -150)); fx += 150;
            Stat(s, "ROOF PADS", Run.I.fares.pads.Count.ToString(), UI.Cyan, new Vector2(0, .5f), new Vector2(fx, -150)); fx += 170;
            if (mod != null) { Stat(s, "TONIGHT", $"{mod.tag} {mod.name}", UI.Pink, new Vector2(0, .5f), new Vector2(fx, -150)); UI.Txt(s, mod.desc, UI.Body, 18, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, .5f), new Vector2(fx, -216), new Vector2(388, 60)); }
            var m = NewMenu(s);
            m.Add(UI.Button(s, "Drive >", new Vector2(0, .5f), new Vector2(x, -280), new Vector2(190, 54), () => { Sfx.Play("chime", .6f); Clear(); done(); }, true, new Vector2(0, 1), 18));
            Game.I.Orbit("district");
        }

        // ------------------------------------------------------------------ Moss's mobile pit + the Owl
        public void Pit(RunState run, List<Mod> offers, List<Deal> deals, Action<Mod, Deal> onDone)
        {
            var s = Screen(); Mod picked = null; Deal deal = null; int repairCost = 40;
            var box = UI.Node(s, "pit", new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(1200, 860));
            Head(box, "整備", "Moss's mobile pit", "“Pick one. I only brought one of everything. Times three.”", Vector2.zero);
            void Wallet()
            {
                foreach (Transform c in box) if (c.name == "wallet") Destroy(c.gameObject);
                var w = UI.Node(box, "wallet", new Vector2(1, 1), new Vector2(0, -6), new Vector2(330, 60), new Vector2(1, 1));
                Stat(w, "CASH", "¢" + run.cash, UI.Amber, new Vector2(0, 1), new Vector2(0, 0)); Stat(w, "HULL", $"{run.hull}/{run.hullMax}", UI.Paper, new Vector2(0, 1), new Vector2(130, 0)); Stat(w, "MASKS", run.masks.ToString(), UI.Vio, new Vector2(0, 1), new Vector2(240, 0));
            }
            Wallet();
            var tags = run.Tags; var cards = new List<Btn>(); var m = NewMenu(s, true);
            for (int i = 0; i < offers.Count; i++)
            {
                var md = offers[i]; var tc = UI.Hex(Catalog.TagCol.TryGetValue(md.tag, out var h) ? h : "#ff5a1f");
                int n = (tags.TryGetValue(md.tag, out var nn) ? nn : 0) + 1; bool hasSet = Catalog.Set(md.tag) != null;
                Btn b = UI.Button(box, "", new Vector2(0, 1), new Vector2(i * 405, -110), new Vector2(390, 360), null, false, null, 14);
                b.accent = tc; b.label.text = "";
                var art = UI.Img(b.transform, new Color(tc.r * .22f, tc.g * .22f, tc.b * .22f, .7f), new Vector2(.5f, 1), new Vector2(0, -14), new Vector2(358, 148), new Vector2(.5f, 1));
                UI.Txt(art.transform, md.tag, UI.PxB, 40, new Color(tc.r, tc.g, tc.b, .9f), TextAnchor.MiddleCenter, new Vector2(.5f, .5f), Vector2.zero, new Vector2(340, 148), null, .2f);
                UI.Lbl(b.transform, md.tag, new Vector2(0, 1), new Vector2(20, -178), new Vector2(350, 14), tc, TextAnchor.UpperLeft, 11);
                UI.Txt(b.transform, md.name, UI.PxB, 20, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(20, -198), new Vector2(350, 26), null, .1f);
                UI.Txt(b.transform, md.desc, UI.Body, 19, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(20, -230), new Vector2(350, 90));
                if (hasSet) UI.Lbl(b.transform, (n >= 3 ? "SET: " : "") + Catalog.SetName(md.tag) + (n >= 3 ? "" : $" {n}/3"), new Vector2(0, 0), new Vector2(20, 18), new Vector2(350, 14), n >= 3 ? UI.Amber : UI.Dim, TextAnchor.LowerLeft, 10, new Vector2(0, 0), .08f);
                b.onClick = () => { picked = md; foreach (var c in cards) c.img.color = c == b ? Color.white : new Color(1, 1, 1, .5f); Sfx.Play("chime", .4f, 1.4f); };
                cards.Add(b); m.Add(b);
            }
            var owl = UI.Panel(box, new Vector2(0, 1), new Vector2(0, -490), new Vector2(1200, 210), UI.Vio).rectTransform;
            var of = UI.Img(owl, UI.Hex("120c1a"), new Vector2(0, 1), new Vector2(18, -18), new Vector2(64, 80)); UI.Raw(of.transform, Portraits.Get("salesman"), new Vector2(.5f, .5f), Vector2.zero, new Vector2(64, 80));
            UI.Lbl(owl, "The Owl · seller of second chances", new Vector2(0, 1), new Vector2(100, -22), new Vector2(800, 14), UI.Vio, TextAnchor.UpperLeft, 11);
            UI.Txt(owl, "“Everything's for sale, sugar. Especially the things that aren't yours.”", UI.Body, 20, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(100, -42), new Vector2(1060, 30));
            var dbs = new List<Btn>();
            for (int i = 0; i < deals.Count; i++)
            {
                var d = deals[i];
                Btn b = UI.Button(owl, "", new Vector2(0, 1), new Vector2(100 + i * 540, -88), new Vector2(520, 100), null, false, null, 14); b.accent = UI.Vio; b.label.text = "";
                UI.Txt(b.transform, d.name, UI.PxB, 16, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(18, -14), new Vector2(480, 20), null, .1f);
                UI.Txt(b.transform, "+ " + d.boon, UI.Body, 17, UI.Green, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(18, -40), new Vector2(480, 22));
                UI.Txt(b.transform, "- " + d.cost.TrimStart('−', '-'), UI.Body, 17, UI.Mag, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(18, -64), new Vector2(480, 22));
                b.onClick = () => { deal = deal == d ? null : d; foreach (var c in dbs) c.img.color = deal == null || c == b ? Color.white : new Color(1, 1, 1, .5f); Sfx.Play("tick", .5f, .9f); };
                dbs.Add(b); m.Add(b);
            }
            float sx = 0; foreach (var kv in tags) { UI.Lbl(box, $"{kv.Key} {new string('/', Mathf.Min(3, kv.Value))}", new Vector2(0, 1), new Vector2(sx, -716), new Vector2(200, 14), UI.Hex(Catalog.TagCol.TryGetValue(kv.Key, out var hc) ? hc : "#efe6d8"), TextAnchor.UpperLeft, 11); sx += 170; }
            m.Add(UI.Button(box, $"Repair 1 hull · ¢{repairCost}", new Vector2(1, 1), new Vector2(-230, -760), new Vector2(320, 52), () => { if (run.cash >= repairCost && run.hull < run.hullMax) { run.cash -= repairCost; run.hull++; Sfx.Play("coin"); Wallet(); } else Sfx.Play("hit", .3f, 1.6f); }, false, new Vector2(1, 1), 14));
            m.Add(UI.Button(box, "Continue >", new Vector2(1, 1), new Vector2(0, -760), new Vector2(210, 52), () => { Clear(); onDone(picked ?? (offers.Count > 0 && cards.Count == 0 ? null : picked), deal); }, true, new Vector2(1, 1), 16));
            Game.I.Orbit("garage");
        }

        // ------------------------------------------------------------------ the night's route
        public void RouteMap(RunState run, List<(string th, Mod mod)> choices, Action<(string th, Mod mod)> onPick)
        {
            var s = Screen(); var box = UI.Node(s, "route", new Vector2(.5f, .5f), new Vector2(0, 20), new Vector2(1200, 760));
            Head(box, "経路", "The night's route", choices.Count > 1 ? "Vell has two districts calling. Pick where the cab goes next." : "The board has one way forward.", Vector2.zero);
            int next = run.di + 1;
            for (int i = 0; i < 5; i++)
            {
                float x = i * 290; bool done = i < next, isNext = i == next;
                var nm = run.order[i] != null ? D.ThemeName(run.order[i]) : (i == 1 || i == 2 ? "?" : "");
                var dot = UI.Img(box, done ? UI.Amber : isNext ? UI.Cyan : UI.Faint, new Vector2(0, 1), new Vector2(x, -150), new Vector2(18, 18)); dot.gameObject.AddComponent<Outline>().effectColor = UI.Hex("05040a");
                if (i < 4) UI.Img(box, done ? UI.Amber : UI.Faint, new Vector2(0, 1), new Vector2(x + 26, -158), new Vector2(256, 2));
                UI.Lbl(box, nm, new Vector2(0, 1), new Vector2(x, -180), new Vector2(270, 16), done ? UI.Amber : isNext ? UI.Cyan : UI.Dim, TextAnchor.UpperLeft, 11);
            }
            var m = NewMenu(s, true);
            for (int i = 0; i < choices.Count; i++)
            {
                var c = choices[i]; float x = choices.Count == 1 ? 300 : i * 610;
                var b = UI.Button(box, "", new Vector2(0, 1), new Vector2(x, -240), new Vector2(590, 380), () => { Flash(); Clear(); onPick(c); }, false, null); b.label.text = "";
                UI.Txt(b.transform, D.ThemeKana(c.th), UI.Jp, 18, UI.Mag, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, -22), new Vector2(540, 24));
                UI.Txt(b.transform, D.ThemeName(c.th), UI.Disp, 48, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(24, -60), new Vector2(545, 66)).resizeTextForBestFit=true;
                UI.Img(b.transform,UI.Cyan,new(0,1),new(26,-133),new(48,2));
                UI.Txt(b.transform, D.ThemeBlurb(c.th), UI.Body, 20, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, -155), new Vector2(533, 100));
                if (c.mod != null)
                {
                    UI.Lbl(b.transform, "Tonight", new Vector2(0, 0), new Vector2(26, 100), new Vector2(540, 14), null, TextAnchor.LowerLeft, 10, new Vector2(0, 0));
                    UI.Txt(b.transform, c.mod.name, UI.PxB, 16, UI.Pink, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(26, 72), new Vector2(540, 22), new Vector2(0, 0), .1f);
                    UI.Txt(b.transform, c.mod.desc, UI.Body, 18, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(26, 66), new Vector2(540, 50), new Vector2(0, 1));
                }
                m.Add(b);
            }
            Game.I.Orbit("district");
        }

        // ------------------------------------------------------------------ the receipt
        public void Results(string kind, RunState run, int scrap, int rep, Action onDone)
        {
            Hud.I.Show(false); var s = Screen();
            var (t, sub) = kind switch
            {
                "dawn" => ("DAWN", "The Bloom is asleep and the city is waking up. You could get some sleep yourself."),
                "wreck" => ("TOTALLED", "Moss is on his way with the tow truck, and he drives it even worse than you."),
                "bloom" => ("BLOOMED", "The district went green before you made quota."),
                _ => ("CLOCKED OFF", "You clocked off early, but the rain is still working."),
            };
            var paper = UI.Hex("efe6d8"); var ink = UI.Hex("241c18");
            var rc = UI.Img(s, paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(420, 780)).rectTransform; rc.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(10, -10);
            UI.Txt(rc, "夜勤タクシー", UI.Jp, 30, ink, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -26), new Vector2(380, 36));
            UI.Txt(rc, "NIGHT CAB · LOW VESPER\nLICENCE #0001 · LAST OF ITS KIND", UI.Px, 11, ink, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -66), new Vector2(380, 34), null, .1f, 1.3f);
            UI.Txt(rc, t, UI.PxB, 34, ink, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -112), new Vector2(380, 40), null, .14f);
            UI.Txt(rc, sub, UI.Body, 18, ink, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -156), new Vector2(340, 80));
            float y = -246;
            void L(string a, string b) { UI.Txt(rc, a, UI.Px, 11, ink, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(30, y), new Vector2(240, 16), null, .1f); UI.Txt(rc, b, UI.Px, 11, ink, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-30, y), new Vector2(160, 16), new Vector2(1, 1), .06f); y -= 22; }
            void Rule() { UI.Img(rc, new Color(ink.r, ink.g, ink.b, .5f), new Vector2(.5f, 1), new Vector2(0, y - 4), new Vector2(360, 1)); y -= 14; }
            L("DISTRICTS", $"{run.di + (kind == "dawn" ? 1 : 0)} / 4"); L("FARES", run.fares.ToString()); L("STARS", run.stars.ToString()); L("NEAR MISSES", run.near.ToString()); L("DRONES DOWNED", run.drones.ToString()); L("PARTS FITTED", run.mods.Count.ToString());
            Rule(); L("TOTAL EARNED", "¢" + run.total); L("SCRAP", "+" + scrap); L("REP", "+" + rep); Rule();
            UI.Txt(rc, "ありがとうございました", UI.Jp, 18, ink, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, y - 6), new Vector2(380, 24));
            UI.Lbl(rc, "Thank you for riding", new Vector2(.5f, 1), new Vector2(0, y - 32), new Vector2(380, 14), ink, TextAnchor.UpperCenter, 10);
            var bc = UI.Node(rc, "barcode", new Vector2(.5f, 1), new Vector2(0, y - 58), new Vector2(340, 46)); var rr = new System.Random(run.total + run.fares * 31);
            for (float bx = 0; bx < 340;) { float w = rr.Next(1, 4); UI.Img(bc, ink, new Vector2(0, .5f), new Vector2(bx, 0), new Vector2(w, 46), new Vector2(0, .5f)); bx += w + rr.Next(1, 4); }
            var m = NewMenu(s);
            m.Add(UI.Button(rc, "Back to the garage", new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(360, 56), () => { Flash(); onDone(); }, true, new Vector2(.5f, 0), 16));
        }

        // ------------------------------------------------------------------ Moss's garage
        static readonly (string name, string mat, string desc)[] Liveries = { ("T-42 Classic", "HY_taxi", "Gunmetal, silver and taxi orange."), ("Canal Teal", "HY_taxi_v1", "Moss found a tin of it in the canal."), ("Oxblood", "HY_taxi_v2", "For drivers who'd rather not show the stains.") };
        public static string LiveryMat(int i) => Liveries[Mathf.Clamp(i, 0, Liveries.Length - 1)].mat;
        static readonly Dictionary<string, string> MossTab = new()
        {
            ["paint"] = "Pick a colour. I've got eight tins and one of them is mostly rust.",
            ["up"] = "The real work happens under the panels. Engine, tyres, cells, that sort of thing.",
            ["crew"] = "Somebody should ride along with you. You talk to the dashboard otherwise.",
        };
        static readonly Dictionary<string, string> MossUp = new() { ["engine"] = "Engine's louder now. That's mostly the same thing as faster.", ["grip"] = "New rubber. Try to keep at least two of them on the road.", ["armor"] = "More plating. It won't make you a better driver, but it helps you survive being this one.", ["cells"] = "Fresh lift cells. You'll stay up longer, so please don't take that as a challenge.", ["boost"] = "Bigger nitro bottle. I've labelled it \"do not\" in three languages.", ["meter"] = "I adjusted the meter. Legally speaking, I adjusted nothing.", ["masks"] = "More holo-plates. Don't tell me whose faces they are." };
        static readonly Dictionary<string, string> MossCrew = new() { ["moss"] = "Me? Fine. Somebody has to fix it while you're still driving it.", ["kiki"] = "Kiki can talk to drones. Mostly she insults them, but it works.", ["vell"] = "Vell rides along. Best ears in the city for a fare.", ["nana"] = "Nana brings soup. You do NOT complain about the soup.", ["soo"] = "Soo. Fast, rude, very good. Don't let her drive." };

        public void Garage(string tab = "paint", string say = null)
        {
            Hud.I.Show(false); var s = Screen("left"); var S = Save.D;
            UI.Txt(s, "モス&娘  整備工場", UI.Jp, 16, UI.Hex("ff3ec4"), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, -26), new Vector2(400, 22));
            UI.Txt(s, "MOSS & DAUGHTERS", UI.PxB, 32, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, -50), new Vector2(600, 40), null, .14f);
            UI.Lbl(s, "Scrap", new Vector2(0, 1), new Vector2(26, -98), new Vector2(80, 14), null, TextAnchor.UpperLeft, 10); UI.Txt(s, "¢" + S.scrap, UI.Jp, 22, UI.Amber, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(100, -93), new Vector2(200, 26));
            UI.Lbl(s, "Rep", new Vector2(0, 1), new Vector2(26, -122), new Vector2(80, 14), null, TextAnchor.UpperLeft, 10); UI.Txt(s, S.rep.ToString(), UI.Jp, 22, UI.Cyan, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(100, -117), new Vector2(200, 26));
            var tabs = new[] { ("paint", "塗装", "Paint"), ("up", "調整", "Tuning"), ("crew", "仲間", "Crew") };
            var m = NewMenu(s); m.back = Title;
            for (int i = 0; i < tabs.Length; i++)
            {
                var (id, jp, en) = tabs[i]; bool on = id == tab;
                var b = UI.Button(s, en, new Vector2(0, 1), new Vector2(26, -170 - i * 42), new Vector2(240, 38), () => Garage(id), on, null, 13);
                b.label.rectTransform.anchoredPosition += new Vector2(46, 0);
                UI.Txt(b.transform, jp, UI.Jp, 15, on ? UI.Ink : UI.Hex("ff3ec4"), TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(14, 0), new Vector2(50, 30), new Vector2(0, .5f));
                UI.Lbl(b.transform, (i + 1).ToString(), new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(20, 14), on ? UI.Ink : UI.Dim, TextAnchor.MiddleRight, 10, new Vector2(1, .5f));
                m.Add(b);
            }
            var p = UI.Panel(s, new Vector2(1, 1), new Vector2(-26, -26), new Vector2(560, 860), null, new Vector2(1, 1)).rectTransform;
            var (_, tj, tn) = Array.Find(tabs, x => x.Item1 == tab);
            UI.Txt(p, tj, UI.Jp, 20, UI.Hex("ff3ec4"), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, -28), new Vector2(80, 26));
            UI.Txt(p, tn.ToUpperInvariant(), UI.PxB, 22, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(86, -30), new Vector2(400, 26), null, .16f);
            float y = -80;
            if (tab == "paint")
            {
                for (int i = 0; i < Liveries.Length; i++)
                {
                    int k = i; bool on = S.livery == i;
                    var b = UI.Button(p, Liveries[i].name, new Vector2(0, 1), new Vector2(22, y), new Vector2(516, 72), () => { S.livery = k; Save.Write(); Game.I.ApplyLivery(); Garage("paint", "Mind the wet paint."); }, on, null, 14, Liveries[i].desc);
                    m.Add(b); y -= 82;
                }
                m.onMove = i => { int li = i - tabs.Length; if (li >= 0 && li < Liveries.Length) Game.I.ApplyLivery(li); };
            }
            else if (tab == "up")
            {
                foreach (var u in D.Arr("UPGRADES"))
                {
                    string id = D.S(u, "id"); int lv = S.Up(id); var costs = D.L(D.G(u, "cost")); int max = (int)D.F(u, "max"); bool full = lv >= max; int cost = full ? 0 : (int)(double)costs[lv];
                    var b = UI.Button(p, D.S(u, "name"), new Vector2(0, 1), new Vector2(22, y), new Vector2(516, 48), () =>
                    {
                        if (full || S.scrap < cost) { Sfx.Play("hit", .3f, 1.6f); return; }
                        S.scrap -= cost; S.SetUp(id, lv + 1); Save.Write(); Sfx.Play("coin"); Garage("up", MossUp.TryGetValue(id, out var ml) ? ml : null);
                    }, false, null, 13);
                    b.label.rectTransform.anchoredPosition += new Vector2(60, 0);
                    UI.Txt(b.transform, new string('/', lv) + "<color=#efe6d830>" + new string('/', Mathf.Max(0, max - lv)) + "</color>", UI.PxB, 16, UI.Amber, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(16, 0), new Vector2(70, 30), new Vector2(0, .5f));
                    UI.Lbl(b.transform, full ? "MAX" : "¢" + cost, new Vector2(1, .5f), new Vector2(-16, 0), new Vector2(100, 14), full ? UI.Green : S.scrap >= cost ? UI.Amber : UI.Mag, TextAnchor.MiddleRight, 11, new Vector2(1, .5f));
                    m.Add(b); y -= 56;
                }
                UI.Txt(p, "Upgrades are permanent. Scrap comes from every night you drive, finished or not.", UI.Body, 18, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, y - 10), new Vector2(510, 60));
            }
            else
            {
                foreach (var c in D.Arr("CREW"))
                {
                    string id = D.S(c, "id"); bool open = S.CrewUnlocked(id), on = S.crew == id;
                    var b = UI.Button(p, open ? D.S(c, "name") : "Locked", new Vector2(0, 1), new Vector2(22, y), new Vector2(516, 100), () => { if (!open) { Sfx.Play("hit", .3f, 1.6f); return; } S.crew = id; Save.Write(); Garage("crew", MossCrew.TryGetValue(id, out var ml) ? ml : null); }, false, null, 16);
                    b.label.alignment = TextAnchor.UpperLeft; var lr = b.label.rectTransform; lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0, 1); lr.anchoredPosition = new Vector2(96, -12); lr.sizeDelta = new Vector2(400, 24);
                    var fb = UI.Img(b.transform, UI.Hex("120c1a"), new Vector2(0, .5f), new Vector2(14, 0), new Vector2(64, 80), new Vector2(0, .5f)); var pr = UI.Raw(fb.transform, Portraits.Get(id), new Vector2(.5f, .5f), Vector2.zero, new Vector2(64, 80)); pr.color = open ? Color.white : new Color(.2f, .2f, .25f);
                    UI.Lbl(b.transform, D.S(c, "role") + (on ? "  ·  ON SHIFT" : ""), new Vector2(0, 1), new Vector2(96, -38), new Vector2(400, 18), on ? UI.Green : UI.Dim, TextAnchor.UpperLeft, 12);
                    UI.Txt(b.transform, open ? D.S(c, "perk") : $"Needs {(int)D.F(c, "rep")} rep.", UI.Body, 17, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(96, -58), new Vector2(404, 40));
                    if (on) b.accent = UI.Green;
                    m.Add(b); y -= 108;
                }
            }
            float sy = 150;
            foreach (var (l, k) in new[] { ("TOP SPEED", 1 + S.Up("engine") * .04f), ("ACCELERATION", 1 + S.Up("engine") * .06f), ("GRIP", 1 + S.Up("grip") * .07f), ("LIFT TIME", 1 / (1 - S.Up("cells") * .12f)), ("HULL", (6 + S.Up("armor")) / 6f) })
            {
                UI.Lbl(p, l, new Vector2(0, 0), new Vector2(26, sy), new Vector2(200, 12), null, TextAnchor.LowerLeft, 10, new Vector2(0, 0));
                var bb = UI.Img(p, UI.Hex("05040a"), new Vector2(0, 0), new Vector2(250, sy + 2), new Vector2(280, 8), new Vector2(0, 0));
                UI.Img(bb.transform, UI.Paper, new Vector2(0, .5f), Vector2.zero, new Vector2(280 * Mathf.Clamp01(k / 1.6f * .8f), 8), new Vector2(0, .5f));
                sy -= 22;
            }
            var cr = Catalog.Crew(S.crew); var sk = D.O(D.G(cr, "skills")); string skl = "";
            foreach (var n in new[] { "CHARM", "TECH", "NERVE", "STREET" }) skl += $"<color={D.SkillCol(n)}>{n} {(sk != null && sk.TryGetValue(n, out var v) ? (int)(double)v : 0)}</color>   ";
            UI.Txt(p, skl, UI.Px, 11, UI.Paper, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(26, 26), new Vector2(520, 14), new Vector2(0, 0), .08f);
            m.Add(UI.Button(s, "< Back", new Vector2(1, 0), new Vector2(-612, 26), new Vector2(170, 56), Title, false, new Vector2(1, 0), 18));
            m.Add(UI.Button(s, "Start the night >", new Vector2(1, 0), new Vector2(-26, 26), new Vector2(400, 56), () => { Flash(); Game.I.NewNight(0); }, true, new Vector2(1, 0), 18));
            UI.Lbl(s, "Moss", new Vector2(.36f, 0), new Vector2(0, 90), new Vector2(600, 14), UI.Amber, TextAnchor.LowerCenter, 11, new Vector2(.5f, 0));
            var ml2 = UI.Txt(s, say ?? MossTab[tab], UI.Body, 24, UI.Paper, TextAnchor.UpperCenter, new Vector2(.36f, 0), new Vector2(0, 82), new Vector2(640, 64), new Vector2(.5f, 1));
            ml2.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .8f);
            m.Select(m.items[Array.FindIndex(tabs, x => x.Item1 == tab)]);
            Game.I.state = Game.State.Menu; Game.I.Orbit("garage");
        }

        // ------------------------------------------------------------------ street encounters: letterbox, subtitles, checks
        RectTransform enc; Text encName, encText; RectTransform encOpts, encRoll; Action encAdvance; Coroutine encCo;
        public void EncounterOpen(object ev, RunState run)
        {
            EncounterClose(); enc = UI.Fill(encLayer, "enc");
            var click = UI.Fill(enc, "click"); var ci = click.gameObject.AddComponent<Image>(); ci.color = Color.clear; var bt = click.gameObject.AddComponent<Button>(); bt.transition = Selectable.Transition.None; bt.onClick.AddListener(() => encAdvance?.Invoke());
            // cinematic: thin bars, the scene's title as a mono breadcrumb, the line on one glass slab low in frame
            var top = UI.Img(enc, Color.black, new Vector2(.5f, 1), Vector2.zero, new Vector2(4000, 84), new Vector2(.5f, 1)).rectTransform;
            var bot = UI.Img(enc, Color.black, new Vector2(.5f, 0), Vector2.zero, new Vector2(4000, 84), new Vector2(.5f, 0)).rectTransform;
            UI.Lbl(top, $"ENCOUNTER  /  {(D.S(ev, "title") ?? "").ToUpperInvariant()}", new Vector2(.5f, 0), new Vector2(-900, 30), new Vector2(900, 16), UI.Dim, TextAnchor.MiddleLeft, 11, new Vector2(0, .5f), .26f);
            UI.Txt(top, D.S(ev, "jp") ?? "", UI.Jp, 14, UI.Dim, TextAnchor.MiddleRight, new Vector2(.5f, 0), new Vector2(900, 30), new Vector2(300, 20), new Vector2(1, .5f));
            string tr = ""; foreach (var w in run.wares) tr += Catalog.WareName(w).ToUpperInvariant() + "    "; UI.Lbl(bot, tr, new Vector2(.5f, .5f), new Vector2(-900, 0), new Vector2(1800, 14), UI.Dim, TextAnchor.MiddleLeft, 10, new Vector2(0, .5f), .2f);
            var box = UI.Node(enc, "box", new Vector2(.5f, 0), new Vector2(0, 116), new Vector2(1180, 470), new Vector2(.5f, 0)); box.anchoredPosition = new Vector2(0, 30);
            encRoll = UI.Node(box, "roll", new Vector2(.5f, 1), Vector2.zero, new Vector2(700, 70), new Vector2(.5f, 1));
            var slab = UI.Panel(box, new Vector2(.5f, 1), new Vector2(0, -78), new Vector2(1040, 150), null, new Vector2(.5f, 1));
            var nameDot = UI.Img(slab.transform, UI.Amber, new Vector2(0, 1), new Vector2(34, -30), new Vector2(7, 7), new Vector2(0, .5f)); nameDot.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0); nameDot.name = "who";
            encName = UI.Txt(slab.transform, "", UI.Px, 11, UI.Dim, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(50, -30), new Vector2(900, 16), new Vector2(0, .5f), .24f);
            encText = UI.Txt(slab.transform, "", UI.Body, 27, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(34, -50), new Vector2(970, 90), null, 0, 1.1f);
            encOpts = UI.Node(box, "opts", new Vector2(.5f, 1), new Vector2(0, -246), new Vector2(1100, 220), new Vector2(.5f, 1));
        }
        public void EncounterClose() { if (encCo != null) StopCoroutine(encCo); encCo = null; encAdvance = null; if (enc != null) Destroy(enc.gameObject); enc = null; }
        public void EncounterLines((string who, string text)[] lines, object ev, Action done) { if (enc == null) return; foreach (Transform c in encOpts) Destroy(c.gameObject); encCo = StartCoroutine(EncLines(lines, ev, done)); }
        IEnumerator EncLines((string who, string text)[] lines, object ev, Action done)
        {
            var cast = D.O(D.G(ev, "cast"));
            foreach (var (who, text) in lines)
            {
                var c = cast != null && cast.TryGetValue(who, out var cc) ? cc : null;
                bool narr = who == "narr", inner = D.IsVoice(who) || D.Has(D.Obj("SKILLS"), who);
                string name = c != null ? D.S(c, "name") : narr ? "" : D.CastName(who); var col = UI.Hex(c != null ? D.S(c, "col") : D.CastCol(who));
                encName.text = name.ToUpperInvariant(); encName.color = UI.Dim; encText.color = narr ? UI.Dim : UI.Paper;
                var dot = encName.transform.parent.Find("who"); if (dot) { var di = dot.GetComponent<Image>(); di.enabled = !narr; di.color = inner ? col : UI.Amber; }
                float k = 0; bool skip = false; encAdvance = () => skip = true;
                while (k < text.Length) { if (skip) break; k += Time.deltaTime * 70; encText.text = text.Substring(0, Mathf.Min(text.Length, (int)k)); yield return null; }
                encText.text = text; skip = false;
                float hold = .7f + Mathf.Min(1.4f, text.Length * .014f), t = 0;
                while (t < hold && !skip) { t += Time.deltaTime; if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) skip = true; yield return null; }
            }
            encAdvance = null; encCo = null; done();
        }
        public void EncounterOpts(List<Encounters.Opt> opts, Action<Encounters.Opt> onPick)
        {
            if (enc == null) return; foreach (Transform c in encOpts) Destroy(c.gameObject);
            var mo = encOpts.gameObject.GetComponent<Menu>(); if (mo) Destroy(mo);
            var m = encOpts.gameObject.AddComponent<Menu>();
            for (int i = 0; i < opts.Count; i++)
            {
                var o = opts[i]; string tag = o.skill != null ? $"<color={D.SkillCol(o.skill)}>[{o.skill} {o.diff}]</color>  " : o.item != null ? $"<color=#ff5a1f>[{Catalog.WareName(o.item).ToUpperInvariant()}]</color>  " : "";
                var b = UI.Button(encOpts, "", new Vector2(.5f, 1), new Vector2(0, -i * 54), new Vector2(1040, 46), null, false, new Vector2(.5f, 1), 13);
                b.onClick = () =>
                {
                    foreach (Transform c in encOpts) Destroy(c.gameObject); Destroy(m);
                    encName.text = "YOU"; encName.color = UI.Dim; encText.text = o.text; encText.color = UI.Paper;
                    StartCoroutine(After(.65f, () => onPick(o)));
                };
                b.label.text = "";
                UI.Txt(b.transform, $"<color=#ecebe68f>{i + 1:00}</color>    {tag}{o.text}", UI.Body, 20, UI.Paper, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(20, 0), new Vector2(880, 44), new Vector2(0, .5f));
                if (o.skill != null) UI.Lbl(b.transform, $"{Mathf.RoundToInt(o.p * 100)}%", new Vector2(1, .5f), new Vector2(-18, 0), new Vector2(80, 14), UI.Dim, TextAnchor.MiddleRight, 12, new Vector2(1, .5f));
                m.Add(b);
            }
        }
        IEnumerator After(float t, Action a) { yield return new WaitForSeconds(t); a(); }
        public void EncounterRoll(Roll res, bool canReroll, Action<bool> cb) { if (enc != null) StartCoroutine(EncRollCo(res, canReroll, cb)); }
        IEnumerator EncRollCo(Roll res, bool canReroll, Action<bool> cb)
        {
            foreach (Transform c in encRoll) Destroy(c.gameObject);
            var p = UI.Panel(encRoll, new Vector2(.5f, 1), Vector2.zero, new Vector2(720, 72), UI.Hex(D.SkillCol(res.skill)), new Vector2(.5f, 1)).rectTransform;
            var dice = Dice.Make(p, new Vector2(16, -16)); var sum = UI.Txt(p, $"<color={D.SkillCol(res.skill)}>{res.skill}</color> vs {res.diff}", UI.Px, 14, UI.Paper, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(126, 0), new Vector2(580, 30), new Vector2(0, .5f), .06f);
            for (int n = 0; n < 15; n++) { dice.Show(UnityEngine.Random.Range(1, 7), UnityEngine.Random.Range(1, 7), true); Sfx.Play("tick", .3f, 1.3f); yield return new WaitForSeconds(.065f); }
            dice.Show(res.d1, res.d2, false); int tot = res.d1 + res.d2 + res.sk;
            sum.text = $"<color={D.SkillCol(res.skill)}>{res.skill}</color> {res.d1}+{res.d2}{(res.sk != 0 ? $" {(res.sk >= 0 ? "+" : "-")}{Mathf.Abs(res.sk)}" : "")}{(res.broth ? " +2 BROTH" : "")} = {tot} vs {res.diff}   {(res.win ? "<color=#ecebe6>SUCCESS</color>" : "<color=#ff5a1f>FAILURE</color>")}";
            Sfx.Play(res.win ? "chime" : "hit", .6f);
            if (canReroll)
            {
                bool? answer = null; var m = encOpts.gameObject.AddComponent<Menu>();
                m.Add(UI.Button(encOpts, "Reroll · fuzzy dice", new Vector2(.5f, 1), new Vector2(-170, 0), new Vector2(320, 46), () => answer = true, true, new Vector2(.5f, 1), 13));
                m.Add(UI.Button(encOpts, "Accept", new Vector2(.5f, 1), new Vector2(170, 0), new Vector2(320, 46), () => answer = false, false, new Vector2(.5f, 1), 13));
                while (answer == null) yield return null;
                foreach (Transform c in encOpts) Destroy(c.gameObject); Destroy(m);
                if (p) Destroy(p.gameObject); cb(answer.Value);
            }
            else { yield return new WaitForSeconds(1.3f); if (p) Destroy(p.gameObject); cb(false); }
        }
        public void EncounterShop(List<Encounters.ShopItem> items, bool clean, Func<Encounters.ShopItem, bool> onBuy, Action onDone)
        {
            if (enc == null) return; foreach (Transform c in encOpts) Destroy(c.gameObject);
            var m = encOpts.gameObject.AddComponent<Menu>(); m.horizontal = true;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i]; var col = it.kind == "mod" ? UI.Hex(Catalog.TagCol.TryGetValue(it.mod.tag, out var h) ? h : "#ff5a1f") : UI.Amber;
                var b = UI.Button(encOpts, "", new Vector2(.5f, 1), new Vector2(-405 + i * 270, 40), new Vector2(256, 176), null, false, new Vector2(.5f, 1)); b.label.text = ""; b.accent = col;
                UI.Lbl(b.transform, it.kind == "mod" ? it.mod.tag + (clean ? "" : " · HOT") : "TRUNK", new Vector2(0, 1), new Vector2(16, -16), new Vector2(230, 12), col, TextAnchor.UpperLeft, 10);
                UI.Txt(b.transform, it.kind == "mod" ? it.mod.name : Catalog.WareName(it.ware), UI.PxB, 14, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(16, -34), new Vector2(228, 40), null, .08f);
                UI.Txt(b.transform, it.kind == "mod" ? it.mod.desc : Catalog.WareDesc(it.ware), UI.Body, 15, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(16, -76), new Vector2(228, 64));
                var price = UI.Txt(b.transform, "¢" + it.price, UI.Jp, 20, UI.Amber, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-14, 10), new Vector2(120, 24), new Vector2(1, 0));
                b.onClick = () => { if (it.sold) return; if (onBuy(it)) { it.sold = true; price.text = "SOLD"; b.img.color = new Color(1, 1, 1, .4f); } };
                m.Add(b);
            }
            m.Add(UI.Button(encOpts, "\"That's everything, thanks.\"", new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(520, 46), () => { foreach (Transform c in encOpts) Destroy(c.gameObject); Destroy(m); onDone(); }, false, new Vector2(.5f, 1), 13));
        }
        public void EncounterEnd(Action cb)
        {
            if (enc == null) return; foreach (Transform c in encOpts) Destroy(c.gameObject);
            var m = encOpts.gameObject.AddComponent<Menu>();
            m.Add(UI.Button(encOpts, "Continue", new Vector2(.5f, 1), Vector2.zero, new Vector2(260, 46), () => { Destroy(m); foreach (Transform c in encOpts) Destroy(c.gameObject); cb(); }, true, new Vector2(.5f, 1), 14));
        }
    }
}
