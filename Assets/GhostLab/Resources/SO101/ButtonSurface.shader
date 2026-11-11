Shader "GhostLab/Button surface"
{
    Properties { [MainColor] _BaseColor("Surface",Color)=(.18,.21,.18,1) }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Input {float3 pos:POSITION; half4 shade:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {float4 clip:SV_POSITION; half3 shade:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
            Varyings Vert(Input v) {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip=TransformObjectToHClip(v.pos);o.shade=v.shade.rgb;return o;
            }
            half4 Frag(Varyings i):SV_Target {return half4(_BaseColor.rgb*i.shade,1);}
            ENDHLSL
        }
    }
}
