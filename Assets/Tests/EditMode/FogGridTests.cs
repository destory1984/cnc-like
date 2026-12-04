using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class FogGridTests
    {
        static FogGrid New() => new FogGrid(new Rect(0, 0, 200, 200), 2f);

        [Test]
        public void Starts_unseen() => Assert.AreEqual(FogState.Unseen, New().At(new Vector3(50, 0, 50)));

        [Test]
        public void Reveal_marks_circle_visible()
        {
            var g = New();
            g.Reveal(new Vector2(50, 50), 10f);
            Assert.AreEqual(FogState.Visible, g.At(new Vector3(50, 0, 50)));
            Assert.AreEqual(FogState.Visible, g.At(new Vector3(58, 0, 50)));
            Assert.AreEqual(FogState.Unseen, g.At(new Vector3(62, 0, 50)));
        }

        [Test]
        public void Next_tick_turns_visible_into_explored()
        {
            var g = New();
            g.Reveal(new Vector2(50, 50), 10f);
            g.BeginTick();
            var p = new Vector3(50, 0, 50);
            Assert.AreEqual(FogState.Explored, g.At(p));
            Assert.IsTrue(g.IsExplored(p));
            Assert.IsFalse(g.IsVisible(p));
        }

        [Test]
        public void Outside_map_is_never_visible()
        {
            var g = New();
            Assert.DoesNotThrow(() => g.Reveal(new Vector2(0, 0), 10f));
            Assert.IsFalse(g.IsVisible(new Vector3(-5, 0, 50)));
            Assert.IsFalse(g.IsVisible(new Vector3(250, 0, 50)));
            Assert.IsFalse(g.TryCell(new Vector3(-1, 0, 0), out _, out _));
            Assert.AreEqual(FogState.Unseen, g.At(new Vector3(-5, 0, 50)));
        }

        [Test]
        public void Width_and_height_round_up()
        {
            var g = new FogGrid(new Rect(0, 0, 201, 99), 2f);
            Assert.AreEqual(101, g.Width);
            Assert.AreEqual(50, g.Height);
        }
    }
}
