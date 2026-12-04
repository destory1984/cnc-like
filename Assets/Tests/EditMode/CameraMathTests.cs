using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class CameraMathTests
    {
        static readonly Rect Bounds = new Rect(0, 0, 200, 200);
        static readonly Vector2 Screen = new Vector2(1920, 1080);

        [Test]
        public void Focus_clamped_to_bounds() =>
            Assert.AreEqual(new Vector3(200, 0, 0), CameraMath.ClampFocus(new Vector3(250, 0, -10), Bounds));

        [Test]
        public void Height_clamped()
        {
            Assert.AreEqual(12f, CameraMath.ClampHeight(5, 12, 45));
            Assert.AreEqual(45f, CameraMath.ClampHeight(60, 12, 45));
        }

        [Test]
        public void Edge_scroll_left_top() =>
            Assert.AreEqual(new Vector2(-1, 1), CameraMath.EdgeScrollDir(new Vector2(2, 1078), Screen, 8));

        [Test]
        public void No_edge_scroll_in_middle() =>
            Assert.AreEqual(Vector2.zero, CameraMath.EdgeScrollDir(new Vector2(960, 540), Screen, 8));

        [Test]
        public void Mouse_outside_screen_no_scroll() =>
            Assert.AreEqual(Vector2.zero, CameraMath.EdgeScrollDir(new Vector2(-50, 500), Screen, 8));
    }
}
