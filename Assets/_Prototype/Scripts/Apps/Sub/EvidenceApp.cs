using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 숨긴 증거 폴더(서브 6장 내부고발 엔딩). 통화 기록 사본(call_), 대포통장 정보(acct_), 감시 로그(watch_)가 모인다.
    // 처음 하나를 모으면 바탕화면에 나타난다. 업무용이 아니어서 열어 두면 순찰에 걸린다.
    public class EvidenceApp : ProtoApp, IEvidenceCollector
    {
        readonly IRiskMeter risk;
        readonly IUnlocks unlocks;

        public EvidenceApp(IRiskMeter risk, IUnlocks unlocks)
        {
            this.risk = risk;
            this.unlocks = unlocks;
        }

        public override string Id => "evidence";
        public override string Title => "새 폴더";
        public override string IconKey => "folder";
        public override bool Work => false;
        public override bool Unlocked => DayRecord.Evidence.Count > 0;
        public override Vector2 DefaultSize => new Vector2(340, 240);
        public override Vector2 DefaultPosition => new Vector2(300, 140);

        static readonly System.Collections.Generic.Dictionary<string, string> Labels = new System.Collections.Generic.Dictionary<string, string>();

        RectTransform list;
        TextMeshProUGUI head;

        // 증거 하나 저장. 이미 있으면 false. 몰래 복사하는 일이라 위험도가 조금 오른다.
        public bool Collect(string id, string label)
        {
            if (DayRecord.Evidence.Contains(id)) return false;
            bool first = DayRecord.Evidence.Count == 0;
            DayRecord.Evidence.Add(id);
            Labels[id] = label;
            risk.AddRisk(2f, "자료 복사");
            ProtoSfx.Play("paper_shuffle", 0.5f);
            if (first) unlocks.NotifyUnlocked();
            Refresh();
            return true;
        }

        public override void Build(RectTransform body)
        {
            head = Win98.Label(body, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            head.rectTransform.TopBand(0, 34);
            list = Win98.ScrollList(body, out _, Win98.Field, 2, 4);
            ((RectTransform)list.parent.parent).Fill(0, 38, 0, 0);
        }

        public override void OnOpened() => Refresh();

        public void Refresh()
        {
            if (list == null) return;
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            int calls = DayRecord.EvidenceCount("call_"), accts = DayRecord.EvidenceCount("acct_"), watch = DayRecord.EvidenceCount("watch_");
            head.text = $"통화 기록 {calls}  계좌 정보 {accts}  감시 기록 {watch}\n<color=#808080>누구에게 보낼 수 있을까.</color>";
            foreach (var id in DayRecord.Evidence)
            {
                string label = Labels.TryGetValue(id, out var l) ? l : Describe(id);
                var t = Win98.Label(list, "▣ " + label, Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
                t.Layout(18);
            }
        }

        static string Describe(string id)
        {
            if (id.StartsWith("call_")) return "통화 기록 사본 " + id.Substring(5);
            if (id.StartsWith("acct_")) return $"{id.Substring(5)}일차 대포통장 거래 내역";
            if (id.StartsWith("watch_")) return "실장님 감시 로그 사본";
            return id;
        }
    }
}
