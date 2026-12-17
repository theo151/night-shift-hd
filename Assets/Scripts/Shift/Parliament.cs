using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// THE DASH PARLIAMENT. Sixteen skills, and every one of them is a voice that lives in one of the cab's four
    /// instruments: ENGINE (the tachometer), NAV (the satnav), RADIO (the tuner) and SHADOW (the scanner). When a voice
    /// speaks, its instrument lights, so you can see who's talking. Voices bark while you drive, argue with each other,
    /// and make passive checks on every passenger (skill + 6 against a difficulty) that reveal what you'd otherwise miss.
    /// The old inner voices join the parliament: INSOMNIA is STATIC, the METER is LEDGER, NERVE keeps its seat and
    /// DOLORES, the cab, speaks through all four instruments at once.
    /// </summary>
    public static class Parliament
    {
        public class Voice { public string id, col, root, blurb; public int inst; }
        public static readonly string[] Instruments = { "ENGINE", "NAV", "RADIO", "SHADOW" };
        public static readonly List<Voice> All = new()
        {
            V("TORQUE", "#ff7a45", 0, "NERVE", "Power, ramming, intimidation."),
            V("GRIP", "#6fd6c5", 0, "STREET", "Precision. Smoothness. The passenger's coffee."),
            V("REDLINE", "#ff3b5c", 0, "NERVE", "Risk appetite. It tempts you."),
            V("COOLANT", "#7fb8ff", 0, "TECH", "Keeps the car cool. Keeps you cooler."),
            V("ROUTE", "#F2A65A", 1, "STREET", "Map memory, shortcuts, light timing. Smug."),
            V("PATTERN", "#c6b5df", 1, "STREET", "Noticing. Deduction. Anomalies."),
            V("LEDGER", "#ffd36a", 1, "CHARM", "Money, deals, tips. Counts everything."),
            V("RECALL", "#9fe0ff", 1, "TECH", "The car's memories. Sometimes not yours."),
            V("CHARM", "#ff8ab0", 2, "CHARM", "Small talk, persuasion. A late-night DJ."),
            V("EMPATHY", "#ffb3a1", 2, "CHARM", "Reading people. Calming them."),
            V("NERVE", "#ff2a6d", 2, "NERVE", "Bluffing. Composure under pressure."),
            V("STATIC", "#9b7bff", 2, "TECH", "The city's subconscious, whispering between stations."),
            V("GHOST", "#8a9aff", 3, "STREET", "Lights off. Line of sight. Gone."),
            V("SIGNAL", "#4af0ff", 3, "TECH", "Hacking lights, scanners, comms."),
            V("FIXER", "#b9dcc4", 3, "TECH", "Improvised repairs. Tape, faith, a hammer."),
            V("PLATES", "#FFC857", 3, "CHARM", "Disguise, forgery, Warden protocol."),
        };
        static Voice V(string id, string col, int inst, string root, string blurb) => new() { id = id, col = col, inst = inst, root = root, blurb = blurb };
        static readonly Dictionary<string, string> Legacy = new() { ["INSOMNIA"] = "STATIC", ["METER"] = "LEDGER" };
        public static Voice Get(string id) { if (id == null) return null; if (Legacy.TryGetValue(id, out var m)) id = m; return All.Find(v => v.id == id); }
        public static bool IsVoice(string who) => Get(who) != null;
        public static string DisplayName(string who) { var v = Get(who); return v != null ? v.id : D.CastName(who); }
        public static string DisplayCol(string who) { var v = Get(who); return v != null ? v.col : D.CastCol(who); }
        /// <summary>The instrument a speaker lives in: 0..3, -2 for the cab itself (all four), -1 for anyone else.</summary>
        public static int Instrument(string who) { if (who == "DOLORES" || who == "dolores") return -2; var v = Get(who); return v?.inst ?? -1; }
        public static string ForSkill(string skill) => skill switch { "CHARM" => "CHARM", "TECH" => "SIGNAL", "NERVE" => "NERVE", "STREET" => "ROUTE", _ => skill };

        /// <summary>A voice's level: its root skill (crew, mods, wares, plate, composure) plus its own plate and fatigue modifiers.</summary>
        public static int Level(string id)
        {
            var v = Get(id); var R = Run.I; if (v == null || R == null || R.S == null) return 0;
            int k = R.S.Skill(v.root); var sh = Shift.I;
            if (sh != null)
            {
                if (sh.plate?.id == "hearse" && v.id == "STATIC") k += 2;
                if (sh.plate?.id == "press" && v.id == "PATTERN") k += 2;
                if (sh.plate?.id == "learner" && v.id == "TORQUE") k -= 2;
                if (v.id == "STATIC") k += Mathf.FloorToInt(sh.fatigue * 3);
            }
            return k;
        }

        // ------------------------------------------------------------------ barks: one or two lines; '&&' is an argument
        static readonly Dictionary<string, string[]> Lines = new()
        {
            ["start"] = new[] {
                "ROUTE|Every street in this district runs north eventually. Most of them run north badly.",
                "LEDGER|Quota's on the dash. I've already spent it in my head.",
                "GRIP|Feather it out of the bay. The road is wet, and so are we.",
                "STATIC|The rain is saying something. It's saying it very slowly.",
                "TORQUE|Five hours and a full tank of bad ideas. Let's go.&&COOLANT|Let's go at a sensible speed." },
            ["darkHours"] = new[] {
                "STATIC|Listen. Halcyon's asleep. You can hear the whole city breathe out.",
                "ROUTE|Signals are blinking amber. Every junction is a negotiation now.",
                "PATTERN|The self-driving cars are pulling into their bays like a tide going out. Nobody's watching.",
                "RECALL|Midnight. You've done this before. You haven't. The car has." },
            ["lastCall"] = new[] {
                "COOLANT|Half an hour to the reboot. Breathe through the nose.",
                "REDLINE|Thirty minutes. Do you know what we could do with thirty minutes?&&COOLANT|Survive them.",
                "STATIC|The sky's changing colour at the edges. It never does that." },
            ["nearMiss"] = new[] {
                "REDLINE|Closer. Do that again, closer.",
                "GRIP|That was a coat of paint. We are made of coats of paint.",
                "TORQUE|They flinched. Good.",
                "COOLANT|Your pulse just did the thing. Let's not make it do the thing again.",
                "REDLINE|Feel that? That was being alive.&&COOLANT|That was a wing mirror nearly coming off." },
            ["drift"] = new[] {
                "GRIP|Let the back go. Catch it. There.",
                "TORQUE|Throw it in harder. The tyres can take it. Probably.",
                "GRIP|Smooth. Like setting down a full cup of coffee, sideways." },
            ["bigDrift"] = new[] {
                "GRIP|Perfect slip angle. Somebody should have filmed that.",
                "REDLINE|THAT. That is why we don't let the car drive itself.",
                "RECALL|The car's done that exact drift before. This exact corner. Years ago." },
            ["air"] = new[] {
                "REDLINE|Wheels off the ground is the only honest feeling in this city.",
                "FIXER|I'm going to have to look at the suspension. For a long time.",
                "GRIP|Land it flat. Flat. FLAT." },
            ["crash"] = new[] {
                "FIXER|That's a dent. I can knock that out by hand. Later. With a hammer.",
                "COOLANT|Okay. Nobody's hurt. The bumper is hurt.",
                "TORQUE|It moved first.&&GRIP|It was parked.",
                "LEDGER|That's a repair bill. I'm writing it down. I write everything down." },
            ["lowHull"] = new[] {
                "FIXER|The chassis is making a noise I'd describe as philosophical.",
                "COOLANT|Ease off. One more good hit and we're walking home.",
                "RECALL|The last driver kept going at this point. The last driver isn't here." },
            ["liftOn"] = new[] {
                "ROUTE|Sky lanes. Roof level is quicker. Spire level is quicker and louder.",
                "REDLINE|Up. Everything is better up.",
                "SIGNAL|Altimeter's live. Stay under sixty-two metres or the skywatch wakes up in its sleep." },
            ["high"] = new[] {
                "SIGNAL|Restricted air. The skywatch dreams about cabs like us.",
                "GHOST|Up here we're the only light that moves. Get down." },
            ["heat"] = new[] {
                "GHOST|They've seen us. Break the line. Bridges, awnings, steam.",
                "SIGNAL|Drone chatter on the scanner. They talk about you like weather.",
                "NERVE|Don't speed up. Guilty people speed up.&&REDLINE|Guilty people get caught. Fast people get home.",
                "PLATES|If we need a new face, we need it before they get a good look at this one." },
            ["unseen"] = new[] {
                "GHOST|Hold still. Let the searchlights slide off us.",
                "STATIC|They're looking straight at us and they can't see us." },
            ["lost"] = new[] {
                "GHOST|Gone. They're circling where we used to be.",
                "SIGNAL|Scanner's quiet. Either we lost them or they're being polite." },
            ["droneKill"] = new[] {
                "TORQUE|It came down like a dropped tray.",
                "LEDGER|Bounty logged. Halcyon pays for its own mistakes, eventually.",
                "COOLANT|Nobody saw that. Let's keep it that way." },
            ["emp"] = new[] {
                "FIXER|EMP. Everything's back on except my confidence.",
                "SIGNAL|Pulse hit. The dash went to sleep and woke up angry." },
            ["pickup"] = new[] {
                "EMPATHY|Look at their hands. They've been holding on to something all night.",
                "CHARM|Smile with your eyes. They can see you in the mirror.",
                "LEDGER|Good shoes. Good shoes tip.&&EMPATHY|Good shoes also run out on fares.",
                "PATTERN|Rain on the left shoulder only. They've been standing by a wall. A long time." },
            ["quota"] = new[] {
                "LEDGER|Quota. That's the rent. Everything after this is ours.",
                "ROUTE|The bridge north is open. Take the long way if you're greedy." },
            ["quiet"] = new[] {
                "STATIC|There's a station between the stations. It only plays at night. It only plays for us.",
                "RECALL|You turned left here once. You've never been here.",
                "PATTERN|Third time we've passed that window. Same woman, same kettle, same three a.m.",
                "COOLANT|Shoulders down. Unclench the jaw. You're allowed to enjoy the rain.",
                "ROUTE|If Halcyon ever finds out how many shortcuts there are, it'll ban them.",
                "EMPATHY|Somewhere someone is waiting for a cab and pretending they're not.",
                "STATIC|Who's driving?&&RECALL|...We are. Aren't we?" },
            ["dawnSoon"] = new[] {
                "ROUTE|Gates close soon. North bridge. Now.",
                "LEDGER|The clock is eating the quota. Faster fares or no fares.",
                "COOLANT|We have time. We have slightly less time than that." },
            ["oneMore"] = new[] {
                "LEDGER|Triple. He said triple. I heard it.&&COOLANT|I heard the Dawn Wave clearing its throat.",
                "REDLINE|One more. It's always one more. That's what makes it good.",
                "EMPATHY|He's holding a ring box like it's a live grenade. Take him." },
            ["oneMoreYes"] = new[] {
                "ROUTE|The border's far. I know a fast way. The fast way is illegal.",
                "COOLANT|Okay. Every second counts now, and I'm counting them." },
            ["composureLow"] = new[] {
                "COOLANT|Your hands are shaking. Two more bad minutes and I can't promise anything.",
                "NERVE|Breathe. They can smell it on you.",
                "STATIC|The edges of the windscreen are doing something. Don't look at the edges." },
            ["loseIt"] = new[] { "COOLANT|No. No, no, no. Pull over. Pull—" },
            ["perfect"] = new[] {
                "GRIP|Five stars. Not a drop spilled.",
                "LEDGER|Perfect ride. I'd like to frame this receipt.",
                "EMPATHY|They'll remember this ride. Most people don't remember any of them." },
            ["fatigue"] = new[] {
                "STATIC|Your eyelids weigh more than the car.",
                "COOLANT|Fatigue's getting in. Window down. Cold air. Talk to me.",
                "PATTERN|That sign said the same thing twice. It's never said anything twice." },
            ["redlight"] = new[] {
                "NERVE|Everything just went red. Breathe. Pick your moves.",
                "PATTERN|Count the threats. Then count our answers. We have more answers." },
            ["redlightClean"] = new[] {
                "NERVE|Clean. Not a scratch on us, not a mark on the record.",
                "LEDGER|That cost us nothing. My favourite price." },
            ["chemistry"] = new[] {
                "PATTERN|Something just happened in the back seat. Write it down.",
                "RECALL|The car's seen this combination before. It liked it." },
        };

        public static bool Has(string kind) => Lines.ContainsKey(kind);

        /// <summary>Speak one bark of this kind (an argument plays as two lines).</summary>
        public static void Say(string kind, float prob = 1)
        {
            if (Hud.I == null || !Lines.TryGetValue(kind, out var pool) || pool.Length == 0 || Random.value > prob) return;
            foreach (var part in pool[Random.Range(0, pool.Length)].Split(new[] { "&&" }, System.StringSplitOptions.None))
            {
                var bar = part.IndexOf('|'); if (bar < 0) continue;
                Hud.I.Voice(part.Substring(0, bar), part.Substring(bar + 1));
            }
        }

        // ------------------------------------------------------------------ passive checks on every passenger
        static readonly Dictionary<string, string[]> PassiveLines = new()
        {
            ["late"] = new[] { "PATTERN|10|Their watch is set eight minutes fast. They lie to themselves to be on time.", "ROUTE|8|Canal road, then the tram cut. We make it if nobody brakes. Nobody being us." },
            ["sick"] = new[] { "EMPATHY|10|Pale around the mouth. Smooth lines, no kerbs, no heroics.", "GRIP|8|Brake like there's a cake on the back seat. There basically is." },
            ["thrill"] = new[] { "REDLINE|6|Oh, they want it. They want it like we want it.", "PATTERN|12|Hospital wristband under the sleeve. Today, apparently, they got good news." },
            ["fragile"] = new[] { "GRIP|10|Whatever's in the case, it ticks when we turn left.", "FIXER|12|Glass. Old glass. The kind they don't make, because nobody can." },
            ["wanted"] = new[] { "GHOST|10|They sat in the middle seat. Neither mirror can see them. Neither can the cameras.", "PLATES|12|Fresh Warden tag stitched into the collar. Someone's already looking." },
            ["tipper"] = new[] { "LEDGER|8|Platinum card, no wallet. Someone who's never seen a bill.", "CHARM|12|They laugh before the joke's over. Laugh with them." },
            ["talker"] = new[] { "EMPATHY|8|Not lonely. Rehearsing a conversation they have to have tomorrow.", "CHARM|10|Let them talk. Say 'really?' at the right moments. That's ninety percent of the job." },
            ["flyer"] = new[] { "ROUTE|8|The pad's up on the roofline. Lift early, before the wind changes its mind.", "SIGNAL|12|Their phone just synced with our altimeter. Who does that?" },
            ["hopper"] = new[] { "LEDGER|10|Every stop's a separate meter. I've already done the maths.", "EMPATHY|12|They're not celebrating. They're avoiding going home." },
            ["tail"] = new[] { "PATTERN|10|They know the car we're following. They know the driver's laugh.", "GHOST|8|Three cars back. Different lane. Never in their mirror." },
            ["rescue"] = new[] { "COOLANT|8|Stay calm for them. Panic is contagious and the cab is small.", "FIXER|12|Burn on the forearm, old dressing. I could do better at the next red light." },
            ["vip"] = new[] { "PLATES|10|Diplomatic cufflinks. Real ones. Nobody stops a car carrying those.", "LEDGER|8|Clean ride, triple pay. Every scratch costs us a holiday." },
            ["getaway"] = new[] { "NERVE|10|Their hands are steady. That's worse than shaking.", "GHOST|12|Cordite and new trainers. Stay off the main roads." },
            ["story"] = new[] { "RECALL|12|You know this voice. You've never heard it before.", "PATTERN|9|Everyone tonight has been waiting for this one. Including us." },
            ["plain"] = new[] { "PATTERN|10|They checked the back window twice before they sat down.", "EMPATHY|9|Long shift. Longer than ours." },
            ["phantom"] = new[] { "STATIC|8|The seat didn't dip when they got in.", "PATTERN|12|No reflection in the side window. Probably the angle. Probably." },
        };

        /// <summary>Run the passive checks for a passenger who just got in; successes speak, failures stay silent.</summary>
        public static void Passives(Fare f)
        {
            var key = f.pax.phantom ? "phantom" : f.story != null ? "story" : PassiveLines.ContainsKey(f.pax.trait ?? "") ? f.pax.trait : "plain";
            int spoken = 0;
            foreach (var entry in PassiveLines[key])
            {
                var p = entry.Split('|'); int diff = int.Parse(p[1]); int lvl = Level(p[0]);
                if (lvl + 6 < diff) continue;
                Hud.I.Voice(p[0], $"<color=#8fa3a0>[{D.DiffName(diff)} · SUCCESS]</color>  {p[2]}");
                if (++spoken >= 2) break;
            }
        }
    }
}
