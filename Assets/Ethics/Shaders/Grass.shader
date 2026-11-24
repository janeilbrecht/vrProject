// Grass cards for Fishing 2: alpha-cutout blades, both sides lit, swaying in the wind (top of the card moves, bottom stays).
// Vertex colour: rgb = tint, a = 0 at the root and 1 at the tip (how much it sways).
Shader "Ethics/Grass"
{
    Properties
    {
        _MainTex ("Blades (alpha)", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.4
        _Wind ("Wind strength (m)", Float) = 0.12
        _WindSpeed ("Wind speed", Float) = 1.3
        _WindDir ("Wind direction (xz)", Vector) = (1, 0, 0.4, 0)
    }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }
        Cull Off
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex; float4 _MainTex_ST;
            fixed4 _Color; half _Cutoff, _Wind, _WindSpeed; float4 _WindDir;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed3 light : TEXCOORD1; fixed3 tint : TEXCOORD2; UNITY_FOG_COORDS(3) };

            v2f vert (appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float2 d = normalize(_WindDir.xz + 1e-4);
                float gust = sin(_Time.y * _WindSpeed + dot(wp.xz, d) * 0.35) * 0.6 + sin(_Time.y * _WindSpeed * 2.3 + wp.x * 0.9 + wp.z * 0.7) * 0.4;
                float bend = v.color.a * v.color.a;
                wp.xz += d * gust * _Wind * bend;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                // soft lighting: grass is lit from both sides (light shines through the blades)
                float3 n = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
                float ndl = abs(dot(n, _WorldSpaceLightPos0.xyz)) * 0.6 + 0.4;
                o.light = _LightColor0.rgb * ndl * lerp(0.55, 1.0, v.color.a) + ShadeSH9(float4(0, 1, 0, 1)) * 0.5;   // darker at the root
                o.tint = v.color.rgb * _Color.rgb;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                clip(tex.a - _Cutoff);
                fixed4 c = fixed4(tex.rgb * i.tint * i.light, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    Fallback "Legacy Shaders/Transparent/Cutout/Diffuse"
}
