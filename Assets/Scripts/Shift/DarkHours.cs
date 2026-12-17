using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The two moments that frame every night. At 00:00 the conductor goes to sleep: every traffic signal in the city drops
    /// to a blinking amber. At 05:00 it wakes: the Dawn Wave, the only warm light the game ever shows (pink and gold),
    /// rolls out of the core and claims every manual car still on a live street.
    /// </summary>
    public static class DarkHours
    {
        /// <summary>True from 00:00 until the night ends: Signals blink amber instead of cycling.</summary>
        public static bool Blinking;
        public static void Begin() { Blinking = true; }
        public static void End() { Blinking = false; DawnWave.Stop(); }
    }

    /// <summary>The Dawn Wave overlay during the finale: a pink-gold front that fills the screen edge as 05:00 nears.</summary>
    public class DawnWave : MonoBehaviour
    {
        public static DawnWave I;
        public static readonly Color Pink = UI.Hex("FF8FA3"), Gold = UI.Hex("FFC857");
        RawImage edge, sky; Text count, label; float total = 180; int lastSec = -1;

        public static void Begin(float seconds)
        {
            Stop();
            var layer = ShiftUI.Layer("DawnWave"); I = layer.gameObject.AddComponent<DawnWave>(); I.total = Mathf.Max(1, seconds); I.Build(layer);
        }
        public static void Stop() { if (I != null) Destroy(I.gameObject); I = null; }

        void Build(RectTransform layer)
        {
            var t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) { float k = y / 63f; var c = Color.Lerp(Gold, Pink, k); c.a = Mathf.Pow(1 - k, 2.2f); t.SetPixel(0, y, c); }
            t.Apply();
            edge = UI.Raw(layer, t, new Vector2(.5f, 0), Vector2.zero, new Vector2(1920, 420), new Vector2(.5f, 0)); edge.raycastTarget = false;
            edge.rectTransform.anchorMin = new Vector2(0, 0); edge.rectTransform.anchorMax = new Vector2(1, 0); edge.rectTransform.sizeDelta = new Vector2(0, 420);
            var top = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++) { float k = y / 31f; var c = Color.Lerp(Pink, Gold, k); c.a = Mathf.Pow(k, 2f) * .6f; top.SetPixel(0, y, c); }
            top.Apply();
            sky = UI.Raw(layer, top, new Vector2(.5f, 1), Vector2.zero, new Vector2(1920, 260), new Vector2(.5f, 1)); sky.raycastTarget = false;
            sky.rectTransform.anchorMin = new Vector2(0, 1); sky.rectTransform.anchorMax = new Vector2(1, 1); sky.rectTransform.sizeDelta = new Vector2(0, 260);
            label = ShiftUI.Outlined(UI.Txt(layer, "DAWN WAVE", UI.Px, 13, Pink, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -196), new Vector2(400, 20), null, .4f));
            count = ShiftUI.Outlined(UI.Txt(layer, "", UI.Num, 46, Gold, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -216), new Vector2(400, 56), null, .05f));
        }

        void Update()
        {
            var R = Run.I; if (R == null || R.finale == null) return;
            float left = Mathf.Max(0, R.finale.t), k = 1 - left / total;
            float pulse = left < 12 ? .5f + .5f * Mathf.Sin(Time.time * 9) : 0;
            edge.color = new Color(1, 1, 1, Mathf.Clamp01(k * k * .9f + pulse * .25f));
            sky.color = new Color(1, 1, 1, Mathf.Clamp01(k * .8f));
            count.text = $"{(int)(left / 60)}:{(int)(left % 60):00}";
            int s = Mathf.CeilToInt(left); if (s != lastSec && s <= 10 && s > 0) { lastSec = s; Sfx.Play("tick", .7f, .7f + (10 - s) * .05f); }
            label.text = left > 30 ? "DAWN WAVE" : left > 10 ? "THE CITY IS WAKING UP" : "LAND ON THE CROWN";
        }
    }
}
