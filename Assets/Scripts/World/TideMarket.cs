using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NightShift
{
    public partial class City
    {
        Texture2D tideSheet;

        // Three ink densities share a single mip chain. Art is authored in top-left pixel coordinates.
        void BuildTideMarket(Transform host)
        {
            tideSheet = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "Lantern Row | Low Tide" };
            tideSheet.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"LanternPrints.png")),true);
            tideSheet.anisoLevel=8;
            tideSheet.wrapMode=TextureWrapMode.Clamp;
            Material Print(float strength)
            {
                var m=new Material(M("Sign"));
                m.SetTexture("_BaseColorMap",tideSheet);
                m.SetTexture("_EmissiveColorMap",tideSheet);
                m.SetColor("_EmissiveColor",Color.white*strength);
                paper.Add(m);
                return m;
            }
            var paint=Print(.92f); var glass=Print(5.6f); var cloth=Print(1.75f);
            var steel=M("Metal"); var black=M("Fascia"); var trim=M("Frame");
            var wood=M("Wood"); var cable=M("Cable"); var concrete=M("Wall_concrete");
            var brass=Silk(13,5.8f,1.76f); var jade=Silk(.85f,7,7.2f); var ember=Silk(15,1.1f,.28f);
            var heat=new Color(1,.53f,.24f); var water=new Color(.26f,.78f,.87f);
            var up=Vector3.up; var east=Vector3.right; var north=Vector3.forward;
            var b=new MeshBuilder();
            var solids=new List<Bounds>();
            void Flush(string label)
            {
                var go=b.Bake(label,host);
                go.layer=10;
                foreach(var solid in solids) AddBox(go,solid.center,solid.size);
                solids.Clear(); b.Clear();
            }
            void Box(Material mat,Vector3 center,float x,float y,float z,bool solid=false)
            {
                var size=new Vector3(x,y,z);
                b.Box(mat,center-size*.5f,center+size*.5f);
                if(solid) solids.Add(new Bounds(center,size));
            }
            void Tube(Material mat, Vector3 a, Vector3 end,float width) => b.Tube(mat,new[]{a,end},width,8);
            void Board(Vector3 c,Vector3 n,float width,float h,int tile,Material face)
            {
                Vector3 r=Vector3.Cross(n,up)*width*.5f, v=up*h*.5f;
                var e=Abs(r)+v+Abs(n)*.082f;
                b.Box(black,c-e,c+e);
                c+=n*.096f;
                int x=tile==0?1024:tile<=2?(tile-1)*512:tile<=4?1024:(tile-5)%2*1024;
                int y=tile<=2?0:tile<=4?1024+(tile-3)*256:1536+(tile-5)/2*256;
                float l=(x+5)/2048f, right=(x+(tile==1||tile==2?512:1024)-5)/2048f;
                float top=1-(y+5)/2048f, bottom=1-(y+(tile==0?1024:tile<=2?1536:256)-5)/2048f;
                b.Quad(face,c-r-v,c+r-v,c+r+v,c-r+v,new(l,bottom),new(right,bottom),new(right,top),new(l,top));
                foreach(int s in new[]{-1,1})
                {
                    Tube(trim,c-r+v*s,c+r+v*s,.042f);
                    Tube(trim,c+r*s-v,c+r*s+v,.042f);
                }
            }
            // Split fabric with pleats, stitched headers and a free lower edge.
            void Split(Vector3 c,Vector3 n,float w,float h,int tile)
            {
                var axis=Vector3.Cross(n,up);
                Tube(steel,c-axis*(w*.5f+.15f),c+axis*(w*.5f+.15f),.035f);
                Vector3 At(float u,float v) => c+axis*((u-.5f)*w)-up*((h+.036f*Mathf.Sin(u*21))*v)
                    +n*(.073f*Mathf.Sin(u*46)+v*v*(.16f+.08f*Mathf.Sin(u*16)));
                Vector2 UV(float u,float v) => new(((tile==7?0:1024)+8+1008*u)/2048,(250-244*v)/2048);
                for(int panel=0;panel<5;panel++)
                    for(int i=0;i<8;i++)for(int j=0;j<4;j++)
                    {
                        float a=.2f*panel+i*.0246f, r=a+.0246f, t=j*.25f, d=t+.25f;
                        b.Quad(cloth,At(a,d),At(r,d),At(r,t),At(a,t),UV(a,d),UV(r,d),UV(r,t),UV(a,t));
                        b.Quad(cloth,At(a,t),At(r,t),At(r,d),At(a,d),UV(a,t),UV(r,t),UV(r,d),UV(a,d));
                    }
            }
            void Cord(Vector3 a,Vector3 end,float sag,int count)
            {
                Vector3 At(float t)=>Vector3.Lerp(a,end,t)-up*(4*t*(1-t)*sag);
                var knots=new List<Vector3>();
                for(int i=0;i<=24;i++)knots.Add(At(i/24f));
                b.Tube(cable,knots,.026f);
                for(int i=1;i<=count;i++)
                {
                    var hook=At(i/(count+1f));
                    float length=i%3==0?.39f:.22f;
                    var p=hook-up*(length+.255f);
                    Tube(cable,hook,p,.012f);
                    Lantern(b,i%3==0?ember:brass,p,.188f,.52f);
                    foreach(int side in new[]{-1,1})
                    {
                        var q=p+side*up*.239f;
                        Tube(black,q-up*.038f,q+up*.038f,.123f);
                    }
                    Tube(ember,p-up*.25f,p-up*.43f,.022f);
                }
            }

            // Old fish auction hall, facing the viaduct. Leave the original walkway clear.
            var plaza=new Vector3(155.3f,Kerb,227);
            Box(concrete,plaza+new Vector3(-1.9f,2.34f,0),3.7f,4.68f,23.4f,true);
            Box(black,plaza+new Vector3(-.2f,4.95f,0),5.94f,.37f,24);
            Box(steel,plaza+new Vector3(2.78f,5.05f,0),.2f,.6f,24.12f);
            Box(brass,plaza+new Vector3(2.83f,4.7f,0),.09f,.057f,23.9f);
            for(int j=-3;j<=3;j++)
            {
                var q=plaza+north*(j*3.28f);
                Box(trim,q+new Vector3(1.08f,4.58f,0),3.28f,.24f,.13f);
                Box(steel,q+new Vector3(2.45f,2.35f,0),.145f,4.7f,.17f,true);
                Box(concrete,q+new Vector3(2.45f,.32f,0),.36f,.64f,.34f);
                Tube(trim,q+new Vector3(2.45f,3.5f,0),q+new Vector3(1.1f,4.68f,0),.067f);
                if(j==3)continue;
                q+=north*1.64f;
                Box(wood,q+east*.04f+up*1.97f,.14f,3.8f,3.19f);
                if(j==-1 || j==1)
                {
                    for(int k=0;k<21;k++) Box(steel,q+new Vector3(.15f,.38f+k*.157f,0),.075f,.128f,3.04f);
                    Board(q+new Vector3(.26f,1.67f,0),east,.83f,.83f,0,paint);
                }
                else
                {
                    Box(M("Curtain"),q+new Vector3(.14f,2.04f,0),.11f,2.33f,3);
                    for(int k=-3;k<=3;k++) Box(trim,q+new Vector3(.24f,2.04f,.43f*k),.08f,2.4f,.042f);
                    Box(wood,q+new Vector3(.35f,1.04f,0),.76f,.125f,3.16f);
                    Box(brass,q+new Vector3(.35f,3.22f,0),.09f,.046f,2.84f);
                    Split(q+new Vector3(.55f,3.29f,0),east,3,.76f,7);
                    SpillLight(q+new Vector3(.85f,2.75f,0),heat,5,460);
                }
            }
            Board(plaza+new Vector3(2.98f,5.4f,0),east,6.9f,1.61f,6,glass);
            Board(plaza+new Vector3(.25f,11.38f,0),east,10.2f,10.2f,0,paint);
            for(int i=-1;i<=1;i++)
            {
                Box(steel,plaza+new Vector3(-1.3f,11.4f,i*4.8f),3.1f,.23f,.25f);
                Box(steel,plaza+new Vector3(-.03f,11.4f,i*4.8f),.24f,10.8f,.23f);
                Tube(steel,plaza+new Vector3(0,16.63f,i*4.8f),plaza+new Vector3(1.38f,16.63f,i*4.8f),.065f);
                Box(trim,plaza+new Vector3(1.38f,16.57f,i*4.8f),.44f,.21f,.68f);
                WallWash(plaza+new Vector3(1.48f,16.38f,i*4.8f),new Vector3(-.3f,-1,-i*.45f),heat,14,1250,77);
            }
            Cord(plaza+new Vector3(2.7f,4.59f,-9.85f),plaza+new Vector3(2.7f,4.59f,9.85f),.76f,13);
            SpillLight(plaza+new Vector3(3.1f,4.5f,0),heat,13,2300);
            Flush("Low Tide | auction hall");

            // The earlier ferry terminal remains in use after the shutters close.
            var terminal=new Vector3(158.16f,Kerb,199);
            for(int i=-2;i<=2;i++)
            {
                var q=terminal+north*(i*3.81f);
                Arcade(b,q,north,east,3*(i+2),true,true);
                Box(black,q+new Vector3(-.77f,4.12f,0),1.75f,1.65f,3.8f);
                Box(trim,q+new Vector3(.17f,4.12f,1.81f),.32f,8.16f,.22f);
                Box(steel,q+new Vector3(0,5.08f,0),2.02f,.16f,3.81f);
                Box(black,q+new Vector3(-.45f,7.57f,0),.49f,4.8f,3.77f);
                solids.Add(new Bounds(q+new Vector3(-1.35f,2,0),new Vector3(.22f,4,3.78f)));
            }
            Board(terminal+new Vector3(.29f,4.18f,-3.91f),east,5.82f,1.39f,4,glass);
            Board(terminal+new Vector3(.29f,4.18f,3.91f),east,5.82f,1.39f,3,glass);
            for(int k=-1;k<=1;k++)
                SpillLight(terminal+new Vector3(1.1f,3.86f,k*6.8f),water,8,920);
            Flush("Estuary | night departures");

            // East bank. The two shutters and the counter share the same painted stock.
            Split(new Vector3(188.1f,3.84f,214.6f),-east,5.45f,.93f,8);
            Board(new Vector3(187.95f,3.87f,198.95f),-east,4.72f,1.1f,5,glass);
            foreach(float z in new[]{197.5f,200.4f})
                Tube(steel,new Vector3(188,3.88f,z),new Vector3(191,3.88f,z),.061f);
            Board(new Vector3(186.1f,3.42f,235.23f),-east,1.05f,3.08f,1,cloth);
            Tube(steel,new Vector3(186.25f,.18f,235.23f),new Vector3(186.25f,5.23f,235.23f),.071f);
            Box(steel,new Vector3(186.25f,.33f,235.23f),.49f,.36f,.5f,true);
            // A service line strung between the kitchen and the garage. Set anchors into actual walls.
            Cord(new Vector3(192,4.32f,207),new Vector3(192,5.95f,202),.44f,3);
            Cord(new Vector3(192.4f,4.04f,221.5f),new Vector3(192.4f,4.12f,228),.62f,5);
            Cord(new Vector3(197,4.32f,220),new Vector3(197,6.22f,230),.88f,6);
            SpillLight(new Vector3(192.4f,3.1f,224.5f),heat,7,570);
            Flush("Lantern Row | shopfronts");

            // Weather shelter at the service yard. The dark side of the block needs
            // a readable route back through to the avenue, even in the rain.
            void Shelter(Vector3 at,Vector3 n,int bays,int id,bool warm)
            {
                var side=Vector3.Cross(n,up);
                Vector3 Q(float x,float y,float z)=>at+side*x+up*y+n*z;
                void Slat(Material m,float x,float y,float z,float w,float h,float depth,bool solid=false)
                {
                    var size=Abs(side)*w+up*h+Abs(n)*depth;
                    Box(m,Q(x,y,z),size.x,h,size.z,solid);
                }
                float span=bays*3.4f;
                Slat(steel,0,3.78f,0,span+.5f,.18f,3.8f);
                Slat(black,0,3.56f,1.81f,span+.48f,.35f,.19f);
                Slat(warm?brass:jade,0,3.38f,1.86f,span,.042f,.041f);
                for(int i=0;i<=bays;i++)
                {
                    float x=i*3.4f-span*.5f;
                    foreach(float z in new[]{-1.57f,1.57f})
                    {
                        Slat(steel,x,1.87f,z,.146f,3.74f,.146f,true);
                        Slat(concrete,x,.27f,z,.32f,.54f,.32f);
                        Tube(trim,Q(x,2.69f,z),Q(x,3.64f,z*.28f),.054f);
                    }
                    Slat(wood,x,3.57f,0,.12f,.18f,3.78f);
                    if(i==bays)break;
                    Slat(black,x+1.7f,1.94f,-1.6f,3.3f,3.45f,.13f,true);
                    for(int v=0;v<8;v++)
                        Slat(wood,x+.31f+v*.4f,1.97f,-1.5f,.082f,3.38f,.11f);
                    // Rear elevation faces the service lane. Recess the prints between brass rails.
                    var lamp=warm?brass:jade;
                    Slat(trim,x+1.7f,.43f,-1.71f,3.29f,.22f,.14f);
                    Slat(lamp,x+1.7f,3.37f,-1.78f,3.16f,.065f,.09f);
                    if(i==1)
                            Board(Q(x+1.7f,1.94f,-1.78f),-n,2.46f,2.46f,0,cloth);
                    else for(int j=-1;j<=1;j++)
                        Board(Q(x+1.7f+j*.91f,1.94f,-1.78f),-n,.79f,2.37f,j==0?1:2,cloth);
                    if(i%2==0)
                    {
                        Slat(wood,x+1.7f,.52f,-.87f,2.82f,.115f,.66f,true);
                        foreach(float dx in new[]{.65f,2.75f})Slat(trim,x+dx,.23f,-.87f,.12f,.46f,.58f);
                    }
                    else Board(Q(x+1.7f,1.88f,-1.34f),n,2.55f,2.55f,0,paint);
                    Slat(warm?brass:jade,x+1.7f,3.6f,.3f,1.28f,.09f,.12f);
                    SpillLight(Q(x+1.7f,3.25f,.3f),warm?heat:water,6,575);
                }
                SpillLight(Q(0,3.1f,-2.62f),warm?heat:water,7,780);
                Board(Q(0,3.99f,1.96f),n,4.7f,1.16f,id,glass);
            }
            Shelter(new Vector3(213,Kerb,216),-east,3,6,true);
            Shelter(new Vector3(211,Kerb,241),north,3,3,false);
            Shelter(new Vector3(211,Kerb,189),-north,2,5,true);
            // Deep metal ribs and painted saltwater marks on the east service face.
            var pier = new Vector3(242.18f,Kerb,225);
            Board(pier+up*9,east,9.8f,9.8f,0,paint);
            for(int i=-4;i<=4;i++)
            {
                var q=pier+north*(i*4.25f);
                Box(steel,q+up*1.68f,.48f,3.36f,.35f,true);
                for(int h=0;h<4;h++) Box(h==3?jade:trim,q+east*.26f+up*(.79f+h*.31f),.085f,.13f,.37f);
                if(i==0 || Mathf.Abs(i)==3)
                    WallWash(q+east*1.08f+up*.32f,new Vector3(-.14f,1,0),i==0?heat:water,16,2550,81);
            }
            foreach(int k in new[]{-1,1})
            {
                var q=pier+north*k*10;
                Board(q+up*6.9f,east,2.16f,6.48f,1,cloth);
                for(int j=0;j<2;j++)
                {
                    var end=q+north*(j*.46f+2.7f)*k;
                    Tube(steel,end,end+up*13,.179f);
                    for(int m=0;m<6;m++) Tube(trim,end+up*(m*2.4f),end+up*(m*2.4f+.14f),.226f);
                }
                Steam.Vent(q+east*.38f+north*2.7f*k+up*13,host,up+east*.23f,1.6f);
            }
            Flush("Low Tide | worker shelters");
            StreetSound.Add(host,"market",new Vector3(156,1.6f,224),.30f,27,.87f);
            StreetSound.Add(host,"plant",new Vector3(241,3,216),.23f,27,.91f);
        }
    }
}
