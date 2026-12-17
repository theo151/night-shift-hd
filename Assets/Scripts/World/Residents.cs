using UnityEngine;
using System.Collections.Generic;
namespace NightShift
{
    public partial class MeshBuilder
    {
        // Tailoring coordinates: height follows the local bone's negative Z axis.
        public void Fit(Material mat,float cx,float cy,int sides,params (float h,float w,float depth,float shift)[] rows)
        {
            var part=Get(mat);int first=P.Count;
            for(int j=0;j<rows.Length;j++)
            {
                var q=rows[j];var lo=rows[Mathf.Max(0,j-1)];var hi=rows[Mathf.Min(rows.Length-1,j+1)];
                for(int k=0;k<=sides;k++)
                {
                    float angle=2*Mathf.PI*k/sides,x=Mathf.Cos(angle),y=Mathf.Sin(angle);
                    float fold=(mat.name=="Denim"||mat.name=="Jacket")?Mathf.Min(.005f,q.w*.04f)*Mathf.Sin(7*angle+q.h*22)*Mathf.Cos(3*angle-q.h*31):0;
                    P.Add(new(cx+x*(q.w+fold),cy+q.shift+y*(q.depth+fold),-q.h));
                    var tangent=new Vector3(-q.w*y,q.depth*x,0);
                    var seam=new Vector3((hi.w-lo.w)*x,(hi.depth-lo.depth)*y+hi.shift-lo.shift,lo.h-hi.h);
                    N.Add(Vector3.Cross(seam.normalized,tangent.normalized).normalized);U.Add(new((float)k/sides,q.h));
                    if(j==0||k==sides)continue;
                    int a=first+(j-1)*(sides+1)+k,b=a+1;
                    part.idx.Add(a);part.idx.Add(a+1+sides);part.idx.Add(b);
                    part.idx.Add(b);part.idx.Add(a+1+sides);part.idx.Add(b+1+sides);
                }
            }
        }
        public void Oval(Material m,float x,float y,float h,float w,float d,float length,int segments=10)
        {
            Fit(m,x,y,segments,(h-length,.001f,.001f,0),(h-length*.72f,w*.69f,d*.69f,0),
                (h,w,d,0),(h+length*.72f,w*.69f,d*.69f,0),(h+length,.001f,.001f,0));
        }
    }

    public partial class Peds
    {
        readonly List<Material> wardrobe=new();
        readonly List<Mesh> clothing=new();
        void OnDestroy()
        {
            foreach(var m in wardrobe) if(m) Destroy(m);
            foreach(var m in clothing) if(m) Destroy(m);
        }
        void Tailor(GameObject puppet,string kind)
        {
            var joints=new Dictionary<string,Transform>();
            foreach(var t in puppet.GetComponentsInChildren<Transform>(true))joints[t.name]=t;
            bool carjacker = kind.StartsWith("jacker");
            int style=kind switch {"pedA"=>0,"pedB"=>1,"pedC"=>2,"pedD"=>3,"pedE"=>4,"pedF"=>5,
                "moss"=>6,"kiki"=>7,"android"=>8,"guard"=>9,"juno"=>10,"monk"=>11,"vip"=>12,"exec"=>13,"inspector"=>14,
                "jacker0"=>4,"jacker1"=>3,"jacker2"=>5,"jacker3"=>1,_=>15};
            Material Dye(string name,Color color,float gloss=.32f)
            {
                var m=Mats.Finish(name,name=="Skin"||name=="Lip"?"Hide":"Twill",color,0,.13f,gloss+.31f,2.5f,name=="Skin"?.43f:.86f);wardrobe.Add(m);return m;
            }
            var coat=Dye("Jacket",coats[(style*3+2)%coats.Length]);
            var cloth=Dye("Denim",style%3==0?new Color(.062f,.077f,.103f):new Color(.027f,.028f,.044f));
            var skin=Dye("Skin",(style%3) switch {0=>new Color(.5f,.24f,.133f),1=>new Color(.245f,.11f,.065f),_=>new Color(.69f,.4f,.28f)},.4f);
            var hair=Dye("Hair",style%4==2?new Color(.24f,.1f,.04f):style%4==3?new Color(.18f,.18f,.23f):new Color(.024f,.015f,.02f));
            var boot=Mats.City("Fascia");var visor=Mats.City("Curtain"); var trim=Mats.City("Frame");
            var tape=Mats.City(style%2==0?"PaintYellow":"PaintWhite");
            var badge=Mats.City(style%2==0?"Beacon":"Lantern");
            bool helmet=style==0||style==8||style==9,cap=style==1||style==6||style==14;
            float build=style%3==0?1.06f:style%3==1?.91f:1;
            var b=new MeshBuilder();
            var shadow=new Material(Mats.City("Steam"));
            wardrobe.Add(shadow);shadow.SetColor("_UnlitColor",new Color(.003f,.002f,.006f,.86f));
            b.Quad(shadow,new(-.54f,.014f,-.42f),new(.54f,.014f,-.42f),new(.54f,.014f,.6f),new(-.54f,.014f,.6f),Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
            var pool=b.Bake("Contact",puppet.transform,false);
            clothing.Add(pool.GetComponent<MeshFilter>().sharedMesh);b.Clear();
            void Sew(string name)
            {
                var obj=b.Bake(kind+"__"+name,joints[name]);
                clothing.Add(obj.GetComponent<MeshFilter>().sharedMesh);b.Clear();
            }
            Wardrobe(puppet,joints,style,coat,cloth,boot,tape);
            if(style!=2 && style!=5 && style!=7 && style!=12)b.Fit(cloth,0,0,32,(.198f,.15f,.123f,0),(.24f,.146f,.125f,0),(.263f,.138f,.115f,.006f),(.285f,.123f,.107f,0),(.29f,.067f,.065f,0));
            b.Box(tape,new(.047f,.126f,-.131f),new(.11f,.14f,-.117f));
            b.Box(badge,new(.05f,.141f,-.13f),new(.063f,.143f,-.123f));
            if(style%3==0 || style==1)
            {
                b.Fit(boot,0,-.15f,10,(-.136f,.06f,.065f,0),(-.108f,.139f,.08f,0),(.15f,.14f,.081f,0),(.21f,.104f,.063f,0),(.217f,.002f,.002f,0));
                b.Box(tape,new(-.093f,-.234f,-.09f),new(.093f,-.226f,-.072f));
                foreach(int side in new[]{-1,1}) b.Tube(cloth,new[]{new Vector3(side*.105f,-.18f,-.17f),new Vector3(side*.129f,0,-.259f),new Vector3(side*.128f,.133f,-.148f),new Vector3(side*.104f,.13f,.015f)},.018f,7);
            }
            if(style==2||style==5||style==7||style==12)
            {
                var scarf=style==2?Mats.City("Cloth"):tape;
                b.Fit(scarf,0,.01f,16,(.165f,.111f,.114f,.013f),(.19f,.153f,.123f,.014f),(.24f,.167f,.134f,0),(.283f,.122f,.105f,-.008f),(.285f,.057f,.067f,-.008f));
                b.Tube(scarf,new[]{new Vector3(.082f,.115f,-.21f),new Vector3(.056f,.144f,-.132f),new Vector3(.081f,.129f,.1f)},.028f,8);
            }
            Sew("chest");
            b.Oval(skin,0,0,.04f,.064f,.063f,.105f);
            Sew("neck");
            var eyes=new MeshBuilder();
            if(!helmet)b.Portrait(eyes,skin,hair,Dye("Lip",skin.GetColor("_BaseColor")*new Color(.86f,.51f,.54f)),Dye("Eyes",new Color(.53f,.49f,.44f),.55f),boot,style);
            if(helmet)
            {
                b.Fit(coat,0,0,20,(-.017f,.08f,.107f,0),(.018f,.112f,.13f,0),(.16f,.122f,.138f,0),(.218f,.1f,.112f,0),(.254f,.056f,.068f,0),(.261f,.002f,.002f,0));
                b.Oval(visor,0,.061f,.113f,.121f,.103f,.079f,20);
                b.Oval(badge,0,.164f,.117f,.068f,.003f,.003f);
                for(int s=-1;s<=1;s+=2)b.Oval(trim,s*.118f,0,.107f,.016f,.047f,.05f);
            }
            else
            {
                b.Fit(hair,0,0,32,(.074f,.037f,.029f,-.075f),(.102f,.082f,.056f,-.061f),(.152f,.096f,.077f,-.052f),(.19f,.093f,.09f,-.029f),(.226f,.068f,.071f,-.022f),(.248f,.001f,.001f,-.015f));
                b.Oval(hair,0,.005f,.195f,.099f,.107f,.057f,32);
                if(style%4==3 || style==7 || style==10){
                    for(int i=0;i<35;i++){
                        float a=Mathf.PI*(i/34f+.0f),x=.094f*Mathf.Cos(a),y=-.108f*Mathf.Sin(a);
                        var strand=new List<Vector3>();
                        for(int l=0;l<12;l++){
                            float t=l/11f;
                            strand.Add(new Vector3(x*(.74f+.32f*Mathf.Sin(2.1f*t))+.006f*Mathf.Sin(9*t+a),y*(.8f+.28f*Mathf.Sin(3*t))-.039f*t,-.224f+t*(.28f+.026f*Mathf.Sin(5*a))));
                        }
                        b.Tube(hair,strand,.013f,7);
                    }
                }
                // Side part with swept, tapered locks laid against the skull.
                for(int i=-20;i<=20;i++){
                    float u=i/20f,w=Mathf.Sqrt(1-u*u),wave=Mathf.Sin(1.7f*i);
                    var lockPath=new List<Vector3>();
                    for(int k=0;k<=16;k++){
                        float t=k/16f,a=-.48f+t*2.51f+.063f*wave;
                        float sweep=(1-u*u)*Mathf.Sin(t*Mathf.PI)*(style%2==0?-.021f:.021f);
                        lockPath.Add(new Vector3(.095f*u+sweep,.101f*w*Mathf.Cos(a)-.003f,-.185f-(.059f+.002f*wave)*w*Mathf.Sin(a)+.021f*u*u));
                    }
                    b.Tube(hair,lockPath,.005f,6);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    b.Oval(skin,s*.087f,0,.081f,.015f,.021f,.031f);
                    if(style%4==2||style==14){
                        b.Oval(visor,s*.038f,.105f,.108f,.035f,.01f,.021f,28);
                        var rim=new List<Vector3>();
                        for(int j=0;j<=32;j++){float a=j*Mathf.PI/16;rim.Add(new Vector3(s*.038f+.035f*Mathf.Cos(a),.106f,-.108f+.021f*Mathf.Sin(a)));}
                        b.Tube(trim,rim,.0021f,7);
                        b.Tube(trim,new[]{new Vector3(0,.114f,-.113f),new Vector3(s*.008f,.109f,-.112f)},.002f,6);
                        b.Tube(trim,new[]{new Vector3(.071f*s,.106f,-.115f),new Vector3(s*.09f,.061f,-.113f),new Vector3(.092f*s,-.01f,-.103f)},.0024f,7);
                    }
                    if(style%2!=0)b.Oval(trim,s*.094f,.007f,.055f,.006f,.007f,.014f);
                }
                if(cap)
                {
                    b.Oval(coat,0,0,.195f,.112f,.123f,.074f,16);
                    b.Oval(boot,0,.096f,.161f,.112f,.081f,.012f,16);
                }
                else if(style%3==2)b.Oval(hair,0,-.118f,.203f,.067f,.06f,.066f);
            }
            if (carjacker)
            {
                b.Box(boot,new(-.092f,.099f,-.131f),new(.092f,.127f,-.098f));
                b.Box(Mats.City("SigRed"),new(-.081f,.128f,-.123f),new(.081f,.133f,-.108f));
            }
            Sew("head");
            if(!helmet){
                var glance=eyes.Bake("Lids",joints["head"],false);
                glance.transform.localPosition=new Vector3(0,0,-.106f);
                clothing.Add(glance.GetComponent<MeshFilter>().sharedMesh);
            }
            foreach(string side in new[]{".L",".R"})
            {
                var glove=helmet?boot:skin;
                b.Oval(glove,0,0,.037f,.038f,.029f,.063f);
                b.Oval(glove,.026f,.019f,.051f,.019f,.018f,.039f);
                for(int finger=0;finger<4;finger++) b.Oval(glove,(finger-1.5f)*.016f,.007f,.098f,.009f,.014f,.036f);
                Sew("hand"+side);
                b.Oval(boot,0,-.004f,.052f,.066f,.064f,.143f);
                for(int lace=0;lace<4;lace++){
                    float z=.008f+lace*.017f;
                    b.Tube(cloth,new[]{new Vector3(-.035f,-.056f,-z),new Vector3(0,-.071f,-z-.008f),new Vector3(.035f,-.056f,-z-.004f)},.0028f,6);
                }
                b.Oval(trim,0,.057f,.054f,.069f,.025f,.146f);
                var shoe=b.Bake(kind+"__Boot",joints["foot"+side]);
                shoe.transform.localRotation=Quaternion.Euler(26.565f,0,0);
                shoe.transform.localPosition=new Vector3(0,.015f,.004f);
                clothing.Add(shoe.GetComponent<MeshFilter>().sharedMesh);b.Clear();
            }
        }
    }
}
