using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering;
namespace NightShift
{
    public partial class City
    {
        sealed class Emitter
        {
            public Vector3 pos,dir;
            public float power,reach,angle,score;
            public Color color;
            public Light source;
        }
        readonly List<Emitter> emitters=new(),visibleLights=new(),liveLights=new();
        readonly Stack<Light> pointPool=new(),spotPool=new();
        Vector3 sampledAt=new(9999,9999,9999);
        void RecordLight(Vector3 position,Vector3 direction,Color tint,float distance,float power,float angle)
        {
            emitters.Add(new Emitter{pos=position,dir=direction,color=tint,reach=distance,power=power,angle=angle});
            lightCount++;
        }
        void BuildLightPool()
        {
            for(int k=0;k<132;k++)
            {
                bool spot=k<44;
                var go=new GameObject(spot?"Architecture":"Practical");
                go.transform.SetParent(root,false);
                var l=go.AddComponent<Light>();
                l.type=spot?LightType.Spot:LightType.Point;go.AddHDLight(l.type);
                l.lightUnit=LightUnit.Lumen;
                var hd=go.GetComponent<HDAdditionalLightData>();
                hd.fadeDistance=115;hd.volumetricFadeDistance=65;hd.volumetricDimmer=spot?.55f:.2f;
                l.enabled=false;(spot?spotPool:pointPool).Push(l);
            }
        }
        void UpdateLighting()
        {
            if(!Look.I||!Look.I.cam)return;
            var eye=Look.I.cam.transform.position;
            if((eye-sampledAt).sqrMagnitude>2.25f)
            {
                sampledAt=eye;visibleLights.Clear();
                foreach(var e in emitters)
                {
                    float d=(eye-e.pos).sqrMagnitude;
                    if(d>115*115)continue;
                    e.score=d/(1+e.reach*.032f)*(e.source?.84f:1);
                    visibleLights.Add(e);
                }
                visibleLights.Sort((a,b)=>a.score.CompareTo(b.score));
                int spots=Look.I.quality>=2?44:24,points=spots*2;
                foreach(var e in visibleLights)
                {
                    if(e.angle>0?spots-- > 0:points-- > 0)e.score=-1;
                }
                for(int i=liveLights.Count-1;i>=0;i--)
                {
                    var e=liveLights[i];
                    if(e.score<0&&(eye-e.pos).sqrMagnitude<=115*115)continue;
                    e.source.enabled=false;
                    (e.angle>0?spotPool:pointPool).Push(e.source);e.source=null;liveLights.RemoveAt(i);
                }
                foreach(var e in visibleLights)
                {
                    if(e.score>=0||e.source)continue;
                    var l=e.source=(e.angle>0?spotPool:pointPool).Pop();
                    l.transform.position=e.pos;
                    if(e.angle>0)
                    {
                        l.transform.rotation=Quaternion.LookRotation(e.dir);
                        l.spotAngle=e.angle;l.innerSpotAngle=e.angle*.56f;
                    }
                    l.color=e.color;l.range=e.reach;l.intensity=0;l.enabled=true;liveLights.Add(e);
                }
                int remaining=Look.I.quality>=2?4:1;
                lamps.Sort((a,b)=>(a.transform.position-eye).sqrMagnitude.CompareTo((b.transform.position-eye).sqrMagnitude));
                foreach(var lamp in lamps)
                {
                    var mode=remaining-- > 0&&(eye-lamp.transform.position).sqrMagnitude<42*42?LightShadows.Soft:LightShadows.None;
                    if(lamp.shadows!=mode)lamp.shadows=mode;
                }
            }
            foreach(var e in liveLights)
            {
                float fade=1-Mathf.SmoothStep(0,1,(Vector3.Distance(eye,e.pos)-38)/64);
                float next=Mathf.Lerp(e.source.intensity,e.power*fade,1-Mathf.Exp(-Time.unscaledDeltaTime*9));
                if(Mathf.Abs(next-e.source.intensity)>.25f)e.source.intensity=next;
            }
        }
    }
}
