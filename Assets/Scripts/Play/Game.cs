using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The shift: 22:00 to 05:00 in Lantern Row. Hails wave from the kerb (amber rings); stop beside one to pick them
    /// up, then get them to the cyan beacon before their patience runs out. Fares and tips add up against the night's
    /// quota. Title, pause and end-of-shift screens live in <see cref="Hud"/>.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public enum State { Title, Drive, Paused, End }
        public State state = State.Title;
        public bool Driving => state == State.Drive;
        public float clock;          // hours past 22:00
        public int money, fares; public int quota = 20000;
        public const float ShiftSeconds = 20 * 60;
        public CabController car; Rng r;

        class Hail { public Peds.Ped ped; public GameObject ring; public Light light; public Vector3 pos; public int who; }
        readonly List<Hail> hails = new();
        public bool hired; public string passenger = ""; public Vector3 dest; public float timeLeft, timeTotal, fareBase; float crashPenalty;
        GameObject beacon; Light beaconLight; int who;

        // a few regulars of Low Vesper
        static readonly (string name, string on, string off)[] People =
        {
            ("KIKI", "Laundromat on Third. Don't take the bridge, Gary's scared of bridges.", "You didn't see me. Gary didn't see you."),
            ("JUNO", "The greenhouse district. And hurry, it's blooming early tonight.", "If this works, you'll never see a vine again."),
            ("FENCE", "I've got a case that needs to not be in this car very soon.", "Pleasure. Forget my face."),
            ("THE VIP", "Somewhere with real windows. Surprise me.", "Keep the change. I own the change."),
            ("AN EXECUTIVE", "Spire lift, quickly. The board doesn't wait.", "Not for much longer, this street."),
            ("THE MONK", "Wherever the rain is thinnest.", "Go gently, driver."),
            ("K-7", "Destination loaded. Please do not hum.", "Transaction complete. You hummed."),
            ("A GUARD", "Shift change. Just get me to the gate.", "Tell nobody I took a cab."),
            ("THE INSPECTOR", "Ticketing a tree. Don't laugh.", "The tree contested it. The tree won."),
            ("MOSS", "My tow truck's dead. Embarrassing.", "Bring her by the pit. On the house. Mostly."),
            ("A NIGHT NURSE", "Hospital. Twelve hours down, twelve to go.", "Drive safe. I'd rather not see you later."),
            ("A KARAOKE BUNNY", "We lost the others. Follow the music.", "Don't wave back at the masks."),
            ("A SALARYMAN", "Last train left. Like my dignity.", "Same time tomorrow? Please say no."),
        };

        public static Game Create() { var go = new GameObject("Game"); I = go.AddComponent<Game>(); I.r = new Rng(1234); return I; }

        public void StartShift()
        {
            state = State.Drive; clock = 0; money = 0; fares = 0; hired = false;
            ChaseCam.I.orbit = false; ChaseCam.I.enabled = true; car.Release(); car.control = true; ChaseCam.I.Snap(); Time.timeScale = 1;
            Hud.I.ShowTitle(false); Hud.I.Toast("THE SHIFT STARTS · find a hail on the kerb", 4); Radio.I?.ShiftStart();
        }

        void Update()
        {
            if (state == State.Title)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.JoystickButton7)) StartShift();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            if (state == State.Paused)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) Look.I.SetQuality(0); if (Input.GetKeyDown(KeyCode.Alpha2)) Look.I.SetQuality(1); if (Input.GetKeyDown(KeyCode.Alpha3)) Look.I.SetQuality(2);
                if (Input.GetKeyDown(KeyCode.Q)) Application.Quit();
                Hud.I.Pause(true); return;
            }
            if (state == State.End) { if (Input.GetKeyDown(KeyCode.Return)) { StartShift(); Hud.I.End(false); car.Place(spawnPos, spawnDir); } return; }

            if (Input.GetKeyDown(KeyCode.V)) ChaseCam.I.view = (ChaseCam.I.view + 1) % 3;
            clock += Time.deltaTime / ShiftSeconds * 7f;
            if (clock >= 7) { state = State.End; Hud.I.End(true); car.Release(); return; }
            Hails();
            if (hired) Ride();
        }

        public Vector3 spawnPos, spawnDir;
        void TogglePause()
        {
            state = state == State.Paused ? State.Drive : State.Paused;
            Time.timeScale = state == State.Paused ? 0 : 1; Hud.I.Pause(state == State.Paused);
        }

        // ------------------------------------------------------------------ hails
        void Hails()
        {
            var cp = car.transform.position;
            // drop hails that drifted far away
            for (int i = hails.Count - 1; i >= 0; i--) if ((hails[i].pos - cp).magnitude > 520) RemoveHail(i);
            while (!hired && hails.Count < 3)
            {
                var spots = City.I.hailSpots; if (spots.Count == 0) break;
                Vector3 best = Vector3.zero; bool found = false;
                for (int tries = 0; tries < 30; tries++)
                {
                    var s = spots[r.Range(0, spots.Count)]; float d = (s - cp).magnitude;
                    if (d > 70 && d < 380 && !hails.Exists(h => (h.pos - s).magnitude < 20)) { best = s; found = true; break; }
                }
                if (!found) break;
                AddHail(best);
            }
            if (hired) return;
            for (int i = 0; i < hails.Count; i++)
            {
                var h = hails[i];
                h.ring.transform.Rotate(0, Time.deltaTime * 40, 0);
                float d = Vector3.Distance(new Vector3(cp.x, 0, cp.z), new Vector3(h.pos.x, 0, h.pos.z));
                if (d < 8 && car.Speed < 3.5f && !car.flying && car.fold < .1f) { Board(i); return; }
            }
        }
        void AddHail(Vector3 pos)
        {
            var toward = Peds.I.NearestFacadeDir(pos);
            int idx = r.Range(0, People.Length);
            var kind = Peds.Passengers[idx % Peds.Passengers.Length];
            var ped = Peds.I.Spawn(kind, pos + toward * .4f, Quaternion.LookRotation(-toward));
            ped.clip = "Wave";
            var ring = Ring(pos, Mats.City("RingFx"), 2.4f);
            var l = PointLight(pos + Vector3.up * 1.5f, new Color(1f, .7f, .2f), 1400, 9);
            hails.Add(new Hail { ped = ped, ring = ring, light = l, pos = pos, who = idx });
        }
        void RemoveHail(int i) { var h = hails[i]; Peds.I.Remove(h.ped); Destroy(h.ring); Destroy(h.light.gameObject); hails.RemoveAt(i); }
        void ClearHails() { for (int i = hails.Count - 1; i >= 0; i--) RemoveHail(i); }

        void Board(int i)
        {
            var h = hails[i]; who = h.who; passenger = People[who].name;
            var cp = car.transform.position;
            // destination: another kerb spot a good way off
            var spots = City.I.hailSpots; dest = spots[0]; float bestScore = -1;
            for (int k = 0; k < 40; k++) { var s = spots[r.Range(0, spots.Count)]; float d = (s - cp).magnitude; float sc = d > 180 && d < 520 ? d : -1; if (sc > bestScore) { bestScore = sc; dest = s; } }
            float dist = (dest - cp).magnitude;
            timeTotal = timeLeft = 25 + dist / 11f; fareBase = 600 + dist * 2.2f; crashPenalty = 0;
            ClearHails(); hired = true;
            beacon = Beacon(dest);
            Sfx.Play("chime"); Hud.I.Say(passenger, People[who].on, 6);
        }

        void Ride()
        {
            timeLeft -= Time.deltaTime;
            var cp = car.transform.position;
            float d = Vector3.Distance(new Vector3(cp.x, 0, cp.z), new Vector3(dest.x, 0, dest.z));
            if (d < 9 && car.Speed < 3.5f && !car.flying && car.fold < .1f)
            {
                float tip = Mathf.Max(0, timeLeft / timeTotal) * fareBase * .8f - crashPenalty;
                int pay = Mathf.RoundToInt((fareBase + Mathf.Max(0, tip)) / 10) * 10;
                money += pay; fares++; hired = false; Destroy(beacon);
                Sfx.Play("coin"); Hud.I.Toast($"+¥{pay:N0}" + (tip > 50 ? $"   tip ¥{Mathf.RoundToInt(tip / 10) * 10:N0}" : ""), 3);
                Hud.I.Say(passenger, People[who].off, 4);
            }
        }

        public void OnCrash(float impact) { if (hired) crashPenalty += impact * 12; Radio.I?.Crash(impact); }

        // ------------------------------------------------------------------ markers
        GameObject Ring(Vector3 pos, Material m, float radius)
        {
            var go = new GameObject("Ring"); go.transform.position = pos + Vector3.up * .05f;
            var mb = new MeshBuilder(); int n = 40;
            for (int k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n; float r0 = radius * .86f, r1 = radius;
                Vector3 P(float a, float rr) => new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                if (k % 4 == 3) continue;
                mb.Quad(m, P(a0, r0), P(a1, r0), P(a1, r1), P(a0, r1), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            }
            var g = mb.Bake("RingMesh", go.transform, false); return go;
        }
        GameObject Beacon(Vector3 pos)
        {
            var go = Ring(pos, Mats.City("RingFx"), 3.5f);
            var mb = new MeshBuilder(); var m = Mats.City("BeaconFx");
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI / 3; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.4f;
                mb.Quad(m, -d, d, d + Vector3.up * 140, -d + Vector3.up * 140, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            }
            mb.Bake("Beam", go.transform, false);
            beaconLight = PointLight(pos + Vector3.up * 3, new Color(.2f, .85f, 1f), 6000, 22); beaconLight.transform.SetParent(go.transform, true);
            return go;
        }
        Light PointLight(Vector3 p, Color c, float lm, float range)
        {
            var g = new GameObject("MarkerLight"); g.transform.position = p;
            var l = g.AddComponent<Light>(); g.AddHDLight(LightType.Point);
            l.type = LightType.Point; l.color = c; l.lightUnit = LightUnit.Lumen; l.intensity = lm; l.range = range; l.shadows = LightShadows.None;
            g.GetComponent<HDAdditionalLightData>().volumetricDimmer = 2f;
            return l;
        }

        public string ClockText { get { int mins = Mathf.FloorToInt(clock * 60); int h = (22 + mins / 60) % 24; return $"{h:00}:{mins % 60:00}"; } }
    }
}
