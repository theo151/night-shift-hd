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
        public static Font Px, PxB, Body, BodyB, Jp, Disp, Mono, Num;
        // Glass: a monochrome interface over the lit city. Warm white ink, smoke glass, hairlines, one signal orange for "live".
        public static readonly Color Ink = Hex("0b0c0e"), Paper = Hex("ecebe6"), Dim = new(236 / 255f, 235 / 255f, 230 / 255f, .56f), Faint = new(236 / 255f, 235 / 255f, 230 / 255f, .14f),
            Amber = Hex("ff5a1f"), Mag = Hex("ff4433"), Cyan = Hex("b4ccd0"), Vio = Hex("c4bedc"), Green = Hex("b9dcc4"), Gold = Hex("f4ead2"), Pink = Hex("e9c3cf"), Hover = Hex("ffffff"), Red = Hex("ff4433");
        public static readonly Color Glass = new(.045f, .05f, .06f, .62f), Hair = new(1, 1, 1, .13f);
        public const float U = 16;   // the web build's --u at 1080p
        static bool init; static readonly Dictionary<string, Sprite> frames = new();

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h.StartsWith("#") ? h : "#" + h, out var c); return c; }
        public static string Html(Color c) => ColorUtility.ToHtmlStringRGB(c);

        public static void Init()
        {
            if (init) return; init = true;
            Px = F("Silkscreen-Regular"); PxB = F("Silkscreen-Bold") ?? Px; Body = F("PixelifySans"); BodyB = F("pixelify-600") ?? Body;
            Jp = F("DotGothic16"); Disp = F("big-shoulders-display-latin-900-normal") ?? F("BigShoulders"); Mono = F("ibm-plex-mono-latin-500-normal") ?? F("PlexMono");
            if(Mono)Px=PxB=Mono;
            // the Glass type system: Inter for words, JetBrains Mono for tracked labels, Doto (dot matrix) for numerals
            Body = F("inter-latin-400-normal") ?? Body; BodyB = F("inter-latin-600-normal") ?? BodyB; Disp = F("inter-latin-600-normal") ?? Disp;
            Px = F("jetbrains-mono-latin-500-normal") ?? Px; PxB = Px; Num = F("doto-latin-900-normal") ?? Jp;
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
            // smoke glass with a hairline edge and a faint lit top lip; the frame colour only tints the hairline a little
            var fl = fill ?? Glass; var edge = Color.Lerp(Color.white, col, .18f); edge.a = Hair.a;
            return Rounded("F" + Html(col) + Html(fl) + fl.a.ToString("0.00"), fl, edge, 9);
        }
        /// <summary>An anti-aliased rounded rectangle, 9-sliced. r is the corner radius in texture pixels (shown 2x).</summary>
        public static Sprite Rounded(string key, Color fill, Color edge, float r, float lip = .07f)
        {
            if (frames.TryGetValue(key, out var s)) return s;
            int n = (int)(r * 2 + 6); var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n]; float h = n / 2f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float qx = Mathf.Max(Mathf.Abs(x + .5f - h) - (h - r - .5f), 0), qy = Mathf.Max(Mathf.Abs(y + .5f - h) - (h - r - .5f), 0);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - r;                         // signed distance to the edge, <0 inside
                    float a = Mathf.Clamp01(.5f - d); if (a <= 0) { px[y * n + x] = Color.clear; continue; }
                    float line = Mathf.Clamp01(1 - Mathf.Abs(d + .6f));                    // 1 px hairline just inside the edge
                    var c = fill; if (y > n - r - 1) c = Color.Lerp(c, new Color(1, 1, 1, c.a), lip * Mathf.Clamp01((y - (n - r - 1)) / r));
                    c = Color.Lerp(c, new Color(edge.r, edge.g, edge.b, Mathf.Max(c.a, edge.a)), line * (edge.a > 0 ? 1 : 0)); c.a *= a; px[y * n + x] = c;
                }
            t.SetPixels(px); t.Apply();
            float b = r + 2; s = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            frames[key] = s; return s;
        }
        /// <summary>The filled amber primary button (darker bevel bottom-right).</summary>
        /// <summary>The primary action: the one inverted, light pill on a dark interface.</summary>
        public static Sprite PrimaryFrame(Color? col = null) => Rounded("P", new Color(.93f, .92f, .89f, .96f), new Color(1, 1, 1, 0), 9, .0f);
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
            t.font = f ?? Body; t.fontSize = (f == Px || f == PxB) ? Mathf.Max(size - 1, 10) : size; t.color = c; t.alignment = a; t.text = s; t.supportRichText = true; t.raycastTarget = false; t.lineSpacing = line;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (track != 0) rt.gameObject.AddComponent<Tracking>().em = track;
            return t;
        }
        /// <summary>Small tracked-out Silkscreen caps (the .lbl class).</summary>
        public static Text Lbl(Transform p, string s, Vector2 anchor, Vector2 pos, Vector2 box, Color? c = null, TextAnchor a = TextAnchor.UpperLeft, int size = 16, Vector2? pivot = null, float track = .12f)
            => Txt(p, s.ToUpperInvariant(), Px, size, c ?? Dim, a, anchor, pos, box, pivot, track);


        public static void Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string kind, out RectTransform fill, Vector2? pivot = null)
        {
            size.y = Mathf.Min(size.y, 3);
            var bg = Img(parent, new Color(1, 1, 1, .12f), anchor, pos, size, pivot);
            var f = Img(bg.transform, kind == "a" ? Paper : kind == "m" ? Amber : kind == "c" ? Cyan : kind == "g" ? Green : Paper, new Vector2(0, .5f), Vector2.zero, new Vector2(size.x, size.y), new Vector2(0, .5f)); fill = f.rectTransform;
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
            img.sprite = primary ? PrimaryFrame() : Frame(Paper); img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = .5f;
            Text t, st = null; fontSize = Mathf.RoundToInt(fontSize * .82f);
            if (sub == null) t = Txt(rt, label.ToUpperInvariant(), PxB, fontSize, primary ? Ink : Paper, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(22, 0), new Vector2(size.x - 34, size.y), new Vector2(0, .5f), .14f);
            else
            {
                t = Txt(rt, label.ToUpperInvariant(), PxB, fontSize, primary ? Ink : Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(22, -14), new Vector2(size.x - 34, fontSize + 8), new Vector2(0, 1), .14f);
                st = Txt(rt, sub, Body, 17, primary ? new Color(.1f, .05f, 0, .8f) : Dim, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(22, 12), new Vector2(size.x - 34, 24), new Vector2(0, 0));
            }
            var dot = Img(rt, Amber, new Vector2(1, .5f), new Vector2(-20, 0), new Vector2(6, 6), new Vector2(1, .5f)); dot.sprite = Rounded("dot", Color.white, new Color(1, 1, 1, 0), 3, 0); dot.enabled = false;
            var b = rt.gameObject.AddComponent<Btn>(); b.img = img; b.label = t; b.sub = st; b.primary = primary; b.onClick = onClick; b.dot = dot; return b;
        }
    }

    public static class UIRows
    {
        /// <summary>A bare menu row: index numeral, mono label, hairline rule beneath, a signal dot when selected.</summary>
        public static Btn Row(Transform parent, int index, string label, Vector2 anchor, Vector2 pos, float width, Action onClick, string note = null)
        {
            var b = UI.Button(parent, "", anchor, pos, new Vector2(width, 54), onClick, false, new Vector2(0, 1), 16); b.bare = true;
            b.label.font = UI.BodyB; b.label.fontSize = 26; b.label.text = label; var tr = b.label.GetComponent<Tracking>(); if (tr) tr.em = -.01f;
            var lr = (RectTransform)b.label.transform; lr.anchoredPosition = new Vector2(58, 0); lr.sizeDelta = new Vector2(width - 120, 54);
            UI.Txt(b.transform, index.ToString("00"), UI.Px, 11, UI.Dim, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(4, 2), new Vector2(40, 20), new Vector2(0, .5f), .1f);
            if (note != null) UI.Txt(b.transform, note.ToUpperInvariant(), UI.Px, 10, UI.Dim, TextAnchor.MiddleRight, new Vector2(1, .5f), new Vector2(-34, 2), new Vector2(260, 16), new Vector2(1, .5f), .2f);
            b.rule = UI.Img(b.transform, UI.Hair, new Vector2(0, 0), Vector2.zero, new Vector2(width, 1), new Vector2(0, 0));
            ((RectTransform)b.dot.transform).anchoredPosition = new Vector2(-8, 0); b.Refresh(); return b;
        }
    }

    /// <summary>Selectable pixel button with hover/selected styling, mouse and keyboard.</summary>
    public class Btn : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public Image img, dot, rule; public Text label, sub; public bool primary, selected, hot, disabled, bare; public Action onClick; public Color? accent;
        public Menu menu;
        public void OnPointerEnter(PointerEventData e) { hot = true; if (menu != null) menu.Select(this); Refresh(); }
        public void OnPointerExit(PointerEventData e) { hot = false; Refresh(); }
        public void OnPointerClick(PointerEventData e) { Press(); }
        public void Press() { if (disabled) { Sfx.Play("hit", .3f, 1.6f); return; } Sfx.Play("tick", .5f, primary ? .8f : 1.1f); onClick?.Invoke(); }
        public void Refresh()
        {
            bool on = hot || selected;
            if (bare) { img.color = Color.clear; label.color = disabled ? UI.Faint : on ? UI.Hover : UI.Dim; if (rule) rule.color = on ? new Color(1, 1, 1, .5f) : UI.Hair; if (dot) { dot.enabled = on && !disabled; dot.color = UI.Amber; } return; }
            if (primary) { img.sprite = UI.PrimaryFrame(); img.color = on ? Color.white : new Color(.9f, .9f, .9f, 1); label.color = UI.Ink; }
            else { img.sprite = on ? UI.Frame(UI.Paper, new Color(1, 1, 1, .1f)) : UI.Frame(UI.Paper); label.color = disabled ? UI.Dim : on ? UI.Hover : UI.Paper; }
            if (dot) dot.enabled = on && !disabled; if (dot && primary) dot.color = UI.Amber;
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
