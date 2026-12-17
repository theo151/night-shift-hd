using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// THE NIGHT RIDERS. Three warning lights sometimes come on for no mechanical reason: AMBER (check engine) is curious,
    /// RED (brake) is hostile, BLUE (high beam) is gentle. When you're exhausted the rear-view mirror shows three figures
    /// in the back seat, faces lost in glare, each lit by one of those colours. They ask questions. The last one is always
    /// "Who's driving?". Fatigue also lets in passengers who aren't there: they ride, they talk, they leave nothing, and
    /// the receipt says "no record". Only YOUR OWN plate makes the Riders speak to you by name.
    /// </summary>
    public static class NightRiders
    {
        /// <summary>Current intensity of the amber, red and blue warning lights (0..1), read by the dash.</summary>
        public static readonly float[] Warn = new float[3];
        static float flickT, barkT = 50, mirrorCD = 30; static int phantomsThisDistrict; static string lastDistrict;
        public static bool MirrorOpen;

        static readonly string[] Amber = { "Where are we going? No. Where are we really going?", "Do you always take this corner so carefully? The last driver didn't.", "What did the last passenger leave on the seat? Check. Go on.", "How many times have you driven past your own building tonight?" };
        static readonly string[] Red = { "Do you even remember buying this car?", "You're late. You're always late. You'll be late at five.", "Stop pretending the wheel answers to you.", "We counted the fares. We counted the ones that weren't there." };
        static readonly string[] Blue = { "Rest your eyes at the next light. We'll watch the road.", "You're doing fine. You're doing better than the last one did.", "There's no shame in going home early.", "The rain is warm tonight. Did you notice?" };
        static readonly string[] OwnPlate = { "Oh. It's you. We know that plate.", "You put the old plate back on. Why would you do that?", "Welcome back. We kept your seat warm." };

        static GameObject mirrorGo, mirrorLayer; class Runner : MonoBehaviour { }
        public static void Reset()
        {
            for (int i = 0; i < 3; i++) Warn[i] = 0; MirrorOpen = false; phantomsThisDistrict = 0; mirrorCD = 30; lastDistrict = null;
            if (mirrorGo) Object.Destroy(mirrorGo); if (mirrorLayer) Object.Destroy(mirrorLayer);
        }

        public static void Tick(Shift sh, float dt)
        {
            var R = Run.I; if (R == null) return;
            if (lastDistrict != R.ThemeId) { lastDistrict = R.ThemeId; phantomsThisDistrict = 0; mirrorCD = Mathf.Min(mirrorCD, 45); }
            float f = sh.fatigue;
            // the lights: steady decay, flickers that grow with fatigue
            for (int i = 0; i < 3; i++) Warn[i] = Mathf.Max(0, Warn[i] - dt * 1.4f);
            if (f > .42f && (flickT -= dt) <= 0)
            {
                flickT = Random.Range(2f, 9f) * (1.4f - f);
                int k = Random.Range(0, 3); Warn[k] = Random.Range(.5f, 1f);
                if (Random.value < .3f) Sfx.Play("tick", .25f, .45f + k * .1f);
            }
            if (f > .55f && (barkT -= dt) <= 0) { barkT = Random.Range(55f, 90f); Parliament.Say("fatigue", .7f); }
            // the mirror
            mirrorCD -= dt;
            bool quiet = R.heat.drones.Count == 0 && !R.talking && R.enc.active == null && Game.I.state == Game.State.Drive;
            if (!MirrorOpen && quiet && mirrorCD <= 0 && f > .6f)
            {
                mirrorCD = 25;
                if (Random.value < .5f + (f - .6f) && sh.Once("riders"))
                {
                    mirrorCD = 120; MirrorOpen = true;
                    mirrorGo = new GameObject("NightRidersMirror"); mirrorGo.AddComponent<Runner>().StartCoroutine(Mirror(sh));
                }
            }
        }

        /// <summary>Playtest: open the mirror now.</summary>
        public static void ForceMirror() { var sh = Shift.I; if (sh == null || MirrorOpen) return; MirrorOpen = true; mirrorGo = new GameObject("NightRidersMirror"); mirrorGo.AddComponent<Runner>().StartCoroutine(Mirror(sh)); }

        static IEnumerator Mirror(Shift sh)
        {
            MirrorOpen = true; sh.ridersSeen++; sh.log.notes.Add("The Night Riders were in the mirror.");
            var layer = ShiftUI.Layer("Mirror"); mirrorLayer = layer.gameObject; var g = layer.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; g.blocksRaycasts = false;
            var dim = UI.Img(layer, new Color(0, 0, 0, .38f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000)); dim.raycastTarget = false;
            // the rear-view mirror
            var mirror = UI.Node(layer, "Rear-view mirror", new Vector2(.5f, 1), new Vector2(0, -30), new Vector2(1000, 270), new Vector2(.5f, 1));
            UI.Img(mirror, new Color(.05f, .06f, .07f, 1), new Vector2(.5f, 1), new Vector2(0, 26), new Vector2(26, 30), new Vector2(.5f, 1));   // the mount
            var frame = UI.Img(mirror, new Color(.05f, .06f, .07f, 1), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1000, 270)); frame.sprite = UI.Rounded("mirrorF", Color.white, new Color(1, 1, 1, 0), 18, 0); frame.type = Image.Type.Sliced;
            var glass = UI.Raw(mirror, RiderTexture(sh.plate?.id == "yours"), new Vector2(.5f, .5f), Vector2.zero, new Vector2(960, 240)); glass.raycastTarget = false;
            UI.Img(mirror, new Color(1, 1, 1, .045f), new Vector2(.5f, 1), new Vector2(0, -20), new Vector2(940, 46), new Vector2(.5f, 1)).raycastTarget = false;   // the glass catches the street
            var lines = UI.Node(layer, "Rider lines", new Vector2(.5f, 1), new Vector2(0, -322), new Vector2(1000, 170), new Vector2(.5f, 1));
            Sfx.Play("whoosh", .5f, .4f);
            yield return ShiftUI.Fade(g, 0, 1, .8f);
            bool own = sh.plate?.id == "yours";
            string[] said = { Pick(own ? OwnPlate : Amber), Pick(Red), Pick(Blue) };
            if (own && Random.value < .5f) said[2] = OwnPlate[2];
            float y = 0;
            for (int i = 0; i < 3; i++)
            {
                Warn[i] = 1;
                var c = DashCluster.WarnCol[i];
                ShiftUI.Outlined(UI.Txt(lines, $"<color={ShiftUI.Hex(c)}>●</color>  {said[i]}", UI.Body, 20, UI.Paper, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, y), new Vector2(900, 30)));
                Sfx.Play("tick", .35f, .5f + i * .12f);
                y -= 34; yield return new WaitForSeconds(2.1f);
            }
            for (int i = 0; i < 3; i++) Warn[i] = 1;
            ShiftUI.Outlined(UI.Txt(lines, "Who's driving?", UI.Disp, 34, UI.Paper, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, y - 6), new Vector2(900, 44)));
            Sfx.Play("chime", .5f, .45f);
            yield return new WaitForSeconds(2.6f);
            yield return ShiftUI.Fade(g, 1, 0, 1.2f);
            Object.Destroy(layer.gameObject); MirrorOpen = false; if (mirrorGo) Object.Destroy(mirrorGo);
            Parliament.Say("quiet", .4f);
        }
        static string Pick(string[] a) => a[Random.Range(0, a.Length)];

        /// <summary>
        /// The back seat in the mirror, painted in code: the rear window full of rain and city bokeh, three silhouettes
        /// (one hooded, one taller, one leaning) rim-lit by their warning colour, and a glare where each face should be.
        /// </summary>
        static Texture2D RiderTexture(bool own)
        {
            const int W = 320, H = 80; var img = new Color[W * H]; var rnd = new System.Random(7);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            int seat = (int)(H * .72f);
            for (int r = 0; r < H; r++) for (int x = 0; x < W; x++) { float v = r / (float)H; img[r * W + x] = r < seat ? new Color(.02f + .03f * (1 - v), .025f + .035f * (1 - v), .06f + .07f * (1 - v)) : new Color(.015f, .014f, .02f); }
            Color[] bokeh = { new(1, .65f, .35f), new(.91f, .27f, .49f), new(.17f, .7f, .65f), new(.6f, .5f, .93f), new(1, .8f, .5f) };
            for (int i = 0; i < 70; i++)
            {
                float cx = R(0, W), cy = R(4, H * .62f), rad = R(1.5f, 4.5f); var c = bokeh[rnd.Next(5)] * R(.25f, .7f);
                for (int r = Mathf.Max(0, (int)(cy - rad * 3)); r < Mathf.Min(seat, (int)(cy + rad * 3) + 1); r++)
                    for (int x = Mathf.Max(0, (int)(cx - rad * 3)); x < Mathf.Min(W, (int)(cx + rad * 3) + 1); x++)
                        img[r * W + x] += c * Mathf.Exp(-((x - cx) * (x - cx) + (r - cy) * (r - cy)) / (rad * rad));
            }
            for (int i = 0; i < 140; i++) { int x = rnd.Next(W), r0 = rnd.Next(seat), len = rnd.Next(3, 9); for (int r = r0; r < Mathf.Min(r0 + len, seat); r++) img[r * W + x] += new Color(.06f, .06f, .06f); }
            for (int x = 0; x < W; x++) { img[(seat - 1) * W + x] = new Color(.05f, .05f, .07f); img[seat * W + x] = new Color(.05f, .05f, .07f); }
            // the three of them
            float[,] shapes = { { .22f, .42f, 12.5f, 15.5f, 29, 1 }, { .5f, .36f, 13.5f, 16.5f, 33, 0 }, { .78f, .45f, 11.5f, 14.5f, 27, -1 } };
            var body = new bool[W * H];
            for (int i = 0; i < 3; i++)
            {
                var c = DashCluster.WarnCol[i]; float cx = W * shapes[i, 0], cy = H * shapes[i, 1], hw = shapes[i, 2], hh = shapes[i, 3], sw = shapes[i, 4], lean = shapes[i, 5];
                int side = i < 1 ? 1 : i > 1 ? -1 : 0;
                for (int r = 0; r < H; r++) for (int x = 0; x < W; x++)
                {
                    float dx = (x - cx - lean * (r - cy) * .12f) / hw, dy = (r - cy) / hh, head = dx * dx + dy * dy;
                    if (i == 0) head = Mathf.Min(head, Mathf.Pow((x - cx) / (hw + 3), 2) + Mathf.Pow((r - cy + 2) / (hh + 4), 2));   // a hood
                    float sdx = (x - cx) / sw, sdy = (r - (cy + 33)) / 24;
                    body[r * W + x] = head < 1 || (sdx * sdx + sdy * sdy < 1 && r > cy + 9) || (Mathf.Abs(x - cx) < 6 && r > cy + 8 && r < cy + 16);
                }
                float glare = own && i == 1 ? 1.35f : 1.1f;
                for (int r = 0; r < H; r++) for (int x = 0; x < W; x++)
                {
                    int k = r * W + x;
                    if (body[k])
                    {
                        img[k] = new Color(.012f, .011f, .016f) + c * (.10f * Mathf.Clamp01((r - cy) / 40));
                        int pr = r - 2, px = x - 2 * side; bool lit = pr < 0 || px < 0 || px >= W || !body[pr * W + px];
                        if (lit) img[k] += c * (.55f * Mathf.Clamp01(1.2f - (r - cy) / 50));
                    }
                    float d2 = (x - cx) * (x - cx), ry = r - cy;
                    img[k] += Color.white * (glare * Mathf.Exp(-(d2 + (ry + 1) * (ry + 1) * 1.5625f) / 30f))
                            + c * (.55f * Mathf.Exp(-(d2 + ry * ry) / 260f) + .5f * Mathf.Exp(-ry * ry / 2.2f) * Mathf.Exp(-Mathf.Abs(x - cx) / 48f));
                }
            }
            // ordered dither into a short ramp keeps it in the pixel family; flip rows for Unity's bottom-up textures
            int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            var px2 = new Color[W * H];
            for (int r = 0; r < H; r++) for (int x = 0; x < W; x++)
            {
                var c = img[r * W + x]; float b = bayer[(r & 3) * 4 + (x & 3)] / 16f - .47f;
                c.r = Mathf.Clamp01(Mathf.Floor(Mathf.Clamp01(c.r) * 10 + b + .5f) / 10); c.g = Mathf.Clamp01(Mathf.Floor(Mathf.Clamp01(c.g) * 10 + b + .5f) / 10); c.b = Mathf.Clamp01(Mathf.Floor(Mathf.Clamp01(c.b) * 10 + b + .5f) / 10); c.a = 1;
                px2[(H - 1 - r) * W + x] = c;
            }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px2); t.Apply(); return t;
        }

        // ------------------------------------------------------------------ passengers who aren't there
        static readonly string[] PhantomNames = { "NOELLE", "IDA", "THE MAN IN GREY", "MRS ALDER", "CORPORAL REYES", "LITTLE TOMAS", "WREN" };
        static readonly string[] PhantomHello = {
            "Kessler Overpass. The old one, before they moved it.",
            "Take me home. You know where it is. You've driven me every week.",
            "Just drive until the radio stops. I'll know where.",
            "Pier Nine. The ferry still runs. It runs for me.",
            "Tidewater Flats. Number eleven. The light will be on." };

        /// <summary>Called for every new passenger: when you're tired enough, some of them aren't real.</summary>
        public static void MaybeHaunt(Pax pax, System.Random rng = null)
        {
            var sh = Shift.I; if (sh == null || pax == null || pax.tag != null) return;
            float chance = Mathf.Max(0, sh.fatigue - .5f) * .55f * (sh.plate?.id == "hearse" ? 2.2f : 1);
            if (phantomsThisDistrict >= 1 || Random.value > chance) return;
            phantomsThisDistrict++;
            pax.phantom = true; pax.trait = "plain"; pax.talk = null;
            pax.name = PhantomNames[Random.Range(0, PhantomNames.Length)]; pax.who = "passenger";
            pax.hello = PhantomHello[Random.Range(0, PhantomHello.Length)];
            pax.byeGood = pax.byeBad = "(The back seat is empty. The seatbelt is still buckled.)";
        }
        public static void OnPhantomBoard(Fare f) { Warn[0] = 1; }
        public static void OnPhantomDeliver(Fare f)
        {
            for (int i = 0; i < 3; i++) Warn[i] = 1;
            Sfx.Play("chime", .5f, .4f);
            Hud.I.Voice("PATTERN", "The back seat is empty. The seatbelt is still buckled. The meter says we never left the rank.", true);
            var sh = Shift.I; if (sh == null) return;
            sh.log.notes.Add($"Passenger {sh.log.jobs.Count}: no record.");
            if (sh.plate?.id is "hearse" or "yours") { Chemistry.Discover("seventhSeat"); sh.Composure(Shift.ComposureMax, "THE SEVENTH SEAT"); }
        }
    }
}
