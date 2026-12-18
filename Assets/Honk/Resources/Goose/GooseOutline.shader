// 거위 외곽선. 먼저 몸 자리를 스텐실에 표시하고(색 없음), 뒷면을 화면 기준 두께로 부풀려
// 표시되지 않은 바깥쪽에만 그린다. 두 단계는 재질 값으로 나눈다.
Shader "Honk/GooseOutline"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.9, 0.15, 1)
        _Width ("Width (screen height ratio)", Float) = 0.004
        _Cull ("Cull", Float) = 1
        _ColorMask ("Color Mask", Float) = 15
        _StencilComp ("Stencil Compare", Float) = 6
        _StencilPass ("Stencil Pass", Float) = 0
        _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Cull [_Cull]
            ColorMask [_ColorMask]
            ZTest [_ZTest]
            Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp [_StencilComp] Pass [_StencilPass] }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Width;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };

            float4 vert(Attributes input) : SV_POSITION
            {
                float4 clip = TransformObjectToHClip(input.position.xyz);
                float3 normal = TransformWorldToHClipDir(TransformObjectToWorldNormal(input.normal));
                float2 direction = normalize(normal.xy * _ScreenParams.xy + 1e-5);
                clip.xy += direction * _Width * _ScreenParams.y * 2.0 / _ScreenParams.xy * clip.w;
                return clip;
            }

            half4 frag() : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
