// 거위 테두리 빛 (잡을 수 있을 때 노랗게 번쩍임)
// 모델을 법선 방향으로 조금 부풀려 뒷면만 그린다. URP에서도 그대로 그려지는 단순 무광 셰이더.
Shader "Honk/Outline"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.85, 0.1, 1)
        _Width ("Width (m)", Float) = 0.07
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Width;

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 worldNormal = UnityObjectToWorldNormal(v.normal);
                worldPos += worldNormal * _Width;
                o.pos = mul(UNITY_MATRIX_VP, float4(worldPos, 1.0));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return _Color;
            }
            ENDCG
        }
    }
}
