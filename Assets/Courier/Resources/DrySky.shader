Shader "Skybox/Courier Valley"
{
    Properties
    {
        _Veil("Cloud field",2D)="white"{}
        _Disk("Sun radius",Range(.006,.1))=.032
        _Moon("Moon radius",Range(.006,.1))=.041
        _Scale("Cloud size",Range(.1,.8))=.25
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex SkyVertex
            #pragma fragment Sky
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_Veil);
            SAMPLER(sampler_Veil);
            float3 _SunRay, _Horizon, _Zenith, _Cloud, _Mist;
            float4 _Front;
            float2 _Drift;
            float _Disk, _Moon, _Scale;

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 ray : TEXCOORD0;
            };

            Varyings SkyVertex(float3 vertex:POSITION)
            {
                Varyings o;
                o.clip=TransformObjectToHClip(vertex);
                o.ray=vertex;
                return o;
            }

            // Sparse constellations, fixed to the dome, not the screen.
            float Stars(float3 ray)
            {
                float2 cellUV=ray.xz/(1+max(0,ray.y))*54;
                float3 h=frac(floor(cellUV).xyx*float3(.1031,.1030,.0973));
                h+=dot(h,h.yzx+33.33);
                float3 star=frac((h.xxy+h.yzz)*h.zyx);
                float2 offset=abs(frac(cellUV)-.1-star.xy*.8);
                return step(max(offset.x,offset.y),.028+.041*star.z)*smoothstep(.77,1,star.z);
            }

            half4 Sky(Varyings i) : SV_Target
            {
                float3 ray=normalize(i.ray);
                float height=max(0,ray.y);
                float cover=_Front.x, fog=_Front.y, stars=_Front.z, storm=_Front.w;
                float sun=dot(ray,_SunRay);
                float dusk=1-smoothstep(.015,.32,abs(_SunRay.y));
                float fade=smoothstep(-.02,.055,ray.y);
                float3 top=lerp(_Zenith,_Horizon,.37*cover);
                float3 color=lerp(_Horizon,top,1-exp2(-height*8.3));
                color+=float3(.18,.09,.01)*dusk*pow(saturate(sun),5);
                color+=Stars(ray)*stars*fade*float3(.82,.93,1);

                float dist=length(ray-_SunRay);
                float nightDist=length(ray+_SunRay);
                float glow=exp2(-dist*9);
                color+=float3(.64,.46,.19)*glow*(1-.45*dusk);
                color+=float3(.18,.24,.36)*exp2(-nightDist*14);
                color=lerp(color,float3(1,.98,.81),step(dist,_Disk));
                float moon=step(nightDist,_Moon);
                float side=dot(ray,normalize(cross(float3(0,1,0),_SunRay)));
                float shade=step(nightDist*nightDist+1.60*_Moon*side+.64*_Moon*_Moon,_Moon*_Moon);
                color=lerp(color,lerp(float3(.95,.95,.80),float3(.28,.32,.47),shade),moon);
                color=lerp(_Horizon,color,smoothstep(-.035,.006,ray.y));

                float2 plane=ray.xz/(height+.13);
                float2 uv=plane*float2(1,.65)*_Scale+_WorldSpaceCameraPos.xz*.00055+_Drift;
                float plume=SAMPLE_TEXTURE2D(_Veil,sampler_Veil,uv).a;
                float curls=SAMPLE_TEXTURE2D(_Veil,sampler_Veil,uv*2.27+_Drift*.5+.6).a;
                float field=saturate(.72*plume+.28*curls);
                float shelf=floor(field*5+.5)*.2;
                float amount=lerp(field,shelf,.68);
                float opacity=fade*saturate(amount*(.68-.25*stars)+cover*.92);
                float3 clouds=_Cloud*(1-amount*(.15+.09*storm));
                clouds=lerp(clouds,_Zenith,.33*amount*(.7+cover));
                clouds+=float3(.26,.13,.04)*dusk*(1-amount)*saturate(sun);
                color=lerp(color,clouds,opacity);
                color=lerp(color,_Mist,saturate(fog*1.3+cover*.42)*(1-.52*height));
                return half4(SRGBToLinear(saturate(color)),1);
            }
            ENDHLSL
        }
    }
}
