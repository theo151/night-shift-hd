using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The overhaul's own overlay canvas. It sits above the HUD and the game's screens (sorting order 20) so that Red
    /// Lights, the plate press, the mirror, the Dawn Wave and the Shift Receipt can draw without touching the screens
    /// the game already builds. Same 1920×1080 reference and the same UI kit (fonts, frames, colours).
    /// </summary>
    public static class ShiftUI
    {
        static Canvas canvas; static RectTransform root;

        public static RectTransform Root
        {
            get
            {
                if (root) return root;
                UI.Init();
                var go = new GameObject("ShiftCanvas"); Object.DontDestroyOnLoad(go);
                canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20;
                var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1;
                go.AddComponent<GraphicRaycaster>();
                root = (RectTransform)go.transform;
                return root;
            }
        }

        /// <summary>A full-screen layer under the shift canvas.</summary>
        public static RectTransform Layer(string name, Color? backdrop = null)
        {
            var l = UI.Fill(Root, name);
            if (backdrop.HasValue) { var img = l.gameObject.AddComponent<Image>(); img.color = backdrop.Value; img.raycastTarget = true; }
            return l;
        }

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        /// <summary>A solid dark glass card with a thin edge and an accent tick in the top-left: the overhaul's panel.</summary>
        public static RectTransform Card(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color accent, Vector2? pivot = null, float alpha = .93f)
        {
            var rt = UI.Node(parent, name, anchor, pos, size, pivot);
            var bg = rt.gameObject.AddComponent<Image>(); bg.sprite = UI.Rounded("shiftcard", Color.white, Color.clear, 5, 0); bg.type = Image.Type.Sliced;
            bg.color = new Color(.022f, .034f, .052f, alpha); bg.raycastTarget = false;
            var edge = UI.Img(rt, new Color(1, 1, 1, .16f), new Vector2(.5f, .5f), Vector2.zero, size); edge.sprite = UI.Rounded("shiftedge", Color.clear, Color.white, 5, 0); edge.type = Image.Type.Sliced; edge.raycastTarget = false;
            UI.Img(rt, accent, new Vector2(0, 1), new Vector2(0, 0), new Vector2(Mathf.Min(120, size.x * .3f), 3)).raycastTarget = false;
            UI.Img(rt, accent, new Vector2(0, 1), new Vector2(0, 0), new Vector2(3, Mathf.Min(40, size.y * .4f))).raycastTarget = false;
            return rt;
        }

        /// <summary>A solid pixel dot.</summary>
        public static Image Dot(Transform p, Color c, Vector2 anchor, Vector2 pos, float size)
        {
            var d = UI.Img(p, c, anchor, pos, new Vector2(size, size)); d.sprite = UI.Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0); return d;
        }

        /// <summary>Text with a dark outline, for text that sits on the world.</summary>
        public static Text Outlined(Text t, float a = .75f) { t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, a); return t; }

        /// <summary>Fades a canvas group in or out over unscaled time.</summary>
        public static System.Collections.IEnumerator Fade(CanvasGroup g, float from, float to, float secs)
        {
            float t = 0; while (t < secs && g) { t += Time.unscaledDeltaTime; g.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / secs)); yield return null; }
            if (g) g.alpha = to;
        }
    }
}
