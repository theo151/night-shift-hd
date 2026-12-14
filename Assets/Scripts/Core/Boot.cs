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
            DispatchLoad.Begin("Night Shift","Lantern Row   /   First dispatch");
            yield return null;
            DispatchLoad.Step(.02f,"CONNECTING TO DISPATCH");
            Sfx.Create();
            var look = Look.Create(); Mats.FinishLibrary();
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
            Look.I.SetQuality(Save.D.quality); Look.I.Mood("lantern");
            game.ApplyLivery();
            DispatchLoad.Finish(); Screens.I.Title();
            Debug.Log("[NightShift] boot complete");
            if (Capture.Requested(out var dir)) Capture.Begin(dir);
        }
    }
}
