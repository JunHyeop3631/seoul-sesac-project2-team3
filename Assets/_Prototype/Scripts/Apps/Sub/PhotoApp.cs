using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 사진(서브 9장 일상). 내 사진첩. 이 일을 왜 시작했는지 떠올리게 하는 몇 장.
    public class PhotoApp : ProtoApp
    {
        public override string Id => "photo";
        public override string Title => "사진";
        public override string IconKey => "photo";
        public override bool Work => false;
        public override Vector2 DefaultSize => new Vector2(340, 300);
        public override Vector2 DefaultPosition => new Vector2(300, 60);

        static readonly string[] Captions =
        {
            "엄마 환갑. 케이크는 내가 샀다.",
            "졸업식. 학자금 대출 2,400만 원 남음.",
            "고시원 302호. 창문이 없다.",
            "구인 공고 캡처: '고액 알바, 상담 업무, 숙식 제공'",
        };
        static readonly Color[][] Palettes =
        {
            new[] { Win98.Hex(0xF2D0A0), Win98.Hex(0xC04040), Win98.Hex(0xFFFFFF) },
            new[] { Win98.Hex(0x8FB0E0), Win98.Hex(0x202040), Win98.Hex(0xE0C060) },
            new[] { Win98.Hex(0x606060), Win98.Hex(0x303030), Win98.Hex(0xA0A080) },
            new[] { Win98.Hex(0xFFFFFF), Win98.Hex(0x000080), Win98.Hex(0xC00000) },
        };

        int index;
        Image pic;
        TextMeshProUGUI caption;

        public override void Build(RectTransform body)
        {
            var frame = Win98.Panel(body, "Frame", Win98.Sunken);
            frame.rectTransform.Fill(0, 0, 0, 56);
            pic = Win98.Panel(frame.transform, "Pic", null, Color.white);
            pic.rectTransform.Fill(4, 4, 4, 4);
            pic.preserveAspect = true;
            caption = Win98.Label(body, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.Center, true);
            caption.rectTransform.BottomBand(28, 24);
            var prev = Win98.Button(body, "◀ 이전", () => Go(-1));
            prev.GetComponent<RectTransform>().TL(0, 0, 0, 0);
            var pr = prev.GetComponent<RectTransform>();
            pr.anchorMin = pr.anchorMax = new Vector2(0, 0); pr.pivot = Vector2.zero; pr.sizeDelta = new Vector2(80, 24); pr.anchoredPosition = new Vector2(0, 2);
            var next = Win98.Button(body, "다음 ▶", () => Go(1));
            var nr = next.GetComponent<RectTransform>();
            nr.anchorMin = nr.anchorMax = new Vector2(1, 0); nr.pivot = new Vector2(1, 0); nr.sizeDelta = new Vector2(80, 24); nr.anchoredPosition = new Vector2(0, 2);
        }

        public override void OnOpened() => Go(0);

        void Go(int d)
        {
            index = (index + d + Captions.Length) % Captions.Length;
            pic.sprite = Paint(index);
            caption.text = $"{index + 1}/{Captions.Length}  {Captions[index]}";
        }

        // 저해상도 사진을 코드로 그린다(사람 실루엣과 배경)
        static readonly Sprite[] cache = new Sprite[4];
        static Sprite Paint(int i)
        {
            if (cache[i]) return cache[i];
            const int W = 64, H = 48;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            var p = Palettes[i];
            var rng = new System.Random(i * 97 + 13);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color c = Color.Lerp(p[0], p[0] * 0.7f, y / (float)H);
                    c = Color.Lerp(c, Color.gray, (float)rng.NextDouble() * 0.08f);
                    t.SetPixel(x, y, c);
                }
            if (i == 3)
            {
                for (int y = 8; y < 40; y += 6) for (int x = 6; x < 58; x++) if (rng.NextDouble() > 0.25) t.SetPixel(x, y, p[1]);
                for (int x = 6; x < 40; x++) t.SetPixel(x, 40, p[2]);
            }
            else
            {
                int people = i == 0 ? 3 : i == 1 ? 2 : 0;
                for (int k = 0; k < people; k++)
                {
                    int cx = 16 + k * 16;
                    for (int y = 0; y < 22; y++) for (int x = -6; x <= 6; x++) t.SetPixel(cx + x, y, p[1]);
                    for (int y = 23; y < 31; y++) for (int x = -4; x <= 4; x++) if (x * x + (y - 27) * (y - 27) < 18) t.SetPixel(cx + x, y, Win98.Hex(0xE8C0A0));
                }
                if (i == 0) for (int x = 26; x < 38; x++) for (int y = 14; y < 20; y++) t.SetPixel(x, y, p[2]);
                if (i == 2) for (int x = 10; x < 54; x++) for (int y = 4; y < 14; y++) t.SetPixel(x, y, p[2]);
            }
            t.Apply();
            return cache[i] = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
