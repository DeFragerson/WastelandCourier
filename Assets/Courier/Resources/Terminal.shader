Shader "Hidden/Courier/Terminal"
{
    Properties { _MainTex("Display",2D)="black"{} }
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Panel
            #pragma fragment Ink
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "PrintPalette.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float _DitherLevel;
            struct Varyings { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings Panel(float3 vertex:POSITION,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.clip=TransformObjectToHClip(vertex);
                o.uv=uv;
                return o;
            }
            float4 Ink(Varyings i):SV_Target
            {
                float4 color=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                float3 palette=OrderedInk(LinearToSRGB(color.rgb),i.clip.xy,_DitherLevel);
                return float4(SRGBToLinear(palette),color.a);
            }
            ENDHLSL
        }
    }
}
