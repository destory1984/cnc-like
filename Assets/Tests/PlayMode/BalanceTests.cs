#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Spec 5.4: each unit beats what the counter table says it beats, at equal cost.</summary>
    public class BalanceTests
    {
        const int Budget = 4200;

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (ImpactEffects.Instance != null) Object.Destroy(ImpactEffects.Instance.gameObject);
        }

        static string[] A(string id, int credits = Budget) => BattleSim.Army(id, credits);

        static IEnumerator Expect(string[] strong, string[] weak, string what, float gap = 30f, BattleSim.Options opts = null)
        {
            var r = new BattleSim.Result();
            yield return BattleSim.Run(strong, weak, r, gap, opts);
            Debug.Log($"[balance] {what}: {r}");
            Assert.Less(r.Seconds, BattleSim.MaxSeconds, $"{what}: the battle must end, not run out the clock ({r})");
            Assert.Greater(r.SurvivingA, r.SurvivingB, $"{what}: {r}");
            Assert.Less(r.SurvivingB, r.CostB * 0.8f, $"{what}: the loser must actually lose ({r})");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Rifles_beat_at_infantry() => Expect(A("rifle"), A("at_inf"), "rifle > at_inf");

        [UnityTest, Timeout(120000)]
        public IEnumerator At_infantry_beat_tanks() => Expect(A("at_inf"), A("tank"), "at_inf > tank");

        [UnityTest, Timeout(120000)]
        public IEnumerator Tanks_beat_rifles() => Expect(A("tank"), A("rifle"), "tank > rifle");

        [UnityTest, Timeout(120000)]
        public IEnumerator Tanks_beat_aa() => Expect(A("tank"), A("aa"), "tank > aa");

        [UnityTest, Timeout(120000)]
        public IEnumerator Helis_beat_tanks() =>
            Expect(A("heli"), A("tank"), "heli > tank", opts: new BattleSim.Options { AirfieldForA = true });

        [UnityTest, Timeout(120000)]
        public IEnumerator Aa_beat_helis() => Expect(A("aa"), A("heli"), "aa > heli");

        [UnityTest, Timeout(120000)]
        public IEnumerator Rifles_beat_drones_in_the_air() =>
            Expect(A("rifle"), A("drone"), "rifle > striking drones", opts: new BattleSim.Options { DronesStrike = true });

        [UnityTest, Timeout(120000)]
        public IEnumerator Artillery_beats_massed_rifles() =>
            // Under fog, as in a match: the artillery fires only where its spotting drone sees.
            Expect(BattleSim.Mix(A("arty", 3600), A("drone", 400)), A("rifle", 4000), "arty + spotter > massed rifles", gap: 36f,
                opts: new BattleSim.Options { Fog = true });

        /// <summary>A balanced ground army: 1400 each of tanks, AT infantry and rifles.</summary>
        static string[] Balanced() => BattleSim.Mix(A("tank", 1400), A("at_inf", 1400), A("rifle", 1400));

        [UnityTest, Timeout(120000)]
        public IEnumerator Mixed_army_beats_all_rifles() => Expect(Balanced(), A("rifle"), "mixed > all rifles");

        [UnityTest, Timeout(120000)]
        public IEnumerator Mixed_army_beats_all_at_infantry() => Expect(Balanced(), A("at_inf"), "mixed > all at_inf");

        [UnityTest, Timeout(120000)]
        public IEnumerator Mixed_army_beats_all_tanks() => Expect(Balanced(), A("tank"), "mixed > all tanks");

        /// <summary>The simulator favours neither side: swap the armies and the same unit type still wins.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Swapping_sides_keeps_the_winner()
        {
            var r = new BattleSim.Result();
            yield return BattleSim.Run(A("tank"), A("at_inf"), r);
            Debug.Log($"[balance] tank (A) vs at_inf (B): {r}");
            Assert.Greater(r.SurvivingB, r.SurvivingA, $"AT infantry win from side B too ({r})");
        }
    }
}
#endif
