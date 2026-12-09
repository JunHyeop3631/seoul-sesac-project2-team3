using System.Collections.Generic;
using Game.Ai.Settings;
using NUnit.Framework;

namespace Game.Tests
{
    public class AiSettingsTests
    {
        [Test]
        public void ParsesKeyFile()
        {
            Dictionary<string, string> map = KeyFileParser.Parse(
                "# 주석\r\nANTHROPIC_API_KEY = \"abc\"\n\nELEVENLABS_API_KEY=xyz\nbroken line\n=novalue\n");
            Assert.AreEqual("abc", map["ANTHROPIC_API_KEY"]);
            Assert.AreEqual("xyz", map["ELEVENLABS_API_KEY"]);
            Assert.AreEqual(2, map.Count);
            Assert.AreEqual(0, KeyFileParser.Parse(null).Count);
        }

        [Test]
        public void ReportsMissingKeys()
        {
            var files = new Dictionary<string, string> { { "a", "ANTHROPIC_API_KEY=abc\nELEVENLABS_API_KEY=" } };
            AiKeys keys = new AiKeyLoader(p => files.TryGetValue(p, out string t) ? t : null).Load(new[] { "a", "nope" });

            Assert.IsTrue(keys.Has(AiKeys.Anthropic));
            CollectionAssert.AreEqual(new[] { AiKeys.ElevenLabs }, keys.Missing);
            Assert.IsFalse(keys.Complete);
            StringAssert.Contains(AiKeys.ElevenLabs, keys.MissingMessage);
            StringAssert.DoesNotContain("abc", keys.MissingMessage);
        }

        [Test]
        public void EarlierFileWins()
        {
            var files = new Dictionary<string, string>
            {
                { "first", "ANTHROPIC_API_KEY=one" },
                { "second", "ANTHROPIC_API_KEY=two\nELEVENLABS_API_KEY=el" },
            };
            AiKeys keys = new AiKeyLoader(p => files.TryGetValue(p, out string t) ? t : null).Load(new[] { "first", "second" });

            Assert.AreEqual("one", keys.Get(AiKeys.Anthropic));
            Assert.AreEqual("el", keys.Get(AiKeys.ElevenLabs));
            Assert.IsTrue(keys.Complete);
            Assert.AreEqual("", keys.MissingMessage);
            Assert.IsNull(keys.Get("OTHER"));
        }

        [Test]
        public void CandidatePathsUserProfileFirst()
        {
            IReadOnlyList<string> paths = AiKeyLoader.CandidatePaths("C:/Users/u", "D:/Game");
            Assert.AreEqual(2, paths.Count);
            StringAssert.StartsWith("C:/Users/u", paths[0]);
            StringAssert.Contains("sogang2", paths[0]);
            StringAssert.EndsWith("keys.env", paths[0]);
            StringAssert.StartsWith("D:/Game", paths[1]);
            StringAssert.EndsWith("keys.env", paths[1]);

            Assert.AreEqual(1, AiKeyLoader.CandidatePaths("C:/Users/u", null).Count);
        }

        [Test]
        public void ConfigDefaults()
        {
            var cfg = new AiConfig();
            Assert.AreEqual(CallMode.Ai, cfg.Mode);
            Assert.IsTrue(cfg.bargeIn);
            Assert.IsTrue(cfg.fillerOn);
            Assert.AreEqual(3, cfg.fillers.Length);
            Assert.AreEqual(0.6f, cfg.fillerDelay, 1e-4f);
            Assert.AreEqual(1.12f, cfg.ttsSpeed, 1e-4f);
            Assert.IsNull(cfg.FindPersona("youngsook"));

            cfg.mode = " mock ";
            Assert.AreEqual(CallMode.Mock, cfg.Mode);
            cfg.mode = null;
            Assert.AreEqual(CallMode.Ai, cfg.Mode);
        }

        [Test]
        [Category("Unity")]
        public void ParsesConfigJson()
        {
            const string json = "{\"mode\":\"Mock\",\"claudeModel\":\"m\",\"bargeIn\":false,\"ttsSpeed\":1.2," +
                                "\"personas\":[{\"id\":\"youngsook\",\"voice\":\"v1\",\"sheet\":\"s\",\"nameHints\":[\"김민준\"]}," +
                                "{\"id\":\"seoyeon\",\"voice\":\"v2\"}]}";
            AiConfig cfg = AiConfigJson.Parse(json);

            Assert.AreEqual(CallMode.Mock, cfg.Mode);
            Assert.AreEqual("m", cfg.claudeModel);
            Assert.IsFalse(cfg.bargeIn);
            Assert.IsTrue(cfg.fillerOn);
            Assert.AreEqual(1.2f, cfg.ttsSpeed, 1e-4f);
            Assert.AreEqual("김민준", cfg.FindPersona("youngsook").NameHints[0]);
            Assert.IsFalse(cfg.FindPersona("seoyeon").HasSheet);
            Assert.AreEqual(0, cfg.FindPersona("seoyeon").NameHints.Length);
            Assert.IsNull(cfg.FindPersona("none"));
        }

        [Test]
        [Category("Unity")]
        public void DefaultModeIsAi()
        {
            Assert.AreEqual(CallMode.Ai, AiConfigJson.Parse("").Mode);
            Assert.AreEqual(CallMode.Ai, AiConfigJson.Parse("{\"claudeModel\":\"x\"}").Mode);
        }
    }
}
