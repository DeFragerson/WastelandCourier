Shader "Courier/Clay Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo",2D)="white"{}
        [MainColor] _BaseColor("Pigment",Color)=(1,1,1,1)
        _Finish("Cells, pigment variation, sheen, rim",Vector)=(18,.08,.038,.044)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float4 _Finish;
        CBUFFER_END
        struct Geometry
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float2 uv : TEXCOORD0;
        };
        struct Surface
        {
            float4 positionCS : SV_POSITION;
            float3 model : TEXCOORD0;
            float3 world : TEXCOORD1;
            half3 normal : TEXCOORD2;
            float2 uv : TEXCOORD3;
        };
        Surface Shape(Geometry v)
        {
            Surface o;
            o.world = TransformObjectToWorld(v.vertex.xyz);
            o.positionCS = TransformWorldToHClip(o.world);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.model = v.vertex.xyz;
            o.uv = TRANSFORM_TEX(v.uv,_BaseMap);
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "Matte"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Shape
            #pragma fragment Shade
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            // A fixed pigment value per tiny cube. Both scales live on the model,
            // so the pattern follows lifted props and the rotating wheel treads.
            half Pigment(float3 cell)
            {
                float3 seed = frac(floor(cell)*float3(.1031,.1030,.0973));
                seed += dot(seed, seed.yzx + 33.33);
                return frac((seed.x + seed.y) * seed.z)*2-1;
            }
            half Mottle(float3 model)
            {
                float3 p = model * _Finish.x + float3(.391,.187,.675);
                float3 span = fwidth(p);
                float footprint = max(span.x,max(span.y,span.z));
                half fine = 1-smoothstep(.15,.6,footprint);
                half broad = 1-smoothstep(.3,1.2,footprint);
                return (Pigment(p)*fine*.73h + Pigment(p*.5)*broad*.27h)*_Finish.y;
            }
            half3 LitFace(Light light,half3 n,half3 view,half3 pigment)
            {
                half nl = dot(n,light.direction);
                half diffuse = saturate((nl+.47h)*.68027h);
                half nh = saturate(dot(n,SafeNormalize(light.direction+view)));
                half nh2 = nh*nh;
                half nh4 = nh2*nh2;
                half highlight = nh4*nh4 * _Finish.z;
                return light.color * (light.distanceAttenuation * light.shadowAttenuation)
                    * (pigment*diffuse + highlight*saturate(nl*3));
            }
            half4 Shade(Surface i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                half3 pigment = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb * _BaseColor.rgb;
                // A little pale clay mixed into richer pigments. Leave the dirt and
                // safety graphics closer to their original values.
                half body = saturate((_Finish.w - .007h)*32);
                pigment = lerp(pigment,sqrt(max(pigment,0))*.87h,body*.16h);
                pigment *= 1 + Mottle(i.model);

                InputData inputData = (InputData)0;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.positionWS = i.world;
                inputData.shadowCoord = TransformWorldToShadowCoord(i.world,false);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV,false);
                Light sun = GetMainLight(inputData.shadowCoord,i.world,half4(1,1,1,1),true,false);
                half3 direct = LitFace(sun,n,view,pigment);
                #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
                    LIGHT_LOOP_BEGIN(GetAdditionalLightsCount())
                        Light lamp = GetAdditionalLight(lightIndex,i.world);
                        direct += LitFace(lamp,n,view,pigment);
                    LIGHT_LOOP_END
                #endif

                // Matte sky and ground bounce, with a soft grazing highlight.
                half3 sky = lerp(half3(.15,.118,.095),half3(.114,.156,.211),n.y*.5h+.5h);
                half3 bounce = EvaluateAmbientProbeSRGB(n)*.72h + sky;
                half edge = 1-saturate(dot(n,view));
                half3 rim = edge*edge * _Finish.w * half3(.84,.91,1);
                half3 color = (pigment*bounce + rim) * ao.indirectAmbientOcclusion;
                color += direct * (.812h * ao.directAmbientOcclusion);
                return half4(color,1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment NoColor
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            float4 Cast(Geometry v) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(v.vertex.xyz);
                float3 n = TransformObjectToWorldNormal(v.normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 l = normalize(_LightPosition-p);
                #else
                    float3 l = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,n,l)));
            }
            half4 NoColor() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Shape
            #pragma fragment Depth
            float Depth(Surface i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex Shape
            #pragma fragment Normals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            half4 Normals(Surface i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.normal)),0); }
            ENDHLSL
        }
    }
}
