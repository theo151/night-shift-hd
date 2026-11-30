using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The v2.1 UI language, rebuilt for 1080p+: pixel fonts (Silkscreen for labels, Pixelify Sans for text, DotGothic16
    /// for Japanese), deep plum panels with amber 2-px frames and corner studs, red LCD money, cyan accents.
    /// Everything is built from code; one canvas at 1920×1080 reference.
    /// </summary>
    public static class UI
    {
        public static Font Label, Text_, Jp, Big;
        public static readonly Color Amber = Hex("ffb43a"), Gold = Hex("ffd36a"), Cyan = Hex("3ad6ff"), Pink = Hex("ff4fa0"), Red = Hex("ff3a3a"), Green = Hex("5affb0"),
            Ink = new(.035f, .02f, .06f, .88f), InkSolid = new(.04f, .025f, .07f, 1), Dim = new(1, 1, 1, .55f), White = new(.97f, .95f, 1f);
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        public static string Col(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
        static Sprite white;

        public static void Init()
        {
            Label = Resources.Load<Font>("Fonts/Silkscreen-Regular"); Text_ = Resources.Load<Font>("Fonts/PixelifySans"); Jp = Resources.Load<Font>("Fonts/DotGothic16"); Big = Resources.Load<Font>("Fonts/PixelifySans");
            var fb = Font.CreateDynamicFontFromOSFont("Arial", 32); Label ??= fb; Text_ ??= fb; Jp ??= fb; Big ??= fb;
            var t = new Texture2D(4, 4); var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255); t.SetPixels32(px); t.Apply();
            white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f));
        }

        public static RectTransform Node(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot ?? anchor; rt.anchoredPosition = pos; rt.sizeDelta = size; return rt;
        }
        public static RectTransform Fill(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
        }
        public static Image Img(Transform parent, Color c, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var rt = Node(parent, "Img", anchor, pos, size, pivot); var im = rt.gameObject.AddComponent<Image>(); im.sprite = white; im.color = c; im.raycastTarget = false; return im;
        }
        public static RawImage Raw(Transform parent, Texture tex, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var rt = Node(parent, "Raw", anchor, pos, size, pivot); var im = rt.gameObject.AddComponent<RawImage>(); im.texture = tex; im.raycastTarget = false; return im;
        }
        public static Text Txt(Transform parent, string s, Font f, int size, Color c, TextAnchor a, Vector2 anchor, Vector2 pos, Vector2 box, Vector2? pivot = null, bool shadow = true)
        {
            var rt = Node(parent, "Text", anchor, pos, box, pivot);
            var t = rt.gameObject.AddComponent<Text>(); t.font = f; t.fontSize = size; t.color = c; t.alignment = a; t.text = s; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; t.lineSpacing = 1.05f;
            if (shadow) { var sh = rt.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .75f); sh.effectDistance = new Vector2(2, -2); }
            return t;
        }
        /// <summary>A framed panel: plum fill, 2-px frame, 6-px corner studs.</summary>
        public static RectTransform Panel(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color frame, Vector2? pivot = null, Color? fill = null)
        {
            var bg = Img(parent, fill ?? Ink, anchor, pos, size, pivot); var t = bg.rectTransform;
            void Edge(Vector2 a, Vector2 p, Vector2 s) => Img(t, frame, a, p, s, a);
            Edge(new Vector2(0, 1), Vector2.zero, new Vector2(size.x, 2)); Edge(new Vector2(0, 0), Vector2.zero, new Vector2(size.x, 2));
            Edge(new Vector2(0, 1), Vector2.zero, new Vector2(2, size.y)); Edge(new Vector2(1, 1), Vector2.zero, new Vector2(2, size.y));
            foreach (var c in new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 0), new Vector2(1, 1) }) Img(t, frame, c, new Vector2(c.x > 0 ? 3 : -3, c.y > 0 ? 3 : -3), new Vector2(8, 8), c);
            return t;
        }
        public static Image Bar(Transform parent, Color c, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            Img(parent, new Color(1, 1, 1, .1f), anchor, pos, size, new Vector2(0, .5f));
            var b = Img(parent, c, anchor, pos, size, new Vector2(0, .5f)); return b;
        }
        public static void SetBar(Image b, float k, float width) { var s = b.rectTransform.sizeDelta; s.x = Mathf.Max(0, width * Mathf.Clamp01(k)); b.rectTransform.sizeDelta = s; }
    }

    /// <summary>A vertical (or horizontal) menu: arrows/WASD to move, Enter/Space/click to choose, Esc to go back.</summary>
    public class Menu : MonoBehaviour
    {
        public class Item { public RectTransform rt; public Image bg; public Text label, sub; public Action act; public bool locked; public Image frame; }
        public readonly List<Item> items = new(); public int sel; public bool horizontal; public Action back; public Action<int> onMove;
        public Color hi = UI.Amber;
        public Item Add(RectTransform rt, Image bg, Text label, Action act, Text sub = null)
        {
            var it = new Item { rt = rt, bg = bg, label = label, sub = sub, act = act }; items.Add(it);
            var btn = rt.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; int idx = items.Count - 1;
            btn.onClick.AddListener(() => { sel = idx; Choose(); });
            var trig = rt.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var e = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter }; e.callback.AddListener(_ => { if (sel != idx) { sel = idx; Sfx.Play("tick", .4f); onMove?.Invoke(sel); } }); trig.triggers.Add(e);
            bg.raycastTarget = true; return it;
        }
        void Choose() { var it = items[sel]; if (it.locked) { Sfx.Play("hit", .5f, 1.4f); return; } Sfx.Play("chime", .7f, 1.2f); it.act?.Invoke(); }
        void Update()
        {
            if (items.Count == 0) return;
            int d = 0;
            bool next = horizontal ? Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) : Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
            bool prev = horizontal ? Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) : Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
            if (next) d = 1; if (prev) d = -1;
            if (d != 0) { sel = (sel + d + items.Count) % items.Count; Sfx.Play("tick", .5f); onMove?.Invoke(sel); }
            for (int i = 0; i < 9 && i < items.Count; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { sel = i; Choose(); return; }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) { Choose(); return; }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) back?.Invoke();
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 6);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i]; bool on = i == sel;
                it.bg.color = on ? new Color(hi.r * .35f, hi.g * .2f, hi.b * .12f + .05f, .95f) : UI.Ink;
                if (it.frame != null) it.frame.color = on ? Color.Lerp(hi, Color.white, pulse * .25f) : new Color(1, 1, 1, .12f);
                if (it.label != null) it.label.color = it.locked ? new Color(1, 1, 1, .3f) : on ? hi : UI.White;
                it.rt.localScale = Vector3.one * (on ? 1.02f : 1);
            }
        }
    }
}
