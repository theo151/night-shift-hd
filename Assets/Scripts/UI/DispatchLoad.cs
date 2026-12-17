using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    public sealed class DispatchLoad : MonoBehaviour
    {
        public static DispatchLoad active;
        static readonly Color Indigo = UI.Hex("111c24"), Lamp=UI.Hex("ff8050"), Cream=UI.Hex("eee7d2");
        static readonly Color Wire = new(.53f,.61f,.64f,.35f);
        static readonly string[] StageNames={"SYS","NAV","MAP","ENV","AI","COM"};
        static readonly float[] Thresholds={.06f,.12f,.20f,.88f,.95f,.99f};
        readonly Image[] cells=new Image[42];
        readonly Text[] stages=new Text[StageNames.Length];
        Vector2[] route;
        RectTransform signal;
        Text phase,percent;
        float target,progress;
        int filled=-1,stage=-1;

        public static void Begin(string district,string detail)
        {
            if(active) Destroy(active.gameObject);
            UI.Init();
            var go=new GameObject("Astra loading",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=go.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=300;
            var scale=go.GetComponent<CanvasScaler>();
            scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1920,1080);
            scale.matchWidthOrHeight=1;
            active=go.AddComponent<DispatchLoad>();
            active.Compose(go.transform,district,detail);
        }

        void Compose(Transform root,string district,string detail)
        {
            var skin=UI.Fill(root,"Key art");
            var art=skin.gameObject.AddComponent<RawImage>();
            art.texture=Resources.Load<Texture2D>("NightShiftTitleArt");
            art.color=art.texture?new Color(.81f,.86f,.88f):Indigo;
            art.uvRect=new Rect(-.137f,.04f,1.08f,.96f);
            art.raycastTarget=true;
            var back=UI.Node(skin,"Art layout",new(.5f,.5f),Vector2.zero,new(1840,1016));
            UI.TraceCorners(back,1840,1016,Wire);
            var stripe=UI.Img(back,new Color(1,.29f,.12f,.36f),new(.5f,.5f),new(-356,-2),new(62,1160));
            stripe.rectTransform.localRotation=Quaternion.Euler(0,0,-29);
            var line=UI.Img(back,new Color(1,.31f,.12f,.18f),new(.5f,.5f),new(-392,-2),new(122,1153));
            line.rectTransform.localRotation=Quaternion.Euler(0,0,-29);
            var head=UI.Node(back,"Dispatch masthead",new(0,1),new(101,-33),new(680,415));
            UI.Slashes(head,new(5,-10),Lamp,1.35f);
            UI.Lbl(head,"Astra municipal dispatch",new(0,1),new(71,-1),new(595,22),Cream,TextAnchor.UpperLeft,15,null,.19f);
            UI.Txt(head,"ナイトシフト",UI.Jp,28,Cream,TextAnchor.UpperLeft,new(0,1),new(0,-101),new(500,36));
            UI.Txt(head,"NIGHT SHIFT",UI.Disp,145,Cream,TextAnchor.UpperLeft,new(0,1),new(-5,-142),new(750,163),null,-.025f);
            UI.Lbl(head,district,new(0,1),new(0,-306),new(620,29),Cream,TextAnchor.UpperLeft,18,null,.19f);
            UI.Txt(head,detail,UI.Body,15,UI.Dim,TextAnchor.UpperLeft,new(0,1),new(0,-347),new(625,44));
            UI.Lbl(back,"V"+Application.version,new(1,0),new(-70,28),new(148,16),Cream,TextAnchor.LowerRight,11,new(1,0));

            var plot=UI.Img(back,new Color(.039f,.074f,.09f,.94f),new(.5f,0),new(0,205),new(1650,322),new(.5f,0));
            plot.sprite=UI.DispatchPlate;
            plot.type=Image.Type.Sliced;
            UI.TraceCorners(plot.rectTransform,1650,322,Lamp);
            UI.Lbl(plot.transform,"// Dispatch initialization",new(0,1),new(150,-22),new(550,21),Cream,TextAnchor.UpperLeft,14,null,.14f);
            UI.Img(plot.transform,Wire,new(0,1),new(134,-56),new(1,230));
            for(int i=0;i<stages.Length;i++)
                stages[i]=UI.Lbl(plot.transform,StageNames[i],new(0,1),new(49,-76-i*33),new(81,17),Wire,TextAnchor.UpperLeft,15,null,.18f);

            var grid=UI.Node(plot.transform,"Route plot",new(0,0),new(171,43),new(1424,226),new(0,0));
            var mid=new Vector2(.5f,.5f);
            for(int x=0;x<=20;x++) UI.Img(grid,Wire*.42f,mid,new(-700+x*70,0),new(1,216));
            for(int y=0;y<=6;y++) UI.Img(grid,Wire*.42f,mid,new(0,-108+y*36),new(1400,1));
            route=new[] {new Vector2(-698,-60),new Vector2(-532,-60),new Vector2(-440,-29),new Vector2(-214,-29),
                new Vector2(-117,17),new Vector2(216,17),new Vector2(317,61),new Vector2(699,61)};
            var secondary=new[] {new Vector2(-699,64),new Vector2(-507,64),new Vector2(-409,32),
                new Vector2(-234,32),new Vector2(-61,-13),new Vector2(306,-13),new Vector2(401,-75),new Vector2(699,-75)};
            Draw(secondary,Wire,1);
            Draw(route,Cream,2);
            foreach(var node in route)
            {
                UI.Img(grid,Cream,mid,node,new(9,9));
                UI.Img(grid,Indigo,mid,node,new(5,5));
            }
            signal=UI.Img(grid,Lamp,mid,route[0],new(15,15)).rectTransform;
            UI.TraceCorners(UI.Node(signal,"Signal brackets",mid,Vector2.zero,new(47,47)),47,47,Lamp);
            void Draw(Vector2[] points,Color tint,float width)
            {
                for(int i=1;i<points.Length;i++)
                {
                    var d=points[i]-points[i-1];
                    var segment=UI.Img(grid,tint,mid,(points[i]+points[i-1])*.5f,new(d.magnitude,width));
                    segment.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                }
            }

            phase=UI.Lbl(back,"Connecting",new(0,0),new(111,162),new(440,27),Cream,TextAnchor.MiddleLeft,13,new(0,0),.11f);
            for(int i=0;i<cells.Length;i++)
            {
                var tick=UI.Img(back,Wire,new(0,0),new(563+26*i,178),new(19,12),mid);
                tick.rectTransform.localRotation=Quaternion.Euler(0,0,-26);
                cells[i]=tick;
            }
            percent=UI.Txt(back,"0%",UI.Mono,29,Cream,TextAnchor.MiddleRight,new(1,0),new(-112,155),new(98,47),new(1,0));
        }

        public static void Step(float fraction,string status)
        {
            if(!active) return;
            active.target=Mathf.Max(active.target,Mathf.Clamp01(fraction));
            active.phase.text=status.ToUpperInvariant();
            active.percent.text=Mathf.RoundToInt(active.target*100)+"%";
        }

        void Update()
        {
            progress=Mathf.MoveTowards(progress,target,Time.unscaledDeltaTime*.65f);
            int count=Mathf.CeilToInt(progress*cells.Length);
            if(count!=filled)
            {
                filled=count;
                for(int i=0;i<cells.Length;i++) cells[i].color=i<filled?(i>=filled-7?Lamp:Cream):Wire;
            }
            int next=0;
            while(next<Thresholds.Length-1 && progress>=Thresholds[next]) next++;
            if(next!=stage)
            {
                stage=next;
                for(int i=0;i<stages.Length;i++) stages[i].color=i==stage?Lamp:UI.Dim;
            }
            float k=progress*(route.Length-1);
            int segment=Mathf.Min((int)k,route.Length-2);
            signal.anchoredPosition=Vector2.Lerp(route[segment],route[segment+1],k-segment);
            signal.localScale=Vector3.one*(1+.15f*Mathf.Sin(Time.unscaledTime*5));
        }

        public static void Finish()
        {
            if(active) Destroy(active.gameObject);
            active=null;
        }
    }
}
