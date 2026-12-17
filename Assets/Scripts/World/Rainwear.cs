using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace NightShift
{
    public partial class Peds
    {
        // Draft each garment in bind space. Shared rings across joints keep the fabric closed as the skeleton moves.
        void Wardrobe(GameObject root, Dictionary<string,Transform> rig,int style,Material jacket,Material jeans,Material leather,Material piping)
        {
            var bones=new List<Transform>();var bind=new List<Matrix4x4>();
            int Joint(string name){
                var t=rig[name];int i=bones.IndexOf(t);if(i>=0)return i;
                bones.Add(t);bind.Add(t.worldToLocalMatrix*root.transform.localToWorldMatrix);return bones.Count-1;
            }
            var pts=new List<Vector3>();var uv=new List<Vector2>();var weights=new List<BoneWeight>();
            var faces=new List<int>[] {new(),new(),new(),new()};
            const int n=32;
            int hips=Joint("hips"),spine=Joint("spine"),chest=Joint("chest");
            bool longCoat=style==3||style==5||style==11||style==12;
            float fit=style%3==0?1.045f:style%3==1?.933f:1;
            void Garment(int start,int end,bool torso,bool arm,params (float h,float w,float d)[] rows)
            {
                
                float hinge=arm?.282f:.40f;
                var local=bind[start].inverse;
                var upper=bind[end].inverse;
                var elbow=local.MultiplyPoint3x4(new Vector3(0,0,-hinge));
                var delta=elbow-upper.MultiplyPoint3x4(Vector3.zero);
                for(int j=0;j<rows.Length;j++){
                    var (h,w,d)=rows[j];
                    float f=SmoothStep(0,1,InverseLerp(hinge-.086f,hinge+.086f,h));
                    int a=start,b=end;
                    if(torso){
                        a=h<.21f?hips:spine;b=h<.21f?spine:chest;
                        f=h<.21f?SmoothStep(0,1,InverseLerp(.02f,.21f,h)):SmoothStep(0,1,InverseLerp(.21f,.4f,h));
                    }
                    float crease=torso?Exp(-Pow((h-.085f)/.105f,2)):Exp(-Pow((h-hinge)/.105f,2))+.42f;
                    for(int k=0;k<=n;k++){
                        float t=k*2*PI/n-PI/2;
                        if(torso && Abs(k-16)==1)t=PI*.5f+(k-16)*.032f;
                        float x=Cos(t),y=Sin(t);
                        float tension=Sin(h*103+2.8f*x+Sin(3*t+8*h))+Sin(6*t-19*h)*.54f;
                        float ripple=.0036f*crease*tension+.0022f*Sin(9*t+7*h+style);
                        float r=w+ripple,s=d+ripple;
                        if(torso && h>.11f)r*=Lerp(1,fit,InverseLerp(.11f,.33f,h));
                        if(torso && k==16)s+=.003f;
                        if(torso && h>.395f && h<.462f && (k==13||k==19))s+=.003f;
                        if(!torso && (k==8||k==24))r+=.002f;
                        var v=new Vector3(x*r,y*s,-h);
                        var p=local.MultiplyPoint3x4(v);
                        if(!torso){
                            var other=upper.MultiplyPoint3x4(v+new Vector3(0,0,hinge))+delta;
                            p=Vector3.Lerp(p,other,f);
                        }
                        // Unity expects the strongest influence in slot zero.
                        pts.Add(p);
                        weights.Add(f > .5f
                            ? new BoneWeight { boneIndex0 = b, boneIndex1 = a, weight0 = f, weight1 = 1 - f }
                            : new BoneWeight { boneIndex0 = a, boneIndex1 = b, weight0 = 1 - f, weight1 = f });
                        uv.Add(new Vector2((float)k/n,h*(torso?1:1.85f)));
                        if(j==0||k==0)continue;
                        int mat=torso||arm?0:1;
                        if(torso&&(k==16||k==17||j<=2))mat=2;
                        if(arm && h>.46f || !arm&&!torso&&h>.714f)mat=2;
                        if(arm && style%2==0 && h>.135f&&h<.16f)mat=3;
                        if(!torso && !arm && j==rows.Length-3)mat=2;
                        int i=pts.Count-n-3;
                        faces[mat].AddRange(new[]{i,i+n+1,i+1,i+1,i+n+1,i+n+2});
                    }
                }
            }
            float hem=longCoat?-.31f:-.112f;
            Garment(hips,chest,true,false,(hem,.212f,.157f),(hem+.006f,.224f,.16f),(hem+.014f,.224f,.16f),
                (hem+.036f,.222f,.158f),(-.044f,.211f,.144f),(.006f,.193f,.133f),(.038f,.185f,.134f),
                (.067f,.18f,.127f),(.084f,.181f,.132f),(.108f,.172f,.125f),(.134f,.171f,.121f),
                (.157f,.166f,.12f),(.18f,.166f,.118f),(.211f,.169f,.12f),(.255f,.174f,.123f),
                (.30f,.181f,.128f),(.351f,.199f,.137f),(.394f,.219f,.143f),(.437f,.242f,.134f),
                (.462f,.253f,.123f),(.491f,.26f,.114f),(.519f,.244f,.109f),(.541f,.205f,.104f),(.553f,.163f,.099f),(.565f,.089f,.083f));
            foreach(string side in new[]{".L",".R"}){
                Garment(Joint("upperarm"+side),Joint("forearm"+side),false,true,
                  (-.058f,.006f,.005f),(-.048f,.052f,.052f),(-.04f,.068f,.066f),(-.018f,.085f,.077f),
                  (.017f,.093f,.09f),(.065f,.091f,.089f),(.11f,.084f,.084f),(.135f,.081f,.083f),(.149f,.081f,.082f),
                  (.18f,.078f,.078f),(.213f,.074f,.076f),(.233f,.077f,.079f),(.25f,.071f,.074f),(.264f,.073f,.074f),
                  (.28f,.071f,.072f),(.298f,.072f,.075f),(.32f,.076f,.078f),(.353f,.071f,.074f),
                  (.387f,.068f,.067f),(.42f,.062f,.065f),(.441f,.063f,.064f),(.454f,.06f,.06f),
                  (.468f,.051f,.052f),(.477f,.052f,.053f),(.51f,.046f,.047f),(.514f,.032f,.036f));
                Garment(Joint("thigh"+side),Joint("shin"+side),false,false,
                  (-.04f,.079f,.095f),(.016f,.099f,.117f),(.09f,.1f,.113f),(.13f,.096f,.107f),
                  (.19f,.094f,.105f),(.26f,.084f,.091f),(.307f,.078f,.085f),(.334f,.08f,.085f),
                  (.356f,.075f,.081f),(.374f,.074f,.08f),(.398f,.072f,.081f),(.423f,.072f,.079f),
                  (.443f,.075f,.078f),(.463f,.074f,.079f),(.496f,.077f,.081f),(.546f,.077f,.079f),
                  (.607f,.069f,.072f),(.662f,.062f,.066f),(.69f,.064f,.067f),(.712f,.063f,.064f),
                  (.721f,.065f,.068f),(.73f,.065f,.068f),(.783f,.057f,.057f),(.804f,.056f,.054f));
            }
            var mesh=new Mesh{name="Rainwear "+style,subMeshCount=4};
            mesh.SetVertices(pts);mesh.SetUVs(0,uv);
            for(int i=0;i<4;i++)mesh.SetTriangles(faces[i],i);
            mesh.bindposes=bind.ToArray();mesh.boneWeights=weights.ToArray();mesh.RecalculateNormals();
            var normals=mesh.normals;
            for(int i=0;i<normals.Length;i+=n+1)normals[i]=normals[i+n]=(normals[i]+normals[i+n]).normalized;
            mesh.normals=normals;mesh.RecalculateTangents();mesh.RecalculateBounds();
            var go=new GameObject("Rainwear");go.transform.SetParent(root.transform,false);
            var skin=go.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;skin.bones=bones.ToArray();skin.rootBone=root.transform;
            skin.sharedMaterials=new[]{jacket,jeans,leather,piping};skin.localBounds=new Bounds(Vector3.up,new Vector3(2.4f,2.6f,2.4f));
            skin.quality=SkinQuality.Bone2;clothing.Add(mesh);
        }
    }
}
