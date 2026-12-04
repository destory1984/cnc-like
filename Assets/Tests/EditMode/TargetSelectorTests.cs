using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class TargetSelectorTests
    {
        static WeaponDef W(float range, float minRange = 0, bool ground = true, bool air = false)
        {
            var w = ScriptableObject.CreateInstance<WeaponDef>();
            w.range = range; w.minRange = minRange; w.canHitGround = ground; w.canHitAir = air;
            return w;
        }

        static TargetCandidate C(int id, float x, bool air = false, float hp = 1f) =>
            new TargetCandidate { Id = id, Pos = new Vector3(x, air ? 8 : 0, 0), IsAir = air, HpFraction = hp };

        [Test]
        public void Picks_nearest_in_range() =>
            Assert.AreEqual(2, TargetSelector.Pick(Vector3.zero, W(10), new List<TargetCandidate> { C(1, 8), C(2, 3), C(3, 5) }, -1));

        [Test]
        public void Prefers_commanded_target_when_valid() =>
            Assert.AreEqual(1, TargetSelector.Pick(Vector3.zero, W(10), new List<TargetCandidate> { C(1, 8), C(2, 3) }, 1));

        [Test]
        public void Commanded_target_out_of_range_falls_back_to_nearest() =>
            Assert.AreEqual(2, TargetSelector.Pick(Vector3.zero, W(10), new List<TargetCandidate> { C(1, 30), C(2, 3) }, 1));

        [Test]
        public void Tie_breaks_on_lower_hp() =>
            Assert.AreEqual(2, TargetSelector.Pick(Vector3.zero, W(10), new List<TargetCandidate> { C(1, 4, hp: 0.9f), C(2, 4, hp: 0.3f) }, -1));

        [Test]
        public void Cannot_target_air_with_ground_only_weapon() =>
            Assert.AreEqual(-1, TargetSelector.Pick(Vector3.zero, W(9), new List<TargetCandidate> { C(1, 3, air: true) }, 1));

        [Test]
        public void Artillery_ignores_targets_inside_min_range()
        {
            var arty = W(30, minRange: 8);
            Assert.AreEqual(-1, TargetSelector.Pick(Vector3.zero, arty, new List<TargetCandidate> { C(1, 5) }, -1));
            Assert.AreEqual(2, TargetSelector.Pick(Vector3.zero, arty, new List<TargetCandidate> { C(1, 5), C(2, 20) }, -1));
        }

        [Test]
        public void Out_of_range_returns_minus_one() =>
            Assert.AreEqual(-1, TargetSelector.Pick(Vector3.zero, W(5), new List<TargetCandidate> { C(1, 6) }, -1));

        [Test]
        public void Range_is_measured_on_the_ground_plane()
        {
            // A helicopter 8 units up and 3 units away is inside a 7-range rifle's reach.
            Assert.AreEqual(1, TargetSelector.Pick(Vector3.zero, W(7, air: true), new List<TargetCandidate> { C(1, 3, air: true) }, -1));
        }
    }
}
