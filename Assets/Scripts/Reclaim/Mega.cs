using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NightShift;

namespace Reclaim
{
    /// <summary>
    /// Megastructures. A handful of city blocks are cleared and rebuilt as arcology towers that rise 250-520 m straight
    /// out of the street grid (stacked cantilevered "tray" blocks with roof gardens, brutalist slab blocks with deep
    /// balcony grids, ringed spires), and a ring of the same stands beyond the district edge, flanking the avenues so
    /// every street ends in a wall of towers fading into the haze. Built from the game's own concrete/window/leaf
    /// materials; each tower is lit, overgrown, signed and carries giant campaign screens.
    /// </summary>
    public static class Mega
    {
        static readonly Dictionary<int,Mesh> collisionPrisms = new();
        static Material con, dark, trim, metal, glass, shop, leaves, beacon, roof, brick, render;
        static Material[] wins;
        static Material[] ads = new Material[6];
        static MeshBuilder mb, glow, leaf; static Vines vines; static Transform root; static City city; static Rng r;
        const float P = City.P, Road = City.Road, Walk = City.Walk;

        public static IEnumerator Build(City c, Transform parent, Rng rng)
        {
            city = c; r = rng; root = new GameObject("Megastructures").transform; root.SetParent(parent, false);
            con = K.M("Wall_concrete"); dark = K.M("Dark"); trim = K.M("Trim"); metal = K.M("Metal"); glass = K.M("Curtain"); shop = K.M("ShopGlass");
            leaves = K.M("Leaves"); beacon = K.M("Aircraft"); roof = K.M("Roof"); brick = K.M("Wall_brick"); render = K.M("Wall_render");
            wins = new[] { K.M("WinLitWarm"), K.M("WinLitWarm"), K.M("WinLit"), K.M("WinDim"), K.M("WinDim"), K.M("WinLitCool") };
            for (int i = 0; i < 6; i++) if (ads[i] == null) ads[i] = AdMaterial(i);
            mb = new MeshBuilder(); glow = new MeshBuilder(); leaf = new MeshBuilder(); vines = new Vines(new Rng(r.Range(1, 99999)));

            // --- towers rising out of the grid
            var picks = new List<Vector2Int> { new(1, 5), new(0, 8), new(3, 10), new(4, 3), new(8, 9), new(9, 5), new(10, 10), new(5, 7), new(11, 2), new(2, 1) };
            int style = r.Range(0, 3);
            foreach (var b in picks)
            {
                if (b.x >= c.nx || b.y >= c.nz || c.SkylineParcel(b.x, b.y) || City.Reserved(b.x, b.y) || b == City.DepotBlock) continue;
                ClearBlock(b.x, b.y);
                var center = new Vector3((b.x + .5f) * P, 0, (b.y + .5f) * P);
                float lotHalf = P * .5f - Road - Walk;
                Tower(center, lotHalf, r.Range(250f, 520f), style++ % 3, true);
                Flush(false); yield return null;
            }

            // --- the ring beyond the edge: towers flanking every avenue's vanishing point, then fill
            var placed = new List<Vector3>();
            bool Free(Vector3 p, float rad) { foreach (var q in placed) if ((q - p).sqrMagnitude < rad * rad) return false; return true; }
            bool OffLines(float lateral) { foreach (float L in new[] { 2 * P, 7 * P, 3 * P, 6 * P, 10 * P, 9 * P, City.SpineLine * P }) if (Mathf.Abs(lateral - L) < 34) return false; return true; }
            for (int side = 0; side < 4; side++)
            {
                int n = side % 2 == 0 ? c.nx : c.nz; float far = side % 2 == 0 ? c.SizeZ : c.SizeX;
                for (int a = 0; a <= n; a++)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        float lateral = a * P + (k == 0 ? -1 : 1) * r.Range(48f, 80f);
                        if (!OffLines(lateral)) continue;
                        float d = NightShift.Wilds.World.Planned != null ? r.Range(120f, 200f) : r.Range(150f, 820f);
                        Vector3 p = side switch
                        {
                            0 => new Vector3(lateral, 0, far + d),
                            1 => new Vector3(far + d, 0, lateral),
                            2 => new Vector3(lateral, 0, -d),
                            _ => new Vector3(-d, 0, lateral),
                        };
                        if (!Free(p, 130)) continue;
                        placed.Add(p);
                        Tower(p, r.Range(34f, 58f), r.Range(220f, 600f) * (d > 500 ? 1.15f : 1f), r.Weighted(new[] { 5f, 3f, 1.4f }), false);
                    }
                }
                Flush(false); yield return null;
            }
            Flush(true);
            Debug.Log("[Reclaim] megastructures: " + (picks.Count + placed.Count));
        }

        static void Flush(bool force)
        {
            int at = force ? 0 : 350000;
            K.Flush(mb, "Megastructure", root, true, at);
            K.Flush(glow, "MegaLights", root, false, at);
            K.Flush(leaf, "MegaGarden", root, false, at);
            if (vines.Verts > (force ? 0 : 200000)) { var g = vines.Bake(root, "Bloom"); }
        }

        static Material AdMaterial(int id)
        {
            var path = System.IO.Path.Combine(Application.streamingAssetsPath, "Campaign" + id + ".png");
            var m = new Material(K.M("Sign")) { name = "MegaAd" + id };
            if (System.IO.File.Exists(path))
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true); tex.LoadImage(System.IO.File.ReadAllBytes(path), true);
                tex.filterMode = FilterMode.Trilinear; tex.anisoLevel = 8; tex.wrapMode = TextureWrapMode.Clamp;
                m.SetTexture("_BaseColorMap", tex); m.SetTexture("_EmissiveColorMap", tex);
            }
            m.SetColor("_EmissiveColor", Color.white * 22f);
            return m;
        }

        /// <summary>Remove the buildings standing inside a block's lot (their meshes, lights and colliders).</summary>
        static void ClearBlock(int i, int j)
        {
            // everything that mostly stands on the lot goes: buildings with their balconies, signs, vines and lights.
            // (anything left half-inside would share faces with the podium and z-fight)
            float x0 = i * P + Road + Walk - .6f, x1 = (i + 1) * P - Road - Walk + .6f, z0 = j * P + Road + Walk - .6f, z1 = (j + 1) * P - Road - Walk + .6f;
            float lotArea = (x1 - x0) * (z1 - z0);
            float Share(Bounds b)
            {
                float ox = Mathf.Max(0, Mathf.Min(b.max.x, x1) - Mathf.Max(b.min.x, x0)), oz = Mathf.Max(0, Mathf.Min(b.max.z, z1) - Mathf.Max(b.min.z, z0));
                float area = Mathf.Max(.01f, b.size.x * b.size.z); return ox * oz / area;
            }
            bool Doomed(Bounds b) => b.size.x * b.size.z < lotArea * 2.2f && b.center.x > x0 && b.center.x < x1 && b.center.z > z0 && b.center.z < z1 && Share(b) > .45f;
            int gone = 0;
            // the game culls scenery beyond 300 m by toggling renderer.enabled, so distant buildings look "off" here and would
            // pop back inside the podium later (that was the flickering). Deactivate the objects instead: culling can't revive those.
            foreach (var mr in city.GetComponentsInChildren<Renderer>(true)) if (!mr.transform.IsChildOf(root.parent) && mr.gameObject.activeSelf && Doomed(mr.bounds) && mr.GetComponentInChildren<Light>(true) == null) { mr.gameObject.SetActive(false); gone++; }
            foreach (var col in city.GetComponentsInChildren<Collider>(true)) if (!col.transform.IsChildOf(root.parent) && Doomed(col.bounds)) col.enabled = false;
            foreach (var l in city.GetComponentsInChildren<Light>(true)) { var p = l.transform.position; if (p.x > x0 && p.x < x1 && p.z > z0 && p.z < z1 && p.y > 1) l.enabled = false; }
            city.buildings.RemoveAll(b => Doomed(b));
            // report anything solid still poking into the lot
            float m = 2f; var inner = new Bounds(new Vector3((x0 + x1) / 2, 30, (z0 + z1) / 2), new Vector3(x1 - x0 - 2 * m, 60, z1 - z0 - 2 * m));
            int left = 0; string names = "";
            foreach (var mr in city.GetComponentsInChildren<Renderer>(true)) if (!mr.transform.IsChildOf(root.parent) && mr.gameObject.activeInHierarchy && mr.bounds.Intersects(inner) && mr.bounds.size.x * mr.bounds.size.z < lotArea * 2.2f) { left++; if (names.Length < 200) names += mr.name + " "; }
            Debug.Log($"[Reclaim] cleared block {i},{j}: {gone} removed, {left} still intruding {names}");
        }

        // ------------------------------------------------------------------ tower kit

        /// <summary>A facade: floor bands of dark glazing, lit windows in bays, optional floor-slab lines and fins.</summary>
        /// <summary>A lit window showing one room of the game's 4x4 interiors atlas.</summary>
        static void Cell(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int k = r.Range(0, 16); float u = (k % 4) * .25f, v = (k / 4) * .25f; const float e = .01f;
            glow.Quad(m, a, b, c, d, new Vector2(u + e, v + e), new Vector2(u + .25f - e, v + e), new Vector2(u + .25f - e, v + .25f - e), new Vector2(u + e, v + .25f - e));
        }
        static void Facade(Vector3 o, Vector3 u, Vector3 n, float width, float y0, float y1, float lit, bool detail, float floorH = 3.5f)
        {
            int bays = Mathf.Max(1, Mathf.RoundToInt(width / 3.3f)); float bay = width / bays;
            var wm = wins[r.Range(0, wins.Length)];
            for (float y = y0 + .9f; y + floorH * .7f < y1; y += floorH)
            {
                var a = o + n * .1f + Vector3.up * y; var b = a + u * width;
                mb.Quad(dark, a, b, b + Vector3.up * (floorH * .62f), a + Vector3.up * (floorH * .62f), Vector2.zero, new Vector2(width, 0), new Vector2(width, 2), new Vector2(0, 2));
                for (int k = 0; k < bays; k++)
                {
                    if (!r.Chance(lit)) continue;
                    var p = a + n * .08f + u * (k * bay + bay * .1f) + Vector3.up * .15f; var q = p + u * (bay * .8f);
                    var m = r.Chance(.85f) ? wm : wins[r.Range(0, wins.Length)];
                    Cell(m, p, q, q + Vector3.up * (floorH * .45f), p + Vector3.up * (floorH * .45f));
                }
                if (detail)
                {
                    var s0 = o + Vector3.up * (y - .9f) - n * .02f; var s1 = s0 + u * width + n * .55f + Vector3.up * .32f;
                    mb.Box(con, Vector3.Min(s0, s1), Vector3.Max(s0, s1), 0);
                }
            }
            if (detail)
                for (int k = 0; k <= bays; k += 2)
                {
                    var p0 = o + u * (k * bay) - u * .25f + Vector3.up * y0; var p1 = p0 + u * .5f + n * .8f + Vector3.up * (y1 - y0);
                    mb.Box(con, Vector3.Min(p0, p1), Vector3.Max(p0, p1), 4 | 8);
                }
        }

        /// <summary>Box block with facades on all four sides (centre c on the floor, half sizes hx/hz).</summary>
        static void PrismCollider(Vector3 c,float radius,float bottom,float top,int sides)
        {
            if (!collisionPrisms.TryGetValue(sides,out var mesh) || !mesh)
            {
                var shape=new MeshBuilder();
                K.Prism(shape,con,Vector3.zero,1,0,1,sides);
                var proxy=shape.Bake("Tower collision profile",root,false,true);
                mesh=proxy.GetComponent<MeshFilter>().sharedMesh;
                proxy.GetComponent<MeshRenderer>().enabled=false;
                UnityEngine.Object.Destroy(proxy);
                collisionPrisms.Add(sides,mesh);
            }
            var solid=new GameObject("Tower prism");
            solid.layer=10;
            solid.transform.SetParent(root,false);
            solid.transform.localPosition=new Vector3(c.x,bottom,c.z);
            solid.transform.localScale=new Vector3(radius,top-bottom,radius);
            var collision=solid.AddComponent<MeshCollider>();
            collision.convex=true;
            collision.sharedMesh=mesh;
        }

        static void Block(Vector3 c, float hx, float hz, float y0, float y1, float lit, bool detail, Material wall = null)
        {
            mb.Box(wall ?? con, new Vector3(c.x - hx, y0, c.z - hz), new Vector3(c.x + hx, y1, c.z + hz));
            Facade(new Vector3(c.x - hx, 0, c.z - hz), Vector3.right, Vector3.back, hx * 2, y0, y1, lit, detail);
            Facade(new Vector3(c.x + hx, 0, c.z - hz), Vector3.forward, Vector3.right, hz * 2, y0, y1, lit, detail);
            Facade(new Vector3(c.x + hx, 0, c.z + hz), Vector3.left, Vector3.forward, hx * 2, y0, y1, lit, detail);
            Facade(new Vector3(c.x - hx, 0, c.z + hz), Vector3.back, Vector3.left, hz * 2, y0, y1, lit, detail);
        }

        /// <summary>A roof garden: shrubs along the edge, a few trees, shacks, and vines curtaining over the sides.</summary>
        static void Garden(Vector3 c, float hx, float hz, float y, bool near)
        {
            // parapet
            mb.Box(con, new Vector3(c.x - hx, y, c.z - hz), new Vector3(c.x + hx, y + 1.1f, c.z - hz + .4f));
            mb.Box(con, new Vector3(c.x - hx, y, c.z + hz - .4f), new Vector3(c.x + hx, y + 1.1f, c.z + hz));
            mb.Box(con, new Vector3(c.x - hx, y, c.z - hz + .4f), new Vector3(c.x - hx + .4f, y + 1.1f, c.z + hz - .4f));
            mb.Box(con, new Vector3(c.x + hx - .4f, y, c.z - hz + .4f), new Vector3(c.x + hx, y + 1.1f, c.z + hz - .4f));
            float per = 2 * (hx + hz);
            int bushes = Mathf.RoundToInt(per / (near ? 3.2f : 5.5f));
            for (int k = 0; k < bushes; k++)
            {
                float t = r.Range(0f, per); Vector3 p;
                if (t < 2 * hx) p = new Vector3(c.x - hx + t, y, c.z - hz + 1.4f);
                else if (t < 2 * hx + 2 * hz) p = new Vector3(c.x + hx - 1.4f, y, c.z - hz + (t - 2 * hx));
                else if (t < 4 * hx + 2 * hz) p = new Vector3(c.x + hx - (t - 2 * hx - 2 * hz), y, c.z + hz - 1.4f);
                else p = new Vector3(c.x - hx + 1.4f, y, c.z + hz - (t - 4 * hx - 2 * hz));
                float s = r.Range(2.2f, 4.6f);
                K.Bush(leaf, leaves, p + Vector3.up * s * .45f, s, r, near ? 10 : 6);
            }
            int trees = Mathf.RoundToInt(hx * hz / 120f);
            for (int k = 0; k < trees; k++)
            {
                var p = new Vector3(c.x + r.Range(-hx + 3, hx - 3), y, c.z + r.Range(-hz + 3, hz - 3)); float h = r.Range(5f, 11f);
                mb.Tube(K.M("Vine"), new[] { p, p + Vector3.up * h * .5f + new Vector3(r.Range(-.6f, .6f), 0, r.Range(-.6f, .6f)), p + Vector3.up * h }, .22f, 5);
                K.Bush(leaf, leaves, p + Vector3.up * h, r.Range(4.5f, 8f), r, near ? 22 : 10, .55f);
            }
            int shacks = r.Range(0, 4);
            for (int k = 0; k < shacks; k++)
            {
                float w = r.Range(3f, 7f), d = r.Range(3f, 6f), h = r.Range(2.6f, 3.4f);
                var p = new Vector3(c.x + r.Range(-hx + w, hx - w), y, c.z + r.Range(-hz + d, hz - d));
                mb.Box(r.Chance(.5f) ? K.M("Wall_metal") : brick, new Vector3(p.x - w / 2, y, p.z - d / 2), new Vector3(p.x + w / 2, y + h, p.z + d / 2));
                if (r.Chance(.7f)) Cell(wins[r.Range(0, 3)], new Vector3(p.x - .6f, y + 1, p.z - d / 2 - .03f), new Vector3(p.x + .6f, y + 1, p.z - d / 2 - .03f), new Vector3(p.x + .6f, y + 2, p.z - d / 2 - .03f), new Vector3(p.x - .6f, y + 2, p.z - d / 2 - .03f));
            }
            // curtains of the Bloom pouring over the edges
            if (near || r.Chance(.5f))
            {
                float len = near ? 16 : 10;
                if (r.Chance(.7f)) vines.Curtain(new Vector3(c.x - hx + 1, y + .8f, c.z - hz - .2f), new Vector3(c.x + hx - 1, y + .8f, c.z - hz - .2f), r.Range(4f, len), Vector3.back, near ? .55f : .25f);
                if (r.Chance(.7f)) vines.Curtain(new Vector3(c.x + hx + .2f, y + .8f, c.z - hz + 1), new Vector3(c.x + hx + .2f, y + .8f, c.z + hz - 1), r.Range(4f, len), Vector3.right, near ? .55f : .25f);
                if (r.Chance(.7f)) vines.Curtain(new Vector3(c.x + hx - 1, y + .8f, c.z + hz + .2f), new Vector3(c.x - hx + 1, y + .8f, c.z + hz + .2f), r.Range(4f, len), Vector3.forward, near ? .55f : .25f);
                if (r.Chance(.7f)) vines.Curtain(new Vector3(c.x - hx - .2f, y + .8f, c.z + hz - 1), new Vector3(c.x - hx - .2f, y + .8f, c.z - hz + 1), r.Range(4f, len), Vector3.left, near ? .55f : .25f);
            }
        }

        /// <summary>Underside of a cantilever: deep beams and a few downlights.</summary>
        static void Underside(Vector3 c, float hx, float hz, float y)
        {
            for (float x = -hx + 2; x < hx - 1; x += 6) mb.Box(dark, new Vector3(c.x + x - .5f, y - 1.6f, c.z - hz + .5f), new Vector3(c.x + x + .5f, y, c.z + hz - .5f), 8);
            for (int k = 0; k < 6; k++)
            {
                var p = new Vector3(c.x + r.Range(-hx + 2, hx - 2), y - .02f, c.z + r.Range(-hz + 2, hz - 2));
                glow.Quad(wins[1], p + new Vector3(-.6f, 0, -.6f), p + new Vector3(-.6f, 0, .6f), p + new Vector3(.6f, 0, .6f), p + new Vector3(.6f, 0, -.6f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
        }

        static void Billboard(Vector3 mid, Vector3 n, float w)
        {
            var u = Vector3.Cross(Vector3.up, n).normalized; float h = w * .5f;
            int id = r.Range(0, 6), frame = r.Range(0, 24);
            float fu = frame % 4 * .25f, fv = (5 - frame / 4) / 6f;
            var p = mid + n * .6f;
            glow.Quad(ads[id], p - u * w / 2 - Vector3.up * h / 2, p + u * w / 2 - Vector3.up * h / 2, p + u * w / 2 + Vector3.up * h / 2, p - u * w / 2 + Vector3.up * h / 2,
                new Vector2(fu + .248f, fv + .003f), new Vector2(fu + .002f, fv + .003f), new Vector2(fu + .002f, fv + .1636f), new Vector2(fu + .248f, fv + .1636f));
            var lo = mid - u * (w / 2 + .5f) - Vector3.up * (h / 2 + .5f); var hi = mid + u * (w / 2 + .5f) + Vector3.up * (h / 2 + .5f) + n * .5f;
            mb.Box(metal, Vector3.Min(lo, hi), Vector3.Max(lo, hi));
        }

        static void Crown(Vector3 c, float y, float half)
        {
            int n = r.Range(1, 4);
            for (int k = 0; k < n; k++)
            {
                var p = new Vector3(c.x + r.Range(-half * .6f, half * .6f), y, c.z + r.Range(-half * .6f, half * .6f)); float h = r.Range(12f, 55f);
                mb.Tube(metal, new[] { p, p + Vector3.up * h }, r.Range(.3f, .9f), 6);
                glow.Box(beacon, p + new Vector3(-.5f, h, -.5f), p + new Vector3(.5f, h + 1, .5f));
            }
            for (int k = 0; k < 3; k++)
            {
                float w = r.Range(4f, 10f), d = r.Range(4f, 10f), h = r.Range(3f, 8f);
                var p = new Vector3(c.x + r.Range(-half + w, half - w), y, c.z + r.Range(-half + d, half - d));
                mb.Box(con, new Vector3(p.x - w / 2, y, p.z - d / 2), new Vector3(p.x + w / 2, y + h, p.z + d / 2));
            }
        }

        static void Tower(Vector3 c, float lotHalf, float H, int style, bool inCity)
        {
            float y = 0; bool near = inCity;
            if (inCity)
            {
                // podium filling the lot: shopfronts at the foot, three floors over them
                float ph = r.Range(14f, 22f);
                mb.Box(con, new Vector3(c.x - lotHalf, 0, c.z - lotHalf), new Vector3(c.x + lotHalf, ph, c.z + lotHalf));
                for (int f = 0; f < 4; f++)
                {
                    var n = f == 0 ? Vector3.back : f == 1 ? Vector3.right : f == 2 ? Vector3.forward : Vector3.left;
                    var u = Vector3.Cross(Vector3.up, n); var o = c + n * (lotHalf + .05f) - u * lotHalf;
                    for (float s = 1; s < lotHalf * 2 - 4; s += r.Range(6f, 11f))
                    {
                        float w = r.Range(3.5f, 6.5f); if (s + w > lotHalf * 2 - 1) break;
                        var a = o + u * s + Vector3.up * (City.Kerb + .2f); var b = a + u * w;
                        if (r.Chance(.6f)) glow.Quad(shop, a, b, b + Vector3.up * 3.3f, a + Vector3.up * 3.3f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); else Cell(wins[r.Range(0, 3)], a, b, b + Vector3.up * 3.3f, a + Vector3.up * 3.3f);
                        mb.Box(dark, Vector3.Min(a + Vector3.up * 3.4f - n * .02f, b + Vector3.up * 4.4f + n * .35f), Vector3.Max(a + Vector3.up * 3.4f - n * .02f, b + Vector3.up * 4.4f + n * .35f));
                    }
                    Facade(o, u, n, lotHalf * 2, 5.5f, ph - 1, .22f, true);
                }
                Garden(c, lotHalf, lotHalf, ph, true);
                K.Collider(root, new Vector3(c.x - lotHalf, 0, c.z - lotHalf), new Vector3(c.x + lotHalf, ph, c.z + lotHalf), "Podium");
                y = ph;
                // vines climbing the podium
                for (int k = 0; k < 6; k++) { var n = k % 4 == 0 ? Vector3.back : k % 4 == 1 ? Vector3.right : k % 4 == 2 ? Vector3.forward : Vector3.left; var u = Vector3.Cross(Vector3.up, n); vines.Ivy(c + n * (lotHalf + .02f) + u * r.Range(-lotHalf + 4, lotHalf - 4) + Vector3.up * City.Kerb, n, u, r.Range(5f, 12f), r.Range(8f, ph)); }
            }
            float core = lotHalf * r.Range(.5f, .66f);
            if (style == 0)
            {
                // stacked trays: a core carrying cantilevered blocks with gardens on their roofs
                float hx = core, hz = core * r.Range(.8f, 1.1f);
                while (y < H)
                {
                    float seg = r.Range(18f, 34f); seg = Mathf.Min(seg, H - y + 8);
                    Block(c, hx, hz, y, y + seg, .09f, near);
                    if(near) K.Collider(root,new Vector3(c.x-hx,y,c.z-hz),new Vector3(c.x+hx,y+seg,c.z+hz),"Tower core segment");
                    if (r.Chance(.12f)) Billboard(new Vector3(c.x, y + seg * .5f, c.z - hz), Vector3.back, Mathf.Min(hx * 1.5f, 34));
                    y += seg;
                    if (y > H - 10) break;
                    // the tray: a 2-4 storey block that overhangs the core, sometimes lopsided
                    float th = r.Range(7f, 15f);
                    float ex = hx + r.Range(5f, 16f), ez = hz + r.Range(5f, 16f);
                    var tc = c + new Vector3(r.Range(-4f, 4f), 0, r.Range(-4f, 4f));
                    Block(tc, ex, ez, y, y + th, .16f, near, r.Chance(.3f) ? render : con);
                    Underside(tc, ex, ez, y);
                    Garden(tc, ex, ez, y + th, near);
                    if (near) K.Collider(root, new Vector3(tc.x - ex, y, tc.z - ez), new Vector3(tc.x + ex, y + th, tc.z + ez), "Tray");
                    y += th;
                    hx *= r.Range(.9f, 1.02f); hz *= r.Range(.9f, 1.02f);
                }
                Crown(c, y, hx);

            }
            else if (style == 1)
            {
                // brutalist slab: a long block with a deep balcony grid, stepping back, ragged top
                bool alongX = r.Chance(.5f); float hl = lotHalf * r.Range(.8f, 1f), hs = lotHalf * r.Range(.3f, .45f);
                float hx = alongX ? hl : hs, hz = alongX ? hs : hl; H *= .75f;
                while (y < H)
                {
                    float seg = Mathf.Min(r.Range(40f, 90f), H - y);
                    Block(c, hx, hz, y, y + seg, .12f, true, r.Chance(.25f) ? render : con);
                    if(near) K.Collider(root,new Vector3(c.x-hx,y,c.z-hz),new Vector3(c.x+hx,y+seg,c.z+hz),"Tower slab segment");
                    if (r.Chance(.35f)) vines.Curtain(new Vector3(c.x - hx, y + seg, c.z - hz - .3f), new Vector3(c.x + hx, y + seg, c.z - hz - .3f), r.Range(8f, near ? 30f : 18f), Vector3.back, near ? .5f : .2f);
                    if (r.Chance(.2f)) Billboard(new Vector3(c.x, y + seg * .5f, c.z + hz), Vector3.forward, Mathf.Min(hx * 1.4f, 40));
                    y += seg; if (y >= H - 2) break;
                    Garden(c, hx, hz, y, near);
                    hx *= r.Range(.82f, .97f); hz *= r.Range(.82f, .97f);
                }
                // broken crown: half-built floors, exposed columns
                for (int k = 0; k < 8; k++) { var p = new Vector3(c.x + r.Range(-hx, hx), y, c.z + r.Range(-hz, hz)); mb.Box(con, p - new Vector3(.6f, 0, .6f), p + new Vector3(.6f, r.Range(3f, 12f), .6f)); }
                Garden(c, hx, hz, y, near);

            }
            else
            {
                // ringed spire: an octagonal shaft with disc pods and a lit crown
                float rad = core * 1.05f; float ring = r.Range(45f, 90f);
                K.Prism(mb, con, c, rad, y, H, 8, false);
                for (int f = 0; f < 8; f++)
                {
                    float a = (f + .5f) * Mathf.PI * 2 / 8; var n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var u = Vector3.Cross(Vector3.up, n);
                    float side = 2 * rad * Mathf.Sin(Mathf.PI / 8); var o = c + n * rad * Mathf.Cos(Mathf.PI / 8) - u * side * .5f;
                    Facade(o, u, n, side, y, H, .08f, near);
                }
                for (float py = y + ring; py < H - 12; py += ring * r.Range(.8f, 1.3f))
                {
                    float pr = rad + r.Range(6f, 14f), ph = r.Range(6f, 11f);
                    K.Prism(mb, con, c, pr, py, py + ph, 12);
                    if(near) PrismCollider(c,pr,py,py+ph,12);
                    K.Prism(mb, dark, c, pr + .05f, py + ph * .3f, py + ph * .7f, 12, false);
                    for (int k = 0; k < 12; k++) if (r.Chance(.5f))
                    {
                        float a0 = k * Mathf.PI / 6 + .05f, a1 = (k + 1) * Mathf.PI / 6 - .05f; var p0 = c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * (pr + .1f); var p1 = c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * (pr + .1f);
                        Cell(wins[r.Range(0, wins.Length)], new Vector3(p1.x, py + ph * .35f, p1.z), new Vector3(p0.x, py + ph * .35f, p0.z), new Vector3(p0.x, py + ph * .65f, p0.z), new Vector3(p1.x, py + ph * .65f, p1.z));
                    }
                    for (int k = 0; k < (near ? 14 : 6); k++) { float a = r.Range(0f, 6.283f); K.Bush(leaf, leaves, c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (pr - 2) + Vector3.up * (py + ph + 1.4f), r.Range(2.5f, 4.5f), r, 6); }
                    if (r.Chance(.5f)) { float a = r.Range(0f, 6.283f); var n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); vines.Curtain(c + n * (pr + .3f) + Vector3.Cross(Vector3.up, n) * 6 + Vector3.up * (py + ph), c + n * (pr + .3f) - Vector3.Cross(Vector3.up, n) * 6 + Vector3.up * (py + ph), r.Range(6f, 14f), n, near ? .6f : .3f); }
                }
                Crown(c, H, rad * .8f);
                glow.Box(K.M("LampCool"), new Vector3(c.x - rad * .5f, H + 2, c.z - rad * .5f), new Vector3(c.x + rad * .5f, H + 2.6f, c.z + rad * .5f));
                if(near) PrismCollider(c,rad,y,H,8);
            }
            if (near) city.SpillLight(c + new Vector3(0, 24, -lotHalf - 6), new Color(1f, .55f, .3f), 40, 30000);
        }
    }
}
