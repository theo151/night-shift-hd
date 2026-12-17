using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using System.Runtime.InteropServices;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Night Shift → Look Dev → Watch memory: counts every loaded object by type and name, waits, counts again, and
    /// writes what grew to Captures/memory_HHmmss.txt. For hunting leaks while the game runs in the Editor.
    /// Editor-only; nothing here ships in a build.
    /// </summary>
    public static class MemoryWatch
    {
        const float Seconds = 90;

        sealed class Snap
        {
            public float time; public int frame;
            public long process, allocated, reserved, monoUsed, monoHeap, gfx;
            public readonly Dictionary<string, (int n, long bytes)> types = new();
            public readonly Dictionary<string, int> named = new();
        }

        static Snap first; static double due;

        [StructLayout(LayoutKind.Sequential)]
        struct Counters { public uint cb, faults; public System.UIntPtr peakWorking, working, peakPaged, paged, peakNonPaged, nonPaged, pagefile, peakPagefile, priv; }
        [DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(System.IntPtr process, out Counters c, uint size);
        [DllImport("kernel32.dll")] static extern System.IntPtr GetCurrentProcess();
        static long Private()
        {
            try { if (GetProcessMemoryInfo(GetCurrentProcess(), out var c, (uint)Marshal.SizeOf<Counters>())) return (long)c.priv.ToUInt64(); } catch { }
            return 0;
        }

        /// <summary>One line of totals appended to Captures/memory_log.txt: for comparing across play sessions.</summary>
        [MenuItem("Night Shift/Look Dev/Watch memory: log a line")]
        static void LogLine()
        {
            var s = Take();
            long mesh = s.types.TryGetValue("Mesh", out var m) ? m.bytes : 0, tex = s.types.TryGetValue("Texture2D", out var t) ? t.bytes : 0;
            int meshes = m.n, objects = s.types.Values.Sum(v => v.n);
            var line = $"{System.DateTime.Now:HH:mm:ss}  {(Application.isPlaying ? "PLAY" : "edit")}  private {MB(s.process),11}  allocated {MB(s.allocated),11}  reserved {MB(s.reserved),11}  gfx {MB(s.gfx),11}  managed {MB(s.monoUsed),9}  meshes {meshes,6} {MB(mesh),11}  tex2d {MB(tex),10}  objects {objects,7}";
            var dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures"); Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "memory_log.txt"), line + "\n");
            Debug.Log("[Memory] " + line);
        }

        [MenuItem("Night Shift/Look Dev/Watch memory (90 s)", true)] static bool CanWatch() => first == null;
        [MenuItem("Night Shift/Look Dev/Watch memory (90 s)")]
        static void Watch()
        {
            first = Take(); due = EditorApplication.timeSinceStartup + Seconds;
            EditorApplication.update += Tick;
            Debug.Log($"[Memory] watching for {Seconds:0} s");
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < due) return;
            EditorApplication.update -= Tick;
            var a = first; first = null;
            try { Write(a, Take()); } catch (System.Exception e) { Debug.LogException(e); }
        }

        static Snap Take()
        {
            var s = new Snap
            {
                time = Time.realtimeSinceStartup, frame = Time.frameCount,
                allocated = Profiler.GetTotalAllocatedMemoryLong(), reserved = Profiler.GetTotalReservedMemoryLong(),
                monoUsed = Profiler.GetMonoUsedSizeLong(), monoHeap = Profiler.GetMonoHeapSizeLong(),
                gfx = Profiler.GetAllocatedMemoryForGraphicsDriver()
            };
            s.process = Private();
            foreach (var o in Resources.FindObjectsOfTypeAll<Object>())
            {
                if (!o) continue;
                string t = o.GetType().Name; long b = Profiler.GetRuntimeMemorySizeLong(o);
                s.types.TryGetValue(t, out var v); s.types[t] = (v.n + 1, v.bytes + b);
                string k = t + "  \"" + o.name + "\"";
                s.named.TryGetValue(k, out int c); s.named[k] = c + 1;
            }
            return s;
        }

        static string MB(long b) => (b / 1048576.0).ToString("0.0") + " MB";

        static void Write(Snap a, Snap b)
        {
            var sb = new StringBuilder();
            float dt = Mathf.Max(.01f, b.time - a.time); int frames = Mathf.Max(1, b.frame - a.frame);
            sb.AppendLine($"Memory watch  {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}   playing: {Application.isPlaying}   {dt:0.0} s, {frames} frames");
            sb.AppendLine();
            void Row(string label, long x, long y) => sb.AppendLine($"{label,-26}{MB(x),12} -> {MB(y),12}   {(y - x) / dt / 1048576.0,8:+0.00;-0.00} MB/s");
            Row("process private", a.process, b.process);
            Row("unity allocated", a.allocated, b.allocated);
            Row("unity reserved", a.reserved, b.reserved);
            Row("graphics driver", a.gfx, b.gfx);
            Row("managed used", a.monoUsed, b.monoUsed);
            Row("managed heap", a.monoHeap, b.monoHeap);
            sb.AppendLine();
            sb.AppendLine("Object types that grew (count, memory):");
            foreach (var t in b.types.Keys.Union(a.types.Keys)
                         .Select(k => (k, a.types.TryGetValue(k, out var x) ? x : default, b.types.TryGetValue(k, out var y) ? y : default))
                         .Where(r => r.Item3.n != r.Item2.n || r.Item3.bytes != r.Item2.bytes)
                         .OrderByDescending(r => r.Item3.bytes - r.Item2.bytes).Take(30))
                sb.AppendLine($"  {t.k,-34}{t.Item2.n,8} -> {t.Item3.n,8}   {MB(t.Item3.bytes - t.Item2.bytes),12}");
            sb.AppendLine();
            sb.AppendLine("Named objects that multiplied:");
            foreach (var r in b.named.Select(kv => (kv.Key, d: kv.Value - (a.named.TryGetValue(kv.Key, out int c) ? c : 0)))
                         .Where(r => r.d != 0).OrderByDescending(r => r.d).Take(40))
                sb.AppendLine($"  {r.d,+7:+0;-0}  {r.Key}");
            sb.AppendLine();
            sb.AppendLine("Largest meshes now:");
            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>().OrderByDescending(x => Profiler.GetRuntimeMemorySizeLong(x)).Take(20))
                sb.AppendLine($"  {MB(Profiler.GetRuntimeMemorySizeLong(m)),11}  {m.vertexCount,9} verts  readable {m.isReadable,-5}  \"{m.name}\"");
            sb.AppendLine();
            sb.AppendLine("Largest object types now:");
            foreach (var t in b.types.OrderByDescending(kv => kv.Value.bytes).Take(15))
                sb.AppendLine($"  {t.Key,-34}{t.Value.n,8}   {MB(t.Value.bytes),12}");
            var dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures"); Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"memory_{System.DateTime.Now:HHmmss}.txt"); File.WriteAllText(path, sb.ToString());
            Debug.Log("[Memory] wrote " + path);
        }
    }
}
