using System;
using System.Collections.Generic;
using Game.Audio.Phone;
using NUnit.Framework;

namespace Game.Tests
{
    public class PhoneVoiceTests
    {
        static byte[] Pcm(params short[] samples)
        {
            var bytes = new byte[samples.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                bytes[i * 2] = (byte)(samples[i] & 0xFF);
                bytes[i * 2 + 1] = (byte)((samples[i] >> 8) & 0xFF);
            }
            return bytes;
        }

        static byte[] Tone(float hz, int count, int rate = 24000, float amp = 0.5f)
        {
            var s = new short[count];
            for (int i = 0; i < count; i++) s[i] = (short)(Math.Sin(2 * Math.PI * hz * i / rate) * amp * 32767);
            return Pcm(s);
        }

        [Test]
        public void JoinerKeepsSamplesAlignedAcrossOddChunks()
        {
            var bytes = Pcm(1000, -2000, 3000);
            var whole = new List<float>();
            new PcmJoiner().Push(bytes, whole);

            var split = new List<float>();
            var j = new PcmJoiner();
            j.Push(bytes, 0, 3, split);
            Assert.IsTrue(j.HasLeftover);
            j.Push(bytes, 3, 3, split);

            CollectionAssert.AreEqual(whole, split);
            Assert.AreEqual(3, split.Count);
            Assert.AreEqual(-2000 / 32768f, split[1], 1e-6f);
        }

        [Test]
        public void MuLawRoundTripIsClose()
        {
            foreach (var v in new[] { 0f, 0.1f, -0.3f, 0.9f, -1f })
                Assert.AreEqual(v, MuLaw.RoundTrip(v), 0.03f);
        }

        static float Rms(float hz)
        {
            var filter = new TelephoneFilter(24000);
            double sum = 0; int n = 0;
            for (int i = 0; i < 24000; i++)
            {
                float y = filter.Process((float)Math.Sin(2 * Math.PI * hz * i / 24000) * 0.5f);
                if (i >= 4000) { sum += y * y; n++; }
            }
            return (float)Math.Sqrt(sum / n);
        }

        [Test]
        public void FilterKeepsTelephoneBandOnly()
        {
            float pass = Rms(1000f);
            Assert.Greater(pass, 0.2f);
            Assert.Less(Rms(60f), pass * 0.1f);
            Assert.Less(Rms(9000f), pass * 0.1f);
        }

        [Test]
        public void BusyWhileVoiceRemainsAndFlushEmpties()
        {
            var output = new PhoneVoiceOutput(new LineNoise(new Random(1)));
            output.BeginCall(lineNoise: false);
            Assert.IsFalse(output.Busy);
            output.Push(Tone(1000, 2400));
            Assert.IsTrue(output.Busy);

            output.Flush();
            Assert.IsFalse(output.Busy);
            var buf = new float[256];
            output.Fill(buf, 2, 48000);
            foreach (var s in buf) Assert.AreEqual(0f, s);
        }

        [Test]
        public void PlaysOutAtOutputRate()
        {
            var output = new PhoneVoiceOutput(new LineNoise(new Random(1)));
            output.BeginCall(false);
            output.Push(Tone(1000, 240)); // 24kHz 10ms
            var buf = new float[480 * 2 + 64]; // 48kHz 스테레오 10ms보다 조금 더
            output.Fill(buf, 2, 48000);
            Assert.IsFalse(output.Busy);
            bool any = false;
            for (int i = 0; i < 480 * 2; i++) if (Math.Abs(buf[i]) > 0.01f) any = true;
            Assert.IsTrue(any);
            for (int i = 0; i < buf.Length; i += 2) Assert.AreEqual(buf[i], buf[i + 1]);
        }

        [Test]
        public void LineNoiseFadesInAndOut()
        {
            var noise = new LineNoise(new Random(1), fadeSeconds: 1f);
            Assert.AreEqual(0f, noise.Next(1000));
            noise.SetOn(true);
            for (int i = 0; i < 500; i++) noise.Next(1000);
            Assert.AreEqual(0.5f, noise.Level, 0.01f);
            for (int i = 0; i < 600; i++) noise.Next(1000);
            Assert.AreEqual(1f, noise.Level);
            noise.SetOn(false);
            for (int i = 0; i < 1100; i++) noise.Next(1000);
            Assert.AreEqual(0f, noise.Level);
        }

        [Test]
        public void EndCallClearsVoiceAndTurnsNoiseOff()
        {
            var noise = new LineNoise(new Random(1));
            var output = new PhoneVoiceOutput(noise);
            output.BeginCall(lineNoise: true);
            Assert.IsTrue(noise.On);
            output.Push(Tone(1000, 2400));
            output.EndCall();
            Assert.IsFalse(output.Busy);
            Assert.IsFalse(noise.On);
        }
    }
}
