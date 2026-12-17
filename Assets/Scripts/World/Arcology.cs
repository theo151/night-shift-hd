using UnityEngine;
using System.IO;
using System.Collections.Generic;
namespace NightShift
{
    public partial class City
    {
        Material retail;
        [System.Serializable] public class ShopShape { public string name, mount; public float width, aspect, bladeH, bladeAspect; public float[] uv, blade; }
        [System.Serializable] public class ShopTable { public ShopShape[] shops; }
        ShopTable shopTable;
        ShopShape Shape(int id) => shopTable != null && shopTable.shops != null && id >= 0 && id < shopTable.shops.Length ? shopTable.shops[id] : null;
        Texture2D atlas;
        readonly Dictionary<Vector2Int,List<(Vector3 p,float r)>> furniture=new();
        readonly List<Bounds> shopBounds=new();
        readonly Dictionary<int,List<Vector3>> brands=new();
        readonly List<(Vector3 location,int id)> stores=new();
        public bool SidewalkFree(Vector3 p,float radius)=>Reserve(p,radius);
        public Vector3 ClearLane(Vector3 p,Vector3 forward)
        {
            int x=Mathf.FloorToInt(p.x/6),z=Mathf.FloorToInt(p.z/6);
            Vector3 side=Vector3.Cross(Vector3.up,forward);
            float d=.24f;
            for(int i=x-1;i<=x+1;i++)for(int j=z-1;j<=z+1;j++)
            {
                if(!furniture.TryGetValue(new(i,j),out var items)) continue;
                foreach(var item in items)
                {
                    var offset=p-item.p;
                    float t=Vector3.Dot(offset,forward);
                    if(Mathf.Abs(t)>2.4f)continue;
                    float lateral=Vector3.Dot(offset,side);
                    if(Mathf.Abs(lateral)>.95f+item.r*.32f)continue;
                    float blend=1-Mathf.SmoothStep(0,1,Mathf.Abs(t)/2.4f);
                    d=Mathf.Lerp(d,Mathf.Sign(lateral)*.53f,blend);
                }
            }
            return p+side*d*Mathf.Clamp01(Mathf.Min(Mathf.Repeat(p.x,P),Mathf.Repeat(p.z,P))/3);
        }
        public Vector3 Errand(Vector3 a,Vector3 b,string kind,int visit,float time)
        {
            float best=-1;
            var target=Vector3.Lerp(a,b,.27f+Mathf.Repeat(visit*.173f,.47f));
            var forward=(b-a).normalized;
            foreach(var shop in stores)
            {
                float distance=Vector3.Dot(shop.location-a,forward);
                if(distance<6||distance>Vector3.Distance(a,b)-6)continue;
                if((shop.location-(a+forward*distance)).sqrMagnitude>9) continue;
                int preferred=kind switch { "pedA"=>12,"pedB"=>time<.5f?10:15,"pedC"=>5,
                    "pedD"=>time<.7f?2:19,"pedE"=>24,_=>18 };
                float score=shop.id==preferred?2:Mathf.Repeat(shop.id*.618f+visit*.41f,1);
                if(score>best){target=shop.location;best=score;}
            }
            return target;
        }
        bool Reserve(Vector3 p,float radius)
        {
            if(InDepotDrive(p,radius)) return false;   // the depot driveway stays clear
            int x=Mathf.FloorToInt(p.x/6),z=Mathf.FloorToInt(p.z/6);
            for(int i=x-1;i<=x+1;i++) for(int j=z-1;j<=z+1;j++)
                if(furniture.TryGetValue(new(i,j),out var list))
                    foreach(var other in list)
                        if((other.p-p).sqrMagnitude<(radius+other.r)*(radius+other.r)) return false;
            var key=new Vector2Int(x,z);
            if(!furniture.TryGetValue(key,out var bucket)) furniture[key]=bucket=new();
            bucket.Add((p,radius));return true;
        }
        void LoadRetail()
        {
            atlas=new Texture2D(2,2,TextureFormat.RGBA32,true);
            atlas.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Shops.png")));
            atlas.filterMode=FilterMode.Trilinear;atlas.wrapMode=TextureWrapMode.Clamp;atlas.anisoLevel=8;
            retail=new Material(M("Sign"));
            var jp=Path.Combine(Application.streamingAssetsPath,"Shops.json");
            if(File.Exists(jp)) shopTable=JsonUtility.FromJson<ShopTable>(File.ReadAllText(jp));
            retail.SetTexture("_BaseColorMap",atlas);retail.SetTexture("_EmissiveColorMap",atlas);
            retail.SetColor("_EmissiveColor",Color.white*19f);
            // separate emission map: only tubes, lit faces and lamp-washed boards glow; painted signs stay paint
            var ep=Path.Combine(Application.streamingAssetsPath,"Shops_E.png");
            if(File.Exists(ep)){var em=new Texture2D(2,2,TextureFormat.RGBA32,true);em.LoadImage(File.ReadAllBytes(ep));em.filterMode=FilterMode.Trilinear;em.wrapMode=TextureWrapMode.Clamp;em.anisoLevel=8;
                retail.SetTexture("_EmissiveColorMap",em);retail.SetColor("_EmissiveColor",Color.white*42f);retail.SetFloat("_Smoothness",.42f);}
        }
        bool Claim(Vector3 c,Vector3 size)
        {
            var b=new Bounds(c,size);
            foreach(var other in shopBounds) if(other.Intersects(b)) return false;
            shopBounds.Add(b);return true;
        }
        void ShopSign(Vector3 p,Quaternion rot,bool tall=false,MeshBuilder display=null)
        {
            var n=rot*Vector3.forward;var x=rot*Vector3.right;var y=Vector3.up;
            int key=Mathf.Abs(Mathf.RoundToInt(17*p.x+37*p.z+3*rot.eulerAngles.y));
            int id=((key*7919)^(key>>4))&31;
            float best=-1;int chosen=id;
            for(int j=0;j<32;j++,id=(id+7)&31){
                float nearest=85*85;
                if(brands.TryGetValue(id,out var seen))foreach(var loc in seen)nearest=Mathf.Min(nearest,(p-loc).sqrMagnitude);
                if(nearest>best){chosen=id;best=nearest;}
                if(nearest>=85*85)break;
            }
            id=chosen;
            // every business mounts its sign its own way, at its own size
            var sh=Shape(id); string mount=tall||sh==null?"board":sh.mount;
            float hw=sh!=null?sh.width*.5f:1.51f, hh=sh!=null?hw/sh.aspect:.3775f;
            Vector3 center; Vector3 claim;
            switch(mount)
            {
                case "projecting": center=p+x*1.35f+n*(hw+.5f)+y*(4.25f+hh); claim=Abs(n)*(hw*2+.6f)+y*(hh*2+.4f)+Abs(x)*.5f; break;
                case "plaque": center=p+x*1.25f+n*.34f+y*2.35f; claim=Abs(x)*(hw*2+.2f)+y*(hh*2+.2f)+Abs(n)*.3f; break;
                case "raised": center=p+n*.85f+y*(4.7f+hh); claim=Abs(x)*(hw*2+.3f)+y*(hh*2+1.2f)+Abs(n)*.6f; break;
                case "letters": center=p+n*.34f+y*(3.5f+hh); claim=Abs(x)*(hw*2+.2f)+y*(hh*2+.2f)+Abs(n)*.4f; break;
                default: center=p+n*.396f+y*(3.49f+hh); claim=Abs(x)*(hw*2+.46f)+y*(hh*2+.25f)+Abs(n)*.64f; break;
            }
            if(!Claim(center,claim)) return;
            if(!brands.ContainsKey(id))brands[id]=new();brands[id].Add(p); stores.Add((p,id));
            if(display!=null)Showcase(display,p,rot,id);
            void Print(Vector3 c,Vector3 right,bool blade,float scale=1)
            {
                float u0,v0,u1,v1,qw,qh;
                if(sh!=null)
                {
                    var q=blade?sh.blade:sh.uv; u0=q[0];v0=q[1];u1=q[2];v1=q[3];
                    if(blade){qh=scale!=1?1.44f*scale:sh.bladeH*.5f;qw=qh*sh.bladeAspect;} else {qw=sh.width*.5f*scale;qh=qw/sh.aspect;}
                }
                else
                {
                    u0=blade?(id%16)/16f:(id%4)/4f;v0=blade? .5f-(id/16+1)*.25f:1-(id/4+1)/16f;
                    u1=u0+(blade?1/16f:.25f);v1=v0+(blade?.25f:1/16f);
                    qw=scale*(blade?.36f:1.51f);qh=scale*(blade?1.44f:.3775f);
                }
                float pad=2/4096f;
                var a=right*qw;var b=y*qh;
                signs.Quad(retail,c-a-b,c+a-b,c+a+b,c-a+b,new(u0+pad,v0+pad),new(u1-pad,v0+pad),new(u1-pad,v1-pad),new(u0+pad,v1-pad));
            }
            void Case(Vector3 c,float width,float height,float depth)
            {
                var e=Abs(x)*width+Abs(n)*depth+y*height;
                frames.Box(M("Fascia"),c-e,c+e);
            }
            switch(mount)
            {
                case "projecting":
                    // a double-sided box on a bracket arm, sticking out over the pavement
                    Case(center,.06f,hh+.05f,hw+.05f);
                    Case(p+x*1.35f+n*((hw+.5f)*.5f)+y*(4.25f+hh*2+.12f),.035f,.035f,(hw+.5f)*.5f);
                    Case(p+x*1.35f+n*.12f+y*(4.25f+hh),.06f,hh+.25f,.08f);
                    Print(center+x*.065f,n,false); Print(center-x*.065f,-n,false);
                    break;
                case "letters":
                    // letters fixed straight to the wall: only a slim raceway behind them
                    Case(center-n*.12f,hw*.85f,.045f,.05f);
                    Print(center,-x,false);
                    break;
                case "raised":
                    // standing on a steel frame above the shopfront
                    Case(center-n*.14f,hw+.06f,hh+.06f,.11f);
                    float postTop=center.y-hh-p.y, postH=(postTop-4.05f)*.5f;
                    if(postH>.05f) foreach(int s in new[]{-1,1}) Case(p+n*.71f+x*(hw*.72f*s)+y*(4.05f+postH),.05f,postH,.05f);
                    Print(center,-x,false);
                    break;
                case "plaque":
                    Case(center-n*.05f,hw+.03f,hh+.03f,.04f);
                    Print(center,-x,false);
                    break;
                default:
                    Case(center-n*.192f,hw+.056f,hh+.04f,.188f);
                    Print(center,-x,false);
                    break;
            }
            float station=Mathf.Repeat(Mathf.Abs(x.x)>.5f?p.x:p.z,P);
            if(tall){
                var crown=p+n*.58f+y*10.54f;
                if(!Claim(crown,Abs(x)*3.2f+y*11.68f+Abs(n)*1.1f))return;
                Case(crown,1.49f,5.82f,.25f);
                Print(crown+n*.26f,-x,true,3.82f);
                foreach(int s in new[]{-1,1}){
                    var rail=crown+x*(1.46f*s);
                    Case(rail,.081f,5.86f,.32f);
                    frames.Tube(M(key%2==0?"Beacon":"Lantern"),new[]{rail+n*.34f-y*5.61f,rail+n*.34f+y*5.61f},.028f,8);
                    for(int i=-2;i<=2;i++)Case(rail+y*(i*2.65f)-n*.28f,.12f,.126f,.32f);
                }
                SpillLight(crown+n*1.6f,key%2==0?new Color(.08f,.72f,1):new Color(1,.18f,.07f),13,2350);
                return;
            }
            if(key%3!=0||NearLamp(station,0,0)||station<13||station>P-13)return;
            var blade=p+n*1.98f+y*5.99f;
            if(!Claim(blade,Abs(x)*10.5f+Abs(n)*1.35f+y*3.56f))return;
            float bhh=sh!=null?sh.bladeH*.5f:1.44f, bhw=sh!=null?bhh*sh.bladeAspect:.36f;
            Case(blade,.078f,bhh+.05f,bhw+.04f);
            foreach(int s in new[]{1,-1})
            {
                Print(blade+x*(s*.083f),n*s,true);
                Case(blade+y*((bhh-.2f)*s)-n*(bhw+.82f),.041f,.045f,.84f);
            }
            SpillLight(blade+Vector3.down*.4f,new Color(.94f,.54f,.34f),8,800);
        }

        // Each outer parcel is a full city block with a retail podium and a pair of offset towers.
        void Arcology(int i,int j)
        {
            var b=new MeshBuilder();
            var center=new Vector3((i+.5f)*P,0,(j+.5f)*P);
            int hash=(i*191+j*71+i*j*13);
            var trim=M("Frame");var glass=M("Curtain");var wall=M(hash%2==0?"Wall_metal":"Wall_concrete");
            var volumes=new List<Bounds>();
            float podium=10.8f;
            b.Box(wall,center-new Vector3(27.6f,0,27.6f),center+new Vector3(27.6f,4.28f,27.6f));
            b.Box(wall,center+new Vector3(-29.6f,4.28f,-29.6f),center+new Vector3(29.6f,podium,29.6f));
            volumes.Add(new Bounds(center+Vector3.up*podium*.5f,new Vector3(60,podium,60)));
            for(int side=0;side<4;side++)
            {
                var rot=Quaternion.Euler(0,side*90,0);var n=rot*Vector3.forward;var x=rot*Vector3.right;
                var face=center+n*30;
                bool media=(i*5+j*7+side)%3==1 || (i==0&&j==1&&side==1);
                if(media)Display(face,n,x,(i*3+j*5+side*2+i*j)%6);
                for(int k=-7;k<=7;k++)
                {
                    var q=face+x*(4*k);
                    Box(b,trim,q-x*2-n*.45f,q-x*1.73f+Vector3.up*podium);
                    void Pane(float h,float top,Material m,int tile)
                    {
                        var c=q+n*.018f+Vector3.up*h;var a=-x*1.7f;var y=Vector3.up*(top-h);
                        b.Quad(m,c-a,c+a,c+a+y,c-a+y,Atlas(tile,Vector2.zero),Atlas(tile,Vector2.right),Atlas(tile,Vector2.one),Atlas(tile,Vector2.up));
                    }
                    void Block(Material material,float u,float v,float depth,float w,float h,float length)
                    {
                        var mid=q+x*u+Vector3.up*v+n*depth;
                        var extent=Abs(x)*(w*.5f)+Vector3.up*(h*.5f)+Abs(n)*(length*.5f);
                        b.Box(material,mid-extent,mid+extent);
                    }
                    Block(trim,0,3.86f,-.2f,4,.85f,.48f);
                    Block(trim,0,.27f,-.25f,4,.19f,.51f);
                    bool displayWindow=(k+side)%3==0 && Mathf.Abs(k)<7 && k%3!=0;
                    bool entry=!displayWindow && Mathf.Abs(k)<7 && k%3!=0;
                    Arcade(b,q,x,n,hash+side*7+k+14,entry,(!media||Mathf.Abs(k)>1)&&Mathf.Abs(k)!=4);
                    if(entry){}
                    else if(Mathf.Abs(k)==7||k%3!=0)
                    {
                        Block(wall,0,1.93f,-.32f,4,3.06f,.51f);
                        Pane(.39f,3.38f,glass,8+(hash+k+8)%8);
                        if(!displayWindow)Block(trim,0,1.9f,.046f,.058f,3.07f,.07f);
                    }
                    else
                    {
                        var wood=M("Wood");
                        Block(wood,0,.24f,-1.16f,4,.12f,2.35f);
                        Block(wood,0,3.4f,-1.2f,4,.13f,2.4f);
                        Block(M("Fascia"),-1.94f,1.87f,-1.17f,.12f,3.2f,2.35f);
                        Block(M("Fascia"),1.94f,1.87f,-1.17f,.12f,3.2f,2.35f);
                        Block(M("LanternW"),0,3.29f,-1.2f,2.85f,.044f,.08f);
                        Block(wood,0,.73f,-.78f,3.58f,.91f,.52f);
                        Block(trim,0,1.207f,-.78f,3.7f,.083f,.67f);
                        for(int tier=0;tier<3;tier++)
                        {
                            float y=1.29f+tier*.52f;
                            Block(wood,0,y,-2.16f,3.62f,.061f,.38f);
                            for(int item=0;item<7;item++)
                            {
                                int code=(item*17+tier*11+hash+side)%5;
                                float h=.18f+.045f*code;
                                var m=code switch {0=>M("PaintGreen"),1=>M("PaintYellow"),2=>M("PaintRed"),3=>M("PaintWhite"),_=>M("PaintBlue")};
                                float u=-1.43f+item*.47f;
                                var foot=q+x*u+Vector3.up*(y+.03f)-n*2.14f;
                                Cyl(b,m,foot,.093f,h*.77f,10);
                                Cyl(b,trim,foot+Vector3.up*(h*.77f),.048f,h*.23f,8);
                            }
                        }
                        Block(wood,1.14f,1.31f,-.72f,.45f,.125f,.39f);
                        Block(glass,1.14f,1.57f,-.73f,.47f,.38f,.08f);
                        Block(M("Fascia"),0,1.86f,-.063f,.066f,3.16f,.08f);
                        Block(trim,0,2.88f,-.063f,3.82f,.064f,.08f);
                        if(k==0) SpillLight(q+Vector3.up*2.58f-n*.81f,new Color(1,.55f,.29f),6,840);
                    }
                    if(!media||Mathf.Abs(k)>1)Pane(5.14f,9.72f,k%3==0?M("WinDim"):glass,(hash+k+16)%8);
                    if((k+side)%3==0)ShopSign(q,rot,false,displayWindow?b:null);
                    if(k==4||k==-4){
                        int code=(hash+side*5+k+64)&31;
                        float u=(code%16)/16f,v=.5f-(code/16+1)*.25f;
                        var psh=Shape(code&31); float pu0=u+.001f,pv0=v+.001f,pu1=u+.0615f,pv1=v+.249f,paw=.89f;
                        if(psh!=null){pu0=psh.blade[0];pv0=psh.blade[1];pu1=psh.blade[2];pv1=psh.blade[3];paw=3.56f*psh.bladeAspect;}
                        var pos=q+n*1.97f+Vector3.up*8.72f;
                        if(Claim(pos,Abs(x)*1.4f+Abs(n)*2.06f+Vector3.up*7.44f)){
                            Block(trim,0,8.72f,1.97f,.32f,7.38f,1.94f);
                            for(int t=-1;t<=1;t++){
                                Block(M("Frame"),0,8.72f+t*3.25f,.56f,.2f,.19f,1.18f);
                                Block(M("Metal"),0,8.72f+t*3.25f,.12f,.46f,.49f,.24f);
                            }
                            foreach(int sign in new[]{-1,1}){
                                var a=n*sign*paw;var y=Vector3.up*3.56f;var c=pos+x*(sign*.163f);
                                signs.Quad(retail,c-a-y,c+a-y,c+a+y,c-a+y,new(pu0,pv0),new(pu1,pv0),new(pu1,pv1),new(pu0,pv1));
                            }
                            Block(Accent,0,8.72f,2.947f,.14f,7.19f,.023f);
                            SpillLight(pos+n*.97f,k>0?new Color(.11f,.58f,1):new Color(1,.19f,.065f),12,1550);
                        }
                    }
                    if(k==0 || k==5 || k==-5)
                    {
                        SpillLight(q+n*1.15f+Vector3.up*3.26f,(side+hash+k)%2==0?new Color(.14f,.84f,1):new Color(1,.27f,.39f),12,1850);
                    }
                }
                for(int l=0;l<3;l++)
                {
                    float h=4.36f+l*.18f;
                    Box(b,trim,face-x*30+Vector3.up*h-n*.48f,face+x*30+n*(.93f-l*.23f)+Vector3.up*(h+.11f));
                }
                Box(b,Accent,face-x*29.9f+Vector3.up*4.32f+n*.81f,face+x*29.9f+n*.87f+Vector3.up*4.36f);
                hailSpots.Add(face+n*2.8f+Vector3.up*Kerb);
            }
            void Tower(Vector3 c,float rx,float rz,int floors,int seed)
            {
                // Rounded rectangular sections. Individual bays share one mesh per block.
                float top=podium+floors*3.55f;
                volumes.Add(new Bounds(c+Vector3.up*((top+podium)*.5f),new Vector3(2*rx,top-podium,2*rz)));
                Vector3 Rim(int k,float h,float scale)
                {
                    float a=k*Mathf.PI/20;
                    float Power(float f)=>Mathf.Sign(f)*Mathf.Pow(Mathf.Abs(f),.53f);
                    return c+new Vector3(rx*scale*Power(Mathf.Sin(a)),h,rz*scale*Power(Mathf.Cos(a)));
                }
                float ScaleAt(float t)=>1-.17f*t-.09f*Mathf.Pow(t,6);
                for(int k=0;k<40;k++)
                {
                    Vector3 Edge(int id,float floor,float offset=0)=>Rim(id,podium+3.55f*floor,ScaleAt(floor/floors)+offset);
                    var mullion=new List<Vector3>();
                    for(int f=0;f<floors;f++)
                    {
                        var a=Edge(k,f);var d=Edge(k+1,f);var e=Edge(k+1,f+1);var g=Edge(k,f+1);
                        uint hsh=unchecked((uint)(seed*8219+f*196613+k*733));
                        hsh=(hsh^(hsh>>16))*0x45d9f3bu;hsh=(hsh^(hsh>>16))*0x45d9f3bu;
                        int code=(int)((hsh^(hsh>>16))&255);
                        bool service=f%12==0||f==floors-1;
                        var m=service?wall:code%10<6?glass:code%7==0?M("WinLitCool"):M("WinDim");
                        int tile=code%8;
                        b.Quad(m,d,a,g,e,Atlas(tile,Vector2.zero),Atlas(tile,Vector2.right),Atlas(tile,Vector2.one),Atlas(tile,Vector2.up));
                        if(service||f%4==0)
                        {
                            var mat=service && (k+seed)%10<6?Accent:trim;
                            float h=service?.024f:.055f;
                            b.QuadW(mat,Edge(k+1,f,.008f),Edge(k,f,.008f),Edge(k,f+h,.008f),Edge(k+1,f+h,.008f));
                        }
                        if(f%5==0) mullion.Add(Edge(k,f,.006f));
                    }
                    mullion.Add(Edge(k,floors,.006f));
                    b.Tube(k%10==0 && seed%2==0?Accent:trim,mullion,k%10==0?.125f:.072f,5);
                    b.QuadW(trim,Edge(k,floors),c+Vector3.up*top,Edge(k+1,floors),Edge(k+1,floors));
                }
                b.Box(wall,c+new Vector3(-rx*.45f,top,-rz*.43f),c+new Vector3(rx*.45f,top+3,rz*.43f));
                AircraftLight(c+Vector3.up*(top+4.4f));
            }
            Tower(center+new Vector3(-12,0,-6),14,18,i==0 && j==1?10:i==0 && j==3?61:24+hash%26,hash);
            Tower(center+new Vector3(14,0,10),10,13,i==0 && j<=2?5+j:12+hash%19,hash+1);
            var go=b.Bake("Vesper Exchange "+i+"-"+j,root);go.layer=10;
            foreach(var box in volumes){buildings.Add(box);AddBox(go,box.center,box.size);}
        }
    }
}
