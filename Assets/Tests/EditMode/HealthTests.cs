using NUnit.Framework;

namespace Game.Tests
{
    public class HealthTests
    {
        [Test]
        public void Damage_reduces_current()
        {
            var h = new Health(100);
            h.TakeDamage(30);
            Assert.AreEqual(70f, h.Current, 1e-4);
            Assert.AreEqual(0.7f, h.Fraction, 1e-4);
        }

        [Test]
        public void Died_fires_once_at_zero()
        {
            var h = new Health(100);
            int died = 0;
            h.Died += () => died++;
            h.TakeDamage(60);
            h.TakeDamage(60);
            Assert.AreEqual(1, died);
            Assert.AreEqual(0f, h.Current);
            Assert.IsTrue(h.IsDead);
        }

        [Test]
        public void Damage_after_death_ignored()
        {
            var h = new Health(50);
            int damaged = 0;
            h.TakeDamage(80);
            h.Damaged += _ => damaged++;
            h.TakeDamage(10);
            Assert.AreEqual(0, damaged);
            Assert.AreEqual(0f, h.Current);
        }

        [Test]
        public void Negative_damage_ignored()
        {
            var h = new Health(100);
            h.TakeDamage(40);
            h.TakeDamage(-30);
            Assert.AreEqual(60f, h.Current, 1e-4);
        }

        [Test]
        public void Damaged_reports_amount_actually_lost()
        {
            var h = new Health(100);
            float got = 0;
            h.Damaged += a => got = a;
            h.TakeDamage(150);
            Assert.AreEqual(100f, got, 1e-4);
        }
    }
}
