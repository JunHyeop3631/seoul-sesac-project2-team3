using System.Collections.Generic;
using Game.Ai.Settings;
using Game.Ai.Settings.Unity;
using NUnit.Framework;

namespace Game.Tests
{
    public class AiSettingsTests
    {
        [Test]
        public void ParsesKeyFile()
        {
            var map = KeyFileParser.Parse("# 주석\r\nANTHROPIC_API_KEY = \"abc\"\n\nELEVENLABS_API_KEY=xyz\nbroken line\n");
            Assert.AreEqual("abc", map["ANTHROPIC_API_KEY"]);
            Assert.AreEqual("xyz", map["ELEVENLABS_API_KEY"]);
            Assert.AreEqual(2, map.Count);
        }

        [Test]
        public void ReportsMissingKeys()
        {
            var files = new Dictionary<string, string> { { "a", "ANTHROPIC_API_KEY=abc\nELEVENLABS_API_KEY=" } };
            var keys = new AiKeyLoader(p => files.TryGetValue(p, out var t) ? t : null).Load(new[] { "a", "nope" });
            Assert.IsTrue(keys.Has(AiKeys.Anthropic));
            CollectionAssert.AreEqual(new[] { AiKeys.ElevenLabs }, keys.Missing);
            Assert.IsFalse(keys.Complete);
        }

        [Test]
        public void EarlierFileWins()
        {
            var files = new Dictionary<string, string>
            {
                { "first", "ANTHROPIC_API_KEY=one" },
                { "second", "ANTHROPIC_API_KEY=two\nELEVENLABS_API_KEY=el" },
            };
            var keys = new AiKeyLoader(p => files.TryGetValue(p, out var t) ? t : null).Load(new[] { "first", "second" });
            Assert.AreEqual("one", keys.Get(AiKeys.Anthropic));
            Assert.AreEqual("el", keys.Get(AiKeys.ElevenLabs));
            Assert.IsTrue(keys.Complete);
        }

        [Test]
        public void CandidatePathsUserProfileFirst()
        {
            var paths = AiKeyLoader.CandidatePaths("C:/Users/u", "D:/Game");
            Assert.AreEqual(2, paths.Count);
            StringAssert.EndsWith("keys.env", paths[0]);
            StringAssert.Contains("sogang2", paths[0]);
            StringAssert.StartsWith("D:/Game", paths[1]);
            Assert.AreEqual(1, AiKeyLoader.CandidatePaths("C:/Users/u", null).Count);
        }

        [Test]
        public void ParsesConfigJson()
        {
            const string json = "{\"mode\":\"Mock\",\"claudeModel\":\"m\",\"bargeIn\":false,\"ttsSpeed\":1.12," +
                                "\"personas\":[{\"id\":\"youngsook\",\"voice\":\"v1\",\"sheet\":\"s\",\"nameHints\":[\"김민준\"]}," +
                                "{\"id\":\"seoyeon\",\"voice\":\"v2\"}]}";
            var cfg = AiConfigJson.Parse(json);
            Assert.AreEqual(CallMode.Mock, cfg.Mode);
            Assert.AreEqual("m", cfg.claudeModel);
            Assert.IsFalse(cfg.bargeIn);
            Assert.AreEqual(1.12f, cfg.ttsSpeed, 1e-4f);
            Assert.AreEqual("김민준", cfg.FindPersona("youngsook").nameHints[0]);
            Assert.IsFalse(cfg.FindPersona("seoyeon").HasSheet);
            Assert.IsNull(cfg.FindPersona("none"));
        }

        [Test]
        public void DefaultModeIsA()
        {
            Assert.AreEqual(CallMode.A, AiConfigJson.Parse("").Mode);
            Assert.AreEqual(CallMode.A, AiConfigJson.Parse("{\"claudeModel\":\"x\"}").Mode);
        }
    }
}
