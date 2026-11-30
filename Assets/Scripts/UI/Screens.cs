using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// Every screen outside the drive: title, Moss's garage (crew, upgrades, livery, records), story scenes with painted
    /// portraits, the district brief, the mod pick, the Salesman, the pit and route choice, results and pause.
    /// One canvas owns them all, plus the HUD.
    /// </summary>
    public class Screens : MonoBehaviour
    {
        public static Screens I;
        public Canvas canvas; RectTransform root, layer; CanvasGroup fade; float fadeT;
        readonly Dictionary<string, bool> sides = new(); Action sceneDone; (string who, string line)[] sceneLines; int sceneI; float typed; Text sceneName, sceneText, sceneHint; RawImage scenePortL, scenePortR; RectTransform sceneBox;
        static readonly string[] Thoughts =
        {
            "You haven't slept since the Bloom arrived. Eleven years. You stopped missing it.",
            "If you watch long enough, you can see the vines grow. Not much, but enough.",
            "Every fare is somebody's whole night. Try not to ruin it.",
            "The meter ticks like a second heart. Yours is slower.",
            "Somewhere up in the Spire, someone is deciding what morning means.",
            "Rain on the canopy. The only applause this city gives.",
        };
        public static string Thought(int i) => Thoughts[((i % Thoughts.Length) + Thoughts.Length) % Thoughts.Length];

        public static Screens Create()
        {
            UI.Init();
            var go = new GameObject("UI"); DontDestroyOnLoad(go); I = go.AddComponent<Screens>(); I.Build(); return I;
        }
        void Build()
        {
            var cgo = new GameObject("Canvas"); cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var sc = cgo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
            cgo.AddComponent<GraphicRaycaster>();
            if (FindFirstObjectByType<EventSystem>() == null) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>(); DontDestroyOnLoad(es); }
            root = (RectTransform)cgo.transform;
            Hud.Create(root);
            layer = UI.Fill(root, "Screens");
            var f = UI.Fill(root, "Fade"); var fi = f.gameObject.AddComponent<Image>(); fi.color = Color.black; fi.raycastTarget = false; fade = f.gameObject.AddComponent<CanvasGroup>(); fade.alpha = 0; fade.blocksRaycasts = false;
        }
        void Clear() { foreach (Transform c in layer) Destroy(c.gameObject); sceneDone = null; }
        RectTransform Screen(bool dim = true)
        {
            Clear(); var s = UI.Fill(layer, "Screen");
            if (dim) { var d = s.gameObject.AddComponent<Image>(); d.color = new Color(.02f, .01f, .04f, .55f); d.raycastTarget = false; }
            return s;
        }
        // verification helpers (capture mode)
        public void PressFirst() { var m = layer.GetComponentInChildren<Menu>(); if (m != null && m.items.Count > 0) m.items[0].act?.Invoke(); }
        public void SkipScene() { if (sceneLines == null) return; sceneLines = null; var d = sceneDone; sceneDone = null; d?.Invoke(); }
        public void Flash(float secs = .6f) { fadeT = secs; fade.alpha = 1; }
        void Update()
        {
            if (fadeT > 0) { fadeT -= Time.unscaledDeltaTime; fade.alpha = Mathf.Clamp01(fadeT / .6f); }
            if (sceneLines != null) SceneTick();
        }

        // ------------------------------------------------------------------ menu helpers
        Menu NewMenu(Transform parent, bool horiz = false) { var m = parent.gameObject.AddComponent<Menu>(); m.horizontal = horiz; return m; }
        Menu.Item Button(Menu m, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Action act, string sub = null, Color? col = null)
        {
            var bg = UI.Img(parent, UI.Ink, anchor, pos, size); var rt = bg.rectTransform;
            var frame = UI.Img(rt, new Color(1, 1, 1, .12f), new Vector2(0, .5f), Vector2.zero, new Vector2(4, size.y), new Vector2(0, .5f));
            var t = UI.Txt(rt, label, UI.Label, 26, UI.White, sub == null ? TextAnchor.MiddleLeft : TextAnchor.UpperLeft, new Vector2(0, .5f), new Vector2(26, sub == null ? 0 : 14), new Vector2(size.x - 40, size.y), new Vector2(0, .5f));
            Text st = null; if (sub != null) st = UI.Txt(rt, sub, UI.Text_, 20, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, .5f), new Vector2(26, -16), new Vector2(size.x - 40, size.y), new Vector2(0, .5f));
            var it = m.Add(rt, bg, t, act, st); it.frame = frame; if (col != null) m.hi = col.Value; return it;
        }
        Text Header(Transform s, string jp, string en, string sub)
        {
            UI.Txt(s, jp, UI.Jp, 26, UI.Pink, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(70, -54), new Vector2(900, 34));
            var t = UI.Txt(s, en, UI.Label, 64, UI.White, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(66, -86), new Vector2(1400, 80));
            if (sub != null) UI.Txt(s, sub, UI.Text_, 24, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(70, -164), new Vector2(1100, 40));
            return t;
        }
        void Counters(Transform s)
        {
            var p = UI.Panel(s, new Vector2(1, 1), new Vector2(-50, -50), new Vector2(330, 92), UI.Amber);
            UI.Txt(p, "SCRAP", UI.Label, 16, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, -14), new Vector2(140, 20));
            UI.Txt(p, $"¢{Save.D.scrap}", UI.Big, 40, UI.Gold, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, -34), new Vector2(160, 48));
            UI.Txt(p, "REP", UI.Label, 16, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(200, -14), new Vector2(120, 20));
            UI.Txt(p, $"{Save.D.rep}", UI.Big, 40, UI.Cyan, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(200, -34), new Vector2(120, 48));
        }
        void Talker(Transform s, string id, string line, Vector2 anchor, Vector2 pos)
        {
            var p = UI.Panel(s, anchor, pos, new Vector2(760, 150), new Color(1, 1, 1, .1f));
            var acc = UI.Hex(Crew.ColorOf(id)); UI.Img(p, acc, new Vector2(0, 0), Vector2.zero, new Vector2(5, 150), new Vector2(0, 0));
            var fp = UI.Panel(p, new Vector2(0, .5f), new Vector2(18, 0), new Vector2(122, 122), new Color(1, 1, 1, .2f), new Vector2(0, .5f), UI.InkSolid);
            UI.Raw(fp, Crew.PortraitOf(id), new Vector2(.5f, .5f), Vector2.zero, new Vector2(114, 114));
            UI.Txt(p, Crew.NameOf(id), UI.Label, 18, acc, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(160, -16), new Vector2(580, 24), new Vector2(0, 1));
            UI.Txt(p, line, UI.Text_, 24, UI.White, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(160, -46), new Vector2(580, 100), new Vector2(0, 1));
        }

        // ------------------------------------------------------------------ title
        public void Title()
        {
            Hud.I.Show(false); var s = Screen(false);
            var shade = s.gameObject.AddComponent<Image>(); shade.color = new Color(.02f, .01f, .04f, .25f); shade.raycastTarget = false;
            UI.Txt(s, "夜 勤", UI.Jp, 60, UI.Pink, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(150, 250), new Vector2(600, 80), new Vector2(0, .5f));
            var t = UI.Txt(s, "NIGHT SHIFT", UI.Label, 150, UI.Gold, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(140, 140), new Vector2(1600, 170), new Vector2(0, .5f));
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(1, .3f, .5f, .5f); o.effectDistance = new Vector2(4, -4);
            UI.Txt(s, "The last licensed lift-cab in the lower city. Five districts, one night, and a Spire that wants it quiet by dawn.", UI.Text_, 28, UI.White, TextAnchor.UpperLeft, new Vector2(0, .5f), new Vector2(150, 50), new Vector2(1000, 80), new Vector2(0, .5f));
            var m = NewMenu(s);
            Button(m, s, new Vector2(0, .5f), new Vector2(150, -90), new Vector2(460, 64), "START", () => { Flash(); Garage(); });
            Button(m, s, new Vector2(0, .5f), new Vector2(150, -166), new Vector2(460, 64), "SETTINGS", () => Settings(Title));
            Button(m, s, new Vector2(0, .5f), new Vector2(150, -242), new Vector2(460, 64), "QUIT", Application.Quit);
            UI.Txt(s, "ARROWS / MOUSE TO CHOOSE   ·   ENTER TO CONFIRM", UI.Label, 16, UI.Dim, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(150, 50), new Vector2(900, 24), new Vector2(0, 0));
            Game.I.state = Game.State.Title; Game.I.Orbit(true);
        }

        void Settings(Action back)
        {
            var s = Screen(); Header(s, "設定", "SETTINGS", null);
            var m = NewMenu(s); m.back = back;
            string Q() => new[] { "LOW", "HIGH", "ULTRA" }[Mathf.Clamp(Save.D.quality, 0, 2)];
            Menu.Item qi = null, vi = null, mi = null;
            qi = Button(m, s, new Vector2(0, 1), new Vector2(70, -240), new Vector2(620, 64), "QUALITY  " + Q(), () => { Save.D.quality = (Save.D.quality + 1) % 3; Look.I.SetQuality(Save.D.quality); qi.label.text = "QUALITY  " + Q(); Save.Write(); });
            vi = Button(m, s, new Vector2(0, 1), new Vector2(70, -316), new Vector2(620, 64), $"VOLUME  {Mathf.RoundToInt(Save.D.volume * 100)}%", () => { Save.D.volume = Save.D.volume >= 1 ? 0 : Mathf.Round((Save.D.volume + .2f) * 10) / 10; vi.label.text = $"VOLUME  {Mathf.RoundToInt(Save.D.volume * 100)}%"; Save.Write(); });
            mi = Button(m, s, new Vector2(0, 1), new Vector2(70, -392), new Vector2(620, 64), "MUSIC  " + (Save.D.music ? "ON" : "OFF"), () => { Save.D.music = !Save.D.music; mi.label.text = "MUSIC  " + (Save.D.music ? "ON" : "OFF"); Save.Write(); });
            Button(m, s, new Vector2(0, 1), new Vector2(70, -488), new Vector2(620, 64), "BACK", back);
        }

        // ------------------------------------------------------------------ garage
        public void Garage(int tab = 0)
        {
            Hud.I.Show(false); var s = Screen(false);
            var shade = UI.Img(s, new Color(.02f, .01f, .04f, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(820, 2000), new Vector2(0, .5f));
            Header(s, "モス&娘  整備工場", "MOSS & DAUGHTERS", "Cabs rebuilt from cabs. The daughters are mostly a branding decision.");
            Counters(s);
            var m = NewMenu(s);
            string[] tabs = { "START THE NIGHT", "CREW", "UPGRADES", "LIVERY", "RECORDS", "TITLE" };
            string[] subs = { "Five districts. Then the Spire.", $"On shift: {Crew.OnShift.name}", "Spend scrap on the cab", "Pick your paint", "The story so far", "Back to the title" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                Button(m, s, new Vector2(0, 1), new Vector2(70, -230 - i * 92), new Vector2(560, 80), tabs[i], () =>
                {
                    if (k == 0) { Flash(); Game.I.NewNight(); }
                    else if (k == 1) Crews(); else if (k == 2) Upgrades(); else if (k == 3) Livery(); else if (k == 4) Records(); else { Flash(); Title(); }
                }, subs[i]);
            }
            m.sel = tab; m.back = Title;
            var c = Crew.OnShift; var r = new Rng(Save.D.runs * 13 + Time.frameCount);
            Talker(s, c.id, r.Pick(c.hello), new Vector2(1, 0), new Vector2(-50, 50));
            Game.I.state = Game.State.Menu; Game.I.Orbit(true);
        }

        void Crews()
        {
            var s = Screen(); Header(s, "仲間", "CREW", "Whoever's on shift rides along on the radio, with a perk."); Counters(s);
            var m = NewMenu(s); m.back = () => Garage(1);
            for (int i = 0; i < Crew.All.Length; i++)
            {
                var c = Crew.All[i]; bool open = Save.D.CrewUnlocked(c.id);
                var it = Button(m, s, new Vector2(0, 1), new Vector2(70, -230 - i * 132), new Vector2(1180, 120), (open ? c.name : "LOCKED") + (Save.D.crew == c.id ? "   <color=#5affb0>ON SHIFT</color>" : ""),
                    () => { Save.D.crew = c.id; Save.Write(); Crews(); }, open ? $"{c.role}  ·  {c.perk}" : $"{c.role}  ·  needs {c.rep} rep");
                it.locked = !open; it.label.rectTransform.anchoredPosition += new Vector2(130, 0); it.sub.rectTransform.anchoredPosition += new Vector2(130, 0);
                var fp = UI.Panel(it.rt, new Vector2(0, .5f), new Vector2(18, 0), new Vector2(100, 100), new Color(1, 1, 1, .15f), new Vector2(0, .5f), UI.InkSolid);
                var pr = UI.Raw(fp, c.Portrait, new Vector2(.5f, .5f), Vector2.zero, new Vector2(92, 92)); pr.color = open ? Color.white : new Color(.15f, .15f, .2f);
            }
        }

        void Upgrades()
        {
            var s = Screen(); Header(s, "整備", "UPGRADES", "Permanent. Paid in scrap from the nights you survive (or don't)."); Counters(s);
            var m = NewMenu(s); m.back = () => Garage(2);
            for (int i = 0; i < Upgrade.All.Length; i++)
            {
                var u = Upgrade.All[i]; int lv = Save.D.Up(u.id); bool max = lv >= u.cost.Length; int cost = max ? 0 : u.cost[lv];
                string pips = ""; for (int k = 0; k < u.cost.Length; k++) pips += k < lv ? "■ " : "□ ";
                var it = Button(m, s, new Vector2(0, 1), new Vector2(70, -230 - i * 96), new Vector2(1180, 86), $"{u.name}   <color=#ffd36a>{pips}</color>",
                    () => { if (max || Save.D.scrap < cost) { Sfx.Play("hit", .5f, 1.4f); return; } Save.D.scrap -= cost; Save.D.SetUp(u.id, lv + 1); Save.Write(); Sfx.Play("coin"); var sel = m.sel; Upgrades(); }, u.desc + (max ? "   ·   MAXED" : $"   ·   ¢{cost}"));
                if (!max && Save.D.scrap < cost) it.sub.color = new Color(1, .4f, .4f, .8f);
            }
        }

        static readonly (string name, string mat)[] Liveries = { ("T-42  YELLOW", "T3_Body"), ("CANAL TEAL", "T3_Body_v1"), ("OXBLOOD", "T3_Body_v2") };
        void Livery()
        {
            var s = Screen(false); UI.Img(s, new Color(.02f, .01f, .04f, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(820, 2000), new Vector2(0, .5f));
            Header(s, "塗装", "LIVERY", "Moss has three tins. One of them is mostly rust."); Counters(s);
            var m = NewMenu(s); m.back = () => Garage(3);
            for (int i = 0; i < Liveries.Length; i++)
            {
                int k = i;
                Button(m, s, new Vector2(0, 1), new Vector2(70, -230 - i * 92), new Vector2(560, 80), Liveries[i].name + (Save.D.livery == i ? "   <color=#5affb0>FITTED</color>" : ""), () => { Save.D.livery = k; Save.Write(); Game.I.ApplyLivery(); Livery(); });
            }
            m.onMove = i => { Game.I.ApplyLivery(i); };
        }
        public static string LiveryMat(int i) => Liveries[Mathf.Clamp(i, 0, Liveries.Length - 1)].mat;

        void Records()
        {
            var s = Screen(); Header(s, "記録", "RECORDS", null); Counters(s);
            var d = Save.D;
            UI.Txt(s, $"NIGHTS DRIVEN   <color=#ffd36a>{d.runs}</color>\nDAWNS SEEN   <color=#5affb0>{d.wins}</color>\nFURTHEST DISTRICT   <color=#3ad6ff>{d.bestDistrict}</color>\nBEST NIGHT   <color=#ff5a5a>¢{d.bestCred}</color>\nDRONES DOWNED   <color=#ff4fa0>{d.totalTakedowns}</color>",
                UI.Label, 30, UI.White, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(70, -240), new Vector2(1000, 400));
            var m = NewMenu(s); m.back = () => Garage(4);
            Button(m, s, new Vector2(0, 0), new Vector2(70, 80), new Vector2(400, 64), "BACK", () => Garage(4));
        }

        // ------------------------------------------------------------------ loading + story
        public void Loading(string name, string jp, string tag)
        {
            Hud.I.Show(false); var s = Screen(false); var b = s.gameObject.AddComponent<Image>(); b.color = UI.InkSolid;
            UI.Txt(s, jp, UI.Jp, 40, UI.Pink, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 90), new Vector2(1200, 60));
            UI.Txt(s, name, UI.Label, 90, UI.Gold, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 0), new Vector2(1800, 110));
            UI.Txt(s, tag, UI.Text_, 28, UI.Dim, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, -80), new Vector2(1400, 40));
            UI.Txt(s, "LOADING THE DISTRICT...", UI.Label, 18, UI.Dim, TextAnchor.LowerCenter, new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(800, 30));
        }
        public void Loaded() { Flash(.5f); }

        public void Scene((string who, string line)[] lines, Action done)
        {
            Hud.I.Show(false); var s = Screen();
            sceneBox = UI.Panel(s, new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(1500, 280), UI.Amber);
            scenePortL = UI.Raw(s, null, new Vector2(.5f, 0), new Vector2(-560, 360), new Vector2(300, 300), new Vector2(.5f, 0));
            scenePortR = UI.Raw(s, null, new Vector2(.5f, 0), new Vector2(560, 360), new Vector2(300, 300), new Vector2(.5f, 0));
            sceneName = UI.Txt(sceneBox, "", UI.Label, 30, UI.Gold, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -26), new Vector2(1400, 40), new Vector2(0, 1));
            sceneText = UI.Txt(sceneBox, "", UI.Text_, 36, UI.White, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -80), new Vector2(1420, 180), new Vector2(0, 1));
            sceneHint = UI.Txt(sceneBox, "ENTER  NEXT     ESC  SKIP", UI.Label, 16, UI.Dim, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-30, 20), new Vector2(600, 24), new Vector2(1, 0));
            var click = s.gameObject.AddComponent<Button>(); click.transition = Selectable.Transition.None; var img = s.GetComponent<Image>(); img.raycastTarget = true; click.onClick.AddListener(SceneAdvance);
            sides.Clear(); sceneLines = lines; sceneI = 0; typed = 0; sceneDone = done; ShowLine();
            Game.I.state = Game.State.Menu;
        }
        void ShowLine()
        {
            var (who, line) = sceneLines[sceneI]; var col = UI.Hex(Crew.ColorOf(who));
            sceneName.text = Crew.NameOf(who); sceneName.color = col; typed = 0;
            if (!sides.ContainsKey(who)) sides[who] = sides.Count % 2 == 0;
            bool left = sides[who];
            var tex = Crew.PortraitOf(who);
            if (left) { scenePortL.texture = tex; scenePortL.color = Color.white; if (scenePortR.texture != null) scenePortR.color = new Color(.35f, .3f, .45f); }
            else { scenePortR.texture = tex; scenePortR.color = Color.white; if (scenePortL.texture != null) scenePortL.color = new Color(.35f, .3f, .45f); }
            Sfx.Play("tick", .6f, .8f);
        }
        void SceneTick()
        {
            var line = sceneLines[sceneI].line; typed += Time.unscaledDeltaTime * 55; int n = Mathf.Min(line.Length, (int)typed);
            sceneText.text = line.Substring(0, n) + (n < line.Length ? "<color=#00000000>" + line.Substring(n) + "</color>" : "");
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.KeypadEnter)) SceneAdvance();
            else if (Input.GetKeyDown(KeyCode.Escape)) { sceneI = sceneLines.Length - 1; typed = 9999; SceneAdvance(); }
        }
        void SceneAdvance()
        {
            if (sceneLines == null) return;
            if (typed < sceneLines[sceneI].line.Length) { typed = 9999; return; }
            sceneI++;
            if (sceneI >= sceneLines.Length) { sceneLines = null; var d = sceneDone; sceneDone = null; d?.Invoke(); return; }
            ShowLine();
        }

        public void Brief(Run r)
        {
            var s = Screen(); var t = r.theme;
            var p = UI.Panel(s, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1100, 600), UI.Amber);
            UI.Txt(p, r.boss ? "THE FINALE" : $"DISTRICT {r.district + 1} / {Run.Districts}", UI.Label, 22, UI.Pink, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -36), new Vector2(1000, 30));
            UI.Txt(p, t.jp, UI.Jp, 34, UI.Pink, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -76), new Vector2(1000, 44));
            UI.Txt(p, t.name, UI.Label, 76, UI.Gold, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -122), new Vector2(1060, 90));
            UI.Txt(p, t.tag, UI.Text_, 28, UI.White, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -222), new Vector2(1000, 40));
            string goal = r.boss ? "Ram the 4 shield pylons, then hit the Warden's core 3 times before dawn." : $"Earn <color=#ff5a5a>¢{r.quota}</color> before curfew in <color=#3ad6ff>{Mathf.RoundToInt(r.clockMax / 60)}:{Mathf.RoundToInt(r.clockMax % 60):00}</color>, then reach the gate.";
            UI.Txt(p, goal, UI.Text_, 30, UI.White, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -300), new Vector2(980, 90));
            string mods = Mods.owned.Count == 0 ? "No mods yet." : string.Join("   ", Mods.owned.ConvertAll(id => { var md = Mods.Get(id); return $"<color=#{Mods.TagColor[md.tag]}>{md.name}</color>"; }));
            UI.Txt(p, "MODS   " + mods, UI.Label, 18, UI.Dim, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -410), new Vector2(1000, 80));
            UI.Txt(p, $"HULL  <color=#ffd36a>{new string('■', r.hull)}{new string('□', Mathf.Max(0, r.hullMax - r.hull))}</color>     CREDIT  <color=#ff5a5a>¢{r.cred}</color>", UI.Label, 22, UI.White, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -470), new Vector2(1000, 30));
            var m = NewMenu(s);
            Button(m, p, new Vector2(.5f, 0), new Vector2(0, 40), new Vector2(420, 64), "      DRIVE  ▸", () => { Clear(); Hud.I.Show(true); Hud.I.BuildMap(City.I); r.Go(); }, null, UI.Green);
        }

        // ------------------------------------------------------------------ between districts
        public void ModPick(Run r, List<Mod> offer, bool late)
        {
            Hud.I.Show(false); var s = Screen();
            Header(s, "改造", late ? "LATE AT THE GATE" : "PICK A MOD", late ? "Curfew caught you. Fewer offers tonight." : "Three of a tag unlocks its set bonus.");
            var m = NewMenu(s, true);
            float w = 470, gap = 30, x0 = -(offer.Count - 1) * (w + gap) / 2;
            string[] rar = { "STREET", "CHROME", "BLACK MARKET" }; string[] rcol = { "c8c8d0", "3ad6ff", "c84cff" };
            for (int i = 0; i < offer.Count; i++)
            {
                var md = offer[i]; var tc = UI.Hex(Mods.TagColor[md.tag]);
                var it = Button(m, s, new Vector2(.5f, .5f), new Vector2(x0 + i * (w + gap), -20), new Vector2(w, 460), "", () => { Mods.Add(md.id); r.ApplyStats(); Flash(.3f); r.AfterPick(); }, null, tc);
                UI.Img(it.rt, tc, new Vector2(.5f, 1), Vector2.zero, new Vector2(w, 10), new Vector2(.5f, 1));
                UI.Txt(it.rt, $"<color=#{rcol[md.rarity]}>{rar[md.rarity]}</color>   ·   <color=#{Mods.TagColor[md.tag]}>{md.tag}</color>   {Mods.Count(md.tag)}/3", UI.Label, 18, UI.White, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -40), new Vector2(w - 40, 26));
                UI.Txt(it.rt, md.name, UI.Label, 40, UI.White, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -110), new Vector2(w - 40, 110));
                UI.Txt(it.rt, md.desc, UI.Text_, 28, UI.Dim, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -240), new Vector2(w - 60, 160));
                UI.Txt(it.rt, $"{i + 1}", UI.Label, 22, UI.Dim, TextAnchor.LowerCenter, new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(60, 30));
            }
            if (r.rerolls > 0) UI.Txt(s, $"R  REROLL ({r.rerolls})", UI.Label, 20, UI.Gold, TextAnchor.LowerCenter, new Vector2(.5f, 0), new Vector2(0, 70), new Vector2(600, 30));
            var rr = s.gameObject.AddComponent<KeyAction>(); rr.key = KeyCode.R; rr.act = () => { if (r.rerolls <= 0) return; r.rerolls--; ModPick(r, Mods.Offer(r.r, offer.Count, r.district), late); };
        }

        public void Salesman(Run r, Action next)
        {
            var s = Screen(); Header(s, "取引", "THE SALESMAN", "Power now. A price later.");
            var rng = new Rng(r.seed + r.district * 7);
            Talker(s, "salesman", rng.Pick(Deal.Pitch), new Vector2(.5f, 1), new Vector2(0, -230));
            var pool = new List<Deal>(Deal.All); pool.RemoveAll(d => r.Has(d.id));
            var m = NewMenu(s, true);
            for (int i = 0; i < 2 && pool.Count > 0; i++)
            {
                var d = rng.Pick(pool); pool.Remove(d);
                var it = Button(m, s, new Vector2(.5f, .5f), new Vector2(-260 + i * 520, -110), new Vector2(480, 300), "", () => { r.TakeDeal(d.id); Sfx.Play("boom", .5f, 1.4f); next(); }, null, UI.Hex("c84cff"));
                UI.Txt(it.rt, d.name, UI.Label, 34, UI.White, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -30), new Vector2(440, 50));
                UI.Txt(it.rt, "<color=#5affb0>+</color> " + d.boon, UI.Text_, 26, UI.Green, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -110), new Vector2(420, 70));
                UI.Txt(it.rt, "<color=#ff5a5a>−</color> " + d.cost, UI.Text_, 26, UI.Hex("ff7a7a"), TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -190), new Vector2(420, 70));
            }
            Button(m, s, new Vector2(.5f, 0), new Vector2(0, 90), new Vector2(420, 64), "WALK AWAY", next);
            m.back = next;
        }

        public void Pit(Run r, List<City.Theme> opts)
        {
            var s = Screen(); Header(s, "ピット", "MOSS'S PIT", $"Hull patched: {new string('■', r.hull)}{new string('□', Mathf.Max(0, r.hullMax - r.hull))}   ·   Credit ¢{r.cred}");
            var moss = Crew.Get("moss"); Talker(s, "moss", new Rng(r.seed + r.district).Pick(moss.pit), new Vector2(.5f, 1), new Vector2(0, -230));
            UI.Txt(s, opts.Count > 1 ? "WHERE TO NEXT?" : "THE SPIRE IS WAITING", UI.Label, 26, UI.Gold, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 30), new Vector2(1200, 40));
            var m = NewMenu(s, true);
            for (int i = 0; i < opts.Count; i++)
            {
                var t = opts[i]; float x = opts.Count == 1 ? 0 : -300 + i * 600;
                var it = Button(m, s, new Vector2(.5f, .5f), new Vector2(x, -160), new Vector2(560, 260), "", () => { Flash(); r.StartDistrict(t); }, null, t.key == "spire" ? UI.Pink : UI.Cyan);
                UI.Txt(it.rt, t.jp, UI.Jp, 30, UI.Pink, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -26), new Vector2(520, 40));
                UI.Txt(it.rt, t.name, UI.Label, 44, UI.White, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -70), new Vector2(540, 60));
                UI.Txt(it.rt, t.tag, UI.Text_, 26, UI.Dim, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -140), new Vector2(500, 90));
            }
        }

        public void Results(Run r, bool won)
        {
            Hud.I.Show(false); var s = Screen();
            UI.Txt(s, won ? "夜明け" : "廃車", UI.Jp, 40, UI.Pink, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -120), new Vector2(1200, 50));
            UI.Txt(s, won ? "DAWN" : "WRECKED", UI.Label, 120, won ? UI.Gold : UI.Red, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -210), new Vector2(1600, 140));
            UI.Txt(s, won ? "The Warden fell. The lower city wakes up loud." : $"Ended in {(r.theme != null ? r.theme.name : "the city")}, district {r.district + 1} of {Run.Districts}.", UI.Text_, 30, UI.White, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -300), new Vector2(1400, 40));
            var p = UI.Panel(s, new Vector2(.5f, .5f), new Vector2(0, -60), new Vector2(900, 360), UI.Amber);
            UI.Txt(p, $"CREDIT EARNED   <color=#ff5a5a>¢{r.cred}</color>\nJOBS DONE   <color=#ffd36a>{r.jobsDone}</color>\nDRONES DOWNED   <color=#ff4fa0>{r.takedowns}</color>\nSTYLE   <color=#3ad6ff>{Mathf.RoundToInt(Style.total):N0}</color>\n\nSCRAP  <color=#ffd36a>+{r.scrapEarned}</color>      REP  <color=#3ad6ff>+{r.repEarned}</color>",
                UI.Label, 30, UI.White, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -40), new Vector2(860, 320));
            var m = NewMenu(s);
            Button(m, s, new Vector2(.5f, 0), new Vector2(0, 90), new Vector2(460, 64), "BACK TO THE GARAGE", () => { Flash(); Game.I.EndNight(); });
        }

        // ------------------------------------------------------------------ pause
        public void Pause(bool on)
        {
            if (!on) { Clear(); Hud.I.Show(true); return; }
            var s = Screen(); Header(s, "一時停止", "PAUSED", Run.I != null && Run.I.theme != null ? Run.I.theme.name : null);
            var m = NewMenu(s); m.back = () => Game.I.TogglePause();
            Button(m, s, new Vector2(0, 1), new Vector2(70, -240), new Vector2(560, 64), "RESUME", () => Game.I.TogglePause());
            Button(m, s, new Vector2(0, 1), new Vector2(70, -316), new Vector2(560, 64), "SETTINGS", () => Settings(() => Pause(true)));
            Button(m, s, new Vector2(0, 1), new Vector2(70, -392), new Vector2(560, 64), "ABANDON THE NIGHT", () => { Time.timeScale = 1; Game.I.Abandon(); });
            Button(m, s, new Vector2(0, 1), new Vector2(70, -468), new Vector2(560, 64), "QUIT", Application.Quit);
            UI.Txt(s, "DRIVE  WASD     DRIFT  SPACE     BOOST  SHIFT     LIFT OFF / LAND  E     CLIMB / DIVE  SPACE / C     CAMERA  V\nStop beside amber hails to pick up fares. Drive through blue, pink and red beacons. Fill the quota, reach the gate.",
                UI.Label, 18, UI.Dim, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(70, 60), new Vector2(1700, 60), new Vector2(0, 0));
        }
    }

    /// <summary>Calls an action when a key is pressed while this object is alive (screen shortcuts).</summary>
    public class KeyAction : MonoBehaviour { public KeyCode key; public Action act; void Update() { if (Input.GetKeyDown(key)) act?.Invoke(); } }
}
