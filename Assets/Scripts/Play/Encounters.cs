using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Street encounters, ported from the web build: when you stop (or slow beside someone flagging you down), a stranger
    /// walks up and knocks on the window. The camera cuts inside the cab; the scene plays as subtitles; you answer with
    /// Disco-style skill checks (2d6 + skill vs difficulty), trunk items, or cash. Outcomes pay, hurt, add heat, hand
    /// you wares or mods, set story flags, or put a passenger in the back. The finale's conversation on the Spire's
    /// crown runs through the same machinery.
    /// </summary>
    public class Encounters : MonoBehaviour
    {
        public static Encounters I;
        public class Active { public object ev, node; public string phase = "walkin"; public float t; public Dictionary<string, float> flags = new() { ["discount"] = 1 }; public object fare; }
        class Actor { public Peds.Ped ped; public Vector3 local, from; public float delay, k; }
        public Active active; object pendingEv; float pendingT, pendingT0, cool, stillT; readonly HashSet<string> seen = new(); readonly List<Actor> actors = new();
        Action<string> onEnd; readonly Rng r = new(Environment.TickCount & 0xffff);
        static readonly Dictionary<string, string> Kind = new() { ["jacker"] = "pedE", ["fence"] = "fence", ["vip"] = "vip", ["guard"] = "guard", ["robber"] = "kiki", ["inspector"] = "inspector", ["android"] = "android", ["monk"] = "monk" };

        public static Encounters Create() { var go = new GameObject("Encounters"); I = go.AddComponent<Encounters>(); I.Reset(); return I; }
        public void Reset() { cool = 38 + r.Value * 20; pendingEv = null; Abort(); stillT = 0; seen.Clear(); }
        public void Abort() { ClearActors(); if (active != null) { Screens.I?.EncounterClose(); var car = Run.I?.car; if (car) car.frozen = false; ChaseCam.I.cine = false; } active = null; onEnd = null; }
        void ClearActors() { foreach (var a in actors) if (a.ped != null) Peds.I?.Remove(a.ped); actors.Clear(); }

        /// <summary>Every frame while driving; true while an encounter owns the controls.</summary>
        public bool Tick(float dt)
        {
            var R = Run.I; var car = R.car;
            if (active != null) { UpdateActive(dt); return true; }
            if (R.finale != null || R.S.finale || R.fares.boarding != null || R.heat.hail != null || R.talking) return false;
            var p = car.transform.position;
            bool ground = !car.flying && p.y < .8f;
            stillT = ground && car.Speed < 1.2f ? stillT + dt : 0;
            if (pendingEv != null)
            {
                pendingT -= dt;
                if (pendingT <= 0) { pendingEv = null; cool = 25 + r.Value * 20; return false; }
                var trig = D.S(pendingEv, "trigger");
                if (trig == "approach" && ground && car.Speed < 4.5f && pendingT < pendingT0 - 1.5f) { Begin(pendingEv); return true; }
                if (trig == "stopped" && stillT > 1.4f) { Begin(pendingEv); return true; }
                return false;
            }
            cool -= dt * (R.fares.active != null ? .5f : 1);
            if (cool > 0) return false;
            var pool = new List<object>(); var w = new List<float>();
            foreach (var e in D.Arr("ENCOUNTERS"))
            {
                var id = D.S(e, "id");
                if (seen.Contains(id) || (D.Has(e, "once") && R.S.flags.ContainsKey("enc_" + id))) continue;
                if (!D.Cond(D.G(e, "cond"), R.S.flags, R.fares.active != null, R.heat.Level, R.S.di)) continue;
                pool.Add(e); w.Add(D.F(e, "weight", 1));
            }
            if (pool.Count == 0) { seen.Clear(); cool = 10; return false; }
            var ev = pool[r.Weighted(w.ToArray())];
            pendingEv = ev; pendingT = pendingT0 = 32;
            var hint = D.L(D.G(ev, "hint"));
            if (hint != null) Hud.I.Voice((string)hint[0], (string)hint[1], true);
            else if (D.S(ev, "trigger") == "stopped") pendingT = 60;
            return false;
        }

        public void BeginScene(object ev, Action<string> done) { onEnd = done; Begin(ev); }
        void Begin(object ev)
        {
            var R = Run.I; var car = R.car; pendingEv = null; seen.Add(D.S(ev, "id")); if (D.Has(ev, "once")) R.S.flags["enc_" + D.S(ev, "id")] = "1";
            active = new Active { ev = ev }; car.frozen = true; ClearActors();
            var npc = D.S(ev, "npc");
            if (npc != null) Place(npc, new Vector3(-2.05f, 0, .25f), 0);
            var extra = D.L(D.G(ev, "extra"));
            if (extra != null) foreach (var x in extra) { var e = D.L(x); Place((string)e[0], new Vector3((float)(double)e[1] - .9f, 0, (float)(double)e[2] + .4f), .3f + actors.Count * .2f); }
            Stage(0);
            Hud.I.Show(false); Screens.I.EncounterOpen(ev, R.S); Sfx.Play("tick");
        }
        void Place(string kind, Vector3 local, float delay)
        {
            if (Peds.I == null) return;
            var ped = Peds.I.Spawn(Kind.TryGetValue(kind, out var k) ? k : "pedA", Run.I.car.transform.position, Quaternion.identity);
            ped.clip = "Walk"; ped.walker = false;
            // actors are staged around the cab: they must never shove it (they used to spawn inside it and push it along all scene)
            if (ped.t != null) foreach (var col in ped.t.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            actors.Add(new Actor { ped = ped, local = local, from = local + new Vector3(-2.6f, 0, 4.2f), delay = delay });
        }
        Vector3 ToWorld(Vector3 l) { var t = Run.I.car.transform; var p = t.position + t.right * l.x + t.forward * l.z; p.y = Mathf.Max(0, t.position.y - .3f); return p; }
        void Stage(float dt)
        {
            var car = Run.I.car.transform; bool leaving = active?.phase == "leave";
            foreach (var a in actors)
            {
                if (a.ped?.t == null) continue;
                a.delay -= dt; if (a.delay > 0) { a.ped.t.gameObject.SetActive(false); continue; }
                a.ped.t.gameObject.SetActive(true);
                a.k = Mathf.Clamp01(a.k + dt * (leaving ? -.8f : .9f)); float e = a.k * a.k * (3 - 2 * a.k);
                var l = Vector3.Lerp(a.from, a.local, e); var p = ToWorld(l); a.ped.t.position = p;
                bool walking = a.k > 0 && a.k < 1; a.ped.clip = walking ? "Walk" : active?.phase == "talk" ? "Talk" : "Idle";
                var face = walking ? (ToWorld(leaving ? a.from : a.local) - p) : (car.position - p); face.y = 0;
                if (face.sqrMagnitude > .01f) a.ped.t.rotation = Quaternion.LookRotation(face.normalized);
            }
            // the shot: from inside the cab, out of the driver's window at whoever's there
            var lead = actors.Count > 0 && actors[0].ped?.t != null ? actors[0].ped.t : null;
            if (lead != null && !leaving) { ChaseCam.I.cine = true; if (Cab.I != null && Cab.I.cockpit != null) { ChaseCam.I.cinePos = car.TransformPoint(Cab.Eye + new Vector3(-.05f, .02f, -.08f)); ChaseCam.I.cineLook = lead.position + Vector3.up * 1.55f; } else { var mid = Vector3.Lerp(car.position + Vector3.up * .9f, lead.position + Vector3.up * 1.45f, .55f); var side = (lead.position - car.position); side.y = 0; side.Normalize(); ChaseCam.I.cinePos = car.position - car.forward * 3.4f + side * 3.6f + Vector3.up * 1.7f; ChaseCam.I.cineLook = mid; } }
            else if (lead == null && active != null) { ChaseCam.I.cine = true; ChaseCam.I.cinePos = Cab.I != null && Cab.I.cockpit != null ? car.TransformPoint(Cab.Eye) : car.TransformPoint(new Vector3(1.6f, 2.0f, -6.0f)); ChaseCam.I.cineLook = car.TransformPoint(new Vector3(0, 0, 30)); }
        }

        void UpdateActive(float dt)
        {
            var A = active; A.t += dt; var lead = actors.Count > 0 ? actors[0] : null;
            if (A.phase == "walkin" && lead == null && A.t > .6f) { A.phase = "talk"; Goto(D.S(A.ev, "start")); }
            if (A.phase == "walkin" && lead != null && lead.k >= 1) { A.phase = "knock"; A.t = 0; }
            if (A.phase == "knock") { if (Mathf.FloorToInt(A.t * 7) != Mathf.FloorToInt((A.t - dt) * 7) && A.t < .9f) Sfx.Play("bump", .4f, 1.6f); if (A.t > 1.0f) { A.phase = "talk"; Goto(D.S(A.ev, "start")); } }
            if (A.phase == "leave" && actors.TrueForAll(a => a.k <= 0)) Finish();
            Stage(dt);
        }

        void Goto(string id)
        {
            var A = active; if (A == null) return; var node = D.G(D.G(A.ev, "nodes"), id); A.node = node;
            if (node == null) { End("leave"); return; }
            if (D.Has(node, "fx")) ApplyFx(D.O(D.G(node, "fx")));
            var lines = D.Lines(D.G(node, "lines"), r);
            Screens.I.EncounterLines(lines, A.ev, () =>
            {
                if (active == null) return;
                if (D.Has(node, "shop")) { Screens.I.EncounterShop(ShopStock(), A.flags.ContainsKey("clean"), Buy, () => Goto("bye")); return; }
                if (D.Has(node, "go")) { Goto(D.S(node, "go")); return; }
                if (D.Has(node, "end")) { Screens.I.EncounterEnd(() => End(D.S(node, "end"))); return; }
                Screens.I.EncounterOpts(Options(node), Pick);
            });
        }

        public class Opt { public string skill, item, text, win, lose, go; public int diff, sk; public float p; }
        List<Opt> Options(object node)
        {
            var run = Run.I.S; var list = new List<Opt>(); var raw = D.L(D.G(node, "opts")) ?? new List<object>();
            foreach (var o in raw)
            {
                var item = D.S(o, "item"); var need = D.S(o, "needFlag");
                if (item != null && !run.wares.Contains(item)) continue;
                if (need != null && !run.flags.ContainsKey(need)) continue;
                var op = new Opt { skill = D.S(o, "skill"), item = item, text = D.S(o, "text"), win = D.S(o, "win"), lose = D.S(o, "lose"), go = D.S(o, "go"), diff = (int)D.F(o, "diff") };
                if (op.skill != null) { op.sk = run.Skill(op.skill); op.p = run.Odds(op.skill, op.diff); }
                list.Add(op);
            }
            // trunk items that win a check outright
            foreach (var o in raw)
            {
                var sk = D.S(o, "skill"); if (sk == null) continue;
                foreach (var w in run.wares)
                {
                    var use = D.G(Catalog.Ware(w), "use"); var auto = D.S(use, "auto");
                    if (auto == sk && !list.Exists(x => x.item == w)) list.Add(new Opt { item = w, text = $"Use the {Catalog.WareName(w).ToLowerInvariant()}: {D.S(o, "text").Trim('"')}", go = D.S(o, "win") });
                }
            }
            return list;
        }
        void Pick(Opt o)
        {
            var run = Run.I.S;
            if (o.item != null) { run.DropWare(o.item); Sfx.Play("chime", .5f, 1.4f); Goto(o.go); return; }
            if (o.skill == null) { Goto(o.go); return; }
            void DoRoll(bool allowReroll)
            {
                int d1 = UnityEngine.Random.Range(1, 7), d2 = UnityEngine.Random.Range(1, 7);
                bool broth = run.wares.Contains("broth") && d1 + d2 + o.sk < o.diff && d1 + d2 + o.sk + 2 >= o.diff;
                int sk = o.sk + (broth ? 2 : 0);
                bool win = d1 + d2 == 12 || (d1 + d2 != 2 && d1 + d2 + sk >= o.diff);
                if (broth && win) run.DropWare("broth");
                bool canReroll = !win && allowReroll && run.Mod("reroll", 0) > 0 && run.rerolls < 1;
                Screens.I.EncounterRoll(new Roll { skill = o.skill, d1 = d1, d2 = d2, sk = o.sk, diff = o.diff, win = win, broth = broth && win }, canReroll, again => { if (again) { run.rerolls++; DoRoll(false); return; } Goto(win ? o.win : o.lose); });
            }
            DoRoll(true);
        }

        public class ShopItem { public string kind, ware; public Mod mod; public int price; public bool sold; }
        List<ShopItem> ShopStock()
        {
            var run = Run.I.S; float k = active.flags.TryGetValue("discount", out var dd) ? dd : 1;
            var pool = Catalog.Mods.FindAll(m => !run.mods.Contains(m)); for (int i = pool.Count - 1; i > 0; i--) { int j = r.Range(0, i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }
            var l = new List<ShopItem>(); for (int i = 0; i < Mathf.Min(3, pool.Count); i++) l.Add(new ShopItem { kind = "mod", mod = pool[i], price = Mathf.RoundToInt((45 + run.di * 15) * k) });
            l.Add(new ShopItem { kind = "ware", ware = r.Pick("battery", "plates", "cutters", "badge"), price = Mathf.RoundToInt(25 * k) });
            return l;
        }
        bool Buy(ShopItem it)
        {
            var R = Run.I; var run = R.S;
            if (run.cash < it.price) { Sfx.Play("hit", .4f, 1.5f); return false; }
            if (it.kind == "ware" && run.wares.Count >= run.TrunkSlots) { Sfx.Play("hit", .4f, 1.5f); Hud.I.Voice("DOLORES", "The trunk's full. Something has to go before anything else comes in.", true); return false; }
            run.cash -= it.price; Sfx.Play("coin");
            if (it.kind == "mod") { var set = run.AddMod(it.mod); run.ApplyStats(R.car); if (set != null) Hud.I.Banner("SET COMPLETE", Catalog.SetName(set), "#7affb0"); if (!active.flags.ContainsKey("clean")) R.heat.Add(.6f, "hot goods"); }
            else run.AddWare(it.ware);
            return true;
        }
        void ApplyFx(Dictionary<string, object> fx)
        {
            var R = Run.I; var run = R.S; var A = active;
            foreach (var kv in fx)
            {
                switch (kv.Key)
                {
                    case "cash": { int c = (int)(double)kv.Value; c = c < 0 ? -Mathf.Min(run.cash, -c) : c; run.cash += c; run.total += Mathf.Max(0, c); Hud.I.Pop(c >= 0 ? $"+¢{c}" : $"-¢{-c}", "", c >= 0 ? "#7affb0" : "#ff2a6d"); Sfx.Play(c >= 0 ? "coin" : "hit", .5f); break; }
                    case "hull": { int h = (int)(double)kv.Value; if (h < 0) { R.Damage(-h, "encounter"); CamShake.Kick(.5f); } else { run.hull = Mathf.Min(run.hullMax, run.hull + h); Crash.I?.SetHealth(run.hull / (float)Mathf.Max(1, run.hullMax)); } break; }
                    case "heat": { float h = (float)(double)kv.Value; if (h > 0) R.heat.Add(h, "encounter"); else R.heat.heat = Mathf.Max(0, R.heat.heat + h); break; }
                    case "ware": { var w = (string)kv.Value; if (run.AddWare(w)) Hud.I.Pop("TRUNK +1", Catalog.WareName(w), "#ffb000"); else Hud.I.Voice("DOLORES", "No room in the trunk, so it goes on the passenger seat and then out of the window.", true); break; }
                    case "mod": { var m = Catalog.ModById((string)kv.Value) ?? Catalog.Mods[r.Range(0, Catalog.Mods.Count)]; var set = run.AddMod(m); run.ApplyStats(R.car); Hud.I.Pop("MOD", m.name, "#7affb0"); if (set != null) Hud.I.Banner("SET COMPLETE", Catalog.SetName(set), "#7affb0"); break; }
                    case "style": R.Style((float)(double)kv.Value, "GETAWAY", "#ff5ec4"); break;
                    case "clean": A.flags["clean"] = 1; break;
                    case "discount": A.flags["discount"] = (float)(double)kv.Value; break;
                    case "fare": A.fare = kv.Value; break;
                    case "flag":
                        {
                            var sf = Save.D.Flags();
                            foreach (var f in D.O(kv.Value)) { var v = f.Value is double d ? ((int)d).ToString() : f.Value?.ToString(); run.flags[f.Key] = v; sf[f.Key] = v; }
                            Save.D.SetFlags(sf); Save.Write(); break;
                        }
                }
            }
        }
        void End(string how)
        {
            var R = Run.I; var A = active; Screens.I.EncounterClose();
            if (onEnd != null) { var cb = onEnd; onEnd = null; Finish(); cb(how); return; }
            if (how == "fare" && A.fare != null)
            {
                var p = Pax.Make(r, D.S(A.fare, "trait")); p.name = D.S(A.fare, "name"); p.who = D.S(A.fare, "who");
                ClearActors(); Finish(); R.fares.BoardDirect(p, R.car, D.F(A.fare, "payK", 1)); return;
            }
            if (how == "drive") { ClearActors(); Finish(); R.car.rb.AddForce(R.car.transform.forward * 8, ForceMode.VelocityChange); return; }
            A.phase = "leave"; A.t = 0; ChaseCam.I.cine = false;
        }
        void Finish()
        {
            ClearActors(); active = null; var car = Run.I.car; car.frozen = false; ChaseCam.I.cine = false; cool = 55 + r.Value * 35; stillT = -4;
            if (Run.I.driving) Hud.I.Show(true);
        }
    }
}
