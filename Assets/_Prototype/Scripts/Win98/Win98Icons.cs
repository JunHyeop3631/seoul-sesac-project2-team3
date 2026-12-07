using System.Collections.Generic;
using UnityEngine;

namespace Game.Prototype
{
    // 16x16 픽셀 아이콘. 문자 하나가 픽셀 하나. 위에서 아래로 적는다.
    public static class Win98Icons
    {
        static readonly Dictionary<char, Color32> Palette = new Dictionary<char, Color32>
        {
            { 'k', new Color32(0, 0, 0, 255) },
            { 'w', new Color32(255, 255, 255, 255) },
            { 'g', new Color32(192, 192, 192, 255) },
            { 'd', new Color32(128, 128, 128, 255) },
            { 'y', new Color32(255, 255, 0, 255) },
            { 'Y', new Color32(128, 128, 0, 255) },
            { 'b', new Color32(0, 0, 128, 255) },
            { 'B', new Color32(0, 0, 255, 255) },
            { 'c', new Color32(0, 255, 255, 255) },
            { 't', new Color32(0, 128, 128, 255) },
            { 'r', new Color32(255, 0, 0, 255) },
            { 'R', new Color32(128, 0, 0, 255) },
            { 'G', new Color32(0, 128, 0, 255) },
            { 'l', new Color32(0, 255, 0, 255) },
            { 'p', new Color32(255, 255, 225, 255) },
            { 'o', new Color32(160, 96, 32, 255) },
            { 's', new Color32(240, 200, 160, 255) },
        };

        static readonly Dictionary<string, string[]> Art = new Dictionary<string, string[]>
        {
            ["list"] = new[]
            {
                "................",
                "..kkkkkkkkkkkk..",
                "..kwwwwwwwwwwk..",
                "..kwbbbwdddwwk..",
                "..kwwwwwwwwwwk..",
                "..kwdddddddwwk..",
                "..kwwwwwwwwwwk..",
                "..kwbbbwdddwwk..",
                "..kwwwwwwwwwwk..",
                "..kwdddddddwwk..",
                "..kwwwwwwwwwwk..",
                "..kwbbbwdddwwk..",
                "..kwwwwwwwwwwk..",
                "..kwwwwwwwwwwkd.",
                "..kkkkkkkkkkkkd.",
                "...dddddddddddd.",
            },
            ["browser"] = new[]
            {
                "................",
                ".....kkkkkk.....",
                "...kkBBlllBkk...",
                "..kBBBBlllBBBk..",
                "..kBlllBBlBBBk..",
                ".kBlllllBBBBlBk.",
                ".kBBlllllBBllBk.",
                ".kBBBllllBBBBBk.",
                ".kBBBBlllBBBBBk.",
                ".kBBBBlllllBBBk.",
                ".kBBBBBllllBBBk.",
                "..kBBBBlllBBBk..",
                "..kBBBBBlBBBBk..",
                "...kkBBBBBBkk...",
                ".....kkkkkk.....",
                "................",
            },
            ["notepad"] = new[]
            {
                "...k.k.k.k.k....",
                "..kgkgkgkgkgk...",
                "..kwkwkwkwkwkk..",
                "..kwwwwwwwwwwk..",
                "..kwkkkkkkkwwk..",
                "..kwwwwwwwwwwk..",
                "..kwkkkkkkkkwk..",
                "..kwwwwwwwwwwk..",
                "..kwkkkkkkwwwk..",
                "..kwwwwwwwwwwk..",
                "..kwkkkkkkkkwk..",
                "..kwwwwwwwwwwk..",
                "..kwkkkkwwwwwk..",
                "..kwwwwwwwwwwkd.",
                "..kkkkkkkkkkkkd.",
                "...dddddddddddd.",
            },
            ["phone"] = new[]
            {
                "................",
                "................",
                "..kkkkkkkkkkkk..",
                ".kRRRRRRRRRRRRk.",
                "kRRkkkRRRRkkkRRk",
                "kRk...kkkk...kRk",
                ".k....kRRk....k.",
                "......kRRk......",
                "....kkRRRRkk....",
                "...kRRRRRRRRk...",
                "..kRRkRkkRkRRk..",
                "..kRRRRRRRRRRk..",
                "..kRRkRkkRkRRk..",
                "..kRRRRRRRRRRk..",
                "..kkkkkkkkkkkk..",
                "................",
            },
            ["script"] = new[]
            {
                "................",
                "..kkkkkkkkkk....",
                "..kwwwwwwwwkk...",
                "..kwrrrrrwwkwk..",
                "..kwwwwwwwwkkkk.",
                "..kwkkkkkkwwwwk.",
                "..kwwwwwwwwwwwk.",
                "..kwkkkkkkkkwwk.",
                "..kwwwwwwwwwwwk.",
                "..kwrrrrwwwwwwk.",
                "..kwwwwwwwwwwwk.",
                "..kwkkkkkkkwwwk.",
                "..kwwwwwwwwwwwk.",
                "..kwkkkkkwwwwwk.",
                "..kwwwwwwwwwwwk.",
                "..kkkkkkkkkkkkk.",
            },
            ["transfer"] = new[]
            {
                "................",
                "................",
                "................",
                "kkkkkkkkkkkkkkkk",
                "kGlllllllllllllk",
                "klGGGGGkkGGGGGlk",
                "klGGGGkllkGGGGlk",
                "klGGGkllllkGGGlk",
                "klGGGkllllkGGGlk",
                "klGGGGkllkGGGGlk",
                "klGGGGGkkGGGGGlk",
                "kGlllllllllllllk",
                "kkkkkkkkkkkkkkkk",
                ".dddddddddddddd.",
                "................",
                "................",
            },
            ["messenger"] = new[]
            {
                "................",
                "..kkkkkkkkkkkk..",
                ".kyyyyyyyyyyyyk.",
                "kyywwwwwwwwwwyyk",
                "kyywwwwwwwwwwyyk",
                "kyywkkwkkkkwwyyk",
                "kyywwwwwwwwwwyyk",
                "kyywkkkkwkkwwyyk",
                "kyywwwwwwwwwwyyk",
                ".kyyyyyyyyyyyyk.",
                "..kkkkyykkkkkk..",
                ".....kyyk.......",
                "......kyk.......",
                ".......kk.......",
                "................",
                "................",
            },
            ["mic"] = new[]
            {
                "................",
                "......kkkk......",
                ".....kddddk.....",
                ".....kdggdk.....",
                ".....kdggdk.....",
                ".....kdggdk.....",
                "...k.kdggdk.k...",
                "...k.kdddddk.k..",
                "...k..kddk..k...",
                "....k..kk..k....",
                ".....kk..kk.....",
                ".......kk.......",
                ".......kk.......",
                ".....kkkkkk.....",
                "....kddddddk....",
                "................",
            },
            ["computer"] = new[]
            {
                "................",
                "..kkkkkkkkkkkk..",
                "..kggggggggggk..",
                "..kgkkkkkkkkgk..",
                "..kgkttttttkgk..",
                "..kgkttttttkgk..",
                "..kgkttttttkgk..",
                "..kgkkkkkkkkgk..",
                "..kggggggggggk..",
                "..kkkkkkkkkkkk..",
                "....kggggggk....",
                "..kkkkkkkkkkkk..",
                ".kggggggggggggk.",
                ".kgddddddddddgk.",
                ".kkkkkkkkkkkkkk.",
                "................",
            },
            ["start"] = new[]
            {
                "................",
                "................",
                "................",
                "....kkkkkkk.....",
                "...kRRRkGGGk....",
                "...kRRRkGGGk....",
                "...kRRRkGGGk....",
                "...kkkkkkkkk....",
                "...kBBBkYYYk....",
                "...kBBBkYYYk....",
                "...kBBBkYYYk....",
                "....kkkkkkk.....",
                "................",
                "................",
                "................",
                "................",
            },
            ["close"] = new[]
            {
                "........",
                ".kk..kk.",
                "..kkkk..",
                "...kk...",
                "..kkkk..",
                ".kk..kk.",
                "........",
            },
            ["min"] = new[]
            {
                "........",
                "........",
                "........",
                "........",
                "........",
                ".kkkkkk.",
                ".kkkkkk.",
            },
            ["warn"] = new[]
            {
                ".......kk.......",
                "......kyyk......",
                "......kyyk......",
                ".....kyyyyk.....",
                ".....kykkyk.....",
                "....kyykkyyk....",
                "....kyykkyyk....",
                "...kyyykkyyyk...",
                "...kyyykkyyyk...",
                "..kyyyykkyyyyk..",
                "..kyyyyyyyyyyk..",
                ".kyyyyykkyyyyyk.",
                ".kyyyyykkyyyyyk.",
                "kyyyyyyyyyyyyyyk",
                "kkkkkkkkkkkkkkkk",
                "................",
            },
            ["user"] = new[]
            {
                "................",
                "......kkkk......",
                ".....kssssk.....",
                "....kssssssk....",
                "....kskssksk....",
                "....kssssssk....",
                "....kssddssk....",
                ".....kssssk.....",
                "......kkkk......",
                "....kkbbbbkk....",
                "...kbbbbbbbbk...",
                "..kbbbbbbbbbbk..",
                "..kbbbbbbbbbbk..",
                "..kbbbbbbbbbbk..",
                "..kkkkkkkkkkkk..",
                "................",
            },
        };

        // 마우스 커서 (12x19)
        public static readonly string[] Arrow =
        {
            "k...........",
            "kk..........",
            "kwk.........",
            "kwwk........",
            "kwwwk.......",
            "kwwwwk......",
            "kwwwwwk.....",
            "kwwwwwwk....",
            "kwwwwwwwk...",
            "kwwwwwwwwk..",
            "kwwwwwwwwwk.",
            "kwwwwwwkkkkk",
            "kwwwkwwk....",
            "kwwkkwwk....",
            "kwk..kwwk...",
            "kk...kwwk...",
            "k.....kwwk..",
            "......kwwk..",
            ".......kk...",
        };

        public static readonly string[] Hourglass =
        {
            "kkkkkkkkkkk.",
            "kwwwwwwwwwk.",
            ".kwwwwwwwk..",
            ".kwyyyyywk..",
            ".kwwyyywwk..",
            "..kwwywwk...",
            "...kwywk....",
            "....kwk.....",
            "....kwk.....",
            "...kwwwk....",
            "..kwwywwk...",
            ".kwwwywwwk..",
            ".kwwyyywwk..",
            ".kwyyyyywk..",
            "kwwwwwwwwwk.",
            "kkkkkkkkkkk.",
        };

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (cache.TryGetValue(key, out var s) && s) return s;
            if (!Art.TryGetValue(key, out var rows) && !Win98IconsExtra.Art.TryGetValue(key, out rows)) return null;
            return cache[key] = Make(rows, new Vector2(0.5f, 0.5f));
        }

        public static Sprite Cursor(bool busy)
        {
            string key = busy ? "#hourglass" : "#arrow";
            if (cache.TryGetValue(key, out var s) && s) return s;
            return cache[key] = Make(busy ? Hourglass : Arrow, new Vector2(0f, 1f));
        }

        public static Sprite Make(string[] rows, Vector2 pivot)
        {
            int h = rows.Length, w = 0;
            foreach (var r in rows) w = Mathf.Max(w, r.Length);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                var row = rows[y];
                for (int x = 0; x < w; x++)
                {
                    char c = x < row.Length ? row[x] : '.';
                    px[(h - 1 - y) * w + x] = Palette.TryGetValue(c, out var col) ? col : new Color32(0, 0, 0, 0);
                }
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), pivot, 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
