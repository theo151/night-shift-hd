using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace NightShift.Wilds
{
    /// <summary>
    /// The land: an 8 x 8 km heightfield (2 m samples) centred on the district knot. The city sits on a flat apron; the
    /// ground rolls away into hills, stepped lava plateaus with cliff risers, a river valley ringing the knot, and a wall
    /// of mountains at the edge of the world. Roads are carved in afterwards; then it becomes a Unity Terrain with a
    /// six-layer height-blended splat.
    /// </summary>
    public sealed class Land
    {
        public const float Size = 8192f, Base = -60f, Height = 1400f;
        public const int Res = 4097, SplatRes = 2048;
        public const float Step = Size / (Res - 1);
        public static readonly Vector3 Center = new(516, 0, 516);
        public static readonly Vector3 Origin = new(516 - Size / 2, Base, 516 - Size / 2);
        public const float Apron = 776;          // half-size of the city's asphalt apron (city half + 260 m)

        public readonly float[] h = new float[Res * Res];
        public readonly Biome b; readonly int seed;
        public Terrain terrain;
        public float riverR0, riverPhase, passBearing = -99;

        public Land(Biome biome, int seed) { b = biome; this.seed = seed; riverR0 = 1760; riverPhase = (seed % 628) / 100f; }

        // ------------------------------------------------------------------ geometry helpers
        /// <summary>Signed distance (m) from the city's asphalt apron: negative inside it.</summary>
        public static float ApronDist(float x, float z)
        {
            float dx = Mathf.Abs(x - Center.x) - Apron, dz = Mathf.Abs(z - Center.z) - Apron;
            float ox = Mathf.Max(dx, 0), oz = Mathf.Max(dz, 0);
            return Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(dx, dz), 0);
        }
        public static bool OnApron(float x, float z) => ApronDist(x, z) <= 0;

        public float RiverRadius(float angle) => riverR0 + 230 * Mathf.Sin(3 * angle + riverPhase) + 120 * Mathf.Sin(5 * angle + 1.7f + riverPhase) + 70 * Noise.Perlin(Mathf.Cos(angle) * 1.6f, Mathf.Sin(angle) * 1.6f, seed + 77);
        public float RiverDist(float x, float z)
        {
            float dx = x - Center.x, dz = z - Center.z; float a = Mathf.Atan2(dz, dx);
            return Mathf.Abs(Mathf.Sqrt(dx * dx + dz * dz) - RiverRadius(a));
        }

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        static float Terrace(float v, float step)
        {
            float t = v / step, f = Mathf.Floor(t), fr = t - f;
            float riser = Smooth(.72f, 1f, fr);
            return (f + riser * .92f + fr * .08f) * step;
        }

        /// <summary>The raw landform at a point (before roads are cut in).</summary>
        public float Raw(float x, float z)
        {
            float cd = ApronDist(x, z);
            if (cd <= 0) return -.6f;
            float dcx = x - Center.x, dcz = z - Center.z, dc = Mathf.Sqrt(dcx * dcx + dcz * dcz);
            float qx = x + b.warp * Noise.Fbm(x / 1800f, z / 1800f, 3, seed + 1);
            float qz = z + b.warp * Noise.Fbm(x / 1800f + 40, z / 1800f - 20, 3, seed + 2);

            float hills = Noise.Fbm(qx / 1250f, qz / 1250f, 6, seed + 3) * 2f * b.hills;
            float ridge = (Noise.Ridged(qx / 1650f, qz / 1650f, 5, seed + 4) - .32f) * b.ridges * Smooth(450, 2300, cd);
            float v = hills + ridge;
            // lava plateaus: in some regions the ground steps in flat shelves with sheer risers
            float tm = Smooth(-.04f, .22f, Noise.Fbm(x / 2700f, z / 2700f, 2, seed + 5)) * b.terrace * Smooth(250, 900, cd);
            if (tm > 0) v = Mathf.Lerp(v, Terrace(v + 9, 24) - 9, tm);
            // the wall of mountains at the edge of the world, its foot wandering in and out
            float wander = 650 * Noise.Fbm(x / 2100f, z / 2100f, 2, seed + 8);
            float m = Smooth(2450 + wander, 3950 + wander * .5f, dc);
            if (passBearing > -50)
            {
                // a pass through the wall toward Halcyon Spire, so its tower stands in the notch on the horizon
                float ang = Mathf.Atan2(dcx, dcz), da = Mathf.DeltaAngle(ang * Mathf.Rad2Deg, passBearing * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                m *= 1 - .82f * Mathf.Exp(-(da * da) / (.16f * .16f));
            }
            if (m > 0) v += m * m * b.mountains * (.5f + .75f * Noise.Ridged(qx / 1150f, qz / 1150f, 6, seed + 6));
            // the apron edge: ground meets the asphalt at exactly 0 and lifts gently away from it
            float gentle = Noise.Fbm(x / 420f, z / 420f, 3, seed + 7) * 7f;
            float a = Smooth(0, 480, cd);
            float near = gentle * Smooth(0, 90, cd);
            v = Mathf.Lerp(near, v, a);
            // the river valley ringing the knot, cut through everything
            float rd = RiverDist(x, z);
            if (b.valley > 0 && rd < 560)
            {
                float bank = Smooth(28, 560, rd);
                float bed = b.water - 5 - 4 * (1 - Smooth(0, 20, rd));
                v = Mathf.Lerp(Mathf.Min(v, bed), v, Mathf.Pow(bank, .6f));
            }
            return v;
        }

        // ------------------------------------------------------------------ build
        public void Generate()
        {
            Parallel.For(0, Res, zi =>
            {
                float z = Origin.z + zi * Step; int row = zi * Res;
                for (int xi = 0; xi < Res; xi++) h[row + xi] = Raw(Origin.x + xi * Step, z);
            });
        }

        public float At(int xi, int zi) => h[Mathf.Clamp(zi, 0, Res - 1) * Res + Mathf.Clamp(xi, 0, Res - 1)];
        public float Sample(float x, float z)
        {
            float fx = (x - Origin.x) / Step, fz = (z - Origin.z) / Step;
            int x0 = Mathf.FloorToInt(fx), z0 = Mathf.FloorToInt(fz); float tx = fx - x0, tz = fz - z0;
            return Mathf.Lerp(Mathf.Lerp(At(x0, z0), At(x0 + 1, z0), tx), Mathf.Lerp(At(x0, z0 + 1), At(x0 + 1, z0 + 1), tx), tz);
        }
        public Vector3 Normal(float x, float z, float e = 2f)
        {
            float hx = Sample(x + e, z) - Sample(x - e, z), hz = Sample(x, z + e) - Sample(x, z - e);
            return new Vector3(-hx, 2 * e, -hz).normalized;
        }
        public bool Inside(float x, float z, float margin = 0) => x > Origin.x + margin && z > Origin.z + margin && x < Origin.x + Size - margin && z < Origin.z + Size - margin;

        /// <summary>Make the Unity Terrain: heights in tiles, the six ground layers, the splat.</summary>
        public IEnumerator Bake(Transform parent, Roads roads)
        {
            var td = new TerrainData { heightmapResolution = Res };
            td.size = new Vector3(Size, Height, Size);
            const int tile = 1024;
            for (int z0 = 0; z0 < Res; z0 += tile)
            {
                for (int x0 = 0; x0 < Res; x0 += tile)
                {
                    int w = Mathf.Min(tile + 1, Res - x0), d = Mathf.Min(tile + 1, Res - z0);
                    var block = new float[d, w];
                    for (int zz = 0; zz < d; zz++) for (int xx = 0; xx < w; xx++) block[zz, xx] = Mathf.Clamp01((h[(z0 + zz) * Res + x0 + xx] - Base) / Height);
                    td.SetHeightsDelayLOD(x0, z0, block);
                }
                yield return null;
            }
            td.SyncHeightmap();

            var layers = new TerrainLayer[b.layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                var maps = Stock.Load(b.layers[i]);
                var t = b.tints[i];
                layers[i] = new TerrainLayer
                {
                    name = b.layers[i] + i, diffuseTexture = maps.albedo, normalMapTexture = maps.normal, maskMapTexture = maps.mask,
                    tileSize = new Vector2(b.tiles[i], b.tiles[i]), tileOffset = new Vector2(i * 3.7f, i * 1.3f), normalScale = 1,
                    smoothness = b.smooth[i], metallic = 0,
                    diffuseRemapMin = Vector4.zero, diffuseRemapMax = new Vector4(t.r, t.g, t.b, 1),
                    maskMapRemapMin = Vector4.zero, maskMapRemapMax = new Vector4(1, 1, 1, Mathf.Clamp01(b.smooth[i] * 1.4f)),
                };
            }
            td.terrainLayers = layers;
            td.alphamapResolution = SplatRes;
            yield return null;
            yield return Splat(td, roads);

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Wilds Terrain"; go.transform.SetParent(parent, false); go.transform.position = Origin;
            terrain = go.GetComponent<Terrain>();
            terrain.materialTemplate = TerrainMaterial();
            terrain.drawInstanced = true; terrain.heightmapPixelError = 3; terrain.basemapDistance = 2600;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            terrain.allowAutoConnect = false; terrain.groupingID = 77;
        }

        static Material terrainMat;
        static Material TerrainMaterial()
        {
            if (terrainMat) return terrainMat;
            var asset = Mats.Load("Wilds/Terrain");
            terrainMat = asset != null && asset.shader != null && asset.shader.name == "HDRP/TerrainLit" ? new Material(asset) : new Material(Shader.Find("HDRP/TerrainLit"));
            foreach (var k in new[] { "_NORMALMAP", "_MASKMAP", "_TERRAIN_BLEND_HEIGHT", "_TERRAIN_INSTANCED_PERPIXEL_NORMAL" }) terrainMat.EnableKeyword(k);
            if (terrainMat.HasProperty("_EnableHeightBlend")) terrainMat.SetFloat("_EnableHeightBlend", 1);
            if (terrainMat.HasProperty("_HeightTransition")) terrainMat.SetFloat("_HeightTransition", .18f);
            if (terrainMat.HasProperty("_EnableInstancedPerPixelNormal")) terrainMat.SetFloat("_EnableInstancedPerPixelNormal", 1);
            return terrainMat;
        }

        /// <summary>Ground cover by slope, height, wetness and roads. Layers: 0 moss, 1 heath, 2 rock, 3 scree, 4 mire, 5 broad moss.</summary>
        IEnumerator Splat(TerrainData td, Roads roads)
        {
            int n = b.layers.Length; const int tile = 512; float px = Size / SplatRes;
            for (int z0 = 0; z0 < SplatRes; z0 += tile)
            {
                for (int x0 = 0; x0 < SplatRes; x0 += tile)
                {
                    var map = new float[tile, tile, n];
                    int bx = x0, bz = z0;
                    Parallel.For(0, tile, zz =>
                    {
                        var w = new float[n];
                        for (int xx = 0; xx < tile; xx++)
                        {
                            float x = Origin.x + (bx + xx + .5f) * px, z = Origin.z + (bz + zz + .5f) * px;
                            Weights(x, z, roads, w);
                            float sum = 0; for (int k = 0; k < n; k++) sum += w[k];
                            for (int k = 0; k < n; k++) map[zz, xx, k] = w[k] / Mathf.Max(sum, 1e-4f);
                        }
                    });
                    td.SetAlphamaps(x0, z0, map);
                    yield return null;
                }
            }
        }

        void Weights(float x, float z, Roads roads, float[] w)
        {
            System.Array.Clear(w, 0, w.Length);
            float y = Sample(x, z); var nrm = Normal(x, z, 3); float slope = 1 - nrm.y;
            float cd = ApronDist(x, z);
            float patch = Noise.Fbm(x / 140f, z / 140f, 3, seed + 21), broad = Noise.Fbm(x / 900f, z / 900f, 2, seed + 22);
            float rock = Smooth(.18f, .34f, slope + patch * .06f);
            float scree = Smooth(.09f, .2f, slope) * (1 - rock) * Smooth(-.1f, .25f, patch);
            float wet = Smooth(b.water + 7, b.water + 1.5f, y) * (1 - rock);
            float high = Smooth(40, 140, y + broad * 60);
            float flat = (1 - rock) * (1 - scree) * (1 - wet);
            w[0] = flat * (1 - high) * Smooth(-.3f, .2f, -patch + .1f);
            w[1] = flat * Mathf.Max(high, Smooth(.05f, .35f, patch));
            w[2] = rock;
            w[3] = scree;
            w[4] = wet + Smooth(60, 0, cd) * .6f;                                  // waste ground at the apron's edge
            w[5] = flat * (1 - high) * Smooth(-.2f, .3f, broad) * .8f;
            if (roads != null)
            {
                float rdist = roads.DistanceTo(x, z);
                if (rdist < 14) { float s = Smooth(14, 6, rdist); for (int k = 0; k < w.Length; k++) w[k] *= 1 - s; w[3] += s * 1.2f; }
            }
            if (y > 500) { float alpine = Smooth(500, 800, y); w[2] += alpine * .5f; w[1] *= 1 - alpine * .7f; }
            if (w.Length > 6)
            {
                // snow lies on the high ground wherever it isn't too steep to hold
                float line = b.snowLine + 110 * Noise.Fbm(x / 900f, z / 900f, 3, seed + 23);
                // rock shows on the convex ridges and steep faces; snow fills the hollows, gullies and ledges
                float around = (Sample(x + 18, z) + Sample(x - 18, z) + Sample(x, z + 18) + Sample(x, z - 18)) * .25f;
                float ridge = Smooth(1.5f, 6f, y - around);
                float broadSlope = 1 - Normal(x, z, 10).y;
                float snow = Smooth(line - 30, line + 50, y) * (1 - Smooth(.48f, .7f, broadSlope * .6f + slope * .4f)) * (1 - ridge * .85f);
                for (int k = 0; k < 6; k++) w[k] *= 1 - snow;
                w[6] = snow * 1.5f;
            }
        }
    }

    /// <summary>Loads a .pbr texture stock (normal, mask, albedo planes) from StreamingAssets/Wilds, albedo in sRGB.</summary>
    public static class Stock
    {
        public struct Maps { public Texture2D albedo, normal, mask; }
        static readonly Dictionary<string, Maps> cache = new();
        public static Maps Load(string name)
        {
            if (cache.TryGetValue(name, out var m) && m.albedo && m.normal && m.mask) return m;
            var path = Path.Combine(Application.streamingAssetsPath, "Wilds", name + ".pbr");
            var bytes = File.ReadAllBytes(path);
            int size = Mathf.RoundToInt(Mathf.Sqrt(bytes.Length / 12f)); int plane = size * size * 4;
            Texture2D Make(int i, bool linear)
            {
                var t = new Texture2D(size, size, TextureFormat.RGBA32, true, linear) { name = name + i, anisoLevel = 8, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
                var data = new byte[plane]; System.Buffer.BlockCopy(bytes, i * plane, data, 0, plane);
                t.SetPixelData(data, 0); t.Apply(true, false); t.Compress(true); t.Apply(false, true);
                return t;
            }
            m = new Maps { normal = Make(0, true), mask = Make(1, true), albedo = Make(2, false) };
            cache[name] = m; return m;
        }

        /// <summary>A Lit material for meshes (rocks, columns) wearing one of the stocks.</summary>
        public static Material Lit(string name, string stock, Color tint, float repeat, float smoothLo, float smoothHi, float normal = 1)
        {
            var maps = Load(stock);
            var m = new Material(Mats.City("Wall_metal")) { name = name };
            m.SetTexture("_BaseColorMap", maps.albedo); m.SetTexture("_NormalMap", maps.normal); m.SetTexture("_MaskMap", maps.mask);
            m.SetTextureScale("_BaseColorMap", Vector2.one * repeat);
            m.SetColor("_BaseColor", tint); m.SetFloat("_Metallic", 0); m.SetFloat("_NormalScale", normal);
            m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 0);
            m.SetFloat("_SmoothnessRemapMin", smoothLo); m.SetFloat("_SmoothnessRemapMax", smoothHi);
            m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            foreach (string k in new[] { "Albedo", "Normal", "Smoothness" }) if (m.HasProperty("_Detail" + k + "Scale")) m.SetFloat("_Detail" + k + "Scale", 0);
            return m;
        }
    }
}
