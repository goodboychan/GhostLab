Shader "GhostLab/Workbench surface"
{
    Properties {
        [MainColor] _BaseColor("Deck",Color)=(.32,.37,.33,1)
        _Feet("Centers in workbench metres",Vector)=(-.28,.075,2,2)
        _Foot("Half width and corner radius in metres",Vector)=(.025,.024,0,0)
    }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float4 _Feet, _Foot;
            CBUFFER_END
            struct Input {float3 pos:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {float4 clip:SV_POSITION; float3 local:TEXCOORD0; half3 normal:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
            Varyings Vert(Input v) {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip=TransformObjectToHClip(v.pos);o.local=v.pos;o.normal=TransformObjectToWorldNormal(v.normal);return o;
            }
            float Grid(float2 p,float pitch) {
                float2 q=p/pitch, width=max(fwidth(q),.0001);
                float2 dist=abs(frac(q+.5)-.5)/width;
                return saturate(1-min(dist.x,dist.y)) * (1-smoothstep(.35,1,max(width.x,width.y)));
            }
            float FootDistance(float2 p,float2 center) {
                float2 q=abs(p-center)-(_Foot.x-_Foot.y);
                return length(max(q,0))+min(max(q.x,q.y),0)-_Foot.y;
            }
            half4 Frag(Varyings i):SV_Target {
                half3 n=normalize(i.normal);
                Light key=GetMainLight();
                half direct=saturate(dot(n,key.direction));
                half3 surface=_BaseColor.rgb*(.42h+.57h*direct*key.color);
                if(n.y>.7h) {
                    float2 p=i.local.xz*float2(.82,.54);
                    float close=min(FootDistance(p,_Feet.xy),FootDistance(p,_Feet.zw));
                    float2 behindKey=p-float2(.020,.014);
                    float broad=min(FootDistance(behindKey,_Feet.xy),FootDistance(behindKey,_Feet.zw));
                    half contact=(1-smoothstep(-.002,.020,close))*.40h+(1-smoothstep(-.014,.044,broad))*.19h;
                    float rim=min(.41-abs(p.x),.27-abs(p.y));
                    half minor=Grid(p,.025), major=Grid(p,.10);
                    surface=(surface+half3(.007h,.009h,.008h)*minor+half3(.026h,.032h,.027h)*major)*(1-contact);
                    surface*=lerp(.79h,1.0h,smoothstep(0,.005,rim));
                    surface+=half3(.018h,.024h,.021h)*(1-smoothstep(.0004,.0018,abs(rim-.010)));
                } else {
                    surface*=lerp(.69h,.96h,saturate(i.local.y+.5h));
                }
                return half4(surface,1);
            }
            ENDHLSL
        }
    }
}
