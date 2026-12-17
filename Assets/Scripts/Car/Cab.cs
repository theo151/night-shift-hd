using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The T-42 cab (cab3.nsm: hand-built body + baked livery atlas, from the reference sheet): a faceted wedge with a rear wing frame, glass canopy,
    /// TAXI roof box and orange light strips, on four disc wheels in suspension pivots (right side mirrored). For flight
    /// the wheels retract and body-matched covers close the arches; the underside hover glow spools up. Headlights cast shadows.
    /// </summary>
    public partial class Cab : MonoBehaviour
    {
        public static Cab I;
        public Transform body;
        public Transform[] wheelPivot = new Transform[4], steer = new Transform[4], spin = new Transform[4];
        public Light[] heads = new Light[2]; public Light tail, under, hoverA, hoverB;
        Renderer[] glowRenderers, tailRenderers;
        static Vector3[] WheelPos = { new(-.80f, .36f, 1.51f), new(.80f, .36f, 1.51f), new(-.84f, .36f, -1.43f), new(.84f, .36f, -1.43f) };
        readonly System.Collections.Generic.List<GameObject> covers = new();
        public static Vector3 Wheel(int i) => WheelPos[i];
        public static float WheelR = .36f;
        Transform shell; readonly Transform[] wheelMesh = new Transform[4]; GameObject brake;
        Vector3 lastLv, accS; float bob, bobVelocity;
        /// <summary>Driver's eye in cab space (right-hand drive), matching the cockpit model.</summary>
        public static readonly Vector3 Eye = new(.35f, 1.16f, -.40f);
        public GameObject cockpit; Renderer[] exterior = new Renderer[0]; bool inside;
        /// <summary>First-person: show the cockpit and hide the shell (it still casts its shadow).</summary>
        public void Interior(bool on)
        {
            if (on == inside || cockpit == null) return; inside = on;
            cockpit.SetActive(on);
            foreach (var r in exterior) if (r != null) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }

        public static Cab Create() { var go = new GameObject("Cab"); go.layer = 8; I = go.AddComponent<Cab>(); I.Build(); return I; }

        void Build()
        {
            body = new GameObject("Body").transform; body.SetParent(transform, false);
            var nsm = Nsm.Get("cab3");
            shell = nsm.Spawn("Cab",body).transform;
            WheelR=.4f;
            for(int i=0;i<4;i++)
            {
                WheelPos[i]=new Vector3(i%2==0?-.88f:.88f,.4f,i<2?1.7f:-1.65f);
                wheelMesh[i]=nsm.Spawn("Wheel",body).transform;
                if(i%2==1) wheelMesh[i].localScale=new Vector3(-1,1,1);
            }
            foreach (var t in shell.GetComponentsInChildren<Transform>(true)) if (t.name == "Brake") { brake = t.gameObject; brake.SetActive(false); }
            Coachwork();
            BuildWorkshopParts();
            exterior = body.GetComponentsInChildren<Renderer>(true);
            cockpit=BuildFlightDeck();
            cockpit.SetActive(false);
            for (int i = 0; i < 4; i++)
            {
                wheelPivot[i] = new GameObject("Wheel" + i).transform; wheelPivot[i].SetParent(body, false); wheelPivot[i].localPosition = WheelPos[i];
                steer[i] = new GameObject("Steer").transform; steer[i].SetParent(wheelPivot[i], false);
                spin[i] = new GameObject("Spin").transform; spin[i].SetParent(steer[i], false);
                if (wheelMesh[i] != null) { wheelMesh[i].SetParent(spin[i], false); wheelMesh[i].localPosition = Vector3.zero; wheelMesh[i].localRotation = Quaternion.identity; }
            }
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = 8; if (t.name.StartsWith("Kit_")) t.gameObject.SetActive(t.name == "Kit_charm_cat");
                if (t.name.StartsWith("ArchCover_")) { covers.Add(t.gameObject); t.gameObject.SetActive(false); }
            }
            for (int k = 0; k < 2; k++)
            {
                var hg = new GameObject("Headlight"); hg.transform.SetParent(body, false); hg.transform.localPosition = new Vector3(k == 0 ? -.55f : .55f, .435f, 2.83f);
                // long, focused beams that light the road far ahead; they barely light the haze, so the view down the street stays clear
                hg.transform.localRotation = Quaternion.Euler(2.2f, k == 0 ? -2.5f : 2.5f, 0);
                var l = hg.AddComponent<Light>(); hg.AddHDLight(LightType.Spot);
                l.type = LightType.Spot; l.spotAngle = 54; l.innerSpotAngle = 16; l.color = new Color(1f, .9f, .76f); l.lightUnit = LightUnit.Lumen; l.intensity = 11000; l.range = 160;
                l.shadows = LightShadows.Soft;
                var hd = hg.GetComponent<HDAdditionalLightData>(); hd.SetShadowResolution(1024); hd.volumetricDimmer = .28f; hd.shadowNearPlane = .3f;
                heads[k] = l;
            }
            tail = PointLight("Tail", new Vector3(0, .7f, -2.55f), new Color(1, .06f, .04f), 240, 6);
            under = PointLight("Underglow", new Vector3(0, .12f, 0), new Color(.15f, .85f, 1f), 290, 5.5f);
            hoverA = PointLight("HoverF", new Vector3(0, .1f, 1.7f), new Color(1f, .55f, .15f), 0, 9);
            // presentation rig: soft key + rim that ride with the cab so the livery always reads (racing-game style)
            PointLight("KeyFill", new Vector3(-1.7f, 3.4f, 1.3f), new Color(.42f,.71f,1f), 370, 7f);
            PointLight("KeyFill2", new Vector3(1.7f, 3.4f, -.4f), new Color(.85f,.92f,1f), 260, 7f);
            PointLight("RimFill", new Vector3(1.5f, 2.6f, -3.8f), new Color(.35f,.85f,1f), 285, 6.5f);
            hoverB = PointLight("HoverR", new Vector3(0, .1f, -1.65f), new Color(1f, .55f, .15f), 0, 9);
            var col = gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0, .66f, 0f); col.size = new Vector3(2f, .86f, 5.42f);
            var col2 = gameObject.AddComponent<BoxCollider>(); col2.center = new Vector3(0, 1.12f, -.2f); col2.size = new Vector3(1.7f, .42f, 2.3f);
            var pm = new PhysicsMaterial("Cab") { dynamicFriction = .25f, staticFriction = .3f, bounciness = .12f, frictionCombine = PhysicsMaterialCombine.Average };
            col.sharedMaterial = pm; col2.sharedMaterial = pm;
            var all = GetComponentsInChildren<Renderer>(true);
            glowRenderers = System.Array.FindAll(all, x => System.Array.Exists(x.sharedMaterials, m => m != null && (m.name == "StripOrange" || m.name == "RingGlow" || m.name == "Thrust")));
            tailRenderers = System.Array.FindAll(all, x => System.Array.Exists(x.sharedMaterials, m => m != null && m.name == "TailLight"));
        }

        Light PointLight(string n, Vector3 p, Color c, float lm, float range)
        {
            var g = new GameObject(n); g.transform.SetParent(body, false); g.transform.localPosition = p;
            var l = g.AddComponent<Light>(); g.AddHDLight(LightType.Point);
            l.type = LightType.Point; l.color = c; l.lightUnit = LightUnit.Lumen; l.intensity = lm; l.range = range; l.shadows = LightShadows.None;
            g.GetComponent<HDAdditionalLightData>().volumetricDimmer = n.Contains("Fill") ? 0f : .35f;   // presentation fills never light the fog
            return l;
        }

        internal void SetWorkshopWheelContact(Vehicle vehicle,float deck)
        {
            Visual(vehicle,0,false,0);
            shell.localRotation=Quaternion.identity;
            shell.localPosition=Vector3.zero;
            for(int i=0;i<wheelPivot.Length;i++)
            {
                var pivot=wheelPivot[i];
                pivot.localPosition=WheelPos[i];
                steer[i].localRotation=spin[i].localRotation=Quaternion.identity;
                float low=WorkshopTireBottom(i);
                if(float.IsFinite(low)) pivot.position+=Vector3.up*(deck+.001f-low);
            }
        }

        internal float WorkshopTireBottom(int tire)
        {
            float low=float.PositiveInfinity;
            var mesh=wheelMesh[tire];
            if(mesh)
                foreach(var renderer in mesh.GetComponentsInChildren<MeshRenderer>())
                    low=Mathf.Min(low,renderer.bounds.min.y);
            return low;
        }

        public void Visual(Vehicle v, float fold, bool braking, float thrust)
        {
            for (int i = 0; i < 4; i++)
            {
                var w = v.wheels[i];
                steer[i].localRotation = Quaternion.Euler(0, i < 2 ? v.SteerAngle * (1 - fold) : 0, (WheelPos[i].x < 0 ? -1 : 1) * fold * 70);
                spin[i].localRotation = Quaternion.Euler(w.spin, 0, 0);
                float s = fold < .6f ? 1 : Mathf.Lerp(1, .02f, (fold - .6f) / .4f);
                wheelPivot[i].localScale = Vector3.one * s;
            }
            bool shut = fold > .72f; foreach (var c in covers) if (c.activeSelf != shut) c.SetActive(shut);
            if (brake != null && brake.activeSelf != braking) brake.SetActive(braking);
            // body on its springs: pitch under throttle and brakes, roll in corners, a little heave from the wheels
            var rb = GetComponent<Rigidbody>(); float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            if (rb != null && shell != null)
            {
                var lv = transform.InverseTransformDirection(rb.linearVelocity); var acc = (lv - lastLv) / dt; lastLv = lv;
                acc.x = Mathf.Clamp(acc.x, -25, 25); acc.z = Mathf.Clamp(acc.z, -25, 25);
                accS = Vector3.Lerp(accS, acc, 1 - Mathf.Exp(-dt * 6));
                float comp = 0; foreach (var w in v.wheels) comp += w.compression; comp /= 4;
                bob = Mathf.SmoothDamp(bob, (.3f - comp) * .085f, ref bobVelocity, .09f, .9f, dt);
                float k = 1 - fold;
                var rot = Quaternion.Euler(Mathf.Clamp(-accS.z * .32f, -3.2f, 3.2f) * k, 0, Mathf.Clamp(accS.x * .38f, -4f, 4f) * k);
                var piv = new Vector3(0, .35f, 0);
                shell.localRotation = rot; shell.localPosition = piv - rot * piv + Vector3.up * bob * k;
            }
            tail.intensity = braking ? 900 : 240;
            hoverA.intensity = hoverB.intensity = fold * (1500 + thrust * 3500);
            var te = new Color(1, .05f, .03f) * (braking ? 800 : 200);
            foreach (var r in tailRenderers) { var sm = r.sharedMaterials; for (int k = 0; k < sm.Length; k++) if (sm[k] != null && sm[k].name == "TailLight") Mats.Emit(r, k, te); }
        }
    }
}
