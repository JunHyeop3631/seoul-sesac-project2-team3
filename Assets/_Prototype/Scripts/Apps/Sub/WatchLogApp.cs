using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 감시 로그(서브 4장, 1984 테마). 전임자가 휴지통 마지막 파일에 남긴 경로로 들어가면
    // 실장님이 내 화면을 어떻게 기록해 왔는지 보인다. 사본을 증거 폴더에 저장할 수 있다.
    public class WatchLogApp : ProtoApp
    {
        readonly IEvidenceCollector evidence;
        readonly INotifier notifier;

        public WatchLogApp(IEvidenceCollector evidence, INotifier notifier)
        {
            this.evidence = evidence;
            this.notifier = notifier;
        }

        public override string Id => "watch";
        public override string Title => "감시 로그";
        public override string IconKey => "eye";
        public override bool Work => false;
        public override Vector2 DefaultSize => new Vector2(420, 300);
        public override Vector2 DefaultPosition => new Vector2(180, 50);

        RectTransform list;
        ScrollRect scroll;
        bool dirty = true, hooked;

        public override void Build(RectTransform body)
        {
            var head = Win98.Panel(body, "Head", Win98.White, Win98.Hex(0x200000));
            head.rectTransform.TopBand(0, 24);
            var t = Win98.Label(head.transform, "\\\\SERVER\\관리\\상담원19\\screen.log", Win98.Size, Win98.Hex(0xFF8080));
            t.rectTransform.Fill(6, 4, 4, 0);
            list = Win98.ScrollList(body, out scroll, Win98.Field, 0, 4);
            ((RectTransform)list.parent.parent).Fill(0, 26, 0, 30);
            var save = Win98.Button(body, "사본 저장", SaveCopy);
            save.GetComponent<RectTransform>().BottomBand(2, 24, 0, 300);
        }

        public override void OnOpened()
        {
            if (!hooked) { hooked = true; Watch.Changed += () => dirty = true; }
            dirty = true;
            Watch.Log("감시 로그 열람");
        }

        public override void Tick()
        {
            if (!dirty || Window == null || !Window.Visible) return;
            dirty = false;
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            int from = Mathf.Max(0, Watch.Entries.Count - 120);
            for (int i = from; i < Watch.Entries.Count; i++)
                Win98.Label(list, Watch.Entries[i], 12, Win98.Ink, false, TextAlignmentOptions.TopLeft, true).Layout(15);
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0f;
        }

        void SaveCopy()
        {
            string id = "watch_" + DayRecord.Day;
            if (evidence.Collect(id, $"{DayRecord.Day}일차 감시 로그 사본 ({Watch.Entries.Count}줄)"))
                notifier.ShowBalloon("감시 로그", "사본을 '새 폴더'에 저장했다.");
            else notifier.ShowBalloon("감시 로그", "오늘 사본은 이미 저장했다.");
        }
    }
}
