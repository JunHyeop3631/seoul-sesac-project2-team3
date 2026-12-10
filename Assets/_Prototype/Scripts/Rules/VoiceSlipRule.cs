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
            if (VoiceDisguise.DeepVoiceFor != p.id) { s.VoiceSlip = true; return; }
            float chance = VoiceDisguise.DeepVoiceQuality == "high" ? 0.05f : VoiceDisguise.DeepVoiceQuality == "mid" ? 0.2f : 0.5f;
            s.VoiceSlip = Random.value < chance;
        }
    }
}
