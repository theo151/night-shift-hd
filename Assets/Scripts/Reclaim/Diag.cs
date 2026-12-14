using System.Collections;
using System.Text;
using UnityEngine;
using NightShift;

namespace Reclaim
{
    /// <summary>-reclaimdiag: drives the cab like a player and measures body jitter and kerb strikes, then quits.</summary>
    public class Diag : MonoBehaviour
    {
        public class Hits : MonoBehaviour
        {
            public float worst; public int count; public StringBuilder log = new();
            void OnCollisionEnter(Collision c) { float v = c.relativeVelocity.magnitude; count++; if (v > worst) worst = v; if (log.Length < 2000) log.Append($"{c.gameObject.name}:{v:0.0} "); }
        }
        IEnumerator Start()
        {
            while (Game.I == null || !Game.I.prepared || Screens.I == null || Director.I == null || !Director.I.ready) yield return null;
            yield return new WaitForSecondsRealtime(3);
            Game.I.NewNight(0);
            yield return new WaitForSecondsRealtime(1.5f); Screens.I.SkipScene();
            yield return new WaitForSecondsRealtime(2);
            float t = 0; while (!Screens.I.HasScene && t < 100) { t += Time.unscaledDeltaTime; yield return null; }
            Screens.I.SkipScene(); yield return new WaitForSecondsRealtime(1.2f);
            Screens.I.PressFirst(); t = 0; while (!Run.I.driving && t < 12) { t += Time.unscaledDeltaTime; yield return null; }
            var car = Game.I.car; var v = car.veh;
            Debug.Log($"[Diag] interp={car.rb.interpolation} mass={car.rb.mass} spring={v.spring} bump={v.damperBump} reb={v.damperRebound} rest={v.rest} radius={v.radius} antiRoll={v.antiRoll} fixedDt={Time.fixedDeltaTime}");
            var hits = car.gameObject.AddComponent<Hits>();
            yield return Straight(car, "straight");
            // idle under player control (no keys pressed)
            car.Place(new Vector3(1 * City.P - 2.48f, .3f, 1 * City.P + 20), Vector3.forward); car.control = true; yield return new WaitForSeconds(1f);
            { float tt = 0, sy = 0, sr = 0, y0 = 0, y1 = 0; int nn = 0; Quaternion q0 = car.transform.rotation; var ls = new StringBuilder();
              while (tt < 3) { yield return new WaitForEndOfFrame(); tt += Time.deltaTime; float y = car.transform.position.y; if (nn > 2) { sy += Mathf.Abs(y - y1); sr += Quaternion.Angle(q0, car.transform.rotation); } if (nn < 30) ls.Append($"{y * 1000:0} "); y0 = y1; y1 = y; q0 = car.transform.rotation; nn++; }
              Debug.Log($"[Diag] idle/control: y motion {sy / nn * 1000:0.00} mm/frame, rotation {sr / nn:0.000} deg/frame, angVel {car.rb.angularVelocity.magnitude:0.000}, vel {car.rb.linearVelocity.magnitude:0.000} | y mm: {ls}"); }
            car.control = false;
            // kerb strikes at 20 and 45 degrees
            foreach (float ang in new[] { 20f, 45f, 80f })
            {
                var start = new Vector3(4 * City.P + 30, .3f, 5 * City.P + 0); var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                // road along z at x=4P; kerb at x=4P+Road on the +x side
                start.x = 4 * City.P + City.Road - 7f;
                car.Place(start, dir); car.control = false; yield return new WaitForSeconds(.5f);
                hits.worst = 0; hits.count = 0; hits.log.Clear(); int hull = Run.I.S.hull; float maxY = 0;
                t = 0; car.throttleIn = .8f; while (t < 3f) { t += Time.deltaTime; maxY = Mathf.Max(maxY, car.transform.position.y); yield return null; }
                car.throttleIn = 0;
                Debug.Log($"[Diag] kerb {ang}deg: worst impact {hits.worst:0.0} m/s over {hits.count} contacts, hull {hull}->{Run.I.S.hull}, maxY {maxY:0.00}, final x {car.transform.position.x - 4 * City.P:0.0} speed {car.Speed:0.0} | {hits.log}");
            }
            Debug.Log("[Diag] done"); Application.Quit();
        }
        IEnumerator Straight(CabController car, string label)
        {
            car.Place(new Vector3(1 * City.P - 2.48f, .3f, 1 * City.P + 20), Vector3.forward); car.control = false; yield return new WaitForSeconds(.6f);
            int events = 0; var sb = new StringBuilder(); System.Action<string, float> h = (e, k) => { events++; if (sb.Length < 300) sb.Append(e + ":" + k.ToString("0.0") + " "); }; car.OnEvent += h;
            car.throttleIn = .55f; float t = 0; var cam = Look.I.cam.transform;
            var frames = new StringBuilder(); float pz = 0, cz = 0; float sumRel = 0, maxRel = 0, sumY = 0, dtMin = 1, dtMax = 0, sumPitch = 0; int n = 0; Vector3 r0 = Vector3.zero; float y0 = 0, y1 = 0, pit0 = 0; var shell = typeof(Cab).GetField("shell", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Cab.I) as Transform; Vector2 s1 = Vector2.zero, s0 = Vector2.zero; float shellJerk = 0, shellMax = 0;
            while (t < 4f)
            {
                yield return new WaitForEndOfFrame(); t += Time.deltaTime;
                var se = shell.localEulerAngles; var sv = new Vector2(Mathf.DeltaAngle(0, se.x), Mathf.DeltaAngle(0, se.z));
                if (t > 1.5f) { float j = ((sv - s1) - (s1 - s0)).magnitude; shellJerk += j; shellMax = Mathf.Max(shellMax, j); } s0 = s1; s1 = sv;
                var rel = cam.InverseTransformPoint(car.transform.position); float y = car.transform.position.y; float pit = car.transform.eulerAngles.x;
                if (t > 1.5f) { float d = (rel - r0).magnitude; sumRel += d; maxRel = Mathf.Max(maxRel, d); sumY += Mathf.Abs((y - y1) - (y1 - y0)); sumPitch += Mathf.Abs(Mathf.DeltaAngle(pit0, pit)); dtMin = Mathf.Min(dtMin, Time.deltaTime); dtMax = Mathf.Max(dtMax, Time.deltaTime); n++; }
                if (t > 2f && t < 2.6f) frames.Append($"{Time.deltaTime * 1000:0}ms car {(car.transform.position.z - pz) / Time.deltaTime:0.0} cam {(cam.position.z - cz) / Time.deltaTime:0.0} rel {cam.InverseTransformPoint(car.transform.position).y * 1000:0}/{cam.InverseTransformPoint(car.transform.position).z * 1000:0}mm; ");
                pz = car.transform.position.z; cz = cam.position.z;
                r0 = rel; y0 = y1; y1 = y; pit0 = pit;
            }
            car.throttleIn = 0; car.OnEvent -= h;
            Debug.Log($"[Diag] {label}: speed {car.Speed:0.0}, car-in-camera motion {sumRel / n * 1000:0.0} mm/frame (max {maxRel * 1000:0}), vertical jerk {sumY / n * 1000:0.00} mm/frame, pitch change {sumPitch / n:0.000} deg/frame, dt {dtMin * 1000:0}-{dtMax * 1000:0} ms, events {events}, body-tilt jerk {shellJerk / n:0.000} deg/frame (max {shellMax:0.00}) {sb}");
        }
    }
}
