using NUnit.Framework;

namespace Game.Tests
{
    public class MatchRulesTests
    {
        [Test] public void Ongoing_while_both_stand() => Assert.AreEqual(MatchOutcome.Ongoing, MatchRules.Evaluate(0, 1, 1));
        [Test] public void Enemy_wiped_is_victory() => Assert.AreEqual(MatchOutcome.Victory, MatchRules.Evaluate(0, 3, 0));
        [Test] public void Own_wiped_is_defeat() => Assert.AreEqual(MatchOutcome.Defeat, MatchRules.Evaluate(0, 0, 2));
        [Test] public void Both_wiped_is_draw() => Assert.AreEqual(MatchOutcome.Draw, MatchRules.Evaluate(0, 0, 0));
    }
}
