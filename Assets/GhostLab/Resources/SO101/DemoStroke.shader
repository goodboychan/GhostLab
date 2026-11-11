Shader "GhostLab/Demo stroke"
{
    Properties {
        [MainColor] _BaseColor("Guide",Color)=(.22,.37,.50,1)
        _Ink("Drawn stroke",Color)=(.105,.54,.98,1)
        _Selection("Selected range",Color)=(.22,.73,.61,1)
        _Progress("Playback fraction",Float)=0
        _Window("Range",Vector)=(0,1,0,0)
    }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor,_Ink,_Selection;
                float _Progress; float4 _Window;
            CBUFFER_END
            struct Input {float3 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {float4 clip:SV_POSITION;float time:TEXCOORD0;half shade:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            Varyings Vert(Input v) {
                Varyings o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip=TransformObjectToHClip(v.pos);o.time=v.uv.x;
                o.shade=.86h+.14h*saturate(v.normal.y*.5h+.5h);return o;
            }
            half4 Frag(Varyings i):SV_Target {
                half3 color=_BaseColor.rgb;
                if(_Window.z>.5) {
                    if(i.time>=_Window.x && i.time<=_Window.y) color=_Selection.rgb;
                } else if(i.time<=_Progress) color=_Ink.rgb;
                return half4(color*i.shade,1);
            }
            ENDHLSL
        }
    }
}
