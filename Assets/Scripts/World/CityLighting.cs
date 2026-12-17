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
            public bool dying;   // lost its slot: fading out before the light goes back to the pool
        }
        readonly List<Emitter> emitters=new(),visibleLights=new(),liveLights=new();
        readonly Stack<Light> pointPool=new(),spotPool=new();
        Vector3 sampledAt=new(9999,9999,9999);
        float nextSample;
        readonly Light[] nearbyShadowLamps = new Light[4];
        readonly float[] nearbyShadowDistances = new float[4];
        readonly HashSet<Light> shadowLamps = new();
        void RecordLight(Vector3 position,Vector3 direction,Color tint,float distance,float power,float angle)
        {
            emitters.Add(new Emitter{pos=position,dir=direction,color=tint,reach=distance,power=power,angle=angle});
            lightCount++;
        }
        void BuildLightPool()
        {
            // more lights than the live budget: lights that lose their slot fade out on a spare instead of snapping off
            for(int k=0;k<190;k++)
            {
                bool spot=k<64;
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
        void UpdateShadowLamps(Vector3 eye)
        {
            int capacity=Look.I.quality>=2?4:1;
            for(int i=0;i<capacity;i++) { nearbyShadowLamps[i]=null; nearbyShadowDistances[i]=42*42; }
            foreach(var candidate in lamps)
            {
                var lamp=candidate;
                if(!lamp) continue;
                float distance=(lamp.transform.position-eye).sqrMagnitude;
                if(shadowLamps.Contains(lamp)) distance*=.78f;
                for(int i=0;i<capacity;i++)
                {
                    if(distance>=nearbyShadowDistances[i]) continue;
                    (lamp,nearbyShadowLamps[i])=(nearbyShadowLamps[i],lamp);
                    (distance,nearbyShadowDistances[i])=(nearbyShadowDistances[i],distance);
                    if(!lamp) break;
                }
            }
            foreach(var lamp in shadowLamps)
            {
                bool retained=false;
                for(int i=0;i<capacity;i++) retained |= nearbyShadowLamps[i]==lamp;
                if(lamp && !retained) lamp.shadows=LightShadows.None;
            }
            shadowLamps.Clear();
            for(int i=0;i<capacity;i++)
            {
                var lamp=nearbyShadowLamps[i];
                if(!lamp) continue;
                if(lamp.shadows!=LightShadows.Soft) lamp.shadows=LightShadows.Soft;
                shadowLamps.Add(lamp);
            }
        }

        void UpdateLighting()
        {
            if(!Look.I||!Look.I.cam)return;
            var eye=Look.I.cam.transform.position;
            if(Time.unscaledTime>=nextSample && (eye-sampledAt).sqrMagnitude>16f)
            {
                nextSample=Time.unscaledTime+.16f;
                sampledAt=eye;visibleLights.Clear();
                foreach(var e in emitters)
                {
                    float d=(eye-e.pos).sqrMagnitude;
                    if(d>115*115)continue;
                    e.score=d/(1+e.reach*.032f)*(e.source&&!e.dying?.7f:1);   // hysteresis: a lit light keeps its slot against near-ties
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
                    e.dying=!(e.score<0&&(eye-e.pos).sqrMagnitude<=115*115);
                }
                foreach(var e in visibleLights)
                {
                    if(e.score>=0||e.source)continue;
                    var pool=e.angle>0?spotPool:pointPool; if(pool.Count==0)continue;
                    var l=e.source=pool.Pop(); e.dying=false;
                    l.transform.position=e.pos;
                    if(e.angle>0)
                    {
                        l.transform.rotation=Quaternion.LookRotation(e.dir);
                        l.spotAngle=e.angle;l.innerSpotAngle=e.angle*.56f;
                    }
                    l.color=e.color;l.range=e.reach;l.intensity=0;l.enabled=true;liveLights.Add(e);
                }
                UpdateShadowLamps(eye);
            }
            for(int i=liveLights.Count-1;i>=0;i--)
            {
                var e=liveLights[i];
                float fade=e.dying?0:1-Mathf.SmoothStep(0,1,(Vector3.Distance(eye,e.pos)-38)/64);
                float next=Mathf.Lerp(e.source.intensity,e.power*fade,1-Mathf.Exp(-Time.unscaledDeltaTime*(e.dying?6:4)));
                if(e.dying&&next<e.power*.01f+.5f)
                {
                    e.source.enabled=false; e.source.intensity=0; e.dying=false;
                    (e.angle>0?spotPool:pointPool).Push(e.source);e.source=null;liveLights.RemoveAt(i);continue;
                }
                if(Mathf.Abs(next-e.source.intensity)>.05f*Mathf.Max(1,e.power*.002f))e.source.intensity=next;
            }
        }
    }
}
