using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Window size and mode. The game starts at 1920x1080 borderless (not the monitor's native size, which can be 4K or
    /// ultrawide and breaks streaming through Parsec or OBS); Settings offers the rest. "-screen-width/-height" on the
    /// command line still win, because Unity applies them before this runs and we leave the size alone if they're given.
    /// </summary>
    public static class VideoMode
    {
        public static readonly string[] Sizes = { "1280 x 720", "1600 x 900", "1920 x 1080", "2560 x 1440", "3840 x 2160", "Native" };
        public static readonly string[] Modes = { "Borderless", "Windowed", "Fullscreen" };
        static readonly Vector2Int[] Px = { new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160) };

        public static void Apply(int size, int mode)
        {
            if (Application.isEditor) return;
            var fm = mode == 1 ? FullScreenMode.Windowed : mode == 2 ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow;
            var native = Screen.currentResolution;
            var px = size >= 0 && size < Px.Length ? Px[size] : new Vector2Int(native.width, native.height);
            // never ask for more than the monitor has
            px = new Vector2Int(Mathf.Min(px.x, native.width), Mathf.Min(px.y, native.height));
            Screen.SetResolution(px.x, px.y, fm);
        }

        public static void Boot()
        {
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-screen-width" || a == "-screen-height") return;
            Apply(Save.D.resolution, Save.D.windowMode);
        }
    }
}
