using System.Collections.Generic;
using UnityEngine;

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

        // A walkable arcade between two street buildings, with a taller silhouette behind it.
        // Only ordinary lots reach here. Keep clear of the later Reclaim tower replacements.
        bool BuildExchange(int i, int j)
        {
            int site = (i, j) switch
            {
                (2, 2) => 0, (4, 2) => 1, (5, 2) => 2, (6, 2) => 3,
                (3, 5) => 4, (6, 4) => 5, (7, 6) => 6, (2, 6) => 7, _ => -1
            };
            if (site < 0) return false;
            bool works = site == 3 || site == 5;
            string[] towers = { "LargeD", "LargeF", "LargeB" };
            string[] shops = { "MediumH", "SmallC", "MediumI", "SmallH", "MediumF", "SmallA" };
            int variant = (site + System.Array.IndexOf(Themes, Th) + 6) % 6;
            string rear = "NT2_" + towers[variant % 3];
            string left = site == 5 ? "MTM_BldgSmScienceLab_A" : "NT2_" + shops[variant];
            string right = site == 3 ? "MTM_Equip3DPrinter_A" : "NT2_" + shops[(variant + 2) % 6];
            if (!KitPrefab(rear) || !KitPrefab(left) || !KitPrefab(right)) return false;
            var host = new GameObject($"Exchange {i}-{j}").transform;
            host.SetParent(root, false);
            var origin = new Vector3((i+.5f)*P, Kerb, (j+.5f)*P);
            float yaw = site switch { 0 => 90, 1 => 180, 2 => 0, 3 => 0, _ => (site % 4)*90 };
            var turn = Quaternion.Euler(0, yaw, 0);
            Vector3 W(float x, float y, float z) => origin + turn * new Vector3(x,y,z);
            Color accent = works ? new Color(1,.47f,.12f) : Th.key switch
            {
                "drowned" => new Color(.17f,.82f,1), "stacks" => new Color(1,.17f,.12f),
                "orchard" => new Color(.42f,1,.65f), "spire" => new Color(.63f,.66f,1),
                _ => new Color(1,.28f,.14f)
            };
            void Place(string key, float x, float z, float angle, float fit)
            {
                var go = Kit(key,W(x,0,z),yaw+angle,host,fit);
                var b = KitBounds(go);
                // Authoring feet extend 118 cm below the walking surface.
                float sink = key.StartsWith("NT2_") ? 1.15f * go.transform.localScale.y : 0;
                var delta = W(x,-sink,z) - new Vector3(b.center.x,b.min.y,b.center.z);
                go.transform.position += delta;
                b.center += delta;
                buildings.Add(b);
                RecordRoof(b.min,b.max,b.max.y);
            }
            Place(rear,0,16,site % 2 == 0 ? 0 : 180,40);
            Place(left,-16,-12.5f,site == 5 ? 90 : 0,23);
            Place(right,16,-12.5f,site == 3 ? 90 : 180,24);
            WallWash(W(-6,.45f,1),turn * new Vector3(.2f,1,.42f),accent,36,11500,61);
            WallWash(W(8,.45f,1),turn * new Vector3(-.1f,1,.46f),new Color(.38f,.67f,1),32,9300,64);

            // A steel sign bridge frames the pedestrian cut. All geometry stays inside the lot.
            var mb = new MeshBuilder();
            void Box(string material, float x, float y, float z, float w, float h, float d)
            {
                var c = W(x,y,z);
                var e = turn * new Vector3(w,h,d) * .5f;
                mb.Box(M(material),Vector3.Min(c-e,c+e),Vector3.Max(c-e,c+e));
            }
            string lit = works ? "LanternW" : "LampCool";
            foreach (int side in new[] {-1,1})
            {
                float x = side*3.3f;
                Box("Metal",x,3.55f,-27,.32f,7.1f,.46f);
                Box("Trim",x,.48f,-27,.54f,.96f,.64f);
                Box(lit,x,3.1f,-27.25f,.075f,3.85f,.055f);
                var post = host.gameObject.AddComponent<BoxCollider>();
                post.center = host.InverseTransformPoint(W(x,3.55f,-27));
                post.size = new Vector3(.44f,7.1f,.44f);
                for (int k=0;k<4;k++)
                    Box("Trim",x,5.1f+k*.47f,-27,.54f,.10f,.67f);
                SpillLight(W(x,3.8f,-28),accent,10,1200);
            }
            Box("Dark",0,6.1f,-27,7.1f,2.15f,.38f);
            Box("Metal",0,7.24f,-27,7.8f,.18f,1.15f);
            Box(lit,0,4.98f,-27,6.3f,.07f,.26f);
            // Leaded glass on both approaches, with a different central sun for each arcade.
            foreach (int face in new[] { -1, 1 })
            for (int pane = -1; pane <= 1; pane++)
            {
                var mid = W(pane*2.04f,6.1f, -27+face*.225f);
                var u = turn * Vector3.right * (-face*.97f);
                var v = Vector3.up * .945f;
                mb.Quad(Glasswork((variant+Mathf.Abs(pane))%5),mid-u-v,mid+u-v,mid+u+v,mid-u+v,
                    Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
            }
            // Use the clear strip between the shop plinth and the pavement for covered stalls.
            var front = turn * Quaternion.Euler(0,180,0);
            var blades = new MeshBuilder();
            var vertical = slots["v"];
            foreach (int side in new[] {-1,1})
            {
                float x = side * (works ? 11 : 14);
                if (works)
                {
                    Kit("MTM_PropCrate_A",W(x,0,-26),yaw,host);
                    Kit("MTM_PropGenerator_A",W(x+side*2,0,-26),yaw,host);
                    continue;
                }
                Box("Dark",x,3.64f,-26,11.8f,.25f,3.4f);
                Box("Trim",x,3.86f,-26,12.2f,.21f,3.65f);
                Box("LanternW",x,3.48f,-27.64f,11.7f,.07f,.09f);
                foreach (int end in new[] {-1,1})
                {
                    float edge = x+end*5.65f;
                    Box("Metal",edge,1.82f,-26,.19f,3.64f,.25f);
                    var leg = host.gameObject.AddComponent<BoxCollider>();
                    leg.center = host.InverseTransformPoint(W(edge,1.82f,-26));
                    leg.size = new Vector3(.22f,3.64f,.22f);
                }
                float blade = x-side*5.65f;
                Box("Dark",blade,5.99f,-26,1.32f,4.12f,.28f);
                SignQuad(blades,W(blade,5.99f,-26.19f),turn,1.22f,3.98f,vertical[(site*5+side+2)%vertical.Count],false);
                for (int k=-4;k<=4;k++)
                {
                    float u = x + k*1.18f;
                    Box("Metal",u,3.33f,-27.33f,.026f,.4f,.026f);
                    Lantern(mb,M((k+site)%3 == 0 ? "LanternW" : "Lantern"),W(u,2.92f,-27.33f),.21f,.6f);
                }
                DynProp("Prop_stall",W(x-side*2.7f,0,-26),front,0);
                DynProp("Prop_vend",W(x+side*3.8f,0,-26),front,0);
                Kit("MTM_PropKiosk_A",W(x+side*.8f,0,-26),yaw+180,host);
                SpillLight(W(x,2.7f,-26.9f),new Color(1,.55f,.27f),8,1360);
            }
            if (blades.VertexCount > 0)
            {
                var renderer = blades.Bake("Exchange blades",host,false).GetComponent<MeshRenderer>();
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_EmissiveColor",Color.white*8);
                renderer.SetPropertyBlock(tint);
            }
            mb.Bake("Exchange marquee",host);
            SpillLight(W(0,4.6f,-26.8f),accent,11,2300);
            hailSpots.Add(W(0,0,-31.5f));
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
