using UnityEngine;
using NightShift;
namespace Reclaim
{
    /// <summary>
    /// Kerbs you can drive over: an invisible shallow ramp collider along every kerb face, so the wheels climb the
    /// 18 cm step (a suspension jolt) instead of the body slamming into a vertical wall; plus a bevel on the kerbstone arris.
    /// </summary>
    public static class Kerbs
    {
        const float P = City.P, Road = City.Road, Kerb = City.Kerb, W = .95f, Th = .4f, Bev = .07f;
        public static void Build(City c, Transform parent)
        {
            var root = new GameObject("KerbRamps").transform; root.SetParent(parent, false);
            var mb = new MeshBuilder(); var kerb = K.M("Kerb");
            float a = Mathf.Atan2(Kerb, W) * Mathf.Rad2Deg, L = Mathf.Sqrt(W * W + Kerb * Kerb);
            for (int i = 0; i < c.nx; i++) for (int j = 0; j < c.nz; j++)
            {
                float x0 = i * P + Road, x1 = (i + 1) * P - Road, z0 = j * P + Road, z1 = (j + 1) * P - Road;
                float lx = x1 - x0 + 2 * W, lz = z1 - z0 + 2 * W;
                // each ramp: outward horizontal direction d, the kerb line point, the run length along the kerb
                Ramp(root, new Vector3(x0, 0, (z0 + z1) / 2), Vector3.left, lz, a, L);
                Ramp(root, new Vector3(x1, 0, (z0 + z1) / 2), Vector3.right, lz, a, L);
                Ramp(root, new Vector3((x0 + x1) / 2, 0, z0), Vector3.back, lx, a, L);
                Ramp(root, new Vector3((x0 + x1) / 2, 0, z1), Vector3.forward, lx, a, L);
                // bevelled arris: a 45-degree strip cutting the outer top edge of the kerbstones
                float t = Kerb + .012f;
                Bevel(mb, kerb, new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), Vector3.back, t);
                Bevel(mb, kerb, new Vector3(x1, 0, z1), new Vector3(x0, 0, z1), Vector3.forward, t);
                Bevel(mb, kerb, new Vector3(x0, 0, z1), new Vector3(x0, 0, z0), Vector3.left, t);
                Bevel(mb, kerb, new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), Vector3.right, t);
            }
            K.Flush(mb, "KerbBevels", root, false);
        }
        static void Ramp(Transform root, Vector3 edge, Vector3 d, float run, float a, float L)
        {
            var go = new GameObject("KerbRamp"); go.layer = 10; go.transform.SetParent(root, false);
            // slope rises toward the pavement (-d): top surface from (edge + d*W, 0) to (edge, Kerb)
            var axis = Vector3.Cross(Vector3.up, d);              // horizontal, along the kerb
            var rot = Quaternion.AngleAxis(a, axis) * Quaternion.LookRotation(d, Vector3.up);
            var topMid = edge + d * (W / 2) + Vector3.up * (Kerb / 2);
            var n = rot * Vector3.up;
            go.transform.SetPositionAndRotation(topMid - n * (Th / 2), rot);
            var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(run, Th, L + .02f);
        }
        static void Bevel(MeshBuilder mb, Material m, Vector3 a, Vector3 b, Vector3 outward, float top)
        {
            // from the top surface (inset by Bev) down the face to (top - Bev), pushed a millimetre proud so it reads cleanly
            var o = outward * .004f;
            Vector3 hiA = a - outward * Bev + Vector3.up * (top + .002f), hiB = b - outward * Bev + Vector3.up * (top + .002f);
            Vector3 loA = a + o + Vector3.up * (top - Bev), loB = b + o + Vector3.up * (top - Bev);
            float len = Vector3.Distance(a, b);
            mb.Quad(m, loA, loB, hiB, hiA, new Vector2(0, 0), new Vector2(len, 0), new Vector2(len, .1f), new Vector2(0, .1f));
            mb.Quad(m, hiA, hiB, loB, loA, new Vector2(0, .1f), new Vector2(len, .1f), new Vector2(len, 0), new Vector2(0, 0));   // either winding
        }
    }
}
