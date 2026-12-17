using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// EVERYTHING IS CARGO, and CARGO CHEMISTRY. When things share the car, rules fire: the passenger's trait, what's in
    /// the trunk, tonight's plate and the state of the driver react with each other. A rule can pay, calm, heat up or
    /// change the ride. Every rule you find goes into the Ledger for good, so players (and chat) can hunt the rest.
    /// </summary>
    public static class Chemistry
    {
        public class Rule
        {
            public string id, name, recipe, voice, line; public float pay = 1;
            public Func<Fare, Run, bool> when; public Action<Fare, Run> onBoard;
        }
        static bool Has(Run r, string ware) => r.S.wares.Contains(ware);
        static string PlateId => Shift.I?.plate?.id;

        public static readonly List<Rule> Rules = new()
        {
            new Rule { id = "borrowedAuthority", name = "BORROWED AUTHORITY", recipe = "Wanted + Borrowed Badge", voice = "PLATES", line = "They see the badge on the dash and sit up straighter. So does the drone. Heat -1.",
                when = (f, r) => f.pax.trait == "wanted" && Has(r, "badge"), onBoard = (f, r) => r.heat.heat = Mathf.Max(0, r.heat.heat - 1) },
            new Rule { id = "nobodyChecks", name = "NOBODY CHECKS A HEARSE", recipe = "Wanted + HEARSE or DIPLOMATIC plate", voice = "GHOST", line = "Nobody tails a hearse. Nobody wants to know who's in the back.",
                when = (f, r) => f.pax.trait == "wanted" && PlateId is "hearse" or "diplomatic", onBoard = (f, r) => r.heat.heat = Mathf.Max(0, r.heat.heat - 2) },
            new Rule { id = "nanasCure", name = "NANA'S CURE", recipe = "Motion-sick + Thermos of Broth", voice = "EMPATHY", line = "They drink half the thermos and the colour comes back to their face.", pay = 1.3f,
                when = (f, r) => f.pax.trait == "sick" && Has(r, "broth"), onBoard = (f, r) => Shift.I?.Composure(1, "NANA'S CURE") },
            new Rule { id = "singalong", name = "SINGALONG", recipe = "Talker + Mixtape", voice = "CHARM", line = "The mixtape hits the chorus. They know every word. So, it turns out, do you.", pay = 1.25f,
                when = (f, r) => f.pax.trait == "talker" && Has(r, "tape"), onBoard = (f, r) => Shift.I?.Composure(1, "SINGALONG") },
            new Rule { id = "wedding", name = "SOMEONE'S WEDDING", recipe = "Fragile cargo + Polaroid", voice = "EMPATHY", line = "They see the Polaroid on the dash and hold the case like a bouquet.", pay = 1.25f,
                when = (f, r) => f.pax.trait == "fragile" && Has(r, "photo") },
            new Rule { id = "thrilled", name = "THRILLED", recipe = "Thrill-seeker + RACER plate", voice = "REDLINE", line = "Racing plate and a thrill-seeker. They're banging on the roof. Go.", pay = 1.5f,
                when = (f, r) => f.pax.trait == "thrill" && PlateId == "racer" },
            new Rule { id = "oldFashioned", name = "OLD-FASHIONED SERVICE", recipe = "Big tipper + TAXI MEDALLION plate", voice = "CHARM", line = "A real medallion. They tip like it's 1998.", pay = 1.3f,
                when = (f, r) => f.pax.trait == "tipper" && PlateId == "medallion" },
            new Rule { id = "barTab", name = "BAR TAB", recipe = "Bar-hopper + Envelope of Cash", voice = "LEDGER", line = "The envelope pays for every round. The envelope is very popular. Heat +0.5.", pay = 1.3f,
                when = (f, r) => f.pax.trait == "hopper" && Has(r, "cash"), onBoard = (f, r) => r.heat.Add(.5f, "chem") },
            new Rule { id = "codeThree", name = "CODE THREE", recipe = "Rescue + AMBULANCE plate", voice = "SIGNAL", line = "Siren on. For once the whole city pulls over for us.", pay = 1.5f,
                when = (f, r) => f.pax.trait == "rescue" && PlateId == "ambulance" },
            new Rule { id = "shortcuts", name = "SHORTCUTS", recipe = "Late + Hand-Drawn Map", voice = "ROUTE", line = "The map has a tram cut nobody's used since '61. Thirty percent more time on the clock.",
                when = (f, r) => f.pax.trait == "late" && Has(r, "map"), onBoard = (f, r) => { f.time *= 1.3f; f.tmax *= 1.3f; } },
            new Rule { id = "noNames", name = "NO NAMES", recipe = "VIP + BLANK plate", voice = "PLATES", line = "No plate, no names, no photographs. They like us already.", pay = 1.6f,
                when = (f, r) => f.pax.trait == "vip" && PlateId == "blank" },
            new Rule { id = "freshFaces", name = "FRESH FACES", recipe = "Getaway crew + Spare Plates", voice = "PLATES", line = "New plates on before they're through the door. The crew nods. Professionals. Heat -1.",
                when = (f, r) => f.pax.trait == "getaway" && Has(r, "plates"), onBoard = (f, r) => r.heat.heat = Mathf.Max(0, r.heat.heat - 1) },
            new Rule { id = "hotMoney", name = "HOT MONEY", recipe = "Wanted + Envelope of Cash", voice = "LEDGER", line = "Hot money and a hot passenger. Everything in this car is worth more and wanted more. Heat +1.", pay = 1.5f,
                when = (f, r) => f.pax.trait == "wanted" && Has(r, "cash"), onBoard = (f, r) => r.heat.Add(1, "chem") },
            new Rule { id = "regret", name = "REGRET", recipe = "Motion-sick + RACER plate", voice = "GRIP", line = "Racing plate, motion-sick passenger. This is going to be a long and expensive ride.", pay = .6f,
                when = (f, r) => f.pax.trait == "sick" && PlateId == "racer", onBoard = (f, r) => Shift.I?.Composure(-1, "REGRET") },
            new Rule { id = "bedtimeStory", name = "BEDTIME STORY", recipe = "Talker + a tired driver", voice = "EMPATHY", line = "You're both too tired to lie. They tell you the real story. It helps.",
                when = (f, r) => f.pax.trait == "talker" && Shift.I != null && Shift.I.fatigue > .6f, onBoard = (f, r) => Shift.I?.Composure(2, "BEDTIME STORY") },
            new Rule { id = "cellShare", name = "CELL SHARE", recipe = "Flyer + Black-Market Cell", voice = "FIXER", line = "Their bag has a charger that fits the black-market cell. Lift cells full.",
                when = (f, r) => f.pax.trait == "flyer" && Has(r, "battery"), onBoard = (f, r) => r.car.lift = 1 },
            new Rule { id = "stringer", name = "STRINGER", recipe = "Tail job + PRESS plate", voice = "PATTERN", line = "Press plate on a tail job. They hand you a notebook. Take notes.", pay = 1.5f,
                when = (f, r) => f.pax.trait == "tail" && PlateId == "press" },
            new Rule { id = "seventhSeat", name = "THE SEVENTH SEAT", recipe = "A passenger who isn't there + HEARSE or YOUR OWN plate", voice = "STATIC", line = "The seat stays warm after they leave. Something in you settles. Composure full.",
                when = (f, r) => false },
        };
        public static Rule ById(string id) => Rules.Find(r => r.id == id);

        /// <summary>Evaluate every rule for a passenger who just got in.</summary>
        public static void OnBoard(Fare f, Run run)
        {
            if (f == null || run == null || run.S == null) return;
            float delay = 1.4f;
            foreach (var rule in Rules)
            {
                bool hit; try { hit = rule.when(f, run); } catch { hit = false; }
                if (!hit) continue;
                f.chem.Add(rule.id); rule.onBoard?.Invoke(f, run);
                var rr = rule; bool fresh = Discover(rr.id, false);
                run.StartCoroutine(Shift.Later(delay, () =>
                {
                    if (fresh) Hud.I.Banner("NEW CHEMISTRY · " + rr.name, rr.recipe, "#2BB3A6", 4.2f); else Hud.I.Pop("CHEMISTRY", rr.name, "#2BB3A6");
                    Hud.I.Voice(rr.voice, rr.line, true);
                }));
                delay += 2.2f;
            }
        }

        public static bool Active(Fare f, string id) => f != null && f.chem.Contains(id);
        public static float PayMul(Fare f) { float k = 1; foreach (var id in f.chem) { var r = ById(id); if (r != null) k *= r.pay; } return k; }

        /// <summary>Record a rule in the Ledger (for good) and in tonight's log. True if it was new to the Ledger.</summary>
        public static bool Discover(string id, bool announce = true)
        {
            var rule = ById(id); if (rule == null) return false;
            if (Shift.I != null && !Shift.I.log.chemistry.Contains(rule.name)) Shift.I.log.chemistry.Add(rule.name);
            var led = Save.D.chemistry; if (led.Contains(id)) return false;
            led.Add(id); Save.Write();
            if (announce) { Hud.I.Banner("NEW CHEMISTRY · " + rule.name, rule.recipe, "#2BB3A6", 4.2f); Hud.I.Voice(rule.voice, rule.line, true); }
            return true;
        }
        public static int Known => Save.D.chemistry.Count;
    }
}
