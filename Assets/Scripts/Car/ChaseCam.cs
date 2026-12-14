using UnityEngine;

namespace NightShift
{
    /// <summary>Third-person chase camera: spring-damped follow with look-ahead, speed FOV, drift roll, wall avoidance,
    /// a lower bumper-cam option (V) and a cinematic orbit for the title screen.</summary>
    public class ChaseCam : MonoBehaviour
    {
        public static ChaseCam I;
        public Transform target; public CabController car; Camera cam;
        Vector3 pos, vel; Vector3 look; float fov = 62, rollZ; public int view; // 0 chase, 1 far, 2 bumper
        public bool orbit; float orbitT; public Vector3 orbitCenter; public string orbitMode = "garage";
        /// <summary>Encounter shots: a camera inside the cab looking out of the window at whoever's knocking.</summary>
        public bool cine; public Vector3 cinePos, cineLook;

        public static ChaseCam Create(Camera c) { var cc = c.gameObject.AddComponent<ChaseCam>(); cc.cam = c; I = cc; return cc; }
        public void Snap() { if (target == null) return; Compute(out var p, out var l); pos = p; look = l; vel = Vector3.zero; transform.position = p; transform.LookAt(l); }

        void Compute(out Vector3 p, out Vector3 l)
        {
            var t = target.position; var f = target.forward; f.y = 0; f.Normalize();
            var v = car != null ? car.rb.linearVelocity : Vector3.zero; var vflat = new Vector3(v.x, 0, v.z);
            bool fly = car != null && car.flying;
            float dist = view == 1 ? 9 : view == 2 ? 0 : (fly ? 7.6f : 7.65f), height = view == 1 ? 3.4f : view == 2 ? 1.05f : (fly ? 2.8f : 1.79f);
            if (view == 2) { p = target.TransformPoint(new Vector3(0, 1.05f, 2.9f)); l = p + f * 20; return; }
            if (view == 3) { p = target.TransformPoint(Cab.Eye); l = p + target.TransformDirection(new Vector3(0, -.06f, 1)) * 20; return; }
            var back = Vector3.Lerp(f, vflat.sqrMagnitude > 4 ? vflat.normalized : f, .35f).normalized;
            p = t - back * dist + Vector3.up * height + Vector3.up * Mathf.Clamp(-v.y * .15f, -1.5f, 1.5f);
            if(view==0 && !fly) p-=Vector3.Cross(Vector3.up,f)*2.22f*(1-Mathf.SmoothStep(0,1,(vflat.magnitude-13)/24));
            l = t + f * (4 + Mathf.Min(vflat.magnitude * .12f, 6)) + Vector3.up * (fly ? 1.3f : view==0 ? 2.63f : 1.0f);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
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
                if (orbitMode == "title") { float a=orbitT*.105f; var hero=new Vector3(City.P-City.Road*.35f,.8f,City.P+16);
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
                transform.SetPositionAndRotation(want + CamShake.Offset * .25f, target.rotation * Quaternion.Euler(4, 0, 0));
                float sp = car != null ? car.Speed : 0; fov = Mathf.Lerp(fov, 70 + Mathf.Clamp01((sp - 10) / 40) * 8, 1 - Mathf.Exp(-dt * 4)); cam.fieldOfView = fov; return;
            }
            // keep the camera out of walls
            var from = target.position + Vector3.up * 1.6f; var dir = want - from; float d = dir.magnitude;
            if (view < 2 && Physics.SphereCast(from, .35f, dir / Mathf.Max(d, .001f), out var hit, d, 1 << 10, QueryTriggerInteraction.Ignore)) want = from + dir.normalized * Mathf.Max(hit.distance - .2f, 1.2f);
            pos = view >= 2 ? want : Vector3.SmoothDamp(pos, want, ref vel, .12f, Mathf.Infinity, dt);
            look = Vector3.Lerp(look, wantLook, 1 - Mathf.Exp(-dt * 12));
            // speed you can feel: a fine road buzz that grows past ~110 km/h
            float buzz = Mathf.Clamp01(((car != null ? car.Speed : 0) - 30) / 40) * (car != null && car.flying ? .02f : .045f);
            transform.position = pos + CamShake.Offset + new Vector3(Mathf.PerlinNoise(Time.time * 31, 3) - .5f, Mathf.PerlinNoise(7, Time.time * 29) - .5f, 0) * buzz;
            transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            float speed = car != null ? car.Speed : 0;
            float wantFov = (view == 3 ? 68 : view==0 && car!=null && !car.flying ? 56 : 64) + Mathf.Clamp01((speed - 8) / 50) * 20 + (car != null && car.boosting ? 10 : 0);
            fov = Mathf.Lerp(fov, wantFov, 1 - Mathf.Exp(-dt * 4)); cam.fieldOfView = fov;
            float wantRoll = car != null ? -car.steerIn * Mathf.Clamp01(speed / 30) * (car.flying ? 6 : 2.5f) : 0;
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
