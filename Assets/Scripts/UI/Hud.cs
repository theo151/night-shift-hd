using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The driving HUD, in the v2.1 layout: the meter (空車 / 賃走 badge, red LCD money, the passenger's portrait and
    /// timer), the shift panel (district, clock, dawn countdown, sales vs quota, heading arrow), a round minimap with
    /// heat pips, the speed panel (LIFT, BOOST, HULL), the talk box (radio and passengers, with portraits), style pops
    /// with the chain multiplier, and banners.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public Canvas canvas; RectTransform root;
        Text badge, money, meterName, meterLine, district, clockT, dawnT, salesT, distT, speedT, modeT, chainT, bannerT, bannerSub, talkName, talkLine, hint;
        Image badgeBg, meterBar, liftBar, boostBar, arrow, talkAccent, hurtFlash; RawImage meterFace, talkFace, map; RectTransform mapRot, arrowRt, bannerRt, talkRt;
        readonly List<Image> hullPips = new(), heatPips = new(); readonly List<(Text t, float life)> pops = new();
        readonly List<RectTransform> markers = new();
        float talkT, bannerT2, hurtT; int shownCred; Texture2D mapTex; Vector2 mapWorld;

        public static Hud Create(Transform canvasRoot) { var go = new GameObject("HUD", typeof(RectTransform)); go.transform.SetParent(canvasRoot, false); I = go.AddComponent<Hud>(); I.Build(); return I; }

        void Build()
        {
            root = (RectTransform)transform; root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            var h = root;
            // ---- meter (top left)
            var mp = UI.Panel(h, new Vector2(0, 1), new Vector2(28, -28), new Vector2(560, 176), UI.Amber);
            badgeBg = UI.Img(mp, UI.Hex("7a0c18"), new Vector2(0, 1), new Vector2(14, -14), new Vector2(210, 46));
            badge = UI.Txt(badgeBg.rectTransform, "空車  VACANT", UI.Jp, 30, UI.Hex("ff5a5a"), TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(12, 0), new Vector2(200, 40), new Vector2(0, .5f));
            money = UI.Txt(mp, "¢000", UI.Big, 58, UI.Hex("ff3a3a"), TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-18, -8), new Vector2(260, 64));
            var faceFrame = UI.Panel(mp, new Vector2(0, 0), new Vector2(14, 14), new Vector2(100, 100), new Color(1, 1, 1, .2f), null, UI.InkSolid);
            meterFace = UI.Raw(faceFrame, null, new Vector2(.5f, .5f), Vector2.zero, new Vector2(92, 92)); meterFace.color = new Color(1, 1, 1, .1f);
            meterName = UI.Txt(mp, "NO FARE", UI.Label, 22, UI.White, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(130, 92), new Vector2(410, 30), new Vector2(0, 0));
            meterLine = UI.Txt(mp, "Find a hail - kerb or rooftop", UI.Text_, 22, new Color(1, 1, 1, .8f), TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(130, 54), new Vector2(410, 40), new Vector2(0, 0));
            meterBar = UI.Bar(mp, UI.Gold, new Vector2(0, 0), new Vector2(130, 30), new Vector2(410, 6));
            // ---- shift panel (top centre)
            var cp = UI.Panel(h, new Vector2(.5f, 1), new Vector2(0, -28), new Vector2(420, 178), UI.Amber);
            district = UI.Txt(cp, "LANTERN MARKET", UI.Label, 20, UI.Gold, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -12), new Vector2(400, 26));
            clockT = UI.Txt(cp, "22:00", UI.Big, 66, UI.White, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -34), new Vector2(400, 70));
            dawnT = UI.Txt(cp, "", UI.Jp, 20, new Color(1, 1, 1, .75f), TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -104), new Vector2(400, 26));
            salesT = UI.Txt(cp, "", UI.Jp, 20, UI.White, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, -132), new Vector2(240, 26));
            arrow = UI.Img(cp, UI.Gold, new Vector2(1, 1), new Vector2(-120, -146), new Vector2(18, 18)); arrowRt = arrow.rectTransform; arrowRt.pivot = new Vector2(.5f, .5f);
            UI.Img(arrowRt, UI.Gold, new Vector2(.5f, 1), new Vector2(0, 6), new Vector2(6, 14));
            distT = UI.Txt(cp, "", UI.Label, 20, UI.Gold, TextAnchor.UpperLeft, new Vector2(1, 1), new Vector2(-100, -134), new Vector2(100, 26), new Vector2(0, 1));
            // ---- minimap (top right)
            var mm = UI.Node(h, "Minimap", new Vector2(1, 1), new Vector2(-28, -28), new Vector2(270, 270));
            var ring = UI.Raw(mm, Circle(256, true), new Vector2(.5f, .5f), Vector2.zero, new Vector2(270, 270)); ring.color = UI.Amber;
            var maskRt = UI.Node(mm, "Mask", new Vector2(.5f, .5f), Vector2.zero, new Vector2(256, 256));
            var mimg = maskRt.gameObject.AddComponent<RawImage>(); mimg.texture = Circle(256, false); var mask = maskRt.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = true; mimg.color = UI.InkSolid;
            mapRot = UI.Node(maskRt, "Rot", new Vector2(.5f, .5f), Vector2.zero, new Vector2(10, 10));
            map = UI.Raw(mapRot, null, new Vector2(.5f, .5f), Vector2.zero, new Vector2(512, 512));
            var me = UI.Img(maskRt, UI.White, new Vector2(.5f, .5f), Vector2.zero, new Vector2(12, 12)); me.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            UI.Txt(h, "警戒", UI.Jp, 18, UI.Hex("ff5a5a"), TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-232, -306), new Vector2(60, 24));
            for (int i = 0; i < 5; i++) heatPips.Add(UI.Img(h, new Color(1, 1, 1, .12f), new Vector2(1, 1), new Vector2(-196 + i * 30, -306), new Vector2(22, 18), new Vector2(0, .5f)));
            // ---- speed (bottom centre)
            var sp = UI.Panel(h, new Vector2(.5f, 0), new Vector2(0, 26), new Vector2(520, 124), UI.Amber);
            speedT = UI.Txt(sp, "000", UI.Big, 84, UI.White, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(22, 10), new Vector2(200, 90), new Vector2(0, .5f));
            UI.Txt(sp, "KM/H", UI.Label, 16, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(28, 30), new Vector2(100, 20), new Vector2(0, 0));
            modeT = UI.Txt(sp, "DRIVE", UI.Label, 18, UI.Gold, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(230, -12), new Vector2(270, 22), new Vector2(0, 1));
            UI.Txt(sp, "LIFT", UI.Label, 15, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(230, -44), new Vector2(80, 20), new Vector2(0, 1));
            liftBar = UI.Bar(sp, UI.Cyan, new Vector2(0, 1), new Vector2(320, -53), new Vector2(170, 10));
            UI.Txt(sp, "BOOST", UI.Label, 15, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(230, -70), new Vector2(80, 20), new Vector2(0, 1));
            boostBar = UI.Bar(sp, UI.Pink, new Vector2(0, 1), new Vector2(320, -79), new Vector2(170, 10));
            UI.Txt(sp, "HULL", UI.Label, 15, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(230, -96), new Vector2(80, 20), new Vector2(0, 1));
            for (int i = 0; i < 8; i++) hullPips.Add(UI.Img(sp, UI.Gold, new Vector2(0, 1), new Vector2(320 + i * 22, -105), new Vector2(16, 12), new Vector2(0, .5f)));
            // ---- chain + pops (centre)
            chainT = UI.Txt(h, "", UI.Label, 30, UI.Pink, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 250), new Vector2(900, 40));
            // ---- banner
            bannerRt = UI.Node(h, "Banner", new Vector2(.5f, 1), new Vector2(0, -250), new Vector2(1200, 120));
            bannerT = UI.Txt(bannerRt, "", UI.Label, 54, UI.Gold, TextAnchor.UpperCenter, new Vector2(.5f, 1), Vector2.zero, new Vector2(1200, 64));
            bannerSub = UI.Txt(bannerRt, "", UI.Text_, 28, UI.White, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -66), new Vector2(1200, 40));
            // ---- talk box (bottom left)
            talkRt = UI.Panel(h, new Vector2(0, 0), new Vector2(28, 26), new Vector2(720, 132), new Color(1, 1, 1, .08f));
            talkAccent = UI.Img(talkRt, UI.Cyan, new Vector2(0, 0), Vector2.zero, new Vector2(5, 132), new Vector2(0, 0));
            var tf = UI.Panel(talkRt, new Vector2(0, .5f), new Vector2(16, 0), new Vector2(104, 104), new Color(1, 1, 1, .2f), new Vector2(0, .5f), UI.InkSolid);
            talkFace = UI.Raw(tf, null, new Vector2(.5f, .5f), Vector2.zero, new Vector2(96, 96));
            talkName = UI.Txt(talkRt, "", UI.Label, 18, UI.Cyan, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(136, -14), new Vector2(570, 24), new Vector2(0, 1));
            talkLine = UI.Txt(talkRt, "", UI.Text_, 25, UI.White, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(136, -42), new Vector2(570, 90), new Vector2(0, 1));
            talkRt.gameObject.SetActive(false);
            hint = UI.Txt(h, "DRIVE <color=#ffd36a>WASD</color>   DRIFT <color=#ffd36a>SPACE</color>   BOOST <color=#ffd36a>SHIFT</color>   LIFT <color=#ffd36a>E</color>   CLIMB/DIVE <color=#ffd36a>SPACE C</color>   VIEW <color=#ffd36a>V</color>   PAUSE <color=#ffd36a>ESC</color>",
                UI.Label, 14, UI.Dim, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-24, 14), new Vector2(1100, 24), new Vector2(1, 0));
            hurtFlash = UI.Img(h, new Color(1, 0, .1f, 0), new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000));
            gameObject.SetActive(false);
        }

        static Texture2D Circle(int s, bool ringOnly)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false); var px = new Color32[s * s]; float c = (s - 1) / 2f;
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = ringOnly ? Mathf.Clamp01((1 - d) * c) * Mathf.Clamp01((d - .93f) * c) : Mathf.Clamp01((1 - d) * c);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            t.SetPixels32(px); t.Apply(); return t;
        }

        /// <summary>Paint the minimap from the city grid: roads, sidewalks, blocks; the plaza if there is one.</summary>
        public void BuildMap(City city)
        {
            int S = 512; mapWorld = new Vector2(city.SizeX, city.SizeZ);
            mapTex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S]; var block = new Color32(40, 26, 52, 255); var walk = new Color32(74, 54, 86, 255); var road = new Color32(22, 14, 30, 255); var line = new Color32(120, 90, 60, 255);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float wx = x / (float)S * city.SizeX, wz = y / (float)S * city.SizeZ;
                float dx = Mathf.Abs(wx - Mathf.Round(wx / City.P) * City.P), dz = Mathf.Abs(wz - Mathf.Round(wz / City.P) * City.P);
                float dmin = Mathf.Min(dx, dz);
                px[y * S + x] = dmin < City.Road ? (dmin < .5f ? line : road) : dmin < City.Road + City.Walk ? walk : block;
            }
            mapTex.SetPixels32(px); mapTex.Apply(); map.texture = mapTex;
        }

        public void Show(bool on) => gameObject.SetActive(on);
        public bool Talking => talkT > .3f;

        // ---- API used by the game
        public void Talk(string name, string colHex, string line, Texture2D face, float secs)
        {
            var c = UI.Hex(colHex); talkName.text = name; talkName.color = c; talkAccent.color = c; talkLine.text = line; talkFace.texture = face; talkFace.color = face != null ? Color.white : new Color(0, 0, 0, 0);
            talkT = secs; talkRt.gameObject.SetActive(true);
        }
        public void Say(string who, string line, float secs) => Talk(who, "ffd36a", line, null, secs);
        public void Toast(string s, float secs) => Banner(s, "");
        public void Banner(string title, string sub) { bannerT.text = title; bannerSub.text = sub; bannerT2 = 3.2f; Sfx.Play("whoosh", .4f, 1.3f); }
        public void Pop(string label, float pts)
        {
            var t = UI.Txt(root, pts > 0 ? $"{label}  <size=26><color=#ffffff>+{Mathf.RoundToInt(pts)}</color></size>" : label, UI.Label, pts >= 200 ? 42 : 32, pts >= 200 ? UI.Gold : UI.Pink, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(Random.Range(-60f, 60f), 160), new Vector2(900, 50));
            pops.Add((t, 1.4f));
        }
        public void Banked(int v) { var t = UI.Txt(root, $"STYLE BANKED  {v:N0}", UI.Label, 28, UI.Green, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 210), new Vector2(900, 40)); pops.Add((t, 1.6f)); }
        public void Dropped() { var t = UI.Txt(root, "CHAIN DROPPED", UI.Label, 26, UI.Red, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 210), new Vector2(900, 40)); pops.Add((t, 1.2f)); }
        public void Cash(int c) { var t = UI.Txt(root, $"+¢{c}", UI.Big, 40, UI.Hex("ff5a5a"), TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(380, -190), new Vector2(200, 50)); pops.Add((t, 1.2f)); }
        public void Hurt() { hurtT = .5f; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var (t, life) = pops[i]; life -= dt; pops[i] = (t, life);
                t.rectTransform.anchoredPosition += Vector2.up * dt * 60; var c = t.color; c.a = Mathf.Clamp01(life * 2); t.color = c;
                if (life <= 0) { Destroy(t.gameObject); pops.RemoveAt(i); }
            }
            bannerT2 -= dt; float ba = Mathf.Clamp01(bannerT2 * 2); bannerT.color = new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, ba); bannerSub.color = new Color(1, 1, 1, ba);
            bannerRt.localScale = Vector3.one * (1 + Mathf.Max(0, bannerT2 - 2.9f) * .6f);
            talkT -= dt; if (talkT <= 0 && talkRt.gameObject.activeSelf) talkRt.gameObject.SetActive(false);
            hurtT -= dt; hurtFlash.color = new Color(1, 0, .1f, Mathf.Clamp01(hurtT) * .35f);
            var R = Run.I; if (R == null || R.car == null) return;
            var car = R.car;
            // meter
            var job = Jobs.I.active;
            if (job != null)
            {
                badge.text = "賃走  HIRED"; badge.color = UI.Green; badgeBg.color = UI.Hex("0c4a2a");
                meterName.text = job.kind == Jobs.Kind.Fare ? job.name.ToUpperInvariant() : Jobs.KindName[job.kind];
                meterLine.text = job.kind == Jobs.Kind.Stunt ? $"Style {Mathf.RoundToInt(Style.rideStyle + Style.chain * Style.Mult)} / {Mathf.RoundToInt(job.styleGoal)}" : (job.trait != null ? job.trait.name : "Deliver to the green beacon") + $"   {Mathf.CeilToInt(Mathf.Max(0, job.time))}s";
                meterFace.texture = job.kind == Jobs.Kind.Fare ? Painter.Face(job.face) : null; meterFace.color = job.kind == Jobs.Kind.Fare ? Color.white : new Color(1, 1, 1, .1f);
                UI.SetBar(meterBar, job.time / job.timeMax, 410); meterBar.color = job.time < 10 ? UI.Red : UI.Gold;
            }
            else
            {
                badge.text = "空車  VACANT"; badge.color = UI.Hex("ff5a5a"); badgeBg.color = UI.Hex("7a0c18");
                meterName.text = R.boss ? "THE WARDEN" : "NO FARE"; meterLine.text = R.boss ? $"Pylons {Spire.I?.PylonsLeft ?? 0} left   ·   core {Spire.I?.CoreHits ?? 0}/3" : "Find a hail - kerb or beacon";
                meterFace.texture = null; meterFace.color = new Color(1, 1, 1, .06f); UI.SetBar(meterBar, 0, 410);
            }
            shownCred = (int)Mathf.MoveTowards(shownCred, R.cred, Mathf.Max(1, Mathf.Abs(R.cred - shownCred) * dt * 6));
            money.text = $"¢{shownCred:000}";
            // shift
            district.text = R.theme != null ? R.theme.name : "";
            float played = R.clockMax - R.clock; int mins = Mathf.FloorToInt(played / R.clockMax * 360); clockT.text = $"{(22 + mins / 60) % 24:00}:{mins % 60:00}";
            int left = Mathf.CeilToInt(Mathf.Max(0, R.clock)); dawnT.text = R.curfew ? "<color=#ff5a5a>門限  CURFEW · GET TO THE GATE</color>" : $"{(R.boss ? "夜明け DAWN" : "門限 CURFEW")}  {left / 60}:{left % 60:00}";
            salesT.text = R.boss ? "" : $"売上  ¢{R.earned}/{R.quota}"; salesT.color = R.quotaMet ? UI.Green : UI.White;
            Vector3? target = Jobs.I.Target; if (target == null && !R.boss) { if (R.quotaMet || R.curfew) target = Gate.I.Pos; else { float best = 1e9f; foreach (var j in Jobs.I.board) { float d = (j.from - car.transform.position).sqrMagnitude; if (d < best) { best = d; target = j.from; } } } }
            if (R.boss && Spire.I != null) target = Spire.I.Target;
            var cam = Look.I.cam.transform;
            if (target != null)
            {
                var to = target.Value - car.transform.position; to.y = 0; var f = cam.forward; f.y = 0;
                arrowRt.localRotation = Quaternion.Euler(0, 0, -Vector3.SignedAngle(f, to, Vector3.up)); distT.text = $"{Mathf.RoundToInt(to.magnitude)}M"; arrow.enabled = true;
            }
            else { arrow.enabled = false; distT.text = ""; }
            // minimap: north-up texture rotated by camera heading, player at centre (100 m to the edge)
            if (mapTex != null)
            {
                float scale = 512f / mapWorld.x * 1.28f; map.rectTransform.sizeDelta = new Vector2(512, 512) * 1.28f;
                var cpz = car.transform.position; map.rectTransform.anchoredPosition = new Vector2(-(cpz.x - mapWorld.x / 2) * scale, -(cpz.z - mapWorld.y / 2) * scale);
                mapRot.localRotation = Quaternion.Euler(0, 0, cam.eulerAngles.y);
                int mi = 0;
                void Mark(Vector3 w, Color c, float size)
                {
                    if (mi >= markers.Count) { var im = UI.Img(map.rectTransform.parent, c, new Vector2(.5f, .5f), Vector2.zero, Vector2.one * size); markers.Add(im.rectTransform); }
                    var rt = markers[mi++]; rt.gameObject.SetActive(true); rt.GetComponent<Image>().color = c; rt.sizeDelta = Vector2.one * size;
                    var d = new Vector2(w.x - cpz.x, w.z - cpz.z) * scale; float r = d.magnitude; if (r > 120) d = d / r * 120;
                    rt.anchoredPosition = d; rt.localRotation = Quaternion.Euler(0, 0, 45);
                }
                foreach (var j in Jobs.I.board) Mark(j.from, Jobs.KindCol[j.kind], 14);
                if (Jobs.I.Target != null) Mark(Jobs.I.Target.Value, UI.Green, 18);
                if (!R.boss && (R.quotaMet || R.curfew)) Mark(Gate.I.Pos, UI.Pink, 20);
                if (R.boss && Spire.I != null) Mark(Spire.I.Target, UI.Pink, 20);
                for (; mi < markers.Count; mi++) markers[mi].gameObject.SetActive(false);
            }
            for (int i = 0; i < 5; i++) heatPips[i].color = i < R.HeatLevel ? UI.Hex("ff3a3a") : new Color(1, 1, 1, .12f);
            // speed
            speedT.text = $"{Mathf.RoundToInt(car.SpeedKmh):000}";
            modeT.text = car.flying ? "FLIGHT" : car.drifting ? "DRIFT" : car.boosting ? "BOOST" : "DRIVE";
            UI.SetBar(liftBar, car.lift, 170); UI.SetBar(boostBar, car.boost, 170);
            for (int i = 0; i < hullPips.Count; i++) { hullPips[i].gameObject.SetActive(i < R.hullMax); hullPips[i].color = i < R.hull ? UI.Gold : new Color(1, 1, 1, .15f); }
            chainT.text = Style.chain > 0 ? $"{Style.last}   ×{Style.Mult:0.0}   <color=#ffffff>{Mathf.RoundToInt(Style.chain):N0}</color>" : "";
        }
    }
}
