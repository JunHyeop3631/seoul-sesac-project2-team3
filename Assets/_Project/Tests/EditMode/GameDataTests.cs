using System.Collections.Generic;
using Game.Data;
using NUnit.Framework;

namespace Game.Tests
{
    public class GameDataTests
    {
        static GameData Sample()
        {
            return new GameData
            {
                quota = 50_000_000,
                scripts = new[] { new ScriptData { id = "prosecutor", day = 1 }, new ScriptData { id = "loan", day = 1 } },
                personas = new[]
                {
                    new PersonaData
                    {
                        id = "youngsook", name = "박영숙", scheme = "prosecutor", trust = 25, mood = 55, amount = 32_000_000, day = 1,
                        clues = new[] { new ClueData { id = "son", text = "아들 군 복무" } },
                        posts = new[] { new PostData { date = "12.01", text = "아들 면회 다녀옴", clue = "son" } },
                    },
                    new PersonaData { id = "jungrye", name = "유정례", scheme = "loan", trust = 40, mood = 60, amount = 7_000_000, lead = true },
                },
                days = new[] { new DayData { day = 1, quota = 50_000_000 }, new DayData { day = 2, quota = 70_000_000, crackdown = true } },
                bossLines = new[] { new LineSetData { key = "blocked", lines = new[] { "번호 막혔다." } } },
                endings = new[] { new EndingData { id = "arrest", title = "검거" } },
            };
        }

        [Test]
        public void FindsByIdAndReturnsNullOrEmptyWhenMissing()
        {
            GameData data = Sample();
            Assert.AreEqual("박영숙", data.FindPersona("youngsook").name);
            Assert.IsNull(data.FindPersona("nobody"));
            Assert.AreEqual(1, data.FindScript("loan").day);
            Assert.IsNull(data.FindScript("kidnap"));
            Assert.IsTrue(data.FindDay(2).crackdown);
            Assert.IsNull(data.FindDay(6));
            Assert.AreEqual("번호 막혔다.", data.BossLines("blocked")[0]);
            Assert.AreEqual(0, data.BossLines("none").Length);
            Assert.AreEqual("검거", data.FindEnding("arrest").title);
        }

        [Test]
        public void MissingListsAreReadAsEmpty()
        {
            var empty = new GameData();
            Assert.IsNull(empty.FindPersona("x"));
            Assert.IsNull(empty.FindDay(1));
            Assert.AreEqual(0, empty.BossLines("x").Length);
            Assert.IsFalse(new PersonaData().HasPosts);
            Assert.AreEqual(1f, new PersonaData().Temper);
            Assert.AreEqual(1.5f, new PersonaData { temper = 1.5f }.Temper);
        }

        [Test]
        public void ConsistentDataHasNoProblems()
        {
            CollectionAssert.IsEmpty(GameDataCheck.Problems(Sample()));
        }

        [Test]
        public void CheckReportsWhatIsWrong()
        {
            GameData data = Sample();
            data.quota = 0;
            data.personas[1].id = "youngsook";
            data.personas[1].scheme = "romance";
            data.personas[0].trust = 120;
            data.personas[0].posts[0].clue = "daughter";
            data.days[1].day = 3;

            List<string> problems = GameDataCheck.Problems(data);

            Assert.AreEqual(6, problems.Count);
            StringAssert.Contains("quota", problems[0]);
            Assert.IsTrue(problems.Exists(p => p.Contains("겹친다")));
            Assert.IsTrue(problems.Exists(p => p.Contains("romance")));
            Assert.IsTrue(problems.Exists(p => p.Contains("신뢰도")));
            Assert.IsTrue(problems.Exists(p => p.Contains("daughter")));
            Assert.IsTrue(problems.Exists(p => p.Contains("2번째")));
            CollectionAssert.IsNotEmpty(GameDataCheck.Problems(null));
        }

        [Test]
        [Category("Unity")]
        public void ParsesJson()
        {
            const string json = "{\"quota\":50000000,\"personas\":[{\"id\":\"mira\",\"name\":\"백미라\",\"scheme\":\"family\"," +
                                "\"trust\":24,\"mood\":55,\"amount\":18000000,\"day\":3,\"familyName\":\"백하은\",\"videoQuality\":\"bad\"}]," +
                                "\"scripts\":[{\"id\":\"family\",\"day\":3,\"keywords\":[\"엄마\",\"아빠\"]}]," +
                                "\"days\":[{\"day\":1,\"quota\":50000000,\"unlocks\":[\"news\"],\"event\":\"\"}]}";
            GameData data = GameDataJson.Parse(json);

            Assert.AreEqual(50_000_000, data.quota);
            Assert.AreEqual("백하은", data.FindPersona("mira").familyName);
            Assert.AreEqual("bad", data.FindPersona("mira").videoQuality);
            Assert.AreEqual(2, data.FindScript("family").keywords.Length);
            Assert.AreEqual("news", data.FindDay(1).unlocks[0]);
            CollectionAssert.IsEmpty(GameDataCheck.Problems(data));
        }

        [Test]
        [Category("Unity")]
        public void ShippedDataFileIsConsistent()
        {
            GameData data = new ResourcesGameDataSource().Load();

            CollectionAssert.IsEmpty(GameDataCheck.Problems(data));
            Assert.AreEqual(50_000_000, data.quota);
            Assert.AreEqual(26, data.personas.Length);
            Assert.AreEqual(7, data.coworkers.Length);
            Assert.AreEqual(6, data.scripts.Length);
            Assert.AreEqual(5, data.days.Length);
            Assert.IsTrue(data.FindDay(4).crackdown);
            Assert.IsTrue(data.FindPersona("jiwon").decoy);
        }
    }
}
