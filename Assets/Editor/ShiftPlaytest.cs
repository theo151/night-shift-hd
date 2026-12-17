using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Night Shift → Playtest: trigger the 5.0 systems on demand while playing in the Editor, so each one can be seen and
    /// tuned without waiting for its natural moment. Editor-only; nothing here ships in a build.
    /// </summary>
    public static class ShiftPlaytest
    {
        static bool Driving => Application.isPlaying && Run.I != null && Run.I.driving && Shift.I != null;

        
        
        
        [MenuItem("Night Shift/Playtest/Night Riders: the mirror", true)] [MenuItem("Night Shift/Playtest/Getaway: crew at the kerb", true)]
        [MenuItem("Night Shift/Playtest/One More Fare", true)] [MenuItem("Night Shift/Playtest/Fatigue +0.3", true)]
        [MenuItem("Night Shift/Playtest/Composure -2", true)] [MenuItem("Night Shift/Playtest/Meet quota", true)]
        [MenuItem("Night Shift/Playtest/Skip to the finale (Dawn Wave)", true)] [MenuItem("Night Shift/Playtest/End the night (Shift Receipt)", true)]
        static bool CanUse() => Driving;
        [MenuItem("Night Shift/Playtest/Night Riders: the mirror")] static void Mirror() => NightRiders.ForceMirror();
        [MenuItem("Night Shift/Playtest/Getaway: crew at the kerb")] static void Crew() => Getaway.Offer(Run.I);
        [MenuItem("Night Shift/Playtest/One More Fare")] static void OneMore() => Shift.I.OneMore();
        [MenuItem("Night Shift/Playtest/Fatigue +0.3")] static void Tired() => Shift.I.fatigue = Mathf.Clamp01(Shift.I.fatigue + .3f);
        [MenuItem("Night Shift/Playtest/Composure -2")] static void Shaken() => Shift.I.Composure(-2, "PLAYTEST");
        [MenuItem("Night Shift/Playtest/Meet quota")] static void Quota() { var S = Run.I.S; int need = Mathf.Max(0, S.Quota() - S.cash); S.cash += need; S.total += need; }
        [MenuItem("Night Shift/Playtest/Skip to the finale (Dawn Wave)")] static void Finale() { var r = Run.I; r.S.order[1] ??= "drowned"; r.S.order[2] ??= "stacks"; r.driving = false; r.StartDistrict(4); }
        [MenuItem("Night Shift/Playtest/End the night (Shift Receipt)")] static void End() => Run.I.EndRun("quit");

        // ---- the Wilds: jump the cab out to the land around the knot
        static bool InWilds => Driving && Wilds.World.Active;
        [MenuItem("Night Shift/Playtest/Wilds: west gate", true)] [MenuItem("Night Shift/Playtest/Wilds: west viaduct", true)]
        [MenuItem("Night Shift/Playtest/Wilds: outpost", true)] [MenuItem("Night Shift/Playtest/Wilds: the far highway", true)]
        static bool CanWild() => InWilds;
        static void OnRoad(int road, float along)
        {
            var w = Wilds.World.I; var rd = w.roads.list[Mathf.Clamp(road, 0, w.roads.list.Count - 1)];
            int i = Mathf.Clamp(Mathf.RoundToInt(along * (rd.p.Count - 1)), 0, rd.p.Count - 2);
            var p = rd.p[i] - rd.Right(i) * 1.9f + Vector3.up * .25f; var fwd = rd.Tangent(i);
            Run.I.car.Place(p, fwd); ChaseCam.I.Snap();
        }
        [MenuItem("Night Shift/Playtest/Wilds: west gate")] static void WildGate() => OnRoad(0, .01f);
        [MenuItem("Night Shift/Playtest/Wilds: west viaduct")] static void WildBridge()
        {
            var rd = Wilds.World.I.roads.list[0]; int i = rd.bridge.IndexOf(true);
            OnRoad(0, i < 0 ? .3f : Mathf.Max(0, i - 40) / (float)(rd.p.Count - 1));
        }
        [MenuItem("Night Shift/Playtest/Wilds: the far highway")] static void WildFar() => OnRoad(1, .72f);
        [MenuItem("Night Shift/Playtest/Wilds: outpost")] static void WildOutpost() => OnRoad(0, .96f);

        // ---- the city's new roads: the Spine, its helix, the car park
        static bool SpineReady => Driving && City.I != null && City.SpineOn;
        [MenuItem("Night Shift/Playtest/City: Spine helix entrance", true)] [MenuItem("Night Shift/Playtest/City: on the Spine", true)]
        [MenuItem("Night Shift/Playtest/City: car park", true)]
        static bool CanSpine() => SpineReady;
        static void Put(Vector3 p, Vector3 fwd) { Run.I.car.Place(p + Vector3.up * .3f, fwd); ChaseCam.I.Snap(); }
        [MenuItem("Night Shift/Playtest/City: Spine helix entrance")] static void SpineHelix()
        {
            var c = new Vector3((City.HelixBlock.x + .5f) * City.P, City.Kerb, (City.HelixBlock.y + .5f) * City.P);
            Put(new Vector3(City.HelixBlock.x * City.P + 4, 0, c.z - 22), Vector3.right);
        }
        [MenuItem("Night Shift/Playtest/City: on the Spine")] static void OnSpine() => Put(new Vector3(4.5f * City.P, City.SpineY, City.I.SpineZ + 2.1f), Vector3.right);
        [MenuItem("Night Shift/Playtest/City: car park")] static void CarPark() { var c = City.I.GarageCenter; Put(new Vector3(c.x + 9.6f, City.Kerb, c.z - 26), Vector3.forward); }

        // ---- look-dev: composed views of the land, and full-resolution frames into <project>/Captures
        [MenuItem("Night Shift/Look Dev/View: the knot from the hills", true)] [MenuItem("Night Shift/Look Dev/View: the viaduct", true)]
        [MenuItem("Night Shift/Look Dev/View: the outpost", true)] [MenuItem("Night Shift/Look Dev/View: basalt", true)]
        [MenuItem("Night Shift/Look Dev/View: toward the Spire", true)] [MenuItem("Night Shift/Look Dev/View: mountain road", true)]
        [MenuItem("Night Shift/Look Dev/Back to the cab", true)]
        static bool CanView() => Application.isPlaying && Wilds.World.Active;
        [MenuItem("Night Shift/Look Dev/View: the knot from the hills")] static void V0() => Wilds.World.I.Vista(0);
        [MenuItem("Night Shift/Look Dev/View: the viaduct")] static void V1() => Wilds.World.I.Vista(1);
        [MenuItem("Night Shift/Look Dev/View: the outpost")] static void V2() => Wilds.World.I.Vista(2);
        [MenuItem("Night Shift/Look Dev/View: basalt")] static void V3() => Wilds.World.I.Vista(3);
        [MenuItem("Night Shift/Look Dev/View: toward the Spire")] static void V4() => Wilds.World.I.Vista(4);
        [MenuItem("Night Shift/Look Dev/View: mountain road")] static void V5() => Wilds.World.I.Vista(5);
        [MenuItem("Night Shift/Look Dev/Back to the cab")] static void V6() => Wilds.World.I.EndVista();
        [MenuItem("Night Shift/Look Dev/Capture frame", true)] static bool CanCapture() => Application.isPlaying;
        [MenuItem("Night Shift/Look Dev/Capture frame")] static void Capture()
        {
            var dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Captures"));
            System.IO.Directory.CreateDirectory(dir);
            var file = System.IO.Path.Combine(dir, System.DateTime.Now.ToString("HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(file);
            Debug.Log("[Look Dev] captured " + file);
        }
    }
}
