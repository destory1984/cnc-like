using NUnit.Framework;

namespace Game.Tests
{
    public class EconomyTests
    {
        [Test]
        public void Spend_fails_without_enough_credits_and_keeps_balance()
        {
            var w = new Wallet();
            w.Add(100);
            Assert.IsFalse(w.TrySpend(150));
            Assert.AreEqual(100, w.Credits);
            Assert.IsTrue(w.TrySpend(60));
            Assert.AreEqual(40, w.Credits);
        }

        [Test]
        public void SpendUpTo_pays_only_what_exists()
        {
            var w = new Wallet();
            w.Add(30);
            Assert.AreEqual(30, w.SpendUpTo(50));
            Assert.AreEqual(0, w.Credits);
        }

        [Test]
        public void Negative_amounts_ignored()
        {
            var w = new Wallet();
            w.Add(10);
            w.Add(-50);
            Assert.AreEqual(0, w.SpendUpTo(-5));
            Assert.IsFalse(w.TrySpend(-5));
            Assert.AreEqual(10, w.Credits);
        }

        [Test]
        public void Changed_reports_delta()
        {
            var w = new Wallet();
            int last = 0;
            w.Changed += d => last = d;
            w.Add(70);
            Assert.AreEqual(70, last);
            w.TrySpend(20);
            Assert.AreEqual(-20, last);
        }

        [Test]
        public void Power_low_when_consumption_exceeds()
        {
            var p = new PowerGrid();
            p.Add(100);
            p.Add(-120);
            Assert.IsTrue(p.IsLow);
            Assert.AreEqual(0.5f, p.SpeedFactor);
        }

        [Test]
        public void Removing_plant_drops_power()
        {
            var p = new PowerGrid();
            p.Add(100);
            p.Add(-50);
            Assert.IsFalse(p.IsLow);
            p.Remove(100);
            Assert.AreEqual(0, p.Produced);
            Assert.IsTrue(p.IsLow);
            p.Remove(-50);
            Assert.AreEqual(0, p.Consumed);
        }

        [Test]
        public void Health_starts_partial_and_restores_to_max()
        {
            var h = new Health(100, 10);
            Assert.AreEqual(10f, h.Current);
            h.Restore(200);
            Assert.AreEqual(100f, h.Current);
        }

        [Test]
        public void Restore_ignored_after_death()
        {
            var h = new Health(100, 10);
            h.TakeDamage(20);
            h.Restore(50);
            Assert.AreEqual(0f, h.Current);
        }
    }
}
