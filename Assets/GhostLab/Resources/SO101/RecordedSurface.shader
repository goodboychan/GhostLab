Shader "GhostLab/Recorded surface"
{
    Properties {
        [MainColor] _BaseColor("Body",Color)=(.8,.81,.72,1)
        _Smoothness("Smoothness",Range(0,1))=.34
        _Metallic("Metallic",Range(0,1))=0
        _HardwareMask("Use servo finish mask",Float)=0
        _StandContact("Shade the base footprint",Float)=0
    }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Smoothness, _Metallic, _HardwareMask, _StandContact;
            CBUFFER_END
            struct Input {float3 pos:POSITION; float3 normal:NORMAL; half4 finish:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {
                float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1;
                half3 localFinish:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Input v) {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(v.pos); o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.localFinish=half3(v.pos.xz,v.finish.a*_HardwareMask);
                return o;
            }
            half4 Frag(Varyings i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Light key=GetMainLight();
                half3 n=normalize(i.normal), viewDir=GetWorldSpaceNormalizeViewDir(i.world);
                half3 lightDir=key.direction;
                half3 halfway=SafeNormalize(lightDir+viewDir);
                half nl=saturate(dot(n,lightDir));
                half metal=lerp(_Metallic,.88h,i.localFinish.z);
                half gloss=lerp(_Smoothness,.52h,i.localFinish.z);
                half3 base=lerp(_BaseColor.rgb,half3(.50h,.55h,.54h),i.localFinish.z);
                half3 ambient=lerp(half3(.145h,.155h,.142h),half3(.38h,.40h,.40h),saturate(.5h+n.y*.5h));
                half3 diffuse=base*(1-.86h*metal)*(ambient+key.color*nl*.86h);
                half highlight=pow(saturate(dot(n,halfway)),exp2(3.2h+5.1h*gloss));
                half3 specular=lerp(half3(.043h,.043h,.043h),base,metal)*highlight*(1.05h+gloss*2.7h)*nl*key.color;
                half sky=saturate(reflect(-viewDir,n).y*.5h+.5h);
                half3 result=diffuse+specular+metal*base*(.12h+.34h*sky);
                if (_StandContact>.5h && n.y>.85h) {
                    // Contact with the fixed base STL, in normalized coordinates of the stand's top.
                    half2 outside=abs(i.localFinish.xy-half2(0,.151h))-half2(.397h,.31h);
                    half edge=length(max(outside,0))+min(max(outside.x,outside.y),0);
                    result*=lerp(.53h,1.0h,smoothstep(-.015h,.115h,edge));
                }
                return half4(result,1);
            }
            ENDHLSL
        }
    }
}
