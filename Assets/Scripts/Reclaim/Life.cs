using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using NightShift;
namespace Reclaim
{
    /// <summary>
    /// Puts the city's traffic where the player is. The game scatters its cars over the whole 1 km grid (one every few
    /// hundred metres of road), so the streets you are on look empty. Cars far away and out of sight are quietly respawned
    /// onto streets around the camera, which multiplies the traffic you actually see at no extra cost.
    /// </summary>
    public class Life : MonoBehaviour
    {
        static readonly FieldInfo carsF = typeof(Traffic).GetField("cars", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        int cursor; float next, report;
        void Update()
        {
            var tr = Traffic.I; var cam = Camera.main; if (tr == null || cam == null || carsF == null || Time.time < next) return;
            next = Time.time + .1f;
            var cp = cam.transform.position; if (cp.y > 120) return;
            if (!(carsF.GetValue(tr) is List<TrafficCar> cars) || cars.Count == 0) return;
            if (Time.time > report) { report = Time.time + 10; int near = 0; foreach (var q in cars) if (q && (q.transform.position - cp).magnitude < 250) near++; Debug.Log($"[Reclaim] traffic within 250 m: {near} of {cars.Count}"); }
            for (int n = 0; n < 4; n++)
            {
                cursor = (cursor + 1) % cars.Count; var c = cars[cursor]; if (c == null) continue;
                var d = c.transform.position - cp; d.y = 0; if (d.magnitude < 330) continue;
                bool seen = false; foreach (var r in c.GetComponentsInChildren<Renderer>()) if (r.isVisible) { seen = true; break; }
                if (seen) continue;
                for (int k = 0; k < 14; k++)
                {
                    tr.Respawn(c);
                    var e = c.transform.position - cp; e.y = 0; float m = e.magnitude;
                    if (m > 90 && m < 270) break;
                }
            }
        }
    }
}
