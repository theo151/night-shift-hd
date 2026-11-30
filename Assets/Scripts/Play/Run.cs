using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>Gameplay events: style, heat and mods all listen here.</summary>
    public static class Events
    {
        public static void Damaged(string why)
        {
            Style.Drop();
            if (Mods.Has("decoy")) Drones.I?.LoseAll();
            Run.I?.Radio(Crew.OnShift.radio, .3f);
        }
        public static void Landed(float air)
        {
            Style.Add(air > 1.3f ? "BIG AIR" : "AIR", air * 110 * Mods.Stats.styleAir);
            Run.I.AddNitro(.04f * air); Jobs.ride.air += air;
            if (Mods.Has("meteor") && air > 1) Drones.I?.Shockwave(Run.I.car.transform.position, 14);
        }
        public static void NearMiss() { Jobs.ride.near++; Sfx.Play("whoosh"); Style.Add("NEAR MISS", 90); Run.I.AddNitro(.05f); }
        public static void TrafficHit(float speed)
        {
            Style.Add("SLAM", 60 * Mods.Stats.styleSmash); Run.I.AddHeat(.12f); CamShake.Kick(.5f);
            bool rammer = Mods.Has("bullbar") || (Mods.Has("overcharge") && Run.I.car.boosting);
            if (!rammer && speed > 22 * Mods.Stats.crashTol) Run.I.Damage(1, "traffic");
            if (Mods.Has("demo")) Run.I.AddNitro(.08f);
        }
        public static void Smash()
        {
            Style.Add("SMASH", 22 * Mods.Stats.styleSmash); Run.I.AddHeat(.03f); Jobs.ride.smash++;
            if (Mods.Has("magnet")) Run.I.Earn(3, false);
            if (Mods.Has("demo")) Run.I.AddNitro(.05f);
        }
        public static void Takedown()
        {
            Style.Add("TAKEDOWN", 260); Sfx.Play("boom"); Run.I.AddHeat(-.3f); Run.I.takedowns++; Save.D.totalTakedowns++;
            Run.I.Earn(Run.I.Has("blood") ? 40 : 12, false);
            if (Mods.Has("recycler")) Run.I.AddNitro(.34f);
            CamShake.Kick(.8f);
        }
    }

    /// <summary>Style chains: tricks stack into a chain with a growing multiplier; the chain banks after a breather.</summary>
    public static class Style
    {
        public static float chain, idle; public static int links; public static string last = ""; public static float total, rideStyle;
        public static float Mult => Mathf.Min(6, 1 + links / 3 * .5f) * (Mods.Set("HEAT") && Run.I != null ? 1 + Run.I.HeatLevel * .2f : 1);
        public static void Reset() { chain = 0; links = 0; idle = 0; total = 0; rideStyle = 0; last = ""; }
        public static void Add(string label, float pts)
        {
            if (Run.I == null || !Run.I.driving) return;
            chain += pts; links++; idle = 0; last = label;
            Hud.I?.Pop(label, pts);
        }
        public static void Tick(float dt, bool drifting, float speed)
        {
            if (drifting && speed > 10)
            {
                float k = dt * 70 * Mods.Stats.styleDrift * Mathf.Clamp01((speed - 10) / 12 + .4f);
                chain += k; idle = 0; if (last != "DRIFT") { last = "DRIFT"; links++; Hud.I?.Pop("DRIFT", 0); }
                Run.I.AddNitro(dt * .05f * (Mods.Has("hot_tyres") ? 2 : 1));
                if (Mods.Set("DRIFT")) Run.I.driftHeal += dt;
                Jobs.ride.drift += dt;
            }
            else idle += dt;
            if (chain > 0 && idle > 2.4f) Bank();
        }
        public static void Bank()
        {
            float v = chain * Mult; total += v; rideStyle += v;
            if (v > 30 && Run.I != null) { Run.I.Earn(Mathf.RoundToInt(v / 45f), true); Run.I.AddNitro(v / 2200f); Hud.I?.Banked(Mathf.RoundToInt(v)); }
            chain = 0; links = 0; last = "";
        }
        public static void Drop() { if (chain > 0) Hud.I?.Dropped(); chain = 0; links = 0; last = ""; }
    }

    /// <summary>
    /// One night: five districts and then the Spire. Each district is a shift: fill the quota with jobs before curfew,
    /// then reach the gate. Heat climbs and corp drones hunt you. Between districts you pick a mod, maybe deal with the
    /// Salesman, get patched up at the pit and choose where to go next. A wreck ends the night; Scrap and Rep come home.
    /// </summary>
    public class Run : MonoBehaviour
    {
        public static Run I;
        public int seed, district = -1, cred, earned, quota, takedowns, jobsDone, rerolls, curfewLate, hull, hullMax; public float clock, clockMax, heat;
        public bool driving, curfew, quotaMet, boss, over; public float driftHeal;
        public City.Theme theme; public Rng r; public CabController car;
        public readonly List<string> route = new();
        public int scrapEarned, repEarned; readonly List<int> visitedSalesman = new();
        public const int Districts = 5;
        public int HeatLevel => Mathf.Clamp(Mathf.FloorToInt(heat), 0, 5);
        float airTime; readonly HashSet<TrafficCar> nearCool = new(); float nearScan;

        public static Run Begin(CabController car)
        {
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("Run"); I = go.AddComponent<Run>(); I.car = car;
            I.seed = Random.Range(1, 1 << 30); I.r = new Rng(I.seed);
            Mods.Reset(); Style.Reset();
            I.rerolls = 1 + Save.D.Up("reroll"); I.cred = 60 * Save.D.Up("float");
            if (Save.D.CrewOn("nana")) { var offer = Mods.Offer(I.r, 1, 0); if (offer.Count > 0) Mods.Add(offer[0].id); }
            I.ApplyStats(); I.hull = I.hullMax;
            Save.D.runs++; Save.Write();
            return I;
        }

        public void ApplyStats()
        {
            var s = Mods.Stats; if (car == null) return;
            hullMax = 3 + Save.D.Up("hull") + s.hull - (Has("glass") ? 1 : 0);
            hull = Mathf.Min(hull, hullMax);
            car.veh.grip = 1.15f * s.grip; car.veh.engine = 9800 * s.drive; car.veh.topSpeed = 48 * s.top;
            car.nitroGain = s.nitroGain; car.nitroBurn = s.nitroTime;
        }
        public void AddNitro(float k) { if (car != null) car.boost = Mathf.Clamp01(car.boost + k * Mods.Stats.nitroGain); }

        // ------------------------------------------------------------------------------------- districts
        public void StartDistrict(City.Theme t)
        {
            district++; theme = t; route.Add(t.key);
            boss = t.key == "spire";
            earned = 0; curfew = false; quotaMet = false; over = false; heat = 0; driftHeal = 0;
            quota = Mathf.RoundToInt((110 + district * 65) * (Has("dice") ? 1.25f : 1)); clockMax = clock = (boss ? 240 : 200) + (Has("owl") ? 40 : 0);
            Style.Reset();
            StartCoroutine(Load());
        }

        IEnumerator Load()
        {
            Screens.I.Loading(theme.name, theme.jp, theme.tag);
            yield return null; yield return null;
            Game.I.BuildWorld(r.I(1, 1 << 20), theme);
            yield return null;
            Look.I.Mood(theme.key);
            var city = City.I;
            // start on a road near the first corner, facing in
            var start = new Vector3(1 * City.P - City.Road * .35f, 0, 1 * City.P + 16);
            car.Place(start, Vector3.forward); car.control = false; car.flying = false; car.fold = 0; car.boost = Mods.Has("capacitor") || Save.D.CrewOn("soo") ? 1 : Mathf.Max(car.boost, .34f);
            ChaseCam.I.orbit = false; ChaseCam.I.Snap();
            Jobs.I.Clear(); Drones.I.Clear(); Spire.I?.Cleanup();
            if (boss) { Gate.I.Hide(); Spire.Build(city); }
            else
            {
                int gi = r.I(city.nx - 1, city.nx + 1), gj = r.I(city.nz - 1, city.nz + 1);
                Gate.I.Place(new Vector3(gi * City.P, 0, (gj - .5f) * City.P), Vector3.forward);
                Jobs.I.Fill();
            }
            yield return new WaitForSeconds(.4f);
            Screens.I.Loaded();
            Screens.I.Scene(Story.Before[Mathf.Min(district, Story.Before.Length - 1)], () => Screens.I.Brief(this));
        }

        public void Go()
        {
            car.control = true; driving = true; Time.timeScale = 1; Game.I.state = Game.State.Drive;
            if (boss) Spire.I.Begin(); else Radio(Crew.OnShift.hello, 1);
        }

        void Update()
        {
            if (!driving || over || car == null) return;
            float dt = Time.deltaTime;
            clock -= dt;
            if (!boss)
            {
                if (clock <= 0 && !curfew) { curfew = true; clock = 0; heat = Mathf.Max(heat, 4.5f); Gate.I.Open(); Hud.I.Banner("CURFEW", "Heat maxed. Get to the gate!"); Sfx.Play("chime", 1, .6f); }
                float gain = .011f * (1 + district * .25f) * theme.heat * Mods.Stats.heatGain;
                heat = Mathf.Min(5.99f, heat + gain * dt);
                if (Drones.I.Hunting == 0 && !Has("blood")) heat = Mathf.Max(Mathf.Floor(heat), heat - .02f * Mods.Stats.lose * dt);
                if ((quotaMet || curfew) && Gate.I.Reached(car.transform.position)) EndDistrict();
            }
            else if (clock <= 0) { Wrecked("dawn"); return; }
            Style.Tick(dt, car.drifting && car.veh.Grounded >= 2 && !car.flying, car.Speed);
            if (driftHeal > 12) { driftHeal = 0; if (hull < hullMax) { hull++; Hud.I.Pop("REPAIRED", 0); } }
            // air
            if (car.Airborne) airTime += dt; else { if (airTime > .45f) Events.Landed(airTime); airTime = 0; }
            // near misses: traffic sliding past fast without contact
            if ((nearScan -= dt) < 0 && Traffic.I != null)
            {
                nearScan = .1f; var p = car.transform.position;
                if (car.Speed > 14 && !car.flying)
                    foreach (var tc in Traffic.I.cars)
                    {
                        if (tc == null) continue; float d = Vector3.Distance(tc.transform.position, p);
                        if (d < 3.6f && d > 2.0f && !nearCool.Contains(tc)) { nearCool.Add(tc); Events.NearMiss(); StartCoroutine(Uncool(tc)); }
                    }
            }
        }
        IEnumerator Uncool(TrafficCar tc) { yield return new WaitForSeconds(3); nearCool.Remove(tc); }

        /// <summary>Every bump the cab takes: traffic, props, walls.</summary>
        public void OnImpact(float imp, Collision c)
        {
            if (!driving || over) return;
            var tc = c.rigidbody != null ? c.rigidbody.GetComponent<TrafficCar>() : null;
            if (tc != null) { if (imp > 2) Events.TrafficHit(car.Speed + imp); return; }
            if (c.gameObject.layer == 12) { Events.Smash(); return; }
            if (c.rigidbody != null && c.rigidbody.GetComponent<Drone>() != null) return;
            if (imp > 9 * Mods.Stats.crashTol) Damage(1, "wall");
            else if (imp > 4) Style.Drop();
        }

        float hurtCool;
        public void Damage(int n, string why)
        {
            if (over || Time.time < hurtCool) return; hurtCool = Time.time + .8f;
            if (Has("devil") && why != "zap") n *= 2;
            hull -= n; Events.Damaged(why); Sfx.Play("hit"); CamShake.Kick(1); Hud.I.Hurt();
            if (hull <= 0) { hull = 0; Wrecked(why); }
        }
        public void AddHeat(float h) { if (!boss && driving) heat = Mathf.Clamp(heat + h * Mods.Stats.heatGain, 0, 5.99f); }

        public void Earn(int c, bool fromStyle)
        {
            if (c <= 0) return;
            cred += c; earned += c; Sfx.Play("coin", .5f, fromStyle ? 1.2f : 1);
            Hud.I.Cash(c);
            if (!quotaMet && !boss && earned >= quota) { quotaMet = true; Gate.I.Open(); Sfx.Play("chime"); Hud.I.Banner("QUOTA MET", "The gate is open. Keep earning or head out."); Radio(Crew.OnShift.radio, 1); }
        }
        public float PayMult => Mods.Stats.farePay * (Mods.Has("outlaw") ? 1 + .15f * HeatLevel : 1) * (Has("glass") ? 1.5f : 1);

        public void Radio(string[] lines, float chance)
        {
            if (lines == null || lines.Length == 0 || Random.value > chance) return;
            var c = Crew.OnShift; Hud.I.Talk(c.name + " // RADIO", c.face.accent, lines[Random.Range(0, lines.Length)], c.Portrait, 6);
        }

        // ------------------------------------------------------------------------------------- transitions
        public void EndDistrict()
        {
            driving = false; Style.Bank(); car.Release(); Game.I.state = Game.State.Menu;
            bool late = !quotaMet; if (late) curfewLate++;
            Jobs.I.Clear(); Drones.I.Clear();
            Save.D.bestDistrict = Mathf.Max(Save.D.bestDistrict, district + 1); Save.Write();
            if (skipPick) { skipPick = false; AfterPick(); return; }
            var offer = Mods.Offer(r, dice ? 4 : late ? 2 : 3, district + (dice ? 3 : 0)); dice = false;
            Screens.I.ModPick(this, offer, late);
        }

        public readonly List<string> deals = new(); bool skipPick, dice;
        public bool Has(string deal) => deals.Contains(deal);
        public void TakeDeal(string id)
        {
            deals.Add(id);
            if (id == "skin") { ApplyStats(); hull = hullMax; skipPick = true; }
            if (id == "dice") dice = true;
            Mods.Recalc(); ApplyStats();
        }

        public void AfterPick()
        {
            if ((district == 0 || district == 2 || district == 3) && !visitedSalesman.Contains(district)) { visitedSalesman.Add(district); Screens.I.Salesman(this, AfterPick); return; }
            // the pit: Moss patches you up
            int fix = Save.D.CrewOn("moss") ? 2 : 1; hull = Mathf.Min(hullMax, hull + fix);
            if (district + 1 >= Districts) { Screens.I.Pit(this, new List<City.Theme> { City.ThemeOf("spire") }); return; }
            var pool = new List<City.Theme>(); foreach (var t in City.Themes) if (t.key != "spire" && !route.Contains(t.key)) pool.Add(t);
            var opts = new List<City.Theme>();
            for (int k = 0; k < 2 && pool.Count > 0; k++) { var t = r.Pick(pool); pool.Remove(t); opts.Add(t); }
            Screens.I.Pit(this, opts);
        }

        public void Wrecked(string why)
        {
            if (over) return; over = true; driving = false; car.Release();
            CamShake.Kick(1.5f); Sfx.Play("boom"); Time.timeScale = .35f;
            Radio(Crew.OnShift.wreck, 1);
            Hud.I.Banner(why == "dawn" ? "DAWN PROTOCOL" : "WRECKED", why == "dawn" ? "The sun came up on the Warden's terms." : "The cab's had enough for one night.");
            Invoke(nameof(ShowWreck), 1.1f);
        }
        void ShowWreck() { Time.timeScale = 1; Finish(false); }

        public void Victory()
        {
            over = true; driving = false; car.Release(); Look.I.Mood("dawn");
            Radio(Crew.OnShift.win, 1);
            Invoke(nameof(ShowWin), 3.5f);
        }
        void ShowWin() { Screens.I.Scene(Story.Ending, () => Finish(true)); }

        void Finish(bool won)
        {
            Style.Bank(); Game.I.state = Game.State.Menu;
            scrapEarned = cred / 6 + takedowns * 4 + (district + (won ? 2 : 0)) * 12 + (won ? 80 : 0);
            repEarned = district * 3 + jobsDone * 2 + (won ? 25 : 0);
            Save.D.scrap += scrapEarned; Save.D.rep += repEarned; Save.D.bestCred = Mathf.Max(Save.D.bestCred, cred);
            if (won) Save.D.wins++;
            Save.Write();
            Drones.I.Clear(); Jobs.I.Clear(); Spire.I?.Cleanup();
            Screens.I.Results(this, won);
        }
    }

    /// <summary>The district exit: a neon toll arch across the road, shuttered until the quota is met (or curfew hits).</summary>
    public class Gate : MonoBehaviour
    {
        public static Gate I; GameObject shut, open; Vector3 at; bool isOpen; Light glow;
        public static Gate Create()
        {
            var go = new GameObject("Gate"); I = go.AddComponent<Gate>(); I.Build(); go.SetActive(false); return I;
        }
        void Build()
        {
            var mb = new MeshBuilder(); float hw = City.Road + .6f;
            var frame = Mats.City("Frame"); var neon = Mats.City("LeafGlowPink"); var sign = Mats.City("Lantern");
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Box(frame, new Vector3(s * hw - .6f, 0, -.8f), new Vector3(s * hw + .6f, 8, .8f));
                mb.Box(neon, new Vector3(s * (hw - .62f) - .08f, .4f, -.86f), new Vector3(s * (hw - .62f) + .08f, 7.6f, -.82f));
            }
            mb.Box(frame, new Vector3(-hw - .6f, 8, -.8f), new Vector3(hw + .6f, 9.4f, .8f));
            mb.Box(sign, new Vector3(-hw + .4f, 8.45f, -.88f), new Vector3(hw - .4f, 8.95f, -.82f));
            var arch = mb.Bake("Arch", transform, true);
            var sm = new MeshBuilder(); var slat = Mats.City("Shutter");
            for (int y = 0; y < 8; y++) sm.Box(slat, new Vector3(-hw + .6f, y + .08f, -.15f), new Vector3(hw - .6f, y + .92f, .15f));
            sm.Box(Mats.City("Aircraft"), new Vector3(-1.5f, 3.6f, -.22f), new Vector3(1.5f, 4.4f, -.16f));
            shut = sm.Bake("Shutter", transform, true);
            var om = new MeshBuilder(); var green = Mats.City("LeafGlowCyan");
            for (int k = 0; k < 3; k++) om.Box(green, new Vector3(-hw + 1, .03f, -3 + k * 3 - .4f), new Vector3(hw - 1, .07f, -3 + k * 3 + .4f));
            open = om.Bake("OpenFloor", transform, false);
            var lg = new GameObject("GateGlow"); lg.transform.SetParent(transform, false); lg.transform.localPosition = new Vector3(0, 4, -2);
            glow = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); glow.type = LightType.Point; glow.lightUnit = LightUnit.Lumen; glow.intensity = 6000; glow.range = 20; glow.color = new Color(1f, .25f, .45f);
        }
        public void Place(Vector3 p, Vector3 along)
        {
            at = p; transform.SetPositionAndRotation(p, Quaternion.LookRotation(along)); gameObject.SetActive(true);
            isOpen = false; shut.SetActive(true); open.SetActive(false); glow.color = new Color(1f, .25f, .45f);
        }
        public void Hide() => gameObject.SetActive(false);
        public void Open() { if (isOpen) return; isOpen = true; Sfx.Play("chime", 1, 1.3f); shut.SetActive(false); open.SetActive(true); glow.color = new Color(.3f, 1f, .7f); }
        public bool Reached(Vector3 p) { var d = p - at; d.y = 0; return isOpen && d.magnitude < 7; }
        public Vector3 Pos => at;
        public bool IsOpen => isOpen;
    }
}
