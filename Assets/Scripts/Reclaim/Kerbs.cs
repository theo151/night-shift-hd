using UnityEngine;
using NightShift;
namespace Reclaim
{
    /// <summary>
    /// Stone bevels on the kerb edges. City.BuildGround owns the drivable surface.
    /// </summary>
    public static class Kerbs
    {
        const float P = City.P, Road = City.Road, Kerb = City.Kerb, Bev = .07f;
        public static void Build(City c, Transform parent)
        {
            var root = new GameObject("KerbBevels").transform; root.SetParent(parent, false);
            var mb = new MeshBuilder(); var kerb = K.M("Kerb");
            for (int i = 0; i < c.nx; i++) for (int j = 0; j < c.nz; j++)
            {
                float x0 = i * P + Road, x1 = (i + 1) * P - Road, z0 = j * P + Road, z1 = (j + 1) * P - Road;
                // bevelled arris: a 45-degree strip cutting the outer top edge of the kerbstones
                float t = Kerb + .012f;
                Bevel(mb, kerb, new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), Vector3.back, t);
                Bevel(mb, kerb, new Vector3(x1, 0, z1), new Vector3(x0, 0, z1), Vector3.forward, t);
                Bevel(mb, kerb, new Vector3(x0, 0, z1), new Vector3(x0, 0, z0), Vector3.left, t);
                Bevel(mb, kerb, new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), Vector3.right, t);
            }
            K.Flush(mb, "KerbBevels", root, false);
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
