using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>Editor-only shortcuts for testing the on-foot depot without walking there by hand.</summary>
    public static class DepotPlaytest
    {
        static bool OnFootNow => Application.isPlaying && OnFoot.I != null && City.I != null;
        static void GoTo(string who, float dist)
        {
            foreach (var it in Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None))
            {
                if (it.who != who) continue;
                var p = it.transform.position; var f = it.transform.forward; f.y = 0; f.Normalize();
                OnFoot.I.Teleport(p + f * dist, Mathf.Atan2(-f.x, -f.z) * Mathf.Rad2Deg);
                OnFoot.I.Use(it); return;
            }
        }
        [MenuItem("Night Shift/Playtest/Depot: talk to Vell", true)] [MenuItem("Night Shift/Playtest/Depot: talk to Moss", true)] [MenuItem("Night Shift/Playtest/Depot: stand by the cab", true)]
        static bool Can() => OnFootNow;
        [MenuItem("Night Shift/Playtest/Depot: talk to Vell")] static void Vell() => GoTo("vell", 1.7f);
        [MenuItem("Night Shift/Playtest/Depot: talk to Moss")] static void Moss() => GoTo("moss", 1.7f);
        [MenuItem("Night Shift/Playtest/Depot: stand by the cab")] static void Cab()
        {
            foreach (var it in Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None))
                if (it.name == "Driver door") { var at = it.transform.position + it.transform.right * 3f - Vector3.up * .8f; OnFoot.I.Teleport(at, Mathf.Atan2(-it.transform.right.x, -it.transform.right.z) * Mathf.Rad2Deg); return; }
        }
        [MenuItem("Night Shift/Playtest/Drive: Halo Loop ramp")] static void Ramp()
        {
            if (!Application.isPlaying || Run.I == null || !Run.I.driving || City.I == null) return;
            var c = City.I; float inner = City.RingOffset - City.RingHalf - 5.5f;
            Run.I.car.Place(new Vector3(c.SizeX * .5f - 160, .1f, -inner), Vector3.right); ChaseCam.I.Snap();
        }
        [MenuItem("Night Shift/Playtest/Drive: Halo Loop corner")] static void Corner()
        {
            if (!Application.isPlaying || Run.I == null || !Run.I.driving || City.I == null) return;
            var c = City.I; Run.I.car.Place(new Vector3(c.SizeX * .5f + 300, City.RingY + .3f, -City.RingOffset), Vector3.right); Run.I.car.rb.linearVelocity = Vector3.right * 28; ChaseCam.I.Snap();
        }
        [MenuItem("Night Shift/Playtest/Depot: view the yard")] static void Yard() { if (OnFootNow) OnFoot.I.Teleport(City.I.DepotCabSpot + new Vector3(-9, 0, -6), 60); }
        [MenuItem("Night Shift/Playtest/Depot: view the street front")] static void Front() { if (OnFootNow) OnFoot.I.Teleport(new Vector3(84, .2f, 128), -100); }
        [MenuItem("Night Shift/Playtest/Depot: view the workshop")] static void Shop() { if (OnFootNow && City.I.DepotMarks.TryGetValue("moss", out var m)) OnFoot.I.Teleport(m.pos + new Vector3(4, 0, -5), -30); }
    }
}
