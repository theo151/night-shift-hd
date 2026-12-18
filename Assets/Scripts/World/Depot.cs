using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// Moss &amp; Daughters Dispatch, the depot every shift starts from: a converted tram shed on the block west of the
    /// opening lane.
    ///  · Outside: a painted-concrete plinth, smooth concrete, then teal corrugated cladding up to a cornice; pilasters
    ///    every five metres; a half-raised ribbed roller door spilling light; an awning over the office door; a lit sign.
    ///  · The office: dusty concrete floor, painted factory walls, a suspended ceiling with troffers, the dispatch counter
    ///    (queue, live map and CCTV screens, a desk lamp, the radio), the big TONIGHT board, lockers and a bench, a
    ///    vending machine and a coffee corner, posters and a notes board, pipes along the ceiling.
    ///  · The workshop: double height under steel trusses and a skylight, a second cab up on the lift under a work lamp,
    ///    tool chests, tyres, scanned consoles, a generator and electrical boxes.
    ///  · The yard: wet asphalt with oil stains and puddles, painted bays, scanned concrete barriers, barrels and bin
    ///    bags, sodium lamps and a gate onto the street.
    /// Grime, streak and stain decals break every surface up so no texture reads as a repeat. The people (Vell the
    /// dispatcher, Moss, drivers on their break) are placed by <see cref="Run"/> once the people library is loaded.
    /// </summary>
    public partial class City
    {
        public static readonly Vector2Int DepotBlock = new(0, 1);
        public Vector3 DepotCabSpot { get; private set; }
        public Vector3 DepotCabFacing { get; private set; } = Vector3.right;
        public Vector3 DepotSpawn { get; private set; }
        public float DepotSpawnYaw { get; private set; }
        public Transform DepotRoot { get; private set; }
        public Interactable DepotBoard { get; private set; }
        /// <summary>Where the depot's people stand: name → (position, facing yaw).</summary>
        public readonly Dictionary<string, (Vector3 pos, float yaw)> DepotMarks = new();
        /// <summary>The driveway from the yard gate across the pavement to the kerb (kept clear of street furniture).</summary>
        public Rect DepotDrive { get; private set; }
        float depotGate0, depotGate1;
        public const float LiftArmTop = 1.55f;   // the lift's pads, above the workshop floor

        /// <summary>Fixes where the cab stands and where the gate opens. Runs before the street furniture is placed.</summary>
        void DepotLayout()
        {
            int i = DepotBlock.x, j = DepotBlock.y;
            float x1 = (i + 1) * P - Road - Walk, z0 = j * P + Road + Walk; float g = Kerb + .01f;
            const float bayW = 3.4f, bayL = 6.4f;
            // bay 3: nose to the gate, nothing between it and the street
            DepotCabSpot = new Vector3(x1 - 4 - bayL * .5f, g + .02f, z0 + 4 + 2 * bayW + bayW * .5f); DepotCabFacing = Vector3.right;
            depotGate0 = DepotCabSpot.z - 6.5f; depotGate1 = DepotCabSpot.z + 6.5f;
            DepotDrive = Rect.MinMaxRect(x1 - 2, depotGate0 - 1.5f, (i + 1) * P - Road + .5f, depotGate1 + 1.5f);
        }
        public bool InDepotDrive(Vector3 p, float pad = 0) => p.x > DepotDrive.xMin - pad && p.x < DepotDrive.xMax + pad && p.z > DepotDrive.yMin - pad && p.z < DepotDrive.yMax + pad;

        static Material decalBase; static readonly Dictionary<string, Material> depotMats = new();
        static Material DepotDecal(string key)
        {
            if (depotMats.TryGetValue(key, out var m) && m) return m;
            if (!decalBase) decalBase = Resources.Load<Material>("Mats/Surfaces/decal_oil"); if (!decalBase) return null;
            m = new Material(decalBase) { name = key }; m.SetTexture("_BaseColorMap", Resources.Load<Texture2D>("DepotArt/" + key)); depotMats[key] = m; return m;
        }
        static Material DepotScreen(string key, float nits)
        {
            string id = key + nits; if (depotMats.TryGetValue(id, out var m) && m) return m;
            var tex = Resources.Load<Texture2D>("DepotArt/" + key);
            m = new Material(M("WinLitCool")) { name = "Screen " + key };
            m.SetTexture("_BaseColorMap", tex); m.SetTexture("_EmissiveColorMap", tex); m.EnableKeyword("_EMISSIVE_COLOR_MAP");
            m.SetColor("_BaseColor", new Color(.02f, .02f, .02f)); m.SetColor("_EmissiveColor", Color.white * nits);
            m.SetTextureScale("_BaseColorMap", Vector2.one); m.SetTextureOffset("_BaseColorMap", Vector2.zero);
            depotMats[id] = m; return m;
        }
        static Material DepotPrint(string key)
        {
            if (depotMats.TryGetValue(key, out var m) && m) return m;
            m = new Material(M("PaintWhite")) { name = "Print " + key };
            m.SetTexture("_BaseColorMap", Resources.Load<Texture2D>("DepotArt/" + key)); m.SetColor("_BaseColor", new Color(.85f, .85f, .85f));
            m.SetTextureScale("_BaseColorMap", Vector2.one); m.SetFloat("_Smoothness", .25f);
            depotMats[key] = m; return m;
        }

        void Depot(int i, int j)
        {
            float x0 = i * P + Road + Walk, x1 = (i + 1) * P - Road - Walk, z0 = j * P + Road + Walk, z1 = (j + 1) * P - Road - Walk;   // 13..73, 99..159
            var root = new GameObject("Moss & Daughters Dispatch").transform; root.SetParent(this.root, false); DepotRoot = root;
            DepotMarks.Clear();
            float g = Kerb + .01f;
            var r = new Rng(4471);
            // ---- materials
            var yardM = Surface("garage_floor", M("Asphalt"));
            var floorOffice = Paint(Surface("garage_ramp", M("Wall_concrete")), new Color(.5f, .5f, .48f), "Depot office floor");
            var floorShop = Surface("garage_column", M("Wall_concrete"));
            // v8: walls of board-formed concrete over dark steel panelling (built from the kits by Night Shift → Build kit);
            // the old flat paint stays only as the fallback when the kit isn't there
            var plaster = Surface("depot_concform", Paint(M("PaintWhite"), new Color(.5f, .52f, .52f), "Depot plaster"));
            var wainscot = Surface("depot_panel", Paint(Surface("garage_column", M("Wall_concrete")), new Color(.16f, .3f, .28f), "Depot wainscot"));
            var wallIn = plaster;
            var wallOut = Surface("garage_wall", M("Wall_concrete"));
            var plinth = Surface("garage_column", M("Wall_concrete"));
            var metal = M("Metal"); var dark = M("Dark"); var frame = M("Frame"); var glass = M("Curtain"); var fascia = M("Fascia");
            var lamp = M("Lamp"); var lampCool = M("LampCool");
            var teal = Paint(M("Frame"), new Color(.06f, .19f, .2f), "Depot cladding");
            var red = Paint(M("PaintRed"), new Color(.55f, .06f, .05f), "Depot red");
            var steel = Paint(M("Frame"), new Color(.22f, .23f, .24f), "Depot steel");
            var rubber = Paint(M("Dark"), new Color(.03f, .03f, .03f), "Depot rubber");
            var wood = Paint(M("PaintWhite"), new Color(.28f, .16f, .09f), "Depot wood");
            var cream = Paint(M("PaintWhite"), new Color(.62f, .6f, .52f), "Depot cream");
            var tile = Paint(M("Dark"), new Color(.66f, .65f, .6f), "Ceiling tile"); var tileStain = Paint(M("Dark"), new Color(.5f, .44f, .34f), "Ceiling tile stained");
            var grid = Paint(M("Dark"), new Color(.7f, .7f, .68f), "Ceiling grid");
            var lockerM = Paint(M("Frame"), new Color(.12f, .22f, .3f), "Depot lockers");
            var toolRed = Paint(M("PaintRed"), new Color(.7f, .07f, .05f), "Tool chest");
            var white = Paint(M("PaintWhite"), new Color(.82f, .82f, .78f), "Depot bay line"); var yellow = Paint(M("PaintYellow"), new Color(.86f, .62f, .08f), "Depot hatch");
            var shell = new MeshBuilder(); var props = new MeshBuilder(); var glow = new MeshBuilder(); var thin = new MeshBuilder();

            // ---- footprint
            float bx0 = x0 + 2, bx1 = x0 + 32, bz0 = z0 + 27, bz1 = z1 - 2;   // 15..45, 126..157
            float ox = bx0 + 17;                                                // office from x = 32 east
            const float H = 7.8f, t = .26f, ceil = 3.4f; float roof = g + H;
            float yC = g + ceil;

            // ================================================================ YARD
            void Slab(MeshBuilder mb, Material m, float ax, float az, float bx, float bz, float y, float k = .25f)
                => mb.Quad(m, new Vector3(ax, y, az), new Vector3(ax, y, bz), new Vector3(bx, y, bz), new Vector3(bx, y, az),
                           new Vector2(ax, az) * k, new Vector2(ax, bz) * k, new Vector2(bx, bz) * k, new Vector2(bx, az) * k);
            // poured in bays, like a real yard: every panel gets its own patch of the texture (offset and turned), with
            // dark joints between them, so no repeat lines up across the lot
            var joint = Paint(M("Dark"), new Color(.025f, .025f, .028f), "Depot joint");
            void Pour(MeshBuilder mb, Material m, float ax, float az, float bx, float bz, float y, float k, float cell, bool down = false)
            {
                if (down) mb.Box(joint, new Vector3(ax, y + .014f, az), new Vector3(bx, y + .06f, bz)); else mb.Box(joint, new Vector3(ax, y - .06f, az), new Vector3(bx, y - .014f, bz), 4);
                int nx = Mathf.Max(1, Mathf.RoundToInt((bx - ax) / cell)), nz = Mathf.Max(1, Mathf.RoundToInt((bz - az) / cell));
                float cx = (bx - ax) / nx, cz = (bz - az) / nz;
                for (int ix = 0; ix < nx; ix++) for (int iz = 0; iz < nz; iz++)
                {
                    float px0 = ax + ix * cx + (ix > 0 ? .012f : 0), px1 = ax + (ix + 1) * cx - (ix < nx - 1 ? .012f : 0);
                    float pz0 = az + iz * cz + (iz > 0 ? .012f : 0), pz1 = az + (iz + 1) * cz - (iz < nz - 1 ? .012f : 0);
                    var off = new Vector2(r.Range(0f, 9f), r.Range(0f, 9f)); int rot = r.Range(0, 4);
                    Vector2 UV(float x, float z) { var q = new Vector2(x - px0, z - pz0) * k; for (int t2 = 0; t2 < rot; t2++) q = new Vector2(-q.y, q.x); return q + off; }
                    Facing(mb, m, new Vector3(px0, y, pz0), new Vector3(px0, y, pz1), new Vector3(px1, y, pz1), new Vector3(px1, y, pz0), down ? Vector3.down : Vector3.up, UV(px0, pz0), UV(px0, pz1), UV(px1, pz1), UV(px1, pz0));
                }
            }
            Pour(shell, yardM, x0, z0, x1, bz0, g, .2f, 6.2f);
            Pour(shell, yardM, bx1, bz0, x1, z1, g, .2f, 6.2f);
            Pour(shell, yardM, x0, bz1, bx1, z1, g, .2f, 6.2f);
            Pour(shell, yardM, x0, bz0, bx0, bz1, g, .2f, 6.2f);
            float bayW = 3.4f, bayL = 6.4f; var bays = new List<Vector3>();
            for (int k = 0; k < 7; k++)
            {
                float bz = z0 + 4 + k * bayW;
                bays.Add(new Vector3(x1 - 4 - bayL * .5f, g, bz + bayW * .5f));
                props.Box(white, new Vector3(x1 - 4 - bayL, g + .004f, bz - .06f), new Vector3(x1 - 4, g + .012f, bz + .06f));
                // painted bay number
                Digit7(props, white, new Vector3(x1 - 4.6f, g + .013f, bz + bayW * .5f - .45f), Vector3.forward, Vector3.left, .9f, k + 1, true);
            }
            props.Box(white, new Vector3(x1 - 4 - bayL, g + .004f, z0 + 4 + 7 * bayW - .06f), new Vector3(x1 - 4, g + .012f, z0 + 4 + 7 * bayW + .06f));
            // a pedestrian walkway from the office door: hatched yellow
            for (float z = z0 + 26; z < bz0 + 6; z += .9f) props.Box(yellow, new Vector3(bx1 + .6f, g + .004f, z), new Vector3(bx1 + 2.6f, g + .012f, z + .42f));
            // your cab waits in bay 3, nose to the gate (DepotLayout)
            // stains where cabs stand, puddles in the low spots, grime along the wall
            foreach (var b in bays) { Decal(root, "decal_stain", b + new Vector3(r.Range(-1, 1f), 0, r.Range(-.5f, .5f)), Vector3.up, r.Range(1.6f, 2.6f), r.Range(0, 360f)); }
            for (int k = 0; k < 9; k++) Decal(root, "decal_puddle", new Vector3(r.Range(x0 + 4, x1 - 6), g, r.Range(z0 + 4, bz0 - 2)), Vector3.up, r.Range(1.2f, 3.6f), r.Range(0, 360f), .9f);
            for (int k = 0; k < 6; k++) Decal(root, "decal_stain", new Vector3(r.Range(bx0 + 2, bx1), g, r.Range(z0 + 3, bz0 - 3)), Vector3.up, r.Range(2.5f, 5f), r.Range(0, 360f), .7f);

            // ---- fence: posts, rails, top wire; a gate gap on the street side
            float gate0 = depotGate0, gate1 = depotGate1;
            void Fence(Vector3 a, Vector3 b)
            {
                var d = b - a; float len = d.magnitude; var n = d / len;
                for (float s = 0; s <= len + .01f; s += 2.5f) { var p = a + n * Mathf.Min(s, len); props.Box(steel, p + new Vector3(-.045f, 0, -.045f), p + new Vector3(.045f, 2.6f, .045f)); }
                foreach (float y in new[] { .15f, 1.25f, 2.45f })
                    props.Box(steel, Vector3.Min(a, b) + new Vector3(-.02f, y, -.02f), Vector3.Max(a, b) + new Vector3(.02f, y + .045f, .02f));
                // chain-link reads at night as a fine diagonal mesh: thin wires
                for (float s = 0; s < len; s += .35f)
                {
                    var p = a + n * s; thin.Box(steel, p + new Vector3(-.006f, .17f, -.006f), p + new Vector3(.006f, 2.45f, .006f));
                }
            }
            Fence(new Vector3(x0 + .6f, g, z0 + .6f), new Vector3(x1 - .6f, g, z0 + .6f));
            Fence(new Vector3(x1 - .6f, g, z0 + .6f), new Vector3(x1 - .6f, g, gate0));
            Fence(new Vector3(x1 - .6f, g, gate1), new Vector3(x1 - .6f, g, z1 - .6f));
            Fence(new Vector3(bx1, g, z1 - .6f), new Vector3(x1 - .6f, g, z1 - .6f));
            Fence(new Vector3(x0 + .6f, g, z0 + .6f), new Vector3(x0 + .6f, g, bz0));
            // gate frame: two posts, a lit header with the company name in red neon dashes
            foreach (float z in new[] { gate0, gate1 }) props.Box(fascia, new Vector3(x1 - 1, g, z - .3f), new Vector3(x1 - .2f, g + 4.8f, z + .3f));
            props.Box(fascia, new Vector3(x1 - .95f, g + 4.8f, gate0 - .3f), new Vector3(x1 - .25f, g + 5.6f, gate1 + .3f));
            for (float z = gate0 + .6f; z < gate1 - .4f; z += 1.1f) glow.Box(M("SigRed"), new Vector3(x1 - .26f, g + 5.1f, z), new Vector3(x1 - .22f, g + 5.25f, z + .7f));
            RecordLight(new Vector3(x1 - .2f, g + 4.6f, (gate0 + gate1) * .5f), Vector3.down, new Color(1f, .35f, .3f), 14, 2600, 120);

            // ---- yard lamps: tall sodium heads
            foreach (var lp in new[] { new Vector3(x1 - 15, g, z0 + 5), new Vector3(x1 - 15, g, z0 + 23), new Vector3(bx0 + 6, g, z0 + 6), new Vector3(x1 - 5, g, z1 - 7) })
            {
                props.Box(steel, lp + new Vector3(-.1f, 0, -.1f), lp + new Vector3(.1f, 7.6f, .1f));
                props.Box(steel, lp + new Vector3(-.08f, 7.45f, -.08f), lp + new Vector3(1.5f, 7.58f, .08f));
                props.Box(fascia, lp + new Vector3(.9f, 7.25f, -.28f), lp + new Vector3(1.65f, 7.45f, .28f));
                glow.Box(lamp, lp + new Vector3(.95f, 7.22f, -.22f), lp + new Vector3(1.6f, 7.25f, .22f));
                RecordLight(lp + new Vector3(1.3f, 7.0f, 0), Vector3.down, new Color(1f, .56f, .24f), 28, 11000, 125);
                Decal(root, "decal_stain", lp + new Vector3(.4f, 0, 0), Vector3.up, 1.4f, r.Range(0, 360f), .6f);
            }

            // ---- yard dressing: scanned barriers, barrels, bags, a dumpster, a parked spare
            Place(root, "concrete_barrier_sdsbo", new Vector3(x0 + 3, g, z0 + 2.2f), 0, 2.2f);
            Place(root, "concrete_barrier_sdsbo", new Vector3(x0 + 6.5f, g, z0 + 2.2f), 3, 2.2f);
            Place(root, "concrete_barrier_tlirffpfa", new Vector3(x1 - 2.2f, g, z0 + 2.2f), 90, 2.2f);
            Place(root, "construction_barrel_viysfij", new Vector3(bx0 + 1.4f, g, bz0 - 1.6f), 20, 1.0f);
            Place(root, "construction_barrel_viysfij", new Vector3(bx0 + 2.4f, g, bz0 - 1.2f), 140, 1.0f);
            Place(root, "trash_bag_pack_ve2hddjga", new Vector3(x0 + 2.2f, g, z0 + 8), 0, 1.4f);
            Place(root, "urban_trash_bag_white_plastic_broken_yeriafv", new Vector3(x0 + 3.2f, g, z0 + 9.4f), 70, .9f);
            Place(root, "industrial_construction_sack_debris_m_03_xjiubbl", new Vector3(bx0 + 4, g, bz0 - 1.4f), 0, 1.0f);
            {   // dumpster
                var dp = new Vector3(x0 + 2.4f, g, z0 + 12.5f);
                props.Box(Paint(M("Frame"), new Color(.1f, .28f, .14f), "Dumpster"), dp + new Vector3(-1, .15f, -.9f), dp + new Vector3(1, 1.4f, .9f));
                props.Box(rubber, dp + new Vector3(-1.05f, 1.4f, -.95f), dp + new Vector3(1.05f, 1.48f, .95f));
                for (int k = 0; k < 4; k++) props.Box(metal, dp + new Vector3((k % 2 == 0 ? -.85f : .75f), 0, (k < 2 ? -.75f : .65f)), dp + new Vector3((k % 2 == 0 ? -.75f : .85f), .15f, (k < 2 ? -.65f : .75f)));
            }

            // ================================================================ THE SHED
            // a wall run along x or z with an outer skin, an inner liner (painted factory wall) and openings cut out
            // `inside`: +1 if the building interior is on the + side of the wall's line
            void Run(bool alongX, float line, float a0, float a1, int inside, (float a, float b, float y0, float y1)[] holes)
            {
                var cuts = new List<(float a, float b, float y0, float y1)>(holes ?? new (float, float, float, float)[0]);
                // split the run at hole edges into columns, each column solid except where a hole sits in it
                var xs = new List<float> { a0, a1 }; foreach (var h in cuts) { xs.Add(h.a); xs.Add(h.b); } xs.Sort();
                for (int k = 0; k < xs.Count - 1; k++)
                {
                    float sa = xs[k], sb = xs[k + 1]; if (sb - sa < .01f) continue; float mid = (sa + sb) * .5f;
                    var spans = new List<(float, float)> { (g, roof) };
                    foreach (var h in cuts) if (mid > h.a && mid < h.b)
                    {
                        var next = new List<(float, float)>();
                        foreach (var (y0, y1) in spans) { if (h.y0 > y0) next.Add((y0, Mathf.Min(y1, h.y0))); if (h.y1 < y1) next.Add((Mathf.Max(y0, h.y1), y1)); }
                        spans = next;
                    }
                    foreach (var (y0, y1) in spans)
                    {
                        if (y1 - y0 < .01f) continue;
                        float o0 = inside > 0 ? line - t : line, o1 = inside > 0 ? line : line + t;          // outer skin
                        float i0 = inside > 0 ? line : line - .06f, i1 = inside > 0 ? line + .06f : line;      // inner liner
                        // outer: plinth, concrete, cladding bands
                        void Band(Material m, float ya, float yb, float lo, float hi, MeshBuilder mb)
                        {
                            float A = Mathf.Max(ya, y0), B = Mathf.Min(yb, y1); if (B - A < .005f) return;
                            if (alongX) mb.Box(m, new Vector3(sa, A, lo), new Vector3(sb, B, hi)); else mb.Box(m, new Vector3(lo, A, sa), new Vector3(hi, B, sb));
                        }
                        Band(plinth, g, g + 1.1f, o0 - (inside > 0 ? .04f : 0), o1 + (inside > 0 ? 0 : .04f), shell);
                        Band(wallOut, g + 1.1f, g + 3.9f, o0, o1, shell);
                        Band(teal, g + 3.9f, roof, o0 + (inside > 0 ? -.02f : 0), o1 + (inside > 0 ? 0 : .02f), shell);
                        Band(wainscot, g, g + 1.15f, i0 - (inside > 0 ? 0 : .02f), i1 + (inside > 0 ? .02f : 0), shell);
                        Band(wood, g + 1.15f, g + 1.22f, i0 - (inside > 0 ? 0 : .035f), i1 + (inside > 0 ? .035f : 0), shell);
                        Band(plaster, g + 1.22f, Mathf.Min(roof, g + H), i0, i1, shell);
                    }
                }
                // corrugation ribs on the cladding band (outer face), pilasters every 5 m
                for (float s = a0 + .3f; s < a1 - .2f; s += .32f)
                {
                    bool inHole = false; foreach (var h in cuts) if (s > h.a - .1f && s < h.b + .1f && h.y1 > g + 3.9f) inHole = true; if (inHole) continue;
                    float f0 = inside > 0 ? line - t - .05f : line + t, f1 = inside > 0 ? line - t : line + t + .05f;
                    if (alongX) thin.Box(teal, new Vector3(s, g + 3.92f, f0), new Vector3(s + .1f, roof - .05f, f1)); else thin.Box(teal, new Vector3(f0, g + 3.92f, s), new Vector3(f1, roof - .05f, s + .1f));
                }
                for (float s = a0; s <= a1 + .01f; s += 5)
                {
                    bool inHole = false; foreach (var h in cuts) if (s > h.a - .5f && s < h.b + .5f) inHole = true; if (inHole) continue;
                    float p0 = inside > 0 ? line - t - .3f : line + t, p1 = inside > 0 ? line - t : line + t + .3f;
                    if (alongX) shell.Box(plinth, new Vector3(s - .3f, g, p0), new Vector3(s + .3f, roof + .3f, p1)); else shell.Box(plinth, new Vector3(p0, g, s - .3f), new Vector3(p1, roof + .3f, s + .3f));
                }
                // streaks under the cornice and grime along the plinth, outside
                for (float s = a0 + 2; s < a1 - 2; s += r.Range(3f, 6f))
                {
                    var n = alongX ? new Vector3(0, 0, -inside) : new Vector3(-inside, 0, 0);
                    var p = alongX ? new Vector3(s, 0, line) : new Vector3(line, 0, s); p += n * t;
                    Decal(root, "decal_streak", p + Vector3.up * (roof - 1.6f), -n, r.Range(2f, 3.5f), 0, .8f, 3.2f);
                    Decal(root, "decal_grime", p + Vector3.up * (g + .8f), -n, r.Range(2.5f, 4f), r.Range(-10f, 10f), .9f, 1.8f);
                }
            }
            float rd0 = bx0 + 2.5f, rd1 = bx0 + 14.5f;                          // workshop roller door
            float ow0 = ox + 2, ow1 = bx1 - 2;                                    // office south window
            float d0 = bz0 + 4, d1 = bz0 + 5.6f, w0 = bz0 + 8, w1 = bz1 - 3;    // office door + east window
            Run(true, bz0, bx0, bx1, +1, new[] { (rd0, rd1, g - 1, g + 4.4f), (ow0, ow1, g + 1.0f, g + 2.7f) });
            Run(true, bz1, bx0, bx1, -1, null);
            Run(false, bx0, bz0, bz1, +1, null);
            Run(false, bx1, bz0, bz1, -1, new[] { (d0, d1, g - 1, g + 2.4f), (w0, w1, g + 1.0f, g + 2.7f) });
            // glazing with mullions
            void Glaze(Vector3 a, Vector3 b, bool alongX)
            {
                shell.Box(glass, a, b);
                float len = alongX ? b.x - a.x : b.z - a.z;
                for (float s = 0; s <= len + .01f; s += 1.2f)
                {
                    float c = (alongX ? a.x : a.z) + Mathf.Min(s, len);
                    if (alongX) props.Box(frame, new Vector3(c - .04f, a.y, a.z - .05f), new Vector3(c + .04f, b.y, b.z + .05f)); else props.Box(frame, new Vector3(a.x - .05f, a.y, c - .04f), new Vector3(b.x + .05f, b.y, c + .04f));
                }
                if (alongX) { props.Box(frame, new Vector3(a.x, a.y - .08f, a.z - .12f), new Vector3(b.x, a.y, b.z + .12f)); props.Box(frame, new Vector3(a.x, b.y, a.z - .06f), new Vector3(b.x, b.y + .06f, b.z + .06f)); }
                else { props.Box(frame, new Vector3(a.x - .12f, a.y - .08f, a.z), new Vector3(b.x + .12f, a.y, b.z)); props.Box(frame, new Vector3(a.x - .06f, b.y, a.z), new Vector3(b.x + .06f, b.y + .06f, b.z)); }
            }
            Glaze(new Vector3(ow0, g + 1.0f, bz0 - .12f), new Vector3(ow1, g + 2.7f, bz0 - .08f), true);
            Glaze(new Vector3(bx1 + .08f, g + 1.0f, w0), new Vector3(bx1 + .12f, g + 2.7f, w1), false);
            // roller door: ribbed slats rolled up to 4.4 m, a drum box, guides; light spills out onto the yard
            props.Box(steel, new Vector3(rd0 - .2f, g + 4.4f, bz0 - .45f), new Vector3(rd1 + .2f, g + 5.1f, bz0 - .05f));
            for (float y = g + 3.7f; y < g + 4.4f; y += .12f) props.Box(Paint(M("Frame"), new Color(.35f, .36f, .33f), "Roller slat"), new Vector3(rd0, y, bz0 - .2f), new Vector3(rd1, y + .1f, bz0 - .1f));
            foreach (float x in new[] { rd0 - .12f, rd1 }) props.Box(steel, new Vector3(x, g, bz0 - .25f), new Vector3(x + .12f, g + 4.4f, bz0 - .05f));
            for (float x = rd0; x < rd1; x += .7f) props.Box(x % 1.4f < .7f ? yellow : dark, new Vector3(x, g + .004f, bz0 - 1.2f), new Vector3(x + .7f, g + .012f, bz0));
            // office door: frame, a steel door left ajar, an awning with a lamp
            props.Box(frame, new Vector3(bx1 - .02f, g + 2.4f, d0 - .15f), new Vector3(bx1 + .14f, g + 2.55f, d1 + .15f));
            var doorLeaf = props; doorLeaf.Box(steel, new Vector3(bx1 + .05f, g + .02f, d1 - .05f), new Vector3(bx1 + .9f, g + 2.35f, d1));
            props.Box(fascia, new Vector3(bx1, g + 2.85f, d0 - 1.2f), new Vector3(bx1 + 1.6f, g + 3.0f, d1 + 1.2f));
            glow.Box(lamp, new Vector3(bx1 + 1.1f, g + 2.82f, (d0 + d1) * .5f - .2f), new Vector3(bx1 + 1.3f, g + 2.85f, (d0 + d1) * .5f + .2f));
            RecordLight(new Vector3(bx1 + 1.2f, g + 2.7f, (d0 + d1) * .5f), Vector3.down, new Color(1f, .7f, .42f), 10, 2200, 130);
            props.Box(rubber, new Vector3(bx1 + .2f, g + .005f, d0 - .2f), new Vector3(bx1 + 1.6f, g + .025f, d1 + .2f));     // door mat
            // roof: slab, parapet, a skylight strip over the workshop, rooftop plant
            shell.Box(fascia, new Vector3(bx0 - .3f, roof, bz0 - .3f), new Vector3(bx1 + .3f, roof + .35f, bz1 + .3f));
            shell.Box(plinth, new Vector3(bx0 - .4f, roof + .35f, bz0 - .4f), new Vector3(bx1 + .4f, roof + .95f, bz0 - .1f));
            shell.Box(plinth, new Vector3(bx0 - .4f, roof + .35f, bz1 + .1f), new Vector3(bx1 + .4f, roof + .95f, bz1 + .4f));
            shell.Box(plinth, new Vector3(bx0 - .4f, roof + .35f, bz0 - .1f), new Vector3(bx0 - .1f, roof + .95f, bz1 + .1f));
            shell.Box(plinth, new Vector3(bx1 + .1f, roof + .35f, bz0 - .1f), new Vector3(bx1 + .4f, roof + .95f, bz1 + .1f));
            glow.Box(M("WinLitWarm"), new Vector3(bx0 + 3, roof + .36f, bz0 + 6), new Vector3(ox - 3, roof + .38f, bz0 + 8));
            for (int k = 0; k < 3; k++) { var hv = new Vector3(bx0 + 6 + k * 7, roof + .35f, bz1 - 6); props.Box(steel, hv, hv + new Vector3(2.4f, 1.3f, 1.8f)); props.Box(dark, hv + new Vector3(.3f, 1.3f, .3f), hv + new Vector3(2.1f, 1.36f, 1.5f)); }
            props.Box(steel, new Vector3(bx1 - 3, roof + .35f, bz1 - 3), new Vector3(bx1 - 2.9f, roof + 6, bz1 - 2.9f));   // antenna mast
            glow.Box(M("SigRed"), new Vector3(bx1 - 3.02f, roof + 6, bz1 - 3.02f), new Vector3(bx1 - 2.88f, roof + 6.15f, bz1 - 2.88f));

            // ================================================================ INSIDE
            Pour(shell, floorOffice, ox, bz0, bx1, bz1, g + .005f, .5f, 4.2f);
            Pour(shell, floorShop, bx0, bz0, ox, bz1, g + .005f, .5f, 5.0f);
            for (int k = 0; k < 8; k++) Decal(root, "decal_stain", new Vector3(r.Range(bx0 + 2, ox - 2), g, r.Range(bz0 + 2, bz1 - 2)), Vector3.up, r.Range(1.2f, 3f), r.Range(0, 360f), .8f);
            for (int k = 0; k < 4; k++) Decal(root, "decal_grime", new Vector3(r.Range(ox + 2, bx1 - 2), g, r.Range(bz0 + 2, bz1 - 2)), Vector3.up, r.Range(2f, 3.5f), r.Range(0, 360f), .45f);
            // partition between workshop and office (painted both sides), with a doorway and an internal window
            float pd0 = bz0 + 13, pd1 = bz0 + 14.6f, pw0 = bz0 + 3, pw1 = bz0 + 10;
            void Part(float za, float zb, float ya, float yb) => shell.Box(wallIn, new Vector3(ox, ya, za), new Vector3(ox + .2f, yb, zb));
            Part(bz0, pw0, g, yC); Part(pw0, pw1, g, g + 1.0f); Part(pw0, pw1, g + 2.4f, yC); Part(pw1, pd0, g, yC); Part(pd0, pd1, g + 2.3f, yC); Part(pd1, bz1, g, yC);
            Part(bz0, bz1, yC, roof);
            Glaze(new Vector3(ox + .08f, g + 1.0f, pw0), new Vector3(ox + .12f, g + 2.4f, pw1), false);
            // exposed concrete ceiling: a board-marked slab on deep downstand beams, long fluorescent battens hung on rods
            // between them (the troffer grid read as an office block; this is a depot)
            var soffit = Paint(Surface("garage_ceiling", M("Wall_concrete")), new Color(.55f, .56f, .56f), "Depot soffit");
            Pour(shell, soffit, ox, bz0, bx1, bz1, yC + .55f, .25f, 6f, true);
            for (float z = bz0 + 3; z < bz1 - 1; z += 3.2f) shell.Box(plinth, new Vector3(ox + .2f, yC, z - .2f), new Vector3(bx1, yC + .55f, z + .2f));
            for (float x = ox + 4.8f; x < bx1 - 1; x += 4.8f) shell.Box(plinth, new Vector3(x - .15f, yC + .25f, bz0), new Vector3(x + .15f, yC + .55f, bz1));
            int lampIndex = 0;
            for (float z = bz0 + 4.6f; z < bz1 - 1; z += 6.4f)
                for (float x = ox + 2.4f; x < bx1 - 1.5f; x += 4.8f)
                {
                    var c0 = new Vector3(x, yC - .45f, z);
                    // one tube over the far end of the break area is on its way out
                    if (lampIndex++ == 3)
                    {
                        foreach (float dx in new[] { -.6f, .6f }) thin.Box(steel, c0 + new Vector3(dx - .011f, 0, -.011f), c0 + new Vector3(dx + .011f, 1.0f, .011f));
                        props.Box(steel, c0 + new Vector3(-.75f, -.06f, -.11f), c0 + new Vector3(.75f, .02f, .11f));
                        FlickerLight.Fixture(root, lampCool, c0 + new Vector3(-.7f, -.075f, -.07f), c0 + new Vector3(.7f, -.06f, .07f), c0 + Vector3.down * .2f, new Color(.96f, .94f, .88f), 1500, 10f);
                        continue;
                    }
                    foreach (float dx in new[] { -.6f, .6f }) thin.Box(steel, c0 + new Vector3(dx - .011f, 0, -.011f), c0 + new Vector3(dx + .011f, 1.0f, .011f));   // 22 mm: thick enough to resolve, not crawl
                    props.Box(steel, c0 + new Vector3(-.75f, -.06f, -.11f), c0 + new Vector3(.75f, .02f, .11f));
                    glow.Box(lampCool, c0 + new Vector3(-.7f, -.075f, -.07f), c0 + new Vector3(.7f, -.06f, .07f));
                    RecordLight(c0 + Vector3.down * .2f, Vector3.down, new Color(.96f, .94f, .88f), 10f, 1500, 150);
                }
            // pipes along the ceiling edge: a red sprinkler main and grey conduit
            props.Tube(red, new List<Vector3> { new(ox + .4f, yC - .25f, bz1 - .4f), new(bx1 - .4f, yC - .25f, bz1 - .4f), new(bx1 - .4f, yC - .25f, bz0 + .4f) }, .07f, 8);
            props.Tube(steel, new List<Vector3> { new(ox + .4f, yC - .14f, bz1 - .25f), new(bx1 - .25f, yC - .14f, bz1 - .25f), new(bx1 - .25f, yC - .14f, bz0 + .4f) }, .03f, 6);
            // skirting
            props.Box(rubber, new Vector3(ox + .2f, g, bz1 - .09f), new Vector3(bx1 - .06f, g + .12f, bz1 - .06f));
            props.Box(rubber, new Vector3(ox + .2f, g, bz0 + .06f), new Vector3(bx1 - .06f, g + .12f, bz0 + .09f));

            // ---- dispatch control (v7): a video wall on a steel gantry under the window, two sculpted consoles on a
            //      raised steel plinth, a proper chair, the lamp and the radio. The screens are what the job runs on:
            //      the queue, the live map, the CCTV, Halcyon's drone feed, the weather, and the plate scanner.
            float dz = bz1 - 1.6f, dx0 = ox + 3.2f, dx1 = bx1 - 1.2f;
            {
                // plinth: a low steel deck with a lit edge, so the post reads as its own place in the room
                props.Box(steel, new Vector3(dx0 - .4f, g, dz - 2.1f), new Vector3(dx1 + .2f, g + .12f, bz1 - .1f));
                glow.Box(M("SigRed"), new Vector3(dx0 - .4f, g + .085f, dz - 2.115f), new Vector3(dx1 + .2f, g + .1f, dz - 2.1f));
                // video wall: 3 x 2 screens in bezels on two uprights and two rails
                string[] wall = { "scr_queue", "scr_map", "scr_cctv", "scr_cctv", "scr_map", "scr_queue" };
                float wz = bz1 - .32f, cx = (dx0 + dx1) * .5f, sw = 1.72f, sh = .98f;
                foreach (float ux in new[] { cx - sw * 1.5f - .12f, cx + sw * 1.5f + .04f }) props.Box(dark, new Vector3(ux, g, wz - .06f), new Vector3(ux + .08f, g + 3.2f, wz + .06f));
                foreach (float uy in new[] { 1.18f, 3.02f }) props.Box(steel, new Vector3(cx - sw * 1.5f - .12f, g + uy, wz - .03f), new Vector3(cx + sw * 1.5f + .12f, g + uy + .05f, wz + .05f));
                for (int k = 0; k < 6; k++)
                {
                    int col = k % 3, row = k / 3;
                    var c = new Vector3(cx + (col - 1) * sw, g + 1.75f + row * (sh + .06f), wz);
                    props.Box(dark, c + new Vector3(-sw * .5f + .01f, -sh * .5f - .02f, -.04f), c + new Vector3(sw * .5f - .01f, sh * .5f + .02f, .03f));
                    Panel(glow, DepotScreen(wall[k], 18), c + new Vector3(0, 0, -.045f), Vector3.back, sw - .08f, sh - .06f);
                }
                RecordLight(new Vector3(cx, g + 2.3f, wz - 1.2f), Vector3.zero, new Color(.45f, .75f, 1f), 6.5f, 900, 0);
                // the consoles, facing the wall; her chair behind them
                Kit("SciFiTerminal", new Vector3(cx - 1.05f, g + .12f, dz - .2f), 180, root);   // screens towards the chair
                Kit("SciFiTerminal", new Vector3(cx + 1.05f, g + .12f, dz - .2f), 180, root);
                RecordLight(new Vector3(cx, g + 1.3f, dz - 1.0f), Vector3.zero, new Color(.35f, .9f, 1f), 3.5f, 260, 0);
                // lamp, mug and radio on a side shelf at the end of the plinth
                var shelf = new Vector3(dx1 - .7f, g + .12f, dz - .3f);
                props.Box(steel, shelf + new Vector3(-.45f, 0, -.35f), shelf + new Vector3(.45f, .82f, .35f));
                props.Box(dark, shelf + new Vector3(-.47f, .82f, -.37f), shelf + new Vector3(.47f, .86f, .37f));
                var lpp = shelf + new Vector3(.25f, .86f, 0);
                props.Box(dark, lpp + new Vector3(-.1f, 0, -.1f), lpp + new Vector3(.1f, .03f, .1f));
                props.Box(steel, lpp + new Vector3(-.015f, 0, -.015f), lpp + new Vector3(.015f, .55f, .015f));
                props.Box(red, lpp + new Vector3(-.12f, .5f, -.32f), lpp + new Vector3(.12f, .62f, -.02f));
                RecordLight(lpp + new Vector3(0, .48f, -.25f), Vector3.down, new Color(1f, .62f, .32f), 3.2f, 420, 100);
                props.Box(cream, shelf + new Vector3(-.35f, .86f, -.2f), shelf + new Vector3(-.25f, .97f, -.1f));
                props.Box(steel, shelf + new Vector3(-.3f, .86f, .05f), shelf + new Vector3(.1f, 1.12f, .3f));
                glow.Box(M("SigRed"), shelf + new Vector3(-.26f, 1.02f, .045f), shelf + new Vector3(-.18f, 1.06f, .05f));
                glow.Box(M("SigGreen"), shelf + new Vector3(-.14f, 1.02f, .045f), shelf + new Vector3(-.06f, 1.06f, .05f));
            }
            DepotMarks["vell"] = (new Vector3((dx0 + dx1) * .5f + 2.4f, g + .12f, dz - 1.5f), 200);   // on the plinth beside the consoles, facing the room
            // the TONIGHT board on the partition, facing the office
            float jz = (pd1 + bz1) * .5f;
            props.Box(dark, new Vector3(ox + .2f, g + 1.2f, jz - 2.7f), new Vector3(ox + .32f, g + 3.25f, jz + 2.7f));
            Panel(glow, DepotScreen("board_main", 14), new Vector3(ox + .33f, g + 2.225f, jz), Vector3.right, 5.2f, 1.85f);
            RecordLight(new Vector3(ox + 1.3f, g + 2.2f, jz), Vector3.zero, new Color(.4f, .8f, 1f), 6.5f, 700, 0);
            DepotMarks["st_board"] = (new Vector3(ox + 1.6f, g, jz + .6f), 270);
            DepotMarks["st_locker"] = (new Vector3(ow0 + 1.4f, g, bz0 + 2.3f), 180);
            // lockers with vents and numbers, a bench
            for (int k = 0; k < 8; k++)
            {
                float lx = ow0 - .2f + k * .62f; if (lx + .6f > bx1 - 1.2f) break;
                var lo = new Vector3(lx, g, bz0 + .1f); props.Box(lockerM, lo, lo + new Vector3(.58f, 1.95f, .52f));
                for (int v = 0; v < 4; v++) props.Box(dark, lo + new Vector3(.14f, 1.62f + v * .06f, .52f), lo + new Vector3(.44f, 1.64f + v * .06f, .53f));
                props.Box(steel, lo + new Vector3(.46f, .9f, .52f), lo + new Vector3(.5f, 1.05f, .55f));
                Digit7(props, white, lo + new Vector3(.2f, 1.4f, .531f), Vector3.right, Vector3.up, .16f, k + 1, false);
            }
            props.Box(wood, new Vector3(ow0, g + .42f, bz0 + 1.2f), new Vector3(ow0 + 3.6f, g + .47f, bz0 + 1.55f));
            foreach (float x in new[] { ow0 + .2f, ow0 + 3.3f }) props.Box(steel, new Vector3(x, g, bz0 + 1.25f), new Vector3(x + .08f, g + .42f, bz0 + 1.5f));
            // vending machine and a coffee corner by the door
            {
                var vm = new Vector3(bx1 - .95f, g, d1 + .8f);
                DepotMarks["st_vend"] = (vm + new Vector3(-.75f, 0, .45f), 90);
                DepotMarks["st_coffee"] = (new Vector3(bx1 - 1.5f, g, d1 + 3.0f), 90);
                props.Box(Paint(M("Frame"), new Color(.5f, .05f, .07f), "Vending body"), vm, vm + new Vector3(.85f, 1.95f, .95f));
                Panel(glow, DepotScreen("vend_front", 22), vm + new Vector3(-.005f, .975f, .475f), Vector3.left, .85f, 1.75f);
                RecordLight(vm + new Vector3(-.8f, 1.1f, .45f), Vector3.zero, new Color(1f, .45f, .5f), 4.5f, 420, 0);
                var cf = new Vector3(bx1 - .7f, g, d1 + 2.3f);
                props.Box(wood, cf, cf + new Vector3(.62f, .9f, 1.4f));
                props.Box(steel, cf + new Vector3(.1f, .9f, .2f), cf + new Vector3(.4f, 1.25f, .5f));            // coffee machine
                props.Box(cream, cf + new Vector3(.15f, .9f, .8f), cf + new Vector3(.3f, 1.12f, .95f));         // kettle
                props.Box(Paint(M("PaintWhite"), new Color(.35f, .5f, .62f), "Water jug"), cf + new Vector3(.1f, .9f, 1.05f), cf + new Vector3(.45f, 1.55f, 1.35f));
                glow.Box(M("SigGreen"), cf + new Vector3(.08f, 1.15f, .28f), cf + new Vector3(.1f, 1.18f, .32f));
            }
            // posters and the notes board
            Panel(props, DepotPrint("poster_brake"), new Vector3(bx1 - .07f, g + 1.9f, bz1 - 7.6f), Vector3.left, .8f, 1.2f);
            Panel(props, DepotPrint("poster_halcyon"), new Vector3(bx1 - .07f, g + 1.9f, bz1 - 8.8f), Vector3.left, .8f, 1.2f);
            Panel(props, DepotPrint("poster_moss"), new Vector3(ox + .21f, g + 1.9f, pd0 - 1.0f), Vector3.right, .8f, 1.2f);
            props.Box(wood, new Vector3(ox + .2f, g + 1.1f, pw1 + .4f), new Vector3(ox + .26f, g + 2.2f, pw1 + 1.9f));
            Panel(props, DepotPrint("notes"), new Vector3(ox + .27f, g + 1.65f, pw1 + 1.15f), Vector3.right, 1.3f, .9f);
            // the break area (v9): two tables, not a matching pair: one with three chairs drawn up at odd angles, one with
            // two, one of them pushed back as if someone just left. Every piece is placed by its real footprint and kept
            // clear of the others (no chair inside a table, nothing touching). No sofa.
            {
                var bc0 = new Vector3(ox + 6.5f, g, bz0 + 11.5f);
                DepotMarks["st_table"] = (bc0 + new Vector3(0, 0, -1.9f), 0);
                var placed = new List<Bounds>();
                bool Clear(Bounds b) { b.Expand(new Vector3(-.12f, 0, -.12f)); foreach (var o in placed) { var e = o; e.Expand(new Vector3(.06f, 0, .06f)); if (e.Intersects(b)) return false; } return true; }   // footprints are boxes: let chair legs tuck under the table edge, never into it
                var rr = new Rng(907);
                (Vector3 at, float yaw, float[] chairs, float[] pull)[] sets =
                {
                    (bc0 + new Vector3(-1.9f, 0, .25f), 14f, new[] { 25f, 150f, 262f }, new[] { 0f, .05f, 0f }),
                    (bc0 + new Vector3(2.0f, 0, -.55f), -9f, new[] { 80f, 228f }, new[] { .35f, 0f }),
                };
                foreach (var set in sets)
                {
                    var table = Kit("MTM_PropTable_A", set.at, set.yaw, root, 1.4f, 4); if (!table) continue;
                    var tb = KitBounds(table); placed.Add(tb);
                    float tr = Mathf.Max(tb.extents.x, tb.extents.z);
                    foreach (var (ang, pull) in System.Linq.Enumerable.Zip(set.chairs, set.pull, (a, p) => (a, p)))
                    {
                        var dir = Quaternion.Euler(0, ang + rr.Range(-8f, 8f), 0) * Vector3.forward;
                        GameObject ch = null;
                        for (float extra = -.05f + pull; extra < 1.0f; extra += .06f)
                        {
                            ch = Kit("MTM_PropChair_A", new Vector3(tb.center.x, g, tb.center.z) + dir * (tr + .3f + extra), ang + 180 + rr.Range(-14f, 14f) + (pull > 0 ? 25 : 0), root, .66f, 4);
                            if (!ch) break;
                            var cb = KitBounds(ch); if (Clear(cb)) { placed.Add(cb); break; }
                            Destroy(ch); ch = null;
                        }
                    }
                }
                for (float x = ox + 1.6f; x < ox + 8.4f; x += 1.4f)
                {
                    var sh = new Vector3(x, g, bz1 - 6.2f);
                    props.Box(steel, sh, sh + new Vector3(1.35f, 1.35f, .45f));
                    for (int lv = 0; lv < 3; lv++) for (int k = 0; k < 6; k++)
                    {
                        if (r.Chance(.25f)) continue;
                        var bk = sh + new Vector3(.08f + k * .2f, .05f + lv * .44f, -.02f);
                        props.Box(r.Chance(.5f) ? lockerM : r.Chance(.5f) ? toolRed : cream, bk, bk + new Vector3(.17f, r.Range(.26f, .36f), .4f));
                    }
                }
            }
            // a plant made of street weeds in a bucket, because Nana insisted
            props.Box(steel, new Vector3(bx1 - .8f, g, bz1 - 3.2f), new Vector3(bx1 - .3f, g + .45f, bz1 - 2.7f));
            Place(root, "curbside_weeds_ujzjfexja", new Vector3(bx1 - .55f, g + .45f, bz1 - 2.95f), 0, .7f);
            Decal(root, "decal_grime", new Vector3(bx1 - .06f, g + 1.0f, d1 + 1.6f), Vector3.right, 2.2f, 0, .4f, .9f);

            // ---- workshop: trusses, skylight, the lift with a cab on it, tool chests, tyres, scanned kit
            for (float z = bz0 + 2.5f; z < bz1; z += 5)
            {
                props.Box(steel, new Vector3(bx0, roof - .55f, z - .12f), new Vector3(ox, roof - .35f, z + .12f));      // top chord
                props.Box(steel, new Vector3(bx0, roof - 1.75f, z - .1f), new Vector3(ox, roof - 1.6f, z + .1f));       // bottom chord
                for (float x = bx0 + 1.4f; x < ox; x += 1.7f) props.Box(steel, new Vector3(x - .05f, roof - 1.6f, z - .05f), new Vector3(x + .05f, roof - .55f, z + .05f));
            }
            glow.Box(M("WinLitCool"), new Vector3(bx0 + 3, roof - .02f, bz0 + 6), new Vector3(ox - 3, roof, bz0 + 8));
            var lift = new Vector3(bx0 + 8.5f, g, bz0 + 15);
            // two-post lift: columns either side, a carriage on each at working height, swing arms under the sills with rubber pads
            foreach (float dxp in new[] { -1.75f, 1.75f })
            {
                float sx = Mathf.Sign(dxp);
                props.Box(yellow, lift + new Vector3(dxp - .22f, 0, -.28f), lift + new Vector3(dxp + .22f, 3.4f, .28f));                    // column
                props.Box(steel, lift + new Vector3(dxp - .32f, 0, -.38f), lift + new Vector3(dxp + .32f, .05f, .38f));                      // base plate
                props.Box(dark, lift + new Vector3(dxp - .06f * sx - .04f, .4f, -.2f), lift + new Vector3(dxp - .06f * sx + .04f, 3.2f, -.12f)); // cable channel
                props.Box(steel, lift + new Vector3(dxp - .3f, LiftArmTop - .55f, -.34f), lift + new Vector3(dxp + .3f, LiftArmTop - .1f, .34f)); // carriage
                foreach (float az in new[] { -1.25f, 1.25f })
                {
                    var a0 = lift + new Vector3(dxp, LiftArmTop - .2f, Mathf.Sign(az) * .2f); var a1 = lift + new Vector3(sx * .6f, LiftArmTop - .2f, az);
                    props.Tube(steel, new List<Vector3> { a0, a1 }, .075f, 6);                                                                // swing arm
                    props.Box(rubber, a1 + new Vector3(-.16f, .0f, -.16f), a1 + new Vector3(.16f, .2f, .16f));                               // pad
                }
            }
            props.Box(yellow, lift + new Vector3(-1.97f, 3.4f, -.12f), lift + new Vector3(1.97f, 3.55f, .12f));                              // overhead bar
            props.Box(M("SigRed"), lift + new Vector3(1.5f, 1.4f, .29f), lift + new Vector3(1.62f, 1.52f, .3f));                             // lift control lamp
            for (float x = -2.4f; x < 2.4f; x += .6f) props.Box(((int)((x + 3) / .6f)) % 2 == 0 ? yellow : dark, lift + new Vector3(x, .004f, -3.2f), lift + new Vector3(x + .6f, .012f, -3.0f));
            DepotMarks["liftCab"] = (lift + Vector3.up * LiftArmTop, 0);
            // hanging work lamp over the lift
            props.Tube(dark, new List<Vector3> { lift + new Vector3(.5f, roof - g - 1.6f, 0), lift + new Vector3(.4f, 3.6f, .2f) }, .012f, 4);
            props.Box(red, lift + new Vector3(.25f, 3.4f, .05f), lift + new Vector3(.55f, 3.62f, .35f));
            RecordLight(lift + new Vector3(.4f, 3.35f, .2f), Vector3.down, new Color(1f, .72f, .45f), 9, 2600, 90);
            for (int k = 0; k < 2; k++) RecordLight(new Vector3(bx0 + 5 + k * 8, roof - 1.9f, bz0 + 8), Vector3.down, new Color(.85f, .93f, 1f), 13, 2400, 140);
            for (int k = 0; k < 2; k++) glow.Box(lampCool, new Vector3(bx0 + 4.2f + k * 8, roof - 1.95f, bz0 + 7.8f), new Vector3(bx0 + 5.8f + k * 8, roof - 1.9f, bz0 + 8.2f));
            // tool chests along the north wall, tyres, a pegboard
            for (int k = 0; k < 3; k++)
            {
                var tc = new Vector3(bx0 + 1.2f + k * 1.3f, g, bz1 - 1.0f);
                props.Box(toolRed, tc, tc + new Vector3(1.1f, 1.0f, .6f));
                for (int dwr = 0; dwr < 5; dwr++) props.Box(steel, tc + new Vector3(.1f, .12f + dwr * .17f, -.01f), tc + new Vector3(1.0f, .14f + dwr * .17f, 0));
            }
            props.Box(wood, new Vector3(bx0 + .26f, g + 1.3f, bz1 - 6), new Vector3(bx0 + .3f, g + 2.5f, bz1 - 2));
            for (int k = 0; k < 10; k++) props.Box(steel, new Vector3(bx0 + .3f, g + 1.5f + (k % 3) * .3f, bz1 - 5.7f + k * .36f), new Vector3(bx0 + .36f, g + 1.75f + (k % 3) * .3f, bz1 - 5.62f + k * .36f));
            for (int s2 = 0; s2 < 2; s2++) for (int k = 0; k < 4; k++)
            {
                var c = new Vector3(bx0 + 1.4f + s2 * 1, g + .12f + k * .25f, bz0 + 2.2f);
                props.Tube(rubber, Circle(c, .34f, 14), .11f, 6);
            }
            Place(root, "industrial_junkyard_scrap_generator_rusty_xgziege", new Vector3(bx0 + 2, g, bz0 + 8), 90, 1.6f);
            Place(root, "industrial_abandonedfactory_panel_console_modular_01_xk0ldeziy", new Vector3(bx0 + .7f, g, bz0 + 11.5f), 90, 1.4f);
            Place(root, "industrial_abandonedfactory_panel_console_modular_02_xk0lddhiy", new Vector3(bx0 + .7f, g, bz0 + 12.9f), 90, 1.4f);
            Place(root, "industrial_abandonedfactory_box_electrical_m_01_xesieav", new Vector3(ox - .25f, g + 1.4f, bz0 + 1.5f), -90, .8f, true);
            Place(root, "industrial_abandonedfactory_switch_electrical_s_xetubjw", new Vector3(ox - .25f, g + 1.3f, bz0 + 2.6f), -90, .35f, true);
            Place(root, "construction_barrel_viysfij", new Vector3(bx0 + 1.2f, g, bz1 - 3), 0, 1.0f);
            DepotMarks["moss"] = (lift + new Vector3(-1.2f, 0, -4.2f), 15);
            DepotMarks["driverA"] = (new Vector3(bx1 - 2.3f, g, d1 + 2.4f), -100);
            DepotMarks["driverB"] = (new Vector3(bx1 - 3.6f, g, d1 + 1.6f), 70);
            DepotMarks["smoker"] = (new Vector3(bx1 + 1.3f, g, d0 - 2.0f), 150);

            // ================================================================ DRESSING: the working depot
            {
                var crateM = Paint(M("Frame"), new Color(.16f, .2f, .15f), "Depot crate"); var palletM = Paint(M("PaintWhite"), new Color(.36f, .27f, .17f), "Depot pallet");
                var stencil = Paint(M("PaintWhite"), new Color(.62f, .6f, .55f), "Depot stencil");
                // workshop: a trench drain across the floor, its grate a hair proud of the slab
                float tz = bz0 + 9.4f;
                props.Box(dark, new Vector3(bx0 + 1, g - .02f, tz - .16f), new Vector3(ox - 1, g + .008f, tz + .16f));
                for (float x = bx0 + 1.05f; x < ox - 1.05f; x += .09f) props.Box(steel, new Vector3(x, g + .008f, tz - .15f), new Vector3(x + .035f, g + .016f, tz + .15f));
                // safety walkway: dashed yellow edges from the roller door to the office doorway
                for (float z = bz0 + .6f; z < pd1 + .2f; z += 1.0f) { props.Box(yellow, new Vector3(ox - 1.9f, g + .006f, z), new Vector3(ox - 1.78f, g + .014f, z + .6f)); props.Box(yellow, new Vector3(ox - .42f, g + .006f, z), new Vector3(ox - .3f, g + .014f, z + .6f)); }
                // pallets of parts along the east of the workshop, a pallet jack parked beside them
                void Pallet(Vector3 p, int crates, float yaw)
                {
                    var rot = Quaternion.Euler(0, yaw, 0);
                    void B(Material m, Vector3 lo, Vector3 hi)
                    {
                        var a = p + rot * lo; var b = p + rot * hi; props.Box(m, Vector3.Min(a, b), Vector3.Max(a, b));
                    }
                    for (int k = 0; k < 3; k++) B(palletM, new Vector3(-.6f, 0, -.5f + k * .45f), new Vector3(.6f, .1f, -.4f + k * .45f));
                    for (int k = 0; k < 7; k++) B(palletM, new Vector3(-.6f + k * .19f, .1f, -.5f), new Vector3(-.48f + k * .19f, .14f, .5f));
                    float y = .14f;
                    for (int c = 0; c < crates; c++)
                    {
                        float h = r.Range(.38f, .55f), w = r.Range(.45f, .58f);
                        foreach (float cx in new[] { -.3f, .3f }) if (c < 2 || cx < 0)
                        {
                            B(crateM, new Vector3(cx - w * .5f, y, -.42f), new Vector3(cx + w * .5f, y + h, .42f));
                            B(steel, new Vector3(cx - w * .5f - .01f, y + h * .45f, -.43f), new Vector3(cx + w * .5f + .01f, y + h * .55f, .43f));   // strap
                            B(stencil, new Vector3(cx - .12f, y + h * .6f, -.431f), new Vector3(cx + .12f, y + h * .82f, -.425f));                   // label
                        }
                        y += h;
                    }
                }
                Pallet(new Vector3(ox - 3.0f, g, bz1 - 2.0f), 3, 0); Pallet(new Vector3(ox - 4.4f, g, bz1 - 2.0f), 2, 0); Pallet(new Vector3(ox - 3.0f, g, bz1 - 3.4f), 1, 90);
                {   // pallet jack
                    var pj = new Vector3(ox - 5.8f, g, bz1 - 3.6f);
                    foreach (float dx in new[] { -.25f, .25f }) props.Box(steel, pj + new Vector3(dx - .08f, .04f, -.6f), pj + new Vector3(dx + .08f, .1f, .5f));
                    props.Box(red, pj + new Vector3(-.3f, .04f, .5f), pj + new Vector3(.3f, .35f, .75f));
                    props.Tube(dark, new List<Vector3> { pj + new Vector3(0, .35f, .65f), pj + new Vector3(0, 1.15f, 1.0f) }, .02f, 6);
                    props.Box(dark, pj + new Vector3(-.15f, 1.12f, .97f), pj + new Vector3(.15f, 1.18f, 1.03f));
                }
                // a red sprinkler main and grey conduit run round the workshop walls on brackets; cable tray above the bench
                float py = g + 3.6f;
                props.Tube(red, new List<Vector3> { new(bx0 + .35f, py, bz0 + .5f), new(bx0 + .35f, py, bz1 - .35f), new(ox - .35f, py, bz1 - .35f) }, .08f, 10);
                props.Tube(steel, new List<Vector3> { new(bx0 + .22f, py + .3f, bz0 + .5f), new(bx0 + .22f, py + .3f, bz1 - .22f), new(ox - .35f, py + .3f, bz1 - .22f) }, .03f, 6);
                for (float z = bz0 + 1; z < bz1 - .5f; z += 2.5f) props.Box(steel, new Vector3(bx0 + .06f, py - .1f, z - .03f), new Vector3(bx0 + .45f, py - .06f, z + .03f));
                for (float x = bx0 + 1; x < ox - .5f; x += 2.5f) props.Box(steel, new Vector3(x - .03f, py - .1f, bz1 - .45f), new Vector3(x + .03f, py - .06f, bz1 - .06f));
                // painted band and a big stencilled unit number on the workshop walls, worn at the bottom
                var band = Paint(M("PaintRed"), new Color(.42f, .05f, .04f), "Depot band");
                props.Box(band, new Vector3(bx0 + .06f, g + 1.3f, bz0 + .3f), new Vector3(bx0 + .075f, g + 1.48f, bz1 - .3f));
                props.Box(band, new Vector3(bx0 + .3f, g + 1.3f, bz1 - .075f), new Vector3(ox - .1f, g + 1.48f, bz1 - .06f));
                Digit7(props, stencil, new Vector3(bx0 + .08f, g + 1.9f, bz0 + 3.0f), Vector3.forward, Vector3.up, 1.5f, 0, false, Vector3.right);
                Digit7(props, stencil, new Vector3(bx0 + .08f, g + 1.9f, bz0 + 4.1f), Vector3.forward, Vector3.up, 1.5f, 3, false, Vector3.right);
                Decal(root, "decal_grime", new Vector3(bx0 + .06f, g + .6f, bz0 + 8), Vector3.right, 6f, 0, .7f, 1.4f);
                Decal(root, "decal_grime", new Vector3(bx0 + .06f, g + .6f, bz0 + 16), Vector3.right, 6f, 180, .7f, 1.4f);
                Decal(root, "decal_grime", new Vector3(bx0 + 6, g + .6f, bz1 - .06f), Vector3.back, 6f, 0, .7f, 1.4f);
                // office: the same red band at dado height and a stencilled DISPATCH number behind Vell
                props.Box(band, new Vector3(ox + .2f, g + 1.22f, bz1 - .075f), new Vector3(bx1 - .06f, g + 1.3f, bz1 - .06f));
                Digit7(props, stencil, new Vector3(bx1 - 3.4f, g + 2.2f, bz1 - .065f), Vector3.right, Vector3.up, 1.1f, 0, false, Vector3.back);
                Digit7(props, stencil, new Vector3(bx1 - 2.6f, g + 2.2f, bz1 - .065f), Vector3.right, Vector3.up, 1.1f, 1, false, Vector3.back);
                // yard: wheel stops at the back of each bay, a dashed lane to the gate, a trench drain across the gate
                for (int k = 0; k < 7; k++)
                {
                    float bz = z0 + 4 + k * 3.4f + 1.7f;
                    props.Box(Paint(M("Wall_concrete"), new Color(.55f, .55f, .52f), "Wheel stop"), new Vector3(x1 - 4 - 6.4f + .3f, g, bz - .9f), new Vector3(x1 - 4 - 6.4f + .5f, g + .14f, bz + .9f));
                    props.Box(yellow, new Vector3(x1 - 4 - 6.4f + .3f, g + .14f, bz - .9f), new Vector3(x1 - 4 - 6.4f + .5f, g + .15f, bz - .5f));
                }
                for (float x = bx1 + 4; x < x1 - 11; x += 1.6f) props.Box(yellow, new Vector3(x, g + .006f, DepotCabSpot.z - .06f), new Vector3(x + .9f, g + .014f, DepotCabSpot.z + .06f));
                props.Box(dark, new Vector3(x1 - 2.2f, g - .02f, depotGate0 + .3f), new Vector3(x1 - 1.85f, g + .008f, depotGate1 - .3f));
                for (float z = depotGate0 + .35f; z < depotGate1 - .35f; z += .09f) props.Box(steel, new Vector3(x1 - 2.19f, g + .008f, z), new Vector3(x1 - 1.86f, g + .016f, z + .035f));
            }

            // ================================================================ KIT PIECES (when the kit is built)
            {
                // a holographic city table in the office: Vell plans the night over it
                Kit("MTM_PropHologramMap_A", new Vector3(ox + 6.2f, g, bz1 - 8.4f), 0, root, 5.0f);
                RecordLight(new Vector3(ox + 6.2f, g + 2.2f, bz1 - 8.4f), Vector3.zero, new Color(.3f, .8f, 1f), 7, 900, 0);
                // the workshop diagnostics terminal, and an arcade cabinet the drivers feed on their break
                Kit("SciFiTerminal", new Vector3(bx0 + 1.0f, g, bz0 + 17.5f), 90, root);
                RecordLight(new Vector3(bx0 + 1.8f, g + 1.4f, bz0 + 17.5f), Vector3.zero, new Color(.35f, .9f, 1f), 4, 260, 0);
                Kit("CBD_PropArcadeMachine_D", new Vector3(ox + .9f, g, bz0 + 16.6f), 90, root);
                RecordLight(new Vector3(ox + 1.8f, g + 1.6f, bz0 + 16.6f), Vector3.zero, new Color(1f, .3f, .55f), 4, 300, 0);
                // spares and power in the workshop, tanks in the yard
                Kit("MTM_PropCrate_A", new Vector3(ox - 7.2f, g, bz1 - 1.6f), 0, root);
                Kit("MTM_PropCrate_A", new Vector3(ox - 8.6f, g, bz1 - 1.7f), 12, root);
                Kit("MTM_PropTanks_B", new Vector3(x0 + 3.2f, g, z0 + 18f), 90, root);
                Kit("MTM_PropGenerator_A", new Vector3(bx0 + 1.6f, g, bz0 + 4.6f), 90, root);
                Kit("MTM_PropKiosk_A", new Vector3(bx1 + 1.0f, g, d0 - 3.6f), 270, root);
            }

            // ---- bake
            var shellGo = shell.Bake("Depot shell", root, true, true); shellGo.layer = 10;
            if (shellGo.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) shellGo.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            var propGo = props.Bake("Depot props", root, true, true); propGo.layer = 10;
            if (propGo.TryGetComponent<MeshFilter>(out var pmf) && pmf.sharedMesh) propGo.AddComponent<MeshCollider>().sharedMesh = pmf.sharedMesh;
            thin.Bake("Depot fine detail", root, false);
            glow.Bake("Depot glow", root, false);

            Sign(root, new Vector3(bx1 + .45f, roof - 1.4f, (bz0 + bz1) * .5f + 3), Quaternion.LookRotation(Vector3.left));
            Sign(root, new Vector3((bx0 + bx1) * .5f + 5, roof - 1.4f, bz0 - .45f), Quaternion.LookRotation(Vector3.forward));

            var board = new GameObject("Job board"); board.transform.SetParent(root, false); board.transform.position = new Vector3(ox + .6f, g + 2.2f, jz);
            var bc = board.AddComponent<BoxCollider>(); bc.size = new Vector3(.6f, 2f, 5.4f); bc.isTrigger = true;
            DepotBoard = board.AddComponent<Interactable>(); DepotBoard.prompt = "Tonight's board"; DepotBoard.active = false;

            DepotSpawn = new Vector3(bx1 - 2.0f, g + .02f, d1 + .3f); DepotSpawnYaw = 300;
            shelters.Add(new Bounds(new Vector3((bx0 + bx1) * .5f, g + H * .5f, (bz0 + bz1) * .5f), new Vector3(bx1 - bx0, H, bz1 - bz0)));
        }

        /// <summary>A textured rectangle facing `n` (the side a viewer stands on), u left→right and v bottom→top as seen.</summary>
        static void Panel(MeshBuilder mb, Material m, Vector3 c, Vector3 n, float w, float h)
        {
            var up = Mathf.Abs(n.y) > .9f ? Vector3.forward : Vector3.up; var right = Vector3.Cross(up, -n).normalized;
            Vector3 bl = c - right * w * .5f - up * h * .5f, br = c + right * w * .5f - up * h * .5f, tr = c + right * w * .5f + up * h * .5f, tl = c - right * w * .5f + up * h * .5f;
            mb.Quad(m, bl, br, tr, tl, Vector2.zero, new Vector2(1, 0), Vector2.one, new Vector2(0, 1));
        }
        static List<Vector3> Circle(Vector3 c, float rad, int n) { var l = new List<Vector3>(); for (int k = 0; k <= n; k++) { float a = k * Mathf.PI * 2 / n; l.Add(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rad); } return l; }

        /// <summary>A decal laid onto a surface whose outward normal is `normal`.</summary>
        void Decal(Transform root, string key, Vector3 at, Vector3 normal, float size, float spin, float fade = 1, float height = -1)
        {
            var m = DepotDecal(key); if (!m) return;
            var go = new GameObject(key); go.SetActive(false); go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(at + normal * .25f, Quaternion.LookRotation(-normal, Mathf.Abs(normal.y) > .9f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, spin));
            var dp = go.AddComponent<DecalProjector>(); dp.material = m; dp.size = new Vector3(size, height > 0 ? height : size, .6f); dp.fadeFactor = fade; dp.drawDistance = 80;
            go.SetActive(true);
        }

        /// <summary>A scanned prop from Resources/Megascans, scaled to `size` metres across and stood on `at`.</summary>
        void Place(Transform root, string folder, Vector3 at, float yaw, float size, bool wall = false)
        {
            var all = Resources.LoadAll<GameObject>("Megascans/" + folder); if (all.Length == 0) return;
            var go = Instantiate(all[0], root); go.name = folder;
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds);
            float s = size / Mathf.Max(.01f, Mathf.Max(b.size.x, b.size.z, wall ? b.size.y : 0)); go.transform.localScale *= s;
            b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds);
            go.transform.position += new Vector3(at.x - b.center.x, (wall ? at.y - b.center.y : at.y - b.min.y), at.z - b.center.z);
            foreach (var rr in rs) rr.gameObject.layer = 10;
            if (!go.GetComponentInChildren<Collider>()) { var bc = go.AddComponent<BoxCollider>(); b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds); bc.center = go.transform.InverseTransformPoint(b.center); bc.size = Vector3.Scale(b.size, new Vector3(1 / go.transform.lossyScale.x, 1 / go.transform.lossyScale.y, 1 / go.transform.lossyScale.z)); }
        }

        /// <summary>The roof sign: a lit box with the depot's name on a world-space canvas.</summary>
        void Sign(Transform root, Vector3 at, Quaternion facing)
        {
            var go = new GameObject("Depot sign"); go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(at, facing);
            var mb = new MeshBuilder();
            mb.Box(M("Fascia"), new Vector3(-6.4f, -1.3f, -.25f), new Vector3(6.4f, 1.3f, .05f));
            var body = mb.Bake("Sign body", go.transform, true); body.layer = 12;
            var glow = new MeshBuilder(); glow.Box(M("SigRed"), new Vector3(-6.3f, -1.25f, .05f), new Vector3(6.3f, -1.15f, .08f)); glow.Box(M("SigRed"), new Vector3(-6.3f, 1.15f, .05f), new Vector3(6.3f, 1.25f, .08f));
            var gl = glow.Bake("Sign glow", go.transform, false); Mats.Emit(gl.GetComponent<MeshRenderer>(), 0, new Color(1, .14f, .1f) * 1400);
            var cv = new GameObject("Sign text", typeof(RectTransform), typeof(Canvas)); cv.transform.SetParent(go.transform, false);
            var canvas = cv.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cv.transform; rt.sizeDelta = new Vector2(1240, 250); rt.localScale = Vector3.one * .01f; rt.localPosition = new Vector3(0, 0, .09f); rt.localRotation = Quaternion.Euler(0, 180, 0);
            Text T(string s, int size, Color c, float y)
            {
                var tg = new GameObject("t", typeof(RectTransform)); tg.transform.SetParent(cv.transform, false);
                var tx = tg.AddComponent<Text>(); tx.text = s; tx.font = UI.Disp ? UI.Disp : UI.BodyB; tx.fontSize = size; tx.color = c; tx.alignment = TextAnchor.MiddleCenter;
                tx.horizontalOverflow = HorizontalWrapMode.Overflow; var rr = (RectTransform)tg.transform; rr.sizeDelta = new Vector2(1240, size * 1.3f); rr.anchoredPosition = new Vector2(0, y); return tx;
            }
            T("MOSS & DAUGHTERS", 130, new Color(1f, .93f, .86f), 30);
            T("DISPATCH  ·  NIGHT CABS  ·  24H", 46, new Color(1f, .36f, .31f), -78);
            RecordLight(at + facing * Vector3.forward * 2.5f, Vector3.zero, new Color(1f, .4f, .32f), 16, 3000, 0);
        }
    }

    /// <summary>Something you can use on foot: look at it within reach and press interact.</summary>
    public class Interactable : MonoBehaviour
    {
        public string prompt = "Use"; public string who; public System.Action onUse; public bool active = true;
        /// <summary>When above zero, usable from anywhere within this many metres, aimed at or not (big things like the cab).</summary>
        public float reach;
        public static readonly System.Collections.Generic.List<Interactable> Near = new();
        void OnEnable() { if (!Near.Contains(this)) Near.Add(this); }
        void OnDisable() { Near.Remove(this); }
    }
}
