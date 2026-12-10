using System;
using System.Collections.Generic;

namespace Game.Prototype.Voice
{
    // 음성 모드별 파이프라인 등록 표. 조립 지점이 채운다.
    // 모드를 더할 때 VoicePipeline이나 통화 쪽을 고치지 않는다.
    public class VoicePipelineTable
    {
        readonly Dictionary<VoiceMode, Func<Persona, IVoiceEvents, PhoneVoiceOut, VoicePipeline>> makers =
            new Dictionary<VoiceMode, Func<Persona, IVoiceEvents, PhoneVoiceOut, VoicePipeline>>();

        public void Register(VoiceMode mode, Func<Persona, IVoiceEvents, PhoneVoiceOut, VoicePipeline> make)
        {
            makers[mode] = make;
        }

        // 등록되지 않은 모드면 null
        public VoicePipeline Create(VoiceMode m, Persona p, IVoiceEvents e, PhoneVoiceOut o)
        {
            return makers.TryGetValue(m, out var make) ? make(p, e, o) : null;
        }
    }
}
