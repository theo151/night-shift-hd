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
        float altTarget, driftTime, driftDirection, steering, driftBoostTime, driftBoostForce;
        bool wasDrifting, landing; float driftLatch, slideBlend;
        ParticleSystem spray;
        float sprayClock, curbSound;
        readonly float[] curbCooldown = new float[4];
        Collider pavement;
        Collider[] chassis;
        public float SlipAngle { get; private set; }
        public bool Landing => landing;
        static readonly Vector3[] Thrusters = { new(-.85f, .45f, 1.7f), new(.85f, .45f, 1.7f), new(-.85f, .45f, -1.65f), new(.85f, .45f, -1.65f) };

        public static CabController Attach(Cab c)
        {
            var rb = c.gameObject.AddComponent<Rigidbody>();
            // heavy saloon feel: more mass and yaw inertia, a higher centre of mass so it leans into corners
            Vehicle.SetupBody(rb, 1650, new Vector3(0, .56f, .05f), new Vector3(3700, 4600, 1150));
            var cc = c.gameObject.AddComponent<CabController>(); cc.rb = rb; cc.cab = c;
            cc.chassis = c.GetComponents<Collider>();
            var centres = new Vector3[4]; for (int i = 0; i < 4; i++) centres[i] = Cab.Wheel(i);
            // short, stiff travel so the body sits on its tyres and never sinks into the road (static ride: origin on the ground)
            // long soft travel: the body squats, dives and rolls on its springs (sag = m g / 4 / spring = .106 m at rest)
            float wr = Cab.WheelR;
            cc.veh = new Vehicle(rb, centres, .33f + wr - .13f)
            {
                radius = wr, rest = .33f, spring = 35000, damperBump = 3900, damperRebound = 5100,
                antiRoll = 5200, maxSteer = 34, grip = 1.28f, rearGripHandbrake = .5f, rearBrake = .38f, brake = 36000,
                steerRate = 200, steerReturn = 240, steerAtSpeed = .3f, steerSpeedRef = 46
            };
            rb.solverIterations = 10;
            rb.solverVelocityIterations = 4;
            for (int i = 0; i < 4; i++) cc.veh.wheels[i].visual = c.wheelPivot[i];
            var ex = c.gameObject.AddComponent<ExhaustDriver>();
            ex.systems = new[] { Steam.Exhaust(c.transform, new Vector3(-.42f, .3f, -2.28f)), Steam.Exhaust(c.transform, new Vector3(.42f, .3f, -2.28f)) };
            ex.throttle = () => cc.flying ? 0 : Mathf.Max(.15f, Mathf.Abs(cc.throttleIn));
            cc.spray = Steam.TyreSpray(c.transform);
            Crash.Attach(cc);
            SkidMarks.Attach(cc);
            return cc;
        }

        public void Place(Vector3 pos, Vector3 fwd)
        {
            if (parked) { parked = false; rb.isKinematic = false; }
            rb.position = pos + Vector3.up * .02f; rb.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            transform.SetPositionAndRotation(rb.position, rb.rotation);
            rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; flying = false; fold = 0; veh.enabled = true;
            flightProbeAt=0; flightClearance=100;
            veh.ResetContact();
            if (spray) spray.Clear();
            slideBlend = driftTime = driftCharge = airTime = lastAir = driftDirection = steering = driftBoostTime = SlipAngle = 0;
            driftTier = 0; wasDrifting = drifting = landing = false;
        }
        public void Release() { control = false; throttleIn = steerIn = brakeIn = 0; driftIn = boostIn = climbIn = diveIn = false; }

        void ReadInput()
        {
            if (!control || frozen) return;
            throttleIn = Controls.Throttle; brakeIn = Controls.Brake; steerIn = Controls.Steer;
            bool space = Controls.Drift; driftIn = space && !flying; climbIn = space && flying; diveIn = Controls.Dive;
            boostIn = Controls.Boost;
            if (Controls.FlightToggle) ToggleFlight();
        }

        public void ToggleFlight()
        {
            if (landing && lift > .15f) { landing = false; altTarget = transform.position.y + 4; Sfx.Play("lift", .65f); }
            else if (!flying && lift > .15f) { flying = true; altTarget = transform.position.y + 6; driftDirection = driftTime = driftCharge = driftBoostTime = 0; driftTier = 0; drifting = wasDrifting = false; Sfx.Play("lift"); OnEvent?.Invoke("liftOn", 0); }
            else if (!flying) { OnEvent?.Invoke("noCharge", 0); }
            else if (!landing) { landing = true; OnEvent?.Invoke("liftOff", 0); }
        }
        public void SetAltitude(float y) { altTarget = y; }

        void Update() { ReadInput(); }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            ConfigurePavementContact();
            fold = Mathf.MoveTowards(fold, flying ? 1 : 0, dt * 1.4f);
            if (frozen) { ParkForScene(); return; }
            else if (parked) { parked = false; rb.isKinematic = false; }
            boosting = boostIn && boost > .02f;
            if (boosting && !wasBoosting) OnEvent?.Invoke("boost", 0); wasBoosting = boosting;
            veh.engine = 18300 * engineMul; veh.topSpeed = 66 * topMul;
            veh.gripScale = gripMul;
            boost = Mathf.Clamp01(boost + (boosting ? -dt * .25f / nitroBurn : dt * .05f * nitroGain));
            veh.enabled = fold < .35f;
            WallGrip(dt);
            if (flying || fold > .35f) Fly(dt); else Drive(dt);
            if (flying && !landing) { lift = Mathf.Max(0, lift - dt * .011f * liftDrain); if (lift <= 0) { landing = true; OnEvent?.Invoke("chargeOut", 0); } }
            else if (!flying) lift = Mathf.Min(1, lift + dt * .05f);
        }

        // ---- wall riding: steer into a WallRide wall at speed and the mag-grip takes over: the cab rolls onto the wall,
        //      gravity pulls into the surface, and you ride it until you slow down, steer off, or the wall ends
        public bool wallRiding; float wallT, wallStyleT, wallLost; Vector3 wallN;
        static bool IsWall(RaycastHit h) => h.collider && h.collider.GetComponentInParent<WallRide>() != null;
        void WallGrip(float dt)
        {
            bool on = false; Vector3 n = Vector3.zero;
            var c = rb.worldCenterOfMass; float sp = Speed;
            if (!flying && sp > (wallRiding ? 9 : 11))
            {
                const int mask = 1 << 10;
                // under the wheels
                if (Physics.Raycast(c, -transform.up, out var down, 2.2f, mask, QueryTriggerInteraction.Ignore) && IsWall(down) && Vector3.Angle(down.normal, Vector3.up) > 12) { on = true; n = down.normal; }
                // or beside the cab, if you steer into it
                else for (int side = 1; side >= -1; side -= 2)
                {
                    if (Physics.Raycast(c, transform.right * side, out var h, 3.2f, mask, QueryTriggerInteraction.Ignore) && IsWall(h) && Vector3.Angle(h.normal, Vector3.up) > 35 && (wallRiding || steerIn * side > .2f))
                    { on = true; n = h.normal; break; }
                }
            }
            // a short grace so a seam or a bump doesn't drop you
            if (!on && !flying && wallRiding && wallLost < .14f && sp > 9) { wallLost += dt; on = true; n = wallN; } else if (on) wallLost = 0;
            if (on)
            {
                // Sample ahead along the pipe so the body starts banking before the centre crosses a seam.
                var lead = c + transform.forward * Mathf.Clamp(sp * .045f, .55f, 1.65f);
                if (Physics.Raycast(lead, -n, out var next, 3.2f, 1 << 10, QueryTriggerInteraction.Ignore)
                    && IsWall(next) && Vector3.Dot(next.normal, n) > .65f)
                    n = Vector3.Slerp(n, next.normal, .4f);
                wallN = Vector3.Slerp(wallRiding ? wallN : transform.up, n, 1 - Mathf.Exp(-dt * 17));
                rb.useGravity = false;
                rb.AddForce(-wallN * 9.81f * 1.7f, ForceMode.Acceleration);
                // roll the cab onto the wall: its up follows the wall's normal, with damping
                var axis = Vector3.Cross(transform.up, wallN); var w = rb.angularVelocity;
                rb.AddTorque(axis * 34 - Vector3.ProjectOnPlane(w, transform.up) * 7, ForceMode.Acceleration);
                // Limit closing speed independently of the tangential speed, even on a steep approach.
                var v = rb.linearVelocity; float away = Vector3.Dot(v, wallN);
                if (away > 0) v -= wallN * away * .6f;
                else if (away < -1.5f)
                {
                    var tangent = Vector3.ProjectOnPlane(v, wallN);
                    float carry = Mathf.Min(sp * .97f, tangent.magnitude + 2f);
                    v = tangent.normalized * carry - wallN * 1.5f;
                }
                rb.linearVelocity = v;
                if (!wallRiding) { Controls.Rumble(.4f, .3f, .2f); Sfx.Play("land", .4f, 1.2f); }
                wallT += dt; wallStyleT += dt;
                if (wallStyleT > .5f) { wallStyleT = 0; OnEvent?.Invoke("wallride", wallT); }
            }
            else
            {
                if (!rb.useGravity) rb.useGravity = true;
                if (wallRiding && wallT > .6f) OnEvent?.Invoke("wallrideEnd", wallT);
                wallT = 0; wallLost = 0;
            }
            wallRiding = on;
        }

        public void ParkForScene()
        {
            frozen = true;
            throttleIn = steerIn = brakeIn = 0;
            driftIn = boostIn = climbIn = diveIn = false;
            boosting = false;
            if (parked) return;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            parked = true;
        }

        public void ResumeFromScene()
        {
            frozen = false;
            if (!parked) return;
            parked = false;
            rb.isKinematic = false;
        }

        void ConfigurePavementContact()
        {
            var surface = City.I ? City.I.Pavement : null;
            if (surface == pavement) return;
            pavement = surface;
            if (!pavement) return;
            // The wheel queries still see the bevel. The car's low collision boxes must not catch its edge
            // before the leading wheels reach the ramp, especially on a diagonal approach.
            foreach (var part in chassis) Physics.IgnoreCollision(part, pavement);
        }

        void Drive(float dt)
        {
            float vf = Vector3.Dot(rb.linearVelocity, transform.forward);
            float speed = Mathf.Abs(vf);
            float response = Mathf.Lerp(14, 8, Mathf.InverseLerp(18, 60, speed));
            steering = Mathf.Lerp(steering, steerIn, 1 - Mathf.Exp(-response * dt));
            veh.steer = steering; veh.boost = boosting ? 1 : 0;
            bool requestingSlide = driftIn && vf > 8 && !frozen;
            // the brake flick: at speed, a stab of brake with the wheel turned and the throttle still in throws the tail out too
            bool brakeFlick = !frozen && driftDirection == 0 && vf > 14 && brakeIn > .45f && throttleIn > .3f && Mathf.Abs(steerIn) > .45f;
            if ((requestingSlide || brakeFlick) && driftDirection == 0 && Mathf.Abs(steerIn) > .12f)
            {
                driftLatch = .5f;
                // the flick: a tap of the handbrake with lock on snaps the tail out right away
                driftDirection = Mathf.Sign(steerIn);
                rb.AddTorque(transform.up * driftDirection * Mathf.Lerp(1.4f, 2.3f, Mathf.InverseLerp(10, 40, speed)), ForceMode.VelocityChange);
                Controls.Rumble(.25f, .1f, .1f);
            }
            // a drift holds on throttle after the tap; lift off or counter-steer hard to straighten up
            driftLatch = Mathf.Max(0, driftLatch - dt);
            bool holding = driftDirection != 0 && (wasDrifting || driftLatch > 0) && throttleIn > .25f && steerIn * driftDirection > -.75f;
            bool sliding = requestingSlide || holding;
            veh.handbrake = requestingSlide;
            // the rear stays light for as long as the slide is held, so a drift doesn't die the moment the handbrake comes up
            veh.slideGrip = Mathf.MoveTowards(veh.slideGrip, sliding ? .68f : 1, dt * (sliding ? 6 : 2.5f));
            if (brakeIn > 0 && vf < 1.5f) { veh.throttle = -brakeIn; veh.brakeIn = 0; }
            else { veh.throttle = sliding ? Mathf.Max(throttleIn, .4f) : throttleIn; veh.brakeIn = brakeFlick || sliding ? 0 : brakeIn; }
            veh.Step(dt);
            // drag flaps: above town speed the brake pedal also opens the body's air brakes, so you can stop in time
            if (!sliding && brakeIn > 0 && vf > 4 && veh.Grounded >= 2)
                rb.AddForce(-Vector3.ProjectOnPlane(rb.linearVelocity, transform.up).normalized * brakeIn * Mathf.Lerp(2.5f, 7.5f, Mathf.InverseLerp(8, 45, vf)), ForceMode.Acceleration);
            slideBlend = Mathf.MoveTowards(slideBlend, sliding ? 1 : 0, dt * (sliding ? 10 : 4));
            ArcadeGrip(dt, vf, sliding);
            curbSound = Mathf.Max(0, curbSound - dt);
            // One impulse per tyre crossing, proportional to speed across the kerb, not along it.
            for (int i = 0; i < veh.wheels.Length; i++)
            {
                curbCooldown[i] = Mathf.Max(0, curbCooldown[i] - dt);
                var wheel = veh.wheels[i];
                if (!wheel.grounded || !wheel.pavement || wheel.normal.y >= .995f || curbCooldown[i] > 0) continue;
                var outwards = Vector3.ProjectOnPlane(wheel.normal, Vector3.up).normalized;
                float approach = -Vector3.Dot(rb.GetPointVelocity(wheel.contact), outwards);
                float hit = Mathf.InverseLerp(.7f, 10f, Mathf.Abs(approach));
                if (hit <= 0) continue;
                curbCooldown[i] = .18f;
                float kick = (approach > 0 ? 1 : -.48f) * hit;
                rb.AddForceAtPosition(Vector3.up * (rb.mass * .105f * kick), wheel.contact, ForceMode.Impulse);
                if (curbSound > 0) continue;
                Sfx.Play("kerb", .32f + .45f * hit, wheel.front ? 1.06f : .91f);
                Controls.Rumble(.14f * hit, .35f * hit, .08f);
                CamShake.Kick(.055f * hit);
                curbSound = .075f;
            }
            SlipAngle = Vector3.SignedAngle(transform.forward, Vector3.ProjectOnPlane(rb.linearVelocity, transform.up), transform.up);
            if (veh.Grounded >= 2 && vf > 5 && !frozen)
            {
                // the drift angle is yours to steer: lock into the turn opens it up, counter-steer tightens it
                float into = Mathf.Max(0, steerIn * driftDirection), counter = Mathf.Max(0, -steerIn * driftDirection);
                float angle = 30 + 16 * into - 18 * counter + 6 * throttleIn;
                float targetSlip = sliding ? -driftDirection * angle : 0;
                float steeringYaw = steering * Mathf.Lerp(1.65f, .87f, Mathf.InverseLerp(11, 61, speed));
                if (sliding) steeringYaw *= .3f;
                float catchSlip = (SlipAngle - targetSlip) * .095f;
                float targetYaw = Mathf.Clamp(steeringYaw + catchSlip, -1.9f, 1.9f);
                float yaw = Vector3.Dot(rb.angularVelocity, transform.up);
                float stability = sliding || wasDrifting ? 17f : Mathf.Lerp(4, 10, Mathf.InverseLerp(9, 48, speed));
                // keep the speed up through a slide instead of bleeding it all into the tyres
                if (sliding && throttleIn > 0) rb.AddForce(Vector3.ProjectOnPlane(rb.linearVelocity, transform.up).normalized * throttleIn * 5.5f, ForceMode.Acceleration);
                rb.AddTorque(transform.up * Mathf.Clamp((targetYaw - yaw) * stability, -21f, 21f), ForceMode.Acceleration);
            }
            bool controlledSlide = veh.Grounded >= 2 && vf > 4 && rb.linearVelocity.magnitude > 11 && Mathf.Abs(SlipAngle) is > 12 and < 68;
            drifting = controlledSlide && (sliding || wasDrifting);
            if (drifting)
            {
                driftTime += dt * driftChargeMul * Mathf.Lerp(.65f, 1.25f, Mathf.InverseLerp(12, 38, Mathf.Abs(SlipAngle)));
                driftCharge = Mathf.Clamp01(driftTime / 2.0f);
                int tier = driftTime > 2.0f ? 3 : driftTime > 1.1f ? 2 : driftTime > .45f ? 1 : 0;
                if (tier > driftTier) { driftTier = tier; OnEvent?.Invoke("driftTier", tier); }
            }
            else if (wasDrifting)
            {
                if (!requestingSlide && driftTier > 0 && veh.Grounded >= 2 && vf > 6 && Mathf.Abs(SlipAngle) < 20)
                {
                    driftBoostTime = .38f + .14f * driftTier;
                    driftBoostForce = 9 + 4.5f * driftTier; Controls.Rumble(.2f + .15f * driftTier, .4f, .25f);
                    Sfx.Play("turbo", .65f + .1f * driftTier);
                    OnEvent?.Invoke("driftBoost", driftTier);
                }
                driftTime = 0; driftCharge = 0; driftTier = 0;
            }
            if (!sliding && !drifting) driftDirection = 0;
            if (driftBoostTime > 0 && !frozen)
            {
                driftBoostTime -= dt;
                if (veh.Grounded >= 2) rb.AddForce(transform.forward * driftBoostForce * Mathf.Clamp01(driftBoostTime * 5), ForceMode.Acceleration);
            }
            // airtime and landings
            if (veh.Grounded == 0) airTime += dt;
            else { if (airTime > .25f) { lastAir = airTime; OnEvent?.Invoke("land", Mathf.Abs(Mathf.Min(0, rb.linearVelocity.y)) + airTime * 4); } airTime = 0; }
            wasDrifting = drifting;
            if (Vector3.Dot(transform.up, Vector3.up) < .1f && rb.linearVelocity.magnitude < 2) rb.AddTorque(transform.forward * 9000 * Mathf.Sign(Vector3.Dot(transform.right, Vector3.up)));
        }

        /// <summary>
        /// The arcade layer on top of the tyre model: the momentum is carried round with the nose, so a turn goes where
        /// you point it instead of washing wide. In a slide the momentum follows the nose only slowly; that lag is the drift.
        /// </summary>
        void ArcadeGrip(float dt, float vf, bool sliding)
        {
            if (veh.Grounded < 3 || wallRiding || frozen || vf < 2) return;
            var up = transform.up; var v = rb.linearVelocity;
            var planar = Vector3.ProjectOnPlane(v, up); float sp = planar.magnitude; if (sp < 2) return;
            var head = Vector3.ProjectOnPlane(transform.forward, up).normalized;
            // Ease grip back over a quarter second when the driver lifts or countersteers.
            float gripRate = Mathf.Lerp(6.5f, 3.2f, Mathf.InverseLerp(10, 60, sp));
            float rate = Mathf.Lerp(gripRate, Mathf.Lerp(.9f, 1.7f, throttleIn), slideBlend);
            var dir = Vector3.RotateTowards(planar / sp, head, rate * dt, 0);
            float keep = sliding || drifting ? 1 - dt * .05f : 1;
            rb.linearVelocity = v - planar + dir * sp * keep;
        }

        public const float CruiseAirSpeed = 30f, BoostAirSpeed = 42f;
        float flightProbeAt, flightClearance = 100f;

        void Fly(float dt)
        {
            var g = -Physics.gravity.y;
            if (!landing && climbIn) altTarget += 16 * dt;
            if (!landing && diveIn) altTarget -= 18 * dt;
            altTarget = Mathf.Clamp(altTarget, 0, 320);
            const int landingSurfaces = (1 << 0) | (1 << 10);
            var altitudeProbe = transform.position + Vector3.up * .5f;
            float ground = Physics.Raycast(altitudeProbe, Vector3.down, out var gh, 400, landingSurfaces, QueryTriggerInteraction.Ignore) ? gh.point.y : 0;
            float height = transform.position.y - ground;
            if (landing && height < .51f && rb.linearVelocity.y < .35f)
            {
                landing = flying = false;
                fold = Mathf.Min(fold, .28f);
                Sfx.Play("land");
                return;
            }
            float spool = Mathf.SmoothStep(0, 1, fold);
            var flatFwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            flatFwd = flatFwd.sqrMagnitude > .005f ? flatFwd.normalized : Vector3.Cross(transform.right, Vector3.up).normalized;
            float vf = Vector3.Dot(rb.linearVelocity, flatFwd);
            float bank = -steerIn * (landing ? 12 : 41) * Mathf.Clamp01(.24f + Mathf.Abs(vf) / 38);
            float pitch = landing ? -4 : throttleIn * 12 - brakeIn * 14;
            var desired = Quaternion.LookRotation(flatFwd, Vector3.up) * Quaternion.Euler(pitch, 0, bank);
            float vy = rb.linearVelocity.y;
            float targetHeight = landing ? ground + .19f : Mathf.Max(altTarget, ground + 1.85f);
            float targetVertical = Mathf.Clamp((targetHeight - transform.position.y) * 1.7f, landing ? -Mathf.Lerp(1.25f, 20, Mathf.InverseLerp(2, 30, height)) : -18, 17);
            float liftAcc = g + Mathf.Clamp((targetVertical - vy) * 4.3f, -g * .95f, g * 1.7f);
            float total = rb.mass * liftAcc * spool;
            var dq = desired * Quaternion.Inverse(transform.rotation); dq.ToAngleAxis(out float ang, out var axis); if (ang > 180) ang -= 360;
            if (float.IsNaN(axis.x)) axis = Vector3.zero;
            var corr = axis * (ang * Mathf.Deg2Rad);
            var torque = corr * 9f - rb.angularVelocity * 3.2f; torque.y = 0;
            for (int i = 0; i < 4; i++) rb.AddForceAtPosition(Vector3.up * total * .25f, transform.TransformPoint(Thrusters[i]));
            rb.AddTorque(torque * rb.mass * 1.6f * spool);
            float yawTarget = steerIn * Mathf.Lerp(1.8f, 1.1f, Mathf.Clamp01(Mathf.Abs(vf) / 70)); float yawRate = Vector3.Dot(rb.angularVelocity, Vector3.up);
            rb.AddTorque(Vector3.up * (yawTarget - yawRate) * rb.mass * 2.2f * spool);
            var horizontal = Vector3.ProjectOnPlane(rb.linearVelocity,Vector3.up);
            float speed = horizontal.magnitude;
            float cap = boosting ? BoostAirSpeed : CruiseAirSpeed;
            if (Time.fixedTime >= flightProbeAt)
            {
                flightProbeAt = Time.fixedTime + .085f;
                var path = speed>3 ? horizontal/speed : flatFwd;
                float distance = Mathf.Max(8,speed*speed/37+3);
                flightClearance = 100;
                if (Physics.SphereCast(rb.position+Vector3.up*.98f,1.03f,path,out var ahead,distance,
                    1<<10,QueryTriggerInteraction.Ignore)
                    && Vector3.Dot(ahead.normal,path)<-.32f
                    && !ahead.collider.GetComponent<PavementSurface>())
                    flightClearance=ahead.distance;
            }
            cap = Mathf.Min(cap,Mathf.Sqrt(30f*Mathf.Max(0,flightClearance-2.2f)));
            float target = landing ? 0 : throttleIn * cap;
            float push = Mathf.Clamp((target - vf) * (landing ? 1.3f : 1.0f),-18,boosting?19:12);
            var side = Vector3.Project(horizontal,transform.right);
            var acceleration=flatFwd*push-side*Mathf.Lerp(2.45f,1.5f,Mathf.Abs(steerIn))
                -horizontal*(brakeIn*(landing?1.25f:1.8f));
            rb.AddForce(acceleration * rb.mass * spool);
        }

        void LateUpdate()
        {
            if (cab == null || GarageStudio.Presenting) return;
            veh.UpdateVisuals(Mathf.SmoothStep(0, 1, fold));
            UpdateSpray();
            float thrust = flying ? Mathf.Clamp01(.35f + throttleIn + (climbIn ? .6f : 0)) : (boosting ? .6f : 0);
            cab.Visual(veh, Mathf.SmoothStep(0, 1, fold), veh.brakeIn > 0 && !flying, thrust);
        }

        void UpdateSpray()
        {
            sprayClock -= Time.deltaTime;
            if (!spray || sprayClock > 0 || flying || Speed < 9 || veh.Grounded < 2) return;
            sprayClock = .067f;
            float speed = Mathf.InverseLerp(9, 55, Speed);
            var wake = -rb.linearVelocity * .065f;
            foreach (var wheel in veh.wheels)
            {
                if (!wheel.grounded || wheel.front) continue;
                var drop = new ParticleSystem.EmitParams
                {
                    position = wheel.contact + Vector3.up * .10f,
                    velocity = wake + Vector3.up * (.8f + speed * 1.5f)
                        + transform.right * (wheel.mount.x * (.95f + wheel.slip * 1.95f)),
                    startSize = .14f + speed * .17f + wheel.slip * .18f,
                    rotation = Random.Range(-150f, 150f)
                };
                spray.Emit(drop, 1 + Mathf.RoundToInt(wheel.slip * 2));
            }
        }

        void OnCollisionEnter(Collision c)
        {
            if (frozen) return;
            if (c.collider.TryGetComponent<PavementSurface>(out _))
            {
                if (curbSound == 0 && c.impulse.sqrMagnitude > 700f * 700f)
                {
                    Sfx.Play("kerb", Mathf.Clamp(c.impulse.magnitude / 9000, .15f, .7f));
                    curbSound = .26f;
                }
                return;
            }
            var h = Crash.Read(c, rb);
            if (h.severity > 2.5f) { Sfx.PlayImpact(h.severity, h.closing, h.immovable); CamShake.Kick(Mathf.Clamp01(h.severity / 14f)); Game.I?.OnCrash(h.severity * 3); }
            Crash.I?.Feel(h);
            Run.I?.OnImpact(h, c);
            var other = c.rigidbody != null ? c.rigidbody.GetComponent<TrafficCar>() : null;
            if (other != null && h.closing > 1.5f) other.Hit(4 + h.closing * .6f);
        }
        float scrapeCd;
        void OnCollisionStay(Collision c)
        {
            // grinding along a wall or a barrier: a stream of sparks, a rasp, no damage unless it turns into a real hit
            if ((scrapeCd -= Time.fixedDeltaTime) > 0 || frozen || c.rigidbody != null || c.contactCount == 0 || c.collider.TryGetComponent<PavementSurface>(out _)) return;
            var h = Crash.Read(c, rb); if (h.scrape < 7 || Vector3.Dot(h.normal, Vector3.up) > .6f) return;
            scrapeCd = .07f; h.severity = 0; h.scrape *= 1.2f; Crash.I?.Feel(h); if (Random.value < .25f) Sfx.PlayAt("scrape", h.point, .20f, Random.Range(.86f,1.11f), 17);
        }
    }
}
