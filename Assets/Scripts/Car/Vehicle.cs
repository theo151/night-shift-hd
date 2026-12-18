using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Raycast-suspension vehicle on a free rigidbody: per-wheel spring + damper (compression / rebound), anti-roll bars,
    /// a Pacejka-style tyre curve on slip angle with a load-sensitive friction circle, engine force with a torque fall-off,
    /// brakes, handbrake (rear grip drops for drifts), rolling resistance, aero drag and downforce. Body roll, squat, dive
    /// and weight transfer all come out of the forces; nothing is faked on the visual. Shared by the cab and traffic.
    /// </summary>
    public class Vehicle
    {
        public class Wheel
        {
            public Vector3 mount;            // local position of the suspension top (at rest wheel centre = mount - up * rest)
            public bool front, driven; public float compression, lastCompression, load, spin, steerDeg; public bool grounded;
            public Vector3 contact, normal; public bool pavement; public float slip;
            public Transform visual;         // pivot moved to the wheel centre each frame
        }
        public Rigidbody rb; public Transform t; public Wheel[] wheels;
        // tuning
        public float radius = .37f, rest = .42f, spring = 46000, damperBump = 3600, damperRebound = 5200, antiRoll = 9000;
        public float engine = 9800, topSpeed = 48, brake = 15000, maxSteer = 32, grip = 1.15f, rearGripHandbrake = .42f;
        public float cdA = .62f, downforce = 1.9f, rolling = 160;
        public float steerRate = 140, steerReturn = 140, steerAtSpeed = .32f, steerSpeedRef = 42;
        public float slideGrip = 1, rearBrake = .7f;
        // inputs
        public float throttle, brakeIn, steer, boost; public bool handbrake;
        public bool enabled = true; public float gripScale = 1;
        public float SteerAngle { get; private set; }
        public int Grounded { get; private set; }
        public Vector3 LocalVel => t.InverseTransformDirection(rb.linearVelocity);
        static int mask = ~(1 << 8 | 1 << 2 | 1 << 9 | 1 << 11 | 1 << 12);

        public Vehicle(Rigidbody body, Vector3[] wheelCentres, float mountHeight)
        {
            rb = body; t = body.transform; wheels = new Wheel[wheelCentres.Length];
            for (int i = 0; i < wheels.Length; i++)
            {
                var c = wheelCentres[i];
                wheels[i] = new Wheel { mount = new Vector3(c.x, mountHeight, c.z), front = c.z > 0, driven = true };
            }
        }

        public static void SetupBody(Rigidbody rb, float mass, Vector3 com, Vector3 inertia)
        {
            rb.mass = mass; rb.linearDamping = .02f; rb.angularDamping = .25f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.maxAngularVelocity = 12;
            rb.automaticCenterOfMass = false; rb.centerOfMass = com; rb.automaticInertiaTensor = false; rb.inertiaTensor = inertia; rb.inertiaTensorRotation = Quaternion.identity;
        }

        public void ResetContact()
        {
            Grounded = 0;
            SteerAngle = 0;
            foreach (var wheel in wheels)
            {
                wheel.grounded = false;
                wheel.compression = wheel.lastCompression = wheel.load = wheel.slip = 0;
            }
        }

        static float Tyre(float slipAngle)
        {
            // sin(C * atan(B x - E (B x - atan(B x)))): peak near 7°, gentle fall-off past it
            const float B = 10f, C = 1.45f, E = .3f; float bx = B * slipAngle;
            return Mathf.Sin(C * Mathf.Atan(bx - E * (bx - Mathf.Atan(bx))));
        }

        public void Step(float dt, int layerMask = 0)
        {
            int m = layerMask != 0 ? layerMask : mask;
            var up = t.up; Grounded = 0;
            float speed = Vector3.Dot(rb.linearVelocity, t.forward);
            // speed-sensitive steering
            float steerTarget = steer * maxSteer * Mathf.Lerp(1f, steerAtSpeed, Mathf.Clamp01(Mathf.Abs(speed) / steerSpeedRef));
            bool centring = Mathf.Abs(steerTarget) < Mathf.Abs(SteerAngle) || Mathf.Sign(steerTarget) != Mathf.Sign(SteerAngle);
            SteerAngle = Mathf.MoveTowards(SteerAngle, steerTarget, dt * (centring ? steerReturn : steerRate) * Mathf.Lerp(1f, .6f, Mathf.Clamp01(Mathf.Abs(speed) / steerSpeedRef)));
            for (int i = 0; i < wheels.Length; i++)
            {
                var w = wheels[i]; w.lastCompression = w.compression;
                bool wasGrounded = w.grounded;
                var origin = t.TransformPoint(w.mount);
                float maxLen = rest + radius;
                if (enabled && Physics.Raycast(origin, -up, out var hit, maxLen, m, QueryTriggerInteraction.Ignore))
                {
                    w.grounded = true; Grounded++;
                    w.compression = Mathf.Clamp01((maxLen - hit.distance) / rest);
                    if (!wasGrounded)
                        w.lastCompression = Mathf.Clamp01(w.compression + Vector3.Dot(rb.GetPointVelocity(hit.point), up) * dt / rest);
                    w.contact = hit.point; w.normal = hit.normal;
                    w.pavement = City.I && hit.collider == City.I.Pavement;
                }
                else { w.grounded = false; w.compression = Mathf.MoveTowards(w.compression, 0, dt * 4); }
            }
            // anti-roll bars (pairs: 0/1 front, 2/3 rear)
            float arF = wheels.Length >= 2 ? (wheels[0].compression - wheels[1].compression) * antiRoll : 0;
            float arR = wheels.Length >= 4 ? (wheels[2].compression - wheels[3].compression) * antiRoll : 0;
            for (int i = 0; i < wheels.Length; i++)
            {
                var w = wheels[i]; if (!w.grounded) { w.load = w.slip = 0; continue; }
                float vel = (w.compression - w.lastCompression) * rest / dt;
                float damp = vel > 0 ? damperBump : damperRebound;
                float f = w.compression * rest * spring + vel * damp;
                f += (i == 0 ? arF : i == 1 ? -arF : i == 2 ? arR : -arR);
                f = Mathf.Max(0, f); w.load = f;
                rb.AddForceAtPosition(up * f, w.contact);
                // tyre axes
                var steerRot = w.front ? Quaternion.AngleAxis(SteerAngle, up) : Quaternion.identity;
                var fwd = Vector3.ProjectOnPlane(steerRot * t.forward, w.normal).normalized; var side = Vector3.Cross(w.normal, fwd).normalized;
                var pv = rb.GetPointVelocity(w.contact); float vf = Vector3.Dot(pv, fwd), vs = Vector3.Dot(pv, side);
                float alpha = Mathf.Atan2(vs, Mathf.Max(Mathf.Abs(vf), 1.5f));
                float mu = grip * gripScale * (w.front ? 1f : handbrake ? rearGripHandbrake * slideGrip : slideGrip);
                float fy = -Tyre(alpha) * mu * f;
                // longitudinal: drive, brake, handbrake, rolling
                float fx = 0;
                if (w.driven && throttle > 0) { float share = w.front ? .4f : .6f; fx += throttle * engine * (1 + boost * .8f) * share * .5f * Mathf.Clamp01(1.15f - Mathf.Abs(vf) / (topSpeed * (1 + boost * .3f))); }
                if (brakeIn > 0) fx += -Mathf.Sign(vf) * Mathf.Min(brake * (w.front ? .31f : .19f) * brakeIn, Mathf.Abs(vf) * rb.mass * .25f / dt);   // 62/38 front bias
                if (throttle < 0) fx += throttle * engine * .3f * (vf > -9 ? 1 : 0);      // reverse
                if (handbrake && !w.front) fx += -Mathf.Sign(vf) * Mathf.Min(mu * f * rearBrake, Mathf.Abs(vf) * rb.mass * .25f / dt);
                fx += -Mathf.Sign(vf) * Mathf.Min(rolling * .25f + Mathf.Abs(vf) * 6, Mathf.Abs(vf) * rb.mass * .25f / dt);
                // friction circle
                float maxF = mu * f * 1.05f; var tf = new Vector2(fx, fy);
                if (brakeIn > 0 && !handbrake) tf.x = Mathf.Clamp(tf.x, -maxF * .92f, maxF * .92f);   // ABS: the brakes stop short of locking
                if (tf.magnitude > maxF) { tf = tf.normalized * maxF; }
                w.slip = Mathf.Clamp01(Mathf.Abs(alpha) / .35f + (tf.magnitude >= maxF * .99f ? .3f : 0));
                rb.AddForceAtPosition(fwd * tf.x + side * tf.y, w.contact + up * .1f);
                w.spin += vf / radius * dt * Mathf.Rad2Deg; if (handbrake && !w.front) w.spin += 0;
            }
            // aero
            var v = rb.linearVelocity; float s2 = v.sqrMagnitude;
            rb.AddForce(-v.normalized * .5f * 1.2f * cdA * s2);
            if (Grounded > 0) rb.AddForce(-up * downforce * s2);
        }

        /// <summary>Place wheel visuals at their suspension-travel position.</summary>
        public void UpdateVisuals(float fold = 0)
        {
            foreach (var w in wheels)
            {
                if (w.visual == null) continue;
                float len = rest * (1 - w.compression);
                var lp = w.mount - Vector3.up * len;
                lp.y = Mathf.Lerp(lp.y, w.mount.y + .05f, fold); lp.x *= Mathf.Lerp(1, .82f, fold);
                w.visual.localPosition = lp;
            }
        }
    }
}
