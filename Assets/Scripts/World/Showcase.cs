using UnityEngine;
namespace NightShift
{
    public partial class City
    {
        // Shallow display cases against the existing recessed glass. Leave room at each end for pilasters.
        void Showcase(MeshBuilder b,Vector3 p,Quaternion rot,int brand)
        {
            int id=brand switch {4 or 5 or 16 or 24=>0,7 or 9 or 25 or 27=>2,0 or 2 or 6 or 10 or 11 or 17 or 18 or 23=>1,_=>3};
            var x=rot*Vector3.right;var z=rot*Vector3.forward;
            Vector3 At(float u,float y,float v)=>p+x*u+Vector3.up*y+z*v;
            void Part(Material m,float u,float y,float v,float w,float h,float d){
                var c=At(u,y,v);var e=(Abs(x)*w+Vector3.up*h+Abs(z)*d)*.5f;
                b.Box(m,c-e,c+e);
            }
            var frame=M("Frame");var dark=M("Fascia");var light=M(id%3==0?"LampCool":"LanternW");
            var liner=M(id%3==0?"Metal":"Wood");
            Part(liner,0,.56f,.13f,3.23f,.34f,.38f);
            Part(frame,0,.747f,.14f,3.26f,.039f,.41f);
            Part(dark,0,3.17f,.14f,3.28f,.25f,.41f);
            Part(light,0,3.038f,.237f,2.89f,.019f,.037f);
            for(int k=-1;k<=1;k+=2)Part(frame,1.59f*k,1.89f,.146f,.067f,2.31f,.406f);
            if(id==3){
                // Service desk with terminal, slatted security screen and lighted opening.
                Part(liner,0,.988f,.13f,3.11f,.437f,.29f);
                Part(frame,0,1.227f,.161f,3.14f,.056f,.362f);
                Part(dark,.81f,1.338f,.144f,.079f,.166f,.088f);
                Part(frame,.81f,1.58f,.151f,.578f,.369f,.069f);
                Part(M("Curtain"),.81f,1.58f,.193f,.547f,.335f,.026f);
                Part(light,.819f,1.434f,.211f,.446f,.009f,.01f);
                for(int k=0;k<8;k++)Part(liner,-1.45f+k*.119f,2.159f,.094f,.05f,1.778f,.083f);
                Part(dark,.45f,2.59f,.087f,2.12f,.036f,.07f);
                Part(light,.45f,2.563f,.105f,1.737f,.024f,.033f);
            }else if(id==0){
                // Three suspended headphone sets on individual cradles.
                for(int j=-1;j<=1;j++){
                    float u=.91f*j;
                    Part(frame,u,2.67f,.107f,.021f,.746f,.026f);
                    Part(dark,u,2.28f,.107f,.13f,.087f,.144f);
                    var band=new Vector3[19];
                    for(int k=0;k<=18;k++){
                        float a=k*Mathf.PI/18;
                        band[k]=At(u+.228f*Mathf.Cos(a),2.024f+.274f*Mathf.Sin(a),.108f);
                    }
                    b.Tube(frame,band,.029f,8);
                    for(int s=-1;s<=1;s+=2){
                        Part(dark,u+.211f*s,1.96f,.108f,.119f,.268f,.206f);
                        Part(light,u+.211f*s,1.96f,.215f,.057f,.011f,.012f);
                    }
                    Part(liner,u,.94f,.123f,.62f,.34f,.269f);
                    Part(frame,u,1.182f,.102f,.39f,.14f,.173f);
                    Part(light,u,1.192f,.193f,.198f,.019f,.011f);
                }
            }else if(id%3==1){
                // Pharmacy display with staggered canisters, caps and printed bands.
                for(int j=0;j<2;j++){
                    float y=.79f+j*.94f;
                    if(j==1)Part(frame,0,y-.04f,.128f,3.13f,.049f,.315f);
                    for(int k=-3;k<=3;k++){
                        float u=k*.423f,h=.22f+.071f*((k+id+9+j)%4);
                        var enamel=M((k+j)%2==0?"PaintWhite":"PaintGreen");
                        Cyl(b,enamel,At(u,y,.112f),.099f,h,14);
                        Cyl(b,dark,At(u,y+h,.112f),.101f,.039f,14);
                        Part(frame,u,y+h*.46f,.211f,.103f,.043f,.012f);
                    }
                }
            }else{
                // Tailored coats on an overhead rail.
                b.Tube(frame,new[]{At(-1.57f,2.69f,.14f),At(1.57f,2.69f,.14f)},.023f,8);
                for(int j=-1;j<=1;j++){
                    float u=j*.915f;
                    var fabric=M(j==0?"Cloth":"ClothBlue");
                    b.Tube(frame,new[]{At(u,2.7f,.14f),At(u,2.5f,.14f)},.012f,6);
                    Part(fabric,u,1.909f,.129f,.491f,1.164f,.156f);
                    for(int k=-1;k<=1;k+=2){
                        b.Tube(fabric,new[]{At(u+.093f*k,2.412f,.137f),At(u+.266f*k,2.351f,.14f),At(u+.359f*k,1.718f,.156f)},.084f,8);
                        b.Tube(dark,new[]{At(u+.096f*k,2.49f,.218f),At(u,2.218f,.218f)},.022f,6);
                    }
                    Part(frame,u,1.775f,.213f,.016f,.87f,.016f);
                }
            }
            SpillLight(At(0,2.82f,.82f),id%3==0?new Color(.29f,.76f,1):new Color(1,.62f,.32f),5,310);
        }
    }
}
