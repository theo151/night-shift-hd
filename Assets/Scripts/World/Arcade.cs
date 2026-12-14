using UnityEngine;
using System.Collections.Generic;
namespace NightShift{
 public partial class City{
    static readonly Material[] transoms=new Material[5];
    // Leaded glass, with a distinct construction and palette per frontage.
    Material Glasswork(int motif){
        if(transoms[motif])return transoms[motif];
        var ground=new[]{0x102535,0x301629,0x123733,0x191c44,0x351e1b};
        var enamel=new[]{0x289596,0xd45551,0x70a977,0x5968b0,0xc37947};
        var glow=new[]{0xffbc69,0xffc497,0xf1db92,0x8cdad7,0xffdc91};
        Color C(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        var map=new Texture2D(512,512,TextureFormat.RGBA32,true);
        var px=new Color32[512*512];
        var rng=new System.Random(156+motif);
        for(int j=0;j<512;j++)for(int i=0;i<512;i++){
            float x=Mathf.Abs(i-255.5f)/256,y=j/512f;
            float h=(y-.38f)*1.43f;
            float r=Mathf.Sqrt(x*x+h*h),angle=Mathf.Atan2(x,h);
            float ray=Mathf.Repeat(angle*(6+motif)/Mathf.PI,1);
            float ripple=Mathf.Repeat((y+.055f*Mathf.Cos(7*x+motif+y*9))*11,1);
            float ring=Mathf.Repeat(r*7,1);
            Color c=C(ground[motif]);
            if(y<.38f)c=Color.Lerp(c,C(enamel[motif]),ripple*.65f);
            else if(r<.77f)c=Color.Lerp(c,C(enamel[motif]),(.9f-r)*(.75f+.25f*Mathf.Cos(angle*36)));
            if(r<.315f && y>.38f)c=C(glow[motif])*(.66f+.34f*h/.315f);
            if(y<.38f && ripple<.072f || y>.38f && r>.34f && ray<.046f || r>.32f && r<.357f || r>.74f&&ring<.065f)c=C(glow[motif])*.8f;
            if(y>.38f && ray>.966f && r>.31f || y<.38f && ripple>.94f)c=C(ground[motif])*.4f;
            if(x>.955f || y>.97f||y<.022f)c=C(enamel[motif]);
            if(x>.971f || y>.985f||y<.012f)c=C(ground[motif]);
            c*=.92f+.12f*(float)rng.NextDouble();c.a=1;px[j*512+i]=c;
        }
        map.SetPixels32(px);map.wrapMode=TextureWrapMode.Clamp;map.anisoLevel=8;map.Apply(true,true);
        var mat=transoms[motif]=new Material(M("Sign"));
        mat.SetTexture("_BaseColorMap",map);mat.SetTexture("_EmissiveColorMap",map);mat.SetColor("_EmissiveColor",Color.white*6);
        return mat;
    }
    void Arcade(MeshBuilder b,Vector3 p,Vector3 x,Vector3 z,int code,bool entry,bool upper){
        var trim=M("Frame");var bronze=M("Metal");var dark=M("Fascia");var wood=M("Wood");
        var light=code%2==0?M("LanternW"):M("LampCool");
        Vector3 A(float u,float y,float d)=>p+x*u+Vector3.up*y+z*d;
        void Rail(Material m,float a,float y,float d,float w,float h,float depth){
            var v=A(a,y,d);var e=(Abs(x)*w+Vector3.up*h+Abs(z)*depth)*.5f;
            b.Box(m,v-e,v+e);
        }
        if(entry){
            Rail(dark,0,.33f,-.79f,3.5f,.12f,1.72f);
            Rail(wood,0,3.29f,-.76f,3.5f,.15f,1.68f);
            Rail(light,0,3.202f,-.75f,2.6f,.02f,.08f);
            Rail(M("Curtain"),0,1.81f,-1.48f,3.56f,2.92f,.12f);
            Rail(trim,0,2.85f,-1.34f,3.57f,.068f,.12f);
            Rail(trim,0,1.62f,-1.342f,.043f,2.46f,.11f);
            foreach(int s in new[]{1,-1}){
                Rail(wood,1.66f*s,1.83f,-.72f,.19f,2.94f,1.62f);
                Rail(trim,s*1.01f,1.61f,-1.31f,.08f,2.51f,.13f);
                Rail(trim,s*.17f,1.57f,-1.19f,.044f,.91f,.06f);
                Rail(bronze,s*.51f,.55f,-1.35f,.96f,.32f,.09f);
                for(int k=0;k<4;k++)Rail(wood,s*(1.1f+k*.12f),1.6f,-1.33f,.046f,2.42f,.11f);
            }
            SpillLight(A(0,2.88f,-.42f),new Color(1,.59f,.26f),5,435);
        }
        if(!upper)return;
        Rail(dark,0,5.36f,.08f,3.76f,.42f,.19f);
        Rail(trim,0,5.6f,.143f,3.78f,.066f,.27f);
        if(code%3==0){
            var m=Glasswork(code%5);
            b.Quad(m,A(1.68f,5.65f,.1f),A(-1.68f,5.65f,.1f),A(-1.68f,9.81f,.1f),A(1.68f,9.81f,.1f),Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
        }else{
            for(int i=-1;i<=1;i++)Rail(bronze,i*.84f,7.62f,.072f,.046f,4.05f,.084f);
            for(int i=0;i<3;i++)Rail(trim,0,6.14f+i*1.22f,.105f,3.37f,.048f,.07f);
        }
        for(int k=0;k<2;k++){
            float r=1.69f+k*.12f;
            var path=new List<Vector3>{A(-r,5.58f,.21f)};
            for(int j=0;j<=24;j++){
                float a=Mathf.PI*j/24;
                path.Add(A(-r*Mathf.Cos(a),8.05f+r*Mathf.Sin(a),.21f));
            }
            path.Add(A(r,5.58f,.21f));
            b.Tube(k==0&&code%3==0?light:trim,path,k==0?.023f:.067f,6);
        }
        Rail(trim,0,9.82f,.217f,.204f,.45f,.22f);
    }
 }
}
