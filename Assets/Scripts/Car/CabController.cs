using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// The cab's driving and flying. Ground: the full <see cref="Vehicle"/> model (suspension, tyre slip, weight transfer);
    /// Space is the handbrake for drifts and a clean exit cashes in a mini-turbo. Flight: wheels retract, four thrusters
    /// hold an altitude target with PD control and level the body; steering banks it into the turn, throttle pitches the
    /// nose and pushes, momentum carries through. Gravity always acts, so every landing has weight.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CabController : MonoBehaviour
    {
        public Rigidbody rb; Cab cab; public Vehicle veh;
        public bool control = true, flying; public float fold;
        public float Speed => rb.linearVelocity.magnitude; public float SpeedKmh => Speed * 3.6f;
        public float boost = 1f, lift = 1f; public bool boosting; public float driftCharge; bool parked;
        public float nitroGain = 1, nitroBurn = 1, engineMul = 1, topMul = 1, gripMul = 1, driftChargeMul = 1, liftDrain = 1; public bool frozen;
        /// <summary>Feel events for the game layer: driftTier(k), driftBoost(k), land(impact; air seconds in .air), liftOn, liftOff, noCharge, boost.</summary>
        public System.Action<string, float> OnEvent; public float airTime, lastAir; int driftTier; bool wasBoosting; public bool drifting; public bool Airborne => !flying && fold < .1f && veh.Grounded == 0;
        public float throttleIn, steerIn, brakeIn; public bool driftIn, boostIn, climbIn, diveIn;
        float altTarget, driftTime; bool wasDrifting;
        static readonly Vector3[] Thrusters = { new(-.85f, .45f, 1.7f), new(.85f, .45f, 1.7f), new(-.85f, .45f, -1.65f), new(.85f, .45f, -1.65f) };

        public static CabController Attach(Cab c)
        {
            var rb = c.gameObject.AddComponent<Rigidbody>();
            // heavy saloon feel: more mass and yaw inertia, a higher centre of mass so it leans into corners
            Vehicle.SetupBody(rb, 1650, new Vector3(0, .56f, .05f), new Vector3(3700, 4600, 1150));
            var cc = c.gameObject.AddComponent<CabController>(); cc.rb = rb; cc.cab = c;
            var centres = new Vector3[4]; for (int i = 0; i < 4; i++) centres[i] = Cab.Wheel(i);
            // short, stiff travel so the body sits on its tyres and never sinks into the road (static ride: origin on the ground)
            // long soft travel: the body squats, dives and rolls on its springs (sag = m g / 4 / spring = .106 m at rest)
            float wr = Cab.WheelR; cc.veh = new Vehicle(rb, centres, .26f + wr - .106f); cc.veh.radius = wr; cc.veh.rest = .26f; cc.veh.spring = 38000; cc.veh.damperBump = 3300; cc.veh.damperRebound = 5400;
            cc.veh.antiRoll = 4200; cc.veh.maxSteer = 30; cc.veh.grip = 1.04f;
            // the wheel is turned, not snapped: lock builds over about half a second and unwinds a little quicker; less lock at speed
            cc.veh.steerRate = 62; cc.veh.steerReturn = 95; cc.veh.steerAtSpeed = .24f; cc.veh.steerSpeedRef = 36;
            for (int i = 0; i < 4; i++) cc.veh.wheels[i].visual = c.wheelPivot[i];
            var ex = c.gameObject.AddComponent<ExhaustDriver>();
            ex.systems = new[] { Steam.Exhaust(c.transform, new Vector3(-.42f, .3f, -2.28f)), Steam.Exhaust(c.transform, new Vector3(.42f, .3f, -2.28f)) };
            ex.throttle = () => cc.flying ? 0 : Mathf.Max(.15f, Mathf.Abs(cc.throttleIn));
            Crash.Attach(cc);
            return cc;
        }

        public void Place(Vector3 pos, Vector3 fwd)
        {
            rb.position = pos + Vector3.up * .02f; rb.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            transform.SetPositionAndRotation(rb.position, rb.rotation);
            rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; flying = false; fold = 0; veh.enabled = true;
        }
        public void Release() { control = false; throttleIn = steerIn = brakeIn = 0; driftIn = boostIn = climbIn = diveIn = false; }

        void ReadInput()
        {
            if (!control) return;
            float v = Input.GetAxisRaw("Vertical"); float h = Input.GetAxisRaw("Horizontal");
            throttleIn = Mathf.Max(0, v); brakeIn = Mathf.Max(0, -v); steerIn = h;
            driftIn = Input.GetKey(KeyCode.Space) && !flying; climbIn = Input.GetKey(KeyCode.Space) && flying; diveIn = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
            boostIn = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKeyDown(KeyCode.E)) ToggleFlight();
        }

        public void ToggleFlight()
        {
            if (!flying && lift > .15f) { flying = true; altTarget = transform.position.y + 6; Sfx.Play("lift"); OnEvent?.Invoke("liftOn", 0); }
            else if (!flying) { OnEvent?.Invoke("noCharge", 0); }
            else { flying = false; Sfx.Play("land"); OnEvent?.Invoke("liftOff", 0); }
        }
        public void SetAltitude(float y) { altTarget = y; }

        void Update() { ReadInput(); }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            fold = Mathf.MoveTowards(fold, flying ? 1 : 0, dt * 1.4f);
            if (frozen) { if (!rb.isKinematic) { rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, Vector3.zero, dt * 8); rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, Vector3.zero, dt * 8); } throttleIn = 0; steerIn = 0; brakeIn = 1; boostIn = false; driftIn = false;
                // once it has stopped, park it solid: nothing in the scene can nudge it
                if (!rb.isKinematic && rb.linearVelocity.sqrMagnitude < .04f) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.isKinematic = true; parked = true; } }
            else if (parked) { parked = false; rb.isKinematic = false; }
            boosting = boostIn && boost > .02f;
            if (boosting && !wasBoosting) OnEvent?.Invoke("boost", 0); wasBoosting = boosting;
            veh.engine = 16000 * engineMul; veh.topSpeed = 60 * topMul;   // ~215 km/h flat out, 0-100 in about 3.5 s veh.gripScale = gripMul;
            boost = Mathf.Clamp01(boost + (boosting ? -dt * .25f / nitroBurn : dt * .05f * nitroGain));
            veh.enabled = fold < .35f;
            if (flying || fold > .35f) Fly(dt); else Drive(dt);
            if (flying) { lift = Mathf.Max(0, lift - dt * .011f * liftDrain); if (lift <= 0) { flying = false; OnEvent?.Invoke("chargeOut", 0); } }
            else lift = Mathf.Min(1, lift + dt * .05f);
        }

        void Drive(float dt)
        {
            float vf = Vector3.Dot(rb.linearVelocity, transform.forward);
            veh.steer = steerIn; veh.boost = boosting ? 1 : 0; veh.handbrake = driftIn;
            if (brakeIn > 0 && vf < 1.5f) { veh.throttle = -brakeIn; veh.brakeIn = 0; }
            else { veh.throttle = throttleIn; veh.brakeIn = brakeIn; }
            veh.Step(dt);
            float slipAngle = Vector3.SignedAngle(transform.forward, Vector3.ProjectOnPlane(rb.linearVelocity, transform.up), transform.up);
            drifting = veh.Grounded >= 2 && rb.linearVelocity.magnitude > 10 && Mathf.Abs(slipAngle) > 12;
            if (drifting)
            {
                driftTime += dt * driftChargeMul; driftCharge = Mathf.Clamp01(driftTime / 2.4f);
                int tier = driftTime > 2.4f ? 3 : driftTime > 1.4f ? 2 : driftTime > .6f ? 1 : 0;
                if (tier > driftTier) { driftTier = tier; OnEvent?.Invoke("driftTier", tier); }
            }
            else if (wasDrifting)
            {
                if (driftTier > 0) { rb.AddForce(transform.forward * (3 + 3.5f * driftTier), ForceMode.VelocityChange); Sfx.Play("turbo"); OnEvent?.Invoke("driftBoost", driftTier); }
                driftTime = 0; driftCharge = 0; driftTier = 0;
            }
            // airtime and landings
            if (veh.Grounded == 0) airTime += dt;
            else { if (airTime > .25f) { lastAir = airTime; OnEvent?.Invoke("land", Mathf.Abs(Mathf.Min(0, rb.linearVelocity.y)) + airTime * 4); } airTime = 0; }
            wasDrifting = drifting;
            if (Vector3.Dot(transform.up, Vector3.up) < .1f && rb.linearVelocity.magnitude < 2) rb.AddTorque(transform.forward * 9000 * Mathf.Sign(Vector3.Dot(transform.right, Vector3.up)));
        }

        void Fly(float dt)
        {
            var up = transform.up; var g = -Physics.gravity.y;
            if (climbIn) altTarget += 17 * dt; if (diveIn) altTarget -= 22 * dt;
            altTarget = Mathf.Clamp(altTarget, 0, 320);
            float ground = Physics.Raycast(transform.position + Vector3.up * .5f, Vector3.down, out var gh, 400, ~(1 << 8 | 1 << 2), QueryTriggerInteraction.Ignore) ? gh.point.y : 0;
            if (altTarget < ground + 1.8f) altTarget = ground + 1.8f;
            float spool = Mathf.SmoothStep(0, 1, fold);
            var flatFwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            float vf = Vector3.Dot(rb.linearVelocity, flatFwd);
            float bank = -steerIn * 34 * Mathf.Clamp01(.3f + Mathf.Abs(vf) / 30);
            float pitch = throttleIn * 9 - brakeIn * 10;
            var desired = Quaternion.LookRotation(flatFwd, Vector3.up) * Quaternion.Euler(pitch, 0, bank);
            float vy = rb.linearVelocity.y; float err = altTarget - transform.position.y;
            float liftAcc = g + Mathf.Clamp(err * 3.2f - vy * 2.6f, -g * .9f, g * 1.6f);
            float total = rb.mass * liftAcc * spool / Mathf.Max(.4f, Vector3.Dot(up, Vector3.up));
            var dq = desired * Quaternion.Inverse(transform.rotation); dq.ToAngleAxis(out float ang, out var axis); if (ang > 180) ang -= 360;
            if (float.IsNaN(axis.x)) axis = Vector3.zero;
            var corr = axis * (ang * Mathf.Deg2Rad);
            var torque = corr * 9f - rb.angularVelocity * 3.2f; torque.y = 0;
            for (int i = 0; i < 4; i++) rb.AddForceAtPosition(up * total * .25f, transform.TransformPoint(Thrusters[i]));
            rb.AddTorque(torque * rb.mass * 1.6f * spool);
            float yawTarget = steerIn * Mathf.Lerp(1.8f, 1.1f, Mathf.Clamp01(Mathf.Abs(vf) / 70)); float yawRate = Vector3.Dot(rb.angularVelocity, Vector3.up);
            rb.AddTorque(Vector3.up * (yawTarget - yawRate) * rb.mass * 2.2f * spool);
            float top = 88 * (boosting ? 1.4f : 1f);
            float push = throttleIn * 21f * (boosting ? 1.9f : 1f) * Mathf.Clamp01(1.1f - vf / top) - brakeIn * 9f * Mathf.Clamp(vf / 8, -1, 1);
            rb.AddForce(flatFwd * push * rb.mass * spool);
            var hv = Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up); var side = Vector3.Project(hv, transform.right);
            rb.AddForce(-side * rb.mass * 1.1f * spool - hv * rb.mass * .08f * spool);
        }

        void LateUpdate()
        {
            if (cab == null) return;
            veh.UpdateVisuals(Mathf.SmoothStep(0, 1, fold));
            float thrust = flying ? Mathf.Clamp01(.35f + throttleIn + (climbIn ? .6f : 0)) : (boosting ? .6f : 0);
            cab.Visual(veh, Mathf.SmoothStep(0, 1, fold), veh.brakeIn > 0 && !flying, thrust);
        }

        void OnCollisionEnter(Collision c)
        {
            var h = Crash.Read(c, rb); float imp = c.impulse.magnitude / rb.mass;
            if (h.severity > 2.5f) { Sfx.Play("bump", Mathf.Clamp01(h.severity / 16f)); CamShake.Kick(Mathf.Clamp01(h.severity / 14f)); Game.I?.OnCrash(h.severity * 3); }
            Crash.I?.Feel(h);
            Run.I?.OnImpact(h, c);
            var other = c.rigidbody != null ? c.rigidbody.GetComponent<TrafficCar>() : null;
            if (other != null && h.closing > 1.5f) other.Hit(4 + h.closing * .6f);
        }
        float scrapeCd;
        void OnCollisionStay(Collision c)
        {
            // grinding along a wall or a barrier: a stream of sparks, a rasp, no damage unless it turns into a real hit
            if ((scrapeCd -= Time.fixedDeltaTime) > 0 || c.rigidbody != null || c.contactCount == 0) return;
            var h = Crash.Read(c, rb); if (h.scrape < 7 || Vector3.Dot(h.normal, Vector3.up) > .6f) return;
            scrapeCd = .07f; h.severity = 0; h.scrape *= 1.2f; Crash.I?.Feel(h); if (Random.value < .25f) Sfx.Play("bump", .15f, 1.6f);
        }
    }
}
