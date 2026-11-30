using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The dispatch board. A few jobs wait around town as light beacons; take one by stopping for the fare (or driving
    /// through a parcel or contract beacon), then deliver before the meter runs out. Fares talk; tips come from style;
    /// every passenger has a trait that bends the ride.
    /// </summary>
    public class Jobs : MonoBehaviour
    {
        public static Jobs I;
        public enum Kind { Fare, Parcel, Stunt, Hot }
        public class Job
        {
            public Kind kind; public Vector3 from, to; public Peds.Ped ped; public Beacon beacon; public string name; public int face;
            public float time, timeMax, pay, styleGoal; public bool taken; public int hullAtStart; public Trait trait;
        }
        public readonly List<Job> board = new(); public Job active;
        public class Ride { public int near, smash, nitro; public float air, drift; }
        public static Ride ride = new();
        readonly List<Beacon> pool = new(); Rng r = new(5); Beacon dest; float refill;
        public static Jobs Create() { var go = new GameObject("Jobs"); I = go.AddComponent<Jobs>(); return I; }

        public static readonly Dictionary<Kind, Color> KindCol = new() { [Kind.Fare] = new Color(1f, .78f, .3f), [Kind.Parcel] = new Color(.25f, .85f, 1f), [Kind.Stunt] = new Color(1f, .3f, .62f), [Kind.Hot] = new Color(1f, .28f, .22f) };
        public static readonly Dictionary<Kind, string> KindName = new() { [Kind.Fare] = "FARE", [Kind.Parcel] = "PARCEL", [Kind.Stunt] = "STUNT CONTRACT", [Kind.Hot] = "HOT CARGO" };

        public void Clear()
        {
            foreach (var j in board) { if (j.ped != null && Peds.I != null) Peds.I.Remove(j.ped); j.beacon?.Off(); }
            board.Clear(); if (active != null) { if (active.ped != null && Peds.I != null) Peds.I.Remove(active.ped); active = null; }
            dest?.Off(); foreach (var b in pool) b.Off();
        }
        Beacon Get() { foreach (var b in pool) if (!b.on) return b; var nb = Beacon.Make(transform); pool.Add(nb); return nb; }
        Run R => Run.I;

        public void Fill()
        {
            r = new Rng(R.seed + R.district * 31);
            for (int k = 0; k < Mods.Stats.jobs; k++) AddJob();
        }

        void AddJob()
        {
            var spots = City.I.hailSpots; if (spots.Count < 4) return;
            var pp = R.car.transform.position;
            Vector3 from = spots[0]; bool ok = false;
            for (int t = 0; t < 40; t++) { var s = spots[r.I(0, spots.Count)]; float d = (s - pp).magnitude; if (d > 40 && d < 260 && !Near(s)) { from = s; ok = true; break; } }
            if (!ok) from = spots[r.I(0, spots.Count)];
            float roll = r.F * (1 + R.theme.fares * .2f);
            var kind = roll < .55f * R.theme.fares ? Kind.Fare : roll < .8f ? Kind.Parcel : roll < .95f ? Kind.Stunt : Kind.Hot;
            if (R.district == 0 && board.Count == 0) kind = Kind.Fare;
            var j = new Job { kind = kind, from = from };
            Vector3 to = from; for (int t = 0; t < 50; t++) { var s = spots[r.I(0, spots.Count)]; float d = (s - from).magnitude; if (d > 120 && d < 320) { to = s; break; } }
            j.to = to;
            float dist = (j.to - j.from).magnitude;
            j.timeMax = (dist / 11f + 14) * Mods.Stats.fareTime;
            j.pay = kind switch { Kind.Fare => 34 + dist * .2f, Kind.Parcel => 26 + dist * .17f, Kind.Stunt => 40 + R.district * 12, _ => 70 + dist * .3f } * (1 + R.district * .12f);
            if (kind == Kind.Stunt) { j.styleGoal = 900 + R.district * 250; j.timeMax = 32 * Mods.Stats.fareTime; j.to = j.from; }
            j.beacon = Get(); j.beacon.Show(j.from, KindCol[kind], kind == Kind.Fare ? 0 : 1);
            if (kind == Kind.Fare)
            {
                j.name = Fares.Name(r); j.face = r.I(1, 1 << 20);
                var toward = Peds.I.NearestFacadeDir(from);
                j.ped = Peds.I.Spawn(Peds.Passengers[r.I(0, Peds.Passengers.Length)], from + toward * .4f, Quaternion.LookRotation(-toward));
                j.ped.clip = "Wave";
                j.trait = R.district == 0 && board.Count == 0 ? null : r.Pick(Trait.All);
            }
            board.Add(j);
        }
        bool Near(Vector3 s) { foreach (var j in board) if ((j.from - s).magnitude < 25) return true; return false; }

        void Update()
        {
            if (R == null || !R.driving || R.boss) return;
            var car = R.car; var p = car.transform.position; float sp = car.Speed; float dt = Time.deltaTime;
            if (active == null)
            {
                foreach (var j in board)
                {
                    var d = j.from - p; d.y = 0;
                    bool take = j.kind == Kind.Fare ? d.magnitude < 8f && sp < 5 && !car.flying && car.fold < .1f : d.magnitude < 6f;
                    if (take) { Take(j); break; }
                }
            }
            else Tick(active, p, sp, dt);
            if (board.Count < Mods.Stats.jobs && (refill -= dt) < 0) { refill = 4; AddJob(); }
        }

        void Take(Job j)
        {
            board.Remove(j); active = j; j.taken = true; j.time = j.timeMax; j.beacon.Off(); j.hullAtStart = R.hull;
            Style.rideStyle = 0; ride = new Ride();
            if (j.trait?.id == "wedding") { j.timeMax *= .5f; j.time = j.timeMax; }
            if (j.trait?.id == "wanted") R.AddHeat(1);
            if (j.ped != null) { Peds.I.Remove(j.ped); j.ped = null; }
            Sfx.Play("chime");
            if (j.kind == Kind.Fare)
            {
                Hud.I.Talk(j.name.ToUpperInvariant(), "ffd36a", Fares.Hello(r), Painter.Face(j.face), 7);
                if (j.trait != null) Hud.I.Banner(j.trait.name, j.trait.rule);
            }
            else if (j.kind == Kind.Hot) { R.AddHeat(1.5f); Hud.I.Banner("HOT CARGO", "Corp property. They want it back."); }
            else if (j.kind == Kind.Stunt) Hud.I.Banner("STUNT CONTRACT", "Earn " + Mathf.RoundToInt(j.styleGoal) + " style before the clock runs out.");
            else Hud.I.Banner("PARCEL", "Fragile-ish. Drop it at the beacon.");
            if (j.kind != Kind.Stunt) { dest ??= Beacon.Make(transform); dest.Show(j.to, new Color(.3f, 1f, .7f), 2); }
        }

        void Tick(Job j, Vector3 p, float sp, float dt)
        {
            j.time -= dt;
            if (j.kind == Kind.Stunt)
            {
                float got = Style.rideStyle + Style.chain * Style.Mult;
                if (got >= j.styleGoal) Complete(j, 1.15f);
                else if (j.time <= 0) Fail(j, "Contract lapsed.");
                return;
            }
            var d = j.to - p; d.y = 0;
            bool arrive = j.kind == Kind.Fare ? d.magnitude < 8.5f && sp < 7 && R.car.fold < .1f : d.magnitude < 7f;
            if (arrive) Complete(j, 1 + Mathf.Clamp01(j.time / j.timeMax) * .5f);
            else if (j.time <= 0) Fail(j, j.kind == Kind.Fare ? "Your fare bailed out at a red light." : "Too late. Delivery refused.");
        }

        void Complete(Job j, float bonus)
        {
            Style.Bank();
            bool clean = R.hull >= j.hullAtStart;
            float tip = j.kind == Kind.Fare ? Style.rideStyle / 60f * Mods.Stats.tip * (Mods.Has("smooth") && clean ? 2 : 1) : 0;
            float tm = 1; var t = j.trait?.id;
            if (t == "gambler") tm = clean ? 1 + .5f * ride.near : 1;
            else if (t == "pacifist") tm = ride.smash == 0 && clean ? 1.8f : .5f;
            else if (t == "junkie") tm = 1 + .35f * ride.air;
            else if (t == "wanted" || t == "wedding") tm = 2;
            else if (t == "sick") tm = ride.drift < 1 ? 1.7f : .6f;
            else if (t == "talker") tm = clean ? 1.2f : 1;
            int pay = Mathf.RoundToInt(j.pay * bonus * tm * R.PayMult + tip + (t == "spender" ? 25 * ride.nitro : 0));
            R.Earn(pay, false); R.jobsDone++;
            Sfx.Play("coin", 1, 1.25f);
            if (j.kind == Kind.Fare)
            {
                var ped = Peds.I.Spawn(Peds.Passengers[r.I(0, Peds.Passengers.Length)], j.to, Quaternion.identity); ped.clip = "Wave";
                StartCoroutine(Vanish(ped));
                Hud.I.Talk(j.name.ToUpperInvariant(), "ffd36a", Fares.Goodbye(r, bonus > 1.05f || tip > 10) + "   +" + pay + "¢", Painter.Face(j.face), 6);
            }
            else Hud.I.Banner(KindName[j.kind] + " DONE", "+" + pay + "¢");
            dest?.Off(); active = null; refill = 1.5f;
        }
        System.Collections.IEnumerator Vanish(Peds.Ped ped) { yield return new WaitForSeconds(4); if (Peds.I != null) Peds.I.Remove(ped); }
        void Fail(Job j, string why)
        {
            Hud.I.Banner("JOB LOST", why); Sfx.Play("hit", .6f, .6f); R.AddHeat(.2f);
            dest?.Off(); active = null; refill = 1;
        }
        public Vector3? Target => active != null ? (active.kind == Kind.Stunt ? (Vector3?)null : active.to) : null;
    }

    /// <summary>A job beacon: a column of light, a turning ring of dashes on the ground and a point light.</summary>
    public class Beacon : MonoBehaviour
    {
        public bool on; Transform ring; Light l; MeshRenderer[] rends; MaterialPropertyBlock mpb;
        public static Beacon Make(Transform parent)
        {
            var go = new GameObject("Beacon"); go.transform.SetParent(parent, false); var b = go.AddComponent<Beacon>();
            var ring = new MeshBuilder(); var m = Mats.City("RingFx"); int n = 36; float r0 = 2.6f, r1 = 3.1f;
            for (int k = 0; k < n; k++)
            {
                if (k % 3 == 2) continue;
                float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n;
                Vector3 P(float a, float rr) => new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                ring.Quad(m, P(a0, r0), P(a1, r0), P(a1, r1), P(a0, r1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
            b.ring = ring.Bake("Ring", go.transform, false).transform; b.ring.localPosition = Vector3.up * .06f;
            var beam = new MeshBuilder(); var bm = Mats.City("BeaconFx");
            for (int k = 0; k < 3; k++) { float a = k * Mathf.PI / 3; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.1f; beam.Quad(bm, -d, d, d + Vector3.up * 90, -d + Vector3.up * 90, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); }
            beam.Bake("Beam", go.transform, false);
            var lg = new GameObject("L"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = Vector3.up * 2.5f;
            b.l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); b.l.type = LightType.Point; b.l.lightUnit = LightUnit.Lumen; b.l.intensity = 2600; b.l.range = 12;
            lg.GetComponent<HDAdditionalLightData>().volumetricDimmer = .4f;
            b.rends = go.GetComponentsInChildren<MeshRenderer>(); b.mpb = new MaterialPropertyBlock();
            go.SetActive(false); return b;
        }
        public void Show(Vector3 p, Color c, int style)
        {
            on = true; gameObject.SetActive(true); transform.position = p; l.color = c;
            var lin = c.linear * 6;
            foreach (var r in rends) { r.GetPropertyBlock(mpb); mpb.SetVector("_EmissiveColor", lin); mpb.SetVector("_UnlitColor", new Vector4(c.r, c.g, c.b, 1)); r.SetPropertyBlock(mpb); }
            transform.localScale = style == 2 ? Vector3.one * 1.3f : Vector3.one;
        }
        public void Off() { on = false; if (this != null) gameObject.SetActive(false); }
        void Update() { ring.Rotate(0, Time.deltaTime * 50, 0); }
    }
}
