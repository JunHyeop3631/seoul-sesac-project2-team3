using System;
using UnityEngine;

namespace Game.Display.Surface
{
    /// <summary>
    /// G3 화면 겉면이 어떻게 보이는지를 정한 값 묶음. 0이면 그 효과가 꺼진다.
    /// 브라운관 모니터, 천장 TV, LCD가 같은 효과를 서로 다른 세기로 쓴다.
    /// 문서에 수치가 적힌 것은 브라운관 모니터의 테두리와 모서리, LCD의 주사선·세로줄·가장자리 어두워짐이다.
    /// 나머지 수치는 여기서 정한 기본값이다.
    /// </summary>
    [Serializable]
    public struct ScreenLook
    {
        /// <summary>볼록 왜곡.</summary>
        public float curvature;

        /// <summary>주사선.</summary>
        public float scanline;

        /// <summary>형광체 세로줄.</summary>
        public float mask;

        /// <summary>색 번짐.</summary>
        public float bleed;

        /// <summary>가장자리 어두워짐.</summary>
        public float vignette;

        /// <summary>미세한 깜빡임.</summary>
        public float flicker;

        /// <summary>유리 반사광.</summary>
        public float glare;

        /// <summary>영상 둘레의 꺼진 유리 테두리. 화면 폭과 높이에 대한 비율이다.</summary>
        public Vector2 bezel;

        /// <summary>둥근 영상 모서리의 반지름.</summary>
        public float cornerRadius;

        /// <summary>1일차의 브라운관 모니터. 효과를 전부 켠다.</summary>
        public static ScreenLook Crt => new ScreenLook
        {
            curvature = 0.12f,
            scanline = 0.22f,
            mask = 0.12f,
            bleed = 0.0015f,
            vignette = 0.35f,
            flicker = 0.015f,
            glare = 0.06f,
            bezel = new Vector2(0.004f, 0.005f),
            cornerRadius = 0.02f,
        };

        /// <summary>천장 TV. 볼록 왜곡, 깜빡임, 유리 테두리, 둥근 모서리를 끄고 가장자리는 약하게 어둡다.</summary>
        public static ScreenLook Tv
        {
            get
            {
                ScreenLook s = Crt;
                s.curvature = 0f;
                s.flicker = 0f;
                s.bezel = Vector2.zero;
                s.cornerRadius = 0f;
                s.vignette = 0.15f;
                return s;
            }
        }

        /// <summary>2일차부터의 와이드 모니터(LCD).</summary>
        public static ScreenLook Lcd
        {
            get
            {
                ScreenLook s = Crt;
                s.curvature = 0f;
                s.flicker = 0f;
                s.bezel = Vector2.zero;
                s.cornerRadius = 0f;
                s.scanline = 0.04f;
                s.mask = 0.03f;
                s.vignette = 0.18f;
                return s;
            }
        }
    }
}
