using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 공문 생성기(서브 4장, 2일차부터). 통화 중인 상대에게 가짜 공문 사진을 보낸다.
    // 검찰·카드·환급 수법에서 2단계 이후 보내면 신뢰가 크게 오르고, 엉뚱한 때 보내면 오히려 의심한다.
    public class DocGenApp : ProtoApp
    {
        readonly ICallLine calls;

        public DocGenApp(ICallLine calls)
        {
            this.calls = calls;
        }

        public override string Id => "docgen";
        public override string Title => "공문 생성기";
        public override string IconKey => "doc";
        public override Vector2 DefaultSize => new Vector2(360, 330);
        public override Vector2 DefaultPosition => new Vector2(330, 50);

        static readonly string[] Kinds = { "서울중앙지검 출석요구서", "금융감독원 계좌 보호 조치 안내", "카드 명의도용 사고 접수증", "주민센터 환급금 지급 안내" };
        int kind;
        TextMeshProUGUI paper, status;

        public override void Build(RectTransform body)
        {
            float x = 0;
            for (int i = 0; i < Kinds.Length; i++)
            {
                int k = i;
                var b = Win98.Button(body, (i + 1) + "번 양식", () => { kind = k; Refresh(); });
                b.GetComponent<RectTransform>().TL(x, 0, 84, 22);
                x += 88;
            }
            var pv = Win98.Panel(body, "Paper", Win98.White);
            pv.rectTransform.Fill(0, 26, 0, 58);
            paper = Win98.Label(pv.transform, "", 12, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            paper.rectTransform.Fill(12, 10, 12, 8);
            var send = Win98.Button(body, "통화 상대에게 전송", Send, Win98.Size, true);
            send.GetComponent<RectTransform>().BottomBand(28, 26);
            status = Win98.Label(body, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.Left, true);
            status.rectTransform.BottomBand(0, 24);
        }

        public override void OnOpened() => Refresh();

        void Refresh()
        {
            var s = calls != null ? calls.State : null;
            string who = s != null ? s.Persona.name : "(통화 상대 없음)";
            string no = $"2026-형제-{(DayRecord.Day * 7919 + kind * 131) % 90000 + 10000}호";
            paper.text = $"<align=center><b>{Kinds[kind]}</b></align>\n\n" +
                         $"사건번호  {no}\n대상자    {who}\n\n" +
                         "귀하의 명의가 금융 범죄에 도용된 정황이 있어 본 공문으로 통지합니다. 수사에 협조하지 않을 경우 " +
                         "관련 법률에 따라 불이익이 있을 수 있습니다.\n\n<align=right>담당  수사관 김○○  <color=#C00000>[직인]</color></align>";
        }

        void Send()
        {
            var cc = calls;
            if (cc == null || cc.Phase != CallPhase.InCall) { status.text = "통화 중일 때만 보낼 수 있다."; return; }
            Refresh();
            bool good = cc.SendDocument();
            status.text = good ? "전송 완료. 상대가 사진을 확인했다." : "전송했지만 상대가 이상하게 여긴다.";
            Watch.Log($"공문 전송: {Kinds[kind]}");
            ProtoSfx.Play("notify", 0.5f);
        }
    }
}
