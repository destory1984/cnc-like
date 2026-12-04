using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class SmokePlayTests
    {
        [UnityTest]
        public IEnumerator One_frame_passes()
        {
            int f = Time.frameCount;
            yield return null;
            Assert.Greater(Time.frameCount, f);
        }
    }
}
