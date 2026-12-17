using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift.Wilds
{
    /// <summary>
    /// THE WILDS. Vesper is not one city but a chain of knots in open country. Each district stands on its apron in
    /// the middle of its own 8 x 8 km land, and highways run out of its gates to the outposts. Built after the city:
    /// land, highways cut into it, outposts levelled, the terrain baked, rock and basalt scattered, grass streamed
    /// around the camera, then the land's own air (sky, fog, cloud, moon) laid over the city look.
    /// </summary>
    public sealed class World : MonoBehaviour
    {
        public static World I; public static Biome Planned;
        public static bool Active => I != null && I.isActiveAndEnabled && I.ready;
        public Biome b; public Land land; public Roads roads; public Outposts outposts; public bool ready;
        Volume vol; Fog fog; float spireBearing; Light moon; Material water;
        readonly List<Vector3> keep = new();

        /// <summary>Called before a district is built: which land (if any) surrounds it.</summary>
        public static void Plan(string district) { Planned = Biome.For(district); }

        public static IEnumerator Build(City city, int seed)
        {
            if (Planned == null) yield break;
            var go = new GameObject("Wilds"); go.transform.SetParent(city.transform, false);
            I = go.AddComponent<World>();
            yield return I.Make(city, Planned, seed);
        }

        IEnumerator Make(City city, Biome biome, int seed)
        {
            b = biome; var r = new Rng(seed * 31 + 7); float t0 = Time.realtimeSinceStartup;
            DispatchLoad.Step(.86f, "SURVEYING " + b.name);
            yield return null;
            land = new Land(b, seed);
            spireBearing = r.Range(.3f, .9f); land.passBearing = spireBearing;
            var gen = Task.Run(() => land.Generate());
            while (!gen.IsCompleted) yield return null;
            if (gen.Exception != null) { Debug.LogException(gen.Exception); yield break; }

            // highways: out of the west gate on the centre avenue, and the east gate on avenue three
            roads = new Roads(land, r); outposts = new Outposts(land, b, r);
            // the Spine comes down to the ground at both apron gates; the highways carry on from there
            float gz = City.SpineLine * City.P;
            var gates = new[] { (new Vector3(-260, 0, gz), Vector3.left, "West"), (new Vector3(city.SizeX + 260, 0, gz), Vector3.right, "East") };
            int n = 0;
            foreach (var (gate, dir, name) in gates)
            {
                var site = PickSite(gate, dir, r);
                var road = roads.Plan(name, gate, dir, site);
                // stop the road at the pad's edge; the pad sits level with the road's end
                int cut = road.p.Count - 1; while (cut > 10 && (road.p[cut] - site).With(y: 0).magnitude < 28) cut--;
                road.p.RemoveRange(cut + 1, road.p.Count - cut - 1); road.bridge.RemoveRange(cut + 1, road.bridge.Count - cut - 1);
                var end = road.End; var tan = road.Tangent(road.p.Count - 1);
                var pad = end + tan * 30; pad.y = end.y;
                outposts.Add($"{b.outpostName} 0{4 + n * 3}", pad, tan); keep.Add(pad);
                n++;
                yield return null;
            }
            DispatchLoad.Step(.88f, "CUTTING THE HIGHWAYS");
            roads.Carve(); outposts.Flatten();
            yield return null;
            DispatchLoad.Step(.9f, "LAYING THE GROUND");
            yield return land.Bake(transform, roads);
            roads.Build(transform, b);
            outposts.Build(transform, city);
            outposts.RidgeMasts(transform, roads, 8);
            outposts.Horizon(transform, spireBearing);
            Water(); Glow(city);
            yield return null;
            DispatchLoad.Step(.93f, "SCATTERING STONE");
            yield return Scatter.Build(transform, land, roads, keep, b, r);
            var grass = gameObject.AddComponent<Grass>(); grass.land = land; grass.roads = roads; grass.b = b; grass.keepClear = keep;
            Air(); Mist();
            if (Look.I && Look.I.cam) { Look.I.cam.farClipPlane = 16000; Look.I.moonDistance = 12000; Look.I.moonScale = 240; }
            ready = true;
            Debug.Log($"[Wilds] {b.name}: {roads.list.Count} highways ({roads.list.ConvertAll(x => (int)x.Length).ToArray().Join("/")} m), {outposts.sites.Count} outposts, built in {Time.realtimeSinceStartup - t0:0.0}s");
        }

        Vector3 PickSite(Vector3 gate, Vector3 dir, Rng r)
        {
            Vector3 best = gate + dir * 2600; float bestScore = float.MaxValue;
            for (int k = 0; k < 160; k++)
            {
                float a = Mathf.Atan2(dir.z, dir.x) + r.Range(-.9f, .9f), d = r.Range(2300f, 3100f);
                var p = Land.Center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d;
                if (!land.Inside(p.x, p.z, 600)) continue;
                float y = land.Sample(p.x, p.z); if (y < b.water + 8) continue;
                float rough = 0; for (int j = 0; j < 8; j++) { float aa = j * Mathf.PI / 4; rough += Mathf.Abs(land.Sample(p.x + Mathf.Cos(aa) * 45, p.z + Mathf.Sin(aa) * 45) - y); }
                float score = rough + Mathf.Max(0, 200 - land.RiverDist(p.x, p.z)) * .5f + Mathf.Abs(y - 70) * .15f;
                if (score < bestScore) { bestScore = score; best = p; }
            }
            best.y = land.Sample(best.x, best.z);
            return best;
        }

        /// <summary>The knot's light in the haze: a soft dome of sodium glow over the city, a camera-facing sheet centred
        /// on the knot so it has no edges, fading out as you come in under it.</summary>
        Transform glow; Material glowMat;
        void Glow(City city)
        {
            const int W = 64, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, name = "KnotGlow" };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + .5f) / W * 2 - 1, v = (y + .5f) / H;
                    float across = Mathf.Exp(-u * u * 3.2f);                              // soft sides
                    float up = Mathf.Pow(1 - v, 2.2f) * (1 - Mathf.Exp(-v * 40));          // bright low, fading upward
                    byte a = (byte)(Mathf.Clamp01(across * up) * 255);
                    px[y * W + x] = new Color32(a, a, a, a);
                }
            tex.SetPixels32(px); tex.Apply();
            glowMat = new Material(Mats.City("BeaconFx")) { name = "KnotGlow" };
            glowMat.SetTexture("_UnlitColorMap", tex); glowMat.SetTextureScale("_UnlitColorMap", Vector2.one); glowMat.SetTextureOffset("_UnlitColorMap", Vector2.zero);
            var mb = new MeshBuilder(); float w = Land.Apron * 1.55f, h = 620;
            mb.Quad(glowMat, new Vector3(-w, -15, 0), new Vector3(w, -15, 0), new Vector3(w, h, 0), new Vector3(-w, h, 0), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            var go = mb.Bake("Knot Glow", transform, false); glow = go.transform; glow.position = Land.Center;
            if (go.TryGetComponent<MeshRenderer>(out var mr)) mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        void Water()
        {
            water = new Material(Mats.City("Dark")) { name = "WildsWater" };
            water.SetColor("_BaseColor", new Color(.006f, .009f, .012f));
            foreach (var p in new[] { "_Smoothness", "_SmoothnessRemapMin", "_SmoothnessRemapMax" }) if (water.HasProperty(p)) water.SetFloat(p, .975f);
            if (water.HasProperty("_Metallic")) water.SetFloat("_Metallic", 0);
            var mb = new MeshBuilder(); float y = b.water, s = Land.Size;
            var o = Land.Origin;
            const int tiles = 8; float ts = s / tiles;
            for (int i = 0; i < tiles; i++) for (int j = 0; j < tiles; j++)
                {
                    var a = new Vector3(o.x + i * ts, y, o.z + j * ts);
                    mb.QuadW(water, a, a + Vector3.right * ts, a + new Vector3(ts, 0, ts), a + Vector3.forward * ts);
                }
            var go = mb.Bake("Wilds Water", transform, false);
            if (go.TryGetComponent<MeshRenderer>(out var mr)) mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>The land's own air over the city look: sky, aerial haze that thins with height, moonlit cloud.</summary>
        void Air()
        {
            var vgo = new GameObject("Wilds Air"); vgo.transform.SetParent(transform, false);
            vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 110; vol.weight = 1;
            var prof = vol.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            T Add<T>() where T : VolumeComponent { var c = prof.Add<T>(true); c.active = true; return c; }
            var sky = Add<GradientSky>();
            sky.top.Override(b.skyTop); sky.middle.Override(b.skyMid); sky.bottom.Override(b.skyBottom);
            sky.gradientDiffusion.Override(1.1f); sky.exposure.Override(4.6f); sky.updateMode.Override(EnvironmentUpdateMode.OnChanged);
            var exp = Add<Exposure>(); exp.mode.Override(ExposureMode.Fixed); exp.fixedExposure.Override(b.exposure);
            fog = Add<Fog>();
            fog.enabled.Override(true); fog.meanFreePath.Override(b.fogDistance);
            fog.baseHeight.Override(b.fogBase); fog.maximumHeight.Override(b.fogTop); fog.maxFogDistance.Override(15000);
            fog.colorMode.Override(FogColorMode.SkyColor); fog.mipFogMaxMip.Override(.55f); fog.mipFogNear.Override(0); fog.mipFogFar.Override(3500);
            fog.enableVolumetricFog.Override(true); fog.albedo.Override(b.fogAlbedo); fog.anisotropy.Override(.68f);
            fog.depthExtent.Override(260); fog.sliceDistributionUniformity.Override(.5f); fog.globalLightProbeDimmer.Override(.85f);
            if (b.cloudsOn)
            {
                var cl = Add<VolumetricClouds>();
                cl.enable.Override(true);
                cl.cloudControl.Override(VolumetricClouds.CloudControl.Simple);
                cl.cloudPreset = VolumetricClouds.CloudPresets.Cloudy;
                cl.bottomAltitude.Override(b.cloudBottom); cl.altitudeRange.Override(b.cloudRange);
                cl.densityMultiplier.Override(b.clouds);
                cl.shadows.Override(false);
                cl.globalWindSpeed.Override(new WindParameter.WindParamaterValue { mode = WindParameter.WindOverrideMode.Custom, customValue = b.wind });
            }
            var shadows = Add<HDShadowSettings>(); shadows.maxShadowDistance.Override(260);
            var ca = Add<ColorAdjustments>(); ca.saturation.Override(8); ca.contrast.Override(16);
            var wb = Add<WhiteBalance>(); wb.temperature.Override(-14); wb.tint.Override(2);
            var split = Add<SplitToning>(); split.shadows.Override(new Color(.30f, .42f, .66f)); split.highlights.Override(new Color(1f, .78f, .58f)); split.balance.Override(-22);
            moon = Look.I ? Look.I.transform.Find("Moon")?.GetComponent<Light>() : null;
        }

        void Mist()
        {
            // banks of mist lying in the river valley near the knot
            var noise = MistNoise();
            for (int k = 0; k < 14; k++)
            {
                float a = k * Mathf.PI * 2 / 14 + .2f; float rr = land.RiverRadius(a);
                var p = Land.Center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rr; p.y = b.water + 7;
                var go = new GameObject("Valley Mist"); go.transform.SetParent(transform, false); go.transform.position = p;
                var f = go.AddComponent<LocalVolumetricFog>(); var prm = f.parameters;
                prm.albedo = new Color(.72f, .78f, .86f); prm.meanFreePath = 70;
                prm.size = new Vector3(520, 22, 520); prm.positiveFade = new Vector3(.35f, .8f, .35f); prm.negativeFade = new Vector3(.35f, .1f, .35f);
                prm.distanceFadeStart = 180; prm.distanceFadeEnd = 260;
                prm.volumeMask = noise; prm.textureTiling = new Vector3(5, 1, 5); prm.textureScrollingSpeed = new Vector3(.006f, 0, .003f);
                f.parameters = prm;
            }
        }

        static Texture3D mistNoise;
        static Texture3D MistNoise()
        {
            if (mistNoise) return mistNoise;
            const int N = 32; mistNoise = new Texture3D(N, N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N * N];
            for (int z = 0; z < N; z++) for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                    {
                        float v = Noise.Fbm(x / 8f + z * .37f, y / 8f + z * .21f, 3, 405) * .5f + .5f;
                        v = Mathf.Clamp01((v - .35f) * 2f);
                        px[x + y * N + z * N * N] = new Color32(255, 255, 255, (byte)(v * 255));
                    }
            mistNoise.SetPixels32(px); mistNoise.Apply(); return mistNoise;
        }

        void LateUpdate()
        {
            if (!ready) return;
            // the moon of this land (Reclaim's city key light stands down while the Wilds are up)
            // leaving the knot's glare, the eyes adjust: the land's air and moon take over from the city's look
            float out01 = 1;
            if (Look.I && Look.I.cam) { var e = Look.I.cam.transform.position; out01 = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(120, 900, Land.ApronDist(e.x, e.z))); }
            if (vol) vol.weight = Mathf.Lerp(.45f, 1, out01);
            if (moon)
            {
                moon.transform.rotation = Quaternion.Slerp(Quaternion.Euler(17f, -24f, 0), Quaternion.Euler(b.moonPitch, b.moonYaw, 0), out01);
                moon.intensity = Mathf.Lerp(9f, b.moonLux, out01); moon.color = Color.Lerp(new Color(.78f, .86f, 1f), b.moonColor, out01);
                var hd = moon.GetComponent<HDAdditionalLightData>(); if (hd && Mathf.Abs(hd.volumetricDimmer - 1.6f) > .01f) hd.volumetricDimmer = 1.6f;
            }
            // the glow sheet turns to face the eye; it fades away as the eye comes in under the city's light
            if (glow && Look.I && Look.I.cam)
            {
                var e = Look.I.cam.transform.position; var to = e - Land.Center; to.y = 0;
                if (to.sqrMagnitude > 1)
                {
                    // stand the sheet at the near edge of the knot so the glow hangs in front of the towers like haze
                    var dir = to.normalized; glow.rotation = Quaternion.LookRotation(-dir, Vector3.up);
                    glow.position = Land.Center + dir * Land.Apron * .85f;
                }
                float fade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(150, 900, Land.ApronDist(e.x, e.z)));
                glowMat.SetColor("_UnlitColor", new Color(1f, .46f, .16f, 1) * (1.05f * fade));
            }
            // red beacons breathe on a 2.4 s cycle
            float k = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Time.time * 2.6f) * 1.4f), 2) * .9f + .1f;
            foreach (var m in outposts.blinkers) m.SetColor("_EmissiveColor", b.beacon * (8 + 90 * k));
        }

        // ------------------------------------------------------------------ look-dev: composed views of the land
        public static readonly string[] VistaNames = { "The knot from the hills", "The viaduct", "The outpost", "Basalt", "Toward the Spire", "Mountain road" };
        bool vista;
        public void Vista(int k)
        {
            var cam = Look.I.cam; if (ChaseCam.I) ChaseCam.I.enabled = false; vista = true; if (Hud.I) Hud.I.Show(false);
            Time.timeScale = 0;   // a still: the night holds its breath while the frame is composed
            Vector3 eye, at; float fov = 50;
            var c = Land.Center;
            switch (k)
            {
                case 0:
                    {
                        float a = Mathf.Atan2(roads.list[0].p[roads.list[0].p.Count / 2].z - c.z, roads.list[0].p[roads.list[0].p.Count / 2].x - c.x) + .35f;
                        var p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2150; eye = p + Vector3.up * (land.Sample(p.x, p.z) + 38); at = c + Vector3.up * 90; fov = 38; break;
                    }
                case 1:
                    {
                        var rd = roads.list[0]; int i = Mathf.Max(0, rd.bridge.IndexOf(true)) + 30; i = Mathf.Min(i, rd.p.Count - 1);
                        var q = rd.p[i]; var side = rd.Right(i); eye = q + side * 26 - rd.Tangent(i) * 40; eye.y = Mathf.Max(b.water + 1.5f, land.Sample(eye.x, eye.z) + 1.6f); at = q + rd.Tangent(i) * 60 + Vector3.up * 2; fov = 42; break;
                    }
                case 2:
                    {
                        var s = outposts.sites[0]; var side = new Vector3(s.facing.z, 0, -s.facing.x);
                        eye = s.pos - s.facing * 70 + side * 55; eye.y = land.Sample(eye.x, eye.z) + 9; at = s.pos + s.facing * 40 + Vector3.up * 18; fov = 46; break;
                    }
                case 3:
                    {
                        if (Scatter.ColumnSites.Count == 0) { eye = c + Vector3.up * 300; at = c; break; }
                        var (pos, down) = Scatter.ColumnSites[Mathf.Abs(Time.frameCount) % Scatter.ColumnSites.Count];
                        eye = pos + down * 34 + Vector3.Cross(Vector3.up, down) * 10; eye.y = land.Sample(eye.x, eye.z) + 3; at = pos + Vector3.up * 2; fov = 44; break;
                    }
                case 4:
                    {
                        var dir = new Vector3(Mathf.Sin(spireBearing), 0, Mathf.Cos(spireBearing));
                        var p = c + dir * 1900; eye = p + Vector3.up * (land.Sample(p.x, p.z) + 60); at = c + dir * 7600 + Vector3.up * 900; fov = 40; break;
                    }
                default:
                    {
                        var rd = roads.list[roads.list.Count - 1]; int i = (int)(rd.p.Count * .8f); var q = rd.p[i];
                        eye = q - rd.Tangent(i) * 18 + rd.Right(i) * 6 + Vector3.up * 4; at = q + rd.Tangent(i) * 120 + Vector3.up * 8; fov = 55; break;
                    }
            }
            cam.transform.position = eye; cam.transform.LookAt(at); cam.fieldOfView = fov;
        }
        public void EndVista() { if (!vista) return; vista = false; Time.timeScale = 1; if (ChaseCam.I) { ChaseCam.I.enabled = true; ChaseCam.I.Snap(); } if (Hud.I) Hud.I.Show(true); }

        void OnDestroy()
        {
            if (I == this) I = null;
            if (Look.I && Look.I.cam) { Look.I.cam.farClipPlane = 2500; Look.I.moonDistance = 1400; Look.I.moonScale = 34; }
            if (water) Destroy(water);
            if (land?.terrain) Destroy(land.terrain.terrainData);
        }
    }

    static class Ext
    {
        public static Vector3 With(this Vector3 v, float? x = null, float? y = null, float? z = null) => new(x ?? v.x, y ?? v.y, z ?? v.z);
        public static string Join(this int[] a, string sep) => string.Join(sep, a);
    }
}
