using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 송금 확인: 피해자가 불러 준 승인번호를 넣어야 실적으로 잡힌다.
    public class TransferApp : ProtoApp
    {
        readonly ITransferDesk transfers;
        readonly IScoreboard scores;
        readonly IMuleAccount mule;
        readonly IDayPlan plan;

        public TransferApp(ITransferDesk transfers, IScoreboard scores, IMuleAccount mule, IDayPlan plan)
        {
            this.transfers = transfers;
            this.scores = scores;
            this.mule = mule;
            this.plan = plan;
        }

        public override string Id => "transfer";
        public override string Title => "송금 확인";
        public override string IconKey => "transfer";
        public override Vector2 DefaultSize => new Vector2(300, 214);
        public override Vector2 DefaultPosition => new Vector2(250, 250);

        TextMeshProUGUI pending, result;
        TMP_InputField code;
        Button confirm;
        int fails;

        public override void Build(RectTransform body)
        {
            var head = Win98.Panel(body, "Head", Win98.White, Win98.Hex(0x2B2B2B));
            head.rectTransform.TopBand(0, 26);
            var ht = Win98.Label(head.transform, "입금 확인 단말", 14, Win98.Hex(0xE0E0E0), true, TextAlignmentOptions.Left);
            ht.rectTransform.Fill(8, 0, 0, 0);

            var box = Win98.Panel(body, "Pending", Win98.Thin);
            box.rectTransform.TopBand(32, 62);
            pending = Win98.Label(box.transform, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            pending.rectTransform.Fill(8, 8, 8, 6);
            pending.lineSpacing = 8;

            var l = Win98.Label(body, "승인번호");
            l.rectTransform.TL(0, 108, 60, 14);
            code = Win98.Input(body, "숫자 4자리", false, 14);
            code.GetComponent<RectTransform>().TL(62, 102, 120, 26);
            code.characterLimit = 4;
            code.contentType = TMP_InputField.ContentType.IntegerNumber;
            code.onSubmit.AddListener(_ => Confirm());
            code.onValueChanged.AddListener(v => { if (v.Length > 0) CallEvents.RaiseKey(v[v.Length - 1]); });
            confirm = Win98.Button(body, "확인", Confirm, Win98.Size, true);
            confirm.GetComponent<RectTransform>().TL(188, 102, 84, 26);

            result = Win98.Label(body, "", Win98.Size, Win98.Ink, true, TextAlignmentOptions.TopLeft, true);
            result.rectTransform.Fill(0, 138, 0, 0);

            CallEvents.TransferPromised += OnPromised;
            CallEvents.HungUp += OnHungUp;
            Refresh();
        }

        public override void Dispose()
        {
            CallEvents.TransferPromised -= OnPromised;
            CallEvents.HungUp -= OnHungUp;
        }

        // 통화가 끝나면 입금 대기와 입력 칸을 비운다. 방금 입금 확인한 결과 문구는 남긴다
        void OnHungUp(string reason)
        {
            code.text = "";
            if (result.color != Win98.Hex(0x006400)) result.text = "";
            fails = 0;
            Refresh();
        }

        void OnPromised(string c, long amount)
        {
            result.text = "";
            Refresh();
            RequestAttention();
        }

        void Refresh()
        {
            var p = transfers.Pending;
            if (p == null)
            {
                pending.text = "입금 대기 없음";
                pending.color = Win98.Shadow;
                code.interactable = false;
                confirm.interactable = false;
            }
            else
            {
                pending.text = $"입금 대기 1건\n<b>{p.victim.name}</b>  {p.victim.bank}  <b>{Money.Won(p.amount)}</b>";
                pending.color = Win98.Ink;
                code.interactable = true;
                confirm.interactable = true;
            }
        }

        public void Confirm()
        {
            var p = transfers.Pending;
            if (p == null) return;
            if (code.text.Trim() == p.code)
            {
                transfers.Pending = null;
                if (p.victim != null) DayRecord.Paid.Add(p.victim.id);   // 송금한 사람은 다음 날 다시 받지 않음
                // 2일차부터는 대포통장에 머문다(서브 4장). 계좌 관리 앱에서 옮겨야 실적
                var v = p.victim;
                float report = plan.Crackdown ? 0.5f : 0.3f;
                if (mule != null) mule.Deposit(v != null ? v.name : "?", v != null ? v.id : "", p.amount, report, v?.aftermath);
                else scores.AddSuccess(scores.Player, p.amount);
                Watch.Log($"입금 확인 {v?.name} {Money.Won(p.amount)}");
                result.text = mule != null && mule.Active ? $"입금 확인. {Money.Won(p.amount)}이 대포통장에 들어옴. 계좌 관리에서 옮길 것"
                                                 : $"입금 확인 완료. {Money.Won(p.amount)}이 실적에 반영됨";
                result.color = Win98.Hex(0x006400);
                code.text = "";
                fails = 0;
                ProtoSfx.Play("transfer_ok");
            }
            else
            {
                fails++;
                result.text = "승인번호가 맞지 않습니다. 통화 기록을 다시 확인하세요.";
                result.color = Win98.Hex(0xA00000);
                ProtoSfx.Play("error");
            }
            Refresh();
        }

        // 캡처 스크립트용: 대기 중인 번호를 그대로 넣는다.
        public void DebugFill()
        {
            if (transfers.Pending != null) code.text = transfers.Pending.code;
        }
    }
}
