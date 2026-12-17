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
        public enum State { Title, Menu, Drive, Paused, OnFoot }
        public State state = State.Title;
        public bool Driving => state == State.Drive;
        public CabController car;
        public bool prepared;
        public static int OpeningSeed()=>Capture.Requested(out _)?20261130:UnityEngine.Random.Range(1000,10000000);

        public static Game Create() { var go = new GameObject("Game"); I = go.AddComponent<Game>(); return I; }

        /// <summary>Tear down and rebuild the city, its people and its traffic.</summary>
        public System.Collections.IEnumerator BuildWorld(int seed, City.Theme theme)
        {
            prepared=false;
            float started=Time.realtimeSinceStartup;
            int mask=Look.I.cam.cullingMask;
            Look.I.cam.cullingMask=0;Look.I.cam.enabled=false;
            if (City.I != null) { City.I.gameObject.SetActive(false); Destroy(City.I.gameObject); }
            if (Peds.I != null) Destroy(Peds.I.gameObject);
            if (Traffic.I != null) Destroy(Traffic.I.gameObject);
            Wilds.World.Plan(theme.key);
            var city = City.Create(seed, theme);
            yield return city.Build(seed);
            yield return Wilds.World.Build(city, seed);
            Look.I.cam.enabled=true;
            DispatchLoad.Step(.91f,"CALLING THE NIGHT CREW");
            yield return null;
            var people = Peds.Create(city, theme.key == "spire" ? 220 : 400, 170);
            city.PopulateSkyline(people);
            DispatchLoad.Step(.96f,"OPENING TRAFFIC LANES");
            Traffic.Create(city, theme.key == "drowned" ? 60 : 84, theme.key is "stacks" or "spire" ? 150 : 110);
            AmbientDrones.Create(city, 26, 8);
            var director = Reclaim.Director.I;
            if (director && director.isActiveAndEnabled)
            {
                DispatchLoad.Step(.98f, "OPENING THE DISTRICT");
                float deadline = Time.realtimeSinceStartup + 90;
                while (director && director.isActiveAndEnabled && (!director.ready || director.dressed != city) &&
                    Time.realtimeSinceStartup < deadline) yield return null;
            }
            Look.I.cam.cullingMask=mask;
            DispatchLoad.Step(1,"READY");
            Debug.Log("[Build] District seconds "+(Time.realtimeSinceStartup-started));
        }

        /// <summary>Menu cameras: a high slow drift over the city for the title, a close orbit of the cab for the garage and pit.</summary>
        public void Orbit(string mode)
        {
            if (City.I == null || car == null || state == State.OnFoot) return;
            var cc = ChaseCam.I; cc.enabled = true; cc.cine = false;
            if (Run.I == null || !Run.I.driving)
            {
                var p = new Vector3(1 * City.P - City.Road * .35f, 0, 1 * City.P + 16);
                if (mode == "title" && City.I.HasSkyline)
                {
                    p = City.SkylineWest + Vector3.right * 9;
                    car.Place(p, Vector3.right);
                }
                else car.Place(p, Vector3.forward);
                car.control = false;
                cc.orbit = true; cc.orbitMode = mode; cc.orbitCenter = mode == "title" ? City.I.SpireCenter : p;
            }
        }

        public void NewNight(int from, bool onSkyline = false)
        {
            Screens.I.ClearAll();
            Run.Begin(car);
            ChaseCam.I.orbit = false;
            Run.I.StartRun(from, onSkyline);
        }
        public void EndNight()
        {
            if (Run.I != null) Destroy(Run.I.gameObject);
            Spire.I?.Cleanup();
            StartCoroutine(ReturnTitle());
        }
        System.Collections.IEnumerator ReturnTitle()
        {
            DispatchLoad.Begin("Returning to dispatch","");
            yield return BuildWorld(OpeningSeed(), City.ThemeOf("lantern"));prepared=true; Look.I.Mood("lantern");DispatchLoad.Finish();
            Screens.I.Title();
        }
        public void Abandon()
        {
            Time.timeScale = 1;
            if (Run.I != null && Run.I.S != null) { Screens.I.ClearAll(); Run.I.EndRun("quit"); }
            else Screens.I.Title();
        }

        State resumeTo = State.Drive;
        public void TogglePause()
        {
            if (state == State.Drive || state == State.OnFoot)
            {
                resumeTo = state; state = State.Paused; Time.timeScale = 0; Hud.I.Show(false); Screens.I.Pause(true);
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            }
            else if (state == State.Paused)
            {
                state = resumeTo; Time.timeScale = 1; Screens.I.Pause(false);
                if (state == State.OnFoot) { Hud.I.Show(false); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            }
        }

        public void ApplyLivery(int? preview = null)
        {
            if (!Cab.I) return;
            var current=Save.D.Design;
            if (preview.HasValue)
            {
                current=current.Copy();
                current.livery=preview.Value;
            }
            Cab.I.ApplyWorkshopDesign(current);
        }

        public void OnCrash(float impact) { }

        void Update()
        {
            if ((state == State.Drive || state == State.Paused || state == State.OnFoot) && Controls.Pause && (Encounters.I == null || Encounters.I.active == null) && !(state == State.OnFoot && (Screens.I.HasScene || (OnFoot.I && OnFoot.I.Choosing)))) { TogglePause(); return; }
            if (state == State.Drive && Controls.Camera)
            {
                var cc = ChaseCam.I; if (cc.Forced) cc.CancelForce();
                else { bool cockpit = Cab.I != null && Cab.I.cockpit != null; do cc.view = (cc.view + 1) % 5; while (cc.view == 3 && !cockpit); }
                Hud.I.Pop(ChaseCam.ViewName(cc.view), "", "#5ef4ff");
            }
        }
    }
}
