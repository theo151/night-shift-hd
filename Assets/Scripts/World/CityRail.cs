using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The elevated line: a concrete viaduct on portal frames over one avenue each way, lit parapets, catenary masts,
    /// and trains with lit carriages sliding over the traffic. Layers the street: cars below, trains above, flyers higher.
    /// </summary>
    public partial class City
    {
        public readonly List<Train> trains = new();
        const float RailY = 12f;

        void BuildRail()
        {
            if (Th.key == "spire") return;
            // one line along z and one along x, on streets away from the edges
            int lx = Mathf.Clamp(nx / 2 + (r.Chance(.5f) ? 1 : -1), 1, nx - 1), lz = Mathf.Clamp(nz / 2 - 1, 1, nz - 1);
            Viaduct(new Vector3(lx * P, 0, -140), new Vector3(lx * P, 0, SizeZ + 140), Vector3.forward);
            Viaduct(new Vector3(-140, 0, lz * P), new Vector3(SizeX + 140, 0, lz * P), Vector3.right, true);
        }

        void Viaduct(Vector3 a, Vector3 b, Vector3 dir, bool crossing = false)
        {
            var mb = new MeshBuilder(); var side = new Vector3(dir.z, 0, -dir.x);
            var con = M("Wall_concrete"); var trim = M("Trim"); var metal = M("Metal");
            float len = Vector3.Distance(a, b); float y = RailY + (crossing ? 6.5f : 0);   // the cross line rides over the other
            const float half = 4.6f;
            // deck: a box girder with a dark underside, parapets, sleepers and two rails
            Box(mb, con, a + side * -half + Vector3.up * (y - 1.6f), b + side * half + Vector3.up * y);
            Box(mb, trim, a + side * -half + Vector3.up * y, a + side * (-half + .3f) + Vector3.up * (y + 1.2f) + dir * len);
            Box(mb, trim, a + side * (half - .3f) + Vector3.up * y, a + side * half + Vector3.up * (y + 1.2f) + dir * len);
            foreach (float o in new[] { -2.1f, 2.1f })
                foreach (float rr in new[] { -.72f, .72f })
                    Box(mb, metal, a + side * (o + rr - .04f) + Vector3.up * y, a + side * (o + rr + .04f) + Vector3.up * (y + .18f) + dir * len);
            // lit strips under the parapet copings: two lines of light running across the city
            var strip = M(crossing ? "LampCool" : "Lantern");
            foreach (float o in new[] { -half - .02f, half - .02f }) Box(mb, strip, a + side * o + Vector3.up * (y - .35f), a + side * (o + .04f) + Vector3.up * (y - .27f) + dir * len);
            // portal frames on the kerbs every ~26 m, avoiding the junctions and the lamp posts
            float along0 = Vector3.Dot(a, dir); int pi = 0;
            for (int j = -2; j < Mathf.Max(nx, nz) + 3; j++) foreach (float off in new[] { 28f, 54f })
            {
                float s = j * P + off - along0; if (s < 2 || s > len - 2) continue;
                var p = a + dir * s; pi++;
                foreach (float o in new[] { -(Road + .5f), Road + .5f })
                {
                    var c = p + side * o; Box(mb, con, c - side * .45f - dir * .55f, c + side * .45f + dir * .55f + Vector3.up * (y - 1.6f));
                    var go = new GameObject("Pier"); go.layer = 10; go.transform.SetParent(root, false); go.transform.position = c + Vector3.up * (y / 2);
                    var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(1.2f, y, 1.2f);
                }
                Box(mb, con, p + side * -(Road + 1f) + Vector3.up * (y - 2.6f) - dir * .6f, p + side * (Road + 1f) + Vector3.up * (y - 1.6f) + dir * .6f);   // cross beam
                // catenary mast with an arm over both tracks
                var mp = p + side * (half - .5f) + Vector3.up * y;
                mb.Tube(metal, new[] { mp, mp + Vector3.up * 5.6f }, .09f, 5);
                mb.Tube(metal, new[] { mp + Vector3.up * 5.2f, mp + Vector3.up * 5.2f - side * 8.2f }, .05f, 4);
                // pier lights washing the columns: warm pools under the line
                if (pi % 2 == 0 && InBounds(p)) WallWash(p + Vector3.up * (y - 2.8f), Vector3.down, new Color(1f, .6f, .32f), 16, 6000, 130);
            }
            // overhead wire
            foreach (float o in new[] { -2.1f, 2.1f }) Box(mb, M("Cable"), a + side * (o - .01f) + Vector3.up * (y + 5.15f), a + side * (o + .01f) + Vector3.up * (y + 5.17f) + dir * len);
            var deck = mb.Bake("Viaduct", root); deck.layer = 10;
            var col = new GameObject("ViaductDeck"); col.layer = 10; col.transform.SetParent(root, false); col.transform.position = (a + b) / 2 + Vector3.up * (y - .6f);
            col.transform.rotation = Quaternion.LookRotation(dir); var dbc = col.AddComponent<BoxCollider>(); dbc.size = new Vector3(half * 2, 2.4f, len);
            // trains, one per track, opposite directions
            for (int k = 0; k < 2; k++)
            {
                var t = Train.Create(this, a + side * (k == 0 ? -2.1f : 2.1f) + Vector3.up * (y + .2f), dir * (k == 0 ? 1 : -1), len, r.Range(0f, len), crossing);
                trains.Add(t);
            }
        }
    }

    /// <summary>A six-car train with lit windows, gliding along a viaduct and wrapping around beyond the city.</summary>
    public class Train : MonoBehaviour
    {
        Vector3 start, dir; float len, s, speed;
        public static Train Create(City c, Vector3 lineStart, Vector3 dir, float len, float s0, bool alt)
        {
            var go = new GameObject("Train"); go.layer = 9; go.transform.SetParent(c.transform, false);
            var t = go.AddComponent<Train>(); t.dir = dir; t.len = len; t.s = s0; t.speed = 17;
            t.start = dir.x + dir.z > 0 ? lineStart : lineStart - dir * len;
            var mb = new MeshBuilder();
            var body = Mats.City("TrainBody"); var win = Mats.City("WinLitCool"); var winW = Mats.City("WinLitWarm"); var dark = Mats.City("Dark"); var band = Mats.City(alt ? "LampCool" : "Lantern");
            const float car = 18f, gap = .6f, w = 1.45f, h = 3.4f;
            for (int k = 0; k < 6; k++)
            {
                float z0 = -k * (car + gap), z1 = z0 - car;
                mb.Box(body, new Vector3(-w, .5f, z1), new Vector3(w, h, z0));
                mb.Box(dark, new Vector3(-w * .98f, .2f, z1 + .5f), new Vector3(w * .98f, .5f, z0 - .5f));
                // window band both sides: lit carriages, a few dimmer, pillars between
                for (float u = z1 + 1.2f; u < z0 - 1.2f; u += 2.2f)
                {
                    var m = (int)(u * 7.3f) % 5 == 0 ? winW : win;
                    mb.Box(m, new Vector3(-w - .02f, 1.5f, u), new Vector3(-w, 2.6f, u + 1.7f));
                    mb.Box(m, new Vector3(w, 1.5f, u), new Vector3(w + .02f, 2.6f, u + 1.7f));
                }
                mb.Box(band, new Vector3(-w - .03f, 1.2f, z1 + .3f), new Vector3(-w, 1.28f, z0 - .3f));
                mb.Box(band, new Vector3(w, 1.2f, z1 + .3f), new Vector3(w + .03f, 1.28f, z0 - .3f));
                mb.Box(dark, new Vector3(-.4f, h, z1 + 6), new Vector3(.4f, h + .5f, z1 + 8));   // pantograph base
            }
            mb.Box(Mats.City("LampCool"), new Vector3(-.9f, 1.2f, .02f), new Vector3(.9f, 1.5f, .06f));   // headlights
            mb.Box(Mats.City("Aircraft"), new Vector3(-.9f, 1.2f, -6 * (car + gap) + gap - .06f), new Vector3(.9f, 1.4f, -6 * (car + gap) + gap - .02f));
            var g = mb.Bake("Cars", go.transform, false);
            for (int k = 0; k < 2; k++)
            {
                var lg = new GameObject("TrainLight"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0, 2.2f, -20 - k * 56);
                var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); l.type = LightType.Point; l.color = new Color(.75f, .85f, 1f); l.lightUnit = LightUnit.Lumen; l.intensity = 6000; l.range = 22; l.shadows = LightShadows.None;
                var hd = lg.GetComponent<HDAdditionalLightData>(); hd.fadeDistance = 300; hd.volumetricDimmer = 0;
            }
            t.Place(); return t;
        }
        void Place() { transform.SetPositionAndRotation(start + dir * Mathf.Repeat(s, len), Quaternion.LookRotation(dir)); }
        void Update() { s += speed * Time.deltaTime; Place(); }
    }
}
