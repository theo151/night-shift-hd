using System;
using UnityEngine;

namespace NightShift
{
    [Serializable]
    public sealed class CabDesign
    {
        public string name = "Untitled";
        public int body, nose, side, tail, roof, wing, rims, livery;
        public string paint = "#FFFFFF", trim = "#7792A3", light = "#53D9FF";
        public float gloss = .65f, metal = .36f, glow = .55f;

        public CabDesign Copy() => (CabDesign)MemberwiseClone();

        public static CabDesign Preset(int index) => index switch
        {
            1 => new CabDesign {name="Vesper",body=1,nose=2,side=1,tail=1,roof=1,wing=2,rims=1,livery=2,
                paint="#FFD1BB",trim="#434952",light="#FF572E",gloss=.84f,metal=.55f,glow=.49f},
            2 => new CabDesign {name="Breakwater",body=2,nose=1,side=2,tail=2,roof=2,wing=1,rims=2,livery=1,
                paint="#C7DDD6",trim="#98866A",light="#90F7FF",gloss=.51f,metal=.42f,glow=.62f},
            _ => new CabDesign {name="T-42 Dispatch"}
        };

        public void Normalize()
        {
            body=Mathf.Clamp(body,0,2); nose=Mathf.Clamp(nose,0,2); side=Mathf.Clamp(side,0,2);
            tail=Mathf.Clamp(tail,0,2); roof=Mathf.Clamp(roof,0,2); wing=Mathf.Clamp(wing,0,2);
            rims=Mathf.Clamp(rims,0,2); livery=Mathf.Clamp(livery,0,3);
            gloss=Unit(gloss,.65f); metal=Unit(metal,.36f); glow=Unit(glow,.55f);
            paint=Hex(paint,"#FFFFFF"); trim=Hex(trim,"#7792A3"); light=Hex(light,"#53D9FF");
            if (string.IsNullOrWhiteSpace(name)) name="Untitled";
            if (name.Length>28) name=name.Substring(0,28);
        }

        static float Unit(float n,float fallback) => float.IsNaN(n) || float.IsInfinity(n) ? fallback : Mathf.Clamp01(n);
        public static string Hex(string value,string fallback)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            value=value.Trim().TrimStart('#');
            return value.Length==6 && ColorUtility.TryParseHtmlString("#"+value,out var color) ? "#"+ColorUtility.ToHtmlStringRGB(color) : fallback;
        }
        public static Color ColorOf(string value) => ColorUtility.TryParseHtmlString(value,out var result) ? result : Color.white;
    }
}
