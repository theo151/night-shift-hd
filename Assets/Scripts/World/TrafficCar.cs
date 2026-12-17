using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// One AI car on the street grid, driven by the same <see cref="Vehicle"/> physics as the cab: pure-pursuit steering
    /// along lane waypoints (left-hand traffic, curved turns), cruise speed eased for corners, and a box-cast ahead that
    /// brakes for cars, the cab and people. Hit it and the AI lets go: it slides, spins and rocks on its suspension;
    /// a few seconds later it pulls itself back together, or respawns elsewhere if it ended up wrecked.
    /// </summary>
    public class TrafficCar : MonoBehaviour
    {
        public Vehicle veh; public Rigidbody rb; Traffic mgr;
        public int ai, aj, bi, bj; public readonly List<Vector3> path = new();
        public float cruise = 12, stunned; public bool speeder; float stuckT, honkT;
        public Vector3 halfExtents = new(.9f, .7f, 2.2f);

        public void Init(Traffic m, Vehicle v) { mgr = m; veh = v; rb = v.rb; }
        public void Hit(float seconds) { stunned = Mathf.Max(stunned, seconds); }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            var fwd = transform.forward; float v = Vector3.Dot(rb.linearVelocity, fwd);
            if (stunned > 0)
            {
                stunned -= dt; veh.throttle = 0; veh.steer = 0; veh.brakeIn = .15f; veh.handbrake = false; veh.Step(dt);
                if (stunned <= 0) Recover();
                return;
            }
            while (path.Count < 6) mgr.Extend(this);
            // drop waypoints we've passed
            while (path.Count > 1)
            {
                var to = path[0] - transform.position; to.y = 0;
                if (to.magnitude < 4.5f || Vector3.Dot(to, fwd) < 0 && to.magnitude < 10) path.RemoveAt(0); else break;
            }
            // pure pursuit
            float look = 6 + Mathf.Abs(v) * .45f; Vector3 target = path[path.Count - 1]; float acc = 0; var prev = transform.position;
            for (int k = 0; k < path.Count; k++) { acc += Vector3.Distance(prev, path[k]); prev = path[k]; if (acc >= look) { target = path[k]; break; } }
            var lt = transform.InverseTransformPoint(target);
            float angle = Mathf.Atan2(lt.x, Mathf.Max(lt.z, .1f)) * Mathf.Rad2Deg;
            veh.steer = Mathf.Clamp(angle / 28f, -1, 1);
            // corner speed: slow when the path ahead bends
            float bend = 0;
            if (path.Count >= 3) bend = Vector3.Angle(path[1] - path[0], path[2] - path[1]);
            float want = Mathf.Lerp(cruise, 6, Mathf.Clamp01(bend / 80f) * (acc < 25 ? 1 : 0)) * (Mathf.Abs(angle) > 35 ? .6f : 1);
            // look ahead for anything in the lane
            var origin = transform.position + Vector3.up * .8f + fwd * (halfExtents.z + .3f);
            if (Physics.BoxCast(origin, new Vector3(.8f, .5f, .3f), fwd, out var hit, transform.rotation, 16, 1 << 8 | 1 << 9 | 1 << 11, QueryTriggerInteraction.Ignore))
            {
                want = Mathf.Min(want, Mathf.Max(0, (hit.distance - 2.5f) * 1.3f));
                if (hit.distance < 6 && hit.collider.gameObject.layer == 8 && (honkT -= dt) < 0) { honkT = 4; Sfx.PlayAt("horn", transform.position, .25f); }
            }
            // people from events and fares have no collider: stop for anyone standing in the lane ahead
            for (int q = Peds.Loose.Count - 1; q >= 0; q--)
            {
                var lp = Peds.Loose[q]; if (lp == null || lp.t == null) { Peds.Loose.RemoveAt(q); continue; }
                if (!lp.t.gameObject.activeInHierarchy) continue;
                var d = lp.t.position - transform.position; if (d.sqrMagnitude > 22 * 22 || Mathf.Abs(d.y) > 2.5f) continue;
                float ahead = Vector3.Dot(d, fwd) - halfExtents.z, lat = Vector3.Dot(d, transform.right);
                if (ahead < -.5f || ahead > 18 || Mathf.Abs(lat) > halfExtents.x + 1.1f) continue;
                want = Mathf.Min(want, Mathf.Max(0, (ahead - 2.2f) * 1.3f));
                if (ahead < 7 && (honkT -= dt) < 0) { honkT = 5; Sfx.PlayAt("horn", transform.position, .2f); }
            }
            float err = want - v;
            veh.throttle = Mathf.Clamp(err * .35f, 0, 1); veh.brakeIn = err < -1.5f ? Mathf.Clamp01(-err * .25f) : 0; veh.handbrake = want < .5f && Mathf.Abs(v) < .6f;
            veh.Step(dt);
            // stuck or tipped: recover
            if ((Mathf.Abs(v) < .3f && want > 3) || Vector3.Dot(transform.up, Vector3.up) < .5f) stuckT += dt; else stuckT = 0;
            if (stuckT > 6) Recover();
        }

        void Recover()
        {
            bool wrecked = Vector3.Dot(transform.up, Vector3.up) < .6f || path.Count == 0 || Vector3.Distance(transform.position, path[0]) > 14 || stuckT > 6;
            stuckT = 0;
            if (wrecked) mgr.Respawn(this);
        }

        void OnCollisionEnter(Collision c)
        {
            float imp = c.impulse.magnitude / rb.mass;
            if (imp > 2f) { Hit(2.5f + imp * .5f); if (imp > 4) Sfx.PlayAt("bump", transform.position, Mathf.Clamp01(imp / 20f) * .6f); }
        }
    }
}
