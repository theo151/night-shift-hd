using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>Pools lit, world-space fog around the closest active steam outlets.</summary>
    public sealed class VaporField : MonoBehaviour
    {
        struct Outlet
        {
            public Vector3 position, direction;
            public bool pressure;
            public float size;
        }

        readonly List<Outlet> outlets = new();
        readonly List<(int index, float distance)> nearest = new();
        readonly LocalVolumetricFog[] columns = new LocalVolumetricFog[12];
        readonly AudioSource[] sounds = new AudioSource[6];
        static Texture3D mask;
        internal static Texture3D DensityMask => mask ? mask : mask = CreateMask();
        float nextSample;
        Transform eye;

        public void Add(Vector3 position, Vector3 direction, float size, bool pressure)
        {
            outlets.Add(new Outlet { position = position, direction = direction.normalized, size = size, pressure = pressure });
        }

        public bool Conceals(Vector3 position)
        {
            foreach (var outlet in outlets)
            {
                float height = outlet.size * (outlet.pressure ? 3.2f : 2.15f);
                var offset = position - outlet.position;
                float along = Vector3.Dot(offset, outlet.direction);
                if (along < .08f || along > height * .72f) continue;
                float radius = outlet.size * (outlet.pressure ? .48f : .34f);
                if ((offset - outlet.direction * along).sqrMagnitude < radius * radius) return true;
            }
            return false;
        }

        static Texture3D CreateMask()
        {
            const int side = 48;
            var pixels = new Color32[side * side * side];
            for (int z = 0; z < side; z++)
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                float fx = x / (float)side, fy = y / (float)side, fz = z / (float)side;
                float billow = Noise(fx, fy, fz, 4) * .60f + Noise(fz, fx, fy, 9) * .27f + Noise(fy, fz, fx, 19) * .13f;
                byte alpha = (byte)Mathf.RoundToInt(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, .73f, billow)) * 255);
                pixels[x + side * (y + side * z)] = new Color32(alpha, alpha, alpha, alpha);
            }
            var result = new Texture3D(side, side, side, TextureFormat.RGBA32, false)
            {
                name = "Steam density", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear
            };
            result.SetPixels32(pixels);
            result.Apply(false, true);
            return result;
        }

        static float Noise(float x, float y, float z, int frequency)
        {
            x *= frequency; y *= frequency; z *= frequency;
            int ix = (int)x, iy = (int)y, iz = (int)z;
            float Ease(float f) => f*f*(3-2*f);
            float u = Ease(x-ix), v = Ease(y-iy), w = Ease(z-iz);
            float Corner(int a, int b, int c)
            {
                uint hash = (uint)((a%frequency)*73856093 ^ (b%frequency)*19349663 ^ (c%frequency)*83492791);
                hash ^= hash >> 13;
                hash *= 0x85ebca6bu;
                hash ^= hash >> 16;
                return (hash & 65535) * (1f/65535f);
            }
            float Row(int b,int c) => Mathf.Lerp(Corner(ix,b,c),Corner(ix+1,b,c),u);
            return Mathf.Lerp(Mathf.Lerp(Row(iy,iz),Row(iy+1,iz),v),Mathf.Lerp(Row(iy,iz+1),Row(iy+1,iz+1),v),w);
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < nextSample) return;
            nextSample = Time.unscaledTime + .28f;
            if (!eye && Look.I) eye = Look.I.cam.transform;
            if (!eye) return;

            nearest.Clear();
            for (int i = 0; i < outlets.Count; i++)
            {
                float distance = (eye.position - outlets[i].position).sqrMagnitude;
                if (distance < 82 * 82) nearest.Add((i, distance));
            }
            nearest.Sort((a, b) => a.distance.CompareTo(b.distance));
            for (int slot = 0; slot < columns.Length; slot++)
            {
                if (slot >= nearest.Count)
                {
                    if (columns[slot]) columns[slot].enabled = false;
                    if (slot < sounds.Length && sounds[slot]) sounds[slot].Pause();
                    continue;
                }

                var outlet = outlets[nearest[slot].index];
                if (!columns[slot])
                {
                    var go = new GameObject("Lit steam volume");
                    go.transform.SetParent(transform, false);
                    columns[slot] = go.AddComponent<LocalVolumetricFog>();
                }
                var fog = columns[slot];
                float width = outlet.size * (outlet.pressure ? 1.4f : 1);
                float height = outlet.size * (outlet.pressure ? 3.2f : 2.15f);
                fog.transform.SetPositionAndRotation(outlet.position + outlet.direction * (height * .49f),
                    Quaternion.FromToRotation(Vector3.up, outlet.direction));
                var p = fog.parameters;
                p.albedo = new Color(.77f, .84f, .88f);
                p.meanFreePath = outlet.pressure ? .69f : 1.19f;
                p.size = new Vector3(width, height, width);
                p.positiveFade = new Vector3(.49f, .72f, .49f);
                p.negativeFade = new Vector3(.49f, .07f, .49f);
                p.volumeMask = DensityMask;
                p.textureTiling = new Vector3(.86f, 1.30f, .86f);
                p.textureScrollingSpeed = new Vector3(.045f, outlet.pressure ? .52f : .33f, .019f);
                p.distanceFadeStart = 57;
                p.distanceFadeEnd = 80;
                fog.parameters = p;
                fog.enabled = true;

                if (slot >= sounds.Length) continue;
                if (!sounds[slot]) sounds[slot] = Sfx.AmbientSource(transform, "vent", .7f + slot * .056f, 23);
                if (!sounds[slot]) continue;
                if (!sounds[slot].isPlaying) sounds[slot].Play();
                sounds[slot].transform.position = outlet.position;
                sounds[slot].volume = Save.D.volume * (outlet.pressure ? .29f : .17f) * Sfx.WorldGain;
            }
        }
    }
}
