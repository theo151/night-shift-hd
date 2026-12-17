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
        FuiSpin speedDial;
        public static Hud I;
        RectTransform root; CanvasGroup cg;
        // meter
        Image flagBg; Text flagJp, flagEn, led, paxName, paxTrait, paxDest; RawImage paxFace; RectTransform paxBar; Fare shownFare;
        // clock
        Text dist, clock, dawn, quotaV, compass, trunk; RectTransform quotaBar; Image quotaFill;
        // map
        RectTransform mapRot, mapImg, carArrow, markers; Texture2D mapTex; float mapScale = .55f; readonly List<Image> marks = new(); Text north, mapDestination; Image[] heatPips = new Image[5]; Text seenTxt;
        // speedo
        Text speed, alt; RectTransform liftBar; RectTransform hullRow; readonly List<Image> hullPips = new();
        // feeds
        RectTransform voices, pops, bannerRt; CanvasGroup voiceGlass; Text bannerH, bannerS; float bannerT; Text prompt, mult; RectTransform promptBar; Image hurt; Color hurtCol = new(1, .1f, .2f, 0);
        readonly Queue<(string who, string text)> voiceQ = new(); float voiceCD;
        RectTransform paxCard; float paxCardT; Text objT, objClock; RectTransform hailRt; Text hailOpts; RectTransform hailTimer;

        public static Hud Create(RectTransform canvasRoot) { var go = new GameObject("HUD", typeof(RectTransform)); go.transform.SetParent(canvasRoot, false); I = go.AddComponent<Hud>(); I.Build(); return I; }

        RectTransform roadInstruments;
        public Texture2D NavigationTexture => mapTex;
        RectTransform operationBanner;
        Text[] bearings=new Text[9];
        readonly Image[] boostSegments=new Image[9];
        static readonly string[] Directions={"N","NE","E","SE","S","SW","W","NW"};
        // ------------------------------------------------------------------ layout
        // Neon Edge: the HUD is drawn art (Resources/UIArt, made by tools/ui/export.py) with live text and fills laid over
        // it. Cut corners, glowing red rules, scanned glass, hazard hatching, slanted segment gauges; cyan for what you
        // can act on, yellow for what matters now. Every module sits in a corner on its own dark falloff.
        static readonly Color HudLine = new(1f, .36f, .31f, .55f), HudDim = new(1f, .55f, .5f, .88f), HudFaint = new(1f, .36f, .31f, .22f), Salmon = new(1f, .7f, .66f, .95f);
        Image boostArc, boostOff;
        static Sprite Art(string n) => Resources.Load<Sprite>("UIArt/" + n);
        static Image Pic(Transform p, string sprite, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null, Color? col = null, Image.Type type = Image.Type.Simple)
        {
            var i = UI.Img(p, col ?? Color.white, anchor, pos, size, pivot); i.sprite = Art(sprite); i.type = type; return i;
        }
        static RectTransform Gauge(Transform p, string sprite, Vector2 anchor, Vector2 pos, Vector2 size, Color on, Color off, Image.FillMethod method = Image.FillMethod.Horizontal)
        {
            var back = Pic(p, sprite, anchor, pos, size, new(0, 1), off);
            var fill = Pic(back.transform, sprite, new(0, 1), Vector2.zero, size, new(0, 1), on, Image.Type.Filled); fill.fillMethod = method; fill.fillOrigin = 0;
            return fill.rectTransform;
        }
        static void Fill(RectTransform r, float k) => r.GetComponent<Image>().fillAmount = Mathf.Clamp01(k);
        static Text Data(Transform p, string s, int size, Color c, TextAnchor a, Vector2 anchor, Vector2 pos, Vector2 box, Vector2? pivot = null, float track = .2f) => UI.Txt(p, s, UI.PxB, size, c, a, anchor, pos, box, pivot, track);
        static Text Words(Transform p, string s, int size, Color c, TextAnchor a, Vector2 anchor, Vector2 pos, Vector2 box, Vector2? pivot = null, bool strong = false)
        {
            var t = UI.Txt(p, s, strong ? UI.BodyB : UI.Dialogue, size, c, a, anchor, pos, box, pivot);
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .75f); sh.effectDistance = new Vector2(1, -1); return t;
        }

        void Build()
        {
            root = (RectTransform)transform; root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            cg = gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false;
            hurt = UI.Img(root, hurtCol, new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000));
            var TL = new Vector2(0, 1); var TR = new Vector2(1, 1); var TC = new Vector2(.5f, 1); var BR = new Vector2(1, 0); var BL = Vector2.zero;

            // ---- the meter, top-left
            var m = Pic(root, "hud_fare", TL, new(40, -40), new(460, 230)).rectTransform;
            flagBg = Pic(m, "tag_hatch", TL, new(16, -12), new(210, 26), null, UI.Amber, Image.Type.Sliced);
            flagEn = Data(m, "FOR HIRE", 18, UI.Ink, TextAnchor.MiddleLeft, TL, new(26, -12), new(170, 26), null, .14f);
            flagJp = Data(m, "空車", 11, HudDim, TextAnchor.MiddleLeft, TL, new(0, 0), new(10, 10)); flagJp.enabled = false;
            led = Data(m, "", 18, UI.Cyan, TextAnchor.MiddleRight, TL, new(236, -12), new(140, 26), null, .1f);
            paxName = Words(m, "AWAITING FARE", 36, UI.Paper, TextAnchor.MiddleLeft, TL, new(16, -44), new(420, 42), null, true);
            paxName.resizeTextForBestFit = true; paxName.resizeTextMinSize = 22; paxName.resizeTextMaxSize = 36;
            paxTrait = Words(m, "", 19, Salmon, TextAnchor.UpperLeft, TL, new(32, -88), new(400, 44));
            operationBanner = UI.Node(m, "Objective", TL, new(32, -88), new(404, 44));
            objT = Words(operationBanner, "", 19, Salmon, TextAnchor.UpperLeft, TL, new(0, 0), new(330, 44));
            objT.resizeTextForBestFit = true; objT.resizeTextMinSize = 14; objT.resizeTextMaxSize = 19;
            objClock = Data(operationBanner, "", 18, UI.Gold, TextAnchor.UpperRight, TR, new(-4, 0), new(70, 22), TR, .06f);
            paxBar = Gauge(m, "cells24", TL, new(16, -138), new(360, 8), UI.Amber, HudFaint);
            Data(m, "METER", 12, HudDim, TextAnchor.MiddleLeft, TL, new(386, -133), new(80, 16));
            paxDest = Data(m, "", 13, Salmon, TextAnchor.UpperLeft, TL, new(16, -156), new(420, 18), null, .12f);
            paxFace = UI.Raw(m, null, TR, Vector2.zero, Vector2.zero); paxFace.enabled = false;
            UI.Fui(m, "Footer05", new Color(UI.Amber.r, UI.Amber.g, UI.Amber.b, .6f), TL, new(10, -222), new(440, 12), new(0, .5f));

            // ---- the clock, top-centre
            var c = Pic(root, "hud_clock", TC, new(0, -14), new(640, 150), TC).rectTransform;
            clock = UI.Txt(c, "00:00", UI.Num2, 56, UI.Paper, TextAnchor.MiddleCenter, TL, new(184, -16), new(272, 74), null, .04f);
            dist = Data(c, "", 13, HudDim, TextAnchor.MiddleRight, TL, new(16, -2), new(150, 22), null, .26f);
            dawn = Data(c, "", 13, UI.Cyan, TextAnchor.MiddleLeft, TL, new(474, -2), new(160, 22), null, .2f);
            quotaBar = Gauge(c, "cells20", TL, new(200, -100), new(240, 6), UI.Gold, HudFaint);
            quotaFill = quotaBar.GetComponent<Image>();
            quotaV = Data(c, "", 13, Salmon, TextAnchor.UpperCenter, TL, new(120, -112), new(400, 20));
            trunk = UI.Txt(c, "", UI.Jp, 10, HudFaint, TextAnchor.UpperCenter, TL, new(120, -132), new(400, 14));
            UI.Fui(c, "Footer03", new Color(UI.Cyan.r, UI.Cyan.g, UI.Cyan.b, .45f), TC, new(0, -146), new(520, 14), new(.5f, .5f));
            var hidden = UI.Node(c, "unused", TC, Vector2.zero, Vector2.zero); hidden.gameObject.SetActive(false);
            for (int i = 0; i < bearings.Length; i++) bearings[i] = UI.Txt(hidden, "", UI.Px, 10, HudDim, TextAnchor.MiddleCenter, TC, Vector2.zero, new(10, 10));

            // ---- the map, top-right: octagonal window, tick ring, heat chevrons, and the tracker under it
            var mapBox = UI.Node(root, "Map", TR, new(-30, -28), new(300, 300), TR);
            var mw = Pic(mapBox, "hud_map_mask", TL, Vector2.zero, new(300, 300), null, new Color(.02f, .05f, .06f, .9f)).rectTransform;
            mw.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            mapRot = UI.Node(mw, "Rot", new(.5f, .5f), Vector2.zero, Vector2.zero);
            mapImg = UI.Node(mapRot, "Tex", new(.5f, .5f), Vector2.zero, new(10, 10), Vector2.zero); var mr = mapImg.gameObject.AddComponent<RawImage>(); mr.raycastTarget = false; mr.color = new Color(.75f, 1, 1, .9f);
            markers = UI.Node(mapImg, "Marks", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Pic(mw, "hud_map_scan", TL, Vector2.zero, new(300, 300));
            carArrow = UI.Img(mw, UI.Paper, new(.5f, .5f), Vector2.zero, new(14, 17)).rectTransform; carArrow.GetComponent<Image>().sprite = Arrow();
            Pic(mapBox, "hud_map_ring", TL, Vector2.zero, new(300, 300));
            UI.Fui(mapBox, "Dial03", new Color(UI.Cyan.r, UI.Cyan.g, UI.Cyan.b, .22f), new(.5f, .5f), Vector2.zero, new(348, 348), null, -4);
            UI.Fui(mapBox, "Target05", new Color(UI.Amber.r, UI.Amber.g, UI.Amber.b, .55f), TL, new(-14, 18), new(56, 42), null);
            north = Data(mapBox, "N", 16, UI.Gold, TextAnchor.MiddleCenter, new(.5f, .5f), Vector2.zero, new(24, 24), null, 0);
            var hr = UI.Node(root, "Heat", TR, new(-180, -324), new(170, 16), new(.5f, 1));
            for (int i = 0; i < 5; i++) heatPips[i] = Pic(hr, "heatchev", TL, new(i * 30, 0), new(28, 14), null, HudFaint);
            Data(hr, "HEAT", 12, HudDim, TextAnchor.MiddleRight, TL, new(-62, 0), new(56, 14));
            seenTxt = Data(root, "", 12, HudDim, TextAnchor.UpperCenter, TR, new(-180, -344), new(260, 30), new(.5f, 1));
            var tr = Pic(root, "hud_tracker", TR, new(-30, -372), new(300, 86), TR).rectTransform;
            Pic(tr, "diamond", TL, new(14, -14), new(12, 12), null, UI.Gold);
            Data(tr, "DESTINATION", 13, UI.Gold, TextAnchor.MiddleLeft, TL, new(34, -10), new(250, 20));
            mapDestination = Words(tr, "", 19, UI.Paper, TextAnchor.MiddleLeft, TL, new(34, -32), new(256, 24), null, true);
            var locator = UI.Node(tr, "Waypoint", TL, new(34, -58), new(250, 20));
            compass = Data(locator, "", 15, Salmon, TextAnchor.MiddleLeft, TL, Vector2.zero, new(250, 20), null, .12f);
            locator.gameObject.SetActive(true);

            // ---- the instruments, bottom-right: a gauge — boost arc round the speed, hull chevrons, lift line
            var sp = Pic(root, "hud_speed", BR, new(-40, 40), new(460, 190), BR).rectTransform;
            roadInstruments = sp;
            boostOff = Pic(sp, "hud_arc", TL, new(104, -14), new(340, 180), null, HudFaint);
            boostArc = Pic(boostOff.transform, "hud_arc", TL, Vector2.zero, new(340, 180), null, UI.Cyan, Image.Type.Filled);
            boostArc.fillMethod = Image.FillMethod.Radial360; boostArc.fillOrigin = (int)Image.Origin360.Left; boostArc.fillClockwise = true;
            // v7: one clean gauge. The speed sits alone inside the boost ring; hull, lift and boost read down a single
            // column on the left; altitude rides above the panel, so nothing overlaps at any resolution.
            speed = UI.Txt(sp, "000", UI.Num2, 96, UI.Paper, TextAnchor.MiddleCenter, TL, new(184, -64), new(180, 96), null, .02f);
            Data(sp, "KM/H", 15, UI.Amber, TextAnchor.MiddleCenter, TL, new(234, -150), new(80, 18));
            UI.Fui(sp, "Footer05", new Color(UI.Cyan.r, UI.Cyan.g, UI.Cyan.b, .35f), TL, new(20, -184), new(420, 10), new(0, .5f));
            alt = Data(sp, "", 12, HudDim, TextAnchor.MiddleRight, TL, new(240, 20), new(200, 16));
            Data(sp, "HULL", 12, HudDim, TextAnchor.MiddleLeft, TL, new(26, -36), new(60, 14));
            hullRow = UI.Node(sp, "Hull", TL, new(26, -54), new(110, 16));
            Data(sp, "LIFT", 12, UI.Cyan, TextAnchor.MiddleLeft, TL, new(26, -92), new(60, 14));
            UI.Bar(sp, TL, new(26, -110), new(74, 3), "c", out liftBar); liftBar.parent.GetComponent<Image>().color = HudFaint;
            Data(sp, "BOOST", 12, UI.Cyan, TextAnchor.MiddleLeft, TL, new(26, -142), new(70, 14));

            // ---- feeds: voices bottom-left, pops right, banner centre, prompt low centre
            Pic(root, "hud_voice_back", BL, Vector2.zero, new(820, 200), BL);
            voices = UI.Node(root, "Voices", BL, new(56, 48), new(640, 240), BL);
            voiceGlass = voices.gameObject.AddComponent<CanvasGroup>();
            pops = UI.Node(root, "Pops", new(1, .5f), new(-56, 40), new(420, 320), new(1, .5f));
            mult = Data(root, "", 14, UI.Gold, TextAnchor.UpperRight, new(1, .5f), new(-56, -140), new(360, 40), new(1, 1));
            bannerRt = UI.Node(root, "Banner", new(.5f, .5f), new(0, 250), new(900, 100)); bannerRt.gameObject.SetActive(false);
            Pic(bannerRt, "tag_hatch", new(.5f, 1), new(0, 0), new(300, 30), new(.5f, 1), UI.Amber, Image.Type.Sliced);
            bannerH = Words(bannerRt, "", 34, UI.Paper, TextAnchor.UpperCenter, new(.5f, 1), new(0, -36), new(880, 44), null, true);
            bannerS = Words(bannerRt, "", 20, Salmon, TextAnchor.UpperCenter, new(.5f, 1), new(0, -80), new(880, 28));
            prompt = Data(root, "", 15, UI.Gold, TextAnchor.UpperCenter, new(.5f, 0), new(0, 160), new(700, 22), new(.5f, 0));
            prompt.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .8f);
            promptBar = Gauge(root, "cells20", new(.5f, 0), new(-120, 150), new(240, 6), UI.Gold, HudFaint);
            promptBar.parent.gameObject.SetActive(false);
            DashCluster.Create(root);
            gameObject.SetActive(false);
        }

        static Sprite ringSprite;
        static Sprite RingSprite()
        {
            if (ringSprite) return ringSprite; const int n = 256; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n]; float r = n / 2f - 1.5f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f)); px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(1.1f - Mathf.Abs(d - r))); }
            t.SetPixels(px); t.Apply(); ringSprite = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f)); return ringSprite;
        }

        public void Show(bool on) { gameObject.SetActive(on); }
        public bool Talking => voices.childCount > 0;

        // ------------------------------------------------------------------ per frame
        float hudT;
        void Update()
        {
            var R = Run.I; float dt = Time.deltaTime;
            VoiceTick(dt); PopsTick(dt);
            voiceGlass.alpha = Mathf.MoveTowards(voiceGlass.alpha, paxCard && paxCard.name=="Passenger comms" ? 0 : 1, dt*9);
            if (bannerT > 0) { bannerT -= dt; if (bannerT <= 0) bannerRt.gameObject.SetActive(false); }
            if (paxCard != null) { paxCardT -= dt; if (paxCardT <= 0) { Destroy(paxCard.gameObject); paxCard = null; } }
            hurtCol.a = Mathf.MoveTowards(hurtCol.a, 0, dt * 1.6f); hurt.color = hurtCol;
            if (R == null || R.S == null || R.car == null) return;
            var car = R.car; var S = R.S; var cp = car.transform.position;
            bool inCab=ChaseCam.I && ChaseCam.I.view==3 && !ChaseCam.I.orbit;
            bool showInstruments=!inCab || car.flying || S.hull<=2;
            if(roadInstruments.gameObject.activeSelf!=showInstruments)
                roadInstruments.gameObject.SetActive(showInstruments);
            speed.text = Mathf.RoundToInt(car.SpeedKmh).ToString("000");
            if (speedDial) speedDial.rate = 6 + car.SpeedKmh * .9f;
            UI.SetBar(liftBar,car.lift);
            boostArc.fillAmount=(16f+Mathf.Clamp01(car.boost)*146f)/360f;
            int cardinal=Mathf.RoundToInt(Look.I.cam.transform.eulerAngles.y/45);
            for(int i=0;i<bearings.Length;i++)
                bearings[i].text=(i&1)==0?Directions[(cardinal+i-4+8)%8]:"";
            alt.text = car.flying || cp.y > 4 ? $"ALT {Mathf.RoundToInt(cp.y)}M{(cp.y > 62 ? " RESTRICTED" : "")}" : "";
            if (hullPips.Count != S.hullMax) { foreach (var p in hullPips) Destroy(p.gameObject); hullPips.Clear(); for (int i = 0; i < S.hullMax; i++) { var p = Pic(hullRow, "chevron", new Vector2(0, 1), new Vector2(i * Mathf.Min(18, 104f / Mathf.Max(1, S.hullMax)), 0), new Vector2(12, 16)); hullPips.Add(p); } }
            for (int i = 0; i < hullPips.Count; i++) hullPips[i].color = i < S.hull ? (S.hull <= 1 ? UI.Gold : UI.Amber) : HudFaint;
            for (int i = 0; i < 5; i++) { bool on = i < R.heat.Level; heatPips[i].color = on ? UI.Gold : HudFaint; }
            var h = R.heat;
            if (h.drones.Count > 0) seenTxt.text = h.seen ? "<color=#ff5a1f>SEEN</color>" : $"UNSEEN{(h.cover != null ? "\n" + h.cover : "")}";
            else seenTxt.text = h.cover != null && h.Level == 0 ? h.cover : "";
            dist.text = D.ThemeName(R.ThemeId).ToUpperInvariant(); clock.text = R.clockStr; dawn.text = R.leftStr;
            int q = R.Quota; Fill(quotaBar, S.finale ? 1 : S.cash / (float)Mathf.Max(1, q)); quotaV.text = S.finale ? "THE CROWN" : $"QUOTA  ¢{S.cash} / {q}";
            quotaFill.color = S.cash >= q ? UI.Green : UI.Gold;
            var tr = ""; for (int i = 0; i < S.TrunkSlots; i++) tr += i < S.wares.Count ? "■ " : "<color=#efe6d840>□</color> "; trunk.text = tr;
            // meter
            var fa = R.fares.active;
            mapDestination.text=fa!=null ? fa.dest.name : R.fares.offers.Count>0 ? "Nearest fare" : "Cruise for a hail";
            if (heatPips[0].transform.parent.gameObject.activeSelf != (R.heat.Level > 0))
                heatPips[0].transform.parent.gameObject.SetActive(R.heat.Level > 0);
            if (fa != null)
            {
                led.text = "¢" + Mathf.RoundToInt(fa.meter).ToString("000");
                paxDest.text = $"TO {fa.dest.name.ToUpperInvariant()}  ·  {Mathf.RoundToInt(Vector3.Distance(Flat(fa.dest.pos), Flat(cp)))}M" + (fa.dest.pad != null ? $" PAD {(fa.dest.pos.y - cp.y > 2 ? "UP " + Mathf.RoundToInt(fa.dest.pos.y - cp.y) : fa.dest.pos.y - cp.y < -2 ? "DOWN " + Mathf.RoundToInt(cp.y - fa.dest.pos.y) : "LEVEL")}" : "");
                Fill(paxBar, fa.time / fa.tmax);
                if (shownFare != fa)
                {
                    shownFare = fa; flagBg.color = UI.Cyan; flagJp.text = "賃走"; flagEn.text = fa.story != null || fa.pax.storyPortrait != null ? "STORY FARE" : "ON THE METER"; flagJp.color = flagEn.color = UI.Ink;
                    paxName.text = fa.pax.name.ToUpperInvariant(); paxTrait.text = Pax.TraitName(fa.pax.trait); paxTrait.color = UI.Paper;
                    paxFace.enabled = false;
                }
            }
            else
            {
                if (shownFare != null || flagJp.text != "空車")
                {
                    shownFare = null; flagBg.color = UI.Amber; flagJp.text = "空車"; flagEn.text = "FOR HIRE"; flagJp.color = flagEn.color = UI.Ink;
                    led.text = ""; paxName.text = "AWAITING FARE"; paxDest.text = ""; Fill(paxBar, 0); paxFace.enabled = false;
                }
                var hint = R.ThemeId == "lantern" && R.fares.offers.Exists(o => o.story != null)
                    ? "Pim is waiting by the tide gauge."
                    : "Find a hail - kerb or rooftop";
                if (paxTrait.text != hint) paxTrait.text = hint;
            }
            operationBanner.gameObject.SetActive(fa!=null); paxBar.parent.gameObject.SetActive(fa!=null);
            paxTrait.enabled = fa == null;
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
                compass.text = $"{Arrow8(ang)}   {Mathf.RoundToInt(to.magnitude)} M{(Mathf.Abs(dy) > 6 ? (dy > 0 ? " ↑" + Mathf.RoundToInt(dy) : " ↓" + Mathf.RoundToInt(-dy)) : "")}";
                compass.color = UI.Paper;
            }
            else compass.text = "";
            compass.transform.parent.gameObject.SetActive(tgt!=null);
            // prompt
            var b = R.fares.boarding;
            if (b != null) { prompt.text = "PICKING UP"; promptBar.parent.gameObject.SetActive(true); Fill(promptBar, b.Value.t / .9f); }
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
            if (mapTex == null || mapTex.width != W || mapTex.height != H)
            {
                if (mapTex) Destroy(mapTex);
                mapTex = new Texture2D(W, H, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            }
            var px = new Color32[W * H];
            var occ = new bool[W * H];
            foreach (var b in city.buildings)
            {
                int x0 = Mathf.Clamp((int)(b.min.x + 40), 0, W - 1), x1 = Mathf.Clamp((int)(b.max.x + 40), 0, W - 1), z0 = Mathf.Clamp((int)(b.min.z + 40), 0, H - 1), z1 = Mathf.Clamp((int)(b.max.z + 40), 0, H - 1);
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) occ[z * W + x] = true;
            }
            var mass = new Color32(45,92,81,210);
            var boundary = new Color32(100,169,151,175);
            for (int z=1;z<H-1;z++)
                for (int x=1;x<W-1;x++)
                {
                    int i=z*W+x;
                    if (occ[i]) px[i]=occ[i-1] && occ[i+1] && occ[i-W] && occ[i+W] ? mass : boundary;
                }
            if (city.HasSkyline)
            {
                var route=new Color32(140,231,208,176);
                int z=(int)City.SkylineZ+40;
                for (int x=185+40;x<=418+40 && x<W;x++)
                    for (int y=z-2;y<=z+2 && y<H;y++) px[y*W+x]=route;
                if (city.HasRelay)
                {
                    int cx=(int)City.RelayPad.x+40, cy=(int)City.RelayPad.z+40;
                    for (int y=cy-8;y<=cy+8 && y<H;y++)
                        for (int x=cx-9;x<=cx+9 && x<W;x++) px[y*W+x]=route;
                }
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
            float na = (yaw) * Mathf.Deg2Rad; var nd = new Vector2(-Mathf.Sin(na), Mathf.Cos(na)); north.rectTransform.anchoredPosition = nd * 150;
            int n = 0;
            void Mark(Vector3 p, Color col, float size)
            {
                if (n >= marks.Count) { var im = UI.Img(markers, col, Vector2.zero, Vector2.zero, Vector2.one * size); im.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0); marks.Add(im); }
                var m = marks[n++]; m.gameObject.SetActive(true); m.color = col; m.rectTransform.sizeDelta = Vector2.one * size;
                // clamp to the ring
                var rel = new Vector2(p.x - cp.x, p.z - cp.z) * mapScale; float lim = rel.magnitude; if (lim > 104) rel *= 104 / lim;
                m.rectTransform.anchoredPosition = rel + new Vector2(cp.x + 40, cp.z + 40) * mapScale;
            }
            foreach (var p in R.fares.pads) Mark(p.pos, new Color(1, 1, 1, .35f), 5);
            foreach (var (pos, k) in R.fares.Targets()) Mark(pos, k is "dest" or "story" ? UI.Amber : UI.Paper, k is "dest" or "story" ? 11 : 8);
            if (R.gateOpen) Mark(Gate.I.Pos, UI.Amber, 12);
            foreach (var d in R.heat.drones) Mark(d.pos, d.sees ? UI.Amber : new Color(1, .35f, .12f, .45f), 6);
            for (int i = n; i < marks.Count; i++) marks[i].gameObject.SetActive(false);
            Route(R, cp);
        }

        // ---- the route: a flowing line of gold along the street grid to the destination, a big pulsing diamond on it,
        //      and an edge chevron when the destination is past the rim of the map
        readonly List<Image> routeDots = new(); Image destMark, destEdge; readonly List<Vector3> routePts = new();
        void Route(Run R, Vector3 cp)
        {
            Vector3? goal = null; bool story = false;
            foreach (var (pos, k) in R.fares.Targets()) if (k is "dest" or "story") { goal = pos; story = k == "story"; break; }
            if (goal == null && R.gateOpen) goal = Gate.I.Pos;
            if (goal == null) { float best = 1e9f; foreach (var (pos, k) in R.fares.Targets()) { float dd = (pos - cp).sqrMagnitude; if (dd < best) { best = dd; goal = pos; } } }
            if (destMark == null)
            {
                destMark = Pic(markers, "diamond", Vector2.zero, Vector2.zero, new(22, 22), new(.5f, .5f), UI.Gold);
                UI.Fui(destMark.transform, "Target01", UI.Gold, new(.5f, .5f), Vector2.zero, new(46, 46), new(.5f, .5f), 40);
                destEdge = Pic((RectTransform)mapRot.parent, "chevron", new(.5f, .5f), Vector2.zero, new(18, 24), new(.5f, .5f), UI.Gold);
            }
            if (goal == null) { destMark.enabled = destEdge.enabled = false; foreach (var d in routeDots) d.enabled = false; return; }
            var g = goal.Value; var col = story ? UI.Amber : UI.Gold;
            // L-shaped route on the grid: along the road you're on to the cross street nearest the goal, then across
            routePts.Clear(); routePts.Add(cp);
            float P = City.P; float gx = Mathf.Round(cp.x / P) * P, gz = Mathf.Round(cp.z / P) * P;
            bool onX = Mathf.Abs(cp.x - gx) < Mathf.Abs(cp.z - gz);     // driving along a north-south road
            if (onX) { float tz = Mathf.Round(g.z / P) * P; routePts.Add(new Vector3(gx, 0, tz)); routePts.Add(new Vector3(Mathf.Round(g.x / P) * P, 0, tz)); }
            else { float tx = Mathf.Round(g.x / P) * P; routePts.Add(new Vector3(tx, 0, gz)); routePts.Add(new Vector3(tx, 0, Mathf.Round(g.z / P) * P)); }
            routePts.Add(g);
            int n = 0; float phase = Time.unscaledTime * 18f, step = 9;
            for (int s = 0; s < routePts.Count - 1; s++)
            {
                var a = routePts[s]; var b = routePts[s + 1]; float len = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                for (float d = 0; d < len; d += step)
                {
                    var p = Vector3.Lerp(a, b, d / Mathf.Max(.01f, len));
                    var rel = new Vector2(p.x - cp.x, p.z - cp.z) * mapScale; if (rel.magnitude > 108) continue;
                    if (n >= routeDots.Count) { var im = UI.Img(markers, col, Vector2.zero, Vector2.zero, new(5, 5)); im.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0); im.raycastTarget = false; routeDots.Add(im); }
                    var dot = routeDots[n++]; dot.enabled = true;
                    float flow = Mathf.Repeat((d + s * 1000) * .11f - phase * .11f, 1);
                    dot.color = new Color(col.r, col.g, col.b, .45f + .55f * (flow < .25f ? 1 : 0));
                    dot.rectTransform.sizeDelta = Vector2.one * (flow < .25f ? 6 : 4.5f);
                    dot.rectTransform.anchoredPosition = rel + new Vector2(cp.x + 40, cp.z + 40) * mapScale;
                    if (n > 160) break;
                }
            }
            for (int i = n; i < routeDots.Count; i++) routeDots[i].enabled = false;
            var gr = new Vector2(g.x - cp.x, g.z - cp.z) * mapScale; bool inside = gr.magnitude <= 104;
            float pulse = 1 + .18f * Mathf.Sin(Time.unscaledTime * 6);
            destMark.enabled = inside; destMark.color = col; destMark.rectTransform.SetAsLastSibling();
            destMark.rectTransform.anchoredPosition = gr + new Vector2(cp.x + 40, cp.z + 40) * mapScale; destMark.rectTransform.sizeDelta = Vector2.one * 24 * pulse;
            destEdge.enabled = !inside; destEdge.color = col;
            if (!inside)
            {
                // the chevron sits on the rim in screen space (the map rotates), pointing out toward the goal
                float yaw = mapRot.localEulerAngles.z * Mathf.Deg2Rad; var dir = gr.normalized;
                var sd = new Vector2(dir.x * Mathf.Cos(yaw) - dir.y * Mathf.Sin(yaw), dir.x * Mathf.Sin(yaw) + dir.y * Mathf.Cos(yaw));
                destEdge.rectTransform.anchoredPosition = sd * 118; destEdge.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(sd.y, sd.x) * Mathf.Rad2Deg);
                destEdge.rectTransform.localScale = Vector3.one * pulse;
            }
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
            var (who, text) = voiceQ.Dequeue(); var col = UI.Hex(Parliament.DisplayCol(who)); var name = Parliament.DisplayName(who);
            int inst = Parliament.Instrument(who); if (inst >= 0) name += "   ·   " + Parliament.Instruments[inst];
            DashCluster.I?.Speak(who); NightShift.Voice.Say(who, text, true, D.IsVoice(who));
            var rt = UI.Node(voices, "voice", new Vector2(0, 0), Vector2.zero, new Vector2(640, 90), new Vector2(0, 0));
            string who2 = Parliament.DisplayName(who).ToUpperInvariant(); string inst2 = inst >= 0 ? Parliament.Instruments[inst] : "";
            float tagW = who2.Length * 11.5f + 34;
            Pic(rt, "tag", new Vector2(0, 1), Vector2.zero, new Vector2(tagW, 24), null, col, Image.Type.Sliced);
            UI.Txt(rt, who2, UI.PxB, 16, UI.Ink, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(8, 0), new Vector2(tagW, 24), null, .14f);
            if (inst2 != "") UI.Txt(rt, inst2.ToUpperInvariant(), UI.PxB, 13, col, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(tagW + 10, 0), new Vector2(200, 24), null, .22f);
            UI.Img(rt, col, new Vector2(0, 1), new Vector2(-10, 0), new Vector2(2, 90));
            var tx = Words(rt, text, 23, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, -30), new Vector2(620, 64));
            var gs = tx.GetGenerationSettings(new Vector2(620, 0)); float h = Mathf.Min(90, tx.cachedTextGeneratorForLayout.GetPreferredHeight(text, gs) / tx.pixelsPerUnit) + 36; rt.sizeDelta = new Vector2(640, h);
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
            if (board)
            {
                paxCard = UI.Node(root,"Passenger comms",new(0,0),new(42,66),new(425,209),new(0,0));
                paxCardT = 11;
                var lines = DispatchDrawing.Attach(paxCard,"Comms surround");
                var border = new Color(.88f,.91f,.89f,.74f);
                lines.Face(new Color(.039f,.065f,.082f,.91f),new(15,0),new(415,0),new(425,11),new(425,193),new(413,209),new(0,209),new(0,15));
                lines.Stroke(border,1,new(0,209),new(0,15),new(15,0),new(415,0),new(425,11),new(425,193),new(413,209),new(0,209));
                lines.Stroke(UI.Paper,2,new(17,43),new(17,19),new(41,19));
                lines.Stroke(UI.Hair,1,new(167,52),new(408,52));
                var face = UI.Profile(paxCard,p.Face,new(0,1),new(17,-18),new(137,173));
                if (p.Face && p.Face.width == p.Face.height) face.uvRect = new Rect(.105f,0,.79f,1);
                UI.Txt(paxCard,p.name,UI.Mono,18,UI.Paper,TextAnchor.MiddleLeft,new(0,1),new(168,-15),new(133,28));
                UI.Lbl(paxCard,"// Comms",new(0,1),new(227,-24),new(122,15),UI.Paper,size:12,track:.15f);
                for (int i=0;i<16;i++)
                {
                    float height = 2 + 18 * Mathf.Exp(-Mathf.Pow((i - 7f) * .18f, 2)) * Mathf.PerlinNoise(i * .79f, 1.6f);
                    UI.Img(paxCard,UI.Paper,new(0,1),new(359+i*2.9f,-28),new(1.4f,height),new(.5f,.5f));
                }
                var message = UI.Txt(paxCard,p.hello,UI.Mono,15,UI.Paper,TextAnchor.UpperLeft,new(0,1),new(175,-68),new(235,125),line:1.28f);
                message.resizeTextForBestFit=true; message.resizeTextMinSize=12; message.resizeTextMaxSize=15;
                return;
            }

            var rt = Screens.Console(root,"Fare receipt",new(0,0),new(42,50),new(446,304),UI.Amber);
            paxCard=rt; paxCardT=6f;
            UI.Lbl(rt, (board ? $"JOB {jobNo:00}   /   " : "RECEIPT   /   ") + (f.story != null ? "STORY" : Pax.TraitName(p.trait).ToUpperInvariant()), new Vector2(0, 1), new Vector2(28, -26), new Vector2(400, 14), UI.Dim, TextAnchor.UpperLeft, 10, null, .26f);
            var dot = UI.Img(rt, UI.Amber, new Vector2(1, 1), new Vector2(-28, -32), new Vector2(7, 7), new Vector2(1, .5f)); dot.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0);
            var fb = UI.Img(rt, new Color(1, 1, 1, .06f), new Vector2(0, 1), new Vector2(28, -52), new Vector2(56, 70)); fb.sprite = UI.Rounded("face", Color.white, new Color(1, 1, 1, 0), 6, 0); fb.type = Image.Type.Sliced; fb.pixelsPerUnitMultiplier = .5f; fb.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            UI.Profile(fb.transform, p.Face, new Vector2(.5f, .5f), Vector2.zero, new Vector2(56, 70));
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
        // ------------------------------------------------------------------ hails and back-seat talk: Disco-style checks
        public void CloseHail() { if (hailRt != null) Destroy(hailRt.gameObject); hailRt = null; }
        RectTransform HailBox(string who, string line, Texture face, Color frame, (string skill, string text, int diff, float p)[] opts)
        {
            CloseHail();
            var rt = Screens.Console(root,"Incoming hail",new(1,0),new(-33,218),new(510,150+opts.Length*40),UI.Amber); hailRt = rt;
            var fb = UI.Img(rt, UI.Hex("120c1a"), new Vector2(0, 1), new Vector2(16, -16), new Vector2(72, 90)); UI.Profile(fb.transform, face, new Vector2(.5f, .5f), Vector2.zero, new Vector2(72, 90));
            UI.Txt(rt, who, UI.Px, 11, frame, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(102, -16), new Vector2(384, 16), null, .12f);
            UI.Txt(rt, line, UI.Body, 17, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(102, -36), new Vector2(384, 80));
            var oc = UI.Node(rt, "opts", new Vector2(0, 1), new Vector2(16, -116), new Vector2(478, opts.Length * 40));
            for (int i = 0; i < opts.Length; i++)
            {
                var o = opts[i];
                UI.Img(oc,UI.Hair,new(0,1),new(0,4-i*40),new(478,1));
                UI.Txt(oc, $"<color=#ff5a1f>{i + 1}</color>  <color={D.SkillCol(o.skill)}>[{o.skill} {D.DiffName(o.diff)} {o.diff}]</color>  {o.text}", UI.Body, 15, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, -i * 40), new Vector2(409, 38));
                UI.Txt(oc, $"{Mathf.RoundToInt(o.p * 100)}%", UI.Px, 12, UI.Dim, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(0, -i * 40), new Vector2(60, 18), new Vector2(1, 1));
            }
            UI.Bar(rt, new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(478, 6), frame == UI.Mag ? "c" : "a", out hailTimer, new Vector2(.5f, 0));
            return rt;
        }
        public void Hail(Heat.Hail h, RunState run, Action<int> onPick)
        {
            var opts = D.L(D.G(h.def, "opts")); var o = new (string, string, int, float)[opts.Count];
            for (int i = 0; i < o.Length; i++) { var x = D.L(opts[i]); o[i] = ((string)x[0], (string)x[1], h.diffs[i], run.Odds((string)x[0], h.diffs[i])); }
            HailBox("INCOMING · HALCYON", $"“{D.S(h.def, "open")}”", Portraits.Story("halcyon")??Portraits.Get("halcyon"), UI.Mag, o);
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
            box.sizeDelta = new Vector2(box.sizeDelta.x, Mathf.Max(box.sizeDelta.y, 292));
            var wheel = Wheel.Make(box, new Vector2(16, -112), 92, res);
            yield return wheel.Spin(res);
            UI.Txt(box, reply, UI.Body, 17, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(16, -214), new Vector2(478, 60));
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
