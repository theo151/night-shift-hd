using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// The top-level flow: title → Moss's garage → a night of five districts and the Spire → results → garage.
    /// Owns the world (city, people, traffic are rebuilt per district with that district's theme), pause, livery,
    /// the title/garage camera orbit and the narrator's stray thoughts while you drive.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public enum State { Title, Menu, Drive, Paused }
        public State state = State.Title;
        public bool Driving => state == State.Drive;
        public CabController car; float thoughtT = 60, chatterT = 40; int thoughtI;

        public static Game Create() { var go = new GameObject("Game"); I = go.AddComponent<Game>(); return I; }

        /// <summary>Tear down and rebuild the city, its people and its traffic.</summary>
        public void BuildWorld(int seed, City.Theme theme)
        {
            if (City.I != null) Destroy(City.I.gameObject);
            if (Peds.I != null) Destroy(Peds.I.gameObject);
            if (Traffic.I != null) Destroy(Traffic.I.gameObject);
            var city = City.Create(seed, theme);
            Peds.Create(city, theme.key == "corp" || theme.key == "spire" ? 160 : 230, 110);
            Traffic.Create(city, theme.key == "docks" ? 44 : 60, theme.key == "corp" || theme.key == "spire" ? 70 : 40);
        }

        public void Orbit(bool on)
        {
            if (City.I == null) return;
            ChaseCam.I.orbit = on; ChaseCam.I.enabled = true;
            if (on)
            {
                // park the cab on the corner outside the garage and circle it slowly
                var p = new Vector3(1 * City.P - City.Road * .35f, 0, 1 * City.P + 16);
                car.Place(p, Vector3.forward); car.control = false;
                ChaseCam.I.orbitCenter = p + Vector3.up * .6f;
            }
        }

        public void NewNight()
        {
            Run.Begin(car);
            Run.I.StartDistrict(City.Themes[0]);
        }
        public void EndNight()
        {
            if (Run.I != null) Destroy(Run.I.gameObject);
            Look.I.Mood("market"); Screens.I.Garage();
        }
        public void Abandon()
        {
            state = State.Menu; Time.timeScale = 1;
            if (Run.I != null) { Run.I.driving = false; Run.I.over = true; car.Release(); Jobs.I.Clear(); Drones.I.Clear(); Spire.I?.Cleanup(); Destroy(Run.I.gameObject); }
            Screens.I.Garage();
        }

        public void TogglePause()
        {
            if (state == State.Drive) { state = State.Paused; Time.timeScale = 0; Hud.I.Show(false); Screens.I.Pause(true); }
            else if (state == State.Paused) { state = State.Drive; Time.timeScale = 1; Screens.I.Pause(false); }
        }

        public void ApplyLivery(int? preview = null)
        {
            var mat = Mats.Model("cab3", Screens.LiveryMat(preview ?? Save.D.livery)); if (mat == null || !mat.name.StartsWith("T3_Body")) return;
            foreach (var r in Cab.I.GetComponentsInChildren<Renderer>(true))
            {
                var sm = r.sharedMaterials; bool ch = false;
                for (int k = 0; k < sm.Length; k++) if (sm[k] != null && sm[k].name.StartsWith("T3_Body")) { sm[k] = mat; ch = true; }
                if (ch) r.sharedMaterials = sm;
            }
        }

        public void OnCrash(float impact) { }

        void Update()
        {
            if (state == State.Drive || state == State.Paused)
                if (Input.GetKeyDown(KeyCode.Escape)) { TogglePause(); return; }
            if (state != State.Drive) return;
            if (Input.GetKeyDown(KeyCode.V)) ChaseCam.I.view = (ChaseCam.I.view + 1) % 3;
            // the crew on the radio now and then, and the narrator's thoughts
            var R = Run.I; if (R == null || !R.driving) return;
            chatterT -= Time.deltaTime; thoughtT -= Time.deltaTime;
            if (chatterT <= 0 && !Hud.I.Talking) { chatterT = Random.Range(50f, 85f); var c = Random.value < .6f ? Crew.OnShift : Crew.All[Random.Range(0, Crew.All.Length)]; if (Save.D.CrewUnlocked(c.id)) Hud.I.Talk(c.name + " // RADIO", c.face.accent, c.radio[Random.Range(0, c.radio.Length)], c.Portrait, 6); }
            if (thoughtT <= 0 && !Hud.I.Talking) { thoughtT = Random.Range(70f, 120f); Hud.I.Talk("INSOMNIA", "c84cff", Screens.Thought(thoughtI++), null, 7); }
        }
    }
}
