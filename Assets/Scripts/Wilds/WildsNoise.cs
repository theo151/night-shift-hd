using UnityEngine;

namespace NightShift.Wilds
{
    /// <summary>Thread-safe gradient noise for the Wilds: Perlin-style value in about [-1, 1], fBm, ridged multifractal.</summary>
    public static class Noise
    {
        static int Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)s * 1442695041u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return (int)(h ^ (h >> 16));
            }
        }
        static float Grad(int h, float x, float y)
        {
            switch (h & 7)
            {
                case 0: return x + y; case 1: return -x + y; case 2: return x - y; case 3: return -x - y;
                case 4: return x * 1.41f; case 5: return -x * 1.41f; case 6: return y * 1.41f; default: return -y * 1.41f;
            }
        }
        static float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);

        public static float Perlin(float x, float y, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0, u = Fade(fx), v = Fade(fy);
            float a = Grad(Hash(x0, y0, seed), fx, fy), b = Grad(Hash(x0 + 1, y0, seed), fx - 1, fy);
            float c = Grad(Hash(x0, y0 + 1, seed), fx, fy - 1), d = Grad(Hash(x0 + 1, y0 + 1, seed), fx - 1, fy - 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v) * .72f;
        }

        public static float Fbm(float x, float y, int octaves, int seed, float lacunarity = 2.03f, float gain = .5f)
        {
            float sum = 0, amp = 1, norm = 0;
            for (int i = 0; i < octaves; i++)
            {
                sum += Perlin(x, y, seed + i * 131) * amp; norm += amp;
                x = x * lacunarity + 17.3f; y = y * lacunarity - 9.1f; amp *= gain;
            }
            return sum / norm;
        }

        /// <summary>Ridged multifractal in [0, 1]: sharp crests, the detail concentrated on the ridges.</summary>
        public static float Ridged(float x, float y, int octaves, int seed, float lacunarity = 2.1f, float gain = .55f)
        {
            float sum = 0, amp = .5f, weight = 1, norm = 0;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1 - Mathf.Abs(Perlin(x, y, seed + i * 97) * 1.35f);
                n = Mathf.Clamp01(n); n *= n; n *= weight;
                weight = Mathf.Clamp01(n * 1.8f);
                sum += n * amp; norm += amp;
                x = x * lacunarity + 5.7f; y = y * lacunarity + 11.3f; amp *= gain;
            }
            return sum / norm;
        }

        public static float Hash01(int x, int y, int seed) => (Hash(x, y, seed) & 0xFFFFFF) / 16777216f;
    }
}
