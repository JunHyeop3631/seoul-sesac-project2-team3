using System;
using Game.Desktop.Programs;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class ProgramContractTests
    {
        class FakeProgram : IProgram
        {
            public FakeProgram(string id, bool listed = true, bool work = true)
            {
                Info = new ProgramInfo(id, id, null, new Vector2(380, 330), new Vector2(40, 30), listed, work);
            }

            public ProgramInfo Info { get; }

            public void Build(IProgramHost host)
            {
            }
        }

        sealed class SelfUnlockingProgram : FakeProgram, IProgramUnlock
        {
            public SelfUnlockingProgram(string id) : base(id)
            {
            }

            public bool Unlocked { get; set; }
        }

        [Test]
        public void InfoDefaultsToListedWorkProgramWithIconNamedAfterId()
        {
            var info = new ProgramInfo("account", "계좌 관리", null, new Vector2(380, 330), new Vector2(40, 30));
            Assert.AreEqual("account", info.Id);
            Assert.AreEqual("계좌 관리", info.Title);
            Assert.AreEqual("account", info.IconId);
            Assert.IsTrue(info.Listed);
            Assert.IsTrue(info.Work);
            Assert.AreEqual(380f, info.DefaultSize.x);
            Assert.AreEqual(30f, info.DefaultPosition.y);
        }

        [Test]
        public void InfoRejectsEmptyIdAndEmptySize()
        {
            Assert.Throws<ArgumentException>(() => new ProgramInfo("", "제목", null, new Vector2(100, 100), Vector2.zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ProgramInfo("mail", "메일", null, new Vector2(0, 100), Vector2.zero));
        }

        [Test]
        public void ListedProgramFollowsTheDay()
        {
            var chat = new FakeProgram("chat");
            Assert.IsFalse(ProgramRules.IsUnlocked(chat, id => false));
            Assert.IsTrue(ProgramRules.IsUnlocked(chat, id => id == "chat"));
        }

        [Test]
        public void UnlistedProgramIsAlwaysUnlocked()
        {
            var shop = new FakeProgram("shop", listed: false);
            Assert.IsTrue(ProgramRules.IsUnlocked(shop, id => false));
        }

        [Test]
        public void ProgramWithItsOwnConditionIgnoresTheDay()
        {
            var evidence = new SelfUnlockingProgram("evidence");
            Assert.IsFalse(ProgramRules.IsUnlocked(evidence, id => true));

            evidence.Unlocked = true;
            Assert.IsTrue(ProgramRules.IsUnlocked(evidence, id => false));
        }
    }
}
