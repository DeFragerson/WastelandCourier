Shader "Courier/Tire prints and exhaust"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-1" "DisableBatching"="True" }
        Pass
        {
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Wake
            #pragma fragment Ink
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _CourierLight;
            struct Varyings { float4 clip:SV_POSITION; half4 tint:COLOR; half3 corner:TEXCOORD0; };
            Varyings Wake(float3 p:POSITION,half4 color:COLOR,float3 corner:TEXCOORD0)
            {
                Varyings o;
                p+=(UNITY_MATRIX_V[0].xyz*corner.x+UNITY_MATRIX_V[1].xyz*corner.y)*corner.z;
                o.clip=TransformWorldToHClip(p);
                o.tint=half4(color.rgb*_CourierLight.rgb,color.a);
                o.corner=corner;
                return o;
            }
            half4 Ink(Varyings i):SV_Target
            {
                half2 edge=abs(i.corner.xy);
                if(i.corner.z>0)
                {
                    // Faceted falloff echoes the pigment cells on the truck.
                    half d=max(edge.x,edge.y)+min(edge.x,edge.y)*.44h;
                    i.tint.a*=saturate(1.25h-floor(d*5.0h)*.25h);
                }
                else
                {
                    i.tint.a*=step(.17h,frac(edge.x*2.5h));
                }
                return i.tint;
            }
            ENDHLSL
        }
    }
}
