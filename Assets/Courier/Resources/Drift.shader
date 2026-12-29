Shader "Courier/Drift"
{
    Properties { _Tint("Light",Vector)=(1,1,1,1) _Kind("Motion",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1" "DisableBatching"="True" }
        Pass
        {
            ZWrite Off Cull Off
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Flow
            #pragma fragment Glow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Kind;
            CBUFFER_END

            struct Airborne { float4 clip:SV_POSITION; half2 uv:TEXCOORD0; half2 power:TEXCOORD1; };
            Airborne Flow(float3 v:POSITION)
            {
                float3 pivot=TransformObjectToWorld(float3(0,0,0));
                float clock=_Time.y;
                float swell=.08+.92*smoothstep(0,1,.5+.5*sin(clock*.391+dot(pivot.xz,float2(.073,.017))));
                float n=v.z;
                float3 seed=frac(n*float3(.30271,.82489,.20123)+pivot.xzx*.0185);
                float a=6.28318*seed.z;
                float t=frac(clock*(.18+.16*seed.x)+seed.y);
                float3 p, axis;
                if(_Kind<.5)
                {
                    // Drops climb upwards, winding in towards the top.
                    float r=(4+seed.x*11)*(1-.51*t);
                    a+=t*1.76+clock*.33;
                    p=float3(cos(a)*r,t*17-3,sin(a)*r);
                    axis=float3(-sin(a)*.24,1,cos(a)*.24);
                }
                else if(_Kind<1.5)
                {
                    float r=(1-t)*(15+seed.x*6);
                    a+=t*t*6.1+clock*.17;
                    p=float3(cos(a)*r,(seed.x-.4)*6+sin(a+t*6)*1.4,sin(a)*r);
                    axis=float3(-sin(a)-cos(a)*.57,.16,cos(a)-sin(a)*.57);
                }
                else
                {
                    float3 side=float3(-.52,0,.85);
                    axis=float3(.85,.08+.21*sin(a+t*6.28),.52);
                    p=side*(seed.x-.5)*31+float3(0,5*seed.z-1.65,0)+axis*(t-.5)*42;
                }
                float3 pos=pivot+p;
                float distanceToEye=distance(_WorldSpaceCameraPos,pos);
                float fade=smoothstep(1,6,distanceToEye)*(1-smoothstep(120,223,distanceToEye));
                float width=.032+.026*seed.z+min(distanceToEye*.0011,.083);
                float3 right=UNITY_MATRIX_V[0].xyz;
                float3 up=UNITY_MATRIX_V[1].xyz;
                float life=saturate(min(t,1-t)*5);
                bool mist=n<19;
                float length=width*1.4+(1.3-seed.x)*(.15+.54*swell);
                if(mist)
                {
                    pos+=(right*v.x+up*v.y)*4;
                }
                else
                {
                    float3 tangent=cross(axis,UNITY_MATRIX_V[2].xyz)+right*.0041;
                    pos+=normalize(tangent)*width*v.x+axis*v.y*length;
                }
                Airborne o;
                o.clip=TransformWorldToHClip(pos);
                o.uv=v.xy;
                o.power=half2(fade*life*(.19+.81*swell),mist?1:0);
                return o;
            }
            half4 Glow(Airborne i):SV_Target
            {
                half2 edge=abs(i.uv);
                half d=max(edge.x,edge.y)+min(edge.x,edge.y)*.38h;
                half w=saturate(1.08h-d);
                half shaft=saturate(1.43h-edge.x-edge.y*.81h);
                half amount=i.power.y>.5h?w*w*.091h:shaft*.72h;
                return half4(_Tint.rgb*i.power.x*amount,0);
            }
            ENDHLSL
        }
    }
}
