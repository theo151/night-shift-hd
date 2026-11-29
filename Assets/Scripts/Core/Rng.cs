using UnityEngine;

namespace NightShift
{
    /// <summary>Small deterministic random generator (xorshift) so a seed always builds the same city.</summary>
    public class Rng
    {
        uint s;
        public Rng(int seed) { s = (uint)seed * 2654435761u + 0x9E3779B9u; if (s == 0) s = 1; Next(); Next(); }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float Value => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Range(int a, int b) => b <= a ? a : a + (int)(Next() % (uint)(b - a));
        public bool Chance(float p) => Value < p;
        public T Pick<T>(params T[] xs) => xs[Range(0, xs.Length)];
        public int Weighted(params float[] w) { float t = 0; foreach (var x in w) t += x; float v = Value * t; for (int i = 0; i < w.Length; i++) { v -= w[i]; if (v < 0) return i; } return w.Length - 1; }
        public Vector2 InCircle() { var a = Value * Mathf.PI * 2; var r = Mathf.Sqrt(Value); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
    }
}
