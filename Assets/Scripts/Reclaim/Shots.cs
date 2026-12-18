using System.Collections;
using System.IO;
using UnityEngine;
using NightShift;

namespace Reclaim
{
    /// <summary>-reclaimshots &lt;dir&gt;: once the district is dressed, frame a set of fixed views, save 1920x1080 stills
    /// (letterboxed like the game), then quit. Run with -reclaimoff for the matching "before" set.
    /// Extra: -reclaimview name to shoot one view only.</summary>
    public class Shots : MonoBehaviour
    {
        public string dir;
        const float P = City.P;
        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            float t = 0;
            while ((Director.I == null || !Director.I.ready || Game.I == null || !Game.I.prepared || ChaseCam.I == null) && t < 400) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(4);
            // The title suspends the world camera. Resume it for the standalone review path.
            Screens.I.ClearAll();
            Look.I.cam.gameObject.SetActive(true);
            Look.I.cam.enabled = true;
            var only = Entry.ArgValue("-reclaimview");
            var cab = Game.I.car ? Game.I.car.transform.position : new Vector3(82.7f, 0, 102);
            var views = new (string name, Vector3 at, Vector3 look, float fov)[]
            {
                ("Arcade", new Vector3(172,1.72f,209), new Vector3(189,4,216), 63),
                ("Foundry", new Vector3(179,1.7f,205), new Vector3(190,3,197), 61),
                ("Exchange", new Vector3(180,1.65f,241), new Vector3(186,2,226), 61),
                ("Street", new Vector3(83.98f,1.72f,128), new Vector3(83.98f,1.775f,127), 74),
                ("Hero", cab + new Vector3(-1.2f, 1.25f, -9.5f), cab + new Vector3(1.5f, 16f, 480f), 46),
                ("Avenue", new Vector3(1 * P + 5.5f, 1.7f, 3 * P + 52), new Vector3(1 * P + 2, 70, 9 * P), 58),
                ("Underpass", new Vector3(4 * P + 20, 2.2f, 9 * P + 3.5f), new Vector3(12 * P, 34, 9 * P - 6), 60),
                ("Deck", new Vector3(2 * P + 30, 22.9f, 9 * P - 3.5f), new Vector3(12 * P, 45, 9 * P + 4), 55),
                ("Canyon", new Vector3(9 * P - 5, 1.7f, 5 * P + 12), new Vector3(9.5f * P, 150, 5.5f * P), 72),
                ("Crossing", new Vector3(10 * P + 3, 2.0f, 2 * P + 30), new Vector3(10 * P - 2, 30, 9 * P), 58),
                ("Skyline", new Vector3(-220, 150, -260), new Vector3(5 * P, 70, 6 * P), 55),
                ("Market", new Vector3(5 * P - 6, 1.8f, 6 * P + 20), new Vector3(5 * P + 30, 40, 8.5f * P), 60),
                ("Ref2", new Vector3(4 * P + 14, 1.55f, 9 * P - 6.5f), new Vector3(12 * P, 22, 9 * P - 2), 62),
                ("Towers", new Vector3(6 * P + 2, 1.7f, 2 * P + 40), new Vector3(6 * P - 6, 95, 8 * P), 66),
            };
            if (Entry.Arg("-reclaimdump")) Dump.Run(dir);
            if (Entry.Arg("-reclaimzscan")) ZScan.Run();
            ChaseCam.I.enabled = false;
            foreach (var v in views)
            {
                if (only != null && System.Array.IndexOf(only.Split(','), v.name) < 0) continue;
                yield return Frame(v.name, v.at, v.look, v.fov);
            }
            Debug.Log("[Reclaim] shots done");
            Application.Quit();
        }

        IEnumerator Frame(string name, Vector3 at, Vector3 look, float fov)
        {
            var cam = Look.I.cam; ChaseCam.I.enabled = false;
            cam.transform.position = at; cam.transform.LookAt(look); cam.fieldOfView = fov;
            const int W = 1920, H = 1080;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture; cam.targetTexture = rt;
            // settle first (streaming, shader variants, acceleration structures), then measure, with the CPU / GPU split
            // shot.move = m/s: dolly the camera forward through the shot, the way a player sees it (temporal artefacts show up)
            float mv = float.TryParse(Tune.Get("shot.move", "0"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var mvv) ? mvv : 0;
            var fwd = look - at; fwd.y = 0; fwd = fwd.normalized; float el = 0;
            void Place() { var p = at + fwd * mv * el; cam.transform.position = p; cam.transform.LookAt(look + fwd * mv * el); }
            float t = 0; int frames = 0; while (t < 2.5f) { Place(); t += Time.unscaledDeltaTime; el += Time.unscaledDeltaTime; yield return null; }
            t = 0; double cpu = 0, gpu = 0, rth = 0; int n = 0; var ft = new FrameTiming[1];
            while (t < 4f) { Place(); t += Time.unscaledDeltaTime; el += Time.unscaledDeltaTime; frames++;
                FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { cpu += ft[0].cpuMainThreadFrameTime; rth += ft[0].cpuRenderThreadFrameTime; gpu += ft[0].gpuFrameTime; n++; }
                yield return null; }
            Debug.Log($"[Reclaim] {name}: {frames / t:0} fps" + (n > 0 ? $"  (cpu main {cpu / n:0.0} ms, render thread {rth / n:0.0} ms, gpu {gpu / n:0.0} ms)" : ""));
            yield return new WaitForEndOfFrame();
            var act = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            if (Atmos.LetterboxOn)
            {
                int bar = Mathf.RoundToInt(H * Atmos.Bar); var black = new Color32[W * bar]; tex.SetPixels32(0, 0, W, bar, black); tex.SetPixels32(0, H - bar, W, bar, black);
            }
            tex.Apply(); RenderTexture.active = act; cam.targetTexture = prev; rt.Release(); Destroy(rt);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG()); Destroy(tex);
            Debug.Log("[Reclaim] saved " + name);
        }
    }
}
