using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    public sealed class TitleSequence : MonoBehaviour
    {
        static readonly int Moment = Shader.PropertyToID("_Moment");
        static readonly int Selection = Shader.PropertyToID("_Selection");
        readonly List<(RectTransform node, Vector2 position, CanvasGroup fade, float delay)> elements = new();
        Material picture;
        Camera world;
        bool cameraWasEnabled;
        float start, target, channel;

        public static TitleSequence Install(RectTransform screen)
        {
            var background = screen.gameObject.AddComponent<RawImage>();
            background.color=UI.Hex("100d18");
            var fx = screen.gameObject.AddComponent<TitleSequence>();
            var shader = Resources.Load<Shader>("LastLightTitle");
            if (shader && shader.isSupported)
            {
                fx.picture=new Material(shader);
                background.texture=Texture2D.whiteTexture;
                background.color=Color.white;
                background.material=fx.picture;
                var art=Resources.Load<Texture2D>("NightShiftTitleArt");
                if(art)
                {
                    fx.picture.SetTexture("_Artwork",art);
                    fx.picture.SetFloat("_HasArt",1);
                }
            }
            fx.world=Look.I.cam;
            fx.cameraWasEnabled=fx.world.enabled;
            fx.world.enabled=false;
            fx.start=Time.unscaledTime;
            return fx;
        }

        public void Enter(RectTransform node,float delay)
        {
            var fade=node.gameObject.AddComponent<CanvasGroup>();
            fade.alpha=0;
            elements.Add((node,node.anchoredPosition,fade,delay));
        }

        public void Choose(int index) => target=index;

        void Update()
        {
            float elapsed=Time.unscaledTime-start;
            channel=Mathf.Lerp(channel,target,1-Mathf.Exp(-Time.unscaledDeltaTime*7));
            if (picture)
            {
                picture.SetFloat(Moment,elapsed);
                picture.SetFloat(Selection,channel);
            }
            foreach (var (node,position,fade,delay) in elements)
            {
                float k=Mathf.Clamp01((elapsed-delay)*3.15f);
                float ease=1-Mathf.Pow(1-k,3);
                node.anchoredPosition=position+new Vector2(-38*(1-ease),0);
                fade.alpha=ease;
            }
        }

        void OnDisable()
        {
            if (world) world.enabled=cameraWasEnabled;
        }

        void OnDestroy()
        {
            if (picture) Destroy(picture);
        }
    }
}
