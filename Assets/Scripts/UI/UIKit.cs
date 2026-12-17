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
        public static Font Px, PxB, Body, BodyB, Jp, Disp, Mono, Num, Num2, Dialogue;
        // Neon Edge: the interface of a city that sells you everything. Signal red for chrome and data, electric cyan for
        // what you can act on, hazard yellow for what is selected or urgent, near-black glass, white words.
        public static readonly Color Ink = Hex("07090c"), Paper = Hex("eef2f3"), Dim = new(.96f,.55f,.5f,.86f), Faint = new(1f,.36f,.31f,.26f),
            Amber = Hex("ff5c50"), Mag = Hex("ff3d6e"), Cyan = Hex("5ef4ff"), Vio = Hex("b48cff"), Green = Hex("6dffa8"), Gold = Hex("f4e83a"), Pink = Hex("ff8fa3"), Hover = Hex("ffffff"), Red = Hex("ff3b3b");
        public static readonly Color Glass = new(.028f,.036f,.05f,.93f), Hair = new(1f,.36f,.31f,.38f);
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
            Body = F("inter-latin-400-normal") ?? Body; BodyB = F("inter-latin-600-normal") ?? BodyB;
            Px = F("jetbrains-mono-latin-500-normal") ?? Px; PxB = Px; Num = Mono ?? Jp; Dialogue=BodyB;
            // Neon Edge type: Rajdhani throughout (condensed, technical, square-shouldered), JetBrains Mono kept for raw data
            var rj5 = F("rajdhani-latin-500-normal"); var rj6 = F("rajdhani-latin-600-normal"); var rj7 = F("rajdhani-latin-700-normal");
            if (rj5 && rj6 && rj7) { Body = rj5; BodyB = rj7; Px = rj6; PxB = rj7; Dialogue = rj6; }   // Disp stays Big Shoulders: the title lockup is drawn for it
            Num2 = F("barlow-condensed-latin-700-normal") ?? Disp;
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
            var fl = fill ?? Glass; var edge = Color.Lerp(Cyan, col, .28f); edge.a = Hair.a;
            return Rounded("F" + Html(col) + Html(fl) + fl.a.ToString("0.00"), fl, edge, 2, 0);
        }
        /// <summary>An anti-aliased rounded rectangle, 9-sliced. r is the corner radius in texture pixels (shown 2x).</summary>
        public static Sprite Rounded(string key, Color fill, Color edge, float r, float lip = .07f)
        {
            if (frames.TryGetValue(key, out var s) && s && s.texture) return s;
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
        public static Sprite PrimaryFrame(Color? col = null) => Rounded("P", Amber, Color.clear, 2, 0);
        public static void Slashes(Transform host,Vector2 position,Color color,float scale)
        {
            for(int i=0;i<3;i++)
            {
                var slash=Img(host,color,new(0,1),position+new Vector2(i*11*scale,0),new Vector2(5,22)*scale,new(.5f,.5f));
                slash.rectTransform.localRotation=Quaternion.Euler(0,0,-27);
            }
        }

        public static void TraceCorners(Transform host,float width,float height,Color ink)
        {
            for(int i=0;i<4;i++)
            {
                int x=i&1,y=i>>1;
                var corner=new Vector2(x,y);
                var inward=new Vector2(x==0?1:-1,y==0?1:-1);
                Img(host,ink,corner,new(inward.x*9,0),new(18,1.5f),new(.5f,.5f));
                Img(host,ink,corner,new(0,inward.y*9),new(1.5f,18),new(.5f,.5f));
            }
            Img(host,Hair,new(.5f,1),Vector2.zero,new(width-36,1),new(.5f,.5f));
            Img(host,Hair,new(.5f,0),Vector2.zero,new(width-36,1),new(.5f,.5f));
            Img(host,Hair,new(0,.5f),Vector2.zero,new(1,height-36),new(.5f,.5f));
            Img(host,Hair,new(1,.5f),Vector2.zero,new(1,height-36),new(.5f,.5f));
        }

        static Sprite selectionRibbon;
        public static Sprite SelectionRibbon
        {
            get
            {
                if(selectionRibbon) return selectionRibbon;
                const int w=512,h=56;
                var t=new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
                var colors=new Color[w*h];
                for(int y=0;y<h;y++)
                    for(int x=0;x<w;x++)
                    {
                        float u=x-(h-1-y)*.57f;
                        float alpha=Mathf.Clamp01(Mathf.Min(u-31,480-u));
                        float stripe=0;
                        if(u>2 && u<27) stripe=Mathf.Clamp01(2.2f-Mathf.Abs(Mathf.Repeat(u,9)-4.5f));
                        var tint=Color.Lerp(new Color(1f,.36f,.31f),new Color(.55f,.08f,.07f),x/(float)(w-1));
                        tint.a=Mathf.Max(alpha*(.99f-.39f*x/w),stripe);
                        colors[y*w+x]=tint;
                    }
                t.SetPixels(colors);t.Apply(false,true);
                selectionRibbon=Sprite.Create(t,new Rect(0,0,w,h),Vector2.one*.5f);
                return selectionRibbon;
            }
        }

        static Sprite choiceRibbon;
        public static Sprite ChoiceRibbon
        {
            get
            {
                if (choiceRibbon) return choiceRibbon;
                const int width = 512, height = 48;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[width * height];
                Color near = Hex("f4e83a"), far = Hex("d9c823"), edge = Hex("fff7a0");
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float bevel = Mathf.Min(x + height - y - 9, width - x + y - 9);
                    Color color = Color.Lerp(near, far, x / (float)(width - 1));
                    color = Color.Lerp(color, edge, Mathf.Clamp01((3 - y) * .18f));
                    color.a = Mathf.Clamp01(bevel);
                    pixels[y * width + x] = color;
                }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                choiceRibbon = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f);
                return choiceRibbon;
            }
        }

        static Sprite dispatchPlate;
        public static Sprite DispatchPlate
        {
            get
            {
                if(dispatchPlate) return dispatchPlate;
                const int side=44;
                var texture=new Texture2D(side,side,TextureFormat.RGBA32,false) { filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
                var pixels=new Color32[side*side];
                for(int y=0;y<side;y++)
                    for(int x=0;x<side;x++)
                    {
                        float margin=Mathf.Min(Mathf.Min(x,side-1-x),Mathf.Min(y,side-1-y));
                        margin=Mathf.Min(margin,Mathf.Min(x+y-11,2*(side-1)-x-y-11)*.7071f);
                        byte alpha=(byte)(Mathf.Clamp01(margin+.5f)*238);
                        byte ink=(byte)(margin<1.2f?202:255);
                        pixels[y*side+x]=new Color32(ink,ink,ink,alpha);
                    }
                texture.SetPixels32(pixels);
                texture.Apply(false,true);
                dispatchPlate=Sprite.Create(texture,new Rect(0,0,side,side),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(15,15,15,15));
                return dispatchPlate;
            }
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
        /// <summary>A piece of the KitBash3D future-UI kit (rendered white, tinted here): frames, dials, targets, scales, graphs.</summary>
        public static Image Fui(Transform parent, string name, Color c, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null, float spin = 0)
        {
            var i = Img(parent, c, anchor, pos, size, pivot); i.sprite = Resources.Load<Sprite>("UI/FUI/" + name); i.preserveAspect = true;
            if (!i.sprite) i.enabled = false;
            if (spin != 0) i.gameObject.AddComponent<FuiSpin>().rate = spin;
            return i;
        }
        public static Image Img(Transform parent, Color c, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var rt = Node(parent, "img", anchor, pos, size, pivot); var i = rt.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return i;
        }
        static Material portraitMaterial;
        public static RawImage Profile(Transform parent, Texture texture, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            var portrait = Raw(parent, texture, anchor, position, size, pivot);
            if (!portraitMaterial)
            {
                var shader = Resources.Load<Shader>("PortraitPixels");
                if (shader) portraitMaterial = new Material(shader);
            }
            if (portraitMaterial) portrait.material = portraitMaterial;
            return portrait;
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
            t.font = f ?? Body; t.fontSize = (f == Px || f == PxB) ? Mathf.Max(size - 1, 10) : size; t.color = c; t.alignment = a; t.text = s; t.supportRichText = true; t.fontStyle = FontStyle.Normal; t.raycastTarget = false; t.lineSpacing = line;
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
            string key = "S" + kind; if (frames.TryGetValue(key, out var s) && s && s.texture) return s;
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
            b.label.font = UI.BodyB; b.label.fontSize = 22; b.label.text = label; var tr = b.label.GetComponent<Tracking>(); if (tr) tr.em = -.01f;
            var lr = (RectTransform)b.label.transform; lr.anchoredPosition = new Vector2(21, 0); lr.sizeDelta = new Vector2(width - 120, 54);
            if (note != null) UI.Txt(b.transform, note.ToUpperInvariant(), UI.Px, 10, UI.Dim, TextAnchor.MiddleRight, new Vector2(1, .5f), new Vector2(-31, 2), new Vector2(width*.52f, 16), new Vector2(1, .5f), .09f);
            b.rule = UI.Img(b.transform, UI.Hair, new Vector2(0, 0), Vector2.zero, new Vector2(width, 1), new Vector2(0, 0));
            ((RectTransform)b.dot.transform).anchoredPosition = new Vector2(-10, 0);
            b.dot.sprite = null; b.dot.rectTransform.sizeDelta = new Vector2(5, 28); b.dot.rectTransform.localRotation=Quaternion.Euler(0,0,-19);
            b.Refresh(); return b;
        }
    }

    /// <summary>Selectable pixel button with hover/selected styling, mouse and keyboard.</summary>
    public class Btn : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public bool refreshGarage;
        public Image img, dot, rule; public Text label, sub; public bool primary, selected, hot, disabled, bare, toggled, ribbon; public bool consoleCard; public Text ribbonArrow, choiceMark; public Action onClick; public Color? accent;
        public Menu menu;
        public void OnPointerEnter(PointerEventData e) { hot = true; if (menu != null) menu.Select(this); Refresh(); }
        public void OnPointerExit(PointerEventData e) { hot = false; Refresh(); }
        public void OnPointerClick(PointerEventData e) { Press(); }
        public void Press() { if (disabled) { Sfx.Play("hit", .3f, 1.6f); return; } Sfx.Play(primary?"confirm":"tick", .61f, primary ? 1 : 1.06f); onClick?.Invoke(); }
        // a highlighted row is ink on a bright ribbon: any colour tags in its text (plate names, a salmon "Cost") would
        // sit on the ribbon unreadable, so they are stripped while it's highlighted and put back when it isn't
        string richText, shownText;
        void InkOnRibbon(bool on)
        {
            if (!label) return;
            if (label.text != shownText) richText = label.text;
            shownText = on ? System.Text.RegularExpressions.Regex.Replace(richText ?? "", "</?color[^>]*>", "") : richText;
            label.text = shownText;
        }
        public void Refresh()
        {
            bool on = hot || selected;
            if (choiceMark || ribbon) InkOnRibbon(on);
            if (choiceMark)
            {
                img.sprite = Resources.Load<Sprite>(on ? "UIArt/choice_row_sel" : "UIArt/choice_row") ?? (on ? UI.ChoiceRibbon : UI.White);
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                label.color = on ? UI.Ink : UI.Paper;
                choiceMark.color = on ? UI.Ink : UI.Paper;
                sub.color = on ? UI.Ink : UI.Gold;
                rule.enabled = !on;
                ribbonArrow.enabled = on;
                return;
            }
            if(ribbon)
            {
                img.sprite=on?UI.SelectionRibbon:UI.White;
                img.type=Image.Type.Simple;
                img.color=on?Color.white:Color.clear;
                label.color=on?UI.Ink:UI.Paper;
                dot.enabled=!on;
                dot.color=UI.Paper;
                rule.enabled=!on;
                if(ribbonArrow) ribbonArrow.enabled=on;
                return;
            }
            if (consoleCard)
            {
                img.sprite=UI.DispatchPlate;
                img.type=Image.Type.Sliced;
                img.pixelsPerUnitMultiplier=1;
                img.color=disabled?new(.024f,.035f,.043f,.65f)
                    : toggled?new(.29f,.125f,.086f,.98f)
                    : on?new(.105f,.171f,.20f,.99f):new(.046f,.078f,.098f,.96f);
                rule.enabled=on||toggled;
                rule.color=toggled?UI.Amber:UI.Cyan;
                dot.enabled=false;
                return;
            }
            if (refreshGarage)
            {
                img.sprite = on || primary ? UI.ChoiceRibbon : UI.DispatchPlate;
                img.type = on || primary ? Image.Type.Simple : Image.Type.Sliced;
                img.color = on || primary ? Color.white : new Color(.094f,.157f,.19f,.94f);
                label.color = on || primary ? UI.Ink : disabled ? UI.Faint : UI.Paper;
                dot.enabled = false;
                return;
            }
            if (bare) { img.sprite = UI.White; img.type = Image.Type.Simple; img.color = on ? new Color(.95f,.48f,.32f,.19f) : new Color(.079f,.05f,.069f,.48f); label.color = disabled ? UI.Faint : on ? UI.Gold : UI.Paper; if (rule) rule.color = on ? UI.Amber : UI.Hair; if (dot) { dot.enabled = on && !disabled; dot.color = UI.Amber; } return; }
            if (primary || toggled) { img.sprite = UI.PrimaryFrame(); img.color = on ? Color.white : new Color(.9f, .9f, .9f, 1); label.color = UI.Ink; }
            else { img.sprite = on ? UI.Frame(UI.Paper, new Color(1, 1, 1, .1f)) : UI.Frame(UI.Paper); label.color = disabled ? UI.Dim : on ? UI.Hover : UI.Paper; }
            if (dot) dot.enabled = on && !disabled; if (dot && primary) dot.color = UI.Amber;
        }
        void OnEnable() { if (img) Refresh(); }
    }

    /// <summary>Keyboard focus over a list of buttons: arrows/WASD move, Enter/Space press, number keys jump, Esc backs out.</summary>
    public class Menu : MonoBehaviour
    {
        public readonly List<Btn> items = new(); public int sel; public bool horizontal, numbers = true; public Action back; public Action<int> onMove;
        bool axisHeld = true;
        public Btn Add(Btn b) { b.menu = this; items.Add(b); if (items.Count == 1) Select(b); return b; }
        public void Select(Btn b) { int i = items.IndexOf(b); if (i < 0) return; sel = i; for (int k = 0; k < items.Count; k++) { items[k].selected = k == sel; items[k].Refresh(); } onMove?.Invoke(sel); }
        void Update()
        {
            if (items.Count == 0) return;
            var focus=EventSystem.current?.currentSelectedGameObject;
            if (focus && focus.TryGetComponent<InputField>(out var field) && field.isFocused) return;
            int d = 0;
            if (Input.GetKeyDown(horizontal ? KeyCode.RightArrow : KeyCode.DownArrow) || Input.GetKeyDown(horizontal ? KeyCode.D : KeyCode.S)) d = 1;
            if (Input.GetKeyDown(horizontal ? KeyCode.LeftArrow : KeyCode.UpArrow) || Input.GetKeyDown(horizontal ? KeyCode.A : KeyCode.W)) d = -1;
            float axis = Input.GetAxisRaw(horizontal ? "Horizontal" : "Vertical") * (horizontal ? 1 : -1);
            if (Mathf.Abs(axis) < .35f) axisHeld = false;
            if (Mathf.Abs(axis) > .65f && !axisHeld)
            {
                axisHeld = true;
                if (d == 0) d = axis > 0 ? 1 : -1;
            }
            var nav = Controls.Nav; int pd = horizontal ? nav.x : -nav.y; if (d == 0 && pd != 0) d = pd;
            if (d != 0) { Select(items[(sel + d + items.Count) % items.Count]); Sfx.Play("tick", .25f, 1.4f); }
            if (Controls.Confirm) { items[sel].Press(); return; }
            if (numbers) for (int k = 0; k < Mathf.Min(9, items.Count); k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k)) { Select(items[k]); items[k].Press(); return; }
            if (back != null && Controls.Back) { Sfx.Play("tick", .4f, .8f); back(); }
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

    /// <summary>Turns a dial slowly; `boost` adds turn for a moment (speed, hits, a new job).</summary>
    public class FuiSpin : MonoBehaviour
    {
        public float rate, boost;
        void Update() { transform.Rotate(0, 0, (rate + boost) * Time.unscaledDeltaTime); boost = Mathf.MoveTowards(boost, 0, Time.unscaledDeltaTime * 120); }
    }
}
