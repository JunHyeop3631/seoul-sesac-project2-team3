using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 목소리 변조기(서브 2·4장). 나이와 성별을 고른다(VoiceDisguise.PresetNames).
    // 사칭하는 신분과 어울리는 목소리면 상대가 조금 더 믿는다(VoiceFitRule). 역할 교대 때 같은 목소리면 의심한다(CardRelayScheme).
    // 상점에서 업그레이드하면 역할 교대 때 위화감이 줄어든다.
    public class VoiceChangerApp : ProtoApp
    {
        public override string Id => "voicechanger";
        public override string Title => "목소리 변조기";
        public override string IconKey => "voice";
        public override Vector2 DefaultSize => new Vector2(300, 286);
        public override Vector2 DefaultPosition => new Vector2(470, 220);

        static string[] Presets => VoiceDisguise.PresetNames;
        readonly Image[] marks = new Image[VoiceDisguise.PresetNames.Length];
        TextMeshProUGUI status;

        public override void Build(RectTransform body)
        {
            status = Win98.Label(body, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            status.rectTransform.TopBand(0, 20);
            float y = 24;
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
            VoiceDisguise.VoicePreset = i;
            ProtoSfx.Play("click", 0.6f);
            Watch.Log($"목소리 변조: {Presets[i]}");
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < marks.Length; i++) marks[i].enabled = VoiceDisguise.VoicePreset == i;
            string up = DayRecord.VoiceUpgrade > 0 ? $"업그레이드 {DayRecord.VoiceUpgrade}단계" : "기본형";
            status.text = $"지금: <b>{VoiceDisguise.PresetName}</b>   <color=#808080>{up}</color>";
        }
    }
}
