using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// Street traffic and sky traffic. Ground cars are full physics vehicles (<see cref="TrafficCar"/>) following lane
    /// waypoints that this class generates node to node (left-hand driving, curved turns through junctions). Flying
    /// spinners cruise sky lanes. A pool of real headlight spots follows the cars nearest the camera.
    /// </summary>
    public class Traffic : MonoBehaviour
    {
        public static Traffic I;
        class Spinner { public Transform t; public Vector3 dir; public float speed, phase, alt; }
        public readonly List<TrafficCar> cars = new(); readonly List<Spinner> spinners = new(); readonly List<Light> pool = new();
        City city; Rng r; float poolT;
        // which car each pooled headlight is lit on, and how far it has faded in (0..1)
        readonly List<TrafficCar> slotCar = new(); readonly List<float> slotK = new(); readonly List<bool> slotLeaving = new();
        const float Lane = 2.48f;
        static readonly Color[] Paints = { new(.5f, .49f, .46f), new(.05f, .055f, .06f), new(.12f, .14f, .2f), new(.3f, .05f, .05f), new(.38f, .36f, .3f), new(.45f, .3f, .05f), new(.06f, .16f, .16f), new(.2f, .06f, .26f) };

        public static Traffic Create(City c, int count, int sky) { var go = new GameObject("Traffic"); I = go.AddComponent<Traffic>(); I.Build(c, count, sky); return I; }

        struct Kind { public string file, root, wheel; public Vector3 half; public float wheelZf, wheelZr, track, radius; }

        void Build(City c, int count, int sky)
        {
            city = c; r = new Rng(77);
            var kinds = new List<Kind>
            {
                new() { file = "traffic", root = "Veh_0", half = new(.9f, .65f, 2.25f), wheelZf = 1.45f, wheelZr = -1.4f, track = .78f, radius = .32f },
                new() { file = "traffic", root = "Veh_1", half = new(.98f, 1f, 2.3f), wheelZf = 1.5f, wheelZr = -1.45f, track = .8f, radius = .33f },
                new() { file = "traffic", root = "Veh_2", half = new(.97f, 1f, 2.2f), wheelZf = 1.4f, wheelZr = -1.4f, track = .8f, radius = .34f },
                new() { file = "traffic", root = "Veh_3", half = new(.8f, .72f, 1.52f), wheelZf = .95f, wheelZr = -.95f, track = .65f, radius = .3f },
            };
            if (Resources.Load<TextAsset>("Models/kei") != null) { var k = new Kind { file = "kei", root = "Veh_kei", wheel = "KeiWheel", half = new(.85f, .95f, 1.6f), wheelZf = .75f, wheelZr = -1.35f, track = .72f, radius = .3f }; kinds.Add(k); kinds.Add(k); kinds.Add(k); }
            // rebuilt fleet (hand-built bodies, baked liveries) replaces the old blockout cars
            bool kei3 = Resources.Load<TextAsset>("Models/kei3") != null, cab3 = Resources.Load<TextAsset>("Models/cab3") != null;
            if (kei3 || cab3) kinds.Clear();
            if (kei3) { var k = new Kind { file = "kei3", root = "Veh_kei", wheel = "KeiWheel", half = new(.75f, .95f, 1.76f), wheelZf = 1.02f, wheelZr = -1.02f, track = .64f, radius = .30f }; kinds.Add(k); kinds.Add(k); kinds.Add(k); }
            if (cab3) { var k = new Kind { file = "cab3", root = "Cab", wheel = "Wheel", half = new(1.04f, .55f, 2.86f), wheelZf = 1.70f, wheelZr = -1.65f, track = .88f, radius = .40f }; kinds.Add(k); kinds.Add(k); }
            for (int n = 0; n < count; n++) Spawn(kinds[r.Range(0, kinds.Count)]);
            // sky traffic: the same cars, flying. Streams follow the street grid at three altitudes, one direction per side,
            // so from the street you look up at rivers of headlights and tail lights crossing between the towers.
            bool hy = false;
            var sn = Nsm.Get(hy ? "hy_taxi_lo" : "traffic"); var kn = hy ? Nsm.Get("hy_kei_lo") : null;
            float[] alts = { 36f, 62f, 108f };
            for (int k = 0; k < sky; k++)
            {
                bool kei = hy && r.Chance(.45f);
                var go = new GameObject("Flyer"); go.transform.SetParent(transform, false); go.layer = 9;
                var body = hy ? (kei ? kn : sn).Spawn("Body", go.transform) : sn.Spawn("Spinner", go.transform);
                if (hy && !kei) { int pk = r.Range(0, 3); var hl = pk == 0 ? null : Mats.Model("hy_taxi_lo", pk == 1 ? "HY_taxi_v1" : "HY_taxi_v2"); if (hl != null && hl.name.StartsWith("HY_taxi")) foreach (var mr in body.GetComponentsInChildren<MeshRenderer>()) { var ms = mr.sharedMaterials; for (int q = 0; q < ms.Length; q++) if (ms[q] != null && ms[q].name == "HY_taxi") ms[q] = hl; mr.sharedMaterials = ms; } }
                if (!hy) Mats.TintNamed(body, "Paint", Paints[r.Range(0, Paints.Length)].linear);
                if (hy) { var lod = AddLod(go.transform, body, kei ? "hy_kei_lo" : "hy_taxi_lo", "Body", 0); }
                foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true)) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // thruster pads under the four corners and a light bar so they read as flying from below
                var mb = new MeshBuilder(); var pad = Mats.City(r.Chance(.6f) ? "LampCool" : "Lantern");
                float hx = kei ? .7f : .75f, hz = kei ? 1.2f : 1.6f;
                foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f }) mb.Box(pad, new Vector3(sx * hx - .22f, .12f, sz * hz - .22f), new Vector3(sx * hx + .22f, .16f, sz * hz + .22f));
                mb.Bake("Thrusters", go.transform, false);
                int ai = r.Range(0, alts.Length); float alt = alts[ai] + r.Range(-2.5f, 2.5f);
                bool alongX = r.Chance(.5f); int line = r.Range(0, (alongX ? c.nz : c.nx) + 1);
                float sgn = ((line + ai) % 2 == 0) ? 1 : -1;            // stream direction alternates per street and altitude
                var dir = alongX ? new Vector3(sgn, 0, 0) : new Vector3(0, 0, sgn);
                float off = (r.Chance(.5f) ? 2.6f : -2.6f) + (ai - 1) * 1.5f;
                float lane = line * City.P + off;
                var p = alongX ? new Vector3(r.Range(-200, c.SizeX + 200), alt, lane) : new Vector3(lane, alt, r.Range(-200, c.SizeZ + 200));
                go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir));
                // headlights: volumetric beams cutting forward through the rain (the nearest-to-centre two dozen), tail glow on all
                {
                    var tl = new MeshBuilder(); float hz2 = kei ? 1.75f : 2.36f;
                    tl.Box(Mats.City("SigRed"), new Vector3(-.6f, .55f, -hz2 - .02f), new Vector3(.6f, .62f, -hz2 + .01f));
                    tl.Box(Mats.City("LampCool"), new Vector3(-.7f, .45f, hz2 - .02f), new Vector3(-.4f, .52f, hz2 + .01f)); tl.Box(Mats.City("LampCool"), new Vector3(.4f, .45f, hz2 - .02f), new Vector3(.7f, .52f, hz2 + .01f));
                    tl.Bake("Lamps", go.transform, false);
                }
                if (k < 26)
                {
                    var hg = new GameObject("Beam"); hg.transform.SetParent(go.transform, false); hg.transform.localPosition = new Vector3(0, .5f, kei ? 1.8f : 2.4f); hg.transform.localRotation = Quaternion.Euler(9, 0, 0);
                    var hl = hg.AddComponent<Light>(); hg.AddHDLight(LightType.Spot); hl.type = LightType.Spot; hl.spotAngle = 28; hl.innerSpotAngle = 10; hl.color = new Color(.85f, .92f, 1f);
                    hl.lightUnit = LightUnit.Lumen; hl.intensity = 9000; hl.range = 60; hl.shadows = LightShadows.None;
                    var hhd = hg.GetComponent<HDAdditionalLightData>(); hhd.volumetricDimmer = 1.6f; hhd.fadeDistance = 400; hhd.volumetricFadeDistance = 260;
                }
                if (k < 14)
                {
                    var lg = new GameObject("Glow"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0, -.4f, 0);
                    var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); l.type = LightType.Point; l.color = pad.name.Contains("Cool") ? new Color(.5f, .8f, 1f) : new Color(1f, .6f, .25f); l.lightUnit = LightUnit.Lumen; l.intensity = 1400; l.range = 12;
                    lg.GetComponent<HDAdditionalLightData>().fadeDistance = 260;
                }
                spinners.Add(new Spinner { t = go.transform, dir = dir, speed = r.Range(18f, 34f) * (ai == 2 ? 1.3f : 1), phase = r.Range(0, 6.28f), alt = alt });
            }
            for (int k = 0; k < 10; k++)
            {
                var lg = new GameObject("CarLight"); lg.transform.SetParent(transform, false);
                var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Spot); l.type = LightType.Spot; l.spotAngle = 60; l.innerSpotAngle = 20; l.color = new Color(1, .9f, .75f); l.lightUnit = LightUnit.Lumen; l.intensity = 1800; l.range = 40; l.shadows = LightShadows.None;
                var hd = lg.GetComponent<HDAdditionalLightData>(); hd.volumetricDimmer = 1.2f; hd.fadeDistance = 200;
                pool.Add(l); l.enabled = false; slotCar.Add(null); slotK.Add(0); slotLeaving.Add(false);
            }
        }

        /// <summary>Distance LOD: the light mesh up close, a very light one past ~25 m, using the same livery.</summary>
        GameObject AddLod(Transform parent, GameObject lo, string loFile, string root, int pick)
        {
            if (lo == null || !loFile.EndsWith("_lo")) return null;
            string vf = loFile.Substring(0, loFile.Length - 3) + "_vlo";
            if (Resources.Load<TextAsset>("Models/" + vf) == null) return null;
            var v = Nsm.Get(vf).Spawn(root, parent);
            if (pick > 0)
            {
                var alt = Mats.Model(vf, pick == 1 ? "HY_taxi_v1" : "HY_taxi_v2");
                if (alt != null && alt.name.StartsWith("HY_taxi"))
                    foreach (var rr in v.GetComponentsInChildren<Renderer>(true)) { var sm = rr.sharedMaterials; for (int q = 0; q < sm.Length; q++) if (sm[q] != null && sm[q].name == "HY_taxi") sm[q] = alt; rr.sharedMaterials = sm; }
            }
            foreach (var t in v.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = parent.gameObject.layer;
            var lg = parent.gameObject.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(.05f, lo.GetComponentsInChildren<Renderer>(true)), new LOD(.003f, v.GetComponentsInChildren<Renderer>(true)) });
            lg.RecalculateBounds();
            return v;
        }

        // Preserve separate wheel pivots. Share static coachwork across the fleet and batch by paint.
        static readonly Dictionary<string,(Mesh mesh,Material[] materials)> shells=new();
        GameObject FleetPart(Kind k,string part,Transform parent){
            if(k.file!="cab3"&&k.file!="kei3")return Nsm.Get(k.file).Spawn(part,parent);
            string key=k.file+"/"+part;
            if(!shells.TryGetValue(key,out var asset)||!asset.mesh){
                var prototype=Nsm.Get(k.file).Spawn(part,parent);
                var batch=new MeshBuilder();
                foreach(var mf in prototype.GetComponentsInChildren<MeshFilter>()){
                    var rend=mf.GetComponent<MeshRenderer>();
                    if(!rend||!rend.enabled||mf.name.StartsWith("ArchCover")||mf.name.StartsWith("Wing")||mf.name.StartsWith("HoopRib")||mf.name=="FinL"||mf.name=="FinR"||mf.name=="Brake")continue;
                    batch.Add(mf.sharedMesh,rend.sharedMaterials,parent.worldToLocalMatrix*mf.transform.localToWorldMatrix);
                }
                prototype.SetActive(false);Destroy(prototype);
                var baked=batch.Bake(key,parent);
                shells[key]=(baked.GetComponent<MeshFilter>().sharedMesh,baked.GetComponent<MeshRenderer>().sharedMaterials);
                return baked;
            }
            var go=new GameObject(key);go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=asset.mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials=asset.materials;
            return go;
        }
        void Spawn(Kind k)
        {
            var root = new GameObject(k.root); root.transform.SetParent(transform, false); root.layer = 9;
            var model = FleetPart(k,k.root,root.transform);
            var paint = Paints[r.Range(0, Paints.Length)].linear;
            Mats.TintNamed(model, "Paint", paint); Mats.TintNamed(model, "KeiWhite", Color.Lerp(paint, new Color(.5f, .48f, .44f), .5f));
            int pick = 0;
            if (k.file == "cab3" || k.file == "hy_taxi_lo")
            {
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("ArchCover_")) t.gameObject.SetActive(false);
                string bn = k.file == "cab3" ? "T3_Body" : "HY_taxi";
                pick = r.Range(0, 3); var alt = pick == 0 ? null : Mats.Model(k.file, pick == 1 ? bn + "_v1" : bn + "_v2");
                if (alt != null && alt.name.StartsWith(bn))
                    foreach (var rr in model.GetComponentsInChildren<Renderer>(true))
                    {
                        var sm = rr.sharedMaterials; bool ch = false;
                        for (int q = 0; q < sm.Length; q++) if (sm[q] != null && sm[q].name == bn) { sm[q] = alt; ch = true; }
                        if (ch) rr.sharedMaterials = sm;
                    }
            }
            AddLod(root.transform, model, k.file, k.root, pick);
            var centres = new[] { new Vector3(-k.track, k.radius, k.wheelZf), new Vector3(k.track, k.radius, k.wheelZf), new Vector3(-k.track, k.radius, k.wheelZr), new Vector3(k.track, k.radius, k.wheelZr) };
            var rb = root.AddComponent<Rigidbody>();
            var h = k.half; float mass = k.root == "Veh_2" ? 2200 : k.root == "Veh_3" ? 800 : 1150;
            Vehicle.SetupBody(rb, mass, new Vector3(0, .5f, 0), new Vector3(mass * (4 * h.y * h.y + 4 * h.z * h.z) / 12, mass * (4 * h.x * h.x + 4 * h.z * h.z) / 12, mass * (4 * h.x * h.x + 4 * h.y * h.y) / 12 * 1.4f));
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, h.y + .32f, 0); bc.size = new Vector3(h.x * 2, h.y * 2 - .3f, h.z * 2);
            bc.sharedMaterial = new PhysicsMaterial("Car") { dynamicFriction = .3f, staticFriction = .35f, bounciness = .1f };
            // the player's models carry their own separated wheels: hub positions straight from the mesh
            var hubs = new List<Transform>(); foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Wheel_")) hubs.Add(t);
            float rad = k.radius;
            if (hubs.Count == 4)
            {
                foreach (var t in hubs) { var lp = root.transform.InverseTransformPoint(t.position); int i = (lp.z > 0 ? 0 : 2) + (lp.x < 0 ? 0 : 1); centres[i] = lp; }
                rad = (centres[0].y + centres[1].y + centres[2].y + centres[3].y) / 4;
            }
            var veh = new Vehicle(rb, centres, rad + .32f) { radius = rad, rest = .38f, spring = mass * 30, damperBump = mass * 2.6f, damperRebound = mass * 3.6f, antiRoll = mass * 5, engine = mass * 5.5f, topSpeed = 22, brake = mass * 11, grip = 1.0f, downforce = .5f };
            if (hubs.Count == 4)
            {
                foreach (var t in hubs)
                {
                    var lp = root.transform.InverseTransformPoint(t.position); int i = (lp.z > 0 ? 0 : 2) + (lp.x < 0 ? 0 : 1);
                    var pv = new GameObject("W" + i).transform; pv.SetParent(root.transform, false); pv.localPosition = lp;
                    t.SetParent(pv, true); veh.wheels[i].visual = pv;
                }
                if (root.GetComponent<WheelVisuals>() == null) root.AddComponent<WheelVisuals>().veh = veh;
            }
            if (k.wheel != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var pv = new GameObject("W" + i).transform; pv.SetParent(model.transform, false); pv.localPosition = centres[i];
                    var w = FleetPart(k,k.wheel,pv); if (centres[i].x > 0) w.transform.localScale = new Vector3(-1, 1, 1);
                    veh.wheels[i].visual = pv;
                }
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 9;
            if(!root.GetComponent<LODGroup>()){
                var fleetLod=root.AddComponent<LODGroup>();
                fleetLod.SetLODs(new[]{new LOD(.025f,root.GetComponentsInChildren<Renderer>())});
                fleetLod.RecalculateBounds();
            }
            var exd = root.AddComponent<ExhaustDriver>(); var vv = veh;
            exd.systems = new[] { Steam.Exhaust(root.transform, new Vector3(-.35f, .28f, -h.z + .05f)) }; exd.throttle = () => Mathf.Max(.1f, vv.throttle);
            var tc = root.AddComponent<TrafficCar>(); tc.Init(this, veh); tc.cruise = r.Range(9f, 14f); tc.halfExtents = h;
            cars.Add(tc); Respawn(tc, true);
            root.AddComponent<WheelVisuals>().veh = veh;
        }

        public void Respawn(TrafficCar c, bool initial = false)
        {
            var cam = Camera.main != null ? Camera.main.transform.position : Vector3.one * -999;
            for (int tries = 0; tries < 20; tries++)
            {
                bool alongZ = r.Chance(.5f);
                if (alongZ) { c.ai = r.Range(0, city.nx + 1); c.aj = r.Range(0, city.nz); c.bi = c.ai; c.bj = c.aj + 1; }
                else { c.ai = r.Range(0, city.nx); c.aj = r.Range(0, city.nz + 1); c.bi = c.ai + 1; c.bj = c.aj; }
                if (r.Chance(.5f)) { (c.ai, c.bi) = (c.bi, c.ai); (c.aj, c.bj) = (c.bj, c.aj); }
                var A = city.Node(c.ai, c.aj); var B = city.Node(c.bi, c.bj); var d = (B - A).normalized;
                var p = A + d * r.Range(City.Road + 8, City.P - City.Road - 12) + Left(d) * Lane;
                if (initial && (p-new Vector3(City.P-2,0,City.P+16)).sqrMagnitude<24*24) continue;
                if (!initial && (p - cam).magnitude < 70) continue;
                if (Physics.CheckBox(p + Vector3.up * 1, new Vector3(1, .8f, 2.6f), Quaternion.LookRotation(d), 1 << 8 | 1 << 9)) continue;
                c.rb.position = p + Vector3.up * .05f; c.rb.rotation = Quaternion.LookRotation(d); c.transform.SetPositionAndRotation(c.rb.position, c.rb.rotation);
                c.rb.linearVelocity = d * c.cruise * .6f; c.rb.angularVelocity = Vector3.zero; c.stunned = 0;
                c.path.Clear(); c.path.Add(B - d * (City.Road + 1.5f) + Left(d) * Lane);
                return;
            }
        }

        static Vector3 Left(Vector3 d) => new Vector3(-d.z, 0, d.x);

        /// <summary>Append the next turn and edge to a car's waypoint list.</summary>
        public void Extend(TrafficCar c)
        {
            var opts = new List<(int, int)>(); int[] di = { 1, -1, 0, 0 }, dj = { 0, 0, 1, -1 };
            for (int k = 0; k < 4; k++)
            {
                int ni = c.bi + di[k], nj = c.bj + dj[k];
                if (ni < 0 || nj < 0 || ni > city.nx || nj > city.nz || (ni == c.ai && nj == c.aj)) continue;
                opts.Add((ni, nj));
            }
            if (opts.Count == 0) opts.Add((c.ai, c.aj));
            var (ci, cj) = opts[r.Range(0, opts.Count)];
            var A = city.Node(c.ai, c.aj); var B = city.Node(c.bi, c.bj); var C = city.Node(ci, cj);
            var d1 = (B - A).normalized; var d2 = (C - B).normalized; float e = City.Road + 1.5f;
            var p0 = B - d1 * e + Left(d1) * Lane; var p1 = B + d2 * e + Left(d2) * Lane;
            var pc = Vector3.Dot(d1, d2) > .9f ? (p0 + p1) / 2 : new Vector3(Mathf.Abs(d1.x) > .5f ? p1.x : p0.x, 0, Mathf.Abs(d1.z) > .5f ? p1.z : p0.z);
            for (int s = 1; s <= 4; s++) { float t = s / 4f; c.path.Add(Vector3.Lerp(Vector3.Lerp(p0, pc, t), Vector3.Lerp(pc, p1, t), t)); }
            var exit = C - d2 * e + Left(d2) * Lane;
            c.path.Add(Vector3.Lerp(p1, exit, .5f)); c.path.Add(exit);
            c.ai = c.bi; c.aj = c.bj; c.bi = ci; c.bj = cj;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var s in spinners)
            {
                var p = s.t.position + s.dir * s.speed * dt;
                if (p.x < -300) p.x += city.SizeX + 600; if (p.x > city.SizeX + 300) p.x -= city.SizeX + 600;
                if (p.z < -300) p.z += city.SizeZ + 600; if (p.z > city.SizeZ + 300) p.z -= city.SizeZ + 600;
                s.phase += dt; p.y = s.alt + Mathf.Sin(s.phase * .7f) * .5f;
                s.t.SetPositionAndRotation(p, Quaternion.LookRotation(s.dir) * Quaternion.Euler(-2f + Mathf.Sin(s.phase * .5f) * 1.5f, 0, Mathf.Sin(s.phase * .9f) * 2.5f));
            }
            // ---- the pooled headlights (v9). They used to be re-dealt to the ten nearest cars five times a second, so
            // whenever two distant cars swapped places in the queue a 1800 lm beam jumped between them and its reflection
            // in the wet road blinked on and off: the street "flickered" constantly. Now a light stays with its car until
            // that car has clearly dropped out of range, then fades out; a new car's light fades in. Nothing snaps.
            for (int k = 0; k < pool.Count; k++)
            {
                var car = slotCar[k];
                if (car == null) continue;
                float target = slotLeaving[k] || !car ? 0 : 1;
                slotK[k] = Mathf.MoveTowards(slotK[k], target, dt * 1.6f);
                pool[k].intensity = 1800 * slotK[k] * slotK[k];
                if (slotK[k] <= 0 && target == 0) { pool[k].enabled = false; pool[k].transform.SetParent(transform, false); slotCar[k] = null; slotLeaving[k] = false; }
            }
            poolT -= dt; if (poolT > 0) return; poolT = .5f;
            var cam = Camera.main; if (cam == null) return; var cp = cam.transform.position;
            cars.Sort((a, b) => (a.transform.position - cp).sqrMagnitude.CompareTo((b.transform.position - cp).sqrMagnitude));
            int n = Mathf.Min(pool.Count, cars.Count);
            float cut = n > 0 ? (cars[n - 1].transform.position - cp).magnitude : 0;
            // release: only cars well outside the near set (30% past the cut-off distance)
            for (int k = 0; k < pool.Count; k++)
                if (slotCar[k] != null && !slotLeaving[k] && (slotCar[k].transform.position - cp).magnitude > cut * 1.3f + 10) slotLeaving[k] = true;
            // assign: near cars without a light take a free slot
            for (int c = 0; c < n; c++)
            {
                var car = cars[c]; if (slotCar.Contains(car)) continue;
                int free = slotCar.IndexOf(null); if (free < 0) break;
                slotCar[free] = car; slotK[free] = 0; slotLeaving[free] = false;
                var l = pool[free]; l.intensity = 0; l.enabled = true; l.transform.SetParent(car.transform, false);
                l.transform.localPosition = new Vector3(0, .75f, car.halfExtents.z + .1f); l.transform.localRotation = Quaternion.Euler(8, 0, 0);
            }
        }
    }

    public class WheelVisuals : MonoBehaviour
    {
        public Vehicle veh; GameObject brake; bool looked;
        void LateUpdate()
        {
            if (veh == null) return; veh.UpdateVisuals();
            if (!looked) { looked = true; foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "Brake") brake = t.gameObject; }
            if (brake != null) { bool on = veh.brakeIn > .1f || veh.handbrake; if (brake.activeSelf != on) brake.SetActive(on); }
            for (int i = 0; i < veh.wheels.Length; i++) { var w = veh.wheels[i]; if (w.visual == null) continue; w.visual.localRotation = Quaternion.Euler(w.spin, w.front ? veh.SteerAngle : 0, 0); }
        }
    }
}
