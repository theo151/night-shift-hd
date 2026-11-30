using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Verification mode: NightShift.exe -nscapture &lt;folder&gt; walks the whole game (title, garage, crew, upgrades,
    /// a story scene, the brief, driving with the HUD, world views, flight, mod pick, the Salesman, the pit, results),
    /// saving screenshots with frame-time stats, then quits.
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
        public static void Begin(string dir) { var go = new GameObject("Capture"); DontDestroyOnLoad(go); var c = go.AddComponent<Capture>(); c.dir = dir; Directory.CreateDirectory(dir); c.StartCoroutine(c.Tour()); }

        IEnumerator Shot(string name, float settle = 2.5f)
        {
            float t = 0; int n = 0; float worst = 0;
            while (t < settle) { yield return null; t += Time.unscaledDeltaTime; n++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"), 1);
            log.AppendLine($"{name}: {n / settle:0.0} fps avg, worst frame {worst * 1000:0} ms, cam {Look.I.cam.transform.position}");
            yield return null; yield return null;
        }
        void Cam(Vector3 p, Vector3 at, float fov = 60) { ChaseCam.I.enabled = false; var c = Look.I.cam; c.transform.position = p; c.transform.LookAt(at); c.fieldOfView = fov; }
        void Note(string s) => log.AppendLine("  " + s);

        IEnumerator Tour()
        {
            yield return new WaitForSecondsRealtime(3);
            log.AppendLine($"{SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {Screen.width}x{Screen.height}");
            yield return Shot("00_title", 3);
            Screens.I.Garage(); yield return Shot("10_garage", 2);
            Screens.I.PressFirst();   // START THE NIGHT
            float wait = 0; while (Run.I == null || City.I == null || wait < 6) { wait += Time.unscaledDeltaTime; yield return null; }
            yield return Shot("13_story", 2);
            Screens.I.SkipScene(); yield return Shot("14_brief", 1.5f);
            Screens.I.PressFirst();   // DRIVE
            var R = Run.I; var car = R.car; var P = City.P;
            car.control = false; ChaseCam.I.enabled = true; ChaseCam.I.Snap();
            car.throttleIn = 1; yield return new WaitForSecondsRealtime(2.5f); car.throttleIn = .35f;
            Hud.I.Talk(Crew.OnShift.name + " // RADIO", Crew.OnShift.face.accent, Crew.OnShift.radio[0], Crew.OnShift.Portrait, 8);
            yield return Shot("01_chase", 1.2f);
            Note($"run: district {R.district} {R.theme.name} quota {R.quota} jobs {Jobs.I.board.Count} hull {R.hull}/{R.hullMax}");
            car.throttleIn = 0; car.brakeIn = 1; yield return new WaitForSecondsRealtime(1.5f); car.brakeIn = 0;
            Hud.I.Show(false);
            Cam(new Vector3(3 * P + 7.6f, 1.7f, 2 * P + 30), new Vector3(3 * P - 2, 4, 2 * P + 75)); yield return Shot("02_street");
            Cam(new Vector3(2 * P + 2, 16, 2 * P + 2), new Vector3(2 * P + 60, 4, 2 * P + 30), 62); yield return Shot("04_junction");
            Cam(new Vector3(1 * P, 70, 1 * P), new Vector3(3.5f * P, 10, 3.5f * P), 62); yield return Shot("05_rooftops");
            var cp = car.transform.position; var cf = car.transform.forward; var cr = car.transform.right;
            Cam(cp + cf * 5.5f + cr * 3.2f + Vector3.up * 1.2f, cp + Vector3.up * .8f, 40); yield return Shot("06_cab");
            Cam(cp - cf * 6.5f - cr * 2.5f + Vector3.up * 1.6f, cp + Vector3.up * .7f, 42); yield return Shot("06b_cab_rear");
            Hud.I.Show(true); ChaseCam.I.enabled = true; ChaseCam.I.Snap();
            car.ToggleFlight(); car.SetAltitude(36); yield return new WaitForSecondsRealtime(4f);
            car.throttleIn = .6f; car.steerIn = .3f; yield return new WaitForSecondsRealtime(2.5f); car.steerIn = 0;
            yield return Shot("07_flight", 1.0f);
            car.throttleIn = 0;
            // between districts
            R.EndDistrict(); yield return Shot("16_modpick", 1.5f);
            Screens.I.PressFirst(); yield return Shot("17_salesman", 1.5f);
            Screens.I.PressFirst(); yield return Shot("18_pit", 1.5f);
            Screens.I.Results(R, false); yield return Shot("19_results", 1.5f);
            Screens.I.Garage(); yield return null;
            Screens.I.GetType(); // crew + upgrades screens via the garage menu
            var m = FindFirstObjectByType<Menu>(); if (m != null && m.items.Count > 2) { m.items[1].act(); yield return Shot("11_crew", 1.2f); }
            Screens.I.Garage(); yield return null; m = FindFirstObjectByType<Menu>(); if (m != null && m.items.Count > 2) { m.items[2].act(); yield return Shot("12_upgrades", 1.2f); }
            File.WriteAllText(Path.Combine(dir, "capture_log.txt"), log.ToString());
            yield return new WaitForSecondsRealtime(1);
            Application.Quit();
        }
    }
}
