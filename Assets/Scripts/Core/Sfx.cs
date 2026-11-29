using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>Synthesised sound: rain bed, distant city hum, the cab's electric whine (pitch follows speed, thrusters
    /// add a roar when flying), and one-shots (lift, land, turbo, bump, fare chime). No audio files needed.</summary>
    public class Sfx : MonoBehaviour
    {
        static Sfx I; AudioSource rain, hum, engine, thrust; readonly Dictionary<string, AudioClip> clips = new(); AudioSource one;
        const int SR = 44100;

        public static void Create() { var go = new GameObject("Sfx"); DontDestroyOnLoad(go); I = go.AddComponent<Sfx>(); I.Build(); }

        AudioClip Make(string n, float secs, System.Func<float, float> f, bool loop = false)
        {
            int len = (int)(secs * SR); var d = new float[len];
            for (int i = 0; i < len; i++) d[i] = f(i / (float)SR);
            if (loop) { int x = SR / 20; for (int i = 0; i < x; i++) { float a = i / (float)x; d[i] = d[i] * a + d[len - x + i] * (1 - a); } System.Array.Resize(ref d, len - x); }
            var c = AudioClip.Create(n, d.Length, 1, SR, false); c.SetData(d, 0); return c;
        }
        AudioSource Loop(AudioClip c, float vol) { var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = vol; s.Play(); return s; }

        void Build()
        {
            var rnd = new System.Random(3); float lp = 0, lp2 = 0, br = 0;
            clips["rain"] = Make("rain", 4, t => { float w = (float)rnd.NextDouble() * 2 - 1; lp += (w - lp) * .35f; lp2 += (lp - lp2) * .2f; float drop = rnd.NextDouble() < .002 ? (float)rnd.NextDouble() : 0; br = br * .93f + drop; return (lp - lp2) * .6f + br * .25f * w; }, true);
            float h1 = 0;
            clips["hum"] = Make("hum", 6, t => { float w = (float)rnd.NextDouble() * 2 - 1; h1 += (w - h1) * .01f; return h1 * 2.5f + Mathf.Sin(t * 2 * Mathf.PI * 55) * .02f; }, true);
            clips["engine"] = Make("engine", 2, t => Mathf.Sin(t * 2 * Mathf.PI * 110) * .35f + Mathf.Sin(t * 2 * Mathf.PI * 220.5f) * .18f + Mathf.Sin(t * 2 * Mathf.PI * 331) * .08f, true);
            float n1 = 0;
            clips["thrust"] = Make("thrust", 3, t => { float w = (float)rnd.NextDouble() * 2 - 1; n1 += (w - n1) * .08f; return n1 * 1.6f; }, true);
            clips["lift"] = Make("lift", .9f, t => Mathf.Sin(2 * Mathf.PI * (180 + 500 * t) * t) * Mathf.Exp(-t * 2.5f) * .5f);
            clips["land"] = Make("land", .7f, t => Mathf.Sin(2 * Mathf.PI * (520 - 380 * t) * t) * Mathf.Exp(-t * 3) * .5f);
            clips["turbo"] = Make("turbo", .8f, t => ((float)rnd.NextDouble() * 2 - 1) * Mathf.Exp(-t * 4) * .5f + Mathf.Sin(2 * Mathf.PI * 300 * t * (1 + t)) * Mathf.Exp(-t * 3) * .3f);
            clips["bump"] = Make("bump", .5f, t => (((float)rnd.NextDouble() * 2 - 1) * .6f + Mathf.Sin(2 * Mathf.PI * 60 * t)) * Mathf.Exp(-t * 9));
            clips["chime"] = Make("chime", 1.4f, t => (Mathf.Sin(2 * Mathf.PI * 880 * t) * Mathf.Exp(-t * 3) + Mathf.Sin(2 * Mathf.PI * 1318.5f * Mathf.Max(0, t - .12f)) * Mathf.Exp(-Mathf.Max(0, t - .12f) * 3) * (t > .12f ? 1 : 0)) * .3f);
            clips["coin"] = Make("coin", .6f, t => (Mathf.Sin(2 * Mathf.PI * 1567 * t) + Mathf.Sin(2 * Mathf.PI * 2093 * t) * (t > .08f ? 1 : 0)) * Mathf.Exp(-t * 6) * .25f);
            clips["horn"] = Make("horn", .5f, t => (Mathf.Sin(2 * Mathf.PI * 415 * t) + Mathf.Sin(2 * Mathf.PI * 523 * t)) * .18f * Mathf.Clamp01((.5f - t) * 10));
            rain = Loop(clips["rain"], .32f); hum = Loop(clips["hum"], .18f); engine = Loop(clips["engine"], 0); thrust = Loop(clips["thrust"], 0);
            one = gameObject.AddComponent<AudioSource>();
        }

        public static void Play(string n, float vol = 1) { if (I != null && I.clips.TryGetValue(n, out var c)) I.one.PlayOneShot(c, vol); }

        void Update()
        {
            var c = Cab.I != null ? Cab.I.GetComponent<CabController>() : null;
            if (c == null || Game.I == null || Game.I.state == Game.State.Title) { engine.volume = 0; thrust.volume = 0; return; }
            float s = Mathf.Clamp01(c.Speed / 50);
            engine.pitch = .6f + s * 1.6f + (c.boosting ? .3f : 0); engine.volume = Mathf.Lerp(engine.volume, .07f + s * .12f, Time.deltaTime * 4);
            thrust.volume = Mathf.Lerp(thrust.volume, c.fold * (.08f + (c.climbIn ? .1f : 0) + s * .08f), Time.deltaTime * 3);
            thrust.pitch = .7f + s * .6f;
        }
    }
}
