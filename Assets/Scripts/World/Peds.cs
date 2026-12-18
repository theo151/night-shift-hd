using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// People from the block-character kit (chars.nsm, one shared rig, meshes named "kind__part"): walkers circling the
    /// blocks on the sidewalks, idlers loitering at shopfronts, and passengers waving for a cab. Animation is the rig's
    /// own clips (Walk, Idle, Talk, Wave, Lean, Shrug, Knock) sampled onto the bone transforms.
    /// </summary>
    public partial class Peds : MonoBehaviour
    {
        public static Peds I;
        public class Ped
        {
            public Transform t; public Transform[] bones; public string clip = "Idle"; public float time, rate = 1;
            public Vector3[] path; public int seg; public float s, speed; public bool walker; public string kind;
            public Ped friend; public float wait, pause, next, sociability; public int localId; public Vector3 destination; public bool bound; public int stop; public bool local; public Quaternion rest; public float phase;
            public Transform gaze,lids; public float turn; public Transform shade; public Quaternion tilt;
            public bool down; public float downT; public Rigidbody rb; public float ground = float.NaN; public HumanAnim human; public Vector3 lastPos; public float vs, lastT;
        }
        readonly List<Ped> peds = new(); Nsm nsm; Rng r; City city; int spawned;
        readonly Dictionary<string, GameObject> templates = new(); Transform tplRoot;
        public static readonly string[] Walkers = { "pedA", "pedB", "pedC", "pedD", "pedE", "pedF" };
        public static readonly string[] Passengers = { "kiki", "juno", "fence", "vip", "exec", "monk", "android", "guard", "inspector", "moss", "pedA", "pedC", "pedE" };
        const float Scale = .985f;

        public static Peds Create(City c, int walkers, int idlers) { var go = new GameObject("Peds"); I = go.AddComponent<Peds>(); I.Build(c, walkers, idlers); I.Wardens(c, 6); return I; }

        /// <summary>Halcyon's wardens: armoured guards standing in pairs on street corners. They count as eyes: a
        /// pedestrian hit in a warden's sight is witnessed.</summary>
        public readonly List<Transform> wardens = new();
        void Wardens(City c, int pairs)
        {
            bool kit = Resources.Load<GameObject>("Cast/CyborgRigged") && Resources.Load<GameObject>("Cast/AndroidRigged");
            if (!kit && !Resources.Load<GameObject>("Cast/Guard")) return;
            var rr = new Rng(c.nx * 977 + c.nz * 31 + pairs);
            for (int k = 0; k < pairs; k++)
            {
                int i = rr.Range(1, c.nx - 1), j = rr.Range(1, c.nz - 1); if (new Vector2Int(i, j) == City.DepotBlock || City.Reserved(i, j)) continue;
                float sx = rr.Chance(.5f) ? 1 : -1, sz = rr.Chance(.5f) ? 1 : -1;
                var corner = new Vector3(i * City.P + sx * (City.Road + 1.4f), City.Kerb, j * City.P + sz * (City.Road + 1.4f));
                float face = Mathf.Atan2(-sx, -sz) * Mathf.Rad2Deg;
                for (int g = 0; g < 2; g++)
                {
                    var p = corner + new Vector3(g * sx * 1.3f, 0, -g * sz * .9f);
                    if (Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var hit, 6, ~(1 << 11 | 1 << 2 | 1 << 8), QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
                    var w = CastActor(kit ? (g == 0 ? "CyborgRigged" : "AndroidRigged") : "Guard", k * 7 + g, "Guard", p, face + (g == 0 ? -15 : 20), transform);
                    if (w) { w.name = "Halcyon warden"; wardens.Add(w.transform); }
                }
            }
        }

        GameObject Template(string kind)
        {
            if (templates.TryGetValue(kind, out var t) && t) return t;
            if (tplRoot == null) { var g = new GameObject("[ped templates]"); g.SetActive(false); g.transform.SetParent(transform); tplRoot = g.transform; }
            t = nsm.Spawn("Puppets", tplRoot); t.name = kind;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) DestroyImmediate(mf.gameObject);
            Tailor(t,kind);
            templates[kind] = t; return t;
        }

        public Ped Spawn(string kind, Vector3 pos, Quaternion rot, bool solid = true)
        {
            Ped p; GameObject go;
            if (Humans)
            {
                // a scanned person with motion-captured movement
                go = HumanBody(kind, spawned++, out var head); go.transform.SetPositionAndRotation(pos, rot);
                p = new Ped { t = go.transform, bones = new Transform[0], gaze = head ? head : go.transform, lids = null, kind = kind, time = r.Range(0f, 5f), human = go.GetComponent<HumanAnim>() };
            }
            else
            {
                go = Instantiate(Template(kind), transform); go.name = kind;
                go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = Vector3.one * Scale;
                var map = new Dictionary<string, Transform>(); foreach (var tr in go.GetComponentsInChildren<Transform>(true)) map[tr.name] = tr;
                var clip = nsm.clips["Idle"]; var bones = new Transform[clip.bones.Length];
                for (int i = 0; i < bones.Length; i++) map.TryGetValue(clip.bones[i], out bones[i]);
                p = new Ped { t = go.transform, bones = bones, gaze=map["head"], lids=map.TryGetValue("Lids",out var lids)?lids:null, kind = kind, time = r.Range(0f, 5f) };
            }
            foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 11;
            foreach (var mr in go.GetComponentsInChildren<Renderer>(true)) { mr.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off; mr.motionVectorGenerationMode = MotionVectorGenerationMode.Object; }   // per-object motion vectors: TAA must not smear the moving parts   // hundreds of moving parts: keep them out of the RT scene
            if (solid)
            {
                var cap = go.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0, 1.0f, 0); cap.height = 2.0f; cap.radius = .32f;
                p.rb = go.AddComponent<Rigidbody>();
                p.rb.isKinematic = true; p.rb.mass = 75; p.rb.interpolation = RigidbodyInterpolation.None;   // moved by hand while kinematic: interpolation would fight every frame and shake the body
                go.AddComponent<PedBody>().ped = p;
            }
            var lod=go.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.014f,go.GetComponentsInChildren<Renderer>(true))});lod.RecalculateBounds();
            go.SetActive(true);
            Ground(p); peds.Add(p); if (!solid) Loose.Add(p); return p;
        }
        static readonly int GroundMask = ~((1 << 11) | (1 << 2));
        /// <summary>Puts a standing or walking figure's feet on the first solid surface under its hips.</summary>
        static void Ground(Ped p)
        {
            var o = p.t.position + Vector3.up * 1.1f;
            if (Physics.Raycast(o, Vector3.down, out var hit, 2.6f, GroundMask, QueryTriggerInteraction.Ignore) && !hit.collider.attachedRigidbody) { p.ground = hit.point.y; var q = p.t.position; q.y = hit.point.y; p.t.position = q; }
        }
        public void Remove(Ped p) { peds.Remove(p); Loose.Remove(p); if (p.t != null) Destroy(p.t.gameObject); }
        /// <summary>People with no collider (event actors, waiting fares): traffic watches for them by position instead.</summary>
        public static readonly List<Ped> Loose = new();

        static readonly Color[] coats = {
            new(.085f,.22f,.245f), new(.48f,.14f,.076f), new(.17f,.12f,.29f),
            new(.54f,.32f,.052f), new(.065f,.08f,.12f), new(.31f,.042f,.098f),
            new(.165f,.28f,.17f), new(.51f,.45f,.37f)
        };
        internal static void VaryEncounterWardrobe(Ped ped, int look)
        {
            Mats.TintNamed(ped.t.gameObject,"Jacket",coats[look % coats.Length]);
            ped.t.localScale *= .956f + look * .013f;
        }

        void Dress(Ped p, int index)
        {
            p.localId=index;p.sociability=Mathf.Repeat(p.time*.761f,1);p.next=3+p.time*4;p.local=true; p.rest=p.t.rotation; p.phase=p.time*2.79f;
            float size=.94f+.115f*Mathf.Repeat(p.phase,1);
            p.t.localScale=Vector3.Scale(p.t.localScale,new Vector3(1+.07f*Mathf.Sin(p.phase),size,1));
            if (index%4!=0)
                Mats.TintNamed(p.t.gameObject,"Jacket",coats[(index*3+(int)p.phase)%coats.Length]);
        }

        void Build(City c, int walkers, int idlers)
        {
            city = c; r = new Rng(91); nsm = Nsm.Get("chars");
            if (Humans) { walkers = Mathf.Min(walkers, 170); idlers = Mathf.Min(idlers, 90); }   // scanned people cost more than puppets: fewer, kept near the camera
            for (int k = 0; k < walkers; k++)
            {
                int bi = r.Range(0, c.nx), bj = r.Range(0, c.nz);
                float o = City.Road + City.Walk * r.Range(.39f, .61f);   // each walker keeps its own line on the pavement
                float x0 = bi * City.P + o, x1 = (bi + 1) * City.P - o, z0 = bj * City.P + o, z1 = (bj + 1) * City.P - o;
                var path = new[] { new Vector3(x0, City.Kerb, z0), new Vector3(x1, City.Kerb, z0), new Vector3(x1, City.Kerb, z1), new Vector3(x0, City.Kerb, z1) };
                if (r.Chance(.5f)) System.Array.Reverse(path);
                int seg = r.Range(0, 4); float s = r.Range(0f, 1f);
                var a = path[seg]; var b = path[(seg + 1) % 4];
                var ped = Spawn(Walkers[r.Range(0, Walkers.Length)], Vector3.Lerp(a, b, s), Quaternion.LookRotation(b - a));
                Dress(ped,k); ped.walker = true; ped.path = path; ped.seg = seg; ped.s = s * Vector3.Distance(a, b); ped.speed = r.Range(1.1f, 1.6f); ped.clip = "Walk"; ped.rate = ped.speed / 1.35f;
                if (!ped.human && r.Chance(.45f)) Umbrella(ped, r.Chance(.5f));
            }
            foreach(var station in c.platforms)
            {
                for(int j=0;j<5;j++)
                {
                    var pos=station.center+station.along*(-20.5f+j*10+r.Range(-.72f,.72f));
                    var commuter=Spawn(Walkers[r.Range(0,Walkers.Length)],pos,Quaternion.LookRotation(-station.edge));
                    commuter.clip=j==1?"Talk":j==2?"Shrug":"Idle";
                    commuter.rate=.78f+r.Range(0,.4f);
                }
            }
            for (int k = 0; k < idlers; k++)
            {
                if (c.hailSpots.Count == 0) break;
                var hp = c.hailSpots[r.Range(0, c.hailSpots.Count)];
                // step back from the kerb toward the shopfront
                var toward = NearestFacadeDir(hp);
                var pos=hp+toward*1.85f+Vector3.Cross(toward,Vector3.up)*r.Range(-2.8f,2.8f);
                pos.y=City.Kerb;
                if(!city.SidewalkFree(pos,.38f))continue;
                var ped = Spawn(Walkers[r.Range(0, Walkers.Length)], pos, Quaternion.LookRotation(-toward + Vector3.ProjectOnPlane(Random.insideUnitSphere, Vector3.up) * .5f));
                Dress(ped,k+walkers); ped.rate=.86f+.22f*Mathf.Repeat(ped.phase,1);
                ped.clip = r.Pick("Idle", "Talk", "Lean", "Shrug", "Idle");
                if(k%3==0)
                {
                    var right=Vector3.Cross(toward,Vector3.up);
                    var other=pos+right*1.19f;
                    if(city.SidewalkFree(other,.4f))
                    {
                        var pal=Spawn(Walkers[(k+1)%6],other,Quaternion.LookRotation(-right));
                        Dress(pal,k+walkers+idlers);
                        ped.rest=Quaternion.LookRotation(right);ped.friend=pal;pal.friend=ped;
                        pal.clip=ped.clip="Idle";
                    }
                }
                if(ped.friend==null && !ped.human && r.Chance(.3f)) Umbrella(ped, r.Chance(.5f));
            }
            if (City.Th.key=="lantern" && c.transform.Find("Night market"))
                MarketPeople(walkers+idlers*2);
        }

        // Use the same pedestrians, grounding, hit reactions and animation clock as the rest of the city.
        void MarketPeople(int index)
        {
            Ped At(float x,float z,float yaw,float floor=City.Kerb)
            {
                var p=Spawn(Walkers[index%Walkers.Length],new Vector3(x,floor,z),Quaternion.Euler(0,yaw,0));
                Dress(p,index++);
                p.rate=.86f+.19f*Mathf.Repeat(p.phase,1);
                return p;
            }
            void Pair(float x,float z,float dx,float dz)
            {
                float angle=Mathf.Atan2(dx,dz)*Mathf.Rad2Deg;
                var a=At(x,z,angle+12);
                var b=At(x+dx,z+dz,angle+164);
                a.friend=b; b.friend=a;
                a.clip="Talk";
            }
            At(190.55f,215.2f,-90,1.25f);
            At(187.95f,218.9f,105);
            Pair(185.65f,211.12f,1.17f,-.48f);
            At(185.1f,233.7f,101);
            Pair(157.12f,224.9f,-.54f,1.28f);
            At(158.4f,231.81f,-93);
            At(159.05f,195.28f,-97);
            Pair(210.22f,214.76f,-.85f,1.02f);
            At(211.8f,241.6f,22);
        }

        static Mesh umbMesh, rimMesh;
        /// <summary>A Blade Runner umbrella: translucent canopy with a glowing neon rim and shaft, held over the head.</summary>
        void Umbrella(Ped person, bool pink)
        {
            var ped=person.t;
            if (umbMesh == null)
            {
                var mb = new MeshBuilder(); var rb = new MeshBuilder(); var m = Mats.City("Umbrella"); var rm = Mats.City("UmbrellaRim"); int n = 12; float R = .68f;
                Vector3 Dome(float a,float t,float fold) =>
                    new Vector3(R*t*Mathf.Cos(a),.09f-.31f*t*t-.045f*fold*t*t*t,R*t*Mathf.Sin(a));
                for (int k = 0; k < n; k++)
                {
                    float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n;
                    var rib=new Vector3[6];
                    for(int j=0;j<=5;j++) rib[j]=Dome(a0,j*.2f,0);
                    rb.Tube(rm,rib,.0035f,4);
                    var lip=new Vector3[5];
                    for(int q=0;q<4;q++)
                    {
                        float a=Mathf.Lerp(a0,a1,q*.25f), b=Mathf.Lerp(a0,a1,(q+1)*.25f);
                        float f=Mathf.Sin(q*Mathf.PI/4), g=Mathf.Sin((q+1)*Mathf.PI/4);
                        lip[q]=Dome(a,1,f); lip[q+1]=Dome(b,1,g);
                        for(int j=0;j<5;j++)
                        {
                            float t=j*.2f,u=t+.2f;
                            mb.QuadW(m,Dome(a,t,f),Dome(a,u,f),Dome(b,u,g),Dome(b,t,g));
                        }
                    }
                    rb.Tube(rm,lip,.009f,5);
                }
                rb.Tube(rm, new[] { Vector3.up*.18f, Vector3.down * .96f }, .01f, 4);
                var g1 = mb.Bake("u", null, false); var g2 = rb.Bake("r", null, false); umbMesh = g1.GetComponent<MeshFilter>().sharedMesh; rimMesh = g2.GetComponent<MeshFilter>().sharedMesh; Destroy(g1); Destroy(g2);
            }
            var go = new GameObject("Umbrella"); go.transform.SetParent(ped, false); go.transform.localPosition = new Vector3(.12f, 2.1f, .05f); go.transform.localRotation = Quaternion.Euler(r.Range(-8f, 8f), 0, r.Range(-10f, 4f));
            person.shade=go.transform; person.tilt=go.transform.localRotation;
            go.AddComponent<MeshFilter>().sharedMesh = umbMesh; go.AddComponent<MeshRenderer>().sharedMaterial = Mats.City("Umbrella");
            var rim = new GameObject("Rim"); rim.transform.SetParent(go.transform, false); rim.AddComponent<MeshFilter>().sharedMesh = rimMesh; rim.AddComponent<MeshRenderer>().sharedMaterial = Mats.City(pink ? "UmbrellaRimPink" : "UmbrellaRim");
        }

        public static void Knock(Ped p, Vector3 impulse)
        {
            if (p.down) return;
            p.down = true; p.downT = 7f; p.rb.isKinematic = false; p.rb.interpolation = RigidbodyInterpolation.Interpolate;
            p.rb.AddForce(impulse + Vector3.up * impulse.magnitude * .35f, ForceMode.Impulse);
            p.rb.AddTorque(Random.onUnitSphere * impulse.magnitude * 1.5f, ForceMode.Impulse);
            Sfx.PlayAt("bump", p.t.position, .5f);
        }

        public Vector3 NearestFacadeDir(Vector3 p)
        {
            // which way is the nearest building line from a sidewalk point
            float lx = Mathf.Repeat(p.x, City.P), lz = Mathf.Repeat(p.z, City.P);
            float dxl = lx, dxr = City.P - lx, dzl = lz, dzr = City.P - lz;
            float m = Mathf.Min(Mathf.Min(dxl, dxr), Mathf.Min(dzl, dzr));
            if (m == dxl) return Vector3.right; if (m == dxr) return Vector3.left; if (m == dzl) return Vector3.forward; return Vector3.back;
        }

        void StreetAct(Ped p, Vector3 cab)
        {
            float beat=p.time+p.phase;
            if(p.shade)
            {
                float sway=Mathf.Sin(beat*2.2f);
                p.shade.localPosition=new Vector3(.12f,2.1f+.023f*Mathf.Sin(beat*9),.05f);
                p.shade.localRotation=p.tilt*Quaternion.Euler(3*sway,0,4*Mathf.Sin(beat*1.6f));
            }
            if(p.walker) return;
            var to=cab-p.t.position; to.y=0;
            bool watching=to.sqrMagnitude<35+75*p.sociability && Vector3.Dot(to,p.rest*Vector3.forward)>0;
            var face=watching ? Quaternion.LookRotation(to) : p.rest*Quaternion.Euler(0,14*Mathf.Sin(beat*.7f),0);
            p.t.rotation=Quaternion.Slerp(p.t.rotation,face,Time.deltaTime*3);
            if(p.friend!=null && p.friend.t && !watching)
            {
                float turn=Mathf.Repeat(Time.time+p.localId%5,7);
                bool speaker=(p.localId<p.friend.localId)==(turn<3.5f);
                string action=speaker?"Talk":"Idle";
                if(nsm.clips.TryGetValue(action,out var chat)) Nsm.Sample(chat,p.bones,p.time,.86f);
                return;
            }
            float t=Mathf.Repeat(beat,13);
            string act=watching ? (p.sociability>.64f?"Wave":"Shrug") : (p.phase>7 ? "Talk" : "Lean");
            float mix=watching ? .68f : Mathf.SmoothStep(0,1,Mathf.Min(t,5-t));
            if(mix>0 && nsm.clips.TryGetValue(act,out var gesture)) Nsm.Sample(gesture,p.bones,p.time,mix);
        }

        int frame;
        void Update()
        {
            float dt = Time.deltaTime; frame++;
            var car=Game.I.car;
            var cab=car ? car.transform.position : Vector3.up*9999;
            var cam = Camera.main; var cp = cam != null ? cam.transform.position : Vector3.zero;
            for (int i = 0; i < peds.Count; i++)
            {
                var p = peds[i]; if (p.t == null) continue;
                if (p.down)
                {
                    p.downT -= dt;
                    if (p.downT <= 0) { p.down = false; p.rb.isKinematic = true; p.rb.interpolation = RigidbodyInterpolation.None; var e = p.t.eulerAngles; p.t.rotation = Quaternion.Euler(0, e.y, 0); var q = p.t.position; q.y = p.walker ? City.Kerb : Mathf.Max(q.y, 0); p.t.position = q; if (p.walker) p.t.position = Vector3.Lerp(p.path[p.seg], p.path[(p.seg + 1) % 4], .5f); }
                    continue;
                }
                // keep the crowd where the player is: walkers far from the camera re-enter the pavements of nearby blocks
                var old = p.path;
                if (p.walker && p.localId%3!=0 && p.rb.isKinematic && (frame + i) % 20 == 0 && cam != null && cp.y < 120 && (p.t.position - cp).sqrMagnitude > 170 * 170)
                {
                    int bi = Mathf.Clamp(Mathf.FloorToInt(cp.x / City.P) + r.Range(-1, 2), 0, city.nx - 1), bj = Mathf.Clamp(Mathf.FloorToInt(cp.z / City.P) + r.Range(-1, 2), 0, city.nz - 1);
                    float o = City.Road + City.Walk * r.Range(.39f, .61f);
                    float x0 = bi * City.P + o, x1 = (bi + 1) * City.P - o, z0 = bj * City.P + o, z1 = (bj + 1) * City.P - o;
                    var np = new[] { new Vector3(x0, City.Kerb, z0), new Vector3(x1, City.Kerb, z0), new Vector3(x1, City.Kerb, z1), new Vector3(x0, City.Kerb, z1) };
                    if (r.Chance(.5f)) System.Array.Reverse(np);
                    p.bound=false;p.path = np; p.seg = r.Range(0, 4);
                    var na = np[p.seg]; var nb = np[(p.seg + 1) % 4]; float sl = Vector3.Distance(na, nb);
                    p.s = r.Range(0f, sl); var spot = Vector3.Lerp(na, nb, p.s / sl);
                    if ((spot - cp).sqrMagnitude < 45 * 45) { p.path = old; continue; }   // never appear in view nearby
                    p.speed = r.Range(1.0f, 1.7f); p.rate = p.speed / 1.35f;
                    p.t.position = spot;
                }
                if (p.walker && p.pause<=0)
                {
                    var a = p.path[p.seg]; var b = p.path[(p.seg + 1) % 4]; float len = Vector3.Distance(a, b);
                    if(!p.bound)
                    {
                        float hour=Run.I!=null && Run.I.driving ? Run.I.clock/Mathf.Max(1,Run.I.shiftNow) : Mathf.Repeat(Time.time/270,1);
                        p.destination=city.Errand(a,b,p.kind,p.stop,hour);
                        p.next=Vector3.Dot(p.destination-a,(b-a).normalized);
                        p.bound=true;
                    }
                    if(p.s>=p.next && p.next<len && p.s<len-4)
                    {
                        p.pause=p.kind switch { "pedA"=>2,"pedB"=>7,"pedC"=>4,"pedD"=>10,"pedE"=>6,_=>3 };
                        p.next=len+1;
                        p.stop++;
                    }
                    float stride=p.speed*(p.kind=="pedA"?1.18f:p.kind=="pedD"?.84f:1);
                    if((cp-p.t.position).sqrMagnitude<45*45 && (frame+i)%6==0)
                    {
                        var ahead=(b-a).normalized;
                        p.wait=0;
                        for(int j=0;j<peds.Count;j++)
                        {
                            if(i==j || !peds[j].t || !peds[j].walker)continue;
                            var delta=peds[j].t.position-p.t.position;
                            if(delta.sqrMagnitude>1.55f || Vector3.Dot(delta,ahead)<0)continue;
                            if(Vector3.Dot(ahead,peds[j].t.forward)>.5f && Mathf.Abs(Vector3.Cross(delta,ahead).y)<.5f){p.wait=.25f;break;}
                        }
                    }
                    p.wait-=dt;
                    if(p.wait<=0)p.s+=stride*dt;
                    if (p.s >= len) { p.bound=false;p.s -= len; p.seg = (p.seg + 1) % 4; a = p.path[p.seg]; b = p.path[(p.seg + 1) % 4]; len = Vector3.Distance(a, b); }
                    var lane=Vector3.Lerp(a,b,p.s/len);
                    var clear=city.ClearLane(lane,(b-a).normalized);
                    p.t.position=(clear-p.t.position).sqrMagnitude>4?clear:Vector3.MoveTowards(p.t.position,clear,dt*stride*1.35f);
                    if(!float.IsNaN(p.ground)){var gp=p.t.position;gp.y=p.ground;p.t.position=gp;}
                    p.t.rotation = Quaternion.Slerp(p.t.rotation, Quaternion.LookRotation(b - a), dt * 6);
                }
                if (p.walker)
                {
                    if(p.pause>0)
                    {
                        p.pause-=dt;
                        p.clip=p.kind switch { "pedA"=>"Idle", "pedB"=>"Talk","pedC"=>"Shrug","pedD"=>"Lean",_=>p.stop%2==0?"Talk":"Idle" };
                        var target=NearestFacadeDir(p.t.position);
                        if(p.kind=="pedE" || p.kind=="pedA") target=-target;
                        p.t.rotation=Quaternion.Slerp(p.t.rotation,Quaternion.LookRotation(target),dt*3);
                    }
                    else p.clip="Walk";
                }
                // stand on whatever is underneath (pavement, car park slab, ramp), re-checked a few times a second
                if ((p.rb == null || p.rb.isKinematic) && (frame + i) % 12 == 0) Ground(p);
                p.time += dt * p.rate;
                float d2 = (p.t.position - cp).sqrMagnitude;
                if (d2 > 90 * 90 && (frame + i) % 6 != 0) continue;
                if (p.human)
                {
                    // match the stride to how far the body actually moved this frame, so feet don't skate
                    float span = Mathf.Max(Time.time - p.lastT, 1e-4f); float moved = span > .5f ? p.vs : new Vector2(p.t.position.x - p.lastPos.x, p.t.position.z - p.lastPos.z).magnitude / span;
                    p.lastPos = p.t.position; p.lastT = Time.time; p.vs = Mathf.Lerp(p.vs, Mathf.Min(moved, 6), 1 - Mathf.Exp(-dt * 8));
                    if (p.clip == "Walk" && p.vs < .3f) p.clip = "Idle";
                    p.human.groundY = float.IsNaN(p.ground) ? p.t.position.y : p.ground;
                    p.human.Set(p.clip, p.clip == "Walk" || p.clip == "Run" ? p.vs / p.human.NaturalSpeed(p.clip) : 1);
                }
                else if (nsm.clips.TryGetValue(p.clip, out var clip)) Nsm.Sample(clip, p.bones, p.time);
                if(p.lids){
                    float phase=Mathf.Repeat(p.time+p.phase,3.45f+.22f*(p.localId%9));
                    float openness=Mathf.SmoothStep(.04f,1,Mathf.Clamp01(Mathf.Abs(phase-.11f)/.096f));
                    p.lids.localScale=new Vector3(1,1,openness);
                }
                if(p.local && d2<60*60){
                    StreetAct(p,cab);
                    // Add an independent glance after sampling the authored walk or conversation clip.
                    Vector3 lookAt=cab-p.t.position;
                    if(lookAt.sqrMagnitude>110 && p.friend!=null && p.friend.t)lookAt=p.friend.t.position-p.t.position;
                    lookAt.y=0;
                    float yaw=Vector3.SignedAngle(p.t.forward,lookAt,Vector3.up);
                    float beat=p.phase+p.time;
                    float desire=7*Mathf.Sin(beat*1.19f)+3*Mathf.Sin(beat*2.7f);
                    if(lookAt.sqrMagnitude<55+95*p.sociability && Mathf.Abs(yaw)<106 && Mathf.Repeat(beat,5)<3.4f)
                        desire=Mathf.Clamp(yaw,-46,46);
                    else if(p.walker && p.next-p.s<3 && p.next>p.s)
                        desire=Vector3.SignedAngle(p.t.forward,NearestFacadeDir(p.t.position),Vector3.up)*.36f;
                    p.turn=Mathf.Lerp(p.turn,desire,1-Mathf.Exp(-dt*5.2f));
                    p.gaze.rotation=Quaternion.AngleAxis(p.turn,Vector3.up)*p.gaze.rotation;
                }
            }
        }
    }
}
