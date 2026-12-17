using UnityEngine;
using System.IO;
using System.Collections.Generic;

namespace NightShift
{
    public partial class City
    {
        Material line;
        Texture2D diagram;
        readonly Dictionary<Vector2Int,(Vector3 center,float radius)> peaks = new();
        readonly List<Transform> rotors = new();
        Material Accent => M(Th.key switch {
            "drowned"=>"Beacon", "spire"=>"LampCool", "stacks"=>"Aircraft",
            "orchard"=>"LanternW", _=>"Lantern" });

        void Transit()
        {
            int id = System.Array.IndexOf(Themes, Th);
            var path = Path.Combine(Application.streamingAssetsPath, "Line"+id+".png");
            if (!File.Exists(path)) return;
            diagram = new Texture2D(2,2,TextureFormat.RGBA32,true);
            if (!diagram.LoadImage(File.ReadAllBytes(path))) return;
            diagram.wrapMode = TextureWrapMode.Clamp;
            line = new Material(M("Sign"));
            line.SetTexture("_BaseColorMap",diagram);
            line.SetTexture("_EmissiveColorMap",diagram);
            line.SetColor("_EmissiveColor",Color.white*7f);
        }

        // Double-sided enamel light boxes suspended above pedestrian clearance.
        void Stop(MeshBuilder b, Vector3 pole, Vector3 along, Vector3 inward)
        {
            if (!line) return;
            var center = pole + inward*.99f + Vector3.up*4.35f;
            void Panel(Material mat, Vector3 c, float w, float h, float d)
            {
                var half = Abs(inward)*w + Vector3.up*h + Abs(along)*d;
                b.Box(mat,c-half,c+half);
            }
            Panel(M("Metal"),center,.805f,1.055f,.095f);
            foreach(int side in new[]{-1,1})
            {
                var c = center + along*(side*.101f);
                var x = Vector3.Cross(along*side,Vector3.up)*.75f;
                b.Quad(line,c-x-Vector3.up,c+x-Vector3.up,c+x+Vector3.up,c-x+Vector3.up,
                    Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
                Panel(M("Frame"),center+Vector3.up*(side*1.11f)-inward*.1f,.98f,.052f,.135f);
            }
            Panel(Accent,center+inward*.817f,.018f,1.02f,.072f);
            b.Tube(M("Frame"),new[]{pole+Vector3.up*6.35f,center+inward*.65f+Vector3.up*1.16f},.034f);
        }

        // Rear elevations face into the block and become visible above the low courtyards.
        void CourtWindows(MeshBuilder b,Vector3 lo,Vector3 hi,Vector3 street)
        {
            if(hi.y<18) return;
            Vector3 face=-street, right=Vector3.Cross(face,Vector3.up), delta=hi-lo;
            float width=Mathf.Abs(Vector3.Dot(delta,right));
            Vector3 origin=(lo+hi)*.5f+face*(.035f+Mathf.Abs(Vector3.Dot(delta,face))*.5f);
            origin.y=0;
            int bays=Mathf.Max(1,Mathf.FloorToInt((width-1)/3));
            int seed=Mathf.RoundToInt(origin.x*31+origin.z*73);
            var frame=M("Frame"); var metal=M("Metal");
            Vector3 At(float x,float y,float d=0)=>origin+right*x+Vector3.up*y+face*d;
            float bottom=Mathf.Max(10.8f,lo.y);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*(width*.5f-.36f);
                b.Tube(frame,new[]{At(x,bottom,.08f),At(x,hi.y-.4f,.08f),At(x,hi.y-.15f,-.15f)},.105f,6);
            }
            for(int level=0;bottom+3.1f+level*3.2f<=hi.y+.05f;level++)
            {
                float y=bottom+level*3.2f;
                if(level%3==0) Box(b,metal,At(-width*.5f,y,-.06f),At(width*.5f,y+.16f,.21f));
                for(int j=0;j<bays;j++)
                {
                    int code=(seed+j*97+level*53+j*level*11)&255;
                    float x=((j+.5f)/bays-.5f)*(width-1.4f);
                    if(code%9==0) continue;
                    float w=Mathf.Min(1.09f,(width-1.4f)/bays*.38f);
                    var mat=M(code%5<2?"Curtain":code%7==0?"WinLitWarm":"WinDim");
                    int tile=code%16;
                    b.Quad(mat,At(x-w,y+.85f),At(x+w,y+.85f),At(x+w,y+2.65f),At(x-w,y+2.65f),
                        Atlas(tile,Vector2.zero),Atlas(tile,Vector2.right),Atlas(tile,Vector2.one),Atlas(tile,Vector2.up));
                    if(code%4==0) Box(b,frame,At(x-w-.1f,y+.73f,-.04f),At(x+w+.1f,y+.84f,.17f));
                    b.QuadW(metal,At(x-.04f,y+.84f,.02f),At(x+.04f,y+.84f,.02f),
                        At(x+.04f,y+2.66f,.02f),At(x-.04f,y+2.66f,.02f));
                }
            }
        }

        void RecordRoof(Vector3 lo, Vector3 hi, float height)
        {
            var p = (lo+hi)*.5f; p.y=height;
            var key = new Vector2Int(Mathf.FloorToInt(p.x/P),Mathf.FloorToInt(p.z/P));
            float radius = Mathf.Min(hi.x-lo.x,hi.z-lo.z)*.42f;
            if (radius<3 || (key.x+key.y*2)%3!=0 || (p-SpireCenter).sqrMagnitude<1) return;
            if (!peaks.TryGetValue(key,out var old) || old.center.y<height)
                peaks[key]=(p,Mathf.Min(radius,6.5f));
        }

        // A district's old weather stations still turn above its highest roofs.
        void WeatherStations()
        {
            var steel=M("Frame"); var glow=Accent;
            foreach(var roof in peaks.Values)
            {
                float R=roof.radius;
                var mount=new MeshBuilder(); var wheel=new MeshBuilder();
                Vector3 V(float angle,float radius,float h) =>
                    new Vector3(Mathf.Sin(angle)*radius,h,Mathf.Cos(angle)*radius);
                void Ring(MeshBuilder mesh,Material m,float y,float radius,float thickness)
                {
                    var points=new Vector3[49];
                    for(int j=0;j<=48;j++) points[j]=V(j*Mathf.PI/24,radius,y);
                    mesh.Tube(m,points,thickness,8);
                }
                float deck=8+R;
                for(int j=0;j<6;j++)
                {
                    float a=j*Mathf.PI/3;
                    mount.Tube(steel,new[]{V(a,R*.76f,0),V(a,R*.37f,deck-3),V(a,R*.65f,deck)},.14f,8);
                    mount.Tube(steel,new[]{V(a,R*.76f,1),V(a+Mathf.PI/3,R*.37f,deck-3)},.067f);
                    mount.Tube(steel,new[]{V(a,R*.65f,deck),Vector3.up*deck},.11f);
                }
                Ring(mount,steel,deck,R*.65f,.21f);
                Ring(mount,glow,deck+.24f,R*.65f,.045f);
                Ring(mount,steel,deck-3,R*.38f,.18f);
                mount.Tube(M("Metal"),new[]{Vector3.zero,Vector3.up*(deck+R*2.7f)},.23f,10);
                mount.Tube(M("Aircraft"),new[]{Vector3.up*(deck+R*2.7f),Vector3.up*(deck+R*2.7f+.38f)},.12f);
                var stand=mount.Bake("Weather station",root);
                stand.transform.localPosition=roof.center;
                stationMeshes.Add(stand.GetComponent<MeshFilter>().sharedMesh);
                int count=Th.key switch {"orchard"=>9,"stacks"=>6,"drowned"=>3,"spire"=>5,_=>12};
                for(int j=0;j<count;j++)
                {
                    float angle=j*Mathf.PI*2/count;
                    var edge=new Vector3[21]; var back=new Vector3[21];
                    for(int k=0;k<=20;k++)
                    {
                        float t=k/20f, bow=Mathf.Sin(Mathf.PI*t);
                        float radius=Th.key switch {
                            "lantern"=>.23f+.77f*Mathf.Pow(bow,.6f),
                            "orchard"=>.12f+.94f*Mathf.Sin(t*2.05f),
                            "stacks"=>.74f-.52f*t,
                            "drowned"=>.57f+.35f*Mathf.Sin(t*6.28f),
                            _=>.12f+.76f*(1-t)*(1-t) };
                        float twist=Th.key switch {"spire"=>2.4f,"drowned"=>4.2f,"orchard"=>.72f,_=>0};
                        float h=t*(Th.key=="stacks" ? (j%2==0?2.55f:1.65f) : 2f);
                        float span=Th.key=="orchard"?.31f:.095f;
                        edge[k]=V(angle+t*twist-span*bow,radius*R,h*R);
                        back[k]=V(angle+t*twist+span*bow,radius*R,h*R);
                        if(k>0 && Th.key!="drowned")
                        {
                            wheel.QuadW(M("Curtain"),edge[k-1],back[k-1],back[k],edge[k]);
                            wheel.QuadW(M("Curtain"),edge[k],back[k],back[k-1],edge[k-1]);
                        }
                    }
                    wheel.Tube(glow,edge,.046f,6);
                    wheel.Tube(steel,back,.093f,8);
                    wheel.Tube(steel,new[]{Vector3.zero,edge[0]},.095f);
                }
                if(Th.key=="lantern" || Th.key=="drowned")
                    Ring(wheel,steel,2*R,R*(Th.key=="lantern"?.23f:.57f),.13f);
                var rotor=wheel.Bake("Wind vanes",root,false);
                rotor.transform.localPosition=roof.center+Vector3.up*(deck+.45f);
                rotor.GetComponent<MeshRenderer>().rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;
                stationMeshes.Add(rotor.GetComponent<MeshFilter>().sharedMesh);
                rotors.Add(rotor.transform);
            }
        }

        static bool Persistent(Object o)
        {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.IsPersistent(o);
#else
            return false;
#endif
        }
        void OnDestroy()
        {
            foreach (var material in skylineMaterials) if (material && !Persistent(material)) Destroy(material);
            foreach(var mesh in generated)if(mesh && !Persistent(mesh))Destroy(mesh);
            foreach(var silk in paper)Destroy(silk);
            if(coachGlass) Destroy(coachGlass);
            if(retail) Destroy(retail); if(atlas) Destroy(atlas);
            if (line) Destroy(line);
            if (diagram) Destroy(diagram);
            foreach (var part in stationMeshes) if (part) Destroy(part);
        }
        readonly List<Mesh> stationMeshes = new();

        void LateUpdate()
        {
            UpdateLighting();RefreshScenery();Campaigns();Swim();
            for(int i=0;i<rotors.Count;i++)
                rotors[i].localRotation=Quaternion.Euler(0,Time.time*(2.5f+i%5)+i*47,0);
        }
    }
}
