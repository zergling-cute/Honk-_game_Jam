// 메인 화면의 실제 그림들을 그대로 흐리게 그린다. (설정창 뒤)
Shader "Honk/UIBlur"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Radius ("Radius (screen pixels)", Float) = 10
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Radius;

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 x = ddx(i.uv), y = ddy(i.uv);
                float spread = _Radius * 0.25;
                float4 sum = 0;
                // 원 안을 고르게 덮는 48점. 투명한 가장자리가 검게 번지지 않도록 알파를 곱해서 더한다.
                for (int n = 0; n < 48; n++)
                {
                    float r = sqrt((n + 0.5) / 48.0) * _Radius;
                    float s, c;
                    sincos(n * 2.39996, s, c);
                    float4 t = tex2Dgrad(_MainTex, i.uv + (x * c + y * s) * r, x * spread, y * spread);
                    sum += float4(t.rgb * t.a, t.a);
                }
                float4 result = float4(sum.rgb / max(sum.a, 0.0001), sum.a / 48.0);
                return result * i.color;
            }
            ENDCG
        }
    }
}
