using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class PlacementRulesTests
    {
        static readonly Rect Map = new Rect(0, 0, 200, 200);
        static Footprint F(float x, float z, float w, float d) => new Footprint(new Vector2(x, z), new Vector2(w, d));
        static readonly Footprint Hq = F(30, 30, 6, 6);

        static PlacementResult Check(Footprint f, params Footprint[] own) =>
            PlacementRules.Check(f, Map, own, new List<Footprint>(own));

        [Test]
        public void Ok_next_to_own_building() => Assert.AreEqual(PlacementResult.Ok, Check(F(37, 30, 4, 4), Hq));

        [Test]
        public void Rejects_overlap_and_far_placement()
        {
            Assert.AreEqual(PlacementResult.Overlap, Check(F(32, 30, 4, 4), Hq));
            Assert.AreEqual(PlacementResult.TooFar, Check(F(70, 30, 4, 4), Hq));
        }

        [Test]
        public void Rejects_outside_map() => Assert.AreEqual(PlacementResult.OutOfMap, Check(F(1, 30, 4, 4), F(6, 30, 6, 6)));

        [Test]
        public void Gap_under_half_unit_counts_as_overlap()
        {
            // HQ spans x 27..33; a 4-wide building centered at 35.3 spans 33.3..37.3 (gap 0.3).
            Assert.AreEqual(PlacementResult.Overlap, Check(F(35.3f, 30, 4, 4), Hq));
            Assert.AreEqual(PlacementResult.Ok, Check(F(35.6f, 30, 4, 4), Hq));
        }

        [Test]
        public void Distance_measured_from_edges_not_centers()
        {
            // Edge gap 9 (HQ edge 33, new edge 42): ok even though the centers are 14 apart.
            Assert.AreEqual(PlacementResult.Ok, Check(F(44, 30, 4, 4), Hq));
            Assert.AreEqual(PlacementResult.TooFar, Check(F(46, 30, 4, 4), Hq));
        }

        [Test]
        public void Enemy_buildings_block_but_do_not_extend_range()
        {
            var enemy = F(45, 30, 6, 6);
            var all = new List<Footprint> { Hq, enemy };
            Assert.AreEqual(PlacementResult.Overlap, PlacementRules.Check(F(40, 30, 4, 4), Map, new[] { Hq }, all));
            Assert.AreEqual(PlacementResult.TooFar, PlacementRules.Check(F(58, 30, 4, 4), Map, new[] { Hq }, all));
        }
    }
}
