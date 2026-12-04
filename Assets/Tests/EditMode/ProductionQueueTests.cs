using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class ProductionQueueTests
    {
        static UnitDef Rifle()
        {
            var u = ScriptableObject.CreateInstance<UnitDef>();
            u.id = "rifle"; u.cost = 100; u.buildSeconds = 4f;
            return u;
        }

        static Wallet Funded(int c) { var w = new Wallet(); w.Add(c); return w; }

        static void Run(ProductionQueue q, float seconds, Wallet w)
        {
            for (float t = 0; t < seconds - 1e-4f; t += 0.1f) q.Tick(0.1f, 1f, w);
        }

        [Test]
        public void Builds_front_item_then_next()
        {
            var q = new ProductionQueue();
            int done = 0;
            q.Completed += _ => done++;
            var r = Rifle();
            q.Enqueue(r); q.Enqueue(r);
            var w = Funded(1000);
            Run(q, 4.1f, w);
            Assert.AreEqual(1, done);
            Run(q, 4.1f, w);
            Assert.AreEqual(2, done);
            Assert.AreEqual(800, w.Credits);
            Assert.AreEqual(0, q.Items.Count);
        }

        [Test]
        public void Queue_caps_at_five()
        {
            var q = new ProductionQueue();
            for (int i = 0; i < 5; i++) Assert.IsTrue(q.Enqueue(Rifle()));
            Assert.IsFalse(q.Enqueue(Rifle()));
        }

        [Test]
        public void Cancel_refunds_paid_amount()
        {
            var q = new ProductionQueue();
            var w = Funded(1000);
            q.Enqueue(Rifle());
            Run(q, 2f, w);
            Assert.Less(w.Credits, 1000);
            Assert.IsTrue(q.CancelLast(w));
            Assert.AreEqual(1000, w.Credits);
            Assert.AreEqual(0f, q.CurrentFraction);
        }

        [Test]
        public void Cancel_waiting_item_keeps_front_progress()
        {
            var q = new ProductionQueue();
            var w = Funded(1000);
            q.Enqueue(Rifle()); q.Enqueue(Rifle());
            Run(q, 2f, w);
            float before = q.CurrentFraction;
            q.CancelLast(w);
            Assert.AreEqual(before, q.CurrentFraction, 1e-4);
            Assert.AreEqual(1, q.Items.Count);
        }

        [Test]
        public void Broke_queue_waits()
        {
            var q = new ProductionQueue();
            int done = 0;
            q.Completed += _ => done++;
            q.Enqueue(Rifle());
            Run(q, 10f, new Wallet());
            Assert.AreEqual(0, done);
            Assert.AreEqual(0f, q.CurrentFraction);
        }
    }
}
