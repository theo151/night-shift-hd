using UnityEngine;
using UnityEngine.UI;
namespace NightShift
{
    public sealed class DispatchLoad : MonoBehaviour
    {
        public static DispatchLoad active;
        RectTransform bar, beacon;
        Text label,number;
        float value;
        public static void Begin(string district,string detail)
        {
            if(active)Destroy(active.gameObject);
            UI.Init();
            var go=new GameObject("Dispatch",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=300;
            var scale=go.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1920,1080);scale.matchWidthOrHeight=.6f;
            active=go.AddComponent<DispatchLoad>();
            var bg=UI.Fill(go.transform,"Midnight");var sheet=bg.gameObject.AddComponent<Image>();sheet.color=UI.Hex("06111c");
            var mid=Vector2.one*.5f;
            Image Line(float x,float y,float w,float h,Color col)=>UI.Img(bg,col,mid,new(x,y),new(w,h));
            Text Copy(string s,Font font,int size,float y,Color color)=>UI.Txt(bg,s,font,size,color,TextAnchor.MiddleLeft,mid,new(-550,y),new(1100,size*1.6f),new(0,.5f));
            for(int i=0;i<64;i++){
                float h=16+Mathf.Repeat(i*73.31f,123);
                Line(-542+i*17.2f,181+h*.5f,15,h,UI.Hex("102938"));
                if(i%3==1)Line(-542+i*17.2f,187+h,3,3,UI.Mag);
            }
            Line(0,181,1100,2,UI.Cyan);
            Copy("ASTRA    /    NIGHT DISPATCH                                      T–42",UI.Mono,21,135,UI.Cyan);
            Copy(district.ToUpperInvariant(),UI.Disp,94,32,UI.Paper);
            Copy(detail,UI.Body,26,-80,UI.Paper);
            Line(0,-208,1100,4,UI.Hex("284251"));
            active.bar=UI.Img(bg,UI.Amber,mid,new(-550,-208),new(1,4),new(0,.5f)).rectTransform;
            active.beacon=Line(0,-208,11,11,UI.Paper).rectTransform;
            active.label=Copy("POWERING UP",UI.Mono,18,-254,UI.Amber);
            active.number=Copy("",UI.Mono,18,-254,UI.Paper);active.number.alignment=TextAnchor.MiddleRight;
        }
        public static void Step(float f,string stage){
            if(!active)return;
            active.value=f;active.label.text=stage;active.number.text=Mathf.RoundToInt(f*100)+" %";
        }
        void Update(){
            float t=Time.realtimeSinceStartup;
            bar.sizeDelta=new Vector2(1100*value,4);
            beacon.anchoredPosition=new Vector2(-550+1100*value,-208);
            beacon.localRotation=Quaternion.Euler(0,0,t*130);
            beacon.localScale=Vector3.one*(1+.34f*Mathf.Sin(t*5));
        }
        public static void Finish(){if(active)Destroy(active.gameObject);active=null;}
    }
}
