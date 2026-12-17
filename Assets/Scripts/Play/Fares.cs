using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    public class Spot { public Vector3 pos, figPos; public float yaw; public Pad pad; }
    public class Pad { public Vector3 pos; public float r = 5.5f; public string name; public bool saint, authored; public GameObject go; }
    public class Dest { public Vector3 pos; public string name; public Pad pad; public bool gate; public TrafficCar tail; }
    public class Offer { public Spot spot; public Pax pax; public object story; public float expire, t; public Beacon beam; public Peds.Ped fig; public Color col; public Pad transfer; }
    public class Fare
    {
        public Pax pax; public Dest dest; public object story; public float time, tmax, pay, dist0, air, drift, meter, tailT, sus, lost;
        public int hits, near, stops; public bool talked, talkGood, sky, twisted; public Beacon beam; public float twistAt = -1, mult = 1, timeBonus;
        /// <summary>Cargo Chemistry rules that fired for this ride.</summary>
        public HashSet<string> chem = new();
        public static string Objective(Fare f)
        {
            if (f.dest.tail != null) return "Tail the marked car. Stay 8 to 35 m back for 25 s.";
            if (f.dest.gate) return "Take them to the Spire.";
            return f.pax.trait switch
            {
                "late" => "They're late. Double pay inside the clock, half after.",
                "sick" => "Motion-sick. No drifting, no jumps.",
                "thrill" => "Thrill-seeker. Air time and near misses pay.",
                "fragile" => "Fragile cargo. Every hit costs 20%.",
                "wanted" => "Wanted. Keep the drones off them.",
                "tipper" => "Big tipper, if the ride is perfect.",
                "flyer" => "Flyer. Land them on a rooftop pad.",
                "talker" => "Talker. Say the right thing.",
                "race" => "Race the clock. Double inside two thirds.",
                "vip" => "VIP. Triple pay for a clean ride, no contact.",
                "getaway" => "Getaway. Lose the heat before you drop them.",
                "hopper" => "Bar-hopper. Two stops, then home.",
                "rescue" => "Rescue run to the clinic. Fast and smooth.",
                _ => f.dest.pad != null ? "Rooftop drop. Land on the pad." : "Get them there in one piece."
            };
        }
    }

    /// <summary>
    /// Fares, ported from the web build: kerbside hails and rooftop pads, boarding by stopping beside them, a route
    /// line on the road, passenger traits that bend the ride (late, motion-sick, thrill-seeker, fragile, wanted,
    /// tipper, talker, flyer, bar-hopper, tail-that-car, rooftop rescue), the district's story fare, and the payout.
    /// </summary>
    public class Fares : MonoBehaviour
    {
        public static Fares I;
        public readonly List<Offer> offers = new(); public readonly List<Pad> pads = new(); public Fare active; public (Offer o, float t)? boarding;
        internal bool DeliveredStory => storyDone;
        City city; RunState run; Rng r; object story; bool storyDone; float talkAt; float tailWarn, gaWarn; LineRenderer rib; float ribT;
        readonly List<Beacon> beaconPool = new();
        /// <summary>The job accepted on the dispatch pad: the route leads here until it's picked up or gone.</summary>
        public Offer chosen;
        static readonly string[] Bars = { "THE LAST RESORT", "BAR HOLE", "KARAOKE 9", "THE WET DOG", "MOTH CLUB", "SAKE TANK" };

        public static Fares Create() { var go = new GameObject("Fares"); I = go.AddComponent<Fares>(); I.MakeRibbon(); return I; }
        void MakeRibbon()
        {
            var go = new GameObject("Route"); go.transform.SetParent(transform, false); rib = go.AddComponent<LineRenderer>();
            rib.sharedMaterial = Mats.City("RingFx"); rib.widthMultiplier = .32f; rib.textureMode = LineTextureMode.Tile; rib.alignment = LineAlignment.TransformZ;
            go.transform.rotation = Quaternion.Euler(90, 0, 0); rib.numCapVertices = 2; rib.shadowCastingMode = ShadowCastingMode.Off; rib.enabled = false;
        }

        public void Clear()
        {
            foreach (var o in offers) { o.beam?.Off(); if (o.fig != null) Peds.I?.Remove(o.fig); }
            offers.Clear(); chosen = null; if (active?.beam != null) active.beam.Off(); active = null; boarding = null; if (rib) rib.enabled = false;
            foreach (var p in pads) if (p.go) Destroy(p.go); pads.Clear();
        }
        Pad westCourt, eastCourt, relayCourt;
        public void Build(City c, RunState rs, int seed, bool elevatedDispatch = false)
        {
            Clear(); city = c; run = rs; r = new Rng(seed * 7 + 3);
            story = D.G(D.Obj("STORY_FARES"), rs.Theme); storyDone = false;
            MakePads();
            if (elevatedDispatch && westCourt != null && eastCourt != null)
            {
                var spot = new Spot { pos = westCourt.pos, pad = westCourt, figPos = westCourt.pos + Vector3.forward * 5f };
                var pax = new Pax { name = "IONA", id = "juno", storyPortrait = "iona", who = "concourse engineer", trait = "plain",
                    hello = "East Court, through the bore. The council is cutting power to the Orchard lifts. People are still waiting on those platforms.",
                    byeGood = "If the lifts are dark on your way back, tell dispatch. We can still get people down by cab.", byeBad = "I'll walk the last bit.", seed = 106 };
                AddOffer(spot, pax, null, 0, eastCourt);
                if (relayCourt != null)
                {
                    var departure = new Spot { pos = eastCourt.pos, pad = eastCourt, figPos = eastCourt.pos + Vector3.forward * 5.8f };
                    var relay = new Pax { name = "VEY", id = "guard", storyPortrait = "vey", who = "relay technician", trait = "fragile",
                        hello = "Kestrel Relay. Old rain records are in the case. We can use them to tell a broken pipe from a flood.",
                        byeGood = "I used to play these for my dad. He said the city sounded bigger before the wall went up.",
                        byeBad = "I'll check the tapes upstairs.", seed = 404 };
                    AddOffer(departure, relay, null, 0, relayCourt);
                }
            }
            Refill();
        }

        // ------------------------------------------------------------------ rooftop pads
        void MakePads()
        {
            var names = D.Strs(D.R["PADS"]); var cands = new List<Bounds>();
            westCourt = eastCourt = relayCourt = null;
            if (city.HasSkyline)
            {
                westCourt = new Pad { pos = City.SkylineWest, name = "GLASSLINE WEST", r = 5.7f, authored = true };
                eastCourt = new Pad { pos = City.SkylineEast, name = "GLASSLINE EAST", r = 5.7f, authored = true };
                pads.Add(westCourt); pads.Add(eastCourt);
                if (city.HasRelay)
                {
                    relayCourt = new Pad { pos = City.RelayPad, name = "KESTREL RELAY", r = 5.8f, authored = true };
                    pads.Add(relayCourt);
                }
            }
            foreach (var b in city.buildings) if (b.size.x > 11 && b.size.z > 11 && b.max.y > 14 && b.max.y < 200) cands.Add(b);
            for (int i = cands.Count - 1; i > 0; i--) { int j = r.Range(0, i + 1); (cands[i], cands[j]) = (cands[j], cands[i]); }
            foreach (var b in cands)
            {
                if (pads.Count >= 7) break;
                var spot = city.ClearRoofSpot(b, 5.5f + .6f); if (spot == null) continue;   // only roofs with room to land: no huts, towers or gardens on the pad
                var p = spot.Value;
                if (pads.Exists(q => Vector3.Distance(Flat(q.pos), Flat(p)) < 70)) continue;
                var pad = new Pad { pos = p, name = names[pads.Count % names.Count] };
                pad.go = PadMesh(pad); pads.Add(pad);
            }
        }
        GameObject PadMesh(Pad p)
        {
            var mb = new MeshBuilder(); var dark = Mats.City("Frame"); var amber = Mats.City("Lantern"); var paint = Mats.City("Wall_concrete");
            int n = 24; var c = Vector3.up * .05f;
            for (int k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n;
                Vector3 P(float a, float rr, float y) => new(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr);
                mb.Quad(dark, P(a0, 0, .18f), P(a1, 0, .18f), P(a1, p.r, .18f), P(a0, p.r, .18f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                if (k % 2 == 0) mb.Box(amber, P(a0, p.r - .45f, .18f) - new Vector3(.18f, 0, .18f), P(a0, p.r - .45f, .22f) + new Vector3(.18f, 0, .18f));
            }
            mb.Box(paint, new Vector3(-1.1f, .18f, -1.2f), new Vector3(-.75f, .2f, 1.2f)); mb.Box(paint, new Vector3(.75f, .18f, -1.2f), new Vector3(1.1f, .2f, 1.2f)); mb.Box(paint, new Vector3(-.75f, .18f, -.18f), new Vector3(.75f, .2f, .18f));
            var go = new GameObject("Pad_" + p.name); go.transform.SetParent(transform, false); go.transform.position = p.pos;
            mb.Bake("PadMesh", go.transform, false);
            var lg = new GameObject("PadLight"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = Vector3.up * 3;
            var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); l.type = LightType.Point; l.lightUnit = LightUnit.Lumen; l.intensity = 1800; l.range = 10; l.color = new Color(1f, .7f, .25f);
            lg.GetComponent<HDAdditionalLightData>().volumetricDimmer = 0;
            return go;
        }

        // ------------------------------------------------------------------ kerbs and the grid
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        /// <summary>A kerbside stopping spot: the road point beside a hail spot, where the waving figure stands, and its heading.</summary>
        Spot CurbSpot(Vector3 near, float minDist)
        {
            var hs = city.hailSpots; if (hs.Count == 0) return null;
            for (int tries = 0; tries < 30; tries++)
            {
                var s = hs[r.Range(0, hs.Count)];
                if (Vector3.Distance(Flat(s), Flat(near)) < minDist) continue;
                float gx = Mathf.Round(s.x / City.P) * City.P, gz = Mathf.Round(s.z / City.P) * City.P;
                Vector3 road; float yaw;
                if (Mathf.Abs(s.x - gx) < Mathf.Abs(s.z - gz)) { road = new Vector3(gx + Mathf.Sign(s.x - gx) * (City.Road - 1.7f), 0, s.z); yaw = 0; }
                else { road = new Vector3(s.x, 0, gz + Mathf.Sign(s.z - gz) * (City.Road - 1.7f)); yaw = 90; }
                return new Spot { pos = road, figPos = s, yaw = yaw };
            }
            var f = hs[r.Range(0, hs.Count)]; return new Spot { pos = f, figPos = f };
        }
        static float RouteLen(Vector3 a, Vector3 b) => (Mathf.Abs(a.x - b.x) + Mathf.Abs(a.z - b.z)) * 1.08f;
        static List<Vector3> RoutePts(Vector3 a, Vector3 b)
        {
            // along the street the cab is on to the nearest junction line toward the target, then across, then in
            var pts = new List<Vector3> { a };
            float ax = Mathf.Round(a.x / City.P) * City.P, az = Mathf.Round(a.z / City.P) * City.P;
            bool onX = Mathf.Abs(a.x - ax) < Mathf.Abs(a.z - az);   // on a north-south street
            float bx = Mathf.Round(b.x / City.P) * City.P, bz = Mathf.Round(b.z / City.P) * City.P;
            if (onX) { pts.Add(new Vector3(ax, 0, bz)); pts.Add(new Vector3(b.x, 0, bz)); }
            else { pts.Add(new Vector3(bx, 0, az)); pts.Add(new Vector3(bx, 0, b.z)); }
            pts.Add(b); return pts;
        }

        Beacon GetBeacon() { foreach (var b in beaconPool) if (!b.on) return b; var nb = Beacon.Make(transform); beaconPool.Add(nb); return nb; }

        // ------------------------------------------------------------------ offers
        void Refill()
        {
            if (active != null || run.finale) return;
            int want = 4 + (int)run.Mod("offers", 0);
            var carPos = Run.I != null && Run.I.car != null ? Run.I.car.transform.position : Vector3.zero;
            if (story != null && !storyDone && !offers.Exists(o => o.story != null || o.transfer != null))
            {
                Spot spot = null; var pk = D.S(story, "pickup");
                if (run.Theme == "lantern")
                {
                    // Pim waits opposite the tide gauge, on the same side as the starting lane.
                    float z = City.P + 51;
                    spot = new Spot
                    {
                        pos = new Vector3(City.P - City.Road + 1.7f, 0, z),
                        figPos = new Vector3(City.P - City.Road - .6f, City.Kerb, z),
                    };
                }
                else if ((pk == "pad" || pk == "saint") && pads.Count > 0) { var p = pads[0]; spot = new Spot { pos = p.pos + Vector3.up * .2f, pad = p, figPos = p.pos + new Vector3(2.5f, .2f, 0) }; }
                spot ??= CurbSpot(carPos, 80);
                if (spot != null) AddOffer(spot, null, story, 0);
            }
            LongHaul();
            int guard = 0;
            while (offers.Count < want && guard++ < 20)
            {
                bool sky = r.Chance(.35f) && pads.Count > 2; Spot spot;
                if (sky)
                {
                    var free = pads.FindAll(q => !q.saint && !offers.Exists(o => o.spot.pad == q)); if (free.Count == 0) continue;
                    var p = free[r.Range(0, free.Count)]; spot = new Spot { pos = p.pos + Vector3.up * .2f, pad = p, figPos = p.pos + new Vector3(2.5f, .2f, 0), yaw = r.Range(0, 360f) };
                }
                else { spot = CurbSpot(carPos, 60); if (spot == null || offers.Exists(o => Vector3.Distance(Flat(o.spot.pos), Flat(spot.pos)) < 50)) continue; }
                bool fire = sky && r.Chance(Shift.I?.plate?.id == "ambulance" ? .5f : .2f);
                var pax = Pax.Make(r, fire ? "rescue" : null, sky);
                if (!fire) NightRiders.MaybeHaunt(pax);
                AddOffer(spot, pax, null, fire ? 55 : 0);
            }
        }
        // ------------------------------------------------------------------ long hauls: out of the gate, across the Wilds, to an outpost
        static readonly string[] HaulWho = { "relay technician, going back up", "night nurse for the outpost clinic", "a crate of insulin, cold-packed",
            "surveyor with a case of core samples", "someone's grandmother, visiting", "a courier who won't say what's in the tube" };
        float haulNext;
        void LongHaul()
        {
            var w = Wilds.World.I; if (w == null || !Wilds.World.Active || w.outposts.sites.Count == 0) return;
            if (offers.Exists(o => o.pax?.tag == "longhaul") || Time.time < haulNext) return;
            haulNext = Time.time + 40;
            // the pickup waits just inside a gate, on the apron where the highway starts
            var road = w.roads.list[r.Range(0, w.roads.list.Count)];
            var gate = road.p[0]; var into = -road.Tangent(0);
            var pos = gate + into * 26 + new Vector3(into.z, 0, -into.x) * 3.2f; pos.y = 0;
            var spot = new Spot { pos = pos, figPos = pos + new Vector3(into.z, 0, -into.x) * 2.2f + Vector3.up * .02f, yaw = Mathf.Atan2(into.x, into.z) * Mathf.Rad2Deg };
            var pax = Pax.Make(r, r.Chance(.5f) ? "fragile" : "plain");
            pax.tag = "longhaul"; pax.who = HaulWho[r.Range(0, HaulWho.Length)] + " · long haul";
            AddOffer(spot, pax, null, 0);
        }
        bool HaulDest(Pax pax, Vector3 cp, out Dest dest)
        {
            dest = null; var w = Wilds.World.I;
            if (pax?.tag != "longhaul" || w == null || w.outposts.sites.Count == 0) return false;
            // the outpost at the far end of the highway nearest the pickup
            Wilds.Outposts.Site best = null; float bd = float.MaxValue;
            for (int k = 0; k < w.roads.list.Count && k < w.outposts.sites.Count; k++) { float d = Vector3.Distance(Flat(w.roads.list[k].p[0]), Flat(cp)); if (d < bd) { bd = d; best = w.outposts.sites[k]; } }
            best ??= w.outposts.sites[0];
            var pad = new Pad { pos = best.pos, r = 17, name = best.name };
            dest = new Dest { pos = best.pos + Vector3.up * .2f, pad = pad, name = best.name };
            return true;
        }

        void AddOffer(Spot spot, Pax pax, object st, float expire, Pad transfer = null)
        {
            var col = st != null ? D.Col("#ff5ec4") : expire > 0 ? D.Col("#ff4a1a") : spot.pad != null ? D.Col("#4af0ff") : D.Col("#ffb000");
            var o = new Offer { spot = spot, pax = pax, story = st, expire = expire, col = col, transfer = transfer };
            o.beam = GetBeacon(); o.beam.Show(spot.pos, col, Beacon.Style(spot.pad));
            if (Peds.I != null) { o.fig = Peds.I.Spawn(Peds.Passengers[r.Range(0, Peds.Passengers.Length)], spot.figPos, Quaternion.identity, false); o.fig.clip = "Wave"; }
            offers.Add(o);
        }
        void RemoveOffer(Offer o) { if (chosen == o) chosen = null; o.beam?.Off(); if (o.fig != null) Peds.I?.Remove(o.fig); offers.Remove(o); }

        bool InSpot(CabController car, Vector3 pos, Pad pad)
        {
            var p = car.transform.position; float d = Vector3.Distance(Flat(p), Flat(pos));
            if (pad != null) return d < pad.r + .5f && !car.flying && Mathf.Abs(p.y - pad.pos.y) < 1.8f && car.Speed < 5;
            return d < 6.5f && p.y < 2 && car.Speed < 4.5f;
        }

        public void Tick(float dt, CabController car)
        {
            var cp = car.transform.position;
            for (int i = offers.Count - 1; i >= 0; i--) { var o = offers[i]; if (o.expire > 0) { o.expire -= dt; if (o.expire <= 0) { RemoveOffer(o); if (o.pax?.tag == "onemore") Hud.I.Voice("LEDGER", "The wedding suit caught someone else's cab. Triple tip, gone home in a stranger's car.", true); else if (o.pax?.tag == "stranded") { } else if (o.pax?.tag == "getaway") Hud.I.Voice("NERVE", "The crew found another driver. Somebody braver. Or dumber.", true); else Hud.I.Voice("INSOMNIA", "Somewhere up on a roof, a fire finished what it started. You weren't fast enough.", true); } } }
            foreach (var o in offers) if (o.fig != null && o.fig.t != null) o.fig.t.rotation = Quaternion.LookRotation(Flat(cp - o.fig.t.position).normalized + new Vector3(0, 0, 1e-4f));
            if (active != null) { UpdateActive(dt, car); return; }
            Offer near = null; foreach (var o in offers) if (InSpot(car, o.spot.pos, o.spot.pad)) near = o;
            // a getaway crew: THE WAIT instead of a normal pickup; driving off strands them
            if (near != null && near.pax?.tag == "getaway") { boarding = null; if (Getaway.Wait(near, Run.I, dt)) Board(near, car); return; }
            Getaway.Left(Run.I);
            if (near != null)
            {
                if (boarding == null || boarding.Value.o != near) boarding = (near, 0);
                boarding = (near, boarding.Value.t + dt);
                if (boarding.Value.t > .9f) Board(near, car);
            }
            else boarding = null;
        }

        void Board(Offer o, CabController car)
        {
            RemoveOffer(o); boarding = null; var cp = car.transform.position;
            var st = o.story;
            var pax = st != null ? new Pax { name = D.S(st, "name"), who = D.S(st, "who"), trait = D.S(st, "trait"), hello = D.S(st, "hello"), byeGood = D.S(st, "bye"), byeBad = D.S(st, "bye"), talk = D.G(st, "mid"), seed = 7, id = D.S(st, "id"), storyPortrait = D.S(st, "id") } : o.pax;
            Dest dest;
            bool dropPad = st != null ? D.S(st, "drop") == "pad" : (pax.trait == "flyer" || (o.spot.pad != null && r.Chance(.35f)));
            if (HaulDest(pax, cp, out var haul)) dest = haul;
            else if (o.transfer != null) dest = new Dest { pos = o.transfer.pos, name = o.transfer.name, pad = o.transfer };
            else if (westCourt != null && st != null && D.S(st, "id") == "pim")
                dest = new Dest { pos = westCourt.pos, name = westCourt.name, pad = westCourt };
            else if (st != null && D.S(st, "drop") == "gate") dest = new Dest { gate = true, pos = Gate.I.Pos, name = "THE SPIRE" };
            else if (dropPad && pads.Count > 1)
            {
                var c = pads.FindAll(q => q != o.spot.pad && !q.saint && Vector3.Distance(Flat(q.pos), Flat(cp)) > 90); var p = c.Count > 0 ? c[r.Range(0, c.Count)] : pads[0];
                dest = new Dest { pos = p.pos + Vector3.up * .2f, pad = p, name = p.name };
            }
            else if (pax.trait == "tail" && Traffic.I != null && Traffic.I.cars.Count > 0)
            {
                var c = Traffic.I.cars.FindAll(t => t != null && Vector3.Distance(t.transform.position, cp) is > 25 and < 140);
                var mark = c.Count > 0 ? c[r.Range(0, c.Count)] : Traffic.I.cars[0];
                dest = new Dest { tail = mark, pos = mark.transform.position, name = "THE MARKED CAR" };
            }
            else
            {
                var c = CurbSpot(cp, 120) ?? CurbSpot(cp, 0);
                dest = new Dest { pos = c.pos, name = (pax.trait == "rescue" ? "CLINIC · " : "") + D.Pick(D.R["STREET_NAMES"], r) + " " + r.Range(2, 98) };
            }
            float dist = Vector3.Distance(Flat(dest.pos), Flat(cp));
            float routeLen = dest.pad != null || dest.tail != null ? dist * 1.05f + (dest.tail != null ? 250 : 0) : RouteLen(cp, dest.pos);
            float time = routeLen / 12.5f + 18 + (dest.pad != null ? 10 : 0);
            bool longHaul = pax.tag == "longhaul";
            if (longHaul) { routeLen = dist * 1.25f; time = routeLen / 15f + 45; }
            if (pax.trait == "late") time *= .55f; if (dest.tail != null) time = 75;
            time *= run.Mod("patience", 1);
            float pay = (st != null ? D.F(st, "pay") : longHaul ? 150 + routeLen * .03f : 30 + routeLen * .17f) * run.PayMul();
            active = new Fare { pax = pax, dest = dest, story = st, time = time, tmax = time, pay = pay, dist0 = routeLen, sky = dest.pad != null || o.spot.pad != null, stops = pax.trait == "hopper" ? 2 : 0 };
            if (!dest.gate) { active.beam = GetBeacon(); active.beam.Show(dest.pos, D.Col(st != null ? "#ff5ec4" : "#4af0ff"), Beacon.Style(dest.pad)); }
            ribT = 0; talkAt = time * r.Range(.3f, .55f);
            // a plain ride sometimes turns: change of plans part way there
            if (st == null && dest.tail == null && dest.pad == null && !dest.gate && pax.trait is "plain" or "tipper" or "talker" or "late" or "wanted" && r.Chance(.3f)) active.twistAt = r.Range(.35f, .6f);
            Run.I.OnBoard(active);
        }
        /// <summary>A special job placed at a kerb near the cab (One More Fare). False if there's no room for it.</summary>
        public bool AddSpecialOffer(Pax pax, float expire = 75)
        {
            if (active != null || Run.I == null || Run.I.car == null) return false;
            var cp = Run.I.car.transform.position; var spot = CurbSpot(cp, 45) ?? CurbSpot(cp, 0); if (spot == null) return false;
            AddOffer(spot, pax, null, expire); return true;
        }
        /// <summary>A passenger who got in during a street encounter.</summary>
        public void BoardDirect(Pax pax, CabController car, float payK)
        {
            var o = new Offer { spot = new Spot { pos = car.transform.position }, pax = pax }; offers.Add(o); Board(o, car);
            if (active != null) { active.pay *= payK; active.time *= pax.trait == "getaway" ? 1.4f : 1; active.tmax = active.time; talkAt = 1e9f; }
        }

        void UpdateActive(float dt, CabController car)
        {
            var a = active; a.time -= dt; var cp = car.transform.position;
            a.meter = a.pay * Mathf.Clamp01(1 - Vector3.Distance(Flat(a.dest.pos), Flat(cp)) / Mathf.Max(1, a.dist0));
            if (a.pax.talk != null && !a.talked && a.tmax - a.time > talkAt * .7f && !car.flying) { a.talked = true; Run.I.StartTalk(a); }
            ribT -= dt; if (ribT <= 0) { ribT = .5f; DrawRibbon(car); }
            if (a.dest.gate) return;
            if (a.dest.tail != null)
            {
                var m = a.dest.tail; if (m == null) { Fail("lost"); return; }
                a.dest.pos = m.transform.position; a.beam?.Show(a.dest.pos, D.Col("#4af0ff"), 1);
                float d = Vector3.Distance(Flat(m.transform.position), Flat(cp));
                if (d > 8 && d < 35) a.tailT += dt; if (d < 8) a.sus += dt * .45f; else a.sus = Mathf.Max(0, a.sus - dt * .1f);
                a.lost = d > 45 ? a.lost + dt : Mathf.Max(0, a.lost - dt * 2);
                a.meter = a.pay * Mathf.Clamp01(a.tailT / 25);
                tailWarn -= dt;
                if (tailWarn <= 0) { if (d < 8) { Hud.I.Voice("NERVE", "Too close. They'll see us. Back off.", true); tailWarn = 3; } else if (d > 40) { Hud.I.Voice("NERVE", "We're losing them. Close the gap.", true); tailWarn = 3; } }
                if (a.tailT >= 25) { Deliver(); return; }
                if (a.sus >= 1 || a.lost > 6 || m.stunned > 0) { Fail(m.stunned > 0 ? "rammed" : a.sus >= 1 ? "spotted" : "lost"); return; }
                return;
            }
            if (a.twistAt > 0 && !a.twisted && Vector3.Distance(Flat(a.dest.pos), Flat(cp)) < a.dist0 * (1 - a.twistAt)) { a.twisted = true; Twist(car); return; }
            if (InSpot(car, a.dest.pos, a.dest.pad))
            {
                if (a.pax.trait == "getaway" && Heat.I.Level > 0) { gaWarn -= dt; if (gaWarn <= 0) { Hud.I.Voice("NERVE", "Not here, the drones are still on us. Lose them first.", true); gaWarn = 4; } }
                else if (a.stops > 0) NextStop(car);
                else Deliver();
            }
            if (a.time < -25 && a.story == null) { Sfx.Play("hit", .4f, 1.5f); Hud.I.Voice("METER", "They gave up and walked off into the rain, taking our money with them."); EndActive(); }
        }
        void Twist(CabController car)
        {
            var a = active; var cp = car.transform.position;
            var c = CurbSpot(cp, 160) ?? CurbSpot(cp, 60); if (c == null) return;
            string[] why = { "Not there. Somewhere they won't look.", "Change of plans. Take me to my sister's.", "Forget the address. Follow the river.", "They're waiting at that door. Keep driving." };
            a.dest = new Dest { pos = c.pos, name = D.Pick(D.R["STREET_NAMES"], r) + " " + r.Range(2, 98) };
            float len = RouteLen(cp, a.dest.pos); a.dist0 = len; a.time = Mathf.Max(a.time, 0) + len / 12.5f + 12; a.tmax = Mathf.Max(a.tmax, a.time); a.pay *= 1.6f;
            a.beam?.Show(a.dest.pos, D.Col("#ff5a1f"), 1); ribT = 0;
            Sfx.Play("chime", .5f, .8f); Hud.I.Banner("CHANGE OF PLANS", "New destination · fare +60%", "#ecebe6", 3f);
            Hud.I.Voice(a.pax.name, why[r.Range(0, why.Length)], true);
        }
        void Fail(string why)
        {
            Sfx.Play("hit", .4f, 1.5f);
            Hud.I.Voice("METER", why == "spotted" ? "They spotted us. Fare's off." : why == "rammed" ? "You rammed the car we were following. Bold. Unpaid." : "We lost them. Fare's off.", true);
            EndActive();
        }
        void NextStop(CabController car)
        {
            var a = active; a.stops--; int part = Mathf.RoundToInt(a.pay * .45f);
            Sfx.Play("coin"); Run.I.S.cash += part; Run.I.S.total += part;
            Hud.I.Pop($"+¢{part}", a.stops > 0 ? $"{a.stops} MORE STOP{(a.stops > 1 ? "S" : "")}" : "LAST STOP NEXT", "#ffd36a");
            Hud.I.Voice("METER", a.stops > 0 ? "Next bar. They're getting louder." : "Last stop. Please let it be the last stop.", true);
            var c = CurbSpot(car.transform.position, 100) ?? CurbSpot(car.transform.position, 0);
            a.dest = new Dest { pos = c.pos, name = Bars[r.Range(0, Bars.Length)] };
            float len = RouteLen(car.transform.position, a.dest.pos); a.dist0 = len; a.time = len / 12.5f + 16; a.tmax = a.time;
            a.beam?.Show(a.dest.pos, D.Col("#ffb000"), 1);
        }
        void Deliver()
        {
            var a = active; var tr = a.pax.trait; float mult = 1; bool onTime = a.time > 0;
            int stars = 5 - Mathf.Min(3, a.hits) - (onTime ? 0 : 1);
            switch (tr)
            {
                case "late": mult *= onTime ? 2 : .5f; break;
                case "sick": mult *= (a.drift < 1 && a.air < .5f) ? 1.7f : .6f; break;
                case "thrill": mult *= 1 + Mathf.Min(2.5f, a.air * .3f + a.near * .3f); break;
                case "fragile": mult *= Mathf.Max(.2f, 1 - a.hits * .2f); break;
                case "wanted": mult *= 2.2f; break;
                case "tipper": if (stars >= 5) mult *= 1.6f; break;
                case "flyer": mult *= a.dest.pad != null ? 1.5f : 1; break;
                case "talker": if (a.talkGood) mult *= 1.4f; break;
                case "race": mult *= a.time > a.tmax * .35f ? 2 : 1; break;
                case "vip": mult *= a.hits == 0 ? 3 : .8f; break;
                case "getaway": mult *= 3.5f; break;
                case "hopper": mult *= 1.3f; break;
                case "rescue": mult *= 2.2f; break;
                case "tail": mult *= 1.8f * (1 - a.sus * .4f); stars = 5 - Mathf.RoundToInt(a.sus * 3); break;
            }
            if (a.sky) mult *= run.Mod("skyPay", 1);
            float timeBonus = onTime ? a.pay * .35f * (a.time / a.tmax) : 0;
            int total = Mathf.RoundToInt(a.pay * mult + timeBonus); stars = Mathf.Clamp(stars, 1, 5); a.mult = mult; a.timeBonus = timeBonus;
            if (a.story != null) storyDone = true;
            var f = a; EndActive(); Run.I.OnDeliver(f, total, stars, stars >= 3);
        }
        void EndActive()
        {
            if (active?.beam != null) active.beam.Off();
            active = null; if (rib) rib.enabled = false; Refill();
        }
        public void Note(string type, float k = 1)
        {
            var a = active; if (a == null) return;
            if (type == "hit") a.hits++; else if (type == "air") a.air += k; else if (type == "near") a.near++; else if (type == "drift") a.drift += k;
        }

        void DrawRibbon(CabController car)
        {
            var a = active; var cp = car.transform.position;
            if (a.dest.pad != null || car.flying || cp.y > 3 || a.dest.gate || a.dest.tail != null) { rib.enabled = false; return; }
            var pts = RoutePts(cp, a.dest.pos); var dense = new List<Vector3>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                var p0 = pts[i]; var p1 = pts[i + 1]; float L = Vector3.Distance(p0, p1); int n = Mathf.Max(1, Mathf.CeilToInt(L / 3));
                var dir = (p1 - p0).normalized; var side = new Vector3(dir.z, 0, -dir.x) * 2.2f;
                for (int k = 0; k < n; k++) { var q = Vector3.Lerp(p0, p1, k / (float)n) + (i == 0 && k == 0 ? Vector3.zero : side); q.y = .22f; dense.Add(q); }
            }
            var e = a.dest.pos; e.y = .22f; dense.Add(e);
            if (dense.Count > 26) dense.RemoveRange(26, dense.Count - 26);   // only the next stretch
            rib.enabled = false; rib.positionCount = dense.Count; rib.SetPositions(dense.ToArray());
            var col = a.story != null ? D.Col("#ff5ec4") : D.Col("#ffb000"); rib.startColor = col; rib.endColor = new Color(col.r, col.g, col.b, 0);
        }

        /// <summary>Targets for the minimap and compass.</summary>
        public List<(Vector3 pos, string kind)> Targets()
        {
            var o = new List<(Vector3, string)>();
            if (active != null) o.Add((active.dest.pos, active.story != null ? "story" : "dest"));
            else if (chosen != null && offers.Contains(chosen)) { o.Add((chosen.spot.pos, "dest")); foreach (var f in offers) if (f != chosen) o.Add((f.spot.pos, f.story != null ? "story" : f.spot.pad != null ? "sky" : "fare")); }
            else foreach (var f in offers) o.Add((f.spot.pos, f.story != null ? "story" : f.spot.pad != null ? "sky" : "fare"));
            return o;
        }
    }

    public class Beacon : MonoBehaviour
    {
        public bool on; Transform ring; GameObject column; Light l; MeshRenderer[] rends; MaterialPropertyBlock mpb;
        public static int Style(Pad pad) => pad == null ? 1 : pad.authored ? 3 : 2;
        public static Beacon Make(Transform parent)
        {
            var go = new GameObject("Beacon"); go.transform.SetParent(parent, false); var b = go.AddComponent<Beacon>();
            var ring = new MeshBuilder(); var m = Mats.City("RingFx"); int n = 36; float r0 = 2.6f, r1 = 3.0f;
            for (int k = 0; k < n; k++)
            {
                if (k % 3 == 2) continue;
                float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n;
                Vector3 P(float a, float rr) => new(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                ring.Quad(m, P(a0, r0), P(a1, r0), P(a1, r1), P(a0, r1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
            b.ring = ring.Bake("Ring", go.transform, false).transform; b.ring.localPosition = Vector3.up * .06f;
            var beam = new MeshBuilder(); var bm = Mats.City("BeaconFx");
            for (int k = 0; k < 3; k++) { float a = k * Mathf.PI / 3; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .9f; beam.Quad(bm, -d, d, d + Vector3.up * 70, -d + Vector3.up * 70, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); }
            b.column = beam.Bake("Beam", go.transform, false);
            var lg = new GameObject("L"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = Vector3.up * 2.5f;
            b.l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); b.l.type = LightType.Point; b.l.lightUnit = LightUnit.Lumen; b.l.intensity = 1600; b.l.range = 10;
            lg.GetComponent<HDAdditionalLightData>().volumetricDimmer = 0;
            b.rends = go.GetComponentsInChildren<MeshRenderer>(); b.mpb = new MaterialPropertyBlock();
            go.SetActive(false); return b;
        }
        public void Show(Vector3 p, Color c, int style)
        {
            on = true; gameObject.SetActive(true); transform.position = p; l.color = c;
            column.SetActive(style != 3);
            l.intensity = style == 3 ? 260 : 1600;
            var lin = c.linear * 4;
            foreach (var r in rends) { r.GetPropertyBlock(mpb); mpb.SetVector("_EmissiveColor", lin); mpb.SetVector("_UnlitColor", new Vector4(c.r, c.g, c.b, 1)); r.SetPropertyBlock(mpb); }
            transform.localScale = Vector3.one * (style == 3 ? 1.64f : style == 2 ? 1.3f : 1);
        }
        public void Off() { on = false; if (this != null) gameObject.SetActive(false); }
        void Update() { ring.Rotate(0, Time.deltaTime * 50, 0); }
    }
}
