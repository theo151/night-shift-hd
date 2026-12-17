using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Depot life: a driver on their break doesn't stand on a spot. They drift between the places a break happens —
    /// the coffee corner, the vending machine, the TONIGHT board, their locker, a table — stay a while doing the idle
    /// that fits, and walk on. Walking speed matches the walk clip's own stride, so the feet never skate; they step
    /// round furniture with a short look-ahead and give up on a stop they can't reach. Talking to them stops them.
    /// </summary>
    public sealed class DepotStroll : MonoBehaviour
    {
        public readonly List<(Vector3 pos, float yaw, string group)> stops = new();
        HumanAnim anim; int at = -1; float wait, stuck, speed, turnBias; Vector3 home; bool walking;
        public static bool Hold;   // a conversation is on: everyone stays where they are
        /// <summary>Everyone in the depot (the cast and the player), so walkers give each other room.</summary>
        public static readonly List<Transform> People = new();
        float yieldT; bool polite;

        public void Init(float firstWait)
        {
            anim = GetComponent<HumanAnim>(); home = transform.position; wait = firstWait; polite = Random.value < .5f;
            speed = anim ? anim.NaturalSpeed("Walk") : 1.3f;
        }

        void Update()
        {
            if (!anim || stops.Count == 0) return;
            float dt = Time.deltaTime;
            if (Hold) { if (walking) { walking = false; anim.Set("Idle", 1); } return; }
            if (!walking)
            {
                if ((wait -= dt) > 0) return;
                int next; do next = Random.Range(0, stops.Count); while (next == at && stops.Count > 1);
                at = next; walking = true; stuck = 0; anim.Set("Walk", 1); return;
            }
            var target = stops[at].pos; var to = target - transform.position; to.y = 0;
            if (to.magnitude < .25f)
            {
                walking = false; wait = Random.Range(9f, 22f);
                transform.rotation = Quaternion.Euler(0, stops[at].yaw, 0);
                anim.Set(stops[at].group, 1); return;
            }
            var dir = to.normalized;
            // people first: their colliders are triggers, so look for them directly. Someone in the way ahead: the one
            // with the lower id waits a moment, the other steps round; nobody walks through anybody.
            var me = transform.position; bool personAhead = false;
            foreach (var other in People)
            {
                if (!other || other == transform) continue;
                var d = other.position - me; d.y = 0; float dist = d.magnitude;
                if (dist < .55f) { transform.position -= d.normalized * (.55f - dist) * .5f; }   // never overlap
                if (dist < 1.4f && Vector3.Dot(d / Mathf.Max(dist, .01f), dir) > .55f) personAhead = true;
            }
            if (personAhead)
            {
                yieldT += dt;
                if (yieldT < 1.2f && polite) { anim.Set("Idle", 1); return; }   // wait for them to pass
                if (turnBias == 0) turnBias = Random.value < .5f ? -1 : 1;
                dir = Quaternion.Euler(0, 60 * turnBias, 0) * dir;
                if (yieldT > 4) { walking = false; wait = Random.Range(2f, 4f); anim.Set("Idle", 1); yieldT = 0; return; }
            }
            else { if (yieldT > 0) anim.Set("Walk", 1); yieldT = 0; }
            // furniture: look ahead at knee, seat and chest height; step round whatever is there
            bool blocked = false; RaycastHit hit = default;
            foreach (float h in new[] { .28f, .55f, 1.05f })
                if (Physics.SphereCast(transform.position + Vector3.up * h, .26f, dir, out var hh, .95f, ~(1 << 8 | 1 << 2), QueryTriggerInteraction.Ignore) && hh.distance < to.magnitude) { blocked = true; hit = hh; break; }
            if (blocked)
            {
                if (turnBias == 0) turnBias = Random.value < .5f ? -1 : 1;
                dir = Quaternion.Euler(0, 55 * turnBias, 0) * dir;
                stuck += dt;
            }
            else { turnBias = 0; stuck = Mathf.Max(0, stuck - dt * .5f); }
            if (stuck > 3.5f) { walking = false; wait = Random.Range(2f, 5f); anim.Set("Idle", 1); return; }
            var want = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 240 * dt);
            // only step once roughly facing the way: no moonwalking sideways
            float facing = Mathf.Clamp01(Vector3.Dot(transform.forward, dir));
            transform.position += transform.forward * speed * facing * dt;
        }
    }
}
