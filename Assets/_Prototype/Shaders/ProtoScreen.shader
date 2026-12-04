// 모니터와 TV 화면. 렌더 텍스처를 받아 볼록한 왜곡, 주사선, 형광체 마스크, 번짐, 유리 반사를 얹는다.
// _Barrel 값은 MonitorScreen.barrel 과 같아야 마우스 위치가 맞는다.
Shader "Game/Prototype/Screen"
{
    Properties
    {
        _MainTex ("Screen", 2D) = "black" {}
        _Barrel ("Barrel", Range(0, 0.3)) = 0.03
        _Scan ("Scanline Strength", Range(0, 1)) = 0.22
        _ScanCount ("Scanline Count", Float) = 600
        _Mask ("Phosphor Mask", Range(0, 1)) = 0.12
        _Bleed ("Color Bleed (texels)", Float) = 0.7
        _TexelX ("Texel Width", Float) = 0.00125
        _Vignette ("Vignette", Range(0, 2)) = 0.7
        _Brightness ("Brightness", Float) = 1.35
        _Flicker ("Flicker", Range(0, 0.2)) = 0.015
        _Glass ("Glass Base", Color) = (0.018, 0.022, 0.022, 1)
        _Glare ("Glare", Range(0, 1)) = 0.06
        _Edge ("Edge Softness", Range(0.0005, 0.05)) = 0.006
        _Border ("Picture Border (uv)", Vector) = (0, 0, 0, 0)
        _Corner ("Picture Corner Radius", Range(0, 0.3)) = 0
        _Tube ("Tube Glass Color", Color) = (0.03, 0.034, 0.034, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float _Barrel, _Scan, _ScanCount, _Mask, _Bleed, _TexelX, _Vignette, _Brightness, _Flicker, _Glare, _Edge;
            float4 _Glass, _Border, _Tube;
            float _Corner;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionHCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }

            float2 Distort(float2 uv)
            {
                float2 c = uv * 2.0 - 1.0;
                c *= (1.0 + _Barrel * dot(c, c)) / (1.0 + _Barrel);
                return c * 0.5 + 0.5;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // 유리 전체 중 안쪽 영역에만 영상이 맺힌다. 둘레는 불 꺼진 관 유리.
                float2 pu = (i.uv - _Border.xy) / (1.0 - 2.0 * _Border.xy);
                float2 uv = Distort(pu);
                float2 e = smoothstep(0.0, _Edge, uv) * smoothstep(0.0, _Edge, 1.0 - uv);
                float inside = e.x * e.y;
                if (_Corner > 0.0)
                {
                    float2 q = abs(uv * 2.0 - 1.0) - (1.0 - _Corner);
                    float cd = length(max(q, 0.0));
                    inside *= 1.0 - smoothstep(_Corner - 0.02, _Corner, cd);
                }

                float bx = _Bleed * _TexelX;
                half3 col;
                col.r = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(bx, 0)).r;
                col.g = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).g;
                col.b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(bx, 0)).b;

                // 주사선: 밝은 픽셀일수록 선이 덜 보이게
                float s = sin(uv.y * _ScanCount * 3.14159265) * 0.5 + 0.5;
                float linesPerPixel = fwidth(uv.y) * _ScanCount;
                s = lerp(s, 0.5, saturate((linesPerPixel - 0.25) * 2.5));
                float lum = dot(col, half3(0.299, 0.587, 0.114));
                col *= 1.0 - _Scan * (1.0 - s) * (1.0 - lum * 0.5);

                // 형광체 마스크 (화면 픽셀 기준 세로줄)
                float m = fmod(floor(i.positionHCS.x), 3.0);
                half3 mask = m < 1.0 ? half3(1.0, 0.78, 0.78) : (m < 2.0 ? half3(0.78, 1.0, 0.78) : half3(0.78, 0.78, 1.0));
                col *= lerp(half3(1, 1, 1), mask, _Mask);

                float2 c = i.uv * 2.0 - 1.0;
                col *= saturate(1.0 - _Vignette * 0.22 * dot(c, c));
                col *= 1.0 - _Flicker * (sin(_Time.y * 61.0) * 0.5 + 0.5);

                // 유리 표면: 바닥 반사색 + 왼쪽 위 부드러운 반사광
                float glare = saturate(1.0 - length((i.uv - float2(0.22, 0.86)) * float2(1.2, 2.2)));
                glare = glare * glare * _Glare;

                half3 outCol = lerp(_Tube.rgb, col * _Brightness, inside) + _Glass.rgb + glare;
                return half4(outCol, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionHCS : SV_POSITION; };
            Varyings vert(Attributes i) { Varyings o; o.positionHCS = TransformObjectToHClip(i.positionOS.xyz); return o; }
            half frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionHCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionHCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
