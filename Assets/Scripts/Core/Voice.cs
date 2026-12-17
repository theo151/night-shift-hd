using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Character voices: every character owns one voice (a bank of sung syllables in Resources/Voices/&lt;voice&gt;_NN)
    /// and always speaks with it. A line is "said" as a run of those syllables timed to the typewriter, with a little
    /// pitch movement per syllable and a rise on questions. Story calls come through a radio band-pass, so it sounds like
    /// the commlink. Unnamed street NPCs get one of eight voices picked from their name, so the same person always
    /// sounds the same.
    /// </summary>
    public class Voice : MonoBehaviour
    {
        static Voice I;
        readonly Dictionary<string, AudioClip[]> banks = new();
        AudioSource a, b; bool flip; Coroutine co; AudioLowPassFilter lp; AudioHighPassFilter hp; AudioDistortionFilter dist;

        static readonly Dictionary<string, string> Cast = new()
        {
            ["moss"] = "moss", ["vell"] = "vell", ["kiki"] = "kiki", ["nana"] = "nana", ["soo"] = "soo", ["juno"] = "juno",
            ["halcyon"] = "halcyon", ["salesman"] = "owl", ["owl"] = "owl", ["dolores"] = "dolores", ["pim"] = "pim",
            ["insomnia"] = "insomnia", ["meter"] = "meter", ["nerve"] = "nerve",
        };

        static void Ensure()
        {
            if (I) return;
            var go = new GameObject("Voices"); DontDestroyOnLoad(go); I = go.AddComponent<Voice>();
            I.a = I.Src(); I.b = I.Src();
            I.hp = go.AddComponent<AudioHighPassFilter>(); I.hp.cutoffFrequency = 320;
            I.lp = go.AddComponent<AudioLowPassFilter>(); I.lp.cutoffFrequency = 4600;
            I.dist = go.AddComponent<AudioDistortionFilter>(); I.dist.distortionLevel = .12f;
        }
        AudioSource Src() { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.priority = 40; return s; }

        /// <summary>The voice a speaker id or display name maps to. Narration has none.</summary>
        public static string Of(string who)
        {
            if (string.IsNullOrEmpty(who)) return null;
            var k = who.Trim().ToLowerInvariant();
            if (k == "narr" || k == "narrator") return null;
            if (Cast.TryGetValue(k, out var v)) return v;
            foreach (var kv in Cast) if (k.StartsWith(kv.Key)) return kv.Value;
            uint h = 2166136261; foreach (char c in k) h = (h ^ c) * 16777619;
            return "npc" + (h % 8);
        }

        AudioClip[] Bank(string v)
        {
            if (banks.TryGetValue(v, out var bk) && bk != null && bk.Length > 0 && bk[0]) return bk;
            var list = new List<AudioClip>();
            for (int i = 0; i < 12; i++) { var c = Resources.Load<AudioClip>($"Voices/{v}_{i:00}"); if (c) list.Add(c); }
            bk = list.ToArray(); banks[v] = bk; return bk;
        }

        /// <summary>Speak a line in this character's voice. radio = through the commlink filter; inner = a quieter, shorter murmur.</summary>
        public static void Say(string who, string text, bool radio = true, bool inner = false)
        {
            var v = Of(who); if (v == null || string.IsNullOrWhiteSpace(text)) { Stop(); return; }
            Ensure();
            if (I.co != null) I.StopCoroutine(I.co);
            I.hp.cutoffFrequency = radio ? 380 : 90; I.lp.cutoffFrequency = radio ? 4200 : 9000; I.dist.distortionLevel = radio ? .16f : 0;
            I.co = I.StartCoroutine(I.Run(v, text, inner));
        }
        public static void Stop() { if (I && I.co != null) { I.StopCoroutine(I.co); I.co = null; } }

        IEnumerator Run(string v, string text, bool inner)
        {
            var bank = Bank(v); if (bank.Length == 0) yield break;
            int words = 1; foreach (char c in text) if (c == ' ') words++;
            int n = Mathf.Clamp(Mathf.RoundToInt(words * 1.35f), 2, inner ? 7 : 22);
            bool question = text.TrimEnd().EndsWith("?");
            float vol = (inner ? .32f : .55f) * Save.D.volume;
            int last = -1;
            for (int i = 0; i < n; i++)
            {
                int k; do k = Random.Range(0, bank.Length); while (k == last && bank.Length > 1); last = k;
                var s = flip ? a : b; flip = !flip;
                float pitch = Random.Range(.95f, 1.06f);
                if (i == n - 1) pitch *= question ? 1.14f : .92f;
                s.pitch = pitch; s.volume = vol * Random.Range(.8f, 1f); s.clip = bank[k]; s.Play();
                float gap = bank[k].length / pitch * Random.Range(.72f, .9f);
                if (i > 0 && Random.value < .12f) gap += .09f;   // a breath between phrases
                yield return new WaitForSecondsRealtime(gap);
            }
            co = null;
        }
    }
}
