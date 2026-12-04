using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class MinimapMathTests
    {
        static readonly Rect Map = new Rect(0, 0, 200, 200);
        static readonly Rect Screen = new Rect(8, 100, 200, 200);

        [Test]
        public void World_to_minimap_corners()
        {
            Assert.AreEqual(new Vector2(8, 300), MinimapMath.WorldToMinimap(new Vector3(0, 0, 0), Map, Screen));
            Assert.AreEqual(new Vector2(208, 100), MinimapMath.WorldToMinimap(new Vector3(200, 0, 200), Map, Screen));
        }

        [Test]
        public void World_to_minimap_clamps() =>
            Assert.AreEqual(new Vector2(8, 100), MinimapMath.WorldToMinimap(new Vector3(-50, 0, 250), Map, Screen));

        [Test]
        public void Minimap_round_trip()
        {
            var w = new Vector3(37, 0, 151);
            var back = MinimapMath.MinimapToWorld(MinimapMath.WorldToMinimap(w, Map, Screen), Map, Screen);
            Assert.AreEqual(w.x, back.x, 0.01f);
            Assert.AreEqual(w.z, back.z, 0.01f);
            Assert.AreEqual(0f, back.y);
        }

        [Test]
        public void Contains_checks_the_rect()
        {
            Assert.IsTrue(MinimapMath.Contains(Screen, new Vector2(100, 200)));
            Assert.IsFalse(MinimapMath.Contains(Screen, new Vector2(300, 200)));
        }
    }
}
