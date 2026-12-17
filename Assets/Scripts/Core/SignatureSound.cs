using UnityEngine;

namespace NightShift
{
    public partial class Sfx
    {
        void BuildSignatureClips()
        {
            var random=new System.Random(19877);
            float low=0, fast=0;
            float Texture(float broad,float body)
            {
                float noise=(float)random.NextDouble()*2-1;
                fast+=(noise-fast)*broad;
                low+=(fast-low)*body;
                return fast-low;
            }
            static float Ring(float t,float frequency,float decay)
                => Mathf.Sin(Tau*frequency*t)*Mathf.Exp(-t*decay);
            static float Envelope(float t,float end) => Mathf.Clamp01(t*460)*Mathf.Clamp01((end-t)*43);
            clips["windowTap"]=Make("Two gloved taps against the driver window",.44f,t=>
            {
                float Tap(float x) => x<0?0:Envelope(x,.18f)*(Ring(x,276,60)*.16f+Ring(x,617,75)*.10f+Ring(x,1403,109)*.041f);
                return Tap(t)+Tap(t-.168f)*.74f;
            });
            clips["tick"]=Make("Dispatch selector relay",.13f,t=>
                Envelope(t,.13f)*(Ring(t,376,49)*.19f+Ring(t,812,64)*.14f+Ring(t,1553,108)*.054f));
            clips["confirm"]=Make("Dispatch confirmation",.41f,t=>
                Envelope(t,.41f)*(Ring(t,293.66f,13)*.19f+Ring(t,440,14)*.10f+
                (t>.055f?Ring(t-.055f,587.33f,12)*Mathf.Clamp01((t-.055f)*210)*.17f:0)));
            for(int i=0;i<4;i++)
            {
                int variant=i;
                clips["bodyImpact"+i]=Make("Chassis resonance "+i,.63f,t=>
                    Envelope(t,.63f)*(Ring(t,51+variant*9,12)*.44f+Ring(t,117+variant*13,20)*.22f+
                    Ring(t,387+variant*19,39)*.13f+Texture(.30f,.028f)*Mathf.Exp(-t*23)*.64f));
            }
            clips["scrape"]=Make("Wet steel dragged across masonry",.32f,t=>
                Envelope(t,.32f)*Texture(.32f,.011f)*(.24f+.32f*Mathf.Abs(Mathf.Sin(t*97)))*Mathf.Exp(-t*4));
        }

        public static void PlayImpact(float severity,float closing,bool fixedObject)
        {
            float gain=Mathf.InverseLerp(2.5f,18,severity);
            int variant=Random.Range(0,4);
            Play("bodyImpact"+variant,Mathf.Lerp(.22f,.94f,gain),
                (fixedObject?.91f:1.12f)*Mathf.Lerp(1.09f,.91f,Mathf.InverseLerp(5,22,closing)));
        }
    }
}
