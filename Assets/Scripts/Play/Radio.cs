using UnityEngine;

namespace NightShift
{
    /// <summary>The crew on the radio (from v2.1): Moss, Kiki, Vell, Nana and Soo chime in at the start of the shift,
    /// every minute or so while you drive, and when you hit something. One of them is "on shift" each night.</summary>
    public class Radio : MonoBehaviour
    {
        public static Radio I;
        public class Member
        {
            public string name, role, col; public string[] hello, radio, pit, wreck;
            public Member(string n, string r, string c, string[] h, string[] ra, string[] p, string[] w) { name = n; role = r; col = c; hello = h; radio = ra; pit = p; wreck = w; }
        }
        public static readonly Member[] Crew =
        {
            new Member("MOSS", "MECHANIC", "#ffd36a", new[] { "You know the difference between a car and a coffin? Upholstery. Mostly upholstery.", "I rebuilt this cab out of three dead ones. It's got their attitudes. Be nice to it.", "Brakes are new. Well. New to the car.", "Dawn Protocol, they call it. Sounds like a cereal. Tastes like a funeral." }, new[] { "That noise? That's the car telling you it loves you. Loudly.", "Drift harder. Tyres are cheap. You aren't.", "Drones on your tail. Lose 'em under the overpass." }, new[] { "Hold still. I'm hitting it with love. And a hammer.", "Who parked you? A wall?", "Good as new. New-ish. Newly fixed." }, new[] { "Tow truck's coming. I'm driving it. Badly.", "We rebuild. That's the whole religion." }),
            new Member("KIKI", "HACKER", "#5affb0", new[] { "the drones have a group chat. i'm in it. they talk about you. it's kind of sweet", "i named my virus 'gerald'. gerald is doing great", "corp firewalls are just walls with feelings. i hurt their feelings" }, new[] { "spoofing your plates. you're a hearse now. congrats", "drone net is SO mad right now lol", "heat spike! spicy!" }, new[] { "i overclocked your radio. it gets ghost stations now. don't answer them", "stickers count as armour. this is science" }, new[] { "rebooting... rebooting... ok it's a toaster now" }),
            new Member("VELL", "DISPATCH", "#ffb03a", new[] { "Let me explain tipping. Tipping is a contract with no lawyer. Style is the lawyer.", "Board's full. Pick the ones that smell like money. Not the ones that smell like money and blood.", "I've dispatched for nineteen years. Seen everything twice. Seen you zero times. Impress me." }, new[] { "Fare up on the board. Smells like a tip.", "Client says, quote, 'faster'. End quote. Also 'please'.", "Tip's climbing. Keep it pretty." }, new[] { "Quota's tight. Tight is good. Tight is a hug.", "I rerouted you around the worst of it. The second worst is all yours." }, new[] { "I'll log it as an early finish. With flowers." }),
            new Member("NANA", "NOODLE CART", "#ff6a6a", new[] { "I buried three husbands and a vending machine. The vending machine I miss.", "Eat. You drive like you skipped breakfast for a decade.", "The broth's been going since the old war. Which war? Exactly." }, new[] { "I'm saving you a bowl. Don't die, it gets cold.", "Slow down near my cart, you animal!" }, new[] { "Extra egg. For courage. And cholesterol.", "Corp boys came by my cart once. Once." }, new[] { "Come home. There's soup. There's always soup." }),
            new Member("SOO", "STREET RACER", "#3ad6ff", new[] { "You call that a drift? That's a car having a panic attack.", "Race you to the Spire. Loser buys noodles. Nana's. The expensive ones.", "I wear the mask so the corp can't find me. Also it looks incredible." }, new[] { "Not bad. For a taxi.", "Hit the ramp, coward!" }, new[] { "Tune it like you mean it, or don't tune it at all." }, new[] { "Ha! Get up. Tigers get up." }),
        };
        Member onShift; float next = 20, crashCool;
        public static Radio Create() { var go = new GameObject("Radio"); I = go.AddComponent<Radio>(); I.onShift = Crew[Random.Range(0, Crew.Length)]; return I; }

        void Speak(Member m, string[] lines, float secs = 6)
        {
            if (lines == null || lines.Length == 0 || Hud.I == null || Hud.I.Talking) return;
            Hud.I.Say($"<color={m.col}>{m.name}</color>  <size=18>// RADIO · {m.role}</size>", lines[Random.Range(0, lines.Length)], secs);
            Sfx.Play("chime");
        }
        public void ShiftStart() { onShift = Crew[Random.Range(0, Crew.Length)]; next = 28; Invoke(nameof(Hello), 4.5f); }
        void Hello() => Speak(onShift, onShift.hello, 7);
        public void Crash(float impact)
        {
            if (crashCool > 0 || impact < 6) return; crashCool = 25;
            var m = Random.value < .6f ? onShift : Crew[Random.Range(0, Crew.Length)];
            Speak(m, impact > 14 ? m.wreck : m.pit, 5);
        }
        void Update()
        {
            crashCool -= Time.deltaTime;
            if (Game.I == null || !Game.I.Driving) return;
            next -= Time.deltaTime;
            if (next <= 0) { next = Random.Range(45f, 80f); var m = Random.value < .55f ? onShift : Crew[Random.Range(0, Crew.Length)]; Speak(m, m.radio); }
        }
    }
}
