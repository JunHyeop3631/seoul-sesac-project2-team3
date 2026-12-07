using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 목소리 변조기(서브 2·4장). 카드 배송 사칭은 배송원 -> 카드사 -> 수사관으로 넘길 때마다
    // 다른 목소리여야 상대가 의심하지 않는다. 같은 프리셋으로 역할만 바꾸면 "아까 그분 목소리 같은데요?"
    // 상점에서 업그레이드하면 들킬 확률이 줄어든다.
    public class VoiceChangerApp : ProtoApp
    {
        public override string Id => "voicechanger";
        public override string Title => "목소리 변조기";
        public override string IconKey => "voice";
        public override Vector2 DefaultSize => new Vector2(300, 250);
        public override Vector2 DefaultPosition => new Vector2(470, 220);

        public static readonly string[] Presets = { "원래 목소리", "중년 남성 (배송원)", "젊은 여성 (상담원)", "저음 남성 (수사관)", "노년 남성" };
        readonly Image[] marks = new Image[Presets.Length];
        TextMeshProUGUI status;

        public override void Build(RectTransform body)
        {
            status = Win98.Label(body, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            status.rectTransform.TopBand(0, 34);
            float y = 38;
            for (int i = 0; i < Presets.Length; i++)
            {
                int k = i;
                var b = Win98.Button(body, Presets[i], () => Select(k));
                b.GetComponent<RectTransform>().TopBand(y, 26, 22, 0);
                var mark = Win98.Panel(body, "Mark", Win98.White, Win98.Hex(0x008000));
                mark.rectTransform.TL(4, y + 7, 12, 12);
                marks[i] = mark;
                y += 30;
            }
        }

        public override void OnOpened() => Refresh();

        void Select(int i)
        {
            CallController.VoicePreset = i;
            ProtoSfx.Play("click", 0.6f);
            Watch.Log($"목소리 변조: {Presets[i]}");
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < marks.Length; i++) marks[i].enabled = CallController.VoicePreset == i;
            string up = DayRecord.VoiceUpgrade > 0 ? $"업그레이드 {DayRecord.VoiceUpgrade}단계" : "기본형";
            status.text = $"지금: <b>{Presets[Mathf.Clamp(CallController.VoicePreset, 0, Presets.Length - 1)]}</b>\n<color=#808080>{up}. 역할을 바꿀 때마다 목소리도 바꿀 것.</color>";
        }
    }
}
