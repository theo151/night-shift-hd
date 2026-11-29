using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The cab: the Blender Syd-Mead taxi (cab.nsm) with four modelled wheels in steer/spin pivots (right side
    /// mirrored), shadow-casting headlights, tail and underglow lights, and a lit roof sign. Wheels fold flat into hover
    /// thrusters when flying. Driven by <see cref="CabController"/>.
    /// </summary>
    public class Cab : MonoBehaviour
    {
        public static Cab I;
        public Transform body;           // visual root (tilts), child of this physics root
        public Transform[] steer = new Transform[4], spin = new Transform[4];
        public Light[] heads = new Light[2]; public Light tail, under;
        Renderer[] thrustRenderers; Renderer[] tailRenderers;
        static readonly Vector3[] WheelPos = { new(-.86f, .37f, 1.42f), new(.86f, .37f, 1.42f), new(-.86f, .37f, -1.36f), new(.86f, .37f, -1.36f) };
        public static Vector3 Wheel(int i) => WheelPos[i];

        public static Cab Create()
        {
            var go = new GameObject("Cab"); go.layer = 8; I = go.AddComponent<Cab>(); I.Build(); return I;
        }

        void Build()
        {
            body = new GameObject("Body").transform; body.SetParent(transform, false);
            var model = Nsm.Get("cab").Spawn("Cab", body);
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Kit_")) t.gameObject.SetActive(t.name == "Kit_charm_cat");
            }
            // wheels
            var wn = Nsm.Get("wheel");
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("Wheel" + i).transform; pivot.SetParent(body, false); pivot.localPosition = WheelPos[i];
                steer[i] = new GameObject("Steer").transform; steer[i].SetParent(pivot, false);
                spin[i] = new GameObject("Spin").transform; spin[i].SetParent(steer[i], false);
                var w = wn.Spawn("Wheel", spin[i]);
                if (WheelPos[i].x > 0) w.transform.localScale = new Vector3(-1, 1, 1);
                foreach (var t in w.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Rim_")) t.gameObject.SetActive(t.name == "Rim_stock");
            }
            foreach (var rend in GetComponentsInChildren<Renderer>(true)) { rend.gameObject.layer = 8; }
            // lights
            for (int k = 0; k < 2; k++)
            {
                var hg = new GameObject("Headlight"); hg.transform.SetParent(body, false); hg.transform.localPosition = new Vector3(k == 0 ? -.62f : .62f, .72f, 2.5f);
                hg.transform.localRotation = Quaternion.Euler(6, 0, 0);
                var l = hg.AddComponent<Light>(); hg.AddHDLight(LightType.Spot);
                l.type = LightType.Spot; l.spotAngle = 58; l.innerSpotAngle = 24; l.color = new Color(.92f, .95f, 1f); l.lightUnit = LightUnit.Lumen; l.intensity = 2600; l.range = 70;
                l.shadows = LightShadows.Soft;
                var hd = hg.GetComponent<HDAdditionalLightData>(); hd.SetShadowResolution(1024); hd.volumetricDimmer = 1.4f; hd.shadowNearPlane = .3f;
                heads[k] = l;
            }
            tail = PointLight("Tail", new Vector3(0, .8f, -2.6f), new Color(1, .06f, .04f), 260, 6);
            under = PointLight("Underglow", new Vector3(0, .2f, 0), new Color(.15f, .85f, 1f), 520, 5);
            var col = gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0, 1.0f, .15f); col.size = new Vector3(1.95f, 1.0f, 5.0f);
            var pm = new PhysicsMaterial("Cab") { dynamicFriction = .08f, staticFriction = .1f, bounciness = .15f, frictionCombine = PhysicsMaterialCombine.Minimum };
            col.sharedMaterial = pm;
            thrustRenderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), x => System.Array.Exists(x.sharedMaterials, m => m != null && m.name == "Thrust"));
            tailRenderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), x => System.Array.Exists(x.sharedMaterials, m => m != null && m.name == "TailLight"));
        }

        Light PointLight(string n, Vector3 p, Color c, float lm, float range)
        {
            var g = new GameObject(n); g.transform.SetParent(body, false); g.transform.localPosition = p;
            var l = g.AddComponent<Light>(); g.AddHDLight(LightType.Point);
            l.type = LightType.Point; l.color = c; l.lightUnit = LightUnit.Lumen; l.intensity = lm; l.range = range; l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>Visual state: wheel spin/steer, fold for flight, brake light, thruster glow.</summary>
        public void Visual(float wheelSpinDeg, float steerDeg, float fold, bool braking, float thrust)
        {
            for (int i = 0; i < 4; i++)
            {
                steer[i].localRotation = Quaternion.Euler(0, i < 2 ? steerDeg * (1 - fold) : 0, (WheelPos[i].x < 0 ? -1 : 1) * fold * 90);
                spin[i].localRotation = Quaternion.Euler(wheelSpinDeg * (1 - fold), 0, 0);
            }
            tail.intensity = braking ? 900 : 260;
            var e = new Color(.3f, .7f, 1f) * (fold * 900 + thrust * 2500 + 20);
            foreach (var r in thrustRenderers) { var sm = r.sharedMaterials; for (int k = 0; k < sm.Length; k++) if (sm[k] != null && sm[k].name == "Thrust") Mats.Emit(r, k, e); }
            var te = new Color(1, .05f, .03f) * (braking ? 900 : 220);
            foreach (var r in tailRenderers) { var sm = r.sharedMaterials; for (int k = 0; k < sm.Length; k++) if (sm[k] != null && sm[k].name == "TailLight") Mats.Emit(r, k, te); }
        }
    }
}
