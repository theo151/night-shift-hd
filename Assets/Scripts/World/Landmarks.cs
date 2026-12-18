using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The city's landmarks and kit pieces: hand-modelled Neo City towers stand on a handful of blocks as the
    /// skyline the player navigates by (each on its own plaza with street stalls and terminals), the freight yards
    /// round the Halo Loop get working cranes, sorting halls and a control tower, and the pavements get terminals.
    /// Everything comes from Resources/Kit (built by Night Shift → Build kit); if the kit is missing the city falls
    /// back to its procedural blocks.
    /// </summary>
    public partial class City
    {
        static readonly Dictionary<string, GameObject> kitPrefabs = new();
        public static GameObject KitPrefab(string name)
        {
            if (kitPrefabs.TryGetValue(name, out var p)) return p;
            return kitPrefabs[name] = Resources.Load<GameObject>("Kit/" + name);
        }
        static Bounds KitBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }
        /// <summary>A kit piece standing on `at` (its base centre), turned `yaw`, scaled so its footprint fits `fit` metres (0: as modelled).</summary>
        public GameObject Kit(string name, Vector3 at, float yaw, Transform parent, float fit = 0, float maxScale = 1)
        {
            var src = KitPrefab(name); if (!src) return null;
            var go = Instantiate(src, parent); go.name = name;
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            if (fit > 0)
            {
                var b = KitBounds(go); float s = Mathf.Min(maxScale, fit / Mathf.Max(.1f, Mathf.Max(b.size.x, b.size.z)));
                go.transform.localScale = Vector3.one * s;
            }
            // Railing feet and hanging glass extend below these facades. Seat the masonry on the paving.
            float toe = name switch { "CPK_MidRiseG" => 1.17f, "CPK_TowerF" => .23f, _ => 0 };
            var bb = KitBounds(go);
            go.transform.position += Vector3.up * (at.y - bb.min.y - toe * go.transform.localScale.y);
            KeepStructure(go);
            return go;
        }

        // The imported LODs reuse the same facade renderer twice. Fade only the accessories,
        // leaving walls, frames and foundations continuously visible through the transition.
        static void KeepStructure(GameObject go)
        {
            if (!go.name.StartsWith("CPK_") || !go.TryGetComponent<LODGroup>(out var group)) return;
            var levels = group.GetLODs();
            if (levels.Length != 2) return;
            var shell = new HashSet<Renderer>(levels[1].renderers);
            var trim = new List<Renderer>();
            foreach (var part in levels[0].renderers)
            {
                if (!part || shell.Contains(part)) continue;
                string n = part.name;
                if (n.Contains("Door") || n.Contains("Frame") || n.Contains("Mull") ||
                    n.Contains("Construction") || n.Contains("Railing") || n.Contains("Beam")) continue;
                trim.Add(part);
            }
            group.SetLODs(trim.Count == 0 ? System.Array.Empty<LOD>() :
                new[] { new LOD(.22f, trim.ToArray()) });
        }

        // landmark blocks: which tower stands where (skipped if the block is taken by something with a story role)
        static readonly (string kit, int i, int j, float yaw)[] LandmarkPlan =
        {
            ("NEC_BldgLG_B", 2, 3, 0), ("NEC_BldgLG_C", 7, 4, 90), ("NEC_BldgLG_A", 5, 5, 0), ("NEC_BldgMD_C", 3, 6, 90),
            ("NEC_BldgMD_B", 8, 7, 180), ("NEC_BldgLG_C", 2, 8, 270), ("NEC_BldgMD_A", 6, 8, 0), ("NEC_BldgLG_B", 8, 2, 90),
        };
        bool LandmarkAt(int i, int j, out (string kit, float yaw) lm)
        {
            foreach (var p in LandmarkPlan) if (p.i == i && p.j == j && KitPrefab(p.kit)) { lm = (p.kit, p.yaw); return true; }
            lm = default; return false;
        }

        /// <summary>A block given over to one Neo City building on a paved plaza, with stalls and terminals round it.</summary>
        void Landmark(int i, int j, string kit, float yaw)
        {
            float x0 = i * P + Road + Walk, x1 = (i + 1) * P - Road - Walk, z0 = j * P + Road + Walk, z1 = (j + 1) * P - Road - Walk;
            var c = new Vector3((x0 + x1) * .5f, Kerb, (z0 + z1) * .5f);
            var host = new GameObject($"Landmark {kit} {i}-{j}").transform; host.SetParent(root, false);
            var go = Kit(kit, c, yaw, host, (x1 - x0) - 4, 1);
            if (!go) return;
            var b = KitBounds(go);
            buildings.Add(b); RecordRoof(b.min, b.max, b.max.y);
            // where the building leaves the lot free: a plaza with food stalls, terminals and planters
            var r2 = new Rng(i * 131 + j * 17);
            float fx0 = b.min.x - x0, fx1 = x1 - b.max.x, fz0 = b.min.z - z0, fz1 = z1 - b.max.z;
            var spots = new List<(Vector3 p, float yaw)>();
            for (float s = x0 + 4; s < x1 - 4; s += 9) { if (fz0 > 6) spots.Add((new Vector3(s, Kerb, z0 + 3), 180)); if (fz1 > 6) spots.Add((new Vector3(s, Kerb, z1 - 3), 0)); }
            for (float s = z0 + 4; s < z1 - 4; s += 9) { if (fx0 > 6) spots.Add((new Vector3(x0 + 3, Kerb, s), 270)); if (fx1 > 6) spots.Add((new Vector3(x1 - 3, Kerb, s), 90)); }
            string[] stalls = { "NEC_BldgSM_A", "NEC_BldgSM_B", "NEC_BldgSM_C", "MTM_PropKiosk_A", "MTM_PropKiosk_A" };
            int placed = 0;
            foreach (var sp in spots)
            {
                if (!r2.Chance(.55f) || placed > 7) continue;
                var pick = stalls[r2.Range(0, stalls.Length)];
                var st = Kit(pick, sp.p, sp.yaw + 180, host);
                if (!st) continue; placed++;
                var sb = KitBounds(st); buildings.Add(sb);
                if (pick.StartsWith("NEC")) SpillLight(sb.center + Vector3.up * 1.5f, r2.Chance(.5f) ? new Color(1f, .55f, .25f) : new Color(.35f, .8f, 1f), 9, 900);
                hailSpots.Add(sp.p + Quaternion.Euler(0, sp.yaw, 0) * Vector3.forward * -2.5f);
            }
            // light the base so the tower reads from the street, and its crown from across the city
            foreach (var corner in new[] { new Vector3(b.min.x, Kerb, b.min.z), new Vector3(b.max.x, Kerb, b.min.z), new Vector3(b.min.x, Kerb, b.max.z), new Vector3(b.max.x, Kerb, b.max.z) })
                WallWash(corner + (c - corner).normalized * -2 + Vector3.up * .5f, (c - corner).normalized + Vector3.up * 1.6f, r2.Chance(.5f) ? new Color(.45f, .8f, 1f) : new Color(1f, .45f, .6f), 40, 14000, 70);
            if (b.size.y > 60) AircraftLight(new Vector3(c.x, b.max.y + 1.5f, c.z));
        }

        // ---- kit blocks: about a third of the ordinary blocks are built from the Cyberpunk Mini Kit instead of procedural
        //      rows: a hero building on the block, smaller kit buildings filling the strips it leaves, a paved forecourt.
        static readonly string[] CpkHeroes = { "CPK_TowerC", "CPK_TowerF", "CPK_BldgLG_E", "CPK_XL_Bldg_C", "CPK_L_Bldg_H", "CPK_BldgM_D", "NEC_BldgLG_C", "NEC_BldgMD_B" };
        static readonly string[] CpkFill = { "CPK_MidRiseG", "CPK_M_Bldg_B", "CPK_BldgS_B", "@Tower_02", "@Tower_03", "@Tower_08", "NEC_BldgMD_A" };
        bool KitBlockAt(int i, int j)
        {
            if (!KitPrefab("CPK_TowerC")) return false;
            uint h = (uint)(i * 73856093) ^ (uint)(j * 19349663) ^ (uint)(Th.key.GetHashCode());
            return (h % 100) < 24;
        }

        /// <summary>One of the modular Cyberpunk towers: base, low, a stack of mid floors, top. Returns the whole stack's root.</summary>
        GameObject KitStack(string tower, Vector3 at, float yaw, Transform parent, int mids)
        {
            var host = new GameObject(tower.TrimStart('@')).transform; host.SetParent(parent, false);
            host.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            string n = "CPK_" + tower.TrimStart('@');
            // Repeat between corresponding wall seams. Bounds include aerials, laundry and scaffolding.
            float midH = tower switch { "@Tower_02" => 11f, "@Tower_03" => 29.5f, "@Tower_08" => 31.9f, _ => 0f };
            if (midH == 0 || !KitPrefab(n + "_Base") || !KitPrefab(n + "_Low") ||
                !KitPrefab(n + "_Mid") || !KitPrefab(n + "_Top")) { Destroy(host.gameObject); return null; }
            void Part(string s, float lift) { var src = KitPrefab(n + s); if (!src) return; var g = Instantiate(src, host); KeepStructure(g); g.transform.localPosition = Vector3.up * lift; g.transform.localRotation = Quaternion.identity; }
            Part("_Base", 0); Part("_Low", 0);
            for (int k = 0; k < mids; k++) Part("_Mid", k * midH);
            Part("_Top", (mids - 1) * midH);
            // one collider round the whole stack (the parts carry none)
            var b = KitBounds(host.gameObject); var bc = host.gameObject.AddComponent<BoxCollider>();
            bc.center = host.InverseTransformPoint(b.center); var ls = Quaternion.Inverse(host.rotation) * b.size; bc.size = new Vector3(Mathf.Abs(ls.x) * .88f, b.size.y, Mathf.Abs(ls.z) * .88f);
            host.gameObject.layer = 10;
            return host.gameObject;
        }

        // One destination on Lantern Row. Coordinates run along the frontage and into the block.
        // Negative depth faces the road. Keep the two narrow service lanes between businesses open.
        public static bool MarketFront(Vector3 p) => Th.key == "lantern" &&
            Mathf.Abs(p.x-2*P) > Road-2 && Mathf.Abs(p.x-2*P) < Road+Walk+1 && Mathf.Abs(p.z-2.5f*P) < 29;

        bool BuildExchange(int i, int j)
        {
            if (Th.key != "lantern" || i != 2 || j != 2) return false;
            if (!KitPrefab("FTS_FruitShop") || !KitPrefab("FTS_WorkshopRestaurant") ||
                !KitPrefab("FTS_MechanicShop") || !KitPrefab("NT2_LargeF") ||
                !KitPrefab("NT2_LargeB") || !KitPrefab("NT2_MediumH")) return false;

            var host = new GameObject("Night market").transform;
            host.SetParent(root,false);
            var origin = new Vector3((i+.5f)*P,Kerb,(j+.5f)*P);
            Vector3 W(float along,float height,float depth) => origin + new Vector3(depth,height,-along);
            void Place(string key,float x,float z,float angle,float fit=0)
            {
                var go = Kit(key,W(x,0,z),90+angle,host,fit);
                var bounds = KitBounds(go);
                float sink = key.StartsWith("NT2_") ? 1.15f*go.transform.localScale.y : .025f;
                var shift = W(x,-sink,z) - new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                go.transform.position += shift;
                bounds.center += shift;
                buildings.Add(bounds);
                RecordRoof(bounds.min,bounds.max,bounds.max.y);
            }
            Place("FTS_FruitShop",-17.4f,-25,180);
            Place("FTS_WorkshopRestaurant",-.6f,-20.65f,-90);
            Place("FTS_MechanicShop",18.7f,-19.6f,180);
            Place("NT2_MediumH",-21,-10,90);
            Place("NT2_LargeF",-10,17,0,38);
            Place("NT2_LargeB",19.5f,12,90,22);

            // The last open kitchen is the visual centre. Spill onto the pavement from
            // below the menu, pick up the fruit under canvas, then cool off at the garage.
            var tungsten = new Color(1,.56f,.26f);
            SpillLight(W(-1.5f,3.12f,-24.7f),tungsten,6,235);
            SpillLight(W(1.7f,2.8f,-24.2f),new Color(1,.32f,.14f),5,170);
            SpillLight(W(-20.3f,2.24f,-27.96f),new Color(1,.75f,.46f),5,420);
            SpillLight(W(-15.6f,1.98f,-28.4f),tungsten,4,245);
            SpillLight(W(16,3.6f,-26.1f),new Color(.44f,.73f,.87f),9,510);
            WallWash(W(9.9f,.5f,-16),new Vector3(.36f,1,.22f),new Color(.35f,.48f,.83f),19,3000,54);
            WallWash(W(-10.6f,.45f,-19),new Vector3(.26f,1,-.28f),tungsten,15,1950,62);

            // Pool lights have no shadows. Reserve two local shadow maps for the awning
            // and the alley, so furniture, cables and people break up the light on the paving.
            void Key(string label,Vector3 from,Vector3 target,Color tint,float beam,float power,float reach)
            {
                var fixture = new GameObject(label);
                fixture.transform.SetParent(host,false);
                fixture.transform.SetPositionAndRotation(from, Quaternion.LookRotation(target-from));
                var light = fixture.AddComponent<Light>();
                fixture.AddHDLight(LightType.Spot);
                light.type=LightType.Spot;
                light.spotAngle=beam;
                light.innerSpotAngle=beam*.56f;
                light.color=tint;
                light.lightUnit=LightUnit.Lumen;
                light.intensity=power;
                light.range=reach;
                light.shadows=LightShadows.Soft;
                var hd=fixture.GetComponent<HDAdditionalLightData>();
                hd.SetShadowResolution(1024);
                hd.fadeDistance=85;
                hd.shadowFadeDistance=65;
                hd.volumetricFadeDistance=70;
                hd.volumetricDimmer=2.4f;
                light.shapeRadius=.19f;
            }
            Key("Kitchen pass", W(-1.68f,3.57f,-26.68f),W(.6f,0,-30.7f),tungsten,89,4400,13);
            Key("Service lane",W(-9.7f,6.5f,-14),W(-10,0,-31),new Color(.52f,.73f,1),40,15400,29);
            Steam.Vent(W(-9.55f,.08f,-23),host,new Vector3(-.21f,1,.12f),1.15f);
            Steam.Vent(W(.4f,2.1f,-25.95f),host,new Vector3(-.32f,1,.16f),.37f);

            // Bent glass bowl and three rising wisps on a steel rack above the eaves.
            var rack=new MeshBuilder();
            var tubing=new MeshBuilder();
            var ivory=new MeshBuilder();
            Vector3 S(float x,float y,float d=0) => W(x+1.8f,y+6.26f,-26.28f+d);
            void Rail(float x,float y,float d,float width,float height,float depth)
            {
                var c=S(x,y,d);
                var e=new Vector3(depth,height,width)*.5f;
                rack.Box(M("Metal"),c-e,c+e);
            }
            foreach(float x in new[]{-.71f,.71f})
            {
                Rail(x,-.4f,.19f,.065f,2.6f,.08f);
                Rail(x,-1.32f,.87f,.095f,.09f,1.67f);
            }
            Rail(0,.01f,.13f,2.85f,.058f,.08f);
            Rail(0,-.72f,.13f,1.99f,.054f,.08f);
            var line=new List<Vector3>();
            for(int n=0;n<=48;n++)
            {
                float t=n*Mathf.PI/48;
                line.Add(S(1.29f*Mathf.Cos(t),-.03f-.89f*Mathf.Sin(t)));
            }
            tubing.Tube(M("NeonOrange"),line,.047f,10);
            tubing.Tube(M("NeonOrange"),new[]{S(-1.39f,.08f),S(1.39f,.08f)},.046f,10);
            tubing.Tube(M("NeonOrange"),new[]{S(-.52f,-1.04f),S(.52f,-1.04f)},.04f,10);
            for(int k=-1;k<=1;k++)
            {
                line.Clear();
                for(int n=0;n<=32;n++)
                {
                    float t=n/32f;
                    line.Add(S(.46f*k+.092f*Mathf.Sin(t*6.28f),.32f+t*(k==0?1.04f:.74f)));
                }
                ivory.Tube(M("NeonWhite"),line,.036f,9);
            }
            rack.Bake("Enamel rack",host);
            void Glow(MeshBuilder geometry,Color radiance)
            {
                var mr=geometry.Bake("Kitchen glass",host,false).GetComponent<MeshRenderer>();
                var block=new MaterialPropertyBlock();
                block.SetVector("_EmissiveColor",radiance);
                mr.SetPropertyBlock(block);
            }
            Glow(tubing,new Color(28,2.5f,.85f));
            Glow(ivory,new Color(16,10,5));
            SpillLight(S(0,0,.6f),new Color(1,.18f,.08f),7,900);
            BuildTideMarket(host);
            hailSpots.Add(W(1,0,-31.6f));
            return true;
        }

        void KitBlock(int i, int j)
        {
            float x0 = i * P + Road + Walk, x1 = (i + 1) * P - Road - Walk, z0 = j * P + Road + Walk, z1 = (j + 1) * P - Road - Walk;
            var host = new GameObject($"Kit block {i}-{j}").transform; host.SetParent(root, false);
            var r2 = new Rng(i * 977 + j * 131 + 5);
            var taken = new List<Bounds>();
            bool Free(Bounds b) { foreach (var t in taken) { var a = t; a.Expand(new Vector3(1.2f, 0, 1.2f)); if (a.Intersects(b)) return false; } return b.min.x > x0 - .5f && b.max.x < x1 + .5f && b.min.z > z0 - .5f && b.max.z < z1 + .5f; }
            void Keep(GameObject g) { var b = KitBounds(g); taken.Add(b); buildings.Add(b); RecordRoof(b.min, b.max, b.max.y); }
            // the hero: pushed to one side of the block so the rest stays open for the fill and a forecourt
            string hero = CpkHeroes[r2.Range(0, CpkHeroes.Length)];
            float yaw = r2.Pick(0f, 90f, 180f, 270f);
            bool alongX = r2.Chance(.5f);
            var hc = new Vector3((x0 + x1) * .5f, Kerb, (z0 + z1) * .5f);
            var go = Kit(hero, hc, yaw, host, 40, 1);
            if (go)
            {
                var b = KitBounds(go);
                // slide it against the chosen edge
                Vector3 shift = alongX ? new Vector3(0, 0, r2.Chance(.5f) ? (z1 - b.max.z) : (z0 - b.min.z)) : new Vector3(r2.Chance(.5f) ? (x1 - b.max.x) : (x0 - b.min.x), 0, 0);
                go.transform.position += shift; Keep(go);
                if (b.size.y > 60) AircraftLight(new Vector3(go.transform.position.x, b.max.y + 1.5f, go.transform.position.z));
            }
            // the fill: smaller buildings and modular stacks along the free strips, each facing the nearest street
            for (int tries = 0, placed = 0; tries < 14 && placed < 3; tries++)
            {
                string f = CpkFill[r2.Range(0, CpkFill.Length)];
                var at = new Vector3(r2.Range(x0 + 8, x1 - 8), Kerb, r2.Range(z0 + 8, z1 - 8));
                float dx = Mathf.Min(at.x - x0, x1 - at.x), dz = Mathf.Min(at.z - z0, z1 - at.z);
                float face = dx < dz ? (at.x - x0 < x1 - at.x ? 270 : 90) : (at.z - z0 < z1 - at.z ? 180 : 0);
                var g = f.StartsWith("@") ? KitStack(f, at, face, host, r2.Range(1, 4)) : Kit(f, at, face, host, 22, 1);
                if (!g) continue;
                var gb = KitBounds(g);
                // snap it to the street edge it faces, then keep it only if it fits
                Vector3 snap = face == 270 ? new Vector3(x0 - gb.min.x, 0, 0) : face == 90 ? new Vector3(x1 - gb.max.x, 0, 0) : face == 180 ? new Vector3(0, 0, z0 - gb.min.z) : new Vector3(0, 0, z1 - gb.max.z);
                g.transform.position += snap; gb.center += snap;
                if (!Free(gb)) { Destroy(g); continue; }
                Keep(g); placed++;
                SpillLight(new Vector3(gb.center.x, Kerb + 3, gb.center.z) + (new Vector3(gb.center.x, 0, gb.center.z) - new Vector3((x0 + x1) * .5f, 0, (z0 + z1) * .5f)).normalized * (gb.extents.magnitude * .6f),
                    r2.Chance(.5f) ? new Color(1f, .5f, .3f) : new Color(.4f, .78f, 1f), 12, 1600);
            }
            // a forecourt: stalls and kiosks on what is left, lit from the buildings
            string[] stalls = { "NEC_BldgSM_A", "NEC_BldgSM_B", "NEC_BldgSM_C", "MTM_PropKiosk_A" };
            for (int tries = 0, placed = 0; tries < 12 && placed < 3; tries++)
            {
                var at = new Vector3(r2.Range(x0 + 4, x1 - 4), Kerb, r2.Range(z0 + 4, z1 - 4));
                var st = Kit(stalls[r2.Range(0, stalls.Length)], at, r2.Pick(0f, 90f, 180f, 270f), host);
                if (!st) continue; var sb = KitBounds(st);
                if (!Free(sb)) { Destroy(st); continue; }
                Keep(st); placed++; hailSpots.Add(at + Vector3.forward * 3);
                SpillLight(sb.center + Vector3.up * 1.5f, r2.Chance(.5f) ? new Color(1f, .55f, .25f) : new Color(.35f, .8f, 1f), 9, 900);
            }
        }

        /// <summary>The freight yards round the Halo Loop: mobile cranes over the container rows, a sorting hall, a control tower.</summary>
        void FreightKit()
        {
            if (!KitPrefab("MTM_EquipCraneMobile_A")) return;
            var host = new GameObject("Freight kit").transform; host.SetParent(root, false);
            float o = RingOffset + 108f, spineZ = SpineLine * P;
            var r2 = new Rng(4417);
            void Along(Vector3 a, Vector3 dir, float len, float yaw)
            {
                for (float s = 120; s < len - 60; s += r2.Range(170f, 260f))
                {
                    var p = a + dir * s; if (Mathf.Abs(p.z - spineZ) < 70) continue;
                    string k = r2.Weighted(3f, 1.2f, .8f, 1f, .7f) switch { 0 => "MTM_EquipCraneMobile_A", 1 => "MTM_PropStorageSorting_A", 2 => "MTM_PropTowerControl_A", 3 => "MTM_PropRaisedModules_A", _ => "MTM_PropTanks_A" };
                    var go = Kit(k, p, yaw + r2.Pick(0f, 180f), host, k.Contains("Storage") ? 30 : 0);
                    if (go) { var b = KitBounds(go); SpillLight(b.center + Vector3.up * (b.extents.y + 2), new Color(1f, .62f, .3f), 30, 9000); }
                }
            }
            Along(new Vector3(-o, 0, -o), Vector3.right, SizeX + 2 * o, 0);
            Along(new Vector3(-o, 0, SizeZ + o), Vector3.right, SizeX + 2 * o, 180);
            Along(new Vector3(-o, 0, -o), Vector3.forward, SizeZ + 2 * o, 90);
            Along(new Vector3(SizeX + o, 0, -o), Vector3.forward, SizeZ + 2 * o, 270);
        }
    }
}
