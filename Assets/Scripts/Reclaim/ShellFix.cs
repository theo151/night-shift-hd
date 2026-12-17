using System.Reflection;
using UnityEngine;
using NightShift;
namespace Reclaim
{
    /// <summary>
    /// Stops the cab body shaking. The game tilts the body from an acceleration it differentiates per rendered frame out of
    /// a velocity that only changes per physics step (90 Hz vs a variable frame rate), so the estimate alternates between
    /// zero and spikes and the body rattles. This runs after the game, measures acceleration on the physics step instead,
    /// smooths it like a damped spring, and rewrites the body's pitch and roll (keeping the game's suspension heave).
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class ShellFix : MonoBehaviour
    {
        static readonly FieldInfo shellF = typeof(Cab).GetField("shell", BindingFlags.NonPublic | BindingFlags.Instance);
        Transform shell; Rigidbody rb; Vector3 lastVelocity, acc, accS, pitchRollV; Vector2 pr; float heaveS, heaveV; Component foldOwner; FieldInfo foldF;
        static readonly Vector3 piv = new Vector3(0, .35f, 0);

        public static void Attach(Cab cab) { if (cab != null && cab.GetComponent<ShellFix>() == null) cab.gameObject.AddComponent<ShellFix>(); }

        void Start()
        {
            shell = shellF?.GetValue(GetComponent<Cab>()) as Transform; rb = GetComponent<Rigidbody>();
            foreach (var mb in GetComponents<MonoBehaviour>())
            {
                var f = mb.GetType().GetField("fold", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (f != null && f.FieldType == typeof(float)) { foldOwner = mb; foldF = f; break; }
            }
            if (rb) lastVelocity = rb.linearVelocity;
        }
        void FixedUpdate()
        {
            if (!rb) return;
            // In a steady bend local forward speed stays constant. Differentiate in world space first.
            var velocity = rb.linearVelocity;
            var a = transform.InverseTransformDirection((velocity - lastVelocity) / Time.fixedDeltaTime);
            lastVelocity = velocity;
            a.x = Mathf.Clamp(a.x, -20, 20); a.z = Mathf.Clamp(a.z, -20, 20);
            // contact chatter from the wheels is high-frequency: low-pass twice so only the drive's real loads tilt the body
            acc = Vector3.Lerp(acc, a, 1 - Mathf.Exp(-Time.fixedDeltaTime * 9));
            accS = Vector3.Lerp(accS, acc, 1 - Mathf.Exp(-Time.fixedDeltaTime * 5));
        }
        void LateUpdate()
        {
            if (!shell) return;
            float k = 1; if (foldF != null) k = 1 - Mathf.Clamp01((float)foldF.GetValue(foldOwner));
            // what the game wrote, minus its rotation term, leaves its heave
            var heave = shell.localPosition - (piv - shell.localRotation * piv);
            var target = new Vector2(Mathf.Clamp(-accS.z * .3f, -3f, 3f) * k, Mathf.Clamp(accS.x * .41f, -4.6f, 4.6f) * k);
            // critically damped follow, so the body settles instead of buzzing
            pr.x = Mathf.SmoothDamp(pr.x, target.x, ref pitchRollV.x, .12f);
            pr.y = Mathf.SmoothDamp(pr.y, target.y, ref pitchRollV.y, .16f);
            var rot = Quaternion.Euler(pr.x, 0, pr.y);
            shell.localRotation = rot; heaveS = Mathf.SmoothDamp(heaveS, heave.y, ref heaveV, .05f);
            shell.localPosition = piv - rot * piv + Vector3.up * heaveS;
        }
    }
}
