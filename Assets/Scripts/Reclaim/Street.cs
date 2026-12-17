using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NightShift;

namespace Reclaim
{
    /// <summary>
    /// The street, reclaimed: grass bursting from gutters, kerb joints, cracks and the centre seam; shrubs on the
    /// pavements; leaf litter; mirror-black puddles; rubble piles and broken slabs; striped concrete barriers;
    /// abandoned cars left in the kerb lane, dead, dusty and grown over; and more steam from the manholes.
    /// Driving lanes stay clear of anything solid.
    /// </summary>
    public static class Street
    {
        const float P = City.P, Road = City.Road, Walk = City.Walk, Kerb = City.Kerb;
        static Material leaves, con, dark, metal, wood, kerb, red, white, puddle, brick, cloth;

        public static IEnumerator Build(City c, Transform parent, Rng r)
        {
            var root = new GameObject("Reclaimed street").transform; root.SetParent(parent, false);
            leaves = K.M("Leaves"); con = K.M("Wall_concrete"); dark = K.M("Dark"); metal = K.M("Metal"); wood = K.M("Wood"); kerb = K.M("Kerb");
            red = K.M("PaintRed"); white = K.M("PaintWhite"); brick = K.M("Wall_brick"); cloth = K.M("Cloth");
            if (puddle == null)
            {
                puddle = new Material(K.M("Asphalt")) { name = "Puddle" };
                puddle.SetColor("_BaseColor", new Color(.11f, .12f, .125f));
                // v9: was a perfect mirror (.985-1): a distant lamp in it was one sub-pixel glint that blinked with the AA jitter
                puddle.SetFloat("_SmoothnessRemapMin", .84f); puddle.SetFloat("_SmoothnessRemapMax", .9f); puddle.SetFloat("_Smoothness", .9f);
                puddle.SetFloat("_NormalScale", .04f); puddle.SetFloat("_MetallicRemapMax", 0f); puddle.SetFloat("_Metallic", 0f);
            }
            var weeds = new MeshBuilder(); var solid = new MeshBuilder(); var wet = new MeshBuilder();
            var blocked = new HashSet<Vector2Int>();
            for (int line = 0; line < 2; line++)
            {
                bool alongZ = line == 0; int n = alongZ ? c.nx : c.nz, m = alongZ ? c.nz : c.nx;
                for (int i = 0; i <= n; i++)
                {
                    for (int j = 0; j < m; j++)
                    {
                        var a = alongZ ? new Vector3(i * P, 0, j * P) : new Vector3(j * P, 0, i * P);
                        var dir = alongZ ? Vector3.forward : Vector3.right; var side = new Vector3(dir.z, 0, -dir.x);
                        Segment(c, r, a, dir, side, weeds, solid, wet, root, i, j);
                    }
                    // junction cracks
                    K.Flush(weeds, "Weeds", root, false, 120000); K.Flush(solid, "Rubble", root, false, 120000); K.Flush(wet, "Puddles", root, false, 60000);
                }
                yield return null;
            }
            // wrecks in the kerb lane
            Wrecks(c, root, r);
            K.Flush(weeds, "Weeds", root, false); K.Flush(solid, "Rubble", root, false); K.Flush(wet, "Puddles", root, false);
        }

        static void Segment(City c, Rng r, Vector3 a, Vector3 dir, Vector3 side, MeshBuilder weeds, MeshBuilder solid, MeshBuilder wet, Transform root, int i, int j)
        {
            Vector3 W(float s, float o, float h = 0) => a + dir * s + side * o + Vector3.up * h;
            float s0 = Road + .5f, s1 = P - Road - .5f;
            float seed = (a.x * .37f + a.z * .91f) * .01f;
            // grass lines: gutters, kerb joints, building bases, centre seam
            foreach (var (o, h, dens, size) in new[] {
                (-(Road - .3f), 0f, 1f, 1f), (Road - .3f, 0f, 1f, 1f),
                (-(Road + .1f), Kerb, .55f, .8f), (Road + .1f, Kerb, .55f, .8f),
                (-(Road + Walk - .35f), Kerb, .8f, 1.1f), (Road + Walk - .35f, Kerb, .8f, 1.1f),
                (0f, 0f, .4f, .8f) })
            {
                for (float s = s0; s < s1; s += r.Range(.35f, 1.1f))
                {
                    float wild = Mathf.PerlinNoise((a.x + dir.x * s) * .045f + o, (a.z + dir.z * s) * .045f + seed);
                    if (wild < .42f || !r.Chance(dens * (wild - .3f) * 1.6f)) continue;
                    K.Tuft(weeds, leaves, W(s, o + r.Range(-.25f, .25f), h), r.Range(.25f, .75f) * size * (.5f + wild), r);
                }
            }
            // cracks across the asphalt with grass along them
            int cracks = r.Range(0, 4);
            for (int k = 0; k < cracks; k++)
            {
                float s = r.Range(s0, s1), o = r.Range(-Road + 1, Road - 1); float ang = r.Range(-1f, 1f);
                int len = r.Range(4, 14);
                for (int q = 0; q < len; q++) { s += Mathf.Cos(ang) * .45f; o += Mathf.Sin(ang) * .45f; ang += r.Range(-.4f, .4f); if (Mathf.Abs(o) > Road - .3f || s > s1) break; if (r.Chance(.7f)) K.Tuft(weeds, leaves, W(s, o), r.Range(.18f, .45f), r); }
            }
            // shrubs on the pavement
            for (int k = 0; k < 2; k++)
            {
                if (!r.Chance(.55f)) continue;
                float o = (k == 0 ? -1 : 1) * (Road + Walk - r.Range(.6f, 1.2f)); float s = r.Range(s0 + 4, s1 - 4); float sz = r.Range(1f, 2.2f);
                K.Bush(weeds, leaves, W(s, o, Kerb + sz * .38f), sz, r, 11);
                for (int q = 0; q < 6; q++) K.Tuft(weeds, leaves, W(s + r.Range(-1.4f, 1.4f), o + r.Range(-.6f, .6f), Kerb), r.Range(.3f, .7f), r);
            }
            // leaf litter by the gutters
            for (int k = 0; k < 14; k++)
            {
                float o = (r.Chance(.5f) ? -1 : 1) * r.Range(Road - 1.6f, Road - .2f);
                var p = W(r.Range(s0, s1), o, .012f + k * .0004f);
                K.Leaf(weeds, leaves, p, Vector3.up, r.Range(.25f, .55f), r.Chance(.6f) ? 2 : 0, r);
            }
            // puddles in the ruts
            int pools = r.Range(1, 6);
            for (int k = 0; k < pools; k++)
            {
                var ctr = W(r.Range(s0 + 2, s1 - 2), r.Range(-Road + 1.2f, Road - 1.2f), .009f + k * .0003f);
                float rx = r.Range(.6f, 2.3f), rz = rx * r.Range(.35f, .8f); int pts = 12; float rot = r.Range(0f, 6.283f);
                var ring = new Vector3[pts];
                for (int q = 0; q < pts; q++) { float ang = q * Mathf.PI * 2 / pts; float wob = r.Range(.75f, 1.15f); var v = new Vector3(Mathf.Cos(ang) * rx * wob, 0, Mathf.Sin(ang) * rz * wob); ring[q] = ctr + Quaternion.Euler(0, rot * Mathf.Rad2Deg, 0) * v; }
                for (int q = 0; q < pts; q++)
                {
                    var b = ring[q]; var cc = ring[(q + 1) % pts];
                    if (Vector3.Cross(cc - ctr, b - ctr).y < 0) (b, cc) = (cc, b);
                    wet.Quad(puddle, ctr, b, cc, ctr, new Vector2(ctr.x, ctr.z), new Vector2(b.x, b.z), new Vector2(cc.x, cc.z), new Vector2(ctr.x, ctr.z));
                }
            }
            // rubble against the kerb or on the pavement
            int piles = r.Chance(.6f) ? r.Range(1, 3) : 0;
            for (int k = 0; k < piles; k++)
            {
                bool walk = r.Chance(.4f); float sgn = r.Chance(.5f) ? -1 : 1;
                float o = sgn * (walk ? Road + r.Range(.8f, Walk - .6f) : Road - r.Range(.4f, 1.1f));
                var ctr = W(r.Range(s0 + 3, s1 - 3), o, walk ? Kerb : 0);
                if (City.I && City.I.InDepotDrive(ctr, 2.5f)) continue;
                Rubble(solid, weeds, ctr, r.Range(.8f, 2f), r);
            }
            // a run of striped barriers on the pavement edge
            if (r.Chance(.22f))
            {
                float sgn = r.Chance(.5f) ? -1 : 1; float s = r.Range(s0 + 9, s1 - 16); int cnt = r.Range(2, 5);
                for (int k = 0; k < cnt; k++)
                {
                    var p = W(s + k * 2.55f + r.Range(-.1f, .1f), sgn * (Road + .75f), Kerb);
                    if (City.I && City.I.InDepotDrive(p, 1.5f)) continue;
                    Barrier(solid, root, p, Quaternion.LookRotation(dir) * Quaternion.Euler(0, r.Range(-6f, 6f), 0), r);
                }
            }
            // steam from a manhole
            if (r.Chance(.12f)) Steam.Spawn(W(r.Range(s0 + 6, s1 - 6), r.Range(-1.5f, 1.5f), .05f), root);
        }

        static void Rubble(MeshBuilder mb, MeshBuilder weeds, Vector3 c, float size, Rng r)
        {
            int n = Mathf.RoundToInt(size * 14);
            var mats = new[] { con, con, con, dark, kerb, brick, metal, wood };
            for (int k = 0; k < n; k++)
            {
                var o = new Vector3(r.Range(-1f, 1f), 0, r.Range(-1f, 1f)) * size * .6f; float hgt = (1 - o.magnitude / size) * size * .35f;
                var s = new Vector3(r.Range(.08f, .5f), r.Range(.05f, .3f), r.Range(.08f, .55f)) * (k < 3 ? 2.2f : 1);
                K.OBox(mb, mats[r.Range(0, mats.Length)], c + o + Vector3.up * Mathf.Max(s.y * .4f, hgt * r.Range(.2f, 1f)), Quaternion.Euler(r.Range(-35f, 35f), r.Range(0f, 360f), r.Range(-35f, 35f)), s);
            }
            if (r.Chance(.5f)) { var dir = Quaternion.Euler(0, r.Range(0f, 360f), 0) * Vector3.forward; mb.Tube(metal, new[] { c, c + dir * r.Range(.6f, 1.6f) + Vector3.up * r.Range(.3f, 1f) }, .02f, 4); }
            for (int k = 0; k < 5; k++) K.Tuft(weeds, leaves, c + new Vector3(r.Range(-1f, 1f), 0, r.Range(-1f, 1f)) * size * .7f, r.Range(.3f, .6f), r);
        }

        static void Barrier(MeshBuilder mb, Transform root, Vector3 p, Quaternion q, Rng r)
        {
            const float L = 2.4f;
            K.OBox(mb, con, p + q * new Vector3(0, .14f, 0), q, new Vector3(.62f, .28f, L));
            K.OBox(mb, con, p + q * new Vector3(0, .43f, 0), q, new Vector3(.42f, .3f, L));
            K.OBox(mb, con, p + q * new Vector3(0, .72f, 0), q, new Vector3(.24f, .28f, L));
            // diagonal red/white bands on both faces
            for (int sgn = -1; sgn <= 1; sgn += 2)
                for (int k = 0; k < 4; k++)
                {
                    var mat = k % 2 == 0 ? red : white; float z0 = -L / 2 + k * L / 4, z1 = z0 + L / 4;
                    Vector3 V(float z, float y) => p + q * new Vector3(sgn * .216f, y, z);
                    if (sgn > 0) mb.Quad(mat, V(z1, .6f), V(z0, .6f), V(z0, .84f), V(z1, .84f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    else mb.Quad(mat, V(z0, .6f), V(z1, .6f), V(z1, .84f), V(z0, .84f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
            var go = new GameObject("Barrier"); go.layer = 10; go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(p, q);
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, .43f, 0); bc.size = new Vector3(.62f, .86f, L);
        }

        static void Wrecks(City c, Transform root, Rng r)
        {
            Nsm kit = null; var bodies = new List<string>();
            try { kit = Nsm.Get("traffic"); foreach (var n in kit.RootNames()) if (n.StartsWith("Veh")) bodies.Add(n); if (bodies.Count == 0) return;  }
            catch (System.Exception e) { Debug.LogWarning("[Reclaim] no traffic kit: " + e.Message); return; }
            var weeds = new MeshBuilder(); var mpb = new MaterialPropertyBlock(); int count = 0;
            foreach (var (pos, fwd) in c.parkSpots)
            {
                if (!r.Chance(.3f)) continue;
                GameObject car;
                try { car = kit.Spawn(bodies[r.Range(0, bodies.Count)], root); } catch { continue; }
                if (car == null) continue;
                car.name = "Abandoned car"; count++;
                car.transform.SetPositionAndRotation(pos - Vector3.up * .06f, Quaternion.LookRotation(fwd) * Quaternion.Euler(r.Range(-1.5f, 1.5f), r.Range(-14f, 14f), r.Range(-2.5f, 2.5f)));
                var dust = Color.Lerp(new Color(.09f, .085f, .075f), new Color(.2f, .19f, .16f), r.Value);
                Bounds b = default; bool first = true;
                foreach (var rr in car.GetComponentsInChildren<Renderer>())
                {
                    if (first) { b = rr.bounds; first = false; } else b.Encapsulate(rr.bounds);
                    for (int s = 0; s < rr.sharedMaterials.Length; s++)
                    {
                        rr.GetPropertyBlock(mpb, s);
                        var nm = rr.sharedMaterials[s] ? rr.sharedMaterials[s].name.ToLower() : "";
                        if (!nm.Contains("glass") && !nm.Contains("tyre") && !nm.Contains("rubber")) mpb.SetVector(Mats.BaseColor, (Vector4)dust + new Vector4(0, 0, 0, 1));
                        mpb.SetVector(Mats.EmissiveColor, Vector4.zero);
                        rr.SetPropertyBlock(mpb, s); mpb.Clear();
                    }
                    foreach (var l in rr.GetComponentsInChildren<Light>()) l.enabled = false;
                }
                foreach (var l in car.GetComponentsInChildren<Light>(true)) l.enabled = false;
                foreach (var ps in car.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
                if (!first)
                {
                    var col = new GameObject("Wreck"); col.layer = 10; col.transform.SetParent(root, false);
                    var bc = col.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size * .92f;
                    // weeds around the wheels, leaves on the roof, a vine over the bonnet
                    for (int k = 0; k < 14; k++) K.Tuft(weeds, leaves, new Vector3(b.center.x + r.Range(-b.extents.x - .3f, b.extents.x + .3f), 0, b.center.z + r.Range(-b.extents.z - .3f, b.extents.z + .3f)), r.Range(.3f, .8f), r);
                    for (int k = 0; k < 10; k++) K.Leaf(weeds, leaves, new Vector3(b.center.x + r.Range(-b.extents.x, b.extents.x) * .6f, b.max.y + .01f, b.center.z + r.Range(-b.extents.z, b.extents.z) * .6f), Vector3.up, r.Range(.2f, .4f), 2, r);
                }
            }
            K.Flush(weeds, "WreckWeeds", root, false);
            Debug.Log("[Reclaim] abandoned cars: " + count);
        }
    }
}
