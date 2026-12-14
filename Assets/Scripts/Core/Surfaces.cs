using UnityEngine;
using System.IO;
using System.Collections.Generic;
namespace NightShift
{
    public static partial class Mats
    {
        static readonly Dictionary<string,Texture2D[]> surfaces=new();
        public static Material Finish(string name,string stock,Color tint,float metal,float low,float high,float repeat,float strength)
        {
            if(!surfaces.TryGetValue(stock,out var maps))
            {
                var bytes=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,stock+".pbr"));
                int size=Mathf.RoundToInt(Mathf.Sqrt(bytes.Length/12f));
                if(size*size*12!=bytes.Length)throw new InvalidDataException(stock);
                var plane=new byte[size*size*4];
                maps=new Texture2D[3];
                for(int i=0;i<3;i++){
                    System.Buffer.BlockCopy(bytes,i*plane.Length,plane,0,plane.Length);
                    var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,true){name=stock+i,anisoLevel=6};
                    tex.SetPixelData(plane,0);tex.Apply(true,true);maps[i]=tex;
                }
                surfaces.Add(stock,maps);
            }
            var m=new Material(City("Wall_metal")){name=name};
            m.SetTexture("_NormalMap",maps[0]);m.SetTexture("_MaskMap",maps[1]);m.SetTexture("_BaseColorMap",maps[2]);
            m.SetTextureScale("_BaseColorMap",Vector2.one*repeat);
            m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",(low+high)*.5f);
            m.SetFloat("_NormalScale",strength);m.SetFloat("_MetallicRemapMin",0);m.SetFloat("_MetallicRemapMax",metal);
            m.SetFloat("_SmoothnessRemapMin",low);m.SetFloat("_SmoothnessRemapMax",high);
            m.SetFloat("_AORemapMin",0);m.SetFloat("_AORemapMax",1);
            foreach(string k in new[]{"Albedo","Normal","Smoothness"})m.SetFloat("_Detail"+k+"Scale",0);
            return m;
        }
        public static void FinishLibrary()
        {
            void Apply(string path,string stock,float metal,float lo,float hi,float repeat,float scale){
                var old=Load(path);if(!old.HasProperty("_BaseColor"))return;
                cache[path]=Finish(old.name,stock,old.GetColor("_BaseColor"),metal,lo,hi,repeat,scale);
            }
            foreach(string k in new[]{"Frame","Metal","TrainBody","Fascia","Trim"})Apply("City/"+k,"Alloy",k=="Frame"?.72f:.42f,.32f,.86f,.65f,.56f);
            cache["City/Asphalt"]=Finish("Rainstone","Cloudburst",new Color(.245f,.259f,.269f),0,.52f,.992f,1f/22,.39f);
            cache["City/Wall_concrete"]=Finish("Board formed","Precast",new Color(.52f,.505f,.485f),0,.18f,.63f,1f/11,.61f);
            cache["City/Kerb"]=Finish("Edge","Precast",new Color(.43f,.41f,.39f),0,.26f,.78f,1f/6,.55f);
            Apply("City/Curtain","WetGlass",.21f,.65f,.99f,1,.78f);
            Apply("City/Cloth","Twill",0,.1f,.54f,2,1);
            foreach(var key in new[]{"PaintRed","PaintBlue","PaintGreen","PaintYellow","PaintWhite"})
                Apply("City/"+key,"Oxide",.07f,.24f,.67f,1.23f,.39f);
            Apply("City/ClothBlue","Twill",0,.1f,.54f,2,1);
            foreach(string key in new[]{"WinLit","WinLitWarm","WinLitCool"}){
                var m=new Material(City(key));m.SetColor("_EmissiveColor",m.GetColor("_EmissiveColor")*.39f);cache["City/"+key]=m;
            }
            Apply("cab3/Rubber","Hide",0,.21f,.51f,4,.8f);
            Apply("cab3/WheelDisc","Alloy",.73f,.33f,.87f,2,.45f);
            Apply("cab3/TrimBlack","Oxide",.32f,.25f,.78f,2,.4f);
        }
    }
}
