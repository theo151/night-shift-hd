using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>Builds and mixes the original score, interface cues and layered vehicle and city sound.</summary>
    public partial class Sfx : MonoBehaviour
    {
        /// <summary>The getaway cooldown: the music cuts and the rain comes up.</summary>
        public static bool Silence;
        static Sfx I; AudioSource rain, rainOpen, hum, engine, thrust, music; readonly AudioSource[] pool = new AudioSource[16]; int poolI; readonly Dictionary<string, AudioClip> clips = new(); readonly Dictionary<string,float> lastCue = new(); AudioLowPassFilter cabinRain;
        const int SR = 44100;
        AudioSource streetVoice;
        AudioClip[] streetPhrases;
        float streetVoiceEnd;
        int streetVoiceVariant = -1;
        readonly System.Random streetVoiceRandom = new();

        public static void Create() { var go = new GameObject("Sfx"); DontDestroyOnLoad(go); I = go.AddComponent<Sfx>(); I.Build(); }

        AudioClip Make(string n, float secs, System.Func<float, float> f, bool loop = false)
        {
            int len = (int)(secs * SR); var d = new float[len];
            for (int i = 0; i < len; i++) d[i] = f(i / (float)SR);
            if (loop) { int x = SR / 20; for (int i = 0; i < x; i++) { float a = i / (float)x; d[i] = d[i] * a + d[len - x + i] * (1 - a); } System.Array.Resize(ref d, len - x); }
            var c = AudioClip.Create(n, d.Length, 1, SR, false); c.SetData(d, 0); return c;
        }
        AudioSource Loop(AudioClip c, float vol) { var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = vol; s.Play(); return s; }

        // Independent left/right sheets of fine rain, with sparse short impacts on hard surfaces.
        static AudioClip RainSheet()
        {
            const int overlap = SR / 10, frames = SR * 9;
            var data = new float[(frames + overlap) * 2];
            var rng = new System.Random(7421);
            for (int channel = 0; channel < 2; channel++)
            {
                float fast = 0, slow = 0, drop = 0;
                for (int i = 0; i < frames + overlap; i++)
                {
                    float white = (float)rng.NextDouble() * 2 - 1;
                    fast += .58f * (white - fast);
                    slow += .065f * (fast - slow);
                    if (rng.NextDouble() < 48.0 / SR) drop = .09f + .20f * (float)rng.NextDouble();
                    drop *= .994f;
                    data[2*i + channel] = .19f * (fast - slow) + .20f * slow + drop * (white - fast);
                }
            }
            for (int i = 0; i < overlap * 2; i++)
                data[i] = Mathf.Lerp(data[frames * 2 + i], data[i], (i / 2) / (float)overlap);
            System.Array.Resize(ref data, frames * 2);
            var clip = AudioClip.Create("Rain on the avenue", frames, 2, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Build()
        {
            var rnd = new System.Random(3);
            clips["rain"] = Resources.Load<AudioClip>("StreetAudio/RainLoop");
            if (!clips["rain"])
            {
                float lp = 0, lp2 = 0;
                clips["rain"] = Make("rain", 4, t =>
                {
                    float white=(float)rnd.NextDouble()*2-1;
                    lp += (white-lp)*.35f;
                    lp2 += (lp-lp2)*.2f;
                    return (lp-lp2)*.6f;
                },true);
            }
            var dialogue = new GameObject("Street dialogue");
            dialogue.transform.SetParent(transform,false);
            streetVoice=dialogue.AddComponent<AudioSource>();
            streetVoice.playOnAwake=false;
            streetVoice.spatialBlend=.40f;
            streetVoice.rolloffMode=AudioRolloffMode.Linear;
            streetVoice.minDistance=3;
            streetVoice.maxDistance=19;
            streetVoice.dopplerLevel=0;
            streetVoice.priority=90;
            streetPhrases=new[]
            {
                Resources.Load<AudioClip>("StreetAudio/StreetVoice1"),
                Resources.Load<AudioClip>("StreetAudio/StreetVoice2"),
                Resources.Load<AudioClip>("StreetAudio/StreetVoice3")
            };
            if (Capture.Requested(out _))
                Debug.Log($"[Street audio QA] rain {clips["rain"].length:F3}s, {System.Array.FindAll(streetPhrases, clip => clip).Length} dialogue clips");
            float h1 = 0;
            clips["hum"] = Make("hum", 6, t => { float w = (float)rnd.NextDouble() * 2 - 1; h1 += (w - h1) * .01f; return h1 * 2.5f + Mathf.Sin(t * 2 * Mathf.PI * 55) * .02f; }, true);
            clips["bump"] = Make("bump", .5f, t => (((float)rnd.NextDouble() * 2 - 1) * .6f + Mathf.Sin(2 * Mathf.PI * 60 * t)) * Mathf.Exp(-t * 9));
            clips["chime"] = Make("chime", 1.4f, t => (Mathf.Sin(2 * Mathf.PI * 880 * t) * Mathf.Exp(-t * 3) + Mathf.Sin(2 * Mathf.PI * 1318.5f * Mathf.Max(0, t - .12f)) * Mathf.Exp(-Mathf.Max(0, t - .12f) * 3) * (t > .12f ? 1 : 0)) * .3f);
            clips["coin"] = Make("coin", .6f, t => (Mathf.Sin(2 * Mathf.PI * 1567 * t) + Mathf.Sin(2 * Mathf.PI * 2093 * t) * (t > .08f ? 1 : 0)) * Mathf.Exp(-t * 6) * .25f);
            clips["horn"] = Make("horn", .5f, t => (Mathf.Sin(2 * Mathf.PI * 415 * t) + Mathf.Sin(2 * Mathf.PI * 523 * t)) * .18f * Mathf.Clamp01((.5f - t) * 10));
            clips["tick"] = Make("tick", .05f, t => Mathf.Sin(2 * Mathf.PI * 1800 * t) * Mathf.Exp(-t * 90) * .4f);
            clips["hit"] = Make("hit", .45f, t => (((float)rnd.NextDouble() * 2 - 1) * .7f * Mathf.Exp(-t * 14) + Mathf.Sin(2 * Mathf.PI * (90 - 60 * t) * t) * Mathf.Exp(-t * 7)) * .55f);
            float wl = 0; clips["whoosh"] = Make("whoosh", .55f, t => { float w = (float)rnd.NextDouble() * 2 - 1; wl += (w - wl) * (.05f + .4f * t); return wl * Mathf.Sin(Mathf.PI * t / .55f) * .9f; });
            float bl = 0; clips["boom"] = Make("boom", 1.4f, t => { float w = (float)rnd.NextDouble() * 2 - 1; bl += (w - bl) * .06f; return (bl * 2.2f * Mathf.Exp(-t * 3) + Mathf.Sin(2 * Mathf.PI * (55 - 25 * t) * t) * Mathf.Exp(-t * 2.5f)) * .6f; });
            clips["music"] = Make("music", 32, Music, true);
            BuildStreetClips();
            BuildSignatureClips();
            var rg = new GameObject("RainBed"); rg.transform.SetParent(transform, false); rain = rg.AddComponent<AudioSource>(); rain.clip = clips["rain"]; rain.loop = true; rain.volume = 0; rain.Play(); cabinRain=rg.AddComponent<AudioLowPassFilter>(); cabinRain.cutoffFrequency = 4200; cabinRain.lowpassResonanceQ = 1;
            // Keep the recording behind a low-pass filter. The exposed layer is diffuse stereo rain.
            var ro = new GameObject("RainOpen"); ro.transform.SetParent(transform, false); rainOpen = ro.AddComponent<AudioSource>(); rainOpen.clip = RainSheet(); rainOpen.loop = true; rainOpen.volume = 0; rainOpen.Play(); hum = Loop(clips["hum"], 0); engine = Loop(clips["driveMotor"], 0); thrust = Loop(clips["liftField"], 0);
            BuildVehicleLayers();
            if (Capture.Requested(out _))
            {
                ReportLoop(engine.clip);
                ReportLoop(thrust.clip);
            }
            for (int i = 0; i < pool.Length; i++) pool[i] = gameObject.AddComponent<AudioSource>();
            music = Loop(clips["music"], .22f);
        }

        static void ReportLoop(AudioClip clip)
        {
            var samples=new float[clip.samples];
            if (!clip.GetData(samples,0)) return;
            int period=clip.frequency/4;
            float low=float.PositiveInfinity, high=0;
            for (int start=0;start+period<=samples.Length;start+=period)
            {
                double sum=0;
                for (int i=start;i<start+period;i++) sum+=samples[i]*samples[i];
                float rms=Mathf.Sqrt((float)(sum/period));
                low=Mathf.Min(low,rms);
                high=Mathf.Max(high,rms);
            }
            float seam=Mathf.Abs(samples[0]-samples[samples.Length-1]);
            Debug.Log($"[Glassline audio QA] {clip.name}, quarter-second RMS spread={(high-low):F6}, wrap delta={seam:F6}");
        }

        /// <summary>World sound: fades out with distance from the camera (traffic knocks, pedestrians), never heard across the city.</summary>
        public static void PlayAt(string n, Vector3 pos, float vol = 1, float pitch = 1, float range = 35)
        {
            if (I != null) I.WorldOneShot(n, pos, vol, pitch, range);
        }
        public static void Play(string name, float volume = 1, float pitch = 1)
        {
            if (!I || !I.clips.TryGetValue(name,out var clip)) return;
            float now=Time.unscaledTime;
            if (I.lastCue.TryGetValue(name,out var last) && now-last<.044f) return;
            I.lastCue[name]=now;
            for(int attempt=0;attempt<I.pool.Length;attempt++)
            {
                var source=I.pool[I.poolI++ % I.pool.Length];
                if(source.isPlaying) continue;
                source.pitch=pitch;
                source.clip=clip;
                source.volume=Mathf.Clamp01(volume*Save.D.volume*.78f);
                source.Play();
                return;
            }
        }
        internal static void PlayStreetDialogue(Vector3 speaker, float length)
        {
            if (!I) return;
            int choices = I.streetPhrases.Length;
            int variant = I.streetVoiceVariant < 0
                ? I.streetVoiceRandom.Next(choices)
                : (I.streetVoiceVariant + I.streetVoiceRandom.Next(1,choices)) % choices;
            var phrase = I.streetPhrases[variant];
            if (!phrase) return;
            I.streetVoiceVariant = variant;
            I.streetVoice.Stop();
            I.streetVoice.transform.position = speaker;
            I.streetVoice.clip = phrase;
            I.streetVoice.pitch = .93f + .13f * (float)I.streetVoiceRandom.NextDouble();
            I.streetVoice.volume = 0;
            I.streetVoice.timeSamples = 0;
            I.streetVoiceEnd = Time.unscaledTime + Mathf.Min(length,phrase.length/I.streetVoice.pitch) - .05f;
            I.streetVoice.Play();
            if (Capture.Requested(out _)) Debug.Log($"[Street audio QA] random dialogue uses {phrase.name}");
        }

        internal static void EndStreetDialogue()
        {
            if (I) I.streetVoiceEnd = 0;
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
            var cab = Game.I ? Game.I.car : null;

            float dt = Time.unscaledDeltaTime;
            float mv = Save.D.volume;
            bool driving = Game.I && Game.I.state == Game.State.Drive;
            // Rain exposure follows the sky visible from the listener.
            //   outside: stereo rain over the recording; inside a building: faint and muffled; walking towards a door it rises
            //   smoothly (Rain.Openness counts the sky the camera can see); in the cab with the door shut: softer and
            //   muffled again, but more present than indoors. Silent in menus.
            bool onFoot = Game.I && Game.I.state == Game.State.OnFoot;
            bool inShift = driving || onFoot || (Game.I && Game.I.state == Game.State.Paused);
            float open = Rain.I ? Rain.I.Openness : 1;
            bool cabinShut = driving && !CarEntry.DoorOpen;
            float openGain, mufGain, cutoff;
            if (cabinShut) { openGain = .025f * open; mufGain = .035f + .12f * open; cutoff = 1150; }
            else { float o = Mathf.SmoothStep(0, 1, open); openGain = .56f * o; mufGain = .045f + .11f * o; cutoff = Mathf.Lerp(480, 2450, o); }
            float rainK = inShift ? mv * (Silence ? 1.6f : 1) : 0;
            SetLayer(rainOpen, openGain * rainK, 1, dt, 2.5f);
            SetLayer(rain, mufGain * rainK, 1, dt, 2.5f);
            cabinRain.cutoffFrequency = Mathf.Lerp(cabinRain.cutoffFrequency, cutoff, 1 - Mathf.Exp(-dt * 4));
            if (streetVoice.isPlaying)
            {
                bool speak = Time.unscaledTime < streetVoiceEnd && driving;
                SetLayer(streetVoice, speak ? .53f * mv : 0, streetVoice.pitch, dt, speak ? 28 : 42);
                if (!speak && streetVoice.volume < .002f) streetVoice.Stop();
            }
            SetLayer(hum, (driving ? .11f : .055f) * mv, 1, dt, 2);
            bool dialogue=Encounters.I && Encounters.I.active!=null;
            SetLayer(music,Save.D.music && !Silence?mv*(dialogue?.067f:driving?.14f:.22f):0,1,dt,Silence?.8f:3);
            MixVehicle(cab, driving ? mv*(dialogue?.24f:1) : 0, dt);
            MixTraffic(cab, mv * WorldGain, dt);
        }
    }
}
