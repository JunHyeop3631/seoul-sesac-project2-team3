using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 대포통장(서브 4장 계좌 관리, 7장 지급정지).
    // 2일차부터 받은 돈은 바로 실적이 되지 않고 이 통장에 머문다. 계좌 관리 앱에서 옮겨야 실적으로 인정된다.
    // 오래 두면 위험도가 오르고, 피해자가 신고하면 그 돈이 묶인다.
    public class MuleAccount : MonoBehaviour
    {
        public static MuleAccount I { get; private set; }

        public class Entry
        {
            public string from;
            public string victimId;
            public long amount;
            public float arrived;     // 게임 분
            public float freezeAt;    // 게임 분. 0 이하면 신고 안 함
            public bool riskApplied, frozen, moved;
        }

        public readonly List<Entry> Entries = new List<Entry>();
        public event Action Changed;
        public event Action<Entry> Frozen;

        public const float LingerMinutes = 60f;   // 게임 시간 1시간 넘게 두면 위험도 +5
        public const long BigAmount = 30_000_000; // 한 번에 3,000만 원 넘게 받으면 위험도 +5

        public static bool Active => Campaign.AppUnlocked("account");

        void Awake() => I = this;

        // 송금 확인 앱이나 채팅 사기가 부른다. 1일차는 바로 실적, 2일차부터는 통장에 머문다.
        public void Deposit(string from, string victimId, long amount, float reportChance, string aftermath)
        {
            if (amount >= BigAmount) Campaign.AddRisk(5f, "큰 금액 " + Money.Won(amount));
            var v = new DayRecord.Victim { id = victimId, name = from, amount = amount, day = DayRecord.Day, aftermath = aftermath };
            DayRecord.Victims.Add(v);
            if (!Active)
            {
                ProtoGame.I.Context.Scores.AddSuccess(ProtoGame.I.Context.Scores.Player, amount);
                return;
            }
            var e = new Entry { from = from, victimId = victimId, amount = amount, arrived = ProtoGame.I.Context.Clock.Minutes };
            if (Random.value < reportChance) e.freezeAt = e.arrived + Random.Range(25f, 90f);
            Entries.Add(e);
            ProtoSfx.Play("notify", 0.6f);
            Win98Desktop.I?.ShowBalloon("계좌 관리", $"{from}  {Money.Won(amount)} 입금. 빨리 옮길 것.");
            var app = Win98Desktop.I?.Get<AccountApp>();
            app?.Ping();
            Changed?.Invoke();
        }

        public bool Move(Entry e)
        {
            if (e == null || e.moved || e.frozen) return false;
            e.moved = true;
            ProtoGame.I.Context.Scores.AddSuccess(ProtoGame.I.Context.Scores.Player, e.amount);
            Changed?.Invoke();
            return true;
        }

        public long Waiting
        {
            get { long n = 0; foreach (var e in Entries) if (!e.moved && !e.frozen) n += e.amount; return n; }
        }

        void Update()
        {
            var g = ProtoGame.I != null ? ProtoGame.I.Context : null;
            if (g == null) return;
            foreach (var e in Entries)
            {
                if (e.moved || e.frozen) continue;
                if (!e.riskApplied && g.Clock.Minutes - e.arrived > LingerMinutes)
                {
                    e.riskApplied = true;
                    Campaign.AddRisk(5f, "대포통장에 오래 둠");
                }
                if (e.freezeAt > 0f && g.Clock.Minutes >= e.freezeAt) Freeze(e, "피해자 신고로 지급정지");
            }
        }

        void Freeze(Entry e, string why)
        {
            e.frozen = true;
            foreach (var v in DayRecord.Victims) if (v.id == e.victimId && v.amount == e.amount) v.frozen = true;
            Win98Desktop.I?.ShowBalloon("계좌 관리", $"{e.from} {Money.Won(e.amount)} {why}");
            ProtoSfx.Play("error", 0.7f);
            Frozen?.Invoke(e);
            Changed?.Invoke();
        }

        // 퇴근: 옮기지 않은 돈은 밤사이 지급정지로 묶인다
        public long FreezeLeftovers()
        {
            long lost = 0;
            foreach (var e in Entries)
                if (!e.moved && !e.frozen) { Freeze(e, "밤사이 지급정지"); lost += e.amount; }
            return lost;
        }
    }
}
