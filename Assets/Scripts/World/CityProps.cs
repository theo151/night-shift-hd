using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Street detail: traffic signals at every junction (cycling), storm drains along the gutters, manhole covers,
    /// dumpsters, newspaper boxes, hydrants, bollards, utility boxes and drainpipes â€” the clutter that makes a street read as used.
    /// </summary>
    public partial class City
    {
        readonly List<Signals> signals = new();

        void BuildStreetDetail()
        {
            var mb = new MeshBuilder();
            for(int axis=0;axis<2;axis++)for(int i=0;i<=(axis==0?nx:nz);i++)for(int j=0;j<(axis==0?nz:nx);j++){
                StreetDetail(mb,axis==0?new Vector3(i*P,0,j*P):new Vector3(j*P,0,i*P),axis==0?Vector3.forward:Vector3.right,axis==0?i:j,axis==0?j:i);
                var go=mb.Bake("StreetDetail",root);go.layer=10;mb.Clear();
            }
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) Junction(new Vector3(i * P, 0, j * P), i, j);
        }

        static bool NearLamp(float s, int i, int j)
        {
            for (float l = Road + 10; l < P - Road - 6; l += 26) if (Mathf.Abs(s - l) < 2.2f) return true;
            return false;
        }

        void StreetDetail(MeshBuilder mb, Vector3 a, Vector3 dir, int i, int j)
        {
            var side = new Vector3(dir.z, 0, -dir.x); var metal = M("Metal"); var dark = M("Dark");
            float s0 = Road + 5, s1 = P - Road - 5;
            for (int k = -1; k <= 1; k += 2)
            {
                // storm drains: a cast grate in the gutter with a dark throat in the kerb face
                for (float s = s0 + r.Range(0f, 6f); s < s1; s += r.Range(11f, 17f))
                {
                    var c = a + dir * s + side * k * (Road - .28f);
                    var e1 = dir * .45f; var e2 = side * .22f;
                    Box(mb, metal, c - Abs3(e1) - Abs3(e2) + Vector3.up * .006f, c + Abs3(e1) + Abs3(e2) + Vector3.up * .03f);
                    for (int q = -3; q <= 3; q++) { var b = c + dir * (q * .11f); Box(mb, dark, b - Abs3(dir * .025f) - Abs3(side * .17f) + Vector3.up * .031f, b + Abs3(dir * .025f) + Abs3(side * .17f) + Vector3.up * .034f); }
                    var t = a + dir * s + side * k * (Road + .005f);
                    Box(mb, dark, t - Abs3(dir * .5f) + Vector3.up * .03f, t + Abs3(dir * .5f) + Abs3(side * .02f) + Vector3.up * .11f);
                }
                // kerb-line furniture, clear of the lamp posts
                for (float s = s0 + 2; s < s1 - 2; s += r.Range(5f, 9f))
                {
                    if (NearLamp(s, i, j) || Mathf.Abs(s-28)<2 || Mathf.Abs(s-54)<2) continue;
                    var p = a + dir * s + side * k * (Road + .75f) + Vector3.up * Kerb;
                    if(!Reserve(p,.92f)) continue;
                    var face = Quaternion.LookRotation(side * k, Vector3.up);   // faces the pavement
                    float roll = r.Value;
                    if (roll < .12f) NewsBox(mb, p, face);
                    else if (roll < .2f) Hydrant(mb, p);
                    else if (roll < .34f) Bollards(mb, p, dir);
                    else if (roll < .42f) UtilityBox(mb, p, face);
                    else if (roll < .47f) { NewsBox(mb, p - dir * .3f, face); NewsBox(mb, p + dir * .3f, face); }
                }
                // dumpsters against the building line, now and then, with bags beside
                for (float s = s0 + 6; s < s1 - 6; s += r.Range(18f, 34f))
                {
                    if (!r.Chance(.55f)) continue;
                    var p = a + dir * s + side * k * (Road + Walk - .75f) + Vector3.up * Kerb;
                    if(Reserve(p,1.5f) && i%3==0 && j%2==0) Dumpster(mb, p, dir, side * k);
                }
            }
            // manhole covers in the lanes, some venting steam
            for (int q = 0; q < 2; q++)
            {
                var c = a + dir * r.Range(s0 + 4, s1 - 4) + side * r.Range(-2.6f, 2.6f);
                Cyl(mb, metal, c + Vector3.up * .004f, .36f, .02f, 18);
                for (int g = -2; g <= 2; g++) Box(mb, dark, c + new Vector3(-.28f, .025f, g * .1f - .015f), c + new Vector3(.28f, .028f, g * .1f + .015f));
                if (r.Chance(.22f)) Steam.Spawn(c, root);
            }
        }

        static Vector3 Abs3(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        void NewsBox(MeshBuilder mb, Vector3 p, Quaternion face)
        {
            var paint = M(r.Pick("PaintBlue", "PaintRed", "PaintGreen", "PaintYellow"));
            void B(Material m, Vector3 lo, Vector3 hi) { var a = p + face * lo; var b = p + face * hi; Box(mb, m, a, b); }
            B(M("Metal"), new Vector3(-.03f, 0, -.03f), new Vector3(.03f, .42f, .03f));
            B(M("Metal"),new(-.135f,0,-.125f),new(.135f,.061f,.125f));
            B(M("Fascia"),new(-.252f,1.02f,-.24f),new(.252f,1.094f,.264f));
            B(M("Fascia"),new(-.218f,.47f,-.228f),new(.218f,.974f,-.217f));
            for(int j=0;j<5;j++)B(M("Frame"),new(-.168f,.54f+.035f*j,-.235f),new(.168f,.556f+.035f*j,-.227f));
            B(M("Beacon"),new(-.166f,.91f,-.232f),new(-.098f,.918f,-.227f));
            B(paint, new Vector3(-.24f, .42f, -.22f), new Vector3(.24f, 1.06f, .22f));
            B(M(r.Pick("WinLit", "WinLitWarm", "WinDim")), new Vector3(-.18f, .66f, .2f), new Vector3(.18f, .96f, .225f));
            B(M("Metal"), new Vector3(-.2f, .6f, .2f), new Vector3(.2f, .63f, .24f));
            B(paint, new Vector3(-.26f, 1.06f, -.24f), new Vector3(.26f, 1.1f, .24f));
        }
        void Hydrant(MeshBuilder mb, Vector3 p)
        {
            var red = M("PaintRed");
            Cyl(mb, red, p, .12f, .62f, 10); Cyl(mb, red, p + Vector3.up * .62f, .09f, .1f, 10);
            Box(mb, red, p + new Vector3(-.2f, .38f, -.05f), p + new Vector3(.2f, .48f, .05f));
            Box(mb, M("Metal"), p + new Vector3(-.15f, -.0f, -.15f), p + new Vector3(.15f, .05f, .15f));
        }
        void Bollards(MeshBuilder mb, Vector3 p, Vector3 dir)
        {
            for (int q = -1; q <= 1; q++) { var c = p + dir * (q * 1.2f); Cyl(mb, M("Metal"), c, .07f, .85f, 8); Box(mb, M("PaintYellow"), c + new Vector3(-.075f, .7f, -.075f), c + new Vector3(.075f, .76f, .075f)); }
        }
        void UtilityBox(MeshBuilder mb, Vector3 p, Quaternion face)
        {
            void B(Material m, Vector3 lo, Vector3 hi) { var a = p + face * lo; var b = p + face * hi; Box(mb, m, a, b); }
            B(M("Wall_metal"), new Vector3(-.45f, 0, -.25f), new Vector3(.45f, 1.3f, .25f));
            B(M("Metal"), new Vector3(-.47f, 1.3f, -.27f), new Vector3(.47f, 1.36f, .27f));
            B(M("Dark"), new Vector3(-.4f, .1f, .25f), new Vector3(-.02f, 1.2f, .26f)); B(M("Dark"), new Vector3(.02f, .1f, .25f), new Vector3(.4f, 1.2f, .26f));
            if (r.Chance(.5f)) B(M(r.Pick("SigGreen", "SigAmber")), new Vector3(.3f, 1.12f, .26f), new Vector3(.34f, 1.16f, .27f));
            // stickers and posters on it would be decals; a fly-posted sheet reads well enough
            if (r.Chance(.6f)) B(M(r.Pick("PaintWhite", "PaintYellow")), new Vector3(-.3f, .5f, .262f), new Vector3(.05f, .95f, .266f));
        }
        void Dumpster(MeshBuilder mb, Vector3 p, Vector3 dir, Vector3 outward)
        {
            var paint = M(r.Pick("PaintGreen", "PaintBlue", "PaintGreen", "Wall_metal"));
            var rot = Quaternion.LookRotation(outward, Vector3.up) * Quaternion.Euler(0, r.Range(-8f, 8f), 0);
            void B(Material m, Vector3 lo, Vector3 hi) { var a = p + rot * lo; var b = p + rot * hi; Box(mb, m, a, b); }
            B(paint, new Vector3(-.95f, .18f, -.55f), new Vector3(.95f, 1.25f, .55f));
            B(M("Metal"), new Vector3(-.97f, 1.25f, -.6f), new Vector3(.97f, 1.33f, .1f));                 // lid, half open
            B(M("Metal"), new Vector3(-.97f, 1.33f, .05f), new Vector3(.97f, 1.6f, .12f));
            B(M("Metal"), new Vector3(-1.0f, .5f, .55f), new Vector3(1.0f, .6f, .62f));                     // lifting rail
            for (int w = 0; w < 4; w++) { var c = new Vector3(w < 2 ? -.8f : .8f, .09f, w % 2 == 0 ? -.4f : .4f); B(M("Dark"), c - Vector3.one * .08f, c + Vector3.one * .08f); }
            for (int q = 0; q < r.Range(1, 4); q++) { var c = new Vector3(r.Range(-1.3f, 1.3f), .22f, .85f + r.Range(0f, .3f)); B(M("Dark"), c - new Vector3(.22f, .22f, .2f), c + new Vector3(.22f, .2f, .2f)); }   // rubbish bags
        }

        /// <summary>Signals on all four corners: mast arm over the lanes, three-lamp heads facing traffic, a walk signal.</summary>
        void Junction(Vector3 n, int i, int j)
        {
            if (Th.key == "spire" && i >= nx / 2 && i <= nx / 2 + 1 && j >= nz / 2 && j <= nz / 2 + 1) return;
            var poleMb = new MeshBuilder(); var red = new MeshBuilder(); var amb = new MeshBuilder(); var grn = new MeshBuilder();
            var sig = new GameObject("Signals"); sig.transform.SetParent(root, false); sig.transform.position = n;
            var dirs = new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            for (int q = 0; q < 4; q++)
            {
                var d = dirs[q]; var right = new Vector3(d.z, 0, -d.x);
                // the corner where traffic arriving along -d (heading +d) meets its far-right kerb
                var corner = n + (d + right) * Road;
                var basep = corner + d * 5.25f + right * 2.45f + Vector3.up * Kerb;
                Cyl(poleMb, M("Metal"), basep, .12f, 6.2f, 10);
                var armEnd = basep + Vector3.up * 5.9f - right * 7.5f;
                poleMb.Tube(M("Metal"), new[] { basep + Vector3.up * 5.9f, armEnd }, .07f, 6);
                // heads face oncoming traffic (looking along -d)
                foreach (var hp in new[] { armEnd + right * .4f, basep + Vector3.up * 3.2f - right * .25f })
                {
                    var face = Quaternion.LookRotation(-d, Vector3.up);
                    void B(MeshBuilder m, Material mat, Vector3 lo, Vector3 hi) { var a = hp + face * lo; var b = hp + face * hi; Box(m, mat, a, b); }
                    B(poleMb, M("Fascia"), new Vector3(-.2f, -1.0f, -.15f), new Vector3(.2f, .1f, .15f));
                    B(poleMb, M("SigOff"), new Vector3(-.13f, -.86f, .15f), new Vector3(.13f, -.06f, .17f));
                    bool axisA = q % 2 == 0;
                    B(axisA ? red : grn, M("SigRed"), new Vector3(-.1f, -.28f, .16f), new Vector3(.1f, -.08f, .18f));
                    B(amb, M("SigAmber"), new Vector3(-.1f, -.56f, .16f), new Vector3(.1f, -.36f, .18f));
                    B(axisA ? grn : red, M("SigGreen"), new Vector3(-.1f, -.84f, .16f), new Vector3(.1f, -.64f, .18f));
                    for (int v = 0; v < 3; v++) B(poleMb, M("Fascia"), new Vector3(-.13f, -.08f - v * .28f, .15f), new Vector3(.13f, -.04f - v * .28f, .28f));   // visors
                }
                var col = new GameObject("SignalPole"); col.layer = 10; col.transform.SetParent(root, false); col.transform.position = basep + Vector3.up * 3.1f;
                var cc = col.AddComponent<CapsuleCollider>(); cc.height = 6.2f; cc.radius = .14f;
            }
            var pg = poleMb.Bake("Poles", sig.transform); pg.layer = 10;
            var s = sig.AddComponent<Signals>();
            s.a = red.Bake("PhaseA", sig.transform, false); s.amber = amb.Bake("Amber", sig.transform, false); s.b = grn.Bake("PhaseB", sig.transform, false);
            s.offset = (i * 7 + j * 3) % 11; signals.Add(s);
        }
    }

    /// <summary>Two-phase signal cycle: one axis red while the other runs green, an amber step between.</summary>
    public class Signals : MonoBehaviour
    {
        public GameObject a, b, amber; public float offset;
        // "a" holds axis-A reds and axis-B greens; "b" the opposite. Showing a = axis A stopped, axis B moving.
        void Update()
        {
            // the Dark Hours: Halcyon is asleep and every signal in the city blinks amber
            if (DarkHours.Blinking)
            {
                if (a.activeSelf) a.SetActive(false); if (b.activeSelf) b.SetActive(false);
                bool on = Mathf.Repeat(Time.time + offset * .013f, 1.2f) < .6f; if (amber.activeSelf != on) amber.SetActive(on);
                return;
            }
            float t = Mathf.Repeat(Time.time + offset, 26f);
            bool phaseA = t < 12f, amberOn = (t > 10.5f && t < 13f) || t > 23.5f;
            if (a.activeSelf != phaseA) a.SetActive(phaseA);
            if (b.activeSelf == phaseA) b.SetActive(!phaseA);
            if (amber.activeSelf != amberOn) amber.SetActive(amberOn);
        }
    }
}

namespace NightShift
{
    public partial class City
    {
        /// <summary>Jumps: steel kicker ramps left in the lanes by road crews (and by people who like jumping cabs), chevrons lit.</summary>
        void BuildRamps()
        {
            int n = Th.key == "spire" ? 4 : 12;
            for (int k = 0; k < n; k++)
            {
                bool alongZ = r.Chance(.5f); int i = alongZ ? r.Range(1, nx) : r.Range(0, nx), j = alongZ ? r.Range(0, nz) : r.Range(1, nz);
                // Keep the departure avenue and rail approaches clear.
                if(alongZ ? i==1||i==2||i==7 : j==3||j==6) continue;
                var dir = alongZ ? Vector3.forward : Vector3.right; if (r.Chance(.5f)) dir = -dir;
                var side = new Vector3(dir.z, 0, -dir.x);
                var node = new Vector3(i * P, 0, j * P); float s = r.Range(Road + 16, P - Road - 22);
                var start = node + (alongZ ? Vector3.forward : Vector3.right) * s + side * (r.Chance(.5f) ? 2.6f : -2.6f);
                Ramp(start, dir, r.Range(5.5f, 8f), r.Range(1.1f, 1.8f), 3.4f);
            }
        }
        void Ramp(Vector3 p, Vector3 dir, float len, float h, float w)
        {
            var side = new Vector3(dir.z, 0, -dir.x) * (w / 2);
            var a0 = p - side; var a1 = p + side; var b0 = a0 + dir * len + Vector3.up * h; var b1 = a1 + dir * len + Vector3.up * h; var c0 = a0 + dir * len; var c1 = a1 + dir * len;
            var mb = new MeshBuilder(); var deck = M("Wall_metal"); var frame = M("Metal");
            void Q(Material m, Vector3 q0, Vector3 q1, Vector3 q2, Vector3 q3) { mb.QuadW(m, q0, q1, q2, q3); mb.QuadW(m, q1, q0, q3, q2); }
            Q(deck, a0, a1, b1, b0); Q(frame, c0, c1, b1, b0); Q(frame, a0, c0, b0, b0); Q(frame, a1, c1, b1, b1);
            // chevrons up the slope and amber marker lamps on the lip
            var up = (b0 - a0).normalized; var nrm = Vector3.Cross(dir, side.normalized).normalized; if (nrm.y < 0) nrm = -nrm;
            for (int q = 1; q < 5; q++)
            {
                var c = Vector3.Lerp(p, p + dir * len + Vector3.up * h, q / 5f) + nrm * .01f;
                foreach (int sg in new[] { -1, 1 }) { var e = c + side * .8f * sg; Strip(mb, M("PaintYellow"), c - up * .25f, e + up * .25f, .22f); }
            }
            for (int q = -2; q <= 2; q++) { var l = (b0 + b1) / 2 + side * (q * .4f) + Vector3.up * .06f; Box(mb, M("SigAmber"), l - Vector3.one * .07f, l + Vector3.one * .07f); }
            var go = mb.Bake("Ramp", root); go.layer = 10;
            var collision = new GameObject("Ramp collision"); collision.layer=go.layer;
            collision.transform.SetParent(go.transform,false);
            var mc = collision.AddComponent<MeshCollider>(); var cm = new Mesh(); cm.vertices = new[] { a0, a1, b0, b1, c0, c1 }; cm.triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 2, 5, 3, 2, 0, 1, 4, 1, 5, 4, 0, 4, 2, 1, 3, 5 };
            mc.sharedMesh = cm; mc.convex = true;
        }
    }
}
