using UnityEngine;
namespace NightShift
{
    public partial class Cab
    {
        void Coachwork()
        {
            var b=new MeshBuilder();
            Material Black=Mats.City("Fascia"), alloy=Mats.City("Frame"), smoke=Mats.City("Curtain");
            Material amber=Mats.Model("cab3","StripOrange"), fin=Mats.City("TrainBody");
            foreach(var part in shell.GetComponentsInChildren<MeshRenderer>(true))
            {
                var n=part.name;
                if(n.StartsWith("DiffFin")||n.StartsWith("Diffuser")||n.StartsWith("GrilleSlat")||n=="FinL"||n=="FinR"||n.StartsWith("Wing")||n.StartsWith("HoopRib")||n.StartsWith("IntakeGlow")||n.StartsWith("NoseLED")||n.StartsWith("Sign")||n.StartsWith("Frame_u70"))
                    part.gameObject.SetActive(false);
                if(n=="Canopy") {part.sharedMaterial=smoke;Mats.Tint(part,0,new Color(.007f,.009f,.013f));}
            }
            void Face(Material m,Vector3 a,Vector3 c,Vector3 d,Vector3 e)
            {
                b.QuadW(m,a,c,d,e);b.QuadW(m,e,d,c,a);
            }
            void Panel(Material m,Vector3 a,Vector3 c,Vector3 d,Vector3 e,Vector3 offset)
            {
                var rim=new[]{a,c,d,e};
                float radius=Mathf.Min(.012f,offset.magnitude*.28f);
                for(int k=0;k<4;k++)radius=Mathf.Min(radius,(rim[k]-rim[(k+1)%4]).magnitude*.2f);
                Vector3[] previous=null;
                for(int step=0;step<8;step++){
                    float angle=Mathf.Min(step,7-step)*Mathf.PI/6;
                    var ring=new Vector3[4];
                    for(int k=0;k<4;k++){
                        var inset=(rim[(k+1)%4]-rim[k]).normalized+(rim[(k+3)%4]-rim[k]).normalized;
                        ring[k]=rim[k]+inset*(radius*(1-Mathf.Sin(angle)))+(step<4?Vector3.zero:offset)
                            +offset.normalized*((step<4?1:-1)*radius*(1-Mathf.Cos(angle)));
                    }
                    if(step==0||step==7)Face(m,ring[0],ring[1],ring[2],ring[3]);
                    if(previous!=null)for(int k=0;k<4;k++){int j=(k+1)%4;Face(m,previous[k],previous[j],ring[j],ring[k]);}
                    previous=ring;
                }
            }
            var bodyDetails=b;
            var originalWing=new MeshBuilder();
            b=originalWing;
            // Laminated airfoil, raised on two narrow swept pylons.
            Panel(alloy,new(-.976f,1.319f,-2.51f),new(.976f,1.319f,-2.51f),
                new(.911f,1.298f,-2.237f),new(-.911f,1.298f,-2.237f),Vector3.up*.022f);
            Panel(Black,new(-.954f,1.307f,-2.506f),new(.954f,1.307f,-2.506f),
                new(.9f,1.286f,-2.245f),new(-.9f,1.286f,-2.245f),Vector3.up*.012f);
            foreach(int s in new[]{-1,1})
            {
                Vector3 V(float x,float y,float z)=>new Vector3(x*s,y,z);
                b=originalWing;
                Panel(alloy,V(.956f,.903f,-2.799f),V(.956f,.904f,-2.633f),V(.956f,1.33f,-2.293f),V(.956f,1.341f,-2.506f),Vector3.left*s*.045f);
                Panel(Black,V(.927f,.885f,-2.685f),V(.927f,.89f,-2.622f),V(.927f,1.298f,-2.29f),V(.927f,1.298f,-2.347f),Vector3.left*s*.043f);
                Panel(Black,V(.961f,.854f,-2.817f),V(.961f,.864f,-2.43f),V(.961f,.913f,-2.51f),V(.961f,.917f,-2.81f),Vector3.left*s*.144f);
                b.Tube(amber,new[]{V(.664f,1.319f,-2.512f),V(.902f,1.319f,-2.512f)},.005f,8);
                for(int j=0;j<3;j++){
                    float y=.965f+j*.046f,z=-2.679f+j*.038f;
                    b.Tube(Black,new[]{V(.957f,y,z),V(.957f,y,z+.064f)},.005f,6);
                }
                b=bodyDetails;
                // Rear valance, inset grille vanes, and a continuous lower sill.
                Panel(Black,V(0,.376f,-2.85f),V(.819f,.376f,-2.85f),V(.716f,.24f,-2.694f),V(0,.24f,-2.694f),Vector3.forward*.25f);
                Panel(alloy,V(0,.417f,-2.858f),V(.806f,.417f,-2.858f),V(.833f,.383f,-2.852f),V(0,.383f,-2.852f),Vector3.forward*.125f);
                Panel(Black,V(.777f,.399f,-2.812f),V(.963f,.486f,-2.585f),V(.928f,.326f,-2.456f),V(.707f,.244f,-2.69f),Vector3.forward*.12f);
                for(int j=0;j<5;j++){
                    float x=.091f+j*.13f;
                    Panel(alloy,V(x,.362f,-2.841f),V(x,.244f,-2.718f),V(x,.227f,-2.801f),V(x,.272f,-2.858f),Vector3.right*s*.012f);
                }
                for(int j=0;j<8;j++){
                    float y=.471f+j*.036f;
                    Panel(alloy,V(.267f,y,-2.863f),V(.739f,y,-2.863f),V(.739f,y+.009f,-2.857f),V(.267f,y+.009f,-2.857f),Vector3.forward*.028f);
                }
                // Folded front bumper insert and separate light guide.
                Vector3 F(float x,float y,float d=0)=>V(x,y,2.927f-.49f*x+d);
                Panel(Black,F(0,.365f),F(.826f,.365f),F(.80f,.454f),F(0,.463f),Vector3.back*.13f);
                Panel(alloy,F(.04f,.31f,-.06f),F(.76f,.316f,-.05f),F(.826f,.365f),F(0,.365f),Vector3.back*.12f);
                Panel(amber,F(.24f,.396f,.006f),F(.742f,.396f,.006f),F(.761f,.433f,.006f),F(.207f,.433f,.006f),Vector3.back*.01f);
                Panel(Black,F(.8f,.365f),V(.968f,.365f,2.134f),V(.968f,.454f,2.134f),F(.8f,.454f),Vector3.back*.07f);
                b.Tube(amber,new[]{F(.846f,.41f,-.039f),V(.954f,.41f,2.19f)},.009f,6);
                // Ventilated sills.
                for(int k=0;k<7;k++)
                {
                    float z=-.34f+k*.067f;
                    Panel(amber,V(.941f,.251f,z),V(.941f,.251f,z+.055f),V(.941f,.285f,z+.03f),V(.941f,.285f,z-.025f),Vector3.left*s*.04f);
                }
                // A separate painted door skin keeps the lettering clear of the vent cutout in the old atlas.
                Vector3 Door(float z,float y,float stand=0)=>V(.999f-(y-.55f)*.14f-.028f*z+stand,y,z);
                Material enamel=Mats.Model("cab3","T3_Body");
                Vector2 uv=new Vector2(.49f,.555f);
                var left=Door(-1.11f,.573f);var right=Door(-.024f,.573f);
                var upper=Door(-.024f,.816f);var back=Door(-1.11f,.816f);
                b.Quad(enamel,left,right,upper,back,uv,uv+new Vector2(.026f,0),uv+new Vector2(.026f,.002f),uv+new Vector2(0,.002f));
                b.Quad(enamel,right,left,back,upper,uv,uv+new Vector2(.026f,0),uv+new Vector2(.026f,.002f),uv+new Vector2(0,.002f));
                // Signwriter strokes in the plane of the door, mirrored in placement only.
                void Ink(float x0,float y0,float x1,float y1,float stroke=.0095f)
                {
                    float dx=x1-x0,dy=y1-y0;
                    float r=stroke/Mathf.Sqrt(dx*dx+dy*dy);
                    Vector3 D(float px,float py,float offset)=>Door(-.519f+s*(px+offset*dy*r),.659f+py-offset*dx*r,.0025f);
                    Face(Black,D(x0,y0,-1),D(x1,y1,-1),D(x1,y1,1),D(x0,y0,1));
                }
                for(int letter=0;letter<2;letter++)
                {
                    float u=-.282f+.153f*letter;
                    Ink(u,.109f,u-.05f,.043f);Ink(u-.006f,.088f,u+.084f,.088f);
                    Ink(u+.08f,.092f,u+.041f,.028f);Ink(u+.045f,.031f,u-.03f,-.004f);
                    if(letter==0)Ink(u-.005f,.063f,u+.046f,.031f);
                }
                Ink(.005f,.104f,.05f,.083f);Ink(-.008f,.066f,.037f,.045f);
                Ink(-.006f,0,.067f,.025f);Ink(.063f,.023f,.115f,.092f);
                Ink(.148f,.051f,.286f,.051f);
                Ink(-.318f,-.033f,-.281f,-.033f,.003f);Ink(-.3f,-.033f,-.3f,-.071f,.003f);
                Ink(-.278f,-.071f,-.261f,-.033f,.003f);Ink(-.261f,-.033f,-.244f,-.071f,.003f);
                Ink(-.271f,-.057f,-.252f,-.057f,.003f);Ink(-.231f,-.033f,-.201f,-.071f,.003f);
                Ink(-.201f,-.033f,-.231f,-.071f,.003f);Ink(-.182f,-.033f,-.182f,-.071f,.003f);
                // Side intake, with inset shutter and two polished leading edges.
                Panel(Black,V(1.028f,.358f,-1.21f),V(1.028f,.358f,-.56f),V(1.028f,.499f,-.963f),V(1.028f,.634f,-1.31f),Vector3.left*s*.155f);
                Panel(alloy,V(1.033f,.355f,-1.2f),V(1.033f,.355f,-1.13f),V(1.033f,.605f,-1.232f),V(1.033f,.633f,-1.31f),Vector3.left*s*.05f);
                b.Tube(amber,new[]{V(1.037f,.505f,-.976f),V(1.037f,.413f,-.904f),V(1.037f,.413f,-.746f)},.007f,6);
                for(int f=0;f<3;f++)
                {
                    float z=-1.14f+f*.05f;
                    b.Tube(alloy,new[]{V(1.036f,.414f,z+.04f),V(1.036f,.521f,z-.02f)},.013f);
                }
                var roofLine=new[]{V(.74f,1.034f,-1.226f),V(.644f,1.168f,-.86f),V(.625f,1.226f,-.57f),V(.595f,1.253f,-.2f),V(.598f,1.224f,.17f),V(.641f,1.16f,.43f),V(.71f,1.065f,.665f),V(.81f,.951f,.83f)};
                var arch=new System.Collections.Generic.List<Vector3>();
                for(int point=0;point<roofLine.Length-1;point++)
                {
                    Vector3 p0=roofLine[Mathf.Max(0,point-1)],p1=roofLine[point],p2=roofLine[point+1],p3=roofLine[Mathf.Min(roofLine.Length-1,point+2)];
                    for(int sub=0;sub<4;sub++)
                    {
                        float t=sub*.25f;
                        arch.Add(.5f*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t*t*t));
                    }
                }
                arch.Add(roofLine[roofLine.Length-1]);
                b.Tube(alloy,arch,.023f,8);
                b.Tube(Black,new[]{V(.866f,.941f,-.66f),V(.833f,1.104f,-.62f),roofLine[2]},.028f,8);
                b.Tube(Black,new[]{V(.871f,.946f,.33f),V(.832f,1.067f,.381f),roofLine[5]},.016f,8);
                b.Tube(Black,new[]{V(.755f,.96f,-1.25f),V(.865f,.95f,-.65f),V(.88f,.95f,.3f),V(.81f,.951f,.83f)},.019f,8);
                // Cast lift-channel cooler with a folded lip, captive fasteners, and recessed fins.
                Panel(Black,V(1.008f,.35f,-.31f),V(1.008f,.35f,.52f),V(1.008f,.47f,.43f),V(1.008f,.49f,-.34f),Vector3.left*s*.056f);
                b.Tube(alloy,new[]{V(1.014f,.35f,-.31f),V(1.016f,.35f,.51f),V(1.013f,.465f,.43f)},.014f,8);
                for(int vane=0;vane<9;vane++){
                    float z=-.282f+vane*.083f;
                    b.Tube(fin,new[]{V(1.013f,.363f,z),V(1.012f,.452f,z-.035f)},.012f,7);
                }
                for(int screw=0;screw<4;screw++){
                    float z=-.305f+screw*.25f;
                    b.Tube(alloy,new[]{V(1.010f,.478f,z),V(1.023f,.478f,z)},.019f,6);
                }
                // Rolled fender lip, its return and a separate inner wheel-well liner.
                foreach(float axle in new[]{1.7f,-1.65f}){
                    Vector3 Lip(float a,float radius,float depth){
                        float q=Mathf.Sin(a),t=Mathf.Cos(a);
                        float tuck=axle>0?Mathf.Max(t,0)*.099f:Mathf.Max(-t,0)*.032f;
                        return V(.995f+depth-tuck-.024f*q,.4f+radius*q,axle+radius*t);
                    }
                    var profile=new (float r,float d)[]{(.416f,-.141f),(.416f,.005f),(.419f,.012f),(.426f,.015f),(.438f,.014f),(.451f,.008f),(.465f,-.009f),(.474f,-.066f)};
                    for(int i=0;i<72;i++){
                        float a=-.12f+i*(Mathf.PI+.24f)/72,beta=a+(Mathf.PI+.24f)/72;
                        for(int k=1;k<profile.Length;k++){
                            var v=profile[k-1];var u=profile[k];
                            Face(k<=2?Black:k==3?alloy:fin,Lip(a,v.r,v.d),Lip(beta,v.r,v.d),Lip(beta,u.r,u.d),Lip(a,u.r,u.d));
                        }
                    }
                }
                var w=new MeshBuilder();
                Vector3 Polar(float a,float r,float depth)=>new(-depth,Mathf.Sin(a)*r,Mathf.Cos(a)*r);
                void Hoop(float r,float depth,float gauge,Material m){
                    var points=new System.Collections.Generic.List<Vector3>();
                    for(int i=0;i<=80;i++)points.Add(Polar(i*Mathf.PI/40,r,depth));
                    w.Tube(m,points,gauge,8);
                }
                Hoop(.317f,.154f,.006f,Black);Hoop(.304f,.158f,.004f,alloy);
                Hoop(.272f,.161f,.006f,alloy);Hoop(.26f,.162f,.002f,Black);
                Hoop(.055f,.164f,.004f,alloy);Hoop(.029f,.167f,.002f,Black);
                for(int j=0;j<12;j++){
                    float a=j*Mathf.PI/6;
                    var at=Polar(a,.268f,.165f);
                    w.Tube(Black,new[]{at,at+Vector3.left*.004f},.008f,8);
                    w.Tube(alloy,new[]{at+Vector3.left*.004f,at+Vector3.left*.006f},.005f,6);
                }
                for(int j=0;j<32;j++){
                    float a=j*Mathf.PI/16;
                    w.Tube(Black,new[]{Polar(a,.319f,.143f),Polar(a+.043f,.335f,.133f)},.003f,5);
                }
                for(int k=0;k<2;k++)
                {
                    float z=-.065f+k*.085f;
                    w.QuadW(Black,new(-.165f,-.225f,z-.02f),new(-.165f,-.225f,z-.078f),new(-.165f,-.042f,z+.088f),new(-.165f,-.042f,z+.146f));
                }
                for(int i=s<0?0:1;i<4;i+=2)
                {
                    w.Bake("Disc inlay",wheelMesh[i],false);
                    foreach(var mr in wheelMesh[i].GetComponentsInChildren<MeshRenderer>())
                        if(mr.name=="Ring") Mats.Emit(mr,0,new Color(2.2f,1,.21f));
                }
            }
            stockWing=originalWing.Bake("Original wing",shell);
            stockSign=BuildDispatchSign();
            bodyDetails.Bake("T42 coachwork",shell);

            GameObject BuildDispatchSign()
            {
            b=new MeshBuilder();
            b.Box(Black,new(-.29f,1.292f,-.15f),new(.29f,1.358f,.105f));
            Panel(Black,new(-.398f,1.337f,.14f),new(.398f,1.337f,.14f),new(.337f,1.493f,.14f),new(-.337f,1.493f,.14f),Vector3.back*.287f);
            foreach(int s in new[]{-1,1})
            {
                Vector3 T(float x,float y)=>new(-s*x,y,s>0?.143f:-.15f);
                b.Quad(Mats.Model("cab3","SignFace"),T(-.32f,1.362f),T(.32f,1.362f),T(.32f,1.472f),T(-.32f,1.472f),Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
            }
            var detail=b.Bake("Taxi roof sign",shell);
            var renderer=detail.GetComponent<Renderer>();
            Mats.Emit(renderer,Mats.Slot(renderer,"SignFace"),new Color(52,46,40));
            return detail;
            }
        }
    }
}
