using System.IO;
using UnityEngine;
namespace NightShift
{
    public partial class City
    {
        static readonly Material[] campaign=new Material[6];
        static readonly Mesh[] screens=new Mesh[6];
        static int lastFrame=-1;
        static readonly Vector2[] corners=new Vector2[4];
        public Vector3 spotView,spotNormal;
        void Display(Vector3 q,Vector3 n,Vector3 x,int id)
        {
            if(!campaign[id]){
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
                tex.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Campaign"+id+".png")),true);
                tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=6;tex.wrapMode=TextureWrapMode.Clamp;
                var m=campaign[id]=new Material(M("Sign"));
                m.SetTexture("_BaseColorMap",tex);m.SetTexture("_EmissiveColorMap",tex);
                m.SetColor("_EmissiveColor",Color.white*10);
                var mesh=screens[id]=new Mesh{name="Motion display "+id};
                mesh.vertices=new Vector3[]{new(5,-2.5f,0),new(-5,-2.5f,0),new(-5,2.5f,0),new(5,2.5f,0)};
                mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();
                SetFrame(id,0);mesh.RecalculateTangents();
            }
            Vector3 mid=q+n*.475f+Vector3.up*7.67f;
            if(!Claim(mid,Abs(x)*10.4f+Abs(n)*.93f+Vector3.up*5.24f))return;
            Vector3 ext=Abs(x)*5.13f+Vector3.up*2.61f+Abs(n)*.41f;
            frames.Box(M("Metal"),mid-ext,mid+ext);
            var go=new GameObject("Motion billboard");
            go.transform.SetParent(root,false);go.transform.SetPositionAndRotation(mid+n*.432f,Quaternion.LookRotation(n));
            go.AddComponent<MeshFilter>().sharedMesh=screens[id];
            var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=campaign[id];
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(spotNormal==Vector3.zero || (mid-new Vector3(78,8,90)).sqrMagnitude<(spotView-new Vector3(78,8,90)).sqrMagnitude){spotView=mid;spotNormal=n;}
            SpillLight(mid+n*2-Vector3.up*3.3f,id%2==0?new Color(1,.38f,.19f):new Color(.17f,.78f,.95f),13,2400);
        }
        static void SetFrame(int i,int frame){
            float u=frame%4*.25f,v=(5-frame/4)/6f;
            corners[0]=new(u+.002f,v+.003f);corners[1]=new(u+.248f,v+.003f);
            corners[2]=new(u+.248f,v+.1636f);corners[3]=new(u+.002f,v+.1636f);
            screens[i].uv=corners;
        }
        static void Campaigns(){
            int f=Mathf.FloorToInt(Time.time*9);
            if(f==lastFrame)return;
            lastFrame=f;
            for(int i=0;i<6;i++)if(screens[i])SetFrame(i,(f+i*7)%24);
        }
    }
}
