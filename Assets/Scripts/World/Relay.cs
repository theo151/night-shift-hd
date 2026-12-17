using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    public partial class City
    {
        public static readonly Vector3 RelayPad = new(301,62,192);
        const string RelayAssets = "Afterlight/";
        GameObject relayResidence;
        GameObject RelayResidence => relayResidence ? relayResidence : relayResidence = Resources.Load<GameObject>(RelayAssets+"Residences");
        public bool HasRelay { get; private set; }

        void BuildRelay()
        {
            if (!HasSkyline || !RelayResidence) return;
            var site = new GameObject("Kestrel Relay").transform;
            site.SetParent(root,false);

            Material Finish(string label, string stock, string texture, Color tint)
            {
                var material = new Material(Resources.Load<Material>("Mats/City/"+stock)) { name = label };
                var albedo = Resources.Load<Texture2D>(RelayAssets+texture+"_a");
                var normals = Resources.Load<Texture2D>(RelayAssets+texture+"_n");
                var mask = Resources.Load<Texture2D>(RelayAssets+texture+"_m");
                if (albedo)
                {
                    material.SetTexture("_BaseColorMap",albedo);
                    material.EnableKeyword("_BASECOLORMAP");
                }
                material.SetTexture("_NormalMap",normals);
                material.SetTexture("_MaskMap",mask);
                if (normals) material.EnableKeyword("_NORMALMAP"); else material.DisableKeyword("_NORMALMAP");
                if (mask) material.EnableKeyword("_MASKMAP"); else material.DisableKeyword("_MASKMAP");
                material.SetTextureScale("_BaseColorMap",Vector2.one);
                material.SetTextureOffset("_BaseColorMap",Vector2.zero);
                material.SetColor("_BaseColor",tint);
                material.SetFloat("_NormalScale",.82f);
                material.SetFloat("_SmoothnessRemapMin",.08f);
                material.SetFloat("_SmoothnessRemapMax",.74f);
                skylineMaterials.Add(material);
                return material;
            }
            var finishes = new Dictionary<string,Material>(StringComparer.OrdinalIgnoreCase)
            {
                ["painted_plaster_wall"] = Finish("Faded mineral plaster","Wall_concrete","painted_plaster_wall",new Color(.78f,.79f,.73f)),
                ["concrete_layers_02"] = Finish("Weathered shuttered concrete","Wall_concrete","concrete_layers_02",new Color(.84f,.84f,.81f)),
                ["concrete_wall_008"] = Finish("Aggregate concrete","Wall_concrete","concrete_wall_008",new Color(.78f,.80f,.76f)),
                ["windows"] = Finish("Relay glazing","Curtain","windows",new Color(.11f,.17f,.19f)),
                ["transmission"] = M("Curtain")
            };

            var residence = Instantiate(RelayResidence,new Vector3(301,City.Kerb,217),Quaternion.identity,site);
            residence.name="Kestrel residences";
            foreach (var face in residence.GetComponentsInChildren<MeshRenderer>())
            {
                var materials=face.sharedMaterials;
                for (int i=0;i<materials.Length;i++)
                {
                    var source=materials[i];
                    materials[i]=source && finishes.TryGetValue(source.name,out var finish) ? finish : finishes["concrete_layers_02"];
                }
                face.sharedMaterials=materials;
                face.gameObject.layer=10;
                if (face.TryGetComponent<MeshFilter>(out var filter))
                    face.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
            }

            var b=new MeshBuilder();
            var con=finishes["concrete_layers_02"];
            var steel=M("Metal");
            var brass=M("Trim");
            var ivory=M("LampCool");
            var marker=M("LanternW");
            var asphalt=M("Asphalt");
            Vector3 At(float x,float y,float z)=>RelayPad+new Vector3(x,y,z);
            void Box(Material material,Vector3 position,Vector3 size)
                =>b.Box(material,position-size*.5f,position+size*.5f);

            Box(con,At(0,-.87f,1.0f),new Vector3(26,1.6f,29));
            Box(asphalt,At(0,-.08f,1.0f),new Vector3(25.8f,.16f,28.8f));
            for (int side=-1;side<=1;side+=2)
            {
                float x=side*12.55f;
                Box(brass,At(x,.38f,1.05f),new Vector3(.32f,.76f,28.8f));
                Box(ivory,At(x,.78f,1.05f),new Vector3(.12f,.065f,28.8f));
                b.Tube(steel,new[]{At(x,-1.65f,-12.7f),At(x,-8.9f,12.3f),At(x,-1.65f,14.95f)},.38f,6);
                b.Tube(con,new[]{At(x,-1.65f,-4.5f),At(x,-6.5f,13.7f)},.28f,6);
                Box(marker,At(x,.08f,-13.45f),new Vector3(1.1f,.16f,.39f));
            }
            for (int i=0;i<32;i++)
            {
                if (i%4==3) continue;
                Vector3 Polar(int j,float r)
                {
                    float a=j*Mathf.PI/16;
                    return At(r*Mathf.Cos(a),.021f,r*Mathf.Sin(a));
                }
                b.QuadW(i%8==0?marker:ivory,Polar(i+1,5.8f),Polar(i+1,5.58f),Polar(i,5.58f),Polar(i,5.8f));
            }
            var paint=M("PaintWhite");
            Box(paint,At(-.86f,.018f,0),new Vector3(.24f,.026f,2.6f));
            Box(paint,At(.86f,.018f,0),new Vector3(.24f,.026f,2.6f));
            Box(paint,At(0,.018f,0),new Vector3(1.5f,.026f,.24f));

            Box(con,At(-8.9f,.46f,7.45f),new Vector3(5.7f,.92f,3.9f));
            Box(M("Dark"),At(-8.9f,.94f,7.45f),new Vector3(5.45f,.04f,3.63f));
            // The planted maintenance court uses the same scanned foliage as the district.
            var weeds=Resources.LoadAll<GameObject>("Megascans/curbside_weeds_ujzjfexja");
            for (int i=0;i<weeds.Length && i<9;i++)
            {
                var plant=Instantiate(weeds[i],At(-11.1f+(i%5)*1.07f,.98f,6.65f+(i/5)*1.15f),Quaternion.Euler(0,i*67,0),site);
                plant.transform.localScale*=1.25f;
            }

            var unitAsset=Resources.Load<GameObject>(RelayAssets+"ServiceUnit");
            if (unitAsset)
            {
                var charger=At(9.8f,.20f,6.7f);
                var basePlate=charger-Vector3.up*.1f;
                Box(steel,basePlate,new Vector3(2.65f,.20f,2.2f));
                Box(marker,basePlate+new Vector3(0,.093f,-.96f),new Vector3(1.85f,.04f,.08f));
                Box(con,charger+new Vector3(0,1.27f,.75f),new Vector3(2.6f,2.55f,.39f));
                Box(ivory,charger+new Vector3(0,2.43f,.29f),new Vector3(1.65f,.06f,.29f));
                var unit=Instantiate(unitAsset,charger,Quaternion.Euler(0,196,0),site);
                var shell=Finish("Service unit enamel","Wall_concrete","service",Color.white);
                shell.SetTexture("_EmissiveColorMap",Resources.Load<Texture2D>(RelayAssets+"service_e"));
                shell.SetColor("_EmissiveColor",new Color(.9f,1.7f,1.25f));
                shell.EnableKeyword("_EMISSIVE_COLOR_MAP");
                foreach (var part in unit.GetComponentsInChildren<MeshRenderer>()) part.sharedMaterial=shell;
                StreetSound.Add(unit.transform,"vent",charger,.14f,9,.67f);
                WallWash(charger+new Vector3(0,2.36f,.2f),Vector3.down,new Color(.70f,1,.88f),7,620,81);
            }

            var platform=b.Bake("Kestrel Relay landing deck",site);
            platform.layer=10;
            AddBox(platform,At(0,-.8f,1.0f),new Vector3(26,1.6f,29));
            for (int side=-1;side<=1;side+=2)
                AddBox(platform,At(side*12.55f,.38f,1.05f),new Vector3(.32f,.76f,28.8f));
            Steam.Vent(At(-10.1f,.93f,12.8f),site,new Vector3(.16f,1,-.31f),1.31f,true);
            StreetSound.Add(site,"market",At(-7.2f,1.45f,8.5f),.42f,27,.81f);
            HasRelay=true;
        }
    }
}
