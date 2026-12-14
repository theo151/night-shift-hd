using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The driving HUD, laid out like the web build: the taxi meter top-left (空車/賃走 flag, red LCD, passenger
    /// portrait, trait, destination, patience), the shift clock top-centre (district, time, minutes to dawn, quota bar,
    /// trunk), the round minimap top-right with an amber ring and the heat pips, the speedo with lift/boost/hull at the
    /// bottom, inner voices bottom-left, style pops on the right, banners, prompts, Halcyon's hails and back-seat talk.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        RectTransform root; CanvasGroup cg;
        // meter
        Image flagBg; Text flagJp, flagEn, led, paxName, paxTrait, paxDest; RawImage paxFace; RectTransform paxBar; Fare shownFare;
        // clock
        Text dist, clock, dawn, quotaV, compass, trunk; RectTransform quotaBar; Image quotaFill;
        // map
        RectTransform mapRot, mapImg, carArrow, markers; Texture2D mapTex; float mapScale = .55f; readonly List<Image> marks = new(); Text north; Image[] heatPips = new Image[5]; Text seenTxt;
        // speedo
        Text speed, alt; RectTransform liftBar, boostBar; RectTransform hullRow; readonly List<Image> hullPips = new();
        // feeds
        RectTransform voices, pops, bannerRt; Text bannerH, bannerS; float bannerT; Text prompt, mult; RectTransform promptBar; Image hurt; Color hurtCol = new(1, .1f, .2f, 0);
        readonly Queue<(string who, string text)> voiceQ = new(); float voiceCD;
        RectTransform paxCard; float paxCardT; Text objT, objClock; RectTransform hailRt; Text hailOpts; RectTransform hailTimer;

        public static Hud Create(RectTransform canvasRoot) { var go = new GameObject("HUD", typeof(RectTransform)); go.transform.SetParent(canvasRoot, false); I = go.AddComponent<Hud>(); I.Build(); return I; }

        void Build()
        {
            root = (RectTransform)transform; root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            cg = gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false;
            hurt = UI.Img(root, hurtCol, new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000));

            // ---- meter: a glass card, top-left. Flag as a tiny mono state with a signal dot, the fare as dot-matrix numerals
            var m = UI.Panel(root, new Vector2(0, 1), new Vector2(28, -26), new Vector2(400, 172)).rectTransform;
            flagBg = UI.Img(m, UI.Faint, new Vector2(0, 1), new Vector2(20, -20), new Vector2(8, 8)); flagBg.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0);
            flagJp = UI.Txt(m, "空車", UI.Jp, 13, UI.Dim, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(36, -14), new Vector2(40, 20));
            flagEn = UI.Txt(m, "VACANT", UI.Px, 11, UI.Dim, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(72, -14), new Vector2(130, 20), null, .18f);
            led = UI.Txt(m, "¢000", UI.Num, 40, UI.Paper, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-20, -8), new Vector2(200, 46), new Vector2(1, 1), .02f);
            UI.Img(m, UI.Hair, new Vector2(.5f, 1), new Vector2(0, -56), new Vector2(360, 1));
            var fb = UI.Img(m, new Color(1, 1, 1, .06f), new Vector2(0, 1), new Vector2(20, -70), new Vector2(64, 80)); fb.sprite = UI.Rounded("face", Color.white, new Color(1, 1, 1, 0), 6, 0); fb.type = Image.Type.Sliced; fb.pixelsPerUnitMultiplier = .5f; fb.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            paxFace = UI.Raw(fb.transform, null, new Vector2(.5f, .5f), Vector2.zero, new Vector2(64, 80)); paxFace.enabled = false;
            paxName = UI.Txt(m, "NO FARE", UI.Px, 12, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(98, -70), new Vector2(282, 18), null, .16f);
            paxTrait = UI.Txt(m, "Find a hail - kerb or rooftop", UI.Body, 17, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(98, -90), new Vector2(282, 40));
            paxDest = UI.Txt(m, "", UI.Px, 11, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(98, -128), new Vector2(282, 16), null, .1f);
            UI.Bar(m, new Vector2(0, 1), new Vector2(98, -152), new Vector2(282, 2), "m", out paxBar); UI.SetBar(paxBar, 0);

            // ---- clock: no box, just the time floating over the city with a mono district line
            var c = UI.Node(root, "Clock", new Vector2(.5f, 1), new Vector2(0, -22), new Vector2(360, 150), new Vector2(.5f, 1));
            dist = UI.Txt(c, "LANTERN ROW", UI.Px, 11, UI.Dim, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, 0), new Vector2(340, 16), null, .3f);
            clock = UI.Txt(c, "22:00", UI.Num, 54, UI.Paper, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -14), new Vector2(340, 60), null, .04f);
            clock.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .35f);
            UI.Txt(c, "DAWN", UI.Px, 10, UI.Dim, TextAnchor.UpperRight, new Vector2(.5f, 1), new Vector2(-6, -78), new Vector2(120, 16), new Vector2(1, 1), .2f);
            dawn = UI.Txt(c, "", UI.Px, 10, UI.Paper, TextAnchor.UpperLeft, new Vector2(.5f, 1), new Vector2(6, -78), new Vector2(120, 16), new Vector2(0, 1), .12f);
            UI.Bar(c, new Vector2(.5f, 1), new Vector2(-40, -104), new Vector2(140, 2), "a", out quotaBar, new Vector2(.5f, .5f)); quotaFill = quotaBar.GetComponent<Image>();
            quotaV = UI.Txt(c, "¢0/260", UI.Px, 10, UI.Dim, TextAnchor.MiddleLeft, new Vector2(.5f, 1), new Vector2(38, -104), new Vector2(120, 16), new Vector2(0, .5f), .1f);
            trunk = UI.Txt(c, "", UI.Jp, 13, UI.Dim, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -116), new Vector2(340, 20));
            compass = UI.Txt(root, "", UI.Px, 13, UI.Paper, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -168), new Vector2(300, 22), null, .14f);
            objT = UI.Txt(root, "", UI.Body, 17, UI.Paper, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -196), new Vector2(620, 24)); objT.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .5f);
            objClock = UI.Txt(root, "", UI.Num, 30, UI.Paper, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -224), new Vector2(300, 36));

            // ---- minimap: a glass lens over a grid-locked dot field of the blocks; you are the white chevron, the job is the signal dot
            var mw = UI.Node(root, "Map", new Vector2(1, 1), new Vector2(-28, -26), new Vector2(250, 250));
            var mask = mw.gameObject.AddComponent<Image>(); mask.sprite = UI.Rounded("map", new Color(.03f, .035f, .045f, .7f), new Color(1, 1, 1, 0), 22, 0); mask.type = Image.Type.Sliced; mask.pixelsPerUnitMultiplier = .5f; mw.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            mapRot = UI.Node(mw, "Rot", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            mapImg = UI.Node(mapRot, "Tex", new Vector2(.5f, .5f), Vector2.zero, new Vector2(10, 10), new Vector2(0, 0)); mapImg.gameObject.AddComponent<RawImage>().raycastTarget = false;
            markers = UI.Node(mapImg, "Marks", new Vector2(0, 0), Vector2.zero, Vector2.zero, Vector2.zero);
            var ring = UI.Img(mw, Color.white, new Vector2(.5f, .5f), Vector2.zero, new Vector2(250, 250)); ring.sprite = UI.Rounded("mapedge", new Color(0, 0, 0, 0), new Color(1, 1, 1, .16f), 22, 0); ring.type = Image.Type.Sliced; ring.pixelsPerUnitMultiplier = .5f;
            var lens = UI.Img(mw, new Color(1, 1, 1, .035f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(46, 46)); lens.sprite = Circle();   // the glass lens on "now"
            carArrow = UI.Img(mw, UI.Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(14, 16)).rectTransform; carArrow.GetComponent<Image>().sprite = Arrow();
            north = UI.Txt(mw, "N", UI.Px, 11, UI.Paper, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), Vector2.zero, new Vector2(24, 24));
            var hr = UI.Node(root, "Heat", new Vector2(1, 1), new Vector2(-153, -290), new Vector2(250, 18), new Vector2(.5f, 1));
            UI.Txt(hr, "HEAT", UI.Px, 10, UI.Dim, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(0, 0), new Vector2(60, 16), new Vector2(0, .5f), .2f);
            for (int i = 0; i < 5; i++) { var p = UI.Img(hr, UI.Faint, new Vector2(0, .5f), new Vector2(60 + i * 14, 0), new Vector2(7, 7), new Vector2(0, .5f)); p.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0); p.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0); heatPips[i] = p; }
            seenTxt = UI.Txt(root, "", UI.Px, 11, UI.Dim, TextAnchor.UpperCenter, new Vector2(1, 1), new Vector2(-153, -312), new Vector2(250, 40), new Vector2(.5f, 1), .14f);

            // ---- speed: a giant dot-matrix numeral bottom-right with a tiny mono qualifier at its baseline, hairline gauges beneath
            var sp = UI.Node(root, "Speedo", new Vector2(1, 0), new Vector2(-40, 34), new Vector2(330, 150), new Vector2(1, 0));
            speed = UI.Txt(sp, "000", UI.Num, 96, UI.Paper, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-62, 40), new Vector2(300, 100), new Vector2(1, 0), .0f);
            speed.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .35f);
            UI.Txt(sp, "KM/H", UI.Px, 10, UI.Dim, TextAnchor.LowerLeft, new Vector2(1, 0), new Vector2(-56, 58), new Vector2(56, 14), new Vector2(0, 0), .2f);
            alt = UI.Txt(sp, "", UI.Px, 10, UI.Paper, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(0, 142), new Vector2(330, 14), new Vector2(1, 0), .18f);
            UI.Txt(sp, "LIFT", UI.Px, 9, UI.Dim, TextAnchor.MiddleLeft, new Vector2(1, 0), new Vector2(-330, 28), new Vector2(60, 12), new Vector2(0, .5f), .2f);
            UI.Bar(sp, new Vector2(1, 0), new Vector2(-264, 28), new Vector2(110, 2), "a", out liftBar, new Vector2(0, .5f));
            UI.Txt(sp, "BOOST", UI.Px, 9, UI.Dim, TextAnchor.MiddleLeft, new Vector2(1, 0), new Vector2(-140, 28), new Vector2(60, 12), new Vector2(0, .5f), .2f);
            UI.Bar(sp, new Vector2(1, 0), new Vector2(-82, 28), new Vector2(82, 2), "m", out boostBar, new Vector2(0, .5f));
            UI.Txt(sp, "HULL", UI.Px, 9, UI.Dim, TextAnchor.MiddleLeft, new Vector2(1, 0), new Vector2(-330, 8), new Vector2(60, 12), new Vector2(0, .5f), .2f);
            hullRow = UI.Node(sp, "Hull", new Vector2(1, 0), new Vector2(-264, 8), new Vector2(200, 10), new Vector2(0, .5f));

            // ---- voices, pops, banner, prompt, keys
            voices = UI.Node(root, "Voices", new Vector2(0, 0), new Vector2(20, 22), new Vector2(560, 300), new Vector2(0, 0));
            pops = UI.Node(root, "Pops", new Vector2(1, .5f), new Vector2(-30, 40), new Vector2(420, 320), new Vector2(1, .5f));
            mult = UI.Txt(root, "", UI.Px, 14, UI.Amber, TextAnchor.UpperRight, new Vector2(1, .5f), new Vector2(-30, -140), new Vector2(360, 40), new Vector2(1, 1), .08f);
            bannerRt = UI.Panel(root, new Vector2(.5f, .5f), new Vector2(0, 210), new Vector2(720, 96)).rectTransform; bannerRt.gameObject.SetActive(false);
            bannerH = UI.Txt(bannerRt, "", UI.PxB, 26, UI.Paper, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -16), new Vector2(690, 34), null, .14f);
            bannerS = UI.Txt(bannerRt, "", UI.Body, 18, UI.Dim, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -54), new Vector2(690, 30));
            prompt = UI.Txt(root, "", UI.Px, 14, UI.Paper, TextAnchor.UpperCenter, new Vector2(.5f, 0), new Vector2(0, 136), new Vector2(600, 22), new Vector2(.5f, 0), .14f);
            prompt.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .7f);
            UI.Bar(root, new Vector2(.5f, 0), new Vector2(0, 124), new Vector2(150, 6), "a", out promptBar, new Vector2(.5f, 0)); promptBar.parent.gameObject.SetActive(false);
            // controls live on the pause card
            gameObject.SetActive(false);
        }

        public void Show(bool on) { gameObject.SetActive(on); }
        public bool Talking => voices.childCount > 0;

        // ------------------------------------------------------------------ per frame
        float hudT;
        void Update()
        {
            var R = Run.I; float dt = Time.deltaTime;
            VoiceTick(dt); PopsTick(dt);
            if (bannerT > 0) { bannerT -= dt; if (bannerT <= 0) bannerRt.gameObject.SetActive(false); }
            if (paxCard != null) { paxCardT -= dt; if (paxCardT <= 0) { Destroy(paxCard.gameObject); paxCard = null; } }
            hurtCol.a = Mathf.MoveTowards(hurtCol.a, 0, dt * 1.6f); hurt.color = hurtCol;
            if (R == null || R.S == null || R.car == null) return;
            var car = R.car; var S = R.S; var cp = car.transform.position;
            speed.text = Mathf.RoundToInt(car.SpeedKmh).ToString("000");
            UI.SetBar(liftBar, car.lift); UI.SetBar(boostBar, car.boost);
            alt.text = car.flying || cp.y > 4 ? $"ALT {Mathf.RoundToInt(cp.y)}M{(cp.y > 62 ? " RESTRICTED" : "")}" : "";
            if (hullPips.Count != S.hullMax) { foreach (var p in hullPips) Destroy(p.gameObject); hullPips.Clear(); for (int i = 0; i < S.hullMax; i++) { var p = UI.Img(hullRow, UI.Paper, new Vector2(0, .5f), new Vector2(i * 12, 0), new Vector2(6, 6), new Vector2(0, .5f)); p.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0); hullPips.Add(p); } }
            for (int i = 0; i < hullPips.Count; i++) hullPips[i].color = i < S.hull ? (S.hull <= 1 ? UI.Amber : UI.Paper) : UI.Faint;
            for (int i = 0; i < 5; i++) { bool on = i < R.heat.Level; heatPips[i].color = on ? UI.Amber : UI.Faint; }
            var h = R.heat;
            if (h.drones.Count > 0) seenTxt.text = h.seen ? "<color=#ff5a1f>SEEN</color>" : $"UNSEEN{(h.cover != null ? "\n" + h.cover : "")}";
            else seenTxt.text = h.cover != null && h.Level == 0 ? h.cover : "";
            dist.text = D.ThemeName(R.ThemeId).ToUpperInvariant(); clock.text = R.clockStr.Replace(":", "."); dawn.text = R.leftStr;
            int q = R.Quota; UI.SetBar(quotaBar, S.finale ? 1 : S.cash / (float)Mathf.Max(1, q)); quotaV.text = S.finale ? "THE CROWN" : $"¢{S.cash}/{q}";
            quotaFill.sprite = null; quotaFill.color = S.cash >= q ? UI.Amber : UI.Paper;
            var tr = ""; for (int i = 0; i < S.TrunkSlots; i++) tr += i < S.wares.Count ? "■ " : "<color=#efe6d840>□</color> "; trunk.text = tr;
            // meter
            var fa = R.fares.active;
            if (fa != null)
            {
                led.text = "¢" + Mathf.RoundToInt(fa.meter).ToString("000");
                paxDest.text = $"> {fa.dest.name} {Mathf.RoundToInt(Vector3.Distance(Flat(fa.dest.pos), Flat(cp)))}M" + (fa.dest.pad != null ? $" PAD {(fa.dest.pos.y - cp.y > 2 ? "UP " + Mathf.RoundToInt(fa.dest.pos.y - cp.y) : fa.dest.pos.y - cp.y < -2 ? "DOWN " + Mathf.RoundToInt(cp.y - fa.dest.pos.y) : "LEVEL")}" : "");
                UI.SetBar(paxBar, fa.time / fa.tmax);
                if (shownFare != fa)
                {
                    shownFare = fa; flagBg.color = UI.Amber; flagJp.text = "賃走"; flagEn.text = "HIRED · LIVE"; flagJp.color = flagEn.color = UI.Paper;
                    paxName.text = fa.pax.name; paxTrait.text = Pax.TraitName(fa.pax.trait); paxTrait.color = UI.Paper;
                    paxFace.texture = fa.pax.Face; paxFace.enabled = true;
                }
            }
            else if (shownFare != null || flagJp.text != "空車")
            {
                shownFare = null; flagBg.color = UI.Faint; flagJp.text = "空車"; flagEn.text = "VACANT"; flagJp.color = flagEn.color = UI.Dim;
                led.text = "¢000"; paxName.text = "NO FARE"; paxTrait.text = "Find a hail - kerb or rooftop"; paxTrait.color = UI.Paper; paxDest.text = ""; UI.SetBar(paxBar, 0); paxFace.enabled = false;
            }
            if (fa != null) { objT.text = Fare.Objective(fa); float tl = fa.time; objClock.text = tl > 0 ? $"{Mathf.FloorToInt(tl / 60)}.{Mathf.FloorToInt(tl % 60):00}" : "LATE"; objClock.color = tl < 15 ? UI.Amber : UI.Paper; }
            else { objT.text = ""; objClock.text = ""; }
            // target for the compass
            Vector3? tgt = null; string kind = "fare";
            if (fa != null) { tgt = fa.dest.pos; kind = fa.story != null ? "story" : fa.dest.pad != null ? "sky" : "fare"; }
            else if (R.gateOpen) { tgt = Gate.I.Pos; kind = "gate"; }
            else if (R.finale != null && Spire.I != null) { var rl = Spire.I.relays.Find(x => !x.done); tgt = rl != null ? rl.pos : Spire.I.transform.position + Vector3.up * Spire.I.crownY; kind = "story"; }
            else { float bd = 1e9f; foreach (var (pos, k) in R.fares.Targets()) { float d = Vector3.Distance(Flat(pos), Flat(cp)); if (d < bd) { bd = d; tgt = pos; kind = k; } } }
            if (tgt != null)
            {
                var cam = Look.I.cam.transform; var F = Flat(cam.forward).normalized; var to = Flat(tgt.Value - cp);
                float ang = Vector3.SignedAngle(F, to, Vector3.up); float dy = tgt.Value.y - cp.y;
                compass.text = $"<size=14>{Arrow8(ang)}</size>  {Mathf.RoundToInt(to.magnitude)} M{(Mathf.Abs(dy) > 6 ? (dy > 0 ? " ↑" + Mathf.RoundToInt(dy) : " ↓" + Mathf.RoundToInt(-dy)) : "")}";
                compass.color = UI.Paper;
            }
            else compass.text = "";
            // prompt
            var b = R.fares.boarding;
            if (b != null) { prompt.text = "PICKING UP"; promptBar.parent.gameObject.SetActive(true); UI.SetBar(promptBar, b.Value.t / .9f); }
            else { promptBar.parent.gameObject.SetActive(false); prompt.text = Hint(R, cp); }
            mult.text = S.combo > 0 ? $"<size=24>×{S.mult:0.0}</size>  STYLE ¢{Mathf.RoundToInt(S.combo * .1f)}" : "";
            if ((hudT -= dt) <= 0) { hudT = .05f; MapTick(R, cp); }
        }
        static string Arrow8(float a) { a = (a + 360) % 360; string[] s = { "▲", "◥", ">", "◢", "▼", "◣", "<", "◤" }; return s[Mathf.RoundToInt(a / 45) % 8]; }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        string Hint(Run R, Vector3 cp)
        {
            var car = R.car;
            if (R.fares.active == null) foreach (var o in R.fares.offers) if (Vector3.Distance(Flat(o.spot.pos), Flat(cp)) < 22) return o.spot.pad != null ? (car.flying ? "DESCEND ONTO THE PAD" : "ROOFTOP FARE - LIFT OFF TO REACH IT") : "STOP BY THE FARE";
            var a = R.fares.active; if (a != null && Vector3.Distance(Flat(a.dest.pos), Flat(cp)) < 30) return a.dest.pad != null ? "LAND ON THE PAD" : "PULL UP TO THE KERB";
            return "";
        }

        // ------------------------------------------------------------------ minimap
        public void BuildMap(City city)
        {
            if (city == null) return;
            int W = Mathf.CeilToInt(city.SizeX + 80), H = Mathf.CeilToInt(city.SizeZ + 80);
            if (mapTex == null || mapTex.width != W || mapTex.height != H) mapTex = new Texture2D(W, H, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H]; var bg = new Color32(0, 0, 0, 0); for (int i = 0; i < px.Length; i++) px[i] = bg;
            // grid-locked dots: one 3 m dot every 7 m wherever a block stands; streets read as the gaps between them
            var occ = new bool[W * H];
            foreach (var b in city.buildings)
            {
                int x0 = Mathf.Clamp((int)(b.min.x + 40), 0, W - 1), x1 = Mathf.Clamp((int)(b.max.x + 40), 0, W - 1), z0 = Mathf.Clamp((int)(b.min.z + 40), 0, H - 1), z1 = Mathf.Clamp((int)(b.max.z + 40), 0, H - 1);
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) occ[z * W + x] = true;
            }
            const int G = 7;
            for (int gz = 3; gz < H - 3; gz += G) for (int gx = 3; gx < W - 3; gx += G)
                {
                    if (!occ[gz * W + gx]) continue;
                    for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++) { byte a = (byte)(Mathf.Abs(dx) + Mathf.Abs(dz) == 2 ? 70 : 150); px[(gz + dz) * W + gx + dx] = new Color32(236, 235, 230, a); }
                }
            mapTex.SetPixels32(px); mapTex.Apply();
            mapImg.GetComponent<RawImage>().texture = mapTex; mapImg.sizeDelta = new Vector2(W, H) * mapScale;
        }
        void MapTick(Run R, Vector3 cp)
        {
            var cam = Look.I.cam.transform; var F = Flat(cam.forward).normalized; float yaw = Mathf.Atan2(F.x, F.z) * Mathf.Rad2Deg;
            mapRot.localEulerAngles = new Vector3(0, 0, yaw);
            mapImg.anchoredPosition = -new Vector2(cp.x + 40, cp.z + 40) * mapScale;
            var cf = Flat(R.car.transform.forward); float ca = Mathf.Atan2(cf.x, cf.z) * Mathf.Rad2Deg; carArrow.localEulerAngles = new Vector3(0, 0, yaw - ca);
            float na = (yaw) * Mathf.Deg2Rad; var nd = new Vector2(-Mathf.Sin(na), Mathf.Cos(na)); north.rectTransform.anchoredPosition = nd / Mathf.Max(Mathf.Abs(nd.x), Mathf.Abs(nd.y)) * 108;
            int n = 0;
            void Mark(Vector3 p, Color col, float size)
            {
                if (n >= marks.Count) { var im = UI.Img(markers, col, Vector2.zero, Vector2.zero, Vector2.one * size); im.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0); marks.Add(im); }
                var m = marks[n++]; m.gameObject.SetActive(true); m.color = col; m.rectTransform.sizeDelta = Vector2.one * size;
                // clamp to the ring
                var rel = new Vector2(p.x - cp.x, p.z - cp.z) * mapScale; float lim = Mathf.Max(Mathf.Abs(rel.x), Mathf.Abs(rel.y)); if (lim > 112) rel *= 112 / lim;
                m.rectTransform.anchoredPosition = rel + new Vector2(cp.x + 40, cp.z + 40) * mapScale;
            }
            foreach (var p in R.fares.pads) Mark(p.pos, new Color(1, 1, 1, .35f), 5);
            foreach (var (pos, k) in R.fares.Targets()) Mark(pos, k is "dest" or "story" ? UI.Amber : UI.Paper, k is "dest" or "story" ? 11 : 8);
            if (R.gateOpen) Mark(Gate.I.Pos, UI.Amber, 12);
            foreach (var d in R.heat.drones) Mark(d.pos, d.sees ? UI.Amber : new Color(1, .35f, .12f, .45f), 6);
            for (int i = n; i < marks.Count; i++) marks[i].gameObject.SetActive(false);
        }
        static Sprite circle, ring, arrow;
        static Sprite Circle() { if (circle) return circle; circle = MakeSprite(128, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(62.5f - Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f))))); circle.texture.filterMode = FilterMode.Bilinear; return circle; }
        static Sprite Ring() { if (ring) return ring; ring = MakeSprite(230, (x, y) => { float d = Vector2.Distance(new Vector2(x, y), new Vector2(114.5f, 114.5f)); return d > 110 && d < 113 ? UI.Amber : Color.clear; }); return ring; }
        static Sprite Arrow() { if (arrow) return arrow; arrow = MakeSprite(18, (x, y) => { float u = (x - 8.5f) / 8.5f, v = y / 18f; bool inside = v > .1f && Mathf.Abs(u) < 1 - v && !(v < .45f && Mathf.Abs(u) < .45f - v * .4f); return inside ? Color.white : Color.clear; }); return arrow; }
        static Sprite MakeSprite(int n, Func<int, int, Color> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = f(x, y);
            t.SetPixels(px); t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        }

        // ------------------------------------------------------------------ voices: the cast and the voices in your head
        public void Voice(string who, string text, bool force = false)
        {
            if (string.IsNullOrEmpty(text) || (!Save.D.voices && !force)) return;
            if (voiceQ.Count > 2) voiceQ.Dequeue(); voiceQ.Enqueue((who, text));
        }
        class VoiceLine : MonoBehaviour { public float life, t; public CanvasGroup g; }
        void VoiceTick(float dt)
        {
            foreach (Transform v in voices) { var q = v.GetComponent<VoiceLine>(); q.t += dt; q.g.alpha = Mathf.Clamp01(q.t / .35f) * Mathf.Clamp01((q.life + .6f - q.t) / .6f); if (q.t > q.life + .6f) Destroy(v.gameObject); }
            voiceCD -= dt; if (voiceCD > 0 || voiceQ.Count == 0) return;
            var (who, text) = voiceQ.Dequeue(); var col = UI.Hex(D.CastCol(who)); var name = D.CastName(who);
            var rt = UI.Node(voices, "voice", new Vector2(0, 0), Vector2.zero, new Vector2(540, 74), new Vector2(0, 0));
            var g = UI.Img(rt, Color.white, new Vector2(0, 0), Vector2.zero, new Vector2(540, 74), new Vector2(0, 0)); g.sprite = UI.Frame(UI.Paper); g.type = Image.Type.Sliced; g.pixelsPerUnitMultiplier = .5f;
            var cd = UI.Img(rt, col, new Vector2(0, 1), new Vector2(18, -17), new Vector2(6, 6), new Vector2(0, .5f)); cd.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0);
            UI.Txt(rt, name.ToUpperInvariant(), UI.Px, 10, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(32, -10), new Vector2(490, 16), null, .22f);
            var tx = UI.Txt(rt, text, UI.Body, 18, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(18, -30), new Vector2(504, 60));
            var gs = tx.GetGenerationSettings(new Vector2(510, 0)); float h = Mathf.Min(84, tx.cachedTextGeneratorForLayout.GetPreferredHeight(text, gs) / tx.pixelsPerUnit) + 36; rt.sizeDelta = new Vector2(540, h); ((RectTransform)g.transform).sizeDelta = new Vector2(540, h); 
            var vl = rt.gameObject.AddComponent<VoiceLine>(); vl.life = 4.2f + text.Length * .035f; vl.g = rt.gameObject.AddComponent<CanvasGroup>();
            // stack upward
            float y = 0; for (int i = voices.childCount - 1; i >= 0; i--) { var c = (RectTransform)voices.GetChild(i); c.anchoredPosition = new Vector2(0, y); y += c.sizeDelta.y + 7; }
            while (voices.childCount > 3) DestroyImmediate(voices.GetChild(0).gameObject);
            voiceCD = 1.4f; Sfx.Play("tick", .25f, 1.6f);
        }
        static Sprite grad;
        static Sprite Gradient() { if (grad) return grad; var t = new Texture2D(64, 1, TextureFormat.RGBA32, false); for (int x = 0; x < 64; x++) t.SetPixel(x, 0, new Color(1, 1, 1, 1 - x / 63f)); t.Apply(); grad = Sprite.Create(t, new Rect(0, 0, 64, 1), new Vector2(.5f, .5f)); return grad; }

        // ------------------------------------------------------------------ pops, banners
        class PopLine : MonoBehaviour { public float t; }
        public void Pop(string text, string sub, string col)
        {
            var c = UI.Hex(col ?? "#ff5a1f");
            var rt = UI.Node(pops, "pop", new Vector2(1, .5f), Vector2.zero, new Vector2(420, 50), new Vector2(1, .5f));
            var t = UI.Txt(rt, text, UI.PxB, 24, c, TextAnchor.UpperRight, new Vector2(1, 1), Vector2.zero, new Vector2(420, 30), new Vector2(1, 1), .1f);
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .8f);
            if (!string.IsNullOrEmpty(sub)) UI.Txt(rt, sub, UI.Jp, 15, UI.Paper, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(0, -30), new Vector2(420, 18), new Vector2(1, 1), .1f);
            rt.gameObject.AddComponent<PopLine>(); rt.gameObject.AddComponent<CanvasGroup>(); rt.SetAsFirstSibling();
            while (pops.childCount > 5) DestroyImmediate(pops.GetChild(pops.childCount - 1).gameObject);
        }
        void PopsTick(float dt)
        {
            for (int i = 0; i < pops.childCount; i++)
            {
                var c = (RectTransform)pops.GetChild(i); var p = c.GetComponent<PopLine>(); p.t += dt;
                c.anchoredPosition = Vector2.Lerp(c.anchoredPosition, new Vector2(0, 130 - i * 56), 1 - Mathf.Exp(-dt * 14));
                c.localScale = Vector3.one * (1 + .25f * Mathf.Exp(-p.t * 10)); c.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01((1.25f - p.t) / .3f);
                if (p.t > 1.25f) { Destroy(c.gameObject); }
            }
        }
        public void Banner(string head, string sub = null, string col = "#efe6d8", float secs = 2.8f)
        {
            bannerRt.gameObject.SetActive(true); bannerH.text = head; bannerH.color = UI.Hex(col); bannerS.text = sub ?? ""; bannerT = secs;
            bannerRt.sizeDelta = new Vector2(Mathf.Max(420, Mathf.Min(900, bannerS.preferredWidth + 60)), string.IsNullOrEmpty(sub) ? 64 : 96);
            ((RectTransform)bannerH.transform).sizeDelta = new Vector2(bannerRt.sizeDelta.x - 30, 34); ((RectTransform)bannerS.transform).sizeDelta = new Vector2(bannerRt.sizeDelta.x - 30, 30);
        }
        public void Hurt(int k = 1) { hurtCol = new Color(.05f, 0, 0, Mathf.Clamp(.06f + k * .05f, 0, .22f)); }   // a brief darkening, not a red flash
        public void Flash(Color c) { hurtCol = new Color(c.r, c.g, c.b, .4f); }

        // ------------------------------------------------------------------ passenger card
        public void PaxCard(Fare f, string kind, int total, int stars, bool good) { JobCard(f, kind, total, stars, good); }
        int jobNo;
        /// <summary>Pickup: a briefing slab (who, the one rule of this ride, three dot-matrix numbers). Drop-off: an itemised receipt.</summary>
        void JobCard(Fare f, string kind, int total, int stars, bool good)
        {
            if (paxCard != null) Destroy(paxCard.gameObject);
            var p = f.pax; bool board = kind == "board"; if (board) jobNo++;
            var rt = UI.Panel(root, new Vector2(0, .5f), new Vector2(28, 40), new Vector2(460, board ? 300 : 330), null, new Vector2(0, .5f)).rectTransform; paxCard = rt; paxCardT = board ? 7f : 6f;
            UI.Lbl(rt, (board ? $"JOB {jobNo:00}   /   " : "RECEIPT   /   ") + (f.story != null ? "STORY" : Pax.TraitName(p.trait).ToUpperInvariant()), new Vector2(0, 1), new Vector2(28, -26), new Vector2(400, 14), UI.Dim, TextAnchor.UpperLeft, 10, null, .26f);
            var dot = UI.Img(rt, UI.Amber, new Vector2(1, 1), new Vector2(-28, -32), new Vector2(7, 7), new Vector2(1, .5f)); dot.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0);
            var fb = UI.Img(rt, new Color(1, 1, 1, .06f), new Vector2(0, 1), new Vector2(28, -52), new Vector2(56, 70)); fb.sprite = UI.Rounded("face", Color.white, new Color(1, 1, 1, 0), 6, 0); fb.type = Image.Type.Sliced; fb.pixelsPerUnitMultiplier = .5f; fb.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            UI.Raw(fb.transform, p.Face, new Vector2(.5f, .5f), Vector2.zero, new Vector2(56, 70));
            UI.Txt(rt, p.name, UI.BodyB, 26, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(100, -50), new Vector2(330, 32), null, -.01f);
            UI.Txt(rt, board ? $"“{p.hello}”" : $"“{(good ? p.byeGood : p.byeBad)}”", UI.Body, 16, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(100, -84), new Vector2(330, 44));
            UI.Img(rt, UI.Hair, new Vector2(.5f, 1), new Vector2(0, -136), new Vector2(404, 1));
            if (board)
            {
                UI.Txt(rt, Fare.Objective(f), UI.Body, 18, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(28, -150), new Vector2(404, 48));
                float x = 28;
                foreach (var (v, l) in new[] { ("¢" + Mathf.RoundToInt(f.pay), "FARE"), ($"{Mathf.FloorToInt(f.tmax / 60)}.{Mathf.FloorToInt(f.tmax % 60):00}", "TIME"), ((f.dist0 / 1000f).ToString("0.0"), "KM") })
                {
                    var n = UI.Txt(rt, v, UI.Num, 44, UI.Paper, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(x, 40), new Vector2(200, 52), new Vector2(0, 0));
                    UI.Lbl(rt, l, new Vector2(0, 0), new Vector2(x + 2, 26), new Vector2(120, 12), UI.Dim, TextAnchor.UpperLeft, 9, new Vector2(0, 1), .26f);
                    x += Mathf.Max(110, n.preferredWidth + 34);
                }
            }
            else
            {
                float y = -152;
                void Line(string a, string b, Color c) { UI.Lbl(rt, a, new Vector2(0, 1), new Vector2(28, y), new Vector2(260, 14), UI.Dim, TextAnchor.UpperLeft, 10, null, .2f); UI.Txt(rt, b, UI.Px, 11, c, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-28, y), new Vector2(160, 16), new Vector2(1, 1), .1f); y -= 22; }
                Line("Fare", "¢" + Mathf.RoundToInt(f.pay), UI.Paper);
                if (Mathf.Abs(f.mult - 1) > .01f) Line(Pax.TraitName(p.trait), "×" + f.mult.ToString("0.0"), f.mult >= 1 ? UI.Paper : UI.Amber);
                if (f.timeBonus > 0) Line("On time", "+¢" + Mathf.RoundToInt(f.timeBonus), UI.Paper);
                if (f.hits > 0) Line("Contact", f.hits + (f.hits == 1 ? " hit" : " hits"), UI.Amber);
                UI.Img(rt, UI.Hair, new Vector2(.5f, 1), new Vector2(0, y - 4), new Vector2(404, 1));
                UI.Txt(rt, "¢" + total, UI.Num, 52, UI.Paper, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(28, 30), new Vector2(240, 60), new Vector2(0, 0));
                var st = ""; for (int i = 0; i < 5; i++) st += i < stars ? "●" : "○";
                UI.Txt(rt, st, UI.Body, 18, i0(stars), TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-28, 40), new Vector2(160, 24), new Vector2(1, 0), .3f);
            }
        }
        static Color i0(int stars) => stars >= 5 ? UI.Amber : UI.Paper;
        void PaxCardOld(Fare f, string kind, int total, int stars, bool good)
        {
            if (paxCard != null) Destroy(paxCard.gameObject);
            var p = f.pax; var rt = UI.Panel(root, new Vector2(0, 1), new Vector2(18, -196), new Vector2(520, 160)).rectTransform; paxCard = rt; paxCardT = kind == "board" ? 6.5f : 4.5f;
            var fb = UI.Img(rt, UI.Hex("120c1a"), new Vector2(0, 1), new Vector2(16, -16), new Vector2(80, 100)); UI.Raw(fb.transform, p.Face, new Vector2(.5f, .5f), Vector2.zero, new Vector2(80, 100));
            if (kind == "board")
            {
                UI.Txt(rt, p.name, UI.PxB, 18, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(112, -16), new Vector2(390, 22), null, .08f);
                UI.Txt(rt, p.who, UI.Body, 15, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(112, -38), new Vector2(390, 18));
                UI.Txt(rt, $"{Pax.TraitName(p.trait)} · <color=#efe6d8b0>{Pax.TraitRule(p.trait).ToUpperInvariant().Replace("×", "X").Replace("−", "-")}</color>", UI.Px, 12, p.trait is "story" or "final" ? UI.Pink : UI.Amber, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(112, -60), new Vector2(390, 34), null, .02f);
                UI.Txt(rt, $"“{p.hello}”", UI.Body, 16, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(112, -100), new Vector2(390, 50));
            }
            else
            {
                UI.Txt(rt, p.name, UI.PxB, 18, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(112, -16), new Vector2(240, 22), null, .08f);
                UI.Txt(rt, $"+¢{total}", UI.Jp, 26, UI.Gold, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-18, -12), new Vector2(160, 30), new Vector2(1, 1));
                UI.Txt(rt, new string('★', stars) + "<color=#efe6d840>" + new string('☆', 5 - stars) + "</color>", UI.Jp, 20, UI.Gold, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(112, -42), new Vector2(390, 24));
                UI.Txt(rt, $"“{(good ? p.byeGood : p.byeBad)}”", UI.Body, 16, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(112, -72), new Vector2(390, 50));
            }
        }

        // ------------------------------------------------------------------ hails and back-seat talk: Disco-style checks
        public void CloseHail() { if (hailRt != null) Destroy(hailRt.gameObject); hailRt = null; }
        RectTransform HailBox(string who, string line, Texture face, Color frame, (string skill, string text, int diff, float p)[] opts)
        {
            CloseHail();
            var rt = UI.Panel(root, new Vector2(1, .5f), new Vector2(-24, -60), new Vector2(560, 150 + opts.Length * 40), frame, new Vector2(1, .5f)).rectTransform; hailRt = rt;
            var fb = UI.Img(rt, UI.Hex("120c1a"), new Vector2(0, 1), new Vector2(16, -16), new Vector2(72, 90)); UI.Raw(fb.transform, face, new Vector2(.5f, .5f), Vector2.zero, new Vector2(72, 90));
            UI.Txt(rt, who, UI.Px, 11, frame, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(102, -16), new Vector2(440, 16), null, .12f);
            UI.Txt(rt, line, UI.Body, 17, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(102, -36), new Vector2(440, 80));
            var oc = UI.Node(rt, "opts", new Vector2(0, 1), new Vector2(16, -116), new Vector2(528, opts.Length * 40));
            for (int i = 0; i < opts.Length; i++)
            {
                var o = opts[i];
                UI.Txt(oc, $"<color=#ff5a1f>{i + 1}</color>  <color={D.SkillCol(o.skill)}>[{o.skill} {D.DiffName(o.diff)} {o.diff}]</color>  {o.text}", UI.Body, 15, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, -i * 40), new Vector2(460, 38));
                UI.Txt(oc, $"{Mathf.RoundToInt(o.p * 100)}%", UI.Px, 12, UI.Dim, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(0, -i * 40), new Vector2(60, 18), new Vector2(1, 1));
            }
            UI.Bar(rt, new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(528, 6), frame == UI.Mag ? "c" : "a", out hailTimer, new Vector2(.5f, 0));
            return rt;
        }
        public void Hail(Heat.Hail h, RunState run, Action<int> onPick)
        {
            var opts = D.L(D.G(h.def, "opts")); var o = new (string, string, int, float)[opts.Count];
            for (int i = 0; i < o.Length; i++) { var x = D.L(opts[i]); o[i] = ((string)x[0], (string)x[1], h.diffs[i], run.Odds((string)x[0], h.diffs[i])); }
            HailBox("INCOMING · HALCYON", $"“{D.S(h.def, "open")}”", Portraits.Get("halcyon"), UI.Mag, o);
        }
        public void HailTimer(float k) { if (hailRt != null && hailTimer != null) UI.SetBar(hailTimer, k); }
        public void Talk(Fare f, RunState run, Action<int> onPick)
        {
            var a = D.L(D.G(f.pax.talk, "a")); var o = new (string, string, int, float)[a.Count];
            for (int i = 0; i < o.Length; i++) { var x = D.L(a[i]); var sk = ((string)x[2]).ToUpperInvariant(); int diff = 8 + (i > 0 ? 2 : 0); o[i] = (sk, (string)x[0], diff, run.Odds(sk, diff)); }
            HailBox($"{f.pax.name} · BACK SEAT", D.S(f.pax.talk, "q"), f.pax.Face, UI.Amber, o);
        }
        public void HailResult(Roll res, string reply) { if (hailRt == null) return; StartCoroutine(RollAnim(hailRt, res, reply, 5.2f)); }
        public void TalkResult(string reply, Roll res) { if (hailRt == null) return; StartCoroutine(RollAnim(hailRt, res, reply, 5.6f)); }
        System.Collections.IEnumerator RollAnim(RectTransform box, Roll res, string reply, float hold)
        {
            var oc = box.Find("opts"); if (oc) Destroy(oc.gameObject); if (hailTimer) Destroy(hailTimer.parent.gameObject);
            var dice = Dice.Make(box, new Vector2(16, -120)); var sum = UI.Txt(box, "", UI.Px, 13, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(120, -128), new Vector2(420, 20), null, .06f);
            for (int n = 0; n < 13; n++) { dice.Show(UnityEngine.Random.Range(1, 7), UnityEngine.Random.Range(1, 7), true); Sfx.Play("tick", .3f, 1.3f); yield return new WaitForSeconds(.07f); }
            dice.Show(res.d1, res.d2, false); int tot = res.d1 + res.d2 + res.sk;
            sum.text = $"<color={D.SkillCol(res.skill)}>{res.skill}</color> {res.d1}+{res.d2}{(res.sk != 0 ? $" {(res.sk >= 0 ? "+" : "-")}{Mathf.Abs(res.sk)}" : "")} = {tot} vs {res.diff}  {(res.win ? "<color=#ecebe6>SUCCESS</color>" : "<color=#ff5a1f>FAILURE</color>")}";
            UI.Txt(box, $"“{reply}”", UI.Body, 17, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(16, -160), new Vector2(528, 60));
            Sfx.Play(res.win ? "chime" : "hit", .6f);
            yield return new WaitForSeconds(hold);
            if (hailRt == box) CloseHail();
        }
    }

    /// <summary>Two pixel dice with pips, as in the web build's checks.</summary>
    public class Dice : MonoBehaviour
    {
        readonly Image[][] pips = new Image[2][]; RectTransform[] die = new RectTransform[2];
        static readonly int[][] Faces = { null, new[] { 4 }, new[] { 0, 8 }, new[] { 0, 4, 8 }, new[] { 0, 2, 6, 8 }, new[] { 0, 2, 4, 6, 8 }, new[] { 0, 2, 3, 5, 6, 8 } };
        public static Dice Make(Transform parent, Vector2 pos)
        {
            var rt = UI.Node(parent, "dice", new Vector2(0, 1), pos, new Vector2(96, 44)); var d = rt.gameObject.AddComponent<Dice>();
            for (int k = 0; k < 2; k++)
            {
                var b = UI.Img(rt, UI.Paper, new Vector2(0, 1), new Vector2(k * 50, 0), new Vector2(40, 40)); d.die[k] = b.rectTransform; d.pips[k] = new Image[9];
                for (int i = 0; i < 9; i++) d.pips[k][i] = UI.Img(b.transform, UI.Ink, new Vector2(0, 1), new Vector2(6 + (i % 3) * 11, -6 - (i / 3) * 11), new Vector2(7, 7));
            }
            return d;
        }
        public void Show(int a, int b, bool tumble)
        {
            int[] v = { a, b };
            for (int k = 0; k < 2; k++) { for (int i = 0; i < 9; i++) pips[k][i].enabled = Array.IndexOf(Faces[v[k]], i) >= 0; die[k].localEulerAngles = new Vector3(0, 0, tumble ? UnityEngine.Random.Range(-20f, 20f) : 0); }
        }
    }
}
