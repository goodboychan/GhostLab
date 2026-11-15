Shader "GhostLab/Backdrop"
{
    // A dim vertical gradient behind the workbench. It is drawn after opaque geometry
    // without depth writes, so covered pixels are rejected and passthrough modes hide it.
    Properties {
        _Zenith("Above",Color)=(.030,.044,.050,1)
        _Horizon("Horizon",Color)=(.118,.158,.150,1)
        _Ground("Below",Color)=(.040,.054,.050,1)
    }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+499"}
        Pass {
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _Ground;
            CBUFFER_END
            struct Input {float3 pos:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {float4 clip:SV_POSITION; float3 world:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
            Varyings Vert(Input v) {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(v.pos); o.clip=TransformWorldToHClip(o.world);
                return o;
            }
            half4 Frag(Varyings i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d=normalize(i.world-_WorldSpaceCameraPos);
                half3 above=lerp(_Horizon.rgb,_Zenith.rgb,smoothstep(0,.55,d.y));
                half3 below=lerp(_Horizon.rgb,_Ground.rgb,smoothstep(0,.22,-d.y));
                half3 c=d.y>=0?above:below;
                // Screen-space dither keeps the dark gradient from banding on 8-bit panels.
                float n=frac(52.9829189*frac(dot(i.clip.xy,float2(.06711056,.00583715))));
                c+=(n-.5h)/255.0h;
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
