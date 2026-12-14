using UnityEngine;
using static UnityEngine.Mathf;
namespace NightShift
{
    public partial class MeshBuilder
    {
        public void Portrait(MeshBuilder eyes, Material skin, Material brow, Material lips, Material white,Material iris,int style)
        {
            // Mandible, cheeks, temples and cranial dome. Distances are in metres.
            float jaw=.051f+.0035f*(style%4), bridge=.021f+.002f*(style%3);
            float[] h={-.006f,.005f,.026f,.055f,.08f,.106f,.13f,.17f,.20f,.224f,.233f};
            float[] width={.009f,.04f,jaw,.077f,.086f,.086f,.09f,.089f,.078f,.046f,.001f};
            float[] front={.077f,.096f,.098f,.1f,.102f,.102f,.104f,.101f,.085f,.046f,0};
            float[] rear={.071f,.026f,-.026f,-.077f,-.099f,-.11f,-.115f,-.109f,-.094f,-.057f,0};
            float Profile(float[] values,float v){
                int i=0;while(i<h.Length-2&&h[i+1]<v)i++;
                float t=InverseLerp(h[i],h[i+1],v);
                int lo=Max(0,i-1),hi=Min(h.Length-1,i+2);
                float slope0=(values[i+1]-values[lo])/(h[i+1]-h[lo]);
                float slope1=(values[hi]-values[i])/(h[hi]-h[i]);
                return Lerp(values[i],values[i+1],t*t*(3-2*t))+
                    (h[i+1]-h[i])*t*(1-t)*((1-t)*slope0-t*slope1);
            }
            float Relief(float x,float v){
                x=Abs(x);
                float G(float a,float b,float r,float s){float u=(x-a)/r,w=(v-b)/s;return Exp(-u*u-w*w);}
                return .006f*G(.045f,.079f,.024f,.019f)-.008f*G(.035f,.106f,.021f,.012f)
                    +.007f*G(.034f,.125f,.027f,.009f)+.014f*G(0,.1f,.009f,.031f)
                    +bridge*G(0,.075f,.012f,.012f)+.009f*G(.012f,.068f,.006f,.006f)
                    +.006f*G(.006f,.046f,.015f,.004f)+.006f*G(0,.038f,.019f,.004f)
                    +.007f*G(0,.014f,.022f,.011f)-.003f*G(.024f,.041f,.006f,.007f);
            }
            Vector3 Point(float a,float v){
                float x=Cos(a)*Profile(width,v),t=Sin(a);
                float depth=Lerp(Profile(rear,v),Profile(front,v),.5f+.5f*t);
                if(t>0)depth+=t*Relief(x,v)+.045f*t*(1-t);
                return new(x,depth,-v);
            }
            Vector3 Surface(float x,float v,float d)=>Point(Acos(Clamp(x/Profile(width,v),-1,1)),v)+Vector3.up*d;
            const int cols=80, rows=54;
            int start=P.Count;
            for(int j=0;j<=rows;j++)for(int k=0;k<=cols;k++){
                float a=2*PI*k/cols-PI*.5f,v=j<=38?-.006f+j*.00375f:.1365f+(j-38)*.0965f/16;
                P.Add(Point(a,v));U.Add(new((float)k/cols,v*2));
                N.Add(Vector3.Cross((Point(a,v+.002f)-Point(a,v-.002f)).normalized,(Point(a+.02f,v)-Point(a-.02f,v)).normalized).normalized);
                if(k==0||j==0)continue;
                int i=start+(j-1)*(cols+1)+k-1;
                var part=Get(Abs(v-.044f)<.006f&&Abs(P[i].x)<.022f&&P[i].y>.084f?lips:skin);
                part.idx.AddRange(new[]{i,i+cols+1,i+1,i+1,i+cols+1,i+cols+2});
            }
            void Curve(Material mat,float radius,System.Func<float,Vector3> fn){
                var line=new Vector3[15];for(int i=0;i<15;i++)line[i]=fn(i/7f-1);Tube(mat,line,radius,6);
            }
            Curve(brow,.00085f,t=>Surface(.023f*t,.042f-.001f*t*t,.0008f));
            foreach(int s in new[]{-1,1}){
                float center=.034f*s;
                Curve(brow,.0021f,t=>Surface(center+s*.023f*t,.125f-.005f*t*t+.002f*t,.001f));
                for(int dir=-1;dir<=1;dir+=2)
                    Curve(dir>0?brow:skin,.0015f,t=>Surface(center+s*.016f*t,.106f+.0018f*t+dir*.0048f*(1-t*t),.0022f));
                var eye=Surface(center,.106f,.001f);
                eyes.Oval(white,center,eye.y,0,.014f,.0035f,.0046f,18);
                eyes.Oval(iris,center,eye.y+.0034f,0,.0047f,.0012f,.0045f,14);
                eyes.Oval(white,center+.0014f,eye.y+.0046f,.0015f,.0009f,.0005f,.0009f);
                Oval(brow,s*.009f,.115f,.067f,.0035f,.002f,.0016f);
                Curve(skin,.003f,t=>new Vector3(s*(.092f+.006f*Cos(t*PI)),.015f*Sin(t*PI),-.086f-.025f*Cos(t*PI)));
            }
        }
    }
}
