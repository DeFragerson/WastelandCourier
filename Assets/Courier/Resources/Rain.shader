Shader "Courier/Rain"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Drop
            #pragma fragment Water
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float3 _Velocity, _Fall;
            float4 _Rain;
            struct Varyings { float4 clip:SV_POSITION; half4 color:COLOR; };
            Varyings Drop(float3 seed:POSITION,float2 corner:TEXCOORD0)
            {
                Varyings o;
                float3 size=float3(40,24,40);
                float3 delta=(frac(seed+(_Fall-_WorldSpaceCameraPos)/size+.5)-.5)*size;
                float dist=length(delta);
                float pick=frac(dot(seed,float3(19,73,101)));
                float shine=frac(dot(seed,float3(59,17,41)));
                float visible=(1-smoothstep(12,19,dist))*smoothstep(.65,2,dist);
                visible*=1-smoothstep(9,12,abs(delta.y));
                visible*=saturate((_Rain.x-pick)*45);
                float3 lateral=SafeNormalize(cross(_Velocity,delta));
                float3 pos=_WorldSpaceCameraPos+delta;
                pos-=corner.y*_Velocity*(.013+.014*shine);
                pos+=lateral*corner.x*max(.012,dist*.0024);
                o.clip=TransformWorldToHClip(pos);
                o.color=half4(lerp(half3(.69,.84,.93),half3(.28,.41,.61),_Rain.y),
                    visible*(.28+.30*shine+.06*_Rain.z)*(1-.4*corner.y));
                return o;
            }
            half4 Water(Varyings i):SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
