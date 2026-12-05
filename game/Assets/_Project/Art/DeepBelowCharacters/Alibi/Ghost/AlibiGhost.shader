// Призрак Кайрата: холодное свечение по краям (френель), почти прозрачная середина,
// дрожь краёв, бегущие полосы и редкие провалы-мерцания. Аддитивный, без записи глубины.
Shader "DeepBelow/AlibiGhost"
{
    Properties
    {
        _Color ("Color", Color) = (0.55, 0.78, 1, 1)
        _MainTex ("Detail (grey)", 2D) = "white" {}
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.4
        _Core ("Core", Range(0, 1)) = 0.07
        _Fade ("Fade", Range(0, 1)) = 1
        _Wobble ("Edge Wobble, m", Range(0, 0.05)) = 0.012
        _Flicker ("Flicker", Range(0, 1)) = 0.45
        _Glow ("Glow", Range(0, 8)) = 1.6
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Ghost"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _MainTex_ST;
                float _RimPower;
                float _Core;
                float _Fade;
                float _Wobble;
                float _Flicker;
                float _Glow;
            CBUFFER_END
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            float Hash(float n) { return frac(sin(n) * 43758.5453); }

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(i.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(i.normalOS);
                float t = _Time.y;
                float w = sin(p.y * 9.0 + t * 3.1) * 0.6 + sin(p.y * 23.0 - t * 5.3 + p.x * 7.0) * 0.4;
                p += n * w * _Wobble;
                o.positionCS = TransformWorldToHClip(p);
                o.positionWS = p;
                o.normalWS = n;
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 n = normalize(i.normalWS);
                float rim = pow(1.0 - saturate(abs(dot(n, v))), _RimPower);
                float t = _Time.y;
                float bands = 0.7 + 0.3 * sin(i.positionWS.y * 55.0 + t * 7.0);
                float drop = step(0.92, Hash(floor(t * 13.0)));
                float flick = 1.0 - _Flicker * drop;
                half detail = dot(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb, half3(0.3, 0.59, 0.11));
                float a = (rim + _Core * (0.4 + detail)) * bands * flick * _Fade;
                half3 c = _Color.rgb * _Glow * (0.6 + rim);
                return half4(c, saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
