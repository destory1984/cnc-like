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

        [Test]
        public void Driving_fast_excuses_no_progress_only_far_from_the_goal()
        {
            Assert.IsTrue(MoveRules.DrivingFreely(20f, 5f, 5f), "a detour around a wall");
            Assert.IsFalse(MoveRules.DrivingFreely(20f, 1f, 5f), "slow: may be stuck");
            Assert.IsFalse(MoveRules.DrivingFreely(3.2f, 5f, 5f), "plan 11 run: a tank circled 3.2 m from its goal at full speed for 75 s");
        }
    }
}
