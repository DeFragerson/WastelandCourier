Shader "Hidden/Courier/Polar signal"
{
    Properties { _Veil("Cloud field",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-400" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off ZTest Equal Cull Off
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Horizon
            #pragma fragment Glow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Veil);
            SAMPLER(sampler_Veil);
            float4 _Energy, _Strike;

            struct Varyings { float4 clip:SV_POSITION; float3 ray:TEXCOORD0; };
            Varyings Horizon(float3 p:POSITION)
            {
                Varyings o;
                o.clip=float4(p.xy,UNITY_RAW_FAR_CLIP_VALUE,1);
                float4 world=mul(UNITY_MATRIX_I_VP,o.clip);
                o.ray=world.xyz-_WorldSpaceCameraPos*world.w;
                return o;
            }

            // A folded lower edge, soft threads rising into the violet sky.
            // The two layers drift independently, always towards the north.
            float3 Curtain(float az,float h,float t,float layer)
            {
                float x=az+.17*h+.024*sin(h*6+az*3+t*.4)+layer;
                float fold=x+.068*sin(11*x+t)+.025*cos(24*x-t*.5);
                float edge=.137+layer*.093+.051*sin(fold*4.9-t*.57)+.024*cos(fold*10.7+t*.43);
                float y=h-edge;
                float ribbon=smoothstep(-.024,.012,y)*exp2(-max(y,0)*13);
                float2 uv=float2(x+t*.009,layer*.31+t*.015);
                float wisps=SAMPLE_TEXTURE2D(_Veil,sampler_Veil,uv*float2(3.8,1)).a;
                float field=SAMPLE_TEXTURE2D(_Veil,sampler_Veil,uv*.39+.16).a;
                float strength=(.48+field*.81)*(.62+wisps*.84);
                float3 dye=lerp(float3(.072,.34,.195),float3(.047,.087,.18),smoothstep(.04,.24,y));
                return dye*strength*(ribbon+.24*exp2(-abs(y)*10));
            }

            // Piecewise linear displacements at four scales, held for the
            // entire discharge so that the channel never flickers or crawls.
            float4 StormHash(float4 s)
            {
                s=frac(s*float4(.1031,.113,.0973,.1099));
                s*=s+33.33;
                return frac(2*s*s);
            }
            float Channel(float t,float seed)
            {
                float4 q=t*float4(4,11,28,63);
                float4 k=floor(q)+seed;
                return dot(lerp(StormHash(k),StormHash(k+1),frac(q))-.5,float4(.122,.053,.026,.011));
            }
            float Filament(float d)
            {
                return .83*exp2(-abs(d)*415)+.13*exp2(-abs(d)*88);
            }
            float Branch(float x,float y,float start,float span,float drift)
            {
                float t=saturate((y-start)/span);
                float seed=_Strike.w+start*71;
                float baseX=Channel(start,_Strike.w);
                float offset=drift*t+(Channel(t,seed)-Channel(0,seed))*.47;
                return Filament(x-baseX-offset)*smoothstep(0,.025,t)*(1-smoothstep(.2,1,t));
            }
            float3 Storm(float3 ray)
            {
                float toward=dot(ray.xz,_Strike.xy);
                float x=dot(ray.xz,float2(_Strike.y,-_Strike.x));
                float y=1-ray.y/_Strike.z;
                float field=SAMPLE_TEXTURE2D(_Veil,sampler_Veil,ray.xz/(ray.y+.15)*.3).a;
                float halo=exp2(-max(0,1-toward)*7-abs(y)*1.23);
                float3 glow=float3(.081,.113,.16)*_Energy.y*(.07+halo*(.76+field));
                if(_Energy.z>0 && toward>.64 && abs(x)<.39)
                {
                    float bolt=Filament(x-Channel(y,_Strike.w));
                    bolt+=.61*Branch(x,y,.21,.43,.131);
                    bolt+=.49*Branch(x,y,.39,.54,-.16);
                    bolt+=.37*Branch(x,y,.61,.26,.082);
                    glow+=float3(.62,.73,.87)*bolt*_Energy.z*smoothstep(-.086,.13,y);
                }
                return glow;
            }
            half4 Glow(Varyings i):SV_Target
            {
                float3 ray=normalize(i.ray);
                if(ray.y<=0) return 0;
                float3 glow=0;
                if(_Energy.x>0 && ray.z>.02)
                {
                    float az=atan2(ray.x,ray.z);
                    float t=_Energy.w*.106;
                    glow=Curtain(az,ray.y,t,0)+.63*Curtain(az,ray.y,-t*.73,1.18);
                    glow*=_Energy.x*smoothstep(.02,.69,ray.z)*(1-smoothstep(.53,.79,ray.y));
                }
                if(_Energy.y>0) glow+=Storm(ray);
                return half4(glow*smoothstep(.006,.075,ray.y),0);
            }
            ENDHLSL
        }
    }
}
