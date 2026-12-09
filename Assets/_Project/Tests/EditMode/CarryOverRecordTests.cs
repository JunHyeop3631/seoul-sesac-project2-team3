using System;
using Game.Records;
using NUnit.Framework;

namespace Game.Tests
{
    public class CarryOverRecordTests
    {
        [TestCase(0, "주의")]
        [TestCase(39, "주의")]
        [TestCase(40, "경고")]
        [TestCase(69, "경고")]
        [TestCase(70, "위험")]
        [TestCase(100, "위험")]
        public void RiskWord(int risk, string expected)
        {
            Assert.AreEqual(expected, RiskWords.For(risk));
        }

        [Test]
        public void StartsAsDayOneWithInitialGoal()
        {
            var r = new CarryOverRecord();
            Assert.AreEqual(1, r.Progress.Day);
            Assert.AreEqual(0, r.Progress.Warnings);
            Assert.AreEqual(0, r.Risk.Risk);
            Assert.AreEqual(1_000_000_000, r.Wallet.GraduationGoal);
            Assert.IsTrue(r.IsNewGame);
        }

        [Test]
        public void ValuesClampToRange()
        {
            var r = new CarryOverRecord();
            r.Progress.Day = 9;
            r.Progress.Warnings = 5;
            r.Risk.Risk = 130;
            r.Wallet.ChangerLevel = 7;
            Assert.AreEqual(5, r.Progress.Day);
            Assert.AreEqual(2, r.Progress.Warnings);
            Assert.AreEqual(100, r.Risk.Risk);
            Assert.AreEqual(2, r.Wallet.ChangerLevel);

            r.Progress.Day = 0;
            r.Risk.Risk = -1;
            r.Wallet.MyShare = -500;
            Assert.AreEqual(1, r.Progress.Day);
            Assert.AreEqual(0, r.Risk.Risk);
            Assert.AreEqual(0, r.Wallet.MyShare);
        }

        [Test]
        public void NewGameUntilNamesAreAssigned()
        {
            var r = new CarryOverRecord();
            r.Names.Assign("김민수", new[] { "a", "b", "c", "d", "e", "f", "g" });

            Assert.IsFalse(r.IsNewGame);
            Assert.AreEqual("김민수", r.Names.Player);
            Assert.AreEqual("c", r.Names.Coworker(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => r.Names.Coworker(7));
            Assert.Throws<ArgumentException>(() => r.Names.Assign("", new[] { "a" }));
            Assert.Throws<ArgumentException>(() => r.Names.Assign("x", new[] { "a", " " }));
            Assert.AreEqual("김민수", r.Names.Player);
        }

        [Test]
        public void ChatRoomIsCreatedOnFirstUseAndKept()
        {
            var r = new CarryOverRecord();
            Assert.AreEqual(0, r.Messaging.ChatRooms.Count);

            r.Messaging.Room("family").Trust = 140;
            r.Messaging.Room("family").Messages.Add(new ChatMessage(true, "아버지"));

            Assert.AreEqual(1, r.Messaging.ChatRooms.Count);
            Assert.AreEqual(100, r.Messaging.Room("family").Trust);
            Assert.AreEqual(1, r.Messaging.Room("family").Messages.Count);
        }

        [Test]
        public void ResetClearsAllButFrontEndFlags()
        {
            var r = new CarryOverRecord();
            r.Progress.Day = 3;
            r.Progress.RemovedSeats.Add(4);
            r.Progress.PaidVictims.Add("youngsook");
            r.Risk.Reporters.Add("p1");
            r.Risk.NumberBlocked = true;
            r.Wallet.GraduationGoal = 1_500_000_000;
            r.Wallet.BribeUsed = true;
            r.Ending.Evidence.Add("call_youngsook");
            r.Ending.Victims.Add(new VictimRecord("박영숙", 32_000_000, 1, ""));
            r.Messaging.Room("family").Trust = 40;
            r.Messaging.SmsClicksTomorrow = 2;
            r.Screen.TitlePassed = true;
            r.Screen.OpeningSeen = true;
            r.Screen.SeatMoved = true;
            r.Names.Assign("김민수", new[] { "a", "b", "c", "d", "e", "f", "g" });

            r.Reset();

            Assert.AreEqual(1, r.Progress.Day);
            Assert.AreEqual(0, r.Progress.RemovedSeats.Count);
            Assert.AreEqual(0, r.Progress.PaidVictims.Count);
            Assert.AreEqual(0, r.Risk.Reporters.Count);
            Assert.IsFalse(r.Risk.NumberBlocked);
            Assert.AreEqual(WalletRecord.InitialGraduationGoal, r.Wallet.GraduationGoal);
            Assert.IsFalse(r.Wallet.BribeUsed);
            Assert.AreEqual(0, r.Ending.Evidence.Count);
            Assert.AreEqual(0, r.Ending.Victims.Count);
            Assert.AreEqual(0, r.Messaging.ChatRooms.Count);
            Assert.AreEqual(0, r.Messaging.SmsClicksTomorrow);
            Assert.IsFalse(r.Screen.SeatMoved);
            Assert.IsTrue(r.Screen.TitlePassed);
            Assert.IsTrue(r.Screen.OpeningSeen);
            Assert.IsTrue(r.IsNewGame);
        }

        [Test]
        public void CountsEvidenceByKind()
        {
            var e = new EndingRecord();
            e.Evidence.Add("call_a");
            e.Evidence.Add("call_b");
            e.Evidence.Add("call_b");
            e.Evidence.Add("acct_2");
            e.Evidence.Add("watch_3");

            Assert.AreEqual(2, e.CountEvidence(EndingRecord.CallEvidence));
            Assert.AreEqual(1, e.CountEvidence(EndingRecord.AccountEvidence));
            Assert.AreEqual(1, e.CountEvidence(EndingRecord.WatchEvidence));
        }
    }
}
