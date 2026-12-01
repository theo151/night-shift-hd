using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// The top-level flow: title → Moss's garage → a night of chapters → receipt → title. Owns the world (city, people
    /// and traffic are rebuilt per district with that district's look), pause, livery, and the menu cameras.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public enum State { Title, Menu, Drive, Paused }
        public State state = State.Title;
        public bool Driving => state == State.Drive;
        public CabController car;

        public static Game Create() { var go = new GameObject("Game"); I = go.AddComponent<Game>(); return I; }

        /// <summary>Tear down and rebuild the city, its people and its traffic.</summary>
        public void BuildWorld(int seed, City.Theme theme)
        {
            if (City.I != null) Destroy(City.I.gameObject);
            if (Peds.I != null) Destroy(Peds.I.gameObject);
            if (Traffic.I != null) Destroy(Traffic.I.gameObject);
            var city = City.Create(seed, theme);
            Peds.Create(city, theme.key == "spire" ? 220 : 400, 170);
            Traffic.Create(city, theme.key == "drowned" ? 60 : 84, theme.key is "stacks" or "spire" ? 150 : 110);
            AmbientDrones.Create(city, 26, 8);
        }

        /// <summary>Menu cameras: a high slow drift over the city for the title, a close orbit of the cab for the garage and pit.</summary>
        public void Orbit(string mode)
        {
            if (City.I == null || car == null) return;
            var cc = ChaseCam.I; cc.enabled = true; cc.cine = false;
            if (Run.I == null || !Run.I.driving)
            {
                var p = new Vector3(1 * City.P - City.Road * .35f, 0, 1 * City.P + 16);
                car.Place(p, Vector3.forward); car.control = false;
                cc.orbit = true; cc.orbitMode = mode; cc.orbitCenter = mode == "title" ? City.I.SpireCenter : p;
            }
        }

        public void NewNight(int from)
        {
            Run.Begin(car);
            ChaseCam.I.orbit = false;
            Run.I.StartRun(from);
        }
        public void EndNight()
        {
            if (Run.I != null) Destroy(Run.I.gameObject);
            Spire.I?.Cleanup();
            BuildWorld(20261130, City.ThemeOf("lantern")); Look.I.Mood("lantern");
            Screens.I.Title();
        }
        public void Abandon()
        {
            Time.timeScale = 1;
            if (Run.I != null && Run.I.S != null) { Screens.I.ClearAll(); Run.I.EndRun("quit"); }
            else Screens.I.Title();
        }

        public void TogglePause()
        {
            if (state == State.Drive) { state = State.Paused; Time.timeScale = 0; Hud.I.Show(false); Screens.I.Pause(true); }
            else if (state == State.Paused) { state = State.Drive; Time.timeScale = 1; Screens.I.Pause(false); }
        }

        public void ApplyLivery(int? preview = null)
        {
            var mat = Mats.Model("hy_taxi_hi", Screens.LiveryMat(preview ?? Save.D.livery)); if (mat == null || !mat.name.StartsWith("HY_taxi")) return;
            foreach (var r in Cab.I.GetComponentsInChildren<Renderer>(true))
            {
                var sm = r.sharedMaterials; bool ch = false;
                for (int k = 0; k < sm.Length; k++) if (sm[k] != null && sm[k].name.StartsWith("HY_taxi")) { sm[k] = mat; ch = true; }
                if (ch) r.sharedMaterials = sm;
            }
        }

        public void OnCrash(float impact) { }

        void Update()
        {
            if ((state == State.Drive || state == State.Paused) && Input.GetKeyDown(KeyCode.Escape) && (Encounters.I == null || Encounters.I.active == null)) { TogglePause(); return; }
            if (state == State.Drive && Input.GetKeyDown(KeyCode.V)) { int n = Cab.I != null && Cab.I.cockpit != null ? 4 : 3; ChaseCam.I.view = (ChaseCam.I.view + 1) % n; }
        }
    }
}
