using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    public partial class Cab
    {
        GameObject BuildFlightDeck()
        {
            var cockpitRoot=new GameObject("T42 Flight Deck");
            cockpitRoot.transform.SetParent(body,false);
            var kit=cockpitRoot.AddComponent<FlightDeck>();
            Material Skin(string label,Color tint,float metal,float smooth)
            {
                var mat=new Material(Mats.City("Fascia")) { name=label };
                mat.SetTexture("_BaseColorMap",null);
                mat.SetTexture("_MaskMap",null);
                mat.SetTexture("_NormalMap",null);
                mat.DisableKeyword("_MASKMAP");
                mat.DisableKeyword("_NORMALMAP");
                mat.SetColor("_BaseColor",tint);
                mat.SetFloat("_Metallic",metal);
                mat.SetFloat("_Smoothness",smooth);
                kit.materials.Add(mat);
                return mat;
            }

            var graphite=Skin("Charcoal ceramic",new Color(.058f,.065f,.077f),.27f,.52f);
            var grip=Skin("Moulded rubber",new Color(.031f,.035f,.044f),.02f,.35f);
            var metal=Skin("Brushed titanium",new Color(.27f,.32f,.36f),.71f,.47f);
            var enamel=Skin("Petrol anodised alloy",new Color(.033f,.145f,.158f),.51f,.57f);
            var copper=Skin("Bronzed trim",new Color(.34f,.14f,.067f),.65f,.53f);
            Material Glow(string label,Color tint,float strength)
            {
                var material=new Material(Mats.City("LampCool")) { name=label };
                material.SetColor("_BaseColor",tint*.34f);
                material.SetColor("_EmissiveColor",tint*strength);
                kit.materials.Add(material);
                return material;
            }
            var amber=Glow("Amber instrument glass",new Color(1,.46f,.13f),17);
            var cyan=Glow("Pale aqua edge light",new Color(.26f,.88f,1),12);
            var red=Glow("Red standby diode",new Color(1,.085f,.035f),12);
            var display=Skin("T42 segmented emissive display",new Color(.015f,.020f,.023f),.15f,.73f);
            var pixels=new Texture2D(256,96,TextureFormat.RGBA32,false) { name="Live instrument pixels",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
            kit.texture=pixels;
            display.SetTexture("_EmissiveColorMap",pixels);
            display.EnableKeyword("_EMISSIVE_COLOR_MAP");
            display.SetColor("_EmissiveColor",new Color(22,19,17));

            var b=new MeshBuilder();
            void Box(MeshBuilder mesh,Material mat,Vector3 at,Vector3 size)=>mesh.Box(mat,at-size*.5f,at+size*.5f);
            void Dash(Material mat,float x,float y,float z,float w,float h,float depth)
                => Box(b,mat,new Vector3(x,y,z),new Vector3(w,h,depth));
            void Tube(Material mat,float radius,params Vector3[] points)=>b.Tube(mat,points,radius,8);

            Dash(graphite,0,.582f,.64f,1.61f,.27f,.60f);
            Dash(grip,0,.497f,.485f,1.55f,.164f,.45f);
            Dash(enamel,-.349f,.720f,.48f,.862f,.065f,.47f);
            Dash(enamel,.715f,.720f,.48f,.130f,.065f,.47f);
            Dash(graphite,0,.678f,1.13f,1.52f,.13f,.70f);
            Dash(grip,0,.451f,.78f,1.53f,.07f,.66f);
            Dash(metal,0,.582f,.341f,1.57f,.022f,.026f);
            Dash(cyan,0,.572f,.324f,1.49f,.0048f,.007f);
            Dash(graphite,0,.603f,1.74f,1.31f,.12f,.66f);
            Dash(enamel,0,.633f,2.12f,1.18f,.065f,.39f);
            Dash(graphite,0,1.56f,-.37f,1.48f,.068f,1.3f);
            Dash(metal,0,1.474f,.205f,1.49f,.023f,.075f);
            Dash(graphite,0,1.468f,-.04f,.32f,.067f,.21f);
            Dash(red,.115f,1.429f,-.077f,.013f,.007f,.017f);
            Dash(amber,.075f,1.429f,-.077f,.013f,.007f,.017f);

            for (int side=-1;side<=1;side+=2)
            {
                float x=side*.832f;
                Tube(graphite,.051f,new Vector3(x,.54f,1.09f),new Vector3(x, .84f,.844f),
                    new Vector3(side*.73f,1.49f,.16f),new Vector3(side*.745f,1.55f,-.78f));
                Tube(metal,.014f,new Vector3(x-side*.028f,.68f,.963f),new Vector3(x-side*.03f,.85f,.810f),
                    new Vector3(side*.688f,1.46f,.169f));
                Dash(grip,x,.73f,-.21f,.095f,.27f,1.06f);
                Dash(enamel,x-side*.039f,.795f,-.23f,.08f,.024f,.95f);
                Dash(cyan,x-side*.086f,.808f,-.24f,.007f,.006f,.84f);
                Dash(graphite,x,.44f,-.38f,.195f,.28f,1.27f);
                Dash(metal,x-side*.068f,.65f,-.27f,.07f,.026f,.165f);
                for(int louver=0;louver<7;louver++)
                    Dash(metal,side*.665f,.618f+louver*.014f,.307f,.169f,.0045f,.022f);
            }

            Dash(grip,.35f,.781f,.615f,.535f,.235f,.29f);
            Dash(metal,.35f,.781f,.457f,.49f,.195f,.038f);
            Dash(graphite,.35f,.781f,.431f,.466f,.168f,.023f);
            Dash(amber,.35f,.855f,.414f,.405f,.006f,.005f);
            b.Quad(display,new Vector3(.139f,.729f,.395f),new Vector3(.561f,.729f,.395f),
                new Vector3(.561f,.847f,.395f),new Vector3(.139f,.847f,.395f),
                Vector2.zero,Vector2.right,Vector2.one,Vector2.up);

            Dash(graphite,-.37f,.702f,.465f,.58f,.224f,.211f);
            Dash(copper,-.37f,.706f,.349f,.53f,.15f,.033f);
            Dash(grip,-.37f,.708f,.329f,.49f,.125f,.012f);
            Dash(amber,-.37f,.750f,.318f,.43f,.0035f,.005f);
            Tube(copper,.007f,new Vector3(-.595f,.765f,.326f),new Vector3(-.605f,.747f,.312f),
                new Vector3(-.580f,.654f,.312f),new Vector3(-.164f,.654f,.312f),
                new Vector3(-.133f,.730f,.312f),new Vector3(-.151f,.764f,.326f));
            for(int fastener=0;fastener<6;fastener++)
            {
                float x=-.61f+fastener*.244f;
                Dash(copper,x,.549f,.316f,.011f,.011f,.008f);
                Dash(grip,x,.549f,.311f,.007f,.002f,.003f);
            }
            for(int bank=0;bank<9;bank++)
            {
                float x=-.558f+bank*.046f;
                Dash(metal,x,.684f,.311f,.031f,.039f,.014f);
                Dash(bank%4==0?red:cyan,x,.688f,.302f,.009f,.007f,.004f);
            }
            for(int slat=0;slat<12;slat++)
                Dash(enamel,-.59f+slat*.037f,.746f,.303f,.010f,.017f,.009f);

            Dash(metal,-.045f,.493f,.28f,.186f,.199f,.35f);
            Dash(graphite,-.045f,.493f,.097f,.153f,.118f,.055f);
            for(int i=0;i<5;i++)
            {
                Dash(i==2?red:amber,-.097f+i*.027f,.510f,.065f,.013f,.021f,.010f);
                Dash(metal,-.097f+i*.027f,.468f,.065f,.015f,.031f,.010f);
            }
            var panel=b.Bake("Ceramic dashboard and canopy frame",cockpitRoot.transform,false);
            var rim=new MeshBuilder();
            var loop=new List<Vector3>();
            for (int i=0;i<=36;i++)
            {
                float angle=i*Mathf.PI/18f;
                float x=Mathf.Cos(angle)*.239f;
                float y=Mathf.Clamp(Mathf.Sin(angle)*.203f,-.16f,.18f);
                loop.Add(new Vector3(x,y,0));
            }
            rim.Tube(grip,loop,.036f,10);
            rim.Tube(metal,loop.ConvertAll(v=>v+Vector3.forward*.032f),.008f,6);
            foreach(int side in new[]{-1,1})
            {
                rim.Tube(metal,new[]{new Vector3(side*.068f,-.025f,0),new Vector3(side*.167f,-.022f,.004f),
                    new Vector3(side*.229f,.031f,0)},.023f,8);
                Box(rim,graphite,new Vector3(side*.124f,-.009f,-.012f),new Vector3(.09f,.056f,.044f));
                Box(rim,side>0?amber:cyan,new Vector3(side*.122f,.003f,-.037f),new Vector3(.050f,.005f,.004f));
            }
            Box(rim,graphite,new Vector3(0,-.037f,-.007f),new Vector3(.147f,.144f,.062f));
            Box(rim,copper,new Vector3(0,-.041f,-.039f),new Vector3(.071f,.017f,.007f));
            var wheel=rim.Bake("Steering yoke",cockpitRoot.transform,false);
            wheel.transform.localPosition=new Vector3(.35f,.592f,.226f);
            kit.wheel=wheel.transform;
            kit.meshes.Add(panel.GetComponent<MeshFilter>().sharedMesh);
            kit.meshes.Add(wheel.GetComponent<MeshFilter>().sharedMesh);
            foreach(var mr in cockpitRoot.GetComponentsInChildren<MeshRenderer>())
            {
                mr.shadowCastingMode=ShadowCastingMode.Off;
                mr.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;
            }
            return cockpitRoot;
        }
    }

    public sealed class FlightDeck : MonoBehaviour
    {
        internal readonly List<Material> materials=new();
        internal readonly List<Mesh> meshes=new();
        internal Texture2D texture;
        internal Transform wheel;
        readonly Color32[] buffer=new Color32[256*96];
        static readonly int[] digits={63,6,91,79,102,109,125,7,127,111};
        static readonly Color32 dark=new(1,3,4,255), amber=new(255,145,57,255), jade=new(52,220,185,255);
        CabController driver;
        int lastSpeed=-1, lastLift=-1;
        bool lastAir;
        float soon;

        void OnEnable() { if(!driver) driver=GetComponentInParent<CabController>(); }
        void LateUpdate()
        {
            if(!driver) return;
            wheel.localRotation=Quaternion.Euler(6,0,Mathf.Clamp(driver.veh.SteerAngle*-2.7f,-93,93));
            if(Time.unscaledTime<soon) return;
            soon=Time.unscaledTime+.075f;
            int speed=Mathf.Clamp(Mathf.RoundToInt(driver.SpeedKmh),0,999);
            int lift=Mathf.Clamp(Mathf.RoundToInt(driver.lift*16),0,16);
            if(lastSpeed==speed && lastLift==lift && lastAir==driver.flying) return;
            lastSpeed=speed;lastLift=lift;lastAir=driver.flying;
            System.Array.Fill(buffer,dark);
            Rect(11,82,233,3,jade);
            Digit(speed/100,66,26);
            Digit(speed/10%10,112,26);
            Digit(speed%10,158,26);
            Label("KMH",209,34,amber);
            Label(lastAir?"AIR":"DRV",12,46,lastAir?jade:amber);
            for(int k=0;k<16;k++)
                Rect(13+k*14,9,10,5,k<lift?jade:new Color32(9,34,35,255));

            texture.SetPixels32(buffer);
            texture.Apply(false,false);
        }

        void Rect(int x,int y,int w,int h,Color32 tint)
        {
            for(int row=y;row<y+h;row++)
                for(int col=x;col<x+w;col++) buffer[row*256+col]=tint;
        }

        void Label(string value,int x,int y,Color32 tint)
        {
            foreach(char letter in value)
            {
                string rows=letter switch
                {
                    'K'=>"101101110101101", 'M'=>"101111111101101", 'H'=>"101101111101101",
                    'A'=>"010101111101101", 'I'=>"111010010010111", 'R'=>"110101110101101",
                    'D'=>"110101101101110", 'V'=>"101101101101010",_=>"000000000000000"
                };
                for(int row=0;row<5;row++)
                    for(int col=0;col<3;col++)
                        if(rows[row*3+col]=='1') Rect(x+col*2,y+(4-row)*2,2,2,tint);
                x+=8;
            }
        }

        void Digit(int value,int x,int y)
        {
            int mask=digits[value];
            void Bar(int bit,int a,int b,int w,int h) { if((mask&(1<<bit))!=0) Rect(x+a,y+b,w,h,amber); }
            Bar(0,5,45,27,4); Bar(1,32,25,4,19); Bar(2,32,3,4,19);
            Bar(3,5,0,27,4); Bar(4,0,3,4,19); Bar(5,0,25,4,19); Bar(6,5,22,27,4);
        }

        void OnDestroy()
        {
            foreach(var mesh in meshes) if(mesh) Destroy(mesh);
            foreach(var material in materials) if(material) Destroy(material);
            if(texture) Destroy(texture);
        }
    }
}
