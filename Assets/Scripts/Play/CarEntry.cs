using System.Collections;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Getting into the cab, in first person, as one continuous shot: you step to the driver's side, the canopy unlatches
    /// and rises on its strut, you duck in over the sill and settle into the seat, the canopy comes down and seals with a
    /// thunk, and the rain goes muffled. About three seconds; any key skips the end. The canopy is the cab model's own
    /// "Canopy"/"Glass" parts turned on a hinge at their front edge.
    /// </summary>
    public sealed class CarEntry : MonoBehaviour
    {
        /// <summary>True while the canopy is open (the rain mix treats you as outside).</summary>
        public static bool DoorOpen { get; private set; }
        public static bool Playing { get; private set; }

        public static void Play(CabController car, System.Action done)
        {
            var go = new GameObject("Car entry"); var e = go.AddComponent<CarEntry>(); e.StartCoroutine(e.Run(car, done));
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        IEnumerator Run(CabController car, System.Action done)
        {
            Playing = true;
            var cam = Look.I.cam.transform; var body = car.transform;
            if (OnFoot.I) OnFoot.I.Cinematic = true;
            // the hinge: the front edge of whatever forms the canopy
            Transform hinge = null; float openSign = 1;
            var parts = new System.Collections.Generic.List<Transform>();
            foreach (var t in body.GetComponentsInChildren<Transform>(true)) if (t.name == "Canopy" || t.name == "Glass") parts.Add(t);
            if (parts.Count > 0)
            {
                Bounds b = default; bool any = false;
                foreach (var p in parts) foreach (var r in p.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                if (any)
                {
                    var front = body.InverseTransformPoint(b.center); var ext = body.InverseTransformVector(b.extents);
                    hinge = new GameObject("Canopy hinge").transform; hinge.SetParent(parts[0].parent, false);
                    hinge.position = body.TransformPoint(new Vector3(0, front.y + Mathf.Abs(ext.y) * .8f, front.z + Mathf.Abs(ext.z) * .95f));
                    hinge.rotation = body.rotation;
                    foreach (var p in parts) p.SetParent(hinge, true);
                    // which way lifts the back of the canopy?
                    var rear = body.TransformPoint(new Vector3(0, front.y, front.z - Mathf.Abs(ext.z)));
                    var test = Quaternion.AngleAxis(30, body.right) * (rear - hinge.position);
                    openSign = test.y > (rear - hinge.position).y ? 1 : -1;
                }
            }
            Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;
            Vector3 Side() => body.TransformPoint(new Vector3(1.75f, 1.62f, -.25f));
            Quaternion LookAtCab() => Quaternion.LookRotation(body.TransformPoint(new Vector3(.2f, 1.05f, -.15f)) - Side(), Vector3.up);
            Vector3 Seat() => body.TransformPoint(Cab.Eye);
            Quaternion SeatLook() => Quaternion.LookRotation(body.TransformDirection(new Vector3(0, -.06f, 1)), body.up);

            float T = 0; bool skip = false;
            // 1 · step to the door
            while (T < .75f) { T += Time.deltaTime; float k = Ease(T / .75f); cam.SetPositionAndRotation(Vector3.Lerp(p0, Side(), k), Quaternion.Slerp(r0, LookAtCab(), k)); yield return null; }
            // 2 · the canopy rises
            DoorOpen = true; Sfx.PlayAt("doorOpen", body.position + body.up, .9f, 1, 18);
            T = 0; while (T < .7f) { T += Time.deltaTime; if (hinge) hinge.localRotation = Quaternion.AngleAxis(openSign * 48 * Ease(T / .7f), Vector3.right); cam.SetPositionAndRotation(Side() + Vector3.up * .03f * Mathf.Sin(T * 9), LookAtCab()); yield return null; }
            // 3 · duck in over the sill and settle (a dip on the way in, a small settle at the end)
            var a = Side(); var ra = LookAtCab();
            T = 0; while (T < 1.0f)
            {
                T += Time.deltaTime; float k = Ease(T / 1.0f);
                var pos = Vector3.Lerp(a, Seat(), k) + body.up * (.06f * Mathf.Sin(k * Mathf.PI)) - body.forward * (.12f * Mathf.Sin(k * Mathf.PI));   // in at head height, clear of the headrest
                cam.SetPositionAndRotation(pos, Quaternion.Slerp(ra, SeatLook(), Ease(T / .75f)));
                if (Input.anyKeyDown && T > .3f) skip = true;
                if (skip) break;
                yield return null;
            }
            if (car.TryGetComponent<Cab>(out var cab)) cab.Interior(true);
            // 4 · canopy down, sealed
            T = 0; while (T < .55f && !skip) { T += Time.deltaTime; if (hinge) hinge.localRotation = Quaternion.AngleAxis(openSign * 48 * (1 - Ease(T / .55f)), Vector3.right); cam.SetPositionAndRotation(Seat(), SeatLook()); yield return null; }
            if (hinge) hinge.localRotation = Quaternion.identity;
            Sfx.PlayAt("doorShut", body.position + body.up, 1, 1, 18); CamShake.Kick(.08f); DoorOpen = false;
            yield return new WaitForSeconds(skip ? 0 : .35f);
            if (OnFoot.I) OnFoot.I.Cinematic = false;
            Playing = false; done?.Invoke(); Destroy(gameObject);
        }
    }
}
