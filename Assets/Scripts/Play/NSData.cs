using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// All of Night Shift's writing and tuning, exported verbatim from the web build (story, cast, inner voices, radio,
    /// hails, passenger traits, encounters, mods, sets, deals, crew, upgrades, wares, districts) into
    /// Resources/Data/ns3.json. This class gives typed access to it.
    /// </summary>
    public static class D
    {
        static Dictionary<string, object> root;
        public static Dictionary<string, object> R => root ??= (Dictionary<string, object>)Json.Parse(Resources.Load<TextAsset>("Data/ns3").text);
        public static Dictionary<string, object> O(object o) => o as Dictionary<string, object>;
        public static List<object> L(object o) => o as List<object>;
        public static Dictionary<string, object> Obj(string k) => O(R[k]);
        public static List<object> Arr(string k) => L(R[k]);
        public static string S(object o, string k, string d = null) => O(o) != null && O(o).TryGetValue(k, out var v) && v is string s ? s : d;
        public static float F(object o, string k, float d = 0) => O(o) != null && O(o).TryGetValue(k, out var v) && v is double x ? (float)x : d;
        public static bool Has(object o, string k) => O(o) != null && O(o).ContainsKey(k) && O(o)[k] != null;
        public static object G(object o, string k) => O(o) != null && O(o).TryGetValue(k, out var v) ? v : null;
        public static List<string> Strs(object l) { var r = new List<string>(); if (L(l) != null) foreach (var x in L(l)) r.Add(x as string); return r; }
        /// <summary>A text that is either a string or a list of alternatives: pick one.</summary>
        public static string Pick(object t, Rng r) => t is string s ? s : L(t) is { Count: > 0 } l ? (string)l[r.Range(0, l.Count)] : "";
        public static (string who, string text)[] Lines(object l, Rng r = null)
        {
            var a = L(l); if (a == null) return new (string, string)[0];
            r ??= new Rng(Random.Range(0, 1 << 20)); var o = new (string, string)[a.Count];
            for (int i = 0; i < a.Count; i++) { var p = L(a[i]); o[i] = ((string)p[0], Pick(p[1], r)); }
            return o;
        }
        public static (string who, string text)[] Scene(string key) => Has(Obj("SCENES"), key) ? Lines(Obj("SCENES")[key]) : new (string, string)[0];
        public static Dictionary<string, float> Fx(object o)
        {
            var d = new Dictionary<string, float>(); if (O(o) == null) return d;
            foreach (var kv in O(o)) if (kv.Value is double x) d[kv.Key] = (float)x; else if (kv.Value is bool b) d[kv.Key] = b ? 1 : 0;
            return d;
        }
        public static Color Col(string hex) { ColorUtility.TryParseHtmlString(hex ?? "#efe6d8", out var c); return c; }

        // ---- the cast, the voices in your head, and who's talking
        public static string CastName(string who) { var c = G(Obj("CAST"), who); if (c != null) return S(c, "name"); return Has(Obj("VOICES"), who) ? who : who?.ToUpperInvariant(); }
        public static string CastRole(string who) => S(G(Obj("CAST"), who), "role", "");
        public static string CastCol(string who)
        {
            var c = G(Obj("CAST"), who); if (c != null) return S(c, "col");
            var v = G(Obj("VOICES"), who); if (v != null) return S(v, "col");
            var sk = G(Obj("SKILLS"), who); if (sk is string s) return s;
            return "#efe6d8";
        }
        public static bool IsVoice(string who) => Has(Obj("VOICES"), who);
        public static (string who, string text) Bark(string kind, Rng r)
        {
            var l = L(G(Obj("BARKS"), kind)); if (l == null || l.Count == 0) return (null, null);
            var p = L(l[r.Range(0, l.Count)]); return ((string)p[0], (string)p[1]);
        }

        // ---- tiny evaluator for the few conditions written as code in the web build
        static readonly Regex FlagEq = new(@"flags?\.(\w+)\s*===\s*'(\w+)'"), FlagOn = new(@"(?:f|flags)\.(\w+)\s*$"), DiGe = new(@"di\s*>=\s*(\d+)");
        public static bool Cond(object src, Dictionary<string, string> flags, bool fareActive, int heatLevel, int di)
        {
            if (src is not string s || !s.StartsWith("__fn__:")) return true;
            s = s.Substring(7);
            var body = s.Substring(s.IndexOf("=>") + 2).Trim().TrimEnd(';');
            foreach (var part in body.Split(new[] { "&&" }, System.StringSplitOptions.None))
            {
                var p = part.Trim();
                if (p == "!g.fares.active") { if (fareActive) return false; continue; }
                var m = Regex.Match(p, @"g\.heat\.level\s*<\s*(\d+)"); if (m.Success) { if (heatLevel >= int.Parse(m.Groups[1].Value)) return false; continue; }
                m = DiGe.Match(p); if (m.Success) { if (di < int.Parse(m.Groups[1].Value)) return false; continue; }
                m = FlagEq.Match(p); if (m.Success) { if (!flags.TryGetValue(m.Groups[1].Value, out var v) || v != m.Groups[2].Value) return false; continue; }
                m = Regex.Match(p, @"\.(\w+)$"); if (m.Success) { if (!flags.TryGetValue(m.Groups[1].Value, out var v) || string.IsNullOrEmpty(v) || v == "0") return false; continue; }
            }
            return true;
        }

        // ---- districts
        public static readonly string[] Route = { "lantern", "drowned", "stacks", "orchard" };
        public static object Theme(string id) => G(Obj("THEMES"), id);
        public static string ThemeName(string id) => S(Theme(id), "name", id?.ToUpperInvariant());
        public static string ThemeKana(string id) => S(Theme(id), "kana", "");
        public static string ThemeBlurb(string id) => S(Theme(id), "blurb", "");

        // ---- dice: 2d6 + skill against a difficulty, Disco-style (double six always wins, snake eyes always loses)
        public static float Odds(int skill, int diff) { int w = 0; for (int a = 1; a <= 6; a++) for (int b = 1; b <= 6; b++) { bool ok = a + b == 12 || (a + b != 2 && a + b + skill >= diff); if (ok) w++; } return w / 36f; }
        public static string DiffName(int d) { string n = "TRIVIAL"; foreach (var x in Arr("DIFF")) { var p = L(x); if (d >= (double)p[0]) n = (string)p[1]; } return n; }
        public static string SkillCol(string sk) => G(Obj("SKILLS"), sk) as string ?? "#efe6d8";
    }

    // ------------------------------------------------------------------ portraits: the web build's painted faces
    public static class Portraits
    {
        static readonly Dictionary<string, Texture2D> cache = new();
        static readonly Dictionary<string, Texture2D> story = new();
        static bool storyLoaded;
        public static Texture2D Story(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (storyLoaded && story.TryGetValue(id, out var held) && !held) { story.Clear(); storyLoaded = false; }   // the Editor tore last session's textures down
            if (!storyLoaded)
            {
                storyLoaded=true;
                ReadAtlas("DispatchCrew",new[]{"moss","vey"},2,1);
                ReadAtlas("CastA",new[]{"moss","vell","kiki","nana","soo","juno"});
                ReadAtlas("CastB",new[]{"halcyon","salesman","dolores","pim","iona","vey"});
            }
            return story.TryGetValue(id,out var sprite) ? sprite : null;
        }
        static void ReadAtlas(string resource,string[] names,int columns=3,int rows=2)
        {
            var atlas = Resources.Load<Texture2D>("StoryPortraits/"+resource);
            if (!atlas) return;
            int tileWidth=atlas.width/columns, tileHeight=atlas.height/rows;
            const int inset=3;
            for (int i=0;i<names.Length;i++)
            {
                if(story.ContainsKey(names[i])) continue;
                int w=tileWidth-inset*2,h=tileHeight-inset*2;
                var portrait=new Texture2D(w,h,TextureFormat.RGBA32,false) {name=names[i],wrapMode=TextureWrapMode.Clamp};
                portrait.SetPixels(atlas.GetPixels(i%columns*tileWidth+inset,(rows-1-i/columns)*tileHeight+inset,w,h));
                portrait.Apply(false,true);
                story.Add(names[i],portrait);
            }
            Resources.UnloadAsset(atlas);
        }

        public static Texture2D Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (cache.TryGetValue(id, out var t) && t) return t;
            t = Resources.Load<Texture2D>("Portraits/" + id); cache[id] = t; return t;
        }
        public static Texture2D Of(string id, int seed) => (id != null ? Get(id) : null) ?? Get("fare_" + (Mathf.Abs(seed) % 64 + 1));
    }

    // ------------------------------------------------------------------ mods, sets, district modifiers, the Owl's deals
    public class Mod { public string id, name, tag, desc; public Dictionary<string, float> fx; }
    public class Deal { public string id, name, boon, cost; }
    public static class Catalog
    {
        static List<Mod> mods; static List<Mod> modifiers; static List<Deal> deals;
        public static List<Mod> Mods { get { if (mods == null) { mods = new(); foreach (var m in D.Arr("MODS")) mods.Add(new Mod { id = D.S(m, "id"), name = D.S(m, "name"), tag = D.S(m, "tag"), desc = D.S(m, "desc"), fx = D.Fx(D.G(m, "fx")) }); } return mods; } }
        public static List<Mod> Modifiers { get { if (modifiers == null) { modifiers = new(); foreach (var m in D.Arr("MODIFIERS")) modifiers.Add(new Mod { id = D.S(m, "id"), name = D.S(m, "name"), tag = D.S(m, "jp"), desc = D.S(m, "desc"), fx = D.Fx(D.G(m, "fx")) }); } return modifiers; } }
        public static List<Deal> Deals { get { if (deals == null) { deals = new(); foreach (var m in D.Arr("DEALS")) deals.Add(new Deal { id = D.S(m, "id"), name = D.S(m, "name"), boon = D.S(m, "boon"), cost = D.S(m, "cost") }); } return deals; } }
        public static Mod ModById(string id) => Mods.Find(m => m.id == id);
        public static object Set(string tag) => D.G(D.Obj("SETS"), tag);
        public static string SetName(string tag) => D.S(Set(tag), "name");
        public static string SetDesc(string tag) => D.S(Set(tag), "desc");
        public static readonly Dictionary<string, string> TagCol = new()
        { ["DRIFT"] = "#ff5ec4", ["BOOST"] = "#ff2a6d", ["HULL"] = "#ffb000", ["TALK"] = "#ff8ab0", ["CASH"] = "#ffd36a", ["STEALTH"] = "#9b7bff", ["FLIGHT"] = "#4af0ff", ["FIGHT"] = "#ff3b3b", ["ENGINE"] = "#efe6d8", ["LUCK"] = "#7affb0", ["STYLE"] = "#ffb000" };
        public static object Ware(string id) => D.G(D.Obj("WARES"), id);
        public static string WareName(string id) => D.S(Ware(id), "name", id);
        public static string WareIcon(string id) => D.S(Ware(id), "icon", "▪");
        public static string WareDesc(string id) => D.S(Ware(id), "desc", "");
        public static object Crew(string id) { foreach (var c in D.Arr("CREW")) if (D.S(c, "id") == id) return c; return D.Arr("CREW")[0]; }
        public static object Upgrade(string id) { foreach (var c in D.Arr("UPGRADES")) if (D.S(c, "id") == id) return c; return null; }
    }

    // ------------------------------------------------------------------ the save
    [System.Serializable]
    public class SaveData
    {
        public int scrap, rep, nights, dawns, best, bestCash, chapter;
        public string crew = "moss";
        public bool seenIntro, music = true, voices = true, rumble = true, rasterDefaultApplied, vesperDefaultApplied, vesperReverted, inkDefaultApplied;
        public int quality = 2, livery = 0, grade = GradeLab.DefaultMode, resolution = 2, windowMode = 0;
        public float volume = .8f, musicVol = .7f;
        public CabDesign cabDesign;
        public bool workshopInitialized;
        // the overhaul: tonight's plate, the chemistry ledger, Backseat Mode
        public string plate = "medallion"; public List<string> chemistry = new();
        public string backseatChannel = ""; public bool backseat, backseatFeed = true; public int backseatChaos = 1;
        public string[] cabDesignSlots;
        public const int WorkshopSlots = 3;

        public CabDesign Design
        {
            get
            {
                if (!workshopInitialized || cabDesign == null)
                {
                    cabDesign=CabDesign.Preset(0);
                    cabDesign.livery=Mathf.Clamp(livery,0,2);
                    workshopInitialized=true;
                }
                cabDesign.Normalize();
                return cabDesign;
            }
        }

        public CabDesign ReadDesignSlot(int slot)
        {
            if (cabDesignSlots==null || slot<0 || slot>=cabDesignSlots.Length || string.IsNullOrEmpty(cabDesignSlots[slot])) return null;
            try
            {
                var stored=JsonUtility.FromJson<CabDesign>(cabDesignSlots[slot]);
                stored?.Normalize();
                return stored;
            }
            catch (System.ArgumentException) { return null; }
        }

        public void SaveDesignSlot(int slot)
        {
            if (slot<0 || slot>=WorkshopSlots) return;
            if (cabDesignSlots==null || cabDesignSlots.Length!=WorkshopSlots)
                System.Array.Resize(ref cabDesignSlots,WorkshopSlots);
            cabDesignSlots[slot]=JsonUtility.ToJson(Design);
        }
        public List<string> upKeys = new(); public List<int> upVals = new();
        public List<string> chapterPlan = new();
        public List<string> flagKeys = new(); public List<string> flagVals = new();
        public int Up(string k) { int i = upKeys.IndexOf(k); return i < 0 ? 0 : upVals[i]; }
        public void SetUp(string k, int v) { int i = upKeys.IndexOf(k); if (i < 0) { upKeys.Add(k); upVals.Add(v); } else upVals[i] = v; }
        public Dictionary<string, string> Flags() { var d = new Dictionary<string, string>(); for (int i = 0; i < flagKeys.Count; i++) d[flagKeys[i]] = flagVals[i]; return d; }
        public void SetFlags(Dictionary<string, string> d) { flagKeys = new List<string>(d.Keys); flagVals = new List<string>(d.Values); }
        public bool CrewUnlocked(string id) => rep >= (int)D.F(Catalog.Crew(id), "rep");
    }
    public static class Save
    {
        static SaveData d; const string Key = "nightshift.save.v3";
        public static SaveData D { get { if (d == null) Load(); return d; } }
        public static void Load()
        {
            try { var s = PlayerPrefs.GetString(Key, ""); d = string.IsNullOrEmpty(s) ? new SaveData() : JsonUtility.FromJson<SaveData>(s); }
            catch { d = new SaveData(); }
            d ??= new SaveData();
        }
        public static void Write()
        {
            if (Capture.Requested(out _)) return;
            try { PlayerPrefs.SetString(Key, JsonUtility.ToJson(d)); PlayerPrefs.Save(); }
            catch (PlayerPrefsException e) { Debug.LogWarning("[NightShift] Profile is read-only. "+e.Message); }
        }
    }

    // ------------------------------------------------------------------ passengers
    public class Pax
    {
        public string name, who, trait, hello, byeGood, byeBad, id; public int seed; public object talk;
        /// <summary>A passenger who isn't there (Night Riders), and a special-job tag such as "onemore".</summary>
        public bool phantom; public string tag;
        public string storyPortrait;
        public Texture2D Face => Portraits.Story(storyPortrait) ?? Portraits.Of(id, seed);
        public static Pax Make(Rng r, string trait = null, bool sky = false)
        {
            var pool = new[] { "late", "sick", "thrill", "fragile", "wanted", "tipper", "talker", "flyer", "hopper", "tail" };
            trait ??= pool[r.Weighted(1.1f, .9f, 1.1f, .9f, .7f, .9f, 1f, sky ? 2.5f : .3f, .9f, sky ? 0 : .9f)];
            var th = D.G(D.Obj("TRAIT_HELLO"), trait);
            var talks = D.Arr("TALKS");
            return new Pax
            {
                name = D.Pick(D.Arr("FIRST"), r).ToUpperInvariant(), who = D.Pick(D.Arr("WHO"), r), trait = trait,
                hello = th != null ? D.Pick(th, r) : D.Pick(D.Arr("HELLO"), r), byeGood = D.Pick(D.Arr("BYE_GOOD"), r), byeBad = D.Pick(D.Arr("BYE_BAD"), r),
                talk = trait == "talker" ? talks[r.Range(0, talks.Count)] : null, seed = r.Range(1, 99999),
            };
        }
        public static string TraitName(string t) => D.S(D.G(D.Obj("TRAITS"), t), "name", t?.ToUpperInvariant());
        public static string TraitRule(string t) => D.S(D.G(D.Obj("TRAITS"), t), "rule", "");
        public static string TraitIcon(string t) => D.S(D.G(D.Obj("TRAITS"), t), "icon", "");
    }

    // ------------------------------------------------------------------ one night: mods, deals, hull, wares, flags
    public class RunState
    {
        public string[] order = new string[5]; public string[] planMods = new string[5]; public List<Mod> modPool = new();
        public int di; public int cash, total; public List<Mod> mods = new(); public Dictionary<string, float> fx = new();
        public object crew; public string crewId;
        public int hullMax, hull, masksBase, masks; public float combo, comboT, mult = 1; public bool finale, catUsed;
        public int fares, drones, air, near, stars, wrecks; public Dictionary<string, float> dealFx = new(); public Mod modifier; public List<Deal> deals = new();
        public List<string> wares = new(); public int rerolls, streak; public Dictionary<string, string> flags = new();
        public Dictionary<string, int> passengerSkill;

        public RunState()
        {
            var S = Save.D; crewId = S.CrewUnlocked(S.crew) ? S.crew : "moss"; crew = Catalog.Crew(crewId);
            hullMax = 10 + S.Up("armor") * 2; hull = hullMax; masksBase = 1 + S.Up("masks"); masks = masksBase;
            order[0] = "lantern"; order[3] = "orchard"; order[4] = "spire";
            Recalc();
        }
        public string Theme => order[di];
        public Dictionary<string, int> Tags { get { var t = new Dictionary<string, int>(); foreach (var m in mods) t[m.tag] = (t.TryGetValue(m.tag, out var n) ? n : 0) + 1; return t; } }
        public List<string> Sets { get { var l = new List<string>(); foreach (var kv in Tags) if (kv.Value >= 3 && Catalog.Set(kv.Key) != null) l.Add(kv.Key); return l; } }
        static readonly HashSet<string> Additive = new() { "hull", "masks", "slip", "talk", "bull", "empRam", "feather", "cat", "driftKing", "skillAll", "offers", "startHeat", "dark", "driftLift", "boostRegen", "tough", "freeClimb", "shuntSafe", "skCHARM", "skTECH", "skNERVE", "skSTREET", "reroll", "trunk", "hot", "siphon", "decoy", "boostShield", "draft", "streak", "scav", "missCool", "roofRat" };
        public void Recalc()
        {
            var all = new List<Dictionary<string, float>>();
            foreach (var m in mods) all.Add(m.fx);
            foreach (var s in Sets) all.Add(D.Fx(D.G(Catalog.Set(s), "fx")));
            if (modifier != null) all.Add(modifier.fx);
            foreach (var w in wares) all.Add(D.Fx(D.G(Catalog.Ware(w), "passive")));
            var f = new Dictionary<string, float>();
            foreach (var d in all) foreach (var kv in d)
                if (Additive.Contains(kv.Key)) f[kv.Key] = (f.TryGetValue(kv.Key, out var a) ? a : 0) + kv.Value;
                else f[kv.Key] = (f.TryGetValue(kv.Key, out var b) ? b : 1) * kv.Value;
            fx = f;
        }
        public float Mod(string k, float def) => fx.TryGetValue(k, out var v) ? v : def;
        public float Deal(string k, float def) => dealFx.TryGetValue(k, out var v) ? v : def;
        public string AddMod(Mod m)
        {
            int before = Sets.Count; mods.Add(m); Recalc();
            if (m.fx.TryGetValue("hull", out var h)) { hullMax += (int)h; hull += (int)h; }
            if (m.fx.TryGetValue("masks", out var k)) masks += (int)k;
            if (Sets.Count > before) { var s = Sets[Sets.Count - 1]; if (D.Fx(D.G(Catalog.Set(s), "fx")).ContainsKey("hull")) { hullMax++; hull++; } return s; }
            return null;
        }
        public float PayMul() => (1 + Save.D.Up("meter") * .08f) * (crewId == "vell" ? 1.12f : 1) * Mod("pay", 1) * Deal("pay", 1);
        public int Skill(string s)
        {
            var sk = D.O(D.G(crew, "skills")); int b = sk != null && sk.TryGetValue(s, out var v) ? (int)(double)v : 0;
            int ps = passengerSkill != null && passengerSkill.TryGetValue(s, out var p) ? p : 0;
            return b + (int)Mod("sk" + s, 0) + ps + (int)Mod("skillAll", 0) + Mathf.RoundToInt(Mod("talk", 0) * 10) + (Shift.I != null ? Shift.I.SkillMod(s) : 0);
        }
        public float Odds(string s, int diff) => D.Odds(Skill(s), diff);
        public int TrunkSlots => 4 + (int)Mod("trunk", 0);
        public bool AddWare(string id) { if (wares.Count >= TrunkSlots) return false; wares.Add(id); Recalc(); return true; }
        public void DropWare(string id) { if (wares.Remove(id)) Recalc(); }
        public int Quota() => Mathf.RoundToInt(new[] { 260, 380, 520, 660 }[Mathf.Min(3, di)] * Mod("quota", 1) * Deal("quota", 1));
        public void ApplyDeal(Deal d)
        {
            deals.Add(d);
            switch (d.id)
            {
                case "glass": dealFx["pay"] = Deal("pay", 1) * 1.5f; hullMax = Mathf.Max(1, hullMax - 1); hull = Mathf.Min(hull, hullMax); break;
                case "blood": dealFx["droneCash"] = 80; dealFx["minHeat"] = 1; break;
                case "owl": dealFx["clock"] = 60; dealFx["extraDrone"] = 1; break;
                case "skin": hull = hullMax; dealFx["quota"] = Deal("quota", 1) * 1.2f; break;
                case "devil": dealFx["boostFill"] = 2; dealFx["crash2"] = 1; break;
                case "mask": dealFx["masks"] = 2; dealFx["scanner2"] = 1; break;
            }
        }
        public void ApplyStats(CabController car)
        {
            var S = Save.D;
            car.engineMul = (1 + S.Up("engine") * .06f) * Mod("accel", 1);
            car.topMul = (1 + S.Up("engine") * .04f) * Mod("vmax", 1);
            car.gripMul = (1 + S.Up("grip") * .07f) * Mod("grip", 1);
            car.nitroGain = (1 + S.Up("boost") * .2f) * Mod("boostMul", 1);
            car.nitroBurn = 1;
            car.driftChargeMul = Mod("driftCharge", 1);
            car.liftDrain = (1 - S.Up("cells") * .12f) * Mod("liftDrain", 1) * (crewId == "soo" ? .75f : 1);
        }
    }
}
