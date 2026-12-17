using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// Every screen outside the drive, laid out as in the web build: the title over the city, the chapter scenes (big
    /// painted portrait, a dialogue log with small portraits, typewriter text), the district card, Moss's mobile pit
    /// with the Owl's table, the night's route, the receipt, Moss's garage (paint, tuning, crew), settings, pause,
    /// loading, and the letterboxed street encounters with their dice.
    /// </summary>
    public partial class Screens : MonoBehaviour
    {
        public static Screens I;
        public Canvas canvas; RectTransform root, layer, encLayer; CanvasGroup fade; float fadeT;

        public static Screens Create()
        {
            UI.Init();
            var go = new GameObject("UI"); DontDestroyOnLoad(go); I = go.AddComponent<Screens>(); I.Build(); return I;
        }
        void Build()
        {
            var cgo = new GameObject("Canvas"); cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var sc = cgo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1;
            cgo.AddComponent<GraphicRaycaster>();
            if (FindFirstObjectByType<EventSystem>() == null) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>(); DontDestroyOnLoad(es); }
            root = (RectTransform)cgo.transform;
            Hud.Create(root);
            encLayer = UI.Fill(root, "Encounter");
            layer = UI.Fill(root, "Screens");
            var f = UI.Fill(root, "Fade"); var fi = f.gameObject.AddComponent<Image>(); fi.color = Color.black; fi.raycastTarget = false; fade = f.gameObject.AddComponent<CanvasGroup>(); fade.alpha = 0; fade.blocksRaycasts = false;
        }
        public void ClearAll() { Clear(); }
        void Clear(bool keepGarage = false)
        {
            if (!keepGarage) GarageStudio.Close();
            foreach (Transform c in layer)
            {
                c.gameObject.SetActive(false);
                Destroy(c.gameObject);
            }
        }
        public void Flash(float secs = .6f) { fadeT = secs; fade.alpha = 1; }
        void Update() { if (fadeT > 0) { fadeT -= Time.unscaledDeltaTime; fade.alpha = Mathf.Clamp01(fadeT / .6f); } }

        // ------------------------------------------------------------------ helpers
        RectTransform Screen(string scrim = "radial", bool keepGarage = false)
        {
            Clear(keepGarage); var s = UI.Fill(layer, "Screen");
            var img = s.gameObject.AddComponent<RawImage>(); img.texture = Scrim(scrim); img.raycastTarget = true; return s;
        }
        static readonly Dictionary<string, Texture2D> scrims = new();
        /// <summary>The CSS scrims: .scrim (radial, darker at the edges), .scrim-l (dark on the left, clear on the right).</summary>
        static Texture2D Scrim(string kind)
        {
            if (scrims.TryGetValue(kind, out var t) && t) return t;
            int W = 256, H = 144; t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float u = x / (W - 1f), v = y / (H - 1f), a;
                    if (kind == "left") a = .015f+.96f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.64f,u)));
                    else if (kind == "console") a = Mathf.Lerp(.87f,.98f,1-u);
                    else if (kind == "dispatch") a = .51f + .46f*Mathf.Abs(u-.5f);
                    else if (kind == "dialogue") a = .13f + .45f*(1-v);
                    else if (kind == "none") a = 0;
                    else if (kind == "scene") a = Mathf.Lerp(.15f, .5f, Mathf.Clamp01(Vector2.Distance(new Vector2(u * 1.6f, v), new Vector2(.48f, .4f)) / 1.1f));
                    else a = Mathf.Lerp(.2f, .78f, Mathf.Clamp01(Vector2.Distance(new Vector2(u * 1.6f, v), new Vector2(.48f, .4f)) / 1.0f));
                    px[y * W + x] = kind is "dispatch" or "dialogue" ? new Color(.022f,.036f,.048f,a) : new Color(.037f,.027f,.035f,a);
                }
            t.SetPixels(px); t.Apply(); scrims[kind] = t; return t;
        }
        Menu NewMenu(Transform t, bool horiz = false) { var m = t.gameObject.AddComponent<Menu>(); m.horizontal = horiz; return m; }
        static void Stat(Transform p, string label, string value, Color col, Vector2 anchor, Vector2 pos, int size = 26)
        {
            UI.Lbl(p, label, anchor, pos, new Vector2(200, 18), null, TextAnchor.UpperLeft, 12, null, .14f);
            UI.Txt(p, value, UI.Jp, size, col, TextAnchor.UpperLeft, anchor, pos + new Vector2(0, -22), new Vector2(300, size + 8));
        }

        // ------------------------------------------------------------------ title
        public void Title()
        {
            Hud.I.Show(false);
            Clear();
            var screen=UI.Fill(layer,"Night Shift title");
            var sequence=TitleSequence.Install(screen);
            var save=Save.D;
            var topLeft=new Vector2(0,1);
            var rightTop=new Vector2(1,1);
            var left=UI.Node(screen,"Dispatch navigation",topLeft,new(91,-40),new(536,978));
            UI.Slashes(left,new(0,-9),UI.Amber,1);
            UI.Lbl(left,"Glassline dispatch",topLeft,new(58,-1),new(350,28),UI.Paper,TextAnchor.UpperLeft,14,null,.26f);
            UI.Img(left,UI.Hair,topLeft,new(399,-12),new(123,1));
            UI.Txt(left,"ナイトシフト",UI.Jp,28,UI.Paper,TextAnchor.UpperLeft,topLeft,new(0,-98),new(390,40));
            var title=UI.Txt(left,"NIGHT SHIFT",UI.Disp,144,UI.Paper,TextAnchor.UpperLeft,topLeft,
                new(-5,-139),new(680,165),null,-.013f);
            sequence.Enter(title.rectTransform,.06f);
            UI.Txt(left,"The city drives itself. Except at night.",UI.Mono,15,UI.Dim,TextAnchor.UpperLeft,topLeft,
                new(2,-300),new(470,35),null,.025f);
            var menu=NewMenu(screen);
            float y=-407;
            void Route(string label,Action action)
            {
                var btn=UIRows.Row(left,menu.items.Count+1,label.ToUpperInvariant(),topLeft,new(0,y),507,action);
                var item=btn.label.rectTransform;
                btn.label.font=UI.Mono;
                btn.label.fontSize=21;
                var tracking=btn.label.GetComponent<Tracking>();
                if(tracking) tracking.em=.22f;
                item.anchoredPosition=new Vector2(70,0);
                btn.ribbon=true;
                btn.rule.rectTransform.anchoredPosition=new Vector2(70,0);
                btn.rule.rectTransform.sizeDelta=new Vector2(422,1);
                btn.dot.rectTransform.localRotation=Quaternion.identity;
                btn.dot.rectTransform.anchorMin=btn.dot.rectTransform.anchorMax=new Vector2(0,.5f);
                btn.dot.rectTransform.anchoredPosition=new Vector2(40,0);
                btn.dot.rectTransform.sizeDelta=new Vector2(7,7);
                var arrow=UI.Txt(btn.transform,"→",UI.Jp,25,UI.Ink,TextAnchor.MiddleCenter,new(1,.5f),
                    new(-34,0),new(38,42),new(1,.5f));
                btn.ribbonArrow=arrow;
                menu.Add(btn);
                btn.Refresh();
                sequence.Enter(btn.img.rectTransform,.15f+menu.items.Count*.043f);
                y-=52;
            }
            bool hasChapter=save.chapter>0 && save.chapterPlan.Count>save.chapter && !string.IsNullOrEmpty(save.chapterPlan[save.chapter]);
            if(hasChapter) Route("Continue",()=>{Flash();Game.I.NewNight(save.chapter);});
            Route("New shift",()=>{Flash();Game.I.NewNight(0);});
            Route("Skyline dispatch",()=>{Flash();Game.I.NewNight(0,true);});
            Route("Tonight's night",()=>{Flash();NightCode.Pending=NightCode.Daily;Game.I.NewNight(0);});
            Route("Backseat mode",()=>{Clear();BackseatScreen.Open(Title);});
            Route("Garage",()=>Garage());
            Route("Settings",()=>Settings(Title));
            Route("Quit",Application.Quit);
            menu.onMove=sequence.Choose;
            UI.Img(left,UI.Hair,new(0,0),new(0,116),new(382,1));
            UI.Slashes(left,new(-10,-916),UI.Paper,1.5f);
            UI.Lbl(left,"↑ ↓ Navigate    Enter Select",new(0,0),new(62,40),new(415,22),UI.Dim,
                TextAnchor.MiddleLeft,12,new(0,0),.06f);

            var sidebar=UI.Node(screen,"Operation sidebar",rightTop,new(-49,-39),new(350,895),rightTop);
            UI.Lbl(sidebar,$"V{Application.version}     NIGHT {save.nights+1:00}",rightTop,new(0,0),new(350,25),
                UI.Dim,TextAnchor.UpperRight,13,rightTop,.13f);
            Hud.I.BuildMap(City.I);
            var map=UI.Raw(sidebar,Hud.I.NavigationTexture,topLeft,new(0,-72),new(350,183));
            map.color=new Color(.60f,.73f,.77f,.72f);
            map.uvRect=new Rect(.12f,.07f,.38f,.29f);
            UI.TraceCorners(map.rectTransform,350,183,UI.Dim);
            UI.Lbl(sidebar,"// Active operation",topLeft,new(0,-296),new(351,22),UI.Paper,TextAnchor.UpperLeft,13,null,.18f);
            UI.Img(sidebar,UI.Hair,topLeft,new(0,-330),new(350,1));
            UI.Lbl(sidebar,hasChapter?$"Operation {save.chapter+1:00}":"Operation 01",topLeft,new(0,-352),new(347,18),UI.Amber,
                TextAnchor.UpperLeft,13,null,.11f);
            string operation=hasChapter?D.ThemeName(save.chapterPlan[save.chapter]):"Lantern Row";
            UI.Txt(sidebar,operation.ToUpperInvariant(),UI.Mono,25,UI.Paper,TextAnchor.UpperLeft,topLeft,new(0,-378),new(340,32),null,.075f);
            UI.Img(sidebar,UI.Hair,topLeft,new(0,-433),new(350,1));
            UI.Lbl(sidebar,"// Dispatch bulletin",topLeft,new(0,-478),new(350,22),UI.Paper,TextAnchor.UpperLeft,13,null,.16f);
            var picture=UI.Raw(sidebar,Resources.Load<Texture2D>("NightShiftTitleArt"),topLeft,new(0,-516),new(350,140));
            picture.uvRect=new Rect(.51f,.36f,.36f,.34f);
            picture.color=new Color(.83f,.87f,.98f);
            UI.TraceCorners(picture.rectTransform,350,140,UI.Dim);
            UI.Lbl(sidebar,$"Tonight's night  {NightCode.Code(NightCode.Daily)}",topLeft,new(0,-676),new(350,22),UI.Amber,TextAnchor.UpperLeft,17);
            UI.Txt(sidebar,$"{NightCode.Date}. One shared night for everyone today: same districts, same passengers, same deals. Compare receipts."+(Backseat.Connected?$"\n\nBACKSEAT  {Backseat.Status}":""),UI.Mono,14,UI.Dim,
                TextAnchor.UpperLeft,topLeft,new(0,-710),new(350,120));
            sequence.Enter(sidebar,.20f);
            Game.I.state=Game.State.Title;
        }

        public void Settings(Action back)
        {
            RectTransform screen;
            if(Game.I.state==Game.State.Title)
            {
                Clear();
                screen=UI.Fill(layer,"Settings backdrop");
                TitleSequence.Install(screen);
            }
            else screen=Screen("left");
            var save=Save.D;
            var shell=Console(screen,"Settings console",new(0,.5f),new(76,0),new(684,740),UI.Amber,new(0,.5f));
            var page=UI.Node(shell,"Settings",new(.5f,.5f),Vector2.zero,new(620,680));
            UI.Img(page,UI.Amber,new(0,1),Vector2.zero,new(50,4));
            UI.Txt(page,"SETTINGS",UI.Disp,91,UI.Paper,TextAnchor.UpperLeft,new(0,1),new(-3,-29),new(620,111));
            UI.Fui(page,"Dial05",new Color(UI.Amber.r,UI.Amber.g,UI.Amber.b,.18f),new(1,1),new(10,0),new(170,170),new(1,1),-3);
            var menu=NewMenu(screen);
            menu.numbers=false;
            menu.back=back;
            float y=-171;
            string[] descriptions =
            {
                "Native keeps the continuous colour of the HDRP image.",
                "Prism softens bright lights and warms the light they cast.",
                "Halide brings subdued amber and blue with fine film grain.",
                "Raster uses fine pixels and restrained dithering.",
                "Phosphor colours shadows violet and midtones jade.",
                "Etched uses bigger pixels and draws out dark edges.",
                "Vesper paints the night in 640×360 pixels and the Vesper palette: ink navy, wet teal, signal magenta, sodium.",
                "Inked draws the city like a printed comic: contour lines, paper grain, lifted colour. The default look."
            };
            Text help=UI.Txt(page,"",UI.Body,18,UI.Dim,TextAnchor.UpperLeft,new(0,0),new(0,99),new(620,64),new(0,0));
            var explain=new List<Action>();
            void Option(string label,string[] values,int initial,Action<int> write,Func<int,string> description)
            {
                int selected=Mathf.Clamp(initial,0,values.Length-1);
                var row=UIRows.Row(page,menu.items.Count+1,label,new(0,1),new(0,y),620,null);
                var value=UI.Txt(row.transform,"",UI.Mono,17,UI.Amber,TextAnchor.MiddleRight,
                    new(1,.5f),new(-54,0),new(238,32),new(1,.5f));
                void UpdateValue() { value.text=values[selected].ToUpperInvariant(); help.text=description(selected); }
                void Change(int amount)
                {
                    selected=(selected+amount+values.Length)%values.Length;
                    write(selected);
                    UpdateValue();
                    Save.Write();
                }
                row.onClick=()=>Change(1);
                UI.Lbl(row.transform,"›",new(1,.5f),new(-30,0),new(17,30),UI.Paper,TextAnchor.MiddleRight,20,new(1,.5f),0);
                menu.Add(row);
                row.Refresh();
                explain.Add(UpdateValue);
                y-=63;
            }
            Option("Graphics",new[]{"Low","High","Ultra"},Mathf.Min(save.quality,2),k=>{save.quality=k; Look.I.SetQuality(k);},
                k=>"Controls shadows, reflections and lighting detail.");
            Option("Resolution",VideoMode.Sizes,Mathf.Clamp(save.resolution,0,VideoMode.Sizes.Length-1),k=>{save.resolution=k; VideoMode.Apply(k,save.windowMode);},
                k=>"The game's window size. 1920 x 1080 streams well through Parsec and OBS.");
            Option("Display",VideoMode.Modes,Mathf.Clamp(save.windowMode,0,2),k=>{save.windowMode=k; VideoMode.Apply(save.resolution,k);},
                k=>"Borderless fills the screen without taking it over. Windowed can be moved and resized.");
            if(GradeLab.I)
                Option("Render look",GradeLab.Names,GradeLab.I.Mode,k=>{save.grade=k; GradeLab.I.Select(k);},k=>descriptions[k]);
            Option("Master volume",new[]{"20%","40%","60%","80%","100%"},Mathf.RoundToInt(save.volume*5)-1,k=>save.volume=(k+1)*.2f,k=>"Sets the volume for music and effects together.");
            Option("Music",new[]{"On","Off"},save.music?0:1,k=>save.music=k==0,k=>"Switches the score on or off.");
            Option("Controller rumble",new[]{"On","Off"},save.rumble?0:1,k=>{ save.rumble=k==0; if(!save.rumble) Controls.Silence(); },k=>"Vibration on hits, landings and drifts.");
            Option("Inner voices",new[]{"On","Off"},save.voices?0:1,k=>save.voices=k==0,k=>"Shows the driver's thoughts during a shift.");
            menu.Add(ConsoleAction(page,"Back",new(0,0),Vector2.zero,new(145,48),back,true,new(0,0)));
            menu.onMove=index=>{if(index<explain.Count) explain[index]();};
            foreach(var describe in explain) describe();
            menu.Select(menu.items[0]);
        }

        public void Pause(bool on)
        {
            if (!on) { Clear(); Hud.I.Show(true); return; }
            var screen=Screen("left");
            var run=Run.I;
            var shell=Console(screen,"Pause console",new(0,.5f),new(80,0),new(670,680),UI.Amber,new(0,.5f));
            var page=UI.Node(shell,"Shift controls",new(.5f,.5f),Vector2.zero,new(610,620));
            UI.Img(page,UI.Cyan,new(0,1),Vector2.zero,new(52,4),new(0,1));
            UI.Lbl(page,run!=null?D.ThemeName(run.ThemeId):"Astra",new(0,1),new(0,-27),new(540,20),UI.Cyan,TextAnchor.UpperLeft,13);
            UI.Txt(page,"SHIFT PAUSED",UI.Disp,98,UI.Paper,TextAnchor.UpperLeft,new(0,1),new(0,-56),new(600,119));
            UI.Fui(page,"Topographic02",new Color(UI.Cyan.r,UI.Cyan.g,UI.Cyan.b,.14f),new(1,1),new(40,10),new(300,300),new(1,1),-1.5f);
            UI.Fui(page,"Graph04",new Color(UI.Amber.r,UI.Amber.g,UI.Amber.b,.22f),new(1,0),new(0,96),new(200,190),new(1,0));
            UI.Txt(page,run!=null?$"{run.clockStr}    /    {run.leftStr} to dawn":"",UI.Mono,18,UI.Dim,TextAnchor.UpperLeft,new(0,1),new(0,-187),new(610,34));
            var menu=NewMenu(screen);
            menu.back=()=>Game.I.TogglePause();
            menu.Add(UIRows.Row(page,1,"Resume shift",new(0,1),new(0,-258),560,menu.back,"Esc"));
            menu.Add(UIRows.Row(page,2,"Settings",new(0,1),new(0,-318),560,()=>Settings(()=>Pause(true))));
            menu.Add(UIRows.Row(page,3,"End shift",new(0,1),new(0,-378),560,()=>{Time.timeScale=1; Game.I.Abandon();},"Back to title"));
            UI.Lbl(page,"WASD drive   /   Space drift   /   Shift boost",new(0,0),new(0,70),new(600,17),UI.Dim,TextAnchor.MiddleLeft,11,new(0,0),.06f);
            UI.Lbl(page,"E lift or land   /   Space climb   /   C dive",new(0,0),new(0,43),new(600,17),UI.Dim,TextAnchor.MiddleLeft,11,new(0,0),.06f);
        }

        public void Loading(string name, string kana, string blurb)
        {
            Hud.I.Show(false); Clear(); DispatchLoad.Begin(name,blurb);
        }
        public void Loaded() { DispatchLoad.Finish(); Flash(.5f); }

        // ------------------------------------------------------------------ chapter scenes
        public void Scene((string who,string text)[] lines,string title,Action done)
        {
            Hud.I.Show(false);
            var screen=Screen("dialogue");
            Game.I.state=Game.State.Menu;
            // ---- Neon Edge story scene: a chapter tag top-left; at the bottom the commlink panel (drawn art) with the
            // portrait in a cut frame, the speaker on a red plate, the role in cyan, the line in white, keycap prompts
            Image Art(Transform p,string n,Vector2 anchor,Vector2 pos,Vector2 size,Color? col=null,Image.Type type=Image.Type.Simple)
            { var im=UI.Img(p,col??Color.white,anchor,pos,size,UpperLeft); im.sprite=Resources.Load<Sprite>("UIArt/"+n); im.type=type; return im; }
            Text Line(Transform p,string t,Font f,int size,Color col,Vector2 pos,Vector2 box,TextAnchor a=TextAnchor.UpperLeft,float track=0)
            { var tx=UI.Txt(p,t,f,size,col,a,UpperLeft,pos,box,UpperLeft,track); var sh=tx.gameObject.AddComponent<Shadow>(); sh.effectColor=new Color(0,0,0,.8f); sh.effectDistance=new Vector2(1,-1); return tx; }
            var header=Art(screen,"dlg_chapter",UpperLeft,Vector2.zero,new(900,200)).rectTransform;
            Line(header,"DISPATCH RECORDING",UI.PxB,15,UI.Amber,new(68,-28),new(260,22),track:.3f);
            string t0=title??"", t1="";
            int dot=t0.IndexOf('·'); if(dot>0){ t1=t0.Substring(dot+1).Trim(); t0=t0.Substring(0,dot).Trim(); }
            var tA=Line(header,t0.ToUpperInvariant(),UI.BodyB,44,UI.Paper,new(66,-52),new(820,56),track:.03f);
            Line(header,t1.Replace(" · ","  //  ").ToUpperInvariant(),UI.PxB,16,UI.Amber,new(68,-106),new(820,22),track:.2f);

            // the commlink: a handheld radio docked on the left, clear of the cab
            var page=Art(screen,"dlg_device",new(0,0),new(40,150),new(660,300)).rectTransform;
            page.pivot=new(0,0); page.anchoredPosition=new(40,150);
            var frame=UI.Node(page,"Portrait",UpperLeft,new(26,-56),new(150,170));
            var maskImg=Art(frame,"dlg_portrait_s_mask",UpperLeft,Vector2.zero,new(150,170),new Color(0,0,0,.7f));
            maskImg.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            var portrait=UI.Profile(maskImg.transform,null,new(.5f,.5f),Vector2.zero,new(140,160));
            Art(frame,"dlg_portrait_s",UpperLeft,Vector2.zero,new(150,170));
            var portraitChannel=Line(page,"",UI.PxB,11,UI.Cyan,new(30,-230),new(140,16),TextAnchor.UpperLeft,.12f);
            var plate=Art(page,"tag_hatch",UpperLeft,new(186,-58),new(200,34),UI.Amber,Image.Type.Sliced);
            var speaker=UI.Txt(plate.transform,"",UI.BodyB,26,UI.Ink,TextAnchor.MiddleLeft,UpperLeft,new(10,0),new(400,34),UpperLeft,.06f);
            var role=Line(page,"",UI.PxB,13,UI.Cyan,new(0,-58),new(260,16),track:.22f);
            var roleSub=Line(page,"",UI.PxB,11,UI.Amber,new(0,-74),new(300,16),track:.12f);
            var counter=Line(page,"",UI.BodyB,22,UI.Paper,new(560,-56),new(46,28),TextAnchor.UpperRight);
            Line(page,"/",UI.PxB,13,UI.Amber,new(608,-64),new(20,18));
            var total=Line(page,"",UI.PxB,13,UI.Amber,new(616,-64),new(30,18));
            var previous=Line(page,"",UI.Body,1,new Color(0,0,0,0),new(0,0),new(1,1)); previous.enabled=false;
            var active=Line(page,"",UI.Dialogue,23,UI.Paper,new(186,-110),new(450,128));
            active.lineSpacing=1.02f;
            // a live waveform under the line while it types
            var eq=new List<RectTransform>();
            for(int q=0;q<34;q++){ var b=Art(page,"eqbar",UpperLeft,new(186+q*7,-262),new(4,22),UI.Amber).rectTransform; b.pivot=new(.5f,0); b.anchoredPosition=new(188+q*7,-284); eq.Add(b); }
            var measure=new TextGenerator();
            int index=-1;
            float typed=0;
            bool complete=false;
            string line="";
            Action advance=null;
            float kx=440;
            var k1=Art(page,"keycap",UpperLeft,new(kx,-252),new(58,24),null,Image.Type.Sliced);
            UI.Txt(k1.transform,"ENTER",UI.PxB,12,UI.Paper,TextAnchor.MiddleCenter,UpperLeft,Vector2.zero,new(58,24),UpperLeft,.06f);
            Line(page,"NEXT",UI.PxB,13,UI.Paper,new(kx+64,-254),new(60,20),track:.16f);
            var k2=Art(page,"keycap",UpperLeft,new(kx+112,-252),new(40,24),null,Image.Type.Sliced);
            UI.Txt(k2.transform,"ESC",UI.PxB,12,UI.Paper,TextAnchor.MiddleCenter,UpperLeft,Vector2.zero,new(40,24),UpperLeft,.06f);
            Line(page,"SKIP",UI.PxB,13,UI.Amber,new(kx+158,-254),new(50,20),track:.16f);
            void Finish()
            {
                if(complete) return;
                complete=true;
                Voice.Stop();
                Clear();
                done?.Invoke();
            }
            advance=()=>
            {
                if(complete) return;
                if(typed<line.Length) { typed=line.Length; active.text=line; return; }
                if(++index>=lines.Length) { Voice.Stop(); Finish(); return; }
                var (who,current)=lines[index];
                Voice.Say(who,current,true,D.IsVoice(who));
                bool narration=who=="narr";
                speaker.text=narration?"":D.CastName(who).ToUpperInvariant(); plate.gameObject.SetActive(!narration);
                float pw=speaker.preferredWidth+60; plate.rectTransform.sizeDelta=new(pw,34);
                var roleText=narration?"":D.CastRole(who); int cut=roleText.IndexOf('·');
                role.text=(cut>0?roleText.Substring(0,cut).Trim():roleText).ToUpperInvariant(); roleSub.text=cut>0?roleText.Substring(cut+1).Trim().ToUpperInvariant():"";
                role.rectTransform.anchoredPosition=new(186+pw+12,-60); roleSub.rectTransform.anchoredPosition=new(186+pw+12,-76);
                portraitChannel.text="SIG 94%";
                counter.text=$"{index+1:00}"; total.text=$"{lines.Length:00}";
                var face=narration?null:Portraits.Story(who)??Portraits.Get(who);
                frame.gameObject.SetActive(face!=null);
                if(face) portrait.texture=face;
                if(index>0)
                {
                    var (earlier,transcript)=lines[index-1];
                    previous.text=(earlier=="narr"?"":D.CastName(earlier).ToUpperInvariant()+"   ")+transcript;
                    previous.verticalOverflow=VerticalWrapMode.Truncate;
                }
                line=current??"";
                var layout=active.GetGenerationSettings(active.rectTransform.rect.size);
                layout.fontSize=23;
                layout.resizeTextForBestFit=true;
                layout.resizeTextMinSize=17;
                layout.resizeTextMaxSize=23;
                measure.Populate(line,layout);
                active.fontSize=Mathf.Max(17,measure.fontSizeUsedForBestFit);
                active.text="";
                active.color=narration?UI.Dim:UI.Paper;
                typed=0;
                Sfx.Play("tick",.35f,1.2f);
            };
            var background=screen.gameObject.AddComponent<Button>();
            background.transition=Selectable.Transition.None;
            background.navigation=new Navigation { mode=Navigation.Mode.None };
            background.onClick.AddListener(()=>advance());
            var keys=screen.gameObject.AddComponent<SceneKeys>();
            keys.next=advance;
            keys.skip=Finish;
            keys.tick=dt=>
            {
                if(complete || typed>=line.Length) return;
                int last=(int)typed;
                typed=Mathf.Min(line.Length,typed+dt*70);
                if((int)typed!=last) active.text=line.Substring(0,(int)typed);
                for(int q=0;q<eq.Count;q++){ float lv=typed<line.Length?.25f+.75f*Mathf.PerlinNoise(q*.37f,Time.unscaledTime*7):.12f; eq[q].localScale=new Vector3(1,lv,1); }
            };
            advance();
            Game.I.Orbit("scene");
        }
        class SceneKeys : MonoBehaviour
        {
            public Action next, skip; public Action<float> tick;
            void Update()
            {
                tick?.Invoke(Time.unscaledDeltaTime);
                if (Controls.Confirm) next();
                else if (Controls.Back) skip();
            }
        }
        public bool HasScene => layer.GetComponentInChildren<SceneKeys>() != null;
        public void SkipScene() { foreach (var k in layer.GetComponentsInChildren<SceneKeys>()) { k.skip(); return; } }
        public void PressFirst() { var m = layer.GetComponentInChildren<Menu>(); if (m != null && m.items.Count > 0) m.items[0].Press(); }
        internal bool PressEncounterChoiceForCapture(int index)
        {
            var menu=encOpts ? encOpts.GetComponent<Menu>() : null;
            if(!HasEncounterChoices || !menu || index<0 || index>=menu.items.Count) return false;
            menu.items[index].Press();
            return true;
        }

        public void PressLast() { var m = layer.GetComponentInChildren<Menu>(); if (m != null && m.items.Count > 0) m.items[^1].Press(); }

        // ------------------------------------------------------------------ the receipt
        public void Results(string kind, RunState run, int scrap, int rep, Action onDone)
        {
            Hud.I.Show(false); var s = Screen("dispatch");
            var (t, sub) = kind switch
            {
                "dawn" => ("HOME", "You beat the Dawn Wave. The city is waking up; you could get some sleep yourself."),
                "wreck" => ("TOTALLED", "Moss is on his way with the tow truck, and he drives it even worse than you."),
                "bloom" => ("CLAIMED", "The Dawn Wave caught you on a live street. Halcyon has your plate now."),
                _ => ("CLOCKED OFF", "You clocked off early, but the rain is still working."),
            };
            var shell=Console(s,"Astra shift report",new(.5f,.5f),Vector2.zero,new(1132,717),UI.Amber);
            var page=UI.Node(shell,"Shift report",new(.5f,.5f),Vector2.zero,new(1060,660));
            UI.Img(page,UI.Cyan,new(0,1),Vector2.zero,new(54,4));
            UI.Lbl(page,"Astra  /  Shift report",new(0,1),new(0,-27),new(520,23),UI.Cyan,TextAnchor.UpperLeft,14);
            UI.Txt(page,t,UI.Disp,101,UI.Paper,TextAnchor.UpperLeft,new(0,1),new(-3,-57),new(640,115));
            UI.Txt(page,sub,UI.Body,22,UI.Paper,TextAnchor.UpperLeft,new(0,1),new(0,-191),new(470,110));
            Stat(page,"Total earned","¢"+run.total,UI.Cyan,new(0,1),new(0,-349),54);
            Stat(page,"Scrap","+"+scrap,UI.Paper,new(0,1),new(0,-470));
            Stat(page,"Reputation","+"+rep,UI.Paper,new(0,1),new(210,-470));

            var records=Console(page,"Shift records",new(1,1),new(0,-58),new(516,499),UI.Cyan,new(1,1));
            var rows=new[]
            {
                ("Districts",$"{run.di+(kind=="dawn"?1:0)} / 4"),("Fares",run.fares.ToString()),
                ("Stars",run.stars.ToString()),("Near misses",run.near.ToString()),
                ("Drones downed",run.drones.ToString()),("Parts fitted",run.mods.Count.ToString())
            };
            for(int i=0;i<rows.Length;i++)
            {
                float y=-32-i*75;
                UI.Txt(records,rows[i].Item1,UI.Body,20,UI.Paper,TextAnchor.MiddleLeft,new(0,1),new(35,y),new(260,34),new(0,1));
                UI.Txt(records,rows[i].Item2,UI.Mono,26,UI.Cyan,TextAnchor.MiddleRight,new(1,1),new(-35,y),new(150,34),new(1,1));
                if(i<rows.Length-1) UI.Img(records,UI.Hair,new(0,1),new(35,y-51),new(446,1));
            }
            NewMenu(s).Add(ConsoleAction(page,"Return to garage",new(1,0),new(0,14),new(270,53),
                ()=>{Flash(); onDone();},true,new(1,0)));

        }

        // ------------------------------------------------------------------ Moss's garage
        static readonly (string name, string mat, string desc)[] Liveries = { ("T-42 Classic", "HY_taxi", "Gunmetal, silver and taxi orange."), ("Canal Teal", "HY_taxi_v1", "Moss found a tin of it in the canal."), ("Oxblood", "HY_taxi_v2", "For drivers who'd rather not show the stains.") };
        public static string LiveryMat(int i) => Liveries[Mathf.Clamp(i, 0, Liveries.Length - 1)].mat;
        static readonly Dictionary<string, string> MossTab = new()
        {
            ["paint"] = "Pick a colour. I've got eight tins and one of them is mostly rust.",
            ["up"] = "The real work happens under the panels. Engine, tyres, cells, that sort of thing.",
            ["crew"] = "Somebody should ride along with you. You talk to the dashboard otherwise.",
        };
        static readonly Dictionary<string, string> MossUp = new() { ["engine"] = "Engine's louder now. That's mostly the same thing as faster.", ["grip"] = "New rubber. Try to keep at least two of them on the road.", ["armor"] = "More plating. It won't make you a better driver, but it helps you survive being this one.", ["cells"] = "Fresh lift cells. You'll stay up longer, so please don't take that as a challenge.", ["boost"] = "Bigger nitro bottle. I've labelled it \"do not\" in three languages.", ["meter"] = "I adjusted the meter. Legally speaking, I adjusted nothing.", ["masks"] = "More holo-plates. Don't tell me whose faces they are." };
        static readonly Dictionary<string, string> MossCrew = new() { ["moss"] = "Me? Fine. Somebody has to fix it while you're still driving it.", ["kiki"] = "Kiki can talk to drones. Mostly she insults them, but it works.", ["vell"] = "Vell rides along. Best ears in the city for a fare.", ["nana"] = "Nana brings soup. You do NOT complain about the soup.", ["soo"] = "Soo. Fast, rude, very good. Don't let her drive." };

        // ------------------------------------------------------------------ street encounters: letterbox, subtitles, checks
        RectTransform enc, encOpts, encRoll;
        Text encName, encText;
        RawImage encPortrait;
        RenderTexture encLead;
        string encRole;
        Action encAdvance;
        Coroutine encCo;
        internal bool HasEncounterChoices { get; private set; }
        internal bool HasEncounterPortrait => encLead && encLead.IsCreated();

        internal bool PickEncounterChoiceForCapture(Predicate<string> match)
        {
            if (!HasEncounterChoices || !encOpts.TryGetComponent<Menu>(out var menu)) return false;
            var choice = menu.items.Find(row => match(row.label.text));
            if (!choice) return false;
            menu.Select(choice);
            choice.Press();
            return true;
        }

        public void EncounterOpen(object ev, RunState run)
        {
            EncounterClose();
            enc = UI.Fill(encLayer, "Street encounter");
            var click = UI.Fill(enc, "Advance dialogue");
            var hit = click.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = click.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => encAdvance?.Invoke());

            var signal = UI.Amber;
            var title = UI.Node(enc, "Encounter title", new(0, 1), new(64, -62), new(565, 144));
            var titlePlate = DispatchDrawing.Attach(title,"Encounter title bracket");
            titlePlate.Gradient(new Color(.040f,.066f,.082f,.91f),new Color(.04f,.066f,.082f,.23f),
                new(0,0),new(565,0),new(565,107),new(527,142),new(0,142));
            titlePlate.Stroke(new Color(1,.55f,.38f,.65f),1,new(0,0),new(0,124));
            titlePlate.Face(new Color(1,.43f,.26f,.64f),new(0,8),new(28,8),new(28,73),new(0,100));
            for (int y=0;y<75;y+=8)
                titlePlate.Stroke(new Color(.24f,.10f,.09f,.46f),1,new(0,y+18),new(28,y));
            UI.Lbl(title, run.finale ? "Operation" : "Random event", new(0, 1), new(72, -7), new(460, 25), signal, size: 15, track: .19f);
            encRole = D.S(ev, "title", "ENCOUNTER").ToUpperInvariant();
            var eventName = UI.Txt(title, encRole, UI.Disp, 59, UI.Paper, TextAnchor.MiddleLeft, new(0, 1), new(69, -31), new(484, 66));
            eventName.resizeTextForBestFit = true;
            eventName.resizeTextMinSize = 37;
            eventName.resizeTextMaxSize = 59;
            string district = D.ThemeName(Run.I.ThemeId);
            UI.Lbl(title, (run.finale ? "Dispatch" : "Street encounter") + "  //  " + district, new(0, 1), new(72, -105), new(480, 28), UI.Paper, size: 13, track: .18f);
            var locator = UI.Node(enc, "Corner locator", new(1, 1), new(-54, -65), new(30, 30), new(1, 1));
            var reticle = DispatchDrawing.Attach(locator,"Encounter reticle");
            reticle.Stroke(signal,1,new(0,8),new(0,0),new(8,0));
            reticle.Stroke(signal,1,new(22,0),new(30,0),new(30,8));
            reticle.Stroke(signal,1,new(0,22),new(0,30),new(8,30));
            reticle.Stroke(signal,1,new(22,30),new(30,30),new(30,22));
            UI.Img(locator, signal, new(.5f,.5f), Vector2.zero, new(3,3));

            if (run.wares.Count > 0)
            {
                var items = new List<string>();
                foreach (var ware in run.wares) items.Add(Catalog.WareName(ware));
                UI.Lbl(enc, string.Join("  /  ", items), new(1, 0), new(-52, 29), new(480, 42), UI.Dim, TextAnchor.LowerRight, 11, new(1, 0), .06f);
            }

            var dock = UI.Node(enc,"Street dialogue dock",Vector2.zero,new(64,62),new(855,469));
            var top = new Vector2(0,1);
            var slab = UI.Node(dock,"Dialogue glass",top,Vector2.zero,new(855,225));
            var edges = DispatchDrawing.Attach(slab,"Bevel and event signal");
            var glass = new Color(.03f,.037f,.052f,.94f);
            var amber = new Color(1f,.36f,.31f,.8f);
            edges.Face(glass,new(0,28),new(18,6),new(203,6),new(238,42),new(0,42));
            edges.Face(glass,new(0,42),new(812,42),new(855,84),new(855,202),new(831,225),new(0,225));
            edges.Stroke(amber,1.15f,new(0,52),new(0,28),new(18,6),new(203,6),new(238,42),
                new(812,42),new(855,84),new(855,202),new(831,225),new(5,225),new(5,58));
            edges.Stroke(new Color(1,.45f,.31f,.42f),5,new(6,192),new(6,215),new(37,215));
            edges.Stroke(signal,1.7f,new(6,194),new(6,217),new(52,217));
            for (int y=0;y<4;y++)
            for (int x=0;x<5;x++)
                UI.Img(slab,amber,top,new(771+x*13,-159-y*12),new(1.7f,1.7f));

            var portrait = UI.Node(slab,"Encounter portrait",top,new(24,-29),new(164,183));
            UI.Img(portrait, UI.Hex("20181b"), top, Vector2.zero, portrait.sizeDelta);
            encPortrait = UI.Profile(portrait,null,new(.5f,.5f),Vector2.zero,portrait.sizeDelta-new Vector2(4,4));
            encPortrait.color = new Color(1,.57f,.46f);
            encPortrait.enabled = false;
            var scanner = DispatchDrawing.Attach(portrait,"Portrait scanlines");
            for (int y=0;y<180;y+=4)
                scanner.Stroke(new Color(.033f,.017f,.022f,.14f),1,new(0,y),new(164,y));
            scanner.Stroke(amber,1,new(0,20),new(0,13),new(13,0),new(160,0));
            scanner.Stroke(amber,1,new(164,161),new(164,169),new(151,182),new(12,182));

            var tab = UI.Node(slab,"Speaker tab",top,new(195,-24),new(222,33));
            var speaker = DispatchDrawing.Attach(tab,"Cut speaker tab");
            speaker.Gradient(UI.Gold,UI.Hex("d9c823"),new(52,0),new(221,0),new(191,33),new(22,33));
            for (int i=0;i<2;i++)
                speaker.Face(amber,new(25+i*13,0),new(32+i*13,0),new(7+i*13,33),new(0+i*13,33));
            encName = UI.Txt(tab, encRole, UI.BodyB, 18, UI.Ink, TextAnchor.MiddleLeft, new(0,.5f),new(61,0),new(135,32),new(0,.5f));
            encName.resizeTextForBestFit=true; encName.resizeTextMinSize=12; encName.resizeTextMaxSize=18;

            for (int i = 0; i < 43; i++)
            {
                float bar = 2 + 9 * Mathf.PerlinNoise(i * .38f, 4.3f) * (1 - i / 52f);
                UI.Img(slab, new Color(1, .58f, .43f, .78f), top, new(242 + i * 4.7f, -95), new(1.2f, bar), new(.5f, .5f));
            }

            encText = UI.Txt(slab, "", UI.Dialogue, 25, UI.Paper, TextAnchor.UpperLeft, top, new(240, -117), new(564, 94), line: 1.11f);
            encText.resizeTextForBestFit = true;
            encText.resizeTextMinSize = 16;
            encText.resizeTextMaxSize = 25;
            encText.verticalOverflow = VerticalWrapMode.Truncate;
            encOpts = UI.Node(dock,"Response list",top,new(55,-245),new(709,219));
            encRoll = UI.Node(dock, "Skill check", new(.5f, 1), new(0, 92), new(720, 72), new(.5f, 1));
        }

        public void EncounterClose()
        {
            HasEncounterChoices=false;
            Voice.Stop();
            if (encCo != null) StopCoroutine(encCo);
            encCo=null;
            encAdvance=null;
            if (enc != null) Destroy(enc.gameObject);
            enc=null;
            if (encLead)
            {
                encLead.Release();
                Destroy(encLead);
                encLead=null;
            }
        }

        internal void CaptureEncounterActor(Peds.Ped actor) => StartCoroutine(EncounterPortrait(actor));

        IEnumerator EncounterPortrait(Peds.Ped actor)
        {
            var current = enc;
            yield return new WaitForEndOfFrame();
            if (!current || current != enc || actor?.gaze == null) yield break;
            var portrait = new GameObject("Street portrait camera");
            var camera = portrait.AddComponent<Camera>();
            var hd = portrait.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
            camera.enabled=false;
            camera.cullingMask = 1 << actor.t.gameObject.layer;
            camera.nearClipPlane = .035f;
            camera.farClipPlane = 1.7f;
            camera.fieldOfView = 32;
            camera.aspect = 164f / 183f;
            hd.volumeLayerMask = Look.I.hdCam.volumeLayerMask;
            hd.customRenderingSettings = true;
            var settings = hd.renderingPathCustomFrameSettings;
            var mask = hd.renderingPathCustomFrameSettingsOverrideMask;
            // The portrait camera only sees the actor layer. It cannot sample the city geometry.
            foreach (var field in new[]
            {
                UnityEngine.Rendering.HighDefinition.FrameSettingsField.RayTracing,
                UnityEngine.Rendering.HighDefinition.FrameSettingsField.SSR,
                UnityEngine.Rendering.HighDefinition.FrameSettingsField.SSGI
            })
            {
                settings.SetEnabled(field,false);
                mask.mask[(uint)field]=true;
            }
            hd.renderingPathCustomFrameSettings=settings;
            hd.renderingPathCustomFrameSettingsOverrideMask=mask;
            hd.clearColorMode = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR = new Color(.027f,.014f,.018f,1);
            var at = actor.gaze.position + Vector3.up * .073f;
            var eye = at + actor.t.forward * .72f - actor.t.right * .49f + Vector3.up * .04f;
            portrait.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(at-eye,Vector3.up));
            var captured = new RenderTexture(191,213,24,RenderTextureFormat.ARGB32);
            camera.targetTexture=captured;
            camera.depth = Look.I.cam.depth - 1;
            bool complete = false;
            void FinishCamera(UnityEngine.Rendering.ScriptableRenderContext _, Camera finished)
            {
                if (finished != camera) return;
                complete = true;
                camera.enabled = false;
            }
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += FinishCamera;
            try
            {
                camera.enabled = true;
                float deadline = Time.realtimeSinceStartup + .75f;
                while (!complete && current && current == enc && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!complete || !current || current != enc) yield break;
                encLead=captured;
                encPortrait.texture=captured;
                encPortrait.enabled=true;
            }
            finally
            {
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= FinishCamera;
                camera.enabled=false;
                camera.targetTexture=null;
                Destroy(portrait);
                if (encLead != captured)
                {
                    captured.Release();
                    Destroy(captured);
                }
            }
        }

        public void EncounterLines((string who, string text)[] lines, object ev, Action done) { if (enc == null) return; HasEncounterChoices = false; foreach (Transform c in encOpts) Destroy(c.gameObject); encCo = StartCoroutine(EncLines(lines, ev, done)); }
        IEnumerator EncLines((string who, string text)[] lines, object ev, Action done)
        {
            var cast = D.O(D.G(ev, "cast"));
            foreach (var (who, text) in lines)
            {
                var c = cast != null && cast.TryGetValue(who, out var cc) ? cc : null;
                bool narr = who == "narr", inner = D.IsVoice(who) || D.Has(D.Obj("SKILLS"), who);
                string name = narr || who == "npc" ? encRole : c != null ? D.S(c, "name", encRole) : D.CastName(who);
                encName.text = name.ToUpperInvariant();
                encText.color = inner ? UI.Gold : UI.Paper;
                Texture portrait = !narr && !inner && who != "npc" ? Portraits.Story(who) : null;
                encPortrait.texture = portrait ? portrait : encLead;
                encPortrait.enabled = encPortrait.texture != null;
                encPortrait.color = portrait ? Color.white : new Color(1,.57f,.46f);
                if (!narr) Voice.Say(who == "npc" ? encRole : (c != null ? D.S(c, "name", who) : who), text, false, inner);
                float k = 0; bool skip = false;
                encAdvance = () => { skip = true; Voice.Stop(); };
                while (k < text.Length) { if (skip) break; k += Time.deltaTime * 70; encText.text = text.Substring(0, Mathf.Min(text.Length, (int)k)); yield return null; }
                encText.text = text; skip = false;
                float hold = .7f + Mathf.Min(1.4f, text.Length * .014f), t = 0;
                while (t < hold && !skip) { t += Time.deltaTime; if (Controls.Confirm) encAdvance?.Invoke(); yield return null; }
                Sfx.EndStreetDialogue();
            }
            encAdvance = null; encCo = null; done();
        }
        public void EncounterOpts(List<Encounters.Opt> opts, Action<Encounters.Opt> onPick)
        {
            if (enc == null) return;
            foreach (Transform child in encOpts) Destroy(child.gameObject);
            var previous = encOpts.GetComponent<Menu>();
            if (previous) { previous.enabled = false; Destroy(previous); }
            var menu = encOpts.gameObject.AddComponent<Menu>();
            HasEncounterChoices = opts.Count > 0;
            float rowHeight = Mathf.Min(49, 217f / Mathf.Max(1, opts.Count));
            float width = encOpts.sizeDelta.x;
            float height = opts.Count * rowHeight;
            var frame = DispatchDrawing.Attach(encOpts,"Response frame");
            frame.Stroke(new Color(1,.55f,.40f,.65f),1,new(-55,0),new(-55,height-13),new(-17,height+25),
                new(65,height+25),new(74,height+29),new(311,height+29));
            frame.Stroke(new Color(1,.48f,.29f,.36f),3,new(-55,height*.36f),new(-55,height*.62f));
            frame.Stroke(UI.Hex("fc8862"),2,new(75,height+29),new(132,height+29));
            for (int i = 0; i < opts.Count; i++)
            {
                var option = opts[i];
                string tag = option.skill != null ? $"[{option.skill} {option.diff} · {Mathf.RoundToInt(option.p * 100)}%]"
                    : option.item != null ? $"[{Catalog.WareName(option.item).ToUpperInvariant()}]" : "";
                var row = UI.Button(encOpts, "", new(0, 1), new(0, -i * rowHeight), new(width, rowHeight - 1), null);
                row.onClick = () =>
                {
                    if (!menu.enabled) return;
                    menu.enabled = false;
                    HasEncounterChoices = false;
                    foreach (Transform child in encOpts) Destroy(child.gameObject);
                    Destroy(menu);
                    encName.text = "YOU";
                    encText.text = option.text;
                    encText.color = UI.Paper;
                    StartCoroutine(After(.65f, () => onPick(option)));
                };
                Destroy(row.label.gameObject);
                row.label = UI.Txt(row.transform, option.text, UI.Mono, 21, UI.Paper, TextAnchor.MiddleLeft,
                    new(0, .5f), new(92, 0), new(tag.Length == 0 ? 545 : 414, rowHeight - 4), new(0, .5f));
                row.label.resizeTextForBestFit = true;
                row.label.resizeTextMinSize = 12;
                row.label.resizeTextMaxSize = 21;
                row.label.verticalOverflow = VerticalWrapMode.Truncate;
                row.rule = UI.Img(row.transform, UI.Hair, new(0, 0), new(0, 0), new(width, 1));
                row.sub = UI.Txt(row.transform, tag, UI.Mono, 14, UI.Gold, TextAnchor.MiddleRight, new(1, .5f), new(-53, 0), new(142, rowHeight), new(1, .5f));
                row.sub.horizontalOverflow = HorizontalWrapMode.Overflow;
                row.ribbonArrow = UI.Txt(row.transform, "→", UI.BodyB, 26, UI.Ink, TextAnchor.MiddleRight, new(1, .5f), new(-19, 0), new(33, rowHeight), new(1, .5f));
                row.choiceMark = UI.Txt(row.transform, "□", UI.Body, 23, UI.Paper, TextAnchor.MiddleCenter, new(0, .5f), new(43, 0), new(27, rowHeight), new(.5f, .5f));
                menu.Add(row);
                row.Refresh();
            }
        }
        IEnumerator After(float t, Action a) { yield return new WaitForSeconds(t); a(); }
        public void EncounterRoll(Roll res, bool canReroll, Action<bool> cb) { if (enc != null) StartCoroutine(EncRollCo(res, canReroll, cb)); }
        IEnumerator EncRollCo(Roll res, bool canReroll, Action<bool> cb)
        {
            foreach (Transform c in encRoll) Destroy(c.gameObject);
            var p = Console(encRoll,"Skill check",new(.5f,1),Vector2.zero,new(720,150),UI.Hex(D.SkillCol(res.skill)),new(.5f,1));
            var wheel = Wheel.Make(p, new Vector2(18, -14), 120, res);
            yield return wheel.Spin(res);
            if (canReroll)
            {
                bool? answer = null; var m = encOpts.gameObject.AddComponent<Menu>();
                m.Add(ConsoleAction(encOpts,"Spin again  /  Fuzzy dice",new(.5f,1),new(-170,0),new(320,46),()=>answer=true,true));
                m.Add(ConsoleAction(encOpts,"Accept",new(.5f,1),new(170,0),new(320,46),()=>answer=false));
                while (answer == null) yield return null;
                foreach (Transform c in encOpts) Destroy(c.gameObject); Destroy(m);
                if (p) Destroy(p.gameObject); cb(answer.Value);
            }
            else { yield return new WaitForSeconds(1.3f); if (p) Destroy(p.gameObject); cb(false); }
        }
        public void EncounterShop(List<Encounters.ShopItem> items, bool clean, Func<Encounters.ShopItem, bool> onBuy, Action onDone)
        {
            if (enc == null) return; foreach (Transform c in encOpts) Destroy(c.gameObject);
            var m = encOpts.gameObject.AddComponent<Menu>(); m.horizontal = true;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i]; var col = it.kind == "mod" ? UI.Hex(Catalog.TagCol.TryGetValue(it.mod.tag, out var h) ? h : "#ff5a1f") : UI.Amber;
                float width=(encOpts.sizeDelta.x-12*Mathf.Max(0,items.Count-1))/Mathf.Max(1,items.Count);
                var b=ConsoleCard(encOpts,new(i*(width+12),0),new(width,176),null);
                UI.Lbl(b.transform, it.kind == "mod" ? it.mod.tag + (clean ? "" : " · HOT") : "TRUNK", new Vector2(0, 1), new Vector2(16, -16), new Vector2(width-26, 15), col, TextAnchor.UpperLeft, 10);
                UI.Txt(b.transform, it.kind == "mod" ? it.mod.name : Catalog.WareName(it.ware), UI.PxB, 14, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(16, -34), new Vector2(width-30, 40), null, .08f);
                UI.Txt(b.transform, it.kind == "mod" ? it.mod.desc : Catalog.WareDesc(it.ware), UI.Body, 15, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(16, -76), new Vector2(width-30, 68));
                var price = UI.Txt(b.transform, "¢" + it.price, UI.Jp, 20, UI.Amber, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-14, 10), new Vector2(120, 24), new Vector2(1, 0));
                b.onClick = () => { if (it.sold) return; if (onBuy(it)) { it.sold = true; price.text = "SOLD"; b.disabled=true; b.Refresh(); } };
                m.Add(b);
            }
            m.Add(ConsoleAction(encOpts,"That's everything, thanks.",new(.5f,1),new(0,-186),new(520,46),()=>{ foreach(Transform c in encOpts) Destroy(c.gameObject); Destroy(m); onDone(); }));
        }
        public void EncounterEnd(Action cb)
        {
            if (enc == null) return; foreach (Transform c in encOpts) Destroy(c.gameObject);
            var m = encOpts.gameObject.AddComponent<Menu>();
            m.Add(ConsoleAction(encOpts,"Continue  →",new(.5f,1),Vector2.zero,new(260,46),()=>{Destroy(m); foreach(Transform c in encOpts) Destroy(c.gameObject); cb();},true));
        }
    }
}
