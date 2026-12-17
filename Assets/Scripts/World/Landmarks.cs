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
            var bb = KitBounds(go); go.transform.position += Vector3.up * (at.y - bb.min.y);   // stand it on the ground whatever the pivot
            return go;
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
