using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class AiPlannerTests
    {
        static AiBaseView View(int credits = 2000, int produced = 200, int consumed = 0, int harvesters = 2,
            params (string id, int n)[] counts)
        {
            var d = counts.ToDictionary(c => c.id, c => c.n);
            return new AiBaseView
            {
                Credits = credits, PowerProduced = produced, PowerConsumed = consumed, Harvesters = harvesters,
                Count = id => d.TryGetValue(id, out var n) ? n : 0,
            };
        }

        [Test]
        public void Keeps_money_for_a_replacement_harvester()
        {
            // Plan 9 match: the AI spent down to 100 credits, lost its last harvester and could never buy one (800).
            Assert.AreEqual(800, AiPlanner.HarvesterReserve(View(harvesters: 1, counts: new[] { ("refinery", 1) }), 800));
            Assert.AreEqual(800, AiPlanner.HarvesterReserve(View(harvesters: 0, counts: new[] { ("refinery", 1) }), 800));
            Assert.AreEqual(0, AiPlanner.HarvesterReserve(View(harvesters: 2, counts: new[] { ("refinery", 1) }), 800), "two trucks: spend freely");
            Assert.AreEqual(0, AiPlanner.HarvesterReserve(View(harvesters: 0), 800), "no refinery: a truck earns nothing");
        }

        [Test]
        public void Low_power_builds_power_first()
        {
            Assert.AreEqual("power", AiPlanner.NextBuilding(View(produced: 20, consumed: 10)));
        }

        [Test]
        public void Order_is_refinery_barracks_factory()
        {
            Assert.AreEqual("refinery", AiPlanner.NextBuilding(View(counts: new[] { ("power", 1) })));
            Assert.AreEqual("barracks", AiPlanner.NextBuilding(View(counts: new[] { ("power", 1), ("refinery", 1) })));
            Assert.AreEqual("factory", AiPlanner.NextBuilding(View(counts: new[] { ("power", 1), ("refinery", 1), ("barracks", 1) })));
        }

        [Test]
        public void Second_refinery_only_with_money()
        {
            var have = new[] { ("power", 1), ("refinery", 1), ("barracks", 1), ("factory", 1) };
            Assert.AreEqual("airfield", AiPlanner.NextBuilding(View(credits: 1000, counts: have)));
            Assert.AreEqual("refinery", AiPlanner.NextBuilding(View(credits: 1600, counts: have)));
        }

        [Test]
        public void Nothing_left_returns_null()
        {
            Assert.IsNull(AiPlanner.NextBuilding(View(counts: new[]
            {
                ("power", 3), ("refinery", 2), ("barracks", 2), ("factory", 1), ("airfield", 1), ("tower", 2),
            })));
        }

        [Test]
        public void Harvesters_topped_up_first()
        {
            var v = View(harvesters: 1, counts: new[] { ("refinery", 2), ("factory", 1), ("barracks", 1) });
            Assert.AreEqual("harvester", AiPlanner.NextUnit(v, default, 0));
        }

        [Test]
        public void Harvesters_capped()
        {
            var v = View(harvesters: AiTuning.MaxHarvesters, counts: new[] { ("refinery", 3), ("factory", 1) });
            Assert.AreNotEqual("harvester", AiPlanner.NextUnit(v, default, 0));
        }

        [Test]
        public void Seen_air_brings_aa()
        {
            var v = View(harvesters: 2, counts: new[] { ("refinery", 1), ("factory", 1), ("barracks", 1) });
            Assert.AreEqual("aa", AiPlanner.NextUnit(v, new AiThreat { Air = 3 }, 3));
        }

        [Test]
        public void Seen_armor_brings_at()
        {
            var v = View(harvesters: 2, counts: new[] { ("refinery", 1), ("factory", 1), ("barracks", 1) });
            Assert.AreEqual("at_inf", AiPlanner.NextUnit(v, new AiThreat { Armor = 4, Infantry = 1 }, 0));
        }

        [Test]
        public void No_barracks_skips_infantry()
        {
            var v = View(harvesters: 2, counts: new[] { ("refinery", 1), ("factory", 1) });
            for (int army = 0; army < 9; army++)
            {
                var id = AiPlanner.NextUnit(v, default, army);
                Assert.IsNotNull(id);
                Assert.AreNotEqual("rifle", id);
                Assert.AreNotEqual("at_inf", id);
            }
        }

        [Test]
        public void No_producer_no_unit()
        {
            Assert.IsNull(AiPlanner.NextUnit(View(counts: new[] { ("power", 1) }), default, 0));
        }

        [Test]
        public void Attack_waits_for_time_and_size()
        {
            Assert.IsFalse(AiPlanner.ShouldAttack(300f, 20, 0));
            Assert.IsFalse(AiPlanner.ShouldAttack(400f, 7, 0));
            Assert.IsTrue(AiPlanner.ShouldAttack(400f, 8, 0));
            Assert.IsFalse(AiPlanner.ShouldAttack(900f, 10, 1));
            Assert.IsTrue(AiPlanner.ShouldAttack(900f, 11, 1));
        }

        [Test]
        public void Attack_size_stops_growing_after_a_few_waves()
        {
            // Plan 9 match: the winner sat at home with 11-14 units while the threshold climbed to 17.
            Assert.IsTrue(AiPlanner.ShouldAttack(1500f, AiTuning.MaxWave, 5));
            Assert.IsFalse(AiPlanner.ShouldAttack(1500f, AiTuning.MaxWave - 1, 5));
            Assert.LessOrEqual(AiTuning.MaxWave, 12, "the AI economy keeps 11-14 units");
        }

        [Test]
        public void An_army_that_stopped_growing_attacks_with_what_it_has()
        {
            // Plan 9 match: both economies ran dry; 6 units sat at home for 30 minutes against a 1-unit enemy.
            Assert.IsTrue(AiPlanner.ShouldAttack(1500f, 6, 3, AiTuning.StallAttackSeconds));
            Assert.IsFalse(AiPlanner.ShouldAttack(1500f, 6, 3, AiTuning.StallAttackSeconds - 1f));
            Assert.IsFalse(AiPlanner.ShouldAttack(1500f, AiTuning.MinRaid - 1, 3, 999f));
            Assert.IsFalse(AiPlanner.ShouldAttack(300f, 6, 0, 999f), "never before the first attack time");
        }

        [Test]
        public void Spots_are_finite_and_ring_ordered()
        {
            var basePos = new Vector3(170, 0, 170);
            var spots = AiPlanner.Spots(basePos, new Vector3(-1, 0, -1).normalized).ToList();
            Assert.AreEqual(AiTuning.SpotRings * AiTuning.SpotsPerRing, spots.Count);
            float last = 0f;
            foreach (var s in spots)
            {
                float d = Vector3.Distance(s, basePos);
                Assert.GreaterOrEqual(d, last - 0.01f);
                last = d;
            }
            Assert.Less(Vector3.Distance(spots[0], basePos + new Vector3(-1, 0, -1).normalized * AiTuning.SpotRingStep), 0.01f,
                "the first spot faces the map centre");
        }

        [Test]
        public void NextUnit_caps_drones()
        {
            var v = View(counts: new[] { ("barracks", 1), ("factory", 1), ("airfield", 1), ("refinery", 2) });
            v.Harvesters = 4;
            v.Drones = AiTuning.MaxDrones;
            for (int i = 0; i < 18; i++)
                Assert.AreNotEqual("drone", AiPlanner.NextUnit(v, default, i), $"army size {i}");
            v.Drones = AiTuning.MaxDrones - 1;
            bool any = false;
            for (int i = 0; i < 18; i++) any |= AiPlanner.NextUnit(v, default, i) == "drone";
            Assert.IsTrue(any, "below the cap drones still come");
        }
    }
}
