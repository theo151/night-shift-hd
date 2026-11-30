using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The web build's UI language, rebuilt for Unity UI: 12-pixel frames drawn exactly as the web game generated them
    /// (dark fill, ink outline, a lit top-left edge in the frame colour, corner ticks), shown 2× with point filtering;
    /// the filled amber primary button; Silkscreen for labels (tracked out), DotGothic16 for numbers and Japanese,
    /// Pixelify Sans for narrative, Big Shoulders for display type. Colours from its CSS.
    /// </summary>
    public static class UI
    {
        public static Font Px, PxB, Body, BodyB, Jp, Disp, Mono;
        public static readonly Color Ink = Hex("07060a"), Paper = Hex("efe6d8"), Dim = new(239 / 255f, 230 / 255f, 216 / 255f, .55f), Faint = new(239 / 255f, 230 / 255f, 216 / 255f, .16f),
            Amber = Hex("ffb000"), Mag = Hex("ff2a6d"), Cyan = Hex("4af0ff"), Vio = Hex("9b7bff"), Green = Hex("7affb0"), Gold = Hex("ffd36a"), Pink = Hex("ff5ec4"), Hover = Hex("ffd98a"), Red = Hex("ff4a3a");
        public const float U = 16;   // the web build's --u at 1080p
        static bool init; static readonly Dictionary<string, Sprite> frames = new();

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h.StartsWith("#") ? h : "#" + h, out var c); return c; }
        public static string Html(Color c) => ColorUtility.ToHtmlStringRGB(c);

        public static void Init()
        {
            if (init) return; init = true;
            Px = F("Silkscreen-Regular"); PxB = F("Silkscreen-Bold") ?? Px; Body = F("PixelifySans"); BodyB = F("pixelify-600") ?? Body;
            Jp = F("DotGothic16"); Disp = F("big-shoulders-display-latin-900-normal") ?? F("BigShoulders"); Mono = F("ibm-plex-mono-latin-500-normal") ?? F("PlexMono");
        }
        static Font F(string n) => Resources.Load<Font>("Fonts/" + n);
        static void Crisp(Font f)
        {
            void Set(Font ff) { if (ff == f && f.material && f.material.mainTexture) f.material.mainTexture.filterMode = FilterMode.Point; }
            Font.textureRebuilt += Set; Set(f);
        }

        // ------------------------------------------------------------------ frames
        /// <summary>The web build's frameURL(col, fill): 12×12, sliced 4 px.</summary>
        public static Sprite Frame(Color col, Color? fill = null)
        {
            var fl = fill ?? new Color(10 / 255f, 8 / 255f, 16 / 255f, .86f);
            string key = Html(col) + Html(fl) + fl.a.ToString("0.00");
            if (frames.TryGetValue(key, out var s)) return s;
            var t = new Texture2D(12, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[144]; var ink = Hex("05040a");
            void R(int x, int y, int w, int h, Color c, float a = 1) { for (int i = x; i < x + w; i++) for (int j = y; j < y + h; j++) { int k = (11 - j) * 12 + i; var o = px[k]; px[k] = a >= 1 ? c : new Color(Mathf.Lerp(o.r, c.r, a), Mathf.Lerp(o.g, c.g, a), Mathf.Lerp(o.b, c.b, a), Mathf.Max(o.a, a * c.a)); } }
            R(2, 2, 8, 8, fl);
            R(1, 0, 10, 1, ink); R(1, 11, 10, 1, ink); R(0, 1, 1, 10, ink); R(11, 1, 1, 10, ink);
            R(1, 1, 10, 1, col); R(1, 1, 1, 10, col); R(10, 2, 1, 9, col, .45f); R(2, 10, 9, 1, col, .45f);
            R(0, 0, 3, 1, col); R(0, 0, 1, 3, col); R(9, 11, 3, 1, col); R(11, 9, 1, 3, col);
            R(2, 2, 8, 8, fl);
            t.SetPixels(px); t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, 12, 12), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
            frames[key] = s; return s;
        }
        /// <summary>The filled amber primary button (darker bevel bottom-right).</summary>
        public static Sprite PrimaryFrame(Color? col = null)
        {
            var c = col ?? Amber; string key = "P" + Html(c); if (frames.TryGetValue(key, out var s)) return s;
            var t = new Texture2D(12, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[144]; var dark = new Color(c.r * .75f, c.g * .48f, c.b * .4f, 1); var hi = Color.Lerp(c, Color.white, .45f);
            void R(int x, int y, int w, int h, Color cc) { for (int i = x; i < x + w; i++) for (int j = y; j < y + h; j++) px[(11 - j) * 12 + i] = cc; }
            R(1, 0, 10, 12, c); R(0, 1, 12, 10, c); R(1, 10, 10, 1, dark); R(10, 1, 1, 10, dark); R(1, 1, 9, 1, hi); R(1, 1, 1, 9, hi);
            t.SetPixels(px); t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, 12, 12), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
            frames[key] = s; return s;
        }
        static Sprite white;
        public static Sprite White { get { if (white == null) { var t = Texture2D.whiteTexture; white = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f)); } return white; } }

        // ------------------------------------------------------------------ building blocks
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
            var rt = Node(parent, "img", anchor, pos, size, pivot); var i = rt.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return i;
        }
        public static RawImage Raw(Transform parent, Texture tex, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var rt = Node(parent, "raw", anchor, pos, size, pivot); var i = rt.gameObject.AddComponent<RawImage>(); i.texture = tex; i.raycastTarget = false; return i;
        }
        /// <summary>A pixel-framed panel (the .px class).</summary>
        public static Image Panel(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color? frame = null, Vector2? pivot = null, Color? fill = null)
        {
            var rt = Node(parent, "panel", anchor, pos, size, pivot); var i = rt.gameObject.AddComponent<Image>();
            i.sprite = Frame(frame ?? Amber, fill); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = .5f; i.raycastTarget = false; return i;
        }
        public static void SetFrame(Image i, Color frame, Color? fill = null) { i.sprite = Frame(frame, fill); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = .5f; }
        public static Text Txt(Transform parent, string s, Font f, int size, Color c, TextAnchor a, Vector2 anchor, Vector2 pos, Vector2 box, Vector2? pivot = null, float track = 0, float line = 1)
        {
            var rt = Node(parent, "t", anchor, pos, box, pivot); var t = rt.gameObject.AddComponent<Text>();
            t.font = f ?? Body; t.fontSize = (f == Px || f == PxB) ? Mathf.Max(size, 12) : size; t.color = c; t.alignment = a; t.text = s; t.supportRichText = true; t.raycastTarget = false; t.lineSpacing = line;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (track != 0) rt.gameObject.AddComponent<Tracking>().em = track;
            return t;
        }
        /// <summary>Small tracked-out Silkscreen caps (the .lbl class).</summary>
        public static Text Lbl(Transform p, string s, Vector2 anchor, Vector2 pos, Vector2 box, Color? c = null, TextAnchor a = TextAnchor.UpperLeft, int size = 16, Vector2? pivot = null, float track = .12f)
            => Txt(p, s.ToUpperInvariant(), Px, size, c ?? Dim, a, anchor, pos, box, pivot, track);


        public static void Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string kind, out RectTransform fill, Vector2? pivot = null)
        {
            var bg = Img(parent, Hex("05040a"), anchor, pos, size, pivot); var ol = bg.gameObject.AddComponent<Outline>(); ol.effectColor = Hex("2a2434"); ol.effectDistance = new Vector2(1, -1);
            var f = Img(bg.transform, Color.white, new Vector2(0, .5f), Vector2.zero, new Vector2(size.x, size.y), new Vector2(0, .5f));
            f.sprite = Stripes(kind); f.type = Image.Type.Tiled; f.pixelsPerUnitMultiplier = 1; fill = f.rectTransform;
        }
        public static void SetBar(RectTransform fill, float k) { var p = (RectTransform)fill.parent; fill.sizeDelta = new Vector2(p.sizeDelta.x * Mathf.Clamp01(k), p.sizeDelta.y); }
        static Sprite Stripes(string kind)
        {
            string key = "S" + kind; if (frames.TryGetValue(key, out var s)) return s;
            var (a, b) = kind switch { "c" => ("4af0ff", "1aa8c0"), "m" => ("ff2a6d", "b01848"), "v" => ("9b7bff", "6a4ad0"), "g" => ("7affb0", "3ab070"), _ => ("ffb000", "c88400") };
            var t = new Texture2D(4, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            t.SetPixels(new[] { Hex(a), Hex(a), Hex(a), Hex(b) }); t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, 4, 1), new Vector2(.5f, .5f), 1); frames[key] = s; return s;
        }

        /// <summary>A pixel button: amber frame, cyan frame + warm text on hover; or the filled amber primary.</summary>
        public static Btn Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, bool primary = false, Vector2? pivot = null, int fontSize = 16, string sub = null)
        {
            var rt = Node(parent, "btn " + label, anchor, pos, size, pivot); var img = rt.gameObject.AddComponent<Image>();
            img.sprite = primary ? PrimaryFrame() : Frame(Amber); img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = primary ? .5f : .5f;
            Text t, st = null;
            if (sub == null) t = Txt(rt, label.ToUpperInvariant(), PxB, fontSize, primary ? Hex("1a0e04") : Paper, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(22, 0), new Vector2(size.x - 34, size.y), new Vector2(0, .5f), .14f);
            else
            {
                t = Txt(rt, label.ToUpperInvariant(), PxB, fontSize, primary ? Hex("1a0e04") : Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(22, -14), new Vector2(size.x - 34, fontSize + 8), new Vector2(0, 1), .14f);
                st = Txt(rt, sub, Body, 17, primary ? new Color(.1f, .05f, 0, .8f) : Dim, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(22, 12), new Vector2(size.x - 34, 24), new Vector2(0, 0));
            }
            var b = rt.gameObject.AddComponent<Btn>(); b.img = img; b.label = t; b.sub = st; b.primary = primary; b.onClick = onClick; return b;
        }
    }

    /// <summary>Selectable pixel button with hover/selected styling, mouse and keyboard.</summary>
    public class Btn : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public Image img; public Text label, sub; public bool primary, selected, hot, disabled; public Action onClick; public Color? accent;
        public Menu menu;
        public void OnPointerEnter(PointerEventData e) { hot = true; if (menu != null) menu.Select(this); Refresh(); }
        public void OnPointerExit(PointerEventData e) { hot = false; Refresh(); }
        public void OnPointerClick(PointerEventData e) { Press(); }
        public void Press() { if (disabled) { Sfx.Play("hit", .3f, 1.6f); return; } Sfx.Play("tick", .5f, primary ? .8f : 1.1f); onClick?.Invoke(); }
        public void Refresh()
        {
            bool on = hot || selected;
            if (primary) { img.sprite = UI.PrimaryFrame(accent ?? UI.Amber); img.color = on ? new Color(1.15f, 1.15f, 1.15f) : Color.white; label.color = on ? Color.black : UI.Hex("1a0e04"); }
            else { img.sprite = UI.Frame(on ? UI.Cyan : accent ?? UI.Amber); label.color = disabled ? UI.Dim : on ? UI.Hover : UI.Paper; }
        }
        void OnEnable() { if (img) Refresh(); }
    }

    /// <summary>Keyboard focus over a list of buttons: arrows/WASD move, Enter/Space press, number keys jump, Esc backs out.</summary>
    public class Menu : MonoBehaviour
    {
        public readonly List<Btn> items = new(); public int sel; public bool horizontal, numbers = true; public Action back; public Action<int> onMove;
        public Btn Add(Btn b) { b.menu = this; items.Add(b); if (items.Count == 1) Select(b); return b; }
        public void Select(Btn b) { int i = items.IndexOf(b); if (i < 0) return; sel = i; for (int k = 0; k < items.Count; k++) { items[k].selected = k == sel; items[k].Refresh(); } onMove?.Invoke(sel); }
        void Update()
        {
            if (items.Count == 0) return;
            int d = 0;
            if (Input.GetKeyDown(horizontal ? KeyCode.RightArrow : KeyCode.DownArrow) || Input.GetKeyDown(horizontal ? KeyCode.D : KeyCode.S)) d = 1;
            if (Input.GetKeyDown(horizontal ? KeyCode.LeftArrow : KeyCode.UpArrow) || Input.GetKeyDown(horizontal ? KeyCode.A : KeyCode.W)) d = -1;
            if (d != 0) { Select(items[(sel + d + items.Count) % items.Count]); Sfx.Play("tick", .25f, 1.4f); }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) { items[sel].Press(); return; }
            if (numbers) for (int k = 0; k < Mathf.Min(9, items.Count); k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k)) { Select(items[k]); items[k].Press(); return; }
            if (back != null && Input.GetKeyDown(KeyCode.Escape)) { Sfx.Play("tick", .4f, .8f); back(); }
        }
    }

    /// <summary>Letter-spacing for legacy Text (CSS letter-spacing in em), aware of alignment and line breaks.</summary>
    public class Tracking : BaseMeshEffect
    {
        public float em = .1f;
        static readonly List<UIVertex> verts = new();
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || em == 0) return;
            var t = GetComponent<Text>(); if (t == null) return;
            verts.Clear(); vh.GetUIVertexStream(verts);
            int quads = verts.Count / 6; if (quads == 0) return;
            float sp = em * t.fontSize; float lineTol = t.fontSize * .6f;
            // group quads into lines by their top edge
            var lineOf = new int[quads]; var counts = new List<int>(); float lastTop = float.MaxValue; int line = -1;
            for (int q = 0; q < quads; q++)
            {
                float top = Mathf.Max(verts[q * 6].position.y, verts[q * 6 + 1].position.y);
                if (line < 0 || (verts[q * 6].position.x < verts[q * 6 - 6].position.x - 1 && Mathf.Abs(top - lastTop) > lineTol)) { line++; counts.Add(0); lastTop = top; }
                lineOf[q] = line; counts[line]++;
            }
            float align = t.alignment is TextAnchor.UpperCenter or TextAnchor.MiddleCenter or TextAnchor.LowerCenter ? .5f : t.alignment is TextAnchor.UpperRight or TextAnchor.MiddleRight or TextAnchor.LowerRight ? 1 : 0;
            var idx = new int[counts.Count];
            for (int q = 0; q < quads; q++)
            {
                int l = lineOf[q]; float off = idx[l]++ * sp - (counts[l] - 1) * sp * align;
                for (int k = 0; k < 6; k++) { var v = verts[q * 6 + k]; v.position.x += off; verts[q * 6 + k] = v; }
            }
            vh.Clear(); vh.AddUIVertexTriangleStream(verts);
        }
    }

    /// <summary>Calls an action when a key is pressed while this object is alive.</summary>
    public class KeyAction : MonoBehaviour { public KeyCode key; public Action act; void Update() { if (Input.GetKeyDown(key)) act?.Invoke(); } }
}
