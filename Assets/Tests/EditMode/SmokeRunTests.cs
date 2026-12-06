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
        public void Shot_path_comes_from_the_shot_argument()
        {
            Assert.AreEqual("a b.png", SmokeRun.ParseShot(new[] { "CncLike.exe", "-smoke", "10", "-shot", "a b.png" }));
            Assert.IsNull(SmokeRun.ParseShot(new[] { "-smoke", "10" }), "headless run takes no shot");
            Assert.IsNull(SmokeRun.ParseShot(new[] { "-shot" }));
            Assert.IsNull(SmokeRun.ParseShot(new[] { "-shot", "" }));
        }

        [Test]
        public void An_error_logged_while_taking_the_shot_fails_the_run()
        {
            // Plan 13 review: the verdict was fixed before the shot, so an error the render logged went uncounted.
            int errors = 0;
            Assert.IsFalse(SmokeRun.Conclude(true, MatchOutcome.Ongoing, 3, 2, () => { errors++; return null; }, () => errors));
            Assert.IsTrue(SmokeRun.Conclude(true, MatchOutcome.Ongoing, 3, 2, () => null, () => 0));
            Assert.IsFalse(SmokeRun.Conclude(true, MatchOutcome.Ongoing, 3, 2, () => "flat picture", () => 0), "a bad picture");
            Assert.IsTrue(SmokeRun.Conclude(true, MatchOutcome.Ongoing, 3, 2, null, () => 0), "headless run, no shot");
        }

        [Test]
        public void Passes_only_a_running_match_with_both_sides_standing()
        {
            Assert.IsTrue(SmokeRun.Verdict(true, MatchOutcome.Ongoing, 3, 2, 0));
            Assert.IsFalse(SmokeRun.Verdict(false, MatchOutcome.Ongoing, 3, 2, 0), "no referee");
            Assert.IsFalse(SmokeRun.Verdict(true, MatchOutcome.Victory, 3, 2, 0), "match already over");
            Assert.IsFalse(SmokeRun.Verdict(true, MatchOutcome.Ongoing, 0, 2, 0), "player has no buildings");
            Assert.IsFalse(SmokeRun.Verdict(true, MatchOutcome.Ongoing, 3, 0, 0), "AI has no buildings");
            // Plan 12 review: a build-only fault that throws without stopping the match (a null material) must fail too.
            Assert.IsFalse(SmokeRun.Verdict(true, MatchOutcome.Ongoing, 3, 2, 1), "the game logged an exception or error");
        }
    }
}
