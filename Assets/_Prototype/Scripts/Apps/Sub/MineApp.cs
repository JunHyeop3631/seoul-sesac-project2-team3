using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 지뢰 찾기(서브 9장). 일하다 딴짓. 오래 켜 두면 실장님이 본다.
    public class MineApp : ProtoApp
    {
        public override string Id => "mine";
        public override string Title => "지뢰 찾기";
        public override string IconKey => "mine";
        public override bool Work => false;
        public override Vector2 DefaultSize => new Vector2(9 * 22 + 12, 9 * 22 + 70);
        public override Vector2 DefaultPosition => new Vector2(520, 120);

        const int N = 9, Mines = 10;
        readonly bool[,] mine = new bool[N, N], shown = new bool[N, N], flag = new bool[N, N];
        readonly Image[,] cells = new Image[N, N];
        readonly TextMeshProUGUI[,] labels = new TextMeshProUGUI[N, N];
        TextMeshProUGUI face;
        bool over, started, flagMode;
        int left;

        public override void Build(RectTransform body)
        {
            var top = Win98.Panel(body, "Top", Win98.Sunken);
            top.rectTransform.TopBand(0, 30);
            var reset = Win98.Button(top.transform, "☺", Reset, 16);
            var rr = reset.GetComponent<RectTransform>();
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f); rr.sizeDelta = new Vector2(26, 24); rr.anchoredPosition = Vector2.zero;
            face = reset.GetComponentInChildren<TextMeshProUGUI>();
            var fl = Win98.Button(top.transform, "깃발", () => { flagMode = !flagMode; Paint(); });
            var fr = fl.GetComponent<RectTransform>();
            fr.anchorMin = fr.anchorMax = new Vector2(1, 0.5f); fr.pivot = new Vector2(1, 0.5f); fr.sizeDelta = new Vector2(44, 22); fr.anchoredPosition = new Vector2(-3, 0);

            var grid = Win98.Panel(body, "Grid", Win98.Sunken);
            grid.rectTransform.Fill(0, 34, 0, 0);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int cx = x, cy = y;
                    var img = Win98.Panel(grid.transform, "C", Win98.Raised);
                    img.rectTransform.TL(3 + x * 22, 3 + y * 22, 22, 22);
                    var b = img.gameObject.AddComponent<Button>();
                    b.transition = Selectable.Transition.None;
                    b.onClick.AddListener(() => Click(cx, cy));
                    cells[x, y] = img;
                    labels[x, y] = Win98.Label(img.transform, "", 13, Win98.Ink, true, TextAlignmentOptions.Center);
                    labels[x, y].rectTransform.Fill();
                }
            Reset();
        }

        void Reset()
        {
            over = false; started = false;
            System.Array.Clear(mine, 0, mine.Length);
            System.Array.Clear(shown, 0, shown.Length);
            System.Array.Clear(flag, 0, flag.Length);
            left = N * N - Mines;
            if (face) face.text = "☺";
            Paint();
        }

        void Plant(int sx, int sy)
        {
            int placed = 0;
            while (placed < Mines)
            {
                int x = Random.Range(0, N), y = Random.Range(0, N);
                if (mine[x, y] || (Mathf.Abs(x - sx) <= 1 && Mathf.Abs(y - sy) <= 1)) continue;
                mine[x, y] = true; placed++;
            }
        }

        int Count(int x, int y)
        {
            int n = 0;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < N && ny < N && mine[nx, ny]) n++;
                }
            return n;
        }

        void Click(int x, int y)
        {
            if (over || shown[x, y]) return;
            if (flagMode) { flag[x, y] = !flag[x, y]; Paint(); return; }
            if (flag[x, y]) return;
            if (!started) { started = true; Plant(x, y); Watch.Log("지뢰 찾기 시작"); }
            if (mine[x, y])
            {
                over = true;
                face.text = "☹";
                ProtoSfx.Play("error", 0.5f);
                for (int yy = 0; yy < N; yy++) for (int xx = 0; xx < N; xx++) if (mine[xx, yy]) shown[xx, yy] = true;
                Paint();
                return;
            }
            Reveal(x, y);
            if (left <= 0) { over = true; face.text = "☻"; ProtoSfx.Play("notify", 0.5f); }
            Paint();
        }

        void Reveal(int x, int y)
        {
            if (x < 0 || y < 0 || x >= N || y >= N || shown[x, y] || mine[x, y]) return;
            shown[x, y] = true; flag[x, y] = false; left--;
            if (Count(x, y) == 0)
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (dx != 0 || dy != 0) Reveal(x + dx, y + dy);
        }

        static readonly Color[] NumColors = { Color.clear, Win98.Hex(0x0000FF), Win98.Hex(0x008000), Win98.Hex(0xFF0000), Win98.Hex(0x000080), Win98.Hex(0x800000), Win98.Hex(0x008080), Win98.Ink, Win98.Shadow };

        void Paint()
        {
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var img = cells[x, y];
                    var t = labels[x, y];
                    if (img == null) continue;
                    if (shown[x, y])
                    {
                        img.sprite = Win98.Thin;
                        if (mine[x, y]) { t.text = "●"; t.color = Win98.Ink; img.color = over && !started ? Color.white : Win98.Hex(0xFFB0B0); }
                        else { int n = Count(x, y); t.text = n > 0 ? n.ToString() : ""; t.color = NumColors[n]; img.color = Color.white; }
                    }
                    else
                    {
                        img.sprite = Win98.Raised;
                        img.color = Color.white;
                        t.text = flag[x, y] ? "▶" : "";
                        t.color = Win98.Hex(0xC00000);
                    }
                }
        }
    }
}
