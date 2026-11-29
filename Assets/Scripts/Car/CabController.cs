using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Arcade handling on a real rigidbody: four suspension rays hold the cab at ride height over kerbs and rooftops,
    /// the forward/lateral split gives grip (low rear grip while drifting; releasing the drift fires a mini-turbo), and
    /// flight folds the wheels into thrusters with altitude hold, climb/dive and banking. The physics body stays upright;
    /// pitch, roll and suspension bob are applied to the visual body only, so collisions stay predictable.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CabController : MonoBehaviour
    {
        public Rigidbody rb; Cab cab;
        public bool control = true, flying; public float fold;
        public float Speed => rb.linearVelocity.magnitude; public float SpeedKmh => Speed * 3.6f;
        public float boost = 1f, lift = 1f; public bool boosting; public float driftCharge;
        float steerVis, wheelDeg, bob, roll, pitch, yawRate; bool drifting; float driftTimer; bool grounded;
        public float throttleIn, steerIn, brakeIn; public bool driftIn, boostIn, climbIn, diveIn;
        const float RideH = 0f, TopSpeed = 46f, Accel = 15f, FlyTop = 55f;

        public static CabController Attach(Cab c)
        {
            var rb = c.gameObject.AddComponent<Rigidbody>();
            rb.mass = 1200; rb.linearDamping = 0; rb.angularDamping = 4; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.centerOfMass = new Vector3(0, .5f, 0);
            var cc = c.gameObject.AddComponent<CabController>(); cc.rb = rb; cc.cab = c; return cc;
        }

        public void Place(Vector3 pos, Vector3 fwd)
        {
            rb.position = pos + Vector3.up * RideH; rb.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            transform.SetPositionAndRotation(rb.position, rb.rotation);
            rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; flying = false; fold = 0;
        }

        void ReadInput()
        {
            if (!control) return;   // scripted (title, capture) or idle: inputs are set from outside
            float v = Input.GetAxisRaw("Vertical"); float h = Input.GetAxisRaw("Horizontal");
            throttleIn = Mathf.Max(0, v); brakeIn = Mathf.Max(0, -v); steerIn = h;
            driftIn = Input.GetKey(KeyCode.Space) && !flying; climbIn = Input.GetKey(KeyCode.Space) && flying; diveIn = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
            boostIn = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKeyDown(KeyCode.E)) ToggleFlight();
        }

        public void Release() { control = false; throttleIn = steerIn = brakeIn = 0; driftIn = boostIn = climbIn = diveIn = false; }

        public void ToggleFlight()
        {
            if (!flying && lift > .15f) { flying = true; rb.AddForce(Vector3.up * 7, ForceMode.VelocityChange); Sfx.Play("lift"); }
            else if (flying) { flying = false; Sfx.Play("land"); }
        }

        void Update() { ReadInput(); }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            fold = Mathf.MoveTowards(fold, flying ? 1 : 0, dt * 2.2f);
            var fwd = transform.forward; var right = transform.right; var v = rb.linearVelocity;
            float vf = Vector3.Dot(v, fwd), vl = Vector3.Dot(v, right);
            boosting = boostIn && boost > .02f;
            boost = Mathf.Clamp01(boost + (boosting ? -dt * .3f : dt * .08f));

            if (!flying) Ground(dt, fwd, right, v, vf, vl);
            else Fly(dt, fwd, right, v, vf, vl);
            if (flying) { lift = Mathf.Max(0, lift - dt * .012f); if (lift <= 0) flying = false; }
            else lift = Mathf.Min(1, lift + dt * .05f);
        }

        void Ground(float dt, Vector3 fwd, Vector3 right, Vector3 v, float vf, float vl)
        {
            // suspension: four rays at the wheel positions
            int hits = 0; float sumComp = 0; grounded = false;
            for (int i = 0; i < 4; i++)
            {
                var wp = transform.TransformPoint(new Vector3(Cab.Wheel(i).x, .9f, Cab.Wheel(i).z));
                if (Physics.Raycast(wp, Vector3.down, out var hit, 2.2f, ~(1 << 8 | 1 << 9), QueryTriggerInteraction.Ignore))
                {
                    float comp = .9f - hit.distance;   // positive when compressed (root sits at ground contact)
                    if (comp > -.25f) { hits++; sumComp += comp; }
                }
            }
            if (hits > 0)
            {
                grounded = true;
                float comp = sumComp / hits; float vy = rb.linearVelocity.y;
                float springAcc = comp * 140f - vy * 14f;
                rb.AddForce(Vector3.up * (springAcc + 9.81f * 1.6f) * rb.mass * hits / 4f);
                bob = Mathf.Lerp(bob, comp, dt * 10);
            }

            float steer = steerIn * Mathf.Lerp(1f, .35f, Mathf.Clamp01(Mathf.Abs(vf) / 40f));
            // drift: hold Space while turning at speed; let go to cash in the charge
            bool wantDrift = driftIn && Mathf.Abs(vf) > 11 && Mathf.Abs(steerIn) > .2f && grounded;
            if (wantDrift && !drifting) { drifting = true; driftTimer = 0; }
            if (drifting) { driftTimer += dt; driftCharge = Mathf.Min(1, driftTimer / 1.6f); }
            if (drifting && !wantDrift)
            {
                drifting = false;
                if (driftCharge > .35f) { rb.AddForce(fwd * (8 + 10 * driftCharge), ForceMode.VelocityChange); Sfx.Play("turbo"); }
                driftCharge = 0;
            }
            if (!grounded) { steer *= .3f; }

            float top = TopSpeed * (boosting ? 1.3f : 1f);
            float acc = 0;
            if (throttleIn > 0) acc = Accel * throttleIn * (1 - Mathf.Clamp01(vf / top)) * (boosting ? 1.8f : 1f);
            if (brakeIn > 0) acc = vf > 1 ? -28f * brakeIn : -9f * brakeIn * (1 + Mathf.Clamp01(-vf / 14f) * -1);
            if (throttleIn == 0 && brakeIn == 0) acc = -Mathf.Sign(vf) * Mathf.Min(Mathf.Abs(vf) / dt, 2.2f);
            if (grounded) vf += acc * dt;
            float grip = drifting ? 1.8f : 9f; if (!grounded) grip = .6f;
            vl *= Mathf.Exp(-grip * dt);
            // yaw
            float turn = steer * (drifting ? 2.1f : 1.55f) * Mathf.Clamp(vf / 7f, -1, 1);
            yawRate = Mathf.Lerp(yawRate, turn, dt * (drifting ? 6 : 9));
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0, yawRate * Mathf.Rad2Deg * dt, 0));
            if (drifting) vl += -steerIn * Mathf.Abs(vf) * .5f * dt;
            var nv = fwd * vf + right * vl; nv.y = rb.linearVelocity.y;
            rb.linearVelocity = nv;

            // visuals
            steerVis = Mathf.Lerp(steerVis, steerIn * 28, dt * 10);
            wheelDeg += vf * dt / .37f * Mathf.Rad2Deg;
            roll = Mathf.Lerp(roll, -steer * Mathf.Clamp01(Mathf.Abs(vf) / 30f) * (drifting ? 7 : 4), dt * 6);
            pitch = Mathf.Lerp(pitch, -acc * .12f, dt * 5);
        }

        void Fly(float dt, Vector3 fwd, Vector3 right, Vector3 v, float vf, float vl)
        {
            float top = FlyTop * (boosting ? 1.35f : 1f);
            float acc = throttleIn * 16f * (1 - Mathf.Clamp01(vf / top)) * (boosting ? 1.7f : 1f) - brakeIn * 18f * Mathf.Sign(vf);
            if (throttleIn == 0 && brakeIn == 0) acc = -vf * .4f;
            vf += acc * dt; vl *= Mathf.Exp(-3f * dt);
            float targetVy = (climbIn ? 11f : 0) - (diveIn ? 13f : 0);
            float vy = Mathf.Lerp(rb.linearVelocity.y, targetVy, dt * 2.5f);
            if (transform.position.y > 300 && vy > 0) vy = 0;
            float turn = steerIn * 1.25f;
            yawRate = Mathf.Lerp(yawRate, turn, dt * 4);
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0, yawRate * Mathf.Rad2Deg * dt, 0));
            rb.linearVelocity = fwd * vf + right * vl + Vector3.up * vy;
            rb.AddForce(Vector3.up * 9.81f * 1.6f * rb.mass);   // cancel gravity
            steerVis = Mathf.Lerp(steerVis, 0, dt * 4);
            roll = Mathf.Lerp(roll, -steerIn * 18, dt * 3);
            pitch = Mathf.Lerp(pitch, -vy * 1.4f - acc * .4f, dt * 3);
            bob = Mathf.Lerp(bob, Mathf.Sin(Time.time * 1.7f) * .06f, dt * 2);
        }

        void LateUpdate()
        {
            if (cab == null) return;
            cab.body.localPosition = new Vector3(0, -bob * .6f + (flying ? Mathf.Sin(Time.time * 2.1f) * .04f : 0), 0);
            cab.body.localRotation = Quaternion.Euler(pitch, 0, roll);
            float thrust = flying ? Mathf.Clamp01(throttleIn + (climbIn ? .6f : 0)) : (boosting ? .6f : 0);
            cab.Visual(wheelDeg, steerVis, Mathf.SmoothStep(0, 1, fold), brakeIn > 0 && !flying, thrust);
        }

        void OnCollisionEnter(Collision c)
        {
            float imp = c.relativeVelocity.magnitude;
            if (imp > 6) { Sfx.Play("bump", Mathf.Clamp01(imp / 30f)); CamShake.Kick(Mathf.Clamp01(imp / 25f)); Game.I?.OnCrash(imp); }
        }
    }
}
