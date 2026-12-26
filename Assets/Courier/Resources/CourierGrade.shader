Shader "Hidden/Courier/Print"
{
    Properties
    {
        _Distance("Aerial perspective",Vector)=(.76,.695,.67,0)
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
            #include "PrintPalette.hlsl"
            float _DitherLevel, _Film;
            float4 _Distance;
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
                float depth=SampleSceneDepth(i.texcoord);
                bool sky=abs(depth-UNITY_RAW_FAR_CLIP_VALUE)<1e-6;
                float meters=LinearEyeDepth(depth,_ZBufferParams);
                float3 rgb = LinearToSRGB(max(c.rgb,0.0));
                if(_Film>.5)
                {
                    float y=dot(rgb,float3(.2126,.7152,.0722));
                    float3 chroma=rgb-y.xxx;
                    float3 print=lerp(y.xxx,Dye(y),sky?.18:.53);
                    rgb=print + chroma*(sky?.94:.88);
                    if(!sky)
                    {
                        float haze=.24*smoothstep(24,112,meters)+.57*smoothstep(76,249,meters);
                        rgb=lerp(rgb,_Distance.rgb,haze);
                    }
                    float2 fromCenter=2*i.texcoord-1;
                    rgb=saturate(rgb);
                    rgb*=1-.095*smoothstep(.33,1.92,dot(fromCenter,fromCenter));
                }
                // Visibility is a gameplay effect, also present with film disabled.
                if(_Distance.w>0)
                {
                    float transmission=exp(-max(0,meters-2.75)*_Distance.w);
                    if(sky)
                    {
                        float3 farPoint=ComputeWorldSpacePosition(i.texcoord,UNITY_RAW_FAR_CLIP_VALUE,UNITY_MATRIX_I_VP);
                        float up=normalize(farPoint-_WorldSpaceCameraPos).y;
                        transmission=lerp(transmission,1,smoothstep(.01,.27,up));
                    }
                    rgb=lerp(_Distance.rgb,rgb,transmission);
                }
                rgb=OrderedInk(rgb,i.positionCS.xy,_DitherLevel);
                return float4(SRGBToLinear(rgb),c.a);
            }
            ENDHLSL
        }
    }
}
