using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The finale. The Spire rises from the plaza in Corp Heights; the Warden gunship circles it, shielded by four
    /// pylons. Ram each pylon to break it, then ram the exposed core three times as it drops to the plaza, all before
    /// dawn. The Warden lobs plasma at you the whole time.
    /// </summary>
    public class Spire : MonoBehaviour
    {
        public static Spire I;
        Vector3 c; readonly List<GameObject> pylons = new(); GameObject warden, core; Light coreLight; float t, fireCool, coreT; int coreHits; bool active, exposed, dropped;
        readonly List<(Transform t, Vector3 v)> bolts = new();
        static Material M(string n) => Mats.City(n);

        public static void Build(City city)
        {
            if (I != null) I.Cleanup();
            var go = new GameObject("Spire"); I = go.AddComponent<Spire>(); I.c = city.SpireCenter; I.Make();
        }
        public void Cleanup() { foreach (var b in bolts) if (b.t != null) Destroy(b.t.gameObject); bolts.Clear(); Destroy(gameObject); I = null; }

        void Make()
        {
            // the tower: stacked tapering octagonal drums with lit seams
            var mb = new MeshBuilder();
            float y = .2f; float rad = 9;
            for (int k = 0; k < 14; k++)
            {
                float h = k == 0 ? 12 : 9; float r1 = rad * (k == 0 ? 1 : .94f);
                Drum(mb, c, y, y + h, rad, r1, k % 3 == 0 ? M("Wall_metal") : M("Glass"));
                Drum(mb, c, y + h - .3f, y + h + .3f, r1 + .25f, r1 + .25f, M("LampCool"));
                y += h; rad = r1;
            }
            Drum(mb, c, y, y + 30, 2, .2f, M("Metal"));
            mb.Bake("Tower", transform, true);
            SpotLight(c + new Vector3(0, y + 8, 0), new Color(1f, .3f, .5f), 60000, 120);
            // pylons
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2 + Mathf.PI / 4; var p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 19;
                var pm = new MeshBuilder(); Drum(pm, p, .2f, 6, 1.4f, 1f, M("Frame")); Drum(pm, p, 6, 8.5f, .7f, .7f, M("LeafGlowPink")); Drum(pm, p, 3, 3.3f, 1.6f, 1.6f, M("LeafGlowPink"));
                var g = pm.Bake("Pylon", transform, false); var cc = g.AddComponent<CapsuleCollider>(); cc.center = p + Vector3.up * 4; cc.height = 8; cc.radius = 1.4f;
                var l = SpotLight(p + Vector3.up * 9, new Color(1f, .3f, .6f), 8000, 22, true); l.transform.SetParent(g.transform, true);
                pylons.Add(g);
            }
            // the Warden: a gunship circling above the tower base
            var wm = new MeshBuilder();
            wm.Box(M("Frame"), new Vector3(-6, -1, -3), new Vector3(6, 1.2f, 3)); wm.Box(M("Metal"), new Vector3(-2.5f, 1.2f, -2), new Vector3(2.5f, 2.4f, 2));
            wm.Box(M("Aircraft"), new Vector3(-6.1f, -.3f, -3.1f), new Vector3(6.1f, .1f, -2.9f)); wm.Box(M("Aircraft"), new Vector3(-6.1f, -.3f, 2.9f), new Vector3(6.1f, .1f, 3.1f));
            for (int s = -1; s <= 1; s += 2) wm.Box(M("Frame"), new Vector3(s * 6, -.4f, -1.2f), new Vector3(s * 9.5f, .4f, 1.2f));
            warden = wm.Bake("Warden", transform, false);
            var wl = SpotLight(Vector3.zero, new Color(1f, .25f, .2f), 30000, 90); wl.transform.SetParent(warden.transform, false); wl.transform.localRotation = Quaternion.Euler(90, 0, 0);
            // the core (hidden until the shields fall)
            var cm = new MeshBuilder(); Drum(cm, Vector3.zero, -1.2f, 1.2f, 1.6f, 1.6f, M("LeafGlowCyan")); Drum(cm, Vector3.zero, -.3f, .3f, 2.3f, 2.3f, M("Aircraft"));
            core = cm.Bake("Core", transform, false); core.SetActive(false);
            coreLight = SpotLight(Vector3.zero, new Color(.3f, .9f, 1f), 9000, 25, true); coreLight.transform.SetParent(core.transform, false);
        }
        static void Drum(MeshBuilder mb, Vector3 c, float y0, float y1, float r0, float r1, Material m)
        {
            for (int k = 0; k < 8; k++)
            {
                float a0 = k * Mathf.PI / 4, a1 = (k + 1) * Mathf.PI / 4;
                Vector3 A(float a, float r, float y) => c + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                mb.Quad(m, A(a1, r0, y0), A(a0, r0, y0), A(a0, r1, y1), A(a1, r1, y1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
            for (int k = 0; k < 8; k++)
            {
                float a0 = k * Mathf.PI / 4, a1 = (k + 1) * Mathf.PI / 4;
                mb.Quad(m, c + Vector3.up * y1, c + Vector3.up * y1, c + new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1), c + new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
        }
        Light SpotLight(Vector3 p, Color col, float lm, float range, bool point = false)
        {
            var g = new GameObject("L"); g.transform.SetParent(transform, false); g.transform.position = p; if (!point) g.transform.rotation = Quaternion.Euler(90, 0, 0);
            var l = g.AddComponent<Light>(); g.AddHDLight(point ? LightType.Point : LightType.Spot); l.type = point ? LightType.Point : LightType.Spot; if (!point) { l.spotAngle = 70; l.innerSpotAngle = 30; }
            l.color = col; l.lightUnit = LightUnit.Lumen; l.intensity = lm; l.range = range; return l;
        }

        public void Begin() { active = true; Hud.I.Banner("THE WARDEN", "Ram the four shield pylons. Then break its heart before dawn."); }
        public int PylonsLeft => pylons.Count;
        public int CoreHits => coreHits;

        void Update()
        {
            t += Time.deltaTime;
            var R = Run.I;
            float wa = t * .18f; var wp = c + new Vector3(Mathf.Cos(wa) * 34, 32 + Mathf.Sin(t * .7f) * 2, Mathf.Sin(wa) * 34);
            warden.transform.position = wp - c; warden.transform.localPosition = wp; warden.transform.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(wa), 0, Mathf.Cos(wa)));
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var b = bolts[i]; if (b.t == null) { bolts.RemoveAt(i); continue; }
                b.t.position += b.v * Time.deltaTime; bolts[i] = b;
                if (R != null && Vector3.Distance(b.t.position, R.car.transform.position + Vector3.up) < 2.2f) { R.Damage(1, "plasma"); Destroy(b.t.gameObject); bolts.RemoveAt(i); continue; }
                if (b.t.position.y < 0) { Destroy(b.t.gameObject); bolts.RemoveAt(i); }
            }
            if (!active || R == null || !R.driving) return;
            var cp = R.car.transform.position;
            // plasma
            if ((fireCool -= Time.deltaTime) < 0)
            {
                fireCool = exposed ? 1.6f : 2.6f;
                var lead = cp + R.car.rb.linearVelocity * .9f; var dir = (lead - wp).normalized;
                var bg = new MeshBuilder(); bg.Box(M("Aircraft"), -Vector3.one * .45f, Vector3.one * .45f);
                var bolt = bg.Bake("Plasma", transform, false).transform; bolt.position = wp; bolts.Add((bolt, dir * 30));
                Sfx.Play("whoosh", .6f, .7f);
            }
            // pylons
            for (int i = pylons.Count - 1; i >= 0; i--)
            {
                var pc = pylons[i].GetComponent<CapsuleCollider>(); var pp = pc.center; pp.y = cp.y;
                if (Vector3.Distance(pp, cp) < 3.4f && R.car.Speed > 9)
                {
                    Destroy(pylons[i]); pylons.RemoveAt(i); Style.Add("PYLON DOWN", 300); CamShake.Kick(1); Sfx.Play("boom");
                    Hud.I.Banner(pylons.Count > 0 ? pylons.Count + " PYLONS LEFT" : "SHIELDS DOWN", pylons.Count > 0 ? "Keep ramming." : "The core is dropping. Ram it three times!");
                }
            }
            if (pylons.Count == 0 && !exposed) { exposed = true; core.SetActive(true); coreT = 0; dropped = false; }
            if (exposed)
            {
                coreT += Time.deltaTime;
                float h = dropped ? Mathf.Lerp(2.2f, 30, Mathf.Clamp01((coreT - 7) / 2)) : Mathf.Lerp(30, 2.2f, Mathf.Clamp01(coreT / 2.5f));
                if (!dropped && coreT > 2.5f) { dropped = true; coreT = 0; }
                if (dropped && coreT > 9) { dropped = false; coreT = 0; }
                core.transform.position = c + Vector3.up * h; core.transform.Rotate(0, Time.deltaTime * 90, 0);
                if (h < 3.5f && Vector3.Distance(core.transform.position, cp + Vector3.up) < 3.6f && R.car.Speed > 8)
                {
                    coreHits++; Style.Add("CORE HIT", 400); CamShake.Kick(1.4f); Sfx.Play("boom"); dropped = true; coreT = 7;
                    if (coreHits >= 3) { active = false; core.SetActive(false); warden.SetActive(false); foreach (var b in bolts) if (b.t != null) Destroy(b.t.gameObject); bolts.Clear(); Hud.I.Banner("THE WARDEN FALLS", "Two eggs. One off switch."); R.Victory(); }
                    else Hud.I.Banner("CORE HIT " + coreHits + "/3", "Again!");
                }
            }
        }
        public Vector3 Target => exposed ? c : (pylons.Count > 0 ? pylons[0].GetComponent<CapsuleCollider>().center : c);
    }
}
