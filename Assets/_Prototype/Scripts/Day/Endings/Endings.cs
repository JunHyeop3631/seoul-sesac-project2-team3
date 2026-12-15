using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Prototype
{
    // 엔딩 다섯 가지와 피해자 후일담(서브 6장)의 진행 순서: 준비, 사전 연출, 본문, 후일담, 근무 기록, 다시 시작.
    // 엔딩마다 다른 사전 연출은 IEndingIntro, 화면은 EndingScreen 이 맡는다.
    public class Endings : MonoBehaviour, IEndingTrigger
    {
        public bool Running { get; private set; }

        bool waitKey;
        IWorkClock clock;
        ICoworkerSim coworkers;
        ICallLine calls;
        IGamePause pause;
        IScoreboard scores;
        ProtoDatabase db;
        ISceneReloader reloader;
        EndingScreen screen;
        IEndingIntro[] intros;

        // 조립 지점이 Start 전에 부른다
        public void Init(IWorkClock clock, ICoworkerSim coworkers, ICallLine calls, IGamePause pause, IScoreboard scores, ProtoDatabase db,
            ISceneReloader reloader, EndingScreen screen, IEndingIntro[] intros)
        {
            this.clock = clock;
            this.coworkers = coworkers;
            this.calls = calls;
            this.pause = pause;
            this.scores = scores;
            this.db = db;
            this.reloader = reloader;
            this.screen = screen;
            this.intros = intros;
        }

        public void Trigger(string id)
        {
            if (Running) return;
            Running = true;
            StartCoroutine(Play(id));
        }

        IEnumerator Play(string id)
        {
            clock.Paused = true;
            coworkers.Active = false;
            calls?.HangUp();
            pause.Set(false);

            // 엔딩 직전 연출
            var intro = IntroFor(id);
            if (intro != null) yield return intro.Play();

            screen.Build();
            float t = 0f;
            while (t < 2f) { t += Time.unscaledDeltaTime; screen.Alpha = Mathf.SmoothStep(0, 1, t / 2f); AudioListener.volume = Mathf.Lerp(ProtoSettings.Master, ProtoSettings.Master * 0.25f, t / 2f); yield return null; }
            screen.Alpha = 1f;
            coworkers.Active = false;

            var text = Find(id);
            if (intro is EscapeIntro escape)
                yield return escape.PlayEnding(screen, text);
            else
            {
                yield return screen.Line(text.title, 40, new Color(0.85f, 0.85f, 0.85f), 1.2f);
                if (intro is DisposalIntro disposal)
                    yield return disposal.PlayBody(screen, text.lines);
                else
                    foreach (var l in text.lines) yield return screen.Line(l, 22, new Color(0.7f, 0.7f, 0.7f), 2.6f);
            }
            yield return screen.Wait(2f);
            screen.Clear();

            // 피해자 후일담: 받아 낸 금액이 큰 순서로 최대 3명
            var victims = new List<DayRecord.Victim>(DayRecord.Victims);
            victims.Sort((a, b) => b.amount.CompareTo(a.amount));
            yield return screen.Line("그 뒤", 30, new Color(0.8f, 0.8f, 0.8f), 1.2f);
            if (victims.Count == 0) yield return screen.Line("이번 근무에서 송금한 사람은 없었다.", 20, new Color(0.6f, 0.6f, 0.6f), 2f);
            var seen = new HashSet<string>();
            int shown = 0;
            foreach (var v in victims)
            {
                if (shown >= 3 || !seen.Add(v.id)) continue;
                shown++;
                string body = string.IsNullOrEmpty(v.aftermath) ? $"{v.name} 씨는 {Money.Won(v.amount)}을 잃었다. 대출로 메웠다." : v.aftermath;
                if (v.frozen) body += " 지급정지 덕분에 일부는 돌려받았지만, 나머지는 끝내 찾지 못했다.";
                yield return screen.Line(body, 19, new Color(0.62f, 0.62f, 0.62f), 4.5f, true);
            }
            yield return screen.Wait(2.5f);
            screen.Clear();

            long total = DayRecord.Total + scores.Player.amount;
            yield return screen.Line("근무 기록 종료", 44, new Color(0.78f, 0.78f, 0.78f), 0.8f);
            yield return screen.Line($"{DayRecord.Day}일 근무   누적 실적 {Money.Won(total)}", 24, new Color(0.5f, 0.5f, 0.5f), 1.2f);
            bool restartDay1 = intro != null && intro.RestartsAtDayOne;
            yield return screen.Line(restartDay1 ? "아무 키나 누르면 1일차부터" : "아무 키나 누르면 처음 화면으로", 20, new Color(0.35f, 0.35f, 0.35f), 0.5f);

            waitKey = true;
            while (!EndingScreen.AnyKey()) yield return null;
            SaveFile.DeleteSave();
            DayRecord.Reset();
            Watch.Entries.Clear();
            if (!restartDay1) { DayRecord.Booted = false; DayRecord.OpeningShown = false; }
            Running = false;
            reloader.Reload();
        }

        IEndingIntro IntroFor(string id)
        {
            foreach (var i in intros) if (i.Id == id) return i;
            return null;
        }

        EndingText Find(string id)
        {
            if (db.endings != null) foreach (var e in db.endings) if (e.id == id) return e;
            return new EndingText { id = id, title = "끝", lines = new string[0] };
        }
    }
}
