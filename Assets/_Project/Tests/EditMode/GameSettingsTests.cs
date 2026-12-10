using System.Collections.Generic;
using Game.Settings;
using NUnit.Framework;

namespace Game.Tests
{
    public class GameSettingsTests
    {
        sealed class FakeStore : ISettingsStore
        {
            public readonly Dictionary<string, int> Values = new Dictionary<string, int>();
            public int Flushes;

            public int GetInt(string key, int fallback) => Values.TryGetValue(key, out int value) ? value : fallback;
            public void SetInt(string key, int value) => Values[key] = value;
            public void Flush() => Flushes++;
        }

        [Test]
        public void Defaults()
        {
            var s = new GameSettings();
            Assert.AreEqual(100, s.MasterVolume);
            Assert.AreEqual(100, s.VoiceVolume);
            Assert.AreEqual(100, s.OfficeVolume);
            Assert.IsTrue(s.Subtitles);
            Assert.AreEqual(SubtitleSize.Normal, s.SubtitleSize);
            Assert.AreEqual(InputMode.Voice, s.InputMode);
            Assert.AreEqual(100, s.MouseSensitivity);
            Assert.AreEqual(0, s.WorkHoursIndex);
            Assert.IsTrue(s.Fullscreen);
            Assert.IsFalse(new GameSettings(fullscreenNow: false).Fullscreen);
        }

        [TestCase(55, 60)]
        [TestCase(54, 50)]
        [TestCase(-20, 0)]
        [TestCase(250, 100)]
        public void VolumeSnapsToTenAndStaysInRange(int value, int expected)
        {
            var s = new GameSettings { MasterVolume = value, VoiceVolume = value, OfficeVolume = value };
            Assert.AreEqual(expected, s.MasterVolume);
            Assert.AreEqual(expected, s.VoiceVolume);
            Assert.AreEqual(expected, s.OfficeVolume);
            Assert.AreEqual(expected / 100f, s.VoiceVolume01, 1e-6f);
        }

        [TestCase(195, 200)]
        [TestCase(300, 200)]
        [TestCase(-1, 0)]
        public void SensitivityGoesUpToTwoHundred(int value, int expected)
        {
            var s = new GameSettings { MouseSensitivity = value };
            Assert.AreEqual(expected, s.MouseSensitivity);
            Assert.AreEqual(expected / 100f, s.MouseSensitivityScale, 1e-6f);
        }

        [Test]
        public void DerivedValues()
        {
            var s = new GameSettings();
            Assert.AreEqual(34, s.SubtitlePixels);

            s.SubtitleSize = SubtitleSize.Small;
            Assert.AreEqual(26, s.SubtitlePixels);
            s.SubtitleSize = SubtitleSize.Large;
            Assert.AreEqual(44, s.SubtitlePixels);
        }

        [Test]
        public void WorkHoursIndexIsNeverNegative()
        {
            var s = new GameSettings { WorkHoursIndex = 3 };
            Assert.AreEqual(3, s.WorkHoursIndex);
            s.WorkHoursIndex = -2;
            Assert.AreEqual(0, s.WorkHoursIndex);
        }

        [Test]
        public void SaveThenLoadRestoresEveryValue()
        {
            var store = new FakeStore();
            var saved = new GameSettings
            {
                MasterVolume = 70,
                VoiceVolume = 40,
                OfficeVolume = 0,
                Subtitles = false,
                SubtitleSize = SubtitleSize.Large,
                InputMode = InputMode.Typing,
                MouseSensitivity = 150,
                Fullscreen = false,
                WorkHoursIndex = 1,
            };
            saved.Save(store);
            Assert.AreEqual(1, store.Flushes);

            var loaded = new GameSettings();
            loaded.Load(store);

            Assert.AreEqual(70, loaded.MasterVolume);
            Assert.AreEqual(40, loaded.VoiceVolume);
            Assert.AreEqual(0, loaded.OfficeVolume);
            Assert.IsFalse(loaded.Subtitles);
            Assert.AreEqual(SubtitleSize.Large, loaded.SubtitleSize);
            Assert.AreEqual(InputMode.Typing, loaded.InputMode);
            Assert.AreEqual(150, loaded.MouseSensitivity);
            Assert.IsFalse(loaded.Fullscreen);
            Assert.AreEqual(1, loaded.WorkHoursIndex);
        }

        [Test]
        public void LoadFromEmptyStoreKeepsCurrentValues()
        {
            var s = new GameSettings(fullscreenNow: false) { MasterVolume = 30 };
            s.Load(new FakeStore());

            Assert.AreEqual(30, s.MasterVolume);
            Assert.IsFalse(s.Fullscreen);
            Assert.AreEqual(0, s.WorkHoursIndex);
        }

        [Test]
        public void LoadIgnoresValuesOutOfRange()
        {
            var store = new FakeStore();
            new GameSettings().Save(store);
            store.Values["settings.subtitleSize"] = 9;
            store.Values["settings.masterVolume"] = 999;
            store.Values["settings.workHours"] = -1;

            var s = new GameSettings { WorkHoursIndex = 1 };
            s.Load(store);

            Assert.AreEqual(1, s.WorkHoursIndex);
            Assert.AreEqual(SubtitleSize.Normal, s.SubtitleSize);
            Assert.AreEqual(100, s.MasterVolume);
        }
    }
}
