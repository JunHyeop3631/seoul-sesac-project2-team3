using UnityEngine;

namespace Game.Prototype
{
    // 사내 방송(메인 6-8): 차임 소리, TV 공지, 화면 아래 자막.
    public class OfficeBroadcast
    {
        readonly SubtitleOverlay subtitles;
        static AudioClip chime;

        public OfficeBroadcast(SubtitleOverlay subtitles)
        {
            this.subtitles = subtitles;
        }

        public void Broadcast(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (chime == null) chime = MakeChime();
            ProtoAudio.I?.PlayClip(chime, 0.5f);
            LeaderboardTv.I?.Notice("사내 방송", text);
            subtitles.ShowSubtitle("[사내 방송] " + text, 6f);
        }

        // 띵-동 두 음
        static AudioClip MakeChime()
        {
            int rate = 44100;
            int n = (int)(rate * 1.4f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float f = t < 0.55f ? 784f : 622f;
                float local = t < 0.55f ? t : t - 0.55f;
                float env = Mathf.Exp(-local * 3.2f) * Mathf.Clamp01(local * 60f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.6f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.15f) * env * 0.5f;
            }
            var clip = AudioClip.Create("chime", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
