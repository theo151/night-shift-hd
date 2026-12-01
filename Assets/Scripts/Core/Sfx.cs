using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>Synthesised sound: rain bed, distant city hum, the cab's electric whine (pitch follows speed, thrusters
    /// add a roar when flying), and one-shots (lift, land, turbo, bump, fare chime). No audio files needed.</summary>
    public class Sfx : MonoBehaviour
    {
        static Sfx I; AudioSource rain, hum, engine, thrust, music; readonly AudioSource[] pool = new AudioSource[8]; int poolI; readonly Dictionary<string, AudioClip> clips = new(); AudioSource one;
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
            clips["rain"] = Make("rain", 4, t => { float w = (float)rnd.NextDouble() * 2 - 1; lp += (w - lp) * .35f; lp2 += (lp - lp2) * .2f; return (lp - lp2) * .6f; }, true);   // no random impulses: they read as pops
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
            clips["tick"] = Make("tick", .05f, t => Mathf.Sin(2 * Mathf.PI * 1800 * t) * Mathf.Exp(-t * 90) * .4f);
            clips["hit"] = Make("hit", .45f, t => (((float)rnd.NextDouble() * 2 - 1) * .7f * Mathf.Exp(-t * 14) + Mathf.Sin(2 * Mathf.PI * (90 - 60 * t) * t) * Mathf.Exp(-t * 7)) * .55f);
            float wl = 0; clips["whoosh"] = Make("whoosh", .55f, t => { float w = (float)rnd.NextDouble() * 2 - 1; wl += (w - wl) * (.05f + .4f * t); return wl * Mathf.Sin(Mathf.PI * t / .55f) * .9f; });
            float bl = 0; clips["boom"] = Make("boom", 1.4f, t => { float w = (float)rnd.NextDouble() * 2 - 1; bl += (w - bl) * .06f; return (bl * 2.2f * Mathf.Exp(-t * 3) + Mathf.Sin(2 * Mathf.PI * (55 - 25 * t) * t) * Mathf.Exp(-t * 2.5f)) * .6f; });
            clips["music"] = Make("music", 32, Music, true);
            var rg = new GameObject("RainBed"); rg.transform.SetParent(transform, false); rain = rg.AddComponent<AudioSource>(); rain.clip = clips["rain"]; rain.loop = true; rain.volume = 0; rain.Play(); rg.AddComponent<AudioLowPassFilter>().cutoffFrequency = 2600; hum = Loop(clips["hum"], 0); engine = Loop(clips["engine"], 0); thrust = Loop(clips["thrust"], 0);
            one = gameObject.AddComponent<AudioSource>();
            for (int i = 0; i < pool.Length; i++) pool[i] = gameObject.AddComponent<AudioSource>();
            music = Loop(clips["music"], .22f);
        }

        /// <summary>World sound: fades out with distance from the camera (traffic knocks, pedestrians), never heard across the city.</summary>
        public static void PlayAt(string n, Vector3 pos, float vol = 1, float pitch = 1, float range = 35)
        {
            var cam = Camera.main; if (cam == null) return;
            float k = 1 - Vector3.Distance(cam.transform.position, pos) / range; if (k <= .03f) return;
            Play(n, vol * k * k, pitch);
        }
        static float lastAt; static string lastN;
        public static void Play(string n, float vol = 1, float pitch = 1)
        {
            if (n == lastN && Time.unscaledTime - lastAt < .06f) return;   // stacked copies of one clip pop
            lastN = n; lastAt = Time.unscaledTime;
            if (I == null || !I.clips.TryGetValue(n, out var c)) return;
            float v = vol * Save.D.volume;
            if (Mathf.Approximately(pitch, 1)) { I.one.PlayOneShot(c, v); return; }
            var a = I.pool[I.poolI = (I.poolI + 1) % I.pool.Length]; a.pitch = pitch; a.PlayOneShot(c, v);
        }
        public static void MusicVolume(float k) { if (I != null) I.music.volume = .22f * k; }

        // a slow minor synthwave loop: pads, sub bass on the beat, a soft arpeggio, gently pumped (8 bars, 32 s)
        static float Note(int midi) => 440f * Mathf.Pow(2, (midi - 69) / 12f);
        static readonly int[][] Chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 50, 53, 57 }, new[] { 52, 56, 59 } };
        static float Music(float t)
        {
            float bar = 4f; int b = Mathf.FloorToInt(t / bar) % 8; float tb = t - Mathf.Floor(t / bar) * bar; var ch = Chords[b];
            float beat = .5f; float tbeat = tb % beat; float pump = .55f + .45f * Mathf.Clamp01(tbeat / .35f);
            float pad = 0; foreach (var m in ch) { float f = Note(m); pad += (Mathf.Sin(2 * Mathf.PI * f * t) + .5f * Mathf.Sin(2 * Mathf.PI * f * 1.003f * 2 * t) + .25f * Mathf.Sin(2 * Mathf.PI * f * .997f * 3 * t)) / 1.75f; }
            pad *= .09f * pump * Mathf.Clamp01(tb * 2) * Mathf.Clamp01((bar - tb) * 6 + .3f);
            float fb = Note(ch[0] - 24); float bass = Mathf.Sin(2 * Mathf.PI * fb * t) * Mathf.Exp(-tbeat * 5) * .22f;
            float step = .125f; int si = Mathf.FloorToInt(tb / step); float ts = tb - si * step; int note = ch[(si * 2 + si / 3) % 3] + 12 + (si % 8 == 7 ? 12 : 0);
            float arp = Mathf.Sin(2 * Mathf.PI * Note(note) * t) * Mathf.Exp(-ts * 18) * .06f * (b % 2 == 0 || si % 2 == 0 ? 1 : .5f);
            float hat = (tbeat > .24f && tbeat < .27f) ? (Mathf.Sin(t * 91234.7f) * .5f) * Mathf.Exp(-(tbeat - .24f) * 120) * .05f : 0;
            return pad + bass + arp + hat;
        }

        void Update()
        {
            var c = Cab.I != null ? Cab.I.GetComponent<CabController>() : null;
            MusicVolume(Save.D.music ? Save.D.volume : 0);
            // ambience follows the master volume; rain is a soft bed, louder only while driving
            float mv = Save.D.volume; bool drv = Game.I != null && Game.I.state == Game.State.Drive;
            rain.volume = Mathf.Lerp(rain.volume, (drv ? .06f : .025f) * mv, Time.deltaTime * 2); hum.volume = Mathf.Lerp(hum.volume, (drv ? .08f : .04f) * mv, Time.deltaTime * 2);
            if (c == null || Game.I == null || Game.I.state != Game.State.Drive) { engine.volume = 0; thrust.volume = 0; return; }
            float s = Mathf.Clamp01(c.Speed / 50);
            engine.pitch = .6f + s * 1.6f + (c.boosting ? .3f : 0); engine.volume = Mathf.Lerp(engine.volume, (.06f + s * .1f) * Save.D.volume, Time.deltaTime * 4);
            thrust.volume = Mathf.Lerp(thrust.volume, c.fold * (.04f + (c.climbIn ? .05f : 0) + s * .04f) * Save.D.volume, Time.deltaTime * 3);
            thrust.pitch = .7f + s * .6f;
        }
    }
}
