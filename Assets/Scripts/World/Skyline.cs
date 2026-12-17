using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    public partial class City
    {
        public const float SkylineHeight = 46, SkylineZ = 129;
        public const float BoreWest = 276, BoreEast = 325;
        public static readonly Vector3 SkylineWest = new(202, SkylineHeight, SkylineZ);
        public static readonly Vector3 SkylineEast = new(400, SkylineHeight, SkylineZ);
        public bool HasSkyline => Th.key == "lantern";
        public bool SkylineParcel(int i, int j) => HasSkyline &&
            ((j == 1 && i >= 2 && i <= 4) || (i == 3 && j == 2 && RelayResidence));

        readonly List<Material> skylineMaterials = new();

        Material SkyFinish(string label, string stock, Color color, float metal, float lo, float hi, float repeat, float relief)
        {
            var material = Mats.Finish(label, stock, color, metal, lo, hi, repeat, relief);
            skylineMaterials.Add(material);
            return material;
        }

        Material SkyLight(string label, Color tint, float emission)
        {
            var material = new Material(M("LampCool")) { name = label };
            material.SetColor("_BaseColor", tint * .27f);
            material.SetColor("_EmissiveColor", tint * emission);
            skylineMaterials.Add(material);
            return material;
        }

        void BuildSkyline()
        {
            if (!HasSkyline) return;
            var district = new GameObject("Glassline | upper district").transform;
            district.SetParent(root, false);
            var rng = new Rng(62815);
            Material Scan(string asset, string label, Color tint, float low, float high, float scale)
            {
                var mat = new Material(Resources.Load<Material>("Mats/City/" + asset)) { name = label };
                mat.SetColor("_BaseColor", tint);
                mat.SetTextureScale("_BaseColorMap", Vector2.one * scale);
                mat.SetFloat("_SmoothnessRemapMin", low);
                mat.SetFloat("_SmoothnessRemapMax", high);
                mat.SetFloat("_NormalScale", 1f);
                skylineMaterials.Add(mat);
                return mat;
            }

            var ceramic = Scan("Wall_concrete", "Board-formed concrete", new Color(.79f,.76f,.70f), .12f,.48f,.38f);
            var structure = SkyFinish("Natural anodised steel", "Alloy", new Color(.145f,.158f,.164f), .69f,.22f,.68f,.44f,.40f);
            var brass = SkyFinish("Oxidised champagne alloy", "Oxide", new Color(.46f,.31f,.18f), .76f,.30f,.73f,.51f,.36f);
            var deck = Scan("Asphalt", "Rain on scanned aggregate", new Color(.64f,.655f,.66f), .54f,.94f,.31f);
            deck.SetFloat("_NormalScale", .57f);
            var pools = new Material(deck) { name = "Standing water in deck depressions" };
            pools.SetColor("_BaseColor",new Color(.57f,.59f,.60f));
            pools.SetFloat("_SmoothnessRemapMin",.81f);
            pools.SetFloat("_SmoothnessRemapMax",.9f);   // v9: .993 mirrored lamps as sub-pixel glints that blinked
            pools.SetFloat("_NormalScale",.32f);
            skylineMaterials.Add(pools);
            var pavers = Scan("Paving", "Rain-stained stone pavers", new Color(.81f,.79f,.75f), .26f,.72f,.48f);
            var soil = SkyFinish("Soaked planting medium", "Oxide", new Color(.09f,.072f,.046f), 0,.08f,.31f,1.6f,.84f);
            var acoustic = SkyFinish("Perforated bore cladding", "Alloy", new Color(.27f,.30f,.30f), .58f,.21f,.57f,.84f,.62f);
            var warm = SkyLight("Amber channel glass", new Color(1,.55f,.25f), 22);
            var cold = SkyLight("Ice-white guide LEDs", new Color(.54f,.78f,1), 10);
            var ivory = SkyLight("Milk glass lighting", new Color(1,.89f,.75f), 33);
            var red = SkyLight("Approach red", new Color(1,.12f,.052f), 18);
            var darkGlass = M("Curtain");
            var litWindow = new[] { M("WinLitWarm"), M("WinLit"), M("WinLitCool"), M("WinDim") };
            for (int i=0;i<litWindow.Length;i++)
            {
                var window = new Material(litWindow[i]) { name = "Glassline residential glazing" };
                Color glassTint = i==0?new Color(1,.68f,.38f):i==2?new Color(.75f,.85f,1):new Color(1,.86f,.66f);
                window.SetColor("_EmissiveColor", glassTint * (i==3?6:17));
                window.SetFloat("_Smoothness", .87f);
                litWindow[i] = window;
                skylineMaterials.Add(window);
            }

            var treeAsset = Resources.Load<GameObject>("GlasslineTrees/sm_hp_tree");
            var leaves = new Material(M("Leaves")) { name = "Tree foliage - supplied atlas" };
            leaves.SetTexture("_BaseColorMap", Resources.Load<Texture2D>("GlasslineTrees/t_hp_tree_leaf"));
            leaves.SetColor("_BaseColor", new Color(.51f,.60f,.46f));
            leaves.SetFloat("_AlphaCutoff", .43f);
            leaves.SetFloat("_Smoothness", .23f);
            skylineMaterials.Add(leaves);
            var bark = new Material(ceramic) { name = "Tree bark - supplied scan" };
            bark.SetTexture("_BaseColorMap", Resources.Load<Texture2D>("GlasslineTrees/t_hp_tree_trunk"));
            bark.SetTexture("_NormalMap", Resources.Load<Texture2D>("GlasslineTrees/t_hp_tree_trunk_normal"));
            bark.SetTexture("_MaskMap", null);
            bark.DisableKeyword("_MASKMAP");
            bark.SetTextureScale("_BaseColorMap", Vector2.one);
            bark.SetColor("_BaseColor", Color.white);
            bark.SetFloat("_Smoothness", .27f);
            skylineMaterials.Add(bark);

            var planted = Resources.LoadAll<GameObject>("Megascans/curbside_weeds_ujzjfexja");
            var boxes = Resources.LoadAll<GameObject>("Megascans/industrial_abandonedfactory_box_electrical_m_01_xesieav");
            void Plant(Vector3 point,float height)
            {
                if (!treeAsset) return;
                var tree = Instantiate(treeAsset,district);
                tree.name = "Glassline terrace tree";
                tree.transform.SetPositionAndRotation(point,Quaternion.Euler(0,rng.Range(0f,360f),0));
                var renderers = tree.GetComponentsInChildren<MeshRenderer>(true);
                var bounds = new Bounds();
                bool first = true;
                foreach (var part in renderers)
                {
                    if (part.name.StartsWith("UCX")) { part.gameObject.SetActive(false); continue; }
                    var slots = part.sharedMaterials;
                    for (int index=0; index<slots.Length; index++)
                    {
                        var source=slots[index];
                        slots[index]=((source && source.name.Contains("Leaf")) || (slots.Length == 2 && index == 1)) ? leaves : bark;
                    }
                    part.sharedMaterials=slots;
                    part.gameObject.layer=10;
                    if (first) { bounds=part.bounds; first=false; } else bounds.Encapsulate(part.bounds);
                }
                if (!first && bounds.size.y>.01f)
                {
                    float scale=height/bounds.size.y;
                    tree.transform.localScale*=scale;
                    tree.transform.position+=Vector3.up*((point.y-bounds.min.y)*scale);
                }
            }

            void ScanProp(GameObject[] assets,Vector3 position,float scale)
            {
                if (assets.Length==0) return;
                var prop=Instantiate(assets[rng.Range(0,assets.Length)],position,Quaternion.Euler(0,rng.Range(0f,360f),0),district);
                prop.transform.localScale*=scale;
            }

            var print = new Material(M("Sign")) { name = "Glassline civic print" };
            var printTexture = Resources.Load<Texture2D>("SkylineTransitPrint");
            print.SetTexture("_BaseColorMap", printTexture);
            print.SetTexture("_EmissiveColorMap", printTexture);
            print.SetColor("_EmissiveColor", new Color(1.75f, 1.42f, 1.22f));
            skylineMaterials.Add(print);
            var signs = new Material(M("Sign")) { name = "Glassline enamel wayfinding" };
            var signTexture = Resources.Load<Texture2D>("GlasslineWayfinding");
            signs.SetTexture("_BaseColorMap", signTexture);
            signs.SetTexture("_EmissiveColorMap", signTexture);
            signs.SetColor("_EmissiveColor", new Color(8, 8, 8));
            skylineMaterials.Add(signs);

            var b = new MeshBuilder();
            GameObject meshOwner = null;
            var solids = new List<Bounds>();
            Vector3 W(float x,float y,float z) => new(x,SkylineHeight+y,SkylineZ+z);
            void Box(Material mat, float x,float y,float z,float width,float height,float length,bool collision=false)
            {
                var point = W(x,y,z);
                var size = new Vector3(width,height,length);
                b.Box(mat,point-size*.5f,point+size*.5f);
                if (collision) solids.Add(new Bounds(point,size));
            }
            void Beam(Material mat, Vector3 a, Vector3 end, float radius, int sides=8) =>
                b.Tube(mat,new[]{a,end},radius,sides);
            void Sign(Vector3 center, Vector3 right, float width, int index)
            {
                if (!signTexture) return;
                var u=right*width*.5f;
                var v=Vector3.up*width*.125f;
                float top=1-index/3f-.002f,bottom=top-1/3f+.004f;
                b.Quad(signs,center-u-v,center+u-v,center+u+v,center-u+v,
                    new Vector2(.002f,bottom),new Vector2(.998f,bottom),new Vector2(.998f,top),new Vector2(.002f,top));
            }
            void Window(MeshBuilder target, Material glass,Vector3 center,Vector3 right,float width,float height,int room)
            {
                var h=right.normalized*width*.5f;
                var v=Vector3.up*height*.5f;
                target.Quad(glass,center-h-v,center+h-v,center+h+v,center-h+v,
                    Atlas(room,Vector2.zero),Atlas(room,Vector2.right),Atlas(room,Vector2.one),Atlas(room,Vector2.up));
            }
            void Flush(string label)
            {
                meshOwner = b.Bake(label,district);
                meshOwner.layer = 10;
                foreach (var solid in solids) AddBox(meshOwner,solid.center,solid.size);
                solids.Clear();
                b.Clear();
            }
            void Edge(float x0,float x1,float z,bool vehicleBarrier)
            {
                float mid = (x0+x1)/2;
                if (vehicleBarrier) Box(structure,mid,.27f,z,x1-x0,.54f,.50f,true);
                Box(brass,mid,1.02f,z,x1-x0,.095f,.19f);
                Box(cold,mid,.43f,z,x1-x0,.026f,.095f);
                for(float x=x0+.7f;x<x1;x+=2.25f)
                    Box(structure,x,.58f,z,.072f,.91f,.12f);
            }
            void CoolingPlant(float x, float y, float z, int side)
            {
                Box(ceramic,x,y+.15f,z,3.4f,.3f,2.25f);
                Box(structure,x,y+.76f,z,3.05f,.99f,1.9f);
                Box(acoustic,x,y+.88f,z-side*.97f,2.67f,.57f,.09f);
                for (int slat=0; slat<8; slat++)
                    Box(brass,x,y+.62f+.071f*slat,z-side*1.026f,2.59f,.018f,.07f);

                for (int pipe=-1;pipe<=1;pipe+=2)
                {
                    float stack=x+pipe*.84f, height=y+(pipe<0?1.92f:2.14f);
                    Beam(acoustic,W(stack,y+1.24f,z),W(stack,height,z),.31f,14);
                    Beam(structure,W(stack,height-.09f,z),W(stack,height,z),.355f,14);
                    Steam.Vent(W(stack,height+.04f,z),district,new Vector3(.24f,1,-side*.37f),pipe<0?1.14f:1.42f,pipe>0);
                }
                WallWash(W(x-1.72f,y+1.22f,z-side*1.41f),new Vector3(.88f,.48f,side*.14f),
                    new Color(1,.80f,.60f),7.5f,380,77);
            }

            void Road(float a,float c,float width)
            {
                float x=(a+c)*.5f,length=c-a;
                Box(deck,x,-.4f,0,length,.8f,width,true);
                Box(structure,x,-1.05f,0,length,.5f,width-.6f);
                for(int side=-1;side<=1;side+=2)
                {
                    float z=side*(width*.5f-.34f);
                    Box(cold,x,.018f,z,length,.034f,.08f);
                    Box(brass,x,-.16f,z,length,.18f,.23f);
                    Box(ceramic,x,-.72f,z,length,.27f,.37f);

                    for (float station=a+4;station<c-3;station+=7.4f)
                    {
                        if (station>=BoreWest && station<=BoreEast) continue;
                        float stretch=.75f+1.6f*Mathf.PerlinNoise(station*.16f,side+3.3f);
                        float inset=1.0f+Mathf.PerlinNoise(station*.27f,side+4.1f)*1.25f;
                        var center=W(station,.004f,side*(width*.5f-inset));
                        var edge=new Vector3[13];
                        for (int step=0;step<edge.Length;step++)
                        {
                            float angle=step*Mathf.PI*2/edge.Length;
                            float noise=.67f+.46f*Mathf.PerlinNoise(station*.28f,step*.61f+side);
                            edge[step]=center+new Vector3(Mathf.Cos(angle)*stretch*noise,0,Mathf.Sin(angle)*.58f*noise);
                        }
                        for (int step=0;step<edge.Length;step++)
                        {
                            Vector3 u=edge[step], v=edge[(step+1)%edge.Length];
                            Vector2 Uv(Vector3 p)=>new(p.x,p.z);
                            b.Quad(pools,center,u,v,center,Uv(center),Uv(u),Uv(v),Uv(center));
                        }
                    }
                }
                for(float mark=a+3;mark<c-1;mark+=6)
                    Box(M("PaintWhite"),mark,.015f,0,2.25f,.023f,.12f);
            }
            void Plaza(float x0,float x1)
            {
                float mid = (x0+x1)*.5f, length=x1-x0;
                Road(x0,x1,15);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(pavers,mid,-.48f,side*15,length,.96f,15,true);
                    Box(ceramic,mid,-1.14f,side*15,length,.35f,15.1f);
                    Edge(x0+.1f,x1-.1f,side*22.3f,true);
                    for(float x=x0+2;x<x1-1;x+=2.8f)
                        Box(structure,x,.012f,side*16,.021f,.023f,12.2f);
                    for(float x=x0+6;x<x1-5;x+=10.8f)
                    {
                        float z=side*16.8f;
                        Box(ceramic,x,.51f,z,7.5f,1.02f,4.4f,true);
                        Box(brass,x,1.06f,z,7.62f,.095f,4.5f);
                        Box(soil,x,1.13f,z,7.12f,.07f,4.08f);
                        Box(M("Wood"),x,.52f,z-side*2.63f,5.15f,.14f,.72f,true);
                        for(int row=-1;row<=1;row++)
                        for(int tuft=0;tuft<4;tuft++)
                            ScanProp(planted,W(x-2.6f+tuft*1.74f,1.16f,z+row*.8f),rng.Range(.78f,1.21f));
                        Plant(W(x+.72f,1.15f,z),rng.Range(5.3f,6.5f));
                        if(side>0) ScanProp(boxes,W(x-3.4f,.015f,z+2.64f),.92f);
                        WallWash(W(x,.82f,z-side*2.32f),new Vector3(.28f,-.85f,-side*.41f),new Color(1,.76f,.50f),5.2f,300,115);
                        var foot=W(x-4.2f,0,z-side*2.75f);
                        var elbow=foot+new Vector3(0,3.9f,-side*.45f);
                        var fixture=elbow+Vector3.forward*(-side*1.35f);
                        b.Tube(structure,new[]{foot,foot+Vector3.up*1.5f,elbow,fixture},.086f,8);
                        Box(brass,fixture.x,3.90f,fixture.z-SkylineZ,.26f,.11f,.60f);
                        Box(ivory,fixture.x,3.831f,fixture.z-SkylineZ,.192f,.034f,.49f);
                        WallWash(fixture+Vector3.down*.13f,new Vector3(.19f,-.94f,-side*.22f),new Color(1,.90f,.76f),9,570,104);
                    }
                }
                Edge(mid-3f,mid+3f,-7.0f,false);
            }
            void LandingCourt(Vector3 center)
            {
                float x=center.x;
                for(int k=0;k<48;k++)
                {
                    float a=k*Mathf.PI/24,c=(k+1)*Mathf.PI/24;
                    Vector3 Ring(float a,float radius)=>W(x+radius*Mathf.Cos(a),.034f,radius*Mathf.Sin(a));
                    if (k%4==3) continue;
                    b.QuadW(k%12<=2?warm:cold,Ring(c,5.35f),Ring(c,5.12f),Ring(a,5.12f),Ring(a,5.35f));
                }
                Box(M("PaintWhite"),x-.74f,.019f,0,.23f,.031f,2f);
                Box(M("PaintWhite"),x+.74f,.019f,0,.23f,.031f,2f);
                Box(M("PaintWhite"),x,.019f,0,1.48f,.031f,.24f);
                for(int side=-1;side<=1;side+=2)
                for(int lamp=0;lamp<5;lamp++)
                {
                    float z=side*(3+lamp*1.45f);
                    Box(warm,x-6.1f,.043f,z,.42f,.085f,.14f);
                }
                Box(structure,x,2.7f,7.98f,9.3f,2.48f,.52f);
                for(int side=-1;side<=1;side+=2) Box(ceramic,x+4.24f*side,1.65f,8.0f,.25f,3.3f,.36f);
                Sign(W(x,2.72f,7.69f),Vector3.right,8.84f,center==SkylineWest?0:2);
            }
            var chamfer = new[] {new Vector2(-1,-.70f),new Vector2(-.68f,-1),new Vector2(.68f,-1),new Vector2(1,-.70f),
                new Vector2(1,.70f),new Vector2(.68f,1),new Vector2(-.68f,1),new Vector2(-1,.70f)};
            void Crown(float cx,float cz,float h,float width,float depth,float skew)
            {
                const float foot=13.6f, floorHeight=3.58f;
                Vector3 Section(float y,int point)
                {
                    float t=Mathf.InverseLerp(foot,h,y);
                    float shoulder=1.06f-.18f*t-.18f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.64f,.91f,t));
                    var k=chamfer[point];
                    return W(cx+skew*t*t+k.x*width*.5f*shoulder,y,cz+k.y*depth*.5f*shoulder);
                }
                for(float level=foot;level<h-1;level+=floorHeight)
                {
                    float ceiling=Mathf.Min(level+floorHeight,h);
                    int floor=Mathf.RoundToInt((level-foot)/floorHeight);
                    for(int face=0;face<8;face++)
                    {
                        int edge=(face+1)%8;
                        Vector3 low=Section(level,face), high=Section(level,edge);
                        Vector3 a=Section(ceiling,face), c=Section(ceiling,edge);
                        var right=(high-low).normalized;
                        var normal=Vector3.Cross(Vector3.up,right);
                        b.QuadW(floor%5==0?ceramic:structure,low,high,high+Vector3.up*.50f,low+Vector3.up*.50f);
                        b.QuadW(darkGlass,low+Vector3.up*.5f,high+Vector3.up*.5f,c,a);
                        int bays=Mathf.Max(1,Mathf.RoundToInt(Vector3.Distance(low,high)/2.35f));
                        for(int bay=0;bay<bays;bay++)
                        {
                            float t=(bay+.5f)/bays;
                            float span=Vector3.Distance(low,high)/bays;
                            var basePoint=Vector3.Lerp(low,high,t)+normal*.12f;
                            var crownPoint=Vector3.Lerp(a,c,t)+normal*.12f;
                            var panel = Vector3.Lerp(basePoint,crownPoint,.5f)+Vector3.up*.19f;
                            if(rng.Chance(.34f) && ceiling-level>2.5f)
                                Window(b,litWindow[rng.Range(0,litWindow.Length)],panel,right,span*.86f,2.17f,rng.Range(0,12));
                            var seam=right*(-span*.5f+.04f);
                            Beam(floor%6==0?brass:structure,basePoint+seam,crownPoint+seam,.058f,4);
                            if (bay%3==0) Beam(structure,basePoint+seam+normal*.22f,crownPoint+seam+normal*.17f,.073f,5);
                        }
                    }
                    if(floor%3==0) solids.Add(new Bounds(W(cx+skew*Mathf.Pow(level/h,2),level+4.2f,cz),new Vector3(width*.72f,10.45f,depth*.71f)));
                    if(floor%6==3)
                    {
                        int side=cz>0?1:-1;
                        var terrace=W(cx-4+skew*level/h,level,cz+side*(depth*.43f));
                        Box(ceramic,terrace.x,level,terrace.z-SkylineZ,15,.65f,4.15f,true);
                        Box(brass,terrace.x,level+.50f,terrace.z-SkylineZ+side*2.04f,14.7f,.69f,.14f);
                        Box(soil,terrace.x,level+.38f,terrace.z-SkylineZ,9.8f,.13f,1.9f);
                        Plant(terrace+new Vector3(-3.2f,.48f,0),3.45f);
                        Plant(terrace+new Vector3(3.0f,.48f,0),3.12f);
                    }
                }

                for(int i=0;i<8;i++)
                {
                    int end=(i+1)%8;
                    var rib = new List<Vector3>();
                    for(int run=0;run<=12;run++)
                    {
                        var point=Section(Mathf.Lerp(foot,h+1.3f,run/12f), i);
                        var outward=(point-W(cx+skew*run/12f,point.y-SkylineHeight,cz)).normalized;
                        rib.Add(point+outward*(.42f+.83f*Mathf.Sin(run*Mathf.PI/12)));
                    }
                    b.Tube(i%2==0?ceramic:brass,rib,.34f,6);
                    if(i%2==0) b.Tube(warm,rib.ConvertAll(pt=>pt+Vector3.left*.26f),.024f,6);
                    var peak=Section(h,i);
                    b.QuadW(structure,W(cx+skew,h,cz),peak,Section(h,end),W(cx+skew,h,cz));
                    var footPoint=Section(foot,i);
                    var basePoint=Vector3.Lerp(footPoint,W(cx,8.35f,cz),.21f)-Vector3.up*5.7f;
                    Beam(ceramic,basePoint,footPoint+Vector3.up*2.0f,i%2==0?.81f:.54f,6);
                }
                for (int face=0;face<2;face++)
                {
                    int first=face==0?7:3, last=face==0?0:4;
                    var outward=Vector3.right*(face==0?-1:1);
                    Vector3 Node(float y, int point, float distance) => Section(y,point)+outward*distance;
                    var spine=new List<Vector3>();
                    for (int tier=0;tier<=6;tier++)
                    {
                        float y=Mathf.Lerp(foot+1,h+3,tier/6f);
                        float offset=1.7f+3.5f*Mathf.Sin(Mathf.PI*tier/6);
                        var a=Node(y,first,offset);
                        var c=Node(y,last,offset);
                        Vector3 crest=Vector3.Lerp(a,c,tier%2==0?.27f:.73f);
                        spine.Add(crest);
                        Beam(structure,Node(y,first,-.1f),crest,.37f,6);
                        Beam(structure,Node(y,last,-.1f),crest,.37f,6);
                        Beam(ceramic,a,c,.49f,8);
                    }
                    b.Tube(ceramic,spine,.61f,8);
                    b.Tube(brass,spine.ConvertAll(point=>point+outward*.54f),.13f,6);
                    for (int tier=0;tier<6;tier++)
                    {
                        float y=Mathf.Lerp(foot+1,h+3,(tier+.5f)/6);
                        Beam(structure,spine[tier],Node(y,tier%2==0?last:first,-.12f),.21f,6);
                    }
                }
                for (int blade=0;blade<7;blade++)
                {
                    float z=cz+(blade-3)*depth*.11f;
                    Beam(brass,W(cx+skew-width*.25f,h+2.7f,z),W(cx+skew+width*.25f,h+2.7f,z),.13f,6);
                }
                for (int side=-1;side<=1;side+=2)
                {
                    float x=cx+skew+side*width*.23f;
                    Beam(structure,W(x,h+2.7f,cz-depth*.36f),W(x,h+2.7f,cz+depth*.36f),.16f,8);
                    for (int end=-1;end<=1;end+=2)
                        Beam(structure,W(x,h-1.1f,cz+end*depth*.32f),W(x,h+2.7f,cz+end*depth*.32f),.16f,8);
                }
                Box(structure,cx+skew,h+.78f,cz,1.35f,1.6f,.72f);
                Box(structure,cx+skew,h+2.32f,cz,.67f,1.5f,.44f);
                Box(red,cx+skew,h+3.1f,cz,1.1f,.13f,.51f);
            }

            Plaza(185,240);
            LandingCourt(SkylineWest);
            Box(structure,209,-23.5f,0,31,44,17,true);
            Box(ceramic,210,-12,0,36,2.7f,22);
            for(int side=-1;side<=1;side+=2)
            {
                Beam(ceramic,W(193,-25,side*7),W(190,-2,side*19),1.14f,8);
                Beam(brass,W(220,-22,side*8),W(226,-1,side*19),.69f,8);
            }
            Flush("West landing court");

            Plaza(359,418);
            LandingCourt(SkylineEast);
            Box(structure,388,-23.5f,0,38,44,19,true);
            for(int side=-1;side<=1;side+=2)
                Beam(ceramic,W(383,-25,side*8),W(382,-1,side*18),1.10f);
            Flush("East landing court");

            for(int span=0;span<2;span++)
            {
                float a=span==0?240:BoreEast, c=span==0?BoreWest:359;
                Road(a,c,15);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(pavers,(a+c)*.5f,-.49f,side*9.25f,c-a,.98f,3.55f,true);
                    Edge(a,c,side*10.96f,true);
                    for(float x=a+1;x<c-5;x+=6)
                    {
                        Beam(ceramic,W(x,-1.3f,side*7),W(x+4.4f,-4.9f,side*7),.29f,6);
                        Box(brass,x+2.2f,-5,side*7,4.9f,.43f,.59f);
                    }
                }
                Flush("Suspended road span");
            }

            Road(BoreWest,BoreEast,15);
            Box(structure,300,-23.6f,0,45,44,34,true);
            Box(ceramic,300,8.15f,0,47,2.5f,30,true);
            var profile=new Vector2[] {new(-7.30f,.14f),new(-7.31f,3.95f),new(-6.84f,5.31f),new(-5.34f,6.33f),
                new(-2.95f,6.61f),new(0,6.68f),new(2.95f,6.61f),new(5.34f,6.33f),new(6.84f,5.31f),new(7.31f,3.95f),new(7.30f,.14f)};
            Vector3 Profile(float x,int point,float scale=1)
            {
                var p=profile[point];
                return W(x,3.1f+(p.y-3.1f)*scale,p.x*scale);
            }
            for(int bay=0;bay<12;bay++)
            {
                float a=BoreWest+bay*4.08f, c=a+4.08f;
                for(int point=0;point<profile.Length-1;point++)
                {
                    var mat=point==0||point==9?acoustic: point==2||point==7?brass:ceramic;
                    b.QuadW(mat,Profile(c,point),Profile(a,point),Profile(a,point+1),Profile(c,point+1));
                }
                var spine=new List<Vector3>();
                for(int point=0;point<profile.Length;point++) spine.Add(Profile(a,point,.969f));
                b.Tube(bay%3==0?ceramic:structure,spine,bay%3==0?.116f:.081f,8);
                if(bay%3==0)
                {
                    var guide=new List<Vector3>();
                    for(int point=2;point<=8;point++) guide.Add(Profile(a-.15f,point,.957f));
                    b.Tube(warm,guide,.027f,6);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    Box(structure,a+1.98f,2.14f,side*7.16f,3.34f,1.71f,.25f);
                    for(int blade=0;blade<7;blade++)
                        Box(acoustic,a+1.98f,1.55f+blade*.19f,side*6.99f,3.09f,.073f,.14f);
                    Box(cold,a+.63f,1.22f,side*6.98f,.36f,.034f,.092f);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                Box(structure,300,3.45f,side*12.3f,49,6.9f,9.6f,true);
                Box(pavers,300,-.48f,side*7.85f,49,.96f,2.25f);
                for(int bay=0;bay<13;bay++)
                {
                    float x=277+bay*3.7f;
                    Box(structure,x,.26f,side*7.36f,.51f,.51f,.43f);
                    if (bay%3==1)
                    {
                        Box(ivory,x,6.43f,side*2.91f,.56f,.028f,2.2f);
                        WallWash(W(x,6.35f,side*3.14f),Vector3.down,new Color(1,.71f,.45f),13,3550,102);
                    }
                }
                Box(cold,300,6.92f,side*6.1f,49,.035f,.10f);
            }
            foreach (float portal in new[]{275.2f,325.5f})
            {
                var arch=new List<Vector3>();
                for(int point=0;point<profile.Length;point++) arch.Add(Profile(portal,point,1.09f));
                b.Tube(ceramic,arch,.46f,8);
                var trimPath=new List<Vector3>();
                for(int point=1;point<profile.Length-1;point++) trimPath.Add(Profile(portal,point,.999f));
                b.Tube(warm,trimPath,.042f,8);
                float face=portal<300?-1:1;
                Box(structure,portal+face*.62f,7.77f,0,.51f,1.81f,7.4f);
                Sign(W(portal+face*.897f,7.77f,0),Vector3.forward*face,7,1);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int gill=0;gill<10;gill++)
                        Box(gill%3==0?structure:acoustic,portal-face*.25f,.39f+gill*.58f,side*11.1f,1.33f,.24f,5.4f);
                }
            }
            Flush("Habitat transfer tunnel");

            Crown(296,-10.45f,118,29,14,-5.5f);
            Crown(308,11.6f,91,31,16,6.5f);
            Box(structure,298,47.3f,1.0f,15,.7f,30,true);
            Box(ceramic,298,54.1f,1.0f,15.6f,.81f,30.5f,true);
            for (int bay=-5;bay<=5;bay++)
            {
                float z=bay*2.05f;
                Window(b,litWindow[bay%2==0?0:1],W(290.43f,50.7f,z),Vector3.back,1.91f,4.96f,rng.Range(0,8));
                Window(b,litWindow[bay%2==0?1:2],W(305.58f,50.7f,z),Vector3.forward,1.91f,4.96f,rng.Range(0,8));
                Box(brass,290.36f,50.7f,z+1.04f,.14f,6.2f,.08f);
                Box(ceramic,305.63f,50.7f,z+1.04f,.27f,6.2f,.09f);
            }
            Box(ceramic,300,12.9f,.5f,42,.43f,27,true);
            Box(structure,300,8.98f,.5f,43.1f,.28f,27.1f,true);
            for(int section=-5;section<=5;section++)
            {
                float z=section*2.18f;
                Window(b,litWindow[section%2==0?0:3],W(278.39f,10.75f,z),Vector3.back,1.98f,3.10f,rng.Range(0,8));
                Window(b,litWindow[section%2==0?2:1],W(321.65f,10.75f,z),Vector3.forward,1.98f,3.10f,rng.Range(0,8));
                Box(ceramic,278.32f,10.76f,z+1.1f,.23f,3.84f,.119f);
                Box(ceramic,321.72f,10.76f,z+1.1f,.23f,3.84f,.119f);
            }
            Flush("Paired habitat crowns");

            foreach(float center in new[]{216f,382f})
            {
                for (int side=-1;side<=1;side+=2)
                {
                    float z = side*20.9f;
                    Box(structure,center,2.4f,z,17.5f,4.8f,2.55f,true);
                    Box(ceramic,center,4.96f,z-side*.9f,19f,.52f,5.9f);
                    Box(warm,center,4.63f,z-side*3.68f,18.7f,.061f,.15f);
                    float f = z-side*1.29f;
                    if (printTexture)
                    {
                        var a=W(center-4.25f,.81f,f);
                        var c=W(center-1.0f,.81f,f);
                        b.Quad(print,side>0?a:c,side>0?c:a,(side>0?c:a)+Vector3.up*2.13f,(side>0?a:c)+Vector3.up*2.13f,Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
                    }
                    for(int vitrine=-2;vitrine<=2;vitrine++)
                    {
                        if (vitrine==-1) continue;
                        Window(b,litWindow[(vitrine+side+5)%4],W(center+vitrine*3.19f,2.29f,f-side*.035f),Vector3.right*side,2.81f,3.26f,rng.Range(0,8));
                        Box(brass,center+vitrine*3.19f+1.49f,2.29f,f-side*.055f,.14f,3.36f,.14f);
                    }
                    WallWash(W(center,4.52f,z-side*3),new Vector3(0,-.99f,-side*.24f),new Color(1,.71f,.43f),14,2950,110);
                    CoolingPlant(center+5.55f,5.22f,z-side*.6f,side);
                    StreetSound.Add(district,"market",W(center,1.35f,z-side*3),.45f,33,side>0?.92f:1.06f);
                }
                for(int wing=-1;wing<=1;wing+=2)
                {
                    var ribs = new List<Vector3>();
                    for(int k=0;k<=16;k++)
                    {
                        float t=k/16f;
                        ribs.Add(W(center-23+46*t,8.2f+3.4f*Mathf.Sin(t*Mathf.PI),wing*19));
                    }
                    b.Tube(ceramic,ribs,.34f,10);
                    b.Tube(warm,ribs.ConvertAll(p=>p-Vector3.up*.318f),.039f,7);
                    for(int k=0;k<=16;k+=4)
                        Beam(structure,ribs[k],ribs[k]-Vector3.up*(ribs[k].y-SkylineHeight)+Vector3.forward*wing*2,.102f,7);
                }
                Flush("Night markets and pavilion ribs");
            }
            for (int side=-1;side<=1;side+=2)
            {
                Box(structure,301,13.9f,side*25,218,.68f,1.1f);
                Box(cold,301,13.54f,side*25,218,.043f,.27f);
                for(int beam=0;beam<9;beam++)
                    Beam(structure,W(198+beam*25.8f,13.9f,side*25),W(198+beam*25.8f,-1,side*21.7f),.35f,6);
                Flush("Aerial tram guideway");
                var coach = new MeshBuilder();
                coach.Box(structure,new Vector3(-6,-.83f,-1.43f),new Vector3(6,1.02f,1.43f));
                coach.Box(ceramic,new Vector3(-5.7f,1.00f,-1.29f),new Vector3(5.7f,1.34f,1.29f));
                coach.Box(brass,new Vector3(-5.98f,-.65f,-1.47f),new Vector3(5.98f,-.55f,1.47f));
                for(int row=-1;row<=1;row+=2)
                for(int win=-3;win<=3;win++)
                {
                    float x=win*1.46f;
                    Window(coach,litWindow[win%2==0?0:1],new Vector3(x,.18f,row*1.47f),Vector3.right*-row,1.14f,.88f,rng.Range(0,8));
                }
                coach.Box(warm,new Vector3(-6.03f,.25f,-.90f),new Vector3(-5.99f,.39f,.90f));
                coach.Box(ivory,new Vector3(5.99f,.17f,-.88f),new Vector3(6.03f,.32f,.88f));
                var shuttle = coach.Bake("Glassline shuttle",district);
                shuttle.GetComponent<MeshRenderer>().rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicTransform;
                var motion=shuttle.AddComponent<SkylineShuttle>();
                motion.Side=side;
                StreetSound.Add(shuttle.transform,"rail",Vector3.zero,.42f,63,.88f);
            }
            var inversion=new GameObject("Cloud inversion below Glassline");
            inversion.transform.SetParent(district,false);
            inversion.transform.position=new Vector3(299,28,126);
            var fog=inversion.AddComponent<LocalVolumetricFog>();
            var density=fog.parameters;
            density.size=new Vector3(337,23,177);
            density.positiveFade=new Vector3(.45f,.72f,.43f);
            density.negativeFade=new Vector3(.45f,.57f,.43f);
            density.albedo=new Color(.61f,.72f,.77f);
            density.meanFreePath=36;
            density.distanceFadeStart=190;
            density.distanceFadeEnd=360;
            fog.parameters=density;
            Debug.Log("[Glassline] two landing courts and transfer tunnel assembled");
        }

        public void PopulateSkyline(Peds people)
        {
            if (!HasSkyline) return;
            var rng = new Rng(42911);
            for(int plaza=0;plaza<2;plaza++)
            for(int side=-1;side<=1;side+=2)
            for(int k=0;k<10;k++)
            {
                float x = plaza==0?189:363, z=SkylineZ+side*10.3f;
                float along = rng.Range(1f,44f);
                var at = new Vector3(x+along,SkylineHeight,z+side*rng.Range(-.3f,.35f));
                var direction = k%2==0 ? Vector3.right : Vector3.left;
                var ped=people.Spawn(Peds.Walkers[rng.Range(0,Peds.Walkers.Length)],at,Quaternion.LookRotation(direction));
                if(k>=6){ ped.clip=k%2==0?"Talk":"Idle"; continue; }
                var start=new Vector3(x,SkylineHeight,at.z);
                var end=start+Vector3.right*46;
                if(k%2!=0)(start,end)=(end,start);
                ped.path=new[]{start,end,end+Vector3.forward*side*2.8f,start+Vector3.forward*side*2.8f};
                ped.seg=0;ped.s=k%2==0?along:46-along;ped.speed=rng.Range(.85f,1.38f);
                ped.walker=true;ped.clip="Walk";
            }
        }
    }

    public sealed class SkylineShuttle : MonoBehaviour
    {
        public int Side;
        float phase;
        void Update()
        {
            float position=Mathf.PingPong((phase+=Time.deltaTime)*11+Side*38,211);
            float old=Mathf.PingPong((phase-Time.deltaTime)*11+Side*38,211);
            transform.SetPositionAndRotation(new Vector3(196+position,City.SkylineHeight+15.43f,City.SkylineZ+Side*25),
                Quaternion.Euler(0,position>=old?0:180,0));
        }
    }
}
