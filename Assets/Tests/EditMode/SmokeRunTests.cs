using NUnit.Framework;

namespace Game.Tests
{
    public class SmokeRunTests
    {
        [Test]
        public void Seconds_come_only_from_a_positive_smoke_argument()
        {
            Assert.AreEqual(20f, SmokeRun.ParseSeconds(new[] { "CncLike.exe", "-smoke", "20" }));
            Assert.AreEqual(0f, SmokeRun.ParseSeconds(new string[0]), "a normal game");
            Assert.AreEqual(0f, SmokeRun.ParseSeconds(new[] { "-smoke" }));
            Assert.AreEqual(0f, SmokeRun.ParseSeconds(new[] { "-smoke", "x" }));
            Assert.AreEqual(0f, SmokeRun.ParseSeconds(new[] { "-smoke", "-5" }));
        }

        [Test]
        public void Passes_only_a_running_match_with_both_sides_standing()
        {
            Assert.IsTrue(SmokeRun.Verdict(true, MatchOutcome.Ongoing, 3, 2));
            Assert.IsFalse(SmokeRun.Verdict(false, MatchOutcome.Ongoing, 3, 2), "no referee");
            Assert.IsFalse(SmokeRun.Verdict(true, MatchOutcome.Victory, 3, 2), "match already over");
            Assert.IsFalse(SmokeRun.Verdict(true, MatchOutcome.Ongoing, 0, 2), "player has no buildings");
            Assert.IsFalse(SmokeRun.Verdict(true, MatchOutcome.Ongoing, 3, 0), "AI has no buildings");
        }
    }
}
