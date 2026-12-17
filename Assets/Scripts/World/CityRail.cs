using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>
    /// The elevated line: a concrete viaduct on portal frames over one avenue each way, lit parapets, catenary masts,
    /// and trains with lit carriages sliding over the traffic. Layers the street: cars below, trains above, flyers higher.
    /// </summary>
    public partial class City
    {
        public readonly List<Train> trains = new();
        public readonly List<(Vector3 center,Vector3 edge,Vector3 along)> platforms=new();
        Material coachGlass;
        public Material RailGlass()
        {
            if(!coachGlass)
            {
                coachGlass=new Material(M("Sign"));
                coachGlass.SetTexture("_BaseColorMap",Texture2D.whiteTexture);
                coachGlass.SetTexture("_EmissiveColorMap",Texture2D.whiteTexture);
                coachGlass.SetColor("_EmissiveColor",new Color(3.2f,5.6f,6.4f));
            }
            return coachGlass;
        }
        const float RailY = 12f;

        void BuildRail()
        {
            int lx=2,lz=3;
            Viaduct(new Vector3(7*P,0,-140),new Vector3(7*P,0,SizeZ+140),Vector3.forward);
            Viaduct(new Vector3(-140,0,6*P),new Vector3(SizeX+140,0,6*P),Vector3.right,true);
            Viaduct(new Vector3(lx * P, 0, -140), new Vector3(lx * P, 0, SizeZ + 140), Vector3.forward);
            Viaduct(new Vector3(-140, 0, lz * P), new Vector3(SizeX + 140, 0, lz * P), Vector3.right, true);
        }

        void Viaduct(Vector3 a, Vector3 b, Vector3 dir, bool crossing = false)
        {
            var mb = new MeshBuilder(); var side = new Vector3(dir.z, 0, -dir.x);
            var con = M("Wall_concrete"); var trim = M("Trim"); var metal = M("Metal");
            float len = Vector3.Distance(a, b); float y = RailY + (crossing ? 10f : 0);   // the cross line rides over the other
            const float half = 4.6f;
            // deck: a box girder with a dark underside, parapets, sleepers and two rails
            Box(mb, con, a + side * -half + Vector3.up * (y - 1.6f), b + side * half + Vector3.up * y);
            Box(mb, trim, a + side * -half + Vector3.up * y, a + side * (-half + .3f) + Vector3.up * (y + 1.2f) + dir * len);
            Box(mb, trim, a + side * (half - .3f) + Vector3.up * y, a + side * half + Vector3.up * (y + 1.2f) + dir * len);
            foreach (float o in new[] { -2.1f, 2.1f })
                foreach (float rr in new[] { -.72f, .72f })
                    Box(mb, metal, a + side * (o + rr - .04f) + Vector3.up * y, a + side * (o + rr + .04f) + Vector3.up * (y + .18f) + dir * len);
            // lit strips under the parapet copings: two lines of light running across the city
            var strip = M(crossing ? "LampCool" : "Lantern");
            foreach (float o in new[] { -half - .02f, half - .02f }) Box(mb, strip, a + side * o + Vector3.up * (y - .35f), a + side * (o + .04f) + Vector3.up * (y - .27f) + dir * len);
            // portal frames on the kerbs every ~26 m, avoiding the junctions and the lamp posts
            float along0 = Vector3.Dot(a, dir); int pi = 0;
            for (int j = -2; j < Mathf.Max(nx, nz) + 3; j++) foreach (float off in new[] { 28f, 54f })
            {
                float s = j * P + off - along0; if (s < 2 || s > len - 2) continue;
                var p = a + dir * s; pi++;
                foreach (float o in new[] { -(Road + .5f), Road + .5f })
                {
                    var c = p + side * o; Box(mb, con, c - side * .45f - dir * .55f, c + side * .45f + dir * .55f + Vector3.up * (y - 1.6f));
                    var go = new GameObject("Pier"); go.layer = 10; go.transform.SetParent(root, false); go.transform.position = c + Vector3.up * ((y-1.6f) / 2);
                    var bc = go.AddComponent<BoxCollider>(); bc.size = Abs(side)*.9f + Abs(dir)*1.1f + Vector3.up*(y-1.6f);
                }
                Box(mb, con, p + side * -(Road + 1f) + Vector3.up * (y - 2.6f) - dir * .6f, p + side * (Road + 1f) + Vector3.up * (y - 1.6f) + dir * .6f);   // cross beam
                // catenary mast with an arm over both tracks
                var mp = p + side * (half - .5f) + Vector3.up * y;
                mb.Tube(metal, new[] { mp, mp + Vector3.up * 5.6f }, .09f, 5);
                mb.Tube(metal, new[] { mp + Vector3.up * 5.2f, mp + Vector3.up * 5.2f - side * 8.2f }, .05f, 4);
                // pier lights washing the columns: warm pools under the line
                if (pi % 2 == 0 && InBounds(p)) WallWash(p + Vector3.up * (y - 2.8f), Vector3.down, new Color(1f, .6f, .32f), 16, 6000, 130);
            }
            // overhead wire
            foreach (float o in new[] { -2.1f, 2.1f }) Box(mb, M("Cable"), a + side * (o - .01f) + Vector3.up * (y + 5.15f), a + side * (o + .01f) + Vector3.up * (y + 5.17f) + dir * len);
            foreach(float stop in new[]{P*1.5f,P*4.5f,P*7.5f})
            {
                var at=a+dir*(stop-along0)+Vector3.up*y;
                for(int sideIndex=-1;sideIndex<=1;sideIndex+=2)
                {
                    var edge=side*sideIndex;
                    platforms.Add((at+edge*5.32f+Vector3.up*.846f,edge,dir));
                    void Slab(Material mat,float x,float h,float z,float w,float height,float length)
                    {
                        var mid=at+edge*x+Vector3.up*h+dir*z;
                        var extent=Abs(edge)*w+Vector3.up*height+Abs(dir)*length;
                        mb.Box(mat,mid-extent,mid+extent);
                    }
                    Slab(trim,5.18f,.4f,0,1.25f,.43f,27);
                    for(int label=-1;label<=1;label++)
                    {
                        float z=label*17;
                        Slab(metal,5.38f,4.72f,z,1,.41f,.068f);
                        Slab(metal,5.38f,5.34f,z,.045f,.33f,.042f);
                        for(int digit=0;digit<(crossing?2:1);digit++)
                            Slab(strip,4.74f+digit*.14f,4.72f,z,.036f,.237f,.075f);
                        Slab(strip,5.56f,4.72f,z,.42f,.037f,.075f);
                    }
                    Slab(metal,5.1f,5.74f,0,1.7f,.095f,27);
                    Slab(strip,5.8f,5.618f,0,.042f,.024f,26.86f);
                    Slab(M("PaintYellow"),4.8f,.846f,0,.094f,.012f,26.94f);
                    for(int u=-24;u<=24;u+=6)
                    {
                        Slab(metal,6.21f,3.21f,u,.088f,2.41f,.12f);
                        Slab(metal,6.21f,1.39f,u,.065f,.056f,3);
                        Slab(strip,6.32f,4.86f,u,.025f,.28f,.038f);
                        if(u%12==0) Slab(M("Wood"),5.91f,1.1f,u,.26f,.1f,1.38f);
                    }
                    var extra=new GameObject("Platform");extra.transform.SetParent(root,false);extra.layer=10;
                    AddBox(extra,at+edge*5.18f+Vector3.up*.4f,Abs(edge)*2.5f+Vector3.up*.86f+Abs(dir)*54);
                    AddBox(extra,at+edge*5.1f+Vector3.up*5.74f,Abs(edge)*3.4f+Vector3.up*.2f+Abs(dir)*54);
                }
            }
            var deck = mb.Bake("Viaduct", root); deck.layer = 10;
            var col = new GameObject("ViaductDeck"); col.layer = 10; col.transform.SetParent(root, false); col.transform.position = (a + b) / 2 + Vector3.up * (y - .8f);
            col.transform.rotation = Quaternion.LookRotation(dir); var dbc = col.AddComponent<BoxCollider>(); dbc.size = new Vector3(half * 2, 1.6f, len);
            foreach(int edge in new[]{-1,1})
            {
                var rail=col.AddComponent<BoxCollider>();
                rail.center=new Vector3(edge*(half-.15f),1.4f,0);
                rail.size=new Vector3(.3f,1.2f,len);
            }
            // trains, one per track, opposite directions
            for (int k = 0; k < 2; k++)
            {
                var t = Train.Create(this, a + side * (k == 0 ? -2.1f : 2.1f) + Vector3.up * (y + .2f), dir * (k == 0 ? 1 : -1), len, r.Range(0f, len), crossing);
                trains.Add(t);
            }
        }
    }

    /// <summary>A three-car train with lit windows, gliding along a viaduct and wrapping around beyond the city.</summary>
    public class Train : MonoBehaviour
    {
        Vector3 start, dir; float len, s, speed, dwell, destination;
        void NextStop()
        {
            destination=140+City.P*1.5f+25;
            while(destination<=s+.01f) destination+=City.P*3;
            if(destination>len-80) destination=len+140+City.P*1.5f+25;
        }
        public static Train Create(City c, Vector3 lineStart, Vector3 dir, float len, float s0, bool alt)
        {
            var go = new GameObject("Train"); go.layer = 9; go.transform.SetParent(c.transform, false);
            var t = go.AddComponent<Train>(); t.dir = dir; t.len = len; t.s = s0; t.speed = 20; t.NextStop();
            StreetSound.Add(go.transform, "rail", new Vector3(0, -.5f, 0), .55f, 74, .91f + Mathf.Repeat(s0, 18) * .01f);
            t.start = dir.x + dir.z > 0 ? lineStart : lineStart - dir * len;
            var mb = new MeshBuilder();
            var body = Mats.City("TrainBody"); var win=c.RailGlass(); var winW=win; var dark = Mats.City("Dark"); var band = Mats.City(alt ? "LampCool" : "Lantern");
            var shell=Mats.City("Curtain");var steel=Mats.City("Frame");
            // Three articulated carriages. Nose and tail are lofted from the same oval sections.
            for(int k=0;k<3;k++)
            {
                float front=-k*16.6f, rear=front-16;
                Vector3 Section(int index,float z,float sx,float sy,float drop)
                {
                    float a=index*Mathf.PI/16;
                    float Curve(float v)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),.52f);
                    return new(1.48f*sx*Curve(Mathf.Sin(a)),1.85f-drop+1.56f*sy*Curve(Mathf.Cos(a)),z);
                }
                var sections=new List<(float z,float x,float y,float d)>();
                if(k==2)sections.AddRange(new (float,float,float,float)[]{(rear-2.76f,.01f,.01f,.55f),(rear-2.62f,.65f,.22f,.54f),(rear-2.14f,.9f,.52f,.43f),(rear-1.21f,.99f,.86f,.18f)});
                sections.Add((rear,1,1,0));sections.Add((front,1,1,0));
                if(k==0)sections.AddRange(new (float,float,float,float)[]{(front+1.21f,.99f,.86f,.18f),(front+2.14f,.9f,.52f,.43f),(front+2.62f,.65f,.22f,.54f),(front+2.76f,.01f,.01f,.55f)});
                Vector3 At(int a,int q){var t0=sections[q];return Section(a,t0.z,t0.x,t0.y,t0.d);}
                for(int q=1;q<sections.Count;q++) for(int a=0;a<32;a++)
                {
                    bool nose=sections[q].z>front||sections[q-1].z<rear;
                    int ix=a<16?a:31-a;
                    var m=ix>=12?dark:ix>=5&&ix<=8||nose&&ix<6?shell:ix==10?steel:body;
                    mb.QuadW(m,At(a,q-1),At(a+1,q-1),At(a+1,q),At(a,q));
                }
                if(k>0)mb.Box(dark,new(-1.32f,.53f,front-.03f),new(1.32f,3.17f,front+.64f));
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 P(float x,float y,float z)=>new(side*x,y,z);
                    void Trim(Material m,float x,float y,float z,float dx,float dy,float dz)
                    {
                        var p=P(x,y,z);var size=new Vector3(dx,dy,dz);mb.Box(m,p-size,p+size);
                    }
                    Trim(band,1.475f,1.28f,rear+8,.022f,.028f,7.97f);
                    for(int u=0;u<8;u++)
                    {
                        float mid=rear+1+2*u;
                        bool door=u==1||u==6;
                        if(door)
                        {
                            Trim(steel,1.481f,1.74f,mid,.026f,1.08f,.81f);
                            Trim(dark,1.516f,1.74f,mid,.012f,1.08f,.018f);
                            Trim(band,1.512f,2.79f,mid,.014f,.03f,.61f);
                        }
                        float x=door?1.524f:1.489f;
                        var window=P(x,2.095f,mid);var up=Vector3.up*.472f;var across=Vector3.forward*(side*(door?.613f:.828f));
                        float tx=((k+u)%4)*.25f+.01f,ty=.51f+.25f*(u%2);
                        mb.Quad(u%3==1?winW:win,window-across-up,window+across-up,window+across+up,window-across+up,
                            new(tx,ty),new(tx+.23f,ty),new(tx+.23f,ty+.23f),new(tx,ty+.23f));
                        Trim(dark,x+.014f,2.095f,mid,.011f,.49f,door?.035f:.014f);
                        Trim(steel,x+.015f,2.41f,mid,.007f,.012f,.61f);
                        Trim(steel,x+.015f,2.15f,mid-.42f,.007f,.41f,.013f);
                        if(!door && (k+u+side)%3!=0)
                        {
                            float h=1.93f+.15f*((u+k)%2);
                            float offset=u%2==0?.34f:-.26f;
                            mb.Oval(dark,side*(x+.012f),h,-mid-offset,.018f,.123f,.108f);
                            mb.Oval(dark,side*(x+.011f),1.727f,-mid-offset,.017f,.148f,.227f);
                            Trim(dark,x+.01f,(h+1.79f)*.5f,mid+offset,.011f,(h-1.79f)*.5f,.055f);
                        }
                    }
                    if(k!=1)
                    {
                        float z=k==0?front:rear,sg=k==0?1:-1;
                        mb.Tube(k==0?Mats.City("LampCool"):Mats.City("Aircraft"),new[]{P(.13f,1.44f,z+sg*2.757f),P(.83f,1.44f,z+sg*2.71f),P(1.34f,1.46f,z+sg*2.12f),P(1.48f,1.5f,z+sg*.4f)},.052f,8);
                    }
                }
                for(int u=0;u<12;u++)
                    mb.Box(steel,new(-.68f,3.39f,rear+6+u*.23f),new(.68f,3.48f,rear+6.12f+u*.23f));
            }
            for(int j=0;j<3;j++)
            {
                float z=-j*16.6f;
                foreach(float location in new[]{z-2.4f,z-13.6f})
                {
                    mb.Box(dark,new(-1.12f,-.015f,location-1.07f),new(1.12f,.47f,location+1.07f));
                    foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
                    {
                        var center=new Vector3(sx*.72f,.274f,location+sz*.64f);
                        mb.Tube(steel,new[]{center-Vector3.right*.11f,center+Vector3.right*.11f},.292f,16);
                    }
                }
            }
            var g = mb.Bake("Cars", go.transform, false);
            for (int k = 0; k < 2; k++)
            {
                var lg = new GameObject("TrainLight"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0, 2.2f, -8 - k * 32);
                var l = lg.AddComponent<Light>(); lg.AddHDLight(LightType.Point); l.type = LightType.Point; l.color = new Color(.75f, .85f, 1f); l.lightUnit = LightUnit.Lumen; l.intensity = 6000; l.range = 22; l.shadows = LightShadows.None;
                var hd = lg.GetComponent<HDAdditionalLightData>(); hd.fadeDistance = 300; hd.volumetricDimmer = 0;
            }
            t.Place(); return t;
        }
        void Place() { transform.SetPositionAndRotation(start + dir * Mathf.Repeat(s, len), Quaternion.LookRotation(dir)); }
        void Update()
        {
            float dt=Time.deltaTime;
            if(dwell>0){dwell-=dt;return;}
            float left=destination-s;
            speed=Mathf.MoveTowards(speed,Mathf.Min(25,Mathf.Sqrt(Mathf.Max(0,6*left))),dt*3.2f);
            s+=dt*speed;
            if(s>=destination-.025f){s=destination;speed=0;dwell=5.4f;Sfx.PlayAt("chime",transform.position-dir*24,.35f,.76f,54);NextStop();}
            if(s>=len){s-=len;destination-=len;}
            Place();
        }
    }
}
