using UnityEngine;

namespace Game.Prototype
{
    // 턴마다 바뀌는 상황(딥보이스가 어색하게 들렸는지)을 미리 정해 둔다. 모델과 게임이 같은 값을 본다.
    public static class VoiceSlipRule
    {
        public static void Prepare(CallState s)
        {
            if (s == null) return;
            var p = s.Persona;
            if (string.IsNullOrEmpty(p.familyName)) { s.VoiceSlip = false; return; }
            // 딥보이스를 쓰지 않으면 끊길 일도 없다. 목소리가 가족과 어울리는지는 VoiceFitRule 이 본다
            if (VoiceDisguise.DeepVoiceFor != p.id) { s.VoiceSlip = false; return; }
            float chance = VoiceDisguise.DeepVoiceQuality == "high" ? 0.05f : VoiceDisguise.DeepVoiceQuality == "mid" ? 0.2f : 0.5f;
            s.VoiceSlip = Random.value < chance;
        }
    }
}
