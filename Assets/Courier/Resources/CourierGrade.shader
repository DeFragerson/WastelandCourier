Shader "Hidden/Courier/Print"
{
    Properties
    {
        _CloudVeil("Clouds",2D)="white"{}
        _DitherLevel("Dithering",Range(0,3))=2
        _Film("Post processing",Float)=1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Grade
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float _DitherLevel, _Film;
            TEXTURE2D(_CloudVeil);
            SAMPLER(sampler_CloudVeil);
            // Restrict the light to short colour ramps, retaining the actual
            // pigments of the truck, cargo and road at similar brightnesses.
            float3 Dye(float y)
            {
                float3 ink=float3(.074,.065,.146);
                float3 violet=float3(.257,.204,.292);
                float3 earth=float3(.476,.413,.418);
                float3 clay=float3(.795,.612,.438);
                float3 paper=float3(.998,.925,.765);
                float3 c=lerp(ink,violet,saturate(y*4));
                c=lerp(c,earth,saturate(y*4-1));
                c=lerp(c,clay,saturate(y*4-2));
                return lerp(c,paper,saturate(y*4-3));
            }
            float4 Grade(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, i.texcoord);
                // Only the far plane sees clouds. Project along the view ray
                // onto a high layer, with a soft fade into the bright horizon.
                float depth = SampleSceneDepth(i.texcoord);
                bool sky=abs(depth-UNITY_RAW_FAR_CLIP_VALUE)<1e-6;
                if (sky)
                {
                    float3 farPoint=ComputeWorldSpacePosition(i.texcoord,UNITY_RAW_FAR_CLIP_VALUE,UNITY_MATRIX_I_VP);
                    float3 ray=normalize(farPoint-_WorldSpaceCameraPos);
                    float2 plane=ray.xz/(max(ray.y,0.0)+.115);
                    float2 uv=plane*.19 + _WorldSpaceCameraPos.xz*.00024 + _Time.y*float2(.003,.001);
                    float veil=SAMPLE_TEXTURE2D(_CloudVeil,sampler_CloudVeil,uv).a;
                    float detail=SAMPLE_TEXTURE2D(_CloudVeil,sampler_CloudVeil,uv*2.27+.6).a;
                    float opacity=smoothstep(.004,.064,ray.y)*saturate(veil*.70+detail*.16);
                    if(_Film>.5)
                    {
                        float3 band=lerp(float3(1,.757,.493),float3(.182,.419,.640),smoothstep(-.014,.20,ray.y));
                        c.rgb=lerp(c.rgb,band,.57);
                    }
                    c.rgb=lerp(c.rgb,float3(.99,.885,.76)*(1-.18*veil),opacity*.70);
                }
                // Quantize in display space. The pattern never moves with the camera or time.
                static const float bayer[16] = {0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
                uint2 p = uint2(i.positionCS.xy) & 3u;
                float d = (bayer[p.x + p.y*4u] + 0.5) / 16.0;
                float3 rgb = LinearToSRGB(max(c.rgb,0.0));
                if(_Film>.5)
                {
                    float y=dot(rgb,float3(.2126,.7152,.0722));
                    float3 chroma=rgb-y.xxx;
                    float3 print=lerp(y.xxx,Dye(y),sky?.18:.53);
                    rgb=print + chroma*(sky?.94:.88);
                    if(!sky)
                    {
                        float meters=LinearEyeDepth(depth,_ZBufferParams);
                        float haze=.24*smoothstep(24,112,meters)+.57*smoothstep(76,249,meters);
                        rgb=lerp(rgb,float3(.765,.696,.674),haze);
                    }
                    float2 fromCenter=2*i.texcoord-1;
                    rgb=saturate(rgb);
                    rgb*=1-.095*smoothstep(.33,1.92,dot(fromCenter,fromCenter));
                }
                if(_DitherLevel>.5)
                {
                    float steps=_DitherLevel<1.5?48:(_DitherLevel<2.5?34:21);
                    float mixAmount=_DitherLevel<1.5?.55:(_DitherLevel<2.5?.84:1);
                    rgb=lerp(rgb,floor(rgb*steps + d)/steps,mixAmount);
                }
                return float4(SRGBToLinear(rgb),c.a);
            }
            ENDHLSL
        }
    }
}
