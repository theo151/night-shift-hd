using UnityEngine;

namespace NightShift
{
    /// <summary>Third-person chase camera: spring-damped follow with look-ahead, speed FOV, drift roll, wall avoidance,
    /// a lower bumper-cam option (V) and a cinematic orbit for the title screen.</summary>
    public class ChaseCam : MonoBehaviour
    {
        public static ChaseCam I;
        public Transform target; public CabController car; Camera cam;
        Vector3 pos, vel, smoothVelocity; float cameraClearance; bool velocityReady; Vector3 look; float fov = 62, rollZ; public int view; // 0 chase, 1 far, 2 bumper
        public bool orbit; float orbitT; public Vector3 orbitCenter; public string orbitMode = "garage";
        /// <summary>Encounter shots: a camera inside the cab looking out of the window at whoever's knocking.</summary>
        public bool cine; public Vector3 cinePos, cineLook;

        /// <summary>A view a moment of the night asks for (cockpit for a conversation, the drone feed when Halcyon locks on).
        /// It lasts `seconds`, then hands back the view you chose. Pressing V cancels it.</summary>
        public void Force(int v, float seconds) { if (forcedT <= 0) prevView = view; view = v; forcedT = seconds; }
        public bool Forced => forcedT > 0;
        public void CancelForce() { if (forcedT > 0) { forcedT = 0; view = prevView; } }
        float forcedT; int prevView;
        public static string ViewName(int v) => v switch { 0 => "CHASE", 1 => "FAR", 2 => "BUMPER", 3 => "COCKPIT", 4 => "DRONE FEED", _ => "" };

        public static ChaseCam Create(Camera c) { var cc = c.gameObject.AddComponent<ChaseCam>(); cc.cam = c; I = cc; return cc; }
        public void Snap() { if (target == null) return; Compute(out var p, out var l); pos = p; look = l; vel = Vector3.zero; velocityReady = false; cameraClearance = 0; transform.position = p; transform.LookAt(l); }

        void Compute(out Vector3 p, out Vector3 l)
        {
            var t = target.position; var f = target.forward; f.y = 0; f.Normalize();
            var raw = car != null ? car.rb.linearVelocity : Vector3.zero;
            if (!velocityReady) { smoothVelocity = raw; velocityReady = true; }
            smoothVelocity = Vector3.Lerp(smoothVelocity,raw,1-Mathf.Exp(-Time.unscaledDeltaTime*10));
            var v = smoothVelocity; var vflat = new Vector3(v.x, 0, v.z);
            bool fly = car != null && car.flying;
            float dist = view == 1 ? 9 : view == 2 ? 0 : (fly ? 7.6f : 7.9f), height = view == 1 ? 3.4f : view == 2 ? 1.05f : (fly ? 2.8f : 2.25f);
            if (view == 2) { p = target.TransformPoint(new Vector3(0, 1.05f, 2.9f)); l = p + f * 20; return; }
            if (view == 3) { p = target.TransformPoint(Cab.Eye); l = p + target.TransformDirection(new Vector3(0, -.06f, 1)) * 20; return; }
            if (view == 4)
            {   // the drone feed: high overhead, leaning into where you're going (Halcyon's eye, Hotline Miami's grammar)
                var tr = vflat.sqrMagnitude > 4 ? vflat.normalized : f;
                p = t + Vector3.up * (26 + Mathf.Min(vflat.magnitude * .25f, 12)) - tr * 6; l = t + tr * (4 + Mathf.Min(vflat.magnitude * .2f, 10)); return;
            }
            var travel = vflat.sqrMagnitude > 4 ? vflat.normalized : f;
            if (Vector3.Dot(travel, f) < -.3f) travel = f;
            float followVelocity = fly ? .63f : car != null && car.drifting ? .6f : .36f;
            var back = Vector3.Lerp(f, travel, followVelocity).normalized;
            p = t - back * dist + Vector3.up * height + Vector3.up * Mathf.Clamp(-v.y * .15f, -1.5f, 1.5f);
            if(view==0 && !fly) p-=Vector3.Cross(Vector3.up,f)*2.22f*(1-Mathf.SmoothStep(0,1,(vflat.magnitude-13)/24));
            l = t + Vector3.Lerp(f, travel, followVelocity * .66f).normalized * (6 + Mathf.Min(vflat.magnitude * .22f, 14)) + Vector3.up * (fly ? 1.3f : view==0 ? 2.2f : 1.0f);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (forcedT > 0) { forcedT -= dt; if (forcedT <= 0) view = prevView; }
            // first person (view 3) and the in-cab encounter shots show the cockpit instead of the shell
            bool inside = target != null && !orbit && (cine ? (cinePos - target.position).sqrMagnitude < 2.5f : view == 3);
            if (Cab.I != null) Cab.I.Interior(inside);
            cam.nearClipPlane = inside ? .04f : .2f;
            if (cine)
            {
                pos = Vector3.Lerp(pos, cinePos, 1 - Mathf.Exp(-dt * 5)); look = Vector3.Lerp(look, cineLook, 1 - Mathf.Exp(-dt * 5));
                transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, Vector3.up)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 48, 1 - Mathf.Exp(-dt * 4)); return;
            }
            if (orbit)
            {
                orbitT += dt;
                Vector3 p, at; float f;
                if (orbitMode == "workshop" && GarageStudio.I)
                    GarageStudio.I.CameraPose(dt,out p,out at,out f);
                else if (orbitMode == "title" && City.I && City.I.HasSkyline)
                {
                    float a=orbitT*.16f;
                    p=new Vector3(194.4f+Mathf.Sin(a)*.6f,49.1f,115.8f+Mathf.Cos(a)*.45f);
                    at=new Vector3(239,53.5f,133.5f);
                    f=56;
                }
                else if (orbitMode == "title") { float a=orbitT*.105f; var hero=new Vector3(City.P-City.Road*.35f,.8f,City.P+16);
                    p=hero+new Vector3(4.25f+Mathf.Cos(a)*.28f,.54f+.25f*Mathf.Sin(a),6.2f+Mathf.Sin(a)*.32f);
                    at=hero+new Vector3(1.69f,.42f,-.69f);f=41; }
                else if (orbitMode == "scene" || orbitMode == "district") { float a=orbitT*.085f; p=orbitCenter+new Vector3(1.65f+Mathf.Sin(a),3.8f,-10);at=orbitCenter+new Vector3(-4,3.8f,12);f=55; }
                else { float a = orbitT * .12f + 2.2f; p = orbitCenter + new Vector3(Mathf.Cos(a) * 3.4f, 1.7f, Mathf.Sin(a) * 6.6f); at = orbitCenter + new Vector3(0, .55f, 0); f = 46; }
                transform.position = p; transform.LookAt(at); cam.fieldOfView = f; return;
            }
            if (target == null) return;
            Compute(out var want, out var wantLook);
            if (view == 3)
            {
                // locked to the cab so the cockpit never swims; a touch of shake, FOV opens with speed
                pos = want; look = wantLook;
                transform.SetPositionAndRotation(want + CamShake.Offset * .25f, target.rotation * Quaternion.Euler(9, 0, 0));
                float sp = car != null ? car.Speed : 0; fov = Mathf.Lerp(fov, 65 + Mathf.Clamp01((sp - 10) / 45) * 6, 1 - Mathf.Exp(-dt * 4)); cam.fieldOfView = fov; return;
            }
            // keep the camera out of walls
            var from = target.position + Vector3.up * 1.6f; var dir = want - from; float d = dir.magnitude;
            if (view < 2 && d > .01f)
            {
                float clear = d;
                if (Physics.SphereCast(from,.28f,dir/d,out var hit,d,1<<10,QueryTriggerInteraction.Ignore)
                    && !hit.collider.GetComponent<PavementSurface>())
                    clear = Mathf.Clamp(hit.distance-.18f,.9f,d);
                if (cameraClearance <= 0 || clear < cameraClearance) cameraClearance = clear;
                else cameraClearance = Mathf.Lerp(cameraClearance,clear,1-Mathf.Exp(-dt*5));
                want = from + dir*(cameraClearance/d);
            }
            pos = view >= 2 ? want : Vector3.SmoothDamp(pos, want, ref vel, .12f, Mathf.Infinity, dt);
            look = Vector3.Lerp(look, wantLook, 1 - Mathf.Exp(-dt * 12));
            // speed you can feel: a fine road buzz that grows past ~110 km/h
            float buzz = Mathf.Clamp01(((car != null ? car.Speed : 0) - 30) / 40) * (car != null && car.flying ? .004f : .009f);
            transform.position = pos + CamShake.Offset + new Vector3(Mathf.PerlinNoise(Time.time * 10, 3) - .5f, Mathf.PerlinNoise(7, Time.time * 9) - .5f, 0) * buzz;
            transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            float speed = car != null ? car.Speed : 0;
            float wantFov = (view == 3 ? 68 : view == 4 ? 44 : view==0 && car!=null && !car.flying ? 56 : 64) + Mathf.Clamp01((speed - 8) / 50) * 20 + (car != null && car.boosting ? 10 : 0);
            fov = Mathf.Lerp(fov, wantFov, 1 - Mathf.Exp(-dt * 4)); cam.fieldOfView = fov;
            float wantRoll = car != null ? -car.steerIn * Mathf.Clamp01(speed / 35) * (car.flying ? 5f : 1.6f) : 0;
            if (car != null && car.drifting) wantRoll += Mathf.Clamp(car.SlipAngle * .075f, -3, 3);
            rollZ = Mathf.Lerp(rollZ, wantRoll, 1 - Mathf.Exp(-dt * 3));
            transform.rotation *= Quaternion.Euler(0, 0, rollZ);
        }
    }

    public static class CamShake
    {
        static float amp; static float t;
        public static void Kick(float a) { amp = Mathf.Max(amp, a * .35f); }
        public static Vector3 Offset
        {
            get
            {
                t += Time.unscaledDeltaTime; amp = Mathf.MoveTowards(amp, 0, Time.unscaledDeltaTime * .8f);
                return new Vector3(Mathf.PerlinNoise(t * 23, 0) - .5f, Mathf.PerlinNoise(0, t * 21) - .5f, 0) * amp;
            }
        }
    }
}
