Shader "NightShift/Engine plume"
{
    Properties
    {
        _DensityMask ("Noise", 3D) = "white" {}
        _Fuel ("Flame", Float) = 0
        _Smoke ("Smoke", Float) = 0
        _Wind ("Slipstream", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="ForwardOnly" }
            Blend One OneMinusSrcAlpha
            ZTest Always
            ZWrite Off
            Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            TEXTURE3D(_DensityMask);
            SAMPLER(sampler_DensityMask);
            CBUFFER_START(UnityPerMaterial)
                float _Fuel;
                float _Smoke;
                float _Wind;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            Varyings Vert(float3 vertex : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(vertex);
                o.positionOS = vertex;
                return o;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 eye = TransformWorldToObject(GetCameraRelativePositionWS(_WorldSpaceCameraPos));
                float3 ray = normalize(input.positionOS-eye);
                float3 inverseRay = lerp(-1,1,step(0,ray)) * rcp(max(abs(ray),1e-5));
                float3 a = (-.5-eye)*inverseRay, b = (.5-eye)*inverseRay;
                float3 nearEdge = min(a,b), farEdge = max(a,b);
                float first = max(0,max(nearEdge.x,max(nearEdge.y,nearEdge.z)));
                float last = min(farEdge.x,min(farEdge.y,farEdge.z));
                uint2 pixel = uint2(input.positionCS.xy);
                float depth = LoadCameraDepth(pixel);
                if (depth > .000001)
                {
                    float3 hit = ComputeWorldSpacePosition(input.positionCS.xy*_ScreenSize.zw,depth,UNITY_MATRIX_I_VP);
                    last = min(last,dot(TransformWorldToObject(hit)-eye,ray));
                }
                if (last <= first) return 0;

                const int samples = 22;
                float spacing = (last-first) / samples;
                float travel = first + spacing*(.25 + .5*frac(dot(pixel,float2(.75488,.56984))));
                float ambient = clamp(GetCurrentExposureMultiplier()*3.0,.07,.88);
                float4 accum = 0;
                float t = _TimeParameters.x;
                [loop] for (int i=0; i<samples; i++, travel+=spacing)
                {
                    float3 p = eye + ray*travel;
                    float h = saturate(p.y + .47);
                    float centerZ = .24 - _Wind*(.22*h + .59*h*h);
                    float sway = sin(h*13-t*7)*(.009+.053*h);
                    float2 side = float2(p.x + sway,(p.z-centerZ)*2.1);
                    float3 coord = float3(p.x*1.28,h*1.66-t*.98,p.z*2.3+t*_Wind*.62);
                    float turbulence = SAMPLE_TEXTURE3D_LOD(_DensityMask,sampler_DensityMask,coord,0).a;
                    float detail = SAMPLE_TEXTURE3D_LOD(_DensityMask,sampler_DensityMask,coord*2.28+float3(.35,t*.16,0),0).a;
                    float radial = length(side);
                    float flameRadius = (.18-.10*h) * (.73 + turbulence*.59);
                    float plumeRadius = .17 + h*.28;
                    float taper = smoothstep(0,.075,h) * (1-smoothstep(.68,.99,h));
                    float soot = (1-smoothstep(.045,plumeRadius,radial)) * taper * smoothstep(.15,.77,turbulence*.75+detail*.25);
                    float burn = (1-smoothstep(.021,flameRadius,radial)) * smoothstep(.23,.73,turbulence*.69+detail*.31);
                    burn *= smoothstep(.012,.063,h) * (1-smoothstep(.32,.72,h + .11*_Wind));
                    float fireWeight = burn*_Fuel;
                    float mistWeight = soot*_Smoke*.70;
                    float alpha = 1-exp(-(mistWeight+fireWeight)*spacing*9);
                    float hot = saturate(burn*1.86-h*.73);
                    float3 fire = lerp(float3(6.5,.31,.042),float3(15.5,5.4,.93),hot);
                    float3 smoke = lerp(float3(.15,.145,.136),float3(.38,.41,.43),detail*.64+h*.36);
                    float3 light = (smoke*mistWeight+fire*fireWeight) / max(.0001,mistWeight+fireWeight);
                    accum.rgb += (1-accum.a)*light*alpha*ambient;
                    accum.a += (1-accum.a)*alpha;
                    if (accum.a > .985) break;
                }
                return accum;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
