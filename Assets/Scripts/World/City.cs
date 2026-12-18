using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// Lantern Row, built at start-up from the Blender module kit: a grid of streets (left-hand traffic, wet asphalt,
    /// raised paved sidewalks, kerbs, painted lines and zebra crossings), blocks lined with buildings assembled from
    /// facade modules (shops on the ground floor, four facade styles above, balconies, AC units, fire escapes, rooftop
    /// tanks and condensers), neon blade signs and shop signs with coloured spill lights, sodium street lamps,
    /// overhead cables strung with paper lanterns, steam vents, wall screens and holographic ads.
    /// Each building is one merged mesh; colliders are boxes.
    /// </summary>
    public partial class City : MonoBehaviour
    {
        public static City I;
        /// <summary>Things standing on roofs: (x, roof height, z, radius). Landing pads keep clear of them.</summary>
        public readonly List<Vector4> roofClutter = new();
        /// <summary>A spot on a roof (bounds top) with a clear disc of radius r, or null.</summary>
        public Vector3? ClearRoofSpot(Bounds b, float rad)
        {
            float H = b.max.y; Vector3? best = null; float bestD = float.MaxValue; var c = b.center;
            for (float x = b.min.x + rad + 1.2f; x <= b.max.x - rad - 1.2f + .01f; x += 1.5f)
                for (float z = b.min.z + rad + 1.2f; z <= b.max.z - rad - 1.2f + .01f; z += 1.5f)
                {
                    bool ok = true;
                    foreach (var q in roofClutter)
                    {
                        if (Mathf.Abs(q.y - H) > 2.5f) continue;
                        float dx = q.x - x, dz = q.z - z, rr = rad + q.w; if (dx * dx + dz * dz < rr * rr) { ok = false; break; }
                    }
                    if (!ok) continue;
                    float d = (x - c.x) * (x - c.x) + (z - c.z) * (z - c.z); if (d < bestD) { bestD = d; best = new Vector3(x, H, z); }
                }
            return best;
        }
        public const float P = 86f, Road = 9.5f, Walk = 3.5f, Kerb = .18f;   // grid pitch, half road width, sidewalk width, kerb height
        public int nx = 12, nz = 12;
        public Collider Pavement { get; private set; }
        
        public float SizeX => nx * P; public float SizeZ => nz * P;
        public readonly List<Bounds> buildings = new();
        public readonly List<Vector3> hailSpots = new();
        public readonly List<(Vector3 pos, Vector3 fwd)> parkSpots = new();
        Nsm bld, kit; Rng r; Vines vines;
        Transform root;
        static Material M(string n) => Mats.City(n);

        // sign atlas slots
        public class Slot { public Rect uv; public Color col; public float aspect; public int frames; public float fw; }
        public readonly Dictionary<string, List<Slot>> slots = new();

        /// <summary>A district's character: building mix, heights, sign and lantern density, lamp colour.</summary>
        public class Theme
        {
            public string key, name, jp, tag; public float[] w; public float floors = 1, signs = 1, lanterns = 1, vines = 1, heat = 1, fares = 1; public Color lamp = new(1f, .55f, .24f);
        }
        public static readonly Theme[] Themes =
        {
            new() { key = "lantern", name = "LANTERN ROW", jp = "提灯横丁", tag = "Lanterns, stalls, noodle steam.", w = new[] { 4f, 3f, .5f, 3f }, floors = .8f, signs = 1.4f, lanterns = 1.8f, vines = 1.2f, fares = 1.3f },
            new() { key = "drowned", name = "THE DROWNED MILE", jp = "水没区", tag = "Neon on black water.", w = new[] { 1f, 3f, .6f, 3.5f }, floors = .7f, signs = 1.1f, lanterns = .6f, vines = 1f, lamp = new Color(1f, .5f, .2f) },
            new() { key = "stacks", name = "CATHEDRAL STACKS", jp = "大聖堂", tag = "Arcologies and red light.", w = new[] { 1.2f, .6f, 4f, 2.5f }, floors = 1.6f, signs = 1.5f, lanterns = .4f, vines = .7f, heat = 1.25f, lamp = new Color(1f, .45f, .35f) },
            new() { key = "orchard", name = "THE ORCHARD", jp = "果樹園", tag = "The Bloom took it first.", w = new[] { 2f, 6f, .2f, 1.5f }, floors = .7f, signs = .6f, lanterns = 1f, vines = 2.8f, heat = .9f, lamp = new Color(1f, .62f, .32f) },
            new() { key = "spire", name = "HALCYON SPIRE", jp = "尖塔", tag = "The foot of the tower.", w = new[] { .8f, .3f, 6f, 1f }, floors = 1.7f, signs = 1f, lanterns = .3f, vines = .6f, heat = 1.5f, lamp = new Color(1f, .7f, .5f) },
        };
        public static Theme Th = Themes[0];
        static readonly Color[] Neon = { new(1f, .2f, .55f), new(.25f, .8f, 1f), new(.7f, .3f, 1f), new(1f, .35f, .2f), new(.3f, 1f, .6f) };
        public static Theme ThemeOf(string key) { foreach (var t in Themes) if (t.key == key) return t; return Themes[0]; }
        public Vector3 SpireCenter => new Vector3((nx / 2 + .5f) * P, 0, (nz / 2 + .5f) * P);

        public static City Create(int seed, Theme theme = null)
        {
            Th = theme ?? Themes[0];
            var go = new GameObject("City"); I = go.AddComponent<City>(); I.enabled=false; return I;
        }

        void LoadSlots()
        {
            var ta = Resources.Load<TextAsset>("Data/signs");
            var j = Json.Parse(ta.text) as Dictionary<string, object>;
            foreach (var kv in j)
            {
                var l = new List<Slot>();
                foreach (var o in (List<object>)kv.Value)
                {
                    var uv = Json.Fa(o, "uv"); var c = Json.Fa(o, "col");
                    l.Add(new Slot { uv = Rect.MinMaxRect(uv[0], uv[1], uv[2], uv[3]), col = new Color(c[0], c[1], c[2]), aspect = Json.F(o, "aspect", 1), frames = Json.I(o, "frames", 1), fw = Json.F(o, "fw") });
                }
                slots[kv.Key] = l;
            }
            var adsTa = Resources.Load<TextAsset>("Data/ads");
            var al = new List<Slot>();
            if (adsTa != null) foreach (var o in (List<object>)Json.Parse(adsTa.text)) { var uv = Json.Fa(o, "uv"); al.Add(new Slot { uv = Rect.MinMaxRect(uv[0], uv[1], uv[2], uv[3]), col = Color.white, aspect = 2, frames = Json.I(o, "frames", 1), fw = Json.F(o, "fw") }); }
            if (al.Count == 0) al.AddRange(slots["bb"]);
            slots["ads"] = al;
        }

        public System.Collections.IEnumerator Build(int seed)
        {
            r = new Rng(seed); root = transform;
            bld = Nsm.Get("buildings"); kit = Nsm.Get("props");
            DispatchLoad.Step(.06f,"SURVEYING THE DISTRICT"); yield return null;
            LoadSlots(); vines = new Vines(new Rng(seed + 5));
            LoadRetail(); Transit(); DepotLayout(); BuildGround();
            M("ShopGlass").SetColor("_EmissiveColor",new Color(9,7,5));
            M("WinLit").SetColor("_EmissiveColor",new Color(14,12,10));
            M("WinLitCool").SetColor("_EmissiveColor",new Color(7,10,14));
            DispatchLoad.Step(.12f,"WIRING STREET LIGHTS"); yield return null;
            BuildStreetLife();      // lamps, kerbside props and their lights first: they get the light budget before signs
            DispatchLoad.Step(.17f,"CONNECTING THE GRID"); yield return null;
            if(vines.Verts>0)vines.Bake(root,"Bloom");
            BuildCables();
            BuildStreetDetail();
            BuildRamps();
            // shuffled order so the spill-light budget is spread over the whole map instead of running out on the last rows
            var order = new List<Vector2Int>(); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) order.Add(new Vector2Int(i, j));
            for (int k = order.Count - 1; k > 0; k--) { int q = r.Range(0, k + 1); (order[k], order[q]) = (order[q], order[k]); }
            if(vines.Verts>0)vines.Bake(root,"Bloom");
            int parcel=0;
            foreach (var bl in order){
                BuildBlock(bl.x, bl.y);
                if(vines.Verts>0)vines.Bake(root,"Bloom");
                if(signs.VertexCount>0){signs.Bake("Signs",root,false);signs.Clear();}
                if(frames.VertexCount>0){frames.Bake("SignFrames",root,false);frames.Clear();}
                parcel++;
                DispatchLoad.Step(.21f+.61f*parcel/order.Count,"BUILDING BLOCKS    "+parcel+" / "+order.Count);
                if (parcel == 108 && DispatchLoad.active && Capture.Requested(out var loadDir)
                    && !System.IO.File.Exists(System.IO.Path.Combine(loadDir, "Loading.png")))
                {
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(loadDir, "Loading.png"));
                    yield return null;
                }
                if(parcel%2==0)yield return null;
            }
            DispatchLoad.Step(.84f,"TESTING THE NIGHT LINE");yield return null;
            Festival(); BuildRail(); BuildSkyline(); BuildRelay();
            BuildSpine();
            BuildRing();
            BuildOuter();
            // Advertising is mounted on buildings to keep flight corridors clear.
            // v8.1: nothing goes into the ray-tracing scene. Ray tracing is off in every quality tier, but with the kit
            // buildings the city put ~110 M vertices into the acceleration structure anyway; the player ran out of GPU
            // memory and the device was removed at start-up (Player.log: E_OUTOFMEMORY / DXGI_ERROR_DEVICE_HUNG)
            foreach (var mr in root.GetComponentsInChildren<Renderer>(true))
                mr.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
            WeatherStations();
            BuildLightPool();enabled=true;IndexScenery();
            Debug.Log($"[NightShift] city: {buildings.Count} buildings, {lightCount} lights");
        }

        // ------------------------------------------------------------------ ground
        void BuildGround()
        {
            var mb = new MeshBuilder(); float m = 260;
            mb.QuadW(M("Asphalt"), new Vector3(-m, 0, -m), new Vector3(SizeX + m, 0, -m), new Vector3(SizeX + m, 0, SizeZ + m), new Vector3(-m, 0, SizeZ + m), -m, -m);
            // sidewalk slabs around each block, with kerb faces
            var paint = new MeshBuilder();
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
            {
                float x0 = i * P + Road, x1 = (i + 1) * P - Road, z0 = j * P + Road, z1 = (j + 1) * P - Road;
                const float ks = .32f;   // kerbstone width
                if (new Vector2Int(i, j) == DepotBlock)
                {
                    // the depot lays its own yard slab: pave only the pavement ring so the two never share a plane
                    float w = Walk + .02f;
                    void Pave(float ax, float az, float bx, float bz) => mb.QuadW(M("Paving"), new Vector3(ax, Kerb, az), new Vector3(bx, Kerb, az), new Vector3(bx, Kerb, bz), new Vector3(ax, Kerb, bz), x0, z0);
                    Pave(x0 + ks, z0 + ks, x1 - ks, z0 + w); Pave(x0 + ks, z1 - w, x1 - ks, z1 - ks);
                    Pave(x0 + ks, z0 + w, x0 + w, z1 - w); Pave(x1 - w, z0 + w, x1 - ks, z1 - w);
                }
                else
                mb.QuadW(M("Paving"), new Vector3(x0 + ks, Kerb, z0 + ks), new Vector3(x1 - ks, Kerb, z0 + ks), new Vector3(x1 - ks, Kerb, z1 - ks), new Vector3(x0 + ks, Kerb, z1 - ks), x0, z0);
                // granite kerbstones all round, a hair proud of the paving, and a dark wet gutter on the road side
                mb.Box(M("Kerb"), new Vector3(x0, 0, z0), new Vector3(x1, Kerb + .012f, z0 + ks), 4);
                mb.Box(M("Kerb"), new Vector3(x0, 0, z1 - ks), new Vector3(x1, Kerb + .012f, z1), 4);
                mb.Box(M("Kerb"), new Vector3(x0, 0, z0 + ks), new Vector3(x0 + ks, Kerb + .012f, z1 - ks), 4 | 16 | 32);
                mb.Box(M("Kerb"), new Vector3(x1 - ks, 0, z0 + ks), new Vector3(x1, Kerb + .012f, z1 - ks), 4 | 16 | 32);
                const float gw = .5f, gy = .018f;
                mb.QuadW(M("Gutter"), new Vector3(x0 - gw, gy, z0 - gw), new Vector3(x1 + gw, gy, z0 - gw), new Vector3(x1 + gw, gy, z0), new Vector3(x0 - gw, gy, z0), x0, z0);
                mb.QuadW(M("Gutter"), new Vector3(x0 - gw, gy, z1), new Vector3(x1 + gw, gy, z1), new Vector3(x1 + gw, gy, z1 + gw), new Vector3(x0 - gw, gy, z1 + gw), x0, z1);
                mb.QuadW(M("Gutter"), new Vector3(x0 - gw, gy, z0), new Vector3(x0, gy, z0), new Vector3(x0, gy, z1), new Vector3(x0 - gw, gy, z1), x0, z0);
                mb.QuadW(M("Gutter"), new Vector3(x1, gy, z0), new Vector3(x1 + gw, gy, z0), new Vector3(x1 + gw, gy, z1), new Vector3(x1, gy, z1), x1, z0);
            }
            // lane paint: centre double line, dashed lane edges, zebra crossings at every junction
            var white = M("PaintWhite"); var yellow = M("PaintYellow"); const float y = .036f;
            for (int i = 0; i <= nx; i++) for (int j = 0; j < nz; j++) StreetPaint(paint, white, yellow, new Vector3(i * P, y, j * P), Vector3.forward, y);
            for (int j = 0; j <= nz; j++) for (int i = 0; i < nx; i++) StreetPaint(paint, white, yellow, new Vector3(i * P, y, j * P), Vector3.right, y);
            var g = mb.Bake("Ground", root); g.layer = 10; AddBox(g, new Vector3(SizeX / 2, -.5f, SizeZ / 2), new Vector3(SizeX + 2 * m, 1, SizeZ + 2 * m));
            var pavement = new MeshBuilder();
            var surface = M("Paving");
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
            {
                float x0 = i * P + Road, x1 = (i + 1) * P - Road, z0 = j * P + Road, z1 = (j + 1) * P - Road;
                // Keep the bevel within roughly one tyre diameter so the axles climb separately.
                const float approach = .65f;
                var nw = new Vector3(x0, Kerb, z1); var ne = new Vector3(x1, Kerb, z1);
                var sw = new Vector3(x0, Kerb, z0); var se = new Vector3(x1, Kerb, z0);
                var nwRoad = new Vector3(x0 - approach, -.008f, z1 + approach);
                var neRoad = new Vector3(x1 + approach, -.008f, z1 + approach);
                var swRoad = new Vector3(x0 - approach, -.008f, z0 - approach);
                var seRoad = new Vector3(x1 + approach, -.008f, z0 - approach);
                pavement.QuadW(surface, sw, se, ne, nw);
                pavement.QuadW(surface, swRoad, seRoad, se, sw);
                pavement.QuadW(surface, seRoad, neRoad, ne, se);
                pavement.QuadW(surface, neRoad, nwRoad, nw, ne);
                pavement.QuadW(surface, nwRoad, swRoad, sw, nw);
            }
            var walk = pavement.Bake("Driveable pavement", root, false, true);
            walk.layer = 10;
            walk.AddComponent<PavementSurface>();
            var pavementCollider = walk.AddComponent<MeshCollider>();
            pavementCollider.sharedMesh = walk.GetComponent<MeshFilter>().sharedMesh;
            Pavement = pavementCollider;
            walk.GetComponent<MeshRenderer>().enabled = false;
            paint.Bake("Paint", root, false);
            RoadDecals();
        }

        void RoadDecals()
        {
            var dr = new GameObject("RoadDecals").transform; dr.SetParent(root, false);
            void D(string mat, Vector3 p, float yaw, Vector2 size)
            {
                var go = new GameObject(mat); go.transform.SetParent(dr, false); go.transform.SetPositionAndRotation(p + Vector3.up * .4f, Quaternion.Euler(90, yaw, 0));
                go.SetActive(false); var dp = go.AddComponent<DecalProjector>(); dp.material = M(mat); dp.size = new Vector3(size.x, size.y, 1.2f); dp.drawDistance = 160; dp.fadeFactor = 1; go.SetActive(true);
            }
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++)
                foreach (var dir in new[] { Vector3.forward, Vector3.right })
                {
                    if ((dir == Vector3.forward && j == nz) || (dir == Vector3.right && i == nx)) continue;
                    var a = Node(i, j); var side = new Vector3(dir.z, 0, -dir.x); float yaw = dir == Vector3.forward ? 0 : 90;
                    for (int k = 0; k < r.Range(2, 5); k++) D("Decal_patch", a + dir * r.Range(Road + 6, P - Road - 6) + side * r.Range(-3.5f, 3.5f), yaw + r.Range(-4f, 4f), new Vector2(r.Range(1.5f, 4f), r.Range(2f, 7f)));
                    for (int k = 0; k < r.Range(3, 7); k++) D("Decal_crack", a + dir * r.Range(Road + 4, P - Road - 4) + side * r.Range(-4.5f, 4.5f), r.Range(0f, 360f), Vector2.one * r.Range(1.5f, 3.5f));
                    for (int k = 0; k < r.Range(1, 3); k++) D("Decal_manhole", a + dir * r.Range(Road + 10, P - Road - 10) + side * 2f * r.Pick(-1, 1), r.Range(0f, 360f), Vector2.one * .9f);
                    for (int k = 0; k < r.Range(2, 5); k++) D("Decal_oil", a + dir * r.Range(Road + 6, P - Road - 6) + side * 2f * r.Pick(-1, 1) + side * r.Range(-.4f, .4f), r.Range(0f, 360f), new Vector2(r.Range(.8f, 1.8f), r.Range(1.2f, 2.6f)));
                    for (float s = Road + 8; s < P - Road - 8; s += r.Range(14f, 22f)) foreach (int kk in new[] { -1, 1 }) D("Decal_drain", a + dir * s + side * kk * (Road - .25f), yaw + 90, new Vector2(.6f, 1.0f));
                }
        }
        void StreetPaint(MeshBuilder mb, Material white, Material yellow, Vector3 a, Vector3 dir, float y)
        {
            var side = new Vector3(dir.z, 0, -dir.x);
            bool trunk=dir.z>0 && a.x==P;
            float s0 = Road + 4.5f, s1 = P - Road - 4.5f;     // between the crossings
            for (int k = -1; k <= 1; k += 2) Strip(mb, yellow, a + dir * s0 + side * ((trunk?.43f:.12f) * k), a + dir * s1 + side * ((trunk?.43f:.12f) * k), .1f);
            for(int lane=-1;lane<=1;lane+=2){
                var offset=side*(lane*4.85f);
                for(float z=s0+2;z<s1;z+=9)
                    Strip(mb,white,a+offset+dir*z,a+offset+dir*Mathf.Min(z+2.8f,s1),.098f);
            }
            if(trunk){
                var bed=a+Vector3.up*(.047f-a.y);
                for(float z=s0;z<s1;z+=1.64f){
                    float end=Mathf.Min(z+1.606f,s1);
                    mb.Box(M("Trim"),bed+dir*z-side*.26f-Vector3.up*.045f,bed+dir*end+side*.26f);
                }
                for(int n=-1;n<=1;n+=2){
                    var edge=bed+side*(n*.295f);
                    mb.Box(M("Metal"),edge+dir*s0-side*.024f-Vector3.up*.04f,edge+dir*s1+side*.024f+Vector3.up*.006f);
                }
            }
            for (float s = s0; s < s1; s += 6) for (int k = -1; k <= 1; k += 2) Strip(mb, white, a + dir * s + side * (Road - .3f) * k, a + dir * Mathf.Min(s + 3, s1) + side * (Road - .3f) * k, .12f);
            for (int e = 0; e < 2; e++)   // zebra crossing next to each junction
            {
                float s = e == 0 ? Road + 1.2f : P - Road - 1.2f;
                for (float t = -Road + .6f; t < Road - .4f; t += 1.0f) Strip(mb, white, a + dir * (s - 1.3f) + side * t, a + dir * (s + 1.3f) + side * t, .5f);
            }
        }
        static void Strip(MeshBuilder mb, Material m, Vector3 a, Vector3 b, float w)
        {
            var d = (b - a).normalized; var s = new Vector3(d.z, 0, -d.x) * (w / 2);
            mb.Quad(m, a - s, a + s, b + s, b - s, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);   // wound to face up (it faced the ground and was culled)
        }

        // ------------------------------------------------------------------ blocks and buildings
        enum Style { Mansion, Old, Office, Hive }
        static readonly string[] WallFor = { "Wall_tile", "Wall_render", "Wall_concrete", "Wall_brick", "Wall_metal" };

        /// <summary>The Spire's plaza: open paving, a ring of lamps; the tower and pylons are raised by <see cref="Spire"/>.</summary>
        void SpirePlaza(float x0, float x1, float z0, float z1)
        {
            var mb = new MeshBuilder();
            mb.Box(M("Kerb"), new Vector3(x0, 0, z0), new Vector3(x1, Kerb, z1));
            var c = new Vector3((x0 + x1) / 2, Kerb, (z0 + z1) / 2);
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI / 6; var p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 26;
                mb.Box(M("Metal"), p + new Vector3(-.12f, 0, -.12f), p + new Vector3(.12f, 5f, .12f));
                mb.Box(M("Lamp"), p + new Vector3(-.3f, 5f, -.3f), p + new Vector3(.3f, 5.2f, .3f));
                if (k % 3 == 0) SpillLight(p + Vector3.up * 4.6f, new Color(1f, .6f, .35f), 18, 3000);
            }
            var go = mb.Bake("SpirePlaza", root, true); go.layer = 10;
        }

        void BuildBlock(int i, int j)
        {
            if (SkylineParcel(i, j) || Reserved(i, j)) return;
            float x0 = i * P + Road + Walk, x1 = (i + 1) * P - Road - Walk, z0 = j * P + Road + Walk, z1 = (j + 1) * P - Road - Walk;
            if (Th.key == "spire" && i == nx / 2 && j == nz / 2) { SpirePlaza(x0, x1, z0, z1); return; }
            if (new Vector2Int(i, j) == DepotBlock) { Depot(i, j); return; }
            if (LandmarkAt(i, j, out var lm)) { Landmark(i, j, lm.kit, lm.yaw); return; }
            if(i<=1 && j>=1 && j<=3 && Th.key=="lantern"){Estuary(i,j);return;}
            if(i==0 && j==1){Meridian(i,j,true);return;}
            if(i>=9 || j>=9){Meridian(i,j,false);return;}
            if (i==0 || j==0 || i==nx-1 || j==nz-1 || (i==3 && j%3==1) || (j==3 && i%3==2))
            {
                Arcology(i,j);
                return;
            }
            if (BuildExchange(i, j)) return;
            if (KitBlockAt(i, j)) { KitBlock(i, j); return; }
            float w = x1 - x0;    // 60
            float centrality = 1 - Vector2.Distance(new Vector2(i + .5f, j + .5f), new Vector2(nx / 2f, nz / 2f)) / (nx * .7f);
            // north (+z) and south (-z) rows span the full width and own the corners; east/west rows fill between
            float dN = r.Pick(16f, 20f), dS = r.Pick(16f, 20f);
            Row(x0, x1, z1, Vector3.forward, dN, true, true, centrality);
            Row(x0, x1, z0, Vector3.back, dS, true, true, centrality);
            float mz0 = z0 + dS, mz1 = z1 - dN;
            float east=r.Pick(16f,20f), west=r.Pick(16f,20f);
            Row(mz0, mz1, x1, Vector3.right, east, false, false, centrality);
            Row(mz0, mz1, x0, Vector3.left, west, false, false, centrality);
            Courtyard(x0 + west+.6f, x1 - east-.6f, mz0, mz1);
        }

        /// <summary>A row of lots along one street-facing edge. a..b runs along the edge; `line` is the facade plane coordinate.</summary>
        void Row(float a, float b, float line, Vector3 outward, float depth, bool cornerA, bool cornerB, float centrality)
        {
            var plan = new List<(float a, float b, Style st, int floors)>();
            float u = a;
            while (b - u >= 8)
            {
                float rest = b - u; float wlot = Mathf.Min(rest, r.Pick(12f, 16f, 16f, 20f, 24f));
                if (rest - wlot < 8) wlot = rest;
                wlot = Mathf.Floor(wlot / 4) * 4; if (wlot < 4) break;
                var st = (Style)r.Weighted(Th.w[0], Th.w[1], Th.w[2] * (1 + Mathf.Max(0, centrality)), Th.w[3]);
                // Continuous street wall with a taller anchor only on a wide corner parcel.
                if(plan.Count>0 && wlot<=16)st=plan[0].st;
                int datum=st==Style.Office?11:st==Style.Hive?9:st==Style.Old?5:7;
                int floors=Mathf.Max(3,Mathf.RoundToInt(datum*Th.floors)+r.Range(-1,2));
                if(cornerA && plan.Count==0 && wlot>=16)floors+=r.Range(7,15);
                if(line==P+Road+Walk && outward.x<0 && a<3*P)floors=Mathf.Min(floors,4+plan.Count%3);
                  if(a==P+Road+Walk && line<3*P && plan.Count==0)floors=Mathf.Min(floors,5);
                  plan.Add((u, u + wlot, st, floors)); u += wlot;
            }
            for (int k = 0; k < plan.Count; k++)
            {
                var pl = plan[k];
                float hLo = k > 0 ? 4.4f + plan[k - 1].floors * 3.2f : -1, hHi = k < plan.Count - 1 ? 4.4f + plan[k + 1].floors * 3.2f : -1;
                Lot(pl.a, pl.b, line, outward, depth, centrality, cornerA && k == 0, cornerB && k == plan.Count - 1, pl.st, pl.floors, hLo, hHi);
            }
        }

        int lightCount;
        static System.Func<float, float, float, Vector3> Frame(Vector3 outward, float line) =>
            outward.x != 0 ? (c, y, o) => new Vector3(line + outward.x * o, y, c) : (c, y, o) => new Vector3(c, y, line + outward.z * o);

        void LotFlat(float a, float b, float line, Vector3 outward, float depth, float centrality, bool cornerLo, bool cornerHi, Style style, int floors, float hLo, float hHi)
        {
            var W = Frame(outward, line);
            Quaternion rot = Quaternion.LookRotation(outward, Vector3.up);   // module +Z → outward
            float lo = a, hi = b; float width = hi - lo; int cols = Mathf.RoundToInt(width / 4);

            float H = 4.4f + floors * 3.2f;
            string wallName = PickWall(style);
            Color tint = WallTint(wallName);
            var wallMat = M(wallName);
            var mb = new MeshBuilder();
            var C = new Dictionary<string, Material>
            {
                ["Wall"] = wallMat, ["Trim"] = M("Trim"), ["Frame"] = M("Frame"), ["Metal"] = M("Metal"), ["Shutter"] = M("Shutter"), ["Fascia"] = M("Fascia"),
                ["Wood"] = M("Wood"), ["Cloth"] = r.Chance(.5f) ? M("Cloth") : M("ClothBlue"), ["Lamp"] = M("Lamp"), ["Dark"] = M("Dark"), ["Grate"] = M("Metal"), ["Awning"] = M("Cloth")
            };
            string[] upper = style switch
            {
                Style.Mansion => new[] { "U_door", "U_win1", "U_door", "U_win2" },
                Style.Old => r.Pick(new[] { "U_brick", "U_brick", "U_win2", "U_vent" }, new[] { "U_brick", "U_shut", "U_cage", "U_brick" }),
                Style.Office => r.Pick(new[] { "U_office" }, new[] { "U_strip" }, new[] { "U_fins" }, new[] { "U_louvre" }, new[] { "U_egg" }, new[] { "U_tech", "U_tech", "U_port" }),
                _ => r.Pick(new[] { "U_win2", "U_vent", "U_win1", "U_plain", "U_win2" }, new[] { "U_balbox", "U_cage", "U_shut", "U_win1", "U_bay" }, new[] { "U_panel", "U_panel", "U_shut", "U_balbox" }, new[] { "U_bay", "U_win2", "U_cage", "U_garden" }),
            };

            // ---- core box behind the facades (inset 0.3 on every street face)
            float inLo = cornerLo || hLo>=0 && H>hLo+7 ? .36f : .009f, inHi = cornerHi || hHi>=0 && H>hHi+7 ? .36f : .009f;
            Vector3 c0 = W(lo + inLo, 0, -.34f), c1 = W(hi - inHi, H, -depth);   // a little behind the module backs (shared planes flickered)
            var bmin = Vector3.Min(c0, c1); var bmax = Vector3.Max(c0, c1);
            mb.Box(wallMat, bmin, bmax, 4 | 8);   // top face replaced by the roof quad (both at H z-fought into flicker)
            buildings.Add(new Bounds((bmin + bmax) / 2, bmax - bmin + new Vector3(.6f, 0, .6f)));
            mb.QuadW(M("Roof"), new Vector3(bmin.x, H + .01f, bmin.z), new Vector3(bmax.x, H + .01f, bmin.z), new Vector3(bmax.x, H + .01f, bmax.z), new Vector3(bmin.x, H + .01f, bmax.z), bmin.x, bmin.z);

            bool glass = style == Style.Office && floors >= 9 && r.Chance(.65f);
            if (glass) { Facade(mb, W, rot, lo, cols, 0, 4.4f, style, upper, C, true); Curtain(mb, W, rot, lo, hi, 4.4f, H, .05f); }
            else Facade(mb, W, rot, lo, cols, floors, H, style, upper, C, true);
            // corner buildings: the side street gets a facade too
            var along = outward.x != 0 ? Vector3.forward : Vector3.right;
            if (cornerLo || cornerHi)
            {
                float sideLen = depth - .3f; int scols = Mathf.FloorToInt(sideLen / 4);
                foreach (bool isLo in new[] { true, false })
                {
                    if (isLo ? !cornerLo : !cornerHi) continue;
                    var out2 = isLo ? -along : along; float line2 = isLo ? lo : hi;
                    var W2 = Frame(out2, line2); var rot2 = Quaternion.LookRotation(out2, Vector3.up);
                    float lineCoord = outward.x != 0 ? line : line;   // facade line along the side street axis
                    float s0 = (outward.x != 0 ? outward.x : outward.z) > 0 ? line - .3f - scols * 4 : line + .3f;
                    Facade(mb, W2, rot2, s0, scols, floors, H, style, upper, C, true);
                }
            }
            // side walls that tower over a lower neighbour get windows, AC units and signs too
            foreach (bool isLo in new[] { true, false })
            {
                float nh = isLo ? hLo : hHi; bool corner = isLo ? cornerLo : cornerHi;
                if (corner || nh < 0 || nh > H - 7) continue;
                var out2 = isLo ? -along : along; float line2 = isLo ? lo : hi;
                var Wb = Frame(out2, line2); System.Func<float, float, float, Vector3> W2 = (c, y, o) => Wb(c, y, o + .045f);
                var rot2 = Quaternion.LookRotation(out2, Vector3.up);
                float sideLen = depth - .3f; int scols = Mathf.FloorToInt(sideLen / 4);
                float s0 = (outward.x != 0 ? outward.x : outward.z) > 0 ? line - .3f - scols * 4 : line + .3f;
                int f0 = Mathf.Max(0, Mathf.CeilToInt((nh - 4.4f) / 3.2f));
                Facade(mb, W2, rot2, s0, scols, floors, H, Style.Hive, new[] { "U_plain", "U_win2", "U_vent", "U_plain", "U_win1" }, C, false, f0);
            }
            // the Bloom
            for (int iv = 0; iv < (r.Chance(Mathf.Min(1, .8f * Th.vines)) ? r.Range(1, 3) : 0); iv++) { float uc = lo + r.Range(1f, width - 1); vines.Ivy(W(uc, Kerb, 0), outward, Quaternion.LookRotation(outward) * Vector3.right, r.Range(4f, 12f), r.Range(6f, Mathf.Min(H, 34f))); }   // the Bloom climbs everything
            if (r.Chance(Mathf.Min(.95f, .6f * Th.vines))) vines.Curtain(W(lo + .5f, H + .9f, .25f), W(hi - .5f, H + .9f, .25f), r.Range(5f, Mathf.Min(H * .7f, 18f)), outward, 1.3f);
            if (style == Style.Mansion && r.Chance(.6f))
                for (int q = 0; q < 3; q++) { float vy = 4.4f + 3.2f * r.Range(0, floors) + 1.15f; float u0 = lo + 4 * r.Range(0, Mathf.Max(1, cols)) + .6f; vines.Curtain(W(u0, vy, 1.18f), W(u0 + 2.8f, vy, 1.18f), r.Range(1.2f, 4f), outward, 1.6f); }
            // rooftop billboard on mid-rise blocks
            CourtWindows(mb,bmin,bmax,outward); RecordRoof(bmin,bmax,H);
            RoofDress(mb, bmin, bmax, H, style, rot, outward);
            if (H > 28 && r.Chance(.5f)) WallWash(W(Mathf.Lerp(lo, hi, .5f), H + .6f, 1.2f), rot * new Vector3(0, -1f, -.38f), r.Chance(.6f) ? new Color(1f, .7f, .45f) : Neon[r.Range(0, Neon.Length)], Mathf.Min(H * .8f, 40), 9000, 120);
            var go = mb.Bake(style + "_" + buildings.Count, root);
            go.layer = 10;
            var rend = go.GetComponent<MeshRenderer>();
            if (rend != null) { int ws = Mats.Slot(rend, wallMat.name); if (ws >= 0) Mats.Tint(rend, ws, tint.linear); }
            AddBox(go, (bmin + bmax) / 2, bmax - bmin + new Vector3(.6f, 0, .6f));
            if (floors >= 14)
            {
                AircraftLight(new Vector3(bmin.x + .5f, H + 1.5f, bmin.z + .5f)); AircraftLight(new Vector3(bmax.x - .5f, H + 1.5f, bmax.z - .5f));
            }
            if (r.Chance(.3f)) hailSpots.Add(W((lo + hi) / 2, Kerb, Walk - .6f));
        }
        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        /// <summary>Modules for one facade: `cols` 4 m columns starting at coordinate `start` along the street.</summary>
        void Facade(MeshBuilder mb, System.Func<float, float, float, Vector3> W, Quaternion rot, float start, int cols, int floors, float H, Style style, string[] upper, Dictionary<string, Material> C, bool shops, int startFloor = 0)
        {
            if (cols <= 0) return;
            bool ground = startFloor == 0;
            // floors are not all alike: renovated floors, bricked-up floors, a later office conversion, a closed-up storey
            var alt = new Dictionary<int, string>();
            if (style != Style.Office) for (int f = startFloor; f < floors; f++) if (r.Chance(.06f)) alt[f] = r.Pick("U_plain", "U_strip", "U_win1", "U_vent", "U_brick", "U_win2", "U_shack", "U_garden", "U_screen", "U_pipes", "U_balbox", "U_tech", "U_port", "U_louvre", "U_cage", "U_shut");
            for (int c = 0; c < cols; c++)
            {
                float uc = start + 2 + c * 4;
                Vector3 basePos = W(uc, 0, 0);
                if (ground)
                {
                    bool marquee=shops && floors>=5 && cols>=4 && c==1 && Mathf.Abs(Mathf.RoundToInt(basePos.x+basePos.z))%3!=0;
                    string g = !shops ? "G_wall" : c==cols-1 ? "G_door" : marquee || c==0 ? "G_shop" : r.Pick("G_shop","G_halfshutter","G_noren","G_shutter","G_vend","G_kiosk","G_garage","G_cafe","G_stair","G_shop","G_halfshutter");
                    PutModule(mb, g, basePos, rot, C, r.Range(8, 16));
                    if (g == "G_shop" || g == "G_halfshutter" || g == "G_noren" || g == "G_kiosk" || g == "G_cafe" || g == "G_garage") ShopSign(basePos, rot,marquee,g=="G_shop"?mb:null);
                    if (shops && g != "G_wall" && r.Chance(.45f)) SpillLight(basePos + rot * new Vector3(0, 2.85f, 3.6f), new Color(1f, .54f + r.Range(-.06f, .06f), .22f), 8, 530);   // shop light washing up the facade
                    if ((g == "G_shutter" && r.Chance(.5f)) || ((g == "G_shop" || g == "G_halfshutter" || g == "G_noren") && r.Chance(.6f))) LitAwning(mb, basePos, rot);
                }
                bool reserved=ground && shops && floors>=5 && cols>=4 && c==1 && Mathf.Abs(Mathf.RoundToInt(basePos.x+basePos.z))%3!=0;
                string col = upper[r.Range(0, upper.Length)];
                for (int f = Mathf.Max(0, startFloor - 1); f < floors; f++)
                {
                    float y = 4.4f + f * 3.2f; var p = basePos + Vector3.up * y;
                    string mod = col; if (style == Style.Hive && r.Chance(.15f)) mod = upper[r.Range(0, upper.Length)];   // a facade reads as one building: variation by column, rarely by cell
                    if (alt.TryGetValue(f, out var am)) mod = am; else if (style != Style.Office && r.Chance(.03f)) mod = r.Pick("U_plain", "U_vent", "U_win1", "U_shack", "U_cage", "U_balbox", "U_shut", "U_screen");
                    if(reserved && f<4){PutModule(mb,"U_plain",p,rot,C,-1);continue;}
                    PutModule(mb, mod, p, rot, C, -1);
                    bool flat = style != Style.Office;
                    if (mod == "U_door" && flat) PutKit(mb, r.Chance(.6f) ? "Kit_balconyB" : "Kit_balcony", p, rot);
                    else if (flat && (mod == "U_win2" || mod == "U_win1") && r.Chance(style == Style.Hive ? .3f : .15f)) PutKit(mb, r.Chance(.5f) ? "Kit_balconyB" : "Kit_balcony", p, rot);
                    else if ((mod == "U_win1" || mod == "U_win2" || mod == "U_brick" || mod == "U_vent") && r.Chance(style == Style.Hive ? .8f : .55f)) PutKit(mb, "Kit_ac", p + rot * new Vector3(r.Range(-1.2f, 1.2f), .35f, 0), rot);
                    if (flat && r.Chance(style == Style.Hive ? .14f : .06f)) PutKit(mb, "Kit_dish", p + rot * new Vector3(r.Range(-1.5f, 1.5f), 2.4f, 0), rot * Quaternion.Euler(0, r.Range(-30f, 30f), 0));
                    if (flat && f > 0 && r.Chance(.1f)) PutKit(mb, "Kit_meter", p + rot * new Vector3(1.7f, .2f, 0), rot);
                    // apartment entry / corridor lamps: rows of small warm lights make the blocks read at night
                    if ((style == Style.Hive || style == Style.Mansion || style == Style.Old) && r.Chance(style == Style.Hive ? .55f : .3f))
                    {
                        var lp = p + rot * new Vector3(r.Chance(.5f) ? -1.72f : 1.72f, 2.6f, .1f);
                        var la = lp + rot * new Vector3(-.08f, -.05f, -.05f); var lb = lp + rot * new Vector3(.08f, .05f, .07f);
                        mb.Box(M(r.Chance(.95f) ? "LanternW" : "LampCool"), Vector3.Min(la, lb), Vector3.Max(la, lb));
                    }
                }
                if (style == Style.Old || style == Style.Mansion)
                    for (int f = startFloor; f <= floors; f++) PutModule(mb, "Band", basePos + Vector3.up * (4.4f + f * 3.2f - .02f), rot, C, -1);
                if (style == Style.Old) PutModule(mb, "Cornice", basePos + Vector3.up * H, rot, C, -1);
                PutModule(mb, "Parapet", basePos + Vector3.up * (H + (style == Style.Old ? .7f : 0)), rot, C, -1);
                if (!ground) continue;
                // shopfront uplights grazing the facade: warm sodium mostly, the district's neon colour sometimes
                if (r.Chance(.28f)) WallWash(basePos + rot * new Vector3(0, 4.0f, .9f), rot * new Vector3(0, 1f, -.32f), r.Chance(.7f) ? new Color(1f, .62f, .34f) : Neon[r.Range(0, Neon.Length)], Mathf.Min(H, 22), 3800, 100);
            }
            if ((style == Style.Old || style == Style.Hive) && cols >= 3 && r.Chance(style == Style.Old ? .8f : .45f))
            {
                float uc = start + 2 + r.Range(cols>=4 && floors>=5 ? 2 : 1, cols - 1) * 4;
                for (int f = Mathf.Max(0,startFloor-1); f < floors - 1; f++) PutKit(mb, "Kit_fire", W(uc, 4.4f + f * 3.2f, 0), rot, mirror: f % 2 == 1);
            }
            float baseY=ground?0:4.4f+3.2f*(startFloor-1);
            NeonAccents(mb, W, rot, start, cols, startFloor, floors, H, style);
            // drainpipes and service risers down the facade, with brackets and a shoe at the bottom
            if (r.Chance(.6f) && H > 6)
            {
                float u = start + (r.Chance(.5f) ? .62f : cols * 4 - .62f); float pr = r.Range(.05f, .08f); var pm = M(r.Chance(.7f) ? "Metal" : "Frame");
                var top = W(u, H - .2f, .2f); var bot = W(u, baseY+Kerb + .25f, .2f);
                mb.Tube(pm, new[] { top + Vector3.up * .3f - (W(u, 0, .2f) - W(u, 0, 0)) * 0, top, bot }, pr, 6);
                mb.Tube(pm, new[] { bot, bot + (W(u, 0, .45f) - W(u, 0, .2f)) + Vector3.down * .2f }, pr, 6);
                for (float y = baseY+3; y < H - 1; y += 2.4f) { var bp = W(u, y, .12f); Box(mb, pm, bp - new Vector3(.09f, .04f, .09f), bp + new Vector3(.09f, .04f, .09f)); }
                if (r.Chance(.4f)) { float u2 = u + (u < start + 2 ? .22f : -.22f); mb.Tube(M("Cable"), new[] { W(u2, baseY+Kerb + 1.2f, .14f), W(u2, baseY+(H-baseY) * .7f, .14f) }, .025f, 4); }
            }
            PutModule(mb, "Pilaster", W(start + .3f, baseY, 0), rot, C, -1, (H-baseY) / 3.2f);
            PutModule(mb, "Pilaster", W(start + cols * 4 - .3f, baseY, 0), rot, C, -1, (H-baseY) / 3.2f);
        }

        static readonly string[] NeonMats = { "NeonPink", "NeonCyan", "NeonPurple", "NeonOrange", "NeonGreen", "NeonWhite", "NeonPink", "NeonCyan" };
        static readonly Color[] NeonCols = { new(1f, .12f, .5f), new(.15f, .85f, 1f), new(.62f, .2f, 1f), new(1f, .38f, .08f), new(.25f, 1f, .45f), new(.85f, .92f, 1f), new(1f, .12f, .5f), new(.15f, .85f, 1f) };
        /// <summary>Small, scattered light on the upper floors: neon tubes along a floor line, LED edges up a corner, a little lit sign by a window.</summary>
        void NeonAccents(MeshBuilder mb, System.Func<float, float, float, Vector3> W, Quaternion rot, float start, int cols, int startFloor, int floors, float H, Style style)
        {
            if (cols <= 0 || floors < 2) return;
            float w = cols * 4;
            void Tube(int k, Vector3 a, Vector3 b) { mb.Box(M(NeonMats[k]), Vector3.Min(a, b), Vector3.Max(a, b)); }
            int f0 = Mathf.Max(1, startFloor);
            // a tube along one floor line (shop-house owners outline their flat; offices run an LED band)
            if (r.Chance(style == Style.Office ? .45f : .32f))
            {
                int k = r.Range(0, NeonMats.Length); int f = r.Range(f0, floors + 1); float y = 4.4f + f * 3.2f - .1f;
                float u0 = start + (r.Chance(.5f) ? 0 : r.Range(0, cols / 2) * 4), u1 = Mathf.Min(start + w, u0 + r.Range(2, cols + 1) * 4);
                Tube(k, W(u0, y, .06f), W(u1, y + .05f, .12f));
                if (r.Chance(.4f)) SpillLight(W((u0 + u1) / 2, y, 1.2f), NeonCols[k], 7, 600);
            }
            // LED edge up a corner
            if (r.Chance(.22f))
            {
                int k = r.Range(0, NeonMats.Length); float u = r.Chance(.5f) ? start + .05f : start + w - .05f;
                float y0 = 4.4f + f0 * 3.2f, y1 = Mathf.Min(H, y0 + r.Range(2, floors - f0 + 1) * 3.2f);
                if (y1 > y0 + 3) Tube(k, W(u - .04f, y0, .17f), W(u + .04f, y1, .25f));
            }
            // little lit signs next to windows: a clinic, a bar upstairs, a room to rent
            int n = r.Chance(.55f) ? r.Range(1, 3) : 0;
            for (int i = 0; i < n; i++)
            {
                int f = r.Range(f0, floors); float y = 4.4f + f * 3.2f + 1.6f; float u = start + 2 + r.Range(0, cols) * 4 + r.Range(-1.6f, 1.6f);
                bool tall = r.Chance(.5f); float sw = tall ? .55f : 1.3f, sh = tall ? 1.6f : .6f;
                SignQuad(signs, W(u, y, .32f), rot, sw, sh, PickSlot(tall ? "v" : "h"), true);
                if (r.Chance(.35f)) SpillLight(W(u, y, 1f), Neon[r.Range(0, Neon.Length)], 5, 300);
            }
            // a few windows left with a coloured lamp or a neon tube inside
            if (r.Chance(.5f)) for (int i = 0; i < r.Range(1, 4); i++)
            {
                int k = r.Range(0, NeonMats.Length); int f = r.Range(f0, floors); float y = 4.4f + f * 3.2f; float u = start + 2 + r.Range(0, cols) * 4;
                Tube(k, W(u - .9f, y + 2.3f, -.22f), W(u + .9f, y + 2.35f, -.26f));
            }
        }

        void PutModule(MeshBuilder mb, string name, Vector3 pos, Quaternion rot, Dictionary<string, Material> C, int shopTile, float yScale = 1)
        {
            var mesh = bld.MeshByName(name, out var mn); if (mesh == null) return;
            var mats = new Material[mn.Length]; int glassSlot = -1, shopSlot = -1;
            int tile = r.Range(0, 8); string win = r.Weighted(2.8f, 3.6f, .55f, .35f, .4f, 1.6f, 1.4f) switch { 0 => "WinLit", 1 => "WinLitWarm", 2 => "WinLitCool", 3 => "WinTV", 4 => "WinNeon", 5 => "WinDim", _ => "WinDark" };
            for (int k = 0; k < mn.Length; k++)
            {
                if (mn[k] == "Glass") { mats[k] = M(win); glassSlot = k; }
                else if (mn[k] == "ShopGlass") { mats[k] = M("ShopGlass"); shopSlot = k; }
                else mats[k] = C.TryGetValue(mn[k], out var m) ? m : M("Dark");
            }
            if(name=="G_shop" && glassSlot>=0)mats[glassSlot]=M("Curtain");
            // wall screens run a crop of one of the businesses' signs (emissive atlas)
            float[] ad=null;
            if(name=="U_screen" && glassSlot>=0 && retail!=null && Shape(r.Range(0,32)) is ShopShape ash){
                mats[glassSlot]=retail; var q=ash.uv; float f=Mathf.Clamp01(1.37f/ash.aspect), u0=q[0]+(q[2]-q[0])*r.Range(0f,1-f);
                ad=new[]{u0,q[1],u0+(q[2]-q[0])*f,q[3]}; glassSlot=-1;}
            int adSlot=ad!=null?System.Array.IndexOf(mn,"Glass"):-1;
            int t = tile, st = shopTile >= 0 ? shopTile : r.Range(8, 16);
            var uvOff = new Vector2(pos.x + pos.z + 2.31f * Mathf.Floor(pos.y / 9.6f), pos.y + .79f*Mathf.Floor((pos.x+pos.z)/12));   // each module samples its own patch of the wall texture: no repeat per module
            mb.Add(mesh, mats, Matrix4x4.TRS(pos, rot, new Vector3(1, yScale, 1)), (s, uv) =>
            {
                if (s == adSlot) return new Vector2(Mathf.Lerp(ad[0],ad[2],Mathf.Clamp01(uv.x)),Mathf.Lerp(ad[1],ad[3],Mathf.Clamp01(uv.y)));
                if (s == glassSlot) return Atlas(t, uv);
                if (s == shopSlot) return Atlas(st, uv);
                return uv + uvOff;
            });
        }
        static Vector2 Atlas(int tile, Vector2 uv) { int tx = tile % 4, ty = 3 - tile / 4; return new Vector2((tx + Mathf.Clamp01(uv.x) * .96f + .02f) / 4f, (ty + Mathf.Clamp01(uv.y) * .96f + .02f) / 4f); }

        readonly Dictionary<string, List<(Mesh mesh, Material[] mats, Matrix4x4 local)>> kitCache = new();
        void PutKit(MeshBuilder mb, string root, Vector3 pos, Quaternion rot, bool mirror = false, bool awning = false)
        {
            // kit roots are hierarchies: cache every mesh node with its transform relative to the root
            if (!kitCache.TryGetValue(root, out var parts))
            {
                parts = new List<(Mesh, Material[], Matrix4x4)>();
                var tpl = kit.Spawn(root); var inv = tpl.transform.worldToLocalMatrix;
                foreach (var mf in tpl.GetComponentsInChildren<MeshFilter>(true)) parts.Add((mf.sharedMesh, mf.GetComponent<MeshRenderer>().sharedMaterials, inv * mf.transform.localToWorldMatrix));
                Destroy(tpl); kitCache[root] = parts;
            }
            var m0 = Matrix4x4.TRS(pos, rot, mirror ? new Vector3(-1, 1, 1) : Vector3.one);
            foreach (var (mesh, mats0, local) in parts)
            {
                var mats = mats0;
                if (awning) { mats = (Material[])mats0.Clone(); var cl = r.Chance(.5f) ? M("Cloth") : M("ClothBlue"); for (int k = 0; k < mats.Length; k++) if (mats[k] != null && mats[k].name == "AwnTint") mats[k] = cl; }
                mb.Add(mesh, mats, m0 * local);
            }
        }

        // ------------------------------------------------------------------ signs and lights
        readonly MeshBuilder signs = new();
        Slot PickSlot(string kind) { var l = slots[kind]; return l[r.Range(0, l.Count)]; }
        void SignQuad(MeshBuilder mb, Vector3 center, Quaternion rot, float w, float h, Slot s, bool both)
        {
            var R = rot * Vector3.right * (w / 2); var U = Vector3.up * (h / 2);
            Vector2 a = new(s.uv.xMin, s.uv.yMin), b = new(s.uv.xMax, s.uv.yMin), c = new(s.uv.xMax, s.uv.yMax), d = new(s.uv.xMin, s.uv.yMax);
            if (s.frames > 1) { b.x = c.x = s.uv.xMin + s.fw; }
            var m = M("Sign");
            mb.Quad(m, center - R - U, center + R - U, center + R + U, center - R + U, a, b, c, d);
            if (both) { var o = -(rot * Vector3.forward) * .04f; mb.Quad(m, center + R - U + o, center - R - U + o, center - R + U + o, center + R + U + o, a, b, c, d); }
        }
        /// <summary>Shop awning with a lit valance strip and a warm pool of light on the pavement.</summary>
        void LitAwning(MeshBuilder mb, Vector3 basePos, Quaternion rot)
        {
            PutKit(mb, "Kit_awning", basePos + Vector3.up * 3.35f, rot, awning: true);
            bool warm = r.Chance(.85f);
            var a = basePos + rot * new Vector3(-1.85f, 2.92f, 1.12f); var b = basePos + rot * new Vector3(1.85f, 2.97f, 1.2f);
            frames.Box(M(warm ? "LanternW" : (r.Chance(.5f) ? "Lantern" : "LampCool")), Vector3.Min(a, b), Vector3.Max(a, b));
            SpillLight(basePos + rot * new Vector3(0, 2.6f, 1.4f), warm ? new Color(1f, .58f, .28f) : new Color(1f, .4f, .55f), 8, 670);
        }
        readonly MeshBuilder frames = new();
        void AircraftLight(Vector3 p)
        {
            frames.Box(M("Aircraft"), p - Vector3.one * .12f, p + Vector3.one * .12f);
            frames.Box(M("Metal"), p - new Vector3(.04f, 1.5f, .04f), p + new Vector3(.04f, -.12f, .04f));
        }

        // Light placements are independent of the order in which lots are built.
        void WallWash(Vector3 pos,Vector3 dir,Color col,float range,float lumens,float angle=110)
            => RecordLight(pos,dir,col,range,lumens,angle);
        public void SpillLight(Vector3 pos,Color col,float range,float lumens)
            => RecordLight(pos,Vector3.zero,col,range,lumens,0);

        public readonly List<Light> lamps = new();
        void BuildStreetLife()
        {
            var furn = new MeshBuilder();
            for(int axis=0;axis<2;axis++)for(int i=0;i<=(axis==0?nx:nz);i++)for(int j=0;j<(axis==0?nz:nx);j++){
                StreetSide(furn,axis==0?new Vector3(i*P,0,j*P):new Vector3(j*P,0,i*P),axis==0?Vector3.forward:Vector3.right,axis==0?i:j,axis==0?j:i);
                furn.Bake("Furniture",root);furn.Clear();
                if(vines.Verts>0)vines.Bake(root,"Bloom");
            }
        }
        void StreetSide(MeshBuilder furn, Vector3 a, Vector3 dir, int i, int j)
        {
            var side = new Vector3(dir.z, 0, -dir.x);
            if(dir.z>0 && i==1 && j>0 && j<6){
                var grate = a + dir * (19 + j * 4) + side * ((j % 2 == 0 ? 1 : -1) * (Road - .29f));
                furn.Box(M("Frame"), grate - new Vector3(.27f, 0, .42f), grate + new Vector3(.27f, .012f, .42f));
                for (int bar = -3; bar <= 3; bar++)
                {
                    var slot = grate + dir * (bar * .105f);
                    furn.Box(M("Metal"), slot - new Vector3(.24f, -.014f, .019f), slot + new Vector3(.24f, .026f, .019f));
                }
                Steam.Vent(grate + Vector3.up * .025f, root, Vector3.up, 1.55f);
            }
            // Low wayfinding lanterns along the station approach. Keep crossings clear.
            if(dir.z>0 && i==5 && j%3!=0){
                for(int k=-1;k<=1;k+=2){
                    var curb=a+side*k*(Road+.29f)+Vector3.up*Kerb;
                    for(int n=0;n<10;n++){
                        float at=10+n*6.35f;
                        if(NearLamp(at,i,j)||Mathf.Abs(at-28)<3||Mathf.Abs(at-54)<3)continue;
                        var foot=curb+dir*at;
                        if(!Reserve(foot,.42f))continue;
                        void Piece(string mat,float radius,float lo,float hi){
                            var d=new Vector3(radius,0,radius);
                            furn.Box(M(mat),foot-d+Vector3.up*lo,foot+d+Vector3.up*hi);
                        }
                        Piece("Metal",.144f,0,.065f);
                        Piece("Fascia",.118f,.065f,.44f);
                        Piece("LanternW",.097f,.44f,.755f);
                        Piece("Fascia",.12f,.755f,.864f);
                        Piece("Trim",.108f,.864f,.88f);
                        for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
                            var pin=foot+new Vector3(x*.099f,0,z*.099f);
                            furn.Box(M("Metal"),pin+new Vector3(-.017f,.44f,-.017f),pin+new Vector3(.017f,.755f,.017f));
                        }
                    }
                }
            }
            // lamps: alternate sides every ~26 m, swan neck over the road
            for (float s = Road + 10; s < P - Road - 6; s += 26)
            {
                int k = ((int)(s / 26) + i + j) % 2 == 0 ? 1 : -1;
                var basep = a + dir * s + side * k * (Road + .55f) + Vector3.up * Kerb;
                if (InDepotDrive(basep, 2f)) continue;
                var rot = Quaternion.LookRotation(-side * k, Vector3.up);
                PutKit(furn, "Prop_lamp", basep, rot);
                if (s < 26 && (i+j)%2 == (dir.x==0 ? 0 : 1)) Stop(furn,basep,dir,side*k);
                var post = new GameObject("LampPost"); post.layer = 10; post.transform.SetParent(root, false); post.transform.position = basep;
                var pc = post.AddComponent<CapsuleCollider>(); pc.center = new Vector3(0, 4.5f, 0); pc.height = 9; pc.radius = .14f;
                var head = basep + Vector3.up * 8.85f + (-side * k) * 2.45f;
                var go = new GameObject("Lamp"); go.transform.SetParent(root, false); go.transform.position = head; go.transform.rotation = Quaternion.LookRotation(Vector3.down, -side * k);
                var l = go.AddComponent<Light>(); go.AddHDLight(LightType.Spot);
                l.type = LightType.Spot; l.spotAngle = 91; l.innerSpotAngle = 52;
                bool blue=(i+j+(int)(s/26))%3!=1;
                l.color=blue?new Color(.73f,.84f,1):Th.lamp; l.lightUnit = LightUnit.Lumen; l.intensity = blue?8600:6800; l.range = 28;
                l.shadows = LightShadows.None;
                var hd = go.GetComponent<HDAdditionalLightData>(); hd.fadeDistance = 180; hd.volumetricFadeDistance = 90; hd.volumetricDimmer = 1.4f; hd.SetShadowResolution(512);
                lamps.Add(l); lightCount++;
                var lens = new GameObject("LampGlow"); lens.transform.SetParent(go.transform, false);
                furn.Box(M(blue?"LampCool":"Lamp"), head + new Vector3(-.18f, -.08f, -.18f), head + new Vector3(.18f, -.02f, .18f));
            }
            // kerbside clutter: vending machines, bins, cones, barriers, crates, a yatai stall now and then
            for (int k = -1; k <= 1; k += 2)
            {
                for (float s = Road + 8; s < P - Road - 8; s += r.Range(13f, 21f))
                {
                    var p = a + dir * s + side * k * (Road + Walk - .5f) + Vector3.up * Kerb;
                    if(NearLamp(s,i,j) || Mathf.Abs(s-28)<2.4f || Mathf.Abs(s-54)<2.4f || !Reserve(p,1.55f)) continue;
                    var face = Quaternion.LookRotation(-side * k, Vector3.up);
                    float roll = r.Value;
                    // The night market already has a lit counter, furniture and a drinks machine.
                    if (Th.key == "lantern" && Mathf.Abs(p.x-(2*P+Road+Walk-.5f)) < .1f &&
                        Mathf.Abs(p.z-2.5f*P) < 28 && roll < .21f) continue;
                    if (roll < .16f) { DynProp("Prop_vend", p, face, 0); SpillLight(p + face * new Vector3(0, 1.2f, .8f), new Color(.75f, .9f, 1f), 6, 260); }
                    else if (roll < .21f) { DynProp("Prop_stall", p - side * k * .6f, face, 0); SpillLight(p + Vector3.up * 2.2f - side * k * 1.2f, new Color(1f, .5f, .2f), 9, 900); }
                    else if (roll < .34f)   // planters and street trees: green against the neon
                    {
                        var pc = p - side * k * .2f;
                        if (r.Chance(.4f))
                        {
                            furn.Box(M("Dark"), pc + new Vector3(-.45f, 0, -.45f), pc + new Vector3(.45f, .12f, .45f));
                            furn.Box(M("Wood"), pc + new Vector3(-.06f, 0, -.06f), pc + new Vector3(.06f, 2.6f, .06f));
                            vines.Clump(pc + Vector3.up * 3.0f, 1.15f, 34); vines.Clump(pc + Vector3.up * 2.4f, .8f, 14);
                        }
                        else
                        {
                            var ext = (dir * .7f + side * .28f); var lo = pc - new Vector3(Mathf.Abs(ext.x), 0, Mathf.Abs(ext.z)); var hi = pc + new Vector3(Mathf.Abs(ext.x), .55f, Mathf.Abs(ext.z));
                            furn.Box(M(r.Chance(.5f) ? "Wood" : "Dark"), lo, hi);
                            vines.Clump(pc + Vector3.up * .8f - dir * .35f, .45f, 12); vines.Clump(pc + Vector3.up * .8f + dir * .35f, .45f, 12);
                        }
                    }
                    else if (roll < .48f) parkSpots.Add((a + dir * s + side * k * (Road - 1.2f), dir * (k > 0 ? 1 : -1)));
                }
            }
            // steam from a manhole in the road
        }

        /// <summary>A loose street prop as its own object: mass 0 = static (vending machines, stalls), else a physics body that tumbles when hit.</summary>
        void DynProp(string rootName, Vector3 pos, Quaternion rot, float mass)
        {
            var go = kit.Spawn(rootName, root); go.transform.SetPositionAndRotation(pos, rot);
            var b = new Bounds(); bool first = true;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var mb = mf.sharedMesh.bounds; var m = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int c = 0; c < 8; c++) { var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) * 2 - 1, (c & 2) - 1, (c & 4) / 2 - 1))); if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p); }
            }
            var bc = go.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size;
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = mass > 0 ? 12 : 10;
            if (mass > 0) { var rb = go.AddComponent<Rigidbody>(); rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.sleepThreshold = .1f; rb.Sleep(); }
        }

        // ------------------------------------------------------------------ overhead cables and lantern strings
        void BuildCables()
        {
            var cb = new MeshBuilder(); var lan = new MeshBuilder();
            if(Th.key=="lantern"||Th.key=="drowned"){
                vermilion=Silk(34,2.3f,.55f);apricot=Silk(56,24,7);
            }
            var pts = new List<Vector3>();
            for (int i = 0; i <= nx; i++) for (int j = 0; j < nz; j++) CableSpan(cb, lan, pts, new Vector3(i * P, 0, j * P), Vector3.forward);
            for (int j = 0; j <= nz; j++) for (int i = 0; i < nx; i++) CableSpan(cb, lan, pts, new Vector3(i * P, 0, j * P), Vector3.right);
            cb.Bake("Cables", root, false); lan.Bake("Lanterns", root, false);
        }
        Material vermilion,apricot;
        void CableSpan(MeshBuilder cb, MeshBuilder lan, List<Vector3> pts, Vector3 a, Vector3 dir)
        {
            var side = new Vector3(dir.z, 0, -dir.x);
            if(dir.z!=0 && a.x==P)return;
            if(dir.z!=0 ? (a.x==0 || a.x==SizeX) : (a.z==0 || a.z==SizeZ)) return;
            int n = r.Range(1, 4);
            for (int c = 0; c < n; c++)
            {
                float s = r.Range(Road + 8, P - Road - 8); if(NearLamp(s,0,0)) continue; float h = r.Range(7.3f, 8.6f); float h2 = h + r.Range(-.35f, .35f);
                var p0 = a + dir * s + side * (Road + Walk + .1f) + Vector3.up * h; var p1 = a + dir * (s + r.Range(-6f, 6f)) - side * (Road + Walk + .1f) + Vector3.up * h2;
                pts.Clear(); float sag = r.Range(.6f, 1.6f);
                for (int k = 0; k <= 12; k++) { float t = k / 12f; pts.Add(Vector3.Lerp(p0, p1, t) + Vector3.down * sag * 4 * t * (1 - t)); }
                cb.Tube(M("Cable"), pts, .018f);
                if (r.Chance(.45f)) for (int k = 1; k < 12; k += r.Range(1, 3)) if (r.Chance(.6f)) vines.Hang(pts[k], r.Range(.6f, 3.5f), Vector3.zero);
                if (r.Chance(.55f * Th.lanterns))   // paper lanterns hanging on this one
                {
                    bool red = r.Chance(.75f); var lm = red ? M("Lantern") : M("LanternW");
                    for (int k = 1; k < 12; k += 1)
                    {
                        var q = pts[k] + Vector3.down * .35f;
                        if(vermilion && k%2==0)continue;
                        float height=vermilion?(k%4==1?.71f:.45f):.36f;
                        var shade=vermilion?(k%4==1?vermilion:apricot):lm;
                        q=pts[k]-Vector3.up*(.16f+height*.5f);
                        Lantern(lan,shade,q,.22f,height);
                        if(vermilion){
                            var black=M("Fascia");
                            cb.Tube(black,new[]{pts[k],q+Vector3.up*height*.45f},.016f);
                            foreach(int sign in new[]{1,-1}){
                                var u=q+Vector3.up*(sign*height*.47f);
                                cb.Tube(black,new[]{u-Vector3.up*.042f,u+Vector3.up*.042f},.154f,10);
                            }
                            cb.Tube(shade,new[]{q-Vector3.up*height*.5f,q-Vector3.up*(height*.5f+.18f)},.022f,6);
                        }
                    }
                    if (r.Chance(.35f)) SpillLight(pts[6] + Vector3.down * .6f, red ? new Color(1f, .35f, .12f) : new Color(1f, .8f, .55f), 12, 450);
                }
            }
        }
        static void Lantern(MeshBuilder mb, Material m, Vector3 c, float rad, float h)
        {
            const int seg = 8; var ring = new Vector3[seg + 1];
            float[] prof = { .55f, .9f, 1f, .9f, .55f }; float[] ys = { -1, -.55f, 0, .55f, 1 };
            for (int y = 0; y < prof.Length - 1; y++)
                for (int s = 0; s < seg; s++)
                {
                    float a0 = s * Mathf.PI * 2 / seg, a1 = (s + 1) * Mathf.PI * 2 / seg;
                    Vector3 P(float a, int yi) => c + new Vector3(Mathf.Cos(a) * rad * prof[yi], ys[yi] * h / 2, Mathf.Sin(a) * rad * prof[yi]);
                    mb.Quad(m, P(a0, y), P(a1, y), P(a1, y + 1), P(a0, y + 1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
        }

        // ------------------------------------------------------------------ beyond the map: a dense skyline into the fog
        /// <summary>The city beyond the playable blocks: towers with stepped tops, crowns and window grids on every face,
        /// clustered into districts, so the horizon reads as more city in every direction instead of fog slabs.</summary>
        void BuildOuter()
        {
            if (Wilds.World.Planned != null) return;   // this knot stands in open country: the Wilds are its horizon
            var mb = new MeshBuilder(); var win = new MeshBuilder();
            var wins = new[] { M("WinLit"), M("WinLitWarm"), M("WinLitWarm"), M("WinDim"), M("WinLitCool"), M("WinNeon") };
            var cen = new Vector3(SizeX / 2, 0, SizeZ / 2); float half = Mathf.Max(SizeX, SizeZ) / 2;
            // clusters of tall towers (downtowns) plus a carpet of mid-rise between them
            var hubs = new List<Vector3>(); for (int k = 0; k < 7; k++) { float ang = r.Range(0f, Mathf.PI * 2); hubs.Add(cen + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r.Range(half + 220, half + 620)); }
            var skyline=new List<Bounds>(); int n = 0;
            for (int k = 0; k < 2100 && n < 440; k++)
            {
                float ang = r.Range(0f, Mathf.PI * 2); float dist = r.Range(half + 110, half + 720);
                var c = cen + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * dist;
                if (c.x > -60 && c.z > -60 && c.x < SizeX + 60 && c.z < SizeZ + 60) continue;
                float hub = 0; foreach (var h0 in hubs) hub = Mathf.Max(hub, 1 - Vector3.Distance(h0, c) / 220);
                float w = r.Range(16f, 38f), d = r.Range(16f, 38f);
                float h = Mathf.Lerp(r.Range(20f, 60f), r.Range(90f, 260f), hub * hub) * r.Range(.8f, 1.2f);
                var lot=new Bounds(c,new Vector3(w+6,1,d+6));
                if(skyline.Exists(other=>other.Intersects(lot))) continue;
                skyline.Add(lot);
                n++;
                float y = 0, ww = w, dd = d; int tiers = h > 110 ? r.Range(2, 4) : 1; var cw = new Vector3[0];
                for (int t = 0; t < tiers; t++)
                {
                    float th = t == tiers - 1 ? h - y : h * r.Range(.35f, .55f) * (t == 0 ? 1 : .6f); if (th < 6) break;
                    var lo = c - new Vector3(ww / 2, -y, dd / 2); var hi = c + new Vector3(ww / 2, y + th, dd / 2);
                    mb.Box(M("Dark"), lo, hi, 4);
                    // window grid: 3.4 m bays, 3.2 m floors; only lit ones become geometry
                    float lit = r.Range(.12f, .45f); var wm = wins[r.Range(0, wins.Length)]; bool bands = r.Chance(.3f);
                    for (int face = 0; face < 4; face++)
                    {
                        float len = face % 2 == 0 ? ww : dd; int cols = Mathf.Max(1, (int)(len / 3.4f));
                        Vector3 o, ax, nrm;
                        switch (face)
                        {
                            case 0: o = new Vector3(lo.x, 0, lo.z - .05f); ax = Vector3.right; nrm = Vector3.back; break;
                            case 1: o = new Vector3(hi.x + .05f, 0, lo.z); ax = Vector3.forward; nrm = Vector3.right; break;
                            case 2: o = new Vector3(hi.x, 0, hi.z + .05f); ax = Vector3.left; nrm = Vector3.forward; break;
                            default: o = new Vector3(lo.x - .05f, 0, hi.z); ax = Vector3.back; nrm = Vector3.left; break;
                        }
                        float step = len / cols;
                        for (float fy = y + 4f; fy < y + th - 2.5f; fy += 3.2f)
                        {
                            if (bands) { if (r.Chance(lit)) { var m2 = r.Chance(.8f) ? wm : wins[r.Range(0, wins.Length)]; var p0 = o + ax * .4f + Vector3.up * fy; var p1 = o + ax * (len - .4f) + Vector3.up * fy; win.Quad(m2, p0, p1, p1 + Vector3.up * 1.3f, p0 + Vector3.up * 1.3f, new Vector2(.02f, .52f), new Vector2(.23f, .52f), new Vector2(.23f, .73f), new Vector2(.02f, .73f)); } continue; }
                            for (int ci = 0; ci < cols; ci++)
                            {
                                if (!r.Chance(lit)) continue;
                                var m2 = r.Chance(.75f) ? wm : wins[r.Range(0, wins.Length)];
                                var p0 = o + ax * (ci * step + step * .2f) + Vector3.up * fy; var p1 = o + ax * (ci * step + step * .8f) + Vector3.up * fy;
                                win.Quad(m2, p0, p1, p1 + Vector3.up * 1.7f, p0 + Vector3.up * 1.7f, new Vector2(.02f, .52f), new Vector2(.23f, .52f), new Vector2(.23f, .73f), new Vector2(.02f, .73f));
                            }
                        }
                    }
                    y += th; ww *= r.Range(.6f, .82f); dd *= r.Range(.6f, .82f);
                }
                // crowns: a lit edge band, a spire, or a red-lit mast
                if (h > 90)
                {
                    int crown = r.Range(0, 3); var top = c + Vector3.up * y;
                    if (crown == 0) { var m2 = M(r.Pick("WinNeon", "LampCool", "Lantern")); mb.Box(m2, top - new Vector3(ww / 2 + .2f, 1.4f, dd / 2 + .2f), top + new Vector3(ww / 2 + .2f, -.8f, dd / 2 + .2f)); }
                    else if (crown == 1) { mb.Tube(M("Metal"), new[] { top, top + Vector3.up * r.Range(14f, 40f) }, .5f, 5); }
                    AircraftLight(top + Vector3.up * (crown == 1 ? 30 : 1.6f));
                }
                else if (r.Chance(.5f)) { var top = c + Vector3.up * y; mb.Box(M("Trim"), top - new Vector3(1.5f, 0, 1.5f), top + new Vector3(1.5f, 2.6f, 1.5f)); }
            }
            mb.Bake("Skyline", root, false); win.Bake("SkylineWindows", root, false);
        }

        static void AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var bc = go.AddComponent<BoxCollider>(); bc.center = go.transform.InverseTransformPoint(center); bc.size = size;
        }

        // ------------------------------------------------------------------ queries used by traffic, peds and fares
        public Vector3 Node(int i, int j) => new Vector3(i * P, 0, j * P);
        public bool InBounds(Vector3 p) => p.x > -20 && p.z > -20 && p.x < SizeX + 20 && p.z < SizeZ + 20;
        public Vector3 RandomStreetPoint(Rng rr, out Vector3 dir)
        {
            bool alongZ = rr.Chance(.5f);
            if (alongZ) { int i = rr.Range(0, nx + 1), j = rr.Range(0, nz); dir = Vector3.forward; return new Vector3(i * P - 1.9f, 0, j * P + rr.Range(Road + 8, P - Road - 8)); }
            else { int i = rr.Range(0, nx), j = rr.Range(0, nz + 1); dir = Vector3.right; return new Vector3(i * P + rr.Range(Road + 8, P - Road - 8), 0, j * P + 1.9f); }
        }
    }

    /// <summary>Steps a frame-animated billboard (frames laid out horizontally in the sign atlas).</summary>
    public class ScreenAnim : MonoBehaviour
    {
        City.Slot s; Renderer rend; MaterialPropertyBlock mpb; float t; static readonly int EmST = Shader.PropertyToID("_EmissiveColorMap_ST");
        public void Init(City.Slot slot) { s = slot; rend = GetComponent<Renderer>(); mpb = new MaterialPropertyBlock(); t = Random.value * 3; }
        void Update()
        {
            if (rend == null) return; t += Time.deltaTime;
            int f = (int)(t * 3) % s.frames;
            rend.GetPropertyBlock(mpb); var st = new Vector4(1, 1, f * s.fw, 0); mpb.SetVector(Mats.BaseMapST, st); mpb.SetVector(EmST, st); rend.SetPropertyBlock(mpb);
        }
    }
}
