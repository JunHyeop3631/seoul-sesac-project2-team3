using System;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 바깥 메일(서브 7장): 오늘 올 메일이 있으면 오전 중에 한 번 도착한다.
    public class MailEvent : OfficeEvent
    {
        readonly IWorkClock clock;
        readonly ProtoDatabase db;
        readonly Func<IMailDrop> mail;   // 메일 앱은 데스크톱이 앱을 만든 뒤에야 생긴다
        float mailAt = -1f;   // 도착 시각(게임 분). 없으면 -1

        public MailEvent(IWorkClock clock, ProtoDatabase db, Func<IMailDrop> mail)
        {
            this.clock = clock;
            this.db = db;
            this.mail = mail;
        }

        public override void Begin()
        {
            if (db.mails != null)
                foreach (var m in db.mails)
                    if (m.day == DayRecord.Day && !m.draft) { mailAt = Random.Range(10 * 60f, 13 * 60f); break; }
        }

        public override void Tick()
        {
            if (mailAt > 0f && clock.Minutes >= mailAt) { mailAt = -1f; mail()?.Arrive(); }
        }
    }
}
