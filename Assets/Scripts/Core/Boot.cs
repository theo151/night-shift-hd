using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Starts everything from code (the scene is empty): renderer look, the city, people, traffic, the cab and its
    /// camera, rain, sound, the HUD, and the title screen orbiting a junction. -nscapture runs the screenshot pass.
    /// </summary>
    public class Boot : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot() { if (FindFirstObjectByType<Boot>() == null) new GameObject("NightShift").AddComponent<Boot>(); }

        System.Collections.IEnumerator Start()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1;
            Physics.gravity = new Vector3(0, -9.81f * 1.6f, 0); Time.fixedDeltaTime = 1 / 90f;
            // The game builds everything from code. If the Editor opened a default scene instead of the empty Main.unity,
            // its daylight sun, camera and volumes would wash the night out; switch them off before the city is built.
            // (Only objects saved in the scene file are touched: everything the game makes lives in DontDestroyOnLoad.)
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.gameObject.scene == scene && l.type == LightType.Directional) l.gameObject.SetActive(false);
            foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) if (c.gameObject.scene == scene) c.gameObject.SetActive(false);
            foreach (var v in FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Exclude)) if (v.gameObject.scene == scene) v.enabled = false;
            DispatchLoad.Begin("Lantern Row   //   First dispatch","");
            yield return null;
            DispatchLoad.Step(.02f,"CONNECTING TO DISPATCH");
            Sfx.Create();
            Portraits.Story("iona");
            Mats.Reset(); var look = Look.Create(); Mats.FinishLibrary();
            if(Capture.Requested(out var directory) && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-studio")>=0)
            {
                DispatchLoad.Finish(); Cab.Create(); Capture.Begin(directory); yield break;
            }
            var game = Game.Create();
            yield return game.BuildWorld(Game.OpeningSeed(), City.ThemeOf("lantern"));game.prepared=true;
            var cab = Cab.Create(); var car = CabController.Attach(cab); game.car = car;
            var chase = ChaseCam.Create(look.cam); chase.target = cab.transform; chase.car = car;
            Rain.Create(look.cam.transform);
            Fares.Create(); Heat.Create(); Encounters.Create(); Gate.Create();
            Screens.Create();
            Backseat.AutoConnect();
            VideoMode.Boot(); Look.I.SetQuality(Save.D.quality); Look.I.Mood("lantern");
            game.ApplyLivery();
            // Exercise the garage viewpoint with the final materials and camera settings behind the loading canvas.
            // The title still has a dedicated background and disables the world camera.
            DispatchLoad.Step(1,"PREPARING GARAGE");
            GarageStudio.Open();
            for (int frame = 0; frame < 4; frame++) yield return null;
            GarageStudio.Close();
            game.Orbit("garage");
            for (int frame = 0; frame < 3; frame++) yield return null;
            DispatchLoad.Finish(); Screens.I.Title();
            Debug.Log("[NightShift] boot complete");
            if (Capture.Requested(out var dir)) Capture.Begin(dir);
        }
    }
}
