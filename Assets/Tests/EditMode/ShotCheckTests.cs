using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class ShotCheckTests
    {
        const int W = 64, H = 36;

        static Color32[] Gradient()
        {
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    px[y * W + x] = new Color32((byte)(x * 4), (byte)(y * 7), 90, 255);
            return px;
        }

        static Color32[] Fill(Color32 c)
        {
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = c;
            return px;
        }

        [Test]
        public void Fine_picture_passes() => Assert.IsNull(ShotCheck.Judge(Gradient()));

        [Test]
        public void Broken_shader_magenta_fails()
        {
            // Plan 12: a stripped shader draws magenta in a build; a tenth of the screen is a whole broken building.
            var px = Gradient();
            for (int i = 0; i < px.Length / 10; i++) px[i] = ShotCheck.Magenta;
            StringAssert.Contains("magenta", ShotCheck.Judge(px));
        }

        [Test]
        public void Little_magenta_is_allowed()
        {
            var px = Gradient();
            for (int i = 0; i < px.Length / 200; i++) px[i] = new Color32(230, 40, 220, 255);
            Assert.IsNull(ShotCheck.Judge(px), "0.5% can be a real colour on screen");
        }

        [Test]
        public void Black_or_flat_picture_fails()
        {
            StringAssert.Contains("flat", ShotCheck.Judge(Fill(new Color32(0, 0, 0, 255))));
            StringAssert.Contains("flat", ShotCheck.Judge(Fill(new Color32(40, 60, 40, 255))));
        }

        [Test]
        public void Empty_fails()
        {
            Assert.IsNotNull(ShotCheck.Judge(new Color32[0]));
            Assert.IsNotNull(ShotCheck.Judge(null));
        }
    }
}
