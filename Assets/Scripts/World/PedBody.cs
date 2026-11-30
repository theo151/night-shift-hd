using UnityEngine;

namespace NightShift
{
    /// <summary>A pedestrian's physical body: a kinematic capsule while walking; a hit from anything heavy enough knocks
    /// them flying as a free rigidbody, then they pick themselves up a few seconds later.</summary>
    public class PedBody : MonoBehaviour
    {
        public Peds.Ped ped;
        void OnCollisionEnter(Collision c)
        {
            if (ped == null || ped.down || c.rigidbody == null || c.rigidbody.isKinematic) return;
            var rel = c.relativeVelocity; if (rel.magnitude < 2.2f) return;
            Peds.Knock(ped, Vector3.ClampMagnitude(c.rigidbody.linearVelocity, 25) * 55);
        }
    }
}
