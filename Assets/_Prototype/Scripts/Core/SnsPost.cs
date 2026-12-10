using System;

namespace Game.Prototype
{
    [Serializable]
    public class SnsPost
    {
        public string date;
        public string text;
        public string clue;        // 비어 있으면 단서 없음
        public string video;       // 영상 게시물이면 목소리 원본 품질(low | mid | high). 딥보이스 앱이 읽음(서브 2장)
        public string voiceOf;     // 영상 속 목소리 주인(예: 딸 김하은)
    }
}
