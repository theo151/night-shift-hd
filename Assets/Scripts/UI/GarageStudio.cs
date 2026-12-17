using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    /// <summary>An isolated live vehicle bay. The city camera settings are restored when the bay closes.</summary>
    public sealed class GarageStudio : MonoBehaviour
    {
        public static GarageStudio I;
        public static readonly Vector3 Center = new(-2350, 175, -2350);
        const int StageLayer = 28;
        internal const float DeckHeight = -.003f;
        internal static bool Presenting => I && I.gameObject.activeInHierarchy && ChaseCam.I && ChaseCam.I.orbitMode=="workshop";
        readonly List<Mesh> stageMeshes = new();
        readonly List<Material> stageMaterials = new();
        int formerMask;
        float formerFar;
        bool formerUpscale, formerDlss;
        HDAdditionalCameraData.ClearColorMode formerClear;
        Color formerBackground;
        FrameSettings formerSettings;
        FrameSettingsOverrideMask formerOverrides;
        Vector3 formerCabPosition, formerCabForward;
        float angle, desired = 25;
        public string AngleName => Mathf.Abs(Mathf.DeltaAngle(25,desired))<12 ? "Front" : Mathf.Abs(Mathf.DeltaAngle(93,desired))<12 ? "Profile" : "Rear";

        public static GarageStudio Open()
        {
            if (!I)
            {
                var room = new GameObject("Moss workshop");
                I=room.AddComponent<GarageStudio>();
                DontDestroyOnLoad(room);
                I.Build();
            }
            if (I.gameObject.activeSelf && ChaseCam.I.orbitMode == "workshop") return I;
            I.gameObject.SetActive(true);
            var game=Game.I;
            var car=game.car;
            I.formerCabPosition=car.transform.position;
            I.formerCabForward=car.transform.forward;
            car.Place(Center,Vector3.forward);
            car.ParkForScene();
            Cab.I.Interior(false);
            var cam=Look.I.cam;
            var hd=Look.I.hdCam;
            I.formerMask=cam.cullingMask;
            I.formerFar=cam.farClipPlane;
            I.formerUpscale=hd.allowDynamicResolution;
            I.formerDlss=hd.allowDeepLearningSuperSampling;
            I.formerClear=hd.clearColorMode;
            I.formerBackground=hd.backgroundColorHDR;
            I.formerSettings=hd.renderingPathCustomFrameSettings;
            I.formerOverrides=hd.renderingPathCustomFrameSettingsOverrideMask;
            var frame=I.formerSettings;
            var overrides=I.formerOverrides;
            frame.SetEnabled(FrameSettingsField.Volumetrics,false);
            overrides.mask[(uint)FrameSettingsField.Volumetrics]=true;
            hd.renderingPathCustomFrameSettings=frame;
            hd.renderingPathCustomFrameSettingsOverrideMask=overrides;
            hd.allowDynamicResolution=false;
            hd.allowDeepLearningSuperSampling=false;
            hd.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR=new Color(.013f,.020f,.027f);
            cam.cullingMask=1<<StageLayer | 1<<8;
            cam.farClipPlane=52;
            ChaseCam.I.enabled=true;
            ChaseCam.I.cine=false;
            ChaseCam.I.orbit=true;
            ChaseCam.I.orbitMode="workshop";
            I.angle=I.desired=25;
            Cab.I.SetWorkshopWheelContact(car.veh,Center.y+DeckHeight);
            return I;
        }

        public static void Close()
        {
            if (!I || !I.gameObject.activeSelf || !ChaseCam.I || ChaseCam.I.orbitMode!="workshop") return;
            var look=Look.I;
            look.cam.cullingMask=I.formerMask;
            look.cam.farClipPlane=I.formerFar;
            var hd=look.hdCam;
            hd.allowDynamicResolution=I.formerUpscale;
            hd.allowDeepLearningSuperSampling=I.formerDlss;
            hd.clearColorMode=I.formerClear;
            hd.backgroundColorHDR=I.formerBackground;
            hd.renderingPathCustomFrameSettings=I.formerSettings;
            hd.renderingPathCustomFrameSettingsOverrideMask=I.formerOverrides;
            ChaseCam.I.orbit=false;
            ChaseCam.I.orbitMode="";
            var car=Game.I.car;
            car.ResumeFromScene();
            car.Place(I.formerCabPosition,I.formerCabForward);
            I.gameObject.SetActive(false);
        }

        public void View(int choice) => desired=choice switch {1=>93,2=>155,_=>25};

        public void CameraPose(float dt,out Vector3 eye,out Vector3 target,out float lens)
        {
            angle=Mathf.LerpAngle(angle,desired,1-Mathf.Exp(-dt*6));
            float rad=angle*Mathf.Deg2Rad;
            eye=Center+new Vector3(7.8f*Mathf.Sin(rad),2.14f,7.8f*Mathf.Cos(rad));
            Vector3 right=Vector3.Cross(Vector3.up,(Center-eye).normalized);
            target=Center+Vector3.up*.69f+right*1.55f;
            lens=43;
        }

        void Build()
        {
            transform.position=Center;
            var concrete=Mats.City("Wall_concrete");
            var matte=Mats.City("Fascia");
            var steel=Mats.City("Frame");
            var enamel=Mats.City("PaintYellow");
            var lineA=Glow("Cold fluorescent",new Color(.48f,.76f,1f),38);
            var lineB=Glow("Service work light",new Color(1f,.49f,.23f),24);
            var stage=new MeshBuilder();

            stage.Box(concrete,new(-13,-.20f,-12),new(13,-.055f,12));
            stage.Box(matte,new(-4.5f,-.048f,-4.7f),new(4.5f,-.015f,4.7f));
            var deck=new Material(steel) {name="Brushed turntable deck"};
            deck.SetFloat("_Smoothness",.38f);
            deck.SetFloat("_SmoothnessRemapMin",.18f);
            deck.SetFloat("_SmoothnessRemapMax",.48f);
            stageMaterials.Add(deck);
            stage.Box(deck,new(-3.6f,-.024f,-3.7f),new(3.6f,DeckHeight,3.7f));
            stage.Box(matte,new(-11.4f,5.16f,-11.2f),new(11.4f,5.51f,11.3f));
            stage.Box(concrete,new(-11.3f,0,-11f),new(-10.94f,5.40f,11f));
            stage.Box(concrete,new(10.94f,0,-11f),new(11.3f,5.40f,11f));
            stage.Box(matte,new(-11,0,10.9f),new(11,5.4f,11.2f));
            for(int i=0;i<10;i++)
            {
                float z=-9.8f+i*2.05f;
                stage.Box(steel,new(10.54f,.35f,z),new(10.93f,4.91f,z+.08f));
                stage.Tube(lineB,new[]{new Vector3(10.46f,.53f,z+.08f),new Vector3(10.46f,1.68f,z+.08f)},.017f,6);
            }

            for(int side=-1;side<=1;side+=2)
            {
                for(int k=0;k<7;k++)
                {
                    float z=-4.3f+k*1.37f;
                    stage.Tube(enamel,new[]{new Vector3(side*4.24f,-.009f,z),new Vector3(side*4.48f,-.01f,z+.35f)},.022f,5);
                }
                float left=side<0?-10.5f:7.2f;
                stage.Box(matte,new(left,0,-9.6f),new(left+3.4f,4.6f,-9.2f));
                for(int rib=0;rib<5;rib++)
                {
                    float x=left+.20f+rib*.62f;
                    stage.Box(steel,new(x,.06f,-9.22f),new(x+.09f,4.8f,-8.99f));
                }
                stage.Tube(lineB,new[]{new Vector3(side*6.3f,1.25f,-9.03f),new Vector3(side*10.1f,1.25f,-9.03f)},.029f,6);
            }

            stage.Box(concrete,new(-11,0,-11.1f),new(11,5.3f,-10.8f));
            stage.Box(matte,new(-4.4f,.23f,-10.75f),new(4.4f,4.85f,-10.42f));
            for(int rib=0;rib<22;rib++)
            {
                float h=.45f+rib*.193f;
                stage.Tube(steel,new[]{new Vector3(-4.31f,h,-10.40f),new Vector3(4.31f,h,-10.40f)},.025f,5);
            }
            for(int bay=0;bay<4;bay++)
            {
                float z=-8.5f+bay*5.4f;
                stage.Box(matte,new(-7.5f,4.85f,z),new(7.5f,5.14f,z+.29f));
                stage.Tube(lineA,new[]{new Vector3(-5.65f,4.78f,z+.16f),new Vector3(5.65f,4.78f,z+.16f)},.046f,8);
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*7.5f;
                    stage.Tube(steel,new[]{new Vector3(x,0,z+.16f),new Vector3(x,4.99f,z+.16f)},.11f,6);
                    stage.Tube(lineA,new[]{new Vector3(x-side*.11f,.64f,z+.37f),new Vector3(x-side*.11f,2.32f,z+.37f)},.026f,7);
                }
            }

            var ring=new List<Vector3>();
            for(int i=0;i<=96;i++)
            {
                float a=i*2*Mathf.PI/96;
                ring.Add(new Vector3(Mathf.Sin(a)*3.12f,.012f,Mathf.Cos(a)*3.12f));
            }
            stage.Tube(steel,ring,.012f,6);
            stage.Bake("Workshop shell",transform);
            foreach(var part in GetComponentsInChildren<MeshFilter>(true)) stageMeshes.Add(part.sharedMesh);

            Spot("Large overhead key",new(-3.4f,4.8f,2.9f),new(0,.45f,0),new Color(.82f,.93f,1f),8300,83,true);
            Spot("Cool side fill",new(4.3f,2.8f,2f),new(0,.65f,0),new Color(.43f,.74f,1f),5200,76,false);
            Spot("Sodium backlight",new(-1.8f,3.3f,-5.3f),new(0,.56f,0),new Color(1f,.57f,.29f),6800,66,false);
            foreach(var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer=StageLayer;
        }

        Material Glow(string label,Color color,float intensity)
        {
            var material=new Material(Mats.City("LampCool")) {name=label};
            material.SetColor(Mats.BaseColor,color.linear);
            material.SetColor(Mats.EmissiveColor,color.linear*intensity);
            stageMaterials.Add(material);
            return material;
        }

        void Spot(string label,Vector3 at,Vector3 target,Color color,float lumen,float width,bool shadows)
        {
            var node=new GameObject(label);
            node.transform.SetParent(transform,false);
            node.transform.localPosition=at;
            node.transform.localRotation=Quaternion.LookRotation(target-at);
            var light=node.AddComponent<Light>();
            node.AddHDLight(LightType.Spot);
            light.type=LightType.Spot; light.range=19; light.spotAngle=width; light.innerSpotAngle=width*.66f;
            light.color=color; light.lightUnit=LightUnit.Lumen; light.intensity=lumen;
            light.shadows=shadows?LightShadows.Soft:LightShadows.None;
            var hd=node.GetComponent<HDAdditionalLightData>();
            hd.volumetricDimmer=0;
            if(shadows) hd.SetShadowResolution(1024);
        }

        void OnDestroy()
        {
            foreach(var mesh in stageMeshes) if(mesh) Destroy(mesh);
            foreach(var material in stageMaterials) if(material) Destroy(material);
        }
    }
}
