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
            var city = City.Create(20261130);
            Peds.Create(city, 230, 120);
            Traffic.Create(city, 64, 44);
            var cab = Cab.Create(); var car = CabController.Attach(cab); game.car = car;
            var sp = new Vector3(3 * City.P - 1.9f, 0, 2 * City.P + 20); game.spawnPos = sp; game.spawnDir = Vector3.forward;
            car.Place(sp, Vector3.forward); car.control = false;
            var chase = ChaseCam.Create(look.cam); chase.target = cab.transform; chase.car = car;
            chase.orbit = true; chase.orbitCenter = new Vector3(3 * City.P, 0, 3 * City.P);
            Rain.Create(look.cam.transform);
            Hud.Create(); Radio.Create();
            Debug.Log("[NightShift] boot complete");
            if (Capture.Requested(out var dir)) Capture.Begin(dir);
        }
    }
}
