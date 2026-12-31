Shader "EETAC/Paper"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _Desti ("Destí", Float) = 10
        [Toggle] _Escriu ("Profunditat", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            Blend SrcAlpha [_Desti]
            ZWrite [_Escriu]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Entrada { float4 pos : POSITION; half4 color : COLOR; };
            struct Sortida { float4 pos : SV_POSITION; half4 color : COLOR; };

            Sortida Vert(Entrada i)
            {
                Sortida o;
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.color = i.color;
                return o;
            }

            half4 Frag(Sortida i) : SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
