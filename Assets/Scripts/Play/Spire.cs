using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// Halcyon Spire for the finale: a tower climbing out of the plaza through the cloud deck, three relay rings
    /// circling it at 70, 160 and 255 m, and the irrigation crown on top, where the cab lands for the last conversation.
    /// </summary>
    public class Spire : MonoBehaviour
    {
        public static Spire I;
        public class Relay { public GameObject go; public Vector3 pos; public bool done; }
        public readonly List<Relay> relays = new(); public float crownY = 300; GameObject crownGlow; Vector3 c;

        public static Spire Build(City city)
        {
            I?.Cleanup();
            var go = new GameObject("Spire"); I = go.AddComponent<Spire>(); I.Make(city); return I;
        }
        public void Cleanup() { if (this != null && gameObject) Destroy(gameObject); I = null; }

        void Make(City city)
        {
            c = city.SpireCenter; transform.position = c;
            var mb = new MeshBuilder(); var dark = Mats.City("Frame"); var glass = Mats.City("TowerGlass") ?? Mats.City("Metal"); var trim = Mats.City("Metal"); var amber = Mats.City("Lantern"); var cyan = Mats.City("LeafGlowCyan");
            // stacked drums tapering upward, with glowing seams
            float y = 0; float rad = 22; int seg = 24;
            for (int k = 0; k < 9; k++)
            {
                float h = k == 0 ? 40 : 30; float r1 = rad * .9f;
                Drum(mb, k % 2 == 0 ? dark : glass, y, y + h, rad, r1, seg);
                Drum(mb, k % 3 == 0 ? cyan : amber, y + h - .4f, y + h, r1 + .25f, r1 + .25f, seg);
                y += h; rad = r1;
            }
            crownY = y + 4;
            Drum(mb, trim, y, y + 4, 34, 34, 32);   // the crown platform
            for (int k = 0; k < 32; k++) { float a = k * Mathf.PI * 2 / 32; var p = new Vector3(Mathf.Cos(a) * 33.2f, y + 4, Mathf.Sin(a) * 33.2f); mb.Box(k % 2 == 0 ? amber : cyan, p - new Vector3(.4f, 0, .4f), p + new Vector3(.4f, .15f, .4f)); }
            var body = mb.Bake("Tower", transform, true); body.layer = 10;
            foreach (var mc in body.GetComponentsInChildren<MeshCollider>()) mc.convex = false;
            // relay rings
            float[] hs = { 70, 160, 255 };
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.1f + .6f; var p = c + new Vector3(Mathf.Cos(a) * 46, Mathf.Min(hs[k], crownY - 30), Mathf.Sin(a) * 46);
                var rgo = new GameObject("Relay" + k); rgo.transform.SetParent(transform, false); rgo.transform.position = p;
                rgo.transform.rotation = Quaternion.LookRotation((new Vector3(c.x, p.y, c.z) - p).normalized);
                var rm = new MeshBuilder(); var gold = Mats.City("Lantern"); int n = 40;
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                    Vector3 Q(float aa, float rr) => new(Mathf.Cos(aa) * rr, Mathf.Sin(aa) * rr, 0);
                    rm.Quad(gold, Q(a0, 8.2f), Q(a1, 8.2f), Q(a1, 9.6f), Q(a0, 9.6f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    rm.Quad(gold, Q(a0, 9.6f), Q(a1, 9.6f), Q(a1, 8.2f), Q(a0, 8.2f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
                rm.Bake("Ring", rgo.transform, false);
                var lg = new GameObject("L"); lg.transform.SetParent(rgo.transform, false);
                var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); l.type = LightType.Point; l.lightUnit = LightUnit.Lumen; l.intensity = 20000; l.range = 30; l.color = new Color(1f, .83f, .42f);
                lg.GetComponent<HDAdditionalLightData>().volumetricDimmer = 0;
                relays.Add(new Relay { go = rgo, pos = p });
            }
            crownGlow = new GameObject("CrownGlow"); crownGlow.transform.SetParent(transform, false); crownGlow.transform.position = c + Vector3.up * (crownY + 3);
            var cl = crownGlow.AddComponent<Light>(); crownGlow.AddHDLight(LightType.Point); cl.type = LightType.Point; cl.lightUnit = LightUnit.Lumen; cl.intensity = 60000; cl.range = 60; cl.color = new Color(.48f, 1, .69f);
            crownGlow.SetActive(false);
        }
        static void Drum(MeshBuilder mb, Material m, float y0, float y1, float r0, float r1, int n)
        {
            for (int k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n;
                var p00 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0); var p10 = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                var p01 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1); var p11 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                float u0 = k / (float)n * 8, u1 = (k + 1) / (float)n * 8;
                mb.Quad(m, p10, p00, p01, p11, new Vector2(u1, y0 / 4), new Vector2(u0, y0 / 4), new Vector2(u0, y1 / 4), new Vector2(u1, y1 / 4));
                mb.Quad(m, new Vector3(0, y1, 0), p11, p01, new Vector3(0, y1, 0), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
        }
        public void OpenCrown() { if (crownGlow) crownGlow.SetActive(true); }
        void Update() { foreach (var rl in relays) if (!rl.done && rl.go) rl.go.transform.Rotate(0, 0, Time.deltaTime * 46, Space.Self); }
    }
}
