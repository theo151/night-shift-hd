using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    public partial class Cab
    {
        readonly GameObject[][] finishGroups = new GameObject[7][];
        readonly List<Material> workshopMaterials = new();
        readonly List<Mesh> workshopMeshes = new();
        readonly List<(Renderer renderer, int slot)> paintSlots = new();
        Material customPaint, trimMetal, trimGlow, legacyPaint;
        Renderer[] stockBody;
        GameObject stockWing, stockSign;
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness"), Metallic = Shader.PropertyToID("_Metallic");

        Material WorkshopMaterial(Material template,string label)
        {
            var material = new Material(template) {name=label};
            workshopMaterials.Add(material);
            return material;
        }

        void BuildWorkshopParts()
        {
            stockBody=shell.GetComponentsInChildren<Renderer>(true);
            customPaint=WorkshopMaterial(Mats.City("TrainBody"),"Workshop lacquer");
            trimMetal=WorkshopMaterial(Mats.City("Frame"),"Workshop alloy");
            trimGlow=WorkshopMaterial(Mats.City("LampCool"),"Workshop light");
            legacyPaint=WorkshopMaterial(Mats.Model("cab3","T3_Body"),"T3_Body · private finish");
            foreach (var renderer in stockBody)
            {
                var materials=renderer.sharedMaterials;
                for (int i=0;i<materials.Length;i++)
                    if (materials[i] && materials[i].name.StartsWith("T3_Body")) paintSlots.Add((renderer,i));
            }
            for (int i=0;i<finishGroups.Length;i++) finishGroups[i]=new GameObject[3];
            BuildBodies();
            BuildAttachments();
            foreach (var group in finishGroups)
            foreach (var part in group)
                if (part) part.SetActive(false);
        }

        void OnDestroy()
        {
            foreach (var material in workshopMaterials) if (material) Destroy(material);
            foreach (var mesh in workshopMeshes) if (mesh) Destroy(mesh);
        }

        GameObject Store(MeshBuilder mesh, string label, Transform on, bool shadow=true)
        {
            var part=mesh.Bake(label,on,shadow);
            part.layer=gameObject.layer;
            workshopMeshes.Add(part.GetComponent<MeshFilter>().sharedMesh);
            return part;
        }

        static void Face(MeshBuilder mesh,Material material,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            mesh.QuadW(material,a,b,c,d);
            mesh.QuadW(material,d,c,b,a);
        }

        void BuildBodies()
        {
            var dark=Mats.City("Fascia");
            var glass=Mats.City("Curtain");
            var brakeRed=Mats.Model("cab3","TailLight");
            for (int kind=1;kind<=2;kind++)
            {
                bool wedge=kind==1;
                var chassis=new MeshBuilder();
                var sections = wedge
                    ? new[]{(-2.78f,.80f,.69f),(-2.32f,.99f,.79f),(-1.66f,1.01f,.80f),(-.84f,.99f,.82f),
                        (.34f,1.00f,.80f),(1.17f,.98f,.71f),(1.70f,.99f,.64f),(2.24f,.88f,.52f),(2.82f,.66f,.41f)}
                    : new[]{(-2.72f,.88f,.79f),(-2.32f,1.00f,.92f),(-1.66f,1.02f,.94f),(-.85f,1.00f,.96f),
                        (.34f,1.02f,.94f),(1.17f,1.00f,.89f),(1.70f,1.00f,.83f),(2.31f,.96f,.73f),(2.78f,.78f,.61f)};
                Vector3[,] rings=new Vector3[sections.Length,8];
                for (int i=0;i<sections.Length;i++)
                {
                    var (z,width,peak)=sections[i];
                    rings[i,0]=new(-width*.78f,.26f,z); rings[i,1]=new(-width*.99f,.38f,z);
                    rings[i,2]=new(-width,peak-.135f,z); rings[i,3]=new(-width*.76f,peak,z);
                    rings[i,4]=new(width*.76f,peak,z); rings[i,5]=new(width,peak-.135f,z);
                    rings[i,6]=new(width*.99f,.38f,z); rings[i,7]=new(width*.78f,.26f,z);
                    if (i==0) for(int k=0;k<7;k++) Face(chassis,dark,rings[i,k],rings[i,k+1],Vector3.Lerp(rings[i,0],rings[i,7],.5f),Vector3.Lerp(rings[i,0],rings[i,7],.5f));
                    if(i==0) continue;
                    for(int k=0;k<8;k++)
                    {
                        int n=(k+1)%8;
                        bool wheelBay = i is 1 or 2 or 3 or 6 or 7;
                        if(wheelBay && k is 1 or 5) continue;
                        Material mat=k==7 || k==0 || k==6?dark:k is 2 or 4?trimMetal:customPaint;
                        Face(chassis,mat,rings[i-1,k],rings[i-1,n],rings[i,n],rings[i,k]);
                    }
                }
                // Newly cut glazing and roof rails give the two shells distinct cabin silhouettes.
                float back=wedge?-1.34f:-1.68f, front=wedge?.94f:1.10f;
                float topBack=wedge?-.66f:-1.22f, topFront=wedge?.21f:.69f;
                float roof=wedge?1.23f:1.43f, waist=wedge?.815f:.96f;
                var A=new Vector3(-.83f,waist,back); var B=new Vector3(.83f,waist,back);
                var C=new Vector3(.83f,waist,front); var D=new Vector3(-.83f,waist,front);
                var E=new Vector3(-.61f,roof,topBack); var F=new Vector3(.61f,roof,topBack);
                var G=new Vector3(.57f,roof,topFront); var H=new Vector3(-.57f,roof,topFront);
                Face(chassis,glass,A,B,F,E); Face(chassis,glass,B,C,G,F);
                Face(chassis,glass,C,D,H,G); Face(chassis,glass,D,A,E,H);
                Face(chassis,customPaint,E,F,G,H);
                chassis.Tube(trimMetal,new[]{A,E,H,D},.023f,8);
                chassis.Tube(trimMetal,new[]{B,F,G,C},.023f,8);
                chassis.Tube(dark,new[]{A,B,C,D,A},.025f,8);
                foreach (float side in new[]{-1f,1f})
                {
                    chassis.Tube(dark,new[]{new Vector3(side*.82f,waist,-.28f),new Vector3(side*.606f,roof,-.32f)},.025f,8);
                    float frontAxle=1.70f;
                    float hood=wedge?.65f:.81f;
                    for (int vent=0;vent<4;vent++)
                    {
                        float z=frontAxle-.44f+vent*.074f;
                        chassis.Tube(dark,new[]{new Vector3(side*.45f,hood+.075f-vent*.009f,z),
                            new Vector3(side*.68f,hood+.055f-vent*.009f,z+.032f)},.012f,7);
                    }
                }
                for (int handed=-1;handed<=1;handed+=2)
                {
                    Vector3 V(float x,float y,float z)=>new(x*handed,y,z);
                    foreach (float axle in new[]{1.70f,-1.65f})
                    {
                        var opening=new List<Vector3>();
                        for(int j=0;j<=32;j++)
                        {
                            float a=j*Mathf.PI/32f;
                            opening.Add(V(.999f,.39f+Mathf.Sin(a)*.435f,axle+Mathf.Cos(a)*.475f));
                        }
                        chassis.Tube(dark,opening,.049f,8);
                        chassis.Tube(trimMetal,opening,.021f,8);
                    }
                    chassis.Tube(trimGlow,new[]{V(.73f,sections[^1].Item3-.04f,2.69f),V(.80f,sections[^1].Item3-.09f,2.47f)},.022f,8);
                    var low=V(.78f,.58f,-2.785f);
                    var high=V(.36f,.65f,-2.748f);
                    chassis.Box(brakeRed,Vector3.Min(low,high),Vector3.Max(low,high));
                    chassis.Tube(trimMetal,new[]{V(.997f,.37f,-1.10f),V(1.00f,.36f,-.30f),V(.995f,.39f,.96f)},.035f,8);
                }
                int last=sections.Length-1;
                Face(chassis,dark,rings[last,1],rings[last,6],rings[last,4],rings[last,3]);
                for(int slat=0;slat<4;slat++)
                    chassis.Tube(trimMetal,new[]{new Vector3(-.44f,.29f+slat*.028f,2.823f),new Vector3(.44f,.29f+slat*.028f,2.823f)},.010f,7);
                var bodyPart=Store(chassis,wedge?"Vesper monocoque":"Breakwater coachbuilt shell",shell);
                var renderer=bodyPart.GetComponent<Renderer>();
                int slot=Mats.Slot(renderer,"TailLight");
                if (slot>=0) Mats.Emit(renderer,slot,new Color(260,9,5));
                finishGroups[0][kind]=bodyPart;
            }
        }

        void BuildAttachments()
        {
            var dark=Mats.City("Fascia");
            for(int variant=1;variant<=2;variant++)
            {
                float sweep=variant==1?.12f:.24f;
                var nose=new MeshBuilder();
                Face(nose,trimMetal,new(-1,.24f,2.39f),new(1,.24f,2.39f),new(.67f,.278f,2.89f),new(-.67f,.278f,2.89f));
                nose.Tube(dark,new[]{new Vector3(-1,.245f,2.39f),new Vector3(-.68f,.267f,2.89f),new Vector3(.68f,.267f,2.89f),new Vector3(1,.245f,2.39f)},.041f,8);
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*(.70f-sweep);
                    nose.Tube(trimGlow,new[]{new Vector3(x,.458f,2.84f),new Vector3(x+s*.16f,.478f+sweep*.2f,2.74f),new Vector3(s*.97f,.51f+sweep,2.43f)},.018f,8);
                    if(variant==2)
                        Face(nose,customPaint,new(s*.85f,.59f,2.62f),new(s*.97f,.65f,2.34f),new(s*.89f,.74f,2.27f),new(s*.76f,.67f,2.53f));
                }
                finishGroups[1][variant]=Store(nose,"Front aero "+variant,shell);

                var side=new MeshBuilder();
                for(int s=-1;s<=1;s+=2)
                {
                    Face(side,trimMetal,new(s*1.03f,.26f,-1.15f),new(s*1.03f,.28f,1.22f),new(s*1.10f,.35f,1f),new(s*1.11f,.37f,-1.06f));
                    if(variant==2) Face(side,customPaint,new(s*1.11f,.37f,-1.06f),new(s*1.10f,.35f,1f),new(s*1.04f,.52f,.77f),new(s*1.045f,.52f,-.93f));
                    for(int l=0;l<(variant==1?2:5);l++)
                        side.Tube(trimGlow,new[]{new Vector3(s*1.112f,.341f,-.94f+l*.14f),new Vector3(s*1.113f,.35f,-.53f+l*.14f)},.011f,6);
                }
                finishGroups[2][variant]=Store(side,"Sill assembly "+variant,shell);

                var tailParts=new MeshBuilder();
                Face(tailParts,trimMetal,new(-.94f,.342f,-2.70f),new(.94f,.342f,-2.70f),new(.72f,.20f,-2.91f),new(-.72f,.20f,-2.91f));
                int fins=variant==1?4:8;
                for(int k=0;k<fins;k++)
                {
                    float x=-.62f+k*1.24f/(fins-1);
                    Face(tailParts,dark,new(x,.345f,-2.62f),new(x,.345f,-2.92f),new(x,.18f,-2.90f),new(x,.171f,-2.67f));
                }
                if(variant==2)
                    tailParts.Tube(trimGlow,new[]{new Vector3(-.81f,.49f,-2.87f),new Vector3(-.64f,.55f,-2.91f),new Vector3(.64f,.55f,-2.91f),new Vector3(.81f,.49f,-2.87f)},.013f,7);
                finishGroups[3][variant]=Store(tailParts,"Rear diffuser "+variant,shell);

                var roofParts=new MeshBuilder();
                if (variant==2)
                {
                    roofParts.Box(dark,new(-.30f,1.389f,-.41f),new(.30f,1.47f,-.14f));
                    roofParts.Tube(trimMetal,new[]{new Vector3(-.25f,1.46f,-.37f),new Vector3(-.25f,1.65f,-.49f)},.012f,7);
                    roofParts.Tube(trimMetal,new[]{new Vector3(.25f,1.46f,-.37f),new Vector3(.25f,1.68f,-.52f)},.012f,7);
                    roofParts.Tube(trimGlow,new[]{new Vector3(-.26f,1.46f,-.13f),new Vector3(.26f,1.46f,-.13f)},.015f,8);
                }
                else roofParts.Box(customPaint,new(-.17f,1.390f,-.35f),new(.17f,1.408f,-.12f));
                finishGroups[4][variant]=Store(roofParts,"Roof equipment "+variant,shell);

                if(variant==2)
                {
                    var foil=new MeshBuilder();
                    for (int s=-1;s<=1;s+=2)
                        foil.Tube(dark,new[]{new Vector3(s*.64f,.72f,-2.24f),new Vector3(s*.78f,1.17f,-2.49f)},.045f,9);
                    Face(foil,customPaint,new(-1.04f,1.22f,-2.68f),new(1.04f,1.22f,-2.68f),new(.89f,1.16f,-2.28f),new(-.89f,1.16f,-2.28f));
                    foil.Tube(trimMetal,new[]{new Vector3(-1.04f,1.221f,-2.68f),new Vector3(1.04f,1.221f,-2.68f)},.024f,9);
                    finishGroups[5][variant]=Store(foil,"Sweep wing",shell);
                }

                // Each rim rotates with the existing suspension and wheel mesh.
                int count=variant==1?6:12;
                for(int w=0;w<wheelMesh.Length;w++)
                {
                    var wheel=new MeshBuilder();
                    var ring=new List<Vector3>();
                    Vector3 Polar(float angle,float radius,float x) => new(-x,Mathf.Sin(angle)*radius,Mathf.Cos(angle)*radius);
                    for(int r=0;r<=64;r++) ring.Add(Polar(r*Mathf.PI/32,.321f,.182f));
                    wheel.Tube(trimMetal,ring,.014f,8);
                    for(int j=0;j<count;j++)
                    {
                        float a=j*Mathf.PI*2/count;
                        Face(wheel,trimMetal,Polar(a-.14f,.054f,.22f),Polar(a+.13f,.054f,.22f),
                            Polar(a+.08f,.307f,.184f),Polar(a-.04f,.307f,.184f));
                    }
                    wheel.Tube(trimGlow,new[]{new Vector3(-.22f,0,0),new Vector3(-.245f,0,0)},.052f,12);
                    rimParts[variant,w]=Store(wheel,"Forged rim "+variant,wheelMesh[w],false);
                }
            }
        }

        readonly GameObject[,] rimParts=new GameObject[3,4];

        internal void ApplyWorkshopDesign(CabDesign design)
        {
            if (customPaint==null || design==null) return;
            design.Normalize();
            var lacquer=CabDesign.ColorOf(design.paint).linear;
            var accent=CabDesign.ColorOf(design.trim).linear;
            var signal=CabDesign.ColorOf(design.light).linear;
            Color basePigment=design.livery switch
            {
                1=>new Color(.36f,.68f,.61f),
                2=>new Color(.74f,.28f,.25f),
                _=>new Color(.87f,.89f,.90f)
            };
            customPaint.SetColor(Mats.BaseColor,lacquer*basePigment*.67f);
            customPaint.SetFloat(Smoothness,design.gloss); customPaint.SetFloat(Metallic,design.metal);
            trimMetal.SetColor(Mats.BaseColor,accent*.75f);
            trimMetal.SetFloat(Smoothness,Mathf.Lerp(.39f,.84f,design.gloss));
            trimGlow.SetColor(Mats.BaseColor,signal);
            trimGlow.SetColor(Mats.EmissiveColor,signal*Mathf.Lerp(12,205,design.glow));
            if (under) { under.color=CabDesign.ColorOf(design.light); under.intensity=Mathf.Lerp(35,440,design.glow); }

            Material livery=design.livery==3?customPaint:Mats.Model("cab3",Screens.LiveryMat(design.livery).Replace("HY_taxi","T3_Body"));
            if (design.livery!=3)
            {
                legacyPaint.CopyPropertiesFromMaterial(livery);
                legacyPaint.SetColor(Mats.BaseColor,livery.GetColor(Mats.BaseColor)*lacquer);
                legacyPaint.SetFloat(Smoothness,design.gloss);
                legacyPaint.SetFloat(Metallic,design.metal);
                livery=legacyPaint;
            }
            foreach (var (renderer,slot) in paintSlots)
            {
                var materials=renderer.sharedMaterials;
                if (materials[slot]==livery) continue;
                materials[slot]=livery;
                renderer.sharedMaterials=materials;
            }
            foreach(var mesh in stockBody)
                if(mesh) mesh.enabled=design.body==0 || (stockWing && mesh.gameObject==stockWing) || (stockSign && mesh.gameObject==stockSign);
            if(stockWing)
            {
                stockWing.SetActive(design.wing==0);
                float wingOffset=design.body switch {1=>-.09f,2=>.028f,_=>0};
                stockWing.transform.localPosition=Vector3.up*wingOffset;
            }
            float roofOffset=design.body switch {1=>-.105f,2=>.080f,_=>0};
            if (stockSign)
            {
                stockSign.SetActive(design.roof==0);
                stockSign.transform.localPosition=Vector3.up*roofOffset;
            }
            for (int variant=1;variant<=2;variant++)
                finishGroups[4][variant].transform.localPosition=Vector3.up*roofOffset;

            int[] choices={design.body,design.nose,design.side,design.tail,design.roof,design.wing,design.rims};
            for(int group=0;group<6;group++)
            for(int variant=1;variant<=2;variant++)
            {
                var part=finishGroups[group][variant];
                if(part) part.SetActive(choices[group]==variant);
            }
            for(int variant=1;variant<=2;variant++)
            for(int wheel=0;wheel<4;wheel++)
                rimParts[variant,wheel].SetActive(design.rims==variant);
        }
    }
}
