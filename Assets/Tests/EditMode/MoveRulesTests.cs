using NUnit.Framework;

namespace Game.Tests
{
    public class MoveRulesTests
    {
        [Test]
        public void Settle_radius_grows_with_failed_shoves()
        {
            Assert.IsTrue(MoveRules.ShouldSettle(2.4f, 0), "close enough as before");
            Assert.IsFalse(MoveRules.ShouldSettle(3.6f, 0));
            Assert.IsFalse(MoveRules.ShouldSettle(3.6f, 1), "one failed shove: 3.5 m");
            Assert.IsTrue(MoveRules.ShouldSettle(3.6f, 2), "plan 11 jam: a rifle stuck 3.6 m from its slot");
            Assert.IsFalse(MoveRules.ShouldSettle(6.5f, 10), "never further than 6 m");
            Assert.IsTrue(MoveRules.ShouldSettle(5.9f, 10));
        }
    }
}
