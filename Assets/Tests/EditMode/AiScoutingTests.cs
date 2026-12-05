using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class AiScoutingTests
    {
        static readonly Rect Map = new Rect(0, 0, 200, 200);

        [Test]
        public void Scout_point_is_nearest_unseen()
        {
            var g = new FogGrid(Map, 2f);
            var from = new Vector2(170, 170);
            g.Reveal(from, 40f);
            Assert.IsTrue(AiScouting.NextPoint(g, Map, from, null, out var p));
            Assert.AreEqual(FogState.Unseen, g.At(new Vector3(p.x, 0, p.y)));
            // No other unseen sample is closer.
            for (float x = AiTuning.ScoutStep * 0.5f; x < 200; x += AiTuning.ScoutStep)
            for (float z = AiTuning.ScoutStep * 0.5f; z < 200; z += AiTuning.ScoutStep)
                if (g.At(new Vector3(x, 0, z)) == FogState.Unseen)
                    Assert.GreaterOrEqual(Vector2.Distance(new Vector2(x, z), from), Vector2.Distance(p, from) - 0.01f);
            Assert.Greater(Vector2.Distance(p, from), 40f);
        }

        [Test]
        public void Scout_none_when_all_explored()
        {
            var g = new FogGrid(Map, 2f);
            g.Reveal(new Vector2(100, 100), 200f);
            Assert.IsFalse(AiScouting.NextPoint(g, Map, new Vector2(10, 10), null, out _));
        }

        [Test]
        public void Patrol_when_all_explored_picks_unwatched_ground()
        {
            var g = new FogGrid(Map, 2f);
            g.Reveal(new Vector2(100, 100), 300f);
            g.BeginTick();                      // everything explored, nothing in sight
            g.Reveal(new Vector2(170, 170), 30f); // only home is watched
            var a = AiScouting.PatrolPoint(g, Map, 0);
            var b = AiScouting.PatrolPoint(g, Map, 1);
            Assert.IsTrue(a.HasValue && b.HasValue);
            Assert.AreNotEqual(FogState.Visible, g.At(new Vector3(a.Value.x, 0, a.Value.y)));
            Assert.AreNotEqual(a.Value, b.Value, "the patrol moves on");
        }

        [Test]
        public void NextPoint_skips_unreachable_samples()
        {
            var g = new FogGrid(Map, 2f);
            var from = new Vector2(170, 170);
            g.Reveal(from, 40f);
            Assert.IsTrue(AiScouting.NextPoint(g, Map, from, null, out var first));
            var skip = new System.Collections.Generic.HashSet<Vector2> { first };
            Assert.IsTrue(AiScouting.NextPoint(g, Map, from, skip, out var second));
            Assert.AreNotEqual(first, second, "the unreachable point is passed over");
            Assert.AreEqual(FogState.Unseen, g.At(new Vector3(second.x, 0, second.y)));
        }
    }
}
