using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// Heat, ported from the web build. Halcyon's drones hunt by line of sight: break it (under bridges, awnings, trees,
    /// in steam) and wait out the search to drop a level. Seen drones telegraph an EMP strike with a red ring on the
    /// ground; dodge it, then ram the drone while it recovers to bring it down. Above 62 m is restricted airspace.
    /// At heat 2+ Halcyon calls the cab itself: talk your way out with a skill check. Holo-masks swap your identity
    /// if nobody's watching.
    /// </summary>
    public class Heat : MonoBehaviour
    {
        public static Heat I;
        public class Drone { public GameObject go, red, blue; public Light spot, strobe; public Transform ring; public Vector3 pos, vel, aim; public string state = "hunt"; public float t, strikeCD, sweep; public bool sees; }
        public class Hail { public object def; public float t; public int[] diffs; }
        public readonly List<Drone> drones = new(); public float heat; public bool seen; public float unseenT, confused, searchTime = 6.5f; public string cover; public Hail hail;
        Vector3 lastKnown; float hailCD = 25, losT, spawnCD; bool wasSeen, steamHint; readonly Rng r = new(77);
        public int Level => Mathf.FloorToInt(heat + 1e-6f);

        public static Heat Create() { var go = new GameObject("Heat"); I = go.AddComponent<Heat>(); return I; }
        public void Reset()
        {
            foreach (var d in drones) if (d.go) Destroy(d.go); drones.Clear();
            heat = 0; seen = false; unseenT = 0; hailCD = 25; hail = null; confused = 0; losT = 0; cover = null; wasSeen = steamHint = false; spawnCD = 0;
            Hud.I?.CloseHail();
        }
        public void Add(float k, string why)
        {
            if (k > 0 && Shift.I != null) k *= Shift.I.HeatMul(why);   // tonight's plate decides how hot things get
            int before = Level; heat = Mathf.Clamp(heat + k, 0, 5);
            if (Level > before)
            {
                if (Level == 1) Run.I?.Bark("heat"); Sfx.Play("chime", .5f, .7f);
                // Halcyon locks on: a few seconds through its eyes
                if (Level >= 2 && ChaseCam.I && !ChaseCam.I.Forced && Run.I != null && Run.I.driving) { ChaseCam.I.Force(4, 4.5f); Hud.I.Banner("HALCYON FEED", $"HEAT {Level}  ·  V to take the wheel back", "#ff5c50", 3f); }
            }
        }

        Drone Spawn(Vector3 carPos)
        {
            float a = r.Range(0, Mathf.PI * 2);
            var d = new Drone { pos = carPos + new Vector3(Mathf.Cos(a) * 90, 60, Mathf.Sin(a) * 90), strikeCD = r.Range(7, 11f), sweep = r.Range(0, 6f) };
            var go = new GameObject("Drone"); go.transform.SetParent(transform, false); go.layer = 13; d.go = go;
            var mb = new MeshBuilder(); var dark = Mats.City("Frame"); var red = Mats.City("Aircraft"); var metal = Mats.City("Metal");
            mb.Box(dark, new Vector3(-.7f, -.18f, -.5f), new Vector3(.7f, .18f, .5f));
            mb.Box(metal, new Vector3(-.35f, .18f, -.3f), new Vector3(.35f, .34f, .3f));
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
            {
                var c = new Vector3(sx * 1.05f, .05f, sz * .8f);
                mb.Box(dark, c - new Vector3(.45f, .03f, .45f), c + new Vector3(.45f, .03f, .45f));
                mb.Box(red, c + new Vector3(-.06f, -.1f, -.06f), c + new Vector3(.06f, -.04f, .06f));
            }
            mb.Box(red, new Vector3(-.5f, -.22f, -.52f), new Vector3(.5f, -.16f, -.48f));
            var body = mb.Bake("Body", go.transform, false); body.transform.localScale = Vector3.one * 1.35f;
            // police strobes: a red and a blue light bar plus a real flashing light, so a drone reads from a block away
            var rbm = new MeshBuilder(); rbm.Box(Mats.City("SigRed"), new Vector3(-.95f, .2f, -.12f), new Vector3(-.15f, .34f, .12f)); d.red = rbm.Bake("StrobeRed", go.transform, false);
            var bbm = new MeshBuilder(); bbm.Box(Mats.City("LampCool"), new Vector3(.15f, .2f, -.12f), new Vector3(.95f, .34f, .12f)); d.blue = bbm.Bake("StrobeBlue", go.transform, false);
            Mats.Emit(d.red.GetComponent<MeshRenderer>(), 0, new Color(1, .05f, .08f) * 900);
            Mats.Emit(d.blue.GetComponent<MeshRenderer>(), 0, new Color(.1f, .3f, 1f) * 900);
            var sgo = new GameObject("Strobe"); sgo.transform.SetParent(go.transform, false); sgo.transform.localPosition = new Vector3(0, .6f, 0);
            d.strobe = sgo.AddComponent<Light>(); sgo.AddHDLight(LightType.Point); d.strobe.type = LightType.Point; d.strobe.range = 22; d.strobe.lightUnit = LightUnit.Lumen; d.strobe.intensity = 9000; d.strobe.shadows = LightShadows.None;
            sgo.GetComponent<HDAdditionalLightData>().affectsVolumetric = false;
            var lg = new GameObject("Search"); lg.transform.SetParent(go.transform, false);
            d.spot = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Spot); d.spot.type = LightType.Spot; d.spot.spotAngle = 30; d.spot.innerSpotAngle = 10;
            d.spot.lightUnit = LightUnit.Lumen; d.spot.intensity = 7000; d.spot.range = 70; d.spot.color = new Color(1f, .9f, .78f);
            lg.GetComponent<HDAdditionalLightData>().volumetricDimmer = .8f;
            // the EMP telegraph ring
            var rm = new MeshBuilder(); var rmat = Mats.City("RingFx"); int n = 40;
            for (int k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n;
                Vector3 P(float aa, float rr) => new(Mathf.Cos(aa) * rr, 0, Mathf.Sin(aa) * rr);
                rm.Quad(rmat, P(a0, 4.7f), P(a1, 4.7f), P(a1, 5.2f), P(a0, 5.2f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
            d.ring = rm.Bake("EmpRing", transform, false).transform; d.ring.gameObject.SetActive(false);
            var mpb = new MaterialPropertyBlock(); var rr2 = d.ring.GetComponent<MeshRenderer>(); mpb.SetVector("_EmissiveColor", new Color(1, .1f, .15f).linear * 8); mpb.SetVector("_UnlitColor", new Vector4(1, .1f, .15f, 1)); rr2.SetPropertyBlock(mpb);
            drones.Add(d); return d;
        }
        void Kill(Drone d, bool quiet)
        {
            if (d.go) Destroy(d.go); if (d.ring) Destroy(d.ring.gameObject);
            if (!quiet && Run.I != null)
            {
                var R = Run.I; Sfx.Play("boom"); CamShake.Kick(.7f); R.S.drones++; int dc = (int)R.S.Deal("droneCash", 30); R.S.cash += dc; R.S.total += dc;
                R.Style(80, "DRONE DOWN", "#ff2a6d"); R.Bark("droneKill", .5f);
            }
        }

        bool Los(Vector3 p, Vector3 car)
        {
            var to = car + Vector3.up - p; return !Physics.Raycast(p, to.normalized, to.magnitude - 2, 1 << 10 | 1 << 0, QueryTriggerInteraction.Ignore);
        }
        string CoverAt(CabController car)
        {
            var p = car.transform.position;
            if (ghost > 0) return "NEW PLATES";
            if (City.I && City.I.TryGetComponent<VaporField>(out var vapor) && vapor.Conceals(p + Vector3.up * .92f))
                return "STEAM COVER";
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.up, 30, 1 << 10 | 1 << 12 | 1 << 0, QueryTriggerInteraction.Ignore)) return p.y < 6 ? "UNDER COVER" : "UNDER COVER";
            return null;
        }
        float ghost;

        public void Tick(float dt, CabController car, RunState run)
        {
            var cp = car.transform.position; ghost = Mathf.Max(0, ghost - dt);
            if (car.flying && cp.y > 62) Add(dt * .07f * (cp.y > 140 ? 2 : 1), "airspace");
            int want = Mathf.Min(5, Level) + (run.finale ? 1 : 0) + (Level > 0 ? (int)run.Deal("extraDrone", 0) : 0);
            spawnCD -= dt;
            if (drones.Count < want && spawnCD <= 0)
            {
                Spawn(cp); spawnCD = 2.5f;
                if (drones.Count == 1) Hud.I.Banner("HALCYON IS WATCHING", "Use bridges, awnings, or steam to break line of sight.", "#ff2a6d", 3.6f);
            }
            while (drones.Count > want) { var d = drones[^1]; drones.RemoveAt(drones.Count - 1); Kill(d, true); }
            confused = Mathf.Max(0, confused - dt);
            losT -= dt;
            if (losT <= 0)
            {
                losT = .12f; float range = 95 * run.Mod("sight", 1) * (Shift.I != null ? Shift.I.SightMul() : 1);
                cover = CoverAt(car);
                if (!steamHint && drones.Count > 0 && cover == "STEAM COVER")
                {
                    steamHint = true;
                    Hud.I.Voice("DOLORES", "Hold here. Their cameras only see a white wall.", true);
                }
                foreach (var d in drones) { float dist = Vector3.Distance(d.pos, cp); d.sees = confused <= 0 && dist < range && (cover == null || dist < 9) && Los(d.pos, cp); }
            }
            bool s = drones.Exists(d => d.sees);
            if (s) { lastKnown = cp; unseenT = 0; }
            else if (drones.Count > 0)
            {
                unseenT += dt;
                if (wasSeen) { Sfx.Play("tick", .5f, .6f); Run.I.Bark("unseen", .6f); }
                if (unseenT > searchTime * run.Mod("search", 1) * (run.crewId == "kiki" ? .7f : 1))
                {
                    unseenT = 0; heat = Mathf.Max(0, Mathf.Ceil(heat) - 1 - .001f); if (heat < .05f) heat = 0;
                    Sfx.Play("chime", .5f, .9f); Hud.I.Pop("LOST THEM", Level > 0 ? $"HEAT {Level}" : "CLEAN", "#9b7bff"); if (Level == 0) Run.I.Bark("lost");
                }
            }
            if (drones.Count == 0 && heat > 0 && Level == 0) heat = Mathf.Max(0, heat - dt * .05f);
            seen = s; wasSeen = s;
            hailCD -= dt;
            if (hail == null && heat >= 2 && hailCD <= 0 && !run.finale)
            {
                var hs = D.Arr("HAILS"); var def = hs[r.Range(0, hs.Count)]; var opts = D.L(D.G(def, "opts"));
                var bases = new Dictionary<string, int> { ["CHARM"] = 10, ["TECH"] = 10, ["NERVE"] = 11, ["STREET"] = 9 };
                var diffs = new int[opts.Count]; for (int i = 0; i < diffs.Length; i++) diffs[i] = bases[(string)D.L(opts[i])[0]] + r.Range(-1, 3);
                hail = new Hail { def = def, t = 11, diffs = diffs }; Sfx.Play("chime", .7f, .6f); Hud.I.Hail(hail, run, i => Answer(i, run)); hailCD = 60;
            }
            if (hail != null) { hail.t -= dt; if (hail.t <= 0) { hail = null; Hud.I.CloseHail(); } }
            for (int i = drones.Count - 1; i >= 0; i--) UpdateDrone(drones[i], dt, car, run);
        }

        void UpdateDrone(Drone d, float dt, CabController car, RunState run)
        {
            d.t += dt; float t = Time.time; var cp = car.transform.position; var f = car.transform.forward; f.y = 0; f.Normalize();
            float gh = cp.y; Vector3 target;
            if (d.state == "hunt")
            {
                if (d.sees)
                {
                    target = new Vector3(cp.x - f.x * 9 + Mathf.Sin(t + d.sweep) * 6, gh + 13, cp.z - f.z * 9 + Mathf.Cos(t + d.sweep) * 6);
                    d.strikeCD -= dt;
                    if (d.strikeCD <= 0 && confused <= 0)
                    {
                        d.state = "telegraph"; d.t = 0; var v = car.rb.linearVelocity;
                        d.aim = new Vector3(cp.x + v.x * 1.15f, 0, cp.z + v.z * 1.15f);
                        d.aim.y = Physics.Raycast(d.aim + Vector3.up * (cp.y + 20), Vector3.down, out var hit, 400, ~(1 << 8 | 1 << 13 | 1 << 2), QueryTriggerInteraction.Ignore) ? hit.point.y + .1f : .1f;
                        d.ring.gameObject.SetActive(true); Sfx.Play("tick", .8f, .5f);
                    }
                }
                else { float a = t * .6f + d.sweep; target = new Vector3(lastKnown.x + Mathf.Cos(a) * 22, Mathf.Max(lastKnown.y, 0) + 26, lastKnown.z + Mathf.Sin(a) * 22); }
            }
            else if (d.state == "telegraph")
            {
                target = d.aim + Vector3.up * 11; float k = d.t / 1.7f;
                d.ring.position = d.aim; d.ring.localScale = Vector3.one * Mathf.Lerp(1.4f, 1, k);
                if (d.t > 1.7f)
                {
                    d.state = "recover"; d.t = 0; d.ring.gameObject.SetActive(false);
                    bool hit = Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(d.aim.x, d.aim.z)) < 5.2f && Mathf.Abs(cp.y - d.aim.y) < 4;
                    if (hit) { Sfx.Play("boom", .8f, 1.6f); CamShake.Kick(.9f); car.rb.linearVelocity *= .45f; car.lift = Mathf.Max(0, car.lift - .2f); Run.I.Damage(1, "emp"); Run.I.Bark("emp"); Run.I.BreakCombo(); Hud.I.Flash(new Color(.5f, .8f, 1f)); }
                    else { Sfx.Play("whoosh", .6f, .7f); Run.I.Style(30, "DODGED", "#4af0ff"); }
                }
            }
            else
            {
                target = d.aim + Vector3.up * 2.4f;
                if (d.t > 2.4f) { d.state = "hunt"; d.t = 0; d.strikeCD = r.Range(9, 14f); }
            }
            var to = target - d.pos; float dist = to.magnitude;
            float maxV = d.state == "recover" ? 14 : d.sees ? 44 : 30;
            var wantV = to * (Mathf.Min(maxV, dist * 2.2f) / Mathf.Max(dist, .01f));
            d.vel = Vector3.Lerp(d.vel, wantV, 1 - Mathf.Exp(-2.6f * dt));
            if (confused > 0) d.vel *= Mathf.Exp(-3 * dt);
            d.pos += d.vel * dt;
            d.go.transform.SetPositionAndRotation(d.pos, Quaternion.Euler(d.vel.z * 1.2f, Mathf.Atan2(d.vel.x, d.vel.z) * Mathf.Rad2Deg, -d.vel.x * 1.2f));
            var look = d.sees ? cp : d.state != "hunt" ? d.aim : new Vector3(d.pos.x + Mathf.Sin(t * 1.3f + d.sweep) * 10, 0, d.pos.z + Mathf.Cos(t * 1.1f + d.sweep) * 10);
            d.spot.transform.rotation = Quaternion.LookRotation((look - d.pos).normalized);
            d.spot.color = d.sees ? new Color(1, .12f, .15f) : d.state == "recover" ? new Color(.3f, .3f, .3f) : new Color(1, .9f, .75f);
            {   // double-flash red, double-flash blue
                float ph = Mathf.Repeat(t * 1.6f + d.sweep, 1); bool flash = Mathf.Repeat(ph * 4, 1) < .5f; bool redSide = ph < .5f;
                bool r0 = flash && redSide, b0 = flash && !redSide;
                if (d.red.activeSelf != r0) d.red.SetActive(r0); if (d.blue.activeSelf != b0) d.blue.SetActive(b0);
                d.strobe.enabled = flash; d.strobe.color = redSide ? new Color(1, .08f, .1f) : new Color(.15f, .35f, 1f);
            }
            float hitD = Vector3.Distance(cp, d.pos);
            bool vulnerable = d.state == "recover" || run.Mod("empRam", 0) > 0 || (car.boosting && d.pos.y < cp.y + 4);
            if (hitD < 2.9f && vulnerable) { drones.Remove(d); Kill(d, false); Add(.25f, "kill"); spawnCD = 8; }
            else if (hitD < 2.4f) car.rb.AddForce((cp - d.pos).normalized * 6, ForceMode.VelocityChange);
        }

        /// <summary>Did anything of Halcyon's see this spot just now? Its hunting drones within 80 m, or a patrol drone within 50 m, with a clear line.</summary>
        public bool Witnessed(Vector3 p)
        {
            foreach (var d in drones) if (Vector3.Distance(d.pos, p) < 80 && Los(d.pos, p)) return true;
            if (Peds.I != null) foreach (var w in Peds.I.wardens) if (w && Vector3.Distance(w.position, p) < 35 && Los(w.position + Vector3.up * 1.6f, p)) return true;
            return AmbientDrones.I != null && AmbientDrones.I.Sees(p, 50);
        }

        public void UseMask(CabController car, RunState run)
        {
            if (run.masks <= 0) { Sfx.Play("hit", .4f, 1.5f); Hud.I.Voice("DOLORES", "We're out of spare plates, so I'm afraid we're stuck being ourselves."); return; }
            run.masks--;
            if (!seen)
            {
                heat = Mathf.Max(0, heat - 1.6f); ghost = 3.5f; unseenT = 0;
                foreach (var d in drones) { d.sees = false; d.state = "hunt"; d.ring.gameObject.SetActive(false); }
                lastKnown = car.transform.position + new Vector3(r.Range(-120, 120f), 0, r.Range(-120, 120f));
                Sfx.Play("chime", .7f, 1.6f); Hud.I.Pop("NEW PLATES", "HEAT -1", "#9b7bff"); Run.I.Bark("maskOk"); Hud.I.Flash(new Color(.6f, .4f, 1));
            }
            else { Add(1, "mask"); Sfx.Play("hit", .4f, 1.5f); Hud.I.Pop("THEY SAW THAT", "HEAT +1", "#ff2a6d"); Run.I.Bark("maskFail"); }
        }
        public void Answer(int i, RunState run)
        {
            if (hail == null) return; var opts = D.L(D.G(hail.def, "opts")); if (i >= opts.Count) return;
            var o = D.L(opts[i]); string skill = (string)o[0]; int diff = hail.diffs[i];
            int d1 = Random.Range(1, 7), d2 = Random.Range(1, 7); int sk = run.Skill(skill);
            bool win = d1 + d2 == 12 || (d1 + d2 != 2 && d1 + d2 + sk >= diff);
            hail = null;
            if (win) { heat = Mathf.Max(0, heat - 1.8f); confused = 7; foreach (var d in drones) { d.state = "hunt"; d.ring.gameObject.SetActive(false); } }
            else Add(.8f, "hail");
            Hud.I.HailResult(new Roll { skill = skill, d1 = d1, d2 = d2, sk = sk, diff = diff, win = win }, win ? (string)o[2] : (string)o[3]);
        }
    }
}
