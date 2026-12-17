Shader "NightShift/Last Light title"
{
    Properties { _Moment ("Time",Float)=0 _Selection ("Channel",Float)=0 _Artwork ("Backplate",2D)="black" {} _HasArt ("Backplate available",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float _Moment,_Selection,_HasArt;
            sampler2D _Artwork;
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings Vert(appdata_base v)
            {
                Varyings o;
                o.position=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float Line(float d,float width) { return 1-smoothstep(width,width+.0015,abs(d)); }
            float3 Glow(float distance,float size,float3 color) { return color*exp(-abs(distance)*size); }
            float4 Frag(Varyings i):SV_Target
            {
                float2 uv=i.uv;
                float aspect=_ScreenParams.x/_ScreenParams.y;
                float2 p=(uv-float2(.745,.52))*float2(aspect,1);
                p+=float2(.017*sin(_Moment*.27),.013*cos(_Moment*.32));
                if(_HasArt>.5)
                {
                    float cover=min(1,aspect/1.77778);
                    float2 crop=float2(cover,min(1,1.77778/aspect));
                    float2 at=(uv-.5)*crop*.978+.5;
                    at+=float2(.005*sin(_Moment*.29),.003*cos(_Moment*.34));
                    float3 art=tex2D(_Artwork,at).rgb;
                    float shadow=max(1-smoothstep(0,.32,uv.x),smoothstep(.735,1,uv.x));
                    art=lerp(art,float3(.018,.028,.037),shadow*.75);
                    float rain=Hash(floor((uv+float2(_Moment*.016,_Moment*.14))*float2(144,35)));
                    float2 tail=frac((uv+float2(_Moment*.016,_Moment*.14))*float2(144,35));
                    art+=float3(.19,.37,.47)*Line(tail.x-rain,.018)*step(.87,rain)*tail.y*.24;
                    float blade=Line(uv.x+.21*uv.y-.25,.0008);
                    art+=float3(.91,.23,.11)*blade*.24*smoothstep(.08,.45,uv.y)*(1-smoothstep(.62,.93,uv.y));
                    return float4(art,1);
                }
                float radius=length(p);
                float angle=atan2(p.y,p.x);
                float tilt=angle+.48*sin(_Moment*.12);
                float key=.41+min(_Selection,5)*.011;
                float scan=exp(-abs(sin((angle-_Moment*.69)*.5))*22);
                float3 ember=float3(1,.19,.041);
                float3 brass=float3(1,.58,.21);
                float3 teal=float3(.04,.42,.49);
                float3 c=float3(.021,.020,.038);
                c+=Glow(radius-key,15,ember*.21);
                c+=Glow(radius-.31,24,brass*.08);
                c+=Glow(radius-.53,8,teal*.23);
                c+=teal*.28*pow(saturate(1-abs(p.y+p.x*.45+.12)),8)*smoothstep(.2,.95,uv.x);
                float tick=Line(sin(angle*120),.105);
                float bold=Line(sin(angle*16),.13);
                c+=brass*(.33+scan*.47)*tick*smoothstep(.419,.425,radius)*(1-smoothstep(.457,.462,radius));
                c+=brass*.55*bold*smoothstep(.468,.475,radius)*(1-smoothstep(.487,.491,radius));
                c+=ember*Line(radius-key,.0020)*(.42+.58*scan);
                c+=brass*Line(radius-.355,.0013)*(.32+.55*saturate(sin(angle*5+.8)));
                c+=teal*Line(radius-.497,.0011)*.63;
                c+=brass*.65*Line(radius-.284,.003)*(step(.18,cos(tilt*3))+.32*scan);
                c+=teal*.5*Line(radius-.225,.0012)*step(.06,sin(angle*8));
                float2 graph=p+float2(_Moment*.011,0);
                float grid=Line(frac(graph.x*19+.5)-.5,.008)+Line(frac(graph.y*19+.5)-.5,.008);
                c+=teal*.17*grid*(1-smoothstep(.23,.345,radius));
                float carrier=.024*sin(p.x*72-_Moment*2.4)*exp(-abs(p.x)*5.4);
                carrier+=.041*sin(p.x*27+_Moment*.86)/(1+25*p.x*p.x);
                c+=Glow(p.y-carrier,230,brass*.78)*(1-smoothstep(.189,.225,abs(p.x)));
                c+=Glow(p.y-carrier,62,ember*.52)*(1-smoothstep(.14,.237,abs(p.x)));
                float2 noiseCell=floor((uv+float2(_Moment*.013,_Moment*.14))*float2(117,44));
                float seed=Hash(noiseCell);
                float2 drop=frac((uv+float2(_Moment*.013,_Moment*.14))*float2(117,44));
                float streak=Line(drop.x-seed,.026)*smoothstep(.34,.95,drop.y)*(1-smoothstep(.96,1,drop.y));
                c+=teal*streak*step(.78,seed)*.31;
                float flare=pow(saturate(1-abs(p.y+.16*cos(_Moment*.4))),46)*exp(-abs(p.x+.29)*7);
                c+=ember*flare*.15;
                c*=lerp(.47,1,smoothstep(.26,.68,uv.x))*lerp(.65,1,saturate(1-radius*.66));
                c+=(Hash(floor(uv*_ScreenParams.xy)+floor(_Moment*15))-.5)*.009;
                return float4(saturate(c),1);
            }
            ENDHLSL
        }
    }
}