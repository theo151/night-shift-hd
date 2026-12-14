using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// One night of Night Shift, ported from the web build: five chapters (Lantern Row; the Drowned Mile and Cathedral
    /// Stacks in the order you choose; the Orchard; Halcyon Spire), each with its own scene, quota, radio calls and
    /// story fare. Make quota before the Bloom wakes, reach the bridge north, pick a part at Moss's pit and a bargain
    /// from the Owl, then choose the route. Wrecks and Bloom-outs send you back to the start of the chapter.
    /// </summary>
    public class Run : MonoBehaviour
    {
        public static Run I;
        public RunState S; public CabController car; public Fares fares; public Heat heat; public Encounters enc;
        public float clock, shiftLen = 270, shiftNow; public bool quotaMet, gateOpen, driving, over;
        public string clockStr = "22:00", leftStr = "4:30", endingKind; public int Quota => S.Quota();
        public Finale finale; readonly HashSet<string> radioDone = new(); float quietT = 25, lastDmg = -9; bool dawnWarned, lowBark, highBark;
        public bool talking; public Fare talkFare; public float talkT; readonly Rng r = new(System.Environment.TickCount);
        readonly HashSet<TrafficCar> nearCool = new(); float nearScan;
        public string ThemeId => S.Theme;

        public static Run Begin(CabController car)
        {
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("Run"); I = go.AddComponent<Run>(); I.car = car;
            I.fares = Fares.I; I.heat = Heat.I; I.enc = Encounters.I;
            car.OnEvent = I.CarEvent; return I;
        }

        // ------------------------------------------------------------------ the night
        public void StartRun(int from) => StartCoroutine(StartRunCo(from));
        IEnumerator StartRunCo(int from)
        {
            Crash.I?.Repair();
            S = new RunState();
            var mods = new List<Mod>(Catalog.Modifiers); Shuffle(mods); S.modPool = mods;
            S.planMods[0] = mods[0].id; S.planMods[3] = mods[3 % mods.Count].id;
            var cp = Save.D.chapterPlan;
            if (from > 0 && cp.Count > 2 && !string.IsNullOrEmpty(cp[1]) && !string.IsNullOrEmpty(cp[2])) { S.order[1] = cp[1]; S.order[2] = cp[2]; S.planMods[1] = mods[1].id; S.planMods[2] = mods[2].id; }
            else if (from > 0 && from <= 2) from = Mathf.Min(from, 1);
            S.flags = from > 0 ? Save.D.Flags() : new Dictionary<string, string>();
            if (from == 0) { Save.D.SetFlags(new Dictionary<string, string>()); Save.Write(); }
            if (S.crewId == "nana") S.AddMod(Catalog.Mods[r.Range(0, Catalog.Mods.Count)]);
            for (int k = 0; k < from; k++) { var pool = Catalog.Mods.FindAll(m => !S.mods.Contains(m)); S.AddMod(pool[r.Range(0, pool.Count)]); }
            if (from == 0)
            {
                bool done = false; Game.I.state = Game.State.Menu;
                Screens.I.Scene(D.Scene("intro"), "Chapter 1 · Moss & Daughters · 21:58", () => done = true);
                while (!done) yield return null;
                Save.D.seenIntro = true; Save.Write();
            }
            StartDistrict(from);
        }

        public void StartDistrict(int i) => StartCoroutine(DistrictCo(i));
        IEnumerator DistrictCo(int i)
        {
            S.di = i; var th = S.order[i];
            S.modifier = S.planMods[i] != null ? Catalog.Modifiers.Find(m => m.id == S.planMods[i]) : null;
            S.Recalc(); S.rerolls = 0; enc.Reset(); radioDone.Clear(); finale = null; gateOpen = false;
            // checkpoint: the furthest chapter reached and the route taken to it
            Save.D.chapterPlan = new List<string>(S.order); if (i > Save.D.chapter) Save.D.chapter = i; Save.Write();
            driving = false; over = false; Game.I.state = Game.State.Menu; Hud.I.Show(false);
            Screens.I.Loading(D.ThemeName(th), D.ThemeKana(th), D.ThemeBlurb(th));
            yield return null; yield return null;
            int districtSeed=1000+i*77+r.Range(0,999);
            if(i==0 && Game.I.prepared && City.I && City.Th.key==th){
                Game.I.prepared=false;
                DispatchLoad.Step(1,"READY");
                Debug.Log("[Build] Reused opening district");
            }else yield return Game.I.BuildWorld(districtSeed,City.ThemeOf(th));
            yield return null;
            Look.I.Mood(th);
            S.ApplyStats(car); car.lift = 1; car.boost = S.crewId == "soo" ? 1 : .45f;
            S.masks = S.masksBase + (int)S.Mod("masks", 0) + (int)S.Deal("masks", 0); S.catUsed = false; S.cash = 0;
            shiftNow = shiftLen + S.Deal("clock", 0);
            heat.Reset(); if (S.Mod("startHeat", 0) > 0) heat.heat = S.Mod("startHeat", 0) + .01f;
            clock = 0; quotaMet = false; S.finale = th == "spire"; dawnWarned = false; lowBark = false;
            var start = new Vector3(1 * City.P - City.Road * .35f, 0, 1 * City.P + 16);
            car.Place(start, Vector3.forward); car.control = false; car.frozen = false;
            ChaseCam.I.orbit = false; ChaseCam.I.Snap();
            Spire.I?.Cleanup();
            if (th == "spire") Gate.I.Hide();
            else { var c = City.I; Gate.I.Place(new Vector3((c.nx - 1) * City.P, 0, (c.nz - .5f) * City.P), Vector3.forward); }
            fares.Build(City.I, S, Random.Range(1, 1 << 20));
            yield return new WaitForSeconds(.3f);
            Screens.I.Loaded();
            bool done = false;
            var sc = D.Scene(th);
            if (sc.Length > 0) { Screens.I.Scene(sc, $"Chapter {i + 1} · {D.ThemeName(th)}", () => done = true); while (!done) yield return null; }
            if (th != "spire") { done = false; Screens.I.DistrictCard(th, i, S.Quota(), S.modifier, () => done = true); while (!done) yield return null; }
            if (th == "spire") { Spire.Build(City.I); finale = new Finale(this); }
            Go();
            Bark("start");
            if (i == 0) StartCoroutine(Later(2.5f, () => Hud.I.Voice("DOLORES", "WASD to drive. SPACE to drift. E to lift off, SPACE and C to climb and dive. Shift to boost. F swaps your holo-mask.", true)));
        }
        void Go()
        {
            car.control = true; driving = true; Time.timeScale = 1; Game.I.state = Game.State.Drive;
            ChaseCam.I.orbit = false; ChaseCam.I.cine = false; ChaseCam.I.enabled = true; ChaseCam.I.Snap();
            Screens.I.ClearAll(); Hud.I.BuildMap(City.I); Hud.I.Show(true);
        }
        IEnumerator Later(float t, System.Action a) { yield return new WaitForSeconds(t); a(); }

        public void EndDistrict() { if (!driving) return; StartCoroutine(EndDistrictCo()); }
        IEnumerator EndDistrictCo()
        {
            driving = false; car.Release(); Game.I.state = Game.State.Menu; Hud.I.Show(false); Hud.I.CloseHail(); fares.Clear(); heat.Reset();
            if (S.crewId == "moss") S.hull = Mathf.Min(S.hullMax, S.hull + 1);
            Sfx.Play("chime");
            var th = S.Theme; var end = new List<(string, string)>(D.Scene(th + "_end"));
            if (th == "stacks") { S.flags["kikiCode"] = "1"; var f = Save.D.Flags(); f["kikiCode"] = "1"; Save.D.SetFlags(f); Save.Write(); }
            if (S.di == 2) end.AddRange(D.Scene("cases_done"));
            if (end.Count > 0) { bool done = false; Screens.I.Scene(end.ToArray(), $"End of chapter {S.di + 1} · {D.ThemeName(th)}", () => done = true); while (!done) yield return null; }
            var offers = Catalog.Mods.FindAll(m => !S.mods.Contains(m)); Shuffle(offers); if (offers.Count > 3) offers = offers.GetRange(0, 3);
            var deals = Catalog.Deals.FindAll(d => !S.deals.Contains(d)); Shuffle(deals); if (deals.Count > 2) deals = deals.GetRange(0, 2);
            Screens.I.Pit(S, offers, deals, (m, d) =>
            {
                if (m != null) { var set = S.AddMod(m); if (set != null) StartCoroutine(Later(1.2f, () => Hud.I.Banner("SET COMPLETE · " + Catalog.SetName(set), Catalog.SetDesc(set), "#ffb000", 4.2f))); }
                if (d != null) S.ApplyDeal(d);
                Route();
            });
        }
        void Route()
        {
            int next = S.di + 1; if (next >= 5) return;
            List<(string th, Mod mod)> choices;
            Mod MP(int k) => S.modPool[k % S.modPool.Count];
            if (next == 1) choices = new() { ("drowned", MP(1)), ("stacks", MP(2)) };
            else choices = new() { (S.order[next] ?? (S.order[1] == "drowned" ? "stacks" : "drowned"), next == 4 ? null : (S.planMods[next] != null ? Catalog.Modifiers.Find(m => m.id == S.planMods[next]) : MP(2))) };
            Screens.I.RouteMap(S, choices, c =>
            {
                S.order[next] = c.th; S.planMods[next] = c.mod?.id;
                if (next == 1) { var other = choices.Find(x => x.th != c.th); S.order[2] = other.th; S.planMods[2] = other.mod?.id; }
                StartDistrict(next);
            });
        }

        public void EndRun(string kind) { if (over) return; StartCoroutine(EndRunCo(kind)); }
        IEnumerator EndRunCo(string kind)
        {
            over = true; driving = false; car.Release(); Game.I.state = Game.State.Menu; Hud.I.Show(false); Hud.I.CloseHail(); enc.Abort(); fares.Clear(); heat.Reset();
            Sfx.Play(kind == "dawn" ? "chime" : "boom");
            bool done = false;
            if (kind == "wreck" || kind == "bloom") { Screens.I.Scene(D.Scene(kind), null, () => done = true); while (!done) yield return null; }
            if (kind == "dawn")
            {
                var lines = new List<(string, string)>(D.Scene("ending"));
                var ek = D.Scene("ending_" + (endingKind ?? "standard")); lines.AddRange(ek.Length > 0 ? ek : D.Scene("ending_standard"));
                foreach (var e in D.Arr("EPILOGUE")) { var p = D.L(e); if (D.Cond(p[0], S.flags, false, 0, S.di)) { var l = D.L(p[1]); lines.Add(((string)l[0], (string)l[1])); } }
                lines.AddRange(D.Scene("ending_tail"));
                done = false; Screens.I.Scene(lines.ToArray(), "Dawn · 05:52", () => done = true); while (!done) yield return null;
                Save.D.SetFlags(new Dictionary<string, string>());
            }
            int scrap = Mathf.RoundToInt(S.total / 8f + S.di * 25 + (kind == "dawn" ? 200 : 0)), rep = Mathf.RoundToInt(S.di * 15 + S.fares * 2 + (kind == "dawn" ? 60 : 0));
            var sv = Save.D; sv.scrap += scrap; sv.rep += rep; sv.nights++;
            if (kind == "dawn") { sv.dawns++; sv.chapter = 0; sv.chapterPlan.Clear(); }
            sv.bestCash = Mathf.Max(sv.bestCash, S.total); sv.best = Mathf.Max(sv.best, S.di); Save.Write();
            Spire.I?.Cleanup();
            Screens.I.Results(kind, S, scrap, rep, () => Game.I.EndNight());
        }

        // ------------------------------------------------------------------ the drive
        void Update()
        {
            if (!driving || over || car == null || Game.I.state != Game.State.Drive) return;
            float dt = Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.F)) UseMask();
            if (heat.hail != null) { for (int k = 0; k < 3; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k)) heat.Answer(k, S); Hud.I.HailTimer(heat.hail != null ? heat.hail.t / 11 : 0); }
            else if (talking) { for (int k = 0; k < 2; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k)) AnswerTalk(k); talkT -= dt; Hud.I.HailTimer(talkT / 12); if (talking && talkT <= 0) { talking = false; Hud.I.CloseHail(); } }
            bool encOn = enc.Tick(dt);
            if (!encOn) { fares.Tick(dt, car); heat.Tick(dt, car, S); }
            if (S.Mod("boostRegen", 0) > 0) car.boost = Mathf.Min(1, car.boost + dt * .02f * S.Deal("boostFill", 1));
            if (S.Mod("freeClimb", 0) > 0 && car.flying && car.climbIn) car.lift = Mathf.Min(1, car.lift + dt * .03f);
            if (S.Deal("minHeat", 0) > 0 && heat.heat < 1) heat.heat = 1.01f;
            if (S.combo > 0) { S.comboT -= dt; if (S.comboT <= 0) BankCombo(null); }
            // radio calls at set points in the shift
            var radio = D.L(D.G(D.Obj("RADIO"), ThemeId));
            if (!encOn && radio != null)
            {
                float frac = clock / Mathf.Max(1, shiftNow);
                for (int i = 0; i < radio.Count; i++)
                {
                    var b = radio[i]; string key = ThemeId + i;
                    if (radioDone.Contains(key) || frac < D.F(b, "at") || !D.Cond(D.G(b, "need"), S.flags, false, 0, S.di)) continue;
                    radioDone.Add(key); var ls = D.Lines(D.G(b, "lines"));
                    for (int j = 0; j < ls.Length; j++) { var l = ls[j]; StartCoroutine(Later(.6f + j * 4.8f, () => { if (driving) Hud.I.Voice(l.who, l.text, true); })); }
                }
            }
            if (!encOn) clock += dt;
            float left = Mathf.Max(0, shiftNow - clock);
            float night = (S.di + clock / shiftNow) / 4f; float mins = 22 * 60 + night * (7 * 60 + 52);
            clockStr = $"{(int)(mins / 60) % 24:00}:{(int)(mins % 60):00}";
            leftStr = S.finale ? T(finale?.t ?? 0) : T(left);
            Look.I.Night(Mathf.Clamp01(night));
            if (!S.finale)
            {
                if (S.cash >= S.Quota() && !quotaMet)
                {
                    quotaMet = true;
                    if (ThemeId != "orchard" || (fares.active != null && fares.active.dest.gate)) OpenGate();
                    else Hud.I.Voice("juno", "You've made quota, so come and get me. I'm in the Saint's head, and I'm not walking to the Spire.", true);
                    Hud.I.Banner("QUOTA MET", "The bridge north is open. Keep earning, or leave whenever you like.", "#7affb0", 4.2f); Sfx.Play("chime"); Bark("quota");
                }
                if (left < 45 && !dawnWarned) { dawnWarned = true; Hud.I.Banner("THE BLOOM IS WAKING", quotaMet ? "Get to the bridge." : "Make quota before it closes.", "#7affb0"); Bark("dawnSoon"); }
                if (gateOpen && Gate.I.Reached(car.transform.position) && car.transform.position.y < 40)
                {
                    if (fares.active != null && fares.active.dest.gate) { int pay = Mathf.RoundToInt(fares.active.pay); S.cash += pay; S.total += pay; fares.active = null; }
                    EndDistrict(); return;
                }
                if (left <= 0) { if (quotaMet && (ThemeId != "orchard" || (fares.active != null && fares.active.dest.gate))) EndDistrict(); else EndRun("bloom"); return; }
            }
            else finale?.Tick(dt);
            quietT -= dt; if (quietT <= 0) { quietT = 30 + Random.value * 25; if (heat.drones.Count == 0) Bark("quiet"); }
            if (car.flying && car.transform.position.y > 62 && !highBark) { highBark = true; Bark("high"); }
            if (car.transform.position.y < 30) highBark = false;
            if (S.hull <= S.hullMax / 2.5f && !lowBark) { lowBark = true; Bark("lowHull"); }
            if (car.Airborne) fares.Note("air", dt);
            NearMisses(dt);
        }
        static string T(float s) { s = Mathf.Max(0, s); return $"{(int)(s / 60)}:{(int)(s % 60):00}"; }
        public void OpenGate() { gateOpen = true; Gate.I.Open(); }

        void NearMisses(float dt)
        {
            if ((nearScan -= dt) > 0 || Traffic.I == null) return; nearScan = .1f;
            var p = car.transform.position; if (car.Speed < 14) return;
            foreach (var tc in Traffic.I.cars)
            {
                if (tc == null) continue; float d = Vector3.Distance(tc.transform.position, p);
                if (d < 3.6f && d > 2.0f && !nearCool.Contains(tc))
                {
                    nearCool.Add(tc); StartCoroutine(Later(3, () => nearCool.Remove(tc)));
                    if (S.Mod("missCool", 0) > 0) heat.heat = Mathf.Max(0, heat.heat - .22f);
                    Sfx.Play("whoosh"); Style(car.flying ? 40 : 25, "NEAR MISS", "#ffb000"); S.near++; fares.Note("near");
                    car.boost = Mathf.Min(1, car.boost + (S.Mod("slip", 0) > 0 ? S.Mod("slip", 0) : .04f * S.Deal("boostFill", 1)));
                    if (Random.value < .12f) Bark("nearMiss");
                }
            }
        }

        // ------------------------------------------------------------------ feel → money, voices
        void CarEvent(string e, float k)
        {
            if (!driving) return;
            switch (e)
            {
                case "land":
                    if (S.Mod("roofRat", 0) > 0 && car.transform.position.y > 6) { car.lift = Mathf.Min(1, car.lift + .25f); car.boost = Mathf.Min(1, car.boost + .25f); Hud.I.Pop("ROOF RAT", "LIFT + BOOST", "#4af0ff"); }
                    CamShake.Kick(Mathf.Min(.8f, k * .04f));
                    if (car.lastAir > .6f) Style(Mathf.RoundToInt(car.lastAir * 40), $"AIR {car.lastAir:0.0}s", "#4af0ff");
                    if (k > 23 && S.Mod("feather", 0) <= 0) Damage(1, "landing");
                    if (S.Mod("feather", 0) > 0) car.boost = Mathf.Min(1, car.boost + .1f);
                    if (car.lastAir > 1.2f && Random.value < .4f) Bark("air");
                    break;
                case "driftTier": Sfx.Play("tick", .6f, .8f + k * .2f); Hud.I.Pop(new[] { "", "DRIFT", "DRIFT ●●", "DRIFT ●●●" }[(int)k], "", new[] { "", "#4af0ff", "#ffb000", "#ff5ec4" }[(int)k]); break;
                case "driftBoost":
                    {
                        int t = (int)k;
                        if (t == 3 && S.Mod("decoy", 0) > 0 && heat.Level > 0) { heat.confused = 3; Hud.I.Pop("AFTERIMAGE", "THEY LOST YOU", "#9b7bff"); }
                        Style(25 * t * t, "", new[] { "", "#4af0ff", "#ffb000", "#ff5ec4" }[t], true);
                        if (t == 3) { Bark("bigDrift"); if (S.Mod("driftKing", 0) > 0) car.boost = Mathf.Min(1, car.boost + .33f); if (S.Mod("driftLift", 0) > 0) car.lift = Mathf.Min(1, car.lift + .25f); }
                        else if (t > 1 && Random.value < .25f) Bark("drift");
                        fares.Note("drift", t); break;
                    }
                case "liftOn": Hud.I.Banner("FLYING", "SPACE climb · C descend · E land", "#4af0ff", 3.2f); if (Random.value < .5f) Bark("liftOn"); fares.Note("air", .3f); break;
                case "noCharge": Sfx.Play("hit", .4f, 1.5f); Bark("noCharge"); break;
                case "chargeOut": Sfx.Play("hit", .4f, 1.5f); Bark("chargeOut"); break;
            }
        }
        public void OnImpact(Crash.Hit h, Collision c)
        {
            if (!driving || over || car.frozen) return;
            var tc = c.rigidbody != null ? c.rigidbody.GetComponent<TrafficCar>() : null;
            if (tc != null)
            {
                float kk = h.closing; fares.Note("hit"); heat.Add(kk > 8 ? .45f : .15f, "traffic");
                int pips = Crash.Pips(h); if (S.Mod("shuntSafe", 0) > 0) pips = Mathf.Max(0, pips - 1);
                if (pips > 0 && S.Mod("bull", 0) <= 0) Damage(pips, "traffic"); else if (kk > 4) Style(15, "SHUNT", "#ff5ec4");
                return;
            }
            if (c.gameObject.layer == 12) { Sfx.Play("hit", .5f, 1.3f); Style(10, "SMASH", "#efe6d8"); heat.Add(.06f, "smash"); if (S.Mod("bull", 0) > 0) S.cash += 5; if (S.Mod("scav", 0) > 0) { S.cash += (int)S.Mod("scav", 0); S.total += (int)S.Mod("scav", 0); } return; }
            if (c.gameObject.layer == 11) { heat.Add(1.2f, "ped"); Hud.I.Voice("INSOMNIA", "They got back up, and now they're shouting. Shouting is a good sign, medically."); return; }
            if (h.severity > 3) fares.Note("hit");
            int p = Crash.Pips(h); if (S.Mod("tough", 0) > 0) p = Mathf.Max(0, p - 1); if (p > 0 && S.Deal("crash2", 0) > 0) p++;
            if (p > 0) { Damage(p, "crash"); BreakCombo(); if (Random.value < .4f) Bark("crash"); }
            else if (h.severity > 4 && Random.value < .02f) Bark("kerb");
        }

        public void Damage(int k, string why)
        {
            if (S.Mod("boostShield", 0) > 0 && car.boosting) { Hud.I.Pop("REDLINE", "NO DAMAGE", "#ff5ec4"); return; }
            if (S.streak > 0) { S.streak = 0; Hud.I.Pop("STREAK LOST", "", "#ff2a6d"); }
            if (Time.time - lastDmg < .45f) return; lastDmg = Time.time;
            S.hull = Mathf.Max(0, S.hull - k); fares.Note("hit"); Sfx.Play("hit", Mathf.Clamp01(.45f + k * .2f)); CamShake.Kick(.5f + k * .25f); Hud.I.Hurt(k);
            Crash.I?.SetHealth(S.hull / (float)Mathf.Max(1, S.hullMax));
            if (S.hull <= 0)
            {
                if (S.Mod("cat", 0) > 0 && !S.catUsed) { S.catUsed = true; S.hull = 1; Hud.I.Banner("LUCKY CAT", "It waves its little arm, and somehow you survive.", "#7affb0"); return; }
                StartCoroutine(Wrecked());
            }
        }
        IEnumerator Wrecked()
        {
            // see it happen: the engine dies and the cab rolls to a stop under its own physics, smoking and burning
            driving = false; car.Release(); Hud.I.CloseHail();
            if (Crash.I != null) yield return Crash.I.Wreck();
            driving = true; EndRun("wreck");
        }
        public void Style(float pts, string label, string col, bool silent = false)
        {
            S.combo += pts * S.mult; S.comboT = 3; S.mult = Mathf.Min(6, S.mult + .15f);
            if (!string.IsNullOrEmpty(label) && !silent) Hud.I.Pop(label, "+" + Mathf.RoundToInt(pts * S.mult), col);
            Sfx.Play("tick", .35f, .8f + S.mult * .12f);
        }
        public void BankCombo(Fare f)
        {
            if (S.combo <= 0) return;
            int cash = Mathf.RoundToInt(S.combo * .1f * S.Mod("style", 1) * (fares.active != null || f != null ? 1.6f : 1));
            if (cash > 0) { S.cash += cash; S.total += cash; Hud.I.Pop($"STYLE +¢{cash}", $"×{S.mult:0.0}", "#ffb000"); }
            S.combo = 0; S.mult = 1;
        }
        public void BreakCombo() { if (S.combo > 0) { S.combo = 0; S.mult = 1; Hud.I.Pop("COMBO LOST", "", "#ff2a6d"); } }
        public void Bark(string kind, float prob = 1) { if (Random.value > prob) return; var (who, text) = D.Bark(kind, r); if (who != null) Hud.I.Voice(who, text); }

        public void UseMask()
        {
            if (S.masks <= 0 && S.wares.Contains("plates")) { S.DropWare("plates"); S.masks++; Hud.I.Pop("SPARE PLATES", "from the trunk", "#ffb000"); }
            heat.UseMask(car, S);
        }
        public void StartTalk(Fare f) { talking = true; talkFare = f; talkT = 12; Sfx.Play("chime", .5f, 1.5f); Hud.I.Talk(f, S, AnswerTalk); }
        public void AnswerTalk(int i)
        {
            if (!talking) return; talking = false; var f = talkFare;
            var a = D.L(D.G(f.pax.talk, "a")); if (a == null || i >= a.Count) return;
            var opt = D.L(a[i]); string reply = (string)opt[1]; string sk = ((string)opt[2]).ToUpperInvariant(); int diff = 8 + (i > 0 ? 2 : 0);
            int d1 = Random.Range(1, 7), d2 = Random.Range(1, 7); int k = S.Skill(sk);
            bool win = d1 + d2 == 12 || (d1 + d2 != 2 && d1 + d2 + k >= diff);
            f.talkGood = win; Hud.I.TalkResult(reply, new Roll { skill = sk, d1 = d1, d2 = d2, sk = k, diff = diff, win = win });
        }

        // ------------------------------------------------------------------ fares report back here
        public void OnBoard(Fare f)
        {
            if (f.dest.gate && quotaMet) OpenGate();
            Sfx.Play("chime", .6f, 1.2f); Hud.I.PaxCard(f, "board", 0, 0, false); Bark("pickup", .35f); S.passengerSkill = null;
            if (f.pax.trait == "wanted") heat.Add(2, "wanted");
        }
        public void OnDeliver(Fare f, int total, int stars, bool good)
        {
            if (S.Mod("streak", 0) > 0) { if (S.streak > 0) total += Mathf.RoundToInt(total * .1f * S.streak); S.streak++; if (S.streak > 1) Hud.I.Banner($"HOT STREAK ×{S.streak}", $"+{(S.streak - 1) * 10}% on the next fare", "#ffb000", 1.8f); }
            Sfx.Play("coin"); S.cash += total; S.total += total; S.fares++; S.stars += stars;
            Hud.I.PaxCard(f, "deliver", total, stars, good); BankCombo(f);
            Hud.I.Pop($"+¢{total}", new string('★', stars), "#ffd36a");
        }

        static void Shuffle<T>(List<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (l[i], l[j]) = (l[j], l[i]); } }
    }

    public struct Roll { public string skill; public int d1, d2, sk, diff; public bool win, broth; }

    /// <summary>The finale: fly Juno through three relay rings climbing the Spire, then land on the irrigation crown.</summary>
    public class Finale
    {
        readonly Run run; public float t = 180; public int stage; bool talked;
        public Finale(Run r) { run = r; Run.I.heat.heat = 3; r.car.lift = 1; Hud.I.Voice("juno", "Fly us through the relay rings, then set us down on the crown and I'll do the rest.", true); }
        public void Tick(float dt)
        {
            var car = run.car; var sp = Spire.I; if (sp == null) return;
            t -= dt; car.lift = Mathf.Min(1, car.lift + dt * .03f);
            for (int i = 0; i < sp.relays.Count; i++)
            {
                var rl = sp.relays[i]; if (rl.done) continue;
                if (Vector3.Distance(car.transform.position, rl.pos) < 9)
                {
                    rl.done = true; stage++; rl.go.SetActive(false); Sfx.Play("boom", .7f, 1.2f); CamShake.Kick(.6f); run.heat.confused = 4;
                    Hud.I.Banner($"RELAY {stage} / 3", stage < 3 ? "Halcyon flinches." : "The crown is open. Land on it.", "#ffd36a"); run.heat.Add(.6f, "relay");
                    if (stage >= 3) sp.OpenCrown();
                }
            }
            float k = Mathf.Clamp01((car.transform.position.y - 200) / 160f); Look.I.Dawn(.15f + k * .85f);
            if (!talked && stage >= 3 && !car.flying && car.transform.position.y > sp.crownY - 4 && car.Speed < 4)
            {
                talked = true; run.enc.BeginScene(D.R["FINAL_TALK"], how => { run.endingKind = how; run.EndRun("dawn"); });
                return;
            }
            if (t <= 0) run.EndRun("bloom");
        }
    }

    public class Gate : MonoBehaviour
    {
        public static Gate I; GameObject shut, open; Vector3 at; bool isOpen; Light glow;
        public static Gate Create() { var go = new GameObject("Gate"); I = go.AddComponent<Gate>(); I.Build(); go.SetActive(false); return I; }
        void Build()
        {
            var mb = new MeshBuilder(); float hw = City.Road + .6f;
            var frame = Mats.City("Frame"); var neon = Mats.City("LeafGlowCyan"); var sign = Mats.City("Lantern");
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Box(frame, new Vector3(s * hw - .6f, 0, -.8f), new Vector3(s * hw + .6f, 8, .8f));
                mb.Box(neon, new Vector3(s * (hw - .62f) - .08f, .4f, -.86f), new Vector3(s * (hw - .62f) + .08f, 7.6f, -.82f));
            }
            mb.Box(frame, new Vector3(-hw - .6f, 8, -.8f), new Vector3(hw + .6f, 9.4f, .8f));
            mb.Box(sign, new Vector3(-hw + .4f, 8.45f, -.88f), new Vector3(hw - .4f, 8.95f, -.82f));
            mb.Bake("Arch", transform, true);
            var sm = new MeshBuilder(); var slat = Mats.City("Shutter");
            for (int y = 0; y < 8; y++) sm.Box(slat, new Vector3(-hw + .6f, y + .08f, -.15f), new Vector3(hw - .6f, y + .92f, .15f));
            shut = sm.Bake("Shutter", transform, true);
            var om = new MeshBuilder(); var green = Mats.City("LeafGlowCyan");
            for (int k = 0; k < 3; k++) om.Box(green, new Vector3(-hw + 1, .03f, -3 + k * 3 - .4f), new Vector3(hw - 1, .07f, -3 + k * 3 + .4f));
            open = om.Bake("OpenFloor", transform, false);
            var lg = new GameObject("GateGlow"); lg.transform.SetParent(transform, false); lg.transform.localPosition = new Vector3(0, 4, -2);
            glow = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); glow.type = LightType.Point; glow.lightUnit = LightUnit.Lumen; glow.intensity = 5000; glow.range = 20; glow.color = new Color(1f, .35f, .3f);
        }
        public void Place(Vector3 p, Vector3 along) { at = p; transform.SetPositionAndRotation(p, Quaternion.LookRotation(along)); gameObject.SetActive(true); isOpen = false; shut.SetActive(true); open.SetActive(false); glow.color = new Color(1f, .35f, .3f); }
        public void Hide() => gameObject.SetActive(false);
        public void Open() { if (isOpen) return; isOpen = true; Sfx.Play("chime", 1, 1.3f); shut.SetActive(false); open.SetActive(true); glow.color = new Color(.48f, 1f, .69f); }
        public bool Reached(Vector3 p) { var d = p - at; d.y = 0; return isOpen && d.magnitude < 11; }
        public Vector3 Pos => at; public bool IsOpen => isOpen;
    }
}
