using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Tyre marks: dark rubber laid on the road under any wheel that is sliding (a drift, a hard stop, a wheelspin).
    /// One mesh, a ring buffer of 1800 quads that rewrites only when a mark grows; the oldest marks are overwritten.
    /// Matte rubber on a glossy wet road, so a drift line reads in the reflections too.
    /// </summary>
    public sealed class SkidMarks : MonoBehaviour
    {
        const int Max = 1800; const float Width = .24f, MinStep = .18f;
        CabController car; Mesh mesh; Vector3[] v = new Vector3[Max * 4]; Vector3[] n = new Vector3[Max * 4]; Color32[] col = new Color32[Max * 4];
        int[] tri = new int[Max * 12]; int next; bool dirty;
        readonly Vector3[] last = new Vector3[4]; readonly bool[] had = new bool[4];

        public static void Attach(CabController c)
        {
            var go = new GameObject("Tyre marks"); var s = go.AddComponent<SkidMarks>(); s.car = c;
            s.mesh = new Mesh { name = "Tyre marks" }; s.mesh.MarkDynamic();
            for (int i = 0; i < Max; i++) { int q = i * 4; int t = i * 12; int[] o = { 0, 2, 1, 1, 2, 3, 0, 1, 2, 1, 3, 2 }; for (int k = 0; k < 12; k++) s.tri[t + k] = q + o[k]; }   // both windings: no culling surprises
            s.mesh.vertices = s.v; s.mesh.normals = s.n; s.mesh.colors32 = s.col; s.mesh.triangles = s.tri; s.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
            go.AddComponent<MeshFilter>().sharedMesh = s.mesh;
            var r = go.AddComponent<MeshRenderer>();
            var m = new Material(Mats.City("Dark")) { name = "Tyre rubber" }; m.SetColor("_BaseColor", new Color(.012f, .012f, .013f)); m.SetFloat("_Smoothness", .22f);
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
        }

        void FixedUpdate()
        {
            if (!car || car.flying || car.frozen) { for (int i = 0; i < 4; i++) had[i] = false; return; }
            var w = car.veh.wheels; float speed = car.Speed;
            bool sliding = car.drifting || Mathf.Abs(car.SlipAngle) > 14;
            bool braking = car.brakeIn > .75f && speed > 11;   // a hard stop at speed marks the road even with ABS working
            for (int i = 0; i < w.Length && i < 4; i++)
            {
                bool lay = w[i].grounded && speed > 4 && ((sliding && !w[i].front) || braking || w[i].slip > .8f);
                if (!lay) { had[i] = false; continue; }
                var p = w[i].contact + w[i].normal * .014f;
                if (!had[i]) { last[i] = p; had[i] = true; continue; }
                if ((p - last[i]).sqrMagnitude < MinStep * MinStep) continue;
                Add(last[i], p, w[i].normal, sliding ? 1 : .6f);
                last[i] = p;
            }
            if (dirty) { mesh.vertices = v; mesh.normals = n; dirty = false; }
        }

        void Add(Vector3 a, Vector3 b, Vector3 up, float k)
        {
            var side = Vector3.Cross(up, (b - a).normalized) * Width * .5f * k;
            int q = next * 4;
            v[q] = a - side; v[q + 1] = a + side; v[q + 2] = b - side; v[q + 3] = b + side;
            n[q] = n[q + 1] = n[q + 2] = n[q + 3] = up;
            next = (next + 1) % Max; dirty = true;
        }
    }
}
