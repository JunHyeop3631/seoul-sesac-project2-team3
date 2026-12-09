using Game.Display.Crt;
using NUnit.Framework;

namespace Game.Tests
{
    public class CrtSettingsTests
    {
        [Test]
        public void MonitorTurnsEverythingOn()
        {
            CrtSettings s = CrtSettings.Monitor;
            Assert.Greater(s.curvature, 0f);
            Assert.Greater(s.scanline, 0f);
            Assert.Greater(s.mask, 0f);
            Assert.Greater(s.bleed, 0f);
            Assert.Greater(s.vignette, 0f);
            Assert.Greater(s.flicker, 0f);
            Assert.Greater(s.glare, 0f);
            Assert.AreEqual(0.004f, s.bezel.x);
            Assert.AreEqual(0.005f, s.bezel.y);
            Assert.AreEqual(0.02f, s.cornerRadius);
        }

        [Test]
        public void TvTurnsOffBulgeFlickerBezelAndCorners()
        {
            CrtSettings s = CrtSettings.Tv;
            Assert.AreEqual(0f, s.curvature);
            Assert.AreEqual(0f, s.flicker);
            Assert.AreEqual(0f, s.bezel.x);
            Assert.AreEqual(0f, s.bezel.y);
            Assert.AreEqual(0f, s.cornerRadius);
            Assert.Greater(s.scanline, 0f);
            Assert.Greater(s.mask, 0f);
            Assert.Greater(s.bleed, 0f);
            Assert.Greater(s.glare, 0f);
            Assert.Less(s.vignette, CrtSettings.Monitor.vignette);
        }

        [Test]
        public void LcdUsesTheDocumentedValues()
        {
            CrtSettings s = CrtSettings.Lcd;
            Assert.AreEqual(0f, s.curvature);
            Assert.AreEqual(0f, s.flicker);
            Assert.AreEqual(0f, s.bezel.x);
            Assert.AreEqual(0f, s.bezel.y);
            Assert.AreEqual(0f, s.cornerRadius);
            Assert.AreEqual(0.04f, s.scanline);
            Assert.AreEqual(0.03f, s.mask);
            Assert.AreEqual(0.18f, s.vignette);
        }
    }
}
