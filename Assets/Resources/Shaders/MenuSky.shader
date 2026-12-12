// Title screen background: moves parts of one picture by a mask (Resources/Castle/menu_fx).
// R: clouds drift slowly, G: the river shimmers, B: the logo's flames flicker,
// A (inverted): lightning bolts, dim until _Flash lights them (and the whole screen a little).
Shader "UI/MenuSky"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _FxMask ("Effect mask", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Flash ("Flash", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            sampler2D _FxMask;
            fixed4 _Color;
            float _Flash;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv;
                fixed4 m = tex2D(_FxMask, uv);
                float bolt = 1.0 - m.a;

                float2 d = 0;
                // clouds: slow, wide waves
                d += m.r * float2(sin(uv.y * 9.0 + t * 0.35) * 0.0035 + sin(uv.y * 23.0 - t * 0.6) * 0.0012,
                                  sin(uv.x * 7.0 + t * 0.3) * 0.0025);
                // river: small fast ripples
                d += m.g * float2(sin(uv.y * 260.0 + t * 3.0) * 0.0015, 0);
                // flames: tongues that travel upward (stepped at 12 fps like pixel animation), licking
                // sideways more than they sway, and pulled up now and then
                float ft = floor(t * 12.0) / 12.0;
                float tongue = sin(uv.y * 140.0 - ft * 9.0 + uv.x * 25.0) * 0.0045
                             + sin(uv.y * 63.0 - ft * 5.5) * 0.003
                             + sin(uv.y * 230.0 - ft * 14.0) * 0.0015;
                float lift = (0.5 + 0.5 * sin(ft * 6.3 + uv.x * 35.0)) * 0.006;
                d += m.b * float2(tongue, -lift);

                fixed4 c = tex2D(_MainTex, uv + d) * i.color;
                // flicker: the whole fire breathes, and single pixels spark and dim
                float ft2 = floor(t * 12.0);
                float breathe = 0.9 + 0.08 * sin(t * 7.3) + 0.06 * sin(t * 13.1 + 1.7) + 0.04 * sin(t * 23.7);
                float spark = hash(floor(uv * float2(480.0, 268.0)) + ft2) ;
                float flicker = breathe * (0.88 + 0.28 * spark);
                c.rgb *= lerp(1.0, flicker * 1.08, m.b);
                c.rgb *= lerp(1.0, 0.95 + 0.25 * sin(t * 2.0 + uv.x * 300.0), m.g * 0.6);
                c.rgb *= lerp(1.0, 0.45 + 1.6 * _Flash, bolt);
                c.rgb += _Flash * 0.10;
                return c;
            }
            ENDCG
        }
    }
}
