using NUnit.Framework;

namespace Game.Tests
{
    public class BuildProgressTests
    {
        static Wallet Funded(int credits) { var w = new Wallet(); w.Add(credits); return w; }

        static void Run(BuildProgress p, float seconds, float speed, Wallet w)
        {
            for (float t = 0; t < seconds - 1e-4f; t += 0.1f) p.Tick(0.1f, speed, w);
        }

        [Test]
        public void Pays_gradually_and_finishes()
        {
            var w = Funded(1000);
            var p = new BuildProgress(300, 8f);
            Run(p, 4f, 1f, w);
            Assert.AreEqual(150, p.Paid, 1);
            Assert.IsFalse(p.Done);
            Run(p, 4.2f, 1f, w);
            Assert.IsTrue(p.Done);
            Assert.AreEqual(300, p.Paid);
            Assert.AreEqual(700, w.Credits);
        }

        [Test]
        public void Construction_pauses_when_broke_and_resumes()
        {
            var w = Funded(50);
            var p = new BuildProgress(300, 8f);
            Run(p, 8f, 1f, w);
            Assert.AreEqual(0, w.Credits);
            Assert.AreEqual(50f / 300f, p.Fraction, 0.01f);
            w.Add(1000);
            Run(p, 8f, 1f, w);
            Assert.IsTrue(p.Done);
            Assert.AreEqual(750, w.Credits);
        }

        [Test]
        public void Low_power_halves_speed()
        {
            var p = new BuildProgress(300, 8f);
            Run(p, 8f, 0.5f, Funded(1000));
            Assert.AreEqual(0.5f, p.Fraction, 0.02f);
        }

        [Test]
        public void Never_pays_more_than_cost()
        {
            var w = Funded(5000);
            var p = new BuildProgress(300, 8f);
            for (int i = 0; i < 5; i++) p.Tick(10f, 1f, w);
            Assert.AreEqual(300, p.Paid);
            Assert.AreEqual(4700, w.Credits);
        }

        [Test]
        public void Free_item_progresses_by_time()
        {
            var p = new BuildProgress(0, 2f);
            Run(p, 1f, 1f, new Wallet());
            Assert.AreEqual(0.5f, p.Fraction, 0.06f);
        }
    }
}
