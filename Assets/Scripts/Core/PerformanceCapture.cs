using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NightShift
{
    public sealed class PerformanceCapture : MonoBehaviour
    {
        const int AudioSeconds = 12;
        float[] pcm;
        int audioCount, channels;
        volatile bool recording;
        readonly FrameTiming[] timing = new FrameTiming[1];

        void Awake() => pcm = new float[AudioSettings.outputSampleRate * AudioSeconds * 8];

        internal void StartListening()
        {
            audioCount = channels = 0;
            recording = true;
        }

        void OnAudioFilterRead(float[] data, int channelCount)
        {
            if (!recording || pcm == null || audioCount + data.Length > pcm.Length) return;
            channels = channelCount;
            Array.Copy(data, 0, pcm, audioCount, data.Length);
            System.Threading.Volatile.Write(ref audioCount, audioCount + data.Length);
        }

        internal void SaveListening(string path)
        {
            recording = false;
            int count = System.Threading.Volatile.Read(ref audioCount);
            if (count <= 0 || channels <= 0)
            {
                Debug.LogWarning("[Performance] empty audio recording");
                return;
            }
            int rate = AudioSettings.outputSampleRate;
            using var writer = new BinaryWriter(File.Create(path));
            void FourCC(string id) => writer.Write(System.Text.Encoding.ASCII.GetBytes(id));
            FourCC("RIFF"); writer.Write(36 + count * 2); FourCC("WAVE");
            FourCC("fmt "); writer.Write(16); writer.Write((short)1); writer.Write((short)channels);
            writer.Write(rate); writer.Write(rate * channels * 2); writer.Write((short)(channels * 2)); writer.Write((short)16);
            FourCC("data"); writer.Write(count * 2);
            for (int i = 0; i < count; i++)
                writer.Write((short)(Mathf.Clamp(pcm[i], -1, 1) * short.MaxValue));
            Debug.Log($"[Performance] audio {Path.GetFileName(path)} {count / (float)(channels * rate):F1}s");
        }

        internal IEnumerator Measure(string label, float seconds, Action step = null)
        {
            var frames = new List<double>();
            var cpu = new List<double>();
            var main = new List<double>();
            var render = new List<double>();
            var gpu = new List<double>();
            float end = Time.realtimeSinceStartup + seconds;
            ulong timestamp = 0;
            float renderScale = 0;
            while (Time.realtimeSinceStartup < end)
            {
                step?.Invoke();
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000);
                if (FrameTimingManager.GetLatestTimings(1, timing) == 0 || timing[0].frameStartTimestamp == timestamp) continue;
                var sample = timing[0];
                timestamp = sample.frameStartTimestamp;
                renderScale = sample.widthScale;
                cpu.Add(sample.cpuFrameTime);
                main.Add(sample.cpuMainThreadFrameTime - sample.cpuMainThreadPresentWaitTime);
                render.Add(sample.cpuRenderThreadFrameTime);
                if (sample.gpuFrameTime > 0) gpu.Add(sample.gpuFrameTime);
            }
            static string Distribution(List<double> samples)
            {
                if (samples.Count == 0) return "unavailable";
                samples.Sort();
                return $"{samples[samples.Count / 2]:F2}/{samples[(int)((samples.Count - 1) * .95)]:F2}/{samples[samples.Count - 1]:F2}";
            }
            Debug.Log($"[Performance] {label}: {frames.Count} frames; ms median/p95/max frame {Distribution(frames)}, CPU {Distribution(cpu)}, main {Distribution(main)}, render {Distribution(render)}, GPU {Distribution(gpu)}; render scale {renderScale:F2}");
        }
    }
}
