using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 5일차 퇴근 뒤 마지막 선택(서브 1·6장). 조건은 보여 주지 않는다. 모자라면 처리 엔딩.
    public class ChoiceApp : ProtoApp
    {
        readonly IEndingTrigger endings;

        public ChoiceApp(IEndingTrigger endings)
        {
            this.endings = endings;
        }

        public override string Id => "choice";
        public override string Title => "C:\\WINDOWS\\선택.txt";
        public override string IconKey => "warn";
        public override bool Listed => false;
        public override Vector2 DefaultSize => new Vector2(360, 230);
        public override Vector2 DefaultPosition => new Vector2(220, 110);

        bool chosen;

        public override void Build(RectTransform body)
        {
            var t = Win98.Label(body, "5일이 끝났다.\n실장님은 내일도 출근하라고 한다.\n\n어떻게 할까.", 14, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            t.rectTransform.TopBand(4, 100, 6, 6);
            t.lineSpacing = 6;
            Choice(body, "계속 일한다", EndingChoice.Continue, 110);
            Choice(body, "모은 자료를 경찰에 보낸다", EndingChoice.Send, 144);
            Choice(body, "오늘 밤 도망친다", EndingChoice.Run, 178);
        }

        void Choice(RectTransform body, string label, string id, float y)
        {
            var b = Win98.Button(body, label, () => Pick(id), Win98.Size, true);
            b.GetComponent<RectTransform>().TopBand(y, 28, 6, 6);
        }

        void Pick(string id)
        {
            if (chosen) return;
            chosen = true;
            Watch.Log("마지막 선택: " + id);
            Window?.Close();
            string ending = EndingChoiceRules.Decide(id);
            Debug.Log($"[Proto] 5일차 선택 {id} -> {ending}");
            endings.Trigger(ending);
        }
    }
}
