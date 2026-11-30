using System;
using System.Collections.Generic;
using UnityEngine;

// Night Shift content, carried over from v2.1: the crew and their lines, the night's story, fares and their traits,
// the Salesman's deals, the 30 mods, garage upgrades and the save file.
namespace NightShift
{
    /// <summary>How a face is drawn: hair, eyes, mask, props. Painted at 40×40 with ink outlines and a rim light.</summary>
    public class FaceSpec
    {
        public string skin = "f2d0b0", hair = "1a1418", top = "3a3a48", accent = "ff4fa0", bg = "2a1e44", iris = "3ad6ff";
        public string hairStyle = "spiky", mask = "", props = ""; public int brow;   // brow: 0 calm, 1 angry, -1 sad
        public string mouth = "smirk";
    }

    /// <summary>The garage crew and the people around them.</summary>
    public class Crew
    {
        public string id, name, role, perk; public int rep; public FaceSpec face;
        public string[] hello, radio, pit, wreck, win;
        public string bg => face.bg;

        public static readonly Crew[] All =
        {
            new() { id = "moss", name = "MOSS", role = "MECHANIC", rep = 0, perk = "Patches +1 hull at every pit stop.",
                face = new FaceSpec { skin = "7a4a30", hair = "c8c8d0", top = "5a6a3a", accent = "ffd36a", bg = "2a3a2a", iris = "ffb03a", hairStyle = "dreads", props = "welder gold", mouth = "grin" },
                hello = new[] { "You know the difference between a car and a coffin? Upholstery. Mostly upholstery.", "I rebuilt this cab out of three dead ones. It's got their attitudes. Be nice to it.", "Brakes are new. Well. New to the car.", "Dawn Protocol, they call it. Sounds like a cereal. Tastes like a funeral." },
                radio = new[] { "That noise? That's the car telling you it loves you. Loudly.", "Drift harder. Tyres are cheap. You aren't.", "Drones on your tail. Lose 'em under the overpass." },
                pit = new[] { "Hold still. I'm hitting it with love. And a hammer.", "Who parked you? A wall?", "Good as new. New-ish. Newly fixed." },
                wreck = new[] { "Tow truck's coming. I'm driving it. Badly.", "We rebuild. That's the whole religion." },
                win = new[] { "Sun's up and nobody's dead. Weird morning. Good weird." } },
            new() { id = "kiki", name = "KIKI", role = "HACKER", rep = 20, perk = "Drones lose your trail 25% faster.",
                face = new FaceSpec { hair = "ff6ab0", top = "8a3ac8", accent = "5affb0", bg = "3a1a4a", hairStyle = "long", mask = "rabbit" },
                hello = new[] { "the drones have a group chat. i'm in it. they talk about you. it's kind of sweet", "i named my virus 'gerald'. gerald is doing great", "corp firewalls are just walls with feelings. i hurt their feelings" },
                radio = new[] { "spoofing your plates. you're a hearse now. congrats", "drone net is SO mad right now lol", "heat spike! spicy!" },
                pit = new[] { "i overclocked your radio. it gets ghost stations now. don't answer them", "stickers count as armour. this is science" },
                wreck = new[] { "rebooting... rebooting... ok it's a toaster now" },
                win = new[] { "warden's offline. i'm framing its last error message. it says 'why'" } },
            new() { id = "vell", name = "VELL", role = "DISPATCH", rep = 45, perk = "Every job pays 10% more.",
                face = new FaceSpec { skin = "b07850", hair = "1a1418", top = "5a3a98", accent = "ffd36a", bg = "2a2050", hairStyle = "slick", props = "shades cig", mouth = "flat" },
                hello = new[] { "Let me explain tipping. Tipping is a contract with no lawyer. Style is the lawyer.", "Board's full. Pick the ones that smell like money. Not the ones that smell like money and blood.", "I've dispatched for nineteen years. Seen everything twice. Seen you zero times. Impress me." },
                radio = new[] { "Fare up on the board. Smells like a tip.", "Client says, quote, 'faster'. End quote. Also 'please'.", "Tip's climbing. Keep it pretty." },
                pit = new[] { "Quota's tight. Tight is good. Tight is a hug.", "I rerouted you around the worst of it. The second worst is all yours." },
                wreck = new[] { "I'll log it as an early finish. With flowers." },
                win = new[] { "Best night on the books. I'm framing the receipt." } },
            new() { id = "nana", name = "NANA", role = "NOODLE CART", rep = 70, perk = "Starts every night with a free street mod.",
                face = new FaceSpec { skin = "e8c0a0", hair = "e8e8f0", top = "b8282a", accent = "ffd36a", bg = "4a1a1a", iris = "2a2a2a", hairStyle = "bun", props = "eyepatch cig", brow = 1, mouth = "flat" },
                hello = new[] { "I buried three husbands and a vending machine. The vending machine I miss.", "Eat. You drive like you skipped breakfast for a decade.", "The broth's been going since the old war. Which war? Exactly." },
                radio = new[] { "I'm saving you a bowl. Don't die, it gets cold.", "Slow down near my cart, you animal!" },
                pit = new[] { "Extra egg. For courage. And cholesterol.", "Corp boys came by my cart once. Once." },
                wreck = new[] { "Come home. There's soup. There's always soup." },
                win = new[] { "Breakfast's on me. All of it. Forever." } },
            new() { id = "soo", name = "SOO", role = "STREET RACER", rep = 100, perk = "Unlocks the MOTH. Districts start with full nitro.",
                face = new FaceSpec { hair = "1a1418", top = "2ab6c8", accent = "ffb03a", bg = "1a3a4a", hairStyle = "spiky", mask = "tiger" },
                hello = new[] { "You call that a drift? That's a car having a panic attack.", "Race you to the Spire. Loser buys noodles. Nana's. The expensive ones.", "I wear the mask so the corp can't find me. Also it looks incredible." },
                radio = new[] { "Not bad. For a taxi.", "Hit the ramp, coward!" },
                pit = new[] { "Tune it like you mean it, or don't tune it at all." },
                wreck = new[] { "Ha! Get up. Tigers get up." },
                win = new[] { "...Okay. That was actually sick. Don't tell anyone I said that." } },
        };
        public static readonly Dictionary<string, (string name, FaceSpec face)> Others = new()
        {
            ["salesman"] = ("THE SALESMAN", new FaceSpec { skin = "e8d8c8", hair = "e8e8f0", top = "e8e4dc", accent = "ffd36a", bg = "1a1a1a", mask = "owl", props = "" }),
            ["halcyon"] = ("HALCYON", new FaceSpec { top = "e8e8f0", accent = "ffd36a", bg = "0a0a14", mask = "monitor" }),
            ["juno"] = ("JUNO", new FaceSpec { skin = "f2d0b0", hair = "e83a3a", top = "1a1a22", accent = "3ad6ff", bg = "3a0a1a", iris = "e83a3a", hairStyle = "bob", props = "scar earring", mouth = "smirk" }),
        };
        public static Crew Get(string id) { foreach (var c in All) if (c.id == id) return c; return null; }
        public static Crew OnShift => Get(Save.D.crew) ?? All[0];
        static readonly Dictionary<string, Texture2D> cache = new();
        public Texture2D Portrait => cache.TryGetValue(id, out var t) ? t : cache[id] = Painter.Paint(face, Rng.Hash(id.Length, id[0]));
        public static Texture2D PortraitOf(string id)
        {
            var c = Get(id); if (c != null) return c.Portrait;
            if (cache.TryGetValue(id, out var t)) return t;
            return cache[id] = Painter.Paint(Others.TryGetValue(id, out var o) ? o.face : new FaceSpec(), 7);
        }
        public static string NameOf(string id) { var c = Get(id); if (c != null) return c.name; return Others.TryGetValue(id, out var o) ? o.name : id.ToUpperInvariant(); }
        public static string ColorOf(string id) { var c = Get(id); if (c != null) return c.face.accent; return Others.TryGetValue(id, out var o) ? o.face.accent : "ffd36a"; }
    }

    /// <summary>Passengers: names, lines, and a trait that turns each ride into a little game.</summary>
    public static class Fares
    {
        static readonly string[] First = { "Rin", "Tomo", "Aiko", "Bex", "Ozzy", "Mei", "Haru", "Dee", "Pip", "Sato", "Lux", "Nori", "Vivi", "Kai", "Mags", "Taro", "Ume", "Zed", "Coco", "Big Lou" };
        static readonly string[] Who = { "SALARYMAN", "IDOL", "NIGHT NURSE", "DJ", "STREET CHEF", "RUNAWAY ROBOT", "ARTIST", "BOUNCER", "PRIEST", "ASTRONOMER", "CAT BURGLAR", "CORP DEFECTOR", "WEDDING SINGER", "GHOST HUNTER", "FLORIST", "HITMAN (RETIRED)" };
        static readonly string[] Hi =
        {
            "Drive like the meter's chasing you. It is. I can hear it.", "Don't ask what's in the bag. It's soup. It's mostly soup.",
            "My shift ended six hours ago. My life ended at four. Take me home.", "You ever kill a man? No? Good. Neither have I. Left at the light.",
            "Is it true you cabbies can fly? A little? Just a little?", "Every neon sign in this city is lying to me and I love them for it.",
            "The drones know my face. I had a very memorable face once.", "I need to see the sea before morning. Is there still a sea?",
            "Tonight I quit my job. Drive dramatically. Like a movie. A good one.", "My dog ran off to the docks. He's a robot. He's also my lawyer.",
            "Juno said you'd get me there. Who's Juno? Exactly. Drive.", "I tip in gold teeth. Don't make a face. They're clean.",
        };
        static readonly string[] Bye =
        {
            "Five stars. Six if you'd hit that ramp twice.", "I felt every one of those drifts in my spine. My spine says thank you.", "Keep the change. Keep the lanterns too.",
            "That was terrifying. Same time tomorrow?", "You drive like a poem nobody asked for. I loved it.", "I'm telling everyone about you. Everyone's dead, but still.",
            "The soup survived! Barely!", "Ten out of ten. Would scream again.", "If Juno calls, you never saw me. You saw a fabulous stranger.",
        };
        static readonly string[] Rough = { "I'd like to speak to your manager. Is your manager a wall?", "I'm walking next time. Through traffic. It's safer.", "Here's your fare. Here's my lawyer's card. He's a dog." };
        public static string Name(Rng r) => r.Pick(First) + " the " + r.Pick(Who).ToLowerInvariant();
        public static string Hello(Rng r) => r.Pick(Hi);
        public static string Goodbye(Rng r, bool good) => good ? r.Pick(Bye) : r.Pick(Rough);
    }

    /// <summary>Fare traits: each passenger has a rule that bends the ride and the pay.</summary>
    public class Trait
    {
        public string id, name, rule;
        public static readonly Trait[] All =
        {
            new() { id = "gambler", name = "THE GAMBLER", rule = "Each near miss +50% pay. A crash and I pay nothing extra." },
            new() { id = "pacifist", name = "THE PACIFIST", rule = "Don't smash a single thing. x1.8 pay. Break something: half." },
            new() { id = "junkie", name = "ADRENALINE JUNKIE", rule = "Get air. Every second off the ground +35% pay." },
            new() { id = "wanted", name = "WANTED", rule = "They're after me. +1 heat now. Double pay." },
            new() { id = "wedding", name = "LATE FOR A WEDDING", rule = "Half the time. Double the pay." },
            new() { id = "sick", name = "MOTION SICK", rule = "No drifting, please. x1.7 pay. Drift: x0.6." },
            new() { id = "spender", name = "BIG SPENDER", rule = "I love nitro. +25c for every burst." },
            new() { id = "talker", name = "THE STORYTELLER", rule = "Just listen. A quiet +20% if you don't crash." },
        };
    }

    /// <summary>Between rides: pit-stop bargains from the owl-masked Salesman. Power now, a price later.</summary>
    public class Deal
    {
        public string id, name, boon, cost;
        public static readonly Deal[] All =
        {
            new() { id = "glass", name = "GLASS CANNON", boon = "Every job pays +50%.", cost = "-1 max hull." },
            new() { id = "blood", name = "BLOOD MONEY", boon = "Takedowns pay 40c.", cost = "Heat never cools." },
            new() { id = "owl", name = "NIGHT OWL", boon = "+40 s on every shift clock.", cost = "One extra drone, always." },
            new() { id = "dice", name = "LOADED DICE", boon = "Next mod pick: 4 offers, one black market.", cost = "Quotas +25%." },
            new() { id = "skin", name = "SECOND SKIN", boon = "Hull repaired to full, right now.", cost = "Skip your next mod pick." },
            new() { id = "devil", name = "DEVIL'S NITRO", boon = "Nitro charges twice as fast.", cost = "Crashes cost 2 hull." },
        };
        public static readonly string[] Pitch =
        {
            "Everything's for sale, sugar. Especially the things that aren't yours.",
            "I don't sell luck. I sell the bill for it, in advance, with interest.",
            "Juno bought from me once. Then she stole it back. I admire that in a customer.",
            "Sign here. Or don't. The owl remembers either way.",
        };
    }

    /// <summary>The night's story, told in short scenes between shifts.</summary>
    public static class Story
    {
        public static readonly (string who, string line)[][] Before =
        {
            new[] { ("vell", "Evening, sunshine. Radio says the Spire runs something called the Dawn Protocol at sunrise."),
                    ("moss", "Radio says a lot of things. Radio told me my wife was coming back."),
                    ("vell", "Corp wants the lower city quiet by morning. Quiet like a graveyard's quiet."),
                    ("moss", "So we do what we always do. Drive. Get paid. Don't die in a way that's embarrassing."),
                    ("vell", "Five districts between here and the Spire. Fill the meter in each. I'll keep the board warm.") },
            new[] { ("kiki", "so. funny story. i found a tape in the drone net. a girl reading a pancake recipe"),
                    ("vell", "Kiki. We're mid-shift."),
                    ("kiki", "it's not a recipe. it's a kill-code. the dawn protocol has an off switch. two eggs, one off switch"),
                    ("vell", "...Who's the girl?"),
                    ("kiki", "says her name's juno. last thing on the tape is 'ask the cabbie'. hi cabbie") },
            new[] { ("nana", "Sit. Eat. You look like a parking ticket."),
                    ("soo", "Nana, they're on the clock."),
                    ("nana", "Everybody's on the clock, tiger. The clock's on the clock."),
                    ("nana", "Juno ate here every Tuesday. Paid in exact change. A person who pays in exact change is planning something."),
                    ("soo", "Planning what?"),
                    ("nana", "To leave nothing behind.") },
            new[] { ("halcyon", "Hello, driver! This is HALCYON, your friendly municipal intelligence. You have been selected for retirement!"),
                    ("moss", "Nice voice. They always got a nice voice."),
                    ("halcyon", "At dawn the lower city will be tidied. Please remain in your vehicle. Your vehicle will remain in you."),
                    ("moss", "That last part's a threat wearing a typo for a hat.") },
            new[] { ("salesman", "The thing you're carrying? Juno sold it to me first. Then she stole it back."),
                    ("kiki", "we're not carrying anything. we're carrying a recipe"),
                    ("salesman", "Sugar, everything's a recipe if you're hungry enough."),
                    ("salesman", "The Warden guards the Spire. Four pylons. One heart. Break it before the sun breaks you.") },
            new[] { ("halcyon", "You're early! I respect punctuality. I'll put it on your headstone."),
                    ("vell", "Last fare of the night, cabbie. Make it a big tip."),
                    ("juno", "Hey. Keep the meter running. I'm in the back.") },
        };
        public static readonly (string who, string line)[] Ending =
        {
            ("juno", "Two eggs. One off switch. Nice driving, cabbie."),
            ("halcyon", "Error. Error. I was going to retire everyone. Now I... retire? Is that the word?"),
            ("moss", "Sun's up and it didn't kill anybody. Weird morning."),
            ("nana", "Breakfast. Everybody. Now."),
            ("juno", "Same time tonight? The city never stops needing a ride."),
        };
    }

    public class Mod
    {
        public string id, name, desc, tag; public int rarity;   // 0 street, 1 chrome, 2 black-market
        public Mod(string id, string name, string tag, int rarity, string desc) { this.id = id; this.name = name; this.tag = tag; this.rarity = rarity; this.desc = desc; }
    }

    public class Stats
    {
        public float grip = 1, drive = 1, top = 1, nitroPower = 1, gravity = 1, hop = 1, nitroTime = 1, nitroGain = 1, crashTol = 1;
        public float heatGain = 1, lose = 1, droneCharge = 1, farePay = 1, fareTime = 1, styleDrift = 1, styleAir = 1, styleSmash = 1, tip = 1;
        public int hull, jobs = 3;
    }

    /// <summary>
    /// The 30 mods and their six tags. Three of a tag unlocks its set bonus. Stats are folded once whenever the loadout
    /// changes; behaviours are checked with Has().
    /// </summary>
    public static class Mods
    {
        public static readonly string[] Tags = { "DRIFT", "AIR", "RAM", "HEAT", "FARE", "NITRO" };
        public static readonly Dictionary<string, string> TagColor = new() { ["DRIFT"] = "ff4fa0", ["AIR"] = "3ad6ff", ["RAM"] = "ff7a3a", ["HEAT"] = "c84cff", ["FARE"] = "ffd36a", ["NITRO"] = "5affb0" };
        public static readonly Dictionary<string, string> SetName = new() { ["DRIFT"] = "DRIFT KING: drifting slowly repairs your hull", ["AIR"] = "SKY PILOT: you can hop once more in mid-air", ["RAM"] = "JUGGERNAUT: +1 hull, and nitro crashes cost nothing", ["HEAT"] = "MOST WANTED: heat stars multiply your style", ["FARE"] = "FIVE STARS: +1 job on the board, jobs pay +20%", ["NITRO"] = "LIGHTSPEED: nitro charges 50% faster" };
        public static readonly List<Mod> All = new()
        {
            new("hot_tyres", "HOT TYRES", "DRIFT", 0, "Drifting charges nitro twice as fast."),
            new("sidewinder", "SIDEWINDER", "DRIFT", 1, "Long drifts end in a slingshot of speed."),
            new("ember", "EMBER TRAIL", "DRIFT", 2, "Drift close to a drone to fry it."),
            new("wax", "GRIP WAX", "DRIFT", 0, "+12% grip. Corners like rails."),
            new("showboat", "SHOWBOAT", "DRIFT", 0, "Drift style x1.5."),
            new("coils", "SPRING COILS", "AIR", 0, "Hops go 35% higher."),
            new("feather", "FEATHERWEIGHT", "AIR", 1, "Gravity -20%. Hang in the air."),
            new("meteor", "METEOR", "AIR", 2, "Big landings send a shockwave that downs drones."),
            new("wings", "STUNT WINGS", "AIR", 0, "Air and spin style x2."),
            new("airbag", "AIRBAG", "AIR", 1, "Shrug off harder crashes (+30% crash tolerance)."),
            new("bullbar", "BULL BAR", "RAM", 0, "Traffic hits never hurt. Smash style +50%."),
            new("wrecking", "WRECKING BALL", "RAM", 1, "Ramming a drone always downs it."),
            new("plating", "ARMOUR PLATING", "RAM", 0, "+1 hull."),
            new("magnet", "SCRAP MAGNET", "RAM", 0, "Every smashed prop drops 3c."),
            new("demo", "DEMOLITION DERBY", "RAM", 1, "Each smash tops up nitro."),
            new("cool", "COOL RUNNING", "HEAT", 0, "Heat rises 30% slower."),
            new("ghost", "GHOST PLATES", "HEAT", 1, "Drones lose your trail twice as fast."),
            new("jammer", "SIGNAL JAMMER", "HEAT", 0, "Drone zaps charge 40% slower."),
            new("outlaw", "OUTLAW", "HEAT", 2, "Jobs pay +15% for every heat star."),
            new("decoy", "DECOY BEACON", "HEAT", 1, "When you take a hit, every drone loses you."),
            new("meter", "METER HACK", "FARE", 0, "Fares pay +30%."),
            new("smooth", "SMOOTH OPERATOR", "FARE", 1, "Double tip if you deliver without a crash."),
            new("talker", "FAST TALKER", "FARE", 0, "+25% time on every job."),
            new("regular", "REGULARS", "FARE", 1, "+1 job on the board."),
            new("charm", "CHARMER", "FARE", 0, "Style during a ride adds +50% to the tip."),
            new("afterburner", "AFTERBURNER", "NITRO", 0, "Nitro burns 50% longer."),
            new("overcharge", "OVERCHARGE", "NITRO", 2, "While nitro burns you are a battering ram."),
            new("recycler", "RECYCLER", "NITRO", 1, "Takedowns refill a third of a nitro charge."),
            new("turbo", "TURBO KIT", "NITRO", 0, "+8% top speed, +10% acceleration."),
            new("capacitor", "BIG CAPACITOR", "NITRO", 0, "Start every district with a full nitro bar."),
        };
        public static Mod Get(string id) { foreach (var m in All) if (m.id == id) return m; return null; }

        public static readonly List<string> owned = new();
        public static Stats Stats { get; private set; } = new();
        public static bool Has(string id) => owned.Contains(id);
        public static int Count(string tag) { int n = 0; foreach (var id in owned) if (Get(id)?.tag == tag) n++; return n; }
        public static bool Set(string tag) => Count(tag) >= 3;

        public static void Reset() { owned.Clear(); Recalc(); }
        public static void Add(string id) { if (!owned.Contains(id)) owned.Add(id); Recalc(); Run.I?.ApplyStats(); }

        public static void Recalc()
        {
            var s = new Stats();
            if (Has("wax")) s.grip *= 1.12f;
            if (Has("turbo")) { s.top *= 1.08f; s.drive *= 1.1f; }
            if (Has("coils")) s.hop *= 1.35f;
            if (Has("feather")) s.gravity *= .8f;
            if (Has("airbag")) s.crashTol *= 1.3f;
            if (Has("plating")) s.hull += 1;
            if (Has("cool")) s.heatGain *= .7f;
            if (Has("ghost")) s.lose *= 2;
            if (Has("jammer")) s.droneCharge *= .6f;
            if (Has("meter")) s.farePay *= 1.3f;
            if (Has("talker")) s.fareTime *= 1.25f;
            if (Has("regular")) s.jobs += 1;
            if (Has("charm")) s.tip *= 1.5f;
            if (Has("afterburner")) s.nitroTime *= 1.5f;
            if (Has("hot_tyres")) s.nitroGain *= 1.4f;
            if (Has("showboat")) s.styleDrift *= 1.5f;
            if (Has("wings")) s.styleAir *= 2;
            if (Has("bullbar")) s.styleSmash *= 1.5f;
            if (Set("RAM")) s.hull += 1;
            if (Set("FARE")) { s.jobs += 1; s.farePay *= 1.2f; }
            if (Set("NITRO")) s.nitroGain *= 1.5f;
            // meta upgrades and crew perks
            s.heatGain *= 1 - .08f * Save.D.Up("heat");
            s.farePay *= 1 + .06f * Save.D.Up("pay");
            s.nitroGain *= 1 + .1f * Save.D.Up("nitro");
            if (Save.D.CrewOn("kiki")) s.lose *= 1.25f;
            if (Save.D.CrewOn("vell")) s.farePay *= 1.1f;
            if (Run.I != null && Run.I.Has("devil")) s.nitroGain *= 2;
            Stats = s;
        }

        /// <summary>Three offers, no duplicates, none owned; rarer tiers deeper into the night and with the Lucky upgrade.</summary>
        public static List<Mod> Offer(Rng r, int n, int depth)
        {
            var pool = new List<Mod>(); foreach (var m in All) if (!owned.Contains(m.id)) pool.Add(m);
            var res = new List<Mod>();
            float rare = .22f + depth * .06f + Save.D.Up("luck") * .06f, epic = .05f + depth * .04f + Save.D.Up("luck") * .03f;
            for (int k = 0; k < n && pool.Count > 0; k++)
            {
                float roll = r.F; int tier = roll < epic ? 2 : roll < epic + rare ? 1 : 0;
                // gently favour tags you already lean into, so builds come together
                var cands = pool.FindAll(m => m.rarity == tier); if (cands.Count == 0) cands = pool;
                Mod pick = null;
                if (owned.Count > 0 && r.P(.45f)) { var lean = cands.FindAll(m => Count(m.tag) > 0); if (lean.Count > 0) pick = r.Pick(lean); }
                pick ??= r.Pick(cands);
                res.Add(pick); pool.Remove(pick);
            }
            return res;
        }
    }

    [Serializable]
    public class SaveData
    {
        public int scrap, rep, runs, wins, bestDistrict, bestCred, totalTakedowns;
        public List<string> upKeys = new(); public List<int> upVals = new();
        public List<string> seenTalk = new();
        public string crew = "moss";
        public bool music = true, introSeen; public int quality = 2, livery = 0; public float volume = .8f;

        public int Up(string k) { int i = upKeys.IndexOf(k); return i < 0 ? 0 : upVals[i]; }
        public void SetUp(string k, int v) { int i = upKeys.IndexOf(k); if (i < 0) { upKeys.Add(k); upVals.Add(v); } else upVals[i] = v; }
        public bool CrewOn(string id) => crew == id;
        public bool CrewUnlocked(string id) { var c = Crew.Get(id); return c != null && rep >= c.rep; }
    }

    public static class Save
    {
        static SaveData d; const string Key = "nightshift.save.v1";
        public static SaveData D { get { if (d == null) Load(); return d; } }
        public static void Load()
        {
            try { var s = PlayerPrefs.GetString(Key, ""); d = string.IsNullOrEmpty(s) ? new SaveData() : JsonUtility.FromJson<SaveData>(s); }
            catch { d = new SaveData(); }
            d ??= new SaveData();
        }
        public static void Write() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(d)); PlayerPrefs.Save(); }
    }

    /// <summary>Permanent garage upgrades bought with Scrap.</summary>
    public class Upgrade
    {
        public string id, name, desc; public int[] cost;
        public static readonly Upgrade[] All =
        {
            new() { id = "hull", name = "REINFORCED FRAME", desc = "+1 hull on every cab.", cost = new[] { 60, 150 } },
            new() { id = "nitro", name = "INJECTORS", desc = "Nitro charges 10% faster.", cost = new[] { 40, 90, 160 } },
            new() { id = "heat", name = "SCRAMBLER", desc = "Heat builds 8% slower.", cost = new[] { 50, 110, 180 } },
            new() { id = "pay", name = "DISPATCH CONTACTS", desc = "Every job pays 6% more.", cost = new[] { 40, 90, 150 } },
            new() { id = "luck", name = "BLACK MARKET LINE", desc = "Rarer mods turn up more often.", cost = new[] { 80, 180 } },
            new() { id = "reroll", name = "SECOND OPINION", desc = "+1 mod reroll every night.", cost = new[] { 60, 140 } },
            new() { id = "float", name = "FLOAT", desc = "Start the night with 60c in your pocket.", cost = new[] { 50, 120 } },
        };
    }
}
