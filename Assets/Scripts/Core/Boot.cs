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

        void Start()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1;
            Physics.gravity = new Vector3(0, -9.81f * 1.6f, 0); Time.fixedDeltaTime = 1 / 90f;
            Sfx.Create();
            var look = Look.Create();
            var game = Game.Create();
            game.BuildWorld(20261130, City.ThemeOf("lantern"));
            var cab = Cab.Create(); var car = CabController.Attach(cab); game.car = car;
            var chase = ChaseCam.Create(look.cam); chase.target = cab.transform; chase.car = car;
            Rain.Create(look.cam.transform);
            Fares.Create(); Heat.Create(); Encounters.Create(); Gate.Create();
            Screens.Create();
            Look.I.SetQuality(Save.D.quality); Look.I.Mood("lantern");
            game.ApplyLivery();
            Screens.I.Title();
            Debug.Log("[NightShift] boot complete");
            if (Capture.Requested(out var dir)) Capture.Begin(dir);
        }
    }
}
