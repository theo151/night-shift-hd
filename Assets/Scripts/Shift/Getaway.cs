using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// GETAWAYS: three acts.
    ///   THE WAIT: pull up at the crew's kerb and idle. The scanner chatters, the crew's cut rises every second, and after
    ///   a while so does the heat. Nobody tells you when they'll come out. Drive off and they're stranded. Chat yells
    ///   WAIT or GO (Backseat Mode: !wait / !go).
    ///   THE RUN: the crew piles in and Halcyon wakes up angry (heat 3). Lose the drones, then drop them.
    ///   THE COOLDOWN: the job's done. Letterbox, rain, the engine ticking, three people breathing in the back.
    /// </summary>
    public static class Getaway
    {
        static Offer waitingAt; static float waited, crewAt, chatterT; static int chatterI; static bool doneThisDistrict; static string district;
        static RectTransform ui; static Text cutTxt, timeTxt, chatterTxt, chatTxt;
        static readonly string[] Crews = { "THE VALENTINES", "LOT 76 CREW", "THE THREE SISTERS", "THE QUIET MEN" };
        static readonly string[] Chatter = {
            "“Unit four, alarm at the Saltworks bonded store. Respond.”",
            "“Any car near Kessler, report a dark cab idling.”",
            "“Drone two-one, re-tasking. Sweep pattern east.”",
            "“Dispatch, we've got glass on the pavement.”",
            "“All units: Halcyon's sleep cycle reports an anomaly. Disregard.”",
            "“Unit four is two blocks out.”",
            "“Unit four is one block out.”",
            "“Unit four, on scene in thirty.”" };

        // ------------------------------------------------------------------ offering the job
        public static void Tick(Run run, float dt)
        {
            if (district != run.ThemeId) { district = run.ThemeId; doneThisDistrict = false; }
            if (doneThisDistrict || run.S.di < 1 || run.S.di > 3 || run.S.finale || run.fares.active != null || run.heat.Level > 0) return;
            if (run.clock / Mathf.Max(1, run.shiftNow) < .22f || Random.value > .03f * dt) return;
            Offer(run);
        }
        /// <summary>Put a crew at a kerb near the cab (also used by the playtest menu).</summary>
        public static void Offer(Run run)
        {
            if (run == null || run.fares.active != null) return;
            doneThisDistrict = true;
            var crew = Crews[Random.Range(0, Crews.Length)];
            var pax = new Pax
            {
                name = crew, who = "crew", trait = "getaway", tag = "getaway", seed = 7700 + Random.Range(0, 99),
                hello = "Engine running? Good. Don't turn it off. Don't turn anything off.",
                byeGood = "Nobody says anything for three blocks. Then someone laughs, and everyone does.",
                byeBad = "They get out without a word. The money's on the seat. Most of it.",
            };
            if (run.fares.AddSpecialOffer(pax, 110))
            {
                Sfx.Play("chime", .7f, .55f);
                Hud.I.Banner("THE NIGHT DESK", "“Dry cleaning's ready.” A crew needs a driver. Pull up at the red beacon and wait.", "#E8467C", 5f);
                Hud.I.Voice("NERVE", "A getaway. We wait at the kerb for as long as we can stand it. Then longer.", true);
            }
        }

        // ------------------------------------------------------------------ THE WAIT
        /// <summary>Called every frame while the cab sits at the crew's kerb. True when the crew is in.</summary>
        public static bool Wait(Offer o, Run run, float dt)
        {
            if (waitingAt != o)
            {
                waitingAt = o; waited = 0; crewAt = Random.Range(7f, 24f); chatterT = 1.5f; chatterI = 0; o.expire = 0;
                OpenUI(o.pax.name); Backseat.OpenWaitGo(); Sfx.Play("tick", .6f, .5f);
                Parliament.Say("redlight", .3f);
            }
            waited += dt;
            if (waited > 9) run.heat.Add(dt * .1f, "wait");
            if ((chatterT -= dt) <= 0) { chatterT = Random.Range(2.6f, 4.2f); chatterTxt.text = Chatter[Mathf.Min(chatterI++, Chatter.Length - 1)]; Sfx.Play("tick", .3f, 1.8f); }
            int cut = Mathf.RoundToInt(BasePay(run) * CutMul);
            cutTxt.text = $"CUT  ¢{cut}"; timeTxt.text = $"WAITED  {waited:0.0}s";
            var (w, g) = Backseat.WaitGo; chatTxt.text = Backseat.Connected ? $"CHAT   <color=#4FE38A>WAIT {w}</color>   <color=#E8467C>GO {g}</color>" : "";
            if (waited >= crewAt)
            {
                CloseUI(); Backseat.CloseWaitGo(); waitingAt = null;
                Sfx.Play("boom", .5f, 1.4f); Hud.I.Banner("GO GO GO", $"{o.pax.name} are in. Waited {waited:0.0}s.", "#E8467C", 2.6f);
                lastWait = waited; return true;
            }
            return false;
        }
        static float lastWait;
        static float CutMul => 1 + Mathf.Min(waited, 30) * .06f;
        static float BasePay(Run run) => 140 * run.S.PayMul();

        /// <summary>The cab left the kerb: if the crew hadn't come out, they're stranded.</summary>
        public static void Left(Run run)
        {
            if (waitingAt == null) return;
            var o = waitingAt; waitingAt = null; CloseUI(); Backseat.CloseWaitGo();
            o.expire = .01f; o.pax.tag = "stranded";
            Shift.I?.Composure(-1, "LEFT THEM ON THE KERB"); Shift.I?.log.notes.Add($"Left {o.pax.name} on the kerb after {waited:0}s.");
            Hud.I.Voice("EMPATHY", "In the mirror, a door opens and three people step out onto an empty street. We'll hear about this.", true);
        }

        // ------------------------------------------------------------------ THE RUN
        public static void OnBoard(Fare f, Run run)
        {
            f.pay *= 1 + Mathf.Min(lastWait, 30) * .06f;
            run.heat.heat = Mathf.Max(run.heat.heat, 3.01f);
            run.StartCoroutine(Shift.Later(1.2f, () => Hud.I.Banner("THE RUN", "Lose the drones, then drop them at the safehouse.", "#ff3b3b", 3.4f)));
            Parliament.Say("heat");
        }

        // ------------------------------------------------------------------ THE COOLDOWN
        public static void OnDeliver(Fare f, Run run)
        {
            Shift.I?.Composure(2, "THE COOLDOWN");
            var layer = ShiftUI.Layer("Cooldown"); layer.gameObject.AddComponent<Cooldown>().Begin(layer, f.pax.name);
        }

        class Cooldown : MonoBehaviour
        {
            RectTransform top, bottom; Text line; float t; int step;
            static readonly string[] Lines = { "The music cuts.", "Rain on the roof. The engine ticking as it cools.", "Three people breathing in the back seat.", "Drive slowly. Nobody drives slowly unless they've done something." };
            public void Begin(RectTransform layer, string crew)
            {
                top = UI.Img(layer, Color.black, new Vector2(.5f, 1), Vector2.zero, new Vector2(4000, 0), new Vector2(.5f, 1)).rectTransform;
                bottom = UI.Img(layer, Color.black, new Vector2(.5f, 0), Vector2.zero, new Vector2(4000, 0), new Vector2(.5f, 0)).rectTransform;
                line = ShiftUI.Outlined(UI.Txt(layer, "", UI.Body, 22, UI.Paper, TextAnchor.LowerCenter, new Vector2(.5f, 0), new Vector2(0, 40), new Vector2(1400, 40)));
                UI.Lbl(layer, "The cooldown", new Vector2(.5f, 1), new Vector2(0, -44), new Vector2(600, 24), UI.Hex("E8467C"), TextAnchor.UpperCenter, 15, null, .4f);
                Sfx.Silence = true;
            }
            void Update()
            {
                t += Time.deltaTime; float bar = 136 * Mathf.SmoothStep(0, 1, Mathf.Min(t / 1.2f, Mathf.Clamp01((12 - t) / 1.2f)));
                top.sizeDelta = new Vector2(4000, bar); bottom.sizeDelta = new Vector2(4000, bar);
                int s = Mathf.Clamp((int)((t - .8f) / 2.6f), 0, Lines.Length - 1); if (s != step || line.text == "") { step = s; line.text = Lines[s]; }
                if (t > 12) Destroy(gameObject);
            }
            void OnDestroy() { Sfx.Silence = false; }
        }

        // ------------------------------------------------------------------ UI
        static void OpenUI(string crew)
        {
            CloseUI();
            var layer = ShiftUI.Layer("The Wait"); ui = layer;
            var panel = ShiftUI.Card(layer, "Wait", new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(720, 190), UI.Hex("E8467C"), new Vector2(.5f, 1));
            UI.Txt(panel, "THE WAIT", UI.Disp, 52, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, -16), new Vector2(400, 60));
            UI.Lbl(panel, crew, new Vector2(1, 1), new Vector2(-26, -26), new Vector2(300, 20), UI.Hex("E8467C"), TextAnchor.UpperRight, 14, new Vector2(1, 1), .2f);
            cutTxt = UI.Txt(panel, "", UI.Num, 30, UI.Hex("ffd36a"), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(28, -80), new Vector2(330, 36));
            timeTxt = UI.Txt(panel, "", UI.Num, 30, UI.Paper, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-28, -80), new Vector2(330, 36), new Vector2(1, 1));
            chatterTxt = UI.Txt(panel, "", UI.Mono, 15, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(28, -124), new Vector2(664, 22));
            chatTxt = UI.Txt(panel, "", UI.Px, 12, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(28, -152), new Vector2(400, 18), null, .12f);
            UI.Txt(panel, "Every second: a bigger cut, and the heat creeps in.   Drive off to leave without them.", UI.Body, 14, UI.Dim, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-28, 12), new Vector2(660, 20), new Vector2(1, 0));
        }
        static void CloseUI() { if (ui) Object.Destroy(ui.gameObject); ui = null; }
        public static void Reset() { CloseUI(); waitingAt = null; district = null; doneThisDistrict = false; Backseat.CloseWaitGo(); }
    }
}
