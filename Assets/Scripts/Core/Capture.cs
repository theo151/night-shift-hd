using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Look-dev / verification mode: NightShift.exe -nscapture <folder> takes a fixed set of screenshots (title, chase
    /// cam, street level, puddles, junction, rooftops, cab beauty, flight) with frame-time stats, then quits.
    /// </summary>
    public class Capture : MonoBehaviour
    {
        string dir; readonly StringBuilder log = new();
        public static bool Requested(out string dir)
        {
            var a = System.Environment.GetCommandLineArgs(); dir = null;
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-nscapture") { dir = a[i + 1]; return true; }
            return false;
        }
        public static void Begin(string dir) { var go = new GameObject("Capture"); var c = go.AddComponent<Capture>(); c.dir = dir; Directory.CreateDirectory(dir); c.StartCoroutine(c.Run()); }

        IEnumerator Shot(string name, float settle = 2.5f)
        {
            float t = 0; int n = 0; float worst = 0;
            while (t < settle) { yield return null; t += Time.unscaledDeltaTime; n++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"), 1);
            log.AppendLine($"{name}: {n / settle:0.0} fps avg, worst frame {worst * 1000:0} ms, cam {Look.I.cam.transform.position}");
            yield return null; yield return null;
        }
        void Tele(string what)
        {
            var c = Game.I.car; var t = c.transform;
            log.AppendLine($"  [phys] {what}: pos {t.position} speed {c.SpeedKmh:0} km/h up·y {Vector3.Dot(t.up, Vector3.up):0.00} roll {Vector3.SignedAngle(Vector3.ProjectOnPlane(t.up, t.forward), Vector3.up, t.forward):0.0}° grounded {c.veh.Grounded} fold {c.fold:0.00}");
        }
        void Cam(Vector3 p, Vector3 at, float fov = 60) { ChaseCam.I.enabled = false; var c = Look.I.cam; c.transform.position = p; c.transform.LookAt(at); c.fieldOfView = fov; }

        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(3);
            log.AppendLine($"{SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {Screen.width}x{Screen.height} · lights {FindObjectsByType<Light>(FindObjectsSortMode.None).Length}");
            yield return Shot("00_title", 3);
            var g = Game.I; g.StartShift(); var car = g.car; car.control = false;
            var city = City.I; float P = City.P;
            // a long street through the middle, heading +z
            var start = new Vector3(3 * P - 1.9f, 0, 1 * P + 12); car.Place(start, Vector3.forward); ChaseCam.I.enabled = true; ChaseCam.I.Snap();
            yield return new WaitForSecondsRealtime(1f); Tele("settled");
            car.throttleIn = 1f; yield return new WaitForSecondsRealtime(3f); Tele("full throttle 3s");
            car.throttleIn = .6f; car.steerIn = .7f; yield return new WaitForSecondsRealtime(1.2f); Tele("turning");
            car.steerIn = 0; car.throttleIn = .25f;
            yield return Shot("01_chase", 1.0f);
            car.throttleIn = 0; car.brakeIn = 1; yield return new WaitForSecondsRealtime(2f); car.brakeIn = 0; Tele("braked");
            yield return Shot("01b_chase_still", 2);
            Hud.I.SetVisible(false);
            Cam(new Vector3(3 * P + 7.6f, 1.7f, 2 * P + 30), new Vector3(3 * P - 2, 4, 2 * P + 75)); yield return Shot("02_street");
            Cam(new Vector3(3 * P + 1.5f, .45f, 2 * P + 20), new Vector3(3 * P - 1, 2.5f, 2 * P + 70), 55); yield return Shot("03_puddles");
            Cam(new Vector3(2 * P + 2, 16, 2 * P + 2), new Vector3(2 * P + 60, 4, 2 * P + 30), 62); yield return Shot("04_junction");
            Cam(new Vector3(1 * P, 70, 1 * P), new Vector3(3.5f * P, 10, 3.5f * P), 62); yield return Shot("05_rooftops");
            Cam(new Vector3(2 * P - 2, 3.4f, 2 * P - 14), new Vector3(2 * P - 2, 10, 2 * P + 40), 60); yield return Shot("09_signs");
            var cp = car.transform.position; var cf = car.transform.forward; var cr = car.transform.right;
            Cam(cp + cf * 5.5f + cr * 3.2f + Vector3.up * 1.2f, cp + Vector3.up * .8f, 40); yield return Shot("06_cab");
            Cam(new Vector3(3 * P - 9, 1.6f, 3 * P - 9), new Vector3(3 * P + 30, 12, 3 * P + 30), 70); yield return Shot("08_corner");
            Hud.I.SetVisible(true);
            ChaseCam.I.enabled = true; car.control = false; car.Place(new Vector3(2 * P - 1.9f, 0, 2 * P + 20), Vector3.forward); ChaseCam.I.Snap();
            yield return new WaitForSecondsRealtime(1f); Tele("pre-flight");
            car.ToggleFlight(); car.SetAltitude(40); yield return new WaitForSecondsRealtime(5f); Tele("hover at 40");
            car.throttleIn = .7f; car.steerIn = .4f; yield return new WaitForSecondsRealtime(3f); Tele("flying forward + turn");
            car.steerIn = 0; car.throttleIn = .4f;
            yield return Shot("07_flight", 1.0f); Tele("after flight shot");
            File.WriteAllText(Path.Combine(dir, "capture_log.txt"), log.ToString());
            yield return new WaitForSecondsRealtime(1);
            Application.Quit();
        }
    }
}
