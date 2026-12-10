// G3 화면 겉면. 화면 그림(렌더 텍스처)에 브라운관이나 LCD 느낌을 입힌다.
// 값이 0인 효과는 꺼진다. 값은 ScreenSurface 컴포넌트가 ScreenLook에서 넣는다.
Shader "Game/ScreenSurface"
{
    Properties
    {
        [MainTexture] _MainTex ("Screen", 2D) = "black" {}
        _Brightness ("Brightness", Range(0, 3)) = 1.15
        _Curvature ("Curvature", Range(0, 0.5)) = 0.12
        _Scanline ("Scanline", Range(0, 1)) = 0.22
        _ScanlineCount ("Scanline Count", Float) = 600
        _Mask ("Phosphor Mask", Range(0, 1)) = 0.12
        _MaskCount ("Phosphor Columns", Float) = 800
        _Bleed ("Color Bleed", Range(0, 0.01)) = 0.0015
        _Vignette ("Vignette", Range(0, 1)) = 0.35
        _Flicker ("Flicker", Range(0, 0.2)) = 0.015
        _Glare ("Glass Glare", Range(0, 1)) = 0.06
        _Bezel ("Bezel (x, y)", Vector) = (0.004, 0.005, 0, 0)
        _CornerRadius ("Corner Radius", Range(0, 0.2)) = 0.02
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ScreenSurface"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Bezel;
                float _Brightness;
                float _Curvature;
                float _Scanline;
                float _ScanlineCount;
                float _Mask;
                float _MaskCount;
                float _Bleed;
                float _Vignette;
                float _Flicker;
                float _Glare;
                float _CornerRadius;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            // 볼록 왜곡. 변의 가운데는 그대로 두고 모서리로 갈수록 바깥을 본다.
            float2 Bulge(float2 uv)
            {
                float2 c = uv * 2.0 - 1.0;
                c *= (1.0 + _Curvature * dot(c, c)) / (1.0 + _Curvature);
                return c * 0.5 + 0.5;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = Bulge(input.uv);

                // 영상이 보이는 곳: 유리 테두리 안쪽의 둥근 사각형. 바깥은 꺼진 유리다.
                float2 halfSize = max(0.5 - _Bezel.xy, 1e-4);
                float radius = min(_CornerRadius, min(halfSize.x, halfSize.y));
                float2 d = abs(uv - 0.5) - (halfSize - radius);
                float edge = length(max(d, 0.0)) + min(max(d.x, d.y), 0.0) - radius;
                float visible = saturate(0.5 - edge / max(fwidth(edge), 1e-5));

                // 영상 전체가 테두리 안쪽에 들어오게 맞춘다.
                float2 imageUv = (uv - 0.5) / (halfSize * 2.0) + 0.5;

                // 색 번짐: 빨강과 파랑을 좌우로 어긋나게 읽는다.
                float2 shift = float2(_Bleed, 0.0);
                half3 color;
                color.r = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, imageUv + shift).r;
                color.g = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, imageUv).g;
                color.b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, imageUv - shift).b;

                // 주사선
                float scan = 0.5 + 0.5 * cos(imageUv.y * _ScanlineCount * TWO_PI);
                color *= 1.0 - _Scanline * (1.0 - scan);

                // 형광체 세로줄
                float3 phase = imageUv.x * _MaskCount + float3(0.0, 1.0 / 3.0, 2.0 / 3.0);
                half3 stripes = 0.5 + 0.5 * cos(phase * TWO_PI);
                color *= 1.0 - _Mask * (1.0 - stripes);

                // 가장자리 어두워짐
                float2 centered = uv * 2.0 - 1.0;
                color *= saturate(1.0 - _Vignette * 0.5 * dot(centered, centered));

                // 미세한 깜빡임
                color *= 1.0 - _Flicker * (0.5 + 0.5 * sin(_Time.y * 110.0));

                color *= _Brightness * visible;

                // 유리 반사광. 꺼진 테두리 위에도 얹힌다.
                float2 g = (input.uv - float2(0.28, 0.78)) * float2(2.2, 3.4);
                color += _Glare * exp(-dot(g, g));

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
