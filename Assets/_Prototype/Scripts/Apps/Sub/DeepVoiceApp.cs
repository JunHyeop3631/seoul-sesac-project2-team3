using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 딥보이스(서브 2장 가족 사칭, 3일차부터). 마실넷에서 찾은 영상 게시물로 자녀 목소리를 학습해
    // 통화 목소리를 바꾼다. 원본 품질이 낮을수록 통화 중에 목소리가 끊겨 들킬 확률이 높다.
    public class DeepVoiceApp : ProtoApp
    {
        readonly ProtoDatabase db;

        public DeepVoiceApp(ProtoDatabase db)
        {
            this.db = db;
        }

        public override string Id => "deepvoice";
        public override string Title => "딥보이스";
        public override string IconKey => "wave";
        public override Vector2 DefaultSize => new Vector2(380, 290);
        public override Vector2 DefaultPosition => new Vector2(260, 90);

        TMP_InputField query;
        RectTransform list;
        TextMeshProUGUI status;
        RectTransform fill;
        float progress = -1f;
        Persona learning;
        string learningQuality, learningVoice;

        public override void Build(RectTransform body)
        {
            var l = Win98.Label(body, "마실넷 아이디나 이름으로 영상 찾기", Win98.Size, Win98.Ink, true);
            l.rectTransform.TopBand(0, 16);
            query = Win98.Input(body, "예: 아이디 또는 이름");
            query.GetComponent<RectTransform>().TopBand(18, 24, 0, 64);
            query.onSubmit.AddListener(_ => Find());
            var b = Win98.Button(body, "찾기", Find);
            var rt = b.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 1);
            rt.sizeDelta = new Vector2(60, 24); rt.anchoredPosition = new Vector2(0, -18);

            list = Win98.ScrollList(body, out _, Win98.Field, 2, 3);
            ((RectTransform)list.parent.parent).Fill(0, 48, 0, 62);

            var g = Win98.Gauge(body, Win98.Hex(0x008080), out fill);
            g.rectTransform.BottomBand(40, 16);
            Win98.SetGauge(fill, 0f);
            status = Win98.Label(body, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            status.rectTransform.BottomBand(0, 36);
        }

        public override void OnOpened() => ShowCurrent();

        void ShowCurrent()
        {
            if (string.IsNullOrEmpty(VoiceDisguise.DeepVoiceFor)) { status.text = "학습된 목소리 없음."; return; }
            var p = db.FindById(VoiceDisguise.DeepVoiceFor);
            status.text = $"적용 중: {(p != null ? p.familyName ?? p.name : "?")} 목소리 (원본 품질 {QualityName(VoiceDisguise.DeepVoiceQuality)})\n<color=#808080>{p?.name} 님에게 걸 때만 효과가 있다.</color>";
        }

        static string QualityName(string q) => q == "high" ? "좋음" : q == "mid" ? "보통" : "나쁨";

        void Find()
        {
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            string q = query.text.Trim();
            if (q.Length < 2) return;
            int found = 0;
            foreach (var p in db.personas)
            {
                if (p.day > DayRecord.Day || p.posts == null) continue;
                bool match = (p.snsName != null && p.snsName.Contains(q)) || p.name.Contains(q) || (p.familyName != null && p.familyName.Contains(q));
                if (!match) continue;
                foreach (var post in p.posts)
                {
                    if (string.IsNullOrEmpty(post.video)) continue;
                    found++;
                    var per = p; var po = post;
                    var b = Win98.Button(list, $"▶ {post.date}  {Trim(post.text)}  [{QualityName(post.video)}]", () => Learn(per, po));
                    b.Layout(22);
                    b.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;
                }
            }
            if (found == 0) Win98.Label(list, "목소리가 담긴 영상이 없다. 마실넷에서 아이디를 먼저 찾아볼 것.", Win98.Size, Win98.Shadow, false, TextAlignmentOptions.TopLeft, true).Layout(32);
            Watch.Log($"딥보이스 검색 '{q}'");
        }

        static string Trim(string s) => string.IsNullOrEmpty(s) ? "" : s.Length > 18 ? s.Substring(0, 18) + "…" : s;

        void Learn(Persona p, SnsPost post)
        {
            if (progress >= 0f) return;
            learning = p;
            learningQuality = post.video;
            learningVoice = string.IsNullOrEmpty(post.voiceOf) ? p.familyName : post.voiceOf;
            progress = 0f;
            status.text = $"'{learningVoice}' 목소리 학습 중...";
            ProtoSfx.Play("typing_burst", 0.4f);
        }

        public override void Tick()
        {
            if (progress < 0f) return;
            progress += Time.deltaTime / 4f;
            Win98.SetGauge(fill, progress);
            if (progress < 1f) return;
            progress = -1f;
            VoiceDisguise.DeepVoiceFor = learning.id;
            VoiceDisguise.DeepVoiceQuality = learningQuality;
            ProtoSfx.Play("notify", 0.6f);
            Watch.Log($"딥보이스 학습: {learningVoice}");
            ShowCurrent();
        }
    }
}
