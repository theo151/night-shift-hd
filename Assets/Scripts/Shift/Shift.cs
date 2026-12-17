using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// THE DARK HOURS. Every night from 00:00 to 05:00 Halcyon, the city's conductor, sleeps; for five hours the streets
    /// belong to the last people who still drive by hand. At 05:00 the Dawn Wave reboots the city and claims any manual
    /// car still on a live street.
    ///
    /// Shift owns everything that lasts one night and sits on top of the original run: tonight's plate, the two damage
    /// tracks the game didn't have (COMPOSURE, FATIGUE), the night's clock, the shared Night Code, One More Fare, the log
    /// the Shift Receipt is printed from, and the hooks the run calls into. One system, many skins: fares, chemistry,
    /// Red Lights, the Night Riders and the Dawn Wave all read and write this one object.
    /// </summary>
    public class Shift : MonoBehaviour
    {
        public static Shift I;
        public Plate plate; public int composure = 6; public const int ComposureMax = 6; public float fatigue;
        public ShiftLog log = new(); public int seed; public string code; public bool daily;
        public bool oneMoreOffered, oneMoreTaken; public int ridersSeen; public float lostTime;
        Run run; float traceT, composureBarkT, stillT; int districtNo = -1;
        readonly HashSet<string> once = new();

        public static Shift Begin(Run r, int seed, bool daily)
        {
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("Shift"); I = go.AddComponent<Shift>(); I.run = r; I.seed = seed; I.daily = daily; I.code = NightCode.Code(seed);
            I.plate = Plates.ById(Save.D.plate); if (I.plate == null || !I.plate.Unlocked) I.plate = Plates.All[0];
            NightRiders.Reset(); Getaway.Reset();
            I.fatigue = Mathf.Clamp01(.08f + Save.D.nights * .01f);
            I.log.code = I.code; I.log.plate = I.plate.name; I.log.date = System.DateTime.Now.ToString("yyyy-MM-dd");
            return I;
        }

        // ------------------------------------------------------------------ the clock: five Dark Hours across five chapters
        static readonly int[] Start = { 0, 60, 120, 180, 270 }, End = { 60, 120, 180, 270, 300 };
        /// <summary>Minutes since midnight for chapter di at progress k (0..1).</summary>
        public static float Minutes(int di, float k) { di = Mathf.Clamp(di, 0, 4); return Mathf.Lerp(Start[di], End[di], Mathf.Clamp01(k)); }
        public static string Clock(float minutes) { int m = Mathf.FloorToInt(minutes); return $"{m / 60 % 24:00}:{m % 60:00}"; }
        /// <summary>The night's progress 0..1 (00:00 → 05:00), used for the grade, the sky and fatigue.</summary>
        public static float NightK(int di, float k) => Minutes(di, k) / 300f;

        // ------------------------------------------------------------------ districts
        public void OnDistrictStart(int di, string theme)
        {
            districtNo = di; log.districts.Add(D.ThemeName(theme)); log.traces.Add(new List<Vector2>()); oneMoreOffered = di != 3 ? oneMoreOffered : false;
            once.Remove("riders");
            var hour = Clock(Start[Mathf.Clamp(di, 0, 4)]);
            DarkHours.Begin();
            if (di > 0) composure = Mathf.Min(ComposureMax, composure + 2);   // a breather at Moss's pit
            if (di == 1) StartCoroutine(Later(38, () =>
            {
                // the first time the dashboard lies to you
                if (run == null || !run.driving) return;
                NightRiders.Warn[0] = 1; Sfx.Play("tick", .4f, .45f);
                Hud.I.Voice("STATIC", "Check engine light. There is nothing wrong with the engine.", true);
            }));
            if (di == 0)
            {
                Hud.I.Banner($"{hour} · THE DARK HOURS", "Halcyon is asleep. Every light in the city blinks amber. The streets are yours until five.", "#F2A65A", 5.5f);
                StartCoroutine(Later(2.2f, () => Parliament.Say("darkHours")));
            }
            else if (di == 4) { Hud.I.Banner($"{hour} · LAST CALL", "The Dawn Wave rolls out of the core at 05:00. Anything manual on a live street gets claimed.", "#FFC857", 5f); Parliament.Say("lastCall"); }
            else Hud.I.Banner($"{hour} · {D.ThemeName(theme).ToUpperInvariant()}", plate != null ? $"Plate: {plate.name}" : null, "#E8467C", 3.4f);
            DashCluster.I?.SetPlate(plate);
        }

        // ------------------------------------------------------------------ per frame (called by Run while driving)
        public void Tick(float dt)
        {
            if (run == null || run.S == null) return;
            var S = run.S;
            // fatigue: the night wears on you; red lights and wrecks wear faster
            fatigue = Mathf.Clamp01(fatigue + dt * .00062f * (composure <= 2 ? 1.6f : 1));
            // the GPS trace for the receipt
            if ((traceT -= dt) <= 0 && run.car != null && log.traces.Count > 0)
            {
                traceT = .9f; var p = run.car.transform.position; var tr = log.traces[^1];
                if (tr.Count < 2400 && (tr.Count == 0 || (tr[^1] - new Vector2(p.x, p.z)).sqrMagnitude > 9)) tr.Add(new Vector2(p.x, p.z));
            }
            log.maxHeat = Mathf.Max(log.maxHeat, run.heat.Level);
            // plates that bend the heat rules
            if (plate?.id == "diplomatic" && run.heat.heat < 1) run.heat.heat = 1.01f;
            if (plate?.id == "fleet" && run.heat.drones.Count > 0 && run.car != null)
            {
                stillT = run.car.Speed < .8f ? stillT + dt : 0;
                if (stillT > 3) { run.heat.confused = Mathf.Max(run.heat.confused, .5f); if (stillT < 3 + dt * 1.5f) Hud.I.Pop("PLAYING DEAD", "FLEET-00000", "#4FE38A"); }
            }
            // One More Fare?
            if (S.Theme == "orchard" && !oneMoreOffered && run.quotaMet && run.fares.active == null && run.clock / Mathf.Max(1, run.shiftNow) > .7f) OneMore();
            if (composure <= 2 && (composureBarkT -= dt) <= 0) { composureBarkT = 40; Parliament.Say("composureLow"); }
            Getaway.Tick(run, dt);
            NightRiders.Tick(this, dt);
        }

        /// <summary>Offer the wedding suit at a kerb near the cab (also used by the playtest menu).</summary>
        public void OneMore()
        {
            if (run == null || run.fares.active != null) return;
            {
                oneMoreOffered = true;
                var pax = OneMorePax();
                if (run.fares.AddSpecialOffer(pax))
                {
                    Sfx.Play("chime", .8f, .7f);
                    Hud.I.Banner($"{run.clockStr} · ONE MORE FARE?", "A wedding suit at the kerb. Triple tip. Every minute you spend is a minute closer to the Dawn Wave.", "#FFC857", 5.5f);
                    StartCoroutine(Later(1.5f, () => Parliament.Say("oneMore")));
                }
            }
        }

        static Pax OneMorePax() => new()
        {
            name = "AUGUST", who = "groom, still in the suit", trait = "tipper", tag = "onemore", seed = 4420,
            hello = "The border. The wedding's at dawn and I'd like to be late for the right reasons. Name your price. Then triple it.",
            byeGood = "If she says yes, I'm naming something after this cab. Probably a dog.", byeBad = "I'll tell her the traffic was on my side. It wasn't.",
        };

        // ------------------------------------------------------------------ composure: the second damage track
        public void Composure(int delta, string why = null)
        {
            if (delta == 0) return; int before = composure;
            composure = Mathf.Clamp(composure + delta, 0, ComposureMax);
            if (composure < before) { fatigue = Mathf.Clamp01(fatigue + .015f * (before - composure)); Hud.I.Pop($"COMPOSURE {composure - before}", why ?? "", "#E8467C"); }
            else if (composure > before) Hud.I.Pop($"COMPOSURE +{composure - before}", why ?? "", "#2BB3A6");
            if (composure == 0 && before > 0) StartCoroutine(LoseIt());
        }
        IEnumerator LoseIt()
        {
            // out of composure: you lose it. Hands off the wheel for a long breath; the night takes the minutes.
            Parliament.Say("loseIt");
            var car = run.car; if (car) car.Release();
            var layer = ShiftUI.Layer("Blackout"); blackout = layer.gameObject; var g = layer.gameObject.AddComponent<CanvasGroup>();
            var img = layer.gameObject.AddComponent<UnityEngine.UI.Image>(); img.color = new Color(.02f, .01f, .03f, 1); img.raycastTarget = false;
            var t = UI.Txt(layer, "...", UI.Mono, 22, UI.Dim, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), Vector2.zero, new Vector2(900, 60), null, .3f);
            yield return ShiftUI.Fade(g, 0, .92f, 1.1f);
            t.text = "You come back to the sound of the indicator ticking."; yield return new WaitForSeconds(2.4f);
            run.clock += 20; lostTime += 20; fatigue = Mathf.Clamp01(fatigue + .08f); composure = 3; log.blackouts++;
            yield return ShiftUI.Fade(g, .92f, 0, .9f);
            Destroy(layer.gameObject);
            if (car && run.driving && Game.I.state == Game.State.Drive) car.control = true;
        }

        // ------------------------------------------------------------------ rules the plate and the state add to the run
        /// <summary>Multiplier on heat gained, by plate and reason.</summary>
        public float HeatMul(string why)
        {
            float k = plate?.heat ?? 1;
            if (plate != null && plate.id == "ambulance" && why == "traffic") k = 0;
            if (plate != null && plate.id == "medallion" && why == "wanted") k *= 1.5f;
            if (run?.fares?.active != null && Chemistry.Active(run.fares.active, "codeThree")) k *= .3f;
            return k;
        }
        public float SightMul() => plate?.sight ?? 1;
        public int SkillMod(string skill)
        {
            int k = 0;
            if (plate != null) { if (plate.id == "learner" && skill == "NERVE") k += 2; if (plate.id == "medallion" && skill == "CHARM") k += 1; if (plate.id == "press" && skill == "STREET") k += 1; if (plate.id == "corporate" && skill == "CHARM") k += 1; if (plate.id == "lantern" && skill == "CHARM") k -= 1; }
            if (composure <= 2) k -= 1;
            return k;
        }
        public void ApplyCar(CabController car)
        {
            if (plate == null || car == null) return;
            car.topMul *= plate.vmax; car.nitroGain *= plate.boost;
        }
        public float PayMul(Fare f)
        {
            float k = plate?.pay ?? 1;
            if (plate != null && plate.id == "medallion") k *= 1.1f;
            if (plate != null && plate.id == "lantern" && f.story != null) k *= 1.5f;
            if (plate != null && plate.id == "fleet") k *= .75f;
            return k;
        }

        // ------------------------------------------------------------------ fares report through here
        public void OnBoard(Fare f)
        {
            // One More Fare: the district gives you the time for it now; the Dawn Wave takes it back later
            if (f.pax.tag == "onemore") { oneMoreTaken = true; run.shiftNow += 55; Parliament.Say("oneMoreYes"); Hud.I.Banner("ONE MORE FARE", "+55 s here. The Dawn Wave will come 35 s sooner.", "#FFC857", 3.6f); }
            if (f.pax.tag == "getaway") Getaway.OnBoard(f, run);
            Chemistry.OnBoard(f, run);
            Parliament.Passives(f);
            if (f.pax.phantom) NightRiders.OnPhantomBoard(f);
        }
        /// <summary>The final payout after plate, chemistry and the night's rules; also writes the job to the log.</summary>
        public int OnDeliver(Fare f, int total, int stars)
        {
            float k = PayMul(f) * Chemistry.PayMul(f);
            if (f.pax.tag == "onemore") k *= 3;
            int pay = Mathf.RoundToInt(total * k);
            if (f.pax.phantom) pay = 0;
            log.jobs.Add(new ShiftLog.Job { no = log.jobs.Count + 1, name = f.pax.name, trait = f.story != null ? "story" : f.pax.trait, district = log.districts.Count > 0 ? log.districts[^1] : "", pay = pay, stars = stars, phantom = f.pax.phantom, special = f.pax.tag });
            if (f.pax.phantom) NightRiders.OnPhantomDeliver(f);
            if (f.pax.tag == "getaway") Getaway.OnDeliver(f, run);
            else if (stars >= 5 && Random.value < .5f) Parliament.Say("perfect");
            return pay;
        }

        public float FinaleTime(float baseT) => (oneMoreTaken ? baseT - 35 : baseT) + (plate?.id == "fleet" ? 30 : 0);

        GameObject blackout;
        void OnDestroy() { if (blackout) Destroy(blackout); Getaway.Reset(); Sfx.Silence = false; if (I == this) I = null; }
        public bool Once(string k) => once.Add(k);
        public static IEnumerator Later(float t, System.Action a) { yield return new WaitForSeconds(t); a(); }
    }

    /// <summary>Everything the Shift Receipt prints.</summary>
    public class ShiftLog
    {
        public class Job { public int no, pay, stars; public string name, trait, district, special; public bool phantom; }
        public readonly List<Job> jobs = new(); public readonly List<string> districts = new(); public readonly List<List<Vector2>> traces = new();
        public readonly List<string> chemistry = new(), notes = new();
        public int redLights, redLightsClean, maxHeat, blackouts; public string code, plate, date, outcome;
    }

    /// <summary>
    /// Tonight's Night: one shared seed per calendar day, so a streamer and their chat can drive the same night (same
    /// district order, same modifiers, same deals, the same passengers at the same kerbs) and compare receipts.
    /// </summary>
    public static class NightCode
    {
        public static int? Pending;
        public static int Daily { get { var d = System.DateTime.Now; unchecked { int h = d.Year * 372 + d.Month * 31 + d.Day; h ^= h << 13; h ^= h >> 17; h ^= h << 5; return Mathf.Abs(h % 899999) + 100000; } } }
        public static string Code(int seed) => $"VSP-{Mathf.Abs(seed) % 9000 + 1000}";
        public static string Date => System.DateTime.Now.ToString("ddd dd MMM").ToUpperInvariant();
    }
}
