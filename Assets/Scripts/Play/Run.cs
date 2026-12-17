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
        public bool talking; public Fare talkFare; public float talkT; Rng r = new(System.Environment.TickCount);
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
        bool skylineStart, depotStart;
        public void StartRun(int from, bool onSkyline = false)
        {
            skylineStart = from == 0 && onSkyline;
            depotStart = from == 0 && !onSkyline && !Capture.Requested(out _);
            StartCoroutine(StartRunCo(from));
        }
        IEnumerator StartRunCo(int from)
        {
            Crash.I?.Repair();
            // tonight's seed: the shared daily Night Code, or a fresh one. Same seed, same night.
            int seed = NightCode.Pending ?? Random.Range(100000, 999999); bool daily = NightCode.Pending.HasValue; NightCode.Pending = null;
            Random.InitState(seed); r = new Rng(seed);
            S = new RunState();
            Shift.Begin(this, seed, daily);
            var mods = new List<Mod>(Catalog.Modifiers); Shuffle(mods); S.modPool = mods;
            S.planMods[0] = mods[0].id; S.planMods[3] = mods[3 % mods.Count].id;
            var cp = Save.D.chapterPlan;
            if (from > 0 && cp.Count > 2 && !string.IsNullOrEmpty(cp[1]) && !string.IsNullOrEmpty(cp[2])) { S.order[1] = cp[1]; S.order[2] = cp[2]; S.planMods[1] = mods[1].id; S.planMods[2] = mods[2].id; }
            else if (from > 0 && from <= 2) from = Mathf.Min(from, 1);
            S.flags = from > 0 ? Save.D.Flags() : new Dictionary<string, string>();
            if (from == 0) { Save.D.SetFlags(new Dictionary<string, string>()); Save.Write(); }
            if (S.crewId == "nana") S.AddMod(Catalog.Mods[r.Range(0, Catalog.Mods.Count)]);
            for (int k = 0; k < from; k++) { var pool = Catalog.Mods.FindAll(m => !S.mods.Contains(m)); S.AddMod(pool[r.Range(0, pool.Count)]); }
            if (from == 0 && !skylineStart && !depotStart)
            {
                bool done = false; Game.I.state = Game.State.Menu;
                Screens.I.Scene(D.Scene("intro"), "Chapter 1 · Moss & Daughters · 23:58", () => done = true);
                while (!done) yield return null;
                Save.D.seenIntro = true; Save.Write();
            }
            // Moss's plate press: tonight's face
            if (!Capture.Requested(out _) && !depotStart)
            {
                bool picked = false; Game.I.state = Game.State.Menu;
                PlatePress.Open(p => { Shift.I.plate = p; Shift.I.log.plate = p.name; picked = true; });
                while (!picked) yield return null;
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
            if(i==0 && Game.I.prepared && City.I && City.Th.key==th && !(Shift.I && Shift.I.daily)){
                Game.I.prepared=false;
                DispatchLoad.Step(1,"READY");
                Debug.Log("[Build] Reused opening district");
            }else yield return Game.I.BuildWorld(districtSeed,City.ThemeOf(th));
            yield return null;
            Look.I.Mood(th);
            S.ApplyStats(car); Shift.I?.ApplyCar(car); car.lift = 1; car.boost = S.crewId == "soo" ? 1 : .45f;
            S.masks = S.masksBase + (int)S.Mod("masks", 0) + (int)S.Deal("masks", 0); S.catUsed = false; S.cash = 0;
            shiftNow = shiftLen + S.Deal("clock", 0);
            heat.Reset(); if (S.Mod("startHeat", 0) > 0) heat.heat = S.Mod("startHeat", 0) + .01f; if (Shift.I?.plate?.id == "corporate" && heat.heat < 1) heat.heat = 1.01f;
            clock = 0; quotaMet = false; S.finale = th == "spire"; dawnWarned = false; lowBark = false;
            var start = new Vector3(1 * City.P - City.Road * .35f, 0, 1 * City.P + 16);
            bool elevatedDispatch = skylineStart && i == 0 && City.I.HasSkyline;
            if (elevatedDispatch) start = City.SkylineWest + Vector3.left * 12;
            bool atDepot = !elevatedDispatch && City.I.DepotBoard != null;
            if (atDepot) car.Place(City.I.DepotCabSpot, City.I.DepotCabFacing);
            else car.Place(start, elevatedDispatch ? Vector3.right : Vector3.forward);
            car.control = false; car.frozen = false;
            ChaseCam.I.orbit = false; ChaseCam.I.Snap();
            Spire.I?.Cleanup();
            if (th == "spire") Gate.I.Hide();
            else { var c = City.I; Gate.I.Place(new Vector3((c.nx - 1) * City.P, 0, (c.nz - .5f) * City.P), Vector3.forward); }
            fares.Build(City.I, S, Random.Range(1, 1 << 20), elevatedDispatch);
            yield return new WaitForSeconds(.3f);
            Screens.I.Loaded();
            bool done = false;
            var sc = D.Scene(th);
            if (atDepot && i == 0 && depotStart) { depotStart = false; yield return DepotShift(th, sc); yield break; }
            if (!elevatedDispatch && sc.Length > 0) { Screens.I.Scene(sc, $"Chapter {i + 1} · {D.ThemeName(th)}", () => done = true); while (!done) yield return null; }
            if (!elevatedDispatch && th != "spire") { done = false; Screens.I.DistrictCard(th, i, S.Quota(), S.modifier, () => done = true); while (!done) yield return null; }
            if (th == "spire") { Spire.Build(City.I); finale = new Finale(this); }
            Go();
            Shift.I?.OnDistrictStart(i, th);
            if (elevatedDispatch) Hud.I.Voice("DOLORES", "West court. Our passenger’s waiting by the bay. East court is through the tower.", true);
            Bark("start");
            if (i == 0) StartCoroutine(Later(2.5f, () => Hud.I.Voice("DOLORES", "WASD to drive. SPACE to drift. E to lift off, SPACE and C to climb and dive. Shift to boost. F swaps your plates when nobody is watching.", true)));
        }
        /// <summary>
        /// The opening of a night on foot, in Moss &amp; Daughters Dispatch. Vell runs the counter, Moss is under the cab on
        /// the lift, two drivers are on their break by the vending machine and one is smoking by the door. Talk to Vell:
        /// she explains the night (the flood line, the quota, the cases) and offers tonight's three contracts. Pick one,
        /// walk out to bay three, get in.
        /// </summary>
        IEnumerator DepotShift(string th, (string, string)[] chapterLines)
        {
            var c = City.I; Game.I.state = Game.State.OnFoot; Hud.I.Show(false);
            Screens.I.Loaded(); Screens.I.ClearAll();
            bool briefed = false, inCab = false, talking = false;
            var cast = new List<GameObject>();
            // ---- the people
            int Body(string key) { var p = Peds.I; if (!p) return 0; for (int k = 0; k < p.BodyCount; k++) if (p.BodyName(k).Contains(key)) return k; return 0; }
            GameObject Person(string mark, string body, string anim, int seed, string who, string prompt, Color? tint = null)
            {
                if (!Peds.I || !c.DepotMarks.TryGetValue(mark, out var m)) return null;
                var go = Peds.I.Actor(Body(body), seed, anim, m.pos, m.yaw, c.DepotRoot, tint); if (!go) return null;
                cast.Add(go);
                var col = go.AddComponent<CapsuleCollider>(); col.center = Vector3.up * .9f; col.height = 1.8f; col.radius = .35f; col.isTrigger = true;
                var it = go.AddComponent<Interactable>(); it.prompt = prompt; it.who = who; return go;
            }
            var vell = Person("vell", "claudia", "Idle", 11, "vell", "Talk to Vell  ·  Dispatch");
            var moss = Person("moss", "eric", "Shrug", 23, "moss", "Talk to Moss  ·  Mechanic");
            var drA = Person("driverA", "carla", "Talk", 37, "driver", "Talk to Ines  ·  Driver");
            var drB = Person("driverB", "mike", "Idle", 41, "driver2", "Talk to Teodor  ·  Driver");
            var smk = Person("smoker", "carla", "Lean", 53, "smoker", "Talk to Yusra  ·  Driver");
            // K-7, the workshop android, holding the inspection lamp under the lift
            if (Peds.I && c.DepotMarks.TryGetValue("moss", out var km)) { var k7 = Peds.I.CastActor("Android", 7, "Idle", km.pos + new Vector3(3.4f, 0, .2f), -35, c.DepotRoot); if (k7) { cast.Add(k7); var col = k7.AddComponent<CapsuleCollider>(); col.center = Vector3.up * .9f; col.height = 1.8f; col.radius = .35f; col.isTrigger = true; var it = k7.AddComponent<Interactable>(); it.prompt = "Talk to K-7  ·  Workshop unit"; it.who = "k7"; } }
            GameObject noor = null;
            // the drivers on their break don't stand on a spot: coffee, the vending machine, the board, a locker, a table
            void Stroll(GameObject who, float first, params (string mark, string group)[] plan)
            {
                if (!who) return; var st = who.AddComponent<DepotStroll>();
                foreach (var (mk, gr) in plan) if (c.DepotMarks.TryGetValue(mk, out var m)) st.stops.Add((m.pos, m.yaw, gr));
                st.stops.Add((who.transform.position, who.transform.eulerAngles.y, "Idle"));
                st.Init(first);
            }
            DepotStroll.Hold = false; DepotStroll.People.Clear();
            foreach (var g in cast) if (g) DepotStroll.People.Add(g.transform);
            if (OnFoot.I) DepotStroll.People.Add(OnFoot.I.transform);
            Stroll(drA, 6, ("st_coffee", "Idle"), ("st_board", "Idle"), ("st_table", "Talk"), ("st_vend", "Idle"));
            Stroll(drB, 14, ("st_locker", "Idle"), ("st_vend", "Idle"), ("st_board", "Idle"), ("st_coffee", "Lean"));   // v7: no tech at the terminal until there is a model that stands and moves properly
            // a cab on the lift in the workshop, under repair: the spare. Seated on the pads, a front wheel off and leaning on the post.
            if (c.DepotMarks.TryGetValue("liftCab", out var lc))
            {
                var spare = Nsm.Get("cab3").Spawn("Cab", c.DepotRoot); spare.name = "Spare cab on the lift";
                spare.transform.SetPositionAndRotation(lc.pos, Quaternion.Euler(0, lc.yaw, 0));
                var rends = spare.GetComponentsInChildren<Renderer>();
                if (rends.Length > 0)
                {
                    var b = rends[0].bounds; foreach (var rr in rends) b.Encapsulate(rr.bounds);
                    // the sills sit on the pads; the wheels hang a hand's width below them
                    spare.transform.position += Vector3.up * (lc.pos.y - .24f - b.min.y);
                    foreach (var rr in rends)
                    {
                        var n = rr.name.ToLowerInvariant(); var lp = spare.transform.InverseTransformPoint(rr.bounds.center);
                        if (n.Contains("wheel") && lp.z > .5f && lp.x > .2f)
                        {
                            var wt = rr.transform; wt.SetParent(c.DepotRoot, true);
                            wt.position = lc.pos - Vector3.up * (lc.pos.y - City.Kerb) + new Vector3(2.25f, rr.bounds.extents.y + .02f, 1.1f);
                            wt.rotation = Quaternion.Euler(0, 90, 12) * wt.rotation; break;
                        }
                    }
                    b = rends[0].bounds; foreach (var rr in rends) if (rr) b.Encapsulate(rr.bounds);
                    var bc = spare.AddComponent<BoxCollider>(); bc.center = spare.transform.InverseTransformPoint(b.center); bc.size = spare.transform.InverseTransformVector(b.size); bc.size = new Vector3(Mathf.Abs(bc.size.x), Mathf.Abs(bc.size.y), Mathf.Abs(bc.size.z));
                }
                cast.Add(spare);
            }

            Transform Head(GameObject go) { if (!go) return null; var an = go.GetComponent<Animator>(); return an ? an.GetBoneTransform(HumanBodyBones.Head) : go.transform; }
            void Anim(GameObject go, string group) { if (go && go.TryGetComponent<HumanAnim>(out var h)) h.Set(group, 1); }

            // ---- a short exchange with someone; ends with an optional callback
            void Chat(GameObject who, (string, string)[] lines, System.Action after = null)
            {
                if (talking || !who) return; talking = true; DepotStroll.Hold = true;
                OnFoot.I?.Focus(Head(who)); Anim(who, "Talk");
                Screens.I.Scene(lines, null, () => { talking = false; DepotStroll.Hold = false; OnFoot.I?.Focus(null); Anim(who, who == vell ? "Idle" : who == moss ? "Shrug" : "Talk"); after?.Invoke(); });
            }
            var mossLines = new (string, string)[] { ("moss", "Engine's warm. If the dash starts ticking again, smack it right above the meter. That's the whole repair."), ("moss", "And if someone gives you an address that isn't on the map, take them anyway. Halcyon deletes the streets it doesn't want.") };
            var smalltalk = new System.Collections.Generic.Dictionary<string, (string, string)[]>
            {
                ["driver"] = new[] { ("INES", "They moved the evacuation line again. Third time this month."), ("INES", "If you're out past the market, watch the drones over the tram bridge. They sit there now.") },
                ["driver2"] = new[] { ("TEODOR", "That's mine up on the lift. Moss says Thursday. Moss always says Thursday."), ("TEODOR", "Vell's looking for you, by the way. She's got that face on.") },
                ["noor"] = new[] { ("NOOR", "Moss lets me use the terminal as long as I keep the dash pads running. Yours shows the jobs Halcyon tries to bury."), ("NOOR", "If a drone gets a clean look at you, break line of sight. I can scrub a plate. I can't scrub what it already saw.") },
                ["k7"] = new[] { ("K-7", "Bay three's brake lines are new. Bay three's driver is not."), ("K-7", "Moss says I'm not allowed to drive. I have read the manual four hundred times.") },
                ["smoker"] = new[] { ("YUSRA", "Nine days of rain. I've been counting."), ("YUSRA", "Bring back a fare that tips and I'll buy you a coffee from the bad machine.") },
            };
            // ---- the cab's driver door
            var door = new GameObject("Driver door"); door.transform.SetParent(car.transform, false); door.transform.localPosition = new Vector3(0, .9f, 0);
            var dc = door.AddComponent<BoxCollider>(); dc.isTrigger = true; dc.size = new Vector3(2.6f, 1.8f, 5.2f);
            var di = door.AddComponent<Interactable>(); di.prompt = "Get in the cab"; di.active = true; di.reach = 3.4f; di.onUse = () => { if (!CarEntry.Playing) { di.active = false; CarEntry.Play(car, () => inCab = true); } };
            c.DepotBoard.active = false; c.DepotBoard.prompt = "Tonight's board  ·  talk to Vell";

            // ---- the briefing
            void Brief()
            {
                var lines = new List<(string, string)>
                {
                    ("vell", "There you are. The coffee's fresh, so it's terrible. Come here, I'll run you through tonight."),
                    ("vell", "Halcyon moves the evacuation line at dawn. Everything below the Spine floods with Bloom, and anyone still down there is stuck."),
                    ("vell", "So, fares first. Make quota in each district before its gates lock, or you're on the wrong side of them when they do."),
                    ("vell", "Then the job we don't write on the board. Juno's people are moving three cases across the city. If someone hands you one, you take it. You don't open it."),
                    ("vell", "Jobs come up on the pad on your dash. Pick one, follow the gold line. If a drone gets a good look at you, break its line of sight. Bridges, awnings, steam."),
                };
                lines.AddRange(chapterLines);
                lines.Add(("vell", "Three contracts came in for tonight. Pick one."));
                Chat(vell, lines.ToArray(), () =>
                {
                    // tonight's contract: three of the unlocked plates, offered as Vell's jobs
                    var pool = Plates.All.FindAll(p => p.Unlocked); Shuffle(pool); if (pool.Count > 3) pool = pool.GetRange(0, 3);
                    var opts = pool.ConvertAll(p => $"<color={p.col}>{p.name}</color>   {p.effect}   <color=#ff8a7a>Cost: {p.cost}</color>").ToArray();
                    OnFoot.I?.Focus(Head(vell)); talking = true;
                    OnFoot.I?.Choose(opts, k =>
                    {
                        var p = pool[k]; Shift.I.plate = p; Shift.I.log.plate = p.name; Save.D.plate = p.id; Save.Write();
                        talking = false;
                        Chat(vell, new[] { ("vell", $"{p.name}. Good choice, probably. Bay three. Moss topped up the lift cells. Go.") }, () =>
                        {
                            briefed = true; di.prompt = "Get in the cab"; di.active = true; c.DepotBoard.prompt = $"Tonight: {D.ThemeName(th)}";
                        });
                    });
                });
            }
            OnFoot.Begin(c.DepotSpawn, c.DepotSpawnYaw, it =>
            {
                if (talking) return;
                if (it.who == "vell") { if (!briefed) Brief(); else Chat(vell, new[] { ("vell", "Bay three. Go on, the meter doesn't run itself.") }); }
                else if (it.who == "moss") Chat(moss, mossLines);
                else if (it.who != null && smalltalk.TryGetValue(it.who, out var l)) Chat(it.who == "driver" ? drA : it.who == "driver2" ? drB : it.who == "k7" || it.who == "noor" ? it.gameObject : smk, l);
            });
            OnFoot.I?.Mark(car.transform, "YOUR CAB");
            Hud.I.Voice("vell", "Your cab's out in bay three. The one on the lift is Teodor's, don't touch it. Come see me at the counter first.", true);
            Save.D.seenIntro = true; Save.Write();
            while (!inCab) yield return null;
            if (!briefed)
            {
                // skipped the counter: Vell gives you the short version over the radio, on your usual contract
                var p = Plates.ById(Save.D.plate) ?? Plates.All[0]; Shift.I.plate = p; Shift.I.log.plate = p.name;
                StartCoroutine(Later(2f, () => Hud.I.Voice("vell", "You walked straight past me. Fine. Fares first, make quota before the gates lock at dawn.", true)));
                StartCoroutine(Later(7f, () => Hud.I.Voice("vell", "If anyone hands you a case tonight, take it and don't open it. Jobs are on your dash pad.", true)));
            }
            // climb in: a beat in the cockpit, then the shift
            Screens.I.ClearAll(); NightShift.Voice.Stop();   // no cut to black: the entry shot ends where the cockpit view starts
            OnFoot.I?.Mark(null, null); OnFoot.I?.End(); Destroy(door);
            ChaseCam.I.view = 3; Go(); Game.I.state = Game.State.Drive;
            Hud.I.Banner(D.ThemeName(th).ToUpperInvariant(), $"Quota ¢{S.Quota()}  ·  the gate's open, the street's yours", "#f4e83a", 4f);
            Shift.I?.OnDistrictStart(0, th);
            Bark("start");
            StartCoroutine(Later(3.2f, () => { if (ChaseCam.I.view == 3) ChaseCam.I.view = 0; }));
            StartCoroutine(Later(4.5f, () => Hud.I.Voice("DOLORES", Controls.Connected ? "Right trigger to drive, A to drift, right bumper to boost, Y to fly. D-pad right opens the job pad." : "WASD to drive. Space to drift. Shift to boost. E to lift off. Tab opens the job pad.", true)));
        }

        void Go()
        {
            car.control = true; driving = true; Time.timeScale = 1; Game.I.state = Game.State.Drive;
            ChaseCam.I.orbit = false; ChaseCam.I.cine = false; ChaseCam.I.enabled = true; ChaseCam.I.Snap();
            Screens.I.ClearAll(); Hud.I.BuildMap(City.I); Hud.I.Show(true); JobPad.Ensure();
        }
        IEnumerator Later(float t, System.Action a) { yield return new WaitForSeconds(t); a(); }

        public void EndDistrict() { if (!driving) return; StartCoroutine(EndDistrictCo()); }
        IEnumerator EndDistrictCo()
        {
            bool deliveredStory=fares.DeliveredStory;
            driving = false; car.Release(); Game.I.state = Game.State.Menu; Hud.I.Show(false); Hud.I.CloseHail(); fares.Clear(); heat.Reset();
            if (S.crewId == "moss") S.hull = Mathf.Min(S.hullMax, S.hull + 1);
            Sfx.Play("chime");
            var th = S.Theme; var end = new List<(string, string)>(D.Scene(th + "_end"));
            if (!deliveredStory) end.InsertRange(0,D.Scene(th+"_handoff"));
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
            DawnWave.Stop(); OnFoot.I?.End();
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
            yield return ShiftReceipt.Show(kind, S);
            DarkHours.End(); NightRiders.Reset(); if (Shift.I != null) Destroy(Shift.I.gameObject);
            Screens.I.Results(kind, S, scrap, rep, () => Game.I.EndNight());
        }

        // ------------------------------------------------------------------ the drive
        void Update()
        {
            if (!driving || over || car == null || Game.I.state != Game.State.Drive) return;
            float dt = Time.deltaTime;
            if (Controls.Mask) UseMask();
            int pick = Controls.Choice; if (heat.hail != null) { for (int k = 0; k < 3; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k) || pick == k) heat.Answer(k, S); Hud.I.HailTimer(heat.hail != null ? heat.hail.t / 11 : 0); }
            else if (talking) { for (int k = 0; k < 2; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k) || (pick == 0 && k == 0) || (pick == 2 && k == 1)) AnswerTalk(k); talkT -= dt; Hud.I.HailTimer(talkT / 12); if (talking && talkT <= 0) { talking = false; Hud.I.CloseHail(); } }
            Controls.Tick(car.drifting ? .12f + .25f * Mathf.Clamp01(car.driftCharge) : 0, heat.Level > 0 ? (Mathf.Repeat(Time.time * 2, 1) < .5f ? new Color(1, 0, .05f) : new Color(0, .1f, 1)) : new Color(.37f, .95f, 1f));
            bool encOn = enc.Tick(dt);
            if (!encOn) { fares.Tick(dt, car); heat.Tick(dt, car, S); }
            if (!encOn && Shift.I != null) { Shift.I.Tick(dt); }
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
            // the Dark Hours: 00:00 at the first kerb, 05:00 when the Dawn Wave lands on the Spire
            float prog = S.finale ? 1 - (finale?.t ?? 0) / Mathf.Max(1, finale?.total ?? 180) : clock / Mathf.Max(1, shiftNow);
            float night = Shift.NightK(S.di, prog);
            clockStr = Shift.Clock(Shift.Minutes(S.di, prog));
            leftStr = S.finale ? T(finale?.t ?? 0) : T(left);
            Look.I.Night(Mathf.Clamp01(night / .9f));
            if (!S.finale)
            {
                if (S.cash >= S.Quota() && !quotaMet)
                {
                    quotaMet = true;
                    if (ThemeId != "orchard" || (fares.active != null && fares.active.dest.gate)) OpenGate();
                    else Hud.I.Voice("juno", "You've made quota, so come and get me. I'm in the Saint's head, and I'm not walking to the Spire.", true);
                    Hud.I.Banner("QUOTA MET", "The bridge north is open. Keep earning, or leave whenever you like.", "#7affb0", 4.2f); Sfx.Play("chime"); Bark("quota");
                }
                if (left < 45 && !dawnWarned) { dawnWarned = true; Hud.I.Banner("THE GATES ARE CLOSING", quotaMet ? "Get to the bridge north." : "Make quota before the district locks down.", "#FFC857"); Bark("dawnSoon"); }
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
                case "land": Controls.Rumble(Mathf.Clamp01(k * .03f), Mathf.Clamp01(k * .02f), .15f);
                    if (S.Mod("roofRat", 0) > 0 && car.transform.position.y > 6) { car.lift = Mathf.Min(1, car.lift + .25f); car.boost = Mathf.Min(1, car.boost + .25f); Hud.I.Pop("ROOF RAT", "LIFT + BOOST", "#4af0ff"); }
                    CamShake.Kick(Mathf.Min(.8f, k * .04f));
                    if (car.lastAir > .6f) Style(Mathf.RoundToInt(car.lastAir * 40), $"AIR {car.lastAir:0.0}s", "#4af0ff");
                    if (k > 30 && S.Mod("feather", 0) <= 0) Damage(1, "landing");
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
                case "liftOff": Hud.I.Banner("LANDING", "E to abort the approach", "#4af0ff", 2.3f); break;
                case "wallride": if (k < .6f) Hud.I.Pop("WALL RIDE", "", "#f4e83a"); Style(18, "", "#f4e83a", true); Controls.Rumble(0, .2f, .5f); break;
                case "wallrideEnd": Style(Mathf.RoundToInt(k * 40), $"WALL {k:0.0}s", "#f4e83a"); break;
                case "noCharge": Sfx.Play("hit", .4f, 1.5f); Bark("noCharge"); break;
                case "chargeOut": Sfx.Play("hit", .4f, 1.5f); Bark("chargeOut"); break;
            }
        }
        float pedLine = -99;
        public void OnImpact(Crash.Hit h, Collision c)
        {
            if (!driving || over || car.frozen) return;
            if (car.wallRiding || c.collider.GetComponentInParent<WallRide>() != null) return;   // riding walls never cost hull
            var tc = c.rigidbody != null ? c.rigidbody.GetComponent<TrafficCar>() : null;
            if (tc != null)
            {
                float kk = h.closing;
                // takedown: hit a car hard enough while you're moving fast and it's theirs to lose, not yours
                if (kk > 9 && car.Speed > 14 && Vector3.Dot(car.rb.linearVelocity.normalized, -h.normal) > .35f)
                {
                    tc.Hit(4); var push = (c.rigidbody.worldCenterOfMass - car.rb.worldCenterOfMass).normalized + Vector3.up * .35f;
                    c.rigidbody.AddForce(push * kk * c.rigidbody.mass * .55f, ForceMode.Impulse);
                    c.rigidbody.AddTorque(Random.onUnitSphere * c.rigidbody.mass * 4, ForceMode.Impulse);
                    Crash.I?.HitStop(.14f); CamShake.Kick(1f); Controls.Rumble(.9f, .6f, .3f);
                    Style(120, "TAKEDOWN", "#ff5c50"); Sfx.Play("boom", .5f, 1.2f);
                    if (heat.Witnessed(car.transform.position)) heat.Add(.6f, "traffic");
                    return;
                }
                fares.Note("hit"); heat.Add(kk > 8 ? .45f : .15f, "traffic");
                int pips = Crash.Pips(h); if (S.Mod("shuntSafe", 0) > 0) pips = Mathf.Max(0, pips - 1);
                if (pips > 0 && S.Mod("bull", 0) <= 0) Damage(pips, "traffic"); else if (kk > 4) Style(15, "SHUNT", "#ff5ec4");
                return;
            }
            if (c.gameObject.layer == 12) { Sfx.Play("hit", .5f, 1.3f); Style(10, "SMASH", "#efe6d8"); heat.Add(.06f, "smash"); if (S.Mod("bull", 0) > 0) S.cash += 5; if (S.Mod("scav", 0) > 0) { S.cash += (int)S.Mod("scav", 0); S.total += (int)S.Mod("scav", 0); } return; }
            if (c.gameObject.layer == 11)
            {
                // only a crime if Halcyon saw it
                if (heat.Witnessed(c.transform.position)) { heat.Add(1.2f, "ped"); Hud.I.Pop("WITNESSED", "HEAT +1", "#ff2a6d"); Hud.I.Voice("METER", "A drone saw that. Get out of its sight."); }
                else if (Time.time - pedLine > 20) { pedLine = Time.time; Hud.I.Voice("INSOMNIA", "They got back up, and now they're shouting. No drone saw it."); }
                return;
            }
            if (h.severity > 3) fares.Note("hit");
            int p = Crash.Pips(h); if (S.Mod("tough", 0) > 0) p = Mathf.Max(0, p - 1); if (p > 0 && S.Deal("crash2", 0) > 0) p++;
            if (p > 0) { Damage(p, "crash"); BreakCombo(); if (Random.value < .4f) Bark("crash"); }
            else if (h.severity > 4 && Random.value < .02f) Bark("kerb");
        }

        public void Damage(int k, string why)
        {
            if (S.Mod("boostShield", 0) > 0 && car.boosting) { Hud.I.Pop("REDLINE", "NO DAMAGE", "#ff5ec4"); return; }
            if (S.streak > 0) { S.streak = 0; Hud.I.Pop("STREAK LOST", "", "#ff2a6d"); }
            if (Time.time - lastDmg < .9f) return; lastDmg = Time.time;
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
            // the night goes on: a recovery truck rights the cab where it died and Moss docks the tow from your takings
            yield return Recover();
        }

        /// <summary>Puts the totalled cab back on its wheels at (or right beside) the wreck, repaired, for a tow fee.</summary>
        IEnumerator Recover()
        {
            var at = car.transform.position; var fw = car.transform.forward; fw.y = 0; if (fw.sqrMagnitude < .01f) fw = Vector3.forward; fw.Normalize();
            Hud.I.Flash(Color.black);
            yield return new WaitForSecondsRealtime(.35f);
            Vector3 spot; Vector3 dir;
            if (!Drivable(at, fw, out spot)) { RoadNear(at, out spot, out dir); fw = dir; }
            Crash.I?.Repair();
            car.Place(spot, fw); car.control = true; car.frozen = false;
            int fee = Mathf.Min(S.cash, 35 + S.di * 15); S.cash -= fee; S.hull = S.hullMax; S.wrecks++;
            heat.heat = Mathf.Max(0, heat.heat - 1); BreakCombo();
            ChaseCam.I.Snap(); driving = true;
            Hud.I.Banner("RECOVERED", fee > 0 ? $"Tow and patch-up: ¢{fee}" : "Moss put the tow on your tab.", "#5ef4ff", 3f);
            Bark("recovered", .8f);
        }
        static bool Drivable(Vector3 at, Vector3 fw, out Vector3 spot)
        {
            spot = at;
            if (!Physics.Raycast(at + Vector3.up * 2.5f, Vector3.down, out var hit, 8, ~(1 << 8 | 1 << 13 | 1 << 11 | 1 << 2), QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < .9f) return false;
            spot = hit.point + Vector3.up * .05f;
            var rot = Quaternion.LookRotation(fw);
            return !Physics.CheckBox(spot + Vector3.up * 1.1f, new Vector3(1.1f, .7f, 2.6f), rot, ~(1 << 8 | 1 << 13 | 1 << 11 | 1 << 2 | 1 << 9), QueryTriggerInteraction.Ignore);
        }
        /// <summary>The nearest lane on the street grid, stepped along until it is clear.</summary>
        static void RoadNear(Vector3 at, out Vector3 spot, out Vector3 dir)
        {
            float P = City.P, lane = City.Road * .35f;
            float gx = Mathf.Round(at.x / P) * P, gz = Mathf.Round(at.z / P) * P;
            bool alongZ = Mathf.Abs(at.x - gx) < Mathf.Abs(at.z - gz);
            dir = alongZ ? Vector3.forward : Vector3.right;
            var basePt = alongZ ? new Vector3(gx - lane, 0, at.z) : new Vector3(at.x, 0, gz + lane);
            spot = basePt;
            for (int k = 0; k < 24; k++)
            {
                var p = basePt + dir * (k % 2 == 0 ? k * 3 : -k * 3);
                if (Drivable(new Vector3(p.x, 3, p.z), dir, out var s)) { spot = s; return; }
            }
            spot = new Vector3(basePt.x, .05f, basePt.z);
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
        public void Bark(string kind, float prob = 1)
        {
            if (Random.value > prob) return;
            // the Dash Parliament takes most of the lines now; the original voices still get theirs
            if (Parliament.Has(kind) && Random.value < .62f) { Parliament.Say(kind); return; }
            var (who, text) = D.Bark(kind, r); if (who != null) Hud.I.Voice(who, text);
        }

        public void UseMask()
        {
            if (S.masks <= 0 && S.wares.Contains("plates")) { S.DropWare("plates"); S.masks++; Hud.I.Pop("SPARE PLATES", "from the trunk", "#ffb000"); }
            heat.UseMask(car, S);
        }
        public void StartTalk(Fare f) { if (Cab.I != null && Cab.I.cockpit != null) ChaseCam.I.Force(3, 13); talking = true; talkFare = f; talkT = 12; Sfx.Play("chime", .5f, 1.5f); Hud.I.Talk(f, S, AnswerTalk); }
        public void AnswerTalk(int i)
        {
            if (!talking) return; talking = false; var f = talkFare;
            var a = D.L(D.G(f.pax.talk, "a")); if (a == null || i < 0 || i >= a.Count) return;
            var opt = D.L(a[i]); string sk = ((string)opt[2]).ToUpperInvariant(); int diff = 8 + (i > 0 ? 2 : 0);
            int d1 = Random.Range(1, 7), d2 = Random.Range(1, 7); int k = S.Skill(sk);
            bool win = d1 + d2 == 12 || (d1 + d2 != 2 && d1 + d2 + k >= diff);
            string reply=win?(string)opt[1]:opt.Count>3&&opt[3] is string failure?failure:"The passenger lets the question pass and looks back out at the street.";
            f.talkGood = win; Hud.I.TalkResult(reply, new Roll { skill = sk, d1 = d1, d2 = d2, sk = k, diff = diff, win = win });
        }

        // ------------------------------------------------------------------ fares report back here
        public void OnBoard(Fare f)
        {
            if (f.dest.gate && quotaMet) OpenGate();
            Sfx.Play("chime", .6f, 1.2f); Hud.I.PaxCard(f, "board", 0, 0, false); Bark("pickup", .35f); S.passengerSkill = null;
            if (f.pax.trait == "wanted") heat.Add(2, "wanted");
            Shift.I?.OnBoard(f);
        }
        public void OnDeliver(Fare f, int total, int stars, bool good)
        {
            if (Shift.I != null) total = Shift.I.OnDeliver(f, total, stars);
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
        readonly Run run; public float t = 180, total = 180; public int stage; bool talked;
        public Finale(Run r)
        {
            run = r; Run.I.heat.heat = 3; r.car.lift = 1; Hud.I.Voice("juno", "Fly us through the relay rings, then set us down on the crown and I'll do the rest.", true);
            // the Dawn Wave: how long you have depends on whether you took One More Fare (and on a FLEET plate)
            t = total = Shift.I != null ? Shift.I.FinaleTime(180) : 180; DawnWave.Begin(total);
        }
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
            float k = Mathf.Clamp01((car.transform.position.y - 200) / 160f), wave = 1 - Mathf.Clamp01(t / Mathf.Max(1, total));
            Look.I.Dawn(Mathf.Max(.15f + k * .85f, .1f + wave * .9f));
            if (!talked && stage >= 3 && !car.flying && car.transform.position.y > sp.crownY - 4 && car.Speed < 4)
            {
                talked = true; run.enc.BeginScene(D.R["FINAL_TALK"], how => { run.endingKind = how; run.EndRun("dawn"); });
                return;
            }
            if (t <= 0) { Hud.I.Banner("05:00 · CLAIMED", "The Dawn Wave caught you on a live street.", "#FF8FA3", 4f); run.EndRun("bloom"); }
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
