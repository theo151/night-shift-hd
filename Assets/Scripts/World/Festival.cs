using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace NightShift{
public partial class City{
    readonly List<(Transform t,Vector3 center,float phase)> procession=new();
    readonly List<Material> paper=new();
    Material Silk(float r,float g,float b){
        var m=new Material(M("LanternW"));
        m.SetColor("_EmissiveColor",new Color(r,g,b));m.SetColor("_BaseColor",new Color(.09f,.045f,.028f));
        paper.Add(m);return m;
    }
    void Festival(){
        if(Th.key!="lantern" && Th.key!="drowned")return;
        Material gold=Silk(58,21,3),red=Silk(26,1.1f,.34f),cream=Silk(66,44,22),blue=Silk(.5f,19,28),indigo=Silk(.18f,2,6);
        var ink=M("Fascia");
        GameObject Fish(int variant){
            var b=new MeshBuilder();
            Material primary=variant==0?red:variant==1?blue:cream;
            Material edge=variant==1?cream:gold;
            Vector3 Skin(float u,float a,float extra=0){
                float rad=.91f*Pow(Max(.001f,Sin(PI*Pow(u,.67f))),.53f)*(1.04f-.56f*u)+.105f;
                return new Vector3(4.85f*u-2.4f,Sin(a)*(rad+extra)+.17f*Sin(5*u),Cos(a)*(.76f*rad+extra)+.52f*Sin(5*u));
            }
            void Cloth(Material m,Vector3 a,Vector3 c,Vector3 d,Vector3 e){b.QuadW(m,a,c,d,e);b.QuadW(m,e,d,c,a);}
            for(int j=0;j<32;j++){
                float u=j/32f,v=(j+1)/32f;
                for(int k=0;k<28;k++){
                    float a=k*PI/14,c=(k+1)*PI/14;
                    float field=Sin(u*18+Cos(a*3))+Cos(a*4-u*10)+.6f*Sin(a*7+u*16);
                    var shade=field>.94f?(variant==2?red:cream):field< -1.35f?indigo:primary;
                    if(j==0||j==31||j==7)shade=edge;
                    Cloth(shade,Skin(u,a),Skin(u,c),Skin(v,c),Skin(v,a));
                }
                if(j%2==0){
                    var ring=new List<Vector3>();
                    for(int k=0;k<=28;k++)ring.Add(Skin(u,k*PI/14,.009f));
                    b.Tube(ink,ring,.013f,5);
                }
            }
            foreach(int s in new[]{-1,1}){
                float angle=s==1?0:PI;
                var eye=Skin(.13f,angle,.042f);
                for(int j=0;j<24;j++){
                    Vector3 Rim(int k,float r)=>eye+new Vector3(Cos(k*PI/12)*r,Sin(k*PI/12)*r,0);
                    Cloth(edge,Rim(j,.168f),Rim(j+1,.168f),Rim(j+1,.12f),Rim(j,.12f));
                    Cloth(ink,Rim(j,.12f),Rim(j+1,.12f),eye,eye);
                }
                Vector3 Fan(float t,float w,bool tail){
                    var p=Skin(tail?1:.29f,angle);
                    if(tail)return p+new Vector3(t*(1.19f+.64f*w),s*(.07f+t*(.17f+1.05f*w)),t*(.39f+.34f*Sin(t*5+w)));
                    return p+new Vector3(t*(1.44f-.83f*w),-.55f*t+.32f*t*w,s*t*(.63f+.68f*w));
                }
                foreach(bool tail in new[]{true,false})for(int j=0;j<10;j++){
                    float w=j*.1f;var ray=new List<Vector3>();
                    for(int k=0;k<10;k++){
                        float t=k*.1f;
                        Cloth(j==9?edge:primary,Fan(t,w,tail),Fan(t+.1f,w,tail),Fan(t+.1f,w+.1f,tail),Fan(t,w+.1f,tail));
                        ray.Add(Fan(t,w,tail));
                    }
                    b.Tube(j%2==0?edge:ink,ray,.014f);
                }
                for(int j=0;j<3;j++){
                    var trail=new List<Vector3>();
                    for(int k=0;k<=38;k++){
                        float t=k/38f;
                        trail.Add(Fan(1,.42f+j*.24f,true)+new Vector3(t*(2.1f+j*.32f),.37f*Sin(t*6)*s-.66f*t,.38f*Sin(t*7+j)*t));
                    }
                    b.Tube(j==1?cream:edge,trail,.014f,5);
                }
            }
            return b.Bake("Silk koi",root,false);
        }
        var school=new GameObject[3];
        if(Th.key=="lantern"){
            // Keep the silk well below the rail beams and above the tallest road traffic.
            void Drift(int type,Vector3 c,float size,float phase){
                var koi=school[type]?Instantiate(school[type],root):school[type]=Fish(type);
                koi.transform.localScale=Vector3.one*size;
                koi.transform.position=c;
                procession.Add((koi.transform,c,phase));
            }
            Drift(0,new Vector3(171,6.9f,191),.88f,1);
            Drift(2,new Vector3(175,7.4f,196),.54f,4);
            Drift(1,new Vector3(173,7.1f,236),.79f,6);
            Drift(2,new Vector3(168,6.55f,231),.46f,9);
            SpillLight(new Vector3(171,6,191),new Color(1,.31f,.09f),14,3300);
            SpillLight(new Vector3(173,6,236),new Color(.14f,.71f,1),13,3100);
        }
        for(int i=1;i<nx;i++)for(int j=0;j<nz;j++){
            if(i==1||i==2||i==7||(i+j)%3!=2)continue;
            var center=new Vector3(i*P,11.35f,j*P+33);
            for(int k=0;k<3;k++){
                int type=(i+j+1+k)%3;
                var obj=school[type]?Instantiate(school[type],root):school[type]=Fish(type);
                var c=center+new Vector3(k==0?-1.8f:k==1?3.2f:-4.1f,k==0?0:k==1?3.7f:3.25f,k==0?0:k==1?4:8);
                obj.transform.position=c;obj.transform.localScale=Vector3.one*(k==0?1.18f:.64f);
                procession.Add((obj.transform,c,i*7+j*13+k*2));
                if(k==0)SpillLight(c-Vector3.up*2,type==1?new Color(.12f,.78f,1):new Color(1,.26f,.07f),19,5500);
            }
        }
    }
    void Swim(){
        foreach(var fish in procession){
            float a=Time.time*.51f+fish.phase;
            fish.t.localPosition=fish.center+new Vector3(.62f*Sin(a),.46f*Sin(1.32f*a),1.6f*Cos(a*.52f));
            fish.t.localRotation=Quaternion.Euler(12*Sin(a),-23+14*Sin(a*.73f),7*Cos(a));
        }
    }
}}

