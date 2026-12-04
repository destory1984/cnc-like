using NUnit.Framework;

namespace Game.Tests
{
    public class SmokeTests
    {
        [Test]
        public void Unity_is_6000_3() =>
            StringAssert.StartsWith("6000.3", UnityEngine.Application.unityVersion);
    }
}
