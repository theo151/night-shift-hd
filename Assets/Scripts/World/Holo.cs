using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// Sky-level spectacle: giant holographic ads hanging over the junctions (additive, flickering, frame-animated),
    /// sweeping searchlights from the tallest roofs cutting through the fog, and blimp-like ad screens drifting overhead.
    /// </summary>
    public class Holo : MonoBehaviour
    {
        City.Slot s; Renderer rend; MaterialPropertyBlock mpb; float t, seed; static readonly int ST = Shader.PropertyToID("_UnlitColorMap_ST"), Col = Shader.PropertyToID("_UnlitColor");
        Color baseCol;

        public static void Build(City c, Rng r)
        {
            var root = new GameObject("Sky").transform;
            // holograms over junctions
            for (int i = 1; i < c.nx; i++) for (int j = 1; j < c.nz; j++)
            {
                if (!r.Chance(.55f)) continue;
                bool ad = r.Chance(.55f);
                var s = ad ? c.slots["ads"][r.Range(0, c.slots["ads"].Count)] : r.Chance(.6f) ? c.slots["bb"][r.Range(0, c.slots["bb"].Count)] : c.slots["wall"][r.Range(0, c.slots["wall"].Count)];
                float h = s.aspect < 1 ? r.Range(14f, 22f) : r.Range(7f, 11f); float w = h * s.aspect;
                var pos = c.Node(i, j) + new Vector3(r.Range(-6f, 6f), r.Range(22f, 40f) + h / 2, r.Range(-6f, 6f));
                var rot = Quaternion.Euler(0, r.Range(0f, 360f), 0);
                Quad(root, pos, rot, w, h, s, r, true, ad);
                c.SpillLight(pos + Vector3.down * (h / 2 + 2), s.col, 40, 6000);
            }
            // searchlights on the tallest towers
            int n = 0;
            foreach (var b in c.buildings)
            {
                if (b.size.y < 45 || n >= 14 || !r.Chance(.6f)) continue; n++;
                var go = new GameObject("Searchlight"); go.transform.SetParent(root, false); go.transform.position = new Vector3(b.center.x, b.max.y + 1.5f, b.center.z);
                var l = go.AddComponent<Light>(); go.AddHDLight(LightType.Spot);
                l.type = LightType.Spot; l.spotAngle = 5.5f; l.innerSpotAngle = 3; l.color = new Color(.85f, .92f, 1f); l.lightUnit = LightUnit.Lumen; l.intensity = 900000; l.range = 1200; l.shadows = LightShadows.None;
                var hd = go.GetComponent<HDAdditionalLightData>(); hd.volumetricDimmer = 8f; hd.fadeDistance = 3000; hd.volumetricFadeDistance = 2000;
                go.AddComponent<Sweep>().Init(r.Range(0f, 10f));
            }
        }

        static void Quad(Transform root, Vector3 pos, Quaternion rot, float w, float h, City.Slot s, Rng r, bool both, bool ad)
        {
            var mb = new MeshBuilder(); var m = Mats.City(ad ? "HoloAds" : "Holo"); var R = rot * Vector3.right * (w / 2); var U = Vector3.up * (h / 2);
            float u1 = s.frames > 1 ? s.uv.xMin + s.fw : s.uv.xMax;
            Vector2 a = new(s.uv.xMin, s.uv.yMin), b = new(u1, s.uv.yMin), cc = new(u1, s.uv.yMax), d = new(s.uv.xMin, s.uv.yMax);
            mb.Quad(m, pos - R - U, pos + R - U, pos + R + U, pos - R + U, a, b, cc, d);
            if (both) { var o = -(rot * Vector3.forward) * .06f; mb.Quad(m, pos + R - U + o, pos - R - U + o, pos - R + U + o, pos + R + U + o, a, b, cc, d); }
            var go = mb.Bake("Hologram", root, false);
            var hl = go.AddComponent<Holo>(); hl.s = s; hl.rend = go.GetComponent<Renderer>(); hl.mpb = new MaterialPropertyBlock(); hl.seed = r.Range(0f, 100f);
            hl.baseCol = new Color(s.col.r * .5f + .5f, s.col.g * .5f + .5f, s.col.b * .5f + .5f) * 14f;
        }

        void Update()
        {
            t += Time.deltaTime;
            float flick = .985f + .015f * Mathf.Sin(t * 1.7f + seed);   // a slow breathe, no random dropouts (they read as flicker bugs)
            int f = s.frames > 1 ? (int)(t * 3) % s.frames : 0;
            rend.GetPropertyBlock(mpb);
            mpb.SetVector(ST, new Vector4(1, 1, f * s.fw, 0));
            var c = baseCol * flick; mpb.SetVector(Col, new Vector4(c.r, c.g, c.b, 1));
            rend.SetPropertyBlock(mpb);
        }
    }

    public class Sweep : MonoBehaviour
    {
        float ph;
        public void Init(float p) { ph = p; }
        void Update()
        {
            float t = Time.time * .18f + ph;
            transform.rotation = Quaternion.Euler(-62 + Mathf.Sin(t * 1.3f) * 18, t * 40 % 360, 0);
        }
    }
}
